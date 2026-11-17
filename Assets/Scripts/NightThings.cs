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
// favour: LodgerStory); since 7 Nov 2026 (Round 4, his n7 "The cups were right there") put away at night in her kitchen
// cupboard, top shelf, out of sight (GraceHouse), where her neighbour says they are (NotebookEntries' gossip). Ace takes it
// from inside her house, never through a wall (NightTrophy.needsSight). Grace doesn't mention the cups by day: Ace first hears
// of them from him (his ask puts them in the notebook).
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
    /// <summary>
    /// Whether <see cref="name"/> is plural ("the reunion cups"). 7 Nov 2026 (Builder N, Round 3: the shelf's Now line read "The
    /// reunion cups is on your shelf", and the notebook's task line copies it). The unknown name is one thing ("a sleeve of cups").
    /// </summary>
    public bool plural;

    /// <summary>"is" or "are" after the name Ace calls it by (<paramref name="said"/>: its name or its unknown name).</summary>
    public string Is(string said) => plural && said == name ? "are" : "is";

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

    // The meter (StraightFaceMeter): the green without Nerve, and the yellow either side of it (Nerve widens the green only:
    // LodgerStory.Green).
    public float sweepSeconds = 1.1f;
    public float green = .05f;
    public float near = .02f;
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
        // Round 4 (7 Nov 2026; his Day 2 note: "it's too easy. The fact I could do a straight face without looking is the easiest
        // thing ever... the green should be very, very small so that players can make mistakes"; the 1 Nov plan: "Set the base
        // small (about 8%), let Nerve take it to about 15%"). What holds is the green and the yellow either side of it: 9% of the
        // bar without Nerve (99 ms a pass at 1.1 s), 15.5% with it (the green 5% to 11.5%: NerveWidens; 170 ms a pass). Until 7
        // Nov 22% + 3% each side, 40.6% with Nerve (447 ms a pass): a press made without looking held two times in five, and
        // every press made the instant the needle reached the green held. Now a press without looking holds about one in six
        // with Nerve, a press reacting to the needle's arrival (about 0.22 s late) mostly misses, and one timed after watching a
        // sweep still holds about 19 in 20. Ace meets the gnome's morning with Nerve (its lesson is paid the night before).
        sweepSeconds = 1.1f,
        green = .05f,
        near = .02f,
        patience = 6f,
    };

    // PLACEHOLDER COPY (see the header): Mansoor rewrites it. Harder to keep a straight face about than the gnome (the
    // break-ins spec, section 10: the deed is worse). By the cups' morning Ace always has Nerve (the gnome's lesson comes
    // first). Playtest 4 (10 Oct 2026; the veteran: "the nerve test is one lenient press") made it 0.90 s, green 0.145, near
    // 0.016 (with Nerve 0.26 of the bar, 231 ms a pass). Round 4 (7 Nov 2026, with the gnome's: see its numbers): green 0.04,
    // near 0.015; with Nerve it holds in 0.122 of the bar, 110 ms a pass, two thirds of the gnome's window: a press without
    // looking holds about one in eight, a hasty one rarely, one timed after watching a sweep about 9 in 10. About as hard as
    // the officer's question the same morning (OfficerStory).
    public static readonly NightThing CupsOfGrace = new NightThing
    {
        id = GraceCups,
        owner = GraceCameraEpisode.ProfileId,
        name = "the reunion cups",
        unknownName = "a sleeve of cups",
        plural = true,
        topic = "",
        mention = "",
        waitingMention = "",
        complaint = "Somebody's been at my reunion cups. A whole sleeve, gone.\n"
            + "Who breaks into a house for paper cups, Ace?",
        held = "You're right, it's silly. Still. Twelve cups.",
        cracked = "Ace. Are you laughing at me?\nI'll be counting my cups from now on.",
        takenNote = "A sleeve of Grace's cups is coming home with Ace.",
        takenNoteUnknown = "A sleeve of cups is coming home with Ace.",
        // Round 4 (7 Nov 2026; his n9 pick a, "Clues from Grace, her neighbour and the man"): his word is when she sleeps, not
        // where the cups are ("Her kitchen. She's out cold by quarter to two.", lodger.night2.04, BarkSteps: "...by half past
        // one." with her new house's hours of 16 Nov, below); where in her
        // kitchen is her neighbour's to say (NotebookEntries' gossip), and the cups are no longer on the worktop (GraceHouse
        // puts them away at night: the kitchen cupboard, top shelf). Until 7 Nov: "Reunion cups in her kitchen: a box on the
        // worktop. His word." (a notebook that has it keeps it). 16 Nov 2026, her new house's hours: out cold by 1:30 (her lamp
        // off about 1:23: LodgerStory.AsleepBy, which the Night rules hold to her night); until then "Out cold by 1:45, he says."
        // (a notebook that has it keeps it, and its short form: NoteSubjects). 11 words (the notebook's budget is 12).
        notebookMention = "Reunion cups in her kitchen. Out cold by " + LodgerStory.AsleepBy + ", he says.",
        notebookComplaint = "Someone took a sleeve of her reunion cups.",
        notebookTaken = "Took a sleeve of her reunion cups. It's on the shelf.",
        notebookTakenFor = "Took a sleeve of her cups for the man at the bins.",
        notebookCracked = "Smiled when she told me about her cups. She's counting them now.",
        sweepSeconds = .9f,
        green = .04f,
        near = .015f,
        patience = 5.5f,
    };

    // NIGHT 3, THE CONES (16 Nov 2026; the lead's calls 3 and 6, claude/long-middle-beat-plan-2026-11-16.md: "Night 3, the cones").
    // The man's third favour (LodgerStory.Cones; the id is the favour's, "street.cones", which saves already hold as his favour):
    // one thing, two spare cones stacked by the road works at the south end of West Street (Fixit Fidget > Night > Night 3 1 puts
    // it there, night only, beside the works' own three, which stay standing). Taken, carried and given as the cups are. Nobody
    // owns them: no owner (""), so nobody comes in about them the morning after (MorningFace reads the owner's complaint, and
    // NightLedger.Unfaced never matches an empty owner), and the notebook files what Ace writes about them under the man at the
    // bins (Fact, below: no nameless person in the phone's Notes). No complaint, no reactions, no meter. PLACEHOLDER COPY, for his
    // sister. Each note within the budget (12 words); the page's short forms are NoteSubjects' gists.
    public static readonly NightThing ConesOfTheWorks = new NightThing
    {
        id = LodgerStory.Cones,
        owner = "",
        name = "the cones",
        unknownName = "a stack of cones",   // one thing, as the cups' sleeve is ("A stack of cones is on your shelf")
        plural = true,
        topic = "",
        mention = "",
        waitingMention = "",
        complaint = "",
        held = "",
        cracked = "",
        takenNote = "The cones are coming home with Ace.",
        takenNoteUnknown = "A stack of cones is coming home with Ace.",
        // His word, on his ask's line about the cones (NightZero.OnAskLine): where they are. 12 words as it reads.
        notebookMention = "Two spare cones, stacked by the road works. South end, " + StreetNames.Token(LodgerStory.GraceStreet) + ".",
        notebookComplaint = "",
        notebookTaken = "Took two cones from the road works. They're on the shelf.",
        notebookTakenFor = "Took two cones from the works, for the man at the bins.",
        notebookCracked = "",
    };

    static readonly NightThing[] all = { GnomeOfGrace, CupsOfGrace, ConesOfTheWorks };

    public static IReadOnlyList<NightThing> All => all;

    // ---------- the day after she caught Ace (Round 4, 7 Nov 2026) ----------
    //
    // His D13 A (approved 1 Nov, built with his n7 pick a on 6 Nov): "Grace's cold next day after Caught... a cold greeting, no
    // story, a smaller tip, one line that says why". His N122 on 1 Nov (29:36): "She knew that I got caught into her house. She
    // needs to be mad at me. There needs to be effects and consequences." The night's record keeps that she caught Ace, which
    // night and where (NightLedger.CaughtBy); her visit the next day is cold (NightLedger.ColdFor; CustomerIdentity reads it):
    // her request opens with the one line that says why, then asks for what she came in for and nothing more; Ace's taking it
    // gets a word, not her news or her stories (they wait for a warmer visit); her tip is this share of what it would have been.
    // Nothing else: no star, no suspicion, no money, no ending (the scandal is not built: his lock). EVERY WORD HERE IS
    // PLACEHOLDER COPY, for his sister.
    public static class Cold
    {
        /// <summary>Where she saw Ace (NightLedger.ColdWhere), the room as the night's record keeps it.</summary>
        public const string Kitchen = "kitchen", FrontRoom = "front room", Hall = "hall", Stairs = "stairs", Landing = "landing",
                            Bedroom = "bedroom", Window = "window", Door = "door";
        /// <summary>
        /// 16 Nov 2026, her new house (two floors, nine rooms: GraceHomePlan.Rooms): the four rooms her old one-room house didn't
        /// have (GraceAtHome.RoomOf names them). The old names above are the same words as before, so a save whose record holds
        /// one still reads ("in my kitchen"); a record of a new room read by an older build says "in my house".
        /// </summary>
        public const string DiningRoom = "dining room", PhotoRoom = "photo room", Bathroom = "bathroom", BoxRoom = "box room";

        /// <summary>Her tip on a cold visit, a share of what it would have been.</summary>
        public const float Tip = .5f;

        /// <summary>Taking her order on a cold visit: a word, not her news.</summary>
        public const string Accepted = "Fine.";
        /// <summary>A drink visit, after the line that says why ({a drink}: CustomerIdentity fills it in).</summary>
        public const string DrinkRequest = "Just {a drink}.";
        /// <summary>Her camera's shutter visit (Day 2, after a catch on Night 1): the request without the story.</summary>
        public const string ShutterRequest = "The shutter's jammed. Just fix it.";
        /// <summary>Any other repair ({device}, {fault}: CustomerIdentity fills them in).</summary>
        public const string RepairRequest = "My {device}: {fault}.";

        /// <summary>The Caught card's last line now that being caught costs the next day (it said "For now, that's all.").</summary>
        public const string CardLine = "She'll remember it in the morning.";

        /// <summary>Where she saw Ace, in her words: "in my kitchen", "on my stairs" ("in my house" when the record has no room).</summary>
        public static string Place(string where) => where switch
        {
            Kitchen => "in my kitchen",
            FrontRoom => "in my front room",
            Hall => "in my hall",
            Stairs => "on my stairs",
            Landing => "on my landing",
            Bedroom => "in my bedroom",
            DiningRoom => "in my dining room",
            PhotoRoom => "in my photo room",
            Bathroom => "in my bathroom",
            BoxRoom => "in my box room",
            Window => "outside my window",
            Door => "at my door",
            _ => "in my house",
        };

        /// <summary>The one line that says why: "You were in my kitchen, Ace." (the brief's own placeholder).</summary>
        public static string Why(string where) => "You were " + Place(where) + ", Ace.";

        /// <summary>Her cold request: the line that says why, then what she came in for (one line each on screen).</summary>
        public static string Intake(string where, string request) =>
            string.IsNullOrWhiteSpace(request) ? Why(where) : Why(where) + "\n" + request.Trim();

        /// <summary>Every room's line, for the checks (90 characters a line at most).</summary>
        public static IEnumerable<string> Rooms()
        {
            yield return Kitchen; yield return FrontRoom; yield return Hall; yield return Stairs; yield return Landing;
            yield return Bedroom; yield return DiningRoom; yield return PhotoRoom; yield return Bathroom; yield return BoxRoom;
            yield return Window; yield return Door; yield return "";
        }
    }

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

    // A thing nobody owns (the cones, 16 Nov 2026): what Ace writes about it is filed under the man at the bins, whose errand it is
    // (who LodgerStory.PagesWho, name LodgerStory.PagesName), never under a blank who: the phone's Notes lists people by who
    // (NotebookRecap.People), and a blank one would be a person with no name. The night's page still files it under the thing
    // (NoteSubjects.KeyOf reads the fact's id first).
    static NotebookFactData Fact(NightThing thing, string id, string ownerName, string kind, string text, string source)
    {
        if (thing == null || string.IsNullOrEmpty(id) || string.IsNullOrWhiteSpace(text)) return null;
        bool nobodys = string.IsNullOrEmpty(thing.owner);
        return new NotebookFactData
        {
            id = id,
            who = nobodys ? LodgerStory.PagesWho : thing.owner,
            name = nobodys ? LodgerStory.PagesName : string.IsNullOrWhiteSpace(ownerName) ? thing.owner : ownerName,
            kind = kind,
            text = text,
            source = source,
            sure = Notebook.Sureness.Sure
        };
    }
}
