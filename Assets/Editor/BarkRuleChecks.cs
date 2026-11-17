using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
#endif

// Rule checks for barks (claude/foundation-pass-build-plan.md §5): how long a line stays up, the ambient
// throttle, and the pools. Pure: no scene, no save, no assets. Also compiled by Tests/BarkRules. The
// in-Editor menu (Fixit Fidget > Checks > Bark rules) also checks the Night lines asset: ids, speakers,
// scenes, blank lines, and the 60-character writing rule (a warning, not a failure). Since 6 Oct, Ace's replies
// too: each choice in a held scene, after one of its lines, both replies Ace's lines (32 characters for a chip:
// a warning), the lines said back there, the warmth small; and the scenes the man at the bins plays (LodgerStory).
// Session 3: every favour's ask (and its warm one), its line to say again, its return and the lines things happen on;
// a night off and a night with nothing yet; his cold, verdict and visit pools; Ace's line for each favour.
// Playtest 3 (6 Oct 2026, claude/playtest-3-notes-and-plan.md §5): the word budget (WordBudget) is a failure, not a warning:
// a pool line over 7 words, a scene line over 10, a scene with more than 5 of its speaker's lines (the deal 8), the hold
// line in the gnome's return.
// Playtest 4 (10 Oct 2026): the deal's sibling for a night Grace's visit went wrong (LodgerStory.DealSceneLetDown) keeps the
// deal's budget, and is the deal with "Grace likes you." swapped for "Grace walked out." and nothing else (LetDownProblem).
public static class BarkRuleChecks
{
#if UNITY_EDITOR
    [MenuItem("Fixit Fidget/Checks/Bark rules")]
    public static void Run()
    {
        try
        {
            int count = RunAll();
            var warnings = new List<string>();
            int asset = CheckNightLines(warnings);
            string tail = warnings.Count == 0 ? "" : "\n" + warnings.Count + " warning(s):\n  " + string.Join("\n  ", warnings);
            Debug.Log("[Bark rules] PASS: " + count + " rule assertions, " + asset + " Night lines assertions. No scene, save or asset changes." + tail);
        }
        catch (Exception e)
        {
            Debug.LogError("[Bark rules] FAILED: " + e.Message + "\n" + e);
        }
    }

