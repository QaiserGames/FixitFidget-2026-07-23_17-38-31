"""
The shut shop (14 Nov 2026; storyboard 1, step 2): what stands on the corner shop while it isn't Ace's yet.

Storyboard 1, frame 1: across the street from the cart is the shop Ace wants, shut: "Papered glass, FOR LEASE on the
door, and an older name painted out on the sign." Frame 9: "Dusk. The paper comes off the glass and his name goes up."
The spine's first cut drew that with flat sheets and boxes (CartChapter.BuildTheShutShop). This is the modelled set.

BUILT TO THE REAL BUILDING, in the scene's own world metres. It was measured on 14 Nov (Fixit Fidget > Cart > Shop 0;
Logs/ShutShop/survey-2026-11-14_203045: elevations at 120 px a metre and every renderer on the outside faces):
  the front     its glass at z -0.148..-0.142, panes x 1.28..2.76, 2.84..4.33, 4.47..5.86, 5.94..7.33 either side of the
                door, glass 0.92..2.59 and a transom light 2.69..3.01 over each, a 4 cm open slot under the glass
  the door      a clear opening x -1.04..1.04 up to 2.56 between oak jambs (to 1.15) under an oak head (to 2.67) and a
                sage band (to 3.10); the game's own entrance stands open and is one merged mesh, so it is put away while
                the shop is shut and this set brings the same doorway with its leaves closed
  the west      glass at x -7.55..-7.54, six panes of 2.0 m from z 0.07 to 12.62
  the east      glass at x 7.51..7.53, 0.86..2.88 up, between dark posts and three plaster piers
  the top       walls to 3.20, a ceiling plane at 3.20, three skylight wells on the middle line (z 3.5, 6.5, 9.5) to 3.65;
                no roof is drawn (the café is looked into from above), so the shut shop brings one

ONE MODEL, SS_ShutShop.fbx: the doorway's frame is the root, at the world's origin, and everything else is a child that
keeps its own place, so the game can take each away by name:
  Leaf_W, Leaf_E          the shut leaves, each hinged at its jamb (its origin is the hinge)
  Chain                   a chain through the two pulls, and its padlock
  LeaseBoard              FOR LEASE, a 24 x 36 in board taped over the east leaf's papered glass
  Paper_F1..8, _D1..2, _W1..6, _E1..8   the paper over each pane's glass, inside the frames: front (west to east), the two door leaves, the west
                          side (north to south), the east side (south to north); each with the dark behind it
  Doorstep                the post nobody has picked up
  Roof                    the deck, its edge, three skylights' kerbs, a hatch, two vents, a cowl and a condenser
  Skylight_Day_1..3 / Skylight_Lit_1..3   each skylight's glass, by day and lit from inside (show one of the two)
and SS_FasciaGhost.fbx, the board over the door as the last owner left it (CK_Fascia's own shape, so it stands exactly
where ACE'S CAFÉ will: same place, same turn, same 0.761 scale).

The house way (fixit_blender.py): 1 unit = 1 m, Z up, flat shading, one-segment bevels, junctions from boundaries with
2-4 mm overlaps, no two faces in one plane, the audit. Unity (x, y, z) = Blender (-x, z, -y): every number below is a
Unity world number, turned by U() and ubox().

  python Tools/Blender/export_shut_shop.py export | review <folder>
"""
import math
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402  (first: bmesh and mathutils come with it)
import bmesh  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import fixit_blender as fb  # noqa: E402
from cafe_signs import SignProp, link  # noqa: E402

TEX = 'Assets/Art/Textures/ShutShop/'

# name: (sRGB hex, Unity smoothness, texture or None, emission or None, the project's own?)
MATERIALS = {
    # the project's own: the café's palette (Cafe palette.asset) and the kits'
    'InteriorOak': ('#987146', 0.19, None, None, True),         # the doorway's oak (the palette's, with its veneer grain)
    'InteriorSage': ('#42614C', 0.19, None, None, True),        # the front's joinery
    'InteriorBrass': ('#A67A3D', 0.46, None, None, True),       # the pulls
    'InteriorCream': ('#DECCA6', 0.19, None, None, True),       # the leaves' bead, the roof's coping
    'InteriorGlass': ('#B2D6C9', 0.63, None, None, True),       # the leaves' glass (see-through in Unity)
    'DC_Sticker_Green': ('#2E7D5B', 0.45, None, None, True),    # the fascia's board
    'DC_Steel': ('#93908A', 0.50, None, None, True),            # the chain, the padlock's shackle
    'DC_SteelDark': ('#4E4B47', 0.50, None, None, True),        # the skylights' bars, the fan
    'T2_Brass': ('#B8933F', 0.60, None, None, True),            # the padlock
    'LI_RadioRed': ('#8E2F2A', 0.35, None, None, True),         # a rubber band
    # new
    'SS_Kraft_A': ('#C79F6C', 0.06, None, None, False),         # brown paper, three rolls' worth of tone
    'SS_Kraft_B': ('#B38858', 0.06, None, None, False),
    'SS_Kraft_C': ('#D8B886', 0.06, None, None, False),
    'SS_Tape': ('#EFE6CC', 0.22, None, None, False),            # masking tape
    'SS_Backing': ('#2A2622', 0.03, None, None, False),         # the dark of an unlit room behind the paper
    'SS_Mail': ('#EEE9DC', 0.10, None, None, False),            # envelopes
    'SS_Newsprint': ('#D5CFBF', 0.05, None, None, False),       # rolled papers
    'SS_RoofFelt': ('#77736B', 0.08, None, None, False),        # mineral felt, a warm dark grey
    'SS_RoofSeam': ('#5E5A54', 0.08, None, None, False),        # its laps
    'SS_RoofPatch': ('#8A857C', 0.10, None, None, False),       # a newer sheet where it was mended
    'SS_RoofMetal': ('#B4AFA5', 0.35, None, None, False),       # galvanised: the hatch, the vents, the condenser
    'SS_SkylightGlass': ('#9DB8C4', 0.85, None, None, False),   # a skylight by day: the sky in it
    'SS_SkylightGlow': ('#B8935E', 0.20, None, '#D89A4A', False),   # the same glass with the café's lamps on under it: amber, not white
    'SS_BoardEdge': ('#E7E3DA', 0.25, None, None, False),       # the lease board's plastic
    'SS_LeaseBoard': ('#F4F1EA', 0.25, TEX + 'SS_LeaseBoard.png', None, False),
    'SS_FasciaGhost': ('#3B7D61', 0.22, TEX + 'SS_FasciaGhost.png', None, False),
}


