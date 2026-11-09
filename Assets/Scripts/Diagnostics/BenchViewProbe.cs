using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
#if UNITY_EDITOR
using UnityEditor;
#endif

// ---------------------------------------------------------------------------
// THE BENCH CLOSE-UP'S VIEW: A PLAY CHECK (12 Oct 2026; a diagnostic probe the night before)
//
// Mansoor's playtest (12 Oct, with a controller): "when i place the phone down on the working station, the phone sits
// correctly only until i start working on it ... the phone was not in the view". The probe found why: the phone's job tag
// sat 70 cm along it, and the close-up measured the phone with it, so a customer's phone lay 31.5 cm off the middle of the
// mat, off the screen (claude/playtest-4-findings-and-proposals.md §1). Bench 3 never sees a customer's device: it sets a
// phone down by its own hand, its tag hidden. This check does what a customer's device goes through, and proves what the
// player would see (§1.3, point 5):
//
//   * every bench device (the phone, the pocket watch, Grace's camera), its job tag shown as a customer's is: carried to the
//     bench, set down, the close-up opened; it lies in the middle of the mat (within 5 cm of the table point) with all of
//     it on screen as it opens, a second later, at every quarter turn, and after it is turned over;
//   * the game measures it by its own solid parts (DeviceBounds, which the slab, the name over it, the "Fixed!" pop and the
//     screws' fall share): its box agrees with this check's own count of them, apart from the tag, within a centimetre;
//   * the bench's two cards (the checklist, the controls) are up and cover none of it; the checklist names the device, the
//     controls card names turning, flipping and taking it away;
//   * the forgiving bench (14 Oct; systems-forgiving-bench.md §6): at every quarter turn and on both faces, every place its
//     pieces may use (the cups the slot rule gives its screws, the wells, its new-part pad, the old-parts tray's slots) and
//     the five tools on the rest are in the frame, outside UI/UX's zones U1-U5, and not covered by the device (the camera's
//     line to each lands on it, not on the device); the device's outline on screen is reported against them;
//   * the feel targets T9 and T8 (restated 14 Oct 11:30 with the Producer's call 21): its layout is call 21's (every tool
//     rest at y 0; the phone's tray at (6, 133); the watch's at (0, 107) with its rest at x -141 since 1 Nov 2026, off the
//     new-part pad); at zoom 0 it fills at least 34 % (phone), 35 % (camera) or 17 % (watch) of the frame's height, at the
//     zoom limit at least 55 %; a screw head is at least 12 px across at 1080p at zoom 0 (phone, watch);
//   * nothing on the mat sits on anything else (his playtest of 1 Nov 2026, N085 at 20:34: "You see how there's this corner?
//     ... this looks funny": call 21's watch tray lay 16 x 22 mm over the new-part pad, and no check looked for overlaps): for
//     every device's layout, in plan on the mat, the old-parts tray, the new-part pad, the tool rest with its tools and the
//     device as it lies (its solids: its colliders) are clear of each other, and on screen the tray's box doesn't touch the
//     pad's;
//   * the second slot: the bench's spare slots lie off the mat now (in front of it, out of every close-up's frame: the TD's
//     §6.9), so a watch waiting there is out of the close-up's view and nothing has to make room for the phone;
//   * the help key is called "Help" wherever it is named (2 Nov 2026, D5: it was "What's left" on the cards, "Help" on the pill);
//   * the upgraded tools on the rest, bought and not bought (2 Nov 2026, Round 2; his playtest N162: he bought the Magnetic
//     Driver and the Wide Brush and the rest looked the same on Day 4): with the levels set as a save restores them (nothing,
//     one of each, everything), each tool shows its level's model at home on its seat, picked by a box that holds what it
//     draws, in view and clear of the HUD's zones and of the device, and nothing on the mat sits on anything else (UpgradedRest;
//     Bench 11 buys them through the purchase itself);
//   * THE BENCH'S DIRT (7 Nov 2026, Round 5 B2; his D12 A, his M08 "dusty and grimy on the entirety of the watch" and M16 "the
//     fingerprint... looks fake"): the gunked phone, the watch's debris, the thrift watch and Grace's Day 1 camera each read
//     dirty from the close-up and clean after, found in the pixels (the grime layer drawn and hidden, Dirt); 24 draws of each
//     fault's spots keep every spot on its own surface, apart and under its cover, in 8 layouts or more; the smudge is real
//     prints on a finer mask, drawn over the coat. The checks above play the authored places (draw 0), as they were written;
//   * with a controller (only with Unity in front, where a virtual pad's presses arrive): the controls card in the pad's
//     glyphs, and A uses, as RT does, and never takes the device away. (X taking it away needs a customer's device: the
//     game only lets Ace pick up a device someone owns. The Stations lab does it with a customer's.) And the stick swap
//     (GameSettings.SwapBenchSticks, 12 Oct) in the card's words: on, the left stick moves the hand and the right turns the
//     device; put back, as before. (Bench 3 measures the sticks themselves, swapped and not.)
//
// Fixit Fidget > Bench > Bench 5 - The close-up's view (lab, a check). Photos and report.txt go to
// Logs/BenchViewProbe/check-<time>/. Nothing is saved in the scene; the lab's own save only.
// ---------------------------------------------------------------------------
public sealed class BenchViewProbe : PlayLab
{
    public const string PendingKey = "FixitFidget.BenchViewProbe";

