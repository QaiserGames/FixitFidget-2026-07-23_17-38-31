"""
Review renders of Grace's breakfast bar (grace_breakfast_bar.py, 7 Nov 2026, Round 3 item 3.3), before and after, in her front
room as the house was built (mockup_v2.py's ground floor: the shell, the stairs, her furniture where plan_v2.py's AS_BUILT puts
it, a stand-in for Grace in her armchair). Cycles, CPU. Each picture is the 9 Oct island (left) and the bar (right), from:

  1  the piece alone, from the side he walks in on;
  2  his eye as he came in crouched in first person (Night 2: "the moment I walk in and I'm crouching still"): 0.92 m up in
     her entry, looking into the front room;
  3  the overhead camera, as the night's view looks in from the street (the street and south walls cut away, as in the game);
  4  her eye at the kettle (1.65 m), looking at a crouched Ace (his 1.0 m capsule) behind the bar by her front window: the
     cover still hides him.

With bpy:  python Tools/Blender/review_grace_breakfast_bar.py [-- <output folder>]
Headless:  blender -b --python Tools/Blender/review_grace_breakfast_bar.py [-- <output folder>]
Default output: Tools/Blender/out/grace-breakfast-bar/ (not kept in git). REVIEW_SAMPLES (default 32) sets the samples.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import fixit_blender as fb  # noqa: E402
import grace_breakfast_bar as gb  # noqa: E402
import grace_cover as gc  # noqa: E402
import mockup_v2 as mv  # noqa: E402
import plan_v2 as P  # noqa: E402

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
out = args[0] if args else os.path.join(HERE, 'out', 'grace-breakfast-bar')
os.makedirs(out, exist_ok=True)
SAMPLES = int(os.environ.get('REVIEW_SAMPLES', '32'))
RES = (1280, 760)

BAR_AT = (3.00, 2.785, 0.0, 0.0)            # plan X, Y, z, turn: GraceCoverSteps' BarX, BarY, BarTurn
BEHIND_THE_BAR = (2.30, 3.50)               # where Ace crouches (GraceCoverSteps, GraceAtHomeCheck)
KETTLE_EYE = (3.40, 1.05, 1.65)             # her eye at the kettle (GraceCoverSteps)
ENTRY = (1.11, 3.35)                        # "in the entry" (GraceHouseMap), where he stood as he came in


def capsule(name, X, Y, radius=.385, height=1.0, hexstr='#D98A5A'):
    """Ace's capsule, crouched (1.0 m), standing on her floor at plan (X, Y)."""
    p = fb.Prop(name, floor=False)
    straight = height - 2 * radius
    m = fb.material('Review Ace', hexstr, rough=.6)
    p.add('body', fb.cylinder((0, 0, radius + straight / 2), radius, straight, sides=20), m)
    p.add('top', fb.ellipsoid((0, 0, radius + straight), (radius, radius, radius), u=20, v=10), m)
    p.add('bottom', fb.ellipsoid((0, 0, radius), (radius, radius, radius), u=20, v=10), m)
    ob = p.finish()
    ob.location = (X, -Y, 0)
    return ob


def room():
    """Her ground floor with the street and south walls cut, her furniture where it was built, Grace in her chair."""
    mv.build({'street', 'south'}, show_first=False, people=True, people_ground=True)
    for name, (X, Y, z, turn) in P.AS_BUILT['ground'].items():
        ob = bpy.data.objects.get(name)
        if ob is not None:
            mv.place(ob, X, Y, z, turn)
    fb.studio(strength=1.0)


def pieces():
    """The 9 Oct island and the bar, both at the bar's place (one shown at a time)."""
    old = gc.kitchen_island().finish()
    old.name = 'Old island (9 Oct)'
    new = gb.breakfast_bar().finish()
    new.name = 'Breakfast bar (7 Nov)'
    for ob in (old, new):
        mv.place(ob, *BAR_AT)
    return old, new


def shoot(name, location, target, lens):
    cam = fb.camera('Cam ' + name, location, target, lens=lens)
    return fb.render(os.path.join(out, name + '.png'), cam, res=RES, samples=SAMPLES)


def pair(old, new, name, location, target, lens):
    """The same frame twice: the old island, then the bar."""
    files = []
    for ob, tag in ((old, 'before'), (new, 'after')):
        old.hide_render = ob is not old
        new.hide_render = ob is not new
        files.append(shoot('%s-%s' % (name, tag), location, target, lens))
    return files


