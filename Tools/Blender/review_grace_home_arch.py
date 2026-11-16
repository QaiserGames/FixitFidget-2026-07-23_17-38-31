"""
Review renders of Art A's pieces of Grace's new house (grace_home_arch.py), each group in its room: her house's shell built
from Tools/claude/grace_house/house.py (floors, walls with their openings, ceilings, the stairwell), each room in its
finish (Art B's textures from Assets/Art/Textures/GraceHome where they exist, at their real repeats; flat colours where they
don't), her existing GH_ furniture where it stands in view, and grey boxes for the plan's other furniture.

    python3 Tools/Blender/review_grace_home_arch.py [group ...] [--draft] [--backfaces]

Groups: hall, kitchen, landing, bath, bay, lamps (all when none is named). Cameras (the common brief):
  * first person: Ace's eye 1.65 m over the floor (1.85 on the first tread), Unity's 65 degree vertical lens;
  * the house view: 52 degrees down from about 13 m, from the street side a little east, the walls toward the camera and
    the ceilings cut away (the game's 44 degree lens);
  * night: her lamps at 2700 K where the plan hangs them, a dim blue fill.
--backfaces renders every surface seen from behind in red (Unity culls back faces; Cycles does not, so this is the check).
Renders go to Tools/Blender/out/grace-home-arch/ (not kept in git).
"""
import json
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)

import bpy  # noqa: E402
import bmesh  # noqa: E402
from mathutils import Vector  # noqa: E402

import fixit_blender as fb  # noqa: E402
import grace_home_arch as A  # noqa: E402
import grace_house as gh  # noqa: E402
H = A.H

OUT = os.path.join(REPO, 'Tools', 'Blender', 'out', 'grace-home-arch')
TEX = os.path.join(REPO, 'Assets', 'Art', 'Textures', 'GraceHome')
B_MANIFEST = os.path.join(REPO, 'Assets', 'Art', 'Models', 'GraceHome', 'grace_home_furniture.json')

# ----------------------------------------------------------------------------------------------- finishes
# key: (texture or None, repeat (u, v) metres, colour (the tint over the plaster, or the stand-in), smoothness)
FINISH = {
    'boards':        ('GHM_Boards_color.png', (1.2, 2.4), '#A7774A', 0.45),
    'hall boards':   ('GHM_Boards_Hall_color.png', (2.45, 2.4), '#A7774A', 0.45),
    'bare boards':   ('GHM_Boards_Bare_color.png', (1.2, 2.4), '#B49B7A', 0.15),
    'carpet':        ('GHM_Carpet_color.png', (2.0, 2.0), '#A0838A', 0.03),
    'check tiles':   ('GHM_Tile_Check_color.png', (1.2, 1.2), '#C9B79C', 0.40),
    'white tiles':   ('GHM_Tile_Hex_color.png', (0.6, 0.6), '#ECEAE4', 0.55),
    'cream':         ('GHM_Plaster_color.png', (1.0, 1.0), '#EADCBF', 0.15),
    'butter':        ('GHM_Plaster_color.png', (1.0, 1.0), '#ECD79C', 0.15),
    'grey':          ('GHM_Plaster_color.png', (1.0, 1.0), '#ABA396', 0.15),
    'ceiling':       ('GHM_Plaster_color.png', (1.0, 1.0), '#F1EDE5', 0.10),
    'sage paper':    ('GHM_Paper_Sage_color.png', (0.53, 0.53), '#A3B49A', 0.15),
    'oxblood paper': ('GHM_Paper_Oxblood_color.png', (0.53, 0.53), '#6B2C2C', 0.15),
    'blue paper':    ('GHM_Paper_Blue_color.png', (0.53, 0.53), '#9DB2C8', 0.15),
    'ochre':         ('GHM_Paper_Ochre_color.png', (0.53, 0.53), '#C99848', 0.15),
    'mint tiles':    ('GHM_Tile_Mint_color.png', (0.6, 1.2), '#A8D2BE', 0.55),
    'exterior':      (None, (1.0, 1.0), '#CFC5B2', 0.10),
}
PAINTED = {'cream', 'butter', 'grey', 'ceiling'}         # the plaster's grey tinted by the paint
# Art A's materials that carry Art B's pictures: texture, repeat (u, v) metres
B_TEXTURES = {
    'GHM_StairRunner': ('GHM_StairRunner_color.png', (0.7, 0.7)),
    'GHM_Tile_Splash': ('GHM_Tile_Splash_color.png', (0.58, 0.58)),
    'GHM_Glass_Etched': ('GHM_Glass_Etched_color.png', (0.2, 0.2)),
    'GHM_Net': ('GHM_Net_color.png', (0.3, 0.3)),
    'GHM_Tile_Mint': ('GHM_Tile_Mint_color.png', (0.6, 1.2)),
}


_B_CACHE = {}


def b_manifest():
    """Art B's manifest when it exists (read once a run): its finishes and materials override the stand-ins above."""
    if 'm' not in _B_CACHE:
        data = None
        if os.path.exists(B_MANIFEST):
            try:
                with open(B_MANIFEST) as f:
                    data = json.load(f)
            except Exception:
                data = None
        _B_CACHE['m'] = data
    return _B_CACHE['m']


def load_image(path, tries=3):
    """Load a picture Art B may be writing at this moment: retry, and give None (the flat colour) if it won't load."""
    import time
    for k in range(tries):
        try:
            im = bpy.data.images.load(path, check_existing=False)
            im.reload()
            if im.size[0] > 0 and im.has_data or im.pixels[:1] is not None:
                if im.size[0] > 0:
                    return im
        except Exception:
            pass
        time.sleep(2.0)
    print('review: could not load', path)
    return None


def _tex_node(m, path, repeat, alpha=False, offset=None, clamp=False):
    """A picture on the material at `repeat` metres a tile (u = (x - offset) / repeat), clamped at its edges if asked."""
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    uv = nt.nodes.new('ShaderNodeUVMap')
    mp = nt.nodes.new('ShaderNodeMapping')
    mp.inputs['Scale'].default_value = (1.0 / repeat[0], 1.0 / repeat[1], 1.0)
    if offset:
        mp.inputs['Location'].default_value = (-offset[0] / repeat[0], -offset[1] / repeat[1], 0.0)
    img = nt.nodes.new('ShaderNodeTexImage')
    img.image = load_image(path)
    img.interpolation = 'Linear'
    if clamp:
        img.extension = 'EXTEND'
    nt.links.new(uv.outputs['UV'], mp.inputs['Vector'])
    nt.links.new(mp.outputs['Vector'], img.inputs['Vector'])
    return nt, bsdf, img