def M(name):
    hexstr, smooth, _, _, _ = MATERIALS[name]
    return fb.material(name, hexstr, rough=max(0.05, 1.0 - smooth), metal=0.0)


# ----------------------------------------------------------------------------------------------- the frame of reference
def U(x, y, z):
    """A Unity world point, in Blender."""
    return Vector((-x, -z, y))


def ubox(x0, x1, y0, y1, z0, z1, bevel=0.0):
    """A box from its Unity world bounds (x east, y up, z north)."""
    return fb.rbox(-x1, -x0, -z1, -z0, y0, y1, bevel=bevel)


def ucyl(x, z, y0, y1, r, sides=8, r_top=None):
    """An upright cylinder from its Unity place and its bottom and top."""
    return fb.cylinder((-x, -z, (y0 + y1) / 2), r, y1 - y0, sides=sides, radius_top=r_top)


def ubar(points, r, sides=8, over=0.004):
    """Round bar through Unity points: one strut a leg, each run a little past its ends so the bends close."""
    out = []
    for a, b in zip(points, points[1:]):
        pa, pb = U(*a), U(*b)
        d = (pb - pa).normalized() * over
        out.append(fb.strut(tuple(pb + d), tuple(pa - d), r, r, sides=sides))
    return out


class Piece(SignProp):
    """
    A SignProp (lettered faces get their picture) that also knows which wooden members lie across: the oak veneer's
    grain runs up the texture, which the house's box UVs give an upright member for nothing; a rail, a head or a
    threshold gets its UVs turned a quarter so its grain runs along it. Nothing here stands on a floor of its own.
    """

    def __init__(self, name):
        super().__init__(name, floor=False)
        self.across = []

    def add_across(self, part_name, src_bm, mat):
        faces = self.add(part_name, src_bm, mat)
        self.across.append(faces)
        return faces

    def finish(self, collection=None):
        bm = self.bm
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        self.turned = fb.orient_shells(bm)
        bm.normal_update()
        fb.box_uvs(bm)
        uv = bm.loops.layers.uv.verify()
        for faces in self.across:
            for f in faces:
                if f.is_valid:
                    for loop in f.loops:
                        u, v = loop[uv].uv
                        loop[uv].uv = (v, u)
        self.lettered_faces = 0
        for faces, o, Uv, Vv, w, h, back, edge in self.uv_specs:
            reader = Uv.cross(Vv)
            for f in faces:
                if not f.is_valid:
                    continue
                d = f.normal.dot(reader)
                for loop in f.loops:
                    p = loop.vert.co - o
                    if d > 0.9:
                        loop[uv].uv = (p.dot(Uv) / w, p.dot(Vv) / h)
                    elif back and d < -0.9:
                        loop[uv].uv = (1.0 - p.dot(Uv) / w, p.dot(Vv) / h)
                    else:
                        loop[uv].uv = edge
                if d > 0.9 or (back and d < -0.9):
                    self.lettered_faces += 1
        me = bpy.data.meshes.new(self.name)
        bm.to_mesh(me)
        for m in self.mats:
            me.materials.append(m)
        ob = bpy.data.objects.new(self.name, me)
        ob['fixit_shells_turned'] = self.turned
        (collection or bpy.context.scene.collection).objects.link(ob)
        return ob


def child(piece, parent, origin=(0.0, 0.0, 0.0), local=False):
    """
    Finish a piece as a child whose own origin is the Unity point `origin`. A piece built in world numbers is moved so
    that point becomes its origin; local=True is for one already built about its own middle (a pane's paper).
    """
    o = U(*origin)
    if not local and o.length > 0:
        bmesh.ops.translate(piece.bm, verts=piece.bm.verts[:], vec=-o)
        piece.uv_specs = [(faces, org - o, Uv, Vv, w, h, back, edge) for faces, org, Uv, Vv, w, h, back, edge in piece.uv_specs]
    ob = piece.finish()
    ob.location = o
    ob.parent = parent
    return ob


# ----------------------------------------------------------------------------------------------- the numbers, in one place
OPEN = 1.045                    # the doorway's half width between the jambs (measured: clear from -1.04 to 1.04)
JAMB = 1.15                     # the jambs' outer faces (the sage posts begin there)
HEAD = (2.56, 2.67)             # the oak head (measured 2.56 to 2.67)
BAND_TOP = 3.10                 # the sage band over the head (the fascia hangs on it)
FRAME_Z = (-0.262, -0.02)       # the doorway's frame, street face to room face
LEAF_Z = (-0.1625, -0.1175)     # a leaf, 45 mm, on the windows' own plane
LEAF_Y = (0.034, 2.546)
LEAF_GLASS_Y = (0.82, 2.416)    # the open leaves' own: glass from 0.82
LEAF_GLASS_Z = (-0.143, -0.137)
STILE = 0.11
MEET = 0.004                    # each leaf stops this far short of the middle: an 8 mm dark line between them
PULL_X = 0.059                  # the pulls, on the meeting stiles
PULL_OUT = 0.068                # how far a pull's bar stands off the leaf

# The paper hangs on the STREET side of the glass, inside the frames (which stand 7 cm proud of it). The first set hung it
# 14 mm behind the glass, where paper belongs, and it photographed white: by day the café's glass (the palette's
# InteriorGlass) lays a pale veil over whatever is behind it (Logs/ShutShop/photos-2026-11-14_210924, 05 and 10; the first
# cut's kraft sheets read cream in play for the same reason). In front of the glass the paper keeps its colour, and the
# picture is the same: brown paper in every pane, the frames in front of it.
PAPER_PROUD = 0.011             # the paper's plane (a pane's own z = 0), this far on the street side of the glass's street face;
                                # the dark behind it is then 2.5 mm off the glass and the tape's face about on the plane