    // The Night lines asset (Resources/Night lines): every id unique, every line's speaker known, every scene's
    // lines there, nothing blank; lines over the writing rule are listed as warnings.
    static int CheckNightLines(List<string> warnings)
    {
        int n = 0;
        void Check(bool ok, string why) { n++; if (!ok) throw new InvalidOperationException(why); }
        NightLines lines = Resources.Load<NightLines>(NightLines.ResourceName);
        Check(lines != null, "The Night lines asset is in Resources (Fixit Fidget > Night > Barks 1 makes it).");
        var speakers = new HashSet<string>(StringComparer.Ordinal);
        foreach (NightLines.Speaker s in lines.speakers)
        {
            Check(s != null && !string.IsNullOrWhiteSpace(s.id), "Every speaker has an id.");
            Check(speakers.Add(s.id), $"Speaker '{s.id}' is listed once.");
            Check(s.colour.a > .5f, $"Speaker '{s.id}' has a colour you can see (alpha over 0.5).");
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (NightLines.Line l in lines.lines)
        {
            Check(l != null && !string.IsNullOrWhiteSpace(l.id), "Every line has an id.");
            Check(ids.Add(l.id), $"Line '{l.id}' is listed once.");
            Check(speakers.Contains(l.speaker), $"Line '{l.id}': its speaker '{l.speaker}' is a known speaker.");
            Check(!string.IsNullOrWhiteSpace(l.text), $"Line '{l.id}' isn't blank.");
            Check(!string.IsNullOrWhiteSpace(l.situation), $"Line '{l.id}' has a situation.");
            if (l.text.Length > BarkRules.LengthRule)
                warnings.Add($"'{l.id}' is {l.text.Length} characters (the rule is {BarkRules.LengthRule}): \"{l.text}\"");
            Check(!WordBudget.Over(l.text, WordBudget.SceneLine), $"Line '{l.id}' keeps to the budget: {WordBudget.Report(l.text, WordBudget.SceneLine)}: \"{l.text}\"");
        }
        // A pool line (one the world says on its own: its situation isn't a scene) is a bark: 7 words. Ace's lines of the
        // night (ace.night) are said once each, like a scene's.
        foreach (NightLines.Line l in lines.lines)
            if (l != null && lines.FindScene(l.situation) == null && l.situation != "ace.night")
                Check(!WordBudget.Over(l.text, WordBudget.Bark), $"Bark '{l.id}' keeps to the budget: {WordBudget.Report(l.text, WordBudget.Bark)}: \"{l.text}\"");
        var scenes = new HashSet<string>(StringComparer.Ordinal);
        foreach (NightLines.Scene s in lines.scenes)
        {
            Check(s != null && !string.IsNullOrWhiteSpace(s.id), "Every scene has an id.");
            Check(scenes.Add(s.id), $"Scene '{s.id}' is listed once.");
            Check(s.lines != null && s.lines.Length > 0, $"Scene '{s.id}' has lines.");
            foreach (string id in s.lines) Check(ids.Contains(id), $"Scene '{s.id}': its line '{id}' is in the asset.");
            int most = s.id == LodgerStory.DealScene || s.id == LodgerStory.DealSceneLetDown ? WordBudget.Deal : WordBudget.Scene;
            Check(s.lines.Length <= most, $"Scene '{s.id}' has {s.lines.Length} lines (the rule is {most}; Ace's replies aren't counted).");
            foreach (NightLines.Choice c in s.choices ?? Array.Empty<NightLines.Choice>())
            {
                Check(c != null && Array.IndexOf(s.lines, c.after) >= 0, $"Scene '{s.id}': a choice comes after one of its own lines ('{c?.after}').");
                Check(s.holdAce, $"Scene '{s.id}': a scene with a choice holds Ace (only a held scene waits for the reply).");
                foreach (NightLines.Reply r in new[] { c.first, c.second })
                {
                    NightLines.Line said = lines.FindLine(r?.line);
                    Check(said != null && said.speaker == "ace", $"Scene '{s.id}', after '{c.after}': each reply is one of Ace's lines ('{r?.line}').");
                    Check(string.IsNullOrEmpty(r.answer) || ids.Contains(r.answer), $"Scene '{s.id}', after '{c.after}': the line said back ('{r.answer}') is in the asset.");
                    Check(Math.Abs(r.warmth) <= 2, $"Scene '{s.id}', after '{c.after}': a reply moves his warmth by 2 at most.");
                    if (said.text.Length > NightLines.ReplyRule)
                        warnings.Add($"Reply '{said.id}' is {said.text.Length} characters (a chip holds {NightLines.ReplyRule}): \"{said.text}\"");
                }
            }
        }
        // The man at the bins plays these, and does things on these lines (LodgerStory).
        Check(scenes.Contains(LodgerStory.DealScene) && scenes.Contains(LodgerStory.ReturnScene), "The deal and the return are scenes in the asset (Barks 1 adds them).");
        Check(Array.IndexOf(lines.FindScene(LodgerStory.DealScene).lines, LodgerStory.HandOverLine) >= 0, "The deal says the line on which the notebook changes hands.");
        // Playtest 4: on a night Grace's visit went wrong the deal plays its sibling, which may differ from it in one line only.
        string letDown = LetDownProblem(lines);
        Check(letDown.Length == 0, "The deal's sibling for a night Grace's visit went wrong is the deal with one line swapped: " + letDown);
        if (scenes.Contains(LodgerStory.DealSceneLetDown))
        {
            NightLines.Line walkedOut = lines.FindLine(LodgerStory.GraceWalkedOutLine);
            Check(walkedOut != null && walkedOut.speaker == LodgerStory.SpeakerId,
                $"The deal's sibling says '{LodgerStory.GraceWalkedOutLine}', the man's line (Fixit Fidget › Playtest 4 › Content › 3 adds it).");
        }
        foreach (string id in new[] { LodgerStory.TakesItLine, LodgerStory.TurnsItLine, LodgerStory.LessonLine, LodgerStory.PageLine, LodgerStory.HoldLine })
            Check(Array.IndexOf(lines.FindScene(LodgerStory.ReturnScene).lines, id) >= 0, $"The return says '{id}' (what he does happens on it).");
        string[] gnomeReturn = lines.FindScene(LodgerStory.ReturnScene).lines;
        Check(gnomeReturn[gnomeReturn.Length - 1] == LodgerStory.HoldLine, "The hold is the return's last line.");
        foreach (string pool in new[] { LodgerStory.Waiting, LodgerStory.Beckon, LodgerStory.Done, LodgerStory.Cold,
                     LodgerStory.VerdictHeld, LodgerStory.VerdictCracked, LodgerStory.VerdictQuiet, LodgerStory.VerdictFlinched,
                     LodgerStory.Visit, LodgerStory.VisitWarm, LodgerStory.VisitCold })
            Check(lines.Pool(LodgerStory.SpeakerId, pool).Count > 0, $"He has lines for '{pool}'.");
        Check(ids.Contains(LodgerStory.AceNightZero) && ids.Contains(LodgerStory.AceNightOne), "Ace's lines of Nights 0 and 1 are in the asset.");
        foreach (string scene in new[] { LodgerStory.OffScene, LodgerStory.WaitScene })
            Check(scenes.Contains(scene) && lines.FindScene(scene).holdAce, $"'{scene}' is a scene that holds Ace (it plays at the bins).");
        // Each favour he can ask for in the game: its ask, the line said again, the return.
        foreach (LodgerStory.Favour f in LodgerStory.Favours)
        {
            if (NightThings.Find(f.id) == null) continue;   // not a thing in the game yet (since 16 Nov 2026 all three are)
            Check(ids.Contains(f.remind), $"Favour '{f.id}': the line he says again after a skip ('{f.remind}') is in the asset.");
            Check(ids.Contains(f.aceLine), $"Favour '{f.id}': Ace's line on taking it ('{f.aceLine}') is in the asset.");
            foreach (string ask in new[] { f.ask, f.askWarm })
            {
                if (string.IsNullOrEmpty(ask)) continue;
                NightLines.Scene asked = lines.FindScene(ask);
                Check(asked != null && asked.holdAce && asked.choices != null && asked.choices.Length > 0,
                    $"Favour '{f.id}': its ask '{ask}' is a held scene where Ace answers.");
                Check(string.IsNullOrEmpty(f.firstLine) || Array.IndexOf(asked.lines, f.firstLine) >= 0,
                    $"Favour '{f.id}': its ask '{ask}' says '{f.firstLine}' (Ace hears of the thing on it).");
            }
            NightLines.Scene back = lines.FindScene(f.returnScene);
            Check(back != null && back.holdAce && back.choices != null && back.choices.Length > 0, $"Favour '{f.id}': its return '{f.returnScene}' is a held scene where Ace answers.");
            // The page's line only while the favour pays its page (the cups' waits for her photos: the scene says no line for it).
            bool pageLive = string.IsNullOrEmpty(f.pageNeeds) || NightThings.Find(f.pageNeeds) != null;
            foreach (string id in new[] { f.takes, f.sets, f.lesson, pageLive ? f.page : "" })
                if (!string.IsNullOrEmpty(id))
                    Check(Array.IndexOf(back.lines, id) >= 0, $"Favour '{f.id}': its return says '{id}' (what he does happens on it).");
            if (!pageLive && !string.IsNullOrEmpty(f.page))
                Check(Array.IndexOf(back.lines, f.page) < 0, $"Favour '{f.id}': its return doesn't promise a page ('{f.page}') while what it's about isn't in the game.");
        }
        return n;
    }

    /// <summary>
    /// "" when the deal's sibling for a night Grace's visit went wrong (LodgerStory.DealSceneLetDown) is the deal with
    /// LodgerStory.GraceLine swapped for GraceWalkedOutLine and nothing else (same lines otherwise, same hold, same choices), or
    /// when there is no sibling; otherwise what differs. Reads the arrays, not the index: a step may have just changed them.
    /// </summary>
    public static string LetDownProblem(NightLines lines)
    {
        if (lines == null || lines.scenes == null) return "";
        NightLines.Scene deal = null, sibling = null;
        foreach (NightLines.Scene s in lines.scenes)
        {
            if (s == null) continue;
            if (s.id == LodgerStory.DealScene && deal == null) deal = s;
            else if (s.id == LodgerStory.DealSceneLetDown && sibling == null) sibling = s;
        }
        if (sibling == null) return "";
        const string Fix = " (Fixit Fidget › Playtest 4 › Content › 3 copies the deal again)";
        if (deal == null) return $"'{LodgerStory.DealSceneLetDown}' is in the asset but the deal isn't";
        string[] a = deal.lines ?? Array.Empty<string>(), b = sibling.lines ?? Array.Empty<string>();
        if (a.Length != b.Length) return $"'{sibling.id}' has {b.Length} lines, the deal {a.Length}" + Fix;
        int swapped = 0;
        for (int i = 0; i < a.Length; i++)
        {
            if (b[i] == LetDownId(a[i]))
            {
                if (a[i] != b[i]) swapped++;
                continue;
            }
            return $"'{sibling.id}' line {i + 1} is '{b[i]}' where the deal says '{a[i]}'" + Fix;
        }
        if (swapped != 1) return $"'{sibling.id}' differs from the deal in {swapped} lines, not in '{LodgerStory.GraceLine}' alone" + Fix;
        if (sibling.holdAce != deal.holdAce) return $"'{sibling.id}' {(sibling.holdAce ? "holds" : "doesn't hold")} Ace and the deal {(deal.holdAce ? "does" : "doesn't")}" + Fix;
        NightLines.Choice[] x = deal.choices ?? Array.Empty<NightLines.Choice>(), y = sibling.choices ?? Array.Empty<NightLines.Choice>();
        if (x.Length != y.Length) return $"'{sibling.id}' has {y.Length} choices, the deal {x.Length}" + Fix;
        for (int i = 0; i < x.Length; i++)
            if (x[i] == null || y[i] == null || y[i].after != LetDownId(x[i].after) || !SameReply(x[i].first, y[i].first) || !SameReply(x[i].second, y[i].second))
                return $"'{sibling.id}' choice {i + 1} isn't the deal's" + Fix;
        return "";
    }

    // A deal line's id in its sibling: the same, but Grace's line is the one that says she walked out.
    static string LetDownId(string id) => id == LodgerStory.GraceLine ? LodgerStory.GraceWalkedOutLine : id;

    static bool SameReply(NightLines.Reply a, NightLines.Reply b) =>
        a != null && b != null && a.line == b.line && a.answer == b.answer && a.warmth == b.warmth;
#endif

    public static int RunAll()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }

