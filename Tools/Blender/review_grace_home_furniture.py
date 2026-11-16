"""
Review renders of Grace's new furniture and finishes, in her rooms (16 Nov 2026; art brief B): each room built from the
plan (Tools/claude/grace_house/house.py: its floors, its walls with their openings as slabs, skirting, picture rail and
cornice, the ceiling) in the finishes (grace_home_textures.py's pictures), every piece of furniture at its plan place
(H.furniture) turned to face into the room: the new GHM_ pieces (grace_home_furniture.py), Grace's GH_ ones from their own
scripts, Art A's fixtures from their FBX when they exist (grey stand-ins when they don't).

  python Tools/Blender/review_grace_home_furniture.py <room> [views] [width]
      room:  front | dining | bedroom | photo | box | hall | all   (or: sheet, the contact sheet of every render)
      views: fp,house,night (default all three), or a piece's own shot name (see SHOTS)

Three views a room, as the game sees it: first person (eye 1.65 m, 65 degree vertical lens, where a player stands);
the house view (CmShopCam's 44 degree lens, 52 degree pitch, 13 m from the room's middle, from the street side and a
little from the east, the ceiling and the street wall cut away); night (her lamps at 2700 K where the plan hangs them, a
dim blue fill). Renders go to Tools/Blender/out/grace-home-furniture/ (not kept in git).

The woods carry a review-only grain (written beside the renders) standing in for the Unity side's wood textures; brass
and every other material render with metallic 0, as in the game.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(REPO, 'Tools', 'claude', 'grace_house'))

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import fixit_blender as fb  # noqa: E402
import grace_house as gh  # noqa: E402
import grace_house_v2 as gh2  # noqa: E402
import grace_home_furniture as gf  # noqa: E402
import grace_home_textures as gt  # noqa: E402
import house as H  # noqa: E402

OUT = os.path.join(HERE, 'out', 'grace-home-furniture')
TEX = os.path.join(REPO, 'Assets', 'Art', 'Textures', 'GraceHome')
MODELS = os.path.join(REPO, 'Assets', 'Art', 'Models', 'GraceHome')
CEIL = {0: H.CEIL0, 1: H.CEIL1}
FLOOR_Z = {0: 0.0, 1: H.UP}
WARM = (1.0, 0.70, 0.42)                     # 2700 K, as linear RGB
TRIM = 'HK_Trim_Paint'

# ------------------------------------------------------------------------------------------------------------- materials


def review_grain():
    """A seamless wood grain (grey-scale, 1 m a tile, the grain along u) for the review renders only."""
    path = os.path.join(OUT, 'review_wood_grain.png')
    if os.path.exists(path):
        return path
    from PIL import Image
    n = 1024
    streak = gt.pnoise((n, n), (1.0, 1.0), 1.2, 4401, f_lo=1.0, aniso=(1.0, 14.0))
    fine = gt.pnoise((n, n), (1.0, 1.0), 0.6, 4402, f_lo=40.0, aniso=(1.0, 20.0))
    v = (np.arange(n, dtype=np.float32) + 0.5) / n
    wob = gt.pnoise((n, n), (1.0, 1.0), 2.0, 4403, f_lo=1.0, f_hi=8.0) * 0.02
    rings = np.exp(-((((v[:, None] + wob) / 0.006) % 1.0 - 0.75) / 0.12) ** 2)
    g = 0.5 + 0.22 * streak + 0.10 * fine - 0.16 * rings
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(np.clip(g * 255, 0, 255).astype(np.uint8)).save(path)
    return path


_images = {}


def image(path):
    if path not in _images:
        _images[path] = bpy.data.images.load(path, check_existing=True)
    return _images[path]


def mat_nodes(m):
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    return nt, bsdf


def textured(m, d):
    """A GHM_ material in Blender as the Unity step makes it: its picture (scaled by repeat_m, offset by offset_m, on the
    mesh's metre UVs), tinted when tint, its normal map, alpha when transparent."""
    nt, bsdf = mat_nodes(m)
    for n in list(nt.nodes):
        if n.type in ('TEX_IMAGE', 'MAPPING', 'TEX_COORD', 'MIX', 'NORMAL_MAP', 'MATH', 'MIX_RGB'):
            nt.nodes.remove(n)
    tc = nt.nodes.new('ShaderNodeTexCoord')
    mp = nt.nodes.new('ShaderNodeMapping')
    rep = d.get('repeat_m')
    off = d.get('offset_m', [0.0, 0.0])
    if rep:
        mp.inputs['Scale'].default_value = (1.0 / rep[0], 1.0 / rep[1], 1.0)
        mp.inputs['Location'].default_value = (-off[0] / rep[0], -off[1] / rep[1], 0.0)
    nt.links.new(tc.outputs['UV'], mp.inputs['Vector'])
    tx = nt.nodes.new('ShaderNodeTexImage')
    tx.image = image(os.path.join(TEX, d['texture']))
    tx.extension = 'EXTEND' if d.get('clamp') else 'REPEAT'
    tx.interpolation = 'Cubic'
    nt.links.new(mp.outputs['Vector'], tx.inputs['Vector'])
    col = tx.outputs['Color']
    if d.get('tint'):
        mix = nt.nodes.new('ShaderNodeMix')
        mix.data_type = 'RGBA'
        mix.blend_type = 'MULTIPLY'
        mix.inputs['Factor'].default_value = 1.0
        nt.links.new(col, mix.inputs['A'])
        mix.inputs['B'].default_value = (*fb.rgb(d['hex']), 1.0)
        col = mix.outputs['Result']
    nt.links.new(col, bsdf.inputs['Base Color'])
    if d.get('transparent'):
        nt.links.new(tx.outputs['Alpha'], bsdf.inputs['Alpha'])
    if d.get('normal'):
        nx = nt.nodes.new('ShaderNodeTexImage')
        nx.image = image(os.path.join(TEX, d['normal']))
        nx.image.colorspace_settings.name = 'Non-Color'
        nt.links.new(mp.outputs['Vector'], nx.inputs['Vector'])
        nm = nt.nodes.new('ShaderNodeNormalMap')
        nt.links.new(nx.outputs['Color'], nm.inputs['Color'])
        nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    bsdf.inputs['Roughness'].default_value = 1.0 - d['smoothness']


def wood(m, hexstr):
    nt, bsdf = mat_nodes(m)
    tc = nt.nodes.new('ShaderNodeTexCoord')
    tx = nt.nodes.new('ShaderNodeTexImage')
    tx.image = image(review_grain())
    tx.image.colorspace_settings.name = 'Non-Color'
    nt.links.new(tc.outputs['UV'], tx.inputs['Vector'])
    mix = nt.nodes.new('ShaderNodeMix')
    mix.data_type = 'RGBA'
    mix.blend_type = 'MULTIPLY'
    mix.inputs['Factor'].default_value = 1.0
    nt.links.new(tx.outputs['Color'], mix.inputs['A'])
    mix.inputs['B'].default_value = tuple(min(1.0, c * 2.0) for c in fb.rgb(hexstr)) + (1.0,)
    nt.links.new(mix.outputs['Result'], bsdf.inputs['Base Color'])


def dress_materials():
    """Every material in the scene the way the game draws it: metallic 0, its smoothness; GHM_ pictures; review grain on
    the woods; glow on the lamps' glow parts."""
    for m in bpy.data.materials:
        if m.node_tree is None:
            continue
        nt, bsdf = mat_nodes(m)
        bsdf.inputs['Metallic'].default_value = 0.0
        if 'Specular IOR Level' in bsdf.inputs:
            bsdf.inputs['Specular IOR Level'].default_value = 0.35
        if m.get('dressed'):
            continue
        name = m.name.split('.')[0]
        if name in gt.FINISH_MATERIALS:
            d = dict(gt.FINISH_MATERIALS[name])
            if d.get('tint'):
                d['hex'] = gt.FINISH_MATERIALS[name]['hex']
            textured(m, d)
        elif name.startswith('CC_Wood') or name == 'HK_Oak':
            wood(m, m.get('hex', '#8F5B32'))
        elif name == 'GH_Photo':                     # her snapshot, as the game draws every frame's photo
            path = os.path.join(REPO, 'Assets', 'Art', 'Textures', 'GraceHouse', 'GH_Photo.png')
            if os.path.exists(path):
                nt2, b2 = mat_nodes(m)
                tx = nt2.nodes.new('ShaderNodeTexImage')
                tx.image = image(path)
                tx.extension = 'EXTEND'
                nt2.links.new(tx.outputs['Color'], b2.inputs['Base Color'])
        m['dressed'] = True


# ------------------------------------------------------------------------------------------------------------- the rooms


def plan_room(storey, x, y):
    """The plan's room at (x, y) on a storey, or None outside."""
    for st, name, x0, y0, x1, y1 in list(H.rooms) + list(H.room_parts):
        if st == storey and x0 - 1e-6 <= x <= x1 + 1e-6 and y0 - 1e-6 <= y <= y1 + 1e-6:
            if storey == 1 and name == 'LANDING' and H.void[0] <= x <= H.void[2] and H.void[1] <= y <= H.void[3]:
                return 'VOID'
            return name
    return None


def room_floor(name):
    by = gt.FINISHES_BY_ROOM.get(name, {})
    return by.get('floor') or gt.FINISHES[H.finishes[name][0]]


def room_wall(name, z):
    by = gt.FINISHES_BY_ROOM.get(name, {})
    if 'walls_to' in by and z > by['walls_to'] + 1e-6:
        return by['walls_above']
    return gt.FINISHES[H.finishes[name][1]]


def mesh_object(name, bm, mats, coll):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob


def plan_uvs(ob, storey):
    """Metre UVs from the plan: floors and ceilings u = plan x, v = plan y; walls u along the wall (plan x or y), v up from
    the storey's floor; the hall's boards from the west wall."""
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new()
    uv = me.uv_layers.active.data
    z0 = FLOOR_Z[storey]
    for poly in me.polygons:
        n = poly.normal
        ax = max(range(3), key=lambda k: abs(n[k]))
        for li in poly.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            px, py, h = co.x, -co.y, co.z - z0
            if ax == 2:
                uv[li].uv = (px, py)
            elif ax == 1:
                uv[li].uv = (px if n.y < 0 else -px, h)
            else:
                uv[li].uv = (-py if n.x > 0 else py, h)


def build_storey(storey, coll, cut_street=False, ceiling=True):
    """Floors, walls (their openings as slabs, two bands so the bath's tiles stop at 1.2 m), skirting, picture rail,
    cornice and ceiling of a storey, in the plan's frame: Blender (x, -y, z) for plan (x, y, z)."""
    z0 = FLOOR_Z[storey]
    ch = CEIL[storey]
    door_h = H.DOOR_H0 if storey == 0 else H.DOOR_H1
    mats = {}

    def M(name):
        if name not in mats:
            if name == 'REVIEW_WallCap':
                mats[name] = fb.material(name, '#E4DED2', 0.8)
            else:
                mats[name] = gf.M(name) if name in gf.GHM_MATERIALS or not name.startswith('GHM_') else fb.material(name, '#FFFFFF', 0.8)
        return mats[name]
    # ---- floors (the landing's round the stairwell)
    bm = fb.bmesh.new()
    floor_mats = []
    for st, name, x0, y0, x1, y1 in list(H.rooms) + list(H.room_parts):
        if st != storey:
            continue
        rects = [(x0, y0, x1, y1)]
        if storey == 1 and name == 'LANDING':
            vx0, vy0, vx1, vy1 = H.void
            rects = [(x0, y0, x1, vy0), (x0, vy1, x1, y1), (vx1, vy0, x1, vy1)]
        fm = M(room_floor(name))
        if fm not in floor_mats:
            floor_mats.append(fm)
        for a, b, c, d in rects:
            vs = [bm.verts.new((a, -b, z0)), bm.verts.new((c, -b, z0)), bm.verts.new((c, -d, z0)), bm.verts.new((a, -d, z0))]
            f = bm.faces.new(vs)
            f.normal_update()
            if f.normal.z < 0:
                f.normal_flip()
            f.material_index = floor_mats.index(fm)
    fo = mesh_object('floor %d' % storey, bm, floor_mats, coll)
    plan_uvs(fo, storey)
    # ---- walls
    wall_pieces = []                                            # (x0, x1, y0, y1 (plan), z from, z to, is street wall)
    for st, axis, at, a0, a1, gaps, kind in H.walls:
        if st != storey:
            continue
        if kind == 'ext':
            t0, t1 = (at - H.EXT_T, at) if at <= 1e-6 else (at, at + H.EXT_T)
        else:
            t0, t1 = at - H.WALL_T / 2, at + H.WALL_T / 2
        street = axis == 'y' and abs(at - H.D) < 1e-6
        cuts = sorted(gaps)
        solid = []
        s = a0
        for g0, g1, gk in cuts:
            if g0 > s:
                solid.append((s, g0, 0.0, ch))
            if gk in ('door', 'bedroom', 'front', 'back'):
                solid.append((g0, g1, door_h, ch))
            elif gk == 'window':
                solid.append((g0, g1, 0.0, .9))
                solid.append((g0, g1, 2.4, ch))
            elif gk == 'pocket':
                solid.append((g0, g1, 2.4, ch))
            s = g1
        if s < a1:
            solid.append((s, a1, 0.0, ch))
        # split at the rooms' edges, so each stretch of wall takes the finish of the room it faces
        cuts_at = sorted({r[2] if axis == 'y' else r[3] for r in H.rooms + H.room_parts if r[0] == storey} |
                         {r[4] if axis == 'y' else r[5] for r in H.rooms + H.room_parts if r[0] == storey})
        split = []
        for s0, s1, h0, h1 in solid:
            edges = [s0] + [c for c in cuts_at if s0 + 1e-6 < c < s1 - 1e-6] + [s1]
            split += [(e0, e1, h0, h1) for e0, e1 in zip(edges, edges[1:])]
        solid = split
        for s0, s1, h0, h1 in solid:
            if axis == 'y':
                wall_pieces.append((s0, s1, t0, t1, h0, h1, street))
            else:
                wall_pieces.append((t0, t1, s0, s1, h0, h1, street))
    bm = fb.bmesh.new()
    wmats = []
    trims = fb.bmesh.new()
    for x0, x1, y0, y1, h0, h1, street in wall_pieces:
        if cut_street and street:
            continue
        bands = [(h0, h1)]
        if h0 < 1.2 < h1:
            bands = [(h0, 1.2), (1.2, h1)]
        for b0, b1 in bands:
            part = fb.zbox(x0, x1, -y1, -y0, z0 + b0, z0 + b1)
            for f in part.faces:
                c = f.calc_center_median()
                n = f.normal
                probe = c + n * 0.2
                room = plan_room(storey, probe.x, -probe.y)
                if n.z > 0.5:
                    mname = 'REVIEW_WallCap'
                elif room in (None, 'VOID'):
                    mname = 'GHM_Paint_Grey' if room == 'VOID' else 'GHM_Paint_Ceiling'
                else:
                    zz = (c.z - z0)
                    mname = room_wall(room, zz) if abs(n.z) < 0.5 else ('GHM_Paint_Ceiling' if n.z < 0 else room_wall(room, zz))
                m = M(mname)
                if m not in wmats:
                    wmats.append(m)
                f.material_index = wmats.index(m)
            vmap = {v: bm.verts.new(v.co) for v in part.verts}
            for f in part.faces:
                nf = bm.faces.new([vmap[v] for v in f.verts])
                nf.material_index = f.material_index
            part.free()
        # skirting (0.20), picture rail (2.15 / 2.0) and cornice on the room-facing long sides of full-height runs
        if h0 > 0.0:
            continue
        horiz = (x1 - x0) > (y1 - y0)
        for side in (-1, 1):
            if horiz:
                yy = (y0 if side < 0 else y1)
                probe_y = yy + side * 0.2
                room = plan_room(storey, (x0 + x1) / 2, probe_y)
                if room in (None, 'VOID'):
                    continue
                ya, yb = sorted((yy, yy + side * .018))
                boxes = [(x0, x1, ya, yb, 0.0, .20)]
                if h1 >= ch - 1e-6:
                    yc, yd = sorted((yy, yy + side * .014))
                    boxes.append((x0, x1, yc, yd, ch - .82 if storey == 0 else ch - .78, ch - .79 if storey == 0 else ch - .75))
                    ye, yf = sorted((yy, yy + side * .06))
                    boxes.append((x0, x1, ye, yf, ch - .07, ch))
                for bx0, bx1, by0, by1, bz0, bz1 in boxes:
                    fb.merge(trims, fb.zbox(bx0, bx1, -by1, -by0, z0 + bz0, z0 + bz1))
            else:
                xx = (x0 if side < 0 else x1)
                room = plan_room(storey, xx + side * 0.2, (y0 + y1) / 2)
                if room in (None, 'VOID'):
                    continue
                xa, xb = sorted((xx, xx + side * .018))
                boxes = [(xa, xb, y0, y1, 0.0, .20)]
                if h1 >= ch - 1e-6:
                    xc, xd = sorted((xx, xx + side * .014))
                    boxes.append((xc, xd, y0, y1, ch - .82 if storey == 0 else ch - .78, ch - .79 if storey == 0 else ch - .75))
                    xe, xf = sorted((xx, xx + side * .06))
                    boxes.append((xe, xf, y0, y1, ch - .07, ch))
                for bx0, bx1, by0, by1, bz0, bz1 in boxes:
                    fb.merge(trims, fb.zbox(bx0, bx1, -by1, -by0, z0 + bz0, z0 + bz1))
    wo = mesh_object('walls %d' % storey, bm, wmats, coll)
    plan_uvs(wo, storey)
    mesh_object('trims %d' % storey, trims, [gf.M(TRIM)], coll)
    # ---- ceiling
    if ceiling:
        bm = fb.bmesh.new()
        vs = [bm.verts.new((0, 0, z0 + ch)), bm.verts.new((0, -H.D, z0 + ch)), bm.verts.new((H.W, -H.D, z0 + ch)), bm.verts.new((H.W, 0, z0 + ch))]
        bm.faces.new(vs)
        co = mesh_object('ceiling %d' % storey, bm, [M('GHM_Paint_Ceiling')], coll)
        plan_uvs(co, storey)
    return wall_pieces


# ------------------------------------------------------------------------------------------------------------- the pieces


def place(ob, x, y, facing, storey=0, z=0.0):
    """Put a free-standing piece at plan (x, y) on a storey, its front (-Y) facing plan direction `facing` degrees
    (0 east, 90 toward the street)."""
    ob.location = (x, -y, FLOOR_Z[storey] + z)
    ob.rotation_euler = (0, 0, math.radians(90 - facing))
    return ob


def centre(entry):
    return (entry[2] + entry[4]) / 2, (entry[3] + entry[5]) / 2


def gh_piece(builder, coll):
    ob = builder().finish(coll)
    return ob


def standin(name, x0, y0, x1, y1, z0, z1, coll, hexstr='#9AA0A6'):
    """A labelled grey box where Art A's piece hasn't landed."""
    bm = fb.zbox(x0, x1, -y1, -y0, z0, z1)
    return mesh_object('STANDIN ' + name, bm, [fb.material('REVIEW_Standin', hexstr, 0.8)], coll)


def art_a(name, coll):
    """Art A's piece from its FBX, if it exists (plan-frame pieces go in at the house's origin unmoved)."""
    path = os.path.join(MODELS, name + '.fbx')
    if not os.path.exists(path):
        return None
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path, axis_forward='-Z', axis_up='Y')
    new = [o for o in bpy.data.objects if o not in before]
    for o in new:
        for c in o.users_collection:
            c.objects.unlink(o)
        coll.objects.link(o)
    roots = [o for o in new if o.parent is None]
    return roots[0] if roots else None