FRONT_PAPER_Z = -0.148 - PAPER_PROUD
WEST_PAPER_X = -7.55 - PAPER_PROUD
EAST_PAPER_X = 7.53 + PAPER_PROUD
DOOR_PAPER_Z = LEAF_GLASS_Z[0] - PAPER_PROUD

# Each pane's paper: from the middle of one frame member to the middle of the next (the members are solid through the
# paper's plane, so two neighbours' sheets meet inside them and no room shows between).
FRONT_PANES = [(-7.36, -5.90), (-5.90, -4.40), (-4.40, -2.80), (-2.80, -1.24), (1.24, 2.80), (2.80, 4.40), (4.40, 5.90), (5.90, 7.36)]
FRONT_PAPER_Y = (0.85, 3.05)    # behind the sill's top (0.88: the slot under the glass is covered) and into the head (3.01)
FRONT_GLASS = [(-7.32, -5.94), (-5.86, -4.47), (-4.32, -2.84), (-2.76, -1.28), (1.28, 2.76), (2.84, 4.33), (4.47, 5.86), (5.94, 7.33)]
WEST_PANES = [(12.66, 10.575), (10.575, 8.45), (8.45, 6.325), (6.325, 4.195), (4.195, 2.10), (2.10, 0.03)]     # z, north to south
WEST_GLASS = [(12.62, 10.62), (10.53, 8.52), (8.38, 6.37), (6.28, 4.27), (4.12, 2.14), (2.06, 0.07)]
EAST_PANES = [(0.04, 2.60), (2.60, 4.30), (4.30, 5.10), (5.10, 6.90), (6.90, 9.10), (9.10, 12.20), (12.20, 15.20), (15.20, 17.96)]   # z, south to north
EAST_GLASS = [(0.08, 2.52), (2.68, 4.22), (4.38, 5.02), (5.18, 6.82), (6.98, 9.02), (9.18, 12.12), (12.28, 15.12), (15.28, 16.45)]
EAST_PAPER_Y = (0.80, 2.93)     # its glass is 0.86 to 2.88
GLASS_Y = (0.92, 3.01)          # front and west: what shows of a pane, sill to head (the transom bar crosses at 2.59..2.69)

BOARD = (0.610, 0.914)          # FOR LEASE: 24 x 36 in, upright (the commercial size)
BOARD_AT = (0.5225, 1.62)       # its middle: the east leaf's glass, at eye height

ROOF_DECK = 3.26                # the deck's top (the ceiling plane is at 3.20)
ROOF_X = (-7.69, 7.66)          # 2 cm past the walls' outer faces (-7.67 and 7.64)
ROOF_Z = (-0.29, 18.26)         # and past the front (-0.27) and the back (18.24)
SKYLIGHTS = (3.5, 6.5, 9.5)     # z of the three wells on the middle line (each 1.34 square, to 3.65)
KERB = 0.80                     # a skylight kerb's half size
KERB_TOP = 3.68


# ----------------------------------------------------------------------------------------------- the doorway
def doorway():
    """The root: the oak jambs, head and threshold, and the sage band over them (the open entrance's own, put away with it)."""
    p = Piece('SS_ShutShop')
    oak, sage = M('InteriorOak'), M('InteriorSage')
    z0, z1 = FRAME_Z
    for s in (-1, 1):
        x0, x1 = (-JAMB, -OPEN) if s < 0 else (OPEN, JAMB)
        p.add('jamb', ubox(x0, x1, 0.0, HEAD[0] + 0.003, z0, z1, bevel=0.006), oak)
    p.add_across('head', ubox(-JAMB, JAMB, HEAD[0], HEAD[1], z0 - 0.004, z1, bevel=0.006), oak)
    p.add_across('threshold', ubox(-OPEN - 0.003, OPEN + 0.003, 0.0, 0.03, z0 + 0.012, z1 - 0.012, bevel=0.004), oak)
    p.add('band', ubox(-JAMB, JAMB, HEAD[1] - 0.003, BAND_TOP, -0.20, -0.05), sage)
    # a stop bead the leaves shut against, round the opening's room side
    for s in (-1, 1):
        x0, x1 = (-OPEN - 0.002, -OPEN + 0.022) if s < 0 else (OPEN - 0.022, OPEN + 0.002)
        p.add('stop', ubox(x0, x1, 0.028, HEAD[0] + 0.002, LEAF_Z[1] + 0.002, LEAF_Z[1] + 0.024), oak)
    p.add_across('stop', ubox(-OPEN + 0.020, OPEN - 0.020, HEAD[0] - 0.022, HEAD[0] + 0.002, LEAF_Z[1] + 0.002, LEAF_Z[1] + 0.024), oak)
    return p


