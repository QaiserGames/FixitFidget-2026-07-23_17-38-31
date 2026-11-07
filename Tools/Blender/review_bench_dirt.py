"""
The bench's dirt, reviewed (7 Nov 2026, Round 5 B2; his decision D12 A). Three dirty devices on the repair mat from the bench's
close-up angle (pitch 58 degrees, the TD's distances), each three times: DIRTY (the grime layer over the whole body and its
spots, as a job brings it in), MID-SWEEP (0.25 s after the first wipe across it: the wake opening from the stroke) and CLEAN
(the coat swept off and the spots wiped). The phone and the thrift watch carry one of the game's draws of places (not their
authored layout: the review shows a job, not the prefab), Grace's camera its story's lens and film path, as authored.

What is the game's and what is this script's:
  * the dust tile (BT_GrimeDust.png) and the prints (BT_Fingerprints.bytes) are the game's own files;
  * the coat's tint, coverage, tile size and the wake's numbers are copied here from DeviceGrime and BenchRules (kept by
    hand: change them there, change them here); its lighting is Cycles', not URP's (URP's Particles/Lit lights it in the game);
  * the spots' masks are ports of GrimeSpot.PaintDirt and PaintSmudge (the same layout and numbers; the dust's Perlin noise is
    numpy's, not Unity's, so a blob's grain differs in detail);
  * the light is the device reviews' (review_devices_wave2.py): the bench lamp and the room, URP-ish, for reading, not for match.

With bpy:  python3 Tools/Blender/review_bench_dirt.py [-- <output folder>]
REVIEW_ONLY=phone,watch,camera,prints (default all); REVIEW_SAMPLES (default 24); REVIEW_PERCENT (default 100).
Writes <device>-dirty.png, -sweep.png, -clean.png, prints-zoom.png, and bench-dirt-sheet.png (all of them, labelled).
"""
import math
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import bpy  # noqa: E402
import numpy as np  # noqa: E402
import fixit_blender as fb  # noqa: E402
import hero_lib as hl  # noqa: E402
import bench_stage as bs  # noqa: E402
from mathutils import Vector  # noqa: E402

REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
OUT = args[0] if args else os.path.join(HERE, 'out', 'bench-dirt')
os.makedirs(OUT, exist_ok=True)
SAMPLES = int(os.environ.get('REVIEW_SAMPLES', '24'))
PERCENT = int(os.environ.get('REVIEW_PERCENT', '100'))
ONLY = [k for k in os.environ.get('REVIEW_ONLY', '').split(',') if k]
MAT_TOP = bs.T / 1000.0
PITCH = 58.0
RES = (1280, 720)

DUST_PNG = os.path.join(REPO, 'Assets', 'Data', 'Resources', 'Bench', 'BT_GrimeDust.png')
PRINTS = os.path.join(REPO, 'Assets', 'Data', 'Resources', 'Bench', 'BT_Fingerprints.bytes')

# ---- DeviceGrime's and BenchRules' numbers (by hand: keep them the same) ----
DUST_TINT = (0.70, 0.67, 0.61)          # sRGB
COVERAGE = 0.45
TILE = 0.040
WAKE_START, WAKE_SPEED, WAKE_FADE, WAKE_RAGGED = 0.014, 0.22, 0.12, 0.05
SWEEP_AT = 0.25                          # the mid-sweep frame: this long after the wipe began
# ---- GrimeSpot's ----
PRINT_ALPHA = 0.22
GREASE = (0.80, 0.79, 0.76)
MIN_RIDGE_M = 0.00045
LIFT = 0.0003


def srgb_to_linear(c):
    return tuple((v / 12.92) if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c)


# ----------------------------------------------------------------------------- the scene (review_devices_wave2's way)

def b_xy(x_mm, y_mm):
    return (-x_mm / 1000.0, -y_mm / 1000.0)


def lights_and_world():
    sc = bpy.context.scene
    w = bpy.data.worlds.get('Bench') or bpy.data.worlds.new('Bench')
    sc.world = w
    w.use_nodes = True
    bg = next((n for n in w.node_tree.nodes if n.type == 'BACKGROUND'), None)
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


