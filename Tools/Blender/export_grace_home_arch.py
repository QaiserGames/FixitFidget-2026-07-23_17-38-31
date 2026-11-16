"""
Builds Art A's pieces of Grace's new house (grace_home_arch.py), audits each, exports one FBX a piece to
Assets/Art/Models/GraceHome/GHM_*.fbx, writes the manifest Assets/Art/Models/GraceHome/grace_home_arch.json and the scene
BlenderSource/GraceHome_Arch_v1.blend (every piece, laid out where it stands in her house).

    python3 Tools/Blender/export_grace_home_arch.py              (the bpy module, Python 3.13)
    python3 Tools/Blender/export_grace_home_arch.py GHM_Stairs   (some pieces only: their FBX; the manifest keeps the others)

Each piece is built in a clean scene before it is exported, so its children keep their contract names (Leaf_L, Glow, ...).
The audit, per object: fixit_blender's (every island within 2 mm of another), and a stricter one here (the islands form ONE
group: nothing floats as a cluster), no degenerate faces, nothing of a free piece below z = 0. The export fails (exit 1)
on any problem.
"""
import json
import math
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import fixit_blender as fb  # noqa: E402
import grace_home_arch as A  # noqa: E402
import grace_house as gh  # noqa: E402
H = A.H

MODELS = os.path.join(REPO, 'Assets', 'Art', 'Models', 'GraceHome')
MANIFEST = os.path.join(MODELS, 'grace_home_arch.json')
BLEND = os.path.join(REPO, 'BlenderSource', 'GraceHome_Arch_v1.blend')
PLAN_CS = os.path.join(REPO, 'Assets', 'Scripts', 'GraceHomePlan.cs')


def gaps(storey, kind):
    return [(w, g) for w in H.walls if w[0] == storey for g in w[5] if g[2] == kind]


def opening_place(w, g, inner_face=False):
    """Plan (x, y) of an opening's origin: the middle of the gap on the wall's middle plane (doors) or inner face (windows)."""
    s, axis, at, frm, to, gl, kind = w
    mid = 0.5 * (g[0] + g[1])
    if kind == 'ext':
        off = 0.0 if inner_face else (-H.EXT_T / 2 if at < 1e-6 else H.EXT_T / 2)
    else:
        off = 0.0
    return (round(mid, 3), round(at + off, 3)) if axis == 'y' else (round(at + off, 3), round(mid, 3))


def furniture(name):
    return [f for f in H.furniture if f[1] == name]


def centre(f):
    return [round(0.5 * (f[2] + f[4]), 3), round(0.5 * (f[3] + f[5]), 3)]