def leaf(side):
    """A shut leaf (-1 the west, +1 the east), built to the open ones: oak stiles and rails, glass over a beaded panel, a brass pull."""
    p = Piece('Leaf_W' if side < 0 else 'Leaf_E')
    oak, cream, glass, brass = M('InteriorOak'), M('InteriorCream'), M('InteriorGlass'), M('InteriorBrass')

    def X(a, b):                # a..b out from the middle, on this leaf's side
        return (-b, -a) if side < 0 else (a, b)

    zf, zb = LEAF_Z
    y0, y1 = LEAF_Y
    width = OPEN - 0.004        # the hinge edge: 4 mm of air at the jamb
    m0, m1 = MEET, MEET + STILE
    h0, h1 = width - STILE, width
    p.add('meeting stile', ubox(*X(m0, m1), y0, y1, zf, zb, bevel=0.004), oak)
    p.add('hinge stile', ubox(*X(h0, h1), y0, y1, zf, zb, bevel=0.004), oak)
    inner = X(m1 - 0.003, h0 + 0.003)
    p.add_across('top rail', ubox(*inner, LEAF_GLASS_Y[1] - 0.002, y1 - 0.002, zf + 0.002, zb - 0.002), oak)
    p.add_across('lock rail', ubox(*inner, 0.66, LEAF_GLASS_Y[0] + 0.002, zf + 0.002, zb - 0.002), oak)
    p.add_across('bottom rail', ubox(*inner, y0 + 0.002, 0.17, zf + 0.002, zb - 0.002), oak)
    p.add('panel', ubox(*inner, 0.168, 0.662, zf + 0.0125, zb - 0.0125), oak)
    bx0, bx1 = X(m1 + 0.05, h0 - 0.05)
    by0, by1, t, zc = 0.22, 0.61, 0.012, zf + 0.0125
    for a, b, c, d in ((bx0, bx1, by0, by0 + t), (bx0, bx1, by1 - t, by1), (bx0, bx0 + t, by0 + t - 0.002, by1 - t + 0.002),
                       (bx1 - t, bx1, by0 + t - 0.002, by1 - t + 0.002)):
        p.add('bead', ubox(a, b, c, d, zc - 0.004, zc + 0.002), cream)
    p.add('glass', ubox(*inner, LEAF_GLASS_Y[0] - 0.002, LEAF_GLASS_Y[1] + 0.002, *LEAF_GLASS_Z), glass)
    # the pull: a C of round brass bar standing off the meeting stile, two roses where it lands
    px = side * PULL_X
    c = [(px, 1.000, zf + 0.004), (px, 1.040, zf - 0.050), (px, 1.180, zf - PULL_OUT), (px, 1.320, zf - 0.050), (px, 1.360, zf + 0.004)]
    for bar in ubar(c, 0.011, sides=8):
        p.add('pull', bar, brass)
    for y in (1.000, 1.360):
        p.add('rose', fb.cylinder(tuple(U(px, y, zf - 0.002)), 0.021, 0.006, sides=10, rot=(90, 0, 0)), brass)
    return p


def chain():
    """A chain looped through both pulls and padlocked: the links follow a stadium round the two bars, sagging at the front."""
    p = Piece('Chain')
    steel, brass, dark = M('DC_Steel'), M('T2_Brass'), M('DC_SteelDark')
    zbar = LEAF_Z[0] - PULL_OUT              # the bars' line at the loop's height
    rr = 0.023                               # the loop's radius round a bar
    pts = []
    n = 12
    for i in range(n + 1):                   # round the east bar, the door side to the street side
        a = math.pi / 2 - math.pi * i / n
        pts.append((PULL_X + rr * math.cos(a), zbar + rr * math.sin(a)))
    for i in range(1, 8):                    # the front run, east to west
        pts.append((PULL_X - 2 * PULL_X * i / 8, zbar - rr))
    for i in range(n + 1):                   # round the west bar, the street side to the door side
        a = -math.pi / 2 - math.pi * i / n
        pts.append((-PULL_X + rr * math.cos(a), zbar + rr * math.sin(a)))
    for i in range(1, 8):                    # the back run, west to east
        pts.append((-PULL_X + 2 * PULL_X * i / 8, zbar + rr))
    pts.append(pts[0])
    # height: 1.195 at the back, sagging to 1.172 in the middle of the front run
    path = []
    for x, z in pts:
        front = max(0.0, min(1.0, (zbar - z) / rr))                       # 0 at the bars' line and behind, 1 on the street side
        sag = front * (0.010 + 0.013 * math.cos(min(1.0, abs(x) / PULL_X) * math.pi / 2))
        path.append(U(x, 1.195 - sag, z))
    # resample at one link's pitch
    length, width, wire = 0.044, 0.027, 0.0065
    pitch = length - 2 * wire + 0.001
    seg = [(path[i + 1] - path[i]).length for i in range(len(path) - 1)]
    total = sum(seg)
    count = max(6, int(round(total / pitch)))
    count += count % 2                       # an even number, so the quarter turns close the loop
    for k in range(count):
        d = total * k / count
        i = 0
        while d > seg[i] and i < len(seg) - 1:
            d -= seg[i]
            i += 1
        at = path[i].lerp(path[i + 1], min(1.0, d / seg[i]))
        tangent = (path[i + 1] - path[i]).normalized()
        bm = link(0, 0, 0, length, width, wire)
        roll = Matrix.Rotation(math.radians(90 if k % 2 else 0), 4, 'Z')
        turn = Vector((0, 0, 1)).rotation_difference(tangent).to_matrix().to_4x4()
        bmesh.ops.transform(bm, matrix=Matrix.Translation(at) @ turn @ roll, verts=bm.verts[:])
        p.add('link', bm, steel)
    # the padlock, hung on the front run's middle
    zf = zbar - rr
    p.add('padlock', ubox(-0.025, 0.025, 1.082, 1.126, zf - 0.011, zf + 0.011, bevel=0.004), brass)
    shackle = [(-0.014, 1.122, zf), (-0.014, 1.158, zf), (-0.007, 1.172, zf), (0.007, 1.172, zf), (0.014, 1.158, zf), (0.014, 1.122, zf)]
    for bar in ubar(shackle, 0.0042, sides=6, over=0.002):
        p.add('shackle', bar, steel)
    p.add('keyhole', fb.cylinder(tuple(U(0.0, 1.098, zf - 0.0105)), 0.005, 0.003, sides=8, rot=(90, 0, 0)), dark)
    return p


