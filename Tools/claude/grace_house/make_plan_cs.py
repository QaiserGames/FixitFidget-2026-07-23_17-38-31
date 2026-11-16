# Writes the plan as C# data from house.py and walks.py. Run from this folder after any change to the plan:
#     python3 make_plan_cs.py
# It writes:
#   Assets/Scripts/GraceHomePlan.cs   the plan for the game and the editor (no Unity types: Tests/GraceHomeRules compiles it)
#   Assets/Editor/GraceHousePlan.cs   a note that the data moved (the file stays so nothing has to be deleted on his Mac)
import datetime, os
import house as H
import walks as Wk

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Scripts', 'GraceHomePlan.cs')
OLD = os.path.join(ROOT, 'Assets', 'Editor', 'GraceHousePlan.cs')
KIND = {'door': 'd', 'window': 'w', 'open': 'o', 'pocket': 'p', 'bedroom': 'r', 'front': 'f', 'back': 'b'}


def f(v):
    s = ('%.4f' % v).rstrip('0').rstrip('.')
    if s in ('-0', ''): s = '0'
    if s.startswith('0.'): s = s[1:]
    elif s.startswith('-0.'): s = '-' + s[2:]
    return s + 'f'


def q(s): return '"' + s.replace('\\', '\\\\').replace('"', '\\"') + '"'
def p2(p): return '(%s, %s)' % (f(p[0]), f(p[1]))
def room(name): return name.capitalize() if name.isupper() else name


