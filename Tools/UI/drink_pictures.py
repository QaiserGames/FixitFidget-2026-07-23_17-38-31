"""
The six drinks' pictures: ONE drawing per drink, the same on the ticket, in the speech bubble and on the machine's cap
(2 Nov 2026, Round 1, his decision D3).

WHY. His playtest of 1 Nov: "the players don't know what's coffee, and I kind of have to match it based off the logo, which
takes some time" (N025, 05:46); "The logos are very bad" (N082); "Hot chocolate, which one's that? See, I have to really
look" (N139); the ticket is "one big white Priya icon and then ... a small little coffee logo" (N151). The 26 Oct pictures
were six cups in six browns: two mugs (coffee, hot chocolate), two cups on saucers (tea, espresso), two tall cups (latte,
americano). His pick on the decision page (D3): "One picture per drink on the ticket, bubble and cap; its own shape and
colour; the word under the cap; bigger ticket icons."

So each drink has its own VESSEL, so no two silhouettes read alike at ticket size, and its own COLOUR, the machine's own
(BF_<Drink>: the cap, the tray's chip under its nozzle, and now the picture's main fill):
    Coffee        a tall diner mug, a big round handle, three wisps of steam          dark roast brown  #5c331a
    Tea           a wide teacup on a little foot, a tea bag's tag hanging off its rim  leaf green        #699445
    Hot Chocolate a squat mug under a heap of whipped cream, a chocolate drizzle       cocoa red         #994a2b
    Espresso      a tiny cup on a wide saucer, two small wisps                        slate             #384545
    Americano     a slim 16 oz paper cup to go, its lid and sleeve                     blue              #4d7d8f
    Latte         a footed glass, the foam seen from above with a heart in it          caramel           #cf994a
(The heart is latte art: the one mark every café's latte wears.) Measured as silhouettes (cropped to their own boxes, and as
drawn in the 128 frame), no two overlap more than 0.63 (intersection over union); the 26 Oct set's confused pairs were 0.76
(coffee and hot chocolate), 0.75 (tea and espresso) and 0.86 (latte and americano).

WHAT. Every picture is a list of pieces on the icons' 128 px grid (y down), in drawing order, each one shape the 2D sheet and
the 3D cap both use, so the two can't drift (the 26 Oct caps copied the icon's numbers by hand):
    ('part', shape, colour, layer)       a solid with its ink outline: the ink is the shape itself, the colour is the shape
                                         OUTLINE px inside it (PIL draws an outline inside its box; the cap does the same,
                                         an ink plate with the coloured part inset on it)
    ('union', [shapes], colour, layer)   several shapes as one solid with ONE outline round them all (the cream's heap): every
                                         shape's ink first, then every shape's colour, so no outline shows inside
    ('detail', shape, colour, layer)     a flat fill on the part under it, no outline (a liquid's surface, a sleeve, a heart)
    ('stroke', points, width, closed, colour, layer)  a line (a handle, steam, a string; the drizzle in its own colour),
                                         its centre line and width, drawn with a round pen
layer: on the cap a piece of a higher layer stands prouder than every piece of a lower one, so what the 2D drawing paints
over stands over it in relief, never coplanar (a stroke of layer L lies just under layer L's parts: the espresso's handle,
layer 1, is over the saucer, layer 0, and under the cup, layer 1; a detail lies on its own part, under the next layer).
Shapes are point lists (convex, so the inset is exact enough: rounded rectangles and ellipses are inset exactly).

Used by:
  Tools/UI/draw_button_icons.py        drink(kind): the sheet's drink_* icons (the tickets, the bubbles, the machine's line)
  Tools/Blender/drink_buttons.py       the caps' pictures in relief (DB2_Picture_<Name>)
  Assets/Scripts/Diagnostics/DrinkButtonsCheck.cs compares the two by their silhouettes, in pixels, in the game
Run this file on its own for a preview sheet and the silhouettes' overlaps: python3 Tools/UI/drink_pictures.py [out.png]
"""
import math

GRID = 128
OUTLINE = 5.0           # the icons' ink outline, grid px (the sheet's house outline: draw_button_icons O = width s(5))

