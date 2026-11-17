#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Shared = CafeRedesignShared;

// ---------------------------------------------------------------------------
// STREET 2: THE BACK OF HOUSE (16 Nov 2026, Round 2 part two, the ledger's hole 14; the lead's brief
// h4/back-of-house-brief.md: "The same building all the way round, and somebody works here.")
//
// Every night starts at the café's back door, and the back of the café was a bare plaster slab 15 m long (Back Street) with
// the same bare plaster on the west wall's rear 5.5 m (West Street, the way to Grace's house). Every other side is a designed
// building: sage timber frames round glass and oat plaster, a sage plinth, a sage header, real words. This step carries the
// café's own frame round the back and hangs a café's back-door life on the plaster between the posts:
//
//   1. THE FRAME, boxes in the sage the building already wears (measured: the material a ray finds on the west bulkhead below
//      the glass; "Sage joinery" from the café's palette if the ray finds nothing), 4 cm proud (the cap 9 cm), no collider:
//      a plinth to 0.76 (the back wall's broken only by the door), posts 0.16 wide from the plinth to 3.09, a header 3.09 to
//      3.23 and a cap 3.23 to 3.28 along both walls, and the back door framed (two jambs and a head round its own box).
//   2. ON THE PLASTER, each stood by its own box (never by its pivot): the café's ACE'S roundel standing out over Back Street
//      from the post at x 2.05; the brass STAFF ONLY plate beside the door; a vent box high over the bench; three ivies over
//      the long middle (starting above the plinth, with a stem from the pavement); grey conduits behind the tree's planter; on
//      the west wall a condenser over West Street's pavement, one conduit, and the café's chalk words in a sage frame.
//
// THE WALLS ARE MEASURED, NOT ASSUMED: the back wall, the west wall's plaster end and the east wall are CafeViewMode's
// cut-away walls ("Back plaster", "Left rear plaster", "Right plaster"); their outer faces, the pavement (rays down), the back
// door's box, Ace's three standing points and the walls' sill (CafeViewMode's own) are read from the scene each run.
//
// WHAT IT KEEPS CLEAR (its checks prove each, on the scene as it is after the change): the dumpster's far lid (it swings up
// against the wall: nothing more than 0.10 m off the wall in x 3.05..5.75 below 3.35 m); the rear-lane neighbour's walk
// (nothing lower than 2.0 m more than 0.13 m off the wall in x -5.3..1.9); Ace (no new collider within 0.6 m of where he
// stands at the door and the dumpster); the room (nothing crosses a wall's inner face); the night's look (no light, nothing
// emissive). Nothing of "24 - The bins (Night 0)" moves. No new mechanic, nothing a player can use, no number changed.
//
// THE CUT-AWAY: from the roof a wall in the way fades above its sill and what is "mounted" on it fades with it (CutawayWall).
// The posts, header, cap, sign, plate, vent box, ivies, condenser and the framed words must fade with their wall; the
// plinths, the door's frame, the ivy's stem and the two conduits stand on the pavement and stay solid. The checks ask the
// game itself, piece by piece (CutawayWall.WouldFadeWith), and that each piece is judged as itself (the hierarchy is laid
// out for it: a wall's group is too big to be one object, so each piece is its own; the door's frame and the framed words
// are one object each).
//
//   Fixit Fidget > Cafe redesign > Street 2 0 - Check first (read-only)
//   Fixit Fidget > Cafe redesign > Street 2 1 - Dress the back of house (scene)
//   Fixit Fidget > Cafe redesign > Street 2 1 - Undo (scene)
//
// Everything runs through CafeRedesignShared.Step: the survey refuses with its reasons and changes nothing; one undo group and
// the record on the café's root; the checks after (any FAIL puts everything back); the routes re-baked and the guards before
// and after; the photos before and after; never saved. Report and photos: Logs/CafeRedesign/street-2-<time>/. The first line
// in the Console: "[Street 2 - The back of house] DONE. …", "… FAILED (nothing half-done was kept): …", "… REFUSED (nothing
// was changed): …" or "… Already done in this scene: …". The check: "… CHECKED: …" or "… NOT READY …"; the undo: "… UNDONE: …",
// "… Nothing to undo: …" or "… The undo FAILED: …". Run on a scene where it is done, the check runs the step's checks again.
// ---------------------------------------------------------------------------
internal static class CafeBackOfHouseSteps
{
    public const string Title = "Street 2 - The back of house";
    const string Label = "street-2";
    const string MenuCheck = Shared.Menu + "Street 2 0 - Check first (read-only)";
    const string MenuDo = Shared.Menu + "Street 2 1 - Dress the back of house (scene)";
    const string MenuUndo = Shared.Menu + "Street 2 1 - Undo (scene)";

    // ================================================================== menus

    [MenuItem(MenuCheck)]
    static void CheckFirst() => Shared.Check(Title, Label + "-check", Survey);

    [MenuItem(MenuDo)]
    static void Dress() => Shared.Step(Title, Label, Survey, Change, Photos, guards: true, rebake: true, roomPhotos: false);

    [MenuItem(MenuUndo)]
    static void Undress() => Shared.UndoStep(Title, Label);

