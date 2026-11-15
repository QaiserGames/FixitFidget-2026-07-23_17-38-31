using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// AT THE MACHINE, STEP, DON'T AIM (Round 1, 1 Nov 2026; his D1: "Help on (Light), plus: step between nozzles at the machine, no
// settling while you walk, a hold to pour away, and a one-time 'Aim help: Light. Change it in Settings.'")
//
// His 1 Nov playtest, at the drinks machine on a pad: the view settled onto Tea, then Espresso, before Coffee (23:49-23:53:
// "I'm not a fan of this aim helper ... It just feels so clunky. It doesn't feel like an actual game"); it sat on the cup
// return beside the Latte nozzle and ✕ sent his cup back (29:55, F1767: "I accidentally threw it away because the aim helper is
// thinking that I'm doing that"); the prompt cycled "Place the cup under Latte / Hot Chocolate" as the stick drifted (N045);
// the Now line said "Aim under the Latte nozzle" while the prompt said "Place the cup under Tea" (41:30). Six nozzles 0.151 m
// wide sit 0.158 m apart: a thumbstick can't pick one, and a help that tries to settle it picks the wrong one. Overcooked
// has no aiming at all: you face a counter and press. So (the design plan's Theme 3, his pick):
//
//   * with an EMPTY CUP in a hand at the machine (the close-up from above, or first person with the crosshair on the machine),
//     one of the six nozzles is SELECTED: its cap glows gold (CupStack.Glow, the stack's own breathing glow) and its cup pad
//     is outlined (BeverageSlot.SetFocused), the machine's line names it ("✕ Pour Latte": BeverageStation), and ✕ puts the
//     cup under it and starts the pour in one press (BeverageSlot.PlaceAndPour). When the pour ends the selection is still
//     on it ("Latte is ready: take the cup"; ✕ takes it);
//   * the selection STARTS on the drink the open orders want next (DrinkOrders.NextWanted: the oldest order no cup is
//     already covering; the Now line and the ticket name the same drink), else on the nozzle the crosshair is nearest;
//   * D-PAD LEFT / RIGHT steps it to the next nozzle that side (the mouse's wheel too), and the view glides along so the
//     chosen cap is in the frame. On a pad the crosshair never picks a nozzle: aiming at Tea with Latte selected still says
//     "Pour Latte" and pours Latte. A mouse is exact, so with a mouse the crosshair on a nozzle's pad or paddle selects it;
//   * FREE AIM STAYS for the cup stack ("Take another cup", only when the orders need one: D16), the cup return (a hold now:
//     D16) and a cup standing in a pad: PlayerInteractor.WithNozzleSelection gives those the crosshair, and this everything
//     else on the machine (a pad, a paddle, the housing, or nothing);
//   * the nozzles aren't aim-help targets while this is on (PlayerInteractor.AimTargets), so the help has nothing to fight
//     over there.
//
// One Interactable, made while playing on the dispenser's station (like StationCloseUp and CrateTaker: nothing in the scene
// changes), with no collider: physics never finds it, PlayerInteractor returns it by rule, and the words and the press come
// from one decision (its Prompt is the HUD's fallback; BeverageStation.Decide reads Selected for the machine's own line). With
// the refill crate in hand it is one more spot that takes the crate (1 Nov 2026, C1's rule: every spot on the machine does).
//
// ROUND 3 (his 6 Nov playtest; his pick N1 a, "freedom with consequences"). His words, Day 1 at Nina's hot chocolate: "we've added
// a really big restriction when it comes to the beverage machine... I can't press another cup and get something else. I can only
// grab whatever she ordered. I would want there to be more freedom because I want players to make mistakes so that they reuse or
// they have to get more cups"; Day 2: "For some reason, it only highlighted [Latte]... I wanted to grab" (a second cup, his a2);
// "We've made the beverage station very easy now... a little too easy". Three Round 1 rules made every press her drink, and two of
// them were here. So, against the bullets above:
//   * the selection STARTS ON THE NOZZLE NEAREST THE CROSSHAIR, never on the drink ordered (Begin). Her drink is named by the Now
//     line, her ticket and her order's picture: he reads it and chooses; a press that pours the wrong one is his mistake to make;
//   * AIMING CHOOSES ON A PAD TOO: the crosshair coming onto a cap's paddle or its cup pad selects that nozzle, with a mouse or a
//     pad alike (PlayerInteractor.WithNozzleSelection: on arriving, not every frame it rests there, so a D-pad step isn't undone by
//     the crosshair still on the old cap, and never what a D-pad step's own glide passes over). The D-pad still steps ("the
//     hopping of the aiming feels a lot better"), and the nozzles stay out of the aim help (no settling on Tea, 1 Nov);
//   * the stack gives a cup any time (BeverageCupSupply: D16's "no second cup" is undone) and takes the spare back on a hold when
//     no hand is free; a wrong drink handed over is refused at the hand-over (CustomerInteractable: "That's not my latte."). The
//     holds stay: they stop accidents, not choices.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class NozzleSelection : Interactable
{
    public StationInteractable station;

    // The nozzles left to right as Ace faces the machine (the installer lays them out along the dispenser's +X; Face.Of orders
    // them the same way), each with its cup pad's hit box (where a D-pad step glides the view) and the paddle its cap rides.
    private BeverageSlot[] slots = new BeverageSlot[0];
    private Collider[] pads = new Collider[0];
    private BeveragePaddleMotion[] paddles = new BeveragePaddleMotion[0];
    private int index = -1;
    private bool active;
    private BeverageSlot marked;
    private PlayerInteractor player;

    /// <summary>Makes the dispenser's selection (once).</summary>
    public static NozzleSelection For(StationInteractable station)
    {
        if (station == null) return null;
        NozzleSelection existing = station.GetComponentInChildren<NozzleSelection>(true);
        if (existing != null) return existing;
        var go = new GameObject("Nozzle selection (made while playing)");
        go.transform.SetParent(station.transform, false);
        var made = go.AddComponent<NozzleSelection>();
        made.station = station;
        made.Gather();
        return made;
    }

    private void Awake()
    {
        if (station == null) station = GetComponentInParent<StationInteractable>();
        player = FindAnyObjectByType<PlayerInteractor>();
        Gather();
    }

    /// <summary>14 Nov 2026 (the cart): the machine's nozzles have changed since this was made (a barrow pours one drink: the
    /// others are switched off after every Awake has run): gathered again.</summary>
    public void Regather()
    {
        index = -1;
        Gather();
    }

    private void Gather()
    {
        if (station == null) return;
        var found = new List<BeverageSlot>(station.GetComponentsInChildren<BeverageSlot>());
        // Left to right as Ace faces the machine: along the stand point's right (it faces the working face), else the root's.
        Transform root = station.StandPoint != null ? station.StandPoint : station.transform;
        found.Sort((a, b) => Across(a, root).CompareTo(Across(b, root)));
        slots = found.ToArray();
        pads = new Collider[slots.Length];
        paddles = new BeveragePaddleMotion[slots.Length];
        BeveragePaddleMotion[] motions = FindObjectsByType<BeveragePaddleMotion>(FindObjectsInactive.Exclude);
        for (int i = 0; i < slots.Length; i++)
        {
            foreach (BeverageControl c in slots[i].GetComponentsInChildren<BeverageControl>())
                if (!c.dispenseButton) { pads[i] = c.GetComponent<Collider>(); break; }
            foreach (BeveragePaddleMotion m in motions)
                if (m != null && m.slot == slots[i]) { paddles[i] = m; break; }
        }
        if (index >= slots.Length) index = slots.Length - 1;
    }

    private static float Across(BeverageSlot slot, Transform root)
    {
        Vector3 at = slot.cupPoint != null ? slot.cupPoint.position : slot.transform.position;
        return Vector3.Dot(at - root.position, root.right);
    }

    /// <summary>The nozzles, left to right as Ace faces the machine (labs).</summary>
    public IReadOnlyList<BeverageSlot> Slots => slots;
    /// <summary>The selected nozzle's section, or null (none, or no nozzles).</summary>
    public BeverageSlot Selected => index >= 0 && index < slots.Length ? slots[index] : null;
    /// <summary>The selected nozzle's place, left to right (0-5), or -1.</summary>
    public int Index => index;
    /// <summary>The selection is in force: an empty cup in hand at the machine (or its pour running, or its drink ready under it).</summary>
    public bool Active => active;

    /// <summary>Where a nozzle's cup pad is (its hit box's middle): where a step glides the view, and where the ring would sit.</summary>
    public Vector3 PointOf(BeverageSlot slot)
    {
        int i = System.Array.IndexOf(slots, slot);
        if (i >= 0 && pads[i] != null) return pads[i].bounds.center;
        return slot != null ? (slot.cupPoint != null ? slot.cupPoint.position : slot.transform.position) : transform.position;
    }

    /// <summary>The section pouring <paramref name="drink"/>, or null.</summary>
    public BeverageSlot SlotFor(DrinkDefinition drink)
    {
        if (drink == null) return null;
        foreach (BeverageSlot s in slots) if (s != null && s.drink == drink) return s;
        return null;
    }

    // ---------- on and off (PlayerInteractor, each frame it decides what the crosshair picks) ----------

    // The cup the mode last ran with, and when it last went off: a glance away from the machine and back with the same cup keeps
    // the nozzle he stepped to; a new cup (or a while away) starts afresh, on the nozzle nearest the crosshair (Round 3: never on
    // the drink the orders want).
    private DrinkJob lastCup;
    private float offSince = -10f;
    private const float KeepSeconds = 4f;

    /// <summary>
    /// The mode as PlayerInteractor works it out this frame. Coming on with a new cup in hand (or after a while away) the selection
    /// starts on the nozzle the crosshair is nearest (<paramref name="eye"/>, <paramref name="forward"/>), else where it was (Round 3:
    /// never on the drink ordered).
    /// </summary>
    internal void SetActive(bool on, Vector3 eye, Vector3 forward)
    {
        if (on)
        {
            // A new cup in hand starts where he is looking (a second cup while the first pours: the nozzle nearest the crosshair, the
            // pouring one if he is still looking at it); the same cup back after a glance away keeps the nozzle he stepped to.
            DrinkJob cup = EmptyCupInHand(PlayerCarry.Current);
            if (cup != null && (cup != lastCup || !active && Time.unscaledTime - offSince > KeepSeconds)) Begin(eye, forward);
            if (cup != null) lastCup = cup;
        }
        else if (active) offSince = Time.unscaledTime;
        active = on;
    }

    private static DrinkJob EmptyCupInHand(PlayerCarry carry)
    {
        int hand = HandWithEmptyCup(carry);
        return hand >= 0 ? carry.GetHandItem(hand) as DrinkJob : null;
    }

    // ROUND 3 (N1 a; M58, Day 2 at Grace's latte: "it only highlighted [Latte]"): where he is looking, not the drink ordered. Until
    // 6 Nov this asked DrinkOrders.NextWanted first, so the cap that lit was always hers and ✕ always poured it: no choice, so no
    // mistake. The nearest nozzle is the honest start: it says "you are choosing, from here".
    private void Begin(Vector3 eye, Vector3 forward)
    {
        if (slots.Length == 0) return;
        BeverageSlot want = Nearest(eye, forward);
        int at = want != null ? System.Array.IndexOf(slots, want) : -1;
        if (at >= 0) index = at;
        else if (index < 0) index = Mathf.Clamp(slots.Length / 2 - 1, 0, slots.Length - 1);
    }

    private BeverageSlot Nearest(Vector3 eye, Vector3 forward)
    {
        BeverageSlot best = null;
        float bestAngle = float.PositiveInfinity;
        if (forward.sqrMagnitude < 1e-6f) return null;
        for (int i = 0; i < slots.Length; i++)
        {
            float a = Vector3.Angle(forward, PointOf(slots[i]) - eye);
            if (a < bestAngle) { bestAngle = a; best = slots[i]; }
        }
        return best;
    }

    /// <summary>D-pad left (-1) or right (+1): the next nozzle that side, as Ace faces the machine; the ends don't wrap. True when it moved.</summary>
    public bool Step(int direction)
    {
        if (slots.Length == 0 || direction == 0) return false;
        int next = Mathf.Clamp(index < 0 ? 0 : index + (direction > 0 ? 1 : -1), 0, slots.Length - 1);
        if (next == index) return false;
        index = next;
        return true;
    }

    /// <summary>
    /// The crosshair coming onto a nozzle's pad or paddle selects it (PlayerInteractor; a mouse since Round 1, a pad too since Round 3:
    /// N1 a). True when it took.
    /// </summary>
    public bool Select(BeverageSlot slot)
    {
        int at = System.Array.IndexOf(slots, slot);
        if (at < 0) return false;
        index = at;
        return true;
    }

    // ---------- the marks: the chosen cap glows, its pad is outlined ----------

    private void LateUpdate()
    {
        BeverageSlot want = active ? Selected : null;
        if (want != marked)
        {
            if (marked != null)
            {
                // The outline is the crosshair's mark too (BeverageControl.SetFocused): never take it off a pad the crosshair itself is on.
                if (!(player != null && player.Focused is BeverageControl c && c.slot == marked)) marked.SetFocused(false);
                BeveragePaddleMotion was = PaddleOf(marked);
                if (was != null) CupStack.Glow.Set(was, false);
            }
            marked = want;
        }
        if (marked == null) return;
        marked.SetFocused(true);
        BeveragePaddleMotion paddle = PaddleOf(marked);
        if (paddle != null) CupStack.Glow.Set(paddle, true);   // every frame: it breathes
    }

    private BeveragePaddleMotion PaddleOf(BeverageSlot slot)
    {
        int i = System.Array.IndexOf(slots, slot);
        return i >= 0 ? paddles[i] : null;
    }

    /// <summary>The chosen nozzle's cap is glowing (labs).</summary>
    public bool Glowing => marked != null && CupStack.Glow.IsOn(PaddleOf(marked));

    private void OnDisable()
    {
        if (marked == null) return;
        BeveragePaddleMotion paddle = PaddleOf(marked);
        if (paddle != null) CupStack.Glow.Set(paddle, false);
        marked.SetFocused(false);
        marked = null;
        active = false;
    }

    // ---------- the thing to use ----------

    public override bool IsAvailable =>
        station != null && station.isActiveAndEnabled && isActiveAndEnabled
        && (active || StockCrate.InHand(PlayerCarry.Current) != null);

    /// <summary>The HUD's fallback words (the machine's own line is BeverageStation's, from the same state).</summary>
    public override string Prompt
    {
        get
        {
            PlayerCarry carry = PlayerCarry.Current;
            if (StockCrate.InHand(carry) != null) return BeverageCupSupply.RefillWords;
            BeverageSlot slot = Selected;
            if (slot == null || slot.drink == null) return "No drink here";
            string drink = slot.drink.drinkName;
            if (slot.IsPouring) return "Pouring " + drink;
            DrinkJob under = slot.Cup;
            if (under != null && !under.IsEmpty)
                return carry != null && !carry.HasSpace ? "Both hands are full" : under.CanHandBack ? $"Take the {drink}" : $"Take the cold {drink}";
            ShopInventory stock = ShopInventory.Instance;
            if (stock != null && !stock.CanBrew(slot.drink))
                return stock.ShelfBeans > 0 ? "No beans: refill from the back shelf" : "Out of beans: restock at closing";
            return "Pour " + drink;
        }
    }

    public override Vector3 HoldPoint => Selected != null ? PointOf(Selected) : transform.position;

    public override void Interact(PlayerInteractor who)
    {
        if (who == null || !IsAvailable || Time.timeScale <= 0 || DayClock.Instance != null && DayClock.Instance.DayOver) return;
        PlayerCarry carry = who.GetComponent<PlayerCarry>();
        if (carry == null) return;
        // The refill crate goes in anywhere on the machine (1 Nov 2026, N175).
        if (StockCrate.InHand(carry) != null)
        {
            BeverageCupSupply.RefillFrom(who, HoldPoint);
            return;
        }
        BeverageSlot slot = Selected;
        if (slot == null || slot.IsPouring) return;
        DrinkJob under = slot.Cup;
        if (under != null && !under.IsEmpty)
        {
            // The drink is ready under the chosen nozzle: into a free hand (the one L1 / R1 asked for, else the first free).
            if (carry.HasSpace) slot.TransferCup(carry);
            return;
        }
        // An empty cup in a hand goes under the nozzle and the pour starts, one press (BeverageSlot.PlaceAndPour): with E / A, E's
        // hand if it holds one, else the hand that does; with L1 / R1 (or a left / right click) THAT hand, and only it. 2 Nov 2026,
        // the Aim help lab's first run on his Mac: R1 on the cup stack with one cup in the left hand (the stack offering no second
        // cup) poured that cup, because the asked-for hand was empty and this fell back to the other. "L1 left  R1 right" names a
        // hand: a named hand with nothing to pour does nothing. An empty cup already standing there (the old two-press flow)
        // pours on any of them.
        int asked = carry.AskedHand;
        int hand = asked >= 0 ? (IsEmptyCup(carry.GetHandItem(asked)) ? asked : -1) : HandWithEmptyCup(carry);
        if (hand < 0 && under == null) return;
        if (hand >= 0) carry.SelectHand(hand);
        slot.PlaceAndPour(carry);
    }

    private static bool IsEmptyCup(JobBase item) => item is DrinkJob cup && cup.IsEmpty && !cup.Locked;

    /// <summary>The hand (0 left, 1 right) holding an empty cup that isn't locked in the machine: E's own if it does, else the other; -1 for none.</summary>
    public static int HandWithEmptyCup(PlayerCarry carry)
    {
        if (carry == null) return -1;
        if (carry.Carried is DrinkJob usual && usual.IsEmpty && !usual.Locked) return carry.SelectedHandIndex;
        for (int side = 0; side < carry.Capacity; side++)
            if (carry.GetHandItem(side) is DrinkJob cup && cup.IsEmpty && !cup.Locked) return side;
        return -1;
    }

    /// <summary>Whether the selection applies to Ace's hands: an empty cup he could put under a nozzle, and no crate (the crate comes first everywhere).</summary>
    public static bool WantsHands(PlayerCarry carry) => carry != null && StockCrate.InHand(carry) == null && HandWithEmptyCup(carry) >= 0;

    /// <summary>The selected nozzle is busy with a drink of its own: pouring, or its drink standing ready (the selection stays to take it).</summary>
    public bool SelectedBusy
    {
        get
        {
            BeverageSlot slot = Selected;
            if (slot == null) return false;
            if (slot.IsPouring) return true;
            DrinkJob under = slot.Cup;
            return under != null && !under.IsEmpty;
        }
    }

    public override void SetFocused(bool focused) { }   // the marks follow Active and Selected (LateUpdate), not the focus
}

