"""
Ace's cart (14 Nov 2026): the kit for the spine's opening scene, built to storyboard 1 ("A cart, not a counter").

His words (14 Nov): "the idea was to start of on a cart, not a counter thats right infront of the cafe". So: a barrow a
man pushes. Two spoked wheels at one end, legs and handles at the other, a market parasol, his name hand-painted in the
shop fascia's own lettering, and three places an arm apart on a 2.2 m top: fix, pay, pour.

REAL LIFE FIRST (the references, then the house style simplifies):
  * espresso carts sold today are 1.66 to 1.83 m long, 0.76 to 0.90 m deep, about 2.03 m under the canopy
    (Astra 30 x 72 in; Lakeside 764, 35.5 x 65.5 x 80 in); this one is 2.20 x 0.80 so three stations fit an arm apart;
  * the worktop is at 0.92 m (a counter's height, the café's own);
  * the wheels are 26 in (0.66 m), wooden-spoked, iron-tyred: a market barrow's;
  * the parasol is a 2.2 m octagonal market umbrella on a 38 mm pole, eight ribs and stretchers on a runner;
  * the machine is a one-group lever machine of the La Pavoni Europiccola's size: 200 x 290 mm on the top, 320 mm to
    the boiler cap, about 500 mm to the lever's knob when it is up.

FRAME (fixit_blender's): 1 unit = 1 m, Z up, a piece's front faces -Y (Unity +Z). For the cart the FRONT is the
customers' side (the lettered board); Ace works from +Y. +X is the repair end (the wheels, the parasol), -X the coffee
end (the legs, the handles). Unity (x, y, z) = Blender (-x, z, -y): stood at rotation 0 in his scene, the board looks
north at the shop and Ace has the bench on his left, the machine on his right, as in storyboard frame 3.

PIECES (prefix CT_):
  CT_Cart          the barrow: chassis, framed cabinet, worktop, name board, slate, shelf and what is on it, legs,
                   handles, the parasol's pole and clamps, the lantern's arm, the bench lamp. Children: Wheel_A, Wheel_B
                   (origins on the axle, to turn when pushed), Parasol_Open, Parasol_Furled (show one), Glow_Lantern,
                   Glow_Lamp (the two lit glasses, so the game can light them), and empties: Seat_Stage, Seat_Basket,
                   Seat_Tin, Seat_Saucer, Seat_Cups, Seat_Machine, Stand_Ace, Stand_Guest_1..4, Light_Lantern, Light_Lamp.
  CT_LeverMachine  the one-group lever machine. Children: Lever (origin on its pivot), Portafilter; empty Seat_Cup.
  CT_Tin           the cash tin (the cart's till). Child: Lid (origin on its hinge).
  CT_CoinSaucer    a brass saucer with three coins.
  CT_Basket        the wire basket a broken thing waits in. Empty: Seat_Device.

THE PURPOSE RULE: every part is a place Ace works (the stage's seat, the tin, the machine, the basket), shows how the
cart works (wheels, axle, legs, handles, the parasol's runner and stretchers, the water for the machine, the lamp), makes
the silhouette (the parasol, the wheels) or is this world's texture (the painted board, the slate, the parts drawers).
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import bpy  # noqa: E402
import bmesh  # noqa: E402
from mathutils import Vector  # noqa: E402

import fixit_blender as fb  # noqa: E402
from cafe_signs import SignProp, ring_y  # noqa: E402

TEX = 'Assets/Art/Textures/Cart/'

# name: (sRGB hex, Unity smoothness, texture or None, emission hex or None, already in the project?)
MATERIALS = {
    'CC_Wood_Counter': ('#8F5B32', 0.71, None, None, True),    # chestnut, the café's one wood: the worktop
    'CC_Wood_Espresso': ('#4A3422', 0.38, None, None, True),   # the shelf's floor, the crate
    'CT_Ash': ('#C9A878', 0.30, None, None, False),          # ash: the handles, the pole, the drawers' case (BT_Wood's colour; that one lives in a folder the kit importer doesn't search)
    'DC_Steel': ('#93908A', 0.50, None, None, True),
    'DC_SteelDark': ('#4E4B47', 0.50, None, None, True),       # the chassis, the tyres' iron, the legs
    'T2_Brass': ('#B8933F', 0.60, None, None, True),
    'LI_Chrome': ('#CBC8C1', 0.80, None, None, True),
    'CF_Enamel': ('#F2EFE8', 0.60, None, None, True),
    'LI_Rubber': ('#232120', 0.22, None, None, True),
    'CF_Kraft': ('#B08A5E', 0.15, None, None, True),
    'CF_Black': ('#2B2724', 0.35, None, None, True),
    'LI_MugGreen': ('#2E7D5B', 0.60, None, None, True),        # enamel green: the tin, the lamp's shade
    'LI_RadioRed': ('#8E2F2A', 0.35, None, None, True),        # the toolbox, the machine's switch
    'CT_Green': ('#2E7D5B', 0.32, None, None, False),          # the cart's paint, satin
    'CT_GreenDark': ('#1F5A41', 0.32, None, None, False),      # its frame members
    'CT_Cream': ('#EFE8D8', 0.28, None, None, False),          # painted cream: the band, the wheels
    'CT_CanvasGreen': ('#2E7D5B', 0.06, None, None, False),
    'CT_CanvasCream': ('#EFE6D2', 0.06, None, None, False),
    'CT_NameBoard': ('#F2EBDD', 0.22, TEX + 'CT_NameBoard.png', None, False),
    'CT_Slate': ('#2B2B28', 0.08, TEX + 'CT_Slate.png', None, False),
    'CT_Water': ('#6E9FC2', 0.70, None, None, False),          # the machine's water, in its jug
    'CT_Felt': ('#47604F', 0.04, None, None, False),           # the basket's pad
    'CT_Glow': ('#FFD9A0', 0.20, None, '#FFC978', False),      # the lantern's and the lamp's lit glass
    'CT_TinGold': ('#D4A63C', 0.34, None, None, False),        # the tin's lid: gold paint that stays gold in shade (T2_Brass went olive there)
}


def M(name):
    hexstr, smooth, _, _, _ = MATERIALS[name]
    return fb.material(name, hexstr, rough=max(0.05, 1.0 - smooth), metal=0.0)


def empty(name, loc, parent):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = 0.05
    e.location = loc
    bpy.context.scene.collection.objects.link(e)
    e.parent = parent
    return e


def child(prop, parent, loc):
    ob = prop.finish()
    ob.location = loc
    ob.parent = parent
    return ob


# ----------------------------------------------------------------------------------------------- the numbers, in one place
TOP_X, TOP_Y = 1.10, 0.40              # the worktop's half size
TOP_Z0, TOP_Z1 = 0.875, 0.920
CAB_X, CAB_Y = 1.03, 0.345             # the cabinet's half size
CAB_Z0, CAB_Z1 = 0.40, 0.875
POST = 0.045
AXLE_X, AXLE_Z, WHEEL_Y, WHEEL_R = 0.70, 0.33, 0.43, 0.33
LEG_X = -0.93
POLE = (1.135, 0.22)                   # the parasol's pole, at the repair end, Ace's side
LANTERN_Z, LANTERN_OUT = 0.94, 0.26    # the lantern's base height, and how far outboard of the pole it hangs
CANOPY_R, CANOPY_Z, CANOPY_TOP = 1.10, 2.20, 2.50
BOARD = (-0.98, 0.32, 0.445, 0.785)    # the name board: x0, x1, z0, z1 (cart_kit_textures.BOARD_W x BOARD_H); clear of the wheel
SLATE = (-0.17, 0.17, 0.420, 0.800)    # the slate, on the handle end between the shafts: y0, y1, z0, z1

SEATS = {                              # where the game's own things sit (Blender frame, on the worktop)
    'Seat_Stage': (0.64, 0.05, TOP_Z1),        # the bench's mat, tray and tool rest: 0.72 x 0.58 free
    'Seat_Basket': (0.06, -0.22, TOP_Z1),
    'Seat_Tin': (-0.20, 0.16, TOP_Z1),
    'Seat_Saucer': (-0.20, -0.27, TOP_Z1),
    'Seat_Cups': (-0.45, 0.24, TOP_Z1),
    'Seat_Machine': (-0.76, 0.03, TOP_Z1),
    'Stand_Ace': (0.0, 0.92, 0.0),
    'Stand_Guest_1': (-0.20, -1.00, 0.0),
    'Stand_Guest_2': (-0.95, -1.05, 0.0),
    'Stand_Guest_3': (-1.70, -1.02, 0.0),
    'Stand_Guest_4': (-2.45, -1.06, 0.0),
    'Light_Lantern': (POLE[0] + LANTERN_OUT, POLE[1], LANTERN_Z + 0.12),
    'Light_Lamp': (0.74, -0.14, 1.22),
}


# ----------------------------------------------------------------------------------------------- the wheel
def wheel(name):
    """A 26 in barrow wheel about its own centre, its axle along Y: iron tyre, cream felloe, twelve spokes, brass cap."""
    p = fb.Prop(name, floor=False)
    p.add('iron tyre', ring_y(0, 0, WHEEL_R - 0.013, WHEEL_R, -0.022, 0.022, 28), M('DC_SteelDark'))
    p.add('felloe', ring_y(0, 0, WHEEL_R - 0.058, WHEEL_R - 0.011, -0.019, 0.019, 28), M('CT_Cream'))
    p.add('hub', fb.cylinder((0, 0, 0), 0.058, 0.110, 12, rot=(90, 0, 0)), M('CT_Green'))
    p.add('hub band', fb.cylinder((0, 0, 0), 0.064, 0.030, 12, rot=(90, 0, 0)), M('DC_SteelDark'))
    p.add('cap', fb.cylinder((0, 0, 0), 0.028, 0.130, 10, rot=(90, 0, 0)), M('T2_Brass'))
    for i in range(12):
        a = math.radians(i * 30 + 15)
        inner = (0.052 * math.cos(a), 0, 0.052 * math.sin(a))
        outer = ((WHEEL_R - 0.055) * math.cos(a), 0, (WHEEL_R - 0.055) * math.sin(a))
        p.add('spoke', fb.strut(outer, inner, 0.011, 0.016, 6), M('CT_Cream'))
    return p


# ----------------------------------------------------------------------------------------------- the parasol
def _wedge(cx, cy, a0, a1, r, z_rim, z_top, thick=0.008):
    """One canvas panel: a thin closed wedge from the hub to two rim points."""
    bm = bmesh.new()
    def pt(a, rr, z): return bm.verts.new((cx + rr * math.cos(a), cy + rr * math.sin(a), z))
    t0, t1, ta = pt(a0, r, z_rim), pt(a1, r, z_rim), bm.verts.new((cx, cy, z_top))
    b0, b1, ba = pt(a0, r, z_rim - thick), pt(a1, r, z_rim - thick), bm.verts.new((cx, cy, z_top - thick * 1.6))
    for f in ((t0, t1, ta), (b1, b0, ba), (t0, b0, b1, t1), (t1, b1, ba, ta), (ta, ba, b0, t0)):
        bm.faces.new(f)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def _flap(cx, cy, a0, a1, r, z_rim, drop=0.085, thick=0.006):
    """The valance under one panel: a thin slab hanging from the rim's edge."""
    bm = bmesh.new()
    p0 = Vector((cx + r * math.cos(a0), cy + r * math.sin(a0), z_rim))
    p1 = Vector((cx + r * math.cos(a1), cy + r * math.sin(a1), z_rim))
    mid = (p0 + p1) / 2
    out = Vector((mid.x - cx, mid.y - cy, 0)).normalized() * thick
    vs = []
    for dz in (0.0, -drop):
        for q in (p0, p1):
            vs.append(bm.verts.new((q.x, q.y, q.z + dz)))
            vs.append(bm.verts.new((q.x - out.x, q.y - out.y, q.z + dz)))
    a, ai, b, bi, c, ci, d, di = vs            # top: a (p0 out) ai (p0 in) b bi ; bottom: c ci d di
    for f in ((a, b, d, c), (bi, ai, ci, di), (a, ai, bi, b), (c, d, di, ci), (a, c, ci, ai), (b, bi, di, d)):
        bm.faces.new(f)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def parasol_open():
    """The open canopy about the pole's axis (its origin is on the pole at z = 0): eight panels, valance, ribs, runner."""
    p = fb.Prop('Parasol_Open', floor=False)
    for i in range(8):
        a0, a1 = math.radians(i * 45 + 22.5), math.radians(i * 45 + 67.5)
        mat = M('CT_CanvasGreen' if i % 2 == 0 else 'CT_CanvasCream')
        p.add('panel', _wedge(0, 0, a0, a1, CANOPY_R, CANOPY_Z, CANOPY_TOP), mat)
        p.add('valance', _flap(0, 0, a0, a1, CANOPY_R, CANOPY_Z - 0.006), mat)
        rim = (CANOPY_R * 0.985 * math.cos(a0), CANOPY_R * 0.985 * math.sin(a0), CANOPY_Z - 0.010)
        p.add('rib', fb.strut((0.02 * math.cos(a0), 0.02 * math.sin(a0), CANOPY_TOP - 0.035), rim, 0.007, 0.006, 5), M('DC_Steel'))
        mid = (CANOPY_R * 0.52 * math.cos(a0), CANOPY_R * 0.52 * math.sin(a0), CANOPY_Z + (CANOPY_TOP - CANOPY_Z) * 0.47 - 0.016)
        p.add('stretcher', fb.strut(mid, (0.030 * math.cos(a0), 0.030 * math.sin(a0), 2.085), 0.006, 0.006, 5), M('DC_Steel'))
    p.add('runner', fb.cylinder((0, 0, 2.08), 0.036, 0.060, 10), M('DC_SteelDark'))
    p.add('crown', fb.cylinder((0, 0, CANOPY_TOP - 0.02), 0.045, 0.050, 10), M('DC_SteelDark'))
    p.add('finial', fb.lathe([(0.020, CANOPY_TOP + 0.0), (0.030, CANOPY_TOP + 0.03), (0.012, CANOPY_TOP + 0.07), (0.004, CANOPY_TOP + 0.10)], 8), M('T2_Brass'))
    return p