# The kinds in the sheet's order (draw_button_icons.all_icons: every icon after them keeps its place on the sheet).
KINDS = ('latte', 'coffee', 'tea', 'espresso', 'hotchocolate', 'americano')

# Each drink: the sheet's icon name, the machine's paddle (BeverageDispenserV2.fbx: Cocoa is Hot Chocolate), the drink's
# own name (DrinkDefinition.drinkName), and the word under its cap (the shortest word nobody can misread: only Hot
# Chocolate is shortened, to Cocoa, the machine's own name for it).
DRINKS = {
    'coffee':       {'icon': 'drink_coffee',       'paddle': 'Coffee',    'name': 'Coffee',        'word': 'Coffee'},
    'tea':          {'icon': 'drink_tea',          'paddle': 'Tea',       'name': 'Tea',           'word': 'Tea'},
    'hotchocolate': {'icon': 'drink_hotchocolate', 'paddle': 'Cocoa',     'name': 'Hot Chocolate', 'word': 'Cocoa'},
    'espresso':     {'icon': 'drink_espresso',     'paddle': 'Espresso',  'name': 'Espresso',      'word': 'Espresso'},
    'americano':    {'icon': 'drink_americano',    'paddle': 'Americano', 'name': 'Americano',     'word': 'Americano'},
    'latte':        {'icon': 'drink_latte',        'paddle': 'Latte',     'name': 'Latte',         'word': 'Latte'},
}
PADDLE_ORDER = ('Coffee', 'Tea', 'Cocoa', 'Espresso', 'Americano', 'Latte')   # left to right on the machine
KIND_OF_PADDLE = {d['paddle']: k for k, d in DRINKS.items()}

# The palette. The six drink colours are the machine's own BF_<Drink> (BeverageStationSetup.AssignModelMaterials, as sRGB):
# the cap, the tray's chip and the picture's main fill are one colour. The rest are the icons' house colours (UiSkin).
PALETTE = {
    'Ink':        ('#1f1b17', "the icons' ink: every outline, handles, steam, strings"),
    'Paper':      ('#f7f3ee', 'paper: the label, saucers, cream, foam, the tag'),
    'Lid':        ('#e9e2d6', "the americano's lid"),
    'Coffee':     ('#5c331a', "Coffee's colour (BF_Coffee): the mug"),
    'CoffeeTop':  ('#2b170b', "the coffee's surface"),
    'Tea':        ('#699445', "Tea's colour (BF_Tea): the teacup, the leaf on the tag"),
    'TeaLiquor':  ('#e0a83e', "the tea's surface"),
    'Cocoa':      ('#994a2b', "Hot Chocolate's colour (BF_Cocoa): the mug"),
    'Drizzle':    ('#5a2d17', 'the chocolate sauce on the cream'),
    'Espresso':   ('#384545', "Espresso's colour (BF_Espresso): the tiny cup"),
    'Crema':      ('#c8894a', "the espresso's crema"),
    'Americano':  ('#4d7d8f', "Americano's colour (BF_Americano): the paper cup"),
    'Sleeve':     ('#2f5866', "the americano's sleeve, a deeper blue"),
    'Latte':      ('#cf994a', "Latte's colour (BF_Latte): the latte in its glass"),
    'LatteShot':  ('#8a5626', "the espresso's band in the latte, the heart in its foam"),
}
DRINK_COLOUR = {'coffee': 'Coffee', 'tea': 'Tea', 'hotchocolate': 'Cocoa', 'espresso': 'Espresso',
                'americano': 'Americano', 'latte': 'Latte'}


def hex_rgb(hexstr):
    h = hexstr.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


# ----------------------------------------------------------------------------- shapes (point lists, grid px, y down)

def rrect(x0, y0, x1, y1, r, n=8):
    """A rounded rectangle's outline, clockwise on the screen (y down), n segments a corner."""
    r = max(0.0, min(r, (x1 - x0) / 2.0, (y1 - y0) / 2.0))
    if r <= 1e-6:
        return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]
    pts = []
    for cx, cy, a0 in ((x1 - r, y0 + r, -90.0), (x1 - r, y1 - r, 0.0), (x0 + r, y1 - r, 90.0), (x0 + r, y0 + r, 180.0)):
        for k in range(n + 1):
            a = math.radians(a0 + 90.0 * k / n)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return dedupe(pts)