def _tint(nt, img, bsdf, hexstr):
    """The plaster's grey picture multiplied by the paint's colour (Art B's 'tint')."""
    img.image.colorspace_settings.name = 'Non-Color'
    mul = nt.nodes.new('ShaderNodeMix')
    mul.data_type = 'RGBA'
    mul.blend_type = 'MULTIPLY'
    mul.inputs['Factor'].default_value = 1.0
    mul.inputs[6].default_value = (*fb.rgb(hexstr), 1.0)
    nt.links.new(img.outputs['Color'], mul.inputs[7])
    nt.links.new(mul.outputs[2], bsdf.inputs['Base Color'])


def b_material(name):
    """One of Art B's materials as its manifest gives it (colour, smoothness, picture at its repeat and offset, clamped or
    tinted where it says), or None if the manifest has no such material."""
    rm = bpy.data.materials.get('REVIEW_' + name)
    if rm is not None:
        return rm
    e = ((b_manifest() or {}).get('materials') or {}).get(name)
    if not e:
        return None
    hexstr = '#' + str(e.get('hex', 'CCCCCC')).lstrip('#')
    m = fb.material('REVIEW_' + name, hexstr, rough=max(0.05, 1.0 - float(e.get('smoothness', 0.2))))
    tex = e.get('texture')
    path = os.path.join(REPO, tex) if tex else None
    if path and os.path.exists(path):
        nt, bsdf, img = _tex_node(m, path, e.get('repeat_m') or (1.0, 1.0), offset=e.get('offset_m'), clamp=bool(e.get('clamp')))
        if img.image is not None:
            if e.get('tint'):
                _tint(nt, img, bsdf, hexstr)
            else:
                nt.links.new(img.outputs['Color'], bsdf.inputs['Base Color'])
    return m


def finish_material(key):
    """A finish by the plan's word ('boards', 'sage paper', ...): Art B's material for it when B's manifest names one,
    else the stand-in table above."""
    bname = ((b_manifest() or {}).get('finishes') or {}).get(key)
    if key == 'ceiling':
        bname = (b_manifest() or {}).get('ceiling')
    if bname:
        m = b_material(bname)
        if m is not None:
            return m
    name = 'REVIEW_' + key
    m = bpy.data.materials.get(name)
    if m is not None:
        return m
    tex, rep, col, smooth = FINISH[key]
    m = fb.material(name, col, rough=1.0 - smooth)
    path = os.path.join(TEX, tex) if tex else None
    if path and os.path.exists(path):
        nt, bsdf, img = _tex_node(m, path, rep)
        if img.image is None:
            return m
        if key in PAINTED:
            _tint(nt, img, bsdf, col)
        else:
            nt.links.new(img.outputs['Color'], bsdf.inputs['Base Color'])
    return m


def room_finish(room):
    """Art B's per-room exceptions ('finishes_by_room': the hall's boards, the bath's floor, its tiles to 1.2 m)."""
    return (((b_manifest() or {}).get('finishes_by_room') or {}).get(room or '') or {})


def dress_materials():
    """Art A's materials as the game will show them: Art B's pictures where they exist, glass see-through, glows lit."""
    for name, (tex, rep) in B_TEXTURES.items():
        m = bpy.data.materials.get(name)
        path = os.path.join(TEX, tex)
        if m is None or not os.path.exists(path) or m.get('dressed'):
            continue
        nt, bsdf, img = _tex_node(m, path, rep)
        if img.image is None:
            continue
        nt.links.new(img.outputs['Color'], bsdf.inputs['Base Color'])
        if img.image.channels == 4 or name in ('GHM_Glass_Etched', 'GHM_Net'):
            nt.links.new(img.outputs['Alpha'], bsdf.inputs['Alpha'])
        m['dressed'] = True
    for name, alpha in (('GHM_Glass', 0.12), ('GHM_Glass_Frosted', 0.8)):
        m = bpy.data.materials.get(name)
        if m is not None:
            bsdf = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
            bsdf.inputs['Alpha'].default_value = alpha
    for m in bpy.data.materials:
        if m.node_tree is None:
            continue
        bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if bsdf is not None and 'Specular IOR Level' in bsdf.inputs:
            bsdf.inputs['Specular IOR Level'].default_value = 0.3


def set_glow(on, strength=6.0):
    m = bpy.data.materials.get('GHM_Glow_Warm')
    if m is None:
        return
    bsdf = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Emission Color'].default_value = (*fb.rgb('#FFB56B'), 1.0)
    bsdf.inputs['Emission Strength'].default_value = strength if on else 0.0


# ----------------------------------------------------------------------------------------------- the shell
COLL = 'review shell'


def room_at(storey, x, y):
    for s, name, x0, y0, x1, y1 in list(H.rooms) + [(r[0], r[1], r[2], r[3], r[4], r[5]) for r in H.room_parts]:
        if s == storey and x0 - 1e-6 <= x <= x1 + 1e-6 and y0 - 1e-6 <= y <= y1 + 1e-6:
            return name
    return None


def floor_key(room, storey):
    if room in ('HALL', 'LANDING'):
        return 'hall boards'
    return H.finishes[room][0]


def floor_material(room, storey):
    bname = room_finish(room).get('floor')
    m = b_material(bname) if bname else None
    return m if m is not None else finish_material(floor_key(room, storey))


def wall_key(room):
    return H.finishes[room][1] if room else 'exterior'


def _box_prop(name, x0, x1, y0, y1, z0, z1, mat, uv=None, coll=None):
    p = A.ArchProp(name, floor=False)
    p.add(name, A.pbox(x0, x1, y0, y1, z0, z1), mat, uv=uv)
    ob = p.finish(coll)
    return ob