def parasol_furled():
    """The same parasol shut and tied: folds round the pole, a cream strap."""
    p = fb.Prop('Parasol_Furled', floor=False)
    rings = []
    for z, r in ((1.34, 0.030), (1.42, 0.085), (1.78, 0.070), (2.22, 0.052), (2.44, 0.030)):
        rings.append((0, 0, z, r, r))
    bm = fb.loft(rings, sides=16)
    for v in bm.verts:                            # the folds: every other meridian pinched in
        a = math.atan2(v.co.y, v.co.x)
        k = round(a / (2 * math.pi / 16)) % 2
        if k == 1:
            v.co.x *= 0.72; v.co.y *= 0.72
    p.add('furled canvas', bm, M('CT_CanvasGreen'))
    p.add('strap', fb.cylinder((0, 0, 1.80), 0.074, 0.045, 12), M('CT_CanvasCream'))
    p.add('crown', fb.cylinder((0, 0, CANOPY_TOP - 0.02), 0.045, 0.050, 10), M('DC_SteelDark'))
    p.add('finial', fb.lathe([(0.020, CANOPY_TOP + 0.0), (0.030, CANOPY_TOP + 0.03), (0.012, CANOPY_TOP + 0.07), (0.004, CANOPY_TOP + 0.10)], 8), M('T2_Brass'))
    return p


