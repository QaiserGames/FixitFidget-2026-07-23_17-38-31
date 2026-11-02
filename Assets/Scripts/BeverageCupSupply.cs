using UnityEngine;

// Separate take and discard surfaces let the player pick up two empty cups.
// 24 Oct 2026 (Days; Designer P's restock by hand, §2.5): the cups come from the machine's own stack (ShopInventory.MachineCups),
// and with a crate from the back shelf in hand the take surface says "Refill the machine" and fills it back to 12 of each.
// Empty with stock on the shelf, it says "No cups at the machine" (the Now line says where they are).
// 19 Oct 2026: the hands' buttons are icons (ControlHints), and the take surface can glow while the step is "take a cup"
// (BeverageStation asks; CupStack.Glow does the work): white cups on a white counter were the least visible thing in the
// frame.
// 1 NOV 2026 (his playtest, N175: "Where do I put it? What, that... that is so bad."): with the crate in hand he aimed at a
// paddle, the cup pads and the return for 12 s before the one spot that took it, the cup stack. Now EVERY spot on the machine
// takes the crate (the paddles and pads: BeverageControl; both of these surfaces; the housing: CrateTaker), through one
// refill here (RefillFrom), and the refill gets its moment: a sound, sparks, and "+9 cups, +9 beans" (the real numbers).
// ROUND 1 (1 Nov 2026, his D16: "A hold to pour with no cup, a hold to pour away, and no second cup with one drink ordered"):
//   * the RETURN takes a HOLD of A / E (NeedsHold): "Hold to pour away the Latte", "Hold to put the cup back", the ring filling
//     on the tray (HoldRing); a tap does nothing. At 29:55 (F1767) the aim help sat on this tray beside the Latte nozzle and
//     one press sent his cup back ("I accidentally threw it away because the aim helper is thinking that I'm doing that");
//     at 09:51 (F0571) "Pour away the Hot Chocolate" was one press from losing an order;
//   * the TAKE surface offers a second cup only while the open orders need one (DrinkOrders.CupWanted): he took two cups for
//     one latte and carried the spare for 3 min 17 s (observer B). With an empty cup already in hand and no order for another,
//     it isn't available at all, and the crosshair on it falls through to the nozzle selection ("Pour Latte").
public sealed class BeverageCupSupply : Interactable
{
    public GameObject cupPrefab;
    public bool discard;

    /// <summary>The cup the return would take (Round 1): E's hand's, or the one hand's that holds a cup not locked in the machine; null for none.</summary>
    private static DrinkJob CupToReturn(PlayerCarry carry)
    {
        if (carry == null) return null;
        if (carry.Carried is DrinkJob usual && !usual.Locked) return usual;
        DrinkJob only = null;
        for (int side = 0; side < carry.Capacity; side++)
        {
            if (!(carry.GetHandItem(side) is DrinkJob cup) || cup.Locked) continue;
            if (only != null) return null;   // two cups and E's hand holds neither: nothing to choose by
            only = cup;
        }
        return only;
    }

    public override bool IsAvailable
    {
        get
        {
            if (!isActiveAndEnabled) return false;
            PlayerCarry carry = PlayerCarry.Current;
            if (StockCrate.InHand(carry) != null || discard) return true;
            // Round 1 (D16): a second cup only when the orders need one (the first cup always).
            return DrinkOrders.CupWanted(carry);
        }
    }

    /// <summary>The return with a cup in hand takes a hold (Round 1, D16); the take surface never does.</summary>
    public override bool NeedsHold
    {
        get
        {
            if (!discard) return false;
            PlayerCarry carry = PlayerCarry.Current;
            return StockCrate.InHand(carry) == null && CupToReturn(carry) != null;
        }
    }

    public override string Prompt
    {
        get
        {
            var carry = PlayerCarry.Current;
            // 1 Nov 2026: the crate in hand first, on the return too (it said "Spare cups go back here" while he held the refill).
            if (StockCrate.InHand(carry) != null) return RefillWords;
            if (discard)
            {
                DrinkJob cup = CupToReturn(carry);
                if (cup == null) return $"Return or discard a cup · {ControlHints.LeftHand} / {ControlHints.RightHand} picks the hand";
                return cup.IsEmpty ? BeverageStation.HoldPutBackWords : BeverageStation.HoldPourAwayWords(cup.Drink.drinkName);
            }
            return carry == null || !carry.HasSpace ? "Both hands full · return a spare cup at the return / discard tray"
                : ShopInventory.Instance == null || ShopInventory.Instance.MachineCups <= 0 ? NoCupsWords(ShopInventory.Instance)
                : DrinkOrders.EmptyCupsInHand(carry) > 0 ? "Take another cup" : "Take empty cup";
        }
    }