def build_shell(storeys=(0, 1), ceilings=True, cut=(), bays_full=True, suffix=''):
    """
    The house from house.py: per storey its floors (the void cut out upstairs), its walls (each a pair of half slabs, each
    side in the finish of the room it faces; exterior walls outside the footprint), its ceilings. `cut` names walls to
    leave out ('street', 'east', 'west', 'back'). The street wall's window gaps are cut full height for the bays.
    Returns {group: [objects]}.
    """
    coll = fb.collection(COLL + suffix)
    made = {'floor': [], 'wall': [], 'ceiling': [], 'outer': []}
    vx0, vy0, vx1, vy1 = H.void
    for s in storeys:
        z0 = 0.0 if s == 0 else H.UP
        ceil = H.CEIL0 if s == 0 else H.CEIL1
        # floors
        parts = [(r[1], r[2], r[3], r[4], r[5]) for r in H.rooms if r[0] == s] + [(r[1], r[2], r[3], r[4], r[5]) for r in H.room_parts if r[0] == s]
        for name, x0, y0, x1, y1 in parts:
            rects = [(x0, y0, x1, y1)]
            if s == 1:
                rects = cut_rect(rects, (vx0, vy0, vx1, vy1))
            for a, b, c, d in rects:
                uvf = (lambda co, n: (co.x, -co.y))
                made['floor'].append(tag(_box_prop('floor %s' % name, a, c, b, d, z0 - 0.03, z0, floor_material(name, s), uv=uvf, coll=coll), s, 'floor'))
            if ceilings and s == 1:                      # the roof's ceiling covers the stairwell too
                made['ceiling'].append(tag(_box_prop('ceiling %s' % name, x0, x1, y0, y1, z0 + ceil, z0 + ceil + 0.03, finish_material('ceiling'), coll=coll), s, 'ceiling'))
        if ceilings and s == 0:
            made['ceiling'] += [tag(o, 0, 'ceiling') for o in slab(coll)]     # storey 0's ceiling: the floor between, the stairwell cut out
        # walls
        for w in H.walls:
            ws, axis, at, frm, to, gaps, kind = w
            if ws != s:
                continue
            side = wall_side(axis, at, kind)
            if side in cut:
                continue
            for seg in wall_segments(ws, axis, at, frm, to, gaps, kind, ceil, bays_full):
                if kind == 'ext' and s == 0 and abs(seg[3] - ceil) < 1e-6:
                    seg = (seg[0], seg[1], seg[2], H.UP)          # through the floor between the storeys
                made['wall'] += [tag(o, s, 'wall', side) for o in wall_halves(ws, axis, at, kind, seg, z0, coll)]
    return made


def tag(ob, storey, kind, side='int'):
    ob['storey'], ob['kind'], ob['side'] = storey, kind, side
    return ob


def cut_rect(rects, hole):
    hx0, hy0, hx1, hy1 = hole
    out = []
    for x0, y0, x1, y1 in rects:
        if hx1 <= x0 or hx0 >= x1 or hy1 <= y0 or hy0 >= y1:
            out.append((x0, y0, x1, y1))
            continue
        if y0 < hy0:
            out.append((x0, y0, x1, hy0))
        if hy1 < y1:
            out.append((x0, hy1, x1, y1))
        yy0, yy1 = max(y0, hy0), min(y1, hy1)
        if x0 < hx0:
            out.append((x0, yy0, hx0, yy1))
        if hx1 < x1:
            out.append((hx1, yy0, x1, yy1))
    return out


def wall_side(axis, at, kind):
    if kind != 'ext':
        return 'int'
    if axis == 'y':
        return 'back' if at < 1e-6 else 'street'
    return 'west' if at < 1e-6 else 'east'


def wall_segments(s, axis, at, frm, to, gaps, kind, ceil, bays_full):
    """[(a, b, z0, z1)] along the wall: full height between the gaps, the headers and sill walls at the gaps."""
    ext = kind == 'ext'
    a0, a1 = (frm - H.EXT_T, to + H.EXT_T) if ext else (frm, to)
    dh = H.DOOR_H0 if s == 0 else H.DOOR_H1
    out = []
    cur = a0
    for g0, g1, gk in sorted(gaps):
        out.append((cur, g0, 0.0, ceil))
        if gk == 'window':
            if not (bays_full and axis == 'y' and at > 1 and (g1 - g0) > 2.5):
                out.append((g0, g1, 0.0, A.SILL))
                out.append((g0, g1, A.HEAD, ceil))
        elif gk == 'open':
            pass
        else:
            head = 2.4 if gk in ('pocket', 'front', 'back') else dh
            out.append((g0, g1, head, ceil))
        cur = g1
    out.append((cur, a1, 0.0, ceil))
    return [o for o in out if o[1] - o[0] > 1e-6 and o[3] - o[2] > 1e-6]


def room_breaks(s, axis, a, b):
    """The points along a wall (a to b) where a room on either side of it begins or ends."""
    cuts = set()
    for r in list(H.rooms) + list(H.room_parts):
        if r[0] != s:
            continue
        for c in ((r[2], r[4]) if axis == 'y' else (r[3], r[5])):
            if a + 1e-6 < c < b - 1e-6:
                cuts.add(c)
    return [a] + sorted(cuts) + [b]


def wall_uv(axis, zf):
    """Metres along the face, up from the floor: a wall's faces along its run, its ends across it, its top flat."""
    def f(co, n, axis=axis, zf=zf):
        if abs(n.z) > 0.5:
            return (co.x, co.y)
        if axis == 'y':
            return (co.y if abs(n.x) > 0.5 else co.x, co.z - zf)
        return (co.x if abs(n.y) > 0.5 else -co.y, co.z - zf)
    return f


