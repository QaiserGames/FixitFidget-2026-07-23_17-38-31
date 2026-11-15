"""
Exports the shut shop (shut_shop.py) to Assets/Art/Models/ShutShop/ with its manifest, after the audit; `review`
renders it on a stand-in of the shop's front built from the same survey numbers.

  python Tools/Blender/export_shut_shop.py export
  python Tools/Blender/export_shut_shop.py review <folder> [width] [shot,shot...]

The manifest (shut_shop.json) is the house's: pieces with sizes, triangles, children (each with its place in Unity's
frame, which for this set is the scene's own world) and materials, the new ones and the project's own. Unity side:
Assets/Editor/ShutShopSteps.cs.
"""
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import fixit_blender as fb  # noqa: E402
import shut_shop as ss  # noqa: E402

MODELS = os.path.join(REPO, 'Assets', 'Art', 'Models', 'ShutShop')
WHAT = {
    'SS_ShutShop': "the corner shop, shut: the doorway with its two leaves closed, a chain and padlock through the pulls, FOR LEASE taped inside "
                   "the east leaf's glass, brown paper inside every pane (front, door, west, east), the post on the step, and the roof with its "
                   "three skylights. Built in the scene's own world metres: it goes in at the origin, unturned.",
    'SS_FasciaGhost': "the board over the door as the last owner left it: CK_Fascia's shape, a scraped name and ’S CAFÉ. It stands where "
                      "CK_Fascia stands (same place, same turn, same scale).",
}


def tris(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons) if ob.type == 'MESH' else 0


def unity(v):
    return [round(-v.x, 4), round(v.z, 4), round(-v.y, 4)]


def describe(root):
    meshes = [root] + [c for c in root.children_recursive if c.type == 'MESH']
    problems = []
    for ob in meshes:
        n, floating = fb.audit(ob)
        if floating:
            problems.append((ob.name, floating[:6]))
        degenerate = sum(1 for p in ob.data.polygons if p.area < 1e-9)
        if degenerate:
            problems.append((ob.name, '%d degenerate faces' % degenerate))
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for ob in meshes:
        for v in ob.data.vertices:
            w = ob.matrix_world @ v.co
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    children = []
    for c in root.children_recursive:
        if c.type != 'MESH':
            continue
        st = fb.stats(c)
        children.append({'name': c.name, 'tris': tris(c), 'at': unity(c.location),
                         'size': [st['size'][0], st['size'][2], st['size'][1]],
                         'materials': sorted(m.name for m in c.data.materials)})
    piece = {
        'name': root.name, 'what': WHAT[root.name], 'tris': sum(tris(o) for o in meshes),
        'min': [round(-hi.x, 3), round(lo.z, 3), round(-hi.y, 3)], 'max': [round(-lo.x, 3), round(hi.z, 3), round(-lo.y, 3)],
        'origin': "the scene's world origin" if root.name == 'SS_ShutShop' else 'bottom centre of its back',
        'front': 'world-aligned: place at the origin with no turn' if root.name == 'SS_ShutShop' else 'the lettered face looks along Unity +Z (CK_Fascia is turned 180 in the scene)',
        'materials': sorted({m.name for o in meshes for m in o.data.materials}),
        'children': children,
    }
    return piece, problems


