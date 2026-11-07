#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// EVERY DEVICE PREFAB WEARS ITS TAG (6 Nov 2026, his playtest; Round 3's 3.5)
//
//   Fixit Fidget › HUD › Tags 1 - Give every device prefab its job tag (prefabs; Tags 1b takes them off)
//   Fixit Fidget › HUD › Tags 1b - Take off the tags Tags 1 gave (its undo)
//   Fixit Fidget › HUD › Tags 2 - Lab - Every device wears its tag (Day 2, drives itself)
//
// His note (M55): "There's a blue dot on Valerie's, whereas Grace didn't have a blue dot. I wonder why that is." And in chat: "the
// blue dot however were on the item when customers would place on the intake tray, some were blue, some were green, some were
// purple, but some didn't have any, i just dont like inconsistency". The tag (JobMarker) lived only on the prefabs that carried
// one: the pocket watch and the phone did, Grace's reunion camera did not (E1 §3, by the script's GUID). The game tags a device
// without one as it spawns now (JobMarker.On, from CustomerBrain), so this step is the prefabs agreeing with the game: every
// device prefab (a DeviceDefinition and a job on its root) that has no JobMarker anywhere under it, its base's included for a
// variant, gets a child "JobMarker (device tag)" with a JobMarker on it and nothing else: no label, no collider, no renderer
// (the tag is drawn in code while playing; DeviceBounds and the bench's outline leave anything under a JobMarker alone). Bases
// first, so a variant inherits its base's new tag rather than gaining a second. A second run changes nothing.
//
// Undo: prefab contents have no Undo in Unity (opened with LoadPrefabContents and saved in place, as the hero devices' steps
// do), so the undo is Tags 1b, which takes off exactly the children this step added (by their name, with only a JobMarker on
// them), and git (each prefab is one file). The scene doesn't change and needn't be saved first.
// Console: "[Device tags] PASS: ..." or "[Device tags] FAILED: ..." (the lab queue reads that line). Report:
// Logs/HUD/tags-step-<time>.txt.
// ---------------------------------------------------------------------------
static class DeviceTagSteps
{
    const string Menu = "Fixit Fidget/HUD/";
    const string GiveMenu = Menu + "Tags 1 - Give every device prefab its job tag (prefabs; Tags 1b takes them off)";
    const string TakeMenu = Menu + "Tags 1b - Take off the tags Tags 1 gave (its undo)";
    const string LabMenu = Menu + "Tags 2 - Lab - Every device wears its tag (Day 2, drives itself)";
    const string LogTag = "[Device tags] ";

