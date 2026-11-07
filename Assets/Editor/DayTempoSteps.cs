#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Run = Playtest4Shared.Run;

// ---------------------------------------------------------------------------
// FIXIT FIDGET > DAYS > I - DAY 3: THREE AT ONCE (DATA) (7 Nov 2026, Round 5, Builder T; his D4 A of 1 Nov)
//
// The plan's words (Theme 4, D4 A, which he took): "One more at once on Day 3 (maxCustomers 2 → 3) and keep Day 1–2 as they are.
// Low cost, but the Officer storm-out says the bench already hides the queue: do it only with the next point" (the bench hears
// the counter: TicketRailUI's chime and the counter's chips, built in the same round). Day 3 was 2 at once since his answer p3 of
// 24 Oct ("two walk-ins at once"); observer B measured 92 s with no order in Day 3's 7:28 and a 37 s stretch.
//
// One field of one asset: Day_03_TheRealGame.asset's maxCustomers, 2 → 3 (PacingSteps.Day3AtOnce, which Days G and Days 1-3 E now
// write and check too, so running any of them keeps the others). Edit Mode only; a survey that refuses with the reason and changes
// nothing; one undo group (Edit › Undo takes it back before you save); checks in numbers (any failure undoes it); the asset saved
// only when they pass; a second run changes nothing. Its last Console line: "[Days tempo] PASS: ..." or "[Days tempo] FAILED: ...".
// Report: Logs/Days/days-i-three-at-once-<time>.txt and -last.txt. No scene: nothing to save first.
// Why an editor step and not the file: the repo's copy of the asset is older than his Mac's (it predates the 24 Oct pacing pass),
// so a file from here would carry stale numbers onto his Mac; the step changes only this one number on his own asset.
// ---------------------------------------------------------------------------
public static class DayTempoSteps
{
    const string Menu = "Fixit Fidget/Days/";
    const string Tag = "[Days tempo] ";
    public const string MenuI = Menu + "I - Day 3: three at once (data)";

    [MenuItem(MenuI, false, 23)]
    static void StepI() => Perform("Days I - Day 3: three at once (data)", "days-i-three-at-once");

    [MenuItem(MenuI, true)]
    static bool CanRun() => Playtest4Shared.NotPlaying();

    static DayDefinition day3;
    static int day1Was = -1, day2Was = -1;

    static void Perform(string title, string label)
    {
        var run = new Run(title, label);
        run.Text.AppendLine($"{title}   ({DateTime.Now:yyyy-MM-dd HH:mm:ss})");
        int undo = -1;
        bool began = false;
        try
        {
            run.Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play Mode first (Edit › Play Mode › Play).");

            run.Section("Survey");
            day3 = AssetDatabase.LoadAssetAtPath<DayDefinition>(DaysOneToThreeSteps.Day3Path);
            run.Require(day3 != null, $"No DayDefinition at {DaysOneToThreeSteps.Day3Path}. Nothing changed.");
            run.Require(day3.dayNumber == 3, $"{DaysOneToThreeSteps.Day3Path} is day {day3.dayNumber}, not 3. Nothing changed.");
            run.Info($"Day 3 now: {day3.maxCustomers} walk-ins at once, patience x{day3.patienceMultiplier:0.##}, {day3.drinkOnlyChance:0.##} for a drink");
            // Days 1 and 2 are read, never written: "keep Day 1–2 as they are".
            DayDefinition day1 = AssetDatabase.LoadAssetAtPath<DayDefinition>(DaysOneToThreeSteps.Day1Path);
            DayDefinition day2 = AssetDatabase.LoadAssetAtPath<DayDefinition>(DaysOneToThreeSteps.Day2Path);
            day1Was = day1 != null ? day1.maxCustomers : -1;
            day2Was = day2 != null ? day2.maxCustomers : -1;
            run.Info($"Day 1: {(day1 != null ? day1.maxCustomers + " at once" : "not found")}; Day 2: {(day2 != null ? day2.maxCustomers + " at once" : "not found")} (kept)");

            Undo.IncrementCurrentGroup();
            undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(title);
            began = true;

            run.Section("Change (old → new)");
            int was = day3.maxCustomers;
            if (was != PacingSteps.Day3AtOnce && was != PacingSteps.Day3AtOnceWas)
                run.Info($"NOTE: it was {was}, not the expected {PacingSteps.Day3AtOnceWas} (tuned by hand?); set anyway");
            run.SetInt(day3, "maxCustomers", PacingSteps.Day3AtOnce, "Day 3 · maxCustomers (walk-ins at once; his D4 A)");
            if (was != PacingSteps.Day3AtOnce) run.SaveAsset(day3);

            run.Section("Checks");
            run.Check(day3.maxCustomers == PacingSteps.Day3AtOnce, $"Day 3 lets {day3.maxCustomers} walk-ins in at once ({PacingSteps.Day3AtOnce}; it was {PacingSteps.Day3AtOnceWas})");
            run.Check(day3.maxCustomers <= 6, "...never past six in the café (occupancy-and-pacing.md: CustomerSpawner's MostCustomersEver)");
            DayDefinition day1Now = AssetDatabase.LoadAssetAtPath<DayDefinition>(DaysOneToThreeSteps.Day1Path);
            DayDefinition day2Now = AssetDatabase.LoadAssetAtPath<DayDefinition>(DaysOneToThreeSteps.Day2Path);
            run.Check((day1Now == null || day1Now.maxCustomers == day1Was) && (day2Now == null || day2Now.maxCustomers == day2Was),
                "Days 1 and 2 are as they were (the plan: keep Day 1–2 as they are)");
            if (run.Failures > 0) throw new Playtest4Shared.Refused($"{run.Failures} check(s) failed, so the change is undone.");

            Undo.CollapseUndoOperations(undo);
            foreach (Object asset in run.assetsToSave)
            {
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
                run.Info("saved asset " + AssetDatabase.GetAssetPath(asset));
            }
            string done = run.Changes == 0 ? "already three at once: nothing to change" : $"{run.Changes} change(s), saved";
            run.Text.AppendLine().AppendLine($"PASS: {done}; {run.Passes} check(s) passed. Next: Fixit Fidget › Checks › Days 1–3.");
            Debug.Log(Tag + $"PASS: Day 3 lets {day3.maxCustomers} walk-ins in at once ({done}; {run.Passes} check(s) passed). Report: {Write(run)}");
        }
        catch (Exception e)
        {
            if (began)
            {
                Undo.RevertAllDownToGroup(undo);
                run.Text.AppendLine("  (the change is undone; nothing was saved)");
            }
            bool refused = e is Playtest4Shared.Refused;
            run.Text.AppendLine().AppendLine((refused ? "REFUSED: " : "ERROR: ") + e.Message);
            if (!refused) run.Text.AppendLine(e.ToString());
            Debug.LogError(Tag + $"FAILED: {title}: {e.Message}  Report: {Write(run)}");
        }
    }

    static string Write(Run run)
    {
        string root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "Days");
        Directory.CreateDirectory(root);
        string path = Path.Combine(root, $"{run.Label}-{DateTime.Now:yyyy-MM-dd_HHmmss}.txt");
        File.WriteAllText(path, run.Text.ToString());
        File.WriteAllText(Path.Combine(root, $"{run.Label}-last.txt"), run.Text.ToString());
        return path;
    }
}
#endif
