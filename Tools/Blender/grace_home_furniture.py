"""
Grace's new house: the new furniture (16 Nov 2026; the kit pass, art brief B), built with Python in Blender 5.2 beside
fixit_blender.py, grace_house.py and grace_house_v2.py, in their style: real sizes in metres, chunky, flat-shaded,
one-segment bevels, junctions from boundaries, parts overlapping 2-4 mm, nothing floating (the audit), metallic 0, detail
in the texture. Every size comes from the plan (Tools/claude/grace_house/house.py, H.furniture); where the plan gives only a
footprint and a height, the piece is designed from how the real thing is made.

Free-standing pieces: the origin at the bottom centre of the plan's footprint, the front (the side a person uses) toward
-Y, nothing below z = 0. The Unity step places each by its footprint and turns it to face into the room.

  GHM_Bed            her black iron bedstead with brass knobs, the mattress, two pillows; the made quilt is its child Quilt
  GHM_Quilt_Asleep   the quilt over her sleeping shape and her head on her pillow, for the same bed (origin = the bed's)
  GHM_Sofa           a camelback three-seater in her dusty rose (cover: its back's top at 0.95)
  GHM_DiningTable    a six-seat mahogany table on four turned legs (six-sided turnings)
  GHM_DiningChair    a balloon-back dining chair with a mustard drop-in seat (used six times)
  GHM_Bookcase       an open bookcase on a two-door cupboard, filled: her books, a carriage clock, a Delft vase, a photo
  GHM_Bureau         a slope-front writing bureau standing open (cover): her letters in the pigeonholes; the fall is Flap
  GHM_BlanketChest   a panelled blanket chest with a folded throw, at the foot of her bed
  GHM_Boxes_A/_B/_C  her late husband's things, kept: taped cartons, a suitcase, a hatbox, a rolled rug (cover)
  GHM_Rug_FrontRoom, GHM_Rug_Dining, GHM_Runner_Hall   flat rugs, 1 cm, their tops mapped to their pictures

The coffee table is GH_CoffeeTable as built (grace_house.coffee_table): 0.95 x 0.55 x 0.42, the plan's 0.55 x 0.95 x 0.42
turned a quarter.

Nothing here is canon: Grace's taste is a placeholder for Mansoor to change.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(REPO, 'Tools', 'claude', 'grace_house'))
import fixit_blender as fb  # noqa: E402
import grace_house as gh  # noqa: E402
import grace_house_v2 as gh2  # noqa: E402  (adds GH_Quilt, GH_Mirror, GH_Hair to gh.GH_MATERIALS)
import house_kit as hk  # noqa: E402
import house as H  # noqa: E402
from mathutils import Vector  # noqa: E402

# ------------------------------------------------------------------------------------------------------------- materials

# The new ones (sRGB hex, Unity smoothness). A textured one's hex is its picture's average, for anything that draws it flat.
GHM_MATERIALS = {
    'GHM_Quilt': ('#B4B6BE', 0.06),             # GHM_Quilt_color.png, the faded patchwork (0.6 m a tile)
    'GHM_Rug_FrontRoom': ('#CDBFA2', 0.04),     # GHM_Rug_FrontRoom.png: the Aubusson, its top face 0..1
    'GHM_Rug_Dining': ('#55465A', 0.04),        # GHM_Rug_Dining.png: the Persian
    'GHM_Runner_Hall': ('#6F302D', 0.04),       # GHM_Runner_Hall.png: the hall's runner
    'GHM_Books': ('#5E4A3E', 0.30),             # GHM_Books.png: the spines' atlas (16 x 2)
    'GHM_BoxLabels': ('#B78C5A', 0.05),         # GHM_BoxLabels.png: six words in marker, 6 cells across
}


def M(name):
    """The Blender material for a name in any of the house's tables (metallic 0, the house's rule)."""
    for table in (GHM_MATERIALS, gh.GH_MATERIALS, gh.CAFE_MATERIALS, hk.HK_MATERIALS):
        if name in table:
            hexstr, smooth = table[name][:2]
            return fb.material(name, hexstr, rough=max(0.05, 1.0 - smooth), metal=0.0)
    raise KeyError(name)


def material_info(name):
    """(hex, smoothness, family) of a material by name: 'GHM' new, else the table it comes from."""
    for fam, table in (('GHM', GHM_MATERIALS), ('GH', gh.GH_MATERIALS), ('CAFE', gh.CAFE_MATERIALS), ('HK', hk.HK_MATERIALS)):
        if name in table:
            return table[name][0], table[name][1], fam
    raise KeyError(name)


# ------------------------------------------------------------------------------------------------------------- the plan


def F(name, k=0):
    """The plan's k-th furniture entry of that name: (storey, name, x0, y0, x1, y1, height, kind)."""
    return [f for f in H.furniture if f[1] == name][k]


def dims(name, k=0):
    """(long side, short side, height) of a plan entry."""
    f = F(name, k)
    a, b = f[4] - f[2], f[5] - f[3]
    return max(a, b), min(a, b), f[6]


# ------------------------------------------------------------------------------------------------------------- helpers


def slab_y(y0, y1, poly_xz, tri=True):
    """A slab across Y (y0 to y1) whose face is the polygon [(x, z)] (a sofa's back, a bureau's side); its two faces
    triangulated when tri (a concave outline then imports the same everywhere)."""
    bm = fb.bmesh.new()
    a = [bm.verts.new((x, y0, z)) for x, z in poly_xz]
    b = [bm.verts.new((x, y1, z)) for x, z in poly_xz]
    caps = [bm.faces.new(a), bm.faces.new(list(reversed(b)))]
    n = len(poly_xz)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([a[i], a[j], b[j], b[i]])
    fb.bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if tri and n > 4:
        fb.bmesh.ops.triangulate(bm, faces=caps)
    return bm


def slab_z(z0, z1, poly_xy):
    """A slab from z0 to z1 whose plan is the polygon [(x, y)] (a table top with rounded corners)."""
    bm = fb.bmesh.new()
    a = [bm.verts.new((x, y, z0)) for x, y in poly_xy]
    b = [bm.verts.new((x, y, z1)) for x, y in poly_xy]
    caps = [bm.faces.new(list(reversed(a))), bm.faces.new(b)]
    n = len(poly_xy)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([a[i], a[j], b[j], b[i]])
    fb.bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if n > 4:
        fb.bmesh.ops.triangulate(bm, faces=caps)
    return bm


def rounded_rect(x0, x1, y0, y1, r, n=4):
    """A rectangle's outline with its corners rounded (n segments a corner), anticlockwise."""
    pts = []
    for cx, cy, a0 in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
        for k in range(n + 1):
            a = math.radians(a0 + 90 * k / n)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def ribbon(pts, y0, y1, w0, w1=None):
    """A bar of rectangular section along a polyline in the XZ plane, w wide in the plane, from y0 to y1 deep (a chair's
    hoop, a carved rail): four faces a segment and the two ends."""
    w1 = w0 if w1 is None else w1
    n = len(pts)
    L, R = [], []
    for i, (x, z) in enumerate(pts):
        a, b = pts[max(0, i - 1)], pts[min(n - 1, i + 1)]
        dx, dz = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(dx, dz) or 1e-9
        nx, nz = -dz / ln, dx / ln
        w = (w0 + (w1 - w0) * i / max(1, n - 1)) / 2
        L.append((x + nx * w, z + nz * w))
        R.append((x - nx * w, z - nz * w))
    bm = fb.bmesh.new()
    lf = [bm.verts.new((x, y0, z)) for x, z in L]
    lb = [bm.verts.new((x, y1, z)) for x, z in L]
    rf = [bm.verts.new((x, y0, z)) for x, z in R]
    rb = [bm.verts.new((x, y1, z)) for x, z in R]
    for i in range(n - 1):
        j = i + 1
        bm.faces.new([lf[i], lf[j], rf[j], rf[i]])
        bm.faces.new([lb[i], rb[i], rb[j], lb[j]])
        bm.faces.new([lf[i], lb[i], lb[j], lf[j]])
        bm.faces.new([rf[i], rf[j], rb[j], rb[i]])
    bm.faces.new([lf[0], rf[0], rb[0], lb[0]])
    bm.faces.new([lf[-1], lb[-1], rb[-1], rf[-1]])
    fb.bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def turned(x, y, profile, sides=6):
    """A turned part (a leg, a knob) standing at (x, y): profile [(radius, z)] bottom to top (a radius of 0 ends in a
    point). Six sides: the house's turnings."""
    return fb.move(hk.spin(profile, sides=sides), (x, y, 0.0))


