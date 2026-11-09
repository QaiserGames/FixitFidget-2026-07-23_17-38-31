#!/usr/bin/env python3
"""
Button icons for the HUD (19 Oct 2026, playtest 7).

WHY. His girlfriend is dyslexic and plays on a PlayStation pad: "Instead of writing out square, just put the icon."
"I like how you gotta see what button you press, but I can't read fast enough. So icons would look better." Every button
name the game shows is a TextMesh Pro sprite now (PadInput.Label / ControlHints give `<sprite name="ps_cross">`), drawn from
the sheet this script makes. The six drink icons at the end are for Grace's latte card ("Oh, it needs to be bigger, huh?
With images?").

WHAT IT WRITES (run from the repo root, or from anywhere: paths are worked out from this file):
  Assets/Art/Resources/Icons/<family>/<file>.png           ONE FILE PER ICON (8 Nov 2026, Round 6, his call 7, below)
  Assets/Data/Resources/UI/ButtonIcons/button_icons.png    a 2048 x 2048 transparent PNG, the icons packed in rows
  Assets/Data/Resources/UI/ButtonIcons/button_icons.json   where each icon is: name -> x, y, w, h (pixels, origin top left),
                                                           its file, and the PNG's size. Fixit Fidget › UI › Button icons
                                                           (ButtonIconSteps) turns the pair into the TMP sprite asset.

ICONS AS FILES (8 Nov 2026, Round 6; his 7 Nov verdict: "I will be reworking on all the artwork so make sure to have all those
as placeholders, for example the icons of the apps, the icons on the beverage machine"; his call 7: icons as PNG files, one
folder, one registry, a list for his art pass). Every icon on the sheet is also a file in Assets/Art/Resources/Icons, named by
what it is (file_of: glyph/glyph-ps-cross.png, drink/drink-latte.png, app/app-notes.png), and the sheet is packed FROM those
files by Fixit Fidget › UI › Button icons - Make (ButtonIconSteps), so his workflow is: draw over a file, run that step, done.
  * A file is the cell exactly as the sheet shows it (the drawing pasted with its own alpha as the mask, as the sheet always
    pasted it), so packing the placeholders gives back the very same sheet, pixel for pixel: nothing on screen changes.
  * The six drinks are 512 x 512 (his drawings' format, the label README: "one square PNG per drink, 512 x 512"): the same
    drawing drawn at 4 x the size. They are the source of truth for the drinks from now on (Round 2's dial): the sheet's
    128 px cell is the drawing at 128 while the 512 file is the placeholder, and his file shrunk to 128 (Lanczos) once it is
    his (drink(), the loader). The cell's "src" in the JSON is the file it was made from, so the step keeps that cell.
  * A file that is not the one this script last wrote (its fingerprint, "drawn" in the JSON) is his: never overwritten, and
    it is what the sheet shows (copied as it is when it is the cell's size, else shrunk to it with Lanczos).

THE LOOK. The game's cozy, chunky, flat style (UiSkin's palette: Ink #1f1b17, Paper #f7f3ee, Gold #f2a61f).
  Face buttons   128 px discs: an ink disc with a 6 px paper rim and a 6 px soft bottom shade. PlayStation's shapes in their
                 own colours (cross pale blue, circle soft red, square pink, triangle teal-green); Xbox's letters A green,
                 B red, X blue, Y yellow; Nintendo's letters in paper.
  Pills          176 x 112 rounded pills: L1 R1 L2 R2, LB RB LT RT, L R ZL ZR; Options, Share, Create, Touchpad, Menu, View,
                 Plus, Minus.
  D-pad          an ink plus, the pressed arm in paper: up, down, left, right, up/down, left/right.
  Sticks         L and R, each also pressed.
  Keycaps        128 px paper rounded squares, an ink letter, a darker bottom edge: A-Z, 0-9, Esc, Tab, Space (wide), Ctrl,
                 Shift, Enter, the four arrows.
  Mouse          a simple body; the left, right or middle button, or the wheel, in Gold; "drag" with motion lines.
  Drinks         a cup each in its own colour and mark, readable at 32 px. 2 Nov 2026 (Round 1, his D3: "One picture per
                 drink on the ticket, bubble and cap; its own shape and colour"): redrawn from Tools/UI/drink_pictures.py,
                 the one drawing the machine's caps are built from too (Tools/Blender/drink_buttons.py), each its own
                 vessel in the machine's own colour for it; same names, same rects on the sheet.
  Note chips     26 Oct 2026 (Icons on notes): ten 208 px paper chips with a gold rim (note_back_shelf, note_table,
                 note_thrift, note_gnome, note_cups_sleeve, note_cones, note_door, note_bins, note_house, note_machine):
                 the picture before a note's line and on the world pin over the place to go (NoteIcons.cs).
  Furniture      26 Oct 2026 (Icons 2): the seven kinds the Shop sells, plain 128 px pictures (furn_bistro, furn_square,
                 furn_plant, furn_banquette, furn_counter, furn_lounge, furn_communal): the Arrange strip's cards and the
                 phone's YOUR CAFÉ card (NoteIcons.Furniture).
  Items          26 Oct 2026 (Icons 2): the tickets' repair devices and a clock, plain 128 px beside the drinks (item_phone,
                 item_watch, item_camera, item_clock; NoteIcons.ForDevice).
  Kind chips     26 Oct 2026 (Icons 2): a fact's kind on the night's notebook page, 144 px chips (kind_where, kind_owns,
                 kind_when, kind_said, kind_who, kind_secret), and each again on his paper with his rim (kind_*_his).
  The phone's home 2 Nov 2026 (Round 2, his D6 and D11 after the 1 Nov playtest: "It needs to show everything right when
                 you open the phone"; "What is franchising, as someone who doesn't know or is 12 or 13 or 14?"). Tonight is a
                 home screen with app icons, and the goal is a picture of a second café:
                   app_reviews, app_franchise, app_shop, app_notes, app_cafe  128 px tiles (a rounded square in the app's
                     soft colour, an ink outline, its picture): a speech bubble with a heart (never a star: stars are the
                     café's), two cafés (yours, and the next one greyed), a kraft bag, Ace's notebook and pencil, a bistro
                     table and chair (Arrange). RecapPhone draws them 64 px on the home's dock.
                   cafe_ace, cafe_second  176 px: Ace's café front (the green striped awning, the cream wall, the window
                     with a cup, the green door, the sign) and the second one greyed with a gold "2": the Franchise app's
                     picture, the five stars between them.
                   note_second_cafe  the second café on a note chip (paper disc, gold rim, the "2"), for everyone: the end of
                     Tonight's star bar, Day 1's card and the star toasts (NoteIcons.SecondCafe).
                 The badges stay the phone's own drawing (a count changes every evening; one look for the star, the "!" and the
                 numbers). cafe_ace sits at the free end of the note chips' first row and the rest after the word pills,
                 so every older icon keeps its place.
  Round 3        7 Nov 2026 (his 6 Nov playtest). The sheet grows to 2048 x 2560 (SHEET_H): the new rows go under the old ones,
                 so every older icon keeps its x and y.
                   press_l3_ps, press_r3_ps, press_ls_xb, press_rs_xb, press_ls_sw, press_rs_sw  a stick clicked in, for
                     builder N's sneak hint ("We added a L logo for sneak, and it should be L3 or honestly any click"): one
                     glyph per pad family, 176 x 128 (a disc's height, a shoulder pill's width, so "L3" stands LETTER_CAP
                     tall), a gold ring for the press; "L3"/"R3" on a PlayStation pad, "LS"/"RS" on an Xbox one, and the
                     Switch's letter with a gold arrow pressing down (its pad prints no name for the click).
                   pack_cups, pack_beans, upg_driver, upg_machine, upg_bench, upg_shelf, upg_brush, upg_restock  the Shop's
                     tiles ("I would prefer it to look like an actual shopping screen with apps, with icons"): the two packs
                     and one picture per upgrade, by what it does (NoteIcons.ForUpgrade reads UpgradeType). Plain 128 px
                     pictures, the design mock's drawings (/root/pt27/mock-phone, the picture he chose N3 a on).
                   stat_work, stat_guests, stat_finds, stat_reviews, stat_reputation  the money card's tiles on Reviews
                     (Details, "Just a bunch of words"): your work's tools, a guest at a table, a thrift price tag, the
                     Reviews bubble, the café's star.
                   app_today, app_settings  the pause phone's tiles on its bar (it has the night phone's bar now): a sun
                     for Today, a gear for Settings (its Notes is app_notes).
                 The note chips are drawn as before; the sprite asset draws them at the kind chips' size now (ButtonIconSteps:
                 his "Grace's icons were enormous").
                   furn_rug, furn_plantstand, furn_lamp, furn_bookshelf  Round 4 F's four looks-only décor pieces (his l4 a,
                     "3-4 looks-only pieces"; f5 "seats count, décor is looks"), F's own drawings from
                     Tools/Furniture/draw_furniture_cards.py, pasted as they are (only STEEL_DARK renamed DECOR_STEEL_DARK: this
                     script's STEEL_DARK is the Shop's lighter steel). In FURNITURE_ICONS with the seven, but packed at the end of
                     the Round 3 row (DECOR_ICONS), so every other cell keeps its rect.
Letters are set in Baloo 2 Bold (Assets/Fonts/Baloo2, the UI font) when it is there, else Inter Bold (Tools/Blender/fonts).

Every icon is drawn at 4x and shrunk (Lanczos) so the edges are smooth at any size. Requires Pillow.

THE LABELS READ (1 Nov 2026, his playtest; N024, 05:26: "it's literally impossible for me to read L1 or R1 to take a cup";
N037, 08:03: "I can't see what that button is for, what's left"). A line draws an icon at the line's own size: the sheet's
128 px discs at 1.6 x the cap height, about 26 px tall beside 24 px words (ButtonIconSteps). So a pill's "L1" at 48 px on the
sheet came out about 6 px tall on the screen, and "CREATE" at 30 about 4. Every pad label is sized by its letters' height now:
  * the pills' labels (L1 R1 L2 R2, LB RB LT RT, L R ZL ZR) stand PILL_CAP px tall, filling most of the pill, in bold: 13 px
    on the screen beside 22 px words (the HUD's smallest), 14 beside 24;
  * OPTIONS, SHARE and CREATE are wide pills now with their word in big letters, "Options", "Share", "Create" (a word's
    shape reads faster than capitals for a dyslexic reader: his girlfriend plays on this pad), WORD_CAP px tall;
  * the face buttons' letters (Xbox's and the Switch's) and the sticks' L and R stand LETTER_CAP px tall; a pressed stick
    shows its press as a gold rim and a gold letter, so the letter keeps its size.
The rule the labs hold: every pad label at least 12 px tall beside the HUD's smallest words, 22 px (each label's height on
the sheet is in the JSON as label_h). The keyboard's keycaps are not pad labels and keep their sizes.
Every icon keeps its place on the sheet: the pills and discs are redrawn in their own rects, and the three word pills, wider
now, go at the end, their old rects keeping the old pictures unnamed. So a sheet pulled without running the step after it
(Fixit Fidget › UI › Button icons - Make ...) still shows every icon where the old asset looks for it.
"""
import hashlib
import io
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)   # drink_pictures.py, the six drinks' pictures (2 Nov 2026)
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT_DIR = os.path.join(REPO, "Assets", "Data", "Resources", "UI", "ButtonIcons")
PNG_NAME, JSON_NAME = "button_icons.png", "button_icons.json"
# 8 Nov 2026 (Round 6, ICONS AS FILES in the header): the one folder, a file per icon (IconLibrary.cs reads the same rule).
ICON_DIR = os.path.join(REPO, "Assets", "Art", "Resources", "Icons")
DRINK_FILE = 512           # the drinks' files, his format (the sheet's cell stays 128)

# 7 Nov 2026 (Round 3): 2048 wide, 2560 tall (was 2048 x 2048, full since 2 Nov). The new rows go under the old ones, so every
# icon keeps its x and y on the sheet (its rect in the JSON, origin top left); ButtonIconSteps imports the sheet at up to 4096
# now, and its Make step must run again after this sheet is pulled (as after every new sheet: the asset's rects are flipped by
# the sheet's height). Two rows to spare at the bottom.
SHEET_W, SHEET_H = 2048, 2560
SS = 4                     # supersampling
GUTTER = 16                # pixels between icons on the sheet (the sprite rects are tight; this keeps bilinear bleed away)

# UiSkin's palette, and the symbols' own colours.
INK = (0x1f, 0x1b, 0x17, 255)
INK_SHADE = (0x3a, 0x33, 0x2d, 255)        # UiSkin.BandLine: the disc's soft lip
PAPER = (0xf7, 0xf3, 0xee, 255)
PAPER_EDGE = (0xd6, 0xcf, 0xc5, 255)       # a keycap's darker bottom edge
GOLD = (0xf2, 0xa6, 0x1f, 255)
PS_CROSS = (0x8a, 0xbb, 0xf0, 255)         # pale blue
PS_CIRCLE = (0xf0, 0x7a, 0x6a, 255)        # soft red
PS_SQUARE = (0xf2, 0x9c, 0xd0, 255)        # pink
PS_TRIANGLE = (0x5f, 0xd6, 0xb0, 255)      # teal-green
XB_A = (0x7b, 0xc9, 0x5a, 255)
XB_B = (0xe8, 0x5b, 0x4a, 255)
XB_X = (0x5a, 0xa0, 0xee, 255)
XB_Y = (0xf4, 0xc8, 0x2e, 255)

FONT_CANDIDATES = [
    os.path.join(REPO, "Assets", "Fonts", "Baloo2", "Baloo2-Bold.ttf"),
    os.path.join(REPO, "Tools", "Blender", "fonts", "Inter-Bold.otf"),
    "/usr/share/fonts/opentype/inter/Inter-Bold.otf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
]


def find_font():
    for path in FONT_CANDIDATES:
        if os.path.isfile(path):
            return path
    sys.exit("No font found. Put Baloo2-Bold.ttf in Assets/Fonts/Baloo2 or Inter-Bold.otf in Tools/Blender/fonts.")


FONT_PATH = find_font()
_fonts = {}


def font(size):
    size = int(round(size))
    if size not in _fonts:
        _fonts[size] = ImageFont.truetype(FONT_PATH, size)
    return _fonts[size]


# ---------------------------------------------------------------- drawing helpers (all in supersampled pixels)