# ----------------------------------------------------------------------------------------------- the pieces, in the brief's order
def pieces():
    """(name, frame, what, rests, place) for every piece; place says where the Unity step puts it, from the plan."""
    out = []
    front = gaps(0, 'front')[0]
    back = gaps(0, 'back')[0]
    pocket = gaps(0, 'pocket')[0]
    bed = gaps(1, 'bedroom')
    cook = A.counter_spec()
    out += [
        ('GHM_Stairs', 'plan', "her stairs against the hall's west wall: 8 risers to the half landing at 1.6, 9 to storey 1 at 3.2; oak treads, cream risers, the runner on brass rods, turned balusters, the big newel at the foot (the first thing seen from her front door), posts at the half landing, the hall side closed to the floor (panelled, a cupboard door under the upper flight)",
         "on the hall floor; plan frame: under the house root, no offset, no turn", {'plan_frame': True}),
        ('GHM_StairRail', 'plan', "the balustrade round the stairwell upstairs: along the void's east edge from the stair top (her scare: two treads down from its newel) to the corner and across its end to the west wall; a nosing and a fascia over the slab's edge",
         "on storey 1's floor round the stairwell; plan frame", {'plan_frame': True}),
        ('GHM_KitchenRun', 'plan', "her kitchen along the back wall: sage units, a chestnut worktop, the butler sink and bridge tap under the window, the cream enamel cooker on her kettle's spot, Delft tiles to 1.5 m, three wall cupboards (the middle one hers for the cups: child Door, a pale shelf at 1.885 with the empties Cups_A, Cups_B)",
         "on the kitchen floor along the back wall; plan frame", {'plan_frame': True}),
        ('GHM_Kettle', 'free', "her whistling enamel kettle (her tea): red, 0.2 m across, the spout to +X with its whistle",
         "on the cooker's front-left burner, its foot on the pan supports", {'plan': [round(cook['cook_x'] - 0.15, 3), 0.47, round(cook['top'] + 0.028, 3)], 'storey': 0, 'front_toward': '+y'}),
        ('GHM_Island', 'free', "the kitchen island, cover: a crouched Ace hides behind it (its top stays at 0.95); doors and drawers on the kitchen side (-Y), a 0.25 m overhang on corbels on the dining side (+Y) for the stools",
         "on the kitchen floor at 'the island', its front (-Y) toward the counter", {'plan': centre(furniture('the island')[0]) + [0.0], 'storey': 0, 'front_toward': '-y'}),
        ('GHM_Stool', 'free', "a counter stool (seat 0.65, 0.35 across): a chestnut seat with a teal pad, splayed legs, a footrest ring",
         "on the floor at each of the three 'stool' footprints (any turn)", {'plan_each': [centre(f) + [0.0] for f in furniture('stool')], 'storey': 0, 'front_toward': '-y'}),
        ('GHM_FrontDoor', 'free', "her front door from inside: a pair of half-glazed chestnut leaves with etched glass under an etched fanlight, a letter plate, a knob, a barrel bolt, the hall's casing",
         "in the street wall's 'front' gap (1.3 x 2.4); origin on the wall's middle plane", {'plan': list(opening_place(*front)) + [0.0], 'storey': 0, 'front_toward': '-y'}),
        ('GHM_BedroomDoors', 'free', "her bedroom's doors: a pair of 0.59 m two-panel leaves in a 1.2 x 2.3 doorway, brass knobs, casings both sides; she shuts them at bedtime and they creak at a walk",
         "in both of her bedroom's doorways (storey 1), the front (-Y) toward her bedroom", {'plan_each': [list(opening_place(*b)) + [0.0] for b in bed], 'storey': 1,
                                                                                            'front_toward_each': ['+x', '+y']}),
        ('GHM_Doorway_1.2', 'free', "an open doorway, 1.2 x 2.3 (upstairs): linings and the Victorian casing both sides, no leaf (the house is open)",
         "in every storey-1 'door' gap of a 0.12 m wall", {'plan_each': [list(opening_place(*g)) + [0.0] for g in gaps(1, 'door')], 'storey': 1,
                                                            'front_toward_each': ['+y' if g[0][1] == 'y' else '+x' for g in gaps(1, 'door')]}),
        ('GHM_Doorway_1.4', 'free', "an open doorway, 1.4 x 2.4 (the ground floor): linings and the Victorian casing both sides, no leaf",
         "in every storey-0 'door' gap of a 0.12 m wall", {'plan_each': [list(opening_place(*g)) + [0.0] for g in gaps(0, 'door')], 'storey': 0,
                                                            'front_toward_each': ['+y' if g[0][1] == 'y' else '+x' for g in gaps(0, 'door')]}),
        ('GHM_PocketDoors', 'free', "the pocket doors between her front room and dining room: two tall panelled oak leaves slid into the wall, 0.3 m of each showing, brass flush pulls, split linings, casings both sides",
         "in the 2.4 m 'pocket' gap (storey 0)", {'plan': list(opening_place(*pocket)) + [0.0], 'storey': 0, 'front_toward': '+y'}),
        ('GHM_BayWindow_G', 'free', "the front room's bay: a three-sided slanted bay, 0.6 m out, its floor and ceiling (3.0), panelled walls below the sills, three one-over-one sashes, teal drapes tied back on a brass pole (child Drapes) and nets drawn across (child Nets): she looks out through them at 12:04",
         "in the street wall's 3.0 m window gap, storey 0; origin at the floor on the wall's inner face", {'plan': list(opening_place(*[x for x in gaps(0, 'window') if x[0][2] == H.D][0], inner_face=True)) + [0.0], 'storey': 0, 'front_toward': '-y'}),
        ('GHM_BayWindow_U', 'free', "her bedroom's bay: the same bay under a 2.8 m ceiling, rose drapes (Drapes), nets (Nets)",
         "in the street wall's 3.0 m window gap, storey 1", {'plan': list(opening_place(*[x for x in gaps(1, 'window') if x[0][2] == H.D][0], inner_face=True)) + [0.0], 'storey': 1, 'front_toward': '-y'}),
    ]
    sash_gaps = {(round(g[1] - g[0], 2), w[0]): [] for w, g in gaps(0, 'window') + gaps(1, 'window') if w[2] == 0.0}
    for w, g in gaps(0, 'window') + gaps(1, 'window'):
        if w[2] == 0.0:
            sash_gaps[(round(g[1] - g[0], 2), w[0])].append(list(opening_place(w, g, inner_face=True)) + [0.0])
    landing_win = [p for p in sash_gaps[(1.0, 1)] if p[0] < H.HALL]
    bath_win = [p for p in sash_gaps[(1.0, 1)] if p[0] > H.HALL]
    out += [
        ('GHM_Sash_1.0', 'free', "a back sash window, 1.0 m: a two-over-two box sash in the 0.2 m wall, its linings, a window board and apron, the casing (the landing's)",
         "on the wall at 0.9 (sill) to 2.4 (head); origin at the floor on the wall's inner face", {'plan_each': landing_win, 'storey': 1, 'front_toward': '+y'}),
        ('GHM_Sash_1.0_Bath', 'free', "the bath's sash, 1.0 m: as GHM_Sash_1.0 with frosted glass",
         "on the wall at 0.9 to 2.4, the bath's window", {'plan_each': bath_win, 'storey': 1, 'front_toward': '+y'}),
        ('GHM_Sash_1.2', 'free', "a back sash window, 1.2 m (the box room's)",
         "on the wall at 0.9 to 2.4", {'plan_each': sash_gaps[(1.2, 1)], 'storey': 1, 'front_toward': '+y'}),
        ('GHM_Sash_1.2_Kitchen', 'free', "the kitchen's sash over the sink, 1.2 m: no window board (her worktop runs into the reveal as its sill), a lace cafe curtain on a brass rod (child Curtain)",
         "on the wall at 0.9 to 2.4 over the sink", {'plan_each': sash_gaps[(1.2, 0)], 'storey': 0, 'front_toward': '+y'}),
        ('GHM_BackDoor', 'free', "her back door, shut for good: a half-glazed four-pane leaf (child Leaf), a transom light, a knob, a key left in the lock, a barrel bolt shot at its head",
         "in the back wall's 'back' gap (1.1 x 2.4); origin on the wall's middle plane", {'plan': list(opening_place(*back)) + [0.0], 'storey': 0, 'front_toward': '+y'}),
        ('GHM_Bath', 'free', "her roll-top bath on brass claw feet, its taps, plug and overflow at its -X end",
         "on the bath room floor at 'bath', its front (-Y) into the room: its taps (-X) then come to the west wall", {'plan': centre(furniture('bath')[0]) + [0.0], 'storey': 1, 'front_toward': '+y'}),
        ('GHM_Basin', 'free', "a pedestal basin with two brass pillar taps on its back ledge",
         "on the bath room floor at 'basin', against the back wall", {'plan': centre(furniture('basin')[0]) + [0.0], 'storey': 1, 'front_toward': '+y'}),
        ('GHM_BathMirror', 'free', "a dark mirror cabinet over the basin, a little shelf under it",
         "on the wall over the basin: its foot (the brackets) at 1.39, the shelf at 1.45, the cornice at 2.0 (its back on the wall)", {'plan': [centre(furniture('basin')[0])[0], 0.0, round(1.45 - A.BRACKET, 3)], 'storey': 1, 'front_toward': '+y'}),
        ('GHM_WC', 'free', "her WC: a pedestal pan, a mahogany seat and lid, a brass flush pipe to a high cast-iron cistern at 2.0 m with a pull chain",
         "on the bath room floor at 'WC', its back (+Y) and its cistern on the photo room's wall", {'plan': centre(furniture('WC')[0]) + [0.0], 'storey': 1, 'front_toward': '-y'}),
    ]
    for name, (lamp_name, kind) in A.LAMP_FOR.items():
        s, _, x, y, h, k, room = A.plan_lamp(lamp_name)
        if kind == 'desk':
            bureau = furniture('bureau')[0]
            out.append((name, 'free', "her desk lamp: a brass banker's lamp with a green glass shade, 0.36 m, on her bureau",
                        "on her bureau's top (1.0 m) at the plan lamp's place", {'plan': [x, y, bureau[6]], 'storey': s, 'front_toward': '-x', 'lamp': lamp_name}))
        elif kind == 'strip':
            out.append((name, 'free', "a slim cream strip light under the wall cupboards (hidden behind their pelmet in first person; its glow lands on the worktop)",
                        "under the wall cupboards: its top at 1.5 m", {'plan': [x, y, A.CUPBOARD_FROM], 'storey': s, 'lamp': lamp_name}))
        else:
            ceil = H.CEIL0 if s == 0 else H.CEIL1
            what = {'bell': "a hall pendant: an opal glass bell on a brass rod under a plaster rose", 'fringe': "the dining room's pendant: a cream silk shade with a gold fringe on a long brass rod under a plaster rose",
                    'flush': "a flush ceiling light: an opal dish in a brass ring", 'globe': "the landing light (the scare's): an opal globe on a short brass rod",
                    'drum': "her bedroom's pendant: a cream shade on a short brass rod", 'bulb': "the box room's bare bulb on a flex from a bakelite rose"}[kind]
            out.append((name, 'free', what, "hung from the ceiling at %.2f m (its rose at the top)" % ceil, {'plan': [x, y, ceil], 'storey': s, 'lamp': lamp_name}))
    return out


