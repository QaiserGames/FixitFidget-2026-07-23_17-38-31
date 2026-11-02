"""
Build the upgraded bench tools (bench_tools_upgraded.py, 2 Nov 2026: the Magnetic Driver at levels 1-3, the Wide Brush at
levels 1-2) and write one FBX per model where the game loads them by name (Assets/Data/Resources/BenchTools/: ToolPickup asks
UpgradedToolLook for the model of the level owned), the .blend, and the manifest the Unity step reads
(Assets/Art/Models/BenchTools/bench_tools_upgraded.json, the format of bench_tools.json: each model's size and triangles as
built, its Bend key, the BT_ materials with their colours, smoothness and metallic; plus the old tool each replaces, its
upgrade and level, and its fit on the rest).

With bpy:  python3 Tools/Blender/export_bench_tools_upgraded.py [-- <fbx folder> <blend path> <manifest path>]
Headless:  blender -b --python Tools/Blender/export_bench_tools_upgraded.py [-- ...]
Then in Unity: Fixit Fidget > Bench > Bench tools 2 - The upgraded tools: import and check (the models only).

The audit (any failure is counted in the last line's problems):
  * nothing floating (every island within 2 mm of another) and no face without area;
  * THE FIT. The rest is built exactly as exported (bench_tools.json's notch bottoms) and each tool is dropped onto it at its
    old tool's seat, as bench_tools.tool_rest fitted the old ones: the old tools first, which must land on both bars at
    their seats' own heights (bench_tools.json's seat_gaps_mm: 0.0 and 0.0); then each upgraded tool, which must land on
    both bars within 0.3 mm of its old tool's seat height (so in the game, laid at that seat, it neither floats nor sinks)
    and touch nothing else of the rest first;
  * THE NEIGHBOURS. Laid at its seat, an upgraded tool keeps at least 0.5 mm from the old tools seated beside it (the brush
    widens toward the tweezers) and overlaps none of them.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import fixit_blender as fb  # noqa: E402
import bench_tools as bt  # noqa: E402
import bench_tools_upgraded as up  # noqa: E402
from mathutils import Matrix  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
fbx_dir = args[0] if len(args) > 0 else os.path.join(REPO, 'Assets', 'Data', 'Resources', 'BenchTools')
blend_path = args[1] if len(args) > 1 else os.path.join(REPO, 'BlenderSource', 'BenchToolsUpgraded_v1.blend')
manifest_path = args[2] if len(args) > 2 else os.path.join(REPO, 'Assets', 'Art', 'Models', 'BenchTools', 'bench_tools_upgraded.json')
OLD_MANIFEST = os.path.join(REPO, 'Assets', 'Art', 'Models', 'BenchTools', 'bench_tools.json')

FIT_MM, NEIGHBOUR_MM, HIGH = .3, .5, .060
SEAT_OF = {'Screwdriver': 'Seat_Screwdriver', 'Pry': 'Seat_Pry', 'Tweezers': 'Seat_Tweezers', 'Brush': 'Seat_Brush'}
OLD_BUILDERS = {'BT_Screwdriver': bt.screwdriver, 'BT_PryTool': bt.pry_tool, 'BT_Tweezers': bt.tweezers, 'BT_Brush': bt.brush}
TOOL_OF_OLD = {'BT_Screwdriver': 'Screwdriver', 'BT_PryTool': 'Pry', 'BT_Tweezers': 'Tweezers', 'BT_Brush': 'Brush'}


def rest_tool(ttype):
    """bench_tools.REST_TOOLS' entry for a ToolType: (builder name, ToolType, Art x, tip from the near edge, V half-width, depth)."""
    return next(t for t in bt.REST_TOOLS if t[1] == ttype)


def built_objects(name):
    """The old tool by its file name, as Blender objects: (root, [root and its leaves])."""
    built = OLD_BUILDERS[name]()
    if isinstance(built, tuple):
        root, kids = built
    else:
        root, kids = built.finish(), []
    return root, [root] + list(kids)


def drop_gaps(objs, root, rest, ttype, seat_z):
    """Dropped onto the rest at its seat's place and turn: (near, far, other) in mm against the seat's own height (0, 0 and
    some clearance for a tool that lies exactly at the seat)."""
    _n, _t, x_art, tip, _vw, _vd = rest_tool(ttype)
    bt._place_tool(objs, root, -x_art, tip, HIGH)
    near, far, other = bt._clearances(objs, rest)
    seated = HIGH - seat_z
    return round((near - seated) * 1000, 2), round((far - seated) * 1000, 2), round((other - seated) * 1000, 2)


