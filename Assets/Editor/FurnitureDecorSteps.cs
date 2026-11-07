#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Shared = CafeRedesignShared;

// ---------------------------------------------------------------------------
// FURNITURE 4: THE FOUR DÉCOR PIECES AND THE PLAIN NAMES (7 Nov 2026, Round 4 F)
//
// His l4 pick of 6 Nov ("the planner look, eighth turns, 3-4 looks-only pieces"), from his Night 1 words: "we just give the
// players 6 or 7 items to pick and choose. I would prefer more options." His f4 of 24 Oct put Tier 2 "later, not in v1"; his
// own l4 pick brings three or four pieces forward as DÉCOR, and his f5 stands: "seats count, décor is looks". And N160, "What's
// a banquette bay?": the cards' names plain.
//
//   Furniture 4 - The décor pieces and the plain names (assets). Nothing in the scene changes.
//     * the four models (Tools/Blender/cafe_decor.py, exported by export_cafe_decor.py to Assets/Art/Models/CafeKit/: CK_Rug,
//       CK_PlantStand, CK_FloorLamp, CK_Bookshelf, with cafe_decor.json) imported as the café kit's are (Kit 1's settings), each
//       Blender material remapped by its name: the chestnut (CC_Wood_Counter) to the café's grain ("Cafe grain - CC_Wood_Counter",
//       the café palette, a80), the project's own by name (DC_SteelDark, T2_Brass, DC_Terracotta, DC_Leaf; Assets/Art/Materials),
//       the café kit's (CF_PotCream, CF_Soil, CF_LeafLight, CF_LeafDark; Assets/Art/Materials/Cafe), and ten new CF_ ones made
//       there from the manifest's colours and smoothness (URP Lit, opaque, metallic 0: the rug's rust, oat and charcoal wools,
//       the lamp's linen and the warm cream inside it, four cloth book covers and the pages);
//     * a prefab each under Assets/Prefabs/Furniture/ (Rug, Plant stand, Floor lamp, Bookshelf): a PlacedPiece at the root with
//       NavMeshModifier Ignore From Build (as Furniture 2's), the model turned half round inside it (its front to the room and
//       the camera at the piece's yaw 0: the models face +Z as built, the camera looks north), one solid collider as the rules'
//       box (FurnitureRulesCheck's Rug, PlantStand, FloorLamp, Bookshelf: the rug a flat box 2.00 x 0.012 x 1.40, walked over;
//       the plant stand 0.72 x 0.96 x 0.38; the lamp a capsule r 0.21, 1.56 tall; the bookshelf 0.80 x 1.05 x 0.32), and a
//       carving box the same for the three that stand (the rug carves nothing: people walk on it). No seats.
//     * the kinds (Assets/Data/Furniture/<name>.asset, THE ASSET NAMES ARE THE SAVE IDENTITY): the rug $45, the plant stand $40,
//       the floor lamp $55, the bookshelf $70 (sold back for half, as every piece: f3), no seats, on sale from Day 2's closing (Day
//       1 stays the first table's teach), each with its card picture (Assets/Art/UI/Furniture/furn_*.png, drawn in the icon
//       sheet's style by Tools/Furniture/draw_furniture_cards.py: the sheet's own picture wins when P adds them there);
//     * the catalogue: Furniture 2's seven as they are, then the four by price;
//     * the plain names (the display only; the asset names stay): "Banquette bay" shows as "Wall booth" (it stands against a
//       side wall, not in a corner), "Lounge corner" as "Armchairs" (two tub chairs and a low table). FurnitureSteps' table says
//       the same, so running Furniture 1 or 2 again keeps them.
//     Checks: every Blender material found and remapped (none left embedded); each model imported at the manifest's size (2 mm);
//     each prefab's shape is its rules' box (1 mm), its carving as above, no seats, no flat chestnut; the kinds and the catalogue
//     as above; the plain names. Reports: Logs/CafeRedesign/furniture-4-<time>/report.txt and furniture-4-last.txt.
//   Furniture 4 - Take the décor out (assets): the way back. The four leave the catalogue (their assets stay, so a save that
//     has one keeps it: CafeLayout skips a kind the catalogue lacks with one warning) and the two names go back.
//
// Needs Furniture 1 and 2 first (the catalogue and the seven kinds). Runs in Edit Mode only.
// ---------------------------------------------------------------------------
internal static class FurnitureDecorSteps
{
    public const string Title4 = "Furniture 4 - The décor pieces and the plain names";
    const string Label4 = "furniture-4";
    const string Menu4 = Shared.Menu + "Furniture 4 - The décor pieces and the plain names (assets)";
    const string Menu4Out = Shared.Menu + "Furniture 4 - Take the décor out (assets)";
    const string Tag = "[Furniture 4] ";

