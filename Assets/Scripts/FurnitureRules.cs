using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// ---------------------------------------------------------------------------
// WHERE A PIECE OF FURNITURE MAY GO (24 Oct 2026; furniture-spec.md §4.2, §1.3 "Green or red, and why")
//
// One set of rules for the ghost (ArrangeMode), the layout (CafeLayout), the steps (Furniture 1-3) and the labs, so what the
// player may build is exactly what the café's own editor steps were allowed to build. Its Python twin is
// Tools/Furniture/furniture_rules.py: it reads the Edit-mode check's own café (FurnitureRulesCheck) and gives every number the
// labs expect; it holds the rules as built on 24 Oct too, and proves itself on them.
//
// TRIMMED TO THE GAP, THE SEAT'S ROOM AND "EVERY PLACE REACHABLE" (7 Nov 2026, Round 4 F; his D2 A of 1 Nov, unlocked by his
// l4 a of 6 Nov). His 1 Nov playtest, N059: "'Keep the way from the door clear.' That truly I'm not a fan of. I want the
// players to have freedom to put items wherever they want... NPCs should know that there's a table here and just walk around
// it." N161: "we're 45% there". About 45 red plates in 153 s for three pieces (Theme 8). The rules he hit most were the
// guards, not the walkers: the aisle and the aprons were copied from the café's own layout checks to keep a straight lane
// from the door to the queue; they are not what makes guests walk round tables (every piece carves its own hole in the
// routes, and "every place reachable" is what guarantees nobody is walled in: engineering-E2 N1). So now a piece must:
//   FLOOR    stand on the customer floor: inside the room, south of the counter's front less a seat's 0.40 ("Off the café
//            floor"); a wall piece with its back on the west or the east wall ("Needs a side wall"). The walls are walls;
//   QUEUE    keep the queue's clear zone (x -2.6..2.6 from z 11.3, and 0.90 m from each queue place): "Keep the queue clear".
//            Of the three aprons only the queue's stays (D2 A): the line of people at the till is a place, not a guard;
//   GAP (R2) keep 0.10 m from any other solid and from the walls ("Too close · Bistro table"); bays may touch bays;
//   SEATS (R5, "the seat's room") give every seat and every waiting spot the room a person needs to stand there and sit
//            down: 0.40 m clear round its stand point (Seats 1's NavMargin, the routes' 0.35 agent and a little), its own and
//            every other piece's alike ("No room to sit", "Blocks a seat", "Blocks a waiting spot"), and 0.70 m between two
//            people's spots ("Seats too close", "Blocks a waiting spot"). The 0.75 / 0.80 / 1.05 m of the old R4 and R5 were
//            the café editor's guards, not a person's room;
//   REACH (R6a) leave every seat, waiting spot, queue place and station reached from the door by a 0.35 m walker ("Blocks
//            someone's way"; "Blocks the door" when nothing inside is reached at all);
//   MONEY   the till ("You need $X more").
// GONE: R3 (the door-to-counter aisle and the walks to the queue), the Ace's-way and repair-bar aprons, R4's 1.0 m from the
// door (the door is a way, and REACH guards it), and the guards' larger distances.
// YELLOW: R6b, "Ace can pass a full café" (with every place taken, Ace still comes within 2.05 m of each), no longer refuses:
// the ghost goes yellow, the plate says "Tight for Ace", and the piece goes down anyway (D2 A). Result.warning carries it.
// FLAT PIECES (a rug, the décor of l4 a): a solid no taller than 6 cm is walked over, as the fixed map has always treated the
// café's own rugs and mats (BuildMap): it keeps the floor, it may not lie on another flat piece, and nothing else.
// EIGHTH TURNS (his l4 a, 6 Nov, "We can press triangle to just turn. It just goes left and right. It doesn't go full 360";
// his f2 of 24 Oct, "a 25 cm grid with quarter turns", superseded by his own pick). The rules use boxes square to the room. A
// piece turned 45 degrees is judged on each of its boxes' bounding boxes (PlacedPiece.ToWorld: exact at quarter turns, a little
// larger than the piece at an eighth): conservative, so a green spot is always a true one. One exception, because it would
// be untrue: a piece's own chairs never block its own seats (it is rigid), so its own stand points are judged against its own
// boxes in its own frame (Shape.ownBoxes / ownStands), exact at any turn.
//
// THE PLATE: "when red, the plate says the one reason in at most four words and the blocking thing flashes" (D2 A, Theme 8:
// "He read 'Keep the way from the door clear' as the game's opinion, because nothing showed him the way"). The first rule a
// candidate breaks gives its words (at most four: AllWords is checked) and what's in the way: Result.inTheWay (a box; round
// for a person's place), and Result.blocker when it is another piece (Arrange lights that piece's outline).
//
// HOW IT RUNS. The floor map is built once when Arrange opens (BuildMap): every solid that isn't a piece or a dust sheet
// (walls, counters, the bins, P2's shelves behind the counter...), the people's places, the door and Ace's start. Physics is
// asked once there (the two grids' fixed cells, the way the guards ask it), then never per ghost: a candidate is its boxes and
// stand points at a pose, and the local rules are box and point distances; REACH and Ace's pass rasterise every piece's boxes
// onto the two grids and flood them. A few milliseconds, only when the ghost moves to another cell or turns. The routes
// themselves are carved by each piece at run time (NavMeshObstacle, turned with the piece), so in Edit Mode, where nothing
// carves, the steps and the labs ask these rules. MapFromData builds the same map from plain data (no scene): the Edit-mode
// check (Fixit Fidget > Checks > Furniture rules) and the twin.
// ---------------------------------------------------------------------------
public static class FurnitureRules
{
    public enum Verdict
    {
        Fits, OffTheFloor, QueueApron, AceWay, RepairBar, TooClose, Aisle, BlocksAChair,
        NearWaiting, NearQueue, NearDoor, NoRoomToSit, NearSeat, BlocksAWay, AceCantPass, NotEnoughMoney,
        /// <summary>7 Nov 2026: REACH broken at the door itself (nothing inside is reached any more).</summary>
        BlocksTheDoor,
        // AceWay, RepairBar, Aisle, NearDoor and AceCantPass are no longer given (D2 A); kept so older labs and reports still read.
    }

    /// <summary>A verdict, its words for the plate, and what's in the way (to light up). CheckWholeLayout also counts.</summary>
    public struct Result
    {
        public Verdict verdict;
        public string words;
        public Bounds inTheWay;
        /// <summary>7 Nov 2026: what's in the way is a person's place (a seat's or a waiting spot's room): Arrange draws a ring.</summary>
        public bool round;
        /// <summary>7 Nov 2026: it fits, with a warning (D2 A's yellow: "Tight for Ace"): placed anyway, the words say why.</summary>
        public bool warning;
        /// <summary>7 Nov 2026: the piece it's too close to, or whose seat it blocks (null for the room's own things).</summary>
        public PlacedPiece blocker;
        /// <summary>REACH: places reached from the door, of how many (CheckWholeLayout and every full check).</summary>
        public int reached, places;
        /// <summary>Ace's pass: places Ace comes within reach of with every one taken, of how many.</summary>
        public int served, servedOf;
        public bool Fits => verdict == Verdict.Fits;
        /// <summary>Fits with nothing to say (green, not yellow).</summary>
        public bool Green => Fits && !warning;
        public override string ToString() => Fits ? (warning ? $"fits (yellow: \"{words}\")" : "fits") : $"{verdict}: \"{words}\"";
    }

