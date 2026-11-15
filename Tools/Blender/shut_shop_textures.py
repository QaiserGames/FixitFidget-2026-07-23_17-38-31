"""
The shut shop's two painted faces (14 Nov 2026; storyboard 1, step 2): SS_FasciaGhost.png and SS_LeaseBoard.png.

Drawn by the café's own sign painter (draw_cafe_textures: Sheet, set_line, wobble, painted, paint_on), because the
board over the door is the same board ACE'S CAFÉ is painted on later, by the same hand:

  SS_FasciaGhost   CF_Fascia's own layout (green ground, gold rule and diamonds, League Gothic capitals with their drop
                   shade), one owner earlier: a name of five letters, then ’S CAFÉ. The ’S CAFÉ is still there, weathered.
                   The name has been scraped off, letter by letter, down to the undercoat and the wood. Which name it was
                   is not in the picture: the story's names are Mansoor's and his sister's to give.
  SS_LeaseBoard    FOR LEASE, a 24 x 36 in agent's board: white on red, a key, a 555 number (the range kept for
                   fiction), and the agent's mark, a star in a ring.

  python Tools/Blender/shut_shop_textures.py Assets/Art/Textures/ShutShop
"""
import math
import os
import sys

import numpy as np
from PIL import ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import draw_cafe_textures as dc  # noqa: E402

FASCIA_W, FASCIA_H = 2.60, 0.55     # cafe_signs.fascia()
OLD_GREEN = '#3A7B60'               # the brand green after some summers
UNDERCOAT = '#92AC9C'               # what a scraper leaves: the grey-green undercoat
WOOD = '#AE9670'                    # and, where it bit, the board
OLD_CREAM = '#DDD6C3'
OLD_GOLD = '#B39A5E'

BOARD_W, BOARD_H = 0.604, 0.908     # shut_shop.lease_board()'s face (the board is 0.610 x 0.914)
LEASE_RED = '#B8483C'
BOARD_WHITE = '#F4F1EA'
INK = '#2B2724'


