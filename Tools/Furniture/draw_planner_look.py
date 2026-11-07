#!/usr/bin/env python3
"""
THE PLANNER LOOK, DRAWN FROM THE RULES' DATA (7 Nov 2026, Round 4 F; his l4 a: "the planner look"). A review picture, not a Unity
frame: the café from straight above as Arrange draws it (ArrangeGhost's colours: the paper wash over the floor and its 25 cm grid,
the walls as ink outlines, the room's fixed things inked, the pieces in chalk, the ghost's footprint as it truly stands, its stand
rings, the turn arrow, what's in the way flashing red), on FurnitureRulesCheck's café (read by the rules' twin), three moments:

  1. a bistro turned an eighth at (-1.00, 1.75): green (the rules judge its turned footprint's bounding box, dashed);
  2. a square table at (1.00, 9.50), where the aisle rule refused it: yellow, "Tight for Ace", placed anyway;
  3. a square table at (0.00, 1.25): red, "Blocks the door", the door's box flashing.

The Unity frames are FurnitureCheck's photos (02-arrange-strip, 03-green-ghost up close, 02c-red-the-door, 05-yellow-ghost-plate).
Run:  python3 Tools/Furniture/draw_planner_look.py [out.png]
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import furniture_rules as fr  # noqa: E402

S = 34.0                      # px per metre
X0, X1, Z0, Z1 = -7.9, 7.9, -0.6, 18.4
W, H = int((X1 - X0) * S), int((Z1 - Z0) * S)
FLOOR = (0x7D, 0x72, 0x66)
PAPER = (0xF7, 0xF3, 0xEE)
RULE = (int(.36 * 255), int(.50 * 255), int(.66 * 255))
INK = (0x1F, 0x1A, 0x17)
CHALK = (255, 250, 240)
GREEN = (0x3F, 0xA6, 0x74)    # UiSkin.BrandBright, about
RED = (242, 66, 51)
YELLOW = (255, 199, 64)
FONT = None
for path in ('/root/r4/F/Assets/Fonts/Baloo2/Baloo2-Bold.ttf', '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'):
    if os.path.exists(path):
        FONT = path
        break


def font(size):
    return ImageFont.truetype(FONT, size) if FONT else ImageFont.load_default()


def px(x, z):
    return ((x - X0) * S, (Z1 - z) * S)


def mix(a, b, t):
    return tuple(int(round(a[i] * (1 - t) + b[i] * t)) for i in range(3))


def rect(d, b, outline=None, fill=None, width=2):
    (x0, z0), (x1, z1) = (b.min[0], b.min[2]), (b.max[0], b.max[2])
    a, c = px(x0, z1), px(x1, z0)
    d.rectangle([a, c], outline=outline, fill=fill, width=width)


def dashed_rect(d, b, colour, width=2, dash=7):
    (x0, z0), (x1, z1) = (b.min[0], b.min[2]), (b.max[0], b.max[2])
    pts = [px(x0, z0), px(x1, z0), px(x1, z1), px(x0, z1), px(x0, z0)]
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        length = math.hypot(bx - ax, by - ay)
        n = max(1, int(length // dash))
        for i in range(0, n, 2):
            t0, t1 = i / n, min(1, (i + 1) / n)
            d.line([(ax + (bx - ax) * t0, ay + (by - ay) * t0), (ax + (bx - ax) * t1, ay + (by - ay) * t1)], fill=colour, width=width)


def turned_corners(local, pivot, yaw):
    """A local box's four corners on the floor, turned as Unity turns them (yaw clockwise seen from above)."""
    r = math.radians(yaw)
    c, s = math.cos(r), math.sin(r)
    out = []
    for (lx, lz) in ((local.min[0], local.min[2]), (local.max[0], local.min[2]), (local.max[0], local.max[2]), (local.min[0], local.max[2])):
        x = lx * c + lz * s
        z = -lx * s + lz * c
        out.append(px(float(pivot[0]) + x, float(pivot[2]) + z))
    return out


def plate(d, at, words, line, colour):
    f1, f2 = font(17), font(13)
    w = max(d.textlength(words, font=f1), d.textlength(line, font=f2)) + 20
    x, y = at[0] - w / 2, at[1] - 58
    d.rounded_rectangle([x, y, x + w, y + 44], radius=8, fill=(255, 255, 255), outline=colour, width=3)
    d.text((x + 10, y + 3), words, fill=INK, font=f1)
    d.text((x + 10, y + 24), line, fill=(90, 84, 78), font=f2)


def arrow(d, pivot, reach, yaw):
    """The turn arrow: an arc round the piece, clockwise (an eighth's way), its head at the far end."""
    cx, cy = px(float(pivot[0]), float(pivot[2]))
    r = (reach + .06) * S / .78 * .84
    start = yaw + 15 - 90
    end = yaw + 95 - 90
    d.arc([cx - r, cy - r, cx + r, cy + r], start=start, end=end, fill=CHALK, width=4)
    a = math.radians(end)
    hx, hy = cx + r * math.cos(a), cy + r * math.sin(a)
    t = a + math.pi / 2
    d.polygon([(hx + 9 * math.cos(t), hy + 9 * math.sin(t)), (hx - 7 * math.cos(a), hy - 7 * math.sin(a)),
               (hx + 7 * math.cos(a), hy + 7 * math.sin(a))], fill=CHALK)


