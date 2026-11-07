"""
The bench's dirt, drawn (7 Nov 2026, Round 5 B2; his decision D12 A, approved 1 Nov and unlocked by his picks of 6 Nov).
numpy and Pillow, no Blender. Two things the game loads at run time from Resources:

  BT_GrimeDust.png      512 x 512 RGBA, tiling. The grime layer's dust (DeviceGrime): the dull, dusty coat that lies over the
                        whole body of a dirty device until the first wipe sweeps it off. His notes of 6 Nov (M08): "I would
                        prefer that the dust and the grime overall be entirely on the camera" / "dusty and grimy on the
                        entirety of the watch". Alpha is the dust's density: a soft cloud (two octaves of tiling noise), a
                        fine grain, grit (small dark specks) and lint (a few short light fibres); RGB is the dust's own
                        variation round white (the game tints it: DeviceGrime.DustTint), darker under grit, lighter on lint.
                        The tile covers 40 mm of a device (DeviceGrime.TileMetres): grit 0.15-0.5 mm, lint up to 6 mm.
                        Alpha is never sRGB-decoded, so the default texture import keeps the density as drawn.

  BT_Fingerprints.bytes  four prints, 256 x 256 each, 8-bit (one byte a texel: how much grease), for the smudge (GrimeSpot's
                        PaintSmudge). His note (M16): "The fingerprint also doesn't look good. It looks fake." E3's #5 says
                        why: concentric ovals (sin(d * 42)) read as a target, not a print's loops, at under 2 texels a ridge.
                        These are grown the way a real print's ridges run: an orientation field with a print's singular
                        points (a loop's core and delta, a whorl's two cores; Sherlock and Monro's zero-pole model), and a
                        field of noise filtered again and again along it with a Gabor filter at the ridges' own spacing
                        (0.47 mm, 9.5 texels at this size), so ridges flow, end and fork as real ones do. Then the finger's
                        pressure: an oval that presses harder on one side and fades at its edge, a few dry breaks, and a
                        faint film of grease between the ridges. A binary file, not a picture, so the game reads it whole
                        without an import setting (Read/Write) and without compression: "FPR1", uint16 width, height,
                        count, then count x width x height bytes, rows bottom to top (a texture's way).
                        BT_Fingerprints-preview.png is the same four prints to look at (not loaded; it goes to
                        Tools/Blender/out/, never into Resources, where Unity would import it as a texture).

Run:  python3 draw_bench_dirt.py [<resources folder>]
Default: Assets/Data/Resources/Bench/ under the repository this folder sits in (where the screw hole's decal is), else ./out/.
Deterministic: the same seeds draw the same pixels.
"""
import os
import struct
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
IN_REPO = os.path.basename(HERE) == 'Blender' and os.path.basename(os.path.dirname(HERE)) == 'Tools'
DEFAULT_OUT = (os.path.join(HERE, '..', '..', 'Assets', 'Data', 'Resources', 'Bench') if IN_REPO
               else os.path.join(HERE, 'out'))

DUST_PX = 512
PRINT_PX = 256
PRINTS = 4
RIDGE_PERIOD = 9.5          # texels: 0.47 mm at a print's 256 texels over 12.8 mm (a fingertip pressed flat is 12-16 mm)


# ----------------------------------------------------------------------------- tiling noise

def tiling_noise(n, octave_cycles, rng, falloff=1.6):
    """Noise that tiles: random Fourier coefficients up to `octave_cycles` cycles a tile, amplitude falling as f^-falloff,
    the inverse FFT's real part (periodic by construction), normalised to 0..1."""
    fx = np.fft.fftfreq(n) * n
    kx, ky = np.meshgrid(fx, fx)
    k = np.sqrt(kx * kx + ky * ky)
    amp = np.where((k > 0) & (k <= octave_cycles), np.power(np.maximum(k, 1e-6), -falloff), 0.0)
    phase = rng.uniform(0, 2 * np.pi, (n, n))
    spec = amp * np.exp(1j * phase)
    field = np.real(np.fft.ifft2(spec))
    field -= field.min()
    return field / max(1e-9, field.max())


def wrap_disc(canvas, cx, cy, r, value, mode='max'):
    """A soft disc of radius r (texels) at (cx, cy), wrapping round the tile's edges."""
    n = canvas.shape[0]
    rr = int(np.ceil(r + 1.5))
    ys = np.arange(int(cy) - rr, int(cy) + rr + 1)
    xs = np.arange(int(cx) - rr, int(cx) + rr + 1)
    X, Y = np.meshgrid(xs, ys)
    d = np.sqrt((X + .5 - cx) ** 2 + (Y + .5 - cy) ** 2)
    w = np.clip(1.0 - (d - (r - .6)) / 1.2, 0.0, 1.0) * value
    Yw, Xw = Y % n, X % n
    if mode == 'max':
        np.maximum.at(canvas, (Yw, Xw), w)
    else:
        np.add.at(canvas, (Yw, Xw), w)


# ----------------------------------------------------------------------------- the dust