def ellipse(x0, y0, x1, y1, n=48):
    cx, cy, rx, ry = (x0 + x1) / 2.0, (y0 + y1) / 2.0, (x1 - x0) / 2.0, (y1 - y0) / 2.0
    return [(cx + rx * math.cos(2 * math.pi * k / n), cy + ry * math.sin(2 * math.pi * k / n)) for k in range(n)]


def bowl(x0, y0, x1, y1, foot, n=32):
    """A teacup's bowl: its rim the chord at y0 from x0 to x1, its sides the lower part of an ellipse curving in to a flat
    bottom `foot` wide at y1 (convex)."""
    cx, rx = (x0 + x1) / 2.0, (x1 - x0) / 2.0
    # the ellipse (centre (cx, y0), radii rx, ry) is foot/2 wide at depth y1 - y0: (foot/2/rx)^2 + ((y1-y0)/ry)^2 = 1
    ry = (y1 - y0) / math.sqrt(max(1e-6, 1.0 - (foot / 2.0 / rx) ** 2))
    a_end = math.asin(min(1.0, (y1 - y0) / ry))
    pts = []
    for k in range(n + 1):                      # the right side, from the rim down to the bottom's right corner
        a = a_end * k / n
        pts.append((cx + rx * math.cos(a), y0 + ry * math.sin(a)))
    for k in range(n + 1):                      # the left side, from the bottom's left corner up to the rim
        a = a_end * (n - k) / n
        pts.append((cx - rx * math.cos(a), y0 + ry * math.sin(a)))
    return dedupe(pts)


def dome(x0, y0, x1, y1, n=32):
    """A dome: the upper half of an ellipse standing on the chord at y1."""
    cx, rx, ry = (x0 + x1) / 2.0, (x1 - x0) / 2.0, (y1 - y0)
    return [(cx - rx * math.cos(math.pi * k / n), y1 - ry * math.sin(math.pi * k / n)) for k in range(n + 1)]


def fillet(pts, corners, r, n=8):
    """The convex outline pts with the vertices at the indices `corners` rounded to radius r (an arc tangent to both
    edges, as a pen would round them)."""
    out = []
    m = len(pts)
    for i, v in enumerate(pts):
        if i not in corners:
            out.append(v)
            continue
        a, b = pts[i - 1], pts[(i + 1) % m]
        d1 = (v[0] - a[0], v[1] - a[1])
        d2 = (b[0] - v[0], b[1] - v[1])
        l1, l2 = math.hypot(*d1), math.hypot(*d2)
        d1, d2 = (d1[0] / l1, d1[1] / l1), (d2[0] / l2, d2[1] / l2)
        cos_t = max(-1.0, min(1.0, -(d1[0] * d2[0] + d1[1] * d2[1])))   # the inner angle at v
        theta = math.acos(cos_t)
        t = r / math.tan(theta / 2.0)
        p1 = (v[0] - d1[0] * t, v[1] - d1[1] * t)
        p2 = (v[0] + d2[0] * t, v[1] + d2[1] * t)
        bis = (-d1[0] + d2[0], -d1[1] + d2[1])
        lb = math.hypot(*bis) or 1.0
        c = (v[0] + bis[0] / lb * r / math.sin(theta / 2.0), v[1] + bis[1] / lb * r / math.sin(theta / 2.0))
        a1 = math.atan2(p1[1] - c[1], p1[0] - c[0])
        a2 = math.atan2(p2[1] - c[1], p2[0] - c[0])
        da = (a2 - a1 + math.pi) % (2 * math.pi) - math.pi      # the short way round
        out += [(c[0] + r * math.cos(a1 + da * k / n), c[1] + r * math.sin(a1 + da * k / n)) for k in range(n + 1)]
    return dedupe(out)