# ----------------------------------------------------------------------------------------------- audit and stats
def unity(v):
    return [round(-v[0], 4), round(v[2], 4), round(-v[1], 4)]


def audit_object(ob, floor):
    problems = []
    n, floating = fb.audit(ob)
    nc, stray = A.audit_connected(ob)
    if floating:
        problems.append('%s: %d island(s) floating (fixit audit): %s' % (ob.name, len(floating), floating[:4]))
    if stray:
        problems.append('%s: %d group(s) apart from the rest: %s' % (ob.name, len(stray), stray[:4]))
    deg = sum(1 for p in ob.data.polygons if p.area < 1e-9)
    if deg:
        problems.append('%s: %d degenerate faces' % (ob.name, deg))
    if floor:
        low = min((ob.matrix_world @ v.co).z for v in ob.data.vertices)
        if low < -1e-4:
            problems.append('%s: %.4f below the floor' % (ob.name, low))
    return n, len(floating) + len(stray), problems


def tris(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons) if ob.type == 'MESH' else 0


OPENS = {   # how each moving child opens, in Unity's local terms (+ degrees about local Y; slides along local X)
    ('GHM_KitchenRun', 'Door'): {'turn_y_deg': 100, 'note': 'toward the room; hinged on its west edge (the room\'s left)'},
    ('GHM_FrontDoor', 'Leaf_L'): {'turn_y_deg': 90, 'note': 'into the hall'},
    ('GHM_FrontDoor', 'Leaf_R'): {'turn_y_deg': -90, 'note': 'into the hall'},
    ('GHM_BedroomDoors', 'Leaf_L'): {'turn_y_deg': 90, 'note': 'into her bedroom (the front)'},
    ('GHM_BedroomDoors', 'Leaf_R'): {'turn_y_deg': -90, 'note': 'into her bedroom (the front)'},
    ('GHM_BackDoor', 'Leaf'): {'turn_y_deg': 90, 'note': 'into the hall; fixed shut in play'},
}


