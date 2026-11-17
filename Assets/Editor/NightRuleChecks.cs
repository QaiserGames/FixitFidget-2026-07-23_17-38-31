using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
#endif

// Rule checks for the Night 1 slice (claude/ace-after-dark.md §3.2): the night's ledger (trophies,
// the mornings still to come, suspicion), the straight-face meter, and the gnome's words. Pure: no
// scene, no save file, no assets. Also compiled by Tests/NightRules.
// Since 6 Oct, the man at the bins (claude/the-man-at-the-bins-story.md): meeting him, his warmth, his lessons
// (Nerve widens the straight face), what Ace gives him (his corner, off Ace's shelf), his pages and the errand.
// Session 3 (claude/session-3-favours-stalling-officer.md): his favours in order, what he says each night, skips,
// nights off, his verdicts, Grace's cups, and the officer's question. Playtest 3 (claude/playtest-3-notes-and-plan.md
// §5): stalling costs the day by skips in a row (his table, his mess, the planted review and the officer's word) and
// the favour stays; his pages are gated to what is in the game; every note, page, hint and lesson keeps to the word
// budget (WordBudget).
// 2 Nov 2026 (Round 2, his D10: "After Night 1 the addresses live only in the notebook; the Now line points at it"): Night 1 still
// teaches where; from Night 2 each favour's Now line points at the notebook ("Grace's cups: see notes") and the note after his ask
// says Ace wrote down where, neither naming a house, street, room or hour; and (editor only) the notebook's page holds every
// errand's address, on an empty notebook as on one that heard of the thing.
// 7 Nov 2026 (Round 4: his n7 a, a7, n9 a, D13 A, D13b A): the meter rebalanced around Nerve (what holds 9% of the bar for the
// gnome without Nerve, 15.5% with it; four bands, colours only, still two outcomes); Grace's cold day after Caught (the record,
// its day, her words); the scare's rules (NightScare); who knows about Grace (the neighbour's clue, strangers' lines retired to
// small talk, her own evening); the lesson card's lines; and (editor only) the cups' where-line following the clue, the Caught
// card saying why, and the shelf's Now line's verb ("The reunion cups are on your shelf", Builder N's request).
// 16 Nov 2026 (her new house, 8 x 14 m on two floors; the kit pass's tech design, §1 call 3): the copy that names her hours reads
// them from the story's own fields, never as numbers of its own (her evening holds her bedtime, LodgerStory.Bedtime; his word and
// his page hold LodgerStory.AsleepBy, which must be no earlier than her lamp goes off as she walks her night, GraceNight.Walk, and
// no more than a quarter of an hour after); the words saved notebooks still hold keep their short forms; one pause at her window a
// night; and (editor only) her front window in the street frame (GraceAtHome.FromTheOldPlan), the creak's reach as NightNoise has
// it. The console checks (Tools/claude/grace_house/night: dotnet, no Unity) compile this file and run its pure part.
public static class NightRuleChecks
{
#if UNITY_EDITOR
    [MenuItem("Fixit Fidget/Checks/Night 1 rules")]
    public static void Run()
    {
        int count = RunAll() + CheckUnityJson() + HerFrontWindow() + TheCaughtCard() + TheNotebookHoldsWhere() + TheCupsWhereLine() + TheShelfLine();
        // (TheNotebookHoldsWhere is pure since 16 Nov 2026: the console checks run it too.)
        Debug.Log("[Night 1 rules] PASS: " + count + " assertions. No scene, save or asset changes.");
    }

    // 7 Nov 2026 (Round 4; his n7 pick a, "the thing is not in plain sight; the notebook's clue says where"): the page's line for
    // her house names only the room until Ace has her neighbour's word, then the spot; within the page's words. Editor only.
    static int TheCupsWhereLine()
    {
        int n = 0;
        void Check(bool ok, string why) { n++; if (!ok) throw new InvalidOperationException(why); }
        NoteSubjects.Errand cups = NoteSubjects.FindErrand(NightThings.GraceCups);
        Check(cups != null && cups.clue == NotebookEntries.GossipGraceCups && cups.whereKnown.Length > 0 && cups.where != cups.whereKnown,
            "The cups' where-line has a clue to wait for (her neighbour's word) and a line for once it's known.");
        var empty = new Notebook();
        var heard = new Notebook();
        heard.Learn(NotebookEntries.Overheard(NotebookEntries.GossipFor(NotebookEntries.GossipGraceCups)), 2);
        string before = NoteSubjects.WhereLine(cups, empty), after = NoteSubjects.WhereLine(cups, heard);
        Check(before.IndexOf("cupboard", StringComparison.OrdinalIgnoreCase) < 0 && after.IndexOf("cupboard", StringComparison.OrdinalIgnoreCase) >= 0
              && after.IndexOf("top shelf", StringComparison.OrdinalIgnoreCase) >= 0,
            $"Without the clue the page says the room (\"{before}\"); with it the spot (\"{after}\").");
        Check(WordBudget.Words(before) <= NoteSubjects.LineWords && WordBudget.Words(after) <= NoteSubjects.LineWords,
            $"Both keep to the page's {NoteSubjects.LineWords} words.");
        List<NoteEntry> page = NoteSubjects.Entries(heard, new NightLedger(), NoteStage.ToTake, NightThings.GraceCups);
        Check(page.Count > 1 && NoteSubjects.Plain(page[1].line) == NoteSubjects.Plain(StreetNames.Resolve(after)),
            $"Tonight's page, with the clue: her house's line is the spot (\"{(page.Count > 1 ? NoteSubjects.Plain(page[1].line) : "")}\").");
        foreach (string fact in new[] { NightThings.CupsOfGrace.notebookMention, NotebookEntries.GraceEvening(NotebookEntries.GraceName).text })
            Check(WordBudget.Words(fact) <= NoteSubjects.LineWords || NoteSubjects.Gist(fact) != null,
                $"\"{fact}\" fits the page's line, or has a short form.");
        return n;
    }

    // 7 Nov 2026 (Builder N, Round 3: the shelf's Now line read "The reunion cups is on your shelf"; N's notebook task line
    // copies the Now line's words): the verb agrees with the name Ace knows the thing by, within the Now line's words. Editor only.
    static int TheShelfLine()
    {
        int n = 0;
        void Check(bool ok, string why) { n++; if (!ok) throw new InvalidOperationException(why); }
        NightThing gnome = NightThings.GnomeOfGrace, cups = NightThings.CupsOfGrace;
        Check(NightCycle.ShelfNowLine(gnome, gnome.name) == "Barnaby is on your shelf, behind the counter",
            $"The gnome on the shelf: \"{NightCycle.ShelfNowLine(gnome, gnome.name)}\".");
        Check(NightCycle.ShelfNowLine(cups, cups.name) == "The reunion cups are on your shelf, behind the counter",
            $"The cups on the shelf: \"{NightCycle.ShelfNowLine(cups, cups.name)}\" (not \"is\").");
        Check(NightCycle.ShelfNowLine(cups, cups.unknownName) == "A sleeve of cups is on your shelf",
            $"Before Ace knows them: \"{NightCycle.ShelfNowLine(cups, cups.unknownName)}\" (one sleeve; the line kept to its words).");
        foreach (NightThing thing in NightThings.All)
            foreach (string name in new[] { thing.name, thing.unknownName })
                Check(!WordBudget.Over(NightCycle.ShelfNowLine(thing, name), WordBudget.NowLine),
                    $"'{thing.id}' as \"{name}\": the shelf's Now line keeps to {WordBudget.NowLine} words.");
        Check(NightCycle.ShelfNowLine(null, "x") == "" && NightCycle.ShelfNowLine(gnome, "") == "", "No thing, no line.");
        return n;
    }

    // Her front window (12 Oct 2026, playtest 4's ★1): the geometry her eyes work with, as GraceAtHome has it from the scene
    // (ThroughTheFrontWall), written as checks: what the glass can and can't show her from the window spot, and the hours her
    // routine brings her to the glass. 16 Nov 2026, her new house: the street front is her old house's, so its numbers are the
    // street frame's (GraceHouse.Street: her new house's plan laid out from her street door; the old plan's points moved by
    // GraceAtHome.FromTheOldPlan), and at her window watch her eye looks out from the street front's window spot
    // (GraceAtHome.WindowSpotOnTheStreet). From her armchair she never sees the street (only at her window: GraceAtHome), so the
    // old checks from her armchair's seat went with her old house. Editor only: the console checks compile this file without
    // Unity, and GraceAtHome is a MonoBehaviour. The lab (Break-ins 7 - her front window) proves the rays agree.
    static int HerFrontWindow()
    {
        int n = 0;
        void Check(bool ok, string why) { n++; if (!ok) throw new InvalidOperationException(why); }
        Vector3 Old(float x, float y, float z = 0f) => GraceAtHome.FromTheOldPlan(x, y, z);
        float pavement = GraceAtHome.Pavement, standing = 1.8f;
        // The street frame: her street door's doorway is her front door's middle on her street wall's middle plane (the plan's 'f'
        // gap), and the old plan's doorway (1.11, 4.31) lands on it, so the street front's numbers move with her door.
        Check(Mathf.Abs(GraceAtHome.StreetDoorX - GraceHouse.FrontDoorX) < 1e-4f && Mathf.Abs(GraceAtHome.StreetDoorX - GraceNight.Points.FrontDoorMiddle.x) < 1e-4f
              && Mathf.Abs(GraceAtHome.StreetDoorY - GraceNight.Points.FrontDoorMiddle.y) < 1e-4f,
            $"Her street door's doorway in the street frame is her front door's middle ({GraceAtHome.StreetDoorX:0.00}, {GraceAtHome.StreetDoorY:0.00}).");
        Check(Vector3.Distance(Old(1.11f, 4.31f), new Vector3(GraceAtHome.StreetDoorX, GraceAtHome.StreetDoorY, 0f)) < 1e-4f,
            "The old plan's doorway (1.11, 4.31) is the street frame's: the street front's numbers move with her door.");
        // Her eye at her window watch: the street front's window spot, inside, within the window's width; her window station in
        // her new house is within a metre or so of it along her street wall (StreetEye's shift).
        Vector3 spot3 = GraceAtHome.WindowSpotOnTheStreet;
        Check(spot3.x > GraceAtHome.WindowSouth && spot3.x < GraceAtHome.WindowNorth && spot3.y < GraceAtHome.StreetWallInside - .5f,
            "The window spot her eyes look out from stands inside, within the window's width.");
        float shift = new Vector2(spot3.x - GraceNight.Points.Window.x, spot3.y - GraceNight.Points.Window.y).magnitude;
        Check(shift < 1.2f, $"Her window station in her new house is {shift:0.00} m from the street front's window spot her eyes look out from.");
        // From the glass: her step is behind the window's jamb (a grazing look along the wall), the pavement under her window
        // behind the north drape, the pavement a pace back from her door in one of the two middle lights.
        Vector3 glass = Old(4.62f, 3.60f, 1.60f);
        Check(GraceAtHome.ThroughTheFrontWall(glass, Old(1.11f, 4.78f, standing), out _, out _, out string by) == GraceAtHome.Through.Wall,
            $"From the glass her step at her door is out of sight ({by}).");
        // 16 Nov 2026 (the window lab: she turned to a step in her hall and caught an Ace pressed to her door): her step is out
        // of sight from the glass wherever her eye really is, not from one point only. Every eye within 25 cm of the window spot,
        // 1.55 to 1.75 m up; her door's whole width; from her door out to 0.65 m from her wall; his head, his chest, his knees.
        int onHerStepSeen = 0, onHerStepTried = 0;
        string onHerStepFirst = "";
        for (int ex = -5; ex <= 5; ex++)
            for (int ey = -5; ey <= 5; ey++)
            {
                if (ex * ex + ey * ey > 25) continue;
                for (int ez = 0; ez <= 4; ez++)
                {
                    var eye = new Vector3(spot3.x + ex * .05f, spot3.y + ey * .05f, 1.55f + ez * .05f);
                    for (int sx = 0; sx <= 24; sx++)
                        for (int so = 0; so <= 7; so++)
                            foreach (float up in new[] { standing, 1.1f, .5f })
                            {
                                Vector3 at = Old(.5f + sx * .05f, 4.11f + .3f + so * .05f, up);
                                onHerStepTried++;
                                if (GraceAtHome.ThroughTheFrontWall(eye, at, out _, out _) != GraceAtHome.Through.Window) continue;
                                if (onHerStepSeen++ == 0)
                                    onHerStepFirst = $"first: from ({eye.x:0.00}, {eye.y:0.00}, {eye.z:0.00}) to ({at.x:0.00}, {at.y:0.00}, {at.z:0.00})";
                            }
                }
            }
        Check(onHerStepSeen == 0, $"Pressed to her door, on her step, Ace is out of sight from her window wherever her eye is within 25 cm of her spot: " +
                                  $"{onHerStepSeen} of {onHerStepTried} lines got through the glass ({onHerStepFirst}).");
        Check(GraceAtHome.ThroughTheFrontWall(glass, Old(3.76f, 5.70f, pavement + standing), out _, out _, out by) == GraceAtHome.Through.Wall && by == "the north drape",
            $"From the glass the pavement under her own window is behind the north drape ({by}).");
        Check(GraceAtHome.ThroughTheFrontWall(glass, Old(1.20f, 5.50f, pavement + standing), out float x, out float z) == GraceAtHome.Through.Window
              && x > GraceAtHome.WindowSouth && x < GraceAtHome.WindowNorth && z > GraceAtHome.WindowSill && z < GraceAtHome.WindowHead,
            "From the glass a pace back from her door shows through the window (the line crosses the opening).");
        Check(GraceAtHome.ThroughTheFrontWall(glass, Old(1.11f, 6.20f, pavement + standing), out _, out _, out by) == GraceAtHome.Through.Wall && by == "the window's mullion",
            $"From the glass 2 m out in front of her door's middle is behind the window's mullion ({by}).");
        Check(GraceAtHome.ThroughTheFrontWall(glass, Old(1.11f, 12f, pavement + standing), out _, out _) != GraceAtHome.Through.Door
              && Old(1.11f, 12f).y > GraceAtHome.StreetWallInside + GraceAtHome.OutsideReach, "Across the street is beyond her reach whatever the glass shows.");
        // A shut door is a wall; the doorway counts only as a doorway (seen through when it stands open).
        Check(GraceAtHome.ThroughTheFrontWall(Old(1.11f, 3.35f, 1.6f), Old(1.11f, 5.30f, pavement + standing), out _, out _) == GraceAtHome.Through.Door,
            "From her entry the foot of her steps is through her doorway (her open door, or not at all).");
        // Where she looks from the window spot, and her cone from there (±55°, standing): the spot is at the window's north end,
        // behind the north drape, so straight out of it there is only the drape; she looks down toward the road in front of her
        // door (StreetAhead), and the pavement a pace from her door (1.0-1.6 m out), 2 m out in front of it, and under her
        // window all lie inside her cone with room to spare, wherever within 20 cm of the spot her eye really is. What hides Ace
        // out there is the frame and the drapes, never the cone's edge; her step at her door lies in the cone but behind the jamb.
        Vector2 spot = new Vector2(spot3.x, spot3.y);
        Check(GraceAtHome.ThroughTheFrontWall(new Vector3(spot.x, spot.y, 1.6f), new Vector3(spot.x, Old(0f, 9f).y, pavement + standing), out _, out _, out by) == GraceAtHome.Through.Wall
              && by == "the north drape", $"Straight out from the window spot there is only the north drape ({by}): she looks slantwise, through the middle lights.");
        Vector2 looks = new Vector2(GraceAtHome.StreetAhead.x, GraceAtHome.StreetAhead.y) - spot;
        float offStraightOut = Vector2.Angle(looks, Vector2.up);
        Check(GraceAtHome.StreetAhead.x < GraceAtHome.DoorNorth && GraceAtHome.StreetAhead.x > 0f && offStraightOut > 25f && offStraightOut < 40f,
            $"From the window spot she looks at the road in front of her door, {offStraightOut:0}° off straight out toward her door's side (25°-40°).");
        Vector2 At(float ox, float oy) { Vector3 p = Old(ox, oy); return new Vector2(p.x, p.y); }
        float half = GraceNight.Cone * .5f, worst = 0f, worstUnder = 0f, step = 0f;
        foreach (Vector2 eye in new[] { spot, spot + new Vector2(0f, .2f), spot + new Vector2(-.1f, .15f), spot + new Vector2(.1f, .15f), spot + new Vector2(0f, -.05f) })
        {
            foreach (Vector2 p in new[] { At(1.20f, 5.50f), At(1.11f, 5.60f), At(1.35f, 5.45f), At(1.00f, 5.70f), At(1.50f, 5.40f), At(1.25f, 5.80f), At(1.11f, 6.20f), At(1.73f, 5.55f) })
                worst = Mathf.Max(worst, Vector2.Angle(looks, p - eye));
            worstUnder = Mathf.Max(worstUnder, Vector2.Angle(looks, At(3.76f, 5.70f) - eye));
            step = Mathf.Max(step, Vector2.Angle(looks, At(1.11f, 4.78f) - eye));
        }
        Check(worst < half - 15f, $"From the window spot the pavement in front of her door, a pace to 2 m out, is inside her cone with 15° to spare (at most {worst:0}° off; ±{half:0}°).");
        Check(worstUnder < half - 15f, $"...and so is the pavement under her window (at most {worstUnder:0}° off), which the north drape hides instead.");
        Check(step < half, $"...and her step at her door too ({step:0}° off): the jamb hides it, not the cone's edge.");
        // Her routine's pause at the glass: once a night with her tea (her new house: one cup, 11:50 PM), never on a Thursday.
        float[] pauses = GraceNight.WindowPauses(GraceNight.Usual);
        Check(pauses.Length == 1 && GraceNight.Clock(pauses[0]) == "11:50 PM",
            "Her usual night brings her to her front window once, with her tea (11:50 PM).");
        Check(GraceNight.WindowPauses(GraceNight.Thursday).Length == 0 && GraceNight.WindowPauses(null).Length == 0, "Thursdays she doesn't pass her window with tea.");
        // Her creaky board, her creaky tread and her doors opened at a walk carry as far as the night's creaks (the Grace rules
        // measure them against her pillow with GraceNight's numbers).
        Check(GraceNight.CreakCarries == NightNoise.CreakyStairRadius && GraceNight.SoftCreakCarries < NightNoise.CreakyStairRadius,
            $"A creak carries {NightNoise.CreakyStairRadius:0} m (NightNoise), a sneaking one less ({GraceNight.SoftCreakCarries:0.0} m).");
        return n;
    }

