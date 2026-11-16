using System;
using System.Collections.Generic;

// GRACE'S NEW HOUSE: HER WAYS ROUND IT (the kit pass, 16 Nov 2026; the Project's claude/grace-house-2026-11-16.md)
//
// She has no brain and no navigation mesh: she walks the house's own ways. In today's one-room house those were a handful of
// set ways (GraceHouseMap). In the new house (8 x 14 m a floor, nine rooms on two floors) she has to get from anywhere to
// anywhere: to the kettle, to bed, and to wherever she heard or saw Ace. So each floor is laid out on a 5 cm grid, each cell
// holding how far it is from the nearest wall or piece of furniture (the plan's own rectangles, GraceHomePlan), and her way is
// the shortest one that keeps her body clear (A*), pulled straight wherever she can see through. It is the method the plan's
// walks.py uses, so the game and the plan agree: Tests/GraceHomeRules checks her seven walks against the block-out's numbers.
//
// The stairs are the one way between the floors: the foot in the hall, the first flight, the half landing, the second flight,
// the top on the landing. Her doors never stop her (she opens her own bedroom doors as she goes): only walls, windows and
// furniture count.
//
// Built once a night (each floor's grid takes a few tens of milliseconds); a way takes well under a millisecond. Nothing here
// allocates per frame.
//
// No Unity types: Tests/GraceHomeRules compiles this file with GraceHomePlan.cs.
public sealed class GraceHomeWays
{
    /// <summary>The grid: 5 cm cells from (X0, Y0), wide enough for the street in front of her door (as walks.py lays it).</summary>
    public const float Cell = .05f, X0 = -.8f, Y0 = -.4f;
    public static readonly float X1 = GraceHomePlan.W + .8f, Y1 = GraceHomePlan.D + 2.6f;

    public readonly int Storey;
    public readonly int Nx, Ny;
    readonly float[] clear;
    readonly List<(float x0, float y0, float x1, float y1)> rects;

    public GraceHomeWays(int storey)
    {
        Storey = storey;
        Nx = (int)Math.Round((X1 - X0) / Cell);
        Ny = (int)Math.Round((Y1 - Y0) / Cell);
        clear = new float[Nx * Ny];
        rects = Obstacles(storey);
        for (int j = 0; j < Ny; j++)
        {
            float py = Y0 + (j + .5f) * Cell;
            for (int i = 0; i < Nx; i++)
            {
                float px = X0 + (i + .5f) * Cell, best = float.MaxValue;
                for (int k = 0; k < rects.Count; k++)
                {
                    var r = rects[k];
                    float dx = Math.Max(Math.Max(r.x0 - px, 0f), px - r.x1), dy = Math.Max(Math.Max(r.y0 - py, 0f), py - r.y1);
                    float d = dx * dx + dy * dy;
                    if (d < best) best = d;
                }
                clear[j * Nx + i] = (float)Math.Sqrt(best);
            }
        }
    }

    /// <summary>What stops her on a floor, as plan rectangles: the walls (their windows too, not their doorways), the furniture,
    /// the stairs (downstairs the whole flight, first tread and all: she climbs from its foot; upstairs the stairwell and its
    /// rail), and the ends of the street in front of her door.</summary>
    public static List<(float x0, float y0, float x1, float y1)> Obstacles(int storey)
    {
        var rects = new List<(float x0, float y0, float x1, float y1)>();
        float w = GraceHomePlan.W, d = GraceHomePlan.D, ext = GraceHomePlan.ExtT, t = GraceHomePlan.WallT;
        foreach (var wall in GraceHomePlan.Walls)
        {
            if (wall.storey != storey) continue;
            var gaps = (ValueTuple<float, float, char>[])wall.gaps.Clone();
            Array.Sort(gaps, (a, b) => a.Item1.CompareTo(b.Item1));
            var segments = new List<(float from, float to)>();
            float cur = wall.from;
            foreach (var g in gaps)
            {
                if (g.Item1 > cur) segments.Add((cur, g.Item1));
                if (g.Item3 == 'w') segments.Add((g.Item1, g.Item2));
                cur = g.Item2;
            }
            if (cur < wall.to) segments.Add((cur, wall.to));
            foreach (var s in segments)
            {
                if (wall.exterior)
                {
                    bool low = wall.at < .01f;
                    if (wall.fixedY) rects.Add(low ? (s.from, -ext, s.to, 0f) : (s.from, d, s.to, d + ext));
                    else rects.Add(low ? (-ext, s.from, 0f, s.to) : (w, s.from, w + ext, s.to));
                }
                else if (wall.fixedY) rects.Add((s.from, wall.at - t * .5f, s.to, wall.at + t * .5f));
                else rects.Add((wall.at - t * .5f, s.from, wall.at + t * .5f, s.to));
            }
        }
        foreach (var f in GraceHomePlan.Furniture)
            if (f.storey == storey) rects.Add((f.x0, f.y0, f.x1, f.y1));
        if (storey == 0)
        {
            rects.Add((0f, GraceHomePlan.Void.y0, GraceHomePlan.Stair, GraceHomePlan.FirstFlight[0].y1));
            rects.Add((-.8f, d, -.6f, d + 2.6f));
            rects.Add((w + .6f, d, w + .8f, d + 2.6f));
            rects.Add((-.8f, d + 2.6f, w + .8f, d + 2.8f));
        }
        else
        {
            var top = GraceHomePlan.SecondFlight[GraceHomePlan.SecondFlight.Length - 1];
            rects.Add((0f, top.y1, GraceHomePlan.Stair + .03f, GraceHomePlan.Void.y1 + .03f));
            rects.Add((-.8f, d + ext, w + .8f, d + 2.8f));
        }
        return rects;
    }

