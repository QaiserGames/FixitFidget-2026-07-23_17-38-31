using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;

// ---------------------------------------------------------------------------
// JUICE CHECK: THE FEEDBACK, SHOWN AND PHOTOGRAPHED IN THE CAFÉ (a lab session only: Fixit Fidget > Playtest > Juice -
// Photograph the feedback (lab, Play Mode); 6 Oct 2026, Mansoor's playtest: "it needs to start feeling a lot better in
// terms of juice", and "a lot of people ... react the same way, they just do like a little leaning in the chair")
//
// On the Day 5 lab save, the lab's autopilot keeping the café busy, the view pulled in close, once three people sit in view:
//   1. the badges, every one (nine since the used cup, 7 Oct), over their heads: each pinned over its head, a newer one
//      taking an older one's place;
//   2. a drink served to each of them in turn: how they react (NpcBeats), and how many different reactions the room shows;
//   3. paying: "+$6" and "+$3 tip" over one of them;
//   4. the money in the corner counting up when the till takes $25 (ShopUI), and landing on the till's sum;
//   5. handing over: a cup flies from Ace to one of them and pops into their hands; and (his playtest of 1 Nov 2026, the
//      magenta phone) a real phone with its screen woken, handed over and destroyed at once as the café does: its copy draws
//      every material it has, all the way (none missing, none the phone's own lit one);
//   6. a repair done: the one ending (playtest 4, 10 Oct), dressed as his D9 A asks since Round 4 (7 Nov): a stamp comes down,
//      "Fixed!" over "Perfect", the thwack and then the chime, counted once, no sparkle ring and no plate of words (his N041 "I
//      hate the way that it says 'Fixed, Perfect'"), its ink measured on its paper; a device closed up with faults left gets
//      the stamp's "Done" over its grade instead (not an ending), and a missed step stays a line over the device (19 Oct);
//   7. a lasting badge (the man at the bins' mess on a table, playtest 3): up over a point, still up after a pop would
//      have gone, and gone when it's taken down;
//   8. the forgiving bench (14 Oct; systems-forgiving-bench.md §6): the four repairs of the clumsy-hand lab (Grace's camera
//      clean and swap, the phone's screen, the watch's seized movement) done at the bench by the check's hand, each piece
//      waited for until it has landed: each ends once, face up, "Fixed! · Perfect" (Juice.OnFixed once for each), and the
//      fresh part laid on its pad as the close-up opens pops no "New part" word any more (the pad and the glow say it); and
//      when the close-up closes its words go with it (1 Nov 2026: "Fixed! · Perfect" hung over the café after he stepped back).
//      Round 4: the stamp comes down after the device's wake, once (a beat after the wake when the two come together: Juice.WakeBeat),
//      with no sparkle ring; its owner (a customer in the café is made its owner) turns their head to the bench; with a ticket on
//      the rail since before the repair began the stamp lies on it (judged at least once a run); and the stamp goes with the close-up;
//   9. a drink served (Round 4): a hot drink steams, from above and in first person (its own wisps, found in the photo's
//      pixels: fix round 4, 7 Nov; at a wisp's thickest age, over its whole footprint: 16 Nov), a cold one doesn't; paid for, one pill over the payer (16 Nov: no second "+$X" over the
//      till; the till rings it on its own display), and the payer's own cup steams (a cup handed them when they hold none);
//  10. a lesson learned (Round 4, for E's Nerve): the card, its picture and name, its sting, the meter's green growing, held,
//      its line, gone;
//  11. a device lands on the intake tray (Round 4): a hop as it lands, a ding, settled exactly where it landed;
//  12. the grammar (D9 A, "no two rows alike"): every moment by name, no two alike in shape or sound, this lab's moments counted,
//      and each moment's own sound in the bank (Fixit Fidget › Sound › Juice sounds), never another's file at the same pitch;
//  13. progress shown as it is earned (29 Nov 2026; his words that night: "It still lacks in feeling like a game or something that
//      you can hold and see that you are progressing towards"), from the roof and in first person, on stand-in customers who
//      leave their reviews and pay through the game's own calls (SaveManager.RecordReview, Juice.Money as CustomerBrain calls it):
//      a review's points rise over that customer as a pill, the star and "+2", "+1", "-1" or "-2" (gold for a gain, the sign's
//      plum for a loss), and nothing for a review worth 0; bigger and longer-lived from the roof; nobody behind Ace's back gets
//      one in first person; the pay pill wears that customer's patience ring, filled to what they had left at the hand-over
//      (round 2: a ring with no face, between the money and the tip, clear of the heart over their head, photographed with the
//      heart and a spoken line up as at a real hand-back; no ring with no tip, none for a payer who is no customer); the
//      points wait for the money to go; and (round 3: in this lab's own run a real customer sitting where the stand-in stood
//      left his "+2" that second, and it lay on the pay pill) a review's pill never lies on a pay pill or a badge, a
//      neighbour's or its own person's: the heart, the pay pill and the points pill are three things apart;
// and nothing logs an error the whole time (the table's two trips are the Clear the tables lab's). A photo for each and report.txt go to Logs/Juice/juice-check-<time>/. Nothing is
// saved in the scene; the lab save is the only file written (by the game). The view goes back where it was at the end.
// ---------------------------------------------------------------------------
public sealed class JuiceCheck : MonoBehaviour
{
    public const string PendingKey = "FixitFidget.Juice.Check";

    public string folder;

    readonly StringBuilder report = new StringBuilder();
    readonly List<string> errorLines = new List<string>();
    int checks, failures, photos, errors;
    float started;
    bool lastWait;
    CafeViewMode view;
    Vector3 viewWas;
    bool viewMoved;

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

#if UNITY_EDITOR
    // Asked for by the editor (JuiceSteps) for this lab Play session: start once the scene is up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Juice check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Juice check (this Play session only)");
        go.AddComponent<JuiceCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Juice",
            $"juice-check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    void OnEnable() => Application.logMessageReceived += Heard;

    void OnDisable()
    {
        Application.logMessageReceived -= Heard;
        Juice.LabSteamOff = false;   // the steam's photo frame (§9) is never left off, however the check ends
    }

    // Anything that logs an error while the check runs is counted (the check's own lines aside).
    void Heard(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (message != null && message.StartsWith("[Juice check]", StringComparison.Ordinal)) return;
        errors++;
        if (errorLines.Count < 5) errorLines.Add(Short((message ?? "").Split('\n')[0]));
    }

    IEnumerator Start()
    {
        started = Time.realtimeSinceStartup;
        if (string.IsNullOrEmpty(folder))
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Juice", $"juice-check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
        Directory.CreateDirectory(folder);
        report.AppendLine("Juice - the feedback, shown and photographed in the café, lab session");
        report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        report.AppendLine();
        Debug.Log($"[Juice check] Running: a minute or two (people have to sit down first). Hands off the mouse and keyboard until it reports. {folder}");

        var steps = new Stack<IEnumerator>();
        steps.Push(Run());
        while (steps.Count > 0)
        {
            IEnumerator step = steps.Peek();
            bool more;
            try { more = step.MoveNext(); }
            catch (Exception e)
            {
                Check(false, "the check ran to its end (it stopped: " + e.Message + ")");
                Debug.LogException(e);
                break;
            }
            if (!more) { steps.Pop(); continue; }
            if (step.Current is IEnumerator nested) { steps.Push(nested); continue; }
            yield return step.Current;
        }
        Finish();
    }

