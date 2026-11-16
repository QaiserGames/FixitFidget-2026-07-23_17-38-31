#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE SETTINGS' NUMBERS (16 Nov 2026; claude/six-answers-2026-11-16.md: the settings most games have)
//
//   Fixit Fidget > Settings > Rules - the settings' numbers (edit mode)
//
// Pure: no scene, no Play, nothing written (PlayerPrefs is never touched). Checks the arithmetic behind the new rows of Settings:
//   * the window a first switch to Windowed opens at (the largest 16:9 size inside 80% of the screen), on the screens players have;
//   * which window sizes can be seen whole on a screen;
//   * what each frame rate asks of Unity (the V-sync count and the target), and its words on the row;
//   * the field of view's range and its words;
//   * the kept numbers of the two new choices never move (PlayerPrefs keeps them as ints);
//   * Back to defaults reaches every key the class keeps under FixitFidget.Settings (GameSettings.AllKeys), each once, and never
//     the aim help's one-time mark.
// The last line says PASS or FAILED, for the lab queue.
// ---------------------------------------------------------------------------
internal static class SettingsRuleChecks
{
    const string Tag = "[Settings rules] ";

    [MenuItem("Fixit Fidget/Settings/Rules - the settings' numbers (edit mode)")]
    static void Run()
    {
        var report = new StringBuilder();
        int passed = 0, failed = 0;
        void Check(bool ok, string what)
        {
            if (ok) passed++;
            else failed++;
            report.AppendLine((ok ? "  PASS  " : "  FAIL  ") + what);
        }

        // The window a first switch to Windowed opens at.
        var fits = new (Vector2Int screen, Vector2Int want, string name)[]
        {
            (new Vector2Int(1920, 1080), new Vector2Int(1536, 864), "a 1080p screen"),
            (new Vector2Int(2560, 1440), new Vector2Int(2048, 1152), "a 1440p screen"),
            (new Vector2Int(3840, 2160), new Vector2Int(3072, 1728), "a 4K screen"),
            (new Vector2Int(1280, 800), new Vector2Int(1024, 576), "a Steam Deck"),
            (new Vector2Int(3440, 1440), new Vector2Int(2048, 1152), "an ultrawide (21:9): 16:9 inside its height"),
        };
        foreach (var (screen, want, name) in fits)
        {
            Vector2Int got = GameSettings.WindowedFit(screen);
            Check(got == want && GameSettings.FitsInAWindow(got, screen),
                $"on {name} ({GameSettings.SizeWords(screen)}) a first window opens at {GameSettings.SizeWords(got)} (want {GameSettings.SizeWords(want)}), and fits");
        }

        // Which windows can be seen whole.
        var screen1080 = new Vector2Int(1920, 1080);
        Check(GameSettings.FitsInAWindow(new Vector2Int(1600, 900), screen1080), "a 1600 x 900 window fits a 1080p screen");
        Check(!GameSettings.FitsInAWindow(screen1080, screen1080), "a window the screen's own size doesn't (its title bar would hang off)");
        Check(!GameSettings.FitsInAWindow(new Vector2Int(600, 340), screen1080), "nor one under 640 x 360");

        // The frame rates.
        var rates = new (FrameRateChoice choice, int vSync, int target, string words)[]
        {
            (FrameRateChoice.VSync, 1, -1, "V-sync"),
            (FrameRateChoice.Thirty, 0, 30, "30 fps"),
            (FrameRateChoice.Sixty, 0, 60, "60 fps"),
            (FrameRateChoice.OneTwenty, 0, 120, "120 fps"),
            (FrameRateChoice.Unlimited, 0, -1, "Unlimited"),
        };
        foreach (var (choice, vSync, target, words) in rates)
        {
            (int v, int t) = GameSettings.FrameRateNumbers(choice);
            Check(v == vSync && t == target && GameSettings.FrameRateWords(choice) == words,
                $"{choice}: V-sync count {v}, target {t} (want {vSync}, {target}), \"{GameSettings.FrameRateWords(choice)}\" on the row");
        }

        // The field of view.
        Check(GameSettings.FieldOfViewMin == 50f && GameSettings.FieldOfViewDefault == 65f && GameSettings.FieldOfViewMax == 80f,
            $"the field of view runs {GameSettings.FieldOfViewMin}-{GameSettings.FieldOfViewMax} degrees, {GameSettings.FieldOfViewDefault} by default (the scene's lens)");
        float across = 2f * Mathf.Atan(Mathf.Tan(GameSettings.FieldOfViewDefault * .5f * Mathf.Deg2Rad) * 16f / 9f) * Mathf.Rad2Deg;
        Check(Mathf.Abs(across - 97.1f) < .2f, $"...which is {across:0.0} degrees across a 16:9 screen");
        Check(GameSettings.Degrees(65f) == "65°" && GameSettings.Degrees(64.6f) == "65°", $"its words: \"{GameSettings.Degrees(65f)}\"");

        // The kept numbers never move.
        Check((int)WindowChoice.FullScreen == 0 && (int)WindowChoice.Windowed == 1, "the window's kept numbers: Full screen 0, Windowed 1");
        Check((int)FrameRateChoice.VSync == 0 && (int)FrameRateChoice.Thirty == 1 && (int)FrameRateChoice.Sixty == 2
              && (int)FrameRateChoice.OneTwenty == 3 && (int)FrameRateChoice.Unlimited == 4,
            "the frame rate's kept numbers: V-sync 0, 30 1, 60 2, 120 3, Unlimited 4");
        Check(GameSettings.SizeWords(new Vector2Int(1920, 1080)) == "1920 × 1080", $"a size's words: \"{GameSettings.SizeWords(new Vector2Int(1920, 1080))}\"");

        // Back to defaults reaches every key, once.
        var keys = typeof(GameSettings).GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue())
            .Where(v => v.StartsWith("FixitFidget.Settings.") && v != "FixitFidget.Settings.")
            .Distinct().ToList();
        var all = new HashSet<string>(GameSettings.AllKeys);
        List<string> missing = keys.Where(k => !all.Contains(k)).ToList();
        Check(missing.Count == 0, $"Back to defaults reaches every key the settings keep ({keys.Count}" +
                                  (missing.Count > 0 ? "; missing: " + string.Join(", ", missing) : "") + ")");
        Check(GameSettings.AllKeys.Length == all.Count, "...each once");
        Check(!all.Contains(GameSettings.AimHelpResetKey), "...and never the aim help's one-time mark");

        // The report first, without the tag (the lab queue reads the first line that starts with it), then the verdict alone.
        string verdict = failed == 0 ? $"PASS: all {passed} checks passed" : $"FAILED: {failed} of {passed + failed} checks failed";
        Debug.Log("The settings' numbers (edit mode, nothing written):\n" + report);
        if (failed > 0) Debug.LogError(Tag + verdict);
        else Debug.Log(Tag + verdict);
    }
}
#endif
