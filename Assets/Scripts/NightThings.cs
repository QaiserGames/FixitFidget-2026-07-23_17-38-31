using System.Collections.Generic;

// ---------------------------------------------------------------------------
// THINGS ACE CAN TAKE AT NIGHT, AND WHAT THEIR OWNERS SAY ABOUT IT (the Night 1 slice)
//
// The loop (claude/ace-after-dark.md): by day someone mentions a thing of theirs; at night Ace can
// take it (NightTrophy) and it goes on Ace's shelf (TrophyShelf); the next morning its owner comes
// in and tells Ace about it, and Ace has to keep a straight face (MorningFace, StraightFaceMeter).
//
// Since the dialogue pass (claude/dialogue-skyrim-proposal.md) the mention is something Ace asks about:
// a line in the conversation's reply list (topic), answered with the mention. If Ace never asks, the
// owner mentions it while they wait (waitingMention). A "\n" in a line starts the next line on screen.
//
// Night 1 has one thing: Grace's garden gnome, by her front step at 12 West Street (her HomeDoor). Night 2 (6 Oct 2026,
// session 3): a sleeve of her reunion cups, on top of their box on her kitchen worktop (the man at the bins' second
// favour: LodgerStory). Ace takes it from inside her house, never through a wall (NightTrophy.needsSight). Nobody
// mentions the cups by day: Ace first hears of them from him (his ask puts them in the notebook).
//
// EVERY WORD HERE IS A PLACEHOLDER. Grace's canon is Mansoor's: the gnome's name, what she says about
// it on Day 1 (when Ace asks about her plans, at the counter over her camera), her complaint the morning
// after, her two reactions and the notebook's shorthand of them are drafts to rewrite. Change the words here; keep the ids
// (saves hold them). The meter's numbers are the thing's difficulty: a stolen gnome is easy. The notes and the notebook's
// lines keep to the word budget (WordBudget: 12 words; the Night rules check fails on more).
//
// Playtest 7 (19 Oct 2026; "What's saffron how?"): her house is named the one way the night names it everywhere, "12 West
// Street, the yellow house with the porch light" (LodgerStory.GraceHouseName; the street as a token in the notebook's
// lines, so a renamed street renames it there too). Never "the saffron house on the corner": a colour word a first-time
// reader must decode, that doesn't read at night, and West Street had two saffron houses.
//
// No Unity types: the Night 1 rules (Fixit Fidget > Checks, and Tests/NightRules) compile this file.
// ---------------------------------------------------------------------------
public sealed class NightThing
{
    /// <summary>Saved in trophies and deeds: never change it once saves exist.</summary>
    public string id = "";
    /// <summary>Whose it is: a regular's profile id.</summary>
    public string owner = "";
    /// <summary>What Ace calls it once the owner has mentioned it (the prompt: "Take Barnaby").</summary>
    public string name = "";
    /// <summary>What Ace calls it before hearing about it ("the garden gnome").</summary>
    public string unknownName = "";

    /// <summary>What Ace asks, in the reply list, that gets the owner talking about it by day. Under 30 characters.</summary>
    public string topic = "";
    /// <summary>What the owner says about it by day: their answer to the topic.</summary>
    public string mention = "";
    /// <summary>The same, said while they wait if Ace never asked (one short line, a bubble).</summary>
    public string waitingMention = "";
    /// <summary>The morning after: the owner tells Ace about it, and then the meter runs.</summary>
    public string complaint = "";
    /// <summary>The owner's reaction when Ace keeps a straight face.</summary>
    public string held = "";
    /// <summary>The owner's reaction when Ace cracks.</summary>
    public string cracked = "";
    /// <summary>A one-line note after Ace takes it (the HUD, at night).</summary>
    public string takenNote = "";
    /// <summary>The same, when Ace hasn't heard of it (whose it is waits for the morning).</summary>
    public string takenNoteUnknown = "";

    /// <summary>The notebook's shorthand of the mention (told).</summary>
    public string notebookMention = "";
    /// <summary>
    /// The notebook's shorthand of the complaint (told), when Ace first hears of it the morning after:
    /// only what the owner says then, since Ace never heard the mention.
    /// </summary>
    public string notebookComplaint = "";
    /// <summary>Ace's own note after taking it (a secret, found at night).</summary>
    public string notebookTaken = "";
    /// <summary>The same when Ace took it for the man at the bins (his errand: LodgerStory), not for the shelf.</summary>
    public string notebookTakenFor = "";
    /// <summary>After a crack: what the owner said (told).</summary>
    public string notebookCracked = "";

