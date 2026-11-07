using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// HIS CUPS, LEFT ON THE TABLES AT OPENING (playtest 3, 6 Oct 2026; claude/playtest-3-notes-and-plan.md §5.2)
//
// The morning after the second skip in a row (and every skipped morning after), the café opens with the man at the bins'
// mess: a used cup at every table seat near the door (LodgerDay.LayTheMess). A seat with a cup on it is out of play
// (TableSeat.IsDirty: nobody can sit there), so people who wanted to sit fall through to a loiter spot and drain faster,
// until Ace clears the table. Each table with cups on it has a used-cup badge over it until its chore is done (Juice.Mark),
// because from the overhead camera a cup is a few pixels.
//
// The cups are the café's own paper cups (DrinkLiquidVisual's shell, the one Ace serves in) with the dregs left in: built
// from one shared set of meshes and materials, so nothing is copied, nothing wakes up (a copied drink would have run its
// scripts) and nothing leaks. Made in code while playing; nothing in the scene changes.
//
// GUESTS LEAVE CUPS TOO (24 Oct 2026; Designer P's spec §2.3 and §6.2, one of the four things to do while waiting he chose:
// "clearing tables"). About one seated guest in three, customers as well as patrons, leaves the cup on the table instead of
// binning it at the door (NpcCup.LeaveOnTable, by their movement profile: the Hurried and the Distracted most). The same cup,
// the same rule: the seat is out of play until Ace clears the table (MessTable.Join puts a guest's cup on the table it stands
// on, with its badge). That is also what spreads the drink customers (the 23 Oct run: four in a row at the north banquette
// 2-top in a quiet run): the seat someone just left is dirty, so the next one sits elsewhere. A guest's cups are put away at
// closing (PutAwayGuestsCups); the man's mess keeps its own day (LodgerDay).
//
// CLEARING A TABLE IS TWO TRIPS NOW (Round 4, 7 Nov 2026; his n8 pick, "a": "Carry the cups to the tray, then wipe").
// His 6 Oct call was "one press a table, not one a cup… too much button pressing; the cost is the walk and the minutes": one
// tap on any cup cleared the whole table. On 6 Nov he reversed it himself, on Day 2: "It's a little easy to clean these little
// cups and coffees, like to clear the tables… I would want it to be kind of tedious for the player to have to do it", and "I
// cleared the table in 5 seconds. It's literally just pressing a button." So, with the verbs that exist (pick up, set down, a
// hold), and the presses still few (his 6 Oct point stands: the cost is the walk):
//   1. E at the table (any cup on it, a free hand: N029's rule) gathers its cups into Ace's hand, a small stack (TableCups,
//      carried like the crate of cups and beans). A spill is left where each cup stood. The seats are still out of play.
//   2. He carries them to the return tray by the drinks machine and sets them down (CupReturn: E, "Set the cups down"; the
//      stack goes in with a clink). The seats free up only then.
//   3. He comes back and wipes the table: a short hold (TableWipe: "Hold to wipe the table"), a wipe arc under his hand, the
//      spills going with it, the wood gleaming once, a cloth's hiss. The badge comes down with it: the chore is done.
// About ten seconds a table where it was one press; not longer (the call's own warning: a thirty-second table while the queue
// grows is the Officer's storm-out again). The Now line names each step (Downtime: the cup, then the tray, then the table).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class DirtyCup : Interactable
{
    /// <summary>How full the dregs are (of a full cup), and where that puts them (DrinkLiquidVisual's surface).</summary>
    const float Dregs = .1f;

    /// <summary>The seat it blocks (TableSeat.SetDirty).</summary>
    public TableSeat seat;
    /// <summary>The table it's on: the cups cleared with it (made while playing; never saved).</summary>
    [System.NonSerialized] public MessTable table;

    /// <summary>Still keeping its seat out of play: on the table, or gathered into Ace's hands but not yet at the tray (Round 4).</summary>
    public bool OnTheTable => seat != null && seat.IsDirtyWith(gameObject);

    /// <summary>In Ace's hands, in the stack of its table's cups (Round 4): its seat stays out of play until the tray.</summary>
    public bool Gathered { get; internal set; }

    /// <summary>A guest left it (not the man's mess): put away at closing.</summary>
    public bool FromAGuest { get; private set; }

    // Every cup on a table now (24 Oct 2026, for the Now line and the labs: Downtime.NearestDirtyCup).
    static readonly List<DirtyCup> live = new List<DirtyCup>();
    /// <summary>Every used cup in the café now (his and the guests'; in Ace's hands too, Gathered).</summary>
    public static IReadOnlyList<DirtyCup> Live => live;

    void Awake() { if (!live.Contains(this)) live.Add(this); }

    /// <summary>Puts one of his cups on <paramref name="seat"/>'s table, at its cup spot, turned any old way. The seat is
    /// dirty until the cup's table is cleared. <paramref name="guests"/> (24 Oct 2026): a guest's cup, left as they got up
    /// (NpcCup.LeaveOnTable): it joins the table it stands on (MessTable.Join), badge and all.</summary>
    public static DirtyCup Place(TableSeat seat, bool guests = false)
    {
        if (seat == null || seat.IsDirty) return null;
        Transform spot = seat.CupSpot;
        var go = new GameObject((guests ? "A guest's cup (" : "His cup (") + seat.name + ")");
        go.transform.SetPositionAndRotation(spot.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        Look look = Shared();
        Part(go.transform, "Paper cup", look.shell, look.paper, Vector3.zero, Vector3.one);
        float radius = Mathf.Lerp(.028f, .036f, Dregs);
        Part(go.transform, "Dregs", look.disc, look.dregs, new Vector3(0f, Mathf.Lerp(.012f, .098f, Dregs), 0f), new Vector3(radius, 1f, radius));
        // Something to aim at and stand near: a saucer-sized sphere, solid so the interactor's queries find it whatever
        // the project's trigger setting (it sits in the tabletop; nobody walks through a table).
        var hit = new GameObject("Reach");
        hit.transform.SetParent(go.transform, false);
        hit.transform.localPosition = Vector3.up * .06f;
        hit.AddComponent<SphereCollider>().radius = .2f;
        DirtyCup dirty = go.AddComponent<DirtyCup>();
        dirty.seat = seat;
        seat.SetDirty(go);
        if (guests)
        {
            dirty.FromAGuest = true;
            MessTable.Join(dirty);
        }
        return dirty;
    }

    /// <summary>
    /// The café tidied at closing (24 Oct 2026): the guests' cups go, quietly, their tables' badges with them. Round 4: so do the
    /// cups in Ace's hands (a stack in hand at closing just goes, as the crate of cups and beans does) and every table still
    /// waiting for its wipe (nothing to wipe for once the café is shut). His mess on the tables keeps its own day (LodgerDay).
    /// </summary>
    public static void PutAwayGuestsCups()
    {
        foreach (TableCups stack in FindObjectsByType<TableCups>(FindObjectsInactive.Exclude)) stack.PutAway();
        for (int i = live.Count - 1; i >= 0; i--)
        {
            DirtyCup cup = i < live.Count ? live[i] : null;
            if (cup == null || !cup.FromAGuest) continue;
            if (cup.table != null) cup.table.Clear(false);
            else if (cup.OnTheTable) cup.Remove();
        }
        MessTable.PutAwayWipes();
    }

    public override bool IsAvailable => OnTheTable && !Gathered && (NightWalk.Instance == null || !NightWalk.Instance.Active);

    // 1 Nov 2026 (his playtest, N029: "I shouldn't be allowed to clean the table if I have two cups in my hand."): clearing a
    // table takes a free hand. With both full the words say so (a reason, not a button: PromptIsReason), and E does nothing.
    /// <summary>Both hands full: what the table says instead of "Clear the table".</summary>
    public const string HandsFullWords = "Hands full: set something down first";

    /// <summary>A hand free to clear with (the same test as picking a thing up: ItemInteractable.HandFree).</summary>
    public static bool HandFree
    {
        get
        {
            PlayerCarry carry = PlayerCarry.Current;
            return carry == null || carry.HasSpace;
        }
    }

    public override string Prompt => HandFree ? LodgerStory.ClearPrompt : HandsFullWords;
    public override bool PromptIsReason => !HandFree;

    // Round 4 (n8 a): the press gathers the table's cups into Ace's hand (MessTable.Gather); the tray and the wipe finish it.
    public override void Interact(PlayerInteractor player)
    {
        if (!IsAvailable || !HandFree) return;
        if (table == null) MessTable.Join(this);
        if (table == null) return;
        // The Day labs' autopilot at a person's pace (CafeLabDirector's waiting jobs, B's lab) stands in for the player's hands
        // without walking and knows only this press: for it the press does the whole chore at once (MessTable.ClearAllTheWay: the
        // three steps through the game's own calls), as one press did before, so its hands aren't left holding a table's cups
        // for the rest of the day. A player's press, and every lab that is the player's hands (the autopilot off), gathers.
        // J's request to B (Round 4 report): the autopilot to make the two trips itself; then this goes.
        if (AutopilotsHands) { table.ClearAllTheWay(player); return; }
        // No return tray in this scene (a room without the drinks machine): nowhere to carry them, so the press clears the table
        // as one press did before, rather than leave a table's cups in Ace's hands for good.
        if (CupReturn.Ensure() == null) { table.Clear(true); return; }
        table.Gather(player);
    }

    static bool AutopilotsHands => CafeLab.Active && CafeLabDirector.Instance != null
                                   && CafeLabDirector.Instance.Autopilot && CafeLabDirector.Instance.HumanSpeed;

    /// <summary>The cup goes and its seat is back in play (the tray, MessTable.Clear, a piece of furniture lifted).</summary>
    public void Remove()
    {
        if (OnTheTable) seat.Clean();
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        // Gone some other way (the scene closing): its seat is free and, with the last cup, its table's badge comes down.
        // Only its own seat's mark: a newer cup laid on the same seat in the same frame keeps the seat.
        live.Remove(this);
        if (OnTheTable) seat.Clean();
        if (table != null) table.CupGone(this);
    }

    // ------------------------------------------------------------------ the look, made once

    internal sealed class Look
    {
        public Mesh shell, disc;
        public Material paper, dregs;
        public bool Whole => shell != null && disc != null && paper != null && dregs != null;
    }

    static Look look;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        look = null;
        live.Clear();
        MessTable.ResetOpen();
    }

    internal static Look Shared()
    {
        if (look != null && look.Whole) return look;
        look = new Look
        {
            shell = DrinkLiquidVisual.BuildShell(),
            disc = DrinkLiquidVisual.BuildDisc(),
            paper = DrinkLiquidVisual.MakeMaterial("His cups: paper", DrinkLiquidVisual.PaperColour, .08f),
            dregs = DrinkLiquidVisual.MakeMaterial("His cups: dregs", new Color(.15f, .08f, .04f), .5f),
        };
        return look;
    }

    internal static GameObject Part(Transform parent, string label, Mesh mesh, Material material, Vector3 at, Vector3 scale)
    {
        var part = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localPosition = at;
        part.transform.localScale = scale;
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
        return part;
    }
}