def wall_halves(s, axis, at, kind, seg, z0, coll):
    """
    A wall segment as two half slabs, each side in the finish of the room it faces, split where the rooms along it change
    (a wall runs past several rooms), and in the bath tiled to Art B's 1.2 m with the paint above.
    """
    a, b, h0, h1 = seg
    obs = []
    if kind == 'ext':
        lo, hi = (at - H.EXT_T, at) if at < 1e-6 else (at, at + H.EXT_T)
    else:
        lo, hi = at - H.WALL_T / 2, at + H.WALL_T / 2
    mid = 0.5 * (lo + hi)
    zf = 0.0 if s == 0 else H.UP
    uvf = wall_uv(axis, zf)
    stops = room_breaks(s, axis, a, b)
    for half, (c0, c1) in ((0, (lo, mid)), (1, (mid, hi))):
        probe = (c0 + c1) / 2 + (-0.3 if half == 0 else 0.3)
        runs = []                                                     # [(a, b, room)], neighbours in one room merged
        for p, q in zip(stops, stops[1:]):
            m = min(max(0.5 * (p + q), 0.01), (H.W if axis == 'y' else H.D) - 0.01)
            room = room_at(s, m, probe) if axis == 'y' else room_at(s, probe, m)
            if runs and runs[-1][2] == room:
                runs[-1] = (runs[-1][0], q, room)
            else:
                runs.append((p, q, room))
        for p, q, room in runs:
            base = finish_material(wall_key(room))
            bands = [(h0, h1, base)]
            rf = room_finish(room)
            if rf.get('walls_to') and rf.get('walls_above'):
                cut = float(rf['walls_to'])
                above = b_material(rf['walls_above']) or finish_material('ceiling')
                if h0 >= cut:
                    bands = [(h0, h1, above)]
                elif h1 > cut:
                    bands = [(h0, cut, base), (cut, h1, above)]
            for z_a, z_b, mat in bands:
                if axis == 'y':
                    obs.append(_box_prop('wall', p, q, c0, c1, zf + z_a, zf + z_b, mat, uv=uvf, coll=coll))
                else:
                    obs.append(_box_prop('wall', c0, c1, p, q, zf + z_a, zf + z_b, mat, uv=uvf, coll=coll))
    return obs


def slab(coll, ceiling_below=True):
    """The floor between the storeys (3.0 to 3.2), its stairwell cut out."""
    obs = []
    rects = cut_rect([(0.0, 0.0, H.W, H.D)], H.void)                  # inside the exterior walls (they run up through it)
    for a, b, c, d in rects:
        obs.append(_box_prop('slab', a, c, b, d, H.CEIL0, H.UP - 0.031, finish_material('ceiling'), coll=coll))
    return obs


# ----------------------------------------------------------------------------------------------- furniture stand-ins
def stand_in(name, x0, y0, x1, y1, z0, h, coll, hexstr='#9A958C'):
    return _box_prop('stand-in ' + name, x0, x1, y0, y1, z0, z0 + h, fb.material('REVIEW_standin', hexstr, 0.9), coll=coll)


def place(ob, x, y, storey=0, facing='+y', z=0.0):
    """Put a free piece at plan (x, y), its front (-Y) facing the plan direction given ('+y' toward the street)."""
    rot = {'+y': 0.0, '-y': 180.0, '+x': 90.0, '-x': -90.0}[facing]
    ob.location = A.P(x, y, (0.0 if storey == 0 else H.UP) + z)
    ob.rotation_euler = (0.0, 0.0, math.radians(rot))
    return ob


# ----------------------------------------------------------------------------------------------- lights, cameras, render
def clear_lights():
    for ob in list(bpy.data.objects):
        if ob.type == 'LIGHT':
            bpy.data.objects.remove(ob, do_unlink=True)


def world(hexstr, strength):
    w = bpy.data.worlds.get('review') or bpy.data.worlds.new('review')
    bpy.context.scene.world = w
    try:
        w.use_nodes = True
    except Exception:
        pass
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (*fb.rgb(hexstr), 1.0)
    bg.inputs[1].default_value = strength


def light(kind, loc, energy, hexstr, size=0.1, rot=None, name='light'):
    ld = bpy.data.lights.new(name, kind)
    ld.energy = energy
    ld.color = fb.rgb(hexstr)
    if kind == 'AREA':
        ld.shape = 'RECTANGLE'
        ld.size, ld.size_y = size if isinstance(size, tuple) else (size, size)
    elif kind in ('POINT', 'SPOT'):
        ld.shadow_soft_size = size
    elif kind == 'SUN':
        ld.angle = math.radians(size)
    ob = bpy.data.objects.new(name, ld)
    bpy.context.scene.collection.objects.link(ob)
    if hasattr(ob, 'visible_camera'):
        ob.visible_camera = False
    ob.location = loc
    if rot is not None:
        ob.rotation_euler = rot
    return ob


def sun(az, el, energy, hexstr):
    """az: degrees from plan +y (the street) toward plan +x (east); the sun shines from there."""
    a, e = math.radians(az), math.radians(el)
    to_sun = A.P(math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), math.sin(e))
    ob = light('SUN', (0, 0, 20), energy, hexstr, size=3.0, name='sun')
    ob.rotation_mode = 'QUATERNION'
    ob.rotation_quaternion = (-to_sun).to_track_quat('-Z', 'Y')
    return ob


def room_light(storey, x0, y0, x1, y1, watts=34.0, spacing=2.3):
    """
    Review daylight for a room: a grid of soft point lights under its ceiling (review only: the room's shape and the pieces'
    forms read evenly; the night renders use her lamps alone). Point lights, not panels: a panel's unlit back would shade the
    ceiling above it.
    """
    z = (H.CEIL0 if storey == 0 else H.UP + H.CEIL1) - 0.45
    nx = max(1, round((x1 - x0) / spacing))
    ny = max(1, round((y1 - y0) / spacing))
    obs = []
    for i in range(nx):
        for j in range(ny):
            x = x0 + (x1 - x0) * (i + 0.5) / nx
            y = y0 + (y1 - y0) * (j + 0.5) / ny
            obs.append(light('POINT', A.P(x, y, z), watts, '#FFF1DF', size=0.25, name='room light'))
    return obs


def lamp_light(lamp_name, watts=60.0, radius=0.05):
    for s, name, x, y, h, kind, room in H.lamps:
        if name == lamp_name:
            z = (0.0 if s == 0 else H.UP) + h
            return light('POINT', A.P(x, y, z), watts, '#FFA757', size=radius, name='lamp ' + name)
    raise KeyError(lamp_name)


