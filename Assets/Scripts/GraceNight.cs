using System;
using System.Collections.Generic;

// ---------------------------------------------------------------------------
// GRACE'S NIGHT AND HER MARK: THE RULES (break-ins chunk C, 6 Oct 2026; claude/chunk-c-grace-at-home-plan.md §2-§4 and
// §7, all as Mansoor took them; claude/break-ins-spec.md §6 for the numbers)
//
// Her night by the night's clock (23 is 11 PM, 24 midnight, 26.25 is 2:15 AM; the night runs 11 PM to 4 AM in four minutes,
// 48 s an hour: 0.8 s of real time a minute), in her new house (16 Nov 2026; the kit pass's tech design, §1 call 3):
//
//   a usual night: 11:00 her armchair and the TV, 11:35 the kettle, 11:50 back to her armchair with her tea (a moment at her
//                  window on the way), 12:50 up to bed (the TV and her lamp off, the hall and landing lights on and off along
//                  her way, her bedside lamp on, her bedroom door shut behind her), 1:20 her lamp off (asleep), 2:15 a glass of
//                  water (down to the kitchen and back), 3:25 asleep again;
//   Thursdays:     out till late (the house dark), on her way home from 1:00, in at her front door at 1:30, the kettle, bed at
//                  1:50, asleep at 2:25, and no water.
//
// Why these hours (the design's call 3): her new house is 8 x 14 m a floor on two floors, and her walks in it take 10 to 46 s
// (GraceHomePlan.HerWalks; three to five times her old one-room house's), so one cup of tea a night, not two, and every step
// later, so that what she does still fits between her hours. Walked through the house (Walk, below: her walks and what she
// does on them, at the night's 48 s an hour) her usual night is:
//
//   11:00 in her armchair, the TV on, 28 s;
//   11:35 up (1 s), to the kettle (10 s), at it from 11:49;
//   11:50 back with her tea: at her window 12:04-12:14 (8 s), in her armchair again 12:18, 26 s;
//   12:50 up, to bed (19 s, her door shut behind her: 22 s all in), in bed 1:18; her lamp off 1:23;
//    2:15 her lamp on, down for a glass of water and back (46 s of walking, 54 s with her door both ways and the drink), in
//         bed 3:23; her lamp off 3:28.
//
// Playtest 4's budgets (10 Oct 2026; the veteran: "on the route a careful player takes ... Grace is asleep (Night 2)"; the lab
// waited 52 s on her stoop, then was in and out in 9 s) still hold, measured now as her real still time, not from one hour to
// the next (the design's call 4: in a house this size a step's walk is change, not waiting): on Night 2 (the bins done at
// 11 PM, her stoop by about 11:15) waiting her out costs about 102 s of real time to see her lamp go off (100 to 130: about
// two minutes of a four-minute night), and buys about 42 s of a sleeping house before her bay lights up again at 2:15 (40 to
// 60), or, missing that, about 26 s between her lamp going off again and dawn, less the walk to the bins (25 to 45).
// Meanwhile she's in her armchair facing the TV, the cups a house away, for two stretches (11:00-11:35 and 12:18-12:50: 28 and
// 26 s; 16 s of the first from her stoop), and on her feet through her house between them: going in while she's up is the
// play, and for whoever waits her routine changes every 40 s or sooner. Her Thursday walked: the kettle 1:45, in bed 2:21,
// her lamp off 2:26. Every usual night, not Night 2 only: his page in the notebook gives one bedtime, and only Night 2's
// errand is indoors.
//
// Her front window (12 Oct 2026, playtest 4's ★1, "Grace sees out of her front window"; since 16 Nov her window watch): on her
// way back from the kettle with her tea (each Sit step that follows a Tea step: 11:50) she stands at her front window for a
// moment before she sits down (GraceAtHome.windowSeconds, about 8 s: 12:04-12:14 by the night's clock, from the real walk from
// the kettle), looking out at the street. Those are the minutes the pavement in front of her door is watched: from anywhere
// else in her house she never sees the street. WindowPauses lists the hours her routine brings her to the glass, WindowWatches
// her minutes there, for the checks and the reports.
//
// Each step names what she sets out to do at its hour (Act). GraceAtHome walks her through it while the night runs; a
// jump in the clock (a check's SetHour) puts her where that step leaves her at once.
//
// Her mark (the "?" over her head) goes from 0 to 1:
//   * seeing Ace fills it: about 1 s close up in a lit room, about 3 s at the edge of her view or in the dark; half as fast
//     while Ace sneaks, twice as fast with Ace's torch on, half as fast while she watches TV (the TV has her attention);
//   * a sound she hears takes it to a third at once ("Hm?"); another while she's listening adds a sixth, but sounds alone
//     never take it past two thirds: to catch Ace she has to see Ace (chunk C's reading of the spec's "a sound adds a third":
//     footsteps come seven a second, and nobody is caught by a wall);
//   * when nothing has caught her eye or ear for a moment, it drains;
//   * at a third: "Hm?", and she turns to look; full: she has caught Ace.
//
// No Unity types: the console checks (Tools/claude/grace_house/night) compile this file, with GraceHomePlan.cs (her walks and
// her points are the plan's) and Weekdays.cs.
// ---------------------------------------------------------------------------
public static class GraceNight
{
    public enum Act { Out, Sit, Tea, Bed, Sleep, Water, ComeHome }