    /// <summary>The ghost's cell, metres: the pivot jumps from one to the next, square to the room (x from the door's middle,
    /// z from the shop front).</summary>
    public const float Grid = .25f;

    /// <summary>7 Nov 2026 (his l4 a): a turn is an eighth, 45 degrees.</summary>
    public const float TurnStep = 45f;

    // ================================================================== the numbers (with where they come from)

    /// <summary>The room (CafeDaylight.CafeInside) and the counter's front (Seats 1, Bar 1).</summary>
    public const float RoomX0 = -7.4f, RoomX1 = 7.4f, RoomZ0 = .1f, CounterFront = 13.3f;
    /// <summary>The side walls' faces: where a wall piece's back stands (the banquette at x -7.40, the window counter at +7.40).</summary>
    public const float WestWall = -7.40f, EastWall = 7.40f;
    /// <summary>A wall piece turned to face the room: +Z (its front) east from the west wall, west from the east wall.</summary>
    public const float WestWallYaw = 90f, EastWallYaw = 270f;
    const float Eps = .001f;

    /// <summary>The queue's clear zone in front of the till (the one apron D2 A keeps).</summary>
    public const float QueueX0 = -2.6f, QueueX1 = 2.6f, QueueZ0 = 11.3f;

    /// <summary>R2: the gap kept round every solid (Lived in 2's FreeMargin).</summary>
    public const float FreeMargin = .10f;
    /// <summary>
    /// The door-to-counter aisle and the half-width of the walks to the queue: no longer a rule (D2 A). Kept as numbers because
    /// Furniture 3's survey still keeps its dust sheets off the old aisle (FurnitureSteps.SheetClearances).
    /// </summary>
    public const float LaneX0 = -1f, LaneX1 = 1f, LaneZ0 = -1.2f, LaneZ1 = 12.5f, QueueWalkHalf = .6f;
    /// <summary>
    /// The old R4's people's places (CafeFurnishing.BuildKeepClear). Only KeepQueue is a rule now (the queue's zone); the rest
    /// stay as numbers for Furniture 3's survey (KeepDoor) and the labs' reports.
    /// </summary>
    public const float KeepSeat = .75f, KeepWaiting = .80f, KeepQueue = .90f, KeepDoor = 1f;
    /// <summary>A seat's room (Seats 1): 0.40 m round a stand point, 0.70 between two, 0.90 from a queue place. SeatToWaiting
    /// (1.05, the old R5) is no longer a rule: a waiting spot is a person's spot like a seat's (SeatClaim).</summary>
    public const float NavMargin = .40f, SeatClaim = .70f, SeatToWaiting = 1.05f, SeatToQueue = .90f;
    /// <summary>REACH: the routes' agent, the NavMesh's sample radius (ValidateLayout's 0.22).</summary>
    public const float Walker = .35f, SampleReach = .22f;
    /// <summary>Ace's pass: the guard's numbers (AcesCafeLayoutSetup.ValidateOccupiedCirculationV2).</summary>
    public const float BodyEnvelope = .65f, GuardPad = .03f, Reach = 2.05f;
    /// <summary>A solid this low or lower is walked over (a rug, a mat), as BuildMap has always treated the floor's own.</summary>
    public const float FlatTop = .06f;

    // The two grids: the routes' (F's model, 147 x 200) and the guard's own (73 x 109).
    public const float RouteStep = .10f, RouteMinX = -7.3f, RouteMinZ = -2.0f;
    public const int RouteCols = 147, RouteRows = 200;
    public const float GuardStep = .20f, GuardMinX = -7.2f, GuardMinZ = -3.8f;
    public const int GuardCols = 73, GuardRows = 109;

    /// <summary>A bay's own boards: a bay may touch another bay (they join into one run: BanquetteRun).</summary>
    public const string BayPart = "bay";

    // The words (each at most four: the plate is read at a glance; AllWords is checked).
    public const string OffFloorWords = "Off the café floor", SideWallWords = "Needs a side wall", QueueWords = "Keep the queue clear",
        SeatWords = "Blocks a seat", WaitingWords = "Blocks a waiting spot", SitWords = "No room to sit", ClaimWords = "Seats too close",
        WayWords = "Blocks someone's way", DoorWords = "Blocks the door", TightWords = "Tight for Ace";
    /// <summary>"Too close · Bistro table": the thing's own name after the dot, as the plate's name line reads.</summary>
    public const string TooCloseWords = "Too close · ";

    // ================================================================== the data core

    /// <summary>A candidate or a placed piece: its solids (world boxes), its seats' stand points, what each solid is.</summary>
    public struct Shape
    {
        public string name;
        public List<Bounds> solids;
        public List<Vector3> stands;
        public bool againstAWall;
        /// <summary>What each solid is (parallel to solids; BayPart for a bay's boards). May be null.</summary>
        public List<string> parts;
        /// <summary>
        /// 7 Nov 2026 (eighth turns): its solids and stand points in its own frame (parallel to solids and stands), so its own
        /// seats are judged against its own boxes exactly at any turn. Null: judged on the world boxes (exact at quarter turns).
        /// </summary>
        public List<Bounds> ownBoxes;
        public List<Vector3> ownStands;
        /// <summary>7 Nov 2026: the placed piece it is (ShapesOf), so a verdict can name and light it. Null for a candidate.</summary>
        public PlacedPiece piece;

        public bool PartIsBay(int i) => parts != null && i < parts.Count && parts[i] == BayPart;
    }

    /// <summary>The café's floor as the rules see it: built once per Arrange (BuildMap) or from data (MapFromData).</summary>
    public sealed class FloorMap
    {
        public readonly List<Bounds> fixedSolids = new List<Bounds>();
        public readonly List<string> fixedNames = new List<string>();
        public readonly List<bool> fixedIsWall = new List<bool>();
        public readonly List<Vector3> waiting = new List<Vector3>();
        public readonly List<Vector3> queue = new List<Vector3>();
        public readonly List<Vector3> stations = new List<Vector3>();
        /// <summary>Seats that aren't on any piece (the repair bar's three): people's places like any seat's.</summary>
        public readonly List<Vector3> fixedSeatStands = new List<Vector3>();
        public Vector3 door, aceStart;
        public float aceRadius = .35f, aceHeight = 2f, floorY;
        /// <summary>Cells a fixed solid blocks: the routes' (a 0.35 m walker) and the guard's (Ace's capsule + 0.03).</summary>
        public bool[] routeFixed = new bool[RouteCols * RouteRows];
        public bool[] guardFixed = new bool[GuardCols * GuardRows];
        /// <summary>
        /// The boxes on the dust sheets still lying, each with its sheet's floor. 7 Nov 2026 (his N028, "I'm just not a fan of how
        /// there's just these boxes"; D2 A: plain sheets): the sheets' boxes are put away at run time (DustSheet.Awake), so a
        /// built map finds none (BuildMap skips a collider whose object is off); data may still pass some (an old check's café).
        /// Solid for REACH while their sheet lies, unless the candidate itself would fold it (FoldsSheet).
        /// </summary>
        public readonly List<Bounds> sheetBoxes = new List<Bounds>();
        public readonly List<Rect> sheetAreas = new List<Rect>();
        public readonly List<DustSheet> sheetOf = new List<DustSheet>();
        /// <summary>How it was built ("physics" or "data") and how long it took, for the reports.</summary>
        public string how = "";
        public float milliseconds;