// ---------------------------------------------------------------------------
// THE CUPS ON ONE TABLE: one chore, with one badge over it.
//
// A table is the cups whose cup spots are within TableReach of another cup's (single linkage: four cups round a square
// table chain together; the next table over is further than that). The seats don't know their tables, so this is the
// honest measure; NightTwoCheck lists the tables it finds, seat by seat, so a wrong guess shows in its report.
// 24 Oct 2026 (Days): a guest's cup joins the table it stands on (Join): a table with a cup already on it (by the same
// rule), else a new one with its badge. With the furniture build's placed pieces (F2: PlacedPiece), two seats of one piece
// are one table whatever the distance, and seats of two pieces never are (read by name, so this compiles without it).
//
// ROUND 4 (7 Nov 2026, his n8 a; DirtyCup's header): the chore is three steps, and the table knows which it is at (Now):
// its cups on it (Cups), in Ace's hands (InHand), at the tray with the table still to wipe (ToWipe), done (Done). "Cleared"
// keeps its meaning (no cup of it keeps a seat now: true from the tray on), so LodgerDay's count and the night's labs still
// read it; the badge stays up until the wipe, where the chore ends.
// ---------------------------------------------------------------------------
public sealed class MessTable
{
    /// <summary>Cup spots this near (metres) are on the same table.</summary>
    public const float TableReach = 1f;
    /// <summary>The badge floats this far over the cups (metres).</summary>
    const float BadgeAbove = .3f;
    /// <summary>A spill where a cup stood, until the wipe: its radius (metres) and how far over the tabletop.</summary>
    const float SpillRadius = .034f, SpillLift = .0015f;

