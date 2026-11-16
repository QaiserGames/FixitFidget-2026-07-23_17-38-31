#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// GRACE'S NEW HOUSE INTO THE GAME (16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md §4)
//
// The house lives in a prefab of its own (Assets/Art/Prefabs/GraceHome/GraceHome.prefab), not in the café's scene: rebuilding it
// (the art landing, the plan changing) rewrites the prefab and never the scene, so the scene's file changes twice in all (the
// prefab's one instance at (640, 0, -640), and her old rooms switched off) and his scene stays clean. What the house needs of the
// street (her street front and door, her body, the street's lights on her house, her curtains, her way home, her cups) can't be
// saved in a prefab: her old rooms, switched off but kept, hold it, and the house takes it as it wakes (GraceHouse.AdoptTheStreetSide).
//   * Grace's new house 3 - Build its prefab: the house built (GraceHomeBuild) with GraceHouse and GraceAtHome on its root (her
//     old component's settings copied, its references pointed at the new house's lamps, armchair, TV and quilts), saved as the
//     prefab. The open scene is only read (her old rooms' settings, the street for outside her windows).
//   * Grace's new house 5 - Put it in the scene: the prefab's one instance in, her old rooms switched off; the scene saved.
//   * Grace's new house 6 - Take it back out: the instance out, her old rooms back on; the scene saved.
// ---------------------------------------------------------------------------
static class GraceHomeScene
{
    public const string PrefabFolder = "Assets/Art/Prefabs/GraceHome", PrefabPath = PrefabFolder + "/GraceHome.prefab";
    const string Menu = "Fixit Fidget/Night/";