    protected override string Title => "Bench 5 - the close-up's view: a customer's device, every turn";
    protected override string Tag => "[Bench view check]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Bench view check] Asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Bench view check (this Play session only)");
        go.AddComponent<BenchViewProbe>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "BenchViewProbe",
            $"check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    const string Phone = "Assets/AssetsPrefabs/PhoneRepair.prefab";
    const string Watch = "Assets/AssetsPrefabs/PocketWatch.prefab";
    const string Camera_ = "Assets/GraceShowcase/GraceReunionCamera.prefab";
    // Day 1's find (ThriftSteps.VariantPath, an editor class this can't name): a variant of the pocket watch with its one clean.
    const string ThriftWatchPath = "Assets/Data/Thrift/ThriftWatch.prefab";

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    PlayerCarry carry;
    ItemInspector inspector;
    CustomerSpawner spawner;
    bool spawnerWas = true;
    StationInteractable bench;
    readonly List<GameObject> made = new List<GameObject>();
    bool swapTouched, swapWas;   // the stick-swap setting as the player had it (put back in Restore)
    static readonly Color JobColour = new Color(.95f, .55f, .2f, 1f);
    // The upgrades' levels as the check found them (put back in Restore): the upgraded tools step (UpgradedRest).
    UpgradeDefinition driverUpgrade, brushUpgrade;
    int driverLevelWas = -1, brushLevelWas = -1;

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
        if (spawner != null) { spawnerWas = spawner.enabled; spawner.enabled = false; }
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude)) Destroy(c.gameObject);
        bench = StationInteractable.All.FirstOrDefault(s => s != null && s.IsWorkSurface && s.StandPoint != null);
        Check(bench != null && BenchStage.Instance != null, "the bench and its stage are in the scene");
        if (bench == null || BenchStage.Instance == null) yield break;
        Note($"Unity in front (a virtual pad's presses arrive): {(Application.isFocused ? "yes" : "no: the controller part is left out")}");

        // Every bench device, as a customer's (its tag shown where it has one).
        yield return Try(Phone, "phone", null);
        yield return Try(Watch, "watch", null);
        yield return Try(Camera_, "grace-camera", null);

        // 7 Nov 2026 (a4 and 3.11): the thrift watch he cleaned on 6 Nov: which tool and where the dirt is, at once; the zoom's
        // words; and the watch at the zoom's limit.
        yield return ThriftWatch();

        // 7 Nov 2026 (D12 A): the bench's dirt: each dirty device reads dirty from the close-up and clean after, in the pixels;
        // a job's spots drawn from its device's places; the smudge's real prints (Dirt).
        yield return Dirt();

        // The upgraded tools on the rest, bought and not bought (2 Nov 2026, Round 2: UpgradedRest).
        yield return UpgradedRest();

        // The second slot: a watch already lying in the middle, then a customer's phone set down beside it.
        GameObject first = Make(Watch, out JobBase firstJob);
        if (firstJob != null)
        {
            carry.TryPickUp(firstJob);
            PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
            yield return Seconds(.6f);
            bench.Interact(interactor);
            yield return Seconds(.4f);
            Check(StationInteractable.BenchHolds(firstJob), "second slot: a watch set down first, on the bench");
            yield return Try(Phone, "phone-second-slot", firstJob);
            foreach (DropSpot spot in FindObjectsByType<DropSpot>()) spot.Release(firstJob);
            Destroy(first);
            made.Remove(first);
        }

        // The controller: A uses (it never takes the device away), X does. Only with Unity in front.
        if (Application.isFocused) yield return PadButtons();
        else Note("the controller's A and X at the bench: left out (Unity was in the background; the Stations lab also covers X)");
    }

    GameObject Make(string path, out JobBase job) => Make(path, out job, null, 0);

    // A device as a customer's, with the fault whose description holds one of `faultWords` (null: the first), its dirt at draw
    // `spotDraw` (7 Nov 2026, D12 A: 0 the authored places, which the checks above were written on; Dirt() asks for draws).
    GameObject Make(string path, out JobBase job, string[] faultWords, int spotDraw)
    {
        job = null;
        GameObject prefab = null;
#if UNITY_EDITOR
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
#endif
        if (prefab == null) { Check(false, "loads " + path); return null; }
        GameObject device = Instantiate(prefab, bench.StandPoint.position + Vector3.up * 1.2f, Quaternion.identity);
        made.Add(device);
        var definition = device.GetComponent<DeviceDefinition>();
        job = device.GetComponent<JobBase>();
        int index = FaultIndex(definition, faultWords);
        DeviceFault fault = definition != null && index >= 0 ? definition.GetFault(index) : null;
        if (definition == null || job == null || fault == null) { Check(false, path + " has a definition, a job and the fault asked for"); return device; }
        definition.ApplyFault(index, spotDraw);
        job.Configure(new Job
        {
            kind = JobKind.Repair, devicePrefab = prefab, deviceName = definition.displayName, faultIndex = index,
            faultType = fault.type, faultDescription = fault.description, payout = fault.payout, number = 1, color = JobColour
        });
        // As CustomerBrain does for a customer's device: its job's tag shown.
        JobMarker marker = device.GetComponentInChildren<JobMarker>(true);
        if (marker != null) marker.Show(1, JobColour);
        return device;
    }

    IEnumerator Try(string path, string name, JobBase inTheMiddle)
    {
        Note($"---------- {name} ----------");
        GameObject device = Make(path, out JobBase job);
        if (device == null || job == null) yield break;
        yield return Frames(2);
        JobMarker marker = device.GetComponentInChildren<JobMarker>(true);
        Note(marker != null ? $"its job tag is shown ({(marker.gameObject.activeInHierarchy ? "drawn" : "not drawn")})" : "it has no job tag");

        carry.TryPickUp(job);
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Seconds(.8f);
        bench.Interact(interactor);
        Check(StationInteractable.BenchHolds(job), $"{name}: set down on the bench");
        yield return Seconds(.6f);
        view.SetFirstPerson(false);
        yield return AfterBlend();
        Vector3 middleBefore = inTheMiddle != null ? inTheMiddle.transform.position : Vector3.zero;

        // The close-up, as E or A from above opens it (PlayerInteractor.WorkOn wants a customer to own the device: the check's
        // has none, so the lab's hand opens it, as Bench 3 does).
        bool opened = inspector.BeginInspection(job);
        Check(opened, $"{name}: the close-up opens on it");
        if (!opened) { Cleanup(device, job); yield break; }
        yield return AfterBlend();
        yield return Frames(2);
        Measure(name, "as it opens", job);
        yield return Seconds(1.1f);   // past the close-up's half-second re-measure
        Measure(name, "a second later", job);
        yield return Photo(name + "-1-close-up");
        Overlaps(name, job);
        if (inTheMiddle == null) yield return Framing(name, path == Watch ? "watch" : path == Camera_ ? "camera" : "phone", job);
        if (inTheMiddle != null)
        {
            // The spare slots lie off the mat (Bench 7, the TD's §6.9): the waiting watch is out of the frame, and stays put.
            bool outOfView = !AnyOfItOnScreen(inTheMiddle);
            Check(inspector.MadeRoomFor == null && (inTheMiddle.transform.position - middleBefore).magnitude < .005f && outOfView,
                $"{name}: the watch waiting on the bench lies off the mat, out of the close-up's frame ({(outOfView ? "none of it on screen" : "SOME OF IT ON SCREEN")}), and nothing had to make room");
        }

        // The game's own measure: the device's solid parts, the tag left out.
        bool game = DeviceBounds.TryGet(job.gameObject, out Bounds measured);
        bool own = Solids(job, out Bounds counted);
        Check(game && own && (measured.center - counted.center).magnitude < .01f && (measured.size - counted.size).magnitude < .01f,
            $"{name}: the game measures it by its own solid parts (its box {Cm(measured.size)}, this check's count {Cm(counted.size)}, " +
            $"middles {(measured.center - counted.center).magnitude * 100f:0.0} cm apart)");
        Vector3 top = FocusNameUI.TopOf(job.gameObject);
        Check(own && Mathf.Abs(top.y - counted.max.y) < .01f && new Vector2(top.x - counted.center.x, top.z - counted.center.z).magnitude < .01f,
            $"{name}: the name over it is pinned to its own top ({Cm(top - new Vector3(counted.center.x, counted.max.y, counted.center.z))} off)");

        // The bench's cards: up, and over none of it.
        yield return Frames(12);   // the cards refresh every 0.15 s
        Rect device2D = OnScreen(job);
        Check(BenchCards.Showing, $"{name}: the job card is up");
        Check(!BenchCards.CardOnScreen.Overlaps(device2D) && !BenchCards.ControlsOnScreen.Overlaps(device2D) && !BenchCards.HintOnScreen.Overlaps(device2D),
            $"{name}: the cards cover none of it (it {Px(device2D)}; the job card {Px(BenchCards.CardOnScreen)}; the controls {Px(BenchCards.ControlsOnScreen)}; the hint {Px(BenchCards.HintOnScreen)})");
        string list = Plain(BenchCards.ChecklistText), controls = Plain(BenchCards.HeldControlsText);
        Check(BenchCards.CurrentVerb.Length > 0 && BenchCards.Steps != null && BenchCards.Steps.Any(step => step.current),
            $"{name}: the job card gives the step to do now: \"{list}\"");
        Check(controls.IndexOf("turn it", System.StringComparison.OrdinalIgnoreCase) >= 0 && controls.Contains("Flip it over") && controls.Contains("Pick it up"),
            $"{name}: the full controls card says how to turn it, flip it and take it away: \"{controls}\"");
        // 2 Nov 2026 (N086 "What is the help button? ... What's left?"): the help key has one name on the held card, the box and the pill.
        Check(controls.Contains(BenchCards.HelpName + " (hold: controls)") && !controls.Contains("What's left")
              && !Plain(BenchCards.FirstRepairControlsWords()).Contains("What's left") && Plain(BenchCards.HintWords()).Trim() == BenchCards.HelpName,
            $"{name}: the help key is \"{BenchCards.HelpName}\" on the held card, the first repair's box and the pill alike");

        // Every quarter turn, and turned over; at each, the mat's places and the tools in view and clear of the device.
        Places(name, "as it opens", job);
        foreach (float turn in new[] { 90f, 180f, -90f })
        {
            inspector.LayDown(turn);
            yield return Frames(3);
            Measure(name, $"turned to {turn:0}°", job);
            Places(name, $"turned to {turn:0}°", job);
            if (turn == 90f) yield return Photo(name + "-2-turned-a-quarter");
        }
        inspector.LayDown(0f);
        yield return Frames(2);
        float faceBefore = inspector.FaceUp;
        Check(inspector.FlipOver(), $"{name}: it turns over (Y, R)");
        yield return Await(() => !inspector.Flipping, 2f);
        yield return Frames(3);
        Check(inspector.FaceUp == -faceBefore, $"{name}: it lies on its other face");
        Measure(name, "turned over", job);
        foreach (float turn in new[] { 0f, 90f, 180f, -90f })
        {
            inspector.LayDown(turn);
            yield return Frames(3);
            Places(name, $"turned over, at {turn:0}°", job);
        }
        inspector.LayDown(0f);
        yield return Frames(2);
        yield return Photo(name + "-3-turned-over");

        inspector.CancelInspection();
        yield return AfterBlend();
        if (inTheMiddle != null)
            Check((inTheMiddle.transform.position - middleBefore).magnitude < .01f,
                $"{name}: the waiting watch is where it lay when the close-up ended ({(inTheMiddle.transform.position - middleBefore).magnitude * 100f:0.0} cm from it)");
        Cleanup(device, job);
        yield return Frames(3);
    }

    // ---------- T9 and T8 (the feel targets, restated 14 Oct 11:30 with the Producer's call 21) ----------
    // The device's layout is call 21's (every tool rest at y 0; the phone's old-parts tray at (6, 133), the watch's at (0, 107)
    // with its rest at x -141 since 1 Nov 2026, the camera's at (-5, 115)), which Bench 7 writes and Bench 9 frames. Then, as he would see it: the device's share of the
    // frame's height at the layout view (zoom 0) and at the zoom limit (zoom 1), measured as Bench 9 measures it (the corners
    // of each renderer the bench counts, on screen), and a screw head's width on screen at 1080p at zoom 0 (T8).
    static readonly Dictionary<string, float> FillAtZoom0 = new Dictionary<string, float> { ["phone"] = .34f, ["camera"] = .35f, ["watch"] = .17f };
    const float FillAtZoom1 = .55f, HeadPxAtZoom0 = 12f;

    IEnumerator Framing(string name, string kind, JobBase job)
    {
        BenchLayout want = BenchLayout.ForKind(kind), has = DeviceDefinition.LayoutOf(job);
        bool same = has.SamePlaceAs(want);
        Check(same, $"{name}: its bench layout is the Producer's call 21 (tool rest at ({want.toolRestCentreX:0}, {want.toolRestCentreY:0}), old-parts tray at ({want.scrapTray.x:0}, {want.scrapTray.y:0})): it has {has}{(same ? "" : "; run Bench 7, which writes it")}");
        if (!has.HasFraming) Note($"{name}: no Bench 9 framing on its prefab yet, so T9 is measured on the scene's framing (Devices 2, then Bench 9, frame it)");

        float fill0 = FillOf(job);
        Check(fill0 >= FillAtZoom0[kind], $"{name}: T9 at zoom 0, {fill0 * 100f:0.0} % of the frame's height (≥ {FillAtZoom0[kind] * 100f:0} %)");
        if (kind != "camera")
        {
            float head = SmallestHeadPx(job, out int heads);
            Check(heads > 0 && head >= HeadPxAtZoom0, $"{name}: T8 at zoom 0, its smallest screw head is {head:0.0} px across at 1080p ({heads} screws; ≥ {HeadPxAtZoom0:0})");
        }

        // The zoom limit: the lens zoom set to 1 as the wheel or the D-pad would (the private field the zoom eases toward; Unity
        // needn't be in front for it), then back to the layout view.
        var zoomField = typeof(ItemInspector).GetField("zoom", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (zoomField == null || zoomField.FieldType != typeof(float)) { Note($"{name}: T9 at zoom 1 left out (ItemInspector has no float 'zoom' to set)"); yield break; }
        zoomField.SetValue(inspector, 1f);
        yield return Seconds(1f);   // the zoom eases at 12 a second: settled well within a second at any frame rate
        yield return Frames(2);
        float fill1 = FillOf(job);
        Check(inspector.Zoom > .99f && fill1 >= FillAtZoom1, $"{name}: T9 at zoom 1 (the limit), {fill1 * 100f:0.0} % of the frame's height (≥ {FillAtZoom1 * 100f:0} %)");
        yield return Photo(name + "-1b-zoom-limit");
        zoomField.SetValue(inspector, 0f);
        yield return Seconds(1f);
        yield return Frames(2);
        float back = FillOf(job);
        Check(inspector.Zoom < .01f && Mathf.Abs(back - fill0) < .01f, $"{name}: and back to the layout view ({back * 100f:0.0} %)");
    }

    // The device's share of the frame's height, as Bench 9 measures it: the corners of every renderer the bench counts
    // (DeviceBounds.Counts), each its own mesh's box turned with it, on screen.
    static float FillOf(JobBase job)
    {
        Camera cam = Camera.main;
        if (cam == null || job == null) return 0f;
        float y0 = float.MaxValue, y1 = float.MinValue;
        foreach (Renderer r in job.GetComponentsInChildren<Renderer>())
        {
            if (!DeviceBounds.Counts(r)) continue;
            MeshFilter filter = r.GetComponent<MeshFilter>();
            Mesh mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh : filter != null ? filter.sharedMesh : null;
            Bounds b = mesh != null ? mesh.bounds : r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                if (mesh != null) corner = r.transform.TransformPoint(corner);
                Vector3 p = cam.WorldToScreenPoint(corner);
                if (p.z <= 0f) continue;
                y0 = Mathf.Min(y0, p.y);
                y1 = Mathf.Max(y1, p.y);
            }
        }
        return y1 > y0 ? (y1 - y0) / Mathf.Max(1, UnityEngine.Screen.height) : 0f;
    }

    // The smallest screw head's width on screen at 1080p (T8): its diameter across the view, at its head.
    static float SmallestHeadPx(JobBase job, out int count)
    {
        count = 0;
        Camera cam = Camera.main;
        if (cam == null || job == null) return 0f;
        float least = float.MaxValue;
        foreach (Screw screw in job.GetComponentsInChildren<Screw>())
        {
            Vector3 half = cam.transform.right * (screw.HeadDiameter * .5f);
            Vector3 a = cam.WorldToScreenPoint(screw.HeadPoint - half), b = cam.WorldToScreenPoint(screw.HeadPoint + half);
            if (a.z <= 0f || b.z <= 0f) continue;
            least = Mathf.Min(least, new Vector2(b.x - a.x, b.y - a.y).magnitude * 1080f / Mathf.Max(1, UnityEngine.Screen.height));
            count++;
        }
        return count > 0 ? least : 0f;
    }

    // ---------- the thrift watch (7 Nov 2026: a4 and fix 3.11) ----------
    // His 6 Nov at Day 1's find, M13: "I'm trying to clean the pocket watch, and I'm having issues on what", and his answer to a4:
    // "which tool, where the dirt was"; and M14: "zoom in so that we can zoom in on the pocket watch too". Opened by the lab's
    // hand (a find is worked on its corner; here the close-up is what is looked at), with its tag as Make shows it:
    //   * the step's tool wears the one outline in its stand, and nothing is drawn on the step's spots (8 Nov 2026, Round 6, his
    //     call 4: "where to work is shown by the item itself: the dirt is visible"; until 7 Nov a beacon and a ring on each spot),
    //     photographed;
    //   * the help hint carries the zoom's words exactly when the rule says (the first two close-ups, after a Help press, never
    //     on a flip), then forced on for its photo: two lines, its keys an icon, inside U5;
    //   * the watch at the zoom's limit, measured and photographed as every bench device is (Framing).
    IEnumerator ThriftWatch()
    {
        Note("---------- the thrift watch ----------");
#if UNITY_EDITOR
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ThriftWatchPath) == null)
        {
            Note($"the thrift watch ({ThriftWatchPath}) isn't in this project yet (Fixit Fidget > Days > Thrift 1 makes it): left out");
            yield break;
        }
