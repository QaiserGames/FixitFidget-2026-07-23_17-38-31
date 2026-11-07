using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

// ---------------------------------------------------------------------------
// THE BENCH OPENS ITSELF: A PLAY CHECK (7 Nov 2026; his playtest of 6 Nov, M07: "just place the item down and start
// automatically working on it"; his pick N4 a; BenchOpensItself says how)
//
//   Fixit Fidget > Bench > Bench 12 - The bench opens itself (lab, a check)
//
// A fresh Day 1 in the lab (its own save; the autopilot off). Grace's visit through the game's own calls (as the Hands on lab
// takes it), so her camera is a customer's device: the kind a press works on, and so the kind the bench opens itself for (a
// lab's ownerless device never does: ItemInteractable.OnBench wants an owner). Then, with a virtual pad, the player's way:
//   1. FROM ABOVE: her camera taken off the tray, Ace at the bench, ✕ on "Set down": it lands on the mat and the close-up is up
//      on it with no second press, in the same frame (ItemInspector.DeviceLanded and CloseUpOpened, by itself), the camera
//      lands in the close-up (photo); it is not yet "a go at it" (JobBase.WorkedOn: a device merely set down is never offered
//      back unfixed);
//   2. ○ steps back at once (within two frames), the camera left on the mat, CloseUpClosed heard;
//   3. a press still works: ✕ on the camera lying there opens the close-up (not by itself), and that one is a go at it;
//   4. FROM FIRST PERSON: taken up again, the crosshair on the bench, ✕ "Set down": the close-up opens by itself the same way
//      (photo), and ○ steps back;
//   5. a FIXED device set down (the labs' hand finishes the clean): it lands, DeviceLanded is heard, and no close-up opens;
//   6. THE THRIFT FIND (Builder C's request, 7 Nov 2026: its shelf opens its own close-up when it lands): E on the shelf (its
//      own call) flies it to the bench's corner, and the one close-up that opens is the shelf's, as a press (CloseUpOpened, not
//      by itself; no DeviceLanded; the bench's watch opened nothing), still the one ten frames on (photo); ○ steps back. Then
//      the labs' hand carries it onto its corner (never done in play: the case the skip itself is for): no landing is heard
//      and nothing opens (photo). With no find on the shelf, or someone at the counter, the leg says why and doesn't run.
// Photos and report.txt: Logs/Bench/opens-itself-<time>/. Nothing is saved in the scene. Keep the Game view in front: a virtual
// pad's presses arrive only then (the check says so and gives up rather than pass on a press that never came).
// ---------------------------------------------------------------------------
public sealed class BenchOpensItselfCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.BenchOpensItselfCheck";

    protected override string Title => "Bench 12 - the bench opens itself when a device lands on the mat";
    protected override string Tag => "[Bench opens itself]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Bench opens itself] Asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Bench opens itself check (this Play session only)");
        go.AddComponent<BenchOpensItselfCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Bench",
            $"opens-itself-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly FieldInfo StateField = typeof(CustomerBrain).GetField("state", Any);
    // Her patience, as the Hands on lab reads it: topped up between the legs, so she never walks out on the check.
    static readonly FieldInfo PatienceField = typeof(CustomerBrain).GetField("patienceLeft", Any);
    static readonly FieldInfo ServiceField = typeof(CustomerBrain).GetField("serviceMax", Any);
    CustomerBrain grace;

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    PlayerCarry carry;
    ItemInspector inspector;
    CustomerSpawner spawner;
    StationInteractable bench;
    bool spawnerTouched, spawnerWas, viewTouched, firstPersonWas;
    JobBase findInHand;   // the find while the labs' hand carries it (leg 6), so Restore can set it back on its corner

    // What the bench's events said (ItemInspector: the hand-off G's floor disc listens to).
    int opens, closes, lands, openedAt = -1, landedAt = -1;
    JobBase openedOn, landedOn;
    bool openedByItself;

    protected override void OnEnable()
    {
        base.OnEnable();
        ItemInspector.CloseUpOpened += HeardOpen;
        ItemInspector.CloseUpClosed += HeardClose;
        ItemInspector.DeviceLanded += HeardLanding;
    }

    protected override void OnDisable()
    {
        ItemInspector.CloseUpOpened -= HeardOpen;
        ItemInspector.CloseUpClosed -= HeardClose;
        ItemInspector.DeviceLanded -= HeardLanding;
        base.OnDisable();
    }

    void HeardOpen(JobBase job, bool byItself) { opens++; openedOn = job; openedByItself = byItself; openedAt = Time.frameCount; }
    void HeardClose(JobBase job) => closes++;
    void HeardLanding(JobBase job) { lands++; landedOn = job; landedAt = Time.frameCount; }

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
        spawner = FindAnyObjectByType<CustomerSpawner>();
        Check(movement != null && interactor != null && view != null && carry != null && inspector != null, "Ace is in the scene");
        if (interactor == null || view == null || carry == null || inspector == null) yield break;
        Check(movement.GetComponent<BenchOpensItself>() != null, "Ace carries the bench's watch for a landing (BenchOpensItself, added by ItemInspector)");
        bench = StationInteractable.All.FirstOrDefault(s => s != null && s.IsWorkSurface && s.StandPoint != null);
        Check(bench != null && BenchStage.Instance != null, "the repair bench and its stage are in the scene");
        if (bench == null) yield break;
        Note($"Unity in front (a virtual pad's presses arrive): {(Application.isFocused ? "yes" : "NO: the presses won't arrive")}");
        viewTouched = true;
        firstPersonWas = view.FirstPersonSelected;

        // Grace's visit, through the game's own calls: her camera is a customer's device on the tray.
        grace = null;
        yield return Until(() => (grace = Find("Grace")) != null && grace.CanHearIntake, 120f, "Grace at the counter, to be heard");
        if (!lastWait) yield break;
        grace.HearIntake();
        yield return Frames(2);
        Check(grace.CanAcceptJob, "her job can be taken");
        grace.AcceptJob();
        yield return Until(() => grace != null && grace.ActiveJob != null && State(grace) == "Waiting", 60f, "Grace sat down, waiting on her camera");
        if (!lastWait) yield break;
        if (spawner != null) { spawnerTouched = true; spawnerWas = spawner.enabled; spawner.enabled = false; }   // nobody else meanwhile
        JobBase camera = grace.ActiveJob;
        ItemInteractable item = camera.GetComponentInChildren<ItemInteractable>();
        Check(item != null && camera.Owner == grace && !camera.WorkedOn, $"her camera ({camera.name}) is hers, not yet worked on, and can be picked up");
        if (item == null) yield break;

        PlugInPad("Bench opens itself pad");
        yield return PadPress(GamepadButton.LeftShoulder);   // a touch: the game takes the pad as the one in hand
        yield return Frames(2);

        // ---------- 1. from above: ✕ "Set down", and the close-up is up with no second press ----------
        Calm();
        yield return SetView(false);
        if (!carry.TryPickUp(camera)) { Check(false, "Ace takes her camera off the tray"); yield break; }
        yield return SetDown(camera, "from above", false);
        bool openedHere = OpenedByItselfOn(camera, "from above");
        if (!openedHere) yield break;
        yield return AfterBlend();
        Check(inspector.CloseUpLive, "from above: the close-up camera lands on it (its camera is the live one, no blend left)");
        Check(!camera.WorkedOn, "from above: a close-up that opened by itself is not yet a go at it (JobBase.WorkedOn false: nothing offers it back unfixed)");
        yield return Photo("01-from-above-it-opened-itself");

        // ---------- 2. ○ steps back at once ----------
        yield return StepBackAtOnce(camera, "from above");
        Check(!camera.WorkedOn, "...and still not worked on after stepping straight back: setting it down cost nothing");
        yield return Photo("02-from-above-stepped-back");

        // ---------- 3. a press still works: ✕ on the camera lying on the bench ----------
        Calm();
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Frames(4);
        bool onIt = interactor.Focused is ItemInteractable focused && focused.Job == camera;
        Check(onIt, $"from above, the camera on the mat is what ✕ is on (\"{interactor.CurrentPrompt}\")");
        int opensBefore = opens;
        if (onIt) yield return PadPress(GamepadButton.South);
        else interactor.WorkOn(item);
        yield return Until(() => inspector.IsHoldingItem && inspector.FocusedItem == camera, 2f, "a press still opens it (✕ on the camera lying there)");
        Check(opens == opensBefore + 1 && !openedByItself && !ItemInspector.OpenedByItself && camera.WorkedOn,
            $"...as a press, not by itself (opened {opens - opensBefore}x, by itself: {openedByItself}), and that is a go at it (worked on: {camera.WorkedOn})");
        yield return AfterBlend();
        yield return Photo("03-a-press-still-opens-it");
        yield return StepBackAtOnce(camera, "after the press");

        // ---------- 4. from first person: taken up again, ✕ "Set down" with the crosshair on the bench ----------
        Calm();
        if (!carry.TryPickUp(camera)) { Check(false, "Ace takes the camera off the mat again"); yield break; }
        yield return SetView(true);
        if (!view.FirstPersonSelected) Note("first person: the view wouldn't change (CafeViewMode.SetFirstPerson): this leg runs from above");
        yield return SetDown(camera, "from first person", true);
        if (!OpenedByItselfOn(camera, "from first person")) yield break;
        yield return AfterBlend();
        Check(inspector.CloseUpLive, "from first person: the close-up camera lands on it");
        yield return Photo("04-first-person-it-opened-itself");
        yield return StepBackAtOnce(camera, "from first person");

        // ---------- 5. a fixed device set down: it lands, and nothing opens ----------
        Calm();
        bool done = CafeLabDirector.FinishByHand(camera);
        yield return Frames(3);
        Check(done && camera.IsFinished, $"the labs' hand finishes the clean ({camera.Grade}, finished: {camera.IsFinished})");
        if (!carry.TryPickUp(camera)) { Check(false, "Ace takes the fixed camera off the mat"); yield break; }
        // The labs' hand sets it down: with a fixed device in hand and its owner across the counter, ✕ may be the hand-back
        // (PlayerInteractor.AcrossTheCounterTarget, as the Stations lab found), and the point here is what the bench does.
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Frames(4);
        int landsBefore = lands;
        opensBefore = opens;
        bench.Interact(interactor);
        yield return Until(() => !carry.Contains(camera) && StationInteractable.BenchHolds(camera), 2f, "the fixed camera set down on the bench (the labs' hand)");
        yield return Frames(3);
        Check(lands == landsBefore + 1 && landedOn == camera && opens == opensBefore && !inspector.IsHoldingItem,
            $"a fixed device set down lands (heard {lands - landsBefore}x) and no close-up opens on it ({opens - opensBefore} opened): nothing left to do there");
        yield return Photo("05-fixed-set-down-no-close-up");

        // ---------- 6. the thrift find: its landing is its shelf's, and opens nothing extra ----------
        Calm();
        yield return TheFind();
    }

    // Builder C's request (7 Nov 2026): the find already opens its own close-up when it lands (ThriftShelf.Fly calls WorkOn), so
    // the bench's watch skips a find outright. The real way first: the one close-up is the shelf's, a press's (not by itself),
    // with no landing heard, and still the one ten frames on. Then the labs' hand carries it onto its corner, which play never
    // does (a find is never carried: ItemInteractable.IsFind), the case the skip itself is for: no landing, no close-up. C's find
    // lab checks the other half (✕ at the bench opens the customer's device, never the find).
    IEnumerator TheFind()
    {
        ThriftShelf shelf = ThriftShelf.Instance;
        JobBase find = shelf != null ? shelf.Find : null;
        if (find == null) { Note("the thrift find: no shelf or no find in the scene today, so the find leg doesn't run"); yield break; }
        Check(SideProject.IsSideProject(find), $"the thrift find ({find.name}) is a find (SideProject, the mark the bench's watch skips)");
        CustomerBrain waiting = ThriftShelf.CustomerWaiting;
        if (waiting != null)
        {
            Note($"the thrift find: {waiting.CustomerName} is waiting at the counter, so the shelf won't send it (the find leg doesn't run)");
            yield break;
        }
        if (!shelf.IsAvailable)
        {
            Note($"the thrift find: the shelf isn't offering it now (on the shelf: {shelf.OnTheShelf}, fixed: {find.IsFinished}), so the find leg doesn't run");
            yield break;
        }

        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Frames(4);
        int opensBefore = opens, landsBefore = lands, selfBefore = BenchOpensItself.Opened;
        shelf.Interact(interactor);   // E on the shelf, through its own call
        yield return Until(() => shelf.InTheCloseUp, 3f, "the thrift find: E on the shelf flies it to the bench's corner and its close-up opens");
        if (!lastWait) yield break;
        Check(opens == opensBefore + 1 && openedOn == find && !openedByItself && !ItemInspector.OpenedByItself,
            $"the thrift find: one close-up, the shelf's own, as a press (opened {opens - opensBefore}x, by itself: {openedByItself})");
        Check(lands == landsBefore && BenchOpensItself.Opened == selfBefore,
            $"the thrift find: the bench's watch heard no landing ({lands - landsBefore}) and opened nothing ({BenchOpensItself.Opened - selfBefore})");
        yield return Frames(10);
        Check(opens == opensBefore + 1 && inspector.IsHoldingItem && inspector.FocusedItem == find,
            $"the thrift find: ten frames on, still the one close-up on it (opened {opens - opensBefore}x): nothing opens twice");
        yield return AfterBlend();
        yield return Photo("06-the-find-opens-its-own-close-up");
        yield return StepBackAtOnce(find, "the thrift find", "the find left on its corner");

        // The skip itself: the find in the labs' hand, then set down on the bench.
        if (!carry.TryPickUp(find)) { Note("the thrift find: the labs' hand couldn't take it up, so the carried case doesn't run"); yield break; }
        findInHand = find;
        yield return Frames(2);   // in hand at a look or two: a device the watch kept would land at the set-down
        opensBefore = opens;
        landsBefore = lands;
        selfBefore = BenchOpensItself.Opened;
        bench.Interact(interactor);
        yield return Until(() => !carry.Contains(find) && StationInteractable.BenchHolds(find), 2f, "the thrift find: the labs' hand sets it down on its corner");
        if (!carry.Contains(find)) findInHand = null;
        yield return Frames(3);
        Check(lands == landsBefore && opens == opensBefore && BenchOpensItself.Opened == selfBefore && !inspector.IsHoldingItem,
            $"the thrift find, carried and set down (never done in play): no landing heard ({lands - landsBefore}), no close-up ({opens - opensBefore}): the watch skips a find");
        yield return Photo("07-a-carried-find-opens-nothing");
    }

    // Ace at the bench with the device in hand; ✕ where it says "Set down" (from above the bench is in reach; in first person the
    // crosshair is laid on the bench's top first). If the prompt isn't the bench's, the check says so and sets it down by its
    // own hand so the rest still runs.
    IEnumerator SetDown(JobBase job, string when, bool firstPerson)
    {
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Frames(4);
        if (firstPerson)
        {
            Vector2 a = AimAssist.Angles(Eye(), BenchTop(bench));
            view.LookTo(a.x, a.y);
            yield return Frames(4);
        }
        string prompt = interactor.CurrentPrompt ?? "";
        bool onBench = interactor.Focused == bench && prompt == "Set down";
        Check(onBench, $"{when}: at the bench with the camera in hand, ✕ says \"Set down\" (\"{prompt}\")");
        opens = closes = 0;
        openedAt = landedAt = -1;
        openedOn = landedOn = null;
        if (onBench) yield return PadPress(GamepadButton.South);
        else bench.Interact(interactor);
        yield return Until(() => !carry.Contains(job) && StationInteractable.BenchHolds(job), 2f, $"{when}: ✕ set it down on the bench");
    }

    // The close-up up on the device, opened by itself, in the frame it landed: the events and the inspector agree.
    bool OpenedByItselfOn(JobBase job, string when)
    {
        bool up = inspector.IsHoldingItem && inspector.FocusedItem == job && ItemInspector.OpenedByItself;
        Check(up, $"{when}: set down, the bench opened itself: the close-up is up on it with no second press (by itself: {ItemInspector.OpenedByItself})");
        Check(opens == 1 && openedOn == job && openedByItself && landedOn == job && openedAt >= 0 && openedAt == landedAt,
            $"{when}: ...in the frame it landed (DeviceLanded at frame {landedAt}, CloseUpOpened at {openedAt}, by itself: {openedByItself}; " +
            "G's floor disc hears the same event)");
        return up;
    }

    // ○ (B on a pad) leaves the close-up within two frames, the device on the bench, not in hand; CloseUpClosed is heard.
    IEnumerator StepBackAtOnce(JobBase job, string when, string left = "the camera left on the mat")
    {
        int closesBefore = closes, frames = 0;
        PadHold(new GamepadState().WithButton(GamepadButton.East));
        while (inspector.IsHoldingItem && frames < 10) { yield return null; frames++; }
        PadRelease();
        yield return Frames(3);
        Check(!inspector.IsHoldingItem && frames <= 2 && StationInteractable.BenchHolds(job) && !carry.Contains(job) && closes == closesBefore + 1,
            $"{when}: ○ steps back at once ({frames} frame(s)), {left}, CloseUpClosed heard ({closes - closesBefore}x)");
        yield return AfterBlend();
    }

    IEnumerator SetView(bool firstPerson)
    {
        if (view.FirstPersonSelected != firstPerson) view.SetFirstPerson(firstPerson);
        yield return AfterBlend();
    }

    IEnumerator AfterBlend()
    {
        yield return Frames(3);
        CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
        yield return Await(() => brain == null || !brain.IsBlending, 4f);
        yield return Frames(3);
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

    // Ace's first-person eye where he stands (StationsCheck's: the camera trails a frame).
    Vector3 Eye()
    {
        Vector3 at = movement.transform.position;
        return new Vector3(at.x, at.y - 1f + view.eyeHeight - movement.EyeDrop, at.z);
    }

    static Vector3 BenchTop(StationInteractable station)
    {
        var col = station.GetComponent<Collider>();
        if (col == null) col = station.GetComponentInChildren<Collider>();
        if (col == null) return station.transform.position;
        Bounds b = col.bounds;
        return new Vector3(b.center.x, b.max.y - .01f, b.center.z);
    }

    // Her patience back to full (the labs' hand, through the Hands on lab's fields): between the legs her camera lies on the mat,
    // where her patience runs on (CustomerBrain.HandsOnFloor holds it only in the close-up or in Ace's hands).
    void Calm()
    {
        if (grace == null || PatienceField == null || ServiceField == null || PatienceField.FieldType != typeof(float) || ServiceField.FieldType != typeof(float)) return;
        PatienceField.SetValue(grace, (float)ServiceField.GetValue(grace));
    }

    static CustomerBrain Find(string name)
    {
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            if (c != null && c.isActiveAndEnabled && c.CustomerName == name) return c;
        return null;
    }

    static string State(CustomerBrain c) => StateField != null ? StateField.GetValue(c)?.ToString() ?? "" : "";

    protected override void Restore()
    {
        PadRelease();
        if (inspector != null && inspector.IsHoldingItem) inspector.CancelInspection();
        // A find never stays in Ace's hands (play never puts it there): back on its corner if the carried case stopped halfway.
        if (findInHand != null && carry != null && carry.Contains(findInHand) && bench != null && interactor != null) bench.Interact(interactor);
        if (viewTouched && view != null) view.SetFirstPerson(firstPersonWas);
        if (spawnerTouched && spawner != null) spawner.enabled = spawnerWas;
    }
}
