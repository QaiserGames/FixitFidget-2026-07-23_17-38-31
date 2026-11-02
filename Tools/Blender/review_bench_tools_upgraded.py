"""
Review renders of the upgraded bench tools (2 Nov 2026, Round 2; bench_tools_upgraded.py): the tool rest as the close-up
camera sees it (58 degrees down, from the player's side, the phone's layout: the rest at x -135 mm on the mat), with the
tools the Shop's upgrades put on it, in four states, and one full close-up frame. The light and the mat are
review_bench_stage.py's (an approximation of URP, for judging the look, not a lab photo).

With bpy:  python3 Tools/Blender/review_bench_tools_upgraded.py [-- <output folder>]
Default output: Tools/Blender/out/bench-tools-upgraded/ (not kept in git). REVIEW_SAMPLES (default 32) sets Cycles' samples.

  rest-0-nothing-bought.png       the rest as it is today: the old driver and brush
  rest-1-level-1-each.png         Magnetic Driver 1 and Wide Brush 1
  rest-2-his-day-4.png            what his Day 4 bench should have shown (N162): Magnetic Driver 1, Wide Brush 2 (he bought it twice)
  rest-3-everything.png           Magnetic Driver 3, Wide Brush 2
  close-up-his-day-4.png          the whole close-up frame (0.58 m, 40 degrees) on the phone's layout, his Day 4 tools
  upgraded-tools-review.png       the four rest pictures on one sheet, labelled (Pillow)
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import fixit_blender as fb  # noqa: E402
import bench_stage as bs  # noqa: E402
import bench_tools as bt  # noqa: E402
import bench_tools_upgraded as up  # noqa: E402
from mathutils import Vector  # noqa: E402

REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = args[0] if args else os.path.join(HERE, 'out', 'bench-tools-upgraded')
os.makedirs(OUT, exist_ok=True)
SAMPLES = int(os.environ.get('REVIEW_SAMPLES', '32'))
MAT_TOP = bs.T / 1000.0
CAM_PITCH, CAM_DIST, CAM_FOV = 58.0, 0.58, 40.0
DEVICE = 'phone'


def b_xy(x_mm, y_mm):
    return (-x_mm / 1000.0, -y_mm / 1000.0)


def lights_and_world():
    sc = bpy.context.scene
    w = bpy.data.worlds.get('Bench') or bpy.data.worlds.new('Bench')
    sc.world = w
    bg = next((n for n in w.node_tree.nodes if n.type == 'BACKGROUND'), None)
    if bg is not None:
        bg.inputs['Color'].default_value = (*fb.rgb('#999079'), 1.0)
        bg.inputs['Strength'].default_value = 1.0
    ld = bpy.data.lights.new('Bench lamp', 'SPOT')
    ld.energy = 8.0
    ld.color = fb.rgb('#FFE4C2')
    ld.spot_size = math.radians(50.0)
    ld.spot_blend = 0.35
    ld.shadow_soft_size = 0.03
    ob = bpy.data.objects.new('Bench lamp', ld)
    sc.collection.objects.link(ob)
    ob.location = (0.0, 0.0, MAT_TOP + 0.394)
    sd = bpy.data.lights.new('Room', 'SUN')
    sd.energy = 0.6
    sd.color = fb.rgb('#FFF1DE')
    sd.angle = math.radians(30.0)
    so = bpy.data.objects.new('Room', sd)
    sc.collection.objects.link(so)
    so.rotation_euler = (math.radians(25.0), 0.0, math.radians(160.0))


def camera(name, dist, aim):
    sc = bpy.context.scene
    cd = bpy.data.cameras.new(name)
    cd.sensor_fit = 'VERTICAL'
    cd.angle = math.radians(CAM_FOV)
    cd.clip_start = 0.01
    ob = bpy.data.objects.new(name, cd)
    sc.collection.objects.link(ob)
    p = math.radians(CAM_PITCH)
    target = Vector((aim[0], aim[1], MAT_TOP))
    ob.location = target + Vector((0.0, dist * math.cos(p), dist * math.sin(p)))    # the player's side is +Y
    ob.rotation_euler = (target - ob.location).to_track_quat('-Z', 'Y').to_euler()
    return ob


def render(path, cam, res, samples=SAMPLES):
    sc = bpy.context.scene
    sc.view_settings.view_transform = 'Standard'
    return fb.render(path, cam, res=res, samples=samples)


fb.clear_scene()
lights_and_world()
top = fb.Prop('Bench top (review)', floor=False)
top.add('top', fb.zbox(-0.55, 0.55, -0.40, 0.40, -0.04, 0.0), fb.material('CC_Wood_Counter', '#8F5B32', rough=0.29))
top.finish()
mat, _empties = bs.build_mat()
bs.review_textures(REPO)
d = bs.PER_DEVICE[DEVICE]
results = bt.build_all()
by = {r['object'].name: r for r in results}
rest = by['BT_ToolRest']['object']
rx = sum(d['tool_rest_x']) / 2
rest.location = (*b_xy(rx, d['tool_rest_y']), MAT_TOP)
tray = by['BT_ScrapTray']['object']
tray.location = (*b_xy(*d['scrap_tray_centre']), MAT_TOP)
bpy.context.view_layer.update()
seat = {e.name[5:]: e for e in by['BT_ToolRest']['empties']}
for name, key in (('BT_Screwdriver', 'Screwdriver'), ('BT_PryTool', 'Pry'), ('BT_Tweezers', 'Tweezers'),
                  ('BT_Brush', 'Brush'), ('BT_Cloth', 'Cloth')):
    by[name]['object'].matrix_world = seat[key].matrix_world.copy()
by['BT_ClothHeld']['object'].hide_render = True

# every upgraded model, laid at its old tool's seat and hidden until its state shows it
upgraded = {}
for name, replaces, ttype, _upgrade, level, _what in up.pieces():
    ob = up.build(name)
    ob.matrix_world = seat[ttype].matrix_world.copy()
    ob.hide_render = True
    upgraded[name] = ob

STATES = [
    ('rest-0-nothing-bought', 'Nothing bought (today)', None, None),
    ('rest-1-level-1-each', 'Magnetic Driver 1, Wide Brush 1', 'BT_ScrewdriverMagnetic_1', 'BT_BrushWide_1'),
    ('rest-2-his-day-4', 'His Day 4 (N162): Magnetic Driver 1, Wide Brush 2', 'BT_ScrewdriverMagnetic_1', 'BT_BrushWide_2'),
    ('rest-3-everything', 'Everything: Magnetic Driver 3, Wide Brush 2', 'BT_ScrewdriverMagnetic_3', 'BT_BrushWide_2'),
]
rest_aim = b_xy(rx, d['tool_rest_y'] + 10.0)
rest_cam = camera('Rest', 0.30, rest_aim)
close_cam = camera('Close-up', CAM_DIST, (0.0, 0.0))
made = []


def show(driver, brush):
    by['BT_Screwdriver']['object'].hide_render = driver is not None
    by['BT_Brush']['object'].hide_render = brush is not None
    for name, ob in upgraded.items():
        ob.hide_render = name not in (driver, brush)


for file, label, driver, brush in STATES:
    show(driver, brush)
    made.append((render(os.path.join(OUT, file + '.png'), rest_cam, (960, 720)), label))
show('BT_ScrewdriverMagnetic_1', 'BT_BrushWide_2')
render(os.path.join(OUT, 'close-up-his-day-4.png'), close_cam, (1280, 720))

# one sheet, labelled
try:
    from PIL import Image, ImageDraw, ImageFont
    tiles = [(Image.open(p).convert('RGB'), label) for p, label in made]
    w, h = tiles[0][0].size
    band = 46
    sheet = Image.new('RGB', (2 * w + 12, 2 * (h + band) + 12), (236, 232, 224))
    font = None
    for path in ('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', '/usr/share/fonts/dejavu/DejaVuSans-Bold.ttf'):
        if os.path.exists(path):
            font = ImageFont.truetype(path, 26)
            break
    draw = ImageDraw.Draw(sheet)
    for i, (img, label) in enumerate(tiles):
        x, y = (i % 2) * (w + 12), (i // 2) * (h + band + 12)
        draw.text((x + 14, y + 9), label, fill=(43, 39, 36), font=font)
        sheet.paste(img, (x, y + band))
    sheet.save(os.path.join(OUT, 'upgraded-tools-review.png'))
    print('sheet', os.path.join(OUT, 'upgraded-tools-review.png'))
except ImportError:
    print('Pillow is not installed: the four pictures are left as they are')
print('renders in', OUT)
