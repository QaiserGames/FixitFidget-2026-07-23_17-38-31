using UnityEngine;

// ---------------------------------------------------------------------------
// THE MACHINE'S HOUSING TAKES THE REFILL CRATE (1 Nov 2026; his playtest, N175)
//
// His words, the crate in hand at the machine: "Where do I put it? What, that... that is so bad. That is so bad and we need to
// work on that." Only the cup stack took it (CupStack, BeverageCupSupply); the paddles, the cup pads and the return each said
// their own thing to a man holding the refill, and the housing between them said nothing (the body collider has no
// Interactable of its own, so the crosshair's ray stopped there). Now every spot on the machine takes the crate: the controls
// through BeverageControl, both cup surfaces through BeverageCupSupply, and the housing through this, which BeverageStation
// adds while playing to each of the station's colliders that has no Interactable of its own (nothing in the scene changes).
//
// Only with a crate in hand is it there at all (IsAvailable), so by day the housing stays what it was: solid, and not a
// thing to use. Its priority stands above the drinks close-up's offer (StationCloseUp.OfferPriority): from above, with the
// crate in hand within reach of the machine, E refills in one press instead of opening the close-up first.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class CrateTaker : Interactable
{
    private void Awake() => SetPriority(StationCloseUp.OfferPriority + 1);

    public override bool IsAvailable =>
        isActiveAndEnabled && Time.timeScale > 0 && !(DayClock.Instance != null && DayClock.Instance.DayOver)
        && StockCrate.InHand(PlayerCarry.Current) != null;

    public override string Prompt => IsAvailable ? BeverageCupSupply.RefillWords : "";

    public override void Interact(PlayerInteractor player)
    {
        if (!IsAvailable || player == null) return;
        Collider body = GetComponent<Collider>();
        BeverageCupSupply.RefillFrom(player, body != null ? body.bounds.center : transform.position);
    }
}
