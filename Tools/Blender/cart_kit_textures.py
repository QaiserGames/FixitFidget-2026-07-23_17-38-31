"""
The cart's two painted faces (14 Nov 2026, the spine's cart scene): CT_NameBoard.png and CT_Slate.png.

Drawn by the café's own sign painter (draw_cafe_textures: Sheet, set_line, wobble, painted, paint_on, chalk), so the
cart's board and the shop's fascia are the same hand: League Gothic capitals letter-spaced as on CF_Fascia, the gold
diamonds either side of the name, one Yellowtail accent line, and on the slate the A-frame's own words.

  python Tools/Blender/cart_kit_textures.py Assets/Art/Textures/Cart
"""
import os
import sys

import numpy as np
from PIL import ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import draw_cafe_textures as dc  # noqa: E402

BOARD_W, BOARD_H = 1.30, 0.34      # metres: cart_kit.py's lettered board
SLATE_W, SLATE_H = 0.34, 0.38
BOARD_CREAM = '#F2EBDD'
SHADE = '#CDBE9C'                  # the drop shade on cream: the cream, much darker
TERRACOTTA = '#B4633C'             # DC_Terracotta


def draw_name_board(out_dir):
    """CT_NameBoard: cream board, ACE'S in the fascia's green capitals with its drop shade and gold diamonds."""
    W, H = BOARD_W, BOARD_H
    sh = dc.Sheet(W, H, (2048, 512))
    img = dc.painted(sh, BOARD_CREAM, 901, mottle=0.012, streak=0.016)
    pin = dc.rounded_rect_mask(sh, 0.018, 0.018, W - 0.018, H - 0.018, 0.014, 0.0045, 902)
    name, small, script, gold = sh.mask(), sh.mask(), sh.mask(), sh.mask()
    x0, x1 = dc.set_line(name, sh, 'ACE’S', 'lg', 0.168, 0.335, 0.262, 'center', track=0.11)
    d = ImageDraw.Draw(gold)
    for cx in (x0 - 0.062, x1 + 0.062):               # the fascia's diamonds, on the capitals' middle
        r, cy = sh.p(0.016), sh.p(0.262 - 0.084)
        d.polygon([(sh.p(cx), cy - r), (sh.p(cx) + r * 0.8, cy), (sh.p(cx), cy + r), (sh.p(cx) - r * 0.8, cy)], fill=255)
    dc.set_line(small, sh, 'COFFEE & REPAIRS', 'lg', 0.062, 0.925, 0.158, 'center', track=0.12)
    dc.set_line(script, sh, 'Fixed while you wait', 'yt', 0.064, 0.915, 0.258, 'center')
    a = dc.wobble(dc.arr(name), sh, 0.5, 30, 903)
    img = dc.paint_on(img, dc.letter_shade(a, sh, 6, 6), SHADE, sh, 904, var=0.03)
    img = dc.paint_on(img, pin, dc.GREEN, sh, 905, var=0.03)
    img = dc.gold_paint(img, dc.wobble(dc.arr(gold), sh, 0.4, 30, 906), sh, 907)
    img = dc.paint_on(img, a, dc.GREEN, sh, 908, var=0.02)
    img = dc.paint_on(img, dc.wobble(dc.arr(small), sh, 0.35, 20, 909), dc.GREEN, sh, 910, var=0.02)
    img = dc.paint_on(img, dc.wobble(dc.arr(script), sh, 0.35, 20, 911), TERRACOTTA, sh, 912, var=0.03)
    return sh.save(img, os.path.join(out_dir, 'CT_NameBoard.png'))


def draw_slate(out_dir):
    """CT_Slate: chalk on slate, the price and the A-frame's line."""
    W, H = SLATE_W, SLATE_H
    sh = dc.Sheet(W, H, (1024, 1024))
    img = dc.rgb(dc.SLATE)[None, None, :] * (1.0 + 0.04 * dc.smooth_noise((sh.H, sh.W), int(sh.p(0.10)), 921))[..., None]
    smear = np.clip(dc.smooth_noise((sh.H, sh.W), (int(sh.p(0.04)), int(sh.p(0.20))), 922), 0, 1) * 0.05
    img = dc.mix(img, dc.rgb(dc.CHALK), smear)
    m, rule = sh.mask(), sh.mask()
    dc.set_line(m, sh, 'COFFEE', 'lg', 0.052, W / 2, 0.088, 'center', track=0.14)
    dc.set_line(m, sh, '$3', 'lg', 0.092, W / 2, 0.212, 'center', track=0.04)
    d = ImageDraw.Draw(rule)
    d.line([sh.p(0.070), sh.p(0.236), sh.p(W - 0.070), sh.p(0.236)], fill=255, width=int(sh.p(0.0035)))
    dc.set_line(m, sh, 'Bring us the', 'yt', 0.040, W / 2, 0.292, 'center')
    dc.set_line(m, sh, 'broken thing.', 'yt', 0.040, W / 2, 0.346, 'center')
    a = dc.chalk(dc.arr(m), sh, 923, coverage=0.97)
    ar = dc.chalk(dc.arr(rule), sh, 924, coverage=0.97)
    from scipy import ndimage
    dust = ndimage.gaussian_filter(np.maximum(a, ar), sh.p(0.003)) * 0.12
    img = dc.mix(img, dc.rgb(dc.CHALK), np.clip(dust, 0, 1))
    img = dc.mix(img, dc.rgb('#E8E4DA'), a)
    img = dc.mix(img, dc.rgb('#E2A33E'), ar)
    return sh.save(img, os.path.join(out_dir, 'CT_Slate.png'))


def main(argv=None):
    out = (argv or sys.argv[1:] or ['Assets/Art/Textures/Cart'])[0]
    os.makedirs(out, exist_ok=True)
    for f in (draw_name_board, draw_slate):
        im = f(out)
        print(f.__name__, im.size)


if __name__ == '__main__':
    main()