# ----------------------------------------------------------------------------------------------- the barrow
def cart():
    p = SignProp('CT_Cart')
    G, GD, CR = M('CT_Green'), M('CT_GreenDark'), M('CT_Cream')
    WD, WE, ASH = M('CC_Wood_Counter'), M('CC_Wood_Espresso'), M('CT_Ash')
    ST, SD, BR, RB, BK = M('DC_Steel'), M('DC_SteelDark'), M('T2_Brass'), M('LI_Rubber'), M('CF_Black')
    X, Y, Z0, Z1 = CAB_X, CAB_Y, CAB_Z0, CAB_Z1

    # the chassis: two rails, three cross members, the axle on its blocks
    for y in (-Y + 0.035, Y - 0.035):
        p.add('chassis rail', fb.rbox(-X, X, y - 0.022, y + 0.022, 0.352, Z0 + 0.004, 0.003), SD)
        p.add('axle block', fb.rbox(AXLE_X - 0.05, AXLE_X + 0.05, y - 0.028, y + 0.028, AXLE_Z - 0.032, 0.356, 0.004), SD)
    for x in (-X + 0.022, 0.0, X - 0.022):
        p.add('chassis cross', fb.rbox(x - 0.022, x + 0.022, -Y + 0.015, Y - 0.015, 0.356, Z0 + 0.004, 0.003), SD)
    p.add('axle', fb.strut((AXLE_X, WHEEL_Y + 0.05, AXLE_Z), (AXLE_X, -WHEEL_Y - 0.05, AXLE_Z), 0.017, 0.017, 8), ST)

    # the cabinet: posts and rails (a frame), panels set back in it
    xs_posts = (-X, -POST / 2, X - POST)
    for x in xs_posts:
        for y in (-Y, Y - POST):
            p.add('post', fb.rbox(x, x + POST, y, y + POST, Z0, Z1, 0.004), GD)
    for y in (-Y, Y - POST):
        p.add('bottom rail', fb.rbox(-X + 0.004, X - 0.004, y + 0.004, y + POST - 0.004, Z0, Z0 + 0.055, 0.003), GD)
        p.add('top rail', fb.rbox(-X + 0.004, X - 0.004, y + 0.004, y + POST - 0.004, Z1 - 0.062, Z1, 0.003), GD)
    for x in (-X, X - POST):
        p.add('end bottom rail', fb.rbox(x + 0.004, x + POST - 0.004, -Y + 0.004, Y - 0.004, Z0, Z0 + 0.055, 0.003), GD)
        p.add('end top rail', fb.rbox(x + 0.004, x + POST - 0.004, -Y + 0.004, Y - 0.004, Z1 - 0.062, Z1, 0.003), GD)
    p.add('customers panel', fb.zbox(-X + 0.01, X - 0.01, -Y + 0.014, -Y + 0.028, Z0 + 0.01, Z1 - 0.01), G)
    for x0, x1 in ((-X + 0.014, -X + 0.028), (X - 0.028, X - 0.014)):
        p.add('end panel', fb.zbox(x0, x1, -Y + 0.01, Y - 0.01, Z0 + 0.01, Z1 - 0.01), G)
    p.add('divider', fb.zbox(-0.008, 0.008, -Y + 0.02, Y - 0.008, Z0 + 0.03, Z1 - 0.01), G)
    p.add('shelf floor', fb.rbox(-X + 0.02, X - 0.02, -Y + 0.02, Y - 0.004, Z0 + 0.028, Z0 + 0.052, 0.003), WE)

    # the top, and the cream band under its edge on both long sides
    planks = 4                                      # the top is four boards, their edges eased: never one slab
    for k in range(planks):
        y0 = -TOP_Y + k * (2 * TOP_Y / planks); y1 = y0 + 2 * TOP_Y / planks
        p.add('worktop board', fb.rbox(-TOP_X, TOP_X, y0, y1, TOP_Z0 - 0.003, TOP_Z1, 0.004), WD)
    for x in (-TOP_X + 0.012, TOP_X - 0.030):       # a batten across each end holds them
        p.add('worktop batten', fb.rbox(x, x + 0.018, -TOP_Y + 0.02, TOP_Y - 0.02, TOP_Z0 - 0.018, TOP_Z0, 0.003), WD)
    for y0, y1 in ((-Y - 0.016, -Y + 0.004), (Y - 0.004, Y + 0.016)):
        p.add('cream band', fb.rbox(-X - 0.012, X + 0.012, y0, y1, 0.800, TOP_Z0 + 0.002, 0.003), CR)

    # the customers' side: the painted board and the slate (his name in the fascia's hand)
    bx0, bx1, bz0, bz1 = BOARD
    p.add('board frame', fb.rbox(bx0 - 0.018, bx1 + 0.018, -Y - 0.004, -Y + 0.016, bz0 - 0.018, bz1 + 0.018, 0.004), GD)
    p.lettered('name board', fb.zbox(bx0, bx1, -Y - 0.012, -Y + 0.010, bz0, bz1), M('CT_NameBoard'),
               origin=(bx0, -Y - 0.012, bz0), u_axis=(1, 0, 0), v_axis=(0, 0, 1), w=bx1 - bx0, h=bz1 - bz0, edge=(0.03, 0.5))
    for sx in (bx0 + 0.03, bx1 - 0.03):
        for sz in (bz0 + 0.03, bz1 - 0.03):
            p.add('board screw', fb.cylinder((sx, -Y - 0.012, sz), 0.007, 0.006, 8, rot=(90, 0, 0)), BR)
    sy0, sy1, sz0, sz1 = SLATE                      # the slate hangs on the handle end, where the queue stands
    p.add('slate frame', fb.rbox(-X - 0.004, -X + 0.016, sy0 - 0.016, sy1 + 0.016, sz0 - 0.016, sz1 + 0.016, 0.004), ASH)
    p.lettered('slate', fb.zbox(-X - 0.012, -X + 0.010, sy0, sy1, sz0, sz1), M('CT_Slate'),
               origin=(-X - 0.012, sy1, sz0), u_axis=(0, -1, 0), v_axis=(0, 0, 1), w=sy1 - sy0, h=sz1 - sz0, edge=(0.5, 0.02))

    # the handle end: two legs with feet, a tie, braces; the handles are the side rails carried on past the body
    for sy in (-1, 1):
        y = sy * 0.30
        p.add('leg', fb.strut((LEG_X, y, Z0 + 0.004), (LEG_X, y, 0.018), 0.021, 0.021, 8), SD)
        p.add('foot', fb.cylinder((LEG_X, y, 0.011), 0.030, 0.022, 10), RB)
        p.add('brace', fb.strut((LEG_X + 0.36, y, 0.372), (LEG_X, y, 0.14), 0.012, 0.012, 6), SD)
        hy = sy * (Y + 0.024)
        p.add('handle shaft', fb.rbox(-1.50, -X + 0.06, hy - 0.021, hy + 0.021, 0.700, 0.742, 0.008), ASH)
        p.add('handle strap', fb.rbox(-X - 0.004, -X + 0.075, hy - 0.026, hy + 0.026, 0.694, 0.748, 0.003), SD)
        p.add('grip', fb.cylinder((-1.555, hy, 0.721), 0.026, 0.150, 10, rot=(0, 90, 0)), RB)
        p.add('grip end', fb.cylinder((-1.634, hy, 0.721), 0.030, 0.012, 10, rot=(0, 90, 0)), RB)
    p.add('leg tie', fb.strut((LEG_X, 0.30, 0.14), (LEG_X, -0.30, 0.14), 0.012, 0.012, 6), SD)

    # the parasol's pole in a foot socket, two clamps to the end post; the lantern's arm
    px, py = POLE
    p.add('pole', fb.cylinder((px, py, (0.30 + 2.50) / 2), 0.019, 2.20, 10), M('CT_Ash'))
    p.add('pole socket', fb.cylinder((px, py, 0.34), 0.030, 0.12, 10), SD)
    p.add('socket arm', fb.rbox(X - 0.01, px + 0.004, py - 0.02, py + 0.02, 0.352, 0.392, 0.003), SD)
    for z in (0.52, 0.80):
        p.add('pole clamp', fb.rbox(X - 0.030, px + 0.028, py - 0.028, py + 0.028, z - 0.016, z + 0.016, 0.003), SD)
    lz = LANTERN_Z                                  # the lantern: on an arm below the furled canvas, outboard of the cart's end
    lx = px + LANTERN_OUT
    hook = (lx, py, lz + 0.330)
    p.add('lantern arm', fb.strut(hook, (px, py, lz + 0.280), 0.008, 0.010, 6), SD)
    p.add('lantern hook', fb.strut(hook, (lx, py, lz + 0.232), 0.004, 0.004, 5), SD)
    cap = fb.lathe([(0.052, lz + 0.190), (0.040, lz + 0.215), (0.016, lz + 0.238)], 10)
    fb.move(cap, (lx, py, 0)); p.add('lantern cap', cap, SD)
    base = fb.lathe([(0.050, lz), (0.056, lz + 0.010), (0.056, lz + 0.032), (0.040, lz + 0.046)], 10)
    fb.move(base, (lx, py, 0)); p.add('lantern base', base, SD)
    for k in range(3):                             # the cage: three wires from base to cap
        a = math.radians(k * 120 + 30)
        p.add('lantern wire', fb.strut((lx + 0.047 * math.cos(a), py + 0.047 * math.sin(a), lz + 0.194),
                                       (lx + 0.050 * math.cos(a), py + 0.050 * math.sin(a), lz + 0.040), 0.003, 0.003, 4), SD)

    # the bench lamp: clamped to the customers' corner of the repair end, its shade over the stage
    cx, cy = 1.02, -0.345
    p.add('lamp clamp', fb.rbox(cx - 0.03, cx + 0.03, -TOP_Y - 0.012, cy + 0.03, TOP_Z0 - 0.02, TOP_Z1 + 0.012, 0.004), SD)
    elbow, head = (cx, cy, 1.24), (0.76, -0.16, 1.36)
    p.add('lamp stem', fb.strut(elbow, (cx, cy, TOP_Z1 + 0.008), 0.009, 0.011, 6), BK)
    p.add('lamp arm', fb.strut(head, elbow, 0.008, 0.009, 6), BK)
    p.add('lamp elbow', fb.ellipsoid(elbow, (0.016, 0.016, 0.016), 8, 6), BR)
    tip = (0.735, -0.135, 1.275)
    p.add('lamp shade', fb.strut(head, tip, 0.022, 0.082, 12), M('LI_MugGreen'))
    p.add('lamp knuckle', fb.ellipsoid(head, (0.018, 0.018, 0.018), 8, 6), BR)

    # what is on Ace's shelf: water for the machine, beans, his tools, the parts drawers
    fz = Z0 + 0.052
    jug = fb.lathe([(0.105, fz - 0.002), (0.118, fz + 0.03), (0.118, fz + 0.25), (0.070, fz + 0.31), (0.038, fz + 0.33)], 12)
    fb.move(jug, (-0.74, 0.10, 0)); p.add('water jug', jug, M('CT_Water'))
    p.add('jug cap', fb.cylinder((-0.74, 0.10, fz + 0.345), 0.040, 0.034, 10), CR)
    p.add('crate', fb.open_box(-0.52, -0.10, -0.06, 0.26, fz - 0.002, fz + 0.20, 0.016), WE)
    for (ex, ey, ez, rx) in ((-0.40, 0.10, fz + 0.16, 0.10), (-0.22, 0.08, fz + 0.17, 0.09)):
        p.add('bean sack', fb.ellipsoid((ex, ey, ez), (rx, 0.115, 0.085), 8, 6), M('CF_Kraft'))
    p.add('toolbox', fb.rbox(0.10, 0.50, -0.02, 0.18, fz - 0.002, fz + 0.15, 0.008), M('LI_RadioRed'))
    p.add('toolbox lid line', fb.zbox(0.098, 0.502, -0.022, 0.182, fz + 0.100, fz + 0.108), BK)
    p.add('toolbox handle', fb.rbox(0.22, 0.38, 0.065, 0.095, fz + 0.148, fz + 0.178, 0.006), BK)
    p.add('drawers', fb.rbox(0.58, 0.94, -0.06, 0.22, fz - 0.002, fz + 0.33, 0.004), ASH)
    for r in range(3):
        for c in range(2):
            dx0 = 0.595 + c * 0.170; dz0 = fz + 0.012 + r * 0.105
            p.add('drawer front', fb.rbox(dx0, dx0 + 0.160, 0.216, 0.228, dz0, dz0 + 0.095, 0.003), WD)
            p.add('drawer pull', fb.cylinder((dx0 + 0.080, 0.232, dz0 + 0.048), 0.011, 0.012, 8, rot=(90, 0, 0)), BR)
    return p


