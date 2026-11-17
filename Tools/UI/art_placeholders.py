#!/usr/bin/env python3
"""
The list for his art pass, and its contact sheet (8 Nov 2026, Round 6; his 7 Nov verdict: "I will be reworking on all the
artwork so make sure to have all those as placeholders, for example the icons of the apps, the icons on the beverage machine";
his call 7: icons as PNG files, one folder, one registry with the code-drawn picture as the fallback, a list for his art pass).

WHAT IT WRITES (run from anywhere: paths are worked out from this file; python3 -I Tools/UI/art_placeholders.py):
  Docs/Studio/art-placeholders.md         his workflow first, then one row per file in Assets/Art/Resources/Icons: its name, family,
                                          where it shows, its size on screen at 1080p, the PNG's size, whether the game tints it
                                          or the file's colours are used, what it must say at a glance, and its status
                                          (placeholder or his). The section "Other builders' pictures" is kept as it is (edited by
                                          hand: the lines the other builders send).
  Docs/Studio/art-placeholders-sheet.png  every picture in the folder with its name under it, by family (a tinted picture on a
                                          dark tile, a coloured one on paper); a picture not baked yet is an empty dashed tile.
WHERE THE FACTS COME FROM: the files themselves (sizes), Assets/Data/Resources/UI/ButtonIcons/button_icons.json (the packed
icons' cells and placeholders' fingerprints, "drawn"), each file's .meta when there is one (the bake's "placeholder sha1=..." in
its userData: on the Mac), and the table below (where each shows and what it must say, read from the code that draws it).
The Icons check (Fixit Fidget › Checks › Icons) fails if a file in the folder has no row here: run this again after a new file.
"""
import hashlib
import json
import os
import re
import sys

from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
ICONS = os.path.join(REPO, "Assets", "Art", "Resources", "Icons")
SHEET_JSON = os.path.join(REPO, "Assets", "Data", "Resources", "UI", "ButtonIcons", "button_icons.json")
DOC = os.path.join(REPO, "Docs", "Studio", "art-placeholders.md")
SHEET_PNG = os.path.join(REPO, "Docs", "Studio", "art-placeholders-sheet.png")
FONT = os.path.join(REPO, "Assets", "Fonts", "Baloo2", "Baloo2-SemiBold.ttf")

KEEP_START = "<!-- other builders: kept by hand (art_placeholders.py keeps this section as it is) -->"
KEEP_END = "<!-- end of the other builders' section -->"

FAMILIES = ["glyph", "drink", "note", "kind", "furn", "item", "app", "pack", "upg", "stat", "hud", "bark", "mark", "photo", "tool"]
PACKED = {"glyph", "drink", "note", "kind", "furn", "item", "app", "pack", "upg", "stat"}

TINTED, COLOURED = "tinted by the game (draw it white)", "coloured in the file"

