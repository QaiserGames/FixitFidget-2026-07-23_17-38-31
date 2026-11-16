# The plan page's two drawings (ground.svg, upstairs.svg) from house.py:  python3 plan_svg.py  (writes them here)
import math
from house import *
S, M = 34.0, 26.0
def X(x): return M + x * S
def Y(y): return M + y * S
def rect(x0, y0, x1, y1, cls, rx=0):
    return f'<rect class="{cls}" x="{X(x0):.1f}" y="{Y(y0):.1f}" width="{(x1-x0)*S:.1f}" height="{(y1-y0)*S:.1f}" rx="{rx}"/>'
def line(x0, y0, x1, y1, cls):
    return f'<line class="{cls}" x1="{X(x0):.1f}" y1="{Y(y0):.1f}" x2="{X(x1):.1f}" y2="{Y(y1):.1f}"/>'
def text(x, y, s, cls, anchor='middle', rot=None):
    t = f' transform="rotate({rot} {X(x):.1f} {Y(y):.1f})"' if rot is not None else ''
    return f'<text class="{cls}" x="{X(x):.1f}" y="{Y(y):.1f}" text-anchor="{anchor}"{t}>{s}</text>'
def cone(cx, cy, facing, half, reach, clip, cls):
    pts = [(X(cx), Y(cy))] + [(X(cx + reach * math.cos(math.radians(facing - half + 2 * half * i / 24))),
                               Y(cy + reach * math.sin(math.radians(facing - half + 2 * half * i / 24)))) for i in range(25)]
    return f'<path class="{cls}" d="M ' + ' L '.join(f'{a:.1f} {b:.1f}' for a, b in pts) + f' Z" clip-path="url(#{clip})"/>'
def path(points, cls):
    return f'<path class="{cls}" d="M ' + ' L '.join(f'{X(a):.1f} {Y(b):.1f}' for a, b in points) + '" marker-end="url(#arrow)"/>'
def walls_of(storey):
    out = []
    for (st, axis, at, a0, a1, gaps, kind) in walls:
        if st != storey: continue
        cur = a0
        for g0, g1, gk in sorted(gaps):
            if g0 > cur: out.append(line(cur, at, g0, at, 'wall') if axis == 'y' else line(at, cur, at, g0, 'wall'))
            if gk == 'window': out.append(line(g0, at, g1, at, 'glass') if axis == 'y' else line(at, g0, at, g1, 'glass'))
            cur = g1
        if cur < a1: out.append(line(cur, at, a1, at, 'wall') if axis == 'y' else line(at, cur, at, a1, 'wall'))
    return out
CLS = {'cover': 'cover', 'tall': 'tall', 'seat': 'seat', 'furn': 'furn', 'tv': 'tall', 'mark': 'mark'}
def room_clip(storey, name, idp):
    for st, n, x0, y0, x1, y1 in rooms:
        if st == storey and n == name: return f'<clipPath id="{idp}"><rect x="{X(x0)}" y="{Y(y0)}" width="{(x1-x0)*S}" height="{(y1-y0)*S}"/></clipPath>'
    return ''