def describe(root, entry):
    name, frame, what, rests, place = entry
    objs = [root] + [c for c in root.children_recursive]
    meshes = [o for o in objs if o.type == 'MESH']
    problems, floating, islands = [], 0, 0
    for o in meshes:
        n, f, pr = audit_object(o, floor=(frame == 'free' and o is root and o.get('stands_on_floor', True)))
        islands += n
        floating += f
        problems += pr
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    size = hi - lo
    piece = {
        'name': name, 'what': what, 'frame': frame,
        'size': [round(size.x, 3), round(size.z, 3), round(size.y, 3)],
        'tris': sum(tris(o) for o in meshes),
        'materials': sorted({m.name for o in meshes for m in o.data.materials}),
        'children': [], 'rests': rests, 'floating': floating, 'islands': islands,
    }
    if frame == 'plan':
        piece['bounds_plan'] = {'x': [round(lo.x, 3), round(hi.x, 3)], 'y': [round(-hi.y, 3), round(-lo.y, 3)], 'z': [round(lo.z, 3), round(hi.z, 3)]}
    else:
        piece['bounds_local_unity'] = {'min': unity((hi.x, hi.y, lo.z)), 'max': unity((lo.x, lo.y, hi.z))}
    for c in root.children_recursive:
        ch = {'name': c.name, 'at': unity(c.location)}
        if c.type == 'MESH':
            ch['tris'] = tris(c)
            ch['materials'] = sorted({m.name for m in c.data.materials})
        else:
            ch['empty'] = True
        op = OPENS.get((name, c.name))
        if op:
            ch['opens'] = op
        if name == 'GHM_PocketDoors' and c.name.startswith('Leaf'):
            gap = gaps(0, 'pocket')[0][1]
            travel = round((gap[1] - gap[0]) / 2 - A.REVEAL - 0.3, 3)
            ch['slides'] = {'axis': 'x', 'to_shut_m': (-travel if c.name == 'Leaf_L' else travel),
                            'note': 'slid open 0.3 m showing (as built); shut = move along local x by to_shut_m (never in play: the house is open)'}
        piece['children'].append(ch)
    piece['place'] = place
    if 'lamp' in place:
        piece['lamp'] = place['lamp']
        glow = next(c for c in root.children if c.name == 'Glow')
        piece['light_at'] = unity(glow.location)
    return piece, problems