    const string Models = Shared.KitModels;                         // Assets/Art/Models/CafeKit
    const string Manifest = Models + "/cafe_decor.json";
    const string Pictures = "Assets/Art/UI/Furniture";
    const string ProjectMaterials = "Assets/Art/Materials";
    const string Palette = "Assets/Playtests/AcesCafeLayout/Cafe palette.asset";   // the café's grain ("Cafe grain - ...")
    const string Grain = "Cafe grain - ";

    public sealed class DecorSpec
    {
        public string asset, display, model, picture;
        public int price, day;
        public Bounds box;          // the rules' box, in the piece's frame (FurnitureRulesCheck's)
        public bool round, carve;
    }

    static Bounds B(float x0, float x1, float y0, float y1, float z0, float z1)
    {
        var b = new Bounds();
        b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
        return b;
    }

    /// <summary>The four, in the catalogue's order (by price). Their boxes are FurnitureRulesCheck's (keep them the same).</summary>
    public static readonly DecorSpec[] Decor =
    {
        new DecorSpec { asset = "Plant stand", display = "Plant stand", model = "CK_PlantStand", picture = "furn_plantstand", price = 40, day = 2,
                        box = B(-.36f, .36f, 0f, .96f, -.19f, .19f), carve = true },
        new DecorSpec { asset = "Rug", display = "Rug", model = "CK_Rug", picture = "furn_rug", price = 45, day = 2,
                        box = B(-1f, 1f, 0f, .012f, -.7f, .7f), carve = false },
        new DecorSpec { asset = "Floor lamp", display = "Floor lamp", model = "CK_FloorLamp", picture = "furn_lamp", price = 55, day = 2,
                        box = B(-.21f, .21f, 0f, 1.56f, -.21f, .21f), round = true, carve = true },
        new DecorSpec { asset = "Bookshelf", display = "Bookshelf", model = "CK_Bookshelf", picture = "furn_bookshelf", price = 70, day = 2,
                        box = B(-.4f, .4f, 0f, 1.05f, -.16f, .16f), carve = true },
    };

    /// <summary>The plain names (N160; l4 a): asset name (the save identity, unchanged), its name before, its name now.</summary>
    public static readonly (string asset, string before, string now)[] PlainNames =
    {
        ("Banquette bay", "Banquette bay", "Wall booth"),
        ("Lounge corner", "Lounge corner", "Armchairs"),
    };

    [MenuItem(Menu4)]
    static void Build() => Run(false);

    [MenuItem(Menu4Out)]
    static void TakeOut() => Run(true);