# ----------------------------------------------------------------------------------------------- the lit glasses
def glow_lantern():
    """The lantern's glass about its own axis (the child stands at the lantern's place)."""
    p = fb.Prop('Glow_Lantern', floor=False)
    lz = LANTERN_Z
    p.add('lantern glass', fb.lathe([(0.036, lz + 0.044), (0.050, lz + 0.085), (0.046, lz + 0.150), (0.034, lz + 0.192)], 10), M('CT_Glow'))
    return p


def glow_lamp():
    p = fb.Prop('Glow_Lamp', floor=False)
    head, tip = Vector((0.76, -0.16, 1.36)), Vector((0.735, -0.135, 1.275))
    d = (tip - head).normalized()
    p.add('lamp bulb', fb.strut(tip - d * 0.012, tip + d * 0.004, 0.064, 0.070, 12), M('CT_Glow'))
    return p


# ----------------------------------------------------------------------------------------------- the machine
RISE = 0.105     # how far the works stand above a home machine's, so the game's paper cup fits under the spout
CUP_SEAT = (0.0, -0.095, 0.095)


def lever_machine():
    p = fb.Prop('CT_LeverMachine')
    EN, BR, CH, SD, ST, BK = M('CF_Enamel'), M('T2_Brass'), M('LI_Chrome'), M('DC_SteelDark'), M('DC_Steel'), M('CF_Black')
    for sx in (-0.078, 0.078):
        for sy in (-0.118, 0.098):
            p.add('foot', fb.cylinder((sx, sy, 0.008), 0.013, 0.016, 8), M('LI_Rubber'))
    p.add('base', fb.rbox(-0.100, 0.100, -0.145, 0.125, 0.012, 0.086, 0.008), EN)
    p.add('brass line', fb.rbox(-0.1025, 0.1025, -0.1475, 0.1275, 0.064, 0.074, 0.002), BR)
    p.add('drip tray', fb.rbox(-0.078, 0.078, -0.136, -0.018, 0.082, 0.091, 0.002), SD)
    for k in range(6):
        y = -0.130 + k * 0.019
        p.add('grate slat', fb.zbox(-0.072, 0.072, y, y + 0.009, 0.089, 0.095), ST)
    p.add('switch', fb.rbox(0.050, 0.080, -0.150, -0.143, 0.028, 0.046, 0.002), M('LI_RadioRed'))
    by = 0.052                                                    # the boiler, on the back half
    # The game's cup is a 100 mm paper cup, and it stands on the grate (0.095) under the spout. The first build drew a
    # home machine's 15 mm of room there; R lifts everything above the base so the spout clears the cup's rim by 22 mm
    # (a one-group commercial lever is this tall: the boiler 275 mm, the group 320 mm off the counter).
    R = RISE
    p.add('boiler ring', fb.cylinder((0, by, 0.092), 0.066, 0.014, 16), BR)
    p.add('boiler', fb.cylinder((0, by, 0.172 + R / 2), 0.058, 0.170 + R, 16), CH)
    cap = fb.lathe([(0.060, 0.255 + R), (0.054, 0.270 + R), (0.030, 0.280 + R), (0.012, 0.283 + R)], 16)
    fb.move(cap, (0, by, 0)); p.add('boiler cap', cap, BR)
    p.add('cap knob', fb.ellipsoid((0, by, 0.295 + R), (0.016, 0.016, 0.014), 8, 6), BK)
    p.add('gauge stem', fb.strut((0.070, by - 0.008, 0.318 + R), (0.040, by, 0.262 + R), 0.006, 0.007, 6), BR)
    p.add('gauge', fb.cylinder((0.072, by - 0.012, 0.330 + R), 0.028, 0.020, 14, rot=(90, 0, 0)), BR)
    p.add('gauge face', fb.cylinder((0.072, by - 0.0225, 0.330 + R), 0.023, 0.003, 14, rot=(90, 0, 0)), EN)
    p.add('gauge needle', fb.box((0.003, 0.002, 0.020), (0.076, by - 0.0245, 0.336 + R), (0, 35, 0)), BK)
    p.add('sight glass', fb.cylinder((-0.064, by - 0.004, 0.175 + R / 2), 0.006, 0.120 + R, 6), M('CT_Water'))
    for z in (0.112, 0.238 + R):
        p.add('sight fitting', fb.strut((-0.050, by, z), (-0.070, by - 0.005, z), 0.008, 0.008, 6), BR)
    gy = -0.095                                                   # the group, out over the tray
    p.add('group neck', fb.strut((0, by - 0.050, 0.212 + R), (0, gy + 0.020, 0.212 + R), 0.023, 0.023, 10), CH)
    p.add('group', fb.cylinder((0, gy, 0.208 + R), 0.032, 0.094, 12), CH)
    p.add('group flange', fb.cylinder((0, gy, 0.163 + R), 0.038, 0.012, 12), CH)
    p.add('cylinder', fb.cylinder((0, gy, 0.272 + R), 0.024, 0.036, 10), CH)
    for sx in (-0.019, 0.019):
        p.add('fork', fb.rbox(sx - 0.004, sx + 0.004, gy - 0.014, gy + 0.014, 0.272 + R, 0.312 + R, 0.002), CH)
    p.add('steam knob', fb.cylinder((0.070, by, 0.222 + R), 0.017, 0.024, 10, rot=(0, 90, 0)), BK)
    p.add('wand out', fb.strut((0.098, by - 0.070, 0.205 + R), (0.056, by - 0.010, 0.212 + R), 0.005, 0.005, 6), CH)
    p.add('wand down', fb.strut((0.098, by - 0.070, 0.207 + R), (0.104, by - 0.105, 0.118 + R * 0.45), 0.005, 0.005, 6), CH)
    p.add('wand tip', fb.cylinder((0.1045, by - 0.108, 0.112 + R * 0.45), 0.007, 0.016, 6, rot=(-20, 0, 0)), BK)
    return p, (0.0, gy, 0.300 + R)


