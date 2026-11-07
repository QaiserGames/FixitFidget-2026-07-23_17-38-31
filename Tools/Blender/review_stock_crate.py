"""
Review renders of the crate's two things (stock_crate.py, 7 Nov 2026, Round 3 item a3): the sleeve of 20 cups and the 1 kg bag of
beans, each alone, together as C might put them in Ace's hand (the bag standing, the sleeve beside it along the hand's z), and
beside what they replace (the three code-made boxes, StockCrate.Make's sizes) and what they belong with (one of the cafe's cups as
Ace serves it, the retail shelf's 12 oz bag). Cycles, CPU.

With bpy:  python Tools/Blender/review_stock_crate.py [-- <output folder>]
Default output: Tools/Blender/out/stock-crate/ (not kept in git). REVIEW_SAMPLES (default 32) sets the samples.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import fixit_blender as fb  # noqa: E402
import stock_crate as sc  # noqa: E402

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
out = args[0] if args else os.path.join(HERE, 'out', 'stock-crate')
os.makedirs(out, exist_ok=True)
SAMPLES = int(os.environ.get('REVIEW_SAMPLES', '32'))


def slab(name, x0, x1, y0, y1, z0, z1, hexstr, rough=.7):
    p = fb.Prop(name, floor=False)
    p.add(name, fb.zbox(x0, x1, y0, y1, z0, z1), fb.material('Review ' + name, hexstr, rough=rough))
    return p.finish()


def old_crate(at):
    """StockCrate.Make's three boxes (Unity sizes, x across, y up, z deep), in the back shelf's dark wood and white."""
    x, y = at
    slab('Old crate', x - .12, x + .12, y - .085, y + .085, 0, .14, '#4A3422')
    slab('Old cup sleeves', x - .085, x - .015, y - .035, y + .035, .13, .19, '#F2EFE8')
    slab('Old bean bag', x + .015, x + .105, y - .05, y + .05, .135, .185, '#4A3422')


def cafe_cup(at):
    """The cafe's paper cup, as DrinkLiquidVisual builds it (outer wall only), standing: the cups in the sleeve are these."""
    p = fb.Prop('Cafe cup', floor=True)
    rings = [(0.0, .030), (.109, .042), (.112, .0425), (.112, .0385), (.108, .0375), (.010, .028)]
    p.add('cup', fb.loft([(0, 0, z, r, r) for z, r in rings], sides=24), sc.M('SC_CupPaper'))
    ob = p.finish()
    ob.location = (at[0], at[1], 0)
    return ob


def shoot(name, location, target, lens, res=(1200, 800)):
    cam = fb.camera('Cam ' + name, location, target, lens=lens)
    return fb.render(os.path.join(out, name + '.png'), cam, res=res, samples=SAMPLES)


if __name__ == '__main__':
    fb.clear_scene()
    fb.studio()
    built = {r['object'].name: r for r in sc.build_all()}
    sleeve, bag = built['StockCrate_Sleeve']['object'], built['StockCrate_Bag']['object']
    slab('Shelf top', -1.2, 1.2, -.8, .8, -.02, 0, '#6F4B30')
    files = []
    # 1  each alone, 3/4 from the front
    bag.location = (0, 0, 0)
    sleeve.location = (0, 0, 0)
    sleeve.hide_render = True
    files.append(shoot('crate-1-bag', fb.look_from((0, 0, .15), .85, 18, 28), (0, 0, .145), 50, res=(900, 1000)))
    bag.hide_render, sleeve.hide_render = True, False
    files.append(shoot('crate-2-sleeve', fb.look_from((0, 0, .04), .75, 24, 22), (0, 0, .04), 50, res=(1200, 700)))
    # 3  together as they might ride in Ace's hand (C's call): the bag standing, label out; the sleeve beside it front to back
    bag.hide_render = False
    bag.location = (.085, 0, 0)
    sleeve.location = (-.05, 0, 0)
    sleeve.rotation_euler = (0, 0, math.radians(90))
    files.append(shoot('crate-3-together', fb.look_from((.02, 0, .12), 1.0, 30, 30), (.02, 0, .11), 45))
    # 4  beside what they replace and what they belong with: the old boxes, a cafe cup, the retail shelf's 12 oz bag
    old_crate((-.55, 0))
    cafe_cup((.40, .05))
    try:
        import cafe_props   # the retail shelf's own 12 oz bag (its printed label is a texture on his Mac: plain cream here)
        retail = cafe_props.bean_bag().finish()
        retail.location = (.58, 0, 0)
    except Exception as e:   # the reference is only for size: a plain block of its size will do
        print('the 12 oz bag could not be built (%s): its size instead' % e)
        slab('12 oz bag (its size)', .524, .636, -.036, .036, 0, .212, '#B08A5E', rough=.85)
    files.append(shoot('crate-4-beside-the-old-boxes', fb.look_from((-.05, 0, .12), 2.0, 22, 18), (-.05, 0, .11), 45, res=(1600, 800)))
    print('renders:\n  ' + '\n  '.join(files))
    print(sheet(out))


