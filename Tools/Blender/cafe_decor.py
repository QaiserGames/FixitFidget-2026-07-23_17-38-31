"""
The café's four looks-only pieces (7 Nov 2026, Round 4 F): a rug, a plant stand, a floor lamp and a bookshelf, built with
Python in Blender 5.2 on fixit_blender.py and cafe_props.py (Tools/Blender), the house way.

WHY. His l4 a of 6 Nov ("D2 A + the planner look + eighth turns + 3-4 looks-only pieces"), from his Night 1 words: "we just give
the players 6 or 7 items to pick and choose. I would prefer more options." His f4 of 24 Oct put Tier 2 "later, not in v1"; his
own l4 pick moves three or four pieces forward as DÉCOR, and his f5 stands: "seats count, décor is looks". So none of these has
a seat; each is something a real café buys to make the room its own, and each reads from the Arrange camera (43 degrees, 10-26 m)
by its silhouette and its colour against the smoked-oak floor (CF_Floor_Oak #7D7266).

  CK_Rug          a flatweave rug 2.00 x 1.40 (the 140 x 200 cm size), 12 mm with its fringe: a rust field, an oat border
                  with a charcoal line inside it, three oat lozenges down its middle, oat fringe on the short ends. Flat: the
                  rules walk over it (FurnitureRules.FlatTop 0.06 m), so it goes under a table;
  CK_PlantStand   a stepped plant stand 0.72 x 0.38, three chestnut shelves rising to the back (0.32, 0.58, 0.84), each with a
                  pot: a snake plant (front), a pothos trailing over the front edge (middle), a pilea's round leaves (back);
  CK_FloorLamp    a floor lamp 1.56 m: a weighted dark-steel base 0.30, a brass pole with its switch, an open linen drum
                  shade 0.40 lit warm inside round its bulb, a brass finial;
  CK_Bookshelf    a low open bookcase 0.80 x 0.32 x 0.92, chestnut, open-backed (it stands free: a room divider), three
                  shelves of books in the café's muted colours (a few leaning, a stack lying down), a small plant on top.

THE SIZES ARE THE RULES': each piece fits the box FurnitureRulesCheck (and Furniture 4's colliders) give it: the rug 2.00 x 1.40
x 0.012; the plant stand 0.72 x 0.38, solid to 0.96; the lamp a round 0.42 across, 1.56 tall; the bookshelf 0.80 x 0.32, solid to
1.05. Foliage above a solid's top is not solid (as the café's plants: a capsule round the pot only).

Conventions (the house kit's): 1 unit = 1 m, Z up, the front faces -Y (Unity +Z); origin at the bottom centre. Unity (x, y, z) =
Blender (-x, z, -y). Materials are named after the Unity materials they become: the project's own (CC_Wood_Counter takes the café's
grain, DC_SteelDark, T2_Brass, DC_Terracotta, DC_Leaf), the café kit's (CF_PotCream, CF_Soil, CF_LeafLight, CF_LeafDark), and new
CF_ ones listed in CF_MATERIALS with their reasons (Furniture 4 makes them in Assets/Art/Materials/Cafe).
"""
import math
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)
import bpy  # noqa: E402,F401
import bmesh  # noqa: E402
import fixit_blender as fb  # noqa: E402
import cafe_props as cp  # noqa: E402
from mathutils import Vector  # noqa: E402

# ============================================================================= materials
# (sRGB hex, Unity smoothness, why). Metallic 0 everywhere (the house rule).