def mirror_x(pts):
    return [(-x, z) for x, z in reversed(pts)]


class UVProp(fb.Prop):
    """A Prop whose finished mesh gets some faces re-mapped onto a picture after the house's box UVs (a rug's top, a
    book's spine, a box's label): uv_jobs are (faces, function(co, normal) -> (u, v) or None)."""

    def __init__(self, name, floor=True):
        super().__init__(name, floor)
        self.uv_jobs = []

    def map_faces(self, faces, fn):
        self.uv_jobs.append((faces, fn))

    def finish(self, collection=None):
        ob = super().finish(collection)
        self.bm.faces.index_update()
        uv = ob.data.uv_layers.active.data
        me = ob.data
        for faces, fn in self.uv_jobs:
            for f in faces:
                if not f.is_valid:
                    continue
                poly = me.polygons[f.index]
                for li in poly.loop_indices:
                    co = me.vertices[me.loops[li].vertex_index].co
                    r = fn(co, poly.normal)
                    if r is not None:
                        uv[li].uv = r
        return ob


def top_map(x0, x1, y0, y1, edge_uv=(0.004, 0.5)):
    """A face set mapped 0..1 across (x0..x1, y0..y1) on its upward faces (u along x, v along y), its other faces onto
    one texel near the picture's edge (the border's colour)."""
    def fn(co, n):
        if n.z > 0.9:
            return ((co.x - x0) / (x1 - x0), (co.y - y0) / (y1 - y0))
        return edge_uv
    return fn


# ============================================================================================================ her bed

BED = F('bed')
HEAD = F('headboard')
BED_W = BED[4] - BED[2]                     # 1.6
BED_L = BED[5] - BED[3]                     # 2.0
HEAD_D = HEAD[5] - HEAD[3]                  # 0.12 (the head's strip against the wall)
MATTRESS_TOP = BED[6]                       # 0.55
HEAD_H = HEAD[6]                            # 1.1
BED_TOTAL = BED_L + HEAD_D                  # the piece's length, 2.12: the origin is its middle
Y_FOOT, Y_HEAD = -BED_TOTAL / 2, BED_TOTAL / 2
POST_R = .019                               # 1.5 in tube
POST_X = BED_W / 2 - .04                    # 0.76: the frame inside the quilt's drape (the drape keeps to the plan's 1.6)
Y_HEAD_POST = Y_HEAD - .035                 # the head posts 1.6 cm off the wall
Y_FOOT_POST = Y_FOOT + POST_R + .002
FOOT_H = .80                                # the footboard's knobs
MAT_X = POST_X - .02                        # the mattress: 1.48 x 1.98
MAT_Y0, MAT_Y1 = Y_FOOT_POST + .04, Y_HEAD_POST - .05
PILLOW_Y = MAT_Y1 - .23
SLEEPER_X = -.37                            # her half: the bed's left seen from its foot (plan east: her lamp's side)


def brass_knob(x, y, z0, top):
    """A post's brass knob: a collar, a neck, a ball and a little point, z0 to top."""
    h = top - z0
    prof = [(.024, z0), (.024, z0 + .19 * h), (.013, z0 + .30 * h), (.031, z0 + .53 * h), (.030, z0 + .76 * h),
            (.012, z0 + .96 * h), (0.0, top)]
    return turned(x, y, prof, sides=8)


def bed():
    """
    Her bed (H 'bed' 1.6 x 2.0, the mattress top at 0.55, and 'headboard' to 1.1 in its 0.12 m strip against the wall): a
    Victorian black iron bedstead, the head and foot ends tube posts with brass knobs, rails top and bottom and plain
    spindles between, the footboard to 0.8; angle-iron side rails carrying a link spring; the mattress made up in its
    sheet; two pillows. The made quilt is the child Quilt (GraceAtHome hides it while GHM_Quilt_Asleep shows).
    """
    p = fb.Prop('GHM_Bed')
    iron, brass, sheet = M('HK_Iron_Black'), M('T2_Brass'), M('GH_Lace')
    knob_h = .095
    for y, top in ((Y_HEAD_POST, HEAD_H), (Y_FOOT_POST, FOOT_H)):
        for sx in (-1, 1):
            z1 = top - knob_h
            p.add('post', fb.cylinder((sx * POST_X, y, z1 / 2), POST_R, z1 + .004, sides=8), iron)
            p.add('knob', brass_knob(sx * POST_X, y, z1, top), brass)
    # the ends: a top rail and a bottom rail between the posts, spindles between them
    for y, z_lo, z_hi in ((Y_HEAD_POST, .40, HEAD_H - knob_h - .06), (Y_FOOT_POST, .31, FOOT_H - knob_h - .045)):
        for z, r in ((z_lo, .012), (z_hi, .014)):
            p.add('rail', fb.cylinder((0, y, z), r, 2 * POST_X, sides=6, rot=(0, 90, 0)), iron)
        n = 13
        for i in range(n):
            x = -POST_X + 2 * POST_X * (i + 1) / (n + 1)
            p.add('spindle', fb.cylinder((x, y, (z_lo + z_hi) / 2), .0065, z_hi - z_lo, sides=5), iron)
    # angle-iron side rails and the link spring on them
    y0, y1 = Y_FOOT_POST, Y_HEAD_POST
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (POST_X - .004), sx * (POST_X - .036)))
        p.add('side rail', fb.zbox(*sorted((sx * (POST_X + .004), sx * (POST_X - .004))), y0, y1, .265, .315), iron)
        p.add('side rail (flange)', fb.zbox(x0, x1, y0, y1, .265, .272), iron)
    p.add('spring', fb.zbox(-POST_X + .03, POST_X - .03, y0 + .03, y1 - .03, .268, .33), iron)
    p.add('mattress', fb.rbox(-MAT_X, MAT_X, MAT_Y0, MAT_Y1, .328, MATTRESS_TOP, bevel=.03), sheet)
    for sx in (-1, 1):
        p.add('pillow', fb.ellipsoid((sx * .37, PILLOW_Y, MATTRESS_TOP + .055), (.33, .19, .075), u=10, v=5), sheet)
    return p


# the quilt's side: from inside its top over the mattress's edge to the hem and back up the inside (out: from the
# mattress's side; z: a height; w: how much it swings along the bed), as grace_house_v2.quilt_asleep's
QTOP = MATTRESS_TOP + .03
QSIDE = [(-.040, QTOP - .004, 0), (-.015, QTOP + .003, 0), (.012, QTOP - .006, 0), (.032, QTOP - .035, .15),
         (.042, QTOP - .090, .5), (.050, .30, 1), (.026, .30, 1), (.016, QTOP - .090, .5), (.004, QTOP - .040, .15),
         (-.012, QTOP - .022, 0), (-.040, QTOP - .022, 0)]
