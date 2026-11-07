#!/usr/bin/env python3
"""
THE FOUR DÉCOR PIECES' CARD PICTURES (7 Nov 2026, Round 4 F; his l4 a: "the planner look... 3-4 looks-only pieces"; N160, "What's a
banquette bay?": plain names and a picture on every card).

The Arrange strip's cards wear each kind's picture from the button icon sheet (NoteIcons.Furniture: furn_bistro ... furn_communal,
Tools/UI/draw_button_icons.py, Builder P's this round). The four new pieces aren't on the sheet yet, so each gets its own 128 px
picture here, drawn with the sheet's own primitives and palette (imported from draw_button_icons.py, read only: the same ink
outline, flat fills and chunky shapes), and Furniture 4 puts it on the kind (FurnitureDefinition.picture). When P adds them to the
sheet (the request in /root/r4/reports/F.md: the four functions below, as they are), the sheet's picture wins and these stay as
the fallback.

  furn_rug         the rug from a little above: a rust field, an oat border, a lozenge, its fringe at both ends;
  furn_plantstand  the stepped stand: three wooden steps, a pot on each, three different plants;
  furn_lamp        the floor lamp: a dark base, the brass pole, the linen drum lit warm at its bottom edge;
  furn_bookshelf   the bookcase from the front: two rows of coloured spines, a small plant on top.

Run:  python3 Tools/Furniture/draw_furniture_cards.py [out folder]
Writes Assets/Art/UI/Furniture/furn_*.png (128 x 128, RGBA) and, beside this report, a contact sheet of all eleven cards' pictures
at the strip's 60 px (the sheet's seven cut from its PNG) when the sheet is in the repo.
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, os.path.join(REPO, 'Tools', 'UI'))
import draw_button_icons as ui  # noqa: E402  (read only: its canvas, outline, palette)
from PIL import Image, ImageDraw  # noqa: E402

s, O, INK, PAPER = ui.s, ui.O, ui.INK, ui.PAPER
WOOD, WOOD_DARK, BRAND, BRAND_DEEP, TERRACOTTA = ui.WOOD, ui.WOOD_DARK, ui.BRAND, ui.BRAND_DEEP, ui.TERRACOTTA
RUST = (0x9e, 0x4f, 0x2e, 255)          # cafe_decor.py CF_RugRust
OAT = (0xd9, 0xcb, 0xaa, 255)           # CF_RugOat
CHARCOAL = (0x38, 0x32, 0x2e, 255)      # CF_RugInk
LINEN = (0xef, 0xe5, 0xcf, 255)         # CF_ShadeLinen
GLOW = (0xff, 0xd8, 0x7a, 255)          # the lit bottom edge (warmer than CF_ShadeGlow, so it reads at 60 px)
BRASS = (0xb8, 0x93, 0x3f, 255)         # T2_Brass
STEEL_DARK = (0x4e, 0x4b, 0x47, 255)    # DC_SteelDark
CREAM_POT = (0xed, 0xe4, 0xd3, 255)     # CF_PotCream
BOOKS = [(0x93, 0x46, 0x2b, 255), (0x4b, 0x5b, 0x6b, 255), (0x6e, 0x77, 0x46, 255), (0xc4, 0x96, 0x2f, 255)]


OL = dict(outline=INK, width=s(4))      # leaves and small parts: the sheet's outline a step lighter, so they don't drown in ink
SHELF_IN = (0x3a, 0x2a, 0x1e, 255)      # the bookcase's open back (CF_Soil's dark brown: the room behind in shadow)


def leaf(d, cx, cy, rx, ry, fill=BRAND):
    d.ellipse([s(cx - rx), s(cy - ry), s(cx + rx), s(cy + ry)], fill=fill, **OL)


def pot(d, cx, top, w, h, fill):
    """A pot from the front: a tapered body under a rim, as the sheet's furn_plant (smaller)."""
    ui.poly(d, [(cx - w / 2 + 2, top + 4), (cx + w / 2 - 2, top + 4), (cx + w / 2 - 5, top + h), (cx - w / 2 + 5, top + h)], fill)
    d.rounded_rectangle([s(cx - w / 2), s(top), s(cx + w / 2), s(top + 7)], radius=s(2), fill=fill, **O)


