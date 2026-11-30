#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE CAFÉ'S STAGE - ITS LAB'S MENU (29 Nov 2026, "the café is the baby"; CafeStage, CafeStageLab)
//
//   Fixit Fidget > Café > Stage - the stars' pieces (lab, drives itself)   (CafeStageLab, Play Mode)
//
// A lab session on the stage's own save (Day 2, $240 in the till, ONE star, the reputation one loved review short of the
// second star, and no count of arrivals in it: a save from before the stage; your playtest save is not used), the autopilot
// off. The check stands 0 to 5 stars' things on the shop front and photographs each from the roof and in first person (behind
// the till, on the pavement, across the street), plays star 2's arrival by hand in both views, then closes the day on a new
// star and opens tomorrow, where the things arrive by themselves. Keep the Game view in front (1920 x 1080) and leave the
// mouse, the keyboard and the pad alone until it reports (about two minutes). The report and its photos go to
// Logs/CafeStage/stage-<time>/.
// ---------------------------------------------------------------------------
static class CafeStageSteps
{
    const string Menu = "Fixit Fidget/Café/Stage - the stars' pieces (lab, drives itself)";
    const string Tag = "[Café stage] ";

    [MenuItem(Menu)]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try { CityPackChecks.RequireScene(); }
        catch (Exception e)
        {
            Debug.LogError(Tag + e.Message);
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        // One star, one loved review (+2) short of the second: read from the ladder, never copied.
        int reputation = ReputationRules.StarThresholds[CafeStageLab.SaveStars] - 1;
        SaveCheckpointStorage.Write(path, new SaveData
        {
            day = CafeStageLab.SaveDay, money = 240, cups = 40, beans = 40, dayCompleted = false,
            reputation = reputation, starsEarned = CafeStageLab.SaveStars,
        });
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(CafeStageLab.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log(Tag + $"The stars' pieces: a lab session on a Day {CafeStageLab.SaveDay} test save with {CafeStageLab.SaveStars} star and {reputation} reputation ({path}); " +
                  "your playtest save is not used. Keep the Game view in front at 1920 x 1080 and leave the mouse, the keyboard and the pad alone for about two minutes; " +
                  "the photos and the report go to Logs/CafeStage/stage-<time>/.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(Menu, true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && PlayerPrefs.HasKey(CafeStageLab.PendingKey))
        {
            PlayerPrefs.DeleteKey(CafeStageLab.PendingKey);
            PlayerPrefs.Save();
        }
    }
}
#endif
