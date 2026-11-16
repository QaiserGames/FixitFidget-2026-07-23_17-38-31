using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// ---------------------------------------------------------------------------
// A PLAY CHECK'S COMMON PARTS (playtest 3, session 2: the stations, the aim help, the slimmer Ace)
//
// What every lab check that drives the game by itself needs: the steps run one after another (a nested step runs in
// place, and an exception ends the check with a failure rather than leaving it hanging), checks and notes in a report,
// photos, waits with a time limit, a virtual gamepad pressed the way a player would (nothing to hold, nothing saved), and
// a count of anything that logs an error while it runs. Each check is a subclass; the report and photos go to its folder.
// Nothing is saved in the scene; the lab's own save is the only file the game writes.
//
// THE LAB RULE (1 Nov 2026, Round 0): a warning fails a lab too, not only an error. His playtest logged "BoxCollider does not
// support negative scale or size" twice at the bench, and no lab had failed on it. LabConsole hears every warning and error
// while the check runs (any thread) and the last check lists them; the engine's own notes pass (LabConsole.EngineNotes). It
// never logs or throws, keeps a bounded list, and judges once, at the end. One switch turns the rule off for every lab:
// Fixit Fidget › Checks › Lab rule - a warning fails a lab (LabConsole.RuleOn; errors still fail). A lab that must provoke a
// warning turns its own WarningsFail off around that step.
// ---------------------------------------------------------------------------
public abstract class PlayLab : MonoBehaviour
{
    public string folder;

    protected readonly StringBuilder report = new StringBuilder();
    LabConsole console;
    protected int checks, failures, photos;
    /// <summary>Errors logged while the check runs (its own lines aside): the labs that compare runs read it.</summary>
    protected int errors => console != null ? console.Errors : 0;
    protected float started;
    protected bool lastWait;
    protected Gamepad pad;

    /// <summary>
    /// This lab's own switch for the lab rule (1 Nov 2026): true, a warning logged while the check runs fails it at the end
    /// (unless the rule is off for every lab: LabConsole.RuleOn); false, warnings are only counted and listed (an error still
    /// fails). Set it false around a step that provokes a warning on purpose, and back to true after.
    /// </summary>
    protected bool WarningsFail
    {
        get => console == null || console.WarningsFail;
        set { if (console != null) console.WarningsFail = value; }
    }

    /// <summary>The check's name, as its report and log lines say it.</summary>
    protected abstract string Title { get; }
    /// <summary>The check's own log tag ("[Stations check]").</summary>
    protected abstract string Tag { get; }
    /// <summary>The steps.</summary>
    protected abstract IEnumerator Run();
    /// <summary>Put back whatever the check changed (always runs, before the report).</summary>
    protected virtual void Restore() { }

    // Anything that logs a warning or an error while the check runs is heard (the check's own lines aside): LabConsole.
    protected virtual void OnEnable()
    {
        if (console == null) console = new LabConsole(Tag);
    }

    protected virtual void OnDisable()
    {
        if (console == null) return;
        console.Dispose();
        console = null;
    }

    IEnumerator Start()
    {
        started = Time.realtimeSinceStartup;
        Directory.CreateDirectory(folder);
        report.AppendLine(Title + ", lab session");
        report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        report.AppendLine();
        Debug.Log($"{Tag} Running: hands off the mouse and keyboard until it reports. {folder}");

        var steps = new Stack<IEnumerator>();
        steps.Push(Run());
        while (steps.Count > 0)
        {
            IEnumerator step = steps.Peek();
            bool more;
            try { more = step.MoveNext(); }
            catch (Exception e)
            {
                Check(false, "the check ran to its end (it stopped: " + e.Message + ")");
                Debug.LogException(e);
                break;
            }
            if (!more) { steps.Pop(); continue; }
            if (step.Current is IEnumerator nested) { steps.Push(nested); continue; }
            yield return step.Current;
        }
        Finish();
    }

    void Finish()
    {
        try { Restore(); }
        catch (Exception e) { Note("putting things back failed: " + e.Message); }
        if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
        pad = null;
        // The lab rule (1 Nov 2026): warnings as well as errors, judged once, here.
        if (console != null)
        {
            Check(console.Clean, console.Verdict());
            foreach (string line in console.Lines()) Note("console: " + line);
        }
        else Check(false, "the console was heard while the check ran (the lab's listener was missing)");
        report.AppendLine();
        report.AppendLine($"{checks} checks, {failures} failed; {photos} photos; {Time.realtimeSinceStartup - started:0} s.");
        string text = report.ToString();
        try { File.WriteAllText(Path.Combine(folder, "report.txt"), text); }
        catch (Exception e) { Debug.LogWarning($"{Tag} Could not write the report: " + e.Message); }
        if (failures == 0) Debug.Log($"{Tag} All {checks} checks passed. {folder}\n{text}");
        else Debug.LogError($"{Tag} {failures} of {checks} checks FAILED. {folder}\n{text}");
        Destroy(gameObject);
    }

    // ---------- the report ----------

