using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

// ---------------------------------------------------------------------------
// CHAPTER 0: THE CART (10 Nov 2026; the spine: see Spine and Quests)
//
// His words (10 Nov): "creating a beginning level where we just start off on a cart, handle a few people, make some money ...
// The quest while being on cart is to get the cafe". And 6 Nov (M34): "if we start day one, day two, day 3 on a cart and show
// how to start the game, the player won't feel confused when the cafe comes".
//
// WHAT IT IS. Ace's cart on the pavement outside the shop Ace wants: the corner shop that is Ace's café from Day 1 on, shut,
// its windows papered, FOR LEASE over the door, its roof on. Three short mornings (7 AM to noon): coffees on Monday, the first
// repair on Tuesday, both on Wednesday; the quest's bar fills to the deposit; the evening the deposit is in, the recap's
// button reads "Get the keys" and the scene reloads into the café's Day 1 (Spine.TakeTheKeys). No night, no stars, no shop, no
// fail state: short of the deposit, there is another morning.
//
// THE CART IS THE CAFÉ'S OWN COUNTER, OUTSIDE. Nothing here is a second way to play: the till's queue, the intake trays, the
// repair mat with its tools, and the coffee machine are the café's own objects (the scene's groups "02 - intake and queue",
// "03 - repair work area" and "04 - drinks work area"), moved onto the pavement as the scene comes in, and stood on a cart
// built here from plain shapes. So E, the prompts, the Now line, the bench's close-up, the machine and the labs' autopilot all
// work on the cart exactly as they do in the café, and what the cart teaches is the café: talk at the till, the device from
// the tray to the mat, the fix, the hand-back; the cup, the nozzle, the hand-over. Each group moves as one rigid piece (the
// machine also turns to face Ace: the café's is on the back wall, a cart's is on the counter); only plain points are placed
// again (the queue's three slots, two trays, the two stand points). The café's furniture stays where it is, under the roof.
// Nothing is saved in the scene and nothing has to be put back: the chapter ends by reloading the scene.
//
// WHERE (world metres; the shop's front wall is z 0, its door at x 0, the pavement's apron runs to z -4, the walkable floor to
// z -3.56; the café's own invisible walls along the apron's edges keep Ace on it by day, as they always have):
//   the shop window    z -0.25    Ace's aisle behind the cart
//   the cart           z -2.10 to -1.35, x -2.0 to 3.2 (5.2 m): the mat at its west end, two trays and the till in the
//                      middle, the machine at its east end (the menu chalked on the cart's street face under it)
//   the queue          z -2.62: three places, a metre apart, in front of the mat, the trays and the till
//   the walkway        z -3.3: people come and go behind the queue; they reach the pavement at the gate, east of it
// The patio's own dressing (planters, the bistro set, the A-board, the bench, the café's words on the glass) is put away: the
// shop isn't Ace's yet. The pavement's stroller is too (his loop ran through the queue).
//
// THE DAYS are made here (DayDefinition, never saved): who comes and for what. CustomerSpawner asks Day(n) on the cart, counts
// the morning's customers against its Quota, and calls last orders when it is met, so the morning ends when its people are
// served (DayClock's own rule).
//
// GREYBOX, said plainly: the cart, the papered windows, the doors, the sign and the roof are boxes and flat colour, standing in
// for a modelled cart and a dressed empty shop; the machine is the café's own six-nozzle one until the lever machine is built.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class CartChapter : MonoBehaviour
{
    public static CartChapter Instance { get; private set; }
    /// <summary>The cart is out in this scene (the stations are on the pavement).</summary>
    public static bool Active => Instance != null;

    // ---- where everything stands (world metres) ----
    /// <summary>The cart's middle along the shop front, and its counter line (the till's own origin).</summary>
    public const float X = .6f, CounterZ = -1.72f;
    /// <summary>The cart's body: its street face, its back (Ace's side), half its length, its top.</summary>
    public const float Front = -2.10f, Back = -1.35f, HalfLength = 2.6f, Top = 1.0f, Ledge = 1.09f;
    /// <summary>Along the cart from its middle: the mat, the two trays, the till, the machine.</summary>
    public const float MatX = -2.0f, TrayAX = -1.2f, TrayBX = -.55f, TillX = -.5f, RegisterX = .05f, MachineX = 1.6f;
    /// <summary>Where people stand to be served, and where they come onto and leave the pavement.</summary>
    public const float QueueZ = -2.62f, WalkwayZ = -3.3f, AisleZ = -.8f;
    public static readonly Vector3 Gate = new Vector3(X + 2.6f, .06f, WalkwayZ);
    /// <summary>The overhead view on the cart: what it looks at, and how close it may come.</summary>
    public static readonly Vector3 ViewFocus = new Vector3(X, .7f, -1.9f);
    // (The first cut stood at 13.5 m and 46 degrees: half the picture was the roof. Nearer and lower, the picture is Ace, the
    // cart's top and whoever is at it, the shop's front behind them.)
    public const float ViewNear = 8f, ViewFar = 30f, ViewDistance = 10.5f, ViewPitch = 40f;
    /// <summary>The overhead view on the cart is from the street: its bearing, and how far either side of it the orbit may turn
    /// (from behind the shop the roof would hide the cart).</summary>
    public const float ViewYaw = 0f, ViewArc = 75f;

    /// <summary>The cart's mornings on the clock, and the longest one lasts (real seconds). A morning is short because it ends
    /// when its people are served (about two minutes for Monday's three coffees with quick hands); the length is only how long
    /// a slow morning may take before the clock calls last orders by itself. Twelve minutes: at the café's seven a newcomer's
    /// Wednesday (two repairs and five coffees, learning each) met repairs' last orders before its fourth person had set off.</summary>
    public const float Opens = 7f, Closes = 12f, MorningSeconds = 720f;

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
    /// <summary>How many of the three station groups were moved onto the pavement.</summary>
    public int GroupsMoved { get; private set; }
    /// <summary>How many pieces of the shop's own dressing were put away.</summary>
    public int PutAway { get; private set; }
    public Transform CartBody { get; private set; }
    public Transform ShopFront { get; private set; }

    readonly List<string> problems = new List<string>();
    Transform cafe;
    int morningSeen = -1;
    Material green, cream, oak, brass, ink, kraft, roofing, white, chalk;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        GameObject root = GameObject.Find(CafeRoot);
        cafe = root != null ? root.transform : null;
        MakeMaterials();
        Guarded("the stations", MoveTheStations);
        Guarded("the shop's dressing", PutTheShopAway);
        Guarded("the shut shop", BuildTheShutShop);
        Guarded("the cart", BuildTheCart);
        Guarded("the gate", MoveTheGate);
        Guarded("the street", QuietTheStreet);
        Guarded("the clock", SetTheMorning);
        Guarded("Ace", PlaceAce);
        Physics.SyncTransforms();
        Problems = string.Join("; ", problems);
        Debug.Log($"[Cart] The cart is out: {GroupsMoved} of 3 station groups on the pavement, {PutAway} pieces of the shop's dressing put away" +
                  (Problems.Length > 0 ? ". NOT RIGHT: " + Problems : "."));
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        CafeArrivals.SkipPoint = null;   // the gate's rule goes with the cart (the next scene's routes are whole again)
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

    // ------------------------------------------------------------------ every morning

    void Update()
    {
        DayClock clock = DayClock.Instance;
        if (clock == null || clock.Day == morningSeen) return;
        bool first = morningSeen < 0;
        morningSeen = clock.Day;
        // A fresh sleeve and a fresh bag every morning: a cart carries the day's stock, and the back shelf is the café's lesson.
        if (ShopInventory.Instance != null) ShopInventory.Instance.SetStock(20, 20);
        if (menuWords != null) menuWords.text = MenuText(clock.Day);   // the chalk says this morning's drinks
        // A new game's first morning opens on the chapter's card: what the cart is for, in one line. The world waits under it.
        if (first && clock.Day == 1 && clock.IsOpen && SaveManager.Instance != null && !SaveManager.Instance.HasSave) OpeningCard();
        Debug.Log($"[Cart] {Weekdays.Name(clock.Day)} morning on the cart (Day {clock.Day}): {Quota(clock.Day)} people to come. {Day(clock.Day).intent}");
    }

    // ------------------------------------------------------------------ the days

    static readonly Dictionary<int, DayDefinition> days = new Dictionary<int, DayDefinition>();

    /// <summary>How many people come on a cart morning: three, four, then five every morning until the deposit is in.</summary>
    public static int Quota(int day) => day <= 1 ? 3 : day == 2 ? 4 : 5;

    /// <summary>
    /// Whether the nth person of a cart morning (1 for the first) brings a device. A cart's morning is SAID, not rolled: none
    /// on Monday; Tuesday's first (the phone, before any coffee: the morning's lesson comes first); from Wednesday the second
    /// and the fourth (the phone, then the pocket watch), a coffee before, between and after them. (The first cut rolled
    /// Wednesday's at even odds: one run in six brought a single repair, one in thirty none, on the morning the phone had
    /// promised "coffee and repairs, both", and the deposit swung between $112 and $250 with it.) CustomerSpawner.RollJob asks.
    /// </summary>
    public static bool BringsARepair(int day, int nth) => day == 2 ? nth == 1 : day >= 3 && (nth == 2 || nth == 4);

    /// <summary>
    /// A cart morning (made here, never saved): Monday is coffees, Tuesday opens with the first repair and then coffees,
    /// every morning after has two repairs among its coffees (BringsARepair). Very patient people, two at the cart at most (one on Tuesday), nobody Ace
    /// knows yet, nothing the game hasn't taught.
    /// </summary>
    public static DayDefinition Day(int day)
    {
        day = Mathf.Max(1, day);
        int kind = Mathf.Min(day, 3);
        if (days.TryGetValue(day, out DayDefinition made) && made != null) return made;
        var d = ScriptableObject.CreateInstance<DayDefinition>();
        d.hideFlags = HideFlags.HideAndDontSave;
        d.name = "Cart morning " + day;
        d.dayNumber = day;
        d.intent = kind == 1 ? "Coffees only: the till, the machine, the hand-over."
                 : kind == 2 ? "The first repair, then coffees: the tray, the mat, the hand-back."
                 : "Both at once, twice over: the deposit.";
        d.phases = new[] { new DayPhase { phaseName = "Morning", startsAt = 0f, spawnInterval = kind == 1 ? 24f : 20f } };
        // Very patient (three times the café's wait: a first coffee and a first repair take a newcomer minutes), and Tuesday's
        // people come one at a time, so the first repair has the cart to itself (two at once, the second waited unheard
        // through it and walked off). Monday and Wednesday: two at the cart at most.
        d.patienceMultiplier = 3f;
        d.maxCustomers = kind == 2 ? 1 : 2;
        d.drinkOnlyChance = kind == 1 ? 1f : kind == 2 ? 0f : .5f;   // (the record's; on the cart BringsARepair says who, never a roll)
        d.guidedOpening = false;
        d.suppressRepairDrinkWishes = kind < 3;
        d.allowedArchetypes = new[] { "Cheerful", "Chatty" };
        d.regularChance = 0f;
        d.featuredRegular = null;
        d.storyVisits = new StoryVisit[0];
        d.gossip = new string[0];
        d.previewLine = kind == 2 ? "your first repair." : kind == 3 ? "coffee and repairs, both." : "";
        GameObject phone = Device("PhoneRepair"), watch = Device("PocketWatch");
        var repairs = new List<FeaturedRepairRequest>();
        // The café's own first walk-in repair (its Day 1's: the phone, fault 1, "Gunked Up, Won't Charge": the cloth and the
        // brush, $45), so the cart teaches nothing the café won't; and from Wednesday a second thing to clean, the pocket
        // watch's debris (fault 0, $75). Never the screws (the cracked screen, the seized movement: $110 and $160): those are
        // the café's to teach, and they would fill the deposit in one hand-back.
        if (kind >= 2 && phone != null) repairs.Add(new FeaturedRepairRequest { devicePrefab = phone, faultIndex = 1 });
        if (kind >= 3 && watch != null) repairs.Add(new FeaturedRepairRequest { devicePrefab = watch, faultIndex = 0 });
        d.walkInRepairs = repairs.ToArray();
        d.devices = phone != null ? new[] { phone } : new GameObject[0];
        days[day] = d;
        return d;
    }

    static GameObject Device(string name)
    {
        CustomerSpawner spawner = Downtime.Spawner != null ? Downtime.Spawner : FindAnyObjectByType<CustomerSpawner>();
        if (spawner == null) return null;
        foreach (GameObject prefab in spawner.DevicePool)
            if (prefab != null && prefab.name == name) return prefab;
        return null;
    }

    /// <summary>The drinks a cart morning sells: coffee on Monday, coffee and latte on Tuesday, tea too after that.</summary>
    public static bool Sells(DrinkDefinition drink, int day)
    {
        if (drink == null) return false;
        string name = (drink.drinkName ?? "").Trim().ToLowerInvariant();
        if (name == "coffee") return true;
        if (name == "latte") return day >= 2;
        return name == "tea" && day >= 3;
    }

    /// <summary>A route's point is on the shop's apron, where the cart and its queue stand: nobody walks the street through it
    /// (CafeArrivals drops those points on the cart, and walks straight from the pavement's edge to the gate).</summary>
    public static bool OnTheApron(Vector3 point) => point.z > -3.95f && point.z < .6f && Mathf.Abs(point.x) < 7.45f;

    // ------------------------------------------------------------------ the stations, onto the pavement

    void MoveTheStations()
    {
        if (cafe == null) { problems.Add("no café root"); return; }

        // THE TILL AND ITS QUEUE: one rigid move, then its plain points placed again.
        Transform intake = cafe.Find(IntakeGroup);
        if (intake == null) problems.Add("no \"" + IntakeGroup + "\"");
        else
        {
            Transform counter = intake.Find("Counter");
            Vector3 origin = counter != null ? counter.position : intake.position;
            intake.position += new Vector3(X + TillX + .26f - origin.x, 0f, CounterZ - origin.z);
            GroupsMoved++;
            if (counter != null)
            {
                // The café's counter is four metres of stone; the cart's till ledge is two. Its own solid box goes (the cart's
                // body is the solid thing now); the ledge is its collider, so the crosshair still finds "the intake tray".
                Vector3 scale = counter.localScale;
                counter.localScale = new Vector3(2.1f, scale.y, scale.z);
                foreach (BoxCollider box in counter.GetComponents<BoxCollider>()) if (!box.isTrigger) box.enabled = false;
                Transform stand = counter.Find("CounterStandPoint");
                if (stand != null) stand.position = new Vector3(X + TillX, 0f, AisleZ + .02f);
                var ledge = new GameObject("Till ledge (the cart's, collider)").transform;
                ledge.SetParent(counter, true);
                ledge.SetPositionAndRotation(new Vector3(X + (TrayAX - .35f + RegisterX + .3f) * .5f, (Top + Ledge) * .5f, (Front + Back) * .5f), Quaternion.identity);
                SetWorldScale(ledge, Vector3.one);
                ledge.gameObject.AddComponent<BoxCollider>().size = new Vector3(RegisterX + .3f - (TrayAX - .35f), Ledge - Top, Back - Front);
            }
            Place(intake, "IntakeShelf/Shelf_0", new Vector3(X + TrayAX, Ledge + .01f, CounterZ + .05f));
            Place(intake, "IntakeShelf/Shelf_1", new Vector3(X + TrayBX, Ledge + .01f, CounterZ + .05f));
            // Two trays on a cart (two people at most are served at once: Day). The third usable slot shares the second's
            // place and never fills; the other trays are put away.
            Place(intake, "IntakeShelf/Shelf_3", new Vector3(X + TrayBX, Ledge + .01f, CounterZ + .05f));
            foreach (string spare in new[] { "IntakeShelf/Shelf_2", "IntakeShelf/Shelf_3", "IntakeShelf/Shelf_4" }) Hide(intake.Find(spare));
            Place(intake, "CounterQueue/Slot0", new Vector3(X + TillX + 1f, 0f, QueueZ));
            Place(intake, "CounterQueue/Slot1", new Vector3(X + TillX, 0f, QueueZ));
            Place(intake, "CounterQueue/Slot2", new Vector3(X + TillX - 1f, 0f, QueueZ));
        }

        // THE REPAIR MAT: one rigid move (the mat, its tools, its trays, its close-up camera, its slots).
        Transform bench = cafe.Find(BenchGroup);
        if (bench == null) problems.Add("no \"" + BenchGroup + "\"");
        else
        {
            Transform mat = bench.Find("Workbench/InspectRig/InspectPoint");
            Vector3 origin = mat != null ? mat.position : bench.position + new Vector3(-.83f, 0f, -.1f);
            bench.position += new Vector3(X + MatX - origin.x, 0f, CounterZ - .05f - origin.z);
            GroupsMoved++;
            Place(bench, "Workbench/StandPoint", new Vector3(X + MatX, 0f, AisleZ));
            // No thrift find on a cart: its little shelf is put away (its find comes with the café's Day 1).
            Transform thrift = bench.Find("Thrift shelf (the side project)");
            Hide(thrift);
            if (thrift != null)
            {
                foreach (Collider c in thrift.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (ThriftShelf shelf in thrift.GetComponentsInChildren<ThriftShelf>(true)) shelf.enabled = false;
            }
        }

        // THE COFFEE MACHINE: turned to face Ace across the cart (the café's stands on the back wall), and moved.
        Transform drinks = cafe.Find(DrinksGroup);
        if (drinks == null) problems.Add("no \"" + DrinksGroup + "\"");
        else
        {
            Transform machine = drinks.Find("Beverage dispenser");
            Vector3 was = machine != null ? machine.position : drinks.position;
            Vector3 to = new Vector3(X + MachineX, was.y, CounterZ - .05f);
            drinks.RotateAround(was, Vector3.up, 180f);
            drinks.position += to - was;
            GroupsMoved++;
            // The café's three metres of back bar under it are the cart's body here.
            Transform bar = drinks.Find("KitchenCounter");
            if (bar != null) foreach (BoxCollider box in bar.GetComponents<BoxCollider>()) box.enabled = false;
            // The back shelf (the stock's crates) stands on the pavement at the aisle's east end: a cart's stock box.
            Transform shelf = drinks.Find("Back shelf (cups and beans)");
            if (shelf != null) shelf.SetPositionAndRotation(new Vector3(X + HalfLength + .45f, .02f, AisleZ - .2f), Quaternion.Euler(0f, -90f, 0f));
        }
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

    // ------------------------------------------------------------------ the shop, shut

    // The patio's own dressing and the café's words: off while the shop isn't Ace's (each by its place in the scene; one that
    // has been renamed or moved is said in Problems and left as it is).
    static readonly string[] Dressing =
    {
        "08 - front patio bistro nook",
        "16 - POLYGON cafe details/Patio",
        "30 - cafe redesign/Art fixes/Patio (art fixes a07, a59, a61)",
        "18 - cafe furnishing/D - Entrance and waiting nook/Patio A-frame",
        "30 - cafe redesign/Street 1 - the storefront's words",
        "12 - authored cafe interior/Layered windows, open doors and woven textiles/Entrance with rounded brass pulls",
        "12 - authored cafe interior/Open door collision",
        "09 - neighborhood surrounds V3/V3 - neighborhood walking routes/Front promenade neighbor",
        // Across the street, the car park's board says whose customers park there: not yet.
        "19 - Cafe parking and arrivals/Car park dressing/Ace's Caf\u00E9 customer parking sign",
    };

    void PutTheShopAway()
    {
        if (cafe == null) return;
        foreach (string path in Dressing)
        {
            Transform thing = cafe.Find(path);
            if (thing == null) { problems.Add("no \"" + path + "\""); continue; }
            thing.gameObject.SetActive(false);
            PutAway++;
        }
    }

    void BuildTheShutShop()
    {
        ShopFront = new GameObject("The shut shop (greybox)").transform;
        ShopFront.SetParent(transform, false);
        // Paper inside the glass, the whole front and both sides (one sheet a run: the joinery's posts stand in front of it).
        Sheet("Paper, front", new Vector3(0f, 1.92f, -.125f), new Vector2(14.72f, 2.26f), 0f, kraft);
        Sheet("Paper, west side", new Vector3(-7.52f, 1.92f, 6.35f), new Vector2(12.66f, 2.26f), 90f, kraft);
        Sheet("Paper, east side", new Vector3(7.5f, 1.92f, 8.22f), new Vector2(16.46f, 2.26f), -90f, kraft);
        // The doors, shut: two leaves and the panel over them, seen from the street only (the talk's camera stands just inside).
        // Each a few millimetres nearer the street than the last, the leaves in front of the window paper's run.
        Sheet("Door, west leaf", new Vector3(-.6f, 1.3f, -.135f), new Vector2(1.19f, 2.6f), 0f, green);
        Sheet("Door, east leaf", new Vector3(.6f, 1.3f, -.135f), new Vector2(1.19f, 2.6f), 0f, green);
        Sheet("Door, west pane (papered)", new Vector3(-.6f, 1.55f, -.14f), new Vector2(.86f, 1.6f), 0f, kraft);
        Sheet("Door, east pane (papered)", new Vector3(.6f, 1.55f, -.14f), new Vector2(.86f, 1.6f), 0f, kraft);
        Sheet("Door, over panel", new Vector3(0f, 2.9f, -.135f), new Vector2(2.4f, .6f), 0f, green);
        Sheet("Door pull, west", new Vector3(-.09f, 1.05f, -.145f), new Vector2(.05f, .34f), 0f, brass);
        Sheet("Door pull, east", new Vector3(.09f, 1.05f, -.145f), new Vector2(.05f, .34f), 0f, brass);
        // Nobody goes in: a wall across the doorway for Ace, and a hole in the walkable floor for everyone else.
        Transform shut = Block("Doorway, shut (collider)", ShopFront, new Vector3(0f, 1.3f, -.12f), new Vector3(2.5f, 2.6f, .16f), null);
        shut.GetComponent<BoxCollider>().enabled = true;
        var hole = shut.gameObject.AddComponent<NavMeshObstacle>();
        hole.shape = NavMeshObstacleShape.Box;
        hole.size = new Vector3(1f, 1f, 4f);
        hole.carving = true;
        // FOR LEASE, where the café's name will go, and a poster in the window.
        Block("Lease board", ShopFront, new Vector3(0f, 2.845f, -.31f), new Vector3(2.02f, .44f, .03f), white);
        Words("Lease board words", ShopFront, new Vector3(0f, 2.845f, -.33f), 0f, "FOR LEASE", 2.6f, new Vector2(2f, .44f), ((Color)new Color32(0xb8, 0x48, 0x3c, 0xff)));
        Block("Lease poster", ShopFront, new Vector3(2.9f, 1.75f, -.3f), new Vector3(1.5f, 1.0f, .02f), white);
        Words("Lease poster words", ShopFront, new Vector3(2.9f, 1.92f, -.32f), 0f, "FOR LEASE", 1.9f, new Vector2(1.5f, .4f), ((Color)new Color32(0xb8, 0x48, 0x3c, 0xff)));
        Words("Lease poster line", ShopFront, new Vector3(2.9f, 1.52f, -.32f), 0f, "Corner shop · café fittings\nDeposit $" + Spine.Deposit, .82f, new Vector2(1.4f, .5f), UiSkin.Ink);
        // The roof (the café's own is never drawn: its room is looked into from above).
        Block("Roof", ShopFront, new Vector3(0f, 3.34f, 9f), new Vector3(15.5f, .22f, 18.7f), roofing);
        Block("Parapet, front", ShopFront, new Vector3(0f, 3.52f, -.3f), new Vector3(15.6f, .32f, .18f), green);
        Block("Parapet, back", ShopFront, new Vector3(0f, 3.52f, 18.3f), new Vector3(15.6f, .32f, .18f), green);
        Block("Parapet, west", ShopFront, new Vector3(-7.72f, 3.52f, 9f), new Vector3(.18f, .32f, 18.7f), green);
        Block("Parapet, east", ShopFront, new Vector3(7.72f, 3.52f, 9f), new Vector3(.18f, .32f, 18.7f), green);
        Block("Roof hatch", ShopFront, new Vector3(-4.2f, 3.56f, 13.2f), new Vector3(1.1f, .22f, 1.1f), ink);
        Block("Roof vent", ShopFront, new Vector3(3.6f, 3.66f, 15.4f), new Vector3(1.6f, .42f, 1.0f), cream);
        Block("Roof vent pipe", ShopFront, new Vector3(5.1f, 3.76f, 6.2f), new Vector3(.3f, .62f, .3f), ink);
    }

    // ------------------------------------------------------------------ the cart

    void BuildTheCart()
    {
        CartBody = new GameObject("Ace's cart (greybox)").transform;
        CartBody.SetParent(transform, false);
        float mid = (Front + Back) * .5f, depth = Back - Front;
        // The body on its wheels, and the oak top. One solid box for Ace and a hole in the walkable floor for everyone else.
        Transform body = Block("Body", CartBody, new Vector3(X, .56f, mid), new Vector3(HalfLength * 2f, .7f, depth), green);
        Block("Body rail", CartBody, new Vector3(X, .9f, Front - .012f), new Vector3(HalfLength * 2f + .04f, .05f, .03f), cream);
        Block("Body kick", CartBody, new Vector3(X, .24f, mid), new Vector3(HalfLength * 2f - .5f, .08f, depth - .1f), ink);
        Block("Top", CartBody, new Vector3(X, Top - .04f, mid), new Vector3(HalfLength * 2f + .1f, .08f, depth + .08f), oak);
        Block("Till ledge", CartBody, new Vector3(X + (TrayAX - .35f + RegisterX + .3f) * .5f, (Top + Ledge) * .5f, mid),
            new Vector3(RegisterX + .3f - (TrayAX - .35f), Ledge - Top, depth), oak);
        Transform solid = Block("Body (collider)", CartBody, new Vector3(X, Top * .5f, mid), new Vector3(HalfLength * 2f, Top, depth), null);
        solid.GetComponent<BoxCollider>().enabled = true;
        var hole = solid.gameObject.AddComponent<NavMeshObstacle>();
        hole.shape = NavMeshObstacleShape.Box;
        hole.size = Vector3.one;
        hole.carving = true;
        // Small wheels under its ends (the first cut's were 0.8 m across and stood over the sign's letters, and through the
        // aisle's view in first person).
        foreach (float wx in new[] { -2.15f, 2.15f })
        {
            Wheel("Wheel", new Vector3(X + wx, WheelRadius, Front + .04f));
            Wheel("Wheel", new Vector3(X + wx, WheelRadius, Back - .04f));
        }
        // The pull handle at the west end.
        Block("Handle arm, front", CartBody, new Vector3(X - HalfLength - .3f, .86f, Front + .1f), new Vector3(.62f, .05f, .05f), oak);
        Block("Handle arm, back", CartBody, new Vector3(X - HalfLength - .3f, .86f, Back - .1f), new Vector3(.62f, .05f, .05f), oak);
        Block("Handle bar", CartBody, new Vector3(X - HalfLength - .6f, .86f, mid), new Vector3(.05f, .05f, depth - .15f), oak);
        // The till: a small register on the ledge, its drawer to Ace.
        Block("Register", CartBody, new Vector3(X + RegisterX, Ledge + .1f, CounterZ + .02f), new Vector3(.34f, .2f, .3f), ink);
        Block("Register keys", CartBody, new Vector3(X + RegisterX, Ledge + .215f, CounterZ + .1f), new Vector3(.28f, .03f, .12f), cream);
        Block("Register display", CartBody, new Vector3(X + RegisterX, Ledge + .27f, CounterZ - .08f), new Vector3(.22f, .12f, .04f), brass);
        // The sign is painted along the cart's street face, under the top: a board over Ace's head would hide him from the
        // overhead view at some tilt, whichever edge it stood on. A pennant on a pole at the west end gives the cart its height.
        Block("Sign panel", CartBody, new Vector3(X - .8f, .58f, Front - .012f), new Vector3(3.1f, .42f, .03f), cream);
        Words("Sign", CartBody, new Vector3(X - .8f, .58f, Front - .035f), 0f, "ACE'S  ·  COFFEE & REPAIRS", 2.4f, new Vector2(3f, .4f), ((Color)new Color32(0x1f, 0x5a, 0x41, 0xff)));
        Block("Pennant pole", CartBody, new Vector3(X - HalfLength + .06f, 1.9f, Back - .06f), new Vector3(.05f, 1.8f, .05f), oak);
        Block("Pennant", CartBody, new Vector3(X - HalfLength + .34f, 2.62f, Back - .06f), new Vector3(.5f, .3f, .02f), green);
        Words("Pennant letter", CartBody, new Vector3(X - HalfLength + .34f, 2.62f, Back - .075f), 0f, "A", 2.2f, new Vector2(.5f, .3f), ((Color)new Color32(0xf7, 0xf3, 0xee, 0xff)));
        // The menu is chalked on the cart's street face too, at the machine's end. (A board standing on the top behind the
        // machine hid the machine, and half the top, from the overhead view: the view is from the street.) A low rail stands
        // behind the machine instead, the height of its foot: the machine's back is the café's wall side.
        Block("Menu panel", CartBody, new Vector3(X + 1.8f, .58f, Front - .012f), new Vector3(1.5f, .42f, .03f), chalk);
        menuWords = Words("Menu", CartBody, new Vector3(X + 1.8f, .58f, Front - .035f), 0f, MenuText(DayClock.Instance != null ? DayClock.Instance.Day : 1), 1.1f, new Vector2(1.42f, .38f), ((Color)new Color32(0xf7, 0xf3, 0xee, 0xff)));
        Block("Machine rail", CartBody, new Vector3(X + MachineX + .1f, Top + .09f, Front + .05f), new Vector3(1.7f, .18f, .04f), oak);
    }

    TextMeshPro menuWords;

    // The chalk: what the cart sells this morning (Sells: coffee on Monday, the latte from Tuesday, tea from Wednesday), each at
    // the machine's own price (the chalk never says another), and what else Ace does. Chalked again every morning.
    string MenuText(int day)
    {
        var said = new System.Text.StringBuilder();
        int n = 0;
        if (cafe != null)
            foreach (BeverageSlot slot in cafe.GetComponentsInChildren<BeverageSlot>(true))
            {
                if (slot == null || slot.drink == null || !Sells(slot.drink, day)) continue;
                if (n++ > 0) said.Append("   ");
                said.Append((slot.drink.drinkName ?? "").Trim().ToUpperInvariant()).Append(" $").Append(slot.drink.price);
            }
        if (n == 0) said.Append("COFFEE $3");
        return said.Append("\nFIXED WHILE YOU WAIT").ToString();
    }

    const float WheelRadius = .15f;

    void Wheel(string name, Vector3 at)
    {
        GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wheel.name = name;
        Destroy(wheel.GetComponent<Collider>());
        wheel.transform.SetParent(CartBody, false);
        wheel.transform.SetPositionAndRotation(at, Quaternion.Euler(90f, 0f, 0f));
        wheel.transform.localScale = new Vector3(WheelRadius * 2f, .035f, WheelRadius * 2f);
        wheel.GetComponent<Renderer>().sharedMaterial = ink;
        GameObject hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        hub.name = name + " hub";
        Destroy(hub.GetComponent<Collider>());
        hub.transform.SetParent(CartBody, false);
        hub.transform.SetPositionAndRotation(at, Quaternion.Euler(90f, 0f, 0f));
        hub.transform.localScale = new Vector3(WheelRadius * .8f, .045f, WheelRadius * .8f);
        hub.GetComponent<Renderer>().sharedMaterial = brass;
    }

    // ------------------------------------------------------------------ the gate, the street, the clock, Ace

    // The spawner's own object is where people come onto the floor and where they leave it (CafeArrivals' door, the brains'
    // exit): on the cart that is the walkway behind the queue, east of it. They walk in from the pavement's edge, not through
    // the shop's door (CafeArrivals drops a route's points on the apron: OnTheApron).
    void MoveTheGate()
    {
        CustomerSpawner spawner = FindAnyObjectByType<CustomerSpawner>();
        if (spawner == null) { problems.Add("no customer spawner"); return; }
        spawner.transform.position = Gate;
        CafeArrivals.SkipPoint = OnTheApron;
    }

    // The café's walk-in patrons have no seats to come to.
    void QuietTheStreet()
    {
        foreach (PatronSpawner patrons in FindObjectsByType<PatronSpawner>(FindObjectsInactive.Exclude)) patrons.enabled = false;
    }

    void SetTheMorning()
    {
        if (DayClock.Instance != null) DayClock.Instance.SetHours(Opens, Closes, MorningSeconds);
    }

    // Ace starts behind the till, facing the street; the overhead view is framed on the cart.
    void PlaceAce()
    {
        PlayerMovement ace = FindAnyObjectByType<PlayerMovement>();
        if (ace == null) { problems.Add("no player"); return; }
        var body = ace.GetComponent<CharacterController>();
        if (body != null) body.enabled = false;
        ace.transform.SetPositionAndRotation(new Vector3(X + TillX, ace.transform.position.y, AisleZ), Quaternion.Euler(0f, 180f, 0f));
        if (body != null) body.enabled = true;
        CafeViewMode view = ace.GetComponent<CafeViewMode>();
        if (view != null)
        {
            view.FrameOverhead(ViewFocus, ViewNear, ViewFar, ViewYaw, ViewPitch, ViewDistance, ViewArc);
            view.LookTo(180f, 12f);
        }
    }

    // ------------------------------------------------------------------ the chapter's cards

    /// <summary>The opening card's words (the labs read them). PLACEHOLDER COPY.</summary>
    /// <summary>What the quest's chip says under "Get the keys" once every step is in and the morning is still open.</summary>
    public const string FinishWords = "Finish the morning";
    public const string OpeningTitle = "Ace's cart";
    public static string OpeningLine => "Save $" + Spine.Deposit + ". Get the shop's keys.";

    /// <summary>The cart's first morning: its card, the game waiting under it until a press (or 12 s).</summary>
    public static void OpeningCard() => SpineCard.Show(NoteIcons.CafeAce, OpeningTitle, OpeningLine, 12f, null, true);

    /// <summary>The cart's deposit is paid (Spine.TakeTheKeys): the keys' card, then the scene reloads into the café.</summary>
    public static void KeysCard() =>
        SpineCard.Show(NoteIcons.CafeAce, "The keys", "Ace's is yours. Monday, it opens.", 6f, Spine.ReloadIntoTheChapter);

    // ------------------------------------------------------------------ plain shapes

    void MakeMaterials()
    {
        green = Flat("Cart green", new Color32(0x2e, 0x7d, 0x5b, 0xff), .25f);
        cream = Flat("Cart cream", new Color32(0xf2, 0xea, 0xdc, 0xff), .15f);
        oak = Flat("Cart oak", new Color32(0xa9, 0x7b, 0x4f, 0xff), .2f);
        brass = Flat("Cart brass", new Color32(0xc9, 0xa2, 0x4a, 0xff), .55f);
        ink = Flat("Cart ink", new Color32(0x2a, 0x25, 0x20, 0xff), .2f);
        kraft = Flat("Window paper", new Color32(0xc8, 0xb1, 0x8c, 0xff), .05f);
        roofing = Flat("Roofing", new Color32(0x7a, 0x75, 0x6c, 0xff), .05f);   // a warm felt grey (the first cut's read as a hole in the morning's blue light)
        white = Flat("Board white", new Color32(0xf4, 0xf1, 0xea, 0xff), .1f);
        chalk = Flat("Chalkboard", new Color32(0x26, 0x33, 0x2d, 0xff), .05f);
    }

    static Material Flat(string name, Color colour, float smoothness)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) lit = Shader.Find("Standard");
        var m = new Material(lit) { name = name, hideFlags = HideFlags.DontSave };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
        m.color = colour;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        return m;
    }

    // A box at a world place. Its collider is off (the cart's one solid box and the doorway's are switched on by hand); with
    // no material it isn't drawn (a collider only).
    Transform Block(string name, Transform parent, Vector3 centre, Vector3 size, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.SetPositionAndRotation(centre, Quaternion.identity);
        box.transform.localScale = size;
        box.GetComponent<BoxCollider>().enabled = false;
        Renderer r = box.GetComponent<Renderer>();
        if (material != null) r.sharedMaterial = material;
        else r.enabled = false;
        return box.transform;
    }

    // A flat sheet seen from one side only: from the south with no turn, from the west turned 90, from the east turned -90.
    void Sheet(string name, Vector3 centre, Vector2 size, float yaw, Material material)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(ShopFront, false);
        quad.transform.SetPositionAndRotation(centre, Quaternion.Euler(0f, yaw, 0f));
        quad.transform.localScale = new Vector3(size.x, size.y, 1f);
        Renderer r = quad.GetComponent<Renderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Words in the world, facing the street (turned by yaw as a Sheet is), in a box of the given size.
    static TextMeshPro Words(string name, Transform parent, Vector3 centre, float yaw, string text, float size, Vector2 box, Color colour)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(centre, Quaternion.Euler(0f, yaw, 0f));
        var words = go.AddComponent<TextMeshPro>();
        UiSkin.UseFont(words);
        words.rectTransform.sizeDelta = box;
        words.fontSize = size;
        words.fontStyle = FontStyles.Bold;
        words.alignment = TextAlignmentOptions.Center;
        words.textWrappingMode = TextWrappingModes.Normal;
        words.enableAutoSizing = true;   // the box is the board: words never run past it
        words.fontSizeMax = size;
        words.fontSizeMin = size * .35f;
        words.color = colour;
        words.text = text;
        words.raycastTarget = false;
        return words;
    }
}