def icon_furn_rug():
    img, d = ui.canvas(128, 128)
    # The rug from a little above (its near edge wider): a rust field, an oat border with a charcoal line inside it, three
    # oat lozenges down its middle (the model's), its fringe on the two short ends.
    for i in range(8):
        t = i / 7
        y0, y1 = 40 + t * 52, 41 + t * 54
        d.line([(s(6 - 4 * t), s(y1)), (s(16 - 4 * t), s(y1))], fill=INK, width=s(3))
        d.line([(s(112 + 4 * t), s(y1)), (s(122 + 4 * t), s(y1))], fill=INK, width=s(3))
    ui.poly(d, [(18, 36), (110, 36), (118, 98), (10, 98)], RUST)
    ui.poly(d, [(25, 42), (103, 42), (109, 92), (19, 92)], OAT)
    d.polygon([(s(30), s(47)), (s(98), s(47)), (s(103), s(87)), (s(25), s(87))], fill=CHARCOAL)
    d.polygon([(s(33), s(50)), (s(95), s(50)), (s(100), s(84)), (s(28), s(84))], fill=RUST)
    for cx in (40, 64, 88):
        d.polygon([(s(cx), s(55)), (s(cx + 11), s(67)), (s(cx), s(79)), (s(cx - 11), s(67))], fill=OAT)
        d.polygon([(s(cx), s(62)), (s(cx + 5), s(67)), (s(cx), s(72)), (s(cx - 5), s(67))], fill=CHARCOAL)
    return ui.finish(img, 128, 128), 128, 128


def icon_furn_plantstand():
    img, d = ui.canvas(128, 128)
    # Three steps rising to the back (seen a little from the side, so they climb to the right): each an open frame, as the
    # sheet's chair backs are (a dark frame, paper inside), under its wooden tread.
    for (x0, x1, top) in ((8, 46, 98), (46, 84, 76), (84, 120, 54)):
        d.rounded_rectangle([s(x0), s(top), s(x1), s(122)], radius=s(3), fill=WOOD_DARK, **O)
        d.rectangle([s(x0 + 7), s(top + 8), s(x1 - 7), s(116)], fill=PAPER)
    for (x0, x1, top) in ((5, 49, 92), (43, 87, 70), (81, 123, 48)):
        d.rounded_rectangle([s(x0), s(top), s(x1), s(top + 9)], radius=s(3), fill=WOOD, **O)
    # The front pot: a snake plant's upright blades.
    for (x, h, lean) in ((19, 40, -4), (28, 50, 0), (37, 36, 4)):
        ui.poly(d, [(x - 5, 80), (x + 5, 80), (x + 2 + lean, 80 - h), (x - 2 + lean, 80 - h)], BRAND)
    pot(d, 28, 74, 26, 18, TERRACOTTA)
    # The middle one: a pothos, its heart leaves trailing over the step's front.
    for (cx, cy) in ((54, 50), (66, 42), (77, 50)):
        leaf(d, cx, cy, 9, 8)
    pot(d, 65, 52, 26, 18, CREAM_POT)
    for (cx, cy) in ((52, 76), (49, 88)):
        leaf(d, cx, cy, 7, 6)
    # The back one: a pilea's round coins on their stems.
    for (cx, cy) in ((90, 16), (103, 10), (115, 18), (96, 27), (110, 28)):
        d.line([(s(102), s(32)), (s(cx), s(cy))], fill=BRAND_DEEP, width=s(3))
    for (cx, cy) in ((90, 16), (103, 10), (115, 18), (96, 27), (110, 28)):
        leaf(d, cx, cy, 7, 7, (0x6e, 0x9a, 0x55, 255))
    pot(d, 102, 30, 24, 18, TERRACOTTA)
    return ui.finish(img, 128, 128), 128, 128


def icon_furn_lamp():
    img, d = ui.canvas(128, 128)
    # The floor lamp: a dark weighted base, the brass pole with its switch, the linen drum with its warm lit edge, a finial.
    d.ellipse([s(40), s(110), s(88), s(122)], fill=STEEL_DARK, **O)
    d.rounded_rectangle([s(61), s(46), s(67), s(114)], radius=s(2), fill=BRASS, **O)
    d.rounded_rectangle([s(57), s(78), s(71), s(86)], radius=s(2), fill=STEEL_DARK, **O)
    ui.poly(d, [(40, 14), (88, 14), (98, 52), (30, 52)], LINEN)
    d.line([(s(33), s(48)), (s(95), s(48))], fill=GLOW, width=s(6))
    d.ellipse([s(60), s(6), s(68), s(14)], fill=BRASS, **O)
    return ui.finish(img, 128, 128), 128, 128