    /// <summary>Where a table's chore is (Round 4): its cups on it, in Ace's hands, at the tray with the wipe left, done.</summary>
    public enum Stage { Cups, InHand, ToWipe, Done }

    public readonly List<DirtyCup> cups = new List<DirtyCup>();
    /// <summary>The badge over it (Juice.Mark), or 0: for the checks.</summary>
    public int Badge { get; private set; }
    /// <summary>Where its chore is now (Round 4).</summary>
    public Stage Now { get; private set; } = Stage.Cups;
    /// <summary>The wipe waiting at it once its cups are at the tray (Round 4), or null.</summary>
    public TableWipe WipeSpot { get; private set; }
    /// <summary>The spills where its cups stood, still on the tabletop (Round 4; until the wipe).</summary>
    public int SpillsLeft { get { spills.RemoveAll(s => s == null); return spills.Count; } }

    // Where its cups stood, kept after they've gone (the spills, the wipe, a guest's cup joining it again).
    readonly List<Vector3> spots = new List<Vector3>();
    readonly List<GameObject> spills = new List<GameObject>();

    // The tables with something to do now, his and the guests' (24 Oct 2026; Round 4: cups on them, in Ace's hands, or a wipe).
    static readonly List<MessTable> open = new List<MessTable>();
    /// <summary>The tables with something left to do now (cups on them, in Ace's hands, or a wipe).</summary>
    public static IReadOnlyList<MessTable> Open => open;
    internal static void ResetOpen()
    {
        open.Clear();
        Gatherings = Returns = Wipes = 0;
    }