    /// <summary>With a crate from the back shelf in hand (24 Oct 2026): what every spot on the machine says (1 Nov 2026).</summary>
    public const string RefillWords = "Refill the machine";

    /// <summary>"No cups at the machine" while the back shelf has some (a refill brings them); "Out of cups" when it's empty too.</summary>
    public static string NoCupsWords(ShopInventory stock) => stock != null && stock.ShelfCups > 0 ? "No cups at the machine" : "Out of cups";

    /// <summary>
    /// The refill's words as they pop over the machine (1 Nov 2026): the real numbers that went in, "+9 cups, +9 beans";
    /// "Already full" when nothing could (the machine filled up meanwhile: the crate goes, the shelf keeps its stock).
    /// </summary>
    public static string RefilledWords(int cupsIn, int beansIn)
    {
        if (cupsIn > 0 && beansIn > 0) return $"+{cupsIn} cups, +{beansIn} beans";
        if (cupsIn > 0) return $"+{cupsIn} cups";
        if (beansIn > 0) return $"+{beansIn} beans";
        return "Already full";
    }

    /// <summary>
    /// The one refill (1 Nov 2026), from any spot on the machine: the crate in either of Ace's hands fills the machine back to 12
    /// of each from the back shelf (ShopInventory.Refill), the crate goes, and the moment plays at <paramref name="at"/>: the
    /// cups' sound, sparks, and the numbers that went in. False with no crate in hand, paused, or once the day is over.
    /// </summary>
    public static bool RefillFrom(PlayerInteractor player, Vector3 at)
    {
        if (player == null || Time.timeScale <= 0 || DayClock.Instance != null && DayClock.Instance.DayOver) return false;
        PlayerCarry carry = player.GetComponent<PlayerCarry>();
        ShopInventory stock = ShopInventory.Instance;
        StockCrate crate = StockCrate.InHand(carry);
        if (carry == null || stock == null || crate == null) return false;
        int cupsBefore = stock.MachineCups, beansBefore = stock.MachineBeans;
        stock.Refill();
        int cupsIn = stock.MachineCups - cupsBefore, beansIn = stock.MachineBeans - beansBefore;
        Destroy(crate.gameObject);
        Sfx.Play("cup.return", at);
        Juice.Sparkle(at + Vector3.up * .1f);
        Juice.Words(at + Vector3.up * .3f, RefilledWords(cupsIn, beansIn), UiSkin.BrandBright);
        return true;
    }

    /// <summary>The stack's glow, on while the step is "take a cup" (called every frame by BeverageStation; it breathes).</summary>
    public void SetGlow(bool on) => CupStack.Glow.Set(this, on);

    private void OnDisable() => CupStack.Glow.Set(this, false);

    public override void Interact(PlayerInteractor player)
    {
        if (Time.timeScale <= 0 || DayClock.Instance != null && DayClock.Instance.DayOver) return;
        var carry = player.GetComponent<PlayerCarry>();
        var stock = ShopInventory.Instance;
        if (carry == null || stock == null) return;
        // 1 Nov 2026: the crate from the back shelf goes in here, on the return too (24 Oct: the take surface only).
        if (StockCrate.InHand(carry) != null)
        {
            RefillFrom(player, transform.position);
            return;
        }
        // Round 1 (D16): the return takes a hold, never a tap (FinishHold does the returning).
        if (discard) return;
        if (!DrinkOrders.CupWanted(carry)) return;   // Round 1 (D16): no second cup no order needs
        if (!carry.HasSpace || cupPrefab == null || cupPrefab.GetComponent<DrinkJob>() == null || !stock.TakeCup()) return;
        var made = Instantiate(cupPrefab).GetComponent<DrinkJob>();
        made.EnsureDispenserVisual();
        if (!carry.TryPickUp(made)) { Destroy(made.gameObject); stock.ReturnCup(); }
    }

    /// <summary>The hold at the return, held long enough (Round 1, D16): the cup goes back to the stock if empty; a drink is poured away.</summary>
    public override bool FinishHold(PlayerInteractor player)
    {
        if (!discard || player == null || Time.timeScale <= 0 || DayClock.Instance != null && DayClock.Instance.DayOver) return false;
        var carry = player.GetComponent<PlayerCarry>();
        var stock = ShopInventory.Instance;
        if (carry == null || stock == null || StockCrate.InHand(carry) != null) return false;
        DrinkJob cup = CupToReturn(carry);
        if (cup == null) return false;
        // The hand with that cup (E's own, or the only one holding a cup), then the cup goes.
        for (int side = 0; side < carry.Capacity; side++)
            if (carry.GetHandItem(side) == cup) { carry.SelectHand(side); break; }
        if (cup.IsEmpty) stock.ReturnCup();
        carry.Consume();
        Sfx.Play("cup.return", transform.position);
        return true;
    }
}