QFOOT = [(-.065, QTOP - .004), (-.040, QTOP + .003), (-.024, QTOP - .008), (-.017, QTOP - .040), (-.017, .38),
         (-.029, .38), (-.029, QTOP - .040), (-.040, QTOP - .020), (-.065, QTOP - .020)]


def quilt_body(p, y_head_end):
    """The quilt over the bed from its foot to y_head_end: the top, the two side drapes swinging a little in and out, the
    foot rolled over the mattress's end and hanging inside the footboard."""
    q = M('GHM_Quilt')
    hw = MAT_X
    ys = MAT_Y0 - .01                                    # the quilt's foot: 1 cm past the mattress's end
    p.add('quilt', fb.rbox(-hw + .005, hw - .005, ys, y_head_end, MATTRESS_TOP - .004, QTOP, bevel=.012), q)
    y0, y1, n = ys + .003, y_head_end - .003, 9
    for sx in (-1, 1):
        stations = []
        for i in range(n):
            y = y0 + (y1 - y0) * i / (n - 1)
            fold = .008 * math.sin(2 * math.pi * (y - y0) / .41 + (0 if sx < 0 else 1.3))
            stations.append((y, [(sx * (hw + out + fold * w), z) for out, z, w in QSIDE]))
        p.add('drape', gh2.loft_y(stations), q)
    p.add('drape (foot)', gh.prism_x(-hw - .005, hw + .005, [(MAT_Y0 - .03 - d, z) for d, z in QFOOT]), q)


def quilt_made():
    """The made quilt (GHM_Bed's child Quilt, origin as the bed's): flat from the foot to under the pillows, its top
    folded back to show the sheet's turn-back."""
    p = fb.Prop('Quilt')
    end = MAT_Y1 - .52
    quilt_body(p, end)
    p.add('turn-back', fb.rbox(-MAT_X + .005, MAT_X - .005, end - .09, end + .02, QTOP - .006, QTOP + .016, bevel=.008), M('GH_Lace'))
    return p


def quilt_asleep():
    """
    GHM_Quilt_Asleep: the quilt with her asleep under it, for GHM_Bed (origin = the bed's origin; nothing turns):
    grace_house_v2.quilt_asleep built for this 1.6 m bed. Pulled up to her shoulders on her half (the bed's left seen from
    its foot: plan east, her lamp's side), the shape of someone lying on their side, the other half flat with the sheet's
    turn-back showing; her head on her pillow, turned toward the middle of the bed, the back of it and its bun toward the
    bed's edge (GH_Hair); no face.
    """
    p = fb.Prop('GHM_Quilt_Asleep')
    q, sheet = M('GHM_Quilt'), M('GH_Lace')
    end = MAT_Y1 - .40
    quilt_body(p, end)
    sx = SLEEPER_X
    body = [(0.00, .10, .05), (0.27, .13, .07), (0.50, .16, .09), (0.86, .23, .13), (1.04, .20, .11),
            (1.26, .23, .12), (1.40, .21, .10), (1.46, .12, .05)]
    length = 1.40
    rings = [(0, 0, z * length / 1.46, rx, rz) for z, rx, rz in body]
    mound = fb.turn(fb.loft(rings, sides=12), -90, 'X', (0, 0, 0))
    p.add('shape', fb.move(mound, (sx, MAT_Y1 - .45 - length, QTOP - .015)), q)
    p.add('turn-back', fb.rbox(-MAT_X + .005, MAT_X - .005, MAT_Y1 - .47, MAT_Y1 - .38, QTOP - .006, QTOP + .02, bevel=.008), sheet)
    p.add('quilt over her shoulder', fb.ellipsoid((sx, MAT_Y1 - .405, QTOP + .048), (.18, .11, .075), u=10, v=5), q)
    hair = M('GH_Hair')
    head = (sx, PILLOW_Y - .02, MATTRESS_TOP + .185)
    p.add('head', fb.ellipsoid(head, (.095, .105, .08), u=10, v=6), hair)
    p.add('bun', fb.ellipsoid((head[0] - .088, head[1] + .03, head[2] + .015), (.035, .045, .042), u=8, v=5), hair)
    return p


# ============================================================================================================ the sofa

SOFA_L, SOFA_D, SOFA_H = dims('the sofa')            # 2.2, 0.9, 0.95
SOFA_SEAT = .45


def sofa():
    """
    The sofa (H 'the sofa' 2.2 x 0.9, its back 0.95: cover): a Victorian camelback three-seater in her dusty rose. A tight
    back whose top rises in one hump to 0.95 in the middle and falls to 0.86 at its shoulders before rolling down onto the
    arms: no lower than 0.86 over its middle 1.8 m, a solid line for a crouched Ace (his head 0.8) to hide behind. Scroll
    arms rolled outward, three seat cushions to 0.45, a sage and a mustard cushion in the corners, six short turned legs.
    """
    p = fb.Prop('GHM_Sofa')
    f = M('GH_Fabric_Rose')
    wood = M('CC_Wood_Espresso')
    hl, hd = SOFA_L / 2, SOFA_D / 2
    for x in (-hl + .12, 0.0, hl - .12):
        for y in (-hd + .08, hd - .09):
            p.add('leg', turned(x, y, [(.020, 0.0), (.025, .02), (.019, .05), (.029, .09), (.029, .128)]), wood)
    p.add('base', fb.rbox(-hl + .07, hl - .07, -hd + .01, hd - .05, .12, .34, bevel=.02), f)
    # the back: a slab with the camel outline, its front leaning back (a wedge: 0.24 at the seat, 0.14 at the top)
    ax = hl - .085                                   # where the back's ends roll down onto the arms
    top = [(x, .86 + (SOFA_H - .86) * math.cos(math.pi * x / 1.8) ** 2) for x in [-.9 + .1 * i for i in range(19)]]
    outline = [(-ax, .30), (-ax, .655), (-ax + .045, .76), (-.955, .835)] + top + [(.955, .835), (ax - .045, .76), (ax, .655), (ax, .30)]
    back = slab_y(.20, hd - .01, outline)
    for v in back.verts:
        if v.co.y < hd - .02:
            v.co.y += (v.co.z - .30) * .15
    p.add('back', fb.bevel_all(back, .025), f)
    # the arms: a block rolled over outward at the top, the roll's end the scroll face
    for s in (-1, 1):
        x0, x1 = sorted((s * (hl - .175), s * hl))
        p.add('arm', fb.rbox(x0, x1, -hd + .005, hd - .03, .12, .60, bevel=.03), f)
        p.add('arm roll', fb.cylinder((s * (hl - .068), -.015, .605), .068, SOFA_D - .04, sides=8, rot=(90, 0, 0)), f)
        p.add('scroll face', fb.cylinder((s * (hl - .072), -hd + .007, .605), .072, .012, sides=10, rot=(90, 0, 0)), f)
    # three seat cushions between the arms, the seat at 0.45
    inner = hl - .17
    w = (2 * inner - .02) / 3
    for i in range(3):
        x0 = -inner + .005 + i * (w + .005)
        p.add('seat cushion', fb.rbox(x0, x0 + w, -hd + .002, .26, .325, SOFA_SEAT, bevel=.035), f)
    for s, mat in ((-1, 'GH_Pillow_Sage'), (1, 'GH_Pillow_Mustard')):
        c = fb.rbox(-.19, .19, -.065, .065, 0, .38, bevel=.05)
        c = fb.turn(c, s * -12, 'Y', (0, 0, 0))
        c = fb.turn(c, -16, 'X', (0, 0, 0))
        p.add('cushion', fb.move(c, (s * (inner - .23), .20, SOFA_SEAT - .012)), M(mat))
    return p


# ============================================================================================================ the dining room