def lever():
    """The lever about its pivot (origin), at rest: up, leaning a little back from the operator."""
    p = fb.Prop('Lever', floor=False)
    end = Vector((0, 0.050, 0.215))
    p.add('pin', fb.cylinder((0, 0, 0), 0.006, 0.050, 6, rot=(0, 90, 0)), M('DC_Steel'))
    p.add('arm', fb.strut(end, (0, 0, -0.004), 0.008, 0.010, 8), M('LI_Chrome'))
    p.add('grip', fb.strut(end + Vector((0, 0.016, 0.070)), end - Vector((0, 0.001, 0.004)), 0.016, 0.014, 10), M('CF_Black'))
    return p


def portafilter():
    """The portafilter about the group's underside (origin): the basket, a spout, the handle toward the operator."""
    p = fb.Prop('Portafilter', floor=False)
    p.add('basket', fb.cylinder((0, 0, -0.014), 0.035, 0.030, 12), M('LI_Chrome'))
    p.add('spout', fb.cylinder((0, 0, -0.036), 0.009, 0.018, 6), M('LI_Chrome'))
    p.add('neck', fb.strut((-0.030, -0.045, -0.014), (-0.012, -0.020, -0.014), 0.008, 0.009, 6), M('LI_Chrome'))
    p.add('handle', fb.strut((-0.085, -0.128, -0.018), (-0.028, -0.042, -0.014), 0.015, 0.012, 8), M('CF_Black'))
    return p


