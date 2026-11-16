#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// BREAK-INS, CHUNK C: GRACE AT HOME (6 Oct 2026; claude/chunk-c-grace-at-home-plan.md). 16 NOV 2026: HER NEW HOUSE.
//
//   Fixit Fidget > Night > Break-ins 6 - Put Grace at home (scene)                 RETIRED (does nothing; says why)
//   Fixit Fidget > Night > Break-ins 6 - Take Grace back out (scene)               RETIRED (does nothing; says why)
//   Fixit Fidget > Night > Break-ins 7 - Grace at home: her night and her eyes and ears (lab, a check)
//   Fixit Fidget > Night > Break-ins 7 - Grace at home: her Thursday (lab, a check)
//   Fixit Fidget > Night > Break-ins 7 - Grace at home: her front window (lab, a check)   (playtest 4's ★1, 12 Oct)
//   Fixit Fidget > Night > Break-ins 7 - Grace at home: the scare on the way out (lab, a check)   (Round 4, 7 Nov 2026)
//   Fixit Fidget > Night > Break-ins 8 - Grace's cover (lab, a check)     (playtest 3 session 5, 9 Oct)
//
// Her new house (claude/grace-house-kitpass-design-2026-11-16.md) brings her at home with it: GraceAtHome is on its prefab's root, and
// as it wakes it takes from her old rooms (switched off, never deleted) what lives on the street side: her look, her porch light, her
// windows' light on the pavement, her curtains, her way home. Break-ins 6 wired GraceAtHome into her old rooms; those rooms are no
// longer walked, so its two steps are retired: each stays on the menu, changes nothing, and says what replaced it (taking her back
// out would take away what her new house adopts from them).
//
// The labs (GraceAtHomeCheck) run on a test save only (Day 5, a Friday: her usual night; Day 4, a Thursday: her odd one; Day 2, a
// Tuesday, for the scare, so the morning after is her day); the playtest save is never touched. Each asks for her new house as it
// ships (GraceHomeLab.UseTheNewHouseNextPlay): the scene's own once Grace's new house 5 has put it there, till then a copy of its
// prefab (Grace's new house 3) for the Play session, her old rooms switched off for it. Nothing is built or imported while playing.
// The checks report to Logs/Night/grace-at-home-<mode>-<time>/; each ends "[Grace at home check] All N checks passed." or
// "[Grace at home check] N of M checks FAILED.".
// ---------------------------------------------------------------------------
internal static class GraceAtHomeSteps
{
    const string Tag = "[Break-ins 7] ";
    const string Menu = "Fixit Fidget/Night/";

    // ================================================================== retired (16 Nov 2026)

    [MenuItem(Menu + "Break-ins 6 - Put Grace at home (scene)")]
    static void Put() => Debug.Log("[Break-ins 6] Retired on 16 Nov 2026: Grace lives in her new house now (Fixit Fidget > Night > Grace's new house 3 " +
                                   "builds its prefab, with her at home on it; 5 puts it in the scene). This step changes nothing.");

    [MenuItem(Menu + "Break-ins 6 - Take Grace back out (scene)")]
    static void TakeOut() => Debug.Log("[Break-ins 6] Retired on 16 Nov 2026: her new house takes her look and her street-side lights from her old rooms " +
                                       "as it wakes, so they stay as they are (Grace's new house 6 takes the new house back out). This step changes nothing.");