    // The meter (StraightFaceMeter).
    public float sweepSeconds = 1.1f;
    public float green = .22f;
    public float near = .03f;
    public float patience = 6f;
}

public static class NightThings
{
    public const string GraceGnome = "grace.gnome";
    public const string GraceCups = "grace.cups";

    // PLACEHOLDER COPY (see the header): Mansoor rewrites it.
    public static readonly NightThing GnomeOfGrace = new NightThing
    {
        id = GraceGnome,
        owner = GraceCameraEpisode.ProfileId,
        name = "Barnaby",
        unknownName = "the garden gnome",
        topic = "Big plans tonight?",
        // 2 Nov 2026 (Round 2, his answer a6: "Give her a reason: she asks Ace to keep an eye on Barnaby while she's at the reunion
        // (for your sister to write)"). His N012 (02:33), on "Twenty years on my front step at 12 West Street...": "there's no need
        // for her to tell me this, so it doesn't make sense." Now she has a reason to say where he is: she asks Ace to keep an
        // eye on him while she's out at the reunion (tomorrow evening: GraceCameraEpisode, "The reunion's tomorrow", said in her
        // request just before), and her second line is where he'll be: a clue in the scene, not a dump. Ace takes Barnaby that
        // very night. No "out till late": she's home in her armchair by 11 PM on Night 2 (GraceNight.Usual), and "out till late"
        // is her Thursdays, when the house is dark (GraceNight's header). Her second line names her house the night's one way
        // (LodgerStory.GraceHouseName: "12 West Street, the yellow house with the porch light"); Night 1's Now line and the
        // notebook say it again. Spoken lines don't pass through StreetNames (CustomerIdentity.Format), so the street is written
        // out: a renamed street means rewriting it. PLACEHOLDER COPY, for his sister to rewrite (90 characters a line at most;
        // 80 and 73 now).
        mention = "Polishing Barnaby, my garden gnome. Keep an eye on him while I'm at the reunion?\n"
            + "He's on my step at 12 West Street, the yellow house with the porch light.",
        // The same ask while she waits, if Ace never asks about her plans (one line, a bubble). PLACEHOLDER COPY.
        waitingMention = "I'm out at the reunion tomorrow. Keep an eye on Barnaby, my gnome?",
        complaint = "Somebody took Barnaby off my front step last night.\n"
            + "Twenty years he stood there. Who steals a garden gnome, Ace?",
        held = "Thank you for not laughing, dear. The postman laughed.",
        cracked = "Ace. Are you smiling?\n...Hm. I'll be keeping an eye on my front step.",
        takenNote = "Barnaby is coming home with Ace. He'll go on the shelf.",
        takenNoteUnknown = "The garden gnome's coming home with Ace. On the shelf.",
        // 12 words as it reads (the notebook's budget). 2 Nov 2026 (a6): what she told Ace now includes her ask, so the notebook
        // keeps it; by the morning its next line is his own, "Took Barnaby from her front step, for the man at the bins."
        notebookMention = "Barnaby, her gnome: her step, 12 " + StreetNames.Token(LodgerStory.GraceStreet) + ". Watch him, she asked.",
        notebookComplaint = "Had a garden gnome, Barnaby, on her front step. Twenty years.",
        notebookTaken = "Took Barnaby from her front step. He's on the shelf now.",
        notebookTakenFor = "Took Barnaby from her front step, for the man at the bins.",
        notebookCracked = "Asked if you were smiling about Barnaby. Watching her front step now.",
        sweepSeconds = 1.1f,
        green = .22f,
        near = .03f,
        patience = 6f,
    };