# ---------------------------------------------------------------- the code-drawn pictures and the tool icons, one row each
# name: (where it shows, size on screen at 1080p, tinted or coloured, what it must say at a glance)
DRAWN = {
    # hud (HudArt; HudCorners, HudMoney, HudSky, JobTicket)
    "hud-sign-chain-link": ("the HUD sign's two chain links (HudCorners)", "9 x 9", TINTED, "a brass link the sign hangs from"),
    "hud-money-hanging-ring": ("the money board's two hanging rings (HudCorners)", "14 x 14", TINTED, "a brass ring"),
    "hud-ticket-patience-ring": ("every ticket: the ring round the face, its grey track and its patience fill (JobTicket)", "52 x 52", TINTED,
                                 "how much patience is left: keep it a plain, even ring (the game fills it round from the top)"),
    "hud-window-sun": ("the HUD window's sun, moving with the hour (HudSky)", "15 x 15", TINTED, "the sun"),
    "hud-paper-torn-foot": ("tiled along the foot of every ticket and the receipt (JobTicket, HudMoney)", "16 x 10 a tile", TINTED,
                            "torn paper: its teeth must meet at the left and right edges (it repeats)"),
    "hud-sparkle": ("the stars' glint running the road; the money's sparkles (HudCorners, HudMoney)", "12 x 12 to 16 x 16", TINTED, "a glint"),
    "hud-glow": ("every soft glow: behind the stars, the jar (120 px), the sun and the moon, the city's lamps (HudCorners, HudMoney, HudSky, HudCity)",
                 "6 to 120 px", TINTED, "a soft round light with no edge"),
    "hud-window-moon": ("the HUD window's moon at night (HudSky)", "12 x 12", TINTED, "the moon"),
    "hud-star": ("the café's five stars on the HUD (HudCorners)", "22 x 22", TINTED, "a star: faint until earned, gold when earned"),
    "hud-sign-cup": ("the cup on the café's sign, both faces (HudCorners)", "26 x 22", TINTED, "a hot cup: the café"),
    "hud-window-cloud": ("the clouds drifting past the HUD window (HudSky)", "64 x 27, 52 x 22", TINTED, "a cloud"),
    "hud-bill": ("the bill flying to the jar and away from it, with its two ghosts (HudMoney)", "58 x 28", COLOURED, "a banknote: money in"),
    "hud-coin": ("the coin flying to the jar (HudMoney)", "22 x 22", COLOURED, "a coin: a tip"),
    "hud-tip-jar-back": ("the tip jar, its glass behind the money (HudMoney)", "48 x 60", COLOURED, "the jar's back glass"),
    "hud-tip-jar-contents": ("the tip jar's money, shown from the bottom up by the day's takings (HudMoney)", "48 x 60", COLOURED,
                             "a jar full of money: fill its whole height (the game shows a share of it)"),
    "hud-tip-jar-front": ("the tip jar's front glass and label, over the money (HudMoney)", "48 x 60", COLOURED, "the jar: glass and its label"),
    "hud-cafe-front-dark": ("the little café at the end of the stars' road (HudCorners)", "26 x 24", COLOURED, "the café, lights off"),
    "hud-cafe-front-lit": ("the same, fading in when it lights up (HudCorners)", "26 x 24", COLOURED, "the café, lights on (the same drawing, lit)"),
    "hud-sign-scroll": ("the scroll at the end of the sign's bracket (HudCorners)", "22 x 22", TINTED, "a brass scroll"),
    # bark (Juice's badges, NoticeMark, Barks)
    "bark-badge-heart": ("a badge over a head (Juice.Emote): a perfect repair", "58 (first person), 80 (from above)", COLOURED, "loved it"),
    "bark-badge-star": ("a badge over a head: a good repair", "58 / 80", COLOURED, "pleased"),
    "bark-badge-cup": ("a badge over a head: a drink wanted or given", "58 / 80", COLOURED, "a drink"),
    "bark-badge-tick": ("a badge over a head, and over the fixed thrift find (Juice.Mark)", "58 / 80; 46 / 64 on a find", COLOURED, "reassured; done"),
    "bark-badge-dots": ("a badge over a head: so-so, let down", "58 / 80", COLOURED, "hmm"),
    "bark-badge-cloud": ("a badge over a head: it came back unfixed", "58 / 80", COLOURED, "gloomy"),
    "bark-badge-drop": ("a badge over a head: getting frustrated", "58 / 80", COLOURED, "sweating"),
    "bark-badge-burst": ("a badge over a head: furious, walking out", "58 / 80", COLOURED, "angry"),
    "bark-badge-mess": ("the badge over a messy table until it's cleared (Juice.Mark)", "46 (first person), 64 (from above)", COLOURED, "a mess here: clear it"),
    "bark-notice-paper": ("Grace's mark beside her head at night: the paper disc under the \"?\" (NoticeMark)", "54 x 54", COLOURED, "she might notice you"),
    "bark-notice-fill": ("the same mark's fill, rising from the bottom as she notices (NoticeMark)", "54 x 54", TINTED,
                         "keep it the disc inside the rim, plain: the game fills it amber from the bottom"),
    "bark-bubble-tail": ("every speech bubble's tail, and the choosing arrow (Barks)", "10 x 18", TINTED, "a pointer: draw it pointing right"),
    "bark-her-steps": ("Grace's footsteps at night, in first person, while she walks out of sight (HerSteps); over her mark's paper disc", "52 x 52", TINTED,
                       "two footprints, one ahead of the other: draw them white, the game tints them ink"),
    # mark (Juice, BenchCards, JobMarker, FixedStamp, NightPointer, LessonCard)
    "mark-spark": ("sparks from a point: a part fitted, grime gone, a repair done (Juice.Sparkle)", "10 to 40 px", TINTED, "a spark"),
    "mark-dust-mote": ("the brush's puff of dust, the cloth's motes (Juice.Dust)", "14 to 48 px", TINTED, "a soft round mote with no edge"),
    "mark-bench-check": ("the bench card: a done step's tick, and the finished card's tick (BenchCards)", "12 px; 40 px", TINTED, "done"),
    "mark-bench-flip-arrow": ("the bench card: the step that wants the device flipped (BenchCards)", "16 x 16", TINTED, "flip it over"),
    "mark-job-tag-disc": ("the job's colour tag over a device, its paper rim and its colour dot (JobMarker; a world sprite, one unit across)",
                          "about 15 px wide", TINTED, "this one is that customer's (the game colours it)"),
    "mark-job-tag-price": ("the \"$\" on a thrift find's tag (JobMarker; mipmapped)", "about 9 px tall", TINTED, "for sale"),
    "mark-fixed-stamp-frame": ("the rubber frame of the FIXED stamp slammed on a finished repair (FixedStamp)", "204 x 98", TINTED,
                               "a worn rubber stamp's frame"),
    "mark-night-arrow": ("the night's arrow to tonight's place, the amber dart (NightPointer)", "72 x 72", TINTED, "go this way"),
    "mark-night-arrow-rim": ("the same arrow's dark rim, under the dart (NightPointer)", "72 x 72", TINTED, "the dart's outline, a little bigger"),
    "mark-lesson-nerve": ("the lesson card's picture: Nerve (LessonCard)", "160 x 160", COLOURED, "keeping a straight face"),
    "mark-lesson-feet": ("the lesson card's picture: Soft feet (LessonCard)", "160 x 160", COLOURED, "walking quietly"),
    "mark-lesson-doors": ("the lesson card's picture: Doors (LessonCard)", "160 x 160", COLOURED, "a door left ajar"),
    "mark-lesson-routines": ("the lesson card's picture: Routines (LessonCard)", "160 x 160", COLOURED, "her hours: a clock"),
    "mark-lesson-star": ("the lesson card's picture when a lesson has none of its own (LessonCard)", "160 x 160", COLOURED, "a lesson learned"),
    # app: the phone's own glyphs (RecapPhone)
    "app-glyph-star": ("the phone's stars (Franchise's bar, Tonight's road) and a star badge (RecapPhone)", "24 to 32 px", TINTED, "a star"),
    "app-glyph-house": ("Franchise's header; the second café's mark (RecapPhone)", "24 px", TINTED, "a café (Franchise)"),
    "app-glyph-bag": ("the Shop's header; a shop tile's picture before the sheet has one (RecapPhone)", "24 to 36 px", TINTED, "shopping"),
    "app-glyph-note": ("Notes' header (RecapPhone)", "24 px", TINTED, "notes"),
    "app-glyph-tick": ("the thrift find's tile and money tile before the sheet has theirs (RecapPhone)", "34 to 36 px", TINTED, "a find, done"),
    "app-glyph-cup": ("the cups pack's tile before the sheet has its picture (RecapPhone)", "36 px", TINTED, "paper cups"),
    "app-glyph-cup-lid": ("drawn with the cup (RecapPhone)", "36 px", TINTED, "a cup's lid"),
    "app-glyph-bean": ("the beans pack's tile before the sheet has its picture (RecapPhone)", "36 px", TINTED, "a coffee bean"),
    "app-glyph-bean-crease": ("drawn on the bean (RecapPhone)", "36 px", TINTED, "the bean's crease"),
    "app-glyph-moon": ("Tonight (RecapPhone)", "36 px", TINTED, "tonight"),
    "app-glyph-gear": ("Settings' tile and an upgrade's before the sheet has theirs; your work's money tile (RecapPhone)", "34 to 36 px", TINTED, "settings; work"),
    "app-glyph-sun": ("the pause phone's Today tile before the sheet has it (RecapPhone)", "36 px", TINTED, "today"),
    "app-glyph-bubble": ("Reviews' tile and money tile before the sheet has theirs (RecapPhone)", "34 to 36 px", TINTED, "what people said"),
    "app-glyph-chair": ("the Café tile and the guests' money tile before the sheet has theirs (RecapPhone)", "34 to 36 px", TINTED, "the café's seats"),
}
TOOLS = {
    "tool-screwdriver": "unscrew", "tool-pry": "pry it open", "tool-tweezers": "pick it out", "tool-brush": "brush the dust off",
    "tool-cloth": "wipe it clean", "tool-screw": "a screw", "tool-new-part": "a new part", "tool-cover": "the cover",
    "tool-part-phone": "the phone's new part", "tool-part-watch": "the watch's new part", "tool-part-camera": "the camera's new part",
    "tool-cover-phone": "the phone's back cover", "tool-cover-watch": "the watch's back plate",
    "tool-dust": "the dust is still on it: brush or wipe it off for Perfect (call 3)",
}
# 9 Nov 2026: a tool picture not from the Blender lead's render alone.
TOOL_STATUS = {"tool-dust": "placeholder (the brush's render with dust motes painted over it in PIL, 9 Nov 2026)"}
PHOTO_SUBJECTS = {   # NoteSubjects: the notebook's drawings (photo-<key>), shown only where the subject has no photo in UI/NotePhotos
    "grace": "Grace", "lodger": "the man at the bins", "officer": "the Officer", "neighbours": "the neighbours' houses",
    "someone": "a regular (no face of their own)", "gracehouse": "Grace's house", "backdoor": "the café's back door",
    "alley": "the bins", "corner": "his corner", "cafe": "Ace's café", "barnaby": "Barnaby, Grace's gnome",
    "cups": "Grace's reunion cups", "crate": "his crate", "cones": "the road works' cones",
}

