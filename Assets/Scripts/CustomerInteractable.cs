using UnityEngine;

// ---------------------------------------------------------------------------
// E ON A CUSTOMER: ONE DECISION FOR THE WORDS AND THE PRESS (1 Nov 2026, his playtest)
//
// The prompt and the press used to be two lists in two orders. The prompt had a state the press had no branch for: "✕ Their
// reunion film camera is ready" (her camera fixed on the mat, Grace frustrated across the bench), and ✕ fell through to
// Reassure, 15% of her tip each time (E1 B4; his words: "I thought I picked it up, and now it's saying pick up again"). Now
// Decide works out ONCE what ✕ would do for them (Verb), and the words, the press and the availability all come from it, so no
// prompt can promise what the press won't do:
//   * a state with no action of its own gets no prompt at all (their fixed device waiting on the mat; a cold drink in hand for
//     them): the Now line and the bench's card carry those words, and from above the device itself wins E
//     (PlayerInteractor.FrustratedAcrossTheBench);
//   * "Let me focus" is a HOLD (PlayerInteractor.TrackHold, FocusHoldSeconds; since 8 Nov 2026 the ring round the prompt's button, HoldRing): a tap does
//     nothing here. An accidental ✕ at 03:47 on Day 1, while he carried her camera, had silenced Grace's stories into Day 2's
//     "You need quiet" (verify q1). Its words say so: "Hold to ask Grace for quiet";
//   * Reassure and Let me focus are SOFT words (SoftWord): with anything in Ace's hands, Set down and Hand back within reach
//     come first (PlayerInteractor.FindFloorTargetAmong; N015).
//
// A WRONG DRINK IS REFUSED (Round 3, his 6 Nov playtest; his pick N1 a: "a wrong drink refused ('That's not my latte.': the cup, the
// beans, the walk and her wait are the cost)"). His words: "I want players to make mistakes so that they reuse or they have to get
// more cups". Now that any cup and any nozzle can be had at the machine, a drink that isn't theirs can reach them. Before, E had no
// verb for it at all (CanReceiveDrink takes their own drink only), so the mistake was invisible: nothing happened, or "Reassure".
//   * Offer (Decide, after the hand-backs, before the soft words): waiting for a drink, Ace holding another fit to serve and none
//     of theirs (CustomerBrain.WrongDrinkOffered). The words match the press: "Offer the Coffee", not "Serve": ✕ offers, and
//     whether it is theirs is theirs to say;
//   * the press: they say "That's not my latte." over their head (Barks, the order's own plate, with the picture of the drink they
//     DID ask for beside it, as their order wore it), shake their head when standing, and the cup stays in Ace's hand. No tip, no
//     patience, no review changes: the cost is the cup, the beans, the walk and their wait (a new consequence would be a new rule,
//     his option c, not picked). Handbacks stay quick transactions and a refusal is a world bubble, never the panel (Bible §2);
//   * from above an offer loses to someone in reach who wants what Ace holds (PlayerInteractor.FindFloorTargetAmong); in first
//     person the crosshair says who.
//
// NOBODY IN THE ROOM IS MUTE (Round 6, 8 Nov 2026; his 7 Nov words: "remember this should feel real and natural, where every npc
// actually is someone, and has a routine or a certain set of dialogue"; his call 6: talk to anyone, RPG style). A customer seated at
// a table waiting on Ace, with nothing else for ✕ to do for them (no drink in hand for them, no device to hand back, no reassurance
// due: Reassure keeps its place above this, since it IS the word to someone going under), gets SmallTalk (last in Decide): "Talk to
// Priya", and they say a line of their own (GuestGossip.TalkTo: their card's, their kind's, the shared eight; a long wait's line
// under the sweat drop), look round at Ace, and nothing about their job changes (no tip, no patience: it isn't Reassure). It ranks
// under every chore (-1: Priority) and is a soft word (SoftWord), so a cup to clear or a place to set a device down still comes
// first; the person Ace faces from above wins it anyway (PlayerInteractor.FacedTalk).
// ---------------------------------------------------------------------------
public class CustomerInteractable : Interactable
{
    private CustomerBrain brain;