def stairs_standin(coll):
    """The stairs as plain grey steps from the plan (H.stairs_first, half_landing, stairs_second), if Art A's aren't here."""
    root = art_a('GHM_Stairs', coll)
    if root is not None:
        art_a('GHM_StairRail', coll)
        return root
    bm = fb.bmesh.new()
    for y0, y1, top in H.stairs_first + H.stairs_second:
        fb.merge(bm, fb.zbox(0.0, H.STAIR, -y1, -y0, 0.0, top))
    hy0, hy1, hz = H.half_landing
    fb.merge(bm, fb.zbox(0.0, H.STAIR, -hy1, -hy0, 0.0, hz))
    return mesh_object('STANDIN stairs', bm, [fb.material('REVIEW_Standin', '#9AA0A6', 0.8)], coll)


def furnish(storey, coll, built):
    """Every piece of the storey at its plan place."""
    obs = {}
    F = gf.F
    if storey == 0:
        f = F('TV cabinet'); x, y = centre(f)
        obs['tvcab'] = place(gh_piece(gh.tv_cabinet, coll), x, y, 180)
        f = F('TV'); x, y = centre(f)
        obs['tv'] = place(gh_piece(gh.tv, coll), x, y, 180, z=.50)
        f = F('her armchair'); x, y = centre(f)
        obs['armchair'] = place(gh_piece(gh.armchair, coll), x, y, -47)
        lamp = [l for l in H.lamps if l[1] == 'her standard lamp'][0]
        obs['standard'] = place(gh_piece(gh.standard_lamp, coll), lamp[2], lamp[3], 180)
        f = F('the sofa'); x, y = centre(f)
        obs['sofa'] = place(built['GHM_Sofa'], x, y, 0)
        f = F('coffee table'); x, y = centre(f)
        obs['coffee'] = place(gh_piece(gh.coffee_table, coll), x, y, 0)
        obs['rug_front'] = place(built['GHM_Rug_FrontRoom'], x, y, 0)
        f = F('bookcase'); x, y = centre(f)
        obs['bookcase'] = place(built['GHM_Bookcase'], x, y, 90)
        f = F('dining table'); x, y = centre(f)
        obs['table'] = place(built['GHM_DiningTable'], x, y, 90)
        obs['rug_dining'] = place(built['GHM_Rug_Dining'], x, y, 90)
        chairs = [e for e in H.furniture if e[1] == 'chair']
        first = True
        for e in chairs:
            cx, cy = centre(e)
            facing = 90 if cy < 6.4 else -90
            if first:
                ob = built['GHM_DiningChair']
                first = False
            else:
                ob = built['GHM_DiningChair'].copy()
                coll.objects.link(ob)
            place(ob, cx, cy, facing)
        f = F('sideboard'); x, y = centre(f)
        for dy in (-.695, .695):
            place(gh_piece(gh.sideboard, coll), x, y + dy, 180)
        f = F('coat stand'); x, y = centre(f)
        place(gh_piece(gh.coat_stand, coll), x, y, 0)
        place(built['GHM_Runner_Hall'], 1.2, 12.25, 90)
        f = F('fridge'); x, y = centre(f)
        place(gh_piece(gh.fridge, coll), x, y, 90)
        stairs_standin(coll)
        if art_a('GHM_KitchenRun', coll) is None:
            standin('kitchen run', 2.55, 0.1, 7.3, 0.7, 0, .92, coll)
        for nm in ('the island',):
            f = F(nm)
            standin(nm, f[2], f[3], f[4], f[5], 0, f[6], coll)
        for e in [e for e in H.furniture if e[1] == 'stool']:
            standin('stool', e[2], e[3], e[4], e[5], 0, e[6], coll)
    else:
        f = F('bed'); x, y = centre(f)
        hb = F('headboard')
        cy = (hb[3] + f[5]) / 2                                  # the bed and its head's strip: the piece's footprint
        bed = place(built['GHM_Bed'], x, cy, 90, storey=1)
        obs['bed'] = bed
        qa = built['GHM_Quilt_Asleep']
        place(qa, x, cy, 90, storey=1)
        qa.hide_render = True
        obs['quilt_asleep'] = qa
        for nm in ('bedside table', 'her bedside table'):
            f = F(nm); x, y = centre(f)
            place(gh_piece(gh2.bedside_table, coll), x, y, 90, storey=1)
        lamp = [l for l in H.lamps if l[1] == 'her bedside lamp'][0]
        place(gh_piece(gh2.bedside_lamp, coll), lamp[2], lamp[3], 90, storey=1, z=.55)
        f = F('blanket chest'); x, y = centre(f)
        place(built['GHM_BlanketChest'], x, y, 90, storey=1)
        f = F('wardrobe'); x, y = centre(f)
        for dy in (-.495, .495):
            place(gh_piece(gh2.wardrobe, coll), x, y + dy, 0, storey=1)
        f = F('dressing table'); x, y = centre(f)
        place(gh_piece(gh2.dressing_table, coll), x, y, 180, storey=1)
        f = F('bedroom armchair'); x, y = centre(f)
        place(gh_piece(gh.armchair, coll), x, y, -142, storey=1)
        f = F('bureau'); x, y = centre(f)
        obs['bureau'] = place(built['GHM_Bureau'], x, y, 180, storey=1)
        lx, ly = gf.desk_lamp_local()
        lamp = [l for l in H.lamps if l[1] == 'her desk lamp'][0]
        if art_a('GHM_Lamp_DeskLamp', coll) is None:
            standin('desk lamp', lamp[2] - .07, lamp[3] - .07, lamp[2] + .07, lamp[3] + .07, H.UP + 1.0, H.UP + 1.35, coll, '#3E6B4A')
        f = F('reading chair'); x, y = centre(f)
        place(gh_piece(gh.armchair, coll), x, y, -27, storey=1)
        for i, (x0, y0, x1, y1) in enumerate(H.photos):
            fr = gh.frame_wall('GH_Frame_L', .28, .36, .04, 'CC_Wood_Counter' if i % 2 else 'CC_Wood_Espresso').finish(coll)
            place(fr, H.W - .003, (y0 + y1) / 2, 180, storey=1, z=1.36 + (.06 if i % 2 else 0))
        for nm, k in (('boxes', 0), ('boxes', 1), ('boxes', 2)):
            f = F(nm, k); x, y = centre(f)
            name = 'GHM_Boxes_' + 'ABC'[k]
            place(built[name], x, y, 180 if k == 2 else 90, storey=1)
        for nm in ('bath', 'basin', 'WC'):
            f = F(nm)
            standin(nm, f[2], f[3], f[4], f[5], H.UP, H.UP + f[6], coll)
        rail = art_a('GHM_StairRail', coll)
        # down the stairwell: the stairs and the hall's floor under the void
        stairs_standin(coll)
        vx0, vy0, vx1, vy1 = H.void
        bm = fb.zbox(0.0, H.HALL, -(vy1 + .5), -(vy0 - .5), -.02, 0.0)
        hall = mesh_object('hall floor (below)', bm, [gf.M('GHM_Boards_Hall') if 'GHM_Boards_Hall' in gf.GHM_MATERIALS else fb.material('GHM_Boards_Hall', '#B78A5A', .6)], coll)
        plan_uvs(hall, 0)
    return obs