    [MenuItem(MenuCheck, true)]
    [MenuItem(MenuDo, true)]
    [MenuItem(MenuUndo, true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // ================================================================== THE TABLE: every position, size and turn (world metres)
    //
    // The walls' faces are never written here: they are measured (the back wall's outer face Zb, about 18.24; the west wall's
    // Xw, about -7.64; the east wall's Xe, about 7.64). "along": the piece's box centre along its wall (x on the back wall, z
    // on the west wall). "off": its box's back this far out from the wall's face. "turn": degrees about up from "its front
    // (local +z) faces out of the wall". "flip": turned 180 degrees more, then stood by its box again (for a piece whose
    // front turns out to face the wall in the photos; the blade sign has no use for it).

    // ---- 1. the frame (cubes in the sage, no collider) ----
    const float FrameProud = .04f;                  // every frame piece's face this far off the plaster
    const float CapProud = .09f;                    // the cap's
    const float Embed = .01f;                       // and every frame piece's back this far into the plaster (no seam)
    const float Sink = .01f;                        // what stands on the pavement starts this far below it (no seam)
    const float PlinthTop = .76f;                   // plinth: the pavement to here
    const float PostWidth = .16f, PostFrom = .76f, PostTo = 3.09f;   // posts: on the plinth, under the header
    const float HeaderFrom = 3.09f, HeaderTo = 3.23f;               // header (as the glazed sides' own)
    const float CapFrom = 3.23f, CapTo = 3.28f;                     // cap
    const float JambWidth = .16f, HeadHeight = .16f;                // the back door's frame: two jambs and a head round its box
    const float WestRunTo = 12.60f;                 // the west wall's plinth, header and cap: from the back corner south to here
    const float EastCorner = float.PositiveInfinity, WestCorner = float.NegativeInfinity, NorthCorner = float.PositiveInfinity;
    // Back wall posts (x): the north-east corner (flush with the east wall's face), the sign's post, two between, the north-west
    // corner (flush with the west wall's face).
    static readonly float[] BackPosts = { EastCorner, 2.05f, -1.90f, -5.85f, WestCorner };
    // West wall posts (z): the north-west corner (it wraps the corner: to the back frame's face), two to the south.
    static readonly float[] WestPosts = { NorthCorner, 15.42f, 12.72f };

    // ---- 2. on the plaster ----
    enum Side { Back, West }
    enum Stand { Pavement, Foot, Top, Middle, Pivot }   // on the pavement; its box's bottom at y; its top at y; its middle at y; its origin at y
    enum Rule { Fades, Solid }                          // from the roof: fades with its wall, or stays solid

    const string Kit = "kit:";                          // a café-kit piece (Assets/Art/Models/CafeKit/<name>.fbx)
    const string GenericProps = "Assets/Synty/PolygonGeneric/Prefabs/Props/";
    const string GenericEnv = "Assets/Synty/PolygonGeneric/Prefabs/Environment/";
    const string CityProps = "Assets/Synty/PolygonCity/Prefabs/Props/";
    const string StemBox = "box:stem";                  // g: a box in the dark wood
    const float BesideTheDoor = float.NaN;              // b: centred on the plaster between the door's east jamb and the corner post

    sealed class Row
    {
        public readonly string id, name, model;
        public readonly Side side;
        public readonly float along, y, off, scale, turn;
        public readonly Stand stand;
        public readonly bool flip, collider;
        public readonly Rule rule;
        public Row(string id, string name, string model, Side side, float along, Stand stand, float y, float off, float scale, float turn, bool flip, bool collider, Rule rule)
        {
            this.id = id; this.name = name; this.model = model; this.side = side; this.along = along; this.stand = stand; this.y = y;
            this.off = off; this.scale = scale; this.turn = turn; this.flip = flip; this.collider = collider; this.rule = rule;
        }
    }

    static readonly Row[] Rows =
    {
        //     id   name in the scene                                                   model                                       wall       along         stand           y      off         scale  turn  flip   collider  roof
        new Row("a", "CK_BladeSign (ACE'S over Back Street, on the post at x 2.05)",   Kit + "CK_BladeSign",                       Side.Back, 2.05f,        Stand.Pivot,    2.28f, FrameProud, 1f,    90f,  false, false,    Rule.Fades),  // the roundel stands out north; its wall end on the post's face
        new Row("b", "CK_StaffPlate (STAFF ONLY, beside the back door)",               Kit + "CK_StaffPlate",                      Side.Back, BesideTheDoor, Stand.Middle,   1.50f, 0f,         1f,    0f,   false, false,    Rule.Fades),  // brass, flat on the plaster
        new Row("c", "Vent box (SM_Gen_Prop_Aircon_02, high over the bench)",          GenericProps + "SM_Gen_Prop_Aircon_02.prefab", Side.Back, .95f,       Stand.Foot,     2.12f, 0f,         1f,    0f,   false, false,    Rule.Fades),  // nothing of it below 2.1 m
        new Row("d", "Ivy (SM_Gen_Env_Ivy_08, west of the middle)",                    GenericEnv + "SM_Gen_Env_Ivy_08.prefab",    Side.Back, -4.55f,       Stand.Foot,     .80f,  0f,         .76f,  0f,   false, false,    Rule.Fades),  // starts above the plinth
        new Row("e", "Ivy (SM_Gen_Env_Ivy_01, the middle)",                            GenericEnv + "SM_Gen_Env_Ivy_01.prefab",    Side.Back, -3.05f,       Stand.Foot,     .92f,  0f,         .90f,  0f,   false, false,    Rule.Fades),
        new Row("f", "Ivy (SM_Gen_Env_Ivy_11, hanging under the header over the bench)", GenericEnv + "SM_Gen_Env_Ivy_11.prefab", Side.Back, -.85f,        Stand.Top,      3.05f, 0f,         .85f,  0f,   false, false,    Rule.Fades),
        new Row("g", "Ivy stem (from the pavement to the ivy)",                        StemBox,                                    Side.Back, -4.90f,       Stand.Pavement, .80f,  0f,         1f,    0f,   false, false,    Rule.Solid),  // y: its top
        new Row("h", "Conduits (SM_Prop_Pipe_Small_02, behind the tree's planter)",    CityProps + "SM_Prop_Pipe_Small_02.prefab", Side.Back, -6.70f,       Stand.Pavement, 0f,    0f,         1f,    0f,   false, true,     Rule.Solid),
        new Row("i", "Condenser (SM_Prop_Aircon_01, over West Street)",                CityProps + "SM_Prop_Aircon_01.prefab",     Side.West, 17.25f,       Stand.Foot,     2.00f, 0f,         1f,    0f,   false, false,    Rule.Fades),  // above heads
        new Row("j", "Conduit (SM_Prop_Pipe_Small_01, West Street)",                   CityProps + "SM_Prop_Pipe_Small_01.prefab", Side.West, 16.45f,       Stand.Pavement, 0f,    0f,         1f,    0f,   false, true,     Rule.Solid),
        new Row("k", "CK_AFrameFace (the café's chalk words, on the west wall)",       Kit + "CK_AFrameFace",                      Side.West, 14.07f,       Stand.Middle,   1.75f, .01f,       1.4f,  0f,   false, false,    Rule.Fades),  // in a sage frame (below)
    };
    const float StemWidth = .05f, StemDepth = .03f;     // g: 0.05 wide, 0.03 off the plaster
    const float KFrameWidth = .05f, KFrameProud = .03f; // k's frame: four sage boxes round the words, 0.05 wide, 0.03 off the plaster
    const float BesideMargin = .01f;                    // b needs this much plaster either side of it

    // ---- 3. keep clear (the checks) ----
    const float LidFromX = 3.05f, LidToX = 5.75f, LidBelow = 3.35f, LidMostOff = .10f;    // the far lid swings up against the wall
    const float WalkFromX = -5.3f, WalkToX = 1.9f, WalkBelow = 2.0f, WalkMostOff = .13f;  // the rear-lane neighbour, 0.4-0.75 m off it
    const float AceClear = .6f;                         // no new collider this near where Ace stands (measured: the bins' own spots)
    const float SignLowest = 2.2f;                      // the sign's lowest point (Ace's capsule is 2.0 m tall)
    const float OnFace = .02f;                          // "on its wall": its box's back within this of where the table puts it

    // ---- the step's photos (before and after): from, at, field of view ----
    static readonly (string name, Vector3 from, Vector3 at, float fov)[] Views =
    {
        ("1-across-back-street-the-whole-wall", new Vector3(0f, 1.7f, 28.2f), new Vector3(0f, 1.75f, 18.2f), 62f),
        ("2-back-door-looking-west-eye-height", new Vector3(6.63f, 1.65f, 19.02f), new Vector3(-7.6f, 1.65f, 19.0f), 62f),
        // 3: the reveal camera's place, read from the scene ("Reveal camera (the lid lifts)"), else (6.4, 2.2, 22.59) at (3.89, 1.9, 18.9)
        ("4-west-street-at-the-west-wall", new Vector3(-16.0f, 1.7f, 15.3f), new Vector3(-7.64f, 1.6f, 15.4f), 62f),
        ("5-above-the-north-west-corner", new Vector3(-14.5f, 9.0f, 26.5f), new Vector3(-4.0f, .8f, 16.5f), 55f),
    };
    static readonly Vector3 RevealFrom = new Vector3(6.4f, 2.2f, 22.59f), RevealAt = new Vector3(3.89f, 1.9f, 18.9f);

    // ================================================================== where things are (paths under the café's root)

    const string BinsPath = "24 - The bins (Night 0)";
    const string DoorName = "Back door (outside)";            // the prefab, a direct child of the bins
    const string RevealName = "Reveal camera (the lid lifts)";
    const string FarLidPath = "Dumpster/Far lid (his)";
    static readonly string[] AceSpots = { "Ace - outside the back door", "Ace - at the near half", "Ace - at the far half" };
    const string BackWallName = "Back plaster", WestWallName = "Left rear plaster", EastWallName = "Right plaster";
    const string PalettePath = "Assets/Playtests/AcesCafeLayout/Cafe palette.asset";
    const string PaletteSage = "Sage joinery";
    const string StemMaterialPath = "Assets/Art/Materials/CC_Wood_Espresso.mat";   // the café's dark wood (its counters' espresso stain)
    static readonly Vector3 SageRayFrom = new Vector3(-9.5f, .4f, 6f);              // at the west bulkhead below the glass, looking east

    // The groups (the step's own, under "30 - cafe redesign/<Title>").
    const string BackGroupName = "Back wall (Back Street)";
    const string WestGroupName = "West wall's plaster end (West Street)";
    const string DoorFrameName = "Back door's frame";
    const string KGroupName = "The café's chalk words in a sage frame";

    // ================================================================== the plan (the survey fills it; the change, the checks and the photos use it)

    sealed class FrameBox
    {
        public string name, role;
        public Side side;
        public Bounds box;
        public Rule rule;
        public bool door;    // one of the back door's frame (one object, solid)
    }

    sealed class Plan
    {
        public Transform player;
        public readonly HashSet<Renderer> movers = new HashSet<Renderer>();
        public Rays rays;
        public Renderer back, west, east;
        public float zb, xw, xe, sillHeight, paveBack, paveWest;
        public Bounds interior, door, farLid;
        public Material sage, stem;
        public string sageFrom, stemFrom;
        public Transform bins;
        public readonly Dictionary<Transform, (Vector3 position, Quaternion rotation)> binsBefore = new Dictionary<Transform, (Vector3, Quaternion)>();
        public readonly List<(string name, Vector3 at)> ace = new List<(string, Vector3)>();
        public readonly Dictionary<string, GameObject> assets = new Dictionary<string, GameObject>();
        public readonly List<FrameBox> frame = new List<FrameBox>();
        public float plateAlong;
        public string plateWhy;
        public bool bulkheadFound;
        public float bulkheadNorth, bulkheadFace, bulkheadTop;
        public string bulkheadMaterial;
        public Vector3 revealFrom = RevealFrom, revealAt = RevealAt;
        public float revealFov = 40f;
        public int lightsBefore;
        // As CutawayWall: the sill's height clamped to the wall, from its foot.
        public float Sill(Renderer wall) { Bounds b = Box(wall); return b.min.y + Mathf.Clamp(sillHeight, 0f, Mathf.Max(0f, b.size.y - .05f)); }
        public Renderer WallOf(Side s) => s == Side.Back ? back : west;
        public float Pave(Side s) => s == Side.Back ? paveBack : paveWest;
    }

    static Plan plan;

    // ================================================================== the survey (changes nothing; refuses with the reasons)

    static void Survey(Shared.Run run)
    {
        var p = plan = new Plan { player = run.Player };
        bool done = Shared.Done(run, Title);
        Transform made = Shared.Find(run, Shared.RedesignGroup + "/" + Title);
        if (!done)
            run.Require(made == null || made.childCount == 0,
                $"'{Shared.RedesignGroup}/{Title}' is already in the scene with things in it, but the step's record isn't: something was left half-done. Delete that group (it is only this step's), then run this again.");
        List<string> steps = Shared.Records(run.Cafe).OrderBy(r => r.order).Select(r => $"{r.order}. {r.step}").ToList();
        run.Info("The redesign's steps already in this scene: " + (steps.Count > 0 ? string.Join("; ", steps) : "none") + ".");
        run.Require(Vector3.Distance(run.Cafe.lossyScale, Vector3.one) < 1e-4f && Quaternion.Angle(run.Cafe.rotation, Quaternion.identity) < .01f,
            "The café's root is turned or scaled: this step's boxes are laid out in world metres under it.");

        // ---- what moves in the street (never part of what the rays measure) ----
        foreach (StreetLife life in Shared.InScene<StreetLife>(run))
            foreach (StreetLife.Actor a in life.actors)
                if (a != null && a.actor != null)
                    foreach (Renderer r in a.actor.GetComponentsInChildren<Renderer>(true)) p.movers.Add(r);
        p.rays = new Rays(Shared.InScene<MeshRenderer>(run, false).Where(r => !Moving(p, r) && (made == null || !r.transform.IsChildOf(made))));
        run.Info($"The rays read the scene's {p.rays.Count} drawn meshes (the street's {p.movers.Count} moving renderers, Ace and this step's own pieces left out).");

        // ---- the walls: CafeViewMode's cut-away walls ----
        CafeViewMode view = Shared.InScene<CafeViewMode>(run).FirstOrDefault();
        run.Require(view != null, "No CafeViewMode in the scene: the cut-away walls (and their sill) are read from it.");
        Renderer[] cuts = (view.cutawayWalls ?? Array.Empty<Renderer>()).Where(r => r != null).ToArray();
        p.back = cuts.FirstOrDefault(r => r.name == BackWallName);
        p.west = cuts.FirstOrDefault(r => r.name == WestWallName);
        p.east = cuts.FirstOrDefault(r => r.name == EastWallName);
        run.Info("CafeViewMode's cut-away walls: " + string.Join("; ", cuts.Select(r => $"{r.name} ({Shared.BoundsText(Box(r))}{(r.enabled ? "" : ", not drawn")})")) + ".");
        run.Require(p.back != null && p.west != null && p.east != null,
            $"CafeViewMode's cut-away walls must be '{BackWallName}', '{WestWallName}' and '{EastWallName}' (found: {string.Join(", ", cuts.Select(r => r.name))}).");
        Bounds bb = Box(p.back), wb = Box(p.west), eb = Box(p.east);
        run.Require(bb.size.x > bb.size.z * 10f && wb.size.z > wb.size.x * 10f && eb.size.z > eb.size.x * 10f,
            "The walls aren't the long thin boxes this step reads (the back wall along x, the west and east walls along z).");
        p.zb = bb.max.z;
        p.xw = wb.min.x;
        p.xe = eb.max.x;
        p.interior = MinMax(new Vector3(wb.max.x, bb.min.y, eb.min.z), new Vector3(eb.min.x, bb.max.y, bb.min.z));
        var so = new SerializedObject(view);
        SerializedProperty sill = so.FindProperty("cutawayHeight");
        run.Require(sill != null, "CafeViewMode has no 'cutawayHeight' (the sill): the cut-away rule can't be asked.");
        p.sillHeight = sill.floatValue;
        run.Info($"Measured: the back wall's outer face Zb = {F(p.zb)} (x {F(bb.min.x)}..{F(bb.max.x)}), the west wall's Xw = {F(p.xw)} (z {F(wb.min.z)}..{F(wb.max.z)}), " +
                 $"the east wall's Xe = {F(p.xe)}; the room inside x {F(p.interior.min.x)}..{F(p.interior.max.x)}, z ..{F(p.interior.max.z)}; " +
                 $"the walls' sill {F(p.sillHeight, "0.00")} m up (CafeViewMode), at y {F(p.Sill(p.back))} on the back wall.");
        if (Mathf.Abs(bb.min.x - p.xw) > .2f || Mathf.Abs(bb.max.x - p.xe) > .2f)
            run.Info($"The back wall's box ends at x {F(bb.min.x)} and {F(bb.max.x)}, not at the side walls' faces: its frame runs face to face ({F(p.xw)} to {F(p.xe)}).");

        // ---- the bins: nothing of them may move (positions kept to compare after) ----
        p.bins = Shared.Need(run, BinsPath);
        foreach (Transform t in p.bins.GetComponentsInChildren<Transform>(true)) p.binsBefore[t] = (t.position, t.rotation);
        Transform door = p.bins.Find(DoorName);
        run.Require(door != null, $"'{BinsPath}/{DoorName}' (the back door's prefab) isn't in the scene.");
        p.door = Shared.RendererBounds(door);
        run.Require(p.door.size.x > .6f && p.door.size.x < 1.3f && p.door.size.y > 1.8f && p.door.size.y < 2.6f && Mathf.Abs(p.door.min.z - p.zb) < .15f,
            $"The back door's box isn't a door on the back wall: {Shared.BoundsText(p.door)} (expected about 0.82 x 2.1 m, its back on z {F(p.zb)}).");
        run.Info($"The back door (its own box): {Shared.BoundsText(p.door)}: {F(p.door.size.x)} wide, {F(p.door.size.y)} high, standing {F(p.door.max.z - p.zb)} off the wall " +
                 $"(its frame stands {F(FrameProud)} off: {(p.door.max.z - p.zb > FrameProud + .005f ? "the door's own box is prouder than its new frame, the lead should look at photo 2" : "the frame is prouder than the door")}).");
        foreach (string name in AceSpots)
        {
            Transform t = p.bins.Find(name);
            run.Require(t != null, $"'{BinsPath}/{name}' (where Ace stands) isn't in the scene.");
            p.ace.Add((name, t.position));
        }
        run.Info("Where Ace stands (kept clear of new colliders by 0.6 m): " + string.Join("; ", p.ace.Select(a => $"{a.name} {Shared.V(a.at)}")) + ".");
        Transform lid = p.bins.Find(FarLidPath);
        if (lid != null)
        {
            p.farLid = Shared.RendererBounds(lid, true);
            run.Info($"The dumpster's far lid (shut): {Shared.BoundsText(p.farLid)}; the lid's keep-clear: x {F(LidFromX, "0.00")}..{F(LidToX, "0.00")} below {F(LidBelow, "0.00")} m, nothing more than {F(LidMostOff, "0.00")} m off the wall" +
                     (p.farLid.min.x < LidFromX || p.farLid.max.x > LidToX ? ". THE LID REACHES PAST THAT ZONE: the lead should widen it." : "."));
        }
        Transform reveal = p.bins.Find(RevealName);
        if (reveal != null)
        {
            p.revealFrom = reveal.position;
            p.revealAt = reveal.position + reveal.forward * Vector3.Distance(RevealFrom, RevealAt);
            CinemachineCamera cm = reveal.GetComponent<CinemachineCamera>();
            Camera cam = reveal.GetComponent<Camera>();
            p.revealFov = cm != null && cm.Lens.FieldOfView > 1f ? cm.Lens.FieldOfView : cam != null ? cam.fieldOfView : 40f;
        }
        run.Info($"The reveal camera's place (photo 3): {Shared.V(p.revealFrom)} looking at {Shared.V(p.revealAt)}, field of view {F(p.revealFov, "0")}" + (reveal == null ? " (not found: the brief's numbers)." : "."));

        // ---- the pavement (rays down, between the wall and the people) ----
        p.paveBack = Pavement(run, p, new[] { -6.9f, -4.2f, -2.6f, 1.3f }.Select(x => new Vector3(x, 1.5f, p.zb + .30f)), "behind the café (Back Street)");
        p.paveWest = Pavement(run, p, new[] { 13.2f, 14.8f, 15.9f, 17.8f }.Select(z => new Vector3(p.xw - .30f, 1.5f, z)), "beside the west wall (West Street)");

        // ---- the sage and the dark wood ----
        Sage(run, p);
        p.stem = AssetDatabase.LoadAssetAtPath<Material>(StemMaterialPath);
        run.Require(p.stem != null, $"{StemMaterialPath} (the café's dark wood) isn't in the project.");
        int worn = Shared.InScene<Renderer>(run).Count(r => r.sharedMaterials.Contains(p.stem));
        p.stemFrom = $"{p.stem.name} ({StemMaterialPath}; worn by {worn} renderer(s) in the scene already)";
        run.Info("The ivy's stem: " + p.stemFrom + ".");
        run.Require(!Emissive(p.sage) && !Emissive(p.stem), "The sage or the dark wood is emissive: the night's look can't take it.");

        // ---- the glazed part's own sage bulkhead on the west wall: where it ends, how the plinth meets it ----
        Bulkhead(run, p);

        // ---- the pieces' models ----
        foreach (Row r in Rows)
        {
            if (r.model == StemBox) continue;
            string path = r.model.StartsWith(Kit, StringComparison.Ordinal) ? Shared.KitModels + "/" + r.model.Substring(Kit.Length) + ".fbx" : r.model;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            run.Require(asset != null, $"{path} (piece {r.id}) isn't in the project" + (r.model.StartsWith(Kit, StringComparison.Ordinal) ? ": run Fixit Fidget > Cafe redesign > Kit 1 first." : " (POLYGON packs are copied by hand between machines)."));
            Renderer[] rs = asset.GetComponentsInChildren<Renderer>(true);
            run.Require(rs.Length > 0, $"{path} (piece {r.id}) draws nothing.");
            string glow = string.Join(", ", rs.SelectMany(x => x.sharedMaterials).Where(Emissive).Select(m => m.name).Distinct());
            run.Require(glow.Length == 0, $"{path} (piece {r.id}) wears an emissive material ({glow}): no piece may glow (the night's look).");
            run.Require(asset.GetComponentsInChildren<Light>(true).Length == 0, $"{path} (piece {r.id}) carries a light: no new light anywhere near the bins.");
            p.assets[r.id] = asset;
        }

        // ---- the frame, laid out on the measured walls ----
        PlanFrame(run, p);
        PlanPlate(run, p);
        p.lightsBefore = Shared.InScene<Light>(run).Length;

        // ---- the plan, in the report ----
        run.Line();
        run.Line("The plan (world metres; every piece stood by its own box once it is placed):");
        foreach (FrameBox f in p.frame)
            run.Info($"{f.name}: {Shared.BoundsText(f.box)} ({F(f.box.size.x)} x {F(f.box.size.y)} x {F(f.box.size.z)}), {(f.rule == Rule.Fades ? "fades with its wall" : "stays solid")}.");
        foreach (Row r in Rows)
            run.Info($"{r.id}. {r.name}: {(r.side == Side.Back ? "back wall, x" : "west wall, z")} {F(Along(p, r))}, {Describe(r)}, {F(r.off, "0.00")} off the wall, scale {F(r.scale, "0.00")}, turn {F(r.turn, "0")}{(r.flip ? " (flipped)" : "")}" +
                     $"{(r.collider ? ", one box collider" : "")}, {(r.rule == Rule.Fades ? "fades with its wall" : "stays solid")}.");
        if (p.plateWhy != null) run.Info(p.plateWhy);

        if (done)
        {
            run.Line();
            run.Line("Already done in this scene: the step's checks, on the scene as it is now (nothing is compared with before):");
            Verify(run, p, made, false);
        }
    }

    static bool Moving(Plan p, Renderer r) => r == null || p.player != null && r.transform.IsChildOf(p.player) || p.movers.Contains(r);

    static float Pavement(Shared.Run run, Plan p, IEnumerable<Vector3> from, string where)
    {
        var ys = new List<float>();
        var said = new List<string>();
        foreach (Vector3 o in from)
        {
            Rays.Hit h = p.rays.Cast(o, Vector3.down, 3f);
            bool ground = h.ok && h.normal.y > .9f;
            if (ground) ys.Add(h.point.y);
            said.Add($"({F(o.x, "0.00")}, {F(o.z, "0.00")}): {(h.ok ? $"y {F(h.point.y)} on {Shared.PathOf(h.renderer.transform)}{(ground ? "" : " (not ground)")}" : "nothing")}");
        }
        run.Require(ys.Count >= 2, $"The pavement {where} wasn't found by rays down ({string.Join("; ", said)}).");
        ys.Sort();
        float y = ys[ys.Count / 2];
        run.Info($"The pavement {where}: y {F(y)} (the middle of {ys.Count} rays; {string.Join("; ", said)})" + (ys.Last() - ys.First() > .05f ? ". UNEVEN by more than 5 cm." : "."));
        return y;
    }

    // The sage: the material the west bulkhead wears below the glass (a ray from West Street), else the palette's.
    static void Sage(Shared.Run run, Plan p)
    {
        var said = new List<string>();
        foreach (float dz in new[] { 0f, -1f, 1f, -2f, 2f })
        {
            Vector3 o = SageRayFrom + new Vector3(0f, 0f, dz);
            Rays.Hit h = p.rays.Cast(o, Vector3.right, 4f);
            bool onFace = h.ok && h.point.x >= p.xw - .25f && h.point.x <= p.xw + .10f && h.normal.x < -.7f;
            said.Add($"z {F(o.z, "0.0")}: {(h.ok ? $"{Shared.PathOf(h.renderer.transform)} at x {F(h.point.x)}, {Name(h.material)}" : "nothing")}");
            if (!onFace || h.material == null) continue;
            p.sage = h.material;
            p.sageFrom = $"measured: the west bulkhead below the glass wears {Name(h.material)} ({Shared.PathOf(h.renderer.transform)}, hit at {Shared.V(h.point)} from {Shared.V(o)})";
            break;
        }
        if (p.sage == null)
        {
            p.sage = AssetDatabase.LoadAllAssetsAtPath(PalettePath).OfType<Material>().FirstOrDefault(m => m.name == PaletteSage);
            p.sageFrom = $"from the palette: '{PaletteSage}' in {PalettePath} (the rays at the west bulkhead found no face of it: {string.Join("; ", said)})";
        }
        run.Require(p.sage != null, $"No sage: the rays at the west bulkhead found nothing ({string.Join("; ", said)}) and '{PaletteSage}' isn't in {PalettePath}.");
        run.Info("The sage: " + p.sageFrom + ".");
    }

    // The glazed part of the west wall has its own sage bulkhead below the glass; the plinth must meet it. Rays from West Street
    // along z find where it ends (the last hit, going north, that is on the café's face and isn't the plaster) and its face, top
    // and the header above it.
    static void Bulkhead(Shared.Run run, Plan p)
    {
        float lastZ = float.NaN, faceSum = 0f;
        int faces = 0;
        string material = null;
        for (int i = 0; i <= 120; i++)
        {
            float z = 11.80f + i * .01f;
            Rays.Hit h = p.rays.Cast(new Vector3(p.xw - 1.5f, .40f, z), Vector3.right, 2.2f);
            bool joinery = h.ok && h.renderer != p.west && h.point.x >= p.xw - .25f && h.point.x <= p.xw + .10f;
            if (!joinery) { if (!float.IsNaN(lastZ)) break; continue; }
            lastZ = z;
            faceSum += h.point.x;
            faces++;
            material = Name(h.material) + " on " + Shared.PathOf(h.renderer.transform);
        }
        if (float.IsNaN(lastZ))
        {
            run.Info($"The glazed part's bulkhead wasn't found by rays at y 0.40 from z 11.80 to 13.00: how the west plinth (to z {F(WestRunTo, "0.00")}) meets it is for the photos.");
            return;
        }
        p.bulkheadFound = true;
        p.bulkheadNorth = lastZ + .005f;
        p.bulkheadFace = faceSum / faces;
        p.bulkheadMaterial = material;
        float top = float.NaN, headerLo = float.NaN, headerHi = float.NaN;
        for (int i = 0; i <= 130; i++)
        {
            float y = .02f + i * .01f;
            Rays.Hit h = p.rays.Cast(new Vector3(p.xw - 1.5f, y, lastZ - .15f), Vector3.right, 2.2f);
            if (h.ok && h.renderer != p.west && h.point.x >= p.xw - .25f && h.point.x <= p.xw + .10f && h.material == p.sage) top = y;
        }
        for (int i = 0; i <= 100; i++)
        {
            float y = 2.70f + i * .01f;
            Rays.Hit h = p.rays.Cast(new Vector3(p.xw - 1.5f, y, lastZ - .15f), Vector3.right, 2.2f);
            if (h.ok && h.point.x >= p.xw - .25f && h.point.x <= p.xw + .10f && h.material == p.sage)
            {
                if (float.IsNaN(headerLo)) headerLo = y;
                headerHi = y;
            }
        }
        p.bulkheadTop = top;
        float plinthFace = p.xw - FrameProud;
        run.Info($"The glazed part's bulkhead on the west wall: it ends going north at z {F(p.bulkheadNorth)} (the plaster from there), its face at x {F(p.bulkheadFace)} " +
                 $"({material}); in the sage it reaches y {(float.IsNaN(top) ? "? (not the sage)" : F(top, "0.00"))}; the glazed side's header in the sage: y {(float.IsNaN(headerLo) ? "not found" : $"{F(headerLo, "0.00")}..{F(headerHi, "0.00")}")} (the frame's: {F(HeaderFrom, "0.00")}..{F(HeaderTo, "0.00")}). " +
                 $"How they meet: the west plinth runs south to z {F(WestRunTo, "0.00")}, {F((p.bulkheadNorth - WestRunTo) * 100f, "0.0")} cm over the bulkhead's end, its face at x {F(plinthFace)}, " +
                 $"{(plinthFace < p.bulkheadFace - .005f ? $"{F((p.bulkheadFace - plinthFace) * 100f, "0.0")} cm prouder than the bulkhead's (a step at the joint)" : plinthFace > p.bulkheadFace + .005f ? $"{F((plinthFace - p.bulkheadFace) * 100f, "0.0")} cm behind the bulkhead's face (the bulkhead's end hides it)" : "flush with the bulkhead's")}" +
                 $"{(float.IsNaN(top) ? "" : $"; its top at {F(PlinthTop, "0.00")} against the bulkhead's {F(top, "0.00")}")}.");
    }

    static void PlanFrame(Shared.Run run, Plan p)
    {
        float pb = p.paveBack - Sink, pw = p.paveWest - Sink;
        float zIn = p.zb - Embed, zFrame = p.zb + FrameProud, zCap = p.zb + CapProud;
        float xIn = p.xw + Embed, xFrame = p.xw - FrameProud, xCap = p.xw - CapProud;
        float jw0 = p.door.min.x - JambWidth, je1 = p.door.max.x + JambWidth;
        run.Require(jw0 > p.xw + 1f && je1 < p.xe - PostWidth - .05f, $"The back door's frame (x {F(jw0)}..{F(je1)}) doesn't fit between the walls' corners.");

        // The back wall.
        Add(p, "Back plinth (west of the back door)", "plinth", Side.Back, MinMax(new Vector3(p.xw, pb, zIn), new Vector3(jw0, PlinthTop, zFrame)), Rule.Solid);
        Add(p, "Back plinth (east of the back door)", "plinth", Side.Back, MinMax(new Vector3(je1, pb, zIn), new Vector3(p.xe, PlinthTop, zFrame)), Rule.Solid);
        foreach (float x in BackPosts)
        {
            float c = x == EastCorner ? p.xe - PostWidth * .5f : x == WestCorner ? p.xw + PostWidth * .5f : x;
            string name = x == EastCorner ? "Back post (the north-east corner)" : x == WestCorner ? "Back post (the north-west corner)" : $"Back post (x {F(x, "0.00")})";
            Bounds b = MinMax(new Vector3(c - PostWidth * .5f, PostFrom, zIn), new Vector3(c + PostWidth * .5f, PostTo, zFrame));
            run.Require(b.max.x <= jw0 - .02f || b.min.x >= je1 + .02f, $"{name} (x {F(b.min.x)}..{F(b.max.x)}) would stand on the back door's frame (x {F(jw0)}..{F(je1)}).");
            Add(p, name, "post", Side.Back, b, Rule.Fades);
        }
        Add(p, "Back header", "header", Side.Back, MinMax(new Vector3(p.xw, HeaderFrom, zIn), new Vector3(p.xe, HeaderTo, zFrame)), Rule.Fades);
        Add(p, "Back cap", "cap", Side.Back, MinMax(new Vector3(p.xw, CapFrom, zIn), new Vector3(p.xe, CapTo, zCap)), Rule.Fades);
        // The back door's frame: jambs to the door's top, the head across both (so no two faces lie in one plane).
        Add(p, "Back door's jamb (west)", "jamb", Side.Back, MinMax(new Vector3(jw0, pb, zIn), new Vector3(p.door.min.x, p.door.max.y, zFrame)), Rule.Solid, door: true);
        Add(p, "Back door's jamb (east)", "jamb", Side.Back, MinMax(new Vector3(p.door.max.x, pb, zIn), new Vector3(je1, p.door.max.y, zFrame)), Rule.Solid, door: true);
        Add(p, "Back door's head", "head", Side.Back, MinMax(new Vector3(jw0, p.door.max.y, zIn), new Vector3(je1, p.door.max.y + HeadHeight, zFrame)), Rule.Solid, door: true);

        // The west wall's plaster end: from the back corner (round it, to the back frame's face) south to WestRunTo.
        Add(p, "West plinth", "plinth", Side.West, MinMax(new Vector3(xFrame, pw, WestRunTo), new Vector3(xIn, PlinthTop, zFrame)), Rule.Solid);
        foreach (float z in WestPosts)
        {
            bool corner = z == NorthCorner;
            string name = corner ? "West post (the north-west corner)" : $"West post (z {F(z, "0.00")})";
            Bounds b = corner ? MinMax(new Vector3(xFrame, PostFrom, p.zb - PostWidth), new Vector3(xIn, PostTo, zFrame))
                              : MinMax(new Vector3(xFrame, PostFrom, z - PostWidth * .5f), new Vector3(xIn, PostTo, z + PostWidth * .5f));
            Add(p, name, "post", Side.West, b, Rule.Fades);
        }
        Add(p, "West header", "header", Side.West, MinMax(new Vector3(xFrame, HeaderFrom, WestRunTo), new Vector3(xIn, HeaderTo, zFrame)), Rule.Fades);
        Add(p, "West cap", "cap", Side.West, MinMax(new Vector3(xCap, CapFrom, WestRunTo), new Vector3(xIn, CapTo, zCap)), Rule.Fades);
    }

    static void Add(Plan p, string name, string role, Side side, Bounds box, Rule rule, bool door = false) =>
        p.frame.Add(new FrameBox { name = name, role = role, side = side, box = box, rule = rule, door = door });

    // b: on the plaster between the door's east jamb and the corner post; if that is too narrow, west of the west jamb (his call).
    static void PlanPlate(Shared.Run run, Plan p)
    {
        float width = p.assets.TryGetValue("b", out GameObject plate) ? AssetWidth(plate) : .25f;
        float from = p.door.max.x + JambWidth, to = p.xe - PostWidth;
        if (to - from >= width + 2f * BesideMargin)
        {
            p.plateAlong = (from + to) * .5f;
            return;
        }
        p.plateAlong = p.door.min.x - JambWidth - .05f - width * .5f;
        p.plateWhy = $"HIS CALL: the plaster between the door's east jamb (x {F(from)}) and the corner post (x {F(to)}) is {F(to - from)} wide, too narrow for the {F(width)} plate with " +
                     $"{F(BesideMargin * 100f, "0")} cm either side, so it goes west of the west jamb, 5 cm from it (x {F(p.plateAlong)}).";
    }

    static float AssetWidth(GameObject asset)
    {
        Renderer[] rs = asset.GetComponentsInChildren<Renderer>(true);
        MeshFilter f = rs.Select(r => r.GetComponent<MeshFilter>()).FirstOrDefault(x => x != null && x.sharedMesh != null);
        return f != null ? f.sharedMesh.bounds.size.x * Mathf.Abs(f.transform.lossyScale.x) : .25f;
    }

    // ================================================================== the change (one undo group; Shared.Step puts everything back on a FAIL)

    static void Change(Shared.Run run)
    {
        Plan p = plan;
        Transform group = Shared.StepGroup(run, Title);
        Transform back = Shared.Group(run, group, BackGroupName);
        Transform west = Shared.Group(run, group, WestGroupName);
        Transform doorFrame = Shared.Group(run, back, DoorFrameName);

        var built = new Dictionary<string, GameObject>();
        foreach (FrameBox f in p.frame)
            built[f.name] = MakeBox(run, f.door ? doorFrame : f.side == Side.Back ? back : west, f.name, f.box, p.sage);
        foreach (Row r in Rows)
            built[r.name] = MakePiece(run, p, r, r.side == Side.Back ? back : west, built);

        // The marker the labs read.
        BackOfHouse marker = Shared.AddComponent<BackOfHouse>(run, group.gameObject);
        Undo.RecordObject(marker, run.Title);
        Renderer[] signParts = built[RowOf("a").name].GetComponentsInChildren<Renderer>(true);
        marker.sign = signParts.FirstOrDefault(x => x.sharedMaterials.Any(m => m != null && m.name.StartsWith("CF_Blade", StringComparison.Ordinal)))
                      ?? signParts.OrderByDescending(x => x.bounds.size.sqrMagnitude).FirstOrDefault();
        marker.plate = built[RowOf("b").name].GetComponentInChildren<Renderer>(true);
        marker.doorHead = built["Back door's head"].GetComponent<Renderer>();
        marker.header = built["Back header"].GetComponent<Renderer>();
        marker.posts = p.frame.Where(f => f.role == "post").OrderBy(f => f.side).Select(f => built[f.name].GetComponent<Renderer>()).ToArray();
        marker.fadesWithTheBackWall = Parts(p, built, Side.Back, Rule.Fades);
        marker.fadesWithTheWestWall = Parts(p, built, Side.West, Rule.Fades);
        marker.staysSolid = Parts(p, built, Side.Back, Rule.Solid).Concat(Parts(p, built, Side.West, Rule.Solid)).ToArray();
        EditorUtility.SetDirty(marker);
        Shared.Note(run, $"Made: {p.frame.Count} frame boxes in {Name(p.sage)}, {Rows.Length} pieces on the plaster (k with its 4-box frame); BackOfHouse on the group: " +
                         $"{marker.fadesWithTheBackWall.Length} renderers fade with the back wall, {marker.fadesWithTheWestWall.Length} with the west wall, {marker.staysSolid.Length} stay solid.");
        Physics.SyncTransforms();
        Verify(run, p, group, true);
    }

    static Renderer[] Parts(Plan p, Dictionary<string, GameObject> built, Side side, Rule rule)
    {
        var list = new List<Renderer>();
        foreach (FrameBox f in p.frame.Where(f => f.side == side && f.rule == rule)) list.Add(built[f.name].GetComponent<Renderer>());
        foreach (Row r in Rows.Where(r => r.side == side && r.rule == rule))
        {
            GameObject go = built[r.name];
            Transform root = r.id == "k" ? go.transform.parent : go.transform;    // k: the words and their frame
            list.AddRange(root.GetComponentsInChildren<Renderer>(true));
        }
        return list.Where(x => x != null).Distinct().ToArray();
    }

    static Row RowOf(string id) => Rows.First(r => r.id == id);

    // A sage (or dark wood) cube filling a world box: no collider, not static.
    static GameObject MakeBox(Shared.Run run, Transform parent, string name, Bounds box, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetPositionAndRotation(box.center, Quaternion.identity);
        go.transform.localScale = box.size;
        go.transform.SetParent(parent, true);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        GameObjectUtility.SetStaticEditorFlags(go, 0);
        return Shared.Made(run, go);
    }

    static GameObject MakePiece(Shared.Run run, Plan p, Row r, Transform parent, Dictionary<string, GameObject> built)
    {
        float along = Along(p, r);
        float pave = p.Pave(r.side) - Sink;
        if (r.model == StemBox)
        {
            Bounds stem = MinMax(new Vector3(along - StemWidth * .5f, pave, p.zb - Embed), new Vector3(along + StemWidth * .5f, r.y, p.zb + StemDepth));
            return MakeBox(run, parent, r.name, stem, p.stem);
        }
        if (r.id == "k") parent = Shared.Group(run, parent, KGroupName);

        var go = (GameObject)PrefabUtility.InstantiatePrefab(p.assets[r.id], parent);
        go.name = r.name;
        float yaw = (r.side == Side.Back ? 0f : 270f) + r.turn + (r.flip ? 180f : 0f);
        Vector3 first = r.side == Side.Back ? new Vector3(along, r.y, p.zb) : new Vector3(p.xw, r.y, along);
        go.transform.SetPositionAndRotation(first, Quaternion.Euler(0f, yaw, 0f));
        go.transform.localScale = Vector3.one * r.scale;

        // Stood by its own box: its back on the wall (or as far off as the table says), its middle along the wall, its height by the rule.
        Bounds b = Shared.RendererBounds(go.transform);
        Vector3 d = Vector3.zero;
        if (r.side == Side.Back) { d.z = p.zb + r.off - b.min.z; d.x = along - b.center.x; }
        else { d.x = p.xw - r.off - b.max.x; d.z = along - b.center.z; }
        switch (r.stand)
        {
            case Stand.Pavement: d.y = pave + Sink - b.min.y; break;
            case Stand.Foot: d.y = r.y - b.min.y; break;
            case Stand.Top: d.y = r.y - b.max.y; break;
            case Stand.Middle: d.y = r.y - b.center.y; break;
            case Stand.Pivot: d.y = 0f; break;
        }
        go.transform.position += d;

        // No colliders but h's and j's one box; nothing static.
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
        {
            c.enabled = false;
            if (PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
        {
            if (GameObjectUtility.GetStaticEditorFlags(t.gameObject) == 0) continue;
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject)) PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
        }
        if (r.collider)
        {
            Bounds at = Shared.RendererBounds(go.transform);
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(at.center);
            Vector3 s = go.transform.InverseTransformVector(at.size);
            box.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        }
        if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        Shared.Made(run, go);

        if (r.id == "k")
        {
            // The words' frame: four sage boxes round the face's own box, from the plaster to 3 cm off it.
            Bounds f = Shared.RendererBounds(go.transform);
            float x0 = p.xw - KFrameProud, x1 = p.xw + Embed, w = KFrameWidth;
            MakeBox(run, parent, "Its frame (top)", MinMax(new Vector3(x0, f.max.y, f.min.z - w), new Vector3(x1, f.max.y + w, f.max.z + w)), p.sage);
            MakeBox(run, parent, "Its frame (bottom)", MinMax(new Vector3(x0, f.min.y - w, f.min.z - w), new Vector3(x1, f.min.y, f.max.z + w)), p.sage);
            MakeBox(run, parent, "Its frame (north)", MinMax(new Vector3(x0, f.min.y, f.max.z), new Vector3(x1, f.max.y, f.max.z + w)), p.sage);
            MakeBox(run, parent, "Its frame (south)", MinMax(new Vector3(x0, f.min.y, f.min.z - w), new Vector3(x1, f.max.y, f.min.z)), p.sage);
        }
        return go;
    }

    static float Along(Plan p, Row r) => float.IsNaN(r.along) ? p.plateAlong : r.along;

    static string Describe(Row r) => r.stand switch
    {
        Stand.Pavement => r.model == StemBox ? $"from the pavement to y {F(r.y, "0.00")}" : "standing on the pavement",
        Stand.Foot => $"its foot at y {F(r.y, "0.00")}",
        Stand.Top => $"its top at y {F(r.y, "0.00")}",
        Stand.Middle => $"its middle at y {F(r.y, "0.00")}",
        _ => $"its origin at y {F(r.y, "0.00")}",
    };

    // ================================================================== the checks (after the change; and the read-only check on a scene where it's done)

    // Everything is found again by name under the group and read from the scene as it is: the boxes' bounds, the walls' faces,
    // the game's own cut-away rule. compareBins: the bins' positions against the survey's (only straight after the change).
    static void Verify(Shared.Run run, Plan p, Transform group, bool compareBins)
    {
        run.Line();
        run.Line("The checks:");
        if (group == null) { run.Check(false, $"the step's group '{Title}' is in the scene"); return; }
        var named = new Dictionary<string, List<Transform>>();
        foreach (Transform t in group.GetComponentsInChildren<Transform>(true))
        {
            if (!named.TryGetValue(t.name, out List<Transform> list)) named[t.name] = list = new List<Transform>();
            list.Add(t);
        }
        Transform One(string name) => named.TryGetValue(name, out List<Transform> found) && found.Count == 1 ? found[0] : null;

        // ---- every piece is there, once ----
        var frame = new Dictionary<FrameBox, Renderer>();
        foreach (FrameBox f in p.frame)
        {
            Transform t = One(f.name);
            Renderer r = t != null ? t.GetComponent<Renderer>() : null;
            if (r != null && r.enabled && t.gameObject.activeInHierarchy) frame[f] = r;
        }
        var pieces = new Dictionary<Row, Transform>();
        foreach (Row r in Rows)
        {
            Transform t = One(r.name);
            if (t != null && t.gameObject.activeInHierarchy && t.GetComponentsInChildren<Renderer>(false).Any(x => x.enabled)) pieces[r] = t;
        }
        run.Check(frame.Count == p.frame.Count && pieces.Count == Rows.Length,
            $"every piece of the tables is in the scene, once, drawn: {frame.Count} of {p.frame.Count} frame boxes, {pieces.Count} of {Rows.Length} pieces" +
            (frame.Count < p.frame.Count || pieces.Count < Rows.Length
                ? " (missing: " + string.Join(", ", p.frame.Where(f => !frame.ContainsKey(f)).Select(f => f.name).Concat(Rows.Where(r => !pieces.ContainsKey(r)).Select(r => r.id))) + ")" : ""));
        if (frame.Count < p.frame.Count || pieces.Count < Rows.Length) return;
        Transform kGroup = pieces[RowOf("k")].parent;
        var kFrame = new[] { "Its frame (top)", "Its frame (bottom)", "Its frame (north)", "Its frame (south)" }.Select(n => kGroup.Find(n)).ToArray();
        run.Check(kGroup.name == KGroupName && kFrame.All(t => t != null && t.GetComponent<Renderer>() != null),
            $"k's words hang in their frame of four sage boxes, one object ('{kGroup.name}': {kFrame.Count(t => t != null)} of 4 boxes)");

        // ---- each on its wall, where the table says (its box from the scene) ----
        foreach (FrameBox f in p.frame)
        {
            Bounds b = frame[f].bounds;
            float back = f.side == Side.Back ? b.min.z - p.zb : p.xw - b.max.x;    // < 0: its back is in the plaster
            float face = f.side == Side.Back ? b.max.z - p.zb : p.xw - b.min.x;
            float proud = f.role == "cap" ? CapProud : FrameProud;
            run.Check(back >= -Embed - OnFace && back <= OnFace && Mathf.Abs(face - proud) <= .005f,
                $"{f.name} sits on its wall: its back {F(-back * 100f, "0.0")} cm into the plaster, its face {F(face * 100f, "0.0")} cm off it ({F(proud * 100f, "0")} wanted); {Shared.BoundsText(b)}");
        }
        foreach (Row r in Rows) CheckPlaced(run, p, r, pieces[r]);
        Transform k = pieces[RowOf("k")];
        Bounds kb = Shared.RendererBounds(k);
        foreach (Transform t in kFrame)
        {
            Bounds b = t.GetComponent<Renderer>().bounds;
            run.Check(Mathf.Abs(b.max.x - (p.xw + Embed)) <= .005f && b.min.x <= kb.min.x - .005f,
                $"k's frame ({t.name}) is on the plaster and stands {F((p.xw - b.min.x) * 100f, "0.0")} cm off it, in front of the words' face ({F((p.xw - kb.min.x) * 100f, "0.0")} cm)");
        }

        // ---- the frame closes ----
        Bounds Of(string name) => frame[p.frame.First(f => f.name == name)].bounds;
        foreach (string run2 in new[] { "Back header", "Back cap" })
        {
            Bounds b = Of(run2);
            run.Check(b.min.x <= p.xw + .005f && b.max.x >= p.xe - .005f,
                $"the {run2.Substring(5)} runs the whole back wall: x {F(b.min.x)}..{F(b.max.x)}, {F(b.size.x)} m (the west wall's face {F(p.xw)} to the east wall's {F(p.xe)})");
        }
        var low = p.frame.Where(f => f.side == Side.Back && (f.role == "plinth" || f.role == "jamb")).Select(f => frame[f].bounds).OrderBy(b => b.min.x).ToList();
        // (16 Nov, the lead, after the first run on his Mac: the door stands between its jambs: its own box closes that part.)
        float reach = p.xw, gap = 0f;
        foreach (Bounds b in low.Append(p.door).OrderBy(q => q.min.x)) { gap = Mathf.Max(gap, b.min.x - reach); reach = Mathf.Max(reach, b.max.x); }
        gap = Mathf.Max(gap, p.xe - reach);
        Bounds head = Of("Back door's head");
        run.Check(gap <= .005f && Mathf.Abs(Of("Back door's jamb (west)").max.y - head.min.y) <= .005f && Mathf.Abs(Of("Back door's jamb (east)").max.y - head.min.y) <= .005f,
            $"the back plinth runs the whole wall, broken only by the door between its jambs (the widest gap {F(gap * 100f, "0.0")} cm; {string.Join(" + ", low.Select(b => F(b.size.x, "0.00")))} m), and the head sits on the jambs at y {F(head.min.y)}");
        foreach (string run2 in new[] { "West plinth", "West header", "West cap" })
        {
            Bounds b = Of(run2);
            float corner = p.zb + (run2 == "West cap" ? CapProud : FrameProud);
            run.Check(b.min.z <= WestRunTo + .005f && b.max.z >= corner - .005f,
                $"the {run2.Substring(5)} runs the whole west wall's plaster end and round the corner: z {F(b.min.z)}..{F(b.max.z)}, {F(b.size.z)} m (to the back frame's face {F(corner)})");
        }
        if (p.bulkheadFound)
            run.Check(Of("West plinth").min.z <= p.bulkheadNorth + .005f,
                $"the west plinth meets the glazed part's own bulkhead: it runs to z {F(Of("West plinth").min.z)}, the bulkhead ends at z {F(p.bulkheadNorth)}");
        foreach (FrameBox f in p.frame.Where(f => f.role == "post"))
        {
            Bounds b = frame[f].bounds;
            Bounds plinth = Of(f.side == Side.Back ? (b.center.x < p.door.min.x ? "Back plinth (west of the back door)" : "Back plinth (east of the back door)") : "West plinth");
            Bounds header = Of(f.side == Side.Back ? "Back header" : "West header");
            run.Check(Mathf.Abs(b.min.y - plinth.max.y) <= .005f && Mathf.Abs(b.max.y - header.min.y) <= .005f,
                $"{f.name} stands on the plinth (y {F(b.min.y)}) and holds the header (y {F(b.max.y)})");
        }
        Bounds westCorner = Of("West post (the north-west corner)"), backCorner = Of("Back post (the north-west corner)");
        run.Check(westCorner.max.z >= backCorner.max.z - .005f && westCorner.min.x <= backCorner.min.x - FrameProud + .005f,
            $"the north-west corner is closed: the west corner post reaches the back frame's face (z {F(westCorner.max.z)}) and the back corner post meets it (x {F(backCorner.min.x)})");

        // ---- the sign, the plate ----
        Bounds sign = Shared.RendererBounds(pieces[RowOf("a")]);
        Bounds post = Of("Back post (x 2.05)");
        run.Check(sign.min.y >= SignLowest, $"the ACE'S sign is over everyone's head: its lowest point at y {F(sign.min.y)} ({F(SignLowest, "0.0")} or more)");
        run.Check(Mathf.Abs(sign.min.z - post.max.z) <= .005f && sign.min.x >= post.min.x - .005f && sign.max.x <= post.max.x + .005f && sign.size.z >= .9f,
            $"the ACE'S sign is fixed to the post at x {F(post.center.x, "0.00")}: its wall end on the post's face (z {F(sign.min.z)}, the post's {F(post.max.z)}), x {F(sign.min.x)}..{F(sign.max.x)} on the post's {F(post.min.x)}..{F(post.max.x)}, standing {F(sign.size.z, "0.00")} m out over Back Street");
        Bounds plate = Shared.RendererBounds(pieces[RowOf("b")]);
        Bounds jamb = Of("Back door's jamb (east)"), jambW = Of("Back door's jamb (west)");
        Bounds cornerPost = Of("Back post (the north-east corner)");
        bool east = plate.min.x >= jamb.max.x + .005f && plate.max.x <= cornerPost.min.x - .005f;
        bool westOf = plate.max.x <= jambW.min.x - .005f;
        run.Check(east || westOf && p.plateWhy != null,
            $"the brass plate is on the plaster beside the door, clear of its frame: x {F(plate.min.x)}..{F(plate.max.x)} " +
            (east ? $"between the east jamb ({F(jamb.max.x)}) and the corner post ({F(cornerPost.min.x)})" : $"west of the west jamb ({F(jambW.min.x)})"));

        // ---- keep clear ----
        Renderer[] mine = group.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
        float Off(Bounds b) => b.max.z - p.zb;
        var lid = mine.Where(r => r.bounds.max.x > LidFromX && r.bounds.min.x < LidToX && r.bounds.min.y < LidBelow && r.bounds.min.z < p.zb + 1.5f && r.bounds.max.z > p.zb - .3f).ToList();
        var lidOver = lid.Where(r => Off(r.bounds) > LidMostOff + 1e-4f).ToList();
        run.Check(lidOver.Count == 0,
            $"the lid: nothing new stands more than {F(LidMostOff, "0.00")} m off the wall in x {F(LidFromX, "0.00")}..{F(LidToX, "0.00")} below {F(LidBelow, "0.00")} m " +
            $"({lid.Count} piece(s) there, the furthest {F(lid.Select(r => Off(r.bounds)).DefaultIfEmpty(0f).Max())} m off" + (lidOver.Count > 0 ? "; over: " + string.Join(", ", lidOver.Select(r => r.name)) : "") + ")");
        var walk = mine.Where(r => r.bounds.max.x > WalkFromX && r.bounds.min.x < WalkToX && r.bounds.min.y < WalkBelow && r.bounds.min.z < p.zb + 1.5f && r.bounds.max.z > p.zb - .3f).ToList();
        var walkOver = walk.Where(r => Off(r.bounds) > WalkMostOff + 1e-4f).ToList();
        run.Check(walkOver.Count == 0,
            $"the walker: nothing new lower than {F(WalkBelow, "0.0")} m stands more than {F(WalkMostOff, "0.00")} m off the wall in x {F(WalkFromX, "0.0")}..{F(WalkToX, "0.0")} " +
            $"({walk.Count} piece(s) there, the furthest {F(walk.Select(r => Off(r.bounds)).DefaultIfEmpty(0f).Max())} m off" + (walkOver.Count > 0 ? "; over: " + string.Join(", ", walkOver.Select(r => r.name)) : "") + ")");
        Collider[] solids = group.GetComponentsInChildren<Collider>(true).Where(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy).ToArray();
        foreach ((string name, Vector3 at) in p.ace)
        {
            float nearest = solids.Select(c => Flat(c.bounds.ClosestPoint(new Vector3(at.x, c.bounds.center.y, at.z)) - at).magnitude).DefaultIfEmpty(float.PositiveInfinity).Min();
            run.Check(nearest >= AceClear, $"Ace: no new collider within {F(AceClear, "0.0")} m of '{name}' ({(float.IsPositiveInfinity(nearest) ? "none near" : F(nearest, "0.00") + " m to the nearest")})");
        }
        var cross = mine.Where(r => Overlap(r.bounds, p.interior) > .001f).ToList();
        run.Check(cross.Count == 0, $"the room: nothing new crosses a wall's inner face (the room inside x {F(p.interior.min.x)}..{F(p.interior.max.x)}, z ..{F(p.interior.max.z)})" +
                                    (cross.Count > 0 ? ": " + string.Join(", ", cross.Select(r => r.name)) : ""));
        Light[] lights = group.GetComponentsInChildren<Light>(true);
        int lightsNow = Shared.InScene<Light>(run).Length;
        var glow = mine.Where(r => r.sharedMaterials.Any(Emissive)).ToList();
        run.Check(lights.Length == 0 && (!compareBins || lightsNow == p.lightsBefore) && glow.Count == 0,
            $"the look: no light added ({lights.Length} in the group; {lightsNow} in the scene{(compareBins ? $", {p.lightsBefore} before" : "")}) and nothing emissive" + (glow.Count > 0 ? ": " + string.Join(", ", glow.Select(r => r.name)) : ""));

        // ---- colliders, static ----
        Transform h = pieces[RowOf("h")], j = pieces[RowOf("j")];
        var stray = solids.Where(c => !(c.transform == h || c.transform == j)).ToList();
        bool oneBox(Transform t) => t.GetComponentsInChildren<Collider>(true).Count(c => c.enabled) == 1 && t.GetComponents<BoxCollider>().Count(c => c.enabled) == 1;
        run.Check(stray.Count == 0 && oneBox(h) && oneBox(j),
            $"colliders: h and j have one box each and nothing else of the step is solid{(stray.Count > 0 ? " (also: " + string.Join(", ", stray.Select(c => Shared.PathOf(c.transform))) + ")" : "")}");
        var statics = group.GetComponentsInChildren<Transform>(true).Where(t => GameObjectUtility.GetStaticEditorFlags(t.gameObject) != 0).ToList();
        run.Check(statics.Count == 0, "nothing of the step is marked static" + (statics.Count > 0 ? " (" + string.Join(", ", statics.Take(6).Select(t => t.name)) + ")" : ""));

        // ---- the sage is one material ----
        var sageParts = frame.Values.Concat(kFrame.Select(t => t.GetComponent<Renderer>())).ToList();
        var mats = sageParts.SelectMany(r => r.sharedMaterials).Distinct().ToList();
        run.Check(mats.Count == 1 && mats[0] == p.sage && sageParts.All(r => r.sharedMaterials.Length == 1),
            $"the sage is one material: the frame's {sageParts.Count} boxes wear {string.Join(", ", mats.Select(Name))}");

        // ---- the cut-away, by the game's own rule ----
        var objects = new List<(string name, Side side, Rule rule, Transform root)>();
        foreach (FrameBox f in p.frame) objects.Add((f.name, f.side, f.rule, f.door ? frame[f].transform.parent : frame[f].transform));
        foreach (Row r in Rows) objects.Add((r.id + ". " + r.name, r.side, r.rule, r.id == "k" ? pieces[r].parent : pieces[r]));
        foreach (var o in objects.GroupBy(x => x.root).Select(g => g.First()))
        {
            Renderer[] parts = o.root.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
            string what = o.root.name == DoorFrameName ? "the back door's frame (its two jambs and head, one object)" : o.root.name == KGroupName ? "k, the words in their frame (one object)" : o.name;
            var answers = new List<string>();
            bool right = true;
            foreach (Renderer wall in new[] { p.back, p.west, p.east })
            {
                bool fades = false;
                var judged = new HashSet<Transform>();
                foreach (Renderer part in parts)
                    if (CutawayWall.WouldFadeWith(part, Box(wall), p.Sill(wall), out Transform asIt)) { fades = true; judged.Add(asIt); }
                    else if (asIt != null) judged.Add(asIt);
                bool own = wall == p.WallOf(o.side);
                bool want = own && o.rule == Rule.Fades;
                bool itself = judged.Count == 1 && judged.First() == o.root;
                if (own) right &= fades == want && itself;
                else if (fades) answers.Add($"it also fades with {wall.name}");
                if (own) answers.Insert(0, $"{(fades ? "fades" : "stays solid")} with {wall.name}{(itself ? ", judged as itself" : $", judged as {string.Join(" / ", judged.Select(t => t != null ? t.name : "?"))}")}");
            }
            run.Check(right, $"the cut-away: {what} {(o.rule == Rule.Fades ? "must fade" : "must stay solid")}: the game says it {string.Join("; ", answers)}");
        }

        // ---- the bins didn't move ----
        if (compareBins)
        {
            var moved = p.binsBefore.Where(kv => kv.Key == null || Vector3.Distance(kv.Key.position, kv.Value.position) > 1e-4f || Quaternion.Angle(kv.Key.rotation, kv.Value.rotation) > .01f)
                                    .Select(kv => kv.Key != null ? kv.Key.name : "(gone)").ToList();
            run.Check(moved.Count == 0, $"nothing in '{BinsPath}' moved ({p.binsBefore.Count} things compared before and after)" + (moved.Count > 0 ? ": " + string.Join(", ", moved.Take(8)) : ""));
        }

        // ---- the marker ----
        BackOfHouse marker = group.GetComponent<BackOfHouse>();
        run.Check(marker != null && marker.sign != null && marker.plate != null && marker.doorHead != null && marker.header != null && marker.posts.Length == BackPosts.Length + WestPosts.Length
                  && marker.fadesWithTheBackWall.Length > 0 && marker.fadesWithTheWestWall.Length > 0 && marker.staysSolid.Length > 0
                  && marker.fadesWithTheBackWall.Concat(marker.fadesWithTheWestWall).Concat(marker.staysSolid).All(r => r != null && r.transform.IsChildOf(group)),
            marker == null ? "the labs' marker (BackOfHouse) is on the group" :
            $"the labs' marker (BackOfHouse) is on the group and filled: the sign ({(marker.sign != null ? marker.sign.name : "none")}), the plate, the door's head, the header, " +
            $"{marker.posts.Length} posts, {marker.fadesWithTheBackWall.Length} + {marker.fadesWithTheWestWall.Length} renderers that fade, {marker.staysSolid.Length} that stay solid");

        // ---- for the lead: what the new pieces touch (not a check) ----
        Touching(run, p, group, mine);
    }

    static void CheckPlaced(Shared.Run run, Plan p, Row r, Transform t)
    {
        Bounds b = Shared.RendererBounds(t);
        float back = r.side == Side.Back ? b.min.z - p.zb : p.xw - b.max.x;
        float along = r.side == Side.Back ? b.center.x : b.center.z;
        float y = r.stand switch
        {
            Stand.Pavement => b.min.y - p.Pave(r.side),
            Stand.Foot => b.min.y - r.y,
            Stand.Top => b.max.y - r.y,
            Stand.Middle => b.center.y - r.y,
            _ => t.position.y - r.y,
        };
        float wantBack = r.model == StemBox ? -Embed : r.off;
        float wantY = r.model == StemBox ? -Sink : 0f;
        bool ok = Mathf.Abs(back - wantBack) <= OnFace && Mathf.Abs(along - Along(p, r)) <= OnFace && Mathf.Abs(y - wantY) <= OnFace;
        if (r.model == StemBox) ok &= Mathf.Abs(b.max.y - r.y) <= .005f;
        string axis = r.side == Side.Back ? "x" : "z";
        run.Check(ok, $"{r.id}. {r.name} sits on its wall: its back {F(back * 100f, "0.0")} cm off the plaster ({F(wantBack * 100f, "0.0")} wanted), {axis} {F(along)} ({F(Along(p, r))} wanted), " +
                      $"{Describe(r)} ({F(y * 100f, "0.0")} cm out); {Shared.BoundsText(b)}");
    }

    // What the new pieces' boxes touch in the scene (the walls, the pavement and anything the size of a building left out).
    static void Touching(Shared.Run run, Plan p, Transform group, Renderer[] mine)
    {
        var lines = new List<string>();
        foreach (MeshRenderer other in p.rays.All)
        {
            if (other == p.back || other == p.west || other == p.east || other.transform.IsChildOf(group)) continue;
            Bounds o = other.bounds;
            if (o.size.x > 6f || o.size.z > 6f || o.size.y > 6f) continue;
            foreach (Renderer r in mine)
            {
                Bounds b = r.bounds;
                b.Expand(-.01f);
                if (!b.Intersects(o)) continue;
                lines.Add($"{r.name} with {Shared.PathOf(other.transform)} ({Shared.BoundsText(o)})");
                break;
            }
        }
        run.Info(lines.Count == 0 ? "Nothing else in the scene touches the new pieces' boxes (walls, pavement and building-sized things aside)."
                                  : $"For the lead, what the new pieces' boxes touch ({lines.Count}): " + string.Join("; ", lines.Take(16)) + (lines.Count > 16 ? "; …" : "") + ".");
    }

    // ================================================================== the photos (before and after)

    static void Photos(Shared.Run run)
    {
        Plan p = plan;
        foreach (var v in Views) Shared.Photo(run, v.name, v.from, v.at, v.fov);
        Shared.Photo(run, "3-reveal-camera-place", p.revealFrom, p.revealAt, p.revealFov);
        Shared.GameCameraPhoto(run, "6-game-camera");
    }

    // ================================================================== small things

    static bool Emissive(Material m) => m != null && m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION") && m.GetColor("_EmissionColor").maxColorComponent > .004f;

    // A renderer's world box; a renderer switched off reports none, so then its mesh's box is carried into the world.
    static Bounds Box(Renderer r)
    {
        Bounds b = r.bounds;
        if (b.size.sqrMagnitude > 1e-8f) return b;
        MeshFilter f = r.GetComponent<MeshFilter>();
        if (f == null || f.sharedMesh == null) return b;
        Bounds m = f.sharedMesh.bounds;
        Matrix4x4 w = r.transform.localToWorldMatrix;
        var o = new Bounds(w.MultiplyPoint3x4(m.min), Vector3.zero);
        for (int i = 0; i < 8; i++)
            o.Encapsulate(w.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? m.min.x : m.max.x, (i & 2) == 0 ? m.min.y : m.max.y, (i & 4) == 0 ? m.min.z : m.max.z)));
        return o;
    }

    static Bounds MinMax(Vector3 min, Vector3 max)
    {
        var b = new Bounds();
        b.SetMinMax(Vector3.Min(min, max), Vector3.Max(min, max));
        return b;
    }

    static float Overlap(Bounds a, Bounds b) =>
        Mathf.Min(Mathf.Max(0f, Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x)),
        Mathf.Min(Mathf.Max(0f, Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y)),
                  Mathf.Max(0f, Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z))));

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static string Name(Material m) => m != null ? m.name : "(none)";
    static string F(float f, string format = "0.000") => Shared.F(f, format);

