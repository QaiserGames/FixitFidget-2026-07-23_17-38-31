"""
THE FURNITURE RULES' PYTHON TWIN (7 Nov 2026, Round 4 F; his D2 A of 1 Nov and l4 a of 6 Nov)

Assets/Scripts/FurnitureRules.cs line for line, in Python, on the café as data: the same numbers the Edit-mode check
(Assets/Editor/FurnitureRulesCheck.cs) holds, READ FROM THAT FILE (its FixedSolids, Waiting, Queue, Stations,
RepairBarStands, Door, AceStart, Own, the kinds and the Sheets), so the check and the twin can never hold two cafés.
The first twin (Designer F, 23 Oct, /root/review23/mockups/src/arrange_placement.py) lived outside the repo; this one
lives here, beside the code it mirrors.

Why it exists: Unity can't run in the cloud, and every number a lab expects (which spot is green, how many places the
guards reach, where Arrange's first ghost waits, how many bistros cram in) must be known before his Mac runs the lab.
It mimics the C#'s single-precision arithmetic (UnityEngine.Bounds keeps a centre and extents in floats, so .min and
.max are float sums; Quaternion * Vector3 is Unity's own formula), and it has both rule sets:
  rules='old'  the rules as built on 24-26 Oct (R1 with three aprons, R2, R3 the aisle, R4 people's places, R5, R6a,
               R6b refusing), to prove the port: it must give every number the old check expected;
  rules='new'  D2 A: R2 the gap, R5 a seat's room (for every seat and waiting spot, at the seat's own 0.40 m), R6a
               every place reached; the floor and the queue's clear zone kept; R3 and the other aprons gone; R6b a
               yellow warning ("Tight for Ace"), placed anyway; a flat piece (a rug) walked over; a piece's own seats
               judged in its own frame (a turned piece's chairs never block their own seats), every other rule on the
               turned boxes' bounding boxes (eighth turns: conservative and honest).

Run it:  python3 Tools/Furniture/furniture_rules.py            (proves the old numbers, then prints the new ones)
         python3 Tools/Furniture/furniture_rules.py --json out.json   (the new numbers as data, for the report)
"""
import json
import math
import os
import re
import sys

import numpy as np
from scipy import ndimage

F = np.float32
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, '..', '..'))
CHECK_CS = os.path.join(REPO, 'Assets', 'Editor', 'FurnitureRulesCheck.cs')

# ============================================================================= single-precision vectors and boxes


def v3(x, y, z):
    return np.array([x, y, z], dtype=np.float32)


class Bounds:
    """UnityEngine.Bounds: a centre and extents in floats; min and max are computed (centre -/+ extents)."""
    __slots__ = ('c', 'e')

    def __init__(self, c, e):
        self.c = np.asarray(c, dtype=np.float32)
        self.e = np.asarray(e, dtype=np.float32)

    @staticmethod
    def minmax(mn, mx):
        mn, mx = np.asarray(mn, dtype=np.float32), np.asarray(mx, dtype=np.float32)
        e = (mx - mn) * F(0.5)
        return Bounds(mn + e, e)

    @staticmethod
    def at(centre, size):
        return Bounds(np.asarray(centre, dtype=np.float32), np.asarray(size, dtype=np.float32) * F(0.5))

    @property
    def min(self):
        return self.c - self.e

    @property
    def max(self):
        return self.c + self.e

    @property
    def size(self):
        return self.e * F(2)

    def encapsulate(self, p):
        p = np.asarray(p, dtype=np.float32)
        return Bounds.minmax(np.minimum(self.min, p), np.maximum(self.max, p))

    def __repr__(self):
        a, b = self.min, self.max
        return 'B(x %.3f..%.3f, y %.3f..%.3f, z %.3f..%.3f)' % (a[0], b[0], a[1], b[1], a[2], b[2])


def B(x0, x1, y0, y1, z0, z1):
    return Bounds.minmax(v3(x0, y0, z0), v3(x1, y1, z1))


def euler_y(yaw):
    """Quaternion.Euler(0, yaw, 0): (0, sin(yaw/2), 0, cos(yaw/2)) in floats."""
    half = F(math.radians(float(F(yaw)))) * F(0.5)
    return F(0.0), F(math.sin(half)), F(0.0), F(math.cos(half))


def turn(q, p):
    """Unity's Quaternion * Vector3, in floats."""
    x, y, z, w = q
    n1, n2, n3 = x * F(2), y * F(2), z * F(2)
    n4, n5, n6 = x * n1, y * n2, z * n3
    n7, n8, n9 = x * n2, x * n3, y * n3
    n10, n11, n12 = w * n1, w * n2, w * n3
    px, py, pz = F(p[0]), F(p[1]), F(p[2])
    rx = (F(1) - (n5 + n6)) * px + (n7 - n12) * py + (n8 + n11) * pz
    ry = (n7 + n12) * px + (F(1) - (n4 + n6)) * py + (n9 - n10) * pz
    rz = (n8 - n11) * px + (n9 + n10) * py + (F(1) - (n4 + n5)) * pz
    return np.array([rx, ry, rz], dtype=np.float32)


def to_world_box(local, pivot, yaw):
    """PlacedPiece.ToWorld(Bounds): the world box round the local box's eight corners turned (exact for quarter turns)."""
    q = euler_y(yaw)
    mn, mx = local.min, local.max
    pivot = np.asarray(pivot, dtype=np.float32)
    b = Bounds(pivot + turn(q, mn), v3(0, 0, 0))
    for i in range(1, 8):
        c = v3(mn[0] if (i & 1) == 0 else mx[0], mn[1] if (i & 2) == 0 else mx[1], mn[2] if (i & 4) == 0 else mx[2])
        b = b.encapsulate(pivot + turn(q, c))
    return b


def to_world_point(local, pivot, yaw):
    return np.asarray(pivot, dtype=np.float32) + turn(euler_y(yaw), local)


def flat(p, b):
    """FurnitureRules.Flat: a point's flat distance from a box (0 inside)."""
    mn, mx = b.min, b.max
    dx = max(mn[0] - F(p[0]), F(0), F(p[0]) - mx[0])
    dz = max(mn[2] - F(p[2]), F(0), F(p[2]) - mx[2])
    return F(math.sqrt(float(dx * dx + dz * dz)))


def flat_points(a, b):
    dx, dz = F(a[0]) - F(b[0]), F(a[2]) - F(b[2])
    return F(math.sqrt(float(dx * dx + dz * dz)))


