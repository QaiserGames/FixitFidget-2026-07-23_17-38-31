#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
}
#endif
