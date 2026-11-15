#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE SHUT SHOP (14 Nov 2026): STORYBOARD 1, STEP 2
//
// Storyboard 1 (approved 14 Nov: "i love it all, lets continue"), frame 1: across the street from the cart stands the
// shop Ace wants, shut: "Papered glass, FOR LEASE on the door, and an older name painted out on the sign." Frame 9: "Dusk.
// The paper comes off the glass and his name goes up." The spine's first cut drew this with flat sheets and boxes
// (CartChapter.BuildTheShutShop, "GREYBOX, said plainly"). Step 2 is the modelled set, built to the real building:
//
//   Fixit Fidget > Cart > Shop 0 - Measure the shop's outside (read-only)
//       Logs/ShutShop/survey-<time>/: elevations to scale (120 px a metre, magenta where nothing is drawn, so glass shows
//       as tinted magenta), top views, photographs, and report.txt (every renderer on the building's outside faces, the
//       lights, what the daylight glows, what the overhead view hides). The kit is built to its numbers.
//   Fixit Fidget > Cart > Shop 1 - Import the shut shop kit (materials, textures, models)
//       Tools/Blender/shut_shop.py's two models and their manifest (Assets/Art/Models/ShutShop), its two painted
//       textures (Assets/Art/Textures/ShutShop); the cart kit's own importer, so a material is made as any kit's is.
//   Fixit Fidget > Cart > Shop 2 - Make the shut shop's set (the prefab the game stands on the shop)
//       Assets/Data/Resources/Chapter 0/Shut shop.prefab: the model at the world's origin, the scraped board where the
//       scene's own CK_Fascia stands, the doorway's wall, and ShutShop wired to its pieces. Made again whenever the kit is.
//   Fixit Fidget > Cart > Shop 3 - Photograph the shut shop from the cart (read-only)
//       Logs/ShutShop/photos-<time>/: the cart on its pitch and the set on the shop, in the game's own light for the
//       hour (HourPreview): the morning, dawn, and dusk with the paper off, his name up and the lamps on. The café's own
//       storefront is not drawn while the photographs are taken (never switched off); everything is put back after.
//
// No gameplay yet: CartChapter still builds the first cut's greybox until the morning is rebuilt on these models (step 3).
// ---------------------------------------------------------------------------
internal static class ShutShopSteps
{
    const string Tag = "[Shut shop] ";
    const string Menu = "Fixit Fidget/Cart/";
    const string CafeRoot = "ACE'S CAFE - layout study 02";
    const int PixelsPerMetre = 120;
    const string Models = "Assets/Art/Models/ShutShop";
    const string Textures = "Assets/Art/Textures/ShutShop";
    const string MaterialFolder = "Assets/Art/Materials/ShutShop";
    const string Manifest = Models + "/shut_shop.json";
    const string SetFolder = "Assets/Data/Resources/Chapter 0";
    internal const string SetPath = SetFolder + "/Shut shop.prefab";
    // Across the street, the car park's board says whose customers park there: not yet (the cart's scene puts it away too).
    const string ParkingSign = "19 - Cafe parking and arrivals/Car park dressing/Ace's Caf\u00E9 customer parking sign";

    // The shop's dressing that CartChapter puts away while the shop isn't Ace's (its own list, said again here to be checked).
    static readonly string[] Dressing =
    {
        "08 - front patio bistro nook",
        "16 - POLYGON cafe details/Patio",
        "30 - cafe redesign/Art fixes/Patio (art fixes a07, a59, a61)",
        "18 - cafe furnishing/D - Entrance and waiting nook/Patio A-frame",
        "30 - cafe redesign/Street 1 - the storefront's words",
        "12 - authored cafe interior/Layered windows, open doors and woven textiles/Entrance with rounded brass pulls",
        "12 - authored cafe interior/Open door collision",
        "09 - neighborhood surrounds V3/V3 - neighborhood walking routes/Front promenade neighbor",
        "19 - Cafe parking and arrivals/Car park dressing/Ace's Café customer parking sign",
    };

    // ------------------------------------------------------------------ Shop 0: the survey

