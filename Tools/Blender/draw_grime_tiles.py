"""
The dirt's pictures as files he can replace (8 Nov 2026, Round 6 E; his 7 Nov verdict: "i just wanted more gunk on the items
so that the player really uses the tools ... when we do little small finger prints or small dust marks, its nice, but i would
like more of it, and for it to look better"; the round's rule 5: every picture a builder makes is a file he can replace, named
by what it is). numpy and Pillow, no Blender. Everything goes to Assets/Art/Grime/Resources/Grime/ (a Resources folder, so the
game loads each by its name at run time: DeviceGrime, GrimeSpot), each a PNG he overwrites with his own at the same name and
size.

FIX E2 (8 Nov 2026, the director's review of run 1, §2a, Fail): "The glass is gone ... a grey-mauve frost ... The specks are
finer and fainter, not more ... The prints have no ridges, even at 4x." His target (/root/r6/targets/dirt-target-full.jpg) is
dirt ON glass: the glass dark between the marks, crisp specks 2-4 px, white ridged prints. So Dust_Fine is now the specks
alone (crisp motes on nothing, with each speck's rank and a fine grain as data), and the prints carry crisp white ridges far
enough apart to read from the bench (about 1.2 mm on the device: 4 px at the close-up; a real print's 0.47 mm is 1.6 px there
and melts into the milky oval run 1 drew).

FIX E3 (8 Nov 2026, the director's review of run 2, §3a, Drift: "A starry sky. Hundreds of round white dots, 3-5 px ... about
three times the target's lint hairs"; "The gunk is faint. The target's dirt is two dense brown clumps with dark mottled centres
... Run 2's two dust patches are pale see-through stains with no dark core"; the fix: "a fifth of the big specks, as 2-3 px
squares at about +65; the patches dense brown with dark centres, like the target's"). His words (7 Nov): "i just wanted more
gunk on the items so that the player really uses the tools ... and for it to look better". So the dirt moves out of the sky of
dots and into the patches: Dust_Fine is SQUARES, 46 faint 0.7-0.9 mm ones (the target's crisp 2-3 px squares at the bench) and
420 tiny ones (1 px), where run 2 had 56 bright round 1-1.25 mm motes and 400 that the post chain blew up to 4 px; Lint is five
thin curled fibres a tile, not fourteen; Dust_Patch is a dense brown clump with a dark mottled centre and a fluffy edge. The
numbers were chosen on a mock calibrated on run 2's own frame (Fix E3's report): 0.59 specks per 100 px (the target's 0.54),
1.0 of 4 px or more per 1000 px (the target's 0.90; run 2's 4.81), standing +67 over the glass (the target's +67; run 2's +89).

  The coat's three tiles (DeviceGrime's "Dust coat" shader, box-projected over every part of a dirty device):
  Dust_Fine.png     512 x 512, tiles, covers 80 mm of a device, read as DATA (not sRGB). The specks: A the speck (crisp
                    SQUARES, axis-aligned so they lie square on a face: 46 of 0.7-0.95 mm at 0.28-0.36 and 420 of 0.19-0.28
                    mm at 0.6-0.8 a tile, nothing between them); R each speck's rank (when a tool's thinning takes it: 0.06
                    first .. 0.96 last; a Voronoi map, so the mips keep it); G a fine grain the film is modulated by on a dusty
                    body; B 1.
  Lint.png          512 x 512, tiles, covers 80 mm. Five thin pale fibres a tile (5-12 mm, gently curled arcs): from the
                    bench's close-up a phone shows about six, as his target does. A is the fibre, RGB its cream.
  Grime_Tint.png    256 x 256, tiles, covers 60 mm. A soft warm-brown cloud: the film's cloud (its sand on a body, its brown
                    where the shader gathers it at a part's edges and corners: the seam). RGB the brown, A the cloud.

  The spots' pictures (GrimeSpot composes each spot's own mask from these; a spot's mask is what the tool erases):
  Fingerprint_1..3.png   256 x 256. One print each (a right loop, a whorl, a left loop), grown the way a print's ridges run
                    (draw_bench_dirt.py's grower: an orientation field with the print's cores and deltas, noise filtered along
                    it with Gabor filters at the ridges' own spacing, the finger's pressure, dry breaks), at RIDGE_PERIOD
                    texels (GrimeSpot.PrintRidgeShare): crisp white ridge crests with clear glass between them (Fix E2), RGB a
                    cool white, A the grease. Upright, centred, the oval 0.45 of the square tall.
  Dust_Patch_1..2.png    128 x 128. A clump of dust (Fix E3, his target's): dense brown (A 0.8-0.97 in the body), a dark
                    mottled centre, a few darker flecks, and a fluffy fibrous edge. RGB warm brown, A density.
  Grime_Caked_1..2.png   128 x 128. Caked grime for a seam or a port: denser, darker, a crusty irregular edge and cracks.
                    RGB dark brown, A density (up to 0.95).

Run:  python3 draw_grime_tiles.py [<folder>]
Default: Assets/Art/Grime/Resources/Grime/ under the repository this folder sits in, else ./out/grime/. A preview sheet
(grime-tiles-preview.png) goes to Tools/Blender/out/, never into Assets. Deterministic: the same seeds draw the same pixels.
"""
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import draw_bench_dirt as bd  # noqa: E402  (the tiling noise, the print grower)