def camera_at(aim_mm, d, fov):
    cd = bpy.data.cameras.new('Close-up')
    cd.sensor_fit = 'VERTICAL'
    cd.angle = math.radians(fov)
    cd.clip_start = 0.01
    ob = bpy.data.objects.new('Close-up', cd)
    bpy.context.scene.collection.objects.link(ob)
    p = math.radians(PITCH)
    target = Vector((*b_xy(*aim_mm), MAT_TOP))
    ob.location = target + Vector((0.0, d * math.cos(p), d * math.sin(p)))
    ob.rotation_euler = (target - ob.location).to_track_quat('-Z', 'Y').to_euler()
    return ob


def bench_top():
    p = fb.Prop('Bench top (review)', floor=False)
    p.add('top', fb.zbox(-0.60, 0.60, -0.45, 0.45, -0.04, 0.0), fb.material('CC_Wood_Counter', '#8F5B32', rough=0.29))
    return p.finish()


def place_on_mat(root, shown, rest_mm):
    root.rotation_euler = (0.0, 0.0, 0.0)
    root.location = (0.0, 0.0, 0.0)
    bpy.context.view_layer.update()
    low = min((o.matrix_world @ v.co).z for o in shown for v in o.data.vertices)
    root.location = (*b_xy(*rest_mm), MAT_TOP - low + 0.0001)
    bpy.context.view_layer.update()


def device(name):
    import hero_camera
    import hero_phone
    import hero_watch
    kit = {'phone': hero_phone, 'camera': hero_camera, 'watch': hero_watch}[name]
    hl.PART_FACES.clear()
    root, children, _made = kit.build()
    by = {c.name: c for c in children}
    hide = {'phone': ('Screen', 'ScreenCracked'), 'watch': ('Mainspring',), 'camera': ('WorkingBlade', 'CleanMechanism')}[name]
    for n in hide:
        if n in by:
            by[n].hide_render = True
    if name == 'phone':
        by['ScreenPlain'].location = hl.to_blender((0.0, 0.0033, 0.0))   # the working screen in its seat (the prefab's Screen/Glass)
    shown = [o for o in [root] + children if not o.hide_render and o.type == 'MESH']
    place_on_mat(root, shown, bs.PER_DEVICE[name]['rest_centre'])
    return root, shown


# ----------------------------------------------------------------------------- the coat (DeviceGrime's look)

def dust_image():
    return bpy.data.images.load(DUST_PNG, check_existing=True)


def coat(objects, sweep=None):
    """Every device material wrapped: its own surface mixed with the dust (Mix Shader = the coat's alpha blend), the dust tile
    box-projected in each object's own frame at 40 mm, tinted, matte. With sweep=(a, b) (world), the wake SWEEP_AT s on."""
    mats = []
    for o in objects:
        for slot in o.material_slots:
            if slot.material is not None and slot.material not in mats:
                mats.append(slot.material)
    tint = srgb_to_linear(DUST_TINT)
    img = dust_image()
    for m in mats:
        m.use_nodes = True
        nt = m.node_tree
        out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
        if not out.inputs['Surface'].links:
            continue
        src = out.inputs['Surface'].links[0].from_socket
        coord = nt.nodes.new('ShaderNodeTexCoord')
        mapping = nt.nodes.new('ShaderNodeMapping')
        mapping.inputs['Scale'].default_value = (1.0 / TILE, 1.0 / TILE, 1.0 / TILE)
        tex = nt.nodes.new('ShaderNodeTexImage')
        tex.image = img
        tex.projection = 'BOX'
        tex.projection_blend = 0.15
        tex.extension = 'REPEAT'
        nt.links.new(coord.outputs['Object'], mapping.inputs['Vector'])
        nt.links.new(mapping.outputs['Vector'], tex.inputs['Vector'])
        tinted = nt.nodes.new('ShaderNodeVectorMath')
        tinted.operation = 'MULTIPLY'
        tinted.inputs[1].default_value = tint
        nt.links.new(tex.outputs['Color'], tinted.inputs[0])
        dustb = nt.nodes.new('ShaderNodeBsdfPrincipled')
        dustb.inputs['Roughness'].default_value = 0.88
        if 'Specular IOR Level' in dustb.inputs:
            dustb.inputs['Specular IOR Level'].default_value = 0.25
        nt.links.new(tinted.outputs['Vector'], dustb.inputs['Base Color'])
        fac = nt.nodes.new('ShaderNodeMath')
        fac.operation = 'MULTIPLY'
        fac.inputs[1].default_value = COVERAGE
        nt.links.new(tex.outputs['Alpha'], fac.inputs[0])
        last = fac.outputs['Value']
        if sweep is not None:
            last = wake_cover(nt, last, sweep)
        mix = nt.nodes.new('ShaderNodeMixShader')
        nt.links.new(last, mix.inputs['Fac'])
        nt.links.new(src, mix.inputs[1])
        nt.links.new(dustb.outputs['BSDF'], mix.inputs[2])
        nt.links.new(mix.outputs['Shader'], out.inputs['Surface'])