def canvas(w, h):
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def finish(img, w, h):
    return img.resize((w, h), Image.LANCZOS)


def s(v):
    return v * SS


def text_centred(draw, img, label, size, colour, cx, cy, max_width=None):
    """A label centred on (cx, cy) in supersampled pixels, shrunk to fit max_width when given."""
    f = font(size * SS)
    if max_width is not None:
        while f.getlength(label) > max_width * SS and size > 8:
            size -= 1
            f = font(size * SS)
    # Centre on the glyphs' own box (not the font's line box), so a short word sits dead centre.
    left, top, right, bottom = draw.textbbox((0, 0), label, font=f, anchor="ls")
    width, height = right - left, bottom - top
    draw.text((cx - left - width / 2, cy - top - height / 2), label, font=f, fill=colour, anchor="ls")


def soft_lip(img, mask_fn, w, h, lip=6, colour=INK_SHADE):
    """A soft lighter band along the bottom inside a shape: the shape's mask minus the same mask lifted by `lip`, blurred."""
    full = Image.new("L", img.size, 0)
    mask_fn(ImageDraw.Draw(full), 0)
    lifted = Image.new("L", img.size, 0)
    mask_fn(ImageDraw.Draw(lifted), -s(lip))
    band = Image.new("L", img.size, 0)
    band.paste(full, (0, 0))
    from PIL import ImageChops
    band = ImageChops.subtract(full, lifted)
    band = band.filter(ImageFilter.GaussianBlur(s(2)))
    layer = Image.new("RGBA", img.size, colour)
    img.paste(layer, (0, 0), band)


# ---------------------------------------------------------------- the icons

def disc(symbol_fn):
    """A 128 px face button: paper rim, ink disc, soft bottom lip, then the symbol."""
    w = h = 128
    img, draw = canvas(w, h)
    cx = cy = s(64)
    draw.ellipse([s(0), s(0), s(128), s(128)], fill=PAPER)
    draw.ellipse([s(6), s(6), s(122), s(122)], fill=INK)
    soft_lip(img, lambda d, dy: d.ellipse([s(6), s(6) + dy, s(122), s(122) + dy], fill=255), w, h)
    symbol_fn(ImageDraw.Draw(img), img, cx, cy)
    return finish(img, w, h), w, h, getattr(symbol_fn, "label_h", None)   # a letter's height (1 Nov 2026); a shape has none


PS_STROKE = 12   # the symbols' stroke, sheet pixels: 3 px at the 32 px a line shows them at


def ps_cross(draw, img, cx, cy):
    import math
    arm, thick = s(27), s(PS_STROKE)
    for a in (45, -45):
        dx, dy = math.cos(math.radians(a)) * arm, math.sin(math.radians(a)) * arm
        draw.line([(cx - dx, cy - dy), (cx + dx, cy + dy)], fill=PS_CROSS, width=thick)
        for px, py in ((cx - dx, cy - dy), (cx + dx, cy + dy)):
            draw.ellipse([px - thick / 2, py - thick / 2, px + thick / 2, py + thick / 2], fill=PS_CROSS)


def ps_circle(draw, img, cx, cy):
    r, thick = s(29), s(PS_STROKE)
    draw.ellipse([cx - r, cy - r, cx + r, cy + r], outline=PS_CIRCLE, width=thick)


def ps_square(draw, img, cx, cy):
    r, thick = s(26), s(PS_STROKE)
    draw.rounded_rectangle([cx - r, cy - r, cx + r, cy + r], radius=s(5), outline=PS_SQUARE, width=thick)


def ps_triangle(draw, img, cx, cy):
    # An outlined triangle with rounded corners: the stroke runs along a path at radius Rc (its outer edge then sits at
    # Rc + t, its inner at Rc - t: offsetting an equilateral triangle by d moves its circumradius by 2d). Its box is
    # centred on the disc (the circumcentre sits a quarter radius above the box's middle).
    import math
    rc, thick = s(27), s(PS_STROKE)
    cy = cy + rc / 4
    pts = [(cx + rc * math.cos(math.radians(a)), cy + rc * math.sin(math.radians(a))) for a in (-90, 30, 150)]
    draw.line([pts[0], pts[1], pts[2], pts[0], pts[1]], fill=PS_TRIANGLE, width=thick, joint="curve")


# 1 Nov 2026 (THE LABELS READ, above): how tall a pad label's letters stand on the sheet, in sheet pixels above the baseline.
# A line draws the sheet at (its text size / the sprite asset's point size, about 118.7): at 22 px, 66 px is 12.2 px.
PILL_CAP = 72          # a pill's two characters (L1, ZR): the label fills most of the pill (its ink face is 100 tall)
PILL_MAX_W = 140       # ... and stays clear of the pill's rounded ends
WORD_CAP = 69          # a word pill's word (Options, Share, Create)
LETTER_CAP = 69        # a face button's letter (A, B, X, Y) and a stick's (L, R)
LETTER_MAX_W = 84      # inside the disc's ink and the stick's cap
# The labs' rule: a label at least LABEL_FLOOR_PX tall beside SMALLEST_TEXT_PX words. POINT_SIZE is the sprite asset's
# point size as ButtonIconSteps works it out for Baloo 2 (128 / (1.6 x 0.674)): the check in the editor reads the real one.
LABEL_FLOOR_PX, SMALLEST_TEXT_PX, POINT_SIZE = 12, 22, 118.7


def fitted(label, cap, max_w):
    """The type size (sheet px) at which label's letters stand cap px above the baseline, made smaller to keep max_w wide."""
    f = font(100)
    left, top, right, bottom = f.getbbox(label, anchor="ls")
    size = 100.0 * cap / max(1.0, -top)
    if (right - left) * size / 100.0 > max_w:
        size = 100.0 * max_w / max(1.0, right - left)
    return size


def caps_height(label, size):
    """How tall label's letters stand above the baseline at size (sheet px): the height the labs read as the label's."""
    left, top, right, bottom = font(size * SS).getbbox(label, anchor="ls")
    return -top / SS


def text_on_caps(draw, label, size, colour, cx, cy):
    """A label centred on (cx, cy) (supersampled px) by its letters above the baseline: a descender (the p of Options) hangs
    below and never pushes the word up."""
    f = font(size * SS)
    left, top, right, bottom = draw.textbbox((0, 0), label, font=f, anchor="ls")
    draw.text((cx - left - (right - left) / 2, cy - top / 2), label, font=f, fill=colour, anchor="ls")


def letter(label, colour, size=None):
    # 1 Nov 2026: a face button's letter stands LETTER_CAP px tall (it was 66 px of type: about 8 px on the screen).
    if size is None:
        size = fitted(label, LETTER_CAP, LETTER_MAX_W)

    def fn(draw, img, cx, cy):
        text_on_caps(draw, label, size, colour, cx, cy + s(1))
    fn.label_h = caps_height(label, size)
    return fn


def pill(label=None, symbol_fn=None, size=None):
    """A 176 x 112 rounded pill: paper rim, ink face, soft lip, a label (PILL_CAP tall, bold) or a symbol."""
    w, h = 176, 112
    img, draw = canvas(w, h)
    draw.rounded_rectangle([s(0), s(0), s(176), s(112)], radius=s(44), fill=PAPER)
    draw.rounded_rectangle([s(6), s(6), s(170), s(106)], radius=s(38), fill=INK)
    soft_lip(img, lambda d, dy: d.rounded_rectangle([s(6), s(6) + dy, s(170), s(106) + dy], radius=s(38), fill=255), w, h)
    draw = ImageDraw.Draw(img)
    label_h = None
    if label is not None:
        if size is None:
            size = fitted(label, PILL_CAP, PILL_MAX_W)
            text_on_caps(draw, label, size, PAPER, s(88), s(56) + s(1))
        else:   # the old small pills, kept unnamed where the word pills were: drawn as they always were
            text_centred(draw, img, label, size, PAPER, s(88), s(56) + s(1), max_width=140)
        label_h = caps_height(label, size)
    if symbol_fn is not None:
        symbol_fn(draw, img, s(88), s(56))
    return finish(img, w, h), w, h, label_h


def word_pill(word):
    """1 Nov 2026: a pill as wide as its word, the word WORD_CAP px tall in bold: OPTIONS, SHARE and CREATE that read."""
    size = fitted(word, WORD_CAP, 10000)
    left, top, right, bottom = font(size * SS).getbbox(word, anchor="ls")
    w, h = int(round((right - left) / SS + 2 * 40)), 112   # 40 px each side: the rounded ends and a margin
    img, draw = canvas(w, h)
    draw.rounded_rectangle([s(0), s(0), s(w), s(h)], radius=s(44), fill=PAPER)
    draw.rounded_rectangle([s(6), s(6), s(w - 6), s(h - 6)], radius=s(38), fill=INK)
    soft_lip(img, lambda d, dy: d.rounded_rectangle([s(6), s(6) + dy, s(w - 6), s(h - 6) + dy], radius=s(38), fill=255), w, h)
    draw = ImageDraw.Draw(img)
    text_on_caps(draw, word, size, PAPER, s(w / 2), s(56) + s(1))
    return finish(img, w, h), w, h, caps_height(word, size)


def menu_lines(draw, img, cx, cy):
    for dy in (-s(16), 0, s(16)):
        draw.rounded_rectangle([cx - s(24), cy + dy - s(4), cx + s(24), cy + dy + s(4)], radius=s(4), fill=PAPER)


def view_squares(draw, img, cx, cy):
    a = s(16)
    draw.rounded_rectangle([cx - a - s(8), cy - a - s(8), cx + a - s(8), cy + a - s(8)], radius=s(3), outline=PAPER, width=s(6))
    draw.rounded_rectangle([cx - a + s(8), cy - a + s(8), cx + a + s(8), cy + a + s(8)], radius=s(3), fill=INK, outline=PAPER, width=s(6))


def share_glyph(draw, img, cx, cy):
    # A box with an arrow leaving its top: the DualShock's SHARE mark.
    draw.rounded_rectangle([cx - s(20), cy - s(6), cx + s(20), cy + s(26)], radius=s(4), outline=PAPER, width=s(6))
    draw.rectangle([cx - s(10), cy - s(10), cx + s(10), cy + s(2)], fill=INK)
    draw.line([(cx, cy + s(10)), (cx, cy - s(26))], fill=PAPER, width=s(6))
    draw.polygon([(cx - s(12), cy - s(16)), (cx, cy - s(30)), (cx + s(12), cy - s(16))], fill=PAPER)


def touchpad_glyph(draw, img, cx, cy):
    draw.rounded_rectangle([cx - s(40), cy - s(24), cx + s(40), cy + s(24)], radius=s(10), outline=PAPER, width=s(6))
    draw.line([(cx, cy - s(18)), (cx, cy + s(18))], fill=PAPER, width=s(4))


def plus_glyph(draw, img, cx, cy):
    draw.rounded_rectangle([cx - s(26), cy - s(5), cx + s(26), cy + s(5)], radius=s(5), fill=PAPER)
    draw.rounded_rectangle([cx - s(5), cy - s(26), cx + s(5), cy + s(26)], radius=s(5), fill=PAPER)


def minus_glyph(draw, img, cx, cy):
    draw.rounded_rectangle([cx - s(26), cy - s(5), cx + s(26), cy + s(5)], radius=s(5), fill=PAPER)


def dpad(pressed):
    """An ink plus on a paper rim; the pressed arm(s) in paper ("up", "down", "left", "right", "updown", "leftright")."""
    w = h = 128
    img, draw = canvas(w, h)
    cx = cy = s(64)
    arm, half, r = s(58), s(19), s(10)
    # The rim, then the plus.
    for colour, grow in ((PAPER, s(6)), (INK, 0)):
        draw.rounded_rectangle([cx - half - grow, cy - arm - grow, cx + half + grow, cy + arm + grow], radius=r, fill=colour)
        draw.rounded_rectangle([cx - arm - grow, cy - half - grow, cx + arm + grow, cy + half + grow], radius=r, fill=colour)
    arms = {
        "up": [(cx - half + s(5), cy - arm + s(5), cx + half - s(5), cy - half - s(2))],
        "down": [(cx - half + s(5), cy + half + s(2), cx + half - s(5), cy + arm - s(5))],
        "left": [(cx - arm + s(5), cy - half + s(5), cx - half - s(2), cy + half - s(5))],
        "right": [(cx + half + s(2), cy - half + s(5), cx + arm - s(5), cy + half - s(5))],
    }
    arms["updown"] = arms["up"] + arms["down"]
    arms["leftright"] = arms["left"] + arms["right"]
    # The pressed arm is paper, whole: at the 32 px a line shows it, the arm is 5 px wide, and anything drawn inside it
    # would be noise. The paper arm against the ink plus is the direction.
    for box in arms[pressed]:
        draw.rounded_rectangle(list(box), radius=s(6), fill=PAPER)
    return finish(img, w, h), w, h


def stick(label, pressed):
    """A thumbstick seen from above: a paper ring, an ink cap with its letter, LETTER_CAP tall (1 Nov 2026: it was 54 px of
    type, about 7 px on the screen); pressed: the ring round the cap in gold and the letter gold (the gold ring used to sit
    inside the cap, and the letter shrank to 46 to fit inside it)."""
    w = h = 128
    img, draw = canvas(w, h)
    cx = cy = s(64)
    draw.ellipse([s(0), s(0), s(128), s(128)], fill=PAPER)
    draw.ellipse([s(6), s(6), s(122), s(122)], fill=INK)
    draw.ellipse([s(16), s(16), s(112), s(112)], fill=GOLD if pressed else INK_SHADE)
    draw.ellipse([s(22), s(22), s(106), s(106)], fill=INK)
    soft_lip(img, lambda d, dy: d.ellipse([s(22), s(22) + dy, s(106), s(106) + dy], fill=255), w, h)
    draw = ImageDraw.Draw(img)
    size = fitted(label, LETTER_CAP, LETTER_MAX_W)
    text_on_caps(draw, label, size, GOLD if pressed else PAPER, cx, cy + s(1))
    return finish(img, w, h), w, h, caps_height(label, size)