EXISTING = {
    'CC_Wood_Counter': ('#8F5B32', 0.71, "chestnut, the room's one wood: the plant stand, the bookshelf (Cafe grain in Unity)"),
    'DC_SteelDark':    ('#4E4B47', 0.50, "dark warm steel: the lamp's weighted base, its switch"),
    'T2_Brass':        ('#B8933F', 0.60, "brass: the lamp's pole, collar, harp, spokes and finial"),
    'DC_Terracotta':   ('#B4633C', 0.15, 'terracotta pots and saucers'),
    'DC_Leaf':         ('#4C7A3F', 0.30, 'leaves'),
    'CF_PotCream':     ('#EDE4D3', 0.60, 'cream-glazed pots (the café kit)'),
    'CF_Soil':         ('#3B2A1E', 0.05, 'potting soil (the café kit)'),
    'CF_LeafLight':    ('#6E9A55', 0.30, 'new growth (the café kit)'),
    'CF_LeafDark':     ('#2F4A2D', 0.55, 'dark, shiny leaves (the café kit)'),
}
CF_MATERIALS = {
    'CF_RugRust':    ('#9E4F2E', 0.10, 'NEW: the rug\'s field, a madder rust: warm against the smoked-oak floor (#7D7266) and the green plants'),
    'CF_RugOat':     ('#D9CBAA', 0.10, 'NEW: the rug\'s border, lozenges and fringe: undyed wool'),
    'CF_RugInk':     ('#38322E', 0.10, 'NEW: the rug\'s inner line and the lozenges\' hearts: a charcoal wool'),
    'CF_ShadeLinen': ('#EFE5CF', 0.15, 'NEW: the lamp\'s drum shade, natural linen'),
    'CF_ShadeGlow':  ('#FFF1CC', 0.20, 'NEW: the shade\'s inside and the bulb: where the warm light is (a flat warm cream; no emission keyword)'),
    'CF_BookRust':   ('#93462B', 0.20, 'NEW: cloth book covers'),
    'CF_BookSlate':  ('#4B5B6B', 0.20, 'NEW: cloth book covers'),
    'CF_BookOlive':  ('#6E7746', 0.20, 'NEW: cloth book covers'),
    'CF_BookMustard': ('#C4962F', 0.20, 'NEW: cloth book covers'),
    'CF_Pages':      ('#EDE6D3', 0.10, 'NEW: the books\' page edges, seen from above'),
}


def M(name):
    hexstr, smooth, _ = EXISTING.get(name) or CF_MATERIALS[name]
    return fb.material(name, hexstr, rough=max(0.05, 1.0 - smooth), metal=0.0)


class Piece(cp.Piece):
    """A prop whose parts may carry two materials by face direction."""

    def add_top(self, part_name, src_bm, mat_side, mat_top, up=0.7):
        """Faces looking up (normal z over `up`) get mat_top (a book's pages), the rest mat_side (its cover)."""
        bmesh.ops.recalc_face_normals(src_bm, faces=src_bm.faces[:])
        dst = self.bm
        vmap = {v: dst.verts.new(v.co) for v in src_bm.verts}
        faces = []
        for f in src_bm.faces:
            top = f.normal.z > up
            try:
                nf = dst.faces.new([vmap[v] for v in f.verts])
            except ValueError:
                continue
            nf.material_index = self.slot(mat_top if top else mat_side)
            nf.smooth = False
            faces.append(nf)
        src_bm.free()
        self.parts.append((part_name, faces))
        return faces

    def add_radial(self, part_name, src_bm, mat_out, mat_in):
        """Faces facing away from the Z axis get mat_out (a shade's linen), facing in mat_in (its lit inside)."""
        bmesh.ops.recalc_face_normals(src_bm, faces=src_bm.faces[:])
        dst = self.bm
        vmap = {v: dst.verts.new(v.co) for v in src_bm.verts}
        faces = []
        for f in src_bm.faces:
            c = f.calc_center_median()
            radial = Vector((c.x, c.y, 0.0))
            outward = radial.length < 1e-6 or f.normal.dot(radial.normalized()) >= -0.05
            try:
                nf = dst.faces.new([vmap[v] for v in f.verts])
            except ValueError:
                continue
            nf.material_index = self.slot(mat_out if outward else mat_in)
            nf.smooth = False
            faces.append(nf)
        src_bm.free()
        self.parts.append((part_name, faces))
        return faces


# ============================================================================= the rug

RUG_W, RUG_D, RUG_H = 2.00, 1.40, 0.012   # across, deep, with its fringe (the rules' box)


