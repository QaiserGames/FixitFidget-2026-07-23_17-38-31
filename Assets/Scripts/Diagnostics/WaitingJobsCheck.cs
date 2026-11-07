using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE FOUR THINGS TO DO WHILE WAITING, ONE LAB EACH (24 Oct 2026; Designer P's spec §2.2-§2.5 and §6.7, approved by him with
// his answers of 24 Oct). Fixit Fidget > Days > Lab - ... (WaitingJobsSteps) starts a lab session on the lab's own save (never
// his playtest save), the autopilot off: the lab is the player's hands, through the game's own calls.
//   * THE FIND GIVES WAY (Day 1; his p6): E on the thrift shelf flies the find to the bench's corner and opens the close-up; it
//     is half done (a spot cleaned, a screw out when it has one) when the day's first customer reaches the counter. Passes
//     when the close-up closes by itself within 1.5 s, the find's pieces stay where they were, the customer's device gets the
//     bench's main place (never the corner), and the find is finished after and goes back on its shelf.
//   * CLEAR THE TABLES (Day 3, a day with no guided visit, so the Now line's first quiet moment is at the open): a guest's used
//     cup on a table takes its seat until Ace clears it (the badge over it), the Now line offers it in a quiet moment ("Clear
//     the window table.", its pin over the table, nobody needing Ace), and Ace clears it in two trips (Round 4, his n8 a): a
//     press gathers its cups into one hand, he sets them down at the drinks machine's return tray (the seats free there), and a
//     hold back at the table wipes it (the badge comes down). The presses are a player's own (✕ on a pad: fix round 4).
//   * CHAT WITH A SEATED GUEST (Day 2): once the day's first customer is heard, a seated guest has a "…"; one press, they say
//     their line and the notebook learns its fact under who it's about; no conversation, nothing held. It asks for Day 2's
//     settled guests at the open (PatronSpawner.ForceOpeningGuests, put back after), as the real game seats them (26 Oct 2026).
//   * RESTOCK BY HAND (Day 2): the machine at 3, the back shelf's crate in one hand ("Take cups and beans"), put back with one
//     press, then "Refill the machine" on the machine fills it to 12 of each (from above, then in first person with a second
//     crate); two full hands get "Hands full"; an order is never refused while the shelf has stock.
//   * THE WAITING JOBS, MARKED (Day 3; Round 5, 7 Nov 2026): each waiting job wears a mark in the café while nobody needs Ace
//     (below).
// Report and photos: Logs/Days/waiting-<mode>-<time>/. The last console line: "[Waiting jobs] All N checks passed." or
// "[Waiting jobs] N of M checks FAILED. <folder>".
//
// 7 NOV 2026 (Round 5, Builder T; his D4 A and D14 A of 1 Nov). THE WAITING JOBS, MARKED (Fixit Fidget > Days > Lab - The waiting
// jobs, marked (Day 3)). His words: "I wouldn't know that now we can now work on other things" (N100); observer B: in 5 of 8 idle
// stretches a job was on offer and he took it twice. The plan: "make the waiting jobs visible, not written". Day 3 has all three
// (its find, its gossip, and a guest's cup the lab leaves): the day's first customer heard (today's teaching begun), then turned
// away with the café's arrivals held, so nobody needs Ace. From above and in first person, each job is marked once: the one the
// Now line names by its own ring (GuideMark), every other by a quiet ring (WaitingMarks), found in the photo's pixels (amber at
// its stroke, gone with the rings' canvas off for a frame); the find lit on its shelf (in first person its box is brighter with
// its lamp than without) and wearing its thrift tag; the table's mess badge; the gossip's "…" at the overhead size from above,
// drawn. Then somebody new reaches the counter: the quiet rings fade and the Now line is theirs.
// THE TABLES: with a second table's cup, one table is the Now line's and the other wears a quiet ring, none ringed twice; the second
// is then cleared by the game's own calls, his hands empty after (fix round 4), and the cups in his hands wear no quiet ring.
// THE FIND: fixed and back on its shelf, it is lit (in first person, in the pixels).
// THE CRATE: the back shelf's own stock stands on its top as H's sleeves and bags (one per RestockAdds, the last part-used), and it
// visibly goes down: 9 of each is a sleeve and a bag, the refill in hand takes them, put back they return, and from the machine's
// stand point in first person the shelf emptied changes the pixels. The first time the machine runs low the refill's card comes up
// once (RefillGuide, as Day 1's card), and the chip reads the two numbers, "Cups · Machine 3 · Shelf 37" (the lab's 40 of each),
// over "Refill from the back shelf". With the machine empty a refill says and pops "+12 cups, +12 beans".
//
// 7 NOV 2026 (Round 3; his playtest of 6 Nov). THE FIND:
//   * fix 3.12 (M15: "I accidentally grabbed the thrifted item and instead of actually cleaning the prop[er] item"): the customer's
//     repair taken, the find waits for it. The find on its corner and the shelf say whose comes first ("Grace's camera first"), as
//     a reason, neither outranks a thing that can be done, "Work on it" opens nothing; their device on the bench's main place, E
//     at the bench's stand point (the pad's ✕, from above) opens their device, never the find; their repair handed back by the
//     game's own hand-back, the find is offered again (the café's arrivals held meanwhile, anyone else at the counter turned away);
//   * fix 3.9 (M17: "it just leaves a checkmark, like random... What do I do?"): the tick's word is "Done · sells at closing · $55"
//     (from above once the view has landed, and in first person, as before); the fixed find has its paper price card ("$55 ·
//     tonight"), its words left off from above (they'd be under the 22 px floor) and drawn when Ace has walked up to the crate in
//     first person (22 px to the em or more); E on the fixed find says the tick's word as information, and Ace says it.
// THE CRATE (his a3): E on the back shelf says what the refill brings, "Refill: +9 cups, +9 beans"; with H's models wired (Props
// 2) the crate in hand is the sleeve of cups and the bag of beans.
//
// 2 NOV 2026 (Round 2, N103: "there's just a check mark on there. I wonder what the check mark's for"). THE FIND, fixed and back
// on its shelf: the tick has its word beside it, "Sells tonight · $55" with the find's own sale, from above and in first person
// (the view turned onto the tick), inside the screen and never over the tick (ThriftShelf).
//
// 1 NOV 2026 (his playtest). THE FIND: after the give-way, "Work on it" is pressed while the customer still waits at the counter
// (N170: it opened the close-up for one frame and shut it, twice, with no word): the find on its corner says why instead
// ("Grace is waiting at the counter", a reason, not a button), nothing opens, and Ace said so as it gave way. THE CRATE: with
// it in hand, every target on the machine is swept (the six cup pads, the six paddles, the stack, the return, the housing):
// each takes it ("Refill the machine"), none sends him to the back shelf (N175: "Where do I put it?"), the machine's own line
// says the same in first person, and a paddle refills it with the moment's words ("+9 cups, +9 beans").
// ROUND 1 (1 Nov 2026, his D16): the stack gave a second cup only when an order needed one; ROUND 3 (his N1 a): the stack gives a
// second cup any time (two presses fill both hands), and the return takes a hold ("Hold to put the cup back": a tap keeps the
// cup; FinishHold is the deed).
// 2 NOV 2026 (the fix round: Round 0's run on his Mac, 3 of 21 failed). THE CRATE'S SWEEP IS WHAT A PLAYER CAN AIM AT, IN EACH VIEW.
// It had swept every Interactable under the station, so it counted things nobody aims at (the nozzle selection, Round 1's: no
// collider, and PlayerInteractor gives it only with an empty cup and no crate in hand) beside the ones a player does. Now:
//   * the spots are found as the game finds them (MachineSpots): the crosshair's ray (first person, the drinks close-up) and E's
//     reach from above meet the machine's COLLIDERS, each giving the Interactable nearest up its parents: the six cup pads, the
//     six paddles, the stack, the return (Round 1: no aim help onto it, but the crosshair lands where the thumb puts it) and the
//     housing (CrateTaker); from above, the machine's own offer too (StationCloseUp, the drinks close-up's E, within 1.5 m of
//     the stand point). The offer said "Prepare drinks" with the crate in hand, and opened the close-up: a real fault, fixed in
//     the game (StationCloseUp: it refills now), and the sweep keeps catching it;
//   * FROM ABOVE, E as he sees it (the HUD's prompt) at the stand point and at the offer's far edge, where the housing is out of
//     E's reach and the offer is E: "Refill the machine", and ✕ there refills with one press, no close-up;
//   * FIRST PERSON, with a second crate: the crosshair on every spot it can meet from the stand point, the machine's own line
//     "✕ Refill the machine" on each; the aim help's targets have the paddles (the selection is off with the crate) and never
//     the return; then on a paddle (his playtest's "No beans: refill from the back shelf" spot), ✕ refills.
// The lab's own fault: it moved Ace to the stand point as it is, and the stand point is on the floor (y 0.00 in the scene), Ace's
// origin his middle: buried a metre deep, his eye under the counter, the crosshair met nothing on the machine ("the crosshair on a
// paddle ... gave up after 2 s"; the machine's line "", never shown). Ace now stands with his feet on it (PutAce), and the lab
// aims from the view's own eye once the camera has finished its blend (AfterBlend), as the stations lab does.
// ---------------------------------------------------------------------------
public sealed class WaitingJobsCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.Days.WaitingJobs.Check";
    public const string ModeKey = "FixitFidget.Days.WaitingJobs.Mode";
    public enum Mode { Find, Table, Chat, Refill, Marks }
    public Mode mode = Mode.Find;

    protected override string Title => $"The things to do while waiting: {Words(mode)} - play check";
    protected override string Tag => "[Waiting jobs]";

    public static string Words(Mode m) => m switch
    {
        Mode.Find => "the find gives way",
        Mode.Table => "clear the tables",
        Mode.Chat => "chat with a seated guest",
        Mode.Marks => "the waiting jobs, marked",
        _ => "restock by hand",
    };

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        int asked = PlayerPrefs.GetInt(ModeKey, 0);
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.DeleteKey(ModeKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Waiting jobs] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Waiting jobs check (this Play session only)");
        var check = go.AddComponent<WaitingJobsCheck>();
        check.mode = Enum.IsDefined(typeof(Mode), asked) ? (Mode)asked : Mode.Find;
        check.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Days",
            $"waiting-{check.mode.ToString().ToLowerInvariant()}-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    PlayerCarry carry;
    PlayerInteractor player;
    DayOneGuideUI guide;
    bool forcedGuests, forcedGuestsWas;   // 26 Oct 2026 (Mac run fix): the chat lab's ask for settled guests, put back after
    // 2 Nov 2026: the view the restock lab found (it looks from above, then in first person), put back however it ends.
    CafeViewMode viewTaken;
    bool viewWasFirstPerson;
    // 7 Nov 2026 (fix 3.12): the café's own arrivals, held while the find lab hands a repair back, put back however it ends.
    CustomerSpawner heldSpawner;
    bool spawnerWas = true;

    // 26 Oct 2026 (Mac run fix): the settled guests' switch is static, so it goes back to what it was when the check ends.
    protected override void Restore()
    {
        if (forcedGuests) PatronSpawner.ForceOpeningGuests = forcedGuestsWas;
        forcedGuests = false;
        if (viewTaken != null && viewTaken.FirstPersonSelected != viewWasFirstPerson) viewTaken.SetFirstPerson(viewWasFirstPerson);
        viewTaken = null;
        if (heldSpawner != null) heldSpawner.enabled = spawnerWas;
        heldSpawner = null;
        // 7 Nov 2026 (Round 5): a lamp or a canvas switched off for a photo's frame is back on, however the check ends.
        WaitingMarks.LabLampOff = false;
        if (WaitingMarks.RingsCanvas != null) WaitingMarks.RingsCanvas.enabled = true;
    }

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver
                                 && PlayerCarry.Current != null && CafeLabDirector.Instance != null, 30f, "the lab's day is open");
        if (!lastWait) yield break;
        carry = PlayerCarry.Current;
        player = carry.GetComponent<PlayerInteractor>();
        guide = FindAnyObjectByType<DayOneGuideUI>();
        Check(player != null, "Ace is in the café");
        Check(!CafeLabDirector.Instance.Autopilot, "the autopilot is off: the lab is the player's hands");
        Note($"Day {DayClock.Instance.Day}: {Words(mode)}.");
        switch (mode)
        {
            case Mode.Find: yield return FindGivesWay(); break;
            case Mode.Table: yield return ClearTheTables(); break;
            case Mode.Chat: yield return ChatWithAGuest(); break;
            case Mode.Marks: yield return TheWaitingJobsMarked(); break;
            default: yield return RestockByHand(); break;
        }
    }

    // ---------- the find gives way (his p6) ----------

    IEnumerator FindGivesWay()
    {
        ThriftShelf shelf = null;
        yield return Until(() => (shelf = ThriftShelf.Instance) != null && shelf.Find != null && shelf.OnTheShelf, 10f,
            "today's thrift find is on its shelf by the bench (Fixit Fidget > Days > Props 1 and Thrift 1)");
        if (!lastWait) yield break;
        JobBase find = shelf.Find;
        ItemSlotArea bench = FindObjectsByType<ItemSlotArea>(FindObjectsInactive.Exclude).FirstOrDefault(a => a.SideSlot != null);
        Check(bench != null, "the bench has its corner for the find (the side slot)");
        if (bench == null) yield break;
        CafeLabDirector.Instance.MoveAce(bench.transform.position + bench.transform.forward * .9f, bench.transform.eulerAngles.y + 180f);
        yield return Seconds(.3f);
        Check(shelf.IsAvailable && shelf.Prompt == "Work on your thrift " + shelf.Thing, $"E on the shelf: \"{shelf.Prompt}\"");
        shelf.Interact(player);
        yield return Until(() => shelf.InTheCloseUp, 3f, "the find flies to the bench's corner and the close-up opens");
        // 26 Oct 2026 (integration): why not, when it doesn't (his Mac's afternoon run missed it once; the morning's passed).
        if (!lastWait)
        {
            ItemInspector whyInspector = ItemInspector.Instance;   // (named apart from the method's own "item" below: CS0136)
            ItemInteractable whyItem = find != null ? find.GetComponentInChildren<ItemInteractable>() : null;
            Note($"...why not: on the bench's corner {shelf.OnTheCorner}; its item on the bench {(whyItem != null && whyItem.OnBench)}; " +
                 $"the close-up holds {(whyInspector == null ? "(no inspector)" : whyInspector.FocusedItem != null ? whyInspector.FocusedItem.name : "nothing")}; " +
                 $"time scale {Time.timeScale:0.##}; the day over {(DayClock.Instance != null && DayClock.Instance.DayOver)}");
        }
        if (!lastWait) yield break;
        Check(bench.Holds(find) && shelf.OnTheCorner, "it sits on the bench's own corner, outside the customers' places");

        // Half done: a spot cleaned, and a screw out when it has one (its pieces must stay in their cups).
        GrimeSpot spot = find.GetComponentsInChildren<GrimeSpot>().FirstOrDefault();
        if (spot != null) spot.Scrub(1e6f);
        ScrewTarget screw = find.GetComponentsInChildren<ScrewTarget>().FirstOrDefault();
        if (screw != null) screw.Activate();
        yield return Seconds(1.5f);
        var pieces = find.DetachedParts.Where(p => p != null).Select(p => (part: p, at: p.transform.position)).ToList();
        Check(!find.IsFinished && (spot != null || screw != null), $"the find is half done ({(spot != null ? "a spot cleaned" : "")}" +
              $"{(screw != null ? (spot != null ? ", " : "") + "a screw out" : "")}; {pieces.Count} piece(s) off it)");
        yield return Photo("01-the-find-half-done");

        // The day's first customer reaches the counter: the close-up closes by itself within 1.5 s.
        yield return Until(() => Downtime.AtTheCounter != null, 45f, "the day's first customer reaches the counter");
        if (!lastWait) yield break;
        float reached = Time.time;
        CustomerBrain customer = Downtime.AtTheCounter;
        yield return Until(() => !shelf.InTheCloseUp, 3f, "the close-up closes by itself");
        float took = Time.time - reached;
        Check(took <= 1.5f, $"the close-up closed {took:0.00} s after {customer.CustomerName} reached the counter (within 1.5 s)");
        Check(shelf.GaveWayToday == 1, $"it gave way once ({shelf.GaveWayToday})");
        Check(pieces.All(p => p.part != null && (p.part.transform.position - p.at).magnitude < .002f) && find.DetachedParts.Count(p => p != null) == pieces.Count,
            $"the find's {pieces.Count} piece(s) stay where they were, in their cups");
        Check(shelf.OnTheCorner && !find.IsFinished, "the find waits on its corner as it was");
        // 1 Nov 2026 (N170): Ace said so as it gave way, in his own voice.
        string said = Barks.TryGetShown(player.transform, out Barks.Shown aceSaid) ? aceSaid.text : "";
        Check(said == ThriftShelf.GaveWayWords(customer, shelf.Thing), $"Ace says why for a moment: \"{said}\"");
        yield return Photo("02-the-find-gives-way");

        // 1 Nov 2026 (N170: "I can't work on it. Alright, that's a bug. Won't let me work."): "Work on it" while the customer still
        // waits at the counter. The find on its corner says why instead of offering, the press opens nothing (no one-frame open:
        // the give-way count stays at one), and the shelf's E would say the same.
        ItemInteractable corner = find.GetComponentInChildren<ItemInteractable>();
        string reason = ThriftShelf.WaitingWords(customer);
        Check(Downtime.AtTheCounter == customer && corner != null && corner.IsAvailable && corner.Prompt == reason && corner.PromptIsReason,
            $"while {customer.CustomerName} waits at the counter the find on its corner says why, as a reason: \"{(corner != null ? corner.Prompt : "")}\"");
        Check(shelf.Prompt == reason && shelf.PromptIsReason, $"...and the shelf's E would say the same: \"{shelf.Prompt}\"");
        bool opened = corner != null && player.WorkOn(corner);
        if (corner != null) corner.Interact(player);
        yield return Frames(10);
        Check(!opened && !shelf.InTheCloseUp && shelf.GaveWayToday == 1 && shelf.OnTheCorner,
            $"\"Work on it\" opens nothing while they wait (opened {opened}, in the close-up {shelf.InTheCloseUp}, gave way {shelf.GaveWayToday} time(s))");
        if (player.Focused is ItemInteractable focusedFind && focusedFind.Job == find)
            Check(player.CurrentPrompt == reason && player.PromptIsReason && player.WorkPrompt == "",
                $"E on the find from above: the reason, flagged as one, and no second verb: \"{player.CurrentPrompt}\" / \"{player.WorkPrompt}\"");
        else Note($"E isn't on the find from where Ace stands (on \"{(player.Focused != null ? player.Focused.name : "nothing")}\"): the interactor's line isn't checked");
        yield return Photo("02b-work-on-it-while-they-wait");

        // The customer's device: the bench's main place, never the corner.
        customer.HearIntake();
        if (customer.CanAcceptJob) customer.AcceptJob();
        yield return Until(() => customer.ActiveJob != null, 6f, $"{customer.CustomerName}'s device is taken in");
        JobBase theirs = customer.ActiveJob;
        if (theirs != null)
        {
            Transform place = bench.ClaimSlot(theirs);
            Check(place != null && place != bench.SideSlot, $"{customer.CustomerName}'s device gets one of the bench's main places, not the find's corner");
            bench.ReleaseSlot(theirs);
        }

        // 7 Nov 2026 (Round 3, fix 3.12): their repair comes first; the find is offered again once it's handed back.
        if (theirs != null) yield return TheirRepairFirst(shelf, find, bench, customer, theirs);
        else Note("no device was taken in: the find waiting for their repair isn't checked");

        // The find is finished after, and goes back on its shelf.
        ItemInteractable item = find.GetComponentInChildren<ItemInteractable>();
        Check(item != null && player.WorkOn(item), "the find opens again from its corner");
        yield return Until(() => shelf.InTheCloseUp, 3f, "back in the close-up");
        if (screw != null) screw.Activate();   // the screw back in
        yield return Seconds(1f);
        CafeLabDirector.FinishByHand(find);
        yield return Until(() => find != null && find.IsFinished, 6f, "the find is finished (the labs' hand)");
        if (ItemInspector.Instance != null) ItemInspector.Instance.CancelInspection();
        yield return Until(() => shelf.Finished && shelf.OnTheShelf, 4f, "fixed, it goes back on the shelf (with its tick): it sells tonight");
        Check(Downtime.Today.findsFinished == 1, $"one find finished today ({Downtime.Today.findsFinished})");
        yield return Photo("03-the-find-back-on-its-shelf");

        // 2 Nov 2026 (Round 2, N103: "there's just a check mark on there. I wonder what the check mark's for ... I have no idea"):
        // the tick has its word beside it, the find's own sale tonight (a finished find is Perfect: all of its price), from above
        // and in first person, inside the screen and never over the tick.
        // Fix round 3 (the merged run of 2 Nov, 00:18, photo 03b): checked 0.1 s after the find landed, the view was still handing
        // back from the close-up. The close-up's camera goes back to its rest by the bench, looking south (CM_InspectCam under
        // "03 - repair work area", turned 180°), and eases to the overhead, which looks north; 0.4 s in it looked west over West
        // Street, so the tick itself was off the screen (its middle at x 2352 of 1920), and its word with it (2076-2312). That
        // tested the camera's blend, not the word: a player reads the word once the view has landed. So the view lands first, from
        // above as the player is, and the check says whether the tick itself is on the screen before it judges the word.
        CafeViewMode findView = player.GetComponent<CafeViewMode>();
        bool findViewWas = findView != null && findView.FirstPersonSelected;
        if (findViewWas) findView.SetFirstPerson(false);
        yield return AfterBlend();
        yield return SellsWordBesideTheTick(shelf, "from above", "03b-sells-tonight-from-above");
        yield return TheFixedFind(shelf, find);   // 7 Nov 2026 (fix 3.9): its price card, and E on it
        if (findView != null)
        {
            if (!findView.FirstPersonSelected) findView.SetFirstPerson(true);
            yield return AfterBlend();
            if (findView.WalkingFirstPerson) yield return LookAt(findView, shelf.TickPoint);
            yield return Seconds(.4f);
            yield return SellsWordBesideTheTick(shelf, "in first person", "03c-sells-tonight-first-person");
            if (findView.WalkingFirstPerson) yield return TheWordGoesWithItsTick(findView, shelf);
            else Note("in first person the view can't be turned here: the word at the screen's edges isn't checked");
            yield return TheTagUpClose(findView, shelf);   // 7 Nov 2026 (fix 3.9): walked up to the crate, its words read
            yield return TheFindLit(findView, shelf);      // 7 Nov 2026 (Round 5, D4 A): lit on its shelf, in the pixels
            if (findView.FirstPersonSelected != findViewWas) { findView.SetFirstPerson(findViewWas); yield return AfterBlend(); }
        }
        else Note("Ace has no view to turn: the tick's word in first person isn't checked");
    }

    // Fix round 3 (2 Nov 2026): the word goes with its tick (ThriftShelf.PlaceSells). The view turned so the tick is just past the
    // screen's right edge, then its left: the word must not come on alone at the edge (placed to the tick's left when the right
    // has no room, or to its right, it would have). Then back onto the tick, and the word is back.
    IEnumerator TheWordGoesWithItsTick(CafeViewMode view, ThriftShelf shelf)
    {
        Camera eye = Camera.main;
        if (eye == null) { Note("no camera on screen: the word at the screen's edges isn't checked"); yield break; }
        Vector2 onTick = AimAssist.Angles(view.EyePoint, shelf.TickPoint);
        // From half the view's width (in degrees) the view turns on, 3° a step, until the tick is just past the edge (30 px or so:
        // the tick wholly off, its word, beside it, still within reach of the screen). Looking down at the tick, a turn moves it
        // across the screen less than the angle says, so it is found by turning, not worked out. Unity's yaw: less turns the
        // view left, so the tick goes off to the right.
        float halfWide = Mathf.Atan(Mathf.Tan(eye.fieldOfView * .5f * Mathf.Deg2Rad) * eye.aspect) * Mathf.Rad2Deg;
        foreach (float sign in new[] { -1f, 1f })
        {
            string side = sign < 0f ? "right" : "left";
            bool tickUp = false, past = false;
            Vector2 tickAt = default;
            for (float turn = halfWide; turn <= 120f && !past; turn += 3f)
            {
                view.LookTo(onTick.x + sign * turn, onTick.y);
                yield return Frames(2);
                tickUp = Juice.MarkShowing(shelf.TickBadge, out tickAt);
                past = tickUp && (sign < 0f ? tickAt.x > Screen.width + 30f : tickAt.x < -30f);
            }
            yield return Frames(2);   // the word's own pass after the last turn
            Rect word = shelf.SellsOnScreen;
            Check(past && !shelf.SellsShowing,
                $"the view turned so the tick is just past the screen's {side} edge (its middle at x {tickAt.x:0} of {Screen.width}{(tickUp ? "" : ", not up")}): " +
                (shelf.SellsShowing ? $"its word is still drawn, alone, at {word.xMin:0}-{word.xMax:0}" : "its word goes with it"));
        }
        yield return LookAt(view, shelf.TickPoint);
        yield return Seconds(.2f);
        Check(shelf.SellsShowing && shelf.SellsLabel == ThriftShelf.SellsWords(shelf.SaleTonight),
            $"...and turned back onto the tick, the word is back beside it (\"{shelf.SellsLabel}\")");
    }

    // 7 Nov 2026 (Round 3, fix 3.12; his playtest of 6 Nov, M15: "I accidentally grabbed the thrifted item and instead of actually
    // cleaning the prop[er] item, which I should not have been done."; his log: the watch's close-up ran start to finish while
    // Deshawn's accepted phone waited). The customer's repair taken, the find waits for it: the find on its corner and the shelf say
    // whose comes first, as a reason, neither outranks a thing that can be done, and "Work on it" opens nothing. Their device set on
    // the bench's main place (as "Set down" puts it there), E at the bench's stand point from above, pressed as a player presses it
    // (the pad's ✕), opens their device, never the find: the find's corner is 0.1 m nearer that stand point than the main place.
    // Their repair done (the labs' hand) and handed back (the game's own hand-back), nobody is waited for and the find is offered
    // again. The café's own arrivals are held from here (Restore puts them back); anyone already on the way who reaches the counter
    // is turned away, so the find's turn can come.
    IEnumerator TheirRepairFirst(ThriftShelf shelf, JobBase find, ItemSlotArea bench, CustomerBrain customer, JobBase theirs)
    {
        heldSpawner = FindAnyObjectByType<CustomerSpawner>();
        if (heldSpawner != null)
        {
            spawnerWas = heldSpawner.enabled;
            heldSpawner.enabled = false;
        }
        yield return Until(() => Downtime.AtTheCounter != customer, 3f, $"{customer.CustomerName} has been heard: no longer waiting at the counter");
        ItemInteractable corner = find.GetComponentInChildren<ItemInteractable>();
        string device = DayOneGuideUI.ShortDevice(theirs.Record != null ? theirs.Record.Subject : "");
        string first = ThriftShelf.WaitingWords(customer);
        Check(ThriftShelf.CustomerWaiting == customer && first.EndsWith(device + " first") && first.Contains(customer.CustomerName),
            $"while {customer.CustomerName}'s {device} waits, the find waits for it: \"{first}\"");
        bool cornerSays = corner != null && corner.IsAvailable && corner.Prompt == first && corner.PromptIsReason;
        Check(cornerSays, $"the find on its corner says so, as a reason: \"{(corner != null ? corner.Prompt : "")}\"");
        Check(shelf.Prompt == first && shelf.PromptIsReason, $"...and the shelf's E would say the same: \"{shelf.Prompt}\"");
        yield return Frames(2);   // the shelf sets its own priority in its Update
        Check(corner != null && corner.Priority < 0 && shelf.Priority < 0,
            $"neither outranks a thing that can be done (the find {(corner != null ? corner.Priority : 0)}, the shelf {shelf.Priority}; the bench's own things 0)");
        bool opened = corner != null && player.WorkOn(corner);
        if (corner != null) corner.Interact(player);
        yield return Frames(5);
        Check(!opened && !shelf.InTheCloseUp, $"\"Work on it\" opens nothing while their {device} waits (opened {opened}, in the close-up {shelf.InTheCloseUp})");
        yield return Photo("02c-their-repair-first");

        // Their device on the bench's main place, Ace at the bench's stand point, from above (there E's reach and priority decide;
        // in first person the crosshair does).
        CafeViewMode view = player.GetComponent<CafeViewMode>();
        bool viewWas = view != null && view.FirstPersonSelected;
        if (viewWas) { view.SetFirstPerson(false); yield return AfterBlend(); }
        ItemSlotArea intake = IntakeShelf.Instance != null ? IntakeShelf.Instance.GetComponent<ItemSlotArea>() : null;
        if (intake != null) intake.ReleaseSlot(theirs);
        Transform main = bench.ClaimSlot(theirs);
        Check(main != null && main != bench.SideSlot, $"{customer.CustomerName}'s {device} on the bench's main place");
        if (main == null) yield break;
        PlacementJitter.Apply(theirs, main, 0f, 0f);
        Transform stand = player.BenchStation != null ? player.BenchStation.StandPoint : null;
        if (stand != null) PutAce(stand.position, stand.eulerAngles.y);
        else Note("no bench stand point: Ace stays where he is");
        yield return Seconds(.5f);
        // Round 3's bench opens itself when a device lands on the mat (Builder B): if it did, that was their device, never the find.
        if (ItemInspector.Instance != null && ItemInspector.Instance.IsHoldingItem)
        {
            Check(ItemInspector.Instance.FocusedItem == theirs, $"the bench opened itself on their {device}, not the find");
            ItemInspector.Instance.CancelInspection();
            yield return Seconds(.6f);
        }
        Interactable onE = player.Focused;
        Check(onE is ItemInteractable onTheMat && onTheMat.Job == theirs,
            $"from above at the bench's stand point E is their {device}'s (\"{RecapPhone.Plain(player.CurrentPrompt)}\"), not the find's (E on {Spot(onE)})");
        PlugInPad("Waiting jobs find lab pad");
        yield return Frames(3);
        yield return PadPress(UnityEngine.InputSystem.LowLevel.GamepadButton.South);
        yield return Until(() => ItemInspector.Instance != null && ItemInspector.Instance.IsHoldingItem, 3f, "✕ at the bench's stand point opens a close-up");
        JobBase inView = ItemInspector.Instance != null ? ItemInspector.Instance.FocusedItem : null;
        Check(inView == theirs, $"...on their {device}, never the find (the close-up holds {(inView != null ? inView.name : "nothing")})");
        yield return Photo("02d-e-opens-their-device");
        if (ItemInspector.Instance != null && ItemInspector.Instance.IsHoldingItem) ItemInspector.Instance.CancelInspection();
        yield return Seconds(.6f);

        // Their repair done and handed back: nobody is waited for, and the find is offered again.
        CafeLabDirector.FinishByHand(theirs);
        yield return Until(() => theirs != null && theirs.IsComplete && theirs.CanHandBack, 6f, $"{customer.CustomerName}'s {device} is done (the labs' hand)");
        bench.ReleaseSlot(theirs);
        bool inHand = theirs != null && carry.TryPickUp(theirs);
        yield return Until(() => customer.JobReady, 15f, $"...in Ace's hand ({(inHand ? "picked up" : "NOT picked up")}), and {customer.CustomerName} ready to take it back");
        if (customer.JobReady) customer.CompleteJob();
        float until = Time.realtimeSinceStartup + 25f;
        while (ThriftShelf.CustomerWaiting != null && Time.realtimeSinceStartup < until)
        {
            CustomerBrain next = ThriftShelf.CustomerWaiting;
            if (next != customer && next.CanHearIntake) next.HearIntake();
            if (next != customer && next.CanRefuse) next.RefuseJob();
            yield return null;
        }
        CustomerBrain still = ThriftShelf.CustomerWaiting;
        Check(still == null, $"{customer.CustomerName}'s {device} handed back: nobody is waited for" +
            (still != null ? $" ({still.CustomerName} still is: \"{ThriftShelf.WaitingWords(still)}\")" : ""));
        bool offered = corner != null && corner.IsAvailable && !corner.PromptIsReason && corner.Prompt.StartsWith("Work on") && corner.Priority >= 0;
        Check(offered, $"the find on its corner is offered again: \"{(corner != null ? corner.Prompt : "")}\"");
        if (view != null && view.FirstPersonSelected != viewWas) { view.SetFirstPerson(viewWas); yield return AfterBlend(); }
    }

    // 7 Nov 2026 (Round 3, fix 3.9; his playtest of 6 Nov, M17: "whenever I'm done with the thrifted item, it just leaves a
    // checkmark, like random... What do I do?"): the fixed find has its paper price card ("$55 · tonight") by it on the shelf; from
    // above its words are left off (they'd be under the HUD's 22 px floor, a smudge); E on the fixed find says the tick's word, as
    // information, and the press has Ace say it.
    IEnumerator TheFixedFind(ThriftShelf shelf, JobBase find)
    {
        int sale = shelf.SaleTonight;
        yield return Until(() => shelf.PriceTagShowing, 2f, "the fixed find has its paper price card on the shelf");
        // 7 Nov 2026 (G, Round 3's 3.5): the card is the fixed find's one tag; the thrift tag stands aside (a frame for its LateUpdate).
        yield return Frames(2);
        JobMarker findTag = find.GetComponentInChildren<JobMarker>(true);
        Check(findTag == null || !findTag.TagShowing, "...and the find wears one tag: the thrift tag stands aside for the card");
        if (lastWait)
        {
            float apart = Vector3.Distance(shelf.PriceTagPoint, find.transform.position);
            Check(shelf.PriceTagText == ThriftShelf.TagText(sale) && apart < .2f,
                $"...\"{ThriftShelf.TagWords(sale)}\" on it (\"{NoteSubjects.Plain(shelf.PriceTagText).Replace("\n", " / ")}\"), {apart * 100f:0} cm from the find");
            Check(!shelf.PriceTagWordsShowing || shelf.PriceTagEmPx >= ThriftShelf.TagWordsFromPx,
                $"from above its words are {(shelf.PriceTagWordsShowing ? "drawn" : "left off")} ({shelf.PriceTagEmPx:0.#} px to the em; drawn only at {ThriftShelf.TagWordsFromPx:0} or more)");
        }
        Check(shelf.IsAvailable && shelf.Prompt == ThriftShelf.SellsWords(sale) && shelf.PromptIsReason,
            $"E on the fixed find: its line is the tick's word, as information: \"{shelf.Prompt}\"");
        int saidBefore = shelf.DoneSaidToday;
        shelf.Interact(player);
        yield return Frames(3);
        string aceSays = Barks.TryGetShown(player.transform, out Barks.Shown done) ? done.text : "";
        Check(shelf.DoneSaidToday == saidBefore + 1 && aceSays == ThriftShelf.DoneWords(sale), $"...and the press has Ace say it: \"{aceSays}\"");
        yield return Photo("03d-e-on-the-fixed-find");
    }

    // 7 Nov 2026 (fix 3.9): walked up to the crate in first person (the bench's edge in front of it, about as near as Ace can stand:
    // his eye some 0.75 m from the card), the card's words are drawn and read: 22 px to the em at 1080p or more, measured as the
    // review tool measures them in the photo.
    IEnumerator TheTagUpClose(CafeViewMode view, ThriftShelf shelf)
    {
        if (!view.WalkingFirstPerson || !shelf.PriceTagShowing)
        {
            Note("the price card up close isn't checked (no walking first person here, or no card)");
            yield break;
        }
        Vector3 front = shelf.transform.forward;
        front.y = 0f;
        front = front.sqrMagnitude > 1e-6f ? front.normalized : Vector3.forward;
        Vector3 card = shelf.PriceTagPoint;
        float floor = player.BenchStation != null && player.BenchStation.StandPoint != null ? player.BenchStation.StandPoint.position.y : 0f;
        Vector3 feet = new Vector3(card.x, floor, card.z) + front * .44f;
        PutAce(feet, Quaternion.LookRotation(-front).eulerAngles.y);
        yield return Frames(5);
        yield return LookAt(view, shelf.PriceTagPoint);
        yield return Seconds(.4f);
        Check(shelf.PriceTagWordsShowing && shelf.PriceTagEmPx >= ThriftShelf.TagWordsFromPx,
            $"walked up to the crate, in first person (the eye {Vector3.Distance(view.EyePoint, card):0.00} m from the card): its words are drawn, " +
            $"{shelf.PriceTagEmPx:0.#} px to the em at 1080p ({ThriftShelf.TagWordsFromPx:0} or more)");
        yield return Photo("03e-the-price-card-up-close");
    }

    // 7 Nov 2026 (Round 5, Builder T; his D4 A: "the find lit on its shelf"): fixed and waiting to sell at closing, the find is lit in
    // its cubby by its lamp (WaitingMarks), and it shows: in first person, a step in front of the crate and the view on the find,
    // its drawn box is brighter with the lamp than with it off for one frame.
    IEnumerator TheFindLit(CafeViewMode view, ThriftShelf shelf)
    {
        JobBase find = shelf.Find;
        if (!view.WalkingFirstPerson || find == null || !shelf.OnTheShelf)
        {
            Note("the find's lamp isn't measured (no walking first person here, or the find isn't on its shelf)");
            yield break;
        }
        Check(WaitingMarks.FindLit && Vector3.Distance(WaitingMarks.FindLightPoint, TopOf(find)) < .2f,
            $"fixed and back on its shelf, the find is lit in its cubby (its lamp {(WaitingMarks.FindLit ? $"{Vector3.Distance(WaitingMarks.FindLightPoint, TopOf(find)) * 100f:0} cm over it" : "OFF")})");
        yield return StandBy(view, DeviceBounds.Centre(find.gameObject), shelf.transform.forward, .5f);
        yield return LitInThePixels(find, "in first person, a step from the crate", "03f-the-find-lit", true);
    }

    // The tick's word (ThriftShelf, 2 Nov 2026; its words since 7 Nov: "Done · sells at closing · $55") with the find's own sale,
    // beside the tick, inside the screen.
    IEnumerator SellsWordBesideTheTick(ThriftShelf shelf, string how, string photo)
    {
        yield return Until(() => shelf.SellsShowing, 3f, $"{how}: the tick over the fixed find has its word beside it");
        if (!lastWait)
        {
            bool up = Juice.MarkShowing(shelf.TickBadge, out Vector2 at);
            Note($"{how}: the tick is {(up ? $"up, at {at.x:0}, {at.y:0} on the {Screen.width} x {Screen.height} screen (the word shows only while the tick is on it)" : "not up (Ace busy, or behind the camera)")}");
            yield break;
        }
        string want = ThriftShelf.SellsWords(shelf.SaleTonight);
        Rect word = shelf.SellsOnScreen;
        bool tickUp = Juice.MarkShowing(shelf.TickBadge, out Vector2 tickAt);
        // Fix round 3: the tick itself on the screen first (the merged run's 03b had it off the screen mid-blend).
        Check(tickUp && tickAt.x >= 0f && tickAt.x <= Screen.width && tickAt.y >= 0f && tickAt.y <= Screen.height,
            $"{how}: the tick over the find is on the screen (at {tickAt.x:0}, {tickAt.y:0} of {Screen.width} x {Screen.height})");
        bool inside = word.width > 0f && word.xMin >= -.5f && word.yMin >= -.5f && word.xMax <= Screen.width + .5f && word.yMax <= Screen.height + .5f;
        bool beside = tickUp && (word.xMin >= tickAt.x || word.xMax <= tickAt.x);
        Check(shelf.SellsLabel == want && shelf.SaleTonight > 0 && inside && beside,
            $"{how}: \"{shelf.SellsLabel}\" (wanted \"{want}\") beside the tick, inside the screen (the word {word.xMin:0}-{word.xMax:0} x {word.yMin:0}-{word.yMax:0}, the tick's middle at {tickAt.x:0})");
        yield return Photo(photo);
    }

    // ---------- clear the tables ----------
    //
    // ROUND 4 (7 Nov 2026, his n8 pick "a": "Carry the cups to the tray, then wipe"; J's lab, inside C's file: this method only).
    // His 6 Oct "one press a table" is reversed by his own 6 Nov words ("I cleared the table in 5 seconds. It's literally just
    // pressing a button."): two trips now. Two guests' cups on one table; then, as a player does it, from where a player stands:
    //   1. at the table, E is the cup's (the interactor's own choice): one press gathers both into one hand, a small stack; the
    //      seats are still out of play, a spill is left where each stood, the badge stays; the cups' swoosh; never set down on
    //      the intake tray or the bench; the table's job now points at the machine's return tray;
    //   2. at the drinks machine's stand point, E is the tray's ("Set the cups down"): the stack flies in with its clink, the
    //      seats free up only now, one table counted cleared; the job points at the table again, for its wipe;
    //   3. back at the table, E is the wipe's ("Hold to wipe the table"), held with a pad's ✕ through the game's own hold: the
    //      arc runs under the hand as the ring fills, the spills fade, the cloth hisses; then the second pass, the wood's sheen,
    //      the spills and the badge gone, and the Now line moves on.
    // Photos 01-05. Each step's sound is asked for by its own name (JuiceSounds; the bank's own file once the Juice sounds step
    // has run, its source file until then).
    // FIX ROUND 4 (7 Nov 2026; his Mac's second run: "one press gathers the table's 2 cup(s) into one hand, a small stack (1 in it;
    // 2 hand(s) full)", then the set-down and the seats). No per-cup pickup ran: there is none in the game (a press on a cup is
    // DirtyCup.Interact, which gathers its whole table: MessTable.Gather). Round 5's second-table leg, written on the old one
    // press, had gathered that table's one cup into a hand and left it there; this table's press filled the other hand, the first
    // stack in hand was the other table's (1 cup), and the tray took both (two flights, two tables counted). So now: the second
    // table is cleared all the way (TheOtherTable), Ace's hands are looked at before this table (anything left in them named and
    // put away, so a leftover can't pass for this press), and the presses at the table and at the tray are a player's own (✕ on a
    // pad, through PlayerInteractor: FindBest, then the thing's Interact), each read off this table's own stack.
    IEnumerator ClearTheTables()
    {
        TableSeat seat = null, second = null;
        DirtyCup cup = null, cup2 = null;
        foreach (TableSeat s in FindObjectsByType<TableSeat>(FindObjectsInactive.Exclude))
        {
            if (s == null || s.RepairBar || !s.IsAvailable) continue;
            cup = DirtyCup.Place(s, guests: true);
            if (cup != null) { seat = s; break; }
        }
        Check(cup != null && seat != null, $"a guest's used cup is left on a table ({(seat != null ? SeatTags.ZoneOf(seat) : "no table took one")})");
        if (cup == null) yield break;
        // A second guest's cup at the same table, so the hand takes a stack (a table with one seat free gets one cup).
        foreach (TableSeat s in FindObjectsByType<TableSeat>(FindObjectsInactive.Exclude))
        {
            if (s == null || s == seat || s.RepairBar || !s.IsAvailable) continue;
            if ((s.CupSpot.position - seat.CupSpot.position).sqrMagnitude > MessTable.TableReach * MessTable.TableReach) continue;
            cup2 = DirtyCup.Place(s, guests: true);
            if (cup2 != null) { second = s; break; }
        }
        int cupsOnIt = cup2 != null ? 2 : 1;
        Note(cup2 != null ? $"a second cup on the same table ({second.name}; one table: {ReferenceEquals(cup.table, cup2.table)})" : "the table has one seat free: one cup");
        yield return Seconds(.5f);
        MessTable table = cup.table;
        Check(cup.OnTheTable && !seat.IsAvailable, "its seat is taken by the cup until Ace clears it (nobody sits at a dirty table)");
        Check(table != null && table.Badge != 0 && Juice.MarkShowing(table.Badge, out _) && (cup2 == null || ReferenceEquals(cup2.table, table)),
            "the mess badge is over the table (one table, one badge)");
        Check(cup.IsAvailable && cup.Prompt == LodgerStory.ClearPrompt, $"E on it: \"{cup.Prompt}\"");
        if (table == null) yield break;

        // A quiet moment: at the open, before the day's first customer is inside, the Now line offers the table.
        Transform stand = player.CounterStation != null ? player.CounterStation.StandPoint : null;
        if (stand != null) CafeLabDirector.Instance.MoveAce(stand.position, stand.eulerAngles.y);
        string expect = DayOneGuideUI.TableWords(SeatTags.Of(seat));
        yield return Until(() => DayOneGuideUI.ShowingWaitingJob == Downtime.Job.Table, 30f,
            $"in a quiet moment the Now line offers the table (\"{expect}\")");
        if (lastWait && guide != null)
        {
            string line = guide.CardTitle.Length > 0 ? guide.CardText : guide.NowText;
            Check(line.Contains(expect) && !WordBudget.Over(guide.NowText.Length > 0 ? guide.NowText : expect, WordBudget.NowLine),
                $"its words: \"{NoteSubjects.Plain(line)}\"");
            Check(guide.PinLabel == DayOneGuideUI.TableName, $"its pin over the table: \"{guide.PinLabel}\"");
            // 26 Oct 2026 (Icons on notes): the table chip before the words, and the same chip on its pin.
            if (PadInput.IconsAvailable)
            {
                Check(guide.NowChip == NoteIcons.Table && guide.CardText.Contains(NoteIcons.Tag(NoteIcons.Table) + " <b>")
                      && NoteIcons.Tag(NoteIcons.Table).Length > 0, $"...with the table chip before it (drawn: \"{guide.NowChip}\")");
                UiPins pins = UiPins.Instance;
                if (pins != null && pins.GuideShowing) Check(pins.GuideIcon == NoteIcons.Table && pins.GuideText == DayOneGuideUI.TableName,
                    $"...and its pin wears the same chip (\"{pins.GuideIcon}\" {pins.GuideText})");
                else Note("the guide pin isn't up (not overhead?): its chip unchecked here");
            }
            Check(Downtime.NobodyNeedsAce, "nobody needed Ace while it showed");
            yield return Photo("01-the-table-on-the-now-line");
        }

        // 7 Nov 2026 (Round 5, Builder T; his D4 A): a second table's cup: one table is the Now line's, the other wears a quiet ring.
        yield return TheOtherTable(seat, cup);
        if (stand != null) CafeLabDirector.Instance.MoveAce(stand.position, stand.eulerAngles.y);
        yield return Frames(3);

        // Fix round 4: a player comes to this table with his hands as they are; a leg before this one left a table's cup in one.
        bool emptyHanded = carry.Count == 0;
        Check(emptyHanded, "Ace comes to the table with his hands empty" +
                           (emptyHanded ? "" : $" (they held \"{carry.Summary}\": put away, so the press below is measured on its own)"));
        if (!emptyHanded)
        {
            for (int i = carry.Count - 1; i >= 0; i--)
                if (carry.GetItem(i) is TableCups leftover) leftover.PutAway();   // its table's chore let off with it
            while (carry.Count > 0) carry.Consume();
            yield return Seconds(.3f);
        }

        // 1 Nov 2026 (N029: "I shouldn't be allowed to clean the table if I have two cups in my hand."): with both hands full the
        // table says why instead, as a reason, and the press gathers nothing; a hand freed, it gathers as below.
        GameObject cupPrefab = FindObjectsByType<BeverageCupSupply>(FindObjectsInactive.Exclude).Where(supply => supply != null && !supply.discard && supply.cupPrefab != null).Select(supply => supply.cupPrefab).FirstOrDefault();
        if (cupPrefab != null && carry.Count == 0)
        {
            DrinkJob left = Instantiate(cupPrefab).GetComponent<DrinkJob>(), right = Instantiate(cupPrefab).GetComponent<DrinkJob>();
            bool full = left != null && right != null && carry.TryPickUp(left) && carry.TryPickUp(right);
            Check(full && !carry.HasSpace && cup.Prompt == DirtyCup.HandsFullWords && cup.PromptIsReason,
                $"both hands full at the table: the words are the reason, not \"Clear the table\": \"{cup.Prompt}\"");
            cup.Interact(player);
            yield return Seconds(.3f);
            Check(cup.OnTheTable && !cup.Gathered && !seat.IsAvailable && TableCups.InHand(carry) == null, "...and E gathers nothing with both hands full");
            while (carry.Count > 0) carry.Consume();
            if (left != null) Destroy(left.gameObject);
            if (right != null) Destroy(right.gameObject);
            yield return Seconds(.3f);
            Check(carry.Count == 0 && cup.Prompt == LodgerStory.ClearPrompt && !cup.PromptIsReason, $"hands free again: \"{cup.Prompt}\"");
        }
        else Note(cupPrefab == null ? "no cup on the machine's stack to fill Ace's hands with: the full-hands case isn't staged"
                                    : $"Ace's hands aren't empty (\"{carry.Summary}\"): the full-hands case isn't staged");

        // ---- trip 1: at the table, one press gathers its cups into one hand ----
        // Ace where a guest stands to sit at it (the seat's stand point: on the floor, on the NavMesh, beside the table), facing the cup.
        Vector3 cupAt = cup.transform.position, besideIt = seat.StandPoint.position;
        Vector3 toCup = new Vector3(cupAt.x - besideIt.x, 0f, cupAt.z - besideIt.z);
        float facing = toCup.sqrMagnitude > .0001f ? Quaternion.LookRotation(toCup).eulerAngles.y : seat.StandPoint.eulerAngles.y;
        PutAce(besideIt, facing);
        yield return Until(() => player.Focused is DirtyCup && player.CurrentPrompt == LodgerStory.ClearPrompt, 4f,
            $"at the table, E is the cup's: \"{LodgerStory.ClearPrompt}\"");
        int gatheredBefore = MessTable.Gatherings, gatherAsked = JuiceSounds.Asked(JuiceSounds.Gather), clearedBefore = Downtime.Today.tablesCleared;
        // Fix round 4: the press a player makes, ✕ on a pad through PlayerInteractor's own press (FindBest, then the thing's
        // Interact), not a call on the lab's own cup: whatever E is on from where he stands is what the press does.
        string onPress = player.Focused != null ? $"{player.Focused.name} ({player.Focused.GetType().Name})" : "nothing";
        PlugInPad("Tables check pad");
        yield return PadPress(UnityEngine.InputSystem.LowLevel.GamepadButton.South);
        yield return Seconds(.4f);
        TableCups stack = TableStackInHand(table);
        Check(stack != null && stack.CupCount == cupsOnIt && carry.Count == 1 && TableCups.InHands(carry) == 1 && MessTable.Gatherings == gatheredBefore + 1,
            $"one press (✕, as a player presses) gathers the table's {cupsOnIt} cup(s) into one hand, a small stack " +
            $"({(stack != null ? stack.CupCount : 0)} in it; {carry.Count} hand(s) full; E was on {onPress})");
        if (stack == null && cup.IsAvailable && carry.HasSpace)
        {
            // So the steps after it are still measured: the lab's hand gathers (the check above has failed already).
            Note("...the press gathered nothing: the lab's hand gathers this table's cups, to go on");
            cup.Interact(player);
            yield return Seconds(.3f);
            stack = TableStackInHand(table);
        }
        Check(!seat.IsAvailable && (second == null || !second.IsAvailable) && Downtime.Today.tablesCleared == clearedBefore,
            "...the seats still out of play: they free up at the tray");
        Check(table.Now == MessTable.Stage.InHand && table.SpillsLeft == cupsOnIt && Juice.MarkShowing(table.Badge, out _),
            $"a spill where each cup stood ({table.SpillsLeft}); the badge stays up until the wipe");
        Check(JuiceSounds.Asked(JuiceSounds.Gather) == gatherAsked + 1, $"the cups' swoosh ({JuiceSounds.Gather}, played as \"{JuiceSounds.Playable(JuiceSounds.Gather)}\")");
        Check(carry.Summary == TableCups.Name, $"the hand line says what's in hand, one stack: \"{carry.Summary}\"");
        DropSpot[] spots = FindObjectsByType<DropSpot>(FindObjectsInactive.Exclude);
        Check(stack != null && spots.All(s => !DropInteractable.Takes(s, stack)), $"...and they're never set down on the intake tray or the bench ({spots.Length} drop spot(s) refuse them)");
        Downtime.Job next = Downtime.Next(carry.transform.position, out Component target);
        Check(next == Downtime.Job.Table && target is CupReturn && Downtime.InActivity == Downtime.Job.Table,
            $"the table's job now points at the machine's return tray ({next}, {(target != null ? target.name : "nothing")})");
        if (guide != null) Note($"the Now line with the cups in hand: \"{NoteSubjects.Plain(guide.CardTitle.Length > 0 ? guide.CardText : guide.NowText)}\" (its words for the tray are G's to add: J's report)");
        // Fix round 4 (Round 5's quiet rings): a cup in his hands keeps its seat until the tray, and Downtime.WaitingNow had ringed it
        // as a table with cups: the ring rode in his hand while the Now line named the tray. The cups in hand wear none.
        yield return Seconds(WaitingMarks.LookEvery + WaitingMarks.FadeSeconds + .15f);
        Vector3 inHand = stack != null ? DeviceBounds.Centre(stack.gameObject) : carry.transform.position;
        Check(!WaitingMarks.TryGetTable(inHand, .6f, out _),
            $"...and no quiet ring rides with them in his hand ({WaitingMarks.Count} quiet ring(s) up; alpha {WaitingMarks.Alpha:0.00})");
        yield return Photo("02-the-cups-in-hand");

        // ---- the walk to the tray: at the machine's stand point, E sets them down ----
        CupReturn tray = CupReturn.Ensure();
        StationInteractable drinks = player.DrinksStation;
        Check(tray != null && drinks != null && drinks.StandPoint != null, "the drinks machine's return tray is there to take them");
        if (tray == null || drinks == null || drinks.StandPoint == null) yield break;
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        yield return Until(() => player.Focused is CupReturn && player.CurrentPrompt == CupReturn.SetDownWords, 4f,
            $"at the machine with the cups in hand, E is the tray's: \"{CupReturn.SetDownWords}\" (on \"{(player.Focused != null ? player.Focused.name : "nothing")}\")");
        int returnAsked = JuiceSounds.Asked(JuiceSounds.Return), flights = Juice.Flights;
        // Fix round 4: the player's own press here too (✕), as at the table.
        string onTray = player.Focused != null ? $"{player.Focused.name} ({player.Focused.GetType().Name})" : "nothing";
        yield return PadPress(UnityEngine.InputSystem.LowLevel.GamepadButton.South);
        bool setDown = table.Now == MessTable.Stage.ToWipe;
        if (!setDown && TableCups.InHand(carry) != null)
        {
            // So the wipe after it is still measured: the lab's hand sets them down (the check below fails already).
            Note($"...the press set nothing down (E was on {onTray}): the lab's hand sets them down, to go on");
            tray.SetDown(player);
        }
        yield return Seconds(.6f);
        Check(setDown && carry.Count == 0 && TableCups.InHand(carry) == null && Juice.Flights == flights + 1,
            $"✕ sets them down: the stack flies into the tray, the hand is free ({Juice.Flights - flights} flight(s); E was on {onTray})");
        Check(JuiceSounds.Asked(JuiceSounds.Return) == returnAsked + 1, $"...with its clink as it lands ({JuiceSounds.Return}, played as \"{JuiceSounds.Playable(JuiceSounds.Return)}\")");
        Check(seat.IsAvailable && (second == null || second.IsAvailable) && Downtime.Today.tablesCleared == clearedBefore + 1,
            $"the seats are free now, and the table counts as cleared ({Downtime.Today.tablesCleared})");
        Check(table.Now == MessTable.Stage.ToWipe && table.WipeSpot != null && table.SpillsLeft == cupsOnIt && Juice.MarkShowing(table.Badge, out _),
            "the table waits for its wipe: its spills and its badge are still there");
        next = Downtime.Next(carry.transform.position, out target);
        Check(next == Downtime.Job.Table && target is TableWipe, $"the table's job points at the table again, for its wipe ({(target != null ? target.name : "nothing")})");
        yield return Photo("03-the-cups-in-the-tray");

        // ---- trip 2: back at the table, the wipe: a hold of ✕ through the game's own hold ----
        TableWipe wipe = table.WipeSpot;
        PutAce(besideIt, facing);
        yield return Until(() => player.Focused is TableWipe && player.CurrentPrompt == TableWipe.HoldWords && wipe.NeedsHold, 4f,
            $"back at the table, E is the wipe's, a hold: \"{TableWipe.HoldWords}\"");
        int wipeAsked = JuiceSounds.Asked(JuiceSounds.Wipe), motes = Juice.WipeMotes, sheens = Juice.Sheens, wipes = MessTable.Wipes;
        PlugInPad("Tables check pad");
        PadHold(new UnityEngine.InputSystem.LowLevel.GamepadState().WithButton(UnityEngine.InputSystem.LowLevel.GamepadButton.South));
        yield return Seconds(PlayerInteractor.HoldSeconds * .5f);
        float halfway = wipe != null ? wipe.Wiped01 : 0f;
        Check(halfway > .15f && halfway < .9f && Juice.WipeMotes > motes, $"held: the arc runs under the hand as the ring fills ({halfway:P0} across; {Juice.WipeMotes - motes} streak(s))");
        Check(JuiceSounds.Asked(JuiceSounds.Wipe) == wipeAsked + 1, $"...the cloth hisses ({JuiceSounds.Wipe}, a loop, played as \"{JuiceSounds.Playable(JuiceSounds.Wipe)}\")");
        yield return Photo("04-the-wipe");
        yield return Until(() => table.Now == MessTable.Stage.Done || wipe == null || wipe.Finishing, PlayerInteractor.HoldSeconds + 1f, "the hold takes");
        PadRelease();
        yield return Until(() => table.Now == MessTable.Stage.Done, TableWipe.ReturnSweepSeconds + 1f, "the cloth's second pass, and the table is done");
        Check(table.Now == MessTable.Stage.Done && MessTable.Wipes == wipes + 1 && table.SpillsLeft == 0 && Juice.Sheens == sheens + 1,
            "wiped: the spills are gone and the wood gleams once");
        yield return null;
        Check(table.Badge == 0 && !MessTable.Open.Contains(table), "...and the badge comes down: the table's chore is done");
        yield return Until(() => DayOneGuideUI.ShowingWaitingJob != Downtime.Job.Table, 1f, "the Now line moves on");
        yield return Photo("05-the-table-wiped");
    }

    // The stack of <table>'s own cups in Ace's hands (either hand), or null: never the first stack in hand, which may be another
    // table's (fix round 4: the run read the second table's one cup as this table's press).
    TableCups TableStackInHand(MessTable table)
    {
        for (int i = 0; i < carry.Count; i++)
            if (carry.GetItem(i) is TableCups stack && stack.Table == table) return stack;
        return null;
    }

    // ---------- chat with a seated guest ----------

    IEnumerator ChatWithAGuest()
    {
        // 26 Oct 2026 (Mac run fix): the real game seats Day 2's settled guests at the open (Step H moved NPC wave 2 to Days 2-3),
        // but PatronSpawner.SeatOpeningGuests skips them in any lab session that doesn't ask (ForceOpeningGuests), so the old
        // SeatOpeningGuestsNow() call here did nothing and only a walk-in (15-20 s from the door) could ever sit. Asked for here,
        // before the lab's first frame yields, so the spawner's own first frame of the day seats them as the game does.
        forcedGuestsWas = PatronSpawner.ForceOpeningGuests;
        PatronSpawner.ForceOpeningGuests = true;
        forcedGuests = true;
        // 26 Oct 2026 (Mac run fix): this line ran inside the lab's Start, before any Update, so GuestGossip had not had its
        // morning yet (it deals the day's lines in its first Update) and read 0. Wait for the morning; still exactly two lines.
        yield return Until(() => GuestGossip.Instance != null && GuestGossip.Instance.Untold.Count == 2, 3f, "today has two lines of gossip");
        GuestGossip gossip = GuestGossip.Instance;
        Note($"today's gossip: [{(gossip != null ? string.Join(", ", gossip.Untold) : "no GuestGossip")}]");
        if (gossip == null) yield break;
        PatronSpawner.SeatOpeningGuestsNow();   // once a morning: a no-op when the spawner's open already seated them
        yield return Until(() => FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Any(p => p.IsSeated && !p.IsLeaving), 25f,
            "a guest is seated (Day 2's settled guests at the open, or a walk-in given 25 s to come in and sit)");
        if (!lastWait) yield break;
        PatronSpawner spawner = FindAnyObjectByType<PatronSpawner>();
        Note($"seated: {(spawner != null ? spawner.OpeningGuestsSeated.Count : 0)} settled guest(s) at the open, " +
             $"{FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Count(p => p.IsSeated && !p.IsLeaving && !p.SettledGuest)} walk-in(s).");
        Check(gossip.Holding == 0, "no gossip before the day's first customer is heard (it never competes with the day's first card)");
        yield return Until(() => Downtime.AtTheCounter != null, 45f, "the day's first customer reaches the counter");
        if (!lastWait) yield break;
        CustomerBrain first = Downtime.AtTheCounter;
        first.HearIntake();
        if (first.CanAcceptJob) first.AcceptJob();
        yield return Until(() => Downtime.TeachingStarted, 3f, "the day's teaching has begun");
        gossip.DealNow();
        yield return Until(() => gossip.Holding >= 1, 5f, "a seated guest has a line");
        if (!lastWait) yield break;
        GossipChat chat = null;
        string id = "";
        foreach (string untold in gossip.Untold)
        {
            chat = gossip.ChatFor(untold);
            if (chat != null) { id = untold; break; }
        }
        Check(chat != null && chat.Guest != null && chat.IsAvailable && chat.Prompt == GossipChat.Words, $"E on the guest: \"{(chat != null ? chat.Prompt : "")}\"");
        if (chat == null) yield break;
        Check(Juice.MarksUp >= 1, "a \"…\" over them");
        PatronBrain guest = chat.Guest;
        CafeLabDirector.Instance.MoveAce(guest.transform.position + guest.transform.forward * 1.1f, guest.transform.eulerAngles.y + 180f);
        yield return Seconds(.4f);
        yield return Photo("01-a-guest-with-gossip");

        int chatsBefore = Downtime.Today.chats;
        chat.Interact(player);
        yield return Seconds(.3f);
        Notebook book = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
        NotebookFactData fact = book != null ? book.Find(id) : null;
        Check(Barks.TryGetShown(guest.transform, out _), "they say their line in a bubble");
        Check(fact != null && fact.source == Notebook.Sources.Overheard && fact.sure == Notebook.Sureness.Likely,
            $"the notebook learns it, overheard and likely: \"{(fact != null ? fact.text : "")}\"");
        string key = fact != null ? NoteSubjects.KeyOf(fact) : "";
        Check(key == NoteSubjects.Grace || key == NoteSubjects.Officer || key == NoteSubjects.Lodger, $"filed under who it's about ({key})");
        Check(Downtime.Today.chats == chatsBefore + 1 && gossip.LastTold == id, "one chat counted");
        Check(!ConversationController.AnyOpen && (ItemInspector.Instance == null || !ItemInspector.Instance.IsHoldingItem),
            "no conversation and no camera: Ace is free at once");
        yield return Until(() => gossip.ChatFor(id) == null && !gossip.Holds(guest), 1f, "their \"…\" goes");
        yield return Photo("02-the-line-said");
    }

    // ---------- restock by hand ----------

    IEnumerator RestockByHand()
    {
        ShopInventory stock = ShopInventory.Instance;
        BackShelf shelf = BackShelf.Instance;
        BeverageCupSupply take = FindObjectsByType<BeverageCupSupply>(FindObjectsInactive.Exclude).FirstOrDefault(s => !s.discard);
        BeverageCupSupply back = FindObjectsByType<BeverageCupSupply>(FindObjectsInactive.Exclude).FirstOrDefault(s => s.discard);
        Check(stock != null && shelf != null && take != null, "the stock, the back shelf (Fixit Fidget > Days > Props 1) and the cup stack are in the café");
        if (stock == null || shelf == null || take == null) yield break;
        // 7 Nov 2026 (Round 5, Builder T; his D14 A): the two stocks shown as two things (the shelf's own stock, going down).
        yield return TheStockOnTheShelf(stock, shelf);
        // ...and the refill taught once, the first time the machine runs low (a lab counts it as told unless it asks: RefillGuide).
        RefillGuide.ForgetForLab();
        stock.SetStock(stock.Cups, stock.Beans, 3, 3);
        int shelfCups = stock.ShelfCups, shelfBeans = stock.ShelfBeans;
        Check(stock.MachineCups == 3 && stock.RefillWanted && shelfCups > 0, $"the machine at 3 cups, {shelfCups} on the back shelf: a refill is wanted");
        yield return TheRefillTaught(stock);
        // 7 Nov 2026 (Round 3, his a3: "its 'Take cups and beans' line"): the words say what the refill brings, the numbers that pop
        // over the machine when it goes in (9 of each to fill it from 3, the shelf having them).
        string refill = BackShelf.RefillLead + BeverageCupSupply.RefilledWords(Mathf.Min(9, shelfCups), Mathf.Min(9, shelfBeans));
        Check(shelf.IsAvailable && shelf.Prompt == BackShelf.TakeWordsFor(stock) && shelf.Prompt == refill && !shelf.PromptIsReason,
            $"E on the back shelf says what the refill brings: \"{shelf.Prompt}\" (wanted \"{refill}\")");
        shelf.Interact(player);
        yield return Seconds(.3f);
        StockCrate inHand = StockCrate.InHand(carry);
        Check(inHand != null && carry.Count == 1 && carry.Summary.Contains(StockCrate.Name), $"a crate in one hand (\"{carry.Summary}\")");
        // 7 Nov 2026 (a3: "the crate of three plain boxes"): with H's models wired (Days > Props 2), the crate is the sleeve of cups
        // and the bag of beans; without them, the code's three boxes, said so.
        if (inHand != null && shelf.CupSleeve != null && shelf.BeanBag != null)
        {
            Transform sleeve = inHand.transform.Find(StockCrate.SleeveName), bag = inHand.transform.Find(StockCrate.BagName);
            Check(inHand.Modelled && sleeve != null && bag != null && sleeve.GetComponentInChildren<Renderer>() != null && bag.GetComponentInChildren<Renderer>() != null,
                $"...and it is H's sleeve of cups and bag of beans ({shelf.CupSleeve.name}, {shelf.BeanBag.name}), not three boxes");
            yield return Photo("00-the-refill-in-hand");
        }
        else if (inHand != null) Note($"H's models aren't wired to the back shelf (Fixit Fidget › Days › Props 2): the crate is the code's three boxes (modelled: {inHand.Modelled})");
        Check(shelf.Prompt == BackShelf.PutBackWords, $"...and E there puts it back: \"{shelf.Prompt}\"");
        shelf.Interact(player);
        yield return Seconds(.3f);
        Check(StockCrate.InHand(carry) == null && stock.MachineCups == 3 && stock.ShelfCups == shelfCups, "put back with one press: nothing moved");

        shelf.Interact(player);
        yield return Seconds(.3f);
        Check(take.Prompt == BeverageCupSupply.RefillWords, $"at the cup stack with the crate: \"{take.Prompt}\"");

        // 1 Nov 2026 (N175, "Where do I put it?"): with the crate in hand EVERY spot on the machine takes it, and none sends him to
        // the back shelf. 2 Nov 2026 (the fix round): the spots are the ones a player can aim at, in each view (see the header).
        StationInteractable drinks = player.DrinksStation;
        BeverageStation line = drinks != null ? drinks.GetComponent<BeverageStation>() : null;
        CafeViewMode view = player.GetComponent<CafeViewMode>();
        Check(drinks != null && drinks.StandPoint != null && line != null && view != null,
            "the drinks machine (its stand point and its own line) and Ace's view are found");
        if (drinks == null || drinks.StandPoint == null || line == null || view == null) yield break;
        Transform stand = drinks.StandPoint;
        bool wasFirstPerson = view.FirstPersonSelected;
        viewTaken = view;
        viewWasFirstPerson = wasFirstPerson;

        // (1) The sweep: every spot by its collider, and from above the machine's offer; each says "Refill the machine" and takes it
        // with a tap (no hold), none sends him to the back shelf.
        var solid = new List<string>();
        List<Interactable> spots = MachineSpots(drinks, solid);
        StationCloseUp offer = drinks.GetComponentInChildren<StationCloseUp>();
        var swept = new List<Interactable>(spots);
        if (offer != null) swept.Add(offer);
        var wrong = new List<string>();
        foreach (string stops in solid) wrong.Add($"{stops}: solid, and takes nothing (the crosshair stops there)");
        int housing = 0;
        foreach (Interactable it in swept)
        {
            if (it is CrateTaker) housing++;
            string prompt = it.Prompt ?? "";
            if (!it.IsAvailable || prompt != BeverageCupSupply.RefillWords || it.NeedsHold)
                wrong.Add($"{Spot(it)}: \"{prompt}\"{(it.IsAvailable ? "" : ", unavailable")}{(it.NeedsHold ? ", a hold" : "")}");
            if (prompt.Contains("back shelf")) wrong.Add($"{Spot(it)} sends him to the back shelf: \"{prompt}\"");
        }
        Check(spots.Count >= 15 && housing >= 1 && offer != null,
            $"the machine's spots a player can aim at: {spots.Count} by their colliders, as the crosshair and E's reach meet them (6 pads, " +
            $"6 paddles, the stack, the return; the housing: {housing}), and from above its offer ({(offer != null ? "the drinks close-up's E" : "MISSING")})");
        Check(wrong.Count == 0,
            $"with the crate in hand every one of the {swept.Count} says \"{BeverageCupSupply.RefillWords}\" and takes it with a tap; none sends him to the back shelf" +
            (wrong.Count > 0 ? ": " + string.Join("; ", wrong) : ""));

        // (2) From above, E as he sees it (the HUD's prompt): at the stand point the housing is in E's reach (CrateTaker, one above
        // the offer); at the far edge of the offer's reach (measured to the stand point) the housing is out of E's (measured to the
        // colliders), and the offer is E: there it said "Prepare drinks" and opened the close-up. ✕ there refills, one press.
        if (view.FirstPersonSelected) { view.SetFirstPerson(false); yield return AfterBlend(); }
        PutAce(stand.position, stand.eulerAngles.y);
        yield return Frames(4);
        Check(!view.FirstPersonSelected && IsMachines(player.Focused) && player.CurrentPrompt == BeverageCupSupply.RefillWords,
            $"from above at the machine with the crate in hand, E is the machine's ({Spot(player.Focused)}): \"{player.CurrentPrompt}\"");
        Vector3 facing = stand.forward;
        facing.y = 0f;
        facing = facing.sqrMagnitude > 1e-6f ? facing.normalized : Vector3.forward;
        float edge = Mathf.Max(.2f, OfferRange() - .1f);
        PutAce(stand.position - facing * edge, stand.eulerAngles.y);
        yield return Frames(4);
        Interactable atEdge = player.Focused;
        string edgeWords = player.CurrentPrompt ?? "";
        Check(IsMachines(atEdge) && edgeWords == BeverageCupSupply.RefillWords,
            $"from above at the far edge of the machine's offer ({edge:0.0} m back from its stand point), E is " +
            $"{(atEdge is StationCloseUp ? "the offer" : Spot(atEdge))}: \"{edgeWords}\" (with the crate the offer said \"{drinks.StationLabel}\" and opened the close-up)");
        if (!(atEdge is StationCloseUp)) Note($"  the offer isn't E there ({Spot(atEdge)} is): its own words are the sweep's");
        yield return Photo("01a-the-crate-from-above");
        int refillsBefore = Downtime.Today.refills;
        if (atEdge != null && atEdge.IsAvailable) atEdge.Interact(player);   // ✕: what E is on, by the game's own call (PlayerInteractor's press)
        yield return Seconds(.3f);
        Check(!player.IsAtStation && !player.InCloseUp, "...and ✕ there refills in one press: no close-up opens");
        Refilled($"from above at {(atEdge is StationCloseUp ? "the machine's offer" : Spot(atEdge))}", shelfCups, shelfBeans, refillsBefore);

        // (3) First person, with a second crate (the machine set back to 3 of each): Ace's feet on the stand point, the view's own eye
        // once the camera has blended. The crosshair on every spot it can meet from there, the machine's own line on each; the aim
        // help's targets; then on a paddle (his playtest's "No beans: refill from the back shelf" spot) ✕ refills.
        stock.SetStock(stock.Cups, stock.Beans, 3, 3);
        shelfCups = stock.ShelfCups;
        shelfBeans = stock.ShelfBeans;
        shelf.Interact(player);
        yield return Seconds(.3f);
        Check(StockCrate.InHand(carry) != null, $"a second crate in hand, the machine set back to 3 of each (\"{carry.Summary}\")");
        // 7 Nov 2026 (Round 5): taught once. The machine low a second time, the refill's card stays away.
        Check(RefillGuide.Taught && !RefillGuide.Showing,
            $"the machine low a second time: the refill's card stays away (taught: {RefillGuide.Taught}; it came up {RefillGuide.TimesShown} time(s), seen {RefillGuide.SecondsSeen:0.0} s)");
        BeverageControl paddle = spots.OfType<BeverageControl>().FirstOrDefault(c => c.dispenseButton);
        PutAce(stand.position, stand.eulerAngles.y);
        if (!view.FirstPersonSelected) view.SetFirstPerson(true);
        yield return AfterBlend();
        float eyeUp = view.EyePoint.y - stand.position.y;   // a standing eye is about 1.65 m over the floor (Round 0's run: under the counter)
        Check(view.WalkingFirstPerson && eyeUp > 1.2f && eyeUp < 2f,
            $"first person at the machine's stand point, Ace's eye at his own height ({eyeUp:0.00} m over the floor there)");
        string refillLine = ControlHints.Interact + "  " + BeverageCupSupply.RefillWords;
        if (paddle != null && view.WalkingFirstPerson && StockCrate.InHand(carry) != null)
        {
            int aimed = 0, onTheSpot = 0;
            bool selectionOff = true;
            var off = new List<string>();
            var hidden = new List<string>();
            foreach (Interactable it in spots)
            {
                if (it == paddle) continue;   // last: its own checks, then ✕
                Vector3 point = SeenPoint(it);
                if (!MachineInSight(drinks, view.EyePoint, point)) { hidden.Add(Spot(it)); continue; }
                yield return LookAt(view, point);
                aimed++;
                Interactable on = player.Focused;
                if (on == it) onTheSpot++;
                selectionOff &= !player.SelectingNozzle && !(on is NozzleSelection);
                if (!PlayerInteractor.IsDrinksThing(on) || line.ActionText != refillLine)
                    off.Add($"{Spot(it)}: E {Spot(on)}, the line \"{RecapPhone.Plain(line.ActionText)}\"");
            }
            Check(aimed >= 10 && off.Count == 0,
                $"first person, the crosshair on each spot of the machine it meets from the stand point ({aimed}, {onTheSpot} on the spot itself" +
                $"{(hidden.Count > 0 ? "; out of sight from there: " + string.Join(", ", hidden) : "")}): E the machine's, its line \"{RecapPhone.Plain(refillLine)}\" on every one" +
                (off.Count > 0 ? ": " + string.Join("; ", off) : ""));

            // Round 1's aim help (his D1), with the crate in hand: the nozzle selection is off (it is for an empty cup), so the paddles
            // are targets again; the return never is (nothing slows, pulls or settles onto it; the crosshair lands where the thumb puts it).
            var aimTargets = new List<AimAssist.Target>();
            player.AimTargets(aimTargets);
            bool returnTargeted = aimTargets.Any(t => t.thing is BeverageCupSupply s && s.discard);
            bool paddleTargeted = aimTargets.Any(t => t.thing == paddle);
            Check(!returnTargeted && paddleTargeted && selectionOff && !player.SelectingNozzle,
                $"the aim help's targets with the crate in hand ({aimTargets.Count}): the paddles among them ({(paddleTargeted ? "yes" : "NO")}; the nozzle " +
                $"selection {(selectionOff ? "never E's" : "WAS E's")}), the return never ({(returnTargeted ? "it WAS one" : "not one")})");

            yield return LookAt(view, SeenPoint(paddle));
            yield return Until(() => player.Focused == paddle, 2f, "first person, the crosshair on a paddle with the crate in hand");
            yield return Frames(2);
            Check(line.ActionText == refillLine,
                $"the machine's line on the paddle: \"{RecapPhone.Plain(line.ActionText)}\" (in his playtest it read \"No beans: refill from the back shelf\")");
            yield return Photo("01-the-crate-at-the-machine");
            refillsBefore = Downtime.Today.refills;
            Interactable pressed = player.Focused;
            if (pressed != null && pressed.IsAvailable) pressed.Interact(player);   // ✕, as from above
            yield return Seconds(.3f);
            Refilled($"in first person at {Spot(pressed)}", shelfCups, shelfBeans, refillsBefore);
            yield return Photo("01b-refilled-at-the-paddle");
        }
        else Note("no paddle, or no first-person view, to aim with: the first-person spots aren't checked");
        if (StockCrate.InHand(carry) != null)
        {
            // Whatever went wrong above, the crate goes in (the lab's hand, at the stack) so the rest of the lab runs as before.
            Note("the crate was still in hand after the first-person part: the lab's hand puts it in at the stack");
            take.Interact(player);
            yield return Seconds(.3f);
        }
        Check(!stock.RefillWanted, "no refill wanted now");
        if (view.FirstPersonSelected != wasFirstPerson) { view.SetFirstPerson(wasFirstPerson); yield return Seconds(1f); }
        viewTaken = null;
        // 7 Nov 2026 (Round 5, the plan's "+12 cups, +12 beans" at the refill moment): with the machine empty, a refill is 12 of each.
        yield return TheFullRefill(stock, shelf, take);

        // Two full hands: "Hands full". Round 3 (his N1 a, 6 Nov 2026): the stack gives a second cup whatever the orders need (Round
        // 1's D16 "no second cup" is undone: "I can't press another cup and get something else"), so a second press on the stack
        // takes it; and the return takes a hold, so the cups go back by its FinishHold (the hold's own deed), not a tap.
        // (Builder D's request 5.2, applied by C, 7 Nov 2026.)
        take.Interact(player);
        yield return Seconds(.3f);
        Check(carry.Count == 1 && take.IsAvailable, $"one cup from the stack; the stack still offers another (available {take.IsAvailable})");
        take.Interact(player);
        yield return Seconds(.3f);
        Check(carry.Count == 2, $"a second press on the stack takes a second cup, nothing needing it (in hand: {carry.Summary})");
        if (carry.Count < 2 && take.cupPrefab != null && stock.TakeCup())
        {
            DrinkJob spare = Instantiate(take.cupPrefab).GetComponent<DrinkJob>();
            if (spare != null) { spare.EnsureDispenserVisual(); if (!carry.TryPickUp(spare)) { Destroy(spare.gameObject); stock.ReturnCup(); } }
        }
        yield return Seconds(.3f);
        Check(carry.Count == 2 && !shelf.IsAvailable && shelf.Prompt == "Hands full", $"two cups in hand: \"{shelf.Prompt}\"");
        if (back != null)
        {
            Check(back.NeedsHold && back.Prompt == BeverageStation.HoldPutBackWords, $"at the return with a cup: a hold, \"{back.Prompt}\"");
            back.Interact(player);
            yield return Seconds(.2f);
            Check(carry.Count == 2, "a tap at the return keeps the cup");
            back.FinishHold(player);
            back.FinishHold(player);
        }
        yield return Seconds(.3f);

        // An order is never refused while the shelf has stock.
        stock.SetStock(stock.Cups, stock.Beans, 0, 0);
        BeverageSlot slot = FindObjectsByType<BeverageSlot>(FindObjectsInactive.Exclude).FirstOrDefault(s => s.drink != null && s.drink.beansCost > 0);
        Check(slot != null && stock.ShelfCups > 0 && stock.CanMake(slot.drink) && !stock.CanBrew(slot.drink),
            "the machine empty, the shelf not: an order is still taken (a refill brings it), never \"sorry, we're out\"");
        yield return Photo("02-refilled");
    }

    // ---------- the two stocks shown as two things, the refill taught once (7 Nov 2026, Round 5, Builder T; his D14 A) ----------

    // His words (N156, 1 Nov): "it says that we have 30 cups and 29, but they still say that we're out... I wonder what kind of bug
    // is happening"; N172: "I have enough beans!". The café keeps its stock in two places and nothing showed the second. The back
    // shelf's own stock stands on its top as H's sleeves and bags (BackShelf: one for each RestockAdds there, the last part-used, at
    // most four of each): 9 of each there is one sleeve and one bag; the refill in hand takes them (what goes into the machine leaves
    // the shelf as he picks it up); put back, they stand there again; and from the machine's stand point, in first person, the shelf
    // emptied changes the photo's pixels where they stood. The stock is put back as it was after.
    IEnumerator TheStockOnTheShelf(ShopInventory stock, BackShelf shelf)
    {
        int cupsWas = stock.Cups, beansWas = stock.Beans, machineCupsWas = stock.MachineCups, machineBeansWas = stock.MachineBeans;
        stock.SetStock(12, 12, 3, 3);
        yield return Frames(2);
        if (!shelf.StockShowing)
        {
            Note($"H's sleeves and bags don't stand on the back shelf (no {StockCrate.SleevePrefab} / {StockCrate.BagPrefab} in the project, or " +
                 "Fixit Fidget › Days › Props 2 not run): the shelf's own stock isn't checked");
            stock.SetStock(cupsWas, beansWas, machineCupsWas, machineBeansWas);
            yield break;
        }
        BackShelf.ShownFor(stock, false, out int sleeves, out int bags);
        Check(sleeves == 1 && bags == 1 && shelf.SleevesShown == 1 && shelf.BagsShown == 1,
            $"9 cups and 9 beans on the back shelf: a sleeve and a bag stand on its top ({shelf.SleevesShown} and {shelf.BagsShown}; a pack is {stock.RestockAdds})");
        shelf.Interact(player);
        yield return Frames(2);
        Check(StockCrate.InHand(carry) != null && shelf.SleevesShown == 0 && shelf.BagsShown == 0,
            $"the refill in hand: its 9 of each leave the shelf with it ({shelf.SleevesShown} sleeve(s) and {shelf.BagsShown} bag(s) left standing)");
        shelf.Interact(player);
        yield return Frames(2);
        Check(StockCrate.InHand(carry) == null && shelf.SleevesShown == 1 && shelf.BagsShown == 1,
            $"put back, they stand there again ({shelf.SleevesShown} and {shelf.BagsShown})");
        yield return TheShelfFromTheMachine(stock, shelf);
        stock.SetStock(cupsWas, beansWas, machineCupsWas, machineBeansWas);
        yield return Frames(2);
    }

    // From the machine's stand point in first person, the view turned onto the back shelf's top (the plan: "the back shelf visible
    // from the machine"): the stock is on the screen, and the shelf emptied for one frame (none left there) changes the photo's
    // pixels inside the box where it stood.
    IEnumerator TheShelfFromTheMachine(ShopInventory stock, BackShelf shelf)
    {
        StationInteractable drinks = player.DrinksStation;
        CafeViewMode view = player.GetComponent<CafeViewMode>();
        if (drinks == null || drinks.StandPoint == null || view == null)
        {
            Note("no machine stand point or no view: the back shelf from the machine isn't photographed");
            yield break;
        }
        viewTaken = view;
        viewWasFirstPerson = view.FirstPersonSelected;
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        if (!view.FirstPersonSelected) view.SetFirstPerson(true);
        yield return AfterBlend();
        if (view.WalkingFirstPerson)
        {
            yield return LookAt(view, shelf.StockPoint);
            yield return Frames(3);
            Camera eye = Camera.main;
            bool standing = shelf.TryStockBounds(out Bounds stockBox);   // (computed before the check: the R3 lesson on CS0165)
            Rect box = eye != null && standing ? ScreenBox(eye, stockBox) : Rect.zero;
            float metres = Vector3.Distance(view.EyePoint, shelf.StockPoint);
            Check(box.width >= 8f && box.height >= 8f,
                $"from the machine's stand point, turned to the back shelf, its stock is on the screen ({metres:0.0} m away; {box.width:0} x {box.height:0} px)");
            if (box.width >= 8f && box.height >= 8f)
            {
                var shots = new Shots();
                yield return WithAndWithout(empty => stock.SetStock(empty ? 3 : 12, empty ? 3 : 12, 3, 3), shots);
                float diff = MeanDiff(shots, box, 12, 8);
                shots.Release();
                Check(diff >= .04f,
                    $"...and it visibly goes: the shelf emptied, its top changes in the photo's pixels ({diff:0.000} of a full change across the stock's " +
                    $"{box.width:0} x {box.height:0} px){(diff >= .04f ? "" : $"; in the way: {InTheWay(view.EyePoint, shelf.StockPoint)}")}");
            }
            yield return Photo("00a-the-back-shelf-from-the-machine");
        }
        else Note("no walking first person here: the back shelf from the machine isn't photographed");
        if (view.FirstPersonSelected != viewWasFirstPerson) { view.SetFirstPerson(viewWasFirstPerson); yield return AfterBlend(); }
        viewTaken = null;
    }

    // The plan (D14 A): "Teach the refill once, the first time the machine runs low, with a guide card like Day 1's." The machine at 3
    // of each for the first time: the refill's card comes up (its title, its step in the day's Now line budget, its quieter line) at
    // the top left under the Now line; the chip, bottom right, says the two numbers and what to do. (It goes once the refill is in,
    // and stays away the second time: checked as the lab goes on.)
    IEnumerator TheRefillTaught(ShopInventory stock)
    {
        yield return Until(() => RefillGuide.Showing, 2f, "the machine low for the first time: the refill's card comes up");
        if (lastWait)
        {
            string card = RefillGuide.Text;
            Check(card.Contains(RefillGuide.Title) && card.Contains(RefillGuide.StepWords) && card.Contains(RefillGuide.AlsoWords), $"...its words: \"{card}\"");
            Check(!WordBudget.Over(RefillGuide.StepWords, WordBudget.DayNowLine) && !WordBudget.Over(RefillGuide.AlsoWords, WordBudget.Note),
                $"...its step in the day's Now line budget ({WordBudget.Report(RefillGuide.StepWords, WordBudget.DayNowLine)}), its quieter line in a " +
                $"note's ({WordBudget.Report(RefillGuide.AlsoWords, WordBudget.Note)})");
            Rect onScreen = RefillGuide.OnScreen;
            Rect line = guide != null ? guide.CardOnScreen : default;
            Check(onScreen.width > 0f && onScreen.xMin < Screen.width * .25f && onScreen.yMin > Screen.height * .4f && (line.width <= 0f || onScreen.yMax <= line.yMin + 1f),
                $"...at the top left, {(line.width > 0f ? "under the Now line's card" : "under the tickets")} ({onScreen.xMin:0}-{onScreen.xMax:0} across, " +
                $"{Screen.height - onScreen.yMax:0}-{Screen.height - onScreen.yMin:0} px down)");
        }
        HudCorners corners = FindAnyObjectByType<HudCorners>();
        string chip = "Cups · " + stock.StockWords(ShopInventory.Pack.Cups);
        yield return Until(() => corners != null && corners.CupsChipShowing && corners.ChipsText.Contains(chip) && corners.ChipsText.Contains(HudCorners.RefillLine), 2f,
            $"the chip, bottom right, says the two stocks and what to do: \"{chip}\" over \"{HudCorners.RefillLine}\"");
        if (corners != null) Note($"  the chips: \"{corners.ChipsText}\"");
        yield return Photo("00b-the-refill-taught");
    }

    // The plan's "+12 cups, +12 beans" at the refill moment: the machine empty and the shelf with 12 of each and more, E on the back
    // shelf says so ("Refill: +12 cups, +12 beans"), and the refill pops the same words over the machine as it goes in. (From 3 of
    // each it is +9, as the lab's earlier refills say: the words are what goes in.)
    IEnumerator TheFullRefill(ShopInventory stock, BackShelf shelf, BeverageCupSupply take)
    {
        if (StockCrate.InHand(carry) != null || carry.Count > 0) { Note("Ace's hands aren't empty: the full refill isn't staged"); yield break; }
        stock.SetStock(24, 24, 0, 0);
        yield return Frames(2);
        string want = BackShelf.RefillLead + BeverageCupSupply.RefilledWords(ShopInventory.MachineHolds, ShopInventory.MachineHolds);
        Check(shelf.IsAvailable && shelf.Prompt == want, $"the machine empty, E on the back shelf: \"{shelf.Prompt}\" (wanted \"{want}\")");
        int refillsBefore = Downtime.Today.refills;
        shelf.Interact(player);
        yield return Seconds(.3f);
        if (StockCrate.InHand(carry) != null) take.Interact(player);   // at the stack, the lab's hand puts it in
        yield return Seconds(.3f);
        Check(stock.MachineCups == ShopInventory.MachineHolds && stock.MachineBeans == ShopInventory.MachineHolds && stock.ShelfCups == 12 && stock.ShelfBeans == 12
              && Downtime.Today.refills == refillsBefore + 1,
            $"refilled: the machine 12 of each, 12 of each left on the shelf ({stock.MachineCups} and {stock.MachineBeans} in it, {stock.ShelfCups} and {stock.ShelfBeans} there)");
        Check(Juice.LastWords == BeverageCupSupply.RefilledWords(ShopInventory.MachineHolds, ShopInventory.MachineHolds) && UiClock.Now - Juice.LastWordsAt < 1f,
            $"the refill's moment says what went in: \"{Juice.LastWords}\"");
        yield return Photo("01c-a-full-refill");
    }

    // ---------- the waiting jobs, marked in the world (7 Nov 2026, Round 5, Builder T; his D4 A) ----------

    // See the header. Day 3: the find, the gossip and a cup on a table, nobody needing Ace; each marked once, from above and in first
    // person; then a customer at the counter, and the quiet rings fade.
    IEnumerator TheWaitingJobsMarked()
    {
        // Day 3's settled guests at the open, as the chat lab asks for them (before the lab's first frame yields; put back after).
        forcedGuestsWas = PatronSpawner.ForceOpeningGuests;
        PatronSpawner.ForceOpeningGuests = true;
        forcedGuests = true;
        yield return Until(() => GuestGossip.Instance != null && GuestGossip.Instance.Untold.Count >= 1, 3f, "today has gossip to give a guest (Day 3's lines)");
        GuestGossip gossip = GuestGossip.Instance;
        ThriftShelf shelf = ThriftShelf.Instance;
        PatronSpawner.SeatOpeningGuestsNow();   // once a morning: a no-op when the spawner's open already seated them

        // The day's first customer heard (the find and the gossip wait for today's teaching), then turned away; the café's arrivals
        // held (Restore puts them back) and anyone already on the way turned away at the counter: nobody needs Ace.
        yield return Until(() => Downtime.AtTheCounter != null, 45f, "the day's first customer reaches the counter");
        if (!lastWait) yield break;
        CustomerBrain first = Downtime.AtTheCounter;
        heldSpawner = FindAnyObjectByType<CustomerSpawner>();
        if (heldSpawner != null)
        {
            spawnerWas = heldSpawner.enabled;
            heldSpawner.enabled = false;
        }
        first.HearIntake();
        yield return Until(() => Downtime.TeachingStarted && (shelf == null || shelf.TeachingStarted), 3f, $"{first.CustomerName} heard: today's teaching has begun");
        if (first.CanRefuse) first.RefuseJob();
        yield return TurnAwayTheRest(45f);
        Check(Downtime.NobodyNeedsAce, "nobody needs Ace now (the café's arrivals held; everyone on the way turned away at the counter)");

        // The three jobs: the find on offer on its shelf, a guest's cup on a table, a seated guest with a line.
        JobBase find = null;
        if (shelf != null)
        {
            yield return Until(() => shelf.Find != null && shelf.Offered && shelf.OnTheShelf, 5f, "today's thrift find is on offer, on its shelf");
            if (lastWait) find = shelf.Find;
        }
        else Check(false, "the thrift shelf is in the café (Fixit Fidget › Days › Props 1)");
        yield return Until(() => FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Any(p => p.IsSeated && !p.IsLeaving), 25f,
            "a guest is seated (Day 3's settled guests at the open, or a walk-in given 25 s to come in and sit)");
        bool someoneSat = lastWait;
        // The cup on the free table farthest from anyone seated, so its ring and a guest's don't share a table (nor their badges).
        var sitting = FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Where(p => p != null && p.IsSeated && !p.IsLeaving)
            .Select(p => p.transform.position).ToList();
        DirtyCup cup = null;
        TableSeat seat = null;
        foreach (TableSeat s in FindObjectsByType<TableSeat>(FindObjectsInactive.Exclude)
                     .Where(t => t != null && !t.RepairBar && t.IsAvailable)
                     .OrderByDescending(t => sitting.Count == 0 ? 0f : sitting.Min(at => Flat(at - t.transform.position).magnitude)))
        {
            cup = DirtyCup.Place(s, guests: true);
            if (cup != null) { seat = s; break; }
        }
        Check(cup != null, $"a guest's used cup is left on a table ({(seat != null ? SeatTags.ZoneOf(seat) : "no table took one")})");
        PatronBrain guest = null;
        if (someoneSat && gossip != null)
        {
            gossip.DealNow();
            yield return Until(() => gossip.Holding >= 1, 5f, "a seated guest has a line (a \"…\" over them)");
            guest = FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).FirstOrDefault(p => p != null && !p.IsLeaving && gossip.Holds(p));
        }
        yield return Until(() => DayOneGuideUI.ShowingWaitingJob != Downtime.Job.None, 30f, "in the quiet moment the Now line names one of them");
        Note($"the Now line names the {DayOneGuideUI.ShowingWaitingJob.ToString().ToLowerInvariant()}: \"{(guide != null ? NoteSubjects.Plain(guide.NowText) : "")}\"; " +
             "the others are to wear quiet rings");
        yield return Until(() => WaitingMarks.Alpha >= .99f, 2f, "the quiet rings are in (nobody needs Ace)");

        CafeViewMode view = player.GetComponent<CafeViewMode>();
        Check(view != null, "Ace's view is found");
        if (view == null) yield break;
        viewTaken = view;
        viewWasFirstPerson = view.FirstPersonSelected;
        if (view.FirstPersonSelected) { view.SetFirstPerson(false); yield return AfterBlend(); }
        yield return EachJobMarked(view, "from above", shelf, find, cup, guest, gossip, "m");
        view.SetFirstPerson(true);
        yield return AfterBlend();
        if (view.WalkingFirstPerson) yield return EachJobMarked(view, "in first person", shelf, find, cup, guest, gossip, "n");
        else Note("no walking first person here: the marks in first person aren't checked");
        if (view.FirstPersonSelected != viewWasFirstPerson) { view.SetFirstPerson(viewWasFirstPerson); yield return AfterBlend(); }
        viewTaken = null;

        // Somebody new reaches the counter: a customer always wins. The quiet rings fade, and the Now line is theirs.
        CustomerSpawner spawner = heldSpawner;
        if (spawner != null)
        {
            spawner.enabled = spawnerWas;
            heldSpawner = null;   // given back: nothing for Restore to put back
            typeof(CustomerSpawner).GetMethod("Spawn", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(spawner, null);
        }
        int ringsBefore = WaitingMarks.Count;
        yield return Until(() => Downtime.AtTheCounter != null, 60f, "somebody new walks in and reaches the counter");
        if (!lastWait) yield break;
        float reached = UiClock.Now;
        yield return Until(() => WaitingMarks.Alpha <= .01f, 1.5f, $"...and the quiet rings ({ringsBefore} on the screen) fade: a customer always wins");
        if (lastWait)
            Check(UiClock.Now - reached <= WaitingMarks.LookEvery + WaitingMarks.FadeSeconds + .3f, $"...within {UiClock.Now - reached:0.00} s of their reaching it");
        yield return Until(() => DayOneGuideUI.ShowingWaitingJob == Downtime.Job.None, 2f, "...and no waiting job on the Now line: it is theirs");
        yield return Photo("m9-somebody-at-the-counter");
    }

    // Each job marked once, in one view: the find (from in front of its shelf), the table (a step from its cups), the guest (a step
    // from them), Ace standing by each in turn (from above the camera frames him; in first person the view turned onto it). The Now
    // line's job wears its ring (GuideMark), every other a quiet ring (WaitingMarks), never both; the quiet rings on the screen are
    // still and found in the photo's pixels.
    IEnumerator EachJobMarked(CafeViewMode view, string how, ThriftShelf shelf, JobBase find, DirtyCup cup, PatronBrain guest, GuestGossip gossip, string shot)
    {
        bool overhead = !view.FirstPersonSelected;
        if (find != null && shelf != null)
        {
            yield return StandBy(view, DeviceBounds.Centre(find.gameObject), shelf.transform.forward, overhead ? 1f : .5f);
            string mark = MarkOf(null, find.transform, Vector3.zero, out bool byLine, out bool quiet);
            Check(byLine != quiet, $"{how}: the find on its shelf wears {mark}");
            Check(WaitingMarks.FindLit && Vector3.Distance(WaitingMarks.FindLightPoint, TopOf(find)) < .2f,
                $"{how}: ...and is lit in its cubby (its lamp {(WaitingMarks.FindLit ? $"{Vector3.Distance(WaitingMarks.FindLightPoint, TopOf(find)) * 100f:0} cm over it" : "OFF")})");
            JobMarker thriftTag = find.GetComponentInChildren<JobMarker>(true);
            Check(thriftTag != null && thriftTag.IsThrift && thriftTag.PriceMarkShowing,
                $"{how}: ...and wears its thrift tag, the price mark on it ({(thriftTag == null ? "no tag" : !thriftTag.IsThrift ? "not a thrift tag" : thriftTag.PriceMarkShowing ? "up" : "not up")})");
            yield return RingsHere(how, shot + "1-the-find");
            yield return LitInThePixels(find, how, shot + "1b-the-find-lit", !overhead);
        }
        if (cup != null)
        {
            Vector3 at = DeviceBounds.Centre(cup.gameObject);
            yield return StandBy(view, at, TowardTheCounter(at), 1.3f);
            string mark = MarkOf(null, null, at, out bool byLine, out bool quiet);
            Check(byLine != quiet, $"{how}: the table with the guest's cup wears {mark}");
            Check(cup.table != null && cup.table.Badge != 0 && Juice.MarkShowing(cup.table.Badge, out _), $"{how}: ...and its mess badge is over it");
            yield return RingsHere(how, shot + "2-the-table");
        }
        if (guest != null)
        {
            Vector3 head = Barks.HeadPointOf(guest.transform);
            yield return StandBy(view, head, TowardTheCounter(guest.transform.position), 1.5f);
            string mark = MarkOf(guest.transform, null, Vector3.zero, out bool byLine, out bool quiet);
            Check(byLine != quiet, $"{how}: the guest with gossip ({guest.name}) wears {mark}");
            if (overhead) yield return TheDotsFromAbove(gossip, guest, shot + "3b-the-dots-from-above");
            yield return RingsHere(how, shot + "3-the-guest");
        }
    }

    // The job's mark now, in words: the Now line's own ring (GuideMark: it names one job) or a quiet ring (WaitingMarks). A guest by
    // their transform, the find by its transform, a table by its cups' middle (within TableReach).
    static string MarkOf(Transform person, Transform thing, Vector3 table, out bool byLine, out bool quiet)
    {
        GuideMark mark = GuideMark.Instance;
        bool showing = mark != null && mark.Showing;
        if (person != null) byLine = showing && mark.Who == person;
        else if (thing != null) byLine = showing && mark.Follow == thing;
        else
        {
            Vector3 gap = showing ? mark.Point - table : Vector3.zero;
            gap.y = 0f;
            byLine = showing && mark.Who == null && mark.Follow == null && mark.Point != Vector3.zero && gap.magnitude <= Downtime.TableReach;
        }
        quiet = person != null ? WaitingMarks.TryGet(person, out _)
              : thing != null ? WaitingMarks.TryGet(thing, out _)
              : WaitingMarks.TryGetTable(table, Downtime.TableReach, out _);
        return byLine && quiet ? "TWO rings (the Now line's and a quiet one)" : byLine ? "the Now line's ring (GuideMark)" : quiet ? "a quiet ring (WaitingMarks)" : "NO ring";
    }

    // The quiet rings on the screen here: still, and found in the pixels; or, when the one here is the Now line's, a photo.
    IEnumerator RingsHere(string how, string photo)
    {
        if (WaitingMarks.Count == 0)
        {
            Note($"{how}: no quiet ring on the screen here");
            yield return Photo(photo);
            yield break;
        }
        yield return RingsStill(how);
        yield return RingsInThePixels(how, photo);
    }

    // D5 stands, "nothing else bounces": the quiet rings don't breathe. Over half a second, nothing moving, each keeps its size.
    IEnumerator RingsStill(string how)
    {
        List<float> sizes = WaitingMarks.DrawnNow.Select(d => d.radius).OrderBy(r => r).ToList();
        float most = 0f;
        float until = Time.realtimeSinceStartup + .5f;
        while (Time.realtimeSinceStartup < until)
        {
            yield return null;
            List<float> now = WaitingMarks.DrawnNow.Select(d => d.radius).OrderBy(r => r).ToList();
            if (now.Count != sizes.Count) continue;
            for (int i = 0; i < now.Count; i++) most = Mathf.Max(most, Mathf.Abs(now[i] - sizes[i]));
        }
        Check(most <= 1f, $"{how}: the quiet rings are still, no breath ({sizes.Count} ring(s); their size changed {most:0.0} px at most over half a second)");
    }

    // The quiet rings on the screen now, found in the photo's pixels: at the middle of each one's stroke, at twelve, three, six and
    // nine o'clock, the frame with the rings' canvas is amber (the guide's rim, BenchOutline.Guide at RingAlpha) and differs from the
    // frame without it (switched off for one frame), at the stroke or at the ink band just inside it. A point off the screen isn't
    // counted, nor is a ring with fewer than three points on it (at the screen's edge); one under a badge drawn over it (the "…" over a
    // head can sit on its top) may miss: three of four must show.
    IEnumerator RingsInThePixels(string how, string photo)
    {
        Canvas canvas = WaitingMarks.RingsCanvas;
        if (canvas == null || WaitingMarks.Count == 0) { Check(false, $"{how}: a quiet ring on the screen to find in the pixels"); yield break; }
        var drawn = new List<WaitingMarks.Drawn>();
        var shots = new Shots();
        yield return WithAndWithout(off => canvas.enabled = !off, shots, () => drawn.AddRange(WaitingMarks.DrawnNow));
        var found = new List<string>();
        int measured = 0, shown = 0;
        try
        {
            foreach (WaitingMarks.Drawn d in drawn)
            {
                int seen = 0, counted = 0;
                float ink = d.middle - d.stroke * .5f - WaitingMarks.Inner * (d.stroke / WaitingMarks.Stroke) * .5f;
                foreach (Vector2 dir in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
                {
                    Vector2 p = d.centre + dir * d.middle;
                    if (p.x < 2f || p.y < 2f || p.x > Screen.width - 3f || p.y > Screen.height - 3f) continue;
                    counted++;
                    Color best = Color.black;
                    float moved = 0f;
                    for (int k = -1; k <= 1; k++)   // a pixel either way across the stroke (a ring sits to a fraction of a pixel)
                    {
                        Vector2 q = d.centre + dir * (d.middle + k);
                        Color a = shots.With(q);
                        if (a.r - a.b > best.r - best.b) best = a;
                        moved = Mathf.Max(moved, Diff(a, shots.Without(q)));
                    }
                    Vector2 inner = d.centre + dir * ink;
                    moved = Mathf.Max(moved, Diff(shots.With(inner), shots.Without(inner)));
                    if (Amber(best) && moved >= .1f) seen++;
                }
                if (counted < 3) { found.Add($"{d.job} at the edge"); continue; }
                measured++;
                if (seen >= 3) shown++;
                found.Add($"{d.job} {seen}/{counted}");
            }
        }
        finally { shots.Release(); }
        Check(measured > 0 && shown == measured,
            $"{how}: every quiet ring is drawn, in the photo's pixels: amber at its stroke and gone with the rings' canvas off ({shown} of {measured}: {string.Join(", ", found)})");
        yield return Photo(photo);
    }

    // The find lit on its shelf, in the photo's pixels: its drawn box on the screen is brighter with its lamp than with the lamp off for
    // one frame (WaitingMarks.LabLampOff). From above the find sits low in its cubby behind the crate's board, so there it is a note.
    IEnumerator LitInThePixels(JobBase find, string how, string photo, bool asCheck)
    {
        Camera eye = Camera.main;
        Bounds b = default;
        bool boxed = find != null && DeviceBounds.TryGet(find.gameObject, out b);
        Rect box = eye != null && boxed ? ScreenBox(eye, b) : Rect.zero;
        if (!WaitingMarks.FindLit || box.width < 6f || box.height < 6f)
        {
            string why = $"{how}: the find's light isn't measured (its lamp {(WaitingMarks.FindLit ? "lit" : "NOT lit")}; the find {box.width:0} x {box.height:0} px on the screen)";
            if (asCheck) Check(false, why);
            else Note(why);
            yield break;
        }
        var shots = new Shots();
        yield return WithAndWithout(off => WaitingMarks.LabLampOff = off, shots);
        float gain = MeanGain(shots, box, 12, 8);
        shots.Release();
        string words = $"{how}: the find is lit, in the photo's pixels (its {box.width:0} x {box.height:0} px box {gain:+0.000;-0.000} brighter with its lamp than without)";
        if (!asCheck)
        {
            Note("  " + words);
            yield break;
        }
        Check(gain >= .02f, words);
        yield return Photo(photo);
    }

    // The gossip's "…" over the guest, from above (his D4 A: "readable from above"): up and on the screen, at the overhead badges'
    // size (Juice.MarkerSizeOverhead: 64 px at 1080p since 2 Nov, from 46), and drawn: its middle differs with the badges' canvas and
    // without (off for one frame).
    IEnumerator TheDotsFromAbove(GuestGossip gossip, PatronBrain guest, string photo)
    {
        int id = DotsOf(gossip, guest);
        bool up = Juice.MarkShowing(id, out Vector2 at);
        Check(id != 0 && up && at.x >= 0f && at.y >= 0f && at.x <= Screen.width && at.y <= Screen.height,
            $"from above: the \"…\" is up over {guest.name}, on the screen ({(id == 0 ? "its badge not found" : up ? $"at {at.x:0}, {at.y:0}" : "not up")})");
        GameObject screen = GameObject.Find("Juice screen");
        Canvas badges = screen != null ? screen.GetComponent<Canvas>() : null;
        float scale = badges != null && badges.scaleFactor > 0f ? badges.scaleFactor : Screen.height / 1080f;
        float size = Juice.MarkerSizeNow * scale;
        Check(Juice.Overhead && Juice.MarkerSizeNow >= Juice.MarkerSizeOverhead - .5f,
            $"from above: ...at the overhead badges' size, readable ({Juice.MarkerSizeNow:0} px at 1080p, {size:0} on this {Screen.height} px screen; {Juice.MarkerSizeOverhead:0} from above)");
        if (!up || badges == null)
        {
            Note("the badges' canvas (\"Juice screen\") isn't found, or the \"…\" isn't up: it isn't measured in the pixels");
            yield break;
        }
        float half = size * .35f;
        Rect square = new Rect(at.x - half, at.y + size * .5f - half, 2f * half, 2f * half);   // (its foot is at its point: Juice's pivot)
        var shots = new Shots();
        yield return WithAndWithout(off => badges.enabled = !off, shots);
        float diff = MeanDiff(shots, square, 8, 8);
        shots.Release();
        Check(diff >= .08f, $"from above: ...and drawn: its middle {2f * half:0} px square changes {diff:0.000} with the badges' canvas and without, in the photo's pixels");
        yield return Photo(photo);
    }

    // The "…" badge's handle over a guest (GuestGossip keeps it with the line it deals them: MarkOf, since 7 Nov 2026; it was read
    // by reflection on the private list until E's file could take the reading).
    static int DotsOf(GuestGossip gossip, PatronBrain guest) => gossip != null && guest != null ? gossip.MarkOf(guest) : 0;

    // Everyone still coming in is heard and turned away as they reach the counter (the game's own refusal), until every customer in
    // the café is on their way out, or the time is up.
    IEnumerator TurnAwayTheRest(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until)
        {
            bool coming = false;
            foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            {
                if (c == null || !c.isActiveAndEnabled || c.IsLeaving) continue;
                if (c.CanHearIntake) c.HearIntake();
                if (c.CanRefuse) c.RefuseJob();
                if (!c.IsLeaving) coming = true;
            }
            if (!coming) yield break;
            yield return null;
        }
        Note($"someone was still on the way in after {seconds:0} s: they may reach the counter during the checks");
    }

    // 7 Nov 2026 (Round 5, Builder T; his D4 A: "make the waiting jobs visible, not written"): a second guest's cup on a table at least
    // 2.5 m from the first. From above, Ace between the two: the Now line names one table (its ring), the other wears a quiet ring
    // (WaitingMarks), none ringed twice, found in the pixels; then Ace clears the second (the two trips by the game's own calls since
    // fix round 4: below), and the lab goes on with the first, as before.
    IEnumerator TheOtherTable(TableSeat seat, DirtyCup cup)
    {
        if (seat == null || cup == null) yield break;
        Vector3 here = seat.transform.position;
        TableSeat other = null;
        DirtyCup second = null;
        foreach (TableSeat s in FindObjectsByType<TableSeat>(FindObjectsInactive.Exclude)
                     .Where(t => t != null && !t.RepairBar && t.IsAvailable && Flat(t.transform.position - here).magnitude >= 2.5f * Downtime.TableReach)
                     .OrderBy(t => Flat(t.transform.position - here).magnitude))
        {
            second = DirtyCup.Place(s, guests: true);
            if (second != null) { other = s; break; }
        }
        if (second == null)
        {
            Note("no free table 2.5 m or more from the first: the quiet ring on a second table isn't checked");
            yield break;
        }
        CafeViewMode view = player.GetComponent<CafeViewMode>();
        bool firstPersonWas = view != null && view.FirstPersonSelected;
        if (view != null)
        {
            viewTaken = view;
            viewWasFirstPerson = firstPersonWas;
            if (firstPersonWas) { view.SetFirstPerson(false); yield return AfterBlend(); }
        }
        Vector3 a = DeviceBounds.Centre(cup.gameObject), b = DeviceBounds.Centre(second.gameObject);
        Vector3 mid = (a + b) * .5f, across = Flat(b - a);
        float floor = player.CounterStation != null && player.CounterStation.StandPoint != null ? player.CounterStation.StandPoint.position.y : 0f;
        PutAce(new Vector3(mid.x, floor, mid.z), Quaternion.LookRotation(across.sqrMagnitude > 1e-6f ? across : Vector3.forward).eulerAngles.y);
        yield return AfterBlend();
        yield return Seconds(WaitingMarks.LookEvery + WaitingMarks.FadeSeconds + .2f);
        string atFirst = MarkOf(null, null, a, out bool firstLine, out bool firstQuiet);
        string atOther = MarkOf(null, null, b, out bool otherLine, out bool otherQuiet);
        Check(firstLine != firstQuiet && otherLine != otherQuiet && firstLine != otherLine,
            $"two tables with cups: the Now line names one (its ring), the other wears a quiet ring, none ringed twice " +
            $"(the {SeatTags.ZoneOf(seat)}: {atFirst}; the {SeatTags.ZoneOf(other)}: {atOther})");
        if (WaitingMarks.Count > 0) yield return RingsInThePixels("two tables with cups", "01b-the-other-table-ringed");
        else yield return Photo("01b-the-other-table-ringed");
        // Fix round 4 (J, 7 Nov 2026; his Mac's second run: "...and Ace clears the second table, one press: its seat is free again"
        // FAILED, and every count of the first table's trips after it read two stacks). This leg was written on the one press of his
        // 6 Oct call (its base had no TableCups); since his n8 a ("Carry the cups to the tray, then wipe") a press gathers and the
        // seats free at the tray, so its press left the second table's cup in one of Ace's hands for the rest of the lab: the first
        // table's press filled the other hand, and the tray took both. The second table is cleared now as the chore goes, by the
        // game's own calls without the walk (MessTable.ClearAllTheWay: the press's gather, the set-down at the tray, the wipe), and
        // the leg ends with Ace's hands empty, so the first table's trips start as a player's do.
        int cleared = Downtime.Today.tablesCleared;
        MessTable otherTable = second.table;
        bool cleaned = otherTable != null && second.IsAvailable && otherTable.ClearAllTheWay(player);
        yield return Seconds(.5f);
        Check(cleaned && other.IsAvailable && Downtime.Today.tablesCleared == cleared + 1 && otherTable.Now == MessTable.Stage.Done && carry.Count == 0,
            $"...and Ace clears the second table (its cup to the tray, then the wipe): its seat is free again, his hands empty ({carry.Count} full)");
        if (view != null && view.FirstPersonSelected != firstPersonWas) { view.SetFirstPerson(firstPersonWas); yield return AfterBlend(); }
        viewTaken = null;
    }

    // ---------- finding things in the pixels, and standing by them (7 Nov 2026, Round 5) ----------

    // Ace a step from a point, on the `side` given (flattened; none: the side he is on), facing it; in first person the view turned
    // onto it. Then a moment for the camera to come after him (it follows with a little lag), and the rings have looked the room
    // over again (four times a second).
    IEnumerator StandBy(CafeViewMode view, Vector3 point, Vector3 side, float metres)
    {
        side.y = 0f;
        if (side.sqrMagnitude < 1e-6f) { side = player.transform.position - point; side.y = 0f; }
        side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.back;
        float floor = player.CounterStation != null && player.CounterStation.StandPoint != null ? player.CounterStation.StandPoint.position.y : 0f;
        PutAce(new Vector3(point.x, floor, point.z) + side * metres, Quaternion.LookRotation(-side).eulerAngles.y);
        yield return Frames(4);
        yield return AfterBlend();
        if (view.WalkingFirstPerson) yield return LookAt(view, point);
        yield return Seconds(Mathf.Max(.6f, WaitingMarks.LookEvery + .1f));
    }

    // From a point toward the till (the room's side of a table or a guest, mostly), flattened.
    Vector3 TowardTheCounter(Vector3 from)
    {
        Transform till = player.CounterStation != null ? player.CounterStation.StandPoint : null;
        Vector3 d = (till != null ? till.position : player.transform.position) - from;
        d.y = 0f;
        return d;
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    static Vector3 TopOf(JobBase find)
    {
        if (find == null) return Vector3.zero;
        bool boxed = DeviceBounds.TryGet(find.gameObject, out Bounds b);
        return boxed ? new Vector3(b.center.x, b.max.y, b.center.z) : find.transform.position;
    }

    // What the line from the eye to a point meets first (Ace's own colliders aside), for a note.
    string InTheWay(Vector3 eye, Vector3 point)
    {
        Vector3 d = point - eye;
        float distance = d.magnitude;
        if (distance < .01f) return "nothing";
        RaycastHit[] hits = Physics.RaycastAll(eye, d / distance, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
        foreach (RaycastHit hit in hits)
            if (!hit.collider.transform.IsChildOf(player.transform)) return $"{hit.collider.name}, {hit.distance:0.00} m from the eye";
        return "nothing";
    }

    // A box in the world as it lands on the screen (pixels from the bottom left), cut to the screen; empty when any of it is behind
    // the camera.
    static Rect ScreenBox(Camera eye, Bounds box)
    {
        if (eye == null) return Rect.zero;
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
            Vector3 s = eye.WorldToScreenPoint(corner);
            if (s.z <= eye.nearClipPlane) return Rect.zero;
            xMin = Mathf.Min(xMin, s.x);
            xMax = Mathf.Max(xMax, s.x);
            yMin = Mathf.Min(yMin, s.y);
            yMax = Mathf.Max(yMax, s.y);
        }
        xMin = Mathf.Max(0f, xMin);
        yMin = Mathf.Max(0f, yMin);
        xMax = Mathf.Min(Screen.width, xMax);
        yMax = Mathf.Min(Screen.height, yMax);
        return xMax > xMin && yMax > yMin ? Rect.MinMaxRect(xMin, yMin, xMax, yMax) : Rect.zero;
    }

    // Two frames of one moment: as it is, and the next with one thing off (a canvas, the find's lamp, the shelf's stock).
    sealed class Shots
    {
        public Texture2D withIt, withoutIt;
        public float sx = 1f, sy = 1f;
        public Color With(Vector2 p) => At(withIt, p);
        public Color Without(Vector2 p) => At(withoutIt, p);

        Color At(Texture2D shot, Vector2 p)
        {
            if (shot == null) return Color.clear;
            int x = Mathf.Clamp(Mathf.RoundToInt(p.x * sx), 0, shot.width - 1), y = Mathf.Clamp(Mathf.RoundToInt(p.y * sy), 0, shot.height - 1);
            return shot.GetPixel(x, y);
        }

        public void Release()
        {
            if (withIt != null) UnityEngine.Object.Destroy(withIt);
            if (withoutIt != null) UnityEngine.Object.Destroy(withoutIt);
            withIt = withoutIt = null;
        }
    }

    // The frame as it is (`atWith` runs at its end, before it is taken: where things were drawn in it), then the next frame with
    // `off(true)`, then `off(false)` again.
    IEnumerator WithAndWithout(Action<bool> off, Shots shots, Action atWith = null)
    {
        yield return new WaitForEndOfFrame();
        atWith?.Invoke();
        shots.withIt = ScreenCapture.CaptureScreenshotAsTexture();
        off(true);
        try
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            shots.withoutIt = ScreenCapture.CaptureScreenshotAsTexture();
        }
        finally { off(false); }
        shots.sx = shots.withIt.width / (float)Mathf.Max(1, Screen.width);
        shots.sy = shots.withIt.height / (float)Mathf.Max(1, Screen.height);
    }

    static float Diff(Color a, Color b) => (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b)) / 3f;
    static float Luminance(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;
    // The guide's rim over anything (BenchOutline.Guide, 1 .70 .22, at RingAlpha .8): red high, then green, then blue.
    static bool Amber(Color c) => c.r > .55f && c.r >= c.g && c.g >= c.b && c.r - c.b > .3f;

    static float MeanDiff(Shots shots, Rect r, int across, int down)
    {
        float sum = 0f;
        int n = 0;
        for (int i = 0; i < across; i++)
            for (int j = 0; j < down; j++)
            {
                var p = new Vector2(r.xMin + r.width * (i + .5f) / across, r.yMin + r.height * (j + .5f) / down);
                sum += Diff(shots.With(p), shots.Without(p));
                n++;
            }
        return n > 0 ? sum / n : 0f;
    }

    static float MeanGain(Shots shots, Rect r, int across, int down)
    {
        float sum = 0f;
        int n = 0;
        for (int i = 0; i < across; i++)
            for (int j = 0; j < down; j++)
            {
                var p = new Vector2(r.xMin + r.width * (i + .5f) / across, r.yMin + r.height * (j + .5f) / down);
                sum += Luminance(shots.With(p)) - Luminance(shots.Without(p));
                n++;
            }
        return n > 0 ? sum / n : 0f;
    }

    // ---------- the crate at the machine: what a player can aim at (2 Nov 2026) ----------

    // The spots on the machine a player can aim at: the crosshair's ray (first person, the drinks close-up) and E's reach from above
    // (an overlap round Ace) both meet the machine's colliders, each giving the Interactable nearest up its parents (PlayerInteractor:
    // FindFirstPersonFloorTarget, FindStationTarget, FindFloorTargetAmong). One entry per thing. A collider whose nearest Interactable
    // is the station itself goes in `solid`: the crosshair stops on it and nothing takes the crate there (the housing, before 1 Nov).
    // A cup standing in a pad keeps its own line (taken with the free hand), so it isn't a spot for the crate.
    static List<Interactable> MachineSpots(StationInteractable drinks, List<string> solid)
    {
        var spots = new List<Interactable>();
        foreach (Collider part in drinks.GetComponentsInChildren<Collider>())
        {
            if (part == null || !part.enabled) continue;
            Interactable it = part.GetComponentInParent<Interactable>();
            if (it == null || it is StationInteractable) { solid.Add(part.name); continue; }
            if (it is ItemInteractable || spots.Contains(it)) continue;
            spots.Add(it);
        }
        return spots;
    }

    static string Spot(Interactable it) => it == null ? "nothing" : $"{it.name} ({it.GetType().Name})";

    // E is the machine's: one of its spots, or from above its offer.
    static bool IsMachines(Interactable it) => PlayerInteractor.IsDrinksThing(it) || it is StationCloseUp;

    // Where the crosshair meets a spot: its collider's middle; the housing above the paddles, where a player sees it (its middle
    // is behind the cup pads and the paddles).
    static Vector3 SeenPoint(Interactable it)
    {
        Collider part = it.GetComponent<Collider>();
        if (part == null) part = it.GetComponentInChildren<Collider>();
        if (part == null) return it.transform.position;
        Bounds b = part.bounds;
        return it is CrateTaker ? b.center + Vector3.up * (b.extents.y * .8f) : b.center;
    }

    // The first solid thing on the line from the eye to the point (or a trigger of the machine's own) is part of the machine: the
    // crosshair turned there is on the machine (PlayerInteractor's ray stops at the first solid thing too). Ace's own colliders
    // don't count.
    bool MachineInSight(StationInteractable drinks, Vector3 eye, Vector3 point)
    {
        Vector3 d = point - eye;
        float distance = d.magnitude;
        if (distance < .01f) return true;
        RaycastHit[] hits = Physics.RaycastAll(eye, d / distance, distance + .05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(player.transform)) continue;
            if (hit.collider.transform.IsChildOf(drinks.transform)) return true;
            if (!hit.collider.isTrigger) return false;
        }
        return false;
    }

    // First person: the view turned onto a point, as a mouse turns it, from the view's own eye (the camera trails a frame).
    static IEnumerator LookAt(CafeViewMode view, Vector3 point)
    {
        Vector2 a = AimAssist.Angles(view.EyePoint, point);
        view.LookTo(a.x, a.y);
        yield return Frames(3);
    }

    // The camera has finished blending to the view just chosen (the crosshair's ray comes from the camera on screen).
    IEnumerator AfterBlend()
    {
        yield return Frames(3);
        CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
        yield return Await(() => brain == null || !brain.IsBlending, 4f);
        yield return Frames(3);
    }

    // Ace where a player stands, his FEET on the point: a stand point is on the floor (the drinks one at y 0.00 in the scene) and
    // Ace's origin is his middle, so moving him to it as it is buried him a metre deep (Round 0's run: his eye under the counter,
    // the crosshair met nothing on the machine). PlayerInteractor.EnterStation and StationsCheck.PutAce keep his height for the
    // same reason. CafeLabDirector.MoveAce (the café lab's) takes the point as it is given.
    void PutAce(Vector3 feet, float yaw)
    {
        CharacterController body = player.GetComponent<CharacterController>();
        float below = body != null ? body.center.y - body.height * .5f : -1f;   // the capsule's feet below Ace's origin
        Vector3 at = feet;
        at.y = feet.y - below + .02f;
        CafeLabDirector.Instance.MoveAce(at, yaw);
    }

    // How far from the drinks stand point the overhead offer reaches (PlayerInteractor's Station Enter Range; 1.5 m in the scene).
    float OfferRange()
    {
        var field = typeof(PlayerInteractor).GetField("stationEnterRange",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return field != null && field.GetValue(player) is float range ? range : 1.5f;
    }

    // One crate in: the machine back to 12 of each from the shelf (9 of each), the crate gone, one refill counted, the moment's words.
    void Refilled(string where, int shelfCupsBefore, int shelfBeansBefore, int refillsBefore)
    {
        ShopInventory stock = ShopInventory.Instance;
        if (stock == null) return;
        Check(stock.MachineCups == ShopInventory.MachineHolds && stock.MachineBeans == ShopInventory.MachineHolds
              && stock.ShelfCups == shelfCupsBefore - 9 && stock.ShelfBeans == shelfBeansBefore - 9,
            $"refilled {where}: the machine back to 12 of each, 9 of each from the shelf ({stock.ShelfCups} cups, {stock.ShelfBeans} beans left there)");
        Check(StockCrate.InHand(carry) == null && Downtime.Today.refills == refillsBefore + 1, "the crate is used up; one refill counted");
        Check(Juice.LastWords == BeverageCupSupply.RefilledWords(9, 9) && UiClock.Now - Juice.LastWordsAt < 1f,
            $"the refill's moment says what went in: \"{Juice.LastWords}\"");
    }
}
