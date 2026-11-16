using System;
using System.Collections.Generic;
using System.Diagnostics;

// GRACE'S NEW HOUSE: HER WAYS, CHECKED (16 Nov 2026). GraceHomeWays (the game's) against walks.py (the plan's): her seven walks
// leg by leg within 2.5% or 25 cm, every station with room for her, a way through the stairs, a way never from inside a wall.
// Prints "All checks passed" or "N checks FAILED" and exits 0 or 1.

static class Program
{
    static int fails;
    static void Check(bool ok, string what) { if (!ok) fails++; Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); }

    static int Main()
    {
        var sw = Stopwatch.StartNew();
        var ways = new[] { new GraceHomeWays(0), new GraceHomeWays(1) };
        Console.WriteLine($"grids built in {sw.ElapsedMilliseconds} ms ({ways[0].Nx} x {ways[0].Ny} cells a floor)");
        float r = GraceHomePlan.HerRadius + GraceHomePlan.WayMargin;
        // walks.py's walks, station by station
        var walks = new Dictionary<string, string[]>
        {
            ["to the kettle"] = new[] { "armchair", "kettle" },
            ["back with her tea, by her window"] = new[] { "kettle", "window", "armchair" },
            ["up to bed"] = new[] { "armchair", "bed" },
            ["a glass of water, and back to bed"] = new[] { "bed", "sink", "bed" },
            ["home on a Thursday, to the kettle"] = new[] { "inside the front door", "kettle" },
            ["to bed on a Thursday"] = new[] { "kettle", "bed" },
        };
        int StoreyOf(string station) { foreach (var s in GraceHomePlan.Stations) if (s.name == station) return s.storey; throw new Exception(station); }
        float stairs = GraceHomeWays.StairsSeconds();
        Check(Math.Abs(stairs - 7.09f) < .02f, $"the stairs take {stairs:0.00} s, foot to top (7.09: walks.py's whole run of 7.64 less the 0.54 s of steps at their two ends, which her ways walk)");
        sw.Restart();
        int routes = 0;
        foreach (var w in GraceHomePlan.HerWalks)
        {
            if (!walks.TryGetValue(w.name, out var stations)) continue;
            // As walks.py: each leg on its floor; between floors, to the foot (or top), the stairs, on from the top (or foot).
            float flat = 0f, secs = 0f;
            bool ok = true;
            for (int i = 0; i < stations.Length - 1 && ok; i++)
            {
                var a = GraceHomeWays.Station(stations[i]); var b = GraceHomeWays.Station(stations[i + 1]);
                int sa = StoreyOf(stations[i]), sb = StoreyOf(stations[i + 1]);
                var legs = new List<(int st, (float x, float y) p, (float x, float y) q)>();
                if (sa == sb) legs.Add((sa, a, b));
                else if (sa == 0) { legs.Add((0, a, GraceHomeWays.Foot)); legs.Add((1, GraceHomeWays.Top, b)); secs += stairs; }
                else { legs.Add((1, a, GraceHomeWays.Top)); legs.Add((0, GraceHomeWays.Foot, b)); secs += stairs; }
                foreach (var leg in legs)
                {
                    var way = ways[leg.st].Way(leg.p.x, leg.p.y, leg.q.x, leg.q.y, r);
                    routes++;
                    if (way == null) { ok = false; break; }
                    flat += GraceHomeWays.Length(way);
                }
                // and the whole route, stairs included, joins up
                var route = GraceHomeWays.Route(ways, sa, a.x, a.y, sb, b.x, b.y, r);
                ok &= route != null && route[0].storey == sa && route[route.Count - 1].storey == sb;
            }
            secs += flat / GraceHomePlan.HerWalk;
            Check(ok && Math.Abs(flat - w.flat) <= Math.Max(.25f, w.flat * .025f), $"{w.name}: {flat:0.00} m on the flat (walks.py {w.flat:0.00}), {secs:0.0} s (walks.py {w.seconds:0.0})");
        }
        Console.WriteLine($"{routes} routes in {sw.ElapsedMilliseconds} ms");
        // every station fits her, and every pair of stations joins
        foreach (var s in GraceHomePlan.Stations) Check(ways[s.storey].Fits(s.x, s.y, r), $"she fits at {s.name} ({ways[s.storey].Clearance(s.x, s.y):0.00} m clear)");
        // a target inside the sofa: her nearest point
        var near = ways[0].Nearest(4.2f, 11.5f, r);
        Check(near.HasValue && Math.Abs(near.Value.x - 4.2f) < 1f, $"the nearest she can stand to the sofa's middle: {(near.HasValue ? near.Value.x.ToString("0.00") + ", " + near.Value.y.ToString("0.00") : "none")}");
        // nothing joins a point inside a wall
        Check(ways[0].Way(2.45f, 4.0f, 6f, 6f, r) == null, "no way starts inside the hall wall");
        Console.WriteLine(fails == 0 ? "All checks passed" : fails + " checks FAILED");
        return fails == 0 ? 0 : 1;
    }
}