def main():
    L = []
    w = L.append
    w('// GRACE\'S NEW HOUSE, THE PLAN AS DATA. Made by Tools/claude/grace_house/make_plan_cs.py from house.py and walks.py')
    w('// (%s): change the plan there and run it again, never this file by hand.' % datetime.date.today().isoformat())
    w('//')
    w('// Plan metres: x east from the inside of the west wall (0 to %g), y toward the street from the inside of the back wall' % H.W)
    w('// (0 to %g). Storey 0 is the ground floor, 1 upstairs (its floor at Up). Exterior walls stand outside that footprint,' % H.D)
    w('// interior walls on their middle lines. Read by the house\'s build and block-out (editor), by her ways round it')
    w('// (GraceHomeWays) and her map. No Unity types: Tests/GraceHomeRules compiles this file.')
    w('public static class GraceHomePlan')
    w('{')
    w('    public const float W = %s, D = %s, Hall = %s, Stair = %s;' % (f(H.W), f(H.D), f(H.HALL), f(H.STAIR)))
    w('    /// <summary>The ground floor\'s ceiling, the floor between, upstairs\' ceiling, and upstairs\' floor level (metres).</summary>')
    w('    public const float Ceil0 = %s, Slab = %s, Ceil1 = %s, Up = %s;' % (f(H.CEIL0), f(H.SLAB), f(H.CEIL1), f(H.UP)))
    w('    public const float WallT = %s, ExtT = %s, DoorH0 = %s, DoorH1 = %s, Sill = .9f, WindowHead = 2.4f;' % (f(H.WALL_T), f(H.EXT_T), f(H.DOOR_H0), f(H.DOOR_H1)))
    w('    /// <summary>The kitchen\'s wall cupboards, from and to (metres up), and her photos on the photo room\'s wall.</summary>')
    w('    public const float CupboardFrom = 1.5f, CupboardTo = 2.3f, PhotoFrom = 1.25f, PhotoTo = 1.75f;')
    w('    /// <summary>Her walking speed and her speed on the stairs (GraceAtHome\'s), her body\'s radius, and the margin her ways')
    w('    /// keep beyond it (the 5 cm grid\'s corners), as walks.py used them.</summary>')
    w('    public const float HerWalk = %s, HerStairs = %s, HerRadius = %s, WayMargin = %s;' % (f(Wk.WALK), f(Wk.STAIRS), f(Wk.GRACE_R), f(Wk.PLAN_R - Wk.GRACE_R)))
    w('')
    w('    /// <summary>A wall: its storey; fixedY when it runs along x at y = at (else along y at x = at); from and to along it;')
    w('    /// its gaps: \'d\' a doorway (frame and header, no leaf), \'p\' pocket doors, \'r\' her bedroom\'s doors (leaves she shuts),')
    w('    /// \'f\' her front door (to the street), \'b\' her back door, \'w\' a window (sill and head), \'o\' open to the ceiling.</summary>')
    w('    public static readonly (int storey, bool fixedY, float at, float from, float to, (float from, float to, char kind)[] gaps, bool exterior)[] Walls =')
    w('    {')
    for (st, axis, at, a0, a1, gaps, kind) in H.walls:
        g = ', '.join("(%s, %s, '%s')" % (f(g0), f(g1), KIND[gk]) for g0, g1, gk in gaps)
        gs = ('new[] { %s }' % g) if gaps else 'new (float, float, char)[0]'
        w('        (%d, %s, %s, %s, %s, %s, %s),' % (st, 'true' if axis == 'y' else 'false', f(at), f(a0), f(a1), gs, 'true' if kind == 'ext' else 'false'))
    w('    };')
    w('')
    w('    /// <summary>Furniture: its storey, its name, its footprint, its height; kind: cover (0.9 to 1 m, hides a crouched Ace),')
    w('    /// tall (blocks her view), seat (hers), furn, tv.</summary>')
    w('    public static readonly (int storey, string name, float x0, float y0, float x1, float y1, float height, string kind)[] Furniture =')
    w('    {')
    for (st, name, x0, y0, x1, y1, h, kind) in H.furniture:
        w('        (%d, %s, %s, %s, %s, %s, %s, %s),' % (st, q(name), f(x0), f(y0), f(x1), f(y1), f(h), q(kind)))
    w('    };')
    w('')
    w('    public static readonly (float x0, float y0, float x1, float y1, bool cups)[] Cupboards =')
    w('    {')
    for c in H.cupboards:
        w('        (%s, %s, %s, %s, %s),' % (f(c[0]), f(c[1]), f(c[2]), f(c[3]), 'true' if len(c) > 4 else 'false'))
    w('    };')
    w('    public static readonly (float x0, float y0, float x1, float y1)[] Photos =')
    w('    {')
    for p in H.photos:
        w('        (%s, %s, %s, %s),' % (f(p[0]), f(p[1]), f(p[2]), f(p[3])))
    w('    };')
    w('')
    w('    /// <summary>The stairs: each tread\'s y from and to, and its top (metres up). The first flight climbs from the hall toward the')
    w('    /// back, the half landing, the second flight on to upstairs\' floor. Void: the stairwell, open upstairs.</summary>')
    w('    public static readonly (float y0, float y1, float top)[] FirstFlight =')
    w('    {')
    for y0, y1, h in H.stairs_first: w('        (%s, %s, %s),' % (f(y0), f(y1), f(h)))
    w('    };')
    w('    public static readonly (float y0, float y1, float top) HalfLanding = (%s, %s, %s);' % tuple(f(v) for v in H.half_landing))
    w('    public static readonly (float y0, float y1, float top)[] SecondFlight =')
    w('    {')
    for y0, y1, h in H.stairs_second: w('        (%s, %s, %s),' % (f(y0), f(y1), f(h)))
    w('    };')
    w('    public static readonly (float x0, float y0, float x1, float y1) Void = (%s, %s, %s, %s);' % tuple(f(v) for v in H.void))
    w('')
    w('    /// <summary>Her spots as the plan draws them: storey, what, where, the way she faces (degrees: 0 east, 90 toward the street).</summary>')
    w('    public static readonly (int storey, string name, float x, float y, float facing)[] Her =')
    w('    {')
    for (st, name, x, y, facing, half, reach) in H.her:
        w('        (%d, %s, %s, %s, %s),' % (st, q(name), f(x), f(y), f(facing)))
    w('    };')
    w('')
    w('    /// <summary>Where her walks start and end (standing, clear of the furniture).</summary>')
    w('    public static readonly (string name, int storey, float x, float y)[] Stations =')
    w('    {')
    for name, (st, x, y) in H.stations.items():
        w('        (%s, %d, %s, %s),' % (q(name), st, f(x), f(y)))
    w('    };')
    w('')
    w('    /// <summary>Ace\'s ways round her (the plan\'s green arrows).</summary>')
    w('    public static readonly (int storey, string name, (float x, float y)[] points)[] AceWays =')
    w('    {')
    for (st, name, pts) in H.routes:
        w('        (%d, %s, new[] { %s }),' % (st, q(name), ', '.join(p2(p) for p in pts)))
    w('    };')
    w('')
    w('    /// <summary>The rooms (a room can have more than one rectangle: her bedroom\'s alcove).</summary>')
    w('    public static readonly (int storey, string name, float x0, float y0, float x1, float y1)[] Rooms =')
    w('    {')
    for (st, name, x0, y0, x1, y1) in list(H.rooms) + list(H.room_parts):
        w('        (%d, %s, %s, %s, %s, %s),' % (st, q(room(name)), f(x0), f(y0), f(x1), f(y1)))
    w('    };')
    w('')
    w('    /// <summary>The house\'s lights: storey, name, where, height above that floor, kind, room.</summary>')
    w('    public static readonly (int storey, string name, float x, float y, float height, string kind, string room)[] Lamps =')
    w('    {')
    for (st, name, x, y, h, kind, rm) in H.lamps:
        w('        (%d, %s, %s, %s, %s, %s, %s),' % (st, q(name), f(x), f(y), f(h), q(kind), q(room(rm))))
    w('    };')
    w('')
    w('    /// <summary>Each room\'s floor and walls (art keys).</summary>')
    w('    public static readonly (string room, string floor, string walls)[] Finishes =')
    w('    {')
    for rm, (fl, wl) in H.finishes.items():
        w('        (%s, %s, %s),' % (q(room(rm)), q(fl), q(wl)))
    w('    };')
    w('')
    w('    /// <summary>Her walks (walks.py, for the checks to compare against): the step of her night that sets her off, the flat')
    w('    /// legs (storey, floor height, points), metres on the flat, seconds on the stairs, seconds in all.</summary>')
    w('    public static readonly (string name, string step, (int storey, float floor, (float x, float y)[] points)[] legs, float flat, float stairs, float seconds)[] HerWalks =')
    w('    {')
    for (name, step, legs, flat, stairs_s, seconds) in Wk.her_walks():
        lg = ', '.join('(%d, %s, new[] { %s })' % (st, f(fl), ', '.join(p2(p) for p in pts)) for st, fl, pts in legs)
        w('        (%s, %s, new[] { %s }, %s, %s, %s),' % (q(name), q(step), lg, f(flat), f(stairs_s), f(seconds)))
    w('    };')
    w('}')
    text = '\n'.join(L) + '\n'
    with open(OUT, 'w') as fh: fh.write(text)
    with open(OLD, 'w') as fh:
        fh.write('// Grace\'s new house: the plan\'s data moved to Assets/Scripts/GraceHomePlan.cs (16 Nov 2026), so the game can read it as\n'
                 '// well as the editor. This file stays empty so nothing has to be deleted on his Mac; delete it whenever convenient.\n')
    print('wrote', os.path.normpath(OUT), len(text), 'bytes')


if __name__ == '__main__':
    main()