    // ------------------------------------------------------------------ the grid

    public int CellOf(float x, float y)
    {
        int i = Math.Min(Nx - 1, Math.Max(0, (int)((x - X0) / Cell)));
        int j = Math.Min(Ny - 1, Math.Max(0, (int)((y - Y0) / Cell)));
        return j * Nx + i;
    }

    public (float x, float y) CentreOf(int cell) => (X0 + (cell % Nx + .5f) * Cell, Y0 + (cell / Nx + .5f) * Cell);

    /// <summary>How far (metres) the cell under (x, y) is from the nearest wall or piece of furniture.</summary>
    public float Clearance(float x, float y) => clear[CellOf(x, y)];

    /// <summary>A body of radius r fits at (x, y).</summary>
    public bool Fits(float x, float y, float r) => clear[CellOf(x, y)] >= r || ExactClearance(x, y) >= r;

    /// <summary>How far (metres) (x, y) itself is from the nearest wall or piece of furniture (not its cell's middle).</summary>
    public float ExactClearance(float x, float y)
    {
        float best = float.MaxValue;
        foreach (var r in rects)
        {
            float dx = Math.Max(Math.Max(r.x0 - x, 0f), x - r.x1), dy = Math.Max(Math.Max(r.y0 - y, 0f), y - r.y1);
            best = Math.Min(best, dx * dx + dy * dy);
        }
        return (float)Math.Sqrt(best);
    }

    // The grid cell to start or end a way on for the point (x, y): its own cell, or, when the point sits on a cell's edge and
    // its own cell's middle is a hair too close to something, the nearest neighbouring cell that fits. -1 when none does.
    int EndCell(float x, float y, float r)
    {
        int c = CellOf(x, y);
        if (clear[c] >= r) return c;
        if (ExactClearance(x, y) < r) return -1;
        int ci = c % Nx, cj = c / Nx, best = -1;
        float bestD = float.MaxValue;
        for (int j = cj - 1; j <= cj + 1; j++)
            for (int i = ci - 1; i <= ci + 1; i++)
            {
                if (i < 0 || j < 0 || i >= Nx || j >= Ny || clear[j * Nx + i] < r) continue;
                var (px, py) = CentreOf(j * Nx + i);
                float d = (px - x) * (px - x) + (py - y) * (py - y);
                if (d < bestD) { bestD = d; best = j * Nx + i; }
            }
        return best;
    }

    // The straight line between two cells' centres keeps a body of radius r clear (sampled every half cell, as walks.py does).
    bool SeesCells(int a, int b, float r)
    {
        var (x0, y0) = CentreOf(a);
        var (x1, y1) = CentreOf(b);
        return Sees(x0, y0, x1, y1, r);
    }

    /// <summary>A body of radius r can walk straight from (x0, y0) to (x1, y1).</summary>
    public bool Sees(float x0, float y0, float x1, float y1, float r)
    {
        float dx = x1 - x0, dy = y1 - y0;
        int n = Math.Max(1, (int)(Math.Sqrt(dx * dx + dy * dy) / (Cell * .5f)));
        for (int k = 0; k <= n; k++)
            if (clear[CellOf(x0 + dx * k / n, y0 + dy * k / n)] < r) return false;
        return true;
    }