IN_REPO = os.path.basename(HERE) == 'Blender' and os.path.basename(os.path.dirname(HERE)) == 'Tools'
DEFAULT_OUT = (os.path.join(HERE, '..', '..', 'Assets', 'Art', 'Grime', 'Resources', 'Grime') if IN_REPO
               else os.path.join(HERE, 'out', 'grime'))

SPECKS_BIG, SPECKS_SMALL = 46, 420    # an 80 x 80 mm tile's specks (Fix E3: run 2's 56 + 400 round motes read as a starry sky)
BIG_SIDE, BIG_PEAK = (4.5, 6.0), (0.28, 0.36)      # texels (0.7-0.95 mm: 2-3 px at the bench) and their density: +65 over the glass
SMALL_SIDE, SMALL_PEAK = (1.2, 1.8), (0.60, 0.80)  # texels (0.19-0.28 mm: 1 px), the fine sprinkle the target shows close up
LINT_FIBRES, LINT_PEAK = 5, 0.45       # Fix E3: a third of run 2's fourteen, fainter (his target's six thin arcs on the phone)
RANK_LO, RANK_HI = 0.06, 0.96          # the specks' ranks: all show on an untouched coat, none on a wiped one (the shader)
RIDGE_PERIOD = 16.0                    # texels of a print's 256 (GrimeSpot.PrintRidgeShare = 16 / 256)
PRINT_WHITE = (0.90, 0.92, 0.95)       # a print's ridges: the light the grease catches, cool white


def save_rgba(path, rgb, alpha):
    img = np.concatenate([np.clip(rgb, 0, 1), np.clip(alpha, 0, 1)[..., None]], axis=-1)
    Image.fromarray((img * 255.0 + 0.5).astype(np.uint8), 'RGBA').save(path)


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def wrapped_distance(n, cx, cy):
    y, x = np.mgrid[0:n, 0:n].astype(np.float64) + 0.5
    dx = np.minimum(np.abs(x - cx), n - np.abs(x - cx))
    dy = np.minimum(np.abs(y - cy), n - np.abs(y - cy))
    return np.sqrt(dx * dx + dy * dy)


# ----------------------------------------------------------------------------- the coat's tiles

def dust_fine(path):
    """The coat's specks (Fix E3; the director's review of run 2: "Hundreds of round white dots, 3-5 px ... The target's specks
    are fine 2-3 px squares that only show up close"; the fix: "a fifth of the big specks, as 2-3 px squares at about +65").
    Run 2 measured 0.82 specks per 100 px, 4.81 of 4 px or more per 1000 px, +89 at their peak, against the target's 0.54, 0.90
    and +67: its 400 "small" 0.35-0.5 mm motes came out 4 px and more (the coat blends in the scene's linear light, so a bright
    mote's soft edge lifts a dark glass past the lab's +35, and the bench's light is about 1.35 x white on it). So each speck is
    now a SQUARE (axis-aligned in the tile, so square on the face it lies on), its edge texels covered by their share (crisp,
    no halo): SPECKS_BIG of 0.7-0.95 mm, faint (BIG_PEAK: about +65 over the dark glass, 2-3 px at the bench), and SPECKS_SMALL
    of 0.19-0.28 mm (1 px: the sprinkle that shows close up), an 80 mm tile at 6.4 texels a millimetre. On the mock calibrated
    on run 2's frame (Fix E3's report): 0.59 per 100 px, 1.00 of 4 px or more per 1000 px, +67 at their peak."""
    rng = np.random.default_rng(20261108)
    n = 512
    alpha = np.zeros((n, n))
    best = np.full((n, n), np.inf)
    rank_map = np.ones((n, n))
    y, x = np.mgrid[0:n, 0:n].astype(np.float64) + 0.5
    for big in [True] * SPECKS_BIG + [False] * SPECKS_SMALL:
        cx, cy = rng.uniform(0, n), rng.uniform(0, n)
        side = rng.uniform(*(BIG_SIDE if big else SMALL_SIDE))
        peak = rng.uniform(*(BIG_PEAK if big else SMALL_PEAK))
        dx = np.minimum(np.abs(x - cx), n - np.abs(x - cx))
        dy = np.minimum(np.abs(y - cy), n - np.abs(y - cy))
        half = side / 2.0
        covered = np.clip(half + 0.5 - dx, 0.0, 1.0) * np.clip(half + 0.5 - dy, 0.0, 1.0)   # the square's share of each texel
        alpha = np.maximum(alpha, covered * peak)
        # R: the nearest speck's rank at every texel (a Voronoi map, wrapping): a mip's average round a speck is its rank
        rank = rng.uniform(RANK_LO, RANK_HI)
        d = np.sqrt(dx * dx + dy * dy)
        nearer = d < best
        best = np.where(nearer, d, best)
        rank_map = np.where(nearer, rank, rank_map)
    grain = bd.tiling_noise(n, 280, rng, 0.35)
    grain = np.clip(0.5 + (grain - grain.mean()) / max(1e-6, 4.0 * grain.std()), 0.0, 1.0)
    rgb = np.stack([rank_map, grain, np.ones((n, n))], axis=-1)
    save_rgba(path, rgb, alpha)
    return float(alpha.mean()), SPECKS_BIG + SPECKS_SMALL


