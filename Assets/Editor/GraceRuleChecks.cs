using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
#endif

// Rule checks for Grace at home (break-ins chunk C, 6 Oct 2026; claude/chunk-c-grace-at-home-plan.md): the days of the
// week, her night by the clock (a usual night and her Thursday), how fast her mark fills and drains, what a sound does
// to it, and the ways she walks in her house. Pure: no scene, no save file, no assets. Also compiled by the console checks
// (Tools/claude/grace_house/night: dotnet, no Unity).
//
// 16 Nov 2026, her new house (8 x 14 m a floor, two floors; the kit pass's tech design, claude/grace-house-kitpass-design-
// 2026-11-16.md §1 calls 3 and 4): her new hours (one cup of tea, bed at 12:50, water at 2:15); playtest 4's budgets measured
// as her real still time, her night walked (GraceNight.Walk: her walks and what she does on them), not from one hour to the
// next ("in a house this size a step's walk is change, not waiting"); every step done before the next one's hour; her ways on
// the plan (GraceHomeWays: her stations fit her and join, the stairs only where the floors change, her walks as the plan times
// them, wherever Ace can crouch by her cover she can come to look); her creaky board, her creaky tread and her bedroom doors
// against her ears in bed; and the scare's landing light off on time from where she stops on her stairs. Her old house's map
// (GraceHouseMap: 29 spots, 33 ways, the 2.4 m way limit, the stairs' block) is retired with it.
public static class GraceRuleChecks
{
#if UNITY_EDITOR
    [MenuItem("Fixit Fidget/Checks/Grace at home rules")]
    public static void Run()
    {
        int count = RunAll();
        Debug.Log("[Grace at home rules] PASS: " + count + " assertions. No scene, save or asset changes.\n" + string.Join("\n", Report()));
    }
#endif

    /// <summary>Night 2's player is on her stoop by about 11:15 (the bins done at 11 PM): playtest 4's waiting starts here.</summary>
    public const float OnHerStoop = 23.25f;

