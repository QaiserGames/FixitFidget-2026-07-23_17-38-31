"""
Exports Grace's new furniture (grace_home_furniture.py) to Assets/Art/Models/GraceHome/ after the audit, with its manifest
(grace_home_furniture.json: the pieces, the materials with their pictures, the finishes) and the .blend.

  python Tools/Blender/export_grace_home_furniture.py            (bpy module, or: blender -b --python ... -- export)
  python Tools/Blender/export_grace_home_furniture.py blend      (the .blend alone)

Every piece is audited (nothing floating more than 2 mm from the rest, no degenerate face) before it is written; the run
ends with "0 problem(s)" or lists them and exits 1. The pictures come from grace_home_textures.py (run it first).
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from PIL import Image  # noqa: E402

import fixit_blender as fb  # noqa: E402
import grace_home_furniture as gf  # noqa: E402
import grace_home_textures as gt  # noqa: E402

MODELS = os.path.join(REPO, 'Assets', 'Art', 'Models', 'GraceHome')
TEXTURES = os.path.join(REPO, 'Assets', 'Art', 'Textures', 'GraceHome')
BLEND = os.path.join(REPO, 'BlenderSource', 'GraceHome_Furniture_v1.blend')
TEX_PATH = 'Assets/Art/Textures/GraceHome/'


def tris(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def unity(v):
    """A Blender point or offset in Unity's frame (x, y, z) = Blender (-x, z, -y)."""
    return [round(-v[0], 4), round(v[2], 4), round(-v[1], 4)]


def footprint(name):
    """The plan entry a piece is built to, as words for the manifest."""
    plan = {'GHM_Bed': ('bed', 0), 'GHM_Sofa': ('the sofa', 0), 'GHM_DiningTable': ('dining table', 0), 'GHM_DiningChair': ('chair', 0),
            'GHM_Bookcase': ('bookcase', 0), 'GHM_Bureau': ('bureau', 0), 'GHM_BlanketChest': ('blanket chest', 0),
            'GHM_Boxes_A': ('boxes', 0), 'GHM_Boxes_B': ('boxes', 1), 'GHM_Boxes_C': ('boxes', 2)}
    if name not in plan:
        return None
    f = gf.F(*plan[name])
    return {'plan_entry': f[1], 'storey': f[0], 'x': [f[2], f[4]], 'y': [f[3], f[5]], 'height': f[6], 'kind': f[7]}


def describe(name, root, what, rests, cover):
    meshes = [root] + [c for c in root.children_recursive if c.type == 'MESH']
    problems = []
    floating = 0
    for ob in meshes:
        n, fl = fb.audit(ob)
        floating += len(fl)
        if fl:
            problems.append((ob.name, fl[:6]))
        degenerate = sum(1 for p in ob.data.polygons if p.area < 1e-9)
        if degenerate:
            problems.append((ob.name, '%d degenerate faces' % degenerate))
        if ob is root and min(v.co.z for v in ob.data.vertices) < -1e-6:
            problems.append((ob.name, 'below the floor'))
    xs, ys, zs = [], [], []
    for ob in meshes:
        mw = ob.matrix_world if ob is not root else None
        for v in ob.data.vertices:
            co = (ob.matrix_parent_inverse @ ob.matrix_basis @ v.co) if ob is not root else v.co
            xs.append(co.x); ys.append(co.y); zs.append(co.z)
    size = [round(max(xs) - min(xs), 3), round(max(ys) - min(ys), 3), round(max(zs) - min(zs), 3)]
    piece = {
        'name': name, 'what': what, 'frame': 'free', 'size': size, 'tris': sum(tris(o) for o in meshes),
        'materials': sorted({m.name for o in meshes for m in o.data.materials}),
        'children': [{'name': c.name, 'tris': tris(c), 'at_unity': unity(c.location), 'at': [round(c.location.x, 4), round(c.location.y, 4), round(c.location.z, 4)]}
                     for c in root.children_recursive if c.type == 'MESH'],
        'rests': rests, 'floating': floating,
        'origin': 'the bottom centre of the plan footprint it is built to; the front (the side a person uses) toward -Y (Unity +Z)',
        'bounds_min': [round(min(xs), 3), round(min(ys), 3), round(min(zs), 3)],
        'bounds_max': [round(max(xs), 3), round(max(ys), 3), round(max(zs), 3)],
    }
    fp = footprint(name)
    if fp:
        piece['footprint'] = fp
    if cover:
        piece['cover_top'] = cover
    return piece, problems