def cam(pos, target, fov_v):
    cd = bpy.data.cameras.new('cam')
    cd.sensor_fit = 'VERTICAL'
    cd.sensor_height = 24.0
    cd.lens = 12.0 / math.tan(math.radians(fov_v) / 2)
    cd.clip_start = 0.02
    cd.clip_end = 200
    ob = bpy.data.objects.new('cam', cd)
    ob.location = Vector(pos)
    ob.rotation_mode = 'QUATERNION'
    ob.rotation_quaternion = (Vector(target) - Vector(pos)).to_track_quat('-Z', 'Y')
    bpy.context.scene.collection.objects.link(ob)
    bpy.context.scene.camera = ob
    return ob


def first_person(x, y, storey, tx, ty, tz, eye=1.65, fov=65.0):
    """Ace's eye at plan (x, y), looking at plan (tx, ty) at height tz over the same storey's floor."""
    z0 = 0.0 if storey == 0 else H.UP
    return cam(A.P(x, y, z0 + eye), A.P(tx, ty, z0 + tz), fov)


def house_view(fx, fy, fz, distance=13.0, pitch=52.0, yaw_east=12.0, fov=44.0):
    """The house view: from the street side, a little east, `pitch` down, `distance` from the focus (plan)."""
    p, a = math.radians(pitch), math.radians(yaw_east)
    horiz = distance * math.cos(p)
    pos = A.P(fx + horiz * math.sin(a), fy + horiz * math.cos(a), fz + distance * math.sin(p))
    return cam(pos, A.P(fx, fy, fz), fov)


def render(path, res=(1000, 625), samples=40, exposure=0.0, view='Standard'):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 5
    sc.cycles.diffuse_bounces = 3
    sc.cycles.glossy_bounces = 2
    sc.cycles.transmission_bounces = 2
    sc.cycles.transparent_max_bounces = 6
    sc.cycles.sample_clamp_indirect = 4.0
    sc.render.threads_mode = 'AUTO'
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = False
    sc.view_settings.view_transform = view
    sc.view_settings.look = 'None'
    sc.view_settings.exposure = exposure
    sc.render.image_settings.file_format = 'PNG'
    sc.render.filepath = path
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.render.render(write_still=True)
    print('wrote', os.path.relpath(path, REPO))
    return path


def backface_override(on):
    vl = bpy.context.view_layer
    if not on:
        vl.material_override = None
        return
    m = bpy.data.materials.get('REVIEW_backfaces') or bpy.data.materials.new('REVIEW_backfaces')
    try:
        m.use_nodes = True
    except Exception:
        pass
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    front = nt.nodes.new('ShaderNodeBsdfDiffuse')
    front.inputs['Color'].default_value = (0.6, 0.6, 0.6, 1.0)
    back = nt.nodes.new('ShaderNodeEmission')
    back.inputs['Color'].default_value = (1.0, 0.0, 0.0, 1.0)
    back.inputs['Strength'].default_value = 1.0
    mix = nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(geo.outputs['Backfacing'], mix.inputs['Fac'])
    nt.links.new(front.outputs['BSDF'], mix.inputs[1])
    nt.links.new(back.outputs['Emission'], mix.inputs[2])
    nt.links.new(mix.outputs['Shader'], out.inputs['Surface'])
    vl.material_override = m


def hide(objs, hidden=True):
    for o in objs:
        o.hide_render = hidden


# ----------------------------------------------------------------------------------------------- the groups
import export_grace_home_arch as X  # noqa: E402  (the manifest's places: the review stands every piece where the manifest says)

PIECE_AT = {}       # piece name -> its objects in the scene


def put(names, storeys=(0, 1)):
    """Build Art A's pieces and stand each where the manifest's 'place' says (every place, for those used more than once)."""
    entries = {e[0]: e for e in X.pieces()}
    for name in names:
        if name not in A.BUILDERS:
            continue
        _, frame, what, rests, plc = entries[name]
        if frame == 'plan':
            PIECE_AT[name] = [A.BUILDERS[name]()]
            continue
        s = plc.get('storey', 0)
        if s not in storeys:
            continue
        spots = plc.get('plan_each') or [plc.get('plan')]
        facings = plc.get('front_toward_each') or [plc.get('front_toward', '+y')] * len(spots)
        obs = []
        for spot, facing in zip(spots, facings):
            ob = A.BUILDERS[name]()
            ob['piece'] = name
            place(ob, spot[0], spot[1], s, facing, z=spot[2] if len(spot) > 2 else 0.0)
            obs.append(ob)
        PIECE_AT[name] = obs


def gh_piece(builder, x, y, storey, facing, z=0.0):
    ob = builder().finish()
    return place(ob, x, y, storey, facing, z)


def furniture_stand_ins(storey, skip=()):
    """Grey boxes at the plan's furniture footprints (Art B's pieces and the GH ones this group doesn't build)."""
    for f in H.furniture:
        s, name, x0, y0, x1, y1, h, kind = f
        if s == storey and name not in skip:
            stand_in(name, x0, y0, x1, y1, 0.0 if s == 0 else H.UP, h, fb.collection(COLL))


def everything(fn):
    return [o for o in bpy.data.objects if fn(o)]


def lamps_on(names, watts=None):
    """Light these plan lamps (2700 K point lights at the pieces' Glow) and only these pieces' glows."""
    watts = watts or {}
    off = bpy.data.materials.get('REVIEW_glow_off')
    if off is None:
        off = fb.material('REVIEW_glow_off', A.GHM_MATERIALS['GHM_Glow_Warm'][0], rough=0.6)
    set_glow(True)
    lit = []
    for piece, (lamp_name, kind) in A.LAMP_FOR.items():
        for ob in PIECE_AT.get(piece, []):
            glow = next((c for c in ob.children if c.name.startswith('Glow')), None)
            if glow is None:
                continue
            on = lamp_name in names
            glow.data.materials[0] = bpy.data.materials['GHM_Glow_Warm'] if on else off
            glow.visible_shadow = False                 # as in Unity (the Glow children cast no shadows: the light sits inside them)
            if on:
                bpy.context.view_layer.update()
                light('POINT', glow.matrix_world.translation, watts.get(lamp_name, 45.0), '#FFA757', size=0.04, name='lamp ' + lamp_name)
                lit.append(lamp_name)
    return lit