TABLE_L, TABLE_D, TABLE_H = dims('dining table')      # 2.0, 1.0, 0.75
CHAIR_W = F('chair')[4] - F('chair')[2]                 # 0.45
CHAIR_H = F('chair')[6]                                 # 0.95: the back's top
CHAIR_SEAT = .46


def dining_table():
    """
    The dining table (H 'dining table' 2.0 x 1.0 x 0.75, for six): a mahogany top 35 mm thick with rounded corners over a
    moulded lip, a frieze rail all round, four turned legs (six-sided turnings: a block where the rails tenon in, a collar,
    a long baluster swelling to its bulb, a neck and a foot).
    """
    p = fb.Prop('GHM_DiningTable')
    top, dark = M('CC_Wood_Counter'), M('CC_Wood_Espresso')
    hl, hd = TABLE_L / 2, TABLE_D / 2
    p.add('top', fb.bevel_all(slab_z(TABLE_H - .035, TABLE_H, rounded_rect(-hl, hl, -hd, hd, .08)), .008), top)
    p.add('lip', slab_z(TABLE_H - .055, TABLE_H - .033, rounded_rect(-hl + .025, hl - .025, -hd + .025, hd - .025, .06)), dark)
    lx, ly, b = hl - .13, hd - .11, .038              # the legs' centres and their blocks' half width
    z_rail0, z_rail1 = TABLE_H - .155, TABLE_H - .053
    for sy in (-1, 1):
        y0, y1 = sorted((sy * (ly + b - .004), sy * (ly + b - .026)))
        p.add('frieze rail', fb.zbox(-lx, lx, y0, y1, z_rail0, z_rail1), dark)
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (lx + b - .004), sx * (lx + b - .026)))
        p.add('frieze rail', fb.zbox(x0, x1, -ly, ly, z_rail0, z_rail1), dark)
    prof = [(.026, 0.0), (.032, .025), (.024, .055), (.026, .10), (.034, .24), (.046, .40), (.047, .46),
            (.033, .52), (.036, .545), (.030, z_rail0 + .006)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * lx, sy * ly
            p.add('leg', turned(x, y, prof), dark)
            p.add('leg block', fb.zbox(x - b, x + b, y - b, y + b, z_rail0, z_rail1 + .004), dark)
    return p


def dining_chair():
    """
    A dining chair (H 'chair' 0.45 x 0.45, its back's top 0.95; the seat 0.46; used six times): a Victorian balloon-back:
    the back legs rise past the seat, pinch in at the waist and open into the balloon's hoop, a carved cross rail closes it
    below; turned front legs (six-sided), the back legs splayed behind; a drop-in seat in mustard on its rails.
    """
    p = fb.Prop('GHM_DiningChair')
    wood, seat = M('CC_Wood_Espresso'), M('GH_Pillow_Mustard')
    hw = CHAIR_W / 2
    yb = .155                                          # the back's plane (it leans 6 degrees from there)
    z_rail = CHAIR_SEAT - .045
    for sx in (-1, 1):
        p.add('front leg', turned(sx * (hw - .03), -hw + .035, [(.017, 0.0), (.021, .03), (.016, .10), (.023, .30), (.022, z_rail + .004)]), wood)
        p.add('back leg', fb.strut((sx * (hw - .055), yb, z_rail + .01), (sx * (hw - .05), hw - .02, 0.0), .017, .016, sides=6), wood)
    p.add('seat rails', fb.zbox(-hw + .012, hw - .012, -hw + .012, yb + .012, z_rail - .06, z_rail + .006), wood)
    p.add('seat', fb.rbox(-hw + .005, hw - .005, -hw + .002, yb - .004, z_rail, CHAIR_SEAT, bevel=.014), seat)
    # the balloon: one bar up the left upright, round the hoop and down the right, its top's outer edge at the back's height
    w = .034
    top_c = CHAIR_H - w / 2 - .004
    half = [(-.170, z_rail - .02), (-.168, .52), (-.160, .60), (-.142, .655), (-.152, .705), (-.176, .765), (-.186, .825),
            (-.178, .872), (-.152, .906), (-.108, top_c - .008), (-.055, top_c - .001)]
    path = half + [(0.0, top_c)] + mirror_x(half)
    pivot = (0, yb, z_rail)
    lean = -6.0
    p.add('balloon', fb.turn(ribbon(path, yb - .011, yb + .011, w), lean, 'X', pivot), wood)
    rail = [(-.150, .665), (-.08, .650), (0.0, .644), (.08, .650), (.150, .665)]
    p.add('cross rail', fb.turn(ribbon(rail, yb - .009, yb + .009, .045), lean, 'X', pivot), wood)
    return p


# ============================================================================================================ the bookcase

BOOK_L, BOOK_D, BOOK_H = dims('bookcase')              # 1.55, 0.4, 2.0
ATLAS_COLS, ATLAS_ROWS, ATLAS_N = 16, 2, 32


def atlas_cell(k):
    i, j = k % ATLAS_COLS, (k // ATLAS_COLS) % ATLAS_ROWS
    return i / ATLAS_COLS, 1 - (j + 1) / ATLAS_ROWS, (i + 1) / ATLAS_COLS, 1 - j / ATLAS_ROWS


def spine_map(k, x0, x1, z0, z1, lying=False):
    """A book's faces onto atlas cell k: the spine (facing -Y) the whole cell, top to bottom down the spine; the rest one
    texel of its cloth."""
    u0, v0, u1, v1 = atlas_cell(k)

    def fn(co, n):
        if n.y < -0.9:
            if lying:
                return (u0 + (co.z - z0) / (z1 - z0) * (u1 - u0), v0 + (co.x - x0) / (x1 - x0) * (v1 - v0))
            return (u0 + (co.x - x0) / (x1 - x0) * (u1 - u0), v0 + (co.z - z0) / (z1 - z0) * (v1 - v0))
        return (u0 + .15 * (u1 - u0), v0 + .55 * (v1 - v0))
    return fn


class BookcaseProp(UVProp, gh.PhotoProp):
    """UV jobs (the spines) and the photo's own mapping (grace_house.photo_uvs) after the house's box UVs."""


def book_box(x0, x1, y0, y1, z0, z1, lying=False):
    """A book as a box without the two faces nobody sees (its back against the bookcase's back, its bottom on the shelf;
    for one lying in a stack, its back and its underside)."""
    bm = fb.zbox(x0, x1, y0, y1, z0, z1)
    drop = [f for f in bm.faces if f.normal.y > 0.9 or f.normal.z < -0.9]
    fb.bmesh.ops.delete(bm, geom=drop, context='FACES_ONLY')
    return bm


def fill_shelf(p, rng, xa, xb, z0, depth_y, h_max, front_y, k0, stack_at=None):
    """Books along a shelf from xa to xb standing on z0, their spines at front_y (a little back from the shelf's edge):
    heights and thicknesses varied, a gap now and then, the last one leaning; stack_at = (x, n) lays n books flat there."""
    books = M('GHM_Books')
    x = xa + .004
    k = k0
    while x < xb - .03:
        if stack_at and abs(x - stack_at[0]) < .02:
            n = stack_at[1]
            zz = z0
            length = .20 + rng.uniform(0, .05)
            for i in range(n):
                th = rng.uniform(.028, .045)
                x0 = x + rng.uniform(-.006, .006)
                bm = book_box(x0, x0 + length, front_y, front_y + depth_y - rng.uniform(0, .03), zz - .0015, zz + th, True)
                faces = p.add('book (lying)', bm, books)
                p.map_faces(faces, spine_map(k % ATLAS_N, x0, x0 + length, zz - .0015, zz + th, lying=True))
                zz += th
                k += 1
            x += length + .02
            continue
        th = rng.uniform(.03, .058)
        hh = min(h_max, rng.uniform(.17, .27))
        if x + th > xb - .004:
            break
        if rng.uniform() < .09:
            x += rng.uniform(.02, .05)                 # a gap where a book is out
            continue
        dy = depth_y - rng.uniform(0, .04)
        bm = book_box(x, x + th, front_y + rng.uniform(0, .015), front_y + dy, z0 - .0015, z0 + hh)
        faces = p.add('book', bm, books)
        p.map_faces(faces, spine_map(k % ATLAS_N, x, x + th, z0 - .0015, z0 + hh))
        x += th + .001
        k += 1
    return k


def bookcase():
    """
    Her bookcase (H 'bookcase' 1.55 x 0.4 x 2.0: tall, it blocks her view): a Victorian library bookcase in dark wood, a
    two-door cupboard on a plinth below a ledge, open shelves above in two bays, a stepped cornice. Filled: her books in
    their colours (one atlas of spines, varied heights, a few lying flat), a brass carriage clock and a Delft vase on the
    ledge, her photo in a brass frame on the top shelf.
    """
    p = BookcaseProp('GHM_Bookcase')
    dark, wood, inner, brass = M('CC_Wood_Espresso'), M('CC_Wood_Counter'), M('CC_Wood_Inner'), M('T2_Brass')
    hl, hd = BOOK_L / 2, BOOK_D / 2
    cx = hl - .02                                   # the carcass's half width inside the cornice
    fy, by = -hd + .022, hd - .006                  # the carcass's front and back
    p.add('plinth', fb.rbox(-hl + .008, hl - .008, -hd + .008, hd - .002, 0, .10, bevel=.008), dark)
    for s in (-1, 1):
        x0, x1 = sorted((s * cx, s * (cx - .026)))
        p.add('side', fb.rbox(x0, x1, fy, by, .096, 1.902, bevel=.006), dark)
    p.add('back', fb.zbox(-cx + .02, cx - .02, by - .018, by - .002, .096, 1.90), inner)
    p.add('divider', fb.zbox(-.012, .012, fy + .02, by - .016, .80, 1.90), dark)
    p.add('cornice', fb.zbox(-hl + .012, hl - .012, -hd + .012, hd - .003, 1.898, 1.945), dark)
    p.add('cornice cap', fb.rbox(-hl, hl, -hd, hd, 1.94, BOOK_H, bevel=.008), wood)
    # the cupboard: two doors a side under the ledge
    dw = (2 * (cx - .026) - .012) / 4
    for i in range(4):
        x0 = -(cx - .026) + .002 + i * (dw + .004)
        gh.shaker_door(p, x0, x0 + dw - .002, .13, .775, fy, 'CC_Wood_Counter')
        kx = x0 + (dw - .03 if i % 2 == 0 else .028)
        p.add('knob', fb.cylinder((kx, fy - .027, .48), .011, .02, sides=6, rot=(90, 0, 0)), brass)
    p.add('ledge', fb.rbox(-cx - .004, cx + .004, -hd + .006, by - .004, .78, .815, bevel=.006), wood)
    # the shelves: three a bay
    shelf_z = [1.085, 1.355, 1.625]
    for s in (-1, 1):
        x0, x1 = sorted((s * .012, s * (cx - .026)))
        for z in shelf_z:
            p.add('shelf', fb.zbox(x0, x1, fy + .01, by - .016, z - .022, z), inner)
    # the books
    import numpy as np
    rng = np.random.default_rng(7)
    depth = .19
    front = fy + .03
    k = 0
    levels = [(.815, 1.063), (1.085, 1.333), (1.355, 1.603), (1.625, 1.897)]
    for li, (z0, z1) in enumerate(levels):
        for s in (-1, 1):
            xa, xb = sorted((s * .014, s * (cx - .028)))
            h_max = z1 - z0 - .02
            if li == 0 and s < 0:
                xa = -(cx - .028) + .36             # the carriage clock has the ledge's west end
            if li == 0 and s > 0:
                xb = (cx - .028) - .14              # the vase at this end
            if li == 3 and s > 0:
                xa = .014 + .24                     # her photo at the top shelf's start
            stack = (xa + .05, 3) if (li, s) in ((1, 1), (3, -1)) else ((xb - .30, 2) if (li, s) == (2, -1) else None)
            k = fill_shelf(p, rng, xa, xb, z0, depth, h_max, front, k, stack_at=stack)
    # the carriage clock and the Delft vase on the ledge's ends
    zl = .815
    ccx, ccy = -(cx - .028) + .09, fy + .10
    p.add('clock', fb.rbox(ccx - .048, ccx + .048, ccy - .036, ccy + .036, zl - .002, zl + .118, bevel=.006), brass)
    p.add('clock face', fb.zbox(ccx - .032, ccx + .032, ccy - .039, ccy - .034, zl + .030, zl + .094), M('HK_Clock_Face'))
    p.add('clock handle', fb.zbox(ccx - .032, ccx + .032, ccy - .005, ccy + .005, zl + .115, zl + .132), brass)
    vx = (cx - .028) - .07
    p.add('vase', turned(vx, fy + .11, [(.034, zl - .002), (.052, zl + .03), (.064, zl + .09), (.058, zl + .15), (.034, zl + .19),
                                        (.030, zl + .215), (.040, zl + .232)], sides=7), M('GH_Delft_Blue'))
    # her photo in a brass frame, standing on the top shelf (the frame's face onto GH_Photo by grace_house.photo_uvs)
    pw, ph, bd = .13, .17, .02
    fx = .014 + .12
    zt = 1.625
    fy0 = fy + .07
    lean = 12
    parts = [('frame', fb.rbox(fx - pw / 2 - bd, fx + pw / 2 + bd, fy0 - .007, fy0 + .007, zt, zt + ph + 2 * bd, bevel=.003), brass),
             ('photo', fb.zbox(fx - pw / 2, fx + pw / 2, fy0 - .0085, fy0 - .005, zt + bd, zt + bd + ph), M('GH_Photo'))]
    for label, bm, mat in parts:
        p.add(label, fb.turn(bm, -lean, 'X', (fx, fy0 + .007, zt)), mat)
    tz = math.cos(math.radians(lean)) * (ph + 2 * bd) * .55
    ty = fy0 + .007 + math.sin(math.radians(lean)) * (ph + 2 * bd) * .55
    p.add('strut', fb.strut((fx, ty - .002, zt + tz), (fx, ty + .07, zt), .005, .005, sides=4), brass)
    return p


# ============================================================================================================ the bureau

BUREAU_L, BUREAU_D, BUREAU_H = dims('bureau')          # 1.2, 0.5, 1.0
WRITE_Z = .775                                         # the writing level: the fall rests open on its lopers here


def desk_lamp_local():
    """Her desk lamp (H.lamps 'her desk lamp') in the bureau's own frame: the bureau's front faces plan -x (west)."""
    f = F('bureau')
    lamp = [l for l in H.lamps if l[1] == 'her desk lamp'][0]
    cxp, cyp = (f[2] + f[4]) / 2, (f[3] + f[5]) / 2
    return (-(lamp[3] - cyp), lamp[2] - cxp)             # local x = -(plan y - centre), local y = plan x - centre


def bureau():
    """
    Her bureau (H 'bureau' 1.2 x 0.5 x 1.0: cover): a slope-front writing bureau standing open, as she leaves it. Three
    graduated long drawers on bracket feet, brass swan-neck handles and keyhole plates; the fall (the child Flap, hinged at
    the writing level) lies open on its two lopers with a teal leather inset and a letter on it; inside, a row of small
    drawers and six pigeonholes with her letters; the flat top deep enough for her desk lamp where the plan stands it
    (H.lamps 'her desk lamp': 0.25 m from the back, on the middle line). Returns (body, flap).
    """
    p = fb.Prop('GHM_Bureau')
    wood, inner, dark, brass = M('CC_Wood_Counter'), M('CC_Wood_Inner'), M('CC_Wood_Espresso'), M('T2_Brass')
    paper, cream = M('HK_Paper'), M('GH_Lace')
    hl, hd = BUREAU_L / 2, BUREAU_D / 2
    lamp_x, lamp_y = desk_lamp_local()
    top_front = min(lamp_y - .09, -.06)                  # the flat top reaches 9 cm in front of the lamp's middle
    fy = -hd                                             # the carcass's front
    for sx in (-1, 1):
        for sy in (-1, 1):
            x0, x1 = sorted((sx * (hl - .085), sx * hl))
            y0, y1 = sorted((sy * (hd - .07), sy * hd))
            p.add('bracket foot', fb.zbox(x0, x1, y0, y1, 0, .082), dark)
    p.add('base moulding', fb.zbox(-hl, hl, fy, hd, .078, .10), dark)
    p.add('carcass', fb.rbox(-hl + .006, hl - .006, fy + .008, hd - .002, .096, WRITE_Z, bevel=.006), wood)
    # the upper carcass: two sides on the slope's line, the back, the top
    side = [(fy + .008, WRITE_Z - .004), (top_front, BUREAU_H - .025), (hd - .002, BUREAU_H - .025), (hd - .002, WRITE_Z - .004)]
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (hl - .006), sx * (hl - .028)))
        p.add('side', gh.prism_x(x0, x1, side), wood)
    p.add('back', fb.zbox(-hl + .026, hl - .026, hd - .022, hd - .004, WRITE_Z - .004, BUREAU_H - .02), inner)
    p.add('top', fb.rbox(-hl, hl, top_front - .012, hd, BUREAU_H - .028, BUREAU_H, bevel=.008), wood)
    # inside: the floor under the fall, small drawers along the back, the pigeonholes over them with her letters
    p.add('interior floor', fb.zbox(-hl + .026, hl - .026, fy + .008, hd - .02, WRITE_Z - .012, WRITE_Z + .002), inner)
    iy0, iy1 = .02, hd - .02
    zd0, zd1 = WRITE_Z + .002, WRITE_Z + .062
    zp1 = BUREAU_H - .03
    p.add('drawer case', fb.zbox(-hl + .026, hl - .026, iy0, iy1, zd0 - .001, zd1), inner)
    n_small = 3
    sw = (2 * (hl - .03) - (n_small + 1) * .01) / n_small
    for i in range(n_small):
        x0 = -hl + .03 + .01 + i * (sw + .01)
        p.add('small drawer', fb.zbox(x0, x0 + sw, iy0 - .006, iy0 + .002, zd0 + .008, zd1 - .006), wood)
        p.add('small knob', fb.cylinder((x0 + sw / 2, iy0 - .012, (zd0 + zd1) / 2), .006, .014, sides=4, rot=(90, 0, 0)), brass)
    p.add('pigeonhole shelf', fb.zbox(-hl + .026, hl - .026, iy0, iy1, zd1 - .002, zd1 + .008), inner)
    n_ph = 6
    pw = (2 * (hl - .026)) / n_ph
    for i in range(1, n_ph):
        x = -hl + .026 + i * pw
        p.add('pigeonhole divider', fb.zbox(x - .005, x + .005, iy0, iy1, zd1 + .006, zp1 + .002), inner)
    import numpy as np
    rng = np.random.default_rng(11)
    for i in range(n_ph):
        xc = -hl + .026 + (i + .5) * pw
        for j in range(int(rng.integers(1, 3)) if i != 2 else 0):
            w, h = rng.uniform(.10, .15), rng.uniform(.08, .115)
            lean = rng.uniform(-9, 9)
            x0 = xc - w / 2 + rng.uniform(-.01, .01)
            y0 = iy0 + .02 + j * .028
            env = fb.turn(fb.zbox(x0, x0 + w, y0, y0 + .004, zd1 + .008, zd1 + .008 + h), lean, 'Y', (xc, y0, zd1 + .008))
            p.add('letter', env, paper if (i + j) % 2 else cream)
    # the three drawers, graduated, and the lopers' ends flanking the top one
    drawers = [(.11, .33), (.345, .555), (.57, WRITE_Z - .02)]
    for k, (z0, z1) in enumerate(drawers):
        x0, x1 = (-hl + .03, hl - .03) if k < 2 else (-hl + .11, hl - .11)
        p.add('drawer', fb.rbox(x0, x1, fy - .012, fy + .012, z0, z1, bevel=.006), wood)
        zc = (z0 + z1) / 2
        for hx in (x0 + (x1 - x0) * .22, x1 - (x1 - x0) * .22):
            p.add('handle plate', fb.cylinder((hx, fy - .014, zc + .012), .022, .004, sides=6, rot=(90, 0, 0), scale_xy=(1.4, .55)), brass)
            p.add('handle bail', ribbon([(hx - .036, zc + .012), (hx, zc - .02), (hx + .036, zc + .012)], fy - .028, fy - .015, .007), brass)
        p.add('keyhole', fb.cylinder(((x0 + x1) / 2, fy - .014, zc), .011, .004, sides=4, rot=(90, 0, 0)), brass)
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (hl - .035), sx * (hl - .10)))
        p.add('loper', fb.zbox(x0, x1, fy - .245, fy + .012, WRITE_Z - .052, WRITE_Z - .022), wood)
    # the fall, open: its own object, hinged along the writing level's front edge
    flap = fb.Prop('Flap', floor=False)
    fl = math.hypot(top_front - fy, BUREAU_H - .025 - WRITE_Z)        # as long as the slope it closes
    t = .022
    flap.add('fall', fb.rbox(-hl + .03, hl - .03, -fl, 0.0, -t, 0.0, bevel=.005), wood)
    flap.add('leather', fb.zbox(-hl + .07, hl - .07, -fl + .035, -.03, -.002, .0015), M('GH_Velvet_Teal'))
    flap.add('keyhole', fb.cylinder((0, -fl + .03, -t - .002), .012, .004, sides=6), brass)
    flap.add('letter', fb.turn(fb.zbox(-.30, -.10, -fl + .06, -fl + .19, .0012, .0032), 8, 'Z', (-.2, -fl + .12, 0)), paper)
    flap.add('envelope', fb.turn(fb.zbox(-.12, .05, -fl + .09, -fl + .19, .0012, .0034), -14, 'Z', (-.03, -fl + .14, 0)), cream)
    flap.add('pen', fb.turn(fb.cylinder((.16, -fl + .12, .0065), .005, .13, sides=4, rot=(0, 90, 0)), 25, 'Z', (.16, -fl + .12, 0)), M('HK_Iron_Black'))
    return p, flap, (0.0, fy, WRITE_Z), math.degrees(math.atan2(BUREAU_H - .025 - WRITE_Z, top_front - fy))


