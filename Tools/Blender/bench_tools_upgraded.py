"""
The bench's tools as the Shop's tool upgrades make them (2 Nov 2026, Round 2). His playtest of 1 Nov (N162, 38:55-42:08): he
bought the Magnetic Driver and the Wide Brush twice ("Let's buy it just to see how it would look in the game"), went to the
bench on Day 4, and the rest held the same four tools as before (F2416). A purchase has to be plainly visible where he
looks: so each bought tool upgrade is a different tool on the rest, one model per level, and ToolPickup shows the model
for the level owned (UpgradedToolLook in the game).

  BT_ScrewdriverMagnetic_1..3   the Magnetic Driver (UpgradeType.ScrewSpeed, three levels). A different driver at a glance:
                                a red handle with black soft pads where the old one is black with green, a white horseshoe
                                printed on its cap where the old one has a cross. Its purpose part, the thing that makes it
                                magnetic: a screw-holder sleeve on the blade just above the tip, ring magnets (magnet red)
                                between steel washers, which hold a screw on the tip so it comes out and goes in faster.
                                One ring magnet at level 1, two at level 2, three at level 3: the stronger the hold, the
                                faster the screws (UpgradeManager.ScrewTimeMultiplier: x0.7, x0.4, x0.25).
  BT_BrushWide_1..2             the Wide Brush (UpgradeType.ScrubSpeed, two levels): a flat wash brush, its bristle block
                                1.35 times the old brush's width at level 1 and 1.6 times at level 2 (UpgradeManager.
                                ScrubSpeedMultiplier: the clean reaches 1.3 and 1.6 times as far, GrimeSpot.CleanRadius),
                                in a wider crimped ferrule on a dark walnut handle (the old one is raw beech). The block is a
                                little thinner than the old brush's, as a flat wash brush is. Its Bend key as BT_Brush's.

What never changes (bench_tools.py, and the tool's seat on the rest): 1 unit = 1 m, Z up; the ORIGIN IS THE WORKING TIP
(the blade's point, the bristles' end); the handle up +Z; the flat side faces -Y (up, on the rest); nothing below z = 0;
and every part that touches the rest is the old tool's own (the driver's blade where the far bar's V notch holds it, 25 mm
up, and its cap in the near bar's U notch; the brush's handle in the U notch; the brush's ferrule over the far bar is
thinner so the wider one sits as the old one did): the upgraded tool lies in the old tool's seat, on both bars, at the
same pose, so its home, its grip (the tip under the cursor) and its hover are the old tool's. export_bench_tools_upgraded.py
measures that fit with the rest's own rays and fails a tool that floats, sinks or touches anything else.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import fixit_blender as fb  # noqa: E402
import hero_lib as hl  # noqa: E402
import bench_tools as bt  # noqa: E402
from hero_lib import Faceted, revolve, ring_rrect, ring_round, tube  # noqa: E402

# (sRGB hex, Unity smoothness, Unity metallic): the house's warm, muted, metallic-0 tools (the art style guide)
UP_MATERIALS = {
    'BT_Handle_Red':  ('#B23A2B', 0.30, 0.0),   # the Magnetic Driver's handle and cap ring: a red the rest has nowhere else
    'BT_Magnet_Red':  ('#CE3B2C', 0.55, 0.0),   # the ring magnets' painted red, glossier than the rubber handle
    'BT_Wood_Walnut': ('#6B4A2E', 0.40, 0.0),   # the Wide Brush's lacquered walnut handle
}
TABLE = dict(bt.BT_MATERIALS)
TABLE.update(UP_MATERIALS)


def M(name):
    return hl.material(TABLE, name)


# ----------------------------------------------------------------------------- the Magnetic Driver

DRIVER_LEVELS = 3
SLEEVE_FROM = .0050          # the sleeve's lower end, 5 mm up the blade: clear of the Phillips fins (they end at 3.6 mm)
WASHER_T, WASHER_R = .0008, .0029   # a steel washer between the magnets (the sleeve's end caps too)
MAGNET_T, MAGNET_R = .0034, .0032   # one ring magnet: 3.4 mm long, 6.4 mm across (the old blade is 3 mm)


def sleeve_top(level):
    """The sleeve's upper end for a level (metres from the tip): washer, then (magnet, washer) per level."""
    return SLEEVE_FROM + WASHER_T + level * (MAGNET_T + WASHER_T)