# ---------------------------------------------------------------- the packed families: what each says, where it shows

GLYPH_SETS = {"ps": "PlayStation's", "xb": "Xbox's", "sw": "the Switch's"}
GLYPH_WORDS = {
    "cross": "cross (x) button", "circle": "circle button", "square": "square button", "triangle": "triangle button",
    "touchpad": "touchpad", "options": "Options button", "share": "Share button", "create": "Create button",
    "menu": "Menu button", "view": "View button", "plus": "+ button", "minus": "- button",
    "esc": "Esc key", "tab": "Tab key", "space": "Space bar", "ctrl": "Ctrl key", "shift": "Shift key", "enter": "Enter key",
    "up": "up", "down": "down", "left": "left", "right": "right", "updown": "up and down", "leftright": "left and right",
}


def glyph_says(stem):
    parts = stem[len("glyph-"):].split("-")
    head, rest = parts[0], parts[1:]
    if head in GLYPH_SETS:
        word = GLYPH_WORDS.get(rest[0], rest[0].upper() if len(rest[0]) <= 2 else rest[0])
        if word == rest[0].upper() and len(rest[0]) == 1:
            word = rest[0].upper() + " button"
        return GLYPH_SETS[head] + " " + word
    if head == "dpad":
        return "the D-pad's " + GLYPH_WORDS.get(rest[0], rest[0])
    if head in ("ls", "rs"):
        return ("the left stick" if head == "ls" else "the right stick") + (" pressed in" if rest else "")
    if head == "key":
        k = rest[0]
        if k in ("up", "down", "left", "right"):
            return f"the {k} arrow key"
        return "the " + GLYPH_WORDS[k] if k in GLYPH_WORDS else "the " + k.upper() + " key"
    if head == "mouse":
        return {"left": "the left mouse button", "right": "the right mouse button", "middle": "the middle mouse button",
                "wheel": "the mouse wheel", "drag": "drag with the mouse"}.get(rest[0], "the mouse")
    if head == "press":
        side = "left" if rest[0][0] == "l" else "right"
        if rest[1] == "sw":
            return f"the Switch's {side} stick clicked in (its letter and a press arrow)"
        pad = {"ps": "PlayStation", "xb": "Xbox"}[rest[1]]
        return f"{pad}'s {rest[0].upper()}: the {side} stick clicked in"
    return stem