# ============================================================================================================ the bedroom's chest

CHEST_L, CHEST_D, CHEST_H = dims('blanket chest')      # 1.2, 0.45, 0.5


def blanket_chest():
    """
    The blanket chest at her bed's foot (H 'blanket chest' 1.2 x 0.45 x 0.5): a panelled chest on a moulded plinth, the
    front framed round two raised panels, a moulded lid overhanging it, iron drop handles at the ends, a brass keyhole; a
    folded camel throw on the lid.
    """
    p = fb.Prop('GHM_BlanketChest')
    wood, dark, iron, brass = M('CC_Wood_Counter'), M('CC_Wood_Espresso'), M('HK_Iron_Black'), M('T2_Brass')
    hl, hd = CHEST_L / 2, CHEST_D / 2
    lid0 = CHEST_H - .045
    p.add('plinth', fb.rbox(-hl + .004, hl - .004, -hd + .004, hd - .004, 0, .075, bevel=.008), dark)
    p.add('body', fb.rbox(-hl + .02, hl - .02, -hd + .02, hd - .02, .07, lid0 + .004, bevel=.006), wood)
    for x0, x1 in ((-hl + .07, -.025), (.025, hl - .07)):
        p.add('panel', fb.rbox(x0, x1, -hd + .012, -hd + .022, .125, lid0 - .055, bevel=.005), wood)
    p.add('lid moulding', fb.rbox(-hl + .012, hl - .012, -hd + .012, hd - .012, lid0 - .012, lid0 + .002, bevel=.004), dark)
    p.add('lid', fb.rbox(-hl, hl, -hd, hd, lid0, CHEST_H - .005, bevel=.010), wood)
    p.add('keyhole plate', fb.cylinder((0, -hd + .018, lid0 - .03), .014, .006, sides=6, rot=(90, 0, 0)), brass)
    for s in (-1, 1):
        x = s * (hl - .02)
        p.add('handle plate', fb.zbox(*sorted((x, x + s * .009)), -.05, .05, .30, .36), iron)
        loop = [(-.045, .335), (-.04, .30), (0, .285), (.04, .30), (.045, .335)]
        h = ribbon(loop, -.005, .005, .012)
        h = fb.turn(h, 90, 'Z', (0, 0, 0))
        p.add('handle', fb.move(h, (x + s * .0135, 0, 0)), iron)
    throw = fb.rbox(-.30, .30, -.17, .17, CHEST_H - .007, CHEST_H + .055, bevel=.022)
    p.add('throw', fb.turn(throw, 4, 'Z', (0, 0, 0)), M('GH_Wool_Camel'))
    p.add('throw fold', fb.turn(fb.rbox(-.30, .30, -.17, -.10, CHEST_H + .05, CHEST_H + .075, bevel=.012), 4, 'Z', (0, 0, 0)), M('GH_Wool_Camel'))
    return p