def magnetic_driver(level):
    """BT_ScrewdriverMagnetic_<level>: the old driver's blade, tip and handle profile; red handle, magnet sleeve."""
    p = Faceted('BT_ScrewdriverMagnetic_%d' % level)
    steel, dark, bright = M('BT_Steel'), M('BT_SteelDark'), M('BT_SteelBright')
    red, magnet, black, white = M('BT_Handle_Red'), M('BT_Magnet_Red'), M('BT_Grip_Black'), M('BT_White')
    # the blade and the Phillips tip: the old driver's own (the far bar's V notch holds the blade 25 mm up)
    p.add('blade', revolve([(.0028, .0015), (.0410, .0015)], sides=10, bottom_tip=(0, 0, .0004)), steel)
    for rot in (0.0, 90.0):
        fin = tube([ring_rrect(0, 0, .0003, bt.TIP_CROSS * .385, .0005, .0001, per_corner=1),
                    ring_rrect(0, 0, .0030, bt.TIP_CROSS, .0005, .0001, per_corner=1),
                    ring_rrect(0, 0, .0036, bt.TIP_CROSS, .0005, .0001, per_corner=1)])
        fb.turn(fin, rot, 'Z')
        p.add('tip fin', fin, dark)
    # the screw holder: steel washers and ring magnets threaded on the blade, the magnets a touch proud of the washers so
    # each reads as its own band (the purpose: they magnetise the tip; one more ring a level holds the screw harder)
    z = SLEEVE_FROM
    p.add('sleeve washer', revolve([(z, WASHER_R), (z + WASHER_T, WASHER_R)], sides=16), bright)
    z += WASHER_T
    for _ in range(level):
        p.add('ring magnet', revolve([(z, MAGNET_R), (z + MAGNET_T, MAGNET_R)], sides=16), magnet)
        z += MAGNET_T
        p.add('sleeve washer', revolve([(z, WASHER_R), (z + WASHER_T, WASHER_R)], sides=16), bright)
        z += WASHER_T
    # the handle: the old driver's profile (its cap sits in the near bar's U notch), in red
    handle = [(.0400, .0020), (.0430, .0030), (.0470, .0042), (.0500, .0046), (.0560, .0045), (.0660, .0045), (.0740, .0049),
              (.0800, .0056), (.0880, .0070), (.1000, .0078), (.1140, .0080), (.1200, .0078), (.1215, .0072), (.1220, .0066)]
    p.add('handle', revolve(handle, sides=16), red)
    cap = [(.1220, .0066), (.1226, .0066), (.1230, .0080), (.1236, .0084), (.1325, .0084), (.1335, .0078), (.1340, .0066)]
    p.add('cap', revolve(cap, sides=16), black)
    # four black soft pads on the grip zone, a touch proud of the red core (the old driver's green pads, inverted)
    for k in range(4):
        pad = fb.zbox(.0068, .0084, -.0032, .0032, .0900, .1180)
        fb.bevel_all(pad, .0007, segments=1)
        fb.turn(pad, 45.0 + 90.0 * k, 'Z')
        p.add('pad', pad, black)
    # the printed horseshoe on the cap's top (the old driver's cross): two legs and a bow, 5 mm across, the legs toward -Y
    for sx in (-1, 1):
        p.add('cap horseshoe', fb.zbox(sx * .0019 - .00055, sx * .0019 + .00055, -.0024, .0004, .1338, .1343), white)
    p.add('cap horseshoe', fb.zbox(-.0024, .0024, .0004, .0015, .1338, .1343), white)
    return p


# ----------------------------------------------------------------------------- the Wide Brush

