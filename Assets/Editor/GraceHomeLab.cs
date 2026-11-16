#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// GRACE'S NEW HOUSE, WALKED AT NIGHT (lab, nothing kept; 16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md §3, §7)
//
// Fixit Fidget > Night > Grace's new house 4 - Walk through it at night (lab, nothing kept): a lab session on a test save (Day 5, a
// Friday; his playtest save is never used), the night begun, Ace on the pavement at her door (GraceHouse's lab start). The house
// walked is the one that ships: the scene's own once step 5 has put it there, till then a copy of its prefab (step 3) for the
// session (her old rooms switched off for it; both undone when Play stops). Nothing is built or imported while playing. She is
// sent out for the night (her lamps all on for the photos), and GraceHomeWalkLab walks it: in through her door (the blink, the
// camera's cut), along every one of Ace's ways on both floors with the stairs between, a push at her kitchen counter, the house
// view from four sides on each floor, a look out of her bay, out again; stuck spots, time in the air, the camera's distance at
// each blink, the frame time; photos from the game's own cameras (first person and the house view). The end line is
// "[Grace's new house] Walk: PASS" or "Walk: FAILED, N problem(s)". Photos and the report: Logs/Night/grace-home-walk-<time>/.
// ---------------------------------------------------------------------------
[InitializeOnLoad]
static class GraceHomeLab
{
    const string Key = "FixitFidget.GraceHome.WalkLab";

    static GraceHomeLab() => EditorApplication.playModeStateChanged += Changed;

    [MenuItem("Fixit Fidget/Night/Grace's new house 4 - Walk through it at night (lab, nothing kept)")]
    static void Start()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try
        {
            CityPackChecks.RequireScene();
            if (GraceHomeBuild.Find().old == null) throw new InvalidOperationException("no GraceHouse (her old rooms) in this scene: open the café's scene.");
        }
        catch (Exception e)
        {
            Debug.LogError(GraceHomeBuild.Tag + "Walk: FAILED, couldn't start: " + e.Message);
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        var facts = new List<NotebookFactData>();
        foreach (NotebookFactData fact in NotebookEntries.GraceIntake(NotebookEntries.GraceName)) { fact.day = 1; facts.Add(fact); }
        SaveCheckpointStorage.Write(path, new SaveData
        {
            day = 5, money = 600, cups = 40, beans = 40, dayCompleted = false, notebook = facts.ToArray(),
            night = new NightSaveData { nights = 1, trophies = new[] { NightThings.GraceGnome } },
        });
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(NightWalk.PendingKey, 1);
        PlayerPrefs.SetInt(GraceHouse.LabKey, 1);
        PlayerPrefs.Save();
        SessionState.SetBool(Key, true);
        Debug.Log(GraceHomeBuild.Tag + $"Walk lab: a lab session on a test save (Day 5; {path}); your playtest save is not used. The house walked is " +
                  "the scene's own, or a copy of its prefab for the session. Leave the mouse and keyboard alone for a few minutes.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("Fixit Fidget/Night/Grace's new house 4 - Walk through it at night (lab, nothing kept)", true)]
    static bool CanStart() => !EditorApplication.isPlayingOrWillChangePlaymode;

    const string AsyncKey = "FixitFidget.GraceHome.WalkLab.AsyncShaders", HouseKey = "FixitFidget.GraceHome.HouseNextPlay";

    /// <summary>
    /// For any lab of her night (Break-ins 7, Night 2's cups, the scare...): call this from the lab's menu just before it enters
    /// Play. The Play session that follows then has her new house as it ships: the scene's own once step 5 has put it there;
    /// till then a copy of its prefab (step 3), her old rooms switched off for the session as step 5 leaves them. Shaders compile
    /// up front for the session (photos). Nothing in the scene or the project changes; Play's end puts it all back.
    /// </summary>
    public static void UseTheNewHouseNextPlay() => SessionState.SetBool(HouseKey, true);

    static void Changed(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Key, false);
            SessionState.SetBool(HouseKey, false);
            // Shaders compile in the background again, if the lab had switched that off (and it was on before).
            if (SessionState.GetBool(AsyncKey, false)) { ShaderUtil.allowAsyncCompilation = true; SessionState.SetBool(AsyncKey, false); }
            return;
        }
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        bool walk = SessionState.GetBool(Key, false), house = walk || SessionState.GetBool(HouseKey, false);
        SessionState.SetBool(Key, false);
        SessionState.SetBool(HouseKey, false);
        if (!house) return;
        // For the lab's photos, shaders compile before they're drawn: a material seen for the first time is otherwise drawn in
        // the editor's cyan stand-in for a moment (her nets in the first photo of 16 Nov). The editor only; put back after Play.
        if (ShaderUtil.allowAsyncCompilation) { SessionState.SetBool(AsyncKey, true); ShaderUtil.allowAsyncCompilation = false; }
        try
        {
            GraceHouse there = HouseForTheSession(out string what);
            if (walk)
            {
                var lab = there.gameObject.AddComponent<GraceHomeWalkLab>();
                lab.what = what;
            }
            Debug.Log(GraceHomeBuild.Tag + (walk ? "Walk lab: walking " : "This Play session's house: ") + what + ".");
        }
        catch (Exception e)
        {
            Debug.LogError(GraceHomeBuild.Tag + (walk ? "Walk: FAILED, " : "") + "the house couldn't be put in the session: " + e.Message + "\n" + e);
        }
    }

    // The house as it ships, walked: the one in the scene if it's there (Grace's new house 5), else a copy of its prefab (Grace's new
    // house 3) for this Play session only, her old rooms switched off for it as step 5 leaves them (Play's end puts both back).
    // Nothing is built or imported while playing (the QA read of 16 Nov: the lab had walked a house built in Play, not the prefab;
    // and a second house would have stood on the first once step 5 had run).
    static GraceHouse HouseForTheSession(out string what)
    {
        GraceHomeBuild.Scene scene = GraceHomeBuild.Find();
        GraceHouse there = null;
        foreach (GraceHouse h in Object.FindObjectsByType<GraceHouse>(FindObjectsInactive.Include))
            if (h != null && h.cell && h.gameObject.scene.IsValid()) { there = h; break; }
        what = "the house in the scene (Grace's new house 5)";
        if (there == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GraceHomeScene.PrefabPath);
            if (prefab == null) throw new InvalidOperationException("no prefab at " + GraceHomeScene.PrefabPath + ": run Grace's new house 3 first");
            if (scene.old == null) throw new InvalidOperationException("no GraceHouse (her old rooms) in the playing scene");
            scene.old.gameObject.SetActive(false);
            GameObject copy = Object.Instantiate(prefab, GraceHomeBuild.CellAt, scene.rotation);
            copy.name = prefab.name;
            there = copy.GetComponent<GraceHouse>();
            if (there == null) throw new InvalidOperationException("the prefab has no GraceHouse on its root");
            what = "a copy of its prefab for this Play session only (her old rooms off for it, as step 5 leaves them)";
        }
        else if (!there.gameObject.activeInHierarchy) throw new InvalidOperationException("the house in the scene is switched off");
        return there;
    }
}
#endif
