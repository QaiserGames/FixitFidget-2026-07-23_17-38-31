#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE GATHER OF LINES (Round 5, 7 Nov 2026; Builder K, "The people": the lab "the gather of lines (<= 150 characters)")
//
// Every line the café's people can say, in one file, held to the words rule ("dialogue aims for 90 characters, never over 150"):
// the walk-ins' (the scene's CustomerSpawner), the regulars' profiles, the regulars' list and the kinds' small talk (Regulars, new
// this round, PLACEHOLDER COPY), E's small talk and the day's gossip lines (NotebookEntries), and the placeholder drink orders.
// The plate (S, Round 5) shows any line up to 150 characters whole; DialogueRuleChecks holds the same limit for the dialogue's
// own rules. Here:
//   * a line over 150 characters fails, and is named;
//   * a line over 90 is listed (the aim), not failed;
//   * the small talk this round added (the regulars' and the kinds') keeps its own rules: at most 10 words (the bubble's budget,
//     NotebookEntries.GossipLineWords), about the speaker, never a fact for the night's notebook (Regulars.TalkFault);
//   * Round 6 (8 Nov 2026; his call 6, the cards): a card's greetings, reactions and thread beats keep the dialogue's 150 and never
//     name the night's people (Regulars.CardFault); Malcolm's and Nina's cards are complete (every field); Walter's clue is said as
//     himself (no "Walter, Grace's neighbour." prefix) and he visits; the guests' dealt names are nobody's on the list;
//   * Round 6 fix C2 (8 Nov 2026, after run 1: Dev said his kind's one line three times in 6 s, "Oh! Hi. I'm just... having a
//     coffee."): no line said in the bubble trails off in a "..." (Regulars.TrailsOff, in TalkFault and CardFault); E's eight are
//     held to the small talk's rules now that they stand behind every short pool; and every pool a person can draw from (a card
//     with no kind, a kind with no card, a stranger with neither: GuestGossip.Pool) holds at least GuestGossip.LeastLines;
//   * Round 6 fix C3 (8 Nov 2026, after run 2; the director's §6 on 09c: by Grace's head during the hold for quiet, "her 16-word,
//     two-line bubble, about 810 px wide, across the street"): a regular's line said beside them while Ace carries on working
//     (reassured; the reply to the hold for quiet) keeps Regulars.BesideWords (8); a walk-in's reassured line over it is listed
//     (their lines live in his scene, on the CustomerSpawner), not failed;
//   * nobody's lines are empty.
// The gather: Logs/PeoplesLines/lines-<time>.txt (who, where, the line, its characters and words). Read-only: nothing changes.
// Needs the café scene open (the walk-ins live on its CustomerSpawner). Ends "[People's lines] PASS: ..." or "FAILED: ...".
// ---------------------------------------------------------------------------
public static class PeoplesLinesCheck
{
    const string Tag = "[People's lines] ";
    const int Aim = 90;
    const int Limit = DialogueRuleChecks.HardLimit;   // 150

    sealed class Line
    {
        public string who, where, text;
        public bool smallTalk;   // this round's small talk: its own rules too
        public bool card;        // Round 6: a card's other line (a greeting, a reaction, a thread beat): never the night's people (Regulars.CardFault)
        public bool beside;      // Round 6 fix C3: a regular's line said beside them while Ace works (reassured, the quiet reply): Regulars.BesideWords
    }