    [MenuItem(Menu + "Break-ins 6 - Put Grace at home (scene)", true)]
    [MenuItem(Menu + "Break-ins 6 - Take Grace back out (scene)", true)]
    [MenuItem(Menu + "Break-ins 7 - Grace at home: her night and her eyes and ears (lab, a check)", true)]
    [MenuItem(Menu + "Break-ins 7 - Grace at home: her Thursday (lab, a check)", true)]
    [MenuItem(Menu + "Break-ins 7 - Grace at home: her front window (lab, a check)", true)]
    [MenuItem(Menu + "Break-ins 7 - Grace at home: the scare on the way out (lab, a check)", true)]
    [MenuItem(Menu + "Break-ins 8 - Grace's cover (lab, a check)", true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // ================================================================== the labs

    [MenuItem(Menu + "Break-ins 7 - Grace at home: her night and her eyes and ears (lab, a check)")]
    static void CheckHerNight() => StartCheck(GraceAtHomeCheck.Mode.Night, 5);

    [MenuItem(Menu + "Break-ins 7 - Grace at home: her Thursday (lab, a check)")]
    static void CheckHerThursday() => StartCheck(GraceAtHomeCheck.Mode.Thursday, 4);

    [MenuItem(Menu + "Break-ins 7 - Grace at home: her front window (lab, a check)")]
    static void CheckHerWindow() => StartCheck(GraceAtHomeCheck.Mode.Window, 5);

    [MenuItem(Menu + "Break-ins 8 - Grace's cover (lab, a check)")]
    static void CheckHerCover() => StartCheck(GraceAtHomeCheck.Mode.Cover, 5);

    // Round 4 (7 Nov 2026): Night 2, so that the morning after is Day 3, her day (she comes in at opening and her visit is cold).
    [MenuItem(Menu + "Break-ins 7 - Grace at home: the scare on the way out (lab, a check)")]
    static void CheckTheScare() => StartCheck(GraceAtHomeCheck.Mode.Scare, 2);

    // As Break-ins 3's lab (Ace on the pavement at her door at 11 PM, the break-ins on), on a test save whose day picks her
    // night: Day 5 is a Friday (her usual night), Day 4 a Thursday, Day 2 a Tuesday (her usual night; the next day hers).
    static void StartCheck(GraceAtHomeCheck.Mode mode, int day)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try
        {
            CityPackChecks.RequireScene();
            // Her old rooms hold her street side (her street door, her porch light, her look), and the prefab's copy is put where
            // they say; her new house is the scene's own, or its prefab.
            if (GraceHomeBuild.Find().old == null)
                throw new InvalidOperationException("no GraceHouse (her old rooms, which hold her street door) in this scene: open the café's scene.");
            bool inTheScene = false;
            foreach (GraceHouse h in Object.FindObjectsByType<GraceHouse>(FindObjectsInactive.Include))
                if (h != null && h.cell && h.gameObject.scene.IsValid()) inTheScene = true;
            if (!inTheScene && AssetDatabase.LoadAssetAtPath<GameObject>(GraceHomeScene.PrefabPath) == null)
                throw new InvalidOperationException($"her new house isn't built: no prefab at {GraceHomeScene.PrefabPath} and none in the scene " +
                                                    "(Fixit Fidget > Night > Grace's new house 3 - Build its prefab).");
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "Grace at home, a check: couldn't start: " + e.Message);
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        var facts = new List<NotebookFactData>();
        foreach (NotebookFactData fact in NotebookEntries.GraceIntake(NotebookEntries.GraceName)) { fact.day = 1; facts.Add(fact); }
        SaveCheckpointStorage.Write(path, new SaveData
        {
            day = day, money = 600, cups = 40, beans = 40, dayCompleted = false, notebook = facts.ToArray(),
            night = new NightSaveData { nights = 1, trophies = new[] { NightThings.GraceGnome } },
        });
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(NightWalk.PendingKey, 1);
        PlayerPrefs.SetInt(GraceHouse.LabKey, 1);
        PlayerPrefs.SetInt(GraceAtHomeCheck.PendingKey, (int)mode);
        PlayerPrefs.Save();
        string what = mode == GraceAtHomeCheck.Mode.Thursday ? "her Thursday" : mode == GraceAtHomeCheck.Mode.Cover ? "her cover"
            : mode == GraceAtHomeCheck.Mode.Window ? "her front window" : mode == GraceAtHomeCheck.Mode.Scare ? "the scare on the way out"
            : "her night and her eyes and ears";
        Debug.Log(Tag + $"Grace at home, a check ({what}): " +
                  $"a lab session on a test save (Day {day}, {Weekdays.Name(day)}; {path}); your playtest save is not used. Her new house as it ships " +
                  "(the scene's, or a copy of its prefab for the session). Leave the mouse and keyboard alone for a few minutes; the photos and the " +
                  "report go to Logs/Night/grace-at-home-<mode>-<time>/.");
        GraceHomeLab.UseTheNewHouseNextPlay();
        EditorApplication.EnterPlaymode();
    }

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && PlayerPrefs.HasKey(GraceAtHomeCheck.PendingKey))
        {
            PlayerPrefs.DeleteKey(GraceAtHomeCheck.PendingKey);
            PlayerPrefs.Save();
        }
    }
}
#endif