def lint(path):
    """An 80 mm tile at 6.4 texels a millimetre (Fix E3; the director: "about three times the target's lint hairs"): LINT_FIBRES
    thin pale fibres 5-12 mm long, a hair under 0.2 mm wide (1 px at the bench), gently curled into arcs as his target's are."""
    rng = np.random.default_rng(611)
    n = 512
    fibre = np.zeros((n, n))
    for _ in range(LINT_FIBRES):
        x, y = rng.uniform(0, n), rng.uniform(0, n)
        a = rng.uniform(0, 2 * np.pi)
        curl = rng.uniform(0.025, 0.05) * (1 if rng.uniform() < 0.5 else -1)   # an arc, never a loop (a loop reads as a hair)
        length = rng.uniform(30, 75)
        w = rng.uniform(0.5, 0.7)
        for s in range(int(length / 0.5)):
            bd.wrap_disc(fibre, x, y, w, 0.9)
            x += 0.5 * np.cos(a)
            y += 0.5 * np.sin(a)
            a += curl * 0.5
    alpha = np.clip(fibre, 0.0, 1.0) * LINT_PEAK
    rgb = np.stack([np.full((n, n), 0.93), np.full((n, n), 0.90), np.full((n, n), 0.82)], axis=-1)
    save_rgba(path, rgb, alpha)
    return int(LINT_FIBRES)


def grime_tint(path):
    """A 60 mm tile: a soft warm-brown cloud (the film's cloud; the shader gathers its brown at the part's edges)."""
    rng = np.random.default_rng(1108)
    n = 256
    cloud = 0.6 * bd.tiling_noise(n, 4, rng, 1.4) + 0.4 * bd.tiling_noise(n, 11, rng, 1.2)
    cloud = np.clip((cloud - 0.45) * 1.8 + 0.45, 0.0, 1.0)
    alpha = 0.15 + 0.85 * cloud
    r = 0.42 + 0.06 * (bd.tiling_noise(n, 6, rng, 1.0) - 0.5)
    rgb = np.stack([r, r * 0.80, r * 0.58], axis=-1)
    save_rgba(path, rgb, alpha)
    return float(alpha.mean())


# ----------------------------------------------------------------------------- the spots' pictures

def fingerprint(path, kind, seed, partial=False):
    """One print (Fix E2; the director: "prints show white ridges"; his target's faint ovals carry thin white ridge lines about
    4-5 px apart at the bench). The ridges at RIDGE_PERIOD texels (GrimeSpot lays the picture so they are 1.2 mm or more apart
    on the device), only their crests drawn (a third of the period: a line, not a band), no film between them (the clear glass
    is what makes a ridge read), no blur but one texel of anti-aliasing."""
    rng = np.random.default_rng(seed)
    n = 256
    theta = bd.orientation(kind, n, rng)
    ridges = bd.grow_ridges(theta, rng, period=RIDGE_PERIOD)
    p = bd.pressure(n, rng, partial)
    crest = smoothstep(0.66, 0.86, ridges)
    grease = bd.soften(p * crest)
    grease = grease / max(1e-6, grease.max())
    rgb = np.stack([np.full((n, n), PRINT_WHITE[0]), np.full((n, n), PRINT_WHITE[1]), np.full((n, n), PRINT_WHITE[2])], axis=-1)
    save_rgba(path, rgb, grease)
    return float(grease.mean())


