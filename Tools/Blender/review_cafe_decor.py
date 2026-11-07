"""
Review renders of the café's four décor pieces (cafe_decor.py, 7 Nov 2026, Round 4 F). Cycles CPU, modest (the machine is
shared): 900 x 520 at 16 samples. Writes, into the folder given (default Tools/Blender/renders/):

  F-decor-row.png        the four on the café's smoked-oak floor (#7D7266) with a 1.80 m figure, from eye height
  F-decor-arrange.png    the same from Arrange's camera: from the room's side, 43 degrees down, about 11 m (the zoom's near end),
                         where they must read by their silhouettes and colours
  F-decor-close.png      each piece alone, a little above eye height, 2 x 2

Run (bpy as a Python module):  python3 Tools/Blender/review_cafe_decor.py [out folder]
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import fixit_blender as fb  # noqa: E402
import cafe_decor as cd  # noqa: E402

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, 'renders')
TMP = os.path.join(OUT, 'tiles-decor')
os.makedirs(TMP, exist_ok=True)
SAMPLES = 16
ORDER = ['CK_Rug', 'CK_PlantStand', 'CK_FloorLamp', 'CK_Bookshelf']


def figure(height=1.80):
    """A plain 1.80 m figure for scale (review only)."""
    p = fb.Prop('Figure_1m80')
    mat = fb.material('Review_Figure', '#8C8478', rough=0.7)
    s = height / 1.80
    for x in (-0.09, 0.09):
        p.add('leg', fb.rbox((x - 0.065) * s, (x + 0.065) * s, -0.07 * s, 0.07 * s, 0.0, 0.86 * s, bevel=0.02), mat)
    p.add('torso', fb.rbox(-0.19 * s, 0.19 * s, -0.11 * s, 0.11 * s, 0.84 * s, 1.47 * s, bevel=0.05), mat)
    for x in (-0.24, 0.24):
        p.add('arm', fb.rbox((x - 0.05) * s, (x + 0.05) * s, -0.05 * s, 0.05 * s, 0.86 * s, 1.44 * s, bevel=0.02), mat)
    p.add('neck', fb.cylinder((0, 0, 1.50 * s), 0.05 * s, 0.08 * s, sides=8), mat)
    p.add('head', fb.ellipsoid((0, 0, 1.66 * s), (0.10 * s, 0.11 * s, 0.13 * s), u=10, v=8), mat)
    return p.finish()


def floor():
    p = fb.Prop('Floor', floor=False)
    p.add('Floor', fb.zbox(-8, 8, -6, 6, -0.02, 0.0), fb.material('Review_Floor_SmokedOak', '#7D7266', rough=0.55))
    return p.finish()


def only(objs):
    keep = {o.name for o in objs}
    for o in bpy.data.objects:
        if o.type == 'MESH':
            o.hide_render = o.name not in keep


def place(ob, loc, rot_z=0.0):
    ob.location = loc
    ob.rotation_euler = (0, 0, math.radians(rot_z))


def cam(name, loc, target, fov_v_deg):
    c = fb.camera(name, loc, target)
    c.data.sensor_fit = 'VERTICAL'
    c.data.lens_unit = 'FOV'
    c.data.angle = math.radians(fov_v_deg)
    return c


def shoot(name, c, res=(900, 520)):
    path = os.path.join(TMP, name + '.png')
    fb.render(path, c, res=res, samples=SAMPLES)
    return path


def sheet(paths, cols, out, labels):
    from PIL import Image, ImageDraw
    ims = [Image.open(p).convert('RGB') for p in paths]
    w, h = ims[0].size
    rows = (len(ims) + cols - 1) // cols
    canvas = Image.new('RGB', (w * cols, h * rows), (217, 214, 207))
    d = ImageDraw.Draw(canvas)
    for i, im in enumerate(ims):
        x, y = (i % cols) * w, (i // cols) * h
        canvas.paste(im, (x, y))
        d.rectangle([x, y, x + 12 + 7 * len(labels[i]), y + 22], fill=(43, 39, 36))
        d.text((x + 6, y + 5), labels[i], fill=(242, 239, 232))
    canvas.save(out)
    return out


def main():
    fb.clear_scene()
    results = cd.build_all()
    obs = {r['object'].name: r['object'] for r in results}
    fb.studio(strength=1.0)
    fl = floor()
    fig = figure()
    # The row: the front of each piece faces Blender -Y (Unity +Z, as built); the camera stands on that side.
    xs = {'CK_Rug': -2.35, 'CK_PlantStand': -0.55, 'CK_FloorLamp': 0.55, 'CK_Bookshelf': 1.65}
    for name in ORDER:
        place(obs[name], (xs[name], 0.0, 0.0))
    place(fig, (2.75, 0.25, 0.0))
    only([fl, fig] + [obs[n] for n in ORDER])
    row = shoot('row', cam('CamRow', (0.0, -6.4, 1.55), (0.0, 0.0, 0.62), 30))
    os.replace(row, os.path.join(OUT, 'F-decor-row.png'))
    # Arrange's view: 43 degrees down from the front, about 11 m off (the zoom's near end) and at 26 m's field.
    d = 11.0
    pitch = math.radians(43.0)
    eye = (0.0, -d * math.cos(pitch), d * math.sin(pitch))
    over = shoot('arrange', cam('CamArrange', eye, (0.0, 0.0, 0.3), 32))
    os.replace(over, os.path.join(OUT, 'F-decor-arrange.png'))
    # Each alone.
    tiles = []
    for name in ORDER:
        ob = obs[name]
        place(ob, (0.0, 0.0, 0.0))
        only([fl, ob])
        top = 0.6 if name != 'CK_Rug' else 0.0
        far = 2.6 if name != 'CK_Rug' else 3.2
        tiles.append(shoot('close-' + name, cam('Cam' + name, (0.9, -far, 1.75), (0.0, 0.0, top), 34), res=(600, 520)))
        place(ob, (xs[name], 0.0, 0.0))
    sheet(tiles, 2, os.path.join(OUT, 'F-decor-close.png'), [n.replace('CK_', '') for n in ORDER])
    print('wrote', os.path.join(OUT, 'F-decor-row.png'), os.path.join(OUT, 'F-decor-arrange.png'), os.path.join(OUT, 'F-decor-close.png'))


if __name__ == '__main__':
    main()