# ----------------------------------------------------------------------------------------------- the tin, the saucer, the basket
def tin():
    p = fb.Prop('CT_Tin')
    p.add('body', fb.rbox(-0.100, 0.100, -0.070, 0.070, 0.0, 0.078, 0.007), M('LI_MugGreen'))
    p.add('lock plate', fb.rbox(-0.016, 0.016, -0.0735, -0.068, 0.036, 0.066, 0.002), M('T2_Brass'))
    for sx in (-0.062, 0.062):
        p.add('hinge', fb.cylinder((sx, 0.071, 0.076), 0.006, 0.030, 6, rot=(0, 90, 0)), M('T2_Brass'))
    return p


def tin_lid():
    """The lid about its hinge (origin at the back edge): brass, a coin slot, a carrying handle."""
    p = fb.Prop('Lid', floor=False)
    p.add('lid', fb.rbox(-0.104, 0.104, -0.145, 0.003, 0.001, 0.016, 0.005), M('CT_TinGold'))
    p.add('slot', fb.zbox(-0.030, 0.030, -0.076, -0.070, 0.0155, 0.0168), M('CF_Black'))
    for sx in (-0.034, 0.034):
        p.add('handle post', fb.strut((sx, -0.108, 0.034), (sx, -0.108, 0.014), 0.004, 0.004, 6), M('T2_Brass'))
    p.add('handle bar', fb.strut((0.038, -0.108, 0.034), (-0.038, -0.108, 0.034), 0.005, 0.005, 6), M('T2_Brass'))
    return p


