#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE CART KIT (14 Nov 2026): ACE'S BARROW, FROM STORYBOARD 1 INTO THE PROJECT
//
// His notes of 14 Nov on the spine's first cut: "the idea was to start of on a cart, not a counter thats right infront
// of the cafe that youll end up getting". He approved storyboard 1 the same evening ("i love it all, lets continue"):
// a 2.2 m barrow in a parking bay across the zebra from the shut shop. This is step 1 of that build: the model, in the
// house style, and a look at it standing on his street in both views. No gameplay yet: CartChapter still builds the
// first cut's greybox until the morning is rebuilt on this model.
//
//   Fixit Fidget > Cart > Cart 1 - Import the cart kit (materials, textures, models)
//   Fixit Fidget > Cart > Cart 2 - Photograph the cart on its pitch (read-only)
//
// The kit is Tools/Blender/cart_kit.py's (five models and their manifest in Assets/Art/Models/Cart, two painted
// textures in Assets/Art/Textures/Cart). Cart 1 follows the lived-in kit's import to the letter by calling its own
// code (CafeLivedInSteps.Define, ConfigureTexture, ConfigureModel), so a cart's material is made exactly as a café
// prop's is. Cart 2 changes nothing: the cart is stood on the pitch as an object nothing saves, photographed, and
// taken away again.
// ---------------------------------------------------------------------------
internal static class CartKitSteps
{
    const string Tag = "[Cart kit] ";
    const string Menu = "Fixit Fidget/Cart/";
    internal const string Models = "Assets/Art/Models/Cart";
    const string Textures = "Assets/Art/Textures/Cart";
    const string MaterialFolder = "Assets/Art/Materials/Cart";
    const string Manifest = Models + "/cart_kit.json";
    const string RepairMat = "Assets/Art/Models/BenchStage/BM_RepairMat.fbx";
    const string ToolRest = "Assets/Art/Models/BenchTools/BT_ToolRest.fbx";

    /// <summary>
    /// The pitch: the south pavement at the foot of the zebra outside the shop, 13 m from its door, in front of the one 2.6 m gap
    /// in the car park's bollards (they stand at x -2.01 and 0.59 on z -13.55: Cart 0's plan, 14 Nov 21:47). The cart's front (its
    /// lettered board) faces +Z, the shop; Ace works from its south side, in that gap, on the car park's edge; the queue stands on
    /// the pavement between the cart and the kerb (z -10.94). Y is the pavement's top.
    /// (Steps 1 and 2 photographed it a metre west, at x -1.72, on bollard positions read off a perspective photo: there the
    /// bollard at -2.01 stood against the cart's back, between Ace and his bench. Storyboard 1 drew it at x 2.9: a street lamp.)
    /// </summary>
    internal static readonly Vector3 Pitch = CartChapter.Pitch;

    // ------------------------------------------------------------------ Cart 1: the import

    [MenuItem(Menu + "Cart 1 - Import the cart kit (materials, textures, models)")]
    static void Import()
    {
        try { Debug.Log(Tag + "Imported: " + ImportKit()); }
        catch (Exception e) { Debug.LogError(Tag + "Import FAILED: " + e); }
    }

    internal static string ImportKit() => ImportKit(Manifest, Models, Textures, MaterialFolder);

    /// <summary>A kit of the house's kind (a manifest beside its models, painted textures in a folder of their own) into the
    /// project: its textures' settings, its new materials made in materialFolder, its models' materials mapped by name onto
    /// them and onto the project's own. The cart's, and the shut shop's (ShutShopSteps).</summary>
    internal static string ImportKit(string manifest, string models, string texturesFolder, string materialFolder)
    {
        string file = Path.GetFullPath(Path.Combine(Application.dataPath, "..", manifest));
        if (!File.Exists(file)) throw new FileNotFoundException("The kit's manifest is missing: " + manifest);
        if (!(CafeLivedInSteps.Json.Parse(File.ReadAllText(file)) is Dictionary<string, object> root))
            throw new InvalidDataException("The kit's manifest did not read as an object: " + manifest);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) throw new InvalidOperationException("URP Lit was not found.");
        EnsureFolder(materialFolder);

