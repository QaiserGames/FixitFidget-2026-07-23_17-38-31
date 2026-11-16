using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// GRACE'S HOUSE, INSIDE (the break-ins, chunk A: claude/break-ins-spec.md sections 4 and 8)
//
// Her ground floor and her bedroom, built inside the saffron house's shell by
// Fixit Fidget > Night > Break-ins 1 - Build Grace's house inside (GraceHouseSteps).
// This component runs them:
//
//   * at night her lamps are hers: with Grace at home (GraceAtHome, chunk C, 6 Oct) she switches them one by one as her
//     night goes; without her (no GraceAtHome) they are all on all night, as before;
//   * with the break-ins switched on (NightWalk.breakIns: on in the real game since 30 Sept;
//     a lab can switch it off), her front door is Ace's way in: on the stoop the prompt reads
//     "Let yourself in" (GraceDoorZone, a place made here while the night runs), E opens the
//     door, and it minds Ace's capsule from there (open while Ace is in the doorway or just
//     inside, shut behind Ace on the pavement). Until 30 Sept it opened by itself as Ace
//     stepped up, with nothing on screen to say so. Walking in turns the camera to look in
//     from the street, like a doll's house with its front open: the house's outer shell steps
//     aside (it still casts its shadow), the walls toward the camera fade to a ghost above sill
//     height as the café's do (30 Sept: a fade, not a slide; SeeThroughMaterials), and the floor
//     above Ace is hidden. The player can still orbit and zoom. Walking out puts it all back;
//   * on her stairs, Ace keeps to the flight going down (a capsule walking down a 40°
//     flight would otherwise leave it at the top and land at the bottom);
//   * her furniture fades as her walls do while it stands between the camera and Ace (playtest 3 session 5, 9 Oct
//     2026: Ace crouches behind her breakfast bar or the boxes upstairs to hide from her, and the player must still see
//     Ace there). The pieces are listed by Fixit Fidget > Night > Break-ins 8 (GraceCoverSteps);
//   * her door says why (playtest 1 Nov 2026, DoorWords): walking up to it while she's up, "Her lights are still on." (the
//     door still opens: going in while she's up is the risky way, by design); with something in Ace's hand, where it
//     isn't offered (playtest 4's rule, kept by his answer a8), "Hands full: the cups go to the man first." (the thing's
//     own words: LodgerStory.Door). Said as a night note, once a visit, when Ace has been at the door a moment (on her stoop,
//     not walking away) or presses E there.
//
//   * her good cups are put away at night (Round 4, 7 Nov 2026; his n7 on Night 2: "I was able to do it, but it just felt very
//     easy... The cups were right there"; his n7 pick a: "the thing is not in plain sight; the notebook's clue says where"):
//     from nightfall the sleeve Ace takes (the cups' NightTrophy, Night 2 1's) is in her kitchen cupboard, top shelf, behind
//     the third door from the stairs, out of sight from every view, and the box it lay on is put away with it (PutTheGoodCupsAway;
//     back on the worktop at dawn). Her neighbour knows where (NotebookEntries' gossip: "Kitchen cupboard, top shelf."). The
//     take is unchanged: E within reach of the cupboard's door, the glint on it (NightTrophy: only within about 2 m), never
//     through a wall; there is no verb to open a cupboard, and none is needed: the prompt is at its door.
//
// First person (V) shows the house as it is. By day nothing here runs but the rooms
// themselves, seen through her window and her open door.
//
// The rooms are built in "plan" metres (claude/break-ins-spec.md section 4): X along
// West Street from the south wall (north is +X), Y from the back wall toward the street,
// z up from the ground floor. This object sits at the inside corner of the back and
// south walls, on the ground floor, so its own space is (-X, z, Y).
//
// HER NEW HOUSE, A SET OF ITS OWN (16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md). His note of 15 Nov: "it
// should be wider or bigger, because its very constricted when i go inside the house". Her new house (8 x 14 m a floor, two
// floors: GraceHomePlan) doesn't fit behind her street front, a row house, so it stands off the street at (640, 0, -640), turned
// as her street front is, and this component runs it with Cell on (Fixit Fidget > Night > Grace's new house 3 builds its prefab,
// 5 puts it in the scene; the old rooms are switched off under her street front, never deleted). The plan's metres are the same as ever (x = X along the street from
// the south wall, y = Y from the back wall toward the street, z up: World), so the house's own space is still (-x, z, y).
//   * Her street door works as before (E on her stoop lets Ace in); once Ace walks through it, the night's blink
//     (NightCycle.Through) puts him just inside her front door in the house, and the camera cuts to the house view there
//     (CafeViewMode.WarpToAce). Her front door from inside opens as Ace comes up to it (anyone's way out); walking into it, the
//     blink puts him back on her stoop. A stop across its far side keeps him in the house if the blink can't run.
//   * The street frame (Street): the same plan's metres laid out from her street door (her front door's middle on the street
//     wall is her street door's threshold), for what happens outside: her stoop, her window's look at the pavement, her way home
//     on Thursdays, the noises at her door (StreetToCell, CellToStreet: a shift, the two are turned the same).
//   * Her lamps (GraceHomeLamp: SetLamp, LampOn, RoomLit) and her doors with leaves (GraceHomeDoor: Door) are found by the plan's
//     names; RoomAt names the plan's room at a point.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class GraceHouse : MonoBehaviour
{
    [Serializable]
    public sealed class Wall
    {
        public string name = "";
        [Tooltip("0: the ground floor, 1: the first floor.")]
        public int storey;
        [Tooltip("The wall up to the cut: always drawn.")]
        public Renderer lower;
        [Tooltip("The wall above the cut: what fades to a ghost. Null when the whole wall is below the cut.")]
        public Transform upper;
        [Tooltip("An outside wall: it comes down whenever the camera is outside it.")]
        public bool perimeter;
        [Tooltip("Toward the outside (perimeter walls), in this object's space.")]
        public Vector3 outward;
        [Tooltip("Things hung on it above the cut: they fade with it.")]
        public Renderer[] hanging = Array.Empty<Renderer>();

        [NonSerialized] public float progress, clearFor, keep = 1f;
        [NonSerialized] public bool down, measured, worn;
        [NonSerialized] public Renderer upperRenderer;
        [NonSerialized] public Bounds full;              // the whole wall as built, in the world
        [NonSerialized] public float cutY;               // world height of the cut: solid below, the ghost above
    }

    /// <summary>A piece of her furniture, and what stands on it (the kettle on the counter, the quilt on her bed): they fade
    /// together, to the same ghost as her walls, their foot left solid.</summary>
    [Serializable]
    public sealed class Piece
    {
        public string name = "";
        [Tooltip("0: the ground floor, 1: the first floor.")]
        public int storey;
        [Tooltip("The piece and what stands on it.")]
        public Renderer[] parts = Array.Empty<Renderer>();

        [NonSerialized] public float progress, clearFor, keep = 1f;
        [NonSerialized] public bool down, measured, worn;
        [NonSerialized] public Bounds full;              // the piece and what stands on it, in the world
        [NonSerialized] public float floorY;             // world height of its foot
    }

    [Header("Built by Fixit Fidget > Night > Break-ins 1")]
    public Transform house;
    public StreetDoor door;
    public Transform groundFloor, firstFloor;
    [Tooltip("Ceilings: hidden in the overhead view while Ace is inside, drawn in first person.")]
    public Renderer[] ceilings = Array.Empty<Renderer>();
    public Wall[] walls = Array.Empty<Wall>();
    [Tooltip("Her lamps: on at night (switched one by one by GraceAtHome when she's at home).")]
    public Light[] nightLights = Array.Empty<Light>();
    [Tooltip("The first floor, above the ground floor (metres).")]
    public float firstFloorAt = 2.4f;
    [Tooltip("The house inside its walls, in this object's space (x -5.42..0, z 0..4.02).")]
    public Vector2 insideX = new Vector2(-5.42f, 0f), insideZ = new Vector2(0f, 4.02f);
    [Tooltip("Her stairs, in this object's space: where Ace is kept to the flight going down.")]
    public Vector2 stairsX = new Vector2(-2.62f, .02f), stairsZ = new Vector2(-.02f, 2.95f);
    [Tooltip("Her furniture that fades while it stands between the camera and Ace (Fixit Fidget > Night > Break-ins 8).")]
    public Piece[] furniture = Array.Empty<Piece>();

    [Header("Looking in (the camera turns to this while Ace is inside)")]
    [Range(0f, 360f)] public float houseYaw = 258f;
    [Range(38f, 68f)] public float housePitch = 52f;
    [Range(8f, 22f)] public float houseDistance = 13f;
    [Tooltip("Seconds a wall takes to fade to its ghost, or back.")]
    [Range(.05f, 1f)] public float slideSeconds = .35f;
    [Tooltip("Seconds a wall waits, clearly out of the way, before it comes back.")]
    [Range(0f, 2f)] public float riseDelay = .5f;
    [Tooltip("How much of a wall above the cut is still drawn while it is out of the way: .2 is one dot in five.")]
    [Range(.05f, .6f)] public float ghost = .2f;
    [Tooltip("Over how many metres above the cut the wall feathers from solid to the ghost.")]
    [Range(.05f, 1.5f)] public float feather = .45f;

    [Header("Her door, for Ace (break-ins only)")]
    [Tooltip("How far to either side of the doorway's middle Ace can be for the door to open (metres).")]
    public float doorReach = .9f;
    [Tooltip("How far inside (Ace's middle, behind the door's plane) the door stays open: the capsule must be clear of the leaf before it shuts.")]
    public float doorInside = .65f;
    [Tooltip("How far out in front of it (on the stoop) Ace can be let in from, and how far the way-in zone reaches.")]
    public float doorOutside = 1.6f;
    [Tooltip("In front of the door's plane by less than this, Ace is in the doorway: the door holds itself open there and just inside (Door Inside). Further out, on the stoop, it opens only once Ace is let in (E).")]
    public float doorwayDepth = .35f;
    [Tooltip("Once let in (E on the stoop), the door stays open this long for Ace to walk through (seconds); walking away off the stoop ends it sooner.")]
    public float letInFor = 8f;

    [Header("Her new house (16 Nov 2026): a set of its own, off the street")]
    [Tooltip("This house stands off the street, a set of its own (Grace's new house): her street door leads in with the night's blink, " +
             "and her front door out the same way. Set by Fixit Fidget > Night > Grace's new house 3 - Build its prefab.")]
    public bool cell;
    [Tooltip("Her new house's doors with leaves: her front door and her bedroom's two (GraceHomeDoor).")]
    public GraceHomeDoor[] doors = Array.Empty<GraceHomeDoor>();
    [Tooltip("Her new house's lamps, the plan's thirteen (GraceHomeLamp).")]
    public GraceHomeLamp[] lamps = Array.Empty<GraceHomeLamp>();
    [Tooltip("The street as it is, copied round her new house (what her windows look out on): drawn only while Ace is in the house.")]
    public Transform streetCopies;
    [Tooltip("Of those copies, what stands tall (the street's houses, its lamp posts): first person only. From above they would stand between the camera and Ace.")]
    public Transform tallCopies;

    /// <summary>Her stairs among her furniture (they fade as it does while they stand in the way, but never while Ace is on them).</summary>
    public const string StairsPiece = "stairs";

    // ---- the undo record (Fixit Fidget > Night > Break-ins 1 - Take Grace's house back out) ----
    [HideInInspector] public MeshFilter[] changedParts = Array.Empty<MeshFilter>();
    [HideInInspector] public Mesh[] meshesBefore = Array.Empty<Mesh>();
    [HideInInspector] public GameObject[] addedToHouse = Array.Empty<GameObject>();
    [HideInInspector] public GameObject[] hiddenInHouse = Array.Empty<GameObject>();
    [HideInInspector] public Transform[] movedMarkers = Array.Empty<Transform>();
    [HideInInspector] public Vector3[] markersBefore = Array.Empty<Vector3>();
    [HideInInspector] public Vector3 doorBefore;
    [HideInInspector] public Vector3 leafColliderCentreBefore, leafColliderSizeBefore;

    /// <summary>The lab asks for the night at her door: 1 to play it, 2 to walk the house by itself (a check); or 3
    /// (<see cref="WholeGameLab"/>), the whole game from Day 1: her door opens in every night, and Ace isn't moved.</summary>
    public const string LabKey = "FixitFidget.GraceHouse.Lab";
    /// <summary>Fixit Fidget > Playtest > Play the whole game from Day 1: the break-ins on for the whole session.</summary>
    public const int WholeGameLab = 3;
    /// <summary>The part of her house over the door (split off the trim by the build): solid from 2.35 m up, by night.</summary>
    public const string BracketsName = "Bay brackets over the door";
    /// <summary>
    /// Her front window's pane, a part of its own since Break-ins 1 (clear glass), and its two curtain panels. By night the
    /// night walk gives each a collider of its own under "Solid by night", named by its scene path (NightCollision): her eyes
    /// look through the glass and not through the fabric (GraceAtHome.Clear, 12 Oct 2026).
    /// </summary>
    public const string FrontGlassName = "Front window (clear glass)", FrontCurtainsName = "Front window curtains";

    public static GraceHouse Instance { get; private set; }
    /// <summary>True while Ace is inside and the camera looks in from the street.</summary>
    public bool Viewing => viewing;
    /// <summary>True while the first floor is the one shown (Ace is upstairs).</summary>
    public bool Upstairs => upstairs;
    /// <summary>The first floor is hidden right now (Ace downstairs, the camera looking in from the street): anyone up there
    /// is hidden with it (GraceAtHome).</summary>
    public bool FirstFloorHidden => viewing && !upstairs && view != null && view.OverheadShown;
    public bool LightsOn => lightsOn;
    /// <summary>How often the stairs kept Ace on a flight going down, this session.</summary>
    public int StairCatches { get; private set; }
    /// <summary>How often Ace was let in at her door (E on the stoop), this session.</summary>
    public int LetIns { get; private set; }
    /// <summary>How often E found her door locked (the break-ins off), this session.</summary>
    public int FoundLocked { get; private set; }
    /// <summary>Ace stands on her stoop, in front of the door (within Door Reach and Door Outside, outside the doorway).</summary>
    public bool AceOnStoop => onStoop;
    /// <summary>
    /// The way in is offered: Ace on the stoop, the door not yet open for Ace, and nothing in Ace's hand. Playtest 4 (10 Oct
    /// 2026, the first-hour playtester, Night 1 at 11:24 PM): with Barnaby in hand her step said "[E] Let yourself in" while the
    /// note said to bring him back to the bins, two directions at once. Not the test save only: the scene's NightWalk has the
    /// break-ins on (since 30 Sept), so her door is offered every night of his own game too. What Ace carries at night is always
    /// on its way somewhere (the bag to the dumpster, his favour to the man: NightCarry), so that direction wins; the door is
    /// offered again once Ace's hand is empty.
    /// </summary>
    public bool DoorPromptShown => aceT != null && door != null && onStoop && !(door.IsOpen || Time.time < letInUntil) && !Carrying;

    /// <summary>Something is in Ace's hand at night (NightCarry: the bin bag, the man's favour on its way to him).</summary>
    public static bool Carrying => NightCarry.Current != null && NightCarry.Current.Holding;
    /// <summary>What the stoop's prompt says: the way in, or a door to try when the break-ins are off.</summary>
    public string DoorPrompt => BreakInsOn ? "Let yourself in" : "Try the door";
    /// <summary>The break-ins are on tonight (NightWalk.breakIns, the night running).</summary>
    public static bool BreakInsOn => NightWalk.Instance != null && NightWalk.Instance.Active && NightWalk.Instance.breakIns;
    public const string LockedNote = "Locked. Her door doesn't open for Ace tonight.";

    // ---- the door's words (playtest 1 Nov 2026: DoorWords) ----
    /// <summary>At her door while she's up (Home and not asleep). The way in is still offered.</summary>
    public const string LightsOnLine = "Her lights are still on.";
    /// <summary>At her door with the bin bag in hand (Night 0's errand, the wrong street for it).</summary>
    public const string BagLine = "Hands full: the bag goes in the bins first.";
    /// <summary>At her door with something in hand that no favour names.</summary>
    public const string HandsFullLine = "Hands full.";
    /// <summary>Seconds on her stoop, not walking away from her door, before the door speaks (a run across it says nothing).</summary>
    public const float DoorLineAfter = .25f;
    /// <summary>The same line isn't put up again within this many seconds (stepping on and off the stoop).</summary>
    public const float DoorLineGap = 15f;
    /// <summary>The last line her door put up, and how many it has put up this session (labs).</summary>
    public string DoorLine { get; private set; } = "";
    public int DoorLines { get; private set; }
    /// <summary>She's up: home, and not asleep in bed (woken counts as up). Her lights are on.</summary>
    public bool ResidentUp => resident != null && resident.isActiveAndEnabled && resident.Home && !resident.Asleep;
    /// <summary>Plan metres (X, Y, z) to the world.</summary>
    public Vector3 World(float X, float Y, float z = 0f) => transform.TransformPoint(new Vector3(-X, z, Y));
    /// <summary>The world to plan metres (X, Y, z). Her new house (Cell): a point outside the house is read in the street frame
    /// (her stoop is at y about 15, the pavement beyond).</summary>
    public Vector3 Plan(Vector3 world)
    {
        if (cell && !InCell(world) && StreetFrame(out Vector3 origin))
        {
            Vector3 s = Quaternion.Inverse(transform.rotation) * (world - origin);
            return new Vector3(-s.x, s.z, s.y);
        }
        Vector3 p = transform.InverseTransformPoint(world);
        return new Vector3(-p.x, p.z, p.y);
    }

    // ------------------------------------------------------------------ her new house's contracts (16 Nov 2026)

    /// <summary>Her front door's middle along the street wall (plan x), and its sides: GraceHomePlan's street wall's 'f' gap.</summary>
    public static float FrontDoorX => (FrontDoorGap.from + FrontDoorGap.to) * .5f;
    public static (float from, float to) FrontDoorGap
    {
        get
        {
            foreach (var w in GraceHomePlan.Walls)
                if (w.storey == 0 && w.exterior && w.fixedY && w.at > GraceHomePlan.D - .01f)
                    foreach (var g in w.gaps) if (g.kind == 'f') return (g.from, g.to);
            return (.45f, 1.75f);
        }
    }

    /// <summary>Plan metres (x, y, z) to the world in the street frame: the plan laid out from her street door (her front door's
    /// middle on the street wall's middle plane is her street door's threshold), turned as her house is. Her new house only;
    /// otherwise World.</summary>
    public Vector3 Street(float x, float y, float z = 0f)
    {
        if (!cell || !StreetFrame(out Vector3 origin)) return World(x, y, z);
        return origin + transform.rotation * new Vector3(-x, z, y);
    }

    /// <summary>The street frame's origin (plan 0, 0, 0 laid out from her street door), if there is a door.</summary>
    public bool StreetFrame(out Vector3 origin)
    {
        origin = Vector3.zero;
        if (door == null) return false;
        origin = door.DoorwayPoint - transform.rotation * new Vector3(-FrontDoorX, 0f, GraceHomePlan.D + GraceHomePlan.ExtT * .5f);
        return true;
    }

    /// <summary>A point in the street, where it is in the house (her new house's frames are turned alike: a shift).</summary>
    public Vector3 StreetToCell(Vector3 world) => cell && StreetFrame(out Vector3 o) ? world - o + transform.position : world;

    /// <summary>A point in the house, where it is in the street.</summary>
    public Vector3 CellToStreet(Vector3 world) => cell && StreetFrame(out Vector3 o) ? world - transform.position + o : world;

    /// <summary>Whether a point is in (or just round) her new house: its footprint and both floors, three metres to spare.</summary>
    public bool InCell(Vector3 world)
    {
        if (!cell) return false;
        Vector3 p = transform.InverseTransformPoint(world);
        float x = -p.x, y = p.z, z = p.y, top = GraceHomePlan.Up + GraceHomePlan.Ceil1;
        return x > -3f && x < GraceHomePlan.W + 3f && y > -3f && y < GraceHomePlan.D + 3f && z > -3f && z < top + 3f;
    }

    /// <summary>The plan's room at (x, y) on a storey ("Hall", "Front room", ... "Landing"), or "" outside them.</summary>
    public static string RoomAt(int storey, float x, float y)
    {
        foreach (var r in GraceHomePlan.Rooms)
            if (r.storey == storey && x >= r.x0 && x <= r.x1 && y >= r.y0 && y <= r.y1) return r.name;
        return "";
    }

    // ------------------------------------------------------------------ her lamps light their own rooms (16 Nov 2026)

    /// <summary>
    /// The light layer (1 to 7; 0: none) of a room of her new house. A lamp that casts no shadow shines through walls and floors,
    /// and only three of her thirteen cast one: so the dark room beside a lit one showed lit, where her eyes (lit by room: 7 m,
    /// dark 3 m) find it dark. Each lamp lights its own room's layer and nothing else; what the house is made of carries its
    /// room's layer (GraceHomeBuild), and who walks her rooms takes the room's as they go (LightWhoWalksHerRooms). His project
    /// has seven light layers and her house nine rooms, so two pairs share one: rooms no lamp of the other can reach (the build
    /// checks every lamp's reach against this table, and says PROBLEM if one could).
    /// </summary>
    public static int LightLayerOf(string room) => room switch
    {
        "Front room" => 1, "Box room" => 1,
        "Dining room" => 2,
        "Kitchen" => 3, "Her bedroom" => 3,
        "Hall" => 4,
        "Photo room" => 5,
        "Bath" => 6,
        "Landing" => 7,
        _ => 0,
    };

    /// <summary>Every room's layer at once: a lamp that casts a shadow lights through her doorways, as a lamp does.</summary>
    public const uint AllRoomLayers = 0xFEu;

    /// <summary>The layer bits of the room at (x, y) on a storey (the place brought inside the house first); 0 if no room is there.</summary>
    public static uint RoomLayersAt(int storey, float x, float y)
    {
        int layer = LightLayerOf(RoomAt(storey, Mathf.Clamp(x, 0f, GraceHomePlan.W), Mathf.Clamp(y, 0f, GraceHomePlan.D)));
        return layer > 0 ? 1u << layer : 0u;
    }

    /// <summary>The layer bits for who or what stands at a place (plan metres, z up from her ground floor): the room's; on her
    /// stairs, the hall's and the landing's (the stairwell is lit from both ends).</summary>
    public static uint RoomLayersFor(Vector3 plan)
    {
        if (plan.z > .3f && plan.z < GraceHomePlan.Up - .1f && plan.x <= GraceHomePlan.Hall + .1f)
            return (1u << LightLayerOf("Hall")) | (1u << LightLayerOf("Landing"));
        return RoomLayersAt(plan.z < GraceHomePlan.Up - .1f ? 0 : 1, plan.x, plan.y);
    }

    // Who walks her rooms: Ace (and what he carries) and Grace. Each takes the layer of the room they stand in, every frame Ace
    // is in the house, and gives it back as he leaves. What lies in her rooms without being the house's own (her cups, their
    // box: they come from her old rooms as the house wakes) takes its room's once.
    Renderer[] aceParts = Array.Empty<Renderer>(), herParts = Array.Empty<Renderer>();
    float partsAt = -10f;
    bool roomsWorn;

    void LayWhatLiesInHerRooms()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || (r.renderingLayerMask & AllRoomLayers) != 0) continue;
            if (streetCopies != null && r.transform.IsChildOf(streetCopies)) continue;
            if (r.name.EndsWith(MoonStop, StringComparison.Ordinal)) continue;   // the moon's alone: no room's lamp casts from it
            // Where it is (a renderer that is switched off has no bounds: then where its object is); only what is inside her walls.
            Bounds b = r.bounds;
            Vector3 p = transform.InverseTransformPoint(b.size.sqrMagnitude > 1e-6f ? b.center : r.transform.position);
            var at = new Vector3(-p.x, p.z, p.y);
            if (at.x < -.3f || at.x > GraceHomePlan.W + .3f || at.y < -.3f || at.y > GraceHomePlan.D + .8f || at.z < -.3f) continue;
            uint layers = RoomLayersFor(at);
            if (layers != 0) r.renderingLayerMask |= layers;
        }
    }

    void LightWhoWalksHerRooms()
    {
        if (!cell || !Application.isPlaying) return;
        if (!viewing || aceT == null)
        {
            if (roomsWorn) { Wear(aceParts, 0u); Wear(herParts, 0u); roomsWorn = false; partsAt = -10f; }
            return;
        }
        if (Time.unscaledTime - partsAt > .5f)   // what he carries changes; her body is put on once a night
        {
            partsAt = Time.unscaledTime;
            aceParts = aceT.GetComponentsInChildren<Renderer>(true);
            Transform her = resident != null ? resident.Body : null;
            herParts = her != null ? her.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>();
        }
        Vector3 feet = view != null ? view.AceFeet : aceT.position;
        Wear(aceParts, InCell(feet) ? RoomLayersFor(Plan(feet)) : 0u);
        if (herParts.Length > 0 && resident != null && resident.Body != null)
        {
            Vector3 hers = resident.Body.position;
            Wear(herParts, InCell(hers) ? RoomLayersFor(Plan(hers)) : 0u);
        }
        roomsWorn = true;
    }

    static void Wear(Renderer[] parts, uint layers)
    {
        foreach (Renderer r in parts)
        {
            if (r == null) continue;
            uint next = (r.renderingLayerMask & ~AllRoomLayers) | layers;
            if (r.renderingLayerMask != next) r.renderingLayerMask = next;
        }
    }

    /// <summary>Her new house's lamp by the plan's name, or null.</summary>
    public GraceHomeLamp Lamp(string name)
    {
        foreach (GraceHomeLamp l in lamps) if (l != null && l.lampName == name) return l;
        return null;
    }

    /// <summary>Switches one of her lamps (by the plan's name); false if there's no such lamp.</summary>
    public bool SetLamp(string name, bool on)
    {
        GraceHomeLamp l = Lamp(name);
        if (l == null) return false;
        l.Set(on);
        return true;
    }

    public bool LampOn(string name)
    {
        GraceHomeLamp l = Lamp(name);
        return l != null && l.On;
    }

    /// <summary>Whether a room of the plan has a lamp on (her eyes: 7 m in a lit room, 3 m in a dark one).</summary>
    public bool RoomLit(int storey, string room)
    {
        foreach (GraceHomeLamp l in lamps)
            if (l != null && l.On && l.storey == storey && l.room == room) return true;
        return false;
    }

    /// <summary>How much of a lamp's range counts as its light in the picture (as her outside lights' pools are read,
    /// GraceAtHome.LitOutside): it is all but dark over the last fifth.</summary>
    public const float LampReach = .8f;

    /// <summary>
    /// Whether a point (world) of a room of the plan stands in the light of one of that room's lamps that is on, as the picture
    /// draws it: within its reach (LampReach of its range). For the labs' reports only: her eyes go by the room (RoomLit), and
    /// this says where the two part (lit for her, dim on screen: the far corners of a room on one small lamp).
    /// </summary>
    public bool LitAt(int storey, string room, Vector3 world)
    {
        foreach (GraceHomeLamp l in lamps)
        {
            if (l == null || !l.On || l.storey != storey || l.room != room) continue;
            if (l.source == null) return true;
            float reach = l.source.range * LampReach;
            if ((world - l.source.transform.position).sqrMagnitude < reach * reach) return true;
        }
        return false;
    }

    /// <summary>
    /// What a solid's name ends with when her eyes pass it though Ace can't (GraceAtHome.Clear): her stairs' balusters and the
    /// rail round her stairwell. The picture shows them open, and the player looks through them; so does she.
    /// </summary>
    public const string EyesPass = "(her eyes pass)";
    /// <summary>
    /// Ends the name of a renderer that only casts the moon's shadow (never drawn): the shell in her outside walls and the twins
    /// of their panes of glass (GraceHomeBuild). They carry the default light layer alone, so the moon and Ace's torch are stopped
    /// by them and her own lamps are not (a light casts from what it lights); nothing here gives them a room's layer.
    /// </summary>
    public const string MoonStop = "(the moon stops here)";

    /// <summary>Her new house's door with leaves by name (GraceHomeDoor.Front, .BedroomFromLanding, .BedroomFromPhotoRoom), or null.</summary>
    public GraceHomeDoor Door(string name)
    {
        foreach (GraceHomeDoor d in doors) if (d != null && d.doorName == name) return d;
        return null;
    }

    /// <summary>Times the blink took Ace into her new house, and out of it (checks).</summary>
    public int BlinksIn { get; private set; }
    public int BlinksOut { get; private set; }

    static int labRequest;
    GraceAtHome resident;
    CafeViewMode view;
    CafeDaylight daylight;
    CharacterController ace;
    Transform aceT;
    PlayerInteractor interactor;
    Collider leafCollider;
    GraceDoorZone wayIn;
    float letInUntil;
    // The door's words: how long Ace has been on her stoop without walking away, this visit to it (and whether he came onto it
    // with something in hand, and what was said), when each line was last said, and a line still to clear.
    float atDoorFor;
    bool onStoopVisit, arrivedCarrying, carriedLastFrame, cameOut;
    string saidThisVisit = "", lineToClear = "";
    readonly Dictionary<string, float> lineSaidAt = new Dictionary<string, float>();
    bool lightsOn, viewing, upstairs, shellHidden, holdingDoor, aceWasGrounded, aceOnStairs, labStarted, onStoop, wasNight, saidTonight;
    readonly List<(Renderer renderer, ShadowCastingMode mode)> shell = new();
    Renderer[] upstairsParts = Array.Empty<Renderer>();
    readonly Dictionary<Renderer, int> hideReasons = new();
    const int HiddenStorey = 1, HiddenCeiling = 2, HiddenOnWall = 4, HiddenShell = 8, HiddenWallTop = 16;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReadLabRequest()
    {
        labRequest = 0;
#if UNITY_EDITOR
        labRequest = PlayerPrefs.GetInt(LabKey, 0);
        if (labRequest != 0)
        {
            PlayerPrefs.DeleteKey(LabKey);
            PlayerPrefs.Save();
        }
#endif
    }

    void OnEnable()
    {
        Instance = this;
        resident = GetComponent<GraceAtHome>();
        if (cell && Application.isPlaying)
        {
            // Her street side first (her door, her hall behind it, her nets): what is solid by night is listed after it's made.
            AdoptTheStreetSide();
            StopAtTheFrontDoor();
            MakeTheStreetHall();
            MakeTheNets();
            LayWhatLiesInHerRooms();
            ShowTheStreet(false);
            if (door == null)
                Debug.LogError("[Grace's house] Her new house found no street door: her old rooms (the GraceHouse under her street front, switched off) " +
                               "hold it, and they aren't in this scene. Nobody can go in. (Fixit Fidget > Night > Grace's new house 5 keeps them.)", this);
        }
        if (house != null) NightHomes.RealGroundFloors.Add(house);
        leafCollider = door != null && door.hinge != null ? door.hinge.GetComponentInChildren<Collider>(true) : null;
        SetLights(false);
        SetSolid(false);
        if (Application.isPlaying && !cell) KeepAceOffTheStairwellEdge();
    }

    // ------------------------------------------------------------------ her new house and her street front (16 Nov 2026)

    [Header("Her new house: the hall behind her street door (made while playing)")]
    public Material streetHallFloor, streetHallWalls;

    /// <summary>
    /// Her new house is a prefab of its own (Fixit Fidget > Night > Grace's new house 3), so what it needs of the street can't be
    /// saved in it: her street front and its door, her body, the street's lights on her house, her curtains, her way home, her
    /// cups. Her old rooms stay in the scene, switched off (never deleted), and hold all of it: taken from them as the house
    /// wakes, whatever isn't set already. Her body and her cups, if they live under her old rooms, move into this house while
    /// playing (the scene isn't changed).
    /// </summary>
    void AdoptTheStreetSide()
    {
        GraceHouse old = null;
        foreach (GraceHouse h in FindObjectsByType<GraceHouse>(FindObjectsInactive.Include))
            if (h != null && h != this && !h.cell) { old = h; break; }
        if (old == null) return;
        if (house == null) house = old.house;
        if (door == null) door = old.door;
        GraceAtHome was = old.GetComponent<GraceAtHome>(), now = GetComponent<GraceAtHome>();
        if (was != null && now != null)
        {
            if (now.look == null) now.look = was.look;
            if (now.porchLight == null) now.porchLight = was.porchLight;
            if (now.frontSpill == null) now.frontSpill = was.frontSpill;
            if (now.bedroomSpill == null) now.bedroomSpill = was.bedroomSpill;
            if (now.frontCurtains == null) now.frontCurtains = was.frontCurtains;
            if (now.wayHome == null || now.wayHome.Length == 0) now.wayHome = was.wayHome;
        }
        if (was != null && was.look != null && was.look.transform.IsChildOf(old.transform)) was.look.transform.SetParent(transform, true);
        foreach (NightTrophy t in FindObjectsByType<NightTrophy>(FindObjectsInactive.Include))
            if (t != null && t.thingId == NightThings.GraceCups && t.transform.IsChildOf(old.transform))
                t.transform.SetParent(groundFloor != null ? groundFloor : transform, true);
        Transform box = Find(old.transform, CupBoxName);
        if (box != null)
        {
            box.SetParent(groundFloor != null ? groundFloor : transform, false);
            box.SetPositionAndRotation(World(6.15f, .42f, .92f), Quaternion.LookRotation(World(0f, 1f) - World(0f, 0f), Vector3.up));
        }
    }

    const string StreetHallName = "Her hall behind her street door (made while playing)";

    // Behind her street door, a short dark hall in her street front: her door opens onto it, and the blink takes Ace on into the
    // house before he's two steps in. Solid (her old rooms are switched off), dark, in her hall's own floor and walls.
    void MakeTheStreetHall()
    {
        if (door == null || house == null || house.Find(StreetHallName) != null || !StreetFrame(out Vector3 origin)) return;
        var hall = new GameObject(StreetHallName).transform;
        hall.SetParent(house, true);
        hall.SetPositionAndRotation(origin, transform.rotation);
        var gap = FrontDoorGap;
        float y0 = GraceHomePlan.D - 1.4f, y1 = GraceHomePlan.D + GraceHomePlan.ExtT * .5f, top = 2.6f;
        void Slab(string name, float x0, float ya, float z0, float x1, float yb, float z1, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(hall, false);
            // The hall's own space is the plan's (-x, z, y), as this house's.
            go.transform.localPosition = new Vector3(-(x0 + x1) * .5f, (z0 + z1) * .5f, (ya + yb) * .5f);
            go.transform.localScale = new Vector3(x1 - x0, z1 - z0, yb - ya);
            var r = go.GetComponent<Renderer>();
            if (m != null) r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        Slab("Floor", gap.from - .2f, y0 - .2f, -.2f, gap.to + .2f, y1, 0f, streetHallFloor);
        Slab("Wall", gap.from - .2f, y0, 0f, gap.from, y1, top, streetHallWalls);
        Slab("Wall", gap.to, y0, 0f, gap.to + .2f, y1, top, streetHallWalls);
        Slab("Back", gap.from, y0 - .2f, 0f, gap.to, y0, top, streetHallWalls);
        Slab("Ceiling", gap.from - .2f, y0 - .2f, top, gap.to + .2f, y1, top + .1f, streetHallWalls);
    }

    [Tooltip("Her nets at her street window (made while playing): lit by her front room's lamps.")]
    public Material streetNets;
    const string StreetNetsName = "Her nets at her street window (made while playing)";
    /// <summary>The room behind her street window, in the plan's words: its lamps light her nets.</summary>
    public const string NetsRoom = "Front room";
    /// <summary>How brightly a lamp's light shows on her nets (its colour times its intensity times this); her television's glow
    /// far less than a lamp's (it stands across the room from the window, and it is a flicker, not a light); and never brighter
    /// than this in any colour: a lit window with its curtains drawn, not a lamp in the street (the first photo was white).</summary>
    const float NetsGlow = .36f, NetsTv = .3f, NetsBrightest = .72f;
    /// <summary>
    /// And with her front room dark but a lamp on elsewhere in her house (her hall, her kitchen, her landing: not her bedroom's,
    /// whose doors are shut on it and whose own bay shows it), her nets glow this faintly, in that lamp's colour: light down her
    /// hall and through her front room's doorway. The QA read of 16 Nov (M1, m2): her front room went dark the moment she stepped
    /// into her hall on her way to bed, and for the 15 s she then took to reach her bedroom every window was dark with her up and
    /// about (and for a minute on a Thursday, home and in her kitchen), while her door still said "Her lights are still on."
    /// Now the street reads: bright (she's in her front room), faint (she's up, somewhere in the house), her bay (in her bedroom),
    /// dark (asleep, or out).
    /// </summary>
    public const float NetsFaint = .2f;
    /// <summary>The room whose lamps never show at her nets (her bedroom, upstairs: its own bay shows them).</summary>
    public const string BedroomRoom = "Her bedroom";
    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    Renderer nets;
    MaterialPropertyBlock netsBlock;
    Color netsLit = new Color(-1f, 0f, 0f);
    // The nets' own frame (the pane's space): which of its axes runs across the window and which through it, where the nets hang
    // on the one through it and which way is in, and the pane's sides; and her shape behind them while she's at her window.
    int netsThin = 2, netsWide;
    float netsAt, netsInto = 1f, netsFrom, netsTo, shapeIn, twitchAt = -10f;
    Vector3 netsHome;
    Transform herShape;
    Material herShapeMaterial;
    /// <summary>Her shape shows at her street window now (checks): she's at her window, looking out.</summary>
    public bool HerShapeAtTheWindow => herShape != null && herShape.gameObject.activeSelf && shapeIn > .5f;

    /// <summary>Her nets at her street window, if they were made (checks).</summary>
    public Renderer StreetNets => nets;
    /// <summary>How brightly they glow now (checks): black with every lamp of her house off (but her bedroom's).</summary>
    public Color StreetNetsGlow => netsLit.r < 0f ? Color.black : netsLit;
    /// <summary>Whether the street shows a light of hers now (checks; her door's "Her lights are still on." should never be said
    /// to a dark house): her nets glowing, bright or faint, or her bedroom's bay lit (NightHomes, as her bedside lamp says).</summary>
    public bool StreetShowsLight
    {
        get
        {
            if (StreetNetsGlow.maxColorComponent > .01f) return true;
            NightWalk night = NightWalk.Instance;
            return night != null && night.Homes != null && house != null && night.Homes.LitOn(house, 1) > 0;
        }
    }

    // Behind her street window's pane, her nets, drawn across. Her rooms aren't behind that glass any more (they stand off the
    // street), so without them her window showed an empty shell, day and night (the QA read of 16 Nov). Nets are what a house
    // like hers has: by day nobody sees in; at night they glow with her front room's lamps, and flicker with her television
    // (LightTheNets). She sees out through them: they have no collider, so her eyes pass (GraceAtHome.Clear), as the glass lets them.
    // A pleated sheet the size of the pane, a hand's width behind it, facing the street.
    void MakeTheNets()
    {
        if (house == null || door == null || nets != null) return;
        if (streetNets == null)
        {
            Debug.LogWarning("[Grace's house] No material for her nets (Street Nets): her street window stays bare. Build the house's prefab again " +
                             "(Fixit Fidget > Night > Grace's new house 3).", this);
            return;
        }
        Transform had = house.Find(StreetNetsName);
        if (had != null) { nets = had.GetComponent<Renderer>(); return; }
        Transform pane = Find(house, FrontGlassName);
        MeshFilter glass = pane != null ? pane.GetComponent<MeshFilter>() : null;
        if (glass == null || glass.sharedMesh == null)
        {
            Debug.LogWarning("[Grace's house] Her street window's pane ('" + FrontGlassName + "') wasn't found: no nets behind it.", this);
            return;
        }
        Bounds g = glass.sharedMesh.bounds;                               // in the pane's own space
        Vector3 inward = pane.InverseTransformDirection(-door.Outward);   // into the house, in that space
        int thin = Mathf.Abs(inward.x) > Mathf.Abs(inward.z) ? 0 : 2, wide = thin == 0 ? 2 : 0;
        float into = Mathf.Sign(inward[thin]);
        float at = g.center[thin] + into * (g.extents[thin] + .05f), amplitude = .012f;
        float w0 = g.min[wide] + .01f, w1 = g.max[wide] - .01f, y0 = g.min.y + .01f, y1 = g.max.y - .01f;
        int folds = Mathf.Clamp(Mathf.RoundToInt((w1 - w0) / .09f), 6, 60);
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var tris = new List<int>();
        Vector3 P(float w, float y, float depth) { Vector3 p = Vector3.zero; p[wide] = w; p.y = y; p[thin] = at + depth; return p; }
        Vector3 outward = Vector3.zero;
        outward[thin] = -into;
        for (int i = 0; i < folds; i++)
        {
            float wa = Mathf.Lerp(w0, w1, i / (float)folds), wb = Mathf.Lerp(w0, w1, (i + 1) / (float)folds);
            float da = i % 2 == 0 ? amplitude : -amplitude, db = -da;
            Vector3 a = P(wa, y0, da), b = P(wb, y0, db), c = P(wb, y1, db), d = P(wa, y1, da);
            Vector3 normal = Vector3.Cross(b - a, d - a).normalized;
            bool flip = Vector3.Dot(normal, outward) < 0f;
            if (flip) normal = -normal;
            int k = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int j = 0; j < 4; j++) n.Add(normal);
            tris.AddRange(flip ? new[] { k, k + 2, k + 1, k, k + 3, k + 2 } : new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }
        var mesh = new Mesh { name = StreetNetsName, hideFlags = HideFlags.DontSave };
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        var go = new GameObject(StreetNetsName) { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        go.transform.SetParent(pane.parent, false);
        go.transform.localPosition = pane.localPosition;
        go.transform.localRotation = pane.localRotation;
        go.transform.localScale = pane.localScale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = streetNets;
        r.shadowCastingMode = ShadowCastingMode.Off;
        nets = r;
        netsLit = new Color(-1f, 0f, 0f);
        netsThin = thin; netsWide = wide; netsAt = at; netsInto = into; netsFrom = w0; netsTo = w1;
        netsHome = go.transform.localPosition;
    }

    // Her at her window, seen from the street (the design's call 2; GraceAtHome.AtTheWindow): her rooms aren't behind this glass
    // any more, so what the street sees of her window watch is her shape against her lit nets, head and shoulders and her bun,
    // where her eyes are (GraceAtHome.WindowEyeNow), and the nets stirring as she comes to them and as she goes. The tell that
    // she is looking out, as her standing at the glass was in her old house. Nothing decides here: her eyes are GraceAtHome's.
    const float ShapeSeconds = .45f, TwitchSeconds = .6f, HeadUp = .33f;

    void HerAtTheWindow()
    {
        if (nets == null) return;
        bool there = lightsOn && resident != null && resident.isActiveAndEnabled && resident.AtHerGlass;
        bool was = shapeIn > 0f;
        shapeIn = Mathf.MoveTowards(shapeIn, there ? 1f : 0f, Time.deltaTime / ShapeSeconds);
        if (there && !was || !there && shapeIn > 0f && shapeIn < 1f && Time.time - twitchAt > TwitchSeconds * 2f) twitchAt = Time.time;
        // The nets stir: a quick shiver across the window that dies away.
        float since = Time.time - twitchAt;
        Vector3 stir = Vector3.zero;
        if (since >= 0f && since < TwitchSeconds) stir[netsWide] = Mathf.Sin(since * 38f) * .007f * (1f - since / TwitchSeconds);
        nets.transform.localPosition = netsHome + nets.transform.localRotation * Vector3.Scale(stir, nets.transform.localScale);
        if (shapeIn <= 0f)
        {
            if (herShape != null && herShape.gameObject.activeSelf) herShape.gameObject.SetActive(false);
            return;
        }
        if (herShape == null) MakeHerShape();
        if (herShape == null) return;
        if (!herShape.gameObject.activeSelf) herShape.gameObject.SetActive(true);
        Vector3 eye = nets.transform.InverseTransformPoint(resident != null ? resident.WindowEyeNow : nets.bounds.center);
        float ease = Mathf.SmoothStep(0f, 1f, shapeIn);
        Vector3 p = Vector3.zero;
        // She steps up to the glass from the room's side of the window, and sways a little as she stands.
        p[netsWide] = Mathf.Clamp(eye[netsWide], netsFrom + .28f, netsTo - .28f) + (1f - ease) * .32f + Mathf.Sin(Time.time * 1.1f) * .008f;
        p.y = eye.y - HeadUp;
        p[netsThin] = netsAt - netsInto * .024f;
        herShape.localPosition = p;
    }

    // Her shape: head and shoulders and her bun, a dark flat cut-out a finger's width in front of her nets (between them and the
    // glass), facing the street. In the nets' own space; its middle line at local 0 across, its neck's foot at local y 0.
    void MakeHerShape()
    {
        if (nets == null || streetNets == null) return;
        // The outline, anticlockwise seen from the street (metres: across, up from the foot of her neck): her shoulders down to
        // well below the sill (the wall hides what's under the pane), her neck, her head, her bun on top.
        var outline = new List<Vector2>
        {
            new(-.24f, -1.2f), new(.24f, -1.2f), new(.24f, .0f), new(.21f, .10f), new(.12f, .17f), new(.055f, .19f), new(.05f, .23f),
            new(.085f, .27f), new(.098f, .33f), new(.09f, .39f), new(.06f, .435f), new(.035f, .45f), new(.045f, .48f), new(.035f, .515f),
            new(0f, .53f), new(-.035f, .515f), new(-.045f, .48f), new(-.035f, .45f), new(-.06f, .435f), new(-.09f, .39f), new(-.098f, .33f),
            new(-.085f, .27f), new(-.05f, .23f), new(-.055f, .19f), new(-.12f, .17f), new(-.21f, .10f), new(-.24f, .0f),
        };
        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var tris = new List<int>();
        Vector3 outward = Vector3.zero;
        outward[netsThin] = -netsInto;
        Vector3 P(Vector2 o) { Vector3 q = Vector3.zero; q[netsWide] = o.x; q.y = o.y; return q; }
        Vector3 centre = P(new Vector2(0f, .21f));   // in her neck: every point of the outline is seen from it
        v.Add(centre);
        n.Add(outward);
        foreach (Vector2 o in outline) { v.Add(P(o)); n.Add(outward); }
        for (int i = 0; i < outline.Count; i++)
        {
            int a = 1 + i, b = 1 + (i + 1) % outline.Count;
            bool flip = Vector3.Dot(Vector3.Cross(v[a] - centre, v[b] - centre), outward) < 0f;
            tris.AddRange(flip ? new[] { 0, b, a } : new[] { 0, a, b });
        }
        var mesh = new Mesh { name = "Her shape at her street window", hideFlags = HideFlags.DontSave };
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        var go = new GameObject("Her shape at her street window (made while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        go.transform.SetParent(nets.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        herShapeMaterial = new Material(streetNets) { name = "Her shape (made while playing)", hideFlags = HideFlags.DontSave };
        herShapeMaterial.SetColor("_BaseColor", new Color(.07f, .06f, .065f));
        herShapeMaterial.SetColor("_EmissionColor", Color.black);
        herShapeMaterial.SetFloat("_Smoothness", 0f);
        r.sharedMaterial = herShapeMaterial;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.SetActive(false);
        herShape = go.transform;
    }

    // Her nets glow with whatever is lit in her front room: each lamp's own colour and strength (her standard lamp's warm light,
    // her television's blue as it flickers); faintly with her front room dark and a lamp on elsewhere in her house (NetsFaint);
    // nothing with her house dark or by day.
    void LightTheNets()
    {
        if (nets == null) return;
        Color lit = Color.black, elsewhere = Color.black;
        if (lightsOn)
            foreach (GraceHomeLamp l in lamps)
            {
                if (l == null || l.source == null || !l.source.enabled) continue;
                if (l.storey == 0 && l.room == NetsRoom)
                    lit += l.source.color * (l.source.intensity * NetsGlow * (l.lampName == GraceAtHome.TvName ? NetsTv : 1f));
                else if (!(l.storey == 1 && l.room == BedroomRoom))
                    elsewhere += l.source.color * l.source.intensity;
            }
        float brightest = lit.maxColorComponent;
        if (brightest > NetsBrightest) lit *= NetsBrightest / brightest;
        float far = elsewhere.maxColorComponent;
        if (far > 0f && lit.maxColorComponent < NetsFaint) lit = elsewhere * (NetsFaint / far);
        lit.a = 1f;
        if (lit == netsLit) return;
        netsLit = lit;
        netsBlock ??= new MaterialPropertyBlock();
        nets.GetPropertyBlock(netsBlock);
        netsBlock.SetColor(EmissionColor, lit);
        nets.SetPropertyBlock(netsBlock);
    }

    // The street copied round her house is drawn only while Ace is in it (nobody else looks out of her windows): a thousand
    // meshes and four lamps that would otherwise be alive all day, far from everything. From above, only what lies low is drawn.
    void ShowTheStreet(bool show)
    {
        if (streetCopies != null && streetCopies.gameObject.activeSelf != show) streetCopies.gameObject.SetActive(show);
    }

    // A SLIMMER ACE AT THE TOP OF HER STAIRS (playtest 3, 7 Oct 2026; claude/playtest-3-sessions-2-6-plan.md §2.4)
    //
    // Upstairs, the floor in front of her stairwell is drawn from Y 2.90 but solid only from Y 3.40, so that Ace climbing
    // the lower flight below has headroom (GraceHouseSteps: HeadroomFrom). The stairwell's front wall (Y 2.90-2.95) kept
    // the old 1.16 m capsule's middle at Y 3.53 or more, on the solid floor. Ace is 0.77 m across now: his middle could
    // reach Y 3.34, over the strip that only looks like floor, and he would drop through it into the stairwell. So an
    // invisible wall stands at Y 3.07-3.10 across the stairwell's width (X 0-1.46), from 0.30 above the first floor to
    // the ceiling, as the front wall's solid part does: his middle stays at Y 3.45 or more upstairs, and a capsule
    // climbing below still passes under it. Made while playing; nothing in the scene changes.
    const string StairwellEdgeName = "Stairwell edge (made while playing: keeps Ace on the solid floor upstairs)";
    const float StairwellEdgeY = 3.07f, StairwellEdgeThick = .03f, StairwellWidth = 1.46f, EdgeLift = .30f, TopCeiling = 4.85f;

    void KeepAceOffTheStairwellEdge()
    {
        if (transform.Find(StairwellEdgeName) != null) return;
        var edge = new GameObject(StairwellEdgeName);
        edge.transform.SetParent(transform, false);
        var box = edge.AddComponent<BoxCollider>();
        float bottom = firstFloorAt + EdgeLift, height = Mathf.Max(.5f, TopCeiling - bottom);
        // This object's own space is (-X, z, Y).
        box.center = new Vector3(-StairwellWidth * .5f, bottom + height * .5f, StairwellEdgeY + StairwellEdgeThick * .5f);
        box.size = new Vector3(StairwellWidth, height, StairwellEdgeThick);
    }

    void OnDisable()
    {
        if (viewing) Leave();
        ReleaseDoor();
        RemoveTheWayIn();
        wasNight = false;
        if (leafCollider != null) leafCollider.enabled = true;
        SetLights(false);
        SetSolid(true);
        ShowTheStreet(true);
        if (tallCopies != null && !tallCopies.gameObject.activeSelf) tallCopies.gameObject.SetActive(true);
        if (house != null) NightHomes.RealGroundFloors.Remove(house);
        if (blinkTo != null) { if (Application.isPlaying) Destroy(blinkTo.gameObject); else DestroyImmediate(blinkTo.gameObject); }
        if (Instance == this) Instance = null;
    }

    void LateUpdate()
    {
        NightWalk night = NightWalk.Instance;
        bool nightNow = night != null && night.Active;
        if (nightNow != lightsOn) SetLights(nightNow);
        if (nightNow != solidOn) SetSolid(nightNow);
        LightTheNets();
        HerAtTheWindow();
        LightWhoWalksHerRooms();
        TheCupsCupboard(nightNow);
        if (labRequest == WholeGameLab && night != null && CafeLab.Active)
        {
            // The whole game from Day 1: nothing moves; her door simply opens for Ace in every night of this session.
            labRequest = 0;
            night.breakIns = true;
            Debug.Log("[Break-ins] The whole game from Day 1: Grace's door opens for Ace in every night of this session.");
        }
        if (labRequest != 0 && !labStarted && nightNow && CafeLab.Active) StartLab(night);

        bool breakIns = nightNow && night.breakIns;
        FindAce();
        // The way in stands on her stoop for the whole night (with the break-ins off it says the door is locked).
        if (nightNow && !wasNight) { MakeTheWayIn(); saidTonight = false; PutTheGoodCupsAway(); }
        else if (!nightNow && wasNight) { RemoveTheWayIn(); BringTheBoxBack(); }
        wasNight = nightNow;
        if (nightNow && !saidTonight && aceT != null)
        {
            saidTonight = true;
            Debug.Log("[Break-ins] Tonight Grace's door " + (breakIns
                ? "opens for Ace: E on her stoop (\"Let yourself in\")."
                : "is locked for Ace: the break-ins are off (NightWalk.breakIns; Fixit Fidget > Night > Break-ins 4)."));
        }
        if (!breakIns || aceT == null)
        {
            if (viewing) Leave();
            ReleaseDoor();
            letInUntil = 0f;
            onStoop = breakIns == false && aceT != null && door != null && OnStoop(aceT.position);
            if (leafCollider != null && !leafCollider.enabled) leafCollider.enabled = true;
            // Her front door still opens for her (home on a Thursday: HoldFrontDoor), break-ins or not, Ace or not.
            if (cell && nightNow) FrontDoorLeaves(false);
            return;
        }

        DoorForAce();
        if (cell) Doorways();
        Vector3 local = transform.InverseTransformPoint(aceT.position);
        KeepToTheStairs(local);
        // In once Ace's middle is well past the door's plane; out again once it is back over the threshold.
        bool insideNow = local.x > insideX.x - .1f && local.x < insideX.y + .1f && local.y > -1f && local.y < firstFloorAt + 3f
                         && local.z > insideZ.x - .1f && local.z < insideZ.y + (viewing ? .1f : -.3f);
        if (insideNow && !viewing) Enter();
        else if (!insideNow && viewing) Leave();
        if (viewing) Present();
        DoorWords();
    }

    // ------------------------------------------------------------------ her good cups, put away at night (Round 4, 7 Nov 2026)

    /// <summary>
    /// Where her good cups are at night (plan metres): her kitchen cupboard (GH_WallCupboards, hung at 1.45 m, 0.32 m deep,
    /// X 2.64-4.64), its top shelf behind the third door from the stairs, the sleeve lying along the cupboard (it is 0.38 m long:
    /// across the cupboard's depth it would come out through the door). Its bottom, on the shelf.
    /// </summary>
    public static readonly Vector3 GoodCupsShelf = new Vector3(4.10f, .16f, 1.90f);
    /// <summary>
    /// Her new house (16 Nov 2026): the middle one of her three wall cupboards past the cooker (GraceHomePlan.Cupboards' 'cups',
    /// x 5.8-6.5, 0.1-0.45 from the back wall, 1.5-2.3 m up), on its shelf, its bottom on the shelf.
    /// </summary>
    public static readonly Vector3 CellCupsShelf = new Vector3(6.15f, .27f, 1.89f);
    /// <summary>Where her good cups are at night in this house.</summary>
    public Vector3 CupsShelf => cell ? CellCupsShelf : GoodCupsShelf;
    /// <summary>The reunion cups' box on her worktop (Break-ins 1: GH_CupBox), put away with them at night.</summary>
    public const string CupBoxName = "GH_CupBox";

    [Header("Her new house: her cups' cupboard (its door opens for Ace at night)")]
    [Tooltip("The door of the wall cupboard her good cups are in (the kitchen run's child \"Door\", hinged on its own origin).")]
    public Transform cupsDoor;
    [Tooltip("Degrees about its own up that open it toward the room (the art's word).")]
    public float cupsDoorOpens = 100f;
    /// <summary>How far her cups' cupboard stands open (0 shut, 1 open): the labs read it.</summary>
    public float CupsDoorOpen { get; private set; }
    Quaternion cupsDoorShut;
    bool cupsDoorKnown;
    const float CupsDoorReach = 1.35f, CupsDoorSeconds = .3f;

    // Her cups' cupboard: its door swings open while Ace stands at it by night, and shut again as he steps away, so what he
    // takes is seen before it is taken and the shelf is seen bare after. It is his hand on it: no sound of its own, nothing she
    // hears. (The plan's cupboard is 0.35 m deep at 1.5 m up: he reaches it from the floor in front of her counter.)
    void TheCupsCupboard(bool nightNow)
    {
        if (!cell || cupsDoor == null || !Application.isPlaying) return;
        if (!cupsDoorKnown)
        {
            cupsDoorShut = cupsDoor.localRotation;
            cupsDoorKnown = true;
            // Which way opens it: the turn that carries its middle away from the back wall, into the room (whatever sign the art's
            // number has in this frame).
            Renderer leaf = cupsDoor.GetComponentInChildren<Renderer>(true);
            Transform run = cupsDoor.parent;
            if (leaf != null && run != null)
            {
                Vector3 fromHinge = run.InverseTransformPoint(leaf.bounds.center) - cupsDoor.localPosition;
                float turn = Mathf.Abs(cupsDoorOpens);
                Quaternion back = Quaternion.Inverse(cupsDoorShut);
                Vector3 plus = run.TransformPoint(cupsDoor.localPosition + cupsDoorShut * Quaternion.Euler(0f, turn, 0f) * back * fromHinge);
                Vector3 minus = run.TransformPoint(cupsDoor.localPosition + cupsDoorShut * Quaternion.Euler(0f, -turn, 0f) * back * fromHinge);
                cupsDoorOpens = Plan(plus).y >= Plan(minus).y ? turn : -turn;
            }
        }
        bool at = false;
        if (nightNow && viewing && aceT != null)
        {
            Vector3 feet = Plan(view != null ? view.AceFeet : aceT.position);
            float dx = feet.x - CellCupsShelf.x, dy = feet.y - CellCupsShelf.y;
            at = feet.z < 1f && dx * dx + dy * dy < CupsDoorReach * CupsDoorReach;
        }
        float to = at ? 1f : 0f;
        if (Mathf.Approximately(CupsDoorOpen, to)) return;
        CupsDoorOpen = Mathf.MoveTowards(CupsDoorOpen, to, Time.deltaTime / CupsDoorSeconds);
        float eased = CupsDoorOpen * CupsDoorOpen * (3f - 2f * CupsDoorOpen);
        cupsDoor.localRotation = cupsDoorShut * Quaternion.Euler(0f, cupsDoorOpens * eased, 0f);
    }

    /// <summary>The cups are on her cupboard's top shelf tonight (checks), and the box is put away.</summary>
    public bool GoodCupsPutAway { get; private set; }
    public bool BoxPutAway => boxParts.Count > 0;

    readonly List<Renderer> boxParts = new();
    readonly List<Collider> boxSolids = new();

    // Nightfall: the sleeve Ace takes goes on the cupboard's top shelf (its trigger, its solid and the thing seen go with it), its
    // front to the room (the glint stands in front of the door: NightTrophy), lying along the cupboard; the box on the worktop
    // is put away (its parts not drawn, not solid). Once taken, the sleeve is gone for good wherever it was (NightTrophy).
    void PutTheGoodCupsAway()
    {
        GoodCupsPutAway = false;
        NightTrophy cups = null;
        foreach (NightTrophy t in FindObjectsByType<NightTrophy>(FindObjectsInactive.Include))
            if (t != null && t.thingId == NightThings.GraceCups) { cups = t; break; }
        if (cups != null)
        {
            Vector3 along = (World(1f, 0f) - World(0f, 0f)).normalized, toRoom = (World(0f, 1f) - World(0f, 0f)).normalized;
            Transform t = cups.transform;
            Vector3 shelf = CupsShelf;
            t.SetPositionAndRotation(World(shelf.x, shelf.y, shelf.z), Quaternion.LookRotation(toRoom, Vector3.up));
            if (cups.visual != null) LieAlong(cups.visual.transform, along, toRoom);
            GoodCupsPutAway = true;
        }
        boxParts.Clear();
        boxSolids.Clear();
        Transform box = Find(house != null ? house : transform, CupBoxName);
        if (box == null) box = Find(transform, CupBoxName);
        if (box != null)
        {
            foreach (Renderer r in box.GetComponentsInChildren<Renderer>(true))
                if (r != null && r.enabled) { r.enabled = false; boxParts.Add(r); }
            foreach (Collider c in box.GetComponentsInChildren<Collider>(true))
                if (c != null && c.enabled) { c.enabled = false; boxSolids.Add(c); }
        }
        Debug.Log("[Break-ins] Her good cups are put away for the night: " + (cups != null
            ? $"the sleeve on her kitchen cupboard's top shelf (plan {CupsShelf.x:0.00}, {CupsShelf.y:0.00}, {CupsShelf.z:0.00} m up)"
            : "no cups in the scene (Night 2 1)") + (box != null ? ", the box off her worktop." : ", no box on her worktop."));
    }

    // Dawn: the box back on her worktop as the scene has it (the sleeve stays on its shelf: by day nobody sees in).
    void BringTheBoxBack()
    {
        foreach (Renderer r in boxParts) if (r != null) r.enabled = true;
        foreach (Collider c in boxSolids) if (c != null) c.enabled = true;
        boxParts.Clear();
        boxSolids.Clear();
    }

    // The sleeve's longer side along the cupboard: of the two ways round, the one whose bounds reach least into the room.
    static void LieAlong(Transform sleeve, Vector3 along, Vector3 toRoom)
    {
        Quaternion a = Quaternion.LookRotation(toRoom, Vector3.up), b = a * Quaternion.Euler(0f, 90f, 0f);
        sleeve.rotation = a;
        float depthA = Depth(sleeve, toRoom);
        sleeve.rotation = b;
        float depthB = Depth(sleeve, toRoom);
        sleeve.rotation = depthA <= depthB ? a : b;
    }

    // A child by its name, anywhere under root (the house's pieces are nested under their rooms).
    static Transform Find(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform hit = Find(root.GetChild(i), name);
            if (hit != null) return hit;
        }
        return null;
    }

    // How far a thing's bounds reach along a flat direction (the box's support along it).
    static float Depth(Transform thing, Vector3 dir)
    {
        Renderer[] parts = thing.GetComponentsInChildren<Renderer>(true);
        if (parts.Length == 0) return 0f;
        Bounds b = parts[0].bounds;
        foreach (Renderer r in parts) b.Encapsulate(r.bounds);
        return Mathf.Abs(dir.x) * b.extents.x + Mathf.Abs(dir.y) * b.extents.y + Mathf.Abs(dir.z) * b.extents.z;
    }

    // ------------------------------------------------------------------ her door says why (playtest 1 Nov 2026)

    // His Night 2: the Now line said "Go in once she's asleep", her door let him in at 11:32 PM anyway (by design: going in
    // while she's up is the risky way), she heard him in 2 s, and nothing at her door had said she was up. And on Night 3, with
    // the sleeve in hand: "Now I can't even go back into her house, which is weird." (her door isn't offered while Ace carries
    // something, playtest 4's rule, which he chose to keep: answer a8). So her door now says why, as a night note:
    //   * walking up to it while she's up and the way in is what E would do: "Her lights are still on." (and on E, if not yet);
    //   * walking up to it, or pressing E there, with something in hand: "Hands full: the cups go to the man first." (the
    //     thing's own words, LodgerStory.Door; the bag's; else "Hands full.").
    // Said once Ace has been on her stoop a moment (DoorLineAfter) without walking away from the door: walking out of her house
    // says nothing, and neither does a run across her pavement. Once a visit to her stoop (and not again within DoorLineGap,
    // for a step off and back on). The way-in line only when the way in is what E would do (Barnaby on her step comes first);
    // the hands-full line only when Ace came onto her stoop with it in hand (taking Barnaby off her step says nothing), or
    // presses E there. A line still queued behind another note when Ace goes in or walks off is taken down unread (stale).
    void DoorWords()
    {
        // Carrying since before this frame: the E that just took Barnaby off her step (he is in hand the same frame) is the
        // pick-up's press, not a try at her door, and must not put "Hands full" up behind "Bring Barnaby back…".
        bool carrying = Carrying, carriedBefore = carriedLastFrame;
        carriedLastFrame = carrying;
        // Out of her new house by the blink, Ace lands on her stoop standing still: that isn't walking up to her door. Nothing is
        // said until he has stepped off her stoop (a press of E there is still answered).
        if (cameOut && !onStoop && !viewing && !NightCycle.Blinking) cameOut = false;
        if (lineToClear.Length > 0 && (viewing || !onStoop))
        {
            if (NightCycle.NoteShowing != lineToClear) NightCycle.ClearNote(lineToClear);
            lineToClear = "";
        }
        if (viewing || !onStoop || door == null || ace == null)
        {
            atDoorFor = 0f;
            onStoopVisit = false;
            saidThisVisit = "";
            return;
        }
        if (!onStoopVisit)
        {
            onStoopVisit = true;            // just stepped onto her stoop: from the street, or out of her house
            arrivedCarrying = carrying;
        }
        Vector3 v = ace.velocity;
        v.y = 0f;
        bool walkingAway = v.sqrMagnitude > .04f && Vector3.Dot(v.normalized, door.Outward) > .5f;
        atDoorFor = walkingAway ? 0f : atDoorFor + Time.deltaTime;
        bool pressed = carrying && carriedBefore && PressedHere();
        if (!pressed && (cameOut || atDoorFor < DoorLineAfter)) return;
        if (carrying)
        {
            if (arrivedCarrying || pressed) SayAtTheDoor(HandsFull());
        }
        else if (ResidentUp && DoorPromptShown && WayInIsWhatEDoes()) SayAtTheDoor(LightsOnLine);
    }

    // What her door says while Ace holds something: the man's favour's own words, the bag's, or the plain fact.
    string HandsFull()
    {
        NightCarry carry = NightCarry.Current;
        string held = carry != null && carry.Holding ? carry.HeldId : "";
        if (held == NightZero.BagId) return BagLine;
        LodgerStory.Favour favour = LodgerStory.FindFavour(held);
        NightThing thing = NightThings.Find(held);
        if (favour != null && thing != null)
        {
            Notebook notebook = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
            string said = LodgerStory.Door(favour, notebook != null && notebook.Knows(thing.id) ? thing.name : thing.unknownName);
            if (said.Length > 0) return said;
        }
        return HandsFullLine;
    }

    // E on her stoop is the way in only when nothing nearer is offered (Barnaby on her step comes first: GraceDoorZone).
    bool WayInIsWhatEDoes()
    {
        if (interactor == null && view != null) interactor = view.GetComponent<PlayerInteractor>();
        return interactor == null || interactor.CurrentPrompt == DoorPrompt;
    }

    // E, or the pad's Cross / A, this frame (the press the way in would take, were it offered).
    static bool PressedHere()
    {
        Keyboard keys = Keyboard.current;
        return keys != null && keys.eKey.wasPressedThisFrame || PadInput.Pressed(PadButton.South);
    }

    void SayAtTheDoor(string line)
    {
        if (string.IsNullOrEmpty(line) || line == saidThisVisit) return;
        if (lineSaidAt.TryGetValue(line, out float at) && Time.unscaledTime - at < DoorLineGap) return;
        if (NightCycle.NoteShowing == line) return;
        saidThisVisit = line;
        lineSaidAt[line] = Time.unscaledTime;
        lineToClear = line;
        DoorLine = line;
        DoorLines++;
        NightCycle.Note(line);
    }

    // ------------------------------------------------------------------ her lamps

    void SetLights(bool on)
    {
        lightsOn = on;
        // With Grace at home her lamps are hers to switch, one by one (GraceAtHome).
        if (resident != null && resident.isActiveAndEnabled) return;
        foreach (Light l in nightLights) if (l != null) l.enabled = on;
        foreach (GraceHomeLamp l in lamps) if (l != null) l.Set(on);   // her new house's: the light and its glow
    }

    // ------------------------------------------------------------------ solid by night only

    // Her rooms are solid only while the night runs, the only time anyone walks in them. By day nothing should find
    // them: the day's sightings of her doorstep (HomeSightings) look through her house exactly as they did before
    // (with the rooms solid by day, her own ceilings hid her doorstep from 2-6 more of the camera's 36 turns).
    Collider[] solid;
    bool solidOn = true;

    void SetSolid(bool on)
    {
        if (solid == null)
        {
            var list = new List<Collider>();
            // Her new house stands off the street, where by day nothing looks and nobody walks: its own rooms stay solid always (a
            // check that ends the night with Ace still inside must not drop him through her floor, and her doors' leaves are
            // their own to switch: GraceHomeDoor). What is solid by night only is on her street front: the hall behind her door.
            if (!cell)
                foreach (Collider c in GetComponentsInChildren<Collider>(true)) if (c.enabled) list.Add(c);
            // And the brackets over her door (a part of the house, not of the rooms): at 2.35 m they only matter to
            // Ace's head at night; by day they hid her doorstep from the zoomed-out camera at 4 of 36 turns.
            Transform brackets = house != null ? house.Find(BracketsName) : null;
            if (brackets != null)
                foreach (Collider c in brackets.GetComponents<Collider>()) if (c.enabled) list.Add(c);
            Transform hall = cell && house != null ? house.Find(StreetHallName) : null;
            if (hall != null)
                foreach (Collider c in hall.GetComponentsInChildren<Collider>(true)) if (c.enabled) list.Add(c);
            solid = list.ToArray();
        }
        solidOn = on;
        foreach (Collider c in solid) if (c != null) c.enabled = on;
    }

    // ------------------------------------------------------------------ her door, for Ace

    void FindAce()
    {
        if (aceT != null) return;
        view = FindAnyObjectByType<CafeViewMode>();
        if (view == null) return;
        aceT = view.transform;
        ace = view.GetComponent<CharacterController>();
    }

    // On the stoop the door opens for Ace only once Ace is let in (E: LetAceIn), and stays open for a
    // moment for Ace to walk through. In the doorway or just inside it holds itself open, as it does for
    // the people who live here, so Ace is never shut in the leaf's way; on the pavement it shuts behind
    // Ace. Its leaf is solid only while it stands still: a moving leaf would shove the capsule, so while it
    // swings Ace passes through it (it swings into the hall, where Ace stands, whichever way Ace is going).
    void DoorForAce()
    {
        if (door == null) return;
        Vector3 p = aceT.position;
        float outside = door.Outside(p);
        bool inReach = InReach(p, outside);
        onStoop = inReach && outside >= doorwayDepth;
        if (!inReach) letInUntil = 0f;   // walked away: next time it is E again
        bool wants = inReach && (outside < doorwayDepth || Time.time < letInUntil);
        if (wants) { door.Hold(this, .3f); holdingDoor = true; }
        else ReleaseDoor();
        if (leafCollider != null)
        {
            bool still = door.IsClosed || door.OpenAmount >= .999f;
            if (leafCollider.enabled != still) leafCollider.enabled = still;
        }
    }

    // Within Door Reach of the doorway's middle, from just inside (Door Inside) to the front of the stoop (Door Outside).
    bool InReach(Vector3 p, float outside)
    {
        Vector3 fromDoor = p - door.DoorwayPoint;
        fromDoor.y = 0f;
        float across = Vector3.Dot(fromDoor, door.transform.right);
        return Mathf.Abs(across) < doorReach && outside > -doorInside && outside < doorOutside;
    }

    bool OnStoop(Vector3 p)
    {
        float outside = door.Outside(p);
        return InReach(p, outside) && outside >= doorwayDepth;
    }

    /// <summary>
    /// E on her stoop ("Let yourself in", GraceDoorZone; also the walk check's press): with the break-ins on the
    /// door opens and stays open for Ace to walk through (Let In For); off, it is locked and a note says so.
    /// </summary>
    public void LetAceIn()
    {
        if (door == null) return;
        if (!BreakInsOn)
        {
            FoundLocked++;
            NightCycle.Note(LockedNote);
            Sfx.Play("night.door.locked", door.DoorwayPoint);
            return;
        }
        FindAce();
        if (aceT == null || !OnStoop(aceT.position)) return;
        letInUntil = Time.time + letInFor;
        LetIns++;
        Sfx.Play("night.door.open", door.DoorwayPoint);
        // Playtest 1 Nov: the door still opens while she's up (the risky way, by design); it says so, if it hasn't just now.
        if (ResidentUp) SayAtTheDoor(LightsOnLine);
    }

    // The way in: a trigger over the stoop and the doorway, so the interactor offers it wherever Ace stands
    // there (a zone, as the café's "Call it a night" is). Made while the night runs, never saved.
    void MakeTheWayIn()
    {
        if (wayIn != null || door == null) return;
        var go = new GameObject("Ace's way in at Grace's door (while the night runs)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        Vector3 outward = door.Outward;
        float depth = doorOutside + doorInside;
        go.transform.SetPositionAndRotation(door.DoorwayPoint + outward * (doorOutside - doorInside) * .5f, Quaternion.LookRotation(outward, Vector3.up));
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.1f, 0f);
        box.size = new Vector3(doorReach * 2f, 2.2f, depth);
        wayIn = go.AddComponent<GraceDoorZone>();
        wayIn.house = this;
    }

    void RemoveTheWayIn()
    {
        if (wayIn == null) return;
        if (Application.isPlaying) Destroy(wayIn.gameObject); else DestroyImmediate(wayIn.gameObject);
        wayIn = null;
    }

    void ReleaseDoor()
    {
        if (!holdingDoor || door == null) return;
        door.Release(this);
        holdingDoor = false;
    }

    // ------------------------------------------------------------------ her new house's doorways (16 Nov 2026)

    // Her new house stands off the street (Cell): her street door is the way in, her front door from inside the way out, and the
    // night's blink takes Ace between them. In: her street door open (E let him in), Ace walks through its plane. Out: her front
    // door opens as Ace comes up to it from inside (anyone's way out of a house; GraceAtHome holds it open for her on Thursdays),
    // and he walks into it. Her front door makes no night noise, as her street door never did (LetAceIn): Ace's own steps do.
    const float FrontDoorNear = 1.4f, FrontDoorInto = .3f, InsideTheDoor = 1.6f, OnTheStoop = 1.0f;
    // Her eyes pass it (EyesPass): it stands in her open doorway, between her on her step and her hall (home on a Thursday).
    const string FrontStopName = "Her front door's far side (made while playing: keeps Ace in the house if the blink can't run) " + EyesPass;
    Transform blinkTo;
    float frontHeldUntil;

    /// <summary>Her front door, from inside, opens for whoever comes to it: GraceAtHome holds it for her (Thursdays, home through
    /// it) a moment at a time, as Ace's coming up to it holds it for him.</summary>
    public void HoldFrontDoor(float seconds = .3f) => frontHeldUntil = Mathf.Max(frontHeldUntil, Time.time + seconds);

    // Her front door's leaves, from inside: open while Ace is at it, or while it's held for her (GraceAtHome, a moment at a time);
    // shut otherwise. Every frame of the night, whoever is about.
    void FrontDoorLeaves(bool aceAtIt)
    {
        GraceHomeDoor front = Door(GraceHomeDoor.Front);
        if (front == null) return;
        bool wanted = aceAtIt || Time.time < frontHeldUntil;
        if (wanted && front.Target < .5f) front.Open(.45f);
        else if (!wanted && front.Target > .5f) front.Shut(.8f);
    }

    void Doorways()
    {
        if (aceT == null) return;
        Vector3 p = aceT.position;
        GraceHomeDoor front = Door(GraceHomeDoor.Front);
        bool inside = InCell(p);
        Vector3 at = inside ? Plan(p) : Vector3.zero;
        var gap = FrontDoorGap;
        bool near = inside && at.z < GraceHomePlan.Up - .5f && at.x > gap.from - .4f && at.x < gap.to + .4f
                    && at.y > GraceHomePlan.D - FrontDoorNear;
        FrontDoorLeaves(near);
        if (NightCycle.Blinking) return;
        if (!inside)
        {
            if (door == null) return;
            float outside = door.Outside(p);
            if (door.OpenAmount > .5f && outside < .05f && InReach(p, outside)) GoIn();
            return;
        }
        bool into = near && at.x > gap.from + .1f && at.x < gap.to - .1f && at.y > GraceHomePlan.D - FrontDoorInto;
        if (into && (front == null || front.OpenAmount > .6f)) GoOut();
    }

    // Through her street door: just inside her front door in the house (far enough in that it isn't his way out yet), facing
    // in, her front door swinging shut behind him; the house view from the first frame of light.
    void GoIn()
    {
        float x = FrontDoorX;
        Vector3 inward = World(x, 0f) - World(x, 1f);
        PlaceBlinkMarker(World(x, GraceHomePlan.D - InsideTheDoor, 0f) + Vector3.up * AceLift(), inward);
        bool going = NightCycle.Through(blinkTo, () =>
        {
            BlinksIn++;
            GraceHomeDoor front = Door(GraceHomeDoor.Front);
            if (front != null) { front.SetNow(1f); front.Shut(.9f); }
            ReleaseDoor();
            letInUntil = 0f;
            if (!viewing) Enter();
            if (view != null) view.WarpToAce();
        });
        if (going) Debug.Log("[Grace's house] Through her front door: Ace goes into the house (the blink).");
    }

    // Through her front door from inside: on her stoop, facing the street, her street door shut behind him; the night's
    // follow view from the first frame of light.
    void GoOut()
    {
        if (door == null) return;
        Vector3 at = door.DoorwayPoint + door.Outward * OnTheStoop;
        if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out RaycastHit ground, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            at.y = ground.point.y;
        PlaceBlinkMarker(at + Vector3.up * AceLift(), door.Outward);
        bool going = NightCycle.Through(blinkTo, () =>
        {
            BlinksOut++;
            cameOut = true;   // on her stoop without having walked up to her door: it says nothing (DoorWords)
            GraceHomeDoor front = Door(GraceHomeDoor.Front);
            if (front != null) front.SetNow(0f);
            if (viewing) Leave();
            if (view != null) view.WarpToAce();
        });
        if (going) Debug.Log("[Grace's house] Through her front door: Ace comes out onto her stoop (the blink).");
    }

    // How far above the floor Ace's transform stands (StartLab's sum: the capsule's half height less its centre, and 3 cm).
    float AceLift() => ace != null ? ace.height * .5f - ace.center.y + .03f : 1.03f;

    void PlaceBlinkMarker(Vector3 at, Vector3 forward)
    {
        if (blinkTo == null)
            blinkTo = new GameObject("Through her front door (while the night runs)") { hideFlags = PlaySessionLeftovers.RuntimeFlags }.transform;
        forward.y = 0f;
        blinkTo.SetPositionAndRotation(at, Quaternion.LookRotation(forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward, Vector3.up));
    }

    // Across her front door's far side, a stop: if the blink can't run (no night), Ace stays in the house, never out over the void.
    void StopAtTheFrontDoor()
    {
        if (transform.Find(FrontStopName) != null) return;
        var stop = new GameObject(FrontStopName);
        stop.transform.SetParent(transform, false);
        var box = stop.AddComponent<BoxCollider>();
        var gap = FrontDoorGap;
        float x = (gap.from + gap.to) * .5f, width = gap.to - gap.from + .4f, y = GraceHomePlan.D + GraceHomePlan.ExtT + .1f;
        // This object's own space is (-x, z, y).
        box.center = new Vector3(-x, 1.5f, y);
        box.size = new Vector3(width, 3f, .2f);
    }

    // ------------------------------------------------------------------ her stairs

    // Walking down a flight, the capsule leaves the slope at the top: it is moved sideways, then gravity starts
    // from nothing. On her stairs only, a capsule that was on the flight last frame and is just off it now is put
    // back down on it (if it is within half a metre).
    void KeepToTheStairs(Vector3 local)
    {
        if (ace == null || !ace.enabled)
        {
            aceWasGrounded = false;
            aceOnStairs = false;
            return;
        }
        bool onStairs = local.x > stairsX.x && local.x < stairsX.y && local.z > stairsZ.x && local.z < stairsZ.y
                        && local.y > -.5f && local.y < firstFloorAt + 1.5f;
        aceOnStairs = onStairs;
        bool grounded = ace.isGrounded;
        if (onStairs && !grounded && aceWasGrounded && ace.velocity.y <= .05f)
        {
            float radius = ace.radius * Mathf.Abs(aceT.lossyScale.x);
            Vector3 centre = aceT.TransformPoint(ace.center);
            float half = Mathf.Max(0f, ace.height * .5f * Mathf.Abs(aceT.lossyScale.y) - radius);
            if (Physics.CapsuleCast(centre + Vector3.up * half, centre - Vector3.up * half, radius * .95f, Vector3.down,
                                    out RaycastHit hit, .5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                ace.Move(Vector3.down * (hit.distance + .01f));
                grounded = ace.isGrounded;
                StairCatches++;
            }
        }
        aceWasGrounded = grounded;
    }

    // ------------------------------------------------------------------ looking in

    void Enter()
    {
        viewing = true;
        upstairs = AceFeetLocalY() > firstFloorAt - .3f;
        if (view != null) view.EnterHouseView(houseYaw, housePitch, houseDistance);
        // Indoors the night's ambient goes down (CafeDaylight.indoorAmbient): the rooms are dark between her lamps.
        if (daylight == null) daylight = FindAnyObjectByType<CafeDaylight>();
        if (daylight != null) daylight.SetIndoors(true);
        NightSeeThrough seeThrough = NightWalk.Instance != null ? NightWalk.Instance.SeeThrough : null;
        if (seeThrough != null) seeThrough.Leave(house, true);
        // The shell: every renderer of the house but the rooms (and the lit panes the night added to it).
        shell.Clear();
        if (house != null && !cell)   // her new house stands off the street: nothing of her street front is round it
            foreach (Renderer r in house.GetComponentsInChildren<Renderer>(true))
                if (r != null && !r.transform.IsChildOf(transform)) shell.Add((r, r.shadowCastingMode));
        upstairsParts = firstFloor != null ? firstFloor.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>();
        foreach (Wall w in walls) Measure(w);
        foreach (Piece p in furniture) Measure(p);
        ShowTheStreet(true);
    }

    void Leave()
    {
        viewing = false;
        if (view != null) view.ExitHouseView();
        if (daylight != null) daylight.SetIndoors(false);
        HideShell(false);
        shell.Clear();
        foreach (Wall w in walls)
        {
            w.progress = 0f; w.down = false; w.clearFor = 0f;
            Apply(w);
        }
        foreach (Piece p in furniture)
        {
            if (p == null) continue;
            p.progress = 0f; p.down = false; p.clearFor = 0f;
            Apply(p);
        }
        foreach (Renderer r in new List<Renderer>(hideReasons.Keys)) SetHidden(r, ~0, false);
        hideReasons.Clear();
        castsAs.Clear();
        if (cell && Application.isPlaying) ShowTheStreet(false);
        if (tallCopies != null && !tallCopies.gameObject.activeSelf) tallCopies.gameObject.SetActive(true);
        // Only now, with everything shown as it was, may the night's see-through turn her house dotted again.
        NightSeeThrough seeThrough = NightWalk.Instance != null ? NightWalk.Instance.SeeThrough : null;
        if (seeThrough != null) seeThrough.Leave(house, false);
    }

    void Present()
    {
        bool overhead = view != null && view.OverheadShown;
        HideShell(overhead);
        // From above, of the street only what lies low (its houses would stand between the camera and Ace); in first person, all of it.
        if (tallCopies != null && tallCopies.gameObject.activeSelf == overhead) tallCopies.gameObject.SetActive(!overhead);
        float feet = AceFeetLocalY();
        if (!upstairs && feet > firstFloorAt - .3f) upstairs = true;
        else if (upstairs && feet < firstFloorAt - .5f) upstairs = false;
        foreach (Renderer r in upstairsParts) SetHidden(r, HiddenStorey, overhead && !upstairs);
        foreach (Renderer c in ceilings) SetHidden(c, HiddenCeiling, overhead);
        StepWalls(overhead);
        StepFurniture(overhead);
    }

    float AceFeetLocalY()
    {
        if (aceT == null) return 0f;
        Vector3 feet = view != null ? view.AceFeet : aceT.position;
        return transform.InverseTransformPoint(feet).y;
    }

    // The shell still casts its shadow while it is out of the way, so the moon doesn't pour in through a
    // missing roof; what never cast one is simply not drawn.
    void HideShell(bool hide)
    {
        if (hide == shellHidden && !hide) return;
        shellHidden = hide;
        foreach (var (r, mode) in shell)
        {
            if (r == null) continue;
            if (mode == ShadowCastingMode.Off) SetHidden(r, HiddenShell, hide);
            else r.shadowCastingMode = hide ? ShadowCastingMode.ShadowsOnly : mode;
        }
    }

    // A renderer can be hidden for more than one reason at once (its floor, its wall, the ceiling rule): it is
    // drawn again only once none of them holds. What casts a shadow goes on casting it while it's out of the camera's way (its
    // ceiling, the floor above): otherwise the moon pours into the rooms from above in the house view, and they read as lit where
    // her eyes find them dark (the QA read of 16 Nov: hard moonlight across her hall and dining room, none in first person).
    readonly Dictionary<Renderer, ShadowCastingMode> castsAs = new();

    void SetHidden(Renderer r, int reason, bool hide)
    {
        if (r == null) return;
        hideReasons.TryGetValue(r, out int mask);
        int next = hide ? mask | reason : mask & ~reason;
        bool hidden = next != 0;
        if (!castsAs.TryGetValue(r, out ShadowCastingMode mode))
        {
            if (!hidden) return;                 // never hidden by us, and not now
            castsAs[r] = mode = r.shadowCastingMode;   // as built: the first time it is hidden
        }
        if (next == 0) hideReasons.Remove(r); else hideReasons[r] = next;
        if (mode == ShadowCastingMode.Off || mode == ShadowCastingMode.ShadowsOnly)
        {
            if (r.forceRenderingOff != (hidden && mode == ShadowCastingMode.Off)) r.forceRenderingOff = hidden && mode == ShadowCastingMode.Off;
        }
        else
        {
            ShadowCastingMode want = hidden ? ShadowCastingMode.ShadowsOnly : mode;
            if (r.shadowCastingMode != want) r.shadowCastingMode = want;
            if (r.forceRenderingOff) r.forceRenderingOff = false;
        }
    }

    // Called while every wall stands as built (on the way in, before any has faded).
    void Measure(Wall w)
    {
        if (w.measured || w.upper == null) return;
        w.upperRenderer = w.upper.GetComponent<Renderer>();
        w.full = w.upperRenderer != null ? w.upperRenderer.bounds : new Bounds(w.upper.position, Vector3.zero);
        w.cutY = w.full.min.y;
        if (w.lower != null) w.full.Encapsulate(w.lower.bounds);
        w.measured = true;
    }

    // A wall comes down when it stands between the camera and Ace, and an outside wall also whenever the camera is
    // outside it, so the rooms read, as the café's do. It goes back up only once it has been clearly out of the
    // way for a moment, so it never flickers at the edge.
    void StepWalls(bool overhead)
    {
        float dt = Time.unscaledDeltaTime;
        Transform eyeT = view != null && view.isometricCamera != null ? view.isometricCamera.transform : null;
        Vector3 eye = eyeT != null ? eyeT.position : transform.position + Vector3.up * 20f;
        Vector3 feet = view != null ? view.AceFeet : aceT.position;
        int storey = upstairs ? 1 : 0;
        foreach (Wall w in walls)
        {
            if (w == null || w.upper == null) continue;
            Measure(w);
            bool mine = overhead && w.storey == storey;
            bool blocks = false;
            if (mine)
                blocks = BlocksAce(w.full, eye, feet)
                         || w.perimeter && Vector3.Dot(eye - w.full.center, transform.TransformDirection(w.outward)) > 0f;
            if (blocks) { w.down = true; w.clearFor = 0f; }
            else if (w.down)
            {
                w.clearFor += dt;
                if (!mine || w.clearFor >= riseDelay) w.down = false;
            }
            float target = w.down ? 1f : 0f;
            w.progress = !mine ? target : Mathf.MoveTowards(w.progress, target, dt / Mathf.Max(.01f, slideSeconds));
            Apply(w);
        }
    }

    static bool BlocksAce(Bounds wall, Vector3 eye, Vector3 feet) =>
        Blocks(wall, eye, feet + Vector3.up * .4f) || Blocks(wall, eye, feet + Vector3.up * 1f) || Blocks(wall, eye, feet + Vector3.up * 1.7f);

    // A piece of furniture fades when it stands between the camera and any of three points on Ace's capsule (a fifth, half
    // and most of its height: crouched, 0.2, 0.5 and 0.85 m), on Ace's floor, and comes back once it has been clearly out of
    // the way for a moment, as the walls do. Its foot stays solid (FurnitureFoot), so it still stands on the floor.
    const float FurnitureFoot = .06f, FurnitureFeather = .30f;

    void StepFurniture(bool overhead)
    {
        if (furniture.Length == 0) return;
        float dt = Time.unscaledDeltaTime;
        Transform eyeT = view != null && view.isometricCamera != null ? view.isometricCamera.transform : null;
        Vector3 eye = eyeT != null ? eyeT.position : transform.position + Vector3.up * 20f;
        Vector3 feet = view != null ? view.AceFeet : aceT.position;
        float tall = ace != null ? ace.height * Mathf.Abs(aceT.lossyScale.y) : 2f;
        int storey = upstairs ? 1 : 0;
        foreach (Piece p in furniture)
        {
            if (p == null || p.parts.Length == 0) continue;
            Measure(p);
            bool mine = overhead && p.measured && p.storey == storey;
            // Her stairs stand as built while Ace is on them (their own bounds hold him then: they'd turn to a ghost under his feet).
            if (mine && aceOnStairs && p.name == StairsPiece) mine = false;
            bool blocks = mine && (Blocks(p.full, eye, feet + Vector3.up * tall * .2f) || Blocks(p.full, eye, feet + Vector3.up * tall * .5f)
                                   || Blocks(p.full, eye, feet + Vector3.up * tall * .85f));
            if (blocks) { p.down = true; p.clearFor = 0f; }
            else if (p.down)
            {
                p.clearFor += dt;
                if (!mine || p.clearFor >= riseDelay) p.down = false;
            }
            float target = p.down ? 1f : 0f;
            p.progress = !mine ? target : Mathf.MoveTowards(p.progress, target, dt / Mathf.Max(.01f, slideSeconds));
            Apply(p);
        }
    }

    /// <summary>How many pieces of her furniture are faded now (checks).</summary>
    public int FurnitureFaded
    {
        get
        {
            int n = 0;
            foreach (Piece p in furniture) if (p != null && p.worn) n++;
            return n;
        }
    }

    /// <summary>Whether the piece of furniture with this name is faded now (checks).</summary>
    public bool Faded(string pieceName)
    {
        foreach (Piece p in furniture) if (p != null && p.name == pieceName) return p.worn;
        return false;
    }

    // Measured while it stands as built (on the way in): the piece and what stands on it that is there now (her slept-in
    // quilt only while she's in bed: the bed's own bounds hold it anyway).
    void Measure(Piece p)
    {
        if (p.measured) return;
        bool any = false;
        foreach (Renderer r in p.parts)
        {
            if (r == null || !r.gameObject.activeInHierarchy) continue;
            if (!any) { p.full = r.bounds; any = true; }
            else p.full.Encapsulate(r.bounds);
        }
        p.measured = any;
        p.floorY = any ? p.full.min.y : 0f;
    }

    void Apply(Piece p)
    {
        if (!p.measured) return;
        bool down = p.progress > 0f;
        if (down && !p.worn)
        {
            p.worn = true;
            foreach (Renderer r in p.parts) SeeThroughMaterials.Wear(r);
        }
        else if (!down && p.worn)
        {
            p.worn = false;
            foreach (Renderer r in p.parts) SeeThroughMaterials.TakeOff(r);
        }
        if (!p.worn) return;
        p.keep = Mathf.Lerp(1f, ghost, Mathf.SmoothStep(0f, 1f, p.progress));
        float from = p.floorY + FurnitureFoot, to = from + FurnitureFeather;
        foreach (Renderer r in p.parts) SeeThroughMaterials.Show(r, p.keep, from, to);
    }

    static bool Blocks(Bounds wall, Vector3 eye, Vector3 target)
    {
        Vector3 d = target - eye;
        float length = d.magnitude;
        return length > .01f && wall.IntersectRay(new Ray(eye, d / length), out float hit) && hit < length - .15f;
    }

    // The part above the cut fades to a ghost (the dither shader's dots, feathered up from the cut), and what
    // hangs on the wall fades with it at the same dots: nothing moves, nothing pops. A part whose material
    // can't be copied hides instead (SeeThroughMaterials).
    void Apply(Wall w)
    {
        if (w.upper == null || !w.measured) return;
        bool down = w.progress > 0f;
        w.keep = down ? Mathf.Lerp(1f, ghost, Mathf.SmoothStep(0f, 1f, w.progress)) : 1f;
        if (down && !w.worn)
        {
            w.worn = true;
            SeeThroughMaterials.Wear(w.upperRenderer);
            foreach (Renderer r in w.hanging) SeeThroughMaterials.Wear(r);
        }
        else if (!down && w.worn)
        {
            w.worn = false;
            SeeThroughMaterials.TakeOff(w.upperRenderer);
            foreach (Renderer r in w.hanging) SeeThroughMaterials.TakeOff(r);
        }
        if (!w.worn) return;
        float from = w.cutY, to = w.cutY + feather;
        SeeThroughMaterials.Show(w.upperRenderer, w.keep, from, to);
        // What hangs in the wall fades with it, its glass too (a pane above the cut: her front door's etched lights, a window's).
        foreach (Renderer r in w.hanging) SeeThroughMaterials.Show(r, w.keep, from, to, fadeGlass: true);
    }

    // ------------------------------------------------------------------ the lab

    // Fixit Fidget > Night > Break-ins - Play the night at Grace's door (lab): the night has begun; switch the
    // break-ins on and stand Ace on the pavement in front of her stoop, facing her door.
    void StartLab(NightWalk night)
    {
        labStarted = true;
        int request = labRequest;
        labRequest = 0;
        night.breakIns = true;
        FindAce();
        if (door == null || aceT == null)
        {
            Debug.LogWarning("[Break-ins] The lab couldn't put Ace at Grace's door (no door or no Ace).");
            return;
        }
        Vector3 at = door.DoorwayPoint + door.Outward * 2.4f;
        if (Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            at.y = ground.point.y;
        float lift = ace != null ? ace.height * .5f - ace.center.y + .03f : 1.03f;
        bool wasOn = ace != null && ace.enabled;
        if (ace != null) ace.enabled = false;
        aceT.SetPositionAndRotation(at + Vector3.up * lift, Quaternion.LookRotation(-door.Outward, Vector3.up));
        if (ace != null) ace.enabled = wasOn;
        if (view != null)
        {
            // Start looking from the street, behind Ace, straight at her door.
            view.FollowAce(false);
            view.FollowAce(true);
            Vector3 f = -door.Outward;
            view.OrbitTo(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 50f, 26f);
        }
        // The walk check walks every room at a run: she's out tonight (chunk C), so nobody sees or hears it.
        if (request == 2 && resident != null) resident.OutAllNight("the walk check: nobody home, so Ace can walk every room");
        if (request == 2 && GetComponent<GraceHouseWalkCheck>() == null) gameObject.AddComponent<GraceHouseWalkCheck>();
        Debug.Log($"[Break-ins] Lab: the night at Grace's door, 12 West Street (the break-ins are on). Walk in: her door opens for Ace. " +
                  $"{(request == 2 ? "The walk check drives Ace round the house by itself: leave the mouse and keyboard alone." : "")}");
    }
}