    // Rays against the drawn meshes themselves (readable in Edit Mode; the street has no colliders by day): both faces.
    sealed class Rays
    {
        public struct Hit
        {
            public bool ok;
            public float distance;
            public Vector3 point, normal;
            public Renderer renderer;
            public Material material;
        }

        sealed class Shape { public Vector3[] vertices; public int[][] triangles; }

        readonly List<MeshRenderer> renderers;
        readonly Dictionary<Mesh, Shape> shapes = new Dictionary<Mesh, Shape>();
        public int Count => renderers.Count;
        public IReadOnlyList<MeshRenderer> All => renderers;

        public Rays(IEnumerable<MeshRenderer> from)
        {
            renderers = from.Where(r => r != null && r.enabled && !r.forceRenderingOff && r.gameObject.activeInHierarchy && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly).ToList();
        }

        Shape ShapeOf(Mesh m)
        {
            if (shapes.TryGetValue(m, out Shape s)) return s;
            s = null;
            try
            {
                Vector3[] v = m.vertices;
                if (v != null && v.Length == m.vertexCount && v.Length > 0)
                {
                    var tris = new int[m.subMeshCount][];
                    for (int i = 0; i < m.subMeshCount; i++) tris[i] = m.GetTopology(i) == MeshTopology.Triangles ? m.GetTriangles(i) : Array.Empty<int>();
                    s = new Shape { vertices = v, triangles = tris };
                }
            }
            catch (Exception) { s = null; }
            shapes[m] = s;
            return s;
        }

