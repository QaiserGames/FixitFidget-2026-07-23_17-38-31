#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// FIXIT FIDGET > PERFORMANCE > PAVEMENT AA (his playtest of 6 Nov 2026, M70: "there's like this little glitching that happens that I
// notice on certain pavements... when I walk or move, it glitches, not glitches, but it kind of like has like this"; fix 3.14, the
// things that need the editor with him)
//
// The likeliest cause (E2 §5, not settled): no anti-aliasing anywhere. The main camera's post AA is None (the scene) and every
// quality level's pipeline asset has MSAA off (Low_RPAsset, Medium_RPAsset, PC_RPAsset: m_MSAA 1), so from a 1.65 m eye a curb lip,
// a stoop edge or a slab joint is a pixel thin or less and blinks as the view turns a fraction of a degree. This step is for the
// A/B with him in the editor (Night 2, first person, a slow turn at no. 14's stoop, one change at a time). It is BUILT, not run by
// the lab queue: the integrator runs it with him. Three menus, each with Undo (Edit > Undo, or Ctrl/Cmd+Z, puts it back):
//   * A - MSAA: each level's own pipeline asset gets MSAA (4x on High and Medium, 2x on Low: the cheapest that still closes an
//     edge), and the camera's post AA goes to None, so A is MSAA alone. Per level by its nature (one asset a level).
//   * B - SMAA: the main camera's post AA to SMAA (high quality), MSAA off at every level, so B is the post AA alone. The camera's
//     setting is one for every level; QualityPreset keeps it per level at run time (High: SMAA high, Medium: SMAA medium, Low:
//     FXAA), in the editor too, so picking a level in Project Settings > Quality shows that level's own AA.
//   * Off - as he played it on 6 Nov: MSAA off at every level, the camera's post AA None.
//   * Say what is on now: a report, nothing changed.
// The pipeline assets are saved as they change (so the setting holds across Play), and Undo still puts them back. The camera is a
// scene object: B and Off mark the scene changed, and the scene needs a save only to keep it after the session (Play shows it either
// way). Cost, for the call (E2, td-one-scale.md: about 0.6-1.0 ms on a mid card, not measured here): MSAA 4x costs more memory and
// fill than SMAA; SMAA is cheaper but softens text-like detail a little. Each prints one end line: "[Pavement AA] PASS: ...".
// ---------------------------------------------------------------------------
internal static class PavementAASteps
{
    const string Menu = "Fixit Fidget/Performance/Pavement AA/";
    const string Tag = "[Pavement AA] ";

    [MenuItem(Menu + "A - MSAA on every quality level (4x High and Medium, 2x Low)")]
    static void Msaa() => Apply(Way.Msaa);

    [MenuItem(Menu + "B - SMAA on the game's camera (per level: SMAA High, SMAA Medium, FXAA Low)")]
    static void Smaa() => Apply(Way.Smaa);

    [MenuItem(Menu + "Off - as he played it on 6 Nov (no AA)")]
    static void Off() => Apply(Way.Off);

    [MenuItem(Menu + "Say what is on now")]
    static void Say() => Debug.Log(Tag + "PASS: nothing changed. " + Describe());

    enum Way { Msaa, Smaa, Off }

    // MSAA per level for A (by the level's name; a level this step doesn't know gets 4x).
    static int MsaaFor(string level) => level == "Low" ? 2 : 4;

