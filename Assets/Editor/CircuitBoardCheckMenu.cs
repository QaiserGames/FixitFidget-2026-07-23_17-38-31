#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// THE CIRCUIT BOARD ON SCREEN: A PLAY CHECK (his playtest of 1 Nov 2026: the board drawn under the bench top, so no circuit
// repair could be done; CircuitBoardCheck says what it checks)
//
//   Fixit Fidget > Bench > Bench 10 - The circuit board on screen (lab, a check)
//
// A lab session on a fresh Day 1 (the lab's own save; your playtest save is not used), the autopilot off, the check driving
// itself. It measures and photographs; it changes nothing in the scene. Keep the Game view in front: the charge only runs
// with the game in front (the check moves it by hand otherwise).
// ---------------------------------------------------------------------------
static class CircuitBoardCheckMenu
{
    const string Menu = "Fixit Fidget/Bench/Bench 10 - The circuit board on screen (lab, a check)";
    const string Tag = "[Circuit board check]";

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
        PlayerPrefs.SetInt(CircuitBoardCheck.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log(Tag + " A lab session on a fresh Day 1 that checks by itself. Keep the Game view in front and leave the mouse " +
                  $"and keyboard alone until it reports. Test save {path}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(Menu, true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (PlayerPrefs.GetInt(CircuitBoardCheck.PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(CircuitBoardCheck.PendingKey);
        PlayerPrefs.Save();
    }
}
#endif
