# Grace's walks through her new house and the room Ace has on his ways round, worked out from house.py on a 5 cm grid
# (shortest ways by A*, then pulled straight wherever she can see through). make_plan_cs.py writes her walks into the
# block-out's data; run this file on its own to print them:  python3 walks.py
import math, heapq
import house as H

G = 0.05
X0, Y0, X1, Y1 = -0.8, -0.4, H.W + 0.8, H.D + 2.6
NX, NY = int(round((X1 - X0) / G)), int(round((Y1 - Y0) / G))
GRACE_R, ACE_R = 0.30, 0.385          # her body; Ace's capsule with its skin (PlayerMovement.BodyRadius)
PLAN_R = GRACE_R + 0.04               # her ways keep 4 cm more than her body: the 5 cm grid's corners
WALK, STAIRS = 1.2, 0.85              # GraceAtHome.walkSpeed and stairsSpeed (m/s)
FIRST = math.hypot(H.stairs_first[0][1] - H.stairs_first[-1][0], H.half_landing[2])                     # 2.56 m up the slope
SECOND = math.hypot(H.stairs_second[0][1] - H.stairs_second[-1][0], H.UP - H.half_landing[2])          # 2.76 m
LANDING = H.half_landing[1] - H.half_landing[0]
# The steps from her stair foot onto the first tread and off the top tread onto her landing (0.4 and 0.25 m), at her walk:
# her ways walk them (GraceHomeWays.Route), so a run of the stairs counts them (GraceNight.StairsSeconds: the same sum).
ENDS = abs(H.stations['stair foot'][2] - H.stairs_first[0][1]) + abs(H.stations['stair top'][2] - H.stairs_second[-1][0])
STAIRS_S = FIRST / STAIRS + LANDING / WALK + SECOND / STAIRS + ENDS / WALK
# The scare: two treads down her upper flight from the top (the design's call 5).
SCARE_TREADS = 2
SCARE_S = abs(H.stations['stair top'][2] - H.stairs_second[-1][0]) / WALK + SCARE_TREADS * math.hypot(0.25, (H.UP - H.half_landing[2]) / len(H.stairs_second)) / STAIRS


def obstacles(storey):
    rects = []
    for (st, axis, at, a0, a1, gaps, kind) in H.walls:
        if st != storey: continue
        segs, cur = [], a0
        for g0, g1, gk in sorted(gaps):
            if g0 > cur: segs.append((cur, g0))
            if gk == 'window': segs.append((g0, g1))
            cur = g1
        if cur < a1: segs.append((cur, a1))
        t = H.WALL_T
        for s0, s1 in segs:
            if kind == 'ext':
                if axis == 'x': rects.append((-H.EXT_T, s0, 0, s1) if at == 0 else (H.W, s0, H.W + H.EXT_T, s1))
                else: rects.append((s0, -H.EXT_T, s1, 0) if at == 0 else (s0, H.D, s1, H.D + H.EXT_T))
            elif axis == 'x': rects.append((at - t / 2, s0, at + t / 2, s1))
            else: rects.append((s0, at - t / 2, s1, at + t / 2))
    rects += [tuple(f[2:6]) for f in H.furniture if f[0] == storey]
    if storey == 0:
        rects.append((0, H.void[1], H.STAIR, H.stairs_first[0][1]))          # the stairs, the first tread too (she climbs from its foot)
        rects += [(-0.8, H.D, -0.6, H.D + 2.6), (H.W + 0.6, H.D, H.W + 0.8, H.D + 2.6), (-0.8, H.D + 2.6, H.W + 0.8, H.D + 2.8)]
    else:
        rects.append((0, H.stairs_second[-1][1], H.STAIR + 0.03, H.void[3] + 0.03))   # the stairwell and its rail (the top tread is the landing's)
        rects.append((-0.8, H.D + H.EXT_T, H.W + 0.8, H.D + 2.8))
    return rects


def dist_rect(px, py, r):
    return math.hypot(max(r[0] - px, 0, px - r[2]), max(r[1] - py, 0, py - r[3]))


_grids = {}
def clearance_grid(storey):
    if storey in _grids: return _grids[storey]
    rects = obstacles(storey)
    cl = [[min(dist_rect(X0 + (i + .5) * G, Y0 + (j + .5) * G, r) for r in rects) for i in range(NX)] for j in range(NY)]
    _grids[storey] = cl
    return cl


def cell(p): return (min(NX - 1, max(0, int((p[0] - X0) / G))), min(NY - 1, max(0, int((p[1] - Y0) / G))))
def centre(c): return (X0 + (c[0] + .5) * G, Y0 + (c[1] + .5) * G)


def sees(cl, a, b, r):
    (x0, y0), (x1, y1) = centre(a), centre(b)
    n = max(1, int(math.hypot(x1 - x0, y1 - y0) / (G / 2)))
    return all(cl[c[1]][c[0]] >= r for c in (cell((x0 + (x1 - x0) * k / n, y0 + (y1 - y0) * k / n)) for k in range(n + 1)))


