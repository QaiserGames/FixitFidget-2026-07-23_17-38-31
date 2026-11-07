using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// ARRANGE THE CAFÉ: WHAT IT DRAWS IN THE ROOM (24 Oct 2026; furniture-spec.md §1.3 "The ghost", "Green or red, and why")
//
// Made while playing, never saved, in its own object outside the café (nothing the café's steps or the night look for):
//   * THE GHOST: the piece itself, a see-through copy of its kind's prefab (or of the piece picked up), every renderer in one
//     flat see-through colour: the skin's bright brand green when it fits, a lighter red when it doesn't. The copy is made
//     under a switched-off holder and stripped to its meshes before it ever wakes, so no seat on it registers, nothing on it
//     collides or carves, no light on it shines;
//   * ITS FOOTPRINT on the floor, filled, over a dark under-stroke so it reads on the light floor; a ring with a dot at each of
//     its seats' stand points (where people will stand to sit down);
//   * WHAT'S IN THE WAY when it doesn't fit (the rules' "in the way" box: the aisle, the queue's apron, the chair it would
//     block), lit red and breathing;
//   * the amber outline round a placed piece the cursor points at, and the dashed outline of where a piece in hand came from;
//   * the floor's 25 cm grid over the customer floor, faint, while Arrange is up.
// Its materials are copies of the catalogue's ghost material (URP Lit, transparent, made by Furniture 2), so nothing here
// asks for a shader by name in a build; without it (Furniture 2 not run yet) the editor's URP Lit stands in.
//
// 7 NOV 2026 (Round 4 F; his D2 A of 1 Nov and l4 a of 6 Nov). THE PLANNER LOOK. His l4 words: "The catalog should look more like
// a planner or like a notebook". N058: "when you're in isometric view, everything is gridded out and you can see exactly where
// you can place things" (kept, and made a plan):
//   * PLAN (Plan, from the rules' own floor map): over the customer floor a planner's page: a pale paper wash, blue ruled
//     lines every 25 cm and a stronger one every metre, the room's walls drawn as ink bands and every fixed thing in the room
//     (the counter, the stools, the bins, the lamp) as an ink outline: the room read as a floor plan, from what the rules see;
//     the pieces already standing as chalk outlines on it (Pieces), so the gaps read;
//   * THE FOOTPRINT while a piece moves: its boxes as the rules judge them (filled: at an eighth turn each box's bounding box,
//     larger than the piece, honest about what is checked) with its true outline drawn over them in chalk;
//   * GREEN, YELLOW, RED: yellow (D2 A, "Tight for Ace": it goes down anyway) tints the copy and the footprint amber;
//   * THE THING IN THE WAY FLASHES (D2 A: "the blocking thing flashes"): a blink, not a breath: a piece's own outline when the
//     rules name a piece (Blocker), a ring round a person's place (a seat's or a waiting spot's room), a box round the rest (the
//     queue's zone, the doorway); yellow's place blinks amber. A refused press flashes it at once (Refused);
//   * THE TURN (N061: the round bistro turned without looking different; l4 a: eighth turns): a curved arrow on the floor round
//     every piece that turns, pointing the way △ turns it; it sweeps round with each press (Turned).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class ArrangeGhost : MonoBehaviour
{
    const float WashY = .006f, GridY = .010f, PlanY = .011f, PieceY = .012f, UnderY = .013f, FillY = .014f, TrueY = .0155f,
                RingY = .017f, WayY = .016f, ArrowY = .018f, LineY = .019f, BlockY = .020f;
    const float Under = .04f, RingSize = .46f, Line = .035f, Dash = .12f, Gap = .08f, Ink = .05f, Chalk = .022f, BlockLine = .06f;
    // The plan's page: the customer floor (x from the door's middle, z from the shop front), and what of the room it draws.
    const float PlanX0 = -7.4f, PlanX1 = 7.4f, PlanZ0 = .1f;
    const float DrawX0 = -7.75f, DrawX1 = 7.75f, DrawZ0 = -.35f, DrawZ1 = 14.3f;
    const float FlashHz = 2.5f, SweepSeconds = .22f;

    static readonly Color Green = new Color(UiSkin.BrandBright.r, UiSkin.BrandBright.g, UiSkin.BrandBright.b, .45f);
    static readonly Color RedTint = new Color(1f, .56f, .50f, .45f);
    static readonly Color YellowTint = new Color(1f, .80f, .30f, .48f);
    static readonly Color FillGreen = new Color(UiSkin.BrandBright.r, UiSkin.BrandBright.g, UiSkin.BrandBright.b, .34f);
    static readonly Color FillRed = new Color(1f, .46f, .40f, .34f);
    static readonly Color FillYellow = new Color(1f, .78f, .25f, .36f);
    static readonly Color UnderColour = new Color(.12f, .10f, .09f, .42f);
    static readonly Color Amber = new Color(UiSkin.Gold.r, UiSkin.Gold.g, UiSkin.Gold.b, .95f);
    static readonly Color WayColour = new Color(.95f, .26f, .20f, .30f);
    static readonly Color WarnColour = new Color(1f, .74f, .16f, .30f);
    static readonly Color HomeColour = new Color(1f, 1f, 1f, .75f);
    // The planner's page: a paper wash, blue ruled lines, ink walls, chalk for what stands on it.
    static readonly Color PaperColour = new Color(UiSkin.Paper.r, UiSkin.Paper.g, UiSkin.Paper.b, .20f);
    static readonly Color RuleColour = new Color(.36f, .50f, .66f, .55f);
    static readonly Color InkColour = new Color(.12f, .10f, .09f, .78f);
    static readonly Color FixedFill = new Color(.12f, .10f, .09f, .16f);
    static readonly Color ChalkColour = new Color(1f, .98f, .94f, .70f);
    static readonly Color ArrowColour = new Color(1f, .98f, .94f, .92f);

    Material ghostGreen, ghostRed, ghostYellow, fillGreen, fillRed, fillYellow, underMat, ringGreen, ringRed, ringYellow, amberMat,
             wayMat, warnMat, wayRingMat, warnRingMat, homeMat, gridMat, paperMat, inkMat, fixedMat, chalkMat, arrowMat, blockMat;
    Texture2D ringTexture, gridTexture, arrowTexture;
    Mesh quad;
    GameObject holder;
    Transform grid, paper, way, wayRing, arrow;
    GameObject copy;
    Object copyOf;
    string copyKey = "";
    MeshRenderer[] copyRenderers = new MeshRenderer[0];
    int copyState = -1;   // 0 green, 1 yellow, 2 red
    bool shown;
    readonly List<Transform> fills = new List<Transform>(), unders = new List<Transform>(), rings = new List<Transform>();
    readonly List<Transform> outline = new List<Transform>(), home = new List<Transform>(), trueLines = new List<Transform>();
    readonly List<Transform> planInk = new List<Transform>(), planFixed = new List<Transform>(), planStrokes = new List<Transform>();
    readonly List<Transform> pieceChalk = new List<Transform>();
    readonly List<Transform> blockLines = new List<Transform>();
    Vector3 top;
    float flashFrom, sweepFrom = -1f, sweepYawFrom, sweepYawTo;
    bool wayIsWarning, wayRound;

    /// <summary>Where the plate hangs: over the ghost's (or the pointed piece's) highest point.</summary>
    public Vector3 Top => top;
    public bool GhostShowing => copy != null && copy.activeSelf;
    /// <summary>Red (doesn't fit) or green (labs).</summary>
    public bool GhostRed => copyState == 2;
    /// <summary>7 Nov 2026: yellow (fits, with a warning: "Tight for Ace").</summary>
    public bool GhostYellow => copyState == 1;
    public int StandRings { get; private set; }
    public bool InTheWayShowing => way != null && way.gameObject.activeSelf || wayRing != null && wayRing.gameObject.activeSelf;
    public bool GridShowing => grid != null && grid.gameObject.activeSelf;
    /// <summary>7 Nov 2026 (labs): the plan's page is down (the paper wash and the grid) and how many outlines it drew.</summary>
    public bool PlanShowing => paper != null && paper.gameObject.activeSelf && GridShowing;
    public int PlanWalls { get; private set; }
    public int PlanThings { get; private set; }
    int planStrokeCount;
    /// <summary>7 Nov 2026 (labs): the pieces drawn in chalk on the plan.</summary>
    public int PiecesDrawn { get; private set; }
    /// <summary>7 Nov 2026 (labs): the footprint's true outline (quads), the turn arrow and where it points.</summary>
    public int TrueOutline { get; private set; }
    public bool TurnArrowShowing => arrow != null && arrow.gameObject.activeSelf;
    public float TurnArrowYaw => arrow != null ? Mathf.Repeat(arrow.eulerAngles.y, 360f) : 0f;
    /// <summary>7 Nov 2026 (labs): the thing in the way is drawn round (a person's place), and the blocker's outline is up.</summary>
    public bool InTheWayRound => wayRing != null && wayRing.gameObject.activeSelf;
    public bool BlockerShowing { get; private set; }
    /// <summary>7 Nov 2026 (labs): how bright the flash is now, 0..1 (it blinks at FlashHz).</summary>
    public float FlashLevel => Flash();

    public static ArrangeGhost Create(Material ghostMaterial)
    {
        var go = new GameObject("Arrange the café (world, runtime)");
        var g = go.AddComponent<ArrangeGhost>();
        g.Build(ghostMaterial);
        return g;
    }

    void Build(Material ghostMaterial)
    {
        Material basis = ghostMaterial != null ? ghostMaterial : Fallback();
        ghostGreen = Tinted(basis, "Ghost (fits)", Green, .5f);
        ghostRed = Tinted(basis, "Ghost (doesn't fit)", RedTint, .5f);
        ghostYellow = Tinted(basis, "Ghost (fits, tight)", YellowTint, .5f);
        fillGreen = Tinted(basis, "Footprint (fits)", FillGreen, .6f);
        fillRed = Tinted(basis, "Footprint (doesn't fit)", FillRed, .6f);
        fillYellow = Tinted(basis, "Footprint (fits, tight)", FillYellow, .6f);
        underMat = Tinted(basis, "Footprint under-stroke", UnderColour, 0f);
        amberMat = Tinted(basis, "Pointed piece's outline", Amber, .8f);
        wayMat = Tinted(basis, "In the way", WayColour, .7f);
        warnMat = Tinted(basis, "In the way (tight)", WarnColour, .7f);
        homeMat = Tinted(basis, "Where it came from", HomeColour, .6f);
        ringTexture = RingTexture();
        ringGreen = Tinted(basis, "Stand ring (fits)", new Color(Green.r, Green.g, Green.b, .95f), .8f, ringTexture);
        ringRed = Tinted(basis, "Stand ring (doesn't fit)", new Color(RedTint.r, RedTint.g, RedTint.b, .95f), .8f, ringTexture);
        ringYellow = Tinted(basis, "Stand ring (fits, tight)", new Color(YellowTint.r, YellowTint.g, YellowTint.b, .95f), .8f, ringTexture);
        wayRingMat = Tinted(basis, "In the way (a person's place)", new Color(.95f, .26f, .20f, .9f), .8f, ringTexture);
        warnRingMat = Tinted(basis, "In the way (a person's place, tight)", new Color(1f, .74f, .16f, .9f), .8f, ringTexture);
        gridTexture = GridTexture();
        gridMat = Tinted(basis, "Planner's ruled lines", RuleColour, .45f, gridTexture);
        // One texture tile is a metre (four 25 cm cells), offset so its lines fall on the grid the ghost snaps to (x from the
        // door's middle, z from the shop front): a metre line wherever x or z is a whole metre.
        gridMat.SetTextureScale("_BaseMap", new Vector2(PlanX1 - PlanX0, FurnitureRules.CounterFront - PlanZ0));
        gridMat.SetTextureOffset("_BaseMap", new Vector2(PlanX0 - Mathf.Floor(PlanX0), PlanZ0 - Mathf.Floor(PlanZ0)));
        paperMat = Tinted(basis, "Planner's paper", PaperColour, .25f);
        inkMat = Tinted(basis, "Planner's ink (the walls)", InkColour, 0f);
        fixedMat = Tinted(basis, "Planner's ink (the room's things)", FixedFill, 0f);
        chalkMat = Tinted(basis, "Chalk (what stands, the true outline)", ChalkColour, .5f);
        arrowTexture = ArrowTexture();
        arrowMat = Tinted(basis, "Turn arrow", ArrowColour, .6f, arrowTexture);
        blockMat = Tinted(basis, "The thing in the way", new Color(.95f, .26f, .20f, .9f), .8f);
        quad = Quad();
        holder = new GameObject("Ghost holder (asleep)");
        holder.transform.SetParent(transform, false);
        holder.SetActive(false);
        paper = Overlay("Planner's paper", paperMat);
        SetQuad(paper, PlanX0, PlanX1, PlanZ0, FurnitureRules.CounterFront, WashY);
        grid = Overlay("Planner's ruled lines", gridMat);
        SetQuad(grid, PlanX0, PlanX1, PlanZ0, FurnitureRules.CounterFront, GridY);
        way = Overlay("In the way", wayMat);
        wayRing = Overlay("In the way (round)", wayRingMat);
        arrow = Overlay("Turn arrow", arrowMat);
        Show(false);
    }

    /// <summary>Everything up (the plan's page) or away.</summary>
    public void Show(bool on)
    {
        shown = on;
        if (grid != null) grid.gameObject.SetActive(on);
        if (paper != null) paper.gameObject.SetActive(on);
        Pool(planInk, on ? PlanWalls : 0, inkMat);
        Pool(planFixed, on ? PlanThings : 0, fixedMat);
        Pool(planStrokes, on ? planStrokeCount : 0, inkMat);
        if (!on)
        {
            NoGhost();
            Hover(false, default);
            Home(false, default);
            Blocker(false, default);
            Pool(pieceChalk, 0, chalkMat);
            PiecesDrawn = 0;
        }
    }

    // ------------------------------------------------------------------ the plan's page (7 Nov 2026)

    /// <summary>
    /// The room as a floor plan, from the rules' own floor map (built once as Arrange opens): every wall near the room as an ink
    /// band (its footprint), every other fixed thing over the floor as an ink outline on a faint fill. What the rules see is what
    /// is drawn.
    /// </summary>
    public void Plan(FurnitureRules.FloorMap map)
    {
        int walls = 0, things = 0, strokes = 0;
        if (map != null)
            for (int i = 0; i < map.fixedSolids.Count; i++)
            {
                Bounds b = map.fixedSolids[i];
                if (!FurnitureRules.Tall(b) || b.min.y > 2.2f) continue;   // walked over, or overhead (a shelf, a sign)
                float x0 = Mathf.Max(b.min.x, DrawX0), x1 = Mathf.Min(b.max.x, DrawX1);
                float z0 = Mathf.Max(b.min.z, DrawZ0), z1 = Mathf.Min(b.max.z, DrawZ1);
                if (x1 - x0 < .01f || z1 - z0 < .01f) continue;
                if (map.fixedIsWall[i])
                {
                    Pool(planInk, walls + 1, inkMat);
                    SetQuad(planInk[walls++], x0, x1, z0, z1, PlanY);
                }
                else
                {
                    // An outline (four ink strokes) on a faint fill.
                    Pool(planFixed, things + 1, fixedMat);
                    SetQuad(planFixed[things++], x0, x1, z0, z1, PlanY);
                    Pool(planStrokes, strokes + 4, inkMat);
                    strokes = Strokes(planStrokes, strokes, x0, x1, z0, z1, Ink, PlanY + .0005f, inkMat);
                }
            }
        PlanWalls = walls;
        PlanThings = things;
        planStrokeCount = strokes;
        Pool(planInk, shown ? walls : 0, inkMat);
        Pool(planFixed, shown ? things : 0, fixedMat);
        Pool(planStrokes, shown ? strokes : 0, inkMat);
    }

    /// <summary>The pieces standing (the layout's, those that are on): their boxes as chalk outlines on the plan.</summary>
    public void Pieces(IReadOnlyList<PlacedPiece> pieces, PlacedPiece leaveOut)
    {
        int n = 0, drawn = 0;
        if (shown && pieces != null)
            foreach (PlacedPiece p in pieces)
            {
                if (p == null || !p.On || p == leaveOut) continue;
                drawn++;
                foreach (Bounds b in p.Shape.solids)
                {
                    Pool(pieceChalk, n + 4, chalkMat);
                    n = Strokes(pieceChalk, n, b.min.x, b.max.x, b.min.z, b.max.z, Chalk, PieceY, chalkMat);
                }
            }
        Pool(pieceChalk, n, chalkMat);
        PiecesDrawn = drawn;
    }

    // Four strokes round a box, from index n of a pool (made big enough by the caller); the next free index.
    int Strokes(List<Transform> pool, int n, float x0, float x1, float z0, float z1, float w, float y, Material m)
    {
        SetQuad(pool[n++], x0 - w, x1 + w, z0 - w, z0, y);
        SetQuad(pool[n++], x0 - w, x1 + w, z1, z1 + w, y);
        SetQuad(pool[n++], x0 - w, x0, z0, z1, y);
        SetQuad(pool[n++], x1, x1 + w, z0, z1, y);
        for (int i = n - 4; i < n; i++)
        {
            var r = pool[i].GetComponent<MeshRenderer>();
            if (r.sharedMaterial != m) r.sharedMaterial = m;
        }
        return n;
    }

    // ------------------------------------------------------------------ the ghost

    /// <summary>
    /// The ghost of <paramref name="source"/> (a kind's prefab, or the piece in hand) at a pose, its footprint and stand rings from
    /// <paramref name="shape"/> (its shape there: the boxes the rules judge), its true outline from <paramref name="local"/> (its
    /// boxes in its own frame), green, yellow or red from <paramref name="result"/>, what's in the way flashing when not green,
    /// and the turn arrow when it <paramref name="turns"/>.
    /// </summary>
    public void Ghost(GameObject source, string key, Vector3 pivot, float yaw, FurnitureRules.Shape shape, FurnitureRules.Result result,
                      PlacedPiece.LocalShape local, bool turns)
    {
        if (!shown || source == null) { NoGhost(); return; }
        if (copy == null || copyOf != source || copyKey != key) MakeCopy(source, key);
        if (copy == null) return;
        copy.transform.SetPositionAndRotation(new Vector3(pivot.x, 0f, pivot.z), Quaternion.Euler(0f, yaw, 0f));
        if (!copy.activeSelf) copy.SetActive(true);
        int state = !result.Fits ? 2 : result.warning ? 1 : 0;
        if (state != copyState)
        {
            copyState = state;
            Paint(state == 2 ? ghostRed : state == 1 ? ghostYellow : ghostGreen);
        }
        Footprint(shape, state);
        TrueOutline = Outline(local, pivot, yaw);
        top = TopOf(shape, pivot);
        InTheWay(state != 0 ? result.inTheWay : default, state == 1, result.round);
        TurnArrow(turns, local, pivot, yaw);
    }

    /// <summary>No ghost (nothing in hand).</summary>
    public void NoGhost()
    {
        if (copy != null && copy.activeSelf) copy.SetActive(false);
        Pool(fills, 0, null);
        Pool(unders, 0, null);
        Pool(rings, 0, null);
        Pool(trueLines, 0, null);
        StandRings = 0;
        TrueOutline = 0;
        if (way != null) way.gameObject.SetActive(false);
        if (wayRing != null) wayRing.gameObject.SetActive(false);
        if (arrow != null) arrow.gameObject.SetActive(false);
    }

    /// <summary>The amber outline round a placed piece the cursor points at (its solids, where they stand).</summary>
    public void Hover(bool on, FurnitureRules.Shape shape)
    {
        int n = 0;
        if (on && shown && shape.solids != null)
        {
            foreach (Bounds b in shape.solids)
            {
                float x0 = b.min.x - .03f, x1 = b.max.x + .03f, z0 = b.min.z - .03f, z1 = b.max.z + .03f;
                Pool(outline, n + 4, amberMat);
                SetQuad(outline[n++], x0 - Line, x1 + Line, z0 - Line, z0, LineY);
                SetQuad(outline[n++], x0 - Line, x1 + Line, z1, z1 + Line, LineY);
                SetQuad(outline[n++], x0 - Line, x0, z0, z1, LineY);
                SetQuad(outline[n++], x1, x1 + Line, z0, z1, LineY);
            }
            top = TopOf(shape, shape.solids.Count > 0 ? shape.solids[0].center : Vector3.zero);
        }
        Pool(outline, n, amberMat);
    }

    /// <summary>
    /// 7 Nov 2026 (D2 A, "the blocking thing flashes"): the piece the rules name (too close to it, or its seat blocked) outlined
    /// in red round every one of its boxes, blinking.
    /// </summary>
    public void Blocker(bool on, FurnitureRules.Shape shape)
    {
        int n = 0;
        if (on && shown && shape.solids != null)
            foreach (Bounds b in shape.solids)
            {
                Pool(blockLines, n + 4, blockMat);
                n = Strokes(blockLines, n, b.min.x - .05f, b.max.x + .05f, b.min.z - .05f, b.max.z + .05f, BlockLine, BlockY, blockMat);
            }
        Pool(blockLines, n, blockMat);
        BlockerShowing = n > 0;
    }

    /// <summary>The dashed outline of where the piece in hand came from.</summary>
    public void Home(bool on, FurnitureRules.Shape shape)
    {
        int n = 0;
        if (on && shown && shape.solids != null)
            foreach (Bounds b in shape.solids)
            {
                n = Dashes(n, b.min.x, b.max.x, b.min.z, true);
                n = Dashes(n, b.min.x, b.max.x, b.max.z, true);
                n = Dashes(n, b.min.z, b.max.z, b.min.x, false);
                n = Dashes(n, b.min.z, b.max.z, b.max.x, false);
            }
        Pool(home, n, homeMat);
    }

    /// <summary>7 Nov 2026: a turn was pressed: the arrow sweeps from the old turn to the new (an eighth).</summary>
    public void Turned(float fromYaw, float toYaw)
    {
        sweepYawFrom = fromYaw;
        sweepYawTo = toYaw;
        sweepFrom = Time.unscaledTime;
    }

    /// <summary>7 Nov 2026: a refused press: what's in the way flashes bright at once (the blink starts over).</summary>
    public void Refused() => flashFrom = Time.unscaledTime;

    int Dashes(int n, float from, float to, float at, bool alongX)
    {
        for (float s = from; s < to - .01f; s += Dash + Gap)
        {
            float e = Mathf.Min(to, s + Dash);
            Pool(home, n + 1, homeMat);
            if (alongX) SetQuad(home[n], s, e, at - Line * .5f, at + Line * .5f, LineY);
            else SetQuad(home[n], at - Line * .5f, at + Line * .5f, s, e, LineY);
            n++;
        }
        return n;
    }

    void Footprint(FurnitureRules.Shape shape, int state)
    {
        int solids = shape.solids != null ? shape.solids.Count : 0, stands = shape.stands != null ? shape.stands.Count : 0;
        Material fill = state == 2 ? fillRed : state == 1 ? fillYellow : fillGreen;
        Material ring = state == 2 ? ringRed : state == 1 ? ringYellow : ringGreen;
        Pool(unders, solids, underMat);
        Pool(fills, solids, fill);
        for (int i = 0; i < solids; i++)
        {
            Bounds b = shape.solids[i];
            SetQuad(unders[i], b.min.x - Under, b.max.x + Under, b.min.z - Under, b.max.z + Under, UnderY);
            SetQuad(fills[i], b.min.x, b.max.x, b.min.z, b.max.z, FillY);
            fills[i].GetComponent<MeshRenderer>().sharedMaterial = fill;
        }
        Pool(rings, stands, ring);
        for (int i = 0; i < stands; i++)
        {
            Vector3 s = shape.stands[i];
            SetQuad(rings[i], s.x - RingSize * .5f, s.x + RingSize * .5f, s.z - RingSize * .5f, s.z + RingSize * .5f, RingY);
            rings[i].GetComponent<MeshRenderer>().sharedMaterial = ring;
        }
        StandRings = stands;
    }

    // Its true outline: each of its boxes in its own frame, turned to the pose (four chalk strokes each). At a quarter turn it
    // lies on the footprint's edges; at an eighth it shows the piece inside the larger boxes the rules judge.
    int Outline(PlacedPiece.LocalShape local, Vector3 pivot, float yaw)
    {
        int n = 0;
        if (local != null)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            foreach (Bounds b in local.boxes)
            {
                Vector3 c0 = new Vector3(b.min.x, 0f, b.min.z), c1 = new Vector3(b.max.x, 0f, b.min.z);
                Vector3 c2 = new Vector3(b.max.x, 0f, b.max.z), c3 = new Vector3(b.min.x, 0f, b.max.z);
                Pool(trueLines, n + 4, chalkMat);
                Edge(trueLines[n++], pivot + turn * c0, pivot + turn * c1);
                Edge(trueLines[n++], pivot + turn * c1, pivot + turn * c2);
                Edge(trueLines[n++], pivot + turn * c2, pivot + turn * c3);
                Edge(trueLines[n++], pivot + turn * c3, pivot + turn * c0);
            }
        }
        Pool(trueLines, n, chalkMat);
        return n;
    }

    // A chalk stroke from a to b on the floor (a quad turned along it).
    static void Edge(Transform t, Vector3 a, Vector3 b)
    {
        Vector3 d = new Vector3(b.x - a.x, 0f, b.z - a.z);
        float length = d.magnitude;
        t.SetPositionAndRotation(new Vector3((a.x + b.x) * .5f, TrueY, (a.z + b.z) * .5f),
                                 length > 1e-4f ? Quaternion.LookRotation(d / length, Vector3.up) : Quaternion.identity);
        t.localScale = new Vector3(Chalk, 1f, Mathf.Max(.001f, length + Chalk));
    }

    // What's in the way, flashing: a ring round a person's place, a box round the rest; red when refused, amber when tight.
    void InTheWay(Bounds b, bool warning, bool round)
    {
        bool show = b.size.x > .01f && b.size.z > .01f;
        wayIsWarning = warning;
        wayRound = round;
        way.gameObject.SetActive(show && !round);
        wayRing.gameObject.SetActive(show && round);
        if (!show) return;
        if (round)
        {
            float r = Mathf.Max(b.extents.x, b.extents.z);
            SetQuad(wayRing, b.center.x - r, b.center.x + r, b.center.z - r, b.center.z + r, WayY);
            wayRing.GetComponent<MeshRenderer>().sharedMaterial = warning ? warnRingMat : wayRingMat;
        }
        else
        {
            SetQuad(way, b.min.x, b.max.x, b.min.z, b.max.z, WayY);
            way.GetComponent<MeshRenderer>().sharedMaterial = warning ? warnMat : wayMat;
        }
    }

    // The turn arrow: a circle round the piece, its band just clear of the piece's farthest corner (measured in its own frame,
    // so the circle keeps its size as it turns), turned with it; it sweeps over SweepSeconds from the last press.
    void TurnArrow(bool turns, PlacedPiece.LocalShape local, Vector3 pivot, float yaw)
    {
        arrow.gameObject.SetActive(turns);
        if (!turns) return;
        float reach = .3f;
        if (local != null)
            foreach (Bounds b in local.boxes)
                for (int i = 0; i < 4; i++)
                {
                    float x = (i & 1) == 0 ? b.min.x : b.max.x, z = (i & 2) == 0 ? b.min.z : b.max.z;
                    reach = Mathf.Max(reach, Mathf.Sqrt(x * x + z * z));
                }
        float r = (reach + .06f) / .78f;   // the band's inner edge (.78 of the texture's half size) 6 cm out from the farthest corner
        float showYaw = yaw;
        if (sweepFrom >= 0f)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - sweepFrom) / SweepSeconds);
            showYaw = Mathf.LerpAngle(sweepYawFrom, sweepYawTo, t * t * (3f - 2f * t));
            if (t >= 1f) sweepFrom = -1f;
        }
        arrow.SetPositionAndRotation(new Vector3(pivot.x, ArrowY, pivot.z), Quaternion.Euler(0f, showYaw, 0f));
        arrow.localScale = new Vector3(2f * r, 1f, 2f * r);
    }

    static Vector3 TopOf(FurnitureRules.Shape shape, Vector3 at)
    {
        float y = .9f;
        if (shape.solids != null) foreach (Bounds b in shape.solids) y = Mathf.Max(y, b.max.y);
        return new Vector3(at.x, y + .25f, at.z);
    }

    // The flash: a blink at FlashHz (bright, then dim), from the last refused press or from when it began.
    float Flash()
    {
        float t = Time.unscaledTime - flashFrom;
        float wave = .5f + .5f * Mathf.Cos(2f * Mathf.PI * FlashHz * t);
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, .75f, wave));
    }

    void LateUpdate()
    {
        if (!shown) return;
        float k = Flash();
        float a = .14f + .66f * k;
        if (way != null && way.gameObject.activeSelf)
        {
            Material m = wayIsWarning ? warnMat : wayMat;
            Color c = wayIsWarning ? WarnColour : WayColour;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, .12f + .42f * k));
        }
        if (wayRing != null && wayRing.gameObject.activeSelf)
        {
            Material m = wayIsWarning ? warnRingMat : wayRingMat;
            Color c = wayIsWarning ? new Color(1f, .74f, .16f) : new Color(.95f, .26f, .20f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, .25f + .7f * k));
        }
        if (BlockerShowing && blockMat.HasProperty("_BaseColor")) blockMat.SetColor("_BaseColor", new Color(.95f, .26f, .20f, a + .2f));
    }

    // The copy: made asleep under the holder, stripped to its meshes, then woken in the room as the ghost.
    void MakeCopy(GameObject source, string key)
    {
        if (copy != null) Destroy(copy);
        copy = Instantiate(source, holder.transform);
        copy.name = "Ghost - " + source.name;
        copy.SetActive(true);                          // still asleep: the holder is off
        Strip(copy);
        copy.transform.SetParent(transform, false);    // awake now, with nothing on it but its meshes
        copyOf = source;
        copyKey = key ?? "";
        copyRenderers = copy.GetComponentsInChildren<MeshRenderer>(true);
        foreach (MeshRenderer r in copyRenderers)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
        copyState = 0;
        Paint(ghostGreen);
    }

    void Paint(Material m)
    {
        foreach (MeshRenderer r in copyRenderers)
        {
            if (r == null) continue;
            int n = Mathf.Max(1, r.sharedMaterials.Length);
            var mats = new Material[n];
            for (int i = 0; i < n; i++) mats[i] = m;
            r.sharedMaterials = mats;
        }
    }

    // Everything but its meshes, later components first (one that needs another was added after it).
    static void Strip(GameObject root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            Component[] all = t.GetComponents<Component>();
            for (int i = all.Length - 1; i >= 0; i--)
            {
                Component c = all[i];
                if (c == null || c is Transform || c is MeshFilter || c is MeshRenderer) continue;
                DestroyImmediate(c);
            }
        }
    }

    // ------------------------------------------------------------------ floor quads

    Transform Overlay(string name, Material m)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = quad;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.SetActive(false);
        return go.transform;
    }

    // Exactly n of a pool on (made as needed), the rest off.
    void Pool(List<Transform> pool, int n, Material m)
    {
        while (pool.Count < n) pool.Add(Overlay("Mark", m));
        for (int i = 0; i < pool.Count; i++)
        {
            bool on = i < n;
            if (pool[i].gameObject.activeSelf != on) pool[i].gameObject.SetActive(on);
            if (on && m != null)
            {
                var r = pool[i].GetComponent<MeshRenderer>();
                if (r.sharedMaterial != m) r.sharedMaterial = m;
            }
        }
    }

    static void SetQuad(Transform t, float x0, float x1, float z0, float z1, float y)
    {
        t.SetPositionAndRotation(new Vector3((x0 + x1) * .5f, y, (z0 + z1) * .5f), Quaternion.identity);
        t.localScale = new Vector3(Mathf.Max(.001f, x1 - x0), 1f, Mathf.Max(.001f, z1 - z0));
    }

    // ------------------------------------------------------------------ made once

    static Mesh Quad()
    {
        var m = new Mesh { name = "Arrange - floor quad", hideFlags = HideFlags.DontSave };
        m.vertices = new[] { new Vector3(-.5f, 0f, -.5f), new Vector3(-.5f, 0f, .5f), new Vector3(.5f, 0f, .5f), new Vector3(.5f, 0f, -.5f) };
        m.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        m.RecalculateBounds();
        return m;
    }

    static Material Tinted(Material basis, string name, Color colour, float glow, Texture texture = null)
    {
        var m = new Material(basis) { name = "Arrange - " + name, hideFlags = HideFlags.DontSave };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
        if (m.HasProperty("_Color")) m.SetColor("_Color", colour);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texture);
        if (glow > 0f && m.HasProperty("_EmissionColor"))
        {
            // A little light of its own, so it reads in the evening's light as by day.
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(colour.r, colour.g, colour.b) * glow);
            if (texture != null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", texture);
        }
        m.renderQueue = (int)RenderQueue.Transparent + 10;
        return m;
    }

    // Without the catalogue's material (Furniture 2 not run yet): URP Lit made see-through, as Furniture 2 makes it.
    static Material Fallback()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(lit != null ? lit : Shader.Find("Sprites/Default")) { name = "Arrange - ghost (fallback)", hideFlags = HideFlags.DontSave };
        void Set(string p, float v) { if (m.HasProperty(p)) m.SetFloat(p, v); }
        Set("_Surface", 1f);
        Set("_Blend", 0f);
        Set("_SrcBlend", (float)BlendMode.SrcAlpha);
        Set("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        Set("_SrcBlendAlpha", (float)BlendMode.One);
        Set("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        Set("_ZWrite", 0f);
        Set("_AlphaClip", 0f);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        return m;
    }

    // A ring with a dot in its middle: where a seat's person stands.
    static Texture2D RingTexture()
    {
        const int size = 64;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Arrange - stand ring", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        var px = new Color32[size * size];
        float c = size * .5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(c, c)) / c;
                float ring = Mathf.Clamp01((.97f - d) * 24f) * Mathf.Clamp01((d - .80f) * 24f);
                float dot = Mathf.Clamp01((.22f - d) * 24f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Max(ring, dot) * 255f));
            }
        t.SetPixels32(px);
        t.Apply(true, true);
        return t;
    }

    // One metre of the planner's page: a ruled line on the west and south edge of each 25 cm cell (half strength), and a
    // stronger one on the metre's own edges.
    static Texture2D GridTexture()
    {
        const int size = 128, cell = 32;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Arrange - planner's page", wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave };
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool metre = x < 3 || y < 3;
                bool minor = x % cell < 2 || y % cell < 2;
                byte a = (byte)(metre ? 255 : minor ? 120 : 0);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        t.SetPixels32(px);
        t.Apply(true, true);
        return t;
    }

    // The turn arrow: a curved arrow round the piece's front-right quarter, clockwise seen from above (a positive yaw, the way
    // △ turns it: +Z, the piece's front, towards +X), its head at the far end pointing on round. Drawn white on clear and
    // tinted by its material; u runs with the quad's +X, v with its +Z, so 0 degrees is the piece's front.
    static Texture2D ArrowTexture()
    {
        const int size = 128;
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "Arrange - turn arrow", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        var px = new Color32[size * size];
        float c = size * .5f;
        const float inner = .78f, outer = .90f, from = 15f, to = 95f;
        float mid = (inner + outer) * .5f, end = to * Mathf.Deg2Rad;
        Vector2 tip = new Vector2(Mathf.Sin(end), Mathf.Cos(end)) * mid;     // the band's far end
        Vector2 along = new Vector2(Mathf.Cos(end), -Mathf.Sin(end));        // on round, clockwise
        Vector2 across = new Vector2(Mathf.Sin(end), Mathf.Cos(end));        // outward
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + .5f - c) / c, (y + .5f - c) / c);
                float r = p.magnitude;
                float ang = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;   // 0 at the front (+v), 90 at the right (+u)
                float band = Mathf.Clamp01((r - inner) * 40f) * Mathf.Clamp01((outer - r) * 40f)
                             * Mathf.Clamp01((ang - from) * .5f) * Mathf.Clamp01((to + 1f - ang) * .5f);
                Vector2 q = p - tip;
                float ahead = Vector2.Dot(q, along), side = Mathf.Abs(Vector2.Dot(q, across));
                float head = ahead >= -.02f && ahead <= .17f && side <= (.17f - ahead) * .8f ? 1f : 0f;
                float a = Mathf.Max(band, head);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        t.SetPixels32(px);
        t.Apply(true, true);
        return t;
    }

    void OnDestroy()
    {
        foreach (Material m in new[] { ghostGreen, ghostRed, ghostYellow, fillGreen, fillRed, fillYellow, underMat, ringGreen, ringRed, ringYellow,
                                       amberMat, wayMat, warnMat, wayRingMat, warnRingMat, homeMat, gridMat, paperMat, inkMat, fixedMat,
                                       chalkMat, arrowMat, blockMat })
            if (m != null) Destroy(m);
        if (ringTexture != null) Destroy(ringTexture);
        if (gridTexture != null) Destroy(gridTexture);
        if (arrowTexture != null) Destroy(arrowTexture);
        if (quad != null) Destroy(quad);
    }
}