        public Hit Cast(Vector3 origin, Vector3 direction, float reach, Func<Renderer, bool> skip = null)
        {
            Vector3 dir = direction.normalized;
            var ray = new Ray(origin, dir);
            var best = new Hit { distance = reach };
            foreach (MeshRenderer r in renderers)
            {
                if (r == null || skip != null && skip(r)) continue;
                Bounds bounds = r.bounds;
                bounds.Expand(.002f);
                if (!bounds.IntersectRay(ray, out float enter) || enter > best.distance) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                Mesh mesh = f != null ? f.sharedMesh : null;
                if (mesh == null) continue;
                Shape s = ShapeOf(mesh);
                if (s == null) continue;
                // In the mesh's own space; with the direction carried (not normalised) its distances are the world's.
                Matrix4x4 toLocal = f.transform.worldToLocalMatrix;
                Vector3 o = toLocal.MultiplyPoint3x4(origin), d = toLocal.MultiplyVector(dir);
                Material[] mats = r.sharedMaterials;
                for (int sub = 0; sub < s.triangles.Length; sub++)
                {
                    int[] t = s.triangles[sub];
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        Vector3 a = s.vertices[t[i]], e1 = s.vertices[t[i + 1]] - a, e2 = s.vertices[t[i + 2]] - a;
                        Vector3 pv = Vector3.Cross(d, e2);
                        float det = Vector3.Dot(e1, pv);
                        if (Mathf.Abs(det) < 1e-12f) continue;
                        float inv = 1f / det;
                        Vector3 tv = o - a;
                        float u = Vector3.Dot(tv, pv) * inv;
                        if (u < 0f || u > 1f) continue;
                        Vector3 qv = Vector3.Cross(tv, e1);
                        float w = Vector3.Dot(d, qv) * inv;
                        if (w < 0f || u + w > 1f) continue;
                        float dist = Vector3.Dot(e2, qv) * inv;
                        if (dist <= 1e-5f || dist >= best.distance) continue;
                        Matrix4x4 toWorld = f.transform.localToWorldMatrix;
                        Vector3 wa = toWorld.MultiplyPoint3x4(a), wb = toWorld.MultiplyPoint3x4(a + e1), wc = toWorld.MultiplyPoint3x4(a + e2);
                        Vector3 n = Vector3.Cross(wb - wa, wc - wa).normalized;
                        if (Vector3.Dot(n, dir) > 0f) n = -n;    // the face toward the ray
                        best = new Hit
                        {
                            ok = true, distance = dist, point = origin + dir * dist, normal = n, renderer = r,
                            material = mats.Length == 0 ? null : mats[Mathf.Min(sub, mats.Length - 1)],
                        };
                    }
                }
            }
            return best;
        }
    }
}
#endif