# ------------------------------------------------------------------------------------------------------------- light, cameras


def world(hexstr, strength):
    w = bpy.data.worlds.get('review') or bpy.data.worlds.new('review')
    bpy.context.scene.world = w
    try:
        w.use_nodes = True
    except Exception:
        pass
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    bg.inputs[0].default_value = (*fb.rgb(hexstr), 1)
    bg.inputs[1].default_value = strength


def clear_lights():
    for o in list(bpy.data.objects):
        if o.type == 'LIGHT':
            bpy.data.objects.remove(o, do_unlink=True)


def point(name, loc, energy, colour=WARM, radius=.05):
    ld = bpy.data.lights.new(name, 'POINT')
    ld.energy = energy
    ld.color = colour
    ld.shadow_soft_size = radius
    o = bpy.data.objects.new(name, ld)
    o.location = loc
    bpy.context.scene.collection.objects.link(o)
    return o


def area(name, loc, size, energy, colour=(1.0, 0.97, 0.92), rot=(0, 0, 0)):
    ld = bpy.data.lights.new(name, 'AREA')
    ld.energy = energy
    ld.color = colour
    ld.shape = 'RECTANGLE'
    ld.size, ld.size_y = size
    o = bpy.data.objects.new(name, ld)
    o.location = loc
    o.rotation_euler = rot
    bpy.context.scene.collection.objects.link(o)
    return o