def export():
    fb.clear_scene()
    built = ss.build()
    bpy.context.view_layer.update()
    pieces, problems = [], []
    for name, root in built.items():
        piece, pr = describe(root)
        pieces.append(piece)
        problems += pr
        path = os.path.join(MODELS, name + '.fbx')
        if root.children:
            fb.export_fbx_tree(root, path, object_types={'MESH', 'EMPTY'})
        else:
            fb.export_fbx(root, path)
        print('%-16s %6d tris  %s .. %s  %d children -> %s' % (name, piece['tris'], piece['min'], piece['max'], len(piece['children']), os.path.relpath(path, REPO)))
    used = sorted({m for p in pieces for m in p['materials']})
    mats = {'new': {}, 'old': {}}
    for m in used:
        hexstr, smooth, tex, emission, existing = ss.MATERIALS[m]
        d = {'hex': hexstr.lstrip('#'), 'smoothness': smooth, 'metallic': 0.0}
        if tex:
            d['texture'] = tex
        if emission:
            d['emission'] = emission.lstrip('#')
        mats['old' if existing else 'new'][m] = d
    manifest = {
        'version': 1, 'kit': 'shut_shop',
        'note': "Unity (x, y, z) = Blender (-x, z, -y). SS_ShutShop is built in the cafe scene's own world metres (the shop's front wall is z 0, its door x 0), "
                "to the survey of 14 Nov 2026 (Logs/ShutShop/survey-2026-11-14_203045): stand it at the origin, unturned, and every child is in its place; 'at' is "
                "each child's own origin there (a leaf's is its hinge, a pane's paper its middle). Shut: everything shown but the Skylight_Lit_ glasses. Opened "
                "(storyboard 1, frame 9): the Paper_ children, LeaseBoard, Chain and Doorstep go, Skylight_Lit_ replaces Skylight_Day_, and SS_FasciaGhost gives "
                "way to the scene's own CK_Fascia. Textures by shut_shop_textures.py with the cafe's sign painter.",
        'pieces': pieces, 'materials': mats['new'], 'existing_materials': mats['old'],
    }
    os.makedirs(MODELS, exist_ok=True)
    with open(os.path.join(MODELS, 'shut_shop.json'), 'w', encoding='utf-8') as f:
        json.dump(manifest, f, indent=1, ensure_ascii=False)
    print('%d problem(s)' % len(problems))
    for p in problems:
        print('  PROBLEM', p)
    save_blend()
    return built, problems


BLEND = os.path.join(REPO, 'BlenderSource', 'ShutShop_v1.blend')


