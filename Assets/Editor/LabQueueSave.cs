#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// SAVE FROM THE LAB QUEUE (2 Nov 2026, the integrator, his Mac at night)
//
// A step "(scene, with Undo)" (Buttons 2, say) leaves the café scene changed and unsaved, and with his screen locked nothing can
// press File › Save; the start screen lab then waits for a saved scene, because it reloads the scene from disk and checks what
// comes back. The queue can press this instead: an `edit` entry for it saves the open scenes and the project's changed assets,
// as File › Save and File › Save Project would, and says what it saved. Never in Play Mode.
//
//   Fixit Fidget › Lab queue › Save the open scenes and assets (as File › Save)
//   Its last line: "[Save] PASS: <n> changed scene(s) saved, and the changed assets." or "[Save] FAIL: …"
//
// 16 NOV 2026 (round 1b). The start screen's lab refused a second time ("Save the scene first"), in the middle of a full run, and
// this time no step had left the scene changed: something had, unseen, and the queue then waited out the lab's whole ten minutes.
// Saving blind would write whatever it was into his scene; so, before a save, the queue can now ASK, and it can put the scene
// back as its file has it:
//
//   Fixit Fidget › Lab queue › What is unsaved in the open scenes (read-only)
//     Changes nothing. For each scene with unsaved changes: the objects and components Unity holds as changed (by their paths),
//     and a copy of the scene as it stands now in Temp/LabQueueUnsaved/<name>.unsaved.unity, to compare with the scene's file
//     line by line (SaveScene's copy leaves the scene, its path and its unsaved mark as they were). The list is written to
//     Logs/LabQueue/unsaved-<time>.txt.
//     Its last line: "[Unsaved] PASS: nothing is unsaved." or "[Unsaved] DIRTY: <n> scene(s) …" or "[Unsaved] FAIL: …"
//
//   Fixit Fidget › Lab queue › Put the open scene back as its file has it (what is unsaved is dropped)
//     For a scene changed by a tool's side effect, not by hand: read the list above FIRST. It writes the same list and the same
//     copy (and refuses when the copy can't be written: the copy is the way back), then opens the scene's file again. One open
//     scene only. Never in Play Mode.
//     Its last line: "[Scene back] PASS: …" or "[Scene back] FAIL: …"
// ---------------------------------------------------------------------------
public static class LabQueueSave
{
    const string MenuPath = "Fixit Fidget/Lab queue/Save the open scenes and assets (as File › Save)";
    const string Tag = "[Save] ";

