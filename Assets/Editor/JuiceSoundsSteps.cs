#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// ---------------------------------------------------------------------------
// FIXIT FIDGET > SOUND > JUICE SOUNDS - ONE SOUND PER MOMENT (BANK) (Round 4, 7 Nov 2026; JuiceSounds says what each cue is and
// why its file was picked)
//
// Puts Juice's cues into the Sound bank (Assets/Data/Resources/Sound bank.asset) with the CC0 files they borrow from Audio's
// set in Assets/Audio/CC0/ (imported and set up by Sound bank 1), at their own pitch and loudness. It changes the bank asset
// only, never the scene (no scene save needed before or after), and never a file's import settings (Sound bank 1's).
//   * A cue the bank lacks is added (tray.land, table.gather, table.return, table.wipe, juice.stamp).
//   * A cue with no file (lodger.lesson, handover.drink: named in the code, silent until now) is given its files.
//   * A cue this step filled before (its note starts with JuiceSounds.Marker) keeps its numbers if its files are still
//     JuiceSounds' (loudness and pitch set by ear since stay); with other files in JuiceSounds now, it takes them and their numbers.
//   * A cue with files someone else chose is left exactly as it is, and the report says so: his own files, set by ear, win.
// One undo (Edit > Undo "Juice sounds"); a second run says "already done". Report: Logs/Sound/juice-sounds-<time>.txt.
// The console's line: "[Juice sounds] PASS: ..." or "[Juice sounds] FAILED: ..." (the lab queue reads it).
// ---------------------------------------------------------------------------
static class JuiceSoundsSteps
{
    const string Menu = "Fixit Fidget/Sound/Juice sounds - One sound per moment (bank)";
    const string Tag = "[Juice sounds] ";

    [MenuItem(Menu)]
    static void Give()
    {
        var report = new StringBuilder("Juice sounds - one sound per moment (bank)\n\n");
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only: stop Play first.");
            SoundBank bank = AssetDatabase.LoadAssetAtPath<SoundBank>(SoundSetup.BankPath);
            if (bank == null) throw new InvalidOperationException($"No bank at '{SoundSetup.BankPath}': run Fixit Fidget > Sound > Sound bank 1 first.");

            // Audio's CC0 files by file name (Sound bank 1's folder).
            var files = new Dictionary<string, AudioClip>(StringComparer.Ordinal);
            if (AssetDatabase.IsValidFolder(SoundSetup.Cc0Folder))
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SoundSetup.Cc0Folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string name = Path.GetFileName(path);
                    if (!files.ContainsKey(name)) files[name] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                }
            List<string> missing = JuiceSounds.Picks.SelectMany(p => p.files).Where(f => !files.ContainsKey(f) || files[f] == null).Distinct().ToList();
            if (missing.Count > 0)
                throw new InvalidOperationException($"{missing.Count} of the files the juice borrows aren't under {SoundSetup.Cc0Folder} (first: {string.Join(", ", missing.Take(4))}): " +
                                                    "copy Audio's CC0 set in and run Sound bank 1, then this again. Nothing was changed.");

            Undo.RecordObject(bank, "Juice sounds");
            int added = 0, filled = 0, kept = 0, theirs = 0;
            var lines = new List<string>();
            foreach (JuiceSounds.Pick pick in JuiceSounds.Picks)
            {
                AudioClip[] clips = pick.files.Select(f => files[f]).ToArray();
                SoundBank.Cue cue = bank.cues.FirstOrDefault(c => c != null && c.name == pick.cue);
                if (cue == null)
                {
                    cue = new SoundBank.Cue { name = pick.cue };
                    bank.cues.Add(cue);
                    added++;
                }
                bool ours = cue.when != null && cue.when.StartsWith(JuiceSounds.Marker, StringComparison.Ordinal);
                if (cue.HasClips && !ours)
                {
                    theirs++;
                    lines.Add($"  {pick.cue}: kept as it is: it has {cue.clips.Count(c => c != null)} file(s) someone chose ({string.Join(", ", cue.clips.Where(c => c != null).Select(c => c.name))})");
                    continue;
                }
                if (ours && Same(cue, pick, clips))
                {
                    kept++;
                    continue;
                }
                cue.clips = clips;
                cue.pitch = pick.pitch;
                cue.volume = pick.volume;
                cue.threeD = pick.threeD;
                cue.bus = pick.bus;
                cue.near = pick.near;
                cue.far = Mathf.Max(pick.far, pick.near + .1f);
                cue.minGap = pick.minGap;
                cue.maxAtOnce = pick.maxAtOnce;
                cue.pitchWobble = pick.pitchWobble;
                cue.volumeWobble = pick.volumeWobble;
                cue.when = JuiceSounds.Marker + pick.when;
                filled++;
                lines.Add($"  {pick.cue} ({pick.moment}): {string.Join(", ", pick.files)} at pitch {pick.pitch:0.00}, volume {pick.volume:0.00}, " +
                          $"{(pick.threeD ? $"placed, full to {pick.near:0.#} m, silent past {pick.far:0.#} m" : "flat")}, {pick.bus}{(pick.loop ? ", a loop" : "")}");
            }
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();

            // What each moment plays now, as SoundPlayer reads the bank (UsesFile): every juice cue must play a file of its own.
            var silent = JuiceSounds.Picks.Where(p => !SoundPlayer.UsesFile(bank.Find(p.cue))).Select(p => p.cue).ToList();
            report.AppendLine(filled + added == 0 ? $"Already done: all {JuiceSounds.Picks.Length} of Juice's cues have their files; nothing changed."
                                                  : $"{filled} cue(s) given their files ({added} of them new to the bank), {kept} already right, {theirs} kept with files someone else chose. Undo: Edit > Undo \"Juice sounds\".");
            report.AppendLine();
            foreach (string l in lines) report.AppendLine(l);
            report.AppendLine();
            report.AppendLine("Listen: the files are Audio's (Assets/Audio/CC0/); JuiceSounds.cs and the round's report say why each was picked.");
            if (silent.Count > 0) throw new InvalidOperationException("these juice cues still play no file: " + string.Join(", ", silent));
            string done = $"PASS: {JuiceSounds.Picks.Length} moments, each its own sound ({string.Join(", ", JuiceSounds.Picks.Select(p => p.cue))})";
            Write(report.Insert(0, done + "\n"));
            Debug.Log(Tag + done + ".");
        }
        catch (Exception e)
        {
            Write(report.AppendLine().AppendLine("FAILED: " + e.Message));
            Debug.LogError(Tag + "FAILED: " + e.Message);
        }
    }

    [MenuItem(Menu, true)]
    static bool CanGive() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // Its files are JuiceSounds' own (whatever loudness or pitch it was set to by ear since).
    static bool Same(SoundBank.Cue cue, JuiceSounds.Pick pick, AudioClip[] clips)
    {
        AudioClip[] have = (cue.clips ?? Array.Empty<AudioClip>()).Where(c => c != null).ToArray();
        return have.Length == clips.Length && clips.All(have.Contains);
    }

    static void Write(StringBuilder report)
    {
        string folder = Path.Combine(Path.GetFullPath(Path.Combine(Application.dataPath, "..")), "Logs", "Sound");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, $"juice-sounds-{DateTime.Now:yyyy-MM-dd_HHmmss}.txt"), report.ToString());
    }
}
#endif