def tumbler(x0, x1, y0, bx0, bx1, y1, r):
    """A glass's bowl: its top edge x0..x1 at y0, its sides straight down to a bottom bx0..bx1 at y1, the bottom corners
    rounded r (convex)."""
    return fillet([(x0, y0), (x1, y0), (bx1, y1), (bx0, y1)], (2, 3), r)


def heart(cx, cy, w, n=48):
    """A heart (the latte's art) w across, centred on (cx, cy): the classic curve x = 16 sin^3 t, y = 13 cos t - 5 cos 2t
    - 2 cos 3t - cos 4t. Not convex (its notch), so it is only ever a flat detail, never inset."""
    raw = []
    for k in range(n):
        t = 2 * math.pi * k / n
        raw.append((16 * math.sin(t) ** 3, 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)))
    xs, ys = [p[0] for p in raw], [p[1] for p in raw]
    s = w / (max(xs) - min(xs))
    mx, my = (max(xs) + min(xs)) / 2.0, (max(ys) + min(ys)) / 2.0
    return dedupe([(cx + (x - mx) * s, cy - (y - my) * s) for x, y in raw])


def dedupe(pts, eps=1e-6):
    out = []
    for p in pts:
        if not out or abs(p[0] - out[-1][0]) > eps or abs(p[1] - out[-1][1]) > eps:
            out.append(p)
    if len(out) > 1 and abs(out[0][0] - out[-1][0]) < eps and abs(out[0][1] - out[-1][1]) < eps:
        out.pop()
    return out


def area(pts):
    n = len(pts)
    return sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n)) / 2.0


def offset(pts, d):
    """The outline moved d outward (d < 0: inward), for a convex outline: each edge moved along its normal, the corners
    where the moved edges meet (a very sharp corner is limited, so an inset never flips)."""
    n = len(pts)
    sign = 1.0 if area(pts) > 0 else -1.0
    normals = []
    for i in range(n):
        ax, ay = pts[i]
        bx, by = pts[(i + 1) % n]
        tx, ty = bx - ax, by - ay
        L = math.hypot(tx, ty) or 1.0
        normals.append((sign * ty / L, -sign * tx / L))
    out = []
    for i in range(n):
        n1, n2 = normals[i - 1], normals[i]
        dot = max(-0.5, n1[0] * n2[0] + n1[1] * n2[1])
        mx, my = (n1[0] + n2[0]) * d / (1.0 + dot), (n1[1] + n2[1]) * d / (1.0 + dot)
        out.append((pts[i][0] + mx, pts[i][1] + my))
    return out


class Shape:
    """A convex outline that knows its exact inset (a rounded rectangle, an ellipse) or works it out (a polygon)."""

    def __init__(self, kind, args):
        self.kind, self.args = kind, args

    def points(self):
        if self.kind == 'rrect':
            return rrect(*self.args)
        if self.kind == 'ellipse':
            return ellipse(*self.args)
        if self.kind == 'bowl':
            return bowl(*self.args)
        if self.kind == 'dome':
            return dome(*self.args)
        if self.kind == 'tumbler':
            return tumbler(*self.args)
        if self.kind == 'heart':
            return heart(*self.args)
        return list(self.args)

    def inset(self, d):
        if self.kind == 'rrect':
            x0, y0, x1, y1, r = self.args[:5]
            return Shape('rrect', (x0 + d, y0 + d, x1 - d, y1 - d, max(0.0, r - d)))
        if self.kind == 'ellipse':
            x0, y0, x1, y1 = self.args[:4]
            return Shape('ellipse', (x0 + d, y0 + d, x1 - d, y1 - d))
        return Shape('poly', tuple(offset(self.points(), -d)))


def R(x0, y0, x1, y1, r):
    return Shape('rrect', (x0, y0, x1, y1, r))


def E(x0, y0, x1, y1):
    return Shape('ellipse', (x0, y0, x1, y1))


def P(*pts):
    return Shape('poly', tuple(pts))


def ring_line(x0, y0, x1, y1, width):
    """An ellipse outline of that width lying inside the box (as PIL draws one): its centre line."""
    h = width / 2.0
    return ellipse(x0 + h, y0 + h, x1 - h, y1 - h, 40)