PACKED_ROWS = {
    # family: (where it shows, size on screen at 1080p (from the cell's height), what it must say)
    "glyph": ("in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints)",
              lambda w, h: f"about {round(h * 0.202)} px tall beside 24 px words"),
    "drink": ("the ticket's drink (44 px), the speech bubble's order (46 px), the machine's prompt line (in the words)",
              lambda w, h: "44 to 46 px; about 26 px in a line"),
    "note": ("before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px)",
             lambda w, h: "about 32 px beside 26 px words; 48 px on the phone"),
    "kind": ("the bullets of the notebook's facts, the night's page and the phone's Notes", lambda w, h: "about 26 to 32 px"),
    "furn": ("Arrange's strip: each furniture kind's card", lambda w, h: "about 60 px"),
    "item": ("the tickets: the repair device or the clock", lambda w, h: "44 px"),
    "app": ("the phone's bar: each app's tile (RecapPhone)", lambda w, h: "64 px"),
    "pack": ("the Shop's tiles: the packs of cups and beans", lambda w, h: "60 px"),
    "upg": ("the Shop's tiles: each upgrade, by what it does", lambda w, h: "60 px"),
    "stat": ("the money card on Reviews: each tile's picture", lambda w, h: "48 px"),
}
PACKED_SAYS = {
    "drink-latte": "a latte (the footed glass, a heart in its foam)", "drink-coffee": "a coffee (a tall diner mug)",
    "drink-tea": "a tea (a teacup with its bag's tag)", "drink-espresso": "an espresso (a tiny cup on a saucer)",
    "drink-hot-chocolate": "a hot chocolate (a squat mug under cream)", "drink-americano": "an americano (a slim paper cup to go)",
    "note-back-shelf": "the back shelf (go there)", "note-table": "a table (clear it)", "note-thrift": "the thrift find",
    "note-gnome": "Grace's gnome", "note-cups-sleeve": "a sleeve of Grace's cups", "note-cones": "the road cones",
    "note-door": "the back door", "note-bins": "the bins", "note-house": "a house", "note-machine": "the drinks machine",
    "note-second-cafe": "the goal: a second café",
    "kind-where": "where someone is", "kind-owns": "what someone owns", "kind-when": "when they do it", "kind-said": "what was said",
    "kind-who": "who they are to someone", "kind-secret": "a secret",
    "app-reviews": "Reviews: what people said", "app-franchise": "Franchise: the next café", "app-shop": "the Shop",
    "app-notes": "Notes", "app-cafe": "the Café (Arrange)", "app-today": "Today", "app-settings": "Settings",
    "app-franchise-cafe-ace": "Ace's café", "app-franchise-cafe-second": "the second café (greyed, its \"2\")",
    "item-phone": "a phone", "item-watch": "a pocket watch", "item-camera": "a film camera", "item-clock": "a clock (time)",
    "pack-cups": "a sleeve of 20 cups", "pack-beans": "a 1 kg bag of beans",
    "upg-driver": "Magnetic Driver: faster screws", "upg-machine": "Faster Machine", "upg-bench": "Bigger Bench",
    "upg-shelf": "Shelf Space: another intake tray", "upg-brush": "Wide Brush: faster scrubbing", "upg-restock": "Bulk Restock: bigger packs",
    "stat-work": "your work's money", "stat-guests": "the guests' money", "stat-finds": "your finds' money",
    "stat-reviews": "the reviews", "stat-reputation": "reputation",
    "furn-bistro": "a bistro table", "furn-square": "a square table", "furn-plant": "a plant", "furn-banquette": "a wall booth",
    "furn-counter": "a window counter", "furn-lounge": "armchairs", "furn-communal": "a communal table", "furn-rug": "a rug",
    "furn-plantstand": "a plant stand", "furn-lamp": "a floor lamp", "furn-bookshelf": "a bookshelf",
}