    [MenuItem(Menu + "Grace's new house 3 - Build its prefab (the scene unchanged)")]
    static void BuildPrefab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var report = new StringBuilder();
        GraceHomeBuild.Scene scene = GraceHomeBuild.Find();
        if (scene.old == null) { Debug.LogError(GraceHomeBuild.Tag + "Prefab: FAILED, no GraceHouse (her old rooms) in the open scene."); return; }
        UnityEngine.SceneManagement.Scene open = SceneManager.GetActiveScene(), temp = default;
        try
        {
            temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temp);
            GraceHomeBuild.Built b = GraceHomeBuild.Build(GraceHomeBuild.CellAt, scene.rotation, scene, report);
            GraceHouse house = GraceHomeBuild.Wire(b, scene);
            house.house = null;   // the street's: taken as the house wakes (AdoptTheStreetSide)
            house.door = null;
            GraceAtHome resident = Resident(b, house, scene, report);
            GraceHomeKit.EnsureFolder(PrefabFolder);
            int meshes = KeepMeshes(b.root, report);
            b.root.gameObject.SetActive(true);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(b.root.gameObject, PrefabPath, out bool ok);
            if (!ok || saved == null) throw new InvalidOperationException("the prefab couldn't be saved at " + PrefabPath);
            report.AppendLine($"Saved {PrefabPath} ({meshes} meshes of its own, {b.walls.Count} wall faces, {b.pieces.Count} pieces, {b.lamps.Count} lamps, {b.doors.Count} doors{(resident != null ? ", Grace at home" : "")}).");
            if (report.ToString().Contains("PROBLEM")) Debug.LogError(GraceHomeBuild.Tag + "Prefab: FAILED, saved with a problem (see below). " + PrefabPath + "\n" + report);
            else Debug.Log(GraceHomeBuild.Tag + "Prefab: PASS. " + PrefabPath + "\n" + report);
        }
        catch (Exception e)
        {
            Debug.LogError(GraceHomeBuild.Tag + "Prefab: FAILED, " + e.Message + "\n" + report + "\n" + e);
        }
        finally
        {
            if (temp.IsValid())
            {
                if (open.IsValid()) SceneManager.SetActiveScene(open);
                EditorSceneManager.CloseScene(temp, true);
            }
        }
    }

    public const string MeshesPath = PrefabFolder + "/GraceHome_Meshes.asset";

    // The build's own meshes (walls, floors, mouldings, stand-ins) aren't assets yet: a prefab can only keep what is. All of them go into
    // one file beside the prefab, its old contents replaced (the file itself is kept, never deleted). Only meshes this build made
    // (GraceHomeMesh.Made): a mesh the café's scene owns is never taken into the file (it would leave his scene with the next
    // rebuild: the QA read of 16 Nov); the build copies none (GraceHomeBuild.Backdrop), and one found here is said, not kept.
    static int KeepMeshes(Transform root, StringBuilder report)
    {
        var under = root.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).Where(m => m != null && !AssetDatabase.Contains(m)).Distinct().ToList();
        var made = under.Where(m => GraceHomeMesh.Made.Contains(m)).ToList();
        int strays = under.Count - made.Count;
        if (strays > 0) report.AppendLine($"  PROBLEM: {strays} mesh(es) under the house are neither assets nor this build's own: they are left out of the prefab (missing there)");
        Object holder = AssetDatabase.LoadMainAssetAtPath(MeshesPath);
        if (holder == null)
        {
            var main = new Mesh { name = "Grace's new house: its own meshes (Fixit Fidget > Night > Grace's new house 3)" };
            AssetDatabase.CreateAsset(main, MeshesPath);
            holder = main;
        }
        foreach (Object old in AssetDatabase.LoadAllAssetsAtPath(MeshesPath))
            if (old != null && old != holder) AssetDatabase.RemoveObjectFromAsset(old);
        foreach (Mesh m in made) AssetDatabase.AddObjectToAsset(m, holder);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(MeshesPath);
        report.AppendLine($"  {made.Count} meshes of its own kept in {MeshesPath}");
        return made.Count;
    }

    // Her routine on the house's root: her old component's settings, its references to her old rooms pointed at the new house's.
    static GraceAtHome Resident(GraceHomeBuild.Built b, GraceHouse house, GraceHomeBuild.Scene scene, StringBuilder report)
    {
        if (scene.resident == null) { report.AppendLine("  (her old rooms have no GraceAtHome: the house is built empty)"); return null; }
        var now = b.root.gameObject.AddComponent<GraceAtHome>();
        EditorUtility.CopySerialized(scene.resident, now);
        now.house = house;
        // The street's (taken as the house wakes) and her old rooms' own, cleared.
        now.look = null;
        now.porchLight = null;
        now.frontSpill = null;
        now.bedroomSpill = null;
        now.frontCurtains = null;
        now.westLeaf = null;
        now.eastLeaf = null;
        now.addedByStep = Array.Empty<GameObject>();
        Light LightOf(string lamp) => house.Lamp(lamp) != null ? house.Lamp(lamp).source : null;
        now.standardLamp = LightOf("her standard lamp");
        now.bedsideLamp = LightOf("her bedside lamp");
        now.landingLight = LightOf("the landing light");
        now.kitchenLight = LightOf("the kitchen light");
        now.tvLight = LightOf("the TV");
        GraceHouse.Piece chair = b.pieces.FirstOrDefault(p => p.name == "her armchair");
        now.armchair = chair != null && chair.parts.Length > 0 ? Top(chair.parts[0].transform, b) : null;
        GraceHouse.Piece tv = b.pieces.FirstOrDefault(p => p.name == "TV");
        now.tv = tv != null ? tv.parts.OrderByDescending(r => r.bounds.size.x * r.bounds.size.y).FirstOrDefault() : null;
        // Her bed: the made quilt is the bed model's own child "Quilt"; her shape asleep stands beside it under the bed's holder,
        // switched off (GraceHomeBuild.Asleep: turned to her lamp's side).
        GraceHouse.Piece bed = b.pieces.FirstOrDefault(p => p.name == "bed");
        Transform asleep = b.root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == GraceHomeBuild.AsleepName);
        Transform made = bed != null ? bed.parts.Select(r => r.transform).FirstOrDefault(t => t.name == "Quilt" && (asleep == null || !t.IsChildOf(asleep))) : null;
        now.quiltMade = made != null ? made.gameObject : null;
        now.quiltAsleep = asleep != null ? asleep.gameObject : null;
        report.AppendLine($"  Grace at home: her settings copied; armchair {(now.armchair != null ? "set" : "MISSING")}, TV {(now.tv != null ? "set" : "MISSING")}, " +
                          $"quilts {(now.quiltMade != null ? "made" : "no made quilt")}/{(now.quiltAsleep != null ? "asleep" : "no asleep quilt")}, " +
                          $"lamps {new[] { now.standardLamp, now.bedsideLamp, now.landingLight, now.kitchenLight, now.tvLight }.Count(l => l != null)} of 5");
        return now;
    }

    // The model's own root under its piece's holder (the armchair: the GH_Armchair copy, not its first mesh).
    static Transform Top(Transform t, GraceHomeBuild.Built b)
    {
        while (t.parent != null && t.parent.parent != null && t.parent.parent != b.ground && t.parent.parent != b.first && t.parent != b.root) t = t.parent;
        return t;
    }


    [MenuItem(Menu + "Grace's new house 5 - Put it in the scene (her old rooms off)")]
    static void PutItIn()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        GraceHomeBuild.Scene scene = GraceHomeBuild.Find();
        if (prefab == null || scene.old == null)
        {
            Debug.LogError(GraceHomeBuild.Tag + "Scene: FAILED, " + (prefab == null ? "no prefab yet (Grace's new house 3)" : "no GraceHouse (her old rooms) in the open scene"));
            return;
        }
        GameObject instance = Instance();
        if (instance == null)
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene.old.gameObject.scene);
            instance.transform.SetPositionAndRotation(GraceHomeBuild.CellAt, scene.rotation);
            Undo.RegisterCreatedObjectUndo(instance, "Grace's new house into the scene");
        }
        Undo.RecordObject(scene.old.gameObject, "Grace's old rooms off");
        scene.old.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene.old.gameObject.scene);
        EditorSceneManager.SaveScene(scene.old.gameObject.scene);
        Debug.Log(GraceHomeBuild.Tag + "Scene: PASS. Her new house is in the scene (one instance of " + PrefabPath + "); her old rooms are switched off (kept). Saved.");
    }

    [MenuItem(Menu + "Grace's new house 6 - Take it back out (her old rooms back)")]
    static void TakeItOut()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        GraceHomeBuild.Scene scene = GraceHomeBuild.Find();
        GameObject instance;
        while ((instance = Instance()) != null) Undo.DestroyObjectImmediate(instance);
        if (scene.old != null)
        {
            Undo.RecordObject(scene.old.gameObject, "Grace's old rooms back");
            scene.old.gameObject.SetActive(true);
            EditorSceneManager.MarkSceneDirty(scene.old.gameObject.scene);
            EditorSceneManager.SaveScene(scene.old.gameObject.scene);
        }
        Debug.Log(GraceHomeBuild.Tag + "Scene: PASS. Her new house is out of the scene; her old rooms are back. Saved.");
    }

    /// <summary>The prefab's instance in the open scenes, if any.</summary>
    public static GameObject Instance()
    {
        foreach (GraceHouse h in Object.FindObjectsByType<GraceHouse>(FindObjectsInactive.Include))
            if (h != null && h.cell && h.gameObject.scene.IsValid() && PrefabUtility.IsPartOfPrefabInstance(h.gameObject))
                return PrefabUtility.GetOutermostPrefabInstanceRoot(h.gameObject);
        return null;
    }

    [MenuItem(Menu + "Grace's new house 3 - Build its prefab (the scene unchanged)", true)]
    [MenuItem(Menu + "Grace's new house 5 - Put it in the scene (her old rooms off)", true)]
    [MenuItem(Menu + "Grace's new house 6 - Take it back out (her old rooms back)", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;
}
#endif