def wisp(cx, top, amp, height, n=13):
    """One wisp of steam: a sine from the bottom up, as draw_button_icons.steam drew it."""
    return [(cx + amp * math.sin(k / (n - 1.0) * math.pi * 2), top + height - height * k / (n - 1.0)) for k in range(n)]


def inside_at(shape, y):
    """Where a part's colour runs at height y: the left and right of its inset (its ink outline left out)."""
    pts = shape.inset(OUTLINE).points()
    xs = []
    for i in range(len(pts)):
        (ax, ay), (bx, by) = pts[i], pts[(i + 1) % len(pts)]
        if (ay - y) * (by - y) <= 0 and ay != by:
            xs.append(ax + (bx - ax) * (y - ay) / (by - ay))
    return min(xs), max(xs)


def band(shape, y0, y1):
    """A band across a part from y0 to y1, exactly as wide as its colour there (a sleeve, a layer), so it never paints
    over the part's outline."""
    (l0, r0), (l1, r1) = inside_at(shape, y0), inside_at(shape, y1)
    return P((l0, y0), (r0, y0), (r1, y1), (l1, y1))


def cream_heap(cx=56.0, base=86.0, rx=40.0, ry=58.0, puff=15.5):
    """Whipped cream piled on a mug: a dome filled solid (so no outline shows inside the heap) with round puffs set on
    its edge, so the heap's one outline is lumpy, the way piped cream is; the top puff a little bigger."""
    shapes = [Shape('dome', (cx - rx, base - ry, cx + rx, base))]
    for deg in (172, 138, 104, 76, 42, 8):
        a = math.radians(deg)
        x, y = cx + rx * math.cos(a), base - ry * math.sin(a)
        r = puff * (1.12 if 60 < deg < 120 else 1.0)
        shapes.append(E(x - r, y - r, x + r, y + r))
    return shapes


# ----------------------------------------------------------------------------- the six pictures