def rug():
    """
    A flatweave 1.92 x 1.40 body with 4 cm of fringe on each short end (2.00 in all), after the 140 x 200 cm flatwoven wool
    rugs (a kilim's layout simplified: a field, a border, three lozenges). 8 mm of weave with a 2 mm chamfer round its top; the
    border band and the lozenges stand 1 mm proud (no two faces in one plane); the fringe lies on the floor, 4 mm thick.
    """
    p = Piece('CK_Rug')
    field, oat, ink = M('CF_RugRust'), M('CF_RugOat'), M('CF_RugInk')
    body_w, t = RUG_W - 0.08, 0.008
    p.add('weave', fb.rbox(-body_w / 2, body_w / 2, -RUG_D / 2, RUG_D / 2, 0.0, t, bevel=0.002), field)
    # The border: an oat band 8 cm wide, 7 cm in from the edge; a charcoal line 2 cm wide inside it.
    def ring(inset, width, mat, z1):
        x0, x1 = -body_w / 2 + inset, body_w / 2 - inset
        y0, y1 = -RUG_D / 2 + inset, RUG_D / 2 - inset
        for (a0, a1, b0, b1) in ((x0, x1, y0, y0 + width), (x0, x1, y1 - width, y1),
                                 (x0, x0 + width, y0 + width, y1 - width), (x1 - width, x1, y0 + width, y1 - width)):
            p.add('border', fb.zbox(a0, a1, b0, b1, t - 0.0005, z1), mat)
    ring(0.07, 0.08, oat, t + 0.001)
    ring(0.17, 0.02, ink, t + 0.001)
    # Three lozenges down the middle (along the long side, x): oat with a charcoal heart.
    for cx in (-0.50, 0.0, 0.50):
        for (hw, hd, mat, z1) in ((0.20, 0.30, oat, t + 0.001), (0.07, 0.11, ink, t + 0.0015)):
            bm = bmesh.new()
            ring_pts = [(cx - hw, 0.0), (cx, -hd), (cx + hw, 0.0), (cx, hd)]
            lo = [bm.verts.new((x, y, t - 0.0005)) for x, y in ring_pts]
            hi = [bm.verts.new((x, y, z1)) for x, y in ring_pts]
            bm.faces.new(list(reversed(lo)))
            bm.faces.new(hi)
            for i in range(4):
                j = (i + 1) % 4
                bm.faces.new([lo[i], lo[j], hi[j], hi[i]])
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
            p.add('lozenge', bm, mat)
    # The fringe: oat tassels every 4.5 cm on both short ends, lying on the floor, overlapping the weave 5 mm.
    n = int((RUG_D - 0.06) / 0.045) + 1
    for side in (-1, 1):
        x_in = side * (body_w / 2 - 0.005)
        x_out = side * (RUG_W / 2)
        for k in range(n):
            y = -RUG_D / 2 + 0.03 + k * 0.045
            if abs(y) > RUG_D / 2 - 0.02:
                continue
            p.add('fringe', fb.zbox(min(x_in, x_out), max(x_in, x_out), y - 0.006, y + 0.006, 0.0, 0.004), oat)
    return p


# ============================================================================= the plant stand

STAND_W, STAND_D, STAND_SOLID = 0.72, 0.38, 0.96


def snake_plant(p, cx, cy, z):
    """Dracaena trifasciata: five stiff upright blades, the tall ones leaning out a little, dark green."""
    rnd = random.Random(31)
    outline = [(0.0, 0.010), (0.15, 0.016), (0.55, 0.019), (0.85, 0.013), (0.97, 0.004)]
    for k in range(5):
        az = math.radians(k * 72 + rnd.uniform(-10, 10))
        out = Vector((math.cos(az), math.sin(az), 0))
        L = rnd.uniform(0.22, 0.30)
        d = (Vector((0, 0, 1)) + out * rnd.uniform(0.10, 0.22)).normalized()
        base = Vector((cx, cy, z - 0.01)) + out * 0.012
        bm = cp.blade(base, d, out, L, [(t, hw) for t, hw in outline], fold=0.05, thick=0.004, arch=0.0, droop=0.0, end='tip',
                      roll=rnd.uniform(-20, 20))
        p.add_tagged('snake plant', bm, M('CF_LeafDark'), M('DC_Leaf'))