def sun(name, direction, energy, colour):
    ld = bpy.data.lights.new(name, 'SUN')
    ld.energy = energy
    ld.color = colour
    ld.angle = math.radians(4)
    o = bpy.data.objects.new(name, ld)
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = (-Vector(direction)).to_track_quat('-Z', 'Y')
    bpy.context.scene.collection.objects.link(o)
    return o


def day_light(storey, room):
    """A soft daylight for the first two views: the room's ceiling as a broad soft source and a cool sky."""
    clear_lights()
    world('#C9D3DC', 0.55)
    x0, y0, x1, y1 = room
    z = FLOOR_Z[storey] + CEIL[storey] - .05
    area('ceiling glow', ((x0 + x1) / 2, -(y0 + y1) / 2, z), (x1 - x0 - .2, y1 - y0 - .2), 9.5 * (x1 - x0) * (y1 - y0))
    sun('day sun', (-.3, .8, .55), 1.4, (1.0, .95, .88))


LAMP_W = {'standard': 55, 'tv': 6, 'pendant': 75, 'ceiling': 70, 'strip': 12, 'landing': 45, 'bedside': 14, 'desk': 32}


def night_light(storey, lamps_on):
    """Her lamps on (names from H.lamps), 2700 K, and a dim blue fill."""
    clear_lights()
    world('#1B2433', 0.20)
    for st, name, x, y, h, kind, room in H.lamps:
        if st != storey or name not in lamps_on:
            continue
        col = (.55, .65, 1.0) if kind == 'tv' else WARM
        point('lamp ' + name, (x, -y, FLOOR_Z[storey] + h), LAMP_W.get(kind, 50), col, radius=.06)
    sun('moon', (.2, -1.0, .6), .05, (.55, .65, 1.0))


