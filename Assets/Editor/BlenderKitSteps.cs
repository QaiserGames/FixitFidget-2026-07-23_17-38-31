#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE BENCH'S TOOLS AND GRACE'S COVER (7 Oct 2026; claude/playtest-3-sessions-2-6-plan.md §4)
//
//   Fixit Fidget > Bench > Bench tools 1 - Import and check the tools (the models only)
//   Fixit Fidget > Night > Grace's cover 1 - Import and check the pieces (the models only)
//   Fixit Fidget > Bench > Bench outline 1 - Every outlined model readable (import settings)   (7 Nov 2026, fix 3.10; and its Undo)
//
// Both kits are built in Blender 5.2 by scripts in Tools/Blender (bench_tools.py, grace_cover.py; sources
// BlenderSource/BenchTools_v1.blend and GraceCover_v1.blend), one FBX per piece with a manifest beside them
// (bench_tools.json in Assets/Art/Models/BenchTools; grace_cover.json in Assets/Art/Models/GraceHouse). Each step
// reads its manifest, sets every FBX's import settings (a still prop at its real size), makes the kit's own
// materials (BT_*.mat in Assets/Art/Materials/BenchTools, URP Lit; Grace's GH_ ones already exist from her
// furniture step), maps every material in the FBX files to the project's material of the same name, checks each
// model (its meshes, its size and triangles as built, upright, its origin where it was built: a tool's working tip,
// a piece's bottom centre, the tweezers' leaves at the heel), and photographs the lot in a preview scene.
//
// Nothing in the café scene changes: the tools go onto the rail in session 4 (the bench's feel), the island and the
// boxes into Grace's house in session 5 (cover). Report and photos: Logs/Bench/bench-tools-<time>/ and
// Logs/Night/grace-cover-<time>/.
//
// 14 OCT 2026 (wave 1 of "the forgiving bench"; specs/blender-wave1.md §5 step 1): the tools' manifest (v3) adds the
// tool rest (BT_ToolRest, its five Seat_* as empties), the old-parts tray (BT_ScrapTray, Slot_1..3), the cloth in the
// hand (BT_ClothHeld, keys Press and Bunch) and the brush's bend (key Bend on BT_Brush). His notes: "i would prefer the
// cloth to actually open up and be used like a cloth". So:
//   * a piece whose manifest lists "blend_shapes_order" imports its blend shapes (normals imported: Blender 5.2 writes
//     the keys' own normals) and is made readable, so the step can measure each key; every other FBX keeps them off;
//   * Unity gives a mesh with blend shapes a SkinnedMeshRenderer instead of a MeshFilter: the checks count both;
//   * each key must be there, in the manifest's order, and must move the mesh (its largest vertex move is reported);
//   * a child with "quaternion_xyzw" (the rest's seats) must sit at that local rotation as well as at its place, and an
//     "empty" child must carry no renderer;
//   * two more photos: the rest with each tool laid on its seat (its origin at the seat, turned as the seat), and the
//     held cloth and the brush with each key at 0 and at 100.
// The repair mat's own step (BenchStageImportSteps, "Bench stage 1") runs through this same Run with its own materials.
// ---------------------------------------------------------------------------
internal static class BlenderKitSteps
{
    [Serializable] class Child { public string name; public float[] at; public bool turned, empty; public float[] quaternion_xyzw; }
    [Serializable] class Piece { public string name, tool, room, what; public int tris, meshes; public Child[] children; public float[] size; public float bottom; public string[] materials; public int islands; public string[] blend_shapes_order; }
    [Serializable] class Manifest { public int version; public Piece[] pieces; }

    const string CafeMaterials = "Assets/Art/Materials";
    const string GraceMaterials = "Assets/Art/Materials/GraceHouse";
    const string ToolMaterials = "Assets/Art/Materials/BenchTools";
    const string DeviceMaterials = "Assets/Art/Materials/Devices";
    public const string ToolModels = "Assets/Art/Models/BenchTools";
    public const string GraceModels = "Assets/Art/Models/GraceHouse";
    public const string DeviceModels = "Assets/Art/Models/Devices";

    [MenuItem("Fixit Fidget/Bench/Bench tools 1 - Import and check the tools (the models only)")]
    static void ImportTools()
    {
        Run("Bench tools 1 - Import and check the tools (the models only)", "[Bench tools] ",
            ToolModels + "/bench_tools.json", ToolModels, "BT_", ToolMaterials, Path.Combine("Logs", "Bench"), "bench-tools",
            PhotographTools);
    }

    // The hero devices (8 Oct 2026): one model each, HD_Phone.fbx, HD_Watch.fbx and HD_Camera.fbx (the main piece as the root; the other
    // pieces as its children where the prefab has them; a child the prefab turns is flagged "turned" in the manifest),
    // built by Tools/Blender/hero_phone.py, hero_watch.py and hero_camera.py. This step imports and checks them;
    // HeroDeviceSteps' "Devices 2" puts their meshes into the PhoneRepair, PocketWatch and GraceReunionCamera prefabs' pieces.
    [MenuItem("Fixit Fidget/Bench/Devices 1 - Import and check the hero devices (the models only)")]
    static void ImportDevices()
    {
        Run("Devices 1 - Import and check the hero devices (the models only)", "[Hero devices] ",
            DeviceModels + "/devices.json", DeviceModels, "HD_", DeviceMaterials, Path.Combine("Logs", "Bench"), "hero-devices",
            PhotographDevices);
    }

    [MenuItem("Fixit Fidget/Night/Grace's cover 1 - Import and check the pieces (the models only)")]
    static void ImportCover() => Debug.Log("[Grace's cover 1] Retired on 16 Nov 2026: her house is her new one now (Fixit Fidget > Night > Grace's new house 3 builds its prefab, 5 puts it in the scene; 4 walks it). Her new house's cover pieces come with its kit when Grace's new house 3 builds it. This step changes nothing.");

