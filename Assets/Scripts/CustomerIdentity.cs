using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One thing Ace can ask about on this visit (CustomerIdentity.Topics): a line in the conversation's reply
/// list and the answer (the dialogue pass, claude/dialogue-skyrim-proposal.md §6.4). The same object all
/// visit long, so a topic stays greyed once asked.
/// </summary>
public sealed class TopicChoice
{
    public readonly string Id;
    /// <summary>What Ace says, in the reply list.</summary>
    public readonly string Ask;
    /// <summary>Their answer: one line per beat.</summary>
    public readonly string Answer;
    /// <summary>The night thing it's about (their mention of it), or null.</summary>
    public readonly NightThing Thing;
    public bool Asked { get; internal set; }
    /// <summary>Asking it put something new in Ace's notebook.</summary>
    public bool Taught { get; internal set; }

    public TopicChoice(string id, string ask, string answer, NightThing thing)
    {
        Id = id ?? "";
        Ask = ask ?? "";
        Answer = answer ?? "";
        Thing = thing;
    }
}

public class CustomerIdentity : MonoBehaviour
{
    // Only ever APPEND to this — it's serialized by index in DialogueSet lookups
    // and headed for save data with the memory pass.
    public enum Beat { Intake, Accepted, Completed, Declined, Reassured, StormedOut, OrderedDrink }

    public string DisplayName { get; private set; } = "Customer";
    public Color ThemeColor { get; private set; } = Color.white;
    public bool IsRegular => profile != null;
    public CustomerProfile Profile => profile;

    // Exposed for the day log, so a run can be read back as "the impatient
    // ones are the ones storming out" rather than just "three people left".
    public CustomerArchetype Archetype => archetype;
    public int Relationship { get; private set; }
    public bool HasMetBefore { get; private set; }
    public bool RemembersFocusBoundary => previousVisit != null && previousVisit.focusBoundarySet;
    /// <summary>This visit is Grace's camera episode (her intake is the authored story).</summary>
    public bool IsGraceCameraRequest => isGraceCameraRequest;
    /// <summary>
    /// Which of her two camera visits this is (specs/days-1-3.md §5.3, R2): Day 1's clean or Day 2's shutter, from the job's
    /// fault type; None when this visit isn't her camera episode.
    /// </summary>
    public GraceCameraVisit GraceVisit => isGraceCameraRequest ? graceVisit : GraceCameraVisit.None;
    public CustomerReturnOutcome ReturnOutcome => CustomerReturnPolicy.Classify(previousVisit);
    public PortraitExpression Expression { get; private set; } = PortraitExpression.Neutral;
    // Regulars have faces. Walk-ins fall back to a silhouette in the UI.
    public Sprite Portrait => PortraitAt(1f);

    private CustomerProfile profile;
    private CustomerArchetype archetype;
    private RegularMemoryData previousVisit;
    private Beat lastBeat = Beat.Intake;
    private string deviceName = "thing";
    private bool isGraceCameraRequest;
    // Read only while isGraceCameraRequest is true (GraceVisit), so a reused identity never carries it into another visit.
    private GraceCameraVisit graceVisit;
    // A visit for a drink only: the intake orders it by name ({a drink}, {drink}) rather than bringing
    // a device in (the repair lines would say "my Latte: broken").
    private bool drinkVisit;
    private string drinkName = "drink";
    // A face set for a line outside the usual beats (Feel: the morning after a night). The panel shows it
    // until their next line, however low their patience.
    private bool feltAside;
    // The dialogue pass: this visit's things to ask about (built when first asked for), whether they have
    // told Ace about their night thing yet, and a short line for the screen once the conversation closes.
    private List<TopicChoice> topics;
    private bool nightMentionHeard;
    private string closingNote = "";
    private const int MaxTopics = 2;

    // It arrives as a ticket label ("Cracked Screen", "Frozen Boot Sequence - Reconnect Signal") and comes out mid-sentence,
    // so it's turned into the way a person says it on the way in (FaultSpeech: "the screen's cracked", "it's frozen on the
    // start-up screen"). Lower-casing alone (until playtest 4) still read the label aloud: "This is frozen boot sequence -
    // reconnect signal." The ticket and the bench keep the label.
    private string faultName = "something";