        // Working arrays, kept so a check allocates nothing after the first.
        internal readonly bool[] routeBlocked = new bool[RouteCols * RouteRows];
        internal readonly bool[] routeSeen = new bool[RouteCols * RouteRows];
        internal readonly bool[] guardClear = new bool[GuardCols * GuardRows];
        internal readonly bool[] guardSeen = new bool[GuardCols * GuardRows];
        internal readonly Queue<int> frontier = new Queue<int>(4096);
        internal readonly List<Vector3> targets = new List<Vector3>(64);
        internal readonly List<Vector3> served = new List<Vector3>(64);
        internal readonly List<PlacedPiece> servedPiece = new List<PlacedPiece>(64);

        public int FixedCount => fixedSolids.Count;
    }

    /// <summary>
    /// The map from plain data, with no scene (the Edit-mode check): the fixed solids, the people's places, the door and Ace's
    /// start. Both grids' fixed cells come from the solids' boxes (solids lower than a step are walked over). The names go
    /// through the plate's own naming (FriendlyName), as a built map's do.
    /// </summary>
    public static FloorMap MapFromData(IReadOnlyList<Bounds> fixedSolids, IReadOnlyList<Vector3> waitingSpots,
                                       IReadOnlyList<Vector3> queuePlaces, IReadOnlyList<Vector3> stationStands,
                                       Vector3 door, Vector3 aceStart,
                                       IReadOnlyList<Vector3> fixedSeatStands = null, IReadOnlyList<string> fixedNames = null,
                                       IReadOnlyList<Bounds> sheetBoxes = null, IReadOnlyList<Rect> sheetAreas = null)
    {
        float started = Time.realtimeSinceStartup;
        var map = new FloorMap { door = door, aceStart = aceStart, how = "data" };
        if (sheetAreas != null)
            for (int i = 0; i < sheetAreas.Count; i++)
            {
                if (sheetBoxes == null || i >= sheetBoxes.Count) continue;   // plain sheets (7 Nov 2026): nothing on them
                map.sheetBoxes.Add(sheetBoxes[i]);
                map.sheetAreas.Add(sheetAreas[i]);
                map.sheetOf.Add(null);
            }
        if (fixedSolids != null)
            for (int i = 0; i < fixedSolids.Count; i++)
                AddFixed(map, fixedSolids[i], FriendlyName(fixedNames != null && i < fixedNames.Count ? fixedNames[i] : ""));
        if (waitingSpots != null) map.waiting.AddRange(waitingSpots);
        if (queuePlaces != null) map.queue.AddRange(queuePlaces);
        if (stationStands != null) map.stations.AddRange(stationStands);
        if (fixedSeatStands != null) map.fixedSeatStands.AddRange(fixedSeatStands);
        for (int i = 0; i < map.fixedSolids.Count; i++)
        {
            Bounds b = map.fixedSolids[i];
            if (BlocksWalker(b)) Rasterise(map.routeFixed, RouteMinX, RouteMinZ, RouteStep, RouteCols, RouteRows, b, Walker);
            if (BlocksAce(map, b)) Rasterise(map.guardFixed, GuardMinX, GuardMinZ, GuardStep, GuardCols, GuardRows, b, map.aceRadius + GuardPad);
        }
        map.milliseconds = (Time.realtimeSinceStartup - started) * 1000f;
        return map;
    }

    /// <summary>
    /// The map from the open scene (Arrange's, the steps', the labs'): every collider over the room that isn't a piece, a
    /// dust sheet, a person, Ace or a cup; the people's places; the door (SpawnPoint) and Ace's start (CafeLayout keeps it from
    /// the scene's load). The two grids' fixed cells are asked of physics once, as the guards ask it.
    /// </summary>
    public static FloorMap BuildMap() => BuildMap(null, null);

    /// <summary>
    /// The same, with more that isn't fixed: colliders and seats that will be pieces but aren't yet (Furniture 0's and 1's
    /// survey asks the rules about the café's sets before they become pieces).
    /// </summary>
    public static FloorMap BuildMap(ICollection<Collider> alsoNotFixed, ICollection<TableSeat> alsoNotFixedSeats)
    {
        float started = Time.realtimeSinceStartup;
        Physics.SyncTransforms();
        var map = new FloorMap { how = "physics" };

        // What isn't fixed: the pieces (on or off), the dust sheets and their boxes, people, Ace, the cups.
        var ignored = new HashSet<Collider>();
        if (alsoNotFixed != null) foreach (Collider c in alsoNotFixed) if (c != null) ignored.Add(c);
        foreach (PlacedPiece p in Object.FindObjectsByType<PlacedPiece>(FindObjectsInactive.Include))
            foreach (Collider c in p.GetComponentsInChildren<Collider>(true)) ignored.Add(c);
        foreach (DustSheet s in Object.FindObjectsByType<DustSheet>(FindObjectsInactive.Include))
            foreach (Collider c in s.GetComponentsInChildren<Collider>(true))
            {
                ignored.Add(c);
                // 7 Nov 2026 (plain sheets): a box stack put away (DustSheet.Awake) is nothing on the floor.
                if (!s.Lying || !c.enabled || c.isTrigger || !c.gameObject.activeInHierarchy) continue;
                map.sheetBoxes.Add(c.bounds);
                map.sheetAreas.Add(s.Area);
                map.sheetOf.Add(s);
            }
        foreach (NavMeshAgent a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Exclude))
            foreach (Collider c in a.GetComponentsInChildren<Collider>(true)) ignored.Add(c);
        foreach (DirtyCup cup in Object.FindObjectsByType<DirtyCup>(FindObjectsInactive.Exclude))
            foreach (Collider c in cup.GetComponentsInChildren<Collider>(true)) ignored.Add(c);
        PlayerMovement ace = Object.FindAnyObjectByType<PlayerMovement>();
        if (ace != null)
        {
            foreach (Collider c in ace.GetComponentsInChildren<Collider>(true)) ignored.Add(c);
            CharacterController body = ace.GetComponent<CharacterController>();
            if (body != null)
            {
                map.aceRadius = PlayerMovement.RadiusFor(body);
                map.aceHeight = Mathf.Max(body.height * Mathf.Abs(body.transform.lossyScale.y), map.aceRadius * 2f);
            }
        }
        GameObject floor = GameObject.Find("Floor");
        map.floorY = floor != null ? floor.transform.position.y : 0f;

