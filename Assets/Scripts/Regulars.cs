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
// So this is the list, as data: one record per regular, saying who they are, what they want from Ace and what they carry (the
// brief's three: Docs/Studio/regulars.md is the same list in prose, for his sister), their favourite drink, their usual day, and
// what they say about themselves when Ace chats to them at their table (GuestGossip's small talk). Grace's neighbour Walter
// (Round 4, E: NotebookEntries.GraceNeighbour*) is on it too: he has no visits of his own yet, so only his one clue is heard.
// The kinds' small talk below is what everyone else at a table says, by who they are today (a laptop worker, a pair, a mood);
// E's eight lines (NotebookEntries.SmallTalk) are the last resort.
//
// What the game does with it today: the small talk (GuestGossip: E on any seated guest; a regular, met by their name, says their
// own). What it doesn't do yet: order their favourite (CustomerSpawner rolls a walk-in's drink, Builder T's file: the request is
// in Round 5 K's report), come on their usual day, or tell their story at the counter (his sister's words, later).
//
// The rules every line here keeps (Fixit Fidget › Checks › People's lines checks them; the Night rules' small-talk rule too):
// about the speaker, never a fact for the night's notebook (no Grace, the Officer, the man, the bins, cups, bed or film, no Walter);
// at most 10 words (the bubble's budget, NotebookEntries.GossipLineWords) and 90 characters (never over 150). Names match the
// café's walk-in names case-blind, with his scene's spelling as an alias ("Malcom").
//
// EVERY WORD HERE IS PLACEHOLDER COPY, for his sister to rewrite. No Unity types: the checks compile it on its own.
// ---------------------------------------------------------------------------
public static class Regulars
{
    /// <summary>One regular: who they are, what they want from Ace, what they carry; their drink, their day, their small talk.</summary>
    public sealed class Regular
    {
        /// <summary>A stable key: their profile's save id (grace, officer), else their name in lower case.</summary>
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
        /// <summary>When they come in.</summary>
        public string usualDay = "";
        /// <summary>What they say about themselves at their table (GuestGossip's small talk): one line a chat.</summary>
        public string[] talk = Array.Empty<string>();
        /// <summary>Whether the game brings them in yet (Walter: not yet; a guest says his one clue as him).</summary>
        public bool visits = true;

        /// <summary>The id of their <paramref name="i"/>th line (GuestGossip remembers which lines were said today by these).</summary>
        public string TalkId(int i) => "regular." + id + "." + i;
    }