def camera(pos, target, fov_v, w, h):
    cd = bpy.data.cameras.get('review') or bpy.data.cameras.new('review')
    cd.sensor_fit = 'VERTICAL'
    cd.sensor_height = 24.0
    cd.lens = 12.0 / math.tan(math.radians(fov_v) / 2)
    cd.clip_start = .05
    cd.clip_end = 200
    o = bpy.data.objects.get('review cam') or bpy.data.objects.new('review cam', cd)
    if o.name not in bpy.context.scene.collection.objects:
        bpy.context.scene.collection.objects.link(o)
    o.location = pos
    o.rotation_mode = 'QUATERNION'
    o.rotation_quaternion = (Vector(target) - Vector(pos)).to_track_quat('-Z', 'Y')
    bpy.context.scene.camera = o
    return o


def plan_cam(storey, eye_xy, look_xy, eye_h=1.65, look_h=1.0):
    """A first-person camera from plan points (heights above the storey's floor)."""
    z0 = FLOOR_Z[storey]
    return (eye_xy[0], -eye_xy[1], z0 + eye_h), (look_xy[0], -look_xy[1], z0 + look_h)


def house_cam(storey, room, yaw=15.0, pitch=52.0, dist=13.0):
    """The house view: from the street side (+plan y) and a little from the east, 52 degrees down, 13 m from the room's
    middle (at its floor plus a metre)."""
    x0, y0, x1, y1 = room
    cx, cy, cz = (x0 + x1) / 2, (y0 + y1) / 2, FLOOR_Z[storey] + 1.0
    a, e = math.radians(yaw), math.radians(pitch)
    px, py = cx + dist * math.cos(e) * math.sin(a), cy + dist * math.cos(e) * math.cos(a)
    return (px, -py, cz + dist * math.sin(e)), (cx, -cy, cz)