    IEnumerator Run()
    {
        // ---------- the day, Ace, the view pulled in ----------
        yield return Until(() => DayClock.Instance != null && !DayClock.Instance.DayOver && Camera.main != null && ShopEconomy.Instance != null,
            20f, "the lab's day is on");
        if (!lastWait) yield break;
        PlayerMovement ace = FindAnyObjectByType<PlayerMovement>();
        view = ace != null ? ace.GetComponent<CafeViewMode>() : null;
        Check(ace != null && view != null, "Ace and the view are in the café");
        if (ace == null || view == null) yield break;
        if (view.FirstPersonSelected) view.SetFirstPerson(false);
        viewWas = view.OverheadAngle;
        Vector4 limits = view.OverheadLimits;
        float close = Mathf.Lerp(limits.z, viewWas.z, .35f);   // most of the way to as close as a player can zoom
        view.OrbitTo(viewWas.x, viewWas.y, close);
        viewMoved = true;
        yield return Seconds(1.2f);
        Note($"the view: turned {viewWas.x:0}, tilted {viewWas.y:0}, pulled in from {viewWas.z:0.0} to {close:0.0} (a player can go to {limits.z:0.0})");

        List<NpcSeating> people = null;
        yield return Until(() => (people = SittingInView(Camera.main)).Count >= 3, 150f, "three people are sitting down, in view");
        if (people == null || people.Count == 0) yield break;
        Camera cam = Camera.main;
        Note("sitting, in view: " + string.Join(", ", people.Select(p => p.name)));

        // ---------- 1. the badges ----------
        var icons = (Juice.Icon[])Enum.GetValues(typeof(Juice.Icon));
        int n = Mathf.Min(4, people.Count);
        int round = 0;
        for (int k = 0; k < icons.Length; k += n, round++)
        {
            var shown = new List<(Transform who, Juice.Icon icon)>();
            for (int i = 0; i < n && k + i < icons.Length; i++)
            {
                Transform who = people[i].transform;
                Juice.Emote(who, icons[k + i]);
                shown.Add((who, icons[k + i]));
            }
            yield return Seconds(.4f);
            float rise = 46f * Screen.height / 1080f;
            foreach (var (who, icon) in shown)
            {
                bool up = Juice.ShowingOver(who, out Vector2 at, out string what);
                Vector3 head = cam.WorldToScreenPoint(Barks.HeadPointOf(who));
                float dx = at.x - head.x, dy = at.y - head.y;
                Check(up && what == icon.ToString() && Mathf.Abs(dx) < 10f && dy > -10f && dy < rise + 10f,
                    $"the {icon} badge is up over {who.name}'s head" + (up ? $" ({what}; {dx:0}, {dy:0} px from the head point)" : " (nothing up)"));
            }
            yield return Photo($"1{round}-badges-" + string.Join("-", shown.Select(s => s.icon.ToString().ToLowerInvariant())));
            yield return Seconds(1.3f);   // they float off
        }
        // One at a time over a head: a second badge takes the first one's place.
        Transform twice = people[0].transform;
        Juice.Emote(twice, Juice.Icon.Star);
        Juice.Emote(twice, Juice.Icon.Heart);
        yield return null;
        yield return null;
        Juice.ShowingOver(twice, out _, out string newest);
        Check(newest == nameof(Juice.Icon.Heart) && Juice.PopsUp >= 1, $"a newer badge takes an older one's place over a head (showing {newest})");
        Check(Juice.SortingOrder == 75, $"the badges draw under the barks (sorting order {Juice.SortingOrder}; the barks' is 80)");
        yield return Seconds(1.6f);

        // ---------- 2. a drink served to each in turn: how they react ----------
        people = StillSitting(people, cam);
        if (people.Count == 0) { Check(false, "someone is still sitting down for the rest"); yield break; }
        var reactions = new List<(string who, string what, bool played)>();
        foreach (NpcSeating s in people.Take(6))
        {
            NpcBeats beats = s.GetComponent<NpcBeats>();
            if (beats == null) { reactions.Add((s.name, "no beats on this body", false)); continue; }
            bool atTable = s.Seat != null && NpcBeats.TableInFront(s.Seat);
            bool played = beats.React(NpcBeats.Moment.Served);
            yield return null;
            reactions.Add((s.name, played ? beats.CurrentName + (atTable ? " (at a table)" : " (no table)")
                                          : "nothing played (" + (beats.Ready ? "busy" : "its beats aren't ready") + ")", played));
            yield return Seconds(.25f);
        }
        int playedCount = reactions.Count(r => r.played);
        int kinds = reactions.Where(r => r.played).Select(r => r.what).Distinct().Count();
        foreach (var r in reactions) Note($"served {r.who}: {r.what}");
        Check(playedCount >= 2, $"served, they react: {playedCount} of {reactions.Count} played a reaction");
        Check(playedCount < 2 || kinds >= 2, $"...and not all the same way: {kinds} different reaction(s) among {playedCount}");
        yield return Seconds(.6f);
        yield return Photo("20-served-reactions");
        yield return Seconds(2.6f);

        // ---------- 3. paying ----------
        people = StillSitting(people, cam);
        if (people.Count == 0) { Check(false, "someone is still sitting down for the rest"); yield break; }
        Transform payer = people[Mathf.Min(2, people.Count - 1)].transform;
        Juice.Money(payer, 6, 3);
        yield return Seconds(.8f);     // it comes a beat after the face (8 Oct), then the photo catches it up
        bool paid = Juice.ShowingOver(payer, out _, out string said);
        Check(paid && said.Contains("+$6") && said.Contains("+$3 tip"), $"paying: \"{OneLine(said)}\" over {payer.name}");
        yield return Photo("30-paying");
        yield return Seconds(1.2f);

        // ---------- 4. the money in the corner: the till, as the jar (playtest 3, session 3; 2 Nov 2026: the till, today under it) ----------
        HudCorners corners = HudCorners.Instance;
        Check(corners != null && corners.Showing, "the HUD's corners are on screen (the till top right)");
        if (corners != null && DayClock.Instance != null)
        {
            // 2 Nov 2026 (Round 2: one money object, one meaning): the figure and the jar's fill are the till (this save: $600);
            // "today +$X" under it counts with it.
            int before = ShopEconomy.Instance.Money;
            int edgesBefore = corners.EdgesShown;
            // As a customer paying does: the till and today's takings both go up.
            ShopEconomy.Instance.AddMoney(25);
            DayClock.Instance.RecordServed(25, 0, false);   // a customer's payment (patrons pay quietly since playtest 4)
            yield return Seconds(.18f);
            string mid = corners.TakingsShown;
            float punch = corners.TakingsPunch;
            yield return Photo("40-money-counting-up");
            // 16 Nov 2026 (the lab read "$649" of $650: a café guest's $5 came in during its 0.9 s wait and its own count was still
            // running): the figure is read once the HUD says its count has ended and it has seen the till as it is now, not after a
            // guessed wait. 4 s at most (a count is 0.62 s; a bill and its tip land within about 1.7 s of a payment).
            float waitFrom = Time.realtimeSinceStartup;
            yield return Seconds(.9f);
            while (Time.realtimeSinceStartup - waitFrom < 4f &&
                   (corners.TakingsCounting || corners.TakingsTarget != ShopEconomy.Instance.Money))
                yield return null;
            float waited = Time.realtimeSinceStartup - waitFrom;
            bool stillCounting = corners.TakingsCounting;
            string end = corners.TakingsShown;
            int till = ShopEconomy.Instance.Money, today = DayClock.Instance.Earned;
            int cafesOwn = till - before - 25;
            Check(!stillCounting && end == "$" + till && corners.TodayShown == HudMoney.TodayWords(today),
                $"the till counted up from ${before} and landed on ${till} ({end}), \"{corners.TodayShown}\" under it (today ${today}), " +
                (stillCounting ? $"still counting {waited:0.0} s later" : $"read once its count had ended, {waited:0.0} s after the $25") +
                (cafesOwn != 0 ? $" (the café took ${cafesOwn} of its own meanwhile)" : ""));
            Check(punch > 1.01f || mid != "$" + before && mid != "$" + till,
                $"...moving on the way: {mid} at 0.18 s, {punch:0.00} times its size");
            Check(corners.BillShowing, "a bill lies on top of the stack once there's money in the till");
            Check(corners.EdgesShown == Mathf.Min(10, till / 24) && corners.EdgesShown >= edgesBefore,
                $"the jar is the till's: {corners.EdgesShown} step(s) for ${till} (one per $24, ten at most)");
            Check(!string.IsNullOrEmpty(corners.SignWord) && corners.ClockLine.Contains(Weekdays.Label(DayClock.Instance.Day)),
                $"the sign reads {corners.SignWord}, and under it \"{corners.ClockLine}\"");
        }

        // ---------- 5. handing over ----------
        people = StillSitting(people, cam);
        if (people.Count == 0) { Check(false, "someone is still sitting down for the rest"); yield break; }
        Transform to = people[Mathf.Min(1, people.Count - 1)].transform;
        var cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cup.name = "Juice check cup";
        Collider solid = cup.GetComponent<Collider>();
        if (solid != null) Destroy(solid);
        cup.transform.localScale = new Vector3(.09f, .055f, .09f);
        Vector3 from = ace.transform.position + Flat(ace.transform.forward).normalized * .45f + Vector3.up * .2f;
        cup.transform.position = from;
        Juice.HandOver(cup, to);
        Destroy(cup);   // as the café does: the real thing goes at once, the copy makes the trip
        yield return Seconds(.16f);
        GameObject ghost = GameObject.Find("Handed over (Juice check cup)");
        float along = ghost != null ? Vector3.Distance(Flat(ghost.transform.position), Flat(from)) : 0f;
        Check(ghost != null && along > .05f, $"handing over: a copy of the cup is on its way to {to.name}" +
                                             (ghost != null ? $" ({along:0.00} m from Ace)" : " (no copy flying)"));
        yield return Photo("50-handing-over");
        yield return Seconds(.45f);
        Check(GameObject.Find("Handed over (Juice check cup)") == null, "...and popped into their hands (the copy's gone)");
        // 5b (1 Nov 2026): a real phone whose screen has woken, handed back the café's way.
        yield return HandBackAWokenPhone(ace, to);

        // ---------- 6. a repair done: the one ending (playtest 4), dressed as D9 A asks (Round 4): a stamp, no ring ----------
        // His words: "I hate the way that it says 'Fixed, Perfect'" (N041), "It looks so ugly" (N135), and on 6 Nov again. The plate
        // went: a stamp comes down, "Fixed!" over the grade, the chime after it, and no sparkle ring. (On a point: no ticket here.)
        Vector3 bench = ace.transform.position + Flat(ace.transform.forward).normalized * .7f + Vector3.up * .15f;
        int finishesBefore = Juice.Finishes, slamsBefore = FixedStamp.Slams, ringsBefore = Juice.BigSparkles, platesBefore = Juice.WordsSaid;
        int stampAsked = JuiceSounds.Asked(JuiceSounds.Stamp), chimes = Sfx.Requested("repair.fixed");
        Juice.FixedMoment(bench, bench + Vector3.up * .12f, JobGrade.Perfect);
        yield return Seconds(.35f);   // past the stamp's slam (0.12 s) and the chime's beat after it (0.1 s)
        Check(FixedStamp.Showing && FixedStamp.Slams == slamsBefore + 1 && FixedStamp.LastWords == "Fixed! · Perfect" && !FixedStamp.LastOnTicket,
            $"a repair done: the stamp comes down, \"{FixedStamp.LastWords}\" (a point's ending: over the device, no ticket)");
        Check(Juice.Finishes == finishesBefore + 1 && Juice.LastWords == "Fixed! · Perfect", $"...counted once as the ending ({Juice.Finishes - finishesBefore}): \"{Juice.LastWords}\"");
        Check(Juice.BigSparkles == ringsBefore && Juice.WordsSaid == platesBefore, $"...and no sparkle ring, no plate of words ({Juice.BigSparkles - ringsBefore} ring(s), {Juice.WordsSaid - platesBefore} plate(s))");
        Check(JuiceSounds.Asked(JuiceSounds.Stamp) == stampAsked + 1 && Sfx.Requested("repair.fixed") > chimes,
            $"...the stamp's thwack ({JuiceSounds.Stamp}, played as \"{JuiceSounds.Playable(JuiceSounds.Stamp)}\"), then the chime (repair.fixed)");
        Check(Juice.LastWordsContrast >= 4.5f && FixedStamp.LastContrast >= 4.5f,
            $"...its ink {FixedStamp.LastContrast:0.0}:1 on its paper (4.5:1 is the bar), whatever is under it");
        Rect stamped = FixedStamp.OnScreen;
        Check(stamped.width > 0f && stamped.xMin >= 0f && stamped.yMin >= 0f && stamped.xMax <= Screen.width && stamped.yMax <= Screen.height,
            $"...whole on the screen ({stamped.xMin:0}-{stamped.xMax:0} x {stamped.yMin:0}-{stamped.yMax:0})");
        yield return Photo("60-fixed-stamp");
        yield return Seconds(FixedStamp.Life);
        Check(!FixedStamp.Showing, $"...and it lifts after {FixedStamp.Life:0.0} s");
        // A device closed up with faults left: the stamp says "Done" and the grade, the softer chime; not an ending.
        Juice.BackTogether(bench + Vector3.up * .12f, JobGrade.Good);
        yield return Seconds(.35f);
        Check(Juice.LastWords == "Done · Good" && FixedStamp.LastWords == "Done · Good" && FixedStamp.Showing && Juice.Finishes == finishesBefore + 1
              && Juice.LastWordsSecondLine == "" && Juice.BigSparkles == ringsBefore,
            $"closed up with faults left: the stamp says \"{FixedStamp.LastWords}\", not an ending, no ring");
        yield return Photo("61-done-good");
        yield return Seconds(FixedStamp.Life);
        // 19 Oct: closed up with a step missed, what was missed stays a line over the device, by its verb (read slowly).
        Juice.BackTogether(bench + Vector3.up * .12f, JobGrade.Passable, "wipe the crystal");
        yield return Seconds(.35f);
        Check(Juice.LastWords == "Done · Passable" && Juice.LastWordsSecondLine == "Missed: wipe the crystal" && Juice.Finishes == finishesBefore + 1
              && Juice.LastWordsContrast >= 4.5f,
            $"closed up with a step missed: \"{Juice.LastWords}\" and \"{Juice.LastWordsSecondLine}\" over it ({Juice.LastWordsContrast:0.0}:1; 19 Oct)");
        yield return Photo("62-done-missed");
        yield return Seconds(2.9f);
        Note($"a moment later: {Juice.SparksUp} sparks, {Juice.PopsUp} pops up (the café's own may be among them)");

        // ---------- 7. a lasting badge (playtest 3: the man at the bins' mess on a table) ----------
        people = StillSitting(people, cam);
        Vector3 markAt = people.Count > 0 && people[0].Seat != null ? people[0].Seat.CupSpot.position + Vector3.up * .3f
                       : ace.transform.position + Flat(ace.transform.forward).normalized * 1.2f + Vector3.up * .8f;
        int upBefore = Juice.MarksUp;
        int mark = Juice.Mark(markAt, Juice.Icon.Mess);
        yield return Seconds(.5f);
        bool showing = Juice.MarkShowing(mark, out Vector2 markScreen);
        Vector3 wanted = cam.WorldToScreenPoint(markAt);
        float mdx = markScreen.x - wanted.x, mdy = markScreen.y - wanted.y;
        Check(mark != 0 && showing && Juice.MarksUp == upBefore + 1 && Mathf.Abs(mdx) < 10f && Mathf.Abs(mdy) < 12f,
            $"a lasting badge stays over a point ({mdx:0}, {mdy:0} px from it)");
        yield return Photo("70-lasting-badge");
        yield return Seconds(2.2f);   // longer than any pop lives
        Check(Juice.MarkShowing(mark, out _), "...still up after a pop would have gone");
        Juice.Unmark(mark);
        yield return null;
        Check(!Juice.MarkShowing(mark, out _) && Juice.MarksUp == upBefore, "...and gone when it's taken down");

        // ---------- 13. 29 Nov 2026: progress shown as it is earned: a review's points, the tip's ring ----------
        // (Here, before the bench's four repairs, which can take minutes: a review can only be left while the day is open.)
        yield return PointsAndTheRing(ace);

        // ---------- 8. the bench's endings, the four repairs by the check's hand (the forgiving bench, §6) ----------
        yield return BenchEndings(ace);

        // ---------- 9-12. Round 4 (D9 A): a drink served, a lesson learned, a device on the tray, the grammar ----------
        yield return DrinkServed(ace);
        yield return LessonLearned();
        yield return LandsOnTheTray();
        TheGrammar();

        Check(errors == 0, errors == 0 ? "nothing logged an error the whole time" : $"{errors} error(s) logged: {string.Join(" | ", errorLines)}");
    }