    protected void Check(bool ok, string what)
    {
        checks++;
        if (!ok) failures++;
        report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  {(ok ? "PASS" : "FAIL")}  {what}");
    }

    protected void Note(string what) => report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  note  {what}");

    protected static string Short(string line)
    {
        string one = (line ?? "").Replace("\n", " / ");
        return one.Length <= 110 ? one : one.Substring(0, 107) + "...";
    }

    // ReviewScreen.Result's rawTags (Builder C2, Round 0), read by name so this compiles before and after C2's count lands: 0
    // without it. Once both are in, this can read words.rawTags directly.
    static readonly System.Reflection.FieldInfo rawTagsField = typeof(ReviewScreen.Result).GetField("rawTags");
    static int RawTags(ReviewScreen.Result words) => rawTagsField != null && rawTagsField.GetValue(words) is int n ? n : 0;

    protected IEnumerator Photo(string name)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        // Review 2: the words in this photo, measured (reads the shot only; never throws).
        ReviewScreen.Result words = ReviewScreen.Scan(shot, folder, name);
        // 1 Nov 2026 (N081, Builder C2's ask): a text that draws a rich-text tag as letters fails the lab that photographs it.
        int rawTags = RawTags(words);
        if (rawTags > 0) Check(false, $"{name}: {rawTags} text(s) draw a rich-text tag as letters (Review screen: rawTag)");
        if (WordsHeldWhole) WordsWholeAndOnce(name, words);   // 16 Nov 2026 (round 1)
        photos++;
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(88));
        Destroy(shot);
    }

    // ---------- 16 Nov 2026 (round 1; the ledger's hole 2): every label whole and said once ----------

    /// <summary>
    /// True for a lab that holds every label in its photos whole and said once: each cut line and each fact said twice that the
    /// word check finds in a photo (ReviewScreen: what TextMesh Pro really drew) is a FAILED check here, naming the labels. The
    /// labs of round 1 turn it on (the HUD, the Day 1 guide, the pause and HUD, the start screen, the conversation, the spine; the
    /// recap phone's own photo does the same); every other lab's text-check.txt still lists what it finds.
    /// </summary>
    protected virtual bool WordsHeldWhole => false;

    /// <summary>One photo's words as checks: a FAILED check per cut line and per fact said twice, else one that says they were read.</summary>
    protected void WordsWholeAndOnce(string photo, ReviewScreen.Result words)
    {
        if (words.cuts == null || words.doubles == null)
        {
            Check(false, $"{photo}: the words on the screen were read as drawn (the word check is off this session, PlayerPrefs {ReviewScreen.OffKey}, or it failed: see the console)");
            return;
        }
        foreach (string cut in words.cuts) Check(false, $"{photo}: {cut}");
        foreach (string twice in words.doubles) Check(false, $"{photo}: {twice}");
        if (words.cuts.Count == 0 && words.doubles.Count == 0)
            Check(true, $"{photo}: all {words.texts} labels on the screen are whole as TextMesh Pro drew them, and no fact is said twice");
    }

    // ---------- waiting ----------

    protected IEnumerator Until(Func<bool> condition, float seconds, string what)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!Safe(condition) && Time.realtimeSinceStartup < until) yield return null;
        lastWait = Safe(condition);
        Check(lastWait, what + (lastWait ? "" : $" (gave up after {seconds:0} s)"));
    }

    // The same without a check line: lastWait says whether it came true.
    protected IEnumerator Await(Func<bool> condition, float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!Safe(condition) && Time.realtimeSinceStartup < until) yield return null;
        lastWait = Safe(condition);
    }

    protected static bool Safe(Func<bool> condition)
    {
        try { return condition(); }
        catch (Exception) { return false; }
    }

    protected static IEnumerator Seconds(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until) yield return null;
    }

    protected static IEnumerator Frames(int count)
    {
        int target = Time.frameCount + count;
        while (Time.frameCount < target) yield return null;
    }

    // ---------- a virtual gamepad ----------

    protected void PlugInPad(string name)
    {
        if (pad == null || !pad.added) pad = InputSystem.AddDevice<Gamepad>(name);
    }

    protected void PadHold(GamepadState state) { if (pad != null) InputSystem.QueueStateEvent(pad, state); }
    protected void PadRelease() { if (pad != null) InputSystem.QueueStateEvent(pad, new GamepadState()); }

    /// <summary>A press and a release, a few frames each (the way a thumb does it).</summary>
    protected IEnumerator PadPress(GamepadButton button)
    {
        PadHold(new GamepadState().WithButton(button));
        yield return Frames(3);
        PadRelease();
        yield return Frames(3);
    }

    /// <summary>A trigger pulled and let go (RT is "use" in first person and at the bench).</summary>
    protected IEnumerator PadTrigger(bool right)
    {
        PadHold(right ? new GamepadState { rightTrigger = 1f } : new GamepadState { leftTrigger = 1f });
        yield return Frames(3);
        PadRelease();
        yield return Frames(3);
    }
}
