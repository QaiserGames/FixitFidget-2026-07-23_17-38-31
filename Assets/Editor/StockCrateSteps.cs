#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE CRATE'S SLEEVE OF CUPS AND BAG OF BEANS (7 Nov 2026, Round 3 item a3, Builder H; his playtest of 6 Nov, M48)
//
// His words, at the end of Night 1: "And take cups and beans, the overall look and feel of that feels terrible." His answer a3:
// "the back shelf by day: its 'Take cups and beans' line and the crate of three plain boxes". The crate Ace carries to the
// machine (StockCrate.Make) was three boxes made in code. Now there are two real things for it, what the Shop sells: a sleeve
// of 20 of the café's own paper cups and a 1 kg bag of the café's beans (Tools/Blender/stock_crate.py; Builder C puts them in
// the crate in place of the boxes, by their names).
//
//   Fixit Fidget › Days › Crate 1 - The sleeve and the bag: import and check (the models only)
//       The two models Tools/Blender/export_stock_crate.py wrote at the root of a Resources folder,
//       Assets/Data/Resources/StockCrate_Sleeve.fbx and StockCrate_Bag.fbx (model prefabs the game finds by their bare names,
//       Resources.Load<GameObject>("StockCrate_Sleeve"), as Builder C's crate falls back to), through the house's own import and
//       check (BlenderKitSteps.Run, as Bench tools 2): each FBX's import settings (a still prop at real size), three new
//       materials made from the manifest (Assets/Art/Models/StockCrate/stock_crate.json) in Assets/Art/Materials/StockCrate
//       (SC_CupPaper, SC_CupInside, SC_Label), the café's own kraft family mapped by name from Assets/Art/Materials/Cafe
//       (CF_Kraft, CF_Black, CF_Beans: plain URP Lit, nothing that swims on a carried thing), each model checked against what was
//       built (size, triangles, upright, its origin at the bottom centre), and photographed. Then it saves a prefab of each,
//       StockCrate_Sleeve.prefab and StockCrate_Bag.prefab in Assets/Art/Prefabs/StockCrate (variants of the models, made in a
//       preview scene: the café scene is never opened or touched), for a search that looks for prefabs by name (C's Props 2),
//       and loads both the way the game will and checks each is one renderer in project materials. It changes import settings,
//       materials and those two prefabs, never the scene: nothing to save, and a second run does the same again. Without it
//       the models still load, in the FBX files' own colours. Report and photos: Logs/Days/stock-crate-<time>/. Its last
//       line: "[Stock crate] PASS: ..." or "[Stock crate] FAILED: ...".
// ---------------------------------------------------------------------------
static class StockCrateSteps
{
    const string ImportMenu = "Fixit Fidget/Days/Crate 1 - The sleeve and the bag: import and check (the models only)";
    const string Title = "Crate 1 - The sleeve and the bag: import and check (the models only)";
    const string Tag = "[Stock crate] ";

    /// <summary>The names the game loads them by: Resources.Load&lt;GameObject&gt;(Sleeve), (Bag).</summary>
    public const string Sleeve = "StockCrate_Sleeve", Bag = "StockCrate_Bag";
    const string ModelFolder = "Assets/Data/Resources";
    const string PrefabFolder = "Assets/Art/Prefabs/StockCrate";
    const string Manifest = "Assets/Art/Models/StockCrate/stock_crate.json";
    const string OwnMaterials = "Assets/Art/Materials/StockCrate";
    const string CafeMaterialFolder = "Assets/Art/Materials/Cafe";
    static readonly string[] CafeOwn = { "CF_Kraft", "CF_Black", "CF_Beans" };

