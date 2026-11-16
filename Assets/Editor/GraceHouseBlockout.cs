#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// GRACE'S NEW HOUSE, STEP 1: THE GREY BLOCK-OUT (16 Nov 2026; the plan is the "Grace's House Plan" page, its numbers
// Tools/claude/grace_house/house.py, read here through GraceHomePlan)
//
//   Fixit Fidget > Night > Grace's new house 1 - The block-out: build, check and photograph (nothing kept)
//
// His note of 15 Nov: "it should be wider or bigger, because its very constricted when i go inside the house ... everyones
// interior design of the houses should be open, so that ace can sneak around in the houses." Before any art, the new plan
// stands here at full size as plain boxes, the way a level is blocked out: moving a wall is cheap until the art goes on.
//
// It builds in a temporary scene far from the city (Origin), checks, photographs, and closes that scene again: nothing is
// kept and nothing in the open scene changes (the open scene's sun is switched off for the photos and on again straight
// after, so only the block-out's own light falls on it). The checks:
//   * Ace's capsule (PlayerMovement's: 0.77 m across with its skin, 2 m tall) all along each of his ways round her, and the
//     room it has to spare;
//   * her body (0.6 m across, 1.7 m tall) all along each of her walks (walks.py works them out from the plan);
//   * every room has two ways in or more (Hitman's loops: so Ace can always move round whoever is watching);
//   * the flights: how steep (today's are 39.8 degrees), and headroom all the way up;
//   * for the kit pass, as information: what she sees from each of her spots (GraceNight's cone and reach), and her night's
//     hours (GraceNight.Usual) against her walks here at GraceAtHome's speeds.
// Photos (Logs/Night/grace-blockout-<time>/): each floor from above, each floor from the game's height, and ten in first
// person at Ace's eye (1.65 m standing, 0.92 m crouched) or hers. report.txt says it all again in words.
// The lab queue reads the last line: "[Grace block-out] PASS" or "FAILED".
internal static class GraceHouseBlockout
{
    const string Tag = "[Grace block-out] ";
    const string MenuPath = "Fixit Fidget/Night/Grace's new house 1 - The block-out: build, check and photograph (nothing kept)";
    static readonly Vector3 Origin = new Vector3(640f, 0f, -640f);

    // Ace (PlayerMovement) and her (GraceAtHome's speeds, as walks.py used them).
    const float AceStandingEye = 1.65f, AceCrouchedEye = .92f, StepLift = .12f;
    const float HerBodyTall = 1.7f, HerSeatedEye = 1.25f, HerStandingEye = 1.6f, InBedEye = .85f;
    const float NightSecondsPerHour = 48f, WindowSeconds = 8f, InBedBeforeLampOff = 4f;
    const float TodaysFlight = 39.8f;