        // The fixed solids over the room, for R2 and the plates' names.
        foreach (Collider c in Physics.OverlapBox(new Vector3(0f, 1f, 7f), new Vector3(8f, 1f, 11f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c == null || ignored.Contains(c) || !c.enabled) continue;
            if (c.GetComponentInParent<CustomerBrain>() != null || c.GetComponentInParent<PatronBrain>() != null) { ignored.Add(c); continue; }
            Bounds b = c.bounds;
            if (b.max.y <= map.floorY + FlatTop) continue;   // the floor itself, rugs, mats: walked over
            AddFixed(map, b, FriendlyName(c.transform));
        }

        // The people's places.
        foreach (WaitingSpot w in Object.FindObjectsByType<WaitingSpot>(FindObjectsInactive.Exclude))
        {
            if (w == null || !w.isActiveAndEnabled) continue;
            if (w is TableSeat seat)
            {
                bool piece = seat.GetComponentInParent<PlacedPiece>() != null || (alsoNotFixedSeats != null && alsoNotFixedSeats.Contains(seat));
                if (!piece) map.fixedSeatStands.Add(seat.StandPoint.position);
            }
            else map.waiting.Add(w.StandPoint.position);
        }
        CounterQueue queue = Object.FindAnyObjectByType<CounterQueue>();
        if (queue != null)
            foreach (Transform slot in queue.transform) map.queue.Add(slot.position);
        foreach (StationInteractable st in Object.FindObjectsByType<StationInteractable>(FindObjectsInactive.Exclude))
            if (st != null && st.StandPoint != null) map.stations.Add(st.StandPoint.position);
        GameObject spawn = GameObject.Find("SpawnPoint");
        map.door = spawn != null ? spawn.transform.position : new Vector3(0f, .06f, -1.2f);
        map.aceStart = CafeLayout.Instance != null ? CafeLayout.Instance.AceStart
                     : ace != null ? ace.transform.position : new Vector3(0f, 1f, 15.15f);

        // The grids' fixed cells, asked of physics once (as the guards ask it).
        var hits = new Collider[24];
        for (int z = 0; z < RouteRows; z++)
            for (int x = 0; x < RouteCols; x++)
            {
                float px = RouteMinX + x * RouteStep, pz = RouteMinZ + z * RouteStep;
                Vector3 bottom = new Vector3(px, map.floorY + .30f + Walker, pz), top = new Vector3(px, map.floorY + 1.9f - Walker, pz);
                map.routeFixed[z * RouteCols + x] = Blocked(Physics.OverlapCapsuleNonAlloc(bottom, top, Walker, hits, ~0, QueryTriggerInteraction.Ignore), hits, ignored);
            }
        float r = map.aceRadius;
        for (int z = 0; z < GuardRows; z++)
            for (int x = 0; x < GuardCols; x++)
            {
                float px = GuardMinX + x * GuardStep, pz = GuardMinZ + z * GuardStep;
                Vector3 bottom = new Vector3(px, map.floorY + .06f + r, pz), top = new Vector3(px, map.floorY + .06f + map.aceHeight - r, pz);
                map.guardFixed[z * GuardCols + x] = Blocked(Physics.OverlapCapsuleNonAlloc(bottom, top, r + GuardPad, hits, ~0, QueryTriggerInteraction.Ignore), hits, ignored);
            }
        map.milliseconds = (Time.realtimeSinceStartup - started) * 1000f;
        return map;
    }

    static bool Blocked(int count, Collider[] hits, HashSet<Collider> ignored)
    {
        if (count >= hits.Length) return true;   // so many things here: treat it as solid, as the guard does
        for (int i = 0; i < count; i++)
            if (hits[i] != null && !ignored.Contains(hits[i])) return true;
        return false;
    }

    static void AddFixed(FloorMap map, Bounds b, string name)
    {
        map.fixedSolids.Add(b);
        // A wall: nothing of it inside the room's open floor (the sills, the window boundaries, the plaster).
        bool wall = b.max.x <= RoomX0 + Eps || b.min.x >= RoomX1 - Eps || b.max.z <= RoomZ0 + .15f;
        map.fixedIsWall.Add(wall);
        map.fixedNames.Add(wall ? "the wall" : string.IsNullOrEmpty(name) ? "something" : name);
    }

    // A solid a walker can't step over (the routes' agent climbs a low step), or that Ace's capsule meets (from 6 cm up).
    static bool BlocksWalker(Bounds b) => b.max.y > .30f && b.min.y < 1.9f;
    static bool BlocksAce(FloorMap map, Bounds b) => b.max.y > map.floorY + .06f && b.min.y < map.floorY + .06f + map.aceHeight;

    // What the plate calls a fixed thing ("Too close · Counter"), from its name and its parents' names.
    static string FriendlyName(Transform t)
    {
        string all = "";
        for (Transform p = t; p != null; p = p.parent) all += " " + p.name;
        return FriendlyName(all);
    }

    /// <summary>The same from a name (MapFromData, the Edit-mode check): "the counter", "the stool", "the wall"... or "something".</summary>
    public static string FriendlyName(string all)
    {
        all = all ?? "";
        if (all.StartsWith("the ", System.StringComparison.Ordinal)) return all;   // already the plate's
        if (all.Contains("Counter") || all.Contains("counter") || all.Contains("Workbench")) return "the counter";
        if (all.Contains("BinStation") || all.Contains("Bin")) return "the bins";
        if (all.Contains("door")) return "the door";
        if (all.Contains("plaster") || all.Contains("sill") || all.Contains("Window collision")) return "the wall";
        if (all.Contains("Shelf") || all.Contains("shelf")) return "the shelf";
        if (all.Contains("Plant") || all.Contains("plant")) return "the plant";
        if (all.Contains("Stool") || all.Contains("stool")) return "the stool";   // 7 Nov 2026: the repair bar's stools
        if (all.Contains("Lamp") || all.Contains("lamp")) return "the lamp";      // 7 Nov 2026: the lounge's floor lamp
        return "something";
    }

    /// <summary>A name as the plate writes it after "Too close · ": "the counter" -> "Counter", "Bistro table" as it is.</summary>
    public static string PlateName(string name)
    {
        string n = string.IsNullOrEmpty(name) ? "something" : name;
        if (n.StartsWith("the ", System.StringComparison.Ordinal)) n = n.Substring(4);
        return n.Length == 0 ? n : char.ToUpperInvariant(n[0]) + n.Substring(1);
    }

    // ================================================================== the checks, on plain shapes

    /// <summary>
    /// Whether <paramref name="candidate"/> may stand where it is, against <paramref name="layout"/> (every other piece that is on;
    /// leave the one being moved out), with <paramref name="money"/> in the till for its <paramref name="price"/>. The first rule
    /// it breaks, with its words; or Fits, perhaps with a warning (yellow).
    /// </summary>
    public static Result Check(FloorMap map, IReadOnlyList<Shape> layout, Shape candidate, int price = 0, int money = int.MaxValue)
    {
        Result r = Local(map, layout, candidate);
        if (!r.Fits) return r;
        r = Guards(map, layout, candidate, true);
        if (!r.Fits) return r;
        if (price > money) return Say(Verdict.NotEnoughMoney, $"You need ${price - money} more", default);
        return r;
    }

    /// <summary>Both guards on a whole layout (the steps and the labs): every place reached from the door (red when not), and
    /// served with them all taken (yellow when not).</summary>
    public static Result CheckWholeLayout(FloorMap map, IReadOnlyList<Shape> layout) => Guards(map, layout, default, false);

    /// <summary>The local rules alone, no guards and no money: boxes and points only, a few microseconds (Arrange's search for
    /// where a new piece's ghost first waits tries every cell with this, then asks the whole Check of the few that pass).</summary>
    public static Result CheckLocal(FloorMap map, IReadOnlyList<Shape> layout, Shape candidate) =>
        map == null ? Say(Verdict.OffTheFloor, OffFloorWords, default) : Local(map, layout, candidate);

    /// <summary>Taller than a rug or a mat: something people walk round, not over.</summary>
    public static bool Tall(Bounds b) => b.max.y > FlatTop;