def pothos(p, cx, cy, z, edge_y):
    """A pothos (Epipremnum): a crown of heart leaves and two vines that trail over the shelf's front edge (-y)."""
    rnd = random.Random(17)
    for k in range(6):
        az = math.radians(k * 60 + rnd.uniform(-12, 12))
        out = Vector((math.cos(az), math.sin(az), 0))
        d, up = cp.leaf_frame(out, rnd.uniform(20, 45))
        base = Vector((cx, cy, z)) + out * 0.02
        p.add_tagged('pothos', cp.heart_leaf(base, d, up, rnd.uniform(0.055, 0.075), rnd.uniform(0.045, 0.06), droop=0.01),
                     M('DC_Leaf'), M('CF_LeafLight'))
    for side in (-1, 1):
        vine = [(cx + side * 0.03, cy, z), (cx + side * 0.06, edge_y + 0.01, z + 0.01), (cx + side * 0.08, edge_y - 0.012, z - 0.04),
                (cx + side * 0.09, edge_y - 0.016, z - 0.11)]
        p.add('vine', cp.sweep_var(vine, [0.0035, 0.003, 0.0028, 0.0025], sides=5), M('DC_Leaf'))
        for k in range(3):
            at, tan = cp.polyline_at(vine, cp.polyline_len(vine) * (0.35 + 0.22 * k))
            out = Vector((side * 0.6, -1.0, 0)).normalized()
            d, up = cp.leaf_frame(out, -25 + 10 * k)
            p.add_tagged('pothos', cp.heart_leaf(at, d, up, 0.06, 0.05, droop=0.008), M('DC_Leaf'), M('CF_LeafLight'))


def pilea(p, cx, cy, z):
    """Pilea peperomioides: round coin leaves held out on thin stems from a short stem."""
    rnd = random.Random(23)
    p.add('stem', cp.sweep_var([(cx, cy, z - 0.01), (cx, cy, z + 0.07)], [0.006, 0.005], sides=5), M('DC_Leaf'))
    for k in range(7):
        az = math.radians(k * 51.4 + rnd.uniform(-8, 8))
        out = Vector((math.cos(az), math.sin(az), 0))
        h = z + 0.03 + 0.012 * k
        tip = Vector((cx, cy, h)) + out * 0.09 + Vector((0, 0, 0.04))
        p.add('petiole', cp.sweep_var([(cx, cy, h), tuple(tip)], [0.0025, 0.002], sides=4), M('DC_Leaf'))
        r = rnd.uniform(0.032, 0.042)
        disc = fb.cylinder(tuple(tip + out * (r * 0.8) + Vector((0, 0, 0.002))), r, 0.004, sides=10, rot=(rnd.uniform(-20, 20), 0, 0))
        p.add('pilea leaf', disc, M('CF_LeafLight') if k % 3 == 0 else M('DC_Leaf'))


