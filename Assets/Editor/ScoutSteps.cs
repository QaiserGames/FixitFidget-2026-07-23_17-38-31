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
// FIXIT FIDGET > SITE > SCOUT (16 Nov 2026, Round 2 part two: the ledger's hole 14). Look before building; all three read-only.
//
//   Scout 1 - Photograph the spots in Logs/Scout/shots.txt (Edit Mode, read-only)
//       Every line of the list (WorldScout has its format) from a camera of its own, by the scene's daylight as the file has it:
//       what is there, how big, how far. A "fp" line is taken from Ace's eye height at the game's walking field of view; a "roof"
//       line is the lab's (Scout 3) and is skipped here. Photos (1920 x 1080 JPG) and report.txt: Logs/Scout/edit-<time>/.
//   Scout 2 - Measure the prefabs in Logs/Scout/prefabs.txt (read-only)
//       One line a prefab: its asset path, or a bare name (found by name), or a folder ending in "/*" (every prefab in it). For
//       each: its size, where its box sits from its pivot (so a step can stand it on a floor or against a wall without guessing),
//       its triangles, materials and colliders. Written to Logs/Scout/prefabs-<time>.txt.
//   Scout 3 - Photograph the same spots at night, in the game (lab, read-only)
//       WorldScout in a lab Play session on the Night 0 lab's own made-up save: the "fp" and "roof" lines through the game's own
//       cameras, as a player meets them. Photos: Logs/Scout/night-<time>/. His playtest save is never used.
//
//   Scout 4 - Picture the prefabs in Logs/Scout/catalogue.txt (read-only)
//       The same kind of list as Scout 2's (a folder line may end " | <regex>" to take only the names that match). Each prefab is
//       stood by itself 300 m above the city (hidden, never saved), lit by the scene's own sun, and pictured from two sides
//       into one 768 x 384 JPG named after it: a piece is chosen by its looks, not by its name. Logs/Scout/catalogue-<time>/.
//       A line "<prefab name> @ <material path>" pictures the prefab wearing that material on every part (a pack's other palettes).
//
// Each ends with one line the lab queue can read: "[Scout] N photos, done: ...", "[Scout] N prefabs measured, done: ...",
// "[Scout] N night photos, done: ...", "[Scout] N prefabs pictured, done: ...".
// ---------------------------------------------------------------------------
internal static class ScoutSteps
{
    const string Menu = "Fixit Fidget/Site/";
    const string PhotographMenu = Menu + "Scout 1 - Photograph the spots in Logs›Scout›shots.txt (Edit Mode, read-only)";
    const string MeasureMenu = Menu + "Scout 2 - Measure the prefabs in Logs›Scout›prefabs.txt (read-only)";
    const string NightMenu = Menu + "Scout 3 - Photograph the same spots at night, in the game (lab, read-only)";
    const string CatalogueMenu = Menu + "Scout 4 - Picture the prefabs in Logs›Scout›catalogue.txt (read-only)";
    const string Tag = WorldScout.Tag + " ";
    const int Width = 1920, Height = 1080;

    static string ScoutFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Scout"));

    // ---------- Scout 1: Edit Mode ----------

    [MenuItem(PhotographMenu)]
    static void Photograph()
    {
        try
        {
            CityPackChecks.RequireScene();
            var problems = new List<string>();
            List<WorldScout.Shot> shots = WorldScout.ReadShots(WorldScout.ShotsPath, problems);
            if (shots.Count == 0) throw new InvalidOperationException("Nothing to photograph: " + string.Join("; ", problems));
            string folder = Path.Combine(ScoutFolder, "edit-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(folder);
            var report = new StringBuilder();
            report.AppendLine("The scout, Edit Mode (the scene's own daylight; a camera of its own, no HUD, no night)");
            report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            foreach (string p in problems) report.AppendLine("  PROBLEM: " + p);
            Physics.SyncTransforms();
            int n = 0, taken = 0;
            foreach (WorldScout.Shot shot in shots)
            {
                n++;
                string file = $"{n:00}-{shot.name}";
                if (shot.kind == WorldScout.Kind.Roof)
                {
                    report.AppendLine($"  {file}: from the roof is the lab's (Scout 3); not taken here");
                    continue;
                }
                Vector3 from = shot.at;
                float fov = shot.fov;
                if (shot.kind == WorldScout.Kind.FirstPerson)
                {
                    float floor = WorldScout.FloorAt(shot.at);
                    from = new Vector3(shot.at.x, floor + WorldScout.EyeHeight, shot.at.z);
                    fov = WorldScout.WalkingFov;
                }
                if ((shot.look - from).sqrMagnitude < .0001f)
                {
                    report.AppendLine($"  {file}: PROBLEM: it looks at its own place");
                    continue;
                }
                Render(Path.Combine(folder, file + ".jpg"), from, shot.look, fov);
                taken++;
                report.AppendLine($"  {file}.jpg: from ({from.x:0.00}, {from.y:0.00}, {from.z:0.00}) at ({shot.look.x:0.00}, {shot.look.y:0.00}, {shot.look.z:0.00}), {fov:0}°");
            }
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            Debug.Log(Tag + $"{taken} photos, done: {folder}\n{report}");
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "Couldn't photograph (FAILED): " + e.Message);
        }
    }