def kind_says(stem):
    base = stem[:-4] if stem.endswith("-his") else stem
    says = PACKED_SAYS.get(base, base)
    return says + (" (on his paper, his rim)" if stem.endswith("-his") else "")


# ---------------------------------------------------------------- facts from the files

def sha1(path):
    with open(path, "rb") as f:
        return hashlib.sha1(f.read()).hexdigest()


def meta_mark(path):
    """The bake's placeholder fingerprint from the file's .meta (userData: placeholder sha1=...), or None (no meta here)."""
    meta = path + ".meta"
    if not os.path.isfile(meta):
        return None
    text = open(meta, encoding="utf-8", errors="replace").read()
    m = re.search(r"userData:\s*'?placeholder sha1=([0-9a-f]{40})", text)
    return m.group(1) if m else ""


def files_on_disk():
    found = {}
    if os.path.isdir(ICONS):
        for family in sorted(os.listdir(ICONS)):
            d = os.path.join(ICONS, family)
            if not os.path.isdir(d):
                continue
            for f in sorted(os.listdir(d)):
                if f.lower().endswith(".png"):
                    found[f[:-4]] = os.path.join(d, f)
    return found


def rows():
    """Every row: (family, name, where, on screen, png size, colour, says, status, path or None)."""
    on_disk = files_on_disk()
    sheet = json.load(open(SHEET_JSON, encoding="utf-8")) if os.path.isfile(SHEET_JSON) else {"icons": []}
    out = []
    for e in sheet["icons"]:
        rel = e.get("file", "")
        if not rel:
            continue
        stem = os.path.basename(rel)[:-4]
        family = rel.split("/")[0]
        path = on_disk.get(stem)
        where, size = PACKED_ROWS[family]
        if family == "app" and stem.startswith("app-franchise-cafe"):
            where, size = ("the Franchise app's picture (RecapPhone)", lambda w, h: "150 x 150")
        if stem in ("app-today", "app-settings"):
            where = "the pause phone's bar: its tile (RecapPhone)"
        if family == "glyph":
            says = glyph_says(stem)
        elif family == "kind":
            says = kind_says(stem)
        else:
            says = PACKED_SAYS.get(stem, stem)
        if path:
            with Image.open(path) as im:
                png = "%d x %d" % im.size
            status = "placeholder" if sha1(path) == e.get("drawn") else "HIS"
        else:
            png, status = "%d x %d" % (e["w"], e["h"]), "missing (run draw_button_icons.py)"
        cell = f"; its cell on the sheet {e['w']} x {e['h']}" if family == "drink" else ""
        out.append((family, stem, where, size(e["w"], e["h"]), png + cell, COLOURED, says, status, path))
    for stem, (where, size, colour, says) in DRAWN.items():
        path = on_disk.get(stem)
        out.append((stem.split("-")[0], stem, where, size, png_of(path), colour, says, drawn_status(path), path))
    for key, title in PHOTO_SUBJECTS.items():
        stem = "photo-" + key
        path = on_disk.get(stem)
        where = (f"the notebook's picture of {title} (the night's page 100 px, the phone's Notes 36 to 40 px), "
                 "only while the subject has no photo in UI/NotePhotos")
        out.append(("photo", stem, where, "36 to 100 px", png_of(path) if path else "128 x 128", COLOURED, title,
                    drawn_status(path, photo=True), path))
    for stem, says in TOOLS.items():
        path = on_disk.get(stem)
        out.append(("tool", stem, "the bench's step cards: the step's tool or part (BenchCards)", "32 to 50 px",
                    png_of(path), COLOURED, says, (TOOL_STATUS.get(stem, "placeholder (the Blender lead's render)")) if path else "missing", path))
    known = {r[1] for r in out}
    for stem, path in on_disk.items():   # a file nobody described yet: listed all the same (the Icons check wants a row)
        if stem not in known:
            out.append((stem.split("-")[0], stem, "(not described yet)", "", png_of(path), "", "", "his? (no row in art_placeholders.py)", path))
    order = {f: i for i, f in enumerate(FAMILIES)}
    return sorted(out, key=lambda r: (order.get(r[0], 99), r[1]))