def blob_edge(n, rng, base, wobble):
    y, x = np.mgrid[0:n, 0:n].astype(np.float64)
    u = (x + .5) / n - .5
    v = (y + .5) / n - .5
    r = np.sqrt(u * u + v * v)
    t = np.arctan2(v, u)
    p1, p2, p3 = rng.uniform(0, 6.28, 3)
    edge = base + wobble * (np.sin(2 * t + p1) + 0.85 * np.sin(3 * t + p2) + 0.6 * np.sin(5 * t + p3))
    return u, v, r, edge


def unit(a):
    return (a - a.min()) / (np.ptp(a) + 1e-9)


def dust_patch(path, seed):
    """A clump of dust (Fix E3; the director's review of run 2: "The target's dirt is two dense brown clumps with dark mottled
    centres ... Run 2's two dust patches are pale see-through stains with no dark core; the lower-left one barely separates
    from the glass"). Dense (A 0.8-0.97 in the body: the glass doesn't show through it), warm brown, a dark mottled centre with
    a few darker clumps and flecks, and a fluffy fibrous edge that thins into the glass. The colours are the albedo the bench
    lights at about 1.6 x (run 2's spots, measured): the body reads about (122,102,82) on the phone's glass and the centre about
    (98,78,58), his target's (Fix E3's report). The dirt's share near the rim is as run 2's patch's, so the clumsy hand's
    strokes don't move (the port: median 2-3, most 3-4)."""
    rng = np.random.default_rng(seed)
    n = 128
    y, x = np.mgrid[0:n, 0:n].astype(np.float64)
    u = (x + .5) / n - .5
    v = (y + .5) / n - .5
    r = np.sqrt(u * u + v * v)
    t = np.arctan2(v, u)
    p = rng.uniform(0, 6.28, 4)
    edge = 0.40 + 0.035 * (np.sin(2 * t + p[0]) + 0.8 * np.sin(3 * t + p[1]) + 0.5 * np.sin(5 * t + p[2]))
    # the fluffy edge: fibrous noise moves the edge in and out and thins the rim in wisps
    fine = unit(bd.tiling_noise(n, 24, rng, 0.8))
    wisp = unit(bd.tiling_noise(n, 14, rng, 1.0))
    reach = edge + 0.07 * (wisp - 0.5) + 0.05 * (fine - 0.5)
    body_in = smoothstep(reach + 0.03, reach - 0.12, r)
    fluff = smoothstep(0.30, 0.80, fine * 0.5 + wisp * 0.5)
    rim = (r > reach - 0.12) & (r < reach + 0.05)
    alpha = body_in * np.where(rim, 0.55 + 0.45 * fluff, 1.0)
    # the dark mottled centre and its clumps
    mott = unit(0.6 * bd.tiling_noise(n, 7, rng, 1.3) + 0.4 * bd.tiling_noise(n, 15, rng, 1.1))
    centre = smoothstep(0.30, 0.04, r + 0.06 * (mott - 0.5))
    clumps = smoothstep(0.55, 0.80, mott) * smoothstep(0.36, 0.12, r)
    dark = np.clip(0.75 * centre + 0.55 * clumps, 0, 1)
    alpha = alpha * (0.80 + 0.15 * smoothstep(0.2, 0.8, mott))
    alpha = np.clip(alpha + 0.12 * dark * body_in, 0, 0.97)
    # colour: a lighter fringe, a mottled body, the dark centre
    k_body = smoothstep(reach - 0.02, reach - 0.14, r)[..., None]
    m2 = unit(bd.tiling_noise(n, 10, rng, 1.2))[..., None]
    body_rgb = np.array([0.43, 0.34, 0.22]) * (1 - m2) + np.array([0.36, 0.27, 0.16]) * m2
    rgb = np.array([0.47, 0.38, 0.25]) * (1 - k_body) + body_rgb * k_body
    rgb = rgb * (1 - dark[..., None]) + np.array([0.24, 0.17, 0.08]) * dark[..., None]
    grain = bd.tiling_noise(n, 40, rng, 0.5)
    grain = (grain - grain.mean()) / (grain.std() + 1e-9)
    rgb = np.clip(rgb * (1 + 0.04 * grain[..., None]), 0, 1)
    flecks = np.zeros((n, n))
    for _ in range(18):
        cx, cy = (rng.uniform() - .5) * .8, (rng.uniform() - .5) * .8
        if cx * cx + cy * cy > .16:
            continue
        bd.wrap_disc(flecks, (cx + .5) * n, (cy + .5) * n, rng.uniform(0.8, 1.8), 0.8)
    rgb = rgb * (1 - flecks[..., None] * 0.6) + np.array([0.18, 0.13, 0.08]) * flecks[..., None] * 0.6
    alpha = np.clip(np.maximum(alpha, flecks * 0.9 * body_in), 0, 0.97)
    alpha[alpha < 0.03] = 0
    save_rgba(path, rgb, alpha)
    return float(alpha.mean())