    /// <summary>This session (Round 4, for the labs): tables whose cups were gathered, set down at the tray, and wiped.</summary>
    public static int Gatherings { get; private set; }
    public static int Returns { get; private set; }
    public static int Wipes { get; private set; }

    // F2's placed furniture piece (24 Oct 2026, the furniture build), found by name so this file compiles before it lands.
    static System.Type pieceType;
    static bool pieceLooked;
    static Component PieceOf(DirtyCup cup)
    {
        if (cup == null || cup.seat == null) return null;
        if (!pieceLooked) { pieceLooked = true; pieceType = System.Type.GetType("PlacedPiece"); }
        return pieceType != null ? cup.seat.GetComponentInParent(pieceType) : null;
    }

    /// <summary>Whether two cups stand on one table: one placed piece (F2's), else within TableReach of each other.</summary>
    public static bool SameTable(DirtyCup a, DirtyCup b)
    {
        if (a == null || b == null) return false;
        Component pa = PieceOf(a), pb = PieceOf(b);
        if (pa != null || pb != null) return pa == pb;
        return (a.transform.position - b.transform.position).sqrMagnitude <= TableReach * TableReach;
    }

    /// <summary>
    /// A guest's cup goes on the table it stands on (24 Oct 2026): one with a cup on it already (his or a guest's), else a new
    /// table with its badge. Round 4: a table whose cups have gone to the tray but that still waits for its wipe takes it too
    /// (its badge is still up): its chore starts again from its cups, the spills staying for the wipe.
    /// </summary>
    public static MessTable Join(DirtyCup cup)
    {
        if (cup == null) return null;
        open.RemoveAll(t => t == null || t.Now == Stage.Done);
        foreach (MessTable t in open)
        {
            bool same = false;
            foreach (DirtyCup other in t.cups)
                if (other != null && other != cup && other.OnTheTable && !other.Gathered && SameTable(cup, other)) { same = true; break; }
            if (!same && t.Now == Stage.ToWipe) same = t.Near(cup.transform.position);
            if (!same) continue;
            t.cups.Add(cup);
            cup.table = t;
            if (t.Now == Stage.ToWipe) t.Reopen();
            t.ShowBadge();
            return t;
        }
        var table = new MessTable();
        table.cups.Add(cup);
        cup.table = table;
        open.Add(table);
        table.ShowBadge();
        return table;
    }