def coin_saucer():
    p = fb.Prop('CT_CoinSaucer')
    p.add('saucer', fb.lathe([(0.030, 0.0), (0.050, 0.004), (0.058, 0.012), (0.054, 0.013), (0.046, 0.0072)], 14), M('T2_Brass'))
    for (x, y, z, t) in ((-0.014, 0.006, 0.0075, 0), (0.016, -0.010, 0.0075, 8), (0.006, 0.018, 0.0095, -6)):
        p.add('coin', fb.cylinder((x, y, z), 0.0125, 0.0022, 10, rot=(t, 0, 0)), M('LI_Chrome'))
    return p


def basket():
    p = fb.Prop('CT_Basket')
    W2, D2, H, b = 0.150, 0.115, 0.066, 0.0055
    EN = M('CF_Enamel')
    for z in (b, H - b):
        for y in (-D2 + b, D2 - b):
            p.add('long wire', fb.rbox(-W2, W2, y - b, y + b, z - b, z + b, 0.0015), EN)
        for x in (-W2 + b, W2 - b):
            p.add('short wire', fb.rbox(x - b, x + b, -D2, D2, z - b, z + b, 0.0015), EN)
    xs = [-W2 + b + k * (2 * W2 - 2 * b) / 6 for k in range(7)]
    for x in xs:
        for y in (-D2 + b, D2 - b):
            p.add('upright', fb.rbox(x - b * 0.7, x + b * 0.7, y - b * 0.7, y + b * 0.7, b, H - b, 0.001), EN)
    for y in (-D2 / 2.6, D2 / 2.6):
        for x in (-W2 + b, W2 - b):
            p.add('end upright', fb.rbox(x - b * 0.7, x + b * 0.7, y - b * 0.7, y + b * 0.7, b, H - b, 0.001), EN)
    p.add('pad', fb.rbox(-W2 + b * 0.5, W2 - b * 0.5, -D2 + b * 0.5, D2 - b * 0.5, 0.0, 0.012, 0.002), M('CT_Felt'))
    return p