def path(storey, a, b, r=PLAN_R):
    """The shortest way from a to b on storey for a body of radius r: (points, metres), or (None, why)."""
    cl = clearance_grid(storey)
    s, g = cell(a), cell(b)
    for c in (s, g):
        if cl[c[1]][c[0]] < r: return None, 'no room at %.2f, %.2f (%.2f m clear)' % (*centre(c), cl[c[1]][c[0]])
    openq, gs, came = [(0, s)], {s: 0}, {}
    while openq:
        _, c = heapq.heappop(openq)
        if c == g: break
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)):
            n = (c[0] + dx, c[1] + dy)
            if not (0 <= n[0] < NX and 0 <= n[1] < NY) or cl[n[1]][n[0]] < r: continue
            ng = gs[c] + math.hypot(dx, dy)
            if ng < gs.get(n, 1e18):
                gs[n], came[n] = ng, c
                heapq.heappush(openq, (ng + math.hypot(g[0] - n[0], g[1] - n[1]), n))
    if g not in gs: return None, 'no way through'
    cells = [g]
    while cells[-1] != s: cells.append(came[cells[-1]])
    cells.reverse()
    keep, k = [cells[0]], 0
    while k < len(cells) - 1:
        m = len(cells) - 1
        while m > k + 1 and not sees(cl, cells[k], cells[m], r): m -= 1
        keep.append(cells[m]); k = m
    pts = [tuple(a)] + [centre(c) for c in keep[1:-1]] + [tuple(b)]
    return pts, sum(math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]) for i in range(len(pts) - 1))


# Her walks: (name, the step of her night that sets her off, the stations in order). Between floors she takes the stairs;
# 'the scare' is reached from the top, two treads down the second flight.
WALKS = [
    ('to the kettle', 'Tea', ['armchair', 'kettle']),
    ('back with her tea, by her window', 'Sit', ['kettle', 'window', 'armchair']),
    ('up to bed', 'Bed', ['armchair', 'bed']),
    ('a glass of water, and back to bed', 'Water', ['bed', 'sink', 'bed']),
    ('home on a Thursday, to the kettle', 'ComeHome', ['inside the front door', 'kettle']),
    ('to bed on a Thursday', 'Bed', ['kettle', 'bed']),
    ('the scare: out of bed to two treads down her stairs', 'Scare', ['bed', 'the scare']),
]


def walk(stations):
    """legs [(storey, floor height, points)], flat metres, seconds on the stairs, or raises."""
    legs, flat, stairs_s = [], 0.0, 0.0
    def go(storey, a, b):
        nonlocal flat
        pts, m = path(storey, a, b)
        if pts is None: raise ValueError('%s to %s: %s' % (a, b, m))
        flat += m
        floor = 0.0 if storey == 0 else H.UP
        if legs and legs[-1][0] == storey and legs[-1][2][-1] == tuple(a): legs[-1] = (storey, floor, legs[-1][2] + pts[1:])
        else: legs.append((storey, floor, pts))
    st, x, y = H.stations[stations[0]]
    here = (st, (x, y))
    for name in stations[1:]:
        if name == 'the scare':
            top = H.stations['stair top']
            go(1, here[1], top[1:]); stairs_s += SCARE_S
            here = None
            continue
        nst, nx, ny = H.stations[name]
        if nst != here[0]:
            out, inn = (H.stations['stair foot'], H.stations['stair top']) if here[0] == 0 else (H.stations['stair top'], H.stations['stair foot'])
            go(here[0], here[1], out[1:]); stairs_s += STAIRS_S
            go(nst, inn[1:], (nx, ny))
        else: go(nst, here[1], (nx, ny))
        here = (nst, (nx, ny))
    return legs, flat, stairs_s


def her_walks():
    out = []
    for name, step, stations in WALKS:
        legs, flat, stairs_s = walk(stations)
        out.append((name, step, legs, flat, stairs_s, flat / WALK + stairs_s))
    return out


def ace_clearances():
    """For each of Ace's ways: (name, the least room round its middle line in metres, where)."""
    out = []
    for (st, name, pts) in H.routes:
        rects, worst = obstacles(st), (9.0, None)
        for i in range(len(pts) - 1):
            (x0, y0), (x1, y1) = pts[i], pts[i + 1]
            n = max(1, int(math.hypot(x1 - x0, y1 - y0) / 0.02))
            for k in range(n + 1):
                p = (x0 + (x1 - x0) * k / n, y0 + (y1 - y0) * k / n)
                d = min(dist_rect(p[0], p[1], r) for r in rects)
                if d < worst[0]: worst = (d, p)
        out.append((name, worst[0], worst[1]))
    return out


if __name__ == '__main__':
    print('stairs, a whole run: %.2f s (flights %.2f + %.2f m at %.2f m/s, the half landing %.1f m at %.1f m/s)' % (STAIRS_S, FIRST, SECOND, STAIRS, LANDING, WALK))
    for name, step, legs, flat, stairs_s, seconds in her_walks():
        print('%-44s %-8s %5.1f m flat%s  %5.1f s' % (name, step, flat, ' + %.1f s of stairs' % stairs_s if stairs_s else '', seconds))
    for name, least, where in ace_clearances():
        print('Ace, %-24s least room %.2f m at %.2f, %.2f%s' % (name, least, where[0], where[1], '' if least >= ACE_R + 0.15 else '   <-- under %.2f' % (ACE_R + 0.15)))