def night(lamps, extra=(), world_hex='#1B2433', world_strength=0.18, watts=None):
    clear_lights()
    world(world_hex, world_strength)
    lamps_on(lamps, watts)
    for kind, loc, energy, hexstr, size in extra:
        light(kind, loc, energy, hexstr, size=size, name='extra')


def day():
    clear_lights()
    world('#C9D3DC', 0.35)
    for s, rn, x0, y0, x1, y1 in H.rooms:
        room_light(s, x0, y0, x1, y1)
    set_glow(False)


def view_house(storey):
    """The game's cut-away for the house view: no ceilings, no street wall, the other storey's shell hidden above."""
    for o in bpy.data.objects:
        k = o.get('kind')
        if k is None:
            continue
        st = o.get('storey')
        o.hide_render = (k == 'ceiling') or (o.get('side') == 'street') or (st is not None and st > storey)
    for name, obs in PIECE_AT.items():
        for ob in obs:
            if name.startswith('GHM_Lamp') and name != 'GHM_Lamp_DeskLamp':
                ob.hide_render = True
                for c in ob.children_recursive:
                    c.hide_render = True
            # the bays stand out of the street wall, which the house view cuts away: they go with it on both storeys
            if name in ('GHM_BayWindow_U', 'GHM_BayWindow_G') or (storey == 0 and name == 'GHM_StairRail') or \
                    (storey == 0 and ob.location.z > H.UP - 0.5 and name != 'GHM_Stairs'):
                ob.hide_render = True
                for c in ob.children_recursive:
                    c.hide_render = True
    for o in bpy.data.objects:
        if o.name.startswith('stand-in') and storey == 0 and o.matrix_world.translation.z > H.UP - 0.5:
            o.hide_render = True


def view_inside():
    for o in bpy.data.objects:
        if o.type in ('MESH', 'EMPTY'):
            o.hide_render = False


GROUPS = {}


def group(fn):
    GROUPS[fn.__name__.replace('group_', '')] = fn
    return fn


@group
def group_hall():
    fb.clear_scene()
    PIECE_AT.clear()
    build_shell(storeys=(0, 1), ceilings=True)
    put(['GHM_Stairs', 'GHM_StairRail', 'GHM_FrontDoor', 'GHM_Doorway_1.4', 'GHM_Doorway_1.2', 'GHM_BedroomDoors', 'GHM_BackDoor',
         'GHM_Lamp_HallLight', 'GHM_Lamp_BackHallLight', 'GHM_Lamp_LandingLight', 'GHM_PocketDoors', 'GHM_Sash_1.0'])
    gh_piece(gh.coat_stand, 2.175, 13.625, 0, '-x')
    dress_materials()
    fp = [
        ('hall-1-fp-from-the-front-door', lambda: first_person(1.5, 13.45, 0, 0.75, 8.0, 1.3)),
        ('hall-2-fp-foot-of-the-stairs-looking-up', lambda: first_person(0.62, 11.15, 0, 0.55, 5.9, 3.9)),
        ('hall-3-fp-first-tread', lambda: first_person(0.55, 10.38, 0, 0.55, 7.6, 2.3, eye=0.2 + 1.65)),
        ('hall-4-fp-half-landing-down-to-the-door', lambda: first_person(0.5, 7.95, 0, 1.1, 14.0, 1.1, eye=H.half_landing[2] + 1.65)),
        ('hall-5-fp-the-passage-and-the-spandrel', lambda: first_person(2.1, 4.2, 0, 1.0, 9.4, 1.2)),
        ('hall-6-fp-the-front-door-from-the-hall', lambda: first_person(1.75, 11.2, 0, 1.1, 14.1, 1.35)),
    ]
    hv = [('hall-7-house-view-ground', 0, lambda: house_view(1.6, 8.0, 0.6)),
          ('hall-8-house-view-upstairs', 1, lambda: house_view(1.6, 7.0, H.UP + 0.6))]
    nights = [('hall-9-night-the-scare-from-below', ['the landing light', 'the hall light'], lambda: first_person(0.62, 11.15, 0, 0.55, 5.9, 3.9)),
              ('hall-10-night-from-the-front-door', ['the hall light'], lambda: first_person(1.5, 13.45, 0, 0.75, 8.0, 1.3))]
    return fp, hv, nights


@group
def group_kitchen():
    fb.clear_scene()
    PIECE_AT.clear()
    build_shell(storeys=(0,), ceilings=True)
    put(['GHM_KitchenRun', 'GHM_Island', 'GHM_Stool', 'GHM_Kettle', 'GHM_Sash_1.2_Kitchen', 'GHM_Doorway_1.4', 'GHM_Lamp_KitchenLight',
         'GHM_Lamp_UnderCupboards', 'GHM_BackDoor', 'GHM_Stairs', 'GHM_Lamp_BackHallLight', 'GHM_Lamp_DiningLight'], storeys=(0,))
    f = {r[1]: r for r in H.furniture}
    gh_piece(gh.fridge, 0.5 * (f['fridge'][2] + f['fridge'][4]), 0.5 * (f['fridge'][3] + f['fridge'][5]), 0, '+y')
    furniture_stand_ins(0, skip=('counter', 'fridge', 'the island', 'stool'))
    dress_materials()
    fp = [
        ('kitchen-1-fp-from-the-dining-room-doorway', lambda: first_person(3.6, 4.95, 0, 5.2, 0.4, 1.05)),
        ('kitchen-2-fp-from-the-kettle', lambda: first_person(4.45, 1.75, 0, 5.3, 0.3, 1.25)),
        ('kitchen-3-fp-the-cups-cupboard-open', lambda: (open_cups(), first_person(5.55, 1.55, 0, 6.15, 0.25, 1.95))),
        ('kitchen-4-fp-crouched-behind-the-island', lambda: (shut_cups(), first_person(5.6, 3.95, 0, 4.7, 1.0, 1.3, eye=0.92))),
        ('kitchen-5-fp-the-sink-and-window', lambda: first_person(3.2, 1.9, 0, 3.7, 0.0, 1.35)),
    ]
    hv = [('kitchen-6-house-view', 0, lambda: house_view(5.2, 2.6, 0.5))]
    nights = [('kitchen-7-night-from-the-dining-room', ['the kitchen light', 'under the cupboards'], lambda: first_person(3.6, 4.95, 0, 5.2, 0.4, 1.05)),
              ('kitchen-8-night-the-cupboard-light-only', ['under the cupboards'], lambda: first_person(4.45, 1.75, 0, 5.3, 0.3, 1.25))]
    return fp, hv, nights


