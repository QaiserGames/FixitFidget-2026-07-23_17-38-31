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
// THE DIRT: A CHECK (8 Nov 2026, Round 6 E; his 7 Nov verdict; Fix E2 the same day, on run 1 and the director's review of it)
//
// Fixit Fidget > Bench > Dirt - a check (lab, Play Mode). His words (7 Nov): "when i was in first person mode, and i had the
// camera that had dust all over, it would lag off the camera, and when i rubbed the cloth for literally a second, it went away
// entirely, remember i just wanted more gunk on the items so that the player really uses the tools that we've given them. when
// we do little small finger prints or small dust marks, its nice, but i would like more of it, and for it to look better and for
// the game to better well optimized." The target he approved: /root/r6/targets/dirt-before-target-wiped.jpg and
// dirt-target-full.jpg (the gunked phone in the bench's close-up, dirty; the same after one pass down the middle).
//
// What it proves, from the states he plays in:
//   * THE PICTURES AND THE SHADER are in: the coat's own shader draws it (not the fallback), its three tiles and the spots'
//     pictures are the files in Assets/Art/Grime (his to replace).
//   * THE GUNK (the phone's "gunked up" job as a customer brings it, draw 1): 5-7 spots, prints and dust and the caked grime by
//     the port among them, their masks from the files; the coat whole over every part, one child renderer a part sharing the
//     part's own mesh (nothing split, nothing copied), with its sample points; what each part was taken to be made of.
//   * THE LOOK, IN NUMBERS (Fix E2; the director's review of run 1, §2a: "the glass is gone ... a grey-mauve frost ... the bezel
//     and frame are coated too ... the specks are finer and fainter, not more ... the prints have no ridges"). Two frames of the
//     close-up, the coat drawn and hidden: the glass between the marks stays the glass (its median moves 6 levels at most), the
//     specks are a crisp sprinkle (counted as his target's were: about 0.54 per 100 px, one in six 4 px or more, about 67 levels
//     over the glass), the bezel and the frame keep their colour (15 levels at most), and each print shows white ridges with
//     clear glass between them. The numbers are printed beside the target's.
//   * FIX E3 (8 Nov 2026; the director's review of run 2, §3a, Drift: "a starry sky ... the gunk is faint ... the rail is tan and
//     dotted"; the fix: "a fifth of the big specks, as 2-3 px squares at about +65; the patches dense brown with dark centres,
//     like the target's; nothing on the rail"): the bars are now the target's. The specks: 0.3-0.9 per 100 px, 0.5-1.5 of 4 px or
//     more per 1000 px (the target's 0.90; run 2's 4.81), 50-85 over the glass at their peak (the target's 67; run 2's 89), the
//     big ones 4-12 px (2-3 px squares). The rail: 3 levels at most (a hard part beside the glass wears no coat now). Each patch
//     is found as the target's are, by its colour, not its brightness: brown on blue glass (its middle's red-minus-blue 35 or more
//     over the glass beside it; his target's two read +68 and +82, run 2's pale stain +27; a dark brown clump on dark glass is
//     about as bright as the glass, so the old test, the mean's difference, would have missed his target's own patch by 21), and
//     a patch of dust has a dark centre (its middle 8 or more darker than its own rim; the target's 12 and 39, run 2's -1 and -2).
//     The glass between the marks: the coat lifts it at most 12 a channel (his target's own haze over its bare glass, +8,+5,+4,
//     up to +16 in its smear band; run 2's +11,+6,+3 was the film, which the lab's own two frames measured).
//   * GRADUAL, AND ONLY WHERE THE TOOL PASSES (the pad's own cursor and trigger, as Bench 3 plays). Fix E2: run 1's bars were
//     met by the lab's own path, not the rules (see the passes below): every pass now starts with the trigger UP at its start, the
//     cloth held still holds still where no spot is in its reach, the cloth's coat pass runs where no print is, the print's pass
//     runs on a print nothing touched, each long enough that every point measured has the pass's whole chord. The bars are the
//     rules' own: one brush pass keeps 60 % of the strip's core (+-4), one cloth pass 80 % (+-4), the print's first cloth pass
//     takes its rule's 34.5 % at the footprint's core (+-6) and never the whole print; four brush passes leave the core bare.
//     One pass THINS the lane's specks and four leave it bare: counted in the frames, "plainly different" (the director, §2c).
//   * THE COST: one frame of wiping on the CPU (the coat's stamp and the spots' pass, a Stopwatch each), bricks and masks
//     uploaded at most 30 times a second each, one draw a coated part.
//   * A FINISHED PHONE, CALL 3 AS HE DECIDED IT (8 Nov 2026, "Perfect needs it off"): the job finishes ("Fixed!") with the coat
//     still on, graded one step lower ("Fixed! · Good"; its faults' own grade Perfect), and the cloth in the hand stays there
//     instead of flying home (08-fixed-with-the-coat-on); the brush's passes down the glass, an even raster as a player wipes,
//     take the dust it shows under BenchRules.CoatPerfectAt: Perfect, and the brush flies home by itself (08b-wiped-perfect; the
//     passes counted beside the model's 9); then the lab's whole-coat hand wipes the rest, and the coat goes (09-fixed-clean).
//   * THE HELP GLOW (his decision, 8 Nov 2026, "Lemon-gold like the outline"): at the glow's peak the lit dirt reads lemon in the
//     frame (red and green high, blue low: predicted (250,225,109) where the dirt is dense, run 2's peach-cream (234,228,214)).
//   * ITEM 0, A JOB LEAVES NOTHING BEHIND (the production audit, 8 Nov 2026; his "random little stutters"; run 2's clumsy hand
//     at 24-25 fps for its last five runs): the lab runs at the 60 cap; each job's frames are timed (the lab's own photos and
//     frame reads left out) and their median and p95 said, p95 at most 20 ms; the dirt's objects are counted before each job and
//     after its device has gone (DirtCensus: the wipe bricks, the coats, the spots, their masks and patch meshes, the grime
//     materials), and any growth fails; a dirty device arriving paints each spot's mask once, spread over frames (run 2's code
//     painted them all in the frame it was made, a spot awake in its prefab twice).
//   * NO LAG BY CONSTRUCTION (Grace's camera, the dusty one he carried): in first person, carried, turning for two seconds,
//     every coat renderer is a child of its part at an identity local pose and its matrix is its part's, every frame
//     (02-dirty-first-person; from above on the mat, 05-from-above; in the close-up, 06-camera-close-up). Her story's three
//     spots stay as authored and the extras lie round them; her attic dust is measured in the frame.
// Photos and report.txt go to Logs/Bench/dirt-<time>/. Nothing is saved in the scene. The Game view must have focus (the pad's
// cursor needs it), as for every lab check: without it the hand's part is left out and said so (a FAIL, not a silent skip).
// ---------------------------------------------------------------------------
public sealed class DirtCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.Bench.Dirt";

    protected override string Title => "The dirt - a check";
    protected override string Tag => "[Dirt check]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Dirt check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Dirt check (this Play session only)");
        go.AddComponent<DirtCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Bench",
            $"dirt-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    const string Phone = "Assets/AssetsPrefabs/PhoneRepair.prefab";
    const string Camera_ = "Assets/GraceShowcase/GraceReunionCamera.prefab";
    /// <summary>The coat drawn against hidden changes at least this share of the phone's box: it is drawn at all (Fix E2: a
    /// sprinkle on the glass and a light film on the body change a few per cent; run 1's frost changed 82 %).</summary>
    const float DrawnShare = .02f;
    /// <summary>Grace's camera's attic dust: at least this share of its box changes with the coat (its leather carries the film).</summary>
    const float AtticShare = .08f;
    const int PixelStep = 12;
    /// <summary>His target's glass, measured at 1080p in the bench's close-up (/root/r6/targets/dirt-target-full.jpg; Fix E2's
    /// report): the glass between the marks, the specks per 100 px, the big ones (4 px or more) per 1000 px, their peak over
    /// the glass (luma).</summary>
    static readonly Color32 TargetGlass = new Color32(74, 97, 133, 255);
    const float TargetSpecks = .54f, TargetBig = .90f, TargetPeak = 67f;
    /// <summary>Fix E3: his target's own haze between the marks, over its bare glass (dirt-before-target-wiped.jpg, its middle
    /// panel against its left one at the same 13 points: the median +8,+5,+4, up to +16 in the smear band): the coat may lift the
    /// glass between the marks this much, a channel.</summary>
    const int HazeMost = 12;
    /// <summary>Fix E3: a patch is brown on the glass: its middle's red-minus-blue this much over the glass beside it (his target's
    /// two +68 and +82; run 2's pale stain +27); a patch of dust is darker in its middle than at 0.75 of its radius by this much
    /// (luma; the target's 12 and 39, run 2's -1 and -2).</summary>
    const float WarmerThanGlass = 35f, DarkCentre = 8f;
    /// <summary>A pixel is a speck when it stands this far over the frame with the coat hidden (luma).</summary>
    const float SpeckOver = 35f;
    static readonly GamepadState RT = new GamepadState { rightTrigger = 1f };
    static readonly Color JobColour = new Color(.95f, .55f, .2f, 1f);

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    PlayerCarry carry;
    ItemInspector inspector;
    CustomerSpawner spawner;
    bool spawnerWas = true;
    StationInteractable bench;
    Camera cam;
    readonly List<GameObject> made = new List<GameObject>();
    Color32[] shot;
    int shotW, shotH;

    // Item 0 (Fix E3): each job's frames at the 60 cap, and what the dirt has made before and after it.
    /// <summary>A 60-cap run's frames: the 95th percentile at most this (milliseconds; the coordinator's bar, 8 Nov 2026). Run 2's
    /// clumsy hand read 19 in its good runs and 103-105 in its last five.</summary>
    const float FrameP95Most = 20f;
    readonly List<float> frames = new List<float>();
    bool timing;
    int labFrame = -10, unfocusedFrames;
    int vsyncWas, targetWas;
    bool capTouched;
    DirtCensus atStart, census;
    int jobsTimed;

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

        // ---------- the pictures and the shader ----------
        Note("---------- the pictures and the shader ----------");
        Check(DeviceGrime.CanDraw && !DeviceGrime.FallbackInUse,
            $"the coat's own shader draws it: \"{DeviceGrime.ShaderInUse}\" (wanted \"{DeviceGrime.ShaderName}\"" +
            $"{(DeviceGrime.FallbackInUse ? "; THE FALLBACK is in use: the shader didn't compile or is missing from Assets/Art/Grime/Resources/Grime" : "")})");
        Check(DeviceGrime.TilesFromFiles, "the coat's tiles are the files: Dust_Fine (the specks), Lint, Grime_Tint (the film) (Assets/Art/Grime/Resources/Grime)");
        Check(GrimeSpot.PrintsLoaded && GrimeSpot.PatchesLoaded, "the spots' pictures are the files: Fingerprint_1..3, Dust_Patch_1..2, Grime_Caked_1..2");
        BenchRules.SmearSplit(0f, 1f, out float firstSmear, out float firstClean);
        Note($"the numbers: the brush takes {BenchRules.BrushStrength:P0} of a spot's dirt a pass at its core, the cloth {BenchRules.ClothStrength:P0} " +
             $"({BenchRules.Removed(BenchRules.ClothStrength, firstSmear, firstClean):P1} on grease, smeared first); armed at {BenchRules.ArmAt:P0}; " +
             $"on the coat the brush {BenchRules.CoatBrushShare:P0} a pass under a {BenchRules.CoatBrushRadius * 1000f:0} mm footprint, the cloth {BenchRules.CoatClothShare:P0} " +
             $"under {BenchRules.CoatClothRadius * 1000f:0} mm, nothing until {BenchRules.CoatDeadZone * 1000f:0} mm of travel; the film {DeviceGrime.Coverage:0.00} on a soft body " +
             $"(glass x{DeviceGrime.WeightsOf(DeviceGrime.Surface.Glass).x:0.00}, hard x{DeviceGrime.WeightsOf(DeviceGrime.Surface.Hard).x:0.00}); clean at {DeviceGrime.CleanAt:P0} of the points");

        // ---------- item 0: a 60-cap run; each job timed, and what the dirt has made counted before it and after its device has gone ----------
        vsyncWas = QualitySettings.vSyncCount;
        targetWas = Application.targetFrameRate;
        capTouched = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        atStart = census = DirtCensus.Take();
        Note($"item 0: the lab runs at the 60 cap (vSync {vsyncWas} -> 0, target frame rate {targetWas} -> 60, put back at its end); what the dirt has made before the first job: {atStart.Words}");

        yield return Timed("the gunked phone", ThePhone());
        yield return Timed("Grace's camera", TheCamera());
    }

    // Item 0 (Fix E3; the coordinator, 8 Nov 2026: "Dirt and Bench 8 should log, per job: the frame time (median and p95), and the
    // counts of live Texture3D / DustCoat / grime materials before and after ... FAIL if the counts grow from job to job, or if a
    // 60-cap run's p95 goes over 20 ms"). The job's frames are timed in LateUpdate, the lab's own photos and frame reads left out
    // (labFrame); the census is taken a few frames after the job's device was destroyed (Destroy is done at the frame's end).
    IEnumerator Timed(string what, IEnumerator job)
    {
        DirtCensus before = census;
        frames.Clear();
        unfocusedFrames = 0;
        labFrame = Time.frameCount;   // the census just taken (every loaded object walked) is the lab's own work
        timing = true;
        yield return job;
        timing = false;
        yield return Frames(3);
        DirtCensus after = DirtCensus.Take();
        census = after;
        string grew = after.Grew(before, firstJob: jobsTimed == 0);
        jobsTimed++;
        int sharedMade = after.sharedMaterials - atStart.sharedMaterials;
        Check(grew.Length == 0 && sharedMade <= 3,
            $"item 0: {what} leaves nothing of the dirt behind once its device has gone: before it {before.Words}; after it {after.Words}" +
            (grew.Length > 0 ? $"; GREW: {grew}" : "") + $"; the session's shared grime materials made {sharedMade} (at most 3, once); all told {after.Totals(before)}");
        DirtCensus.FrameStats(frames, out float median, out float p95);
        Check(frames.Count >= 120 && p95 <= FrameP95Most,
            $"item 0: {what}'s frames at the 60 cap: median {median:0.0} ms, p95 {p95:0.0} ms (at most {FrameP95Most:0}; run 2's clumsy hand 19 in its good runs, 103-105 in its last five); " +
            $"{frames.Count} frames, the lab's own photos and frame reads left out{(unfocusedFrames > 0 ? $"; {unfocusedFrames} of them with the editor BEHIND another app (macOS slows a background app's frames)" : "")}");
    }

    void LateUpdate()
    {
        if (!timing || Time.frameCount <= labFrame + 1) return;   // a frame the lab's own capture or reading ran in, and the one after it
        frames.Add(Time.unscaledDeltaTime);
        if (!Application.isFocused) unfocusedFrames++;
    }

    // Item 0: the lab's photos are slow frames of its own (a screen capture, a JPEG, the words read): PlayLab's Photo does the work,
    // and the frame is marked so the job's frame times leave it out.
    new IEnumerator Photo(string name) => LabWork(base.Photo(name));

    IEnumerator LabWork(IEnumerator work)
    {
        yield return work;
        labFrame = Time.frameCount;
    }

    void PutTheCapBack()
    {
        if (!capTouched) return;
        capTouched = false;
        QualitySettings.vSyncCount = vsyncWas;
        Application.targetFrameRate = targetWas;
    }

    // Play stopped mid-run: the frame cap as it was, whatever happens (a quality setting changed in Play stays changed in the editor).
    protected override void OnDisable()
    {
        base.OnDisable();
        try { PutTheCapBack(); } catch (Exception) { }
    }

    // ---------- the gunked phone: the target's own view, the look in numbers, the gradual wipe, the finished phone ----------

    IEnumerator ThePhone()
    {
        Note("---------- the gunked phone (draw 1) ----------");
        int paintedBefore = GrimeSpot.Painted;
        GameObject device = Make(Phone, out JobBase job, new[] { "gunk", "charge" }, 1);
        if (device == null || job == null) yield break;
        yield return Frames(2);
        GrimeSpot[] spots = job.GetComponentsInChildren<GrimeSpot>();
        int prints = spots.Count(s => s.What == GrimeSpot.Kind.Smudge), dust = spots.Count(s => s.What == GrimeSpot.Kind.Dirt && s.Flavour == GrimeSpot.Look.Dust);
        int caked = spots.Count(s => s.What == GrimeSpot.Kind.Dirt && s.Flavour == GrimeSpot.Look.Caked), drawn = spots.Count(s => s.GetComponent<DrawnSpot>() != null);
        Check(spots.Length >= BenchRules.GunkSpotsMin && spots.Length <= BenchRules.GunkSpotsMax && prints >= 2 && dust >= 2 && caked >= 1 && drawn >= 2,
            $"a gunked job carries {spots.Length} spots (5-7): {prints} print(s), {dust} patch(es) of dust, {caked} caked, {drawn} drawn for the job beside the authored three: " +
            string.Join(", ", spots.Select(s => $"{s.name} {s.Radius * 2000f:0} mm{(s.Place != null ? " at " + s.Place : "")}")));
        Check(spots.All(s => s.MaskFromFile), $"every spot's mask is composed from the files ({spots.Count(s => s.MaskFromFile)} of {spots.Length})");
        labFrame = Time.frameCount;   // item 0: the lab's reads just now painted, at once, every mask still waiting its turn (the lab's own work)
        yield return ArrivalPaints("the phone", spots, paintedBefore);
        var names = new HashSet<string>(spots.Select(s => s.PartName));
        Note("the hover names them: " + string.Join(", ", names));

        // The pad in hand, Ace at the bench, the close-up open on the phone (the target's framing).
        Check(carry.TryPickUp(job), "Ace takes the phone");
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Seconds(.5f);
        bench.Interact(interactor);
        Check(StationInteractable.BenchHolds(job), "it's on the bench");
        yield return Seconds(.4f);
        PlugInPad("Dirt check pad");
        yield return PadPress(GamepadButton.LeftShoulder);
        yield return Frames(2);
        view.SetFirstPerson(true);
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return AfterBlend();
        Check(inspector.BeginInspection(job), "the close-up opens on it");
        if (!inspector.IsHoldingItem) { Cleanup(device, job); yield break; }
        yield return AfterBlend();
        yield return Frames(6);
        cam = Camera.main;
        if (Vector3.Dot(device.transform.up, Vector3.up) < 0f) { inspector.FlipOver(); yield return Await(() => !inspector.Flipping, 2f); yield return Seconds(.3f); }

        // The coat: whole, one child renderer a part sharing the part's mesh, its sample points.
        DeviceGrime coat = DeviceGrime.Of(job);
        yield return Await(() => coat != null && coat.Built && coat.Coats > 0, 3f);
        Check(coat != null && coat.Whole && coat.Built && coat.Coats > 0 && coat.Unreadable == 0,
            $"the phone wears its coat, whole: {(coat != null ? $"{coat.Coats} part(s), {coat.Unreadable} unreadable, {coat.Points} sample points, dust left {coat.DustLeft:P0}" : "no coat")}");
        if (coat == null) { Cleanup(device, job); yield break; }
        var coatRenderers = new List<Renderer>();
        var sources = new List<Renderer>();
        coat.GetCoats(coatRenderers, sources);
        int sharing = 0, children = 0;
        // Fix E3: the parts that wear dust (DeviceGrime.DustBearing: a hard part beside the glass, the rail, wears none).
        var wearing = new List<Renderer>();
        foreach (Renderer part in job.GetComponentsInChildren<Renderer>()) if (DeviceGrime.Coatable(part)) wearing.Add(part);
        int coatableParts = wearing.Count;
        DeviceGrime.DustBearing(wearing);
        int coatable = wearing.Count;
        for (int i = 0; i < coatRenderers.Count; i++)
        {
            Renderer c = coatRenderers[i], s = sources[i];
            if (c == null || s == null) continue;
            // 8 Nov 2026 (integrator): the part's filter is "pf", not "sf": the method declares "float sf" (the screen's scale) further
            // down, and C# gives a local the whole block, before its line too (CS0136 on his Mac, run 2's compile).
            MeshFilter cf = c.GetComponent<MeshFilter>(), pf = s.GetComponent<MeshFilter>();
            if (cf != null && pf != null && cf.sharedMesh == pf.sharedMesh) sharing++;
            if (c.transform.parent == s.transform && c.GetComponent<DustCoat>() != null) children++;
        }
        // 8 Nov 2026 (Fix E2, run 1's 5.4 s: FAILED with every number it printed right). The condition had a fifth term its words
        // never said: FindObjectsByType's count of this coat's markers. FindObjectsByType never returns an object made with
        // HideFlags.DontSave, and every coat is (DeviceGrime.Make: "Dust coat" is DontSave, and a component added to it is too),
        // so it counted 0 against 5. The markers are counted where they are now, and said: under the phone (GetComponentsInChildren
        // walks the hierarchy, DontSave or not), and anywhere loaded (Resources.FindObjectsOfTypeAll sees DontSave objects), so a
        // stray coat left outside the phone still fails, by a number on the line.
        int markersUnder = job.GetComponentsInChildren<DustCoat>(true).Count(d => d != null && d.Owner == coat);
        int markersAnywhere = Resources.FindObjectsOfTypeAll<DustCoat>().Count(d => d != null && d.Owner == coat && d.gameObject.scene.IsValid());
        Check(sharing == coatRenderers.Count && children == coatRenderers.Count && coatRenderers.Count == coatable && markersUnder == coatRenderers.Count && markersAnywhere == markersUnder,
            $"one child renderer a part that wears dust, each sharing its part's own mesh (no copy): {coatRenderers.Count} coats for {coatable} such parts " +
            $"(of {coatableParts} coatable: the hard ones beside the glass bare), {sharing} sharing the mesh, " +
            $"{children} children marked DustCoat; {markersUnder} marker(s) of this coat under the phone, {markersAnywhere} anywhere in the scene");
        // What each part was taken to be made of (Fix E2: the coat's weight follows it). Fix E3 (the director's review of run 2:
        // "Nothing on the rail: the target's rim and frame are clean"): the glass wears its sprinkle, and no hard part wears a coat.
        Renderer glass = GlassOf(device, coat, sources);
        Note("what each coated part was taken to be made of: " + coat.Surfaces());
        bool hardCoated = sources.Any(s => s != null && DeviceGrime.SurfaceOf(s) == DeviceGrime.Surface.Hard);
        Check(glass != null && coat.SurfaceOfCoated(glass) == DeviceGrime.Surface.Glass && !hardCoated,
            $"the phone's glass wears the glass's coat (a sprinkle) and nothing hard wears one (the rail, the back, the screws bare): " +
            $"{(glass != null ? glass.name + " " + coat.SurfaceOfCoated(glass).ToString().ToLowerInvariant() : "NO glass found")}{(hardCoated ? "; a HARD part is coated" : "")}");
        yield return Seconds(1.1f);   // past the close-up's re-measure and the cards' fade
        yield return Photo("01-dirty-close-up");

        // ---------- the look, in numbers (the director's §2a), the coat drawn and hidden, the glows hidden, the light held ----------
        Solids(job, out Bounds b);
        Vector3 up = device.transform.up;
        Vector3 longAxis = Vector3.ProjectOnPlane(device.transform.forward, up).normalized;
        Vector3 acrossAxis = Vector3.Cross(up, longAxis).normalized;
        float longHalf = Mathf.Abs(Vector3.Dot(b.extents, longAxis));
        float acrossHalf = Mathf.Abs(Vector3.Dot(b.extents, acrossAxis));
        if (acrossHalf > longHalf) { Vector3 t = longAxis; longAxis = acrossAxis; acrossAxis = t; float f = longHalf; longHalf = acrossHalf; acrossHalf = f; }
        Vector3 top = b.center + up * b.extents.y;
        Vector3 strokeA = top + longAxis * (longHalf * .8f), strokeB = top - longAxis * (longHalf * .8f);
        float r = BenchRules.CoatBrushRadius;

        BenchGlow.LabHidden = true;
        HoldTheLight(true);
        yield return Frames(3);
        Rect box = OnScreen(job);
        yield return Shot();
        Color32[] dirty = shot;
        int w = shotW, h = shotH;
        DeviceGrime.LabHidden = true;
        yield return Frames(2);
        yield return Shot();
        Color32[] hidden = shot;
        DeviceGrime.LabHidden = false;
        yield return Frames(2);
        float sf = h / 1080f;
        PixelDiff reads = Compare(dirty, hidden, w, h, box);
        SaveDiff(dirty, hidden, w, h, box, Path.Combine(folder, "01-dirty-coat-diff.png"));
        Check(reads.counted > 0 && reads.share >= DrawnShare && reads.pink == 0,
            $"the coat is drawn: against hidden, {reads.share:P1} of the phone's box changes by more than {PixelStep} (a sprinkle on the glass and a light film on the body: at least {DrawnShare:P0}; " +
            $"run 1's frost changed 82 %; box {Px(box)}), {reads.pink} pixel(s) turn pink");
        // The glass between the marks (clear of every spot by its radius and 2.5 mm): its colour with the coat and without.
        List<int> between = GlassPixels(glass, top, up, spots, .0025f, w, h, null, 0f, 0f);
        Color32 medDirty = Median(dirty, between), medBare = Median(hidden, between);
        int glassShift = Mathf.Max(Mathf.Abs(medDirty.r - medBare.r), Mathf.Max(Mathf.Abs(medDirty.g - medBare.g), Mathf.Abs(medDirty.b - medBare.b)));
        // Fix E3: the bar is the target's own haze (HazeMost). The two frames are the coat drawn and hidden, so this is the coat
        // alone (run 2's +11 was its film: the lab's own frames, and a mock calibrated on them, say so); predicted +8,+5,+2.
        Check(between.Count >= 2000 * sf * sf && glassShift <= HazeMost,
            $"the glass between the marks stays the glass, a haze at most: ({medDirty.r},{medDirty.g},{medDirty.b}) with the coat, ({medBare.r},{medBare.g},{medBare.b}) without, {glassShift} level(s) apart " +
            $"(at most {HazeMost}: his target's own haze over its bare glass +8,+5,+4; run 2 +11,+6,+3; run 1's frost (118,111,117); his target's glass ({TargetGlass.r},{TargetGlass.g},{TargetGlass.b}); {between.Count} px judged)");
        // The specks on that glass: a sprinkle as his target's (counted the same way: blobs standing SpeckOver over the bare frame).
        // Fix E3 (the director: "a fifth of the big specks, as 2-3 px squares at about +65"): the target's numbers are the bars.
        SpeckCount sprinkle = Specks(dirty, hidden, between, w, h, sf);
        Check(sprinkle.perHundred >= .3f && sprinkle.perHundred <= .9f && sprinkle.bigPerThousand >= .5f && sprinkle.bigPerThousand <= 1.5f && sprinkle.bigPeak >= 50f && sprinkle.bigPeak <= 85f
              && sprinkle.bigMedianSize >= 4f && sprinkle.bigMedianSize <= 12f,
            $"the specks are a fine sprinkle with a few 2-3 px squares, not a starry sky: {sprinkle.perHundred:0.00} per 100 px (his target {TargetSpecks:0.00}; 0.3-0.9), {sprinkle.bigPerThousand:0.00} of 4 px or more per 1000 px " +
            $"(target {TargetBig:0.00}; 0.5-1.5; run 2 4.81), standing {sprinkle.bigPeak:0} over the glass at their peak (target {TargetPeak:0}; 50-85; run 2 89), the big ones {sprinkle.bigMedianSize:0} px " +
            $"(4-12: 2-3 px squares), median {sprinkle.medianSize:0} px a speck (1080p)");
        // The bezel and the frame: what lies between the glass and the phone's outline keeps its colour. Fix E3: nothing on the rail
        // (a hard part beside the glass wears no coat), so at most 3 levels (run 2's +22,+17,+13 at 15).
        List<int> rim = RimPixels(glass, device, top, up, w, h, box);
        Vector3 rimShift = MeanShift(dirty, hidden, rim);
        float rimMost = Mathf.Max(Mathf.Abs(rimShift.x), Mathf.Max(Mathf.Abs(rimShift.y), Mathf.Abs(rimShift.z)));
        Color32 rimBare = Median(hidden, rim);
        Check(rim.Count >= 300 * sf * sf && rimMost <= 3f,
            $"nothing on the rail: the coat moves the bezel and the frame {rimShift.x:+0;-0},{rimShift.y:+0;-0},{rimShift.z:+0;-0} on average (at most 3 a channel; " +
            $"bare ({rimBare.r},{rimBare.g},{rimBare.b}); run 2 +22,+17,+13; run 1 took the bezel from (95,88,72) to (147,132,109); {rim.Count} px)");
        // Each print shows white ridges with clear glass between them (the frame with the coat hidden: the print's own patch).
        foreach (GrimeSpot p in spots.Where(s => s != null && s.What == GrimeSpot.Kind.Smudge))
        {
            Ridges ridges = RidgesOf(p, hidden, w, h);
            Check(ridges.counted > 30 * sf * sf && ridges.share >= .06f && ridges.between <= 12f,
                $"{p.name} ({p.Radius * 2000f:0} mm) shows white ridges: {ridges.share:P0} of its middle stands 25 or more over the glass beside it (at least 6 %), its crests {ridges.peak:+0} " +
                $"(his target's 40-60), the glass between them {ridges.between:+0} (at most +12: run 1's milky ovals were the whole oval raised)");
        }
        // Each patch of grime is found: its middle against the glass beside it (the spot's own patch, drawn in both frames). Fix E3
        // (the director: "The target's dirt is two dense brown clumps with dark mottled centres ... Run 2's two dust patches are pale
        // see-through stains with no dark core"): found by its colour, brown on the blue glass (red minus blue at its middle over the
        // glass beside it, WarmerThanGlass), the glass beside it taken on the side toward the device's middle (run 2's upper-right
        // patch was judged against the mat); a patch of dust also has a dark centre (its middle under its own rim at 0.75 of its
        // radius by DarkCentre). The mean's difference (the old test) is printed beside them.
        int found = 0, judged = 0;
        var notFound = new List<string>();
        var read = new List<string>();
        Vector3 middleOfDevice = b.center;
        foreach (GrimeSpot s in spots)
        {
            if (s == null || s.What != GrimeSpot.Kind.Dirt) continue;
            Vector3 c = cam.WorldToScreenPoint(s.Centre);
            if (c.z <= 0f) continue;
            Vector3 right = Vector3.ProjectOnPlane(cam.transform.right, s.Normal).normalized;
            if (Vector3.Dot(middleOfDevice - s.Centre, right) < 0f) right = -right;
            Vector3 beside = cam.WorldToScreenPoint(s.Centre + right * (s.Radius * 1.6f));
            Color mid = WindowColour(dirty, w, h, c, 4, out int nMiddle), glassBeside = WindowColour(dirty, w, h, beside, 4, out int nEdge);
            if (nMiddle == 0 || nEdge == 0) continue;
            judged++;
            float warmer = (mid.r - mid.b) - (glassBeside.r - glassBeside.b);
            float darker = RimLuma(s, dirty, w, h) - LumaOf(mid);
            bool isDust = s.Flavour == GrimeSpot.Look.Dust;
            bool ok = warmer >= WarmerThanGlass && (!isDust || darker >= DarkCentre);
            string words = $"{s.name} ({(isDust ? "dust" : "caked")}: red-minus-blue {warmer:+0;-0} over the glass beside it, its middle {darker:+0;-0} darker than its rim, " +
                           $"the mean {(mid.r + mid.g + mid.b) / 3f:0} vs {(glassBeside.r + glassBeside.g + glassBeside.b) / 3f:0})";
            read.Add(words);
            if (ok) found++; else notFound.Add(words);
        }
        Check(judged > 0 && found == judged, $"each patch of grime is found in the frame as his target's are, brown on the glass, a patch of dust dark in its middle ({found} of {judged}; " +
            $"red-minus-blue {WarmerThanGlass:0} or more over the glass beside it: the target's +68 and +82, run 2's pale stain +27; dust {DarkCentre:0} or more darker in the middle than at its rim: " +
            $"the target's 12 and 39, run 2's -1 and -2): " + string.Join("; ", read) + (notFound.Count > 0 ? "; NOT: " + string.Join(", ", notFound.Select(n => n.Split(' ')[0])) : ""));
        // The brush's lane-to-be: its specks before any pass (the lane's core, clear of the spots).
        List<int> lane = GlassPixels(glass, top, up, spots, .0025f, w, h, new[] { strokeA, strokeB }, r * .6f, r);
        SpeckCount laneDirty = Specks(dirty, hidden, lane, w, h, sf);
        labFrame = Time.frameCount;   // item 0: the look was read in this frame (the lab's own work)

        // ---------- the Help glow (his decision, 8 Nov 2026: "Lemon-gold like the outline") ----------
        // The Help press lights the step's dirt for 1.5 s, at its peak from 0.1 to 0.5 s. Read in the frame at 0.25 s against the frame
        // just before the press: each lit spot's middle (0.6 of its radius), the pixels that rose 40 or more, their median colour. B2's
        // model of the cafe's post chain (exposure +0.2, the Neutral tonemapper, saturation 1.08, the 2 % vignette at the middle) turns
        // GrimeSpot.FlashLemon at the flash's floor of 0.85 over the glass into (250,225,109); a print's ridges, about 0.6 covered at
        // the bench's distance, (240,212,114). Run 2's gold over a white print read peach-cream, (234,228,214). Lemon is red and green
        // high and blue low; the bloom can only add to the first two.
        yield return Shot();
        Color32[] unlit = shot;
        // 9 Nov 2026 (run 4 read the lit dirt at "Flashed 1.00", (221,198,86): the frame that took the unlit shot ran long (a 1080p
        // read-back), so a flash begun in it was 0.4 s old by the next frame and already easing out). The flash begins on a fresh
        // frame, and the read and the photo are taken at its hold (Flashed 1.5, from 0.1 s to 0.5 s), where a player sees it.
        yield return null;
        GrimeSpot[] candidates = spots.Where(s => s != null && !s.IsClean).ToArray();
        BenchWork.Flash(job);
        yield return Await(() => candidates.Any(s => s != null && s.Flashed >= 1.49f), .5f);
        // 9 Nov 2026 (integrator, run 3): the read gated on GrimeSpot.Flashed > 1 found "0 spot(s) lit" while the photo showed three
        // patches solid lemon; the studio judges the picture, so a spot is lit when its middle ROSE in the frame (LitColour's count),
        // and Flashed is only noted beside it.
        float[] flashedAt = candidates.Select(s => s.Flashed).ToArray();
        yield return Shot();
        Color32[] glowing = shot;
        var lemonWords = new List<string>();
        var litSpots = new List<GrimeSpot>();
        int lemon = 0;
        for (int i = 0; i < candidates.Length; i++)
        {
            GrimeSpot s = candidates[i];
            Color32 c = LitColour(s, unlit, glowing, w, h, out int n);
            if (n < 6) continue;   // not lit: nothing of it rose
            litSpots.Add(s);
            bool isLemon = c.r >= 215 && c.b <= 150 && c.r - c.b >= 90 && c.g >= c.r - 50;
            if (isLemon) lemon++;
            lemonWords.Add($"{s.name} ({c.r},{c.g},{c.b}) over {n} px{(isLemon ? "" : " NOT lemon")}, Flashed {flashedAt[i]:0.00}");
        }
        GrimeSpot[] lit = litSpots.ToArray();
        Check(lit.Length > 0 && lemon == lit.Length,
            $"the Help press lights the step's dirt the outline's lemon-gold: {lit.Length} spot(s) lit in the frame, {lemon} read lemon: {string.Join("; ", lemonWords)} (predicted (250,225,109) where the dirt " +
            $"is dense, (240,212,114) on a print's ridges; run 2's peach-cream (234,228,214); lemon: red 215 or more, blue 150 or less, red over blue by 90 or more)");
        // The photo at the hold too: the read-back above took the frame past it, so the flash is begun again (a second Help press
        // restarts it, as a player's would).
        yield return null;
        BenchWork.Flash(job);
        yield return Await(() => candidates.Any(s => s != null && s.Flashed >= 1.49f), .5f);
        yield return Photo("01b-help-lemon");
        yield return Await(() => lit.All(s => s == null || s.Flashed <= 0f), 2f);
        labFrame = Time.frameCount;
        BenchGlow.LabHidden = false;
        HoldTheLight(false);

        // ---------- the gradual wipe, by the pad's own cursor and trigger ----------
        Check(PadCursor.IsActive, "the pad's cursor is on screen (the Game view must have focus): the hand's part needs it");
        if (!PadCursor.IsActive) { Cleanup(device, job); yield break; }

        // Nothing clears without a tool on it: the cloth held still on the device two seconds. Fix E2 (run 1's 9.1 s, 100 % -> 98.4 %):
        // run 1 held it 10 mm off the edge of a 22 mm print, inside the cloth's reach (a pad's clean radius was 1.35 x a spot's: 14.9
        // mm; BenchRules.PadRubReach, 1 since Fix E2's item 3), and a pad held still on dirt RUBS IN PLACE after 0.15 s
        // (ItemInspector.Rub: the footprint orbits 0.35 of that reach, two turns a second, the tool's tip with it): the cloth was
        // scrubbing the print, and the coat under its orbit with it. Now the still point is the glass's place farthest beyond every
        // print's reach (its radius + 1.35 x its clean radius at the pad's reach, the orbit included), and the line says how far.
        float stillClear = StillPoint(spots, ToolType.Cloth, top, longAxis, acrossAxis, longHalf, acrossHalf, out Vector3 still);
        yield return SelectTool(ToolType.Cloth);
        float dustBefore = coat.DustLeft;
        float[] spotsBefore = spots.Select(s => s != null ? s.Progress : 1f).ToArray();
        yield return Glide(still, .4f);
        PadHold(RT);
        yield return Seconds(2f);
        yield return LetGo();
        yield return Frames(4);   // a stroke's last sliver is stamped 3 frames after its last contact (DeviceGrime's dead zone)
        bool spotsSame = true;
        for (int i = 0; i < spots.Length; i++) if (spots[i] != null && Mathf.Abs(spots[i].Progress - spotsBefore[i]) > 1e-4f) spotsSame = false;
        Check(stillClear > 0f && Mathf.Abs(coat.DustLeft - dustBefore) < 1e-4f && spotsSame,
            $"the cloth held still on the device two seconds takes nothing: dust left {dustBefore:P1} -> {coat.DustLeft:P1}, the spots {(spotsSame ? "as they were" : "NOT as they were")} " +
            $"(held {stillClear * 1000f:0.0} mm beyond every print's reach, the in-place rub's orbit included)");
        yield return Seconds(.3f);

        // One brush pass down the middle: the strip's core keeps 60 % (the rule; +-4), outside it all, nothing after by itself.
        // Fix E2 (run 1's 11.6 s, "keeps 26 %"): run 1's pass began with the trigger already held at the still point, so the glide
        // to the stroke's start brushed most of the strip a second time (the still point lay on the middle line), over the ring the
        // cloth's orbit had already thinned; the rule's pass was never measured alone. Now the cursor goes to the start with the
        // trigger up, and the points judged are those a whole footprint's radius in from either end (each had the pass's whole chord).
        yield return SelectTool(ToolType.Brush);
        yield return Glide(strokeA, .4f);
        float insideBefore = coat.DustLeftAlong(strokeA, strokeB, up, r * .6f, true, out int nIn, r), outsideBefore = coat.DustLeftAlong(strokeA, strokeB, up, r, false, out int nOut);
        int uploadsBefore = DeviceGrime.Uploads;
        float wipeStarted = Time.realtimeSinceStartup;
        double worstWipe = 0.0;
        PadHold(RT);
        yield return Sweep(strokeA, strokeB, .006f, () => { if (DeviceGrime.LastWipeMs > worstWipe) worstWipe = DeviceGrime.LastWipeMs; });
        yield return LetGo();
        yield return Frames(4);
        float wipeSeconds = Time.realtimeSinceStartup - wipeStarted;
        int uploads = DeviceGrime.Uploads - uploadsBefore;
        float insideAfter = coat.DustLeftAlong(strokeA, strokeB, up, r * .6f, true, out _, r), outsideAfter = coat.DustLeftAlong(strokeA, strokeB, up, r, false, out _);
        float keptOne = insideAfter / Mathf.Max(insideBefore, 1e-4f), ruleOne = 1f - BenchRules.CoatBrushShare;
        Check(nIn >= 8 && nOut >= 20 && insideBefore > .9f && Mathf.Abs(keptOne - ruleOne) <= .04f && outsideAfter >= outsideBefore * .95f,
            $"one brush pass down the middle: the strip's core keeps {keptOne:P0} of its dust (the rule's {ruleOne:P0}, +-4; {nIn} points; run 1's 26 % was its own path's second pass), " +
            $"outside it {outsideAfter / Mathf.Max(outsideBefore, 1e-4f):P0} (at least 95 %; {nOut} points)");
        yield return LanePair();
        SpeckCount laneOne = Specks(pairWith, pairWithout, lane, w, h, sf);
        yield return Photo("03-one-pass");
        float afterPass = coat.DustLeft;
        yield return Seconds(.6f);
        Check(coat.DustLeft >= afterPass - 1e-4f && !coat.Gone, $"...and nothing comes off by itself after it (dust left {afterPass:P1} -> {coat.DustLeft:P1})");
        Check(uploads <= Mathf.CeilToInt(wipeSeconds * 30f + 1f) * coat.Coats && worstWipe < 2.0,
            $"the cost: the worst frame of wiping took {worstWipe:0.00} ms on the CPU (under 2 ms); {uploads} brick upload(s) in {wipeSeconds:0.00} s over {coat.Coats} parts (at most 30 a second a part)");
        // Three more passes, four in all: the core bare, and the lane plainly different from one pass (the director, §2c). The
        // cursor was parked on the mat for the lane's frames: back to the stroke's end with the trigger up first.
        yield return Glide(strokeB, .4f);
        PadHold(RT);
        for (int k = 0; k < 3; k++) yield return Sweep(k % 2 == 0 ? strokeB : strokeA, k % 2 == 0 ? strokeA : strokeB, .006f, null);
        yield return LetGo();
        yield return Frames(4);
        float insideFour = coat.DustLeftAlong(strokeA, strokeB, up, r * .6f, true, out _, r), outsideFour = coat.DustLeftAlong(strokeA, strokeB, up, r, false, out _);
        Check(insideFour <= .1f && outsideFour >= outsideBefore * .95f && !coat.Gone,
            $"four brush passes down the middle: the strip's core is clean ({insideFour:P0} of its dust left, at most 10 %), outside it still {outsideFour / Mathf.Max(outsideBefore, 1e-4f):P0}; the coat is still on elsewhere ({coat.DustLeft:P0} left in all)");
        yield return LanePair();
        SpeckCount laneFour = Specks(pairWith, pairWithout, lane, w, h, sf);
        float oneShare = laneDirty.count > 0 ? laneOne.count / (float)laneDirty.count : 0f, fourShare = laneDirty.count > 0 ? laneFour.count / (float)laneDirty.count : 1f;
        Check(laneDirty.count >= 8 && oneShare >= .3f && oneShare <= .85f && fourShare <= .12f,
            $"one pass thins the lane's specks and four leave it bare: {laneDirty.count} specks in the lane's core before, {laneOne.count} after one pass ({oneShare:P0}: thinned, 30-85 %), " +
            $"{laneFour.count} after four ({fourShare:P0}: at most 12 %): plainly different (the director's §2c: run 1's one and four differed by 5-13 levels)");
        yield return Photo("04-four-passes");

        // One cloth pass on the coat: a fifth comes off (the cloth smears dust: slower than the brush). Fix E2 (run 1's 19.6 s and
        // 20.6 s): run 1's pass went across the glass where the authored print lay, and its glide to the start began with the trigger
        // held: the print had a pass and a half before its own "one pass" (97 %). Now the cloth's coat pass runs down the glass where
        // no print is in its reach, clear of the brush's lane, and starts with the trigger up.
        float rc = BenchRules.CoatClothRadius;
        bool lineClear = ClearLine(spots, top, longAxis, acrossAxis, longHalf, acrossHalf, r, rc, out Vector3 crossA, out Vector3 crossB);
        yield return SelectTool(ToolType.Cloth);
        yield return Glide(crossA, .4f);
        float crossBefore = coat.DustLeftAlong(crossA, crossB, up, rc * .6f, true, out int nCross, rc);
        float[] printsBefore = spots.Select(s => s != null ? s.Progress : 1f).ToArray();
        PadHold(RT);
        yield return Sweep(crossA, crossB, .006f, null);
        yield return LetGo();
        yield return Frames(4);
        float crossAfter = coat.DustLeftAlong(crossA, crossB, up, rc * .6f, true, out _, rc);
        float keptCloth = crossAfter / Mathf.Max(crossBefore, 1e-4f), ruleCloth = 1f - BenchRules.CoatClothShare;
        bool printsUntouched = true;
        for (int i = 0; i < spots.Length; i++) if (spots[i] != null && spots[i].What == GrimeSpot.Kind.Smudge && Mathf.Abs(spots[i].Progress - printsBefore[i]) > 1e-4f) printsUntouched = false;
        Check(lineClear && nCross >= 4 && Mathf.Abs(keptCloth - ruleCloth) <= .04f && printsUntouched,
            $"one cloth pass down the glass, where no print is in reach: the strip's core keeps {keptCloth:P0} of its dust (the rule's {ruleCloth:P0}, +-4; {nCross} points); the prints untouched{(printsUntouched ? "" : ": NOT")}{(lineClear ? "" : " (NO line on the glass clears every print's reach: the longest was used)")}");
        yield return Photo("03b-one-cloth-pass");

        // The print: one cloth pass across its middle takes its rule's share at the footprint's core (smeared first) and never the
        // whole print; three passes, and it is clean. A print nothing touched, a pass long enough to give every texel its whole chord.
        GrimeSpot print = spots.Where(s => s != null && s.What == GrimeSpot.Kind.Smudge && !s.IsClean && s.Progress <= 0f)
                               .OrderByDescending(s => s.GetComponent<DrawnSpot>() == null ? 1 : 0).ThenByDescending(s => s.Radius).FirstOrDefault();
        if (print != null)
        {
            Vector3 cs = print.Centre;
            float reach = print.CleanRadius(ToolType.Cloth, cam, BenchRules.PadRubReach);
            Vector3 rs = Vector3.ProjectOnPlane(cam.transform.right, print.Normal).normalized;
            Vector3 passFrom = cs - rs * (print.Radius + reach + .002f), passTo = cs + rs * (print.Radius + reach + .002f);
            int spotUploadsBefore = GrimeSpot.Uploads;
            float passStarted = Time.realtimeSinceStartup;
            yield return Glide(passFrom, .4f);
            PadHold(RT);
            yield return Sweep(passFrom, passTo, .006f, null);
            yield return LetGo();
            yield return Frames(2);
            float core = print.ProgressAlong(passFrom, passTo, reach * .6f, out int coreTexels);
            float whole = print.Progress;
            BenchRules.SmearSplit(0f, 1f, out float sm, out float cl);
            float rule = BenchRules.Removed(BenchRules.ClothStrength, sm, cl);
            Check(coreTexels > 50 && Mathf.Abs(core - rule) <= .06f && !print.IsClean && !print.Armed,
                $"the print ({print.name}, {print.Radius * 2000f:0} mm, untouched before): one cloth pass takes {core:P0} at the footprint's core (the rule's {rule:P1}, smeared first, +-6; " +
                $"{coreTexels} texels), {whole:P0} of the whole print: never the whole spot in one pass (run 1's 97 % was its third)");
            PadHold(RT);
            yield return Sweep(passTo, passFrom, .006f, null);
            yield return Sweep(passFrom, passTo, .006f, null);
            yield return LetGo();
            yield return Await(() => print == null || print.IsClean, .8f);
            float passSeconds = Time.realtimeSinceStartup - passStarted;
            int spotUploads = GrimeSpot.Uploads - spotUploadsBefore;
            Check(print == null || print.IsClean, $"...three passes, and it is clean{(print != null && !print.IsClean ? $" (NOT: {print.Progress:P0}, {print.Remaining()})" : "")}");
            Check(spotUploads <= Mathf.CeilToInt(passSeconds * 30f + 2f) * spots.Length && GrimeSpot.WorstPassMs < 2.0,
                $"the cost: the worst press pass took {GrimeSpot.WorstPassMs:0.00} ms on the CPU (under 2 ms); {spotUploads} mask upload(s) in {passSeconds:0.00} s (at most 30 a second a spot)");
        }
        else Check(false, "the phone has a print nothing touched to wipe");
        yield return Photo("07-the-phone-after");

        // ---------- the finished phone: call 3, his decision (8 Nov 2026, "Perfect needs it off") ----------
        // The lab's hand takes the rest of the spots (the whole-spot hand, GrimeSpot.Scrub: the tools' strokes are measured above).
        // The job finishes, "Fixed!", graded one step lower with the dust still on ("Fixed! · Good"; its faults' own grade Perfect),
        // and the cloth in the hand stays there after its last spot (the coordinator: "While coat dust is left, the cloth/brush stays
        // in hand after its last spot (instead of flying home), so wiping on is natural").
        int finishesBefore = Juice.Finishes;
        ToolType lastTool = inspector.CurrentTool;   // the cloth: the print's passes were its last strokes
        foreach (GrimeSpot s in job.GetComponentsInChildren<GrimeSpot>()) if (s != null && !s.IsClean) s.Scrub(s.Health);
        yield return Await(() => job.IsFinished && Juice.Finishes > finishesBefore, 3f);
        yield return Seconds(1.2f);
        float shownAtEnd = coat.ShownDustLeft;
        Check(job.IsFinished && Juice.Finishes > finishesBefore && !coat.Gone && DeviceGrime.HoldsPerfectBack(job) && job.FaultGrade == JobGrade.Perfect
              && job.Grade == JobGrade.Good && Juice.LastWords == "Fixed! · Good",
            $"call 3: the job finishes, \"{Juice.LastWords}\" (\"Fixed! · Good\" wanted): every fault fixed ({job.FaultGrade} by its faults), and the dust it shows is still on " +
            $"({shownAtEnd:P0} of it over {coat.ShownPoints} points{(coat.ReachMeasured ? "" : ", their reach NOT measured")}; Perfect wants {BenchRules.CoatPerfectAt:P0} or less), so it grades {job.Grade}: never blocked");
        ToolPickup stayed = inspector.ToolInHand;
        Check((lastTool == ToolType.Cloth || lastTool == ToolType.Brush) && inspector.CurrentTool == lastTool && stayed != null && stayed.InHand && !stayed.Returning,
            $"...and the {lastTool.ToString().ToLowerInvariant()} stays in the hand after its last spot while the dust holds Perfect back (it flew home before call 3; in hand: {inspector.CurrentToolName})");
        yield return Photo("08-fixed-with-the-coat-on");

        // Wiped on, as a player would: the brush's passes down the glass, an even raster (rows 14.4 mm apart across it, the brush's
        // full-share core, 2 x 0.6 x 12 mm, from half a row in; each pass from beyond one end of the glass to beyond the other, the
        // trigger up between them), until the dust it shows is under the line. BenchRules.CoatPassesFor's raster takes a whole coat
        // on this glass under it in 9 passes, 5 a sweep (its self-check); this coat has had the lab's strokes, so fewer here.
        yield return SelectTool(ToolType.Brush);
        ToolPickup brushInHand = inspector.ToolInHand;
        Bounds gb = glass != null ? glass.bounds : b;
        float gLong = HalfAlong(gb, longAxis), gAcross = HalfAlong(gb, acrossAxis);
        float cLong = Vector3.Dot(gb.center - top, longAxis), cAcross = Vector3.Dot(gb.center - top, acrossAxis);
        const float RowStep = .0144f;
        int rows = Mathf.Max(1, Mathf.CeilToInt(2f * gAcross / RowStep));
        float shownBefore = coat.ShownDustLeft;
        int passes = 0;
        for (int k = 0; passes < 30 && DeviceGrime.HoldsPerfectBack(job); k++)
        {
            float across = cAcross - gAcross + RowStep * .5f + (k % rows) * RowStep;
            Vector3 p0 = top + acrossAxis * across + longAxis * (cLong - gLong - .004f), p1 = top + acrossAxis * across + longAxis * (cLong + gLong + .004f);
            if (k % 2 == 1) { Vector3 t = p0; p0 = p1; p1 = t; }
            yield return Glide(p0, .4f);
            PadHold(RT);
            yield return Sweep(p0, p1, .006f, null);
            yield return LetGo();
            yield return Frames(4);   // the stroke's last sliver (the dead zone)
            passes++;
        }
        yield return Await(() => brushInHand == null || !brushInHand.InHand && !brushInHand.Returning, 2f);
        Check(!DeviceGrime.HoldsPerfectBack(job) && job.Grade == JobGrade.Perfect && passes > 0,
            $"call 3: wiped on with the brush, {passes} pass(es) down the glass ({rows} rows a sweep, 14.4 mm apart) take the dust it shows from {shownBefore:P0} to {coat.ShownDustLeft:P0} " +
            $"(under {BenchRules.CoatPerfectAt:P0}): the grade is {job.Grade} (the model's raster: 9 passes from a whole coat on this glass)");
        Check(brushInHand != null && !brushInHand.InHand && inspector.CurrentTool == ToolType.Hand,
            $"...and the dust under the line, the brush flies home by itself, its work done (in hand: {inspector.CurrentToolName})");
        // 9 Nov 2026 (run 3's bench3/16: "Good" left stamped on a device wiped after its finish): the stamp came down again as Perfect.
        yield return Seconds(.4f);
        Check(Juice.Regrades > 0 && Juice.LastWords == "Fixed! · Perfect",
            $"...and the stamp came down again, \"Fixed! · Perfect\" (words: \"{Juice.LastWords}\", regrades this session: {Juice.Regrades})");
        yield return Photo("08b-wiped-perfect");
        DeviceGrime.WipeAll(job);
        yield return Await(() => coat.Gone, 2.5f);
        yield return Seconds(.4f);
        Check(coat.Gone, $"...and wiped off by the lab's whole-coat hand, it fades and goes ({(coat.Gone ? "gone" : "STILL ON")})");
        yield return Photo("09-fixed-clean");
        Cleanup(device, job);
        yield return AfterBlend();
    }

    // ---------- Grace's camera: no lag by construction; from above; the close-up and her attic dust ----------

    IEnumerator TheCamera()
    {
        Note("---------- Grace's camera, the dusty one he carried (draw 1) ----------");
        int paintedBefore = GrimeSpot.Painted;
        GameObject device = Make(Camera_, out JobBase job, null, 1);
        if (device == null || job == null) yield break;
        yield return Frames(2);
        GrimeSpot[] spots = job.GetComponentsInChildren<GrimeSpot>();
        yield return ArrivalPaints("her camera", spots, paintedBefore);
        int authored = spots.Count(s => s.GetComponent<DrawnSpot>() == null), drawn = spots.Length - authored;
        int caked = spots.Count(s => s.What == GrimeSpot.Kind.Dirt && s.Flavour == GrimeSpot.Look.Caked);
        Check(authored == 3 && drawn >= 1 && drawn <= 4 && caked >= 1 && spots.All(s => s.GetComponent<DrawnSpot>() == null || s.Place != null),
            $"her camera keeps her story's three spots as authored and draws {drawn} extra(s) round them on its front face ({caked} caked by the lens ring): " +
            string.Join(", ", spots.Select(s => $"{s.name}{(s.Place != null ? " at " + s.Place : " (authored)")}")));
        var unreached = spots.Where(s => s.GetComponent<DrawnSpot>() != null && !OnTheDevice(s, job)).Select(s => s.name).ToList();
        Check(unreached.Count == 0, $"each drawn spot lies on the camera's own solid (within 3 mm under its middle){(unreached.Count > 0 ? ": NOT " + string.Join(", ", unreached) : "")}");

        // In first person, carried, turning: the coat is a child of each part at an identity pose, its matrix its part's, every frame.
        view.SetFirstPerson(true);
        PutAce(bench.StandPoint.position + bench.StandPoint.forward * -1.2f, bench.StandPoint.eulerAngles.y);
        yield return AfterBlend();
        Check(carry.TryPickUp(job), "Ace takes the camera (first person)");
        DeviceGrime coat = DeviceGrime.Of(job);
        yield return Await(() => coat != null && coat.Built && coat.Coats > 0, 3f);
        Check(coat != null && coat.Built && coat.Coats > 0 && coat.Whole, $"carried, it wears its coat, whole ({(coat != null ? $"{coat.Coats} part(s), dust left {coat.DustLeft:P0}" : "no coat")})");
        if (coat == null) { Cleanup(device, job); yield break; }
        Note("what each of the camera's coated parts was taken to be made of: " + coat.Surfaces());
        yield return Seconds(.5f);
        yield return Photo("02-dirty-first-person");
        var coats = new List<Renderer>();
        var sources = new List<Renderer>();
        int framesChecked = 0, framesOff = 0;
        float yaw0 = view.transform.eulerAngles.y;
        float turnFrom = Time.realtimeSinceStartup;
        string firstOff = "";
        while (Time.realtimeSinceStartup - turnFrom < 2f)
        {
            float t = Time.realtimeSinceStartup - turnFrom;
            view.LookTo(yaw0 + 90f * t, 5f * Mathf.Sin(t * 4f));
            yield return new WaitForEndOfFrame();   // after every LateUpdate and the pre-render refresh: what was drawn this frame
            coat.GetCoats(coats, sources);
            bool off = false;
            for (int i = 0; i < coats.Count && !off; i++)
            {
                Renderer c = coats[i], s = sources[i];
                if (c == null || s == null) continue;
                Transform ct = c.transform;
                bool child = ct.parent == s.transform && ct.localPosition.sqrMagnitude < 1e-12f && Quaternion.Angle(ct.localRotation, Quaternion.identity) < 1e-3f
                             && (ct.localScale - Vector3.one).sqrMagnitude < 1e-10f;
                bool same = Same(c.localToWorldMatrix, s.localToWorldMatrix);
                if (!child || !same) { off = true; if (firstOff.Length == 0) firstOff = $"{s.name} at {t:0.00} s ({(child ? "" : "not a child at identity")}{(same ? "" : " matrix differs")})"; }
            }
            framesChecked++;
            if (off) framesOff++;
        }
        Check(framesChecked >= 10 && framesOff == 0,
            $"carried in first person and turning for 2 s, every coat renderer is its part's child at an identity pose with its part's own matrix, every frame " +
            $"({framesChecked} frames, {framesOff} off{(firstOff.Length > 0 ? ": first " + firstOff : "")}): no lag by construction, nothing moves it");
        yield return Photo("02b-first-person-turned");

        // From above on the mat, then the close-up.
        view.SetFirstPerson(false);
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return AfterBlend();
        bench.Interact(interactor);
        Check(StationInteractable.BenchHolds(job), "set down on the bench's mat");
        yield return Seconds(.8f);
        yield return Photo("05-dirty-from-above");
        Check(inspector.BeginInspection(job), "the close-up opens on it");
        if (!inspector.IsHoldingItem) { Cleanup(device, job); yield break; }
        yield return AfterBlend();
        yield return Seconds(1.1f);
        cam = Camera.main;
        Check(coat.Whole && coat.Coats > 0, $"in the close-up the coat is still whole ({coat.DustLeft:P0} of its dust; nothing came off on the way)");
        yield return Photo("06-camera-close-up");
        // Her attic dust (the director: "on a camera it reads as attic dust and is believable ... keep it close to that"): the coat
        // drawn against hidden changes a good share of the camera's box (its leather carries the whole film).
        BenchGlow.LabHidden = true;
        HoldTheLight(true);
        yield return Frames(3);
        Rect box = OnScreen(job);
        yield return Shot();
        Color32[] dusty = shot;
        int w = shotW, h = shotH;
        DeviceGrime.LabHidden = true;
        yield return Frames(2);
        yield return Shot();
        Color32[] bare = shot;
        DeviceGrime.LabHidden = false;
        BenchGlow.LabHidden = false;
        HoldTheLight(false);
        PixelDiff attic = Compare(dusty, bare, w, h, box);
        SaveDiff(dusty, bare, w, h, box, Path.Combine(folder, "06-camera-coat-diff.png"));
        Check(attic.counted > 0 && attic.share >= AtticShare && attic.pink == 0,
            $"her attic dust: the coat drawn against hidden changes {attic.share:P0} of the camera's box by more than {PixelStep} (at least {AtticShare:P0}: the leather's film, the specks and the lint), {attic.pink} pink");
        labFrame = Time.frameCount;   // item 0: the pair was read in this frame (the lab's own work)
        Cleanup(device, job);
        yield return AfterBlend();
    }

    // ---------- the pieces ----------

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
        JobMarker marker = device.GetComponentInChildren<JobMarker>(true);
        if (marker != null) marker.Show(1, JobColour);
        return device;
    }

    // Item 0: a dirty device arriving paints each of its spots' masks once (GrimeSpot: the first paint waits for the spot's turn in
    // a shared budget, a reseed before it only changes the seed). Run 2's code painted every spot in the frame the device was made,
    // and a spot already awake in its prefab (Grace's camera's three) twice, as it woke and again when the job's draw reseeded it:
    // 15-30 ms in one frame (a mono stand-in of the loops: about 7 ms a print's mask, 2 a patch's). The paints are waited for (the
    // spots' own turns, or the lab's reads above, which paint at once what still waits), then two frames more for any second paint.
    // 9 Nov 2026 (integrator, run 3): counted per spot (GrimeSpot.Paints), not from the scene-wide GrimeSpot.Painted: the café's
    // thrift watch painted its own masks in the window and read as "10 paint(s)" for 6 spots. The longest paint is reported; the
    // 3 ms budget admits one paint a frame (a print's mask is about 8 ms on his Mac: a cheaper paint is Fix E4's).
    IEnumerator ArrivalPaints(string what, GrimeSpot[] spots, int paintedBefore)
    {
        int frameFrom = Time.frameCount;
        double worstBefore = GrimeSpot.WorstPaintMs;
        yield return Await(() => spots.All(s => s == null || s.Paints >= 1), 2f);
        int framesTaken = Time.frameCount - frameFrom;
        yield return Frames(2);
        int paints = spots.Sum(s => s != null ? s.Paints : 0);
        int twice = spots.Count(s => s != null && s.Paints > 1);
        Check(paints == spots.Length && twice == 0,
            $"item 0: {what}'s {spots.Length} spots painted their masks once each as it arrived ({paints} paint(s) of its own, {twice} painted twice; run 2's code painted them all in the frame the device was made, " +
            $"a spot awake in its prefab twice), within {framesTaken} frame(s) of the lab's look, the longest paint this session {GrimeSpot.WorstPaintMs:0.0} ms (was {worstBefore:0.0} before; {GrimeSpot.PaintBudgetMs:0} ms of first paints a frame, one at least)");
        labFrame = Time.frameCount;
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

    void Cleanup(GameObject device, JobBase job)
    {
        if (inspector.IsHoldingItem) inspector.CancelInspection();
        if (job != null) foreach (DropSpot spot in FindObjectsByType<DropSpot>()) spot.Release(job);
        Destroy(device);
        made.Remove(device);
    }

    static bool Same(Matrix4x4 a, Matrix4x4 b)
    {
        for (int i = 0; i < 16; i++) if (Mathf.Abs(a[i] - b[i]) > 1e-5f) return false;
        return true;
    }

    // Something of the device's own solid lies under the spot's middle, within 3 mm along its facing (Bench 5's probe).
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

    // The phone's glass: Screen/Glass (the gunked fault's working screen), else the first coated part the coat took for glass.
    static Renderer GlassOf(GameObject device, DeviceGrime coat, List<Renderer> sources)
    {
        Transform t = device.transform.Find("Screen/Glass");
        Renderer r = t != null ? t.GetComponent<Renderer>() : null;
        if (r != null) return r;
        return sources.FirstOrDefault(s => s != null && coat.SurfaceOfCoated(s) == DeviceGrime.Surface.Glass);
    }

    // ---------- where the hand holds still, and where the cloth's coat pass runs (Fix E2) ----------

    // The place on the glass (a grid over its top face, within the device's box drawn in a fifth) farthest beyond the reach of every
    // spot the held tool works: a spot's radius, plus the tool's clean radius on it with a pad's reach, plus the in-place rub's orbit
    // (0.35 of that radius). Returns that clearance (metres; over 0: nothing in reach).
    float StillPoint(GrimeSpot[] spots, ToolType tool, Vector3 top, Vector3 longAxis, Vector3 acrossAxis, float longHalf, float acrossHalf, out Vector3 best)
    {
        best = top;
        float bestClear = float.NegativeInfinity;
        for (int i = -8; i <= 8; i++)
            for (int j = -4; j <= 4; j++)
            {
                Vector3 p = top + longAxis * (longHalf * .85f * i / 8f) + acrossAxis * (acrossHalf * .75f * j / 4f);
                float clear = float.PositiveInfinity;
                foreach (GrimeSpot s in spots)
                {
                    if (s == null || s.IsClean) continue;
                    float reach = s.Tool == tool ? s.Radius + s.CleanRadius(tool, cam, BenchRules.PadRubReach) * (1f + BenchRules.PadOrbitShare) : s.Radius + .002f;
                    clear = Mathf.Min(clear, Vector3.ProjectOnPlane(p - s.Centre, s.Normal).magnitude - reach);
                }
                if (clear > bestClear) { bestClear = clear; best = p; }
            }
        return bestClear;
    }

    // A line down the glass for the cloth's coat pass: along the long axis, as far off the middle as keeps the cloth's core clear of
    // the brush's lane (0.6 of the device's half width: 21 mm on the phone), on whichever side has the longest stretch where every
    // point is beyond each print's reach for a moving cloth (its radius plus the cloth's clean radius on it with a pad's reach).
    // False when no stretch of four of the cloth's radii exists (the longest is used, and the line says so).
    bool ClearLine(GrimeSpot[] spots, Vector3 top, Vector3 longAxis, Vector3 acrossAxis, float longHalf, float acrossHalf, float brushRadius, float clothRadius,
                   out Vector3 a, out Vector3 b)
    {
        float offset = Mathf.Max(acrossHalf * .6f, brushRadius + clothRadius * .6f + .0005f);
        float bestLength = -1f;
        a = b = top;
        foreach (float side in new[] { -1f, 1f })
        {
            int runFrom = int.MinValue;
            const int steps = 200;
            for (int k = 0; k <= steps; k++)
            {
                float along = longHalf * .85f * (2f * k / steps - 1f);
                Vector3 p = top + acrossAxis * (offset * side) + longAxis * along;
                bool clear = true;
                foreach (GrimeSpot s in spots)
                {
                    if (s == null || s.IsClean || s.Tool != ToolType.Cloth) continue;
                    float reach = s.Radius + s.CleanRadius(ToolType.Cloth, cam, BenchRules.PadRubReach) + .001f;
                    if (Vector3.ProjectOnPlane(p - s.Centre, s.Normal).magnitude <= reach) { clear = false; break; }
                }
                bool last = k == steps;
                if (clear && runFrom == int.MinValue) runFrom = k;
                if ((!clear || last) && runFrom != int.MinValue)
                {
                    int runTo = clear ? k : k - 1;
                    float from = longHalf * .85f * (2f * runFrom / steps - 1f), to = longHalf * .85f * (2f * runTo / steps - 1f);
                    if (to - from > bestLength)
                    {
                        bestLength = to - from;
                        a = top + acrossAxis * (offset * side) + longAxis * from;
                        b = top + acrossAxis * (offset * side) + longAxis * to;
                    }
                    runFrom = int.MinValue;
                }
            }
        }
        return bestLength >= 4f * clothRadius;
    }

    // ---------- the hands (Bench 3's way: the pad's cursor and trigger) ----------

    IEnumerator SelectTool(ToolType tool)
    {
        for (int i = 0; i < 7 && inspector.CurrentTool != tool; i++)
        {
            yield return PadPress(GamepadButton.RightShoulder);
            yield return Frames(2);
        }
        Check(inspector.CurrentTool == tool, $"RB cycles to the {(tool == ToolType.Cloth ? "cloth" : "brush")} (in hand: {inspector.CurrentToolName})");
    }

    IEnumerator Glide(Vector3 world, float seconds)
    {
        PadCursor.GlideTo(Px(world));
        yield return Frames(2);
        yield return Await(() => !PadCursor.Gliding, seconds);
    }

    // A stroke of the tool from one point to another, as a hand would make it: in steps of about half a centimetre, a frame or
    // two each, so the cursor is ON the device at frame boundaries whatever the frame rate (Bench 3's Sweep). It glides to its
    // start first: with the trigger held that glide is part of the stroke, so every caller here goes to the start with the trigger
    // up and presses there (Fix E2: run 1's passes began with the trigger held wherever the last action left the cursor).
    IEnumerator Sweep(Vector3 from, Vector3 to, float step, Action watch)
    {
        yield return Glide(from, .3f);
        int steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, to) / Mathf.Max(.001f, step)), 2, 60);
        for (int i = 1; i <= steps; i++)
        {
            PadCursor.GlideTo(Px(Vector3.Lerp(from, to, i / (float)steps)));
            float until = Time.realtimeSinceStartup + .1f;
            for (int f = 0; f < 2 || PadCursor.Gliding && Time.realtimeSinceStartup < until; f++) { watch?.Invoke(); yield return null; }
        }
    }

    IEnumerator LetGo()
    {
        PadRelease();
        yield return Frames(2);
    }

    Vector2 Px(Vector3 world) => cam.WorldToScreenPoint(world);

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

    // ---------- the pixels (Bench 5's way) ----------

    IEnumerator Shot()
    {
        yield return new WaitForEndOfFrame();
        Texture2D t = ScreenCapture.CaptureScreenshotAsTexture();
        shotW = t.width;
        shotH = t.height;
        shot = t.GetPixels32();
        Destroy(t);
        labFrame = Time.frameCount;   // item 0: the lab's own work, left out of the job's frame times
    }

    // The frame with the coat and the frame without it, the glows hidden and the light held in both (the lane's specks).
    Color32[] pairWith, pairWithout;

    IEnumerator LanePair()
    {
        BenchGlow.LabHidden = true;
        HoldTheLight(true);
        PadCursor.GlideTo(new Vector2(Screen.width * .62f, Screen.height * .18f));   // the cursor parked on bare mat
        yield return Frames(4);
        yield return Shot();
        pairWith = shot;
        DeviceGrime.LabHidden = true;
        yield return Frames(2);
        yield return Shot();
        pairWithout = shot;
        DeviceGrime.LabHidden = false;
        BenchGlow.LabHidden = false;
        HoldTheLight(false);
        yield return Frames(2);
        labFrame = Time.frameCount;   // item 0: the caller reads the pair in this frame (the lab's own work)
    }

    struct PixelDiff { public float share; public int pink, counted; }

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

    static float Luma(Color32 c) => .299f * c.r + .587f * c.g + .114f * c.b;

    // The pixels of the glass's top face (the ray onto its plane lands inside the glass's own mesh box, drawn in 1.5 mm), clear of
    // every spot by its radius and `clear` metres; with `lane` (two points), only those within `laneRadius` of that segment and
    // `ends` in from either end.
    List<int> GlassPixels(Renderer glass, Vector3 top, Vector3 up, GrimeSpot[] spots, float clear, int w, int h, Vector3[] lane, float laneRadius, float ends)
    {
        var list = new List<int>();
        if (glass == null || cam == null) return list;
        MeshFilter mf = glass.GetComponent<MeshFilter>();
        Bounds local = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one * .1f);
        Transform gt = glass.transform;
        Rect r = ScreenRect(glass.bounds);
        var plane = new Plane(up, top);
        float sx = Screen.width > 0 ? w / (float)Screen.width : 1f, sy = Screen.height > 0 ? h / (float)Screen.height : 1f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(r.xMin * sx), 0, w - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(r.xMax * sx), 0, w - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(r.yMin * sy), 0, h - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(r.yMax * sy), 0, h - 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Ray ray = cam.ScreenPointToRay(new Vector3((x + .5f) / sx, (y + .5f) / sy, 0f));
                if (!plane.Raycast(ray, out float enter)) continue;
                Vector3 p = ray.GetPoint(enter);
                Vector3 q = gt.InverseTransformPoint(p);
                Vector3 s = gt.lossyScale;
                float mx = .0015f / Mathf.Max(1e-5f, Mathf.Abs(s.x)), mz = .0015f / Mathf.Max(1e-5f, Mathf.Abs(s.z));
                if (q.x < local.min.x + mx || q.x > local.max.x - mx || q.z < local.min.z + mz || q.z > local.max.z - mz) continue;
                bool onDirt = false;
                foreach (GrimeSpot g in spots)
                    if (g != null && !g.IsClean && Vector3.ProjectOnPlane(p - g.Centre, g.Normal).magnitude < g.Radius + clear) { onDirt = true; break; }
                if (onDirt) continue;
                if (lane != null)
                {
                    float d = BenchRules.SegmentDistance(p.x, p.y, p.z, lane[0].x, lane[0].y, lane[0].z, lane[1].x, lane[1].y, lane[1].z, out float along);
                    float length = Vector3.Distance(lane[0], lane[1]);
                    if (d > laneRadius || along * length < ends || (1f - along) * length < ends) continue;
                }
                list.Add(y * w + x);
            }
        return list;
    }

    // What lies between the glass and the phone's outline on screen (the bezel, the rail): pixels whose ray onto the glass's plane
    // lands outside the glass's mesh box (by half a millimetre) but inside the phone's own box (drawn in half a millimetre).
    List<int> RimPixels(Renderer glass, GameObject device, Vector3 top, Vector3 up, int w, int h, Rect box)
    {
        var list = new List<int>();
        if (glass == null || cam == null) return list;
        MeshFilter mf = glass.GetComponent<MeshFilter>();
        Bounds local = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one * .1f);
        Transform gt = glass.transform;
        if (!DeviceBounds.TryGet(device, out Bounds solid)) return list;
        var plane = new Plane(up, top);
        float sx = Screen.width > 0 ? w / (float)Screen.width : 1f, sy = Screen.height > 0 ? h / (float)Screen.height : 1f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(box.xMin * sx), 0, w - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(box.xMax * sx), 0, w - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(box.yMin * sy), 0, h - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(box.yMax * sy), 0, h - 1);
        Vector3 gs = gt.lossyScale;
        float mx = .0005f / Mathf.Max(1e-5f, Mathf.Abs(gs.x)), mz = .0005f / Mathf.Max(1e-5f, Mathf.Abs(gs.z));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Ray ray = cam.ScreenPointToRay(new Vector3((x + .5f) / sx, (y + .5f) / sy, 0f));
                if (!plane.Raycast(ray, out float enter)) continue;
                Vector3 p = ray.GetPoint(enter);
                Vector3 q = gt.InverseTransformPoint(p);
                bool onGlass = q.x >= local.min.x - mx && q.x <= local.max.x + mx && q.z >= local.min.z - mz && q.z <= local.max.z + mz;
                if (onGlass) continue;
                Vector3 rel = p - solid.center, ext = solid.extents - Vector3.one * .0005f;   // the phone lies square on the mat: its box is its outline
                if (Mathf.Abs(rel.x) > ext.x || Mathf.Abs(rel.z) > ext.z) continue;
                list.Add(y * w + x);
            }
        return list;
    }

    static Color32 Median(Color32[] px, List<int> at)
    {
        if (px == null || at.Count == 0) return new Color32(0, 0, 0, 255);
        var r = new List<byte>(at.Count); var g = new List<byte>(at.Count); var b = new List<byte>(at.Count);
        foreach (int i in at) { r.Add(px[i].r); g.Add(px[i].g); b.Add(px[i].b); }
        r.Sort(); g.Sort(); b.Sort();
        int m = at.Count / 2;
        return new Color32(r[m], g[m], b[m], 255);
    }

    static Vector3 MeanShift(Color32[] with, Color32[] without, List<int> at)
    {
        if (with == null || without == null || at.Count == 0) return Vector3.zero;
        double r = 0, g = 0, b = 0;
        foreach (int i in at) { r += with[i].r - without[i].r; g += with[i].g - without[i].g; b += with[i].b - without[i].b; }
        return new Vector3((float)(r / at.Count), (float)(g / at.Count), (float)(b / at.Count));
    }

    struct SpeckCount { public int count; public float perHundred, bigPerThousand, bigPeak, medianSize, bigMedianSize; }

    // The specks among `at`: blobs (4-connected) of pixels standing SpeckOver (luma) over the frame without the coat; how many,
    // per 100 px and of 4 px or more per 1000 px (1080p pixels: divided by the screen's scale squared), their median size, and
    // the big ones' median peak over the bare frame (his target's way of being counted: Fix E2's report).
    static SpeckCount Specks(Color32[] with, Color32[] without, List<int> at, int w, int h, float sf)
    {
        var result = new SpeckCount();
        if (with == null || without == null || at.Count == 0) return result;
        var mask = new HashSet<int>();
        foreach (int i in at) if (Luma(with[i]) - Luma(without[i]) >= SpeckOver) mask.Add(i);
        var seen = new HashSet<int>();
        var sizes = new List<int>();
        var bigPeaks = new List<float>();
        var bigSizes = new List<int>();
        var queue = new Queue<int>();
        foreach (int start in mask)
        {
            if (!seen.Add(start)) continue;
            int size = 0;
            float peak = 0f;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                size++;
                peak = Mathf.Max(peak, Luma(with[i]) - Luma(without[i]));
                int x = i % w, y = i / w;
                if (x > 0 && mask.Contains(i - 1) && seen.Add(i - 1)) queue.Enqueue(i - 1);
                if (x < w - 1 && mask.Contains(i + 1) && seen.Add(i + 1)) queue.Enqueue(i + 1);
                if (y > 0 && mask.Contains(i - w) && seen.Add(i - w)) queue.Enqueue(i - w);
                if (y < h - 1 && mask.Contains(i + w) && seen.Add(i + w)) queue.Enqueue(i + w);
            }
            sizes.Add(size);
            if (size >= 4f * sf * sf) { bigPeaks.Add(peak); bigSizes.Add(size); }
        }
        float area = at.Count / Mathf.Max(1e-4f, sf * sf);
        result.count = sizes.Count;
        result.perHundred = sizes.Count / Mathf.Max(1f, area) * 100f;
        result.bigPerThousand = bigPeaks.Count / Mathf.Max(1f, area) * 1000f;
        bigPeaks.Sort();
        result.bigPeak = bigPeaks.Count > 0 ? bigPeaks[bigPeaks.Count / 2] : 0f;
        sizes.Sort();
        result.medianSize = sizes.Count > 0 ? sizes[sizes.Count / 2] / (sf * sf) : 0f;
        bigSizes.Sort();
        result.bigMedianSize = bigSizes.Count > 0 ? bigSizes[bigSizes.Count / 2] / (sf * sf) : 0f;   // Fix E3: the big ones are 2-3 px squares
        return result;
    }

    struct Ridges { public int counted; public float share, peak, between; }

    // A print's ridges in the frame with the coat hidden (its own patch drawn): within 0.75 of its radius, how many pixels stand
    // 25 or more over the glass beside it (the ring 1.15-1.5 radii out: the median there), the crests' height (the 95th
    // percentile) and the glass between them (the 25th percentile), each over that glass.
    Ridges RidgesOf(GrimeSpot print, Color32[] frame, int w, int h)
    {
        var result = new Ridges();
        if (print == null || frame == null || cam == null) return result;
        Vector3 n = print.Normal, c = print.Centre;
        Vector3 a = Vector3.ProjectOnPlane(cam.transform.right, n).normalized, b = Vector3.Cross(n, a).normalized;
        var inside = new List<float>();
        var ring = new List<float>();
        float sx = Screen.width > 0 ? w / (float)Screen.width : 1f, sy = Screen.height > 0 ? h / (float)Screen.height : 1f;
        float R = print.Radius;
        for (int i = 0; i < 64; i++)
            for (int j = 0; j < 64; j++)
            {
                float u = (i + .5f) / 64f * 2f - 1f, v = (j + .5f) / 64f * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v) * 1.5f;   // in radii
                if (d > 1.5f) continue;
                Vector3 s = cam.WorldToScreenPoint(c + (a * u + b * v) * (R * 1.5f));
                if (s.z <= 0f) continue;
                int x = Mathf.RoundToInt(s.x * sx), y = Mathf.RoundToInt(s.y * sy);
                if (x < 0 || y < 0 || x >= w || y >= h) continue;
                float L = Luma(frame[y * w + x]);
                if (d <= .75f) inside.Add(L);
                else if (d >= 1.15f) ring.Add(L);
            }
        if (inside.Count == 0 || ring.Count == 0) return result;
        ring.Sort();
        inside.Sort();
        float glassL = ring[ring.Count / 2];
        result.counted = inside.Count;
        result.share = inside.Count(L => L >= glassL + 25f) / (float)inside.Count;
        result.peak = inside[Mathf.Min(inside.Count - 1, (int)(inside.Count * .95f))] - glassL;
        result.between = inside[(int)(inside.Count * .25f)] - glassL;
        return result;
    }

    // Fix E3: the mean colour (0-255 a channel) over a (2k+1)-pixel window round a screen point (black when it falls off the frame).
    static Color WindowColour(Color32[] px, int w, int h, Vector3 at, int k, out int counted)
    {
        counted = 0;
        float sr = 0f, sg = 0f, sb = 0f;
        int cx = Mathf.RoundToInt(at.x), cy = Mathf.RoundToInt(at.y);
        for (int y = cy - k; y <= cy + k; y++)
            for (int x = cx - k; x <= cx + k; x++)
            {
                if (x < 0 || y < 0 || x >= w || y >= h) continue;
                Color32 c = px[y * w + x];
                sr += c.r; sg += c.g; sb += c.b;
                counted++;
            }
        return counted > 0 ? new Color(sr / counted, sg / counted, sb / counted, 1f) : Color.black;
    }

    static float LumaOf(Color c) => .299f * c.r + .587f * c.g + .114f * c.b;

    // Fix E3 (the Help glow): a lit spot's colour, the median of each channel over the pixels of its middle (within 0.6 of its
    // radius on screen) whose luma rose 40 or more from the frame before the press (black, 0 pixels, when it is off the frame).
    Color32 LitColour(GrimeSpot spot, Color32[] before, Color32[] after, int w, int h, out int counted)
    {
        counted = 0;
        if (before == null || after == null || before.Length != w * h || after.Length != w * h) return new Color32(0, 0, 0, 255);
        Vector3 c = cam.WorldToScreenPoint(spot.Centre);
        if (c.z <= 0f) return new Color32(0, 0, 0, 255);
        Vector3 across = Vector3.ProjectOnPlane(cam.transform.right, spot.Normal).normalized;
        float reach = ((Vector2)cam.WorldToScreenPoint(spot.Centre + across * spot.Radius) - (Vector2)c).magnitude * .6f;
        var rs = new List<int>();
        var gs = new List<int>();
        var bs = new List<int>();
        int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - reach)), x1 = Mathf.Min(w - 1, Mathf.CeilToInt(c.x + reach));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - reach)), y1 = Mathf.Min(h - 1, Mathf.CeilToInt(c.y + reach));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                if ((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y) > reach * reach) continue;
                Color32 a = before[y * w + x], b = after[y * w + x];
                if (LumaOf(new Color(b.r, b.g, b.b)) - LumaOf(new Color(a.r, a.g, a.b)) < 40f) continue;
                rs.Add(b.r);
                gs.Add(b.g);
                bs.Add(b.b);
            }
        counted = rs.Count;
        if (counted == 0) return new Color32(0, 0, 0, 255);
        rs.Sort();
        gs.Sort();
        bs.Sort();
        return new Color32((byte)rs[counted / 2], (byte)gs[counted / 2], (byte)bs[counted / 2], 255);
    }

    // Fix E3: a patch's rim, the median luma of 24 small windows on the ring at 0.75 of its radius (in its own plane), to judge a
    // dark centre against (his target's clumps are darker in the middle than at their edge; run 2's stains were not).
    float RimLuma(GrimeSpot spot, Color32[] px, int w, int h)
    {
        Vector3 n = spot.Normal;
        Vector3 across = Vector3.ProjectOnPlane(cam.transform.right, n).normalized, along = Vector3.Cross(n, across).normalized;
        var lumas = new List<float>();
        for (int i = 0; i < 24; i++)
        {
            float t = i / 24f * Mathf.PI * 2f;
            Vector3 p = cam.WorldToScreenPoint(spot.Centre + (across * Mathf.Cos(t) + along * Mathf.Sin(t)) * (spot.Radius * .75f));
            if (p.z <= 0f) continue;
            Color c = WindowColour(px, w, h, p, 1, out int counted);
            if (counted > 0) lumas.Add(LumaOf(c));
        }
        if (lumas.Count == 0) return 0f;
        lumas.Sort();
        return lumas[lumas.Count / 2];
    }

    // The mean of the three channels over a (2k+1)-pixel window round a screen point (0 when it falls off the frame).
    static float Window(Color32[] px, int w, int h, Vector3 at, int k, out int counted)
    {
        counted = 0;
        float sum = 0f;
        int cx = Mathf.RoundToInt(at.x), cy = Mathf.RoundToInt(at.y);
        for (int y = cy - k; y <= cy + k; y++)
            for (int x = cx - k; x <= cx + k; x++)
            {
                if (x < 0 || y < 0 || x >= w || y >= h) continue;
                Color32 c = px[y * w + x];
                sum += (c.r + c.g + c.b) / 3f;
                counted++;
            }
        return counted > 0 ? sum / counted : 0f;
    }

    static void SaveDiff(Color32[] a, Color32[] b, int w, int h, Rect box, string file)
    {
        if (a == null || b == null || a.Length != w * h || b.Length != w * h) return;
        var diff = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var pixels = new Color32[w * h];
        int x0 = Mathf.Clamp(Mathf.FloorToInt(box.xMin), 0, w - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(box.xMax), 0, w - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(box.yMin), 0, h - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(box.yMax), 0, h - 1);
        for (int i = 0; i < pixels.Length; i++)
        {
            int x = i % w, y = i / w;
            bool inBox = x >= x0 && x <= x1 && y >= y0 && y <= y1;
            int s = Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
            byte v = (byte)(s > PixelStep ? 255 : 0);
            pixels[i] = inBox ? new Color32(v, v, v, 255) : new Color32((byte)(v / 4), (byte)(v / 4), (byte)(v / 4), 255);
        }
        diff.SetPixels32(pixels);
        diff.Apply(false);
        try { File.WriteAllBytes(file, diff.EncodeToPNG()); }
        catch (Exception e) { Debug.Log("[Dirt check] couldn't save " + file + ": " + e.Message); }
        Destroy(diff);
    }

    static bool Solids(JobBase job, out Bounds b) => DeviceBounds.TryGet(job.gameObject, out b);

    // Call 3's raster: a world box's half width along a direction (its support: exact for any direction, not only the box's own axes).
    static float HalfAlong(Bounds b, Vector3 axis) => Mathf.Abs(b.extents.x * axis.x) + Mathf.Abs(b.extents.y * axis.y) + Mathf.Abs(b.extents.z * axis.z);

    // The device's box as it falls on the screen, in pixels.
    static Rect OnScreen(JobBase job)
    {
        if (!Solids(job, out Bounds b)) return default;
        return ScreenRect(b);
    }

    // A world box as it falls on the screen, in pixels.
    static Rect ScreenRect(Bounds b)
    {
        Camera cam = Camera.main;
        if (cam == null) return default;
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

    // The day's light held still while the dirt is photographed (Bench 5's way: CafeDaylight turns the sun with the clock).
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
            if (daylight == null) return;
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

    protected override void Restore()
    {
        PadRelease();
        timing = false;
        PutTheCapBack();
        DeviceGrime.LabHidden = false;
        BenchGlow.LabHidden = false;
        HoldTheLight(false);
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

/// <summary>
/// Fix E3, item 0 (the production audit, 8 Nov 2026: run 2's clumsy hand held 50-58 fps at the 60 cap for nineteen runs, then fell
/// to 24-25 for the last five, run after run; his "random little stutters"; his 7 Nov "for the game to better well optimized"):
/// what the dirt has made that is alive now, counted where FindObjectsByType can't see (Resources.FindObjectsOfTypeAll sees
/// DontSave and HideAndDontSave objects too, and prefab assets, which are left out). Per device the dirt makes a mask texture and
/// a patch mesh a spot, and a child "Dust coat" renderer and a wipe brick (a Texture3D) a coated part; the whole session shares
/// three materials and a blank mask. After a job's device has gone, none of the job's may be left: the dirt lab and the clumsy
/// hand take one census before a job and one after its device has gone, and fail on any growth; the session's totals (every
/// texture, mesh, material and render texture, and every object in the scene) are printed beside them, so a leak that isn't the
/// dirt's shows too.
/// </summary>
public struct DirtCensus
{
    public int bricks, texture3D, coats, grimes, spots, masks, patches, sharedMaterials, textures, meshes, materials, renderTextures, sceneObjects;

    public static DirtCensus Take()
    {
        // 9 Nov 2026 (integrator, run 3): the census counts ORPHANS, dirt that has outlived its device (a coat, grime or spot with
        // no live JobBase over it; a brick, mask or patch mesh no live coat or spot holds). Run 3 read the thrift watch, made by
        // the lab's day mid-job and alive in the café, as "+7 DustCoat, +8 spots": not a leak.
        var c = new DirtCensus();
        var owned = new HashSet<UnityEngine.Object>();
        foreach (DeviceGrime g in Resources.FindObjectsOfTypeAll<DeviceGrime>())
        {
            if (g == null || !g.gameObject.scene.IsValid()) continue;
            g.OwnedAssets(owned);
            if (g.GetComponentInParent<JobBase>() == null) c.grimes++;
        }
        foreach (GrimeSpot s in Resources.FindObjectsOfTypeAll<GrimeSpot>())
        {
            if (s == null || !s.gameObject.scene.IsValid()) continue;
            s.OwnedAssets(owned);
            if (s.GetComponentInParent<JobBase>() == null) c.spots++;
        }
        foreach (DustCoat d in Resources.FindObjectsOfTypeAll<DustCoat>())
            if (d != null && d.gameObject.scene.IsValid() && d.GetComponentInParent<JobBase>() == null) c.coats++;
        foreach (Texture3D t in Resources.FindObjectsOfTypeAll<Texture3D>())
        {
            if (t == null) continue;
            c.texture3D++;
            if (t.name.EndsWith(" (wipe brick)", System.StringComparison.Ordinal) && !owned.Contains(t)) c.bricks++;
        }
        foreach (Texture2D t in Resources.FindObjectsOfTypeAll<Texture2D>())
        {
            if (t == null) continue;
            c.textures++;
            if (t.name.EndsWith(" (mask)", System.StringComparison.Ordinal) && !owned.Contains(t)) c.masks++;
        }
        foreach (Mesh m in Resources.FindObjectsOfTypeAll<Mesh>())
        {
            if (m == null) continue;
            c.meshes++;
            if (m.name.EndsWith(" (dirt)", System.StringComparison.Ordinal) && !owned.Contains(m)) c.patches++;
        }
        foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
        {
            if (m == null) continue;
            c.materials++;
            string n = m.name;
            if (n.StartsWith("Dust coat (", System.StringComparison.Ordinal) || n.StartsWith("Bench dirt (", System.StringComparison.Ordinal)
                || n.StartsWith("Bench grease (", System.StringComparison.Ordinal)) c.sharedMaterials++;
        }
        c.renderTextures = Resources.FindObjectsOfTypeAll<RenderTexture>().Length;
        foreach (GameObject g in Resources.FindObjectsOfTypeAll<GameObject>()) if (g != null && g.scene.IsValid()) c.sceneObjects++;
        return c;
    }

    /// <summary>What is more now than <paramref name="before"/> ("" when nothing: the job left nothing behind). The dirt's own objects
    /// may never grow; every Texture3D may grow on the session's first job only (the engine may make one of its own, once). The shared
    /// grime materials are judged against the session's start by the caller (made once a session: three at most; a play session's
    /// HideAndDontSave objects outlive it in the editor, so an earlier session's three may still be counted).</summary>
    public string Grew(DirtCensus before, bool firstJob)
    {
        var grew = new List<string>();
        if (bricks > before.bricks) grew.Add($"wipe bricks +{bricks - before.bricks}");
        if (!firstJob && texture3D > before.texture3D) grew.Add($"Texture3D in all +{texture3D - before.texture3D}");
        if (coats > before.coats) grew.Add($"DustCoat +{coats - before.coats}");
        if (grimes > before.grimes) grew.Add($"DeviceGrime +{grimes - before.grimes}");
        if (spots > before.spots) grew.Add($"spots +{spots - before.spots}");
        if (masks > before.masks) grew.Add($"masks +{masks - before.masks}");
        if (patches > before.patches) grew.Add($"patch meshes +{patches - before.patches}");
        return string.Join(", ", grew);
    }

    public string Words => $"orphans: {bricks} wipe brick(s) ({texture3D} Texture3D in all), {coats} DustCoat, {grimes} DeviceGrime, {spots} spot(s), {masks} mask(s), {patches} patch mesh(es); {sharedMaterials} grime material(s)";

    public string Totals(DirtCensus before) =>
        $"every texture {textures - before.textures:+0;-0;0}, mesh {meshes - before.meshes:+0;-0;0}, material {materials - before.materials:+0;-0;0}, render texture {renderTextures - before.renderTextures:+0;-0;0}, " +
        $"object in the scene {sceneObjects - before.sceneObjects:+0;-0;0}";

    /// <summary>The median and the 95th percentile of frame times (seconds in, milliseconds out).</summary>
    public static void FrameStats(List<float> frames, out float medianMs, out float p95Ms)
    {
        medianMs = p95Ms = 0f;
        if (frames == null || frames.Count == 0) return;
        var o = new List<float>(frames);
        o.Sort();
        medianMs = o[o.Count / 2] * 1000f;
        p95Ms = o[Mathf.Clamp(Mathf.CeilToInt(o.Count * .95f) - 1, 0, o.Count - 1)] * 1000f;
    }
}
