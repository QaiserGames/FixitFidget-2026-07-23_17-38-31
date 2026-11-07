"""
Grace's breakfast bar, made to read as one (7 Nov 2026, Round 3 item 3.3; his playtest of 6 Nov, M45).

His words, Night 1: "inside of Grace's house, there's like this random cabinet or dresser right behind her chair, which
doesn't seem... It's weird." Night 2, crouched in first person as he came in: "there's just a cabinet or a dresser like
right. Right on the sofa, man." The 9 Oct cover piece (grace_cover.py's GH_KitchenIsland) was a 1.10 m cream cupboard,
1.12 m tall, with two Shaker doors and two drawers facing the way he walks in and a 2 cm overhang: a dresser. It is cover
(a crouched Ace behind anything 1.1 m tall is hidden from about 1.5 m), so its size and its place stay; what changes is
what it says it is.

The same piece, the same name and the same footprint (GraceHouseMap.Furniture "her breakfast bar", plan X 2.45-3.55,
Y 2.47-3.10, 1.12 m to the worktop), so her ways, Ace's walk and the cover rays are measured against the same box:

  * THE OVERHANG on the side that faces the front window and the street door (the side he sees as he walks in, and the side
    the overhead camera looks from): the carcass is 0.275 m deep on the kitchen side and the worktop runs 0.30 m past it, a
    real bar-height knee space (the NKBA's 12 in for a 42 in counter). Three wooden corbels carry it: what holds an overhang
    up is what says "bar" from across the room.
  * TWO STOOLS tucked under it: round backless bar stools, seats 0.29 m across at 0.77 m (a 30 in stool under a 44 in top),
    four splayed legs and a footrest ring, a teal velvet cushion from her armchair's cloth. Fully under the worktop (a stool
    pulled out would stick out of the map's footprint into her way past the bar's end); one turned a little, as stools are.
  * HER MUGS AND A BOWL OF FRUIT on top: a Delft blue mug and a cream one, each with tea in it, by the stools; a white bowl
    with two red apples and a yellow one in the middle. Breakfast, not storage.
  * THE DOORS AND DRAWERS turned to the kitchen side, where she would open them; the seating side is a cottage beadboard
    panel (the knee wall of a breakfast bar, not the back of a cupboard).
  * The chair's side: his decision page asked for the overhang "on the chair's side", but her armchair's back touches the
    bar's north end (E2: zero gap), so an overhang there would hang over her chair and no stool could stand there. It is on
    the long side he faces instead (a call he can overrule: grace_breakfast_bar.py, SEAT_SIDE).

Conventions (fixit_blender.py, grace_house.py): origin at the bottom centre, 1 unit = 1 m, Z up; the piece's front faces -Y
(+Z in Unity) and Break-ins 8 places it at turn 0, so the front, the overhang and the stools, faces her street (plan +Y) and
the doors her kitchen. Blender +X is plan +X (north: the end against her armchair). Flat shading, one-segment bevels, parts
overlapping 2-4 mm, the audit. Materials: Grace's (GH_Kitchen_Cream, GH_Velvet_Teal, GH_Delft_Blue, GH_Enamel_Red,
GH_Pillow_Mustard) and the cafe's (CC_Wood_Counter, CC_Wood_Espresso, CC_Dark_Kick, DC_Steel, DC_Ceramic, DC_Leaf), every one
already a Unity material, so "Grace's cover 1" maps them all by name.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fixit_blender as fb  # noqa: E402
import grace_house as gh  # noqa: E402

M = gh.M

# The leaf green is the cafe's (Assets/Art/Materials/DC_Leaf.mat); grace_house's table doesn't carry it.
LEAF = ('DC_Leaf', '#4C7A3F', 0.30)


def leaf():
    return fb.material(LEAF[0], LEAF[1], rough=1.0 - LEAF[2])


# ---------------------------------------------------------------------------------------------------- the numbers

BAR_W = 1.10                 # across (plan X 2.45-3.55): as built on 9 Oct
TOP = 1.12                   # to the top of the worktop: a bar height (a 44 in counter), what makes it cover
TOP_T = 0.04
FRONT_Y = -0.315             # the worktop's street edge (plan Y 3.10)
BACK_Y = 0.28                # the worktop's kitchen edge; the knobs reach 0.314 (plan Y 2.47), as the old piece's rail did
CARCASS = (-0.015, 0.26)     # the cupboard's knee wall and its door face: 0.275 m deep
OVERHANG = CARCASS[0] - FRONT_Y   # 0.30 m of knee space under the worktop
SEAT_SIDE = 'front'          # where the overhang and the stools are: 'front' (the street side) is the only side they fit

STOOLS = ((-0.22, 0.0), (0.22, 30.0))   # (x, how far its legs are turned, degrees)
SEAT_R, SEAT_TOP, CUSHION_TOP = 0.145, 0.737, 0.770   # a 0.29 m seat: it fits the 0.30 m knee space with room to spare
STOOL_Y = FRONT_Y + SEAT_R + 0.004      # under the worktop, 4 mm in from its edge; 2 mm clear of the knee wall's boards
FOOTREST_Z = 0.26

CORBELS = (-0.51, 0.0, 0.51)             # under the overhang: both ends and between the stools
BOARDS = (-0.44, -0.33, -0.22, -0.11, 0.11, 0.22, 0.33, 0.44)   # the beadboard's joints, clear of the corbels


def door_kitchen_side(p, x0, x1, z0, z1, y_face, handle):
    """A Shaker door or drawer front on a face at y_face that faces +Y (gh.shaker_door's, turned to the kitchen)."""
    cream = M('GH_Kitchen_Cream')
    p.add('door', fb.zbox(x0, x1, y_face - .002, y_face + .018, z0, z1), cream)
    fw = min(.055, (x1 - x0) / 5, (z1 - z0) / 5)
    p.add('door panel', fb.zbox(x0 + fw, x1 - fw, y_face + .016, y_face + .026, z0 + fw, z1 - fw), cream)
    if handle == 'knob':
        hx = x1 - .06 if x0 < 0 else x0 + .06          # both knobs toward the middle, as before
        p.add('knob', fb.ellipsoid((hx, y_face + .04, (z0 + z1) / 2), (.015, .014, .015), u=6, v=4), M('DC_Steel'))
    elif handle == 'bar':
        cx = (x0 + x1) / 2
        p.add('handle', fb.zbox(cx - .06, cx + .06, y_face + .02, y_face + .045, z1 - .065, z1 - .045), M('DC_Steel'))


def stool(p, cx, cy, turn):
    """A round backless bar stool: a chestnut seat with a teal cushion, four splayed espresso legs, a footrest ring."""
    wood, dark, velvet = M('CC_Wood_Counter'), M('CC_Wood_Espresso'), M('GH_Velvet_Teal')
    seat_under = SEAT_TOP - .035
    seat = fb.lathe([(SEAT_R - .010, seat_under), (SEAT_R, seat_under + .011), (SEAT_R, SEAT_TOP - .007),
                     (SEAT_R - .006, SEAT_TOP)], sides=16)
    p.add('stool seat', fb.move(seat, (cx, cy, 0)), wood)
    cushion = fb.lathe([(SEAT_R - .022, SEAT_TOP - .002), (SEAT_R - .012, SEAT_TOP + .008), (SEAT_R - .014, CUSHION_TOP - .008),
                        (SEAT_R - .032, CUSHION_TOP)], sides=16)
    p.add('stool cushion', fb.move(cushion, (cx, cy, 0)), velvet)
    r_top, r_foot = .095, .130
    tops, feet = [], []
    for k in range(4):
        a = math.radians(45 + 90 * k + turn)
        top = (cx + r_top * math.cos(a), cy + r_top * math.sin(a), seat_under + .002)
        foot = (cx + r_foot * math.cos(a), cy + r_foot * math.sin(a), 0.0)
        tops.append(top)
        feet.append(foot)
        # 34 mm at the seat, 28 at the foot: chunky, as the house's furniture is (a thinner leg flickers from the overhead camera)
        p.add('stool leg', fb.strut(top, foot, .017, .014, sides=6), dark)
    ring = [fb.at_z(t, f, FOOTREST_Z) for t, f in zip(tops, feet)]
    for k in range(4):
        a, b = ring[k], ring[(k + 1) % 4]
        p.add('stool footrest', fb.strut(tuple(a), tuple(b), .011, .011, sides=6), dark)


def mug(p, cx, cy, handle_deg, mat):
    """A mug of tea on the worktop: 82 mm across, 95 mm tall, a D handle, the tea 72 mm up."""
    z0 = TOP - .002
    body = fb.loft([(cx, cy, z0, .039, .039), (cx, cy, z0 + .005, .041, .041), (cx, cy, z0 + .095, .041, .041),
                    (cx, cy, z0 + .095, .036, .036), (cx, cy, z0 + .010, .036, .036)], sides=16)
    p.add('mug', body, mat)
    p.add('tea', fb.cylinder((cx, cy, z0 + .070), .0362, .004, sides=16), M('CC_Wood_Espresso'))
    a = math.radians(handle_deg)
    pts = [(.040, .022), (.055, .027), (.064, .043), (.064, .060), (.055, .075), (.040, .080)]
    world = [(cx + r * math.cos(a), cy + r * math.sin(a), z0 + z) for r, z in pts]
    for top, bottom in zip(world[1:], world[:-1]):
        p.add('mug handle', fb.strut(top, bottom, .0055, .0055, sides=6), mat)


def fruit_bowl(p, cx, cy):
    """A white bowl, 0.21 m across, with two red apples and a yellow one in it, each with its stalk."""
    z0 = TOP - .002
    bowl = fb.loft([(cx, cy, z0, .045, .045), (cx, cy, z0 + .012, .050, .050), (cx, cy, z0 + .050, .094, .094),
                    (cx, cy, z0 + .062, .105, .105), (cx, cy, z0 + .064, .099, .099), (cx, cy, z0 + .054, .088, .088),
                    (cx, cy, z0 + .016, .040, .040)], sides=16)
    p.add('bowl', bowl, M('DC_Ceramic'))
    floor = z0 + .016
    for dx, dy, r, h, mat, lean in ((-.030, -.022, .036, .033, 'GH_Enamel_Red', 8), (.036, .010, .035, .032, 'GH_Enamel_Red', -6),
                                    (-.004, .040, .033, .031, 'GH_Pillow_Mustard', 4)):
        x, y = cx + dx, cy + dy
        zc = floor + h - .001
        p.add('apple', fb.ellipsoid((x, y, zc), (r, r, h), u=10, v=7), M(mat))
        stalk_top = (x + .004, y + .002, zc + h + .010)
        p.add('stalk', fb.strut(stalk_top, (x, y, zc + h - .004), .0022, .0026, sides=5), M('CC_Wood_Espresso'))
    # one leaf on the first apple's stalk
    x, y = cx - .030, cy - .022
    zc = floor + .033 - .001 + .033
    blade = fb.ellipsoid((0, 0, 0), (.016, .008, .0016), u=8, v=4)
    blade = fb.turn(fb.turn(blade, 25, 'Y'), 35, 'Z')
    p.add('leaf', fb.move(blade, (x + .014, y + .006, zc + .006)), leaf())


def breakfast_bar():
    p = fb.Prop('GH_KitchenIsland')
    cream = M('GH_Kitchen_Cream')
    hw = BAR_W / 2
    y_knee, y_door = CARCASS
    # the kick under the cupboard: recessed 4 cm under the doors, 3 cm under the knee wall
    p.add('kick', fb.zbox(-hw + .05, hw - .05, y_knee + .03, y_door - .04, 0, .105), M('CC_Dark_Kick'))
    p.add('carcass', fb.rbox(-hw + .02, hw - .02, y_knee, y_door, .10, TOP - TOP_T + .004, bevel=.006), cream)
    p.add('worktop', fb.rbox(-hw, hw, FRONT_Y, BACK_Y, TOP - TOP_T, TOP, bevel=.010), M('CC_Wood_Counter'))
    # the kitchen side: two Shaker doors below, two drawers above (where she reaches them from her kitchen)
    for x0, x1 in ((-hw + .035, -.015), (.015, hw - .035)):
        door_kitchen_side(p, x0, x1, .13, .70, y_door, 'knob')
        door_kitchen_side(p, x0, x1, .73, 1.00, y_door, 'bar')
    # the seating side: a beadboard knee wall, the boards' joints 4 mm proud
    for x in BOARDS:
        p.add('beadboard', fb.zbox(x - .008, x + .008, y_knee - .004, y_knee + .002, .12, TOP - TOP_T - .02), cream)
    # three corbels under the overhang, from the knee wall to the worktop's underside
    for x in CORBELS:
        poly = [(y_knee + .002, TOP - TOP_T + .002), (FRONT_Y + .08, TOP - TOP_T + .002), (FRONT_Y + .10, TOP - TOP_T - .025),
                (y_knee + .002, TOP - TOP_T - .22)]
        p.add('corbel', gh.prism_x(x - .0175, x + .0175, poly), M('CC_Wood_Counter'))
    # the stools, tucked under the overhang
    for x, turn in STOOLS:
        stool(p, x, STOOL_Y, turn)
    # breakfast on top: a mug by each stool, the fruit bowl between them toward the kitchen side
    mug(p, -0.17, -0.205, 200, M('GH_Delft_Blue'))
    mug(p, 0.27, -0.165, -35, M('DC_Ceramic'))
    fruit_bowl(p, 0.03, 0.085)
    return p


def box_stack():
    """Her boxes at the foot of her bed: unchanged (grace_cover.py), built here only for the manifest beside the bar."""
    import grace_cover as gc
    return gc.box_stack()


PIECES = [
    (breakfast_bar, 'Kitchen', "her breakfast bar, 1.12 m to the worktop: a 0.30 m overhang over two stools on the street side, "
                               "her mugs and a bowl of fruit on top, the doors on the kitchen side; cover along its whole length"),
    (box_stack, 'Anywhere', "three taped boxes, 1.14 m stacked: cover where a corner needs it"),
]


def build_all():
    out = []
    for builder, room, what in PIECES:
        prop = builder()
        ob = prop.finish()
        n, floating = fb.audit(ob)
        st = fb.stats(ob)
        out.append({'object': ob, 'room': room, 'what': what, 'islands': n, 'floating': floating, **st})
    return out