def pieces(kind):
    """The drawing, in order (see the header)."""
    if kind == 'coffee':
        # A tall diner mug: straight sides, a big round handle, the coffee's dark surface at its mouth, three wisps of steam.
        return [
            ('stroke', ring_line(78, 52, 120, 104, 11), 11, True, 'Ink', 0),       # the handle, behind the mug
            ('part', R(20, 42, 88, 124, 12), 'Coffee', 0),
            ('part', E(20, 32, 88, 54), 'CoffeeTop', 1),                            # the mouth, the coffee in it
            ('stroke', wisp(34, 4, 5, 22), 5, False, 'Ink', 2),
            ('stroke', wisp(54, 2, 5, 24), 5, False, 'Ink', 2),
            ('stroke', wisp(74, 4, 5, 22), 5, False, 'Ink', 2),
        ]
    if kind == 'tea':
        # A wide teacup curving in to its little foot, amber tea at its mouth, the tea bag's string over the rim and its tag
        # hanging outside on the left (the tag is tea's mark: a green leaf on it). No steam: coffee and espresso have it.
        return [
            ('stroke', ring_line(96, 50, 126, 84, 9), 9, True, 'Ink', 1),           # the handle, behind the cup
            ('part', R(42, 100, 90, 116, 5), 'Tea', 0),                             # the foot
            ('part', Shape('bowl', (16, 50, 116, 104, 44)), 'Tea', 1),              # the bowl
            ('part', E(16, 40, 116, 60), 'TeaLiquor', 2),                           # the mouth, the tea in it
            ('stroke', [(50, 50), (36, 44), (22, 44), (14, 52), (13, 62)], 4, False, 'Ink', 3),   # the string, over the rim
            ('part', R(0, 60, 28, 96, 5), 'Paper', 3),                              # the tag
            ('detail', E(7, 69, 21, 87), 'Tea', 3),                                 # its leaf
        ]
    if kind == 'hotchocolate':
        # A squat, wide mug (wider than it is tall) under a heap of whipped cream, puffs piled like a cloud (the back ones
        # first, the front ones over them, so the cream's own outline shows its lumps), two marshmallows in it.
        return [
            ('stroke', ring_line(88, 78, 122, 116, 11), 11, True, 'Ink', 0),        # the handle
            ('part', R(8, 76, 100, 124, 14), 'Cocoa', 0),
            ('union', cream_heap(), 'Paper', 1),                                    # the cream: one heap, lumps in its edge
            # A chocolate drizzle across it, a smooth wave (fold lines, or two marshmallows, on a white heap made a face; a
            # sharp zigzag read as a letter W).
            ('stroke', [(26 + 64 * t / 40.0, 60 + 7 * math.sin(t / 40.0 * math.pi * 5)) for t in range(41)], 6, False, 'Drizzle', 2),
        ]
    if kind == 'espresso':
        # A tiny cup on a wide saucer: small against its saucer is what says "espresso"; the crema at its mouth, two wisps.
        return [
            ('part', E(4, 98, 124, 124), 'Paper', 0),                               # the saucer
            ('stroke', ring_line(78, 68, 104, 96, 8), 8, True, 'Ink', 1),           # the handle: over the saucer, behind the cup
            ('part', R(36, 66, 86, 110, 12), 'Espresso', 1),
            ('part', E(36, 58, 86, 76), 'Crema', 2),                                # the mouth, the crema in it
            ('stroke', wisp(52, 26, 4, 24), 5, False, 'Ink', 3),
            ('stroke', wisp(70, 26, 4, 24), 5, False, 'Ink', 3),
        ]
    if kind == 'americano':
        # A tall paper cup to go: blue, narrowing to its foot, a deeper blue sleeve, the lid and its sip bump.
        # A 16 oz cup's proportions (about 90 mm across the top, 150 tall): taller and slimmer than anything else here, so
        # it never reads as the latte's glass beside it (their silhouettes overlap 0.61; a wide cup made it 0.76).
        cup = P((35, 34), (93, 34), (84, 124), (44, 124))
        (a0, b0), (a1, b1) = inside_at(cup, 64), inside_at(cup, 94)
        return [
            ('part', cup, 'Americano', 0),
            ('detail', band(cup, 64, 94), 'Sleeve', 0),
            ('stroke', [(a0, 64), (b0, 64)], 4, False, 'Ink', 1),                    # the sleeve's edges, over the sleeve
            ('stroke', [(a1, 94), (b1, 94)], 4, False, 'Ink', 1),
            ('part', R(32, 20, 96, 40, 7), 'Lid', 1),                               # the lid, a little wider than the cup
            ('part', R(46, 4, 82, 26, 6), 'Lid', 2),                                # its sip bump
        ]
    if kind == 'latte':
        # A footed glass of latte (the only picture on a stem), a band of espresso through it, the foam seen from above as
        # its mouth with a heart in it.
        glass = Shape('tumbler', (16, 112, 28, 34, 94, 98, 14))
        return [
            ('part', E(28, 106, 100, 126), 'Paper', 0),                             # the foot
            ('part', R(54, 88, 74, 114, 3), 'Latte', 1),                            # the stem, over the foot
            ('part', glass, 'Latte', 2),                                            # the glass, wider at its mouth
            ('detail', band(glass, 70, 80), 'LatteShot', 2),                        # the espresso's band
            ('detail', R(28, 50, 34, 66, 3), 'Paper', 2),                           # the glass's shine
            ('part', E(8, 6, 120, 52), 'Paper', 3),                                 # the foam: the glass's mouth, wider
            ('detail', Shape('heart', (64, 29.5, 36)), 'LatteShot', 3),             # latte art
        ]
    raise ValueError(kind)


# ----------------------------------------------------------------------------- the 2D drawing (the icon sheet's way)