def render(path, w, h, samples=40, exposure=0.0):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 6
    sc.cycles.diffuse_bounces = 3
    sc.cycles.glossy_bounces = 2
    sc.cycles.transparent_max_bounces = 8
    sc.render.threads_mode = 'FIXED'
    sc.render.threads = 2
    sc.render.resolution_x, sc.render.resolution_y = w, h
    sc.render.resolution_percentage = 100
    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.look = 'None'
    sc.view_settings.exposure = exposure
    sc.render.image_settings.file_format = 'PNG'
    sc.render.filepath = path
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.render.render(write_still=True)
    print('wrote', os.path.relpath(path, REPO))


# ------------------------------------------------------------------------------------------------------------- the shots

ROOMS = {  # key: (storey, plan room rectangle, plan room name, lamps on at night)
    'front': (0, (H.HALL, 9.0, H.W, H.D), 'FRONT ROOM', ['her standard lamp', 'the TV']),
    'dining': (0, (H.HALL, 4.5, H.W, 9.0), 'DINING ROOM', ['the dining room light']),
    'hall': (0, (0.0, 0.0, H.HALL, H.D), 'HALL', ['the hall light', 'the back hall light']),
    'bedroom': (1, (H.HALL, 9.0, H.W, H.D), 'HER BEDROOM', ['her bedside lamp']),
    'photo': (1, (H.HALL, 4.5, H.W, 9.0), 'PHOTO ROOM', ['her desk lamp']),
    'box': (1, (5.0, 0.0, H.W, 4.5), 'BOX ROOM', ['the box room bulb']),
}