BRUSH_LEVELS = 2
BRUSH_WIDTH = {1: 1.35, 2: 1.60}     # the bristle block's width against BT_Brush's (23.2 mm at the tip)
BLOCK_THICK = .85                    # a flat wash brush: the block a little thinner than the old brush's in the middle
LENS_EDGE = .10                      # and lens-shaped, as its ferrule pinches it: at its edges a third as thick (sqrt .10)
# The ferrule's half-thickness in the middle where the far bar crosses it (metres), per level. A wide flat ferrule is a
# lens, thick in the middle and pinched at its edges, so its middle sits down into the far bar's V notch as the old ferrule
# did and its edges ride clear of the bar's top; export_bench_tools_upgraded.py solves this number so the brush lies at the
# old brush's seat on both bars (FERRULE_HALF is its answer, kept here so a rebuild gives the same model).
FERRULE_HALF = {1: .00351, 2: .00263}     # 7.0 and 5.3 mm thick in the middle (the old ferrule: 5.8-6.6 mm)


def _tip_offsets(tufts):
    """Each tuft cut a few tenths longer or shorter than its neighbours (bench_tools.brush's pattern, repeated)."""
    base = (.00055, .00010, .00035, 0.0, .00045, .00015)
    return [base[k % len(base)] for k in range(tufts)]


def _lens(points, half_width):
    """A loop's thickness pinched toward its edges: y x sqrt(1 - (x / half)^2), never under sqrt(LENS_EDGE)."""
    out = []
    for x, y, z in points:
        k = math.sqrt(max(LENS_EDGE, 1.0 - (x / half_width) ** 2))
        out.append((x, y * k, z))
    return out


def wide_brush(level, ferrule_half=None):
    """BT_BrushWide_<level>: a wider, lens-shaped block of the old golden bristle in a wider crimped ferrule, on a walnut
    handle. ferrule_half overrides FERRULE_HALF (the export's fit solver)."""
    w = BRUSH_WIDTH[level]
    b = FERRULE_HALF[level] if ferrule_half is None else ferrule_half
    tufts = int(round(bt.BRISTLE_TUFTS * w))          # about 3.9 mm a tuft, as the old brush's
    p = Faceted('BT_BrushWide_%d' % level)
    bristle, steel, walnut = M('BT_Bristle'), M('BT_Steel'), M('BT_Wood_Walnut')
    end_w = .0232 * w
    offsets = _tip_offsets(tufts)

    def tip(x):
        half = end_w / 2 - .0012
        u = min(max((x + half) / (2 * half / tufts), 0.0), tufts - 1e-6)
        k, f = int(u), u - int(u)
        nick = max(0.0, 1.0 - min(f, 1.0 - f) * 5.0)
        return offsets[k] + .00035 * nick
    rows = [  # bench_tools.brush's rows: (z, width, thickness, groove), the width x w and the thickness x BLOCK_THICK
        (None, .0232, .0030, .00050), (.0010, .0238, .0040, .00070), (.0045, .0237, .0049, .00085), (.0085, .0233, .0055, .00090),
        (.0130, .0228, .0058, .00085), (.0175, .0224, .0059, .00070), (.0215, .0221, .0057, .00055), (.0255, .0218, .0053, .00040),
        (.0290, .0212, .0049, .0), (.0330, .0204, .0044, .0),
    ]
    loops = [_lens(bt._bristle_ring(0.0 if z is None else z, sx * w, sy * BLOCK_THICK, g, tip_z=tip if z is None else None,
                                    tufts=tufts), sx * w / 2 + 1e-6)
             for z, sx, sy, g in rows]
    p.add('bristle block', tube(loops), bristle, smooth=True)
    # the ferrule: a lens crimped round the block at the mouth (0.6 mm wider than the block each side), staying wide over
    # the crimp, then gathered over 17 mm to the round handle (a flat wash brush's ferrule); its middle b thick each side at
    # the crimp (the far bar's crossing), growing toward the handle as the old one's does; the two crimp grooves near the
    # handle as the old brush's. Every loop 16 points, so the loft never twists.
    a0 = .0218 * w / 2 + .0006

    def ring(z, rx, ry):
        return ring_round(0, 0, z, rx, ry, sides=16)
    ferrule = [ring(.0255, a0, b), ring(.0262, a0 + .0004, b + .0004), ring(.0275, a0 + .0004, b + .0004),
               ring(.0282, a0, b + .0002), ring(.0320, a0 - .0004, b + .0006),
               ring(.0380, (.0196 + (2 * a0 - .0236) * .55) / 2, max(b + .0008, .0041)),
               ring(.0430, (.0152 + (2 * a0 - .0236) * .22) / 2, max(b + .0010, .0045)),
               ring(.0470, .0056, .0047), ring(.0490, .0049, .0047), ring(.0496, .0045, .0043), ring(.0508, .0045, .0043),
               ring(.0514, .0048, .0046), ring(.0530, .0048, .0046), ring(.0536, .0044, .0042), ring(.0548, .0044, .0042),
               ring(.0554, .0047, .0045), ring(.0580, .0046, .0044)]
    p.add('ferrule', tube(ferrule), steel)
    # the handle: the old brush's (its butt lies in the near bar's U notch), in lacquered walnut
    handle = [ring_round(0, 0, .0560, .0042, .0042, 16), ring_round(0, 0, .0700, .0048, .0044, 16), ring_round(0, 0, .0950, .0058, .0040, 16),
              ring_round(0, 0, .1200, .0064, .0040, 16), ring_round(0, 0, .1380, .0062, .0038, 16), ring_round(0, 0, .1400, .0048, .0028, 16)]
    p.add('handle', tube(handle), walnut)
    return p, w


