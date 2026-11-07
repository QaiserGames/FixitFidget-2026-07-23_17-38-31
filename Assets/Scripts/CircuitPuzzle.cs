using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

// A diagnostic projection belonging to one device. The run persists when its view closes.
//
// HIS PLAYTEST OF 1 NOV 2026 (N170 at 40:48, "I can't work on it. Alright, that's a bug."; N176 at 42:25, "Alright, I guess
// frozen boot sequences don't work."; E1's B1, the verifier's r4216). The board stood 0.6 m in front of the camera, but the
// close-up's camera stands 0.445-0.496 m from the mat (each device's benchLayout.cameraDistance), so the board sat about 11 cm
// under the bench top: it floated over the café while the camera flew in, and the mat and the tools drew over it once the
// camera landed. Every circuit job was blocked. Now:
//   * it stands BoardShare (70 %) of the way from the camera to the nearest thing behind it on screen (the mat's top, or
//     anything solid standing on it), never past it, and never farther than the 0.6 m it stood at before. Its size is worked
//     out from its depth, so on screen it is the same board at any depth, and the tiles' hover (TileAtScreenPoint, on the
//     board's own plane) and its box on screen (ContainsBoardPoint) still line up with what is drawn;
//   * it and its card are drawn only while the close-up is the live view and has landed (ItemInspector.CloseUpLive): never
//     over the café during the fly-in, never for a frame over first person when the close-up opens and is shut at once
//     (r4056 k0193, k0211). The charge waits for it, so it never moves while the board can't be seen; with the game in the
//     background the board stays drawn and the charge waits;
//   * the card gives no verdict before the charge has checked a tile: "Repair result: Rejected" and "Verified 0 / 7" stood
//     on it before he had done anything (F2416 at 40:50, F2502 at 42:18). They come with the first check.
[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public sealed class CircuitPuzzle : MonoBehaviour
{
    [Header("Board")]
    [SerializeField, Range(2, 6)] private int gridWidth = 4;
    [SerializeField, Range(1, 6)] private int gridHeight = 4;
    [SerializeField, Min(1)] private int scrambledTiles = 4;
    [SerializeField, Min(2)] private int minimumRouteTiles = 6;
    [SerializeField, Min(2)] private int maximumRouteTiles = 9;
    [Tooltip("0 creates a fresh layout per job. Set a nonzero seed to reproduce a board.")]
    [SerializeField] private int layoutSeed;
    [Header("Timing")]
    [SerializeField, Min(0.25f)] private float secondsPerTile = 4f;
    [Tooltip("Retry speed through locked tiles. Unverified tiles retain their full interval.")]
    [SerializeField, Min(0.05f)] private float secondsPerVerifiedTile = 0.3f;
    [Tooltip("Hold Space while inspecting to accelerate the pulse. Travel remains visible; this does not speed up customers or the day.")]
    [SerializeField, Range(1f, 8f)] private float fastForwardMultiplier = 4f;
    [Header("Presentation")]
    [Tooltip("Required asset reference so the board shader is included in player builds.")]
    [SerializeField] private Material boardMaterial;
    [SerializeField, Range(0.2f, 0.5f)] private float viewportHeight = 0.36f;

    private readonly Color plateColor = new Color(0.035f, 0.09f, 0.12f);
    private readonly Color wireColor = new Color(0.18f, 0.65f, 0.72f);
    private readonly Color liveColor = new Color(0.3f, 0.92f, 0.62f);
    private readonly Color warningColor = new Color(1f, 0.58f, 0.18f);
    private readonly List<CircuitTile> tiles = new List<CircuitTile>();
    private readonly List<Renderer[]> wires = new List<Renderer[]>();
    private MaterialPropertyBlock tint;
    private CircuitRun run;
    private JobBase job;
    private ItemInspector inspector;
    private Camera viewCamera;
    private Transform panel, marker;
    private Renderer markerRenderer;
    private GameObject hud;
    private RectTransform hudRect;
    private TextMeshProUGUI status;
    private TextMeshProUGUI instruction, progressLabel, resultLabel, retryCost, boostLabel;
    private RectTransform progressFill;
    private Button retry;
    private TextMeshProUGUI retryLabel;
    private Rect boardScreenRect;
    private int lastReached = -1;
    private bool lastHalted;
    private bool visible;
    private bool boostRequiresRelease = true;
    public bool IsBoosting { get; private set; }

    /// <summary>The board stands this share of the way from the camera to the nearest thing behind it (1 Nov: the header).</summary>
    public const float BoardShare = .7f;
    // Never farther than it stood before 1 Nov (where nothing is nearer it stands where it did), its front (the marker and the
    // numbers stand about 2 % of its depth proud of it) always past the near clip, and the lines that look for what is behind
    // it this long. Its middle on screen (viewport), as it always was.
    private const float FarthestDepth = .6f, NearClipMargin = .05f, SightReach = 3f;
    private const float BoardMiddleX = .5f, BoardMiddleY = .58f;
    private static readonly RaycastHit[] behind = new RaycastHit[16];

    // ---------- what the labs read (1 Nov; Bench 10, the circuit board on screen) ----------
    /// <summary>The board and its card are drawn now (the close-up is the live view, landed).</summary>
    public bool BoardShowing => visible;
    /// <summary>The board (null until it was first shown): the labs measure its depth and find its tiles.</summary>
    public Transform Board => panel;
    /// <summary>The board's box on screen, pixels from the bottom left, as last placed.</summary>
    public Rect BoardOnScreen => boardScreenRect;
    /// <summary>How far in front of the camera the board stands (along its forward, metres), as last placed.</summary>
    public float BoardDepthNow { get; private set; }
    /// <summary>The nearest thing behind the board it was placed from (metres along the camera's forward; infinity: none).</summary>
    public float NearestBehindBoard { get; private set; } = float.PositiveInfinity;
    /// <summary>Frames the board has been drawn, all told (a close-up opened and shut at once must add none).</summary>
    public int FramesDrawn { get; private set; }
    /// <summary>The card's verdict and its count as shown ("" until the charge has checked a tile).</summary>
    public string ResultShown => resultLabel != null ? resultLabel.text : "";
    public string VerifiedShown => progressLabel != null ? progressLabel.text : "";

    public CircuitRun Run { get { EnsureInitialized(); return run; } }
    public int TotalTasks => Run.Count;
    public int RemainingTasks => Run.RemainingTasks;
    public bool Finished => Run.Finished;
    public bool IsBeingInspected => isActiveAndEnabled && job != null && inspector != null
        && inspector.isActiveAndEnabled && inspector.FocusedItem == job
        && inspector.IsAtWorkbench && Time.timeScale > 0f
        && !(DayClock.Instance != null && DayClock.Instance.DayOver);

    private void Awake() => EnsureInitialized();

    // Rules initialize independently of Awake order, rendering, and camera availability.
    public void EnsureInitialized()
    {
        if (run != null) return;
        gridWidth = Mathf.Clamp(gridWidth, 2, 6);
        gridHeight = Mathf.Clamp(gridHeight, 1, 6);
        job = GetComponentInParent<JobBase>();
        run = new CircuitRun(gridWidth, gridHeight, Mathf.Max(1, scrambledTiles), secondsPerTile,
            layoutSeed == 0 ? Guid.NewGuid().GetHashCode() : layoutSeed,
            minimumRouteTiles, maximumRouteTiles, secondsPerVerifiedTile);
    }

    private void LateUpdate()
    {
        if (inspector == null) inspector = FindAnyObjectByType<ItemInspector>();
        if (viewCamera == null) viewCamera = Camera.main;
        // Drawn only while the close-up is the live view and has landed (1 Nov: the header).
        bool shown = IsBeingInspected && viewCamera != null && inspector.CloseUpLive;
        if (shown && panel == null) BuildView();
        shown &= panel != null && hud != null;
        SetVisible(shown);
        if (!shown) return;
        FramesDrawn++;
        PlaceProjection();
        // The charge runs, and the keys count, only with the game in front (as before); in the background it waits, drawn.
        bool focused = Application.isFocused;
        // Space, or LT held on a controller. Y retries a blocked signal.
        UpdateBoost(BoostHeld);
        if (focused && run.Halted && PadInput.Pressed(PadButton.North)) RetryFromButton();
        run.Tick(Time.deltaTime, focused, IsBoosting ? fastForwardMultiplier : 1f);
        // The charge moving on, stopping at a bad joint, or getting through (before Refresh notes the change).
        if (lastReached >= 0 && run.Reached > lastReached) Sfx.Play(run.Finished ? "circuit.done" : "circuit.step", transform.position);
        if (run.Halted && !lastHalted) Sfx.Play("circuit.fizzle", transform.position);
        if (run.Halted || run.Finished) ResetBoost();
        if (run.Reached != lastReached || run.Halted != lastHalted) Refresh();
        UpdateMarker();
        UpdateStatus();
    }

    public bool ContainsHudPoint(Vector2 point) => visible && hudRect != null
        && RectTransformUtility.RectangleContainsScreenPoint(hudRect, point);
    public bool ContainsBoardPoint(Vector2 point) => visible && boardScreenRect.Contains(point);

    // Use the displayed plane: fixed-step physics poses can lag the inspection camera.
    public CircuitTile TileAtScreenPoint(Vector2 point)
    {
        if (!visible || !IsBeingInspected || panel == null || viewCamera == null) return null;
        Ray ray = viewCamera.ScreenPointToRay(point);
        var plane = new Plane(panel.forward, panel.position);
        if (!plane.Raycast(ray, out float distance)) return null;
        Vector3 local = panel.InverseTransformPoint(ray.GetPoint(distance));
        for (int i = 0; i < tiles.Count; i++)
        {
            Vector3 centre = CellPosition(i);
            if (Mathf.Abs(local.x - centre.x) <= 0.48f && Mathf.Abs(local.y - centre.y) <= 0.48f)
                return tiles[i];
        }
        return null;
    }

    private void SetVisible(bool on)
    {
        visible = on;
        if (!on) ResetBoost();
        if (panel != null && panel.gameObject.activeSelf != on) panel.gameObject.SetActive(on);
        if (hud != null && hud.activeSelf != on) hud.SetActive(on);
    }

    private static bool BoostHeld => Keyboard.current != null && Keyboard.current.spaceKey.isPressed
        || PadInput.LeftTrigger > .5f;
    // The boost's button as its icon (19 Oct 2026): Space, or L2 (LT, ZL) on a pad; never in brackets (ControlHints).
    private static string BoostKey => ControlHints.Boost;

    private void UpdateBoost(bool held)
    {
        if (!visible || !IsBeingInspected || !Application.isFocused || run.Halted || run.Finished)
        {
            ResetBoost();
            return;
        }
        // A key held through a pause, retry or inspection change must be released
        // before it can accelerate this run again. No sticky boost on returning.
        if (!held) boostRequiresRelease = false;
        IsBoosting = held && !boostRequiresRelease;
    }

    private void ResetBoost()
    {
        IsBoosting = false;
        boostRequiresRelease = true;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) ResetBoost();
    }

    public void HideForInspection() => SetVisible(false);
    private void OnDisable() => SetVisible(false);
    private void OnDestroy()
    {
        if (panel != null) Destroy(panel.gameObject);
        if (hud != null) Destroy(hud);
    }

    private void BuildView()
    {
        EnsureInitialized();
        if (boardMaterial == null)
        {
            Debug.LogError("CircuitPuzzle needs its board material assigned. No repair credit was awarded.", this);
            enabled = false;
            return;
        }
        panel = new GameObject("Circuit projection").transform;
        panel.gameObject.SetActive(false);
        MakeBlock(panel, new Vector3(0f, 0f, 0.2f),
            new Vector3(gridWidth + 1.8f, gridHeight + 0.8f, 0.08f), plateColor);
        for (int i = 0; i < run.Count; i++)
        {
            var tileRoot = new GameObject($"Signal tile {i + 1}").transform;
            tileRoot.SetParent(panel, false);
            tileRoot.localPosition = CellPosition(i);
            Renderer backing = MakeBlock(tileRoot, Vector3.zero, new Vector3(0.94f, 0.94f, 0.06f), plateColor * 1.7f);
            BoxCollider hit = tileRoot.gameObject.AddComponent<BoxCollider>();
            hit.size = new Vector3(0.96f, 0.96f, 0.3f);
            var wire = new GameObject("Rotating wire").transform;
            wire.SetParent(tileRoot, false);
            wire.localPosition = new Vector3(0, 0, -0.09f);
            MakeBlock(wire, Vector3.zero, new Vector3(0.19f, 0.19f, 0.025f), wireColor);
            foreach (CircuitRun.Side side in new[] { CircuitRun.Side.Up, CircuitRun.Side.Right, CircuitRun.Side.Down, CircuitRun.Side.Left })
            {
                if ((run.RequiredOpenings(i) & side) == 0) continue;
                Vector3 dir = side == CircuitRun.Side.Up ? Vector3.up : side == CircuitRun.Side.Down ? Vector3.down
                    : side == CircuitRun.Side.Left ? Vector3.left : Vector3.right;
                bool vertical = dir.y != 0;
                MakeBlock(wire, dir * 0.22f, vertical ? new Vector3(0.12f, 0.46f, 0.025f)
                    : new Vector3(0.46f, 0.12f, 0.025f), wireColor);
                // Fixed port marks show the requested route even when the wire is wrong.
                MakeBlock(tileRoot, dir * 0.46f + Vector3.back * 0.1f, new Vector3(0.09f, 0.09f, 0.025f), Color.white);
            }
            MakeLabel(tileRoot, (i + 1).ToString(), new Vector3(-0.3f, 0.3f, -0.19f));
            CircuitTile tile = tileRoot.gameObject.AddComponent<CircuitTile>();
            tile.Build(this, i, wire, backing, plateColor * 1.7f);
            tiles.Add(tile);
            wires.Add(wire.GetComponentsInChildren<Renderer>());
        }
        MakeLabel(panel, "IN", CellPosition(0) + Vector3.left * 0.95f);
        MakeLabel(panel, "OUT", CellPosition(run.Count - 1) + Vector3.right * 0.95f);
        markerRenderer = MakeBlock(panel, CellPosition(0) + Vector3.back * 0.25f,
            new Vector3(0.16f, 0.16f, 0.035f), Color.white);
        marker = markerRenderer.transform;
        BuildHud();
        Refresh();
    }

    private Vector3 CellPosition(int index)
    {
        var cell = run.Position(index);
        return new Vector3(cell.X - (gridWidth - 1) * 0.5f, cell.Y - (gridHeight - 1) * 0.5f, 0f);
    }

    // Camera-facing projection, independent of the device's imported scale and rotation. Its depth: between the camera and
    // the nearest thing behind it (1 Nov: the header); its size follows its depth, so on screen it is the same at any depth.
    private void PlaceProjection()
    {
        float depth = BoardDepth();
        float worldHeight = viewCamera.orthographic ? viewCamera.orthographicSize * 2f
            : 2f * depth * Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * 0.5f);
        float tileScale = Mathf.Min(worldHeight * viewportHeight / (gridHeight + 0.8f),
            worldHeight * viewCamera.aspect * 0.62f / (gridWidth + 1.8f));
        panel.SetPositionAndRotation(viewCamera.ViewportToWorldPoint(new Vector3(BoardMiddleX, BoardMiddleY, depth)), viewCamera.transform.rotation);
        panel.localScale = Vector3.one * tileScale;
        Vector3 lo = viewCamera.WorldToScreenPoint(panel.TransformPoint(new Vector3(-(gridWidth + 1.8f) / 2f, -(gridHeight + 0.8f) / 2f, 0f)));
        Vector3 hi = viewCamera.WorldToScreenPoint(panel.TransformPoint(new Vector3((gridWidth + 1.8f) / 2f, (gridHeight + 0.8f) / 2f, 0f)));
        boardScreenRect = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
    }

    // BoardShare of the way to the nearest thing behind the board, never farther than it stood before, never into the near clip.
    private float BoardDepth()
    {
        float nearest = NearestBehind();
        float depth = Mathf.Min(FarthestDepth, nearest * BoardShare);
        depth = Mathf.Max(depth, viewCamera.nearClipPlane + NearClipMargin);
        NearestBehindBoard = nearest;
        BoardDepthNow = depth;
        return depth;
    }

    // The nearest thing behind the board on screen, as a depth along the camera's forward: the mat's top (BenchStage) where the
    // lines through the board's corners, edges and middle meet it, and anything solid those lines meet first (the device, a
    // tool, the tray; the board's own tiles left out). Infinity when nothing is there. The mat's top is a plane, so its nearest
    // point under the board is one of its corners; the edges and the middle are for things standing on it.
    private float NearestBehind()
    {
        Vector2 half = BoardHalfViewport();
        Vector3 eye = viewCamera.transform.position, forward = viewCamera.transform.forward;
        BenchStage stage = BenchStage.Instance;
        bool onMat = stage != null;
        Plane matTop = onMat ? new Plane(stage.MatUp, stage.MatToWorld(Vector2.zero, BenchStage.MatTop)) : default;
        float nearest = float.PositiveInfinity;
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                Ray ray = viewCamera.ViewportPointToRay(new Vector3(BoardMiddleX + i * half.x, BoardMiddleY + j * half.y, 0f));
                if (onMat && matTop.Raycast(ray, out float enter))
                    nearest = Mathf.Min(nearest, Vector3.Dot(ray.GetPoint(enter) - eye, forward));
                int hits = Physics.RaycastNonAlloc(ray, behind, SightReach, ~0, QueryTriggerInteraction.Ignore);
                for (int h = 0; h < hits; h++)
                {
                    Collider solid = behind[h].collider;
                    if (solid == null || panel != null && solid.transform.IsChildOf(panel)) continue;
                    nearest = Mathf.Min(nearest, Vector3.Dot(behind[h].point - eye, forward));
                }
            }
        return nearest;
    }

    // Half the board's size on screen, as shares of the screen's width and height: PlaceProjection's sums without the depth
    // (its size follows its depth, so this is the same at any depth).
    private Vector2 BoardHalfViewport()
    {
        float aspect = Mathf.Max(.01f, viewCamera.aspect);
        float tile = Mathf.Min(viewportHeight / (gridHeight + 0.8f), aspect * 0.62f / (gridWidth + 1.8f));
        return new Vector2(tile * (gridWidth + 1.8f) * .5f / aspect, tile * (gridHeight + 0.8f) * .5f);
    }

    private Renderer MakeBlock(Transform parent, Vector3 pos, Vector3 size, Color color)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Circuit visual";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        Collider collider = go.GetComponent<Collider>();
        collider.enabled = false; // Destroy is deferred; never leave one-frame ray blockers.
        Destroy(collider);
        Renderer renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = boardMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Colorize(renderer, color);
        return renderer;
    }

    private void Colorize(Renderer renderer, Color color)
    {
        if (tint == null) tint = new MaterialPropertyBlock();
        tint.SetColor("_BaseColor", color); tint.SetColor("_Color", color);
        renderer.SetPropertyBlock(tint);
    }

    private void MakeLabel(Transform parent, string text, Vector3 pos)
    {
        var go = new GameObject("Circuit label", typeof(TextMeshPro));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos + Vector3.back * 0.13f;
        TextMeshPro label = go.GetComponent<TextMeshPro>();
        label.text = text; label.fontSize = 2f; label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(0.75f, 0.4f);
        label.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    public void Refresh()
    {
        if (run == null) return;
        lastReached = run.Reached; lastHalted = run.Halted;
        for (int i = 0; i < wires.Count; i++)
        {
            Color color = i < run.BestReached ? liveColor : run.Halted && i == run.Reached ? warningColor : wireColor;
            foreach (Renderer renderer in wires[i]) Colorize(renderer, color);
            if (run.IsLocked(i)) tiles[i].SetHighlight(false);
        }
    }

    private void UpdateMarker()
    {
        if (marker == null) return;
        int next = Mathf.Min(run.Reached, run.Count - 1);
        Vector3 from = run.Reached == 0 ? CellPosition(0) + Vector3.left * 0.6f : CellPosition(run.Reached - 1);
        marker.localPosition = (run.Finished || run.Halted ? CellPosition(next)
            : Vector3.Lerp(from, CellPosition(next), run.StepProgress)) + Vector3.back * 0.25f;
        Colorize(markerRenderer, IsBoosting ? new Color(1f, 0.86f, 0.4f) : Color.white);
    }

    private void BuildHud()
    {
        hud = new GameObject("Circuit controls", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        hud.SetActive(false);
        Canvas canvas = hud.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 80;
        CanvasScaler scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        hudRect = new GameObject("Panel", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        hudRect.SetParent(hud.transform, false);
        hudRect.anchorMin = hudRect.anchorMax = new Vector2(0.5f, 0f);
        hudRect.pivot = new Vector2(0.5f, 0f);
        hudRect.anchoredPosition = new Vector2(0, 24); hudRect.sizeDelta = new Vector2(760, 148);
        // The UI skin (playtest 3, session 3): its band, its lettering, its colours.
        UiSkin.Paint(hudRect, new Color(UiSkin.Ink.r, UiSkin.Ink.g, UiSkin.Ink.b, .95f), UiSkin.Radius);
        // 19 Oct 2026 (her: "your text needs to be bolder"): the instruction 24 px semibold, the rest 20; the buttons icons.
        status = HudTopText(new Vector2(22, -14), new Vector2(400, 32), 26);
        status.fontStyle = FontStyles.Bold;
        resultLabel = HudTopText(new Vector2(422, -17), new Vector2(316, 30), 22);   // 7 Nov 2026: the 22 px floor (was 20)
        resultLabel.alignment = TextAlignmentOptions.Right;
        instruction = HudTopText(new Vector2(22, -52), new Vector2(716, 34), 24);
        instruction.color = UiSkin.BandText;
        instruction.fontStyle = UiSkin.SemiBold;
        progressLabel = HudTopText(new Vector2(22, -108), new Vector2(250, 28), 22);   // 7 Nov 2026: 22 (was 20)
        progressLabel.color = UiSkin.BandFaint;
        boostLabel = HudTopText(new Vector2(282, -108), new Vector2(456, 28), 22);   // 7 Nov 2026: 22 (was 20)
        boostLabel.alignment = TextAlignmentOptions.Right;
        var track = new GameObject("Verified progress", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        track.SetParent(hudRect, false);
        track.anchorMin = track.anchorMax = track.pivot = new Vector2(0, 1);
        track.anchoredPosition = new Vector2(22, -94); track.sizeDelta = new Vector2(716, 6);
        UiSkin.Paint(track, UiSkin.BandLine, 3f);
        progressFill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        progressFill.SetParent(track, false);
        progressFill.anchorMin = Vector2.zero; progressFill.anchorMax = new Vector2(0, 1);
        progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;
        progressFill.GetComponent<Image>().color = liveColor;
        progressFill.GetComponent<Image>().raycastTarget = false;
        retryCost = HudText(hudRect, new Vector2(22, 18), new Vector2(444, 40), 22);   // 7 Nov 2026: 22 (was 20)
        retryCost.alignment = TextAlignmentOptions.MidlineLeft;
        retryCost.color = UiSkin.BandText;
        RectTransform button = new GameObject("Retry", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
        button.SetParent(hudRect, false); button.anchorMin = button.anchorMax = Vector2.zero;
        button.pivot = Vector2.zero; button.anchoredPosition = new Vector2(488, 18); button.sizeDelta = new Vector2(250, 40);
        UiSkin.Paint(button, UiSkin.Brand, 10f, true);
        retry = button.GetComponent<Button>(); retry.targetGraphic = button.GetComponent<Image>();
        // Mouse-only for this prototype: Space belongs to pulse acceleration,
        // never to a previously selected Retry button via the UI Submit action.
        retry.navigation = new Navigation { mode = Navigation.Mode.None };
        retry.onClick.AddListener(RetryFromButton);
        retryLabel = HudText(button, Vector2.zero, button.sizeDelta, 22);
        retryLabel.fontStyle = FontStyles.Bold;
        retryLabel.alignment = TextAlignmentOptions.Center;
    }

    private TextMeshProUGUI HudTopText(Vector2 pos, Vector2 size, float fontSize)
    {
        var text = HudText(hudRect, pos, size, fontSize);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = new Vector2(0, 1);
        return text;
    }

    private static TextMeshProUGUI HudText(Transform parent, Vector2 pos, Vector2 size, float fontSize)
    {
        var text = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(parent, false);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = Vector2.zero;
        text.rectTransform.pivot = Vector2.zero; text.rectTransform.anchoredPosition = pos;
        text.rectTransform.sizeDelta = size; text.fontSize = fontSize; text.color = UiSkin.BandText;
        UiSkin.UseFont(text);
        text.raycastTarget = false;
        return text;
    }

    private void RetryFromButton()
    {
        if (!IsBeingInspected || !run.Retry()) return;
        Refresh(); UpdateStatus();
    }

    private void UpdateStatus()
    {
        status.text = run.Finished ? "Signal restored" : run.Halted ? "Signal blocked" : "Reconnect the circuit";
        status.color = run.Finished ? liveColor : run.Halted ? warningColor : UiSkin.BandText;
        instruction.text = run.Finished ? "Circuit complete. Finish any remaining repairs."
            : run.Halted ? $"Connect the white ports on tile {run.Reached + 1}, then retry."
            : run.RouteClear ? $"Wires all connected. Hold {BoostKey} to speed up the charge."
            : run.Reached < run.BestReached ? "Rechecking locked wires. Prepare the next connection."
            : $"Aim at a wire and press {ControlHints.Use} to connect the white ports.";
        // No verdict before the charge has checked a tile (1 Nov: the header): "Repair result: Rejected" and "Verified 0 / 7"
        // stood on the card before he had done anything. A tile let through, a stop at a bad joint, or a retry is a check.
        bool checkedOnce = run.BestReached > 0 || run.Halted || run.Retries > 0;
        progressLabel.text = checkedOnce ? $"Verified {run.BestReached} / {run.Count}" : "";
        boostLabel.text = run.Finished || run.Halted ? ""
            : IsBoosting ? $"{BoostKey}  Fast-forwarding"
            : boostRequiresRelease && BoostHeld
                ? $"Release {BoostKey}, then hold to speed up" : $"Hold {BoostKey} to speed up the pulse";
        boostLabel.color = IsBoosting ? UiSkin.Gold : UiSkin.BandFaint;
        resultLabel.text = checkedOnce && job != null ? $"Repair result: {job.Grade}" : "";
        progressFill.anchorMax = new Vector2((float)run.BestReached / run.Count, 1);
        hudRect.sizeDelta = new Vector2(760, run.Halted ? 208 : 148);
        retry.gameObject.SetActive(run.Halted);
        retryCost.gameObject.SetActive(run.Halted);
        retry.interactable = run.Halted;
        if (run.Halted)
        {
            retryLabel.text = PadInput.UsingPad ? $"{ControlHints.Refuse}  Retry (-1 point)" : "Retry (-1 point)";
            retryCost.text = $"Circuit points after retry: at most {run.NextRetryCeiling}/{run.Count}";
        }
    }
}