    public void SetupRegular(
        CustomerProfile p,
        int relationship = 0,
        bool hasMetBefore = false)
    {
        profile = p;
        archetype = null;
        DisplayName = p.characterName;
        ThemeColor = p.themeColor;
        Relationship = relationship;
        HasMetBefore = hasMetBefore;
        previousVisit = null;
        isGraceCameraRequest = false;
        drinkVisit = false;
        feltAside = false;
        ResetVisitTalk();
        lastBeat = Beat.Intake;
        Expression = PortraitExpression.Neutral;
    }

    public void SetupRegular(CustomerProfile p, RegularMemoryData memory)
    {
        SetupRegular(p, memory != null ? memory.relationship : 0, memory != null && memory.visits > 0);
        previousVisit = memory != null ? memory.Copy() : null;
    }

    public void SetupWalkIn(CustomerArchetype a, string name)
    {
        archetype = a;
        profile = null;
        // 8 Nov 2026 (Round 6 fix C3; the production audit: "Malcom" on the ticket, the name plate and the Now line): a walk-in whose
        // name is a regular's alias is shown by the regular's own spelling ("Malcom" is "Malcolm": Regulars.OwnSpelling), wherever the
        // name is read from here. The spawner deals the names already spelled so; this holds it for anyone named another way.
        DisplayName = Regulars.OwnSpelling(name);
        ThemeColor = a != null ? a.moodColor : Color.white;
        Relationship = 0;
        HasMetBefore = false;
        previousVisit = null;
        isGraceCameraRequest = false;
        drinkVisit = false;
        feltAside = false;
        ResetVisitTalk();
        lastBeat = Beat.Intake;
        Expression = PortraitExpression.Neutral;
    }

    private void ResetVisitTalk()
    {
        topics = null;
        nightMentionHeard = false;
        closingNote = "";
    }

    // A ticket names it "Pocket Watch"; a sentence says "my pocket watch" (the dialogue pass: what
    // DeviceDefinition.displayName's tooltip always asked for).
    public void SetDevice(string device)
    {
        if (!string.IsNullOrEmpty(device)) deviceName = SpokenName(device);
    }