    [MenuItem(GiveMenu)]
    static void Give()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(LogTag + "FAILED: stop Play mode first."); return; }
        var report = new List<string>();
        var added = new List<string>();
        var had = new List<string>();
        var failed = new List<string>();
        try
        {
            foreach (string path in DevicePrefabs())
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) continue;
                if (asset.GetComponentInChildren<JobMarker>(true) != null) { had.Add(path); continue; }
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (root.GetComponentInChildren<JobMarker>(true) != null) { had.Add(path); continue; }
                    var tag = new GameObject(JobMarker.AddedByTheStep);
                    tag.transform.SetParent(root.transform, false);
                    tag.AddComponent<JobMarker>();
                    PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                    if (saved) added.Add(path);
                    else failed.Add(path + " (not saved)");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
            // Read back: every device prefab carries a tag now.
            foreach (string path in DevicePrefabs())
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset != null && asset.GetComponentInChildren<JobMarker>(true) == null) failed.Add(path + " (still none)");
            }
        }
        catch (Exception e)
        {
            failed.Add("stopped: " + e.Message);
        }
        report.Add($"Tags 1, {DateTime.Now:yyyy-MM-dd HH:mm}");
        report.Add($"Added a tag to {added.Count} device prefab(s):");
        report.AddRange(added.Select(p => "  + " + p));
        report.Add($"Had one already (their own or their base's): {had.Count}");
        report.AddRange(had.Select(p => "    " + p));
        if (failed.Count > 0) { report.Add("FAILED:"); report.AddRange(failed.Select(p => "  ! " + p)); }
        string file = WriteReport("tags-step", report);
        if (failed.Count == 0)
            Debug.Log(LogTag + $"PASS: every device prefab wears its job tag ({added.Count} given one: {string.Join(", ", added.Select(Path.GetFileNameWithoutExtension))}; " +
                      $"{had.Count} had one). Undo: {TakeMenu.Substring(Menu.Length)}. {file}");
        else
            Debug.LogError(LogTag + $"FAILED: {string.Join("; ", failed)}. {file}");
    }

    [MenuItem(TakeMenu)]
    static void Take()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(LogTag + "FAILED: stop Play mode first."); return; }
        var taken = new List<string>();
        var failed = new List<string>();
        try
        {
            foreach (string path in DevicePrefabs())
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null || !Ours(asset.transform).Any()) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    // Only the ones this prefab itself added (a variant's inherited one is its base's to take off).
                    var mine = Ours(root.transform).Where(t => !PrefabUtility.IsPartOfPrefabInstance(t.gameObject) || PrefabUtility.IsAddedGameObjectOverride(t.gameObject)).ToList();
                    if (mine.Count == 0) continue;
                    foreach (Transform t in mine) UnityEngine.Object.DestroyImmediate(t.gameObject);
                    PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                    if (saved) taken.Add(path);
                    else failed.Add(path + " (not saved)");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            AssetDatabase.SaveAssets();
        }
        catch (Exception e)
        {
            failed.Add("stopped: " + e.Message);
        }
        if (failed.Count == 0)
            Debug.Log(LogTag + $"PASS: took off the tags Tags 1 gave, from {taken.Count} prefab(s): {string.Join(", ", taken.Select(Path.GetFileNameWithoutExtension))} " +
                      "(the game still tags a device without one as it spawns).");
        else
            Debug.LogError(LogTag + $"FAILED: {string.Join("; ", failed)}");
    }

    [MenuItem(GiveMenu, true)]
    [MenuItem(TakeMenu, true)]
    [MenuItem(LabMenu, true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // The children Tags 1 adds: by their name, with a JobMarker and nothing else on them.
    static IEnumerable<Transform> Ours(Transform root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t == root || t.name != JobMarker.AddedByTheStep) continue;
            Component[] parts = t.GetComponents<Component>();
            if (parts.Length == 2 && t.GetComponent<JobMarker>() != null && t.childCount == 0) yield return t;
        }
    }

    // Every device prefab under Assets: a DeviceDefinition and a job (JobBase) on its root. Bases before their variants, so a
    // variant inherits its base's new tag instead of gaining one of its own.
    static List<string> DevicePrefabs()
    {
        var found = new List<(string path, int depth)>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.GetComponent<DeviceDefinition>() == null || asset.GetComponent<JobBase>() == null) continue;
            int depth = 0;
            for (GameObject g = asset; g != null && depth < 8; depth++)
            {
                if (PrefabUtility.GetPrefabAssetType(g) != PrefabAssetType.Variant) break;
                g = PrefabUtility.GetCorrespondingObjectFromSource(g);
            }
            found.Add((path, depth));
        }
        return found.OrderBy(f => f.depth).ThenBy(f => f.path, StringComparer.Ordinal).Select(f => f.path).ToList();
    }

    static string WriteReport(string name, List<string> lines)
    {
        try
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "HUD"));
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder, $"{name}-{DateTime.Now:yyyy-MM-dd_HHmmss}.txt");
            File.WriteAllLines(file, lines);
            return file;
        }
        catch (Exception e)
        {
            return "(the report couldn't be written: " + e.Message + ")";
        }
    }

    // ---------- Tags 2: the lab ----------

    // A lab session on the lab's own Day 2 save (never his playtest save), the autopilot off: Grace's return and a walk-in, their
    // devices on the tray, and DeviceTagsCheck holds every tag to its ticket's colour, in the code and in the pixels.
    [MenuItem(LabMenu)]
    static void Lab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != Playtest4Shared.ScenePath)
        {
            Debug.LogError(LogTag + "Open the café scene (" + Playtest4Shared.ScenePath + ") first.");
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        SaveCheckpointStorage.Write(path, new SaveData { day = 2, money = 600, cups = 40, beans = 40, dayCompleted = false });
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.DeleteKey(CafeLab.HumanSpeedKey);
        PlayerPrefs.SetInt(DeviceTagsCheck.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log(LogTag + "Every device wears its tag: a lab session on Day 2 that drives itself. Keep the Game view in front at 1920 x 1080 " +
                  $"and leave the mouse and keyboard alone until it reports. Lab save {path}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !PlayerPrefs.HasKey(DeviceTagsCheck.PendingKey)) return;
        PlayerPrefs.DeleteKey(DeviceTagsCheck.PendingKey);
        PlayerPrefs.Save();
    }
}
#endif
