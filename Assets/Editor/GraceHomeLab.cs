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
// Friday; his playtest save is never used), the night begun, Ace on the pavement at her door (GraceHouse's lab start). As the
// session starts, the house is built into the playing scene only (GraceHomeBuild; her old rooms switched off for the session,
// both undone when Play stops) with nobody home (her lamps all on), and GraceHomeWalkLab walks it: in through her door (the
// blink, the camera's cut), along every one of Ace's ways on both floors with the stairs between, out again; stuck spots, time in
// the air, the camera's distance at each blink; photos from the game's own cameras (first person and the house view). The end
// line is "[Grace's new house] Walk: PASS" or "Walk: FAILED, N problem(s)". Photos and the report: Logs/Night/grace-home-walk-<time>/.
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
        Debug.Log(GraceHomeBuild.Tag + $"Walk lab: a lab session on a test save (Day 5; {path}); your playtest save is not used. The house is built " +
                  "into the playing scene only. Leave the mouse and keyboard alone for a few minutes.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("Fixit Fidget/Night/Grace's new house 4 - Walk through it at night (lab, nothing kept)", true)]
    static bool CanStart() => !EditorApplication.isPlayingOrWillChangePlaymode;

    static void Changed(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode) { SessionState.SetBool(Key, false); return; }
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Key, false)) return;
        SessionState.SetBool(Key, false);
        try { BuildForTheSession(); }
        catch (Exception e)
        {
            Debug.LogError(GraceHomeBuild.Tag + "Walk: FAILED, the house couldn't be built for the session: " + e.Message + "\n" + e);
        }
    }

    // Into the playing scene only (Play's end throws it away): her old rooms off, the new house on, its walk lab on its root.
    static void BuildForTheSession()
    {
        GraceHomeBuild.Scene scene = GraceHomeBuild.Find();
        if (scene.old == null) throw new InvalidOperationException("no GraceHouse in the playing scene");
        var report = new StringBuilder();
        GraceHomeBuild.Built b = GraceHomeBuild.Build(GraceHomeBuild.CellAt, scene.rotation, scene, true, report);
        MoveHerThings(scene, b, report);
        scene.old.gameObject.SetActive(false);
        GraceHomeBuild.Wire(b, scene);
        b.root.gameObject.AddComponent<GraceHomeWalkLab>();
        b.root.gameObject.SetActive(true);
        Debug.Log(GraceHomeBuild.Tag + "Built for the walk lab (this Play session only):\n" + report);
    }

    /// <summary>
    /// What of hers lives in her old rooms and the night needs: her good cups (the NightTrophy Night 2 takes: GraceHouse puts them
    /// in her cupboard at nightfall) and their box on her worktop (GH_CupBox, put away at night). Moved into the new house.
    /// </summary>
    public static void MoveHerThings(GraceHomeBuild.Scene scene, GraceHomeBuild.Built b, StringBuilder report)
    {
        int moved = 0;
        foreach (NightTrophy t in Object.FindObjectsByType<NightTrophy>(FindObjectsInactive.Include))
            if (t != null && t.thingId == NightThings.GraceCups && scene.old != null && t.transform.IsChildOf(scene.old.transform))
            {
                t.transform.SetParent(b.ground, true);
                moved++;
            }
        Transform box = Find(scene.old != null ? scene.old.transform : null, GraceHouse.CupBoxName);
        if (box != null)
        {
            box.SetParent(b.ground, false);
            // On the worktop beside the cooker, under the cups' cupboard (plan 6.15, 0.42; the worktop at 0.92).
            box.localPosition = GraceHomeMesh.L(6.15f, .42f, .92f);
            box.localRotation = Quaternion.LookRotation(GraceHomeMesh.LD(0f, 1f, 0f), Vector3.up);
            moved++;
        }
        report.AppendLine($"  her things moved in: {moved} (her cups, their box)");
    }

    static Transform Find(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform hit = Find(root.GetChild(i), name);
            if (hit != null) return hit;
        }
        return null;
    }
}
#endif
