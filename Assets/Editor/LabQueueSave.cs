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
        bool saved = EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        Debug.Log(Tag + (saved ? "PASS" : "FAIL") + $": {changed} changed scene(s) saved, and the changed assets.");
    }
}
#endif