def plant_stand():
    """
    A stepped plant stand 0.72 x 0.38 (after the three-tier ladder plant stands sold for café windows): three chestnut shelves
    rising to the back (tops 0.32, 0.58, 0.84), each of two 6 cm slats on a rail at each end; each side a ladder of four posts
    (0.32, 0.58, 0.84, 0.84 tall) with a stretcher at the foot. A terracotta pot with a snake plant at the front, a cream pot
    with a pothos draping over its shelf's edge in the middle, a terracotta pot with a pilea at the back. Everything solid stays
    inside 0.72 x 0.38 and under 0.96 (the back pot's rim); leaves above it aren't solid.
    """
    p = Piece('CK_PlantStand')
    wood = M('CC_Wood_Counter')
    half, deep = STAND_W / 2, STAND_D / 2
    post, rail = 0.03, 0.024
    shelves = ((-deep, -0.06, 0.32), (-0.06, 0.07, 0.58), (0.07, deep, 0.84))   # (front y, back y, top) of each shelf
    posts = ((-deep + post / 2, 0.32), (-0.06, 0.58), (0.07, 0.84), (deep - post / 2, 0.84))
    for sx in (-1, 1):
        x0, x1 = (half - post, half) if sx > 0 else (-half, -half + post)
        for y, h in posts:
            p.add('post', fb.rbox(x0, x1, max(-deep, y - post / 2), min(deep, y + post / 2), 0.0, h - 0.002, bevel=0.003), wood)
        for y0, y1, top in shelves:
            p.add('rail', fb.rbox(x0, x1, y0, y1, top - 0.026 - rail, top - 0.026, bevel=0.002), wood)
        p.add('stretcher', fb.rbox(x0, x1, -deep, deep, 0.05, 0.05 + rail, bevel=0.002), wood)
    for y0, y1, top in shelves:
        mid, w = (y0 + y1) / 2, (y1 - y0 - 0.006) / 2
        for c in (mid - w / 2 - 0.003, mid + w / 2 + 0.003):
            p.add('slat', fb.rbox(-half + 0.001, half - 0.001, c - w / 2, c + w / 2, top - 0.026, top, bevel=0.003), wood)
    centres = [(y0 + y1) / 2 for y0, y1, _ in shelves]
    soil, _ = cp.pot_terracotta(p, 0.13, 0.12, saucer=False, sides=14, z0=shelves[0][2])
    snake_plant(p, 0.0, centres[0], soil)
    soil, _ = cp.pot_cream(p, 0.12, 0.11, sides=14, z0=shelves[1][2])
    pothos(p, 0.0, centres[1], soil, shelves[1][0])
    soil, _ = cp.pot_terracotta(p, 0.11, 0.10, saucer=False, sides=14, z0=shelves[2][2])
    pilea(p, 0.0, centres[2], soil)
    return p


# ============================================================================= the floor lamp

LAMP_R, LAMP_H = 0.21, 1.56


def floor_lamp():
    """
    A drum-shade floor lamp 1.56 m (after the classic linen-drum standing lamps: a 30 cm weighted base, a 22 mm pole, a 40 cm
    drum at eye height so the light falls on a table beside it): a dark-steel base 28 mm with a chamfer, a brass collar, the
    pole, a push switch on its front at 0.92 (how it works), a harp from the pole's top to a finial over the shade, three
    spokes to the shade's top ring, a bulb, and an open drum 0.40 at the bottom, 0.35 at the top, 0.28 tall: linen outside,
    the lit warm cream inside, so from above it reads as a lamp, not a pot.
    """
    p = Piece('CK_FloorLamp')
    steel, brass, linen, glow = M('DC_SteelDark'), M('T2_Brass'), M('CF_ShadeLinen'), M('CF_ShadeGlow')
    p.add('base', cp.spin([(0.0, 0.0), (0.146, 0.0), (0.150, 0.006), (0.150, 0.020), (0.138, 0.028), (0.0, 0.028)], sides=24), steel)
    p.add('collar', cp.spin([(0.0, 0.026), (0.024, 0.026), (0.024, 0.052), (0.016, 0.060), (0.0, 0.060)], sides=12), brass)
    pole_top = 1.300
    p.add('pole', fb.cylinder((0, 0, (0.055 + pole_top) / 2), 0.011, pole_top - 0.055, sides=10), brass)
    p.add('switch', fb.cylinder((0, -0.020, 0.92), 0.008, 0.022, sides=8, rot=(90, 0, 0)), steel)
    p.add('switch housing', fb.cylinder((0, -0.004, 0.92), 0.016, 0.034, sides=10), steel)
    # The shade: an open drum, its wall 4 mm, linen outside, the lit cream inside.
    z0, z1, r0, r1, wall = 1.255, 1.535, 0.200, 0.175, 0.004
    outer = [(r0, z0), (r0 + (r1 - r0) * 0.5, (z0 + z1) / 2), (r1, z1)]
    inner = [(r - wall, z) for r, z in outer]
    p.add_radial('shade', cp.lathe_shell(outer, inner, sides=24), linen, glow)
    # The harp and the bulb: from the pole's top to the finial over the shade's top; spokes out to its top ring.
    p.add('socket', fb.cylinder((0, 0, pole_top + 0.03), 0.018, 0.06, sides=10), brass)
    p.add('bulb', fb.ellipsoid((0, 0, pole_top + 0.10), (0.032, 0.032, 0.045), u=10, v=7), glow)
    for k in range(3):
        a = math.radians(90 + k * 120)
        rim = (math.cos(a) * (r1 - wall * 0.5), math.sin(a) * (r1 - wall * 0.5), z1 - 0.006)
        p.add('spoke', fb.strut(rim, (0, 0, z1 - 0.004), 0.0025, 0.0025, sides=5), brass)
    for side in (-1, 1):
        p.add('harp', fb.strut((side * 0.004, 0, z1 + 0.002), (side * 0.032, 0, pole_top + 0.045), 0.0028, 0.0028, sides=5), brass)
    p.add('finial', fb.ellipsoid((0, 0, LAMP_H - 0.012), (0.012, 0.012, 0.012), u=8, v=6), brass)
    return p


