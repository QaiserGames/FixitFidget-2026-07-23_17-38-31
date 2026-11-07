#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// FIXIT FIDGET > DAYS > LAB - THE TILL RINGS THE ORDER (DAY 2) (7 Nov 2026, Round 3 fix 3.7; TillCheck says what it proves)
//
// His notes of 6 Nov (Day 2, first person): M50 "the cash register literally sits right in front of one of the intake tray" and
// M51 "It goes from 0 to 6, which really feels weird." A lab session on the lab's own save (Day 2, never his playtest save), the
// autopilot off; the check drives it: hands off the mouse and keyboard until it reports. Run Playtest 4 › Tray › 3 first (the
// till's slot last), or its first leg reports the device behind the till, as it should.
// ---------------------------------------------------------------------------
static class TillCheckSteps
{
    const string MenuPath = "Fixit Fidget/Days/Lab - The till rings the order (Day 2)";
    const string Tag = "[Till check] ";

    [MenuItem(MenuPath)]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != Playtest4Shared.ScenePath)
        {
            Debug.LogError(Tag + "FAILED: open the café scene (" + Playtest4Shared.ScenePath + ") first.");
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        // Day 2 with the labs' usual money and stock (WaitingJobsSteps' own start): Grace back for her shutter, her latte in mind.
        SaveCheckpointStorage.Write(path, new SaveData { day = 2, money = 600, cups = 40, beans = 40, dayCompleted = false });
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.DeleteKey(CafeLab.HumanSpeedKey);
        PlayerPrefs.SetInt(TillCheck.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log(Tag + "the till rings the order: a lab session on Day 2 that drives itself. Keep the Game view in front and leave the " +
                  $"mouse and keyboard alone until it reports. Lab save {path}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(MenuPath, true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!PlayerPrefs.HasKey(TillCheck.PendingKey)) return;
        PlayerPrefs.DeleteKey(TillCheck.PendingKey);
        PlayerPrefs.Save();
    }
}
#endif