def side_by_side(left, right, path, title, captions):
    """Two renders side by side with a title and a caption under each (Pillow), for the report."""
    from PIL import Image, ImageDraw, ImageFont
    a, b = Image.open(left).convert('RGB'), Image.open(right).convert('RGB')
    w, h = a.size
    pad, head, foot = 24, 76, 64
    sheet = Image.new('RGB', (2 * w + 3 * pad, h + head + foot + pad), (247, 239, 230))
    font = None
    for f in ('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', '/usr/share/fonts/dejavu/DejaVuSans.ttf'):
        if os.path.exists(f):
            font = f
            break
    big = ImageFont.truetype(font, 34) if font else ImageFont.load_default()
    small = ImageFont.truetype(font, 26) if font else ImageFont.load_default()
    d = ImageDraw.Draw(sheet)
    d.text((pad, 20), title, fill=(31, 27, 23), font=big)
    for i, (img, cap) in enumerate(((a, captions[0]), (b, captions[1]))):
        x = pad + i * (w + pad)
        sheet.paste(img, (x, head))
        d.text((x, head + h + 16), cap, fill=(31, 27, 23), font=small)
    sheet.save(path)
    return path


if __name__ == '__main__':
    # 1  the piece alone, from the street side (where he walks in) and from her kitchen
    fb.clear_scene()
    fb.studio()
    old, new = pieces()
    for ob in (old, new):
        ob.location = (0, 0, 0)
    floor = fb.Prop('Floor', floor=False)
    floor.add('floor', fb.zbox(-3, 3, -3, 3, -.02, 0), fb.material('Review floor', '#9A7652', .7))
    floor.finish()
    pair(old, new, 'bar-1-alone-street-side', fb.look_from((0, 0, .6), 3.1, 16, 32), (0, 0, .62), 40)
    pair(old, new, 'bar-1-alone-kitchen-side', fb.look_from((0, 0, .6), 3.1, 20, 205), (0, 0, .62), 40)

    # 2-4  in her front room
    fb.clear_scene()
    room()
    old, new = pieces()
    ace = capsule('Ace crouched (behind the bar)', *BEHIND_THE_BAR)
    ace.hide_render = True
    # 2  his crouched first-person eye in her entry, looking into the front room (about a 60 degree vertical view)
    pair(old, new, 'bar-2-from-the-entry-crouched', (ENTRY[0], -ENTRY[1], 0.92), (3.9, -2.85, 0.80), 20)
    # 3  the overhead view, from the street side as the night's camera looks in (azimuth -38: the front, a little south)
    target = (3.2, -2.6, 0.55)
    pair(old, new, 'bar-3-overhead', fb.look_from(target, 8.5, 50, -38), target, 32)
    # 4  her eye at the kettle, Ace crouched behind the bar by her front window
    ace.hide_render = False
    pair(old, new, 'bar-4-from-her-kettle-ace-crouched-behind', (KETTLE_EYE[0], -KETTLE_EYE[1], KETTLE_EYE[2]),
         (BEHIND_THE_BAR[0], -BEHIND_THE_BAR[1], 0.6), 30)

    compose(out)


SHEETS = (
    ('bar-1-alone-street-side', "Grace's Breakfast Bar, From the Side He Walks In On",
     ('Before: the 9 Oct island, its doors and drawers toward him', 'After: an overhang over two stools, her mugs and fruit')),
    ('bar-1-alone-kitchen-side', 'From Her Kitchen: the Doors and Drawers Are on This Side Now',
     ('Before: a towel rail on a blank back', 'After: her cupboards, where she would open them')),
    ('bar-2-from-the-entry-crouched', 'His Eye, Crouched in Her Entry (0.92 m), as on Night 2',
     ('Before: "a cabinet or a dresser... right on the sofa"', 'After: a breakfast bar, stools tucked under it')),
    ('bar-3-overhead', 'The Overhead View, Looking in From the Street',
     ('Before', 'After: the stools, the mugs and the fruit face the camera')),
    ('bar-4-from-her-kettle-ace-crouched-behind', 'Her Eye at the Kettle (1.65 m), Ace Crouched Behind the Bar',
     ('Before: his head (0.80 m) and chest (0.55 m) out of her sight; his capsule\'s top shows',
      'After: the same; the worktop reaches 3.5 cm further his way, so less of it shows')),
)


def compose(folder):
    made = [side_by_side(os.path.join(folder, name + '-before.png'), os.path.join(folder, name + '-after.png'),
                         os.path.join(folder, name + '.png'), title, captions) for name, title, captions in SHEETS]
    print('review sheets:\n  ' + '\n  '.join(made))
    return made