def keycap(label, wide=False, size=66, arrow=None):
    """A paper keycap with an ink letter, its bottom edge darker (the key's side)."""
    w, h = (256 if wide else 128), 128
    img, draw = canvas(w, h)
    draw.rounded_rectangle([s(0), s(0), s(w), s(h)], radius=s(22), fill=PAPER_EDGE)
    draw.rounded_rectangle([s(0), s(0), s(w), s(h) - s(8)], radius=s(22), fill=PAPER)
    draw.rounded_rectangle([s(0), s(0), s(w), s(h)], radius=s(22), outline=INK, width=s(4))
    cx, cy = s(w / 2), s(60)
    if arrow is not None:
        import math
        a = {"up": -90, "down": 90, "left": 180, "right": 0}[arrow]
        shaft = s(26)
        ex, ey = cx + shaft * math.cos(math.radians(a)), cy + shaft * math.sin(math.radians(a))
        sx, sy = cx - shaft * math.cos(math.radians(a)), cy - shaft * math.sin(math.radians(a))
        draw.line([(sx, sy), (ex, ey)], fill=INK, width=s(11))
        pts = []
        for da, rr in ((0, s(22)), (135, s(20)), (225, s(20))):
            pts.append((ex + rr * math.cos(math.radians(a + da)) - s(6) * math.cos(math.radians(a)),
                        ey + rr * math.sin(math.radians(a + da)) - s(6) * math.sin(math.radians(a))))
        draw.polygon(pts, fill=INK)
    else:
        text_centred(draw, img, label, size, INK, cx, cy, max_width=(w - 24))
    return finish(img, w, h), w, h


def mouse(part):
    """A mouse from above: paper body with an ink outline; the named part in Gold. "drag" adds motion lines."""
    w, h = 112, 128
    img, draw = canvas(w, h)
    bx0, by0, bx1, by1 = s(14), s(6), s(98), s(122)
    body = [bx0, by0, bx1, by1]
    draw.rounded_rectangle(body, radius=s(40), fill=PAPER, outline=INK, width=s(5))
    midx, split = s(56), s(54)
    # The two buttons: the top half, split down the middle.
    draw.line([(bx0, split), (bx1, split)], fill=INK, width=s(5))
    draw.line([(midx, by0), (midx, split)], fill=INK, width=s(5))
    if part in ("left", "right", "drag"):
        mask = Image.new("L", img.size, 0)
        md = ImageDraw.Draw(mask)
        md.rounded_rectangle(body, radius=s(40), fill=255)
        md.rectangle([bx0, split, bx1, by1], fill=0)
        if part == "right":
            md.rectangle([bx0, by0, midx, split], fill=0)
        else:
            md.rectangle([midx, by0, bx1, split], fill=0)
        gold = Image.new("RGBA", img.size, GOLD)
        img.paste(gold, (0, 0), mask)
        draw = ImageDraw.Draw(img)
        draw.rounded_rectangle(body, radius=s(40), outline=INK, width=s(5))
        draw.line([(bx0, split), (bx1, split)], fill=INK, width=s(5))
        draw.line([(midx, by0), (midx, split)], fill=INK, width=s(5))
    # The wheel: a small rounded bar in the middle of the split.
    wheel = [midx - s(7), s(22), midx + s(7), s(46)]
    draw.rounded_rectangle(wheel, radius=s(7), fill=GOLD if part in ("middle", "wheel") else PAPER, outline=INK, width=s(4))
    if part == "wheel":
        # Arrows above and below the wheel.
        for dirn, y in ((-1, s(14)), (1, s(54))):
            draw.polygon([(midx - s(9), y), (midx + s(9), y), (midx, y + dirn * s(9))], fill=GOLD)
    if part == "drag":
        for sx in (s(4), s(108)):
            for dy in (-s(22), 0, s(22)):
                x0, x1 = (sx - s(10), sx) if sx < midx else (sx, sx + s(10))
                draw.line([(x0, s(70) + dy), (x1, s(70) + dy)], fill=INK, width=s(4))
    return finish(img, w, h), w, h


def drink(kind):
    """A drink's picture (2 Nov 2026, Round 1, his D3): the one drawing the ticket, the speech bubble and the machine's cap
    all show, from Tools/UI/drink_pictures.py (the caps are built in Blender from the same pieces). Each drink has its own
    vessel and its own colour, the machine's: a tall mug (Coffee), a teacup with a tag (Tea), a squat mug under whipped cream
    (Hot Chocolate), a tiny cup on a saucer (Espresso), a slim paper cup (Americano), a footed glass with a heart in its foam
    (Latte). Drawn 128 px at SS x and shrunk, like every icon here, in the same rect it always had."""
    import drink_pictures
    return drink_pictures.draw(kind, 128, SS), 128, 128


def drink_file(kind):
    """8 Nov 2026 (Round 6): the drink's file, the same drawing at DRINK_FILE (512) px, drawn at SS x and shrunk like the
    cell: the placeholder for his own drawing (one square PNG per drink, 512 x 512; the label README's hand-off). While it is
    the placeholder the sheet keeps drink()'s 128 px cell, so the sheet doesn't change; once it is his, main() shrinks his
    file to the cell (Lanczos), the README's "make it load his PNG and shrink it to 128"."""
    import drink_pictures
    return drink_pictures.draw(kind, DRINK_FILE, SS)


# ---------------------------------------------------------------- the note chips (26 Oct 2026 (Icons on notes))
# His note (24 Oct): "the notes that are given to you from that guy, or any notes, should have icons so that its easier for
# the player to understand what to do ... only on times when we must." Designer I's ten pictures (review24/designs/I/
# note_icons.py), copied here as drawn, each on its chip: a round paper disc with a gold rim (never an ink disc or a keycap,
# so it can't be read as a button to press). He picked A on 26 Oct: the chip before the line, and the same chip on the
# world pin. NoteIcons.cs says which line wears which. The chip is drawn NOTE_CHIP px on the sheet (1.625 x a disc). Until
# 7 Nov 2026 it drew at that size in a line, ~46 px beside the Now line's 26 px words (2.6 x the capitals), poking ~9 px into
# the lines above and below; his 6 Nov playtest: "Grace's icons were enormous". ButtonIconSteps draws every note chip at the
# kind chips' size now (KIND_CHIP, a glyph scale of 144/208): ~32 px beside 26 px words, centred on the cap band. The sheet's
# pixels stay 208 (the phone's Images cut them sharp). (The designer's torch is left out: every torch line has the F key.)
NOTE_CHIP = 208
NOTE_INNER = round(NOTE_CHIP * 92 / 128)   # the picture inside the rim, as the design drew it (92 of 128)
BRAND = (0x2e, 0x7d, 0x5b, 255)
BRAND_DEEP = (0x1f, 0x5a, 0x41, 255)
GOLD_SOFT = (0xfd, 0xeb, 0xd0, 255)
WOOD = (0xb0, 0x7a, 0x45, 255)
WOOD_DARK = (0x7a, 0x50, 0x2a, 255)
COFFEE = (0x6b, 0x3f, 0x1f, 255)
SKIN = (0xf2, 0xc7, 0xa3, 255)
HAT_RED = (0xc7, 0x45, 0x2e, 255)
GNOME_BLUE = (0x3b, 0x5f, 0xa0, 255)
YELLOW_HOUSE = (0xf2, 0xc9, 0x4c, 255)
CONE = (0xee, 0x7a, 0x2a, 255)
O = dict(outline=INK, width=s(5))


def note_finish(img):
    """The pictures are drawn on the design's 128 grid at 4x (512 px) and shrunk straight to the chip's inner size, so
    they stay as sharp as the design's 128 px ones."""
    return img.resize((NOTE_INNER, NOTE_INNER), Image.LANCZOS)


def poly(d, pts, fill):
    d.polygon([(s(x), s(y)) for x, y in pts], fill=fill)
    d.line([(s(x), s(y)) for x, y in pts + [pts[0], pts[1]]], fill=INK, width=s(5), joint="curve")


def box(d, x0, y0, x1, y1, fill, r=6):
    d.rounded_rectangle([s(x0), s(y0), s(x1), s(y1)], radius=s(r), fill=fill, **O)


def paper_cup(d, x0, x1, top, bottom, band=COFFEE):
    inset = (x1 - x0) * .14
    poly(d, [(x0, top), (x1, top), (x1 - inset, bottom), (x0 + inset, bottom)], PAPER)
    mid = top + (bottom - top) * .45
    d.polygon([(s(x0 + inset * .45 + 2), s(mid)), (s(x1 - inset * .45 - 2), s(mid)),
               (s(x1 - inset * .7 - 2), s(mid + 9)), (s(x0 + inset * .7 + 2), s(mid + 9))], fill=band)
    d.rounded_rectangle([s(x0 - 3), s(top - 6), s(x1 + 3), s(top + 2)], radius=s(3), fill=PAPER_EDGE, **O)


def icon_back_shelf():
    img, d = canvas(128, 128)
    box(d, 14, 10, 24, 120, WOOD_DARK, 3)
    box(d, 104, 10, 114, 120, WOOD_DARK, 3)
    box(d, 10, 56, 118, 66, WOOD, 3)
    box(d, 10, 108, 118, 118, WOOD, 3)
    for x in (30, 54, 78):
        paper_cup(d, x, x + 20, 28, 56)
    # A bag of beans on the lower shelf.
    d.rounded_rectangle([s(34), s(70), s(94), s(108)], radius=s(12), fill=COFFEE, **O)
    d.ellipse([s(54), s(78), s(74), s(100)], fill=(0xc9, 0x9d, 0x6a, 255), **O)
    d.line([(s(64), s(80)), (s(64), s(98))], fill=INK, width=s(4))
    return note_finish(img)


def icon_table():
    img, d = canvas(128, 128)
    d.rounded_rectangle([s(57), s(78), s(71), s(116)], radius=s(3), fill=WOOD_DARK, **O)
    d.ellipse([s(36), s(108), s(92), s(122)], fill=WOOD_DARK, **O)
    d.ellipse([s(6), s(56), s(122), s(90)], fill=WOOD, **O)
    # Left behind: a used cup, two coffee rings, crumbs.
    d.ellipse([s(20), s(66), s(46), s(78)], outline=COFFEE, width=s(4))
    d.ellipse([s(40), s(72), s(60), s(82)], outline=COFFEE, width=s(4))
    for cx, cy in ((92, 80), (100, 74), (84, 84)):
        d.ellipse([s(cx - 3), s(cy - 2), s(cx + 3), s(cy + 2)], fill=WOOD_DARK)
    paper_cup(d, 64, 90, 26, 70)
    return note_finish(img)


def icon_thrift():
    img, d = canvas(128, 128)
    d.rounded_rectangle([s(46), s(20), s(62), s(32)], radius=s(3), fill=GOLD, **O)
    d.ellipse([s(14), s(28), s(94), s(108)], fill=GOLD, **O)
    d.ellipse([s(24), s(38), s(84), s(98)], fill=PAPER, **O)
    d.line([(s(54), s(68)), (s(54), s(46))], fill=INK, width=s(6))
    d.line([(s(54), s(68)), (s(70), s(76))], fill=INK, width=s(6))
    # The thrift tag on its string.
    d.line([(s(86), s(44)), (s(98), s(30))], fill=INK, width=s(4))
    d.polygon([(s(96), s(10)), (s(122), s(18)), (s(116), s(44)), (s(90), s(36))], fill=GOLD_SOFT)
    d.line([(s(96), s(10)), (s(122), s(18)), (s(116), s(44)), (s(90), s(36)), (s(96), s(10))], fill=INK, width=s(4), joint="curve")
    d.ellipse([s(99), s(18), s(107), s(26)], fill=INK)
    return note_finish(img)


def icon_gnome():
    img, d = canvas(128, 128)
    d.rounded_rectangle([s(36), s(76), s(92), s(120)], radius=s(14), fill=GNOME_BLUE, **O)
    poly(d, [(40, 66), (88, 66), (64, 108)], PAPER)                       # beard
    d.ellipse([s(50), s(50), s(78), s(76)], fill=SKIN, **O)              # face
    d.ellipse([s(59), s(62), s(69), s(72)], fill=(0xe8, 0x9a, 0x86, 255), outline=INK, width=s(3))   # nose
    poly(d, [(36, 58), (92, 58), (66, 6)], HAT_RED)                       # hat
    return note_finish(img)


def icon_reunion_cups():
    img, d = canvas(128, 128)
    band = (0xe0, 0x8a, 0x3a, 255)
    for i, top in enumerate((14, 32, 50)):
        paper_cup(d, 30 - i, 98 + i, top, top + 64, band)
    return note_finish(img)


def icon_cone():
    img, d = canvas(128, 128)
    d.rounded_rectangle([s(14), s(104), s(114), s(120)], radius=s(4), fill=(0x9a, 0x4a, 0x1a, 255), **O)
    poly(d, [(48, 106), (80, 106), (64, 10)], CONE)
    d.polygon([(s(55), s(64)), (s(73), s(64)), (s(76.5), s(78)), (s(51.5), s(78))], fill=PAPER)
    d.polygon([(s(60), s(34)), (s(68), s(34)), (s(70.5), s(46)), (s(57.5), s(46))], fill=PAPER)
    return note_finish(img)


def icon_door():
    img, d = canvas(128, 128)
    d.rounded_rectangle([s(24), s(8), s(104), s(122)], radius=s(6), fill=WOOD_DARK, **O)
    d.rounded_rectangle([s(34), s(18), s(94), s(122)], radius=s(4), fill=WOOD, **O)
    d.rounded_rectangle([s(44), s(28), s(84), s(62)], radius=s(3), outline=WOOD_DARK, width=s(4))
    d.rounded_rectangle([s(44), s(72), s(84), s(110)], radius=s(3), outline=WOOD_DARK, width=s(4))
    d.ellipse([s(78), s(62), s(90), s(74)], fill=GOLD, **O)
    return note_finish(img)


def icon_bins():
    img, d = canvas(128, 128)
    for cx in (34, 94):
        d.ellipse([s(cx - 9), s(104), s(cx + 9), s(122)], fill=INK)
    poly(d, [(12, 50), (116, 50), (108, 110), (20, 110)], BRAND)
    d.line([(s(24), s(70)), (s(104), s(70))], fill=BRAND_DEEP, width=s(4))
    # The lid lifted, two eyes in the gap: the man at the bins (he kept the eyes, 26 Oct).
    d.polygon([(s(16), s(50)), (s(112), s(50)), (s(112), s(40)), (s(16), s(26))], fill=INK)
    d.ellipse([s(48), s(38), s(60), s(48)], fill=PAPER)
    d.ellipse([s(68), s(40), s(80), s(50)], fill=PAPER)
    d.ellipse([s(52), s(41), s(58), s(47)], fill=INK)
    d.ellipse([s(72), s(43), s(78), s(49)], fill=INK)
    poly(d, [(8, 30), (112, 16), (118, 26), (14, 40)], BRAND_DEEP)
    return note_finish(img)


