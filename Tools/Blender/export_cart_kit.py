"""
Exports Ace's cart (cart_kit.py) to Assets/Art/Models/Cart/ with its manifest, after the audit; `review` renders it.

  python Tools/Blender/export_cart_kit.py export            (bpy module, or: blender -b --python ... -- export)
  python Tools/Blender/export_cart_kit.py review <folder> [width]

The manifest (cart_kit.json) is the house's: pieces with sizes, triangles, children and empties; materials with colour
and smoothness, the new ones and the project's own. Unity side: Assets/Editor/CartKitSteps.cs.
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
import cart_kit as ck  # noqa: E402

MODELS = os.path.join(REPO, 'Assets', 'Art', 'Models', 'Cart')
WHAT = {
    'CT_Cart': "Ace's barrow, 2.20 x 0.80 m top at 0.92 m: framed cabinet on a steel chassis, two 26 in spoked wheels at the repair end, legs and ash handles at the coffee end, the painted name board and the price slate on the customers' side, Ace's shelf (water, beans, toolbox, parts drawers), the parasol's pole, the lantern, the bench lamp",
    'CT_LeverMachine': 'a one-group lever espresso machine, 200 x 270 mm on the top, 390 mm to the boiler cap (a 100 mm cup stands under its spout): enamel base with the brass line, chrome boiler, gauge, sight glass, group, steam wand; the lever and the portafilter are children',
    'CT_Tin': "the cash tin, 200 x 140 x 94 mm: enamel green, a brass lid on its hinge with a coin slot",
    'CT_CoinSaucer': 'a brass saucer with three coins, 116 mm',
    'CT_Basket': 'a wire basket, 300 x 230 x 66 mm, with a felt pad: where a broken thing waits',
}


def tris(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons) if ob.type == 'MESH' else 0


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
    st = fb.stats(root)
    piece = {
        'name': root.name, 'what': WHAT[root.name], 'tris': sum(tris(o) for o in meshes), 'size': [st['size'][0], st['size'][2], st['size'][1]],
        'origin': 'bottom centre', 'front': "the customers' side faces Unity +Z" if root.name == 'CT_Cart' else 'the operator side faces Unity +Z',
        'materials': sorted({m.name for o in meshes for m in o.data.materials}),
        'children': [{'name': c.name, 'tris': tris(c), 'at': [round(-c.location.x, 4), round(c.location.z, 4), round(-c.location.y, 4)]}
                     for c in root.children_recursive if c.type == 'MESH'],
        'empties': {c.name: [round(-c.location.x, 4), round(c.location.z, 4), round(-c.location.y, 4)]
                    for c in root.children_recursive if c.type == 'EMPTY'},
    }
    return piece, problems


def export():
    fb.clear_scene()
    built = ck.build()
    pieces, problems = [], []
    for name, root in built.items():
        piece, pr = describe(root)
        pieces.append(piece); problems += pr
        path = os.path.join(MODELS, name + '.fbx')
        if root.children:
            fb.export_fbx_tree(root, path, object_types={'MESH', 'EMPTY'})
        else:
            fb.export_fbx(root, path)
        print('%-16s %5d tris  %s  -> %s' % (name, piece['tris'], piece['size'], os.path.relpath(path, REPO)))
    used = sorted({m for p in pieces for m in p['materials']})
    mats = {'new': {}, 'old': {}}
    for m in used:
        hexstr, smooth, tex, emission, existing = ck.MATERIALS[m]
        d = {'hex': hexstr.lstrip('#'), 'smoothness': smooth, 'metallic': 0.0}
        if tex: d['texture'] = tex
        if emission: d['emission'] = emission.lstrip('#')
        mats['old' if existing else 'new'][m] = d
    manifest = {
        'version': 1, 'kit': 'cart_kit',
        'note': "Unity (x, y, z) = Blender (-x, z, -y); 'at' and the empties are in Unity's frame, under the piece's root. "
                "Built by Tools/Blender/cart_kit.py to storyboard 1 (14 Nov 2026); textures by cart_kit_textures.py with the cafe's sign painter. "
                "CT_Cart: show Parasol_Open or Parasol_Furled, never both; Glow_Lantern and Glow_Lamp are the lit glasses; the Seat_ empties are where the game's own "
                "stage, basket, tin, saucer, cups and machine sit (the machine turned 180 degrees so it faces Ace); the Stand_ empties are where people stand.",
        'pieces': pieces, 'materials': mats['new'], 'existing_materials': mats['old'],
    }
    os.makedirs(MODELS, exist_ok=True)
    with open(os.path.join(MODELS, 'cart_kit.json'), 'w', encoding='utf-8') as f:
        json.dump(manifest, f, indent=1, ensure_ascii=False)
    print('%d problem(s)' % len(problems))
    for p in problems:
        print('  PROBLEM', p)
    save_blend()
    return built, problems


BLEND = os.path.join(REPO, 'BlenderSource', 'CartKit_v1.blend')


def save_blend():
    """The house keeps each kit's scene beside its script (BlenderSource/): the pieces as built, at the origin."""
    os.makedirs(os.path.dirname(BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    print('saved', os.path.relpath(BLEND, REPO))


# ----------------------------------------------------------------------------------------------- review renders
def _textured():
    for name, (hexstr, smooth, tex, emission, _) in ck.MATERIALS.items():
        m = bpy.data.materials.get(name)
        if m is None or m.node_tree is None:
            continue
        bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if bsdf is None:
            continue
        if 'Specular IOR Level' in bsdf.inputs:
            bsdf.inputs['Specular IOR Level'].default_value = 0.25
        if tex and os.path.exists(os.path.join(REPO, tex)):
            node = m.node_tree.nodes.new('ShaderNodeTexImage')
            node.image = bpy.data.images.load(os.path.join(REPO, tex))
            node.extension = 'EXTEND'
            m.node_tree.links.new(node.outputs['Color'], bsdf.inputs['Base Color'])
        if emission:
            bsdf.inputs['Emission Color'].default_value = (*fb.rgb(emission), 1)
            bsdf.inputs['Emission Strength'].default_value = 4.0


def _sun(az, el, energy, col, soft=3.0):
    l = bpy.data.lights.new('sun', 'SUN'); l.energy = energy; l.color = fb.rgb(col); l.angle = math.radians(soft)
    o = bpy.data.objects.new('sun', l); bpy.context.scene.collection.objects.link(o)
    a, e = math.radians(az), math.radians(el)
    to_sun = Vector((math.cos(e) * math.sin(a), math.cos(e) * math.cos(a), math.sin(e)))
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = (-to_sun).to_track_quat('-Z', 'Y')


def _world(hexstr, strength):
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w
    try: w.use_nodes = True
    except Exception: pass
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (*fb.rgb(hexstr), 1); bg.inputs[1].default_value = strength


def _cam(pos, target, fov):
    cd = bpy.data.cameras.new('cam'); cd.sensor_fit = 'VERTICAL'; cd.sensor_height = 24.0
    cd.lens = 12.0 / math.tan(math.radians(fov) / 2); cd.clip_start = 0.02; cd.clip_end = 200
    o = bpy.data.objects.new('cam', cd); o.location = pos
    o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = (Vector(target) - Vector(pos)).to_track_quat('-Z', 'Y')
    bpy.context.scene.collection.objects.link(o); bpy.context.scene.camera = o
    return o


def _shot(path, w, h, samples=40, exposure=-0.3):
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples
    sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.render.threads_mode = 'FIXED'; sc.render.threads = 2
    sc.render.resolution_x = w; sc.render.resolution_y = h; sc.render.resolution_percentage = 100
    sc.view_settings.view_transform = 'Standard'; sc.view_settings.look = 'None'; sc.view_settings.exposure = exposure
    sc.render.image_settings.file_format = 'PNG'; sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def review(folder, width=960, which=None):
    os.makedirs(folder, exist_ok=True)
    fb.clear_scene()
    built = ck.build()
    cart = built['CT_Cart']
    seat = {c.name: c.location.copy() for c in cart.children if c.type == 'EMPTY'}
    for c in cart.children:
        if c.name == 'Parasol_Furled':
            c.hide_render = True
    m = built['CT_LeverMachine']; m.location = seat['Seat_Machine']; m.rotation_euler = (0, 0, math.radians(180))
    built['CT_Tin'].location = seat['Seat_Tin']; built['CT_Tin'].rotation_euler = (0, 0, math.radians(180))
    built['CT_CoinSaucer'].location = seat['Seat_Saucer']
    built['CT_Basket'].location = seat['Seat_Basket']
    # review-only stand-ins for the game's own things: the bench stage and the cup stack
    def standin(name, a, b, hexstr):
        import bmesh
        bm = fb.zbox(a[0], b[0], a[1], b[1], a[2], b[2]); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
        me.materials.append(fb.material('REVIEW_' + name, hexstr, 0.9)); o = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(o); return o
    s = seat['Seat_Stage']
    standin('stage', (s.x - 0.25, s.y - 0.17, s.z), (s.x + 0.25, s.y + 0.19, s.z + 0.006), '#758AA6')
    standin('toolrest', (s.x + 0.27, s.y - 0.12, s.z), (s.x + 0.35, s.y + 0.12, s.z + 0.016), '#4E4B47')
    cu = seat['Seat_Cups']
    for k in range(5):
        import bmesh
        bm = fb.cylinder((cu.x, cu.y, cu.z + 0.045 + k * 0.012), 0.036, 0.09, 10, radius_top=0.044)
        me = bpy.data.meshes.new('cup'); bm.to_mesh(me); bm.free(); me.materials.append(fb.material('REVIEW_cup', '#E8D9B3', 0.9))
        bpy.context.scene.collection.objects.link(bpy.data.objects.new('cup', me))
    # ...and the game's 100 mm paper cup on the machine's grate, under the spout (the machine is turned half round)
    mc = m.location + Vector((-ck.CUP_SEAT[0], -ck.CUP_SEAT[1], ck.CUP_SEAT[2]))
    bm = fb.cylinder((mc.x, mc.y, mc.z + 0.050), 0.030, 0.100, 12, radius_top=0.041)
    me = bpy.data.meshes.new('cup under the group'); bm.to_mesh(me); bm.free(); me.materials.append(fb.material('REVIEW_cup', '#E8D9B3', 0.9))
    bpy.context.scene.collection.objects.link(bpy.data.objects.new('cup under the group', me))
    floor = standin('floor', (-30, -30, -0.02), (30, 30, 0.0), '#B9AE9C')
    _textured(); _world('#DCE6EE', 0.9); _sun(215, 42, 3.2, '#FFF3E0')
    h = int(width * 9 / 16)
    shots = {
        '1-customers-side': ((-2.9, -4.3, 2.35), (0.25, 0.0, 1.12), 30),
        '2-aces-side': ((2.6, 4.3, 2.3), (0.2, 0.0, 1.10), 30),
        '3-first-person': ((0.05, 1.02, 1.72), (0.0, -1.6, 0.86), 62),
        '4-overhead': ((0.2, 9.6, 7.6), (0.2, -0.6, 0.7), 22),
        '5-machine': ((-0.50, 0.95, 1.46), (-0.76, 0.03, 1.14), 34),
        '8-machine-side': ((-1.75, 0.16, 1.16), (-0.76, 0.10, 1.13), 20),
        '6-board': ((-0.35, -2.9, 0.95), (-0.35, 0.0, 0.66), 26),
        '7-handle-end': ((-4.6, -1.5, 1.7), (-0.6, 0.0, 0.95), 24),
    }
    for name, (pos, tgt, fov) in shots.items():
        if which and name not in which:
            continue
        _cam(pos, tgt, fov); _shot(os.path.join(folder, name + '.png'), width, h)
    return folder


if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    mode = argv[0] if argv else 'export'
    if mode == 'export':
        _, problems = export()
        sys.exit(1 if problems else 0)
    if mode == 'blend':                      # the .blend alone, without writing the models again
        fb.clear_scene()
        ck.build()
        save_blend()
        sys.exit(0)
    review(argv[1], int(argv[2]) if len(argv) > 2 else 960, argv[3].split(',') if len(argv) > 3 else None)