def wake_cover(nt, fac_socket, sweep):
    """BenchRules' wake at SWEEP_AT s: cover = clamp((d - R) / (speed x fade)), R = start + speed x (t - ragged): d the point's
    distance to the stroke's segment (world), ragged by a noise of about a centimetre."""
    a, b = (Vector(v) for v in sweep)
    ba = b - a
    geo = nt.nodes.new('ShaderNodeNewGeometry')
    pa = nt.nodes.new('ShaderNodeVectorMath')
    pa.operation = 'SUBTRACT'
    pa.inputs[1].default_value = a
    nt.links.new(geo.outputs['Position'], pa.inputs[0])
    dot = nt.nodes.new('ShaderNodeVectorMath')
    dot.operation = 'DOT_PRODUCT'
    dot.inputs[1].default_value = ba
    nt.links.new(pa.outputs['Vector'], dot.inputs[0])
    t = nt.nodes.new('ShaderNodeMath')
    t.operation = 'DIVIDE'
    t.use_clamp = True
    t.inputs[1].default_value = max(1e-9, ba.length_squared)
    nt.links.new(dot.outputs['Value'], t.inputs[0])
    along = nt.nodes.new('ShaderNodeVectorMath')
    along.operation = 'SCALE'
    along.inputs[0].default_value = ba
    nt.links.new(t.outputs['Value'], along.inputs['Scale'])
    near = nt.nodes.new('ShaderNodeVectorMath')
    near.operation = 'ADD'
    near.inputs[1].default_value = a
    nt.links.new(along.outputs['Vector'], near.inputs[0])
    dist = nt.nodes.new('ShaderNodeVectorMath')
    dist.operation = 'DISTANCE'
    nt.links.new(geo.outputs['Position'], dist.inputs[0])
    nt.links.new(near.outputs['Vector'], dist.inputs[1])
    noise = nt.nodes.new('ShaderNodeTexNoise')
    noise.inputs['Scale'].default_value = 90.0
    nt.links.new(geo.outputs['Position'], noise.inputs['Vector'])
    rag = nt.nodes.new('ShaderNodeMath')           # (n - 0.5) x 2 x ragged x speed, in metres
    rag.operation = 'MULTIPLY_ADD'
    rag.inputs[1].default_value = 2.0 * WAKE_RAGGED * WAKE_SPEED
    rag.inputs[2].default_value = -WAKE_RAGGED * WAKE_SPEED
    nt.links.new(noise.outputs['Fac'], rag.inputs[0])
    dr = nt.nodes.new('ShaderNodeMath')
    dr.operation = 'ADD'
    nt.links.new(dist.outputs['Value'], dr.inputs[0])
    nt.links.new(rag.outputs['Value'], dr.inputs[1])
    r = WAKE_START + WAKE_SPEED * SWEEP_AT
    cover = nt.nodes.new('ShaderNodeMapRange')
    cover.clamp = True
    cover.inputs['From Min'].default_value = r
    cover.inputs['From Max'].default_value = r + WAKE_SPEED * WAKE_FADE
    nt.links.new(dr.outputs['Value'], cover.inputs['Value'])
    both = nt.nodes.new('ShaderNodeMath')
    both.operation = 'MULTIPLY'
    nt.links.new(fac_socket, both.inputs[0])
    nt.links.new(cover.outputs['Result'], both.inputs[1])
    return both.outputs['Value']