#endif
        GameObject device = Make(ThriftWatchPath, out JobBase job);
        if (device == null || job == null) yield break;
        yield return Frames(2);
        view.SetFirstPerson(false);
        yield return AfterBlend();
        bool opened = inspector.BeginInspection(job);
        Check(opened, "thrift watch: the close-up opens on it");
        if (!opened) { Cleanup(device, job); yield break; }
        yield return AfterBlend();
        yield return Seconds(1.1f);

        // Which tool: the outline on it while it lies in its stand; where the dirt is: the dirt itself (nothing drawn on it).
        RepairChecklist.Step step = BenchCards.CurrentStep;
        bool cleaning = step != null && (step.tool == ToolType.Brush || step.tool == ToolType.Cloth) && !step.under;
        if (!cleaning && step != null && step.under)
        {
            inspector.FlipOver();   // its dirt facing the mat (the card says flip): the lab's hand turns it up first
            yield return Await(() => !inspector.Flipping, 2f);
            yield return Seconds(.8f);
            step = BenchCards.CurrentStep;
            cleaning = step != null && (step.tool == ToolType.Brush || step.tool == ToolType.Cloth) && !step.under;
        }
        Check(cleaning, $"thrift watch: its step is a clean, face up (\"{BenchCards.CurrentVerb}\", the {(step != null ? step.tool.ToString() : "no step")})");
        if (cleaning)
        {
            int spots = 0;
            foreach (Component target in step.targets)
                if (target is GrimeSpot spot && !spot.IsClean) spots++;
            bool ring = FindObjectsByType<BenchRing>(FindObjectsSortMode.None).Any(r => r != null && r.isActiveAndEnabled && r.color.a > .05f);
            Check(BenchGlow.GlowingTool != null && BenchGlow.GlowingTool.tool == step.tool && !BenchGlow.GlowingTool.InHand && !BenchGlow.DeviceGlowing,
                $"thrift watch: the step's tool wears the outline in its stand, and the watch doesn't ({(BenchGlow.GlowingTool != null ? BenchGlow.GlowingTool.displayName : BenchGlow.DeviceGlowing ? "the watch" : "nothing")})");
            Check(spots > 0 && !ring,
                $"thrift watch: ...and nothing is drawn on the step's dirt ({spots} spot(s) to clean, there to see; ring graphics: {(ring ? "UP" : "none")})");
        }
        yield return Photo("thrift-watch-1-which-tool-and-where");

        // The zoom's words on the help hint: the game's rule first (the box off so the hint shows), then forced for the photo.
        BenchCards.LabControls = false;
        yield return Seconds(.35f);
        step = BenchCards.CurrentStep;
        bool rule = inspector.CloseUpsOpened <= BenchCards.ZoomTipCloseUps && !(step != null && step.under) && !job.IsFinished;
        Check(BenchCards.HintShowing && BenchCards.ZoomTipShowing == rule,
            $"thrift watch: the hint names the zoom exactly when the rule says (close-up {inspector.CloseUpsOpened} of this session; the first {BenchCards.ZoomTipCloseUps} do): {BenchCards.ZoomTipShowing} (\"{Plain(BenchCards.HintText)}\")");
        BenchCards.LabZoomTip = true;
        yield return Seconds(.35f);
        string hint = BenchCards.HintText ?? "";
        Rect hintRect = BenchCards.HintOnScreen;
        Rect u5 = BenchStageContract.Rect(BenchStageContract.Zone.U5, UnityEngine.Screen.width, UnityEngine.Screen.height);
        // Inside U5 to the pixel (its right edge is the HUD's margin, the same 24 px: Rect.Contains is strict at the max).
        bool inU5 = hintRect.width > 0f && hintRect.xMin >= u5.xMin - 1f && hintRect.xMax <= u5.xMax + 1f && hintRect.yMin >= u5.yMin - 1f && hintRect.yMax <= u5.yMax + 1f;
        Check(BenchCards.ZoomTipShowing && LineHas(hint, BenchCards.ZoomVerb, ControlHints.BenchZoom) && LineHas(hint, BenchCards.HelpName, ControlHints.BenchHelp)
              && hint.Split('\n').Length == 2 && inU5,
            $"thrift watch: the hint's two lines, the zoom's keys an icon: \"{Plain(hint)}\" ({Px(hintRect)}; U5 {Px(u5)})");
        yield return Photo("thrift-watch-2-the-zoom-words");
        BenchCards.LabZoomTip = null;
        BenchCards.LabControls = null;

        // At the zoom's limit, as every bench device is measured (T9: at least 55 % of the frame's height).
        yield return Framing("thrift-watch", "watch", job);
        Cleanup(device, job);
        yield return AfterBlend();
    }

    // ---------- the bench's dirt (7 Nov 2026, Round 5 B2; his decision D12 A) ----------
    // His notes of 6 Nov: "I would prefer that the dust and the grime overall be entirely on the camera" and "I would prefer to
    // be dusty and grimy on the entirety of the watch" (M08); "The fingerprint also doesn't look good. It looks fake." (M16); and
    // of 1 Nov: "everyone's phone shouldn't have gunk in the same places" (N149). Found in the pixels and in the numbers:
    //   * DIRTY READS DIRTY: each dirty device as a job brings it (the gunked phone, the watch's debris, the thrift watch, Grace's
    //     Day 1 camera) opens wearing its coat, whole; two frames of the same close-up, the coat drawn and hidden
    //     (DeviceGrime.LabHidden; every glow hidden in both, BenchGlow.LabHidden, so nothing else changes): inside the device's
    //     box on screen at least DirtyShare of the pixels change by more than PixelStep (the three channels' sum, of 765), and
    //     none of them turns the pink of a shader that didn't compile;
    //   * CLEAN AFTER: wiped clean by the labs' whole-coat hand (DeviceGrime.WipeAll; 8 Nov 2026: a tool's pass takes dust off
    //     only where it passes, so the hand that cleans a whole coat at once is the lab's), the coat fades and is gone within
    //     1.5 s with its child renderers and bricks freed; of the box's pixels that hold still between two frames with it drawn,
    //     under CleanShare change in the frame between them with it hidden (nothing of it lingers); and the wipe took no dirt
    //     off the spots (the device is as it was with its coat hidden: the work is still theirs).
    //     Fix round 4 (7 Nov 2026, his Mac's second run): this compared the swept device with the FIRST hidden frame, 2.5 s
    //     earlier, and failed on 1.4-4.3 % of the box with nothing of the coat drawn (0.0 %). Frames seconds apart differ for
    //     more than the coat: CafeDaylight turns the sun with the clock every 0.1 s, and Grace's camera moved 1.7 % between two
    //     frames. Now the day's light holds still for these photos (HoldTheLight, as ArrangeMode holds it for its lab's A/B
    //     frame), the coat's own pixels are told from what moved by itself (CoatOnly: drawn, hidden, drawn again), and the
    //     difference from the first hidden frame is said, not judged;
    //   * THE PLACES: 24 draws on each device's faults: every spot of a surface at a place of its own, the gaps kept, its height
    //     and its cover as authored, at least 8 different layouts; draw 0 puts every spot back; another draw of the phone
    //     photographed beside the first;
    //   * THE PRINT: the smudge's grease is the real prints on a finer mask, drawn over the coat (one queue after it).
    // DirtyShare against the Blender review (Tools/Blender/review_bench_dirt.py, the same angle, the box made the same way):
    // the coat alone changed 84 % of the phone's box, 52 % of the watch's and 33 % of Grace's camera's (its strap's loop puts
    // the mat inside the box). A coat that isn't drawn, or is drawn ten times too faint, changes almost none.
    // Fix E2 (8 Nov 2026; the director's review of run 1, §2a: the phone's coat was "a grey-mauve frost" over its glass, bezel and
    // frame, Fail): the coat's weight now follows what each part is made of (DeviceGrime.SurfaceOf): glass carries a crisp
    // sprinkle and almost no film, a hard body a light film, leather the attic dust. So the phone's and the watches' boxes change
    // by a few per cent (the specks, the lint, the light film: DirtyShare, "drawn at all"), Grace's camera's by more (her leather:
    // AtticShare). How it LOOKS is the dirt lab's to measure (DirtCheck: the glass between the marks, the specks, the bezel and
    // the frame, the prints' ridges, against his target's numbers).
    const float DirtyShare = .02f, AtticShare = .08f, CleanShare = .01f;
    const int PixelStep = 12, Draws = 24, LayoutsAtLeast = 8;
    Color32[] shot;
    int shotW, shotH;

    IEnumerator Dirt()
    {
        Note("---------- the bench's dirt (D12 A; Round 6 E) ----------");
        Check(DeviceGrime.CanDraw && !DeviceGrime.FallbackInUse, $"the dust coat's own shader draws it (\"{DeviceGrime.ShaderInUse}\"; wanted \"{DeviceGrime.ShaderName}\"{(DeviceGrime.FallbackInUse ? ": THE FALLBACK is in use, it didn't compile or is missing" : "")})");
        Check(DeviceGrime.TilesFromFiles, "the coat's three tiles are the files (Assets/Art/Grime/Resources/Grime: Dust_Fine, Lint, Grime_Tint), not a stand-in");
        Check(GrimeSpot.PrintsLoaded && GrimeSpot.PatchesLoaded, "the spots' pictures are in (Assets/Art/Grime/Resources/Grime: Fingerprint_1..3, Dust_Patch_1..2, Grime_Caked_1..2)");
        yield return DirtyDevice(Phone, "phone-gunked", new[] { "gunk", "charge" }, 1);
        yield return DirtyDevice(Watch, "watch-debris", new[] { "debris" }, 1);
#if UNITY_EDITOR
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ThriftWatchPath) != null) yield return DirtyDevice(ThriftWatchPath, "thrift-watch", null, 1);
        else Note($"the thrift watch ({ThriftWatchPath}) isn't in this project yet: its dirt is left out");
