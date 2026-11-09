using System;
using System.Collections.Generic;

// ---------------------------------------------------------------------------
// EVERY REGULAR HAS A STORY (Round 5, 7 Nov 2026; his l3 pick a: "The list and placeholder lines in Round 6; her words later")
//
// His words on 6 Nov (Day 2): "They should not know anything about grace. Every customer should be different… every NPC should
// have like their own backstory. So it feels authentic… Malcolm always gets coffee." The page's answer he picked: "The game needs a
// favourite drink, a usual day and one thing they say about themselves per regular; your sister needs the same list to write
// from. We draft the list from the roster (Grace, the Officer, Malcolm, Priya, Valerie, Deshawn, Nina, Omar) as placeholder copy".
//
// THE CARDS (Round 6, 8 Nov 2026; his 7 Nov words: "remember this should feel real and natural, where every npc actually is someone,
// and has a routine or a certain set of dialogue … the npcs and the overall world should feel alive, but it doesnt"; his call 6: "a
// card per person, visible routines, talk to anyone RPG-style, clues only from Walter and the Officer, threads; two cards (Malcolm,
// Nina) written first for his voice check"). Each record is one card, in the format he approved: Who · Carries · Drink · Table ·
// Routine · Voice in three words · Greetings (first visit / regular / after three visits) · Small talk (8) · Reactions (right drink,
// wrong drink, a long wait, a repair done well, done badly) · Thread (3–5 beats across visits) · Knows. Docs/Studio/regulars.md is
// the same list in prose, for his sister. If a line changes, change it in both places.
//
// What the game says from a card today, and from where:
//   * small talk: GuestGossip, when Ace talks to them seated ("Talk to Malcolm"); a line not yet said today first;
//   * the greetings, by how many times they've been in: a profiled regular's live in their profile asset (Grace, the Officer, Walter:
//     lines / returnLines / warmLines' drink order); a name-only regular's (Malcolm, Nina: no profile yet, Round 4's) are read here
//     by CustomerIdentity when they order (GreetingFor; their visits aren't counted without a profile, so the first greeting until
//     Round 4 gives them one);
//   * the reactions, only where the game already has the moment: the right drink handed over (CustomerIdentity.SayDrinkCompleted), a
//     repair handed back well or badly (SayRepairCompleted), a long wait (the storm-out, and a talk to a seated customer under the
//     sweat drop: GuestGossip). The wrong drink stays the shared "That's not my coffee." (CustomerInteractable.WrongDrinkWords) until
//     the beat exists in the pools: the card's line waits as data;
//   * the thread beats: data keyed by the visit count (the Nth visit's beat, ThreadBeat), said on the first talk of a visit by a
//     regular whose visits are counted (a profile); no markers, no objectives. Routines (Malcolm at 8:05, Omar's shutter, Nina after
//     school) are Round 4's: here they are words on the card only.
// Walter (Grace's neighbour, Round 4 E's clue) visits in person since Round 6 (NeighbourSteps makes his profile and his Day 2 visit)
// and says his one clue himself (GuestGossip deals a line with a "by" only to that person).
//
// The rules every line here keeps (Fixit Fidget › Checks › People's lines checks them; the Night rules' small-talk rule too): about
// the speaker, never a fact for the night's notebook (no Grace, the Officer, the man, the bins, cups, bed or film, no Walter); small
// talk at most 10 words (the bubble's budget, NotebookEntries.GossipLineWords) and 90 characters; every other line aims for 90 and is
// never over 150 (CardFault). Names match the café's walk-in names case-blind, with his scene's spelling as an alias ("Malcom").
//
// EVERY WORD HERE IS PLACEHOLDER COPY, for his sister to rewrite. No Unity types: the checks compile it on its own.
// ---------------------------------------------------------------------------
public static class Regulars
{
    /// <summary>One regular's card: who they are, what they carry, their drink, table, routine and voice, and their lines.</summary>
    public sealed class Regular
    {
        /// <summary>A stable key: their profile's save id (grace, officer, walter), else their name in lower case.</summary>
        public string id = "";
        /// <summary>The name the game shows.</summary>
        public string name = "";
        /// <summary>Other spellings that mean them (his scene lists "Malcom").</summary>
        public string[] aliases = Array.Empty<string>();
        /// <summary>Who they are, in a line.</summary>
        public string who = "";
        /// <summary>What they want from Ace.</summary>
        public string wants = "";
        /// <summary>What they carry (a thing, and what it means to them).</summary>
        public string carries = "";
        /// <summary>Their favourite drink, as the café's menu names it (DrinkDefinition.drinkName).</summary>
        public string drink = "";
        /// <summary>How they take it, when there's something to say ("black, first batch").</summary>
        public string how = "";
        /// <summary>Where they sit (the card's Table; a wish until Round 4 seats them there).</summary>
        public string table = "";
        /// <summary>When they come in.</summary>
        public string usualDay = "";
        /// <summary>Their routine on the clock, in words (Round 4 builds it; here it is the card's line).</summary>
        public string routine = "";
        /// <summary>Their voice in three words, for whoever writes them.</summary>
        public string voice = "";
        /// <summary>What they say about themselves at their table (GuestGossip's small talk): one line a talk.</summary>
        public string[] talk = Array.Empty<string>();
        /// <summary>How they greet Ace when they order: on their first visit, as a regular, and after three visits (GreetingFor).</summary>
        public string[] greetings = Array.Empty<string>();
        /// <summary>Reactions: the right drink handed over; the wrong one offered; a long wait; a repair done well; done badly.</summary>
        public string rightDrink = "", wrongDrink = "", longWait = "", repairWell = "", repairBadly = "";
        /// <summary>Their thread across visits: the Nth visit's beat (ThreadBeat). Small, personal, no markers.</summary>
        public string[] thread = Array.Empty<string>();
        /// <summary>What they know (and don't): the card's last line, never spoken.</summary>
        public string knows = "";
        /// <summary>Whether the game brings them in (Walter: since Round 6, on Day 2).</summary>
        public bool visits = true;
        /// <summary>How long their drink takes them seated, seconds (0: the customer prefab's own roll, 20–40 s). Walter stays about a
        /// minute, long enough to be found and talked to twice.</summary>
        public float drinkSeconds;