/// <summary>
/// What the open drink orders still need (1 Nov 2026). His D16: "no second cup with one drink ordered" (he took two cups for one
/// latte and carried the spare for 3 min 17 s, observer B); his D1: the selection starts on the drink being made. An open order
/// is a customer who has asked for a drink and isn't leaving (CustomerBrain.HasDrinkOrder), oldest first (DrinkOrderedAt); a cup
/// covers an order when it holds that drink (in Ace's hands or standing in the machine) or is pouring it.
/// ROUND 3 (6 Nov, his N1 a: "I want players to make mistakes"): nothing here refuses or chooses any more. The stack gives a cup
/// whatever the orders need and the selection starts where he looks; what's left is guidance: CupWanted lights the stack's glow
/// (the step is "take a cup"), and the labs read the rest.
/// </summary>
public static class DrinkOrders
{
    static float gatheredAt = -10f, slotsAt = -10f;
    static readonly List<CustomerBrain> open = new List<CustomerBrain>(8);
    static readonly List<DrinkDefinition> covering = new List<DrinkDefinition>(8);
    static readonly List<DrinkDefinition> uncovered = new List<DrinkDefinition>(8);
    static BeverageSlot[] slots = new BeverageSlot[0];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        gatheredAt = slotsAt = -10f;
        open.Clear();
        slots = new BeverageSlot[0];
    }

    // The machine's sections, looked up once a second (they don't come and go); the pours they hold are read fresh each ask.
    static BeverageSlot[] Slots
    {
        get
        {
            if (Time.unscaledTime - slotsAt > 1f || slots.Length == 0)
            {
                slotsAt = Time.unscaledTime;
                slots = Object.FindObjectsByType<BeverageSlot>(FindObjectsInactive.Exclude);
            }
            return slots;
        }
    }

    // The customers with an open order, oldest first. Asked at the machine only, so a quarter of a second between scene searches.
    static void Gather()
    {
        if (Time.unscaledTime - gatheredAt < .25f) return;
        gatheredAt = Time.unscaledTime;
        open.Clear();
        foreach (CustomerBrain c in Object.FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            if (c != null && c.isActiveAndEnabled && c.HasDrinkOrder && !c.IsLeaving && c.WantedDrink != null) open.Add(c);
        open.Sort((a, b) => a.DrinkOrderedAt.CompareTo(b.DrinkOrderedAt));
    }

    // The drinks already covered by a cup: servable cups anywhere live (Ace's hands, a pad, the counter; a cold one covers
    // nothing, it can only be poured away), and the pours under way.
    static void Covered()
    {
        covering.Clear();
        foreach (DrinkJob cup in DrinkJob.Live)
            if (cup != null && cup.CanHandBack) covering.Add(cup.Drink);
        foreach (BeverageSlot slot in Slots)
            if (slot != null && slot.IsPouring && slot.drink != null && slot.Cup != null) covering.Add(slot.drink);
    }

    // The open orders no cup covers, oldest first.
    static void Uncovered()
    {
        Gather();
        Covered();
        uncovered.Clear();
        for (int i = 0; i < open.Count; i++)
        {
            DrinkDefinition want = open[i] != null ? open[i].WantedDrink : null;
            if (want == null) continue;
            int have = covering.IndexOf(want);
            if (have >= 0) covering.RemoveAt(have);
            else uncovered.Add(want);
        }
    }

    /// <summary>Forgets what was gathered, so the next ask looks again (labs, after placing an order).</summary>
    public static void Refresh() => gatheredAt = slotsAt = -10f;

    /// <summary>The drink the oldest open order wants and no cup is yet covering (labs; the nozzle selection started here until Round 3). Null for none.</summary>
    public static DrinkDefinition NextWanted()
    {
        Uncovered();
        return uncovered.Count > 0 ? uncovered[0] : null;
    }

    /// <summary>How many more cups the open orders need beyond those already covering them (the empty cups in hand not counted).</summary>
    public static int CupsStillWanted()
    {
        Uncovered();
        return uncovered.Count;
    }

    /// <summary>
    /// Whether a cup from the stack is the next step for <paramref name="carry"/>: the first cup always; another, with an empty cup
    /// already in a hand, only when the open orders need more cups than the empty ones in hand. Round 1 (D16) refused a cup by
    /// this; since Round 3 (N1 a) it only lights the stack's glow (BeverageStation): the stack itself gives a cup any time.
    /// </summary>
    public static bool CupWanted(PlayerCarry carry)
    {
        int empties = EmptyCupsInHand(carry);
        return empties == 0 || CupsStillWanted() > empties;
    }

    /// <summary>The empty cups in Ace's hands (not locked in the machine).</summary>
    public static int EmptyCupsInHand(PlayerCarry carry)
    {
        if (carry == null) return 0;
        int n = 0;
        for (int i = 0; i < carry.Count; i++)
            if (carry.GetItem(i) is DrinkJob cup && cup.IsEmpty && !cup.Locked) n++;
        return n;
    }
}