# ----------------------------------------------------------------------------------------------- everything, as objects
def build():
    """Builds every piece at the origin. Returns {name: root object}."""
    out = {}
    c = cart().finish()
    child(wheel('Wheel_A'), c, (AXLE_X, -WHEEL_Y, AXLE_Z))
    child(wheel('Wheel_B'), c, (AXLE_X, WHEEL_Y, AXLE_Z))
    child(parasol_open(), c, (POLE[0], POLE[1], 0.0))
    child(parasol_furled(), c, (POLE[0], POLE[1], 0.0))
    child(glow_lantern(), c, (POLE[0] + LANTERN_OUT, POLE[1], 0.0))
    child(glow_lamp(), c, (0, 0, 0))
    for name, loc in SEATS.items():
        empty(name, loc, c)
    out['CT_Cart'] = c
    mprop, pivot = lever_machine()
    m = mprop.finish()
    child(lever(), m, pivot)
    child(portafilter(), m, (0.0, -0.095, 0.157 + RISE))
    empty('Seat_Cup', CUP_SEAT, m)
    out['CT_LeverMachine'] = m
    t = tin().finish()
    child(tin_lid(), t, (0.0, 0.070, 0.078))
    out['CT_Tin'] = t
    out['CT_CoinSaucer'] = coin_saucer().finish()
    b = basket().finish()
    empty('Seat_Device', (0, 0, 0.013), b)
    out['CT_Basket'] = b
    return out