    public static int RunAll()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }
        bool Near(float a, float b, float within = 1e-3f) => Math.Abs(a - b) <= within;

        // ---------- the days of the week ----------
        Check(Weekdays.Of(1) == Weekdays.Monday && Weekdays.Of(4) == Weekdays.Thursday && Weekdays.Of(7) == Weekdays.Sunday
              && Weekdays.Of(8) == Weekdays.Monday && Weekdays.Of(11) == Weekdays.Thursday, "Day 1 is a Monday, Day 4 a Thursday, Day 8 the next Monday.");
        Check(Weekdays.Of(0) == -1 && Weekdays.Name(0) == "" && Weekdays.Label(0) == "Day 0", "Before the first day there is no weekday.");
        Check(Weekdays.Name(3) == "Wednesday" && Weekdays.Capital(5) == "FRIDAY" && Weekdays.Label(4) == "Thursday · Day 4",
            "The HUD and the recap say \"Thursday · Day 4\".");
        Check(Weekdays.IsThursday(4) && Weekdays.IsThursday(18) && !Weekdays.IsThursday(5) && !Weekdays.IsThursday(0), "Thursdays are days 4, 11, 18...");

        // ---------- her night by the clock (16 Nov 2026: her new house's hours, the design's call 3) ----------
        GraceNight.Step[] usual = GraceNight.Usual, thursday = GraceNight.Thursday;
        Check(GraceNight.For(1) == usual && GraceNight.For(3) == usual && GraceNight.For(4) == thursday && GraceNight.For(11) == thursday,
            "Six nights a week her usual night; the night after a Thursday, her odd one.");
        for (int i = 1; i < usual.Length; i++) Check(usual[i].at > usual[i - 1].at, "Her usual night's steps come in order.");
        for (int i = 1; i < thursday.Length; i++) Check(thursday[i].at > thursday[i - 1].at, "Her Thursday's steps come in order.");
        Check(usual.Length == 7, "Her usual night has seven steps (her new house: one cup of tea, bed at 12:50).");
        Check(usual[0].at == GraceNight.NightStarts && usual[0].act == GraceNight.Act.Sit, "At 11 PM she's in her armchair (the TV on).");
        Check(GraceNight.Clock(usual[1].at) == "11:35 PM" && usual[1].act == GraceNight.Act.Tea, "At 11:35 PM the kettle.");
        Check(GraceNight.Clock(usual[2].at) == "11:50 PM" && usual[2].act == GraceNight.Act.Sit, "At 11:50 PM back to her armchair with her tea.");
        Check(GraceNight.Clock(usual[3].at) == "12:50 AM" && usual[3].act == GraceNight.Act.Bed && usual[3].at == GraceNight.UsualBed, "At 12:50 AM up to bed.");
        Check(GraceNight.Clock(usual[4].at) == "1:20 AM" && usual[4].act == GraceNight.Act.Sleep && usual[4].at == GraceNight.UsualAsleep,
            "At 1:20 AM her lamp off, at the soonest: asleep.");
        Check(GraceNight.Clock(usual[5].at) == "2:15 AM" && usual[5].act == GraceNight.Act.Water && usual[5].at == GraceNight.UsualWater,
            "At 2:15 AM a glass of water.");
        Check(GraceNight.Clock(usual[6].at) == "3:25 AM" && usual[6].act == GraceNight.Act.Sleep, "At 3:25 AM asleep again.");
        Check(GraceNight.At(usual, GraceNight.Act.Bed) == GraceNight.UsualBed && GraceNight.At(usual, GraceNight.Act.Sit, 1) == usual[2].at
              && GraceNight.At(usual, GraceNight.Act.Sleep, 1) == usual[6].at && GraceNight.At(usual, GraceNight.Act.Tea, 1) < 0f
              && GraceNight.At(usual, GraceNight.Act.Out) < 0f && GraceNight.At(thursday, GraceNight.Act.Water) < 0f,
            "Her hours are found by what she sets out to do (the checks read them there); one cup of tea a night.");
        Check(thursday.Length == 4 && thursday[0].act == GraceNight.Act.Out && thursday[1].act == GraceNight.Act.ComeHome
              && GraceNight.Clock(GraceNight.ThursdayHome) == "1:30 AM" && GraceNight.Clock(thursday[1].at) == "1:00 AM"
              && thursday[1].at == GraceNight.ThursdayOnHerWay && thursday[1].at < GraceNight.ThursdayHome,
            "Thursdays she's out, on her way home from 1:00 AM, and in at her door at 1:30 AM.");
        Check(GraceNight.Clock(thursday[2].at) == "1:50 AM" && thursday[2].act == GraceNight.Act.Bed
              && GraceNight.Clock(thursday[3].at) == "2:25 AM" && thursday[3].act == GraceNight.Act.Sleep,
            "Thursdays: bed at 1:50, asleep at 2:25.");
        Check(Array.FindIndex(thursday, s => s.act == GraceNight.Act.Water) < 0, "Thursdays there's no water (she has only just gone to bed).");
        Check(GraceNight.Now(usual, 22f) == 0 && GraceNight.Now(usual, 23f) == 0 && GraceNight.Now(usual, 23.5f) == 0
              && GraceNight.Now(usual, 23.6f) == 1 && GraceNight.Now(usual, 23.9f) == 2 && GraceNight.Now(usual, 24.9f) == 3
              && GraceNight.Now(usual, 25.4f) == 4 && GraceNight.Now(usual, 26.3f) == 5 && GraceNight.Now(usual, 27.5f) == 6
              && GraceNight.Now(usual, 28f) == 6,
            "The step under way is the last one begun.");
        Check(GraceNight.Now(thursday, 24f) == 0 && GraceNight.Now(thursday, 25.3f) == 1 && GraceNight.Now(thursday, 25.9f) == 2
              && GraceNight.Now(thursday, 26.5f) == 3, "Thursdays: out until she sets off, then home, bed, asleep.");
        Check(GraceNight.Clock(23f) == "11:00 PM" && GraceNight.Clock(24.5f) == "12:30 AM" && GraceNight.Clock(28f) == "4:00 AM",
            "The clock reads like the HUD's.");

        // ---------- her night as she walks it (the design's call 4: her real still time) ----------
        Check(GraceNight.Points.Missing.Count == 0, "Every point of her night is read from the plan (missing: " + string.Join(", ", GraceNight.Points.Missing) + ").");
        foreach (string walkName in new[] { GraceNight.WalkToTheKettle, GraceNight.WalkWithHerTea, GraceNight.WalkUpToBed, GraceNight.WalkForWater,
                                            GraceNight.WalkHomeOnThursday, GraceNight.WalkToBedOnThursday })
        {
            bool found = false;
            foreach (var w in GraceHomePlan.HerWalks)
                if (w.name == walkName) found = w.legs.Length > 0 && w.flat > 0f && w.seconds > 0f;
            Check(found, $"The plan times her walk \"{walkName}\" (GraceHomePlan.HerWalks).");
        }
        float stairEnds = Math.Abs(GraceNight.Points.StairFoot.y - GraceHomePlan.FirstFlight[0].y1)
                          + Math.Abs(GraceNight.Points.StairTop.y - GraceHomePlan.SecondFlight[GraceHomePlan.SecondFlight.Length - 1].y0);
        Check(Near(GraceNight.StairsSeconds(), GraceHomeWays.StairsSeconds() + stairEnds / GraceHomePlan.HerWalk, 1e-3f),
            "Her stairs as her night times them are her ways' flights and the steps on and off them.");
        GraceNight.Walked[] walked = GraceNight.Walk(usual), walkedThursday = GraceNight.Walk(thursday);
        Check(walked.Length == usual.Length && walkedThursday.Length == thursday.Length, "Every step of her night is walked.");
        for (int i = 0; i < walked.Length; i++)
        {
            Check(walked[i].start >= usual[i].at - 1e-5f && walked[i].done >= walked[i].start, $"Her {usual[i].act} at {GraceNight.Clock(usual[i].at)} starts at its hour or after.");
            if (i + 1 < walked.Length)
                Check(walked[i].done <= usual[i + 1].at + 1e-5f,
                    $"Her {usual[i].act} at {GraceNight.Clock(usual[i].at)} is done ({GraceNight.Clock(walked[i].done)}) before her {usual[i + 1].act} at {GraceNight.Clock(usual[i + 1].at)}.");
        }
        for (int i = 0; i + 1 < walkedThursday.Length; i++)
            Check(walkedThursday[i].done <= thursday[i + 1].at + 1e-5f,
                $"Her Thursday's {thursday[i].act} is done ({GraceNight.Clock(walkedThursday[i].done)}) before its next step at {GraceNight.Clock(thursday[i + 1].at)}.");
        Check(walkedThursday[1].start == GraceNight.ThursdayHome, "Thursdays she's in at her door at 1:30, her way home timed to it.");

        // Playtest 4 (10 Oct 2026, the veteran: waiting her out on Night 2 was risk-free): the numbers in real seconds, at the
        // night's 48 s an hour (NightWalk: 11 PM to 4 AM in four minutes), from her night as she walks it.
        const float SecondsAnHour = GraceNight.SecondsAnHour;
        float lampOff = walked[4].done, back = walked[5].done, lampOffAgain = walked[6].done;
        float waitForDark = (lampOff - OnHerStoop) * SecondsAnHour;
        float safe = (GraceNight.UsualWater - lampOff) * SecondsAnHour;
        float beforeDawn = (GraceNight.NightEnds - lampOffAgain) * SecondsAnHour;
        Check(waitForDark >= 100f && waitForDark <= 130f,
            $"Waiting her out from her stoop costs about two minutes of a four-minute night ({waitForDark:0} s: her lamp off at {GraceNight.Clock(lampOff)}).");
        Check(safe >= 40f && safe <= 60f, $"Then about {safe:0} s of a sleeping house before her bay lights up again at 2:15 (short, bounded).");
        Check(beforeDawn >= 25f && beforeDawn <= 45f,
            $"Missing that, about {beforeDawn:0} s between her lamp going off again ({GraceNight.Clock(lampOffAgain)}) and dawn, less the walk to the bins.");
        Check(back < usual[6].at, $"Back in bed from her glass of water ({GraceNight.Clock(back)}) before 3:25.");
        float longest = 0f;
        for (int i = 0; i + 1 < walked.Length && usual[i].act != GraceNight.Act.Bed; i++)
            longest = Math.Max(longest, (walked[i + 1].start - walked[i].done) * SecondsAnHour);
        Check(longest <= 40f, $"Up, her routine changes every 40 s or sooner (at most {longest:0} s still at a time): waiting isn't dead time.");
        Check(walked[0].done == usual[0].at && (walked[1].start - walked[0].done) * SecondsAnHour > 20f,
            "At nightfall she's settled in her armchair, and stays a while (the TV has her).");

        // Her front window: one pause a night, on the way back with her tea (the Sit after the Tea), from the real walk.
        float[] pauses = GraceNight.WindowPauses(usual);
        Check(pauses.Length == 1 && pauses[0] == usual[2].at, "Her usual night brings her to her front window once, with her tea (11:50 PM).");
        var watches = GraceNight.WindowWatches(usual);
        Check(watches.Length == 1 && watches[0].from > usual[2].at && Near((watches[0].to - watches[0].from) * SecondsAnHour, GraceNight.WindowSeconds, 1e-3f)
              && watches[0].to < walked[2].done && walked[2].windowFrom == watches[0].from,
            $"At her window {GraceNight.Clock(watches.Length > 0 ? watches[0].from : 0f)}-{GraceNight.Clock(watches.Length > 0 ? watches[0].to : 0f)}, " +
            "once she has walked there from the kettle, then on to her armchair.");
        Check(GraceNight.WindowWatches(thursday).Length == 0 && GraceNight.WindowWatches(usual, windowSeconds: 0f).Length == 0
              && GraceNight.WindowPauses(thursday).Length == 0 && GraceNight.WindowPauses(null).Length == 0,
            "Thursdays (and with no time at the glass) she doesn't stop at her window.");

        // ---------- her eyes ----------
        float closeLit = GraceNight.SeeRate(true, .5f, 7f, 0f, 55f, false, false, false);
        Check(Near(1f / closeLit, 1f, .01f), $"Close up in a lit room her mark fills in about 1 s ({1f / closeLit:0.00} s).");
        float edgeLit = GraceNight.SeeRate(true, 6.9f, 7f, 0f, 55f, false, false, false);
        Check(Near(1f / edgeLit, 2.97f, .02f), $"At the edge of her view, about 3 s ({1f / edgeLit:0.00} s).");
        float side = GraceNight.SeeRate(true, 1f, 7f, 54f, 55f, false, false, false);
        Check(1f / side > 2.9f, "Out of the corner of her eye, about 3 s too.");
        float dark = GraceNight.SeeRate(false, .5f, 3f, 0f, 55f, false, false, false);
        Check(Near(1f / dark, 3f), "In a dark room, about 3 s.");
        Check(GraceNight.SeeRate(true, 7.5f, 7f, 0f, 55f, false, false, false) == 0f && GraceNight.SeeRate(false, 3.2f, 3f, 0f, 55f, false, false, false) == 0f,
            "She sees 7 m in a lit room, 3 m in a dark one, no further.");
        Check(GraceNight.SeeRate(true, 1f, 7f, 56f, 55f, false, false, false) == 0f, "Outside her 110° she sees nothing.");
        Check(Near(GraceNight.SeeRate(true, 1f, 7f, 0f, 55f, true, false, false), closeLitAt(1f) * .5f, 1e-4f), "Half as fast while Ace sneaks.");
        Check(Near(GraceNight.SeeRate(true, 1f, 7f, 0f, 55f, false, true, false), closeLitAt(1f) * 2f, 1e-4f), "Twice as fast with Ace's torch on.");
        Check(Near(GraceNight.SeeRate(true, 1f, 7f, 0f, 30f, false, false, true), closeLitAt(1f) * .5f, .01f), "Half as fast while she watches TV.");
        Check(GraceNight.Range(false, true) == GraceNight.LitRange && GraceNight.Range(true, false) == 7f && GraceNight.Range(false, false) == 3f,
            "Ace's torch lights Ace up: she sees it as far as in a lit room.");
        Check(GraceNight.Cone == 110f && GraceNight.TvCone == 60f, "Her view is 110° wide; watching TV, the 60° toward the screen.");

        // ---------- her mark ----------
        float mark = GraceNight.Heard(0f);
        Check(Near(mark, GraceNight.Third), "A sound she hears takes her mark to a third (\"Hm?\").");
        Check(Near(GraceNight.Heard(.1f), GraceNight.Third), "Under a third, any sound takes it to a third.");
        mark = GraceNight.Heard(mark);
        Check(Near(mark, .5f), "Another sound while she listens adds a sixth.");
        mark = GraceNight.Heard(GraceNight.Heard(GraceNight.Heard(mark)));
        Check(Near(mark, GraceNight.SoundCap), "Sounds alone never take her past two thirds: she has to see Ace to catch Ace.");
        Check(Near(GraceNight.Heard(.9f), .9f), "A sound never lowers it.");
        Check(GraceNight.Seen(.5f, 1f, .3f) > .79f && GraceNight.Seen(.9f, 1f, 1f) == 1f && GraceNight.Caught(GraceNight.Seen(.9f, 1f, 1f)),
            "Seeing Ace fills it, never past full; full is caught.");
        Check(Near(GraceNight.Drained(.5f, 1f), .3f) && GraceNight.Drained(.1f, 5f) == 0f, "It drains a fifth a second, to nothing.");
        Check(!GraceNight.Caught(.99f), "Nearly full isn't caught.");
        Check(GraceNight.SearchFrom > GraceNight.Third && GraceNight.SearchFrom < GraceNight.SoundCap,
            "Two sounds in a row (or a good look at Ace, then gone) bring her to look; one doesn't.");
        Check(GraceNight.WakeSeconds == 20f && GraceNight.LookSeconds == 2f, "Woken for 20 s; at a third she looks for 2 s.");

        // ---------- her ways in her new house (GraceHomeWays, on the plan) ----------
        var points = new (string name, (float x, float y, float h) at)[]
        {
            ("her armchair", GraceNight.Points.Armchair), ("the kettle", GraceNight.Points.Kettle), ("the sink", GraceNight.Points.Sink),
            ("her window", GraceNight.Points.Window), ("her bed", GraceNight.Points.Bed), ("inside her front door", GraceNight.Points.InsideTheFrontDoor),
            ("the foot of her stairs", GraceNight.Points.StairFoot), ("the top of her stairs", GraceNight.Points.StairTop),
        };
        foreach (var p in points)
            Check(Ways[StoreyOf(p.at)].Fits(p.at.x, p.at.y, Radius), $"She fits at {p.name} (plan {p.at.x:0.00}, {p.at.y:0.00}): {Radius:0.00} m clear.");
        foreach (var a in points)
            foreach (var b in points)
            {
                var way = Way(a.at, b.at);
                Check(way != null, $"From {a.name} she can get to {b.name}.");
                int climbs = 0;
                for (int i = 1; i < way.Count; i++) if (Math.Abs(way[i].h - way[i - 1].h) > 1e-3f) climbs++;
                bool floors = StoreyOf(a.at) != StoreyOf(b.at);
                Check(floors ? climbs == 2 && OnTheFlights(way) : climbs == 0,
                    $"From {a.name} to {b.name}: {(floors ? "up or down her two flights, and nowhere else" : "on the one floor, no climb")} ({climbs} climb(s)).");
                // One check a way, whatever its corners (the QA read of 16 Nov, m7: one a corner made the count move with the
                // route, 789 on one machine and 794 on another for the same files, and a count that moves can hide a check
                // that didn't run).
                int cornersOutside = 0;
                string firstOutside = "";
                foreach (var q in way)
                    if (!(q.x > 0f && q.x < GraceHomePlan.W && q.y > 0f && q.y < GraceHomePlan.D))
                    {
                        if (cornersOutside++ == 0) firstOutside = $" (plan {q.x:0.00}, {q.y:0.00})";
                    }
                Check(cornersOutside == 0, $"From {a.name} to {b.name} her way stays inside her walls: {way.Count} corner(s), {cornersOutside} outside them{firstOutside}.");
            }
        // Her walks as she walks them (her ways, at her speeds) are her walks as her night is timed (the plan's walks, GraceNight.Walk):
        // the budgets above are her real still time. Her glass of water goes to the sink, the plan's to the kettle a metre along.
        var runtime = new (string walk, float seconds, float within)[]
        {
            (GraceNight.WalkToTheKettle, Seconds(GraceNight.Points.Armchair, GraceNight.Points.Kettle), .3f),
            (GraceNight.WalkWithHerTea, Seconds(GraceNight.Points.Kettle, GraceNight.Points.Window) + Seconds(GraceNight.Points.Window, GraceNight.Points.Armchair), .5f),
            (GraceNight.WalkUpToBed, Seconds(GraceNight.Points.Armchair, GraceNight.Points.Bed), .5f),
            (GraceNight.WalkForWater, Seconds(GraceNight.Points.Bed, GraceNight.Points.Sink) + Seconds(GraceNight.Points.Sink, GraceNight.Points.Bed), 1.5f),
            (GraceNight.WalkHomeOnThursday, Seconds(GraceNight.Points.InsideTheFrontDoor, GraceNight.Points.Kettle), 1f),
            (GraceNight.WalkToBedOnThursday, Seconds(GraceNight.Points.Kettle, GraceNight.Points.Bed), .5f),
        };
        foreach (var r in runtime)
        {
            float timed = GraceNight.Seconds(r.walk);
            Check(Math.Abs(r.seconds - timed) <= r.within,
                $"Her walk \"{r.walk}\" takes her {r.seconds:0.0} s; her night times it at {timed:0.0} s (within {r.within:0.0} s).");
        }
        Check(Seconds(GraceNight.Points.InsideTheFrontDoor, GraceNight.Points.Kettle) <= GraceNight.Seconds(GraceNight.WalkHomeOnThursday),
            "Thursdays she starts inside her front door, nearer the kettle than the plan's walk from the doorstep.");
        Check(Distance(GraceNight.Points.Armchair, GraceNight.Points.Window) > .5f && Distance(GraceNight.Points.Kettle, GraceNight.Points.Window) > 5f,
            "Her window is a place of its own: not her armchair (she never sees the street from it), well away from the kettle.");

        // Her cover (the plan's kind "cover": her sofa, her sideboard, the island, her bureau, the bedroom armchair, the boxes):
        // wherever Ace can crouch beside one, she can come and look there (her search walks round cover: GraceAtHome.LookFrom).
        int coverSides = 0;
        foreach (var f in GraceHomePlan.Furniture)
        {
            if (f.kind != "cover") continue;
            int sides = 0;
            const float AceRadius = .385f;
            float beside = AceRadius + .05f;
            foreach (var s in new[] { ((f.x0 + f.x1) * .5f, f.y0 - beside), ((f.x0 + f.x1) * .5f, f.y1 + beside), (f.x0 - beside, (f.y0 + f.y1) * .5f), (f.x1 + beside, (f.y0 + f.y1) * .5f) })
            {
                if (!Ways[f.storey].Fits(s.Item1, s.Item2, AceRadius)) continue;   // a wall, or another piece: no room for Ace there
                sides++;
                var near = Ways[f.storey].Nearest(s.Item1, s.Item2, Radius, 1.5f);
                var home = f.storey == 0 ? GraceNight.Points.Armchair : GraceNight.Points.Bed;
                Check(near.HasValue && Ways[f.storey].Way(home.x, home.y, near.Value.x, near.Value.y, Radius) != null,
                    $"Ace crouched by {f.name} (plan {s.Item1:0.00}, {s.Item2:0.00}): she can come within 1.5 m to look.");
            }
            Check(sides > 0, $"There's room for Ace beside {f.name}.");
            coverSides += sides;
        }
        Check(coverSides >= 9, $"Her cover gives Ace somewhere to crouch all round her house ({coverSides} sides of cover).");

        // ---------- her doors and her creaky boards, against her ears in bed ----------
        var pillow = GraceNight.Points.Pillow;
        float landingDoor = Distance(pillow, Raised(GraceNight.Points.LandingDoor, 1f)), photoRoomDoor = Distance(pillow, Raised(GraceNight.Points.PhotoRoomDoor, 1f));
        float board = Distance(pillow, GraceNight.Points.CreakyBoard), tread = Distance(pillow, GraceNight.Points.CreakyTread);
        Check(landingDoor <= GraceNight.CreakCarries && photoRoomDoor <= GraceNight.CreakCarries,
            $"Either of her bedroom doors opened at a walk creaks at her pillow (the landing's {landingDoor:0.00} m, the photo room's {photoRoomDoor:0.00} m; heard {GraceNight.CreakCarries:0} m).");
        Check(board <= GraceNight.CreakCarries && board > GraceNight.SoftCreakCarries,
            $"The creaky board outside her landing door wakes her at a walk, never sneaking ({board:0.00} m from her pillow; {GraceNight.CreakCarries:0} m, {GraceNight.SoftCreakCarries:0.0} m).");
        Check(tread > GraceNight.SoftCreakCarries, $"The creaky tread on her first flight, sneaking, is never heard from her bed ({tread:0.00} m).");
        Check(GraceNight.Points.CreakyTread.y > GraceHomePlan.FirstFlight[2].y0 && GraceNight.Points.CreakyTread.y < GraceHomePlan.FirstFlight[2].y1
              && GraceNight.Points.CreakyTread.h == GraceHomePlan.FirstFlight[2].top, "The creaky tread is her first flight's third from the bottom.");
        Check(Ways[1].Clearance(GraceNight.Points.CreakyBoard.x, GraceNight.Points.CreakyBoard.y) < .7f && Math.Abs(GraceNight.Points.CreakyBoard.y - GraceNight.Points.LandingDoor.y) < .01f,
            "The creaky board is on her landing, level with her landing door, the landing narrow there (every way past her door crosses it).");

        // ---------- the scare (the design's call 5): the landing light off on time from where she stops ----------
        Scare(out float hello, out float lightOff, out float walkBack, GraceNight.Points.TheScare);
        Check(GraceNight.Points.TheScare.h == GraceHomePlan.SecondFlight[GraceHomePlan.SecondFlight.Length - 3].top
              && GraceNight.Points.TheScare.x == GraceHomePlan.Stair * .5f,
            "The scare: she stops two treads down her upper flight from the top, on its line.");
        Check(lightOff >= NightScare.LightOffFrom && lightOff <= 11.5f && hello < lightOff - NightScare.ListenAtLeast,
            $"The scare: \"Hello?\" {hello:0.0} s after the creak, the landing light off at {lightOff:0.0} s (8 to 11.5 s; she walks back up in {walkBack:0.0} s).");
        return count;

        float closeLitAt(float d) => GraceNight.SeeRate(true, d, 7f, 0f, 55f, false, false, false);
    }

    /// <summary>Her night as the code runs it, in lines (the menu's log and the console checks print it): each step's hour, when she
    /// sets off and when she's done, the budgets, her walks, the scare, and her ears in bed.</summary>
    public static List<string> Report()
    {
        var lines = new List<string>();
        void Night(string name, GraceNight.Step[] plan)
        {
            lines.Add(name + ":");
            GraceNight.Walked[] w = GraceNight.Walk(plan);
            for (int i = 0; i < w.Length; i++)
            {
                string window = w[i].windowFrom >= 0f ? $", at her window {GraceNight.Clock(w[i].windowFrom)}-{GraceNight.Clock(w[i].windowTo)}" : "";
                lines.Add($"  {GraceNight.Clock(w[i].at),8} {w[i].act,-8} sets off {GraceNight.Clock(w[i].start),8}, done {GraceNight.Clock(w[i].done),8} " +
                          $"({(w[i].done - w[i].start) * GraceNight.SecondsAnHour:0.0} s){window}");
            }
        }
        Night("Her usual night (GraceNight.Walk)", GraceNight.Usual);
        Night("Her Thursday", GraceNight.Thursday);
        GraceNight.Walked[] u = GraceNight.Walk(GraceNight.Usual);
        float s = GraceNight.SecondsAnHour;
        lines.Add($"Budgets: waiting her out {(u[4].done - OnHerStoop) * s:0.0} s, the safe stretch {(GraceNight.UsualWater - u[4].done) * s:0.0} s, " +
                  $"before dawn {(GraceNight.NightEnds - u[6].done) * s:0.0} s; still in her armchair {(u[1].start - u[0].done) * s:0.0} s and {(u[3].start - u[2].done) * s:0.0} s.");
        lines.Add($"Her walks on her ways: to the kettle {Seconds(GraceNight.Points.Armchair, GraceNight.Points.Kettle):0.0} s, kettle to window " +
                  $"{Seconds(GraceNight.Points.Kettle, GraceNight.Points.Window):0.0} s, window to armchair {Seconds(GraceNight.Points.Window, GraceNight.Points.Armchair):0.0} s, " +
                  $"up to bed {Seconds(GraceNight.Points.Armchair, GraceNight.Points.Bed):0.0} s, bed to the sink and back " +
                  $"{Seconds(GraceNight.Points.Bed, GraceNight.Points.Sink) + Seconds(GraceNight.Points.Sink, GraceNight.Points.Bed):0.0} s, in at her front door to the kettle " +
                  $"{Seconds(GraceNight.Points.InsideTheFrontDoor, GraceNight.Points.Kettle):0.0} s, kettle to bed {Seconds(GraceNight.Points.Kettle, GraceNight.Points.Bed):0.0} s.");
        Scare(out float hello, out float off, out float back, GraceNight.Points.TheScare);
        Scare(out float hello1, out float off1, out _, GraceNight.Points.TheScareOneTread);
        lines.Add($"The scare: two treads down, \"Hello?\" at {hello:0.00} s, back up in {back:0.00} s, the landing light off at {off:0.00} s " +
                  $"(one tread down: \"Hello?\" at {hello1:0.00} s, off at {off1:0.00} s).");
        var pillow = GraceNight.Points.Pillow;
        lines.Add($"From her pillow: her landing door {Distance(pillow, Raised(GraceNight.Points.LandingDoor, 1f)):0.00} m, her photo room door " +
                  $"{Distance(pillow, Raised(GraceNight.Points.PhotoRoomDoor, 1f)):0.00} m, the creaky board {Distance(pillow, GraceNight.Points.CreakyBoard):0.00} m, " +
                  $"the creaky tread {Distance(pillow, GraceNight.Points.CreakyTread):0.00} m (a creak carries {GraceNight.CreakCarries:0} m, sneaking {GraceNight.SoftCreakCarries:0.0} m).");
        return lines;
    }

    // ---------- her ways, as GraceAtHome walks them ----------

    static GraceHomeWays[] ways;
    static GraceHomeWays[] Ways => ways ??= new[] { new GraceHomeWays(0), new GraceHomeWays(1) };
    /// <summary>Her body and the room her ways keep round it (GraceAtHome's: walks.py's).</summary>
    const float Radius = GraceHomePlan.HerRadius + GraceHomePlan.WayMargin;

    static int StoreyOf((float x, float y, float h) p) => p.h > GraceHomePlan.Up * .5f ? 1 : 0;

    // Her way between two points of her house (GraceHomeWays.Route, as GraceAtHome.RouteTo asks for it), each point with its height.
    static List<(float x, float y, float h)> Way((float x, float y, float h) a, (float x, float y, float h) b)
    {
        var route = GraceHomeWays.Route(Ways, StoreyOf(a), a.x, a.y, StoreyOf(b), b.x, b.y, Radius);
        if (route == null) return null;
        var way = new List<(float x, float y, float h)> { a };
        foreach (var p in route)
        {
            var last = way[way.Count - 1];
            if (Math.Abs(p.x - last.x) > 1e-4f || Math.Abs(p.y - last.y) > 1e-4f || Math.Abs(p.h - last.h) > 1e-4f) way.Add((p.x, p.y, p.h));
        }
        var end = way[way.Count - 1];
        if (Math.Abs(end.x - b.x) > 1e-4f || Math.Abs(end.y - b.y) > 1e-4f || Math.Abs(end.h - b.h) > 1e-4f) way.Add(b);
        return way;
    }

    // Seconds along a way at her speeds: up or down a flight at her stairs speed, the rest at her walk (GraceAtHome.StairsPace).
    static float Seconds(List<(float x, float y, float h)> way, float walk = GraceHomePlan.HerWalk, float stairs = GraceHomePlan.HerStairs)
    {
        double t = 0;
        for (int i = 1; i < way.Count; i++)
        {
            double dx = way[i].x - way[i - 1].x, dy = way[i].y - way[i - 1].y, dz = Math.Abs(way[i].h - way[i - 1].h);
            double flat = Math.Sqrt(dx * dx + dy * dy);
            t += Math.Sqrt(flat * flat + dz * dz) / (dz > .05 && dz > .3 * flat ? stairs : walk);
        }
        return (float)t;
    }

    static float Seconds((float x, float y, float h) a, (float x, float y, float h) b) => Seconds(Way(a, b));

    // Her two flights' ends are on her way (the foot of the first, the top of the second), the climbs between them.
    static bool OnTheFlights(List<(float x, float y, float h)> way)
    {
        var flights = GraceHomeWays.Flights();
        bool foot = false, top = false;
        foreach (var p in way)
        {
            if (Math.Abs(p.y - flights[0].y) < 1e-3f && Math.Abs(p.h - flights[0].h) < 1e-3f) foot = true;
            if (Math.Abs(p.y - flights[flights.Length - 1].y) < 1e-3f && Math.Abs(p.h - flights[flights.Length - 1].h) < 1e-3f) top = true;
        }
        return foot && top;
    }

    static float Distance((float x, float y, float h) a, (float x, float y, float h) b) =>
        (float)Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y) + (a.h - b.h) * (a.h - b.h));

    // A door's creak is made a metre over its threshold's middle (GraceAtHome.AceOpensTheDoors).
    static (float x, float y, float h) Raised((float x, float y, float h) p, float by) => (p.x, p.y, p.h + by);

    static float Heading((float x, float y, float h) from, (float x, float y, float h) to) => (float)(Math.Atan2(to.y - from.y, to.x - from.x) * 180.0 / Math.PI);

    static float Turn(float from, float to)
    {
        float d = (to - from) % 360f;
        if (d > 180f) d -= 360f;
        if (d < -180f) d += 360f;
        return Math.Abs(d) / GraceNight.TurnSpeed;
    }

    /// <summary>
    /// The scare as GraceAtHome plays it (TheScare), seconds after the creak: sat up in bed (NightScare.SitUpSeconds), out of bed
    /// and turned to her landing door, the door opened (GraceNight.OpenForTheScare), along her landing to the top of her stairs and
    /// down her upper flight to <paramref name="stop"/>, turned toward her front door: "Hello?"; she listens (NightScare.ListenFor)
    /// and walks back up to the top of her stairs, where the landing light goes off.
    /// </summary>
    public static void Scare(out float hello, out float lightOff, out float walkBack, (float x, float y, float h) stop)
    {
        var bed = GraceNight.Points.Bed;
        var top = GraceNight.Points.StairTop;
        var flights = GraceHomeWays.Flights();
        var flightTop = (flights[0].x, flights[flights.Length - 1].y, flights[flights.Length - 1].h);
        float outOfBed = Turn(Heading(GraceNight.Points.BedMiddle, bed), Heading(bed, GraceNight.Points.LandingDoor));
        var down = Way(bed, top);
        down.Add(flightTop);
        down.Add(stop);
        float arrive = Heading(flightTop, stop);
        hello = NightScare.SitUpSeconds + outOfBed + GraceNight.OpenForTheScare + Seconds(down) + Turn(arrive, Heading(stop, GraceNight.Points.FrontDoorMiddle));
        walkBack = Seconds(new List<(float x, float y, float h)> { stop, flightTop, top });
        lightOff = hello + NightScare.ListenFor(hello, walkBack) + walkBack;
    }
}