def save_blend():
    """The house keeps each kit's scene beside its script (BlenderSource/): the pieces as built, at the origin."""
    os.makedirs(os.path.dirname(BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    print('saved', os.path.relpath(BLEND, REPO))


# ----------------------------------------------------------------------------------------------- review renders
OAK_PHOTO = '/root/sb/ref/oak_veneer_01_color.jpg'       # the palette's own veneer, when this machine has a copy (review only)


def _textured():
    for name, (hexstr, smooth, tex, emission, _) in ss.MATERIALS.items():
        m = bpy.data.materials.get(name)
        if m is None or m.node_tree is None:
            continue
        bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if bsdf is None:
            continue
        if 'Specular IOR Level' in bsdf.inputs:
            bsdf.inputs['Specular IOR Level'].default_value = 0.25
        path = os.path.join(REPO, tex) if tex else (OAK_PHOTO if name == 'InteriorOak' else None)
        if path and os.path.exists(path):
            node = m.node_tree.nodes.new('ShaderNodeTexImage')
            node.image = bpy.data.images.load(path)
            node.extension = 'REPEAT' if name == 'InteriorOak' else 'EXTEND'
            if name == 'InteriorOak':
                mix = m.node_tree.nodes.new('ShaderNodeMixRGB')
                mix.blend_type = 'MULTIPLY'
                mix.inputs[0].default_value = 1.0
                mix.inputs[2].default_value = (*fb.rgb('#F0E6CF'), 1)
                m.node_tree.links.new(node.outputs['Color'], mix.inputs[1])
                m.node_tree.links.new(mix.outputs['Color'], bsdf.inputs['Base Color'])
            else:
                m.node_tree.links.new(node.outputs['Color'], bsdf.inputs['Base Color'])
        if name == 'InteriorGlass':
            bsdf.inputs['Alpha'].default_value = 0.10
            bsdf.inputs['Roughness'].default_value = 0.05
            try:
                m.surface_render_method = 'BLENDED'
            except Exception:
                pass
        if emission:
            bsdf.inputs['Emission Color'].default_value = (*fb.rgb(emission), 1)
            bsdf.inputs['Emission Strength'].default_value = 4.0


def _sun(az, el, energy, col, soft=3.0):
    l = bpy.data.lights.new('sun', 'SUN')
    l.energy = energy
    l.color = fb.rgb(col)
    l.angle = math.radians(soft)
    o = bpy.data.objects.new('sun', l)
    bpy.context.scene.collection.objects.link(o)
    a, e = math.radians(az), math.radians(el)
    to_sun = Vector((math.cos(e) * math.sin(a), math.cos(e) * math.cos(a), math.sin(e)))
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = (-to_sun).to_track_quat('-Z', 'Y')


def _world(hexstr, strength):
    w = bpy.data.worlds.new('w')
    bpy.context.scene.world = w
    try:
        w.use_nodes = True
    except Exception:
        pass
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (*fb.rgb(hexstr), 1)
    bg.inputs[1].default_value = strength


def _cam(pos, target, fov):
    """A camera from Unity world points."""
    cd = bpy.data.cameras.new('cam')
    cd.sensor_fit = 'VERTICAL'
    cd.sensor_height = 24.0
    cd.lens = 12.0 / math.tan(math.radians(fov) / 2)
    cd.clip_start = 0.02
    cd.clip_end = 300
    o = bpy.data.objects.new('cam', cd)
    o.location = ss.U(*pos)
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = (ss.U(*target) - ss.U(*pos)).to_track_quat('-Z', 'Y')
    bpy.context.scene.collection.objects.link(o)
    bpy.context.scene.camera = o
    return o


def _shot(path, w, h, samples=40, exposure=-0.3):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 4
    sc.render.threads_mode = 'FIXED'
    sc.render.threads = 2
    sc.render.resolution_x = w
    sc.render.resolution_y = h
    sc.render.resolution_percentage = 100
    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.look = 'None'
    sc.view_settings.exposure = exposure
    sc.render.image_settings.file_format = 'PNG'
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def _standin(name, bm, hexstr, rough=0.85, alpha=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    m = fb.material('REVIEW_' + hexstr.lstrip('#') + ('_glass' if alpha else ''), hexstr, rough)
    if alpha is not None and m.node_tree is not None:
        bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if bsdf is not None:
            bsdf.inputs['Alpha'].default_value = alpha
            bsdf.inputs['Roughness'].default_value = 0.05
    me.materials.append(m)
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def shop_standin():
    """The shop's own front, sides and ground as plain boxes from the survey, so the set is seen where it stands."""
    sage, glass, oak, dark, plaster = '#42614C', '#B2D6C9', '#987146', '#2A3A33', '#D9C9A6'
    B = ss.ubox
    # the front: bulkhead, head, transom bar, posts and bars (z -0.27..0.03), the oak sill, the glass
    for side in (-1, 1):
        def X(a, b):
            return (min(side * a, side * b), max(side * a, side * b))
        _standin('bulkhead', B(*X(1.15, 7.62), 0.0, 0.88, -0.27, 0.03), sage)
        _standin('head', B(*X(1.15, 7.62), 3.01, 3.19, -0.27, 0.03), sage)
        _standin('transom', B(*X(1.27, 7.33), 2.59, 2.69, -0.21, -0.08), sage)
        _standin('sill', B(*X(1.15, 7.43), 0.72, 0.82, -0.30, 0.13), oak)
        for a, b in ((1.15, 1.28), (2.76, 2.84), (4.33, 4.47), (5.86, 5.94), (7.33, 7.62)):
            _standin('post', B(*X(a, b), 0.0, 3.19, -0.27, 0.03), sage)
        _standin('glass', B(*X(1.27, 7.34), 0.92, 3.02, -0.148, -0.142), glass, 0.05, alpha=0.10)
    _standin('door head', B(-1.15, 1.15, 3.07, 3.19, -0.27, 0.03), sage)
    # the west side: tan wall behind, glazed in front
    _standin('west wall', B(-7.64, -7.40, 0.0, 3.20, 12.68, 18.24), plaster)
    _standin('west bulkhead', B(-7.67, -7.37, 0.0, 0.88, -0.14, 12.70), sage)
    _standin('west head', B(-7.67, -7.37, 3.01, 3.19, -0.14, 12.70), sage)
    _standin('west transom', B(-7.61, -7.48, 2.59, 2.69, 0.0, 12.66), sage)
    _standin('west sill', B(-7.72, -7.30, 0.72, 0.82, 0.0, 12.66), oak)
    for a, b in ((12.62, 12.70), (10.53, 10.62), (8.38, 8.52), (6.28, 6.37), (4.12, 4.27), (2.06, 2.14), (-0.14, 0.07)):
        _standin('west post', B(-7.67, -7.37, 0.0, 3.19, a, b), sage)
    _standin('west glass', B(-7.55, -7.54, 0.92, 3.02, 0.04, 12.66), glass, 0.05, alpha=0.10)
    # the east side and the back
    _standin('east low', B(7.40, 7.64, 0.0, 0.86, -0.13, 18.13), dark)
    _standin('east head', B(7.40, 7.64, 2.88, 3.20, -0.13, 18.13), dark)
    for a, b in ((-0.13, 0.08), (2.52, 2.68), (4.22, 4.38), (5.02, 5.18), (6.82, 6.98), (9.02, 9.18), (12.12, 12.28), (15.12, 15.28), (17.92, 18.13)):
        _standin('east post', B(7.40, 7.64, 0.0, 3.20, a, b), dark)
    for a, b in ((2.92, 4.08), (5.09, 6.90), (16.38, 18.13)):
        _standin('east pier', B(7.41, 7.63, 0.78, 2.80, a, b), plaster)
    _standin('east glass', B(7.51, 7.53, 0.78, 2.88, 0.0, 16.45), glass, 0.05, alpha=0.10)
    _standin('back', B(-7.53, 7.53, 0.0, 3.20, 18.0, 18.24), plaster)
    # the ground: the apron and the pavement, the street
    _standin('floor inside', B(-7.4, 7.4, -0.02, 0.0, 0.0, 18.0), '#8A6E55')
    _standin('pavement', B(-9.5, 9.5, -0.04, -0.001, -4.5, 20.5), '#B9A483')
    _standin('street', B(-40, 40, -0.12, -0.05, -40, 40), '#4A4743')


def review(folder, width=960, which=None, opened=False):
    os.makedirs(folder, exist_ok=True)
    fb.clear_scene()
    built = ss.build()
    root = built['SS_ShutShop']
    ghost = built['SS_FasciaGhost']
    # where CK_Fascia stands: (0, 2.625, -0.257), turned to the street, 0.761
    ghost.location = ss.U(0.0, 2.625, -0.257)
    ghost.rotation_euler = (0, 0, math.radians(180))
    ghost.scale = (0.761, 0.761, 0.761)
    for c in root.children:
        if c.name.startswith('Skylight_Lit_'):
            c.hide_render = not opened
        if c.name.startswith('Skylight_Day_'):
            c.hide_render = opened
        if opened and (c.name.startswith('Paper_') or c.name in ('LeaseBoard', 'Chain', 'Doorstep')):
            c.hide_render = True
    ghost.hide_render = opened
    shop_standin()
    _textured()
    _world('#DCE6EE', 0.9)
    _sun(200, 44, 3.2, '#FFF3E0')            # from the south-south-west, as the morning's is on the front
    h = int(width * 9 / 16)
    shots = {
        '1-from-the-pitch': ((-1.52, 1.62, -13.95), (0.0, 1.7, 0.0), 30),
        '2-the-door': ((0.3, 1.62, -3.6), (0.0, 1.55, 0.0), 52),
        '3-the-fascia': ((0.2, 1.9, -2.7), (0.0, 2.85, -0.26), 36),
        '4-west-half': ((-4.3, 1.62, -5.6), (-4.3, 1.75, 0.0), 58),
        '5-chain': ((0.22, 1.32, -0.95), (0.0, 1.16, -0.2), 30),
        '6-roof-view': ((-1.2, 9.5, -22.0), (0.0, 1.6, 2.0), 28),
        '7-roof-high': ((-9.0, 16.0, -9.0), (0.5, 3.2, 9.0), 40),
        '8-south-west-corner': ((-13.0, 1.7, -6.5), (-6.5, 1.8, 3.0), 55),
        '9-doorstep': ((0.9, 1.3, -1.9), (0.45, 0.25, -0.3), 40),
        '10-a-pane-close': ((-3.6, 1.62, -2.2), (-3.6, 1.9, 0.0), 58),
        '11-east-side': ((13.0, 1.7, 8.0), (7.5, 1.8, 8.0), 65),
    }
    for name, (pos, tgt, fov) in shots.items():
        if which and name not in which:
            continue
        _cam(pos, tgt, fov)
        _shot(os.path.join(folder, name + ('-opened' if opened else '') + '.png'), width, h)
    return folder


if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    mode = argv[0] if argv else 'export'
    if mode == 'export':
        _, problems = export()
        sys.exit(1 if problems else 0)
    if mode == 'blend':                      # the .blend alone, without writing the models again
        fb.clear_scene()
        ss.build()
        save_blend()
        sys.exit(0)
    review(argv[1], int(argv[2]) if len(argv) > 2 else 960, argv[3].split(',') if len(argv) > 3 and argv[3] else None, opened=(mode == 'review-opened'))