    [MenuItem("Fixit Fidget/Checks/People's lines (the gather, at most 150 characters)")]
    public static void Run()
    {
        var lines = new List<Line>();
        var failures = new List<string>();
        var notes = new List<string>();
        string file = "";
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
            if (SceneManager.GetActiveScene().path != AcesCafeLayoutSetup.ScenePath)
                throw new InvalidOperationException("Open the café scene (" + AcesCafeLayoutSetup.ScenePath + ") first: the walk-ins' lines live on its CustomerSpawner.");
            CustomerSpawner spawner = Object.FindAnyObjectByType<CustomerSpawner>(FindObjectsInactive.Include);
            if (spawner == null) throw new InvalidOperationException("The café scene has no CustomerSpawner.");

            Gather(lines, spawner, notes);
            foreach (Line l in lines)
            {
                int n = (l.text ?? "").Length;
                if (n == 0) failures.Add($"{l.who}, {l.where}: an empty line");
                else if (n > Limit) failures.Add($"{l.who}, {l.where}: {n} characters (over {Limit}): \"{l.text}\"");
                // Round 6 fix C3: beside the person while Ace works, at most eight words (Grace's reassured line was 14 in 09c).
                int besideWords = Regulars.Words(l.text);
                if (l.beside && besideWords > Regulars.BesideWords)
                    failures.Add($"{l.who}, {l.where}: {besideWords} words beside them while Ace works (at most {Regulars.BesideWords}): \"{l.text}\"");
                else if (!l.beside && l.where == Reassured && besideWords > Regulars.BesideWords)
                    notes.Add($"Listed, not failed: {l.who}, {l.where}: {besideWords} words (a regular's keep {Regulars.BesideWords}): \"{l.text}\"");
                if (!l.smallTalk && !l.card) continue;
                string fault = l.smallTalk ? Regulars.TalkFault(l.text) : Regulars.CardFault(l.text, Regulars.SaidInTheBubble(l.where));   // its words, its length, its subject
                if (!string.IsNullOrEmpty(fault)) failures.Add($"{l.who}, {l.where}: {fault}: \"{l.text}\"");
            }
            // Round 6: the two full cards (Malcolm, Nina) have every field; the clue's line is nobody's introduction.
            foreach (string full in new[] { "malcolm", "nina" })
            {
                Regulars.Regular r = Regulars.ById(full);
                bool complete = r != null && r.greetings.Length == 3 && r.talk.Length == 8 && r.thread.Length >= 3 && r.thread.Length <= 5
                    && !string.IsNullOrWhiteSpace(r.rightDrink) && !string.IsNullOrWhiteSpace(r.wrongDrink) && !string.IsNullOrWhiteSpace(r.longWait)
                    && !string.IsNullOrWhiteSpace(r.repairWell) && !string.IsNullOrWhiteSpace(r.repairBadly)
                    && !string.IsNullOrWhiteSpace(r.who) && !string.IsNullOrWhiteSpace(r.carries) && !string.IsNullOrWhiteSpace(r.drink)
                    && !string.IsNullOrWhiteSpace(r.table) && !string.IsNullOrWhiteSpace(r.routine) && !string.IsNullOrWhiteSpace(r.voice) && !string.IsNullOrWhiteSpace(r.knows);
                if (!complete) failures.Add($"{full}: the full card is missing a field (3 greetings, 8 small talk, 5 reactions, a 3-5 beat thread, who/carries/drink/table/routine/voice/knows)");
            }
            NotebookEntries.Gossip cups = NotebookEntries.GossipFor(NotebookEntries.GossipGraceCups);
            if (cups == null || cups.line.StartsWith(NotebookEntries.GraceNeighbourName, StringComparison.Ordinal) || !NotebookEntries.IsDealt(cups))
                failures.Add("Walter's clue: said as himself, with no introduction, and dealt (NotebookEntries.IsDealt)");
            Regulars.Regular walter = Regulars.ById(NotebookEntries.GraceNeighbourId);
            if (walter == null || !walter.visits) failures.Add("Walter's card says he visits (Round 6: NeighbourSteps brings him in on Day 2)");
            // Round 6: the names dealt to nameless guests are nobody's on the list, never Walter's, and no two the same.
            var guestNames = Regulars.GuestNamesWomen.Concat(Regulars.GuestNamesMen).ToList();
            foreach (string guestName in guestNames)
                if (Regulars.ByName(guestName) != null || string.Equals(guestName, NotebookEntries.GraceNeighbourName, StringComparison.OrdinalIgnoreCase))
                    failures.Add($"a guest's name \"{guestName}\" is a regular's or Walter's (Regulars.GuestNames)");
            if (guestNames.Distinct(StringComparer.OrdinalIgnoreCase).Count() != guestNames.Count) failures.Add("a guest's name is listed twice (Regulars.GuestNames)");
            notes.Add($"Guests' names: {guestNames.Count} ({Regulars.GuestNamesWomen.Length} women's, {Regulars.GuestNamesMen.Length} men's).");
            // Round 6 fix C2: nobody draws from fewer than LeastLines (each pool at its smallest: a card with no kind's lines, a kind
            // with no card, a stranger with neither), so nobody says one line twice while another is left.
            var pool = new List<(string id, string line)>();
            var smallest = new List<string>();
            foreach (Regulars.Regular r in Regulars.All) Least(r.name + "'s card", r, "", pool, smallest, failures);
            foreach (string kind in Regulars.Kinds) Least("a guest (" + kind + ")", null, kind, pool, smallest, failures);
            Least("a guest with no card and no kind", null, "", pool, smallest, failures);
            notes.Add($"Talk pools at their smallest (at least {GuestGossip.LeastLines} each): {string.Join(", ", smallest)}.");
            file = Write(lines, failures, notes);
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "FAILED: " + e.Message);
            return;
        }
        int over = lines.Count(l => (l.text ?? "").Length > Aim);
        int whoCount = lines.Select(l => l.who).Distinct().Count();
        string summary = $"{lines.Count} lines from {whoCount} speakers gathered ({file}); the longest {lines.Max(l => (l.text ?? "").Length)} characters; " +
                         $"{over} over the {Aim}-character aim (listed in the file)";
        if (failures.Count == 0) Debug.Log(Tag + "PASS: " + summary + "; none over " + Limit + ", the small talk keeps its rules.");
        else Debug.LogError(Tag + $"FAILED: {failures.Count} line(s) break the rules; {summary}.\n" + string.Join("\n", failures.Take(40)));
    }

    static void Gather(List<Line> lines, CustomerSpawner spawner, List<string> notes)
    {
        // The walk-ins (their personalities' lines).
        foreach (CustomerArchetype archetype in DialogueRuleChecks.WalkIns(spawner))
            if (archetype != null) Set(lines, "walk-in " + archetype.archetypeName, archetype.lines);
        // The regulars' profiles.
        foreach (string guid in AssetDatabase.FindAssets("t:CustomerProfile"))
        {
            var profile = AssetDatabase.LoadAssetAtPath<CustomerProfile>(AssetDatabase.GUIDToAssetPath(guid));
            if (profile == null) continue;
            string who = string.IsNullOrEmpty(profile.characterName) ? profile.name : profile.characterName;
            Set(lines, who, profile.lines, true);
            Set(lines, who + " (returning)", profile.returnLines, true);
            Set(lines, who + " (trusted)", profile.warmLines, true);
            if (profile.returnMemoryLines != null)
                foreach (CustomerReturnOutcome outcome in Enum.GetValues(typeof(CustomerReturnOutcome)))
                    Add(lines, who, $"remembering ({outcome})", profile.returnMemoryLines.For(outcome));
            Add(lines, who, "passable hand-back", profile.passableRepairLines);
            Add(lines, who, "rejected hand-back", profile.rejectedRepairLines);
            Add(lines, who, "drink served", profile.drinkCompletedLines);
            Add(lines, who, "story", profile.storyLines);
            Add(lines, who, "asked to let Ace focus", new[] { profile.focusReply }, true);
            Add(lines, who, "remembering the quiet", new[] { profile.focusReturnLine });
            foreach (ConversationTopic topic in profile.topics ?? Array.Empty<ConversationTopic>())
                if (topic != null) Add(lines, who, $"topic {topic.id} (answer)", new[] { topic.answer });
        }
        // The regulars' cards: their small talk (its own rules), and (Round 6) their greetings, reactions and thread beats (the
        // dialogue's 150, never the night's people). PLACEHOLDER COPY.
        foreach (Regulars.Regular r in Regulars.All)
        {
            for (int i = 0; i < r.talk.Length; i++)
                lines.Add(new Line { who = r.name, where = "small talk " + r.TalkId(i), text = r.talk[i], smallTalk = true });
            foreach ((string where, string line) in Regulars.CardLines(r))
                lines.Add(new Line { who = r.name, where = where, text = line, card = true });
        }
        foreach (string kind in Regulars.Kinds)
        {
            IReadOnlyList<string> pool = Regulars.KindTalk(kind);
            for (int i = 0; i < pool.Count; i++)
                lines.Add(new Line { who = "a guest (" + kind + ")", where = "small talk " + Regulars.KindTalkId(kind, i), text = pool[i], smallTalk = true });
        }
        // E's small talk (Round 4, E's): since run 1 (Round 6 fix C2) the shared lines behind every short pool, so the small talk's
        // own rules. The day's gossip: the length rule only (the night's rules check the rest).
        foreach (NotebookEntries.Talk t in NotebookEntries.SmallTalk)
            if (t != null) lines.Add(new Line { who = "a guest (E's small talk)", where = t.id, text = t.line, smallTalk = true });
        foreach (NotebookEntries.Gossip g in NotebookEntries.GossipTable)
            if (g != null) lines.Add(new Line { who = "a guest (gossip about " + g.name + ")", where = g.id, text = g.line });
        foreach (string order in CustomerIdentity.PlaceholderDrinkOrders)
            lines.Add(new Line { who = "a walk-in", where = "placeholder drink order", text = order });
        int regulars = Regulars.All.Count;
        notes.Add($"The regulars' list: {regulars} ({string.Join(", ", Regulars.All.Select(r => r.name + (r.visits ? "" : " (no visits yet)")))}); kinds: {string.Join(", ", Regulars.Kinds)}.");
    }

    // Round 6 fix C2: the pool this person would draw from (GuestGossip.Pool) holds at least LeastLines; noted as "who n".
    static void Least(string who, Regulars.Regular card, string kind, List<(string id, string line)> pool, List<string> smallest, List<string> failures)
    {
        GuestGossip.Pool(card, kind, pool, null);
        smallest.Add($"{who} {pool.Count}");
        if (pool.Count < GuestGossip.LeastLines)
            failures.Add($"{who}: {pool.Count} line(s) to draw from (at least {GuestGossip.LeastLines}: their own, their kind's, the shared ones)");
    }

    // Round 6 fix C3: a regular's (a profile's) reassured line is said beside them while Ace works: the eight-word rule (beside).
    const string Reassured = "reassured";

    static void Set(List<Line> lines, string who, DialogueSet set, bool regular = false)
    {
        if (set == null) return;
        Add(lines, who, "request", set.intake);
        Add(lines, who, "taking it", set.accepted);
        Add(lines, who, "ordering a drink", set.drinkOrder);
        Add(lines, who, "hand-back", set.completed);
        Add(lines, who, "turned away", set.declined);
        Add(lines, who, Reassured, set.reassured, regular);
        Add(lines, who, "storming out", set.stormedOut);
        Add(lines, who, "a drink while waiting", set.orderedDrink);
    }

    // A pool's lines (empty entries are a pool's padding, not a line: left out).
    static void Add(List<Line> lines, string who, string where, IEnumerable<string> pool, bool beside = false)
    {
        if (pool == null) return;
        foreach (string text in pool)
            if (!string.IsNullOrWhiteSpace(text)) lines.Add(new Line { who = who, where = where, text = text, beside = beside });
    }

    static string Write(List<Line> lines, List<string> failures, List<string> notes)
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "PeoplesLines"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "lines-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + ".txt");
        var text = new StringBuilder();
        text.AppendLine($"The people's lines, {DateTime.Now:yyyy-MM-dd HH:mm}: {lines.Count} lines. Aim {Aim} characters, never over {Limit}.");
        foreach (string n in notes) text.AppendLine(n);
        text.AppendLine();
        if (failures.Count > 0)
        {
            text.AppendLine($"---- {failures.Count} line(s) break the rules ----");
            foreach (string f in failures) text.AppendLine(f);
            text.AppendLine();
        }
        var longOnes = lines.Where(l => (l.text ?? "").Length > Aim).OrderByDescending(l => l.text.Length).ToList();
        text.AppendLine($"---- {longOnes.Count} over the aim ({Aim}) ----");
        foreach (Line l in longOnes) text.AppendLine($"{l.text.Length,4}  {l.who}, {l.where}: {l.text}");
        text.AppendLine();
        text.AppendLine("---- every line (characters, words, who, where, the line) ----");
        foreach (Line l in lines)
            text.AppendLine($"{(l.text ?? "").Length,4} {Regulars.Words(l.text),3}  {l.who}, {l.where}: {l.text}");
        File.WriteAllText(path, text.ToString());
        return path;
    }
}
#endif