    [MenuItem(Menu + "Shop 0 - Measure the shop's outside (read-only)")]
    static void Survey()
    {
        try
        {
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "ShutShop",
                "survey-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(folder);
            var said = new StringBuilder();
            said.AppendLine("The shop's outside, measured " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " (nothing was changed)");
            said.AppendLine();

            // ---- elevations to scale: each camera stands outside and looks square at one face
            // front (from the south): image x = world x, left is west
            Elevation(Path.Combine(folder, "elev-front-all.png"), new Vector3(0f, 2.2f, -30f), Vector3.forward, 19.2f, 4.8f, 26.8f, 30.9f);
            Elevation(Path.Combine(folder, "elev-front-plane.png"), new Vector3(0f, 2.2f, -30f), Vector3.forward, 19.2f, 4.8f, 29.58f, 30.3f);
            // west (from the west): image left is north (z 19.2), right is south (z -1.2)
            Elevation(Path.Combine(folder, "elev-west-all.png"), new Vector3(-40f, 2.2f, 9f), Vector3.right, 20.4f, 4.8f, 28f, 32.9f);
            Elevation(Path.Combine(folder, "elev-west-plane.png"), new Vector3(-40f, 2.2f, 9f), Vector3.right, 20.4f, 4.8f, 32.1f, 32.9f);
            // east (from the east): image left is south (z -1.2), right is north (z 19.2)
            Elevation(Path.Combine(folder, "elev-east-all.png"), new Vector3(40f, 2.2f, 9f), Vector3.left, 20.4f, 4.8f, 28f, 32.9f);
            Elevation(Path.Combine(folder, "elev-east-plane.png"), new Vector3(40f, 2.2f, 9f), Vector3.left, 20.4f, 4.8f, 32.1f, 32.9f);
            // back (from the north): image left is east, right is west
            Elevation(Path.Combine(folder, "elev-back-all.png"), new Vector3(0f, 2.2f, 50f), Vector3.back, 19.2f, 4.8f, 28f, 32.3f);
            // top: north is up; all of it, and only what stands at or above 3.0 m
            Elevation(Path.Combine(folder, "top-all.png"), new Vector3(0f, 200f, 8f), Vector3.down, 20f, 26f, 1f, 201f, 60);
            Elevation(Path.Combine(folder, "top-above-3m.png"), new Vector3(0f, 200f, 8f), Vector3.down, 20f, 26f, 1f, 197f, 60);
            Elevation(Path.Combine(folder, "top-above-3m20.png"), new Vector3(0f, 200f, 8f), Vector3.down, 20f, 26f, 1f, 196.8f, 60);
            said.AppendLine("Elevations at " + PixelsPerMetre + " px a metre, magenta where nothing is drawn:");
            said.AppendLine("  elev-front-*.png   x -9.6 (left) to 9.6, y -0.2 (bottom) to 4.6; -all draws z -3.2 to 0.9, -plane z -0.42 to 0.30");
            said.AppendLine("  elev-west-*.png    z 19.2 (left) to -1.2, y -0.2 to 4.6; -all draws x -12 to -7.1, -plane x -7.9 to -7.1");
            said.AppendLine("  elev-east-*.png    z -1.2 (left) to 19.2, y -0.2 to 4.6; -all draws x 12 to 7.1, -plane x 7.9 to 7.1");
            said.AppendLine("  elev-back-all.png  x 9.6 (left) to -9.6, y -0.2 to 4.6; draws z 22 to 17.7");
            said.AppendLine("  top-*.png          60 px a metre, x -10 (left) to 10, z 21 (top) to -5; -above-3m draws only y >= 3.0, -above-3m20 only y >= 3.2");
            said.AppendLine();

            // ---- photographs, as a person and as the roof view would see it
            Vector3 pitch = CartKitSteps.Pitch;
            Shoot(folder, "photo-1-from-the-pitch", pitch + new Vector3(.2f, 1.62f, -1f), new Vector3(0f, 1.7f, 0f), 58f);
            Shoot(folder, "photo-2-from-the-pitch-zoomed", pitch + new Vector3(.2f, 1.62f, -1f), new Vector3(0f, 1.7f, 0f), 24f);
            Shoot(folder, "photo-3-front-from-7m", new Vector3(0f, 1.62f, -7f), new Vector3(0f, 1.75f, 0f), 60f);
            Shoot(folder, "photo-4-the-door-from-3m", new Vector3(0f, 1.62f, -3.4f), new Vector3(0f, 1.6f, 0f), 60f);
            Shoot(folder, "photo-5-west-half-from-5m", new Vector3(-4.3f, 1.62f, -5.2f), new Vector3(-4.3f, 1.7f, 0f), 60f);
            Shoot(folder, "photo-6-east-half-from-5m", new Vector3(4.3f, 1.62f, -5.2f), new Vector3(4.3f, 1.7f, 0f), 60f);
            Shoot(folder, "photo-7-south-west-corner", new Vector3(-13f, 1.7f, -6.5f), new Vector3(-6.5f, 1.8f, 3f), 55f);
            Shoot(folder, "photo-8-south-east-corner", new Vector3(13f, 1.7f, -6.5f), new Vector3(6.5f, 1.8f, 3f), 55f);
            Shoot(folder, "photo-9-west-side-from-the-street", new Vector3(-15f, 1.7f, 7f), new Vector3(-7.5f, 1.8f, 7f), 60f);
            Shoot(folder, "photo-10-east-side", new Vector3(13f, 1.7f, 8f), new Vector3(7.5f, 1.8f, 8f), 65f);
            Shoot(folder, "photo-11-roof-view-from-the-pitch", pitch + new Vector3(.5f, 9.5f, -9f), new Vector3(0f, 1.2f, 1f), 34f);
            Shoot(folder, "photo-12-high-from-the-south", new Vector3(0f, 16f, -17f), new Vector3(0f, 1.5f, 7f), 42f);
            Shoot(folder, "photo-13-a-pane-close", new Vector3(2.0f, 1.62f, -1.6f), new Vector3(2.0f, 1.7f, 0f), 60f);
            Shoot(folder, "photo-14-fascia-close", new Vector3(0f, 1.9f, -2.6f), new Vector3(0f, 2.85f, -.26f), 40f);

            GameObject root = GameObject.Find(CafeRoot);
            Transform cafe = root != null ? root.transform : null;
            if (cafe == null) said.AppendLine("NO café root \"" + CafeRoot + "\" in this scene.");

            // ---- the dressing CartChapter puts away
            said.AppendLine("What the cart chapter puts away (CartChapter.Dressing):");
            foreach (string path in Dressing)
            {
                Transform thing = cafe != null ? cafe.Find(path) : null;
                if (thing == null) { said.AppendLine("  MISSING  " + path); continue; }
                Renderer[] drawn = thing.GetComponentsInChildren<Renderer>(false);
                said.AppendLine("  " + (thing.gameObject.activeInHierarchy ? "on " : "off") + "  " + path + "  | " + drawn.Length + " renderers | " + Span(Enclose(drawn)));
                if (path.Contains("storefront") || path.Contains("Entrance") || path.Contains("Open door"))
                    foreach (Transform child in thing)
                        said.AppendLine("         - " + child.name + (child.gameObject.activeSelf ? "" : " (off)") + "  | " + Span(Enclose(child.GetComponentsInChildren<Renderer>(false))));
            }
            said.AppendLine();

            // ---- every renderer on the outside faces
            var zones = new (string name, Bounds box)[]
            {
                ("front", MinMax(new Vector3(-10f, -.2f, -3.2f), new Vector3(10f, 4.6f, .6f))),
                ("west", MinMax(new Vector3(-9f, -.2f, -.5f), new Vector3(-7.2f, 4.6f, 18.6f))),
                ("east", MinMax(new Vector3(7.2f, -.2f, -.5f), new Vector3(9f, 4.6f, 18.6f))),
                ("back", MinMax(new Vector3(-10f, -.2f, 17.7f), new Vector3(10f, 4.6f, 19.6f))),
                ("above", MinMax(new Vector3(-8f, 3.0f, -.6f), new Vector3(8f, 9f, 18.6f))),
            };
            var lines = new List<string>();
            int seen = 0;
            foreach (Renderer r in CafeSecondPassSteps.InScene<Renderer>())
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                Bounds b = r.bounds;
                string where = string.Join("+", zones.Where(z => z.box.Intersects(b)).Select(z => z.name));
                if (where.Length == 0) continue;
                seen++;
                Mesh mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh : r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null;
                string mats = string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "(none)"));
                lines.Add(where.PadRight(16) + " | " + Span(b) + " | " + FullPath(r.transform, cafe) + " | " +
                          (mesh != null ? mesh.name + " " + Triangles(mesh) + " tris" : "no mesh") + " | " + mats +
                          (r.forceRenderingOff ? " | FORCED OFF" : "") + (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off ? " | no shadow" : ""));
            }
            lines.Sort(StringComparer.Ordinal);
            said.AppendLine("Renderers on the outside faces (" + seen + "): zone | bounds | path | mesh | materials");
            foreach (string line in lines) said.AppendLine("  " + line);
            said.AppendLine();

            // ---- lights
            said.AppendLine("Lights (active): where | type | intensity, range | colour | shadows | path");
            foreach (Light light in CafeSecondPassSteps.InScene<Light>().Where(l => l != null && l.isActiveAndEnabled).OrderBy(l => l.transform.position.z))
            {
                Vector3 p = light.transform.position;
                bool inside = CafeDaylight.CafeInside.Contains(new Vector2(p.x, p.z));
                if (!inside && (Mathf.Abs(p.x) > 14f || p.z < -16f || p.z > 24f) && light.type != LightType.Directional) continue;
                said.AppendLine("  " + (inside ? "inside " : "outside") + " (" + F(p.x) + ", " + F(p.y) + ", " + F(p.z) + ") | " + light.type + " | " + F(light.intensity) + ", " + F(light.range) +
                                " | #" + ColorUtility.ToHtmlStringRGB(light.color) + " | " + light.shadows + " | " + FullPath(light.transform, cafe));
            }
            said.AppendLine();

            // ---- what the daylight glows and what the overhead view hides
            CafeDaylight daylight = CafeSecondPassSteps.InScene<CafeDaylight>().FirstOrDefault();
            if (daylight == null) said.AppendLine("No CafeDaylight in the scene.");
            else
            {
                said.AppendLine("CafeDaylight: " + daylight.warmLights.Length + " warm lights, " + daylight.emissiveRenderers.Length + " glowing renderers, " +
                                daylight.emissiveMaterials.Length + " glowing materials (" + string.Join(", ", daylight.emissiveMaterials.Where(m => m != null).Select(m => m.name)) + ")");
                foreach (Light light in daylight.warmLights.Where(l => l != null))
                    said.AppendLine("  warm light  " + FullPath(light.transform, cafe) + " at (" + F(light.transform.position.x) + ", " + F(light.transform.position.y) + ", " + F(light.transform.position.z) + "), " + F(light.intensity));
                foreach (Renderer r in daylight.emissiveRenderers.Where(x => x != null))
                    said.AppendLine("  glows       " + FullPath(r.transform, cafe) + " | " + Span(r.bounds));
                for (float hour = 6f; hour <= 21f; hour += 1f)
                {
                    CafeDaylight.LightingSample s = CafeDaylight.EvaluateAtHour(hour);
                    said.AppendLine("  at " + F(hour) + " h: sun " + F(s.altitude) + " deg up, strength " + F(s.sunStrength) + ", #" + ColorUtility.ToHtmlStringRGB(s.sunColor) +
                                    "; dusk " + F(s.dusk) + ", night " + F(s.night) + ", golden " + F(s.goldenHour) + "; ambient sky #" + ColorUtility.ToHtmlStringRGB(s.ambientSky) +
                                    " equator #" + ColorUtility.ToHtmlStringRGB(s.ambientEquator));
                }
            }
            CafeViewMode view = CafeSecondPassSteps.InScene<CafeViewMode>().FirstOrDefault();
            if (view != null)
            {
                said.AppendLine("CafeViewMode: " + view.cutawayWalls.Length + " cut-away walls, " + view.overheadFixtures.Length + " overhead fixtures (hidden in the roof view)");
                foreach (Renderer r in view.cutawayWalls.Where(x => x != null)) said.AppendLine("  cut-away  " + FullPath(r.transform, cafe) + " | " + Span(r.bounds) + (r.enabled ? "" : " | not drawn"));
                foreach (Renderer r in view.overheadFixtures.Where(x => x != null)) said.AppendLine("  overhead  " + FullPath(r.transform, cafe) + " | " + Span(r.bounds) + (r.enabled ? "" : " | not drawn"));
            }

            File.WriteAllText(Path.Combine(folder, "report.txt"), said.ToString());
            Debug.Log(Tag + "Survey done: " + folder + " (" + seen + " renderers on the outside faces; nothing was changed).");
        }
        catch (Exception e) { Debug.LogError(Tag + "Survey FAILED: " + e); }
    }

    // ------------------------------------------------------------------ Shop 1: the import

    [MenuItem(Menu + "Shop 1 - Import the shut shop kit (materials, textures, models)")]
    static void Import()
    {
        try { Debug.Log(Tag + "Import done: " + CartKitSteps.ImportKit(Manifest, Models, Textures, MaterialFolder)); }
        catch (Exception e) { Debug.LogError(Tag + "Import FAILED: " + e); }
    }

    // ------------------------------------------------------------------ Shop 2: the set

    [MenuItem(Menu + "Shop 2 - Make the shut shop's set (the prefab the game stands on the shop)")]
    static void MakeSet()
    {
        try { Debug.Log(Tag + "Set done: " + BuildSet()); }
        catch (Exception e) { Debug.LogError(Tag + "Set FAILED: " + e); }
    }

    // The order the paper comes off in: the door's two, the front from the door outwards, the west side from the corner
    // back, the east side from the corner back.
    static List<string> PaperOrder()
    {
        var order = new List<string> { "Paper_D1", "Paper_D2", "Paper_F4", "Paper_F5", "Paper_F3", "Paper_F6", "Paper_F2", "Paper_F7", "Paper_F1", "Paper_F8" };
        for (int i = 6; i >= 1; i--) order.Add("Paper_W" + i);
        for (int i = 1; i <= 8; i++) order.Add("Paper_E" + i);
        return order;
    }

    internal static string BuildSet()
    {
        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/SS_ShutShop.fbx");
        GameObject ghostAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/SS_FasciaGhost.fbx");
        if (modelAsset == null || ghostAsset == null) throw new FileNotFoundException("The kit's models are not in the project yet: Shop 1 first (" + Models + ").");
        CartKitSteps.EnsureFolder(SetFolder);
        var missing = new List<string>();
        var root = new GameObject("Shut shop");
        try
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one;
            model.transform.SetPositionAndRotation(Vector3.zero, modelAsset.transform.rotation);

            // The scraped board stands exactly where the café's own fascia does: read from the scene when it is open, else
            // Street 1's own report (10 Oct: origin (0, 2.625, -0.257), turned to the street, 0.761).
            Vector3 at = new Vector3(0f, 2.625f, -.257f);
            Quaternion turn = Quaternion.Euler(0f, 180f, 0f) * ghostAsset.transform.rotation;
            float scale = .761f;
            string from = "Street 1's report";
            GameObject cafeRoot = GameObject.Find(CafeRoot);
            Transform words = cafeRoot != null ? cafeRoot.transform.Find(ShutShop.Words) : null;
            Transform fascia = words != null ? words.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("CK_Fascia", StringComparison.Ordinal)) : null;
            if (fascia != null)
            {
                at = fascia.position;
                turn = fascia.rotation;
                scale = fascia.lossyScale.x;
                from = "the scene's own " + fascia.name;
            }
            var ghost = (GameObject)PrefabUtility.InstantiatePrefab(ghostAsset);
            ghost.transform.SetParent(root.transform, false);
            ghost.transform.SetPositionAndRotation(at, turn);
            ghost.transform.localScale = Vector3.one * scale;

            // Nobody goes in: a wall across the doorway for Ace, a hole in the walkable floor for everyone else.
            var door = new GameObject("Doorway (nobody walks in)");
            door.transform.SetParent(root.transform, false);
            door.transform.position = new Vector3(0f, 1.3f, -.14f);
            BoxCollider wall = door.AddComponent<BoxCollider>();
            wall.size = new Vector3(2.3f, 2.6f, .2f);
            NavMeshObstacle hole = door.AddComponent<NavMeshObstacle>();
            hole.shape = NavMeshObstacleShape.Box;
            hole.size = new Vector3(2.3f, 2.6f, .9f);
            hole.carving = true;

            GameObject Named(string name)
            {
                Transform t = model.transform.Find(name);
                if (t == null) missing.Add(name);
                return t != null ? t.gameObject : null;
            }
            var panes = new List<Transform>();
            foreach (string name in PaperOrder())
            {
                GameObject pane = Named(name);
                if (pane != null) panes.Add(pane.transform);
            }
            foreach (Transform child in model.transform)          // a pane the order doesn't name still comes off, last
                if (child.name.StartsWith("Paper_", StringComparison.Ordinal) && !panes.Contains(child)) panes.Add(child);
            // Paper behind glass and a board behind glass throw no shadow worth its cost.
            GameObject board = Named("LeaseBoard");
            foreach (Transform pane in panes)
                foreach (Renderer r in pane.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            if (board != null) foreach (Renderer r in board.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            var day = new List<GameObject>();
            var lit = new List<GameObject>();
            for (int i = 1; i <= 3; i++)
            {
                GameObject d = Named("Skylight_Day_" + i), l = Named("Skylight_Lit_" + i);
                if (d != null) day.Add(d);
                if (l != null)
                {
                    lit.Add(l);
                    foreach (Renderer r in l.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            ShutShop shop = root.AddComponent<ShutShop>();
            shop.Wire(model.transform, ghost, board, Named("Chain"), Named("Doorstep"), panes.ToArray(), day.ToArray(), lit.ToArray(), wall);
            shop.Shut();                                             // it is saved shut
            foreach (string leaf in new[] { "Leaf_W", "Leaf_E", "Roof" }) Named(leaf);

            PrefabUtility.SaveAsPrefabAsset(root, SetPath, out bool saved);
            if (!saved) throw new InvalidOperationException("The prefab could not be saved at " + SetPath);
            int renderers = root.GetComponentsInChildren<Renderer>(true).Length;
            return $"{SetPath}: {panes.Count} panes of paper, {day.Count} skylights, {renderers} renderers; the scraped board at ({F(at.x)}, {F(at.y)}, {F(at.z)}) " +
                   $"x {F(scale)} from {from}" + (missing.Count == 0 ? "; every piece found." : "; NOT FOUND in the model: " + string.Join(", ", missing) + ".");
        }
        finally { Object.DestroyImmediate(root); }
    }

    // ------------------------------------------------------------------ Shop 3: the look, from the cart

    // The cart and the shop in one roof view: from over the car park (further south stand houses: a camera there is inside one).
    static readonly Vector3 RoofEye = new Vector3(-.8f, 17f, -20.5f), RoofLook = new Vector3(-.8f, 0f, -2.3f);
    const float RoofFov = 48f;
    // Storyboard 1's frames 1 and 9 for this pitch: from the car park behind the cart's coffee end, the zebra and the door beyond it.
    static readonly Vector3 OverTheCart = new Vector3(1.6f, 1.9f, -16.4f), OverTheCartLook = new Vector3(-.9f, 1.5f, -3f);
    const float OverTheCartFov = 52f;

    [MenuItem(Menu + "Shop 3 - Photograph the shut shop from the cart (read-only)")]
    static void Photograph()
    {
        string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "ShutShop",
            "photos-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture));
        Directory.CreateDirectory(folder);
        GameObject cart = null, set = null;
        var away = new List<Renderer>();
        var said = new List<string>();
        string before = Fingerprint();
        bool done = false;
        try
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SetPath);
            if (prefab == null) throw new FileNotFoundException("The set is not made yet: Shop 2 first (" + SetPath + ").");
            GameObject cafeRoot = GameObject.Find(CafeRoot);
            if (cafeRoot == null) throw new InvalidOperationException("This scene isn't the café's (no \"" + CafeRoot + "\").");
            Transform cafe = cafeRoot.transform;

            cart = CartKitSteps.Stand(out string cartNotes);
            set = Object.Instantiate(prefab);
            set.name = prefab.name + " (temporary)";
            set.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (Transform t in set.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
            ShutShop shop = set.GetComponent<ShutShop>();
            if (shop == null) throw new InvalidOperationException("The set has no ShutShop on it: make it again (Shop 2).");
            shop.Shut();

            // The café's own storefront is not drawn while the photographs are taken. Nothing is switched off.
            List<Renderer> wordsRenderers = new List<Renderer>();
            foreach (string path in ShutShop.Storefront.Concat(new[] { ParkingSign }))
            {
                Transform thing = cafe.Find(path);
                if (thing == null) { said.Add("not found: " + path); continue; }
                foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(false))
                {
                    if (r == null || !r.enabled || r.forceRenderingOff) continue;
                    r.forceRenderingOff = true;
                    away.Add(r);
                    if (path == ShutShop.Words) wordsRenderers.Add(r);
                }
            }
            said.Add(away.Count + " of the café's own renderers not drawn");

            Vector3 p = cart.transform.position;
            Vector3 eye = p + new Vector3(.2f, 1.62f, -1f);
            using (var hour = new HourPreview(9.5f, 0f))
            {
                said.Add("morning: " + hour.Said);
                Shoot(folder, "00-the-morning-over-the-cart", OverTheCart, OverTheCartLook, OverTheCartFov);
                Shoot(folder, "01-first-person-at-the-cart", eye, p + new Vector3(1.1f, 1.0f, 5.5f), 58f);
                Shoot(folder, "02-the-shop-from-the-cart", eye, new Vector3(0f, 1.7f, 0f), 30f);
                Shoot(folder, "03-roof-view-at-the-cart", p + new Vector3(.9f, 8.6f, -10f), p + new Vector3(.9f, .6f, 3.1f), 31f);
                Shoot(folder, "04-roof-view-cart-and-shop", RoofEye, RoofLook, RoofFov);
                Shoot(folder, "05-the-door", new Vector3(.3f, 1.62f, -3.6f), new Vector3(0f, 1.55f, 0f), 52f);
                Shoot(folder, "06-the-board-over-the-door", new Vector3(.2f, 1.9f, -2.7f), new Vector3(0f, 2.85f, -.26f), 36f);
                Shoot(folder, "07-west-half", new Vector3(-4.3f, 1.62f, -5.6f), new Vector3(-4.3f, 1.75f, 0f), 58f);
                Shoot(folder, "08-south-west-corner", new Vector3(-13f, 1.7f, -6.5f), new Vector3(-6.5f, 1.8f, 3f), 55f);
                Shoot(folder, "09-the-roof", new Vector3(-9f, 16f, -9f), new Vector3(.5f, 3.2f, 9f), 40f);
                Shoot(folder, "10-a-pane-close", new Vector3(-3.6f, 1.62f, -2.2f), new Vector3(-3.6f, 1.9f, 0f), 58f);
                Shoot(folder, "11-the-doorstep", new Vector3(.9f, 1.3f, -1.9f), new Vector3(.45f, .25f, -.3f), 40f);
                Shoot(folder, "12-the-chain", new Vector3(.22f, 1.32f, -.95f), new Vector3(0f, 1.16f, -.2f), 30f);
                Shoot(folder, "13-east-side", new Vector3(13f, 1.7f, 8f), new Vector3(7.5f, 1.8f, 8f), 65f);
                Shoot(folder, "14-west-side", new Vector3(-15f, 1.7f, 7f), new Vector3(-7.5f, 1.8f, 7f), 60f);
            }
            using (var hour = new HourPreview(7.15f, 0f))
            {
                said.Add("dawn: " + hour.Said);
                Shoot(folder, "15-dawn-first-person", eye, p + new Vector3(1.1f, 1.0f, 5.5f), 58f);
                Shoot(folder, "16-dawn-roof-view", RoofEye, RoofLook, RoofFov);
            }

            // Frame 9: the paper off, his name up, the lamps on.
            shop.Open(true);
            int back = 0;
            Transform words = cafe.Find(ShutShop.Words);
            foreach (Renderer r in wordsRenderers)
            {
                Transform child = r.transform;
                while (child != null && child.parent != words) child = child.parent;
                if (child != null && ShutShop.NotYet(child.name)) continue;
                r.forceRenderingOff = false;
                back++;
            }
            said.Add(back + " of the words' renderers drawn again for dusk");
            using (var hour = new HourPreview(18.6f, 1f))
            {
                said.Add("dusk: " + hour.Said);
                Shoot(folder, "17-dusk-first-person", eye, p + new Vector3(1.1f, 1.0f, 5.5f), 58f);
                Shoot(folder, "18-dusk-the-shop-from-the-cart", eye, new Vector3(0f, 1.7f, 0f), 30f);
                Shoot(folder, "19-dusk-roof-view", RoofEye, RoofLook, RoofFov);
                Shoot(folder, "20-dusk-the-door", new Vector3(.3f, 1.62f, -3.6f), new Vector3(0f, 1.55f, 0f), 52f);
                Shoot(folder, "21-dusk-south-west-corner", new Vector3(-13f, 1.7f, -6.5f), new Vector3(-6.5f, 1.8f, 3f), 55f);
                Shoot(folder, "22-dusk-over-the-cart", OverTheCart, OverTheCartLook, OverTheCartFov);
            }
            // 14 Nov 2026 (step 3: "dusk is late enough for the windows to glow warm; the hour is picked from photographs"): the
            // same three looks at two later hours, beside 18:36's (17, 18, 19). The game's own is CartChapter.DuskHour.
            foreach ((float later, string tag) in new[] { (CartChapter.DuskHour, "23-dusk-at-the-games-hour"), (19.9f, "26-dusk-at-19-54") })
                using (var hour = new HourPreview(later, 1f))
                {
                    said.Add("dusk at " + F(later) + " h: " + hour.Said);
                    Shoot(folder, tag + "-first-person", eye, p + new Vector3(1.1f, 1.0f, 5.5f), 58f);
                    Shoot(folder, tag + "-the-shop-from-the-cart", eye, new Vector3(0f, 1.7f, 0f), 30f);
                    Shoot(folder, tag + "-roof-view", RoofEye, RoofLook, RoofFov);
                }
            said.Add("the cart: " + cartNotes);
            done = true;
        }
        catch (Exception e) { Debug.LogError(Tag + "Photographs FAILED: " + e); }
        finally
        {
            foreach (Renderer r in away) if (r != null) r.forceRenderingOff = false;
            foreach (Renderer r in CartKitSteps.PutAway) if (r != null) r.forceRenderingOff = false;
            CartKitSteps.PutAway.Clear();
            if (set != null) Object.DestroyImmediate(set);
            if (cart != null) Object.DestroyImmediate(cart);
        }
        // Read-only is checked, not promised: the light, the sky, the lamps and what is drawn, before and after.
        string after = Fingerprint();
        if (after != before)
            Debug.LogError(Tag + "Photographs FAILED to leave the scene as it was. Before: " + before + " After: " + after);
        else if (done)
            Debug.Log(Tag + "Photographs done: " + folder + " (the scene is as it was: " + before + "; " + string.Join("; ", said) + ")");
    }

    // What a photograph step may have touched, as one line: the sun, the ambient light, the haze, the sky, every light's
    // strength, how many renderers are not drawn, how many objects the scene holds, and whether the scene has unsaved changes.
    static string Fingerprint()
    {
        var text = new StringBuilder();
        Light sun = RenderSettings.sun;
        CafeDaylight daylight = CafeSecondPassSteps.InScene<CafeDaylight>().FirstOrDefault();
        if (daylight != null && daylight.sun != null) sun = daylight.sun;
        if (sun != null)
        {
            Vector3 e = sun.transform.rotation.eulerAngles;
            text.Append("sun ").Append(F(e.x)).Append(' ').Append(F(e.y)).Append(' ').Append(F(e.z)).Append(" #").Append(ColorUtility.ToHtmlStringRGB(sun.color)).Append(' ').Append(F(sun.intensity));
        }
        text.Append(", ambient ").Append(RenderSettings.ambientMode).Append(" #").Append(ColorUtility.ToHtmlStringRGB(RenderSettings.ambientSkyColor))
            .Append(" #").Append(ColorUtility.ToHtmlStringRGB(RenderSettings.ambientEquatorColor)).Append(" #").Append(ColorUtility.ToHtmlStringRGB(RenderSettings.ambientGroundColor))
            .Append(", reflections ").Append(F(RenderSettings.reflectionIntensity))
            .Append(", haze ").Append(RenderSettings.fog ? RenderSettings.fogMode + " " + F(RenderSettings.fogStartDistance) + ".." + F(RenderSettings.fogEndDistance) + " #" + ColorUtility.ToHtmlStringRGB(RenderSettings.fogColor) : "off")
            .Append(", sky ").Append(RenderSettings.skybox != null ? RenderSettings.skybox.name : "none");
        float lights = 0f;
        int lightCount = 0;
        foreach (Light light in CafeSecondPassSteps.InScene<Light>()) { lights += light.intensity; lightCount++; }
        int notDrawn = 0, renderers = 0, glowing = 0;
        foreach (Renderer r in CafeSecondPassSteps.InScene<Renderer>())
        {
            renderers++;
            if (r.forceRenderingOff) notDrawn++;
            foreach (Material m in r.sharedMaterials) if (m != null && (m.hideFlags & HideFlags.DontSave) != 0) glowing++;
        }
        text.Append(", ").Append(lightCount).Append(" lights adding to ").Append(F(lights)).Append(", ").Append(renderers).Append(" renderers, ")
            .Append(notDrawn).Append(" not drawn, ").Append(glowing).Append(" temporary materials on them, unsaved changes: ")
            .Append(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty ? "yes" : "no");
        return text.ToString();
    }

    static void Shoot(string folder, string name, Vector3 from, Vector3 at, float fov) =>
        CafeSecondPassSteps.Capture(Path.Combine(folder, name + ".png"), from, at, fov, false);

    // An orthographic photograph to scale: the camera at eye looks along forward; width and height in metres; only what lies
    // between near and far metres from the eye is drawn; magenta where nothing is.
    internal static void Elevation(string path, Vector3 eye, Vector3 forward, float width, float height, float near, float far, int pixelsPerMetre = PixelsPerMetre)
    {
        int w = Mathf.RoundToInt(width * pixelsPerMetre), h = Mathf.RoundToInt(height * pixelsPerMetre);
        var host = new GameObject("Temporary shop survey camera") { hideFlags = HideFlags.HideAndDontSave };
        var camera = host.AddComponent<Camera>();
        camera.enabled = false;
        var target = new RenderTexture(w, h, 24);
        var image = new Texture2D(w, h, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.orthographic = true;
            camera.orthographicSize = height * .5f;
            camera.aspect = width / height;
            camera.nearClipPlane = near;
            camera.farClipPlane = far;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(1f, 0f, 1f);
            Vector3 up = Mathf.Abs(forward.y) > .9f ? Vector3.forward : Vector3.up;
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(forward, up));
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            camera.targetTexture = null;
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }

    // ------------------------------------------------------------------ small things

    static Bounds MinMax(Vector3 min, Vector3 max)
    {
        var b = new Bounds();
        b.SetMinMax(min, max);
        return b;
    }

    static Bounds Enclose(IEnumerable<Renderer> renderers)
    {
        bool any = false;
        var all = new Bounds();
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            if (!any) { all = r.bounds; any = true; }
            else all.Encapsulate(r.bounds);
        }
        return all;
    }

    static string Span(Bounds b) =>
        "x " + F(b.min.x) + ".." + F(b.max.x) + " y " + F(b.min.y) + ".." + F(b.max.y) + " z " + F(b.min.z) + ".." + F(b.max.z);

    static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);

    static long Triangles(Mesh mesh)
    {
        long indices = 0;
        for (int i = 0; i < mesh.subMeshCount; i++) indices += mesh.GetIndexCount(i);
        return indices / 3;
    }

    static string FullPath(Transform t, Transform under)
    {
        var names = new List<string>();
        for (Transform p = t; p != null && p != under; p = p.parent) names.Add(p.name);
        names.Reverse();
        return string.Join("/", names);
    }
}
#endif