    // Unity's own serializer, which is what the real save uses.
    static int CheckUnityJson()
    {
        int n = 0;
        void Check(bool ok, string why) { n++; if (!ok) throw new InvalidOperationException(why); }
        var ledger = new NightLedger();
        ledger.Take(NightThings.GraceGnome, "grace", 1);
        ledger.Faced(ledger.Unfaced("grace", 2), true, 2);
        ledger.CameHome();
        var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { day = 2, night = ledger.Snapshot() }));
        back.ValidateAndMigrate();
        var again = new NightLedger();
        again.Restore(back.night);
        Check(again.HasTrophy(NightThings.GraceGnome) && again.Suspicion("grace") == 1 && again.Nights == 1
              && again.Deeds.Count == 1 && again.Deeds[0].faced && again.Deeds[0].cracked && again.Deeds[0].facedDay == 2,
            "The night's record survives Unity's JSON.");
        var old = JsonUtility.FromJson<SaveData>("{\"version\":5,\"day\":4}");
        old.ValidateAndMigrate();
        Check(old.night != null && old.night.trophies.Length == 0 && old.night.deeds.Length == 0 && old.night.nights == 0,
            "A save from before the nights loads with an empty record.");
        // The man at the bins, through Unity's JSON too.
        var met = new NightLedger();
        met.Meet();
        met.Warm(2);
        met.Learn(LodgerStory.Nerve);
        met.Take(NightThings.GraceGnome, "grace", 1);
        met.Give(NightThings.GraceGnome);
        var round = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { day = 2, night = met.Snapshot() }));
        round.ValidateAndMigrate();
        var metAgain = new NightLedger();
        metAgain.Restore(round.night);
        Check(metAgain.MetHim && metAgain.Warmth == 2 && metAgain.Knows(LodgerStory.Nerve) && metAgain.HasGiven(NightThings.GraceGnome)
              && !metAgain.OnShelf(NightThings.GraceGnome), "The man at the bins survives Unity's JSON: met, warmth, lessons, his corner.");
        Check(!old.night.metHim && old.night.warmth == 0 && old.night.lessons.Length == 0 && old.night.given.Length == 0,
            "A save from before him: not met, no warmth, no lessons, nothing given.");
        // His favours and the officer's question, through Unity's JSON too (session 3).
        NightLedger favours = Favoured();
        var favoursBack = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { day = 4, night = favours.Snapshot() }));
        favoursBack.ValidateAndMigrate();
        var favoursAgain = new NightLedger();
        favoursAgain.Restore(favoursBack.night);
        Check(SameFavours(favours, favoursAgain), "His favours, the skips, the visit and note days and the officer's question survive Unity's JSON.");
        Check(old.night.favour == "" && old.night.skips == 0 && old.night.visitDay == 0 && old.night.dropped.Length == 0 && old.night.questions.Length == 0,
            "A save from before the favours: none of them.");
        return n;
    }

    // Playtest 1 Nov (observe-B #7, page-check #12: caught at 11:32 PM, two hours before her bedtime, and the card never said
    // why): the "Caught." card says she was still up when her night hadn't reached its bedtime (NightCycle.StillUp), and not
    // when she was asleep and woke, or up for her glass of water. Editor only: NightCycle is a MonoBehaviour.
    static int TheCaughtCard()
    {
        int n = 0;
        void Check(bool ok, string why) { n++; if (!ok) throw new InvalidOperationException(why); }
        Check(NightCycle.CaughtLine("in her house", true) == "Grace was still up and saw Ace in her house. Whatever Ace took tonight goes back.",
            "The Caught card, still up: \"" + NightCycle.CaughtLine("in her house", true) + "\".");
        Check(NightCycle.CaughtLine("from her front window", false) == "Grace saw Ace from her front window. Whatever Ace took tonight goes back.",
            "The Caught card, woken: as before (\"" + NightCycle.CaughtLine("from her front window", false) + "\").");
        // 7 Nov 2026 (Round 4, his n7 pick a: "the Caught card says why (she heard you; she saw you on the stairs)").
        Check(NightCycle.CaughtLine(NightCycle.WhereSeen(NightThings.Cold.Stairs), false, true) == "Grace heard Ace and found him on her stairs. Whatever Ace took tonight goes back.",
            "The Caught card, heard: \"" + NightCycle.CaughtLine(NightCycle.WhereSeen(NightThings.Cold.Stairs), false, true) + "\".");
        Check(NightCycle.CaughtLine(NightCycle.WhereSeen(NightThings.Cold.Kitchen), false, false) == "Grace saw Ace in her kitchen. Whatever Ace took tonight goes back.",
            "The Caught card, seen: where she saw Ace.");
        foreach (string room in NightThings.Cold.Rooms())
        {
            string line = NightCycle.CaughtLine(NightCycle.WhereSeen(room), true, true);
            Check(line.Length <= 150 && NightCycle.WhereSeen(room).Length > 0, $"The card for '{room}' keeps to 150 characters (\"{line}\").");
        }
        Check(NightThings.Cold.CardLine.Length > 0 && NightThings.Cold.CardLine.IndexOf("that's all", StringComparison.OrdinalIgnoreCase) < 0,
            $"The card's last line says the next day costs (\"{NightThings.Cold.CardLine}\"), not \"For now, that's all.\"");
        foreach (GraceNight.Act act in new[] { GraceNight.Act.Sit, GraceNight.Act.Tea, GraceNight.Act.ComeHome, GraceNight.Act.Bed })
            Check(NightCycle.StillUp(act), $"Caught during her {act}: she was still up.");
        foreach (GraceNight.Act act in new[] { GraceNight.Act.Sleep, GraceNight.Act.Water, GraceNight.Act.Out })
            Check(!NightCycle.StillUp(act), $"Caught during her {act}: not \"still up\" (asleep and woken, up for water, or out).");
        return n;
    }