def icon_furn_bookshelf():
    img, d = ui.canvas(128, 128)
    # The low bookcase from the front: its chestnut frame, three shelves of books in the café's cloth colours (the books
    # are flat fills, the dark back between them their outline), one leaning, a short stack lying down; a small plant on top.
    d.rounded_rectangle([s(12), s(40), s(116), s(122)], radius=s(4), fill=WOOD, **O)
    rows = ((46, 66), (72, 92), (98, 116))
    for (y0, y1) in rows:
        d.rectangle([s(20), s(y0), s(108), s(y1)], fill=SHELF_IN)
    rng = ((12, 18, 0), (10, 15, 1), (13, 17, 2), (11, 19, 3), (12, 14, 0), (10, 18, 2), (12, 16, 1))
    for row, (y0, y1) in enumerate(rows):
        x = 22
        for k, (w, h, c) in enumerate(rng[row:] + rng[:row]):
            colour = BOOKS[(c + row) % 4]
            if row == 1 and k == 4:              # the lying stack on the middle shelf, as the model's
                for j in range(3):
                    d.rounded_rectangle([s(x), s(y1 - 5 * (j + 1)), s(x + 22 - 3 * j), s(y1 - 5 * j - 1)], radius=s(1), fill=BOOKS[(j + 1) % 4])
                x += 25
                continue
            if row == 2 and k == 5:              # a gap and a book leaning on its neighbour
                d.polygon([(s(x + 2), s(y1)), (s(x + 12), s(y1)), (s(x + 19), s(y1 - h + 2)), (s(x + 9), s(y1 - h - 1))], fill=colour)
                x += 22
                continue
            top = max(y0 + 2, y1 - h)
            if x + w > 106:
                break
            d.rounded_rectangle([s(x), s(top), s(x + w), s(y1)], radius=s(1), fill=colour)
            x += w + 2
    for (y0, y1) in rows:
        d.line([(s(16), s(y1 + 2)), (s(112), s(y1 + 2))], fill=INK, width=s(3))
    # The plant on top: a cream pot, heart leaves trailing a little over the top's edge.
    for (cx, cy) in ((50, 22), (64, 14), (78, 22), (44, 36), (86, 34)):
        leaf(d, cx, cy, 9, 8)
    pot(d, 64, 24, 24, 17, CREAM_POT)
    return ui.finish(img, 128, 128), 128, 128


CARDS = (("furn_rug", icon_furn_rug), ("furn_plantstand", icon_furn_plantstand), ("furn_lamp", icon_furn_lamp),
         ("furn_bookshelf", icon_furn_bookshelf))


def contact_sheet(made, path):
    """All eleven cards' pictures at the strip's 60 px on its white card, the sheet's seven first (cut from its PNG)."""
    sheet_png = os.path.join(REPO, 'Assets', 'Data', 'Resources', 'UI', 'ButtonIcons', 'button_icons.png')
    sheet_json = os.path.join(REPO, 'Assets', 'Data', 'Resources', 'UI', 'ButtonIcons', 'button_icons.json')
    tiles = []
    if os.path.exists(sheet_png) and os.path.exists(sheet_json):
        atlas = Image.open(sheet_png).convert('RGBA')
        with open(sheet_json) as fh:
            rects = json.load(fh).get('icons', [])
        rects = {e['name']: e for e in rects} if isinstance(rects, list) else rects
        for name in ('furn_bistro', 'furn_square', 'furn_plant', 'furn_banquette', 'furn_counter', 'furn_lounge', 'furn_communal'):
            r = rects.get(name)
            if r:
                tiles.append((name, atlas.crop((r['x'], r['y'], r['x'] + r['w'], r['y'] + r['h']))))
    tiles += made
    cell, pad = 150, 14
    out = Image.new('RGBA', (len(tiles) * (cell + pad) + pad, cell + 2 * pad + 30), (0x1f, 0x1b, 0x17, 255))
    dr = ImageDraw.Draw(out)
    for i, (name, im) in enumerate(tiles):
        x = pad + i * (cell + pad)
        dr.rounded_rectangle([x, pad, x + cell, pad + cell], radius=12, fill=(255, 255, 255, 255))
        out.alpha_composite(im.resize((60, 60), Image.LANCZOS), (x + 14, pad + 10))
        out.alpha_composite(im.resize((96, 96), Image.LANCZOS), (x + cell - 100, pad + cell - 100))
        dr.text((x + 4, pad + cell + 6), name, fill=(0xf7, 0xef, 0xe6, 255), font=ui.font(18))
    out.save(path)


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, 'Assets', 'Art', 'UI', 'Furniture')
    os.makedirs(out_dir, exist_ok=True)
    made = []
    for name, fn in CARDS:
        img, w, h = fn()
        img.save(os.path.join(out_dir, name + '.png'))
        made.append((name, img))
        print('wrote', os.path.join(out_dir, name + '.png'), img.size)
    review = os.environ.get('FURNITURE_CARDS_REVIEW')
    if review:
        contact_sheet(made, review)
        print('wrote', review)


if __name__ == '__main__':
    main()