    // 5b. HANDING BACK A WOKEN PHONE (his playtest of 1 Nov 2026, N136 at 32:44: "There was like a slight pink to it"; the
    // verifier's r0902: Omar's phone, eight frames, 0.27 s). The copy that flies to the customer shared the phone's materials,
    // and the woken screen's own material (DeviceWake) was destroyed with the phone straight after: the copy drew it magenta.
    // The cup above never had a woken screen, so nothing looked. Here a real phone, its screen lit, is handed over and destroyed
    // in the same frame, as the café does (CustomerBrain.CompleteRepair, then PlayerCarry.Consume): every frame of the copy's
    // flight, every material it draws with is there, and none of them is the phone's own lit one.
    IEnumerator HandBackAWokenPhone(PlayerMovement ace, Transform to)
    {
        GameObject prefab = null;
#if UNITY_EDITOR
        prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AssetsPrefabs/PhoneRepair.prefab");
#endif
        if (prefab == null) { Note("handing back a woken phone: no phone prefab on this build: left out"); yield break; }
        Transform target = to != null ? to : ace.transform;
        string targetName = target.name;
        Vector3 from = ace.transform.position + Flat(ace.transform.forward).normalized * .45f + Vector3.up * .9f;
        GameObject phone = Instantiate(prefab, from, Quaternion.identity);
        phone.name = "Juice check phone";
        var definition = phone.GetComponent<DeviceDefinition>();
        DeviceWake wake = phone.GetComponent<DeviceWake>();
        if (definition == null || wake == null) { Check(false, "handing back a woken phone: the phone has a definition and a wake"); Destroy(phone); yield break; }
        // A fault that leaves its working glass on (the cracked screen's fault swaps it out): the glass is what lights.
        int fault = definition.faults != null ? Array.FindIndex(definition.faults, f => f != null && f.type != FaultType.Mechanical) : -1;
        if (fault >= 0) definition.ApplyFault(fault);
        yield return null;
        wake.Play();
        float until = Time.realtimeSinceStartup + 2f;
        while (wake.LitScreen == null && Time.realtimeSinceStartup < until) yield return null;
        yield return Seconds(.9f);   // the boot's beat and the glow's fade-up (0.25 + 0.55 s)
        Renderer lit = wake.LitScreen;
        Material litMaterial = lit != null ? lit.sharedMaterial : null;
        Check(lit != null && litMaterial != null, $"handing back a woken phone: its screen wakes and lights ({(lit != null ? lit.name : "nothing lit")})");
        if (lit == null || litMaterial == null) { Destroy(phone); yield break; }

        Juice.HandOver(phone, target);
        Destroy(phone);   // the copy makes the trip; the phone goes at once, and its wake's lit material with it
        int frames = 0, missing = 0, shared = 0;
        string firstMissing = "";
        until = Time.realtimeSinceStartup + 1.5f;
        while (Time.realtimeSinceStartup < until)
        {
            yield return null;
            GameObject ghost = GameObject.Find("Handed over (Juice check phone)");
            if (ghost == null) { if (frames > 0) break; continue; }
            frames++;
            foreach (MeshRenderer r in ghost.GetComponentsInChildren<MeshRenderer>())
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null) { missing++; if (firstMissing.Length == 0) firstMissing = r.name; }
                    else if (ReferenceEquals(m, litMaterial)) shared++;
                }
            if (frames == 3) yield return Photo("51-handing-back-a-woken-phone");
        }
        Check(frames > 0 && missing == 0 && shared == 0,
            $"handing back a woken phone: its copy flew {frames} frame(s) to {targetName}, drawing every material it has " +
            $"({missing} missing{(missing > 0 ? ", first on " + firstMissing : "")}; {shared} shared with the destroyed phone): no magenta");
    }

    // The clumsy-hand lab's four repairs, done at the bench by the check's hand (each part's own Activate, each spot's whole-spot
    // scrub), each piece waited for until it lands: one ending each, face up; no "New part" word as the fresh part is laid out.
    IEnumerator BenchEndings(PlayerMovement ace)
    {
        ItemInspector inspector = ace.GetComponent<ItemInspector>();
        if (inspector == null || BenchStage.Instance == null) { Note("the bench's endings: no inspector or bench stage in the scene: left out"); yield break; }
        if (inspector.IsHoldingItem) inspector.CancelInspection();
        var repairs = new List<(string path, string[] words, int index, string what)>
        {
            ("Assets/GraceShowcase/GraceReunionCamera.prefab", null, 0, "Grace's camera, the clean (fault 0)"),
            ("Assets/GraceShowcase/GraceReunionCamera.prefab", null, 1, "Grace's camera, the swap (fault 1)"),
            ("Assets/AssetsPrefabs/PhoneRepair.prefab", new[] { "crack", "screen" }, -1, "the phone's cracked screen"),
            ("Assets/AssetsPrefabs/PocketWatch.prefab", new[] { "seiz", "spring" }, -1, "the watch's seized movement"),
        };
        var fixedFor = new Dictionary<JobBase, int>();
        int onTicketJudged = 0, repairsRun = 0;
        Action<JobBase> counted = job => { if (job != null) fixedFor[job] = (fixedFor.TryGetValue(job, out int n) ? n : 0) + 1; };
        Juice.OnFixed += counted;
        try
        {
            foreach (var (path, words, index, what) in repairs)
            {
                GameObject prefab = null;
#if UNITY_EDITOR
                prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
#endif
                DeviceDefinition onPrefab = prefab != null ? prefab.GetComponent<DeviceDefinition>() : null;
                int fault = onPrefab == null || onPrefab.faults == null ? -1 : words == null ? (index < onPrefab.faults.Length ? index : -1)
                    : Array.FindIndex(onPrefab.faults, f => f != null && words.Any(w => (f.description ?? "").ToLowerInvariant().Contains(w)));
                if (fault < 0) { Note($"the bench's endings, {what}: not on this build (no such fault yet): left out"); continue; }
                Vector3 at = ace.transform.position + Flat(ace.transform.forward).normalized * .8f + Vector3.up * .9f;
                GameObject device = Instantiate(prefab, at, Quaternion.identity);
                device.name = "Juice check: " + what;
                var definition = device.GetComponent<DeviceDefinition>();
                JobBase job = device.GetComponent<JobBase>();
                DeviceFault f = definition.GetFault(fault);
                definition.ApplyFault(fault);
                job.Configure(new Job
                {
                    kind = JobKind.Repair, devicePrefab = prefab, deviceName = definition.displayName, faultIndex = fault,
                    faultType = f.type, faultDescription = f.description, payout = f.payout, number = 80 + fault, color = Color.white
                });
                yield return null;
                yield return null;
                int finishesBefore = Juice.Finishes, popsBefore = Juice.PopsUp;
                string wordsBefore = Juice.LastWords;
                // 19 Oct: a repair paid below Perfect says what Perfect pays, from the job's own payout (the pay rules unchanged).
                int perfect = Mathf.RoundToInt(job.Payout * JobBase.PayMultiplier(JobGrade.Perfect)), passable = Mathf.RoundToInt(job.Payout * JobBase.PayMultiplier(JobGrade.Passable));
                Check(Juice.PerfectPays(null, passable, job) == $"Perfect pays ${perfect}",
                    $"{what}: paid ${passable} (Passable) the pay pop would add \"{Juice.PerfectPays(null, passable, job)}\" (payout ${job.Payout}, x1.25 = ${perfect})");
                // Round 4 (D9 A: "the customer's head turns"): someone in the café owns it, so their head can turn as the stamp comes
                // down; one with a ticket on the rail if there is one, and then the stamp lands on that ticket.
                // 16 Nov 2026 (the coordinator's second run: "judged 0 time(s) of 4"; the café was empty or nobody's order was
                // taken when the repairs began): an owner in service with a ticket up is staged the game's way first (StageOwner).
                yield return StageOwner();
                CustomerBrain owner = Owner();
                if (owner != null) job.SetOwner(owner);
                // 16 Nov 2026 (the clean failed with "the ticket 0-0 x 0-0"; the phone on 9 Nov the same way): when nobody had a ticket,
                // Owner() hands the device to someone still at the counter, and the café's autopilot can take their order DURING the
                // repair, so their ticket came up after the stamp had looked for it (the photo: the stamp over the device, a fresh
                // chip on the rail). A player can't end a repair before its owner's ticket is up (the ticket is born when the job is
                // taken), so the stamp's place is judged only for an owner whose ticket was on the rail before the repair began.
                bool ticketedAtStart = owner != null && TicketRailUI.InService.Contains(owner);
                repairsRun++;
                int slamsBefore = FixedStamp.Slams, ringsBefore = Juice.BigSparkles, platesBefore = Juice.WordsSaid, turnsBefore = Juice.HeadTurns;
                if (!inspector.BeginInspection(job)) { Check(false, $"{what}: the close-up opens on it"); Destroy(device); continue; }
                yield return Seconds(1.2f);
                Check(Juice.LastWords == wordsBefore && Juice.LastWords != "New part",
                    $"{what}: no \"New part\" word as the close-up lays out its stock (the last words: \"{Juice.LastWords}\")");
                yield return ByHand(job);
                float until = Time.realtimeSinceStartup + 3f;
                while (Juice.Finishes == finishesBefore && Time.realtimeSinceStartup < until) yield return null;
                // D9 A: "hold the words a beat while the screen lights, the watch ticks or the shutter fires; then a stamp".
                bool wokeWithTheEnd = Mathf.Abs(Juice.LastEndingAt - Juice.LastWakeAt) < .05f;
                float afterWake = FixedStamp.LastSlamAt - Juice.LastWakeAt, afterEnd = FixedStamp.LastSlamAt - Juice.LastEndingAt;
                yield return Seconds(.9f);
                fixedFor.TryGetValue(job, out int endings);
                Check(job.IsFinished && Juice.Finishes == finishesBefore + 1 && endings == 1 && Juice.LastWords == "Fixed! · Perfect" && inspector.FaceShowing,
                    $"{what}: it ends once, face up: \"{Juice.LastWords}\" (Juice.OnFixed {endings} time(s); endings {Juice.Finishes - finishesBefore}; {job.Grade})");
                Check(FixedStamp.Slams == slamsBefore + 1 && FixedStamp.LastJob == job && FixedStamp.LastWords == "Fixed! · Perfect" && afterWake > 0f
                      && (!wokeWithTheEnd || afterWake >= Juice.WakeBeat(job) - .06f),
                    $"{what}: the stamp comes down after the wake, once (" + (wokeWithTheEnd
                        ? $"woken with the end: {afterWake:0.00} s after it, its beat {Juice.WakeBeat(job):0.00} s)"
                        : $"woken earlier, at its last seat: {afterEnd:0.00} s after the last screw)"));
                Check(Juice.BigSparkles == ringsBefore && Juice.WordsSaid == platesBefore,
                    $"{what}: no sparkle ring and no plate of words ({Juice.BigSparkles - ringsBefore} ring(s), {Juice.WordsSaid - platesBefore} plate(s))");
                if (owner != null)
                {
                    NpcSocial social = owner.GetComponent<NpcSocial>();
                    Check(Juice.HeadTurns == turnsBefore + 1 && Juice.LastHeadTurned == owner,
                        $"{what}: its owner's head turns to the bench ({owner.name}: {(social == null ? "no NpcSocial" : social.BrainHasFocus ? "already looking at Ace" : social.CurrentBeat.ToString())})");
                    if (ticketedAtStart && TicketRailUI.InService.Contains(owner))
                    {
                        Rect stamp = FixedStamp.OnScreen, ticket = FixedStamp.TicketOnScreen;
                        onTicketJudged++;
                        Check(FixedStamp.LastOnTicket && stamp.width > 0f && ticket.width > 0f && stamp.Overlaps(ticket),
                            $"{what}: the stamp lies on its ticket on the rail, {owner.CustomerName}'s, up since before the repair began ({ownerStory}; the stamp {stamp.xMin:0}-{stamp.xMax:0} x {stamp.yMin:0}-{stamp.yMax:0}, the ticket {ticket.xMin:0}-{ticket.xMax:0} x {ticket.yMin:0}-{ticket.yMax:0})");
                    }
                    else if (ticketedAtStart) Note($"{what}: its owner's ticket went during the repair: the stamp's place isn't judged");
                    else Note($"{what}: its owner had no ticket when the repair began" +
                              (TicketRailUI.InService.Contains(owner) ? " (one came up during it, the lab's staging: a player can't)" : "") +
                              $": the stamp landed {(FixedStamp.LastOnTicket ? "on a ticket" : "over the device")}, not judged");
                }
                else Note($"{what}: nobody in the café to own it ({ownerStory}): the head turn and the ticket aren't checked");
                Check(job.IsFinished && Juice.PerfectPays(null, Mathf.RoundToInt(job.Payout * JobBase.PayMultiplier(JobGrade.Perfect)), job) == "",
                    $"{what}: fixed to Perfect, the pay pop adds nothing (19 Oct)");
                yield return Photo("80-bench-ending-" + new string(what.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant());
                // 1 Nov 2026 (F1154 at 19:37, F2073 at 35:05: "Fixed! · Perfect" stayed up over the café after he stepped back):
                // the close-up's words go with it, the frame it closes (Round 4: its stamp).
                int wordsUp = Juice.BenchWordsUp;
                inspector.CancelInspection();
                yield return null;
                Check(wordsUp >= 1 && Juice.BenchWordsUp == 0 && !FixedStamp.Showing,
                    $"{what}: the close-up closed, its stamp goes with it ({wordsUp} up in it, {Juice.BenchWordsUp} after; the plate hung over the café for 2.1 s on 1 Nov)");
                yield return Seconds(.6f);
                foreach (DropSpot spot in FindObjectsByType<DropSpot>()) spot.Release(job);
                Destroy(device);
                yield return Seconds(.3f);
            }
        }
        finally { Juice.OnFixed -= counted; }
        // The place is proven at least once a run, or the check above passed by having nothing to judge.
        if (repairsRun > 0)
            Check(onTicketJudged > 0, $"the stamp's place on a ticket was judged {onTicketJudged} time(s) of {repairsRun} repair(s) (owners whose ticket was up before the repair began)");
    }

    // 16 Nov 2026: an owner in service with a ticket up before a bench repair begins, reached the game's way: someone already
    // in service; else a walk-in at the counter, heard and taken as a player's "I'll take a look" does (HearIntake, AcceptJob:
    // the ticket is born from that, on the rail's own scan), or turned away as the autopilot does when it can't be taken; with
    // nobody at the counter, the spawner's next walk-in is brought on (CustomerSpawner.BringTheNextNow, the day's own rules).
    // 45 s at most; ownerStory says which, for the sentences.
    string ownerStory = "";
    const float StageSeconds = 45f;

    static bool Ownable(CustomerBrain c) => c != null && c.isActiveAndEnabled && !c.IsLeaving && c.GetComponent<NpcSocial>() != null;

    static bool TicketedOwnerHere()
    {
        foreach (CustomerBrain c in TicketRailUI.InService) if (Ownable(c)) return true;
        return false;
    }

    IEnumerator StageOwner()
    {
        if (TicketedOwnerHere()) { ownerStory = "already in service"; yield break; }
        CustomerSpawner spawner = FindAnyObjectByType<CustomerSpawner>();
        float from = Time.realtimeSinceStartup, nextBring = from;
        string taken = "", turned = "";
        int brought = 0;
        while (Time.realtimeSinceStartup - from < StageSeconds && !TicketedOwnerHere())
        {
            CustomerBrain atCounter = null;
            foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
                if (Ownable(c) && c.CanHearIntake) { atCounter = c; break; }
            if (atCounter != null)
            {
                atCounter.HearIntake();
                if (atCounter.CanAcceptJob)
                {
                    bool drinkOrder = atCounter.Record != null && atCounter.Record.kind == JobKind.Drink;
                    atCounter.AcceptJob();
                    taken = $"{atCounter.CustomerName}'s {(drinkOrder ? "drink order" : "repair")} taken at the counter by the lab";
                }
                else { atCounter.RefuseJob(); turned += (turned.Length > 0 ? ", " : "") + atCounter.CustomerName; }
            }
            else if (spawner != null && Time.realtimeSinceStartup >= nextBring)
            {
                spawner.BringTheNextNow();
                brought++;
                nextBring = Time.realtimeSinceStartup + 4f;
            }
            yield return Seconds(.25f);
        }
        float took = Time.realtimeSinceStartup - from;
        bool ok = TicketedOwnerHere();
        ownerStory = (ok ? (taken.Length > 0 ? taken : "taken in by the café's own autopilot") + $", ticket up {took:0.0} s after the lab began waiting"
                         : $"no one in service with a ticket after {took:0.0} s" + (spawner == null ? ", no spawner here" : ""))
                     + (brought > 0 ? $"; the next walk-in brought on {brought} time(s)" : "")
                     + (turned.Length > 0 ? $"; turned away (couldn't be taken): {turned}" : "");
        if (!ok) Note("the bench's endings: " + ownerStory);
    }

    // A customer in the café to own a lab's device (Round 4: their head turns at the stamp): one with a ticket on the rail if there
    // is one (the stamp lands on it), else anyone there with an NpcSocial; null with nobody.
    static CustomerBrain Owner()
    {
        foreach (CustomerBrain c in TicketRailUI.InService)
            if (c != null && c.isActiveAndEnabled && !c.IsLeaving && c.GetComponent<NpcSocial>() != null) return c;
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            if (c != null && c.isActiveAndEnabled && !c.IsLeaving && c.GetComponent<NpcSocial>() != null) return c;
        return null;
    }

    // 9. A DRINK SERVED (Round 4, D9 A: "steam curls off the cup ... '+$5' on the till"; the brief: "a small particle; none on a
    // cold drink"). A hot drink in a cup as the machine makes it, held up in view: it steams, then, gone cold, it doesn't. Then a
    // drink paid for: one pill over the payer (16 Nov 2026, hole B4: the "+$X" over the till is gone; the till rings the pay on
    // its own display), and the payer's own cup steams.
    // FIX ROUND 4 (7 Nov 2026; his Mac's second run: "a hot drink steams (a Americano, fresh: 0 wisp(s) in the air)"; Juice.cs's
    // steam has the two causes). The check had counted every wisp in the air and asked only whether a steamer existed, so it could
    // never say which cup steamed, nor whether anything was drawn. Now: the wisps are counted off THIS cup (Juice.WispsOff: the
    // served cups steam from above now as well, so a wisp in the air proves nothing about this one) and found in the photo's pixels
    // (the frame as it is and the next with the steam off, Juice.LabSteamOff: Steaming); from above, as before, and in
    // first person (the same cup in front of his eye, where his own drink is seen: the far limit had been a view's matter). The
    // payer is handed a cup of their own when they hold none (NpcCup.Give, as a drink's hand-over gives one), so the served cup's
    // steam, never checked on his Mac ("the payer holds no cup of their own just now"), is judged too, from above.
    IEnumerator DrinkServed(PlayerMovement ace)
    {
        Camera cam = Camera.main;
        GameObject cupPrefab = FindObjectsByType<BeverageCupSupply>(FindObjectsInactive.Exclude).Where(s => s != null && !s.discard && s.cupPrefab != null).Select(s => s.cupPrefab).FirstOrDefault();
        DrinkDefinition drink = Resources.FindObjectsOfTypeAll<DrinkDefinition>().FirstOrDefault(d => d != null && !string.IsNullOrEmpty(d.drinkName));
        DrinkJob cup = cupPrefab != null && drink != null ? Instantiate(cupPrefab).GetComponent<DrinkJob>() : null;
        if (cup == null) Note("a drink served: no cup or no drink on this build: the steam isn't staged");
        else
        {
            cup.name = "Juice check: a hot drink";
            cup.EnsureDispenserVisual();
            cup.SetDrink(drink, true);
            cup.transform.position = ace.transform.position + Flat(ace.transform.forward).normalized * 1.1f;
            yield return Seconds(.3f);
            yield return Steaming(cup.transform, $"a hot drink steams (a {drink.drinkName}, {cup.FreshnessStage.ToString().ToLowerInvariant()})",
                "from above", "90-steam-off-a-hot-cup");
            yield return SteamUpClose(cup, drink);
            DrinkFreshness freshness = Field<DrinkFreshness>(cup, "freshness");
            if (freshness != null) freshness.Advance(drink.coldSeconds + 1f);
            yield return Seconds(.6f);
            Check(cup.FreshnessStage == DrinkFreshness.Stage.Cold && !Juice.Steams(cup.transform), "...and none once it has gone cold");
            Destroy(cup.gameObject);
        }
        List<NpcSeating> people = SittingInView(cam);
        Transform payer = people.Count > 0 ? people[0].transform : null;
        if (payer == null || TillDisplay.Main == null) { Note("a drink paid for: nobody sitting in view, or no till here: the till's \"+$X\" isn't staged"); yield break; }
        // Their own cup to steam: the one in their hand or on their table, else one in their hand now, as a drink's hand-over gives
        // it (presentation only; a patron's cup still hidden, to come a few seconds after they sit, comes now).
        NpcCup theirs = NpcCup.Of(payer.gameObject);
        bool handed = false;
        if (theirs == null || theirs.Cup == null || !(theirs.InHand || theirs.OnTable))
        {
            theirs = NpcCup.Give(payer.gameObject, drink);
            handed = theirs != null;
            yield return null;
            yield return null;
        }
        int served = Juice.MomentCount(Juice.MomentServed);
        Juice.Money(payer, 6, 0);
        yield return Seconds(.6f);
        // 16 Nov 2026 (round 1, hole B4: one payment read "+$12 +$3 tip" over the payer and "+$12" again over the till): one pill a
        // payment, over the payer, and the till rings the pay on its own display (it reads its last sale, $6.00, from the payment).
        int pills = Juice.MoneyPillsUp(6);
        bool over = Juice.ShowingOver(payer, out _, out string pill) && pill.StartsWith("+$6", StringComparison.Ordinal);
        Check(pills == 1 && over && TillDisplay.Main.LastSaleCents == 600 && Juice.MomentCount(Juice.MomentServed) == served + 1,
            $"a drink paid for: {pills} pill says \"+$6\" (1 wanted), over {payer.name}, and the till rings ${TillDisplay.Main.LastSaleCents / 100f:0.00} on its own display");
        yield return Photo("91-plus-at-the-till");
        if (theirs != null && theirs.Cup != null && theirs.Cup.activeInHierarchy && (theirs.InHand || theirs.OnTable))
            yield return Steaming(theirs.Cup.transform,
                $"...and {payer.name}'s cup steams, {(theirs.InHand ? "in their hand" : "on their table")}{(handed ? " (a cup the lab handed them)" : "")}",
                "from above", "91b-their-cup-steams");
        else Note($"the payer's cup isn't drawn ({(theirs == null ? "none" : theirs.State.ToString())}): the served cup's steam isn't checked here");
    }

    // In first person: the same hot cup in front of his eye, a little under the middle of the view, where his own drink is seen;
    // then back to the view from above, at the angle and distance the lab had it.
    IEnumerator SteamUpClose(DrinkJob cup, DrinkDefinition drink)
    {
        if (view == null || cup == null) yield break;
        Vector3 overhead = view.OverheadAngle;
        if (!view.SetFirstPerson(true))
        {
            Note("in first person: the view wouldn't turn to first person here: the steam up close isn't checked");
            yield break;
        }
        yield return AfterBlend();
        Camera cam = Camera.main;
        if (cam != null && view.FirstPersonSelected)
        {
            Transform eye = cam.transform;
            cup.transform.position = eye.position + eye.forward * .75f - eye.up * .18f;
            yield return Seconds(.3f);
            yield return Steaming(cup.transform, $"a hot drink steams up close (a {drink.drinkName})", "in first person", "90b-steam-in-first-person");
        }
        else Note("in first person: no camera on it: the steam up close isn't checked");
        view.SetFirstPerson(false);
        yield return AfterBlend();
        view.OrbitTo(overhead.x, overhead.y, overhead.z);
        yield return Seconds(1f);
    }

    // The steam off one cup, in the count and in the photo's pixels. The frame is taken the moment a wisp off this cup is at its
    // thickest (ThickFrom to ThickTo seconds old: its fade-in done, and its alpha times its area, (1 - k)^1.3 (1 + 0.9 k)^2, at
    // its most near k = 0.17 of a life of 1.2 to 1.6 s), then the next frame with the steam off (Juice.LabSteamOff). Each wisp at
    // that age is judged over its whole footprint, every pixel of the photo inside its ellipse: the brightness it adds there,
    // against what a white puff at its alpha adds over what is behind it (the frame without it), pixel by pixel with Juice's
    // dust sprite, (1 - d)^2; found when it adds at least half of that (the screen blends in linear light, which adds more
    // than this, never less). A puff over something near white can't show: then it is said, not judged.
    // 16 Nov 2026 (from above: +0.051 of 0.115 and +0.075 of 0.168 failed, +0.166 of 0.101 and +0.199 of 0.097 passed, the same
    // check): it had judged nine points 0.15 of the wisp apart, each read at the nearest pixel, on a wisp about 9 by 11 px from
    // the roof, where 0.7 px off its middle costs about a third of what the sprite shows there; and at any age under 0.4 s
    // (fading in, or not), over whatever its random curl put behind it.
    const float ThickFrom = .15f, ThickTo = .35f;

    IEnumerator Steaming(Transform cup, string what, string how, string photo)
    {
        var seen = new List<Juice.WispSeen>();
        Texture2D withSteam = null, noSteam = null;
        float until = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < until)
        {
            yield return new WaitForEndOfFrame();
            Juice.WispsOff(cup, seen);
            if (seen.Any(w => w.age >= ThickFrom && w.age <= ThickTo))
            {
                withSteam = ScreenCapture.CaptureScreenshotAsTexture();   // this frame, as WispsOff read it
                break;
            }
            yield return null;
        }
        int off = Juice.WispsOff(cup);
        Check(Juice.Steams(cup) && off > 0, $"{what}, {how}: {off} wisp(s) off it ({Juice.SteamUp} in the air)");
        if (off == 0 || withSteam == null)
        {
            if (off > 0) Check(false, $"...{how}, drawn in the photo's pixels: no wisp off it was {ThickFrom:0.00}-{ThickTo:0.00} s old on a frame in 3 s");
            if (withSteam != null) Destroy(withSteam);
            yield return Photo(photo);
            yield break;
        }

        Juice.LabSteamOff = true;
        try
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            noSteam = ScreenCapture.CaptureScreenshotAsTexture();
        }
        finally { Juice.LabSteamOff = false; }
        float sx = withSteam.width / (float)Mathf.Max(1, Screen.width), sy = withSteam.height / (float)Mathf.Max(1, Screen.height);
        int found = 0, judged = 0, overWhite = 0;
        float bestGain = 0f, bestWant = 0f, bestAge = 0f, bestAlpha = 0f, bestBehind = 0f, bestRatio = float.MinValue;
        Vector2 bestSize = Vector2.zero;
        foreach (Juice.WispSeen w in seen)
        {
            if (w.age < ThickFrom || w.age > ThickTo || w.size.x < 1f || w.size.y < 1f) continue;
            // The wisp's box in the photo's pixels; each pixel's middle placed in the wisp's own 0-1 square, as the sprite is drawn.
            int x0 = Mathf.Max(0, Mathf.FloorToInt((w.centre.x - w.size.x * .5f) * sx)), x1 = Mathf.Min(withSteam.width, Mathf.CeilToInt((w.centre.x + w.size.x * .5f) * sx));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((w.centre.y - w.size.y * .5f) * sy)), y1 = Mathf.Min(withSteam.height, Mathf.CeilToInt((w.centre.y + w.size.y * .5f) * sy));
            float gain = 0f, want = 0f, cover = 0f, open = 0f;
            int n = 0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float u = ((x + .5f) / sx - w.centre.x) / w.size.x, v = ((y + .5f) / sy - w.centre.y) / w.size.y;
                    float sprite = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v) / .5f), 2f);   // Juice.DrawDust: (1 - d)^2
                    if (sprite <= 0f) continue;
                    float lit = Luminance(withSteam.GetPixel(x, y)), behind = Luminance(noSteam.GetPixel(x, y));
                    gain += lit - behind;
                    want += w.alpha * sprite * (1f - behind);
                    cover += sprite;
                    open += sprite * (1f - behind);
                    n++;
                }
            if (n == 0 || cover <= 0f) continue;
            if (open / cover < .03f) { overWhite++; continue; }   // over something near white: a white puff can't show there
            judged++;
            gain /= n;
            want /= n;
            if (gain >= .5f * want) found++;
            float ratio = want > 0f ? gain / want : 0f;
            if (ratio > bestRatio)
            {
                bestRatio = ratio; bestGain = gain; bestWant = want; bestAge = w.age; bestAlpha = w.alpha; bestSize = w.size;
                bestBehind = 1f - open / cover;
            }
        }
        Destroy(withSteam);
        if (noSteam != null) Destroy(noSteam);
        if (judged == 0)
            Note($"...{how}, the steam isn't judged in the pixels ({seen.Count} wisp(s) drawn, {overWhite} over something near white)");
        else
            Check(found > 0, $"...{how}, drawn in the photo's pixels at its thickest ({ThickFrom:0.00}-{ThickTo:0.00} s old): {found} of {judged} wisp(s) " +
                             $"brighten what's behind them over their whole footprint (the best {bestAge:0.00} s old, {bestSize.x:0} x {bestSize.y:0} px, alpha {bestAlpha:0.00}, " +
                             $"over {bestBehind:0.00}: {bestGain:+0.000;-0.000;0.000} a pixel where a white puff at its alpha adds {bestWant:0.000}, {bestRatio * 100f:0}%; half is the bar)");
        yield return Photo(photo);
    }

    static float Luminance(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;

    // The camera has finished blending to the view just chosen (the steam is placed and photographed from the camera on screen).
    static IEnumerator AfterBlend()
    {
        for (int i = 0; i < 3; i++) yield return null;
        Unity.Cinemachine.CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>() : null;
        float until = Time.realtimeSinceStartup + 4f;
        while (brain != null && brain.IsBlending && Time.realtimeSinceStartup < until) yield return null;
        for (int i = 0; i < 3; i++) yield return null;
    }

    // 10. A LESSON LEARNED (Round 4, D9 A; his N072 "'Learned: Nerve.' Like, what? This needs to be juicier", and 6 Nov "There should
    // be that wow feature"): the card with the skill's picture and its name, the sting, the meter's green growing (Nerve's 9% to
    // 15.5%, E's numbers), held for a beat, then its line, then gone to the notebook's corner.
    IEnumerator LessonLearned()
    {
        int shows = LessonCard.Shows, asked = JuiceSounds.Asked(JuiceSounds.Lesson);
        bool shown = LessonCard.Show("Nerve", "nerve", "It's in your notebook now.", .09f, .155f);
        yield return Seconds(.35f);
        Check(shown && LessonCard.Showing && LessonCard.Shows == shows + 1 && LessonCard.PictureShown && LessonCard.ShownTitle == "Nerve",
            "a lesson learned: its card, the skill's picture and its name");
        Check(JuiceSounds.Asked(JuiceSounds.Lesson) == asked + 1, $"...its sting ({JuiceSounds.Lesson}, played as \"{JuiceSounds.Playable(JuiceSounds.Lesson)}\")");
        float before = LessonCard.GreenNow;
        yield return Seconds(LessonCard.GrowFrom + LessonCard.GrowSeconds + .1f - .35f);
        float after = LessonCard.GreenNow;
        Check(Mathf.Abs(before - .09f) < .01f && Mathf.Abs(after - .155f) < .006f, $"...the meter's green grows on the card ({before:P1} to {after:P1})");
        Check(!LessonCard.LineShowing, "...held for a beat before its line");
        yield return Photo("92-lesson-card");
        yield return Seconds(LessonCard.LineAt + .35f - (LessonCard.GrowFrom + LessonCard.GrowSeconds + .1f));
        Rect card = LessonCard.OnScreen;
        Check(LessonCard.LineShowing && LessonCard.ShownLine == "It's in your notebook now.", $"...then its line: \"{LessonCard.ShownLine}\"");
        Check(card.width > 0f && card.xMin >= 0f && card.yMin >= 0f && card.xMax <= Screen.width && card.yMax <= Screen.height,
            $"...whole on the screen ({card.xMin:0}-{card.xMax:0} x {card.yMin:0}-{card.yMax:0})");
        yield return Photo("93-lesson-card-its-line");
        yield return Seconds(LessonCard.GoneAt - LessonCard.LineAt);
        Check(!LessonCard.Showing, "...and then it goes, down to the notebook's corner");
    }

    // 11. A DEVICE LANDS ON THE TRAY (Round 4, D9 A: "a small bounce and a ding"; N083): a phone left on a free intake tray, as a
    // customer's device is at the counter: it hops once as it lands, rings its ding, and settles exactly where it landed.
    IEnumerator LandsOnTheTray()
    {
        GameObject prefab = null;
#if UNITY_EDITOR
        prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AssetsPrefabs/PhoneRepair.prefab");
#endif
        IntakeShelf shelf = IntakeShelf.Instance;
        if (prefab == null || shelf == null) { Note("a device on the tray: no phone prefab or no intake shelf here: left out"); yield break; }
        GameObject phone = Instantiate(prefab, new Vector3(0f, -50f, 0f), Quaternion.identity);
        phone.name = "Juice check: a phone left at the counter";
        JobBase job = phone.GetComponent<JobBase>();
        Transform slot = job != null && shelf.HasRoom ? shelf.Claim(job) : null;
        if (slot == null) { Note("the intake trays are full: the landing isn't staged"); Destroy(phone); yield break; }
        int hops = Juice.TrayHops, asked = JuiceSounds.Asked(JuiceSounds.TrayLand);
        phone.transform.SetPositionAndRotation(slot.position + Vector3.up * job.restHeight, slot.rotation);
        float restY = phone.transform.position.y;
        yield return Seconds(.15f);
        float up = phone.transform.position.y - restY;
        Check(Juice.TrayHops == hops + 1 && Juice.LastHopped == job && up > .01f, $"a device left on the intake tray hops as it lands ({up * 100f:0.0} cm up a moment in)");
        yield return Photo("94-a-device-hops-on-the-tray");
        yield return Seconds(.6f);
        Check(Mathf.Abs(phone.transform.position.y - restY) < .001f && JuiceSounds.Asked(JuiceSounds.TrayLand) == asked + 1,
            $"...and settles where it landed, with its ding ({JuiceSounds.TrayLand}, played as \"{JuiceSounds.Playable(JuiceSounds.TrayLand)}\")");
        foreach (DropSpot spot in FindObjectsByType<DropSpot>()) spot.Release(job);
        Destroy(phone);
        yield return null;
    }

    // 13. PROGRESS SHOWN AS IT IS EARNED (29 Nov 2026; the reviewer's items 2 and 5: "a review is worth points, and no screen ever
    // shows them"; "the tip is a number with no reason"). Stand-in customers (a customer's brain on a switched-off object: nothing
    // of it runs; its head's point is put where the lab wants the pill) leave their reviews through SaveManager.RecordReview, the
    // one place every review passes, and pay through Juice.Money as CustomerBrain's two hand-overs call it. What is judged is what
    // Juice drew: each pill's words, colours and place on the screen, the ring's fill against the customer's own patience.
    // From the roof first, then the same in first person.
    readonly List<GameObject> pointStandIns = new List<GameObject>();
    GameObject pointFixture;

    static readonly (string verdict, ReviewFacts facts, string wanted)[] Verdicts =
    {
        ("Loved it", new ReviewFacts { happy = true, served = true, accepted = true, patienceAtExit = 1f }, "+2"),
        ("Liked it", new ReviewFacts { happy = true, served = true, accepted = true, patienceAtExit = .1f }, "+1"),
        ("Fine", new ReviewFacts { happy = true, served = true, accepted = true, repairVisit = true, repairReturned = true, grade = JobGrade.Passable, patienceAtExit = .1f }, ""),
        ("Let down", new ReviewFacts { served = true, accepted = true }, "-1"),
        ("Never again", new ReviewFacts { served = true, accepted = true, repairVisit = true, repairReturned = true, grade = JobGrade.Rejected }, "-2"),
    };

    IEnumerator PointsAndTheRing(PlayerMovement ace)
    {
        Camera cam = Camera.main;
        ReputationLedger rep = SaveManager.Instance != null ? SaveManager.Instance.Reputation : null;
        bool open = cam != null && rep != null && !rep.Settled && !Spine.OnCart && DayClock.Instance != null && !DayClock.Instance.DayOver;
        Check(open, "the café's day is still open, so a review can be left and judged (a review's points, the tip's ring)");
        if (!open) yield break;
        for (int i = 0; i < Verdicts.Length; i++)
        {
            Review judged = ReputationRules.Judge(Verdicts[i].facts).review;
            int points = ReputationRules.Points(judged);
            string wanted = points == 0 ? "" : (points > 0 ? "+" : "-") + Mathf.Abs(points);
            Check(ReputationRules.Label(judged) == Verdicts[i].verdict && wanted == Verdicts[i].wanted,
                $"the rules judge the lab's {Verdicts[i].verdict} visit as \"{ReputationRules.Label(judged)}\", worth {ReputationRecap.Signed(points)}");
        }

        // ---- from the roof ----
        List<NpcSeating> sitting = SittingInView(cam);
        float sf = Screen.height / 1080f;
        Vector3 middle = ace.transform.position + Vector3.up * 1.7f;
        yield return PointsInARow(cam, rep, middle, "from the roof", "95-review-points-from-the-roof", Juice.ReviewTextOverhead, Juice.ReviewLifeOverhead);
        // The pay pill over a real head where someone sits in view (the stand-in's head point is put on theirs).
        Vector3 headA = sitting.Count > 0 && sitting[0] != null ? Barks.HeadPointOf(sitting[0].transform) : Aside(cam, middle, -200f * sf);
        Vector3 headB = sitting.Count > 1 && sitting[1] != null ? Barks.HeadPointOf(sitting[1].transform) : Aside(cam, headA, 420f * sf);
        yield return TheTipsRing(cam, headA, headB, .62f, "from the roof", "96-the-tip-and-its-ring-from-the-roof", "97-the-points-follow-the-money-from-the-roof", "98-no-tip-no-ring-from-the-roof");
        Juice.Money(ace.transform, 6, 3);
        Check(Juice.LastPayRing < 0f && !Juice.PayRingOver(ace.transform, out _, out _, out _, out _, out _, out _, out _),
            "a payer who is no customer (the lab's own hand, over Ace) gets the pay pill as before, with no ring");
        yield return Seconds(1.9f);   // that pill has gone
        ClearPointStandIns();

        // ---- in first person ----
        if (view == null) yield break;
        Vector3 overhead = view.OverheadAngle;
        if (!view.SetFirstPerson(true))
        {
            Note("in first person: the view wouldn't turn to first person here: the points and the ring are judged from the roof only");
            yield break;
        }
        yield return AfterBlend();
        cam = Camera.main;
        if (cam != null && view.FirstPersonSelected)
        {
            Transform eye = cam.transform;
            Vector3 front = eye.position + eye.forward * 3f + eye.up * .15f;
            yield return PointsInARow(cam, rep, front, "in first person", "95b-review-points-in-first-person", Juice.ReviewTextFirstPerson, Juice.ReviewLifeFirstPerson);
            // Behind Ace's back: the review counts, and nothing is made to pop where he cannot see it.
            int unseen = Juice.ReviewPopsUnseen, made = Juice.ReviewPops, reviews = rep.ReviewCount;
            CustomerBrain behind = StandIn("Behind", eye.position - eye.forward * 2.5f, .8f);
            SaveManager.Instance.RecordReview(behind, Verdicts[0].facts);
            Check(Juice.ReviewPopsUnseen == unseen + 1 && Juice.ReviewPops == made && rep.ReviewCount == reviews + 1
                  && !Juice.ReviewPointsOver(behind.transform, out _, out _, out _, out _, out _, out _),
                $"in first person: a customer behind Ace's back gets no pill ({Juice.ReviewPops - made} made, {Juice.ReviewPopsUnseen - unseen} left out); their review still counts ({rep.ReviewCount - reviews} more in the ledger)");
            yield return TheTipsRing(cam, front - eye.right * .7f, front + eye.right * .9f, .3f, "in first person", "96b-the-tip-and-its-ring-in-first-person",
                "97b-the-points-follow-the-money-in-first-person", "98b-no-tip-no-ring-in-first-person");
        }
        else Note("in first person: no camera on it: the points and the ring are judged from the roof only");
        ClearPointStandIns();
        view.SetFirstPerson(false);
        yield return AfterBlend();
        view.OrbitTo(overhead.x, overhead.y, overhead.z);
        yield return Seconds(1f);
    }

    // Five customers in a row across the view at <anchor>'s height and depth, one of each verdict, each leaving their review in the
    // same frame: four pills (none for "Fine"), each beside its own head, saying its points in its own colours, at this view's size.
    IEnumerator PointsInARow(Camera cam, ReputationLedger rep, Vector3 anchor, string how, string photo, float textWanted, float lifeWanted)
    {
        float sf = Screen.height / 1080f;
        Vector3 a = cam.WorldToScreenPoint(anchor);
        float y = Mathf.Clamp(a.y, Screen.height * .3f, Screen.height * .6f);
        // (Counted in the frame each review is left: the café's own customers leave reviews too while this lab runs.)
        int taken = 0, net = 0, made = 0;
        var who = new CustomerBrain[Verdicts.Length];
        for (int i = 0; i < Verdicts.Length; i++)
        {
            who[i] = StandIn(Verdicts[i].verdict, cam.ScreenToWorldPoint(new Vector3(Screen.width * (.2f + .14f * i), y, a.z)), .8f);
            int reviews = rep.ReviewCount, change = rep.TodayChange, pills = Juice.ReviewPops;
            SaveManager.Instance.RecordReview(who[i], Verdicts[i].facts);
            taken += rep.ReviewCount - reviews;
            net += rep.TodayChange - change;
            made += Juice.ReviewPops - pills;
        }
        yield return Until(() =>
        {
            for (int i = 0; i < who.Length; i++)
                if (Verdicts[i].wanted.Length > 0 && !(Juice.ReviewPointsOver(who[i].transform, out _, out _, out _, out _, out _, out bool up) && up)) return false;
            return true;
        }, 2f, $"{how}: a pill rises over each customer whose review is worth points ({Juice.ReviewLead:0.0} s after it is left)");
        yield return Seconds(.5f);   // its spring has all but settled (0.6 s), and its fade is still far off (from 1.1 s in first person)
        float smallest = float.MaxValue, shortest = float.MaxValue;
        int judged = 0;
        for (int i = 0; i < who.Length; i++)
        {
            string verdict = Verdicts[i].verdict, wanted = Verdicts[i].wanted;
            bool up = Juice.ReviewPointsOver(who[i].transform, out string said, out Rect pill, out Rect star, out float px, out float life, out bool drawn);
            if (wanted.Length == 0)
            {
                Check(!up, $"{how}: \"{verdict}\" is worth 0 and pops nothing" + (up ? $" (but \"{said}\" is up)" : ""));
                continue;
            }
            judged++;
            bool gain = wanted[0] == '+';
            Vector3 head = cam.WorldToScreenPoint(Barks.HeadPointOf(who[i].transform));
            // (Lifted, it stands that much higher: the café's own customers pay and leave beside the lab's while this runs.)
            float lifted = Juice.ReviewPillLift(who[i].transform) * sf;
            string liftedNote = lifted > .5f ? ", lifted " + lifted.ToString("0") + " px clear of another's pill" : "";
            bool beside = pill.xMin >= head.x - 2f && pill.xMin <= head.x + 70f * sf && pill.yMin >= head.y + 25f * sf && pill.yMin <= head.y + 95f * sf + lifted;
            bool whole = pill.width > 0f && pill.xMin >= 0f && pill.yMin >= 0f && pill.xMax <= Screen.width && pill.yMax <= Screen.height;
            bool starIn = star.width > 0f && star.xMin >= pill.xMin - 1f && star.xMax <= pill.center.x + 1f && star.yMin >= pill.yMin - 1f && star.yMax <= pill.yMax + 1f;
            Juice.ReviewPillColours(who[i].transform, out Color chip, out Color ink);
            bool colours = gain ? ink == UiSkin.Gold && chip != HudMoney.Plum : ink == HudMoney.PlumPink && chip == HudMoney.Plum;
            Check(up && drawn && said == wanted && beside && whole && starIn && colours,
                $"{how}: \"{verdict}\" pops \"{said}\" ({wanted} wanted) beside their head, the star before the number, {(gain ? "in gold" : "in the sign's plum")}" +
                (up ? $" (the pill {pill.xMin:0}-{pill.xMax:0} x {pill.yMin:0}-{pill.yMax:0}, {pill.xMin - head.x:0} px right of the head's point and {pill.yMin - head.y:0} px over it{liftedNote}" +
                      $"{(whole ? "" : "; NOT whole on the screen")}{(starIn ? "" : "; the star NOT in the pill's left half")}{(colours ? "" : "; NOT in its colours")})" : " (nothing up)"));
            if (up) { smallest = Mathf.Min(smallest, px / sf); shortest = Mathf.Min(shortest, life); }
        }
        Check(judged > 0 && Mathf.Abs(smallest - textWanted) <= 2f && Mathf.Abs(shortest - lifeWanted) < .01f,
            $"{how}: its number is {(judged > 0 ? smallest : 0f):0} px at 1080p and it is given {(judged > 0 ? shortest : 0f):0.0} s (the rule {how}: {textWanted:0} px, {lifeWanted:0.0} s; " +
            $"the other view's {(Mathf.Approximately(textWanted, Juice.ReviewTextOverhead) ? Juice.ReviewTextFirstPerson : Juice.ReviewTextOverhead):0} px; {judged} pill(s) judged)");
        Check(made == 4 && taken == Verdicts.Length && net == 0,
            $"{how}: four pills for five reviews ({made} made); the ledger took all five ({taken}) and they come to {ReputationRecap.Signed(net)} (+2 +1 0 -1 -2)");
        yield return Photo(photo);
    }

    // The pay pill over a customer with <patience> of their wait left, as at a real hand-back (a heart over their head and a
    // spoken line up: round 2, the photo review: "photographed on pays with no heart and no spoken line"): the ring is filled to
    // their patience, in the colour of the bar over their head; it is a ring, the pill's own green in its middle; it stands
    // between the money and the tip, inside the pill and clear of the heart; the review left in the same frame (as a guest who
    // stays for their drink does) waits for the money to go; and with no tip there is no ring.
    IEnumerator TheTipsRing(Camera cam, Vector3 headA, Vector3 headB, float patience, string how, string photoRing, string photoFollow, string photoEmpty)
    {
        float sf = Screen.height / 1080f;
        CustomerBrain payer = StandIn("Tipper", headA, patience);
        float left = payer.PatienceFraction;
        Juice.Emote(payer.transform, Juice.Icon.Heart);                   // the badge lands first, as a perfect repair's does
        bool spoke = Barks.Say(payer.transform, "Grace", "Oh, thank you, dear!", 3f);
        Juice.Money(payer.transform, 45, 9);                              // as CustomerBrain.ServeDrink and CompleteRepair call it
        float lastRing = Juice.LastPayRing;                               // read in the same frame: the café's own customers pay too
        SaveManager.Instance.RecordReview(payer, Verdicts[0].facts);      // their visit closed in the same frame
        // Round 3: and someone at the same place leaves happy that second (the failed run's Tomas, a real customer sitting where
        // the lab's stood): their "+2" comes up while the pay pill is up, in the pay pill's own place.
        CustomerBrain neighbour = StandIn("Neighbour", headA, .8f);
        SaveManager.Instance.RecordReview(neighbour, Verdicts[0].facts);
        yield return Until(() => Juice.PayRingOver(payer.transform, out _, out _, out _, out _, out _, out _, out bool up) && up, 2f,
            $"{how}: the pay pill comes up over the customer wearing their patience ring");
        yield return Seconds(.35f);
        bool ringed = Juice.PayRingOver(payer.transform, out float fill, out Color colour, out Rect ring, out Rect pill, out float moneyRight, out float tipLeft, out _);
        Check(ringed && Mathf.Abs(left - patience) < .01f && Mathf.Abs(fill - left) < .01f && Mathf.Abs(lastRing - left) < .01f && colour == Juice.PayRingColour(left),
            $"{how}: the tip's ring is filled to the patience they had left at the hand-over: {fill:P0} drawn, {left:P0} left, " +
            $"in the colour of the patience bar over a head for it (#{ColorUtility.ToHtmlStringRGB(colour)}; #{ColorUtility.ToHtmlStringRGB(Juice.PayRingColour(left))} wanted)");
        Check(ringed && ring.width >= 24f * sf && ring.xMin >= moneyRight - 1f && ring.xMax <= tipLeft + 1f && tipLeft > moneyRight
              && ring.yMin >= pill.yMin - 1f && ring.yMax <= pill.yMax + 1f && ring.xMin >= pill.xMin && ring.xMax <= pill.xMax
              && pill.xMin >= 0f && pill.yMin >= 0f && pill.xMax <= Screen.width && pill.yMax <= Screen.height,
            $"{how}: ...between the money and the tip, inside the pill: the money ends at {moneyRight:0}, the ring is {ring.xMin:0}-{ring.xMax:0} x {ring.yMin:0}-{ring.yMax:0} " +
            $"({ring.width / sf:0} px across at 1080p), the tip begins at {tipLeft:0}; the pill {pill.xMin:0}-{pill.xMax:0} x {pill.yMin:0}-{pill.yMax:0}");
        // A ring, not a disc: in the frame as drawn, the pixel at the ring's middle is the pill's green, not paper.
        yield return new WaitForEndOfFrame();
        Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
        Juice.PayRingOver(payer.transform, out _, out _, out Rect ringNow, out _, out _, out _, out _);
        Color middle = frame.GetPixel(Mathf.Clamp(Mathf.RoundToInt(ringNow.center.x * frame.width / (float)Mathf.Max(1, Screen.width)), 0, frame.width - 1),
                                      Mathf.Clamp(Mathf.RoundToInt(ringNow.center.y * frame.height / (float)Mathf.Max(1, Screen.height)), 0, frame.height - 1));
        Destroy(frame);
        float toGreen = Mathf.Abs(middle.r - UiSkin.BrandDeep.r) + Mathf.Abs(middle.g - UiSkin.BrandDeep.g) + Mathf.Abs(middle.b - UiSkin.BrandDeep.b);
        float toPaper = Mathf.Abs(middle.r - UiSkin.Paper.r) + Mathf.Abs(middle.g - UiSkin.Paper.g) + Mathf.Abs(middle.b - UiSkin.Paper.b);
        Check(ringNow.width > 0f && toGreen < toPaper,
            $"{how}: ...and it is a ring, not a disc: in the frame the pixel at its middle is #{ColorUtility.ToHtmlStringRGB(middle)} " +
            $"(the pill's green is #{ColorUtility.ToHtmlStringRGB(UiSkin.BrandDeep)}, paper #{ColorUtility.ToHtmlStringRGB(UiSkin.Paper)})");
        bool hearted = Juice.BadgeOver(payer.transform, out Rect heart);
        Juice.PayRingOver(payer.transform, out _, out _, out ringNow, out _, out _, out _, out _);
        Check(hearted && ringNow.width > 0f && !ringNow.Overlaps(heart),
            $"{how}: ...clear of the heart over their head (the heart {heart.xMin:0}-{heart.xMax:0} x {heart.yMin:0}-{heart.yMax:0}, the ring {ringNow.xMin:0}-{ringNow.xMax:0} x {ringNow.yMin:0}-{ringNow.yMax:0})" +
            (hearted ? "" : ": NO heart was up to judge it against"));
        // Round 3: the heart, the pay pill and a points pill up at one head are three things apart (the neighbour's points: the
        // customer's own wait for the money, below).
        bool payUp = Juice.PayPillOver(payer.transform, out Rect payNow, out float paySolid) && paySolid > .5f;
        bool pointsUp = Juice.ReviewPointsOver(neighbour.transform, out string neighbourSaid, out Rect pointsNow, out _, out _, out _, out bool pointsDrawnNow) && pointsDrawnNow;
        Juice.BadgeOver(payer.transform, out heart);
        Check(hearted && payUp && pointsUp && !payNow.Overlaps(pointsNow) && !heart.Overlaps(payNow) && !heart.Overlaps(pointsNow),
            $"{how}: with a heart, a pay pill and a points pill (\"{neighbourSaid}\", a neighbour's) up at one head, no one lies on another: the heart {Box(heart)}, " +
            $"the pay pill {Box(payNow)}, the points pill {Box(pointsNow)} (lifted {Juice.ReviewPillLift(neighbour.transform) * sf:0} px over the money)" +
            (payUp && pointsUp ? "" : $": NOT all up to judge (pay pill {(payUp ? "up" : "not up")}, points pill {(pointsUp ? "up" : "not up")})"));
        // The spoken line's plate is drawn over the juice (the barks' canvas is above it): said, not judged here (the plate and
        // the pay pill meeting is older than the ring).
        if (spoke && Barks.TryGetShown(payer.transform, out Barks.Shown line))
            Note($"{how}: the spoken line's plate is {line.band.xMin:0}-{line.band.xMax:0} x {line.band.yMin:0}-{line.band.yMax:0}: " +
                 (line.band.Overlaps(ringNow) ? "it lies over the ring in this photo" : "the ring is clear of it in this photo"));
        else Note($"{how}: no spoken line came up over the stand-in (it has no body to be heard): the photo has the heart only");
        bool said = Juice.ShowingOver(payer.transform, out _, out string words);
        Check(said && words.StartsWith("+$45", StringComparison.Ordinal) && words.Contains("+$9 tip"), $"{how}: ...and the pill says the money, then the tip: \"{OneLine(words)}\"");
        yield return Photo(photoRing);
        // The points wait for the money: watched every frame until the points are drawn.
        int watched = 0, together = 0;
        float goneAt = -1f, cameAt = -1f, until = Time.realtimeSinceStartup + 5f;
        string pointsSaid = "";
        while (Time.realtimeSinceStartup < until)
        {
            bool pay = Juice.PayPillOver(payer.transform, out Rect payBox, out float payAlpha) && payAlpha > .02f;
            bool points = Juice.ReviewPointsOver(payer.transform, out pointsSaid, out Rect pointsBox, out _, out _, out _, out bool pointsDrawn) && pointsDrawn;
            watched++;
            if (pay && points && payBox.Overlaps(pointsBox)) together++;
            if (!pay && goneAt < 0f) goneAt = Time.realtimeSinceStartup;
            if (points) { cameAt = Time.realtimeSinceStartup; break; }
            yield return null;
        }
        Check(cameAt >= 0f && goneAt >= 0f && together == 0 && watched > 1 && pointsSaid == "+2",
            $"{how}: the points follow the money and never sit on it: \"{pointsSaid}\" was drawn {(cameAt >= 0f && goneAt >= 0f ? cameAt - goneAt : 0f):0.00} s after the pay pill had gone " +
            $"({watched} frame(s) watched, {together} with one over the other; the beat is {Juice.ReviewBeat:0.0} s)");
        yield return Seconds(.4f);
        yield return Photo(photoFollow);

        // Round 3: this customer's review is left first and the pay comes in the same frame, so their own two pills are up
        // together (in play a customer's points wait for their money; here they cannot: the pay pill is made after).
        CustomerBrain plain = StandIn("No tip", headB, patience);
        SaveManager.Instance.RecordReview(plain, Verdicts[1].facts);
        Juice.Money(plain.transform, 6, 0);
        lastRing = Juice.LastPayRing;
        yield return Until(() => Juice.PayPillOver(plain.transform, out _, out float solid) && solid > .5f, 2f, $"{how}: a pay with no tip comes up over its customer");
        yield return Seconds(.35f);
        bool plainUp = Juice.ShowingOver(plain.transform, out _, out string plainWords);
        Check(plainUp && plainWords == "+$6" && lastRing < 0f && !Juice.PayRingOver(plain.transform, out _, out _, out _, out _, out _, out _, out _),
            $"{how}: no tip, no ring: the pill says \"{OneLine(plainWords)}\" and nothing else (the customer had {plain.PatienceFraction:P0} left: with no tip there is nothing for a ring to explain)");
        bool ownPay = Juice.PayPillOver(plain.transform, out Rect ownPayBox, out float ownSolid) && ownSolid > .5f;
        bool ownPoints = Juice.ReviewPointsOver(plain.transform, out string ownSaid, out Rect ownPointsBox, out _, out _, out _, out bool ownDrawn) && ownDrawn;
        Check(ownPay && ownPoints && ownSaid == "+1" && !ownPayBox.Overlaps(ownPointsBox),
            $"{how}: with a pay pill and a points pill up over the same person, their boxes do not overlap: the pay pill {Box(ownPayBox)}, the points pill \"{ownSaid}\" {Box(ownPointsBox)} " +
            $"(lifted {Juice.ReviewPillLift(plain.transform) * sf:0} px over the money)" + (ownPay && ownPoints ? "" : ": NOT both up to judge"));
        yield return Photo(photoEmpty);
        yield return Seconds(1f);
    }

    static string Box(Rect r) => $"{r.xMin:0}-{r.xMax:0} x {r.yMin:0}-{r.yMax:0}";

    // The point <pixels> to the right of <point> on the screen, at the same depth.
    static Vector3 Aside(Camera cam, Vector3 point, float pixels)
    {
        Vector3 s = cam.WorldToScreenPoint(point);
        return cam.ScreenToWorldPoint(new Vector3(s.x + pixels, s.y, s.z));
    }

    // A stand-in customer: a brain on a switched-off object (the HUD lab's own way: nothing of it runs), its head's point at
    // <head> (a body with nothing drawn has its head's point 2.15 m over it: Barks.HeadPoint), <patience> of its wait left.
    CustomerBrain StandIn(string name, Vector3 head, float patience)
    {
        if (pointFixture == null) { pointFixture = new GameObject("Juice check stand-ins"); pointFixture.SetActive(false); }
        var go = new GameObject("Stand-in " + name);
        go.transform.SetParent(pointFixture.transform, false);
        go.transform.position = head - Vector3.up * 2.15f;
        var brain = go.AddComponent<CustomerBrain>();
        var identity = go.AddComponent<CustomerIdentity>();
        identity.SetupWalkIn(null, name);
        SetField(brain, "identity", identity);
        SetField(brain, "state", CustomerBrain.State.Waiting);
        SetField(brain, "serviceMax", 100f);
        SetField(brain, "patienceLeft", Mathf.Clamp01(patience) * 100f);
        SetField(brain, "record", new Job { kind = JobKind.Repair, deviceName = "Phone", faultDescription = "Cracked Screen" });
        pointStandIns.Add(go);
        return brain;
    }

    void ClearPointStandIns()
    {
        foreach (GameObject go in pointStandIns) if (go != null) Destroy(go);
        pointStandIns.Clear();
    }

    static void SetField(object owner, string name, object value)
    {
        for (Type type = owner.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, Any);
            if (field != null) { field.SetValue(owner, value); return; }
        }
    }

    // 12. THE GRAMMAR (D9 A: "one shape and one sound per event", "no two rows alike"): every moment by name, no two alike in shape or
    // in sound; this lab's moments happened by name; and each moment's sound is its own in the bank (Fixit Fidget › Sound › Juice
    // sounds): its own cue with a file, never the same file at the same pitch as another moment's or as the cue it borrowed from.
    void TheGrammar()
    {
        Juice.Row[] rows = Juice.Grammar;
        Check(rows.Select(r => r.moment).Distinct().Count() == rows.Length && rows.Select(r => r.shape).Distinct().Count() == rows.Length
              && rows.Select(r => string.Join("+", r.sounds)).Distinct().Count() == rows.Length,
            $"the juice grammar: {rows.Length} moments, no two alike in shape or sound (" + string.Join("; ", rows.Select(r => $"{r.moment}: {string.Join(" + ", r.sounds)}")) + ")");
        foreach (string m in new[] { Juice.MomentFixed, Juice.MomentDone, Juice.MomentServed, Juice.MomentLesson, Juice.MomentLanded })
            Check(Juice.MomentCount(m) > 0, $"\"{m}\" happened in this lab, by name ({Juice.MomentCount(m)} time(s))");
        Note("the table's three moments (cups gathered, cups at the tray, table wiped) are the Clear the tables lab's (Days › Lab - Clear the tables (Day 3))");
        SoundPlayer player = SoundPlayer.Ensure();
        SoundBank bank = player != null ? player.Bank : null;
        if (bank == null) { Check(false, "the sound bank is there"); return; }
        List<string> missing = JuiceSounds.Picks.Where(p => !JuiceSounds.InTheBank(p.cue)).Select(p => p.cue).ToList();
        Check(missing.Count == 0, missing.Count == 0 ? $"each moment plays a file of its own from the CC0 bank ({JuiceSounds.Picks.Length} cues)"
            : $"the bank lacks the juice's files for {string.Join(", ", missing)} (run Fixit Fidget › Sound › Juice sounds - One sound per moment (bank))");
        var voices = new List<string>();
        var same = new List<string>();
        foreach (JuiceSounds.Pick p in JuiceSounds.Picks)
        {
            SoundBank.Cue cue = bank.Find(p.cue);
            if (cue == null || !cue.HasClips) continue;
            string voice = Voice(cue);
            voices.Add(voice);
            SoundBank.Cue source = bank.Find(p.from);
            if (source != null && source.HasClips && Voice(source) == voice) same.Add($"{p.cue} sounds as {p.from}");
        }
        Check(voices.Count == 0 || voices.Distinct().Count() == voices.Count && same.Count == 0,
            same.Count == 0 ? $"...no two the same file at the same pitch, and none the same as the cue it borrows from ({voices.Count} heard)"
                            : "...but some sound as another: " + string.Join("; ", same));
    }

    static string Voice(SoundBank.Cue cue) =>
        string.Join(",", cue.clips.Where(c => c != null).Select(c => c.name).OrderBy(n => n, StringComparer.Ordinal)) + "@" + cue.pitch.ToString("0.00");

    // The job's steps by the check's hand in the work's order (the Stations lab's hand): open it up and fix it while work is left,
    // then close it up; each piece is waited for until it lands in its place (or back on the device) before the next.
    IEnumerator ByHand(JobBase job)
    {
        // Call 3 (8 Nov 2026, Fix E3's request): the lab's whole-job hand takes the dust coat too (the coat's own passes are the
        // dirt lab's), so Grace's camera still ends "Fixed! · Perfect" here.
        DeviceGrime.WipeAll(job);
        for (int step = 0; step < 60 && job != null && !job.IsComplete; step++)
        {
            var parts = new List<Component>(job.GetComponentsInChildren<Component>());
            foreach (GameObject loose in job.LooseParts) if (loose != null) parts.AddRange(loose.GetComponentsInChildren<Component>());
            bool fixing = job.Quality < .999f;
            Component did = null;
            if (fixing)
            {
                ScrewTarget unscrew = parts.OfType<ScrewTarget>().FirstOrDefault(t => !t.GetComponent<Screw>().IsOut && t.CanInteract);
                RemovablePart lift = parts.OfType<RemovablePart>().FirstOrDefault(c => !c.IsRemoved && c.CanInteract);
                GrimeSpot grime = parts.OfType<GrimeSpot>().FirstOrDefault(g => g != null && !g.IsClean && g.CoveredBy == null);
                ReplaceablePart replace = parts.OfType<ReplaceablePart>().FirstOrDefault(p => p.CanInteract);
                if (unscrew != null) { unscrew.Activate(); did = unscrew; }
                else if (lift != null) { lift.Activate(); did = lift; }
                else if (grime != null) { grime.Scrub(100000f); did = grime; }
                else if (replace != null) { replace.Activate(); did = replace; }
            }
            else
            {
                RemovablePart refit = parts.OfType<RemovablePart>().FirstOrDefault(c => c.InWell && c.CanInteract);
                ScrewTarget rescrew = parts.OfType<ScrewTarget>().FirstOrDefault(t => t.GetComponent<Screw>().IsOut && t.CanInteract);
                if (refit != null) { refit.Activate(); did = refit; }
                else if (rescrew != null) { rescrew.Activate(); did = rescrew; }
            }
            float until = Time.realtimeSinceStartup + (did == null ? .3f : 4f);
            while (Time.realtimeSinceStartup < until && (did == null || !Landed(did))) yield return null;
            yield return Seconds(.1f);
        }
    }

    static bool Landed(Component did)
    {
        if (did == null) return true;
        BenchStage stage = BenchStage.Instance;
        switch (did)
        {
            case ScrewTarget target:
            {
                Screw screw = target.GetComponent<Screw>();
                return screw == null || !screw.IsBusy && !screw.Flying && (!screw.IsOut || screw.InCup && (stage == null || stage.InPlace(screw)));
            }
            case RemovablePart cover:
                return !cover.Flying && !cover.Popping && (cover.State == RemovablePart.CoverState.Seated || cover.InWell);
            case ReplaceablePart part:
                return part.IsReplaced && (stage == null || !stage.IsFlying(part));
            default:
                return true;
        }
    }

    // Everyone sitting down whose head is on screen, the middle of the view first.
    static List<NpcSeating> SittingInView(Camera cam)
    {
        var list = new List<NpcSeating>();
        if (cam == null) return list;
        foreach (NpcSeating s in FindObjectsByType<NpcSeating>())
        {
            if (s.Current != NpcSeating.Phase.Seated || s.Seat == null) continue;
            Vector3 v = cam.WorldToViewportPoint(Barks.HeadPointOf(s.transform));
            if (v.z > 0f && v.x > .08f && v.x < .92f && v.y > .12f && v.y < .85f) list.Add(s);
        }
        list.Sort((a, b) => FromMiddle(cam, a.transform).CompareTo(FromMiddle(cam, b.transform)));
        return list;
    }

    // Those still sitting (people come and go while the lab runs), topped up with anyone else sitting in view.
    static List<NpcSeating> StillSitting(List<NpcSeating> people, Camera cam)
    {
        var list = people.Where(s => s != null && s.Current == NpcSeating.Phase.Seated && s.Seat != null).ToList();
        foreach (NpcSeating s in SittingInView(cam)) if (!list.Contains(s)) list.Add(s);
        return list;
    }

    static float FromMiddle(Camera cam, Transform t)
    {
        Vector3 v = cam.WorldToViewportPoint(t.position);
        return new Vector2(v.x - .5f, v.y - .5f).sqrMagnitude;
    }

    static T Field<T>(object owner, string name) where T : class
    {
        if (owner == null) return null;
        for (Type type = owner.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, Any);
            if (field != null) return field.GetValue(owner) as T;
        }
        return null;
    }

    // ---------- waiting, photos and the report ----------

    IEnumerator Until(Func<bool> condition, float seconds, string what)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!Safe(condition) && Time.realtimeSinceStartup < until) yield return null;
        lastWait = Safe(condition);
        Check(lastWait, what + (lastWait ? "" : $" (gave up after {seconds:0} s)"));
    }

    static bool Safe(Func<bool> condition)
    {
        try { return condition(); }
        catch (Exception) { return false; }
    }

    static IEnumerator Seconds(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until) yield return null;
    }

    IEnumerator Photo(string name)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        ReviewScreen.Scan(shot, folder, name);   // Review 2: the words in this photo, measured (reads the shot only; never throws)
        photos++;
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(88));
        Destroy(shot);
    }

    void Check(bool ok, string what)
    {
        checks++;
        if (!ok) failures++;
        report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  {(ok ? "PASS" : "FAIL")}  {what}");
    }

    void Note(string what) => report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  note  {what}");

    static string Short(string line) => string.IsNullOrEmpty(line) ? "" : line.Length <= 90 ? line : line.Substring(0, 87) + "...";
    static string OneLine(string text) => (text ?? "").Replace("\n", " / ");
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    void Finish()
    {
        Juice.LabSteamOff = false;
        ClearPointStandIns();   // §13's stand-in customers
        if (pointFixture != null) Destroy(pointFixture);
        if (view != null && view.FirstPersonSelected) view.SetFirstPerson(false);   // §9 and §13 look in first person for a moment
        if (viewMoved && view != null) view.OrbitTo(viewWas.x, viewWas.y, viewWas.z);
        report.AppendLine();
        report.AppendLine($"{checks} checks, {failures} failed; {photos} photos; {Time.realtimeSinceStartup - started:0} s.");
        string text = report.ToString();
        try { File.WriteAllText(Path.Combine(folder, "report.txt"), text); }
        catch (Exception e) { Debug.LogWarning("[Juice check] Could not write the report: " + e.Message); }
        if (failures == 0) Debug.Log($"[Juice check] All {checks} checks passed. {folder}\n{text}");
        else Debug.LogError($"[Juice check] {failures} of {checks} checks FAILED. {folder}\n{text}");
        Destroy(gameObject);
    }
}