        // ---------- how long a line stays up (the conversation's reading time) ----------
        var rules = new BarkRules(7);
        Check(Math.Abs(rules.ReadingSeconds("Hm?") - 2.5f) < 1e-4f, "A very short line still stays up 2.5 s (playtest 7: it was 1.4).");
        Check(Math.Abs(rules.ReadingSeconds(new string('x', 200)) - 4.5f) < 1e-4f, "A long line stays up at most 4.5 s.");
        const string Gnome = "There's a gnome on the corner step. Bring it to me.";   // 51 characters
        float mid = rules.ReadingSeconds(Gnome);
        Check(Math.Abs(mid - (.6f + Gnome.Length / 18f)) < 1e-3f && Gnome.Length == 51, "In between, 0.6 s plus 1/18 s a character.");
        Check(Math.Abs(rules.ReadingSeconds(null) - 2.5f) < 1e-4f && Math.Abs(rules.ReadingSeconds("") - 2.5f) < 1e-4f, "No text is the shortest time, not an error.");

        // ---------- the ambient throttle ----------
        rules = new BarkRules(7) { speakerCooldown = 20f, globalGap = 4f };
        Check(rules.MayAmbient("lodger", 0f, false), "Nobody has spoken: the first ambient line may start.");
        Check(!rules.MayAmbient("lodger", 0f, true), "Never while a scene plays.");
        Check(!rules.MayAmbient("", 0f, false) && !rules.MayAmbient(null, 0f, false), "A line needs a speaker.");
        rules.SaidAmbient("lodger", 0f);
        Check(!rules.MayAmbient("neighbour", 3.9f, false), "Anyone waits the global gap (4 s) after an ambient line.");
        Check(rules.MayAmbient("neighbour", 4f, false), "Someone else may speak once the gap is over.");
        Check(!rules.MayAmbient("lodger", 19.9f, false), "The same speaker waits their cooldown (20 s).");
        Check(rules.MayAmbient("lodger", 20f, false), "Then they may speak again.");
        Check(Math.Abs(rules.Wait("lodger", 5f) - 15f) < 1e-4f, "Wait says how long a speaker has left (15 s at 5 s).");
        Check(Math.Abs(rules.Wait("neighbour", 1f) - 3f) < 1e-4f, "Wait says the global gap for anyone else (3 s at 1 s).");
        Check(rules.Wait("neighbour", 10f) == 0f, "Nothing to wait: 0.");
        rules.SaidAmbient("neighbour", 10f);
        Check(!rules.MayAmbient("lodger", 12f, false) && rules.MayAmbient("lodger", 20f, false), "Each speaker's cooldown and the global gap apply together.");
        rules.Reset();
        Check(rules.MayAmbient("neighbour", 10.5f, false), "A reset forgets every gap.");

