using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

// ---------------------------------------------------------------------------
// GRACE'S NEW HOUSE, WALKED (lab; 16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md §3, §7)
//
// Added by Fixit Fidget > Night > Grace's new house 4 (GraceHomeLab: the house built into the playing scene only, nobody home).
// Once the night has begun and the lab start has put Ace on the pavement at her door, it walks the house the way a player
// would steer (a direction on screen, turned by the camera's yaw: as Break-ins 3's walk check does):
//   1. E at her door, and in: the blink takes Ace into the house; the house view is on; the camera is with him at once (it would
//      otherwise fly 900 m: CafeViewMode.WarpToAce);
//   2. every one of Ace's ways (GraceHomePlan.AceWays: the hall to the cups, the front room loop, the kitchen loop, up the
//      stairs, the bedroom loop, the back loop), getting from one to the next by her ways round the house (GraceHomeWays, with
//      Ace's body): a leg where he makes no headway for 2.5 s is a problem (he's put at its end and goes on), and time in the
//      air on the stairs is measured;
//   3. back down and out through her front door: the blink puts him on her stoop, the house view off, the camera with him.
// Photos from the game's own cameras: the house view at each way, first person in each room. The end line:
// "[Grace's new house] Walk: PASS ..." or "[Grace's new house] Walk: FAILED, N problem(s) ...".
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class GraceHomeWalkLab : MonoBehaviour
{
    const string Tag = "[Grace's new house] ";
    const float Reach = .35f, StuckAfter = 2.5f, LegSeconds = 30f, CameraNear = 40f;

    GraceHouse house;
    CafeViewMode view;
    PlayerMovement mover;
    CharacterController capsule;
    Transform ace;
    GraceHomeWays[] ways;
    readonly StringBuilder report = new();
    string folder;
    int problems, photos;
    float worstAir;
    string worstAirWhere = "";

    IEnumerator Start()
    {
        house = GetComponent<GraceHouse>();
        float began = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - began < 180f)
        {
            NightWalk night = NightWalk.Instance;
            if (view == null) view = FindAnyObjectByType<CafeViewMode>();
            if (night != null && night.Active && view != null && house != null && house.door != null && !NightCycle.Blinking)
            {
                float ahead = house.door.Outside(view.transform.position);
                if (ahead > 1.5f && ahead < 3.5f) break;
            }
            yield return null;
        }
        folder = Path.Combine("Logs", "Night", "grace-home-walk-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(folder);
        report.AppendLine("GRACE'S NEW HOUSE, WALKED AT NIGHT " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " (the house built for this Play session only; nobody home)");
        if (view == null || house == null || house.door == null)
        {
            Finish("the night, Ace or her door never came");
            yield break;
        }
        ace = view.transform;
        mover = ace.GetComponent<PlayerMovement>();
        capsule = ace.GetComponent<CharacterController>();
        ways = new[] { new GraceHomeWays(0), new GraceHomeWays(1) };
        // Nobody's home tonight: her bedroom doors stand open (with her at home, GraceAtHome shuts them at bedtime and Ace opens them).
        foreach (string door in new[] { GraceHomeDoor.BedroomFromLanding, GraceHomeDoor.BedroomFromPhotoRoom })
            if (house.Door(door) != null) house.Door(door).SetNow(1f);
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Photo("at-her-door", false, 0f);

        // 1. In through her door.
        report.AppendLine();
        report.AppendLine("Through her front door:");
        // Up onto her stoop (E is offered there: GraceDoorZone), E, and in.
        Vector3 stoop = house.door.DoorwayPoint + house.door.Outward * 1.0f;
        float t0 = Time.time;
        while (Flat(stoop - ace.position).magnitude > .3f && Time.time - t0 < 8f)
        {
            Steer(stoop);
            yield return null;
        }
        Stop();
        yield return new WaitForSecondsRealtime(.4f);
        house.LetAceIn();
        Check(house.LetIns == 1, $"E on her stoop let Ace in ({house.LetIns} time(s), {house.door.Outside(ace.position):0.00} m in front of her door)");
        Vector3 inside = house.door.DoorwayPoint - house.door.Outward * 1.2f;
        t0 = Time.time;
        while (house.BlinksIn == 0 && Time.time - t0 < 10f)
        {
            Steer(inside);
            yield return null;
        }
        Stop();
        Check(house.BlinksIn == 1, $"a walk in through her open door: the blink took Ace into the house ({house.BlinksIn} blink(s) in {Time.time - t0:0.0} s)");
        if (house.BlinksIn == 0)
        {
            yield return Photo("stuck-at-her-door", false, 0f);
            Finish("Ace never got through her door: nothing more to walk");
            yield break;
        }
        yield return CameraWatch("going in");
        Check(house.InCell(ace.position), "Ace is in her house (" + Where() + ")");
        Check(house.Viewing, "the house view is on");
        yield return Photo("just-inside-her-front-door", false, 0f);
        yield return Photo("first-person-down-her-hall", true, Yaw(1.6f, 5f), 4f);

        // 2. Ace's ways, ground floor then upstairs.
        report.AppendLine();
        report.AppendLine("Ace's ways (his body, standing, at the walking pace a player's stick asks):");
        foreach (var way in GraceHomePlan.AceWays)
        {
            // The plan draws "the hall to the cups" from her stoop: in her new house that stretch is the street's (the blink), so
            // the way here starts inside her front door.
            var points = new List<(float x, float y)>();
            foreach (var p in way.points) if (p.y < GraceHomePlan.D - .5f) points.Add(p);
            if (points.Count == 0) continue;
            yield return Go(way.storey, points[0].x, points[0].y, "to the start of " + way.name);
            yield return Photo("way-" + Safe(way.name), false, 0f);
            for (int i = 1; i < points.Count; i++)
            {
                var p = points[i];
                yield return Leg(way.storey, p.x, p.y, $"{way.name}, point {i + 1}");
                if (i == points.Count / 2)
                {
                    var next = points[Mathf.Min(i + 1, points.Count - 1)];
                    yield return Photo("first-person-" + Safe(way.name), true, Yaw(next.x, next.y), 6f);
                }
            }
        }
        // A look down from the half landing at her front door (the scare's view, two treads down the upper flight is hers).
        yield return Go(0, 1.6f, 10.0f, "back down to the hall");
        Line(true, $"time in the air at most {worstAir:0.00} s{(worstAirWhere.Length > 0 ? " (" + worstAirWhere + ")" : "")}");
        if (worstAir > .6f) Check(false, "Ace fell for more than 0.6 s somewhere (a gap in the floor or the stairs)");

        // 3. Out through her front door.
        report.AppendLine();
        report.AppendLine("Out through her front door:");
        var gap = GraceHouse.FrontDoorGap;
        float x = (gap.from + gap.to) * .5f;
        yield return Go(0, x, GraceHomePlan.D - 1.0f, "to her front door, inside");
        t0 = Time.time;
        Vector3 out1 = house.World(x, GraceHomePlan.D + .5f);
        while (house.BlinksOut == 0 && Time.time - t0 < 10f)
        {
            Steer(out1);
            yield return null;
        }
        Stop();
        Check(house.BlinksOut == 1, $"her front door opened as Ace came to it, and the blink put him outside ({house.BlinksOut} blink(s) in {Time.time - t0:0.0} s)");
        yield return CameraWatch("coming out");
        float outside = house.door.Outside(ace.position);
        Check(!house.InCell(ace.position) && outside > .3f && outside < 2.2f, $"Ace is on her stoop, {outside:0.00} m in front of her street door");
        Check(!house.Viewing, "the house view is off");
        yield return Photo("out-on-her-stoop", false, 0f);
        Finish(null);
    }

    // ------------------------------------------------------------------ walking

    // To a point of the plan by her ways round the house (with Ace's body), across the stairs if it's on the other floor.
    IEnumerator Go(int storey, float x, float y, string what)
    {
        Vector3 at = house.Plan(view.AceFeet);
        int from = at.z > GraceHomePlan.Up - .6f ? 1 : 0;
        // Her ways' grid with a body a little slimmer than Ace's (the plan's 0.34 m: walks.py's), so the stations at the foot and the top of
        // the stairs are on it; his capsule slides along whatever it brushes, as a player's does.
        var route = GraceHomeWays.Route(ways, from, at.x, at.y, storey, x, y, .34f);
        if (route == null)
        {
            Line(false, $"{what}: no way round the house from plan {at.x:0.00}, {at.y:0.00} (storey {from}) to {x:0.00}, {y:0.00} (storey {storey}); walked straight");
            problems++;
            yield return Leg(storey, x, y, what);
            yield break;
        }
        foreach (var p in route)
            yield return Leg(p.storey, p.x, p.y, what, p.h);
    }

    IEnumerator Leg(int storey, float x, float y, string what, float h = float.NaN)
    {
        float z = float.IsNaN(h) ? (storey == 0 ? 0f : GraceHomePlan.Up) : h;
        Vector3 target = house.World(x, y, z);
        float start = Time.time, bestAt = Time.time, best = Flat(target - ace.position).magnitude, air = 0f;
        while (Time.time - start < LegSeconds)
        {
            Vector3 to = Flat(target - ace.position);
            float d = to.magnitude;
            if (d <= Reach) break;
            if (d < best - .03f) { best = d; bestAt = Time.time; }
            else if (Time.time - bestAt > StuckAfter)
            {
                Line(false, $"{what}: stuck {best:0.00} m short of plan {x:0.00}, {y:0.00} for {StuckAfter:0.0} s at {Where()}; put there");
                problems++;
                Put(target);
                break;
            }
            Steer(target);
            air = capsule != null && !capsule.isGrounded ? air + Time.deltaTime : 0f;
            if (air > worstAir) { worstAir = air; worstAirWhere = what; }
            yield return null;
        }
        Stop();
    }

    // The way a player steers: a direction on screen, turned by the camera's yaw; slower as the point comes up.
    void Steer(Vector3 target)
    {
        if (mover == null) return;
        Vector3 to = Flat(target - ace.position);
        float d = to.magnitude;
        if (d < 1e-3f) { Stop(); return; }
        Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, view.MovementYaw, 0f)) * (to / d);
        float pace = Mathf.Clamp(d / 1.2f, .45f, 1f);
        mover.ScriptedInput = new Vector2(local.x, local.z) * pace;
    }

    void Stop()
    {
        if (mover != null) mover.ScriptedInput = Vector2.zero;
    }

    void Put(Vector3 floor)
    {
        bool was = capsule != null && capsule.enabled;
        if (capsule != null) capsule.enabled = false;
        float lift = capsule != null ? capsule.height * .5f - capsule.center.y + .05f : 1.05f;
        ace.position = floor + Vector3.up * lift;
        if (capsule != null) capsule.enabled = was;
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    float Yaw(float x, float y)
    {
        Vector3 d = Flat(house.World(x, y) - ace.position);
        if (house.InCell(ace.position) == false) d = Flat(house.Street(x, y) - ace.position);
        return d.sqrMagnitude < 1e-6f ? view.MovementYaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    }

    string Where()
    {
        Vector3 p = house.Plan(view.AceFeet);
        return $"plan {p.x:0.00}, {p.y:0.00}, {p.z:0.00} m up ({(house.InCell(ace.position) ? "in the house" : "in the street")})";
    }

    // The camera through a blink: for a second after it, never further than CameraNear from Ace (a fly would be hundreds of metres).
    IEnumerator CameraWatch(string what)
    {
        while (NightCycle.Blinking) yield return null;
        float far = 0f, until = Time.realtimeSinceStartup + 1f;
        while (Time.realtimeSinceStartup < until)
        {
            if (view.isometricCamera != null) far = Mathf.Max(far, Vector3.Distance(view.isometricCamera.transform.position, ace.position));
            yield return null;
        }
        Check(far < CameraNear, $"{what}: the camera stayed with Ace (at most {far:0.0} m from him in the second after the blink)");
    }

    // ------------------------------------------------------------------ photos and the report

    IEnumerator Photo(string name, bool firstPerson, float yaw, float pitch = 0f)
    {
        if (firstPerson && view.SetFirstPerson(true))
        {
            view.LookTo(yaw, pitch);
            yield return new WaitForSecondsRealtime(1.1f);
        }
        string file = $"{++photos:00}-{name}.png";
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, file));
        yield return new WaitForEndOfFrame();
        yield return null;
        report.AppendLine($"      photo {file} ({(firstPerson ? "first person" : "the house view")}; {Where()})");
        if (firstPerson)
        {
            view.SetFirstPerson(false);
            yield return new WaitForSecondsRealtime(.9f);
        }
    }

    void Check(bool ok, string line)
    {
        if (!ok) problems++;
        Line(ok, line);
    }

    void Line(bool ok, string line) => report.AppendLine((ok ? "  ok       " : "  PROBLEM  ") + line);

    static string Safe(string s)
    {
        var b = new StringBuilder();
        foreach (char ch in s) b.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-');
        return b.ToString().Trim('-');
    }

    void Finish(string failedBecause)
    {
        Stop();
        if (failedBecause != null) { problems++; report.AppendLine("PROBLEM: " + failedBecause); }
        report.AppendLine();
        report.AppendLine(problems == 0 ? "PASS" : problems + " problem(s)");
        string path = folder != null ? Path.Combine(folder, "report.txt") : null;
        if (path != null) File.WriteAllText(path, report.ToString());
        string line = Tag + (problems == 0 ? "Walk: PASS. " : $"Walk: FAILED, {problems} problem(s). ") + (folder ?? "") + "\n" + report;
        if (problems == 0) Debug.Log(line); else Debug.LogError(line);
        enabled = false;
    }
}