    /// <summary>The nearest point to (x, y), within reach metres, where a body of radius r fits (her target when Ace was
    /// crouched behind the sofa, say). Null when there is none.</summary>
    public (float x, float y)? Nearest(float x, float y, float r, float reach = 1.5f)
    {
        if (Fits(x, y, r)) return (x, y);
        int c = CellOf(x, y), ci = c % Nx, cj = c / Nx, rings = (int)Math.Ceiling(reach / Cell);
        int best = -1;
        float bestD = float.MaxValue;
        for (int ring = 1; ring <= rings && best < 0; ring++)
            for (int j = cj - ring; j <= cj + ring; j++)
                for (int i = ci - ring; i <= ci + ring; i++)
                {
                    if (Math.Abs(i - ci) != ring && Math.Abs(j - cj) != ring) continue;
                    if (i < 0 || j < 0 || i >= Nx || j >= Ny || clear[j * Nx + i] < r) continue;
                    float di = i - ci, dj = j - cj, dd = di * di + dj * dj;
                    if (dd < bestD) { bestD = dd; best = j * Nx + i; }
                }
        if (best < 0) return null;
        return CentreOf(best);
    }

    // ------------------------------------------------------------------ her way on one floor

    static readonly int[] DI = { 1, -1, 0, 0, 1, 1, -1, -1 }, DJ = { 0, 0, 1, -1, 1, -1, 1, -1 };
    static readonly float[] DC = { 1f, 1f, 1f, 1f, 1.41421356f, 1.41421356f, 1.41421356f, 1.41421356f };
    float[] gScore;
    int[] cameFrom;
    int[] stamp;
    int search;
    readonly MinHeap open = new MinHeap();
    readonly List<int> cells = new List<int>();

    /// <summary>
    /// Her way on this floor from (x0, y0) to (x1, y1) for a body of radius r: the corners she walks through, the first point
    /// her own start and the last her own goal. Null when either end has no room for her or nothing joins them.
    /// </summary>
    public List<(float x, float y)> Way(float x0, float y0, float x1, float y1, float r)
    {
        int s = EndCell(x0, y0, r), g = EndCell(x1, y1, r);
        if (s < 0 || g < 0) return null;
        int n = Nx * Ny;
        if (gScore == null) { gScore = new float[n]; cameFrom = new int[n]; stamp = new int[n]; }
        search++;
        open.Clear();
        Touch(s);
        gScore[s] = 0f;
        cameFrom[s] = -1;
        int gi = g % Nx, gj = g / Nx;
        open.Push(s, H(s % Nx, s / Nx, gi, gj));
        bool found = false;
        while (open.Count > 0)
        {
            int c = open.Pop(out float popped);
            if (c == g) { found = true; break; }
            int ci = c % Nx, cj = c / Nx;
            float gc = gScore[c];
            if (popped > gc + H(ci, cj, gi, gj) + 1e-4f) continue;   // a stale entry
            for (int k = 0; k < 8; k++)
            {
                int ni = ci + DI[k], nj = cj + DJ[k];
                if (ni < 0 || nj < 0 || ni >= Nx || nj >= Ny) continue;
                int nc = nj * Nx + ni;
                if (clear[nc] < r) continue;
                float ng = gc + DC[k];
                if (stamp[nc] == search && ng >= gScore[nc]) continue;
                Touch(nc);
                gScore[nc] = ng;
                cameFrom[nc] = c;
                open.Push(nc, ng + H(ni, nj, gi, gj));
            }
        }
        if (!found) return null;
        cells.Clear();
        for (int c = g; c != -1; c = cameFrom[c]) cells.Add(c);
        cells.Reverse();
        // Pulled straight: from each kept cell, the farthest later cell she can walk to directly.
        var way = new List<(float x, float y)> { (x0, y0) };
        int at = 0;
        while (at < cells.Count - 1)
        {
            int to = cells.Count - 1;
            while (to > at + 1 && !SeesCells(cells[at], cells[to], r)) to--;
            if (to < cells.Count - 1) way.Add(CentreOf(cells[to]));
            at = to;
        }
        way.Add((x1, y1));
        return way;
    }

    void Touch(int c)
    {
        if (stamp[c] == search) return;
        stamp[c] = search;
        gScore[c] = float.MaxValue;
    }

    static float H(int i, int j, int gi, int gj)
    {
        float di = gi - i, dj = gj - j;
        return (float)Math.Sqrt(di * di + dj * dj);
    }

    /// <summary>The length (metres) of a way on the flat.</summary>
    public static float Length(List<(float x, float y)> way)
    {
        if (way == null) return float.NaN;
        float sum = 0f;
        for (int i = 0; i < way.Count - 1; i++)
        {
            float dx = way[i + 1].x - way[i].x, dy = way[i + 1].y - way[i].y;
            sum += (float)Math.Sqrt(dx * dx + dy * dy);
        }
        return sum;
    }

    // ------------------------------------------------------------------ the stairs, and her way anywhere in the house

    /// <summary>The foot of the stairs (in the hall) and their top (on the landing): where her ways meet the flights.</summary>
    public static (float x, float y) Foot => Station("stair foot");
    public static (float x, float y) Top => Station("stair top");