def page(d, data, layout):
    d.rectangle([0, 0, W, H], fill=mix(FLOOR, PAPER, .2))
    # The grid: every 25 cm faint, every metre stronger, inside the room.
    rx0, rx1, rz0, rz1 = fr.RoomX0, fr.RoomX1, fr.RoomZ0, 18.2
    g = .25
    k = 0
    x = math.ceil(rx0 / g) * g
    while x <= rx1 + 1e-6:
        strong = abs(x - round(x)) < 1e-6
        d.line([px(x, rz0), px(x, rz1)], fill=mix(mix(FLOOR, PAPER, .2), RULE, .55 if strong else .25), width=2 if strong else 1)
        x += g
        k += 1
    z = math.ceil(rz0 / g) * g
    while z <= rz1 + 1e-6:
        strong = abs(z - round(z)) < 1e-6
        d.line([px(rx0, z), px(rx1, z)], fill=mix(mix(FLOOR, PAPER, .2), RULE, .55 if strong else .25), width=2 if strong else 1)
        z += g
    # The room's fixed things inked (a light fill), the walls as outlines.
    for b, name in data['fixed']:
        if b.max[1] <= .06:
            continue
        rect(d, b, outline=INK, fill=mix(mix(FLOOR, PAPER, .2), INK, .16), width=2)
    d.rectangle([px(rx0, rz1), px(rx1, rz0)], outline=INK, width=5)
    # The pieces in chalk.
    for p in layout:
        for b in p.solids:
            rect(d, b, outline=CHALK, width=2)


def ghost(d, kind, pivot, yaw, verdict_colour, fill_alpha=.34):
    shape = kind.at(fr.v3(*pivot), yaw, 'ghost')
    overlay = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    for local in kind.boxes:
        pts = turned_corners(local, fr.v3(*pivot), yaw)
        od.polygon(pts, fill=verdict_colour + (int(255 * fill_alpha),), outline=verdict_colour + (255,))
    for st in shape.stands:
        cx, cy = px(float(st[0]), float(st[2]))
        od.ellipse([cx - 9, cy - 9, cx + 9, cy + 9], outline=verdict_colour + (240,), width=3)
    return shape, overlay


def panel(data, title, kind, pivot, yaw, colour, words, line, in_the_way=None, show_aabb=False):
    img = Image.new('RGB', (W, H + 44), (0x1F, 0x1B, 0x17))
    body = Image.new('RGBA', (W, H))
    d = ImageDraw.Draw(body)
    allp = [p.at() for p in data['Own']]
    page(d, data, allp)
    shape, overlay = ghost(d, kind, pivot, yaw, colour)
    body.alpha_composite(overlay)
    d = ImageDraw.Draw(body)
    if show_aabb:
        for b in shape.solids:
            dashed_rect(d, b, INK, width=2)
    if in_the_way is not None:
        rect(d, in_the_way, outline=RED, width=5)
    reach = max(max(abs(float(b.min[0]) - pivot[0]), abs(float(b.max[0]) - pivot[0]), abs(float(b.min[2]) - pivot[2]), abs(float(b.max[2]) - pivot[2]))
                for b in shape.solids)
    arrow(d, pivot, reach, yaw)
    plate(d, px(pivot[0], pivot[2] + reach), words, line, colour)
    img.paste(body.convert('RGB'), (0, 44))
    ImageDraw.Draw(img).text((12, 8), title, fill=(247, 239, 230), font=font(20))
    return img


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join('/root/r4/reports', 'F-planner-look.png')
    data = fr.load()
    k = data['kinds']
    today = fr.map_from_data(data)
    allp = [p.at() for p in data['Own']]
    b45 = fr.check(today, allp, k['Bistro'].at(fr.v3(-1, 0, 1.75), 45, 'Bistro table'))
    sq = fr.check(today, allp, k['Square'].at(fr.v3(1, 0, 9.5), 0, 'Square table'), 90, 1000)
    door = fr.check(today, allp, k['Square'].at(fr.v3(0, 0, 1.25), 0, 'Square table'), 90, 1000)
    print('the twin says:', b45, '|', sq, '|', door)
    panels = [
        panel(data, '1. turned an eighth: green', k['Bistro'], (-1.0, 0.0, 1.75), 45.0, GREEN, 'Bistro table', '2 seats · $80', show_aabb=True),
        panel(data, '2. where the aisle was: yellow', k['Square'], (1.0, 0.0, 9.5), 0.0, YELLOW, sq.words or 'Tight for Ace', 'Square table · $90 · placed anyway'),
        panel(data, '3. the door shut: red', k['Square'], (0.0, 0.0, 1.25), 0.0, RED, door.words or 'Blocks the door', 'Square table · $90', in_the_way=door.in_the_way),
    ]
    sheet = Image.new('RGB', (3 * W + 4 * 12, H + 44 + 24 + 30), (0x1F, 0x1B, 0x17))
    for i, p in enumerate(panels):
        sheet.paste(p, (12 + i * (W + 12), 12))
    ImageDraw.Draw(sheet).text((12, H + 44 + 18), "A drawing from the rules' data (FurnitureRulesCheck's café, the twin's verdicts), straight down; "
                               "the Unity frames are FurnitureCheck's photos 02, 02c, 03 and 05.", fill=(200, 192, 182), font=font(15))
    sheet.save(out)
    print('wrote', out, sheet.size)


if __name__ == '__main__':
    main()