    /// <summary>What ✕ would do for them right now (Decide): the words, the press and the availability all read this.</summary>
    public enum Verb { None, Serve, Apologise, Talk, CounterFix, HandBack, Focus, Reassure, Offer, SmallTalk }

    private void Awake()
    {
        brain = GetComponent<CustomerBrain>();
    }

    /// <summary>
    /// Worked out once, in one order: their drink in hand; sorry, we're out (ranked above reassurance on purpose: if their
    /// drink can't be made, calming them down only postpones the same dead end); hearing them or their decision at the
    /// counter; the counter phone; their finished device in hand; a drink that isn't theirs, offered (Round 3: they refuse it;
    /// after the hand-backs, so their device or their own drink always wins); a hold for quiet; a word of reassurance. None: ✕
    /// has nothing for them (a cold drink in hand for them: the Now line says where it goes; their fixed device waiting on the
    /// mat: E is the device's).
    /// </summary>
    public Verb Decide()
    {
        if (brain == null) return Verb.None;
        if (brain.HasColdDrinkForOrder) return Verb.None;
        if (brain.CanReceiveDrink) return Verb.Serve;
        if (brain.CanApologiseForDrink) return Verb.Apologise;
        if (brain.CanHearIntake || brain.CanDecide) return Verb.Talk;
        if (brain.CanFixAtCounter) return Verb.CounterFix;
        if (brain.JobReady) return Verb.HandBack;
        if (brain.WrongDrinkOffered != null) return Verb.Offer;
        if (brain.CanRequestFocus) return Verb.Focus;
        if (brain.CanReassure && !brain.JobNeedsAttention) return Verb.Reassure;
        // Round 6: seated at a table, waiting, with nothing else to offer: a talk (see the header).
        if (brain.CanSmallTalk && GuestGossip.Instance != null && GuestGossip.Instance.CanTalk(brain.transform)) return Verb.SmallTalk;
        return Verb.None;
    }

    public override bool IsAvailable => Decide() != Verb.None;

    /// <summary>Round 6: small talk ranks under every chore in reach (GossipChat.SmallTalkPriority); every other verb keeps the authored rank.</summary>
    public override int Priority => Decide() == Verb.SmallTalk ? GossipChat.SmallTalkPriority : base.Priority;

    // What only happens across the counter: hearing them, their decision, and the counter phone. Since playtest 3
    // (stations as reach) nothing is stepped up to: from behind the counter (PlayerInteractor.BehindCounter) E talks,
    // to whoever the crosshair is on in first person and to whoever has waited longest from above.
    public bool CounterBusiness => brain != null && (brain.CanHearIntake || brain.CanDecide || brain.CanFixAtCounter);

    // Which of those actions can be done from the shop floor, rather than only
    // from behind the counter. Intake is a proper conversation and stays
    // counter-only; handing things over and reassuring people happen wherever
    // they're standing.
    public bool FloorAvailable
    {
        get
        {
            switch (Decide())
            {
                case Verb.Serve:
                case Verb.Apologise:
                case Verb.HandBack:
                case Verb.Offer:
                case Verb.Focus:
                case Verb.Reassure:
                case Verb.SmallTalk:
                    return true;
                default:
                    return false;
            }
        }
    }

    /// <summary>A word, not a hand-over (1 Nov 2026): Reassure, the hold for quiet, or (Round 6) small talk. With anything in Ace's
    /// hands these lose to Set down and Hand back within reach (N015: "Reassure, Set down, like, what I'm trying to do both, and I
    /// can't").</summary>
    public bool SoftWord
    {
        get
        {
            Verb verb = Decide();
            return verb == Verb.Reassure || verb == Verb.Focus || verb == Verb.SmallTalk;
        }
    }

    /// <summary>The prompt takes a hold, not a tap (1 Nov 2026): "Let me focus". (Interactable's since Round 1: the drinks machine's wastes hold too.)</summary>
    public override bool NeedsHold => Decide() == Verb.Focus;

