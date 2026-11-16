using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// ---------------------------------------------------------------------------
// CHAPTER 0: THE CART (10 Nov 2026, the spine's first cut; rebuilt 14 Nov 2026 to storyboard 1, step 3)
//
// His words, 14 Nov, on the first cut: "the idea was to start of on a cart, not a counter thats right infront of the cafe
// that youll end up getting". Storyboard 1, which he approved the same evening ("i love it all, lets continue"): Ace's
// barrow at the foot of the zebra across the street from the shut shop; one morning, played once; the keys at dusk.
// The spec this builds: claude/cart-morning-spec-2026-11-14.md.
//
// THIS FILE IS THE SET: where everything stands, and how the café's own stations are seated on the barrow.
// CartChapter.Morning.cs is the morning's order: the push, the opening, who comes, the scout, the contract, dusk, the door.
//
// THE STREET, AS MEASURED (Fixit Fidget > Cart > Cart 0, 14 Nov 21:47; Logs/Cart/site-2026-11-14_214719). Outside the café
// nothing can be stood on: no collider, no walkable floor. The street is a picture by day. So the set brings its own:
//   GROUND    the south pavement (z -13.40 to -10.94, top y -0.02) and the car park's edge behind it (top y 0.00); at dusk,
//             the zebra's strip of road (y -0.18) and the north pavement up to the café's own apron (OpenTheCrossing)
//   FENCES    Ace's yard (x -5.6 to 4.4, z -14.95 to -11.1), the barrow and four bollards solid in it
//   FLOOR     a walkable strip of pavement for the morning's people, made as the scene comes in and taken away with it
// CARS do drive the street between the cart and the shop (the morning's photos: two or three in most of them). The morning's
// people cross as the café's do, waiting at the kerb for a gap (NpcJourney, the zebra's own crossing). For Ace, at dusk, the
// zebra is held (OpenTheCrossing): every car stops short of it from the moment the shop opens until he is at his door.
//
// THE CART IS STILL THE CAFÉ'S OWN COUNTER. Nothing here is a second way to play: the till's queue, the intake tray, the
// repair mat with its tools and its close-up, and the machine's coffee slot are the café's own objects (the scene's groups
// "02 - intake and queue", "03 - repair work area", "04 - drinks work area"), each moved as one rigid piece onto the kit's
// seats (AceCart) and set at the barrow's top (1.01 m, the kit's 0.92 at the people's scale: the café's bench's own height;
// its counter is 1.09, its machine's base 0.99). Ace faces north here, at the shop, so the till and the bench turn half round and the machine does not (the café's
// stands on the back wall). What is DRAWN changes: the tray is the basket, the six-nozzle machine is the lever machine with
// the coffee slot's cup pad under its group and its paddle on its lever, the café's own stacked cups stand on the top.
// Nothing is saved in the scene and nothing has to be put back: the chapter ends by reloading the scene.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed partial class CartChapter : MonoBehaviour
{
    public static CartChapter Instance { get; private set; }
    /// <summary>The cart is out in this scene (the stations are on the barrow).</summary>
    public static bool Active => Instance != null;

    // ---- the street (world metres; Cart 0's plan) ----
    public const float PavementY = -.02f, CarParkY = 0f, RoadY = -.18f;
    /// <summary>The south kerb, the pavement's back edge (the car park's asphalt begins), the bollards' line, the north kerb and
    /// the edge of the café's own apron.</summary>
    public const float KerbZ = -10.94f, PavementBackZ = -13.40f, BollardZ = -13.55f, NorthKerbZ = -5.05f, ApronZ = -4f;
    /// <summary>The car park's bollards, west to east. The one 2.6 m gap is between -2.01 and 0.59: its pedestrian gate.</summary>
    public static readonly float[] Bollards = { -6.21f, -3.81f, -2.01f, .59f, 2.39f, 4.69f, 6.19f };
    /// <summary>The zebra's stripes.</summary>
    public const float ZebraWest = -1f, ZebraEast = 1.4f, ZebraX = .2f;

    /// <summary>The pitch: the barrow's middle, on the pavement, in the middle of the car park's gate (the 2.6 m between two
    /// bollards: its 2.42 m top fills it) and at the foot of the zebra, 13 m from the shop's door. (Steps 1 and 2 photographed it a metre west on bollards read off a perspective photo: the one
    /// at -2.01 stood against the cart's back, between Ace and his bench.)</summary>
    public static readonly Vector3 Pitch = new Vector3(-.71f, PavementY, -12.95f);
    /// <summary>Ace's yard: what his fences keep him in by day. South of the bollards it is a metre and a half deep: he
    /// walks round his barrow's handle end through the gap between the bollards at 0.59 and 2.39 and along behind their
    /// line to his place (his body is 0.77 m across as the game runs it; the yard was measured for a metre). The two parking
    /// bays behind it stay empty (CafeArrivals).</summary>
    public const float YardWest = -5.6f, YardEast = 4.4f, YardSouth = -14.95f, YardNorth = -11.1f;
    /// <summary>Where the morning's people step off their walk and onto the walkable strip, and where they leave it: the
    /// zebra's landing, behind the queue.</summary>
    public static readonly Vector3 Gate = new Vector3(ZebraX, PavementY + .08f, -11.34f);
    /// <summary>The walkable strip (the pavement between the avenues' corners).</summary>
    public const float StripWest = -9.2f, StripEast = 9.8f;
    /// <summary>Where the scout stands and watches: past the end of the queue, by the kerb.</summary>
    public static readonly Vector3 ScoutWatches = new Vector3(2.75f, PavementY, -11.62f);

    /// <summary>The shop's block: the middle of the pavement along either side of the building (its walls are at 7.5; the
    /// kerbs at -9.5 and 10.2), how far up it a walk begins (the building hides it from the cart, and from over the cart
    /// unless the view is turned or steep), and the pavement behind the building, which nothing in this chapter can see.</summary>
    public const float SidePavementX = 8.6f, SideStartZ = 7f, BehindTheShopZ = 19.4f;

    /// <summary>
    /// The morning's way over, as everyone walks it: from beside the shop (far: from behind it), round its corner, along its
    /// front and over the zebra to its south landing. side: -1 its west side, 1 its east. lane: how far east of the zebra's
    /// middle they keep. The last three steps are kerb to kerb.
    /// </summary>
    public static Vector3[] WayOver(float side, bool far, float lane = 0f)
    {
        side = side < 0f ? -1f : 1f;
        float zx = ZebraX + lane;
        var points = new List<Vector3>();
        if (far)
        {
            points.Add(new Vector3(side * 3.5f, PavementY, BehindTheShopZ));
            points.Add(new Vector3(side * SidePavementX, PavementY, BehindTheShopZ));
        }
        else points.Add(new Vector3(side * SidePavementX, PavementY, SideStartZ));
        points.Add(new Vector3(side * SidePavementX, PavementY, -3.6f));
        points.Add(new Vector3(side * 7.8f, PavementY, -4.45f));
        points.Add(new Vector3(zx + side * .7f, PavementY, -4.6f));
        points.Add(new Vector3(zx, PavementY, NorthKerbZ));
        points.Add(new Vector3(zx, RoadY, NorthKerbZ - .25f));
        points.Add(new Vector3(zx, RoadY, KerbZ + .24f));
        points.Add(new Vector3(zx, PavementY, KerbZ - .01f));
        return points.ToArray();
    }

    /// <summary>
    /// Whether someone standing at a place would be in the picture now: inside the frame, with nothing solid between the
    /// camera and them (their shins or their head). Nobody of the morning's begins a walk where this is true (CafeArrivals,
    /// the scout): people come round a corner, they do not appear.
    /// </summary>
    public static bool InThePicture(Vector3 feet)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 eye = cam.transform.position;
        for (int i = 0; i < 2; i++)
        {
            Vector3 point = feet + Vector3.up * (i == 0 ? .3f : 1.65f);
            Vector3 seen = cam.WorldToViewportPoint(point);
            if (seen.z <= 0f || seen.x < -.04f || seen.x > 1.04f || seen.y < -.04f || seen.y > 1.04f) continue;
            if (!Physics.Linecast(eye, point, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
        }
        return false;
    }

    /// <summary>A way over whose first step nobody is looking at: from beside the shop on the side asked for, else its other
    /// side, else from behind it.</summary>
    public static Vector3[] WayOverUnseen(float side, float lane = 0f)
    {
        Vector3[] way = WayOver(side, false, lane);
        if (!InThePicture(way[0])) return way;
        way = WayOver(-side, false, lane);
        if (!InThePicture(way[0])) return way;
        return WayOver(side, true, lane);
    }

    /// <summary>The overhead view on the cart: from over the car park, looking north across the cart at the shop. What it looks
    /// at, how close and how far it may come, its tilt (storyboard 1: "about 32° down so the shop's door stays in frame"; the
    /// café's own lowest is 38) and how far either side of north it may turn.</summary>
    public static readonly Vector3 ViewFocus = new Vector3(Pitch.x + .45f, .85f, Pitch.z + 1.3f);
    public const float ViewNear = 7f, ViewFar = 19f, ViewDistance = 10.8f, ViewPitch = 32f, ViewLowestPitch = 26f, ViewYaw = 0f, ViewArc = 48f;

    /// <summary>The morning on the clock, and how long the clock takes over it (real seconds). The clock never closes a cart's
    /// morning (DayClock): the work being done brings the scout. Twenty-five minutes for five hours is a dawn that lasts the
    /// first coffee and a full morning's light by the rush.</summary>
    public const float Opens = 7f, Closes = 12f, MorningSeconds = 1500f;

    const string CafeRoot = "ACE'S CAFE - layout study 02";
    const string IntakeGroup = "02 - intake and queue", BenchGroup = "03 - repair work area", DrinksGroup = "04 - drinks work area";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        days.Clear();
    }

    // As the scene comes in, after every Awake and before any Start (and again after a reload: TitleScreen runs these hooks
    // again). The save has been read by then (SaveManager.Awake), so the chapter is known.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OnSceneLoaded()
    {
        if (!Application.isPlaying || !Spine.OnCart || Instance != null) return;
        // Under the start screen the scene is the title's picture: Ace's, the café the game is about (as it has always shown,
        // a new game's too). The cart is laid out by the reload that leaves the title (New Game, or Continue on a cart save).
        if (TitleScreen.ShouldShow) return;
        if (GameObject.Find(CafeRoot) == null || FindAnyObjectByType<CounterQueue>() == null)
        {
            Debug.LogWarning("[Cart] This scene isn't the café's (no \"" + CafeRoot + "\"): the cart chapter can't be laid out here.");
            return;
        }
        new GameObject("The cart (chapter 0, while playing)").AddComponent<CartChapter>();
    }

    // ---- what the labs read ----
    /// <summary>What couldn't be found or moved as the cart was laid out ("" when everything was).</summary>
    public string Problems { get; private set; } = "";
    /// <summary>How many of the three station groups were seated on the barrow.</summary>
    public int GroupsMoved { get; private set; }
    /// <summary>How many things of the café's and the street's were put away for the morning.</summary>
    public int PutAway { get; private set; }
    /// <summary>The barrow's set (null if its prefab is missing: Fixit Fidget > Cart > Cart 3).</summary>
    public AceCart Cart { get; private set; }
    /// <summary>The shut shop's set (null if its prefab is missing: Fixit Fidget > Cart > Shop 2).</summary>
    public ShutShop Shop { get; private set; }
    public Transform CartBody => Cart != null ? Cart.transform : null;
    public Transform ShopFront => Shop != null ? Shop.transform : null;
    /// <summary>The walkable strip was made and added (the morning's people can stand at the cart).</summary>
    public bool FloorLaid { get; private set; }
    /// <summary>16 Nov 2026 (round 1b): the repair stage's mat as found on the barrow ("" when none was), how far the stage was
    /// raised to rest it on the boards (m), and its underside over the boards now (m; NaN when no mat was found).</summary>
    public string MatName { get; private set; } = "";
    public float MatRaised { get; private set; }
    public float MatOverBoards { get; private set; } = float.NaN;

    /// <summary>The mat's underside over the barrow's boards (m): a millimetre, so no two faces lie in one plane.</summary>
    public const float MatClear = .001f;
    const float MatFlatUnder = .03f;      // a mat is under 3 cm thick...
    const float MatWideFrom = .12f;       // ...and at least 0.12 m² on plan (the tool rest, the trays and the glass are under that)
    const float MatRaiseAtMost = .05f;    // further than this and what was found is not the mat: nothing is moved

    readonly List<string> problems = new List<string>();
    Transform cafe;
    NavMeshDataInstance floor;
    int morningSeen = -1;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        GameObject root = GameObject.Find(CafeRoot);
        cafe = root != null ? root.transform : null;
        Guarded("the barrow", StandTheCart);
        Guarded("the ground", LayTheGround);
        Guarded("the walkable strip", LayTheFloor);
        Guarded("the stations", SeatTheStations);
        Guarded("the shut shop", ShutTheShop);
        Guarded("the street", QuietTheStreet);
        Guarded("the ways in", SetTheWalks);
        Guarded("the clock", SetTheMorning);
        Guarded("Ace", PlaceAce);
        Physics.SyncTransforms();
        Guarded("the morning", BeginTheMorning);
        Problems = string.Join("; ", problems);
        Debug.Log($"[Cart] The cart is out on its pitch {Pitch}: {GroupsMoved} of 3 station groups seated on it, {PutAway} things put away, the walkable strip " +
                  (FloorLaid ? "laid" : "NOT laid") + (Problems.Length > 0 ? ". NOT RIGHT: " + Problems : "."));
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        if (floor.valid) NavMesh.RemoveNavMeshData(floor);
        if (held != null) StreetLife.RemoveRoadBlock(held);
        held = null;
        CafeArrivals.SkipPoint = null;
    }

    void Guarded(string what, System.Action step)
    {
        try { step(); }
        catch (System.Exception e)
        {
            problems.Add(what + " (" + e.Message + ")");
            Debug.LogException(e);
        }
    }

    // ------------------------------------------------------------------ the barrow

    void StandTheCart()
    {
        Cart = AceCart.Stand(transform, Pitch);
        if (Cart == null) problems.Add("no cart set in Resources/" + AceCart.ResourcePath + " (Fixit Fidget > Cart > Cart 3)");
    }

    // ------------------------------------------------------------------ the ground and the fences

    Transform ground, crossing;
    Collider kerbFence;

    // What Ace stands on, and what keeps him at his cart. None of it is drawn.
    void LayTheGround()
    {
        ground = new GameObject("Ground and fences (the cart's)").transform;
        ground.SetParent(transform, false);
        // The pavement and the car park's edge, each a slab whose top is the street's own.
        Slab("Pavement", StripWest - .4f, StripEast + .4f, PavementBackZ, KerbZ, PavementY);
        Slab("Car park edge", StripWest - .4f, StripEast + .4f, -17f, PavementBackZ, CarParkY);
        // Ace's yard.
        Wall("Fence, west", YardWest - .1f, YardWest, YardSouth, YardNorth);
        Wall("Fence, east", YardEast, YardEast + .1f, YardSouth, YardNorth);
        Wall("Fence, south", YardWest, YardEast, YardSouth - .1f, YardSouth);
        kerbFence = Wall("Fence, the kerb", YardWest, YardEast, YardNorth, YardNorth + .1f);
        // The bollards in it, and the car park's lamp post at its east end.
        foreach (float x in Bollards)
            if (x > YardWest && x < YardEast) Post("Bollard", x, BollardZ, .1f, .9f);
        Post("Lamp post", 3.9f, -13.73f, .2f, 3f);
    }

    Collider Slab(string name, float x0, float x1, float z0, float z1, float top)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ground, false);
        go.transform.position = new Vector3((x0 + x1) * .5f, top - .25f, (z0 + z1) * .5f);
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(Mathf.Abs(x1 - x0), .5f, Mathf.Abs(z1 - z0));
        return box;
    }

    Collider Wall(string name, float x0, float x1, float z0, float z1)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ground, false);
        go.transform.position = new Vector3((x0 + x1) * .5f, 1.4f, (z0 + z1) * .5f);
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(Mathf.Abs(x1 - x0), 3.4f, Mathf.Abs(z1 - z0));
        return box;
    }

    void Post(string name, float x, float z, float radius, float height)
    {
        var go = new GameObject(name);
        go.transform.SetParent(ground, false);
        go.transform.position = new Vector3(x, height * .5f, z);
        CapsuleCollider post = go.AddComponent<CapsuleCollider>();
        post.radius = radius;
        post.height = Mathf.Max(height, radius * 2f);
    }

    /// <summary>
    /// Dusk, the keys in his hand (storyboard 1, frame 9: "he crosses the zebra"): the kerb's fence opens along the crossing,
    /// the road under it and the north pavement beyond can be stood on, a fence either side keeps him on the stripes, and the
    /// café's own wall along its apron's street edge stands aside. The apron and its side walls are the café's, as by day.
    /// </summary>
    public void OpenTheCrossing()
    {
        if (crossing != null || ground == null) return;
        crossing = new GameObject("The crossing (open at dusk)").transform;
        crossing.SetParent(ground, false);
        float west = ZebraWest - .35f, east = ZebraEast + .35f;
        Transform was = ground;
        ground = crossing;
        Slab("Road under the zebra", west, east, KerbZ, NorthKerbZ, RoadY);
        Slab("North pavement", west, east, NorthKerbZ, ApronZ, PavementY);
        Wall("Fence, zebra west", west - .1f, west, YardNorth, ApronZ);
        Wall("Fence, zebra east", east, east + .1f, YardNorth, ApronZ);
        // The kerb's fence, in two, either side of the crossing.
        Wall("Fence, the kerb (west of the zebra)", YardWest, west, YardNorth, YardNorth + .1f);
        Wall("Fence, the kerb (east of the zebra)", east, YardEast, YardNorth, YardNorth + .1f);
        ground = was;
        if (kerbFence != null) kerbFence.enabled = false;
        // The café's own invisible wall along the apron's street edge (it keeps Ace on the apron by day).
        int aside = 0;
        if (cafe != null)
            foreach (BoxCollider box in cafe.GetComponentsInChildren<BoxCollider>())
            {
                if (box == null || !box.enabled || box.isTrigger) continue;
                Bounds b = box.bounds;
                if (b.size.x > 10f && b.size.z < .4f && Mathf.Abs(b.center.z - ApronZ) < .2f && b.size.y > 2f) { box.enabled = false; aside++; }
            }
        Physics.SyncTransforms();
        // The cars stop short of the zebra from here (the crossing's own measure): a road block of the street's, held active.
        // One already on the stripes drives off them; nobody is ever stopped on a crossing.
        if (held == null)
            held = StreetLife.AddRoadBlock(new Vector3(ZebraX, RoadY, (KerbZ + NorthKerbZ) * .5f), new Vector2((ZebraEast - ZebraWest) * .5f, (NorthKerbZ - KerbZ) * .5f - .15f),
                                           0f, true, true, true, "Ace crossing to his shop (the cart's keys)");
        Debug.Log($"[Cart] The crossing is open: the zebra's road and the north pavement can be stood on; {aside} of the apron's street walls stood aside; the cars are held short of it.");
    }

    StreetLife.RoadBlock held;
    /// <summary>The zebra is held for Ace: cars stop short of it (dusk).</summary>
    public bool CarsHeld => held != null && held.active;

    /// <summary>The crossing is open (dusk).</summary>
    public bool CrossingOpen => crossing != null;

    // ------------------------------------------------------------------ the walkable strip

    // The café's walkable floor ends at its apron (z -3.56). The morning's people need one at the cart: the pavement, from
    // corner to corner, built for the customers' own agent as the scene comes in (the barrow and Ace carve their holes in it).
    void LayTheFloor()
    {
        int agent = 0;
        float radius = .5f;
        for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
        {
            NavMeshBuildSettings each = NavMesh.GetSettingsByIndex(i);
            if (NavMesh.GetSettingsNameFromID(each.agentTypeID) == "Cafe NPC") { agent = each.agentTypeID; radius = each.agentRadius; }
        }
        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(agent);
        if (settings.agentTypeID == -1) { problems.Add("no walkable strip (the agent type is unknown)"); return; }
        settings.overrideVoxelSize = true;
        settings.voxelSize = .08f;   // the café's own floor is built at 8 cm
        // The builder keeps an agent's radius back from an open edge, so the slab it reads is that much bigger than the strip.
        float margin = radius + .1f;
        var centre = new Vector3((StripWest + StripEast) * .5f, PavementY - .05f, (PavementBackZ + KerbZ) * .5f);
        var size = new Vector3(StripEast - StripWest + margin * 2f, .1f, KerbZ - PavementBackZ + margin * 2f - .1f);
        var sources = new List<NavMeshBuildSource>
        {
            new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = size, transform = Matrix4x4.TRS(centre, Quaternion.identity, Vector3.one), area = 0 },
        };
        var bounds = new Bounds(centre, size + new Vector3(2f, 4f, 2f));
        NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data == null) { problems.Add("no walkable strip (it could not be built)"); return; }
        data.name = "The cart's pavement";
        floor = NavMesh.AddNavMeshData(data);
        FloorLaid = floor.valid;
        if (!FloorLaid) problems.Add("no walkable strip (it could not be added)");
    }

    // ------------------------------------------------------------------ the stations, onto the barrow

    /// <summary>The café's Coffee slot, seated on the lever machine (null when it could not be found).</summary>
    public BeverageSlot CoffeeSlot { get; private set; }

    void SeatTheStations()
    {
        if (cafe == null) { problems.Add("no café root"); return; }
        if (Cart == null) return;
        Vector3 at = Cart.transform.position;
        float top = Cart.SeatStage != null ? Cart.SeatStage.position.y : at.y + AceCart.Top;
        Vector3 aceStands = Cart.StandAce != null ? Cart.StandAce.position : at + new Vector3(0f, 0f, -.92f);
        aceStands.y = CarParkY;

        // THE TILL AND ITS QUEUE: turned half round (Ace faces the shop here), its counter's middle at the tin, lowered to the
        // top; then its plain points placed again.
        Transform intake = cafe.Find(IntakeGroup);
        if (intake == null) problems.Add("no \"" + IntakeGroup + "\"");
        else
        {
            Transform counter = intake.Find("Counter");
            Vector3 origin = counter != null ? counter.position : intake.position;
            intake.RotateAround(origin, Vector3.up, 180f);
            float tillX = Cart.Tin != null ? Cart.Tin.position.x - .1f : at.x + .1f;
            // The café's counter is a metre-high box, its stone top at 1.09: the same box with its top at the barrow's.
            intake.position += new Vector3(tillX, origin.y - (1.09f - top), at.z) - origin;
            GroupsMoved++;
            if (counter != null)
            {
                // Four metres of stone become the barrow's 2.2 (its reach-over trigger shrinks with it); its own solid box
                // goes (the barrow's is the solid thing), and a ledge on the top is what the crosshair finds.
                Vector3 scale = counter.localScale;
                counter.localScale = new Vector3(scale.x * (AceCart.Length / 4f), scale.y, scale.z);
                foreach (BoxCollider box in counter.GetComponents<BoxCollider>()) if (!box.isTrigger) box.enabled = false;
                // Its own sliver of trigger over the stone top ("reach over the stone top") would lie over the whole of the
                // barrow's top, a centimetre up, the mat and the basket included: with a device in hand a crosshair on the mat
                // would find the till ("Put it back") before the bench ("Set down"). The till's ledge below is its place here.
                foreach (Collider over in counter.GetComponentsInChildren<Collider>())
                    if (over != null && over.isTrigger && over.transform != counter) over.enabled = false;
                Transform stand = counter.Find("CounterStandPoint");
                if (stand != null) stand.position = new Vector3(tillX, aceStands.y, aceStands.z);
                Ledge(counter, "Till ledge (the cart's, collider)", new Vector3(tillX, top, at.z), .7f, AceCart.Depth);
            }
            // One basket: the first tray is its floor; the others that Day 1 uses share its place and never fill (a cart's
            // repairs come one at a time: Morning), and every tray's own model is put away (the basket is drawn instead).
            Vector3 basket = Cart.SeatDevice != null ? Cart.SeatDevice.position : new Vector3(at.x - .06f, top + .013f, at.z + .22f);
            foreach (string shelf in new[] { "IntakeShelf/Shelf_0", "IntakeShelf/Shelf_1", "IntakeShelf/Shelf_3" }) Place(intake, shelf, basket);
            for (int i = 0; i < 5; i++) Hide(intake.Find("IntakeShelf/Shelf_" + i));
            Transform[] guests = Cart.StandGuests;
            for (int i = 0; i < 3; i++)
            {
                Vector3 place = i < guests.Length && guests[i] != null ? guests[i].position : at + new Vector3(.2f + .75f * i, 0f, 1f);
                place.y = PavementY;
                Place(intake, "CounterQueue/Slot" + i, place);
            }
        }

        // THE REPAIR MAT: turned half round about its own middle and set on the barrow's mat seat (the mat, its tools, its
        // trays, its slots and its close-up camera, as one piece).
        Transform bench = cafe.Find(BenchGroup);
        if (bench == null) problems.Add("no \"" + BenchGroup + "\"");
        else
        {
            Transform mat = bench.Find("Workbench/InspectRig/InspectPoint");
            Vector3 origin = mat != null ? mat.position : bench.position + new Vector3(-.83f, .51f, -.1f);
            Vector3 seat = Cart.SeatStage != null ? Cart.SeatStage.position : new Vector3(at.x - .64f, top, at.z - .05f);
            bench.RotateAround(origin, Vector3.up, 180f);
            bench.position += seat - origin;
            GroupsMoved++;
            RestTheMatOnTheBoards(bench, top);
            Transform workbench = bench.Find("Workbench");
            if (workbench != null)
            {
                foreach (BoxCollider box in workbench.GetComponents<BoxCollider>()) if (!box.isTrigger) box.enabled = false;
                // (Its three metres of solid bench go; under the mat a ledge is what a crosshair with a device in hand finds.)
                Ledge(workbench, "Bench ledge (the cart's, collider)", new Vector3(seat.x, top, seat.z), .72f, .58f);
            }
            Place(bench, "Workbench/StandPoint", new Vector3(seat.x, aceStands.y, aceStands.z));
            // No thrift find on a cart: its little shelf is put away (its find comes with the café's Day 1).
            Transform thrift = bench.Find("Thrift shelf (the side project)");
            Hide(thrift);
            if (thrift != null)
            {
                foreach (Collider c in thrift.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (ThriftShelf shelf in thrift.GetComponentsInChildren<ThriftShelf>(true)) shelf.enabled = false;
            }
        }

        // THE MACHINE: the café's faces Ace as it is. Its Coffee slot's cup point goes under the lever machine's group, and
        // everything else of it is put where the barrow has it, or away.
        Transform drinks = cafe.Find(DrinksGroup);
        if (drinks == null) problems.Add("no \"" + DrinksGroup + "\"");
        else SeatTheMachine(drinks, top, aceStands);
    }

    // 16 Nov 2026 (round 1b): THE MAT RESTS ON THE BOARDS. The barrow's seat is where a device rests (InspectPoint), and in the café
    // that point is the top of the mat, which lies on the bench. Seated by that point on the barrow's boards, the mat's top came
    // level with the wood and the two tore through each other in every close-up on the cart: brown rags of board across the blue
    // mat, in the game's first repair (the cart's lab's photos from 15 Nov on; the café's mat was always whole). The mat is found
    // as what it is, the widest flat thing on the stage, and the whole stage (the mat, its tools, its trays, its slots and its
    // close-up camera, as one piece) is raised until the mat's underside is MatClear over the boards. The device then rests on the
    // mat, as in the café. What it found and did is kept for the cart's lab; a stage with no mat is a problem the lab reports.
    void RestTheMatOnTheBoards(Transform bench, float boards)
    {
        Transform rig = bench.Find("Workbench/InspectRig");
        Renderer mat = null;
        float widest = 0f;
        foreach (Renderer drawn in (rig != null ? rig : bench).GetComponentsInChildren<Renderer>(false))
        {
            if (drawn == null || !drawn.enabled) continue;
            Bounds box = drawn.bounds;
            float onPlan = box.size.x * box.size.z;
            if (box.size.y > MatFlatUnder || onPlan < MatWideFrom || onPlan <= widest) continue;
            widest = onPlan;
            mat = drawn;
        }
        if (mat == null)
        {
            problems.Add("no mat on the repair stage (nothing flat and wide under \"Workbench/InspectRig\"), so it wasn't rested on the boards");
            return;
        }
        MatName = mat.name;
        float raise = boards + MatClear - mat.bounds.min.y;
        if (Mathf.Abs(raise) > MatRaiseAtMost)
        {
            problems.Add($"the stage's mat (\"{mat.name}\") is {raise * 1000f:0} mm from the boards: not moved");
            MatOverBoards = mat.bounds.min.y - boards;
            return;
        }
        bench.position += new Vector3(0f, raise, 0f);
        MatRaised = raise;
        MatOverBoards = mat.bounds.min.y - boards;
    }

    void SeatTheMachine(Transform drinks, float top, Vector3 aceStands)
    {
        Transform dispenser = drinks.Find("Beverage dispenser");
        if (dispenser == null) { problems.Add("no \"Beverage dispenser\""); return; }
        BeverageSlot coffee = null;
        foreach (BeverageSlot slot in dispenser.GetComponentsInChildren<BeverageSlot>(true))
        {
            if (slot == null) continue;
            if (slot.drink != null && Sells(slot.drink)) { if (coffee == null) coffee = slot; }
            else slot.gameObject.SetActive(false);   // a cart pours one drink (before the machine's Start gathers its nozzles)
        }
        if (coffee == null || coffee.cupPoint == null) { problems.Add("no Coffee slot with a cup point on the machine"); return; }
        CoffeeSlot = coffee;
        // (The interactor made the machine's nozzle selection in its own Awake, with all six in it.)
        foreach (NozzleSelection nozzles in dispenser.GetComponentsInChildren<NozzleSelection>(true)) nozzles.Regather();
        Vector3 cup = Cart.SeatCup != null ? Cart.SeatCup.position : new Vector3(Cart.transform.position.x + .76f, top + .095f, Cart.transform.position.z - .125f);
        drinks.position += cup - coffee.cupPoint.position;
        GroupsMoved++;
        Cart.Pours = coffee;

        // The café's three metres of back bar under it are the barrow's body here.
        Transform bar = drinks.Find("KitchenCounter");
        if (bar != null) foreach (BoxCollider box in bar.GetComponents<BoxCollider>()) box.enabled = false;
        // No back shelf on a barrow: the morning's stock is on it (Update fills it every morning).
        Transform shelf = drinks.Find("Back shelf (cups and beans)");
        if (shelf != null) shelf.gameObject.SetActive(false);

        // The six-nozzle machine itself is not drawn: only the café's own stacked cups, which stand on the barrow's top.
        Transform visual = dispenser.Find("Visual model");
        BeverageCupSupply stack = null, basin = null;
        foreach (BeverageCupSupply supply in dispenser.GetComponentsInChildren<BeverageCupSupply>(true))
        {
            if (supply.discard) basin = supply; else stack = supply;
        }
        Vector3 cups = Cart.SeatCups != null ? Cart.SeatCups.position : new Vector3(Cart.transform.position.x + .45f, top, Cart.transform.position.z - .24f);
        if (visual != null)
        {
            var stacked = new List<Transform>();
            foreach (Transform piece in visual)
            {
                if (piece.name.StartsWith("Stacked paper cup", System.StringComparison.Ordinal)) stacked.Add(piece);
                else foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
            if (stacked.Count > 0 && stack != null)
            {
                // The stack's foot: the lowest cup's own bottom, in the middle of them all.
                Bounds all = default;
                bool any = false;
                foreach (Transform piece in stacked)
                    foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!any) { all = r.bounds; any = true; }
                        else all.Encapsulate(r.bounds);
                    }
                Vector3 foot = any ? new Vector3(all.center.x, all.min.y, all.center.z) : stacked[0].position;
                Vector3 shift = cups - foot;
                // Under the supply itself, so its glow ("take a cup") lights them, and so they go where it goes.
                stack.transform.position = cups + new Vector3(0f, .16f, 0f);
                foreach (Transform piece in stacked)
                {
                    piece.position += shift;
                    piece.SetParent(stack.transform, true);
                }
            }
            else problems.Add("the café's stacked cups were not found on the machine");
        }
        else problems.Add("no \"Visual model\" on the machine");
        foreach (string label in new[] { "Drink names (Buttons 2)", "ACE'S badge (art fix a39)" })
        {
            Transform words = dispenser.Find(label);
            if (words != null) words.gameObject.SetActive(false);
        }

        // The lever machine's own body is the housing (its boiler and base: never the lever standing over them, or the box
        // would be a wall as tall as the lever between Ace at his till and whoever stands at the queue's far end); the paddle
        // is its lever; the stream falls from its spout.
        Transform machine = Cart.Machine;
        Bounds body = machine != null ? RendererBounds(machine, Cart.Lever) : new Bounds(cup + new Vector3(0f, .15f, .1f), new Vector3(.22f, .46f, .28f));
        Transform housing = dispenser.Find("Dispenser body collider");
        if (housing != null) FitBox(housing, new Bounds(new Vector3(body.center.x, body.center.y, body.center.z + .06f), new Vector3(body.size.x, body.size.y, body.size.z * .5f)));
        float s = AceCart.Scale;
        // The paddle is the lever, from the group it presses up to its grip: what the crosshair rests on to pour. (The first
        // whole run had it the lever's top hand's breadth alone, 0.47 m over the cup: looking at it, the picture was the street
        // and the Officer's face, the cup and the pour under the frame.)
        Bounds lever = Cart.Lever != null ? RendererBounds(Cart.Lever) : new Bounds(cup + new Vector3(0f, .42f * s, 0f), new Vector3(.06f, .3f * s, .08f));
        float group = cup.y + .15f * s;   // the group's underside, over the cup's rim
        // (No wider than the lever looks: what the crosshair meets beside it is whoever stands behind it.)
        var paddle = new Bounds(new Vector3(lever.center.x, (group + lever.max.y) * .5f, lever.center.z),
                                new Vector3(.055f, Mathf.Max(.2f, lever.max.y - group), Mathf.Max(.06f, lever.size.z)));
        foreach (BeverageControl control in coffee.GetComponentsInChildren<BeverageControl>(true))
        {
            if (control.dispenseButton) FitBox(control.transform, paddle);
            else FitBox(control.transform, new Bounds(cup + new Vector3(0f, .075f, 0f), new Vector3(.12f, .15f, .14f)));   // the cup on the grate
        }
        if (coffee.stream != null)
            coffee.stream.transform.position = cup + new Vector3(0f, .118f * s, 0f);   // the spout's mouth, over the cup's rim
        // The return (pour away, put a cup back): the grate beside the cup. On the cart it is a thing to use only with
        // something to give it (BeverageCupSupply).
        if (basin != null) FitBox(basin.transform, new Bounds(cup + new Vector3(.085f * s, .02f, .0f), new Vector3(.05f, .05f, .12f)));

        // Where Ace stands for it, and where its close-up looks from: his own eyes' place behind the barrow, high and far
        // enough back that with the crosshair on the lever the cup under the group and the lever's grip are both in the frame.
        Transform stand = dispenser.Find("Drink stand point");
        if (stand != null) stand.position = new Vector3(cup.x, aceStands.y, aceStands.z);
        Transform look = dispenser.Find("Drink station camera");
        if (look != null) look.position = new Vector3(cup.x, cup.y + CloseUpOver, cup.z - CloseUpBack);
        PaddleMiddle = paddle.center;
    }

    /// <summary>The machine's close-up: how far over the cup's foot it looks from, and how far back toward Ace (metres).</summary>
    public const float CloseUpOver = .56f, CloseUpBack = .86f;
    /// <summary>The middle of the lever's paddle (what the crosshair rests on to pour), for the checks.</summary>
    public Vector3 PaddleMiddle { get; private set; }

    // A station's own piece of the barrow's top: a sliver of collider whose face is a millimetre over the worktop, so a
    // crosshair on that part of the top finds the station, and anything lying there (a phone is 8 mm thick) is found before it.
    static void Ledge(Transform station, string name, Vector3 onTheTop, float length, float depth)
    {
        var ledge = new GameObject(name).transform;
        ledge.SetParent(station, true);
        ledge.SetPositionAndRotation(onTheTop + new Vector3(0f, -.004f, 0f), Quaternion.identity);
        SetWorldScale(ledge, Vector3.one);
        ledge.gameObject.AddComponent<BoxCollider>().size = new Vector3(length, .01f, depth);
    }

    // A box collider's object, made to cover a place in the world (its own box becomes that box).
    static void FitBox(Transform thing, Bounds place)
    {
        BoxCollider box = thing.GetComponent<BoxCollider>();
        thing.position = place.center;
        if (box == null) return;
        Vector3 lossy = thing.lossyScale;
        box.center = Vector3.zero;
        // (A turn of a few tenths of a degree about the upright, as the café's machine has, changes none of these.)
        box.size = new Vector3(place.size.x / Mathf.Max(1e-4f, Mathf.Abs(lossy.x)), place.size.y / Mathf.Max(1e-4f, Mathf.Abs(lossy.y)), place.size.z / Mathf.Max(1e-4f, Mathf.Abs(lossy.z)));
    }

    static Bounds RendererBounds(Transform thing, Transform without = null)
    {
        Bounds all = new Bounds(thing.position, Vector3.zero);
        bool any = false;
        foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(true))
        {
            if (without != null && r.transform.IsChildOf(without)) continue;
            if (!any) { all = r.bounds; any = true; }
            else all.Encapsulate(r.bounds);
        }
        return all;
    }

    void Place(Transform group, string path, Vector3 at)
    {
        Transform point = group != null ? group.Find(path) : null;
        if (point == null) { problems.Add("no \"" + path + "\""); return; }
        point.position = at;
    }

    static void Hide(Transform thing)
    {
        if (thing == null) return;
        foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
    }

    static void SetWorldScale(Transform t, Vector3 world)
    {
        t.localScale = Vector3.one;
        Vector3 lossy = t.lossyScale;
        t.localScale = new Vector3(world.x / Mathf.Max(1e-4f, Mathf.Abs(lossy.x)), world.y / Mathf.Max(1e-4f, Mathf.Abs(lossy.y)), world.z / Mathf.Max(1e-4f, Mathf.Abs(lossy.z)));
    }

    // ------------------------------------------------------------------ the shop, shut; the street

    // What of the street is put away while the cart is out, by its place under the café's root (the shop's own storefront is
    // ShutShop's to say). A thing that has been renamed or moved is said in Problems and left as it is.
    static readonly string[] Away =
    {
        // Across the street, the car park's board says whose customers park there: not yet.
        "19 - Cafe parking and arrivals/Car park dressing/Ace's Café customer parking sign",
        // The one passer-by whose round runs along this pavement, through the barrow and its queue (z -12.35 and -12.90).
        "15 - POLYGON City streets/Pedestrians/City pedestrian - front shops",
        // The car park's one tree (its island is x 4.7 to 7.6, three metres south of the pavement, its crown five metres up):
        // seen from over the car park it stands between the eye and the barrow for the first half of the push, Ace under its
        // crown at the game's first frame (the first run's photo of dawn). Its island and its bushes stay.
        "19 - Cafe parking and arrivals/Car park dressing/SM_Env_Tree_02",
    };

    void ShutTheShop()
    {
        if (cafe == null) return;
        PutAway += ShutShop.PutTheStorefrontAway(cafe, problems);
        foreach (string path in Away)
        {
            Transform thing = cafe.Find(path);
            if (thing == null) { problems.Add("no \"" + path + "\""); continue; }
            thing.gameObject.SetActive(false);
            PutAway++;
        }
        // The zebra's one sign stands on the south kerb a metre west of the queue (its pole at x -1.55, z -11.25), its yellow
        // plate at Ace's eye between his bench and the shop's front: the barrow has its place. (Found by where it is drawn:
        // the sign's own object sits at the zebra's middle, its pole and plates are placed under it.)
        Transform zebra = cafe.Find("19 - Cafe parking and arrivals/Zebra crossing outside the café");
        bool sign = false;
        if (zebra != null)
            foreach (Transform child in zebra)
                if (child.name.StartsWith("Pedestrian crossing sign", System.StringComparison.Ordinal) && RendererBounds(child).center.z < -8f)
                {
                    child.gameObject.SetActive(false);
                    sign = true;
                    PutAway++;
                }
        if (!sign) problems.Add("the zebra's south sign was not found");
        Shop = ShutShop.Stand(transform);
        if (Shop == null) problems.Add("no shut shop set in Resources/" + ShutShop.ResourcePath + " (Fixit Fidget > Cart > Shop 2)");
    }

    // The café's walk-in patrons have no seats to come to.
    void QuietTheStreet()
    {
        foreach (PatronSpawner patrons in FindObjectsByType<PatronSpawner>(FindObjectsInactive.Exclude)) patrons.enabled = false;
    }

    // ------------------------------------------------------------------ the ways in

    // The spawner's own object is where people step onto the floor and where they leave it (CafeArrivals' door, the brains'
    // exit): the gate, at the zebra's landing. And the morning's walks: the café's own, ended at the cart instead of the door.
    void SetTheWalks()
    {
        CustomerSpawner spawner = FindAnyObjectByType<CustomerSpawner>();
        if (spawner == null) { problems.Add("no customer spawner"); return; }
        spawner.transform.position = Gate;
        CafeArrivals.SkipPoint = null;
        CafeArrivals arrivals = CafeArrivals.Instance != null ? CafeArrivals.Instance : FindAnyObjectByType<CafeArrivals>();
        if (arrivals == null) { problems.Add("no CafeArrivals (people will appear at the gate)"); return; }
        string said = arrivals.WalkToTheCart(Pitch, Gate);
        if (said.Length > 0) problems.Add(said);
    }

    void SetTheMorning()
    {
        if (DayClock.Instance != null) DayClock.Instance.SetHours(Opens, Closes, MorningSeconds);
    }

    // Ace behind his barrow, facing the shop; the overhead view framed on the cart, from over the car park.
    void PlaceAce()
    {
        PlayerMovement ace = FindAnyObjectByType<PlayerMovement>();
        if (ace == null) { problems.Add("no player"); return; }
        Vector3 stands = Cart != null && Cart.StandAce != null ? Cart.StandAce.position : Pitch + new Vector3(0f, 0f, -.92f);
        PutAce(ace, new Vector3(stands.x, 0f, stands.z), 0f);
        CafeViewMode view = ace.GetComponent<CafeViewMode>();
        if (view != null)
        {
            view.FrameOverhead(ViewFocus, ViewNear, ViewFar, ViewYaw, ViewPitch, ViewDistance, ViewArc, ViewLowestPitch);
            view.LookTo(0f, 8f);
        }
    }

    /// <summary>Ace, stood at a place on the street (his feet on the ground there), turned to a bearing.</summary>
    public static void PutAce(PlayerMovement ace, Vector3 at, float yaw)
    {
        if (ace == null) return;
        var body = ace.GetComponent<CharacterController>();
        if (body != null) body.enabled = false;
        // His capsule's middle stands a metre over the floor in the café (y 1.00 over a floor at 0): the same over this ground.
        float ground = at.z > PavementBackZ ? PavementY : CarParkY;
        ace.transform.SetPositionAndRotation(new Vector3(at.x, ground + 1f, at.z), Quaternion.Euler(0f, yaw, 0f));
        if (body != null) body.enabled = true;
    }

    // ------------------------------------------------------------------ what a cart sells

    /// <summary>The one drink a cart pours: coffee.</summary>
    public static bool Sells(DrinkDefinition drink) => drink != null && (drink.drinkName ?? "").Trim().ToLowerInvariant() == "coffee";

    /// <summary>(The spawner asks by day, as the first cut's three mornings did: a cart sells coffee, every morning.)</summary>
    public static bool Sells(DrinkDefinition drink, int day) => Sells(drink);
}