def gap(a, b):
    """FurnitureRules.Gap: 0 touching, negative overlapping (the overlap's smaller depth)."""
    dx = max(a.min[0] - b.max[0], b.min[0] - a.max[0])
    dz = max(a.min[2] - b.max[2], b.min[2] - a.max[2])
    if dx < 0 and dz < 0:
        return max(dx, dz)
    if dx >= 0 and dz >= 0:
        return F(math.sqrt(float(dx * dx + dz * dz)))
    return max(dx, dz)


def around(p, r):
    return Bounds.at(v3(p[0], .02, p[2]), v3(2 * r, .04, 2 * r))


# ============================================================================= the numbers (FurnitureRules.cs)

Grid = F(.25)
RoomX0, RoomX1, RoomZ0, CounterFront = F(-7.4), F(7.4), F(.1), F(13.3)
WestWall, EastWall, WestWallYaw, EastWallYaw = F(-7.40), F(7.40), F(90), F(270)
Eps = F(.001)
FreeMargin = F(.10)
LaneX0, LaneX1, LaneZ0, LaneZ1, QueueWalkHalf = F(-1), F(1), F(-1.2), F(12.5), F(.6)
KeepSeat, KeepWaiting, KeepQueue, KeepDoor = F(.75), F(.80), F(.90), F(1.0)
NavMargin, SeatClaim, SeatToWaiting, SeatToQueue = F(.40), F(.70), F(1.05), F(.90)
Walker, SampleReach = F(.35), F(.22)
BodyEnvelope, GuardPad, Reach = F(.65), F(.03), F(2.05)
RouteStep, RouteMinX, RouteMinZ, RouteCols, RouteRows = F(.10), F(-7.3), F(-2.0), 147, 200
GuardStep, GuardMinX, GuardMinZ, GuardCols, GuardRows = F(.20), F(-7.2), F(-3.8), 73, 109
FlatTop = F(.06)   # Tall(): taller than a rug or a mat

# (x0, x1, z0, verdict, words): the old three aprons; the new rules keep the queue's alone
APRONS_OLD = [(-2.6, 2.6, 11.3, 'QueueApron', 'Keep the queue clear'),
              (4.6, 7.4, 11.3, 'AceWay', "Keep Ace's way from the counter clear"),
              (-5.9, -2.5, 11.6, 'RepairBar', 'Keep the repair bar clear')]
APRONS_NEW = APRONS_OLD[:1]


def tall(b):
    return b.max[1] > FlatTop


# ============================================================================= the café as data (read from the check)


def _floats(s):
    return [float(x.rstrip('f')) for x in re.findall(r'-?\d+(?:\.\d+)?f?', s)]


def _block(text, start_pattern):
    """The text of a C# initialiser from its declaration to the matching close (braces or the statement's end)."""
    m = re.search(start_pattern, text)
    if not m:
        raise ValueError('not found: ' + start_pattern)
    i = m.end()
    depth = 0
    started = False
    for j in range(i, len(text)):
        ch = text[j]
        if ch in '({':
            depth += 1
            started = True
        elif ch in ')}':
            depth -= 1
        elif ch == ';' and depth == 0 and started:
            return text[i:j]
    raise ValueError('unterminated: ' + start_pattern)


def _boxes(s):
    return [B(*_floats(m)) for m in re.findall(r'\bB\(([^)]*)\)', s)]


def _vectors(s):
    return [v3(*_floats(m)) for m in re.findall(r'new Vector3\(([^)]*)\)', s)]


def _strings(s):
    return re.findall(r'"((?:[^"\\]|\\.)*)"', s)


class Kind:
    """A kind's shape in its own frame: boxes, what each is, stand points (FurnitureRulesCheck.Kind)."""

    def __init__(self, boxes, parts, stands, name=''):
        self.boxes, self.parts, self.stands, self.name = boxes, parts, stands, name

    def at(self, pivot, yaw, name=None, wall=False):
        pivot = v3(pivot[0], 0, pivot[2]) if len(pivot) == 3 else v3(pivot[0], 0, pivot[1])
        return Shape(name or self.name, [to_world_box(b, pivot, yaw) for b in self.boxes],
                     [to_world_point(p, pivot, yaw) for p in self.stands], wall, list(self.parts), self, pivot, F(yaw))


def _kind(s, name=''):
    # new Kind(new[] { B(..)... }, new[] { "..." }, new[] { new Vector3(..)... } | new Vector3[0])
    inner = s[s.index('new Kind(') + len('new Kind('):]
    parts = []
    depth, cur = 0, ''
    for ch in inner:
        if ch in '({':
            depth += 1
        elif ch in ')}':
            depth -= 1
            if depth < 0:
                break
        if ch == ',' and depth == 0:
            parts.append(cur)
            cur = ''
            continue
        cur += ch
    parts.append(cur)
    boxes, names, stands = parts[0], parts[1], parts[2]
    return Kind(_boxes(boxes), _strings(names), _vectors(stands), name)


class Piece:
    def __init__(self, name, kind, pivot, yaw, wall, open_, shape):
        self.name, self.kind, self.pivot, self.yaw, self.wall, self.open, self.shape = name, kind, pivot, yaw, wall, open_, shape

    def at(self):
        return self.shape.at(self.pivot, self.yaw, self.kind, self.wall)


def load(path=CHECK_CS):
    text = open(path, encoding='utf-8').read()
    d = {}
    fixed = _block(text, r'static readonly \(Bounds box, string name\)\[\] FixedSolids =')
    d['fixed'] = [(B(*_floats(b)), n) for b, n in re.findall(r'\(\s*B\(([^)]*)\)\s*,\s*"([^"]*)"\s*\)', fixed)]
    for key in ('Waiting', 'Queue', 'Stations', 'RepairBarStands', 'Cram'):
        d[key] = _vectors(_block(text, r'static readonly Vector3\[\] ' + key + r' ='))
    m = re.search(r'static readonly Vector3 Door = new Vector3\(([^)]*)\), AceStart = new Vector3\(([^)]*)\);', text)
    d['Door'], d['AceStart'] = v3(*_floats(m.group(1))), v3(*_floats(m.group(2)))
    own = _block(text, r'static readonly Piece\[\] Own =')
    d['Own'] = []
    for line in own.split('\n'):
        line = line.strip()
        if not line.startswith('new Piece('):
            continue
        strs = _strings(line[:line.index('new Vector3(')])
        head = line[line.index('new Vector3('):]
        pv = v3(*_floats(head[len('new Vector3('):head.index(')')]))
        rest = head[head.index(')') + 1:]
        m2 = re.match(r'\s*,\s*(-?[\d.]+)f\s*,\s*(true|false)\s*,\s*(true|false)\s*,', rest)
        d['Own'].append(Piece(strs[0], strs[1], pv, float(m2.group(1)), m2.group(2) == 'true', m2.group(3) == 'true',
                              _kind(rest, strs[1])))
    d['kinds'] = {}
    for kind in re.findall(r'static readonly Kind (\w+) = new Kind', text):
        d['kinds'][kind] = _kind(_block(text, r'static readonly Kind ' + kind + r' ='), kind)
    sheets = _block(text, r'static readonly \(Rect area, Bounds boxes\)\[\] Sheets =')
    d['Sheets'] = [((tuple(_floats(r))), B(*_floats(b)))
                   for r, b in re.findall(r'Rect\.MinMaxRect\(([^)]*)\)\s*,\s*B\(([^)]*)\)', sheets)]
    m = re.search(r'static readonly float\[\] CramTurns = \{([^}]*)\}', text)
    d['CramTurns'] = _floats(m.group(1)) if m else [0.0] * len(d['Cram'])
    m = re.search(r'static readonly Vector3 WeekBistro = new Vector3\(([^)]*)\), WeekSquare = new Vector3\(([^)]*)\);', text)
    if m:
        d['WeekBistro'], d['WeekSquare'] = v3(*_floats(m.group(1))), v3(*_floats(m.group(2)))
        t = re.search(r'const float WeekBistroTurn = (-?[\d.]+)f, WeekSquareTurn = (-?[\d.]+)f;', text)
        d['WeekBistroTurn'], d['WeekSquareTurn'] = float(t.group(1)), float(t.group(2))
    return d