def sheet(folder):
    """The four on one page with a line under each, wrapped to its picture (Pillow), for the report."""
    from PIL import Image, ImageDraw, ImageFont
    font = next((f for f in ('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', '/usr/share/fonts/dejavu/DejaVuSans.ttf') if os.path.exists(f)), None)
    big = ImageFont.truetype(font, 34) if font else ImageFont.load_default()
    small = ImageFont.truetype(font, 24) if font else ImageFont.load_default()
    top = [('crate-1-bag', "A 1 kg bag of the cafe's beans: its kraft, valve and tin tie; a bean on the label, no words"),
           ('crate-2-sleeve', "A sleeve of 20 of the cafe's own paper cups, nested 12 mm apart, a kraft band"),
           ('crate-3-together', 'As they might ride in his hand (C places them)')]
    bottom = ('crate-4-beside-the-old-boxes', "Left: the three code-made boxes they replace. Middle: the sleeve and the bag. "
                                              "Right: the cafe's cup and its 12 oz retail bag (the same family).")
    pad, h1, line = 24, 520, 30
    scratch = ImageDraw.Draw(Image.new('RGB', (8, 8)))

    def wrap(text, width):
        lines, now = [], ''
        for word in text.split():
            trial = (now + ' ' + word).strip()
            if now and scratch.textlength(trial, font=small) > width:
                lines.append(now)
                now = word
            else:
                now = trial
        return lines + ([now] if now else [])

    row = [Image.open(os.path.join(folder, n + '.png')).convert('RGB') for n, _ in top]
    row = [im.resize((int(im.width * h1 / im.height), h1)) for im in row]
    caps = [wrap(cap, im.width) for im, (_, cap) in zip(row, top)]
    wide = Image.open(os.path.join(folder, bottom[0] + '.png')).convert('RGB')
    width = sum(im.width for im in row) + pad * (len(row) + 1)
    wide = wide.resize((width - 2 * pad, int(wide.height * (width - 2 * pad) / wide.width)))
    under = wrap(bottom[1], wide.width)
    row_caps = 12 + line * max(len(c) for c in caps) + 24
    page = Image.new('RGB', (width, 80 + h1 + row_caps + wide.height + 18 + line * len(under) + 24), (247, 239, 230))
    d = ImageDraw.Draw(page)
    d.text((pad, 22), "The Crate's Two Things: a Sleeve of Cups and a Bag of Beans", fill=(31, 27, 23), font=big)
    x = pad
    for im, lines in zip(row, caps):
        page.paste(im, (x, 80))
        for i, text in enumerate(lines):
            d.text((x, 80 + h1 + 12 + i * line), text, fill=(31, 27, 23), font=small)
        x += im.width + pad
    y = 80 + h1 + row_caps
    page.paste(wide, (pad, y))
    for i, text in enumerate(under):
        d.text((pad, y + wide.height + 18 + i * line), text, fill=(31, 27, 23), font=small)
    path = os.path.join(folder, 'crate-sheet.png')
    page.save(path)
    return path


def only_the_comparison(folder):
    """Just picture 4 again (after a change to the reference pieces), without the others."""
    global out
    out = folder
    fb.clear_scene()
    fb.studio()
    built = {r['object'].name: r for r in sc.build_all()}
    sleeve, bag = built['StockCrate_Sleeve']['object'], built['StockCrate_Bag']['object']
    slab('Shelf top', -1.2, 1.2, -.8, .8, -.02, 0, '#6F4B30')
    bag.location = (.085, 0, 0)
    sleeve.location = (-.05, 0, 0)
    sleeve.rotation_euler = (0, 0, math.radians(90))
    old_crate((-.55, 0))
    cafe_cup((.40, .05))
    import cafe_props
    retail = cafe_props.bean_bag().finish()
    retail.location = (.58, 0, 0)
    return shoot('crate-4-beside-the-old-boxes', fb.look_from((-.05, 0, .12), 2.0, 22, 18), (-.05, 0, .11), 45, res=(1600, 800))