# first person shots: (eye plan xy, look plan xy, look height); the room's own and its pieces'
SHOTS = {
    'front': {'fp': ((3.1, 13.4), (6.6, 10.0), 0.9), 'sofa': ((6.2, 12.0), (4.2, 11.4), 0.55),
              'bookcase': ((6.9, 11.9), (7.05, 9.3), 1.15), 'behind-sofa': ((3.12, 11.1), (6.5, 12.6), 0.95)},
    'dining': {'fp': ((3.15, 8.3), (6.2, 5.6), 0.7), 'chairs': ((6.9, 7.9), (5.0, 6.2), 0.6)},
    'hall': {'fp': ((1.1, 13.55), (1.6, 6.0), 1.2)},
    'bedroom': {'fp': ((3.0, 12.9), (5.0, 9.6), 0.75), 'chest': ((4.8, 13.3), (4.8, 11.3), 0.45),
                'asleep': ((6.9, 10.3), (4.6, 9.8), 0.7)},
    'photo': {'fp': ((3.4, 7.6), (7.7, 6.0), 1.0), 'bureau': ((6.0, 6.3), (7.7, 6.1), 0.95)},
    'box': {'fp': ((5.6, 4.1), (6.6, 0.8), 0.7)},
}


def stage(room_key):
    """Build the room's storey, finished and furnished; returns (storey, rect, name, objects)."""
    fb.clear_scene()
    for c in list(bpy.data.collections):
        bpy.data.collections.remove(c)
    storey, rect, name, lamps = ROOMS[room_key]
    coll = fb.collection('house')
    built = gf.build(coll)
    for nm, ob in built.items():
        if ob.name not in coll.objects:
            for c in ob.users_collection:
                c.objects.unlink(ob)
            coll.objects.link(ob)
        for ch in ob.children_recursive:
            if ch.name not in coll.objects:
                for c in ch.users_collection:
                    c.objects.unlink(ch)
                coll.objects.link(ch)
    walls = build_storey(storey, coll)
    # the pieces not on this storey off
    obs = furnish(storey, coll, built)
    for nm, ob in built.items():
        if ob.location.length < 1e-6 and ob.parent is None:
            ob.hide_render = True
            for ch in ob.children_recursive:
                ch.hide_render = True
    dress_materials()
    return storey, rect, name, obs, coll