def open_cups(degrees=100.0):
    for ob in PIECE_AT.get('GHM_KitchenRun', []):
        for c in ob.children:
            if c.name.startswith('Door'):
                c.rotation_euler = (0.0, 0.0, math.radians(-degrees))


def shut_cups():
    open_cups(0.0)


def open_leaf(piece, leaf, degrees):
    """Turn a leaf as the manifest's 'opens' says (Blender's Z turn is minus Unity's Y turn)."""
    for ob in PIECE_AT.get(piece, []):
        for c in ob.children:
            if c.name.startswith(leaf):
                op = X.OPENS.get((piece, leaf))
                sign = -1.0 if op and op['turn_y_deg'] > 0 else 1.0
                c.rotation_euler = (0.0, 0.0, math.radians(sign * degrees))


@group
def group_landing():
    fb.clear_scene()
    PIECE_AT.clear()
    build_shell(storeys=(0, 1), ceilings=True)
    put(['GHM_Stairs', 'GHM_StairRail', 'GHM_BedroomDoors', 'GHM_Doorway_1.2', 'GHM_Sash_1.0', 'GHM_Lamp_LandingLight', 'GHM_Lamp_BedroomLight',
         'GHM_BayWindow_U', 'GHM_Lamp_DeskLamp', 'GHM_FrontDoor'])      # the front door: her view down the stairs ends at it
    import grace_house_v2 as gh2
    f = {r[1]: r for r in H.furniture}
    for nm in ('bedside table', 'her bedside table'):
        r = f[nm]
        gh_piece(gh2.bedside_table, 0.5 * (r[2] + r[4]), 0.5 * (r[3] + r[5]), 1, '+y')
    r = f['her bedside table']
    gh_piece(gh2.bedside_lamp, 0.5 * (r[2] + r[4]), 0.5 * (r[3] + r[5]), 1, '+y', z=0.55)
    furniture_stand_ins(1, skip=('bedside table', 'her bedside table'))
    dress_materials()
    fp = [
        ('landing-1-fp-along-the-landing-to-her-doors', lambda: (open_leaf('GHM_BedroomDoors', 'Leaf', 0), first_person(1.75, 6.4, 1, 2.3, 10.0, 1.2))),
        ('landing-2-fp-her-doors-from-the-landing', lambda: first_person(1.2, 9.6, 1, 2.45, 10.0, 1.2)),
        ('landing-3-fp-from-her-bed-one-leaf-open', lambda: (open_leaf('GHM_BedroomDoors', 'Leaf_L', 80), first_person(3.6, 11.4, 1, 2.45, 10.0, 1.1))),
        ('landing-4-fp-the-stair-top-and-the-rail', lambda: (open_leaf('GHM_BedroomDoors', 'Leaf', 0), first_person(1.8, 4.3, 1, 0.9, 8.0, 0.4))),
        ('landing-5-fp-the-scare-her-view-down', lambda: first_person(0.55, 5.95, 0, 1.1, 14.0, 1.0, eye=H.stairs_second[-3][2] + 1.55)),
    ]
    hv = [('landing-6-house-view-upstairs', 1, lambda: house_view(3.0, 8.5, H.UP + 0.6))]
    nights = [('landing-7-night-the-landing-light', ['the landing light'], lambda: first_person(1.75, 6.4, 1, 2.3, 10.0, 1.2))]
    return fp, hv, nights


@group
def group_bath():
    fb.clear_scene()
    PIECE_AT.clear()
    build_shell(storeys=(1,), ceilings=True)
    put(['GHM_Bath', 'GHM_Basin', 'GHM_BathMirror', 'GHM_WC', 'GHM_Sash_1.0_Bath', 'GHM_Doorway_1.2', 'GHM_Lamp_BathLight', 'GHM_Sash_1.2',
         'GHM_Lamp_BoxRoomBulb', 'GHM_Sash_1.0'], storeys=(1,))
    furniture_stand_ins(1, skip=('bath', 'basin', 'WC'))
    dress_materials()
    fp = [
        ('bath-1-fp-from-the-photo-room-door', lambda: first_person(4.1, 4.9, 1, 3.5, 0.4, 0.9)),
        ('bath-2-fp-the-wc-by-the-door', lambda: first_person(4.5, 1.3, 1, 2.85, 4.1, 1.25)),
        ('bath-3-fp-the-bath-from-the-landing-door', lambda: first_person(2.2, 2.0, 1, 3.6, 0.5, 0.8)),
        ('bath-4-fp-the-box-room-bulb', lambda: first_person(5.6, 3.9, 1, 6.6, 1.5, 1.6)),
    ]
    hv = [('bath-5-house-view', 1, lambda: house_view(4.4, 2.3, H.UP + 0.5))]
    nights = [('bath-6-night-the-bath-light', ['the bath light'], lambda: first_person(4.1, 4.9, 1, 3.5, 0.4, 0.9))]
    return fp, hv, nights