# ============================================================================= shapes and the floor map


class Shape:
    """FurnitureRules.Shape: world boxes and stand points, what each box is; plus its own frame (kind, pivot, yaw)."""

    def __init__(self, name, solids, stands, wall=False, parts=None, kind=None, pivot=None, yaw=F(0)):
        self.name, self.solids, self.stands, self.wall, self.parts = name, solids, stands, wall, parts or []
        self.kind, self.pivot, self.yaw = kind, pivot, yaw

    def part_is_bay(self, i):
        return i < len(self.parts) and self.parts[i] == 'bay'


class FloorMap:
    def __init__(self):
        self.fixed, self.fixed_names, self.fixed_wall = [], [], []
        self.waiting, self.queue, self.stations, self.fixed_seats = [], [], [], []
        self.door = self.ace_start = None
        self.ace_radius, self.ace_height, self.floor_y = F(.35), F(2.0), F(0)
        self.route_fixed = np.zeros((RouteRows, RouteCols), dtype=bool)
        self.guard_fixed = np.zeros((GuardRows, GuardCols), dtype=bool)
        self.sheet_boxes, self.sheet_areas = [], []


def _cells(min_x, min_z, step, cols, rows):
    xs = F(min_x) + np.arange(cols, dtype=np.float32) * F(step)
    zs = F(min_z) + np.arange(rows, dtype=np.float32) * F(step)
    return xs, zs


ROUTE_XS, ROUTE_ZS = _cells(RouteMinX, RouteMinZ, RouteStep, RouteCols, RouteRows)
GUARD_XS, GUARD_ZS = _cells(GuardMinX, GuardMinZ, GuardStep, GuardCols, GuardRows)


def _window(lo_x, hi_x, lo_z, hi_z, min_x, min_z, step, cols, rows):
    x0 = max(0, math.floor(float((F(lo_x) - F(min_x)) / F(step))))
    x1 = min(cols - 1, math.ceil(float((F(hi_x) - F(min_x)) / F(step))))
    z0 = max(0, math.floor(float((F(lo_z) - F(min_z)) / F(step))))
    z1 = min(rows - 1, math.ceil(float((F(hi_z) - F(min_z)) / F(step))))
    return x0, x1, z0, z1


def _flat_grid(xs, zs, b):
    mn, mx = b.min, b.max
    dx = np.maximum(np.maximum(mn[0] - xs, F(0)), xs - mx[0])
    dz = np.maximum(np.maximum(mn[2] - zs, F(0)), zs - mx[2])
    return np.sqrt(dz[:, None] * dz[:, None] + dx[None, :] * dx[None, :]).astype(np.float32)


def rasterise(cells, grid, b, pad, value=True):
    """Every cell whose centre is within pad (flat) of the box set to value (Rasterise / RasteriseClear)."""
    min_x, min_z, step, cols, rows, xs_all, zs_all = grid
    pad = F(pad)
    x0, x1, z0, z1 = _window(b.min[0] - pad, b.max[0] + pad, b.min[2] - pad, b.max[2] + pad, min_x, min_z, step, cols, rows)
    if x1 < x0 or z1 < z0:
        return
    d = _flat_grid(xs_all[x0:x1 + 1], zs_all[z0:z1 + 1], b)
    sub = cells[z0:z1 + 1, x0:x1 + 1]
    sub[d < pad] = value


def envelope(clear, grid, p, r):
    min_x, min_z, step, cols, rows, xs_all, zs_all = grid
    r = F(r)
    x0, x1, z0, z1 = _window(F(p[0]) - r, F(p[0]) + r, F(p[2]) - r, F(p[2]) + r, min_x, min_z, step, cols, rows)
    dx = xs_all[x0:x1 + 1] - F(p[0])
    dz = zs_all[z0:z1 + 1] - F(p[2])
    d = dz[:, None] * dz[:, None] + dx[None, :] * dx[None, :]
    sub = clear[z0:z1 + 1, x0:x1 + 1]
    sub[d < r * r] = False