def shoot(room_key, views, width):
    storey, rect, name, obs, coll = stage(room_key)
    h = int(width * 9 / 16)
    shots = SHOTS[room_key]
    for v in views:
        if v == 'house':
            for o in coll.objects:
                if o.name.startswith('ceiling'):
                    o.hide_render = True
            # the street wall off: rebuild the storey's walls without it
            for o in list(coll.objects):
                if o.name.split(' ')[0] in ('walls', 'trims', 'floor', 'ceiling'):
                    bpy.data.objects.remove(o, do_unlink=True)
            build_storey(storey, coll, cut_street=True, ceiling=False)
            dress_materials()
            if room_key == 'bedroom':
                obs['bed'].children[0].hide_render = False
                obs['quilt_asleep'].hide_render = True
            day_light(storey, rect)
            pos, tgt = house_cam(storey, rect)
            camera(pos, tgt, 44.0, width, h)
            render(os.path.join(OUT, '%s-2-house.png' % room_key), width, h, samples=28)
            continue
        if v == 'night':
            for o in coll.objects:
                if o.name.startswith('ceiling'):
                    o.hide_render = False
            night_light(storey, ROOMS[room_key][3])
            if room_key == 'bedroom':
                obs['bed'].children[0].hide_render = True
                obs['quilt_asleep'].hide_render = False
            eye, look, lh = shots['fp']
            pos, tgt = plan_cam(storey, eye, look, look_h=lh)
            camera(pos, tgt, 65.0, width, h)
            render(os.path.join(OUT, '%s-3-night.png' % room_key), width, h, samples=40, exposure=0.6)
            continue
        if v not in shots:
            continue
        day_light(storey, rect)
        if v == 'asleep':
            night_light(storey, ROOMS[room_key][3])
            obs['bed'].children[0].hide_render = True
            obs['quilt_asleep'].hide_render = False
        eye, look, lh = shots[v]
        eh = 0.8 if v == 'behind-sofa' else 1.65
        pos, tgt = plan_cam(storey, eye, look, eye_h=eh, look_h=lh)
        camera(pos, tgt, 65.0, width, h)
        tag = '1-fp' if v == 'fp' else 'fp-' + v
        render(os.path.join(OUT, '%s-%s.png' % (room_key, tag)), width, h, samples=28 if v != 'asleep' else 40,
               exposure=0.6 if v == 'asleep' else 0.0)


def contact_sheet(path=None, width=760):
    """All the room renders on one labelled sheet, room by room (out/grace-home-furniture/contact-sheet.png)."""
    from PIL import Image, ImageDraw
    path = path or os.path.join(OUT, 'contact-sheet.png')
    order = ['front', 'dining', 'hall', 'bedroom', 'photo', 'box']
    files = []
    for k in order:
        files += sorted(f for f in os.listdir(OUT) if f.startswith(k + '-') and f.endswith('.png'))
    ims = [Image.open(os.path.join(OUT, f)).convert('RGB') for f in files]
    cols = 4
    h = int(width * 9 / 16)
    sheet = Image.new('RGB', (cols * width, ((len(ims) + cols - 1) // cols) * (h + 20)), (24, 24, 24))
    d = ImageDraw.Draw(sheet)
    for i, (f, im) in enumerate(zip(files, ims)):
        x, y = (i % cols) * width, (i // cols) * (h + 20)
        sheet.paste(im.resize((width, h), Image.LANCZOS), (x, y + 20))
        d.text((x + 6, y + 4), f, fill=(255, 255, 255))
    sheet.save(path)
    print('wrote', os.path.relpath(path, REPO), sheet.size)


if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
    if argv and argv[0] == 'sheet':
        contact_sheet()
        sys.exit(0)
    room = argv[0] if argv else 'front'
    views = argv[1].split(',') if len(argv) > 1 else None
    width = int(argv[2]) if len(argv) > 2 else 1100
    keys = list(ROOMS) if room == 'all' else [room]
    for k in keys:
        vs = views or (['fp', 'house', 'night'] + [s for s in SHOTS[k] if s != 'fp'])
        order = [v for v in vs if v not in ('house', 'night')] + [v for v in ('night', 'house') if v in vs]
        shoot(k, order, width)