def lease_board():
    """FOR LEASE: a 24 x 36 in board taped over the east leaf's papered glass."""
    p = Piece('LeaseBoard')
    bw, bh = BOARD
    cx, cy = BOARD_AT
    x0, x1, y0, y1 = cx - bw / 2, cx + bw / 2, cy - bh / 2, cy + bh / 2
    zb = DOOR_PAPER_Z - 0.002                # its back, 2 mm in front of the paper's plane (still inside the leaf's depth)
    p.add('board', ubox(x0, x1, y0, y1, zb - 0.004, zb), M('SS_BoardEdge'))
    fx0, fx1, fy0, fy1 = x0 + 0.003, x1 - 0.003, y0 + 0.003, y1 - 0.003
    p.lettered('face', ubox(fx0, fx1, fy0, fy1, zb - 0.005, zb - 0.0035), M('SS_LeaseBoard'),
               origin=U(fx0, fy0, zb - 0.005), u_axis=(-1, 0, 0), v_axis=(0, 0, 1), w=fx1 - fx0, h=fy1 - fy0, edge=(0.004, 0.5))
    tape = M('SS_Tape')
    for sx, sy, ang in ((-1, -1, 44), (1, -1, -47), (-1, 1, -42), (1, 1, 46)):          # a tab across each corner, onto the glass
        c = U(cx + sx * (bw / 2 - 0.012), cy + sy * (bh / 2 - 0.012), zb - 0.0056)
        p.add('tape', fb.box((0.048, 0.0010, 0.105), tuple(c), rot=(0, ang, 0)), tape)
    return p


def fascia_ghost():
    """The board over the door as it was left: CK_Fascia's own shape (cafe_signs.fascia), its face the last owner's."""
    p = Piece('SS_FasciaGhost')
    W, H = 2.60, 0.55
    green = M('DC_Sticker_Green')
    p.add('board', fb.rbox(-W / 2, W / 2, -0.032, 0, 0, H, bevel=0.004), green)
    p.lettered('lettered face', fb.zbox(-W / 2 + 0.004, W / 2 - 0.004, -0.035, -0.030, 0.004, H - 0.004), M('SS_FasciaGhost'),
               origin=(-W / 2 + 0.004, -0.035, 0.004), u_axis=(1, 0, 0), v_axis=(0, 0, 1), w=W - 0.008, h=H - 0.008,
               edge=(0.004, 0.5))
    p.add('drip cap', fb.rbox(-W / 2 - 0.02, W / 2 + 0.02, -0.062, -0.002, H - 0.003, H + 0.028, bevel=0.008), green)
    return p


# ----------------------------------------------------------------------------------------------- the paper
ROLL = 0.914                    # a 36 in roll of kraft
THIN = 0.0002                   # a sheet's thickness: paper has no edge worth drawing (a 1 mm edge was a sparkling dashed line at two metres)

FACING = {                      # where a pane's own right (as the street reads it), up and toward-the-street point, in Blender
    'S': ((-1, 0, 0), (0, 0, 1), (0, 1, 0)),       # the front: read from the south
    'W': ((0, 1, 0), (0, 0, 1), (1, 0, 0)),        # the west side: read from the west
    'E': ((0, -1, 0), (0, 0, 1), (-1, 0, 0)),      # the east side: read from the east
}


def facing_matrix(facing):
    u, v, w = FACING[facing]
    m = Matrix.Identity(3)
    m.col[0], m.col[1], m.col[2] = Vector(u), Vector(v), Vector(w)
    return m.to_4x4()


def slab(poly, w0, w1):
    """A flat sheet from its outline (anticlockwise as the street reads it), w0 to w1 thick."""
    bm = bmesh.new()
    lo = [bm.verts.new((x, y, w0)) for x, y in poly]
    hi = [bm.verts.new((x, y, w1)) for x, y in poly]
    bm.faces.new(list(reversed(lo)))
    bm.faces.new(hi)
    n = len(poly)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([lo[i], lo[j], hi[j], hi[i]])
    return bm