    // FLOOR, QUEUE, GAP and SEATS: boxes and points.
    static Result Local(FloorMap map, IReadOnlyList<Shape> layout, Shape c)
    {
        if (c.solids == null) c.solids = new List<Bounds>();
        if (c.stands == null) c.stands = new List<Vector3>();
        // FLOOR, and the queue's zone (a flat piece only keeps the floor: people walk over a rug).
        foreach (Bounds b in c.solids)
        {
            if (b.min.x < RoomX0 - Eps || b.max.x > RoomX1 + Eps || b.min.z < RoomZ0 - Eps || b.max.z > CounterFront - NavMargin + Eps)
                return Say(Verdict.OffTheFloor, OffFloorWords, b);
            if (!Tall(b)) continue;
            if (b.max.x > QueueX0 && b.min.x < QueueX1 && b.max.z > QueueZ0 && b.min.z < CounterFront)
                return Say(Verdict.QueueApron, QueueWords, QueueBox());
        }
        // GAP, then the seats' room, solid by solid (the first one broken is the plate's).
        for (int i = 0; i < c.solids.Count; i++)
        {
            Bounds b = c.solids[i];
            bool bay = c.PartIsBay(i), tall = Tall(b);
            if (layout != null)
                foreach (Shape o in layout)
                {
                    if (o.solids == null) continue;
                    for (int j = 0; j < o.solids.Count; j++)
                    {
                        if (tall != Tall(o.solids[j])) continue;   // a rug under a table: one stands on the other
                        float margin = !tall || bay && o.PartIsBay(j) ? 0f : FreeMargin;
                        if (Gap(b, o.solids[j]) < margin - Eps)
                        {
                            Result near = Say(Verdict.TooClose, TooCloseWords + PlateName(o.name), o.solids[j]);
                            near.blocker = o.piece;
                            return near;
                        }
                    }
                }
            if (!tall) continue;   // a flat piece keeps nothing else apart
            for (int j = 0; j < map.fixedSolids.Count; j++)
            {
                if (c.againstAWall && map.fixedIsWall[j]) continue;
                if (!Tall(map.fixedSolids[j])) continue;
                if (Gap(b, map.fixedSolids[j]) < FreeMargin - Eps)
                    return Say(Verdict.TooClose, TooCloseWords + PlateName(map.fixedNames[j]), map.fixedSolids[j]);
            }
            if (layout != null)
                foreach (Shape o in layout)
                    if (o.stands != null)
                        foreach (Vector3 s in o.stands)
                            if (Flat(s, b) < NavMargin - Eps)
                            {
                                Result seat = Say(Verdict.BlocksAChair, SeatWords, Around(s, NavMargin), true);
                                seat.blocker = o.piece;
                                return seat;
                            }
            foreach (Vector3 s in map.fixedSeatStands)
                if (Flat(s, b) < NavMargin - Eps) return Say(Verdict.BlocksAChair, SeatWords, Around(s, NavMargin), true);
            foreach (Vector3 w in map.waiting)
                if (Flat(w, b) < NavMargin - Eps) return Say(Verdict.NearWaiting, WaitingWords, Around(w, NavMargin), true);
            foreach (Vector3 q in map.queue)
                if (Flat(q, b) < KeepQueue - Eps) return Say(Verdict.NearQueue, QueueWords, Around(q, KeepQueue), true);
        }
        // SEATS: its own stand points.
        for (int k = 0; k < c.stands.Count; k++)
        {
            Vector3 s = c.stands[k];
            if (s.x < RoomX0 + NavMargin - Eps || s.x > RoomX1 - NavMargin + Eps || s.z < RoomZ0 + NavMargin - Eps || s.z > CounterFront - NavMargin + Eps)
                return Say(Verdict.NoRoomToSit, SitWords, Around(s, NavMargin), true);
            for (int j = 0; j < map.fixedSolids.Count; j++)
                if (Tall(map.fixedSolids[j]) && Flat(s, map.fixedSolids[j]) < NavMargin - Eps) return Say(Verdict.NoRoomToSit, SitWords, map.fixedSolids[j]);
            if (layout != null)
                foreach (Shape o in layout)
                    if (o.solids != null)
                        foreach (Bounds b in o.solids)
                            if (Tall(b) && Flat(s, b) < NavMargin - Eps)
                            {
                                Result sit = Say(Verdict.NoRoomToSit, SitWords, b);
                                sit.blocker = o.piece;
                                return sit;
                            }
            // Its own chairs never block its own seats: in its own frame when it has one (exact at any turn).
            if (c.ownBoxes != null && c.ownStands != null && k < c.ownStands.Count)
            {
                Vector3 own = c.ownStands[k];
                for (int j = 0; j < c.ownBoxes.Count; j++)
                    if (Tall(c.ownBoxes[j]) && Flat(own, c.ownBoxes[j]) < NavMargin - Eps)
                        return Say(Verdict.NoRoomToSit, SitWords, j < c.solids.Count ? c.solids[j] : Around(s, NavMargin));
            }
            else
                foreach (Bounds b in c.solids)
                    if (Tall(b) && Flat(s, b) < NavMargin - Eps) return Say(Verdict.NoRoomToSit, SitWords, b);
            if (layout != null)
                foreach (Shape o in layout)
                    if (o.stands != null)
                        foreach (Vector3 t in o.stands)
                            if (FlatPoints(s, t) < SeatClaim - Eps)
                            {
                                Result claim = Say(Verdict.NearSeat, ClaimWords, Around(t, SeatClaim), true);
                                claim.blocker = o.piece;
                                return claim;
                            }
            foreach (Vector3 t in map.fixedSeatStands)
                if (FlatPoints(s, t) < SeatClaim - Eps) return Say(Verdict.NearSeat, ClaimWords, Around(t, SeatClaim), true);
            foreach (Vector3 w in map.waiting)
                if (FlatPoints(s, w) < SeatClaim - Eps) return Say(Verdict.NearWaiting, WaitingWords, Around(w, SeatClaim), true);
            foreach (Vector3 q in map.queue)
                if (FlatPoints(s, q) < SeatToQueue - Eps) return Say(Verdict.NearQueue, QueueWords, Around(q, SeatToQueue), true);
        }
        return Say(Verdict.Fits, "", default);
    }

