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
//     the window table.", its pin over the table, nobody needing Ace), and one press clears it (the seat is free again).
//   * CHAT WITH A SEATED GUEST (Day 2): once the day's first customer is heard, a seated guest has a "…"; one press, they say
//     their line and the notebook learns its fact under who it's about; no conversation, nothing held. It asks for Day 2's
//     settled guests at the open (PatronSpawner.ForceOpeningGuests, put back after), as the real game seats them (26 Oct 2026).
//   * RESTOCK BY HAND (Day 2): the machine at 3, the back shelf's crate in one hand ("Take cups and beans"), put back with one
//     press, then "Refill the machine" on the machine fills it to 12 of each (from above, then in first person with a second
//     crate); two full hands get "Hands full"; an order is never refused while the shelf has stock.
// Report and photos: Logs/Days/waiting-<mode>-<time>/. The last console line: "[Waiting jobs] All N checks passed." or
// "[Waiting jobs] N of M checks FAILED. <folder>".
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
// ROUND 1 (1 Nov 2026, his D16): the stack gives a second cup only when an order needs one (the two full hands: one cup from the
// stack, the other put in by the lab's hand), and the return takes a hold ("Hold to put the cup back": a tap keeps the cup;
// FinishHold is the deed).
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
    public enum Mode { Find, Table, Chat, Refill }
    public Mode mode = Mode.Find;

    protected override string Title => $"The things to do while waiting: {Words(mode)} - play check";
    protected override string Tag => "[Waiting jobs]";

    public static string Words(Mode m) => m switch
    {
        Mode.Find => "the find gives way",
        Mode.Table => "clear the tables",
        Mode.Chat => "chat with a seated guest",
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

    // 26 Oct 2026 (Mac run fix): the settled guests' switch is static, so it goes back to what it was when the check ends.
    protected override void Restore()
    {
        if (forcedGuests) PatronSpawner.ForceOpeningGuests = forcedGuestsWas;
        forcedGuests = false;
        if (viewTaken != null && viewTaken.FirstPersonSelected != viewWasFirstPerson) viewTaken.SetFirstPerson(viewWasFirstPerson);
        viewTaken = null;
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
        if (findView != null)
        {
            if (!findView.FirstPersonSelected) findView.SetFirstPerson(true);
            yield return AfterBlend();
            if (findView.WalkingFirstPerson) yield return LookAt(findView, shelf.TickPoint);
            yield return Seconds(.4f);
            yield return SellsWordBesideTheTick(shelf, "in first person", "03c-sells-tonight-first-person");
            if (findView.WalkingFirstPerson) yield return TheWordGoesWithItsTick(findView, shelf);
            else Note("in first person the view can't be turned here: the word at the screen's edges isn't checked");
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

    // The tick's word (ThriftShelf, 2 Nov 2026): "Sells tonight · $55" with the find's own sale, beside the tick, inside the screen.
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

    IEnumerator ClearTheTables()
    {
        TableSeat seat = null;
        DirtyCup cup = null;
        foreach (TableSeat s in FindObjectsByType<TableSeat>(FindObjectsInactive.Exclude))
        {
            if (s == null || s.RepairBar || !s.IsAvailable) continue;
            cup = DirtyCup.Place(s, guests: true);
            if (cup != null) { seat = s; break; }
        }
        Check(cup != null && seat != null, $"a guest's used cup is left on a table ({(seat != null ? SeatTags.ZoneOf(seat) : "no table took one")})");
        if (cup == null) yield break;
        yield return Seconds(.5f);
        Check(cup.OnTheTable && !seat.IsAvailable, "its seat is taken by the cup until Ace clears it (nobody sits at a dirty table)");
        Check(cup.table != null && cup.table.Badge != 0 && Juice.MarkShowing(cup.table.Badge, out _), "the mess badge is over the table");
        Check(cup.IsAvailable && cup.Prompt == LodgerStory.ClearPrompt, $"E on it: \"{cup.Prompt}\"");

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

        // 1 Nov 2026 (N029: "I shouldn't be allowed to clean the table if I have two cups in my hand."): with both hands full the
        // table says why instead, as a reason, and the press clears nothing; a hand freed, it clears as before.
        GameObject cupPrefab = FindObjectsByType<BeverageCupSupply>(FindObjectsInactive.Exclude).Where(supply => supply != null && !supply.discard && supply.cupPrefab != null).Select(supply => supply.cupPrefab).FirstOrDefault();
        if (cupPrefab != null && carry.Count == 0)
        {
            DrinkJob left = Instantiate(cupPrefab).GetComponent<DrinkJob>(), right = Instantiate(cupPrefab).GetComponent<DrinkJob>();
            bool full = left != null && right != null && carry.TryPickUp(left) && carry.TryPickUp(right);
            Check(full && !carry.HasSpace && cup.Prompt == DirtyCup.HandsFullWords && cup.PromptIsReason,
                $"both hands full at the table: the words are the reason, not \"Clear the table\": \"{cup.Prompt}\"");
            cup.Interact(player);
            yield return Seconds(.3f);
            Check(cup.OnTheTable && !seat.IsAvailable, "...and E clears nothing with both hands full");
            while (carry.Count > 0) carry.Consume();
            if (left != null) Destroy(left.gameObject);
            if (right != null) Destroy(right.gameObject);
            yield return Seconds(.3f);
            Check(carry.Count == 0 && cup.Prompt == LodgerStory.ClearPrompt && !cup.PromptIsReason, $"hands free again: \"{cup.Prompt}\"");
        }
        else Note("no cup to fill Ace's hands with: the full-hands case isn't staged");

        int before = Downtime.Today.tablesCleared;
        cup.Interact(player);
        yield return Seconds(.5f);
        Check(seat.IsAvailable, "cleared: the seat is free again");
        Check(Downtime.Today.tablesCleared == before + 1, $"one table cleared by Ace ({Downtime.Today.tablesCleared})");
        Check(MessTable.Open.Count == 0 || MessTable.Open.All(t => t.Cleared), "no table left with cups on it");
        yield return Until(() => DayOneGuideUI.ShowingWaitingJob != Downtime.Job.Table, 1f, "the Now line moves on");
        yield return Photo("02-the-table-cleared");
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
        stock.SetStock(stock.Cups, stock.Beans, 3, 3);
        int shelfCups = stock.ShelfCups, shelfBeans = stock.ShelfBeans;
        Check(stock.MachineCups == 3 && stock.RefillWanted && shelfCups > 0, $"the machine at 3 cups, {shelfCups} on the back shelf: a refill is wanted");
        Check(shelf.IsAvailable && shelf.Prompt == BackShelf.TakeWords, $"E on the back shelf: \"{shelf.Prompt}\"");
        shelf.Interact(player);
        yield return Seconds(.3f);
        Check(StockCrate.InHand(carry) != null && carry.Count == 1 && carry.Summary.Contains(StockCrate.Name), $"a crate in one hand (\"{carry.Summary}\")");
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

        // Two full hands: "Hands full". Round 1 (his D16): the stack gives a second cup only when the open orders need one (none
        // is open here, so a tap on the stack with a cup in hand takes nothing: checked), so the lab's hand puts the second cup in
        // itself; and the return takes a hold now, so the cups go back by its FinishHold (the hold's own deed), not a tap.
        take.Interact(player);
        yield return Seconds(.3f);
        int ordersOpen = DrinkOrders.CupsStillWanted();
        if (ordersOpen == 0)
        {
            Check(carry.Count == 1 && !take.IsAvailable, $"one cup from the stack; with no drink ordered the stack offers no second (available {take.IsAvailable})");
            take.Interact(player);
            yield return Seconds(.3f);
            Check(carry.Count == 1, $"a second press on the stack takes no second cup (in hand: {carry.Summary})");
        }
        else
        {
            // The day's own guests may have asked for a drink meanwhile: then another cup is rightly on offer.
            Note($"{ordersOpen} drink order(s) open at the machine: the stack rightly offers another cup; the no-second-cup rule is the Aim help lab's");
            take.Interact(player);
            yield return Seconds(.3f);
        }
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