def icon_house():
    img, d = canvas(128, 128)
    d.rounded_rectangle([s(22), s(54), s(106), s(120)], radius=s(4), fill=YELLOW_HOUSE, **O)
    poly(d, [(10, 60), (118, 60), (64, 12)], (0xb8, 0x55, 0x3a, 255))
    d.rounded_rectangle([s(54), s(80), s(76), s(120)], radius=s(3), fill=WOOD, **O)
    d.rounded_rectangle([s(30), s(70), s(48), s(88)], radius=s(3), fill=(0x9c, 0xc3, 0xd8, 255), **O)
    d.rounded_rectangle([s(82), s(70), s(100), s(88)], radius=s(3), fill=(0x9c, 0xc3, 0xd8, 255), **O)
    d.ellipse([s(80), s(94), s(92), s(106)], fill=GOLD, **O)          # her porch light
    return note_finish(img)


def icon_machine():
    img, d = canvas(128, 128)
    machine_drawing(d)
    return note_finish(img)


def machine_drawing(d):
    """The coffee machine on the 128 grid (note_machine's picture; 7 Nov 2026: shared with Faster Machine's, upg_machine)."""
    d.rounded_rectangle([s(14), s(10), s(114), s(44)], radius=s(8), fill=(0xd9, 0xd4, 0xcc, 255), **O)
    d.rounded_rectangle([s(14), s(40), s(34), s(120)], radius=s(5), fill=(0xd9, 0xd4, 0xcc, 255), **O)
    d.rounded_rectangle([s(14), s(108), s(114), s(122)], radius=s(4), fill=(0x6b, 0x64, 0x5c, 255), **O)
    d.rounded_rectangle([s(56), s(42), s(84), s(56)], radius=s(3), fill=(0x6b, 0x64, 0x5c, 255), **O)
    d.ellipse([s(84), s(18), s(100), s(34)], fill=BRAND, **O)
    paper_cup(d, 56, 84, 74, 108)
    d.line([(s(70), s(58)), (s(70), s(70))], fill=COFFEE, width=s(5))


NOTE_ICONS = (
    ("note_back_shelf", icon_back_shelf), ("note_table", icon_table), ("note_thrift", icon_thrift), ("note_gnome", icon_gnome),
    ("note_cups_sleeve", icon_reunion_cups), ("note_cones", icon_cone), ("note_door", icon_door), ("note_bins", icon_bins),
    ("note_house", icon_house), ("note_machine", icon_machine),
)


def note_chip(picture_fn):
    """The design's chip (note_icons.chip): a paper disc, a gold rim, the picture inside; at NOTE_CHIP px."""
    k = NOTE_CHIP / 128
    img, d = canvas(NOTE_CHIP, NOTE_CHIP)
    d.ellipse([0, 0, s(NOTE_CHIP), s(NOTE_CHIP)], fill=PAPER)
    d.ellipse([s(4 * k), s(4 * k), s(NOTE_CHIP - 4 * k), s(NOTE_CHIP - 4 * k)], outline=GOLD, width=round(s(8 * k)))
    out = finish(img, NOTE_CHIP, NOTE_CHIP)
    inner = picture_fn()
    at = (NOTE_CHIP - NOTE_INNER) // 2
    out.alpha_composite(inner, (at, at))
    return out, NOTE_CHIP, NOTE_CHIP


# ---------------------------------------------------------------- 26 Oct 2026 (Icons 2): the furniture, the tickets' items, the facts' kinds
# His note (26 Oct): "the icons on both the notebook and notes, i wanted icons for the furniture you can also purchase too";
# and for the tickets, "nice big bold icons for each item, like a coffee, tea, etc, clock". Three more sets, in the drinks'
# and the note chips' style (ink outline, flat fills, chunky):
#   furn_*   the seven kinds the Shop sells (FurnitureDefinition's asset names, the save identity: NoteIcons.Furniture maps
#            them), plain 128 px pictures like the drinks, for the Arrange strip's cards (~60 px) and the phone's YOUR CAFÉ
#            card (~40 px). Each is its piece from the front with its seats showing, so a glance tells them apart: the bistro
#            round on a pedestal with two chairs, the square table on four legs, the plant, the bay's green booth back, the
#            window counter's pane and stools, the lounge's sofa and low table, the communal table's long row of chairs.
#   item_*   the tickets' repair devices (the phone, the pocket watch, Grace's film camera) and a clock, plain 128 px like
#            the six drink_* cups they sit beside, for the HUD round that comes next (NoteIcons.ForDevice).
#   kind_*   a fact's kind on the night's notebook page (Notebook.Kinds: where someone is, what they own, when they do
#            something, what was said, who they are to someone, a secret of Ace's): a smaller chip (KIND_CHIP px: ~31 px
#            beside the page's 26 px notes, in the line) before each fact, in place of the old bullet. Six more, kind_*_his,
#            are the same pictures on his paper with his rim (the man at the bins' pages, which had his square bullet).
# Every picture is drawn on the 128 grid at 4x like the rest; the kind marks use a heavier outline, since they show smallest.
KIND_CHIP = 144
KIND_INNER = round(KIND_CHIP * 92 / 128)
HIS_RIM = (0x9e, 0x52, 0x4d, 255)          # NightNotebook.HisInk: the man's suit
HIS_PAPER = (0xf3, 0xe4, 0xe0, 255)        # a page in his hand: warmer paper
UPHOLSTERY = (0xc9, 0x70, 0x2d, 255)       # UiSkin.Accent: the lounge's sofa
TERRACOTTA = (0xc2, 0x6a, 0x3c, 255)
GLASS = (0x9c, 0xc3, 0xd8, 255)            # the window pane (icon_house's windows)
SCREEN = (0xb9, 0xc7, 0xe0, 255)           # the phone's screen (the bench icon's pale blue)
CAMERA = (0x4a, 0x44, 0x3e, 255)
UI_RED = (0xb8, 0x48, 0x3c, 255)           # UiSkin.Red: the map pin
OB = dict(outline=INK, width=s(7))         # the bold outline for the small kind marks


def chair(d, x, top, w=22, h=70, fill=WOOD, back=WOOD_DARK):
    """A café chair from the front: its back (an open frame), its seat and two legs; x is its left, top its back's top."""
    d.rounded_rectangle([s(x), s(top), s(x + w), s(top + h * .45)], radius=s(4), fill=back, **O)
    d.rounded_rectangle([s(x + 4), s(top + 5), s(x + w - 4), s(top + h * .45 - 10)], radius=s(2), fill=PAPER)
    d.rounded_rectangle([s(x - 2), s(top + h * .45 - 2), s(x + w + 2), s(top + h * .45 + 9)], radius=s(3), fill=fill, **O)
    for lx in (x + 1, x + w - 6):
        d.rounded_rectangle([s(lx), s(top + h * .45 + 7), s(lx + 5), s(top + h)], radius=s(2), fill=back, **O)


def stool(d, cx, top):
    """A bar stool: a round seat on one leg with a foot."""
    d.rounded_rectangle([s(cx - 3), s(top + 8), s(cx + 3), s(top + 36)], radius=s(2), fill=WOOD_DARK, **O)
    d.rounded_rectangle([s(cx - 12), s(top + 32), s(cx + 12), s(top + 38)], radius=s(3), fill=WOOD_DARK, **O)
    d.ellipse([s(cx - 15), s(top), s(cx + 15), s(top + 14)], fill=WOOD, **O)


def icon_furn_bistro():
    img, d = canvas(128, 128)
    chair(d, 4, 40)
    chair(d, 102, 40)
    # A round top on a pedestal, as the café's bistros are (note_table's table, standing).
    d.rounded_rectangle([s(60), s(66), s(68), s(104)], radius=s(3), fill=WOOD_DARK, **O)
    d.ellipse([s(40), s(98), s(88), s(112)], fill=WOOD_DARK, **O)
    d.ellipse([s(30), s(50), s(98), s(72)], fill=WOOD, **O)
    return finish(img, 128, 128), 128, 128


def icon_furn_square():
    img, d = canvas(128, 128)
    chair(d, 4, 40)
    chair(d, 102, 40)
    # A square top seen a little from above (a lighter face, a dark front edge) on four legs.
    for lx in (36, 86):
        d.rounded_rectangle([s(lx), s(64), s(lx + 6), s(110)], radius=s(2), fill=WOOD_DARK, **O)
    poly(d, [(38, 46), (90, 46), (98, 60), (30, 60)], WOOD)
    d.rounded_rectangle([s(30), s(58), s(98), s(68)], radius=s(3), fill=WOOD_DARK, **O)
    return finish(img, 128, 128), 128, 128


def icon_furn_plant():
    img, d = canvas(128, 128)
    poly(d, [(36, 78), (92, 78), (84, 120), (44, 120)], TERRACOTTA)
    d.rounded_rectangle([s(30), s(72), s(98), s(84)], radius=s(4), fill=TERRACOTTA, **O)
    # Three big leaves on their stems, each with its vein.
    for (lx, ly) in ((36, 30), (92, 26), (64, 12)):
        d.line([(s(64), s(76)), (s(lx), s(ly + 14))], fill=BRAND_DEEP, width=s(5))
    for (cx, cy, rx, ry, vein) in ((36, 30, 24, 18, ((54, 42), (20, 20))), (92, 26, 24, 18, ((74, 38), (108, 16))), (64, 14, 20, 16, ((64, 28), (64, 2)))):
        d.ellipse([s(cx - rx), s(cy - ry), s(cx + rx), s(cy + ry)], fill=BRAND, **O)
        d.line([(s(vein[0][0]), s(vein[0][1])), (s(vein[1][0]), s(vein[1][1]))], fill=BRAND_DEEP, width=s(4))
    return finish(img, 128, 128), 128, 128


def icon_furn_banquette():
    img, d = canvas(128, 128)
    # A booth: the high padded back in the café's green (its seams), the bench, the wooden end caps, a small table in front.
    d.rounded_rectangle([s(10), s(18), s(118), s(76)], radius=s(8), fill=BRAND, **O)
    for sx in (46, 82):
        d.line([(s(sx), s(24)), (s(sx), s(70))], fill=BRAND_DEEP, width=s(4))
    d.rounded_rectangle([s(6), s(70), s(122), s(86)], radius=s(5), fill=BRAND_DEEP, **O)
    for cx in (6, 114):
        d.rounded_rectangle([s(cx), s(60), s(cx + 8), s(112)], radius=s(3), fill=WOOD_DARK, **O)
    d.rounded_rectangle([s(60), s(92), s(68), s(118)], radius=s(3), fill=WOOD_DARK, **O)
    d.ellipse([s(34), s(82), s(94), s(100)], fill=WOOD, **O)
    return finish(img, 128, 128), 128, 128


def icon_furn_counter():
    img, d = canvas(128, 128)
    # The window: a pane with its cross, the counter's top along it, three stools in front.
    d.rounded_rectangle([s(14), s(6), s(114), s(66)], radius=s(4), fill=GLASS, **O)
    d.line([(s(64), s(10)), (s(64), s(62))], fill=PAPER, width=s(5))
    d.line([(s(18), s(36)), (s(110), s(36))], fill=PAPER, width=s(5))
    d.rounded_rectangle([s(4), s(62), s(124), s(76)], radius=s(4), fill=WOOD, **O)
    for cx in (24, 64, 104):
        stool(d, cx, 82)
    return finish(img, 128, 128), 128, 128


def icon_furn_lounge():
    img, d = canvas(128, 128)
    # A two-seat sofa with rolled arms and a low round table in front of it.
    d.rounded_rectangle([s(14), s(30), s(106), s(70)], radius=s(10), fill=UPHOLSTERY, **O)
    d.rounded_rectangle([s(8), s(62), s(112), s(92)], radius=s(8), fill=UPHOLSTERY, **O)
    d.line([(s(60), s(36)), (s(60), s(64))], fill=INK, width=s(4))
    for ax in (2, 104):
        d.rounded_rectangle([s(ax), s(54), s(ax + 22), s(94)], radius=s(10), fill=UPHOLSTERY, **O)
    for lx in (14, 100):
        d.rounded_rectangle([s(lx), s(92), s(lx + 7), s(104)], radius=s(2), fill=WOOD_DARK, **O)
    d.rounded_rectangle([s(96), s(100), s(104), s(122)], radius=s(3), fill=WOOD_DARK, **O)
    d.ellipse([s(76), s(92), s(124), s(108)], fill=WOOD, **O)
    return finish(img, 128, 128), 128, 128


def icon_furn_communal():
    img, d = canvas(128, 128)
    # A long table with a row of chairs behind it (four backs showing) and its legs: many seats at a glance.
    for cx in (8, 36, 64, 92):
        d.rounded_rectangle([s(cx), s(28), s(cx + 26), s(58)], radius=s(4), fill=WOOD_DARK, **O)
        d.rounded_rectangle([s(cx + 5), s(33), s(cx + 21), s(50)], radius=s(2), fill=PAPER)
    for lx in (12, 110):
        d.rounded_rectangle([s(lx), s(68), s(lx + 7), s(116)], radius=s(2), fill=WOOD_DARK, **O)
    poly(d, [(14, 54), (114, 54), (124, 66), (4, 66)], WOOD)
    d.rounded_rectangle([s(4), s(64), s(124), s(74)], radius=s(3), fill=WOOD_DARK, **O)
    # A chair in front, turned to the table (its back to us), so the near side has seats too.
    d.rounded_rectangle([s(50), s(78), s(78), s(96)], radius=s(4), fill=WOOD, **O)
    for lx in (52, 71):
        d.rounded_rectangle([s(lx), s(94), s(lx + 5), s(118)], radius=s(2), fill=WOOD_DARK, **O)
    return finish(img, 128, 128), 128, 128


# ---------------------------------------------------------------- 7 Nov 2026 (Round 4 F): the four looks-only décor pieces
#
# Builder F's card pictures (Tools/Furniture/draw_furniture_cards.py on r4-F, his l4 a: "3-4 looks-only pieces"; N160 "What's a
# banquette bay?": a picture on every card), pasted as F wrote them for this sheet: this script's canvas, poly, O and palette.
# Only STEEL_DARK is renamed (DECOR_STEEL_DARK): the Round 3 section's STEEL_DARK is the Shop's lighter steel, and a module-level
# name drawn twice would repaint those cells. Until the sheet carries them, Arrange's cards wear F's own PNGs
# (FurnitureDefinition.picture); with them, the sheet's picture wins (NoteIcons.Furniture).

