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
//   * "Let me focus" is a HOLD (PlayerInteractor.TrackHold, FocusHoldSeconds; the ring beside their head, HoldRing): a tap does
//     nothing here. An accidental ✕ at 03:47 on Day 1, while he carried her camera, had silenced Grace's stories into Day 2's
//     "You need quiet" (verify q1). Its words say so: "Hold to ask Grace for quiet";
//   * Reassure and Let me focus are SOFT words (SoftWord): with anything in Ace's hands, Set down and Hand back within reach
//     come first (PlayerInteractor.FindFloorTargetAmong; N015).
// ---------------------------------------------------------------------------
public class CustomerInteractable : Interactable
{
    private CustomerBrain brain;

    /// <summary>What ✕ would do for them right now (Decide): the words, the press and the availability all read this.</summary>
    public enum Verb { None, Serve, Apologise, Talk, CounterFix, HandBack, Focus, Reassure }

    private void Awake()
    {
        brain = GetComponent<CustomerBrain>();
    }

    /// <summary>
    /// Worked out once, in one order: their drink in hand; sorry, we're out (ranked above reassurance on purpose: if their
    /// drink can't be made, calming them down only postpones the same dead end); hearing them or their decision at the
    /// counter; the counter phone; their finished device in hand; a hold for quiet; a word of reassurance. None: ✕ has nothing
    /// for them (a cold drink in hand for them: the Now line says where it goes; their fixed device waiting on the mat: E is
    /// the device's).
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
        if (brain.CanRequestFocus) return Verb.Focus;
        if (brain.CanReassure && !brain.JobNeedsAttention) return Verb.Reassure;
        return Verb.None;
    }

    public override bool IsAvailable => Decide() != Verb.None;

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
                case Verb.Focus:
                case Verb.Reassure:
                    return true;
                default:
                    return false;
            }
        }
    }

    /// <summary>A word, not a hand-over (1 Nov 2026): Reassure, or the hold for quiet. With anything in Ace's hands these lose
    /// to Set down and Hand back within reach (N015: "Reassure, Set down, like, what I'm trying to do both, and I can't").</summary>
    public bool SoftWord
    {
        get
        {
            Verb verb = Decide();
            return verb == Verb.Reassure || verb == Verb.Focus;
        }
    }

    /// <summary>The prompt takes a hold, not a tap (1 Nov 2026): "Let me focus". (Interactable's since Round 1: the drinks machine's wastes hold too.)</summary>
    public override bool NeedsHold => Decide() == Verb.Focus;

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
                case Verb.Talk: return $"Talk to {brain.CustomerName}";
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
                default: return "";
            }
        }
    }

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
            default:
                return;
        }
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