def nearest(cells_open, grid, p, within):
    min_x, min_z, step, cols, rows, xs_all, zs_all = grid
    w = F(within)
    x0, x1, z0, z1 = _window(F(p[0]) - w, F(p[0]) + w, F(p[2]) - w, F(p[2]) + w, min_x, min_z, step, cols, rows)
    dx = xs_all[x0:x1 + 1] - F(p[0])
    dz = zs_all[z0:z1 + 1] - F(p[2])
    d = (dz[:, None] * dz[:, None] + dx[None, :] * dx[None, :]).astype(np.float32)
    ok = cells_open[z0:z1 + 1, x0:x1 + 1] & (d < w * w)
    if not ok.any():
        return None
    d2 = np.where(ok, d, np.inf)
    k = int(np.argmin(d2))   # row-major: z outer, x inner, the first minimum (C#'s strict <)
    return (z0 + k // (x1 - x0 + 1), x0 + k % (x1 - x0 + 1))


def flood(cells_open, seed):
    labels, _ = ndimage.label(cells_open, structure=[[0, 1, 0], [1, 1, 1], [0, 1, 0]])
    return labels == labels[seed]


def any_within(seen, grid, p, r):
    min_x, min_z, step, cols, rows, xs_all, zs_all = grid
    r = F(r)
    x0, x1, z0, z1 = _window(F(p[0]) - r, F(p[0]) + r, F(p[2]) - r, F(p[2]) + r, min_x, min_z, step, cols, rows)
    dx = xs_all[x0:x1 + 1] - F(p[0])
    dz = zs_all[z0:z1 + 1] - F(p[2])
    d = dz[:, None] * dz[:, None] + dx[None, :] * dx[None, :]
    return bool((seen[z0:z1 + 1, x0:x1 + 1] & (d <= r * r)).any())


ROUTE = (RouteMinX, RouteMinZ, RouteStep, RouteCols, RouteRows, ROUTE_XS, ROUTE_ZS)
GUARD = (GuardMinX, GuardMinZ, GuardStep, GuardCols, GuardRows, GUARD_XS, GUARD_ZS)


def blocks_walker(b):
    return b.max[1] > F(.30) and b.min[1] < F(1.9)


def blocks_ace(m, b):
    return b.max[1] > m.floor_y + F(.06) and b.min[1] < m.floor_y + F(.06) + m.ace_height


def map_from_data(d, sheets=False, boxes=True):
    """FurnitureRules.MapFromData: the café as data; with sheets, their areas (and, with boxes, their box stacks)."""
    m = FloorMap()
    m.door, m.ace_start = d['Door'], d['AceStart']
    if sheets:
        for area, box in d['Sheets']:
            m.sheet_areas.append(area)
            m.sheet_boxes.append(box if boxes else None)
    for b, name in d['fixed']:
        m.fixed.append(b)
        wall = b.max[0] <= RoomX0 + Eps or b.min[0] >= RoomX1 - Eps or b.max[2] <= RoomZ0 + F(.15)
        m.fixed_wall.append(bool(wall))
        m.fixed_names.append('the wall' if wall else (name or 'something'))
    m.waiting, m.queue, m.stations, m.fixed_seats = list(d['Waiting']), list(d['Queue']), list(d['Stations']), list(d['RepairBarStands'])
    for b in m.fixed:
        if blocks_walker(b):
            rasterise(m.route_fixed, ROUTE, b, Walker)
        if blocks_ace(m, b):
            rasterise(m.guard_fixed, GUARD, b, m.ace_radius + GuardPad)
    return m


# ============================================================================= the result


class Result:
    def __init__(self, verdict='Fits', words='', in_the_way=None, round_=False, warning=False):
        self.verdict, self.words, self.in_the_way, self.round, self.warning = verdict, words, in_the_way, round_, warning
        self.reached = self.places = self.served = self.served_of = 0
        self.blocker = None   # the layout shape it's too close to (the plate's name; Arrange lights it)

    @property
    def fits(self):
        return self.verdict == 'Fits'

    def __repr__(self):
        if self.fits:
            return 'fits' + (' (yellow: "%s")' % self.words if self.warning else '')
        return '%s: "%s"' % (self.verdict, self.words)


def plate_name(name):
    """The plate's name for a thing: "the counter" -> "Counter", a piece's own name as it is ("Bistro table")."""
    n = name or 'something'
    if n.startswith('the '):
        n = n[4:]
    return n[:1].upper() + n[1:]


def lower(name):
    return name.lower() if name else 'furniture'


# ============================================================================= R1-R5 (boxes and points)


def _apron_box(a):
    return B(a[0], a[1], 0, .05, a[2], float(CounterFront))


def local(m, layout, c, rules):
    aprons = APRONS_OLD if rules == 'old' else APRONS_NEW
    # R1: on the customer floor, out of the aprons (new: a flat piece stays on the floor, and nothing else).
    for b in c.solids:
        if b.min[0] < RoomX0 - Eps or b.max[0] > RoomX1 + Eps or b.min[2] < RoomZ0 - Eps or b.max[2] > CounterFront - NavMargin + Eps:
            return Result('OffTheFloor', 'Only on the café floor' if rules == 'old' else 'Off the café floor', b)
        if rules == 'new' and not tall(b):
            continue
        for a in aprons:
            if b.max[0] > F(a[0]) and b.min[0] < F(a[1]) and b.max[2] > F(a[2]) and b.min[2] < CounterFront:
                return Result(a[3], a[4], _apron_box(a))
    for i, b in enumerate(c.solids):
        bay = c.part_is_bay(i)
        b_tall = tall(b)
        for o in layout:
            for j, ob in enumerate(o.solids):
                if rules == 'new':
                    if b_tall != tall(ob):
                        continue           # a rug under a table: one is walked over, the other stands on it
                    margin = F(0) if (not b_tall or (bay and o.part_is_bay(j))) else FreeMargin
                else:
                    margin = F(0) if bay and o.part_is_bay(j) else FreeMargin
                if gap(b, ob) < margin - Eps:
                    r = Result('TooClose', ('Too close to the ' + lower(o.name)) if rules == 'old' else ('Too close · ' + plate_name(o.name)), ob)
                    r.blocker = o
                    return r
        if rules == 'new' and not b_tall:
            continue                       # a flat piece keeps nothing else apart: people walk over it
        for j, fb in enumerate(m.fixed):
            if c.wall and m.fixed_wall[j]:
                continue
            if not tall(fb):
                continue
            if gap(b, fb) < FreeMargin - Eps:
                return Result('TooClose', ('Too close to ' + m.fixed_names[j]) if rules == 'old' else ('Too close · ' + plate_name(m.fixed_names[j])), fb)
        if rules == 'old':
            if b.max[0] > LaneX0 and b.min[0] < LaneX1 and b.max[2] > LaneZ0 and b.min[2] < LaneZ1:
                return Result('Aisle', 'Keep the way from the door clear', B(LaneX0, LaneX1, 0, .05, LaneZ0, LaneZ1))
            for q in m.queue:
                for k in range(25):
                    t = F(k) / F(24)
                    if flat(v3(q[0] * t, 0, q[2] * t), b) < QueueWalkHalf - Eps:
                        return Result('Aisle', 'Keep the way from the door clear', None)
            for o in layout:
                for s in o.stands:
                    if flat(s, b) < KeepSeat - Eps:
                        return Result('BlocksAChair', 'A chair there would be blocked', around(s, KeepSeat))
            for s in m.fixed_seats:
                if flat(s, b) < KeepSeat - Eps:
                    return Result('BlocksAChair', 'A chair there would be blocked', around(s, KeepSeat))
            for w in m.waiting:
                if flat(w, b) < KeepWaiting - Eps:
                    return Result('NearWaiting', 'Too close to where people wait', around(w, KeepWaiting))
            for q in m.queue:
                if flat(q, b) < KeepQueue - Eps:
                    return Result('NearQueue', 'Too close to the queue', around(q, KeepQueue))
            if flat(m.door, b) < KeepDoor - Eps:
                return Result('NearDoor', 'Keep the door clear', around(m.door, KeepDoor))
        else:
            # A seat's room, for every seat (D2 A: "the seat's room"): 0.40 m round its stand point, the room R5 gives a
            # piece's own seats; the waiting spots the same (someone stands there); the queue's places keep their zone.
            for o in layout:
                for s in o.stands:
                    if flat(s, b) < NavMargin - Eps:
                        return Result('BlocksAChair', 'Blocks a seat', around(s, NavMargin), True)
            for s in m.fixed_seats:
                if flat(s, b) < NavMargin - Eps:
                    return Result('BlocksAChair', 'Blocks a seat', around(s, NavMargin), True)
            for w in m.waiting:
                if flat(w, b) < NavMargin - Eps:
                    return Result('NearWaiting', 'Blocks a waiting spot', around(w, NavMargin), True)
            for q in m.queue:
                if flat(q, b) < KeepQueue - Eps:
                    return Result('NearQueue', 'Keep the queue clear', around(q, KeepQueue), True)
    # R5: its own stand points.
    for k, s in enumerate(c.stands):
        sit = 'No room to sit down there' if rules == 'old' else 'No room to sit'
        if s[0] < RoomX0 + NavMargin - Eps or s[0] > RoomX1 - NavMargin + Eps or s[2] < RoomZ0 + NavMargin - Eps or s[2] > CounterFront - NavMargin + Eps:
            return Result('NoRoomToSit', sit, around(s, NavMargin), True)
        if rules == 'old' and LaneX0 < s[0] < LaneX1 and LaneZ0 < s[2] < LaneZ1:
            return Result('Aisle', 'Keep the way from the door clear', B(LaneX0, LaneX1, 0, .05, LaneZ0, LaneZ1))
        for j, fb in enumerate(m.fixed):
            if tall(fb) and flat(s, fb) < NavMargin - Eps:
                return Result('NoRoomToSit', sit, fb)
        for o in layout:
            for ob in o.solids:
                if rules == 'new' and not tall(ob):
                    continue
                if flat(s, ob) < NavMargin - Eps:
                    r = Result('NoRoomToSit', sit, ob)
                    r.blocker = o
                    return r
        if rules == 'old' or c.kind is None:
            for ob in c.solids:
                if flat(s, ob) < NavMargin - Eps:
                    return Result('NoRoomToSit', sit, ob)
        else:
            # Its own chairs never block its own seats: a piece is rigid, so judge it in its own frame (exact at any turn).
            ls = c.kind.stands[k]
            for lb in c.kind.boxes:
                if tall(lb) and flat(ls, lb) < NavMargin - Eps:
                    return Result('NoRoomToSit', sit, to_world_box(lb, c.pivot, c.yaw))
        claim = 'Too close to another seat' if rules == 'old' else 'Seats too close'
        for o in layout:
            for t in o.stands:
                if flat_points(s, t) < SeatClaim - Eps:
                    return Result('NearSeat', claim, around(t, SeatClaim), True)
        for t in m.fixed_seats:
            if flat_points(s, t) < SeatClaim - Eps:
                return Result('NearSeat', claim, around(t, SeatClaim), True)
        for w in m.waiting:
            reach = SeatToWaiting if rules == 'old' else SeatClaim
            if flat_points(s, w) < reach - Eps:
                return Result('NearWaiting', 'Too close to where people wait' if rules == 'old' else 'Blocks a waiting spot', around(w, reach), True)
        for q in m.queue:
            if flat_points(s, q) < SeatToQueue - Eps:
                return Result('NearQueue', 'Too close to the queue' if rules == 'old' else 'Keep the queue clear', around(q, SeatToQueue), True)
    return Result()


# ============================================================================= R6a and R6b


SheetReach = F(.45)


def folds_sheet(shape, area):
    x0, z0, x1, z1 = area   # Rect.MinMaxRect(xmin, ymin(z), xmax, ymax)
    for b in shape.solids:
        if b.max[0] > F(x0) and b.min[0] < F(x1) and b.max[2] > F(z0) and b.min[2] < F(z1):
            return True
    for p in shape.stands:
        if F(x0) - SheetReach < p[0] < F(x1) + SheetReach and F(z0) - SheetReach < p[2] < F(z1) + SheetReach:
            return True
    return False


def guards(m, layout, cand, with_cand, rules):
    served = []
    for o in layout:
        served += [('seat', s) for s in o.stands]
    if with_cand:
        served += [('seat', s) for s in cand.stands]
    served += [('seat', s) for s in m.fixed_seats] + [('waiting', w) for w in m.waiting] + [('queue', q) for q in m.queue]
    reached = served + [('station', s) for s in m.stations]

    def counts(b):
        return rules == 'old' or tall(b)

    blocked = m.route_fixed.copy()
    for o in layout:
        for b in o.solids:
            if counts(b):
                rasterise(blocked, ROUTE, b, Walker)
    if with_cand:
        for b in cand.solids:
            if counts(b):
                rasterise(blocked, ROUTE, b, Walker)
    for i, box in enumerate(m.sheet_boxes):
        if box is not None and not (with_cand and folds_sheet(cand, m.sheet_areas[i])):
            rasterise(blocked, ROUTE, box, Walker)
    open_ = ~blocked
    seed = nearest(open_, ROUTE, m.door, .5)
    seen = flood(open_, seed) if seed is not None else np.zeros_like(open_)
    reached_count, first_lost, lost = 0, None, False
    inside_reached = 0
    for kind, t in reached:
        if any_within(seen, ROUTE, t, SampleReach):
            reached_count += 1
            inside_reached += 1
        elif not lost:
            lost, first_lost = True, t

    pad = m.ace_radius + GuardPad
    env = m.ace_radius + BodyEnvelope + GuardPad
    clear = ~m.guard_fixed
    for o in layout:
        for b in o.solids:
            if counts(b):
                rasterise(clear, GUARD, b, pad, value=False)
    if with_cand:
        for b in cand.solids:
            if counts(b):
                rasterise(clear, GUARD, b, pad, value=False)
    for i, box in enumerate(m.sheet_boxes):
        if box is not None and not (with_cand and folds_sheet(cand, m.sheet_areas[i])):
            rasterise(clear, GUARD, box, pad, value=False)
    for kind, p in served:
        envelope(clear, GUARD, p, env)
    gseed = nearest(clear, GUARD, m.ace_start, .75)
    gseen = flood(clear, gseed) if gseed is not None else np.zeros_like(clear)
    served_count, first_unserved, unserved = 0, None, False
    for kind, p in served:
        if gseed is not None and any_within(gseen, GUARD, p, Reach):
            served_count += 1
        elif not unserved:
            unserved, first_unserved = True, p

    if lost:
        if rules == 'old':
            r = Result('BlocksAWay', "That would block someone's way", around(first_lost, .4))
        elif inside_reached == 0:
            r = Result('BlocksTheDoor', 'Blocks the door', B(-1.0, 1.0, 0, .05, -.3, 1.0))
        else:
            r = Result('BlocksAWay', "Blocks someone's way", around(first_lost, .4), True)
    elif unserved:
        if rules == 'old':
            r = Result('AceCantPass', "Ace couldn't get past a full café", around(first_unserved, .4))
        else:
            r = Result('Fits', 'Tight for Ace', around(first_unserved, .4), True, warning=True)
    else:
        r = Result()
    r.reached, r.places, r.served, r.served_of = reached_count, len(reached), served_count, len(served)
    return r


def check(m, layout, cand, price=0, money=10 ** 9, rules='new'):
    r = local(m, layout, cand, rules)
    if not r.fits:
        return r
    r = guards(m, layout, cand, True, rules)
    if not r.fits:
        return r
    if price > money:
        return Result('NotEnoughMoney', 'You need $%d more' % (price - money))
    return r


def check_whole(m, layout, rules='new'):
    return guards(m, layout, None, False, rules)


def check_local(m, layout, cand, rules='new'):
    return local(m, layout, cand, rules)


# ============================================================================= Arrange's searches


def snap(x, z):
    return F(round(float(F(x) / Grid)) * Grid), F(round(float(F(z) / Grid)) * Grid)


def covers(area, fp):
    x0, z0, x1, z1 = area
    return fp.max[0] > F(x0) and fp.min[0] < F(x1) and fp.max[2] > F(z0) and fp.min[2] < F(z1)


def footprint(shape):
    b = shape.solids[0]
    for o in shape.solids[1:]:
        b = b.encapsulate(o.min).encapsulate(o.max)
    return b


def starting_spot(m, layout, kind, lying_areas, rules='new', wall=False, yaws=(0.0, 90.0)):
    """ArrangeMode.StartingSpot: the nearest green spot to the counter (-z + 0.3|x|, in thousandths), on a lying sheet
    first; quick rules for every cell, the whole check for at most 60 that pass."""
    tries = []
    xs = [F(-7.25) + F(.25) * F(i) for i in range(59)]
    zs = []
    z = F(.25)
    while z < CounterFront:
        zs.append(z)
        z = z + Grid
    for x in xs:
        for zz in zs:
            for y in yaws:
                px, pz = snap(x, zz)
                shape = kind.at(v3(px, 0, pz), y, kind.name, wall)
                s = -float(pz) + .3 * abs(float(px))
                if lying_areas:
                    fp = footprint(shape)
                    if any(covers(a, fp) for a in lying_areas):
                        s -= 100
                tries.append((int(round(np.float32(s) * np.float32(1000))), float(px), float(pz), y, shape))
    tries.sort(key=lambda t: (t[0], t[1], t[2], t[3]))
    full = 0
    for score, px, pz, y, shape in tries:
        if not local(m, layout, shape, rules).fits:
            continue
        full += 1
        if full > 60:
            break
        r = check(m, layout, shape, rules=rules)
        if not r.fits or r.warning:   # 7 Nov 2026: the first ghost waits green, never yellow (a teach never opens on a warning)
            continue
        return (px, pz, y), shape
    return None, None


# ============================================================================= the old expectations, then the new numbers


# The 24 Oct check's cram: six bistros, square to the room, where the first twin's search put them nearest the counter.
OLD_CRAM = [v3(-3.25, 0, 10), v3(2.75, 0, 8.75), v3(3, 0, 5.5), v3(3, 0, 3.75), v3(-2.5, 0, 2.75), v3(-2.75, 0, 1.75)]


def old_numbers(d):
    """Every number FurnitureRulesCheck expected under the rules as built (24-26 Oct): the port's proof."""
    out = []
    today, half = map_from_data(d), map_from_data(d, sheets=True)
    allp = [p.at() for p in d['Own']]
    fit = sum(1 for i in range(len(allp)) if check(today, allp[:i] + allp[i + 1:], allp[i], rules='old').fits)
    out.append(('1 own pieces fit', fit, 17))
    w = check_whole(today, allp, rules='old')
    out.append(('2 today reached/served', (w.reached, w.places, w.served, w.served_of, w.fits), (38, 38, 35, 35, True)))
    k = d['kinds']
    a = check(today, allp, k['Square'].at(v3(1, 0, 9.5), 0, 'Square table'), 90, 10000, rules='old')
    out.append(('3 aisle', (a.verdict, a.words), ('Aisle', 'Keep the way from the door clear')))
    open_ = [p.at() for p in d['Own'] if p.open]
    h = check_whole(half, open_, rules='old')
    out.append(('4 half', (h.reached, h.places, h.served, h.served_of, h.fits), (20, 20, 17, 17, True)))
    b1 = check(half, open_, k['Bistro'].at(v3(-3, 0, 10.25), 0, 'Bistro table'), rules='old')
    b2 = check(half, open_, k['Bistro'].at(v3(-2.5, 0, 10.25), 90, 'Bistro table'), rules='old')
    out.append(('4 bistros', (b1.fits, b2.fits), (True, True)))
    bayA = k['Bay'].at(v3(-7.4, 0, 2.25), 90, 'Banquette bay', True)
    ra = check(half, open_, bayA, rules='old')
    rt = check(half, open_ + [bayA], k['Bay'].at(v3(-7.4, 0, 4.35), 90, 'Banquette bay', True), rules='old')
    ro = check(half, open_ + [bayA], k['Bay'].at(v3(-7.4, 0, 4.34), 90, 'Banquette bay', True), rules='old')
    out.append(('5 bays', (ra.fits, rt.fits, ro.verdict, ro.words), (True, True, 'TooClose', 'Too close to the banquette bay')))
    crammed = list(allp)
    placed = 0
    for p in OLD_CRAM:   # the 24 Oct check's six (its file now holds the crowded café of the trimmed rules)
        c = k['Bistro'].at(p, 0, 'Bistro table')
        if not check(today, crammed, c, rules='old').fits:
            break
        crammed.append(c)
        placed += 1
    cw = check_whole(today, crammed, rules='old')
    out.append(('6 cram', (placed, cw.fits, cw.reached, cw.places, cw.served, cw.served_of), (6, True, 50, 50, 47, 47)))
    seventh = None
    for i in range(59):
        x = F(-7.25) + F(.25) * F(i)
        z = F(.25)
        while z < CounterFront and seventh is None:
            for y in (0.0, 90.0):
                c = k['Bistro'].at(v3(x, 0, z), y, 'Bistro table')
                if local(today, crammed, c, 'old').fits and check(today, crammed, c, rules='old').fits:
                    seventh = (float(x), float(z), y)
                    break
            z = z + Grid
        if seventh:
            break
    out.append(('6 no seventh', seventh, None))
    nook = check(half, open_, k['Bistro'].at(v3(-4.25, 0, 10.25), 0, 'Bistro table'), rules='old')
    out.append(('7 wait', (nook.verdict, nook.words), ('NearWaiting', 'Too close to where people wait')))
    money = check(half, open_, k['Communal'].at(v3(-3, 0, 8.75), 0, 'Communal table'), 360, 300, rules='old')
    out.append(('8 money', money.words, 'You need $60 more'))
    first = k['Bistro'].at(v3(-4.75, 0, 10), 90, 'Bistro table')
    ff = check(half, open_, first, rules='old')
    folded = [i + 1 for i, (area, _) in enumerate(d['Sheets']) if folds_sheet(first, area)]
    out.append(('10 first ghost', (ff.fits, folded), (True, [2, 3])))
    spot, _ = starting_spot(half, open_, k['Bistro'], [a for a, _ in d['Sheets']], rules='old')
    out.append(('10 the search finds it', spot, (-4.75, 10.0, 90.0)))
    return out


def prove_port(d):
    ok = True
    for name, got, want in old_numbers(d):
        good = got == want
        ok &= good
        print('  %s  %-24s %s%s' % ('PASS' if good else 'FAIL', name, got, '' if good else '   (the old check: %s)' % (want,)))
    return ok


def cram_green(m, layout, kind, limit=40, yaws=(0.0, 90.0)):
    """The crowded café: bistros one after another where Arrange's search would wait green, nearest the counter first."""
    lay, placed = list(layout), []
    for _ in range(limit):
        tries = []
        for i in range(59):
            x = F(-7.25) + F(.25) * F(i)
            z = F(.25)
            while z < CounterFront:
                for y in yaws:
                    tries.append((int(round(F(-float(z) + .3 * abs(float(x))) * F(1000))), float(x), float(z), y))
                z = z + Grid
        tries.sort()
        found = None
        for _, x, z, y in tries:
            c = kind.at(v3(x, 0, z), y, 'Bistro table')
            if not local(m, lay, c, 'new').fits:
                continue
            r = check(m, lay, c)
            if r.fits and not r.warning:
                found = (x, z, y, c)
                break
        if found is None:
            break
        lay.append(found[3])
        placed.append(found[:3])
    return placed, lay


def green(r):
    return r.fits and not r.warning


def yellow(r, words='Tight for Ace'):
    return r.fits and r.warning and r.words == words


def guards_are(r, reached, served):
    return green(r) and r.reached == reached and r.places == reached and r.served == served and r.served_of == served


def words(w):
    return sum(1 for t in w.split(' ') if any(ch.isalnum() for ch in t))


def new_numbers(d):
    """Every number FurnitureRulesCheck expects under D2 A (its items 1-16), from the same data, plus the searches."""
    out = []
    k = d['kinds']
    today, half = map_from_data(d), map_from_data(d, sheets=True, boxes=False)
    allp = [p.at() for p in d['Own']]
    fit = sum(1 for i in range(len(allp)) if green(check(today, allp[:i] + allp[i + 1:], allp[i])))
    out.append(('1 own pieces fit green', fit, 17))
    w = check_whole(today, allp)
    out.append(('2 today', guards_are(w, 38, 35), True))
    front = check(today, allp, k['Bistro'].at(v3(-.25, 0, 10.5), 0, 'Bistro table'))
    aisle = check(today, allp, k['Square'].at(v3(1, 0, 9.5), 0, 'Square table'), 90, 10000)
    out.append(('3 old aisle', (green(front), yellow(aisle)), (True, True)))
    open_ = [p.at() for p in d['Own'] if p.open]
    h = check_whole(half, open_)
    out.append(('4 half', (len(half.sheet_areas), guards_are(h, 20, 17)), (5, True)))
    b1 = check(half, open_, k['Bistro'].at(v3(-3, 0, 10.25), 0, 'Bistro table'))
    b2 = check(half, open_, k['Bistro'].at(v3(-2.5, 0, 10.25), 90, 'Bistro table'))
    out.append(('4 bistros', (green(b1), green(b2)), (True, True)))
    bayA = k['Bay'].at(v3(-7.4, 0, 2.25), 90, 'Wall booth', True)
    ra = check(half, open_, bayA)
    rt = check(half, open_ + [bayA], k['Bay'].at(v3(-7.4, 0, 4.35), 90, 'Wall booth', True))
    ro = check(half, open_ + [bayA], k['Bay'].at(v3(-7.4, 0, 4.34), 90, 'Wall booth', True))
    out.append(('5 booths', (green(ra), green(rt), ro.verdict, ro.words), (True, True, 'TooClose', 'Too close · Wall booth')))
    crammed = list(allp)
    placed = 0
    for p, y in zip(d['Cram'], d['CramTurns']):
        c = k['Bistro'].at(p, y, 'Bistro table')
        if not green(check(today, crammed, c)):
            break
        crammed.append(c)
        placed += 1
    cw = check_whole(today, crammed)
    out.append(('6 crowded', (placed, guards_are(cw, 50, 47)), (6, True)))
    seventh, yellows = None, 0
    for i in range(59):
        x = F(-7.25) + F(.25) * F(i)
        z = F(.25)
        while z < CounterFront and seventh is None:
            for y in (0.0, 90.0):
                c = k['Bistro'].at(v3(x, 0, z), y, 'Bistro table')
                if not local(today, crammed, c, 'new').fits:
                    continue
                r = check(today, crammed, c)
                if green(r):
                    seventh = (float(x), float(z), y)
                    break
                if r.fits:
                    yellows += 1
            z = z + Grid
        if seventh:
            break
    out.append(('6 no seventh green', seventh, None))
    out.append(('6 (note) yellow spots left', yellows, yellows))
    wait = check(half, open_, k['Bistro'].at(v3(-4.25, 0, 10.25), 0, 'Bistro table'))
    stool = check(today, allp, k['Monstera'].at(v3(-4.5, 0, 12), 0, 'Plant'))
    spot = check(today, allp, k['Monstera'].at(v3(5.75, 0, .75), 0, 'Plant'))
    out.append(('7 seat room', (wait.fits, stool.verdict, stool.words, stool.round, spot.verdict, spot.words, spot.round),
                (True, 'BlocksAChair', 'Blocks a seat', True, 'NearWaiting', 'Blocks a waiting spot', True)))
    money = check(half, open_, k['Communal'].at(v3(-3, 0, 8.75), 0, 'Communal table'), 360, 300)
    out.append(('8 money', money.words, 'You need $60 more'))
    all_words = ['Off the café floor', 'Needs a side wall', 'Keep the queue clear', 'Too close · Window counter',
                 'Too close · Communal table', 'Too close · Counter', 'Blocks a seat', 'Blocks a waiting spot', 'No room to sit',
                 'Seats too close', "Blocks someone's way", 'Blocks the door', 'Tight for Ace', 'You need $360 more']
    out.append(('9 words', max(words(x) for x in all_words), 4))
    first = k['Bistro'].at(d['WeekBistro'], d['WeekBistroTurn'], 'Bistro table')
    folded = [i + 1 for i, (area, _) in enumerate(d['Sheets']) if folds_sheet(first, area)]
    out.append(('10 first ghost', (green(check(half, open_, first)), folded), (True, [2, 3])))
    spot1, _ = starting_spot(half, open_, k['Bistro'], [a for a, _ in d['Sheets']])
    out.append(('10 the search finds it', spot1, (float(d['WeekBistro'][0]), float(d['WeekBistro'][2]), d['WeekBistroTurn'])))
    turned = k['Bistro'].at(v3(-1, 0, 1.75), 45, 'Bistro table')
    e8 = check(today, allp, turned)
    wide = float(turned.solids[0].size[0])
    nof = k['Bistro'].at(v3(-1, 0, 1.75), 45, 'Bistro table')
    nof.kind = None
    out.append(('12 eighth', (green(e8), abs(wide - 1.018) < .002, check(today, allp, nof).verdict), (True, True, 'NoRoomToSit')))
    rug = Kind(k['Rug'].boxes, k['Rug'].parts, k['Rug'].stands, 'Rug')
    out.append(('12 rug at 45', green(check(today, allp, rug.at(v3(0, 0, 6), 45, 'Rug'))), True))
    door = check(today, allp, k['Square'].at(v3(0, 0, 1.25), 0, 'Square table'))
    out.append(('13 door', (door.verdict, door.words), ('BlocksTheDoor', 'Blocks the door')))
    table = k['Bistro'].at(v3(2.75, 0, 1.75), 0, 'Bistro table')
    r1 = rug.at(v3(2.75, 0, 1.75), 0, 'Rug')
    under = check(today, allp + [table], r1)
    on = check(today, allp + [table, r1], rug.at(v3(3.5, 0, 2.25), 0, 'Rug'))
    by = check(today, allp + [table, r1], rug.at(v3(4.75, 0, 1.75), 0, 'Rug'))
    inq = check(today, allp, rug.at(v3(0, 0, 11.75), 0, 'Rug'))
    past = check(today, allp, rug.at(v3(0, 0, 12.75), 0, 'Rug'))
    out.append(('14 flat', (green(under), on.words, green(by), green(inq), past.words),
                (True, 'Too close · Rug', True, True, 'Off the café floor')))
    lamp = check(today, allp, k['FloorLamp'].at(v3(-1, 0, 4), 0, 'Floor lamp'))
    stand = check(today, allp, k['PlantStand'].at(v3(1.5, 0, 9), 0, 'Plant stand'))
    shelf = check(today, allp, k['Bookshelf'].at(v3(0, 0, 7), 0, 'Bookshelf'))
    shelf45 = check(today, allp, k['Bookshelf'].at(v3(0, 0, 7), 45, 'Bookshelf'))
    out.append(('15 decor', (green(lamp), green(stand), yellow(shelf), yellow(shelf45)), (True, True, True, True)))
    week2 = open_ + [first]
    sq = k['Square'].at(d['WeekSquare'], d['WeekSquareTurn'], 'Square table')
    lying = [a for i, (a, _) in enumerate(d['Sheets']) if (i + 1) not in folded]
    spot2, _ = starting_spot(half, week2, k['Square'], lying)
    out.append(('16 week square search', spot2, (float(d['WeekSquare'][0]), float(d['WeekSquare'][2]), d['WeekSquareTurn'])))
    w2, w3 = check_whole(half, week2), check_whole(half, week2 + [sq])
    out.append(('16 week', (green(check(half, week2, sq)), guards_are(w2, 22, 19), guards_are(w3, 24, 21)), (True, True, True)))
    names = [p.name for p in d['Own']]
    save = [s for s, n in zip(allp, names) if n not in ('Lounge corner, by the counter', 'Communal table, west of the aisle', 'Bistro table, south')]
    save += [k['Bistro'].at(v3(3, 0, 11.25), 90, 'Bistro table'), k['Square'].at(v3(-2.5, 0, 10.25), 90, 'Square table'),
             k['Monstera'].at(v3(4, 0, 12.5), 0, 'Plant'), k['Bistro'].at(v3(-2, 0, 7), 90, 'Bistro table')]
    sr = check(today, save, rug.at(v3(-2, 0, 7), 90, 'Rug'))
    save.append(rug.at(v3(-2, 0, 7), 90, 'Rug'))
    ss = check(today, save, k['Bookshelf'].at(v3(0, 0, 5), 45, 'Bookshelf'))
    save.append(k['Bookshelf'].at(v3(0, 0, 5), 45, 'Bookshelf'))
    out.append(('16 save lab', (green(sr), green(ss), guards_are(check_whole(today, save), 32, 29)), (True, True, True)))
    cplaced, _ = cram_green(today, allp, k['Bistro'])
    out.append(('6 the search builds the crowded café', [tuple(x) for x in cplaced],
                [(float(p[0]), float(p[2]), y) for p, y in zip(d['Cram'], d['CramTurns'])]))
    return out


def prove(rows):
    ok = True
    for name, got, want in rows:
        good = got == want
        ok &= good
        print('  %s  %-38s %s%s' % ('PASS' if good else 'FAIL', name, got, '' if good else '   (expected %s)' % (want,)))
    return ok


if __name__ == '__main__':
    data = load()
    print('The twin on the rules as built on 24 Oct (every number the old FurnitureRulesCheck expected):')
    proven = prove(old_numbers(data))
    print('the port is %s' % ('FAITHFUL' if proven else 'NOT FAITHFUL: fix it before trusting the new numbers'))
    print()
    print('The rules trimmed (D2 A, 7 Nov 2026): every number FurnitureRulesCheck expects now:')
    good = prove(new_numbers(data))
    print('FurnitureRulesCheck and the twin %s' % ('AGREE' if good else 'DISAGREE'))
    if '--json' in sys.argv:
        path = sys.argv[sys.argv.index('--json') + 1]
        json.dump({n: str(g) for n, g, _ in new_numbers(data)}, open(path, 'w'), indent=1)