        // Textures first: Define loads a material's base map as an asset, so the picture's own settings go in before it.
        int textures = 0;
        if (AssetDatabase.IsValidFolder(texturesFolder))
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texturesFolder }))
                if (CafeLivedInSteps.ConfigureTexture(AssetDatabase.GUIDToAssetPath(guid), false)) textures++;

        Dictionary<string, Material> project = CafeLivedInSteps.ProjectMaterials();
        var made = new List<string>();
        var standIns = new List<string>();
        void Make(string name, Dictionary<string, object> def, List<string> into)
        {
            string path = materialFolder + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(lit) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            CafeLivedInSteps.Define(m, def, lit, project);
            EditorUtility.SetDirty(m);
            project[name] = m;
            into.Add(name);
        }
        foreach (KeyValuePair<string, Dictionary<string, object>> kv in Section(root, "materials")) Make(kv.Key, kv.Value, made);
        // A material the manifest calls the project's own, when this machine doesn't have it by that name: made here from
        // the manifest's numbers so no face is left pink, and named in the result so it can be put right.
        foreach (KeyValuePair<string, Dictionary<string, object>> kv in Section(root, "existing_materials"))
            if (!project.ContainsKey(kv.Key)) Make(kv.Key, kv.Value, standIns);
        AssetDatabase.SaveAssets();

        var unmapped = new SortedSet<string>();
        int imported = 0;
        if (root.TryGetValue("pieces", out object list) && list is List<object> pieces)
            foreach (Dictionary<string, object> piece in pieces.OfType<Dictionary<string, object>>())
            {
                string name = CafeLivedInSteps.Str(piece, "name");
                string path = models + "/" + name + ".fbx";
                if (name == null || AssetImporter.GetAtPath(path) == null) { unmapped.Add((name ?? "?") + ": no model at " + path); continue; }
                List<string> sources = piece.TryGetValue("materials", out object ms) && ms is List<object> ml
                    ? ml.OfType<string>().ToList() : new List<string>();
                CafeLivedInSteps.ConfigureModel(path, name, sources, project, unmapped);
                imported++;
            }
        AssetDatabase.Refresh();
        string standInNote = standIns.Count == 0 ? "" : " (" + string.Join(", ", standIns) + ")";
        string unmappedNote = unmapped.Count == 0 ? "" : " (" + string.Join("; ", unmapped) + ")";
        return $"{imported} models, {made.Count} new materials, {standIns.Count} made here for project materials this machine lacks{standInNote}, "
             + $"{textures} textures, {unmapped.Count} unmapped{unmappedNote}.";
    }

    static IEnumerable<KeyValuePair<string, Dictionary<string, object>>> Section(Dictionary<string, object> root, string key)
    {
        if (!root.TryGetValue(key, out object o) || !(o is Dictionary<string, object> d)) yield break;
        foreach (KeyValuePair<string, object> kv in d)
            if (kv.Value is Dictionary<string, object> def) yield return new KeyValuePair<string, Dictionary<string, object>>(kv.Key, def);
    }

    internal static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    // ------------------------------------------------------------------ Cart 3: the set the game stands on the pitch

    const string SetFolder = "Assets/Data/Resources/Chapter 0";
    internal const string SetPath = SetFolder + "/Cart.prefab";

    [MenuItem(Menu + "Cart 3 - Make the cart's set (the prefab the game stands on the pitch)")]
    static void MakeSet()
    {
        try { Debug.Log(Tag + "Set done: " + BuildSet()); }
        catch (Exception e) { Debug.LogError(Tag + "Set FAILED: " + e); }
    }

    /// <summary>The kit's five models put together as the game uses them (AceCart on the root says which piece is which): the
    /// barrow, the lever machine and the tin turned to face Ace, the saucer, the basket; a solid box for Ace and a hole in the
    /// walkable floor for everyone else; the lantern's and the bench lamp's lights. Saved with the parasol furled and the
    /// lantern lit: dawn, as the game opens.</summary>
    internal static string BuildSet()
    {
        var missing = new List<string>();
        EnsureFolder(SetFolder);
        var root = new GameObject("Cart");
        try
        {
            GameObject Piece(string file, Transform seat, float turn)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/" + file);
                if (asset == null) throw new FileNotFoundException("The kit's models are not in the project yet: Cart 1 first (" + Models + "/" + file + ").");
                var piece = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                piece.transform.SetParent(root.transform, false);
                piece.transform.localScale = Vector3.one;
                piece.transform.SetPositionAndRotation(seat != null ? seat.position : Vector3.zero, Quaternion.Euler(0f, turn, 0f) * asset.transform.rotation);
                return piece;
            }
            Transform In(GameObject piece, string name)
            {
                Transform found = piece != null ? piece.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) : null;
                if (found == null) missing.Add(name);
                return found;
            }

            GameObject cart = Piece("CT_Cart.fbx", null, 0f);
            GameObject machine = Piece("CT_LeverMachine.fbx", In(cart, "Seat_Machine"), 180f);
            GameObject tin = Piece("CT_Tin.fbx", In(cart, "Seat_Tin"), 180f);
            GameObject saucer = Piece("CT_CoinSaucer.fbx", In(cart, "Seat_Saucer"), 0f);
            GameObject basket = Piece("CT_Basket.fbx", In(cart, "Seat_Basket"), 0f);

            // Solid for Ace (the body, and the handles' end so he cannot stand between the shafts), and a hole in the walkable
            // floor for everyone else. A kinematic body: the set is moved while he pushes it to its pitch.
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            BoxCollider box = root.AddComponent<BoxCollider>();
            // (It stops 2 cm under the worktop: what lies on the top, a phone 8 mm thick, is what a crosshair finds, never the box.)
            // (The kit's own numbers: the game stands the set a tenth bigger, AceCart.Scale, and these with it.)
            box.center = new Vector3(0f, (AceCart.KitTop - .02f) * .5f, 0f);
            box.size = new Vector3(AceCart.KitLength + .04f, AceCart.KitTop - .02f, .92f);
            // Along the handles to where a body passing their ends clears the grips: nobody walks through the shafts. Ace
            // stands inside it while his hands are on the grips; it is solid once he has stepped out (CartChapter).
            BoxCollider shafts = root.AddComponent<BoxCollider>();
            float from = AceCart.KitLength * .5f + .01f;
            shafts.center = new Vector3((from + AceCart.KitShaftsEnd) * .5f, .45f, 0f);
            shafts.size = new Vector3(AceCart.KitShaftsEnd - from, .9f, AceCart.KitShaftsHalfDepth * 2f);
            NavMeshObstacle hole = root.AddComponent<NavMeshObstacle>();
            hole.shape = NavMeshObstacleShape.Box;
            hole.center = new Vector3(.22f, .5f, 0f);
            hole.size = new Vector3(3.0f, 1f, 1.0f);
            hole.carving = true;

            Light Lit(string name, Transform at, Color colour, float intensity, float range)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                if (at != null) go.transform.position = at.position;
                Light light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = colour;
                light.intensity = intensity;
                light.range = range;
                light.shadows = LightShadows.None;
                return light;
            }
            // The street's own lanterns are #FFBA6E at 2.2 over 6.3 m; a barrow's is a smaller pool of the same light.
            Light lantern = Lit("Lantern light", In(cart, "Light_Lantern"), new Color32(0xFF, 0xBA, 0x6E, 0xFF), 2.4f, 4.2f);
            Light lamp = Lit("Bench lamp light", In(cart, "Light_Lamp"), new Color32(0xFF, 0xE2, 0xB8, 0xFF), 1.1f, 1.3f);

            var guests = new List<Transform>();
            for (int i = 1; i <= 4; i++)
            {
                Transform stand = In(cart, "Stand_Guest_" + i);
                if (stand != null) guests.Add(stand);
            }
            Transform a = In(cart, "Wheel_A"), b = In(cart, "Wheel_B");
            Transform open = In(cart, "Parasol_Open"), furled = In(cart, "Parasol_Furled"), glowLantern = In(cart, "Glow_Lantern"), glowLamp = In(cart, "Glow_Lamp");
            AceCart set = root.AddComponent<AceCart>();
            set.Wire(cart.transform, open != null ? open.gameObject : null, furled != null ? furled.gameObject : null,
                     glowLantern != null ? glowLantern.gameObject : null, glowLamp != null ? glowLamp.gameObject : null, lantern, lamp,
                     a, b, machine.transform, In(machine, "Lever"), tin.transform, saucer.transform, basket.transform,
                     In(cart, "Seat_Stage"), In(basket, "Seat_Device"), In(cart, "Seat_Cups"), In(machine, "Seat_Cup"), In(cart, "Stand_Ace"), guests.ToArray());
            // The lit glasses and the open parasol throw no shadow of their own worth having twice.
            foreach (Transform glass in new[] { glowLantern, glowLamp })
                if (glass != null) foreach (Renderer r in glass.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            set.SetParasol(false);
            set.SetLantern(true);
            set.SetLamp(false);

            PrefabUtility.SaveAsPrefabAsset(root, SetPath, out bool saved);
            if (!saved) throw new InvalidOperationException("The prefab could not be saved at " + SetPath);
            UnityEngine.Bounds all = BoundsOf(root);
            return $"{SetPath}: {root.GetComponentsInChildren<Renderer>(true).Length} renderers, {all.size.x:0.00} x {all.size.y:0.00} x {all.size.z:0.00} m, " +
                   $"{guests.Count} places to stand" + (missing.Count == 0 ? "; every piece found." : "; NOT FOUND in the kit: " + string.Join(", ", missing) + ".");
        }
        finally { Object.DestroyImmediate(root); }
    }

    // ------------------------------------------------------------------ Cart 2: the look, on his street

    [MenuItem(Menu + "Cart 2 - Photograph the cart on its pitch (read-only)")]
    static void Photograph()
    {
        string stamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
        string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "Cart", "photos-" + stamp);
        Directory.CreateDirectory(folder);
        GameObject set = null;
        try
        {
            set = Stand(out string notes);
            Vector3 p = set.transform.position;
            // The storyboard's views, re-aimed for this pitch (the door is 1.7 m east of the cart's middle).
            Shoot(folder, "1-overhead", p + new Vector3(.9f, 8.6f, -10f), p + new Vector3(.9f, .6f, 3.1f), 31f);                    // frame 2
            Shoot(folder, "2-first-person", p + new Vector3(.2f, 1.62f, -1.0f), p + new Vector3(1.1f, 1.0f, 5.5f), 58f);            // frame 3
            Shoot(folder, "3-customers-side", p + new Vector3(2.9f, 2.35f, 4.3f), p + new Vector3(-.25f, 1.12f, 0f), 30f);          // the cart's own picture
            Shoot(folder, "4-aces-side", p + new Vector3(-2.6f, 2.3f, -4.3f), p + new Vector3(-.2f, 1.10f, 0f), 30f);
            Shoot(folder, "5-from-the-south-west", new Vector3(-9.5f, p.y + 2.3f, -18.0f), new Vector3(-.5f, p.y + 2.0f, -6.0f), 36f);   // frame 9
            Shoot(folder, "6-from-the-east", new Vector3(5.2f, p.y + 1.7f, -12.3f), new Vector3(-1.7f, p.y + 1.2f, -12.7f), 45f);        // frame 1: along the pavement
            Shoot(folder, "7-the-bench-end", p + new Vector3(-.75f, 1.62f, -.95f), p + new Vector3(-.62f, .95f, .1f), 50f);         // standing at the mat
            Shoot(folder, "8-the-machine-end", p + new Vector3(.72f, 1.62f, -.95f), p + new Vector3(.76f, 1.02f, .05f), 50f);       // standing at the machine
            Shoot(folder, "10-overhead-steep", p + new Vector3(.5f, 9.5f, -9.0f), p + new Vector3(.5f, .8f, .3f), 30f);             // the café's own 43 degrees
            Show(set, furled: true);
            Shoot(folder, "9-furled-from-the-east", new Vector3(5.2f, p.y + 1.7f, -12.3f), new Vector3(-1.7f, p.y + 1.2f, -12.7f), 45f);
            Debug.Log(Tag + "Photographs written to " + folder + " (" + notes + ")");
        }
        catch (Exception e) { Debug.LogError(Tag + "Photographs FAILED: " + e); }
        finally
        {
            foreach (Renderer r in PutAway) if (r != null) r.forceRenderingOff = false;
            PutAway.Clear();
            if (set != null) Object.DestroyImmediate(set);
        }
    }

    /// <summary>What Stand hid in his scene for the look (never saved: forceRenderingOff, put back by the caller).</summary>
    internal static readonly List<Renderer> PutAway = new List<Renderer>();

    /// <summary>The zebra's own sign on the south kerb stands 1.8 m in front of the cart's middle: in first person its plate
    /// is at Ace's eye, on the line from the till to the shop's door. The cart takes its place: on the cart's mornings it is
    /// put away (the scene's sign is untouched; the game does the same at run time once the morning is built).</summary>
    static readonly Vector3 ZebraSouthSign = new Vector3(-1.9f, 0f, -11.15f);

    internal static void Shoot(string folder, string name, Vector3 from, Vector3 at, float fov) =>
        CafeSecondPassSteps.Capture(Path.Combine(folder, name + ".png"), from, at, fov, false);

    /// <summary>The cart stood on its pitch with its own things on their seats, as one temporary object that nothing saves.
    /// The caller destroys it.</summary>
    internal static GameObject Stand(out string notes)
    {
        var said = new List<string>();
        var set = new GameObject("Cart on its pitch (temporary)") { hideFlags = HideFlags.HideAndDontSave };
        Vector3 at = Pitch;
        set.transform.position = at;
        said.Add($"the pitch at ({at.x:0.00}, {at.y:0.00}, {at.z:0.00})");

        GameObject cart = Place(set.transform, Models + "/CT_Cart.fbx", null, 0f, said);
        if (cart == null) { notes = string.Join("; ", said); return set; }
        Transform Seat(string name) => cart.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        // The machine and the tin are built facing their user (the house's "front faces +Z"); Ace stands on the cart's south
        // side, so they turn half round. The mat's rulers likewise read from where Ace stands.
        Place(set.transform, Models + "/CT_LeverMachine.fbx", Seat("Seat_Machine"), 180f, said);
        Place(set.transform, Models + "/CT_Tin.fbx", Seat("Seat_Tin"), 180f, said);
        Place(set.transform, Models + "/CT_CoinSaucer.fbx", Seat("Seat_Saucer"), 0f, said);
        Place(set.transform, Models + "/CT_Basket.fbx", Seat("Seat_Basket"), 0f, said);
        Transform stage = Seat("Seat_Stage");
        GameObject mat = Place(set.transform, RepairMat, stage, 180f, said);
        if (mat != null && stage != null)
        {
            UnityEngine.Bounds b = BoundsOf(mat);
            said.Add($"the real repair mat on its seat, {b.size.x:0.00} x {b.size.z:0.00} m");
            GameObject rest = Place(set.transform, ToolRest, stage, 180f, said);
            if (rest != null) rest.transform.position += new Vector3(-(b.extents.x + BoundsOf(rest).extents.x + .02f), 0f, 0f);
        }
        Show(set, furled: false);
        // As the game stands it: a tenth bigger than the kit (AceCart.Scale), about its pitch. (The café's own mat with it,
        // which the game leaves its own size: a look's difference only.)
        set.transform.localScale = Vector3.one * AceCart.Scale;
        var away = new List<string>();
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (r == null || r.forceRenderingOff || r.transform.IsChildOf(set.transform)) continue;
            UnityEngine.Bounds b = r.bounds;
            Vector3 d = b.center - ZebraSouthSign;
            if (d.x * d.x + d.z * d.z > .75f * .75f || b.max.y < 1.2f || b.size.x > 1.5f || b.size.z > 1.5f) continue;
            r.forceRenderingOff = true;
            PutAway.Add(r);
            away.Add(r.name);
        }
        said.Add(away.Count == 0 ? "nothing put away (the zebra's south sign was not found)" : "put away for the look: " + string.Join(", ", away.Distinct()));
        notes = string.Join("; ", said);
        return set;
    }

    static void Show(GameObject set, bool furled)
    {
        foreach (Transform t in set.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Parasol_Open") t.gameObject.SetActive(!furled);
            else if (t.name == "Parasol_Furled") t.gameObject.SetActive(furled);
        }
    }

    static GameObject Place(Transform under, string assetPath, Transform seat, float turn, List<string> said)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (asset == null) { said.Add("missing: " + assetPath); return null; }
        GameObject go = Object.Instantiate(asset, under);
        go.name = asset.name;
        go.transform.localScale = Vector3.one;
        // The asset's own rotation is kept under the turn (a model imported with a turned root stays upright).
        go.transform.SetPositionAndRotation(seat != null ? seat.position : under.position, Quaternion.Euler(0f, turn, 0f) * asset.transform.rotation);
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave;
        return go;
    }

    static UnityEngine.Bounds BoundsOf(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return new UnityEngine.Bounds(go.transform.position, Vector3.zero);
        UnityEngine.Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }
}
#endif
