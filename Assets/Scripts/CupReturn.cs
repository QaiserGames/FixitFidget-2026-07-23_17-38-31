using UnityEngine;

// ---------------------------------------------------------------------------
// THE RETURN TRAY TAKES A TABLE'S CUPS (Round 4, 7 Nov 2026; his n8 pick: "Carry the cups to the tray, then wipe"; DirtyCup's
// header has his words and the three steps)
//
// The drinks machine's return tray (the scene's "Discard basin": BeverageCupSupply with discard on, where a spare cup goes back
// and a drink is poured away with a hold) is where a table's used cups go: E there with a stack in hand, "Set the cups down".
// The stack flies from Ace's hand into the tray and lands with a clink (JuiceSounds.Return), and the table's seats are back in
// play (MessTable.AtTheTray); its spills and its badge wait for the wipe. Both hands' stacks go with one press. A tap, not a
// hold: nothing is wasted here (the hold on the same tray guards a drink from being poured away by mistake: D16).
//
// Made while playing, as a child of the tray with a trigger a little bigger than the tray's own box, so the crosshair and E's
// reach meet it first; it offers itself only while Ace holds a stack, and then before the machine's own close-up offer
// (priority 6 over StationCloseUp's 4). The tray's own BeverageCupSupply is not touched (D's), and nothing in the scene is saved.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class CupReturn : Interactable
{
    /// <summary>E at the tray with a table's cups in hand. PLACEHOLDER COPY (his sister's).</summary>
    public const string SetDownWords = "Set the cups down";
    /// <summary>The Now line while the cups are in hand (DayOneGuideUI's to show; G's request). PLACEHOLDER COPY.</summary>
    public const string CarryWords = "Take the cups to the tray.";
    /// <summary>Over the machine's own offer (StationCloseUp.OfferPriority, 4) while Ace holds the cups.</summary>
    public const int ReachPriority = 6;
    /// <summary>How long the stack's flight into the tray takes (seconds): the clink lands with it.</summary>
    public const float FlightSeconds = .3f;

    /// <summary>The café's return tray for a table's cups (made on first need), or null without a return tray in the scene.</summary>
    public static CupReturn Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    BeverageCupSupply basin;

    /// <summary>The tray's spot, made on its first need (the scene's return tray, BeverageCupSupply with discard on); null without one.</summary>
    public static CupReturn Ensure()
    {
        if (Instance != null) return Instance;
        if (!Application.isPlaying) return null;
        BeverageCupSupply tray = null;
        foreach (BeverageCupSupply s in FindObjectsByType<BeverageCupSupply>(FindObjectsInactive.Exclude))
            if (s != null && s.discard) { tray = s; break; }
        if (tray == null) return null;
        var go = new GameObject("Cup return (the tables' cups)");
        go.transform.SetParent(tray.transform, false);
        go.layer = 0;   // Default, whatever the machine's layer: every interactor query sees it (GossipChat's chat trigger, the same)
        BoxCollider own = tray.GetComponent<BoxCollider>();
        BoxCollider box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        // The tray's own box, 4 cm bigger each way (in the tray's own space), so a ray or a reach meets this one first.
        box.center = own != null ? own.center : Vector3.zero;
        box.size = (own != null ? own.size : new Vector3(.18f, .18f, .27f)) + Vector3.one * .08f;
        Instance = go.AddComponent<CupReturn>();
        Instance.basin = tray;
        return Instance;
    }

    void Awake() => SetPriority(ReachPriority);

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Where the cups land: the tray's middle, near its floor.</summary>
    public Vector3 DropPoint
    {
        get
        {
            Collider c = basin != null ? basin.GetComponent<Collider>() : null;
            if (c == null) return transform.position;
            Bounds b = c.bounds;
            return new Vector3(b.center.x, b.min.y + b.size.y * .3f, b.center.z);
        }
    }

    static bool Running => Time.timeScale > 0f && (DayClock.Instance == null || !DayClock.Instance.DayOver)
                           && (NightWalk.Instance == null || !NightWalk.Instance.Active);

    public override bool IsAvailable => isActiveAndEnabled && Running && TableCups.InHand(PlayerCarry.Current) != null;

    public override string Prompt => SetDownWords;

    public override void Interact(PlayerInteractor player) => SetDown(player);

    /// <summary>
    /// Every stack of a table's cups in Ace's hands goes into the tray (a copy flies in; the clink as it lands): their tables'
    /// seats free up now, each table waiting for its wipe. False with none in hand (or paused, or the day over).
    /// </summary>
    public bool SetDown(PlayerInteractor player)
    {
        if (!Running) return false;
        PlayerCarry carry = player != null ? player.GetComponent<PlayerCarry>() : PlayerCarry.Current;
        if (carry == null) return false;
        Vector3 into = DropPoint;
        int set = 0;
        for (TableCups stack = TableCups.InHand(carry); stack != null && set < 4; stack = TableCups.InHand(carry))
        {
            // The hand holding this stack, then it goes: a copy makes the flight (Juice), the table's seats free first (so the
            // cups going doesn't read as the table's chore ending: the wipe is still to come).
            for (int side = 0; side < carry.Capacity; side++)
                if (carry.GetHandItem(side) == stack) { carry.SelectHand(side); break; }
            Juice.FlyInto(stack.gameObject, into, FlightSeconds, set == 0 ? JuiceSounds.Return : null);
            if (stack.Table != null) stack.Table.AtTheTray();
            carry.Consume();
            set++;
        }
        if (set == 0) return false;
        Juice.Moment(Juice.MomentAtTheTray);
        return true;
    }
}