def pane(name, facing, w, h, hide, seed, style='across', slipped=False, patch=False):
    """
    One pane's paper, built in the pane's own frame (x its right as the street reads it, y up, z toward the street)
    about its middle, then turned to its wall. w x h is the sheet's whole size; `hide` (left, right, bottom, top) is how
    much of each edge lies behind the frame. Layers, room side first: the dark behind, the sheets (each lapped over the
    last and a little askew, as hung by hand), a corner's fold, a patch, the tape. No two layers share a plane.
    style 'across': the roll run along the pane in two or three bands. 'drops': hung in upright lengths; with slipped,
    the first length's upper corner has come away and folded down, and the dark shows behind it.
    """
    p = Piece(name)
    r = random.Random(seed)
    tones = [M('SS_Kraft_A'), M('SS_Kraft_B'), M('SS_Kraft_C')]
    r.shuffle(tones)
    left, right, bottom, top = hide
    vis = (-w / 2 + left, w / 2 - right, -h / 2 + bottom, h / 2 - top)       # what shows through the glass
    p.add('dark behind', fb.box((w, h, 0.002), (0, 0, -0.0075)), M('SS_Backing'))
    layer = [-0.0050]
    tabs = []                   # (x, y, angle, length): the tape goes on last, each tab on whatever paper lies under it
    lying = []                  # (x0, x1, y0, y1, top): each sheet's rectangle and the height of its street face

    def up(x0, x1, y0, y1):
        lying.append((x0, x1, y0, y1, layer[0] + THIN / 2))
        layer[0] += 0.0014

    def sheet(cx, cy, sx, sy, angle, tone):
        p.add('sheet', fb.box((sx, sy, THIN), (cx, cy, layer[0]), rot=(0, 0, angle)), tone)
        up(cx - sx / 2, cx + sx / 2, cy - sy / 2, cy + sy / 2)

    seams = []                  # (kind, position, from, to): where one sheet's edge lies on another
    if style == 'across':
        lap = r.uniform(0.05, 0.09)
        s1 = -h / 2 + ROLL * r.uniform(0.80, 0.95)
        s2 = s1 + ROLL - lap
        bands = [(-h / 2, s1 + lap), (s1, h / 2)] if s2 > h / 2 - 0.12 else [(-h / 2, s1 + lap), (s1, s2 + lap), (s2, h / 2)]
        for i, (v0, v1) in enumerate(bands):
            short = r.choice((0.0, 0.0, 0.0, 0.0, 1.0)) * r.uniform(0.012, 0.030)        # now and then a band stops short
            side = r.choice((-1, 1))
            gap = short + (left if side < 0 else right) if short else 0.0
            sheet(-side * gap / 2, (v0 + v1) / 2, w - gap, v1 - v0, r.uniform(-0.55, 0.55), tones[i % 3])
            if i > 0:
                seams.append(('h', v0, vis[0], vis[1]))
    elif w <= ROLL + 0.02:      # one length covers it
        sheet(0.0, 0.0, w, h, r.uniform(-0.3, 0.3), tones[0])
    else:                       # 'drops'
        n = max(2, int(math.ceil((w - 0.06) / (ROLL - 0.07))))
        step = (w - ROLL) / (n - 1)
        for i in range(n):
            cx = -w / 2 + ROLL / 2 + i * step
            short = r.choice((0.0, 0.0, 0.0, 1.0)) * r.uniform(0.012, 0.028)
            gap = short + bottom if short else 0.0
            if slipped and i == 0:
                a, b = 0.50 + left, 0.92 + top
                x0, x1, y0, y1 = cx - ROLL / 2, cx + ROLL / 2, -h / 2 + gap, h / 2
                A, B, C = (x0 + a, y1), (x0, y1 - b), (x0, y1)
                p.add('sheet', slab([(x0, y0), (x1, y0), (x1, y1), A, B], layer[0] - THIN / 2, layer[0] + THIN / 2), tones[0])
                up(x0, x1, y0, y1 - b)
                fold = (A, B, C)
            else:
                sheet(cx, gap / 2, ROLL, h - gap, r.uniform(-0.45, 0.45), tones[i % 3])
            if i > 0:
                seams.append(('v', cx - ROLL / 2, vis[2], vis[3]))
        if slipped:
            # the corner C, mirrored in the fold AB: the paper's back, hanging over the front
            A, B, C = fold
            dx, dy = B[0] - A[0], B[1] - A[1]
            t = ((C[0] - A[0]) * dx + (C[1] - A[1]) * dy) / (dx * dx + dy * dy)
            Cm = (2 * (A[0] + t * dx) - C[0], 2 * (A[1] + t * dy) - C[1])
            p.add('fold', slab([A, B, Cm], layer[0] - THIN / 2, layer[0] + THIN / 2), tones[2])
            mid = ((A[0] + B[0] + Cm[0]) / 3, (A[1] + B[1] + Cm[1]) / 3)
            up(mid[0] - 0.06, mid[0] + 0.06, mid[1] - 0.06, mid[1] + 0.06)
            tabs.append((mid[0], mid[1], r.uniform(-25, 25), 0.105))
    for kind, at, a, b in seams:
        spots = [a + 0.16, (a + b) / 2, b - 0.16] if b - a > 1.2 else [a + 0.12, b - 0.12]
        for q in spots:
            q += r.uniform(-0.05, 0.05)
            if kind == 'h':
                tabs.append((q, at + r.uniform(-0.006, 0.006), r.uniform(-16, 16), 0.105))
            else:
                tabs.append((at + r.uniform(-0.006, 0.006), q, 90 + r.uniform(-16, 16), 0.105))
    for sx, sy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):        # the corners, where the paper meets the frame
        if slipped and sx < 0 and sy > 0:
            continue
        cx = (vis[0] + 0.035) if sx < 0 else (vis[1] - 0.035)
        cy = (vis[2] + 0.04) if sy < 0 else (vis[3] - 0.04)
        tabs.append((cx, cy, -45 * sx * sy + r.uniform(-10, 10), 0.12))
    if patch:                   # a second thought: a smaller sheet taped over a tear
        pw, ph = r.uniform(0.38, 0.50), r.uniform(0.46, 0.60)
        cx, cy, ang = r.uniform(vis[0] + 0.35, vis[1] - 0.35), r.uniform(vis[2] + 0.40, -0.10), r.uniform(-9, 9)
        p.add('patch', fb.box((pw, ph, THIN), (cx, cy, layer[0]), rot=(0, 0, ang)), tones[2])
        up(cx - pw / 2 - 0.02, cx + pw / 2 + 0.02, cy - ph / 2 - 0.02, cy + ph / 2 + 0.02)
        ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
        for sx, sy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
            ox, oy = sx * (pw / 2 - 0.01), sy * (ph / 2 - 0.01)
            tabs.append((cx + ox * ca - oy * sa, cy + ox * sa + oy * ca, ang - 45 * sx * sy, 0.10))
    tape = M('SS_Tape')
    for x, y, angle, length in tabs:
        under = max((t for x0, x1, y0, y1, t in lying if x0 <= x <= x1 and y0 <= y <= y1), default=-0.0065)
        p.add('tape', fb.box((0.048, length, THIN), (x, y, under + 0.0008), rot=(0, 0, angle)), tape)
    bmesh.ops.transform(p.bm, matrix=facing_matrix(facing), verts=p.bm.verts[:])
    return p