#endif

    /// <summary>A ledger part way through the favours (for the save round trips): the gnome given, the cups asked and skipped once,
    /// the officer's question flinched at.</summary>
    public static NightLedger Favoured()
    {
        var ledger = new NightLedger();
        ledger.Meet(1);
        ledger.Take(NightThings.GraceGnome, GraceCameraEpisode.ProfileId, 1);
        ledger.Give(NightThings.GraceGnome);
        ledger.CameHome(1);
        ledger.Ask(2);
        ledger.CameHome(2);
        ledger.Questioned("officer.description", OfficerStory.ProfileId, 3, true);
        return ledger;
    }

    /// <summary>The same, three skips on: his mess and his word are due on Day 6.</summary>
    public static NightLedger Stalled()
    {
        NightLedger ledger = Favoured();
        ledger.Ask(3);
        ledger.CameHome(3);
        ledger.CameHome(4);   // a night off
        ledger.Ask(5);
        ledger.CameHome(5);
        return ledger;
    }

    /// <summary>Two ledgers agree on his favours and the questions.</summary>
    public static bool SameFavours(NightLedger a, NightLedger b) =>
        a.Favour == b.Favour && a.AskedOn == b.AskedOn && a.LastAsked == b.LastAsked && a.Skips == b.Skips && a.VisitDay == b.VisitDay
        && a.MessDay == b.MessDay && a.WordDay == b.WordDay
        && a.NoteDay == b.NoteDay && a.NoteFavour == b.NoteFavour && a.Dropped.Count == b.Dropped.Count && a.Questions.Count == b.Questions.Count
        && (a.Questions.Count == 0 || a.Questions[0].id == b.Questions[0].id && a.Questions[0].cracked == b.Questions[0].cracked
            && a.Questions[0].day == b.Questions[0].day && a.Questions[0].who == b.Questions[0].who)
        && a.Suspicion(OfficerStory.ProfileId) == b.Suspicion(OfficerStory.ProfileId);

    // ---------- Night 3, the cones (16 Nov 2026; the lead's seven calls) ----------
    // The man's third favour, built as the cups are: a thing in the game nobody owns (so nobody comes in about it, and no fact about
    // it is filed under a nameless person), asked on the night after the cups are back, given as the cups are, paying Routines (two
    // facts of Grace's usual night from her own plan, nothing in the rules) and the works' page; the parking page waits for its ask
    // in a save that heard the deal before the cones were in the game; the third quest step's thing.
    static int TheCones()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }
        LodgerStory.Favour f = LodgerStory.FindFavour(LodgerStory.Cones);
        NightThing cones = NightThings.Find(LodgerStory.Cones);
        Check(f != null && cones == NightThings.ConesOfTheWorks && cones.id == "street.cones" && LodgerStory.Cones == "street.cones",
            "The cones are a thing in the game, under the favour's saved id (\"street.cones\").");
        Check(cones.owner == "" && NightThings.OwnedBy("") == null && NightThings.OwnedBy(GraceCameraEpisode.ProfileId) == NightThings.GnomeOfGrace,
            "Nobody owns the cones (and by day Grace still talks about her gnome).");
        Check(string.IsNullOrWhiteSpace(cones.complaint) && string.IsNullOrWhiteSpace(cones.held) && string.IsNullOrWhiteSpace(cones.cracked)
              && string.IsNullOrWhiteSpace(cones.mention) && string.IsNullOrWhiteSpace(cones.topic),
            "Nobody says a word about them by day: no mention, no complaint, no reaction.");
        Check(cones.plural && cones.Is(cones.name) == "are" && cones.Is(cones.unknownName) == "is",
            $"\"{cones.name}\" are; \"{cones.unknownName}\" is (one stack).");

        // The notebook: what Ace writes about them goes under the man at the bins, never a blank who; the page files it under the cones.
        NotebookFactData heard = NightThings.Mentioned(cones, ""), taken = NightThings.Taken(cones, "", true), shelved = NightThings.Taken(cones, null, false);
        foreach (NotebookFactData fact in new[] { heard, taken, shelved })
            Check(fact != null && fact.who == LodgerStory.PagesWho && fact.name == LodgerStory.PagesName && NoteSubjects.KeyOf(fact) == NoteSubjects.Cones,
                $"'{fact?.id}': filed under \"{fact?.name}\" ({fact?.who}), not a nameless person; on the page, under the cones.");
        Check(heard.text == cones.notebookMention && taken.text == cones.notebookTakenFor && shelved.text == cones.notebookTaken,
            "In the cones' own words.");
        Check(NightThings.Complained(cones, "x") == null && NightThings.Suspects(cones, "x") == null,
            "No complaint and no suspicion to write: nobody owns them.");
        foreach (NotebookFactData fact in new[] { heard, taken, shelved })
            Check(NoteSubjects.Gist(fact.text) != null || WordBudget.Words(StreetNames.Resolve(fact.text)) <= NoteSubjects.LineWords,
                $"\"{fact.text}\" fits the page's line, or has a short form.");
        // The Grace facts of 2 Nov's people: a regular's fact still goes under her (the rule only changes for a thing nobody owns).
        NotebookFactData barnaby = NightThings.Taken(NightThings.GnomeOfGrace, NotebookEntries.GraceName, true);
        Check(barnaby.who == GraceCameraEpisode.ProfileId && barnaby.name == NotebookEntries.GraceName, "A thing someone owns is still filed under them.");

        // The ledger: taken with no owner, given as the cups are; nobody due the morning after; nothing left to ask.
        var ledger = new NightLedger();
        ledger.Meet(1);
        ledger.Take(NightThings.GraceGnome, GraceCameraEpisode.ProfileId, 1);
        ledger.Give(NightThings.GraceGnome);
        ledger.CameHome(1);
        ledger.Ask(2);
        ledger.Take(NightThings.GraceCups, GraceCameraEpisode.ProfileId, 2);
        ledger.Give(NightThings.GraceCups);
        ledger.CameHome(2);
        Check(ledger.Favour == LodgerStory.Cones && ledger.AskedOn == 0 && LodgerStory.WhatTonight(ledger, 3, id => true) == LodgerStory.Tonight.Ask,
            "The cups back: on Night 3 he asks for the cones (a night carries its day's number).");
        Check(LodgerStory.WhatTonight(ledger, 4, id => true) == LodgerStory.Tonight.Off, "The night after Day 4 is still his night off.");
        Check(LodgerStory.AskScene(f, 0) == "night3.ask" && LodgerStory.AskScene(f, 5) == "night3.ask" && f.firstLine == "lodger.night3.02",
            "His ask is Night 3's scene, warm or not; Ace hears of the cones on its second line.");
        ledger.Ask(3);
        Check(LodgerStory.Errand(ledger) == LodgerStory.Cones && ledger.AskedOn == 3, "Asked: the cones are Ace's errand.");
        Check(ledger.Take(LodgerStory.Cones, cones.owner, 3) && ledger.HasTrophy(LodgerStory.Cones), "Taken on Night 3, with no owner.");
        int conesDeeds = 0, ownedCones = 0;
        foreach (NightDeedData d in ledger.Deeds)
            if (d.thing == LodgerStory.Cones) { conesDeeds++; if (!string.IsNullOrEmpty(d.owner)) ownedCones++; }
        Check(conesDeeds == 1 && ownedCones == 0 && ledger.Unfaced("", 4) == null && !ledger.OwnersDue(4).Contains(""),
            "Nobody has anything to tell Ace about them on Day 4 (the deed has no owner, and nobody is due about it).");
        Check(ledger.Give(LodgerStory.Cones) && ledger.HasGiven(LodgerStory.Cones) && !ledger.OnShelf(LodgerStory.Cones), "Given to him: his, off Ace's shelf.");
        Check(ledger.Favour == "" && LodgerStory.Errand(ledger) == "" && LodgerStory.WhatTonight(ledger, 5, id => true) == LodgerStory.Tonight.Wait,
            "No favour left: from Night 5, nothing tonight (until the next favour is written).");
        ledger.CameHome(3);
        Check(ledger.Skips == 0 && !ledger.VisitDue(4) && !ledger.MessDue(4), "A night that ends with the cones given is no skip.");

        // What he pays: Routines, two facts of her usual night from her plan, and the works' page.
        Check(f.teaches == LodgerStory.Routines && LodgerStory.LessonFor(LodgerStory.Cones) == LodgerStory.Routines, "The cones pay Routines.");
        LodgerStory.Lesson routines = LodgerStory.FindLesson(LodgerStory.Routines);
        Check(routines != null && routines.name == "Routines" && routines.card.Length > 0 && !WordBudget.Over(routines.card, WordBudget.CardLineWords)
              && routines.card.Length <= WordBudget.CardLineChars && !WordBudget.Over(routines.learned, WordBudget.Note),
            $"Routines: its card's line keeps to a card's {WordBudget.CardLineWords} words and {WordBudget.CardLineChars} characters (\"{routines?.card}\").");
        (float from, float to)[] watches = GraceNight.WindowWatches(GraceNight.Usual);
        string window = LodgerStory.WindowAt(), water = LodgerStory.WaterAt();
        string windowClock = watches.Length > 0 ? GraceNight.Clock(watches[0].from) : "?";
        Check(watches.Length == 1 && windowClock.StartsWith(window + " ", StringComparison.Ordinal) && window.Length > 0,
            $"Her window watch is her plan's, walked (\"{window}\": {windowClock} to {(watches.Length > 0 ? GraceNight.Clock(watches[0].to) : "?")}).");
        Check(GraceNight.Clock(GraceNight.UsualWater).StartsWith(water + " ", StringComparison.Ordinal) && water.Length > 0,
            $"Her water is her plan's (\"{water}\": {GraceNight.Clock(GraceNight.UsualWater)}).");
        var facts = new List<NotebookFactData>(LodgerStory.LessonFacts(LodgerStory.Routines));
        Check(facts.Count == 2 && facts[0].id == LodgerStory.WindowFactId && facts[1].id == LodgerStory.WaterFactId,
            "Routines writes two facts: her window, her water.");
        Check(facts.Count == 2 && facts[0].text.Contains(window) && facts[1].text.Contains(water), $"At her plan's hours: \"{facts[0].text}\", \"{facts[1].text}\".");
        foreach (NotebookFactData fact in facts)
            Check(fact.source == Notebook.Sources.Inherited && fact.who == LodgerStory.PagesWho && fact.kind == Notebook.Kinds.Schedule
                  && NoteSubjects.KeyOf(fact) == NoteSubjects.Grace && WordBudget.Words(fact.text) <= NoteSubjects.LineWords && !WordBudget.Over(fact.text, WordBudget.Page),
                $"'{fact.id}': in his hand, about Grace, within the page's line ({WordBudget.Report(fact.text, NoteSubjects.LineWords)}).");
        foreach (string other in new[] { LodgerStory.Nerve, LodgerStory.Feet, LodgerStory.Doors, "" })
            Check(!LodgerStory.LessonFacts(other).GetEnumerator().MoveNext(), $"Lesson '{other}' writes nothing in the notebook.");
        NotebookFactData page = LodgerStory.PageFor(LodgerStory.Cones, id => false);
        Check(page != null && page.id == "lodger.page.works" && page.kind == Notebook.Kinds.Secret && NoteSubjects.KeyOf(page) == NoteSubjects.Works
              && WordBudget.Words(StreetNames.Resolve(page.text)) <= NoteSubjects.LineWords,
            $"The cones' page is about the works, paid whatever else is in the game (\"{StreetNames.Resolve(page?.text)}\").");

        // The parking page: with the notebook on Night 0 once the cones are in the game; at the cones' ask for a save that heard the deal before.
        var about = new List<NotebookFactData>(LodgerStory.PagesAbout(LodgerStory.Cones));
        Check(about.Count == 1 && about[0].id == "lodger.page.parking" && about[0].source == Notebook.Sources.Inherited,
            "The first pages about the cones: the parking page (it goes in at their ask when a save never got it).");
        Check(!LodgerStory.PagesAbout(NightThings.GraceGnome).GetEnumerator().MoveNext() && !LodgerStory.PagesAbout("").GetEnumerator().MoveNext(),
            "No first page waits for the gnome.");
        var old = new Notebook();
        foreach (NotebookFactData p0 in LodgerStory.Pages(id => id != LodgerStory.Cones)) old.Learn(p0, 1);
        int learned = 0;
        foreach (NotebookFactData p1 in LodgerStory.PagesAbout(LodgerStory.Cones)) if (old.Learn(p1, 3)) learned++;
        int again = 0;
        foreach (NotebookFactData p2 in LodgerStory.PagesAbout(LodgerStory.Cones)) if (old.Learn(p2, 5)) again++;
        Check(learned == 1 && again == 0 && old.Knows("lodger.page.parking") && old.Count == 4,
            "A save from before the cones: the parking page goes in at their ask, once.");

        // The page's words, the quest's step, the notes.
        NoteSubjects.Errand errand = NoteSubjects.FindErrand(LodgerStory.Cones);
        Check(errand != null && errand.whereKey == NoteSubjects.Works && NoteSubjects.Find(NoteSubjects.Works)?.kind == NoteKind.Place,
            "The page says where: the road works, a place.");
        Check(LodgerStory.SeeNotes(f) == "The cones: see notes" && LodgerStory.Hint(f, cones.name, 3) == "The cones: Ace wrote down where. See notes.",
            $"From Night 2 on, the Now line and the note point at the notebook (\"{LodgerStory.Hint(f, cones.name, 3)}\").");
        Check(LodgerStory.Door(f, cones.name) == "Hands full: the cones go to the man first.", "Her door says why, in the cones' words.");
        return count;
    }

    // 2 Nov 2026 (Round 2, his D10: "After Night 1 the addresses live only in the notebook; the Now line points at it"): so the
    // notebook's page must hold where every errand is, whatever Ace has written down. For each of his favours that is a thing in
    // the game, still to take, the page's tonight entries are the thing first, its line opening with the Now line's own words
    // ("Grace's cups. Bring him a sleeve." under "Grace's cups: see notes"), then its place titled as the page names it, and where
    // in it. 16 Nov 2026 (Night 3, the cones): the cones are a thing in the game now, and their place is the road works, not her
    // house: the gnome's and the cups' place is still titled with her address ("12 West Street"), the cones' "The road works" (the
    // check said every place was her address while the cones were left out). Pure since then (NoteSubjects and the notebook have no
    // Unity types): the console checks (Tools/claude/grace_house/night) run it as the editor's menu does.
    public static int TheNotebookHoldsWhere()
    {
        int n = 0;
        void Check(bool ok, string why) { n++; if (!ok) throw new InvalidOperationException(why); }
        string address = StreetNames.Resolve("12 " + StreetNames.Token(LodgerStory.GraceStreet));
        int favours = 0;
        foreach (LodgerStory.Favour f in LodgerStory.Favours)
        {
            NightThing thing = NightThings.Find(f.id);
            if (thing == null) continue;   // a favour that isn't a thing in the game: nothing to take
            favours++;
            string see = LodgerStory.SeeNotes(f);
            string subject = see.IndexOf(':') > 0 ? see.Substring(0, see.IndexOf(':')) : see;
            NoteSubjects.Errand errand = NoteSubjects.FindErrand(f.id);
            NoteSubject place = errand != null ? NoteSubjects.Find(errand.whereKey) : null;
            string title = f.id == LodgerStory.Cones ? "The road works" : address;
            Check(place != null && place.kind == NoteKind.Place && StreetNames.Resolve(place.title) == title,
                $"Favour '{f.id}': its place on the page is \"{title}\" (\"{(place != null ? StreetNames.Resolve(place.title) : "none")}\").");
            foreach (Notebook book in new[] { new Notebook(), WithMention(thing) })
            {
                List<NoteEntry> page = NoteSubjects.Entries(book, new NightLedger(), NoteStage.ToTake, f.id);
                NoteEntry first = page.Count > 0 ? page[0] : null, where = page.Count > 1 ? page[1] : null;
                string kind = book.Count == 0 ? "an empty notebook" : "a notebook that heard of it";
                Check(first != null && first.now && first.key == NoteSubjects.KeyOfThing(f.id) && NoteSubjects.Plain(first.line).StartsWith(subject, StringComparison.Ordinal),
                    $"Favour '{f.id}', {kind}: tonight's first entry is the thing, its line opening with the Now line's \"{subject}\" (\"{NoteSubjects.Plain(first?.line)}\").");
                Check(where != null && where.now && where.subject != null && where.subject.kind == NoteKind.Place && where.title == title
                      && NoteSubjects.Plain(where.line).Length > 0,
                    $"Favour '{f.id}', {kind}: then its place, titled \"{where?.title}\" (wanted \"{title}\"), and where in it (\"{NoteSubjects.Plain(where?.line)}\").");
            }
        }
        Check(favours == 3, $"The gnome, the cups and the cones are all checked ({favours} favour(s) that are things in the game).");
        return n;
    }

    static Notebook WithMention(NightThing thing)
    {
        var book = new Notebook();
        book.Learn(NightThings.Mentioned(thing, NotebookEntries.GraceName), 1);
        return book;
    }

    public static int RunAll()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }

        // ---------- the ledger ----------
        var ledger = new NightLedger();
        int changes = 0;
        ledger.Changed += () => changes++;
        Check(ledger.Trophies.Count == 0 && ledger.Unfaced("grace", 5) == null && ledger.Nights == 0, "A new ledger is empty.");
        Check(ledger.Take("grace.gnome", "grace", 1), "Taking a thing is new the first time.");
        Check(!ledger.Take("grace.gnome", "grace", 2), "A thing can only be taken once.");
        Check(!ledger.Take("", "grace", 1) && !ledger.Take(null, "grace", 1), "Nothing without an id is taken.");
        Check(ledger.HasTrophy("grace.gnome") && ledger.Trophies.Count == 1 && changes == 1, "The trophy is on the shelf, and the shelf heard once.");
        Check(ledger.Unfaced("grace", 1) == null, "The owner can't tell Ace about it on the night it happened.");
        NightDeedData deed = ledger.Unfaced("grace", 2);
        Check(deed != null && deed.thing == "grace.gnome" && deed.night == 1, "The next morning, Grace has something to tell Ace.");
        Check(ledger.Unfaced("thomas", 2) == null && ledger.Unfaced(null, 2) == null, "Only the owner has.");
        Check(ledger.OwnersDue(2).Count == 1 && ledger.OwnersDue(2)[0] == "grace" && ledger.OwnersDue(1).Count == 0,
            "Who is due in the morning follows the same rule.");
        Check(ledger.Faced(deed, false, 2) && deed.faced && !deed.cracked && deed.facedDay == 2 && ledger.Suspicion("grace") == 0,
            "A straight face costs nothing.");
        Check(!ledger.Faced(deed, true, 3) && ledger.Suspicion("grace") == 0, "Each deed is faced once.");
        Check(ledger.Unfaced("grace", 9) == null && ledger.OwnersDue(9).Count == 0, "Nothing is left to tell once it's been told.");

        var cracked = new NightLedger();
        cracked.Take("grace.gnome", "grace", 1);
        cracked.Take("grace.birdbath", "grace", 3);
        Check(cracked.Unfaced("grace", 2)?.thing == "grace.gnome", "The oldest deed is told first.");
        cracked.Faced(cracked.Unfaced("grace", 2), true, 2);
        Check(cracked.Suspicion("grace") == 1 && cracked.Unfaced("grace", 3) == null && cracked.Unfaced("grace", 4)?.thing == "grace.birdbath",
            "A crack makes the owner suspicious; the next deed waits for its own morning.");
        cracked.Faced(cracked.Unfaced("grace", 4), true, 4);
        Check(cracked.Suspicion("grace") == 2 && cracked.Suspicion("thomas") == 0, "Suspicion adds up, per person.");
        Check(!cracked.Faced(new NightDeedData { thing = "x", owner = "grace" }, true, 5) && cracked.Suspicion("grace") == 2,
            "A deed the ledger doesn't hold changes nothing.");

        cracked.CameHome();
        cracked.CameHome();
        NightSaveData saved = cracked.Snapshot();
        Check(saved.nights == 2 && saved.trophies.Length == 2 && saved.deeds.Length == 2 && saved.suspicion.Length == 1
              && saved.suspicion[0].who == "grace" && saved.suspicion[0].level == 2, "The snapshot holds everything.");
        saved.deeds[0].faced = false;
        Check(cracked.Deeds[0].faced, "The snapshot is a copy: changing it doesn't change the ledger.");
        var restored = new NightLedger();
        int restores = 0;
        restored.Changed += () => restores++;
        restored.Restore(cracked.Snapshot());
        Check(restored.Nights == 2 && restored.HasTrophy("grace.birdbath") && restored.Suspicion("grace") == 2
              && restored.Deeds.Count == 2 && restores == 1, "A restore brings it all back and tells the shelves once.");
        restored.Restore(new NightSaveData
        {
            nights = -3,
            trophies = new[] { "a", "a", "", null },
            deeds = new[] { new NightDeedData { thing = "a", owner = "grace" }, new NightDeedData { thing = "a" }, null, new NightDeedData() },
            suspicion = new[] { new SuspicionData { who = "grace", level = 0 }, null, new SuspicionData { who = "", level = 3 } },
        });
        Check(restored.Nights == 0 && restored.Trophies.Count == 1 && restored.Deeds.Count == 1 && restored.Suspicion("grace") == 0,
            "A damaged save's repeats, blanks and nonsense are dropped.");
        restored.Restore(null);
        Check(restored.Trophies.Count == 0 && restored.Deeds.Count == 0 && restored.Nights == 0, "Restoring nothing empties the ledger.");

        // ---------- the save ----------
        var data = new SaveData { day = 2, dayCompleted = true, recap = new RecapSaveData { day = 2 }, night = cracked.Snapshot() };
        Check(data.TryCreateNextDay(out SaveData next) && next.night != null && next.night.trophies.Length == 2 && next.day == 3,
            "Tomorrow's checkpoint carries the night's record.");
        var blank = new SaveData { night = null };
        blank.ValidateAndMigrate();
        Check(blank.night != null && blank.night.deeds.Length == 0, "A save without the record gets an empty one.");

        // ---------- the meter ----------
        var meter = new StraightFaceMeter(1f, .2f, .03f, 6f, .5f);
        Check(Math.Abs(meter.GreenLeft - .4f) < 1e-4f && Math.Abs(meter.GreenRight - .6f) < 1e-4f, "The green sits where it's put.");
        Check(meter.Needle == 0f && !meter.Stopped, "The needle starts at the left, running.");
        meter.Tick(.5f);
        Check(Math.Abs(meter.Needle - .5f) < 1e-4f && meter.Stop() && meter.Held && meter.Stopped, "Stopped in the green: held.");
        meter.Tick(.3f);
        Check(Math.Abs(meter.Needle - .5f) < 1e-4f, "A stopped needle stays put.");
        Check(meter.Stop() && meter.Held, "Only the first stop counts.");

        var miss = new StraightFaceMeter(1f, .2f, .03f, 6f, .5f);
        miss.Tick(.2f);
        Check(!miss.Stop() && !miss.Held && !miss.TimedOut, "Stopped far from the green: cracked.");

        var near = new StraightFaceMeter(1f, .2f, .03f, 6f, .5f);
        near.Tick(.38f);
        Check(near.Stop(), "Stopped just short of the green: near enough holds.");
        var tooFar = new StraightFaceMeter(1f, .2f, .03f, 6f, .5f);
        tooFar.Tick(.36f);
        Check(!tooFar.Stop(), "A little further out doesn't.");

        var back = new StraightFaceMeter(1f, .2f, 0f, 6f, .5f);
        back.Tick(1.5f);
        Check(Math.Abs(back.Needle - .5f) < 1e-4f && back.Stop(), "The needle comes back: at 1.5 sweeps it's in the middle again.");
        var right = new StraightFaceMeter(1f, .2f, 0f, 6f, .5f);
        right.Tick(1f);
        Check(Math.Abs(right.Needle - 1f) < 1e-4f && !right.Stop(), "At the right end after one sweep.");

        var slow = new StraightFaceMeter(1f, .2f, .03f, 6f, .5f);
        for (int i = 0; i < 59; i++) slow.Tick(.1f);
        Check(!slow.Stopped, "Still running just before the patience runs out.");
        slow.Tick(.2f);
        Check(slow.Stopped && slow.TimedOut && !slow.Held && !slow.Stop(), "Never stopped: Ace cracks when the patience runs out.");

        var odd = new StraightFaceMeter(float.NaN, 5f, -1f, 0f, 2f);
        Check(odd.SweepSeconds >= .2f && odd.Green <= .9f && odd.Near >= 0f && odd.Patience >= 1f
              && odd.GreenLeft >= 0f && odd.GreenRight <= 1f, "Nonsense settings are made safe.");
        odd.Tick(float.NaN);
        odd.Tick(-1f);
        odd.Tick(float.PositiveInfinity);
        Check(odd.Elapsed == 0f && !odd.Stopped, "Nonsense time moves nothing.");

        var rolls = new List<float>();
        var random = new System.Random(7);
        for (int i = 0; i < 200; i++)
        {
            StraightFaceMeter rolled = StraightFaceMeter.Rolled(1.1f, .22f, .03f, 6f, random);
            rolls.Add(rolled.GreenCentre);
            Check(rolled.GreenCentre >= .25f - 1e-4f && rolled.GreenCentre <= .75f + 1e-4f && rolled.GreenLeft >= 0f && rolled.GreenRight <= 1f,
                "The green is rolled somewhere in the middle half.");
        }
        rolls.Sort();
        Check(rolls[199] - rolls[0] > .3f, "The green moves around from one morning to the next.");
        var sameA = StraightFaceMeter.Rolled(1.1f, .22f, .03f, 6f, new System.Random(3));
        var sameB = StraightFaceMeter.Rolled(1.1f, .22f, .03f, 6f, new System.Random(3));
        Check(sameA.GreenCentre == sameB.GreenCentre, "The same seed rolls the same green (its own random numbers).");
        Check(StraightFaceMeter.Rolled(1.1f, .22f, .03f, 6f, null).GreenCentre == .5f, "No random numbers: the green sits in the middle.");

        // Round 4 (7 Nov 2026; his Day 2 note: "the green should be very, very small so that players can make mistakes"; the brief:
        // "base green about 8-10% of the bar, Nerve makes it about 15-16% (not 41%)"). What holds is the green and its yellow, as
        // the 41% counted them: the gnome's 9% without Nerve, 15.5% with it; the green alone 5% to 11.5%, visibly more than double.
        NightThing gnome = NightThings.GnomeOfGrace;
        var easy = new StraightFaceMeter(gnome.sweepSeconds, gnome.green, gnome.near, gnome.patience, .5f);
        float window = (easy.Green + 2f * easy.Near) * easy.SweepSeconds;
        float bare = LodgerStory.Holds(gnome.green, gnome.near, false), nerved = LodgerStory.Holds(gnome.green, gnome.near, true);
        Check(bare >= .08f && bare <= .10f, $"Without Nerve the gnome's meter holds in {bare:0.000} of the bar (about 8-10%).");
        Check(nerved >= .15f && nerved <= .16f, $"With Nerve, {nerved:0.000} of the bar (about 15-16%, not 41%).");
        Check(LodgerStory.Green(gnome.green, true) >= 2f * gnome.green, $"Nerve more than doubles the green ({gnome.green:0.000} to {LodgerStory.Green(gnome.green, true):0.000}): a change anyone sees.");
        Check(window >= .08f && window <= .12f && nerved * gnome.sweepSeconds >= .15f && nerved * gnome.sweepSeconds <= .2f,
            $"The gnome's window is {window * 1000f:0} ms a pass without Nerve, {nerved * gnome.sweepSeconds * 1000f:0} ms with it (it was 447 ms).");
        Check(gnome.patience >= 3f * gnome.sweepSeconds, "There's time for a few sweeps before Ace cracks anyway.");

        // Four bands, colours only: green and yellow hold, orange and red crack; still two outcomes (Held, Cracked).
        var bands = new StraightFaceMeter(1f, .1f, .02f, 6f, .5f, .06f);
        Check(bands.BandAt(.5f) == StraightFaceMeter.Band.Green && bands.BandAt(.56f) == StraightFaceMeter.Band.Near
              && bands.BandAt(.6f) == StraightFaceMeter.Band.Close && bands.BandAt(.7f) == StraightFaceMeter.Band.Far
              && bands.BandAt(.44f) == StraightFaceMeter.Band.Near && bands.BandAt(.38f) == StraightFaceMeter.Band.Close && bands.BandAt(.05f) == StraightFaceMeter.Band.Far,
            "The bar's bands from its middle out: green, yellow, orange, red, the same both sides.");
        foreach (float at in new[] { .5f, .53f, .56f, .57f, .6f, .62f, .7f, .9f, .44f, .4f, .2f })
            Check(bands.InGreen(at) == (bands.BandAt(at) == StraightFaceMeter.Band.Green || bands.BandAt(at) == StraightFaceMeter.Band.Near),
                $"At {at:0.00} the band ({bands.BandAt(at)}) and the outcome agree: green and yellow hold, orange and red crack.");
        var inYellow = new StraightFaceMeter(1f, .1f, .02f, 6f, .5f, .06f);
        inYellow.Tick(.56f);
        Check(inYellow.Stop() && inYellow.Held && inYellow.StoppedIn == StraightFaceMeter.Band.Near && inYellow.Nervous,
            "Stopped in the yellow: held, nervously (the same outcome as the green).");
        var inGreen = new StraightFaceMeter(1f, .1f, .02f, 6f, .5f, .06f);
        inGreen.Tick(.5f);
        Check(inGreen.Stop() && !inGreen.Nervous && inGreen.StoppedIn == StraightFaceMeter.Band.Green, "Stopped in the green: held, cleanly.");
        var inOrange = new StraightFaceMeter(1f, .1f, .02f, 6f, .5f, .06f);
        inOrange.Tick(.6f);
        Check(!inOrange.Stop() && inOrange.StoppedIn == StraightFaceMeter.Band.Close && !inOrange.Nervous, "Stopped in the orange: cracked, close.");
        var inRed = new StraightFaceMeter(1f, .1f, .02f, 6f, .5f, .06f);
        inRed.Tick(.8f);
        Check(!inRed.Stop() && inRed.StoppedIn == StraightFaceMeter.Band.Far, "Stopped in the red: cracked.");
        var never = new StraightFaceMeter(1f, .1f, .02f, 2f, .5f, .06f);
        for (int i = 0; i < 30; i++) never.Tick(.1f);
        Check(never.TimedOut && !never.Held && never.StoppedIn == StraightFaceMeter.Band.Far, "Never stopped: cracked, in the red.");
        Check(Math.Abs(bands.HoldsIn - .14f) < 1e-4f && bands.Close == .06f, "What holds is the green and the yellow both sides; the orange is drawn only.");

        // ---------- the gnome's words (placeholders, but never missing) ----------
        Check(NightThings.Find(NightThings.GraceGnome) == gnome && NightThings.OwnedBy("grace") == gnome
              && NightThings.Find("nope") == null && NightThings.Find(null) == null && NightThings.OwnedBy("") == null,
            "The gnome is found by its id and by its owner.");
        Check(gnome.owner == GraceCameraEpisode.ProfileId && gnome.id == "grace.gnome", "It's Grace's, and its id is the saved one.");
        foreach (string line in new[] { gnome.name, gnome.unknownName, gnome.topic, gnome.mention, gnome.waitingMention, gnome.complaint,
                     gnome.held, gnome.cracked, gnome.takenNote, gnome.takenNoteUnknown, gnome.notebookMention, gnome.notebookComplaint,
                     gnome.notebookTaken, gnome.notebookCracked })
            Check(!string.IsNullOrWhiteSpace(line), "Every line is written.");
        Check(gnome.mention.Contains(gnome.name) && gnome.complaint.Contains(gnome.name), "The day and the morning after name the same gnome.");
        // The dialogue pass: Ace asks about it (a short reply), and if Ace never does, she mentions it while she waits.
        Check(gnome.topic.Length <= 30 && gnome.waitingMention.Contains(gnome.name) && !gnome.waitingMention.Contains("\n"),
            "Ace's question is a short reply; her waiting line names the gnome in one line.");
        foreach (string line in new[] { gnome.mention, gnome.waitingMention, gnome.complaint, gnome.held, gnome.cracked })
        {
            Check(!line.Contains("\n\n") && !line.StartsWith("\n") && !line.EndsWith("\n"), "Separate lines, never a paragraph.");
            foreach (string beat in line.Split('\n'))
                Check(beat.Trim().Length > 0 && beat.Length <= 150, $"Each line is short (\"{beat}\").");
        }
        foreach (NightThing thing in NightThings.All)
            Check(!string.IsNullOrEmpty(thing.id) && NightThings.Find(thing.id) == thing, "Every thing's id is unique and found.");

        // ---------- the notebook's shorthand ----------
        NotebookFactData mentioned = NightThings.Mentioned(gnome, "Grace");
        NotebookFactData taken = NightThings.Taken(gnome, "Grace");
        NotebookFactData suspects = NightThings.Suspects(gnome, null);
        Check(mentioned.id == "grace.gnome" && mentioned.who == "grace" && mentioned.name == "Grace"
              && mentioned.kind == Notebook.Kinds.Possession && mentioned.source == Notebook.Sources.Told && mentioned.sure == Notebook.Sureness.Sure,
            "What she said about it is something she told Ace.");
        Check(taken.id == "grace.gnome.taken" && taken.kind == Notebook.Kinds.Secret && taken.source == Notebook.Sources.Found,
            "Taking it is Ace's own secret, found at night.");
        Check(suspects.id == "grace.gnome.suspects" && suspects.name == "grace" && suspects.kind == Notebook.Kinds.Claim,
            "A crack is written down as what she said.");
        Check(NightThings.Mentioned(null, "Grace") == null && NightThings.Taken(null, null) == null
              && NightThings.Complained(null, "Grace") == null, "No thing, no fact.");
        // Taken before Ace had heard of it: the morning's complaint is how Ace learns whose it was, and the
        // notebook keeps what she said then (never the day's mention, which Ace didn't hear).
        NotebookFactData complained = NightThings.Complained(gnome, "Grace");
        Check(complained.id == mentioned.id && complained.who == "grace" && complained.name == "Grace"
              && complained.kind == Notebook.Kinds.Possession && complained.source == Notebook.Sources.Told
              && complained.text == gnome.notebookComplaint && complained.text != gnome.notebookMention,
            "Heard of only in the morning's complaint: the same fact, in the complaint's words.");
        var lateBook = new Notebook();
        Check(lateBook.Learn(complained, 3) && lateBook.Knows(gnome.id) && !lateBook.Learn(mentioned, 3)
              && lateBook.Find(gnome.id).text == gnome.notebookComplaint,
            "Once known from the complaint, the mention's words don't replace it.");
        var book = new Notebook();
        Check(book.Learn(mentioned, 1) && book.Learn(taken, 1) && !book.Learn(mentioned, 2) && book.Find("grace.gnome").confirmedDay == 2,
            "The notebook learns them like any other fact.");
        NotebookFactData takenFor = NightThings.Taken(gnome, "Grace", forHim: true);
        Check(takenFor.id == taken.id && takenFor.text == gnome.notebookTakenFor && takenFor.text != taken.text,
            "Taken for the man at the bins: the same secret, saying who it was for (not the shelf).");

        count += TheManAtTheBins();
        count += TheFavours();
        count += TheOfficer();
        count += CaughtPutsItBack();
        count += HerColdDay();
        count += TheScareOnTheWayOut();
        count += WhoKnowsAboutGrace();
        count += TheCones();
        return count;
    }

    // ---------- Grace's cold day after Caught (Round 4, 7 Nov 2026; his D13 A) ----------
    static int HerColdDay()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }
        var ledger = new NightLedger();
        Check(ledger.ColdWho == "" && !ledger.ColdFor("grace", 3), "Nobody is cold to Ace before anyone has caught him.");
        int changes = 0;
        ledger.Changed += () => changes++;
        ledger.CaughtBy("grace", 2, NightThings.Cold.Kitchen);
        Check(changes == 1 && ledger.ColdWho == "grace" && ledger.ColdNight == 2 && ledger.ColdWhere == NightThings.Cold.Kitchen,
            "Caught on Night 2 in her kitchen: the record keeps who, which night and where.");
        Check(!ledger.ColdFor("grace", 2) && ledger.ColdFor("grace", 3) && !ledger.ColdFor("grace", 4) && !ledger.ColdFor("officer", 3),
            "Her visit the next day is cold, and only that day; nobody else's.");
        ledger.CaughtBy("", 3, "x");
        Check(ledger.ColdWho == "grace" && ledger.ColdNight == 2, "Nobody named, nothing changes.");
        var back = new NightLedger();
        back.Restore(ledger.Snapshot());
        Check(back.ColdFor("grace", 3) && back.ColdWhere == NightThings.Cold.Kitchen, "The save keeps it (the morning after is saved with it).");
        var old = new NightLedger();
        old.Restore(new NightSaveData { coldWho = "", coldNight = 4, coldWhere = "stairs" });
        Check(!old.ColdFor("grace", 5) && old.ColdNight == 0 && old.ColdWhere == "", "A record with nobody named is nobody cold.");
        // Her words: the line that says why (the brief's own: "You were in my kitchen, Ace."), then what she came in for.
        Check(NightThings.Cold.Why(NightThings.Cold.Kitchen) == "You were in my kitchen, Ace.", "The line that says why: \"" + NightThings.Cold.Why(NightThings.Cold.Kitchen) + "\".");
        foreach (string room in NightThings.Cold.Rooms())
        {
            string intake = NightThings.Cold.Intake(room, NightThings.Cold.DrinkRequest);
            string[] lines = intake.Split('\n');
            Check(lines.Length == 2 && lines[0] == NightThings.Cold.Why(room) && lines[0].Length <= 90 && lines[1].Length <= 90,
                $"Her cold request for '{room}': the why, then the order, each a line (\"{intake.Replace("\n", " / ")}\").");
        }
        Check(NightThings.Cold.Tip > 0f && NightThings.Cold.Tip < 1f, $"A smaller tip ({NightThings.Cold.Tip:0%} of it), never a fine.");
        Check(NightThings.Cold.Accepted.Length > 0 && WordBudget.Words(NightThings.Cold.Accepted) <= 2, "Taking her order gets a word, not her news.");
        return count;
    }

    // ---------- the scare on the way out (Round 4, 7 Nov 2026; his a7, n7 a) ----------
    static int TheScareOnTheWayOut()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }
        Check(NightScare.Teaching(0) && !NightScare.Teaching(1), "The first scare teaches (\"Hold still.\"); later ones don't.");
        Check(NightScare.DelayFor(0, new System.Random(1)) == NightScare.FirstDelay && NightScare.FirstDelay <= 2f,
            "The first comes soon after the take, so a first-time player meets it inside.");
        var rolls = new List<float>();
        var random = new System.Random(5);
        for (int i = 0; i < 200; i++) rolls.Add(NightScare.DelayFor(3, random));
        rolls.Sort();
        Check(rolls[0] >= NightScare.LaterFrom && rolls[199] <= NightScare.LaterTo && rolls[199] - rolls[0] > 4f,
            $"Later nights, a random moment after the take ({rolls[0]:0.0}-{rolls[199]:0.0} s).");
        Check(NightScare.LightOffAfter >= NightScare.LightOffFrom && NightScare.LightOffAfter <= NightScare.LightOffBy
              && NightScare.LightOffFrom == 8f && NightScare.LightOffBy == 12f, "The landing light goes off 8-12 s after the creak (the brief's window).");
        Check(NightScare.ListenFor(5f, 2.3f) > NightScare.ListenAtLeast && Math.Abs(5f + NightScare.ListenFor(5f, 2.3f) + 2.3f - NightScare.LightOffAfter) < 1e-4f,
            "She listens long enough that the light goes off on time once she's walked back up...");
        Check(NightScare.ListenFor(11f, 2.3f) == NightScare.ListenAtLeast, "...and a moment at least, however long her walk took.");
        Check(NightScare.CanPlay(true, true, true, true) && !NightScare.CanPlay(true, false, true, true) && !NightScare.CanPlay(true, true, false, true)
              && !NightScare.CanPlay(false, true, true, true) && !NightScare.CanPlay(true, true, true, false),
            "It plays only with her home, in bed and calm, and Ace still inside her house.");
        Check(NightScare.HoldStill == "Hold still." && WordBudget.Words(NightScare.HoldStill) <= WordBudget.DayNowLine, "The first one's Now line: \"Hold still.\"");
        var ledger = new NightLedger();
        ledger.Scared();
        var back = new NightLedger();
        back.Restore(ledger.Snapshot());
        Check(ledger.Scares == 1 && back.Scares == 1, "The record counts the scares (the next is no longer the teaching one).");
        // The green grows once (the first morning meter after Nerve), and the save remembers it.
        var grown = new NightLedger();
        Check(!grown.NerveGrown, "Nerve's green hasn't grown on a meter yet.");
        grown.SawNerveGrow();
        grown.SawNerveGrow();
        var grownBack = new NightLedger();
        grownBack.Restore(grown.Snapshot());
        Check(grown.NerveGrown && grownBack.NerveGrown && !new NightLedger().NerveGrown, "Once grown, it stays grown (saved): the ticks say it after that.");
        return count;
    }

    // ---------- who knows about Grace (Round 4, 7 Nov 2026; his n9 a) ----------
    static int WhoKnowsAboutGrace()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }
        NotebookEntries.Gossip cups = NotebookEntries.GossipFor(NotebookEntries.GossipGraceCups);
        // Round 6 (8 Nov 2026): Walter says it himself, seated; the line no longer opens with his name (the pin over him says who) and
        // the fact still names him for the notebook.
        Check(cups != null && !cups.retired && cups.by == NotebookEntries.GraceNeighbourId && !cups.line.StartsWith(NotebookEntries.GraceNeighbourName, StringComparison.Ordinal)
              && cups.fact.StartsWith(NotebookEntries.GraceNeighbourName, StringComparison.Ordinal),
            $"Where her good cups are comes from her neighbour, said as himself with no introduction; the fact names him (\"{cups?.line}\" / \"{cups?.fact}\").");
        Check(cups.fact.IndexOf("cupboard", StringComparison.OrdinalIgnoreCase) >= 0 && cups.fact.IndexOf("top shelf", StringComparison.OrdinalIgnoreCase) >= 0
              && WordBudget.Words(cups.line) <= NotebookEntries.GossipLineWords && WordBudget.Words(cups.fact) <= NotebookEntries.GossipFactWords,
            $"...the kitchen cupboard, top shelf, within the budgets (\"{cups.fact}\").");
        foreach (NotebookEntries.Gossip g in NotebookEntries.GossipTable)
            if (g.by.Length == 0) Check(g.retired, $"{g.id}: a stranger's word about the night's people is retired (\"{g.line}\").");
        // Round 6: only a line somebody says (a "by", not retired) is ever dealt, and that to the one person who'd know (GuestGossip).
        int dealt = 0;
        foreach (NotebookEntries.Gossip g in NotebookEntries.GossipTable) if (NotebookEntries.IsDealt(g)) dealt++;
        Check(dealt == 1 && NotebookEntries.IsDealt(cups),
            "Of the table's four lines only her neighbour's is dealt (a line with no \"by\" never is; a retired line deals nothing in its place).");
        Regulars.Regular walter = Regulars.ById(NotebookEntries.GraceNeighbourId);
        Check(walter != null && walter.visits && walter.name == NotebookEntries.GraceNeighbourName,
            "Walter is on the regulars' list under the clue's id, and visits (Round 6: his Day 2 visit, NeighbourSteps).");
        var names = new[] { "grace", "officer", "the man", "bins", "cups", "bed", "film", NotebookEntries.GraceNeighbourName.ToLowerInvariant() };
        var talkIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (NotebookEntries.Talk t in NotebookEntries.SmallTalk)
        {
            Check(t.id.StartsWith("talk.", StringComparison.Ordinal) && talkIds.Add(t.id) && NotebookEntries.GossipFor(t.id) == null && NotebookEntries.SmallTalkFor(t.id) == t,
                $"{t.id}: small talk, its own id, never a gossip's.");
            Check(WordBudget.Words(t.line) > 0 && WordBudget.Words(t.line) <= NotebookEntries.GossipLineWords, $"{t.id}: within the bubble's budget (\"{t.line}\").");
            string lower = t.line.ToLowerInvariant();
            foreach (string name in names) Check(lower.IndexOf(name, StringComparison.Ordinal) < 0, $"{t.id}: about the guest themselves, never \"{name}\" (\"{t.line}\").");
        }
        Check(NotebookEntries.SmallTalkOn(2, 0) != null && NotebookEntries.SmallTalkOn(3, 0) != NotebookEntries.SmallTalkOn(3, 1),
            "Each retired slot gets small talk, two different on one day.");
        // 16 Nov 2026: her bedtime in her own words is her plan's (she tells it on Day 2: the night after it is a usual one).
        NotebookFactData evening = NotebookEntries.GraceEvening("Grace");
        string bedtime = LodgerStory.Bedtime(2);
        Check(evening.id == NotebookEntries.GraceEveningId && evening.who == NotebookEntries.GraceId && evening.source == Notebook.Sources.Told
              && evening.sure == Notebook.Sureness.Sure && evening.text.Contains("about " + bedtime + ".") && WordBudget.Words(evening.text) <= WordBudget.Page,
            $"Her evening is hers to tell: told, sure, her bedtime as her plan has it, {bedtime} (\"{evening.text}\").");
        Check(NotebookEntries.Twin(NotebookEntries.GossipGraceFilm) == NotebookEntries.GraceEveningId,
            "A notebook that heard her bedtime from a stranger before shows it once beside her own word.");
        string his = NightThings.CupsOfGrace.notebookMention;
        Check(his.Contains("by " + LodgerStory.AsleepBy + ",") && his.IndexOf("worktop", StringComparison.OrdinalIgnoreCase) < 0 && WordBudget.Words(his) <= WordBudget.Note,
            $"His word on the cups is when she sleeps, not where (\"{his}\").");
        // His word on when she's asleep (LodgerStory.AsleepBy, as he'd say it) against her night as she walks it in her new house:
        // never before her lamp goes off (GraceNight.Walk), never more than a quarter of an hour after it.
        float lampOff = -1f;
        GraceNight.Walked[] walked = GraceNight.Walk(GraceNight.Usual);
        foreach (GraceNight.Walked w in walked) if (w.act == GraceNight.Act.Sleep) { lampOff = w.done; break; }
        float asleepBy = HourOf(LodgerStory.AsleepBy);
        Check(lampOff > 0f && asleepBy >= lampOff - 1e-4f && asleepBy - lampOff <= .25f + 1e-4f,
            $"His \"asleep by {LodgerStory.AsleepBy}\" is her lamp off ({GraceNight.Clock(lampOff)}) or within the quarter hour after it.");
        string page = "";
        foreach (NotebookFactData p in LodgerStory.Pages(null)) if (p.id == "lodger.page.grace") page = p.text;
        Check(page.EndsWith("Asleep by " + LodgerStory.AsleepBy + ".", StringComparison.Ordinal) && WordBudget.Words(StreetNames.Resolve(page)) <= WordBudget.Page,
            $"His page on her house says when she's asleep in his word (\"{page}\").");
        // The words saved notebooks still hold (her old house's hours: a notebook keeps the words it wrote) keep their short forms,
        // and every short form keeps to the page's line (NoteSubjects.LineWords).
        int older = 0;
        foreach (KeyValuePair<string, string> gist in NoteSubjects.OlderGists)
        {
            older++;
            Check(NoteSubjects.Gist(gist.Key) == gist.Value && WordBudget.Words(StreetNames.Resolve(gist.Value)) <= NoteSubjects.LineWords,
                $"A saved notebook's \"{gist.Key}\" still reads as \"{gist.Value}\" ({NoteSubjects.LineWords} words at most).");
        }
        Check(older == 3, $"Her old house's three timed facts keep their short forms ({older}).");
        foreach (string fact in new[] { his, evening.text, page })
        {
            string gist = NoteSubjects.Gist(fact);
            Check(gist != null && WordBudget.Words(StreetNames.Resolve(gist)) <= NoteSubjects.LineWords && gist.Contains(fact.Contains(bedtime) ? bedtime : LodgerStory.AsleepBy),
                $"\"{fact}\" has a short form of {NoteSubjects.LineWords} words at most, with its hour (\"{gist}\").");
        }
        Check(NotebookEntries.GraceNeighbourHome.StartsWith("14 ", StringComparison.Ordinal), "Walter lives next door to her (14 West Street).");
        // 7 Nov 2026 (Builder N): the cups' name is plural, a sleeve of them isn't, Barnaby isn't.
        NightThing sleeve = NightThings.CupsOfGrace, barnaby = NightThings.GnomeOfGrace;
        Check(sleeve.Is(sleeve.name) == "are" && sleeve.Is(sleeve.unknownName) == "is" && barnaby.Is(barnaby.name) == "is" && barnaby.Is(barnaby.unknownName) == "is",
            "\"The reunion cups are\", \"a sleeve of cups is\", \"Barnaby is\".");
        return count;
    }

    // A night's "h:mm" as the night's clock reads it (11 PM to 4 AM): "11:50" 23.833, "12:50" 24.833, "1:30" 25.5.
    static float HourOf(string clock)
    {
        int colon = clock.IndexOf(':');
        if (colon <= 0 || !int.TryParse(clock.Substring(0, colon), out int h) || !int.TryParse(clock.Substring(colon + 1), out int m)) return -1f;
        return (h == 11 ? 23f : h == 12 ? 24f : 24f + h) + m / 60f;
    }

    // ---------- caught (break-ins chunk C, 6 Oct 2026: the placeholder until getting caught has its own chunk) ----------
    static int CaughtPutsItBack()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }

        var ledger = new NightLedger();
        int changes = 0;
        ledger.Take(NightThings.GraceGnome, "grace", 1);
        ledger.Faced(ledger.Unfaced("grace", 2), false, 2);
        ledger.Take(NightThings.GraceCups, "grace", 2);
        ledger.Changed += () => changes++;
        Check(ledger.PutBack(1).Count == 0 && changes == 0, "Caught on a night Ace took nothing: nothing goes back, and the shelf isn't told.");
        List<string> back = ledger.PutBack(2);
        Check(back.Count == 1 && back[0] == NightThings.GraceCups && !ledger.HasTrophy(NightThings.GraceCups) && changes == 1,
            "Caught: what Ace took that night goes back (off the shelf), and the shelf and the street hear once.");
        Check(ledger.HasTrophy(NightThings.GraceGnome) && ledger.Deeds.Count == 1 && ledger.Deeds[0].thing == NightThings.GraceGnome,
            "What Ace took on an earlier night stays (and its morning is already done).");
        Check(ledger.Unfaced("grace", 3) == null && ledger.OwnersDue(3).Count == 0, "Nobody comes in about the things put back.");
        Check(ledger.Take(NightThings.GraceCups, "grace", 3), "What went back can be taken again another night.");

        var given = new NightLedger();
        given.Meet(1);
        given.Take(NightThings.GraceGnome, "grace", 1);
        Check(given.Give(NightThings.GraceGnome), "(Ace gives him the gnome.)");
        given.Take(NightThings.GraceCups, "grace", 1);
        List<string> givenBack = given.PutBack(1);
        Check(givenBack.Count == 1 && givenBack[0] == NightThings.GraceCups && given.HasTrophy(NightThings.GraceGnome) && given.HasGiven(NightThings.GraceGnome),
            "What Ace already gave the man that night stays his; only what's still Ace's goes back.");

        var book = new Notebook();
        NotebookFactData taken = NightThings.Taken(NightThings.CupsOfGrace, "Grace");
        book.Learn(taken, 2);
        Check(book.Forget(taken.id) && !book.Knows(taken.id) && book.Count == 0 && !book.Forget(taken.id),
            "The notebook forgets that Ace took them (once).");
        Check(book.Learn(taken, 3) && book.Find(taken.id).day == 3, "Taken again later, it's written again, on that day.");
        return count;
    }

    // ---------- the man at the bins (6 Oct 2026) ----------
    static int TheManAtTheBins()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }

        var ledger = new NightLedger();
        int changes = 0;
        ledger.Changed += () => changes++;
        Check(!ledger.MetHim && ledger.Warmth == 0 && ledger.Lessons.Count == 0 && ledger.Given.Count == 0, "Nobody has met him yet.");
        Check(LodgerStory.Errand(ledger) == "", "No errand before the deal.");
        Check(ledger.Meet() && !ledger.Meet() && ledger.MetHim && changes == 1, "The deal is made once.");
        Check(LodgerStory.Errand(ledger) == NightThings.GraceGnome, "After the deal his errand is Grace's gnome.");

        // Warmth: nudged by Ace's replies, kept within the limits, never shown.
        Check(ledger.Warm(1) == 1 && ledger.Warm(-2) == -1, "A reply nudges his warmth up or down.");
        for (int i = 0; i < 20; i++) ledger.Warm(1);
        Check(ledger.Warmth == NightSaveData.MaxWarmth, "Warmth stops at the top.");
        for (int i = 0; i < 40; i++) ledger.Warm(-1);
        Check(ledger.Warmth == -NightSaveData.MaxWarmth, "And at the bottom.");
        int before = changes;
        ledger.Warm(-1);
        Check(changes == before, "A nudge that changes nothing tells nobody.");

        // Giving him something: only what Ace has taken, once; it leaves Ace's shelf for his corner.
        Check(!ledger.Give(NightThings.GraceGnome), "Ace can't give him what Ace hasn't taken.");
        ledger.Take(NightThings.GraceGnome, "grace", 1);
        Check(ledger.OnShelf(NightThings.GraceGnome), "Taken and not given: it's on Ace's shelf.");
        Check(ledger.Give(NightThings.GraceGnome) && !ledger.Give(NightThings.GraceGnome), "Given once.");
        Check(ledger.HasGiven(NightThings.GraceGnome) && !ledger.OnShelf(NightThings.GraceGnome) && ledger.HasTrophy(NightThings.GraceGnome),
            "Given: in his corner, not on Ace's shelf, and still Ace's deed.");
        Check(ledger.Unfaced("grace", 2) != null, "Grace still comes in the next morning: it was Ace who took it.");
        Check(LodgerStory.Errand(ledger) == "", "The errand is done once he has it.");

        // Lessons.
        Check(ledger.Learn(LodgerStory.Nerve) && !ledger.Learn(LodgerStory.Nerve) && ledger.Knows(LodgerStory.Nerve), "A lesson is learned once.");
        Check(!ledger.Learn("") && !ledger.Learn(null), "Nothing without an id is learned.");
        Check(LodgerStory.LessonFor(NightThings.GraceGnome) == LodgerStory.Nerve && LodgerStory.FindLesson(LodgerStory.Nerve) != null,
            "Bringing the gnome back teaches Nerve.");
        Check(LodgerStory.Green(.22f, false) == .22f && Math.Abs(LodgerStory.Green(.22f, true) - .22f * LodgerStory.NerveWidens) < 1e-5f,
            "Nerve widens the straight face's green.");
        Check(LodgerStory.Green(.5f, true) <= .6f && LodgerStory.Near(.15f, true) <= .2f, "Never so wide the meter is pointless.");
        // 7 Nov 2026: Nerve widens the green only; the yellow either side stays the thin nervous edge it is.
        Check(LodgerStory.Near(.02f, true) == .02f && LodgerStory.Near(.02f, false) == .02f, "Nerve leaves the yellow as it is.");
        NightThing barnaby = NightThings.GnomeOfGrace;
        var steady = new StraightFaceMeter(1f, LodgerStory.Green(barnaby.green, true), LodgerStory.Near(barnaby.near, true), 6f, .5f);
        var shaky = new StraightFaceMeter(1f, barnaby.green, barnaby.near, 6f, .5f);
        float edge = .5f + barnaby.green * .5f + barnaby.near + .01f;   // just outside the plain meter's "near enough"
        Check(steady.InGreen(edge) && !shaky.InGreen(edge), "With Nerve, a stop just outside the old yellow still holds.");
        Check(steady.BandAt(.5f + barnaby.green * .5f + .005f) == StraightFaceMeter.Band.Green && shaky.BandAt(.5f + barnaby.green * .5f + .005f) == StraightFaceMeter.Band.Near,
            "...and just outside the old green is green now, where it was yellow: the green the player sees grows.");

        // Round trip through the record.
        var back = new NightLedger();
        back.Restore(ledger.Snapshot());
        Check(back.MetHim && back.Warmth == ledger.Warmth && back.Knows(LodgerStory.Nerve) && back.HasGiven(NightThings.GraceGnome),
            "The record keeps all of it.");
        var odd = new NightSaveData { metHim = true, warmth = 99, lessons = new[] { "nerve", "", "nerve" }, given = new[] { NightThings.GraceGnome } };
        var oddBack = new NightLedger();
        oddBack.Restore(odd);
        Check(oddBack.Warmth == NightSaveData.MaxWarmth && oddBack.Lessons.Count == 1 && !oddBack.HasGiven(NightThings.GraceGnome),
            "A restored record is tidied: warmth in its limits, lessons once, nothing given that was never taken.");

        // His pages: the notebook's first pages, in his hand.
        var pages = new List<NotebookFactData>(LodgerStory.Pages());
        Check(pages.Count >= 3, "He hands over a few pages.");
        var pageIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (NotebookFactData page in pages)
            Check(page.source == Notebook.Sources.Inherited && page.who == LodgerStory.PagesWho && page.sure == Notebook.Sureness.Sure
                  && !string.IsNullOrWhiteSpace(page.text) && pageIds.Add(page.id), "Each page is his (inherited), sure, and unique.");
        NotebookFactData thursdays = LodgerStory.PageFor(NightThings.GraceGnome);
        Check(thursdays != null && thursdays.source == Notebook.Sources.Inherited && !pageIds.Contains(thursdays.id),
            "The gnome pays a page of its own, not one of the first.");
        return count;
    }

    // ---------- his favours (session 3) ----------
    static int TheFavours()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }
        bool Everything(string id) => true;

        // The list: in order, each once; what a return needs is all there.
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (LodgerStory.Favour f in LodgerStory.Favours)
        {
            Check(!string.IsNullOrEmpty(f.id) && ids.Add(f.id) && LodgerStory.FindFavour(f.id) == f, $"Favour '{f.id}' is listed once and found.");
            Check(!string.IsNullOrEmpty(f.remind) && !string.IsNullOrEmpty(f.hint) && !string.IsNullOrWhiteSpace(f.note) && !string.IsNullOrEmpty(f.corner),
                $"Favour '{f.id}': the ask again, the night's note, his note on the counter and his corner are all named.");
            if (string.IsNullOrEmpty(f.returnScene)) continue;
            Check(!string.IsNullOrEmpty(f.takes) && !string.IsNullOrEmpty(f.sets) && !string.IsNullOrEmpty(f.lesson) && !string.IsNullOrEmpty(f.page),
                $"Favour '{f.id}': its return names the lines things happen on.");
            Check(LodgerStory.FindLesson(f.teaches) != null && LodgerStory.LessonFor(f.id) == f.teaches, $"Favour '{f.id}' teaches a lesson he knows.");
            NotebookFactData page = LodgerStory.PageFor(f.id);
            Check(page != null && page.source == Notebook.Sources.Inherited && page.who == LodgerStory.PagesWho && page.kind == Notebook.Kinds.Secret,
                $"Favour '{f.id}' pays a page: a secret, in his hand.");
            Check(NightThings.Find(f.id) != null, $"Favour '{f.id}' is a thing Ace can take at night.");
        }
        Check(LodgerStory.Favours[0].id == LodgerStory.FirstErrand && string.IsNullOrEmpty(LodgerStory.Favours[0].ask),
            "The first favour is the gnome, asked in the deal (no ask of its own).");
        Check(LodgerStory.NextFavour("", null) == NightThings.GraceGnome && LodgerStory.NextFavour(NightThings.GraceGnome, null) == NightThings.GraceCups
              && LodgerStory.NextFavour(NightThings.GraceCups, null) == LodgerStory.Cones && LodgerStory.NextFavour(LodgerStory.Cones, null) == "",
            "The favours come in order: the gnome, the cups, the cones, then none.");
        Check(LodgerStory.NextFavour("", id => id == NightThings.GraceGnome) == NightThings.GraceCups, "A favour done with is passed over.");
        Check(LodgerStory.NightOff(4) && LodgerStory.NightOff(7) && !LodgerStory.NightOff(2) && !LodgerStory.NightOff(3), "Nights 4 and 7 are off.");

        // The deal asks for the gnome; a night that ends without it is a skip.
        var ledger = new NightLedger();
        Check(ledger.Favour == "" && ledger.Errand == "" && !ledger.Ask(1), "Before the deal, no favour, nothing to ask.");
        ledger.Meet(1);
        Check(ledger.Favour == NightThings.GraceGnome && ledger.AskedOn == 1 && ledger.LastAsked == 1 && ledger.Errand == NightThings.GraceGnome,
            "The deal on Night 1 asks for the gnome.");
        ledger.CameHome(1);
        Check(ledger.Skips == 1 && ledger.VisitDay == 2 && ledger.VisitDue(2) && !ledger.VisitDue(3) && ledger.NoteDay == 0,
            "Night 1 ends without the gnome: a skip, and he sits in the café on Day 2.");
        Check(LodgerStory.WhatTonight(ledger, 2, Everything) == LodgerStory.Tonight.AskAgain, "On Night 2 he asks again, colder.");
        Check(ledger.Ask(2) && ledger.AskedOn == 1 && ledger.LastAsked == 2, "Asking again keeps the night he first asked.");
        ledger.Take(NightThings.GraceGnome, GraceCameraEpisode.ProfileId, 2);
        Check(ledger.Give(NightThings.GraceGnome) && ledger.Favour == NightThings.GraceCups && ledger.AskedOn == 0 && ledger.Skips == 0 && ledger.Errand == "",
            "Given: the cups come up, not asked yet, and the skips start again.");
        ledger.CameHome(2);
        Check(ledger.Skips == 0 && !ledger.VisitDue(3), "A night that ends with his favour given is no skip.");

        // The cups: the ask (warm: he says why), then stalling. Every skip costs the day after, by skips in a row (playtest 3):
        // his table (any), his mess (from the second), the planted review, the officer's word and his note (the third, once).
        // The favour stays his ask until it's given; nothing is dropped.
        Check(LodgerStory.WhatTonight(ledger, 3, Everything) == LodgerStory.Tonight.Ask, "Night 3 asks for the cups.");
        LodgerStory.Favour cups = LodgerStory.FindFavour(NightThings.GraceCups);
        Check(LodgerStory.AskScene(cups, 0) == cups.ask && LodgerStory.AskScene(cups, LodgerStory.WarmFrom) == cups.askWarm
              && LodgerStory.AskScene(LodgerStory.Favours[0], 5) == "", "Warm, he asks in his warm words; the gnome has no ask of its own.");
        ledger.Ask(3);
        Check(ledger.Errand == NightThings.GraceCups && ledger.AskedOn == 3, "Asked: the cups are Ace's errand.");
        ledger.CameHome(3);
        Check(ledger.Skips == 1 && ledger.VisitDay == 4 && ledger.VisitDue(4) && !ledger.MessDue(4) && !ledger.WordDue(4) && !ledger.NoteDue(4),
            "Skipped once: his table on Day 4, nothing more.");
        Check(LodgerStory.WhatTonight(ledger, 4, Everything) == LodgerStory.Tonight.Off, "Night 4 is off.");
        ledger.CameHome(4);
        Check(ledger.Skips == 1 && ledger.VisitDay == 4 && !ledger.VisitDue(5), "A night off is never a skip, and costs nothing the next day.");
        Check(LodgerStory.WhatTonight(ledger, 5, Everything) == LodgerStory.Tonight.AskAgain, "Night 5 asks again.");
        ledger.Ask(5);
        ledger.CameHome(5);
        Check(ledger.Skips == 2 && ledger.VisitDue(6) && ledger.MessDue(6) && !ledger.WordDue(6) && !ledger.NoteDue(6),
            "Skipped twice: his table and his mess on Day 6.");
        Check(ledger.Favour == NightThings.GraceCups && ledger.Errand == NightThings.GraceCups, "The favour stays his ask.");
        ledger.Ask(6);
        ledger.CameHome(6);
        Check(ledger.Skips == 3 && ledger.VisitDue(7) && ledger.MessDue(7) && ledger.WordDue(7) && ledger.NoteDue(7) && ledger.NoteFavour == NightThings.GraceCups,
            "The third skip in a row: his table, his mess, his word to the officer and his note on the counter on Day 7.");
        Check(ledger.Favour == NightThings.GraceCups && ledger.Dropped.Count == 0 && ledger.Errand == NightThings.GraceCups,
            "Nothing is dropped: the cups are still what he wants.");
        Check(ledger.WordQuestion(7) == OfficerStory.WordQuestionId(NightThings.GraceCups) && ledger.WordQuestion(6) == "",
            "The officer's word that day is about the cups, and only that day.");
        ledger.Ask(7);
        ledger.CameHome(7);
        Check(ledger.Skips == 4 && ledger.VisitDue(8) && ledger.MessDue(8) && !ledger.WordDue(8) && !ledger.NoteDue(8),
            "A fourth skip: his table and his mess again; the review and the word were once.");
        ledger.Take(NightThings.GraceCups, GraceCameraEpisode.ProfileId, 8);
        Check(ledger.Give(NightThings.GraceCups) && ledger.Favour == LodgerStory.Cones && ledger.Skips == 0 && ledger.AskedOn == 0 && ledger.Errand == "",
            "Given at last: the cones come up, not asked yet, and the skips are gone.");
        ledger.CameHome(8);
        Check(!ledger.VisitDue(9) && !ledger.MessDue(9) && !ledger.WordDue(9) && !ledger.NoteDue(9), "The costs stop the morning after the favour is done.");
        Check(LodgerStory.WhatTonight(ledger, 9, id => id != LodgerStory.Cones) == LodgerStory.Tonight.Wait
              && LodgerStory.WhatTonight(ledger, 9, Everything) == LodgerStory.Tonight.Ask,
            "A favour not in the game yet (the cones): nothing tonight; once it is, he asks.");
        NotebookFactData note = LodgerStory.NotePage(NightThings.GraceCups);
        Check(note != null && note.source == Notebook.Sources.Inherited && note.who == LodgerStory.PagesWho && note.text == cups.note,
            "His note on the counter goes in the notebook as one of his pages.");
        var none = new NightLedger();
        none.Restore(new NightSaveData { metHim = true, trophies = new[] { NightThings.GraceGnome, NightThings.GraceCups },
            given = new[] { NightThings.GraceGnome, NightThings.GraceCups }, dropped = new[] { LodgerStory.Cones } });
        Check(none.Favour == "" && LodgerStory.WhatTonight(none, 9, Everything) == LodgerStory.Tonight.Wait && none.Errand == "",
            "Every favour done with (a save that dropped the cones, from before 6 Oct): nothing to ask.");
        // The costs' words and dials.
        Check(LodgerStory.MessFromSkips == 2 && LodgerStory.WordAtSkips == 3 && LodgerStory.MessFromSkips < LodgerStory.WordAtSkips
              && LodgerStory.WordAtSkips < LodgerStory.SkipsCap, "His mess from the second skip, his word at the third, within the cap.");
        Check(LodgerStory.VisitFrom < .1f && LodgerStory.VisitUntil > LodgerStory.VisitFrom && LodgerStory.VisitUntil <= .5f,
            "He takes his table from opening until about the middle of the day.");
        Check(!string.IsNullOrWhiteSpace(LodgerStory.PlantedReview) && !string.IsNullOrWhiteSpace(LodgerStory.PlantedName)
              && !WordBudget.Over(LodgerStory.PlantedReview, WordBudget.Note) && !WordBudget.Over(LodgerStory.MessNote, WordBudget.Note),
            "The planted review and the mess note are written, within the budget.");
        // The mornings name him (playtest 3: a cost nobody can tie to the skip teaches nothing).
        Check(!WordBudget.Over(LodgerStory.TableNote, WordBudget.Note) && LodgerStory.TableNote.Contains("man at the bins")
              && LodgerStory.MessNote.Contains("man at the bins") && LodgerStory.TableNote != LodgerStory.MessNote,
            $"The table note and the mess note say whose they are, within the budget ({WordBudget.Report(LodgerStory.TableNote, WordBudget.Note)}).");

        // Saves: a save from before the favours picks up where it was; nonsense is tidied.
        var before = new NightLedger();
        before.Restore(new NightSaveData { metHim = true });
        Check(before.Favour == NightThings.GraceGnome && before.AskedOn == 1 && before.Errand == NightThings.GraceGnome,
            "Met before the favours existed, gnome not given: the gnome is still his errand (the deal asked).");
        var after = new NightLedger();
        after.Restore(new NightSaveData { metHim = true, trophies = new[] { NightThings.GraceGnome }, given = new[] { NightThings.GraceGnome } });
        Check(after.Favour == NightThings.GraceCups && after.AskedOn == 0 && after.Errand == "", "Met and the gnome given: the cups come up next.");
        var stranger = new NightLedger();
        stranger.Restore(new NightSaveData { metHim = false, favour = NightThings.GraceCups, askedOn = 2, skips = 1 });
        Check(stranger.Favour == "" && stranger.AskedOn == 0 && stranger.Skips == 0, "Not met: no favour, whatever the save says.");
        var odd = new NightLedger();
        odd.Restore(new NightSaveData { metHim = true, favour = "nonsense", skips = 99, askedOn = -4, visitDay = -1,
            dropped = new[] { "", null, "x", "x" }, questions = new[] { null, new QuestionData { id = "q" }, new QuestionData { id = "q" }, new QuestionData() } });
        Check(odd.Favour == NightThings.GraceGnome && odd.Skips == 0 && odd.VisitDay == 0 && odd.Dropped.Count == 1 && odd.Questions.Count == 1,
            "A damaged save's favour, skips, days, drops and questions are tidied.");
        var many = new NightLedger();
        many.Restore(new NightSaveData { metHim = true, favour = NightThings.GraceGnome, askedOn = 1, skips = 40, messDay = 9, wordDay = 9, noteDay = 9 });
        Check(many.Skips == LodgerStory.SkipsCap && many.MessDue(9) && many.WordDue(9) && many.NoteDue(9), "Skips are tidied to the cap; the cost days are kept.");
        var stalled = new NightLedger();
        stalled.Restore(NightRuleChecks.Stalled().Snapshot());
        Check(NightRuleChecks.SameFavours(NightRuleChecks.Stalled(), stalled) && stalled.Skips == 3 && stalled.MessDue(6) && stalled.WordDue(6),
            "The record keeps the costs' days: his mess and his word due on Day 6 after three skips.");
        var midway = NightRuleChecks.Favoured();
        var copy = new NightLedger();
        copy.Restore(midway.Snapshot());
        Check(NightRuleChecks.SameFavours(midway, copy) && copy.Favour == NightThings.GraceCups && copy.Skips == 1 && copy.VisitDay == 3,
            "The record keeps his favours: the cups asked on Night 2, skipped, a visit on Day 3.");

        // His verdict on the day just ended: the officer's question first, else a straight face.
        var day = new NightLedger();
        day.Take(NightThings.GraceGnome, GraceCameraEpisode.ProfileId, 1);
        Check(LodgerStory.Verdict(day, 2) == "" && LodgerStory.Verdict(null, 2) == "", "Nothing happened: no verdict.");
        day.Faced(day.Unfaced(GraceCameraEpisode.ProfileId, 2), false, 2);
        Check(LodgerStory.Verdict(day, 2) == LodgerStory.VerdictHeld && LodgerStory.Verdict(day, 3) == "", "A straight face held that morning.");
        day.Take(NightThings.GraceCups, GraceCameraEpisode.ProfileId, 2);
        day.Faced(day.Unfaced(GraceCameraEpisode.ProfileId, 3), true, 3);
        Check(LodgerStory.Verdict(day, 3) == LodgerStory.VerdictCracked, "Cracked that morning.");
        day.Questioned("officer.description", OfficerStory.ProfileId, 3, false);
        Check(LodgerStory.Verdict(day, 3) == LodgerStory.VerdictQuiet, "The officer's question comes first: Ace said nothing.");
        var flinch = new NightLedger();
        flinch.Questioned("officer.description", OfficerStory.ProfileId, 3, true);
        Check(LodgerStory.Verdict(flinch, 3) == LodgerStory.VerdictFlinched, "Ace flinched.");

        // His tone in the café, and the night's note.
        Check(LodgerStory.VisitPool(LodgerStory.WarmFrom) == LodgerStory.VisitWarm && LodgerStory.VisitPool(0) == LodgerStory.Visit
              && LodgerStory.VisitPool(LodgerStory.ColdFrom) == LodgerStory.VisitCold, "Warm, plain or cold, by his warmth.");
        Check(LodgerStory.Hint(LodgerStory.Favours[0], "Barnaby").StartsWith("Barnaby:", StringComparison.Ordinal)
              && LodgerStory.Hint(cups, "the reunion cups").StartsWith("The reunion cups:", StringComparison.Ordinal)
              && LodgerStory.Hint(null, "x") == "", "The night's note names the thing as Ace knows it.");
        foreach (LodgerStory.Favour f in LodgerStory.Favours)
        {
            Check(!WordBudget.Over(LodgerStory.Hint(f, "the reunion cups"), WordBudget.Note), $"Favour '{f.id}': its hint keeps to the budget ({WordBudget.Report(LodgerStory.Hint(f, "the reunion cups"), WordBudget.Note)}).");
            Check(!WordBudget.Over(f.note, WordBudget.Note), $"Favour '{f.id}': his note on the counter keeps to the budget.");
            Check(string.IsNullOrEmpty(f.pageText) || !WordBudget.Over(f.pageText, WordBudget.Page), $"Favour '{f.id}': its page keeps to the budget.");
            // Playtest 1 Nov: the Now line as it reads with the longest name Ace knows a thing by ("the reunion cups"), on a usual
            // night and on her Thursday; and her door's words while Ace holds it (GraceHouse), within a note's budget.
            foreach (int night in new[] { 2, 4 })
            {
                string nowLine = LodgerStory.Now(f, "the reunion cups", night);
                Check(!WordBudget.Over(nowLine, WordBudget.NowLine),
                    $"Favour '{f.id}': its Now line keeps to {WordBudget.NowLine} words on Night {night} (\"{nowLine}\": {WordBudget.Report(nowLine, WordBudget.NowLine)}).");
                Check(nowLine.IndexOf('{') < 0, $"Favour '{f.id}': its Now line has no token left (\"{nowLine}\").");
            }
            string doorLine = LodgerStory.Door(f, "the garden gnome");
            Check(doorLine.Length > 0 && !WordBudget.Over(doorLine, WordBudget.Note) && doorLine.IndexOf('{') < 0,
                $"Favour '{f.id}': her door says why with it in hand, within the budget (\"{doorLine}\").");
            foreach (string line in new[] { f.hint, f.now })
                Check(line.IndexOf("Go in once", StringComparison.OrdinalIgnoreCase) < 0, $"Favour '{f.id}': no line reads as a rule (\"{line}\").");
        }
        // Playtest 1 Nov (observe-B #7): the cups' line is advice with her real bedtime, read from her plan (GraceNight). (2 Nov 2026,
        // his D10: the cups are asked from Night 2, when the Now line points at the notebook instead: this where-line is shown only
        // where a night still teaches, a scene with no day; the page's where-line says the same, NoteSubjects' errands.)
        string usualNow = LodgerStory.Now(cups, "the reunion cups", 2), thursdayNow = LodgerStory.Now(cups, "the reunion cups", 4);
        string usualBed = GraceNight.Clock(GraceNight.At(GraceNight.Usual, GraceNight.Act.Bed)).Split(' ')[0];
        string thursdayBed = GraceNight.Clock(GraceNight.At(GraceNight.Thursday, GraceNight.Act.Bed)).Split(' ')[0];
        Check(usualNow == "The reunion cups: Grace's kitchen. Safest after her bedtime (" + usualBed + ").",
            $"The cups' Now line is advice with her bedtime on a usual night (\"{usualNow}\").");
        Check(thursdayNow.Contains("(" + thursdayBed + ")") && usualBed != thursdayBed && LodgerStory.Now(cups, "the reunion cups") == usualNow,
            $"...her Thursday's bedtime on a Thursday night (\"{thursdayNow}\"); with no night given, her usual one.");
        Check(LodgerStory.Door(cups, "the reunion cups") == "Hands full: the cups go to the man first."
              && LodgerStory.Door(LodgerStory.Favours[0], "Barnaby") == "Hands full: Barnaby goes to the man first.",
            "Her door says why with the cups, or Barnaby, in hand.");
        // 2 Nov 2026 (Round 2, his D10: "After Night 1 the addresses live only in the notebook; the Now line points at it"; N067):
        // Night 1 teaches where (the gnome's line and note name her house); from Night 2 the Now line names the errand and points
        // at the notebook, and the note after his ask says Ace wrote down where. Neither names a house, a street, a room or an hour:
        // those are on the notebook's page (the editor's TheNotebookHoldsWhere checks the page holds them).
        Check(!LodgerStory.WhereInNotebook(0) && !LodgerStory.WhereInNotebook(1) && LodgerStory.WhereInNotebook(2) && LodgerStory.WhereInNotebook(7),
            "Night 1 still teaches where things are; from Night 2 where they are lives in the notebook.");
        Check(LodgerStory.SeeNotes(cups) == "Grace's cups: see notes", $"The cups' Now line from Night 2 is the plan's words: \"{LodgerStory.SeeNotes(cups)}\".");
        foreach (LodgerStory.Favour f in LodgerStory.Favours)
        {
            string see = LodgerStory.SeeNotes(f), noted = LodgerStory.Hint(f, "the reunion cups", 2), taught = LodgerStory.Hint(f, "the reunion cups", 1);
            Check(see.EndsWith(": see notes", StringComparison.Ordinal) && !WordBudget.Over(see, WordBudget.DayNowLine) && see.IndexOf('{') < 0,
                $"Favour '{f.id}': from Night 2 its Now line points at the notebook in six words at most (\"{see}\").");
            Check(noted == "The reunion cups: Ace wrote down where. See notes." && !WordBudget.Over(noted, WordBudget.Note),
                $"Favour '{f.id}': from Night 2 the note after his ask says Ace wrote down where (\"{noted}\").");
            foreach (string line in new[] { see, noted })
                Check(NoWhere(line), $"Favour '{f.id}': \"{line}\" names no house, street, room or hour (the notebook's page does).");
            Check(taught == LodgerStory.Hint(f, "the reunion cups") && LodgerStory.Hint(null, "x", 2) == "",
                $"Favour '{f.id}': on Night 1 its note still says where (\"{taught}\").");
        }
        foreach (LodgerStory.Lesson l in LodgerStory.Lessons)
            Check(!WordBudget.Over(l.learned, WordBudget.Note), $"Lesson '{l.id}': its note keeps to the budget ({WordBudget.Report(l.learned, WordBudget.Note)}).");
        // Round 4 (7 Nov 2026; his N072): the lesson card's one line, for the two lessons he pays today, says what changed, short.
        foreach (string id in new[] { LodgerStory.Nerve, LodgerStory.Feet })
        {
            LodgerStory.Lesson l = LodgerStory.FindLesson(id);
            Check(l != null && l.card.Length > 0 && !WordBudget.Over(l.card, WordBudget.CardLineWords) && l.card.Length <= WordBudget.CardLineChars,
                $"Lesson '{id}': its card's line keeps to a card's {WordBudget.CardLineWords} words and {WordBudget.CardLineChars} characters (\"{l?.card}\").");
        }
        foreach (NotebookFactData page in LodgerStory.Pages())
            Check(!WordBudget.Over(page.text, WordBudget.Page), $"Page '{page.id}' keeps to the budget ({WordBudget.Report(page.text, WordBudget.Page)}).");
        foreach (NightThing thing in NightThings.All)
            foreach (string line in new[] { thing.takenNote, thing.takenNoteUnknown, thing.notebookMention, thing.notebookComplaint, thing.notebookTaken,
                         thing.notebookTakenFor, thing.notebookCracked })
                Check(!WordBudget.Over(line, WordBudget.Note), $"'{thing.id}': \"{line}\" keeps to the budget ({WordBudget.Report(line, WordBudget.Note)}).");

        // His pages are gated to what is in the game: the parking page waits for the cones; the cups' page for her photos.
        int all = 0, live = 0;
        foreach (NotebookFactData page in LodgerStory.Pages()) all++;
        foreach (NotebookFactData page in LodgerStory.Pages(id => id != LodgerStory.Cones)) live++;
        Check(all == 4 && live == 3, "Without the cones, three of his four pages come with the notebook.");
        Check(LodgerStory.PageFor(NightThings.GraceGnome, id => false) != null, "The gnome's page (her Thursdays) is paid whatever else exists.");
        Check(LodgerStory.PageFor(NightThings.GraceCups, id => id != LodgerStory.GracePhotos) == null && LodgerStory.PageFor(NightThings.GraceCups) != null,
            "The cups' page waits for her photos.");
        Check(LodgerStory.FindLesson(LodgerStory.Feet) != null && cups.teaches == LodgerStory.Feet && LodgerStory.FindLesson(LodgerStory.Doors) != null,
            "The cups pay Soft feet; Doors is still known (for saves that learned it).");
        Check(Math.Abs(LodgerStory.StepReach(4f, true) - 2f) < 1e-4f && Math.Abs(LodgerStory.StepReach(1f, true) - .5f) < 1e-4f
              && Math.Abs(LodgerStory.StepReach(4f, false) - 4f) < 1e-4f, "With Soft feet a step carries half as far.");

        // Grace's cups: hers, written, and a little harder to keep a straight face about than the gnome.
        NightThing gnome = NightThings.GnomeOfGrace, sleeve = NightThings.CupsOfGrace;
        Check(NightThings.Find(NightThings.GraceCups) == sleeve && sleeve.owner == GraceCameraEpisode.ProfileId && NightThings.OwnedBy("grace") == gnome,
            "The cups are Grace's; by day she still talks about her gnome.");
        foreach (string line in new[] { sleeve.name, sleeve.unknownName, sleeve.complaint, sleeve.held, sleeve.cracked, sleeve.takenNote,
                     sleeve.takenNoteUnknown, sleeve.notebookMention, sleeve.notebookComplaint, sleeve.notebookTaken, sleeve.notebookTakenFor,
                     sleeve.notebookCracked })
            Check(!string.IsNullOrWhiteSpace(line), "Every line about the cups is written.");
        foreach (string line in new[] { sleeve.complaint, sleeve.held, sleeve.cracked })
            foreach (string beat in line.Split('\n'))
                Check(beat.Trim().Length > 0 && beat.Length <= 150, $"Each line is short (\"{beat}\").");
        // Playtest 4 (10 Oct 2026, the veteran: "the nerve test is one lenient press"): the cups' morning is harder than the
        // gnome's, as Ace meets them both, with Nerve (the gnome's lesson comes before the cups are ever asked for). The band
        // (the green and its "near enough" either side) is the share of the bar a press at any old moment lands in; the
        // window is how long the needle stays in it on a pass: a hasty press, a reaction after it arrives (about 0.22 s),
        // misses a short window often; a press timed after watching a sweep rarely does.
        // Round 4 (7 Nov 2026): the gnome's 15.5% with Nerve, the cups' 12.2% (110 ms a pass, two thirds of the gnome's 170 ms).
        float Band(float green, float near, bool nerve) => LodgerStory.Holds(green, near, nerve);
        float cupsBand = Band(sleeve.green, sleeve.near, true), gnomeBand = Band(gnome.green, gnome.near, true);
        float cupsWindow = cupsBand * sleeve.sweepSeconds, gnomeWindow = gnomeBand * gnome.sweepSeconds;
        Check(cupsBand <= .13f && cupsBand < gnomeBand && gnomeBand <= .16f,
            $"A press at any old moment holds about {cupsBand:0%} of the time for the cups (with Nerve), {gnomeBand:0%} for the gnome.");
        Check(cupsWindow < .7f * gnomeWindow && cupsWindow >= .09f && cupsWindow <= .13f,
            $"The cups' window ({cupsWindow * 1000f:0} ms a pass, with Nerve) is two thirds of the gnome's ({gnomeWindow * 1000f:0} ms): a hasty " +
            "press often misses it, a watched one rarely.");
        var cupsMeter = new StraightFaceMeter(sleeve.sweepSeconds, sleeve.green, sleeve.near, sleeve.patience, .5f);
        float bare = (cupsMeter.Green + 2f * cupsMeter.Near) * cupsMeter.SweepSeconds;
        Check(bare < (gnome.green + 2f * gnome.near) * gnome.sweepSeconds && bare >= .05f,
            $"Even without Nerve the cups' window ({bare * 1000f:0} ms) is shorter than the gnome's (rarely met without Nerve: the gnome's lesson comes first).");
        Check(sleeve.green < gnome.green && sleeve.sweepSeconds < gnome.sweepSeconds && sleeve.patience >= 3f * sleeve.sweepSeconds,
            "Narrower and quicker than the gnome's, with time for a few sweeps before Ace cracks anyway.");
        return count;
    }

    // 2 Nov 2026 (his D10): a line that leaves where to the notebook names no house, no street, no room, no hour, no number.
    static bool NoWhere(string line)
    {
        if (string.IsNullOrEmpty(line)) return false;
        string lower = line.ToLowerInvariant();
        foreach (char c in line) if (char.IsDigit(c)) return false;
        foreach (string word in new[] { "street", "house", "kitchen", "worktop", "step", "porch", "yellow", "bedtime", "road", "alley",
                     StreetNames.Name(LodgerStory.GraceStreet).ToLowerInvariant() })
            if (lower.Contains(word)) return false;
        return true;
    }

    // ---------- the officer's question (session 3) ----------
    static int TheOfficer()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (OfficerStory.Question q in OfficerStory.Questions)
        {
            Check(!string.IsNullOrEmpty(q.id) && ids.Add(q.id) && OfficerStory.Find(q.id) == q, $"Question '{q.id}' is listed once and found.");
            foreach (string line in new[] { q.question, q.held, q.cracked, q.title, q.heldWord, q.crackedWord, q.notebookAsked, q.notebookCracked })
                Check(!string.IsNullOrWhiteSpace(line), $"Question '{q.id}': every line is written.");
            foreach (string line in new[] { q.question, q.held, q.cracked })
                foreach (string beat in line.Split('\n'))
                    Check(beat.Trim().Length > 0 && beat.Length <= 150, $"Each line is short (\"{beat}\").");
            // Round 4 (7 Nov 2026): the officer's questions come from Day 3 (OfficerStory.Due), most often after the gnome has
            // earned Nerve (Night 1); the fair window is Nerve's, and without it the question is harder than the gnome's complaint.
            float window = LodgerStory.Holds(q.green, q.near, true) * q.sweepSeconds;
            float bareWindow = LodgerStory.Holds(q.green, q.near, false) * q.sweepSeconds;
            Check(window >= .08f && q.green < NightThings.GnomeOfGrace.green, $"Saying nothing is harder than a complaint, but fair ({window * 1000f:0} ms a pass, with Nerve).");
            Check(bareWindow < LodgerStory.Holds(NightThings.GnomeOfGrace.green, NightThings.GnomeOfGrace.near, false) * NightThings.GnomeOfGrace.sweepSeconds,
                $"Without Nerve, harder than the gnome's ({bareWindow * 1000f:0} ms a pass).");
            Check(q.patience >= 3f * q.sweepSeconds, "There's time for a few sweeps.");
        }

        var ledger = new NightLedger();
        Check(OfficerStory.Due(OfficerStory.ProfileId, 3, ledger) == null, "Before Ace has met the man, he has nothing to ask about him.");
        ledger.Meet(1);
        Check(OfficerStory.Due(OfficerStory.ProfileId, 2, ledger) == null, "Not before Day 3.");
        OfficerStory.Question due = OfficerStory.Due(OfficerStory.ProfileId, 3, ledger);
        Check(due != null && due.id == "officer.description" && OfficerStory.Due("grace", 3, ledger) == null && OfficerStory.Due(null, 3, ledger) == null,
            "On Day 3 he asks about the man; nobody else does.");
        Check(ledger.Questioned(due.id, due.asker, 3, false) && !ledger.Questioned(due.id, due.asker, 4, true), "Each question is asked once.");
        Check(OfficerStory.Due(OfficerStory.ProfileId, 5, ledger) == null && ledger.HasAsked(due.id) && ledger.QuestionOn(3).id == due.id
              && ledger.QuestionOn(4) == null && ledger.Suspicion(OfficerStory.ProfileId) == 0, "Asked and kept: nothing more, no suspicion.");
        var flinched = new NightLedger();
        flinched.Meet(1);
        flinched.Questioned(due.id, due.asker, 3, true);
        Check(flinched.Suspicion(OfficerStory.ProfileId) == 1 && flinched.Questions[0].cracked, "A flinch makes him one step more suspicious.");
        Check(!flinched.Questioned("", "officer", 3, true) && !flinched.Questioned(null, "officer", 3, true), "Nothing without an id is asked.");

        // The word (playtest 3): only on the day the man has had one, about that favour, once a favour.
        var word = NightRuleChecks.Stalled();
        Check(word.WordDue(6) && OfficerStory.Due(OfficerStory.ProfileId, 6, word)?.id == OfficerStory.WordQuestionId(NightThings.GraceCups),
            "On the word's day the officer asks about the company Ace keeps.");
        OfficerStory.Question theWord = OfficerStory.Due(OfficerStory.ProfileId, 6, word);
        Check(theWord.afterWord && theWord.green < due.green && OfficerStory.Find(theWord.id) != null && OfficerStory.Find(theWord.id).id == theWord.id,
            "It's harder than his description, and found again by its id.");
        Check(word.Questioned(theWord.id, theWord.asker, 6, false) && OfficerStory.Due(OfficerStory.ProfileId, 6, word) == null,
            "Asked once: nothing more that day (his description was asked on Day 3).");
        Check(OfficerStory.Due(OfficerStory.ProfileId, 7, word) == null, "The next day there's no word to ask about.");
        var noWord = NightRuleChecks.Favoured();
        Check(OfficerStory.Due(OfficerStory.ProfileId, 3, noWord) == null && OfficerStory.Word("") == null && OfficerStory.WordQuestionId("") == "",
            "Without a word due, no word question; nothing without a favour.");
        foreach (OfficerStory.Question q in OfficerStory.Questions)
            foreach (string line in new[] { q.notebookAsked, q.notebookCracked })
                Check(!WordBudget.Over(line, WordBudget.Page), $"Question '{q.id}': its notebook line keeps to the budget ({WordBudget.Report(line, WordBudget.Page)}).");

        NotebookFactData asked = OfficerStory.Asked(due, "Officer"), noticed = OfficerStory.Flinched(due, null);
        Check(asked.id == due.id && asked.who == OfficerStory.ProfileId && asked.name == "Officer" && asked.source == Notebook.Sources.Told
              && asked.text == due.notebookAsked, "What he asked goes in the notebook, as told.");
        Check(noticed.id == due.id + ".flinched" && noticed.name == OfficerStory.DefaultName && noticed.source == Notebook.Sources.Seen
              && noticed.text == due.notebookCracked, "That he noticed goes in as seen.");
        Check(OfficerStory.Asked(null, "x") == null && OfficerStory.Flinched(null, "x") == null, "No question, no fact.");
        return count;
    }
}