    /// <summary>A device's name as a sentence says it: "Pocket Watch" is "pocket watch"; a word in capitals ("TV") keeps them.</summary>
    public static string SpokenName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return name;
        string[] words = name.Trim().Split(' ');
        for (int i = 0; i < words.Length; i++)
        {
            string word = words[i];
            if (word.Length < 2 || !char.IsUpper(word[0])) continue;
            string rest = word.Substring(1);
            if (rest == rest.ToLowerInvariant()) words[i] = char.ToLowerInvariant(word[0]) + rest;
        }
        return string.Join(" ", words);
    }

    /// <summary>
    /// What's actually wrong with it, for the {fault} token: the fault's spoken form (FaultSpeech), a lower-case clause that
    /// follows "my {device}:" ("My phone: the screen's cracked."). A label the table doesn't know is said in lower case, as before.
    /// </summary>
    public void SetFault(string fault)
    {
        if (!string.IsNullOrEmpty(fault)) faultName = FaultSpeech.Spoken(fault);
    }

    public void SetStoryRequest(Job job)
    {
        isGraceCameraRequest = profile != null && job != null && job.kind == JobKind.Repair
            && GraceCameraEpisode.Matches(profile.PersistentId, job.storyEpisodeId);
        // R2 (Days 1-3, 14 Oct): her camera comes in twice under one episode id; the job's fault type says which visit.
        graceVisit = isGraceCameraRequest ? GraceCameraEpisode.VisitFor(job.faultType == FaultType.Cleaning) : GraceCameraVisit.None;
        drinkVisit = job != null && job.kind == JobKind.Drink;
        if (drinkVisit)
        {
            string ordered = job.drink != null ? job.drink.drinkName : job.deviceName;
            drinkName = string.IsNullOrWhiteSpace(ordered) ? "drink" : ordered.Trim().ToLowerInvariant();
        }
        topics = null;   // the camera visit's topics depend on the request
    }

    /// <summary>
    /// The drink a repair visit asks for while waiting (CustomerBrain.OrderLine): what {a drink} and {drink} say from then on,
    /// lower case ("a hot chocolate", "an espresso"). A visit for a drink keeps the drink it came in for (SetStoryRequest).
    /// </summary>
    public void SetWishedDrink(string name)
    {
        if (drinkVisit || string.IsNullOrWhiteSpace(name)) return;
        drinkName = name.Trim().ToLowerInvariant();
    }

    private bool HasGraceReturn => GraceCameraEpisode.HasPendingReturn(previousVisit,
        DayClock.Instance != null ? DayClock.Instance.Day : 0);

    /// <summary>
    /// Round 4 (7 Nov 2026; his D13 A, "Grace's cold next day after Caught... a cold greeting, no story, a smaller tip, one line
    /// that says why"; his N122, "She needs to be mad at me"): this regular caught Ace in their house last night (NightLedger.
    /// ColdFor), so today's visit is cold: their request opens with the line that says why (NightThings.Cold), taking it gets a
    /// word ("Fine."), their news and their stories wait for a warmer visit, nothing to ask them about, and the tip is smaller.
    /// </summary>
    public bool ColdToday
    {
        get
        {
            if (profile == null) return false;
            NightLedger night = SaveManager.Instance != null ? SaveManager.Instance.Night : null;
            return night != null && night.ColdFor(profile.PersistentId, DayClock.Instance != null ? DayClock.Instance.Day : 0);
        }
    }

    // Where they saw Ace (NightThings.Cold's rooms), for the line that says why.
    private string ColdWhere => SaveManager.Instance != null ? SaveManager.Instance.Night.ColdWhere : "";

    // Called only after the player accepts the return visit. Opening/reopening
    // dialogue is read-only and cannot silently award the shop a keepsake.
    // Since the dialogue pass the photo's news is said here, once her order is taken, in place of her
    // usual thanks; what happened (the print left for the shop) is a line on screen once the conversation
    // closes (TakeClosingNote), never a narrator in the speech panel.
    public string AcceptReturnMemento(string acceptedLine)
    {
        // Round 4 (D13 A): no story on a cold day; the photo's news waits for her next visit (it isn't acknowledged).
        if (ColdToday) return acceptedLine;
        // Days 1-3 (14 Oct): the photo's news never comes with the camera in her hands. A save whose camera attempt is from
        // before the split (Day 1's four tasks) meets Day 2's shutter visit: the news waits for her next visit (Day 3).
        if (isGraceCameraRequest) return acceptedLine;
        if (!HasGraceReturn || SaveManager.Instance == null
            || !SaveManager.Instance.AcknowledgeGraceReturn(profile, out GracePhotoOutcome outcome))
            return acceptedLine;
        previousVisit = SaveManager.Instance.MemoryFor(profile);
        NotebookHooks.GraceReturned(DisplayName, outcome);
        Feel(outcome == GracePhotoOutcome.Missed ? PortraitExpression.Worried : PortraitExpression.Happy);
        closingNote = GraceCameraEpisode.HandoffLine(outcome);
        string news = GraceCameraEpisode.ReturnNews(outcome);
        return string.IsNullOrWhiteSpace(news) ? acceptedLine : news;
    }

    /// <summary>A short line for the screen once the conversation closes (Grace's print), taken once; or "".</summary>
    public string TakeClosingNote()
    {
        string note = closingNote ?? "";
        closingNote = "";
        return note;
    }

    // ---------- things Ace can ask about (the dialogue pass) ----------

    /// <summary>
    /// What Ace can ask about on this visit, in the reply list's order (at most two): the regular's night
    /// thing on Grace's camera visit (the Night 1 slice), then their profile's topics. Walk-ins have none.
    /// </summary>
    public IReadOnlyList<TopicChoice> Topics()
    {
        if (topics != null) return topics;
        topics = new List<TopicChoice>();
        if (profile == null) return topics;
        if (ColdToday) return topics;   // Round 4 (D13 A): a cold visit has nothing to chat about
        NightThing thing = MentionableThing();
        if (thing != null && !string.IsNullOrWhiteSpace(thing.topic) && !string.IsNullOrWhiteSpace(thing.mention))
            topics.Add(new TopicChoice(thing.id, thing.topic, thing.mention, thing));
        foreach (ConversationTopic topic in profile.topics ?? System.Array.Empty<ConversationTopic>())
        {
            if (topics.Count >= MaxTopics) break;
            if (topic == null || string.IsNullOrWhiteSpace(topic.ask) || string.IsNullOrWhiteSpace(topic.answer)) continue;
            if (topic.visits == TopicVisits.FirstMeeting && HasMetBefore) continue;
            if (topic.visits == TopicVisits.Returning && !HasMetBefore) continue;
            topics.Add(new TopicChoice(topic.id, topic.ask, topic.answer, null));
        }
        return topics;
    }

    /// <summary>Ace asks about <paramref name="topic"/>: their answer, one line per beat. The notebook learns it once.</summary>
    public string Ask(TopicChoice topic)
    {
        if (topic == null) return "";
        topic.Asked = true;
        if (topic.Thing != null)
        {
            nightMentionHeard = true;
            if (NotebookHooks.HeardMention(DisplayName, topic.Thing)) topic.Taught = true;
        }
        // Being asked about themselves: they take it well, whatever their patience (the panel keeps it).
        Feel(PortraitExpression.Happy);
        return Format(topic.Answer);
    }

    /// <summary>
    /// A thing they meant to mention and Ace never asked about (the Night 1 slice: Grace's gnome), to say
    /// while they wait in a story's place; false once it's been said, asked about, or is already known.
    /// </summary>
    public bool PeekWaitingMention(out string line)
    {
        line = "";
        if (nightMentionHeard || ColdToday) return false;
        NightThing thing = MentionableThing();
        if (thing == null || string.IsNullOrWhiteSpace(thing.waitingMention)) return false;
        Notebook notebook = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
        if (notebook != null && notebook.Knows(thing.id)) return false;
        line = Format(thing.waitingMention);
        return true;
    }

    /// <summary>They've said it (PeekWaitingMention): Ace notes it down, and they won't say it again this visit.</summary>
    public void MarkWaitingMentionSaid()
    {
        NightThing thing = MentionableThing();
        nightMentionHeard = true;
        if (thing != null) NotebookHooks.HeardMention(DisplayName, thing);
    }

    // Their night thing while it's still theirs to mention: only on Grace's camera visit (the Night 1
    // slice), and never once it's on Ace's shelf.
    private NightThing MentionableThing()
    {
        if (!isGraceCameraRequest || profile == null) return null;
        NightThing thing = NightThings.OwnedBy(profile.PersistentId);
        if (thing == null) return null;
        NightLedger night = SaveManager.Instance != null ? SaveManager.Instance.Night : null;
        return night != null && night.HasTrophy(thing.id) ? null : thing;
    }

    /// <summary>
    /// The face for a line said outside the usual beats (the morning after a night: MorningFace). The
    /// conversation panel keeps it, even at low patience, until their next line (Say).
    /// </summary>
    public void Feel(PortraitExpression expression)
    {
        Expression = expression;
        feltAside = true;
    }

    public float PatienceMultiplier
    {
        get
        {
            float identityMultiplier =
                profile != null ? profile.patienceMultiplier :
                archetype != null ? archetype.patienceMultiplier : 1f;

            return identityMultiplier * RelationshipPatienceMultiplier;
        }
    }

    public float TipMultiplier
    {
        get
        {
            float identityMultiplier =
                profile != null ? profile.tipMultiplier :
                archetype != null ? archetype.tipMultiplier : 1f;

            // Round 4 (D13 A): a smaller tip the day after they caught Ace.
            return identityMultiplier * RelationshipTipMultiplier * (ColdToday ? NightThings.Cold.Tip : 1f);
        }
    }

    // Mechanical trust stays modest; authored requests and story access are
    // the larger Loyal reward. Walk-ins never receive relationship modifiers.
    private float RelationshipPatienceMultiplier =>
        !IsRegular           ? 1f :
        Relationship <= -2   ? 0.90f :
        Relationship >= 5    ? 1.10f :
        Relationship >= 2    ? 1.05f :
                               1f;

    private float RelationshipTipMultiplier =>
        !IsRegular           ? 1f :
        Relationship <= -2   ? 0.75f :
        Relationship >= 5    ? 1.25f :
        Relationship >= 2    ? 1.15f :
                               1f;

    public WaitingSpot.SpotKind PreferredWaitKind =>
        profile != null ? profile.preferredWaitKind :
        archetype != null ? archetype.preferredWaitKind : WaitingSpot.SpotKind.Loiter;

    // How likely this person is to want a coffee WHILE waiting on a repair.
    // Zero when we know nothing about them, so an unconfigured archetype can't
    // silently flood the machine with orders.
    public float DrinkWishChance =>
        profile != null ? profile.drinkWishChance :
        archetype != null ? archetype.drinkWishChance : 0f;

    // 14 Nov 2026 (the cart's morning): a line the day itself gives this person for a beat (the Officer's own talk of a window
    // and a room; Nina's first line is the storyboard's). Said in place of the pool's, with the beat's own face.
    private readonly System.Collections.Generic.Dictionary<Beat, string> saidInstead = new System.Collections.Generic.Dictionary<Beat, string>();

    /// <summary>This person says <paramref name="line"/> at <paramref name="beat"/>, whatever their pool holds (null or empty: the pool's again).</summary>
    public void SayInstead(Beat beat, string line)
    {
        if (string.IsNullOrWhiteSpace(line)) saidInstead.Remove(beat);
        else saidInstead[beat] = line;
    }

    public string Say(Beat beat)
    {
        lastBeat = beat;
        feltAside = false;
        Expression = beat switch
        {
            Beat.Accepted or Beat.Completed => PortraitExpression.Happy,
            Beat.Declined => PortraitExpression.Worried,
            Beat.StormedOut => PortraitExpression.Impatient,
            Beat.Reassured => PortraitExpression.Surprised,
            _ => PortraitExpression.Neutral
        };

        if (saidInstead.TryGetValue(beat, out string own)) return own;

        // Round 4 (D13 A): the day after she caught Ace, the line that says why and what she came in for, nothing more; taking it
        // gets a word. Her face says the rest (the annoyed portrait).
        if (ColdToday && (beat == Beat.Intake || beat == Beat.Accepted))
        {
            Expression = PortraitExpression.Impatient;
            feltAside = true;
            if (beat == Beat.Accepted) return NightThings.Cold.Accepted;
            string request = isGraceCameraRequest && graceVisit == GraceCameraVisit.Shutter ? NightThings.Cold.ShutterRequest
                : drinkVisit ? NightThings.Cold.DrinkRequest : NightThings.Cold.RepairRequest;
            return Format(NightThings.Cold.Intake(ColdWhere, request));
        }

        // Her return visit asks for what she came in for first; the photo's news waits until Ace has
        // taken it (AcceptReturnMemento), so the request is short and one clear thing.
        // Days 1-3 (R2): her camera visit's own words, per visit: Day 1 the clean, Day 2 the shutter (which reads her memory
        // of Day 1: previousVisit is her record from before this visit).
        if (beat == Beat.Intake && isGraceCameraRequest)
            return WithFocusCallback(GraceCameraEpisode.IntakeFor(graceVisit, previousVisit), beat);
        // Her thanks when Ace takes the camera: Day 1's is the reveal; Day 2's, who takes the pictures tonight.
        if (beat == Beat.Accepted && isGraceCameraRequest)
            return GraceCameraEpisode.AcceptedFor(graceVisit);

        if (beat == Beat.Intake && profile != null && previousVisit != null)
        {
            CustomerReturnOutcome outcome = ReturnOutcome;
            if (outcome != CustomerReturnOutcome.FirstVisit && !CustomerReturnPolicy.AllowsWarmDialogue(outcome))
                Expression = PortraitExpression.Worried;
            // The memory callbacks bring a device in ("Today's patient is my {device}: {fault}"): a visit
            // for a drink skips them and orders it (below). Either way one line is picked.
            if (!drinkVisit)
            {
                string callback = PickValid(profile.returnMemoryLines?.For(outcome));
                if (!string.IsNullOrEmpty(callback)) return WithFocusCallback(Format(callback), beat);
            }
        }

        // Round 6: a walk-in on the regulars' list storms out in their card's words for a long wait, when the card has them.
        if (beat == Beat.StormedOut)
        {
            string waited = CardLine(card => card.longWait);
            if (waited.Length > 0) return Format(waited);
        }

        DialogueSet set = ResolveSet();
        if (set == null) return WithFocusCallback("", beat);

        string[] pool = beat switch
        {
            Beat.Intake     => drinkVisit ? DrinkOrder(set) : set.intake,
            Beat.Accepted   => set.accepted,
            Beat.Completed  => set.completed,
            Beat.Declined   => set.declined,
            Beat.Reassured  => set.reassured,
            Beat.StormedOut => set.stormedOut,
            Beat.OrderedDrink => set.orderedDrink,
            _ => null
        };

        // {device} and {fault} let one written line work across the whole
        // roster. Five personalities x seven beats is 35 lines that cover every
        // device-and-fault combination, instead of 35 per combination.
        //
        // {fault} matters more than it looks: it's how the player learns what
        // they're being asked to take on before they press E. A decline can't
        // be a real decision if every job is described identically. It's said,
        // not read off the ticket (SetFault, FaultSpeech).
        return WithFocusCallback(Format(PickValid(pool)), beat);
    }

    private string WithFocusCallback(string line, Beat beat)
    {
        // Preserve the honest grade/outcome callback; quiet is not forgiveness
        // for a failed repair, nor a replacement for the current intake request.
        if (beat != Beat.Intake || profile == null || !profile.storyteller
            || !RemembersFocusBoundary || string.IsNullOrWhiteSpace(profile.focusReturnLine)) return line;
        // Its own line on screen (never a paragraph glued on), and BEFORE theirs (7 Nov 2026, Round 5; his D8 A: "the focus-return
        // line separated from the order"). It came after the order, so it was the last line up when Ace's replies came: Grace on
        // Day 3 ended her latte order with "I was going to... Later. You need quiet. Is now a good time?" and the replies were
        // "Coming right up." / "Sorry, not today." (F1742): the question on screen didn't fit the answers. Now she says it first,
        // on its own, and the line the replies answer is always the order.
        return string.IsNullOrWhiteSpace(line) ? Format(profile.focusReturnLine)
            : Format(profile.focusReturnLine) + "\n" + line;
    }

    public string SayRepairCompleted(JobGrade grade)
    {
        string fallback = Say(Beat.Completed);
        if (grade == JobGrade.Passable) Expression = PortraitExpression.Worried;
        else if (grade == JobGrade.Rejected) Expression = PortraitExpression.Impatient;

        if (profile == null)
        {
            // Round 6: a walk-in on the regulars' list takes it back in their card's words, well or badly, when the card has them.
            bool badly = grade == JobGrade.Passable || grade == JobGrade.Rejected;
            string card = CardLine(c => badly ? c.repairBadly : c.repairWell);
            return card.Length > 0 ? Format(card) : fallback;
        }
        if (isGraceCameraRequest) return GraceCameraEpisode.CompletionFor(graceVisit, grade);
        if (grade == JobGrade.Passable)
            return Format(PickValid(profile.passableRepairLines, "It works, but it could use more care. I'll take it as it is."));
        if (grade == JobGrade.Rejected)
            return Format(PickValid(profile.rejectedRepairLines, "This still needs work. I'll take it back for now."));
        return fallback;
    }

    public string SayDrinkCompleted()
    {
        string fallback = Say(Beat.Completed);
        if (profile != null) return Format(PickValid(profile.drinkCompletedLines, "Thank you for the drink."));
        // Round 6: a walk-in on the regulars' list thanks Ace for the right drink in their card's words, when the card has them.
        string card = CardLine(c => c.rightDrink);
        return card.Length > 0 ? Format(card) : fallback;
    }

    // Two readers ask two different questions of the same face.
    //
    // The TICKET RAIL asks "how is this person doing right now?" It is read
    // for the whole wait, so once patience is low the face turns impatient
    // whatever they last said - including after you took their job or they
    // ordered a drink. That is the warning the rail exists to give.
    public PortraitExpression ExpressionAt(float patienceFraction) =>
        (lastBeat == Beat.Intake || lastBeat == Beat.Accepted || lastBeat == Beat.OrderedDrink)
        && patienceFraction <= 0.25f ? PortraitExpression.Impatient : Expression;

    public Sprite PortraitAt(float patienceFraction) =>
        profile != null ? profile.PortraitFor(ExpressionAt(patienceFraction)) : null;

    // The CONVERSATION PANEL asks "how did they take what was just said?" It
    // is read the moment a line lands, so the response's face wins: someone
    // who has just said "thanks, I'll wait" is not shown scowling at you,
    // however low their patience. Only the intake line - spoken before you
    // have done anything - lets low patience show through.
    // A face set outside the beats (Feel: the morning after a night) is how they took what was just
    // said too, so it wins the same way.
    public PortraitExpression PanelExpressionAt(float patienceFraction) =>
        !feltAside && lastBeat == Beat.Intake && patienceFraction <= 0.25f ? PortraitExpression.Impatient : Expression;

    public Sprite PanelPortraitAt(float patienceFraction) =>
        profile != null ? profile.PortraitFor(PanelExpressionAt(patienceFraction)) : null;

    // {a drink} and {drink}: what they came in to order, lower case ("a latte", "an espresso").
    // 7 Nov 2026: and the hour's greeting (Greeting, below).
    private string Format(string line) => Greeting((line ?? "")
        .Replace("{a drink}", WithArticle(drinkName)).Replace("{drink}", drinkName)
        .Replace("{device}", deviceName).Replace("{fault}", faultName), HourNow());

    // THE TIME OF DAY'S GREETING (7 Nov 2026, Round 5; his D8 A: "the time-of-day greeting fixed"). Priya said "Morning!" at 6:23
    // PM on 1 Nov (Observer B): the Cheerful walk-ins' lines open "Morning! My {device}...", in the scene (CustomerSpawner's
    // archetypes), and the officer's "Morning, Ace." could come at any hour. So a line that opens with a morning greeting says
    // the hour's own: "Morning" before noon, "Afternoon" until five, "Evening" after (the café is open until eight), its
    // punctuation and the rest of the line kept. {greeting} in a line (for his sister's) is replaced the same way. Without a
    // clock (a lab's bare check) the words are left as written. PLACEHOLDER COPY stays his sister's to rewrite.
    static readonly System.Text.RegularExpressions.Regex MorningOpening = new System.Text.RegularExpressions.Regex(
        @"^(\s*)(Good morning|Morning)\b", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>The greeting for <paramref name="hour"/> (24 h): "Morning" before 12, "Afternoon" before 17, "Evening" after.</summary>
    public static string GreetingFor(float hour) => hour < 12f ? "Morning" : hour < 17f ? "Afternoon" : "Evening";

    /// <summary><paramref name="line"/> with a morning greeting at its start (and any {greeting}) said for <paramref name="hour"/>;
    /// a negative hour leaves it as written (public for the checks).</summary>
    public static string Greeting(string line, float hour)
    {
        if (string.IsNullOrEmpty(line) || hour < 0f) return line;
        string word = GreetingFor(hour);
        if (line.IndexOf("{greeting}", System.StringComparison.Ordinal) >= 0) line = line.Replace("{greeting}", word);
        if (word == "Morning") return line;
        return MorningOpening.Replace(line, m => m.Groups[1].Value + (m.Groups[2].Value == "Good morning" ? "Good " + word.ToLowerInvariant() : word), 1);
    }

    private static float HourNow() => DayClock.Instance != null ? DayClock.Instance.CurrentHour : -1f;

    private static string WithArticle(string noun) =>
        string.IsNullOrEmpty(noun) ? "a drink" : ("aeiou".IndexOf(char.ToLowerInvariant(noun[0])) >= 0 ? "an " : "a ") + noun;

    // A visit for a drink opens by ordering it. A regular orders in their own words (their lines' drink
    // order: Grace's "A latte, please. No sugar."). A walk-in orders with their personality's drinkOrder
    // lines (the dialogue pass); a personality without any uses these.
    // PLACEHOLDER COPY: Mansoor rewrites it.
    private static readonly string[] DrinkOrderLines =
    {
        "Could I get {a drink}, please?",
        "Just {a drink} today, please.",
    };

    /// <summary>The shared placeholder drink orders (for the Dialogue rules check).</summary>
    public static IReadOnlyList<string> PlaceholderDrinkOrders => DrinkOrderLines;

    private string[] DrinkOrder(DialogueSet set)
    {
        // Round 6 (8 Nov 2026): a walk-in whose name is a regular's card orders in the card's greeting for this visit (below).
        string greeting = CardGreeting();
        if (greeting.Length > 0) return new[] { greeting };
        return profile != null && HasAnyLine(set.orderedDrink) ? set.orderedDrink
            : profile == null && HasAnyLine(set.drinkOrder) ? set.drinkOrder
            : DrinkOrderLines;
    }

    // ---------- the cards (Round 6, 8 Nov 2026; his call 6: "a card per person") ----------
    //
    // A walk-in whose name is a regular's card (Regulars: Malcolm, Nina, until Round 4 gives them profiles of their own) says the
    // card's line at a moment the game already has, where the card has one: their greeting by how many times they've been in (as
    // their drink order: a profiled regular's lives in their asset's lines / returnLines / warmLines, which ResolveSet already picks
    // by HasMetBefore and Relationship), the right drink handed over (SayDrinkCompleted), a repair handed back well or badly
    // (SayRepairCompleted), a long wait (the storm-out). Nothing new is counted: a name-only regular's visits aren't recorded (only a
    // profile's are: SaveManager.RecordRegularVisit), so until Round 4 they greet as on a first visit. PLACEHOLDER COPY.

    private Regulars.Regular Card => profile == null ? Regulars.ByName(DisplayName) : null;

    private string CardGreeting()
    {
        Regulars.Regular card = Card;
        if (card == null) return "";
        RegularMemoryData memory = SaveManager.Instance != null ? SaveManager.Instance.MemoryForId(card.id) : null;
        return card.GreetingFor(memory != null ? memory.visits : 0) ?? "";
    }

    private string CardLine(System.Func<Regulars.Regular, string> pick)
    {
        Regulars.Regular card = Card;
        string line = card != null ? pick(card) : null;
        return string.IsNullOrWhiteSpace(line) ? "" : line;
    }

    private static bool HasAnyLine(string[] pool)
    {
        if (pool == null) return false;
        foreach (string line in pool)
            if (!string.IsNullOrWhiteSpace(line)) return true;
        return false;
    }

    private static string PickValid(string[] pool, string fallback = "")
    {
        if (pool == null || pool.Length == 0) return fallback;
        int first = Random.Range(0, pool.Length);
        for (int i = 0; i < pool.Length; i++)
        {
            string line = pool[(first + i) % pool.Length];
            if (!string.IsNullOrWhiteSpace(line)) return line;
        }
        return fallback;
    }

    private DialogueSet ResolveSet()
    {
        if (profile != null)
        {
            bool warmAvailable = HasLines(profile.warmLines);
            bool latestVisitSupportsTrust = previousVisit == null || CustomerReturnPolicy.AllowsWarmDialogue(ReturnOutcome);
            if (HasMetBefore && Relationship >= 2 && latestVisitSupportsTrust && warmAvailable) return profile.warmLines;

            bool returnAvailable = HasLines(profile.returnLines);
            if (HasMetBefore && returnAvailable) return profile.returnLines;

            return profile.lines;
        }
        return archetype != null ? archetype.lines : null;
    }

    private static bool HasLines(DialogueSet set)
    {
        return set != null && set.intake != null && set.intake.Length > 0;
    }
}