# ----------------------------------------------------------------------------------------------- materials
B_TEX = {
    'GHM_StairRunner': ('GHM_StairRunner_color.png', [0.7, 0.7]),
    'GHM_Tile_Splash': ('GHM_Tile_Splash_color.png', [0.58, 0.58]),
    'GHM_Glass_Etched': ('GHM_Glass_Etched_color.png', [0.2, 0.2]),
    'GHM_Net': ('GHM_Net_color.png', [0.3, 0.3]),
}


def material_table(used):
    out = {}
    for m in used:
        if m in A.GHM_MATERIALS:
            hexstr, smooth, note = A.GHM_MATERIALS[m]
            d = {'hex': hexstr.lstrip('#'), 'smoothness': smooth, 'metallic': 0.0, 'existing': False, 'note': note}
        else:
            hexstr, smooth = (gh.GH_MATERIALS.get(m) or gh.CAFE_MATERIALS[m])
            d = {'hex': hexstr.lstrip('#'), 'smoothness': smooth, 'metallic': 0.0, 'existing': True,
                 'note': "the project's own (grace_house.py's palette); the wood ones take the house's tiling wood textures on box UVs at 1 UV = 1 m"}
        if m in B_TEX:
            tex, rep = B_TEX[m]
            d['texture'] = 'Assets/Art/Textures/GraceHome/' + tex
            d['repeat_m'] = rep
            d['texture_by'] = 'Art B (grace_home_textures.py); repeat_m as it draws them'
        if m == 'GHM_Glow_Warm':
            d['emission'] = 'FFB56B'
            d['emission_note'] = '2700 K; on when the lamp is on, off otherwise (the base colour is the unlit opal)'
        if m in ('GHM_Glass', 'GHM_Glass_Frosted', 'GHM_Glass_Etched', 'GHM_Net'):
            d['transparent'] = True
            d['alpha'] = {'GHM_Glass': 0.15, 'GHM_Glass_Frosted': 0.85}.get(m, 'from the texture')
            d['render_faces'] = 'both'
        if m in A.FINISH_KEYS:
            d['finish_key'] = A.FINISH_KEYS[m]
        out[m] = d
    return out


# ----------------------------------------------------------------------------------------------- the plan's own numbers this file uses
def check_plan_cs():
    """CUPBOARD_FROM/TO, SILL, HEAD are GraceHomePlan.cs's (not in house.py): check they still agree."""
    problems = []
    if not os.path.exists(PLAN_CS):
        return ['GraceHomePlan.cs not found: CUPBOARD_FROM/TO, SILL, HEAD unchecked']
    src = open(PLAN_CS, encoding='utf-8').read()
    for name, val in (('CupboardFrom', A.CUPBOARD_FROM), ('CupboardTo', A.CUPBOARD_TO), ('Sill', A.SILL), ('WindowHead', A.HEAD)):
        m = re.search(r'\b%s\s*=\s*([0-9.]+)f' % name, src)
        if not m or abs(float(m.group(1)) - val) > 1e-6:
            problems.append('GraceHomePlan.%s is %s, grace_home_arch.py has %s' % (name, m.group(1) if m else '?', val))
    return problems