#endif
        // Grace's camera: her story's lens and film path stay where they were authored (it has no places); its coat is checked.
        yield return DirtyDevice(Camera_, "grace-camera-day-1", null, 1);
        yield return Places(Phone, "phone-gunked", new[] { "gunk", "charge" });
        yield return Places(Watch, "watch-debris", new[] { "debris" });
        yield return Places(Watch, "watch-seized", new[] { "seiz", "spring" });
#if UNITY_EDITOR
        if (AssetDatabase.LoadAssetAtPath<GameObject>(ThriftWatchPath) != null) yield return Places(ThriftWatchPath, "thrift-watch", (string[])null);
#endif
    }

    IEnumerator DirtyDevice(string path, string name, string[] faultWords, int draw)
    {
        GameObject device = Make(path, out JobBase job, faultWords, draw);
        if (device == null || job == null) yield break;
        yield return Frames(2);
        view.SetFirstPerson(false);
        yield return AfterBlend();
        bool opened = inspector.BeginInspection(job);
        Check(opened, $"{name}: the close-up opens on it");
        if (!opened) { Cleanup(device, job); yield break; }
        yield return AfterBlend();
        DeviceGrime coat = DeviceGrime.Of(job);
        yield return Await(() => coat != null && coat.Built && coat.Coats > 0, 3f);
        Check(coat != null && coat.Whole && coat.Built && coat.Coats > 0 && coat.Unreadable == 0,
            $"{name}: it wears its dust coat, whole ({(coat != null ? $"{coat.Coats} part(s) coated as child renderers, {coat.Unreadable} that can't be read (Bench outline 1 makes them readable), {coat.Points} sample points" : "no coat")})");
        GrimeSpot grease = job.GetComponentsInChildren<GrimeSpot>().FirstOrDefault(s => s.What == GrimeSpot.Kind.Smudge);
        if (grease != null)
        {
            Renderer gr = grease.GetComponent<Renderer>();
            Check(GrimeSpot.PrintsLoaded && grease.MaskFromFile && grease.MaskTexels >= GrimeSpot.SmudgeTexelsMin && gr != null && gr.sharedMaterial != null
                  && gr.sharedMaterial == GrimeSpot.SharedMaterial(GrimeSpot.Kind.Smudge) && gr.sharedMaterial.renderQueue == GrimeSpot.Queue && GrimeSpot.Queue > DeviceGrime.Queue,
                $"{name}: its smudge is real prints from the files on a {grease.MaskTexels}-texel mask, in the spots' shared grease material, drawn over the coat (queue {(gr != null && gr.sharedMaterial != null ? gr.sharedMaterial.renderQueue : 0)}, the coat's {DeviceGrime.Queue})");
        }
        if (coat == null || !coat.Whole) { Cleanup(device, job); yield break; }
        yield return Seconds(1.1f);   // past the close-up's re-measure and the cards' fade
        BenchGlow.LabHidden = true;   // in every frame below: the outline breathes, and only the coat may change
        HoldTheLight(true);           // fix round 4: and the day's light holds still (the sun turns with the clock)
        yield return Frames(3);
        Rect box = OnScreen(job);
        yield return Photo($"dirt-{name}-1-dirty");
        yield return Shot();
        Color32[] dirty = shot;
        int w = shotW, h = shotH;
        DeviceGrime.LabHidden = true;
        yield return Frames(2);
        yield return Shot();
        Color32[] hidden = shot;
        float hiddenAt = Time.realtimeSinceStartup;
        DeviceGrime.LabHidden = false;
        PixelDiff reads = Compare(dirty, hidden, w, h, box);
        SaveDiff(dirty, hidden, w, h, box, Path.Combine(folder, $"dirt-{name}-1-coat-diff.png"));
        float atLeast = path == Camera_ ? AtticShare : DirtyShare;
        Check(reads.counted > 0 && reads.share >= atLeast && reads.pink == 0,
            $"{name}: dirty reads dirty: the coat drawn and hidden, {reads.share:P1} of its box's pixels change by more than {PixelStep} " +
            $"(at least {atLeast:P0}: {(path == Camera_ ? "her leather's attic dust" : "a sprinkle on the glass")}; box {Px(box)}), {reads.pink} turn pink; " +
            $"made of: {coat.Surfaces()}");

        // Wiped clean by the labs' whole-coat hand (8 Nov 2026: in play a pass takes dust only where it passes; the hand that
        // cleans a whole coat at once is the lab's). What its spots held, to compare after.
        GrimeSpot[] spots = job.GetComponentsInChildren<GrimeSpot>();
        float[] dirtWas = spots.Select(s => s.Progress).ToArray();
        DeviceGrime.WipeAll(job);
        yield return Frames(2);
        Check(coat.Fading || coat.Gone, $"{name}: wiped clean, the coat fades out (the labs' hand: every point and every brick at once)");
        yield return Await(() => coat.Gone, 2.5f);
        float swept = coat.GoneAt >= 0f && coat.FirstWipeAt >= 0f ? coat.GoneAt - coat.FirstWipeAt : -1f;
        Check(coat.Gone && swept >= 0f && swept <= 1.5f, $"{name}: the coat is gone {swept:0.00} s after the wipe (its fade: at most 1.5 s)");
        yield return Seconds(1f);     // any dust puffs settle (they live 0.4-0.6 s)
        // Fix round 4: drawn, hidden, drawn again, so what the coat leaves is told from what moves by itself (CoatOnly).
        yield return Shot();
        Color32[] after = shot;
        DeviceGrime.LabHidden = true;
        yield return Frames(2);
        yield return Shot();
        Color32[] afterHidden = shot;
        float afterAt = Time.realtimeSinceStartup;
        DeviceGrime.LabHidden = false;
        yield return Frames(2);
        yield return Shot();
        Color32[] afterAgain = shot;
        CoatShare lingers = CoatOnly(after, afterHidden, afterAgain, w, h, box);
        Check(coat.Coats == 0 && coat.Pending == 0 && lingers.counted > 0 && lingers.moved < .5f && lingers.share < CleanShare,
            $"{name}: clean after: nothing of the coat is left to draw ({coat.Coats} mesh(es) kept) and nothing of it lingers on screen " +
            $"({lingers.share:P1} of the box changes with it hidden, against both frames with it drawn either side; under {CleanShare:P0}; " +
            $"{lingers.moved:P1} moved by itself between those two, under half)");
        int asDirty = 0;
        for (int i = 0; i < spots.Length; i++)
            if (spots[i] != null && !spots[i].IsClean && Mathf.Abs(spots[i].Progress - dirtWas[i]) < 1e-4f) asDirty++;
        Check(spots.Length > 0 && asDirty == spots.Length,
            $"{name}: ...and the wipe took no dirt off its spots, so the device is as it was with its coat hidden ({asDirty} of {spots.Length} spot(s) as dirty as before)");
        // The first hidden frame came seconds before: frames that far apart differ for more than the coat (his Mac's second run,
        // 1.4-4.3 % with the light moving), so this is said, not judged; the two checks above are the judgement.
        PixelDiff sinceFirst = Compare(afterHidden, hidden, w, h, box);
        Note($"{name}: with its coat hidden, the swept device differs from the first hidden frame in {sinceFirst.share:P1} of the box " +
             $"({afterAt - hiddenAt:0.0} s apart, the light held): said, not judged");
        yield return Photo($"dirt-{name}-2-swept");
        if (path == Phone)
        {
            // Another job's phone: the same fault at another draw (his N149), photographed beside the first.
            var definition = job.GetComponent<DeviceDefinition>();
            int index = FaultIndex(definition, faultWords);
            definition.ApplyFault(index, draw + 1);
            yield return Frames(3);
            Note($"{name}: draw {draw + 1} puts its spots at " + string.Join(", ", job.GetComponentsInChildren<GrimeSpot>().Select(s => s.Place != null ? s.Place.ToString() : s.name + " (authored)")));
            yield return Photo($"dirt-{name}-3-another-job-another-draw");
        }
        BenchGlow.LabHidden = false;
        HoldTheLight(false);
        Cleanup(device, job);
        yield return AfterBlend();
    }

    // The day's light held still while a device's dirt is photographed (fix round 4, 7 Nov 2026): CafeDaylight turns the sun
    // with the clock every 0.1 s, so frames seconds apart differ in their light. ArrangeMode's way (its HoldTheLight, kept for
    // its lab's A/B frame): the hour, the moon and the lamps as they were, the hour then held; given back as they were.
    CafeDaylight daylight;
    bool lightHeld;
    float? hourWas;
    float moonWas, lampsWas = 1f;

    void HoldTheLight(bool on)
    {
        if (on == lightHeld) return;
        if (on)
        {
            if (daylight == null) daylight = FindAnyObjectByType<CafeDaylight>();
            if (daylight == null) return;   // no café light in this scene: nothing turns it
            hourWas = daylight.HourOverride;
            moonWas = daylight.MoonStrength;
            lampsWas = daylight.InteriorLampScale;
            DayClock clock = daylight.clock != null ? daylight.clock : DayClock.Instance;
            float hour = hourWas.HasValue ? hourWas.Value : clock != null ? clock.CurrentHour : 9f;
            daylight.SetNight(hour, moonWas, lampsWas);
            lightHeld = true;
            return;
        }
        if (daylight != null) daylight.SetNight(hourWas, moonWas, lampsWas);
        lightHeld = false;
    }

    // 24 draws of a fault's spots, by the numbers (no camera needed): each spot of a surface with places at a place of its own,
    // the gaps kept, on its own surface's plane (its height as authored) and under its cover as authored; layouts that differ;
    // draw 0 puts every spot back where the prefab had it.
    IEnumerator Places(string path, string name, string[] faultWords)
    {
        GameObject device = Make(path, out JobBase job, faultWords, 0);
        if (device == null || job == null) yield break;
        yield return Frames(2);
        var definition = job.GetComponent<DeviceDefinition>();
        int index = FaultIndex(definition, faultWords);
        GrimeSpot[] spots = job.GetComponentsInChildren<GrimeSpot>();
        var authored = spots.ToDictionary(s => s, s => s.transform.localPosition);
        var covered = spots.ToDictionary(s => s, s => s.CoveredBy != null);
        int placed = 0, surfaced = 0, offPlane = 0, coverChanged = 0, shared = 0, crowded = 0, offDevice = 0;
        string firstOff = "";
        var layouts = new HashSet<string>();
        for (int k = 1; k <= Draws; k++)
        {
            definition.ApplyFault(index, k);
            Physics.SyncTransforms();
            var bySurface = spots.Where(s => SpotPlaces.SurfaceOf(s).Length > 0).GroupBy(SpotPlaces.SurfaceOf);
            foreach (IGrouping<string, GrimeSpot> group in bySurface)
            {
                GrimeSpot[] on = group.ToArray();
                for (int i = 0; i < on.Length; i++)
                {
                    surfaced++;
                    if (on[i].Place != null) placed++;
                    if (Mathf.Abs(on[i].transform.localPosition.y - authored[on[i]].y) > 1e-5f) offPlane++;
                    if ((on[i].CoveredBy != null) != covered[on[i]]) coverChanged++;
                    if (!OnTheDevice(on[i], job)) { offDevice++; if (firstOff.Length == 0) firstOff = $"{on[i].name} at {on[i].Place}, draw {k}"; }
                    for (int j = i + 1; j < on.Length; j++)
                    {
                        Vector3 a = on[i].transform.localPosition, c = on[j].transform.localPosition;
                        float apart = new Vector2(a.x - c.x, a.z - c.z).magnitude;
                        if (on[i].Place != null && on[i].Place == on[j].Place) shared++;
                        if (apart < BenchRules.SpotGapShare * (on[i].Radius + on[j].Radius) - 1e-4f) crowded++;
                    }
                }
            }
            layouts.Add(string.Join(";", spots.Select(s => $"{s.transform.localPosition.x * 1000f:0.0},{s.transform.localPosition.z * 1000f:0.0}")));
            yield return null;
        }
        Check(surfaced > 0 && placed == surfaced && shared == 0 && crowded == 0,
            $"{name}: {Draws} draws: every spot at a place drawn for it ({placed} of {surfaced}), never two on one place ({shared}), the gaps kept ({crowded} too close)");
        Check(offPlane == 0 && coverChanged == 0 && offDevice == 0,
            $"{name}: ...each on its own surface: its height as authored ({offPlane} off it), under its cover as authored ({coverChanged} changed), " +
            $"the device's own solid under its middle within 3 mm ({offDevice} over nothing{(firstOff.Length > 0 ? ": first " + firstOff : "")})");
        Check(layouts.Count >= LayoutsAtLeast, $"{name}: ...and the draws differ: {layouts.Count} different layouts in {Draws} (at least {LayoutsAtLeast}; his N149)");
        definition.ApplyFault(index, 0);
        int home = spots.Count(s => (s.transform.localPosition - authored[s]).sqrMagnitude < 1e-10f && s.Place == null);
        Check(home == spots.Length, $"{name}: draw 0 puts every spot back where the prefab had it ({home} of {spots.Length})");
        Cleanup(device, job);
        yield return Frames(2);
    }

    // Something of the device's own solid (not a spot's slab) lies under the spot's middle, within 3 mm along its facing: a place
    // drawn off the glass's edge, or past the watch's case, lies over nothing. (The colliders are the pieces' solids, near enough:
    // the watch's case boxes stop 2 mm short of the movement's plate, so 3 mm, not a hair.)
    static readonly RaycastHit[] underHits = new RaycastHit[16];

    static bool OnTheDevice(GrimeSpot spot, JobBase job)
    {
        Vector3 n = spot.Normal, from = spot.Centre + n * .004f;
        int count = Physics.RaycastNonAlloc(from, -n, underHits, .007f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider c = underHits[i].collider;
            if (c != null && c.transform.IsChildOf(job.transform) && c.GetComponentInParent<GrimeSpot>() == null) return true;
        }
        return false;
    }

    static int FaultIndex(DeviceDefinition definition, string[] words)
    {
        if (definition == null || definition.faults == null || definition.faults.Length == 0) return -1;
        if (words == null || words.Length == 0) return 0;
        for (int i = 0; i < definition.faults.Length; i++)
        {
            string d = (definition.faults[i]?.description ?? "").ToLowerInvariant();
            foreach (string word in words) if (d.Contains(word)) return i;
        }
        return -1;
    }

    // The frame as the player sees it (the Game view), into `shot`.
    IEnumerator Shot()
    {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        shotW = t.width;
        shotH = t.height;
        shot = t.GetPixels32();
        Destroy(t);
    }

    struct PixelDiff { public float share; public int pink, counted; }

    // Inside the box (screen pixels, y up as the capture's rows): the share of pixels whose three channels move by more than
    // PixelStep between the two frames, and how many of those are the missing-shader pink in the first.
    static PixelDiff Compare(Color32[] a, Color32[] b, int w, int h, Rect box)
    {
        var d = new PixelDiff();
        if (a == null || b == null || a.Length != b.Length || a.Length != w * h || box.width <= 0f) return d;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(box.xMin), 0, w - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(box.xMax), 0, w - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(box.yMin), 0, h - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(box.yMax), 0, h - 1);
        int changed = 0;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = y * w + x;
                d.counted++;
                int s = Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
                if (s <= PixelStep) continue;
                changed++;
                if (a[i].r > 200 && a[i].b > 200 && a[i].g < 80) d.pink++;
            }
        d.share = d.counted > 0 ? changed / (float)d.counted : 0f;
        return d;
    }

    // The coat's own pixels in the box, whatever else moves (fix round 4, 7 Nov 2026): a pixel is the coat's when the frame
    // with it hidden differs by more than PixelStep from BOTH frames with it drawn, taken either side, while those two agree. A
    // pixel that changed between the two drawn frames moved by itself (the light, anything animated): not the coat's; its
    // share is `moved`. (A coat left drawn holds still in both drawn frames and goes in the hidden one: it is counted.)
    struct CoatShare { public float share, moved; public int counted; }

    static CoatShare CoatOnly(Color32[] drawn, Color32[] hidden, Color32[] drawnAgain, int w, int h, Rect box)
    {
        var c = new CoatShare();
        if (drawn == null || hidden == null || drawnAgain == null || drawn.Length != w * h || hidden.Length != w * h
            || drawnAgain.Length != w * h || box.width <= 0f) return c;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(box.xMin), 0, w - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(box.xMax), 0, w - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(box.yMin), 0, h - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(box.yMax), 0, h - 1);
        int coat = 0, moved = 0;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = y * w + x;
                c.counted++;
                if (ChannelStep(drawn[i], drawnAgain[i]) > PixelStep) { moved++; continue; }
                if (ChannelStep(drawn[i], hidden[i]) > PixelStep && ChannelStep(drawnAgain[i], hidden[i]) > PixelStep) coat++;
            }
        c.share = c.counted > 0 ? coat / (float)c.counted : 0f;
        c.moved = c.counted > 0 ? moved / (float)c.counted : 0f;
        return c;
    }

    // Two pixels apart: the three channels' sum (of 765), as Compare measures it.
    static int ChannelStep(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

    // The two frames' difference inside the box as a picture: white where the coat changed the pixel, black elsewhere.
    static void SaveDiff(Color32[] a, Color32[] b, int w, int h, Rect box, string file)
    {
        if (a == null || b == null || a.Length != b.Length || a.Length != w * h) return;
        var diff = new Texture2D(w, h, TextureFormat.RGB24, false);
        var px = new Color32[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            int x = i % w, y = i / w;
            bool inBox = x >= box.xMin && x <= box.xMax && y >= box.yMin && y <= box.yMax;
            int s = Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
            px[i] = s > PixelStep ? new Color32(255, 255, 255, 255) : inBox ? new Color32(40, 40, 48, 255) : new Color32(0, 0, 0, 255);
        }
        diff.SetPixels32(px);
        diff.Apply(false);
        try { File.WriteAllBytes(file, diff.EncodeToPNG()); }
        catch (Exception e) { Debug.Log("[Bench view check] couldn't save " + file + ": " + e.Message); }
        Destroy(diff);
    }

    // The controller at the bench (agreed 12 Oct): A uses, as RT does, and never takes the device away; X picks it up and
    // steps back.
    IEnumerator PadButtons()
    {
        Note("---------- the controller ----------");
        GameObject device = Make(Phone, out JobBase job);
        if (device == null || job == null) yield break;
        carry.TryPickUp(job);
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Seconds(.8f);
        bench.Interact(interactor);
        yield return Seconds(.6f);
        PlugInPad("Bench view check pad");
        PadHold(new GamepadState { leftStick = new Vector2(.6f, 0f) });   // a touch of the stick: the pad is what's in hand
        yield return Frames(4);
        PadRelease();
        yield return Frames(4);
        bool opened = inspector.BeginInspection(job);
        Check(opened, "pad: the close-up opens on a phone");
        if (!opened) { Cleanup(device, job); yield break; }
        yield return AfterBlend();
        yield return Seconds(.3f);
        Check(PadInput.UsingPad, "pad: the game sees the controller in hand");
        yield return Frames(12);
        // 19 Oct: the keys are icons (sprite tags), looked for in the rich text with the card's own helpers; the words after
        // them in the plain text. Never a bracketed button word.
        string rich = BenchCards.HeldControlsText ?? "", controls = Plain(rich);
        Check(LineHas(rich, "Move your hand", ControlHints.BenchHandStick) && LineHas(rich, "Turn it a quarter", ControlHints.BenchTurnStick)
              && LineHas(rich, "Flip it over", ControlHints.Flip) && LineHas(rich, "Pick it up", ControlHints.TakeFromBench) && !rich.Contains("["),
            $"pad: the controls card names the sticks, the flip key and the pick-up key (as icons, through ControlHints): \"{controls}\"");
        yield return Photo("pad-1-controls-card");

        // The stick swap (GameSettings.SwapBenchSticks, 12 Oct), in the card's words; the sticks themselves are Bench 3's.
        // The card must change with the setting (unless the player already had the sticks swapped), and name the hand's stick
        // through the same helper the card uses.
        string unswapped = rich;
        swapWas = GameSettings.SwapBenchSticks;
        swapTouched = true;
        GameSettings.SwapBenchSticks = true;
        yield return Seconds(.35f);   // the cards refresh every 0.15 s
        rich = BenchCards.HeldControlsText ?? "";
        controls = Plain(rich);
        Check((swapWas || rich != unswapped) && LineHas(rich, "Move your hand", ControlHints.BenchHandStick) && LineHas(rich, "Turn it a quarter", ControlHints.BenchTurnStick),
            $"pad: with the sticks swapped the card changes and says the hand's stick moves the hand and the other turns it: \"{controls}\"");
        yield return Photo("pad-1b-controls-card-sticks-swapped");
        GameSettings.SwapBenchSticks = swapWas;
        yield return Seconds(.35f);
        rich = BenchCards.HeldControlsText ?? "";
        controls = Plain(rich);
        Check(LineHas(rich, "Move your hand", ControlHints.BenchHandStick),
            $"pad: the setting put back as it was ({(swapWas ? "swapped" : "not swapped")}), the card follows: \"{controls}\"");
        yield return PadPress(GamepadButton.South);
        yield return Seconds(.3f);
        Check(inspector.IsHoldingItem && inspector.FocusedItem == job && !carry.Contains(job), "pad: A uses and leaves the phone in the close-up");
        Note("pad: X taking it away is the Stations lab's (it needs a customer's device: nobody owns this one)");
        PadRelease();
        yield return AfterBlend();
        Cleanup(device, job);
    }

    // ---------- the upgraded tools on the rest, bought and not bought (2 Nov 2026, Round 2) ----------
    // His playtest of 1 Nov (N162, F2416): he bought the Magnetic Driver and the Wide Brush twice, and on Day 4 the rest looked
    // the same. Each tool upgrade's level is a different tool on the rest now (UpgradedToolLook, ToolPickup). With a phone's
    // close-up open, the levels are set as a save restores them (UpgradeManager.SetLevel): nothing bought, one level of each,
    // and everything. At each: each tool shows its level's model, lies at home on its seat, is picked and ringed by a box that
    // holds what it draws; the mat's places and the tools are in view and clear of the HUD's zones and of the device (Places);
    // nothing on the mat sits on anything else (Overlaps: the wider brush overhangs the rest's edge a little). Bench 11 buys
    // them through the purchase itself. The levels are put back after (and in Restore).
    IEnumerator UpgradedRest()
    {
        Note("---------- the upgraded tools on the rest ----------");
        UpgradeManager upgrades = UpgradeManager.Instance;
        driverUpgrade = upgrades != null && upgrades.Catalogue != null ? upgrades.Catalogue.FirstOrDefault(d => d != null && d.type == UpgradeType.ScrewSpeed) : null;
        brushUpgrade = upgrades != null && upgrades.Catalogue != null ? upgrades.Catalogue.FirstOrDefault(d => d != null && d.type == UpgradeType.ScrubSpeed) : null;
        ToolPickup driver = RestTool(ToolType.Screwdriver), brush = RestTool(ToolType.Brush);
        Check(driverUpgrade != null && brushUpgrade != null && driver != null && brush != null,
            "upgrades: the Shop sells the Magnetic Driver and the Wide Brush, and the rest holds a modelled driver and brush");
        if (driverUpgrade == null || brushUpgrade == null || driver == null || brush == null) yield break;
        driverLevelWas = upgrades.LevelOf(driverUpgrade);
        brushLevelWas = upgrades.LevelOf(brushUpgrade);

        GameObject device = Make(Phone, out JobBase job);
        if (device == null || job == null) yield break;
        carry.TryPickUp(job);
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Seconds(.8f);
        bench.Interact(interactor);
        yield return Seconds(.6f);
        view.SetFirstPerson(false);
        yield return AfterBlend();
        bool opened = inspector.BeginInspection(job);
        Check(opened, "upgrades: the close-up opens on a phone");
        if (!opened) { Cleanup(device, job); yield break; }
        yield return AfterBlend();
        yield return Seconds(1.1f);

        var states = new[] { (0, 0, "nothing bought"), (1, 1, "one level of each"), (driverUpgrade.MaxLevel, brushUpgrade.MaxLevel, "everything bought") };
        for (int s = 0; s < states.Length; s++)
        {
            var (driverLevel, brushLevel, label) = states[s];
            upgrades.SetLevel(driverUpgrade, driverLevel);
            upgrades.SetLevel(brushUpgrade, brushLevel);
            yield return Frames(3);
            ToolShows(driver, driverLevel, label);
            ToolShows(brush, brushLevel, label);
            Places("phone", "upgrades, " + label, job);
            Overlaps("phone, upgrades " + label, job);
            yield return Photo($"upgrades-{s}-{label.Replace(' ', '-')}");
        }

        upgrades.SetLevel(driverUpgrade, driverLevelWas);
        upgrades.SetLevel(brushUpgrade, brushLevelWas);
        inspector.CancelInspection();
        yield return AfterBlend();
        Cleanup(device, job);
        yield return Frames(3);
    }

    static ToolPickup RestTool(ToolType type) =>
        FindObjectsByType<ToolPickup>(FindObjectsInactive.Exclude).FirstOrDefault(t => t != null && t.tool == type && !t.IsStandIn);

    // A tool at a level: its model (its own at 0), at home on its seat, its pick box holding every corner it draws; the brush bends.
    void ToolShows(ToolPickup tool, int level, string label)
    {
        string want = UpgradedToolLook.ModelName(tool.tool, level);
        Mesh expected = null;
        bool found = want != null && UpgradedToolLook.TryLoad(want, out expected, out _);
        Mesh shown = tool.ShownMesh;
        bool model = want == null ? tool.LookShown == null : found && tool.LookShown == want && shown == expected;
        Pose home = tool.HomePose;
        float off = (tool.transform.position - home.position).magnitude, turn = Quaternion.Angle(tool.transform.rotation, home.rotation);
        bool atHome = !tool.InHand && !tool.Returning && off < .0005f && turn < .5f;
        Bounds box = tool.RestBox;
        box.Expand(.004f);
        bool holds = true;
        Quaternion unturn = Quaternion.Inverse(tool.transform.rotation);
        foreach (Renderer r in tool.GetComponentsInChildren<Renderer>())
        {
            if (!DeviceBounds.Counts(r) || r.GetComponent<BenchOutlineHull>() != null) continue;
            MeshFilter filter = r.GetComponent<MeshFilter>();
            Mesh mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh : filter != null ? filter.sharedMesh : null;
            if (mesh == null) continue;
            foreach (Vector3 corner in Corners(mesh.bounds))
                holds &= box.Contains(unturn * (r.transform.TransformPoint(corner) - tool.transform.position));
        }
        Check(model && atHome && holds,
            $"upgrades, {label}: the {tool.displayName} shows {want ?? "its own model"} ({(shown != null ? shown.name : "no mesh")}" +
            $"{(model ? "" : found || want == null ? ", NOT that model" : ", its model isn't in Resources/BenchTools: run Bench tools 2")}), " +
            $"at home on its seat ({off * 1000f:0.00} mm, {turn:0.00}°), picked by a box {box.size.x * 1000f - 8f:0.0} mm across that " +
            $"{(holds ? "holds" : "does NOT hold")} what it draws");
        if (tool.tool == ToolType.Brush) Check(tool.BendKeyFound, $"upgrades, {label}: the brush it shows bends (its Bend key)");
    }

    static IEnumerable<Vector3> Corners(Bounds b)
    {
        for (int i = 0; i < 8; i++) yield return b.center + Vector3.Scale(b.extents, Sign(i));
    }

    void Cleanup(GameObject device, JobBase job)
    {
        if (inspector.IsHoldingItem) inspector.CancelInspection();
        if (job != null) foreach (DropSpot spot in FindObjectsByType<DropSpot>()) spot.Release(job);
        Destroy(device);   // a carried one leaves Ace's hands with it (PlayerCarry forgets what's gone)
        made.Remove(device);
    }

    // The mat's places this device's pieces may use and the tools on the rest (§6): in the frame, outside U1-U5, and not under
    // the device (the camera's line to each one's middle meets the device nowhere before it). The cups are the ones the slot
    // rule gives its screws (clear of all four of its resting quarter turns by 6 mm, in order); the pad its fresh part lies on
    // (or both while none is out); the wells when it has a cover; the old-parts tray's slots when it has a part to replace.
    void Places(string name, string when, JobBase job)
    {
        Camera cam = Camera.main;
        BenchStage stage = BenchStage.Instance;
        if (cam == null || stage == null) return;
        var places = new List<(string what, Vector3 at)>();
        int screws = job.GetComponentsInChildren<Screw>().Length;
        foreach (GameObject loose in job.LooseParts) if (loose != null) screws += loose.GetComponentsInChildren<Screw>().Length;
        if (screws > 0 && stage.FootprintOf(job, out BenchRules.MatBox device) && stage.cups != null)
        {
            int taken = 0;
            foreach (Transform cup in stage.cups)
            {
                if (cup == null || taken >= screws) continue;
                Vector2 mm = stage.WorldToMat(cup.position);
                if (!BenchRules.ClearOfDevice(new BenchRules.MatBox(mm.x, mm.y, 9f, 9f), device)) continue;
                places.Add((cup.name, cup.position));
                taken++;
            }
            Check(taken >= Mathf.Min(screws, 6), $"{name}, {when}: the slot rule finds a cup for each of its {screws} screws ({taken})");
        }
        bool cover = job.GetComponentsInChildren<RemovablePart>(true).Length > 0;
        if (cover)
        {
            if (stage.wellSmall != null) places.Add((stage.wellSmall.name, stage.wellSmall.position));
            if (stage.wellLarge != null) places.Add((stage.wellLarge.name, stage.wellLarge.position));
        }
        ReplaceablePart part = job.GetComponentInChildren<ReplaceablePart>();
        if (part != null)
        {
            Transform pad = part.Fresh != null ? stage.PlaceOf(part.Fresh) : null;
            if (pad != null) places.Add((pad.name, pad.position));
            else
            {
                if (stage.padSmall != null) places.Add((stage.padSmall.name, stage.padSmall.position));
                if (stage.padLarge != null) places.Add((stage.padLarge.name, stage.padLarge.position));
            }
            if (stage.scrapSlots != null) foreach (Transform slot in stage.scrapSlots) if (slot != null) places.Add((slot.name, slot.position));
        }
        foreach (ToolPickup tool in FindObjectsByType<ToolPickup>(FindObjectsInactive.Exclude))
            if (!tool.InHand && !tool.IsStandIn) places.Add((tool.displayName, tool.transform.position + tool.transform.rotation * tool.RestBox.center));

        var bad = new List<string>();
        int w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
        foreach (var (what, at) in places)
        {
            Vector3 s = cam.WorldToScreenPoint(at);
            if (s.z <= 0f || s.x < 0f || s.y < 0f || s.x > w || s.y > h) { bad.Add(what + " off the frame"); continue; }
            BenchStageContract.Zone? zone = BenchStageContract.ZoneAt(s, w, h);
            if (zone.HasValue && zone.Value != BenchStageContract.Zone.U6) { bad.Add($"{what} under {zone.Value}"); continue; }
            if (UnderTheDevice(cam, at, job)) bad.Add(what + " under the device");
        }
        Rect outline = OnScreen(job);
        Check(bad.Count == 0, $"{name}, {when}: its {places.Count} places and the tools in view, clear of the HUD's zones and of the device " +
                              $"(the device {Px(outline)}){(bad.Count > 0 ? ": " + string.Join(", ", bad) : "")}");
    }

    // The camera's line to a place meets the device before it does.
    static bool UnderTheDevice(Camera cam, Vector3 at, JobBase job)
    {
        Vector3 from = cam.transform.position, to = at - from;
        float length = to.magnitude;
        foreach (RaycastHit hit in Physics.RaycastAll(from, to / length, length - .002f, ~0, QueryTriggerInteraction.Ignore))
            if (hit.collider != null && hit.collider.transform.IsChildOf(job.transform)) return true;
        return false;
    }

    // ---------- nothing on the mat sits on anything else (1 Nov 2026; the header) ----------
    // As its close-up opens, the layout's pieces where BenchStage put them for this device: the old-parts tray (its drawn
    // meshes), the new-part pad (Art's 80 x 166 mm, x 90..170, y -82..84, about its Pad_Large empty), the tool rest (its drawn
    // meshes, the tools on it included) and the device as it lies (each of its colliders: its solids, not its straps or its
    // tag). In plan, on the mat (mm), no two overlap by more than half a millimetre; on screen, the tray's box and the pad's
    // don't touch (what he saw: the tray's corner on the pad). Each pair's gap is reported.
    const float OverlapSlackMm = .5f;
    static readonly Rect PadArt = Rect.MinMaxRect(90f, -82f, 170f, 84f);
    static readonly Vector2 PadLargeArt = new Vector2(130f, 0f);

    void Overlaps(string name, JobBase job)
    {
        BenchStage stage = BenchStage.Instance;
        Camera cam = Camera.main;
        if (stage == null || cam == null) { Check(false, $"{name}: the stage and the camera are there to measure the layout"); return; }
        var trayCorners = DrawnCorners(stage.scrapTray);
        var restCorners = DrawnCorners(stage.toolRest);
        Vector2 padAt = stage.padLarge != null ? stage.WorldToMat(stage.padLarge.position) : PadLargeArt;
        Rect pad = new Rect(PadArt.position + (padAt - PadLargeArt), PadArt.size);
        var padCorners = new List<Vector3>();
        foreach (Vector2 c in new[] { new Vector2(pad.xMin, pad.yMin), new Vector2(pad.xMax, pad.yMin), new Vector2(pad.xMin, pad.yMax), new Vector2(pad.xMax, pad.yMax) })
            padCorners.Add(stage.MatToWorld(c, BenchStage.MatTop + .0003f));
        if (trayCorners.Count == 0 || restCorners.Count == 0)
        {
            Check(false, $"{name}: the old-parts tray and the tool rest are drawn, to measure ({trayCorners.Count / 8} tray mesh(es), {restCorners.Count / 8} rest mesh(es))");
            return;
        }
        Rect tray = PlanOf(stage, trayCorners), rest = PlanOf(stage, restCorners);
        var solids = new List<Rect>();
        foreach (List<Vector3> box in SolidBoxes(job)) solids.Add(PlanOf(stage, box));

        var over = new List<string>();
        var gaps = new List<string>();
        void Pair(string a, Rect ra, string b, Rect rb)
        {
            float g = PlanGap(ra, rb, out float ox, out float oy);
            if (ox > OverlapSlackMm && oy > OverlapSlackMm) over.Add($"{a} on {b} ({ox:0} x {oy:0} mm)");
            else gaps.Add($"{a} - {b} {g:0.0} mm");
        }
        Pair("the tray", tray, "the new-part pad", pad);
        Pair("the tray", tray, "the tool rest", rest);
        Pair("the tool rest", rest, "the new-part pad", pad);
        // The device: its nearest solid to each piece (one overlapping solid is enough to fail).
        foreach (var (what, piece) in new[] { ("the tray", tray), ("the new-part pad", pad), ("the tool rest", rest) })
        {
            float best = float.PositiveInfinity, worstX = 0f, worstY = 0f;
            bool on = false;
            foreach (Rect s in solids)
            {
                float g = PlanGap(s, piece, out float ox, out float oy);
                if (ox > OverlapSlackMm && oy > OverlapSlackMm) { on = true; worstX = Mathf.Max(worstX, ox); worstY = Mathf.Max(worstY, oy); }
                best = Mathf.Min(best, g);
            }
            if (on) over.Add($"the {name} on {what} ({worstX:0} x {worstY:0} mm)");
            else if (solids.Count > 0) gaps.Add($"the {name} - {what} {best:0.0} mm");
        }
        BenchLayout layout = DeviceDefinition.LayoutOf(job);
        Check(over.Count == 0 && solids.Count > 0,
            $"{name}: in plan the tray at ({layout.scrapTray.x:0}, {layout.scrapTray.y:0}), the new-part pad, the tool rest at ({layout.toolRestCentreX:0}, {layout.toolRestCentreY:0}) " +
            $"and the {name} as it lies ({solids.Count} solid(s)) are clear of each other" +
            (over.Count > 0 ? ": " + string.Join("; ", over) + (BenchLayout.ForKind(Kind(name)).SamePlaceAs(layout) ? "" : " (its prefab isn't on today's layout: run Bench 7, which writes it)") : "") +
            $" [{string.Join("; ", gaps)}]");

        // As the camera sees it: the tray's box on screen and the pad's.
        Rect trayPx = ScreenBox(cam, trayCorners), padPx = ScreenBox(cam, padCorners);
        bool touch = trayPx.Overlaps(padPx);
        float gapX = Mathf.Max(padPx.xMin - trayPx.xMax, trayPx.xMin - padPx.xMax), gapY = Mathf.Max(padPx.yMin - trayPx.yMax, trayPx.yMin - padPx.yMax);
        Check(!touch, $"{name}: on screen the tray's box ({Px(trayPx)}) doesn't touch the new-part pad's ({Px(padPx)}; {Mathf.Max(gapX, gapY):0} px apart)");
    }

    // The device's kind for its layout preset, from this check's own names.
    static string Kind(string name) => name.StartsWith("watch") ? "watch" : name.StartsWith("grace-camera") ? "camera" : "phone";

    // How far apart two boxes are on the mat (mm; negative inside each other), and how much they overlap along x and y.
    static float PlanGap(Rect a, Rect b, out float ox, out float oy)
    {
        ox = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
        oy = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
        return Mathf.Max(-ox, -oy);
    }

    // Each drawn mesh under a piece of the stage: the 8 corners of its own box, turned with it (Bench 9's measure). Not an
    // outline's hull, particles, lines, sprites or words.
    static List<Vector3> DrawnCorners(Transform root)
    {
        var corners = new List<Vector3>();
        if (root == null) return corners;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || r is SpriteRenderer) continue;
            if (r.GetComponent<BenchOutlineHull>() != null || r.GetComponent<TMPro.TMP_Text>() != null) continue;
            Mesh mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh : r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
            if (mesh == null) continue;
            AddCorners(mesh.bounds, r.transform, corners);
        }
        return corners;
    }

    // The device's solids as it lies: each enabled, solid collider (not a trigger, not under its job tag, not a loose piece
    // of it), the 8 corners of its own box. Straps and other soft parts have none, so they never count.
    static List<List<Vector3>> SolidBoxes(JobBase job)
    {
        var boxes = new List<List<Vector3>>();
        foreach (Collider c in job.GetComponentsInChildren<Collider>())
        {
            if (!c.enabled || c.isTrigger || c.GetComponentInParent<JobMarker>(true) != null || c.GetComponentInParent<LoosePart>() != null) continue;
            var corners = new List<Vector3>();
            switch (c)
            {
                case BoxCollider box: AddCorners(new Bounds(box.center, box.size), c.transform, corners); break;
                case SphereCollider ball: AddCorners(new Bounds(ball.center, Vector3.one * ball.radius * 2f), c.transform, corners); break;
                case CapsuleCollider capsule:
                {
                    Vector3 size = Vector3.one * capsule.radius * 2f;
                    size[Mathf.Clamp(capsule.direction, 0, 2)] = Mathf.Max(capsule.height, capsule.radius * 2f);
                    AddCorners(new Bounds(capsule.center, size), c.transform, corners);
                    break;
                }
                case MeshCollider meshCollider when meshCollider.sharedMesh != null: AddCorners(meshCollider.sharedMesh.bounds, c.transform, corners); break;
                default:
                {
                    Bounds w = c.bounds;
                    for (int i = 0; i < 8; i++) corners.Add(w.center + Vector3.Scale(w.extents, Sign(i)));
                    break;
                }
            }
            boxes.Add(corners);
        }
        return boxes;
    }

    static void AddCorners(Bounds local, Transform t, List<Vector3> into)
    {
        for (int i = 0; i < 8; i++) into.Add(t.TransformPoint(local.center + Vector3.Scale(local.extents, Sign(i))));
    }

    static Vector3 Sign(int i) => new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);

    // World points as one box on the mat, in Art's millimetres.
    static Rect PlanOf(BenchStage stage, List<Vector3> points)
    {
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        foreach (Vector3 p in points)
        {
            Vector2 mm = stage.WorldToMat(p);
            x0 = Mathf.Min(x0, mm.x); y0 = Mathf.Min(y0, mm.y); x1 = Mathf.Max(x1, mm.x); y1 = Mathf.Max(y1, mm.y);
        }
        return points.Count == 0 ? default : Rect.MinMaxRect(x0, y0, x1, y1);
    }

    // World points as one box on the screen, in pixels (those in front of the camera).
    static Rect ScreenBox(Camera cam, List<Vector3> points)
    {
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        foreach (Vector3 p in points)
        {
            Vector3 s = cam.WorldToScreenPoint(p);
            if (s.z <= 0f) continue;
            x0 = Mathf.Min(x0, s.x); y0 = Mathf.Min(y0, s.y); x1 = Mathf.Max(x1, s.x); y1 = Mathf.Max(y1, s.y);
        }
        return x1 < x0 ? default : Rect.MinMaxRect(x0, y0, x1, y1);
    }

    // Anything of a device drawn on screen (its solid parts' corners).
    static bool AnyOfItOnScreen(JobBase job)
    {
        Camera cam = Camera.main;
        if (cam == null || !Solids(job, out Bounds b)) return false;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, (i / 2) % 2 == 0 ? b.min.y : b.max.y, i / 4 == 0 ? b.min.z : b.max.z);
            Vector3 v = cam.WorldToViewportPoint(corner);
            if (v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f) return true;
        }
        return false;
    }

    // Where the device's own solid parts are in the close-up: their middle against the table point (within 5 cm), and all of
    // them on screen. The tag is left out of this count (by where it hangs), and so are sprites, lines and particles.
    void Measure(string name, string when, JobBase job)
    {
        Camera cam = Camera.main;
        if (!Solids(job, out Bounds b) || cam == null) { Check(false, $"{name}, {when}: something of it drawn to measure"); return; }
        Vector3 off = b.center - inspector.TableTop;
        int on = 0;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, (i / 2) % 2 == 0 ? b.min.y : b.max.y, i / 4 == 0 ? b.min.z : b.max.z);
            Vector3 v = cam.WorldToViewportPoint(corner);
            if (v.z > 0f && v.x >= 0f && v.x <= 1f && v.y >= 0f && v.y <= 1f) on++;
        }
        Vector3 c = cam.WorldToViewportPoint(b.center);
        bool centreOn = c.z > 0f && c.x >= 0f && c.x <= 1f && c.y >= 0f && c.y <= 1f;
        float flat = new Vector2(off.x, off.z).magnitude;
        Check(centreOn && on == 8 && flat < .05f,
            $"{name}, {when}: its middle {flat * 100f:0.0} cm from the middle of the mat, " +
            $"{(centreOn ? $"on screen at {c.x * 100f:0}% across, {c.y * 100f:0}% up" : $"OFF screen (viewport {c.x:0.00}, {c.y:0.00})")}, " +
            $"{on}/8 corners of it on screen ({b.size.x * 100f:0.0} x {b.size.y * 100f:0.0} x {b.size.z * 100f:0.0} cm; yaw {inspector.Yaw:0}, face {inspector.FaceUp:+0;-0})");
    }

    // The device's solid parts, counted here apart from the game's own measure: renderers drawn with a mesh, not under the tag.
    static bool Solids(JobBase job, out Bounds b)
    {
        b = default;
        bool any = false;
        JobMarker marker = job.GetComponentInChildren<JobMarker>(true);
        foreach (Renderer r in job.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is SpriteRenderer || r is LineRenderer || r is ParticleSystemRenderer || r is TrailRenderer) continue;
            if (marker != null && r.transform.IsChildOf(marker.transform)) continue;
            if (r.GetComponent<TMPro.TMP_Text>() != null) continue;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (!(r is SkinnedMeshRenderer) && (mf == null || mf.sharedMesh == null)) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return any;
    }

    // The device's box as it falls on the screen, in pixels.
    static Rect OnScreen(JobBase job)
    {
        Camera cam = Camera.main;
        if (cam == null || !Solids(job, out Bounds b)) return default;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3(i % 2 == 0 ? b.min.x : b.max.x, (i / 2) % 2 == 0 ? b.min.y : b.max.y, i / 4 == 0 ? b.min.z : b.max.z);
            Vector3 p = cam.WorldToScreenPoint(corner);
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    static string Px(Rect r) => $"x {r.xMin:0}-{r.xMax:0}, y {r.yMin:0}-{r.yMax:0} px";

    static string Cm(Vector3 v) => $"({v.x * 100f:0.0}, {v.y * 100f:0.0}, {v.z * 100f:0.0}) cm";

    // 20 Oct: a card line carries its key as an icon wrapped in the card's key colour (BenchCards.K: <color=…><sprite…></color>),
    // so "the key, then the words" is checked line by line: the line that says the words must hold that key's icon.
    static bool LineHas(string rich, string words, string key)
    {
        foreach (string line in (rich ?? "").Split('\n'))
            if (line.Contains(words)) return line.Contains(key);
        return false;
    }

    static string Plain(string rich) => System.Text.RegularExpressions.Regex.Replace(rich ?? "", "<[^>]+>", "").Replace("\n", " / ");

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

    protected override void Restore()
    {
        PadRelease();
        BenchCards.LabZoomTip = null;   // 7 Nov 2026: the thrift watch's step forces these for its photo
        BenchCards.LabControls = null;
        DeviceGrime.LabHidden = false;  // 7 Nov 2026 (D12 A): the dirt's photos hide the coat and the glows for a frame at a time
        BenchGlow.LabHidden = false;
        HoldTheLight(false);            // fix round 4: and hold the day's light still while they are taken
        if (swapTouched) GameSettings.SwapBenchSticks = swapWas;   // the player's setting, never the check's
        // The upgrades' levels as the check found them (UpgradedRest).
        if (UpgradeManager.Instance != null)
        {
            if (driverUpgrade != null && driverLevelWas >= 0) UpgradeManager.Instance.SetLevel(driverUpgrade, driverLevelWas);
            if (brushUpgrade != null && brushLevelWas >= 0) UpgradeManager.Instance.SetLevel(brushUpgrade, brushLevelWas);
        }
        if (inspector != null && inspector.IsHoldingItem) inspector.CancelInspection();
        foreach (GameObject g in made)
            if (g != null)
            {
                JobBase j = g.GetComponent<JobBase>();
                if (j != null) foreach (DropSpot spot in FindObjectsByType<DropSpot>()) spot.Release(j);
                Destroy(g);
            }
        if (spawner != null) spawner.enabled = spawnerWas;
    }
}
