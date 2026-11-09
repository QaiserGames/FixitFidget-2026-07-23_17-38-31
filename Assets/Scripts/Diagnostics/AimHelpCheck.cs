using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

// ---------------------------------------------------------------------------
// AIM HELP ON A PAD: A PLAY CHECK (playtest 3, 7 Oct 2026; claude/playtest-3-sessions-2-6-plan.md §2.3 and §2.5)
//
// Fixit Fidget > Playtest > Aim help - play check (lab, drives itself). Mansoor: "very hard to get the controller
// cursor onto an item". A fresh Day 1 in the lab, a virtual gamepad, and in first person:
//
//   1. at the dispenser: the view turned a few degrees off a cup pad (three ways: left, right, below); the right stick
//      pushed toward it, the way a thumb does, until the crosshair is near; let go: the crosshair settles on the pad
//      within half a second, and it's what A would use. Over the pad the view turns slower than in the open (friction);
//      D-pad right steps to the next control to the right;
//   2. behind the counter, a customer waiting: the same from three offsets;
//   3. at the bench, their device in the close-up: the pad's cursor let go 30 to 50 px from a screw settles on it, and
//      D-pad right steps through the parts in the order the work goes (screws first).
//
// THE FORGIVING BENCH (14 Oct 2026; systems-forgiving-bench.md §4.6, §6): the points the cursor settles on are the bench's own
// (the picker's eligible targets and the tools: ItemInspector.AimPoints), not this check's guess at them; over a target of the
// step to do now the cursor moves at no more than 0.6 of its open speed (friction); and D-pad right reaches a target of the
// step even when something hides it from the camera (a block the check puts in the way).
//
// The mouse is never helped, and with aim help switched off nothing settles (checked last). Photos and report.txt go
// to Logs/AimHelp/aim-help-<time>/. Nothing is saved in the scene.
//
// SEEN PARTS ONLY (12-13 Oct, the simplicity pass): the help offers only parts the camera can see (ItemInspector.Seen): a
// phone arrives face up with its screws in its back, and the D-pad used to send the cursor to them, under the glass. So
// this check counts seen parts as the game does, and turns the device over (the lab's hand, as Y would) when no screw is
// in sight, before the screw and the D-pad beats.
//
// HELP THAT DOESN'T FIGHT (23 Oct 2026). His note: "if I grab a cup and like someone ordered an espresso, I grab the cup and I
// go to the espresso machine, I'm like locked to the cup. It's like pushing me. It's like hard for me to even look to press the
// nozzle". The help now fades as the stick is pushed harder, draws only toward what's ahead, never slows or settles back onto
// what the crosshair is leaving, is lighter where targets crowd, and has two strengths (AimAssist). The check runs at Light, the
// default, and at Strong where it says so; the player's own setting (switch and strength) is put back at the end:
//   1. at the dispenser, first person: the friction check of 7 Oct pushed off the pad's middle and wanted the turn slower, which
//      is the drag he felt, so now: a nudge onto the pad turns slower while on it (at Light and at Strong, the pad's neighbours
//      crowding it); a nudge up off its middle doesn't, and the pad never slows it; and a full push turns at the speed it turns
//      with no help, each against the same push with the help off;
//   1b. the drinks close-up from above, a cup in each hand (Drinks): a thumb from the cup stack to Espresso's place, A sets a
//      cup down there, the thumb from that cup up to Espresso's paddle (again at Strong): each lands, its push no slower than the
//      same thumb's with no help, the view never moving against the stick nor bending 15° off it, nothing in his hands ever a target,
//      pulled to, slowed by, settled on or picked, nothing gliding back to what it left; two nudges up off the cup let go short
//      of the paddle never glide back to the cup; a full push across the nozzles turns at the no-help speed; a small nudge that
//      stops 2.5° off the paddle still settles on it from below, the left and the right, and one that went just past it settles
//      back (her case: the help she found useful on 19 Oct). The words on the drinks machine are never read here (they change
//      on 23 Oct 2026).
//
// ROUND 1 (1 Nov 2026; his D1 "Help on (Light), plus: step between nozzles at the machine, no settling while you walk, a hold to
// pour away, and a one-time 'Aim help: Light. Change it in Settings.'" and D16). The 1b legs that aimed at nozzles with cups in
// hand are gone with the aiming: at the machine a cup in hand SELECTS a nozzle (NozzleSelection), the D-pad steps it, and the
// nozzles aren't targets then. What this check adds, from the frames the help failed in (E1 B3, "why the labs missed it: it never
// walks past things, stops between two nozzles, or aims at Latte with the tray beside it"):
//   0. the one-time line: the first pad use by day shows "Aim help: Light. Change it in Settings." for five seconds, once (the
//      lab asks for it: AimHelpNotice.ForgetForLab; his own settings are never written);
//   1b. walking past: strafing past the machine, a nudge toward a cup pad let go never settles, the help's share is 0 on every
//      frame, and the help knows he is walking; standing away from every station it knows that too;
//   1c. the close-up with a cup in hand: the selection starts on the nozzle nearest the crosshair (no order), the stack offers no
//      second cup (one cup, no order), each D-pad step lands on the next nozzle with "(A) Pour <drink>", the cap glowing and
//      "D-pad  Other drinks" under it, the ends don't wrap; nothing in his hands, no nozzle and never the tray is a target; a
//      nudge toward the tray let go beside it never settles on it; at the tray a tap doesn't put the cup back and a hold does;
//      with a drink ordered the selection starts on that drink, A pours in one press, the pour done A takes it; a tap doesn't
//      pour it away and a hold does; on a paddle with nothing under it a tap doesn't pour and a hold does (the lock stands);
//      her small nudges still settle on a paddle with empty hands; full pushes are free; with a second order open the stack
//      offers another cup.
//
// ROUND 3 (his 6 Nov playtest; his pick N1 a, "freedom with consequences"). His words: "I can't press another cup and get something
// else. I can only grab whatever she ordered... I want players to make mistakes so that they reuse or they have to get more cups";
// his a2: at Grace's latte he tried to grab a second cup. Round 1's lab passed every one of the rules he walked into, because it
// asserted them ("the stack offers no second cup", "on a pad the crosshair picks no nozzle", "the selection starts on that drink").
// 1c now asserts the freedom, and the consequences, from above on Day 1 (where he met it, at Nina's hot chocolate):
//   * with a cup in hand the stack is the crosshair's own ("Take another cup") and RB takes a SECOND CUP, nothing ordered; both
//     hands full, a tap on the stack keeps both and a HOLD puts THE SPARE BACK on the stack (the machine's cups back by one; its
//     ring, since 8 Nov 2026 (Round 6 fix C3), round the button of the machine's own line at the bottom, never on the stack);
//   * the selection STARTS ON THE NOZZLE NEAREST THE CROSSHAIR, with no order and with one (never on her drink just because it is
//     hers), and the stack still offers a second cup with one drink ordered (his Nina moment);
//   * PAD AIM SELECTS: the right stick pushed onto a cap selects it; the D-pad still steps from there;
//   * A WRONG DRINK: chosen by the stick, poured in one press, taken ("Nobody's waiting for it: pour it away"), carried to her: E
//     says "Offer the Coffee", ✕ and she says "That's not my latte." over her head, the cup stays in hand, she still waits, no money
//     changes hands; the same in first person; then it is poured away on a hold (the beans stay spent: the cost), her own drink is
//     made and she takes it ("Serve the Latte").
//
// FIX ROUND 4 (7 Nov 2026, the second run on his Mac: 19 of 123 failed, 18 of them in 1c from one slip of this lab's own; the 19th
// was the floor disc's missing CanvasRenderer, fixed by the integrator). The thumb's push (AimByStick) went on only while the
// selection WASN'T the cap it aimed for. From the stack the selection starts on the nozzle nearest it, Coffee, the left end, and
// that was the first push's cap: so the push ended before it began (18.6 s to 18.7 s), the
// crosshair stayed on the stack, where E is rightly the stack's ("Take another cup", Round 3's 1a), and the check read the stack.
// At Ingrid's Coffee (61.4 s, no time between the two lines) the same: A on the stack took a second cup instead of pouring, and
// every leg after it read two empty cups in hand: "Reassure" at Ingrid; "Pour Espresso" on the paddle (the selection's words,
// which need an empty cup in hand), and A poured it into one of them (beans 11 to 10: a pour into a cup, no waste, so the tap was
// right to pour); the nozzles out of the help's targets (rightly, with a cup in hand), so none of the eight small nudges settled.
// The game's holds were never touched (BeverageControl.cs is as Round 1 left it). So now: a push goes on until the crosshair is ON
// that cap (PlayerInteractor.AimedNozzle, the game's own word); the pad-aim leg aims at caps the selection isn't on before each
// push, so the stick alone can have chosen them; the paddle's legs start from empty hands (the lab's hand empties them after a slip
// above, and says so) and first say the selection is off and the paddle is one of the help's targets; and "a hold pours with no
// cup" checks no cup went under it.
// ---------------------------------------------------------------------------
public sealed class AimHelpCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.AimHelp.Check";

    protected override string Title => "Aim help on a pad - play check";
    protected override string Tag => "[Aim help check]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Aim help check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Aim help check (this Play session only)");
        go.AddComponent<AimHelpCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "AimHelp",
            $"aim-help-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    PlayerCarry carry;
    ItemInspector inspector;
    ConversationController conversation;
    CustomerSpawner spawner;
    bool aimWas, aimTaken, spawnerWas = true;
    AimHelpLevel strengthWas = AimHelpLevel.Light;
    readonly List<AimAssist.Target> scratch = new List<AimAssist.Target>(32);

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && !DayClock.Instance.DayOver && DayClock.Instance.IsOpen && Camera.main != null,
            30f, "the lab's day is open");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        carry = movement != null ? movement.GetComponent<PlayerCarry>() : null;
        inspector = movement != null ? movement.GetComponent<ItemInspector>() : null;
        conversation = movement != null ? movement.GetComponent<ConversationController>() : null;
        spawner = FindAnyObjectByType<CustomerSpawner>();
        Check(movement != null && interactor != null && view != null && carry != null && inspector != null && spawner != null,
            "Ace and the café's spawner are in the scene");
        if (interactor == null || view == null || spawner == null || interactor.DrinksStation == null || interactor.CounterStation == null) yield break;

        yield return Await(() => typeof(CustomerSpawner).GetField("openingDrink", Any).GetValue(spawner) != null, 10f);
        spawnerWas = spawner.enabled;
        spawner.enabled = false;
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude)) Destroy(c.gameObject);
        aimWas = AimAssist.Enabled;
        strengthWas = AimAssist.Strength;
        aimTaken = true;   // from here the player's setting is put back whatever happens (Restore, and OnDisable if Play stops)
        AimAssist.Enabled = true;
        AimAssist.Strength = AimHelpLevel.Light;   // 23 Oct 2026: the default, what a player has; Strong where a check says so
        PlugInPad("Aim help check pad");
        // ---------- 0. the one-time line (Round 1, D1) ----------
        // The lab asks for it (in a lab the line counts as said unless asked: his own settings are never written), then the first
        // touch of the pad by day shows it, once.
        bool toldKeyThere = PlayerPrefs.HasKey(AimHelpNotice.ToldKey);
        int toldKeyWas = PlayerPrefs.GetInt(AimHelpNotice.ToldKey, 0);
        AimHelpNotice.ForgetForLab();
        Check(!AimHelpNotice.Told && !AimHelpNotice.Showing, "the one-time aim help line is to be said (the lab asked; nothing on screen yet)");
        // A touch of the pad: the game now takes it as the one in hand (the help is for a pad only).
        yield return PadPress(GamepadButton.LeftShoulder);
        yield return Frames(3);
        Check(PadInput.UsingPad && AimAssist.Active, "the pad is the one in hand and aim help is on");
        yield return Await(() => AimHelpNotice.Showing, 1f);
        Check(AimHelpNotice.Showing && AimHelpNotice.Text == AimHelpNotice.Words(AimHelpLevel.Light) && AimHelpNotice.Told,
            $"the first pad use by day says the one-time line, and it counts as said: \"{AimHelpNotice.Text}\" (wanted \"{AimHelpNotice.Words(AimHelpLevel.Light)}\")");
        yield return Photo("00-aim-help-once");
        Check(PlayerPrefs.HasKey(AimHelpNotice.ToldKey) == toldKeyThere && PlayerPrefs.GetInt(AimHelpNotice.ToldKey, 0) == toldKeyWas,
            "the lab left his own settings' key as it was (a lab never writes his settings)");
        yield return Await(() => !AimHelpNotice.Showing, AimHelpNotice.Seconds + 1f);
        Check(!AimHelpNotice.Showing, $"the line goes by itself within {AimHelpNotice.Seconds:0} s");
        yield return PadPress(GamepadButton.LeftShoulder);
        yield return Seconds(.4f);
        Check(!AimHelpNotice.Showing, "another pad press doesn't bring it back: once");
        view.SetFirstPerson(true);
        yield return AfterBlend();

        // ---------- 1. the dispenser ----------
        StationInteractable drinks = interactor.DrinksStation;
        BeverageControl pad1 = drinks.GetComponentsInChildren<BeverageControl>()
            .Where(c => !c.dispenseButton).OrderBy(c => Mathf.Abs(c.transform.GetComponentInChildren<Collider>().bounds.center.x - drinks.transform.position.x)).FirstOrDefault();
        Check(pad1 != null, "the dispenser has cup pads");
        if (pad1 == null) yield break;
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        yield return Frames(4);
        Vector3 padPoint = pad1.GetComponentInChildren<Collider>().bounds.center;
        yield return Settles(pad1, padPoint, new Vector2(-5f, 0f), "a cup pad, from 5° to its left");
        yield return Settles(pad1, padPoint, new Vector2(6f, 0f), "a cup pad, from 6° to its right");
        yield return Settles(pad1, padPoint, new Vector2(0f, 5f), "a cup pad, from 5° below");
        yield return Photo("01-settled-on-a-cup-pad");
        yield return Friction(pad1, padPoint);
        yield return FullPushFirstPerson(padPoint);

        // D-pad right: the next control to the right.
        Look(padPoint, Vector2.zero);
        yield return Frames(4);
        Vector3 right = Camera.main.transform.right;
        Interactable was = interactor.Focused;
        yield return PadPress(GamepadButton.DpadRight);
        yield return Seconds(.4f);
        Interactable now = interactor.Focused;
        bool stepped = now != null && now != was && PlayerInteractor.IsDrinksThing(now)
                       && Vector3.Dot(Middle(now) - padPoint, right) > 0f;
        Check(stepped, $"D-pad right steps to the next control to the right ({Name(was)} to {Name(now)})");
        yield return Photo("02-dpad-stepped");

        // ---------- 1b. walking past: no help (Round 1, D1) ----------
        yield return WalkPast(pad1, padPoint, drinks);

        // ---------- 1c. the drinks close-up, a cup in hand: step, don't aim; the holds; never the tray (Round 1, D1 and D16) ----------
        yield return Drinks(drinks);
        if (interactor.IsAtStation) interactor.ExitStation();
        // Had the drinks part stopped early, whatever it left in Ace's hands goes back (the bench part needs a free hand).
        carry.UseAutomaticHand();
        for (int i = 0; i < 2 && carry.Carried is DrinkJob; i++)
        {
            if (((DrinkJob)carry.Carried).IsEmpty && ShopInventory.Instance != null) ShopInventory.Instance.ReturnCup();
            carry.Consume();
        }
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude)) Destroy(c.gameObject);   // the drink customer of 1c
        yield return AfterBlend();
        view.SetFirstPerson(true);
        yield return AfterBlend();
        Check(view.FirstPersonSelected && carry.Count == 0, $"back in first person, nothing in hand ({(carry.Count == 0 ? "empty" : carry.Summary)})");

        // ---------- 2. a customer at the counter ----------
        DayOneOpening opening = (DayOneOpening)typeof(CustomerSpawner).GetField("opening", Any).GetValue(spawner);
        opening.Reset(true);
        opening.TryStartVisit();
        opening.FinishVisit();          // the lesson's second visit: a repair (their device comes in useful at the bench)
        CustomerBrain who = null;
        for (int attempt = 0; attempt < 8 && who == null; attempt++)
        {
            if (attempt > 0) { opening.Reset(true); opening.TryStartVisit(); opening.FinishVisit(); }
            typeof(CustomerSpawner).GetMethod("Spawn", Any).Invoke(spawner, null);
            CustomerBrain c = spawner.OpeningCustomer;
            if (c == null) break;
            if (c.Record != null && c.Record.kind == JobKind.Repair && !c.IsCounterRepair
                && (c.Record.faultType == FaultType.Mechanical || c.Record.faultType == FaultType.Cleaning)) who = c;
            else { Destroy(c.gameObject); opening.FinishVisit(); yield return Frames(2); }
        }
        Check(who != null, $"a customer with a device for the bench comes in ({(who != null ? who.CustomerName : "none")})");
        if (who == null) yield break;
        yield return Until(() => who == null || who.CanHearIntake, 90f, "they reach the counter");
        if (!lastWait || who == null) yield break;
        Transform till = interactor.CounterStation.StandPoint;
        PutAce(till.position, till.eulerAngles.y);
        yield return Frames(4);
        Vector3 chest = who.LookTarget != null ? who.LookTarget.position - Vector3.up * .2f : who.transform.position + Vector3.up * 1.4f;
        CustomerInteractable talk = who.GetComponent<CustomerInteractable>();
        yield return Settles(talk, chest, new Vector2(-6f, 0f), "a customer at the counter, from 6° to their left");
        yield return Settles(talk, chest, new Vector2(7f, 0f), "a customer at the counter, from 7° to their right");
        yield return Settles(talk, chest, new Vector2(0f, -5f), "a customer at the counter, from 5° above");
        yield return Photo("03-settled-on-a-customer");

        // ---------- 3. the bench ----------
        // Their request taken (by the check's hand: this check is about aiming), their device to the bench.
        conversation.Begin(who);
        for (int i = 0; i < 12 && conversation.InConversation && who != null && !who.WasAccepted; i++)
        {
            conversation.Advance();
            yield return Seconds(.35f);
        }
        yield return Await(() => !conversation.InConversation, 6f);
        if (conversation.InConversation) conversation.Advance();
        yield return Await(() => !conversation.InConversation, 2f);
        if (conversation.InConversation) conversation.End();
        yield return Until(() => who != null && who.ActiveJob != null, 4f, "their device comes in");
        JobBase job = who != null ? who.ActiveJob : null;
        StationInteractable bench = StationInteractable.All.FirstOrDefault(s => s != null && s.IsWorkSurface && s.StandPoint != null);
        if (job == null || bench == null) yield break;
        carry.TryPickUp(job);
        bench.Interact(interactor);
        Check(StationInteractable.BenchHolds(job), "it's on the bench");
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Frames(4);
        Check(interactor.WorkOn(job.GetComponentInChildren<ItemInteractable>()), "the close-up opens on it");
        yield return AfterBlend();
        yield return Frames(6);
        Check(PadCursor.IsActive, "the pad's cursor is on screen");
        Camera cam = Camera.main;
        // The screws are in the device's back (the phone's are): with none in sight, over it goes, as Y would turn it.
        ScrewTarget[] allScrews = job.GetComponentsInChildren<ScrewTarget>();
        if (allScrews.Length > 0 && !allScrews.Any(s => On(cam, s.transform) && Seen(cam, s.transform)))
        {
            Note("no screw is in sight on the face that's up (they're in the back): turning it over, as Y would");
            inspector.FlipOver();
            yield return Await(() => !inspector.Flipping, 2f);
            yield return Seconds(.3f);
        }
        ScrewTarget screw = allScrews.FirstOrDefault(s => On(cam, s.transform) && Seen(cam, s.transform));
        Check(screw != null, "a screw is in view, in the camera's sight");
        if (screw != null)
        {
            Vector2 at = cam.WorldToScreenPoint(Centre(screw.transform));
            float scale = Mathf.Max(.5f, Screen.height / 1080f);
            // The bench's own points (the picker's), the screw's own aside.
            yield return Frames(2);
            List<Vector2> others = inspector.AimPoints.Where(p => (p - at).sqrMagnitude > 16f * Mathf.Max(.25f, scale * scale)).ToList();
            if (others.Count == 0) others = SnapPoints(job, cam).Where(p => (p - at).sqrMagnitude > 4f).ToList();
            yield return CursorSettles(at, others, 30f * scale, "30 px");
            yield return CursorSettles(at, others, 45f * scale, "45 px");
            yield return CursorSettles(at, others, 50f * scale, "50 px");
            yield return Photo("04-cursor-on-a-screw");
            yield return FrictionOver(screw, cam, scale);
            yield return HiddenStepTarget(job, screw, cam, scale);
        }

        // D-pad right through the parts, in the order the work goes: from nowhere in particular, the first of the work
        // (a screw); then each of them.
        yield return DpadRun(job, cam, "with the screws in");
        // The screws out (the check's hand): the cover comes first now, and the screws (to go back in) after it.
        foreach (ScrewTarget t in job.GetComponentsInChildren<ScrewTarget>())
            if (!t.GetComponent<Screw>().IsOut && t.CanInteract) { t.Activate(); yield return Seconds(.6f); }
        yield return Seconds(.6f);
        yield return DpadRun(job, cam, "with the screws out");
        yield return Photo("05-dpad-on-the-parts");

        // Off: nothing settles.
        AimAssist.Enabled = false;
        if (screw != null)
        {
            ScrewTarget any = job.GetComponentsInChildren<ScrewTarget>(true).FirstOrDefault();
            Vector2 at = any != null ? (Vector2)cam.WorldToScreenPoint(Centre(any.transform)) : new Vector2(Screen.width * .5f, Screen.height * .5f);
            PadCursor.GlideTo(at + new Vector2(40f, 0f) * Mathf.Max(.5f, Screen.height / 1080f));
            yield return Seconds(.35f);
            PadHold(new GamepadState { rightStick = new Vector2(-.3f, 0f) });
            yield return Frames(2);
            PadRelease();
            yield return Seconds(.4f);
            Check(!PadCursor.Gliding && (PadCursor.Position - at).magnitude > 15f, $"with aim help off, the cursor stays where it was let go ({(PadCursor.Position - at).magnitude:0} px from the screw)");
        }
        AimAssist.Enabled = true;
        inspector.CancelInspection();
        yield return AfterBlend();
    }

    // D-pad right from a corner of the screen, once for each stop of the work and once more: where the cursor lands each time.
    // The stops are ItemInspector's (GatherWork): every part that work can be done on now and is in the camera's sight, and
    // every grime spot it can reach (nothing between the camera and it), which comes at 2 in the work's order. Playtest 4:
    // the check counted parts only, so on a cleaning job (a watch with debris inside) the grime, a stop by design, read as
    // "on nothing" (-1). 12 Oct: parts out of sight (the screws under a phone lying face up) are no longer stops.
    IEnumerator DpadRun(JobBase job, Camera cam, string when)
    {
        PadCursor.GlideTo(new Vector2(Screen.width * .08f, Screen.height * .9f));
        yield return Seconds(.4f);
        List<GrimeSpot> grime = ReachableGrime(job, cam);
        int points = AllParts(job).Count(p => p.isActiveAndEnabled && p.CanInteract && On(cam, p.transform) && Seen(cam, p.transform)) + grime.Count;
        var orders = new List<int>();
        for (int i = 0; i < Mathf.Max(2, points + 1); i++)
        {
            yield return PadPress(GamepadButton.DpadRight);
            yield return Seconds(.3f);
            orders.Add(StopUnder(job, cam, grime, PadCursor.Position));
        }
        int first = AllParts(job).Where(p => p.isActiveAndEnabled && p.CanInteract && On(cam, p.transform) && Seen(cam, p.transform))
            .Select(ItemInspector.WorkOrder).Concat(grime.Select(_ => 2)).DefaultIfEmpty(-1).Min();
        if (grime.Count > 0) Note($"{when}: {grime.Count} grime spot(s) the D-pad steps to as well (the work's place 2)");
        bool ordered = true;
        for (int i = 1; i < Mathf.Min(orders.Count, points); i++) ordered &= orders[i] >= orders[i - 1];
        Check(orders.Count > 0 && orders[0] == first && ordered && !orders.Contains(-1),
            $"{when}: D-pad right lands on a part each time, the first of the work first, in the work's order (places: {string.Join(", ", orders)}; first {first})");
    }

    static List<BenchInteractable> AllParts(JobBase job)
    {
        var all = new List<BenchInteractable>(job.GetComponentsInChildren<BenchInteractable>());
        foreach (GameObject loose in job.LooseParts) if (loose != null) all.AddRange(loose.GetComponentsInChildren<BenchInteractable>());
        return all;
    }

    // What the cursor may settle on, on screen and in the camera's sight: the parts that can be worked on, the grime, the tools.
    static IEnumerable<Vector2> SnapPoints(JobBase job, Camera cam)
    {
        foreach (BenchInteractable p in AllParts(job))
            if (p.isActiveAndEnabled && p.CanInteract && On(cam, p.transform) && Seen(cam, p.transform)) yield return cam.WorldToScreenPoint(Centre(p.transform));
        foreach (GrimeSpot g in job.GetComponentsInChildren<GrimeSpot>())
            if (On(cam, g.transform) && Seen(cam, g.transform)) yield return cam.WorldToScreenPoint(Centre(g.transform));
        foreach (ToolPickup t in FindObjectsByType<ToolPickup>(FindObjectsInactive.Exclude))
            if (On(cam, t.transform)) yield return cam.WorldToScreenPoint(Centre(t.transform));
    }

    // A thing is in the camera's sight, as ItemInspector.Seen reckons it: nothing solid between the camera and its middle but
    // the thing itself (the tool in the hand aside). A screw in the back of a phone lying face up is not.
    static bool Seen(Camera cam, Transform thing)
    {
        Vector3 from = cam.transform.position;
        Vector3 to = Centre(thing) - from;
        float length = to.magnitude;
        if (length < 1e-4f) return true;
        RaycastHit[] hits = Physics.RaycastAll(from, to / length, length + .02f, ~0, QueryTriggerInteraction.Ignore);
        float nearest = float.PositiveInfinity;
        Transform first = null;
        foreach (RaycastHit h in hits)
        {
            if (h.collider == null || h.collider.GetComponentInParent<ToolPickup>() != null) continue;
            if (h.distance < nearest) { nearest = h.distance; first = h.collider.transform; }
        }
        return first == null || first.IsChildOf(thing);
    }

    protected override void Restore()
    {
        if (interactor != null && interactor.IsAtStation) interactor.ExitStation();
        if (inspector != null && inspector.IsHoldingItem) inspector.CancelInspection();
        if (conversation != null && conversation.InConversation) conversation.End();
        PutAimHelpBack();
        if (spawner != null) spawner.enabled = spawnerWas;
    }

    // THE PLAYER'S SETTING, ALWAYS (19 Oct 2026). The check turns the help off for one case and on again after; stopping
    // Play between the two (15 Oct, on his Mac) left "off" saved for every player on that machine, and his girlfriend's
    // playtest ran without the help until he found the switch. Restore runs only when the check finishes, so the setting is
    // put back on OnDisable too (Play stopping destroys the check: OnDisable runs), and GameSettings puts it on once more
    // on the next launch (AimHelpResetKey). Since 23 Oct 2026 its strength too (the check runs at Light, and at Strong in places).
    void PutAimHelpBack()
    {
        if (!aimTaken) return;
        aimTaken = false;
        if (AimAssist.Enabled != aimWas) AimAssist.Enabled = aimWas;
        if (AimAssist.Strength != strengthWas) AimAssist.Strength = strengthWas;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        PutAimHelpBack();
    }

    // ---------- first person: the stick toward a target, let go, settled ----------

    IEnumerator Settles(Interactable thing, Vector3 point, Vector2 offset, string what)
    {
        Look(point, offset);
        yield return Frames(4);
        // Toward it: as a thumb does, until the crosshair is near (or a second and a half).
        Vector2 toward = new Vector2(-offset.x, offset.y).normalized;   // yaw left offset: push right; pitch below (+): push up
        float until = Time.realtimeSinceStartup + 1.5f;
        PadHold(new GamepadState { rightStick = toward * .45f });
        while (Time.realtimeSinceStartup < until && AngleTo(point) > 3f) yield return null;
        float near = AngleTo(point);
        PadRelease();
        float letGo = Time.realtimeSinceStartup;
        yield return Await(() => interactor.Focused == thing && AngleTo(point) < 1f, .5f);
        bool settled = lastWait;
        float took = Time.realtimeSinceStartup - letGo;
        Check(settled, $"{what}: let go {near:0.0}° off, it settles on it in {took:0.00} s ({AngleTo(point):0.00}° off; A would use {Name(interactor.Focused)})");
    }

    // ---------- first person: friction, and a full push ----------

    // FRICTION, 23 OCT 2026 (his note: "locked to the cup ... hard for me to even look to press the nozzle"). The 7 Oct check
    // pushed firmly (0.6) off the pad's middle and wanted the turn under 0.75 of the open's: that is the drag he felt, so by
    // design it no longer holds (nothing slows the view off what it leaves, and a firmer push gets less help). Now, with a nudge
    // (0.45: 26% of the stick's travel past its dead zone, the whole help), its speed taken frame by frame (each frame's turn
    // over that frame's own time, as the view takes it, so it holds at 15 fps as at 60), against the same nudge from the same
    // place with the help off:
    //   * from beside the pad (its left neighbour) onto it, on the frames the crosshair is on it: under 0.95 of the speed with
    //     no help at Light, under 0.85 at Strong (by design, the pad crowded by its neighbours: 0.85 and 0.7; a model of the
    //     dispenser gives 0.88 and 0.77, the pull's share added as it draws the view onto the middle);
    //   * up off its middle (toward the paddles, nothing near enough to slow it), on the frames it is still on it: at least 0.97
    //     of the speed with no help, and the pad slows it on no frame.
    const float Nudge = .45f;

    IEnumerator Friction(Interactable pad, Vector3 point)
    {
        float size = HalfSize(pad, point);
        Func<bool> onIt = () => AngleTo(point) <= size;
        Vector2 across = new Vector2(Nudge, 0f);
        // The same nudge with no help.
        Look(point, new Vector2(-(size + 4f), 0f));
        yield return Frames(4);
        AimAssist.Enabled = false;
        var bare = new Rate();
        yield return PushRate(across, 1.4f, onIt, null, bare);
        AimAssist.Enabled = true;
        foreach (AimHelpLevel level in new[] { AimHelpLevel.Light, AimHelpLevel.Strong })
        {
            AimAssist.Strength = level;
            // From beside it (its half-size and 4° more, to its left: off it and its fade), a nudge right across it.
            Look(point, new Vector2(-(size + 4f), 0f));
            yield return Frames(4);
            var onto = new Rate();
            yield return PushRate(across, 1.4f, onIt, null, onto);
            float bar = level == AimHelpLevel.Light ? .95f : .85f;
            Check(bare.rate > .01f && onto.frames > 0 && onto.rate < bare.rate * bar,
                $"{level}: a nudge onto a cup pad turns slower while on it ({onto.rate:0.0}°/s over {onto.frames} frames against {bare.rate:0.0}°/s with no help: " +
                $"{(bare.rate > 0f ? onto.rate / bare.rate : 0f):0.00}x; under {bar:0.00})");
        }
        AimAssist.Strength = AimHelpLevel.Light;
        // Up off its middle: never slower, and the pad never slows it.
        Vector2 up = new Vector2(0f, Nudge * (Get<bool>(view, "invertPadLookY") ? -1f : 1f) * GameSettings.YSign);
        Look(point, Vector2.zero);
        yield return Frames(4);
        AimAssist.Enabled = false;
        var bareUp = new Rate();
        yield return PushRate(up, .3f, onIt, null, bareUp);
        AimAssist.Enabled = true;
        Look(point, Vector2.zero);
        yield return Frames(4);
        var off = new Rate();
        yield return PushRate(up, .3f, onIt, pad, off);
        Check(bareUp.rate > .01f && off.frames > 0 && off.rate >= bareUp.rate * .97f && off.slowedBy == 0,
            $"a nudge up off the pad's middle is never slowed ({off.rate:0.0}°/s over {off.frames} frames on it against {bareUp.rate:0.0}°/s with no help: " +
            $"{(bareUp.rate > 0f ? off.rate / bareUp.rate : 0f):0.00}x, 0.97 at least; slowed by the pad on {off.slowedBy} frames)");
        yield return Photo("01b-a-nudge-up-off-the-pad");
    }

    // STRONG PUSHES ARE FREE (23 Oct 2026): pushed all the way, the help is nothing (AimAssist.Intent), so the view turns at its
    // full speed across the dispenser's controls, as with no help: the same full push from the pad's middle with the help on
    // (Light) and off, frame by frame; and the help's own share on every frame of it, 0. Short, so it stays near the machine.
    IEnumerator FullPushFirstPerson(Vector3 point)
    {
        float seconds = Mathf.Min(.25f, 40f / Mathf.Max(1f, Get<float>(view, "padLookYawSpeed") * GameSettings.PadLookScale));
        Look(point, Vector2.zero);
        yield return Frames(4);
        var helped = new Rate();
        yield return PushRate(new Vector2(1f, 0f), seconds, null, null, helped);
        AimAssist.Enabled = false;
        Look(point, Vector2.zero);
        yield return Frames(4);
        var bare = new Rate();
        yield return PushRate(new Vector2(1f, 0f), seconds, null, null, bare);
        AimAssist.Enabled = true;
        Check(bare.rate > .01f && helped.rate >= bare.rate * .98f && helped.helpedFrames == 0,
            $"a full push turns at full speed across the dispenser ({helped.rate:0}°/s with the help, {bare.rate:0}°/s without, over {helped.frames} frames; " +
            $"the help's share above 0 on {helped.helpedFrames} of them)");
    }

    // A push held (the stick as the virtual pad sends it); the view's speed, degrees a second, frame by frame (each frame's turn,
    // in heading and tilt, over the frame's own time, clamped as the views clamp it), on the frames `counts` says (before and
    // after the frame; all when null). Also the frames friction came from `from` (what the push leaves) and the frames any help
    // applied at all. First person by default; the close-up passes its own look's angles and help.
    sealed class Rate
    {
        public float rate;
        public int frames, slowedBy, helpedFrames;
    }

    IEnumerator PushRate(Vector2 stick, float seconds, Func<bool> counts, UnityEngine.Object from, Rate into,
        Func<Vector2> angles = null, Func<AimAssist.State> help = null)
    {
        if (angles == null) angles = () => new Vector2(Get<float>(view, "yaw"), Get<float>(view, "pitch"));
        if (help == null) help = () => view.Aim;
        float sum = 0f;
        int n = 0, slowed = 0, helped = 0;
        PadHold(new GamepadState { rightStick = stick });
        Vector2 before = angles();
        bool countedBefore = counts == null || counts();
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until)
        {
            yield return null;
            Vector2 after = angles();
            bool countsNow = counts == null || counts();
            if (PadInput.RightStick != Vector2.zero)
            {
                if (countedBefore && countsNow)
                {
                    float turned = new Vector2(Mathf.DeltaAngle(before.x, after.x), after.y - before.y).magnitude;
                    sum += turned / Mathf.Max(1e-4f, Mathf.Min(Time.unscaledDeltaTime, .1f));
                    n++;
                }
                AimAssist.State aim = help();
                if (from != null && aim.Slowing == from) slowed++;
                if (AimAssist.Active && aim.Help > 0f) helped++;
            }
            before = after;
            countedBefore = countsNow;
        }
        PadRelease();
        yield return Frames(3);
        into.rate = n > 0 ? sum / n : 0f;
        into.frames = n;
        into.slowedBy = slowed;
        into.helpedFrames = helped;
    }

    // The help's own half-size for a thing (degrees), from where the crosshair is: what PlayerInteractor.AimTargets offers.
    float HalfSize(Interactable thing, Vector3 point)
    {
        interactor.AimTargets(scratch);
        Vector3 eye = Camera.main != null ? Camera.main.transform.position : Eye();
        foreach (AimAssist.Target t in scratch)
            if (t.thing == thing)
            {
                AimAssist.AngleTo(eye, AimAssist.Angles(eye, point), t, out float size);
                return size;
            }
        Note($"{Name(thing)} isn't among the help's targets from here: its half-size taken as 3°");
        return 3f;
    }

    // ---------- 1b. walking past: no help (Round 1, 1 Nov 2026; his D1 "no settling while you walk") ----------

    // N042 (09:03, F0524-F0548): walking from the counter to the machine the view kept swinging onto the bar, a customer's back,
    // the machine ("if I'm walking right here, I don't want it to just get locked like that"). The settle ran every frame with
    // no walking exception (CafeViewMode.cs 388, verify Part 2 #7). Now: strafing past the machine (the lab's scripted walk,
    // PlayerMovement.ScriptedInput), the same nudge toward the cup pad that settled in part 1, let go, never settles, the help's
    // own share is 0 on every frame of the push, and the help knows he is walking; standing away from every station, it knows
    // that too (the settle is for the machine, the counter and the bench only).
    IEnumerator WalkPast(Interactable pad, Vector3 padPoint, StationInteractable drinks)
    {
        // A step back from the stand point, so the strafe runs along the machine with the pad in reach the whole way.
        Vector3 start = drinks.StandPoint.position - drinks.StandPoint.right * .9f;
        PutAce(start, drinks.StandPoint.eulerAngles.y);
        yield return Frames(4);
        Look(padPoint, new Vector2(-5f, 0f));
        yield return Frames(2);
        movement.ScriptedInput = new Vector2(1f, 0f);   // strafing right, past the machine
        yield return Frames(3);
        Check(view.Walking && view.Aim.Walking, $"strafing past the machine: the view knows Ace is walking (walking {view.Walking}, the help told {view.Aim.Walking})");
        var push = new Rate();
        yield return PushRate(new Vector2(Nudge, 0f), .35f, null, null, push);
        float letGo = Time.realtimeSinceStartup;
        bool settled = false, glided = false;
        while (Time.realtimeSinceStartup - letGo < .5f)
        {
            yield return null;
            if (view.Aim.Settling != null) settled = true;
            if (view.Aim.Gliding) glided = true;
        }
        movement.ScriptedInput = null;
        yield return Frames(3);
        Check(push.frames > 0 && push.helpedFrames == 0 && !settled && !glided,
            $"walking past, a nudge toward the cup pad gets no help and settles on nothing (the help's share above 0 on {push.helpedFrames} of {push.frames} frames; " +
            $"settled on {(settled ? "something" : "nothing")}, glided: {glided})");
        yield return Photo("02b-walking-past-no-settle");

        // Standing still, 4 m off the machine: the help is told he is standing, and whether he is at a station at all (the settle
        // is for the machine, the counter and the bench only: PlayerInteractor.AtAStation).
        // 2 Nov 2026 (the lab's first run on his Mac: "walking True" here): the legs brake for a tenth of a second after the stick
        // lets go (PlayerMovement: 50 m/s² from 5 m/s), and that tail counts as walking by design (CafeViewMode.Walking: "his legs
        // still carrying him"). A player standing still has stopped, so the check waits for the game's own word that he has.
        Vector3 room = drinks.StandPoint.position - drinks.StandPoint.forward * 4f;
        PutAce(room, drinks.StandPoint.eulerAngles.y);
        yield return Frames(3);
        yield return Await(() => !view.Walking, 1f);
        Check(!view.Walking, $"off the machine, the stick let go: the legs have stopped within a second (walking {view.Walking})");
        PadHold(new GamepadState { rightStick = new Vector2(Nudge, 0f) });
        yield return Frames(2);
        PadRelease();
        yield return Frames(2);
        Check(!view.Aim.Walking && view.Aim.AtStation == interactor.AtAStation,
            $"standing 4 m off the machine: the help is told he stands (walking {view.Aim.Walking}) and that he is " +
            $"{(interactor.AtAStation ? "at a station" : "at no station (so letting go settles nowhere)")}");

        // Back at the machine, standing: the same nudge settles (part 1's case, once more as the contrast).
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        yield return Frames(4);
        Check(interactor.AtAStation, "back at the machine's stand point: at a station");
        yield return Settles(pad, padPoint, new Vector2(-5f, 0f), "standing at the machine again, a cup pad from 5° to its left");
    }

    // ---------- 1c. the drinks close-up, a cup in hand: step, don't aim; the holds; never the tray (Round 1) ----------

    // His 1 Nov notes at the machine: the help landed on Tea, then Espresso, before Coffee (23:49-23:53); it sat on the cup return
    // beside the Latte nozzle and A sent his cup back (29:55: "I accidentally threw it away because the aim helper is thinking that
    // I'm doing that"); an Espresso poured into the empty grate (09:36); "Pour away the Hot Chocolate" was one press from losing an
    // order (09:51); a spare cup for one latte rode along for 3 min 17 s. From above, A beside the dispenser opens its close-up (as
    // a player gets there); then, in order (Round 3, his N1 a, where the rules changed): a cup, then a SECOND CUP with nothing
    // ordered, and the spare back on the stack on a hold; the selection starts on the nozzle nearest the crosshair; the right stick
    // onto a cap selects it; the D-pad steps it, each step named and lit, the ends not wrapping; nothing in his hands, no nozzle and
    // never the tray is a target; a nudge toward the tray never settles on it; a tap at the tray keeps the cup, a hold puts it back;
    // with a drink ordered the stack still offers a second cup and the selection starts where he looks, not on hers; a WRONG drink
    // poured in one press, taken, offered to her and refused ("That's not my latte."), kept in hand, from above and in first person;
    // a tap at the return doesn't pour it away, a hold does; her own drink made and served; a paddle with nothing under it: a tap
    // pours nothing, a hold pours (the lock); her small nudges still settle on a paddle with empty hands; full pushes are free; with
    // another order open the stack offers another cup.
    IEnumerator Drinks(StationInteractable drinks)
    {
        DispenserFrameCheck.Face face = DispenserFrameCheck.Face.Of(drinks);
        BeverageControl paddle = Espresso(face.paddles);
        BeverageLook look = drinks.GetComponentInChildren<BeverageLook>();
        NozzleSelection nozzles = interactor.Nozzles;
        BeverageStation line = drinks.GetComponent<BeverageStation>();
        bool whole = paddle != null && paddle.slot != null && face.stack != null && face.basin != null && look != null && nozzles != null
                     && nozzles.Slots.Count == 6 && line != null;
        Check(whole, $"the dispenser has Espresso's paddle ({Name(paddle)}), the cup stack, the cup return, the close-up's look, its line and a selection " +
                     $"over {(nozzles != null ? nozzles.Slots.Count : 0)} nozzles");
        if (!whole) yield break;

        view.SetFirstPerson(false);
        yield return AfterBlend();
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        yield return Frames(4);
        yield return PadPress(GamepadButton.South);
        if (interactor.CurrentStation != drinks)
        {
            Note("A beside the dispenser, from above, didn't open its close-up: the check's hand opens it (the Stations lab checks the A)");
            interactor.EnterStation(drinks);
        }
        yield return AfterBlend();
        yield return Frames(3);
        Check(interactor.CurrentStation == drinks && AimAssist.Active, "from above, A beside the dispenser opens its close-up; the pad in hand, the help on (Light)");
        if (interactor.CurrentStation != drinks) yield break;
        ShopInventory stock = ShopInventory.Instance;
        int cupsBefore = stock != null ? stock.MachineCups : -1;

        // ---- no order: a cup, then a second (Round 3, N1 a); the selection starts on the nozzle nearest the crosshair ----
        Vector3 stackPoint = Centre(face.stack.transform);
        yield return Glide(look, stackPoint);
        Check(interactor.Focused == face.stack && !interactor.SelectingNozzle, $"on the cup stack with empty hands: the stack is the crosshair's ({Name(interactor.Focused)}), no nozzle chosen yet");
        yield return PadPress(GamepadButton.LeftShoulder);
        yield return Frames(3);
        DrinkJob first = carry.GetHandItem(0) as DrinkJob;
        Check(first != null && first.IsEmpty && carry.Count == 1, $"at the cup stack LB takes a cup in the left hand (in hand: {carry.Summary})");
        if (first == null) yield break;
        yield return Frames(2);
        BeverageSlot nearest = NearestNozzle(nozzles, look.transform);
        // Round 3 (N1 a): the crosshair is still on the stack, and the stack is the crosshair's own now (until 6 Nov it fell through
        // to the selection, and A "on the cups" poured); the selection is on all the same (its cap lit), started where he looks.
        Check(interactor.SelectingNozzle && nozzles.Selected == nearest && interactor.Focused == face.stack && face.stack.IsAvailable
              && line.ActionText == ControlHints.Interact + "  Take another cup",
            $"a cup in hand, nobody waiting, the crosshair still on the stack: E is the stack's (\"{RecapPhone.Plain(line.ActionText)}\"), and the nozzle " +
            $"selection is on and starts on the nozzle nearest the crosshair ({SlotName(nozzles.Selected)}; nearest {SlotName(nearest)})");
        // 2 Nov 2026 (the lab's first run on his Mac): R1 here POURED the left hand's cup (NozzleSelection fell back from the empty
        // right hand to the other), and twenty checks fell with it. Round 3 (his a2, "a second cup": what he tried to grab at Grace's
        // latte): R1 on the stack takes a second cup into the right hand, with nothing ordered, and pours nothing.
        yield return PadPress(GamepadButton.RightShoulder);
        yield return Frames(3);
        DrinkJob secondCup = carry.GetHandItem(1) as DrinkJob;
        Check(carry.Count == 2 && carry.Contains(first) && first.IsEmpty && !first.Locked && secondCup != null && secondCup.IsEmpty && !nearest.IsPouring
              && stock != null && stock.MachineCups == cupsBefore - 2,
            $"RB on the stack takes a second cup into the right hand, nothing ordered, and pours nothing (in hand: {(carry.Count == 0 ? "nothing" : carry.Summary)}; " +
            $"the machine has {(stock != null ? stock.MachineCups : -1)} cups, {cupsBefore} before; {SlotName(nearest)} {(nearest.IsPouring ? "POURING" : "idle")})");
        yield return Photo("06-a-second-cup");

        // ---- both hands full: the spare goes back on the stack, on a hold (Round 3, N1 a); a tap keeps both ----
        yield return Frames(2);
        Check(interactor.Focused == face.stack && face.stack.NeedsHold && line.ActionText == ControlHints.Interact + "  " + BeverageStation.HoldPutBackWords,
            $"both hands full, the crosshair on the stack: a hold puts the spare back, \"{RecapPhone.Plain(line.ActionText)}\"");
        yield return PadPress(GamepadButton.South);
        yield return Frames(3);
        Check(carry.Count == 2, $"a tap on the stack with both hands full keeps both cups (in hand: {carry.Summary})");
        yield return HoldSouth(PlayerInteractor.HoldSeconds * .5f, true);
        // 8 Nov 2026 (Round 6 fix C3): round the button of the machine's own line, never on the stack (RingRoundTheButton).
        string stackRing = RingRoundTheButton(face.stack, stackPoint, out bool stackRingOk);
        Check(interactor.HoldProgress > .2f && interactor.HoldProgress < .95f && HoldRing.Fill > .2f && HoldRing.Who == null && stackRingOk,
            $"half a hold: the ring fills round the button of the machine's own line, not on the stack ({interactor.HoldProgress:P0}; ring {HoldRing.Fill:P0}; {stackRing})");
        PadRelease();
        yield return Frames(3);
        Check(carry.Count == 2 && interactor.HoldProgress == 0f, "let go half way: nothing happened");
        yield return HoldSouth(PlayerInteractor.HoldSeconds + .4f, false);
        Check(carry.Count == 1 && carry.Contains(first) && stock != null && stock.MachineCups == cupsBefore - 1,
            $"a hold on the stack puts the spare back (in hand: {(carry.Count == 0 ? "nothing" : carry.Summary)}; the machine has " +
            $"{(stock != null ? stock.MachineCups : -1)} cups, {cupsBefore - 1} wanted)");
        yield return Photo("06b-the-spare-back-on-the-stack");
        // Whatever happened above, the legs below need exactly one empty cup in hand and nothing pouring: put back by the lab's hand.
        yield return OneEmptyCup(face, nozzles);
        first = carry.GetHandItem(0) as DrinkJob;
        if (first == null) yield break;

        // ---- pad aim selects (Round 3, N1 a): the right stick onto a cap chooses it; the D-pad still steps from there ----
        // Fix round 4 (7 Nov 2026, his Mac): each push aims at a cap the selection isn't on before it, so only the stick can have
        // chosen it. The first used to be the left end, Coffee, which is where the selection starts from the stack (its nearest), so
        // the check passed or failed on where the selection began, not on the thumb. Of the two left caps, the one not selected;
        // then the other, back across.
        BeverageSlot startedOn = nozzles.Selected;
        BeverageSlot firstCap = startedOn != nozzles.Slots[0] ? nozzles.Slots[0] : nozzles.Slots[1];
        BeverageSlot secondCap = firstCap != nozzles.Slots[0] ? nozzles.Slots[0] : nozzles.Slots[1];
        bool took = false;
        yield return AimByStick(look, nozzles, PaddleFor(face, firstCap), ok => took = ok);
        Check(took && interactor.Focused == nozzles && line.ActionText == ControlHints.Interact + "  Pour " + SlotName(firstCap),
            $"on a pad the right stick from the stack onto {SlotName(firstCap)}'s cap selects it (the selection was on {SlotName(startedOn)}; " +
            $"until 6 Nov a pad's aim never did): selected {SlotName(nozzles.Selected)}, the crosshair on {SlotName(interactor.AimedNozzle)}'s, " +
            $"E {Name(interactor.Focused)}'s, \"{RecapPhone.Plain(line.ActionText)}\"");
        yield return AimByStick(look, nozzles, PaddleFor(face, secondCap), ok => took = ok);
        Check(took && interactor.Focused == nozzles && line.ActionText == ControlHints.Interact + "  Pour " + SlotName(secondCap) && nozzles.Glowing,
            $"and onto {SlotName(secondCap)}'s, that one, its cap lit: \"{RecapPhone.Plain(line.ActionText)}\"");
        yield return Photo("06c-the-stick-chose-a-cap");

        // ---- the D-pad steps the selection: each step the next nozzle, named, lit; the ends don't wrap ----
        int from = nozzles.Index;
        int direction = from <= 2 ? 1 : -1;   // toward the far end
        var landed = new List<string>();
        var heldWrong = 0;
        for (int step = 1; step <= 5; step++)
        {
            int want = Mathf.Clamp(from + direction * step, 0, 5);
            yield return PadPress(direction > 0 ? GamepadButton.DpadRight : GamepadButton.DpadLeft);
            yield return Await(() => !look.Aim.Gliding, 1f);
            yield return Frames(2);
            BeverageSlot at = nozzles.Selected;
            string drink = at != null && at.drink != null ? at.drink.drinkName : "?";
            bool named = line.ActionText == ControlHints.Interact + "  Pour " + drink;
            bool hint = line.ControlsText.Contains(BeverageStation.StepsWords);
            landed.Add($"{SlotName(at)}{(nozzles.Index == want ? "" : " (WRONG: wanted " + SlotName(nozzles.Slots[want]) + ")")}{(named ? "" : " (line: " + RecapPhone.Plain(line.ActionText) + ")")}{(nozzles.Glowing ? "" : " (NOT lit)")}{(hint ? "" : " (no steps hint)")}");
            Check(nozzles.Index == want && named && nozzles.Glowing && hint && interactor.Focused == nozzles,
                $"D-pad {(direction > 0 ? "right" : "left")} {step}: the selection is {SlotName(at)}, the line \"{RecapPhone.Plain(line.ActionText)}\" with \"{RecapPhone.Plain(line.ControlsText)}\" under it, the cap lit");
            if (HeldHelped(look.Aim)) heldWrong++;
            if (step == 2) yield return Photo("07-stepped-to-the-third-nozzle");
        }
        Note("stepped: " + string.Join(" > ", landed));
        yield return PadPress(direction > 0 ? GamepadButton.DpadRight : GamepadButton.DpadLeft);
        yield return Frames(3);
        Check(nozzles.Index == (direction > 0 ? 5 : 0), $"at the end a further step stays (the ends don't wrap): {SlotName(nozzles.Selected)}");
        yield return PadPress(direction > 0 ? GamepadButton.DpadLeft : GamepadButton.DpadRight);
        yield return Await(() => !look.Aim.Gliding, 1f);
        yield return Frames(2);
        Check(nozzles.Index == (direction > 0 ? 4 : 1), $"and a step back goes back one: {SlotName(nozzles.Selected)}");
        yield return Photo("08-at-the-far-nozzle");

        // ---- nothing in his hands, no nozzle and never the tray is a target while a nozzle is chosen ----
        interactor.AimTargets(scratch);
        int nozzleTargets = 0, trayTargets = 0, heldTargets = 0;
        foreach (AimAssist.Target t in scratch)
        {
            if (t.thing is BeverageControl) nozzleTargets++;
            if (t.thing is BeverageCupSupply s && s.discard) trayTargets++;
            if (Holds(t.thing)) heldTargets++;
        }
        Check(nozzleTargets == 0 && trayTargets == 0 && heldTargets == 0 && heldWrong == 0,
            $"with a nozzle chosen the help's targets hold no nozzle ({nozzleTargets}), never the tray ({trayTargets}), nothing in his hands ({heldTargets}; " +
            $"on {heldWrong} of the steps' frames); {scratch.Count} target(s) left: {string.Join(", ", scratch.Select(t => t.thing != null ? t.thing.name : "?"))}");

        // ---- never the tray: a nudge toward the cup return, let go beside its edge, never settles on it ----
        Vector3 trayPoint = Centre(face.basin.transform);
        float traySize = Mathf.Max(1f, Mathf.Atan2(SmallestHalfWidth(face.basin), (trayPoint - look.transform.position).magnitude) * Mathf.Rad2Deg);
        yield return Glide(look, Beside(look.transform.position, trayPoint, new Vector2(-(traySize + 5f), 0f)));
        look.Aim.Reset();
        Vector2 way = StickToward(look, LookAngles(look.transform), trayPoint);
        float until = Time.realtimeSinceStartup + 2f / LookSpeed;
        while (Time.realtimeSinceStartup < until && AngleOf(look, trayPoint) > traySize + 1.5f)
        {
            PadHold(new GamepadState { rightStick = way * Nudge });
            yield return null;
        }
        PadRelease();
        float letGoTray = AngleOf(look, trayPoint);
        bool ontoTray = false;
        float stop = Time.realtimeSinceStartup + .6f;
        while (Time.realtimeSinceStartup < stop)
        {
            yield return null;
            if (look.Aim.Settling == face.basin || look.Aim.Pulling == face.basin || interactor.Focused == face.basin) ontoTray = true;
        }
        Check(!ontoTray && letGoTray > traySize,
            $"a nudge toward the cup return let go {letGoTray:0.0}° from its middle ({letGoTray - traySize:0.0}° off its {traySize:0.0}° edge, inside the 4° settle) " +
            $"never settles, pulls or lands on it (now {AngleOf(look, trayPoint):0.0}° off, on {Name(interactor.Focused)})");
        yield return Photo("09-beside-the-tray-not-on-it");

        // ---- the tray: a tap keeps the cup, a hold puts it back ----
        yield return Glide(look, trayPoint);
        yield return Frames(2);
        Check(interactor.Focused == face.basin && face.basin.NeedsHold && line.ActionText == ControlHints.Interact + "  " + BeverageStation.HoldPutBackWords,
            $"the crosshair on the cup return with an empty cup: the tray is the crosshair's own, a hold, \"{RecapPhone.Plain(line.ActionText)}\"");
        yield return PadPress(GamepadButton.South);
        yield return Frames(3);
        Check(carry.Count == 1 && carry.Contains(first), $"a tap on the return keeps the cup (in hand: {carry.Summary})");
        yield return HoldSouth(PlayerInteractor.HoldSeconds * .5f, true);
        string trayRing = RingRoundTheButton(face.basin, trayPoint, out bool trayRingOk);
        Check(interactor.HoldProgress > .2f && interactor.HoldProgress < .95f && HoldRing.Fill > .2f && HoldRing.Who == null && trayRingOk,
            $"half a hold: the ring fills round the button of the machine's own line, not on the tray ({interactor.HoldProgress:P0}; ring {HoldRing.Fill:P0}; {trayRing})");
        yield return Photo("10-half-a-hold-at-the-tray");
        PadRelease();
        yield return Frames(3);
        Check(carry.Count == 1 && interactor.HoldProgress == 0f && HoldRing.Fill == 0f, "let go half way: nothing happened, the ring is gone");
        yield return HoldSouth(PlayerInteractor.HoldSeconds + .4f, false);
        Check(carry.Count == 0 && stock != null && stock.MachineCups == cupsBefore,
            $"a hold on the return puts the cup back (in hand: {(carry.Count == 0 ? "nothing" : carry.Summary)}; the machine has {(stock != null ? stock.MachineCups : -1)} cups, {cupsBefore} before)");

        // ---- a drink ordered (Round 3, N1 a): a second cup still on offer, the selection where he looks, not on hers ----
        interactor.ExitStation();
        yield return AfterBlend();
        CustomerBrain who = null;
        yield return OrderADrink(c => who = c);
        DrinkDefinition wanted = who != null ? who.WantedDrink : null;
        BeverageSlot wantedSlot = wanted != null ? nozzles.SlotFor(wanted) : null;
        Check(who != null && wantedSlot != null, $"a customer has ordered a drink the machine pours ({(who != null ? who.CustomerName : "nobody")}: {(wanted != null ? wanted.drinkName : "nothing")})");
        if (wantedSlot == null) yield break;
        string called = who.CustomerName;
        CustomerInteractable talk = who.GetComponent<CustomerInteractable>();
        DrinkOrders.Refresh();
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        yield return Frames(4);
        interactor.EnterStation(drinks);
        yield return AfterBlend();
        yield return Frames(3);
        yield return Glide(look, stackPoint);
        yield return PadPress(GamepadButton.LeftShoulder);
        yield return Frames(3);
        DrinkJob cup = carry.GetHandItem(0) as DrinkJob;
        Check(cup != null && cup.IsEmpty, $"a cup taken for the order (in hand: {carry.Summary})");
        if (cup == null) yield break;
        yield return Frames(2);
        BeverageSlot start = NearestNozzle(nozzles, look.transform);
        // His Nina moment (Day 1, from above): "I can't press another cup and get something else. I can only grab whatever she
        // ordered." Both were so: the stack refused a second cup with one drink ordered, and the selection sat on hers.
        Check(interactor.SelectingNozzle && nozzles.Selected == start && interactor.Focused == face.stack && face.stack.IsAvailable
              && line.ActionText == ControlHints.Interact + "  Take another cup",
            $"{called}'s {wanted.drinkName} ordered, one cup in hand: the stack still offers a second (\"{RecapPhone.Plain(line.ActionText)}\"), and the selection " +
            $"starts on the nozzle nearest the crosshair, {SlotName(nozzles.Selected)}, {(start == wantedSlot ? "which happens to be hers" : "not on hers")}");
        if (start == wantedSlot) Note($"the nozzle nearest the stack is {wanted.drinkName}'s own: the second start below shows the rule");
        yield return Photo("11-an-order-open-the-selection-where-he-looks");
        // ...and where he looks when it comes on again: out of the close-up and back after a while (over the 4 s the same cup keeps
        // its nozzle), the selection starts afresh on the nozzle nearest the close-up's rest view, its middle. The stack's end and the
        // middle are different nozzles, so at least one of the two starts isn't hers: under the old rule both were.
        interactor.ExitStation();
        yield return AfterBlend();
        yield return Seconds(4.5f);
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        yield return Frames(4);
        interactor.EnterStation(drinks);
        yield return AfterBlend();
        yield return Frames(3);
        BeverageSlot restStart = NearestNozzle(nozzles, look.transform);
        Check(interactor.CurrentStation == drinks && interactor.SelectingNozzle && nozzles.Selected == restStart && (start != wantedSlot || restStart != wantedSlot),
            $"back in the close-up a while later the selection starts afresh where he looks: {SlotName(nozzles.Selected)} (nearest the rest view: " +
            $"{SlotName(restStart)}); of its two starts ({SlotName(start)}, {SlotName(restStart)}) at least one isn't {called}'s {wanted.drinkName}");

        // ---- a WRONG drink: chosen with the stick, poured in one press, taken: the machine says nobody waits for it ----
        BeverageSlot wrongSlot = start != wantedSlot && start != null && stock != null && stock.CanBrew(start.drink) ? start
            : nozzles.Slots.FirstOrDefault(s => s != null && s != wantedSlot && s.drink != null && stock != null && stock.CanBrew(s.drink));
        DrinkDefinition wrong = wrongSlot != null ? wrongSlot.drink : null;
        Check(wrong != null, $"another drink to get wrong ({(wrong != null ? wrong.drinkName : "none brewable")})");
        if (wrong == null) yield break;
        yield return AimByStick(look, nozzles, PaddleFor(face, wrongSlot), ok => took = ok);
        Check(took && interactor.Focused == nozzles && line.ActionText == ControlHints.Interact + "  Pour " + wrong.drinkName,
            $"the stick onto {wrong.drinkName}'s cap chooses it, with {called}'s ticket saying {wanted.drinkName}: \"{RecapPhone.Plain(line.ActionText)}\"");
        int beansBeforeWrong = stock != null ? stock.MachineBeans : -1;
        yield return PadPress(GamepadButton.South);
        yield return Until(() => wrongSlot.Cup == cup && wrongSlot.IsPouring, 2f, $"A puts the cup under the {wrong.drinkName} nozzle and pours, one press: nothing stops the wrong drink");
        yield return Frames(2);
        Check(carry.Count == 0 && line.RingShowing && line.ActionText == "Pouring " + wrong.drinkName,
            $"the cup is under the nozzle, the line \"{RecapPhone.Plain(line.ActionText)}\" with the ring ({line.RingFill:P0})");
        yield return Photo("12-pouring-in-one-press");
        yield return Until(() => !wrongSlot.IsPouring && cup != null && !cup.IsEmpty, wrong.brewSeconds * 1.6f + 6f, $"the {wrong.drinkName} is poured");
        yield return Frames(3);
        Check(interactor.SelectingNozzle && interactor.Focused == nozzles && line.ActionText == ControlHints.Interact + "  Take the " + wrong.drinkName,
            $"the pour done, the selection stays on it to take it: \"{RecapPhone.Plain(line.ActionText)}\"");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => carry.Contains(cup) && !cup.IsEmpty, 2f, "A takes the poured drink into a free hand");
        yield return Frames(2);
        Check(RecapPhone.Plain(line.ActionText).Contains("Nobody's waiting for it"),
            $"the {wrong.drinkName} in hand, and nobody ordered one: the machine says so, \"{RecapPhone.Plain(line.ActionText)}\"");
        yield return Photo("12b-the-wrong-drink-made");

        // ---- carried to her: "Offer the Coffee", ✕, "That's not my latte."; the cup stays in hand, she still waits ----
        interactor.ExitStation();
        yield return AfterBlend();
        yield return Until(() => who == null || talk != null && talk.OffersWrongDrink, 30f,
            $"{called} waits for their {wanted.drinkName}: the {wrong.drinkName} in hand is an offer they'd refuse");
        if (who == null || talk == null) yield break;
        yield return OfferTheWrongDrink(who, talk, cup, wanted, wrong, false);
        // The same in first person: the crosshair on them, the same words, the same refusal.
        view.SetFirstPerson(true);
        yield return AfterBlend();
        if (who != null) yield return OfferTheWrongDrink(who, talk, cup, wanted, wrong, true);
        view.SetFirstPerson(false);
        yield return AfterBlend();
        if (who == null) yield break;

        // ---- back at the machine: a tap at the return doesn't pour it away; a hold does (the cup and the beans: the cost) ----
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        yield return Frames(4);
        interactor.EnterStation(drinks);
        yield return AfterBlend();
        yield return Frames(3);
        yield return Glide(look, trayPoint);
        yield return Frames(2);
        Check(interactor.Focused == face.basin && face.basin.NeedsHold && line.ActionText == ControlHints.Interact + "  " + BeverageStation.HoldPourAwayWords(wrong.drinkName),
            $"the refused drink in hand, the crosshair on the return: a hold, \"{RecapPhone.Plain(line.ActionText)}\"");
        yield return PadPress(GamepadButton.South);
        yield return Frames(3);
        Check(carry.Contains(cup), $"a tap on the return keeps the drink (in hand: {carry.Summary})");
        yield return HoldSouth(PlayerInteractor.HoldSeconds + .4f, false);
        Check(carry.Count == 0 && stock != null && stock.MachineBeans == beansBeforeWrong - wrong.beansCost,
            $"a hold pours it away (in hand: {(carry.Count == 0 ? "nothing" : carry.Summary)}; the beans stay spent: {(stock != null ? stock.MachineBeans : -1)}, " +
            $"{beansBeforeWrong - wrong.beansCost} wanted)");
        yield return Photo("13-poured-away-on-a-hold");

        // ---- her own drink: chosen with the stick, poured, taken, and served ("Serve the Latte") ----
        yield return Glide(look, stackPoint);
        yield return PadPress(GamepadButton.LeftShoulder);
        yield return Frames(3);
        DrinkJob right = carry.GetHandItem(0) as DrinkJob;
        Check(right != null && right.IsEmpty, $"another cup for {called}'s {wanted.drinkName} (in hand: {carry.Summary})");
        if (right == null) yield break;
        yield return AimByStick(look, nozzles, PaddleFor(face, wantedSlot), ok => took = ok);
        Check(took && line.ActionText == ControlHints.Interact + "  Pour " + wanted.drinkName,
            $"the stick onto {wanted.drinkName}'s cap: \"{RecapPhone.Plain(line.ActionText)}\"");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => wantedSlot.Cup == right && wantedSlot.IsPouring, 2f, $"A pours the {wanted.drinkName}, one press");
        yield return Until(() => !wantedSlot.IsPouring && right != null && !right.IsEmpty, wanted.brewSeconds * 1.6f + 6f, $"the {wanted.drinkName} is poured");
        yield return Frames(3);
        yield return PadPress(GamepadButton.South);
        yield return Until(() => carry.Contains(right) && !right.IsEmpty, 2f, "A takes it");
        yield return Frames(2);
        Check(RecapPhone.Plain(line.ActionText).Contains($"Take the {wanted.drinkName} to "), $"the drink in hand, who it is for: \"{RecapPhone.Plain(line.ActionText)}\"");
        interactor.ExitStation();
        yield return AfterBlend();
        if (who != null)
        {
            int moneyBefore = ShopEconomy.Instance != null ? ShopEconomy.Instance.Money : -1;
            yield return WalkUpTo(who, false);
            Check(interactor.Focused == talk && interactor.CurrentPrompt == "Serve the " + wanted.drinkName,
                $"walking up to {called} with their own {wanted.drinkName}: E is theirs, \"{interactor.CurrentPrompt}\"");
            if (interactor.Focused == talk) yield return PadPress(GamepadButton.South);
            else { Note($"E wasn't {called}'s from here ({Name(interactor.Focused)}): the lab's hand serves it"); talk.Interact(interactor); }
            yield return Frames(3);
            Check(!carry.Contains(right) && (who == null || !who.HasDrinkOrder) && ShopEconomy.Instance != null && ShopEconomy.Instance.Money > moneyBefore,
                $"their own drink is taken: the cup has gone, paid {(ShopEconomy.Instance != null ? ShopEconomy.Instance.Money - moneyBefore : 0)}");
            yield return Photo("14-their-own-drink-taken");
        }
        if (who != null) { Destroy(who.gameObject); yield return Frames(2); }
        DrinkOrders.Refresh();
        // The paddle's legs need empty hands: whatever a slip above left in them goes back first (said when it does).
        yield return EmptyHands(nozzles);
        // The paddle's leg below is in the close-up again.
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        yield return Frames(4);
        interactor.EnterStation(drinks);
        yield return AfterBlend();
        yield return Frames(3);

        // ---- a paddle with nothing under it: a tap pours nothing, a hold pours (the lock stands) ----
        // His D16 A: "a hold to pour with no cup". With an empty cup in hand the paddle is the selection's ("Pour Espresso": A puts
        // the cup under and pours, no waste), so "empty hands" is said, not assumed: the run of 7 Nov read the selection's words
        // here with two cups in hand, and its tap rightly poured into one.
        yield return Glide(look, Centre(paddle.transform));
        yield return Frames(2);
        string espresso = paddle.slot.drink.drinkName;
        Check(carry.Count == 0 && !interactor.SelectingNozzle && interactor.Focused == paddle && paddle.NeedsHold
              && line.ActionText == ControlHints.Interact + "  " + BeverageStation.HoldPourNoCupWords(espresso),
            $"empty hands ({(carry.Count == 0 ? "nothing in them" : carry.Summary)}; the selection {(interactor.SelectingNozzle ? "ON" : "off")}), the crosshair on " +
            $"{Name(paddle)} with nothing under it: E is the paddle's ({Name(interactor.Focused)}), a hold, \"{RecapPhone.Plain(line.ActionText)}\"");
        int beansBeforeWaste = stock != null ? stock.MachineBeans : -1;
        yield return PadPress(GamepadButton.South);
        yield return Frames(3);
        Check(!paddle.slot.IsPouring && paddle.slot.Cup == null && stock != null && stock.MachineBeans == beansBeforeWaste,
            $"a tap pours nothing (beans {(stock != null ? stock.MachineBeans : -1)}, {beansBeforeWaste} before; {(paddle.slot.Cup == null ? "no cup under it" : "A CUP UNDER IT")})");
        yield return HoldSouth(PlayerInteractor.HoldSeconds + .4f, false);
        Check(paddle.slot.IsPouring && paddle.slot.Cup == null && stock != null && stock.MachineBeans == beansBeforeWaste - paddle.slot.drink.beansCost,
            $"a hold pours with no cup (the lock stands; beans {(stock != null ? stock.MachineBeans : -1)}, {beansBeforeWaste} before; " +
            $"{(paddle.slot.Cup == null ? "onto the tray, no cup under it" : "INTO A CUP")})");
        yield return Photo("15-a-hold-pours-with-no-cup");
        paddle.slot.CancelForDayClose();   // the lab's hand stops the waste (nothing to strand)
        yield return Frames(3);

        // ---- help still helps: her case, with empty hands (a paddle is a target then) ----
        // Fix round 4 (7 Nov 2026, his Mac): the eight settles below failed with "isn't among the help's targets", two cups in hand
        // from the slip above. That was right for what was there: with a cup in hand the selection is on, and the nozzles are no
        // targets (step, don't aim; nothing settles a thumb onto Tea). With empty hands the selection is off and a paddle is a target,
        // which is her case; said first, so a wrong start reads as itself and not as eight lost settles.
        interactor.AimTargets(scratch);
        bool paddleIsATarget = scratch.Any(t => t.thing == paddle);
        Check(carry.Count == 0 && !interactor.SelectingNozzle && paddleIsATarget,
            $"empty hands, nothing under the paddle: the selection is {(interactor.SelectingNozzle ? "ON" : "off")} and {Name(paddle)} is " +
            $"{(paddleIsATarget ? "" : "NOT ")}one of the help's targets ({scratch.Count} target(s); in hand: {(carry.Count == 0 ? "nothing" : carry.Summary)})");
        foreach (AimHelpLevel level in new[] { AimHelpLevel.Light, AimHelpLevel.Strong })
        {
            AimAssist.Strength = level;
            yield return SmallNudge(look, paddle, new Vector2(0f, 1f), $"{level}: from below");
            yield return SmallNudge(look, paddle, new Vector2(-1f, 0f), $"{level}: from the left");
            yield return SmallNudge(look, paddle, new Vector2(1f, 0f), $"{level}: from the right");
            yield return JustPast(look, paddle, level);
        }
        AimAssist.Strength = AimHelpLevel.Light;
        yield return Photo("16-a-small-nudge-settled-on-the-paddle");

        // Strong pushes are free.
        yield return FullPushCloseUp(look, stackPoint);

        // ---- two orders open: the stack offers another cup ----
        interactor.ExitStation();
        yield return AfterBlend();
        CustomerBrain second = null, third = null;
        yield return OrderADrink(c => second = c);
        if (second != null) yield return OrderADrink(c => third = c);
        DrinkOrders.Refresh();
        if (second != null && third != null)
        {
            PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
            yield return Frames(4);
            interactor.EnterStation(drinks);
            yield return AfterBlend();
            yield return Frames(3);
            yield return Glide(look, stackPoint);
            yield return PadPress(GamepadButton.LeftShoulder);
            yield return Frames(3);
            yield return Glide(look, stackPoint);
            yield return Frames(2);
            Check(carry.Count == 1 && DrinkOrders.CupsStillWanted() == 2 && face.stack.IsAvailable && interactor.Focused == face.stack
                  && line.ActionText == ControlHints.Interact + "  Take another cup",
                $"one cup in hand, two drinks ordered ({second.WantedDrinkName}, {third.WantedDrinkName}): the stack offers another (\"{RecapPhone.Plain(line.ActionText)}\"; " +
                $"cups still wanted {DrinkOrders.CupsStillWanted()})");
            yield return PadPress(GamepadButton.RightShoulder);
            yield return Frames(3);
            Check(carry.Count == 2, $"RB takes the second cup (in hand: {carry.Summary})");
            yield return Photo("17-another-cup-for-another-order");
            interactor.ExitStation();
            yield return AfterBlend();
        }
        else Note("no second drink customer could be had: 'another cup for another order' isn't checked");
        if (second != null) Destroy(second.gameObject);
        if (third != null) Destroy(third.gameObject);
        yield return Frames(2);
        DrinkOrders.Refresh();
        // The cups go back (the lab's hand: the bench part needs free hands).
        for (int i = 0; i < 2 && carry.Count > 0; i++)
        {
            carry.UseAutomaticHand();
            if (carry.Carried is DrinkJob spare && spare.IsEmpty && stock != null) stock.ReturnCup();
            carry.Consume();
        }
        Check(carry.Count == 0, $"the cups went back (in hand: {(carry.Count == 0 ? "nothing" : carry.Summary)})");
    }

    // Exactly one empty cup in the left hand, nothing pouring, nothing standing in a pad: the state the legs that follow need. When
    // it is already so, nothing happens; otherwise the lab's hand puts it so (a slip above then costs its own check, not twenty: the
    // first run on his Mac, 2 Nov 2026, lost a cup to R1 at 24.7 s and every check after read a machine the lab never meant to make).
    IEnumerator OneEmptyCup(DispenserFrameCheck.Face face, NozzleSelection nozzles)
    {
        bool cupsInPads = false, pouring = false;
        foreach (BeverageSlot s in nozzles.Slots) { if (s == null) continue; if (s.IsPouring) pouring = true; if (s.Cup != null) cupsInPads = true; }
        bool one = carry.Count == 1 && carry.GetHandItem(0) is DrinkJob held && held.IsEmpty && !held.Locked;
        if (one && !cupsInPads && !pouring) yield break;
        Note($"the lab's hand puts the machine back to one empty cup in hand (had: {(carry.Count == 0 ? "nothing" : carry.Summary)}; " +
             $"pouring {pouring}; cups in pads {cupsInPads})");
        ClearTheMachine(nozzles);
        yield return Frames(2);
        DrinkOrders.Refresh();
        if (face.stack != null) face.stack.Interact(interactor);
        yield return Frames(2);
        Check(carry.Count == 1 && carry.GetHandItem(0) is DrinkJob, $"one empty cup in the left hand again (in hand: {(carry.Count == 0 ? "nothing" : carry.Summary)})");
    }

    // Nothing in Ace's hands, nothing pouring, nothing standing in a pad: what the paddle's legs need (a paddle with no cup under it
    // and none in hand to put there, so the selection is off). When it is already so, nothing happens; otherwise the lab's hand puts
    // it so and says what it found, so a slip above costs its own checks and not the paddle's (fix round 4, 7 Nov 2026: a push that
    // never left the stack left two empty cups in hand, and ten checks after it read the selection's machine as the paddle's).
    IEnumerator EmptyHands(NozzleSelection nozzles)
    {
        bool cupsInPads = false, pouring = false;
        foreach (BeverageSlot s in nozzles.Slots) { if (s == null) continue; if (s.IsPouring) pouring = true; if (s.Cup != null) cupsInPads = true; }
        if (carry.Count == 0 && !cupsInPads && !pouring) yield break;
        Note($"the lab's hand empties Ace's hands for the paddle's legs (had: {(carry.Count == 0 ? "nothing" : carry.Summary)}; " +
             $"pouring {pouring}; cups in pads {cupsInPads})");
        ClearTheMachine(nozzles);
        yield return Frames(2);
        DrinkOrders.Refresh();
    }

    // The lab's hand: every pour stopped, every cup standing in a pad taken away, and Ace's hands emptied (an empty cup back to the
    // machine's stock, a drink thrown away). A player can't do this in one go: it only resets what a slip above left.
    void ClearTheMachine(NozzleSelection nozzles)
    {
        ShopInventory stock = ShopInventory.Instance;
        foreach (BeverageSlot s in nozzles.Slots)
        {
            if (s == null) continue;
            DrinkJob standing = s.Cup;
            if (s.IsPouring || standing != null) s.CancelForDayClose();
            if (standing != null)
            {
                if (standing.IsEmpty && stock != null) stock.ReturnCup();
                Destroy(standing.gameObject);
            }
        }
        // Two hands at most: the bound only keeps a hand that won't let go from turning this into a hang.
        for (int guard = 0; guard < 4 && carry.Count > 0; guard++)
        {
            carry.UseAutomaticHand();
            if (carry.Carried is DrinkJob spare && spare.IsEmpty && stock != null) stock.ReturnCup();
            carry.Consume();
        }
    }

    // ---------- Round 3 (N1 a): the thumb's aim, and a drink offered ----------

    // The right stick pushed toward a cap's paddle, the way a thumb aims, until the crosshair is ON that cap (its paddle or its cup
    // pad: PlayerInteractor.AimedNozzle, the same word the selection takes on arriving) or the push times out; then let go. The
    // nozzles are no targets of the help while one is chosen, so nothing pulls the crosshair there: the thumb alone gets it on.
    // `took`: let go, the crosshair is still on that cap and the selection is that nozzle.
    // Fix round 4 (7 Nov 2026, his Mac): the push went on only while the selection wasn't that nozzle. Aimed at the cap the selection
    // already sat on (from the stack it starts on its nearest, Coffee), it ended before its first frame, with the crosshair still on
    // the stack, where E is the stack's ("Take another cup"): A then took a second cup instead of pouring Ingrid's Coffee. Whatever
    // the selection is, the thumb now gets there.
    IEnumerator AimByStick(BeverageLook look, NozzleSelection nozzles, BeverageControl paddle, Action<bool> took)
    {
        if (paddle == null || paddle.slot == null) { took(false); yield break; }
        Vector3 point = Centre(paddle.transform);
        float until = Time.realtimeSinceStartup + 3f / LookSpeed;
        while (Time.realtimeSinceStartup < until && interactor.AimedNozzle != paddle.slot)
        {
            Vector2 way = StickToward(look, LookAngles(look.transform), point);
            PadHold(new GamepadState { rightStick = way * .6f });
            yield return null;
        }
        PadRelease();
        yield return Frames(3);
        took(nozzles.Selected == paddle.slot && interactor.AimedNozzle == paddle.slot);
    }

    // The paddle (the cap's hit box) of a nozzle, from the face's row.
    static BeverageControl PaddleFor(DispenserFrameCheck.Face face, BeverageSlot slot)
    {
        foreach (var p in face.paddles)
            if (p.thing is BeverageControl c && c.slot == slot) return c;
        return null;
    }

    // Ace a step from them (a free spot that sees them in first person), turned to them; in first person the view on a part of them
    // the reach ray gets to (a chair or a table can hide the chest from one side: the Stations lab's way).
    IEnumerator WalkUpTo(CustomerBrain who, bool firstPerson)
    {
        if (who == null) yield break;
        Vector3 spot = FreeSpotNear(who.transform.position, 1.1f, firstPerson ? who : null);
        PutAce(spot, Yaw(spot, who.transform.position));
        yield return Frames(4);
        if (firstPerson && who != null)
        {
            yield return AfterBlend();
            Vector2 a = AimAssist.Angles(Eye(), SeenPoint(Eye(), who));
            view.LookTo(a.x, a.y);
            view.Aim.Reset();
        }
        yield return Frames(4);
    }

    // A wrong drink carried to them (Round 3, N1 a): E is theirs with "Offer the Coffee" (the words match ✕: it offers), ✕, and they
    // say "That's not my latte." over their head with their own drink's picture; the cup stays in Ace's hand, full; they still wait
    // for their drink; no money changes hands.
    IEnumerator OfferTheWrongDrink(CustomerBrain who, CustomerInteractable talk, DrinkJob cup, DrinkDefinition wanted, DrinkDefinition wrong, bool firstPerson)
    {
        string where = firstPerson ? "first person" : "from above";
        string called = who != null ? who.CustomerName : "them";
        yield return WalkUpTo(who, firstPerson);
        if (who == null) yield break;
        Check(interactor.Focused == talk && interactor.CurrentPrompt == CustomerInteractable.OfferWords(wrong) && !interactor.PromptIsReason,
            $"{where}, walking up to {called} with the {wrong.drinkName}: E is theirs, \"{interactor.CurrentPrompt}\" (on {Name(interactor.Focused)}; " +
            $"not \"Serve\": ✕ offers, they say whether it's theirs)");
        int moneyBefore = ShopEconomy.Instance != null ? ShopEconomy.Instance.Money : -1;
        int refusedBefore = talk.Refusals;
        if (interactor.Focused == talk) yield return PadPress(GamepadButton.South);
        else
        {
            Note($"{where}: E wasn't {called}'s from here ({Name(interactor.Focused)}): the lab's hand offers it, so the refusal is still read");
            talk.Interact(interactor);
            yield return Frames(3);
        }
        yield return Frames(2);
        if (who == null) yield break;
        bool said = Barks.TryGetShown(who.transform, out Barks.Shown shown);
        string words = CustomerInteractable.WrongDrinkWords(wanted), picture = CustomerBrain.OrderIcon(wanted);
        Check(talk.Refusals == refusedBefore + 1 && said && shown.text == words && shown.icon == picture,
            $"{where}, ✕: {called} refuses it over their head, \"{(said ? shown.text : "nothing shown")}\" (\"{words}\"), the picture beside it " +
            $"'{(said ? shown.icon : "")}' (their own drink's, '{picture}')");
        Check(cup != null && carry.Contains(cup) && !cup.IsEmpty && cup.Drink == wrong && who.HasDrinkOrder && !who.IsLeaving
              && (ShopEconomy.Instance == null || ShopEconomy.Instance.Money == moneyBefore),
            $"{where}: the cup stays in hand, full ({(carry.Count == 0 ? "nothing" : carry.Summary)}); {called} still waits for their {wanted.drinkName} " +
            $"(order open {who.HasDrinkOrder}, leaving {who.IsLeaving}); no money changed hands");
        yield return Photo(firstPerson ? "12d-refused-in-first-person" : "12c-a-wrong-drink-refused");
    }

    // A spot `distance` from `target` where Ace's body fits (and, given `seeing`, from whose eye that customer can be aimed at):
    // the Stations lab's search.
    Vector3 FreeSpotNear(Vector3 target, float distance, CustomerBrain seeing = null)
    {
        float floor = movement.transform.position.y - 1f;
        Vector3 fallback = Vector3.zero;
        bool anyFree = false;
        for (int ring = 0; ring < 4; ring++)
            for (int k = 0; k < 16; k++)
            {
                float a = k * 22.5f * Mathf.Deg2Rad;
                Vector3 p = new Vector3(target.x + Mathf.Sin(a) * (distance + ring * .3f), floor, target.z + Mathf.Cos(a) * (distance + ring * .3f));
                Vector3 low = p + Vector3.up * (PlayerMovement.CapsuleRadius + .1f), high = p + Vector3.up * (PlayerMovement.StandingHeight - PlayerMovement.CapsuleRadius);
                bool blocked = false;
                foreach (Collider c in Physics.OverlapCapsule(low, high, PlayerMovement.BodyRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!c.transform.IsChildOf(movement.transform)) { blocked = true; break; }
                if (blocked) continue;
                Vector3 spot = new Vector3(p.x, 0f, p.z);
                if (seeing == null || Sees(p + Vector3.up * 1.65f, seeing)) return spot;
                if (!anyFree) { fallback = spot; anyFree = true; }
            }
        return anyFree ? fallback : target + Vector3.back * distance;
    }

    bool Sees(Vector3 eye, CustomerBrain who)
    {
        foreach (Vector3 point in AimPointsOf(who))
            if (Clear(eye, point, who)) return true;
        return false;
    }

    // The first part of them the eye sees (their face, their chest, their middle), the chest when none is clear.
    Vector3 SeenPoint(Vector3 eye, CustomerBrain who)
    {
        foreach (Vector3 point in AimPointsOf(who))
            if (Clear(eye, point, who)) return point;
        return Chest(who);
    }

    static IEnumerable<Vector3> AimPointsOf(CustomerBrain who)
    {
        if (who.LookTarget != null) yield return who.LookTarget.position;
        yield return Chest(who);
        yield return who.transform.position + Vector3.up * 1f;
    }

    static Vector3 Chest(CustomerBrain who) =>
        who.LookTarget != null ? who.LookTarget.position - Vector3.up * .2f : who.transform.position + Vector3.up * 1.4f;

    // Nothing solid between an eye and a point but the customer (the reach ray stops at the first solid).
    bool Clear(Vector3 eye, Vector3 point, CustomerBrain who)
    {
        Vector3 to = point - eye;
        foreach (RaycastHit hit in Physics.RaycastAll(eye, to.normalized, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(movement.transform) || hit.collider.transform.IsChildOf(who.transform)) continue;
            return false;
        }
        return true;
    }

    static float Yaw(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    }

    // The nozzle nearest the look's crosshair, as the selection reckons it (the angle from the look to each cup pad's middle).
    static BeverageSlot NearestNozzle(NozzleSelection nozzles, Transform look)
    {
        BeverageSlot best = null;
        float bestAngle = float.PositiveInfinity;
        foreach (BeverageSlot s in nozzles.Slots)
        {
            float a = Vector3.Angle(look.forward, nozzles.PointOf(s) - look.position);
            if (a < bestAngle) { bestAngle = a; best = s; }
        }
        return best;
    }

    static string SlotName(BeverageSlot slot) => slot == null ? "none" : slot.drink != null ? slot.drink.drinkName : slot.name;

    // Half the smallest width of a thing's hit box (metres), for an edge in degrees.
    static float SmallestHalfWidth(Component thing)
    {
        Collider c = thing.GetComponentInChildren<Collider>();
        if (c == null) return .05f;
        Vector3 e = c.bounds.extents;
        return Mathf.Min(e.x, Mathf.Min(e.y, e.z));
    }

    // A / Cross held for `seconds`; `keep` leaves it down (the caller lets go), else it is let go and a few frames pass.
    IEnumerator HoldSouth(float seconds, bool keep)
    {
        PadHold(new GamepadState().WithButton(GamepadButton.South));
        yield return Seconds(seconds);
        if (keep) yield break;
        PadRelease();
        yield return Frames(3);
    }

    // 8 Nov 2026 (Round 6 fix C3; the director's review of run 2, §7 item 4: the table wipe's ring "drawn on the table ... two circles on
    // one table"; the brief: "the drinks machine's too if its hold shows the bottom prompt ... a ring on it is the same complaint"): a
    // hold at the machine fills a ring round the button of the machine's own line at the bottom (where the café's prompt line is), as
    // Grace's hold for quiet does, and nothing on the thing held. `ok` when so; the words say where the button and the ring were.
    static string RingRoundTheButton(Interactable thing, Vector3 at, out bool ok)
    {
        Rect button = HoldRing.Glyph, ring = HoldRing.OnScreen;
        Vector3 there = Camera.main != null ? Camera.main.WorldToScreenPoint(at) : new Vector3(0f, 0f, -1f);
        float sf = Mathf.Sqrt(Mathf.Max(.1f, Screen.width / 1920f) * Mathf.Max(.1f, Screen.height / 1080f));
        bool onIt = there.z > 0f && ring.Overlaps(new Rect(there.x - 60f * sf, there.y - 60f * sf, 120f * sf, 120f * sf));
        ok = HoldRing.OnThePrompt && thing != null && HoldRing.For == thing.transform && button.width > 0f && ring.Contains(button.center)
             && button.yMax <= Screen.height * .3f && !onIt;
        return $"the button {button.xMin:0}-{button.xMax:0} x {button.yMin:0}-{button.yMax:0}, the ring {ring.width / sf:0} px at 1080p, " +
               (onIt ? "ON the thing held" : "nothing on the thing held");
    }

    // A customer who orders a drink: the opening's drink lesson spawns one (the spawner's own Spawn, as part 2 does for the
    // repair), they walk to the counter, and the check's hand takes the order through the conversation (this check is about
    // aiming). Up to 90 s for the walk.
    IEnumerator OrderADrink(Action<CustomerBrain> got)
    {
        DayOneOpening opening = (DayOneOpening)typeof(CustomerSpawner).GetField("opening", Any).GetValue(spawner);
        CustomerBrain who = null;
        for (int attempt = 0; attempt < 6 && who == null; attempt++)
        {
            opening.Reset(true);   // the lesson's first visit: a drink
            typeof(CustomerSpawner).GetMethod("Spawn", Any).Invoke(spawner, null);
            CustomerBrain c = spawner.OpeningCustomer;
            if (c == null) break;
            if (c.Record != null && c.Record.kind == JobKind.Drink && c.WantedDrink != null) who = c;
            else { Destroy(c.gameObject); yield return Frames(2); }
        }
        Check(who != null, $"a customer comes in for a drink ({(who != null ? who.CustomerName + ", " + who.WantedDrinkName : "none")})");
        if (who == null) yield break;
        yield return Until(() => who == null || who.CanHearIntake, 90f, "they reach the counter");
        if (!lastWait || who == null) yield break;
        Transform till = interactor.CounterStation.StandPoint;
        PutAce(till.position, till.eulerAngles.y);
        yield return Frames(4);
        conversation.Begin(who);
        for (int i = 0; i < 12 && conversation.InConversation && who != null && !who.WasAccepted; i++)
        {
            conversation.Advance();
            yield return Seconds(.35f);
        }
        yield return Await(() => !conversation.InConversation, 6f);
        if (conversation.InConversation) conversation.Advance();
        yield return Await(() => !conversation.InConversation, 2f);
        if (conversation.InConversation) conversation.End();
        Check(who != null && who.WasAccepted && who.HasDrinkOrder, $"their order is taken ({(who != null ? who.WantedDrinkName : "?")})");
        if (who != null && who.HasDrinkOrder) got(who);
    }

    // Espresso's control in a row of the face (its places or its paddles, left to right): by the drink's name, or the fourth from
    // the left, as the installer lays the six out (BeverageStationSetup: Coffee, Tea, Hot chocolate, Espresso, Americano, Latte).
    static BeverageControl Espresso(List<(string name, Interactable thing)> row)
    {
        foreach (var entry in row)
            if (entry.thing is BeverageControl c && c.slot != null && c.slot.drink != null
                && string.Equals(c.slot.drink.drinkName, "Espresso", StringComparison.OrdinalIgnoreCase)) return c;
        return row.Count == 6 ? row[3].thing as BeverageControl : null;
    }

    // The stick's way (a unit vector) that turns the close-up's look from `at` toward `point`: the look turns stickSpeed.x a
    // second sideways and stickSpeed.y up and down at full stick, up and down turned over with invert Y (BeverageLook).
    static Vector2 StickToward(BeverageLook look, Vector2 at, Vector3 point)
    {
        Vector2 want = AimAssist.Angles(look.transform.position, point);
        Vector2 off = new Vector2(Mathf.DeltaAngle(at.x, want.x), want.y - at.y);
        Vector2 way = new Vector2(off.x / Mathf.Max(1f, look.stickSpeed.x), -off.y / (Mathf.Max(1f, look.stickSpeed.y) * GameSettings.YSign));
        return way.sqrMagnitude > 1e-12f ? way.normalized : Vector2.zero;
    }

    // Anything in Ace's hands a target of the help, what it pulled toward, slowed by or settled on, or the pick (23 Oct 2026)?
    bool HeldHelped(AimAssist.State aim)
    {
        interactor.AimTargets(scratch);
        foreach (AimAssist.Target t in scratch)
            if (Holds(t.thing)) return true;
        return Holds(aim.Pulling) || Holds(aim.Slowing) || Holds(aim.Settling) || Holds(interactor.Focused);
    }

    // Part of something in Ace's hands.
    bool Holds(UnityEngine.Object thing)
    {
        if (thing == null || carry == null || carry.Count == 0) return false;
        Component part = thing as Component;
        JobBase job = part != null ? part.GetComponentInParent<JobBase>() : null;
        return job != null && carry.Contains(job);
    }

    // STRONG PUSHES ARE FREE in the close-up: full stick from the cup stack across the nozzles, frame by frame, with the help on
    // (Light, then Strong) and off; the help's own share 0 on every frame. Short enough to stay inside the look's turn (52°).
    IEnumerator FullPushCloseUp(BeverageLook look, Vector3 stackPoint)
    {
        float seconds = Mathf.Min(.35f, 40f / Mathf.Max(1f, look.stickSpeed.x * GameSettings.PadLookScale));
        Func<Vector2> angles = () => LookAngles(look.transform);
        Func<AimAssist.State> state = () => look.Aim;
        var rates = new Dictionary<AimHelpLevel, Rate>();
        foreach (AimHelpLevel level in new[] { AimHelpLevel.Light, AimHelpLevel.Strong, AimHelpLevel.Off })
        {
            AimAssist.Strength = level == AimHelpLevel.Off ? AimHelpLevel.Light : level;
            yield return Glide(look, stackPoint);
            look.Aim.Reset();
            AimAssist.Enabled = level != AimHelpLevel.Off;
            var r = new Rate();
            yield return PushRate(new Vector2(1f, 0f), seconds, null, null, r, angles, state);
            rates[level] = r;
            AimAssist.Enabled = true;
        }
        AimAssist.Strength = AimHelpLevel.Light;
        Rate bare = rates[AimHelpLevel.Off];
        foreach (AimHelpLevel level in new[] { AimHelpLevel.Light, AimHelpLevel.Strong })
        {
            Rate r = rates[level];
            Check(bare.rate > .01f && r.rate >= bare.rate * .98f && r.helpedFrames == 0,
                $"{level}: a full push across the nozzles turns at full speed ({r.rate:0}°/s, {bare.rate:0}°/s with no help, over {r.frames} frames; " +
                $"the help's share above 0 on {r.helpedFrames} of them)");
        }
    }

    // Her case (19 Oct, the help helped her once it was on): the look starts 3° off the paddle's edge on one side, a small nudge
    // toward it stops 2.5° off its edge, and let go it settles on it within half a second.
    IEnumerator SmallNudge(BeverageLook look, Interactable paddle, Vector2 side, string what)
    {
        Vector3 point = Centre(paddle.transform);
        float size = HalfSize(paddle, point);
        yield return Glide(look, Beside(look.transform.position, point, side * (size + 3f)));
        look.Aim.Reset();
        Vector2 way = StickToward(look, LookAngles(look.transform), point);
        float until = Time.realtimeSinceStartup + 2f / LookSpeed;
        while (Time.realtimeSinceStartup < until && AngleOf(look, point) > size + 2.5f)
        {
            PadHold(new GamepadState { rightStick = way * Nudge });
            yield return null;
        }
        PadRelease();
        float letGo = AngleOf(look, point);
        yield return Await(() => interactor.Focused == paddle && !look.Aim.Gliding && AngleOf(look, point) < 1f, .5f);
        Check(lastWait, $"{what}: a small nudge let go {letGo:0.0}° from the paddle's middle ({letGo - size:0.0}° off its {size:0.0}° edge) settles " +
                        $"on it ({AngleOf(look, point):0.00}° off; A would use {Name(interactor.Focused)})");
    }

    // One that went just past it: from 5° below the paddle's middle a nudge straight up until 0.5° past its far edge; let go, it
    // settles back onto it (behind by less than half the push: the bench's rule, AimAssist).
    IEnumerator JustPast(BeverageLook look, Interactable paddle, AimHelpLevel level)
    {
        Vector3 point = Centre(paddle.transform);
        float size = HalfSize(paddle, point);
        yield return Glide(look, Beside(look.transform.position, point, new Vector2(0f, 5f)));
        look.Aim.Reset();
        Vector2 up = new Vector2(0f, GameSettings.YSign);   // the look turns up for the stick pushed up (down with invert Y)
        float until = Time.realtimeSinceStartup + 2f / LookSpeed;
        while (Time.realtimeSinceStartup < until
               && !(LookAngles(look.transform).y < AimAssist.Angles(look.transform.position, point).y && AngleOf(look, point) >= size + .5f))
        {
            PadHold(new GamepadState { rightStick = up * Nudge });
            yield return null;
        }
        PadRelease();
        float letGo = AngleOf(look, point);
        yield return Await(() => interactor.Focused == paddle && !look.Aim.Gliding && AngleOf(look, point) < 1f, .6f);
        Check(lastWait, $"{level}: a nudge that went just past the paddle (let go {letGo:0.0}° from its middle, {letGo - size:0.0}° past its far edge) " +
                        $"settles back onto it ({AngleOf(look, point):0.00}° off; A would use {Name(interactor.Focused)})");
    }

    // The pushes' time limits were set at pad look x1, and the lab plays under the player's own Settings (the slider goes down to
    // x0.5, where "just past the paddle" needs 2.3 s at 15 fps and had 2): so they are divided by the pad look speed, and never
    // shorter than at x1 (the review, 23 Oct 2026).
    static float LookSpeed => Mathf.Clamp(GameSettings.PadLookScale, .25f, 1f);

    // The close-up's look glides onto a point (a D-pad step's glide: the help must be on), and comes to rest.
    IEnumerator Glide(BeverageLook look, Vector3 point)
    {
        look.StepAimTo(point);
        yield return Frames(2);
        yield return Await(() => !look.Aim.Gliding, 1.5f);
        yield return Frames(2);
    }

    // The heading and tilt a transform looks along (degrees; tilt positive looks down, as AimAssist's).
    static Vector2 LookAngles(Transform t)
    {
        Vector3 f = t.forward;
        return new Vector2(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, -Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg);
    }

    static float AngleOf(BeverageLook look, Vector3 point) => Vector3.Angle(look.transform.forward, point - look.transform.position);

    // A point as far from the eye as `point`, turned from it by `offset` (degrees: heading, tilt; tilt positive is below).
    static Vector3 Beside(Vector3 eye, Vector3 point, Vector2 offset)
    {
        Vector2 a = AimAssist.Angles(eye, point);
        return eye + Quaternion.Euler(a.y + offset.y, a.x + offset.x, 0f) * Vector3.forward * (point - eye).magnitude;
    }

    // ---------- the bench: friction over the step's targets, and the D-pad through what hides one ----------

    // A light push held 0.1 s with the cursor on a screw of the step to do now, then the same push in the open: over the screw
    // the cursor moves at no more than 0.6 of its open speed (§4.6; 0.55 asked).
    IEnumerator FrictionOver(ScrewTarget screw, Camera cam, float scale)
    {
        if (!OfTheStep(screw)) { Note("friction: the screws aren't the step to do now on this device: left out"); yield break; }
        Vector2 on = cam.WorldToScreenPoint(screw.GetComponent<Screw>().HeadPoint);
        PadCursor.GlideTo(on);
        yield return Seconds(.35f);
        Check(inspector.HoveredIsStepTarget, $"the cursor on a screw of the step to do now (hovered: {(inspector.Hovered != null ? inspector.Hovered.name : "nothing")})");
        Vector2 before = PadCursor.Position;
        PadHold(new GamepadState { rightStick = new Vector2(.3f, 0f) });
        yield return Seconds(.1f);
        PadRelease();
        yield return Frames(2);
        float over = (PadCursor.Position - before).magnitude;
        // The open: a corner of the screen with nothing to settle on near it.
        Vector2 open = new Vector2(Screen.width * .5f, Screen.height * .06f);
        PadCursor.GlideTo(open);
        yield return Seconds(.35f);
        before = PadCursor.Position;
        PadHold(new GamepadState { rightStick = new Vector2(.3f, 0f) });
        yield return Seconds(.1f);
        PadRelease();
        yield return Frames(2);
        float openMove = (PadCursor.Position - before).magnitude;
        Check(openMove > 1f && over <= openMove * .6f,
            $"over a target of the step the cursor moves slower: {over / scale:0.0} px against {openMove / scale:0.0} px in the open ({(openMove > 0f ? over / openMove : 0f):0.00}x; 0.6 at most)");
    }

    // A block in the camera's line to one of the step's screws: the screw is out of sight, and D-pad right still gets there.
    IEnumerator HiddenStepTarget(JobBase job, ScrewTarget screw, Camera cam, float scale)
    {
        if (!OfTheStep(screw)) { Note("the hidden step target: the screws aren't the step to do now on this device: left out"); yield break; }
        Screw s = screw.GetComponent<Screw>();
        Vector3 head = s.HeadPoint;
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = "Aim help check: something in the way";
        block.transform.position = Vector3.Lerp(cam.transform.position, head, .7f);
        block.transform.localScale = Vector3.one * .012f;
        Physics.SyncTransforms();
        yield return Frames(3);
        bool hidden = !inspector.IsSeen(screw.transform);
        Check(hidden, "a block between the camera and a screw of the step: it is out of sight");
        Vector2 at = cam.WorldToScreenPoint(head);
        PadCursor.GlideTo(new Vector2(Screen.width * .08f, Screen.height * .9f));
        yield return Seconds(.4f);
        bool reached = false;
        for (int i = 0; i < 8 && !reached; i++)
        {
            yield return PadPress(GamepadButton.DpadRight);
            yield return Seconds(.3f);
            reached = (PadCursor.Position - at).magnitude <= 12f * scale;
        }
        Check(reached, $"D-pad right reaches the hidden screw all the same (the step's targets first, hidden or not)");
        yield return Photo("04b-dpad-to-a-hidden-screw");
        Destroy(block);
        yield return Frames(2);
    }

    bool OfTheStep(ScrewTarget screw)
    {
        RepairChecklist.Step step = inspector.CurrentStep;
        Screw s = screw != null ? screw.GetComponent<Screw>() : null;
        return step != null && step.targets != null && s != null && step.targets.Contains(s);
    }

    // ---------- the bench: the cursor let go near a screw ----------

    // From a point `distance` off the target, on a side where the target is the nearest thing to settle on.
    IEnumerator CursorSettles(Vector2 target, List<Vector2> others, float distance, string what)
    {
        Vector2 offset = Vector2.zero;
        bool found = false;
        for (int k = 0; k < 24 && !found; k++)
        {
            float a = k * 15f * Mathf.Deg2Rad;
            Vector2 o = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * distance;
            Vector2 p = target + o;
            if (p.x < 5f || p.y < 5f || p.x > Screen.width - 5f || p.y > Screen.height - 5f) continue;
            if (others.All(q => (q - p).magnitude > distance + 6f)) { offset = o; found = true; }
        }
        if (!found)
        {
            Note($"  no side {what} from the screw where it's the nearest thing to settle on: skipped");
            yield break;
        }
        what = $"{what} off ({Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg:0}°)";
        PadCursor.GlideTo(target + offset);
        yield return Seconds(.35f);
        // A small push toward it, then let go.
        Vector2 dir = (-offset).normalized;
        PadHold(new GamepadState { rightStick = dir * .3f });
        yield return Frames(2);
        PadRelease();
        float letGo = Time.realtimeSinceStartup;
        float tolerance = 3f * Mathf.Max(.5f, Screen.height / 1080f);
        yield return Await(() => (PadCursor.Position - target).magnitude <= tolerance, .5f);
        Check(lastWait, $"the cursor let go {what} of a screw settles on it in {Time.realtimeSinceStartup - letGo:0.00} s ({(PadCursor.Position - target).magnitude:0.0} px off)");
    }

    // The work's place of what the pad's cursor sits on, within 12 px (at 1080p): a part's (ItemInspector.WorkOrder), a
    // reachable grime spot's (2), or -1 for nothing.
    static int StopUnder(JobBase job, Camera cam, List<GrimeSpot> grime, Vector2 at)
    {
        float limit = 12f * Mathf.Max(.5f, Screen.height / 1080f);
        BenchInteractable part = NearestPart(job, cam, at, out float px);
        float grimePx = float.PositiveInfinity;
        foreach (GrimeSpot g in grime)
        {
            if (g == null) continue;
            Vector3 s = cam.WorldToScreenPoint(Centre(g.transform));
            if (s.z > 0f) grimePx = Mathf.Min(grimePx, (new Vector2(s.x, s.y) - at).magnitude);
        }
        if (part != null && px < limit && px <= grimePx) return ItemInspector.WorkOrder(part);
        return grimePx < limit ? 2 : -1;
    }

    // The grime spots the D-pad steps to, as ItemInspector gathers them: active, on screen, and nothing between the camera
    // and the spot (ItemInspector.Uncovered's ray).
    static List<GrimeSpot> ReachableGrime(JobBase job, Camera cam)
    {
        var found = new List<GrimeSpot>();
        var roots = new List<Transform> { job.transform };
        foreach (GameObject loose in job.LooseParts) if (loose != null) roots.Add(loose.transform);
        foreach (Transform root in roots)
            foreach (GrimeSpot g in root.GetComponentsInChildren<GrimeSpot>())
            {
                if (!g.isActiveAndEnabled || !On(cam, g.transform)) continue;
                Vector3 to = Centre(g.transform) - cam.transform.position;
                if (Physics.Raycast(cam.transform.position, to.normalized, out RaycastHit hit, to.magnitude + .05f)
                    && hit.collider.GetComponentInParent<GrimeSpot>() != g) continue;
                found.Add(g);
            }
        return found;
    }

    static BenchInteractable NearestPart(JobBase job, Camera cam, Vector2 at, out float px)
    {
        px = float.PositiveInfinity;
        BenchInteractable best = null;
        foreach (BenchInteractable p in AllParts(job))
        {
            if (!p.isActiveAndEnabled || !Seen(cam, p.transform)) continue;   // a part under the device can't be what the cursor sits on
            Vector3 s = cam.WorldToScreenPoint(Centre(p.transform));
            if (s.z <= 0f) continue;
            float d = (new Vector2(s.x, s.y) - at).magnitude;
            if (d < px) { px = d; best = p; }
        }
        return best;
    }

    // ---------- looking ----------

    Vector3 Eye()
    {
        Vector3 p = movement.transform.position;
        return new Vector3(p.x, p.y - 1f + view.eyeHeight - movement.EyeDrop, p.z);
    }

    // The view turned onto a point, then off it by an offset (degrees: yaw, pitch; pitch positive looks down).
    void Look(Vector3 point, Vector2 offset)
    {
        Vector2 a = AimAssist.Angles(Eye(), point);
        view.LookTo(a.x + offset.x, a.y + offset.y);
        view.Aim.Reset();
    }

    float AngleTo(Vector3 point)
    {
        Vector2 now = new Vector2(Get<float>(view, "yaw"), Get<float>(view, "pitch"));
        Vector3 forward = Quaternion.Euler(now.y, now.x, 0f) * Vector3.forward;
        return Vector3.Angle(forward, point - Eye());
    }

    void PutAce(Vector3 at, float yaw)
    {
        var cc = movement.GetComponent<CharacterController>();
        at.y = movement.transform.position.y;
        bool was = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;
        movement.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        if (cc != null) cc.enabled = was;
        view.LookTo(yaw, 10f);
    }

    IEnumerator AfterBlend()
    {
        yield return Frames(3);
        CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
        yield return Await(() => brain == null || !brain.IsBlending, 4f);
        yield return Frames(3);
    }

    static bool On(Camera cam, Transform t)
    {
        Vector3 s = cam.WorldToScreenPoint(Centre(t));
        return s.z > 0f && s.x > 0f && s.y > 0f && s.x < Screen.width && s.y < Screen.height;
    }

    static Vector3 Centre(Transform t)
    {
        var c = t.GetComponentInChildren<Collider>();
        if (c != null && c.enabled) return c.bounds.center;
        var r = t.GetComponentInChildren<Renderer>();
        return r != null ? r.bounds.center : t.position;
    }

    static Vector3 Middle(Interactable it) => Centre(it.transform);

    static string Name(Interactable it) => it == null ? "nothing" : it.name;

    static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, Any).GetValue(target);
}