# ============================================================================================================ the box room

LABEL_WORDS = ['BOOKS', 'RECORDS', 'TOOLS', 'WINTER', 'XMAS', 'PAPERS']   # grace_home_textures.LABELS, in its order


def label_map(k, x0, x1, z0, z1):
    """A label's front onto word k of GHM_BoxLabels (six cells across the strip)."""
    u0, u1 = k / 6, (k + 1) / 6

    def fn(co, n):
        if n.y < -0.9:
            return (u0 + (co.x - x0) / (x1 - x0) * (u1 - u0), (co.z - z0) / (z1 - z0))
        return (u0 + .02, .5)
    return fn


def carton(p, x, y, z0, w, d, h, turn=0.0, word=None):
    """A taped cardboard box (GH_BoxStack's look) standing at (x, y) on z0: its flaps' tape across the top and down the
    front and back, a word on its front in marker when word is given."""
    card, tape = M('GH_Cardboard'), M('GH_Tape')
    z1 = z0 + h
    parts = [('box', fb.rbox(-w / 2, w / 2, -d / 2, d / 2, z0 - .003, z1, bevel=.004), card),
             ('tape', fb.zbox(-.03, .03, -d / 2 - .002, d / 2 + .002, z1 - .001, z1 + .004), tape),
             ('tape (front)', fb.zbox(-.03, .03, -d / 2 - .004, -d / 2 + .002, z1 - .07, z1 + .003), tape),
             ('tape (back)', fb.zbox(-.03, .03, d / 2 - .002, d / 2 + .004, z1 - .07, z1 + .003), tape)]
    out = []
    for name, bm, mat in parts:
        bm = fb.turn(bm, turn, 'Z', (0, 0, 0))
        out.append(p.add(name, fb.move(bm, (x, y, 0)), mat))
    if word is not None:
        lw, lh = min(.26, w * .55), .085
        lx0, lz0 = -w / 2 + .05 if w > .4 else -lw / 2, z1 - .20
        bm = fb.zbox(lx0, lx0 + lw, -d / 2 - .0015, -d / 2 + .001, lz0, lz0 + lh)
        faces = p.add('label', fb.move(fb.turn(bm, turn, 'Z', (0, 0, 0)), (x, y, 0)), M('GHM_BoxLabels'))
        ca, sa = math.cos(math.radians(-turn)), math.sin(math.radians(-turn))
        k = LABEL_WORDS.index(word)
        base = label_map(k, lx0, lx0 + lw, lz0, lz0 + lh)

        def fn(co, n, base=base, x=x, y=y, ca=ca, sa=sa):
            lx, ly = co.x - x, co.y - y
            ux, uy = lx * ca - ly * sa, lx * sa + ly * ca
            nn = Vector((n.x * ca - n.y * sa, n.x * sa + n.y * ca, n.z))
            return base(Vector((ux, uy, co.z)), nn)
        p.map_faces(faces, fn)
    return out