def draw_fascia_ghost(out_dir):
    W, H = FASCIA_W, FASCIA_H
    sh = dc.Sheet(W, H, (2048, 512))
    Hh, Ww = sh.H, sh.W
    yy, xx = np.mgrid[0:Hh, 0:Ww].astype(np.float32)
    img = dc.painted(sh, OLD_GREEN, 301, mottle=0.03, streak=0.03)

    # the old line, set as CF_Fascia sets ACE’S CAFÉ: five letters' room, then the tail that is still there
    cap, base, track = 0.320, 0.452, 0.11
    f = dc.font('lg', sh.p(cap))
    t_px = track * sh.p(cap)
    tail = '’S CAFÉ'
    letter_px = f.getlength('N')
    name_px = (letter_px + t_px) * 5
    tail_px = f.getlength(tail) + t_px * (len(tail) - 1)
    x0_px = (Ww - (name_px + tail_px)) / 2
    xt_px = x0_px + name_px
    cream, gold = sh.mask(), sh.mask()
    dc.set_line(cream, sh, tail, 'lg', cap, xt_px / sh.ppm, base, 'left', track=track)
    x0, x1 = x0_px / sh.ppm, (xt_px + tail_px) / sh.ppm
    rule = dc.rounded_rect_mask(sh, 0.026, 0.026, W - 0.026, H - 0.026, 0.020, 0.006, 302)
    d = ImageDraw.Draw(gold)
    for cx in (x0 - 0.115, x1 + 0.115):
        r, cy = sh.p(0.022), sh.p(base - cap / 2)
        d.polygon([(sh.p(cx), cy - r), (sh.p(cx) + r * 0.8, cy), (sh.p(cx), cy + r), (sh.p(cx) - r * 0.8, cy)], fill=255)
    a = dc.wobble(dc.arr(cream), sh, 0.5, 30, 304)
    worn = dc.smooth_noise((Hh, Ww), max(3, int(sh.p(0.006))), 305)
    img = dc.paint_on(img, dc.letter_shade(a, sh, 9, 9), '#1F5540', sh, 306, var=0.03)
    gm = np.maximum(rule, dc.wobble(dc.arr(gold), sh, 0.4, 30, 307))
    gm = gm * (1.0 - 0.65 * dc.smoothstep(0.05, 0.55, dc.smooth_noise((Hh, Ww), max(4, int(sh.p(0.03))), 308)))
    img = dc.paint_on(img, gm, OLD_GOLD, sh, 309, var=0.05)
    img = dc.paint_on(img, a * (1.0 - 0.42 * dc.smoothstep(0.42, 0.80, worn) * (0.55 + 0.45 * yy / Hh)), OLD_CREAM, sh, 310, var=0.03)

    # the name, scraped off letter by letter: five patches of blade strokes, heavier in each letter's middle
    top, bot = sh.p(base - cap - 0.014), sh.p(base + 0.014)
    density = np.zeros((Hh, Ww), np.float32)
    # each stroke of the blade starts and stops where it likes: the patches' sides wander row by row
    overshoot = dc.smooth_noise((Hh, Ww), (max(2, int(sh.p(0.005))), Ww * 4), 318, order=1) * letter_px * 0.20
    blotch = dc.smooth_noise((Hh, Ww), max(6, int(sh.p(0.045))), 319)
    for i in range(5):
        cx = x0_px + (letter_px + t_px) * i + letter_px / 2 + letter_px * 0.06 * math.sin(i * 2.4)
        half = letter_px * (0.52 + 0.06 * math.cos(i * 1.7))
        bx = dc.smoothstep(half + letter_px * 0.14, half - letter_px * 0.10, np.abs(xx - cx + overshoot * (1.0 + 0.4 * math.sin(i * 3.1))))
        lift = sh.p(0.010) * math.sin(i * 1.9)
        by = dc.smoothstep(0, sh.p(0.020), yy - top - lift) * dc.smoothstep(0, sh.p(0.020), bot + lift * 0.5 - yy)
        density = np.maximum(density, bx * by)
    density = np.clip(density * (0.80 + 0.30 * blotch) + 0.16 * dc.smooth_noise((Hh, Ww), max(4, int(sh.p(0.022))), 311) * (density > 0.02), 0, 1)
    stroke = dc.smooth_noise((Hh, Ww), (max(2, int(sh.p(0.0035))), max(8, int(sh.p(0.11)))), 312, order=1) * 0.5 + 0.5
    scraped = np.clip((density - 0.18 - stroke * 0.95) * 6.0, 0, 1)
    deep = scraped * dc.smoothstep(0.25, 0.60, dc.smooth_noise((Hh, Ww), max(4, int(sh.p(0.016))), 313)) * (density > 0.6)
    under = dc.rgb(UNDERCOAT)[None, None, :] * (1.0 + 0.05 * dc.smooth_noise((Hh, Ww), (max(2, int(sh.p(0.003))), max(8, int(sh.p(0.08)))), 314, order=1))[..., None]
    img = dc.mix(img, under, scraped * 0.92)
    img = dc.mix(img, dc.rgb(WOOD)[None, None, :] * (1.0 + 0.06 * dc.smooth_noise((Hh, Ww), (max(2, int(sh.p(0.002))), max(8, int(sh.p(0.05)))), 315, order=1))[..., None], deep * 0.9)
    flecks = scraped * dc.smoothstep(0.62, 0.80, dc.smooth_noise((Hh, Ww), max(2, int(sh.p(0.004))), 316)) * (density > 0.5)
    img = dc.mix(img, dc.rgb(OLD_CREAM), flecks * 0.85)                     # what is left of the letters: flecks of cream
    chatter = np.clip(dc.smooth_noise((Hh, Ww), (2, max(8, int(sh.p(0.05)))), 317, order=1), 0, 1)
    img = img * (1.0 - 0.07 * scraped * chatter)[..., None]

    # weather: rain down from the drip cap, the sun on the top half, the street's dirt along the bottom
    rain = dc.smooth_noise((Hh, Ww), (max(8, int(sh.p(0.32))), max(2, int(sh.p(0.006)))), 320, order=1)
    img = img * (1.0 - 0.09 * dc.smoothstep(0.40, 0.90, rain) * (1.0 - 0.6 * yy / Hh))[..., None]
    grey = img.mean(axis=2, keepdims=True)
    img = dc.mix(img, grey * 0.5 + img * 0.5 + 8.0, (0.05 + 0.07 * (1.0 - yy / Hh))[..., None] * np.ones((1, 1, 3), np.float32))
    img = img * (1.0 - 0.13 * dc.smoothstep(Hh - sh.p(0.055), Hh, yy))[..., None]
    return sh.save(img, os.path.join(out_dir, 'SS_FasciaGhost.png'))


def star(cx, cy, r, points=5, inner=0.42, turn=-90.0):
    out = []
    for i in range(points * 2):
        a = math.radians(turn + 180.0 * i / points)
        rr = r if i % 2 == 0 else r * inner
        out.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    return out