def lay_at_seat(objs, root, ttype, seat_z):
    _n, _t, x_art, tip, _vw, _vd = rest_tool(ttype)
    bt._place_tool(objs, root, -x_art, tip, seat_z)
    bpy.context.view_layer.update()


def bvh(objs):
    verts, polys, tree = bt._world_mesh(objs)
    return verts, tree


def clearance(objs_a, objs_b):
    """The least distance from A's vertices to B's surface (mm), and whether their surfaces cross at all."""
    va, ta = bvh(objs_a)
    vb, tb = bvh(objs_b)
    crossing = len(ta.overlap(tb)) > 0
    least = 9e9
    for v in va:
        hit = tb.find_nearest(v)
        if hit[0] is not None:
            least = min(least, hit[3])
    for v in vb:
        hit = ta.find_nearest(v)
        if hit[0] is not None:
            least = min(least, hit[3])
    return round(least * 1000, 2), crossing


fb.clear_scene()
old = json.load(open(OLD_MANIFEST))
rest_piece = next(p for p in old['pieces'] if p['name'] == 'BT_ToolRest')
bottoms = [b / 1000.0 for b in rest_piece['notch_bottoms_mm']]
seat_y = {c['name']: c['at'][1] for c in rest_piece['children'] if c.get('empty')}     # Unity y = Blender z: the seat's height
rest = bt._rest_mesh(bottoms)
problems = 0
report = []

# ---- the old tools on the rest as exported: the method must reproduce bench_tools.json's seat gaps ----
seated_old = {}
for name, ttype in TOOL_OF_OLD.items():
    root, objs = built_objects(name)
    seat = SEAT_OF[ttype]
    gaps = drop_gaps(objs, root, rest, ttype, seat_y[seat])
    want = rest_piece['seat_gaps_mm'].get(seat)
    ok = abs(gaps[0]) <= FIT_MM and abs(gaps[1]) <= FIT_MM
    if not ok:
        problems += 1
    report.append('%-26s %-17s near %+.2f far %+.2f other %+.2f mm (bench_tools.json: %s)%s'
                  % (name + ' (the old one)', seat, gaps[0], gaps[1], gaps[2], want, '' if ok else '  NOT AT ITS SEAT'))
    lay_at_seat(objs, root, ttype, seat_y[seat])
    seated_old[ttype] = objs

# ---- the wide brushes' ferrule: the half-thickness at the crimp that lays each on both bars at the old brush's seat ----
# (thicker rides higher on the far bar: the far gap falls as it grows; bisection to a hundredth of a millimetre)
def far_gap(name, half):
    ob = up.build(name, half)
    gaps = drop_gaps([ob], ob, rest, 'Brush', seat_y['Seat_Brush'])
    bpy.data.objects.remove(ob, do_unlink=True)
    return gaps[1]


solved = {}
for name, _r, ttype, _u, level, _w in up.pieces():
    if ttype != 'Brush':
        continue
    lo, hi = .0020, .0050
    g_lo, g_hi = far_gap(name, lo), far_gap(name, hi)
    if not (g_lo >= 0.0 >= g_hi):
        problems += 1
        report.append('%s: no ferrule between %.1f and %.1f mm lays it at the seat (far gaps %+.2f, %+.2f mm)'
                      % (name, lo * 2000, hi * 2000, g_lo, g_hi))
        continue
    for _ in range(14):
        mid = (lo + hi) / 2
        if far_gap(name, mid) > 0.0:
            lo = mid
        else:
            hi = mid
    solved[level] = round((lo + hi) / 2, 5)
    kept = up.FERRULE_HALF[level]
    same = abs(solved[level] - kept) <= .00002
    if not same:
        problems += 1
    report.append('%s: the ferrule %.2f mm thick at the crimp lays it on both bars (FERRULE_HALF keeps %.2f mm%s)'
                  % (name, solved[level] * 2000, kept * 2000, '' if same else ': UPDATE bench_tools_upgraded.FERRULE_HALF'))