    static void Apply(Way way)
    {
        try
        {
            var levels = Levels();
            if (levels.Count == 0) throw new InvalidOperationException("No quality level has a URP pipeline asset (Performance 2 makes them).");
            List<Camera> cameras = GameCameras();
            var touched = new List<Object>();
            foreach (var l in levels) touched.Add(l.asset);
            var cameraData = new List<UniversalAdditionalCameraData>();
            foreach (Camera cam in cameras)
            {
                var data = cam.GetComponent<UniversalAdditionalCameraData>();
                if (data == null) continue;
                cameraData.Add(data);
                touched.Add(data);
            }
            string what = way == Way.Msaa ? "A: MSAA" : way == Way.Smaa ? "B: SMAA" : "Off";
            Undo.RecordObjects(touched.ToArray(), "Pavement AA " + what);

            var report = new StringBuilder();
            foreach (var l in levels)
            {
                int before = l.asset.msaaSampleCount;
                int after = way == Way.Msaa ? MsaaFor(l.name) : 1;
                l.asset.msaaSampleCount = after;
                EditorUtility.SetDirty(l.asset);
                AssetDatabase.SaveAssetIfDirty(l.asset);
                report.Append($"  {l.name} ({AssetDatabase.GetAssetPath(l.asset)}): MSAA {before}x -> {l.asset.msaaSampleCount}x\n");
            }
            if (way != Way.Msaa && cameraData.Count == 0)
                report.Append("  no game camera with URP camera data was found in the open scenes: the post AA was not set\n");
            foreach (var data in cameraData)
            {
                AntialiasingMode before = data.antialiasing;
                data.antialiasing = way == Way.Smaa ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
                data.antialiasingQuality = AntialiasingQuality.High;
                EditorUtility.SetDirty(data);
                if (data.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(data.gameObject.scene);
                report.Append($"  camera \"{data.name}\": post AA {before} -> {data.antialiasing}" +
                              (way == Way.Smaa ? " (at run time per level: QualityPreset)" : "") + "\n");
            }
            Debug.Log(Tag + $"PASS: {what} set ({levels.Count} quality level(s), {cameraData.Count} camera(s)). Edit > Undo puts it back. " +
                      (cameraData.Count > 0 && way != Way.Msaa ? "The camera is in the scene: save the scene to keep it after this session. " : "") +
                      "Night 2, first person, turn slowly at no. 14's stoop: does the curb still blink?\n" + report + Describe());
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "FAILED: " + e.Message);
        }
    }

    [MenuItem(Menu + "A - MSAA on every quality level (4x High and Medium, 2x Low)", true)]
    [MenuItem(Menu + "B - SMAA on the game's camera (per level: SMAA High, SMAA Medium, FXAA Low)", true)]
    [MenuItem(Menu + "Off - as he played it on 6 Nov (no AA)", true)]
    static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // Each quality level's own URP pipeline asset (Low, Medium, High: Performance 2), by name.
    static List<(string name, UniversalRenderPipelineAsset asset)> Levels()
    {
        var found = new List<(string, UniversalRenderPipelineAsset)>();
        string[] names = QualitySettings.names;
        for (int i = 0; i < names.Length; i++)
            if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset asset) found.Add((names[i], asset));
        return found;
    }

    // The camera the game renders through: the one tagged MainCamera, and any other with a Cinemachine brain, in the open scenes.
    static List<Camera> GameCameras()
    {
        var cameras = new List<Camera>();
        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            if (cam == null || EditorUtility.IsPersistent(cam) || cam.hideFlags != HideFlags.None) continue;
            if (cam.CompareTag("MainCamera") || cam.GetComponent<CinemachineBrain>() != null) cameras.Add(cam);
        }
        return cameras;
    }

    static string Describe()
    {
        var text = new StringBuilder("Now: ");
        var levels = Levels();
        for (int i = 0; i < levels.Count; i++)
            text.Append(i > 0 ? ", " : "").Append(levels[i].name).Append(" MSAA ").Append(levels[i].asset.msaaSampleCount).Append('x');
        foreach (Camera cam in GameCameras())
        {
            var data = cam.GetComponent<UniversalAdditionalCameraData>();
            text.Append($"; camera \"{cam.name}\" post AA {(data != null ? data.antialiasing.ToString() : "(no URP camera data)")}");
        }
        string current = QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "?";
        text.Append($"; the editor plays quality level {current}.");
        return text.ToString();
    }
}
#endif