    // REACH and Ace's pass on the layout (and the candidate, if given). A flat piece is walked over: it blocks no one.
    static Result Guards(FloorMap map, IReadOnlyList<Shape> layout, Shape candidate, bool withCandidate)
    {
        // ---- the places: every seat (pieces', the candidate's, the fixed ones), waiting spot and queue place; stations for REACH ----
        List<Vector3> served = map.served;
        List<PlacedPiece> servedPiece = map.servedPiece;
        served.Clear();
        servedPiece.Clear();
        if (layout != null)
            foreach (Shape o in layout)
                if (o.stands != null)
                    foreach (Vector3 s in o.stands) { served.Add(s); servedPiece.Add(o.piece); }
        if (withCandidate && candidate.stands != null)
            foreach (Vector3 s in candidate.stands) { served.Add(s); servedPiece.Add(null); }
        int placesOfPeople = served.Count;
        served.AddRange(map.fixedSeatStands);
        served.AddRange(map.waiting);
        served.AddRange(map.queue);
        List<Vector3> reached = map.targets;
        reached.Clear();
        reached.AddRange(served);
        reached.AddRange(map.stations);

        // ---- REACH: the routes from the door ----
        bool[] blocked = map.routeBlocked;
        System.Array.Copy(map.routeFixed, blocked, blocked.Length);
        if (layout != null)
            foreach (Shape o in layout)
                if (o.solids != null) foreach (Bounds b in o.solids) if (Tall(b)) Rasterise(blocked, RouteMinX, RouteMinZ, RouteStep, RouteCols, RouteRows, b, Walker);
        if (withCandidate && candidate.solids != null)
            foreach (Bounds b in candidate.solids) if (Tall(b)) Rasterise(blocked, RouteMinX, RouteMinZ, RouteStep, RouteCols, RouteRows, b, Walker);
        for (int i = 0; i < map.sheetBoxes.Count; i++)
            if (SheetBoxCounts(map, i, candidate, withCandidate))
                Rasterise(blocked, RouteMinX, RouteMinZ, RouteStep, RouteCols, RouteRows, map.sheetBoxes[i], Walker);
        bool[] seen = map.routeSeen;
        System.Array.Clear(seen, 0, seen.Length);
        int seed = Nearest(blocked, RouteMinX, RouteMinZ, RouteStep, RouteCols, RouteRows, map.door, .5f, inverted: true);
        if (seed >= 0) Flood(map.frontier, blocked, seen, RouteCols, RouteRows, seed, inverted: true);
        int reachedCount = 0;
        Vector3 firstLost = Vector3.zero;
        int firstLostAt = -1;
        bool anyLost = false;
        for (int i = 0; i < reached.Count; i++)
        {
            if (AnyWithin(seen, RouteMinX, RouteMinZ, RouteStep, RouteCols, RouteRows, reached[i], SampleReach)) reachedCount++;
            else if (!anyLost) { anyLost = true; firstLost = reached[i]; firstLostAt = i; }
        }

        // ---- Ace's pass: Ace with every place taken ----
        bool[] clear = map.guardClear;
        float pad = map.aceRadius + GuardPad, envelope = map.aceRadius + BodyEnvelope + GuardPad;
        for (int i = 0; i < clear.Length; i++) clear[i] = !map.guardFixed[i];
        if (layout != null)
            foreach (Shape o in layout)
                if (o.solids != null) foreach (Bounds b in o.solids) if (Tall(b)) RasteriseClear(clear, GuardMinX, GuardMinZ, GuardStep, GuardCols, GuardRows, b, pad);
        if (withCandidate && candidate.solids != null)
            foreach (Bounds b in candidate.solids) if (Tall(b)) RasteriseClear(clear, GuardMinX, GuardMinZ, GuardStep, GuardCols, GuardRows, b, pad);
        for (int i = 0; i < map.sheetBoxes.Count; i++)
            if (SheetBoxCounts(map, i, candidate, withCandidate))
                RasteriseClear(clear, GuardMinX, GuardMinZ, GuardStep, GuardCols, GuardRows, map.sheetBoxes[i], pad);
        foreach (Vector3 p in served) Envelope(clear, GuardMinX, GuardMinZ, GuardStep, GuardCols, GuardRows, p, envelope);
        bool[] gseen = map.guardSeen;
        System.Array.Clear(gseen, 0, gseen.Length);
        int gseed = Nearest(clear, GuardMinX, GuardMinZ, GuardStep, GuardCols, GuardRows, map.aceStart, .75f, inverted: false);
        if (gseed >= 0) Flood(map.frontier, clear, gseen, GuardCols, GuardRows, gseed, inverted: false);
        int servedCount = 0;
        Vector3 firstUnserved = Vector3.zero;
        bool anyUnserved = false;
        foreach (Vector3 p in served)
        {
            if (gseed >= 0 && AnyWithin(gseen, GuardMinX, GuardMinZ, GuardStep, GuardCols, GuardRows, p, Reach)) servedCount++;
            else if (!anyUnserved) { anyUnserved = true; firstUnserved = p; }
        }

        Result r;
        if (anyLost && reachedCount == 0)
            r = Say(Verdict.BlocksTheDoor, DoorWords, DoorBox());   // nothing inside is reached: the doorway itself is shut
        else if (anyLost)
        {
            r = Say(Verdict.BlocksAWay, WayWords, Around(firstLost, .4f), true);
            if (firstLostAt >= 0 && firstLostAt < placesOfPeople) r.blocker = servedPiece[firstLostAt];
        }
        else if (anyUnserved)
        {
            // D2 A: "Ace can pass a full café" becomes a yellow warning, placed anyway.
            r = Say(Verdict.Fits, TightWords, Around(firstUnserved, .4f), true);
            r.warning = true;
        }
        else r = Say(Verdict.Fits, "", default);
        r.reached = reachedCount;
        r.places = reached.Count;
        r.served = servedCount;
        r.servedOf = served.Count;
        return r;
    }

    /// <summary>A stand point this near a sheet folds it too: someone will stand there (the agent's 0.35 and a little).</summary>
    public const float SheetReach = .45f;

    /// <summary>
    /// Whether a piece standing as <paramref name="shape"/> folds the dust sheet on <paramref name="area"/>: its footprint is on
    /// the sheet, or one of its people would stand there (CafeLayout folds it; the guards stop counting its boxes).
    /// </summary>
    public static bool FoldsSheet(Shape shape, Rect area)
    {
        if (shape.solids != null)
            foreach (Bounds b in shape.solids)
                if (b.max.x > area.xMin && b.min.x < area.xMax && b.max.z > area.yMin && b.min.z < area.yMax) return true;
        if (shape.stands != null)
            foreach (Vector3 p in shape.stands)
                if (p.x > area.xMin - SheetReach && p.x < area.xMax + SheetReach && p.z > area.yMin - SheetReach && p.z < area.yMax + SheetReach) return true;
        return false;
    }

    // A sheet's box counts for the guards while its sheet lies and the candidate wouldn't fold it.
    static bool SheetBoxCounts(FloorMap map, int i, Shape candidate, bool withCandidate)
    {
        DustSheet sheet = map.sheetOf[i];
        if (sheet != null && !sheet.Lying) return false;
        return !(withCandidate && FoldsSheet(candidate, map.sheetAreas[i]));
    }

    // ================================================================== the checks, on pieces

    /// <summary>
    /// Whether a piece of <paramref name="kind"/> may stand at <paramref name="pivot"/> turned <paramref name="yaw"/>, against the
    /// pieces in <paramref name="layout"/> that are on (<paramref name="moving"/> left out: the one in hand), with
    /// <paramref name="money"/> in the till (int.MaxValue: a move, which is free).
    /// </summary>
    public static Result Check(FloorMap map, IReadOnlyList<PlacedPiece> layout, FurnitureDefinition kind,
                               Vector3 pivot, float yaw, PlacedPiece moving = null, int money = int.MaxValue)
    {
        if (map == null || kind == null) return Say(Verdict.OffTheFloor, OffFloorWords, default);
        PlacedPiece template = moving != null ? moving : TemplateOf(kind, "");
        if (template == null) return Say(Verdict.OffTheFloor, OffFloorWords, default);
        return Check(map, layout, kind, template, pivot, yaw, moving, money);
    }

    /// <summary>The same with the piece's shape given (a plant's variant, a prefab): <paramref name="template"/> is what stands there.</summary>
    public static Result Check(FloorMap map, IReadOnlyList<PlacedPiece> layout, FurnitureDefinition kind, PlacedPiece template,
                               Vector3 pivot, float yaw, PlacedPiece moving = null, int money = int.MaxValue)
    {
        if (map == null || kind == null || template == null) return Say(Verdict.OffTheFloor, OffFloorWords, default);
        if (kind.againstAWall && !OnASideWall(pivot, yaw))
            return Say(Verdict.OffTheFloor, SideWallWords, default);
        Shape candidate = template.ShapeAt(pivot, yaw);
        candidate.againstAWall = kind.againstAWall;
        candidate.piece = null;   // the candidate is never its own blocker
        return Check(map, ShapesOf(layout, moving), candidate, moving != null ? 0 : PriceToday(kind), money);   // 26 Oct 2026 (Days and first table)
    }