    // Within a table's reach of where one of its cups stood (Round 4: a table without cups left on it).
    bool Near(Vector3 point)
    {
        foreach (Vector3 s in spots)
            if ((s - point).sqrMagnitude <= TableReach * TableReach) return true;
        return false;
    }

    /// <summary>His cups still on it (keeping their seats: on it, or gathered and not yet at the tray).</summary>
    public int CupsLeft
    {
        get
        {
            int n = 0;
            foreach (DirtyCup cup in cups) if (cup != null && cup.OnTheTable) n++;
            return n;
        }
    }

    /// <summary>No cup of it keeps a seat now: its cups are gone (from the tray on: the wipe may still be to do).</summary>
    public bool Cleared => CupsLeft == 0;

    /// <summary>The middle of its cups, at the highest cup's height (where they stood, once they've gone).</summary>
    public Vector3 Centre
    {
        get
        {
            Vector3 sum = Vector3.zero;
            float top = float.MinValue;
            int n = 0;
            foreach (DirtyCup cup in cups)
            {
                if (cup == null || cup.Gathered) continue;
                Vector3 p = cup.transform.position;
                sum += p;
                top = Mathf.Max(top, p.y);
                n++;
            }
            if (n == 0)
                foreach (Vector3 p in spots)
                {
                    sum += p;
                    top = Mathf.Max(top, p.y);
                    n++;
                }
            if (n == 0) return Vector3.zero;
            Vector3 mid = sum / n;
            mid.y = top;
            return mid;
        }
    }

    /// <summary>How far its cups stood from their middle (metres; at least a cup's reach): the wipe's arc is this wide.</summary>
    public float Spread
    {
        get
        {
            Vector3 c = Centre;
            float r = 0f;
            foreach (Vector3 p in spots) r = Mathf.Max(r, new Vector2(p.x - c.x, p.z - c.z).magnitude);
            return Mathf.Clamp(r + .08f, .16f, .34f);
        }
    }

    /// <summary>Sorts <paramref name="cups"/> into tables (each cup's table is set).</summary>
    public static List<MessTable> Group(IList<DirtyCup> cups)
    {
        var tables = new List<MessTable>();
        var placed = new HashSet<DirtyCup>();
        float reach = TableReach * TableReach;
        foreach (DirtyCup first in cups)
        {
            if (first == null || placed.Contains(first)) continue;
            var table = new MessTable();
            var open = new Queue<DirtyCup>();
            open.Enqueue(first);
            placed.Add(first);
            while (open.Count > 0)
            {
                DirtyCup cup = open.Dequeue();
                table.cups.Add(cup);
                cup.table = table;
                foreach (DirtyCup other in cups)
                {
                    if (other == null || placed.Contains(other)) continue;
                    if ((other.transform.position - cup.transform.position).sqrMagnitude > reach) continue;
                    placed.Add(other);
                    open.Enqueue(other);
                }
            }
            tables.Add(table);
            if (!MessTable.open.Contains(table)) MessTable.open.Add(table);   // a guest's cup on the same table joins it (24 Oct 2026; 26 Oct compile fix: the live list, not the local queue)
        }
        return tables;
    }

    /// <summary>Puts its badge up (once, while a cup is on it).</summary>
    public void ShowBadge()
    {
        if (Badge == 0 && !Cleared) Badge = Juice.Mark(Centre + Vector3.up * BadgeAbove, Juice.Icon.Mess);
    }

    void HideBadge()
    {
        Juice.Unmark(Badge);
        Badge = 0;
    }

    // ------------------------------------------------------------------ the chore, in its three steps (Round 4)