def floor_svg(storey):
    o = []
    clips = {0: [('FRONT ROOM', 'c0front'), ('KITCHEN', 'c0kitchen'), ('HALL', 'c0hall')], 1: [('HER BEDROOM', 'c1bed')]}[storey]
    o.append('<defs><marker id="arrow" viewBox="0 0 10 10" refX="7" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse"><path d="M0 0 L10 5 L0 10 z" class="arrowhead"/></marker>'
             + ''.join(room_clip(storey, n, i) for n, i in clips)
             + (f'<clipPath id="c0street"><rect x="{X(-0.6)}" y="{Y(D)}" width="{(W+1.2)*S}" height="{2.6*S}"/></clipPath>' if storey == 0 else '') + '</defs>')
    if storey == 0:
        o.append(rect(-0.6, D, W + 0.6, D + 2.6, 'street'))
        o.append(text(4.0, D + 2.25, 'her stoop, the pavement and her lamp post (lit)', 'small'))
        o.append(rect(0.3, D, 1.9, D + 0.7, 'stoop'))
        o.append(f'<circle class="lamp" cx="{X(7.6):.1f}" cy="{Y(D+1.1):.1f}" r="6"/>')
    o.append(rect(0, 0, W, D, 'floor'))
    o.append(rect(0, 0, HALL, D if storey == 0 else 10.9, 'hallfloor'))
    for (st, name, x, y, facing, half, reach) in her:
        if st != storey: continue
        clip = {'11:00 her armchair': 'c0front', '11:35 the kettle': 'c0kitchen', '12:03 her window': 'c0street', 'the scare': 'c0hall', '1:00 bed, her lamp on': 'c1bed'}[name]
        o.append(cone(x, y, facing, half, reach, clip, 'sight' + (' window' if 'window' in name else '')))
    if storey == 0:
        o.append(rect(0, 5.25, STAIR, 10.5, 'stair'))
        for y0, y1, h in stairs_first + stairs_second: o.append(line(0, y0, STAIR, y0, 'tread'))
        o.append(rect(0, half_landing[0], STAIR, half_landing[1], 'landing'))
        o.append(text(STAIR / 2, 9.85, 'up', 'tiny'))
    else:
        o.append(rect(*void, 'void'))
        o.append(text(STAIR / 2, 7.9, 'open', 'tiny', rot=-90))
        o.append(line(STAIR, 5.25, STAIR, 10.5, 'rail')); o.append(line(0, 10.5, STAIR, 10.5, 'rail'))
    for (st, name, x0, y0, x1, y1, h, kind) in furniture:
        if st == storey: o.append(rect(x0, y0, x1, y1, CLS[kind], 3 if kind in ('cover', 'seat') else 2))
    if storey == 0:
        for c in cupboards:
            if len(c) == 5: o.append(rect(c[0], c[1], c[2], c[3], 'mark', 2))
        o.append(text(6.6, 1.62, 'cups', 'tiny'))
        o.append(text(7.3, 11.6, 'TV', 'tiny', 'end'))
    else:
        for p in photos: o.append(rect(p[0] - 0.22, p[1], p[2], p[3], 'photo'))
        lx, ly = next((l[2], l[3]) for l in lamps if l[1] == 'her bedside lamp')
        o.append(f'<circle class="lampin" cx="{X(lx):.1f}" cy="{Y(ly):.1f}" r="6"/>')
    o += walls_of(storey)
    for (st, name, x, y, facing, half, reach) in her:
        if st != storey: continue
        o.append(f'<circle class="her" cx="{X(x):.1f}" cy="{Y(y):.1f}" r="7"/>')
        pos = {'11:00 her armchair': (6.45, 12.35, 'middle'), '11:35 the kettle': (3.95, 1.02, 'end'), '12:03 her window': (5.95, 13.68, 'start'),
               'the scare': (0.95, 7.45, 'start'), '1:00 bed, her lamp on': (4.8, 12.2, 'middle')}[name]
        o.append(text(pos[0], pos[1], name, 'herlbl', pos[2]))
    for (st, name, pts) in routes:
        if st == storey: o.append(path(pts, 'route'))
    for (st, name, x0, y0, x1, y1) in rooms:
        if st != storey: continue
        if name in ('HALL', 'LANDING'): o.append(text(1.75, 4.6 if name == 'HALL' else 3.4, name, 'room', rot=-90))
        elif name in ('BATH', 'BOX ROOM'): o.append(text((x0 + x1) / 2, y1 - 0.45, name, 'room'))
        elif name == 'KITCHEN': o.append(text(x0 + 0.3, y1 - 0.45, name, 'room', 'start'))
        else: o.append(text(x0 + 0.3, y0 + (1.15 if name == 'PHOTO ROOM' else 0.55), name, 'room', 'start'))
    if storey == 0:
        o.append(f'<path class="dim" d="M {X(0)} {Y(-0.45)} L {X(W)} {Y(-0.45)}"/>'); o.append(text(4.0, -0.6, '8.0 m', 'dimlbl'))
        o.append(f'<path class="dim" d="M {X(W+0.45)} {Y(0)} L {X(W+0.45)} {Y(D)}"/>'); o.append(text(W + 0.62, 7.0, '14.0 m', 'dimlbl', rot=90))
    w, h = M * 2 + (W + 1.2) * S, M * 2 + 16.6 * S
    label = 'Ground floor plan' if storey == 0 else 'Upstairs plan'
    return f'<svg class="plan" viewBox="{-0.7*S:.0f} 0 {w:.0f} {h:.0f}" role="img" aria-label="{label}">' + ''.join(o) + '</svg>'
open('ground.svg', 'w').write(floor_svg(0)); open('upstairs.svg', 'w').write(floor_svg(1))
print('ok')