def dust(path):
    rng = np.random.default_rng(20261107)
    n = DUST_PX
    cloud = 0.6 * tiling_noise(n, 6, rng, 1.4) + 0.4 * tiling_noise(n, 18, rng, 1.2)
    cloud = np.clip((cloud - 0.5) * 1.7 + 0.5, 0.0, 1.0)            # contrast: thick drifts and thin patches
    grain = tiling_noise(n, 140, rng, 0.4)
    grain = (grain - grain.mean()) / max(1e-6, grain.std())
    alpha = 0.30 + 0.48 * cloud + 0.07 * grain
    shade = np.ones((n, n))

    # grit: fine dark specks, more where the dust lies thick (few and small: many large ones read as spotted paint, not dust)
    grit = np.zeros((n, n))
    for _ in range(420):
        cx, cy = rng.uniform(0, n), rng.uniform(0, n)
        if rng.uniform() > 0.25 + 0.75 * cloud[int(cy) % n, int(cx) % n]:
            continue
        wrap_disc(grit, cx, cy, rng.uniform(0.7, 1.8), rng.uniform(0.45, 0.9))
    # lint: a few short light fibres, gently bent
    lint = np.zeros((n, n))
    for _ in range(26):
        x, y = rng.uniform(0, n), rng.uniform(0, n)
        a = rng.uniform(0, 2 * np.pi)
        bend = rng.uniform(-0.05, 0.05)
        length = rng.uniform(25, 75)
        w = rng.uniform(0.55, 0.95)
        for _s in range(int(length / 0.7)):
            wrap_disc(lint, x, y, w, 0.75)
            x += 0.7 * np.cos(a)
            y += 0.7 * np.sin(a)
            a += bend
    alpha = np.clip(alpha + 0.35 * grit + 0.30 * lint, 0.0, 1.0)
    shade = shade - 0.38 * grit + 0.10 * lint
    tint = 1.0 + 0.04 * (tiling_noise(n, 4, rng, 1.0) - 0.5)          # a little warmer here, cooler there
    rgb = np.stack([shade * tint, shade, shade * (2.0 - tint)], axis=-1)
    rgb = np.clip(rgb, 0.0, 1.0)

    from PIL import Image
    img = np.concatenate([rgb, alpha[..., None]], axis=-1)
    Image.fromarray((img * 255.0 + 0.5).astype(np.uint8), 'RGBA').save(path)
    return path, float(alpha.mean())


# ----------------------------------------------------------------------------- the prints

def orientation(kind, n, rng):
    """The ridges' direction (radians, mod pi) over an n x n field, by the zero-pole model, and the print's middle."""
    y, x = np.mgrid[0:n, 0:n].astype(np.float64) + 0.5
    c = n / 2.0
    rot = rng.uniform(-0.35, 0.35)
    if kind == 'whorl':
        # two cores (+1/2 each) and two deltas (-1/2 each) below them: round the cores the ridges run in rings (the deltas'
        # own pull adds the quarter turn that makes them rings, not spokes)
        c1 = (c + rng.uniform(-8, 8), c - 10 + rng.uniform(-4, 4))
        c2 = (c + rng.uniform(-8, 8), c + 10 + rng.uniform(-4, 4))
        theta = 0.5 * (np.arctan2(y - c1[1], x - c1[0]) + np.arctan2(y - c2[1], x - c2[0]))
        d1 = (c - 60 + rng.uniform(-10, 10), c + 70)
        d2 = (c + 60 + rng.uniform(-10, 10), c + 70)
        theta += -0.5 * (np.arctan2(y - d1[1], x - d1[0]) + np.arctan2(y - d2[1], x - d2[0]))
    else:
        side = 1.0 if kind == 'loop_r' else -1.0
        core = (c + side * rng.uniform(4, 14), c - 18 + rng.uniform(-6, 6))
        delta = (c - side * rng.uniform(42, 62), c + 46 + rng.uniform(-8, 8))
        theta = 0.5 * (np.arctan2(y - core[1], x - core[0]) - np.arctan2(y - delta[1], x - delta[0]))
    return np.mod(theta + rot, np.pi)


def gabor_bank(n, period, bins, sigma):
    """The FFTs of a Gabor filter (n x n, centred at the origin) for `bins` ridge directions: the wave runs ACROSS the ridges."""
    y, x = np.mgrid[0:n, 0:n].astype(np.float64)
    x = np.where(x > n / 2, x - n, x)
    y = np.where(y > n / 2, y - n, y)
    out = []
    for b in range(bins):
        phi = np.pi * b / bins                                    # the ridges' direction
        u = x * np.cos(phi + np.pi / 2) + y * np.sin(phi + np.pi / 2)   # across them
        g = np.exp(-(x * x + y * y) / (2 * sigma * sigma)) * np.cos(2 * np.pi * u / period)
        g -= g.mean()
        out.append(np.fft.fft2(g))
    return out