    [MenuItem(Menu4, true)]
    [MenuItem(Menu4Out, true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // ================================================================== the step

    static void Run(bool takeOut)
    {
        var report = new StringBuilder();
        int failures = 0, checks = 0;
        string folder = null;
        void Line(string text = "") => report.AppendLine(text);
        void Info(string text) => report.AppendLine("  info  " + text);
        void Check(bool ok, string text)
        {
            checks++;
            report.AppendLine((ok ? "  PASS  " : "  FAIL  ") + text);
            if (!ok) failures++;
        }

        Scene preview = default;
        bool previewOpen = false;
        string verdict;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only: stop Play first.");
            FurnitureCatalogue catalogue = AssetDatabase.LoadAssetAtPath<FurnitureCatalogue>(FurnitureSteps.CataloguePath);
            if (catalogue == null) throw new InvalidOperationException($"There's no catalogue yet ({FurnitureSteps.CataloguePath}): run Furniture 1 and 2 first.");
            folder = Path.Combine(Shared.LogRoot, Label4 + "-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(folder);
            Line(takeOut ? "Furniture 4 - Take the décor out" : Title4);
            Line(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            Line();

            if (takeOut)
            {
                var decorNames = new HashSet<string>(Decor.Select(d => d.asset));
                int before = catalogue.kinds.Length;
                catalogue.kinds = catalogue.kinds.Where(k => k == null || !decorNames.Contains(k.name)).ToArray();
                EditorUtility.SetDirty(catalogue);
                foreach (var (asset, was, _) in PlainNames)
                {
                    FurnitureDefinition k = Kind(asset);
                    if (k == null) continue;
                    k.displayName = was;
                    EditorUtility.SetDirty(k);
                }
                AssetDatabase.SaveAssets();
                Info($"{before - catalogue.kinds.Length} décor kind(s) out of the catalogue (their assets and prefabs stay); the names back: " +
                     string.Join(", ", PlainNames.Select(p => $"\"{p.before}\"")) + ". FurnitureSteps' table still says the plain names: a rerun of Furniture 1 or 2 puts them back.");
                Check(catalogue.kinds.All(k => k == null || !decorNames.Contains(k.name)), $"no décor kind in the catalogue ({catalogue.kinds.Length} kinds)");
                Check(PlainNames.All(p => Kind(p.asset) == null || Kind(p.asset).displayName == p.before), "the two names as they were");
            }
            else
            {
                // 1. The materials, then the models' import (Kit 1's settings) with every Blender material remapped by name.
                var manifest = (Dictionary<string, object>)CafeLivedInSteps.Json.Parse(File.ReadAllText(Manifest));
                var pieces = ((List<object>)manifest["pieces"]).Cast<Dictionary<string, object>>().ToDictionary(p => (string)p["name"]);
                var newMaterials = (Dictionary<string, object>)manifest["materials"];
                Dictionary<string, Material> materials = GatherMaterials(newMaterials, report);
                var unmapped = new List<string>();
                foreach (DecorSpec d in Decor)
                {
                    if (!pieces.TryGetValue(d.model, out var entry)) throw new InvalidOperationException($"{d.model} isn't in {Manifest}: export the décor again (Tools/Blender/export_cafe_decor.py).");
                    string path = $"{Models}/{d.model}.fbx";
                    if (AssetImporter.GetAtPath(path) as ModelImporter == null) throw new InvalidOperationException($"{path} isn't imported: is it in the project?");
                    List<string> sources = ((List<object>)entry["materials"]).Select(o => (string)o).ToList();
                    Configure(path, sources, materials, unmapped);
                }
                Check(unmapped.Count == 0, "every Blender material of the four found and remapped" + (unmapped.Count > 0 ? ": not " + string.Join("; ", unmapped) : ""));

                // 2. The card pictures: sprites.
                foreach (DecorSpec d in Decor) ImportPicture($"{Pictures}/{d.picture}.png");

                // 3. The kinds (made, or updated in place), the plain names.
                EnsureFolder(FurnitureSteps.DataFolder);
                EnsureFolder(FurnitureSteps.PrefabFolder);
                var kinds = new Dictionary<string, FurnitureDefinition>();
                foreach (DecorSpec d in Decor)
                {
                    string path = $"{FurnitureSteps.DataFolder}/{d.asset}.asset";
                    FurnitureDefinition k = AssetDatabase.LoadAssetAtPath<FurnitureDefinition>(path);
                    if (k == null)
                    {
                        k = ScriptableObject.CreateInstance<FurnitureDefinition>();
                        AssetDatabase.CreateAsset(k, path);
                    }
                    k.displayName = d.display;
                    k.price = d.price;
                    k.seats = 0;
                    k.forSaleFromDay = d.day;
                    k.againstAWall = false;
                    k.zone = "";
                    k.variants = new GameObject[0];
                    k.variantNames = new string[0];
                    k.picture = AssetDatabase.LoadAssetAtPath<Sprite>($"{Pictures}/{d.picture}.png");
                    EditorUtility.SetDirty(k);
                    kinds[d.asset] = k;
                }
                foreach (var (asset, _, now) in PlainNames)
                {
                    FurnitureDefinition k = Kind(asset);
                    if (k == null) { Info($"no kind \"{asset}\" yet (Furniture 2 makes it): its plain name comes with FurnitureSteps' table"); continue; }
                    k.displayName = now;
                    EditorUtility.SetDirty(k);
                }
                AssetDatabase.SaveAssets();

                // 4. The prefabs, built in a preview scene (the café isn't touched).
                preview = EditorSceneManager.NewPreviewScene();
                previewOpen = true;
                var built = new Dictionary<string, GameObject>();
                foreach (DecorSpec d in Decor)
                {
                    GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{d.model}.fbx");
                    var entry = pieces[d.model];
                    GameObject root = MakePiece(preview, d, model, kinds[d.asset]);
                    // The model at the manifest's size (its axes and scale came through), standing on the floor.
                    Bounds mesh = MeshBounds(root.transform, root.transform.Find(d.model));
                    float[] size = ((List<object>)entry["size"]).Select(o => Convert.ToSingle(o, CultureInfo.InvariantCulture)).ToArray();
                    bool sized = Mathf.Abs(mesh.size.x - size[0]) <= .002f && Mathf.Abs(mesh.size.y - size[1]) <= .002f && Mathf.Abs(mesh.size.z - size[2]) <= .002f;
                    Check(sized && mesh.min.y >= -.001f,
                          $"{d.model}: imported at the manifest's size {Shared.F(size[0])} x {Shared.F(size[1])} x {Shared.F(size[2])} m (it is {Shared.F(mesh.size.x)} x {Shared.F(mesh.size.y)} x {Shared.F(mesh.size.z)}), its bottom at {Shared.F(mesh.min.y)}");
                    built[d.asset] = Save(root, $"{FurnitureSteps.PrefabFolder}/{d.asset}.prefab");
                }
                foreach (DecorSpec d in Decor)
                {
                    kinds[d.asset].prefab = built[d.asset];
                    EditorUtility.SetDirty(kinds[d.asset]);
                }

                // 5. The catalogue: the seven as they are, then the four.
                var decorKinds = Decor.Select(d => kinds[d.asset]).ToList();
                FurnitureDefinition[] rest = (catalogue.kinds ?? new FurnitureDefinition[0]).Where(k => k != null && !decorKinds.Contains(k)).ToArray();
                catalogue.kinds = rest.Concat(decorKinds).ToArray();
                EditorUtility.SetDirty(catalogue);
                AssetDatabase.SaveAssets();

                // The checks.
                Line();
                Line("The checks:");
                foreach (DecorSpec d in Decor)
                {
                    GameObject asset = built[d.asset];
                    PlacedPiece piece = asset.GetComponent<PlacedPiece>();
                    if (piece == null) { Check(false, $"{d.asset}: a PlacedPiece at the prefab's root"); continue; }
                    piece.ForgetShape();
                    FurnitureRules.Shape s = piece.ShapeAt(Vector3.zero, 0f);
                    bool boxed = s.solids.Count == 1 && Same(s.solids[0], d.box);
                    Check(boxed && s.stands.Count == 0 && piece.SeatCount == 0 && piece.Kind == kinds[d.asset] && !piece.FromScene,
                          $"{d.asset}: its shape is the rules' box {Words(d.box)} (1 mm), no seats, a bought piece's PlacedPiece of its kind" +
                          (boxed ? "" : $": it has {string.Join(", ", s.solids.Select(Words))}"));
                    NavMeshObstacle[] carving = asset.GetComponentsInChildren<NavMeshObstacle>(true);
                    bool carvedRight = d.carve
                        ? carving.Length == 1 && piece.Obstacles.Count == 1 && carving[0].carving && !carving[0].carveOnlyStationary
                          && carving[0].shape == (d.round ? NavMeshObstacleShape.Capsule : NavMeshObstacleShape.Box)
                        : carving.Length == 0 && piece.Obstacles.Count == 0;
                    Check(carvedRight, d.carve ? $"{d.asset}: one carving {(d.round ? "capsule" : "box")}, carving at once (it turns with the piece)" : $"{d.asset}: carves nothing (flat: people walk over it)");
                    NavMeshModifier modifier = asset.GetComponent<NavMeshModifier>();
                    int statics = asset.GetComponentsInChildren<Transform>(true).Count(t => GameObjectUtility.GetStaticEditorFlags(t.gameObject) != 0);
                    Check(modifier != null && modifier.ignoreFromBuild && modifier.applyToChildren && statics == 0,
                          $"{d.asset}: ignored by the NavMesh bake (its carving does the work), no static flag");
                    List<Material> used = asset.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).ToList();
                    List<string> wrong = used.Where(m => m == null || m.name.StartsWith("CC_Wood_", StringComparison.Ordinal) || AssetDatabase.GetAssetPath(m).EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                        .Select(m => m == null ? "an empty slot" : m.name).Distinct().ToList();
                    Check(used.Count > 0 && wrong.Count == 0, $"{d.asset}: {used.Distinct().Count()} material(s), each the project's (none left in the FBX, no flat chestnut: the café's grain, a80)" +
                                                                  (wrong.Count > 0 ? ": not " + string.Join(", ", wrong) : ""));
                    FurnitureDefinition k = kinds[d.asset];
                    Check(k.displayName == d.display && k.price == d.price && k.SellBack == d.price / 2 && k.seats == 0 && k.forSaleFromDay == d.day
                          && !k.againstAWall && !k.IsPlant && k.prefab == asset && k.picture != null,
                          $"the kind \"{d.asset}\": \"{k.displayName}\", ${k.price} (sells back for ${k.SellBack}), no seats, on sale from Day {k.forSaleFromDay}, its prefab, " +
                          $"its card picture {(k.picture != null ? k.picture.name + " " + k.picture.rect.width + " x " + k.picture.rect.height : "missing")}");
                }
                int seven = catalogue.kinds.Length - Decor.Length;
                Check(catalogue.kinds.Length >= Decor.Length && catalogue.kinds.Skip(seven).SequenceEqual(decorKinds)
                      && catalogue.kinds.All(k => k != null && k.PrefabFor(k.FirstVariant) != null),
                      $"the catalogue: {catalogue.kinds.Length} kinds, Furniture 2's {seven} then the four décor pieces, each with its prefab: " +
                      string.Join(", ", catalogue.kinds.Select(k => k != null ? k.displayName : "null")));
                foreach (var (asset, _, now) in PlainNames)
                {
                    FurnitureDefinition k = Kind(asset);
                    if (k != null) Check(k.displayName == now && k.name == asset, $"\"{asset}\" shows as \"{now}\" (its asset name, the save identity, unchanged)");
                }
                int sheet = Decor.Count(d => NoteIcons.SpriteOf(NoteIcons.Furniture(d.asset)) != null);
                Info(sheet == Decor.Length ? "the icon sheet draws all four: the cards wear the sheet's pictures"
                                           : $"the icon sheet draws {sheet} of the four: the others wear their own pictures ({Pictures}) until P adds them to the sheet");
            }
            Line();
            Line($"Models: {Models}/. Prefabs: {FurnitureSteps.PrefabFolder}/. Kinds and the catalogue: {FurnitureSteps.DataFolder}/. Pictures: {Pictures}/. This report: {folder}.");
            // The queue's end line (R3 lesson 4): "[Furniture 4] PASS: ..." or "[Furniture 4] FAILED: ...", never "DONE".
            verdict = failures == 0 ? "PASS: " + (takeOut ? "Furniture 4 - Take the décor out" : Title4) + $" ({checks} checks passed)"
                                    : $"FAILED: {failures} of {checks} check(s). What was made is saved; fix what failed and run it again (it rebuilds in place).";
        }
        catch (Exception e)
        {
            failures++;
            verdict = "FAILED: " + e.Message + "\n\n" + e;
        }
        finally
        {
            if (previewOpen) EditorSceneManager.ClosePreviewScene(preview);
        }
        string text = verdict + "\n\n" + report;
        try
        {
            Directory.CreateDirectory(Shared.LogRoot);
            File.WriteAllText(Path.Combine(Shared.LogRoot, Label4 + "-last.txt"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "\n" + text);
            if (folder != null) File.WriteAllText(Path.Combine(folder, "report.txt"), text);
        }
        catch (Exception e) { Debug.LogWarning(Tag + "Couldn't write the report: " + e.Message); }
        if (failures > 0) Debug.LogError(Tag + text); else Debug.Log(Tag + text);
    }

    static FurnitureDefinition Kind(string asset) => AssetDatabase.LoadAssetAtPath<FurnitureDefinition>($"{FurnitureSteps.DataFolder}/{asset}.asset");

    // ================================================================== the piece

    static GameObject MakePiece(Scene preview, DecorSpec d, GameObject model, FurnitureDefinition kind)
    {
        var root = new GameObject(d.asset);
        SceneManager.MoveGameObjectToScene(root, preview);
        // The model, turned half round: its front (+Z as built) to the room and the camera at the piece's yaw 0. The rules' box is
        // centred on the pivot, so the turn changes nothing for them.
        var look = (GameObject)PrefabUtility.InstantiatePrefab(model, preview);
        look.name = d.model;
        look.transform.SetParent(root.transform, false);
        look.transform.localPosition = Vector3.zero;
        look.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        look.transform.localScale = Vector3.one;
        foreach (Collider c in look.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        // The solid: the rules' box (a capsule for the lamp's round), on its own child so the model stays the FBX's.
        var solidGo = new GameObject(d.model + " (solid)");
        solidGo.transform.SetParent(root.transform, false);
        Collider solid;
        if (d.round)
        {
            var capsule = solidGo.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.center = d.box.center;
            capsule.radius = d.box.extents.x;
            capsule.height = d.box.size.y;
            solid = capsule;
        }
        else
        {
            var box = solidGo.AddComponent<BoxCollider>();
            box.center = d.box.center;
            box.size = d.box.size;
            solid = box;
        }
        var carving = new List<NavMeshObstacle>();
        if (d.carve) carving.Add(Carve(root.transform, solid));
        PlacedPiece piece = root.AddComponent<PlacedPiece>();
        piece.Init(kind, "", false, 1, "");
        piece.Wire(new TableSeat[0], new[] { solid }, carving.ToArray());
        NavMeshModifier m = root.AddComponent<NavMeshModifier>();
        m.ignoreFromBuild = true;
        m.applyToChildren = true;
        return root;
    }

    // A solid's carving box (the lamp a capsule), in the piece's frame: Furniture 2's way (FurnitureSteps.Carve), so it turns
    // with the piece (PlacedPiece.SetPose re-cuts it on a turn).
    static NavMeshObstacle Carve(Transform root, Collider c)
    {
        PlacedPiece.BoxIn(root, c, out Bounds box);
        var go = new GameObject("Carve - " + c.name);
        go.transform.SetParent(root, false);
        NavMeshObstacle o = go.AddComponent<NavMeshObstacle>();
        bool round = c is CapsuleCollider;
        o.shape = round ? NavMeshObstacleShape.Capsule : NavMeshObstacleShape.Box;
        o.center = box.center;
        if (round)
        {
            o.radius = Mathf.Max(box.extents.x, box.extents.z);
            o.height = box.size.y;
        }
        else o.size = box.size;
        o.carving = true;
        o.carveOnlyStationary = false;
        return o;
    }

    static GameObject Save(GameObject root, string path)
    {
        GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
        Object.DestroyImmediate(root);
        if (!ok || asset == null) throw new InvalidOperationException($"Couldn't save {path}.");
        return asset;
    }

    // Every mesh under a part, in the root's frame (the model's own bounds, whatever its importer did).
    static Bounds MeshBounds(Transform root, Transform part)
    {
        var all = new Bounds();
        bool any = false;
        if (part == null) return all;
        Matrix4x4 toRoot = root.worldToLocalMatrix;
        foreach (MeshFilter f in part.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null) continue;
            Bounds b = f.sharedMesh.bounds;
            Matrix4x4 m = toRoot * f.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = m.MultiplyPoint3x4(corner);
                if (!any) { all = new Bounds(p, Vector3.zero); any = true; }
                else all.Encapsulate(p);
            }
        }
        return all;
    }

    static bool Same(Bounds a, Bounds b) => Vector3.Distance(a.min, b.min) <= .001f && Vector3.Distance(a.max, b.max) <= .001f;

    static string Words(Bounds b) => $"{Shared.F(b.size.x)} x {Shared.F(b.size.y)} x {Shared.F(b.size.z)} m";

    // ================================================================== the materials and the import

    // The project's materials by name (the folder itself, as Kit 1 reads them), the café kit's (CF_), the café's grain; the ten
    // new CF_ ones made or updated from the manifest.
    static Dictionary<string, Material> GatherMaterials(Dictionary<string, object> made, StringBuilder report)
    {
        var result = new Dictionary<string, Material>();
        foreach (string folder in new[] { ProjectMaterials, Shared.KitMaterials })
        {
            if (!AssetDatabase.IsValidFolder(folder)) continue;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetDirectoryName(path)?.Replace('\\', '/') != folder) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m != null && !result.ContainsKey(m.name)) result[m.name] = m;
            }
        }
        foreach (Material m in AssetDatabase.LoadAllAssetsAtPath(Palette).OfType<Material>())
            if (m.name.StartsWith(Grain, StringComparison.Ordinal)) result[m.name] = m;

        EnsureFolder(Shared.KitMaterials);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) throw new InvalidOperationException("The URP Lit shader wasn't found.");
        int fresh = 0, updated = 0;
        foreach (var pair in made)
        {
            var def = (Dictionary<string, object>)pair.Value;
            string path = $"{Shared.KitMaterials}/{pair.Key}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(lit) { name = pair.Key };
                AssetDatabase.CreateAsset(m, path);
                fresh++;
            }
            else updated++;
            if (m.shader != lit) m.shader = lit;
            m.enableInstancing = true;
            Color colour = ColorUtility.TryParseHtmlString("#" + ((string)def["hex"]).TrimStart('#'), out Color c) ? c : Color.magenta;
            m.SetTexture("_BaseMap", null);
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Smoothness", Convert.ToSingle(def["smoothness"], CultureInfo.InvariantCulture));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", 1f);
            m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Opaque");
            m.renderQueue = -1;
            m.SetColor("_EmissionColor", Color.black);
            m.DisableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(m);
            result[pair.Key] = m;
        }
        AssetDatabase.SaveAssets();
        report.AppendLine($"  info  materials: {fresh} made and {updated} updated in {Shared.KitMaterials}; the project's by name; the café's grain from {Palette}.");
        return result;
    }

    // Kit 1's import settings (CafeKitSteps.Configure), each Blender material remapped by its name; the chestnut to the grain.
    static void Configure(string path, List<string> sources, Dictionary<string, Material> materials, List<string> unmapped)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.bakeAxisConversion = false;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importVisibility = false;
        importer.importBlendShapes = false;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.isReadable = true;
        importer.addCollider = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        foreach (var old in importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)).ToList())
            if (!sources.Contains(old.name)) importer.RemoveRemap(old);
        string piece = Path.GetFileNameWithoutExtension(path);
        foreach (string source in sources)
        {
            string target = source.StartsWith("CC_Wood_", StringComparison.Ordinal) ? Grain + source : source;
            if (materials.TryGetValue(target, out Material mat) || materials.TryGetValue(source, out mat))
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), source), mat);
            else unmapped.Add($"{piece}: {source} (wanted {target})");
        }
        importer.SaveAndReimport();
    }

    // A card's picture as a sprite: no mips, clamped, its alpha its own, crisp at the strip's 60 px.
    static void ImportPicture(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException($"{path} isn't imported: draw it (Tools/Furniture/draw_furniture_cards.py).");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 128;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