def draw(kind, size=128, ss=4):
    """The picture as an RGBA image, size x size: drawn at ss x and shrunk (Lanczos), as every icon on the sheet is."""
    from PIL import Image, ImageDraw
    k = size * ss / float(GRID)
    img = Image.new('RGBA', (size * ss, size * ss), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    def sc(pts):
        return [(x * k, y * k) for x, y in pts]

    ink = hex_rgb(PALETTE['Ink'][0]) + (255,)
    for piece in pieces(kind):
        what = piece[0]
        if what == 'part':
            _, shape, colour, _layer = piece
            d.polygon(sc(shape.points()), fill=ink)
            d.polygon(sc(shape.inset(OUTLINE).points()), fill=hex_rgb(PALETTE[colour][0]) + (255,))
        elif what == 'union':
            _, shapes, colour, _layer = piece
            for shape in shapes:
                d.polygon(sc(shape.points()), fill=ink)
            for shape in shapes:
                d.polygon(sc(shape.inset(OUTLINE).points()), fill=hex_rgb(PALETTE[colour][0]) + (255,))
        elif what == 'detail':
            _, shape, colour, _layer = piece
            d.polygon(sc(shape.points()), fill=hex_rgb(PALETTE[colour][0]) + (255,))
        elif what == 'stroke':
            # Segment by segment with a round dot at every point (a round pen): no seam where a ring closes, no notch at a
            # sharp turn, and the same outline the cap's ribbon has.
            _, line, width, closed, colour, _layer = piece
            pen = hex_rgb(PALETTE[colour][0]) + (255,)
            pts = sc(line + ([line[0]] if closed else []))
            r = width * k / 2.0
            for a, b in zip(pts, pts[1:]):
                d.line([a, b], fill=pen, width=max(1, int(round(width * k))))
            for x, y in pts:
                d.ellipse([x - r, y - r, x + r, y + r], fill=pen)
    return img.resize((size, size), Image.LANCZOS)


def silhouette(img, threshold=128):
    """The picture's silhouette: the pixels its alpha covers (a list of rows of booleans)."""
    a = img.getchannel('A')
    w, h = a.size
    px = a.load()
    return [[px[x, y] >= threshold for x in range(w)] for y in range(h)]


def normalised(mask, out=64):
    """The silhouette cropped to its own box and set in an out x out frame, its longer side filling it (the lab's way)."""
    h, w = len(mask), len(mask[0])
    ys = [y for y in range(h) if any(mask[y])]
    xs = [x for x in range(w) if any(mask[y][x] for y in range(h))]
    if not ys:
        return [[False] * out for _ in range(out)]
    x0, x1, y0, y1 = min(xs), max(xs) + 1, min(ys), max(ys) + 1
    side = max(x1 - x0, y1 - y0)
    cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
    res = []
    for j in range(out):
        row = []
        for i in range(out):
            sx = cx + ((i + 0.5) / out - 0.5) * side
            sy = cy + ((j + 0.5) / out - 0.5) * side
            xi, yi = int(math.floor(sx)), int(math.floor(sy))
            row.append(0 <= xi < w and 0 <= yi < h and mask[yi][xi])
        res.append(row)
    return res


def overlap(a, b):
    """Intersection over union of two silhouettes of one size."""
    inter = union = 0
    for ra, rb in zip(a, b):
        for pa, pb in zip(ra, rb):
            inter += pa and pb
            union += pa or pb
    return inter / float(union) if union else 0.0


if __name__ == '__main__':
    import sys
    from PIL import Image
    out = sys.argv[1] if len(sys.argv) > 1 else 'drink_pictures_preview.png'
    pics = {k: draw(k) for k in KINDS}
    sil = {k: normalised(silhouette(v)) for k, v in pics.items()}
    raw = {k: silhouette(v) for k, v in pics.items()}
    print('silhouette overlaps (IoU), cropped to their boxes / as drawn in the 128 frame:')
    for i, a in enumerate(KINDS):
        for b in KINDS[i + 1:]:
            print('  %-13s %-13s %.2f / %.2f' % (a, b, overlap(sil[a], sil[b]), overlap(raw[a], raw[b])))
    sizes = (128, 64, 48, 44, 36, 32)
    sheet = Image.new('RGBA', (len(KINDS) * 140 + 10, sum(sizes) + 10 * len(sizes) + 10), (247, 243, 238, 255))
    for i, kind in enumerate(KINDS):
        y = 10
        for s in sizes:
            sheet.alpha_composite(draw(kind, s), (10 + i * 140, y))
            y += s + 10
    sheet.save(out)
    print('wrote', out)
