"""
Build the café's four looks-only pieces (cafe_decor.py, 7 Nov 2026) and write one FBX per piece for Unity, the .blend, and a
manifest Furniture 4 reads (cafe_decor.json, the café kit's format: each piece's size in Unity axes (across, up, deep), bottom,
back, triangles, materials and islands as built, its rules' box, origin and collider; the new CF_ materials with their colours
and smoothness, and the project's own named for reference).

THE FIT AUDIT (beside the floating-parts audit): every piece must stand inside the box the furniture rules give it
(FurnitureRulesCheck's Rug, PlantStand, FloorLamp, Bookshelf; Furniture 4's colliders): across and deep within 2 mm, and its
solid parts (everything but leaves) no taller than the box; nothing below the floor. A miss is a problem: the model and the
rules would disagree about where the piece is.

With bpy:  python3 Tools/Blender/export_cafe_decor.py [-- <fbx folder> <blend path>]
Defaults:  Assets/Art/Models/CafeKit/ and BlenderSource/CafeDecor_v1.blend in the repository.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import fixit_blender as fb  # noqa: E402
import cafe_decor as cd  # noqa: E402

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
fbx_dir = args[0] if len(args) > 0 else os.path.join(REPO, 'Assets', 'Art', 'Models', 'CafeKit')
blend_path = args[1] if len(args) > 1 else os.path.join(REPO, 'BlenderSource', 'CafeDecor_v1.blend')

FOLIAGE = {'DC_Leaf', 'CF_LeafLight', 'CF_LeafDark'}


def solid_extent(ob):
    """The bounds of everything that isn't a leaf (the collider's part), as (min, max) per axis: leaves overhang freely, as
    the café's own plants' foliage does round their pots' capsules."""
    me = ob.data
    lo, hi = [1e9] * 3, [-1e9] * 3
    for poly in me.polygons:
        name = me.materials[poly.material_index].name if me.materials else ''
        if name in FOLIAGE:
            continue
        for vi in poly.vertices:
            co = me.vertices[vi].co
            for k in range(3):
                lo[k] = min(lo[k], co[k])
                hi[k] = max(hi[k], co[k])
    return [round(v, 4) for v in lo], [round(v, 4) for v in hi]


fb.clear_scene()
results = cd.build_all()
pieces = []
problems = 0
for r in results:
    ob = r['object']
    if r['floating']:
        problems += 1
        print('FLOATING', ob.name, r['floating'])
    degenerate = sum(1 for poly in ob.data.polygons if poly.area < 1e-9)
    if degenerate:
        problems += 1
        print('DEGENERATE', ob.name, degenerate, 'face(s) with no area')
    if r['min'][2] < -0.0005:
        problems += 1
        print('BELOW THE FLOOR', ob.name, r['min'][2])
    across, up, deep = r['box']
    sx, sy, sz = r['size']
    lo, hi = solid_extent(ob)
    top = hi[2]
    fits = hi[0] - lo[0] <= across + 0.002 and hi[1] - lo[1] <= deep + 0.002 and top <= up + 0.002
    centred = abs(lo[0] + hi[0]) < 0.004 and abs(lo[1] + hi[1]) < 0.004
    if not fits or not centred:
        problems += 1
        print('OUTSIDE ITS BOX', ob.name, 'solid', lo, hi, 'box', r['box'], 'centred', centred)
    overhang = round(max(0.0, (sx - across) / 2, (sy - deep) / 2), 3)
    fb.export_fbx(ob, os.path.join(fbx_dir, ob.name + '.fbx'))
    entry = {
        'name': ob.name, 'group': r['group'], 'what': r['what'], 'stretch': False, 'tris': r['tris'],
        'size': [sx, sz, sy],                       # Unity's axes: across, up, deep
        'solidTop': top,                            # the highest point that isn't a leaf
        'solid': [round(hi[0] - lo[0], 3), round(top, 3), round(hi[1] - lo[1], 3)],   # what's solid, Unity axes
        'leavesOverhang': overhang,                 # how far leaves reach past the box's sides (not solid)
        'box': [across, up, deep],                  # the rules' box (FurnitureRulesCheck; Furniture 4's collider)
        'bottom': r['min'][2],
        'back': r['max'][1],
        'materials': r['materials'], 'islands': r['islands'],
        'origin': r['origin'], 'collider': r['collider'],
        'references': cd.REFERENCES.get(ob.name, []),
    }
    pieces.append(entry)
    print('%-15s %5d tris  size %s  solid %s..%s  box %s  leaves overhang %.3f' % (ob.name, r['tris'], r['size'], lo, hi, r['box'], overhang))

materials = {name: {'hex': h.lstrip('#'), 'smoothness': s, 'metallic': 0.0, 'why': why} for name, (h, s, why) in cd.CF_MATERIALS.items()}
existing = {name: {'hex': h.lstrip('#'), 'smoothness': s, 'metallic': 0.0, 'use': why} for name, (h, s, why) in cd.EXISTING.items()}

# Lay the pieces out in the .blend so they can be looked at (the FBX files went out from the origin).
x = 0.0
for r in results:
    ob = r['object']
    w = r['size'][0]
    ob.location = (x + w / 2, 0.0, 0.0)
    x += w + 0.5
os.makedirs(os.path.dirname(blend_path), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=blend_path, compress=True)
manifest = {'version': 1, 'kit': 'cafe_decor',
            'note': 'Unity (x, y, z) = Blender (-x, z, -y); the front of each piece faces Unity +Z as built. Looks only: no seats.',
            'pieces': pieces, 'materials': materials, 'existing_materials': existing}
os.makedirs(fbx_dir, exist_ok=True)
with open(os.path.join(fbx_dir, 'cafe_decor.json'), 'w') as fh:
    json.dump(manifest, fh, indent=1)
print('%d pieces, %d triangles; FBX in %s; blend %s; %d problem(s)' % (
    len(pieces), sum(p['tris'] for p in pieces), fbx_dir, blend_path, problems))
sys.exit(1 if problems else 0)