def suitcase(p, x, y, z0, w, d, h, turn=0.0, upright=False):
    """A leather suitcase lying flat (or standing on its side): the case, its lid's seam, two straps round it, a handle and
    two brass catches on its front."""
    leather, strap, brass = M('HK_Leather_Brown'), M('HK_Sole'), M('T2_Brass')
    parts = [('case', fb.rbox(-w / 2, w / 2, -d / 2, d / 2, 0, h, bevel=.018), leather),
             ('seam', fb.zbox(-w / 2 + .01, w / 2 - .01, -d / 2 - .002, d / 2 + .002, h * .62, h * .62 + .008), strap)]
    for sx in (-1, 1):
        parts.append(('strap', fb.zbox(sx * w * .28 - .02, sx * w * .28 + .02, -d / 2 - .004, d / 2 + .004, -.001, h + .004), strap))
    parts.append(('handle', ribbon([(-.07, h * .62), (-.06, h * .62 + .035), (0, h * .62 + .045), (.06, h * .62 + .035), (.07, h * .62)],
                                   -d / 2 - .016, -d / 2 - .002, .016), strap))
    for sx in (-1, 1):
        parts.append(('catch', fb.zbox(sx * .17 - .02, sx * .17 + .02, -d / 2 - .006, -d / 2 + .002, h * .62 - .012, h * .62 + .022), brass))
    for name, bm, mat in parts:
        if upright:                                    # on its long edge, the handle's edge up
            bm = fb.turn(bm, -90, 'X', (0, 0, 0))
            bm = fb.move(bm, (0, -h / 2, d / 2))
        bm = fb.turn(bm, turn, 'Z', (0, 0, 0))
        p.add(name, fb.move(bm, (x, y, z0)), mat)


def hatbox(p, x, y, z0, r, h):
    """A round hatbox in faded sage paper with a cream lid and a cord loop."""
    p.add('hatbox', fb.cylinder((x, y, z0 + h / 2 - .002), r, h, sides=14), M('GH_Pillow_Sage'))
    p.add('hatbox lid', fb.cylinder((x, y, z0 + h - .012), r + .006, .034, sides=14), M('GH_Lace'))
    cord = ribbon([(-.05, h - .004), (-.035, h + .045), (0, h + .056), (.035, h + .045), (.05, h - .004)], -.004, .004, .008)
    p.add('cord', fb.move(cord, (x, y, z0)), M('HK_Leather_Brown'))