RUST = (0x9e, 0x4f, 0x2e, 255)          # cafe_decor.py CF_RugRust
OAT = (0xd9, 0xcb, 0xaa, 255)           # CF_RugOat
CHARCOAL = (0x38, 0x32, 0x2e, 255)      # CF_RugInk
LINEN = (0xef, 0xe5, 0xcf, 255)         # CF_ShadeLinen
GLOW = (0xff, 0xd8, 0x7a, 255)          # the lit bottom edge (warmer than CF_ShadeGlow, so it reads at 60 px)
BRASS = (0xb8, 0x93, 0x3f, 255)         # T2_Brass
DECOR_STEEL_DARK = (0x4e, 0x4b, 0x47, 255)    # DC_SteelDark (F's STEEL_DARK)
CREAM_POT = (0xed, 0xe4, 0xd3, 255)     # CF_PotCream
BOOKS = [(0x93, 0x46, 0x2b, 255), (0x4b, 0x5b, 0x6b, 255), (0x6e, 0x77, 0x46, 255), (0xc4, 0x96, 0x2f, 255)]

OL = dict(outline=INK, width=s(4))      # leaves and small parts: the sheet's outline a step lighter, so they don't drown in ink
SHELF_IN = (0x3a, 0x2a, 0x1e, 255)      # the bookcase's open back (CF_Soil's dark brown: the room behind in shadow)


def leaf(d, cx, cy, rx, ry, fill=BRAND):
    d.ellipse([s(cx - rx), s(cy - ry), s(cx + rx), s(cy + ry)], fill=fill, **OL)


def pot(d, cx, top, w, h, fill):
    """A pot from the front: a tapered body under a rim, as the sheet's furn_plant (smaller)."""
    poly(d, [(cx - w / 2 + 2, top + 4), (cx + w / 2 - 2, top + 4), (cx + w / 2 - 5, top + h), (cx - w / 2 + 5, top + h)], fill)
    d.rounded_rectangle([s(cx - w / 2), s(top), s(cx + w / 2), s(top + 7)], radius=s(2), fill=fill, **O)


def icon_furn_rug():
    img, d = canvas(128, 128)
    # The rug from a little above (its near edge wider): a rust field, an oat border with a charcoal line inside it, three
    # oat lozenges down its middle (the model's), its fringe on the two short ends.
    for i in range(8):
        t = i / 7
        y0, y1 = 40 + t * 52, 41 + t * 54
        d.line([(s(6 - 4 * t), s(y1)), (s(16 - 4 * t), s(y1))], fill=INK, width=s(3))
        d.line([(s(112 + 4 * t), s(y1)), (s(122 + 4 * t), s(y1))], fill=INK, width=s(3))
    poly(d, [(18, 36), (110, 36), (118, 98), (10, 98)], RUST)
    poly(d, [(25, 42), (103, 42), (109, 92), (19, 92)], OAT)
    d.polygon([(s(30), s(47)), (s(98), s(47)), (s(103), s(87)), (s(25), s(87))], fill=CHARCOAL)
    d.polygon([(s(33), s(50)), (s(95), s(50)), (s(100), s(84)), (s(28), s(84))], fill=RUST)
    for cx in (40, 64, 88):
        d.polygon([(s(cx), s(55)), (s(cx + 11), s(67)), (s(cx), s(79)), (s(cx - 11), s(67))], fill=OAT)
        d.polygon([(s(cx), s(62)), (s(cx + 5), s(67)), (s(cx), s(72)), (s(cx - 5), s(67))], fill=CHARCOAL)
    return finish(img, 128, 128), 128, 128


def icon_furn_plantstand():
    img, d = canvas(128, 128)
    # Three steps rising to the back (seen a little from the side, so they climb to the right): each an open frame, as the
    # sheet's chair backs are (a dark frame, paper inside), under its wooden tread.
    for (x0, x1, top) in ((8, 46, 98), (46, 84, 76), (84, 120, 54)):
        d.rounded_rectangle([s(x0), s(top), s(x1), s(122)], radius=s(3), fill=WOOD_DARK, **O)
        d.rectangle([s(x0 + 7), s(top + 8), s(x1 - 7), s(116)], fill=PAPER)
    for (x0, x1, top) in ((5, 49, 92), (43, 87, 70), (81, 123, 48)):
        d.rounded_rectangle([s(x0), s(top), s(x1), s(top + 9)], radius=s(3), fill=WOOD, **O)
    # The front pot: a snake plant's upright blades.
    for (x, h, lean) in ((19, 40, -4), (28, 50, 0), (37, 36, 4)):
        poly(d, [(x - 5, 80), (x + 5, 80), (x + 2 + lean, 80 - h), (x - 2 + lean, 80 - h)], BRAND)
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
    return finish(img, 128, 128), 128, 128


def icon_furn_lamp():
    img, d = canvas(128, 128)
    # The floor lamp: a dark weighted base, the brass pole with its switch, the linen drum with its warm lit edge, a finial.
    d.ellipse([s(40), s(110), s(88), s(122)], fill=DECOR_STEEL_DARK, **O)
    d.rounded_rectangle([s(61), s(46), s(67), s(114)], radius=s(2), fill=BRASS, **O)
    d.rounded_rectangle([s(57), s(78), s(71), s(86)], radius=s(2), fill=DECOR_STEEL_DARK, **O)
    poly(d, [(40, 14), (88, 14), (98, 52), (30, 52)], LINEN)
    d.line([(s(33), s(48)), (s(95), s(48))], fill=GLOW, width=s(6))
    d.ellipse([s(60), s(6), s(68), s(14)], fill=BRASS, **O)
    return finish(img, 128, 128), 128, 128


def icon_furn_bookshelf():
    img, d = canvas(128, 128)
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
    return finish(img, 128, 128), 128, 128


FURNITURE_ICONS = (
    ("furn_bistro", icon_furn_bistro), ("furn_square", icon_furn_square), ("furn_plant", icon_furn_plant),
    ("furn_banquette", icon_furn_banquette), ("furn_counter", icon_furn_counter), ("furn_lounge", icon_furn_lounge),
    ("furn_communal", icon_furn_communal),
    # 7 Nov 2026 (Round 4 F): the four looks-only décor pieces, packed at the sheet's end (DECOR_ICONS, all_icons).
    ("furn_rug", icon_furn_rug), ("furn_plantstand", icon_furn_plantstand), ("furn_lamp", icon_furn_lamp),
    ("furn_bookshelf", icon_furn_bookshelf),
)
# The décor's cells go after the Round 3 row's (all_icons), so the seven before them and every icon after them keep their rects.
DECOR_ICONS = ("furn_rug", "furn_plantstand", "furn_lamp", "furn_bookshelf")


def icon_item_phone():
    img, d = canvas(128, 128)
    d.rounded_rectangle([s(34), s(6), s(94), s(122)], radius=s(12), fill=INK, **O)
    d.rounded_rectangle([s(40), s(16), s(88), s(110)], radius=s(5), fill=SCREEN)
    d.polygon([(s(40), s(16)), (s(62), s(16)), (s(40), s(50))], fill=(0xd6, 0xdf, 0xef, 255))   # a glint
    d.ellipse([s(60), s(8), s(68), s(14)], fill=INK_SHADE)                                        # the camera
    d.rounded_rectangle([s(52), s(112), s(76), s(116)], radius=s(2), fill=INK_SHADE)             # the home bar
    return finish(img, 128, 128), 128, 128


def icon_item_watch():
    img, d = canvas(128, 128)
    # A pocket watch: the bow and crown, the gold case, a paper dial with its quarters and two hands.
    d.ellipse([s(52), s(4), s(76), s(28)], outline=INK, width=s(7))
    d.rounded_rectangle([s(56), s(22), s(72), s(36)], radius=s(3), fill=GOLD, **O)
    d.ellipse([s(14), s(30), s(114), s(126)], fill=GOLD, **O)
    d.ellipse([s(26), s(42), s(102), s(114)], fill=PAPER, **O)
    for (x0, y0, x1, y1) in ((62, 46, 66, 54), (62, 102, 66, 110), (30, 76, 38, 80), (90, 76, 98, 80)):
        d.rectangle([s(x0), s(y0), s(x1), s(y1)], fill=INK)
    d.line([(s(64), s(78)), (s(64), s(56))], fill=INK, width=s(6))
    d.line([(s(64), s(78)), (s(84), s(90))], fill=INK, width=s(6))
    d.ellipse([s(60), s(74), s(68), s(82)], fill=INK)
    return finish(img, 128, 128), 128, 128


def icon_item_camera():
    img, d = canvas(128, 128)
    # Grace's film camera: a boxy body with its leather band, the prism hump, the shutter button, a big lens.
    d.rounded_rectangle([s(44), s(22), s(84), s(44)], radius=s(5), fill=CAMERA, **O)
    d.rounded_rectangle([s(94), s(26), s(108), s(40)], radius=s(4), fill=GOLD, **O)
    d.rounded_rectangle([s(8), s(38), s(120), s(106)], radius=s(8), fill=CAMERA, **O)
    d.rectangle([s(12), s(54), s(116), s(92)], fill=COFFEE)
    d.ellipse([s(36), s(44), s(92), s(100)], fill=INK, **O)
    d.ellipse([s(46), s(54), s(82), s(90)], fill=(0x2d, 0x4d, 0x6e, 255), **O)
    d.ellipse([s(52), s(60), s(64), s(72)], fill=(0x8f, 0xb4, 0xd6, 255))
    return finish(img, 128, 128), 128, 128


def clock_face(d, cx, cy, r, rim=INK, bold=False):
    """A clock: a paper face in an ink rim, its quarters marked, the hands at ten past ten."""
    w = s(9) if bold else s(7)
    d.ellipse([s(cx - r), s(cy - r), s(cx + r), s(cy + r)], fill=PAPER, outline=rim, width=w)
    tick = r * .16
    for (dx, dy) in ((0, -1), (0, 1), (-1, 0), (1, 0)):
        x0, y0 = cx + dx * (r - tick * 2.2), cy + dy * (r - tick * 2.2)
        x1, y1 = cx + dx * (r - tick * .9), cy + dy * (r - tick * .9)
        d.line([(s(x0), s(y0)), (s(x1), s(y1))], fill=INK, width=s(7 if bold else 5))
    d.line([(s(cx), s(cy)), (s(cx - r * .42), s(cy - r * .28))], fill=INK, width=s(8 if bold else 6))
    d.line([(s(cx), s(cy)), (s(cx + r * .3), s(cy - r * .58))], fill=INK, width=s(8 if bold else 6))
    d.ellipse([s(cx - 5), s(cy - 5), s(cx + 5), s(cy + 5)], fill=GOLD, outline=INK, width=s(3))


def icon_item_clock():
    img, d = canvas(128, 128)
    clock_face(d, 64, 64, 56)
    return finish(img, 128, 128), 128, 128


ITEM_ICONS = (
    ("item_phone", icon_item_phone), ("item_watch", icon_item_watch), ("item_camera", icon_item_camera), ("item_clock", icon_item_clock),
)


# The kind marks: bold, few shapes, drawn to read at ~22 px inside their chip.

def kind_where():
    img, d = canvas(128, 128)
    # A map pin in the game's red.
    d.polygon([(s(26), s(58)), (s(102), s(58)), (s(64), s(118))], fill=UI_RED)
    d.line([(s(28), s(60)), (s(64), s(118)), (s(100), s(60))], fill=INK, width=s(7), joint="curve")
    d.ellipse([s(20), s(8), s(108), s(96)], fill=UI_RED, **OB)
    d.ellipse([s(48), s(36), s(80), s(68)], fill=PAPER, **OB)
    return note_finish_kind(img)


def kind_owns():
    img, d = canvas(128, 128)
    # A suitcase: their belongings.
    d.rounded_rectangle([s(44), s(14), s(84), s(44)], radius=s(8), outline=INK, width=s(8))
    d.rounded_rectangle([s(10), s(36), s(118), s(112)], radius=s(10), fill=WOOD, **OB)
    d.rectangle([s(10), s(66), s(118), s(78)], fill=WOOD_DARK)
    d.rounded_rectangle([s(54), s(62), s(74), s(82)], radius=s(3), fill=GOLD, **O)
    return note_finish_kind(img)


def kind_when():
    img, d = canvas(128, 128)
    clock_face(d, 64, 64, 54, bold=True)
    return note_finish_kind(img)


def kind_said():
    img, d = canvas(128, 128)
    # A speech bubble, its tail to the left: what was said.
    d.polygon([(s(26), s(78)), (s(18), s(112)), (s(58), s(86))], fill=INK)
    d.rounded_rectangle([s(8), s(14), s(120), s(92)], radius=s(18), fill=PAPER, **OB)
    d.polygon([(s(32), s(84)), (s(26), s(104)), (s(52), s(86))], fill=PAPER)
    for cx in (40, 64, 88):
        d.ellipse([s(cx - 7), s(46), s(cx + 7), s(60)], fill=INK)
    return note_finish_kind(img)


def kind_who():
    img, d = canvas(128, 128)
    # Two people, one a little behind the other: who they are to someone.
    d.ellipse([s(62), s(22), s(104), s(64)], fill=SKIN, **OB)
    d.rounded_rectangle([s(50), s(62), s(120), s(118)], radius=s(22), fill=GNOME_BLUE, **OB)
    d.rectangle([s(50), s(96), s(120), s(118)], fill=GNOME_BLUE)
    d.ellipse([s(18), s(30), s(66), s(78)], fill=SKIN, **OB)
    d.rounded_rectangle([s(4), s(76), s(82), s(124)], radius=s(24), fill=HAT_RED, **OB)
    d.rectangle([s(4), s(104), s(82), s(124)], fill=HAT_RED)
    d.line([(s(4), s(118)), (s(82), s(118))], fill=INK, width=s(7))
    d.line([(s(50), s(112)), (s(120), s(112))], fill=INK, width=s(7))
    return note_finish_kind(img)


def kind_secret():
    img, d = canvas(128, 128)
    # A padlock: Ace's own secrets (what he took, and for whom).
    d.rounded_rectangle([s(34), s(10), s(94), s(70)], radius=s(26), outline=INK, width=s(10))
    d.rounded_rectangle([s(16), s(52), s(112), s(118)], radius=s(10), fill=GOLD, **OB)
    d.ellipse([s(54), s(70), s(74), s(90)], fill=INK)
    d.rounded_rectangle([s(60), s(84), s(68), s(104)], radius=s(3), fill=INK)
    return note_finish_kind(img)