# ---- the upgraded tools: built, audited, fitted, exported ----
pieces = []
results = []
for name, replaces, ttype, upgrade, level, what in up.pieces():
    ob = up.build(name)
    bpy.context.view_layer.update()
    islands, floating = fb.audit(ob)
    st = fb.stats(ob)
    if floating:
        problems += 1
        print('FLOATING', name, floating)
    degenerate = sum(1 for poly in ob.data.polygons if poly.area < 1e-10)
    if degenerate:
        problems += 1
        print('DEGENERATE', name, degenerate, 'face(s) with no area')
    keys = [k.name for k in ob.data.shape_keys.key_blocks[1:]] if ob.data.shape_keys else []
    # the fit, at the old tool's seat
    seat = SEAT_OF[ttype]
    gaps = drop_gaps([ob], ob, rest, ttype, seat_y[seat])
    fits = abs(gaps[0]) <= FIT_MM and abs(gaps[1]) <= FIT_MM and gaps[2] > min(gaps[0], gaps[1]) + .05
    if not fits:
        problems += 1
    # the neighbours, laid at their seats (the old tool it replaces left out)
    lay_at_seat([ob], ob, ttype, seat_y[seat])
    near_tools = []
    for other_type, objs in seated_old.items():
        if other_type == ttype:
            continue
        least, crossing = clearance([ob], objs)
        near_tools.append((other_type, least, crossing))
    closest = min(near_tools, key=lambda t: t[1])
    clear = all(not c for _t, _l, c in near_tools) and closest[1] >= NEIGHBOUR_MM
    if not clear:
        problems += 1
    report.append('%-26s %-17s near %+.2f far %+.2f other %+.2f mm%s; nearest neighbour the %s, %.2f mm%s'
                  % (name, seat, gaps[0], gaps[1], gaps[2], '' if fits else '  DOES NOT SIT AS THE OLD ONE',
                     closest[0].lower(), closest[1], '' if clear else '  TOO CLOSE OR CROSSING'))
    ob.matrix_world = Matrix.Identity(4)
    bpy.context.view_layer.update()
    path = fb.export_fbx(ob, os.path.join(fbx_dir, name + '.fbx'))
    sx, sy, sz = st['size']
    entry = {
        'name': name, 'tool': ttype, 'what': what, 'tris': st['tris'], 'meshes': 1, 'children': [],
        'size': [sx, sz, sy],                       # Unity's axes: across, up (the handle), deep
        'bottom': st['min'][2],                     # 0: the working tip is the origin
        'materials': st['materials'], 'islands': islands,
        'replaces': replaces, 'upgrade_type': upgrade, 'level': level,
        'fit_gaps_mm': {'near': gaps[0], 'far': gaps[1], 'other': gaps[2]},
        'nearest_neighbour_mm': {t: l for t, l, _c in near_tools},
    }
    if keys:
        entry['blend_shapes_order'] = keys
        entry['stroke_axis_unity'] = [1, 0, 0]
    pieces.append(entry)
    results.append(ob)
    print('%-26s %5d tris  %s  %s  keys %s' % (name, st['tris'], st['size'], ', '.join(st['materials']), ', '.join(keys) or '-'))

for line in report:
    print(line)

used = sorted({m for p in pieces for m in p['materials']})
materials = {name: {'hex': up.TABLE[name][0].lstrip('#'), 'smoothness': up.TABLE[name][1], 'metallic': up.TABLE[name][2]}
             for name in used}
# lay the models out in the .blend, on a line beside the old ones (the FBX files went out from the origin)
x = 0.0
for ob in results:
    ob.location = (x, .30, 0.0)
    x += ob.dimensions.x + .04
os.makedirs(os.path.dirname(blend_path), exist_ok=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=blend_path, compress=True)
manifest = {
    'version': 1, 'pieces': pieces, 'materials': materials,
    'fit': {'rest': 'BT_ToolRest as exported (bench_tools.json notch_bottoms_mm %s)' % rest_piece['notch_bottoms_mm'],
            'old_tools': report[:len(TOOL_OF_OLD)], 'tolerance_mm': FIT_MM, 'neighbour_mm': NEIGHBOUR_MM},
    'note': "Unity (x, y, z) = Blender (-x, z, -y). A tool's origin is its working tip; each model lies in its old tool's "
            "Seat_* on BT_ToolRest. Loaded at run time from Resources/BenchTools by name (UpgradedToolLook): a model's name "
            "is its look's identity, as the Upgrade_ assets' names are the saves'. Shape keys: import with importBlendShapes = "
            "true (the step does, from blend_shapes_order).",
}
os.makedirs(os.path.dirname(manifest_path), exist_ok=True)
with open(manifest_path, 'w') as fh:
    json.dump(manifest, fh, indent=1)
print('%d models, %d triangles; FBX in %s; blend %s; manifest %s; %d problem(s)' % (
    len(pieces), sum(p['tris'] for p in pieces), fbx_dir, blend_path, manifest_path, problems))
