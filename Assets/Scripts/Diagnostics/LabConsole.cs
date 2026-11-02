using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE LAB RULE: A CONSOLE WARNING FAILS A LAB (1 Nov 2026, Round 0)
//
// His playtest of 1 Nov logged one warning, twice, at the bench ("BoxCollider does not support negative scale or size", on
// Tool_Cloth and Tool_Brush), and no lab had ever failed on it: the labs counted errors only, so a warning could sit in every
// run unread. Now a lab hears every warning and every error logged while it runs, from any thread (the physics engine writes
// its own notes), and fails at the end with the list. Only the engine's own notes that say nothing about the game pass
// (EngineNotes: URP fitting shadow maps into its atlas, the editor's account and licence chatter, which can land mid-run).
// Our own scripts' warnings and Unity's physics warnings fail.
//
// Why it is built this way:
// - It can't flood the console: the listener never logs anything itself, and keeps at most MaxKinds different lines (each
//   with its count); the rest only add to a count.
// - It can't stop a lab mid-run: the listener catches anything it might throw, changes nothing in the game, and the verdict
//   is one check line at the end (Verdict), never a failure in the middle of a step.
// - One switch turns it off for every lab: Fixit Fidget › Checks › Lab rule - a warning fails a lab (a tick in the menu;
//   RuleOn, kept in PlayerPrefs as the labs' own requests are, so the lab queue and every lab read the same). Off, warnings
//   are still counted and listed in each report, and the report says the rule was off; errors always fail, as before.
//   A lab that provokes a warning on purpose (FurnitureSaveCheck's save with an unknown kind) turns its own WarningsFail off
//   around that step.
// - The lab's own lines (they start with its tag) are never held against it, as before for errors.
//
// Used by PlayLab (so by every lab built on it) and by the night labs with a report of their own (GraceAtHomeCheck,
// NightTwoCheck). There is no shared helper for the edit-mode checks; any of them can make one of these too.
// ---------------------------------------------------------------------------
public sealed class LabConsole : IDisposable
{
    /// <summary>
    /// The engine's own notes, matched anywhere in the first line: they pass. Kept short on purpose; a game script's
    /// warning, a physics warning or a missing-glyph warning is never one of these.
    /// </summary>
    public static readonly string[] EngineNotes =
    {
        "Reduced additional punctual light shadows resolution",   // URP: Grace's two shadowed lamps at night (1 Nov's Editor.log)
        "Unity Connect",                                          // "Unknown Unity Connect error (400) ..." (the editor's account)
        "Project ID request failed",                              // the same, a line before it
        "[Licensing::",                                           // the editor's licensing client
        "services.unity.com",                                     // the editor's own web requests
        "Curl error",                                             // ...and their time-outs (Package Manager, analytics)
    };

    /// <summary>The one switch's PlayerPrefs key (RuleOn).</summary>
    public const string RuleKey = "FixitFidget.LabRule.WarningsFail";