def png_of(path):
    if not path:
        return "(made by Icons 1)"
    with Image.open(path) as im:
        return "%d x %d" % im.size


def drawn_status(path, photo=False):
    if not path:
        return ("drawn in code; baked by Icons 1 only if the subject has no photo" if photo
                else "drawn in code until Icons 1 bakes it (then: placeholder)")
    mark = meta_mark(path)
    if mark is None:
        return "placeholder (the bake's)"
    return "placeholder" if mark and mark == sha1(path) else "HIS"


# ---------------------------------------------------------------- the list

WORKFLOW = """# Art placeholders: every picture you can redraw

Every icon and small picture the game shows is a PNG file in **one folder**, `Assets/Art/Resources/Icons/<family>/`, named by
what it is (`drink-latte.png`, `app-notes.png`, `hud-tip-jar-front.png`). Each one below is a placeholder: the game's own
drawing, saved as a file so you can draw over it. Your call 7 on 7 Nov ("icons as PNG files, one folder, one registry, a list for
my art pass"). The contact sheet, every picture with its name under it: `Docs/Studio/art-placeholders-sheet.png`.

## How to replace a picture

1. Find it below or on the contact sheet. Its row says where it shows, how big it is on screen, and what it must say at a glance.
2. Draw yours and **save it over the file**: the same name, a PNG with transparency, in the same folder.
   - **Any size, the same proportions.** The game draws it at the same size on screen; a picture drawn at twice the size is just
     sharper. (The six drinks are 512 x 512 already: your format.)
   - **"Tinted by the game"**: draw it white (shades of grey are fine): the game colours it (brass, gold, the hour's light, a
     customer's colour). **"Coloured in the file"**: your colours are used as they are.
3. In Unity: **Fixit Fidget › Art › Icons 2 - After replacing a picture: pack the sheet and check**. It packs the pictures that
   show inside words (the families glyph, drink, note, kind, furn, item, app, pack, upg, stat) into their sheet, then checks the
   folder. Its last line says `[Icons] All N checks passed.`
4. Press Play. That's it.

- **Nothing overwrites your file.** The bake (Art › Icons 1) and `Tools/UI/draw_button_icons.py` only write over their own
  placeholders; a file that isn't theirs any more is yours, and they say "kept". (Exception: re-rendering the bench's tool icons
  with `Tools/Blender/render_bench_icons.py` writes over `tool-*.png`: keep a copy of yours.)
- **To get a placeholder back**: delete your file, then run Art › Icons 1 (a drawn picture) or `python3 Tools/UI/draw_button_icons.py`
  and Art › Icons 2 (a picture inside words).
- **The notebook's people and places** are photos of the game's own models in `Assets/Data/Resources/UI/NotePhotos/` (the
  Notebook pictures 1 step made them; it never overwrites a picture it didn't make): draw over those there (table at the end).
- **Round 2's drinks machine** (the dial with six icon notches) takes its six pictures from `drink/drink-*.png` at 512: those six
  files are the drinks' source of truth from now on (the sheet's 128 px cells are made from them).

The status column says `placeholder` (the game's own drawing) or `HIS` (yours). It is worked out when this list is made
(`python3 -I Tools/UI/art_placeholders.py`); the Icons check's report (Fixit Fidget › Checks › Icons) says it live.
"""

STAYS = """## Pictures that stay drawn in code (and why)

These aren't flat pictures, or can't be one file without changing how they look this round:

| What | Where | Why it stays in code |
|---|---|---|
| the skin's rounded plate, soft shadow and circle | `UiSkin` | the primitives every panel is cut from (9-sliced, tinted): not pictures |
| the phone's plates, outline ring, focus ring and circle | `RecapPhone.MakeSprites` | the phone's skin, 9-sliced at its corner radius |
| a ring or a disc of any other size | `HudArt.Ring`, `HudArt.Disc` | primitives for any size (their four uses are files: the chain links, the money rings, the patience ring, the sun) |
| the HUD window's frame, gilt, glass shadow, reflections and stars | `HudSky` | drawn to the window's own box and tinted by the hour (Later, with the city) |
| the HUD window's city layers (about 15 a city) | `HudCity` | re-tinted by the hour, layer by layer (Later: tinted PNGs) |
| the sky's gradient | `HudGradient` | vertex colours that follow the clock: no picture |
| the money board | `HudMoney.BoardSprite` | drawn for each height it takes (Later: one 9-slice file) |
| the notebook's street maps | `NotePhotos.Map` | turned the way the overhead camera looks, tonight's street lit (a `map_<key>.png` in UI/NotePhotos already replaces one) |
| the fixed stamp's ink fleck | `FixedStamp.FleckSprite` | a soft dot |
| the pour ring and the hold ring | `BeverageStation.RingSprite` | a ring the pour and the hold fill; the machine is redone in Round 2 |
| Arrange's chevrons and hold ring | `ArrangeUI` | the strip's arrows and a hold fill: chrome, not pictures |
| Arrange's stand ring, planner's page and turn arrow | `ArrangeGhost` | textures of world quads with mipmaps (the planner's look), not sprites |
| the pad's cursor ring | `PadCursor` | drawn at the size the cursor asks |
| the start screen's vignette | `TitleMenuUI` | a full-screen falloff |
| the lit rooms' glow at night | `NightHomes` | a material's gradient |
| the till's display | `TillDisplay` | a drawing surface copied from the till's own picture |
| the screw hole | `Screw.DrawnHole` | already a file first (`Assets/Data/Resources/Bench/BT_ScrewHole.png`); this is its fallback |
| the grime, dust and fingerprints | `GrimeSpot`, `DeviceGrime` | Builder E's this round: PNG tiles under `Assets/Art/Grime/` (their lines below) |
| the support call's handset | `SupportCallIcon` | a vector mesh, not a texture: a dark disc and a handset tinted by the call's phase, waves only while ringing; as files it would be three Images with softer edges: a visible change (Later) |
| the guide pin's and the "You" pin's pointer | `UiPins.Pointer` | Builder A removes both pins this round, so it isn't baked |
"""