    /// <summary>✕ would offer them a drink that isn't theirs, and they'd refuse it (Round 3, N1 a; PlayerInteractor: from above this loses to a hand-over in reach).</summary>
    public bool OffersWrongDrink => Decide() == Verb.Offer;

    /// <summary>How many times they have refused a drink offered to them (labs).</summary>
    public int Refusals { get; private set; }

    /// <summary>
    /// What they say to a drink that isn't theirs (Round 3, his pick's own words: "That's not my latte."), their drink as a
    /// sentence says it ("hot chocolate", as their order does: CustomerIdentity). The same words from everyone for now: a line of
    /// each character's own is his sister's to write (it would be a new beat in CustomerIdentity's pools).
    /// </summary>
    public static string WrongDrinkWords(DrinkDefinition wanted) =>
        $"That's not my {(wanted != null && !string.IsNullOrWhiteSpace(wanted.drinkName) ? wanted.drinkName.Trim().ToLowerInvariant() : "drink")}.";

    /// <summary>Whose E this is.</summary>
    public CustomerBrain Brain => brain;

    // ACROSS THE COUNTER (playtest 4, 10 Oct 2026; PlayerInteractor): the repair bar hands things over the counter.

    /// <summary>
    /// Waiting for what Ace is holding: their drink, or their device finished (in one piece, nothing left to fix). From
    /// behind the counter or the repair bar's bench, E hands it over whatever else is nearer.
    /// </summary>
    public bool HandOverReady => brain != null && (brain.CanReceiveDrink
        || brain.JobReady && brain.ActiveJob != null && brain.ActiveJob.IsComplete);

    /// <summary>
    /// Anything else E would do for them from the floor, over the counter, when nothing nearer is in reach: everything
    /// but handing back a device that isn't finished (E on them would hand it back unfixed; at the bench it's set down,
    /// and a deliberate early hand-back is still a walk round, or the crosshair in first person) and a cold cup (E does
    /// nothing with that).
    /// </summary>
    public bool HelpAcrossTheCounter => brain != null && FloorAvailable && !brain.HasColdDrinkForOrder
        && (brain.CanReceiveDrink || !brain.JobReady || brain.ActiveJob != null && brain.ActiveJob.IsComplete);

    /// <summary>The hold's words (1 Nov 2026): "Hold to ask Grace for quiet". The hold is PlayerInteractor's; a tap does nothing.</summary>
    public static string FocusWords(string name) => $"Hold to ask {(string.IsNullOrWhiteSpace(name) ? "them" : name)} for quiet";

    public override string Prompt
    {
        get
        {
            if (brain == null) return "";
            switch (Decide())
            {
                // Record.Subject is what they CAME for. For a drink-only walk-in
                // that happens to be the drink; for a repair customer who ordered a
                // coffee while waiting it's their pocket watch — so this read
                // "Serve the Pocket Watch" while you stood there holding a latte.
                // WantedDrinkName covers both.
                case Verb.Serve: return $"Serve the {brain.WantedDrinkName}";
                case Verb.Apologise: return $"Sorry, we're out of {brain.WantedDrinkName}";
                // 16 Nov 2026 (round 1): named as every prompt names a person (DayOneGuideUI.Called): "Talk to the Officer", as the
                // guide's card says it (this read "Talk to Officer" at the cart).
                case Verb.Talk: return $"Talk to {DayOneGuideUI.Called(brain)}";
                case Verb.CounterFix: return brain.HumanConversation.Finished ? "Return the phone" : "Check the mute switch";
                case Verb.HandBack:
                {
                    // The grade is shown BEFORE you commit. This is the whole point:
                    // without it, handing back a half-done repair is a nasty surprise
                    // rather than a choice you made under pressure.
                    JobGrade g = brain.PendingGrade;
                    return g switch
                    {
                        JobGrade.Perfect => "Hand it back",
                        // The grade's name isn't what it means to them: they leave with it still broken (playtest 4 run 2, the
                        // first hour: 'To a stranger, "Rejected" doesn't say "she leaves with it broken"'). PLACEHOLDER COPY.
                        JobGrade.Rejected => "Give it back unfixed",
                        _ => $"Hand it back ({g})",
                    };
                }
                case Verb.Focus: return FocusWords(DayOneGuideUI.Called(brain));
                case Verb.Reassure: return "Reassure";
                // Round 6: the same words as a guest's talk ("Talk to Priya"), the same press (no panel, no camera).
                case Verb.SmallTalk: return GossipChat.PromptFor(brain.CustomerName);
                // Round 3 (N1 a): the drink in hand, by its own name ("Offer the Coffee"); "Serve the Hot Chocolate" names theirs.
                case Verb.Offer:
                {
                    DrinkJob cup = brain.WrongDrinkOffered;
                    return OfferWords(cup != null ? cup.Drink : null);
                }
                default: return "";
            }
        }
    }