def picture_hex(fname):
    """A picture's average colour (sRGB hex), the stand-in colour of a textured material."""
    a = np.asarray(Image.open(os.path.join(TEXTURES, fname)).convert('RGB'), np.float32)
    m = a.reshape(-1, 3).mean(0)
    return '#%02X%02X%02X' % tuple(int(round(c)) for c in m)


def material_table(used):
    out = {}
    for name in sorted(set(used) | set(gt.FINISH_MATERIALS)):
        if name in gt.FINISH_MATERIALS:
            d = dict(gt.FINISH_MATERIALS[name])
            tex = d.pop('texture')
            entry = {'hex': (d.pop('hex') if 'hex' in d else picture_hex(tex)).lstrip('#'), 'smoothness': d.pop('smoothness'), 'metallic': 0.0,
                     'texture': TEX_PATH + tex}
            if 'normal' in d:
                entry['normal'] = TEX_PATH + d.pop('normal')
            for k in ('repeat_m', 'offset_m', 'tint', 'transparent', 'clamp'):
                if k in d:
                    v = d.pop(k)
                    entry[k] = [round(x, 4) for x in v] if isinstance(v, list) else v
            entry['new'] = True
            out[name] = entry
        else:
            hexstr, smooth, fam = gf.material_info(name)
            out[name] = {'hex': hexstr.lstrip('#'), 'smoothness': smooth, 'metallic': 0.0, 'new': fam == 'GHM',
                         'from': {'GH': 'grace_house.GH_MATERIALS', 'CAFE': 'grace_house.CAFE_MATERIALS (the cafe\'s, in Unity already)',
                                  'HK': 'house_kit.HK_MATERIALS', 'GHM': 'grace_home_furniture.GHM_MATERIALS'}[fam]}
    return out


