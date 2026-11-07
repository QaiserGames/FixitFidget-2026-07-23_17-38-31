"""
Build the crate's two things (stock_crate.py, 7 Nov 2026, Round 3 item a3) and write one FBX each where the game finds them by
their bare names (the root of a Resources folder: Assets/Data/Resources/StockCrate_Sleeve.fbx and StockCrate_Bag.fbx, so
Resources.Load("StockCrate_Sleeve") finds them, as Builder C's crate falls back to), the manifest the Unity step reads
(Assets/Art/Models/StockCrate/stock_crate.json: each piece's size and triangles as built, and the new materials' colours), and
the .blend.

Headless:  blender -b --python Tools/Blender/export_stock_crate.py [-- <fbx folder> <manifest folder> <blend path>]
With bpy:  python Tools/Blender/export_stock_crate.py [-- <fbx folder> <manifest folder> <blend path>]
Then in Unity: Fixit Fidget > Days > Crate 1 - The sleeve and the bag: import and check (the models only).
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import fixit_blender as fb  # noqa: E402
import stock_crate as sc  # noqa: E402

REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
fbx_dir = args[0] if len(args) > 0 else os.path.join(REPO, 'Assets', 'Data', 'Resources')
manifest_dir = args[1] if len(args) > 1 else os.path.join(REPO, 'Assets', 'Art', 'Models', 'StockCrate')
blend_path = args[2] if len(args) > 2 else os.path.join(REPO, 'BlenderSource', 'StockCrate_v1.blend')

fb.clear_scene()
results = sc.build_all()
pieces = []
problems = 0
for r in results:
    ob = r['object']
    if r['floating']:
        problems += 1
        print('FLOATING', ob.name, r['floating'])
    degenerate = sum(1 for poly in ob.data.polygons if poly.area < 1e-10)
    if degenerate:
        problems += 1
        print('DEGENERATE', ob.name, degenerate, 'face(s) with no area')
    if abs(r['min'][2]) > 1e-4:
        problems += 1
        print('NOT ON THE FLOOR', ob.name, r['min'][2])
    fb.export_fbx(ob, os.path.join(fbx_dir, ob.name + '.fbx'))
    sx, sy, sz = r['size']
    pieces.append({
        'name': ob.name, 'what': r['what'], 'tris': r['tris'], 'meshes': 1, 'children': [],
        'size': [sx, sz, sy], 'bottom': r['min'][2], 'materials': r['materials'], 'islands': r['islands'],
        'origin': 'the bottom centre', 'front': "Unity +z (Blender -y)",
    })
    print('%-18s %5d tris  %s  %d island(s)  materials %s' % (ob.name, r['tris'], r['size'], r['islands'], ', '.join(r['materials'])))
x = 0.0
for r in results:
    ob = r['object']
    ob.location = (x + r['size'][0] / 2, 0.0, 0.0)
    x += r['size'][0] + .1
os.makedirs(os.path.dirname(blend_path), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=blend_path, compress=True)
# "materials" first (the Unity step reads the first '"materials": {' it finds): the new SC_ ones it makes; the cafe's are
# listed after it for the record only (they already exist in Assets/Art/Materials/Cafe and are found there by name).
manifest = {
    'version': 1,
    'materials': {k: {'hex': v[0].lstrip('#'), 'smoothness': v[1], 'metallic': 0.0} for k, v in sc.OWN.items()},
    'pieces': pieces,
    'cafe_materials_used': {k: {'hex': v[0].lstrip('#'), 'why': v[2]} for k, v in sc.CAFE.items()},
    'note': 'Built by Tools/Blender/export_stock_crate.py (stock_crate.py). Loaded at run time by name: '
            'Resources.Load<GameObject>("StockCrate_Sleeve") and ("StockCrate_Bag"); Crate 1 also saves prefab variants of '
            'them in Assets/Art/Prefabs/StockCrate.',
}
os.makedirs(manifest_dir, exist_ok=True)
with open(os.path.join(manifest_dir, 'stock_crate.json'), 'w') as fh:
    json.dump(manifest, fh, indent=1)
print('%d pieces, %d triangles; FBX in %s; manifest in %s; blend %s; %d problem(s)' % (
    len(pieces), sum(p['tris'] for p in pieces), fbx_dir, manifest_dir, blend_path, problems))
