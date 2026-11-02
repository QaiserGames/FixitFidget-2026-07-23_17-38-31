using UnityEngine;

// 19 Oct 2026: no percentage while pouring (the station's card shows a ring that fills instead; BeverageStation), and the
// hands' buttons are icons (ControlHints), never words in brackets.
// 1 Nov 2026 (his playtest, N175: "Where do I put it?"): with the refill crate in hand, a paddle or a cup pad takes it too
// (BeverageCupSupply.RefillFrom), as every spot on the machine does; a paddle no longer says "No beans: refill from the back
// shelf" to someone holding the refill (that line is BeverageStation's; its Prompt here is the fallback the labs read).
// ROUND 1 (1 Nov 2026, his D16: "A hold to pour with no cup"). At 09:36 (F0556) an Espresso poured into the empty grate: he
// pressed a paddle with no cup under it, hunting for the Hot Chocolate. The lock stands ("The beverage station dispenses whether
// or not a cup is present"), so a paddle with nothing under it still pours, onto the tray, spending the beans; but it takes a
// HOLD of A / E now (NeedsHold; PlayerInteractor.TrackHold fills the ring on the paddle, FinishHold pours), and a tap does
// nothing. With a cup under it a tap pours as before, and the labs' hand (Interact) still pours that way.
public sealed class BeverageControl : Interactable
{
    public BeverageSlot slot;
    public bool dispenseButton;
    public override bool IsAvailable => isActiveAndEnabled && slot != null;

    /// <summary>A paddle with nothing under its nozzle, able to pour: the waste that takes a hold (Round 1, D16).</summary>
    public bool PourWouldWaste =>
        dispenseButton && slot != null && slot.drink != null && !slot.IsPouring && slot.Cup == null
        && ShopInventory.Instance != null && ShopInventory.Instance.CanBrew(slot.drink)
        && StockCrate.InHand(PlayerCarry.Current) == null;

    public override bool NeedsHold => PourWouldWaste;

    public override string Prompt
    {
        get
        {
            if (slot == null) return "";
            var carry = PlayerCarry.Current;
            if (StockCrate.InHand(carry) != null) return BeverageCupSupply.RefillWords;   // 1 Nov 2026: the crate goes in anywhere
            if (dispenseButton) return PourWouldWaste ? BeverageStation.HoldPourNoCupWords(slot.drink.drinkName) : slot.PourPrompt;
            if (slot.drink == null) return "No drink assigned";
            if (slot.IsPouring) return $"Pouring {slot.drink.drinkName}";
            if (slot.Cup != null)
                return slot.Cup.IsEmpty ? "Take empty cup · aim at the drink's button to pour"   // 26 Oct 2026 (Drink buttons): the buttons carry pictures, not names
                    : carry == null || !carry.HasSpace ? "Both hands full · set down or deliver an item"
                    : $"Take {slot.drink.drinkName} ({slot.Cup.FreshnessStage.ToString().ToLowerInvariant()})";
            bool hasEmpty = carry != null && ((carry.GetHandItem(0) is DrinkJob left && left.IsEmpty)
                || (carry.GetHandItem(1) is DrinkJob right && right.IsEmpty));
            return hasEmpty ? $"Place cup under {slot.drink.drinkName}"
                : $"Take a cup · {ControlHints.LeftHand} / {ControlHints.RightHand} chooses that hand";
        }
    }
    public override void Interact(PlayerInteractor player)
    {
        if (!IsAvailable || player == null) return;
        // 1 Nov 2026: the refill crate in hand goes in here too (it used to pour, or take the cup, under the player's nose).
        if (StockCrate.InHand(player.GetComponent<PlayerCarry>()) != null)
        {
            BeverageCupSupply.RefillFrom(player, transform.position);
            return;
        }
        if (dispenseButton)
        {
            if (PourWouldWaste) return;   // Round 1 (D16): a tap never wastes; the hold does (FinishHold)
            slot.TryPour();
        }
        else slot.TransferCup(player.GetComponent<PlayerCarry>());
    }

    /// <summary>The hold on a paddle with nothing under it, held long enough: it pours all the same (the lock), onto the tray.</summary>
    public override bool FinishHold(PlayerInteractor player)
    {
        if (!IsAvailable || player == null || !PourWouldWaste) return false;
        return slot.TryPour();
    }

    public override void SetFocused(bool focused) { if (slot != null) slot.SetFocused(focused); }
}