PHOTOS = """## The notebook's photos (in `Assets/Data/Resources/UI/NotePhotos/`, not in the icons' folder)

On his Mac the Notebook pictures 1 step photographed 12 of the 13 subjects from the game's own models (256 x 256, the night's
page at 100 px and the phone's Notes at 36 to 40 px, coloured in the file). Draw over any of them there, same name: the step
never overwrites a picture it didn't make. A subject with no photo shows its drawing, `photo/photo-<key>.png` above.

| File | Shows |
|---|---|
""" + "".join(f"| `{k}.png` (in UI/NotePhotos) | {t} |\n" for k, t in PHOTO_SUBJECTS.items() if k not in ("someone", "cones")) + """
## Other picture files in the project (not icons)

- `Assets/Art/UI/Furniture/furn_rug.png`, `furn_plantstand.png`, `furn_lamp.png`, `furn_bookshelf.png`: Round 4 F's décor pictures
  on the furniture assets (`FurnitureDefinition.picture`); the game shows the sheet's `furn-*.png` instead (Later: drop them).
- `Assets/Data/Resources/Bench/BT_ScrewHole.png`, `BT_GrimeDust.png`: the bench's decals (the screw hole; the dust), textures on
  the devices, not icons.
"""

OTHERS_DEFAULT = f"""## Other builders' pictures (this round)

{KEEP_START}
Lines the other builders send (D keeps this list). Their files live with their work, not in the icons' folder.

| File | Builder | Where it shows | On screen at 1080p | PNG | Colour | Must say | Status |
|---|---|---|---|---|---|---|---|
| `Assets/Art/Marks/marker-ring.png` | A | the floor marker's ring on the floor (Day 1's four moments, a new station's first use) | about 0.6 m across: from above and in first person | 256 x 256 | {TINTED} (gold) | go here | placeholder (A's; the line from A's report at merge) |
| the floor marker's column | A | the column of light over the ring | 1.3 m tall | a shader, no texture (`FloorMarker.shader`) | | | (A's report says if a texture comes) |
| `Assets/Art/Grime/*.png` (fingerprints x3, dust patches x2, grime x2, the fine dust, lint and grime-tint tiles) | E | on the devices on the bench, carried and in the close-up | | | | | placeholders (E's; the names and lines from E's report at merge) |
{KEEP_END}
"""


def table(family, family_rows):
    head = "| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |\n|---|---|---|---|---|---|---|---|\n"
    body = "".join(f"| `{r[1]}.png` | {r[0]} | {r[2]} | {r[3]} | {r[4]} | {r[5]} | {r[6]} | {r[7]} |\n" for r in family_rows)
    return head + body


FAMILY_TITLES = {
    "glyph": "glyph: the buttons (pads, keyboard, mouse), drawn inside words",
    "drink": "drink: the six drinks (512 x 512: the source of truth for Round 2's dial)",
    "note": "note: the chips before an errand's words", "kind": "kind: a fact's kind, the notebook's bullets",
    "furn": "furn: Arrange's furniture kinds", "item": "item: the tickets' repair devices and the clock",
    "app": "app: the phone's tiles, the Franchise pictures, the phone's own glyphs (app-glyph-*: drawn in code)",
    "pack": "pack: the Shop's packs", "upg": "upg: the Shop's upgrades", "stat": "stat: the money card's tiles",
    "hud": "hud: the HUD's pictures (drawn in code until Icons 1)", "bark": "bark: the badges over heads, her mark, the bubble's tail (drawn in code until Icons 1)",
    "mark": "mark: the sparks, the bench card's marks, the job tag, the stamp, the night's arrow, the lessons (drawn in code until Icons 1)",
    "photo": "photo: the notebook's drawings (drawn in code; a file only where a subject has no photo)",
    "tool": "tool: the bench's tool, part and cover icons (the Blender lead's renders)",
}