    [MenuItem(MenuPath)]
    static void Save()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.Log(Tag + "FAIL: Play Mode is on, so nothing was saved.");
            return;
        }
        int changed = 0;
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            if (EditorSceneManager.GetSceneAt(i).isDirty) changed++;
        // 9 Nov 2026: a lab that ended at the day's end left Time.timeScale at 0 (DayClock pauses the day there), the editor keeps a
        // play session's time scale after it, and this save wrote it into ProjectSettings/TimeManager.asset (m_TimeScale: 0, found
        // in his working tree at Round 6's commit). The project's time scale is 1; it is put back before anything is saved.
        if (!Mathf.Approximately(Time.timeScale, 1f))
        {
            Debug.Log(Tag + $"the editor's time scale was {Time.timeScale:0.##} (a lab left it): put back to 1 before saving.");
            Time.timeScale = 1f;
        }
        bool saved = EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log(Tag + (saved ? "PASS" : "FAIL") + $": {changed} changed scene(s) saved, and the changed assets.");
    }

    // ------------------------------------------------------------------ 16 Nov 2026 (round 1b): what is unsaved, and the scene put back

    const string UnsavedMenu = "Fixit Fidget/Lab queue/What is unsaved in the open scenes (read-only)";
    const string BackMenu = "Fixit Fidget/Lab queue/Put the open scene back as its file has it (what is unsaved is dropped)";
    const string UnsavedTag = "[Unsaved] ", BackTag = "[Scene back] ";
    const string CopyFolder = "Temp/LabQueueUnsaved";
    const int NamedAtMost = 400;   // changed objects named in the list; past this only counted

    [MenuItem(UnsavedMenu)]
    static void Unsaved()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.Log(UnsavedTag + "FAIL: Play Mode is on, so nothing was read.");
            return;
        }
        int scenes = Read(out int objects, out int copies, out string file);
        Debug.Log(UnsavedTag + (scenes == 0
            ? "PASS: nothing is unsaved."
            : $"DIRTY: {scenes} scene(s) with unsaved changes, {objects} changed object(s) and component(s) named, {copies} cop{(copies == 1 ? "y" : "ies")} " +
              $"as it stands in {CopyFolder}. The list: {file}. Nothing was saved or changed."));
    }

    [MenuItem(BackMenu)]
    static void Back()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.Log(BackTag + "FAIL: Play Mode is on, so nothing was done.");
            return;
        }
        if (EditorSceneManager.sceneCount != 1)
        {
            Debug.Log(BackTag + $"FAIL: {EditorSceneManager.sceneCount} scenes are open; this puts back one open scene only.");
            return;
        }
        Scene scene = EditorSceneManager.GetSceneAt(0);
        if (!scene.isDirty)
        {
            Debug.Log(BackTag + "PASS: nothing is unsaved in " + scene.path + ", so it was left as it is.");
            return;
        }
        if (string.IsNullOrEmpty(scene.path) || !File.Exists(Path.Combine(Project, scene.path)))
        {
            Debug.Log(BackTag + "FAIL: the open scene has no file to go back to.");
            return;
        }
        string path = scene.path;
        Read(out int objects, out int copies, out string file);
        if (copies != 1)
        {
            Debug.Log(BackTag + "FAIL: the copy of the scene as it stands couldn't be written, so nothing was dropped. The list: " + file);
            return;
        }
        Scene opened = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        bool back = opened.IsValid() && !opened.isDirty;
        Debug.Log(BackTag + (back ? "PASS" : "FAIL") + $": {path} opened again from its file; {objects} changed object(s) and component(s) were dropped " +
                  $"(named in {file}; the scene as it stood is in {CopyFolder}).");
    }

    /// <summary>
    /// Whether a scene marked as unsaved would be written exactly as its file is. Unity marks a scene after a Play session and when
    /// the fonts are warmed (16 Nov 2026: 251 objects held as changed, the walkers' skinned meshes and the signs' texts, and the
    /// scene as it stood was its file byte for byte), so the mark alone says nothing. The scene is written to a copy
    /// (Temp/LabQueueUnsaved; the scene, its path and its mark stay as they were) and the copy compared with the file. False when
    /// anything differs or can't be read; <paramref name="what"/> says which.
    /// </summary>
    public static bool MarkedOnly(Scene scene, out string what)
    {
        what = "";
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path)) { what = "the scene has no file"; return false; }
        string copy = CopyFolder + "/" + Path.GetFileNameWithoutExtension(scene.path) + ".unsaved.unity";
        try
        {
            Directory.CreateDirectory(Path.Combine(Project, CopyFolder));
            if (!EditorSceneManager.SaveScene(scene, copy, true)) { what = "a copy of the scene as it stands couldn't be written"; return false; }
            byte[] now = File.ReadAllBytes(Path.Combine(Project, copy)), kept = File.ReadAllBytes(Path.Combine(Project, scene.path));
            if (now.Length != kept.Length)
            {
                what = $"a save would change the file ({kept.Length} bytes now, {now.Length} as it stands; the scene as it stands: {copy})";
                return false;
            }
            for (int i = 0; i < now.Length; i++)
                if (now[i] != kept[i])
                {
                    what = $"a save would change the file (it differs from byte {i}; the scene as it stands: {copy})";
                    return false;
                }
            what = "a save would write the file exactly as it is (Unity's mark only)";
            return true;
        }
        catch (Exception e)
        {
            what = "the scene as it stands couldn't be compared with its file (" + e.GetType().Name + ")";
            return false;
        }
    }

    // The unsaved scenes, their changed objects named into a file, and a copy of each as it stands. Returns how many scenes.
    static int Read(out int objects, out int copies, out string file)
    {
        objects = 0;
        copies = 0;
        var report = new StringBuilder();
        var dirty = new List<Scene>();
        for (int i = 0; i < EditorSceneManager.sceneCount; i++)
        {
            Scene scene = EditorSceneManager.GetSceneAt(i);
            if (scene.isDirty) dirty.Add(scene);
        }
        report.AppendLine("What is unsaved in the open scenes, " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) +
                          $": {dirty.Count} of {EditorSceneManager.sceneCount} scene(s).");
        // The changed objects first (the copy is written after, in case writing one touches Unity's marks).
        foreach (Scene scene in dirty)
        {
            report.AppendLine();
            report.AppendLine("Scene: " + (string.IsNullOrEmpty(scene.path) ? "(never saved)" : scene.path));
            int named = 0, here = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (EditorUtility.IsDirty(t.gameObject))
                    {
                        here++;
                        if (named++ < NamedAtMost) report.AppendLine("  changed: " + PathOf(t) + "  (the object: its name, layer, tag or whether it is on)");
                    }
                    foreach (Component c in t.GetComponents<Component>())
                    {
                        if (c == null || !EditorUtility.IsDirty(c)) continue;
                        here++;
                        if (named++ < NamedAtMost) report.AppendLine("  changed: " + PathOf(t) + "  (" + c.GetType().Name + ")");
                    }
                }
            if (here > NamedAtMost) report.AppendLine($"  ...and {here - NamedAtMost} more.");
            if (here == 0) report.AppendLine("  no object or component is held as changed: something was added or removed, or the scene was only marked.");
            objects += here;
        }
        foreach (Scene scene in dirty)
        {
            if (string.IsNullOrEmpty(scene.path)) continue;
            string copy = CopyFolder + "/" + Path.GetFileNameWithoutExtension(scene.path) + ".unsaved.unity";
            bool wrote = false;
            try
            {
                Directory.CreateDirectory(Path.Combine(Project, CopyFolder));
                wrote = EditorSceneManager.SaveScene(scene, copy, true) && File.Exists(Path.Combine(Project, copy));
            }
            catch (Exception e)
            {
                report.AppendLine("The copy of " + scene.path + " couldn't be written (" + e.GetType().Name + ": " + e.Message + ").");
            }
            if (wrote) copies++;
            report.AppendLine(wrote ? "As it stands now: " + copy + " (compare with " + scene.path + ")" : "No copy of " + scene.path + " as it stands (Unity wouldn't write one there).");
            report.AppendLine("Still unsaved after the copy: " + (scene.isDirty ? "yes (as it should be)" : "NO: the copy cleared the mark"));
        }
        file = "Logs/LabQueue/unsaved-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + ".txt";
        try
        {
            Directory.CreateDirectory(Path.Combine(Project, "Logs/LabQueue"));
            File.WriteAllText(Path.Combine(Project, file), report.ToString());
        }
        catch (Exception e)
        {
            file = "(the list couldn't be written: " + e.GetType().Name + ")";
        }
        return dirty.Count;
    }

    // The project's folder (Assets' parent): the files here are named from it, as Unity names a scene's.
    static string Project => Path.GetDirectoryName(Application.dataPath);

    static string PathOf(Transform t)
    {
        var names = new List<string>();
        for (Transform p = t; p != null; p = p.parent) names.Add(p.name);
        names.Reverse();
        return string.Join("/", names);
    }
}
#endif