def papers(parent):
    """Every pane's paper, each a child at its pane's middle on the paper's plane."""
    out = []
    y0, y1 = FRONT_PAPER_Y
    cy, h = (y0 + y1) / 2, y1 - y0
    looks = {                    # front, west to east: most hung across; two in upright lengths, one of them with a slipped corner; two patched
        1: dict(), 2: dict(patch=True), 3: dict(style='drops', slipped=True), 4: dict(),
        5: dict(patch=True), 6: dict(style='drops'), 7: dict(), 8: dict(),
    }
    for i, ((a, b), (ga, gb)) in enumerate(zip(FRONT_PANES, FRONT_GLASS), 1):
        hide = (ga - a, b - gb, GLASS_Y[0] - y0, y1 - GLASS_Y[1])
        ob = child(pane('Paper_F%d' % i, 'S', b - a, h, hide, 100 + i, **looks[i]), parent, ((a + b) / 2, cy, FRONT_PAPER_Z), local=True)
        out.append(ob)
    # the door leaves' glass
    gy0, gy1 = LEAF_GLASS_Y[0] - 0.03, LEAF_GLASS_Y[1] + 0.03
    for i, s in enumerate((-1, 1), 1):
        a, b = sorted((s * (MEET + STILE - 0.04), s * (OPEN - 0.004 - STILE + 0.04)))
        out.append(child(pane('Paper_D%d' % i, 'S', b - a, gy1 - gy0, (0.04, 0.04, 0.03, 0.03), 200 + i, style='drops'),
                         parent, ((a + b) / 2, (gy0 + gy1) / 2, DOOR_PAPER_Z), local=True))
    # the west side: its right, read from the west, is the south
    wl = {1: dict(), 2: dict(patch=True), 3: dict(style='drops'), 4: dict(), 5: dict(style='drops', slipped=True), 6: dict()}
    for i, ((a, b), (ga, gb)) in enumerate(zip(WEST_PANES, WEST_GLASS), 1):
        hide = (a - ga, gb - b, GLASS_Y[0] - y0, y1 - GLASS_Y[1])           # left is the north edge
        out.append(child(pane('Paper_W%d' % i, 'W', a - b, h, hide, 300 + i, **wl[i]), parent, (WEST_PAPER_X, cy, (a + b) / 2), local=True))
    # the east side: its right, read from the east, is the north
    ey0, ey1 = EAST_PAPER_Y
    for i, ((a, b), (ga, gb)) in enumerate(zip(EAST_PANES, EAST_GLASS), 1):
        hide = (max(0.0, ga - a), max(0.0, b - gb), 0.86 - ey0, ey1 - 2.88)
        style = 'drops' if b - a < 1.0 or i in (5,) else 'across'
        out.append(child(pane('Paper_E%d' % i, 'E', b - a, ey1 - ey0, hide, 400 + i, style=style, patch=(i == 6)),
                         parent, (EAST_PAPER_X, (ey0 + ey1) / 2, (a + b) / 2), local=True))
    return out


# ----------------------------------------------------------------------------------------------- the doorstep
def doorstep():
    """The post nobody has picked up: two rolled papers and a slew of envelopes against the east leaf."""
    p = Piece('Doorstep')
    mail, news, band, kraft = M('SS_Mail'), M('SS_Newsprint'), M('LI_RadioRed'), M('SS_Kraft_B')
    for (x, z, turn, length) in ((0.60, -0.345, 8, 0.31), (0.86, -0.42, -21, 0.29)):
        c = U(x, 0.038, z)
        p.add('rolled paper', fb.cylinder(tuple(c), 0.036, length, sides=10, rot=(0, 90, turn)), news)
        p.add('rubber band', fb.cylinder(tuple(c), 0.0375, 0.012, sides=10, rot=(0, 90, turn)), band)
    letters = ((0.22, -0.33, 14, mail, 0.220, 0.110), (0.30, -0.40, -25, mail, 0.235, 0.120), (0.17, -0.44, 48, kraft, 0.260, 0.180),
               (0.40, -0.335, -6, mail, 0.220, 0.110), (0.36, -0.47, 71, mail, 0.210, 0.148))
    for i, (x, z, turn, mat, lx, lz) in enumerate(letters):
        y = 0.0010 + i * 0.0007
        p.add('envelope', fb.box((lx, lz, 0.0014), tuple(U(x, y, z)), rot=(0, 0, turn)), mat)
    return p


