"""
The back shelf's crate, as things (7 Nov 2026, Round 3 item a3; his playtest of 6 Nov, M48).

His words, at the end of Night 1: "And take cups and beans, the overall look and feel of that feels terrible." His answer on
the decision page (a3): "the back shelf by day: its 'Take cups and beans' line and the crate of three plain boxes". The crate
Ace carries from the back shelf to the machine was three grey boxes made in code (StockCrate.Make). What he restocks is what
the Shop sells: "A sleeve of 20 cups" and "A 1 kg bag of beans". So the crate becomes those two things (Builder C puts them
in Ace's hand in place of the boxes):

  * StockCrate_Sleeve: a sleeve of 20 of the cafe's own paper cups, the cup Ace pours into (DrinkLiquidVisual.BuildShell: a
    60 mm base, an 84 mm wall at 109 mm, the rolled rim 85 mm across at 112 mm, warm ivory paper), nested 12 mm apart, as
    paper cups stack (0.34 m for 20), lying on its side on its rims: the first cup's closed base at -X, the last one's open
    mouth at +X, every rim a ridge you can count. A kraft paper band round the middle holds them: what makes it a pack.
  * StockCrate_Bag: a 1 kg bag of the cafe's beans, the retail shelf's 12 oz bag grown (cafe_props.py CK_BeanBag, a
    side-gusset bag; a 1 kg one is about 140 x 90 mm across and stands about 0.29 m filled and folded, near three times the
    12 oz bag's volume): the same kraft, the same black one-way valve on the front shoulder and tin tie folded twice at the top,
    so the restock is plainly the cafe's own. Its
    label is a cream card with a roasted coffee bean on it in relief and no words: words at hand size in Ace's grip would be
    under the house's 22 px floor, and a bean says "beans" in any language.

Conventions (fixit_blender.py): 1 unit = 1 m, Z up, the front faces -Y (+Z in Unity); origin at the bottom centre (the sleeve's
under its middle, where it touches what it lies on). Flat shading, parts overlapping 2-4 mm, the audit. Materials: the cafe's
kraft family by name (CF_Kraft, CF_Black, CF_Beans: Assets/Art/Materials/Cafe, plain URP Lit, so nothing swims on a carried
object) and three new ones the Unity step makes from the manifest (SC_CupPaper, SC_CupInside, SC_Label).
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fixit_blender as fb  # noqa: E402
import hero_lib as hl  # noqa: E402

# (sRGB hex, Unity smoothness, why)
CAFE = {   # the cafe's own, used by name (Assets/Art/Materials/Cafe; the Unity step finds them there)
    'CF_Kraft': ('#B08A5E', 0.15, "the cafe's kraft paper: its bean bags; here the 1 kg bag and the sleeve's band"),
    'CF_Black': ('#2B2724', 0.35, "the bean bags' valve and tin tie"),
    'CF_Beans': ('#4A2C1C', 0.35, 'roasted beans: the bean on the label'),
}
OWN = {    # new, made by Fixit Fidget > Days > Crate 1 from the manifest
    'SC_CupPaper':  ('#E8D9B3', 0.08, "the cafe's paper cup (DrinkLiquidVisual.PaperColour 0.91, 0.85, 0.70)"),
    'SC_CupInside': ('#B5A27D', 0.05, "the inside of the last cup, in its own shade: the sleeve's open end reads as open"),
    'SC_Label':     ('#EDE4D3', 0.20, "the bag's label card (the cafe's label cream, without the retail bag's printed words)"),
}


def M(name):
    hexstr, smooth, _ = CAFE.get(name) or OWN[name]
    return fb.material(name, hexstr, rough=max(0.05, 1.0 - smooth), metal=0.0)


# ---------------------------------------------------------------------------------------------------- the sleeve

CUPS = 20
CUP_H, PITCH = 0.112, 0.012                     # the cup's height; how far each nested cup stands out of the one before
BASE_R, WALL_R, RIM_R, LIP_IN = 0.030, 0.042, 0.0425, 0.0385
SLEEVE_L = CUP_H + (CUPS - 1) * PITCH           # 0.340 m
SIDES = 16


def sleeve_shell():
    """The cups' outside, from the first cup's recessed base to the last cup's rim and a little way in, standing along Z."""
    rings = [(0.006, BASE_R - .0010),           # the first cup's floor, 6 mm up inside its wall (capped below)
             (0.0, BASE_R - .0007),             # the wall's bottom edge, inside...
             (0.0, BASE_R),                     # ...and outside
             (CUP_H - .003, WALL_R),            # the first cup's wall, tapering out
             (CUP_H, RIM_R)]                    # its rolled rim
    for k in range(1, CUPS):                    # each next cup: in just past the rim before, up its wall, its own rim
        rim_before = CUP_H + (k - 1) * PITCH
        rings += [(rim_before + .0015, WALL_R - .0018), (rim_before + .0105, WALL_R - .0002), (rim_before + PITCH, RIM_R)]
    rings += [(SLEEVE_L, LIP_IN), (SLEEVE_L - .040, LIP_IN - .0040)]   # the last cup's lip, and its inside going in 40 mm
    return fb.loft([(0.0, 0.0, z, r, r) for z, r in rings], sides=SIDES, cap_bottom=True, cap_top=True)