    static readonly Regular[] regulars =
    {
        new Regular
        {
            id = "grace", name = "Grace",
            who = "A retired school photographer on West Street: warm, exacting, widowed.",
            wants = "Her husband's camera to survive the family reunion, and, this once, to be in the picture.",
            carries = "The camera with her husband's scratched strap, which nobody is to change.",
            drink = "Latte", how = "no sugar", usualDay = "Mondays and Tuesdays this week (the reunion); mornings.",
            talk = new[] { "Six hundred school portraits every September. I still count heads.",
                           "Everyone blinks in the first shot. Take the second one." },
        },
        new Regular
        {
            id = "officer", name = "Officer",
            who = "Walks the beat round these blocks, by day and by night; notices everything, says little.",
            wants = "His coffee from the first batch, and five quiet minutes at the window.",
            carries = "A radio on his shoulder that crackles more than it talks.",
            drink = "Coffee", how = "black, first batch", usualDay = "Every weekday, mid-morning, on his break.",
            talk = new[] { "First batch, always. The second tastes like overtime.",
                           "Twenty years on these blocks. My knees remember every one." },
        },
        new Regular
        {
            id = "walter", name = "Walter",
            who = "Grace's neighbour at 14 West Street; retired, grows roses, watches the street from his porch.",
            wants = "Somebody who listens to the end of his stories.",
            carries = "A transistor radio for the ballgame, older than Ace.",
            drink = "Tea", how = "milk, two sugars", usualDay = "Tuesdays (no visits of his own yet: a guest tells Ace his one clue as him).",
            talk = new[] { "My roses won a ribbon in 1989. I mention it." },
            visits = false,
        },
        new Regular
        {
            id = "malcolm", name = "Malcolm", aliases = new[] { "Malcom" },
            who = "Drove the city's buses for thirty years; first through the door every morning.",
            wants = "The usual, without having to say it.",
            carries = "The wind-up wristwatch from his retirement do; it stops whenever he forgets to wind it.",
            drink = "Coffee", how = "as it comes", usualDay = "Every morning, first in.",
            talk = new[] { "Thirty years of early buses. I still wake at five.",
                           "Just the coffee. I know what I like." },
        },
        new Regular
        {
            id = "priya", name = "Priya",
            who = "A night nurse at the hospital up the hill; comes in when her shift ends.",
            wants = "A quiet corner, and a phone that lasts a twelve-hour shift.",
            carries = "A phone in a cracked case, full of her mother's voice notes.",
            drink = "Tea", how = "strong", usualDay = "After her night shifts: Tuesdays and Thursdays, early.",
            talk = new[] { "Twelve-hour shift. My feet have filed a complaint.",
                           "Tea after nights. Coffee would keep me up till Thursday." },
        },
        new Regular
        {
            id = "valerie", name = "Valerie",
            who = "Sells houses in the district; three phones, one espresso, no time.",
            wants = "Everything working before her two o'clock showing.",
            carries = "A key ring the size of a fist, and a tablet that won't hold a charge.",
            drink = "Espresso", how = "a single, standing up", usualDay = "Weekdays at lunch, in a hurry.",
            talk = new[] { "Showing at two. Smile, Valerie. Smile.",
                           "One espresso, one decision. That's the job." },
        },
        new Regular
        {
            id = "deshawn", name = "Deshawn",
            who = "Delivers food on a bike between classes; his phone is his boss.",
            wants = "His phone back fast: every minute offline is a delivery he doesn't get.",
            carries = "A bike helmet, and a phone mount held on with tape.",
            drink = "Americano", how = "large", usualDay = "Any day, between deliveries.",
            talk = new[] { "Eleven deliveries before lunch. That hill hates me.",
                           "When my phone dies, I'm fired till it charges." },
        },
        new Regular
        {
            id = "nina", name = "Nina",
            who = "Teaches art at the school round the corner; sketches whoever sits still.",
            wants = "A warm drink and a face to draw.",
            carries = "A sketchbook, and a little speaker that only plays one song.",
            drink = "Hot Chocolate", how = "extra hot", usualDay = "Wednesdays, after school.",
            talk = new[] { "I'm sketching everyone in here. Hold still a second.",
                           "Hot chocolate is a food group. I checked." },
        },
        new Regular
        {
            id = "omar", name = "Omar",
            who = "Runs the hardware shop across the road; fixes everyone's things but his own.",
            wants = "Somebody else to fix his things, for once.",
            carries = "The shop's radio, held together with his own tape.",
            drink = "Espresso", how = "a double", usualDay = "Every weekday, before he opens at eight.",
            talk = new[] { "I sell hammers all day. Never touch one at home.",
                           "Double espresso. Then I open the shop." },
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

    // ---------- everyone else at a table: small talk by who they are today ----------
    //
    // A guest who isn't on the list says one of their kind's lines: a laptop worker, one of a pair, or by their mood (their
    // movement profile: Relaxed, Hurried, Shy, Social, Distracted); a walk-in who stays for a drink, by their character (the
    // café's five: Cheerful, Impatient, Chatty, Rushed, Sentimental). The same rules as the regulars' lines. PLACEHOLDER COPY.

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
        ["Shy"] = new[] { "Oh! Hi. I'm just... having a coffee." },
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

    // ---------- the rules (shared by the checks) ----------

    /// <summary>A line at a table: at most this many words (the bubble's budget, as NotebookEntries.GossipLineWords).</summary>
    public const int TalkWords = 10;
    /// <summary>...and aims for this many characters (dialogue's 90; never over 150).</summary>
    public const int TalkAim = 90;
    public const int LineLimit = 150;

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
        int words = Words(line);
        if (words > TalkWords) return $"{words} words (at most {TalkWords})";
        if (line.Length > TalkAim) return $"{line.Length} characters (aim for {TalkAim})";
        string lower = line.ToLowerInvariant();
        foreach (string never in NeverSaid)
            if (lower.IndexOf(never, StringComparison.Ordinal) >= 0) return $"it says \"{never}\" (small talk is about the speaker)";
        return "";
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