def grime_caked(path, seed):
    """Caked grime: denser and darker, a crusty edge, cracks where it dried."""
    rng = np.random.default_rng(seed)
    n = 128
    u, v, r, edge = blob_edge(n, rng, 0.40, 0.05)
    inside = smoothstep(edge, edge - 0.06, r)
    crust = bd.tiling_noise(n, 9, rng, 1.1)
    cracks = bd.tiling_noise(n, 22, rng, 0.9)
    cracked = smoothstep(0.78, 0.86, cracks)              # thin bright lines: the dry mud's cracks
    alpha = inside * (0.72 + 0.23 * crust) * (1 - 0.55 * cracked)
    alpha = np.clip(alpha, 0, 0.95)
    dark = np.array([0.20, 0.16, 0.12])
    mid = np.array([0.33, 0.27, 0.20])
    k = crust[..., None]
    rgb = dark * (1 - k) + mid * k
    rgb = rgb * (1 - cracked[..., None] * 0.3) + np.array([0.45, 0.40, 0.33]) * cracked[..., None] * 0.3
    save_rgba(path, rgb, alpha)
    return float(alpha.mean())


# ----------------------------------------------------------------------------- the sheet

def preview(folder, out_png):
    names = ['Dust_Fine', 'Lint', 'Grime_Tint', 'Fingerprint_1', 'Fingerprint_2', 'Fingerprint_3',
             'Dust_Patch_1', 'Dust_Patch_2', 'Grime_Caked_1', 'Grime_Caked_2']
    tiles = []
    for name in names:
        im = Image.open(os.path.join(folder, name + '.png')).convert('RGBA')
        if name == 'Dust_Fine':
            # data, not a picture: shown as the shader draws it (its specks in grey-white over the glass)
            a = np.asarray(im)[..., 3]
            im = Image.fromarray(np.dstack([np.full_like(a, 224), np.full_like(a, 222), np.full_like(a, 214), a]), 'RGBA')
        im = im.resize((256, 256), Image.LANCZOS)
        # over the phone's dark glass, as on the bench (his target's (74,97,133))
        back = Image.new('RGBA', (256, 256), (74, 97, 133, 255))
        back.alpha_composite(im)
        tiles.append(back.convert('RGB'))
    sheet = Image.new('RGB', (256 * 5, 256 * 2), (30, 30, 30))
    for i, t in enumerate(tiles):
        sheet.paste(t, ((i % 5) * 256, (i // 5) * 256))
    sheet.save(out_png)


def main(out, preview_dir):
    os.makedirs(out, exist_ok=True)
    os.makedirs(preview_dir, exist_ok=True)
    mean, count = dust_fine(os.path.join(out, 'Dust_Fine.png'))
    print('Dust_Fine: %d specks a tile, mean alpha %.4f' % (count, mean))
    print('Lint fibres %d' % lint(os.path.join(out, 'Lint.png')))
    print('Grime_Tint mean alpha %.3f' % grime_tint(os.path.join(out, 'Grime_Tint.png')))
    for i, (kind, seed, partial) in enumerate([('loop_r', 611202611, False), ('whorl', 611202612, False), ('loop_l', 611202613, True)]):
        print('Fingerprint_%d mean grease %.3f' % (i + 1, fingerprint(os.path.join(out, 'Fingerprint_%d.png' % (i + 1)), kind, seed, partial)))
    for i in range(2):
        print('Dust_Patch_%d mean alpha %.3f' % (i + 1, dust_patch(os.path.join(out, 'Dust_Patch_%d.png' % (i + 1)), 71 + i)))
        print('Grime_Caked_%d mean alpha %.3f' % (i + 1, grime_caked(os.path.join(out, 'Grime_Caked_%d.png' % (i + 1)), 91 + i)))
    preview(out, os.path.join(preview_dir, 'grime-tiles-preview.png'))
    print('preview:', os.path.join(preview_dir, 'grime-tiles-preview.png'))


if __name__ == '__main__':
    target = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT)
    main(target, os.path.join(HERE, 'out'))