# ============================================================================= the bookshelf

SHELF_W, SHELF_D, SHELF_FRAME = 0.80, 0.32, 0.92


def bookshelf():
    """
    A low open bookcase 0.80 x 0.32 x 0.92 (after the open-backed 80 cm bookcases used as room dividers): chestnut sides 18 mm,
    a 24 mm top over them, a plinth set back 2 cm, three shelves; books stand on each in the café's muted cloth colours (a few
    leaning, a short stack lying down on the middle shelf), their page edges cream from above; a small cream pot with a trailing
    plant on top. Open-backed: it stands free, and reads from either side.
    """
    p = Piece('CK_Bookshelf')
    wood = M('CC_Wood_Counter')
    half, d = SHELF_W / 2, SHELF_D / 2
    side, top_t, shelf_t = 0.018, 0.024, 0.018
    for sx in (-1, 1):
        x0, x1 = (half - side, half) if sx > 0 else (-half, -half + side)
        p.add('side', fb.rbox(x0, x1, -d + 0.004, d - 0.004, 0.0, SHELF_FRAME - top_t + 0.002, bevel=0.002), wood)
    p.add('top', fb.rbox(-half, half, -d, d, SHELF_FRAME - top_t, SHELF_FRAME, bevel=0.003), wood)
    p.add('plinth', fb.rbox(-half + side - 0.002, half - side + 0.002, -d + 0.024, d - 0.024, 0.0, 0.062, bevel=0.002), wood)
    floors = (0.060, 0.350, 0.630)            # each shelf's underside
    for z in floors:
        p.add('shelf', fb.rbox(-half + side - 0.002, half - side + 0.002, -d + 0.006, d - 0.006, z, z + shelf_t, bevel=0.002), wood)
    covers = [M('CF_BookRust'), M('CF_BookSlate'), M('CF_BookOlive'), M('CF_BookMustard'), M('CF_BookSlate'), M('CF_BookRust')]
    pages = M('CF_Pages')
    rnd = random.Random(8)
    clear = (floors[1] - floors[0] - shelf_t, floors[2] - floors[1] - shelf_t, SHELF_FRAME - top_t - floors[2] - shelf_t)
    for level, z in enumerate(floors):
        x = -half + side + 0.012
        x_end = half - side - 0.012
        k = 0
        while x < x_end - 0.03:
            # A short lying stack on the middle shelf, two thirds of the way along.
            if level == 1 and k == 7:
                for j in range(3):
                    w = 0.17 - 0.012 * j
                    p.add_top('lying book', fb.rbox(x, x + w, -0.105, 0.105 - 0.01 * j, z + shelf_t + j * 0.034 - 0.001,
                                                    z + shelf_t + (j + 1) * 0.034 - 0.0015, bevel=0.002), covers[(j + 2) % len(covers)], pages)
                x += 0.17 + 0.014
                k += 1
                continue
            thick = rnd.uniform(0.022, 0.042)
            if x + thick > x_end:
                break
            h = min(clear[level] - 0.03, rnd.uniform(0.17, 0.26))
            deep = rnd.uniform(0.17, 0.22)
            lean = 0.0
            # Now and then a gap, and the book after it leaning on its neighbour (books stand like that).
            if k > 0 and rnd.random() < 0.16 and x + thick + 0.06 < x_end:
                x += 0.045
                lean = -12.0
            bm = fb.rbox(-thick / 2, thick / 2, -deep / 2, deep / 2, 0.0, h, bevel=0.0015)
            if lean:
                fb.turn(bm, lean, axis='Y', pivot=(thick / 2, 0, 0))
            fb.move(bm, (x + thick / 2, rnd.uniform(-0.015, 0.015), z + shelf_t - 0.001))
            p.add_top('book', bm, covers[rnd.randrange(len(covers))], pages)
            x += thick + (0.001 if not lean else 0.012)
            k += 1
    # On top: a small cream pot with a trailing plant (its foliage isn't solid: the collider stops at the pot's rim).
    soil, _ = cp.pot_cream(p, 0.11, 0.095, sides=12, z0=SHELF_FRAME - 0.001)
    rnd2 = random.Random(5)
    for k in range(6):
        az = math.radians(k * 60 + rnd2.uniform(-15, 15))
        out = Vector((math.cos(az), math.sin(az), 0))
        dd, up = cp.leaf_frame(out, rnd2.uniform(-10, 35))
        base = Vector((0.0, 0.0, soil)) + out * 0.02
        p.add_tagged('leaf', cp.heart_leaf(base, dd, up, rnd2.uniform(0.05, 0.065), rnd2.uniform(0.04, 0.05), droop=0.012),
                     M('DC_Leaf'), M('CF_LeafLight'))
    return p