    // ================================================================== the price today (26 Oct 2026 (Days and first table))

    // DAY 1'S FIRST TABLE IS FREE (26 Oct 2026; the studio's call, his to overrule). On his Mac the half-finished café's Day 1
    // closed with $145 in one run and $70 in the other (the second skipped the $55 thrift watch), and with $70 the $80 bistro
    // couldn't be bought: the YOUR CAFÉ badge asked for something he couldn't afford, so the "Build your café" teach failed on
    // luck. A teach must never fail on luck, and the best-selling cozy games give the first build away (Stardew's first seeds,
    // Animal Crossing's first tent). So the first TABLE bought on Day 1 (a kind with seats on sale on Day 1: the bistro or the
    // square table) costs nothing; the plant stays $35. The card and the plate still show what it would have cost, "$80"
    // struck through, then "Free today", so he still learns what tables cost. Prices are back to normal from Day 2, or after
    // that one table, whichever comes first. A free table sells back for $0, never half of a price nobody paid (CafeLayout
    // keeps which pieces were free, in the save: PlacedPieceData.free). One function for every place that asks a price: the
    // placing check (above), the charge (CafeLayout.Buy), the strip's cards and the plate (ArrangeUI, ArrangeMode).

    /// <summary>The day the first table is free (Day 1, the half-finished café's teach).</summary>
    public const int FreeTableDay = 1;

    /// <summary>A table for the free-table rule: a kind with seats, on sale from the free day (the bistro, the square table).</summary>
    public static bool IsFirstDayTable(FurnitureDefinition kind) => kind != null && kind.seats > 0 && kind.forSaleFromDay <= FreeTableDay;

    /// <summary>
    /// What <paramref name="kind"/> costs on <paramref name="day"/> with <paramref name="tableBought"/> (a table already bought
    /// this game): $0 for the first table on Day 1, else its price. Pure, for the Edit-mode check (FurnitureRulesCheck).
    /// </summary>
    public static int PriceOn(FurnitureDefinition kind, int day, bool tableBought)
    {
        if (kind == null) return 0;
        int price = Mathf.Max(0, kind.price);
        return day <= FreeTableDay && !tableBought && IsFirstDayTable(kind) ? 0 : price;
    }

    /// <summary>
    /// What <paramref name="kind"/> costs now (the clock's day; CafeLayout's bought pieces). With no clock (Edit mode, the steps)
    /// it is the full price: the free table is a rule of a day being played.
    /// </summary>
    public static int PriceToday(FurnitureDefinition kind)
    {
        if (kind == null) return 0;
        DayClock clock = DayClock.Instance;
        if (clock == null) return Mathf.Max(0, kind.price);
        CafeLayout layout = CafeLayout.Instance;
        return PriceOn(kind, clock.Day, layout != null && layout.TableBought);
    }

    /// <summary>Free today though it has a price (Day 1's first table).</summary>
    public static bool FreeToday(FurnitureDefinition kind) => kind != null && kind.price > 0 && PriceToday(kind) == 0;

    /// <summary>The price in words, rich text: "$80", or "&lt;s&gt;$80&lt;/s&gt; Free today" for Day 1's first table.</summary>
    public static string PriceWords(FurnitureDefinition kind)
    {
        if (kind == null) return "";
        return FreeToday(kind) ? $"<s>${Mathf.Max(0, kind.price)}</s> {FreeWords}" : "$" + PriceToday(kind);
    }

    /// <summary>The free table's words after its struck price.</summary>
    public const string FreeWords = "Free today";

    /// <summary>Both guards on the pieces in <paramref name="layout"/> that are on.</summary>
    public static Result CheckWholeLayout(FloorMap map, IReadOnlyList<PlacedPiece> layout) =>
        map == null ? Say(Verdict.BlocksAWay, WayWords, default) : CheckWholeLayout(map, ShapesOf(layout, null));

    /// <summary>A kind's shape (its prefab's piece; a plant's variant's).</summary>
    public static PlacedPiece TemplateOf(FurnitureDefinition kind, string variant)
    {
        if (kind == null) return null;
        GameObject prefab = kind.PrefabFor(variant);
        return prefab != null ? prefab.GetComponent<PlacedPiece>() : null;
    }

    /// <summary>The shapes of the pieces that are on, leaving one out (each knows its piece: a verdict can name and light it).</summary>
    public static List<Shape> ShapesOf(IReadOnlyList<PlacedPiece> layout, PlacedPiece leaveOut)
    {
        var shapes = new List<Shape>();
        if (layout == null) return shapes;
        foreach (PlacedPiece p in layout)
            if (p != null && p != leaveOut && p.On)
            {
                Shape s = p.Shape;
                s.piece = p;
                shapes.Add(s);
            }
        return shapes;
    }

    // ================================================================== poses

