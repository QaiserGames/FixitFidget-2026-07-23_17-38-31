#!/usr/bin/env python3
"""The floor marker's ring, painted (8 Nov 2026, Round 6, Builder A; his call 2 of 7 Nov: "a GTA-style column of light,
gold, world-space"; his law: "everything i say must LOOK exceptional on both first person and isometric").

Writes Assets/Art/Resources/Marks/marker-ring.png, the texture on the marker's floor disc (FloorMarker.cs lays it on a
flat 1.4 x 1.4 m quad, 3 mm over the floor, under an open column of light 1.2 m across drawn by
Assets/Art/Resources/Marks/FloorMarker.shader). It is a PLACEHOLDER for his art (his words, 7 Nov: "I will be reworking on all
the artwork so make sure to have all those as placeholders"): drop a 256 x 256 RGBA PNG of the same name over it and the game
uses it, no step to run (Resources loads it by name; FloorMarker paints the same ring in code if the file is missing, with
these same numbers: keep the two alike). Listed in Docs/Studio/art-placeholders.md.

8 Nov 2026 (Fix A3, after run 2's photos; the director's review, /root/r6/reports/director-run2.md section 1): run 2's ring was
"a darker mustard line, (204,180,85) at its rim with +9 to +16 in red inside it"; the target's is pale gold, median
(228,201,123), brightest (242,218,144), "with a soft halo and a warm glow just inside the rim that lifts the floor by +50 to
+70 in red. At play size the target reads as a glowing gold disc and ours as a thin line round an unlit floor." So:

What it is, measured on the radius (1 = the quad's edge, 0.7 m on the floor):
  * THE RIM: pale gold, solid, its middle at RIM_MIDDLE (0.757, so 0.53 m on the floor: just inside the column's 0.6 m foot),
    a plateau RIM_HALF (0.036) each side, feathered over RIM_FEATHER (0.03) more. Its outer edge, 0.793 of the radius, is
    FloorMarker.RimOuter (0.555 m): what the feet rule and the roof's sight of it measure.
  * THE HALO outside the rim: HALO (0.40) alpha at the rim's outer edge, easing to nothing at the quad's edge (0.7 m), so the
    rim glows out over the floor instead of stopping at a drawn line (the target's soft halo).
  * THE WARM GLOW inside the rim: GLOW (0.45) alpha just inside the rim, easing down to GLOW_FLOOR (0.35) of that (0.16) by
    GLOW_FROM (0.25 of the radius) and holding it to the middle, so the inside of the ring reads as lit floor, never as a hole
    (run 2's 04b, the dark mat: "the ring's inside reads as a hole").
  * THE COLOUR: one hue, HUE (#FFC76D), the target's pale gold divided by its brightness. The shader draws it brighter than a
    picture can hold (FloorMarker's _Intensity: 1.6 from above, 1.35 in first person; the render target is HDR) and raises its
    alpha to a power per view (_GlowPower: 0.7 from above, 1.3 in first person), so after the café's post chain (exposure
    +0.2, Neutral, saturation +8: A2's model of it) the rim lands on about (232,207,131) from the roof and (228,201,122) in
    first person, and bare floor just inside it rises about +48 red from the roof (about +30 in first person).
The colour is straight (not premultiplied) alpha, sRGB, as a Unity sprite expects; the importer keeps it clamped, mipmapped,
anisotropic 8 (FloorMarkerSteps.cs). Run it with python3 -I; it needs numpy and Pillow. A review picture (pass a path) shows
the ring on dark and light floors at three sizes.
"""
import os
import sys

import numpy as np
from PIL import Image

SIZE = 256
HUE = (0xFF, 0xC7, 0x6D)
RIM_MIDDLE, RIM_HALF, RIM_FEATHER = 0.757, 0.036, 0.03
HALO = 0.40
GLOW, GLOW_FROM, GLOW_FLOOR = 0.45, 0.25, 0.35


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def paint(size=SIZE):
    y, x = np.mgrid[0:size, 0:size]
    cx = (x + 0.5) / size * 2.0 - 1.0
    cy = (y + 0.5) / size * 2.0 - 1.0
    r = np.sqrt(cx * cx + cy * cy)
    outer, inner = RIM_MIDDLE + RIM_HALF, RIM_MIDDLE - RIM_HALF
    # The rim: a plateau RIM_HALF each side of its middle, feathered RIM_FEATHER further.
    rim = 1.0 - smoothstep(RIM_HALF, RIM_HALF + RIM_FEATHER, np.abs(r - RIM_MIDDLE))
    # The halo: from the rim's outer edge out to the quad's edge (the target's soft halo).
    halo = HALO * (1.0 - smoothstep(outer, 1.0, r)) * (r >= RIM_MIDDLE)
    # The warm glow inside: full just inside the rim, GLOW_FLOOR of it from GLOW_FROM in to the middle.
    glow = GLOW * (GLOW_FLOOR + (1.0 - GLOW_FLOOR) * smoothstep(GLOW_FROM, inner, r)) * (r <= RIM_MIDDLE)
    alpha = np.clip(np.maximum(rim, np.maximum(halo, glow)), 0.0, 1.0)
    alpha[r > 1.0] = 0.0
    rgba = np.zeros((size, size, 4), dtype=np.uint8)
    rgba[..., 0] = HUE[0]
    rgba[..., 1] = HUE[1]
    rgba[..., 2] = HUE[2]
    rgba[..., 3] = np.round(alpha * 255.0).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def review(ring, path):
    """The ring over a dark floor and a pale one, at three sizes (from the roof, the bench's stand, a metre away)."""
    floors = [(0x3A, 0x33, 0x2E), (0xB8, 0xA6, 0x88), (0xEE, 0xEA, 0xE2)]
    sizes = [40, 120, 256]
    pad = 16
    width = sum(sizes) + pad * (len(sizes) + 1)
    height = max(sizes) + pad * 2
    sheet = Image.new("RGB", (width, height * len(floors)), (0, 0, 0))
    for row, floor in enumerate(floors):
        band = Image.new("RGB", (width, height), floor)
        xpos = pad
        for s in sizes:
            small = ring.resize((s, s), Image.LANCZOS)
            band.paste(small, (xpos, pad + (max(sizes) - s) // 2), small)
            xpos += s + pad
        sheet.paste(band, (0, row * height))
    sheet.save(path)


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    repo = os.path.abspath(os.path.join(here, "..", ".."))
    out = os.path.join(repo, "Assets", "Art", "Resources", "Marks", "marker-ring.png")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    ring = paint()
    ring.save(out)
    print(f"wrote {out} ({SIZE} x {SIZE} RGBA)")
    for arg in sys.argv[1:]:
        review(ring, arg)
        print(f"wrote the review sheet {arg}")


if __name__ == "__main__":
    main()
