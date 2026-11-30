using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// THE CAFÉ'S STAGE: EACH STAR PUTS SOMETHING ON THE SHOP FRONT, THE MORNING AFTER (29 Nov 2026, "the café is the baby")
//
// His words that night: "like the cafe itself should be the baby, and seeing it grow and become a franchise should be sooo
// aparent." Until tonight a star was a toast: from outside, Day 1 and Day 27 were the same picture.
//
// THE RULE (the lead's; StarPrizes has the words): money grows the room, which is his; stars grow the shop front, which is
// HQ's. Every star puts one brass star on a rail over the door, and HQ sends something for the front that money cannot buy:
//
//   from the keys   the rail itself: a brass bar on the roof's edge over the door, five stems each with an empty socket
//                   (five dots in a row from the roof: the promise)
//   star 1          the A-board with its chalk faces, the two door planters with their bushes
//   star 2          the pavement table as it has always stood (west of the door), and the same set again at the east end
//   star 3          the round ACE'S sign's twin on the East Street corner
//   star 4          a banner on each front corner: a brass pole, a sage cloth, a brass star
//   star 5          the fifth brass star closes the rail (and the lease opens: Spine.LeaseReady, as before)
//
// NOT A MECHANIC. A number the game already has (ReputationLedger.StarsEarned) switches things on. Nothing here can be
// clicked, bought, moved or lost; nothing changes a day.
//
// HIS SCENE IS NOT CHANGED. Everything is done in Play, three ways (the table below says which piece goes which way):
//   Show    a piece already in the scene is switched off until its star and on from then (never on if the scene has it off)
//   Copy    a copy of a piece already in the scene, moved or turned, renamed at once ("Star 2 - ..."), every script off it
//   Shape   plain shapes in a material the scene already wears (the lounge lamp's brass, the chalk frame's sage; the
//           seven stars in a gold made in play from that brass, lighter and less of a mirror, so they read from the roof): no
//           collider, no light, nothing that glows, no shadow
// What it makes hangs under its own object ("Café stage (while playing)"), a parent a group, so nothing of his is moved and
// nothing that searches the scene by name finds a copy.
//
// WHEN. A star is counted at closing (ReputationLedger.Settle), under the phone, in the dark. Its things arrive THE NEXT
// MORNING: once the day is open, the opening shot is over AND ITS TITLE CARD HAS GONE (it holds up to 6 s over the game:
// DayIntro.HasTheScreen), the HUD is back and nothing else has the screen, then 0.75 s later
// (the HUD's own "New star!" toast's delay: that toast and HQ's line are this arrival's only words), one group after another
// on real time, each with a short pop and a soft swish, the brass star last with the sign's knock. No camera is ever moved.
// From the roof nothing waits (the whole front is in the picture). In first person each group waits for his eyes: its
// middle in front of the camera and inside the screen, and nothing solid between his eye and it (EyesOn). From inside the
// room that is never so (the pavement is behind the front wall's solid lower panel, the rail and the banners are above the
// ceiling): there the things wait their 20 s and then arrive anyway, and if he steps out of the door inside those 20 s he
// sees them arrive, each as he looks at it.
//
// ON THE MORNING'S FILM (30 Nov 2026; the switch OnFilm in the table). When that morning's opening plays in Full, the film
// shows the delivery instead: its slot 2 is the whole shop front from across the street (DayIntro: front.delivery), where the
// star's groups come in with their pop and swish, and its last shot is the name over the door (street.front), where the brass
// star lands on the rail at the sign beat. It is the same arrival, begun by the film instead of by the clear morning; what the
// film does not get to (a skip, Short, Off, a dropped shot, an error) arrives after the title card by the rules above.
//
// THE SAVE ALONE DECIDES, AND LOADING IS ALWAYS AT ONCE. A save with three stars opens with three stars' things standing.
// "Stars whose things have arrived" rides in the save as one of the quests' own counters (Quests.Add / Quests.Counter, the
// way Spine.CartTaught reads the cart's: no new field), kept as the count plus one so that "never said" (a save from before
// tonight: it then starts equal to its stars, and nothing replays) differs from "none yet". If he quits at the evening's
// phone after a star, the things arrive on the next morning he plays. The stage itself never writes the save: the counter is
// written by the game's own checkpoints (closing, Open Tomorrow).
//
// WHAT ELSE IT MINDS.
//   * The cart: on the cart there is no stage at all (the shut shop owns the front: ShutShop); it is made when the café is.
//   * The reload: made as the scene comes in and again after a reload, as QuestHud is (TitleScreen runs the hooks again).
//   * The cut-away walls: after every change they look again for what hangs on them (CafeLayout.AfterArranging's three calls).
//   * The night: a piece that is away is not solid either. The night walk makes its solids from a list baked in Edit Mode
//     (NightCollision), which holds the planters, the pavement table and the A-board's faces: while a night runs, the solids
//     of whatever is still away are switched off (GraceHouse reads the same solids by their scene path).
//   * StarPrizes.DeliveryBusy is kept true from the moment a star is counted whose things have not arrived until its arrival
//     has finished (the morning's picture waits on it).
//   * Static pieces: the A-board and the planters are part of the scene's static batch, which draws them where they were
//     baked: they appear at their turn without the pop (a scale on them would not be drawn).
//
// THE LAB: Fixit Fidget > Café > Stage - the stars' pieces (lab, drives itself) (CafeStageLab; photos in Logs/CafeStage).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class CafeStage : MonoBehaviour
{
    public enum How { Show, Copy, Shape }
    public enum Form { None, Rail, RailStar, Banner }

    /// <summary>One line of the table: one thing a star brings (rows with the same id are one group and arrive together).</summary>
    public sealed class StageRow
    {
        /// <summary>0: from the keys. 1 to 5: it stands from this star on.</summary>
        public int star;
        /// <summary>Its group ("star2.table-east"): for the labs and the phone, never saved.</summary>
        public string id = "";
        public How how;
        /// <summary>Show, Copy: a path under the café's root.</summary>
        public string source = "";
        /// <summary>Show, Copy: how the names of the source's children to take begin; null: the source itself.</summary>
        public string[] parts;
        /// <summary>Copy: the copy stands this far from its source (world metres).</summary>
        public Vector3 move;
        /// <summary>Copy: instead, the copy stands at <see cref="at"/>, turned <see cref="yaw"/> about up (never mirrored: its letters must read).</summary>
        public bool placed;
        /// <summary>Copy (placed) and Shape: world metres.</summary>
        public Vector3 at;
        public float yaw;
        /// <summary>Copy: its colliders stay (only where the original stops Ace too, and only outside the room).</summary>
        public bool keepColliders;
        public Form form;
        /// <summary>Shape, a rail's star: which stem it stands on (0 the west one).</summary>
        public int slot;
    }

    // =========================================================================================================
    // THE TABLE: EVERY NUMBER OF THE STAGE, ONE LINE A PIECE (world metres; x west - to east +, z the front 0 to the back 18)
    // "Move this, turn that, make that bigger" is one line here; a look is dropped by deleting its line in Rows.
    // =========================================================================================================

    // ---- where things are found: paths under the café's root (ShutShop.CafeRoot), as the scene has them ----
    const string BoardPath = "18 - cafe furnishing/D - Entrance and waiting nook/Patio A-frame";                // the A-board
    const string WordsPath = ShutShop.Words;                                                                     // the storefront's words (the A-board's two faces live here)
    const string PlantersPath = "16 - POLYGON cafe details/Patio";                                               // the two door planters
    const string ArtFixPath = "30 - cafe redesign/Art fixes/Patio (art fixes a07, a59, a61)";                    // six bushes, two spindle chairs, the flower
    const string BistroPath = "08 - front patio bistro nook";                                                    // the pavement table, its chairs' boxes, the bud vase
    const string BladePath = WordsPath + "/CK_BladeSign (west facade, front corner)";                            // the round ACE'S sign
    const string BrassFrom = "31 - furniture/Not furniture (fixed)/Floor lamp (lounge)/Pole";                    // lends the brass (InteriorBrass)
    const string SageFrom = "30 - cafe redesign/Street 2 - The back of house/West wall's plaster end (West Street)/The café's chalk words in a sage frame/Its frame (top)";   // lends the sage (InteriorSage)

    // ---- the rail over the door (from the keys) ----
    static readonly Vector3 RailAt = new Vector3(0f, 3.30f, -.25f);        // the bar's middle: over the door, on the roof's edge
    const float RailLength = 2.6f;                                         // the bar, along x
    const float RailBar = .09f;                                            // the bar's thickness (round): about 5 px from the roof (it was .06, a 2 px line nobody saw)
    const float RailPostsApart = 2.46f;                                    // its two posts, this far apart
    const float RailPost = .09f;                                           // a post's thickness
    const float RailFoot = 3.10f;                                          // the posts go down to here (0.10 into the facade's top, about 3.2, so no gap shows)
    static readonly float[] StemsAt = { -1.04f, -.52f, 0f, .52f, 1.04f };  // x of the five stems; star 1 on the west one, filling eastwards
    const float Stem = .07f;                                               // a stem's thickness: about 4 px from the roof (it was .045)
    // ---- the five sockets: the empty places, each a small disc on its stem's top where its star will stand ----
    // A disc faces the street and leans as the stars lean; a star that arrives stands in its place (the disc is thinner than the
    // star and fits inside the star's waist, so it is hidden in it). One mesh for the five: one more drawn piece, not five.
    const float SocketAcross = .17f;                                       // about 9 x 8 px from the roof; under the star's waist (StarAcross x StarWaist = .185)
    const float SocketThick = .03f;                                        // thinner than a star (StarThick)
    static readonly bool SocketsInGold = true;                                      // true: the stars' gold; false: the rail's brass. From the roof the brass reads darker than the floor
                                                                           // it is drawn on (luma 73 on 126 in the photos of 29 Nov), so brass dots would not show there

    // ---- a brass star on the rail ----
    const float StarMiddle = 3.60f;                                        // the height of a star's middle
    const float StarAcross = .44f;                                         // the circle its five points stand on (so it is 0.42 wide, 0.40 tall: about 22 x 16 px from the roof)
    const float StarThick = .05f;                                          // front to back
    const float StarWaist = .42f;                                          // its inner points, as a share of its outer ones (.38 is the classic star; plumper reads better small)
    const float StarLean = 12f;                                            // degrees it leans back (its top to the north), to face the roof camera a little more

    // ---- the stars' gold: one material for all seven stars (the rail's five, the banners' two), made in play from the brass ----
    // The borrowed brass is URP Lit, base (0.65, 0.48, 0.24), metallic 0.65, smoothness 0.46, no base map, no emission (Cafe
    // palette, InteriorBrass). At that much metal a face shows the sky's reflection tinted by its colour, not its colour: from
    // the roof the first stars were a dark olive (the lab's photos of 29 Nov). The gold is the same shader and settings with
    // these three numbers; it wears no base map and never glows, so it goes dark with the night as the brass does.
    // From the roof a star is drawn on the room's floor inside the door (about (120, 120, 103) at 9 AM), not on the fascia's green:
    // to stand out there it must be light as well as warm, so the colour is at the light end of gold and no metal is left in it.
    static readonly Color StarGold = new Color(1.00f, .78f, .24f);         // a world gold in the family of the HUD's star gold (UiSkin.Gold, f2a61f), lighter and yellower
    const float StarGoldMetal = 0f;                                        // the brass is .65: with none, a star shows its own colour in full
    const float StarGoldSmooth = .30f;                                     // the brass is .46: a little duller, so a star facing the sky is not the sky's mirror

    // ---- star 2: the pavement table again, at the east end ----
    static readonly Vector3 EastTableMove = new Vector3(10.25f, 0f, 0f);   // the whole set moved this far: its table lands at (6.20, 0, -1.85)

    // ---- star 3: the round sign's twin on the East Street front corner ----
    static readonly Vector3 EastSignAt = new Vector3(7.67f, 2.28f, .03f);  // its bracket's foot (the west one's is at -7.67)
    const float EastSignYaw = 180f;                                        // turned, never mirrored: its letters read

    // ---- star 4: a banner on each front corner ----
    static readonly Vector3 BannerWestFoot = new Vector3(-6.9f, 3.05f, -.30f);   // where the west pole leaves the corner post
    static readonly Vector3 BannerEastFoot = new Vector3(6.9f, 3.05f, -.30f);    // the east one
    const float PoleLength = 1.5f;                                         // the brass pole
    const float PoleRise = 40f;                                            // degrees up from level, leaning out towards the street
    const float PoleThick = .045f;
    const float RodThick = .03f;                                           // the short rod across the pole's tip that the cloth hangs from
    const float ClothWide = .62f, ClothLong = 1.0f, ClothThick = .016f;    // the cloth (the café's sage); it faces the street
    const float BannerStar = .34f;                                         // the brass star on the cloth (one star through it, so each face has it)
    const float BannerStarDown = .40f;                                     // its middle, this far down the cloth from the rod
    const float BannerLowest = 2.3f;                                       // no part of a banner may hang lower than this (the labs check it)
    const float SwayDegrees = 2.5f, SwaySpeed = .9f;                       // the cloth swings this far, this fast (radians a second), on the world's own clock

    // ---- the morning's film shows the delivery (30 Nov 2026) ----
    const bool OnFilm = true;                                              // THE SWITCH. true: on a Full morning with a star's things waiting, the film's slot 2 shows them arrive
                                                                           // (DayIntro: front.delivery) and the brass star lands in street.front. false: the arrival is always after the title
                                                                           // card, with no camera moved, exactly as before the film (29 Nov)

    // ---- the arrival (seconds of real time) ----
    public const float ArriveAfter = .75f;                                 // after the morning is clear (the HUD's own star toast waits the same)
    const float PopSeconds = .32f;                                         // one piece's pop
    const float PopFrom = .05f;                                            // the share of its size a piece starts from
    const float PieceGap = .07f;                                           // between the pieces of one group
    const float GroupGap = .30f;                                           // between two groups
    const float StarGap = .35f;                                            // after the last group, before the brass star
    public const float EyesWaitGame = 20f;                                 // first person: a group not looked at arrives anyway after this long
    const float EyeMargin = .04f;                                          // "inside the screen": this share in from each edge
    const float Ceiling = 3.15f;                                           // a piece whose middle is higher is not seen from inside the room (the ceiling is at 3.2, drawn from inside only)
    const string GroupSound = "cloth.lift";                                // a group arrives: the dust sheet's own soft swish
    const string StarSound = "intro.sign";                                 // the brass star goes up: the sign's wooden knock

    /// <summary>The quests' counter that rides in the save: stars whose things have arrived, PLUS ONE (0: this save never said).
    /// SAVE IDENTITY, never rename.</summary>
    public const string CountArrived = "stage.arrived";

    static StageRow Show(int star, string id, string source, params string[] parts) =>
        new StageRow { star = star, id = id, how = How.Show, source = source, parts = parts != null && parts.Length > 0 ? parts : null };

    static StageRow CopyMoved(int star, string id, string source, Vector3 move, bool keepColliders, params string[] parts) =>
        new StageRow { star = star, id = id, how = How.Copy, source = source, move = move, keepColliders = keepColliders,
                       parts = parts != null && parts.Length > 0 ? parts : null };

    static StageRow CopyPlaced(int star, string id, string source, Vector3 at, float yaw) =>
        new StageRow { star = star, id = id, how = How.Copy, source = source, placed = true, at = at, yaw = yaw };

    static StageRow Shape(int star, string id, Form form, Vector3 at, int slot = 0) =>
        new StageRow { star = star, id = id, how = How.Shape, form = form, at = at, slot = slot };

    // What stands where (the lead's decisions). In each star, the order here is the order of arrival; the brass star is always last.
    static readonly StageRow[] Rows =
    {
        Shape(0, "rail", Form.Rail, RailAt),                                                                          // from the keys: the bar, its posts, five bare stems
        Show(1, "star1.board", BoardPath),                                                                            // the A-board...
        Show(1, "star1.board", WordsPath, "CK_AFrameFace"),                                                           // ...and its two chalk faces
        Show(1, "star1.planters", PlantersPath, "Patio - Planter_01"),                                                // the two door planters...
        Show(1, "star1.planters", ArtFixPath, "Door planter bush"),                                                   // ...and their six bushes
        Shape(1, "rail.star1", Form.RailStar, RailAt, 0),
        Show(2, "star2.table-west", BistroPath, "Outdoor bistro table", "Outdoor chair", "Terracotta bud vase", "Single flower"),   // the pavement table as it stands today (the scene has the old flower off: it stays off)...
        Show(2, "star2.table-west", ArtFixPath, "Patio spindle chair", "Patio flower"),                               // ...its two chairs and its flower
        CopyMoved(2, "star2.table-east", BistroPath, EastTableMove, true, "Outdoor bistro table", "Outdoor chair", "Terracotta bud vase"),   // the same set at the east end (the originals stop Ace by night: so do these)
        CopyMoved(2, "star2.table-east", ArtFixPath, EastTableMove, false, "Patio spindle chair", "Patio flower"),
        Shape(2, "rail.star2", Form.RailStar, RailAt, 1),
        CopyPlaced(3, "star3.sign-east", BladePath, EastSignAt, EastSignYaw),                                         // the round sign's twin
        Shape(3, "rail.star3", Form.RailStar, RailAt, 2),
        Shape(4, "star4.banner-west", Form.Banner, BannerWestFoot),
        Shape(4, "star4.banner-east", Form.Banner, BannerEastFoot),
        Shape(4, "rail.star4", Form.RailStar, RailAt, 3),
        Shape(5, "rail.star5", Form.RailStar, RailAt, 4),                                                             // the fifth star closes the rail; nothing else arrives
    };

    // =========================================================================================================

    public static CafeStage Instance { get; private set; }

    /// <summary>First person: a group not looked at arrives anyway after this long (a lab shortens it for one check).</summary>
    public static float EyesWaitMost = EyesWaitGame;

    /// <summary>The table's switch OnFilm as this Play session has it (a lab lowers it for one check; it is the table's again at
    /// the next session).</summary>
    public static bool FilmNow = OnFilm;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        EyesWaitMost = EyesWaitGame;
        FilmNow = OnFilm;
    }

    // Made as the scene comes in, and again after a reload (TitleScreen runs these hooks again: each finds its own first).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        if (Instance != null || !Application.isPlaying) return;
        if (FindAnyObjectByType<DayClock>() == null) return;   // a scene with no day has no shop front to dress
        if (Spine.OnCart) return;                              // the cart's chapter: the shut shop owns the front (ShutShop)
        new GameObject("Café stage (while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags }.AddComponent<CafeStage>();
    }

    // One thing that is switched on and off: his own object (Show) or one the stage made.
    sealed class Piece
    {
        public Transform t;
        public Vector3 rest;     // the scale it has when it stands (put back exactly)
        public bool wasOn;       // the scene has it on (a piece the scene has off is never switched on)
        public bool pops;        // false: part of the scene's static batch (it appears without the pop)
        public string path = ""; // his own object's path from the scene's root (the night's solids are named by it)
        public string under = "";// the same with a slash: how the path of anything inside it begins
        public bool begun;       // this arrival has brought it on
    }

    sealed class Group
    {
        public string id = "";
        public int star;
        public bool made;        // the stage made it (Copy, Shape)
        public bool brassStar;   // a rail's star: always the last of its star's arrival
        public Transform holder; // made groups: their own parent
        public readonly List<Piece> pieces = new List<Piece>();
        public Bounds box;       // where it stands (measured while it stood)
        public bool boxKnown;
        public float popAt = -1f;
    }

    readonly List<Group> groups = new List<Group>();
    readonly List<string> problems = new List<string>();
    readonly List<Group> toCome = new List<Group>();
    readonly List<Group> popping = new List<Group>();
    readonly List<Transform> sways = new List<Transform>();
    readonly List<Group> swayOf = new List<Group>();
    Transform cafe;
    Material brass, sage, gold;   // brass and sage are the scene's own (borrowed, shared); gold is the stage's one copy
    Mesh starMesh, socketsMesh;
    readonly List<Bounds> socketBoxes = new List<Bounds>();
    CafeViewMode view;
    Camera eye;
    int arrivingStar;
    bool ownDelivery, groupsDone, wasNight;
    bool filming, starReleased, heldForClear;   // the morning's film has this arrival; its brass star may land; what is left waits for a clear morning
    float arrivalBegan, eyesSince, lastGroupAt, othersDoneAt, clearFor;

    // ------------------------------------------------------------------ what other code and the labs read

    /// <summary>What each star brings, in the table's own lines (the phone may ask; star 0 is "from the keys").</summary>
    public static IReadOnlyList<StageRow> Table => Rows;

    /// <summary>The table's lines for one star (0: from the keys).</summary>
    public static IEnumerable<StageRow> Brings(int star)
    {
        foreach (StageRow row in Rows) if (row.star == star) yield return row;
    }

    /// <summary>Stars whose things are standing now (0 to 5).</summary>
    public int StarsShown { get; private set; }
    /// <summary>A star that has been counted and whose things wait for their morning (0: none).</summary>
    public int Waiting { get; private set; }
    /// <summary>An arrival is playing.</summary>
    public bool Arriving => arrivingStar != 0;
    /// <summary>The star whose things are arriving now (0: none).</summary>
    public int ArrivingStar => arrivingStar;
    /// <summary>How many of this arrival's groups have begun to come in (labs: the half-way photo).</summary>
    public int GroupsBegun { get; private set; }
    /// <summary>Arrivals played to their end in this Play session, and how long the last one took (real seconds).</summary>
    public int ArrivalsPlayed { get; private set; }
    /// <summary>Of those, how many ended while the morning's film still had them (labs).</summary>
    public int ArrivalsOnFilm { get; private set; }
    public float LastArrivalSeconds { get; private set; }
    /// <summary>While a night runs: how many of the night's solids are switched off because their piece is still away.</summary>
    public int NightSolidsOff { get; private set; }
    /// <summary>What could not be found or made, in plain words (empty: all well). Never a warning in the console.</summary>
    public IReadOnlyList<string> Problems => problems;
    /// <summary>The stars whose things have arrived, as the save's counter holds it (0 to 5).</summary>
    public static int Arrived => Mathf.Clamp(Quests.Counter(CountArrived) - 1, 0, ReputationRules.MaxStars);
    /// <summary>The save has said how many arrived (false: a save from before the stage, until the stage first reads it).</summary>
    public static bool ArrivedKnown => Quests.Counter(CountArrived) > 0;

    /// <summary>Every group's id, in the table's order.</summary>
    public IEnumerable<string> Ids
    {
        get { foreach (Group g in groups) yield return g.id; }
    }

    /// <summary>The star a group belongs to (0: from the keys; -1: no such group).</summary>
    public int StarOf(string id) { Group g = Find(id); return g != null ? g.star : -1; }
    /// <summary>The stage made this group (a copy or a shape), rather than showing his own pieces.</summary>
    public bool MadeByTheStage(string id) { Group g = Find(id); return g != null && g.made; }
    /// <summary>How many things a group switches on.</summary>
    public int PieceCount(string id) { Group g = Find(id); return g != null ? g.pieces.Count : 0; }
    /// <summary>The group stands: every piece of it is on (false for a group with nothing in it).</summary>
    public bool Stands(string id) => Stands(Find(id));
    /// <summary>The group stands and every piece of it has exactly the scale it had (labs: after an arrival).</summary>
    public bool AtRest(string id)
    {
        Group g = Find(id);
        if (!Stands(g)) return false;
        foreach (Piece p in g.pieces) if (p.t == null || p.t.localScale != p.rest) return false;
        return true;
    }

    /// <summary>The made or found object of a group: its own parent for a copy or a shape, its first piece for a shown one
    /// (null when nothing of it was found).</summary>
    public Transform PieceOf(string id)
    {
        Group g = Find(id);
        if (g == null) return null;
        if (g.holder != null) return g.holder;
        return g.pieces.Count > 0 ? g.pieces[0].t : null;
    }

    /// <summary>Where a group stands (its box in the world), measured while it stood; false for a group with nothing drawn.</summary>
    public bool BoxOf(string id, out Bounds box)
    {
        Group g = Find(id);
        box = g != null ? g.box : default;
        if (g == null) return false;
        if (Stands(g) && Measure(g, out Bounds live)) { g.box = live; g.boxKnown = true; box = live; }
        return g.boxKnown;
    }

    /// <summary>
    /// The shop front is as the stars shown say: every group of a star that is shown stands, and no other does; and every piece
    /// was found. On the cart there is no stage and the front is the shut shop's: true. <paramref name="words"/> says it plainly.
    /// </summary>
    public static bool FrontAsItsStarsSay(out string words)
    {
        CafeStage stage = Instance;
        if (stage == null)
        {
            words = Spine.OnCart ? "no stage on the cart: the front is the shut shop's" : "there is no stage";
            return Spine.OnCart;
        }
        var wrong = new List<string>();
        foreach (Group g in stage.groups)
        {
            if (g.pieces.Count == 0) continue;
            bool should = g.star <= stage.StarsShown, does = Stands(g);
            if (should != does && !(stage.Arriving && g.star == stage.arrivingStar)) wrong.Add(g.id + (does ? " stands too soon" : " is away"));
        }
        foreach (string problem in stage.problems) wrong.Add(problem);
        words = wrong.Count == 0 ? $"{stage.StarsShown} star(s)' things stand, the rest are away" : string.Join("; ", wrong);
        return wrong.Count == 0;
    }

    /// <summary>The stage in a few lines (the log, the labs' reports).</summary>
    public string Describe()
    {
        var sb = new StringBuilder();
        sb.Append($"{StarsShown} star(s)' things stand ({StarsEarned()} earned, {Arrived} arrived by the save)");
        if (Waiting > 0) sb.Append($"; star {Waiting}'s wait for their morning");
        if (Arriving) sb.Append($"; star {arrivingStar}'s are arriving");
        sb.Append(". ");
        foreach (Group g in groups)
            sb.Append($"{g.id} ({(g.star == 0 ? "the keys" : "star " + g.star)}, {g.pieces.Count} piece(s), {(Stands(g) ? "stands" : "away")}); ");
        if (problems.Count > 0) sb.Append("PROBLEMS: " + string.Join("; ", problems) + ".");
        return sb.ToString();
    }

    // ------------------------------------------------------------------ made, and unmade

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        GameObject root = GameObject.Find(ShutShop.CafeRoot);
        cafe = root != null ? root.transform : null;
        if (cafe == null) problems.Add($"the café's root \"{ShutShop.CafeRoot}\" was not found: nothing is shown, hidden or made");
        else Build();

        // The save alone decides. A save from before the stage has never said how many arrived: it starts equal to its stars
        // (nothing replays). In memory only: the game's own checkpoints write it.
        int stars = StarsEarned();
        if (!ArrivedKnown) SetArrived(stars);
        Apply(Mathf.Min(Arrived, stars), true);
        StarPrizes.DeliveryBusy = stars > Arrived;
        Waiting = stars > Arrived ? Arrived + 1 : 0;
        Debug.Log("[Stage] " + Describe());   // (its own tag: a lab ignores lines that begin with the lab's)
    }

    void OnDestroy()
    {
        if (starMesh != null) Destroy(starMesh);
        if (socketsMesh != null) Destroy(socketsMesh);
        if (gold != null) Destroy(gold);
        if (Instance != this) return;
        Instance = null;
        StarPrizes.DeliveryBusy = false;   // "false when no stage exists"
    }

    void Build()
    {
        brass = Lend(BrassFrom, "the brass");
        gold = brass != null ? Gold(brass) : null;
        sage = Lend(SageFrom, "the sage");
        foreach (StageRow row in Rows)
        {
            if (row == null || string.IsNullOrEmpty(row.id)) continue;
            Group g = Find(row.id);
            if (g == null)
            {
                g = new Group { id = row.id, star = Mathf.Clamp(row.star, 0, ReputationRules.MaxStars), brassStar = row.form == Form.RailStar };
                groups.Add(g);
            }
            else if (g.star != row.star) problems.Add($"{row.id} is given two stars in the table ({g.star} and {row.star}): it keeps {g.star}");
            switch (row.how)
            {
                case How.Show: ShowRow(g, row); break;
                case How.Copy: CopyRow(g, row); break;
                case How.Shape: ShapeRow(g, row); break;
            }
        }
        // Where each group stands, measured now, while everything is still on.
        foreach (Group g in groups)
            if (Measure(g, out Bounds box)) { g.box = box; g.boxKnown = true; }
    }

    Material Lend(string path, string what)
    {
        Transform from = cafe.Find(path);
        Renderer r = from != null ? from.GetComponent<Renderer>() : null;
        Material lent = r != null ? r.sharedMaterial : null;
        if (lent == null) problems.Add($"{what} could not be borrowed: no renderer with a material at \"{path}\"");
        return lent;
    }

    // The source of a row, and of it the children whose names begin as asked (or itself).
    List<Transform> Sources(StageRow row)
    {
        var found = new List<Transform>();
        Transform source = cafe.Find(row.source);
        if (source == null)
        {
            problems.Add($"{row.id}: \"{row.source}\" was not found under the café's root");
            return found;
        }
        if (row.parts == null) { found.Add(source); return found; }
        foreach (string begins in row.parts)
        {
            int before = found.Count;
            foreach (Transform child in source)
                if (child != null && child.name.StartsWith(begins, StringComparison.Ordinal) && !found.Contains(child)) found.Add(child);
            if (found.Count == before) problems.Add($"{row.id}: nothing named \"{begins}...\" under \"{row.source}\"");
        }
        return found;
    }

    void ShowRow(Group g, StageRow row)
    {
        foreach (Transform t in Sources(row))
        {
            string path = PathOf(t);
            g.pieces.Add(new Piece { t = t, rest = t.localScale, wasOn = t.gameObject.activeSelf, pops = !InAStaticBatch(t), path = path, under = path + "/" });
        }
    }

    void CopyRow(Group g, StageRow row)
    {
        List<Transform> sources = Sources(row);
        if (sources.Count == 0) return;
        Transform holder = HolderOf(g);
        // Copied under a parent that is off, so no script of a copy ever wakes; then every script comes off it.
        bool was = holder.gameObject.activeSelf;
        holder.gameObject.SetActive(false);
        string prefix = "Star " + g.star + " - ";
        foreach (Transform source in sources)
        {
            if (InAStaticBatch(source))
            {
                // A static piece is drawn from the scene's one baked mesh: a copy of it would be drawn where the original stands.
                problems.Add($"{row.id}: \"{source.name}\" is part of the scene's static batch and cannot be copied");
                continue;
            }
            GameObject copy = Instantiate(source.gameObject, holder);
            MakeHarmless(copy, row.keepColliders);
            foreach (Transform t in copy.GetComponentsInChildren<Transform>(true)) t.name = prefix + t.name;   // nothing that searches by name finds it
            Vector3 size = source.lossyScale;
            if (row.placed) copy.transform.SetPositionAndRotation(row.at, Quaternion.Euler(0f, row.yaw, 0f));
            else copy.transform.SetPositionAndRotation(source.position + row.move, source.rotation);
            copy.transform.localScale = size;   // its parent is at the origin, unturned, at scale one
            copy.SetActive(true);               // (a copy of a piece that is away is made away)
            g.pieces.Add(new Piece { t = copy.transform, rest = size, wasOn = source.gameObject.activeSelf, pops = true });
        }
        holder.gameObject.SetActive(was);
        g.made = true;
    }

    // No script, no light, no sound, nothing that moves by itself; its colliders only where the table says.
    static void MakeHarmless(GameObject copy, bool keepColliders)
    {
        MonoBehaviour[] scripts = copy.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = scripts.Length - 1; i >= 0; i--) if (scripts[i] != null) DestroyImmediate(scripts[i]);
        foreach (Light light in copy.GetComponentsInChildren<Light>(true)) if (light != null) DestroyImmediate(light);
        foreach (AudioSource sound in copy.GetComponentsInChildren<AudioSource>(true)) if (sound != null) DestroyImmediate(sound);
        foreach (Animator animator in copy.GetComponentsInChildren<Animator>(true)) if (animator != null) DestroyImmediate(animator);
        foreach (UnityEngine.AI.NavMeshObstacle carve in copy.GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>(true)) if (carve != null) DestroyImmediate(carve);
        if (!keepColliders)
            foreach (Collider solid in copy.GetComponentsInChildren<Collider>(true)) if (solid != null) DestroyImmediate(solid);
        foreach (Rigidbody body in copy.GetComponentsInChildren<Rigidbody>(true)) if (body != null) DestroyImmediate(body);
    }

    void ShapeRow(Group g, StageRow row)
    {
        Transform made = null;
        switch (row.form)
        {
            case Form.Rail: made = brass != null ? MakeRail(HolderOf(g), row) : null; break;
            case Form.RailStar: made = brass != null ? MakeRailStar(HolderOf(g), row) : null; break;
            case Form.Banner: made = brass != null && sage != null ? MakeBanner(g, HolderOf(g), row) : null; break;
            default: problems.Add($"{row.id}: the table names no shape for it"); return;
        }
        if (made == null)
        {
            problems.Add($"{row.id}: not made (its material could not be borrowed)");
            return;
        }
        g.pieces.Add(new Piece { t = made, rest = made.localScale, wasOn = true, pops = true });
        g.made = true;
    }

    Transform HolderOf(Group g)
    {
        if (g.holder != null) return g.holder;
        var holder = new GameObject((g.star == 0 ? "From the keys - " : "Star " + g.star + " - ") + g.id);
        holder.transform.SetParent(transform, false);
        g.holder = holder.transform;
        return g.holder;
    }

    // ---- the shapes ----

    // The rail: a bar along x, a short post under each end, five stems standing on it, a socket on each stem's top. Its own
    // middle is the bar's.
    Transform MakeRail(Transform holder, StageRow row)
    {
        Transform rail = Empty("Rail", holder, row.at, Quaternion.identity);
        Round("Bar", rail, Vector3.zero, Quaternion.Euler(0f, 0f, 90f), RailBar, RailLength, brass);
        float post = Mathf.Max(.02f, row.at.y - RailFoot);
        Round("Post (west)", rail, new Vector3(-RailPostsApart * .5f, -post * .5f, 0f), Quaternion.identity, RailPost, post, brass);
        Round("Post (east)", rail, new Vector3(RailPostsApart * .5f, -post * .5f, 0f), Quaternion.identity, RailPost, post, brass);
        float stem = Mathf.Max(.02f, StemTop - row.at.y);
        for (int i = 0; i < StemsAt.Length; i++)
            Round("Stem " + (i + 1), rail, new Vector3(StemsAt[i], stem * .5f, 0f), Quaternion.identity, Stem, stem, brass);

        // The sockets: where each star's middle will be (the star turns about its stem's top, leaning back; so does its place).
        Quaternion lean = Quaternion.Euler(StarLean, 0f, 0f);
        Vector3 facing = lean * Vector3.back, up = lean * Vector3.up;
        var middles = new Vector3[StemsAt.Length];
        socketBoxes.Clear();
        for (int i = 0; i < StemsAt.Length; i++)
        {
            middles[i] = new Vector3(StemsAt[i], stem, 0f) + up * (StarMiddle - StemTop);
            float half = SocketAcross * .5f, deep = SocketThick * .5f;
            socketBoxes.Add(new Bounds(row.at + middles[i], 2f * new Vector3(half, half * Mathf.Abs(up.y) + deep * Mathf.Abs(facing.y), half * Mathf.Abs(up.z) + deep * Mathf.Abs(facing.z))));
        }
        if (socketsMesh == null) socketsMesh = DiscsMesh(middles, facing, up, SocketAcross, SocketThick);
        var sockets = new GameObject("Sockets", typeof(MeshFilter), typeof(MeshRenderer));
        sockets.GetComponent<MeshFilter>().sharedMesh = socketsMesh;
        Plain(sockets, "Sockets", rail, Vector3.zero, Quaternion.identity, Vector3.one, SocketsInGold && gold != null ? gold : brass);
        return rail;
    }

    /// <summary>
    /// Flat round discs, one at each middle, all facing along <paramref name="facing"/> with <paramref name="up"/> in their
    /// plane: two faces and a rim each, flat shaded, in one mesh.
    /// </summary>
    static Mesh DiscsMesh(Vector3[] middles, Vector3 facing, Vector3 up, float across, float thick)
    {
        const int Sides = 14;
        Vector3 side = Vector3.Cross(up, facing).normalized;
        var corners = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();
        foreach (Vector3 middle in middles)
        {
            Vector3 front = middle + facing * (thick * .5f), back = middle - facing * (thick * .5f);
            for (int k = 0; k < Sides; k++)
            {
                float a0 = k * 2f * Mathf.PI / Sides, a1 = (k + 1) * 2f * Mathf.PI / Sides;
                Vector3 r0 = (side * Mathf.Cos(a0) + up * Mathf.Sin(a0)) * (across * .5f), r1 = (side * Mathf.Cos(a1) + up * Mathf.Sin(a1)) * (across * .5f);
                Triangle(corners, normals, triangles, front, front + r0, front + r1, facing);
                Triangle(corners, normals, triangles, back, back + r0, back + r1, -facing);
                Vector3 outward = (r0 + r1).normalized;
                Triangle(corners, normals, triangles, front + r0, front + r1, back + r1, outward);
                Triangle(corners, normals, triangles, front + r0, back + r1, back + r0, outward);
            }
        }
        var mesh = new Mesh { name = "Sockets (Café stage, while playing)" };
        mesh.SetVertices(corners);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>The rail's empty places (labs): how many, and where each stands in the world.</summary>
    public int SocketCount => socketBoxes.Count;
    public Bounds SocketBox(int index) => index >= 0 && index < socketBoxes.Count ? socketBoxes[index] : default;

    // Where a stem ends and its star stands: just inside the star's lower notch, so the star sits on it.
    static float StemTop => StarMiddle - StarAcross * .5f * StarWaist + .015f;

    // A star on its stem: it turns about the stem's top, leaning back.
    Transform MakeRailStar(Transform holder, StageRow row)
    {
        int slot = Mathf.Clamp(row.slot, 0, StemsAt.Length - 1);
        Transform stand = Empty("Star on stem " + (slot + 1), holder, new Vector3(row.at.x + StemsAt[slot], StemTop, row.at.z), Quaternion.Euler(StarLean, 0f, 0f));
        Star("Brass star", stand, new Vector3(0f, StarMiddle - StemTop, 0f), StarAcross, StarThick);
        return stand;
    }

    // A banner: the pole leans out over the pavement from its foot, a short rod across its tip, the cloth hanging from the rod
    // and facing the street, one brass star through the cloth.
    Transform MakeBanner(Group g, Transform holder, StageRow row)
    {
        Transform banner = Empty("Banner", holder, row.at, Quaternion.identity);
        float rise = PoleRise * Mathf.Deg2Rad;
        Vector3 along = new Vector3(0f, Mathf.Sin(rise), -Mathf.Cos(rise));   // up and out, towards the street (south)
        Vector3 tip = along * PoleLength;
        Round("Pole", banner, tip * .5f, Quaternion.FromToRotation(Vector3.up, along), PoleThick, PoleLength, brass);
        Round("Rod", banner, tip, Quaternion.Euler(0f, 0f, 90f), RodThick, ClothWide + .08f, brass);
        Transform hang = Empty("Cloth (it sways)", banner, row.at + tip, Quaternion.identity);
        Flat("Cloth", hang, new Vector3(0f, -ClothLong * .5f - RodThick * .5f, 0f), new Vector3(ClothWide, ClothLong, ClothThick), sage);
        Star("Brass star", hang, new Vector3(0f, -BannerStarDown - RodThick * .5f, 0f), BannerStar, ClothThick + .03f);
        float lowest = row.at.y + tip.y - ClothLong - RodThick * .5f;
        if (lowest < BannerLowest) problems.Add($"{row.id}: its cloth hangs down to {lowest:0.00} m, lower than {BannerLowest:0.0} m");
        sways.Add(hang);
        swayOf.Add(g);
        return banner;
    }

    static Transform Empty(string name, Transform parent, Vector3 worldAt, Quaternion turn)
    {
        var made = new GameObject(name);
        made.transform.SetParent(parent, false);
        made.transform.SetPositionAndRotation(worldAt, turn);
        return made.transform;
    }

    // A round bar: Unity's cylinder (2 high, 1 across), no collider, no shadow.
    static void Round(string name, Transform parent, Vector3 localAt, Quaternion localTurn, float thick, float length, Material look)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Plain(piece, name, parent, localAt, localTurn, new Vector3(thick, length * .5f, thick), look);
    }

    static void Flat(string name, Transform parent, Vector3 localAt, Vector3 size, Material look)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Plain(piece, name, parent, localAt, Quaternion.identity, size, look);
    }

    void Star(string name, Transform parent, Vector3 localAt, float across, float thick)
    {
        if (starMesh == null) starMesh = StarMesh(StarWaist);
        var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        piece.GetComponent<MeshFilter>().sharedMesh = starMesh;
        Plain(piece, name, parent, localAt, Quaternion.identity, new Vector3(across, across, thick), gold != null ? gold : brass);
    }

    // The stars' gold: the brass's own shader and settings (so it is lit as the brass is and goes dark with the night), a
    // lighter, warmer base colour, less metal and less polish, no base map, and nothing that glows. One for all seven stars.
    static Material Gold(Material brassLent)
    {
        var made = new Material(brassLent) { name = "Star gold (Café stage, while playing)" };
        if (made.HasProperty("_BaseColor")) made.SetColor("_BaseColor", StarGold);
        if (made.HasProperty("_Color")) made.SetColor("_Color", StarGold);
        if (made.HasProperty("_Metallic")) made.SetFloat("_Metallic", StarGoldMetal);
        if (made.HasProperty("_Smoothness")) made.SetFloat("_Smoothness", StarGoldSmooth);
        if (made.HasProperty("_BaseMap")) made.SetTexture("_BaseMap", null);
        if (made.HasProperty("_MainTex")) made.SetTexture("_MainTex", null);
        made.DisableKeyword("_EMISSION");
        if (made.HasProperty("_EmissionColor")) made.SetColor("_EmissionColor", Color.black);
        made.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        return made;
    }

    /// <summary>The seven stars' one material (labs; null when the brass could not be borrowed).</summary>
    public Material StarsGold => gold;

    // No collider (nothing to click, nothing that stops anyone), no shadow, a material the scene already wears.
    static void Plain(GameObject piece, string name, Transform parent, Vector3 localAt, Quaternion localTurn, Vector3 size, Material look)
    {
        piece.name = name;
        Collider solid = piece.GetComponent<Collider>();
        if (solid != null) DestroyImmediate(solid);
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = localAt;
        piece.transform.localRotation = localTurn;
        piece.transform.localScale = size;
        MeshRenderer r = piece.GetComponent<MeshRenderer>();
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.sharedMaterial = look;
    }

    /// <summary>
    /// A five-pointed star, one across and one thick, a point up, facing -z and +z: ten outer points, two faces, a rim. Flat
    /// shaded (every triangle its own corners), as the scene's low-poly pieces are. Drawn, never a letter.
    /// </summary>
    static Mesh StarMesh(float waist)
    {
        const int Points = 5;
        var rim = new Vector2[Points * 2];
        for (int i = 0; i < rim.Length; i++)
        {
            float a = (90f - i * 180f / Points) * Mathf.Deg2Rad;   // from the top point, round by the east
            float r = (i % 2 == 0 ? 1f : Mathf.Clamp(waist, .2f, .9f)) * .5f;
            rim[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }
        var corners = new List<Vector3>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();
        Vector3 front = new Vector3(0f, 0f, -.5f), back = new Vector3(0f, 0f, .5f);
        for (int i = 0; i < rim.Length; i++)
        {
            Vector2 a = rim[i], b = rim[(i + 1) % rim.Length];
            Vector3 af = new Vector3(a.x, a.y, front.z), bf = new Vector3(b.x, b.y, front.z);
            Vector3 ab = new Vector3(a.x, a.y, back.z), bb = new Vector3(b.x, b.y, back.z);
            Triangle(corners, normals, triangles, front, af, bf, Vector3.back);
            Triangle(corners, normals, triangles, back, ab, bb, Vector3.forward);
            // The rim's outward side: square to the edge, away from the middle (the middle is inside every edge of a star).
            Vector2 edge = b - a, mid = (a + b) * .5f;
            Vector2 n = new Vector2(edge.y, -edge.x).normalized;
            if (Vector2.Dot(n, mid) < 0f) n = -n;
            Vector3 outward = new Vector3(n.x, n.y, 0f);
            Triangle(corners, normals, triangles, af, bf, bb, outward);
            Triangle(corners, normals, triangles, af, bb, ab, outward);
        }
        var mesh = new Mesh { name = "Brass star (Café stage, while playing)" };
        mesh.SetVertices(corners);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // One flat triangle facing along `facing` (Unity draws a triangle from the side its corners run clockwise: there the
    // cross of its first two edges points at the eye).
    static void Triangle(List<Vector3> corners, List<Vector3> normals, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 facing)
    {
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f) { Vector3 swap = b; b = c; c = swap; }
        int first = corners.Count;
        corners.Add(a); corners.Add(b); corners.Add(c);
        normals.Add(facing); normals.Add(facing); normals.Add(facing);
        triangles.Add(first); triangles.Add(first + 1); triangles.Add(first + 2);
    }

    // ------------------------------------------------------------------ standing and away

    /// <summary>
    /// The things of stars 1 to <paramref name="stars"/> stand (and the rail), the rest are away. <paramref name="atOnce"/>:
    /// with no show (a loaded save, a lab's look). Otherwise the stars not yet shown arrive now, one after another.
    /// An arrival that was playing is ended first.
    /// </summary>
    public void Apply(int stars, bool atOnce)
    {
        stars = Mathf.Clamp(stars, 0, ReputationRules.MaxStars);
        EndArrivalNow();
        if (!atOnce && stars > StarsShown)
        {
            Apply(StarsShown, true);
            showUpTo = stars;
            // (A star with nothing to bring in counts as shown at once: Begin says so, and the next one is tried.)
            while (StarsShown < stars && !Begin(StarsShown + 1, false)) { }
            if (!Arriving) showUpTo = 0;
            return;
        }
        showUpTo = 0;
        foreach (Group g in groups) Stand(g, g.star <= stars);
        StarsShown = stars;
        AfterAChange();
    }

    int showUpTo;   // Apply with the show: arrivals go on up to this star

    /// <summary>The show for one star's things, now (the morning calls its own; a lab may). False when it has nothing to bring
    /// in (not a star, already standing, nothing found) or another arrival is playing.</summary>
    public bool Arrive(int star) => Begin(star, false);

    static void Stand(Group g, bool on)
    {
        foreach (Piece p in g.pieces)
        {
            if (p.t == null) continue;
            p.begun = false;
            p.t.localScale = p.rest;
            bool want = on && p.wasOn;
            if (p.t.gameObject.activeSelf != want) p.t.gameObject.SetActive(want);
        }
        g.popAt = -1f;
    }

    static bool Stands(Group g)
    {
        if (g == null || g.pieces.Count == 0) return false;
        bool any = false;
        foreach (Piece p in g.pieces)
        {
            if (p.t == null || !p.wasOn) continue;
            if (!p.t.gameObject.activeSelf) return false;
            any = true;
        }
        return any;
    }

    Group Find(string id)
    {
        foreach (Group g in groups) if (g.id == id) return g;
        return null;
    }

    // What remembers the room looks again (CafeLayout.AfterArranging's three calls): the cut-away walls' short list of what
    // hangs near them, and the physics' picture of where things are.
    void AfterAChange()
    {
        CutawayWall.ForgetCandidates();
        CutawayWall.PrepareCandidates();
        Physics.SyncTransforms();
        if (NightWalk.Instance != null && NightWalk.Instance.Active) SolidsOfWhatIsAway();
    }

    static bool Measure(Group g, out Bounds box)
    {
        box = default;
        bool any = false;
        foreach (Piece p in g.pieces)
        {
            if (p.t == null) continue;
            foreach (Renderer r in p.t.GetComponentsInChildren<Renderer>(false))
            {
                if (r == null || !r.enabled) continue;
                if (!any) { box = r.bounds; any = true; } else box.Encapsulate(r.bounds);
            }
        }
        return any;
    }

    static bool InAStaticBatch(Transform t)
    {
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) if (r != null && r.isPartOfStaticBatch) return true;
        return false;
    }

    static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (Transform x = t; x != null; x = x.parent) parts.Add(x.name);
        parts.Reverse();
        return string.Join("/", parts);
    }

    // ------------------------------------------------------------------ every frame: the morning, the arrival, the sway, the night

    static int StarsEarned()
    {
        ReputationLedger rep = SaveManager.Instance != null ? SaveManager.Instance.Reputation : null;
        return rep != null ? Mathf.Clamp(rep.StarsEarned, 0, ReputationRules.MaxStars) : 0;
    }

    static void SetArrived(int stars)
    {
        int want = Mathf.Clamp(stars, 0, ReputationRules.MaxStars) + 1;
        Quests.Add(CountArrived, want - Quests.Counter(CountArrived));
    }

    void Update()
    {
        float now = Time.realtimeSinceStartup;
        int stars = StarsEarned(), arrived = Arrived;
        if (stars > arrived)
        {
            // A star has been counted whose things have not arrived: they wait for the morning.
            Waiting = arrived + 1;
            StarPrizes.DeliveryBusy = true;
            if (!Arriving)
            {
                // (A frame counts for a tenth of a second at most: a hitch as the scene comes in is not a clear morning.)
                clearFor = MorningIsClear() ? clearFor + Mathf.Min(Time.unscaledDeltaTime, .1f) : 0f;
                if (clearFor >= ArriveAfter)
                {
                    clearFor = ArriveAfter - GroupGap;   // a second star counted the same evening follows the first closely
                    if (StarsShown < arrived) Apply(arrived, true);   // (a lab left the front barer than the save)
                    Begin(Waiting, true);
                }
            }
        }
        else
        {
            Waiting = 0;
            clearFor = 0f;
            StarPrizes.DeliveryBusy = Arriving;
        }
        if (Arriving) TickArrival(now);
        Sway();
        Night();
    }

    // The day is open, its opening shot is over, the HUD is back, and nothing else has the screen.
    static bool MorningIsClear()
    {
        DayClock clock = DayClock.Instance;
        if (clock == null || !clock.IsOpen || clock.DayOver || Time.timeScale <= 0f) return false;
        // (The opening's shots, and its title card after them: the card holds in the middle of the screen for up to 6 s once the
        // controls are back. The HUD's own star landing waits on the same thing: HudCorners.UpdateStars.)
        if (TitleScreen.Up || DayIntro.HasTheScreen || RecapUI.Showing || PausePhone.Paused) return false;
        if (NightWalk.Instance != null && NightWalk.Instance.Active) return false;
        if (NightCycle.Instance != null && NightCycle.Instance.Running) return false;
        HudCorners hud = HudCorners.Instance;
        return hud == null || hud.Showing;
    }

    bool Begin(int star, bool own)
    {
        if (star < 1 || star > ReputationRules.MaxStars || Arriving) return false;
        toCome.Clear();
        popping.Clear();
        foreach (Group g in groups)
            if (g.star == star && g.pieces.Count > 0 && !Stands(g)) toCome.Add(g);
        if (toCome.Count == 0)
        {
            // Nothing to bring in (it stands already, or none of it was found): the star counts as arrived all the same.
            StarsShown = Mathf.Max(StarsShown, star);
            if (own) SetArrived(star);
            return false;
        }
        foreach (Group g in toCome) Stand(g, false);
        arrivingStar = star;
        ownDelivery = own;
        groupsDone = false;
        GroupsBegun = 0;
        arrivalBegan = eyesSince = Time.realtimeSinceStartup;
        lastGroupAt = othersDoneAt = -1f;
        filming = starReleased = heldForClear = false;
        return true;
    }

    // ------------------------------------------------------------------ the morning's film (DayIntro: front.delivery, street.front)
    //
    // 30 Nov 2026. From the roof the arrival was two things appearing at the bottom of the frame; in first person, behind the
    // till, it was nothing at all. The morning's film is the one camera that is the same in both views, so on a Full morning
    // with a star's things waiting the film shows them: its slot 2 is the whole shop front from across the street
    // (front.delivery), during which the star's groups come in at the arrival's own pace, and its last shot is the name over the
    // door (street.front), where the brass star lands on the rail at the sign beat. The film is his eyes: no wait for a clear
    // morning, no EyesOn. It is THE SAME ARRIVAL (Begin, TickArrival, the same pops, the same swish, the counter written when
    // it ends): the film only says when it begins and when the star may land. Whatever the film did not get to (a skip, a shot
    // dropped at its cut, an error) goes back to the rules of every other morning: it waits for the title card to go, then for
    // ArriveAfter of clear morning, then for his eyes. Nothing is lost and nothing plays twice: a group that stands is never
    // begun again. Short, Off, or a lab without the intro never come here at all.

    /// <summary>The star whose things the morning's film may show arriving now (0: none waits, the switch is off, an arrival is
    /// already playing, or there is no stage).</summary>
    public static int StarForTheFilm
    {
        get
        {
            CafeStage stage = Instance;
            if (stage == null || !FilmNow || stage.Arriving) return 0;
            int arrived = Arrived;
            return StarsEarned() > arrived ? arrived + 1 : 0;
        }
    }

    /// <summary>How long a star's groups other than its brass star take to come in at the arrival's own pace, from the first
    /// group's beginning to the last piece standing at its scale (seconds; 0: it brings no such group, or there is no stage).</summary>
    public static float FilmNeeds(int star)
    {
        CafeStage stage = Instance;
        if (stage == null) return 0f;
        float needs = 0f;
        int n = 0;
        foreach (Group g in stage.groups)
        {
            if (g.star != star || g.brassStar || g.pieces.Count == 0 || Stands(g)) continue;
            int last = 0;
            for (int k = 0; k < g.pieces.Count; k++) if (g.pieces[k].t != null && g.pieces[k].wasOn) last = k;
            needs = Mathf.Max(needs, n * GroupGap + last * PieceGap + PopSeconds);
            n++;
        }
        return needs;
    }

    /// <summary>The film begins this star's arrival now (front.delivery, a beat into the shot). False when it is not the star
    /// that waits, or it has nothing to bring in (then it counts as arrived at once, as on any morning).</summary>
    public static bool FilmBegins(int star)
    {
        CafeStage stage = Instance;
        if (stage == null || star <= 0 || star != StarForTheFilm) return false;
        if (stage.StarsShown < Arrived) stage.Apply(Arrived, true);   // (a lab left the front barer than the save)
        if (!stage.Begin(star, true)) return false;
        stage.filming = true;
        StarPrizes.DeliveryBusy = true;
        return true;
    }

    /// <summary>The film is at its sign beat (street.front begins): the brass star may land on the rail. Its knock is the shot's
    /// own (intro.sign), so the stage plays none. False when the film does not have this star's arrival (then the star arrives
    /// after the title card, as on any other morning).</summary>
    public static bool FilmStarLands(int star)
    {
        CafeStage stage = Instance;
        if (stage == null || !stage.filming || stage.arrivingStar != star) return false;
        stage.starReleased = true;
        return true;
    }

    /// <summary>The film is over, however it ended (its pull-out, a skip, an error). Whatever of the arrival has not begun goes
    /// back to the rules of every other morning. Safe to call at any time, any number of times.</summary>
    public static void FilmEnds()
    {
        CafeStage stage = Instance;
        if (stage == null || !stage.filming) return;
        stage.filming = false;
        if (!stage.Arriving || stage.toCome.Count == 0) return;
        stage.heldForClear = true;
        stage.clearFor = 0f;
    }

    /// <summary>The morning's film has the arrival that is playing (labs).</summary>
    public bool OnFilmNow => filming && Arriving;

    void TickArrival(float now)
    {
        // 0. The film ended before everything had begun: what is left waits for the title card to go and ArriveAfter of clear
        // morning, as an arrival does on any other morning, and then for his eyes.
        if (heldForClear)
        {
            clearFor = MorningIsClear() ? clearFor + Mathf.Min(Time.unscaledDeltaTime, .1f) : 0f;
            if (clearFor >= ArriveAfter) { heldForClear = false; eyesSince = now; }
        }

        // 1. The next group to come in. From the roof, in the table's order; in first person, whichever he is looking at; on
        // the morning's film, in the table's order (the film is his eyes).
        if (!heldForClear && toCome.Count > 0 && (lastGroupAt < 0f || now - lastGroupAt >= GroupGap))
        {
            Group next = null;
            bool othersLeft = false;
            foreach (Group g in toCome)
            {
                if (g.brassStar) continue;
                othersLeft = true;
                if (Ready(g, now)) { next = g; break; }
            }
            if (next == null && !othersLeft && popping.Count == 0)
            {
                // Only the brass star is left: last, a beat after the others have settled. On film it lands when the film says
                // (the sign beat of street.front), with no beat of its own: the cut is the beat.
                if (!groupsDone) { groupsDone = true; othersDoneAt = GroupsBegun > 0 ? now : now - StarGap; }
                if (filming ? starReleased : now - othersDoneAt >= StarGap)
                    foreach (Group g in toCome)
                        if (g.brassStar && Ready(g, now)) { next = g; break; }
            }
            if (next != null)
            {
                toCome.Remove(next);
                next.popAt = now;
                lastGroupAt = now;
                GroupsBegun++;
                popping.Add(next);
                // Flat, as the dust sheet's is: the roof camera is 34 m up, too far for a soft sound placed on the pavement.
                // (On film the brass star's knock is the shot's own sign beat: the same cue, played once, by the film.)
                if (!(filming && next.brassStar)) Sfx.Play2D(next.brassStar ? StarSound : GroupSound);
            }
        }

        // 2. The pop: each piece on at its turn, from a twentieth of its size past it by a tenth and back, exactly.
        for (int i = popping.Count - 1; i >= 0; i--)
        {
            Group g = popping[i];
            bool done = true;
            for (int k = 0; k < g.pieces.Count; k++)
            {
                Piece p = g.pieces[k];
                if (p.t == null || !p.wasOn) continue;
                float t = (now - g.popAt - k * PieceGap) / PopSeconds;
                if (t < 0f) { done = false; continue; }
                if (!p.begun)
                {
                    p.begun = true;
                    if (p.pops) p.t.localScale = p.rest * PopFrom;
                    p.t.gameObject.SetActive(true);
                }
                if (t < 1f)
                {
                    done = false;
                    if (p.pops) p.t.localScale = p.rest * Mathf.Max(PopFrom, Pop(t));
                }
                else p.t.localScale = p.rest;
            }
            if (!done) continue;
            Stand(g, true);
            popping.RemoveAt(i);
        }

        // 3. The end.
        if (toCome.Count > 0 || popping.Count > 0) return;
        int star = arrivingStar;
        bool filmed = filming;
        arrivingStar = 0;
        filming = starReleased = heldForClear = false;
        StarsShown = Mathf.Max(StarsShown, star);
        if (ownDelivery) SetArrived(star);
        ownDelivery = false;
        if (filmed) ArrivalsOnFilm++;
        LastArrivalSeconds = now - arrivalBegan;
        ArrivalsPlayed++;
        AfterAChange();
        Debug.Log($"[Stage] Star {star}'s things have arrived ({LastArrivalSeconds:0.0} s{(filmed ? ", on the morning's film" : "")}): " + string.Join(", ", IdsOf(star)) + ".");
        while (showUpTo > StarsShown && !Begin(StarsShown + 1, false)) { }
        if (!Arriving) showUpTo = 0;
    }

    List<string> IdsOf(int star)
    {
        var ids = new List<string>();
        foreach (Group g in groups) if (g.star == star) ids.Add(g.id);
        return ids;
    }

    // An arrival cut short: whatever was coming in stands as its star says, at once.
    void EndArrivalNow()
    {
        if (!Arriving) return;
        foreach (Group g in popping) Stand(g, true);
        popping.Clear();
        toCome.Clear();
        arrivingStar = 0;
        ownDelivery = false;
        filming = starReleased = heldForClear = false;
        showUpTo = 0;
    }

    // 0 to 1, a small overshoot on the way (about a tenth past, then back).
    static float Pop(float t)
    {
        const float Over = 1.70158f;
        float u = Mathf.Clamp01(t) - 1f;
        return 1f + (Over + 1f) * u * u * u + Over * u * u;
    }

    // A group may come in: from the roof always; in first person when his eyes are on it, or when it has waited long enough.
    bool Ready(Group g, float now)
    {
        if (filming) return true;   // the morning's film is his eyes
        if (view == null) view = FindAnyObjectByType<CafeViewMode>();
        if (view == null || view.OverheadShown) return true;
        if (now - eyesSince >= EyesWaitMost) return true;
        if (eye == null) eye = Camera.main;
        if (eye == null || !g.boxKnown) return true;
        return EyesOn(g, out _);
    }

    /// <summary>
    /// First person: his eyes are on this group now. Its middle is in front of the camera and inside the screen, AND nothing
    /// solid stands between his eye and it: a clear line to its top and to its middle (<paramref name="why"/> says what is in
    /// the way). From inside the room the pavement's things are behind the front wall's solid lower panel, and the rail and the
    /// banners are above the ceiling: none of them is seen from in there, so they wait (EyesWaitMost) for him to step out of the
    /// door. Labs read it; the arrival asks it each frame while a group waits.
    /// </summary>
    public bool EyesOn(string id, out string why)
    {
        Group g = Find(id);
        if (g == null || !g.boxKnown) { why = "no such group, or nothing of it is drawn"; return false; }
        if (eye == null) eye = Camera.main;
        if (eye == null) { why = "no camera"; return false; }
        return EyesOn(g, out why);
    }

    bool EyesOn(Group g, out string why)
    {
        Vector3 from = eye.transform.position, middle = g.box.center;
        Vector3 v = eye.WorldToViewportPoint(middle);
        if (!(v.z > .3f && v.x > EyeMargin && v.x < 1f - EyeMargin && v.y > EyeMargin && v.y < 1f - EyeMargin))
        {
            why = v.z > .3f ? "its middle is off the screen" : "it is behind him";
            return false;
        }
        bool inside = from.y < Ceiling && CafeDaylight.CafeInside.Contains(new Vector2(from.x, from.z));
        if (inside && middle.y > Ceiling)
        {
            // (The room's ceiling is drawn from inside only and has no collider for a ray to find: said here.)
            why = "it stands above the room's ceiling";
            return false;
        }
        Vector3 top = new Vector3(middle.x, g.box.max.y - .03f, middle.z);
        return ClearLine(from, top, g, out why) && ClearLine(from, middle, g, out why);
    }

    static readonly RaycastHit[] inTheWay = new RaycastHit[32];

    // Nothing solid between the eye and a point of a group. What the front of this café is to a ray (read from the scene,
    // 29 Nov 2026): its glass and frames (the joinery model) have NO collider at all; in their place stand "Window collision
    // boundaries", boxes the full height of the wall that draw nothing (they keep Ace off the glass; three more of them fence
    // the pavement by day), and under the glass "Front left sill" and "Front right sill" ("Left window sill" on the west side),
    // boxes 0.76 m high whose own renderers are off because the joinery draws the panel. So: a collider that draws nothing is
    // air (the glass, the day's fence, the open door's leaves), EXCEPT one named "...sill", which is the wall's solid lower
    // panel; a collider that draws something is solid; Ace's own and the group's own never count.
    bool ClearLine(Vector3 from, Vector3 to, Group g, out string why)
    {
        why = "";
        Vector3 way = to - from;
        float length = way.magnitude;
        if (length < .05f) return true;
        int hits = Physics.RaycastNonAlloc(from, way / length, inTheWay, length - .03f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits; i++)
        {
            Collider c = inTheWay[i].collider;
            if (c == null) continue;
            Transform t = c.transform;
            if (view != null && t.IsChildOf(view.transform)) continue;
            if (OwnOf(g, t)) continue;
            bool sill = c.name.EndsWith("sill", StringComparison.OrdinalIgnoreCase);
            if (!sill && !Draws(c)) continue;
            why = "\"" + c.name + "\" is in the way";
            return false;
        }
        return true;
    }

    static bool OwnOf(Group g, Transform t)
    {
        if (g.holder != null && t.IsChildOf(g.holder)) return true;
        foreach (Piece p in g.pieces) if (p.t != null && t.IsChildOf(p.t)) return true;
        return false;
    }

    // Something of the collider's own object, or under it, is drawn (the day intro lab's rule: an invisible box hides nothing).
    static bool Draws(Collider c)
    {
        foreach (Renderer r in c.GetComponentsInChildren<Renderer>(false)) if (r != null && r.enabled) return true;
        return false;
    }

    // The banners' cloth, a few degrees to and fro on the world's own clock (it stands still when the game does).
    void Sway()
    {
        for (int i = 0; i < sways.Count; i++)
        {
            if (sways[i] == null || !sways[i].gameObject.activeInHierarchy || popping.Contains(swayOf[i])) continue;
            sways[i].localRotation = Quaternion.Euler(SwayDegrees * Mathf.Sin(Time.time * SwaySpeed + i * 1.7f), 0f, 0f);
        }
    }

    // By night a piece that is away is not solid either: the night walk's solids for it (made from the list baked in Edit
    // Mode, each named by its piece's scene path) are switched off as the night begins.
    void Night()
    {
        bool night = NightWalk.Instance != null && NightWalk.Instance.Active;
        if (night == wasNight) return;
        wasNight = night;
        if (night) SolidsOfWhatIsAway();
        else NightSolidsOff = 0;
    }

    void SolidsOfWhatIsAway()
    {
        NightSolidsOff = 0;
        GameObject solids = GameObject.Find("Solid by night (while the night runs)");
        if (solids == null) return;
        foreach (Transform solid in solids.transform)
        {
            if (solid == null) continue;
            Group of = null;
            foreach (Group g in groups)
            {
                if (g.made) continue;
                foreach (Piece p in g.pieces)
                    if (p.path.Length > 0 && (solid.name == p.path || solid.name.StartsWith(p.under, StringComparison.Ordinal))) { of = g; break; }
                if (of != null) break;
            }
            if (of == null) continue;   // not a piece of the stage's: the night's own business
            bool away = of.star > StarsShown;
            if (solid.gameObject.activeSelf == away) solid.gameObject.SetActive(!away);
            if (away) NightSolidsOff++;
        }
    }
}