        /// <summary>The id of their <paramref name="i"/>th small-talk line (GuestGossip remembers which lines were said today by these).</summary>
        public string TalkId(int i) => "regular." + id + "." + i;
        /// <summary>The id of their <paramref name="i"/>th thread beat.</summary>
        public string ThreadId(int i) => "thread." + id + "." + i;

        /// <summary>
        /// Their greeting for someone who has been in <paramref name="visitsBefore"/> times already: the first visit's, a regular's
        /// (one or two visits), after three visits'; "" when the card has none.
        /// </summary>
        public string GreetingFor(int visitsBefore)
        {
            if (greetings == null || greetings.Length == 0) return "";
            int i = visitsBefore <= 0 ? 0 : visitsBefore < 3 ? 1 : 2;
            if (i >= greetings.Length) i = greetings.Length - 1;
            return greetings[i] ?? "";
        }

        /// <summary>The thread's beat for their <paramref name="visit"/>th visit (1 = the first); "" past the last beat or without a thread.</summary>
        public string ThreadBeat(int visit)
        {
            if (thread == null || visit < 1 || visit > thread.Length) return "";
            return thread[visit - 1] ?? "";
        }
    }

    static readonly Regular[] regulars =
    {
        // ---- Grace (her profile asset carries her greetings and reactions: Regular_Grace.asset; PLACEHOLDER card) ----
        new Regular
        {
            id = "grace", name = "Grace",
            who = "A retired school photographer on West Street: warm, exacting, widowed.",
            wants = "Her husband's camera to survive the family reunion, and, this once, to be in the picture.",
            carries = "The camera with her husband's scratched strap, which nobody is to change.",
            drink = "Latte", how = "no sugar", table = "The two-top by the window, facing the street.",
            usualDay = "Mondays and Tuesdays this week (the reunion); mornings.",
            routine = "Mornings, after her walk; the reunion week brings her in twice. (PLACEHOLDER: Round 4 puts it on the clock.)",
            voice = "Warm, exacting, unhurried.",
            talk = new[] { "Six hundred school portraits every September. I still count heads.",
                           "Everyone blinks in the first shot. Take the second one." },
            knows = "Her own evening (she tells it herself on Day 2), the reunion. Nothing of the man.",
        },
        // ---- The Officer (his profile asset carries his greetings and reactions: Regular_Officer.asset; PLACEHOLDER card) ----
        new Regular
        {
            id = "officer", name = "Officer",
            who = "Walks the beat round these blocks, by day and by night; notices everything, says little.",
            wants = "His coffee from the first batch, and five quiet minutes at the window.",
            carries = "A radio on his shoulder that crackles more than it talks.",
            drink = "Coffee", how = "black, first batch", table = "The window stool, where he can see the street.",
            usualDay = "Every weekday, mid-morning, on his break.",
            routine = "Past the window twice a day on the beat; in for the first batch mid-morning. (PLACEHOLDER: Round 4.)",
            voice = "Dry, watchful, brief.",
            talk = new[] { "First batch, always. The second tastes like overtime.",
                           "Twenty years on these blocks. My knees remember every one." },
            knows = "The street, who was out when. He asks his own questions (OfficerStory); he answers none here.",
        },
        // ---- Walter (visits since Round 6: NeighbourSteps makes Regular_Walter.asset and his Day 2 visit; PLACEHOLDER card) ----
        new Regular
        {
            id = "walter", name = "Walter",
            who = "Grace's neighbour at 14 West Street; retired, grows roses, watches the street from his porch.",
            wants = "Somebody who listens to the end of his stories.",
            carries = "A transistor radio for the ballgame, older than Ace.",
            drink = "Tea", how = "milk, two sugars", table = "A table by the window; he likes to see who goes by.",
            usualDay = "Tuesdays, mid-morning (Day 2).",
            routine = "Tuesdays mid-morning, about a minute over his tea, then home to the porch. (PLACEHOLDER: Round 4.)",
            voice = "Slow, warm, long-winded.",
            // His greetings and his drink reactions live on his profile asset (NeighbourSteps.FillWalter), as the Officer's do.
            talk = new[] { "My roses won a ribbon in 1989. I mention it.",
                           "Ballgame's on at seven. Radio's older than you.",
                           "Forty years on that porch. I know every car." },
            thread = new[] { "Radio only gets one station now. Luckily the right one." },   // PLACEHOLDER beat 1
            knows = "Where Grace keeps her good cups (his one clue, said once as himself). Nothing about the man.",
            drinkSeconds = 60f,
        },
        // ---- Malcolm: a full card (his voice check) ----
        new Regular
        {
            id = "malcolm", name = "Malcolm", aliases = new[] { "Malcom" },
            who = "Drove the city's buses for thirty years. Retired. Wakes at five whether he wants to or not.",
            wants = "The usual, without having to say it.",
            carries = "The wind-up wristwatch from his retirement do. It stops when he forgets to wind it.",
            drink = "Coffee", how = "as it comes", table = "The stool nearest the till.",
            usualDay = "Every weekday morning, first in.",
            routine = "Weekdays 8:05 to 8:40, the stool nearest the till, reads the paper, nods at Omar across the road. Saturdays never.",
            voice = "Dry, brief, fond.",
            greetings = new[]
            {
                "Morning. Coffee. However it comes.",                 // first visit
                "Morning. Coffee, like yesterday.",                   // a regular
                "Morning. The usual.",                                // after three visits: a statement, not a question
            },
            talk = new[]
            {
                "Thirty years of early buses. I still wake at five.",
                "The 24 bus hated that hill. So did I.",
                "Crossword's half done. The half I know.",
                "Rain's coming off the water. Smell it?",
                "This stool's mine. Been mine since you opened.",
                "Just the coffee. I know what I like.",
                "Paper's all bad news. I read it anyway.",
                "Retired, they said. Nobody told my alarm clock.",
            },
            rightDrink = "That's the one. Knew you'd get there.",
            wrongDrink = "Nope. Coffee. The brown one.",
            longWait = "Thirty years for a pension. I can wait for coffee.",
            repairWell = "Ticking. Well, look at that.",
            repairBadly = "Hm. It'll do till it doesn't.",
            thread = new[]
            {
                "Stopped again. I forgot to wind it. Don't start.",          // beat 1: taps the watch
                "Stopped again. Thirty years never late, and now this.",      // beat 2: he laughs it off
                "Look at the watch, if you've got a minute.",                 // beat 3: hands it over
                "My retirement do gave me that watch. Two speeches.",         // beat 4: after the repair
            },
            knows = "The street, the Officer's break, nothing about Grace's kitchen.",
        },
        // ---- Priya (PLACEHOLDER card) ----
        new Regular
        {
            id = "priya", name = "Priya",
            who = "A night nurse at the hospital up the hill; comes in when her shift ends.",
            wants = "A quiet corner, and a phone that lasts a twelve-hour shift.",
            carries = "A phone in a cracked case, full of her mother's voice notes.",
            drink = "Tea", how = "strong", table = "The quiet corner, back to the room.",
            usualDay = "After her night shifts: Tuesdays and Thursdays, early.",
            routine = "Off nights Tuesdays and Thursdays, in by eight, the corner seat, phone face down. (PLACEHOLDER: Round 4.)",
            voice = "Tired, kind, funny.",
            talk = new[] { "Twelve-hour shift. My feet have filed a complaint.",
                           "Tea after nights. Coffee would keep me up till Thursday." },
            knows = "The hospital, the night buses. Nothing of the street at night: she's at work.",
        },
        // ---- Valerie (PLACEHOLDER card) ----
        new Regular
        {
            id = "valerie", name = "Valerie",
            who = "Sells houses in the district; three phones, one espresso, no time.",
            wants = "Everything working before her two o'clock showing.",
            carries = "A key ring the size of a fist, and a tablet that won't hold a charge.",
            drink = "Espresso", how = "a single, standing up", table = "She doesn't sit. The end of the counter.",
            usualDay = "Weekdays at lunch, in a hurry.",
            routine = "Lunchtime weekdays, ten minutes door to door, on the phone both ways. (PLACEHOLDER: Round 4.)",
            voice = "Fast, bright, clipped.",
            talk = new[] { "Showing at two. Smile, Valerie. Smile.",
                           "One espresso, one decision. That's the job." },
            knows = "Every house on the block and what it sold for. Not who lives in them.",
        },
        // ---- Deshawn (PLACEHOLDER card) ----
        new Regular
        {
            id = "deshawn", name = "Deshawn",
            who = "Delivers food on a bike between classes; his phone is his boss.",
            wants = "His phone back fast: every minute offline is a delivery he doesn't get.",
            carries = "A bike helmet, and a phone mount held on with tape.",
            drink = "Americano", how = "large", table = "The stool by the door, helmet on the counter.",
            usualDay = "Any day, between deliveries.",
            routine = "Between deliveries, any hour; never more than ten minutes. (PLACEHOLDER: Round 4.)",
            voice = "Quick, easy, out of breath.",
            talk = new[] { "Eleven deliveries before lunch. That hill hates me.",
                           "When my phone dies, I'm fired till it charges." },
            knows = "Every shortcut in the district. Nothing about anyone's house.",
        },
        // ---- Nina: a full card (his voice check) ----
        new Regular
        {
            id = "nina", name = "Nina",
            who = "Teaches art at the school round the corner. Sketches whoever sits still long enough.",
            wants = "A warm drink and a face to draw.",
            carries = "A sketchbook, and a little speaker that only plays one song.",
            drink = "Hot Chocolate", how = "extra hot", table = "The window table, where the light is.",
            usualDay = "Wednesdays, after school.",
            routine = "Wednesdays 3:15 to 4:00, after school, the window table, sketching whoever sits still.",
            voice = "Quick, warm, nosy.",
            greetings = new[]
            {
                "Hi! Hot chocolate, please. Hot hot. Thirty eight-year-olds all day.",   // first visit
                "Hot chocolate, extra hot. You remembered? You remembered.",               // a regular
                "The usual, Ace. Hot as you dare.",                                       // after three visits
            },
            talk = new[]
            {
                "I'm sketching everyone in here. Hold still a second.",
                "Hot chocolate is a food group. I checked.",
                "Thirty kids, one glue stick. Guess how that went.",
                "Your hands are good to draw. Don't move them.",
                "My speaker plays one song. It's a good song.",
                "Wednesdays are mine. The kids get the other four.",
                "The light's best at this table. Don't tell anyone.",
                "Paint under my nails. It's a look.",
            },
            rightDrink = "Oh, that's hot. That's perfect. Ow.",
            wrongDrink = "That's not hot chocolate. Nice try, though.",
            longWait = "I've done three sketches of the counter. The counter's bored.",
            repairWell = "It works! Hold still, you've earned a portrait.",
            repairBadly = "Hm. The kids could've done that. Don't tell them.",
            thread = new[]
            {
                "Speaker's stuck on one song. Week three. I love it.",       // beat 1
                "Still one song. The kids know every word now.",             // beat 2
                "Look at my speaker? Before the song finishes me.",          // beat 3: hands it over
                "Speaker's fixed. I miss the song. Don't tell the kids.",    // beat 4: after the repair
            },
            knows = "The school, the kids' parents, who sits where. Nothing about anyone's kitchen.",
        },
        // ---- Omar (PLACEHOLDER card) ----
        new Regular
        {
            id = "omar", name = "Omar",
            who = "Runs the hardware shop across the road; fixes everyone's things but his own.",
            wants = "Somebody else to fix his things, for once.",
            carries = "The shop's radio, held together with his own tape.",
            drink = "Espresso", how = "a double", table = "Standing at the counter; the shop opens at eight.",
            usualDay = "Every weekday, before he opens at eight.",
            routine = "7:45 weekdays, a double at the counter; his shutter goes up at eight, seen through the window. (PLACEHOLDER: Round 4.)",
            voice = "Gruff, practical, amused.",
            talk = new[] { "I sell hammers all day. Never touch one at home.",
                           "Double espresso. Then I open the shop." },
            knows = "Who buys what across the road. Nothing about Grace's house.",
        },
    };