def note_finish_kind(img):
    """A kind mark's picture at its chip's inner size (the kind chips are smaller than the note chips)."""
    return img.resize((KIND_INNER, KIND_INNER), Image.LANCZOS)


KIND_ICONS = (
    ("kind_where", kind_where), ("kind_owns", kind_owns), ("kind_when", kind_when), ("kind_said", kind_said),
    ("kind_who", kind_who), ("kind_secret", kind_secret),
)


def kind_chip(picture_fn, his):
    """A kind mark on its chip: paper with the gold rim; his pages' on his warmer paper with his rim. KIND_CHIP px."""
    k = KIND_CHIP / 128
    img, d = canvas(KIND_CHIP, KIND_CHIP)
    d.ellipse([0, 0, s(KIND_CHIP), s(KIND_CHIP)], fill=HIS_PAPER if his else PAPER)
    d.ellipse([s(4 * k), s(4 * k), s(KIND_CHIP - 4 * k), s(KIND_CHIP - 4 * k)], outline=HIS_RIM if his else GOLD, width=round(s(9 * k)))
    out = finish(img, KIND_CHIP, KIND_CHIP)
    inner = picture_fn()
    at = (KIND_CHIP - KIND_INNER) // 2
    out.alpha_composite(inner, (at, at))
    return out, KIND_CHIP, KIND_CHIP


# ---------------------------------------------------------------- 2 Nov 2026 (Round 2): the phone's home and the second café
# His D6 (1 Nov: "It needs to show everything right when you open the phone. It needs to say one, two, three, how many
# stars?") and D11 ("The Franchise tab becomes a picture: Ace's café, a greyed second Ace's beside it, the five stars between
# them"). In the note chips' and the furniture's style: ink outlines, flat fills, chunky. The café is the one NotePhotos
# draws for "cafe" (a green striped awning on a cream wall, a blue window, a green door), with its sign.
CAFE_PICTURE = 176
CREAM = (0xf3, 0xe7, 0xd3, 255)            # NotePhotos' café wall
HEART = (0xe0, 0x5a, 0x4e, 255)            # "Loved it"
KRAFT = (0xc8, 0x9a, 0x62, 255)            # a paper shopping bag
PAGE_LINE = (0xb6, 0xad, 0xc9, 255)        # the notebook's ruled lines, in the Notes app's lilac
NOTES_INK = (0x6b, 0x5a, 0xa0, 255)        # RecapPhone's Notes header tint
# The tiles' soft colours: RecapPhone's app headers' boxes (GoldSoft, AccentSoft, the Shop's, the Notes', IconBox).
TILE_REVIEWS = (0xfd, 0xeb, 0xd0, 255)
TILE_FRANCHISE = (0xf6, 0xe3, 0xd3, 255)
TILE_SHOP = (0xe5, 0xef, 0xe7, 255)
TILE_NOTES = (0xec, 0xe7, 0xf5, 255)
TILE_CAFE = (0xf3, 0xed, 0xe6, 255)


def shopfront(d, x0, y0, w, h, sign=True, two=False):
    """A café front on the 128 grid, its box (x0, y0, w, h): the wall, the striped awning, a window with a cup, the door; the
    sign over the awning ("ACE'S") when there is room for it; a gold "2" at its top right for the second one."""
    k = w / 100.0
    wall_top = y0 + h * .30
    d.rounded_rectangle([s(x0), s(wall_top), s(x0 + w), s(y0 + h)], radius=s(4 * k), fill=CREAM, **O)
    if sign:
        d.rounded_rectangle([s(x0 + w * .16), s(y0), s(x0 + w * .84), s(y0 + h * .17)], radius=s(4 * k), fill=BRAND_DEEP, **O)
        text_centred(d, None, "ACE'S", h * .13, PAPER, s(x0 + w * .5), s(y0 + h * .087), max_width=w * .62)
    # The awning: scalloped stripes in the brand's green and paper, as NotePhotos' café wears them.
    a_top, a_bottom, stripes = y0 + h * .19, y0 + h * .36, 6
    sw = (w + 8 * k) / stripes
    for i in range(stripes):
        sx = x0 - 4 * k + i * sw
        colour = BRAND if i % 2 == 0 else PAPER
        d.rectangle([s(sx), s(a_top), s(sx + sw), s(a_bottom)], fill=colour)
        d.pieslice([s(sx), s(a_bottom - sw * .5), s(sx + sw), s(a_bottom + sw * .5)], 0, 180, fill=colour)
    d.line([(s(x0 - 4 * k), s(a_top)), (s(x0 + w + 4 * k), s(a_top))], fill=INK, width=s(5))
    for i in range(stripes):
        sx = x0 - 4 * k + i * sw
        d.arc([s(sx), s(a_bottom - sw * .5), s(sx + sw), s(a_bottom + sw * .5)], 0, 180, fill=INK, width=s(4))
    for ex in (x0 - 4 * k, x0 + w + 4 * k):
        d.line([(s(ex), s(a_top)), (s(ex), s(a_bottom))], fill=INK, width=s(4))
    # The window with a cup in it, and the door with its gold knob.
    win = [x0 + w * .10, y0 + h * .50, x0 + w * .56, y0 + h * .86]
    d.rounded_rectangle([s(v) for v in win], radius=s(3 * k), fill=GLASS, **O)
    cx, cy = (win[0] + win[2]) / 2, (win[1] + win[3]) / 2 + h * .02
    cw = (win[2] - win[0]) * .34
    d.polygon([(s(cx - cw / 2), s(cy - cw * .45)), (s(cx + cw / 2), s(cy - cw * .45)), (s(cx + cw * .38), s(cy + cw * .55)),
               (s(cx - cw * .38), s(cy + cw * .55))], fill=PAPER, outline=INK)
    d.rectangle([s(cx - cw * .44), s(cy - cw * .1), s(cx + cw * .44), s(cy + cw * .1)], fill=COFFEE)
    door = [x0 + w * .64, y0 + h * .48, x0 + w * .88, y0 + h]
    d.rounded_rectangle([s(v) for v in door], radius=s(3 * k), fill=BRAND, **O)
    d.ellipse([s(door[0] + (door[2] - door[0]) * .62), s(door[1] + (door[3] - door[1]) * .48),
               s(door[0] + (door[2] - door[0]) * .86), s(door[1] + (door[3] - door[1]) * .62)], fill=GOLD)
    if two:
        r = w * (.17 if sign else .21)
        bx, by = x0 + w - r * .55, y0 + r * .55
        d.ellipse([s(bx - r), s(by - r), s(bx + r), s(by + r)], fill=GOLD, **O)
        text_on_caps(d, "2", fitted("2", r * 1.05, r * 1.4), INK, s(bx), s(by + 1))


def greyed(img):
    """The same picture, not yours yet: its colours drained to warm greys and lifted, its shapes and outline kept."""
    from PIL import ImageEnhance, ImageOps
    alpha = img.getchannel("A")
    grey = ImageEnhance.Contrast(ImageOps.grayscale(img.convert("RGB"))).enhance(.85).point(lambda v: int(70 + v * .70))
    warm = Image.merge("RGB", (grey, grey.point(lambda v: int(v * .97)), grey.point(lambda v: int(v * .92)))).convert("RGBA")
    warm.putalpha(alpha)
    return warm


def cafe_picture(two=False):
    """cafe_ace / cafe_second: the café front, CAFE_PICTURE px; the second one greyed, with its "2"."""
    img, d = canvas(128, 128)
    shopfront(d, 10, 14, 108, 104, sign=True, two=two)
    out = finish(img, CAFE_PICTURE, CAFE_PICTURE)
    return (greyed(out) if two else out), CAFE_PICTURE, CAFE_PICTURE


def second_cafe_inner():
    """The second café inside a note chip: wider, no sign (it can't be read at a chip's size), its "2" bigger."""
    img, d = canvas(128, 128)
    shopfront(d, 8, 22, 112, 96, sign=False, two=True)
    return note_finish(img)


def app_tile(fill, picture_fn):
    """A phone app's tile: a rounded square in the app's soft colour, an ink outline, its picture inside (128 px)."""
    img, d = canvas(128, 128)
    d.rounded_rectangle([s(4), s(4), s(124), s(124)], radius=s(30), fill=fill, outline=INK, width=s(5))
    picture_fn(img, d)
    return finish(img, 128, 128), 128, 128


def pic_reviews(img, d):
    # A speech bubble with a heart in it: what people said ("Loved it"). Never a star: stars are the café's (playtest 4).
    d.polygon([(s(36), s(84)), (s(30), s(108)), (s(60), s(88))], fill=INK)
    d.rounded_rectangle([s(20), s(26), s(108), s(92)], radius=s(18), fill=PAPER, **O)
    d.polygon([(s(40), s(86)), (s(36), s(100)), (s(56), s(88))], fill=PAPER)
    cx, cy = 64, 58
    d.ellipse([s(cx - 21), s(cy - 16), s(cx + 1), s(cy + 6)], fill=HEART)
    d.ellipse([s(cx - 1), s(cy - 16), s(cx + 21), s(cy + 6)], fill=HEART)
    d.polygon([(s(cx - 20), s(cy - 2)), (s(cx + 20), s(cy - 2)), (s(cx), s(cy + 22))], fill=HEART)


def pic_franchise(img, d):
    # Two cafés: yours in front, the next one behind it, greyed (not yours yet): the Franchise picture in small.
    back, bd = canvas(128, 128)
    shopfront(bd, 54, 16, 62, 58, sign=False)
    img.alpha_composite(greyed(back))
    shopfront(ImageDraw.Draw(img), 14, 44, 74, 70, sign=False)


def pic_shop(img, d):
    # A kraft shopping bag, its handle, a coffee bean on its green band.
    d.arc([s(42), s(18), s(86), s(62)], 180, 360, fill=INK, width=s(7))
    d.polygon([(s(26), s(42)), (s(102), s(42)), (s(108), s(110)), (s(20), s(110))], fill=KRAFT)
    d.line([(s(26), s(42)), (s(102), s(42)), (s(108), s(110)), (s(20), s(110)), (s(26), s(42)), (s(102), s(42))],
           fill=INK, width=s(5), joint="curve")
    d.rectangle([s(25), s(60), s(103), s(80)], fill=BRAND)
    d.line([(s(25), s(60)), (s(103), s(60))], fill=INK, width=s(4))
    d.line([(s(24), s(80)), (s(104), s(80))], fill=INK, width=s(4))
    d.ellipse([s(54), s(56), s(74), s(84)], fill=COFFEE, outline=INK, width=s(3))
    d.line([(s(64), s(59)), (s(64), s(81))], fill=PAPER, width=s(3))


def pic_notes(img, d):
    # Ace's notebook (a leather cover, ruled pages, a lilac band) and a pencil across it.
    d.rounded_rectangle([s(30), s(18), s(98), s(112)], radius=s(8), fill=WOOD_DARK, **O)
    d.rounded_rectangle([s(38), s(22), s(96), s(108)], radius=s(5), fill=PAPER, **O)
    for y in (40, 54, 68, 82):
        d.line([(s(46), s(y)), (s(88), s(y))], fill=PAGE_LINE, width=s(4))
    d.rounded_rectangle([s(30), s(60), s(40), s(72)], radius=s(3), fill=NOTES_INK, **O)
    d.polygon([(s(66), s(98)), (s(108), s(56)), (s(116), s(64)), (s(74), s(106))], fill=GOLD)
    d.line([(s(66), s(98)), (s(108), s(56)), (s(116), s(64)), (s(74), s(106)), (s(66), s(98))], fill=INK, width=s(4), joint="curve")
    d.polygon([(s(66), s(98)), (s(74), s(106)), (s(60), s(112))], fill=CREAM, outline=INK)
    d.polygon([(s(63), s(107)), (s(65), s(109)), (s(60), s(112))], fill=INK)


def pic_cafe(img, d):
    # The furniture (Arrange the café): a bistro table with a cup on it, and a chair, as the Arrange strip draws them.
    chair(d, 18, 44, w=26, h=66)
    d.rounded_rectangle([s(70), s(64), s(78), s(104)], radius=s(3), fill=WOOD_DARK, **O)
    d.ellipse([s(52), s(98), s(96), s(110)], fill=WOOD_DARK, **O)
    d.ellipse([s(44), s(50), s(106), s(70)], fill=WOOD, **O)
    paper_cup(d, 66, 84, 30, 54)


APP_ICONS = (
    ("app_reviews", TILE_REVIEWS, pic_reviews), ("app_franchise", TILE_FRANCHISE, pic_franchise),
    ("app_shop", TILE_SHOP, pic_shop), ("app_notes", TILE_NOTES, pic_notes), ("app_cafe", TILE_CAFE, pic_cafe),
)


# ---------------------------------------------------------------- 7 Nov 2026 (Round 3): the clicks, the Shop, Details, the pause phone
# His 6 Nov playtest. "We added a L logo for sneak, and it should be L3 or honestly any click." "Shop... I would prefer it to look
# like an actual shopping screen with apps, with icons... less words and more pictures." "Details... It looks very, very ugly.
# Just a bunch of words." And the pause phone gets the night phone's bar of app tiles. In the sheet's style (ink outlines, flat
# fills, chunky); the Shop's and Details' pictures are the design mock's (/root/pt27/mock-phone, the picture he chose N3 a on),
# drawn here with this script's own helpers so the sheet makes them.
PRESS_W = 176
STEEL, STEEL_DARK = (0xc9, 0xcd, 0xd2, 255), (0x8a, 0x90, 0x98, 255)
BAG_DARK = (0x4e, 0x2c, 0x14, 255)
SLEEVE = (0xdc, 0xe8, 0xf0, 255)           # a cup sleeve's clear plastic
SLEEVE_LINE = (0xa9, 0xbb, 0xc8, 255)      # ...and the rims of the cups seen through it
TILE_SETTINGS = (0xe6, 0xed, 0xf0, 255)    # RecapPhone's Settings header box
SETTINGS_INK = (0x4f, 0x6a, 0x7a, 255)     # ...and its tint