    [MenuItem(MenuPath)]
    static void Run()
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night",
            "grace-blockout-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)));
        Directory.CreateDirectory(folder);
        var build = new Build();
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only: stop Play first.");
            build.Open();
            build.House();
            Physics.SyncTransforms();
            var report = new Report();
            report.Title($"Grace's new house 1 - the block-out, {DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}");
            report.Text($"The plan: {GraceHomePlan.W:0.#} x {GraceHomePlan.D:0.#} m a floor ({GraceHomePlan.W * GraceHomePlan.D:0} m2; today's house about 22 m2, one room), " +
                        $"ceilings {GraceHomePlan.Ceil0:0.0} m down and {GraceHomePlan.Ceil1:0.0} m up. Built as {build.Count} boxes in a temporary scene, layer {build.Layer}.");
            AceWays(build, report);
            HerWalks(build, report);
            WaysIn(report);
            Stairs(build, report);
            HerEyes(build, report);
            HerNight(report);
            Photos(build, folder, report);
            report.Finish(folder);
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "FAILED: " + e.Message + "\n" + e);
        }
        finally
        {
            build.Close();
        }
    }

    [MenuItem(MenuPath, true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // ------------------------------------------------------------------------------------------------- the report

    sealed class Report
    {
        readonly StringBuilder text = new StringBuilder();
        public int Problems;
        public readonly List<string> Summary = new List<string>();
        public void Title(string line) { text.AppendLine(line); }
        public void Text(string line) { text.AppendLine(line); }
        public void Section(string title) { text.AppendLine(); text.AppendLine(title); }
        public void Check(bool ok, string line) { if (!ok) Problems++; text.AppendLine((ok ? "  ok       " : "  PROBLEM  ") + line); }
        public void Note(string line) { text.AppendLine("           " + line); }
        public void Finish(string folder)
        {
            string head = (Problems == 0 ? "All clear." : Problems + " problem(s).") + " " + string.Join("; ", Summary) + ".";
            File.WriteAllText(Path.Combine(folder, "report.txt"), head + "\n\n" + text);
            string line = Tag + (Problems == 0 ? "PASS: " : "FAILED: ") + head + " " + folder + "\n\n" + text;
            if (Problems == 0) Debug.Log(line); else Debug.LogError(line);
        }
    }

    // ------------------------------------------------------------------------------------------------- the checks

    // Ace's capsule standing, its feet at (plan x, y) on a floor: what it touches, or null.
    static string AceTouches(Build b, float x, float y, float floor, float radius)
    {
        Vector3 feet = World(x, y, floor);
        Vector3 bottom = feet + Vector3.up * (radius + StepLift), top = feet + Vector3.up * (PlayerMovement.StandingHeight - radius);
        if (top.y < bottom.y) top = bottom;
        Collider[] hits = Physics.OverlapCapsule(bottom, top, radius, b.Mask, QueryTriggerInteraction.Ignore);
        return hits.Length == 0 ? null : string.Join(", ", hits.Select(h => h.name).Distinct().Take(3));
    }

    static IEnumerable<Vector2> Along((float x, float y)[] points, float step)
    {
        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector2 a = new Vector2(points[i].x, points[i].y), d = new Vector2(points[i + 1].x, points[i + 1].y) - a;
            int n = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / step));
            for (int k = i == 0 ? 0 : 1; k <= n; k++) yield return a + d * (k / (float)n);
        }
    }

    static void AceWays(Build b, Report report)
    {
        float body = PlayerMovement.BodyRadius - .01f;
        report.Section($"Ace's ways round her (his capsule {2f * PlayerMovement.BodyRadius:0.00} m across and {PlayerMovement.StandingHeight:0.0} m tall, every 5 cm; " +
                       "\"room\" is how much more he could spread each side and still pass):");
        float least = float.MaxValue;
        foreach (var way in GraceHomePlan.AceWays)
        {
            float floor = way.storey == 0 ? 0f : GraceHomePlan.Up;
            string hit = null;
            Vector2 at = default, tightest = default;
            float room = float.MaxValue;
            foreach (Vector2 p in Along(way.points, .05f))
            {
                string touch = AceTouches(b, p.x, p.y, floor, body);
                if (touch != null) { hit = touch; at = p; break; }
                // The room here: the widest capsule that still fits (to 1 cm), less Ace's own.
                float lo = body, hi = body + .6f;
                for (int i = 0; i < 7; i++)
                {
                    float mid = (lo + hi) * .5f;
                    if (AceTouches(b, p.x, p.y, floor, mid) == null) lo = mid; else hi = mid;
                }
                if (lo - body < room) { room = lo - body; tightest = p; }
            }
            if (hit == null) least = Mathf.Min(least, room);
            report.Check(hit == null, hit == null
                ? $"{way.name}: clear all the way; {room * 100f:0} cm of room each side at the tightest (plan {tightest.x:0.00}, {tightest.y:0.00})"
                : $"{way.name}: runs into {hit} at plan ({at.x:0.00}, {at.y:0.00})");
        }
        if (least < float.MaxValue) report.Summary.Add($"Ace's {GraceHomePlan.AceWays.Length} ways clear ({least * 100f:0} cm to spare each side at the tightest)");
    }

    static void HerWalks(Build b, Report report)
    {
        float r = GraceHomePlan.HerRadius - .01f;
        report.Section($"Her walks (her body {2f * GraceHomePlan.HerRadius:0.0} m across, {HerBodyTall:0.0} m tall, every 5 cm on the flat; " +
                       $"{GraceHomePlan.HerWalk:0.0} m/s, the stairs {GraceHomePlan.HerStairs:0.00} m/s):");
        int clear = 0;
        foreach (var walk in GraceHomePlan.HerWalks)
        {
            string hit = null;
            Vector2 at = default;
            foreach (var leg in walk.legs)
            {
                foreach (Vector2 p in Along(leg.points, .05f))
                {
                    Vector3 feet = World(p.x, p.y, leg.floor);
                    Collider[] hits = Physics.OverlapCapsule(feet + Vector3.up * (r + StepLift), feet + Vector3.up * (HerBodyTall - r), r, b.Mask, QueryTriggerInteraction.Ignore);
                    if (hits.Length > 0) { hit = string.Join(", ", hits.Select(h => h.name).Distinct().Take(3)); at = p; break; }
                }
                if (hit != null) break;
            }
            if (hit == null) clear++;
            string stairs = walk.stairs > 0f ? $" and {walk.stairs:0.0} s on the stairs" : "";
            report.Check(hit == null, hit == null
                ? $"{walk.name} ({walk.step}): {walk.flat:0.0} m on the flat{stairs}, {walk.seconds:0.0} s"
                : $"{walk.name}: her body runs into {hit} at plan ({at.x:0.00}, {at.y:0.00})");
        }
        report.Summary.Add($"her {clear} of {GraceHomePlan.HerWalks.Length} walks clear");
    }

    // Every opening between two rooms (or a room and outside), from the plan's walls; the stairs join the hall and the landing.
    static void WaysIn(Report report)
    {
        report.Section("Ways into each room (every door, opening and the stairs; 2 or more, so Ace can go round whoever watches):");
        var ways = new Dictionary<string, List<string>>();
        string RoomAt(int storey, float x, float y)
        {
            foreach (var room in GraceHomePlan.Rooms)
                if (room.storey == storey && x > room.x0 && x < room.x1 && y > room.y0 && y < room.y1) return room.name;
            return storey == 0 ? "outside" : null;
        }
        void Add(string room, string other)
        {
            if (room == null || room == "outside") return;
            if (!ways.TryGetValue(room, out var list)) ways[room] = list = new List<string>();
            list.Add(other ?? "?");
        }
        foreach (var wall in GraceHomePlan.Walls)
            foreach (var gap in wall.gaps)
            {
                if (gap.kind == 'w') continue;
                float mid = (gap.from + gap.to) * .5f, off = .3f;
                float ax = wall.fixedY ? mid : wall.at - off, ay = wall.fixedY ? wall.at - off : mid;
                float bx = wall.fixedY ? mid : wall.at + off, by = wall.fixedY ? wall.at + off : mid;
                string a = RoomAt(wall.storey, ax, ay), c = RoomAt(wall.storey, bx, by);
                Add(a, c); Add(c, a);
            }
        Add(RoomAt(0, 1.75f, 10.8f), "the stairs up"); Add(RoomAt(1, 1.75f, 5.0f), "the stairs down");
        bool all = true;
        foreach (var room in GraceHomePlan.Rooms.Select(r => (r.storey, r.name)).Distinct())
        {
            ways.TryGetValue(room.name, out var list);
            int n = list?.Count ?? 0;
            all &= n >= 2;
            report.Check(n >= 2, $"{(room.storey == 0 ? "down" : "up")}, {room.name}: {n} ({(list == null ? "none" : string.Join(", ", list))})");
        }
        report.Summary.Add(all ? "every room has 2 ways in or more" : "a room with fewer than 2 ways in");
    }

    static void Stairs(Build b, Report report)
    {
        var first = GraceHomePlan.FirstFlight;
        var second = GraceHomePlan.SecondFlight;
        float run1 = first[0].y1 - first[0].y0, rise1 = first[0].top;
        float run2 = second[0].y1 - second[0].y0, rise2 = second[0].top - GraceHomePlan.HalfLanding.top;
        float a1 = Mathf.Atan2(rise1, run1) * Mathf.Rad2Deg, a2 = Mathf.Atan2(rise2, run2) * Mathf.Rad2Deg;
        report.Section($"The stairs ({first.Length} + {second.Length} treads, a half landing at {GraceHomePlan.HalfLanding.top:0.0} m, {GraceHomePlan.Stair:0.0} m wide):");
        report.Check(a1 <= 40f && a2 <= 40f, $"the first flight {a1:0.0} degrees ({rise1 * 100f:0} cm risers, {run1 * 100f:0} cm treads), the second {a2:0.0} ({rise2 * 100f:0.#} cm, {run2 * 100f:0} cm); today's {TodaysFlight:0.0}");
        // Headroom: Ace's capsule standing on each tread in turn (every 10 cm up the stairs), touching nothing but the stairs.
        var touches = new List<string>();
        float r = PlayerMovement.BodyRadius - .01f;
        var treads = first.Concat(new[] { GraceHomePlan.HalfLanding }).Concat(second).ToArray();
        float yFoot = first[0].y1, yTop = second[second.Length - 1].y0;
        for (float y = yFoot - .05f; y > yTop + .05f; y -= .1f)
        {
            float h = treads.First(t => y >= t.y0 && y < t.y1).top;
            Vector3 feet = World(GraceHomePlan.Stair * .5f, y, h);
            var hits = Physics.OverlapCapsule(feet + Vector3.up * (r + StepLift), feet + Vector3.up * (PlayerMovement.StandingHeight - r), r, b.Mask, QueryTriggerInteraction.Ignore)
                .Where(c => !c.name.StartsWith("Stairs", StringComparison.Ordinal)).Select(c => c.name).ToList();
            if (hits.Count > 0) touches.Add($"y {y:0.00}: {string.Join(", ", hits.Distinct().Take(2))}");
        }
        report.Check(touches.Count == 0, "headroom: Ace standing touches nothing all the way up" + (touches.Count > 0 ? " - touches at " + string.Join("; ", touches.Take(4)) : ""));
        report.Summary.Add($"flights {a1:0.0} and {a2:0.0} degrees");
    }

    // What she sees from each of her spots: the share of each of Ace's ways (points every 25 cm) where she'd see his head,
    // standing (1.8 m) and crouched (0.8 m): inside her reach and her cone, nothing between. Information, not a check.
    static void HerEyes(Build b, Report report)
    {
        report.Section($"What she sees from her spots (lit: {GraceNight.LitRange:0} m; her cone {GraceNight.Cone:0} degrees, {GraceNight.TvCone:0} watching TV; " +
                       "the share of each of Ace's ways where his head shows, standing / crouched):");
        foreach (var spot in GraceHomePlan.Her)
        {
            bool armchair = spot.name.Contains("armchair"), scare = spot.name.Contains("scare"), bed = spot.name.Contains("bed");
            float floor = scare ? GraceNight.Points.TheScare.h : spot.storey == 0 ? 0f : GraceHomePlan.Up;   // two treads down her upper flight (16 Nov)
            float eyeUp = armchair ? HerSeatedEye : bed ? InBedEye : HerStandingEye;
            float half = armchair ? GraceNight.TvCone * .5f : bed ? 80f : GraceNight.Cone * .5f;
            Vector3 eye = World(spot.x, spot.y, floor + eyeUp);
            Vector3 facing = PlanDirection(spot.facing);
            var seen = new List<string>();
            foreach (var way in GraceHomePlan.AceWays)
            {
                float wayFloor = way.storey == 0 ? 0f : GraceHomePlan.Up;
                int n = 0, standing = 0, crouched = 0;
                foreach (Vector2 p in Along(way.points, .25f))
                {
                    n++;
                    if (Sees(b, eye, facing, half, World(p.x, p.y, wayFloor + PlayerMovement.StandingHeight - .2f))) standing++;
                    if (Sees(b, eye, facing, half, World(p.x, p.y, wayFloor + PlayerMovement.CrouchedHeight - .2f))) crouched++;
                }
                if (standing > 0 || crouched > 0) seen.Add($"{way.name} {100 * standing / n}% / {100 * crouched / n}%");
            }
            report.Note($"{spot.name}: " + (seen.Count == 0 ? "none of Ace's ways" : string.Join("; ", seen)));
        }
    }

    static bool Sees(Build b, Vector3 eye, Vector3 facing, float half, Vector3 point)
    {
        Vector3 to = point - eye;
        if (to.magnitude > GraceNight.LitRange) return false;
        Vector3 flat = new Vector3(to.x, 0f, to.z);
        if (flat.sqrMagnitude > 1e-6f && Vector3.Angle(facing, flat) > half) return false;
        return !Physics.Linecast(eye, point, b.Mask, QueryTriggerInteraction.Ignore);
    }

    // Her usual night (GraceNight.Usual: the hours she sets out) walked through this house: each step begins at its hour or
    // when the one before it is done, whichever is later (GraceAtHome finishes a step before the next).
    static void HerNight(Report report)
    {
        float Seconds(string step) => GraceHomePlan.HerWalks.First(w => w.step == step).seconds;
        float Hours(float seconds) => seconds / NightSecondsPerHour;
        var plan = GraceNight.Usual;
        report.Section($"Her usual night in this house (her hours: {GraceNight.Describe(plan)}; the night {NightSecondsPerHour:0} s an hour):");
        float now = plan[0].at, end = GraceNight.NightStarts + 5f, late = 0f;
        var stretches = new List<string>();
        for (int i = 0; i < plan.Length; i++)
        {
            GraceNight.Act act = plan[i].act;
            bool afterTea = act == GraceNight.Act.Sit && i > 0 && plan[i - 1].act == GraceNight.Act.Tea;
            float next = i + 1 < plan.Length ? plan[i + 1].at : end;
            float start = Mathf.Max(now, plan[i].at);
            // Her lamp goes off no sooner than a few seconds after she's back in bed (GraceAtHome).
            if (act == GraceNight.Act.Sleep && i > 0 && (plan[i - 1].act == GraceNight.Act.Bed || plan[i - 1].act == GraceNight.Act.Water))
                start = Mathf.Max(start, now + Hours(InBedBeforeLampOff));
            float busy = act == GraceNight.Act.Tea ? Seconds("Tea") : afterTea ? Seconds("Sit") + WindowSeconds
                       : act == GraceNight.Act.Bed ? Seconds("Bed") : act == GraceNight.Act.Water ? Seconds("Water") : 0f;
            string what = act == GraceNight.Act.Tea ? "to the kettle" : afterTea ? "back with her tea, a moment at her window"
                        : act == GraceNight.Act.Bed ? "up to bed" : act == GraceNight.Act.Water ? "down for a glass of water and back to bed" : "";
            string still = act == GraceNight.Act.Sleep ? "asleep, her lamp off" : act == GraceNight.Act.Bed || act == GraceNight.Act.Water ? "in bed, her lamp on"
                         : "in her armchair, the TV on";
            float done = start + Hours(busy);
            if (start > plan[i].at + 1e-4f) late = Mathf.Max(late, (start - plan[i].at) * NightSecondsPerHour);
            var line = new StringBuilder(GraceNight.Clock(plan[i].at).PadRight(9));
            if (busy > 0f) line.Append($"{what}, {GraceNight.Clock(start)} to {GraceNight.Clock(done)} ({busy:0} s)");
            else if (act == GraceNight.Act.Sleep) line.Append($"her lamp off at {GraceNight.Clock(start)}");
            if (done < next)
            {
                line.Append(busy > 0f || act == GraceNight.Act.Sleep ? ", then " : "").Append($"{still} till {GraceNight.Clock(next)} ({(next - done) * NightSecondsPerHour:0} s)");
                if (busy > 0f || act == GraceNight.Act.Sit || act == GraceNight.Act.Sleep) stretches.Add($"{still.Split(',')[0]} {(next - done) * NightSecondsPerHour:0} s");
            }
            else line.Append($": {(done - next) * NightSecondsPerHour:0} s past her next hour, {GraceNight.Clock(next)}");
            report.Note(line.ToString());
            now = done;
        }
        report.Note("Her still stretches: " + string.Join(", ", stretches) + (late > 0f ? $". A step begins up to {late:0} s after its hour" : "") + ".");
    }

    // ------------------------------------------------------------------------------------------------- the photos

    static void Photos(Build b, string folder, Report report)
    {
        report.Section("Photos:");
        int written = 0;
        void Shot(string file, Func<Piece, bool> hide, Action<Camera> aim, int width = 1440, int height = 900, bool graceSeen = true)
        {
            string path = Path.Combine(folder, file);
            b.Grace.SetActive(graceSeen);
            if (b.Capture(path, hide, aim, width, height)) written++;
            b.Grace.SetActive(true);
            report.Note(file);
        }
        Vector3 Focus(float x, float y, float h) => World(x, y, h);
        void Orbit(Camera c, Vector3 focus, float yaw, float pitch, float distance, float fov)
        {
            Quaternion q = Quaternion.Euler(pitch, yaw, 0f);
            c.orthographic = false; c.fieldOfView = fov;
            c.transform.SetPositionAndRotation(focus - q * Vector3.forward * distance, q);
        }
        void Eye(Camera c, float x, float y, float h, float tx, float ty, float th, float fov)
        {
            Vector3 from = World(x, y, h), to = World(tx, ty, th);
            c.orthographic = false; c.fieldOfView = fov;
            c.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        }
        void Above(Camera c)
        {
            c.orthographic = true; c.orthographicSize = 8.95f;
            c.transform.SetPositionAndRotation(World(GraceHomePlan.W * .5f, 8.2f, 40f), Quaternion.Euler(90f, 0f, 0f));
        }
        float lens = GameSettings.FieldOfViewDefault, up = GraceHomePlan.Up;
        bool Upstairs(Piece p) => p.storey == 1;
        bool Ceilings(Piece p) => p.group == "ceiling";
        bool FirstPerson(Piece p) => p.group == "her-walk" || p.group == "ace-way" || p.group == "her-spot" || p.group == "ace";

        Shot("01-ground-floor-from-above.png", p => Upstairs(p) || Ceilings(p), Above, 1000, 1600);
        Shot("02-upstairs-from-above.png", Ceilings, Above, 1000, 1600);
        Shot("03-ground-floor-from-the-street-side.png", p => Upstairs(p) || Ceilings(p) || p.storey == 0 && (p.group == "ext-S" || p.group == "ext-W"),
            c => Orbit(c, Focus(4f, 7f, .6f), 30f, 55f, 26f, 40f));
        Shot("04-upstairs-from-the-street-side.png", p => Ceilings(p) || p.storey == 1 && (p.group == "ext-S" || p.group == "ext-W"),
            c => Orbit(c, Focus(4f, 7f, up + .6f), 30f, 55f, 26f, 40f));
        Shot("05-ground-floor-from-the-back.png", p => Upstairs(p) || Ceilings(p) || p.storey == 0 && (p.group == "ext-N" || p.group == "ext-E"),
            c => Orbit(c, Focus(4f, 7f, .6f), 210f, 55f, 26f, 40f));
        Shot("06-first-person-inside-her-front-door.png", FirstPerson, c => Eye(c, 1.75f, 13.3f, AceStandingEye, 1.75f, 3f, 1.3f, lens));
        Shot("07-first-person-her-front-room-from-the-hall.png", FirstPerson, c => Eye(c, 1.9f, 12f, AceStandingEye, 7.2f, 12.4f, 1f, lens));
        Shot("08-first-person-crouched-behind-her-sofa.png", FirstPerson, c => Eye(c, 3.25f, 11.2f, AceCrouchedEye, 6.45f, 13f, 1.1f, lens));
        // Her eye from the front edge of her chair (the block-out's chair is one solid box), toward the TV.
        Shot("09-her-view-from-her-armchair.png", FirstPerson, c => Eye(c, 6.93f, 12.54f, HerSeatedEye, 7.9f, 11.5f, 1f, lens), graceSeen: false);
        Shot("10-first-person-the-dining-room-from-the-pocket-doors.png", FirstPerson, c => Eye(c, 4.8f, 9.5f, AceStandingEye, 5.2f, 3f, 1f, lens));
        Shot("11-first-person-the-kitchen-from-the-dining-room.png", FirstPerson, c => Eye(c, 3.6f, 5.2f, AceStandingEye, 5.6f, .6f, 1.5f, lens));
        Shot("12-her-look-down-the-stairs-the-scare.png", FirstPerson,
            c => Eye(c, .55f, 8f, GraceHomePlan.HalfLanding.top + HerStandingEye, 1.1f, 14f, 1.2f, lens), graceSeen: false);
        Shot("13-first-person-the-landing-from-the-top-of-the-stairs.png", FirstPerson, c => Eye(c, .6f, 4.9f, up + AceStandingEye, 1.8f, 10.8f, up + 1.2f, lens));
        Shot("14-first-person-her-bedroom-from-its-door.png", FirstPerson, c => Eye(c, 2.1f, 10f, up + AceStandingEye, 7f, 11.8f, up + .7f, lens));
        Shot("15-first-person-the-photo-room-from-the-landing.png", FirstPerson, c => Eye(c, 2.1f, 6.8f, up + AceStandingEye, 7.9f, 6.7f, up + 1.3f, lens));
        report.Check(written == 15, $"{written} of 15 photos written");
        report.Summary.Add($"{written} photos");
    }

    // ------------------------------------------------------------------------------------------------- the build

    /// <summary>Plan (x, y) and a height to the world: x east, y toward the street (the world's -z).</summary>
    static Vector3 World(float x, float y, float h) => Origin + new Vector3(x, h, GraceHomePlan.D - y);

    /// <summary>A facing on the plan (degrees: 0 east, 90 toward the street) as a world direction.</summary>
    static Vector3 PlanDirection(float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
    }

    sealed class Piece
    {
        public Renderer renderer;
        public int storey;
        public string group;
    }

    sealed class Build
    {
        public int Layer { get; private set; } = 31;
        public LayerMask Mask => 1 << Layer;
        public int Count => pieces.Count;
        public GameObject Grace;

        readonly List<Piece> pieces = new List<Piece>();
        readonly List<Material> materials = new List<Material>();
        readonly Dictionary<string, Material> byColour = new Dictionary<string, Material>();
        readonly List<Light> sunsOff = new List<Light>();
        Scene temp, before;
        Transform root;
        Shader lit, unlit;

        public void Open()
        {
            for (int i = 31; i >= 8; i--)
                if (string.IsNullOrEmpty(LayerMask.LayerToName(i))) { Layer = i; break; }
            lit = Shader.Find("Universal Render Pipeline/Lit");
            unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;
            if (lit == null) throw new InvalidOperationException("URP's Lit shader isn't there.");
            before = SceneManager.GetActiveScene();
            temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temp);
            // The temporary scene's own light: flat ambient and two soft directional lights, no shadows (the ceilings would
            // darken every room: this shows shape, not mood).
            Color ambient = new Color(.60f, .61f, .64f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(ambient);
            RenderSettings.ambientProbe = sh;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            root = new GameObject("Grace's new house - block-out (temporary)").transform;
            root.gameObject.layer = Layer;
            Light key = Sun("Block-out key light", new Color(1f, .96f, .9f), .95f, Quaternion.Euler(55f, 35f, 0f));
            Sun("Block-out fill light", new Color(.86f, .9f, 1f), .32f, Quaternion.Euler(35f, 215f, 0f));
            RenderSettings.sun = key;
        }

        Light Sun(string name, Color colour, float intensity, Quaternion rotation)
        {
            var go = new GameObject(name) { layer = Layer };
            go.transform.SetParent(root, false);
            go.transform.rotation = rotation;
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = colour;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << Layer;
            return light;
        }

        public void Close()
        {
            foreach (Light l in sunsOff) if (l != null) l.enabled = true;
            sunsOff.Clear();
            if (before.IsValid() && before.isLoaded) SceneManager.SetActiveScene(before);
            if (temp.IsValid() && temp.isLoaded) EditorSceneManager.CloseScene(temp, true);
            foreach (Material m in materials) if (m != null) Object.DestroyImmediate(m);
            materials.Clear();
            byColour.Clear();
        }

        Material Paint(string hex, bool flat = false)
        {
            string key = hex + (flat ? " flat" : "");
            if (byColour.TryGetValue(key, out Material m)) return m;
            ColorUtility.TryParseHtmlString(hex, out Color c);
            m = new Material(flat ? unlit : lit) { hideFlags = HideFlags.HideAndDontSave, name = "Block-out " + key };
            m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .12f);
            materials.Add(m);
            byColour[key] = m;
            return m;
        }

        GameObject Shape(PrimitiveType type, string name, Material paint, int storey, string group, bool solid)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = Layer;
            go.transform.SetParent(root, false);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
            pieces.Add(new Piece { renderer = r, storey = storey, group = group });
            return go;
        }

        /// <summary>A box over a plan rectangle, from h0 to h1 metres up.</summary>
        GameObject Box(string name, float x0, float y0, float x1, float y1, float h0, float h1, Material paint, int storey, string group, bool solid = true)
        {
            if (x1 - x0 < .001f || y1 - y0 < .001f || h1 - h0 < .001f) return null;
            var go = Shape(PrimitiveType.Cube, name, paint, storey, group, solid);
            go.transform.position = World((x0 + x1) * .5f, (y0 + y1) * .5f, (h0 + h1) * .5f);
            go.transform.localScale = new Vector3(x1 - x0, h1 - h0, y1 - y0);
            return go;
        }

        /// <summary>A flat line on the floor along plan points (her walks, Ace's ways).</summary>
        void Line(string name, (float x, float y)[] points, float floor, float lift, Material paint, int storey, string group)
        {
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 a = World(points[i].x, points[i].y, floor + lift), c = World(points[i + 1].x, points[i + 1].y, floor + lift);
                float length = Vector3.Distance(a, c);
                if (length < .01f) continue;
                var go = Shape(PrimitiveType.Cube, name, paint, storey, group, false);
                go.transform.SetPositionAndRotation((a + c) * .5f, Quaternion.LookRotation(c - a));
                go.transform.localScale = new Vector3(.07f, .012f, length + .07f);
            }
        }

        GameObject Capsule(string name, float x, float y, float floor, float tall, float radius, Material paint, int storey, string group)
        {
            var go = Shape(PrimitiveType.Capsule, name, paint, storey, group, false);
            go.transform.position = World(x, y, floor + tall * .5f);
            go.transform.localScale = new Vector3(radius * 2f, tall * .5f, radius * 2f);
            return go;
        }

        public void House()
        {
            const string RoomFloor = "#B9B3A8", HallFloor = "#A7B2C0", Walls = "#F1EFEA", Ceiling = "#E6E3DD", Glass = "#9CC3E6",
                Cover = "#C49A6C", Tall = "#56606E", Seat = "#D9822B", Furn = "#7D8796", Tv = "#22262C", Cups = "#C8451A",
                Photo = "#8FB3D9", Wood = "#B08A5E", WoodDark = "#9A774F", Rail = "#3A3F47", Pavement = "#97968F", Stoop = "#B8B2A6", Post = "#2F3338",
                HerColour = "#E08A1E", AceColour = "#1F9E8F";
            float W = GraceHomePlan.W, D = GraceHomePlan.D, hall = GraceHomePlan.Hall, up = GraceHomePlan.Up, ext = GraceHomePlan.ExtT;
            var v = GraceHomePlan.Void;

            // Floors: the hall and the landing in their own colour (as the plan draws them).
            Box("Floor, rooms", hall, 0f, W, D, -.1f, 0f, Paint(RoomFloor), 0, "floor");
            Box("Floor, the hall", 0f, 0f, hall, D, -.1f, 0f, Paint(HallFloor), 0, "floor");
            float slab0 = GraceHomePlan.Ceil0;
            var upstairsFloors = new (float x0, float y0, float x1, float y1, string colour)[]
            {
                (hall, 0f, W, D, RoomFloor), (0f, 10.9f, hall, D, RoomFloor),
                (0f, 0f, hall, v.y0, HallFloor), (v.x1, v.y0, hall, v.y1, HallFloor), (0f, v.y1, hall, 10.9f, HallFloor),
            };
            foreach (var f in upstairsFloors)
            {
                Box("Floor upstairs", f.x0, f.y0, f.x1, f.y1, slab0, up, Paint(f.colour), 1, "floor");
                Box("Ceiling, ground floor", f.x0, f.y0, f.x1, f.y1, slab0 - .02f, slab0, Paint(Ceiling), 0, "ceiling", false);
            }
            Box("Ceiling, upstairs (the roof)", -ext, -ext, W + ext, D + ext, up + GraceHomePlan.Ceil1, up + GraceHomePlan.Ceil1 + .12f, Paint(Ceiling), 1, "ceiling", false);

            // Walls, with their doors' lintels and their windows' sills, heads and glass.
            foreach (var w in GraceHomePlan.Walls)
            {
                float floor = w.storey == 0 ? 0f : up;
                float top = w.storey == 0 ? (w.exterior ? up : slab0) : up + GraceHomePlan.Ceil1;
                float door = floor + (w.storey == 0 ? GraceHomePlan.DoorH0 : GraceHomePlan.DoorH1);
                float t0, t1;
                if (w.exterior) { bool low = w.at < .01f; t0 = low ? -ext : w.at; t1 = low ? 0f : w.at + ext; }
                else { t0 = w.at - GraceHomePlan.WallT * .5f; t1 = w.at + GraceHomePlan.WallT * .5f; }
                string group = !w.exterior ? "wall" : w.fixedY ? (w.at < .01f ? "ext-N" : "ext-S") : (w.at < .01f ? "ext-W" : "ext-E");
                float a0 = w.from, a1 = w.to;
                if (w.exterior && w.fixedY) { if (a0 < .01f) a0 = -ext; if (a1 > W - .01f) a1 = W + ext; }
                void Part(string name, float s0, float s1, float h0, float h1, Material paint, bool solid = true)
                {
                    if (w.fixedY) Box(name, s0, t0, s1, t1, h0, h1, paint, w.storey, group, solid);
                    else Box(name, t0, s0, t1, s1, h0, h1, paint, w.storey, group, solid);
                }
                string label = $"Wall {(w.storey == 0 ? "down" : "up")} {(w.fixedY ? "y" : "x")} {w.at:0.##}";
                float cur = a0;
                foreach (var gap in w.gaps.OrderBy(g => g.from))
                {
                    if (gap.from > cur) Part(label, cur, gap.from, floor, top, Paint(Walls));
                    if (gap.kind != 'w' && gap.kind != 'o') Part(label + " (over a door)", gap.from, gap.to, door, top, Paint(Walls));
                    else if (gap.kind == 'w')
                    {
                        Part(label + " (under a window)", gap.from, gap.to, floor, floor + GraceHomePlan.Sill, Paint(Walls));
                        Part(label + " (over a window)", gap.from, gap.to, floor + GraceHomePlan.WindowHead, top, Paint(Walls));
                        float mid = (t0 + t1) * .5f;
                        if (w.fixedY) Box("Window glass", gap.from, mid - .015f, gap.to, mid + .015f, floor + GraceHomePlan.Sill, floor + GraceHomePlan.WindowHead, Paint(Glass), w.storey, group);
                        else Box("Window glass", mid - .015f, gap.from, mid + .015f, gap.to, floor + GraceHomePlan.Sill, floor + GraceHomePlan.WindowHead, Paint(Glass), w.storey, group);
                    }
                    cur = Mathf.Max(cur, gap.to);
                }
                if (cur < a1) Part(label, cur, a1, floor, top, Paint(Walls));
            }

            // The stairs: solid blocks a tread at a time (every other one a shade darker, so they read from above), the half
            // landing, and the rail round the stairwell upstairs.
            int tread = 0;
            foreach (var t in GraceHomePlan.FirstFlight) Box("Stairs, first flight", 0f, t.y0, GraceHomePlan.Stair, t.y1, 0f, t.top, Paint(tread++ % 2 == 0 ? Wood : WoodDark), 0, "stairs");
            var hl = GraceHomePlan.HalfLanding;
            Box("Stairs, the half landing", 0f, hl.y0, GraceHomePlan.Stair, hl.y1, 0f, hl.top, Paint(Wood), 0, "stairs");
            foreach (var t in GraceHomePlan.SecondFlight) Box("Stairs, second flight", 0f, t.y0, GraceHomePlan.Stair, t.y1, 0f, t.top, Paint(tread++ % 2 == 0 ? WoodDark : Wood), 0, "stairs");
            float topTread = GraceHomePlan.SecondFlight[GraceHomePlan.SecondFlight.Length - 1].y1;
            Box("Rail round the stairwell", v.x1 - .03f, topTread, v.x1 + .03f, v.y1 + .03f, up, up + 1f, Paint(Rail), 1, "rail");
            Box("Rail round the stairwell", v.x0, v.y1 - .03f, v.x1, v.y1 + .03f, up, up + 1f, Paint(Rail), 1, "rail");

            // Furniture (5 mm in from its footprint, so pieces that touch don't flicker; the TV and the headboard sit on theirs).
            foreach (var f in GraceHomePlan.Furniture)
            {
                float floor = f.storey == 0 ? 0f : up;
                string colour = f.kind == "cover" ? Cover : f.kind == "tall" ? Tall : f.kind == "seat" ? Seat : f.kind == "tv" ? Tv : Furn;
                float inset = f.kind == "tv" || f.name == "headboard" ? .015f : .005f;
                float h0 = f.kind == "tv" ? floor + .62f : floor;
                Box(f.name, f.x0 + inset, f.y0 + inset, f.x1 - inset, f.y1 - inset, h0, floor + f.height, Paint(colour), f.storey, "furniture");
            }
            foreach (var c in GraceHomePlan.Cupboards)
                Box(c.cups ? "The cups' cupboard" : "Wall cupboard", c.x0, c.y0, c.x1, c.y1, GraceHomePlan.CupboardFrom, GraceHomePlan.CupboardTo, Paint(c.cups ? Cups : Furn), 0, "furniture");
            foreach (var p in GraceHomePlan.Photos)
                Box("Her photo", p.x0, p.y0, p.x1, p.y1, up + GraceHomePlan.PhotoFrom, up + GraceHomePlan.PhotoTo, Paint(Photo), 1, "furniture", false);

            // The street in front: the pavement, her stoop, her lamp post.
            Box("Pavement", -.6f, D + ext, W + .6f, D + 2.6f, -.25f, -.15f, Paint(Pavement), 0, "street");
            Box("Her stoop", .3f, D + ext, 1.9f, D + .9f, -.25f, 0f, Paint(Stoop), 0, "street");
            Box("Her lamp post", 7.54f, D + 1.04f, 7.66f, D + 1.16f, -.15f, 3.6f, Paint(Post), 0, "street");

            // Her walks and Ace's ways on the floors; her spots; her in her armchair; Ace crouched behind her sofa.
            foreach (var walk in GraceHomePlan.HerWalks)
                foreach (var leg in walk.legs) Line("Her walk: " + walk.name, leg.points, leg.floor, .008f, Paint(HerColour, true), leg.storey, "her-walk");
            foreach (var way in GraceHomePlan.AceWays)
                Line("Ace's way: " + way.name, way.points, way.storey == 0 ? 0f : up, .02f, Paint(AceColour, true), way.storey, "ace-way");
            foreach (var spot in GraceHomePlan.Her)
            {
                float floor = spot.name.Contains("scare") ? GraceNight.Points.TheScare.h : spot.storey == 0 ? 0f : up;
                var disc = Shape(PrimitiveType.Cylinder, "Her spot: " + spot.name, Paint(HerColour, true), spot.storey, "her-spot", false);
                disc.transform.position = World(spot.x, spot.y, floor + .03f);
                disc.transform.localScale = new Vector3(.45f, .012f, .45f);
            }
            Grace = Capsule("Grace, in her armchair", 6.45f, 13.05f, .45f, .9f, .24f, Paint(HerColour), 0, "grace");
            Capsule("Ace, crouched behind her sofa", 3.2f, 11.5f, 0f, PlayerMovement.CrouchedHeight, PlayerMovement.BodyRadius, Paint(AceColour), 0, "ace");
        }

        /// <summary>A photo: the pieces hide() picks are hidden for it; aim() points the camera. The open scene's own
        /// directional lights are off while it's taken.</summary>
        public bool Capture(string path, Func<Piece, bool> hide, Action<Camera> aim, int width, int height)
        {
            if (sunsOff.Count == 0)
                foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                    if (l.enabled && l.type == LightType.Directional && l.gameObject.scene != temp) { l.enabled = false; sunsOff.Add(l); }
            var hidden = pieces.Where(p => p.renderer != null && hide(p)).ToList();
            foreach (Piece p in hidden) p.renderer.forceRenderingOff = true;
            var go = new GameObject("Block-out camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.16f, .18f, .21f);
            cam.cullingMask = 1 << Layer;
            cam.nearClipPlane = .05f;
            cam.farClipPlane = 200f;
            cam.allowHDR = false;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                aim(cam);
                cam.aspect = width / (float)height;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + "a photo failed (" + Path.GetFileName(path) + "): " + e.Message);
                return false;
            }
            finally
            {
                RenderTexture.active = previous;
                cam.targetTexture = null;
                foreach (Piece p in hidden) if (p.renderer != null) p.renderer.forceRenderingOff = false;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(texture);
            }
        }
    }
}
#endif
