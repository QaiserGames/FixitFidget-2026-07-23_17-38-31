#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// WORLD LOOKS: THE LAB'S MENU (playtest 1 Nov 2026, Round 0)
//
//   Fixit Fidget › Playtest › World looks - play check (lab, drives itself)   (WorldLooksCheck)
//
// The passing birds cast no shadow, no world text draws through walls (Grace's photo caption), and nobody but the man at the
// bins wears his look (nor its look-alike outfit). A lab session on a fresh Day 1 in the lab's own save (your playtest save is
// not used), the lab's autopilot off, with Grace's reunion print in the save's memory so her photo hangs (if the scene has her
// showcase). About a minute; keep the Game view in front and leave the mouse and keyboard alone until it reports.
// Nothing in the scene changes.
// ---------------------------------------------------------------------------
static class WorldLooksSteps
{
    const string Menu = "Fixit Fidget/Playtest/World looks - play check (lab, drives itself)";
    const string Tag = "[World looks] ";

    [MenuItem(Menu)]
    static void Lab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != AcesCafeLayoutSetup.ScenePath)
        {
            Debug.LogError(Tag + "Open the café scene (" + AcesCafeLayoutSetup.ScenePath + ") first.");
            return;
        }
        // A fresh game in the lab's own save, with only Grace's print given (her photo hangs; nothing else of her story is set).
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        var data = new SaveData
        {
            regularMemories = new[]
            {
                new RegularMemoryData
                {
                    profileId = GraceCameraEpisode.ProfileId,
                    gracePhotoClaimed = true,
                    gracePhotoVariant = nameof(GracePhotoOutcome.Clear),
                },
            },
        };
        SaveCheckpointStorage.Write(path, data);
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(WorldLooksCheck.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log(Tag + "World looks: a lab session on a fresh Day 1 that checks the birds' shadows, world text through walls and the " +
                  "man at the bins' look by itself. Keep the Game view in front and leave the mouse and keyboard alone until it reports. " +
                  $"Test save {path}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(Menu, true)]
    static bool CanStart() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!PlayerPrefs.HasKey(WorldLooksCheck.PendingKey)) return;
        PlayerPrefs.DeleteKey(WorldLooksCheck.PendingKey);
        PlayerPrefs.Save();
    }
}
#endif