@group
def group_bay():
    fb.clear_scene()
    PIECE_AT.clear()
    build_shell(storeys=(0,), ceilings=True)
    put(['GHM_BayWindow_G', 'GHM_PocketDoors', 'GHM_Doorway_1.4', 'GHM_FrontDoor', 'GHM_Stairs', 'GHM_Lamp_HallLight'], storeys=(0,))
    f = {r[1]: r for r in H.furniture}
    c = lambda nm: (0.5 * (f[nm][2] + f[nm][4]), 0.5 * (f[nm][3] + f[nm][5]))
    gh_piece(gh.armchair, *c('her armchair'), 0, '-y')
    ob = gh_piece(gh.tv_cabinet, *c('TV cabinet'), 0, '-x')
    gh_piece(gh.tv, *c('TV'), 0, '-x', z=0.5)
    sl = next(l for l in H.lamps if l[1] == 'her standard lamp')
    gh_piece(gh.standard_lamp, sl[2], sl[3], 0, '+y')
    furniture_stand_ins(0, skip=('her armchair', 'TV cabinet', 'TV'))
    dress_materials()
    fp = [
        ('bay-1-fp-the-front-room-from-the-pocket-doors', lambda: first_person(4.8, 9.6, 0, 5.5, 14.4, 1.4)),
        ('bay-2-fp-her-window-from-her-spot', lambda: first_person(5.5, 13.2, 0, 5.5, 14.9, 1.5)),
        ('bay-3-fp-the-pocket-doors-from-the-front-room', lambda: first_person(5.6, 12.4, 0, 4.8, 9.0, 1.3)),
    ]
    hv = [('bay-4-house-view', 0, lambda: house_view(5.2, 11.5, 0.5))]
    street = (('POINT', A.P(7.5, 16.2, 4.2), 260.0, '#FFC27A', 0.15),)          # her lamp post across the pavement, lit
    nights = [('bay-5-night-through-the-nets', ['her standard lamp'], lambda: first_person(5.0, 12.2, 0, 5.5, 14.9, 1.45)),
              ('bay-6-night-the-front-room', ['her standard lamp'], lambda: first_person(4.8, 9.6, 0, 5.5, 14.4, 1.4))]
    return fp, hv, nights, street


@group
def group_lamps():
    """Every light fitting in a row under one ceiling, at its real drop: unlit, then lit."""
    fb.clear_scene()
    PIECE_AT.clear()
    coll = fb.collection(COLL)
    _box_prop('floor', -4.0, 15.0, -6.0, 2.5, -0.03, 0.0, finish_material('boards'), coll=coll)
    _box_prop('ceiling', -4.0, 15.0, -6.0, 2.5, 3.0, 3.03, finish_material('ceiling'), coll=coll)
    _box_prop('back wall', -4.0, 15.0, 2.5, 2.7, 0.0, 3.0, finish_material('cream'), coll=coll)
    x = 0.0
    for piece, (lamp_name, kind) in A.LAMP_FOR.items():
        ob = A.BUILDERS[piece]()
        if kind == 'desk':
            _box_prop('bureau stand-in', x - 0.3, x + 0.3, 0.3, 0.8, 0.0, 1.0, fb.material('REVIEW_standin', '#7A5A3C', 0.8), coll=coll)
            ob.location = A.P(x, 0.55, 1.0)
            ob.rotation_euler = (0, 0, math.radians(180))
        elif kind == 'strip':
            _box_prop('cupboard stand-in', x - 0.5, x + 0.5, 0.2, 0.55, 1.5, 2.3, bpy.data.materials.get('GHM_Paint_Sage') or A.M('GHM_Paint_Sage'), coll=coll)
            ob.location = A.P(x, 0.4, 1.5)
        else:
            ob.location = A.P(x, 0.4, 3.0)
        PIECE_AT[piece] = [ob]
        x += 1.2
    dress_materials()
    every = [l for l, k in A.LAMP_FOR.values()]
    shots = [('hall-bells-and-dining-fringe', 1.2, 3.0, 41.0, 1.75, 2.1),               # x 0, 1.2, 2.4
             ('kitchen-flush-cupboard-strip-landing-globe', 4.8, 2.2, 41.0, 0.9, 2.0),   # 3.6, 4.8, 6.0: crouched, under the cupboard
             ('bedroom-drum-desk-lamp-bath-flush-bulb', 9.0, 3.6, 45.0, 1.75, 2.1)]      # 7.2, 8.4, 9.6, 10.8
    view = lambda cx, back, fov, eye, look: (lambda: cam(A.P(cx, 0.4 - back, eye), A.P(cx, 0.4, look), fov))
    fp = [('lamps-%d-%s' % (i + 1, s[0]), view(*s[1:])) for i, s in enumerate(shots)]
    nights = [('lamps-%d-%s-lit' % (i + 4, s[0]), every, view(*s[1:])) for i, s in enumerate(shots)]
    return fp, [], nights


def run_group(name, opts):
    out = GROUPS[name]()
    fp, hv, nights = out[:3]
    extra = out[3] if len(out) > 3 else ()
    draft = opts.get('draft')
    res = (760, 475) if draft else (1000, 625)
    samples = 16 if draft else 32                 # the brief's 32 to 64, denoised
    only = opts.get('only')
    suffix = '-backfaces' if opts.get('backfaces') else ''
    if opts.get('backfaces'):
        backface_override(True)
    day()
    for shot, aim in fp:
        if only and not any(o in shot for o in only):
            continue
        view_inside()
        aim()
        render(os.path.join(OUT, shot + suffix + '.png'), res, samples)
    for shot, storey, aim in hv:
        if only and not any(o in shot for o in only):
            continue
        view_inside()
        view_house(storey)
        aim()
        clear_lights()
        world('#C9D3DC', 0.55)
        sun(160, 48, 3.0, '#FFF1DE')
        render(os.path.join(OUT, shot + suffix + '.png'), res, samples)
        day()
    if opts.get('backfaces'):
        return
    for shot, lamps, aim in nights:
        if only and not any(o in shot for o in only):
            continue
        view_inside()
        night(lamps, extra, watts={'her standard lamp': 90.0, 'under the cupboards': 35.0, 'the landing light': 110.0, 'the hall light': 110.0,
                                   'the kitchen light': 110.0, 'the bath light': 90.0, 'the bedroom light': 90.0, 'her desk lamp': 40.0})
        if 'her standard lamp' in lamps:
            sl = next(l for l in H.lamps if l[1] == 'her standard lamp')
            light('POINT', A.P(sl[2], sl[3], sl[4] - 0.25), 90.0, '#FFA757', size=0.06, name='standard lamp')
        aim()
        render(os.path.join(OUT, shot + '.png'), res, samples + 8, exposure=0.6, view='AgX')
    shut_cups()


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    opts = {'draft': '--draft' in args, 'backfaces': '--backfaces' in args}
    only = [a.split('=', 1)[1] for a in args if a.startswith('--only=')]
    opts['only'] = only[0].split(',') if only else None
    groups = [a for a in args if not a.startswith('--')] or list(GROUPS)
    for g in groups:
        run_group(g, opts)