    // PLACEHOLDER COPY (see the header): Mansoor rewrites it. Harder to keep a straight face about than the gnome (the
    // break-ins spec, section 10: the deed is worse). Playtest 4 (10 Oct 2026; the veteran: "the nerve test is one lenient
    // press"): by the cups' morning Ace always has Nerve (the gnome's lesson comes first), and with it the old meter (0.95 s,
    // green 0.19, near 0.025) held 99.9% of presses made the instant the needle reached the green. Now (0.90 s, green 0.145,
    // near 0.016; with Nerve a band of 0.26 of the bar, 231 ms a pass): a press at any old moment holds about 1 in 4, a hasty
    // one (on the needle's first arrival, after a reaction) about 7 in 10, one timed after watching a sweep about 24 in 25.
    // About as hard as the officer's word; the gnome's (Day 2, the first time) stays as it was.
    public static readonly NightThing CupsOfGrace = new NightThing
    {
        id = GraceCups,
        owner = GraceCameraEpisode.ProfileId,
        name = "the reunion cups",
        unknownName = "a sleeve of cups",
        topic = "",
        mention = "",
        waitingMention = "",
        complaint = "Somebody's been at my reunion cups. A whole sleeve, gone.\n"
            + "Who breaks into a house for paper cups, Ace?",
        held = "You're right, it's silly. Still. Twelve cups.",
        cracked = "Ace. Are you laughing at me?\nI'll be counting my cups from now on.",
        takenNote = "A sleeve of Grace's cups is coming home with Ace.",
        takenNoteUnknown = "A sleeve of cups is coming home with Ace.",
        notebookMention = "Reunion cups in her kitchen: a box on the worktop. His word.",
        notebookComplaint = "Someone took a sleeve of her reunion cups.",
        notebookTaken = "Took a sleeve of her reunion cups. It's on the shelf.",
        notebookTakenFor = "Took a sleeve of her cups for the man at the bins.",
        notebookCracked = "Smiled when she told me about her cups. She's counting them now.",
        sweepSeconds = .9f,
        green = .145f,
        near = .016f,
        patience = 5.5f,
    };

    static readonly NightThing[] all = { GnomeOfGrace, CupsOfGrace };

    public static IReadOnlyList<NightThing> All => all;

    /// <summary>The thing with this id, or null.</summary>
    public static NightThing Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (NightThing thing in all)
            if (thing.id == id) return thing;
        return null;
    }

    /// <summary>The first thing <paramref name="owner"/> owns, or null (Grace: her gnome, the thing she talks about by day).</summary>
    public static NightThing OwnedBy(string owner)
    {
        if (string.IsNullOrEmpty(owner)) return null;
        foreach (NightThing thing in all)
            if (thing.owner == owner) return thing;
        return null;
    }

    // ---------- the notebook (claude/night-notebook-spec.md): the same shape as NotebookEntries ----------

    /// <summary>The owner told Ace about it. The fact's id is the thing's id.</summary>
    public static NotebookFactData Mentioned(NightThing thing, string ownerName) =>
        Fact(thing, thing?.id, ownerName, Notebook.Kinds.Possession, thing?.notebookMention, Notebook.Sources.Told);

    /// <summary>
    /// The owner told Ace about it only the morning after, in their complaint (Ace took it without having
    /// heard of it). The same fact as the mention (its id is the thing's id), in the complaint's words.
    /// </summary>
    public static NotebookFactData Complained(NightThing thing, string ownerName) =>
        Fact(thing, thing?.id, ownerName, Notebook.Kinds.Possession, thing?.notebookComplaint, Notebook.Sources.Told);

    /// <summary>Ace took it at night: Ace's own secret (<paramref name="forHim"/>: for the man at the bins, not the shelf).</summary>
    public static NotebookFactData Taken(NightThing thing, string ownerName, bool forHim = false) =>
        Fact(thing, thing != null ? thing.id + ".taken" : null, ownerName, Notebook.Kinds.Secret,
            forHim && !string.IsNullOrWhiteSpace(thing?.notebookTakenFor) ? thing.notebookTakenFor : thing?.notebookTaken, Notebook.Sources.Found);

    /// <summary>Ace cracked when the owner told the story: they said they'd be watching.</summary>
    public static NotebookFactData Suspects(NightThing thing, string ownerName) =>
        Fact(thing, thing != null ? thing.id + ".suspects" : null, ownerName, Notebook.Kinds.Claim, thing?.notebookCracked, Notebook.Sources.Told);

    static NotebookFactData Fact(NightThing thing, string id, string ownerName, string kind, string text, string source)
    {
        if (thing == null || string.IsNullOrEmpty(id) || string.IsNullOrWhiteSpace(text)) return null;
        return new NotebookFactData
        {
            id = id,
            who = thing.owner,
            name = string.IsNullOrWhiteSpace(ownerName) ? thing.owner : ownerName,
            kind = kind,
            text = text,
            source = source,
            sure = Notebook.Sureness.Sure
        };
    }
}