    public readonly struct Step
    {
        public readonly float at;
        public readonly Act act;

        public Step(float at, Act act)
        {
            this.at = at;
            this.act = act;
        }
    }

    const float Minute = 1f / 60f;

    /// <summary>The night's first hour (11 PM).</summary>
    public const float NightStarts = 23f;
    /// <summary>The night's last hour (4 AM): dawn.</summary>
    public const float NightEnds = 28f;
    /// <summary>The night's clock: 48 s of real time an hour (NightWalk: 11 PM to 4 AM in four minutes). GraceAtHome reads the
    /// night's own (NightWalk.HoursPerSecond); the checks and the reports use this.</summary>
    public const float SecondsAnHour = 48f;
    /// <summary>Thursdays: she comes in through her front door at 1:30 AM...</summary>
    public const float ThursdayHome = 25.5f;
    /// <summary>... on her way from 1:00 AM: out of sight until she has to set off from wherever the street can't be seen to be
    /// at her door at 1:30 (GraceAtHome works out where and when).</summary>
    public const float ThursdayOnHerWay = 25f;

    /// <summary>Her usual night's bedtime (12:50 AM: up the stairs) and when her lamp goes off (1:20 AM, at the soonest), for the
    /// checks and the copy that names them (LodgerStory.Bedtime).</summary>
    public const float UsualBed = 24f + 50f * Minute, UsualAsleep = 25f + 20f * Minute;
    /// <summary>Her glass of water (2:15 AM).</summary>
    public const float UsualWater = 26f + 15f * Minute;

    public static readonly Step[] Usual =
    {
        new Step(23f, Act.Sit),
        new Step(23f + 35f * Minute, Act.Tea),
        new Step(23f + 50f * Minute, Act.Sit),
        new Step(UsualBed, Act.Bed),
        new Step(UsualAsleep, Act.Sleep),
        new Step(UsualWater, Act.Water),
        new Step(27f + 25f * Minute, Act.Sleep),
    };

    public static readonly Step[] Thursday =
    {
        new Step(23f, Act.Out),
        new Step(ThursdayOnHerWay, Act.ComeHome),
        new Step(25f + 50f * Minute, Act.Bed),
        new Step(26f + 25f * Minute, Act.Sleep),
    };

    /// <summary>Her night on the night after day <paramref name="day"/> (its weekday: Day 4 is a Thursday).</summary>
    public static Step[] For(int day) => Weekdays.IsThursday(day) ? Thursday : Usual;

    /// <summary>The step under way at <paramref name="hour"/>: the last one that has begun (the first one before any has).</summary>
    public static int Now(Step[] plan, float hour)
    {
        int now = 0;
        for (int i = 0; i < plan.Length; i++) if (plan[i].at <= hour + 1e-4f) now = i;
        return now;
    }

    /// <summary>
    /// The hour of the <paramref name="nth"/> step (0 the first) of <paramref name="plan"/> that sets out to do
    /// <paramref name="act"/>; -1 when there's no such step. The checks read her hours from here, never as numbers of their own.
    /// </summary>
    public static float At(Step[] plan, Act act, int nth = 0)
    {
        if (plan == null) return -1f;
        for (int i = 0; i < plan.Length; i++)
            if (plan[i].act == act && nth-- == 0) return plan[i].at;
        return -1f;
    }

    /// <summary>
    /// The hours her routine takes her past her front window: each Sit step that follows a Tea step (she carries her tea to
    /// the glass and stands there a moment before sitting down: GraceAtHome.windowSeconds). The hour is the step's; she's at
    /// the window once she has walked there from the kettle (WindowWatches). Empty on a Thursday (no Sit after her tea).
    /// </summary>
    public static float[] WindowPauses(Step[] plan)
    {
        if (plan == null) return new float[0];
        int n = 0;
        for (int i = 1; i < plan.Length; i++) if (plan[i].act == Act.Sit && plan[i - 1].act == Act.Tea) n++;
        var hours = new float[n];
        n = 0;
        for (int i = 1; i < plan.Length; i++) if (plan[i].act == Act.Sit && plan[i - 1].act == Act.Tea) hours[n++] = plan[i].at;
        return hours;
    }

