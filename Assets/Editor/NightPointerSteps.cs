#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// FIXIT FIDGET > NIGHT > NIGHT POINTER - PLAY CHECK (his playtest of 6 Nov 2026; his picks n6 a and n5 a)
//
// Starts NightPointerCheck in a lab Play session from Day 2's recap, on the Night 2 lab's own made-up save (NightTwoSteps.DayTwoRecap:
// the man met, Barnaby given, the cups next). It drives Night 2 itself, a virtual pad in hand, and checks the notebook key's three
// seconds of the way (no arrow otherwise; from above and in first person) and the page's task (big, first, the Now line's words).
// About two minutes. Your playtest save is never used: the lab writes its own. Nothing in the scene changes.
// ---------------------------------------------------------------------------
internal static class NightPointerSteps
{
    const string Menu = "Fixit Fidget/Night/Night pointer - Play check (lab, drives itself)";
    const string Tag = "[Night pointer check] ";

    [MenuItem(Menu)]
    static void PlayCheck()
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
        SaveCheckpointStorage.Write(path, NightTwoSteps.DayTwoRecap(0));
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(NightPointerCheck.PendingKey, 1);
        PlayerPrefs.DeleteKey(NightTwoCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightZeroCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightOneCheck.PendingKey);
        PlayerPrefs.Save();
        Debug.Log(Tag + "Night pointer play check: from Day 2's recap it drives Night 2 itself with a virtual pad (about two minutes): the " +
                  "notebook key's three seconds of the way, from above and in first person, and the page's task. Keep the Game view in front " +
                  $"and leave the mouse and keyboard alone. Test save {path}; your playtest save is not used.");
        GraceHomeLab.UseTheNewHouseNextPlay();   // her new house as it ships (16 Nov 2026): the scene's, or a copy of its prefab
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(Menu, true)]
    static bool CanPlay() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A check request that never became a Play session must not make the next lab session a check.
    [InitializeOnLoadMethod]
    static void ClearStaleCheckRequest()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && PlayerPrefs.HasKey(NightPointerCheck.PendingKey))
        {
            PlayerPrefs.DeleteKey(NightPointerCheck.PendingKey);
            PlayerPrefs.Save();
        }
    }
}
#endif