def sleeve():
    p = fb.Prop('StockCrate_Sleeve')
    axis_z = RIM_R                               # it lies on its rims
    lay = lambda bm: fb.move(fb.turn(bm, 90, 'Y'), (-SLEEVE_L / 2, 0, axis_z))   # Z (base to mouth) becomes +X
    p.add('cups', lay(sleeve_shell()), M('SC_CupPaper'))
    # the open end: the last cup's inside, a shade darker, just in front of where the shell closes 40 mm in
    inside = fb.cylinder((0, 0, SLEEVE_L - .0395), LIP_IN - .0042, .0012, sides=SIDES)
    p.add('inside', lay(inside), M('SC_CupInside'))
    # the paper band round the middle, 60 mm wide, over the rims
    band = fb.cylinder((0, 0, SLEEVE_L / 2), RIM_R + .0013, .060, sides=SIDES)
    p.add('band', lay(band), M('CF_Kraft'))
    return p


# ---------------------------------------------------------------------------------------------------- the bag

W, D = 0.138, 0.092                    # filled: 138 mm across, 92 deep (the 12 oz bag: 112 x 72)
BODY_TOP, SHOULDER, NECK, TOP = 0.225, 0.262, 0.290, 0.304
LABEL = {'x0': -0.050, 'x1': 0.050, 'z0': 0.045, 'z1': 0.173}     # 100 x 128 mm on the front face


def bag_loop(z, w, d, crease, rc=0.014):
    """A side-gusset bag's outline at height z (cafe_props.bean_bag's): flat front and back, a crease down each gusset."""
    hw_, hd = w / 2, d / 2
    rc = min(rc, hd * 0.9, hw_ * 0.9)
    k = rc * (1 - math.cos(math.radians(45)))
    return [(-hw_ + rc, -hd, z), (hw_ - rc, -hd, z), (hw_ - k, -hd + k, z), (hw_ - crease, 0.0, z),
            (hw_ - k, hd - k, z), (hw_ - rc, hd, z), (-hw_ + rc, hd, z), (-hw_ + k, hd - k, z), (-hw_ + crease, 0.0, z),
            (-hw_ + k, -hd + k, z)]


