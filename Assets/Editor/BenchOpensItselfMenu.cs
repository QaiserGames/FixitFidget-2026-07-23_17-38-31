#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// THE BENCH OPENS ITSELF: A PLAY CHECK (7 Nov 2026; his playtest of 6 Nov, M07; his pick N4 a; BenchOpensItselfCheck says what
// it checks)
//
//   Fixit Fidget > Bench > Bench 12 - The bench opens itself (lab, a check)
//
// A lab session on a fresh Day 1 (the lab's own save; your playtest save is not used), the autopilot off: Grace comes in as she
// does on Day 1, and the check takes her job and sets her camera down on the bench with a virtual pad, from above and from
// first person; then the thrift find, which opens its own close-up when it lands (Builder C's request, 7 Nov 2026: the bench
// adds nothing to it). It measures and photographs; it changes nothing in the scene. Keep the Game view in front (a virtual
// pad's presses arrive only then).
// ---------------------------------------------------------------------------
static class BenchOpensItselfMenu
{
    const string Menu = "Fixit Fidget/Bench/Bench 12 - The bench opens itself (lab, a check)";
    const string Tag = "[Bench opens itself]";

    [MenuItem(Menu)]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != AcesCafeLayoutSetup.ScenePath)
        {
            Debug.LogError(Tag + " Open the café scene (" + AcesCafeLayoutSetup.ScenePath + ") first.");
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        SaveCheckpointStorage.Write(path, new SaveData());   // a fresh game: Day 1's morning, in the lab's own save
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(BenchOpensItselfCheck.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log(Tag + " A lab session on a fresh Day 1: Grace's camera set down on the bench by a virtual pad, from above and from " +
                  "first person, then the thrift find sent from its shelf (about two minutes, most of it waiting for Grace). Keep the Game view in front and leave the mouse and " +
                  $"keyboard alone until it reports. Test save {path}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(Menu, true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (PlayerPrefs.GetInt(BenchOpensItselfCheck.PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(BenchOpensItselfCheck.PendingKey);
        PlayerPrefs.Save();
    }
}
#endif