    /// <summary>
    /// Step 1: its cups (on it, not yet gathered) into Ace's free hand, a small stack (TableCups); a spill left where each stood;
    /// their seats still out of play. False with no free hand, nothing to gather, or the hands refusing it.
    /// </summary>
    public bool Gather(PlayerInteractor player)
    {
        PlayerCarry carry = player != null ? player.GetComponent<PlayerCarry>() : PlayerCarry.Current;
        if (carry == null || !carry.HasSpace) return false;
        var mine = new List<DirtyCup>();
        foreach (DirtyCup cup in cups) if (cup != null && cup.OnTheTable && !cup.Gathered) mine.Add(cup);
        if (mine.Count == 0) return false;
        Vector3 centre = Centre;
        var stood = new List<Vector3>();
        foreach (DirtyCup cup in mine) stood.Add(cup.transform.position);
        TableCups stack = TableCups.Make(this, mine);
        if (stack == null || !carry.TryPickUp(stack))
        {
            if (stack != null) stack.Unstack();
            return false;
        }
        foreach (Vector3 p in stood)
        {
            if (!spots.Contains(p)) spots.Add(p);
            spills.Add(Spill(p));
        }
        Now = Stage.InHand;
        Gatherings++;
        JuiceSounds.Play(JuiceSounds.Gather, centre);
        Juice.Moment(Juice.MomentGathered);
        return true;
    }

    /// <summary>Step 2 (CupReturn): its cups set down at the tray. Their seats free up now; the table waits for its wipe.</summary>
    internal void AtTheTray()
    {
        Now = Stage.ToWipe;
        Returns++;
        Downtime.Today.tablesCleared++;   // the day's count, for the Day labs (24 Oct 2026): its seats are back in play
        if (WipeSpot == null) WipeSpot = TableWipe.Make(this, Centre, Spread);
    }

    /// <summary>Step 3 (TableWipe): wiped. The spills go, the badge comes down: the chore is done.</summary>
    internal void Wiped()
    {
        foreach (GameObject s in spills) if (s != null) Object.Destroy(s);
        spills.Clear();
        HideBadge();
        if (WipeSpot != null) Object.Destroy(WipeSpot.gameObject);
        WipeSpot = null;
        Now = Stage.Done;
        Wipes++;
        open.Remove(this);
    }

    /// <summary>The spills fade as the cloth passes (0: as left, 1: gone): TableWipe, while the hold runs.</summary>
    internal void FadeSpills(float wiped)
    {
        float k = Mathf.Clamp01(1f - wiped);
        foreach (GameObject s in spills)
            if (s != null) s.transform.localScale = new Vector3(SpillRadius * k, 1f, SpillRadius * k);
    }

    // A guest's cup on a table still waiting for its wipe: the chore starts again from its cups (the wipe comes after the tray).
    void Reopen()
    {
        Now = Stage.Cups;
        if (WipeSpot != null) Object.Destroy(WipeSpot.gameObject);
        WipeSpot = null;
    }

    // A spill where a cup stood: the cups' own dregs, a thin disc on the tabletop (opaque: no transparent material to keep).
    GameObject Spill(Vector3 at)
    {
        DirtyCup.Look look = DirtyCup.Shared();
        var go = new GameObject("A spill (until the wipe)");
        go.transform.position = at + Vector3.up * SpillLift;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        GameObject disc = DirtyCup.Part(go.transform, "Ring", look.disc, look.dregs, Vector3.zero, Vector3.one);
        disc.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.transform.localScale = new Vector3(SpillRadius, 1f, SpillRadius);
        return go;
    }

    /// <summary>
    /// The nearest table waiting for its wipe from <paramref name="from"/> (Round 4: the Now line's third step), or null.
    /// </summary>
    public static MessTable NearestToWipe(Vector3 from)
    {
        MessTable best = null;
        float nearest = float.PositiveInfinity;
        foreach (MessTable t in open)
        {
            if (t == null || t.Now != Stage.ToWipe || t.WipeSpot == null) continue;
            Vector3 d = t.Centre - from;
            d.y = 0f;
            if (d.sqrMagnitude < nearest) { nearest = d.sqrMagnitude; best = t; }
        }
        return best;
    }