    /// <summary>A station's plan point by its name in GraceHomePlan.Stations.</summary>
    public static (float x, float y) Station(string name)
    {
        foreach (var s in GraceHomePlan.Stations) if (s.name == name) return (s.x, s.y);
        throw new ArgumentException("No station called " + name);
    }

    /// <summary>The flights' line, foot to top: plan (x, y) and the height of the tread under it (metres).</summary>
    public static (float x, float y, float h)[] Flights()
    {
        var first = GraceHomePlan.FirstFlight;
        var second = GraceHomePlan.SecondFlight;
        float x = GraceHomePlan.Stair * .5f;
        return new[]
        {
            (x, first[0].y1, 0f),
            (x, first[first.Length - 1].y0, GraceHomePlan.HalfLanding.top),
            (x, GraceHomePlan.HalfLanding.y0, GraceHomePlan.HalfLanding.top),
            (x, second[second.Length - 1].y0, GraceHomePlan.Up),
        };
    }

    /// <summary>How long (seconds) the stairs take her, foot to top or back: the flights at her stairs speed, the half landing at
    /// her walk.</summary>
    public static float StairsSeconds(float walk = GraceHomePlan.HerWalk, float stairs = GraceHomePlan.HerStairs)
    {
        var f = Flights();
        double first = Math.Sqrt(Math.Pow(f[0].y - f[1].y, 2) + Math.Pow(f[1].h - f[0].h, 2));
        double landing = Math.Abs(f[1].y - f[2].y);
        double second = Math.Sqrt(Math.Pow(f[2].y - f[3].y, 2) + Math.Pow(f[3].h - f[2].h, 2));
        return (float)(first / stairs + landing / walk + second / stairs);
    }

    /// <summary>
    /// Her way anywhere in the house, both floors: points with their floor (0 or 1) and height (metres), the stairs between
    /// when the floors differ. Null when there is no way. ways[0] is the ground floor's, ways[1] upstairs'.
    /// </summary>
    public static List<(int storey, float x, float y, float h)> Route(GraceHomeWays[] ways, int fromStorey, float x0, float y0,
                                                                      int toStorey, float x1, float y1, float r)
    {
        var route = new List<(int storey, float x, float y, float h)>();
        void Leg(int storey, float ax, float ay, float bx, float by)
        {
            var way = ways[storey].Way(ax, ay, bx, by, r);
            if (way == null) { route = null; return; }
            float h = storey == 0 ? 0f : GraceHomePlan.Up;
            foreach (var p in way)
                if (route.Count == 0 || route[route.Count - 1].storey != storey || route[route.Count - 1].x != p.x || route[route.Count - 1].y != p.y)
                    route.Add((storey, p.x, p.y, h));
        }
        if (fromStorey == toStorey) { Leg(fromStorey, x0, y0, x1, y1); return route; }
        var foot = Foot;
        var top = Top;
        var flights = Flights();
        if (fromStorey == 0)
        {
            Leg(0, x0, y0, foot.x, foot.y);
            if (route == null) return null;
            foreach (var f in flights) route.Add((f.h >= GraceHomePlan.Up - .01f ? 1 : 0, f.x, f.y, f.h));
            Leg(1, top.x, top.y, x1, y1);
        }
        else
        {
            Leg(1, x0, y0, top.x, top.y);
            if (route == null) return null;
            for (int i = flights.Length - 1; i >= 0; i--) route.Add((flights[i].h >= GraceHomePlan.Up - .01f ? 1 : 0, flights[i].x, flights[i].y, flights[i].h));
            Leg(0, foot.x, foot.y, x1, y1);
        }
        return route;
    }

    // ------------------------------------------------------------------ a small binary heap (no PriorityQueue in Unity's profile)

    sealed class MinHeap
    {
        int[] items = new int[1024];
        float[] keys = new float[1024];
        public int Count { get; private set; }

        public void Clear() => Count = 0;

        public void Push(int item, float key)
        {
            if (Count == items.Length) { Array.Resize(ref items, Count * 2); Array.Resize(ref keys, Count * 2); }
            int i = Count++;
            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (keys[parent] <= key) break;
                items[i] = items[parent];
                keys[i] = keys[parent];
                i = parent;
            }
            items[i] = item;
            keys[i] = key;
        }

        public int Pop(out float key)
        {
            int top = items[0];
            key = keys[0];
            int last = items[--Count];
            float lastKey = keys[Count];
            int i = 0;
            while (true)
            {
                int child = 2 * i + 1;
                if (child >= Count) break;
                if (child + 1 < Count && keys[child + 1] < keys[child]) child++;
                if (keys[child] >= lastKey) break;
                items[i] = items[child];
                keys[i] = keys[child];
                i = child;
            }
            if (Count > 0) { items[i] = last; keys[i] = lastKey; }
            return top;
        }
    }
}