def bag():
    p = fb.Prop('StockCrate_Bag')
    kraft, black = M('CF_Kraft'), M('CF_Black')
    loops = [bag_loop(0.0, W - 0.012, D - 0.012, 0.002), bag_loop(0.007, W, D, 0.005), bag_loop(BODY_TOP, W, D, 0.005),
             bag_loop(SHOULDER, W + 0.001, 0.046, 0.009, rc=0.009), bag_loop(NECK, W + 0.002, 0.018, 0.005, rc=0.005),
             bag_loop(TOP, W + 0.002, 0.011, 0.003, rc=0.003)]
    p.add('bag', hl.tube(loops), kraft)
    # the top folded twice to the front as a cuff, lying on the neck, leaning back with it
    cuff = fb.rbox(-W / 2 - 0.0012, W / 2 + 0.0012, -0.0050, 0.0050, -0.024, 0.024, bevel=0.002)
    lean = math.degrees(math.atan2(0.046 / 2 - 0.018 / 2, NECK - SHOULDER))
    cuff = fb.turn(cuff, -lean, 'X')
    z_cuff = (SHOULDER + NECK) / 2 + 0.006
    y_neck = -0.046 / 2 + (z_cuff - SHOULDER) / (NECK - SHOULDER) * (0.046 / 2 - 0.018 / 2)
    p.add('cuff', hl.moved(cuff, 0, y_neck - (0.0050 - 0.0012) / math.cos(math.radians(lean)), z_cuff), kraft)
    for s in (-1, 1):            # the tin tie's two ends, bent down at the sides
        x0, x1 = sorted((s * (W / 2 + 0.0006), s * (W / 2 + 0.0046)))
        p.add('tin tie end', fb.zbox(x0, x1, -0.0150, -0.0050, z_cuff - 0.010, z_cuff + 0.022), black)
    # the one-way valve on the front shoulder, square to its slope
    z_v = BODY_TOP + 0.016
    slope = (D / 2 - 0.046 / 2) / (SHOULDER - BODY_TOP)
    y_face = -D / 2 + (z_v - BODY_TOP) * slope
    ang = math.degrees(math.atan(slope))
    for r, h in ((0.013, 0.0016), (0.0055, 0.0030)):
        disc = fb.cylinder((0, 0, 0), r, h * 2, sides=12 if r > 0.008 else 8)
        disc = fb.turn(disc, 90 - ang, 'X')
        p.add('valve', hl.moved(disc, 0, y_face, z_v), black)
    # the label card, 0.6 mm proud of the front
    p.add('label', fb.zbox(LABEL['x0'], LABEL['x1'], -D / 2 - 0.0006, -D / 2 + 0.0012, LABEL['z0'], LABEL['z1']), M('SC_Label'))
    # a roasted bean on it, in relief, turned a little; its crease a dark S down the middle
    cz = (LABEL['z0'] + LABEL['z1']) / 2 + 0.004
    yb = -D / 2 - 0.0006
    bean = fb.ellipsoid((0, 0, 0), (0.024, 0.0040, 0.033), u=14, v=8)
    bean = fb.turn(bean, -22, 'Y')
    p.add('bean', hl.moved(bean, 0, yb + 0.0016, cz), M('CF_Beans'))
    crease = [(-0.0045, -0.024), (-0.0010, -0.008), (0.0010, 0.008), (0.0045, 0.024)]
    pts = []
    for dx, dz in crease:        # along the bean's long axis, turned with it
        a = math.radians(-22)
        pts.append((dx * math.cos(a) + dz * math.sin(a), yb - 0.0026, -dx * math.sin(a) + dz * math.cos(a) + cz))
    for top, bottom in zip(pts[1:], pts[:-1]):
        p.add('bean crease', fb.strut(top, bottom, 0.0018, 0.0018, sides=5), M('CF_Black'))
    return p


PIECES = [
    (sleeve, "A sleeve of 20 of the cafe's paper cups (nested 12 mm apart, a kraft band), lying on its rims; origin under its middle"),
    (bag, "A 1 kg kraft bag of the cafe's beans (the retail bag's family: valve, tin tie, a cream label with a bean); standing"),
]


def build_all():
    out = []
    for builder, what in PIECES:
        prop = builder()
        ob = prop.finish()
        n, floating = fb.audit(ob)
        st = fb.stats(ob)
        out.append({'object': ob, 'what': what, 'islands': n, 'floating': floating, **st})
    return out
