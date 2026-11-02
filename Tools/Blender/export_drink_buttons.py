"""
Build the drinks machine's six buttons and the names' rail (drink_buttons.py, v2, 2 Nov 2026; v1 26 Oct) and write one FBX per
drink (the cap with its picture as a child, for Unity), the rail's FBX, the .blend, and the manifest the Unity step reads
(DB2_DrinkButtons.json: each button's drink, picture and word, its size in Unity axes as built; the rail and the words' face
in the dispenser root's own frame; the DB2_ materials with their colours, and the names' strip's glow). The manifest is
written for Unity's JsonUtility: objects and arrays of objects, no dictionaries.

With bpy:  python3 Tools/Blender/export_drink_buttons.py [-- <fbx folder> <blend path>]
Defaults:  Assets/Art/Models/DrinkButtons/ and BlenderSource/DrinkButtons_v2.blend, from the repo root.
Unity:     Fixit Fidget > Drinks > Buttons 2 - The pictures that match the tickets, and the names under the caps
           (DrinkButtonsSteps.cs). v1's DB_Cap_<Name>.fbx and DB_DrinkButtons.json stay as they were, for Buttons 1.

Checks before anything is written: every island of a picture stands on the label (it reaches the label's face, or stands
on a piece that does), nothing of a cap or the rail floats (fb.audit), no face without area. A problem is printed and
counted; the files are still written (the review renders show it), and the last line says how many there were.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import fixit_blender as fb  # noqa: E402
import drink_buttons as db  # noqa: E402
import drink_pictures as dp  # noqa: E402  (drink_buttons put Tools/UI on the path)

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
fbx_dir = args[0] if len(args) > 0 else os.path.join(REPO, 'Assets', 'Art', 'Models', 'DrinkButtons')
blend_path = args[1] if len(args) > 1 else os.path.join(REPO, 'BlenderSource', 'DrinkButtons_v2.blend')

# The drink assets' names (Assets/AssetsPrefabs/Drinks/Drink_<X>.asset) for each paddle, as BeverageStationSetup has them.
ASSET_OF = {'Coffee': 'Coffee', 'Tea': 'Tea', 'Cocoa': 'HotChocolate', 'Espresso': 'Espresso', 'Americano': 'Americano',
            'Latte': 'Latte'}

fb.clear_scene()
results = db.build_all()
problems = 0


def stands_on_label(ob, touch=0.0002):
    """Every island of a picture stands on the label: it reaches back to the label's face (plates and strokes sink SINK
    into it), or it stands on an island that does (a coloured part on its plate, a detail on its part), the boxes
    touching within 0.2 mm. Returns the islands that float."""
    isl = fb.islands(ob)
    grounded = [hi[1] >= db.LABEL_FRONT - touch for lo, hi, _m, _n in isl]
    changed = True
    while changed:
        changed = False
        for i, (lo, hi, _m, _n) in enumerate(isl):
            if grounded[i]:
                continue
            for j, (lo2, hi2, _m2, _n2) in enumerate(isl):
                if grounded[j] and fb.gap((lo, hi), (lo2, hi2)) <= touch:
                    grounded[i] = changed = True
                    break
    return [(isl[i][2], round(isl[i][1][1] * 1000, 2)) for i in range(len(isl)) if not grounded[i]]


buttons = {}
rail_entry = None
for r in results:
    ob = r['object']
    degenerate = sum(1 for poly in ob.data.polygons if poly.area < 1e-10)
    if degenerate:
        problems += 1
        print('DEGENERATE', ob.name, degenerate, 'face(s) with no area')
    if ob.name.startswith(db.PREFIX + 'Picture_'):
        floating = stands_on_label(ob)
        if floating:
            problems += 1
            print('FLOATING', ob.name, floating)
    elif r['floating']:
        problems += 1
        print('FLOATING', ob.name, r['islands'], 'islands', r['floating'])
    sx, sy, sz = r['size']
    piece = {'name': ob.name, 'tris': r['tris'], 'across': sx, 'up': sz, 'deep': sy,   # Unity's axes: across, up, deep
             'front': r['min'][1], 'back': r['max'][1], 'materials': r['materials'], 'islands': r['islands']}
    print('%-24s %5d tris  %s  front %.4f  %d island(s)' % (ob.name, r['tris'], r['size'], r['min'][1], r['islands']))
    if r['name'] == 'Rail':
        rail_entry = piece
        continue
    name = r['name']
    if name not in buttons:
        kind = dp.KIND_OF_PADDLE[name]
        d = dp.DRINKS[kind]
        i = db.DRINKS.index(name)
        buttons[name] = {'paddle': name, 'kind': kind, 'icon': d['icon'], 'drink': ASSET_OF[name], 'drinkName': d['name'],
                         'word': d['word'], 'index': i, 'x': round(db.machine_place(i)[0], 4),
                         'colour': dp.PALETTE[dp.DRINK_COLOUR[kind]][0].lstrip('#'), 'cap': None, 'picture': None}
    buttons[name]['cap' if ob.name.startswith(db.PREFIX + 'Cap_') else 'picture'] = piece

for name in db.DRINKS:
    cap = bpy.data.objects[db.PREFIX + 'Cap_' + name]
    fb.export_fbx_tree(cap, os.path.join(fbx_dir, '%sCap_%s.fbx' % (db.PREFIX, name)))
rail = bpy.data.objects[db.PREFIX + 'NameRail']
fb.export_fbx(rail, os.path.join(fbx_dir, db.PREFIX + 'NameRail.fbx'))

# lay the caps out in the .blend as on the machine, so they can be looked at (the FBX went out from the origin)
for i, name in enumerate(db.DRINKS):
    bpy.data.objects[db.PREFIX + 'Cap_' + name].location = db.machine_place(i)
os.makedirs(os.path.dirname(blend_path), exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=blend_path, compress=True)

face = db.rail_face()
(fy, fz), tilt = face['mid'], face['tilt']
manifest = {
    'version': 2, 'kit': 'drink_buttons',
    'note': 'Unity (x, y, z) = Blender (-x, z, -y); the dispenser root\'s own frame is the machine\'s Blender frame as (x, z, y) '
            '(BeverageStationSetup.AlignModel; its working side -Z). Each cap is built in its paddle\'s frame: parent '
            'DB2_Cap_<Name> under "<Name> ceramic paddle" of BeverageDispenserV2 with no offset, turned as the root is, plus '
            '180 degrees about Y. The rail is built in the machine\'s frame: parent DB2_NameRail under the dispenser root at '
            'its origin, turned 180 degrees about Y. The words\' face is given in the root\'s frame (x across, y up, z deep).',
    'pressTravel': db.PRESS,
    'cap': {'across': db.CAP_W, 'up': db.CAP_H, 'front': db.CAP_FRONT, 'back': db.CAP_BACK, 'label': db.LABEL * 2,
            'pixel': db.PX, 'picturePx': dp.GRID},
    'buttons': [buttons[name] for name in db.DRINKS],
    # the rail in the root's frame too: its ends (x), its bottom and top (y, over the machine's base), its back and its
    # face's bottom and top edges (z: the front is -z, so these are negative)
    'rail': {'name': db.PREFIX + 'NameRail', 'fbx': db.PREFIX + 'NameRail.fbx', 'material': 'BF_Cream',
             'halfLength': db.RAIL_X, 'bottomY': db.RAIL_Z0, 'topY': db.RAIL_Z1,
             'backZ': db.RAIL_BACK, 'frontBottomZ': db.RAIL_FRONT0, 'frontTopZ': db.RAIL_FRONT1,
             'piece': rail_entry},
    # the words' face in the root's frame: its middle (x 0), the tilt about X that lays a text on it (its top tipped back
    # from the eye), the slope length; the words stand a hair in front of it
    'face': {'y': round(fz, 5), 'z': round(fy, 5), 'tiltX': round(tilt, 3), 'length': round(face['length'], 5), 'lift': db.WORD_LIFT,
             'strip': db.STRIP_MATERIAL},
    'words': {'em': db.WORD_EM, 'section': db.WORD_SECTION, 'colour': dp.PALETTE['Ink'][0].lstrip('#'),
              'font': 'UI/UI font', 'bold': True},
    # each made as URP Lit, or as URP Unlit when 'unlit' (its colour exactly hex in any light: the names' strip, since fix
    # round 3's third pass); 'emission' (sRGB hex) and 'emissionLinear' say what it adds of its own light, the emission's
    # linear value being the colour's linear value times emissionLinear (none asks for it now: '' and 0)
    'materials': [{'name': name, 'hex': hexstr.lstrip('#'), 'smoothness': 0.45, 'metallic': 0.0, 'why': why,
                   'emission': '', 'emissionLinear': 0.0, 'unlit': False}
                  for name, (hexstr, why) in db.DB2_MATERIALS.items()] +
                 [{'name': db.STRIP_MATERIAL, 'hex': db.STRIP_CREAM.lstrip('#'), 'smoothness': 0.0, 'metallic': 0.0,
                   'why': 'the names\' strip: an unlit cream, its colour in any light, so the ink reads about 8:1 '
                          '(2 Nov 2026, fix round 3: as plain lit paper it photographed #7E828B, the ink 4.3-4.5:1; a glow '
                          'on it lost its _EMISSION keyword on import)',
                   'emission': '', 'emissionLinear': 0.0, 'unlit': True}],
    'machineMaterials': [{'name': name, 'hex': hexstr.lstrip('#')} for name, hexstr in db.BF_MATERIALS.items()],
}
os.makedirs(fbx_dir, exist_ok=True)
with open(os.path.join(fbx_dir, db.PREFIX + 'DrinkButtons.json'), 'w') as fh:
    json.dump(manifest, fh, indent=1)
print('%d buttons and the rail, %d triangles; FBX in %s; blend %s; %d problem(s)' % (
    len(buttons), sum(r['tris'] for r in results), fbx_dir, blend_path, problems))