# ----------------------------------------------------------------------------- the spots (GrimeSpot's masks)

def tiling_noise(n, cycles, rng, falloff=1.4):
    fx = np.fft.fftfreq(n) * n
    kx, ky = np.meshgrid(fx, fx)
    k = np.sqrt(kx * kx + ky * ky)
    amp = np.where((k > 0) & (k <= cycles), np.power(np.maximum(k, 1e-6), -falloff), 0.0)
    f = np.real(np.fft.ifft2(amp * np.exp(1j * rng.uniform(0, 2 * np.pi, (n, n)))))
    f -= f.min()
    return f / max(1e-9, f.max())


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def paint_dirt(seed, n=64):
    """GrimeSpot.PaintDirt: a blob with an irregular edge, thicker and darker in its middle, grain, flecks."""
    rng = np.random.default_rng(seed)
    y, x = np.mgrid[0:n, 0:n] + 0.5
    u, v = x / n - 0.5, y / n - 0.5
    r = np.sqrt(u * u + v * v)
    t = np.arctan2(v, u)
    p1, p2, p3 = rng.uniform(0, 6.28, 3)
    edge = 0.44 + 0.035 * np.sin(2 * t + p1) + 0.03 * np.sin(3 * t + p2) + 0.02 * np.sin(5 * t + p3)
    inside = smooth(edge, edge - 0.14, r)
    noise = 0.6 * tiling_noise(n, 3, rng) + 0.4 * tiling_noise(n, 7, rng)
    grain = smooth(0.3, 0.72, noise)
    a = inside * (0.35 + 0.65 * grain) * 0.9
    thin, thick = np.array([0.50, 0.45, 0.38]), np.array([0.30, 0.26, 0.21])
    rgb = thin + (thick - thin) * (grain * inside)[..., None]
    for _ in range(26 + int(rng.uniform() * 10)):
        cx, cy = (rng.uniform() - 0.5) * 0.92, (rng.uniform() - 0.5) * 0.92
        if cx * cx + cy * cy > 0.22:
            continue
        fr = 0.012 + rng.uniform() * 0.022
        d = np.sqrt((u - cx) ** 2 + (v - cy) ** 2)
        blot = smooth(fr, fr * 0.4, d) * 0.85
        w = np.where(a + blot * (1 - a) > 0, blot * (1 - a) / np.maximum(1e-6, a + blot * (1 - a)), 0)
        rgb = rgb + (np.array([0.26, 0.22, 0.18]) - rgb) * w[..., None]
        a = a + blot * (1 - a)
    a = np.where(a < 0.05, 0.0, a)
    return rgb, a


def load_prints():
    with open(PRINTS, 'rb') as fh:
        b = fh.read()
    assert b[:4] == b'FPR1'
    w, h, c = struct.unpack('<HHH', b[4:10])
    arr = np.frombuffer(b[10:10 + w * h * c], dtype=np.uint8).reshape(c, h, w).astype(np.float64) / 255.0
    return arr                                             # rows bottom to top (the texture's way)


def sample(img, u, v):
    """Bilinear, 0 outside the square (GrimeSpot.PrintAt)."""
    h, w = img.shape
    fx, fy = u * w - 0.5, v * h - 0.5
    x0 = np.clip(np.floor(fx).astype(int), 0, w - 1)
    y0 = np.clip(np.floor(fy).astype(int), 0, h - 1)
    x1, y1 = np.minimum(x0 + 1, w - 1), np.minimum(y0 + 1, h - 1)
    tx, ty = np.clip(fx - x0, 0, 1), np.clip(fy - y0, 0, 1)
    val = (img[y0, x0] * (1 - tx) + img[y0, x1] * tx) * (1 - ty) + (img[y1, x0] * (1 - tx) + img[y1, x1] * tx) * ty
    return np.where((u > 0) & (v > 0) & (u < 1) & (v < 1), val, 0.0)