# ----------------------------------------------------------------------------------------------- export
def export(only=None):
    os.makedirs(MODELS, exist_ok=True)
    entries = pieces()
    old = {}
    if only and os.path.exists(MANIFEST):
        with open(MANIFEST) as f:
            old = {p['name']: p for p in json.load(f).get('pieces', [])}
    out, problems = [], check_plan_cs()
    for entry in entries:
        name = entry[0]
        if only and name not in only:
            if name in old:
                out.append(old[name])
            continue
        fb.clear_scene()
        root = A.BUILDERS[name]()
        piece, pr = describe(root, entry)
        problems += pr
        path = os.path.join(MODELS, name + '.fbx')
        if root.children:
            fb.export_fbx_tree(root, path, object_types={'MESH', 'EMPTY'})
        else:
            fb.export_fbx(root, path)
        piece['fbx'] = os.path.relpath(path, REPO)
        out.append(piece)
        print('%-24s %5d tris  %-22s floating %d  -> %s' % (name, piece['tris'], piece['size'], piece['floating'], piece['fbx']))
    used = sorted({m for p in out for m in p['materials']} | {m for p in out for c in p.get('children', []) for m in c.get('materials', [])})
    manifest = {
        'version': 1, 'kit': 'grace_home_arch', 'built': '2026-11-16',
        'by': 'Tools/Blender/grace_home_arch.py (export_grace_home_arch.py); Art A of the kit pass',
        'note': ("Unity (x, y, z) = Blender (-x, z, -y). 'size' is Unity's (x, y, z): width, height, depth, children included. "
                 "PLAN-frame pieces are modelled in the plan's own frame (Blender (x, -y, z) for plan (x, y, z)): put them under the house root "
                 "with no offset and no turn; 'bounds_plan' is where they land, in plan metres. FREE pieces: origin at the bottom centre "
                 "(doors: the bottom centre of the opening on the wall's middle plane; windows: the floor under the opening's middle on the "
                 "exterior wall's inner face; ceiling lamps: the rose, hanging -Z; the mirror cabinet: the bottom centre of its back), the "
                 "front (-Y in Blender, Unity +Z) toward the room; 'place' gives the plan point and which plan direction the front faces. "
                 "Children's 'at' is in the parent's local Unity frame; 'opens' is the turn about the child's local Y that opens it. "
                 "Lamps: 'lamp' is the plan lamp's name exactly as in H.lamps / GraceHomePlan.Lamps, 'light_at' the light in the piece's "
                 "local Unity metres (it is also the Glow child's origin)."),
        'pieces': out,
        'materials': material_table(used),
        'finish_keys': A.FINISH_KEYS,
        'audit': {'problems': problems, 'result': '%d problem(s)' % len(problems)},
    }
    with open(MANIFEST, 'w', encoding='utf-8') as f:
        json.dump(manifest, f, indent=1, ensure_ascii=False)
    print('%d problem(s)' % len(problems))
    for p in problems:
        print('  PROBLEM', p)
    if not only:
        save_blend()
    return problems


def save_blend():
    """The source scene: every piece where it stands in her house (plan-frame ones at the origin, free ones at their place)."""
    fb.clear_scene()
    import review_grace_home_arch as R
    for name, frame, what, rests, place in pieces():
        root = A.BUILDERS[name]()
        if frame == 'free':
            facing = place.get('front_toward', place.get('front_toward_each', ['+y'])[0] if 'front_toward_each' in place else '+y')
            p = place.get('plan') or place.get('plan_each', [[0, 0, 0]])[0]
            z = p[2] if len(p) > 2 else 0.0
            R.place(root, p[0], p[1], place.get('storey', 0), facing, z=z)
    os.makedirs(os.path.dirname(BLEND), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    print('saved', os.path.relpath(BLEND, REPO))


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    probs = export(set(args) if args else None)
    sys.exit(1 if probs else 0)
