"""
Review renders of the drinks machine's buttons and the names under them (drink_buttons.py v2, 2 Nov 2026; v1 26 Oct) on the
real machine (Assets/Art/Models/BeverageDispenserV2.fbx, read as it is), lit like the café (warm from the front-left windows,
the warm strip under the shelf above, a soft cream fill), at 1920 x 1080 so a button and a word are as many pixels here as
in the game. The words are Blender text in Baloo 2 Bold standing in for the TextMesh Pro words the Unity step puts on the
rail (same letters, same place, same tilt; unlit ink, as TextMesh Pro draws them; the baseline where TextMesh Pro's Center
puts it with the UI font's line box).

  python3 Tools/Blender/review_drink_buttons.py [-- <out folder> <machine fbx> <views, e.g. 1234>]

The machine's FBX isn't in the repository (a licensed asset): pass its path (a reference copy of the project). Before the
renders it checks the rail against the machine's spouts and nozzle collars as Buttons 2 does, and prints it.

Writes:  1-close-up-at-the-machine.png     the game's close-up pose (BeverageStationSetup: 1.05 m back, 0.657 m up, pitched
                                           23.5 degrees down, 58 degrees tall), Espresso pressed and pouring
         2-first-person-at-the-stand-point.png   Ace's walking first person (CmWalkingFirstPerson, 65 degrees tall) at the
                                           drink stand point, 0.95 m back, looking at the machine's working face
         3-the-six-caps.png                the six caps straight on, close
         4-caps-and-tickets.png            the six caps over the six ticket icons (the sheet's drink_*, at 128 px and at the
                                           ticket's 44 px), each drink's word under its cap: the side-by-side review
         5a-cafe-morning-plain-paper.png   (view 5, 2 Nov 2026, fix round 3) the close-up in the café's morning light as his
         5b-cafe-morning-the-unlit-strip.png  Mac photographed it (the room's light set so the plain strip comes out #7E828B,
                                           as it did there), the strip as plain paper and as built (an unlit cream)
         words.txt                         the rail against the spouts; each word's em in pixels at 1080p (its letters, and
                                           TextMesh Pro's size, which the labs measure), its width and its contrast on the
                                           rail, in views 1, 2 and 5
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402
from bpy_extras.object_utils import world_to_camera_view  # noqa: E402
import fixit_blender as fb  # noqa: E402
import drink_buttons as db  # noqa: E402
import drink_pictures as dp  # noqa: E402

args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
out = args[0] if len(args) > 0 else os.path.join(HERE, 'out', 'drink-buttons-v2')
machine = args[1] if len(args) > 1 else os.path.join(REPO, 'Assets', 'Art', 'Models', 'BeverageDispenserV2.fbx')
views = args[2] if len(args) > 2 else '1234'      # two CPUs here: a 1920 x 1080 view is a minute or two
PRESSED = 'Espresso'
FONT = os.path.join(REPO, 'Assets', 'Fonts', 'Baloo2', 'Baloo2-Bold.ttf')
SHEET = os.path.join(REPO, 'Assets', 'Data', 'Resources', 'UI', 'ButtonIcons')
TICKET_ICON = 44                                    # JobTicket.IconSize (2 Nov 2026)
# TextMesh Pro's Center alignment puts the baseline this many ems (as drawn) under the line's middle: the UI font's line box
# (LiberationSans', in TMP's size: drink_buttons.UI_ASCENT / UI_DESCENT) at its face scale. 2 Nov 2026 (fix round 2): it was
# Baloo 2's own line metrics (0.277 em), which the UI font asset doesn't use: the words sat 0.9 mm higher than Unity puts them.
CENTRE_DROP = (db.UI_ASCENT + db.UI_DESCENT) / 2.0 / db.UI_FACE_SCALE
# Each word's width in ems as drawn (Baloo 2 Bold's advances): TextMesh Pro's box is this wide
WIDTH_EM = {'Coffee': 3.05, 'Tea': 1.56, 'Cocoa': 2.72, 'Espresso': 4.08, 'Americano': 4.85, 'Latte': 2.35}

# BeverageStationSetup.AssignModelMaterials' palette (its Color values, shown as sRGB) with its metal and smoothness
MACHINE = {
    'BF_Enamel': ('#13302d', 0.22, 0.56), 'BF_Cream': ('#decc9e', 0.05, 0.56), 'BF_Steel': ('#617070', 0.72, 0.65),
    'BF_Chrome': ('#abbab8', 0.87, 0.8), 'BF_Shadow': ('#050909', 0.05, 0.56), 'BF_Paper': ('#f2e8cc', 0.05, 0.3),
}
MACHINE.update({name: (hexstr, 0.05, 0.56) for name, hexstr in db.BF_MATERIALS.items()})

fb.clear_scene()
os.makedirs(out, exist_ok=True)
bpy.ops.import_scene.fbx(filepath=machine)
for ob in list(bpy.data.objects):
    if ob.type != 'MESH':
        continue
    if ob.name.endswith('ceramic paddle') or ob.name.endswith('finger grip'):
        ob.hide_render = True          # retired by the Unity step
        continue
    for slot in ob.material_slots:
        if slot.material is None:
            continue
        name = slot.material.name.split('.')[0]
        hexstr, metal, smooth = MACHINE.get(name, MACHINE['BF_Enamel'])
        slot.material = fb.material(name, hexstr, rough=1.0 - smooth, metal=metal)

results = db.build_all()
for i, name in enumerate(db.DRINKS):
    cap = bpy.data.objects[db.PREFIX + 'Cap_' + name]
    x, y, z = db.machine_place(i)
    cap.location = (x, y + (db.PRESS if name == PRESSED else 0.0), z)


def world_box(ob):
    """An object's box in the machine's frame (its own box's eight corners carried out), as Buttons 2's InRoot takes it."""
    cs = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    return (Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))),
            Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs))))


def boxes_overlap(a, b):
    return all(a[0][k] < b[1][k] and a[1][k] > b[0][k] for k in range(3))


# Buttons 2's rail check, here first (2 Nov 2026, fix round 2: on his Mac it compared the rail with a nozzle collar 45 mm
# under it): the rail meets no spout and no collar; the spouts at the rail's height, and how far forward they reach.
rail_box = world_box(bpy.data.objects[db.PREFIX + 'NameRail'])
spouts = [o for o in bpy.data.objects if o.type == 'MESH' and (o.name.endswith('bent dispense spout') or o.name.endswith('nozzle collar'))]
spout_boxes = [(o.name, world_box(o)) for o in spouts]
meets = [n for n, bx in spout_boxes if boxes_overlap(bx, rail_box)]
at_height = [bx for n, bx in spout_boxes if bx[1].z > rail_box[0].z and bx[0].z < rail_box[1].z]
collar_tops = max((bx[1].z for n, bx in spout_boxes if n.endswith('nozzle collar')), default=0.0)
checks = ['The rail against the machine (BeverageDispenserV2.fbx), as Buttons 2 checks it:',
          '  %d spouts and collars found; the rail meets %s' % (len(spout_boxes), ', '.join(meets) if meets else 'none of them'),
          '  its back %.1f mm in front of the middle; the %d spouts at its height reach %.1f mm (%.1f mm clear)' % (
              -rail_box[1].y * 1000, len(at_height), -min(bx[0].y for bx in at_height) * 1000 if at_height else 0.0,
              (min(bx[0].y for bx in at_height) - rail_box[1].y) * 1000 if at_height else 0.0),
          '  its bottom %.0f mm up, the collars\' tops %.0f mm (%.0f mm over them)' % (
              rail_box[0].z * 1000, collar_tops * 1000, (rail_box[0].z - collar_tops) * 1000)]
print('\n'.join(checks))

# The words, where the Unity step puts them: on the rail's face, centred under each cap, the baseline CENTRE_DROP em under
# the face's middle (TextMesh Pro's Center alignment with the UI font's line box), unlit ink.
face = db.rail_face()
(fy, fz), tilt = face['mid'], face['tilt']
normal = Vector((0.0, -math.cos(math.radians(tilt)), math.sin(math.radians(tilt))))      # toward the eye
up = Vector((0.0, math.sin(math.radians(tilt)), math.cos(math.radians(tilt))))          # up the face
ink = bpy.data.materials.new('Review_WordInk')
ink.use_nodes = True
nodes = ink.node_tree.nodes
for n in list(nodes):
    nodes.remove(n)
emit = nodes.new('ShaderNodeEmission')
emit.inputs['Color'].default_value = (*fb.rgb(dp.PALETTE['Ink'][0]), 1.0)
emit.inputs['Strength'].default_value = 1.0
outn = nodes.new('ShaderNodeOutputMaterial')
ink.node_tree.links.new(emit.outputs['Emission'], outn.inputs['Surface'])
font = bpy.data.fonts.load(FONT)
words = []
for i, name in enumerate(db.DRINKS):
    word = dp.DRINKS[dp.KIND_OF_PADDLE[name]]['word']
    cu = bpy.data.curves.new('Word_' + name, 'FONT')
    cu.body = word
    cu.font = font
    cu.size = db.WORD_EM
    cu.align_x = 'CENTER'
    cu.align_y = 'BOTTOM_BASELINE'
    ob = bpy.data.objects.new('Word_' + name, cu)
    bpy.context.scene.collection.objects.link(ob)
    base = Vector((db.machine_place(i)[0], fy, fz)) + normal * db.WORD_LIFT - up * (CENTRE_DROP * db.WORD_EM)
    ob.location = base
    ob.rotation_euler = (math.radians(90.0 - tilt), 0.0, 0.0)
    ob.data.materials.append(ink)
    words.append((name, word, ob, base))

# the counter and the tiled wall, for the light to bounce off (the café's white counter, its cream tiles)
counter = bpy.data.objects.new('Counter', bpy.data.meshes.new('Counter'))
bm = fb.zbox(-1.2, 1.2, -1.4, 0.5, -0.03, 0.0)
bm.to_mesh(counter.data)
bm.free()
counter.data.materials.append(fb.material('Review_Counter', '#efede8', rough=0.35))
bpy.context.scene.collection.objects.link(counter)
wall = bpy.data.objects.new('Wall', bpy.data.meshes.new('Wall'))
bm = fb.zbox(-1.6, 1.6, 0.46, 0.5, 0.0, 1.2)
bm.to_mesh(wall.data)
bm.free()
wall.data.materials.append(fb.material('Review_Wall', '#e9e2d4', rough=0.45))
bpy.context.scene.collection.objects.link(wall)

# the café's light: warm windows front-left, the warm strip under the shelf, a soft cream fill
scene = bpy.context.scene
world = bpy.data.worlds.get('Review') or bpy.data.worlds.new('Review')
scene.world = world
world.use_nodes = True
bg = next((n for n in world.node_tree.nodes if n.type == 'BACKGROUND'), None)
if bg is not None:
    bg.inputs['Color'].default_value = (*fb.rgb('#cfc6b6'), 1.0)
    bg.inputs['Strength'].default_value = 0.55
sun = bpy.data.lights.new('Windows', 'SUN')
sun.energy, sun.color, sun.angle = 2.6, fb.rgb('#ffe6c4'), math.radians(10)
sun_ob = bpy.data.objects.new('Windows', sun)
scene.collection.objects.link(sun_ob)
sun_ob.rotation_euler = (math.radians(48), 0.0, math.radians(-150))     # from the front-left, high
strip = bpy.data.lights.new('Shelf strip', 'AREA')
strip.energy, strip.color, strip.shape, strip.size, strip.size_y = 60.0, fb.rgb('#ffd9a8'), 'RECTANGLE', 1.4, 0.12
strip_ob = bpy.data.objects.new('Shelf strip', strip)
scene.collection.objects.link(strip_ob)
strip_ob.location = (0.0, -0.3, 1.15)
strip_ob.rotation_euler = (math.radians(12), 0.0, 0.0)


def game_camera(name, location, target, fov_deg):
    cam = fb.camera(name, location, target, lens=50.0)
    cam.data.sensor_fit = 'VERTICAL'
    cam.data.sensor_height = 24.0
    cam.data.lens = 12.0 / math.tan(math.radians(fov_deg / 2.0))
    cam.data.clip_start = 0.03
    return cam


def to_pixels(cam, point, res=(1920, 1080)):
    v = world_to_camera_view(scene, cam, Vector(point))
    return Vector((v.x * res[0], (1.0 - v.y) * res[1])), v.z


def measure(cam, label, image_path, report):
    """Each word's em on the screen (from its baseline to an em up the face, through the camera) and its contrast: the ink
    against the rail beside it, read from the render. The letters' em as drawn, and TextMesh Pro's size, which is what the
    labs' review screen measures (the letters' em over the UI font's face scale): the floor (22 px) is on that one."""
    from PIL import Image
    img = Image.open(image_path).convert('RGB')
    px = img.load()
    report.append(label)
    for name, word, ob, base in words:
        a, _ = to_pixels(cam, base)
        b, _ = to_pixels(cam, base + up * db.WORD_EM)
        em = (a - b).length
        # the rail beside the word: its face 6 mm under the baseline would be the descender's; read the cream at the
        # word's middle height, past the word's ends (both sides), the median
        half = 0.5 * db.WORD_EM * WIDTH_EM[word]
        samples = []
        for side in (-1, 1):
            for k in range(3):
                p = base + Vector((side * (half + 0.006 + 0.003 * k), 0, 0)) + up * (0.3 * db.WORD_EM)
                q, _ = to_pixels(cam, p)
                x, y = int(round(q.x)), int(round(q.y))
                if 0 <= x < img.width and 0 <= y < img.height:
                    samples.append(px[x, y])
        samples.sort(key=lambda c: sum(c))
        bgc = samples[len(samples) // 2] if samples else (200, 190, 160)
        contrast = wcag(bgc, fb_hex(dp.PALETTE['Ink'][0]))
        report.append('  %-10s letters %5.1f px to the em at 1080p (TextMesh Pro size %4.1f px), %3.0f of %3.0f mm wide, the rail '
                      'behind it #%02x%02x%02x, contrast %4.1f:1' % (word, em, em / db.UI_FACE_SCALE, WIDTH_EM[word] * db.WORD_EM * 1000,
                                                                      db.WORD_SECTION * 1000, *bgc, contrast))


def fb_hex(h):
    h = h.lstrip('#')
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def wcag(c1, c2):
    def lum(c):
        def ch(v):
            v /= 255.0
            return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
        r, g, b = (ch(v) for v in c)
        return 0.2126 * r + 0.7152 * g + 0.0722 * b
    l1, l2 = lum(c1), lum(c2)
    return (max(l1, l2) + 0.05) / (min(l1, l2) + 0.05)


report = list(checks)
pitch = math.radians(23.5)
eye = (0.0, -1.05, 0.657)
aim = (0.0, -1.05 + math.cos(pitch), 0.657 - math.sin(pitch))
cam1 = game_camera('CloseUp', eye, aim, 58.0)
if '1' in views:
    path = os.path.join(out, '1-close-up-at-the-machine.png')
    fb.render(path, cam1, res=(1920, 1080), samples=32)
    measure(cam1, 'The close-up (58 degrees, 1.05 m back):', path, report)

# Ace's walking first person at the drink stand point (0.95 m back, the eye 1.65 m over the floor, the counter 0.993 m),
# looking at the working face's middle (the controls' middle, as the Dispenser frame lab looks)
cam2 = game_camera('FirstPerson', (0.0, -0.95, 0.657), (0.0, -0.17, 0.30), 65.0)
if '2' in views:
    path = os.path.join(out, '2-first-person-at-the-stand-point.png')
    fb.render(path, cam2, res=(1920, 1080), samples=24)
    measure(cam2, 'First person at the stand point (65 degrees, 0.95 m back):', path, report)

if '3' in views or '4' in views:
    # the six caps straight on and close, unpressed
    for i, name in enumerate(db.DRINKS):
        x, y, z = db.machine_place(i)
        bpy.data.objects[db.PREFIX + 'Cap_' + name].location = (x, y, z)
    mid = (0.0, db.PADDLE_Y, db.PADDLE_Z - 0.01)
    cam3 = game_camera('Caps', (0.0, -1.35, db.PADDLE_Z + 0.08), mid, 22.0)
    path3 = os.path.join(out, '3-the-six-caps.png')
    fb.render(path3, cam3, res=(1920, 640), samples=32)

if '4' in views:
    import json
    from PIL import Image, ImageDraw, ImageFont
    caps = Image.open(path3).convert('RGBA')
    sheet = Image.open(os.path.join(SHEET, 'button_icons.png')).convert('RGBA')
    rects = {e['name']: e for e in json.load(open(os.path.join(SHEET, 'button_icons.json')))['icons']}
    W, H = caps.width, caps.height + 400
    page = Image.new('RGBA', (W, H), (247, 243, 238, 255))
    page.alpha_composite(caps, (0, 0))
    d = ImageDraw.Draw(page)
    f, small = ImageFont.truetype(FONT, 26), ImageFont.truetype(FONT, 20)
    d.text((24, caps.height + 14), 'Above: the caps (Blender, Cycles).  Below: each drink\'s ticket and speech-bubble icon (the sheet\'s drink_*) '
           'at 128 px, then at the ticket\'s 44 px on its paper, the drink\'s name, and the word under its cap.',
           font=small, fill=(90, 80, 70, 255))
    top = caps.height + 56
    for i, name in enumerate(db.DRINKS):
        kind = dp.KIND_OF_PADDLE[name]
        e = rects[dp.DRINKS[kind]['icon']]
        icon = sheet.crop((e['x'], e['y'], e['x'] + e['w'], e['y'] + e['h']))
        cx, _ = to_pixels(cam3, (db.machine_place(i)[0], db.PADDLE_Y, db.PADDLE_Z), res=(caps.width, caps.height))
        x = int(round(cx.x))
        page.alpha_composite(icon, (x - 64, top))
        # the ticket's size, on a scrap of the ticket's paper with its ink edge
        t = TICKET_ICON + 20
        d.rounded_rectangle([x - t // 2 - 1, top + 150 - 1, x + t // 2 + 1, top + 150 + t + 1], radius=6, fill=(214, 207, 197, 255))
        d.rounded_rectangle([x - t // 2, top + 150, x + t // 2, top + 150 + t], radius=6, fill=(247, 243, 238, 255))
        page.alpha_composite(icon.resize((TICKET_ICON, TICKET_ICON), Image.LANCZOS), (x - TICKET_ICON // 2, top + 160))
        d.text((x, top + 254), dp.DRINKS[kind]['name'], font=f, fill=(31, 27, 23, 255), anchor='mm')
        d.text((x, top + 290), 'cap word: ' + dp.DRINKS[kind]['word'], font=small, fill=(90, 80, 70, 255), anchor='mm')
    page.save(os.path.join(out, '4-caps-and-tickets.png'))

if '5' in views:
    # 2 Nov 2026 (fix round 3): the café's morning as his Mac photographed it (the drink buttons lab, the close-up at 9:16 on
    # Day 1): the plain label paper came out #7E828B, a bluish mid-grey, the ink on it 4.3-4.5:1. Here the windows and the
    # shelf light go out and the room's light becomes one soft cool ambient, its colour and strength set so the strip as
    # plain paper (the caps' DB2_Paper, what it was) comes out as it did there (a small render to set the strength, then a
    # check of it); then the close-up again with the strip as built (drink_buttons.STRIP_MATERIAL: since the third pass an
    # unlit cream, the same in any light), and the ink on each. A preview of the look and the arithmetic, not the café: the
    # room's light here comes evenly from everywhere, and no post-processing.
    MAC_STRIP = '#7e828b'
    sun.energy = 0.0
    strip.energy = 0.0
    rail_ob = bpy.data.objects[db.PREFIX + 'NameRail']
    slot = next(s_ for s_ in rail_ob.material_slots if s_.material is not None and s_.material.name == db.STRIP_MATERIAL)
    built, plain = slot.material, bpy.data.materials[db.PREFIX + 'Paper']
    target = fb.rgb(MAC_STRIP)
    hue = [t / p_ for t, p_ in zip(target, fb.rgb(dp.PALETTE['Paper'][0]))]
    peak = max(hue)
    hue = [h / peak for h in hue]

    def lum_lin(c):
        return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]

    def to_srgb(v):
        v = max(0.0, min(1.0, v))
        return 12.92 * v if v <= 0.0031308 else 1.055 * v ** (1 / 2.4) - 0.055

    def strip_linear(path, cam):
        """The strip between the words (between Tea's and Cocoa's, and Espresso's and Americano's), its linear colour."""
        from PIL import Image
        img = Image.open(path).convert('RGB')
        got = []
        for x in (-0.158, 0.1525):
            q, _ = to_pixels(cam, Vector((x, fy, fz)) + normal * db.WORD_LIFT, res=img.size)
            cx, cy = int(round(q.x)), int(round(q.y))
            r = max(1, img.size[1] // 270)                      # a few pixels round the point: the render's noise
            for dx in range(-r, r + 1):
                for dy in range(-r, r + 1):
                    got.append([fb.srgb_to_linear(v / 255.0) for v in img.getpixel((cx + dx, cy + dy))])
        return [sum(c[k] for c in got) / len(got) for k in range(3)]

    def set_room(strength):
        bg.inputs['Color'].default_value = (*hue, 1.0)
        bg.inputs['Strength'].default_value = strength

    slot.material = plain
    strength = 1.0
    for _ in range(2):
        set_room(strength)
        probe = fb.render(os.path.join(out, '5-probe.png'), cam1, res=(640, 360), samples=16)
        strength *= lum_lin(target) / max(1e-6, lum_lin(strip_linear(probe, cam1)))
    os.remove(os.path.join(out, '5-probe.png'))
    set_room(strength)
    for mat, name, words_ in ((plain, '5a-cafe-morning-plain-paper.png', 'the plain paper (what it was)'),
                              (built, '5b-cafe-morning-the-unlit-strip.png', 'the strip as built, an unlit cream ' + db.STRIP_CREAM)):
        slot.material = mat
        path = os.path.join(out, name)
        fb.render(path, cam1, res=(1920, 1080), samples=32)
        c = strip_linear(path, cam1)
        report.append('The close-up in the café\'s morning light (the room as his Mac photographed it, strength %.3f), %s: '
                      'the strip #%02x%02x%02x' % (strength, words_, *[round(to_srgb(v) * 255) for v in c]))
        measure(cam1, '  its words:', path, report)
    slot.material = built

if report:
    with open(os.path.join(out, 'words.txt'), 'w') as fh:
        fh.write('\n'.join(report) + '\n')
    print('\n'.join(report))
print('renders in', out)