def paint_smudge(seed, patch_mm, prints):
    """GrimeSpot.PaintSmudge (7 Nov 2026): two or three real prints in the old layout's ovals, the streaked smear, the rim."""
    n = int(min(192, max(96, math.ceil(patch_mm * 6.4 / 8) * 8)))
    rng = np.random.default_rng(seed)
    y, x = np.mgrid[0:n, 0:n] + 0.5
    U, V = x / n - 0.5, y / n - 0.5
    a = np.zeros((n, n))
    ridge_share = 9.5 / 256
    for _ in range(2 + (1 if rng.uniform() < 0.5 else 0)):
        cx, cy = (rng.uniform() - 0.5) * 0.5, (rng.uniform() - 0.5) * 0.5
        rot = rng.uniform() * math.pi
        flip = -1.0 if rng.uniform() < 0.5 else 1.0
        ra = 0.13 + rng.uniform() * 0.05
        rb = ra * (1.25 + rng.uniform() * 0.25)
        which = int(rng.integers(len(prints)))
        span = max(rb / 0.45, MIN_RIDGE_M * 1000 / ridge_share / patch_mm)
        cs, sn = math.cos(rot), math.sin(rot)
        u, v = U - cx, V - cy
        tu, tv = u * cs + v * sn, -u * sn + v * cs
        d = np.sqrt((tu / ra) ** 2 + (tv / rb) ** 2)
        inside = np.where(d > 1.05, 0.0, smooth(1.02, 0.82, d))
        g = sample(prints[which], 0.5 + flip * tu / span, 0.5 + tv / span)
        add = inside * g * PRINT_ALPHA
        a = a + add * (1 - a)
    sx0, sy0 = -0.38 + rng.uniform() * 0.1, (rng.uniform() - 0.5) * 0.4
    sx1, sy1 = 0.36 - rng.uniform() * 0.1, (rng.uniform() - 0.5) * 0.4
    sag = (rng.uniform() - 0.5) * 0.3
    k = np.clip((U - sx0) / max(1e-4, sx1 - sx0), 0, 1)
    cyl = sy0 + (sy1 - sy0) * k + sag * 4 * k * (1 - k)
    d = np.abs(V - cyl)
    along = smooth(0, 0.08, k) * smooth(1, 0.92, k)
    streak = 0.30 + 0.70 * tiling_noise(n, 40, rng, 0.6)
    add = smooth(0.075, 0.03, d) * along * 0.16 * streak
    a = a + np.where(add > 0.003, add, 0) * (1 - a)
    a *= smooth(0.5, 0.42, np.sqrt(U * U + V * V))
    a = np.where(a < 0.05, 0.0, a)
    rgb = np.ones((n, n, 3)) * np.array(GREASE)
    return rgb, a


def spot_image(name, rgb, a):
    n = a.shape[0]
    img = bpy.data.images.new(name, n, n, alpha=True)
    px = np.concatenate([rgb, a[..., None]], axis=-1)                # rows bottom to top, as Blender's pixels
    img.pixels.foreach_set(px.astype(np.float32).ravel())
    img.alpha_mode = 'STRAIGHT'
    return img


def spot_material(name, img, grease):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    tex = nt.nodes.new('ShaderNodeTexImage')
    tex.image = img
    tex.extension = 'CLIP'
    nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    nt.links.new(tex.outputs['Alpha'], bsdf.inputs['Alpha'])
    bsdf.inputs['Roughness'].default_value = 0.58 if grease else 0.95
    return m