def draw_lease_board(out_dir):
    W, H = BOARD_W, BOARD_H
    sh = dc.Sheet(W, H, (1024, 1536))
    Hh, Ww = sh.H, sh.W
    yy, xx = np.mgrid[0:Hh, 0:Ww].astype(np.float32)
    P = sh.p
    img = dc.rgb(BOARD_WHITE)[None, None, :] * (1.0 + 0.012 * dc.smooth_noise((Hh, Ww), max(8, int(P(0.10))), 401))[..., None]
    red, white, ink, mark = sh.mask(), sh.mask(), sh.mask(), sh.mask()
    d = ImageDraw.Draw(red)
    d.rounded_rectangle([P(0.028), P(0.028), P(W - 0.028), P(0.580)], radius=P(0.018), fill=255)
    dc.set_line(white, sh, 'FOR', 'lg', 0.200, W / 2, 0.268, 'center', track=0.08)
    dc.set_line(white, sh, 'LEASE', 'lg', 0.200, W / 2, 0.522, 'center', track=0.08)
    # the key, in the board's red: a bow with its hole, a shaft, two wards
    k = ImageDraw.Draw(red)
    by, bx, br = 0.690, 0.262, 0.052
    k.ellipse([P(bx - br), P(by - br), P(bx + br), P(by + br)], fill=255)
    k.rectangle([P(bx + br - 0.008), P(by - 0.013), P(0.520), P(by + 0.013)], fill=255)
    k.rectangle([P(0.452), P(by + 0.010), P(0.474), P(by + 0.052)], fill=255)
    k.rectangle([P(0.494), P(by + 0.010), P(0.520), P(by + 0.066)], fill=255)
    hole = sh.mask()
    ImageDraw.Draw(hole).ellipse([P(bx - 0.022), P(by - 0.022), P(bx + 0.022), P(by + 0.022)], fill=255)
    # the agent's mark: a star in a ring
    m = ImageDraw.Draw(mark)
    mx, my, mr = 0.108, 0.690, 0.056
    m.ellipse([P(mx - mr), P(my - mr), P(mx + mr), P(my + mr)], outline=255, width=max(2, int(P(0.008))))
    m.polygon([(P(x), P(y)) for x, y in star(mx, my, 0.036)], fill=255)
    dc.set_line(ink, sh, '555 0142', 'lg', 0.074, W / 2, 0.858, 'center', track=0.10)
    line = dc.rounded_rect_mask(sh, 0.012, 0.012, W - 0.012, H - 0.012, 0.010, 0.0035, 402)

    r = np.clip(dc.wobble(dc.arr(red), sh, 0.3, 30, 403) - dc.arr(hole), 0, 1)
    fade = 1.0 + 0.05 * dc.smooth_noise((Hh, Ww), max(8, int(P(0.16))), 404)
    img = dc.mix(img, dc.rgb(LEASE_RED)[None, None, :] * fade[..., None], r)
    img = dc.paint_on(img, dc.wobble(dc.arr(white), sh, 0.3, 30, 405), BOARD_WHITE, sh, 406, var=0.01)
    img = dc.paint_on(img, np.maximum(dc.arr(ink), np.maximum(dc.arr(mark), line)), INK, sh, 407, var=0.02)
    # a season in a window: the top yellowed by the sun, a water mark creeping up from the bottom edge
    img = dc.mix(img, img * np.array([1.0, 0.975, 0.90], np.float32), (0.35 * (1.0 - yy / Hh))[..., None] * np.ones((1, 1, 3), np.float32))
    tide = dc.smoothstep(0.0, 1.0, (yy - (Hh - P(0.085) + P(0.03) * dc.smooth_noise((Hh, Ww), (max(4, int(P(0.02))), max(8, int(P(0.14)))), 408))) / P(0.02))
    img = img * (1.0 - 0.055 * tide)[..., None]
    return sh.save(img, os.path.join(out_dir, 'SS_LeaseBoard.png'))


def main(argv=None):
    argv = sys.argv[1:] if argv is None else argv
    out_dir = argv[0] if argv else os.path.join(HERE, '..', '..', 'Assets', 'Art', 'Textures', 'ShutShop')
    os.makedirs(out_dir, exist_ok=True)
    for fn in (draw_fascia_ghost, draw_lease_board):
        im = fn(out_dir)
        print(fn.__name__, im.size)


if __name__ == '__main__':
    main()