    // A camera of its own, rendered once into a texture: nothing is added to the scene (hidden, never saved).
    static void Render(string path, Vector3 position, Vector3 target, float fov)
    {
        var host = new GameObject("Temporary scout camera") { hideFlags = HideFlags.HideAndDontSave };
        var cam = host.AddComponent<Camera>();
        cam.enabled = false;
        var rt = new RenderTexture(Width, Height, 24);
        var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            cam.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
            cam.fieldOfView = fov;
            cam.nearClipPlane = .05f;
            cam.farClipPlane = 400f;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToJPG(90));
        }
        finally
        {
            RenderTexture.active = previous;
            cam.targetTexture = null;
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(texture);
        }
    }

    // ---------- Scout 2: the prefabs ----------

    [MenuItem(MeasureMenu)]
    static void Measure()
    {
        try
        {
            var report = new StringBuilder();
            report.AppendLine("Prefabs measured (metres, from each prefab's own pivot; x = its right, y = up, z = its forward)");
            report.AppendLine("name | size x y z | box min x y z | box max x y z | triangles | renderers | materials | colliders | path");
            List<string> paths = ReadPrefabList(Path.Combine(ScoutFolder, "prefabs.txt"), report);
            int measured = 0;
            foreach (string path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) { report.AppendLine("PROBLEM: not a prefab: " + path); continue; }
                report.AppendLine(Describe(prefab, path));
                measured++;
            }
            string file = Path.Combine(ScoutFolder, "prefabs-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + ".txt");
            File.WriteAllText(file, report.ToString());
            Debug.Log(Tag + $"{measured} prefabs measured, done: {file}");
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "Couldn't measure (FAILED): " + e.Message);
        }
    }

    // A list of prefabs: an asset path, a bare name, or a folder ending in "/*" (with " | <regex>" after it, only the names that match).
    static List<string> ReadPrefabList(string list, StringBuilder report)
    {
        if (!File.Exists(list)) throw new InvalidOperationException("No list at " + list);
        var paths = new List<string>();
        foreach (string raw in File.ReadAllLines(list))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#' || line.Contains(" @ ")) continue;   // "@" lines are Scout 4's own (a prefab in another material)
            string filter = null;
            int bar = line.IndexOf(" | ", StringComparison.Ordinal);
            if (bar > 0)
            {
                filter = line.Substring(bar + 3).Trim();
                line = line.Substring(0, bar).Trim();
            }
            if (line.EndsWith("/*", StringComparison.Ordinal))
            {
                string folder = line.Substring(0, line.Length - 2);
                if (!AssetDatabase.IsValidFolder(folder)) { report.AppendLine("PROBLEM: no folder " + folder); continue; }
                // Prefabs, and models as they are imported (a kit made in Blender has no prefabs of its own).
                IEnumerable<string> found = AssetDatabase.FindAssets("t:Prefab", new[] { folder })
                    .Concat(AssetDatabase.FindAssets("t:Model", new[] { folder })).Select(AssetDatabase.GUIDToAssetPath).Distinct();
                if (!string.IsNullOrEmpty(filter))
                {
                    var wanted = new System.Text.RegularExpressions.Regex(filter, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    found = found.Where(p => wanted.IsMatch(Path.GetFileNameWithoutExtension(p)));
                }
                paths.AddRange(found.OrderBy(p => p, StringComparer.Ordinal));
            }
            else if (line.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) paths.Add(line);
            else
            {
                string name = line;
                string[] found = AssetDatabase.FindAssets(name + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => Path.GetFileNameWithoutExtension(p) == name).ToArray();
                if (found.Length == 0) report.AppendLine("PROBLEM: no prefab named " + name);
                paths.AddRange(found);
            }
        }
        return paths.Distinct().ToList();
    }

    // The prefab's box in its root's own space: every mesh's corners carried through its place under the root.
    static string Describe(GameObject prefab, string path)
    {
        Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;
        bool any = false;
        var box = new Bounds();
        long triangles = 0;
        int renderers = 0;
        var materials = new SortedSet<string>(StringComparer.Ordinal);
        foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
        {
            Mesh mesh = null;
            Bounds local = default;
            if (r is SkinnedMeshRenderer skin) { mesh = skin.sharedMesh; local = skin.localBounds; }
            else if (r is MeshRenderer)
            {
                MeshFilter filter = r.GetComponent<MeshFilter>();
                mesh = filter != null ? filter.sharedMesh : null;
                if (mesh != null) local = mesh.bounds;
            }
            if (mesh == null) continue;
            renderers++;
            for (int s = 0; s < mesh.subMeshCount; s++) triangles += mesh.GetIndexCount(s) / 3;
            foreach (Material m in r.sharedMaterials) if (m != null) materials.Add(m.name);
            Matrix4x4 m4 = toRoot * r.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = m4.MultiplyPoint3x4(corner);
                if (!any) { box = new Bounds(p, Vector3.zero); any = true; }
                else box.Encapsulate(p);
            }
        }
        int colliders = prefab.GetComponentsInChildren<Collider>(true).Length;
        string name = Path.GetFileNameWithoutExtension(path);
        if (!any) return $"{name} | no mesh | | | 0 | 0 | | {colliders} | {path}";
        return $"{name} | {V(box.size)} | {V(box.min)} | {V(box.max)} | {triangles} | {renderers} | {string.Join(", ", materials)} | {colliders} | {path}";
    }

    static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "{0:0.00} {1:0.00} {2:0.00}", v.x, v.y, v.z);

    // ---------- Scout 4: the prefabs' pictures ----------

    const int Tile = 384;
    static readonly Vector3 Stage = new Vector3(0f, 300f, 0f);

    [MenuItem(CatalogueMenu)]
    static void Catalogue()
    {
        try
        {
            CityPackChecks.RequireScene();
            var report = new StringBuilder();
            report.AppendLine("Prefabs pictured (left: from its front right; right: from its back left). name | size x y z | path");
            List<string> paths = ReadPrefabList(Path.Combine(ScoutFolder, "catalogue.txt"), report);
            string folder = Path.Combine(ScoutFolder, "catalogue-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(folder);
            int pictured = 0;
            foreach (string path in paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) { report.AppendLine("PROBLEM: not a prefab: " + path); continue; }
                string name = Path.GetFileNameWithoutExtension(path);
                if (Picture(prefab, null, Path.Combine(folder, name + ".jpg"), out Vector3 size))
                {
                    pictured++;
                    report.AppendLine($"{name} | {V(size)} | {path}");
                }
                else report.AppendLine($"{name} | no mesh | {path}");
            }
            // The same pieces in another material: "<prefab name> @ <material path>".
            foreach (string raw in File.ReadAllLines(Path.Combine(ScoutFolder, "catalogue.txt")))
            {
                int at = raw.IndexOf(" @ ", StringComparison.Ordinal);
                if (at <= 0 || raw.TrimStart().StartsWith("#", StringComparison.Ordinal)) continue;
                string prefabName = raw.Substring(0, at).Trim(), materialPath = raw.Substring(at + 3).Trim();
                string found = AssetDatabase.FindAssets(prefabName + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == prefabName);
                var worn = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                var prefab = found != null ? AssetDatabase.LoadAssetAtPath<GameObject>(found) : null;
                if (prefab == null || worn == null) { report.AppendLine("PROBLEM: not found: " + raw.Trim()); continue; }
                string name = prefabName + "@" + Path.GetFileNameWithoutExtension(materialPath);
                if (Picture(prefab, worn, Path.Combine(folder, name + ".jpg"), out Vector3 size))
                {
                    pictured++;
                    report.AppendLine($"{name} | {V(size)} | {found}");
                }
            }
            File.WriteAllText(Path.Combine(folder, "index.txt"), report.ToString());
            Debug.Log(Tag + $"{pictured} prefabs pictured, done: {folder}");
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "Couldn't picture the prefabs (FAILED): " + e.Message);
        }
    }

    // One copy of the prefab, far above the city and hidden, seen from two sides into one picture; then it is gone.
    static bool Picture(GameObject prefab, Material worn, string file, out Vector3 size)
    {
        size = Vector3.zero;
        GameObject copy = null, host = null;
        RenderTexture rt = null;
        Texture2D sheet = null;
        RenderTexture previous = RenderTexture.active;
        try
        {
            copy = Object.Instantiate(prefab, Stage, Quaternion.identity);
            copy.hideFlags = HideFlags.HideAndDontSave;
            foreach (Transform t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
            bool any = false;
            var box = new Bounds();
            foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(false))
            {
                if (r is ParticleSystemRenderer) continue;
                if (worn != null)
                {
                    var all = new Material[r.sharedMaterials.Length];
                    for (int m = 0; m < all.Length; m++) all[m] = worn;
                    r.sharedMaterials = all;
                }
                if (!any) { box = r.bounds; any = true; }
                else box.Encapsulate(r.bounds);
            }
            if (!any) return false;
            size = box.size;
            host = new GameObject("Temporary catalogue camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = host.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.30f, .33f, .38f);
            cam.fieldOfView = 34f;
            float radius = Mathf.Max(.05f, box.extents.magnitude);
            float distance = radius / Mathf.Sin(cam.fieldOfView * .5f * Mathf.Deg2Rad) * 1.05f;
            cam.nearClipPlane = Mathf.Max(.01f, distance - radius * 1.5f);
            cam.farClipPlane = distance + radius * 3f;
            rt = new RenderTexture(Tile, Tile, 24);
            sheet = new Texture2D(Tile * 2, Tile, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            for (int view = 0; view < 2; view++)
            {
                // The front is the prefab's +z side for most of these pieces; the second view is the opposite corner.
                Quaternion turn = Quaternion.Euler(18f, view == 0 ? 215f : 35f, 0f);
                cam.transform.SetPositionAndRotation(box.center - turn * Vector3.forward * distance, turn);
                cam.Render();
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, Tile, Tile), view * Tile, 0);
            }
            sheet.Apply();
            File.WriteAllBytes(file, sheet.EncodeToJPG(88));
            return true;
        }
        finally
        {
            RenderTexture.active = previous;
            if (host != null) Object.DestroyImmediate(host);
            if (rt != null) Object.DestroyImmediate(rt);
            if (sheet != null) Object.DestroyImmediate(sheet);
            if (copy != null) Object.DestroyImmediate(copy);
        }
    }

    // ---------- Scout 3: the night, in the game ----------

    [MenuItem(NightMenu)]
    static void Night()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try
        {
            CityPackChecks.RequireScene();
            if (Object.FindAnyObjectByType<NightZeroSet>(FindObjectsInactive.Include) == null)
                throw new InvalidOperationException("There are no bins in the scene yet (Fixit Fidget > Night > Bins 1).");
            if (Object.FindAnyObjectByType<NightWalk>(FindObjectsInactive.Include) == null)
                throw new InvalidOperationException("There is no night walk in the scene yet (Fixit Fidget > Night > Night walk 1).");
            var problems = new List<string>();
            if (WorldScout.ReadShots(WorldScout.ShotsPath, problems).Count == 0)
                throw new InvalidOperationException("Nothing to photograph: " + string.Join("; ", problems));
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "Couldn't start the night scout (FAILED): " + e.Message);
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        SaveCheckpointStorage.Write(path, NightOneSteps.DayOneRecap());
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(WorldScout.PendingKey, 1);
        PlayerPrefs.DeleteKey(NightLookSweep.PendingKey);
        PlayerPrefs.DeleteKey(NightZeroCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightOneCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightTwoCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightThreeCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightPointerCheck.PendingKey);
        PlayerPrefs.Save();
        Debug.Log(Tag + "The night scout: from Day 1's recap into Night 0, Ace moved from spot to spot and each photographed. Keep the Game view in " +
                  $"front at 1920 x 1080 and leave the mouse and keyboard alone. Test save {path}; your playtest save is not used.");
        GraceHomeLab.UseTheNewHouseNextPlay();   // her house as it ships
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(PhotographMenu, true)]
    [MenuItem(CatalogueMenu, true)]
    [MenuItem(NightMenu, true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A request that never became a Play session must not make the next lab session a scout.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && PlayerPrefs.HasKey(WorldScout.PendingKey))
        {
            PlayerPrefs.DeleteKey(WorldScout.PendingKey);
            PlayerPrefs.Save();
        }
    }
}
#endif