    /// <summary>
    /// Every cup on it goes and its seats are back in play, its spills and its wipe with them: put away with the shop (quietly:
    /// LodgerDay's day ending, the guests' cups at closing). <paramref name="byAce"/>: the whole chore done at once by Ace (the
    /// old one press, kept for a lab that wants a table gone: one sound, one sparkle, counted; only with a hand free, N029).
    /// </summary>
    public void Clear(bool byAce)
    {
        if (byAce && !DirtyCup.HandFree) return;
        Vector3 centre = Centre;
        bool any = false;
        foreach (DirtyCup cup in cups)
        {
            if (cup == null || !cup.OnTheTable) continue;
            if (cup.Gathered && cup.GetComponentInParent<TableCups>() is TableCups stack) { stack.PutAway(); any = true; continue; }
            cup.Remove();
            any = true;
        }
        foreach (GameObject s in spills) if (s != null) Object.Destroy(s);
        spills.Clear();
        if (WipeSpot != null) Object.Destroy(WipeSpot.gameObject);
        WipeSpot = null;
        HideBadge();
        Now = Stage.Done;
        open.Remove(this);
        if (byAce && any)
        {
            Sfx.Play("mess.clear", centre);
            Juice.Sparkle(centre + Vector3.up * .1f);
            Downtime.Today.tablesCleared++;   // the day's count, for the Day labs (24 Oct 2026)
        }
    }

    /// <summary>
    /// For a lab that needs a table cleared the player's way without the walk (the night's labs: his mess): the three steps by
    /// the lab's hand, at once, through the game's own calls (gather, the tray, the wipe). False if a step couldn't happen.
    /// </summary>
    public bool ClearAllTheWay(PlayerInteractor player)
    {
        if (Now == Stage.Cups && !Gather(player)) return false;
        if (Now == Stage.InHand)
        {
            CupReturn tray = CupReturn.Ensure();
            if (tray == null || !tray.SetDown(player)) return false;
        }
        if (Now == Stage.ToWipe)
        {
            if (WipeSpot == null) return false;
            WipeSpot.WipeNow();
        }
        return Now == Stage.Done || Now == Stage.ToWipe && WipeSpot != null && WipeSpot.Finishing;
    }

    // A cup went some other way (DirtyCup.OnDestroy): with none left on the table, the badge comes down. Round 4: not while Ace
    // has its cups in hand or has set them down at the tray (the badge waits for the wipe): only when they went another way.
    internal void CupGone(DirtyCup gone)
    {
        foreach (DirtyCup cup in cups)
            if (cup != null && cup != gone && cup.OnTheTable) return;
        if (Now == Stage.InHand || Now == Stage.ToWipe) return;
        HideBadge();
        foreach (GameObject s in spills) if (s != null) Object.Destroy(s);
        spills.Clear();
        Now = Stage.Done;
        open.Remove(this);
    }

    // The stack in Ace's hands went without reaching the tray (put away at closing): its table's chore goes with it.
    internal void StackGone()
    {
        if (Now != Stage.InHand) return;
        foreach (GameObject s in spills) if (s != null) Object.Destroy(s);
        spills.Clear();
        HideBadge();
        Now = Stage.Done;
        open.Remove(this);
    }

    /// <summary>Closing (DirtyCup.PutAwayGuestsCups): every table still waiting for its wipe is let off, its spills and badge gone.</summary>
    public static void PutAwayWipes()
    {
        for (int i = open.Count - 1; i >= 0; i--)
        {
            MessTable t = open[i];
            if (t == null) { open.RemoveAt(i); continue; }
            if (t.Now != Stage.ToWipe) continue;
            foreach (GameObject s in t.spills) if (s != null) Object.Destroy(s);
            t.spills.Clear();
            if (t.WipeSpot != null) Object.Destroy(t.WipeSpot.gameObject);
            t.WipeSpot = null;
            t.HideBadge();
            t.Now = Stage.Done;
            open.RemoveAt(i);
        }
    }
}