        // ---------- the pools: every line once before any repeats, never twice in a row ----------
        rules = new BarkRules(11);
        Check(rules.Next("lodger/cold", 0) == -1 && rules.Next(null, 3) == -1, "An empty pool has no next line.");
        Check(rules.Next("lodger/one", 1) == 0 && rules.Next("lodger/one", 1) == 0, "A pool of one says its line every time.");
        int previous = -1;
        for (int round = 0; round < 40; round++)
        {
            var seen = new HashSet<int>();
            for (int k = 0; k < 4; k++)
            {
                int i = rules.Next("lodger/waiting", 4);
                Check(i >= 0 && i < 4, "A pool's next line is one of its lines.");
                Check(seen.Add(i), "Within a round, no line repeats.");
                Check(i != previous, "Never the same line twice in a row, across rounds too.");
                previous = i;
            }
        }
        // A pool whose size changed starts a new round with the new size.
        var after = new HashSet<int>();
        for (int k = 0; k < 6; k++) after.Add(rules.Next("lodger/waiting", 6));
        Check(after.Count == 6, "A pool that grew starts a new round with every line in it.");
        // Two pools keep their own rounds.
        var a = new HashSet<int>();
        var b = new HashSet<int>();
        for (int k = 0; k < 3; k++) { a.Add(rules.Next("grace/notice", 3)); b.Add(rules.Next("neighbour/window", 3)); }
        Check(a.Count == 3 && b.Count == 3, "Each pool keeps its own round.");