    /// <summary>A point snapped to the grid (x from the door's middle, z from the shop front), on the floor.</summary>
    public static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Round(p.x / Grid) * Grid, 0f, Mathf.Round(p.z / Grid) * Grid);

    /// <summary>A quarter turn, 0..270 (his f2 of 24 Oct; the steps still square the café's own wall pieces with it).</summary>
    public static float Quarter(float yaw) => Mathf.Repeat(Mathf.Round(yaw / 90f) * 90f, 360f);

    /// <summary>7 Nov 2026 (his l4 a): an eighth turn, 0..315.</summary>
    public static float Eighth(float yaw) => Mathf.Repeat(Mathf.Round(yaw / TurnStep) * TurnStep, 360f);

    /// <summary>Turned an eighth (45, 135, 225 or 315 degrees): the rules judge its boxes' bounding boxes.</summary>
    public static bool Diagonal(float yaw) => Mathf.Abs(Mathf.DeltaAngle(Quarter(yaw), Eighth(yaw))) > 1f;

    /// <summary>A wall piece's pose against the west or the east wall nearest <paramref name="x"/>, at <paramref name="z"/> on the grid.</summary>
    public static void WallPose(float x, float z, out Vector3 pivot, out float yaw)
    {
        bool west = x < 0f;
        pivot = new Vector3(west ? WestWall : EastWall, 0f, Mathf.Round(z / Grid) * Grid);
        yaw = west ? WestWallYaw : EastWallYaw;
    }

    /// <summary>A wall piece's pose is on the west or the east wall, facing the room.</summary>
    public static bool OnASideWall(Vector3 pivot, float yaw)
    {
        float y = Mathf.Repeat(yaw, 360f);
        bool west = Mathf.Abs(pivot.x - WestWall) <= .02f && Mathf.Abs(Mathf.DeltaAngle(y, WestWallYaw)) <= 1f;
        bool east = Mathf.Abs(pivot.x - EastWall) <= .02f && Mathf.Abs(Mathf.DeltaAngle(y, EastWallYaw)) <= 1f;
        return west || east;
    }

    /// <summary>Every verdict's words, for the checks (each at most four words: Words counts them), the longest names included.</summary>
    public static IEnumerable<string> AllWords()
    {
        yield return OffFloorWords;
        yield return SideWallWords;
        yield return QueueWords;
        yield return TooCloseWords + "Window counter";
        yield return TooCloseWords + "Communal table";
        yield return TooCloseWords + PlateName("the counter");
        yield return SeatWords;
        yield return WaitingWords;
        yield return SitWords;
        yield return ClaimWords;
        yield return WayWords;
        yield return DoorWords;
        yield return TightWords;
        yield return "You need $360 more";
    }

    /// <summary>How many words a plate's reason has (the " · " between the reason and a name is not a word).</summary>
    public static int Words(string words)
    {
        int n = 0;
        foreach (string w in (words ?? "").Split(' '))
            foreach (char ch in w)
                if (char.IsLetterOrDigit(ch)) { n++; break; }
        return n;
    }

    // ================================================================== geometry

    static Result Say(Verdict v, string words, Bounds inTheWay, bool round = false) =>
        new Result { verdict = v, words = words ?? "", inTheWay = inTheWay, round = round };

    /// <summary>The flat gap between two boxes (0 when they touch, negative when they overlap: the overlap's smaller depth).</summary>
    public static float Gap(Bounds a, Bounds b)
    {
        float dx = Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x);
        float dz = Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z);
        if (dx < 0f && dz < 0f) return Mathf.Max(dx, dz);
        if (dx >= 0f && dz >= 0f) return Mathf.Sqrt(dx * dx + dz * dz);
        return Mathf.Max(dx, dz);
    }

    /// <summary>A point's flat distance from a box (0 inside it).</summary>
    public static float Flat(Vector3 p, Bounds b)
    {
        float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
        float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static float FlatPoints(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>Whether a box comes within 0.6 m of a walk from the door to <paramref name="queuePlace"/> (the old R3's second half:
    /// no longer a rule; Furniture 3's survey keeps its sheets off it).</summary>
    public static bool OnAWalkToTheQueue(Bounds b, Vector3 queuePlace)
    {
        for (int i = 0; i <= 24; i++)
        {
            float t = i / 24f;
            if (Flat(new Vector3(queuePlace.x * t, 0f, queuePlace.z * t), b) < QueueWalkHalf - Eps) return true;
        }
        return false;
    }

    /// <summary>The queue's clear zone, as a box to light up.</summary>
    public static Bounds QueueBox()
    {
        var b = new Bounds();
        b.SetMinMax(new Vector3(QueueX0, 0f, QueueZ0), new Vector3(QueueX1, .05f, CounterFront));
        return b;
    }

    /// <summary>The doorway, as a box to light up ("Blocks the door").</summary>
    public static Bounds DoorBox()
    {
        var b = new Bounds();
        b.SetMinMax(new Vector3(-1f, 0f, -.3f), new Vector3(1f, .05f, 1f));
        return b;
    }

    static Bounds Around(Vector3 p, float r) => new Bounds(new Vector3(p.x, .02f, p.z), new Vector3(2f * r, .04f, 2f * r));

    // Marks every cell whose centre lies within `pad` (flat) of a box as blocked (true).
    static void Rasterise(bool[] cells, float minX, float minZ, float step, int cols, int rows, Bounds b, float pad)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt((b.min.x - pad - minX) / step)), x1 = Mathf.Min(cols - 1, Mathf.CeilToInt((b.max.x + pad - minX) / step));
        int z0 = Mathf.Max(0, Mathf.FloorToInt((b.min.z - pad - minZ) / step)), z1 = Mathf.Min(rows - 1, Mathf.CeilToInt((b.max.z + pad - minZ) / step));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                if (cells[z * cols + x]) continue;
                if (Flat(new Vector3(minX + x * step, 0f, minZ + z * step), b) < pad) cells[z * cols + x] = true;
            }
    }

    // The same, clearing (false) cells of a "clear" grid.
    static void RasteriseClear(bool[] clear, float minX, float minZ, float step, int cols, int rows, Bounds b, float pad)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt((b.min.x - pad - minX) / step)), x1 = Mathf.Min(cols - 1, Mathf.CeilToInt((b.max.x + pad - minX) / step));
        int z0 = Mathf.Max(0, Mathf.FloorToInt((b.min.z - pad - minZ) / step)), z1 = Mathf.Min(rows - 1, Mathf.CeilToInt((b.max.z + pad - minZ) / step));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                if (!clear[z * cols + x]) continue;
                if (Flat(new Vector3(minX + x * step, 0f, minZ + z * step), b) < pad) clear[z * cols + x] = false;
            }
    }

    // A body's envelope: every cell within `r` of a place is not clear (the guard: point within the envelope).
    static void Envelope(bool[] clear, float minX, float minZ, float step, int cols, int rows, Vector3 p, float r)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - r - minX) / step)), x1 = Mathf.Min(cols - 1, Mathf.CeilToInt((p.x + r - minX) / step));
        int z0 = Mathf.Max(0, Mathf.FloorToInt((p.z - r - minZ) / step)), z1 = Mathf.Min(rows - 1, Mathf.CeilToInt((p.z + r - minZ) / step));
        float r2 = r * r;
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = minX + x * step - p.x, dz = minZ + z * step - p.z;
                if (dx * dx + dz * dz < r2) clear[z * cols + x] = false;
            }
    }

    // The cell nearest `p` within `within` that is open (blocked grids: false; clear grids: true); -1 if none.
    static int Nearest(bool[] cells, float minX, float minZ, float step, int cols, int rows, Vector3 p, float within, bool inverted)
    {
        int best = -1;
        float bestD = within * within;
        int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - within - minX) / step)), x1 = Mathf.Min(cols - 1, Mathf.CeilToInt((p.x + within - minX) / step));
        int z0 = Mathf.Max(0, Mathf.FloorToInt((p.z - within - minZ) / step)), z1 = Mathf.Min(rows - 1, Mathf.CeilToInt((p.z + within - minZ) / step));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                int i = z * cols + x;
                bool open = inverted ? !cells[i] : cells[i];
                if (!open) continue;
                float dx = minX + x * step - p.x, dz = minZ + z * step - p.z, d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; best = i; }
            }
        return best;
    }

    // Four-neighbour flood from `seed` over open cells (blocked grids: false; clear grids: true).
    static void Flood(Queue<int> frontier, bool[] cells, bool[] seen, int cols, int rows, int seed, bool inverted)
    {
        frontier.Clear();
        frontier.Enqueue(seed);
        seen[seed] = true;
        while (frontier.Count > 0)
        {
            int i = frontier.Dequeue(), x = i % cols, z = i / cols;
            if (x > 0) Visit(i - 1);
            if (x < cols - 1) Visit(i + 1);
            if (z > 0) Visit(i - cols);
            if (z < rows - 1) Visit(i + cols);
        }

        void Visit(int n)
        {
            if (seen[n]) return;
            bool open = inverted ? !cells[n] : cells[n];
            if (!open) return;
            seen[n] = true;
            frontier.Enqueue(n);
        }
    }

    // Whether any seen cell lies within `r` of `p`.
    static bool AnyWithin(bool[] seen, float minX, float minZ, float step, int cols, int rows, Vector3 p, float r)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - r - minX) / step)), x1 = Mathf.Min(cols - 1, Mathf.CeilToInt((p.x + r - minX) / step));
        int z0 = Mathf.Max(0, Mathf.FloorToInt((p.z - r - minZ) / step)), z1 = Mathf.Min(rows - 1, Mathf.CeilToInt((p.z + r - minZ) / step));
        float r2 = r * r;
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                if (!seen[z * cols + x]) continue;
                float dx = minX + x * step - p.x, dz = minZ + z * step - p.z;
                if (dx * dx + dz * dz <= r2) return true;
            }
        return false;
    }
}