    // Before her new house (kept, not on the menu: 16 Nov 2026).
    static void ImportCoverBeforeHerNewHouse()
    {
        Run("Grace's cover 1 - Import and check the pieces (the models only)", "[Grace's cover] ",
            GraceModels + "/grace_cover.json", GraceModels, null, null, Path.Combine("Logs", "Night"), "grace-cover",
            PhotographCover);
    }

    // ------------------------------------------------------------------ the shared step

    // moreMaterials: the caller's own materials (made its own way: the repair mat's are textured, CafeLivedInSteps.Define),
    // added to the ones found by name before the FBX files are mapped. Null: the manifest's own flat ones only.
    internal static void Run(string title, string tag, string manifestPath, string modelFolder, string ownPrefix, string ownMaterialFolder,
                             string logRoot, string logName, Action<List<string>, string, StringBuilder> photograph,
                             Func<StringBuilder, Dictionary<string, Material>> moreMaterials = null)
    {
        var report = new StringBuilder(title + "\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "\n\n");
        int failures = 0;
        void Check(bool ok, string what)
        {
            if (!ok) failures++;
            report.AppendLine((ok ? "PASS  " : "FAIL  ") + what);
        }
        string folder = LogFolder(logRoot, logName);
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("This one is for Edit Mode: stop Play first.");
            string manifestFile = Path.GetFullPath(Path.Combine(Application.dataPath, "..", manifestPath));
            if (!File.Exists(manifestFile)) throw new InvalidOperationException($"No manifest at {manifestPath} (the Tools/Blender export script writes it).");
            string json = File.ReadAllText(manifestFile);
            Manifest manifest = JsonUtility.FromJson<Manifest>(json);
            Dictionary<string, Material> materials = GatherMaterials(json, ownPrefix, ownMaterialFolder, report);
            if (moreMaterials != null)
                foreach (KeyValuePair<string, Material> own in moreMaterials(report))
                    if (own.Value != null) materials[own.Key] = own.Value;

            var models = new List<(Piece piece, string path)>();
            foreach (Piece piece in manifest.pieces)
            {
                string path = modelFolder + "/" + piece.name + ".fbx";
                bool there = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
                Check(there, $"{piece.name}.fbx is in {modelFolder}");
                if (there) models.Add((piece, path));
            }
            var unmapped = new SortedSet<string>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var model in models) Configure(model.path, materials, unmapped, Keys(model.piece).Length > 0);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Check(unmapped.Count == 0, "every material in the FBX files has a project material of the same name" +
                                       (unmapped.Count > 0 ? " (not found: " + string.Join(", ", unmapped) + ")" : ""));

            report.AppendLine();
            report.AppendLine("The pieces (size in metres: across, up, deep):");
            int totalTris = 0;
            foreach (var (piece, path) in models)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                List<(Transform node, Mesh mesh, Renderer renderer)> meshes = MeshesOf(asset);
                int wanted = Mathf.Max(1, piece.meshes);
                if (meshes.Count != wanted) { Check(false, $"{piece.name}: {wanted} mesh(es) ({meshes.Count} found)"); continue; }
                int tris = 0;
                var whole = new Bounds();
                bool first = true, upright = true, mapped = true;
                var names = new List<string>();
                foreach (var (node, mesh, renderer) in meshes)
                {
                    Matrix4x4 toRoot = asset.transform.worldToLocalMatrix * node.localToWorldMatrix;
                    long indices = 0;
                    for (int i = 0; i < mesh.subMeshCount; i++) indices += mesh.GetIndexCount(i);
                    tris += (int)(indices / 3);
                    Bounds b = Transformed(AsBuilt(mesh), toRoot);
                    if (first) { whole = b; first = false; } else whole.Encapsulate(b);
                    // a child the prefab turns (the watch's crown) is built turned on purpose: the manifest flags it
                    bool turnedByDesign = piece.children != null && piece.children.Any(c => c.turned && c.name == node.name);
                    upright &= (turnedByDesign || Quaternion.Angle(toRoot.rotation, Quaternion.identity) < .5f) && (toRoot.lossyScale - Vector3.one).magnitude < .001f;
                    Material[] used = renderer.sharedMaterials;
                    mapped &= used.Length > 0 && used.All(m => m != null && AssetDatabase.GetAssetPath(m).EndsWith(".mat", StringComparison.Ordinal));
                    foreach (Material m in used) if (m != null && !names.Contains(m.name)) names.Add(m.name);
                }
                totalTris += tris;
                var built = new Vector3(piece.size[0], piece.size[1], piece.size[2]);
                bool size = (whole.size - built).magnitude < .012f;
                bool standing = Mathf.Abs(whole.min.y - piece.bottom) < .006f;
                // a jointed piece: each named child where it was built (Unity's axes in the manifest); a seat also turned as
                // built (its quaternion, as Unity imports it), and an empty with nothing drawn on it
                var joints = new StringBuilder();
                bool jointed = true;
                if (piece.children != null)
                    foreach (Child c in piece.children)
                    {
                        Transform t = asset.transform.Find(c.name);
                        var at = new Vector3(c.at[0], c.at[1], c.at[2]);
                        bool hasTurn = c.quaternion_xyzw != null && c.quaternion_xyzw.Length == 4;
                        var turn = hasTurn ? new Quaternion(c.quaternion_xyzw[0], c.quaternion_xyzw[1], c.quaternion_xyzw[2], c.quaternion_xyzw[3]) : Quaternion.identity;
                        bool placed = t != null && (t.localPosition - at).magnitude < .001f;
                        bool turned = t != null && (hasTurn ? Quaternion.Angle(t.localRotation, turn) < .5f : c.turned || Quaternion.Angle(t.localRotation, Quaternion.identity) < .5f);
                        bool bare = t == null || !c.empty || t.GetComponent<Renderer>() == null;
                        bool ok = placed && turned && bare;
                        jointed &= ok;
                        if (ok) joints.Append($"; {c.name} at {V(at)}" + (hasTurn ? $" turned {V(turn.eulerAngles)}" : ""));
                        else if (t == null) joints.Append($"; {c.name} MISSING");
                        else joints.Append($"; {c.name} at {V(t.localPosition)} turned {V(t.localRotation.eulerAngles)} (built at {V(at)}" +
                                           (hasTurn ? $" turned {V(turn.eulerAngles)}" : "") + ")" + (bare ? "" : " WITH A RENDERER (an empty is expected)"));
                    }
                // the keys (blend shapes) in the manifest's order, each moving the mesh; a piece without keys imports none
                string[] keys = Keys(piece);
                string keyText = "";
                bool keyed = true;
                Mesh keyMesh = meshes.Select(m => m.renderer is SkinnedMeshRenderer ? m.mesh : null).FirstOrDefault(m => m != null);
                if (keys.Length > 0)
                {
                    keyed = keyMesh != null && keyMesh.blendShapeCount == keys.Length;
                    var moves = new List<string>();
                    for (int i = 0; keyMesh != null && i < keyMesh.blendShapeCount; i++)
                    {
                        string name = keyMesh.GetBlendShapeName(i);
                        float moved = KeyMove(keyMesh, i);
                        // a key that moves nothing was lost on the way (a mesh that can't be read is reported, not failed)
                        bool good = i < keys.Length && name == keys[i] && (float.IsNaN(moved) || moved >= .0005f);
                        keyed &= good;
                        moves.Add($"{name} {(float.IsNaN(moved) ? "unread" : (moved * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " mm")}{(good ? "" : " (NOT AS BUILT)")}");
                    }
                    keyText = keyMesh == null ? $"; NO KEYS imported (wanted {string.Join(", ", keys)})"
                                              : $"; keys {string.Join(", ", moves)} (largest vertex move each; built {string.Join(", ", keys)})";
                }
                else
                {
                    keyed = meshes.All(m => m.mesh.blendShapeCount == 0);
                    if (!keyed) keyText = "; keys imported where none were built";
                }
                // Unity's importer may drop a few sliver triangles (the camera loses 20 of 10,900): within half a percent is whole
                bool wholeMesh = Mathf.Abs(tris - piece.tris) <= Mathf.Max(2, piece.tris / 200);
                Check(mapped && upright && size && standing && jointed && wholeMesh && keyed,
                      $"{piece.name}: {piece.what}; {tris} triangles{(tris == piece.tris ? "" : " (built with " + piece.tris + (wholeMesh ? ", slivers dropped on import)" : ")"))}, " +
                      $"{V(whole.size)}{(size ? "" : " (built " + V(built) + ")")}, {(upright ? "upright" : "TURNED or scaled")}, " +
                      $"{(standing ? "origin where it was built" : "bottom at " + whole.min.y.ToString("0.000", CultureInfo.InvariantCulture) + " (built " + piece.bottom.ToString("0.000", CultureInfo.InvariantCulture) + ")")}" +
                      $"{joints}{keyText}, {names.Count} material(s){(mapped ? "" : " (NOT all project materials: " + string.Join(", ", names) + ")")}");
            }
            report.AppendLine($"{models.Count} pieces, {totalTris} triangles in all.");
            report.AppendLine();
            try { photograph(models.Select(m => m.path).ToList(), folder, report); }
            catch (Exception e) { Check(false, "the photos: " + e.Message); }
            report.AppendLine();
            report.AppendLine(failures == 0 ? "All good." : failures + " check(s) failed.");
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            // 7 Nov 2026: "PASS" in the line, so the lab queue (which reads only the line its pattern matches) counts a clean import as a pass.
            string line = tag + (failures == 0 ? "PASS: imported and checked. " : failures + " check(s) FAILED. ") + folder + "\n" + report;
            if (failures == 0) Debug.Log(line); else Debug.LogError(line);
        }
        catch (Exception e)
        {
            Debug.LogError(tag + "The import FAILED: " + e.Message + "\n" + report + "\n" + e);
        }
    }

    // The kit's own materials from the manifest ("materials": {"NAME": {"hex": .., "smoothness": ..}}), made or updated
    // (URP Lit, flat colour); then Grace's and the café's that already exist, by name.
    static Dictionary<string, Material> GatherMaterials(string json, string ownPrefix, string ownFolder, StringBuilder report)
    {
        var result = new Dictionary<string, Material>();
        int made = 0;
        if (ownPrefix != null)
        {
            if (!AssetDatabase.IsValidFolder(ownFolder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(ownFolder)?.Replace('\\', '/'), Path.GetFileName(ownFolder));
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new InvalidOperationException("The URP Lit shader was not found.");
            foreach (var pair in ReadMaterials(json, "\"materials\": {"))
            {
                string name = pair.Key;
                if (!name.StartsWith(ownPrefix, StringComparison.Ordinal)) continue;
                string path = ownFolder + "/" + name + ".mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(lit) { name = name, enableInstancing = true };
                    AssetDatabase.CreateAsset(material, path);
                    made++;
                }
                if (!ColorUtility.TryParseHtmlString("#" + pair.Value.hex, out Color colour)) throw new InvalidOperationException("Bad colour for " + name);
                if (material.shader != lit) material.shader = lit;
                material.SetColor("_BaseColor", colour);
                material.SetFloat("_Smoothness", pair.Value.smoothness);
                material.SetFloat("_Metallic", pair.Value.metallic);     // the hero kit (8 Oct): plated steel and brass are metal
                EditorUtility.SetDirty(material);
                result[name] = material;
            }
            AssetDatabase.SaveAssets();
        }
        foreach (string root in new[] { GraceMaterials, CafeMaterials })
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetDirectoryName(path)?.Replace('\\', '/') != root) continue;     // not the sub-folders (the dispenser's BF_ family)
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m != null && !result.ContainsKey(m.name)) result[m.name] = m;
            }
        report.AppendLine($"Materials: {(ownPrefix != null ? result.Count(p => p.Key.StartsWith(ownPrefix)) + " of the kit's in " + ownFolder + " (" + made + " new), " : "")}" +
                          $"{result.Count(p => p.Key.StartsWith("GH_"))} of Grace's, {result.Count(p => !p.Key.StartsWith("GH_") && (ownPrefix == null || !p.Key.StartsWith(ownPrefix)))} of the café's, by name.");
        return result;
    }

    static Dictionary<string, (string hex, float smoothness, float metallic)> ReadMaterials(string json, string section)
    {
        var result = new Dictionary<string, (string, float, float)>();
        int at = json.IndexOf(section, StringComparison.Ordinal);
        if (at < 0) return result;
        int open = at + section.Length - 1;
        int depth = 0, end = open;
        for (int i = open; i < json.Length; i++)
        {
            if (json[i] == '{') depth++;
            else if (json[i] == '}' && --depth == 0) { end = i; break; }
        }
        string body = json.Substring(open + 1, end - open - 1);
        int pos = 0;
        while (true)
        {
            int q = body.IndexOf('"', pos);
            if (q < 0) break;
            int q2 = body.IndexOf('"', q + 1);
            string name = body.Substring(q + 1, q2 - q - 1);
            int o = body.IndexOf('{', q2);
            int c = body.IndexOf('}', o);
            if (o < 0 || c < 0) break;
            string entry = body.Substring(o + 1, c - o - 1);
            string hex = Field(entry, "hex"), smooth = Field(entry, "smoothness"), metal = Field(entry, "metallic");
            if (!string.IsNullOrEmpty(hex))
                result[name] = (hex, float.Parse(string.IsNullOrEmpty(smooth) ? "0.3" : smooth, CultureInfo.InvariantCulture),
                                float.Parse(string.IsNullOrEmpty(metal) ? "0" : metal, CultureInfo.InvariantCulture));
            pos = c + 1;
        }
        return result;
    }

    static string Field(string entry, string key)
    {
        int at = entry.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
        if (at < 0) return null;
        int colon = entry.IndexOf(':', at);
        int i = colon + 1;
        while (i < entry.Length && char.IsWhiteSpace(entry[i])) i++;
        if (i < entry.Length && entry[i] == '"') { int e = entry.IndexOf('"', i + 1); return entry.Substring(i + 1, e - i - 1); }
        int end = i;
        while (end < entry.Length && (char.IsDigit(entry[end]) || entry[end] == '.' || entry[end] == '-' || entry[end] == 'e' || entry[end] == 'E')) end++;
        return entry.Substring(i, end - i);
    }

    // Every mesh in a model, drawn by a MeshRenderer (its MeshFilter's mesh) or a SkinnedMeshRenderer (Unity's choice for a
    // mesh with blend shapes: the held cloth, the brush since 14 Oct).
    internal static List<(Transform node, Mesh mesh, Renderer renderer)> MeshesOf(GameObject root)
    {
        var list = new List<(Transform node, Mesh mesh, Renderer renderer)>();
        if (root == null) return list;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (r is SkinnedMeshRenderer skinned)
            {
                if (skinned.sharedMesh != null) list.Add((r.transform, skinned.sharedMesh, r));
            }
            else if (r is MeshRenderer)
            {
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f != null && f.sharedMesh != null) list.Add((r.transform, f.sharedMesh, r));
            }
        }
        return list;
    }

    static string[] Keys(Piece piece) => piece.blend_shapes_order ?? Array.Empty<string>();

    // Unity's mesh.bounds takes in every key's reach (15 Oct: the held cloth's 44 x 49 mm wad reads 59 x 57 mm, the union of
    // its rest, Press and Bunch), so a keyed mesh is measured from its own vertices at rest, as it was built. Keyed meshes
    // are readable (Configure); one that isn't keeps the bounds.
    static Bounds AsBuilt(Mesh mesh)
    {
        if (mesh.blendShapeCount == 0 || !mesh.isReadable) return mesh.bounds;
        Vector3[] v = mesh.vertices;
        if (v.Length == 0) return mesh.bounds;
        var b = new Bounds(v[0], Vector3.zero);
        for (int i = 1; i < v.Length; i++) b.Encapsulate(v[i]);
        return b;
    }

    // A key's largest vertex move, in metres (its last frame against the rest pose); NaN when the mesh can't be read.
    static float KeyMove(Mesh mesh, int shape)
    {
        try
        {
            int frames = mesh.GetBlendShapeFrameCount(shape);
            if (frames < 1) return 0f;
            int n = mesh.vertexCount;
            var moved = new Vector3[n];
            mesh.GetBlendShapeFrameVertices(shape, frames - 1, moved, new Vector3[n], new Vector3[n]);
            float most = 0f;
            foreach (Vector3 d in moved) most = Mathf.Max(most, d.magnitude);
            return most;
        }
        catch (Exception) { return float.NaN; }
    }

    // blendShapes: the manifest lists keys for this piece (the held cloth's Press and Bunch, the brush's Bend). Off for
    // every other FBX, as before (14 Oct: "it must import blend shapes for BT_ClothHeld and BT_Brush", blender-wave1 §5).
    // A keyed mesh is also readable: the check measures each key, and the bench's code may read the pressed pad's size.
    //
    // 7 Nov 2026 (fix 3.10; his playtest of 6 Nov, M59: "The highlight on the tools, like on the screwdriver specifically does not
    // look good. Or on the pry... on the cleaning brush, it looks really good."). Readable was tied to the keys alone
    // (`isReadable = blendShapes`), so the brush's outline closed and every other tool's and device's opened at each edge: the
    // outline smooths a copy of the mesh's normals, which needs Read/Write (BenchOutline.Smoothed). Every model the outline can
    // touch is readable now (OutlinedModelFolders: the tools, the upgraded tools, the hero devices; Bench outline 1 below finds
    // the rest through the prefabs and the scene). The cost is a CPU copy of each mesh: under 1 MB for the bench's kit.
    internal static readonly string[] OutlinedModelFolders = { ToolModels, DeviceModels, "Assets/Data/Resources/BenchTools" };

    /// <summary>A model in one of the folders whose meshes the bench's outline draws round (it must import readable).</summary>
    internal static bool Outlined(string path) =>
        path != null && OutlinedModelFolders.Any(folder => path.StartsWith(folder + "/", StringComparison.Ordinal));

    internal static void Configure(string path, Dictionary<string, Material> materials, SortedSet<string> unmapped, bool blendShapes = false)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.bakeAxisConversion = false;
        importer.importAnimation = false;
        // A keyed mesh needs a SkinnedMeshRenderer to show its keys, and Unity 6.5 makes one only under a rig: with rig None
        // the keys import onto the mesh but the model gets a plain MeshRenderer (15 Oct, the keys probe: Generic and Legacy
        // give a SkinnedMeshRenderer, None never does). Generic with no avatar: no bones, no clips, just the skinned renderer.
        importer.animationType = blendShapes ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        if (blendShapes) importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importVisibility = false;
        importer.importBlendShapes = blendShapes;
        // Blender 5.2's FBX writes each key's own normals (with a nudge for Unity when they are all zero), so they import.
        if (blendShapes) importer.importBlendShapeNormals = ModelImporterNormals.Import;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.isReadable = blendShapes || Outlined(path);   // 7 Nov 2026: every outlined model (the comment above)
        importer.addCollider = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        foreach (Renderer r in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Renderer>(true))
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null) continue;
                if (materials.TryGetValue(m.name, out Material target))
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), target);
                else unmapped.Add(m.name);
            }
        importer.SaveAndReimport();
    }

    // ------------------------------------------------------------------ Bench outline 1 (7 Nov 2026, fix 3.10)
    //
    //   Fixit Fidget > Bench > Bench outline 1 - Every outlined model readable (import settings)
    //   Fixit Fidget > Bench > Bench outline 1 - Undo: put back each model's Read/Write as it was
    //
    // The models already in his project keep the import settings an older Configure gave them (the screwdriver, the pry, the
    // tweezers, the cloth at rest and the hero devices unreadable, 26 Oct's .meta files), so this turns Read/Write on for every
    // model whose meshes the outline can draw round, found three ways: the kit's folders (OutlinedModelFolders: every model in
    // them), the device and tool prefabs (Assets/AssetsPrefabs, Assets/GraceShowcase, Assets/Data: any prefab with a job or a
    // tool on it), and the open scene's tools on the rest and devices. Only that one flag changes, nothing in a scene or a
    // prefab: nothing to save. Unity has no Undo for an import setting, so the step keeps the list it changed (EditorPrefs and
    // the report) and the Undo menu turns exactly those back off. A mesh no import setting can make readable (a mesh asset, a
    // built-in) is named and fails the step. Report: Logs/Bench/outline-readable-<time>/report.txt.

    const string OutlineMenu = "Fixit Fidget/Bench/Bench outline 1 - Every outlined model readable (import settings)";
    const string OutlineUndoMenu = "Fixit Fidget/Bench/Bench outline 1 - Undo: put back each model's Read/Write as it was";
    const string OutlineTag = "[Bench outline] ";
    const string OutlineChangedKey = "FixitFidget.BenchOutline1.Changed";
    static readonly string[] OutlinedPrefabFolders = { "Assets/AssetsPrefabs", "Assets/GraceShowcase", "Assets/Data" };

    [MenuItem(OutlineMenu)]
    static void MakeOutlinedReadable()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(OutlineTag + "FAILED: stop Play mode first (import settings change in Edit Mode)."); return; }
        var report = new StringBuilder("Bench outline 1 - Every outlined model readable (import settings)\n" +
                                       DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "\n\n");
        string folder = LogFolder(Path.Combine("Logs", "Bench"), "outline-readable");
        try
        {
            var models = new SortedDictionary<string, string>(StringComparer.Ordinal);   // model path -> where it was found
            var stuck = new SortedSet<string>(StringComparer.Ordinal);                     // meshes no import setting can fix
            var meshes = new List<Mesh>();

            // 1. Every model in the kit's folders.
            foreach (string root in OutlinedModelFolders)
            {
                if (!AssetDatabase.IsValidFolder(root)) { report.AppendLine($"note  {root}: no such folder here"); continue; }
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { root }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (AssetImporter.GetAtPath(path) is ModelImporter && !models.ContainsKey(path)) models[path] = root;
                }
            }
            // 2. The device and tool prefabs: the models their outlined meshes come from.
            int prefabs = 0;
            foreach (string root in OutlinedPrefabFolders)
            {
                if (!AssetDatabase.IsValidFolder(root)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { root }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null || prefab.GetComponentInChildren<JobBase>(true) == null && prefab.GetComponentInChildren<ToolPickup>(true) == null) continue;
                    prefabs++;
                    BenchOutline.OutlinedMeshes(prefab, meshes);
                    Gather(meshes, Path.GetFileNameWithoutExtension(path), models, stuck);
                }
            }
            // 3. The open scene's tools on the rest (scene objects in the café) and any device lying in it.
            int sceneThings = 0;
            foreach (ToolPickup tool in Object.FindObjectsByType<ToolPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                sceneThings++;
                BenchOutline.OutlinedMeshes(tool.gameObject, meshes);
                Gather(meshes, "the scene's " + tool.name, models, stuck);
            }
            foreach (JobBase job in Object.FindObjectsByType<JobBase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (EditorUtility.IsPersistent(job)) continue;
                sceneThings++;
                BenchOutline.OutlinedMeshes(job.gameObject, meshes);
                Gather(meshes, "the scene's " + job.name, models, stuck);
            }
            report.AppendLine($"Looked at: the folders {string.Join(", ", OutlinedModelFolders)}; {prefabs} device or tool prefab(s) in " +
                              $"{string.Join(", ", OutlinedPrefabFolders)}; {sceneThings} tool(s) and device(s) in the open scene " +
                              $"({UnityEngine.SceneManagement.SceneManager.GetActiveScene().path}).");
            report.AppendLine();

            var changed = new List<string>();
            int already = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (KeyValuePair<string, string> model in models)
                {
                    var importer = (ModelImporter)AssetImporter.GetAtPath(model.Key);
                    if (importer.isReadable) { already++; report.AppendLine($"PASS  {model.Key}: already readable ({model.Value})"); continue; }
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                    changed.Add(model.Key);
                    report.AppendLine($"PASS  {model.Key}: made readable ({model.Value})");
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            foreach (string mesh in stuck) report.AppendLine($"FAIL  {mesh}: no import setting can make it readable (not from a model file): the outline round it opens at its edges");

            // What the Undo puts back: the models this run changed, added to any an earlier run changed and the Undo hasn't put back.
            var remembered = new SortedSet<string>(EditorPrefs.GetString(OutlineChangedKey, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
            foreach (string path in changed) remembered.Add(path);
            EditorPrefs.SetString(OutlineChangedKey, string.Join("\n", remembered));
            File.WriteAllText(Path.Combine(folder, "changed.txt"), string.Join("\n", changed));

            report.AppendLine();
            string verdict = stuck.Count == 0
                ? $"PASS: {models.Count} outlined model(s) readable ({changed.Count} made readable now, {already} already were)."
                : $"FAILED: {stuck.Count} outlined mesh(es) can't be made readable by an import setting; {models.Count} model(s) readable ({changed.Count} now).";
            report.AppendLine(verdict);
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            string line = OutlineTag + verdict + " " + folder + "\n" + report;
            if (stuck.Count == 0) Debug.Log(line); else Debug.LogError(line);
        }
        catch (Exception e)
        {
            Debug.LogError(OutlineTag + "FAILED: " + e.Message + "\n" + report + "\n" + e);
        }
    }

    // The models the meshes come from (a model file's importer), or the meshes no import setting can make readable.
    static void Gather(List<Mesh> meshes, string where, SortedDictionary<string, string> models, SortedSet<string> stuck)
    {
        foreach (Mesh mesh in meshes)
        {
            if (mesh == null) continue;
            string path = AssetDatabase.GetAssetPath(mesh);
            if (!string.IsNullOrEmpty(path) && AssetImporter.GetAtPath(path) is ModelImporter)
            {
                if (!models.ContainsKey(path)) models[path] = where;
            }
            else if (!mesh.isReadable) stuck.Add($"{mesh.name} ({(string.IsNullOrEmpty(path) ? "no file" : path)}, under {where})");
        }
    }

    [MenuItem(OutlineUndoMenu)]
    static void UndoOutlinedReadable()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(OutlineTag + "FAILED: stop Play mode first."); return; }
        string[] paths = EditorPrefs.GetString(OutlineChangedKey, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        int put = 0;
        var missing = new List<string>();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in paths)
            {
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) { missing.Add(path); continue; }
                if (!importer.isReadable) continue;
                importer.isReadable = false;
                importer.SaveAndReimport();
                put++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        EditorPrefs.DeleteKey(OutlineChangedKey);
        Debug.Log(OutlineTag + $"PASS: Undo: Read/Write put back off on {put} model(s) Bench outline 1 had turned on" +
                  (missing.Count > 0 ? $" ({missing.Count} no longer there: {string.Join(", ", missing)})" : "") +
                  ". A kit's own import (Bench tools 1, Devices 1, Bench tools 2) turns it on again for its models.");
    }

    // ------------------------------------------------------------------ the photos

    internal sealed class Studio : IDisposable
    {
        public readonly PreviewRenderUtility Utility = new PreviewRenderUtility();
        readonly List<Object> made = new List<Object>();
        readonly Shader lit = Shader.Find("Universal Render Pipeline/Lit");

        public Studio()
        {
            Camera cam = Utility.camera;
            cam.nearClipPlane = .02f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.83f, .82f, .79f);
            Utility.lights[0].intensity = 1.25f;
            Utility.lights[0].color = new Color(1f, .95f, .88f);
            Utility.lights[0].transform.rotation = Quaternion.Euler(48f, 160f, 0f);
            Utility.lights[1].intensity = .55f;
            Utility.lights[1].transform.rotation = Quaternion.Euler(35f, -60f, 0f);
            Utility.ambientColor = new Color(.34f, .33f, .31f);
        }

        public Material Flat(Color c)
        {
            var m = new Material(lit) { color = c };
            made.Add(m);
            return m;
        }

        // A stand-in from Unity's built-in meshes (never GameObject.CreatePrimitive, which would land in the open scene).
        public GameObject Primitive(PrimitiveType type, string name, Vector3 at, Vector3 scale, Material m, Vector3? euler = null)
        {
            var go = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>(type + ".fbx");
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(euler ?? Vector3.zero));
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            Utility.AddSingleGO(go);
            return go;
        }

        public GameObject Place(string path, Vector3 at, Vector3 euler, float scale = 1f)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return null;
            GameObject go = Utility.InstantiatePrefabInScene(asset);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(euler));
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        public void Shoot(string file, Vector3 from, Vector3 at, float fov, int width = 1600, int height = 900)
        {
            Camera cam = Utility.camera;
            cam.fieldOfView = fov;
            cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            Utility.BeginStaticPreview(new Rect(0f, 0f, width, height));
            Utility.Render(true);
            Utility.Render(true);
            Texture2D picture = Utility.EndStaticPreview();
            File.WriteAllBytes(file, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
        }

        public void Dispose()
        {
            Utility.Cleanup();
            foreach (Object o in made) if (o != null) Object.DestroyImmediate(o);
        }
    }

    // Each device as the close-up camera sees it: lying on a mat, from 58° above; its front, then turned over, its back.
    static void PhotographDevices(List<string> paths, string folder, StringBuilder report)
    {
        var shot = new List<string>();
        foreach (var (file, lift, back, dist) in new[] { ("HD_Phone", .0045f, 180f, .40f), ("HD_Watch", .021f, 180f, .50f), ("HD_Camera", .024f, 0f, .60f) })
        {
            string path = paths.FirstOrDefault(p => p.EndsWith("/" + file + ".fbx", StringComparison.Ordinal));
            if (path == null) continue;
            using (var s = new Studio())
            {
                s.Primitive(PrimitiveType.Cube, "Bench top (photo)", new Vector3(0f, -.03f, 0f), new Vector3(.8f, .04f, .5f), s.Flat(new Color(.56f, .36f, .20f)));
                s.Primitive(PrimitiveType.Cube, "Mat (photo)", new Vector3(0f, -.007f, 0f), new Vector3(.6f, .006f, .36f), s.Flat(new Color(.24f, .33f, .47f)));
                GameObject device = s.Place(path, new Vector3(0f, lift, 0f), Vector3.zero);
                Vector3 from = new Vector3(0f, Mathf.Sin(58f * Mathf.Deg2Rad) * dist, -Mathf.Cos(58f * Mathf.Deg2Rad) * dist);
                string tag = file.Substring(3).ToLowerInvariant();
                s.Shoot(Path.Combine(folder, $"{tag}-1-the-front-from-the-close-up.png"), from, Vector3.zero, 30f);
                s.Shoot(Path.Combine(folder, $"{tag}-2-the-front-close.png"), new Vector3(.08f, .12f, -.12f) * (dist / .40f), new Vector3(0f, 0f, -.02f), 26f);
                if (back != 0f)
                {
                    if (device != null) device.transform.rotation = Quaternion.Euler(0f, 0f, back);     // over onto its face: the back up
                    s.Shoot(Path.Combine(folder, $"{tag}-3-the-back-from-the-close-up.png"), from, Vector3.zero, 30f);
                }
                shot.Add(tag);
            }
        }
        report.AppendLine($"Photos (a preview scene, each device on a mat under the close-up camera's angle; the café scene isn't touched): " +
                          $"{string.Join(", ", shot.Select(t => t + "-1-the-front-from-the-close-up, " + t + "-2-the-front-close, " + t + "-3-the-back-from-the-close-up"))}, in {folder}");
    }

    // The tools as the inspection camera will see them: points down on a bench top, leaning back 20°, 0.55 m away.
    static void PhotographTools(List<string> paths, string folder, StringBuilder report)
    {
        using (var s = new Studio())
        {
            s.Primitive(PrimitiveType.Cube, "Bench top (photo)", new Vector3(0f, -.02f, 0f), new Vector3(.8f, .04f, .5f), s.Flat(new Color(.56f, .36f, .20f)));
            string[] order = { "BT_Screwdriver", "BT_Tweezers", "BT_Brush", "BT_PryTool", "BT_Cloth" };
            float x = -.11f;
            int placed = 0;
            foreach (string name in order)
            {
                string path = paths.FirstOrDefault(p => p.EndsWith("/" + name + ".fbx", StringComparison.Ordinal));
                if (path == null) continue;
                // Blender's -Y (the tool's front) is Unity's +Z: lean the handle back, away from the camera on +Z
                if (s.Place(path, new Vector3(x, 0f, 0f), new Vector3(-20f, 0f, 0f)) != null) placed++;
                x += .055f;
            }
            s.Shoot(Path.Combine(folder, "1-on-the-rail.png"), new Vector3(0f, .25f, .55f), new Vector3(0f, .06f, 0f), 40f);
            s.Shoot(Path.Combine(folder, "2-close.png"), new Vector3(.14f, .14f, .30f), new Vector3(0f, .07f, 0f), 34f);
            s.Shoot(Path.Combine(folder, "3-from-above.png"), new Vector3(0f, .45f, .12f), new Vector3(0f, .05f, 0f), 36f);
            report.AppendLine($"Photos (a preview scene, {placed} tools points-down on a bench top as the rail will hold them; the café scene isn't touched): 1-on-the-rail, 2-close, 3-from-above, in {folder}");
        }

        // 14 Oct: the rest as the bench stage will use it (the rig's frame: +x his right, +z away; built with no turn), each
        // tool laid on its own seat (its origin, the working tip, at the Seat_*, turned as the seat), the tray behind; seen
        // from the close-up's 58 degrees. "Modelled right, placed wrong" (the cloth in the caddy) is what this photo catches.
        string P(string name) => paths.FirstOrDefault(p => p.EndsWith("/" + name + ".fbx", StringComparison.Ordinal));
        string rest = P("BT_ToolRest");
        if (rest != null)
            using (var s = new Studio())
            {
                s.Primitive(PrimitiveType.Cube, "Bench top (photo)", new Vector3(0f, -.02f, 0f), new Vector3(.8f, .04f, .5f), s.Flat(new Color(.56f, .36f, .20f)));
                s.Primitive(PrimitiveType.Cube, "Mat (photo)", new Vector3(0f, .0025f, 0f), new Vector3(.6f, .005f, .36f), s.Flat(new Color(.31f, .44f, .63f)));
                GameObject restGo = s.Place(rest, new Vector3(0f, .005f, 0f), Vector3.zero);
                int seated = 0;
                var missing = new List<string>();
                foreach (var (seat, file) in new[] { ("Seat_Screwdriver", "BT_Screwdriver"), ("Seat_Pry", "BT_PryTool"), ("Seat_Tweezers", "BT_Tweezers"), ("Seat_Brush", "BT_Brush"), ("Seat_Cloth", "BT_Cloth") })
                {
                    Transform at = restGo != null ? restGo.transform.Find(seat) : null;
                    string tool = P(file);
                    if (at == null || tool == null) { missing.Add(seat); continue; }
                    if (s.Place(tool, at.position, at.rotation.eulerAngles) != null) seated++;
                }
                string tray = P("BT_ScrapTray");
                if (tray != null) s.Place(tray, new Vector3(.17f, .005f, .1f), Vector3.zero);
                float pitch = 58f * Mathf.Deg2Rad;
                s.Shoot(Path.Combine(folder, "4-the-rest-with-each-tool-on-its-seat.png"), new Vector3(.04f, .005f + Mathf.Sin(pitch) * .5f, .02f - Mathf.Cos(pitch) * .5f), new Vector3(.04f, .01f, .02f), 40f);
                s.Shoot(Path.Combine(folder, "5-the-rest-from-the-side.png"), new Vector3(.34f, .1f, .02f), new Vector3(0f, .012f, .02f), 34f);
                report.AppendLine($"Photos: the rest with {seated} of 5 tools laid on their seats (each tool's origin at its Seat_*, turned as the seat), the tray behind it" +
                                  $"{(missing.Count > 0 ? " (not found: " + string.Join(", ", missing) + ")" : "")}: 4-the-rest-with-each-tool-on-its-seat, 5-the-rest-from-the-side");
            }

        // The keys: the held cloth at rest, pressed and bunched (its stroke runs along +X), then the brush straight and bent.
        string held = P("BT_ClothHeld"), brush = P("BT_Brush");
        if (held != null || brush != null)
            using (var s = new Studio())
            {
                s.Primitive(PrimitiveType.Cube, "Glass (photo)", new Vector3(0f, -.002f, 0f), new Vector3(.5f, .004f, .2f), s.Flat(new Color(.20f, .22f, .25f)));
                int posed = 0;
                float x = -.13f;
                foreach (var (file, key) in new[] { (held, ""), (held, "Press"), (held, "Bunch"), (brush, ""), (brush, "Bend") })
                {
                    GameObject go = file != null ? s.Place(file, new Vector3(x, 0f, 0f), Vector3.zero) : null;
                    SkinnedMeshRenderer skinned = go != null ? go.GetComponentInChildren<SkinnedMeshRenderer>() : null;
                    if (skinned != null && skinned.sharedMesh != null && key.Length > 0)
                    {
                        int i = skinned.sharedMesh.GetBlendShapeIndex(key);
                        if (i >= 0) { skinned.SetBlendShapeWeight(i, 100f); posed++; }
                    }
                    x += .065f;
                }
                s.Shoot(Path.Combine(folder, "6-held-cloth-rest-press-bunch-then-brush-straight-bent.png"), new Vector3(0f, .26f, -.32f), new Vector3(0f, .04f, 0f), 34f);
                report.AppendLine($"Photos: the held cloth at rest, pressed and bunched, then the brush straight and bent ({posed} of 3 keys at 100): 6-held-cloth-rest-press-bunch-then-brush-straight-bent");
            }
    }

    // The island and the boxes, and the cover test: a crouched Ace (his 1.0 m capsule) 0.45 m behind each piece,
    // seen from Grace's eye (1.70 m) at 1.5 m and 2.5 m from the piece's face.
    static void PhotographCover(List<string> paths, string folder, StringBuilder report)
    {
        using (var s = new Studio())
        {
            s.Primitive(PrimitiveType.Cube, "Floor (photo)", new Vector3(.7f, -.01f, 0f), new Vector3(10f, .02f, 10f), s.Flat(new Color(.73f, .66f, .55f)));
            string island = paths.FirstOrDefault(p => p.EndsWith("/GH_KitchenIsland.fbx", StringComparison.Ordinal));
            string boxes = paths.FirstOrDefault(p => p.EndsWith("/GH_BoxStack.fbx", StringComparison.Ordinal));
            int placed = 0;
            const float islandDeep = .56f, boxesDeep = .472f;
            // the fronts face +Z (Blender's -Y); Grace stands on the +Z side, Ace crouches on the -Z side
            if (island != null && s.Place(island, Vector3.zero, Vector3.zero) != null) placed++;
            if (boxes != null && s.Place(boxes, new Vector3(1.4f, 0f, -.1f), Vector3.zero) != null) placed++;
            Material ace = s.Flat(new Color(.85f, .54f, .35f));
            // a crouched Ace: radius 0.35, 1.0 m tall (the capsule primitive is 2 m tall at radius 0.5)
            s.Primitive(PrimitiveType.Capsule, "Ace crouched, behind the island (photo)", new Vector3(0f, .5f, -(islandDeep / 2f + .45f)), new Vector3(.7f, .5f, .7f), ace);
            s.Primitive(PrimitiveType.Capsule, "Ace crouched, behind the boxes (photo)", new Vector3(1.4f, .5f, -.1f - (boxesDeep / 2f + .45f)), new Vector3(.7f, .5f, .7f), ace);
            s.Shoot(Path.Combine(folder, "1-the-pieces.png"), new Vector3(3.2f, 1.9f, 3.0f), new Vector3(.7f, .55f, 0f), 40f);
            foreach (float dist in new[] { 1.5f, 2.5f })
                s.Shoot(Path.Combine(folder, $"2-grace-at-{dist:0.0}m.png"), new Vector3(0f, 1.70f, islandDeep / 2f + dist), new Vector3(0f, 1.0f, 0f), 50f);
            s.Shoot(Path.Combine(folder, "3-grace-at-1.5m-boxes.png"), new Vector3(1.4f, 1.70f, -.1f + boxesDeep / 2f + 1.5f), new Vector3(1.4f, 1.0f, -.1f), 50f);
            s.Shoot(Path.Combine(folder, "4-from-the-side.png"), new Vector3(-3.2f, 1.4f, -.3f), new Vector3(.7f, .7f, -.3f), 40f);
            report.AppendLine($"Photos (a preview scene, {placed} pieces with a crouched Ace 0.45 m behind each, seen from Grace's eye at 1.70 m; the café scene isn't touched): 1-the-pieces .. 4-from-the-side, in {folder}");
        }
    }

    // ------------------------------------------------------------------ helpers

    internal static Bounds Transformed(Bounds b, Matrix4x4 m)
    {
        var result = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
            result.Encapsulate(m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z)));
        return result;
    }

    internal static string LogFolder(string root, string name)
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", root,
            name + "-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)));
        Directory.CreateDirectory(folder);
        return folder;
    }

    internal static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.000}, {1:0.000}, {2:0.000})", v.x, v.y, v.z);
}
#endif