        // ---------- the writing rule, and the word budget ----------
        Check(BarkRules.LengthRule == 60, "The writing rule is 60 characters a line (two lines on screen).");
        Check(WordBudget.Words("You didn't see me.") == 4 && WordBudget.Words("  Hm?  ") == 1 && WordBudget.Words("") == 0 && WordBudget.Words(null) == 0
              && WordBudget.Words("a\nb\tc d") == 4 && WordBudget.Words("5 reviews today  ·  +8 reputation") == 5 && WordBudget.Words("More  ›") == 1
              && WordBudget.Words("— · ›") == 0, "Words are runs between white space with a letter or a digit in them.");
        Check(WordBudget.Over("one two three four five six seven eight", WordBudget.Bark) && !WordBudget.Over("one two three four five six seven", WordBudget.Bark),
            "A bark is at most 7 words.");
        Check(WordBudget.Bark == 7 && WordBudget.SceneLine == 10 && WordBudget.Scene == 5 && WordBudget.Deal == 8 && WordBudget.Note == 12
              && WordBudget.Page == 12 && WordBudget.ClosingScreen == 40, "The budget: 7 a bark, 10 a scene line, 5 lines a scene (the deal 8), 12 a note or a page, 40 the closing screen.");
        Check(WordBudget.Report("one two", 7) == "2 words (the rule is 7)" && WordBudget.Report("one", 7) == "1 word (the rule is 7)", "A report reads plainly.");
        return count;
    }
}
