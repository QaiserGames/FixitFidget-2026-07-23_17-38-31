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
// ROUND 3 (his 6 Nov playtest; his pick N1 a). The second bullet is undone. His words, Day 1 at Nina's hot chocolate: "I can't
// press another cup and get something else... I would want there to be more freedom because I want players to make mistakes so
// that they reuse or they have to get more cups"; Day 2 at Grace's latte he tried to grab a second cup (his a2) and ✕ poured her
// Latte instead. So the stack is the crosshair's own whatever Ace holds, and the take surface does what a stack of cups does:
//   * a hand free: a cup into it, a second with one drink ordered or none ("Take another cup"); the stack still glows only while a
//     cup is the next step (CupWanted, BeverageStation);
//   * no hand free: the stack takes a cup BACK (CupBackOnTheStack), on a HOLD, as the return does ("Hold to put the cup back"):
//     the spare first, an empty cup, which goes back to the stock; with only drinks in hand, E's hand's drink is poured away, cup
//     and beans lost, exactly as at the return today, and the words say so ("Hold to pour away the Latte"). A hold, because the
//     stack is an aim target and ✕ meant for a nozzle beside it must not lose a cup (29:55 on 1 Nov was this accident at the
//     return). With a hand free the tap takes and the stack takes nothing back: one press, one deed. A single spare cup with a
//     hand free goes back at the return, as before ("Spare cups go back here"), or here once a second cup fills the other hand.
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

    /// <summary>
    /// The cup the STACK takes back (Round 3, N1 a), or null: only with no hand free (a free hand takes a cup there). The spare
    /// first, an empty cup that isn't locked in the machine (E's hand's, else the other's), which goes back to the stock; with only
    /// drinks in hand, E's hand's drink (else the one hand's), which is poured away, as at the return. The machine's line and the
    /// hold read this one rule (BeverageStation.AtStack, FinishHold).
    /// </summary>
    public static DrinkJob CupBackOnTheStack(PlayerCarry carry)
    {
        if (carry == null || carry.HasSpace) return null;
        DrinkJob usual = carry.Carried as DrinkJob;
        if (usual != null && !usual.Locked && usual.IsEmpty) return usual;
        DrinkJob drink = null;
        for (int i = 0; i < carry.Count; i++)
        {
            if (!(carry.GetItem(i) is DrinkJob cup) || cup.Locked) continue;
            if (cup.IsEmpty) return cup;
            if (drink == null) drink = cup;
        }
        return usual != null && !usual.Locked ? usual : drink;
    }

    // Round 3 (N1 a): the take surface is always there to use (a cup into a free hand; with no hand free one goes back, on a hold;
    // its words say why when neither can be: no cups at the machine, both hands full of other things). Until 6 Nov (Round 1, D16)
    // a second cup no order needed was refused here, and the crosshair fell through to the selection: ✕ "on the cups" poured.
    // 10 Nov 2026 (the spine): on the cart the return is an arm's length from the till, so from above its "Return or discard a
    // cup" was E's whenever nobody was at the cart. There it is a thing to use only with something to give it (a cup, a drink,
    // the refill's crate). In the café it is as it was: always there (its words teach what the tray is).
    public override bool IsAvailable => isActiveAndEnabled && !(discard && CartChapter.Active && NothingForTheReturn);

    static bool NothingForTheReturn
    {
        get
        {
            PlayerCarry carry = PlayerCarry.Current;
            if (carry == null) return true;
            if (StockCrate.InHand(carry) != null) return false;
            for (int i = 0; i < carry.Count; i++) if (carry.GetItem(i) is DrinkJob) return false;
            return true;
        }
    }

    /// <summary>
    /// A hold, never a tap: the return with a cup in hand (Round 1, D16), and the stack with no hand free, taking one back (Round 3,
    /// N1 a). The stack with a hand free takes a cup on a tap.
    /// </summary>
    public override bool NeedsHold
    {
        get
        {
            PlayerCarry carry = PlayerCarry.Current;
            if (StockCrate.InHand(carry) != null) return false;
            return discard ? CupToReturn(carry) != null : CupBackOnTheStack(carry) != null;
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
            // Round 3 (N1 a): no hand free, a cup goes back here on a hold, and the words say which deed it is.
            DrinkJob back = CupBackOnTheStack(carry);
            if (back != null) return back.IsEmpty ? BeverageStation.HoldPutBackWords : BeverageStation.HoldPourAwayWords(back.Drink.drinkName);
            return carry == null || !carry.HasSpace ? BeverageStation.HandsFullWords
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
        // Round 3 (N1 a): a cup whatever the orders need (D16's "no second cup" undone). With no hand free the stack takes one back
        // instead, on a hold (FinishHold): a tap does nothing then.
        if (CupBackOnTheStack(carry) != null) return;
        if (!carry.HasSpace || cupPrefab == null || cupPrefab.GetComponent<DrinkJob>() == null || !stock.TakeCup()) return;
        var made = Instantiate(cupPrefab).GetComponent<DrinkJob>();
        made.EnsureDispenserVisual();
        if (!carry.TryPickUp(made)) { Destroy(made.gameObject); stock.ReturnCup(); }
    }

    /// <summary>
    /// The hold, held long enough. At the return (Round 1, D16): E's hand's cup, or the only one, goes back to the stock if empty; a
    /// drink is poured away. At the stack with no hand free (Round 3, N1 a): the spare goes back the same way (CupBackOnTheStack:
    /// an empty cup first; with only drinks in hand, E's hand's drink is poured away, cup and beans lost, as at the return).
    /// </summary>
    public override bool FinishHold(PlayerInteractor player)
    {
        if (player == null || Time.timeScale <= 0 || DayClock.Instance != null && DayClock.Instance.DayOver) return false;
        var carry = player.GetComponent<PlayerCarry>();
        var stock = ShopInventory.Instance;
        if (carry == null || stock == null || StockCrate.InHand(carry) != null) return false;
        return PutBack(carry, stock, discard ? CupToReturn(carry) : CupBackOnTheStack(carry), transform.position);
    }

    /// <summary>
    /// <paramref name="cup"/> out of Ace's hands: back to the stock if empty, else poured away (the cup and the beans are gone), with
    /// the cups' sound at <paramref name="at"/>. The hand that holds it is chosen first (E's own, or the one with it). False for none.
    /// </summary>
    public static bool PutBack(PlayerCarry carry, ShopInventory stock, DrinkJob cup, Vector3 at)
    {
        if (carry == null || cup == null || cup.Locked || !carry.Contains(cup)) return false;
        for (int side = 0; side < carry.Capacity; side++)
            if (carry.GetHandItem(side) == cup) { carry.SelectHand(side); break; }
        if (cup.IsEmpty && stock != null) stock.ReturnCup();
        carry.Consume();
        Sfx.Play("cup.return", at);
        return true;
    }
}