    /// <summary>The prompt that offers a drink that isn't theirs (Round 3): "Offer the Coffee". ✕ offers; they say whether it's theirs.</summary>
    public static string OfferWords(DrinkDefinition drink) => $"Offer the {(drink != null ? drink.drinkName : "drink")}";

    public override void Interact(PlayerInteractor player)
    {
        if (brain == null || player == null) return;
        switch (Decide())
        {
            // Quick handovers — no camera move, no panel.
            case Verb.Serve:
                brain.ServeDrink(player.GetComponent<PlayerCarry>());
                return;
            case Verb.Apologise:
                brain.ApologiseForDrink();
                return;
            case Verb.Talk:
            {
                // The intake beat: a proper conversation.
                ConversationController conv = player.GetComponent<ConversationController>();
                if (conv != null) conv.Begin(brain);
                return;
            }
            case Verb.CounterFix:
                player.GetComponent<CounterRepairView>()?.Open(brain);
                return;
            case Verb.HandBack:
                brain.CompleteJob();
                return;
            case Verb.Focus:
                // A hold, never a tap (1 Nov 2026): PlayerInteractor.TrackHold calls FinishHold once it has been held long enough.
                return;
            case Verb.Reassure:
                brain.Reassure();
                return;
            case Verb.Offer:
                RefuseTheDrink();
                return;
            case Verb.SmallTalk:
                // Round 6: a line of their own in the bubble, said as their name; nothing about their job changes.
                if (GuestGossip.Instance != null) GuestGossip.Instance.TalkTo(brain);
                return;
            default:
                return;
        }
    }

    // ROUND 3 (N1 a): a drink that isn't theirs, offered: they say so over their head and the cup stays in Ace's hand. Through Barks,
    // the plate their order was called on (CustomerBrain.CallOrder), with their own drink's picture beside the words, so the line
    // says both what's wrong and what they want (his girlfriend reads the picture first). A head shake standing (seated, the
    // upper body's standing clips don't apply: NpcBeats), and the cup's own pick-up sound at Ace's hand: it came back to him.
    // Nothing else: no tip, no patience, no review (a cost of its own would be a new rule, his option c).
    private void RefuseTheDrink()
    {
        DrinkJob cup = brain.WrongDrinkOffered;
        if (cup == null) return;
        DrinkDefinition wanted = brain.WantedDrink;
        string speaker = brain.Identity != null ? brain.Identity.DisplayName : brain.name;
        Barks.Say(brain.transform, speaker, WrongDrinkWords(wanted), 0f, CustomerBrain.OrderIcon(wanted));
        NpcBeats beats = brain.GetComponent<NpcBeats>();
        NpcSeating seating = brain.GetComponent<NpcSeating>();
        if (beats != null && (seating == null || !seating.IsSeated)) beats.PlayUpper(NpcBeats.Clip.HeadShake);
        Sfx.Play("cup.pickup", cup.transform.position);
        Refusals++;
    }

    /// <summary>The hold for quiet, held long enough (PlayerInteractor.TrackHold): the request goes through. True when it took.</summary>
    public override bool FinishHold(PlayerInteractor player)
    {
        if (brain == null || Decide() != Verb.Focus) return false;
        brain.RequestFocus();
        return !brain.CanRequestFocus;
    }

    public override void SetFocused(bool focused)
    {
        if (brain != null && focused) brain.ShowBubble(true);
    }
}