def grow_ridges(theta, rng, period=RIDGE_PERIOD, bins=16, rounds=14):
    """Noise filtered along the field again and again: the ridges grow out of it, with their endings and forks."""
    n = theta.shape[0]
    bank = gabor_bank(n, period, bins, 0.55 * period)
    img = rng.standard_normal((n, n))
    pos = theta / np.pi * bins
    lo = np.floor(pos).astype(int) % bins
    hi = (lo + 1) % bins
    t = pos - np.floor(pos)
    for _ in range(rounds):
        f = np.fft.fft2(img)
        resp = np.stack([np.real(np.fft.ifft2(f * k)) for k in bank], axis=0)
        rows, cols = np.indices((n, n))
        img = resp[lo, rows, cols] * (1 - t) + resp[hi, rows, cols] * t
        img = np.tanh(1.8 * img / max(1e-9, img.std()))
    return 0.5 + 0.5 * img                                         # 0 valley .. 1 ridge


def pressure(n, rng, partial):
    """Where the finger pressed: an oval (wider than tall when seen flat), heavier on one side, fading at its edge; a partial
    print is cut by the finger's edge (a soft straight boundary)."""
    y, x = np.mgrid[0:n, 0:n].astype(np.float64) + 0.5
    c = n / 2.0
    ax, ay = n * rng.uniform(0.34, 0.40), n * rng.uniform(0.42, 0.47)
    d = np.sqrt(((x - c) / ax) ** 2 + ((y - c) / ay) ** 2)
    edge = 1.0 + 0.06 * tiling_noise(n, 9, rng, 1.3) - 0.03
    p = np.clip((edge - d) / 0.22, 0.0, 1.0)
    p = p * p * (3 - 2 * p)
    lean = rng.uniform(0, 2 * np.pi)
    heavy = 0.68 + 0.32 * np.clip(((x - c) * np.cos(lean) + (y - c) * np.sin(lean)) / (0.8 * ax) + 0.5, 0.0, 1.0)
    p *= heavy
    dry = tiling_noise(n, 12, rng, 1.1)
    p *= np.clip(1.0 - np.clip((dry - 0.72) / 0.12, 0.0, 1.0) * 0.85, 0.0, 1.0)   # a few dry breaks
    if partial:
        a = rng.uniform(0, 2 * np.pi)
        s = (x - c) * np.cos(a) + (y - c) * np.sin(a)
        p *= np.clip((n * 0.12 - s) / (n * 0.07), 0.0, 1.0)
    return p


def soften(img):
    """A [1 2 1] / 4 blur each way (about 0.7 texel): ridges with soft shoulders."""
    k = np.array([0.25, 0.5, 0.25])
    pad = np.pad(img, 1, mode='edge')
    rows = k[0] * pad[:, :-2] + k[1] * pad[:, 1:-1] + k[2] * pad[:, 2:]
    return k[0] * rows[:-2, :] + k[1] * rows[1:-1, :] + k[2] * rows[2:, :]


def fingerprints(bytes_path, preview_path):
    rng = np.random.default_rng(611202611)
    n = PRINT_PX
    kinds = [('loop_r', False), ('whorl', False), ('loop_l', False), ('loop_r', True)]
    prints = []
    for kind, partial in kinds[:PRINTS]:
        theta = orientation(kind, n, rng)
        ridges = grow_ridges(theta, rng)
        p = pressure(n, rng, partial)
        # the print: the ridges where the finger pressed, a film of grease between them (a real print smears; crisp ridges on
        # clean glass read as an ink stamp, not grease), softened a texel (an oily ridge has no edge)
        grease = p * (0.30 + 0.70 * np.power(ridges, 1.3))
        grease = soften(grease)
        grease = grease / max(1e-6, grease.max())
        prints.append(grease)
    with open(bytes_path, 'wb') as fh:
        fh.write(b'FPR1')
        fh.write(struct.pack('<HHH', n, n, len(prints)))
        for g in prints:
            fh.write((np.flipud(g) * 255.0 + 0.5).astype(np.uint8).tobytes())    # rows bottom to top, as a texture's
    from PIL import Image
    sheet = np.ones((n, n * len(prints)))
    for i, g in enumerate(prints):
        sheet[:, i * n:(i + 1) * n] = 1.0 - 0.85 * g                              # dark grease on white, to look at
    Image.fromarray((sheet * 255.0 + 0.5).astype(np.uint8), 'L').save(preview_path)
    return bytes_path, [float(g.mean()) for g in prints]


def main(out, preview_dir):
    os.makedirs(out, exist_ok=True)
    os.makedirs(preview_dir, exist_ok=True)
    d, mean_a = dust(os.path.join(out, 'BT_GrimeDust.png'))
    # The preview is for eyes only: never inside Resources (Unity would import it as one more texture).
    f, means = fingerprints(os.path.join(out, 'BT_Fingerprints.bytes'), os.path.join(preview_dir, 'BT_Fingerprints-preview.png'))
    print('dust:', d, 'mean alpha %.3f' % mean_a)
    print('prints:', f, 'mean grease', ', '.join('%.3f' % m for m in means))


if __name__ == '__main__':
    target = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT)
    main(target, os.path.join(HERE, 'out') if target == os.path.abspath(DEFAULT_OUT) else target)