def decal(name, centre_world, size_m, img, grease, shown):
    """A disc of the patch's size laid over the device: each point dropped onto whatever it lies on (a lens's dome too), then
    lifted 0.3 mm (GrimeSpot's Lift), facing up."""
    rings, segs = 10, 48
    verts, faces, uvs = [], [], []
    verts.append((0.0, 0.0))
    for r in range(1, rings + 1):
        for s in range(segs):
            ang = 2 * math.pi * s / segs
            verts.append((math.cos(ang) * 0.5 * r / rings, math.sin(ang) * 0.5 * r / rings))
    for s in range(segs):
        faces.append((0, 1 + s, 1 + (s + 1) % segs))
    for r in range(1, rings):
        for s in range(segs):
            a0, a1 = 1 + (r - 1) * segs + s, 1 + (r - 1) * segs + (s + 1) % segs
            b0, b1 = 1 + r * segs + s, 1 + r * segs + (s + 1) % segs
            faces.append((a0, b0, b1, a1))
    dg = bpy.context.evaluated_depsgraph_get()
    world = []
    for (x, y) in verts:
        p = Vector((centre_world.x + x * size_m, centre_world.y + y * size_m, centre_world.z + 0.05))
        hit, loc, _n, _i, ob, _m = bpy.context.scene.ray_cast(dg, p, Vector((0, 0, -1)))
        z = loc.z if hit and ob in shown else centre_world.z
        world.append((p.x, p.y, z + LIFT))
        uvs.append((x + 0.5, y + 0.5))
    me = bpy.data.meshes.new(name)
    me.from_pydata(world, [], faces)
    uv = me.uv_layers.new()
    for li, loop in enumerate(me.loops):
        uv.data[li].uv = uvs[loop.vertex_index]
    me.materials.append(spot_material(name + ' (mat)', img, grease))
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def surface_at(x_world, y_world, shown):
    dg = bpy.context.evaluated_depsgraph_get()
    hit, loc, _n, _i, ob, _m = bpy.context.scene.ray_cast(dg, Vector((x_world, y_world, MAT_TOP + 0.2)), Vector((0, 0, -1)))
    return loc.z if hit else MAT_TOP


# The spots, in the device's Unity frame (x, z in mm, the spot's parent's frame), their size (mm) and kind. The phone's and the
# thrift watch's are one of the game's draws from DeviceDefinition's presets (not the authored layout); the camera's are authored.
SPOTS = {
    'phone': [((-12.0, 44.0), 36.0, 'dirt'), ((13.0, -8.0), 36.0, 'smudge'), ((-13.0, -40.0), 36.0, 'dirt')],
    'watch': [((11.0, -8.0), 16.7, 'dirt'), ((-6.0, 13.0), 16.7, 'dirt'), ((-12.0, -5.0), 15.0, 'smudge')],
    # Grace's camera (prefab frame minus the body's 16 mm: the FBX's root): the lens's smudge, the film path's and guide's grime
    'camera': [((-32.5, -12.0), 19.25, 'smudge'), ((22.5, -21.5), 15.25, 'dirt'), ((39.5, -21.5), 13.0, 'dirt')],
}
# the first wipe for the mid-sweep frame, in the device's Unity frame (mm): a short stroke across its first dirt spot
WIPES = {'phone': ((-24.0, 44.0), (2.0, 40.0)), 'watch': ((4.0, -10.0), (16.0, -5.0)), 'camera': ((10.0, -21.5), (34.0, -21.5))}
VIEW = {'phone': (24.0, 0.48), 'watch': (13.0, 0.42), 'camera': (26.0, 0.49)}    # FOV (a little in from the layout's 40), distance
# Half a stop down for the watch only: under this light with fixit_blender's Standard view (no tonemap) its white enamel
# clips (a third of the watch's box at 255 on two channels), and a clipped dial hides the coat on it. The game tonemaps; this
# is the review's light, not the game's. The phone and the camera clip nowhere.
EXPOSURE = {'watch': -0.5}


def dev_world(root, x_mm, z_mm, y_m=0.0):
    return root.matrix_world @ Vector(hl.to_blender((x_mm / 1000.0, y_m, z_mm / 1000.0)))


def stage_device(name, with_spots, prints, seed):
    fb.clear_scene()
    lights_and_world()
    bench_top()
    bs.build_mat()
    bs.review_textures(REPO)
    root, shown = device(name)
    made = []
    if with_spots:
        for k, ((x, z), size, kind) in enumerate(SPOTS[name]):
            c = dev_world(root, x, z)
            c.z = surface_at(c.x, c.y, shown)
            if kind == 'dirt':
                rgb, a = paint_dirt(seed * 31 + k)
            else:
                rgb, a = paint_smudge(seed * 31 + k, size, prints)
            img = spot_image('%s spot %d' % (name, k), rgb, a)
            made.append(decal('%s spot %d' % (name, k), c, size / 1000.0, img, kind == 'smudge', shown))
    return root, shown, made