# ============================================================================= the list

PIECES = [
    # (builder, group, what it is, its rules' box (Unity: across, up, deep), origin, collider)
    (rug, 'Decor', 'flatweave rug 2.00 x 1.40 with its fringe, 12 mm: rust field, oat border, three lozenges', (RUG_W, RUG_H, RUG_D),
     'bottom centre', 'a box 2.00 x 0.012 x 1.40 (flat: walked over)'),
    (plant_stand, 'Decor', 'stepped plant stand 0.72 x 0.38: three chestnut shelves, a snake plant, a pothos, a pilea', (STAND_W, STAND_SOLID, STAND_D),
     'bottom centre', 'a box 0.72 x 0.96 x 0.38 (to the back pot\'s rim; foliage none)'),
    (floor_lamp, 'Decor', 'drum-shade floor lamp 1.56 m: steel base, brass pole and switch, open linen drum lit inside', (2 * LAMP_R, LAMP_H, 2 * LAMP_R),
     'bottom centre of the base', 'a capsule r 0.21, h 1.56 (the shade\'s round)'),
    (bookshelf, 'Decor', 'low open bookcase 0.80 x 0.32 x 0.92, chestnut, three shelves of books, a small plant on top', (SHELF_W, 1.05, SHELF_D),
     'bottom centre', 'a box 0.80 x 1.05 x 0.32 (to the pot\'s rim; foliage none)'),
]

REFERENCES = {
    'CK_Rug': ['https://www.ikea.com/us/en/p/tiphede-rug-flatwoven-natural-black-50457133/ (flatwoven 140 x 200 cm)'],
    'CK_PlantStand': ['three-tier wooden ladder plant stands, about 70 x 35 x 90 cm'],
    'CK_FloorLamp': ['linen drum-shade floor lamps: 150-160 cm, 30 cm weighted base, 38-45 cm drum'],
    'CK_Bookshelf': ['open-backed 80 cm bookcases used as room dividers (about 80 x 30 x 90 cm)'],
}


def build_all():
    """Every piece, finished and audited: [{object, group, what, box, origin, collider, islands, floating, tris, size, min, max, materials}]."""
    out = []
    for builder, group, what, box, origin, collider in PIECES:
        prop = builder()
        ob = prop.finish()
        n, floating = fb.audit(ob)
        st = fb.stats(ob)
        out.append({'object': ob, 'group': group, 'what': what, 'box': box, 'origin': origin, 'collider': collider,
                    'islands': n, 'floating': floating, 'turned': prop.turned, **st})
    return out