def rolled_rug(p, a, b, r):
    """A rug rolled up and tied: a tube from a to b, its rolled ends showing the field's red and the border's cream."""
    pa, pb = Vector(a), Vector(b)
    p.add('rolled rug', fb.strut(b, a, r, r, sides=8), M('GH_Rug_Field'))
    d = (pb - pa).normalized()
    for t in (.2, .8):
        c = pa + (pb - pa) * t
        p.add('tie', fb.strut(c + d * .012, c - d * .012, r + .004, r + .004, sides=8), M('GH_Tape'))
    for e, s in ((pa, -1), (pb, 1)):
        p.add('rug end', fb.strut(e + d * s * .004, e - d * s * .004, r * .96, r * .96, sides=8), M('GH_Rug_Border'))


def boxes_a():
    """GHM_Boxes_A (H 'boxes' 1.2 x 1.2 x 0.9, cover): two boxes along the back, a third on the left one to 0.9; at the front
    a suitcase lying flat under a box and a deep box, a rolled rug lying across them both, a hatbox on the right."""
    p = UVProp('GHM_Boxes_A')
    W, D, Hh = 1.2, 1.2, F('boxes', 0)[6]
    carton(p, -.30, .31, 0, .58, .56, .48, 2, 'BOOKS')
    carton(p, .295, .30, 0, .58, .56, .46, -3)
    carton(p, -.29, .30, .48, .50, .46, Hh - .48 - .006, 6, 'RECORDS')
    hatbox(p, .30, .32, .46, .19, .22)
    suitcase(p, -.244, -.31, 0, .68, .44, .20, -4)
    carton(p, -.26, -.31, .20, .46, .40, .38, 3)
    carton(p, .31, -.30, 0, .52, .50, .51, -2)
    rolled_rug(p, (-.545, -.35, .58 + .062), (.553, -.31, .51 + .062), .062)
    return p


def boxes_b():
    """GHM_Boxes_B (H 'boxes' 1.15 x 0.8 x 1.15, cover): two boxes side by side, a suitcase lying across them, a box on it
    and her husband's hatbox on top, to 1.15."""
    p = UVProp('GHM_Boxes_B')
    Hh = F('boxes', 1)[6]
    carton(p, -.285, 0, 0, .56, .78, .45, 1, 'TOOLS')
    carton(p, .29, .01, 0, .56, .76, .45, -2)
    suitcase(p, .0, -.02, .45, .84, .52, .22, 3)
    carton(p, -.04, .03, .67, .52, .44, .25, -5, 'PAPERS')
    hatbox(p, -.06, .02, .92, .16, Hh - .92 - .064)
    return p


def boxes_c():
    """GHM_Boxes_C (H 'boxes' 0.85 x 0.9 x 0.9, cover): a big box at the back with a smaller one on it to 0.9, a suitcase
    standing on its side in front."""
    p = UVProp('GHM_Boxes_C')
    Hh = F('boxes', 2)[6]
    carton(p, 0, .15, 0, .82, .58, .50, 0, 'WINTER')
    carton(p, .02, .16, .50, .60, .50, Hh - .50 - .006, -6, 'XMAS')
    suitcase(p, -.03, -.30, 0, .70, .46, .20, 2, upright=True)
    return p


# ============================================================================================================ the rugs

RUGS = {  # name: (long side, short side): the pictures are drawn to these (grace_home_textures)
    'GHM_Rug_FrontRoom': (2.4, 1.7),
    'GHM_Rug_Dining': (2.8, 1.8),
    'GHM_Runner_Hall': (0.8, 3.5),
}


def rug(name, fringe=False):
    """A flat rug, 1 cm, its top mapped 0..1 onto its picture (u along x, v along y), its edges the border's colour; a
    cream fringe at the short ends when fringe."""
    sx, sy = RUGS[name]
    p = UVProp(name)
    faces = p.add('rug', fb.rbox(-sx / 2, sx / 2, -sy / 2, sy / 2, 0, .010, bevel=.003), M(name))
    p.map_faces(faces, top_map(-sx / 2, sx / 2, -sy / 2, sy / 2))
    if fringe:
        for s in (-1, 1):
            x0, x1 = sorted((s * (sx / 2 - .002), s * (sx / 2 + .05)))
            p.add('fringe', fb.zbox(x0, x1, -sy / 2 + .05, sy / 2 - .05, 0, .004), M('GH_Lace'))
    return p


# ============================================================================================================ the list

PIECES = [
    # (name, builder, what, rests, cover height or None)
    ('GHM_Bed', bed, "her bed: a black iron bedstead with brass knobs, made up, two pillows; the made quilt is its child Quilt "
                     "(hidden while GHM_Quilt_Asleep shows her asleep)", "on the floor, its head against her bedroom's back "
                     "wall (plan y 9.06), its foot (-Y) toward the street", None),
    ('GHM_Quilt_Asleep', quilt_asleep, "the quilt over her sleeping shape, her head on her pillow (the bed's east half): shown in "
                     "place of GHM_Bed's Quilt while she sleeps", "on GHM_Bed: at the bed's own origin, no offset, no turn", None),
    ('GHM_Sofa', sofa, "a camelback three-seater in her dusty rose; its back is cover for a crouched Ace", "on the floor, its back "
                     "toward the hall wall (plan west), its seat (-Y) facing the coffee table and the TV", 0.95),
    ('GHM_DiningTable', dining_table, "her dining table for six on turned legs", "on the floor, on GHM_Rug_Dining", None),
    ('GHM_DiningChair', dining_chair, "a balloon-back dining chair (six round the table)", "on the floor, its seat (-Y) toward "
                     "the table", None),
    ('GHM_Bookcase', bookcase, "her bookcase, filled; tall: it blocks her view", "on the floor against the pocket-door wall "
                     "(plan y 9.0), its shelves (-Y) toward the street", None),
    ('GHM_Bureau', None, "her writing bureau, open; cover for a crouched Ace; her desk lamp stands on its top", "on the floor "
                     "against the photo room's east wall under her photos, its fall (-Y) toward the room (plan west)", 1.0),
    ('GHM_BlanketChest', blanket_chest, "the blanket chest at her bed's foot, a throw on it", "on the floor at the bed's foot, "
                     "its front (-Y) toward the street", None),
    ('GHM_Boxes_A', boxes_a, "her late husband's things, kept: boxes, a suitcase, a hatbox, a rolled rug; cover", "on the floor "
                     "in the box room's back corner", 0.9),
    ('GHM_Boxes_B', boxes_b, "his things: boxes, a suitcase, a hatbox; cover", "on the floor against the box room's back wall", 1.15),
    ('GHM_Boxes_C', boxes_c, "his things: boxes, a suitcase on its side; cover", "on the floor against the box room's east wall", 0.9),
    ('GHM_Rug_FrontRoom', lambda: rug('GHM_Rug_FrontRoom'), "the front room's rug, an Aubusson-style flatweave under her coffee "
                     "table", "on the floor, centred on the coffee table, its long side along plan y", None),
    ('GHM_Rug_Dining', lambda: rug('GHM_Rug_Dining', fringe=True), "the dining room's Persian-style rug under the table and "
                     "chairs", "on the floor, centred on the dining table, its long side along plan x", None),
    ('GHM_Runner_Hall', lambda: rug('GHM_Runner_Hall'), "the hall's runner from her front door to the foot of the stairs",
                     "on the floor down the hall, its length along plan y", None),
]


def build(collection=None):
    """Every piece as an object (children parented): {name: root object}."""
    out = {}
    for name, builder, what, rests, cover in PIECES:
        if name == 'GHM_Bed':
            root = bed().finish(collection)
            q = quilt_made().finish(collection)
            q.parent = root
            out[name] = root
        elif name == 'GHM_Bureau':
            body, flap, hinge, slope = bureau()
            root = body.finish(collection)
            fo = flap.finish(collection)
            fo.parent = root
            fo.location = hinge
            root['flap_slope_deg'] = slope
            out[name] = root
        else:
            out[name] = builder().finish(collection)
    return out
