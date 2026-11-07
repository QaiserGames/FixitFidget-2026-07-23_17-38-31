#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// THE TITLE'S OWN MUSIC: THE STEP (7 Nov 2026, Round 3, Builder H; his playtest of 6 Nov, M01, and his answer a8: "a CC0
// placeholder now, mine later")
//
//   Fixit Fidget › Start screen › Start screen 2 - The title's own music (scene, with Undo)
//     Sets the music's import settings (streamed, Vorbis at 0.7, its own 44.1 kHz kept, stereo: a long loop that never needs
//     to sit decoded in memory) and puts the clip on the scene's TitleScreen ("music"), so a build plays it too (the editor's
//     Play finds the file by its path without this; a build can't). Checks the file is what it should be: 60-90 s, 44.1 kHz,
//     stereo. One Undo group (Ctrl+Z takes the clip off again), or the Undo menu below. Save the scene after: the start screen
//     reloads it from disk when it leaves, and its lab refuses an unsaved scene. Report: Logs/StartScreen/start-screen-2-<time>.txt.
//   Fixit Fidget › Start screen › Start screen 2 - Undo (take the title's music off)
//
// The music itself is Assets/Audio/Music/TitlePlaceholder.wav: a loop synthesized for us (Tools/Audio/make_title_placeholder.py;
// no samples from anywhere), a placeholder he replaces with his own: put his file at the same path (or set the field to his
// clip) and run this step again. The .txt beside it says the same.
// ---------------------------------------------------------------------------
static class TitleMusicSteps
{
    const string MenuRoot = "Fixit Fidget/Start screen/";
    const string StepMenu = MenuRoot + "Start screen 2 - The title's own music (scene, with Undo)";
    const string UndoMenu = MenuRoot + "Start screen 2 - Undo (take the title's music off)";
    const string Tag = "[Title music] ";
    const string Title = "Start screen 2 - The title's own music";
    const float ShortestLoop = 60f, LongestLoop = 90f;

    [MenuItem(StepMenu, false, 102)]
    static void PutItOn()
    {
        var log = new StringBuilder(Title + "\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n\n");
        string verdict;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only: stop Play first. Nothing was changed.");
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != AcesCafeLayoutSetup.ScenePath)
                throw new InvalidOperationException($"open the café scene ({AcesCafeLayoutSetup.ScenePath}) first. Nothing was changed.");
            TitleScreen[] there = UnityEngine.Object.FindObjectsByType<TitleScreen>(FindObjectsInactive.Include);
            if (there.Length != 1)
                throw new InvalidOperationException(there.Length == 0
                    ? "the start screen isn't in the scene: run Start screen 1 first (and save the scene). Nothing was changed."
                    : $"{there.Length} TitleScreen components in the scene; keep one (Start screen 1's Undo) and run this again. Nothing was changed.");

            // The file and its import settings (an asset change, not the scene's: nothing to undo there).
            var importer = AssetImporter.GetAtPath(TitleScreen.MusicPath) as AudioImporter;
            if (importer == null) throw new InvalidOperationException($"no audio file at {TitleScreen.MusicPath}. Nothing was changed.");
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            bool changed = settings.loadType != AudioClipLoadType.Streaming || settings.compressionFormat != AudioCompressionFormat.Vorbis
                           || Mathf.Abs(settings.quality - .7f) > .001f || settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate
                           || importer.forceToMono;
            if (changed)
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = .7f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = false;
                importer.SaveAndReimport();
            }
            log.AppendLine($"Import: streamed, Vorbis 0.7, sample rate kept, stereo ({(changed ? "set now" : "already so")}).");

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(TitleScreen.MusicPath);
            if (clip == null) throw new InvalidOperationException($"{TitleScreen.MusicPath} didn't load as an audio clip. Nothing was changed in the scene.");
            bool fits = clip.length >= ShortestLoop - .5f && clip.length <= LongestLoop + .5f && clip.frequency == 44100 && clip.channels == 2;
            log.AppendLine($"The clip: {clip.name}, {clip.length:0.0} s, {clip.frequency} Hz, {clip.channels} channel(s) " +
                           $"({(fits ? "a 60-90 s stereo loop at 44.1 kHz, as made" : "NOT the 60-90 s stereo 44.1 kHz loop made for it")}).");

            // The scene: the clip on the title, with Undo.
            TitleScreen title = there[0];
            var so = new SerializedObject(title);
            SerializedProperty field = so.FindProperty("music");
            if (field == null) throw new InvalidOperationException("TitleScreen has no 'music' field (an older script?). Nothing was changed in the scene.");
            bool already = field.objectReferenceValue == clip;
            if (!already)
            {
                Undo.IncrementCurrentGroup();
                Undo.SetCurrentGroupName(Title);
                field.objectReferenceValue = clip;
                so.ApplyModifiedProperties();          // records its own Undo
                EditorSceneManager.MarkSceneDirty(scene);
            }
            log.AppendLine($"The scene: \"{title.gameObject.name}\"'s TitleScreen plays it ({(already ? "it already did; nothing changed" : "set now; save the scene")}).");
            verdict = fits
                ? $"PASS: the title plays {clip.name} ({clip.length:0} s, {clip.frequency} Hz, stereo, streamed), on \"{title.gameObject.name}\"" +
                  (already ? " (it already did)." : ". Save the scene (Ctrl+S): the start screen reloads it from disk.")
                : $"FAILED: {clip.name} is {clip.length:0.0} s, {clip.frequency} Hz, {clip.channels} channel(s), not the 60-90 s stereo loop at 44.1 kHz " +
                  "(it is on the title all the same; replace the file and run this again).";
        }
        catch (Exception e)
        {
            verdict = "FAILED: " + e.Message;
        }
        log.AppendLine();
        log.AppendLine(verdict);
        Write("start-screen-2", log.ToString());
        if (verdict.StartsWith("PASS", StringComparison.Ordinal)) Debug.Log(Tag + verdict + "\n" + log);
        else Debug.LogError(Tag + verdict + "\n" + log);
    }

    [MenuItem(UndoMenu, false, 103)]
    static void TakeItOff()
    {
        TitleScreen[] there = UnityEngine.Object.FindObjectsByType<TitleScreen>(FindObjectsInactive.Include);
        int taken = 0;
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Start screen 2 - Undo");
        foreach (TitleScreen title in there)
        {
            var so = new SerializedObject(title);
            SerializedProperty field = so.FindProperty("music");
            if (field == null || field.objectReferenceValue == null) continue;
            field.objectReferenceValue = null;
            so.ApplyModifiedProperties();
            taken++;
        }
        if (taken > 0) EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log(Tag + (taken > 0 ? $"PASS: the title's music is off the scene's start screen ({taken}); save the scene. (The editor's Play still finds the file by its path.)"
                                   : "PASS: there was no music on the scene's start screen; nothing changed."));
    }

    [MenuItem(StepMenu, true)]
    [MenuItem(UndoMenu, true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    static void Write(string name, string text)
    {
        try
        {
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "StartScreen");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, $"{name}-{DateTime.Now:yyyy-MM-dd_HHmmss}.txt"), text);
        }
        catch (Exception e)
        {
            Debug.Log(Tag + "(the report couldn't be written: " + e.Message + ")");
        }
    }
}
#endif