def press_stick(label, arrow=False):
    """A stick pressed in (a click of the left or right stick): one family for the three pads, a stadium as tall as a disc
    (128) and as wide as a shoulder pill (PRESS_W), so two letters stand LETTER_CAP tall (12.8 px beside 22 px words, over the
    labs' 12): a paper rim, an ink face, a gold ring inside it (the gold of a pressed stick, as ls_press wears it), the label in
    paper. PlayStation and Xbox print the button's own name ("L3", "LS"); the Switch's pad has none for it, so its glyph is the
    stick's letter with a gold arrow pressing down on it."""
    w, h = PRESS_W, 128
    img, draw = canvas(w, h)
    r = h / 2
    draw.rounded_rectangle([0, 0, s(w), s(h)], radius=s(r), fill=PAPER)
    draw.rounded_rectangle([s(6), s(6), s(w - 6), s(h - 6)], radius=s(r - 6), fill=INK)
    draw.rounded_rectangle([s(13), s(13), s(w - 13), s(h - 13)], radius=s(r - 13), fill=GOLD)
    draw.rounded_rectangle([s(19), s(19), s(w - 19), s(h - 19)], radius=s(r - 19), fill=INK)
    soft_lip(img, lambda dd, dy: dd.rounded_rectangle([s(19), s(19) + dy, s(w - 19), s(h - 19) + dy], radius=s(r - 19), fill=255), w, h)
    draw = ImageDraw.Draw(img)
    if arrow:
        ax, top, tip = 48, 32, 96
        draw.rounded_rectangle([s(ax - 7), s(top), s(ax + 7), s(tip - 20)], radius=s(3), fill=GOLD)
        draw.polygon([(s(ax - 20), s(tip - 26)), (s(ax + 20), s(tip - 26)), (s(ax), s(tip))], fill=GOLD)
        size = fitted(label, LETTER_CAP, 68)
        text_on_caps(draw, label, size, PAPER, s(w * .625), s(h / 2) + s(1))
    else:
        size = fitted(label, LETTER_CAP, w - 50)
        text_on_caps(draw, label, size, PAPER, s(w / 2), s(h / 2) + s(1))
    return finish(img, w, h), w, h, caps_height(label, size)


# The names builder N's hint uses (PadInput / ControlHints): one press glyph per pad family, left and right.
PRESS_GLYPHS = (
    ("press_l3_ps", "L3", False), ("press_r3_ps", "R3", False), ("press_ls_xb", "LS", False), ("press_rs_xb", "RS", False),
    ("press_ls_sw", "L", True), ("press_rs_sw", "R", True),
)


def plain_picture(draw_fn):
    """A plain 128 px picture, like the furniture's and the items' (the phone draws it as an Image, ~48-66 units)."""
    img, d = canvas(128, 128)
    draw_fn(img, d)
    return finish(img, 128, 128), 128, 128


def rot_rect(cx, cy, w, h, deg):
    import math
    a = math.radians(deg)
    ca, sa = math.cos(a), math.sin(a)
    return [(cx + dx * ca - dy * sa, cy + dx * sa + dy * ca) for dx, dy in ((-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2))]


def pic_pack_cups(img, d):
    # A sleeve of the café's paper cups (the back shelf's, with their coffee band): the top cup standing out of a clear sleeve,
    # the rims of the ones under it showing through, a kraft band round its middle.
    paper_cup(d, 32, 96, 12, 58)
    d.rounded_rectangle([s(30), s(48), s(98), s(122)], radius=s(7), fill=SLEEVE, **O)
    for y in (62, 106):
        d.line([(s(38), s(y)), (s(90), s(y))], fill=SLEEVE_LINE, width=s(4))
    d.rounded_rectangle([s(24), s(74), s(104), s(96)], radius=s(4), fill=KRAFT, **O)


def pic_pack_beans(img, d):
    # A 1 kg bag of beans: a coffee-brown bag, its rolled top with a gold tin tie, a cream label with a bean.
    poly(d, [(30, 36), (98, 36), (106, 120), (22, 120)], COFFEE)
    d.rounded_rectangle([s(32), s(14), s(96), s(38)], radius=s(4), fill=BAG_DARK, **O)
    d.rounded_rectangle([s(22), s(22), s(106), s(30)], radius=s(3), fill=GOLD, **O)
    d.rounded_rectangle([s(40), s(56), s(88), s(106)], radius=s(8), fill=CREAM, **O)
    d.ellipse([s(52), s(63), s(76), s(99)], fill=COFFEE, **O)
    d.line([(s(65), s(67)), (s(61), s(81)), (s(66), s(95))], fill=CREAM, width=s(4), joint="curve")


def pic_upg_driver(img, d):
    # Magnetic Driver: a red-handled screwdriver, standing, a screw held at its tip, the pull drawn as two gold arcs.
    d.rounded_rectangle([s(44), s(74), s(84), s(124)], radius=s(12), fill=HAT_RED, **O)
    for x in (56, 64, 72):
        d.line([(s(x), s(86)), (s(x), s(112))], fill=(0x8f, 0x2e, 0x1f, 255), width=s(4))
    d.rounded_rectangle([s(52), s(64), s(76), s(78)], radius=s(3), fill=STEEL, **O)
    d.rounded_rectangle([s(59), s(32), s(69), s(66)], radius=s(2), fill=STEEL, **O)
    poly(d, [(59, 34), (69, 34), (66, 26), (62, 26)], STEEL_DARK)
    d.rounded_rectangle([s(50), s(18), s(78), s(26)], radius=s(3), fill=STEEL, **O)          # the screw's head on the tip
    poly(d, [(57, 18), (71, 18), (68, 6), (64, 1), (60, 6)], STEEL)                         # its thread, point up
    for y in (9, 13):
        d.line([(s(59), s(y + 1)), (s(69), s(y - 1))], fill=INK, width=s(3))
    for r in (24, 34):
        d.arc([s(64 - r), s(22 - r), s(64 + r), s(22 + r)], 300, 345, fill=GOLD, width=s(5))
        d.arc([s(64 - r), s(22 - r), s(64 + r), s(22 + r)], 195, 240, fill=GOLD, width=s(5))


def pic_upg_machine(img, d):
    # Faster Machine: the café's coffee machine (note_machine's picture, here at full size) with a gold bolt.
    machine_drawing(d)
    poly(d, [(98, 50), (122, 50), (110, 74), (124, 74), (96, 112), (104, 84), (90, 84)], GOLD)


def pic_upg_bench(img, d):
    # Bigger Bench: the workbench with two devices on it at once (the phone and the camera, as on the tickets).
    d.rounded_rectangle([s(18), s(72), s(30), s(122)], radius=s(3), fill=WOOD_DARK, **O)
    d.rounded_rectangle([s(98), s(72), s(110), s(122)], radius=s(3), fill=WOOD_DARK, **O)
    d.rounded_rectangle([s(26), s(100), s(102), s(108)], radius=s(2), fill=WOOD_DARK, **O)
    d.rounded_rectangle([s(26), s(18), s(52), s(64)], radius=s(6), fill=INK, **O)
    d.rounded_rectangle([s(30), s(24), s(48), s(58)], radius=s(3), fill=SCREEN)
    d.rounded_rectangle([s(76), s(30), s(96), s(42)], radius=s(3), fill=CAMERA, **O)
    d.rounded_rectangle([s(58), s(38), s(120), s(66)], radius=s(5), fill=CAMERA, **O)
    d.ellipse([s(76), s(34), s(104), s(62)], fill=INK, **O)
    d.ellipse([s(82), s(40), s(98), s(56)], fill=(0x2d, 0x4d, 0x6e, 255))
    d.rounded_rectangle([s(6), s(62), s(122), s(76)], radius=s(4), fill=WOOD, **O)


def pic_upg_shelf(img, d):
    # Shelf Space: the intake trays at the till, stacked; the third is the new one (green, with a plus).
    for i, top in enumerate((10, 46, 82)):
        new = i == 2
        poly(d, [(10, top + 8), (118, top + 8), (112, top + 34), (16, top + 34)], BRAND if new else PAPER)
        if not new:
            if i == 0:
                d.rounded_rectangle([s(40), s(top - 2), s(62), s(top + 20)], radius=s(4), fill=INK, **O)   # a phone in it
            else:
                d.ellipse([s(60), s(top - 4), s(86), s(top + 22)], fill=GOLD, **O)                    # a watch in it
            poly(d, [(10, top + 14), (118, top + 14), (112, top + 34), (16, top + 34)], PAPER)
        else:
            d.line([(s(64), s(top + 13)), (s(64), s(top + 30))], fill=PAPER, width=s(7))
            d.line([(s(55), s(top + 21)), (s(73), s(top + 21))], fill=PAPER, width=s(7))


def pic_upg_brush(img, d):
    # Wide Brush: a wide scrubbing brush, its wooden back and handle, its bristles, and the shine it leaves.
    d.rounded_rectangle([s(40), s(14), s(88), s(54)], radius=s(16), fill=WOOD, **O)
    d.rounded_rectangle([s(52), s(26), s(76), s(44)], radius=s(8), fill=(0, 0, 0, 0), outline=INK, width=s(5))
    d.rounded_rectangle([s(8), s(46), s(120), s(72)], radius=s(8), fill=WOOD, **O)
    d.rounded_rectangle([s(12), s(72), s(116), s(98)], radius=s(3), fill=CREAM, **O)
    for x in range(22, 112, 10):
        d.line([(s(x), s(76)), (s(x), s(96))], fill=(0xb6, 0xa9, 0x92, 255), width=s(3))

    def sparkle(cx, cy, r):
        pts = [(cx, cy - r), (cx + r * .3, cy - r * .3), (cx + r, cy), (cx + r * .3, cy + r * .3), (cx, cy + r),
               (cx - r * .3, cy + r * .3), (cx - r, cy), (cx - r * .3, cy - r * .3)]
        poly(d, pts, GOLD)
    sparkle(24, 112, 10)
    sparkle(64, 114, 8)
    sparkle(104, 110, 11)


def pic_upg_restock(img, d):
    # Bulk Restock: a big kraft box, open, more cups and a bigger bag in it.
    paper_cup(d, 24, 50, 20, 62)
    paper_cup(d, 46, 72, 12, 58)
    poly(d, [(78, 30), (106, 30), (110, 64), (74, 64)], COFFEE)
    d.rounded_rectangle([s(74), s(26), s(110), s(34)], radius=s(3), fill=GOLD, **O)
    poly(d, [(14, 58), (2, 44), (44, 40), (52, 58)], KRAFT)
    poly(d, [(114, 58), (126, 44), (84, 40), (76, 58)], KRAFT)
    d.rounded_rectangle([s(14), s(56), s(114), s(122)], radius=s(4), fill=KRAFT, **O)
    d.rectangle([s(16), s(78), s(112), s(90)], fill=(0xb0, 0x82, 0x4c, 255))
    d.line([(s(14), s(78)), (s(114), s(78))], fill=INK, width=s(3))
    d.line([(s(14), s(90)), (s(114), s(90))], fill=INK, width=s(3))


# The Shop's eight pictures (his 6 Nov: "less words and more pictures"): the two packs (ShopInventory.Pack) and one for each
# upgrade, by what it does (UpgradeType, never renamed: NoteIcons.ForUpgrade).
SHOP_PICTURES = (
    ("pack_cups", pic_pack_cups), ("pack_beans", pic_pack_beans),
    ("upg_driver", pic_upg_driver), ("upg_machine", pic_upg_machine), ("upg_bench", pic_upg_bench),
    ("upg_shelf", pic_upg_shelf), ("upg_brush", pic_upg_brush), ("upg_restock", pic_upg_restock),
)


def pic_stat_work(img, d):
    # Your work: a wrench and a screwdriver, crossed.
    poly(d, rot_rect(70, 70, 74, 15, 45), STEEL)                          # the wrench's handle
    d.ellipse([s(10), s(10), s(50), s(50)], fill=STEEL, **O)              # its head
    poly(d, rot_rect(24, 24, 16, 26, 45), (0, 0, 0, 0))                   # its open jaw
    d.ellipse([s(92), s(92), s(116), s(116)], fill=STEEL, **O)
    d.ellipse([s(98), s(98), s(110), s(110)], fill=(0, 0, 0, 0), outline=INK, width=s(4))
    poly(d, rot_rect(76, 52, 66, 9, -45), STEEL)                          # the screwdriver's shaft
    poly(d, rot_rect(34, 94, 46, 22, -45), HAT_RED)                       # its handle


def pic_stat_guests(img, d):
    # The café's guests: someone sitting in with a cup at a round table (they pay at the table, without a pop).
    d.ellipse([s(30), s(10), s(70), s(50)], fill=SKIN, **O)                                  # the head
    d.rounded_rectangle([s(14), s(46), s(86), s(100)], radius=s(24), fill=GNOME_BLUE, **O)  # the shoulders
    d.rounded_rectangle([s(58), s(98), s(70), s(124)], radius=s(3), fill=WOOD_DARK, **O)    # the table's stem
    d.ellipse([s(6), s(80), s(122), s(106)], fill=WOOD, **O)                                 # its top
    paper_cup(d, 80, 106, 54, 90)                                                            # the cup on it


def pic_stat_reviews(img, d):
    # The reviews: the Reviews app's own picture, a speech bubble with a heart (never a star: stars are the café's).
    pic_reviews(img, d)


def pic_stat_reputation(img, d):
    # Reputation: a gold star, the café's (what reputation adds up to).
    import math
    pts = []
    for i in range(10):
        a = math.radians(-90 + i * 36)
        r = 58 if i % 2 == 0 else 25
        pts.append((64 + r * math.cos(a), 70 + r * math.sin(a)))
    poly(d, pts, GOLD)


def pic_stat_finds(img, d):
    # Your finds: a thrift price tag on its string (note_thrift's tag, big), a dollar on it.
    d.line([(s(14), s(18)), (s(46), s(46))], fill=INK, width=s(5))
    poly(d, [(40, 44), (60, 24), (118, 82), (98, 102), (40, 102)], GOLD_SOFT)
    d.ellipse([s(48), s(52), s(62), s(66)], fill=PAPER, outline=INK, width=s(4))
    text_centred(d, None, "$", 46, COFFEE, s(78), s(76))


# Details' pictures (his 6 Nov: "Just a bunch of words"): the money card's tiles on Reviews, each a picture, a number and a word.
STAT_PICTURES = (
    ("stat_work", pic_stat_work), ("stat_guests", pic_stat_guests), ("stat_finds", pic_stat_finds),
    ("stat_reviews", pic_stat_reviews), ("stat_reputation", pic_stat_reputation),
)