def render(path, cam, exposure=0.0):
    # fixit_blender.render sets its own resolution_percentage (100), so the percentage goes into the size itself.
    bpy.context.scene.view_settings.exposure = exposure
    fb.render(path, cam, res=(RES[0] * PERCENT // 100, RES[1] * PERCENT // 100), samples=SAMPLES)
    return path


def wanted(k):
    return not ONLY or k in ONLY


def label_sheet(rows, path):
    from PIL import Image, ImageDraw, ImageFont
    ims = [[Image.open(p).convert('RGB') for p in r[1]] for r in rows]
    w, h = ims[0][0].size
    head = 46
    sheet = Image.new('RGB', (w * 3, head + (h + head) * len(rows)), (24, 24, 26))
    d = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.truetype(os.path.join(HERE, 'fonts', 'Inter-SemiBold.otf'), 26)
    except Exception:
        font = ImageFont.load_default()
    for c, title in enumerate(('Dirty: the coat over the whole body, and its spots',
                               'The first wipe, 0.25 s on: the wake opening',
                               'Clean: the coat swept off, the spots wiped')):
        d.text((c * w + 14, 10), title, fill=(235, 235, 235), font=font)
    for r, (label, _paths) in enumerate(rows):
        y = head + r * (h + head)
        d.text((14, y + 8), label, fill=(255, 210, 120), font=font)
        for c, im in enumerate(ims[r]):
            sheet.paste(im, (c * w, y + head))
    sheet.save(path)
    return path


rows = []
prints = load_prints()
for name, title in (('phone', 'The gunked phone (one of its 32 draws of places)'),
                    ('watch', 'The thrift watch (a draw: his "dusty and grimy on the entirety of the watch"; half a stop down: '
                              'its white dial clips at this light)'),
                    ('camera', "Grace's camera, Day 1 (her lens and film path, as authored)")):
    if not wanted(name):
        continue
    fov, dist = VIEW[name]
    rest = bs.PER_DEVICE[name]['rest_centre']
    paths = []
    for state in ('dirty', 'sweep', 'clean'):
        root, shown, spots = stage_device(name, state != 'clean', prints, seed=7)
        if state == 'dirty':
            coat(shown)
        elif state == 'sweep':
            (ax, az), (bx, bz) = WIPES[name]
            top = max((o.matrix_world @ v.co).z for o in shown for v in o.data.vertices)
            a, b = dev_world(root, ax, az), dev_world(root, bx, bz)
            a.z = b.z = top - 0.002
            coat(shown, sweep=(tuple(a), tuple(b)))
        cam = camera_at(rest, dist, fov)
        paths.append(render(os.path.join(OUT, '%s-%s.png' % (name, state)), cam, EXPOSURE.get(name, 0.0)))
    rows.append((title, paths))
    print(name, 'done')

if wanted('prints'):
    # The phone's print at the zoom's limit and beyond (FOV 7 at 0.45 m), the coat already swept: what the ridges look like.
    root, shown, spots = stage_device('phone', True, prints, seed=7)
    (x, z), _s, _k = SPOTS['phone'][1]
    c = dev_world(root, x, z)
    cd = bpy.data.cameras.new('Zoom')
    cd.sensor_fit = 'VERTICAL'
    cd.angle = math.radians(7.0)
    cam = bpy.data.objects.new('Zoom', cd)
    bpy.context.scene.collection.objects.link(cam)
    p = math.radians(PITCH)
    cam.location = c + Vector((0.0, 0.45 * math.cos(p), 0.45 * math.sin(p)))
    cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    render(os.path.join(OUT, 'prints-zoom.png'), cam)

if rows:
    print('sheet:', label_sheet(rows, os.path.join(OUT, 'bench-dirt-sheet.png')))
print('renders in', OUT)
