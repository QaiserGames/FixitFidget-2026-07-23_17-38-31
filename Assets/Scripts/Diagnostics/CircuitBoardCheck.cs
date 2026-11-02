using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#if UNITY_EDITOR
using UnityEditor;
#endif

// ---------------------------------------------------------------------------
// THE CIRCUIT BOARD ON SCREEN, AND WHAT THE CLOSE-UP LEAVES BEHIND: A PLAY CHECK (his playtest of 1 Nov 2026)
//
// Fixit Fidget > Bench > Bench 10 - The circuit board on screen (lab, a check). His Day 4 (N170 at 40:48: "I can't work on it.
// Alright, that's a bug."; N176 at 42:25: "Alright, I guess frozen boot sequences don't work."): the board stood 0.6 m in front
// of a camera that stands 0.45-0.5 m from the mat, so the mat drew over it (E1's B1; the verifier's r4216). The café lab solved
// the circuit in code and never looked at the screen, so nothing caught it. This check looks at the screen. On a fresh Day 1
// in the lab (the lab's own save; nobody in the café), a phone frozen on start-up put on the bench by the check's own hand:
//   * from above, then from first person, the close-up opened: while the camera flies in the board is drawn in no frame (it
//     floated over the café, F2415); once the camera has landed it is drawn, nearer the camera than the mat under every corner
//     of it, and the photo FINDS it: the frame with it and the frame without it (the puzzle switched off for one frame)
//     differ over most of its box on screen and hardly at all in a band round the box. Every tile's middle on screen lies in
//     the board's box and the board's own hit test finds that tile there (its sums line up with what is drawn);
//   * the tiles pointed at and pressed as he does, in the settled close-up, from above and from first person: with the mouse
//     (the lab's own, made the game's pointer) and with the pad's cursor (a virtual pad; the cursor glided on, as Bench 3
//     does), each tile's middle names that tile on the hover card, the board's plate beside tile 1 names none, and four
//     presses on one tile (four clicks; A, RT, A, RT) each turn that tile a quarter and no other, so it ends as it was dealt;
//   * the card (F2416, F2502): no "Repair result" and no "Verified" before the charge has checked a tile; both once it has;
//   * from first person, the close-up opened and shut in the next frame, twice (Day 4: ThriftShelf.GiveWay shut it as Grace
//     reached the counter; r4056 k0193, k0211): the board is drawn in no frame;
//   * the cloth and the brush, mirrored in the hand as a reversed stroke leaves them, put down: no "BoxCollider does not
//     support negative scale or size" (E1's B13: the console on Day 1 and Day 2), and none the whole time;
//   * a second frozen phone put right in the first-person close-up by the labs' hand: "Fixed! · Perfect" over it; stepped back
//     from, its words go with the close-up the same frame (F2073: they hung over the café). The overhead side of that is the
//     Juice check's (its bench endings).
// Photos and report.txt go to Logs/Bench/circuit-board-check-<time>/. Nothing is saved in the scene; the lab's own save only.
//
// ITS FIRST RUN ON HIS MAC (1 Nov 2026, 18:31): "every tile's middle on screen lies in the board's box and hovers that tile (0 of
// 6)", from above and from first person. The lab was wrong, not the game. The photo check switches the puzzle off for one frame
// and back on, and the hover was measured in that same frame (PlayLab runs a nested step in place), before the puzzle's next
// LateUpdate had drawn the board again: its OnDisable hides the board, and TileAtScreenPoint names no tile while the board isn't
// drawn, as it must. It would have read 0 at the old 0.6 m too. The check also only asked the board's own sums, never the
// pointer the bench reads. Now the board is measured once it is drawn again, and the tiles are pointed at and pressed through
// the game's own pointer (GamePointer: the mouse, or the pad's cursor). A broken hover or press fails here.
// ---------------------------------------------------------------------------
public sealed class CircuitBoardCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.CircuitBoardCheck";

    protected override string Title => "Bench 10 - the circuit board on screen, and what the close-up leaves behind";
    protected override string Tag => "[Circuit board check]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Circuit board check] Asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Circuit board check (this Play session only)");
        go.AddComponent<CircuitBoardCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Bench",
            $"circuit-board-check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    const string Phone = "Assets/AssetsPrefabs/PhoneRepair.prefab";
    // The photo's bar: at least this share of the board's box changes between the frame with it and the frame without it, and
    // at most this share of a band round the box (so it is drawn where its box says). A sample changes when a channel moves by
    // more than PixelStep (0..1): the board's dark plate against the blue mat moves every channel far more.
    const float InsideAtLeast = .5f, AroundAtMost = .15f, PixelStep = .08f;

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    PlayerCarry carry;
    ItemInspector inspector;
    CustomerSpawner spawner;
    bool spawnerWas = true;
    StationInteractable bench;
    readonly List<GameObject> made = new List<GameObject>();
    // "BoxCollider does not support negative scale or size", heard while the check runs (a warning: PlayLab counts errors only).
    int negativeScale;
    readonly List<string> negativeScaleLines = new List<string>();
    // The lab's own mouse, the game's pointer while the tiles are pointed at with the mouse. His own mice are switched off
    // meanwhile, so a nudge of his can't take Mouse.current (as Bench 8's clumsy hand does), and come back after each turn.
    Mouse labMouse;
    readonly List<InputDevice> hisMice = new List<InputDevice>();
    Vector2 mouseSent;

    protected override void OnEnable()
    {
        base.OnEnable();
        Application.logMessageReceived += HeardWarning;
    }

    // Play stopped mid-run (Restore runs only when the check reaches its end): his own mice back on, the lab's mouse and pad
    // out. A mouse left switched off would leave the next Play session deaf to his.
    protected override void OnDisable()
    {
        base.OnDisable();
        Application.logMessageReceived -= HeardWarning;
        try { MouseOut(); } catch (Exception) { }
        try { PadOut(); } catch (Exception) { }
    }

    void HeardWarning(string message, string stack, LogType type)
    {
        if (type != LogType.Warning || message == null || message.IndexOf("negative scale", StringComparison.OrdinalIgnoreCase) < 0) return;
        negativeScale++;
        string flat = message.Replace('\n', ' ');
        if (negativeScaleLines.Count < 4) negativeScaleLines.Add(flat.Length <= 110 ? flat : flat.Substring(0, 50) + " ... " + flat.Substring(flat.Length - 55));
    }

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
        Note($"Unity in front: {(Application.isFocused ? "yes" : "no (the charge waits with the game in the background: the check moves it one tile by hand where it must)")}");

        // ---------- a phone frozen on start-up, set down on the bench ----------
        JobBase job = MakeFrozenPhone("Circuit board check phone", false, out CircuitPuzzle puzzle);
        if (job == null || puzzle == null) yield break;
        yield return SetDown(job, "the frozen phone");
        if (!StationInteractable.BenchHolds(job)) yield break;

        // ---------- 1. from above ----------
        yield return CloseUp("from above", job, puzzle, true);
        if (inspector.IsHoldingItem) inspector.CancelInspection();
        yield return AfterBlend();

        // ---------- 2. from first person: opened and shut in the next frame, then opened ----------
        bool firstPerson = view.SetFirstPerson(true);
        if (!firstPerson) Note("first person: the view wouldn't change (CafeViewMode.SetFirstPerson): the first-person parts run from above");
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return AfterBlend();
        yield return OpenedAndShutAtOnce(job, puzzle);
        yield return CloseUp(firstPerson ? "from first person" : "again from above", job, puzzle, false);

        // ---------- 3. the cloth and the brush going down, in the close-up ----------
        if (inspector.IsHoldingItem) yield return ToolsDown(job);
        Cleanup(job.gameObject, job);
        yield return AfterBlend();

        // ---------- 4. "Fixed! · Perfect" in the close-up, then stepping back ----------
        JobBase second = MakeFrozenPhone("Circuit board check phone, put right", true, out _);
        if (second == null) yield break;
        yield return SetDown(second, "a second frozen phone");
        if (!StationInteractable.BenchHolds(second)) yield break;
        if (firstPerson) view.SetFirstPerson(true);
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return AfterBlend();
        yield return FixedThenStepBack(second, firstPerson ? "first person" : "from above");

        Check(negativeScale == 0, $"no \"negative scale\" warning the whole time ({negativeScale}" +
                                  (negativeScaleLines.Count > 0 ? ": " + string.Join(" | ", negativeScaleLines) : "") + ")");
    }

    // ---------- the close-up and the board ----------

    IEnumerator CloseUp(string when, JobBase job, CircuitPuzzle puzzle, bool verdict)
    {
        Note($"---------- the close-up, {when} ----------");
        bool opened = inspector.BeginInspection(job);
        Check(opened, $"{when}: the close-up opens on the phone");
        if (!opened) yield break;
        // The fly-in: until the camera has landed, the board is drawn in no frame (it floated over the café at 40:49, F2415).
        int frames = 0, drawnFlying = 0;
        float until = Time.realtimeSinceStartup + 4f;
        while (Time.realtimeSinceStartup < until)
        {
            yield return null;
            if (inspector.CloseUpLive) break;
            frames++;
            if (puzzle.BoardShowing) drawnFlying++;
        }
        Check(inspector.CloseUpLive && drawnFlying == 0,
            $"{when}: while the camera flies in ({frames} frame(s)) the board is drawn in none of them ({drawnFlying}), and the camera lands");
        yield return Frames(3);
        Check(puzzle.BoardShowing && puzzle.Board != null, $"{when}: the camera has landed: the board is drawn");
        if (!puzzle.BoardShowing || puzzle.Board == null) yield break;
        if (verdict) NoVerdictYet(puzzle);
        Depth(when, puzzle);
        yield return InThePixels(when, puzzle);
        Hover(when, puzzle);
        yield return Photo((verdict ? "10" : "20") + "-board-" + when.Replace(' ', '-'));
        // Pointed at and pressed as he does (the header): the mouse, then the pad's cursor.
        yield return PointWithTheMouse(when, puzzle, verdict ? "14" : "24");
        yield return PointWithThePad(when, puzzle, verdict ? "15" : "25");
        if (verdict) yield return VerdictAfterTheFirstCheck(puzzle);
    }

    // Nearer the camera than the mat under every corner of its box on screen (a plane's nearest point under a box is a corner).
    void Depth(string when, CircuitPuzzle puzzle)
    {
        Camera cam = Camera.main;
        BenchStage stage = BenchStage.Instance;
        Vector3 eye = cam.transform.position, forward = cam.transform.forward;
        float board = Vector3.Dot(puzzle.Board.position - eye, forward);
        var top = new Plane(stage.MatUp, stage.MatToWorld(Vector2.zero, BenchStage.MatTop));
        Rect box = puzzle.BoardOnScreen;
        float mat = float.PositiveInfinity;
        foreach (Vector2 corner in new[] { new Vector2(box.xMin, box.yMin), new Vector2(box.xMax, box.yMin), new Vector2(box.xMin, box.yMax), new Vector2(box.xMax, box.yMax) })
        {
            Ray ray = cam.ScreenPointToRay(corner);
            if (top.Raycast(ray, out float enter)) mat = Mathf.Min(mat, Vector3.Dot(ray.GetPoint(enter) - eye, forward));
        }
        bool nearer = board > cam.nearClipPlane && board < mat - .01f;
        string matWords = float.IsInfinity(mat) ? "no mat under it" : $"the mat {mat * 100f:0.0} cm, so {board / mat * 100f:0} % of the way";
        Check(nearer, $"{when}: the board stands {board * 100f:0.0} cm from the camera, nearer than the mat under every corner of it " +
                      $"({matWords}; placed from the nearest thing behind it, {puzzle.NearestBehindBoard * 100f:0.0} cm)");
    }

    // The photo finds the board: the frame with it and the frame without it (the puzzle switched off for one frame) differ over
    // most of its box on screen and hardly at all in a band 16-40 px round the box. Both frames are kept as photos.
    IEnumerator InThePixels(string when, CircuitPuzzle puzzle)
    {
        yield return new WaitForEndOfFrame();
        Texture2D drawn = ScreenCapture.CaptureScreenshotAsTexture();
        Rect box = puzzle.BoardOnScreen;
        puzzle.enabled = false;
        yield return null;
        yield return new WaitForEndOfFrame();
        Texture2D switchedOff = ScreenCapture.CaptureScreenshotAsTexture();
        puzzle.enabled = true;
        float inside = Changed(drawn, switchedOff, box, 6f, 0f, out int insideSamples);
        float around = Changed(drawn, switchedOff, box, 16f, 24f, out int aroundSamples);
        string name = when.Replace(' ', '-');
        try
        {
            File.WriteAllBytes(Path.Combine(folder, $"11-{name}-board-drawn.jpg"), drawn.EncodeToJPG(88));
            File.WriteAllBytes(Path.Combine(folder, $"12-{name}-board-switched-off.jpg"), switchedOff.EncodeToJPG(88));
            photos += 2;
        }
        catch (Exception e) { Note("the two frames couldn't be saved: " + e.Message); }
        Destroy(drawn);
        Destroy(switchedOff);
        Check(insideSamples > 0 && inside >= InsideAtLeast && around <= AroundAtMost,
            $"{when}: the photo finds the board in its box on screen (x {box.xMin:0}-{box.xMax:0}, y {box.yMin:0}-{box.yMax:0} px): " +
            $"{inside * 100f:0} % of the box changes with it switched off (at least {InsideAtLeast * 100f:0} %), {around * 100f:0} % of a band round it " +
            $"(at most {AroundAtMost * 100f:0} %; {insideSamples} and {aroundSamples} samples)");
        // Switched back on, the board is drawn again at the puzzle's next LateUpdate; until then nothing on it can be pointed at
        // (OnDisable hid it). What follows measures it drawn: the first run measured the hover in this very frame (the header).
        yield return Await(() => puzzle.BoardShowing, 1f);
    }

    // The share of sample points whose colour differs between two shots by more than PixelStep in a channel: inside the box
    // (shrunk by `margin` px) when `band` is 0, else in a band `band` px wide from `margin` px outside it. Screen pixels from
    // the bottom left, as a screenshot's are.
    static float Changed(Texture2D a, Texture2D b, Rect box, float margin, float band, out int samples)
    {
        samples = 0;
        int changed = 0, w = Mathf.Min(a.width, b.width), h = Mathf.Min(a.height, b.height);
        var points = new List<Vector2>();
        if (band <= 0f)
        {
            Rect r = Rect.MinMaxRect(box.xMin + margin, box.yMin + margin, box.xMax - margin, box.yMax - margin);
            for (int i = 0; i < 32; i++)
                for (int j = 0; j < 20; j++)
                    points.Add(new Vector2(Mathf.Lerp(r.xMin, r.xMax, (i + .5f) / 32f), Mathf.Lerp(r.yMin, r.yMax, (j + .5f) / 20f)));
        }
        else
        {
            for (int row = 0; row < 3; row++)
            {
                float d = margin + band * row / 2f;
                for (int k = 0; k < 32; k++)
                {
                    float u = (k + .5f) / 32f;
                    points.Add(new Vector2(Mathf.Lerp(box.xMin, box.xMax, u), box.yMin - d));
                    points.Add(new Vector2(Mathf.Lerp(box.xMin, box.xMax, u), box.yMax + d));
                    points.Add(new Vector2(box.xMin - d, Mathf.Lerp(box.yMin, box.yMax, u)));
                    points.Add(new Vector2(box.xMax + d, Mathf.Lerp(box.yMin, box.yMax, u)));
                }
            }
        }
        foreach (Vector2 p in points)
        {
            int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
            if (x < 0 || y < 0 || x >= w || y >= h) continue;
            samples++;
            Color ca = a.GetPixel(x, y), cb = b.GetPixel(x, y);
            if (Mathf.Max(Mathf.Abs(ca.r - cb.r), Mathf.Max(Mathf.Abs(ca.g - cb.g), Mathf.Abs(ca.b - cb.b))) > PixelStep) changed++;
        }
        return samples > 0 ? changed / (float)samples : 0f;
    }

    // The board's own sums line up with what is drawn: each tile's middle on screen lies in the board's box (ContainsBoardPoint)
    // and its hit test (TileAtScreenPoint, what the bench asks of the pointer) finds that tile. Measured with the board drawn.
    void Hover(string when, CircuitPuzzle puzzle)
    {
        Camera cam = Camera.main;
        CircuitTile[] tiles = Tiles(puzzle);
        int lined = 0;
        foreach (CircuitTile tile in tiles)
        {
            Vector3 s = cam.WorldToScreenPoint(tile.transform.position);
            if (s.z > 0f && puzzle.ContainsBoardPoint(s) && puzzle.TileAtScreenPoint(s) == tile) lined++;
        }
        Check(puzzle.BoardShowing && tiles.Length > 0 && lined == tiles.Length,
            $"{when}: every tile's middle on screen lies in the board's box and the board's hit test finds that tile ({lined} of {tiles.Length}" +
            (puzzle.BoardShowing ? ")" : "; the board isn't drawn at the measure, and nothing can be pointed at on a board that isn't there)"));
    }

    // ---------- the tiles pointed at and pressed, as he does (the header) ----------

    // With the mouse: the lab's own made the game's pointer, each tile's middle named, then one tile clicked four times.
    IEnumerator PointWithTheMouse(string when, CircuitPuzzle puzzle, string photo)
    {
        const string by = "the mouse";
        Note($"---------- {when}: the tiles pointed at and clicked with {by} ----------");
        yield return MouseIn(when);
        yield return EachTileNamed(when, by, puzzle, MouseTo);
        yield return PressOneTile(when, by, puzzle, MouseTo, p => MouseClick(), p => "click",
            $"{photo}-{when.Replace(' ', '-')}-the-mouse-on-a-tile");
        MouseOut();
    }

    // With the pad: a virtual pad in hand, its cursor glided onto each tile's middle (Bench 3's way), then one tile pressed with
    // A and RT, twice each.
    IEnumerator PointWithThePad(string when, CircuitPuzzle puzzle, string photo)
    {
        const string by = "the pad's cursor";
        Note($"---------- {when}: the tiles pointed at and pressed with {by} ----------");
        yield return PadIn(when);
        yield return EachTileNamed(when, by, puzzle, PadTo);
        yield return PressOneTile(when, by, puzzle, PadTo,
            p => p % 2 == 0 ? PadPress(GamepadButton.South) : PadTrigger(true), p => p % 2 == 0 ? "A" : "RT",
            $"{photo}-{when.Replace(' ', '-')}-the-pad-on-a-tile");
        PadOut();
        yield return Frames(2);
    }

    // Each tile's middle on screen pointed at: the hover names that tile ("Signal tile n", ItemInspector.HoverName, the title of
    // the card by the pointer). Then the board's plate beside tile 1, where its IN mark stands on no tile: no tile named (it is
    // the tile under the pointer, never the nearest one).
    IEnumerator EachTileNamed(string when, string by, CircuitPuzzle puzzle, Func<Vector2, IEnumerator> pointAt)
    {
        CircuitTile[] tiles = Tiles(puzzle);
        int named = 0;
        var wrong = new List<string>();
        foreach (CircuitTile tile in tiles)
        {
            Vector2 at = OnScreenPx(tile.transform.position);
            yield return pointAt(at);
            string said = inspector.HoverName ?? "";
            if (puzzle.BoardShowing && said == tile.DisplayName) named++;
            else if (wrong.Count < 3)
            {
                Vector2 now = GamePointer.Position;
                wrong.Add($"over {tile.DisplayName} at ({at.x:0}, {at.y:0}) px it said \"{said}\", the pointer at ({now.x:0}, {now.y:0})");
            }
        }
        Check(tiles.Length > 0 && named == tiles.Length,
            $"{when}, {by}: pointed at each tile's middle, the hover names that tile ({named} of {tiles.Length}" +
            (wrong.Count > 0 ? "; " + string.Join("; ", wrong) : "") + (Application.isFocused ? "" : "; Unity was in the background") + ")");
        if (tiles.Length == 0) yield break;
        Vector2 plate = OnScreenPx(puzzle.Board.TransformPoint(tiles[0].transform.localPosition + Vector3.left * .95f));
        yield return pointAt(plate);
        string there = inspector.HoverName ?? "";
        Check(puzzle.ContainsBoardPoint(plate) && !there.StartsWith("Signal tile", StringComparison.Ordinal),
            $"{when}, {by}: on the board beside tile 1 (its IN mark, on no tile) the hover names no tile (\"{there}\")");
    }

    // One tile pressed four times: the last one the charge can't have reached (it stops at the first of the four tiles dealt
    // wrong, so never past the third). Each press turns that tile a quarter and no other, the bench saw it on that tile, and
    // four bring it back as it was dealt (the rest of the check sees the board it had). Photographed pointed at, before the
    // presses: the tile lit and its name on the card by the pointer.
    IEnumerator PressOneTile(string when, string by, CircuitPuzzle puzzle, Func<Vector2, IEnumerator> pointAt,
        Func<int, IEnumerator> press, Func<int, string> pressName, string photo)
    {
        CircuitRun run = puzzle.Run;
        CircuitTile[] tiles = Tiles(puzzle);
        int k = -1;
        for (int i = Mathf.Min(tiles.Length, run.Count) - 1; i >= 0; i--)
            if (!tiles[i].Locked) { k = i; break; }
        if (k < 0)
        {
            Check(false, $"{when}, {by}: a tile that can still be turned, to press (none of {tiles.Length})");
            yield break;
        }
        CircuitTile tile = tiles[k];
        int dealt = run.Turns(k);
        yield return pointAt(OnScreenPx(tile.transform.position));
        yield return Photo(photo);
        int turned = 0;
        var notes = new List<string>();
        for (int p = 0; p < 4; p++)
        {
            int[] before = TurnsOf(run);
            int presses = inspector.Presses;
            yield return press(p);
            int[] after = TurnsOf(run);
            int others = 0;
            for (int i = 0; i < after.Length; i++) if (i != k && after[i] != before[i]) others++;
            bool seen = inspector.Presses > presses;
            if (seen && inspector.LastPressTarget == tile && after[k] == (before[k] + 1) % 4 && others == 0) turned++;
            else if (notes.Count < 2)
                notes.Add($"the {pressName(p)}: {tile.DisplayName} went from {before[k]} to {after[k]} quarter turns, {others} other tile(s) turned, " +
                          (seen ? $"the bench took the press on \"{NameOf(inspector.LastPressTarget)}\"" : "the bench saw no press"));
        }
        Check(turned == 4 && run.Turns(k) == dealt,
            $"{when}, {by}: four presses on {tile.DisplayName} ({string.Join(", ", Enumerable.Range(0, 4).Select(pressName))}): each turned that tile " +
            $"a quarter and no other ({turned} of 4), and it is back as dealt ({run.Turns(k)} quarter turns, dealt {dealt})" +
            (notes.Count > 0 ? "; " + string.Join("; ", notes) : ""));
    }

    // The mouse: the lab's own in, his switched off, a first move (more than 4 px: PadInput takes the mouse as the device in
    // hand, and puts the pad's cursor away).
    IEnumerator MouseIn(string when)
    {
        PadOut();
        if (labMouse == null || !labMouse.added) labMouse = InputSystem.AddDevice<Mouse>("Circuit board check mouse");
        foreach (InputDevice d in InputSystem.devices)
            if (d is Mouse && d != labMouse && d.enabled) { InputSystem.DisableDevice(d); hisMice.Add(d); }
        labMouse.MakeCurrent();
        Vector2 middle = new Vector2(UnityEngine.Screen.width * .5f, UnityEngine.Screen.height * .5f);
        mouseSent = middle + new Vector2(30f, 0f);
        SendMouse(middle, false);
        yield return Frames(3);
        Check(Mouse.current == labMouse && !PadInput.UsingPad && !PadCursor.IsActive,
            $"{when}, the mouse: the lab's mouse is the one in hand (Mouse.current; the pad's cursor {(PadCursor.IsActive ? "up" : "away")})");
    }

    // The lab's mouse out, his own back on and the game's pointer again (with the lab's gone, Mouse.current would wait for his to
    // move, and the bench reads nothing meanwhile: GamePointer.Available).
    void MouseOut()
    {
        if (labMouse != null && labMouse.added) InputSystem.RemoveDevice(labMouse);
        labMouse = null;
        foreach (InputDevice d in hisMice)
            if (d != null && d.added && !d.enabled) InputSystem.EnableDevice(d);
        hisMice.Clear();
        Mouse now = Mouse.current;
        if (now != null && now.added && now.enabled) return;
        foreach (InputDevice d in InputSystem.devices)
            if (d is Mouse his && his.enabled) { his.MakeCurrent(); break; }
    }

    // The mouse at a point on screen (pixels from the bottom left), its button down or up; the game reads it the next frame.
    void SendMouse(Vector2 at, bool down)
    {
        if (labMouse == null || !labMouse.added) return;
        InputSystem.QueueStateEvent(labMouse, new MouseState { position = at, delta = at - mouseSent }.WithButton(MouseButton.Left, down));
        mouseSent = at;
    }

    IEnumerator MouseTo(Vector2 at)
    {
        SendMouse(at, false);
        yield return Frames(3);
    }

    IEnumerator MouseClick()
    {
        SendMouse(mouseSent, true);
        yield return Frames(2);
        SendMouse(mouseSent, false);
        yield return Frames(2);
    }

    // The pad: a virtual one plugged in and touched on the stick that moves the cursor (the left one with the bench's sticks
    // swapped): the game takes it as the one in hand and its cursor comes up. Not a button: at the bench A and RT act on what is
    // under the cursor, LB and RB take tools, B steps back, X picks the device up, Y turns it over.
    IEnumerator PadIn(string when)
    {
        PlugInPad("Circuit board check pad");
        // Well past PadInput's 0.35 once the stick's own dead zone is taken off (about 0.6 of it is left).
        Vector2 touch = new Vector2(.6f, 0f);
        PadHold(GameSettings.SwapBenchSticks ? new GamepadState { leftStick = touch } : new GamepadState { rightStick = touch });
        yield return Frames(2);
        PadRelease();
        yield return Frames(3);
        Check(PadInput.UsingPad && PadCursor.IsActive,
            $"{when}, the pad: the lab's pad is the one in hand and its cursor is on screen (in hand {PadInput.UsingPad}, cursor {PadCursor.IsActive})");
    }

    void PadOut()
    {
        if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
        pad = null;
    }

    IEnumerator PadTo(Vector2 at)
    {
        PadCursor.GlideTo(at);
        yield return Frames(2);
        yield return Await(() => !PadCursor.Gliding, 1.5f);
        yield return Frames(2);
    }

    static CircuitTile[] Tiles(CircuitPuzzle puzzle) =>
        puzzle.Board != null ? puzzle.Board.GetComponentsInChildren<CircuitTile>(true) : Array.Empty<CircuitTile>();

    static Vector2 OnScreenPx(Vector3 world)
    {
        Vector3 s = Camera.main.WorldToScreenPoint(world);
        return new Vector2(s.x, s.y);
    }

    static int[] TurnsOf(CircuitRun run)
    {
        var turns = new int[run.Count];
        for (int i = 0; i < turns.Length; i++) turns[i] = run.Turns(i);
        return turns;
    }

    static string NameOf(Component c) => c == null ? "nothing" : c is BenchInteractable part ? part.DisplayName : c.name;

    // No verdict before the charge has checked a tile (F2416, F2502: "Repair result: Rejected · Verified 0/7" before he had done
    // anything).
    void NoVerdictYet(CircuitPuzzle puzzle)
    {
        CircuitRun run = puzzle.Run;
        bool fresh = run.BestReached == 0 && !run.Halted && run.Retries == 0;
        Check(fresh && puzzle.ResultShown.Length == 0 && puzzle.VerifiedShown.Length == 0,
            $"the card before the charge has checked a tile: no verdict and no count (result \"{puzzle.ResultShown}\", count \"{puzzle.VerifiedShown}\"" +
            (fresh ? ")" : "; the charge had already checked one, so this says nothing)"));
    }

    // Once the charge has checked a tile, both lines. With the game in the background the charge waits, so the check's hand
    // gives it one long frame (one tile checked, as any frame checks at most one).
    IEnumerator VerdictAfterTheFirstCheck(CircuitPuzzle puzzle)
    {
        CircuitRun run = puzzle.Run;
        float until = Time.realtimeSinceStartup + 6f;
        while (run.BestReached == 0 && !run.Halted && Application.isFocused && Time.realtimeSinceStartup < until) yield return null;
        bool byHand = run.BestReached == 0 && !run.Halted;
        if (byHand) run.Tick(10f, true);
        yield return Frames(3);
        string what = run.Halted ? "it stopped at a bad joint" : $"{run.BestReached} let through";
        Check(puzzle.ResultShown.StartsWith("Repair result: ", StringComparison.Ordinal) && puzzle.VerifiedShown.StartsWith("Verified ", StringComparison.Ordinal),
            $"once the charge has checked a tile ({what}{(byHand ? ", by the check's hand" : "")}): \"{puzzle.ResultShown}\" and \"{puzzle.VerifiedShown}\"");
        yield return Photo("13-the-card-after-the-first-check");
    }

    // From first person, the close-up opened and shut in the next frame, twice (Day 4: ThriftShelf.GiveWay shut it as Grace
    // reached the counter, r4056 k0193 at 41:02.40 and k0211 at 41:03.00): the board is drawn in no frame.
    IEnumerator OpenedAndShutAtOnce(JobBase job, CircuitPuzzle puzzle)
    {
        Note("---------- the close-up opened and shut in the next frame (Day 4's give-way) ----------");
        int before = puzzle.FramesDrawn, opens = 0;
        for (int k = 0; k < 2; k++)
        {
            if (inspector.BeginInspection(job)) opens++;
            yield return null;
            if (inspector.IsHoldingItem) inspector.CancelInspection();
            yield return Frames(12);
        }
        yield return AfterBlend();
        Check(opens == 2 && puzzle.FramesDrawn == before && !puzzle.BoardShowing,
            $"opened and shut in the next frame ({opens} of 2 opened): the board drawn in {puzzle.FramesDrawn - before} frame(s) (it flashed over first person on Day 4)");
    }

    // ---------- the tools going down ----------

    // The cloth and the brush taken into the hand, mirrored as a reversed stroke leaves them (HoldAt flips their x with the
    // stroke), held a few frames over the phone, then put down: no "negative scale" warning (E1's B13), and home the right way
    // round.
    IEnumerator ToolsDown(JobBase job)
    {
        Note("---------- the cloth and the brush, mirrored in the hand, put down ----------");
        Camera cam = Camera.main;
        BenchStage stage = BenchStage.Instance;
        FieldInfo mirrorField = typeof(ToolPickup).GetField("mirror", BindingFlags.Instance | BindingFlags.NonPublic);
        bool canMirror = mirrorField != null && mirrorField.FieldType == typeof(float);
        if (!canMirror) Note("ToolPickup has no float 'mirror' to set: the tools go down unmirrored, which proves little");
        // 2 Nov 2026 (the merged run): straight after the pad's cursor checks the pointer still read as moving (BenchFeel's
        // stroke speed eases down), so HoldAt took it for a stroke and set the cloth's mirror back to +1 ("the case wasn't
        // staged"); the brush, a moment later, was fine. The mirror is staged once the pointer stands still, as a hand that
        // stops before it reverses would leave it.
        float still = Time.realtimeSinceStartup + 1.5f;
        while (BenchFeel.StrokeVelocity.sqrMagnitude >= 400f && Time.realtimeSinceStartup < still) yield return null;
        foreach (ToolType kind in new[] { ToolType.Cloth, ToolType.Brush })
        {
            ToolPickup tool = FindObjectsByType<ToolPickup>(FindObjectsInactive.Exclude).FirstOrDefault(t => t.tool == kind && !t.IsStandIn && !t.InHand && !t.Returning);
            if (tool == null) { Note($"no {kind} lying on the tool rest: left out"); continue; }
            int heard = negativeScale;
            tool.SetSelected(true);
            if (canMirror) mirrorField.SetValue(tool, -1f);
            Vector3 tip = job.transform.position + stage.MatUp * .01f;
            for (int f = 0; f < 4; f++)
            {
                tool.HoldAt(tip, stage.MatUp, cam, false, false, Time.deltaTime);
                yield return null;
            }
            bool mirrored = tool.transform.localScale.x < 0f;
            tool.SetSelected(false);
            yield return Seconds(.6f);   // home: a short flight (0.2 s), tool.down as it lands
            Check(mirrored && negativeScale == heard && !tool.InHand && !tool.Returning && tool.transform.localScale.x > 0f,
                $"the {tool.displayName} ({(mirrored ? "mirrored in the hand, as a reversed stroke leaves it" : "NOT mirrored: the case wasn't staged")}), put down: home the right way round, " +
                $"and no \"negative scale\" warning ({negativeScale - heard})");
        }
    }

    // ---------- the toast goes with the close-up ----------

    // The second phone put right in the close-up by the labs' hand (its wires all turned right before, so the charge runs
    // straight through: Perfect): "Fixed! · Perfect" pops over it; stepped back from (B, ○), its words go with the close-up the
    // same frame (F2073 at 35:05: they hung over the café).
    IEnumerator FixedThenStepBack(JobBase job, string when)
    {
        Note($"---------- \"Fixed! · Perfect\" in the close-up, then stepping back ({when}) ----------");
        bool opened = inspector.BeginInspection(job);
        Check(opened, $"{when}: the close-up opens on the second phone");
        if (!opened) yield break;
        yield return AfterBlend();
        int finishes = Juice.Finishes;
        CafeLabDirector.FinishByHand(job);
        float until = Time.realtimeSinceStartup + 3f;
        while (Juice.Finishes == finishes && Time.realtimeSinceStartup < until) yield return null;
        yield return Seconds(.6f);   // the words come a beat after the wake
        int up = Juice.BenchWordsUp;
        Check(Juice.Finishes == finishes + 1 && Juice.LastWords.StartsWith("Fixed!", StringComparison.Ordinal) && up >= 1,
            $"{when}: put right in the close-up, \"{Juice.LastWords}\" pops over it ({up} of the close-up's words up; {job.Grade})");
        yield return Photo("40-fixed-in-the-close-up");
        inspector.StepBack();
        yield return null;
        Check(!inspector.IsHoldingItem && Juice.BenchWordsUp == 0,
            $"{when}: stepped back (B, ○), the close-up's words go with it the same frame ({Juice.BenchWordsUp} still up; they hung over the café for 2.1 s)");
        yield return AfterBlend();
        yield return Photo("41-stepped-back");
    }

    // ---------- the phone, the bench, the view ----------

    // A phone frozen on start-up (its Software fault: the circuit), made as a customer's device is made (no customer: the check's
    // hand opens its close-up). aligned: every wire already turned right, so the charge never stops on it.
    JobBase MakeFrozenPhone(string name, bool aligned, out CircuitPuzzle puzzle)
    {
        puzzle = null;
        GameObject prefab = null;
#if UNITY_EDITOR
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Phone);
#endif
        if (prefab == null) { Check(false, "loads " + Phone); return null; }
        DeviceDefinition onPrefab = prefab.GetComponent<DeviceDefinition>();
        int fault = onPrefab != null && onPrefab.faults != null ? Array.FindIndex(onPrefab.faults, f => f != null && f.type == FaultType.Software) : -1;
        if (fault < 0) { Check(false, "the phone has its frozen start-up fault (Software: the circuit)"); return null; }
        GameObject device = Instantiate(prefab, bench.StandPoint.position + Vector3.up * 1.2f, Quaternion.identity);
        device.name = name;
        made.Add(device);
        var definition = device.GetComponent<DeviceDefinition>();
        JobBase job = device.GetComponent<JobBase>();
        if (definition == null || job == null) { Check(false, name + " has a definition and a job"); return null; }
        DeviceFault chosen = definition.GetFault(fault);
        definition.ApplyFault(fault);
        job.Configure(new Job
        {
            kind = JobKind.Repair, devicePrefab = prefab, deviceName = definition.displayName, faultIndex = fault,
            faultType = chosen.type, faultDescription = chosen.description, payout = chosen.payout, number = 1, color = Color.white
        });
        puzzle = device.GetComponentInChildren<CircuitPuzzle>();
        Check(puzzle != null, $"{name}: \"{chosen.description}\" has its circuit");
        if (puzzle != null && aligned)
        {
            CircuitRun run = puzzle.Run;
            for (int i = 0; i < run.Count; i++)
                for (int t = 0; t < 4 && !run.IsAligned(i); t++) run.Turn(i);
        }
        return job;
    }

    // Ace takes it and sets it down on the bench, from above (as the Bench 5 check does), standing at the bench.
    IEnumerator SetDown(JobBase job, string what)
    {
        if (view.FirstPersonSelected) { view.SetFirstPerson(false); yield return AfterBlend(); }
        carry.TryPickUp(job);
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Seconds(.8f);
        bench.Interact(interactor);
        Check(StationInteractable.BenchHolds(job), $"{what}: set down on the bench");
        yield return Seconds(.6f);
    }

    void Cleanup(GameObject device, JobBase job)
    {
        if (inspector.IsHoldingItem) inspector.CancelInspection();
        if (job != null) foreach (DropSpot spot in FindObjectsByType<DropSpot>()) spot.Release(job);
        Destroy(device);   // a carried one leaves Ace's hands with it (PlayerCarry forgets what's gone)
        made.Remove(device);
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

    protected override void Restore()
    {
        MouseOut();
        PadOut();
        foreach (ToolPickup tool in FindObjectsByType<ToolPickup>(FindObjectsInactive.Exclude))
            if (tool != null && tool.InHand) tool.SetSelected(false);
        if (inspector != null && inspector.IsHoldingItem) inspector.CancelInspection();
        foreach (GameObject g in made)
            if (g != null)
            {
                JobBase j = g.GetComponent<JobBase>();
                if (j != null) foreach (DropSpot spot in FindObjectsByType<DropSpot>()) spot.Release(j);
                Destroy(g);
            }
        made.Clear();
        if (spawner != null) spawner.enabled = spawnerWas;
    }
}
