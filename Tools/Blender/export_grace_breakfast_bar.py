"""
Build Grace's breakfast bar (grace_breakfast_bar.py, 7 Nov 2026, Round 3 item 3.3) and write its FBX over the 9 Oct island's,
the manifest Grace's cover 1 reads (grace_cover.json: both pieces, the bar's new size and triangles, the boxes as before),
and the .blend.

Only GH_KitchenIsland.fbx is written: the boxes at the foot of her bed (GH_BoxStack) are unchanged, so their FBX on his Mac
stays as it is; they are built here (from grace_cover.py, as before) only so the manifest carries both pieces as built.

Headless:  blender -b --python Tools/Blender/export_grace_breakfast_bar.py [-- <fbx folder> <blend path>]
With bpy:  python Tools/Blender/export_grace_breakfast_bar.py [-- <fbx folder> <blend path>]
Defaults: Assets/Art/Models/GraceHouse/ and BlenderSource/GraceBreakfastBar_v1.blend.
Then in Unity: Fixit Fidget > Night > Grace's cover 1 - Import and check the pieces (the models only), then
Fixit Fidget > Night > Break-ins 8 - Grace's cover: her breakfast bar, the boxes, real colliders (scene), and save the scene.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import fixit_blender as fb  # noqa: E402
import grace_breakfast_bar as gb  # noqa: E402
import grace_house as gh  # noqa: E402

REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
fbx_dir = args[0] if len(args) > 0 else os.path.join(REPO, 'Assets', 'Art', 'Models', 'GraceHouse')
blend_path = args[1] if len(args) > 1 else os.path.join(REPO, 'BlenderSource', 'GraceBreakfastBar_v1.blend')

# Where the map says the bar stands (GraceHouseMap.Furniture "her breakfast bar", X 2.45-3.55, Y 2.47-3.10) around its middle
# (GraceCoverSteps BarX 3.00, BarY 2.785): Break-ins 8 refuses a piece more than 3 cm off it, so the export checks it first.
MAP_X, MAP_Y = (2.45, 3.55), (2.47, 3.10)
BAR_X, BAR_Y = 3.00, 2.785

fb.clear_scene()
results = gb.build_all()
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
    if ob.name == 'GH_KitchenIsland':
        # Blender +X is plan +X; Blender -Y is plan +Y (the street): plan X = BarX + x, plan Y = BarY - y
        (x0, y0, _), (x1, y1, _) = r['min'], r['max']
        plan = (BAR_X + x0, BAR_X + x1, BAR_Y - y1, BAR_Y - y0)
        off = max(abs(plan[0] - MAP_X[0]), abs(plan[1] - MAP_X[1]), abs(plan[2] - MAP_Y[0]), abs(plan[3] - MAP_Y[1]))
        print('the bar in plan: X %.3f-%.3f, Y %.3f-%.3f (the map: X %.2f-%.2f, Y %.2f-%.2f): %.1f mm off' % (
            plan + MAP_X + MAP_Y + (off * 1000,)))
        if off > .01:
            problems += 1
            print('OFF THE MAP: Break-ins 8 would refuse it (3 cm), and her ways are checked against the map')
        fb.export_fbx(ob, os.path.join(fbx_dir, ob.name + '.fbx'))
    sx, sy, sz = r['size']
    pieces.append({
        'name': ob.name, 'room': r['room'], 'what': r['what'], 'tris': r['tris'],
        'size': [sx, sz, sy], 'bottom': r['min'][2], 'back': r['max'][1],
        'materials': r['materials'], 'islands': r['islands'],
    })
    print('%-20s %5d tris  %s  %d island(s)  materials %s' % (ob.name, r['tris'], r['size'], r['islands'], ', '.join(r['materials'])))
x = 0.0
for r in results:
    ob = r['object']
    ob.location = (x + r['size'][0] / 2, 0.0, 0.0)
    x += r['size'][0] + .5
os.makedirs(os.path.dirname(blend_path), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=blend_path, compress=True)
# Version 2 (7 Nov 2026): the island is her breakfast bar (grace_breakfast_bar.py); the boxes as in version 1.
manifest = {'version': 2, 'pieces': pieces,
            'grace_materials': {k: {'hex': v[0].lstrip('#'), 'smoothness': v[1]} for k, v in gh.GH_MATERIALS.items()}}
os.makedirs(fbx_dir, exist_ok=True)
with open(os.path.join(fbx_dir, 'grace_cover.json'), 'w') as fh:
    json.dump(manifest, fh, indent=1)
print('%d pieces in the manifest, %d triangles; GH_KitchenIsland.fbx in %s; blend %s; %d problem(s)' % (
    len(pieces), sum(p['tris'] for p in pieces), fbx_dir, blend_path, problems))
