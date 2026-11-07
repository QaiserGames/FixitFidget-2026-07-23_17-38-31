"""
Build the drinks machine's six buttons and the names' rail (drink_buttons.py, v2, 2 Nov 2026; v1 26 Oct) and write one FBX per
drink (the cap with its picture as a child, for Unity), the rail's FBX (since 7 Nov 2026 with the six name plates as its
children), the .blend, and the manifest the Unity step reads (DB2_DrinkButtons.json: each button's drink, picture and word,
its size in Unity axes as built; the rail, the plates and the words' face in the dispenser root's own frame; the words' font,
size, spacing and baseline; the DB2_ materials with their colours). The manifest is written for Unity's JsonUtility: objects
and arrays of objects, no dictionaries.

With bpy:  python3 Tools/Blender/export_drink_buttons.py [-- <fbx folder> <blend path>]
Defaults:  Assets/Art/Models/DrinkButtons/ and BlenderSource/DrinkButtons_v2.blend, from the repo root.
Unity:     Fixit Fidget > Drinks > Buttons 2 - The pictures that match the tickets, and the names under the caps
           (DrinkButtonsSteps.cs). v1's DB_Cap_<Name>.fbx and DB_DrinkButtons.json stay as they were, for Buttons 1.

Checks before anything is written: every island of a picture stands on the label (it reaches the label's face, or stands
on a piece that does), nothing of a cap, the rail or a plate floats (fb.audit), no face without area; and all six plates
were built. A problem is printed and counted; the files are still written (the review renders show it), and the last line
says how many there were.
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
plates = []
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
    if r['name'] == 'Plate':
        # in the root's frame too: x across (its middle under its cap), its bottom and top (y), its front and back (z)
        piece.update({'paddle': r['paddle'], 'x': round(db.machine_place(db.DRINKS.index(r['paddle']))[0], 4),
                      'bottom': r['min'][2], 'top': r['max'][2]})
        plates.append(piece)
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
fb.export_fbx_tree(rail, os.path.join(fbx_dir, db.PREFIX + 'NameRail.fbx'))     # with its six plates (7 Nov 2026)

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
            'its origin, turned 180 degrees about Y; its six DB2_NamePlate_<Name> come with it as its children, at no offset. '
            'The words\' face is given in the root\'s frame (x across, y up, z deep).',
    'pressTravel': db.PRESS,
    'cap': {'across': db.CAP_W, 'up': db.CAP_H, 'front': db.CAP_FRONT, 'back': db.CAP_BACK, 'label': db.LABEL * 2,
            'pixel': db.PX, 'picturePx': dp.GRID},
    'buttons': [buttons[name] for name in db.DRINKS],
    # the rail in the root's frame too: its ends (x), its bottom and top (y, over the machine's base), its back and its
    # face's bottom and top edges (z: the front is -z, so these are negative)
    'rail': {'name': db.PREFIX + 'NameRail', 'fbx': db.PREFIX + 'NameRail.fbx', 'material': db.RAIL_MATERIAL,
             'halfLength': db.RAIL_X, 'bottomY': db.RAIL_Z0, 'topY': db.RAIL_Z1,
             'backZ': db.RAIL_BACK, 'frontBottomZ': db.RAIL_FRONT0, 'frontTopZ': db.RAIL_FRONT1,
             'piece': rail_entry},
    # the words' face in the root's frame: its middle (x 0), the tilt about X that lays a text on it (its top tipped back
    # from the eye), the slope length; the words stand a hair in front of it (since 7 Nov 2026 in front of the plates'
    # cream fields); no strip since then (''): the plates carry the names
    'face': {'y': round(fz, 5), 'z': round(fy, 5), 'tiltX': round(tilt, 3), 'length': round(face['length'], 5),
             'lift': round(db.WORD_LIFT, 5), 'strip': ''},
    # the six name plates (7 Nov 2026, Round 3, his N2 b), the rail's children: each centred under its cap; its size across
    # and up the face, its rim, how far it and its cream field stand proud of the rail's face, the field, the rule (its
    # middle up the face from the face's middle, as the words' baseline), the field's material; and each plate as built, in
    # the root's frame (x its middle; bottom and top its y; front and back its z)
    'plates': {'prefix': db.PREFIX + 'NamePlate_', 'across': db.NAMEPLATE_W, 'up': db.NAMEPLATE_H, 'rim': db.NAMEPLATE_RIM,
               'proud': db.NAMEPLATE_FRONT, 'fieldProud': round(db.FIELD_FRONT, 5), 'field': round(db.FIELD_W, 5),
               'fieldUp': round(db.FIELD_H, 5), 'rule': db.RULE_H, 'ruleU': round(db.RULE_U, 5),
               'ruleAcross': round(db.FIELD_W - 2 * db.RULE_INSET, 5), 'fieldMaterial': db.STRIP_MATERIAL,
               'pieces': sorted(plates, key=lambda p_: db.DRINKS.index(p_['paddle']))},
    # the words (TextMesh Pro, placed by the Unity step): the letters' em, the plate's field they keep inside, ink; since
    # 7 Nov 2026 Oswald SemiBold (the asset OswaldFontSteps makes from fontFile), not bold, Title case (upperCase false),
    # TMP's character spacing, each on its baseline (up the face from its middle: TMP's Baseline alignment) with the
    # font's capitals and deepest descender in ems (for the step's fit checks)
    'words': {'em': db.WORD_EM, 'section': round(db.WORD_SECTION, 5), 'colour': dp.PALETTE['Ink'][0].lstrip('#'),
              'font': db.WORD_FONT_ASSET, 'fontFile': db.WORD_FONT, 'bold': False, 'upperCase': False,
              'spacing': round(db.WORD_TRACK * 100.0, 3), 'baseline': round(db.WORD_BASELINE, 5),
              'capEm': db.WORD_CAP_EM, 'descEm': db.WORD_DESC_EM},
    # each made as URP Lit, or as URP Unlit when 'unlit' (its colour exactly hex in any light: the plates' cream field, the
    # names' strip until 7 Nov 2026); 'emission' (sRGB hex) and 'emissionLinear' say what it adds of its own light, the
    # emission's linear value being the colour's linear value times emissionLinear (none asks for it now: '' and 0)
    'materials': [{'name': name, 'hex': hexstr.lstrip('#'), 'smoothness': 0.45, 'metallic': 0.0, 'why': why,
                   'emission': '', 'emissionLinear': 0.0, 'unlit': False}
                  for name, (hexstr, why) in db.DB2_MATERIALS.items()] +
                 [{'name': db.STRIP_MATERIAL, 'hex': db.STRIP_CREAM.lstrip('#'), 'smoothness': 0.0, 'metallic': 0.0,
                   'why': 'the name plates\' cream field (until 7 Nov 2026 the names\' strip): an unlit cream, its colour in '
                          'any light, so the ink reads about 8:1 (2 Nov 2026, fix round 3: as plain lit paper it photographed '
                          '#7E828B, the ink 4.3-4.5:1; a glow on it lost its _EMISSION keyword on import)',
                   'emission': '', 'emissionLinear': 0.0, 'unlit': True}],
    # the machine's own, mapped by name and never remade (the installer's): the caps' six, the cream, and since 7 Nov 2026
    # the enamel the rail wears
    'machineMaterials': [{'name': name, 'hex': hexstr.lstrip('#')} for name, hexstr in db.BF_MATERIALS.items()] +
                        [{'name': db.RAIL_MATERIAL, 'hex': db.RAIL_ENAMEL.lstrip('#')}],
}
os.makedirs(fbx_dir, exist_ok=True)
with open(os.path.join(fbx_dir, db.PREFIX + 'DrinkButtons.json'), 'w') as fh:
    json.dump(manifest, fh, indent=1)
if len(plates) != len(db.DRINKS):
    problems += 1
    print('PLATES', len(plates), 'of', len(db.DRINKS), 'built')
print('%d buttons, the rail and %d plates, %d triangles; FBX in %s; blend %s; %d problem(s)' % (
    len(buttons), len(plates), sum(r['tris'] for r in results), fbx_dir, blend_path, problems))