    /// <summary>
    /// THE ONE SWITCH for every lab: on (as made), a warning logged while a lab runs fails it; off, warnings are only counted
    /// (an error still fails). Read as each lab begins (on the main thread). Fixit Fidget › Checks › Lab rule (LabRuleSteps).
    /// </summary>
    public static bool RuleOn
    {
        get { try { return PlayerPrefs.GetInt(RuleKey, 1) != 0; } catch (Exception) { return true; } }
        set { PlayerPrefs.SetInt(RuleKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// <summary>At most this many different lines are kept (each with its count); the rest only count.</summary>
    public const int MaxKinds = 40;
    /// <summary>How many of them the verdict's one line names (the report lists them all).</summary>
    public const int Named = 6;
    const int LineLength = 140;

    readonly string ownTag;
    readonly object gate = new object();
    readonly Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
    readonly List<string> order = new List<string>();
    int errors, warnings, excused, engineNotes, unkept;
    volatile bool warningsFail = true;
    readonly bool ruleOn;
    bool listening;

    /// <param name="tag">The lab's own tag ("[Stations check]"): its own lines are never held against it.</param>
    public LabConsole(string tag)
    {
        ownTag = tag ?? "";
        ruleOn = RuleOn;
        Application.logMessageReceivedThreaded += Heard;
        listening = true;
    }

    public void Dispose()
    {
        if (!listening) return;
        listening = false;
        Application.logMessageReceivedThreaded -= Heard;
    }

    /// <summary>This lab's own switch, for a step that provokes a warning on purpose. True (as made): a warning fails the lab
    /// (while the one switch, RuleOn, is on). False: warnings are only counted (an error still fails).</summary>
    public bool WarningsFail { get => warningsFail; set => warningsFail = value; }
    /// <summary>The one switch (RuleOn) as this lab began.</summary>
    public bool RuleWasOn => ruleOn;

    /// <summary>Errors, exceptions and failed asserts heard (the lab's own lines and the engine's notes aside).</summary>
    public int Errors { get { lock (gate) return errors; } }
    /// <summary>Warnings heard while the rule was on (the lab's own lines and the engine's notes aside).</summary>
    public int Warnings { get { lock (gate) return warnings; } }
    /// <summary>Warnings heard while the rule was off (for every lab, or the lab's own step): listed, not failed.</summary>
    public int Excused { get { lock (gate) return excused; } }
    /// <summary>The engine's notes heard (they pass).</summary>
    public int EngineNotesHeard { get { lock (gate) return engineNotes; } }
    /// <summary>Nothing that fails a lab was heard.</summary>
    public bool Clean { get { lock (gate) return errors == 0 && warnings == 0; } }

    // Called on whichever thread logged (Application.logMessageReceivedThreaded): no Unity calls here, and nothing logged.
    void Heard(string message, string stack, LogType type)
    {
        try
        {
            if (type == LogType.Log) return;
            string line = FirstLine(message);
            if (ownTag.Length > 0 && line.StartsWith(ownTag, StringComparison.Ordinal)) return;
            bool error = type != LogType.Warning;   // Error, Exception, Assert
            lock (gate)
            {
                if (IsEngineNote(line)) { engineNotes++; return; }
                // A warning while the rule is off (for every lab, or this lab's step) is still listed; it only doesn't fail.
                bool excuse = !error && !(ruleOn && warningsFail);
                if (excuse) excused++;
                else if (error) errors++;
                else warnings++;
                string key = (error ? "error: " : excuse ? "warning (the rule off, not failed): " : "warning: ") + line;
                if (counts.TryGetValue(key, out int n)) counts[key] = n + 1;
                else if (counts.Count < MaxKinds) { counts[key] = 1; order.Add(key); }
                else unkept++;
            }
        }
        catch (Exception) { }   // a listener that threw would be logged, and heard again
    }

    public static bool IsEngineNote(string line)
    {
        if (string.IsNullOrEmpty(line)) return false;
        foreach (string note in EngineNotes)
            if (line.IndexOf(note, StringComparison.Ordinal) >= 0) return true;
        return false;
    }

    static string FirstLine(string message)
    {
        string line = (message ?? "").Split('\n')[0].Trim();
        return line.Length <= LineLength ? line : line.Substring(0, LineLength - 3) + "...";
    }

    /// <summary>
    /// The lab's last check, in one line: "nothing logged a warning or an error while the check ran (0)", or how many and the
    /// first few different lines, each with its count.
    /// </summary>
    public string Verdict()
    {
        lock (gate)
        {
            string off = ruleOn ? "" : " [the lab rule is off for every lab: Fixit Fidget › Checks › Lab rule]";
            if (errors == 0 && warnings == 0)
                return (ruleOn ? "nothing logged a warning or an error while the check ran (0" : "nothing logged an error while the check ran (0") +
                       (excused > 0 ? $"; {Count(excused, "warning")} while the rule was off, listed below" : "") + ")" + off;
            var text = new StringBuilder();
            text.Append(Count(warnings, "warning")).Append(" and ").Append(Count(errors, "error"))
                .Append(" logged while the check ran (a warning fails a lab: LabConsole): ");
            int named = 0;
            for (int i = 0; i < order.Count && named < Named; i++)
            {
                if (order[i].StartsWith("warning (", StringComparison.Ordinal)) continue;   // the excused ones: in the report
                if (named++ > 0) text.Append(" | ");
                int n = counts[order[i]];
                text.Append(order[i]).Append(n > 1 ? $" (x{n})" : "");
            }
            if (order.Count > named) text.Append($" | and {order.Count - named} more kind(s) in the report");
            return text.Append(off).ToString();
        }
    }

    /// <summary>Every different line kept, with its count, for the report (empty when there were none).</summary>
    public List<string> Lines()
    {
        var lines = new List<string>();
        lock (gate)
        {
            foreach (string key in order) lines.Add($"{key}{(counts[key] > 1 ? $" (x{counts[key]})" : "")}");
            if (unkept > 0) lines.Add($"...and {unkept} more line(s) of other kinds (only the first {MaxKinds} kinds are kept)");
            if (engineNotes > 0) lines.Add($"({engineNotes} engine note(s) passed: {string.Join("; ", EngineNotes)})");
            if (excused > 0) lines.Add($"({Count(excused, "warning")} while the rule was off: counted and listed, not failed)");
        }
        return lines;
    }

    static string Count(int n, string what) => n == 1 ? "1 " + what : n + " " + what + "s";
}
