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
                if (!l.smallTalk) continue;
                string fault = Regulars.TalkFault(l.text);   // its words, its length, its subject
                if (!string.IsNullOrEmpty(fault)) failures.Add($"{l.who}, {l.where}: {fault}: \"{l.text}\"");
            }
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
            Set(lines, who, profile.lines);
            Set(lines, who + " (returning)", profile.returnLines);
            Set(lines, who + " (trusted)", profile.warmLines);
            if (profile.returnMemoryLines != null)
                foreach (CustomerReturnOutcome outcome in Enum.GetValues(typeof(CustomerReturnOutcome)))
                    Add(lines, who, $"remembering ({outcome})", profile.returnMemoryLines.For(outcome));
            Add(lines, who, "passable hand-back", profile.passableRepairLines);
            Add(lines, who, "rejected hand-back", profile.rejectedRepairLines);
            Add(lines, who, "drink served", profile.drinkCompletedLines);
            Add(lines, who, "story", profile.storyLines);
            Add(lines, who, "asked to let Ace focus", new[] { profile.focusReply });
            Add(lines, who, "remembering the quiet", new[] { profile.focusReturnLine });
            foreach (ConversationTopic topic in profile.topics ?? Array.Empty<ConversationTopic>())
                if (topic != null) Add(lines, who, $"topic {topic.id} (answer)", new[] { topic.answer });
        }
        // The regulars' list and the kinds' small talk (this round's, PLACEHOLDER COPY).
        foreach (Regulars.Regular r in Regulars.All)
            for (int i = 0; i < r.talk.Length; i++)
                lines.Add(new Line { who = r.name, where = "small talk " + r.TalkId(i), text = r.talk[i], smallTalk = true });
        foreach (string kind in Regulars.Kinds)
        {
            IReadOnlyList<string> pool = Regulars.KindTalk(kind);
            for (int i = 0; i < pool.Count; i++)
                lines.Add(new Line { who = "a guest (" + kind + ")", where = "small talk " + Regulars.KindTalkId(kind, i), text = pool[i], smallTalk = true });
        }
        // E's small talk and the day's gossip (Round 4, E's): the length rule only (the night's rules check the rest).
        foreach (NotebookEntries.Talk t in NotebookEntries.SmallTalk)
            if (t != null) lines.Add(new Line { who = "a guest (E's small talk)", where = t.id, text = t.line });
        foreach (NotebookEntries.Gossip g in NotebookEntries.GossipTable)
            if (g != null) lines.Add(new Line { who = "a guest (gossip about " + g.name + ")", where = g.id, text = g.line });
        foreach (string order in CustomerIdentity.PlaceholderDrinkOrders)
            lines.Add(new Line { who = "a walk-in", where = "placeholder drink order", text = order });
        int regulars = Regulars.All.Count;
        notes.Add($"The regulars' list: {regulars} ({string.Join(", ", Regulars.All.Select(r => r.name + (r.visits ? "" : " (no visits yet)")))}); kinds: {string.Join(", ", Regulars.Kinds)}.");
    }

    static void Set(List<Line> lines, string who, DialogueSet set)
    {
        if (set == null) return;
        Add(lines, who, "request", set.intake);
        Add(lines, who, "taking it", set.accepted);
        Add(lines, who, "ordering a drink", set.drinkOrder);
        Add(lines, who, "hand-back", set.completed);
        Add(lines, who, "turned away", set.declined);
        Add(lines, who, "reassured", set.reassured);
        Add(lines, who, "storming out", set.stormedOut);
        Add(lines, who, "a drink while waiting", set.orderedDrink);
    }

    // A pool's lines (empty entries are a pool's padding, not a line: left out).
    static void Add(List<Line> lines, string who, string where, IEnumerable<string> pool)
    {
        if (pool == null) return;
        foreach (string text in pool)
            if (!string.IsNullOrWhiteSpace(text)) lines.Add(new Line { who = who, where = where, text = text });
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