# ----------------------------------------------------------------------------------------------- the roof
def hip(zc, y0, apex, half):
    """A skylight's glass: a low four-sided hip on its kerb."""
    bm = bmesh.new()
    base = [bm.verts.new(U(sx * half, y0, zc + sz * half)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    top = bm.verts.new(U(0.0, apex, zc))
    bm.faces.new(base)
    for i in range(4):
        bm.faces.new([base[(i + 1) % 4], base[i], top])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def roof():
    """The roof the café is never drawn with: a felt deck with its laps, a sage edge under a cream coping, three skylight
    kerbs over the wells, and what a café's roof carries: a hatch, two vents, the kitchen's cowl, a condenser."""
    p = Piece('Roof')
    felt, seam, sage, cream, metal, dark = (M('SS_RoofFelt'), M('SS_RoofSeam'), M('InteriorSage'), M('InteriorCream'),
                                            M('SS_RoofMetal'), M('DC_SteelDark'))
    x0, x1 = ROOF_X
    z0, z1 = ROOF_Z
    top = ROOF_DECK
    p.add('deck', ubox(x0, x1, 3.205, top, z0, z1), felt)
    for k in range(14):                                   # the felt's laps, a metre apart, front to back
        x = -6.5 + k
        p.add('lap', ubox(x - 0.012, x + 0.012, top - 0.003, top + 0.004, z0 + 0.03, z1 - 0.03), seam)
    patch = M('SS_RoofPatch')
    for px0, px1, pz0, pz1 in ((-5.6, -3.5, 2.2, 3.4), (2.6, 4.4, 6.3, 7.3), (-2.4, -0.6, 12.6, 13.9)):   # where it has been mended
        p.add('mend', ubox(px0, px1, top - 0.002, top + 0.007, pz0, pz1), patch)
        p.add('mend edge', ubox(px0 - 0.02, px1 + 0.02, top - 0.003, top + 0.0055, pz0 - 0.02, pz1 + 0.02), seam)
    # the edge: a sage fascia lapping the walls' tops, a cream coping on it
    t, e0, e1 = 0.04, 3.18, 3.33
    p.add('edge', ubox(x0 - t, x1 + t, e0, e1, z0 - t, z0 + 0.002), sage)
    p.add('edge', ubox(x0 - t, x1 + t, e0, e1, z1 - 0.002, z1 + t), sage)
    p.add('edge', ubox(x0 - t, x0 + 0.002, e0, e1, z0 - 0.002, z1 + 0.002), sage)
    p.add('edge', ubox(x1 - 0.002, x1 + t, e0, e1, z0 - 0.002, z1 + 0.002), sage)
    c0, c1, o = e1 - 0.003, e1 + 0.028, 0.018
    p.add('coping', ubox(x0 - t - o, x1 + t + o, c0, c1, z0 - t - o, z0 + o + 0.02, bevel=0.006), cream)
    p.add('coping', ubox(x0 - t - o, x1 + t + o, c0, c1, z1 - o - 0.02, z1 + t + o, bevel=0.006), cream)
    p.add('coping', ubox(x0 - t - o, x0 + o + 0.02, c0, c1, z0 + o + 0.018, z1 - o - 0.018, bevel=0.006), cream)
    p.add('coping', ubox(x1 - o - 0.02, x1 + t + o, c0, c1, z0 + o + 0.018, z1 - o - 0.018, bevel=0.006), cream)
    # the skylights: a kerb round each well, a frame on it, the hips' bars (the glass is its own child)
    for zc in SKYLIGHTS:
        k, wall = KERB, 0.10
        p.add('kerb', ubox(-k, k, top - 0.004, KERB_TOP, zc - k, zc - k + wall), sage)
        p.add('kerb', ubox(-k, k, top - 0.004, KERB_TOP, zc + k - wall, zc + k), sage)
        p.add('kerb', ubox(-k, -k + wall, top - 0.004, KERB_TOP, zc - k + wall - 0.002, zc + k - wall + 0.002), sage)
        p.add('kerb', ubox(k - wall, k, top - 0.004, KERB_TOP, zc - k + wall - 0.002, zc + k - wall + 0.002), sage)
        f = k + 0.015
        p.add('frame', ubox(-f, f, KERB_TOP - 0.003, KERB_TOP + 0.030, zc - f, zc - f + 0.06), cream)
        p.add('frame', ubox(-f, f, KERB_TOP - 0.003, KERB_TOP + 0.030, zc + f - 0.06, zc + f), cream)
        p.add('frame', ubox(-f, -f + 0.06, KERB_TOP - 0.003, KERB_TOP + 0.030, zc - f + 0.058, zc + f - 0.058), cream)
        p.add('frame', ubox(f - 0.06, f, KERB_TOP - 0.003, KERB_TOP + 0.030, zc - f + 0.058, zc + f - 0.058), cream)
        apex = (0.0, KERB_TOP + 0.245, zc)
        for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            corner = (sx * (k - 0.03), KERB_TOP + 0.022, zc + sz * (k - 0.03))
            for bar in ubar([corner, apex], 0.013, sides=6, over=0.006):
                p.add('hip bar', bar, dark)
    # the hatch (30 x 36 in), over the back door's corner
    hx0, hx1, hz0, hz1 = 5.02, 5.78, 14.94, 15.86
    p.add('hatch kerb', ubox(hx0, hx1, top - 0.004, 3.54, hz0, hz1), metal)
    p.add('hatch lid', ubox(hx0 - 0.03, hx1 + 0.03, 3.538, 3.585, hz0 - 0.03, hz1 + 0.03, bevel=0.008), metal)
    p.add('hatch handle', ubox(5.36, 5.44, 3.583, 3.615, hz0 + 0.02, hz0 + 0.05), dark)
    # two vent pipes with their caps, over the back bar
    for vx, vz in ((-4.2, 16.6), (-1.5, 16.95)):
        p.add('vent', ucyl(vx, vz, top - 0.004, 3.72, 0.055, sides=8), metal)
        p.add('vent cap', ucyl(vx, vz, 3.74, 3.80, 0.115, sides=8, r_top=0.03), metal)
        p.add('vent stay', ucyl(vx, vz, 3.716, 3.744, 0.018, sides=6), dark)
    # the kitchen's cowl
    p.add('cowl stem', ucyl(2.4, 16.3, top - 0.004, 3.62, 0.17, sides=10), metal)
    p.add('cowl gap', ucyl(2.4, 16.3, 3.616, 3.672, 0.10, sides=8), dark)
    p.add('cowl cap', ucyl(2.4, 16.3, 3.668, 3.80, 0.31, sides=10, r_top=0.10), metal)
    # the condenser, on two sleepers
    cx0, cx1, cz0, cz1 = 4.45, 5.35, 11.20, 11.90
    for sz in (cz0 + 0.08, cz1 - 0.16):
        p.add('sleeper', ubox(cx0 - 0.05, cx1 + 0.05, top - 0.004, top + 0.08, sz, sz + 0.08), dark)
    p.add('condenser', ubox(cx0, cx1, top + 0.078, top + 0.76, cz0, cz1, bevel=0.012), metal)
    p.add('fan', ucyl((cx0 + cx1) / 2, (cz0 + cz1) / 2, top + 0.757, top + 0.775, 0.27, sides=12), dark)
    p.add('fan hub', ucyl((cx0 + cx1) / 2, (cz0 + cz1) / 2, top + 0.772, top + 0.790, 0.07, sides=8), metal)
    for i in range(5):                                    # the louvres on its street side
        ly = top + 0.16 + i * 0.11
        p.add('louvre', ubox(cx0 + 0.06, cx1 - 0.06, ly, ly + 0.035, cz0 - 0.008, cz0 + 0.004), dark)
    return p


def skylight(name, zc, mat):
    p = Piece(name)
    p.add('glass', hip(zc, KERB_TOP + 0.020, KERB_TOP + 0.235, KERB - 0.035), mat)
    return p


# ----------------------------------------------------------------------------------------------- everything
def build():
    """Builds the set. Returns {name: root object}."""
    root = doorway().finish()
    child(leaf(-1), root, (-(OPEN - 0.002), 0.0, (LEAF_Z[0] + LEAF_Z[1]) / 2))
    child(leaf(1), root, (OPEN - 0.002, 0.0, (LEAF_Z[0] + LEAF_Z[1]) / 2))
    child(chain(), root, (0.0, 1.18, LEAF_Z[0] - PULL_OUT))
    child(lease_board(), root, (BOARD_AT[0], BOARD_AT[1], DOOR_PAPER_Z - 0.004))
    papers(root)
    child(doorstep(), root, (0.5, 0.0, -0.40))
    child(roof(), root)
    for i, zc in enumerate(SKYLIGHTS, 1):
        child(skylight('Skylight_Day_%d' % i, zc, M('SS_SkylightGlass')), root, (0.0, KERB_TOP, zc))
        child(skylight('Skylight_Lit_%d' % i, zc, M('SS_SkylightGlow')), root, (0.0, KERB_TOP, zc))
    return {'SS_ShutShop': root, 'SS_FasciaGhost': fascia_ghost().finish()}
