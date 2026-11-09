using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#if UNITY_EDITOR
using UnityEditor;
#endif

// ---------------------------------------------------------------------------
// BENCH 6 - THE WORDS ON THE BENCH SCREEN: A PLAY CHECK (checklist v2, 14 Oct 2026; /root/cafe/specs/uiux-checklist-v2.md
// §6 B; the Producer's feel target T7)
//
// His playtest 5: "the checklist is terrible"; the First Hour counted about 120 words on the first repair's screen; his
// decision 7: "Under 25 words on the bench screen". This counts what the player sees, as he would: every TextMesh Pro text
// that is on, on a screen canvas that is on, its CanvasGroups and its own colour at least half opaque, and on the screen;
// rich text stripped, words counted as WordBudget counts them; the tab's initial (an icon) left out. With the keyboard's
// words and then the pad's (the input flag set for the measure, as the Day 1 guide lab does):
//
//   S1 THE FIRST REPAIR: a fresh Day 1, Grace's own visit (she comes in, Ace takes her camera, picks it up from the intake
//      tray: the tray doesn't offer it back on the carry step, sets it on the bench, works on it), the cloth not taken:
//      at most 25 words (T7), the one outline on the cloth in its stand; the cursor moved onto the lens when the Game view has
//      the mouse (otherwise the hover is counted as its one word, and the report says so);
//   S2 STEADY: the pocket watch's seized movement (a lab device; Grace stands in as its owner for the card's line), its back
//      up, the first repair's card off: at most 24 (the aim is 15); again at last orders;
//   S3 HIDDEN: the phone face up (its screws are on its back): "[R] Flip it over", the whole device wearing the outline; then
//      Grace's camera's swap (fault 1): whatever lies out of sight, nothing dashed and no "Underneath" words (8 Nov 2026);
//   S4 FINISHED: the camera's clean done ("Fixed!" up, the card folded to its check alone since 8 Nov 2026, the box "[E] Pick it
//      up", said once): at most 24;
//   S5 HELD: Tab held (with Unity in front): the full controls card, every control, no budget; the press draws no ring;
//   S6 AN ALERT: Grace frustrated while Ace works: the bench's impatience card alone at most 12, in the stage's zone U6.
//
// 2 NOV 2026 (his decision D5; N037, N086 "What's left? ... What is the help button? ... Why did it just move?"): the help key
// has ONE NAME, "Help", on the corner pill, the first repair's box and the held card (S1, S5).
//
// 8 NOV 2026 (Round 6, his call 4: outline only, nothing drawn on parts, "no words"): no target is drawn dashed and the words
// "Underneath: flip it" are gone (S3b reads the screen's own words for them); the one outline is on the cloth in its stand
// (S1), on the whole phone at the flip (S3a), on nothing at "Fixed!" (S4); a Help press brings no ring (S5).
//
// In each state, at every quarter turn and turned over (as Bench 5 does): no text or card over the device's projected box,
// the mat's compartments (BenchStage's cups, pads, wells and scrap slots) or the tools in their stand; the cards in their
// zones (BenchStageContract: the job card in U3, the controls and the hint in U5, the tabs in U1, the alert in U6); no
// text under the cursor's point; nothing smaller than 16 px at 1080p. Every element is listed with its words and its rect.
//
// Run it twice: with the Game view at 1920 x 1080, then at 2560 x 1600 (his Mac's 16:10). Fixit Fidget › Bench › Bench 6 -
// Words on the bench screen (lab, a check). Photos and report.txt go to Logs/BenchWords/check-<time>/. Nothing is saved in
// the scene; the lab's own save only. Its timings are generous (guesses until the Mac runs them).
//
// 19 OCT 2026 (playtest 7). The pad's words are measured with a virtual pad plugged in: the lab used to flip PadInput's flag
// alone, and with no pad connected the game put it straight back (PadInput.Track), so S1's "pad" photo showed the mouse's
// words. Buttons are icons now (sprite tags, builder T's contract), so a key is looked for in a card's rich text with the
// same helper the card uses (ControlHints), never as a bracketed word; the plain word count leaves icons out, as a reader
// does. And the bench's own cards are checked for her ("it's just so tiny"): nothing on them under 22 px, the verb 28.
// ---------------------------------------------------------------------------
public sealed class BenchWordsCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.BenchWordsCheck";

    protected override string Title => "Bench 6 - words on the bench screen";
    protected override string Tag => "[Bench words lab]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Bench words lab] Asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Bench words lab (this Play session only)");
        go.AddComponent<BenchWordsCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "BenchWords",
            $"check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    const string Phone = "Assets/AssetsPrefabs/PhoneRepair.prefab";
    const string Watch = "Assets/AssetsPrefabs/PocketWatch.prefab";
    const string Camera_ = "Assets/GraceShowcase/GraceReunionCamera.prefab";
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    PlayerCarry carry;
    ItemInspector inspector;
    ConversationController conversation;
    CustomerSpawner spawner;
    DayOneGuideUI guide;
    StationInteractable bench;
    CustomerBrain grace;
    bool spawnerWas = true, spawnerTouched;
    MethodInfo setPad;
    bool padWas;
    readonly List<GameObject> made = new List<GameObject>();
    readonly StringBuilder totals = new StringBuilder();
    static readonly Color JobColour = new Color(.95f, .55f, .2f, 1f);

    struct Shown
    {
        public string text, path;
        public int words;
        public Rect rect;
        public float size;
        public bool overDevice;   // drawn over the device by design (the hover at the cursor, "Fixed!")
        public bool hover;        // the hover card at the cursor
    }

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.Day == 1 && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver
                                 && Camera.main != null, 30f, "the lab opened on a fresh Day 1");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        carry = movement != null ? movement.GetComponent<PlayerCarry>() : null;
        inspector = movement != null ? movement.GetComponent<ItemInspector>() : null;
        conversation = movement != null ? movement.GetComponent<ConversationController>() : null;
        spawner = FindAnyObjectByType<CustomerSpawner>();
        guide = FindAnyObjectByType<DayOneGuideUI>();
        bench = StationInteractable.All.FirstOrDefault(s => s != null && s.IsWorkSurface && s.StandPoint != null);
        Check(interactor != null && view != null && carry != null && inspector != null && conversation != null && bench != null,
            "Ace, his hands, his bench and the bench station are in the scene");
        if (interactor == null || view == null || carry == null || inspector == null || conversation == null || bench == null) yield break;
        Check(BenchStage.Instance != null, "the bench's stage is in the scene (its compartments are checked against the words)");
        setPad = typeof(PadInput).GetProperty("UsingPad", BindingFlags.Static | BindingFlags.Public)?.GetSetMethod(true);
        padWas = PadInput.UsingPad;
        if (view.FirstPersonSelected) { view.SetFirstPerson(false); yield return Seconds(1.5f); }
        Note($"the Game view is {Screen.width} x {Screen.height} ({(Mathf.Abs(Screen.width / (float)Screen.height - 1.6f) < .02f ? "16:10, his Mac's" : "16:9 or other")}); " +
             $"Unity in front: {(Application.isFocused ? "yes" : "no: the cursor and the held key are left out")}");

        yield return FirstRepair();

        // The rest on lab devices, the café quiet (as Bench 5 does).
        if (spawner != null) { spawnerWas = spawner.enabled; spawner.enabled = false; spawnerTouched = true; }
        yield return Steady();
        yield return Hidden();
        yield return Finished();
        yield return Held();
        yield return Alert();

        report.AppendLine();
        report.AppendLine("Totals, state by state:");
        report.Append(totals);
    }

    // ------------------------------------------------------------------ S1: the first repair, Grace's own visit

    IEnumerator FirstRepair()
    {
        Note("---------- S1: the first repair ----------");
        JobBase camera = null;
        yield return Await(() => (grace = FindRegular(GraceCameraEpisode.ProfileId)) != null, 90f);
        if (grace != null) yield return Await(() => grace == null || grace.CanHearIntake, 180f);
        if (grace != null && grace.CanHearIntake)
        {
            Transform till = interactor.CounterStation != null ? interactor.CounterStation.StandPoint : null;
            if (till != null) PutAce(till.position, till.eulerAngles.y);
            conversation.Begin(grace);
            yield return Frames(2);
            conversation.Advance();
            yield return Await(() => conversation.RepliesShowing, 10f);
            int take = conversation.RepliesShowing ? conversation.Replies.ToList().FindIndex(r => r.Kind == ReplyKind.Accept) : -1;
            if (take >= 0)
            {
                conversation.ChooseReply(take);
                for (int i = 0; i < 8 && conversation.InConversation; i++) { conversation.Advance(); yield return Seconds(.4f); }
                yield return Await(() => !conversation.InConversation && grace != null && grace.ActiveJob != null, 12f);
                camera = grace != null ? grace.ActiveJob : null;
            }
        }
        if (camera != null)
        {
            // Picked up at the till: on Day 1's carry step the tray doesn't offer it back (§5.7, the First Hour's #4).
            ItemInteractable item = camera.GetComponentInChildren<ItemInteractable>();
            if (item != null) item.Interact(interactor);
            yield return Await(() => carry.Contains(camera), 3f);
            yield return Seconds(.6f);   // the guide reads the café every 0.15 s
            string prompt = interactor.CurrentPrompt ?? "";
            Check(carry.Contains(camera) && !prompt.Contains(DropInteractable.IntakeTrayWords) && !prompt.Contains(DropInteractable.PutBackWords),
                $"picked up at the till on Day 1's carry step, E doesn't offer to put it back (the line: \"{(prompt.Length > 0 ? prompt : "nothing")}\")");
            PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
            yield return Seconds(.6f);
            bench.Interact(interactor);
            yield return Await(() => StationInteractable.BenchHolds(camera), 3f);
        }
        else
        {
            Note("Grace's visit didn't come round within the check's time: a lab camera with no owner stands in (the card's line has no name: one word fewer than his)");
            camera = Make(Camera_, 0, out _);
            if (camera != null)
            {
                carry.TryPickUp(camera);
                PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
                yield return Seconds(.8f);
                bench.Interact(interactor);
                yield return Seconds(.6f);
            }
        }
        if (camera == null) { Check(false, "S1: a camera to work on"); yield break; }
        if (!inspector.BeginInspection(camera)) { Check(false, "S1: the close-up opens on the camera"); yield break; }
        yield return AfterBlend();
        yield return Seconds(1.2f);   // the card slides in (0.25 s), the corners go quiet (0.2 s), the tabs become chips
        Check(BenchCards.FirstRepairNow, "S1: it is the first repair (Day 1, nothing handed back yet)");
        Check(guide == null || !guide.CardShowing, "S1: no Day 1 card at the bench (the bench's card and the glow are the guide)");
        // 8 Nov 2026 (Round 6, his call 4): the cloth wears the one outline in its stand, and nothing else is drawn (no beacon).
        Check(BenchGlow.GlowingTool != null && BenchGlow.GlowingTool.tool == ToolType.Cloth && BenchGlow.Count == 1 && !RingUp(),
            $"S1: the cloth wears the outline in its stand, and nothing else is drawn (outlined: {(BenchGlow.GlowingTool != null ? BenchGlow.GlowingTool.displayName : BenchGlow.DeviceGlowing ? "the camera" : "nothing")}; ring graphics: {(RingUp() ? "UP" : "none")}; the card's icon \"{BenchCards.CurrentIcon}\", verb \"{BenchCards.CurrentVerb}\")");
        bool hovered = HoverOnLens(camera);
        yield return Frames(6);
        string mouseCard = "";
        foreach (bool pad in new[] { false, true })
        {
            SetPad(pad);
            yield return Seconds(.4f);
            string input = pad ? "pad" : "mouse";
            Check(BenchCards.ControlsShowing && !BenchCards.ControlsHeld, $"S1, {input}: the first repair's controls card is up: \"{BenchCards.Plain(BenchCards.ControlsText)}\"");
            // 19 Oct: the card follows the device in hand (the pad's card names its stick and its use button, the mouse's a
            // drag), with the keys as icons, never bracketed words.
            string rich = BenchCards.ControlsText ?? "";
            if (pad)
                Check(PadInput.UsingPad && rich != mouseCard && rich.Contains(ControlHints.BenchHandStick) && rich.Contains(PadInput.Label(PadButton.South)),
                    $"S1, pad: the controls card follows the pad (the game sees it in hand: {PadInput.UsingPad}; the stick {(rich.Contains(ControlHints.BenchHandStick) ? "named" : "MISSING")}, " +
                    $"the use button {(rich.Contains(PadInput.Label(PadButton.South)) ? "named" : "MISSING")}; differs from the mouse's: {rich != mouseCard})");
            else
            {
                mouseCard = rich;
                Check(rich.Contains(ControlHints.Use) && rich.Contains(ControlHints.Cancel) && rich.Contains(ControlHints.BenchHelp),
                    "S1, mouse: the controls card carries the mouse's use, step-back and help keys through ControlHints");
            }
            Check(!rich.Contains("[") && !rich.Contains("]"), $"S1, {input}: no bracket round a key (icons need none)");
            // 2 Nov 2026: one name for the help key, on the box and on the held card alike (it was "What's left" there, "Help" on the pill).
            string plainBox = BenchCards.Plain(rich), plainHeld = BenchCards.Plain(BenchCards.HeldControlsText ?? "");
            Check(plainBox.Contains(BenchCards.HelpName) && !plainBox.Contains("What's left") && plainHeld.Contains(BenchCards.HelpName) && !plainHeld.Contains("What's left")
                  && BenchCards.Plain(BenchCards.HintWords()).Trim() == BenchCards.HelpName,
                $"S1, {input}: the help key is called \"{BenchCards.HelpName}\" everywhere (the box: \"{plainBox}\"; the held card ends \"...{plainHeld.Substring(Mathf.Max(0, plainHeld.Length - 24))}\")");
            Measure($"S1 first repair, {input}", WordBudget.BenchFirstRepair, camera, !hovered);
            yield return Photo($"S1-first-repair-{input}");
        }
        SetPad(false);
        yield return Overlaps("S1", camera);
        inspector.CancelInspection();
        yield return AfterBlend();
    }

    // Moves the mouse onto the camera's lens (or the device's middle) with Unity in front; false when it can't.
    bool HoverOnLens(JobBase job)
    {
        if (!Application.isFocused || Mouse.current == null || Camera.main == null) return false;
        GrimeSpot spot = job.GetComponentsInChildren<GrimeSpot>().FirstOrDefault(s => !s.IsClean && s.Tool == ToolType.Cloth);
        Vector3 at = spot != null ? BenchInteractable.BoundsCentre(spot.transform) : DeviceBounds.Centre(job.gameObject);
        Vector3 p = Camera.main.WorldToScreenPoint(at);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(p.x, p.y) });
        return true;
    }

    // ------------------------------------------------------------------ S2: steady play

    IEnumerator Steady()
    {
        Note("---------- S2: steady play (the watch's seized movement, its back up) ----------");
        BenchCards.LabControls = false;
        JobBase watch = Make(Watch, -1, out string fault, "Seized");
        if (watch == null) yield break;
        if (grace != null) watch.SetOwner(grace);   // a name for the card's line, as a customer's device has
        yield return OpenOnBench(watch);
        if (!inspector.IsHoldingItem) yield break;
        if (inspector.FaceUp > 0f && BenchCards.CurrentStep != null && BenchCards.CurrentStep.under)
        {
            inspector.FlipOver();
            yield return Await(() => !inspector.Flipping, 2f);
            yield return Seconds(.4f);
        }
        Note($"the watch's fault: \"{fault}\"; the card: \"{BenchCards.JobLine}\" / \"{BenchCards.CurrentVerb}\"");
        Check(BenchCards.HintShowing && !BenchCards.ControlsShowing, $"S2: steady play shows the one hint, \"{BenchCards.Plain(BenchCards.HintText)}\"");
        bool hovered = HoverOnScrew(watch);
        yield return Frames(6);
        foreach (bool pad in new[] { false, true })
        {
            SetPad(pad);
            yield return Seconds(.4f);
            int n = Measure($"S2 steady, {(pad ? "pad" : "mouse")}", WordBudget.BenchSteady, watch, !hovered);
            if (n > WordBudget.BenchSteadyAim) Note($"S2 steady: {n} words, over the aim of {WordBudget.BenchSteadyAim}");
        }
        SetPad(false);
        yield return Photo("S2-steady");
        yield return Overlaps("S2", watch);

        // Again at last orders (the sign's two words), then the clock put back where it was (the day mustn't end mid-lab).
        DayClock clock = DayClock.Instance;
        MethodInfo setRemaining = typeof(DayClock).GetProperty("TimeRemaining", BindingFlags.Instance | BindingFlags.Public)?.GetSetMethod(true);
        float length = (float)(typeof(DayClock).GetField("dayLengthSeconds", Any)?.GetValue(clock) ?? 0f);
        if (clock != null && setRemaining != null && length > 0f)
        {
            float before = clock.TimeRemaining;
            // NormalizedDay = 1 - TimeRemaining / length; the hour runs from opening to closing; last orders is the last hour.
            float n = Mathf.InverseLerp(clock.OpeningHour, clock.ClosingHour, clock.ClosingHour - .7f);
            setRemaining.Invoke(clock, new object[] { (1f - n) * length });
            yield return Seconds(1.2f);
            Check(HudCorners.Instance == null || HudCorners.Instance.LastOrders, "S2: the clock moved on to last orders");
            Measure("S2 steady at last orders, mouse", WordBudget.BenchSteady, watch, !hovered);
            yield return Photo("S2b-steady-last-orders");
            setRemaining.Invoke(clock, new object[] { before });
            yield return Seconds(.6f);
        }
        else Note("S2: the clock couldn't be moved to last orders here: that measure is left out");
        yield return Close(watch);
    }

    bool HoverOnScrew(JobBase job)
    {
        if (!Application.isFocused || Mouse.current == null || Camera.main == null) return false;
        RepairChecklist.Step step = BenchCards.CurrentStep;
        Component target = step != null && step.targets != null ? step.targets.FirstOrDefault(t => t != null) : null;
        Vector3 at = target != null ? BenchInteractable.BoundsCentre(target.transform) : DeviceBounds.Centre(job.gameObject);
        Vector3 p = Camera.main.WorldToScreenPoint(at);
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = new Vector2(p.x, p.y) });
        return true;
    }

    // ------------------------------------------------------------------ S3: hidden work

    IEnumerator Hidden()
    {
        Note("---------- S3: hidden work ----------");
        BenchCards.LabControls = false;
        JobBase phone = Make(Phone, 0, out string fault);
        if (phone != null)
        {
            yield return OpenOnBench(phone);
            if (inspector.IsHoldingItem)
            {
                yield return Seconds(.5f);
                RepairChecklist.Step step = BenchCards.CurrentStep;
                Check(step != null && step.under && BenchCards.CurrentVerb.Contains("Flip it over"),
                    $"S3a: the phone face up, its screws on its back: the card says \"{BenchCards.CurrentVerb}\" (\"{fault}\")");
                Check(BenchGlow.DeviceGlowing && BenchGlow.Count == 1, "S3a: the whole device wears the one outline (the work is on the face turned down)");
                Measure("S3a the phone face up, mouse", WordBudget.BenchSteady, phone, true);
                yield return Photo("S3a-flip-it-over");
                yield return Overlaps("S3a", phone);
                yield return Close(phone);
            }
        }

        // Grace's swap (fault 1 once the camera has two faults): until 7 Nov anything the step wanted out of sight was drawn
        // dashed; since 8 Nov nothing is (his call 4).
        JobBase camera = Make(Camera_, 1, out string swap);
        if (camera == null) yield break;
        if (grace != null) camera.SetOwner(grace);
        yield return OpenOnBench(camera);
        if (!inspector.IsHoldingItem) yield break;
        yield return Seconds(.6f);
        RepairChecklist.Step now = BenchCards.CurrentStep;
        int hidden = 0, underneath = 0;
        Vector3 middle = DeviceBounds.Centre(camera.gameObject);
        if (now != null && now.targets != null)
            foreach (Component t in now.targets)
            {
                if (t == null || inspector.IsSeen(t.transform)) continue;
                hidden++;
                // 2 Nov 2026: underneath is past the device's middle, away from the camera (the old glow's own rule).
                Vector3 at = DeviceBounds.TryGet(t.gameObject, out Bounds tb) ? tb.center : BenchInteractable.BoundsCentre(t.transform);
                if (Camera.main != null && Vector3.Dot(at - middle, Camera.main.transform.forward) > .004f) underneath++;
            }
        Note($"S3b: \"{swap}\", the step \"{BenchCards.CurrentVerb}\", {(now != null && now.targets != null ? now.targets.Count : 0)} targets, {hidden} out of sight, {underneath} underneath");
        // 8 Nov 2026 (Round 6, his call 4: no dashed "underneath" rings, no words; 2 Nov's N132-N133 "these dotted lines" before
        // it): whatever lies out of sight, nothing is drawn dashed and no "Underneath" words are up. The screen's own words are
        // read for them (Count: what the player sees), and no ring graphic may be up.
        bool underneathWords = Count().Any(s => s.text.IndexOf("Underneath", StringComparison.OrdinalIgnoreCase) >= 0);
        Check(!underneathWords && !RingUp() && BenchGlow.Count <= 1,
            $"S3b: whatever lies out of sight ({hidden} out of sight, {underneath} underneath), nothing is dashed and no \"Underneath\" words (the words: {(underneathWords ? "UP" : "none")}; ring graphics: {(RingUp() ? "UP" : "none")}; outlined: {BenchGlow.Count})");
        Measure("S3b Grace's swap, mouse", WordBudget.BenchSteady, camera, true);
        yield return Photo("S3b-swap");
        yield return Close(camera);
    }

    // ------------------------------------------------------------------ S4: finished

    IEnumerator Finished()
    {
        Note("---------- S4: finished ----------");
        BenchCards.LabControls = false;
        JobBase camera = Make(Camera_, 0, out string fault);
        if (camera == null) yield break;
        if (grace != null) camera.SetOwner(grace);
        yield return OpenOnBench(camera);
        if (!inspector.IsHoldingItem) yield break;
        yield return Seconds(.5f);
        // The labs' hand: each spot cleaned at once (GrimeSpot's whole-spot scrub), and (call 3, 8 Nov 2026: "Perfect needs it off")
        // the dust coat too, so the card's row folds into its check: with the coat on, the row stays open to show its dust row (run 3).
        DeviceGrime.WipeAll(camera);
        foreach (GrimeSpot spot in camera.GetComponentsInChildren<GrimeSpot>()) if (spot != null && !spot.IsClean) spot.Scrub(1000f);
        yield return Await(() => camera.IsFinished, 6f);
        if (!camera.IsFinished)
        {
            Note($"S4: the clean (\"{fault}\") didn't finish the camera by its spots alone (its shutter is in this fault until the camera has two): \"Fixed!\" isn't measured");
            yield return Close(camera);
            yield break;
        }
        yield return Seconds(1.2f);   // the checks hold 0.6 s, then the row folds
        // 9 Nov 2026 (runs 4 and 5: "Good" stamped and the row open after the lab's WipeAll): the coat's state, said, and the dust given
        // 2 s to be judged off (the lab's whole-coat hand is over before the coat is built; DeviceGrime.WipeAll remembers it).
        yield return Await(() => !DeviceGrime.HoldsPerfectBack(camera), 2f);
        DeviceGrime coat = DeviceGrime.Of(camera);
        Note($"S4: the camera graded {camera.Grade} ({camera.FaultGrade} by its faults); its coat: {(coat == null ? "none" : coat.Gone ? "gone" : $"built {coat.Built}, {coat.ShownDustLeft:P0} of what it shows left over {coat.ShownPoints} point(s), holds Perfect back {coat.HoldsPerfect}")}");
        // 1 Nov 2026: the controls box says what the key does while the job is done (it shrank to "Help": he left a finished camera
        // on the bench). 8 Nov 2026 (Round 6 fix C3; the director's review of run 2, §7 item 7: '"Pick it up" on the card and on the
        // box (bench3/14, dirt/08, 09)'; "nothing said twice on one screen"): the box says it once, and the card's row folds into its
        // check alone (it read "Pick it up for Grace", its key an icon, over the box's "Pick it up").
        Check(BenchCards.FinishedShowing && BenchCards.FinishedRich.Length == 0 && !BenchCards.ChecklistText.Contains(BenchCards.FinishedVerb),
            $"S4: the card folds into its check alone, no words beside it: \"{BenchCards.FinishedRich}\"");
        Check(BenchCards.ControlsShowing && BenchCards.ControlsText.Contains(ControlHints.TakeFromBench) && BenchCards.Plain(BenchCards.ControlsText).Contains(BenchCards.FinishedVerb),
            $"S4: the controls box says what the pick-up key does, the one place it's said: \"{BenchCards.Plain(BenchCards.ControlsText)}\"");
        Check(BenchGlow.Count == 0, $"S4: nothing glows at \"Fixed!\" ({BenchGlow.Count})");
        Measure("S4 finished, mouse", WordBudget.BenchSteady, camera, true);
        yield return Photo("S4-finished");
        yield return Overlaps("S4", camera);
        yield return Close(camera);
    }

    // ------------------------------------------------------------------ S5: help held

    IEnumerator Held()
    {
        Note("---------- S5: Tab held ----------");
        if (!Application.isFocused || Keyboard.current == null)
        {
            Note("S5: Unity is in the background (a key held from here doesn't arrive): left out");
            yield break;
        }
        BenchCards.LabControls = false;
        JobBase watch = Make(Watch, 0, out _);
        if (watch == null) yield break;
        yield return OpenOnBench(watch);
        if (!inspector.IsHoldingItem) yield break;
        yield return Seconds(.5f);
        SetPad(false);
        int flashesBefore = BenchWork.Flashes, outlinedBefore = BenchGlow.Count;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Tab));
        yield return Frames(2);
        Check(BenchWork.Flashes > flashesBefore, "S5: the press shows what's left at once (before the hold)");
        // 8 Nov 2026 (Round 6, his call 4): the press draws nothing of the bench's (until 7 Nov a flash of rings and outlines and
        // a pulse of the step's mark): no ring comes, and the one outline stays as it was.
        Check(!RingUp() && BenchGlow.Count == outlinedBefore, $"S5: ...and draws no ring; the outline stays as it was ({outlinedBefore} outlined before, {BenchGlow.Count} with it)");
        yield return Seconds(.6f);
        Check(BenchCards.ControlsHeld, $"S5: held 0.35 s, the full controls card: \"{BenchCards.Plain(BenchCards.ControlsText)}\"");
        Measure("S5 help held (no budget)", int.MaxValue, watch, true);
        yield return Photo("S5-help-held");
        OverlapCheck("S5", watch, false);
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        yield return Seconds(.3f);
        Check(!BenchCards.ControlsHeld && BenchCards.HintShowing, "S5: let go, the card goes and the hint is back");
        yield return Close(watch);
    }

    // ------------------------------------------------------------------ S6: an alert

    IEnumerator Alert()
    {
        Note("---------- S6: an alert at the bench ----------");
        FieldInfo left = typeof(CustomerBrain).GetField("patienceLeft", Any);
        if (guide == null || grace == null || left == null || left.FieldType != typeof(float) || !grace.ShowsPatience || DayOneGuideUI.ReassuredOnce)
        {
            Note("S6: no one waiting whose patience the lab can set (or the impatience card has done its job this session): left out");
            yield break;
        }
        BenchCards.LabControls = false;
        JobBase watch = Make(Watch, 0, out _);
        if (watch == null) yield break;
        yield return OpenOnBench(watch);
        if (!inspector.IsHoldingItem) yield break;
        float was = (float)left.GetValue(grace);
        float max = grace.PatienceFraction > .001f ? was / grace.PatienceFraction : 0f;
        if (max > 0f) left.SetValue(grace, max * .2f);
        yield return Await(() => guide.ImpatienceShowing, 4f);
        if (guide.ImpatienceShowing)
        {
            string raw = guide.CardText ?? "", text = BenchCards.Plain(raw);
            int words = WordBudget.Words(text);
            Check(words <= WordBudget.BenchAlert && raw.Contains(ControlHints.Cancel) && text.Contains("Step back") && guide.CardAtBench,
                $"S6: the bench's impatience card alone, its step-back key through ControlHints: \"{text}\" ({WordBudget.Report(text, WordBudget.BenchAlert)})");
            InZone(guide.CardOnScreen, BenchStageContract.Zone.U6, "S6: the impatience card");
            yield return Photo("S6-impatient-at-the-bench");
        }
        else Note("S6: the impatience card didn't show (it shows once a day)");
        if (grace != null) left.SetValue(grace, was);
        yield return Close(watch);
    }

    // ------------------------------------------------------------------ counting

    // Every word on the screen now, as Bench 6's rule counts it. Also checks the smallest text and the cursor's point.
    int Measure(string state, int budget, JobBase job, bool hoverAssumed)
    {
        List<Shown> shown = Count();
        int total = shown.Sum(s => s.words);
        bool hoverSeen = shown.Any(s => s.hover);
        int assumed = hoverAssumed && !hoverSeen ? 1 : 0;
        foreach (Shown s in shown)
            Note($"  {state}: {s.words,2} \"{Short(s.text)}\" at {Px(s.rect)}, {s.size:0} px ({s.path})");
        if (budget < int.MaxValue)
            Check(total + assumed <= budget, $"{state}: {total + assumed} words on the bench screen (the rule is {budget})" +
                                             (assumed > 0 ? "; the hover counted as its one word (the cursor wasn't moved)" : ""));
        List<Shown> small = shown.Where(s => s.size < 15.5f).ToList();
        Check(small.Count == 0, $"{state}: every text is at least 16 px at 1080p" +
                                (small.Count > 0 ? " (smaller: " + string.Join("; ", small.Select(s => $"\"{Short(s.text)}\" {s.size:0} px")) + ")" : ""));
        // 19 Oct (her "it's just so tiny"): the bench's own cards (the job card, the controls card, the hint) at 22 px or more,
        // and the verb under the current icon at 28, bold.
        List<Shown> bench = shown.Where(s => s.path.Contains("Bench cards")).ToList();
        List<Shown> smallBench = bench.Where(s => s.size < 21.5f).ToList();
        Check(smallBench.Count == 0, $"{state}: the bench's cards read at 22 px or more ({bench.Count} texts)" +
                                     (smallBench.Count > 0 ? " (smaller: " + string.Join("; ", smallBench.Select(s => $"\"{Short(s.text)}\" {s.size:0} px")) + ")" : ""));
        Shown verb = bench.FirstOrDefault(s => s.path.EndsWith("The verb"));
        if (!string.IsNullOrEmpty(verb.path))
            Check(verb.size >= 27.5f, $"{state}: the verb under the current icon is 28 px (\"{Short(verb.text)}\" at {verb.size:0} px)");
        Vector2 cursor = GamePointer.Position;
        List<Shown> under = shown.Where(s => s.rect.Contains(cursor)).ToList();
        Check(under.Count == 0, $"{state}: no words under the cursor's point ({cursor.x:0}, {cursor.y:0})" +
                                (under.Count > 0 ? ": " + string.Join("; ", under.Select(s => $"\"{Short(s.text)}\"")) : ""));
        totals.AppendLine($"  {state}: {total + assumed} words{(budget < int.MaxValue ? $" (rule {budget})" : "")}{(assumed > 0 ? ", hover assumed" : "")}");
        return total + assumed;
    }

    List<Shown> Count()
    {
        var list = new List<Shown>();
        foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            if (text == null || !text.isActiveAndEnabled) continue;
            Canvas canvas = text.canvas;
            if (canvas == null || !canvas.isActiveAndEnabled) continue;
            Canvas root = canvas.rootCanvas;
            if (root == null || root.renderMode == RenderMode.WorldSpace || !root.enabled) continue;
            if (text.color.a < .5f || GroupAlpha(text.transform) < .5f) continue;
            if (text.name == "Customer initial") continue;   // the tab's initial: an icon
            string plain = BenchCards.Plain(text.text).Replace(" / ", " ");
            int words = WordBudget.Words(plain);
            if (words == 0) continue;
            Rect rect = TextRect(text, root);
            if (rect.xMax < 0f || rect.yMax < 0f || rect.xMin > Screen.width || rect.yMin > Screen.height || rect.width <= 0f) continue;
            float scale = root.transform.lossyScale.y > 0f ? text.rectTransform.lossyScale.y / root.transform.lossyScale.y : 1f;
            list.Add(new Shown
            {
                text = plain, words = words, rect = rect, size = text.fontSize * scale, path = PathOf(text.transform),
                hover = text.GetComponentInParent<HoverTooltipUI>() != null,
                overDevice = text.GetComponentInParent<HoverTooltipUI>() != null || text.GetComponentInParent<Juice>() != null,
            });
        }
        return list;
    }

    // A ring graphic up anywhere (8 Nov 2026: the old glow's, the guide mark's and the waiting marks' rings were all BenchRings;
    // none is drawn at the bench now, his call 4).
    static bool RingUp() =>
        FindObjectsByType<BenchRing>(FindObjectsSortMode.None).Any(r => r != null && r.isActiveAndEnabled && r.color.a > .05f);

    static float GroupAlpha(Transform t)
    {
        float alpha = 1f;
        for (Transform p = t; p != null; p = p.parent)
        {
            CanvasGroup g = p.GetComponent<CanvasGroup>();
            if (g == null || !g.enabled) continue;
            alpha *= g.alpha;
            if (g.ignoreParentGroups) break;
        }
        return alpha;
    }

    // The text's own drawn words on the screen (its text bounds, not its box), in pixels from the bottom left.
    static Rect TextRect(TMP_Text text, Canvas root)
    {
        Bounds b = text.textBounds;
        RectTransform r = text.rectTransform;
        Vector3 a = r.TransformPoint(b.min), c = r.TransformPoint(b.max);
        if (b.size.sqrMagnitude < 1e-6f)
        {
            var corners = new Vector3[4];
            r.GetWorldCorners(corners);
            a = corners[0];
            c = corners[2];
        }
        if (root.renderMode == RenderMode.ScreenSpaceCamera && root.worldCamera != null)
        {
            a = RectTransformUtility.WorldToScreenPoint(root.worldCamera, a);
            c = RectTransformUtility.WorldToScreenPoint(root.worldCamera, c);
        }
        return Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
    }

    // ------------------------------------------------------------------ what the words may not cover

    IEnumerator Overlaps(string state, JobBase job)
    {
        foreach (float turn in new[] { 0f, 90f, 180f, -90f })
        {
            inspector.LayDown(turn);
            yield return Frames(4);
            OverlapCheck($"{state}, turned to {turn:0}°", job, true);
        }
        inspector.LayDown(0f);
        yield return Frames(2);
        if (inspector.FlipOver())
        {
            yield return Await(() => !inspector.Flipping, 2f);
            yield return Seconds(.3f);
            OverlapCheck($"{state}, turned over", job, true);
            inspector.FlipOver();
            yield return Await(() => !inspector.Flipping, 2f);
        }
        inspector.LayDown(0f);
        yield return Frames(3);
    }

    void OverlapCheck(string when, JobBase job, bool zones)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        var ui = new List<(string what, Rect rect)>();
        foreach (Shown s in Count()) if (!s.overDevice) ui.Add(("\"" + Short(s.text) + "\"", s.rect));
        if (BenchCards.Showing) ui.Add(("the job card", BenchCards.CardOnScreen));
        if (BenchCards.ControlsShowing) ui.Add(("the controls card", BenchCards.ControlsOnScreen));
        if (BenchCards.HintShowing) ui.Add(("the help hint", BenchCards.HintOnScreen));
        if (guide != null && guide.CardShowing) ui.Add(("the guide's card", guide.CardOnScreen));

        Rect device = DeviceBox(job, cam);
        var onDevice = ui.Where(u => u.rect.Overlaps(device)).Select(u => u.what).ToList();
        Check(onDevice.Count == 0, $"{when}: nothing over the device (it {Px(device)})" + (onDevice.Count > 0 ? ": " + string.Join(", ", onDevice) : ""));

        var covered = new List<string>();
        foreach ((string what, Vector3 at) in StagePoints())
        {
            Vector3 p = cam.WorldToScreenPoint(at);
            if (p.z <= 0f) continue;
            foreach (var u in ui)
                if (Grown(u.rect, 8f).Contains(new Vector2(p.x, p.y))) { covered.Add($"{what} under {u.what}"); break; }
        }
        foreach (ToolPickup tool in FindObjectsByType<ToolPickup>(FindObjectsSortMode.None))
        {
            if (tool == null || tool.InHand || !tool.isActiveAndEnabled || !DeviceBounds.TryGet(tool.gameObject, out Bounds b)) continue;
            Rect r = Project(b, cam);
            foreach (var u in ui)
                if (u.rect.Overlaps(r)) { covered.Add($"the {tool.displayName} under {u.what}"); break; }
        }
        Check(covered.Count == 0, $"{when}: the mat's compartments and the tools in their stand are clear of the words" +
                                  (covered.Count > 0 ? ": " + string.Join("; ", covered) : ""));
        if (!zones) return;
        if (BenchCards.Showing) InZone(BenchCards.CardOnScreen, BenchStageContract.Zone.U3, when + ": the job card");
        if (BenchCards.ControlsShowing && !BenchCards.ControlsHeld && !CafeLab.Active) InZone(BenchCards.ControlsOnScreen, BenchStageContract.Zone.U5, when + ": the controls card");
        if (BenchCards.HintShowing && !CafeLab.Active) InZone(BenchCards.HintOnScreen, BenchStageContract.Zone.U5, when + ": the help hint");
    }

    void InZone(Rect rect, BenchStageContract.Zone zone, string what)
    {
        Rect z = BenchStageContract.Rect(zone, Screen.width, Screen.height);
        bool inside = rect.xMin >= z.xMin - 2f && rect.xMax <= z.xMax + 2f && rect.yMin >= z.yMin - 2f && rect.yMax <= z.yMax + 2f;
        Check(inside, $"{what} lies in the stage's zone {zone} ({Px(rect)}; the zone {Px(z)})");
    }

    // The mat's compartments and the tool rest's seats (BenchStage, the stage contract's fields).
    static IEnumerable<(string, Vector3)> StagePoints()
    {
        BenchStage stage = BenchStage.Instance;
        if (stage == null) yield break;
        if (stage.cups != null) for (int i = 0; i < stage.cups.Length; i++) if (stage.cups[i] != null) yield return ($"cup {i + 1}", stage.cups[i].position);
        foreach ((string name, Transform t) in new[] { ("the small pad", stage.padSmall), ("the large pad", stage.padLarge), ("the small well", stage.wellSmall), ("the large well", stage.wellLarge) })
            if (t != null) yield return (name, t.position);
        if (stage.scrapSlots != null) for (int i = 0; i < stage.scrapSlots.Length; i++) if (stage.scrapSlots[i] != null) yield return ($"scrap slot {i + 1}", stage.scrapSlots[i].position);
        if (stage.toolSlots != null) for (int i = 0; i < stage.toolSlots.Length; i++) if (stage.toolSlots[i] != null) yield return ($"tool seat {i + 1}", stage.toolSlots[i].position);
    }

    static Rect DeviceBox(JobBase job, Camera cam) =>
        job != null && DeviceBounds.TryGet(job.gameObject, out Bounds b) ? Project(b, cam) : default;

    static Rect Project(Bounds b, Camera cam)
    {
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, (i / 2) % 2 == 0 ? b.min.y : b.max.y, i / 4 == 0 ? b.min.z : b.max.z);
            Vector3 p = cam.WorldToScreenPoint(corner);
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    static Rect Grown(Rect r, float by) => Rect.MinMaxRect(r.xMin - by, r.yMin - by, r.xMax + by, r.yMax + by);

    // ------------------------------------------------------------------ the lab's devices

    // A bench device as a customer's (its tag shown), with fault `index`, or the first fault whose label has `labelHas`.
    JobBase Make(string path, int index, out string faultLabel, string labelHas = null)
    {
        faultLabel = "";
        GameObject prefab = null;
#if UNITY_EDITOR
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
#endif
        if (prefab == null) { Check(false, "loads " + path); return null; }
        GameObject device = Instantiate(prefab, bench.StandPoint.position + Vector3.up * 1.2f, Quaternion.identity);
        made.Add(device);
        var definition = device.GetComponent<DeviceDefinition>();
        JobBase job = device.GetComponent<JobBase>();
        if (definition == null || job == null || definition.faults == null || definition.faults.Length == 0) { Check(false, path + " has a definition, a job and faults"); return null; }
        if (labelHas != null)
        {
            index = 0;
            for (int i = 0; i < definition.faults.Length; i++)
                if (definition.faults[i] != null && definition.faults[i].description.Contains(labelHas)) { index = i; break; }
        }
        if (index < 0 || index >= definition.faults.Length) { Note($"{Path.GetFileNameWithoutExtension(path)} has no fault {index}: its fault 0 instead"); index = 0; }
        DeviceFault fault = definition.GetFault(index);
        definition.ApplyFault(index);
        job.Configure(new Job
        {
            kind = JobKind.Repair, devicePrefab = prefab, deviceName = definition.displayName, faultIndex = index,
            faultType = fault.type, faultDescription = fault.description, payout = fault.payout, number = 1, color = JobColour
        });
        JobMarker marker = device.GetComponentInChildren<JobMarker>(true);
        if (marker != null) marker.Show(1, JobColour);
        faultLabel = fault.description;
        return job;
    }

    IEnumerator OpenOnBench(JobBase job)
    {
        carry.TryPickUp(job);
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Seconds(.8f);
        bench.Interact(interactor);
        yield return Seconds(.5f);
        if (!inspector.BeginInspection(job)) { Check(false, $"the close-up opens on the {job.name}"); yield break; }
        yield return AfterBlend();
        yield return Seconds(1f);
    }

    IEnumerator Close(JobBase job)
    {
        if (inspector.IsHoldingItem) inspector.CancelInspection();
        yield return AfterBlend();
        if (job != null)
        {
            foreach (DropSpot spot in FindObjectsByType<DropSpot>(FindObjectsSortMode.None)) spot.Release(job);
            made.Remove(job.gameObject);
            Destroy(job.gameObject);
        }
        BenchCards.LabControls = null;
        yield return Frames(3);
    }

    // ------------------------------------------------------------------ helpers

    // The pad in hand, or not: a virtual pad is plugged in first (with none connected PadInput.Track puts the flag back to the
    // mouse on the next frame: S1's pad photo of 15 Oct showed the mouse's words), then the flag is set.
    void SetPad(bool pad)
    {
        if (pad) PlugInPad("Bench words lab pad");
        setPad?.Invoke(null, new object[] { pad });
    }

    static CustomerBrain FindRegular(string id)
    {
        foreach (CustomerBrain brain in FindObjectsByType<CustomerBrain>(FindObjectsSortMode.None))
            if (brain != null && brain.Identity != null && brain.Identity.Profile != null && brain.Identity.Profile.PersistentId == id)
                return brain;
        return null;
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

    static string PathOf(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null && path.Length < 90; p = p.parent) path = p.name + "/" + path;
        return path;
    }

    static string Px(Rect r) => $"x {r.xMin:0}-{r.xMax:0}, y {r.yMin:0}-{r.yMax:0} px";

    protected override void Restore()
    {
        BenchCards.LabControls = null;
        setPad?.Invoke(null, new object[] { padWas });
        if (Application.isFocused && Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        if (inspector != null && inspector.IsHoldingItem) inspector.CancelInspection();
        if (conversation != null && conversation.InConversation) conversation.End();
        foreach (GameObject g in made)
            if (g != null)
            {
                JobBase j = g.GetComponent<JobBase>();
                if (j != null) foreach (DropSpot spot in FindObjectsByType<DropSpot>(FindObjectsSortMode.None)) spot.Release(j);
                Destroy(g);
            }
        if (spawnerTouched && spawner != null) spawner.enabled = spawnerWas;
    }
}