def wide_brush_bend(ob, w):
    """
    The Bend key, as bench_tools.brush_bend makes BT_Brush's (the bristles bend from the ferrule's mouth like a loaded
    cantilever, their end 25 degrees off and 7.4 mm toward Blender +X, the tips staying on z 0, the end splaying), its
    sideways splay scaled to this block's width so the edges still open about 1 mm.
    """
    from mathutils import Vector as V
    me = ob.data
    bristle = me.materials.find('BT_Bristle')
    verts = set()
    for poly in me.polygons:
        if poly.material_index == bristle:
            verts.update(poly.vertices)
    L = bt.BRUSH_MOUTH
    delta = (2.0 / 3.0) * L * math.radians(bt.BRUSH_BEND_DEG)
    if ob.data.shape_keys is None:
        ob.shape_key_add(name='Basis', from_mix=False)
    key = ob.shape_key_add(name='Bend', from_mix=False)
    half = .0105 * w
    moved = 0
    for i in verts:
        co = me.vertices[i].co
        if co.z >= L:
            continue
        s_ = (L - co.z) / L
        dx = delta * (3 * s_ * s_ - s_ ** 3) / 2.0
        splay_x = (co.x / half) * .0010 * s_ * s_
        y = co.y * (1.0 + .30 * s_ * s_)
        key.data[i].co = V((co.x + dx + splay_x, y, co.z))
        moved += 1
    ob['bend_vertices'] = moved
    return ob


# ----------------------------------------------------------------------------- the list

# (object name, the old tool it replaces on the rest, Unity's ToolType, the UpgradeType it shows, level, what it is)
def pieces():
    out = []
    for level in range(1, DRIVER_LEVELS + 1):
        out.append(('BT_ScrewdriverMagnetic_%d' % level, 'BT_Screwdriver', 'Screwdriver', 'ScrewSpeed', level,
                    "the Magnetic Driver, level %d: the old driver's blade and tip, a red handle, a screw-holder sleeve of %d ring "
                    "magnet%s above the tip; the blade's point is the origin" % (level, level, '' if level == 1 else 's')))
    for level in range(1, BRUSH_LEVELS + 1):
        out.append(('BT_BrushWide_%d' % level, 'BT_Brush', 'Brush', 'ScrubSpeed', level,
                    "the Wide Brush, level %d: a flat wash brush %.2f times the old brush's width on a walnut handle; the "
                    "bristles' ends are the origin; key Bend" % (level, BRUSH_WIDTH[level])))
    return out


def build(name, ferrule_half=None):
    """One upgraded tool, finished (its Bend key on a brush; ferrule_half: the export's fit solver only)."""
    if name.startswith('BT_ScrewdriverMagnetic_'):
        return magnetic_driver(int(name.rsplit('_', 1)[1])).finish()
    if name.startswith('BT_BrushWide_'):
        p, w = wide_brush(int(name.rsplit('_', 1)[1]), ferrule_half)
        ob = p.finish()
        wide_brush_bend(ob, w)
        return ob
    raise KeyError(name)