def export():
    fb.clear_scene()
    built = gf.build()
    meta = {n: (w, r, c) for n, b, w, r, c in gf.PIECES}
    pieces, problems = [], []
    for name, root in built.items():
        what, rests, cover = meta[name]
        piece, pr = describe(name, root, what, rests, cover)
        pieces.append(piece)
        problems += pr
        path = os.path.join(MODELS, name + '.fbx')
        if root.children:
            fb.export_fbx_tree(root, path)
        else:
            fb.export_fbx(root, path)
        print('%-18s %5d tris  %-22s floating %d  -> %s' % (name, piece['tris'], piece['size'], piece['floating'], os.path.relpath(path, REPO)))
    for p in pieces:
        if p['name'] == 'GHM_Bed':
            p['quilt_asleep'] = ('GHM_Quilt_Asleep sits at GHM_Bed\'s own origin: offset (0, 0, 0), no turn (make it a child of '
                                 'the bed, or a sibling at the bed\'s pose). While she sleeps: Quilt (the child) off, GHM_Quilt_Asleep on '
                                 '(GraceAtHome.Quilt(asleep)).')
            p['her_pillow'] = {'local': [gf.SLEEPER_X, round(gf.PILLOW_Y, 3), round(gf.MATTRESS_TOP + .185, 3)],
                               'note': "her head on the bed's left pillow seen from its foot: plan east (her lamp's side), 0.37 m off the bed's middle line"}
        if p['name'] == 'GHM_Bureau':
            root = built['GHM_Bureau']
            slope = root['flap_slope_deg']
            p['flap'] = {'hinge_local': [0.0, round(-gf.BUREAU_D / 2, 3), gf.WRITE_Z], 'state': 'open (as exported), on its two lopers',
                         'close': 'turn Flap about its own X (the hinge, along the bureau) by -%.1f degrees in Blender (its free edge up and '
                                  'back onto the slope); the lopers stay out: say if she should keep it shut' % (180 - slope),
                         'open_depth': 'the open fall and its lopers reach %.3f m in front of the footprint' % (-(p['bounds_min'][1]) - gf.BUREAU_D / 2)}
            lx, ly = gf.desk_lamp_local()
            p['desk_lamp'] = {'local': [round(lx, 3), round(ly, 3), gf.BUREAU_H], 'note': "her desk lamp (H.lamps) stands here on the bureau's flat top"}
        if p['name'].startswith('GHM_Rug') or p['name'] == 'GHM_Runner_Hall':
            p['top_uv'] = 'the top face is mapped 0..1 onto its picture (u along local x, v along local y); the edges are the border\'s colour'
    used = sorted({m for p in pieces for m in p['materials']})
    manifest = {
        'version': 1, 'kit': 'grace_home_furniture', 'built_by': 'Tools/Blender/grace_home_furniture.py, grace_home_textures.py, export_grace_home_furniture.py',
        'note': ("Grace's new house (kit pass, 16 Nov 2026): Art B's furniture and finishes. Free-standing pieces: origin at the bottom centre of the "
                 "plan footprint they are built to (H.furniture), front toward -Y (Unity +Z); place each by its footprint and turn it to face into "
                 "the room. Sizes are [x, y, z] in the piece's own Blender frame (x across, y front to back, z up; Unity (x, y, z) = Blender (-x, z, -y)). "
                 "'at_unity' of a child is its pivot under the root in Unity's frame. Materials: 'new' ones are made from this table (URP Lit, metallic 0); "
                 "a textured one has a white base colour unless 'tint' is true (then the hex tints the grey-scale picture: the paints); 'repeat_m' is "
                 "the metres one tile covers (u, v): Unity tiling = 1 / repeat_m with world-metre UVs (floors: u = plan x, v = plan y; walls: u along the "
                 "wall, increasing to the right of someone facing it, v up from the storey's floor); 'offset_m' is where u = 0 and v = 0 must fall for a picture that has to line up (Unity offset = "
                 "-offset_m / repeat_m); 'clamp' pictures cover one face set (Clamp wrap); 'transparent' ones blend by their alpha. The coffee table is "
                 "GH_CoffeeTable as built (0.95 x 0.55 x 0.42: the plan's 0.55 x 0.95 x 0.42 turned a quarter)."),
        'pieces': pieces,
        'materials': material_table(used),
        'finishes': dict(gt.FINISHES),
        'finishes_by_room': gt.FINISHES_BY_ROOM,
        'ceiling': gt.CEILING,
        'for_art_a': {
            'GHM_StairRunner': 'the runner, 0.7 m wide: one tile is the whole width (its borders at u 0 and 0.7) and 0.7 m along; with the '
                               'runner\'s UVs in metres from its west edge (as grace_home_arch.py maps them) the borders land on its edges',
            'GHM_Tile_Splash': 'Delft tiles 0.145 m, 4 x 4 a tile: with v = 0 at the worktop (as grace_home_arch.py maps it) four whole rows fill 0.92 to 1.5 m',
            'GHM_Tile_Mint': 'the bath walls\' dado: 15 rows of 7.5 cm metro and the capping row, v 0 to 1.2 m from the floor (one tile high)',
            'GHM_Glass_Etched': 'frosted with clear etched lines, RGBA (alpha 0.62 frost, 0.10 clear), 0.2 m a tile',
            'GHM_Net': 'net lace, RGBA, mostly see-through (mean alpha 0.13), 0.3 m a tile',
        },
        'reused': {'GH_CoffeeTable': 'grace_house.coffee_table: 0.95 x 0.55 x 0.42 = the plan\'s coffee table (0.55 x 0.95 x 0.42) turned 90 degrees'},
    }
    os.makedirs(MODELS, exist_ok=True)
    with open(os.path.join(MODELS, 'grace_home_furniture.json'), 'w', encoding='utf-8') as f:
        json.dump(manifest, f, indent=1, ensure_ascii=False)
    print('%d problem(s)' % len(problems))
    for p in problems:
        print('  PROBLEM', p)
    save_blend()
    return built, problems


def save_blend():
    os.makedirs(os.path.dirname(BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    print('saved', os.path.relpath(BLEND, REPO))


if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    mode = argv[0] if argv else 'export'
    if mode == 'blend':
        fb.clear_scene()
        gf.build()
        save_blend()
        sys.exit(0)
    _, problems = export()
    sys.exit(1 if problems else 0)
