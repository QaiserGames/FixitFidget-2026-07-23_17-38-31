#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// FIXIT FIDGET > NIGHT > NIGHT LOOK - THE SWEEP (16 Nov 2026, Round 2, the night's look part one: the street's dark and the bins' lid)
//
// Starts NightLookSweep in a lab Play session on the Night 0 lab's own made-up save (NightOneSteps.DayOneRecap, as Night 0 - Play
// check), her house as it ships (GraceHomeLab.UseTheNewHouseNextPlay). It drives itself: three roof places and one first-person place
// at twelve candidates of the night's light (CafeDaylight.NightLook), then the bins' close camera at the lamp's and the lids' candidates
// (NightZero.LampScale, NightZeroSet.LidShade), each photographed and measured. About two minutes. Your playtest save is never used:
// the lab writes its own. Nothing in the scene changes, and every value is put back at the end.
// ---------------------------------------------------------------------------
internal static class NightLookSweepMenu
{
    const string Menu = "Fixit Fidget/Night/Night look - the sweep (lab, drives itself)";
    const string Tag = "[Night look sweep] ";

    [MenuItem(Menu)]
    static void Sweep()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try
        {
            CityPackChecks.RequireScene();
            if (Object.FindAnyObjectByType<NightZeroSet>(FindObjectsInactive.Include) == null)
                throw new InvalidOperationException("There are no bins in the scene yet (Fixit Fidget > Night > Bins 1).");
            if (Object.FindAnyObjectByType<NightWalk>(FindObjectsInactive.Include) == null)
                throw new InvalidOperationException("There is no night walk in the scene yet (Fixit Fidget > Night > Night walk 1).");
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + e.Message);
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        SaveCheckpointStorage.Write(path, NightOneSteps.DayOneRecap());
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(NightLookSweep.PendingKey, 1);
        PlayerPrefs.DeleteKey(NightZeroCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightOneCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightTwoCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightPointerCheck.PendingKey);
        PlayerPrefs.Save();
        Debug.Log(Tag + "The night's look, swept: from Day 1's recap into Night 0, three roof places and one in first person at twelve candidates, " +
                  "then the bins' lid at six lamp and lid settings twice (about two minutes). Keep the Game view in front at 1920 x 1080 and leave the " +
                  $"mouse and keyboard alone. Test save {path}; your playtest save is not used.");
        GraceHomeLab.UseTheNewHouseNextPlay();   // her new house as it ships (16 Nov 2026): the scene's, or a copy of its prefab
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(Menu, true)]
    static bool CanSweep() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A sweep request that never became a Play session must not make the next lab session a sweep.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && PlayerPrefs.HasKey(NightLookSweep.PendingKey))
        {
            PlayerPrefs.DeleteKey(NightLookSweep.PendingKey);
            PlayerPrefs.Save();
        }
    }
}
#endif