def pic_today(img, d):
    # Today (the pause phone by day: the day so far): the sun.
    import math
    cx, cy = 64, 64
    for i in range(8):
        a = math.radians(i * 45 + 22.5)
        x0, y0 = cx + 31 * math.cos(a), cy + 31 * math.sin(a)
        x1, y1 = cx + 47 * math.cos(a), cy + 47 * math.sin(a)
        d.line([(s(x0), s(y0)), (s(x1), s(y1))], fill=INK, width=s(14))
        d.line([(s(x0), s(y0)), (s(x1), s(y1))], fill=GOLD, width=s(6))
    d.ellipse([s(cx - 27), s(cy - 27), s(cx + 27), s(cy + 27)], fill=GOLD, **O)


def pic_settings(img, d):
    # Settings: a gear (eight teeth round a ring, a hole in the middle), in the Settings header's slate.
    import math
    cx, cy = 64, 64
    pts = []
    for t in range(8):
        for dd in (-15, -9, 9, 15):
            r = 48 if abs(dd) < 10 else 37
            a = math.radians(t * 45 + dd)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    poly(d, pts, SETTINGS_INK)
    d.ellipse([s(cx - 15), s(cy - 15), s(cx + 15), s(cy + 15)], fill=TILE_SETTINGS, **O)


# ---------------------------------------------------------------- the list

def all_icons():
    icons = []

    def add(name, made):
        # (picture, w, h) or, for an icon whose identity is its label (1 Nov 2026), (picture, w, h, the label's height).
        img, w, h = made[0], made[1], made[2]
        icons.append((name, img, w, h, made[3] if len(made) > 3 else None))

    add("ps_cross", disc(ps_cross))
    add("ps_circle", disc(ps_circle))
    add("ps_square", disc(ps_square))
    add("ps_triangle", disc(ps_triangle))
    for name, label in (("ps_l1", "L1"), ("ps_r1", "R1"), ("ps_l2", "L2"), ("ps_r2", "R2")):
        add(name, pill(label))
    # 1 Nov 2026: OPTIONS, SHARE and CREATE are wide word pills at the end of the sheet now (THE LABELS READ). Their old
    # places keep the old small pills, unnamed (not in the JSON), so every icon after them keeps its place.
    add(None, pill("OPTIONS", size=30))
    add(None, pill("SHARE", size=30))
    add(None, pill("CREATE", size=30))
    add("ps_touchpad", pill(symbol_fn=touchpad_glyph))

    add("xb_a", disc(letter("A", XB_A)))
    add("xb_b", disc(letter("B", XB_B)))
    add("xb_x", disc(letter("X", XB_X)))
    add("xb_y", disc(letter("Y", XB_Y)))
    for name, label in (("xb_lb", "LB"), ("xb_rb", "RB"), ("xb_lt", "LT"), ("xb_rt", "RT")):
        add(name, pill(label))
    add("xb_menu", pill(symbol_fn=menu_lines))
    add("xb_view", pill(symbol_fn=view_squares))

    add("sw_a", disc(letter("A", PAPER)))
    add("sw_b", disc(letter("B", PAPER)))
    add("sw_x", disc(letter("X", PAPER)))
    add("sw_y", disc(letter("Y", PAPER)))
    for name, label in (("sw_l", "L"), ("sw_r", "R"), ("sw_zl", "ZL"), ("sw_zr", "ZR")):
        add(name, pill(label))
    add("sw_plus", pill(symbol_fn=plus_glyph))
    add("sw_minus", pill(symbol_fn=minus_glyph))

    for arm in ("up", "down", "left", "right", "updown", "leftright"):
        add("dpad_" + arm, dpad(arm))
    add("ls", stick("L", False))
    add("rs", stick("R", False))
    add("ls_press", stick("L", True))
    add("rs_press", stick("R", True))

    for c in "abcdefghijklmnopqrstuvwxyz":
        add("key_" + c, keycap(c.upper()))
    for c in "0123456789":
        add("key_" + c, keycap(c))
    add("key_esc", keycap("Esc", size=44))
    add("key_tab", keycap("Tab", size=44))
    add("key_space", keycap("Space", wide=True, size=50))
    add("key_ctrl", keycap("Ctrl", size=44))
    add("key_shift", keycap("Shift", size=40))
    add("key_enter", keycap("Enter", size=38))
    for arrow in ("up", "down", "left", "right"):
        add("key_" + arrow, keycap("", arrow=arrow))

    for part in ("left", "right", "middle", "wheel", "drag"):
        add("mouse_" + part, mouse(part))

    for kind in ("latte", "coffee", "tea", "espresso", "hotchocolate", "americano"):
        add("drink_" + kind, drink(kind))
    # 26 Oct 2026 (Icons on notes): the ten note chips, last, so every older icon keeps its place on the sheet.
    for name, picture in NOTE_ICONS:
        add(name, note_chip(picture))
        # 2 Nov 2026 (Round 2): Ace's café for the Franchise picture, in the 192 px left free at the end of the chips' first
        # row (after note_table): note_thrift still starts the next row, so no icon after it moves.
        if name == "note_table":
            add("cafe_ace", cafe_picture())
    # 26 Oct 2026 (Icons 2): the furniture, the tickets' items and the facts' kinds, after them for the same reason.
    for name, picture in FURNITURE_ICONS:
        if name not in DECOR_ICONS:   # 7 Nov 2026: the décor goes at the end (below)
            add(name, picture())
    for name, picture in ITEM_ICONS:
        add(name, picture())
    for name, picture in KIND_ICONS:
        add(name, kind_chip(picture, his=False))
    for name, picture in KIND_ICONS:
        add(name + "_his", kind_chip(picture, his=True))
    # 1 Nov 2026 (THE LABELS READ): the word pills, last, so every older icon keeps its place on the sheet.
    for name, word in (("ps_options", "Options"), ("ps_share", "Share"), ("ps_create", "Create")):
        add(name, word_pill(word))
    # 2 Nov 2026 (Round 2): the second café as a chip, the phone's app tiles and the greyed second café, after the word pills
    # on their row (the sheet's last free space), so every older icon keeps its place.
    add("note_second_cafe", note_chip(second_cafe_inner))
    for name, tile, drawing in APP_ICONS:
        add(name, app_tile(tile, drawing))
    add("cafe_second", cafe_picture(two=True))
    # 7 Nov 2026 (Round 3): the sticks' clicks (builder N's hint), the Shop's eight pictures, Details' five and the pause phone's
    # two tiles, on new rows under the old ones (SHEET_H), so every older icon keeps its place.
    for name, label, arrow in PRESS_GLYPHS:
        add(name, press_stick(label, arrow))
    for name, drawing in SHOP_PICTURES + STAT_PICTURES:
        add(name, plain_picture(drawing))
    add("app_today", app_tile(TILE_REVIEWS, pic_today))
    add("app_settings", app_tile(TILE_SETTINGS, pic_settings))
    # 7 Nov 2026 (Round 4 F): the four looks-only décor pieces, after the pause phone's tiles on the same row, so no other cell moves.
    for name, picture in FURNITURE_ICONS:
        if name in DECOR_ICONS:
            add(name, picture())
    return icons


# ---------------------------------------------------------------- the folder: a file per icon (8 Nov 2026, Round 6)

# Every icon's file by its sheet name, what it is in kebab-case under its family's folder. IconLibrary.FileOf (C#) is the same
# rule, and the Icons check holds the two together (every entry's "file" in the JSON is what IconLibrary.FileOf says).
GLYPH_PREFIXES = ("ps_", "xb_", "sw_", "dpad_", "key_", "mouse_", "press_")
GLYPH_NAMES = ("ls", "rs", "ls_press", "rs_press")
FAMILY_PREFIXES = (("drink_", "drink"), ("note_", "note"), ("kind_", "kind"), ("furn_", "furn"), ("item_", "item"),
                   ("app_", "app"), ("pack_", "pack"), ("upg_", "upg"), ("stat_", "stat"))
FILE_STEMS = {   # the few whose sheet name isn't what they are
    "drink_hotchocolate": "drink-hot-chocolate",
    "cafe_ace": "app-franchise-cafe-ace",          # the Franchise app's picture: Ace's café ...
    "cafe_second": "app-franchise-cafe-second",    # ... and the second one, greyed with its "2"
}


def file_of(name):
    """The icon's file, relative to ICON_DIR: '<family>/<family>-<what>.png' (glyph/glyph-ps-cross.png, drink/drink-latte.png)."""
    stem = FILE_STEMS.get(name)
    if stem is None:
        if name in GLYPH_NAMES or name.startswith(GLYPH_PREFIXES):
            stem = "glyph-" + name.replace("_", "-")
        else:
            for prefix, family in FAMILY_PREFIXES:
                if name.startswith(prefix):
                    stem = family + "-" + name[len(prefix):].replace("_", "-")
                    break
            else:
                raise ValueError("no family for the icon " + name)
    return stem.split("-")[0] + "/" + stem + ".png"


def png_bytes(img):
    buf = io.BytesIO()
    img.save(buf, format="PNG", optimize=True)
    return buf.getvalue()


def sha1(data):
    return hashlib.sha1(data).hexdigest()


def cell_of(img, w, h):
    """The icon as the sheet shows it: pasted with its own alpha as the mask on a clear cell, as pack() pastes it."""
    cell = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    cell.paste(img, (0, 0), img)
    return cell


def write_folder(icons, sheet, entries, previous):
    """Each icon's file into ICON_DIR, never over his; his files onto the sheet in their cells. Returns (written, his)."""
    by_name = {name: (img, w, h) for name, img, w, h, _ in icons if name is not None}
    written, his = [], []
    for e in entries:
        name = e["name"]
        img, w, h = by_name[name]
        rel = file_of(name)
        path = os.path.join(ICON_DIR, *rel.split("/"))
        drink_kind = name[len("drink_"):] if name.startswith("drink_") else None
        placeholder = png_bytes(drink_file(drink_kind) if drink_kind else cell_of(img, w, h))
        drawn = sha1(placeholder)
        e["file"] = rel
        e["drawn"] = drawn
        if drink_kind:
            e["src"] = drawn   # the cell is this drawing at 128 (the step keeps it while the file is the placeholder)
        had = open(path, "rb").read() if os.path.isfile(path) else None
        was = previous.get(name, {}).get("drawn")
        if had is None or sha1(had) == drawn or (was is not None and sha1(had) == was):
            # No file, or the placeholder this script wrote (the same, or an older drawing of it): (re)write it.
            if had != placeholder:
                os.makedirs(os.path.dirname(path), exist_ok=True)
                with open(path, "wb") as f:
                    f.write(placeholder)
                written.append(rel)
            continue
        # His: the sheet shows his file in this cell, copied as it is at the cell's size, else shrunk to it (Lanczos).
        mine = Image.open(io.BytesIO(had)).convert("RGBA")
        if mine.size != (w, h):
            mine = mine.resize((w, h), Image.LANCZOS)
            e["src"] = sha1(had)
        else:
            e.pop("src", None)
        sheet.paste(mine, (e["x"], e["y"]))   # straight: his alpha as he drew it
        his.append(rel)
    return written, his


# ---------------------------------------------------------------- packing and writing

def pack(icons):
    """Rows, left to right, top to bottom, a gutter between; the rects are tight to each icon. An icon with no name keeps
    its place on the sheet (its old picture) but isn't listed."""
    sheet = Image.new("RGBA", (SHEET_W, SHEET_H), (0, 0, 0, 0))
    entries = []
    x, y, row_h = GUTTER, GUTTER, 0
    for name, img, w, h, label_h in icons:
        if x + w + GUTTER > SHEET_W:
            x = GUTTER
            y += row_h + GUTTER
            row_h = 0
        if y + h + GUTTER > SHEET_H:
            sys.exit("The icons don't fit on a %d x %d px sheet." % (SHEET_W, SHEET_H))
        sheet.paste(img, (x, y), img)
        if name is not None:
            entry = {"name": name, "x": x, "y": y, "w": w, "h": h}
            if label_h is not None:
                entry["label_h"] = round(label_h, 1)   # the label's letters' height on the sheet (the labs' rule)
            entries.append(entry)
        x += w + GUTTER
        row_h = max(row_h, h)
    return sheet, entries


def main():
    icons = all_icons()
    names = [n for n, *_ in icons if n is not None]
    assert len(names) == len(set(names)), "duplicate icon names"
    files = [file_of(n) for n in names]
    assert len(files) == len(set(files)), "two icons share a file name"
    sheet, entries = pack(icons)
    os.makedirs(OUT_DIR, exist_ok=True)
    png_path, json_path = os.path.join(OUT_DIR, PNG_NAME), os.path.join(OUT_DIR, JSON_NAME)
    # 8 Nov 2026 (Round 6): the files, and his on the sheet (the last JSON says which files are this script's placeholders).
    previous = {}
    if os.path.isfile(json_path):
        with open(json_path, encoding="utf-8") as f:
            previous = {e["name"]: e for e in json.load(f).get("icons", []) if "name" in e}
    written, his = write_folder(icons, sheet, entries, previous)
    sheet.save(png_path, optimize=True)
    data = {
        "png": PNG_NAME,
        "width": SHEET_W,
        "height": SHEET_H,
        "origin": "top-left",
        "font": os.path.relpath(FONT_PATH, REPO) if FONT_PATH.startswith(REPO) else FONT_PATH,
        "icons": entries,
    }
    with open(json_path, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=1)
    print("Wrote %d icons to %s and %s (letters: %s)" % (len(entries), png_path, json_path, data["font"]))
    print("The folder %s: %d files, %d written now, %d his (kept, and on the sheet)%s" % (
        os.path.relpath(ICON_DIR, REPO), len(entries), len(written), len(his), (": " + ", ".join(his)) if his else ""))
    # 1 Nov 2026: every pad label's height beside the HUD's smallest words, against the labs' floor.
    small = [(e["name"], e["label_h"] * SMALLEST_TEXT_PX / POINT_SIZE) for e in entries if "label_h" in e]
    under = [(n, px) for n, px in small if px < LABEL_FLOOR_PX]
    print("Labels at %d px words: %d measured, smallest %.1f px (%s); %d under %d px%s" % (
        SMALLEST_TEXT_PX, len(small), min(px for _, px in small), min(small, key=lambda p: p[1])[0], len(under), LABEL_FLOOR_PX,
        (": " + ", ".join("%s %.1f" % u for u in under)) if under else ""))


if __name__ == "__main__":
    main()