    /// <summary>Her night in a line ("11:00 PM Sit, 11:35 PM Tea, ..."), for the logs.</summary>
    public static string Describe(Step[] plan)
    {
        if (plan == null || plan.Length == 0) return "nothing planned";
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < plan.Length; i++)
        {
            if (i > 0) text.Append(", ");
            text.Append(Clock(plan[i].at)).Append(' ').Append(plan[i].act);
        }
        return text.ToString();
    }

    /// <summary>"11:35 PM" for 23.583.</summary>
    public static string Clock(float hour)
    {
        float h = hour % 24f;
        if (h < 0f) h += 24f;
        int minutes = (int)Math.Round(h * 60f) % (24 * 60);
        int hh = minutes / 60, mm = minutes % 60;
        int twelve = hh % 12 == 0 ? 12 : hh % 12;
        return twelve + ":" + mm.ToString("00") + (hh < 12 ? " AM" : " PM");
    }

    // ---------------------------------------------------------------- where her night happens (16 Nov 2026)

    /// <summary>
    /// Her new house's named points (plan metres: x east from the west wall, y toward the street from the back wall, h above the
    /// ground floor; GraceHomePlan's frame), read from the plan where it has them and written once, with their reason, where it
    /// doesn't. They replace her old house's spots and constants (GraceHouseMap's, GraceAtHome's of 6 Oct to 12 Oct): GraceAtHome
    /// walks her to them and turns her to them, and the checks measure her night with them. A name the plan no longer has falls
    /// back to the number it had on 16 Nov, and is listed in Missing (the Grace rules fail on it).
    /// </summary>
    public static class Points
    {
        /// <summary>What her routine calls the points she stops at (GraceAtHome.At): the plan's station names, and hers.</summary>
        public const string ArmchairName = "armchair", KettleName = "kettle", SinkName = "sink", WindowName = "window", BedName = "bed",
                            FrontDoorName = "front door", StairFootName = "stair foot", StairTopName = "stair top", ScareName = "the scare";

        static readonly List<string> missing = new List<string>();
        /// <summary>The plan's names these points were read from that the plan doesn't have (empty when all were found).</summary>
        public static IReadOnlyList<string> Missing => missing;

        // Where her walks start and end (the plan's stations: standing, clear of the furniture).
        public static readonly (float x, float y, float h) Armchair = Stand(ArmchairName, 6.45f, 12.2f);
        public static readonly (float x, float y, float h) Kettle = Stand(KettleName, 4.7f, 1.15f);
        public static readonly (float x, float y, float h) Window = Stand(WindowName, 5.5f, 13.55f);
        public static readonly (float x, float y, float h) Bed = Stand(BedName, 3.6f, 10.4f);
        public static readonly (float x, float y, float h) FrontDoor = Stand(FrontDoorName, 1.1f, 14.35f);
        public static readonly (float x, float y, float h) StairFoot = Stand(StairFootName, .55f, 10.9f);
        public static readonly (float x, float y, float h) StairTop = Stand(StairTopName, .55f, 5f);

        // The kitchen: the counter along the back wall, her kettle on the cooker in front of her kettle station (its lid 8 cm
        // over the worktop), the sink under the window over the counter (the back wall's window on the ground floor): the plan's
        // "sink" station (she stands at it as she stands at the kettle, on the same line along the counter).
        static readonly (float x0, float y0, float x1, float y1, float height) Counter = Piece("counter", 2.55f, .1f, 7.3f, .7f, .92f);
        public static readonly (float x, float y, float h) KettleTop = (Kettle.x, (Counter.y0 + Counter.y1) * .5f, Counter.height + .08f);
        public static readonly (float x, float y, float h) Sink = Stand(SinkName, 3.7f, 1.15f);
        /// <summary>The tap at the back of the sink (20 cm off the back wall), where the water and its sound come from.</summary>
        public static readonly (float x, float y, float h) SinkTap = (Sink.x, Counter.y0 + .2f, Counter.height + .08f);

        // The front room: the TV's screen faces the room from the TV's west face (it stands against the east wall), at the
        // height its glow hangs (the plan's lamp "the TV").
        static readonly (float x0, float y0, float x1, float y1, float height) Tv = Piece("TV", 7.42f, 11.2f, 7.95f, 11.82f, 1.31f);
        public static readonly (float x, float y, float h) TvScreen = (Tv.x0, (Tv.y0 + Tv.y1) * .5f, LampHeight("the TV", 1f));

        // Her bedroom: the bed (what she faces getting in), her eyes in it (the plan's spot for her in bed, sat up a little: 20 cm
        // over the mattress), and the way she looks from it (the spot's facing, toward the bed's foot and the room).
        static readonly (float x0, float y0, float x1, float y1, float height) BedFrame = Piece("bed", 4f, 9.18f, 5.6f, 11.18f, .55f);
        public static readonly (float x, float y, float h) BedMiddle =
            ((BedFrame.x0 + BedFrame.x1) * .5f, (BedFrame.y0 + BedFrame.y1) * .5f, GraceHomePlan.Up + BedFrame.height);
        static readonly (float x, float y, float facing) InBed = HerSpotUpstairs(4.8f, 9.6f, 90f);
        public static readonly (float x, float y, float h) Pillow = (InBed.x, InBed.y, GraceHomePlan.Up + BedFrame.height + .2f);
        public static readonly (float x, float y, float h) RoomFromBed =
            (Pillow.x + 3f * (float)Math.Cos(InBed.facing * Math.PI / 180.0), Pillow.y + 3f * (float)Math.Sin(InBed.facing * Math.PI / 180.0), Pillow.h);

        // Her doors' middles, on their walls' lines: her bedroom's two (the plan's 'r' gaps: from the landing, on the hall wall;
        // from the photo room, on the y 9 wall), and her front door (the 'f' gap, on the street wall's middle plane).
        public static readonly (float x, float y, float h) LandingDoor = DoorMiddle(1, 'r', false, 2.45f, 10f);
        public static readonly (float x, float y, float h) PhotoRoomDoor = DoorMiddle(1, 'r', true, 7.1f, 9f);
        public static readonly (float x, float y, float h) FrontDoorMiddle = DoorMiddle(0, 'f', true, 1.1f, GraceHomePlan.D + GraceHomePlan.ExtT * .5f);
        /// <summary>Just inside her front door, facing in (the design's: where she is once home on a Thursday, through the blink).</summary>
        public static readonly (float x, float y, float h) InsideTheFrontDoor = (FrontDoorMiddle.x, GraceHomePlan.D - .4f, 0f);
        /// <summary>The bedroom doors' widths (both 1.2 m on 16 Nov: a pair of 0.6 m leaves).</summary>
        public static readonly float LandingDoorWidth = DoorWidth(1, 'r', false, 1.2f), PhotoRoomDoorWidth = DoorWidth(1, 'r', true, 1.2f);

        // The scare (the design's call 5): two treads down the upper flight from the top (the top tread is the landing's own
        // level), standing at the tread's back edge, where the flight's line meets its top; one tread down if her walk is slow.
        public static readonly (float x, float y, float h) TheScare = Tread(2);
        public static readonly (float x, float y, float h) TheScareOneTread = Tread(1);

        // The creaky board on her landing, just outside her landing door (the plan draws no boards): halfway across the landing
        // between the stairwell's rail and the hall wall, level with the door's middle, 3.2 m from her pillow, inside the 5 m a
        // creak carries. And the creaky tread on her first flight, the third from the bottom (as her old house had creaky
        // treads), its middle on its top: 5.4 m from her pillow, just out of it.
        public static readonly (float x, float y, float h) CreakyBoard =
            ((GraceHomePlan.Stair + .03f + GraceHomePlan.Hall - GraceHomePlan.WallT * .5f) * .5f, LandingDoor.y, GraceHomePlan.Up);
        public static readonly (float x, float y, float h) CreakyTread =
            (GraceHomePlan.Stair * .5f, (GraceHomePlan.FirstFlight[2].y0 + GraceHomePlan.FirstFlight[2].y1) * .5f, GraceHomePlan.FirstFlight[2].top);

        static (float x, float y, float h) Stand(string name, float x, float y)
        {
            foreach (var s in GraceHomePlan.Stations)
                if (s.name == name) return (s.x, s.y, s.storey == 0 ? 0f : GraceHomePlan.Up);
            missing.Add("station " + name);
            return (x, y, name == BedName || name == StairTopName ? GraceHomePlan.Up : 0f);
        }

        static (float x0, float y0, float x1, float y1, float height) Piece(string name, float x0, float y0, float x1, float y1, float height)
        {
            foreach (var f in GraceHomePlan.Furniture)
                if (f.name == name) return (f.x0, f.y0, f.x1, f.y1, f.height);
            missing.Add("furniture " + name);
            return (x0, y0, x1, y1, height);
        }

        static float LampHeight(string name, float height)
        {
            foreach (var l in GraceHomePlan.Lamps) if (l.name == name) return l.height;
            missing.Add("lamp " + name);
            return height;
        }

        // The middle of the first gap of this kind on a wall of this storey and direction (fixedY: the wall runs along x).
        static float WallGapMiddle(int storey, char kind, bool fixedY, float wallAt, float fallback)
        {
            foreach (var w in GraceHomePlan.Walls)
            {
                if (w.storey != storey || w.fixedY != fixedY || Math.Abs(w.at - wallAt) > .01f) continue;
                foreach (var g in w.gaps) if (g.kind == kind) return (g.from + g.to) * .5f;
            }
            missing.Add($"the '{kind}' gap on storey {storey}'s wall at {wallAt}");
            return fallback;
        }

        static bool FindDoor(int storey, char kind, bool fixedY, out (float at, float from, float to, bool exterior) door)
        {
            foreach (var w in GraceHomePlan.Walls)
            {
                if (w.storey != storey || w.fixedY != fixedY) continue;
                foreach (var g in w.gaps)
                    if (g.kind == kind) { door = (w.at, g.from, g.to, w.exterior); return true; }
            }
            door = default;
            return false;
        }

        static (float x, float y, float h) DoorMiddle(int storey, char kind, bool fixedY, float x, float y)
        {
            float floor = storey == 0 ? 0f : GraceHomePlan.Up;
            if (!FindDoor(storey, kind, fixedY, out var d)) { missing.Add($"the '{kind}' door on storey {storey}"); return (x, y, floor); }
            // An exterior wall stands outside the footprint: its middle plane is half its thickness out.
            float line = d.exterior ? (d.at < .01f ? -GraceHomePlan.ExtT * .5f : d.at + GraceHomePlan.ExtT * .5f) : d.at;
            float along = (d.from + d.to) * .5f;
            return fixedY ? (along, line, floor) : (line, along, floor);
        }

        static float DoorWidth(int storey, char kind, bool fixedY, float width) =>
            FindDoor(storey, kind, fixedY, out var d) ? d.to - d.from : width;

        // Her spot in bed (the plan's one spot of hers upstairs): where, and the way she faces.
        static (float x, float y, float facing) HerSpotUpstairs(float x, float y, float facing)
        {
            foreach (var s in GraceHomePlan.Her)
                if (s.storey == 1 && s.name.IndexOf("bed", StringComparison.OrdinalIgnoreCase) >= 0) return (s.x, s.y, s.facing);
            missing.Add("her spot in bed");
            return (x, y, facing);
        }

        // The nth tread down the second flight from the landing (its last tread is the landing's own level), at its back edge.
        static (float x, float y, float h) Tread(int down)
        {
            var flight = GraceHomePlan.SecondFlight;
            var t = flight[Math.Max(0, flight.Length - 1 - down)];
            return (GraceHomePlan.Stair * .5f, t.y0, t.top);
        }
    }

    // ---------------------------------------------------------------- her night, walked (16 Nov 2026; the design's call 4)

    /// <summary>What her routine adds to her walks (seconds): GraceAtHome does these (and reads them here), so her night as the
    /// checks measure it is her night as it plays. Up from her armchair and back into it (NpcSitData's clips' own lengths, which
    /// GraceAtHome falls back to), a moment at her window with her tea, in bed before her lamp goes off, sitting up in bed for
    /// her glass of water and drinking it, her bedroom door opened for her water (her scare's: NightScare's pace) and shut
    /// behind her, and how fast she turns to face something.</summary>
    public const float StandUpSeconds = 1.03f, SitDownSeconds = 1.3f, WindowSeconds = 8f, InBedBeforeLampOff = 4f,
                       SitUpForWater = 1.2f, DrinkSeconds = 4f, OpenForWater = .9f, OpenForTheScare = .6f, ShutBehindHer = 1.1f,
                       TurnSpeed = 320f;

    /// <summary>One step of her night as she walks it through her house, on the night's clock: its hour; when she sets off (its
    /// hour, or once the step before is done, whichever is later); when she's done (seated, at the kettle, in bed; for a Sleep,
    /// her lamp off); and, for a Sit after her tea, her minutes at her window (-1 otherwise).</summary>
    public readonly struct Walked
    {
        public readonly Act act;
        public readonly float at, start, done, windowFrom, windowTo;

        public Walked(Act act, float at, float start, float done, float windowFrom = -1f, float windowTo = -1f)
        {
            this.act = act;
            this.at = at;
            this.start = start;
            this.done = done;
            this.windowFrom = windowFrom;
            this.windowTo = windowTo;
        }
    }

    enum Where { Out, Armchair, Kettle, Bed }

    /// <summary>
    /// Her night as she walks it (the night's clock), step by step: what GraceAtHome does at each step, timed by her walks
    /// (GraceHomePlan.HerWalks, at her speeds) and what she does on them (her extras, above, and her turns). Each step begins at
    /// its hour or when the one before it is done, whichever is later (GraceAtHome finishes a step before the next); a Sleep's
    /// lamp goes off no sooner than InBedBeforeLampOff after she's in bed.
    /// </summary>
    public static Walked[] Walk(Step[] plan, float secondsAnHour = SecondsAnHour, float walk = GraceHomePlan.HerWalk,
                                float stairs = GraceHomePlan.HerStairs, float windowSeconds = WindowSeconds)
    {
        if (plan == null || plan.Length == 0) return new Walked[0];
        float H(float seconds) => seconds / Math.Max(1f, secondsAnHour);
        var walked = new Walked[plan.Length];
        float now = plan[0].at;
        Where where = Where.Out;
        for (int i = 0; i < plan.Length; i++)
        {
            Step s = plan[i];
            float start = Math.Max(s.at, now), busy = 0f, windowFrom = -1f, windowTo = -1f;
            switch (s.act)
            {
                case Act.Out:
                    where = Where.Out;
                    break;
                case Act.Sit:
                    if (where == Where.Kettle)
                    {
                        // With her tea: to her window, a moment there, on to her armchair, and into it.
                        float toWindow = PartSeconds(WalkWithHerTea, 0, Points.Window, walk, stairs) + Turn(WalkWithHerTea, Points.Window, WindowLook, TurnSpeed);
                        windowFrom = start + H(toWindow);
                        windowTo = windowFrom + H(windowSeconds);
                        busy = toWindow + windowSeconds + PartSeconds(WalkWithHerTea, 1, Points.Window, walk, stairs)
                               + Turn(WalkWithHerTea, Points.Armchair, Toward(Points.Armchair, Points.TvScreen), TurnSpeed) + SitDownSeconds;
                    }
                    where = Where.Armchair;   // at nightfall, settled in it at once
                    break;
                case Act.Tea:
                    busy = (where == Where.Armchair ? StandUpSeconds : 0f) + Seconds(WalkToTheKettle, walk, stairs)
                           + Turn(WalkToTheKettle, Points.Kettle, Toward(Points.Kettle, Points.KettleTop), TurnSpeed);
                    where = Where.Kettle;
                    break;
                case Act.ComeHome:
                    // In at her door at 1:30 (her way home along the pavement is timed to it), through to the kettle.
                    start = Math.Max(ThursdayHome, now);
                    busy = Seconds(WalkHomeOnThursday, walk, stairs) + Turn(WalkHomeOnThursday, Points.Kettle, Toward(Points.Kettle, Points.KettleTop), TurnSpeed);
                    where = Where.Kettle;
                    break;
                case Act.Bed:
                    if (where == Where.Bed) break;
                    string bedWalk = where == Where.Kettle ? WalkToBedOnThursday : WalkUpToBed;
                    busy = (where == Where.Armchair ? StandUpSeconds : 0f) + Seconds(bedWalk, walk, stairs) + DoorBehindHer(bedWalk);
                    where = Where.Bed;
                    break;
                case Act.Sleep:
                    if (where == Where.Bed) start = Math.Max(start, now + H(InBedBeforeLampOff));
                    break;
                case Act.Water:
                    // Her lamp on (her bay lights up at the hour), sat up, out of bed, her door opened, down to the kitchen and
                    // back, her door shut behind her, into bed.
                    float outOfBed = Turn(Heading(Points.BedMiddle, Points.Bed), Heading(Points.Bed, Points.LandingDoor), TurnSpeed);
                    busy = SitUpForWater + outOfBed + OpenForWater + Seconds(WalkForWater, walk, stairs)
                           + Turn(WalkForWater, Points.Sink, -90f, TurnSpeed) + DrinkSeconds + DoorBehindHer(WalkForWater);
                    where = Where.Bed;
                    break;
            }
            float done = start + H(busy);
            walked[i] = new Walked(s.act, s.at, start, done, windowFrom, windowTo);
            now = done;
        }
        return walked;
    }

    /// <summary>Her minutes at her window by the night's clock (from, to), one pair a pause (WindowPauses), from the real walk
    /// from the kettle (Walk); empty when she doesn't stop there.</summary>
    public static (float from, float to)[] WindowWatches(Step[] plan, float secondsAnHour = SecondsAnHour, float walk = GraceHomePlan.HerWalk,
                                                         float stairs = GraceHomePlan.HerStairs, float windowSeconds = WindowSeconds)
    {
        var list = new List<(float, float)>();
        if (windowSeconds <= 0f) return list.ToArray();
        foreach (Walked w in Walk(plan, secondsAnHour, walk, stairs, windowSeconds))
            if (w.windowFrom >= 0f) list.Add((w.windowFrom, w.windowTo));
        return list.ToArray();
    }

    /// <summary>
    /// Her stairs, foot to top or back (seconds): the flights at her stairs speed and the half landing at her walk
    /// (GraceHomeWays.StairsSeconds' sum, from the plan's flights), and the steps from her stair foot onto the first tread and
    /// off the top tread onto her landing, which her ways walk (GraceHomeWays.Route) and the plan's walks leave out (0.4 and
    /// 0.25 m on 16 Nov).
    /// </summary>
    public static float StairsSeconds(float walk = GraceHomePlan.HerWalk, float stairs = GraceHomePlan.HerStairs)
    {
        var first = GraceHomePlan.FirstFlight;
        var second = GraceHomePlan.SecondFlight;
        var landing = GraceHomePlan.HalfLanding;
        double up1 = Math.Sqrt(Math.Pow(first[0].y1 - first[first.Length - 1].y0, 2) + Math.Pow(landing.top, 2));
        double up2 = Math.Sqrt(Math.Pow(landing.y0 - second[second.Length - 1].y0, 2) + Math.Pow(GraceHomePlan.Up - landing.top, 2));
        double ends = Math.Abs(Points.StairFoot.y - first[0].y1) + Math.Abs(Points.StairTop.y - second[second.Length - 1].y0);
        return (float)(up1 / stairs + (landing.y1 - landing.y0) / walk + up2 / stairs + ends / walk);
    }

    // The plan's walks by name (GraceHomePlan.HerWalks: walks.py's), the ones her steps walk.
    public const string WalkToTheKettle = "to the kettle", WalkWithHerTea = "back with her tea, by her window", WalkUpToBed = "up to bed",
                        WalkForWater = "a glass of water, and back to bed", WalkHomeOnThursday = "home on a Thursday, to the kettle",
                        WalkToBedOnThursday = "to bed on a Thursday";

    /// <summary>The way she looks out of her window: the old window spot (4.62, 3.45) to the road in front of her door
    /// (1.11, 9.0) in her old house's plan (12 Oct 2026; GraceAtHome.StreetAhead, now in the street frame): she looks out of
    /// the street front's glass, toward her door's side (degrees, the plan's: 0 east, 90 toward the street).</summary>
    public static readonly float WindowLook = (float)(Math.Atan2(9.0 - 3.45, 1.11 - 4.62) * 180.0 / Math.PI);

    /// <summary>The plan's walk of this name, or none (its legs empty, its seconds 0).</summary>
    static (string name, string step, (int storey, float floor, (float x, float y)[] points)[] legs, float flat, float stairs, float seconds) Find(string name)
    {
        foreach (var w in GraceHomePlan.HerWalks) if (w.name == name) return w;
        return (name, "", new (int, float, (float, float)[])[0], 0f, 0f, 0f);
    }

    /// <summary>A walk of the plan's at her speeds (seconds): its flat metres at her walk, a stairs at StairsSeconds each time it
    /// changes floor.</summary>
    public static float Seconds(string walkName, float walk = GraceHomePlan.HerWalk, float stairs = GraceHomePlan.HerStairs)
    {
        var w = Find(walkName);
        int changes = 0;
        for (int i = 1; i < w.legs.Length; i++) if (w.legs[i].storey != w.legs[i - 1].storey) changes++;
        return w.flat / Math.Max(.1f, walk) + changes * StairsSeconds(walk, stairs);
    }

    // One floor's walk up to the first time it reaches a point (part 0) or from there on (part 1), at her walk (seconds).
    static float PartSeconds(string walkName, int part, (float x, float y, float h) at, float walk, float stairs)
    {
        var w = Find(walkName);
        float before = 0f, after = 0f;
        bool reached = false;
        foreach (var leg in w.legs)
            for (int i = 1; i < leg.points.Length; i++)
            {
                var a = leg.points[i - 1];
                var b = leg.points[i];
                float d = (float)Math.Sqrt((b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y));
                if (reached) after += d; else before += d;
                if (!reached && Math.Abs(b.x - at.x) < .01f && Math.Abs(b.y - at.y) < .01f) reached = true;
            }
        return (part == 0 ? before : after) / Math.Max(.1f, walk);
    }

    // The heading she arrives at a point of the walk in (its first arrival there; the walk's end if it isn't on it), degrees.
    static float Arrival(string walkName, (float x, float y, float h) at)
    {
        var w = Find(walkName);
        (float x, float y) last = (0f, 0f), from = (0f, 0f);
        bool any = false;
        foreach (var leg in w.legs)
            for (int i = 1; i < leg.points.Length; i++)
            {
                from = leg.points[i - 1];
                last = leg.points[i];
                any = true;
                if (Math.Abs(last.x - at.x) < .01f && Math.Abs(last.y - at.y) < .01f) return Heading(from, last);
            }
        return any ? Heading(from, last) : 0f;
    }

    // Turning from the way she arrives at a point to a heading (seconds at her turn speed).
    static float Turn(string walkName, (float x, float y, float h) at, float heading, float turnSpeed) =>
        Turn(Arrival(walkName, at), heading, turnSpeed);

    static float Turn(float from, float to, float turnSpeed)
    {
        float d = (to - from) % 360f;
        if (d > 180f) d -= 360f;
        if (d < -180f) d += 360f;
        return Math.Abs(d) / Math.Max(1f, turnSpeed);
    }

    // At her bed: she turns to her landing door and shuts it behind her, then turns to her bed and gets in.
    static float DoorBehindHer(string walkName) =>
        Turn(walkName, Points.Bed, Heading(Points.Bed, Points.LandingDoor), TurnSpeed) + ShutBehindHer
        + Turn(Heading(Points.Bed, Points.LandingDoor), Heading(Points.Bed, Points.BedMiddle), TurnSpeed);

    static float Toward((float x, float y, float h) from, (float x, float y, float h) to) => Heading(from, to);
    static float Heading((float x, float y, float h) from, (float x, float y, float h) to) => Heading((from.x, from.y), (to.x, to.y));
    static float Heading((float x, float y) from, (float x, float y) to) => (float)(Math.Atan2(to.y - from.y, to.x - from.x) * 180.0 / Math.PI);

    // ---------------------------------------------------------------- her eyes

    /// <summary>How wide she sees (degrees): the whole cone, and the slice toward the screen while she watches TV.</summary>
    public const float Cone = 110f, TvCone = 60f;
    /// <summary>How far she sees Ace (metres): in a lit room, in a dark one.</summary>
    public const float LitRange = 7f, DarkRange = 3f;
    /// <summary>Seconds her mark takes to fill: close up in a lit room, at the edge of her view or in the dark.</summary>
    public const float CloseSeconds = 1f, EdgeSeconds = 3f;
    /// <summary>Within this (metres) Ace is close up.</summary>
    public const float CloseUp = 1f;
    public const float SneakFactor = .5f, TorchFactor = 2f, TvFactor = .5f;

    /// <summary>
    /// How much of her mark fills in a second while she sees Ace <paramref name="distance"/> metres away,
    /// <paramref name="offAxis"/> degrees off the middle of her view (<paramref name="halfCone"/> at its edge). 0 when Ace
    /// is out of her view or beyond <paramref name="range"/>.
    /// </summary>
    public static float SeeRate(bool lit, float distance, float range, float offAxis, float halfCone, bool sneaking, bool torch, bool tv)
    {
        if (range <= 0f || halfCone <= 0f || distance > range || offAxis > halfCone) return 0f;
        // Within a metre is close up; from there to the edge of her range, and from the middle of her view to its edge, the
        // time grows toward 3 s.
        float edge = Math.Max(Clamp01((distance - CloseUp) / Math.Max(.1f, range - CloseUp)), Clamp01(offAxis / halfCone));
        float seconds = lit ? CloseSeconds + (EdgeSeconds - CloseSeconds) * edge : EdgeSeconds;
        float rate = 1f / seconds;
        if (sneaking) rate *= SneakFactor;
        if (torch) rate *= TorchFactor;
        if (tv) rate *= TvFactor;
        return rate;
    }

    /// <summary>How far she sees: 7 m in a lit room (or Ace's torch on: it lights Ace up), 3 m in a dark one.</summary>
    public static float Range(bool lit, bool torch) => lit || torch ? LitRange : DarkRange;

    // ---------------------------------------------------------------- her ears, and the mark

    public const float Third = 1f / 3f;
    /// <summary>Sounds alone take her mark no further than this.</summary>
    public const float SoundCap = 2f / 3f;
    /// <summary>A sound while she's already listening adds this much.</summary>
    public const float SoundAgain = 1f / 6f;
    /// <summary>Sounds closer together than this (seconds) count once (seven footsteps a second are one sound).</summary>
    public const float SoundGap = .6f;
    /// <summary>At a third she turns to look where she noticed Ace, this long (seconds).</summary>
    public const float LookSeconds = 2f;
    /// <summary>With her mark at least this full and Ace gone from her view, she comes to look where she last saw or heard Ace.</summary>
    public const float SearchFrom = .5f;
    /// <summary>Where she comes to look, she looks round this long (seconds), then goes back to what she was doing.</summary>
    public const float SearchSeconds = 3f;
    /// <summary>Nothing seen or heard for this long (seconds), her mark drains this much a second.</summary>
    public const float DrainAfter = 1.5f, DrainPerSecond = .2f;
    /// <summary>Asleep, a loud sound near her wakes her this long (seconds): her lamp on, "Hello?", a look round from the bed.</summary>
    public const float WakeSeconds = 20f;
    /// <summary>
    /// How far her creaky board and tread, and her bedroom doors opened at a walk, are heard (metres: NightNoise.CreakyStairRadius,
    /// which the Night rules hold this to), and a creak under a sneaking foot (GraceAtHome's soft creak): the checks measure them
    /// against her pillow (16 Nov 2026: the board 3.2 m from it, the doors 2.4 m, the tread 5.4 m).
    /// </summary>
    public const float CreakCarries = 5f, SoftCreakCarries = 2.5f;

    /// <summary>Her mark after a sound she hears (its own gap is the caller's: <see cref="SoundGap"/>).</summary>
    public static float Heard(float mark)
    {
        if (mark < Third) return Third;
        return Math.Max(mark, Math.Min(SoundCap, mark + SoundAgain));
    }

    /// <summary>Her mark after <paramref name="seconds"/> of seeing Ace at <paramref name="rate"/> a second (never past full).</summary>
    public static float Seen(float mark, float rate, float seconds) => Math.Min(1f, mark + Math.Max(0f, rate) * Math.Max(0f, seconds));

    /// <summary>Her mark after <paramref name="seconds"/> of draining.</summary>
    public static float Drained(float mark, float seconds) => Math.Max(0f, mark - DrainPerSecond * Math.Max(0f, seconds));

    public static bool Caught(float mark) => mark >= 1f - 1e-5f;

    static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
}