    /// <summary>Every regular on the list, in the list's order (the checks, the gather, the doc).</summary>
    public static IReadOnlyList<Regular> All => regulars;

    /// <summary>The regular with this id (their profile's save id, or their name in lower case), or null.</summary>
    public static Regular ById(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        string key = id.Trim();
        foreach (Regular r in regulars) if (string.Equals(r.id, key, StringComparison.OrdinalIgnoreCase)) return r;
        return null;
    }

    /// <summary>The regular this name means (their name or an alias, case-blind), or null: a walk-in named Malcom is Malcolm.</summary>
    public static Regular ByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        string key = name.Trim();
        foreach (Regular r in regulars)
        {
            if (string.Equals(r.name, key, StringComparison.OrdinalIgnoreCase)) return r;
            foreach (string alias in r.aliases)
                if (string.Equals(alias, key, StringComparison.OrdinalIgnoreCase)) return r;
        }
        return null;
    }

    /// <summary>
    /// The name as the game shows it: a regular's own spelling for their name or any alias of it, case-blind ("Malcom" is
    /// "Malcolm"); any other name as it is. 8 Nov 2026 (Round 6 fix C3; the production audit's cafe-day1-04-rush: "Malcom" on the
    /// ticket, the name plate and the Now line, where his calls and his card say "Malcolm"): his scene's walk-in list spells him
    /// "Malcom", kept here as an alias, so the walk-ins are dealt their names through this (CustomerSpawner) and every walk-in's
    /// identity takes it (CustomerIdentity.SetupWalkIn): the ticket, the name plate, the Now line, the cards and the notebook all
    /// read that one name. His scene's list is left as he wrote it.
    /// </summary>
    public static string OwnSpelling(string name)
    {
        Regular r = ByName(name);
        return r != null && !string.IsNullOrWhiteSpace(r.name) ? r.name : name;
    }

    // ---------- everyone else at a table: small talk by who they are today ----------
    //
    // A guest who isn't on the list says one of their kind's lines: a laptop worker, one of a pair, or by their mood (their
    // movement profile: Relaxed, Hurried, Shy, Social, Distracted); a walk-in who stays for a drink, by their character (the
    // café's five: Cheerful, Impatient, Chatty, Rushed, Sentimental). The same rules as the regulars' lines. PLACEHOLDER COPY.
    // 8 Nov 2026 (Round 6 fix C2; run 1's Dev said his kind's one line three times in 6 s): a stranger always has the shared ones
    // behind their kind's lines (GuestGossip.Pool, LeastLines), so nobody repeats while another line is left.

    /// <summary>The kinds, by the name GuestGossip asks with.</summary>
    public const string Laptop = "laptop", Pair = "pair";

    static readonly Dictionary<string, string[]> kinds = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        [Laptop] = new[] { "My office is wherever the wifi works.",
                           "Deadline at five. It's fine. Everything's fine.",
                           "Third draft of one email. It still just says hi." },
        [Pair] = new[] { "We meet here every month. Same table, same argument.",
                         "Friends since school. Don't ask which school." },
        ["Relaxed"] = new[] { "No plans today. I'm getting good at it.",
                              "One page, I said. That was an hour ago." },
        ["Hurried"] = new[] { "Five minutes, then I'm running again." },
        // 8 Nov 2026 (Round 6 fix C2): it was "Oh! Hi. I'm just... having a coffee." (his history with the "…": no line trails off).
        ["Shy"] = new[] { "Oh! Hi. I'm just having a coffee." },
        ["Social"] = new[] { "Do you know everyone in here? You should." },
        ["Distracted"] = new[] { "Sorry, what? My phone won't stop buzzing." },
        ["Cheerful"] = new[] { "Best coffee on the street. I've tried them all." },
        ["Impatient"] = new[] { "Good coffee. I'll drink it quick." },
        ["Chatty"] = new[] { "My sister says I talk too much. She's right." },
        ["Rushed"] = new[] { "Two sips, then I'm late for something." },
        ["Sentimental"] = new[] { "My dad brought me to a café like this." },
    };

    /// <summary>The lines of this kind (a laptop worker, a pair, a mood, a character), or an empty list.</summary>
    public static IReadOnlyList<string> KindTalk(string kind) =>
        !string.IsNullOrWhiteSpace(kind) && kinds.TryGetValue(kind.Trim(), out string[] lines) ? lines : Array.Empty<string>();

    /// <summary>Every kind that has lines (the checks, the gather).</summary>
    public static IEnumerable<string> Kinds => kinds.Keys;

    /// <summary>The id of a kind's <paramref name="i"/>th line.</summary>
    public static string KindTalkId(string kind, int i) => "kind." + (kind ?? "").Trim().ToLowerInvariant() + "." + i;

    // ---------- names for the guests who have none (Round 6) ----------
    //
    // His 7 Nov words: "every npc actually is someone". A patron (PatronSpawner's) had no name, so the pin over them read nothing
    // and their line was said as nobody. GuestGossip deals one of these to a nameless guest when they sit: by the body's sex when the
    // look says it (PolygonNpcVisual.IsWomansLook), never a regular's name, never Walter's, and never a name someone in the café has
    // right now. These aren't the walk-ins' names (CustomerSpawner's First Names), so a guest and a walk-in don't double up. His
    // sister's to change with the rest. PLACEHOLDER COPY.

    public static readonly string[] GuestNamesWomen =
        { "Carmen", "Hana", "Lucia", "Marta", "Noor", "Sunny", "Tess", "Yolanda", "Dolores", "Imani", "June", "Paloma" };
    public static readonly string[] GuestNamesMen =
        { "Arturo", "Bram", "Cyrus", "Dev", "Felix", "Gus", "Hector", "Jonah", "Lior", "Mateo", "Ravi", "Teo" };

    /// <summary>The name shown for someone the game hasn't named (CustomerIdentity's default): never pinned, never a speaker.</summary>
    public const string Nameless = "Customer";

    /// <summary>Whether <paramref name="name"/> is a real name (not empty, not the nameless default, not a roster's "Walk-in 3").</summary>
    public static bool IsNamed(string name) =>
        !string.IsNullOrWhiteSpace(name) && !string.Equals(name.Trim(), Nameless, StringComparison.OrdinalIgnoreCase)
        && !name.Trim().StartsWith("Walk-in", StringComparison.OrdinalIgnoreCase);

    // ---------- the rules (shared by the checks) ----------

    /// <summary>A line at a table: at most this many words (the bubble's budget, as NotebookEntries.GossipLineWords).</summary>
    public const int TalkWords = 10;
    /// <summary>...and aims for this many characters (dialogue's 90; never over 150).</summary>
    public const int TalkAim = 90;
    public const int LineLimit = 150;

    /// <summary>
    /// 8 Nov 2026 (Round 6 fix C3; the director's review of run 2, §6: by Grace's head during the hold for quiet (09c), "her 16-word,
    /// two-line bubble, about 810 px wide, across the street"; §7 item 9, "against 'more icons and less words'"): a regular's line
    /// said beside them while Ace carries on working (reassured; the reply to the hold for quiet): at most this many words (the
    /// gather's rule, PeoplesLinesCheck). Grace's were 10 to 14; the Officer's already kept it.
    /// </summary>
    public const int BesideWords = 8;

    /// <summary>
    /// What small talk never names (as the Night rules' small-talk check: the night's people and things, so a stranger's chat
    /// never sounds like the thieves' guild he heard on 6 Nov).
    /// </summary>
    public static readonly string[] NeverSaid = { "grace", "officer", "the man", "bins", "cups", "bed", "film", "walter" };

    /// <summary>Why <paramref name="line"/> breaks a small-talk rule, or "" when it keeps them all.</summary>
    public static string TalkFault(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return "it is empty";
        if (line.IndexOf('\n') >= 0) return "it is more than one line";
        if (TrailsOff(line)) return TrailsOffFault;
        int words = Words(line);
        if (words > TalkWords) return $"{words} words (at most {TalkWords})";
        if (line.Length > TalkAim) return $"{line.Length} characters (aim for {TalkAim})";
        return NamesTheNight(line);
    }

    /// <summary>
    /// Why a card's other line (a greeting, a reaction, a thread beat) breaks a rule, or "": one line, never over 150 characters
    /// (dialogue's hard limit; it aims for 90, which the gather lists), and never the night's people. A line the bubble says (a
    /// thread beat, the long wait: <paramref name="inTheBubble"/>) keeps the bubble's 10 words too, as small talk does.
    /// </summary>
    public static string CardFault(string line, bool inTheBubble = false)
    {
        if (string.IsNullOrWhiteSpace(line)) return "it is empty";
        if (line.IndexOf('\n') >= 0) return "it is more than one line";
        if (TrailsOff(line)) return TrailsOffFault;
        if (line.Length > LineLimit) return $"{line.Length} characters (never over {LineLimit})";
        int words = Words(line);
        if (inTheBubble && words > TalkWords) return $"{words} words (the bubble's budget is {TalkWords})";
        return NamesTheNight(line);
    }

    /// <summary>
    /// 8 Nov 2026 (Round 6 fix C2; the director's §3d on run 1's "Oh! Hi. I'm just... having a coffee."): whether a line trails off in
    /// an ellipsis, "..." or "…". His history with the "…" (the badge over a guest he rejected on 7 Nov): no line said in the bubble
    /// carries one.
    /// </summary>
    public static bool TrailsOff(string line) =>
        !string.IsNullOrEmpty(line) && (line.IndexOf("...", StringComparison.Ordinal) >= 0 || line.IndexOf('\u2026') >= 0);

    const string TrailsOffFault = "it trails off in an ellipsis (\"...\"; no line in the bubble carries one)";

    /// <summary>Whether a card line at <paramref name="where"/> (CardLines' wording) is said in the bubble at a table: a thread beat, the long wait.</summary>
    public static bool SaidInTheBubble(string where) =>
        !string.IsNullOrEmpty(where) && (where.StartsWith("thread", StringComparison.Ordinal) || where == "reaction: a long wait");

    static string NamesTheNight(string line)
    {
        string lower = line.ToLowerInvariant();
        foreach (string never in NeverSaid)
            if (lower.IndexOf(never, StringComparison.Ordinal) >= 0) return $"it says \"{never}\" (small talk is about the speaker)";
        return "";
    }

    /// <summary>Every line a card can say, with where it sits on the card (the gather, the checks): small talk apart (TalkFault).</summary>
    public static IEnumerable<(string where, string line)> CardLines(Regular r)
    {
        if (r == null) yield break;
        for (int i = 0; i < r.greetings.Length; i++)
            yield return (i == 0 ? "greeting, first visit" : i == 1 ? "greeting, a regular" : "greeting, after three visits", r.greetings[i]);
        if (!string.IsNullOrEmpty(r.rightDrink)) yield return ("reaction: the right drink", r.rightDrink);
        if (!string.IsNullOrEmpty(r.wrongDrink)) yield return ("reaction: the wrong drink", r.wrongDrink);
        if (!string.IsNullOrEmpty(r.longWait)) yield return ("reaction: a long wait", r.longWait);
        if (!string.IsNullOrEmpty(r.repairWell)) yield return ("reaction: a repair done well", r.repairWell);
        if (!string.IsNullOrEmpty(r.repairBadly)) yield return ("reaction: a repair done badly", r.repairBadly);
        for (int i = 0; i < r.thread.Length; i++) yield return ($"thread beat {i + 1}", r.thread[i]);
    }

    /// <summary>Words as the game counts them (WordBudget.Words, written out so this file compiles on its own): runs between
    /// spaces with a letter or digit in them, tags ("&lt;sprite…&gt;") never a word.</summary>
    public static int Words(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;
        int words = 0;
        bool counted = false, inTag = false;
        foreach (char c in text)
        {
            if (inTag) { if (c == '>') inTag = false; continue; }
            if (c == '<') { inTag = true; continue; }
            if (char.IsWhiteSpace(c)) { counted = false; continue; }
            if (!counted && char.IsLetterOrDigit(c)) { words++; counted = true; }
        }
        return words;
    }
}