    [MenuItem(ImportMenu)]
    static void Import()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(Tag + "FAILED: Edit Mode only (stop Play first). Nothing was changed."); return; }
        // BlenderKitSteps.Run ends with its own line ("Imported and checked." or "N check(s) FAILED."); it is heard here, so this
        // step can end with one line the lab queue reads (PASS or FAILED).
        string runFailed = null;
        void Hear(string message, string stack, LogType type)
        {
            if (runFailed == null && message.StartsWith(Tag, StringComparison.Ordinal) && (type == LogType.Error || type == LogType.Exception))
                runFailed = message.Split('\n')[0];
        }
        Application.logMessageReceived += Hear;
        try
        {
            BlenderKitSteps.Run(Title, Tag, Manifest, ModelFolder, "SC_", OwnMaterials, Path.Combine("Logs", "Days"), "stock-crate",
                Photograph, CafeMaterials);
        }
        catch (Exception e) { runFailed = e.Message; }
        finally { Application.logMessageReceived -= Hear; }

        var problems = new List<string>();
        var prefabs = new List<string>();
        foreach (string name in new[] { Sleeve, Bag })
        {
            string made = SavePrefab(name, problems);
            if (made != null) prefabs.Add(made);
        }

        // As the game will find them: by name in Resources, one renderer each, every material a project material.
        var found = new StringBuilder();
        foreach (string name in new[] { Sleeve, Bag })
        {
            GameObject model = Resources.Load<GameObject>(name);
            if (model == null) { problems.Add($"Resources.Load(\"{name}\") finds nothing"); continue; }
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            Material[] used = renderers.SelectMany(r => r.sharedMaterials).ToArray();
            bool mapped = used.Length > 0 && used.All(m => m != null && AssetDatabase.GetAssetPath(m).EndsWith(".mat", StringComparison.Ordinal));
            if (renderers.Length != 1) problems.Add($"{name} has {renderers.Length} renderers (one expected)");
            if (!mapped) problems.Add($"{name}'s materials aren't all project materials ({string.Join(", ", used.Select(m => m != null ? m.name : "none"))})");
            MeshFilter filter = model.GetComponentInChildren<MeshFilter>(true);
            Vector3 size = filter != null && filter.sharedMesh != null ? filter.sharedMesh.bounds.size : Vector3.zero;
            found.Append($"{(found.Length > 0 ? "; " : "")}{name} {size.x:0.000} x {size.y:0.000} x {size.z:0.000} m in {string.Join(", ", used.Where(m => m != null).Select(m => m.name).Distinct())}");
        }
        if (runFailed != null) problems.Insert(0, "the import and check: " + runFailed.Replace(Tag, ""));
        if (problems.Count == 0)
            Debug.Log(Tag + $"PASS: the crate's two things load by name ({found}); prefabs {string.Join(", ", prefabs)}. Builder C's crate uses " +
                      $"them in place of the boxes: Resources.Load<GameObject>(\"{Sleeve}\") and (\"{Bag}\").");
        else Debug.LogError(Tag + "FAILED: " + string.Join("; ", problems) + (found.Length > 0 ? $" (found: {found})" : ""));
    }

    // A prefab of the model (a variant: it follows the FBX and its mapped materials), saved from a preview scene so the open
    // scene is never touched. No collider (the import adds none; the crate's root carries the one solid box).
    static string SavePrefab(string name, List<string> problems)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/" + name + ".fbx");
        if (model == null) { problems.Add($"no {ModelFolder}/{name}.fbx to make a prefab of"); return null; }
        foreach (string folder in new[] { "Assets/Art/Prefabs", PrefabFolder })
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder)?.Replace('\\', '/'), Path.GetFileName(folder));
        var stage = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
        try
        {
            var instance = PrefabUtility.InstantiatePrefab(model, stage) as GameObject;
            if (instance == null) { problems.Add($"{name}: the model couldn't be placed to make its prefab"); return null; }
            string path = PrefabFolder + "/" + name + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, path, out bool ok);
            if (!ok || saved == null) { problems.Add($"{name}: its prefab couldn't be saved at {path}"); return null; }
            return path;
        }
        finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(stage); }
    }

    [MenuItem(ImportMenu, true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // The café's kraft family, from its own folder (BlenderKitSteps looks only in Assets/Art/Materials itself and Grace's folder).
    static Dictionary<string, Material> CafeMaterials(StringBuilder report)
    {
        var result = new Dictionary<string, Material>();
        var missing = new List<string>();
        foreach (string name in CafeOwn)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(CafeMaterialFolder + "/" + name + ".mat");
            if (m != null) result[name] = m;
            else missing.Add(name);
        }
        report.AppendLine($"The café's own, from {CafeMaterialFolder}: {result.Count} of {CafeOwn.Length}" +
                          (missing.Count > 0 ? " (not found: " + string.Join(", ", missing) + ")" : "") + ".");
        return result;
    }

    // The two on a shelf's top, side by side; then as they might ride in Ace's hand (the bag standing, the sleeve beside it front
    // to back: Builder C's call); then the bag's label close up (a bean, no words).
    static void Photograph(List<string> paths, string folder, StringBuilder report)
    {
        string Model(string name) => paths.FirstOrDefault(p => p.EndsWith("/" + name + ".fbx", StringComparison.Ordinal));
        string sleeve = Model(Sleeve), bag = Model(Bag);
        int shot = 0;
        using (var s = new BlenderKitSteps.Studio())
        {
            s.Primitive(PrimitiveType.Cube, "Shelf top (photo)", new Vector3(0f, -.01f, 0f), new Vector3(1.2f, .02f, .6f), s.Flat(new Color(.29f, .20f, .13f)));
            if (sleeve != null) s.Place(sleeve, new Vector3(-.13f, 0f, 0f), Vector3.zero);
            if (bag != null) s.Place(bag, new Vector3(.17f, 0f, 0f), Vector3.zero);
            s.Shoot(Path.Combine(folder, "1-side-by-side.png"), new Vector3(.25f, .42f, .78f), new Vector3(0f, .1f, 0f), 34f, 1400, 900);
            shot++;
        }
        using (var s = new BlenderKitSteps.Studio())
        {
            s.Primitive(PrimitiveType.Cube, "Shelf top (photo)", new Vector3(0f, -.01f, 0f), new Vector3(1.2f, .02f, .6f), s.Flat(new Color(.29f, .20f, .13f)));
            if (sleeve != null) s.Place(sleeve, new Vector3(-.05f, 0f, 0f), new Vector3(0f, 90f, 0f));
            if (bag != null) s.Place(bag, new Vector3(.085f, 0f, 0f), Vector3.zero);
            s.Shoot(Path.Combine(folder, "2-as-they-might-ride-in-his-hand.png"), new Vector3(.18f, .62f, .62f), new Vector3(.02f, .1f, 0f), 34f, 1200, 900);
            shot++;
        }
        using (var s = new BlenderKitSteps.Studio())
        {
            if (bag != null) s.Place(bag, Vector3.zero, Vector3.zero);
            s.Shoot(Path.Combine(folder, "3-the-bag-close.png"), new Vector3(.06f, .16f, .42f), new Vector3(0f, .13f, 0f), 30f, 900, 1100);
            shot++;
        }
        report.AppendLine($"Photos (a preview scene; the café scene isn't touched): {shot} in {folder}: the two side by side, as they might ride " +
                          "in his hand, the bag's label close up.");
    }
}
#endif