def write_doc(all_rows):
    kept = OTHERS_DEFAULT
    if os.path.isfile(DOC):
        text = open(DOC, encoding="utf-8").read()
        a, b = text.find(KEEP_START), text.find(KEEP_END)
        if a >= 0 and b > a:
            head = text.rfind("\n## ", 0, a)
            kept = (text[head + 1:b + len(KEEP_END)] if head >= 0 else OTHERS_DEFAULT.split("\n", 2)[0] + "\n\n" + text[a:b + len(KEEP_END)]) + "\n"
    counts = {}
    for r in all_rows:
        counts[r[0]] = counts.get(r[0], 0) + 1
    files = sum(1 for r in all_rows if r[8])
    parts = [WORKFLOW, "\n## The pictures, family by family\n\n",
             f"{len(all_rows)} pictures, {files} of them files in the folder now; by family: "
             + ", ".join(f"{f} {counts.get(f, 0)}" for f in FAMILIES) + ".\n"]
    for family in FAMILIES:
        fr = [r for r in all_rows if r[0] == family]
        if not fr:
            continue
        parts.append(f"\n### {FAMILY_TITLES.get(family, family)}\n\n")
        parts.append(table(family, fr))
    parts += ["\n", STAYS, "\n", kept, "\n", PHOTOS]
    os.makedirs(os.path.dirname(DOC), exist_ok=True)
    with open(DOC, "w", encoding="utf-8") as f:
        f.write("".join(parts))


# ---------------------------------------------------------------- the contact sheet

def font(size):
    try:
        return ImageFont.truetype(FONT, size)
    except OSError:
        return ImageFont.load_default()


def contact_sheet(all_rows):
    cell, label, cols, pad = 120, 30, 10, 14
    head_h = 34
    families = [f for f in FAMILIES if any(r[0] == f for r in all_rows)]
    height = pad
    for f in families:
        n = sum(1 for r in all_rows if r[0] == f)
        height += head_h + ((n + cols - 1) // cols) * (cell + label + 8) + pad
    width = pad * 2 + cols * (cell + 8)
    sheet = Image.new("RGB", (width, height), (0xf7, 0xf3, 0xee))
    d = ImageDraw.Draw(sheet)
    title, small = font(22), font(12)
    y = pad
    for f in families:
        fr = [r for r in all_rows if r[0] == f]
        d.text((pad, y + 4), FAMILY_TITLES.get(f, f), fill=(0x1f, 0x1b, 0x17), font=title)
        y += head_h
        for i, r in enumerate(fr):
            cx, cy = pad + (i % cols) * (cell + 8), y + (i // cols) * (cell + label + 8)
            dark = r[5] == TINTED
            d.rounded_rectangle([cx, cy, cx + cell, cy + cell], radius=10, fill=(0x3a, 0x33, 0x2d) if dark else (0xff, 0xff, 0xff),
                                outline=(0xd6, 0xcf, 0xc5))
            if r[8]:
                with Image.open(r[8]) as im:
                    im = im.convert("RGBA")
                    k = min((cell - 16) / im.width, (cell - 16) / im.height)
                    if k < 1 or im.width < 24:   # small ones are shown bigger, crisp
                        im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))),
                                       Image.LANCZOS if k < 1 else Image.NEAREST)
                    sheet.paste(im, (cx + (cell - im.width) // 2, cy + (cell - im.height) // 2), im)
            else:
                for t in range(0, cell, 10):
                    d.line([(cx + t, cy + 6), (cx + min(t + 5, cell), cy + 6)], fill=(0xb0, 0xa8, 0x9e))
                d.text((cx + 10, cy + cell // 2 - 14), "baked on the Mac\n(Art › Icons 1)", fill=(0xd6, 0xcf, 0xc5) if dark else (0x8a, 0x80, 0x76), font=small)
            name = r[1]
            while d.textlength(name, font=small) > cell + 6 and len(name) > 4:
                name = name[:-2]
            if name != r[1]:
                name = name[:-1] + "…"
            d.text((cx, cy + cell + 4), name, fill=(0x1f, 0x1b, 0x17), font=small)
        y += ((len(fr) + cols - 1) // cols) * (cell + label + 8) + pad
    sheet.save(SHEET_PNG, optimize=True)
    return sheet.size


def main():
    all_rows = rows()
    write_doc(all_rows)
    size = contact_sheet(all_rows)
    files = sum(1 for r in all_rows if r[8])
    print(f"Wrote {os.path.relpath(DOC, REPO)} ({len(all_rows)} rows, {files} files in the folder) and "
          f"{os.path.relpath(SHEET_PNG, REPO)} ({size[0]} x {size[1]}).")


if __name__ == "__main__":
    main()
