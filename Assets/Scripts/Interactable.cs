using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    [SerializeField] private int priority = 0;

    /// <summary>With several in reach, the higher is offered first; equal, the nearer. Virtual since Round 6 (8 Nov 2026): a seated
    /// customer's small talk ranks under every chore (-1) while their other verbs keep the authored rank (CustomerInteractable).</summary>
    public virtual int Priority => priority;

    /// <summary>
    /// For things made in code (a night's zone, say), which have no Inspector: with several in reach,
    /// the higher priority is offered first; equal, the nearer one. Barnaby on the stoop (0) beats the
    /// way into the house (-1), so "Take Barnaby" stays first while he stands there.
    /// </summary>
    protected void SetPriority(int value) => priority = value;

    public virtual bool IsAvailable => true;
    public abstract string Prompt { get; }
    public abstract void Interact(PlayerInteractor player);

    /// <summary>
    /// The Prompt is a reason, not an action: the button does nothing here, and the words say why ("Grace is waiting at the
    /// counter", "Hands full: set something down first"). The HUD may draw such a line greyed, without the button's icon
    /// (1 Nov 2026, his playtest: "Work on your thrift phone" was offered and shut, twice, while Grace waited at the counter).
    /// </summary>
    public virtual bool PromptIsReason => false;

    // ---------- a hold, not a tap (1 Nov 2026) ----------
    //
    // "Let me focus" was the first (Round 0, C1: an accidental ✕ silenced Grace's stories into Day 2). His D16 of 1 Nov adds the
    // drinks machine's wastes: pouring with no cup under the nozzle ("No cup: pouring wastes the Espresso", F0556), pouring a
    // finished drink away ("Pour away the Hot Chocolate", F0571: one press loses an order), and putting a cup back (N123, 29:55:
    // "I accidentally threw it away because the aim helper is thinking that I'm doing that"). A thing that NeedsHold says so in
    // its Prompt ("Hold to ..."), does nothing on Interact (a tap), and does the deed in FinishHold once PlayerInteractor.TrackHold
    // has seen ✕ / E held for PlayerInteractor.HoldSeconds; the ring (HoldRing) fills meanwhile, at HoldPoint.

    /// <summary>The prompt takes a hold of ✕ / E, never a tap (PlayerInteractor.TrackHold; the words say "Hold to ...").</summary>
    public virtual bool NeedsHold => false;

    /// <summary>Held long enough: the deed itself (a tap's Interact does nothing while NeedsHold). True when it took.</summary>
    public virtual bool FinishHold(PlayerInteractor player) => false;

    /// <summary>Where the hold's ring sits while it fills: the thing's own middle (its collider's; since 8 Nov 2026 a person's hold rings the prompt's button instead).</summary>
    public virtual Vector3 HoldPoint
    {
        get
        {
            Collider own = GetComponent<Collider>();
            if (own == null) own = GetComponentInChildren<Collider>();
            return own != null ? own.bounds.center : transform.position;
        }
    }

    // Called when the crosshair lands on / leaves this thing.
    public virtual void SetFocused(bool focused) { }
}
