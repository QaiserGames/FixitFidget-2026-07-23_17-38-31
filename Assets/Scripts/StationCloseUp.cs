using UnityEngine;

// ---------------------------------------------------------------------------
// THE DRINKS CLOSE-UP, FROM ABOVE (stations as reach, playtest 3, 7 Oct 2026; claude/playtest-3-sessions-2-6-plan.md §2.1)
//
// Mansoor's note: too much button pressing at the counter, the bench and the espresso machine, in both cameras. The
// stations aren't rooms any more: nothing is stepped up to. The one close-up that stays is the dispenser's, in the
// overhead view only, because pouring can't be read from twenty metres up: E beside the dispenser opens it (the
// station's own camera, as F used to), and walking (the left stick or WASD), B or Esc leave it. In first person the
// dispenser's controls work on Ace's own crosshair and there is no close-up at all.
//
// Made while playing by PlayerInteractor, on a child of the dispenser's station (a child, so the dispenser's colliders
// still find the station itself first); offered to an Ace standing at the dispenser in the overhead view, ahead of
// what's within reach on the counter behind him (Offer Priority).
//
// 2 NOV 2026 (the fix round; his N175 of 1 Nov: "Where do I put it? What, that... that is so bad"). WITH THE REFILL CRATE IN
// HAND THIS OFFER IS THE REFILL TOO. Round 0 made every spot on the machine take the crate, and from above E refilled at once
// wherever the housing was in E's reach (CrateTaker, one priority above this offer). But this offer reaches 1.5 m from the
// stand point, measured to the stand point, and E's reach (2.2 m) is measured to the colliders: at the far edge, straight in
// front of the machine, the housing is out of reach while the offer is E, and it still said "Prepare drinks" and opened the
// close-up, the wrong words and two presses for the man holding the refill (the restock lab's sweep, Round 0's run on his Mac:
// "Drinks close-up (made while playing) (StationCloseUp): \"Prepare drinks\""). Now, with a crate in either hand, it says
// "Refill the machine" and E refills (BeverageCupSupply.RefillFrom, the one refill every spot shares), one press, no close-up.
// Without a crate nothing changes.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class StationCloseUp : Interactable
{
    /// <summary>Ahead of a device or a cup (3) and a customer (2); a ringing support phone (5) still comes first.</summary>
    public const int OfferPriority = 4;

    public StationInteractable station;

    private void Awake() => SetPriority(OfferPriority);

    /// <summary>Makes the dispenser's offer (once).</summary>
    public static StationCloseUp For(StationInteractable station)
    {
        if (station == null) return null;
        StationCloseUp existing = station.GetComponentInChildren<StationCloseUp>(true);
        if (existing != null) return existing;
        var go = new GameObject("Drinks close-up (made while playing)");
        go.transform.SetParent(station.transform, false);
        var offer = go.AddComponent<StationCloseUp>();
        offer.station = station;
        return offer;
    }

    /// <summary>A crate from the back shelf is in Ace's hands: E here refills the machine (2 Nov 2026).</summary>
    public static bool Refilling => StockCrate.InHand(PlayerCarry.Current) != null;

    public override bool IsAvailable => station != null && station.isActiveAndEnabled;
    public override string Prompt => Refilling ? BeverageCupSupply.RefillWords : station != null ? station.StationLabel : "";

    public override void Interact(PlayerInteractor player)
    {
        if (player == null || station == null) return;
        // 2 Nov 2026 (N175): the crate in hand goes in from here too; the close-up would only have asked for a second press.
        if (StockCrate.InHand(player.GetComponent<PlayerCarry>()) != null)
        {
            BeverageCupSupply.RefillFrom(player, MachineMiddle());
            return;
        }
        player.EnterStation(station);
    }

    // Where the refill's moment plays (its sparks and "+9 cups, +9 beans"): the middle of the machine's own colliders (the
    // housing, the controls, the stack and the return), its face, as the housing's own refill plays at its middle (CrateTaker).
    private Vector3 MachineMiddle()
    {
        bool any = false;
        Bounds all = default;
        foreach (Collider part in station.GetComponentsInChildren<Collider>())
        {
            if (part == null || !part.enabled) continue;
            if (!any) { all = part.bounds; any = true; }
            else all.Encapsulate(part.bounds);
        }
        return any ? all.center : station.transform.position;
    }
}
