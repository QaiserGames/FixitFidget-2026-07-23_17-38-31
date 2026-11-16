#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE CAFÉ PEOPLE'S COLOURS, A SECOND BODY, ONE SCALE (Round 5, 7 Nov 2026; Builder K, "The people"; the 1 Nov plan, Theme 12)
//
// His N140 of 1 Nov (33:34, F1984): "Everyone just wears red. It's like a redded-up place." About 8 of 10 people in red tops
// (E2 C3), as the 13 Oct veteran saw. The looks are dealt evenly since 14 Oct, but most of them share one Synty atlas, and in it
// the same red; the pack's two alternates (Art fixes 1, a46) recolour one atlas. So:
//
//   Colours 1 - Measure every look's colour (writes the colour table). Every walk-in look in every palette its body can take,
//               and the actor's own CC0 outfits, rendered front on in a plain studio; the torso's colour read from the pixels
//               (the band between the hips and the neck, skin left out) and named as a player would (NpcLookColours.Family).
//               Writes Assets/Data/Resources/NpcLookColours.asset (the dealing reads it: the colour fewest people in the café
//               wear right now goes first) and a photo sheet, each body over the colour read from it, in Logs/NpcLooks/.
//               Undo: "Colours 1 - Undo" deletes the table (the dealing is as before).
//   Colours 2 - Three more recolours: navy, forest, mustard. The red of the atlas the pack's alternates recolour (Palette Base,
//               else the material most looks are drawn with) turned navy, forest green and mustard: three textures and three
//               materials in Assets/Art/CityNeighbors/Palettes/ (with the purchased art: gitignored, made on his Mac), named
//               "<atlas>__Navy" and so on (PolygonNpcVisual.BaseOf: the part before "__" is the atlas they replace), added
//               after the pack's own on the Customer and Patron prefabs' Palette Alternates; then Colours 1 again. The gate,
//               as Wave 2 6a's: a line-up (the look's own colouring, then the three; whole body and head and shoulders) in
//               Logs/NpcLooks/: any recolour that turns skin or hair an odd colour is struck off with Colours 2 - Undo.
//   Colours 3 - A second body: what the kit has (read-only). The bodies in the project the café people could wear besides
//               today's (the Quaternius men's rig under the city looks): other rigs, the city characters not yet dealt, the
//               Sidekick kit's body shapes. A list to pick from; nothing changes.
//   People 1 -  One scale: measure (read-only; the café scene open). His N096 (23:04, F1359): "I'm like super tall." E1's C1:
//               the first-person eye is 1.65 m, the café people about 2.04 m (scale 1.1), the street walkers scale 0.92. It
//               measures the eye, Ace's body, the café people and the street walkers (a look on the café rig at each one's
//               scale, standing), the café's doors, a chair's seat and the stools' lift, says which one is odd, and what the
//               fix would set (the café people's scale that matches the rest, and the stools' Max Lift at it).
//   People 2 -  One scale: the café people to the street's height (prefabs and scene, with Undo). Opt-in, after People 1: the
//               Customer and Patron prefabs' scale to the one People 1 names, every raised stool's Max Lift to the lift that
//               scale needs; then Night › Ace's body 4 again (Ace is sized to the café people). Undo puts both back.
//   NPC looks lab 0 / NPC looks lab - in Play mode, a lab session (Day 5, a lab save; his save untouched): ten patrons in at
//               once, then ten more people (walk-ins and patrons), each one's torso rendered alone and read from the pixels:
//               no more than 3 of 10 in one colour (the bar), and nobody but the man at the bins in his look or its
//               look-alikes (the city look, SM_Gen_Chr_Business_Male_01, the CC0 "Suit"), street walkers included. Photos: the
//               room from above and a sheet of the torsos read.
//               16 Nov 2026 (the people lane: no clones in the street, a name keeps its face), after those:
//               D  the street's walkers as drawn: no body and palette on more than two of them at once, no body on more than
//                  three, no uniform (a uniform means the Officer), none in a look kept for someone; from the roof and from
//                  the café's door at Ace's eye height.
//               G  the draw: a name on the cast list waits while a guest wears that person's body (0 draws of 60 name them),
//                  and may come again once the guest is gone.
//               E  each name on the cast list (CastList) twice: a walker and a guest put in their body (another palette) before
//                  they come; they come in their own body and palette; nobody but them wears that body while they are here;
//                  six guests come while they are away (never in their palette); they come again in the same body and palette.
//               F  the seven differ in colour family, none in Grace's saffron or Ace's green, read from the pixels; a sheet of
//                  each one's two visits side by side.
//               H  the street again, after the cast came and went (the walkers who made way still keep the bar).
//               16 Nov 2026, second pass (its first run on his Mac: FAIL 44/59), what changed and why:
//               - A, B and F measure colour by THE COLOUR TABLE (NpcLookColours: the family each body in each palette was measured
//                 at in Colours 1's plain studio), the dealing's own measure. Until now they read it from the pixels of each person
//                 rendered alone as the café lights them, as the 7 Nov checks did; in a lit café that reading is not stable: the same
//                 mustard coat read orange in A and brown in B, a white shirt white on 7 Nov and grey today, an open red hoodie or
//                 jacket the grey top under it. The bar stays 3 of 10. Every one of the ten is still read from the pixels (a check:
//                 it proves each one is drawn), and each reading stays a note beside the table's word. B's notes name each walk-in.
//               - F checks the promise CastList.Choose makes: nobody on the list wears yellow or green, and no two share a family
//                 unless the one who chose later (Choose's order: least choice first) had no family left that nobody had taken (the
//                 bodies he owns offer the seven only red, grey, white and blue). What was chosen and what the pixels read are printed.
//               - E starts from a café with no walk-in in it, on their way home included (it says how many it removed, and their
//                 names): B's walk-ins, dealt the names Priya and Omar, were still walking home in Priya's and Omar's bodies when E
//                 sent a second Priya and Omar. And "the same body and palette on two visits" asks whether the first visit came
//                 before that visit was removed (a removed Unity object equals null).
//
// Every step writes its report to Logs/NpcLooks/ and ends its Console line "[NPC looks] PASS: ..." or "[NPC looks] FAILED: ...";
// the lab ends "[NPC looks lab] PASS n/n" or "[NPC looks lab] FAIL n/n". None of them runs in Play mode except the lab; the lab
// never touches his save.
// ---------------------------------------------------------------------------
public static class NpcLooksSteps
{
    const string Menu = "Fixit Fidget/NPC/";
    const string MenuMeasure = Menu + "Colours 1 - Measure every look's colour (writes the colour table)";
    const string MenuForget = Menu + "Colours 1 - Undo: forget the colours (the looks dealt as before)";
    const string MenuRecolour = Menu + "Colours 2 - Three more recolours: navy, forest, mustard (materials and prefabs)";
    const string MenuRecolourUndo = Menu + "Colours 2 - Undo (prefabs; the three recolours deleted)";
    const string MenuBodies = Menu + "Colours 3 - A second body: what the kit has (read-only)";
    const string MenuScale = Menu + "People 1 - One scale: measure the eye, the café people and the street walkers (read-only)";
    const string MenuScaleFix = Menu + "People 2 - One scale: the café people to the street's height (prefabs and scene, with Undo)";
    const string MenuScaleUndo = Menu + "People 2 - Undo (prefabs and scene)";
    const string MenuLabSession = Menu + "NPC looks lab 0 - Play its lab session (Day 5)";
    const string MenuLab = Menu + "NPC looks lab - Colours and the man's look (Play Mode, its lab session)";
    const string Tag = "[NPC looks] ", LabTag = "[NPC looks lab] ";

    internal const string TablePath = "Assets/Data/Resources/" + NpcLookColours.ResourceName + ".asset";
    // With the purchased art (.gitignore: /Assets/Art/CityNeighbors/): the recolours are made from Synty's atlas on his Mac.
    const string PalettesFolder = "Assets/Art/CityNeighbors/Palettes";
    static readonly string[] OwnerPrefabs = { "Assets/AssetsPrefabs/Customer.prefab", "Assets/AssetsPrefabs/Patron.prefab" };
    // The three recolours of the atlas's red: the hue it turns to (degrees), and its saturation and value scaled.
    static readonly (string label, float hue, float sat, float val)[] Recolours =
    {
        ("Navy", 222f, .85f, .62f), ("Forest", 138f, .62f, .62f), ("Mustard", 44f, .86f, 1.06f),
    };
    // The studio's backdrop: a colour no torso wears, left out of every reading.
    static readonly Color Backdrop = new Color(1f, 0f, 1f);
    const int Cell = 192;
    const int Bar = 14;

    // People: the bar (Theme 12's lab: "no more than 3 of 10 in one colour").
    const int MostInOneColour = 3;
    // A body's eyes sit about 6.5% of its height below the top of its head (adult stature, eye height ~0.935 of it).
    const float EyeShare = .935f;
    // A door's opening is about 1.17 times the height of the people it's built for (2.05 m doors, 1.75 m people).
    const float DoorShare = 1.17f;

    static string LogRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "NpcLooks"));
    static string Stamp() => DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
    static string F(float v, string format = "0.00") => v.ToString(format, CultureInfo.InvariantCulture);

    [MenuItem(MenuMeasure, true)]
    [MenuItem(MenuForget, true)]
    [MenuItem(MenuRecolour, true)]
    [MenuItem(MenuRecolourUndo, true)]
    [MenuItem(MenuBodies, true)]
    [MenuItem(MenuScale, true)]
    [MenuItem(MenuScaleFix, true)]
    [MenuItem(MenuScaleUndo, true)]
    [MenuItem(MenuLabSession, true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // ================================================================== the steps' plumbing

    sealed class Run
    {
        public readonly string title;
        public readonly StringBuilder log = new StringBuilder();
        public Run(string title) { this.title = title; }
        public void Line(string text) => log.AppendLine(text);
    }

    // The report to Logs/NpcLooks/, and one Console line the queue reads: "[NPC looks] PASS: <title>: <what>" or "FAILED".
    static void Finish(Run run, string file, bool ok, string what)
    {
        string head = ok ? $"{Tag}PASS: {run.title}: {what}" : $"{Tag}FAILED: {run.title}: {what}";
        string text = $"{head}\n{DateTime.Now:yyyy-MM-dd HH:mm}\n\n{run.log}";
        try
        {
            Directory.CreateDirectory(LogRoot);
            File.WriteAllText(Path.Combine(LogRoot, file + "-" + Stamp() + ".txt"), text);
            File.WriteAllText(Path.Combine(LogRoot, file + "-last.txt"), text);
        }
        catch (Exception e) { text += "\n(the report could not be written: " + e.Message + ")"; }
        if (ok) Debug.Log(text);
        else Debug.LogError(text);
    }

    static void RequireStopped()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    static string FullPath(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));

    static Transform Bone(Transform root, string name, Transform skip = null)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name && (skip == null || !t.IsChildOf(skip))) return t;
        return null;
    }

    // The customer prefab's dealing data (the looks, Palette Base and its alternates), read off the asset.
    static PolygonNpcVisual OwnerVisual(int index = 0)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnerPrefabs[index]);
        return prefab != null ? prefab.GetComponent<PolygonNpcVisual>() : null;
    }

    static List<GameObject> DealtLooks()
    {
        var looks = new List<GameObject>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int p = 0; p < OwnerPrefabs.Length; p++)
        {
            PolygonNpcVisual visual = OwnerVisual(p);
            if (visual == null) continue;
            SerializedProperty list = new SerializedObject(visual).FindProperty("appearancePrefabs");
            for (int i = 0; list != null && i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is GameObject look && seen.Add(look.name)) looks.Add(look);
        }
        // Before NPC looks 3 has given the prefabs their looks: the walk-in looks as built (NPC looks 1).
        if (looks.Count == 0)
            foreach (string name in PolygonNpcSetup.WalkInLooks)
            {
                var look = AssetDatabase.LoadAssetAtPath<GameObject>(PolygonNpcSetup.LookPath(name));
                if (look != null && seen.Add(look.name)) looks.Add(look);
            }
        return looks;
    }

    // The materials a body is drawn with, by name.
    static HashSet<string> MaterialsOf(GameObject body) =>
        new HashSet<string>(body.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(r => r.sharedMaterials)
            .Where(m => m != null).Select(m => m.name), StringComparer.Ordinal);

    // ================================================================== reading a torso's colour from pixels

    /// <summary>A torso read from pixels: its family, mean colour in it, its share of the non-skin pixels, and how many pixels.</summary>
    internal struct Reading
    {
        public string family;
        public Color colour;
        public float share;
        public int pixels;
        public override string ToString() => pixels == 0 ? "(no pixels)" : $"{family} ({share * 100f:0}% of {pixels} px, #{ColorUtility.ToHtmlStringRGB(colour)})";
    }

    static bool IsBackdrop(Color c) => Mathf.Abs(c.r - Backdrop.r) + Mathf.Abs(c.g - Backdrop.g) + Mathf.Abs(c.b - Backdrop.b) < .45f;

    /// <summary>The colour of the pixels in <paramref name="rect"/> of <paramref name="shot"/>: the family most non-skin pixels fall in.</summary>
    internal static Reading ReadPixels(Texture2D shot, RectInt rect)
    {
        rect.xMin = Mathf.Clamp(rect.xMin, 0, shot.width - 1);
        rect.yMin = Mathf.Clamp(rect.yMin, 0, shot.height - 1);
        rect.xMax = Mathf.Clamp(rect.xMax, rect.xMin + 1, shot.width);
        rect.yMax = Mathf.Clamp(rect.yMax, rect.yMin + 1, shot.height);
        Color[] pixels = shot.GetPixels(rect.xMin, rect.yMin, rect.width, rect.height);
        var all = new Dictionary<string, (int n, Color sum)>(StringComparer.Ordinal);
        var cloth = new Dictionary<string, (int n, Color sum)>(StringComparer.Ordinal);
        int body = 0, skin = 0;
        foreach (Color c in pixels)
        {
            if (IsBackdrop(c)) continue;
            body++;
            string family = NpcLookColours.Family(c);
            Add(all, family, c);
            if (NpcLookColours.LooksLikeSkin(c)) { skin++; continue; }
            Add(cloth, family, c);
        }
        // Mostly skin-coloured (a beige or tan top): all of it counts.
        Dictionary<string, (int n, Color sum)> use = body - skin >= .3f * body ? cloth : all;
        int total = use.Values.Sum(v => v.n);
        if (total == 0) return new Reading { family = "", colour = Color.clear, share = 0f, pixels = 0 };
        var top = use.OrderByDescending(kv => kv.Value.n).First();
        return new Reading { family = top.Key, colour = top.Value.sum / top.Value.n, share = top.Value.n / (float)total, pixels = total };

        static void Add(Dictionary<string, (int n, Color sum)> d, string k, Color c)
        {
            d.TryGetValue(k, out var v);
            d[k] = (v.n + 1, v.sum + c);
        }
    }

    // The torso band in the camera's pixels: from 35% to 78% of the way from the hips to the neck (under the shoulders and the
    // arms, over the belt), a fifth of that length either side of the spine.
    internal static RectInt TorsoRect(Camera camera, Vector3 hips, Vector3 neck, int width, int height)
    {
        Vector3 axis = neck - hips;
        Vector3 low = hips + axis * .35f, high = hips + axis * .78f;
        Vector3 side = camera.transform.right * (axis.magnitude * .2f);
        var points = new[] { low - side, low + side, high - side, high + side };
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        foreach (Vector3 p in points)
        {
            Vector3 v = camera.WorldToViewportPoint(p);
            xMin = Mathf.Min(xMin, v.x); xMax = Mathf.Max(xMax, v.x);
            yMin = Mathf.Min(yMin, v.y); yMax = Mathf.Max(yMax, v.y);
        }
        return new RectInt(Mathf.FloorToInt(xMin * width), Mathf.FloorToInt(yMin * height),
                           Mathf.Max(1, Mathf.CeilToInt((xMax - xMin) * width)), Mathf.Max(1, Mathf.CeilToInt((yMax - yMin) * height)));
    }

    // ================================================================== Colours 1: measure every look's colour

    [MenuItem(MenuMeasure)]
    static void MeasureMenu()
    {
        var run = new Run("Colours 1 - Measure every look's colour");
        try
        {
            RequireStopped();
            List<NpcLookColours.Entry> entries = Measure(run);
            if (entries.Count == 0) throw new InvalidOperationException("Nothing to measure: no look is built (NPC looks 1) and the Customer prefab has no outfits.");
            WriteTable(run, entries);
            Finish(run, "colours-measure", true, $"{entries.Count} looks and palettes measured into {TablePath}; {Spread(entries)}");
        }
        catch (Exception e)
        {
            run.Line("REFUSED: " + e.Message);
            Finish(run, "colours-measure", false, e.Message);
        }
    }

    // How the measured bodies spread over the families (the report's line).
    static string Spread(List<NpcLookColours.Entry> entries) =>
        string.Join(", ", entries.GroupBy(e => e.family).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}"));

    static List<NpcLookColours.Entry> Measure(Run run)
    {
        var entries = new List<NpcLookColours.Entry>();
        var cells = new List<(Texture2D shot, Color read, string label)>();
        PolygonNpcVisual owner = OwnerVisual();
        IReadOnlyList<Material> alternates = owner != null ? owner.PaletteAlternates : Array.Empty<Material>();
        List<GameObject> looks = DealtLooks();
        run.Line($"Looks: {looks.Count} ({string.Join(", ", looks.Select(l => l.name))}).");
        run.Line($"Palette alternates on the Customer prefab: {alternates.Count(m => m != null)} ({string.Join(", ", alternates.Where(m => m != null).Select(m => m.name))}); " +
                 $"Palette Base '{(owner != null ? owner.PaletteBase : "")}'.");
        var preview = new PreviewRenderUtility();
        try
        {
            Studio(preview);
            foreach (GameObject look in looks)
            {
                HashSet<string> drawnWith = MaterialsOf(look);
                var options = new List<Material> { null };
                foreach (Material alternate in alternates)
                    if (alternate != null && owner != null && drawnWith.Contains(owner.BaseOf(alternate))) options.Add(alternate);
                foreach (Material palette in options)
                {
                    GameObject body = preview.InstantiatePrefabInScene(look);
                    try
                    {
                        if (palette != null) Recolour(body, owner.BaseOf(palette), palette);
                        Transform hips = Bone(body.transform, "Hips"), neck = Bone(body.transform, "Neck");
                        Reading read = Shoot(preview, body, hips, neck, out Texture2D shot);
                        string paletteName = palette != null ? palette.name : "";
                        entries.Add(new NpcLookColours.Entry { look = look.name, palette = paletteName, family = read.family, colour = read.colour, share = read.share });
                        cells.Add((shot, read.colour, look.name + (paletteName.Length > 0 ? " / " + paletteName : "")));
                        run.Line($"  {look.name}{(paletteName.Length > 0 ? " / " + paletteName : "")}: {read}{(hips == null || neck == null ? "  (no Hips/Neck bone: the torso taken from the body's height)" : "")}");
                    }
                    finally { Object.DestroyImmediate(body); }
                }
            }
            MeasureOwnOutfits(run, preview, entries, cells);
            string sheet = Path.Combine(LogRoot, "colours-sheet-" + Stamp() + ".png");
            WriteSheet(sheet, cells);
            run.Line($"The sheet: {sheet} (each body over the colour read from its torso; in the order above).");
        }
        finally
        {
            preview.Cleanup();
            foreach (var c in cells) if (c.shot != null) Object.DestroyImmediate(c.shot);
        }
        return entries;
    }

    // The actor's own CC0 body in each of its outfits (the share of people who keep it), as "CC0/<label>".
    static void MeasureOwnOutfits(Run run, PreviewRenderUtility preview, List<NpcLookColours.Entry> entries, List<(Texture2D, Color, string)> cells)
    {
        GameObject customer = AssetDatabase.LoadAssetAtPath<GameObject>(OwnerPrefabs[0]);
        NpcVisualVariants outfitsAsset = customer != null ? customer.GetComponent<NpcVisualVariants>() : null;
        if (outfitsAsset == null || outfitsAsset.AppearanceCount == 0) { run.Line("  The Customer prefab has no CC0 outfits: none measured."); return; }
        for (int i = 0; i < outfitsAsset.AppearanceCount; i++)
        {
            string label = outfitsAsset.LabelOf(i);
            if (string.IsNullOrEmpty(label)) continue;
            GameObject body = preview.InstantiatePrefabInScene(customer);
            try
            {
                // Only the bodies: no bubble, no rings, no props.
                foreach (Renderer r in body.GetComponentsInChildren<Renderer>(true))
                    if (!(r is SkinnedMeshRenderer)) r.enabled = false;
                NpcVisualVariants outfits = body.GetComponent<NpcVisualVariants>();
                if (outfits == null || !outfits.ApplyAppearance(i) || outfits.ActiveAppearance != i)
                {
                    run.Line($"  CC0/{label}: not shown (kept for someone, or its renderers are missing): skipped.");
                    continue;
                }
                Transform hips = Bone(body.transform, "Hips"), neck = Bone(body.transform, "Neck");
                Reading read = Shoot(preview, body, hips, neck, out Texture2D shot);
                entries.Add(new NpcLookColours.Entry { look = "CC0/" + label, palette = "", family = read.family, colour = read.colour, share = read.share });
                cells.Add((shot, read.colour, "CC0/" + label));
                run.Line($"  CC0/{label}: {read}");
            }
            finally { Object.DestroyImmediate(body); }
        }
    }

    // A plain, evenly lit studio: the backdrop colour behind, a soft key light from the camera's side, ambient fill.
    static void Studio(PreviewRenderUtility preview)
    {
        preview.camera.fieldOfView = 24f;
        preview.camera.clearFlags = CameraClearFlags.SolidColor;
        preview.camera.backgroundColor = Backdrop;
        preview.camera.allowMSAA = false;
        preview.lights[0].intensity = 1.0f;
        preview.lights[0].color = Color.white;
        preview.lights[0].transform.rotation = Quaternion.Euler(20f, 15f, 0f);
        preview.lights[1].intensity = .35f;
        preview.lights[1].color = Color.white;
        preview.ambientColor = new Color(.45f, .45f, .45f);
    }

    // The body (facing the camera) front on, framed whole; its torso read from the shot. The shot is the caller's to destroy.
    static Reading Shoot(PreviewRenderUtility preview, GameObject body, Transform hips, Transform neck, out Texture2D shot)
    {
        body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
        bool any = false;
        Bounds b = default;
        foreach (SkinnedMeshRenderer r in body.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!r.enabled || r.sharedMesh == null) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) b = new Bounds(new Vector3(0f, .95f, 0f), new Vector3(.6f, 1.9f, .4f));
        float reach = b.extents.y / Mathf.Tan(preview.camera.fieldOfView * .5f * Mathf.Deg2Rad) * 1.08f + b.extents.z;
        preview.camera.transform.position = b.center + new Vector3(0f, 0f, -reach);
        preview.camera.transform.LookAt(b.center);
        preview.camera.nearClipPlane = .05f;
        preview.camera.farClipPlane = reach * 3f;
        preview.camera.aspect = 1f;
        Vector3 hipsAt = hips != null ? hips.position : new Vector3(b.center.x, b.min.y + b.size.y * .53f, b.center.z);
        Vector3 neckAt = neck != null ? neck.position : new Vector3(b.center.x, b.min.y + b.size.y * .83f, b.center.z);
        preview.BeginStaticPreview(new Rect(0, 0, Cell, Cell));
        preview.Render(true);
        Texture rendered = preview.EndStaticPreview();
        shot = rendered as Texture2D;
        if (shot == null)
        {
            if (rendered != null) Object.DestroyImmediate(rendered);
            shot = new Texture2D(Cell, Cell, TextureFormat.RGB24, false);
            return new Reading { family = "", colour = Color.clear };
        }
        RectInt torso = TorsoRect(preview.camera, hipsAt, neckAt, shot.width, shot.height);
        return ReadPixels(shot, torso);
    }

    // The alternate in place of its base atlas on every part drawn with it (as PolygonNpcVisual.Recolour does in play).
    static void Recolour(GameObject body, string baseName, Material alternate)
    {
        foreach (SkinnedMeshRenderer r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int m = 0; m < mats.Length; m++)
                if (mats[m] != null && mats[m].name == baseName) { mats[m] = alternate; changed = true; }
            if (changed) r.sharedMaterials = mats;
        }
    }

    // Each shot, in rows of eight, over a bar of the colour read from it.
    static void WriteSheet(string path, List<(Texture2D shot, Color read, string label)> cells)
    {
        if (cells.Count == 0) return;
        const int perRow = 8;
        int rows = (cells.Count + perRow - 1) / perRow;
        int h = Cell + Bar;
        var sheet = new Texture2D(Cell * Mathf.Min(perRow, cells.Count), h * rows, TextureFormat.RGB24, false);
        try
        {
            var fill = new Color[sheet.width * sheet.height];
            for (int i = 0; i < fill.Length; i++) fill[i] = Color.white;
            sheet.SetPixels(fill);
            for (int i = 0; i < cells.Count; i++)
            {
                int x0 = (i % perRow) * Cell, y0 = (rows - 1 - i / perRow) * h;
                Texture2D shot = cells[i].shot;
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                        sheet.SetPixel(x0 + x, y0 + Bar + y, shot != null ? shot.GetPixel(x * shot.width / Cell, y * shot.height / Cell) : Color.grey);
                for (int y = 0; y < Bar - 2; y++)
                    for (int x = 2; x < Cell - 2; x++)
                        sheet.SetPixel(x0 + x, y0 + y + 1, cells[i].read.a > 0f ? cells[i].read : Color.black);
            }
            sheet.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, sheet.EncodeToPNG());
        }
        finally { Object.DestroyImmediate(sheet); }
    }

    // The table, written (or rewritten in place: the same asset, so nothing that refers to it breaks).
    static void WriteTable(Run run, List<NpcLookColours.Entry> entries)
    {
        EnsureFolder(Path.GetDirectoryName(TablePath).Replace('\\', '/'));
        var table = AssetDatabase.LoadAssetAtPath<NpcLookColours>(TablePath);
        bool fresh = table == null;
        if (fresh) table = ScriptableObject.CreateInstance<NpcLookColours>();
        table.entries = entries.ToArray();
        table.measured = $"Colours 1, {DateTime.Now:yyyy-MM-dd HH:mm}: {entries.Count} looks and palettes, read from the torso's pixels in a plain studio.";
        if (fresh) AssetDatabase.CreateAsset(table, TablePath);
        else EditorUtility.SetDirty(table);
        AssetDatabase.SaveAssets();
        NpcLookColours.Reload();
        run.Line($"{(fresh ? "Wrote" : "Rewrote")} {TablePath}: {entries.Count} entries. The dealing reads it from the next Play.");
        var families = entries.GroupBy(e => e.family).OrderByDescending(g => g.Count()).ToList();
        run.Line("By colour: " + string.Join("; ", families.Select(g => $"{g.Key} x{g.Count()} ({string.Join(", ", g.Select(e => e.look + (e.palette.Length > 0 ? "/" + e.palette : "")))})")));
        if (families.Count < 4)
            run.Line($"NOTE: only {families.Count} colours among the looks: with fewer than four, ten people can't all be dealt at most three to a colour (Colours 2 adds three).");
    }

    [MenuItem(MenuForget)]
    static void ForgetMenu()
    {
        var run = new Run("Colours 1 - Undo: forget the colours");
        try
        {
            RequireStopped();
            if (AssetDatabase.LoadAssetAtPath<NpcLookColours>(TablePath) == null)
            {
                run.Line($"{TablePath} isn't there: nothing to forget; the looks are dealt as before.");
                Finish(run, "colours-forget", true, "already without the table");
                return;
            }
            AssetDatabase.DeleteAsset(TablePath);
            NpcLookColours.Reload();
            run.Line($"Deleted {TablePath}: the looks are dealt as before Round 5 (the look fewest wear, then its palette).");
            Finish(run, "colours-forget", true, "the colour table deleted");
        }
        catch (Exception e) { run.Line("REFUSED: " + e.Message); Finish(run, "colours-forget", false, e.Message); }
    }

    // ================================================================== Colours 2: three more recolours

    [MenuItem(MenuRecolour)]
    static void RecolourMenu()
    {
        var run = new Run("Colours 2 - Three more recolours: navy, forest, mustard");
        try
        {
            RequireStopped();
            Material atlas = BaseAtlas(run, out GameObject sample);
            List<Material> made = MakeRecolours(run, atlas);
            AddAlternates(run, made);
            if (sample != null) LineUp(run, sample, atlas.name, made);
            List<NpcLookColours.Entry> entries = Measure(run);
            WriteTable(run, entries);
            run.Line("The gate (as Wave 2 6a's): look at the line-up. A recolour that turns skin or hair an odd colour: Colours 2 - Undo takes all " +
                     "three off; or remove that one from Palette Alternates on both prefabs and run Colours 1 again.");
            Finish(run, "colours-recolour", true, $"{made.Count} recolours of {atlas.name} on the Customer and Patron prefabs; colours measured again ({Spread(entries)})");
        }
        catch (Exception e) { run.Line("REFUSED: " + e.Message); Finish(run, "colours-recolour", false, e.Message); }
    }

    // The atlas to recolour: Palette Base on the Customer prefab (the pack's alternates recolour it), else the material most
    // looks are drawn with. And a sample look drawn with it, for the line-up.
    static Material BaseAtlas(Run run, out GameObject sample)
    {
        sample = null;
        PolygonNpcVisual owner = OwnerVisual();
        if (owner == null) throw new InvalidOperationException($"{OwnerPrefabs[0]} has no PolygonNpcVisual (NPC looks 3 gives it one).");
        List<GameObject> looks = DealtLooks();
        var count = new Dictionary<string, (int n, Material material, GameObject look)>(StringComparer.Ordinal);
        foreach (GameObject look in looks)
            foreach (Material m in look.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct())
            {
                count.TryGetValue(m.name, out var c);
                count[m.name] = (c.n + 1, m, c.look != null ? c.look : look);
            }
        if (count.Count == 0) throw new InvalidOperationException("No look is built (NPC looks 1): nothing to recolour.");
        string name = owner.PaletteBase;
        if (string.IsNullOrEmpty(name) || !count.ContainsKey(name)) name = count.OrderByDescending(kv => kv.Value.n).First().Key;
        var chosen = count[name];
        sample = chosen.look;
        run.Line($"The looks' materials: {string.Join(", ", count.OrderByDescending(kv => kv.Value.n).Select(kv => $"{kv.Key} x{kv.Value.n}"))}.");
        run.Line($"The atlas to recolour: {name}, on {chosen.n} of {looks.Count} looks ({(name == owner.PaletteBase ? "Palette Base" : "the most used")}).");
        return chosen.material;
    }

    // The atlas's texture, read through a blit (it needn't be readable), its red turned three ways; three textures and three
    // materials (copies of the atlas's material with the new texture) in the palettes folder. Made once: a rerun reuses them.
    static List<Material> MakeRecolours(Run run, Material atlas)
    {
        string[] slots = AlbedoSlots(atlas, out Texture source);
        if (source == null) throw new InvalidOperationException($"{atlas.name} has no colour texture to recolour (shader {atlas.shader.name}).");
        EnsureFolder(PalettesFolder);
        bool srgb = GraphicsFormatUtility.IsSRGBFormat(source.graphicsFormat);
        Color32[] pixels = null;
        int w = source.width, h = source.height;
        var made = new List<Material>();
        foreach (var r in Recolours)
        {
            string stem = $"{PalettesFolder}/{atlas.name}__{r.label}";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(stem + ".mat");
            if (existing != null) { made.Add(existing); run.Line($"{existing.name}: already made; kept."); continue; }
            if (pixels == null) pixels = ReadTexture(source, srgb);
            var shifted = (Color32[])pixels.Clone();
            int changed = 0;
            for (int i = 0; i < shifted.Length; i++)
            {
                if (!IsRed(shifted[i])) continue;
                shifted[i] = Shift(shifted[i], r.hue, r.sat, r.val);
                changed++;
            }
            if (changed == 0) throw new InvalidOperationException($"{source.name} has no red to recolour: nothing made (the colours may come from another atlas; see Colours 1).");
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb);
            try
            {
                texture.SetPixels32(shifted);
                texture.Apply();
                File.WriteAllBytes(FullPath(stem + ".png"), texture.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(texture); }
            AssetDatabase.ImportAsset(stem + ".png", ImportAssetOptions.ForceSynchronousImport);
            CopyImport(source, stem + ".png");
            var copy = AssetDatabase.LoadAssetAtPath<Texture2D>(stem + ".png");
            if (copy == null) throw new InvalidOperationException($"{stem}.png didn't import.");
            var material = new Material(atlas);
            foreach (string slot in slots) material.SetTexture(slot, copy);
            AssetDatabase.CreateAsset(material, stem + ".mat");
            made.Add(AssetDatabase.LoadAssetAtPath<Material>(stem + ".mat"));
            run.Line($"{atlas.name}__{r.label}: {changed} of {shifted.Length} texels of red turned to hue {r.hue:0} (saturation x{r.sat:0.00}, value x{r.val:0.00}); {stem}.png and .mat.");
        }
        AssetDatabase.SaveAssets();
        return made;
    }

    // The texture slots that hold the atlas's colour texture (the main one, and any other slot showing the same texture).
    static string[] AlbedoSlots(Material material, out Texture source)
    {
        source = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
        if (source == null) source = material.mainTexture;
        if (source == null)
            foreach (string slot in material.GetTexturePropertyNames())
            {
                string s = slot.ToLowerInvariant();
                if (s.Contains("normal") || s.Contains("bump") || s.Contains("emiss") || s.Contains("mask") || s.Contains("metal")
                    || s.Contains("occlu") || s.Contains("rough") || s.Contains("spec") || s.Contains("detail")) continue;
                Texture t = material.GetTexture(slot);
                if (t != null) { source = t; break; }
            }
        if (source == null) return Array.Empty<string>();
        Texture found = source;
        return material.GetTexturePropertyNames().Where(slot => material.GetTexture(slot) == found).ToArray();
    }

    static Color32[] ReadTexture(Texture source, bool srgb)
    {
        int w = source.width, h = source.height;
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
        RenderTexture previous = RenderTexture.active;
        var copy = new Texture2D(w, h, TextureFormat.RGBA32, false, !srgb);
        try
        {
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            copy.Apply();
            return copy.GetPixels32();
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(copy);
        }
    }

    // The red the café wears: hue 340-14 degrees, saturated and not too dark (an auburn hair is browner and darker: left).
    static bool IsRed(Color32 c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        float deg = h * 360f;
        return (deg >= 340f || deg <= 14f) && s >= .5f && v >= .3f;
    }

    static Color32 Shift(Color32 c, float hue, float sat, float val)
    {
        Color.RGBToHSV(c, out _, out float s, out float v);
        Color o = Color.HSVToRGB(hue / 360f, Mathf.Clamp01(s * sat), Mathf.Clamp01(v * val));
        return new Color32((byte)Mathf.RoundToInt(o.r * 255f), (byte)Mathf.RoundToInt(o.g * 255f), (byte)Mathf.RoundToInt(o.b * 255f), c.a);
    }

    // The new texture imported as the atlas is (its colour space, filtering, size, compression).
    static void CopyImport(Texture source, string path)
    {
        var to = AssetImporter.GetAtPath(path) as TextureImporter;
        if (to == null) return;
        if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(source)) is TextureImporter from)
        {
            to.sRGBTexture = from.sRGBTexture;
            to.mipmapEnabled = from.mipmapEnabled;
            to.filterMode = from.filterMode;
            to.wrapMode = from.wrapMode;
            to.anisoLevel = from.anisoLevel;
            to.maxTextureSize = from.maxTextureSize;
            to.textureCompression = from.textureCompression;
            to.alphaSource = from.alphaSource;
        }
        to.SaveAndReimport();
    }

    // The recolours after the pack's own alternates on both prefabs, each once.
    static void AddAlternates(Run run, List<Material> made)
    {
        foreach (string path in OwnerPrefabs)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                PolygonNpcVisual visual = root.GetComponent<PolygonNpcVisual>();
                if (visual == null) { run.Line($"{path}: no PolygonNpcVisual: skipped."); continue; }
                var so = new SerializedObject(visual);
                SerializedProperty list = so.FindProperty("paletteAlternates");
                var now = new List<Material>();
                for (int i = 0; i < list.arraySize; i++) now.Add(list.GetArrayElementAtIndex(i).objectReferenceValue as Material);
                List<Material> add = made.Where(m => m != null && !now.Contains(m)).ToList();
                if (add.Count == 0) { run.Line($"{Path.GetFileNameWithoutExtension(path)}: the recolours are on it already."); continue; }
                now.AddRange(add);
                list.arraySize = now.Count;
                for (int i = 0; i < now.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = now[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                run.Line($"{Path.GetFileNameWithoutExtension(path)}: Palette Alternates now {now.Count}: {string.Join(", ", now.Where(m => m != null).Select(m => m.name))}.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
    }

    // One body per colouring (its own first), whole and head-and-shoulders: the gate's photo.
    static void LineUp(Run run, GameObject sample, string atlasName, List<Material> made)
    {
        var preview = new PreviewRenderUtility();
        var cells = new List<(Texture2D shot, Color read, string label)>();
        try
        {
            Studio(preview);
            preview.camera.backgroundColor = new Color(.80f, .82f, .85f);
            var colourings = new List<Material> { null };
            colourings.AddRange(made);
            foreach (Material palette in colourings)
                for (int half = 0; half < 2; half++)
                {
                    GameObject body = preview.InstantiatePrefabInScene(sample);
                    try
                    {
                        if (palette != null) Recolour(body, atlasName, palette);
                        body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
                        Bounds b = new Bounds(new Vector3(0f, .9f, 0f), new Vector3(.6f, 1.8f, .4f));
                        foreach (Renderer r in body.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                        Vector3 aim = half == 0 ? b.center : new Vector3(b.center.x, b.max.y - .25f, b.center.z);
                        float reach = half == 0 ? b.extents.y / Mathf.Tan(preview.camera.fieldOfView * .5f * Mathf.Deg2Rad) * 1.1f : .9f / Mathf.Tan(preview.camera.fieldOfView * .5f * Mathf.Deg2Rad) * .5f;
                        preview.camera.transform.position = aim + new Vector3(0f, .05f, -reach);
                        preview.camera.transform.LookAt(aim);
                        preview.camera.farClipPlane = reach * 3f;
                        preview.camera.aspect = 1f;
                        preview.BeginStaticPreview(new Rect(0, 0, Cell, Cell));
                        preview.Render(true);
                        var shot = preview.EndStaticPreview() as Texture2D;
                        cells.Add((shot, palette != null ? Color.white : Color.grey, palette != null ? palette.name : atlasName));
                    }
                    finally { Object.DestroyImmediate(body); }
                }
            string path = Path.Combine(LogRoot, "recolours-lineup-" + Stamp() + ".png");
            WriteSheet(path, cells);
            run.Line($"Line-up: {path} (pairs, whole body then head and shoulders: {sample.name} as drawn, then {string.Join(", ", made.Select(m => m.name))}).");
        }
        finally
        {
            preview.Cleanup();
            foreach (var c in cells) if (c.shot != null) Object.DestroyImmediate(c.shot);
        }
    }

    [MenuItem(MenuRecolourUndo)]
    static void RecolourUndoMenu()
    {
        var run = new Run("Colours 2 - Undo: the three recolours off");
        try
        {
            RequireStopped();
            int removed = 0;
            foreach (string path in OwnerPrefabs)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    PolygonNpcVisual visual = root.GetComponent<PolygonNpcVisual>();
                    if (visual == null) continue;
                    var so = new SerializedObject(visual);
                    SerializedProperty list = so.FindProperty("paletteAlternates");
                    var keep = new List<Material>();
                    for (int i = 0; i < list.arraySize; i++)
                    {
                        var m = list.GetArrayElementAtIndex(i).objectReferenceValue as Material;
                        if (m != null && IsOurs(m)) { removed++; continue; }
                        keep.Add(m);
                    }
                    if (keep.Count == list.arraySize) { run.Line($"{Path.GetFileNameWithoutExtension(path)}: no recolours on it."); continue; }
                    list.arraySize = keep.Count;
                    for (int i = 0; i < keep.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = keep[i];
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    run.Line($"{Path.GetFileNameWithoutExtension(path)}: Palette Alternates back to {keep.Count}.");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            int deleted = 0;
            if (AssetDatabase.IsValidFolder(PalettesFolder))
                foreach (string guid in AssetDatabase.FindAssets("", new[] { PalettesFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string file = Path.GetFileNameWithoutExtension(path);
                    if (Recolours.Any(r => file.EndsWith("__" + r.label, StringComparison.Ordinal)) && AssetDatabase.DeleteAsset(path)) deleted++;
                }
            AssetDatabase.SaveAssets();
            run.Line($"{deleted} recolour file(s) deleted from {PalettesFolder}.");
            // The table without the palettes that are gone.
            var table = AssetDatabase.LoadAssetAtPath<NpcLookColours>(TablePath);
            if (table != null && table.entries != null)
            {
                int before = table.entries.Length;
                table.entries = table.entries.Where(e => e != null && !Recolours.Any(r => (e.palette ?? "").EndsWith("__" + r.label, StringComparison.Ordinal))).ToArray();
                EditorUtility.SetDirty(table);
                AssetDatabase.SaveAssets();
                NpcLookColours.Reload();
                run.Line($"The colour table: {before} -> {table.entries.Length} entries.");
            }
            Finish(run, "colours-recolour-undo", true, $"{removed} recolour(s) off the prefabs, {deleted} file(s) deleted");
        }
        catch (Exception e) { run.Line("REFUSED: " + e.Message); Finish(run, "colours-recolour-undo", false, e.Message); }
    }

    static bool IsOurs(Material m)
    {
        string path = AssetDatabase.GetAssetPath(m);
        return path.StartsWith(PalettesFolder + "/", StringComparison.Ordinal) && Recolours.Any(r => m.name.EndsWith("__" + r.label, StringComparison.Ordinal));
    }

    // ================================================================== Colours 3: a second body, what the kit has

    [MenuItem(MenuBodies)]
    static void BodiesMenu()
    {
        var run = new Run("Colours 3 - A second body: what the kit has");
        try
        {
            RequireStopped();
            var dealt = new HashSet<string>(PolygonNpcSetup.AllLooks, StringComparer.Ordinal);
            // Other rigs: the Quaternius packs' models (today's café people are the ModularMen rig).
            string[] rigs = AssetDatabase.FindAssets("t:Model", new[] { "Assets/ThirdParty" }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.IndexOf("Quaternius", StringComparison.OrdinalIgnoreCase) >= 0 && p.IndexOf("Animation", StringComparison.OrdinalIgnoreCase) < 0)
                .OrderBy(p => p, StringComparer.Ordinal).ToArray();
            run.Line($"Rigs under Assets/ThirdParty (Quaternius): {rigs.Length}");
            foreach (string p in rigs.Take(40)) run.Line("  " + p + (p == AceBodySteps.RigModel ? "   <- the café people's rig today" : ""));
            // The city characters not dealt yet (Synty, gitignored: only on his Mac).
            var unused = new List<string>();
            if (AssetDatabase.IsValidFolder("Assets/Synty"))
                foreach (string p in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Synty" }).Select(AssetDatabase.GUIDToAssetPath))
                {
                    string n = Path.GetFileNameWithoutExtension(p);
                    if ((n.StartsWith("Character_", StringComparison.Ordinal) || n.StartsWith("SM_Chr_", StringComparison.Ordinal) || n.StartsWith("SM_Gen_Chr_", StringComparison.Ordinal))
                        && !dealt.Contains(n)) unused.Add(p);
                }
            run.Line($"City characters in Assets/Synty not dealt to anyone: {unused.Count}");
            foreach (string p in unused.OrderBy(p => p, StringComparer.Ordinal).Take(80)) run.Line("  " + p);
            // The Sidekick kit (Ace's body): its body-shape blend shapes, if any.
            GameObject ace = AssetDatabase.LoadAssetAtPath<GameObject>(AceSidekickStepsPrefab);
            if (ace == null) run.Line($"The Sidekick kit: {AceSidekickStepsPrefab} isn't in this project.");
            else
            {
                var shapes = new SortedSet<string>(StringComparer.Ordinal);
                foreach (SkinnedMeshRenderer r in ace.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (r.sharedMesh != null)
                        for (int i = 0; i < r.sharedMesh.blendShapeCount; i++)
                        {
                            string n = r.sharedMesh.GetBlendShapeName(i);
                            string low = n.ToLowerInvariant();
                            if (low.Contains("heavy") || low.Contains("skinny") || low.Contains("buff") || low.Contains("feminine") || low.Contains("masculine")
                                || low.Contains("body") || low.Contains("size")) shapes.Add(n);
                        }
                run.Line($"The Sidekick kit (Ace's body, {AceSidekickStepsPrefab}): {shapes.Count} body-shape blend shapes" +
                         (shapes.Count > 0 ? ": " + string.Join(", ", shapes.Take(24)) : "") + ".");
            }
            run.Line("What a second body needs (not done here): a rig the city looks bind to (PolygonNpcVisual copies the Quaternius rig's 20 " +
                     "bones), its sit clips fitted (NpcSitData), and the café's dealing to give it a share. Pick one from the lists above.");
            Finish(run, "bodies-survey", true, $"{rigs.Length} rig(s), {unused.Count} city character(s) not dealt; nothing changed");
        }
        catch (Exception e) { run.Line("REFUSED: " + e.Message); Finish(run, "bodies-survey", false, e.Message); }
    }

    const string AceSidekickStepsPrefab = "Assets/Synty/SidekickCharacters/Characters/Ace/Ace.prefab";

    // ================================================================== People 1 and 2: one scale

    // A height measured, and what it says about the people the world is built for.
    sealed class Height
    {
        public string what;
        public float metres;        // the people's height this says
        public string how;
    }

    [MenuItem(MenuScale)]
    static void ScaleMenu()
    {
        var run = new Run("People 1 - One scale: measure the eye, the café people and the street walkers");
        try
        {
            RequireStopped();
            if (SceneManager.GetActiveScene().path != Playtest4Shared.ScenePath)
                throw new InvalidOperationException($"Open the café scene ({Playtest4Shared.ScenePath}) first.");
            List<Height> heights = MeasureHeights(run, out float cafeScale, out float cafeHeight, out float streetHeight);
            if (heights.Count < 3) throw new InvalidOperationException("Fewer than three heights could be measured: see the report.");
            float median = Median(heights.Select(h => h.metres));
            Height odd = heights.OrderByDescending(h => Mathf.Abs(h.metres - median)).First();
            run.Line("");
            run.Line($"The people these say: {string.Join("; ", heights.Select(h => $"{h.what} {F(h.metres)} m"))}. Median {F(median)} m.");
            run.Line($"The odd one: {odd.what} ({F(odd.metres)} m, {F((odd.metres / median - 1f) * 100f, "+0;-0")}% from the median).");
            // The fix that matches: the café people (and Ace, sized to them) to the median, and the stools' lift at that scale.
            float scaleTo = cafeHeight > 1f ? cafeScale * median / cafeHeight : cafeScale;
            float lift = LiftFor(scaleTo);
            run.Line($"If the café people are the odd one: People 2 sets the Customer and Patron prefabs' scale {F(cafeScale, "0.000")} -> {F(scaleTo, "0.000")} " +
                     $"({F(cafeHeight)} m -> {F(median)} m) and every raised stool's Max Lift to {F(lift, "0.000")} m; then Night > Ace's body 4 again (Ace is sized to the café people).");
            WriteScalePlan(scaleTo, median, odd.what);
            Finish(run, "scale-measure", true, $"the odd one: {odd.what} at {F(odd.metres)} m against {F(median)} m; nothing changed");
        }
        catch (Exception e) { run.Line("REFUSED: " + e.Message); Finish(run, "scale-measure", false, e.Message); }
    }

    static float Median(IEnumerable<float> values)
    {
        float[] v = values.OrderBy(x => x).ToArray();
        if (v.Length == 0) return 0f;
        return v.Length % 2 == 1 ? v[v.Length / 2] : (v[v.Length / 2 - 1] + v[v.Length / 2]) * .5f;
    }

    // The lift a raised seat needs for a body at this scale (RepairBarSeats' sum: the 0.745 m seat, the clip's hips 0.494 over
    // its root and 0.085 over the seat at scale 1), and 2.5 cm to spare, as 0.32 spares it at 1.1.
    internal static float LiftFor(float scale) => .745f + .085f * scale - .494f * scale + .025f;

    static List<Height> MeasureHeights(Run run, out float cafeScale, out float cafeHeight, out float streetHeight)
    {
        var heights = new List<Height>();
        cafeHeight = streetHeight = 0f;
        cafeScale = AceBodySteps.CafePeopleScale();
        // The eye: first person (CafeViewMode's Eye Height): the people whose eyes are there.
        CafeViewMode view = Object.FindAnyObjectByType<CafeViewMode>(FindObjectsInactive.Include);
        if (view != null)
        {
            heights.Add(new Height { what = "the first-person eye", metres = view.eyeHeight / EyeShare, how = $"eye {F(view.eyeHeight)} m / {EyeShare}" });
            run.Line($"The first-person eye: {F(view.eyeHeight)} m (CafeViewMode.eyeHeight): a body {F(view.eyeHeight / EyeShare)} m tall has its eyes there.");
        }
        else run.Line("No CafeViewMode in the scene: the eye isn't measured.");
        // Ace's body (the Sidekick, sized to the café people by Ace's body 4).
        AceBody ace = Object.FindAnyObjectByType<AceBody>(FindObjectsInactive.Include);
        if (ace != null && ace.sidekickHeight > .5f)
        {
            heights.Add(new Height { what = "Ace's body", metres = ace.sidekickHeight, how = "AceBody.sidekickHeight" });
            run.Line($"Ace's body: {F(ace.sidekickHeight)} m standing (AceBody.sidekickHeight; Ace's body 4 sizes it to the café people).");
        }
        else run.Line("Ace's body: no Sidekick height in the scene (Ace's body 4 not run): not measured.");
        // The café people and the street walkers: the same looks on the café rig at each one's scale, standing.
        GameObject rig = AssetDatabase.LoadAssetAtPath<GameObject>(AceBodySteps.RigModel);
        AnimationClip idle = AssetDatabase.LoadAllAssetsAtPath(AceBodySteps.RigModel).OfType<AnimationClip>().FirstOrDefault(c => c.name == AceBodySteps.IdleName);
        var probes = new[] { AceBodySteps.Look, "Character_Female_Coat" }
            .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(PolygonNpcSetup.LookPath(n))).Where(l => l != null).ToArray();
        var walkers = Object.FindObjectsByType<PolygonNpcVisual>(FindObjectsInactive.Include)
            .Where(v => v != null && v.GetComponent<CustomerBrain>() == null && v.GetComponent<PatronBrain>() == null && v.GetComponent<AceBody>() == null
                        && v.gameObject.scene.IsValid()).ToList();
        float streetScale = walkers.Count > 0 ? Median(walkers.Select(v => v.transform.lossyScale.y)) : 0f;
        run.Line($"The street walkers in the scene: {walkers.Count}, scale {(walkers.Count > 0 ? $"{F(walkers.Min(v => v.transform.lossyScale.y))}-{F(walkers.Max(v => v.transform.lossyScale.y))}, median {F(streetScale)}" : "-")}.");
        if (rig != null && idle != null && probes.Length > 0)
        {
            float cafe = 0f, street = 0f;
            foreach (GameObject look in probes)
            {
                float hc = AceBodySteps.ProveLook(rig, look, idle, cafeScale, out _, out _);
                float hs = streetScale > .1f ? AceBodySteps.ProveLook(rig, look, idle, streetScale, out _, out _) : 0f;
                run.Line($"  {look.name} standing: {F(hc)} m at the café people's {F(cafeScale)}{(hs > 0f ? $", {F(hs)} m at the street's {F(streetScale)}" : "")}.");
                cafe += hc;
                street += hs;
            }
            cafeHeight = cafe / probes.Length;
            streetHeight = street / probes.Length;
            heights.Add(new Height { what = "the café people", metres = cafeHeight, how = $"scale {F(cafeScale)}" });
            if (streetHeight > .5f) heights.Add(new Height { what = "the street walkers", metres = streetHeight, how = $"scale {F(streetScale)}" });
        }
        else run.Line("The café rig, its idle or the looks (NPC looks 1) are missing: the café people and the walkers aren't measured.");
        // The doors: the café's own (its door frames), as the people they're built for.
        var doors = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)
            .Where(r => r != null && r.name.IndexOf("door", StringComparison.OrdinalIgnoreCase) >= 0 && r.bounds.size.y > 1.6f && r.bounds.size.y < 3f
                        && Mathf.Abs(r.bounds.min.y) < .35f)
            .OrderBy(r => Vector3.Distance(r.bounds.center, view != null ? view.isometricFocus : new Vector3(0f, .6f, 9f))).Take(6).ToList();
        if (doors.Count > 0)
        {
            float door = Median(doors.Select(r => r.bounds.size.y));
            heights.Add(new Height { what = "the café's doors", metres = door / DoorShare, how = $"door {F(door)} m / {DoorShare}" });
            run.Line($"The doors nearest the café: {string.Join(", ", doors.Select(r => $"{r.name} {F(r.bounds.size.y)} m"))}; median {F(door)} m: built for people about {F(door / DoorShare)} m tall.");
        }
        else run.Line("No door found by name near the café: not measured.");
        // For the record: a chair's seat and the stools' lift today.
        TableSeat[] seats = Object.FindObjectsByType<TableSeat>(FindObjectsInactive.Exclude);
        var chairs = seats.Where(s => s.SnapToSeat && s.MaxLift <= 0f).Select(s => s.SeatPose.position.y - s.StandPoint.position.y).ToList();
        var stools = seats.Where(s => s.MaxLift > 0f).ToList();
        if (chairs.Count > 0) run.Line($"Chairs' seats: {F(Median(chairs))} m over the floor (median of {chairs.Count}).");
        if (stools.Count > 0) run.Line($"Raised stools: {stools.Count}, Max Lift {string.Join(", ", stools.Select(s => F(s.MaxLift, "0.000")).Distinct())} (the lift needed at {F(cafeScale)}: {F(LiftFor(cafeScale) - .025f, "0.000")}).");
        return heights;
    }

    // People 1's numbers for People 2 (Logs/NpcLooks/scale-plan.txt): the scale to set and why.
    static string PlanPath => Path.Combine(LogRoot, "scale-plan.txt");
    static void WriteScalePlan(float scale, float height, string odd)
    {
        Directory.CreateDirectory(LogRoot);
        File.WriteAllText(PlanPath, string.Join("\n", F(scale, "0.0000"), F(height, "0.000"), odd));
    }

    // What People 2 changed, for its Undo (Logs/NpcLooks/scale-undo.json).
    [Serializable] sealed class ScaleRecord { public float[] prefabScales = Array.Empty<float>(); public string[] seats = Array.Empty<string>(); public float[] lifts = Array.Empty<float>(); }
    static string RecordPath => Path.Combine(LogRoot, "scale-undo.json");

    [MenuItem(MenuScaleFix)]
    static void ScaleFixMenu()
    {
        var run = new Run("People 2 - One scale: the café people to the street's height");
        try
        {
            RequireStopped();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != Playtest4Shared.ScenePath) throw new InvalidOperationException($"Open the café scene ({Playtest4Shared.ScenePath}) first.");
            if (!File.Exists(PlanPath)) throw new InvalidOperationException("Run People 1 first: it measures and names the scale.");
            string[] plan = File.ReadAllLines(PlanPath);
            if (plan.Length < 3 || !float.TryParse(plan[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float scale) || scale < .7f || scale > 1.3f)
                throw new InvalidOperationException("People 1's plan is unreadable: run People 1 again.");
            if (plan[2] != "the café people")
                throw new InvalidOperationException($"People 1 found {plan[2]} the odd one, not the café people: this step is for the café people. Nothing changed.");
            if (File.Exists(RecordPath)) throw new InvalidOperationException("People 2 has been run already (its record is there): People 2 - Undo first.");
            var record = new ScaleRecord { prefabScales = new float[OwnerPrefabs.Length] };
            for (int i = 0; i < OwnerPrefabs.Length; i++)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(OwnerPrefabs[i]);
                try
                {
                    record.prefabScales[i] = root.transform.localScale.y;
                    root.transform.localScale = Vector3.one * scale;
                    PrefabUtility.SaveAsPrefabAsset(root, OwnerPrefabs[i]);
                    run.Line($"{Path.GetFileNameWithoutExtension(OwnerPrefabs[i])}: scale {F(record.prefabScales[i], "0.000")} -> {F(scale, "0.000")}.");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            float lift = LiftFor(scale);
            var seats = new List<string>();
            var lifts = new List<float>();
            foreach (TableSeat seat in Object.FindObjectsByType<TableSeat>(FindObjectsInactive.Include).Where(s => s.MaxLift > 0f))
            {
                var so = new SerializedObject(seat);
                SerializedProperty p = so.FindProperty("maxLift");
                if (p == null) { run.Line($"{seat.name}: no maxLift field: left."); continue; }
                seats.Add(GlobalObjectId.GetGlobalObjectIdSlow(seat).ToString());
                lifts.Add(p.floatValue);
                Undo.RecordObject(seat, "People 2");
                p.floatValue = lift;
                so.ApplyModifiedProperties();
                run.Line($"{seat.name}: Max Lift {F(lifts[lifts.Count - 1], "0.000")} -> {F(lift, "0.000")}.");
            }
            record.seats = seats.ToArray();
            record.lifts = lifts.ToArray();
            File.WriteAllText(RecordPath, JsonUtility.ToJson(record, true));
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            run.Line(saved ? "Saved the scene." : "NOTE: save the scene by hand.");
            run.Line("Next: Fixit Fidget > Night > Ace's body 4 (Ace sized to the café people again), then Sit 4, Life 4 and Café life.");
            Finish(run, "scale-fix", true, $"the café people at scale {F(scale, "0.000")}, {seats.Count} stool(s) at Max Lift {F(lift, "0.000")}");
        }
        catch (Exception e) { run.Line("REFUSED: " + e.Message); Finish(run, "scale-fix", false, e.Message); }
    }

    [MenuItem(MenuScaleUndo)]
    static void ScaleUndoMenu()
    {
        var run = new Run("People 2 - Undo: the café people's scale and the stools' lift back");
        try
        {
            RequireStopped();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != Playtest4Shared.ScenePath) throw new InvalidOperationException($"Open the café scene ({Playtest4Shared.ScenePath}) first.");
            if (!File.Exists(RecordPath)) { run.Line("No record: People 2 hasn't been run (or was undone)."); Finish(run, "scale-undo", true, "nothing to undo"); return; }
            var record = JsonUtility.FromJson<ScaleRecord>(File.ReadAllText(RecordPath));
            for (int i = 0; i < OwnerPrefabs.Length && i < record.prefabScales.Length; i++)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(OwnerPrefabs[i]);
                try
                {
                    root.transform.localScale = Vector3.one * record.prefabScales[i];
                    PrefabUtility.SaveAsPrefabAsset(root, OwnerPrefabs[i]);
                    run.Line($"{Path.GetFileNameWithoutExtension(OwnerPrefabs[i])}: scale back to {F(record.prefabScales[i], "0.000")}.");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            for (int i = 0; i < record.seats.Length && i < record.lifts.Length; i++)
            {
                if (!GlobalObjectId.TryParse(record.seats[i], out GlobalObjectId id) || !(GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) is TableSeat seat))
                {
                    run.Line($"A stool in the record isn't in the scene now: left ({record.seats[i]}).");
                    continue;
                }
                var so = new SerializedObject(seat);
                Undo.RecordObject(seat, "People 2 - Undo");
                so.FindProperty("maxLift").floatValue = record.lifts[i];
                so.ApplyModifiedProperties();
                run.Line($"{seat.name}: Max Lift back to {F(record.lifts[i], "0.000")}.");
            }
            File.Delete(RecordPath);
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            run.Line(saved ? "Saved the scene." : "NOTE: save the scene by hand.");
            run.Line("Next: Fixit Fidget > Night > Ace's body 4 again (Ace sized to the café people).");
            Finish(run, "scale-undo", true, "the café people's scale and the stools' lift as before People 2");
        }
        catch (Exception e) { run.Line("REFUSED: " + e.Message); Finish(run, "scale-undo", false, e.Message); }
    }

    // ================================================================== NPC looks lab (Play mode, a lab session)
    //
    // A. Ten patrons in at once (the dealing's hardest case: everyone dealt in the same frames): each one's torso rendered alone
    //    (their own renderers on a spare layer, a camera that sees only it, from the front and a little above, as the overhead
    //    sees a chest) and read from the pixels: no colour on more than 3 of the 10.
    // B. The room cleared; ten more: four walk-ins (two at a time, at the counter) and six patrons: the same bar.
    // C. The man's look his alone: while it's kept (the night's set reserves it), nobody else in the café or on the street wears
    //    Character_BusinessMan_Suit, SM_Gen_Chr_Business_Male_01 or the CC0 "Suit".
    // Photos: each round from above, and a sheet of the torsos read (each over the colour read). Notes: the colour table's family
    // for each (the dealing's view), beside the pixels' (what he sees).

    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    static readonly Stack<IEnumerator> routine = new Stack<IEnumerator>();
    static readonly StringBuilder report = new StringBuilder();
    static int checks, failures, photos;
    static string folder;
    static float started;
    static bool autopilotBefore, customersOn, patronsOn;
    static CustomerSpawner customerSpawner;
    static PatronSpawner patronSpawner;

    [MenuItem(MenuLabSession)]
    static void LabSessionMenu()
    {
        if (SceneManager.GetActiveScene().path != Playtest4Shared.ScenePath) { Debug.LogError(LabTag + $"FAIL: open the café scene ({Playtest4Shared.ScenePath}) first."); return; }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        SaveCheckpointStorage.Write(path, new SaveData { day = 5, money = 600, cups = 40, beans = 40, dayCompleted = false });
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.DeleteKey(CafeLab.HumanSpeedKey);
        PlayerPrefs.Save();
        Debug.Log(LabTag + $"Its lab session: Day 5, the autopilot off, lab save {path}; your playtest save is not used. " +
                  "When the day is open (after the bell), run Fixit Fidget > NPC > NPC looks lab.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(MenuLab)]
    static void LabMenu()
    {
        report.Clear();
        checks = failures = photos = 0;
        folder = Path.Combine(LogRoot, "lab-" + Stamp());
        Directory.CreateDirectory(folder);
        started = Time.realtimeSinceStartup;
        routine.Clear();
        routine.Push(Lab());
        EditorApplication.update += Step;
        Debug.Log(LabTag + "Running in the lab session: hands off until it reports. " + folder);
    }

    [MenuItem(MenuLab, true)]
    static bool CanRunLab() => EditorApplication.isPlaying && routine.Count == 0;

    static void Step()
    {
        bool running = EditorApplication.isPlaying;
        try
        {
            while (running)
            {
                if (routine.Count == 0) { running = false; break; }
                IEnumerator top = routine.Peek();
                if (!top.MoveNext()) { routine.Pop(); continue; }
                if (top.Current is IEnumerator nested) { routine.Push(nested); continue; }
                break;
            }
        }
        catch (Exception e)
        {
            Check(false, "the lab ran to its end (it stopped: " + e.Message + ")");
            Debug.LogException(e);
            running = false;
        }
        if (running) return;
        EditorApplication.update -= Step;
        routine.Clear();
        Cleanup();
        string verdict = (failures == 0 ? "PASS" : "FAIL") + $" {checks - failures}/{checks}";
        string text = $"{LabTag}{verdict}: colours and the man's look\n{DateTime.Now:yyyy-MM-dd HH:mm}, {Time.realtimeSinceStartup - started:0} s, {photos} photos, {folder}\n\n{report}";
        try { File.WriteAllText(Path.Combine(folder, "report.txt"), text); }
        catch (Exception e) { text += "\n(the report could not be written: " + e.Message + ")"; }
        if (failures == 0) Debug.Log(text);
        else Debug.LogError(text);
    }

    static void Cleanup()
    {
        if (!EditorApplication.isPlaying) return;
        if (CafeLabDirector.Instance != null) CafeLabDirector.Instance.Autopilot = autopilotBefore;
        if (customerSpawner != null) customerSpawner.enabled = customersOn;
        if (patronSpawner != null) patronSpawner.enabled = patronsOn;
    }

    static void Check(bool ok, string what)
    {
        checks++;
        if (!ok) failures++;
        report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  {(ok ? "PASS" : "FAIL")}  {what}");
    }

    static void Note(string what) => report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  note  {what}");

    static IEnumerator Wait(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until) yield return null;
    }

    static IEnumerator Frames(int count)
    {
        int target = Time.frameCount + count;
        while (Time.frameCount < target) yield return null;
    }

    static IEnumerator Lab()
    {
        DayClock clock = DayClock.Instance;
        if (clock == null) { Check(false, "the open scene has a DayClock"); yield break; }
        if (clock.DayOver) { Check(false, "a day is open (press Open Tomorrow on the recap, then run the lab again)"); yield break; }
        if (!CafeLab.Active || CafeLabDirector.Instance == null) { Check(false, "this is a lab session (Fixit Fidget > NPC > NPC looks lab 0)"); yield break; }
        CafeLabDirector lab = CafeLabDirector.Instance;
        autopilotBefore = lab.Autopilot;
        lab.Autopilot = false;
        customerSpawner = Object.FindAnyObjectByType<CustomerSpawner>();
        patronSpawner = Object.FindAnyObjectByType<PatronSpawner>();
        if (customerSpawner == null || patronSpawner == null) { Check(false, "the café has its two spawners"); yield break; }
        customersOn = customerSpawner.enabled;
        patronsOn = patronSpawner.enabled;
        customerSpawner.enabled = false;
        patronSpawner.enabled = false;
        if (clock.TimeRemaining < 240f) typeof(DayClock).GetProperty(nameof(DayClock.TimeRemaining))?.SetValue(clock, 240f);
        NpcLookColours table = NpcLookColours.Current;
        Note(table != null ? $"The colour table: {table.entries.Length} entries ({table.measured})."
                           : "No colour table (Colours 1 not run): the looks are dealt as before Round 5; the bar is measured all the same.");
        bool kept = CustomerProfile.IsKeptOutfit("Suit") && CustomerProfile.IsKeptLookAlike("SM_Gen_Chr_Business_Male_01");
        Note($"The man's look kept for him now: {(kept ? "yes" : "no (nothing has reserved it in this scene: part C's check is about the dealing all the same)")}.");

        yield return ClearTheRoom(lab);
        // A. Ten patrons at once.
        var roundA = new List<GameObject>();
        int sent = lab.SendPatronsNow(10);
        yield return Frames(4);
        roundA.AddRange(Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Select(p => p.gameObject));
        yield return Wait(6f);   // in at the door, the looks on
        Check(roundA.Count >= 10, $"A: ten patrons in at once ({sent} sent, {roundA.Count} here)");
        yield return Round("A", roundA.Take(10).ToList());

        yield return ClearTheRoom(lab);
        // B. Four walk-ins (two at a time: the counter has three places) and six patrons.
        var roundB = new List<GameObject>();
        for (int i = 0; i < 2; i++)
        {
            var before = new HashSet<CustomerBrain>(Object.FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude));
            lab.SendCustomersNow(2);
            yield return Frames(4);
            roundB.AddRange(Object.FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Where(c => !before.Contains(c)).Select(c => c.gameObject));
            yield return Wait(2f);
        }
        // 7 Nov 2026 (its first run on his Mac: "9 here"): the day's cap lets fewer walk-ins in than four (Day 5 holds three at once),
        // so the patrons make the ten up, however many walk-ins came.
        int walkIns = roundB.Count(g => g != null);
        int patronsSent = lab.SendPatronsNow(Mathf.Max(6, 10 - walkIns));
        yield return Frames(4);
        roundB.AddRange(Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Select(p => p.gameObject));
        yield return Wait(6f);
        roundB = roundB.Where(g => g != null).Distinct().ToList();
        Check(roundB.Count >= 10, $"B: {walkIns} walk-in(s) and {patronsSent} patrons in ({roundB.Count} here)");
        yield return Round("B", roundB.Take(10).ToList());

        // C. The man's look, his alone: everyone in sight (the café and the street).
        var wearers = new List<string>();
        int looked = 0;
        foreach (PolygonNpcVisual v in Object.FindObjectsByType<PolygonNpcVisual>(FindObjectsInactive.Exclude))
        {
            if (v == null || v.GetComponent<AceBody>() != null) continue;
            looked++;
            if (v.name.StartsWith("The man at the bins", StringComparison.Ordinal)) continue;
            string look = v.VisualInstance != null ? v.ActiveAppearanceName : "";
            NpcVisualVariants outfits = v.GetComponent<NpcVisualVariants>();
            string outfit = v.VisualInstance == null && outfits != null && outfits.ActiveAppearance >= 0 ? outfits.ActiveAppearanceName : "";
            if (look == "Character_BusinessMan_Suit" || Array.IndexOf(CustomerProfile.LookAlikesOf("Character_BusinessMan_Suit"), look) >= 0
                || (outfit.Length > 0 && Array.IndexOf(CustomerProfile.LookAlikesOf("Character_BusinessMan_Suit"), outfit) >= 0))
                wearers.Add($"{v.name.Replace("(Clone)", "")} in {(look.Length > 0 ? look : "CC0 " + outfit)}");
        }
        Check(wearers.Count == 0, $"C: nobody but the man wears his look or its look-alikes ({looked} people looked at, the street's included; " +
                                  $"{(wearers.Count == 0 ? "none" : string.Join(", ", wearers))})");
        yield return ClearTheRoom(lab);

        // 16 Nov 2026 (the people lane): the street dealt, the draw's wait (before the cast's own visits take their names off today's
        // list), each name on the cast list twice, their colours, the street again.
        yield return TheStreet("D", "before anyone named is in");
        yield return TheDraw(lab);
        yield return TheCast(lab);
        yield return ClearTheRoom(lab);
        yield return TheStreet("H", "after the cast came and went", 12f);
    }

    // ================================================================== D to H: the street and the cast (16 Nov 2026)

    // Every street walker in the scene (PolygonNpcVisual.IsStreetWalker: a look set in the scene among several, no brain).
    static List<PolygonNpcVisual> StreetWalkers() =>
        Object.FindObjectsByType<PolygonNpcVisual>(FindObjectsInactive.Exclude).Where(v => v != null && v.IsStreetWalker).ToList();

    // Everyone but <except> drawn in <body> (CastLooks.Worn: the body on screen), the café's and the street's; and how many were looked at.
    static List<string> OthersIn(string body, GameObject except, out int looked)
    {
        var others = new List<string>();
        looked = 0;
        foreach (PolygonNpcVisual v in Object.FindObjectsByType<PolygonNpcVisual>(FindObjectsInactive.Exclude))
        {
            if (v == null || v.gameObject == except || v.GetComponent<AceBody>() != null) continue;
            looked++;
            if (CastLooks.Worn(v.gameObject).body != body) continue;
            CustomerIdentity identity = v.GetComponent<CustomerIdentity>();
            string named = identity != null && !string.IsNullOrEmpty(identity.DisplayName) && identity.DisplayName != "Customer" ? $" {identity.DisplayName}" : "";
            others.Add($"{v.name.Replace("(Clone)", "")}{named} ({(v.IsStreetWalker ? "street" : "café")})");
        }
        return others;
    }

    // Whether any body is on more than three of the street's walkers, or any body and palette on more than two (as D and H count).
    static bool StreetOverTheBar()
    {
        var looks = StreetWalkers().Where(v => v.VisualInstance != null).Select(v => CastLooks.Worn(v.gameObject)).Where(w => !string.IsNullOrEmpty(w.body)).ToList();
        return looks.GroupBy(w => w.body).Any(g => g.Count() > 3) || looks.GroupBy(w => CastLooks.Key(w)).Any(g => g.Count() > 2);
    }

    // A colouring of <member>'s body that a stranger may wear (not theirs), or null when the body has no other.
    static string OtherPalette(CastList.Member member)
    {
        PolygonNpcVisual carrier = PolygonNpcVisual.PaletteCarrier;
        if (carrier == null || member == null) return null;
        foreach (string palette in carrier.PaletteOptionsOf(member.body))
            if (PolygonNpcVisual.StrangerMayWear(member.body, palette)) return palette;
        return null;
    }

    static string Colouring(string palette) => string.IsNullOrEmpty(palette) ? "its own colouring" : palette;

    // D and H. THE STREET (the ledger's MA7: "a man in a red cap and vest at the barrow, his double on the far pavement"; the brief:
    // "no body-and-palette on more than two of the street's walkers at once, and no body on more than three"). Every walker's look
    // as drawn, counted; how many the free looks can hold at that bar (each free body: three, or two for each colouring a stranger
    // may wear it in, whichever is fewer), so a fail says whether the dealing or the palettes ran short.
    static IEnumerator TheStreet(string label, string when, float settle = 0f)
    {
        // 16 Nov 2026, second pass (H): when a kept body is let go, a walker over the bar is dealt again the first frame the game
        // camera doesn't see it (PolygonNpcVisual.StreetCheck), so one in sight changes a moment later, out of sight. H gives the
        // street up to <settle> seconds for that, and says how long it took.
        float settleFrom = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - settleFrom < settle && StreetOverTheBar()) yield return null;
        if (settle > 0f)
            Note($"{label}: the street at its bar after {Time.realtimeSinceStartup - settleFrom:0.0} s (up to {settle:0} s to deal again out of sight); " +
                 $"this session {PolygonNpcVisual.StreetDeals} street deals, {PolygonNpcVisual.StreetRebalanced} of them over the bar when a kept body was let go");
        List<PolygonNpcVisual> walkers = StreetWalkers();
        var worn = walkers.Select(v => (who: v, look: CastLooks.Worn(v.gameObject))).ToList();
        var dressed = worn.Where(w => w.who.VisualInstance != null && !string.IsNullOrEmpty(w.look.body)).ToList();
        var byBody = dressed.GroupBy(w => w.look.body).OrderByDescending(g => g.Count()).ToList();
        var byPair = dressed.GroupBy(w => CastLooks.Key(w.look)).OrderByDescending(g => g.Count()).ToList();
        int mostPair = byPair.Count > 0 ? byPair[0].Count() : 0, mostBody = byBody.Count > 0 ? byBody[0].Count() : 0;
        Check(walkers.Count > 0 && dressed.Count == walkers.Count,
            $"{label}: the street's {walkers.Count} walkers ({when}) each wear a city look ({dressed.Count} of {walkers.Count})");
        Check(dressed.Count > 0 && mostPair <= 2, $"{label}: no body and palette on more than two of the street's {dressed.Count} walkers at once " +
                                                 $"(most: {(byPair.Count > 0 ? byPair[0].Key + " x" + mostPair : "-")}; {byPair.Count} kinds)");
        Check(dressed.Count > 0 && mostBody <= 3, $"{label}: no body on more than three of them " +
                                                 $"(most: {(byBody.Count > 0 ? byBody[0].Key + " x" + mostBody : "-")}; {byBody.Count} bodies)");
        var uniforms = dressed.Where(w => PolygonNpcVisual.IsUniform(w.look.body)).Select(w => $"{w.who.name} in {w.look.body}").ToList();
        Check(uniforms.Count == 0, $"{label}: no uniform on the street, so a uniform means the Officer ({(uniforms.Count == 0 ? "none" : string.Join("; ", uniforms))})");
        var kept = dressed.Where(w => CustomerProfile.IsStandInLook(w.look.body)).Select(w => $"{w.who.name} in {w.look.body}").ToList();
        Check(kept.Count == 0, $"{label}: no walker in a look kept for someone (Grace's, the Officer's, the scout's, the man's and its look-alike, " +
                               $"Walter's, a cast member's while they are here) ({(kept.Count == 0 ? "none" : string.Join("; ", kept))})");
        Note($"{label}: the street, body by body: " + string.Join("; ", byBody.Select(g => $"{g.Key} x{g.Count()} ({string.Join(", ", g.Select(w => Colouring(w.look.palette)))})")));
        if (walkers.Count > 0)
        {
            var places = new List<string>();
            int room = 0;
            SerializedProperty list = new SerializedObject(walkers[0]).FindProperty("appearancePrefabs");
            for (int i = 0; list != null && i < list.arraySize; i++)
            {
                if (!(list.GetArrayElementAtIndex(i).objectReferenceValue is GameObject look)) continue;
                int colourings = walkers[0].PaletteOptionsOf(look.name).Count(p => PolygonNpcVisual.StrangerMayWear(look.name, p));
                if (colourings == 0) continue;
                int holds = Mathf.Min(3, 2 * colourings);
                room += holds;
                places.Add($"{look.name} {holds} ({colourings} colouring{(colourings == 1 ? "" : "s")})");
            }
            Note($"{label}: at the bar the free looks hold {room} walkers, for {walkers.Count}: {string.Join("; ", places)}" +
                 (room < walkers.Count ? " (FEWER than the walkers: the bar can't hold whatever the dealing does)" : ""));
        }
        Vector3 eye = OverheadEye(out Vector3 aim);
        Photo($"{label}-the-street-from-above", eye, aim, 44f);
        CounterQueue counter = Object.FindAnyObjectByType<CounterQueue>();
        if (customerSpawner != null && counter != null)
        {
            Vector3 door = customerSpawner.transform.position;
            Vector3 outward = door - counter.transform.position;
            outward.y = 0f;
            outward = outward.sqrMagnitude > 1e-4f ? outward.normalized : Vector3.back;
            Vector3 at = door + outward * .8f + Vector3.up * 1.65f;
            Photo($"{label}-the-street-from-the-door", at, at + outward * 12f + Vector3.down * .5f, 60f, false);
        }
        yield return Frames(2);
    }

    // G. THE DRAW WAITS (CustomerSpawner.PickNameIndex, PolygonNpcVisual.CastNameWaits): while a guest wears a cast member's body in
    // the café, that person's name is held back, so nobody has to change clothes in front of the player; with the guest gone it
    // may come again. Asked of the spawner's own draw (WhoWouldComeNext), sixty times each way; nothing is dealt.
    static IEnumerator TheDraw(CafeLabDirector lab)
    {
        IReadOnlyList<string> left = customerSpawner.NamesLeftToday;
        var walkerBodies = new HashSet<string>(StreetWalkers().Select(v => CastLooks.Worn(v.gameObject).body));
        // Someone still to come today whose body no walker wears (so the guest is the only thing holding them back), with a colouring
        // a stranger may wear it in, and another name beside them that doesn't wait.
        CastList.Member who = CastList.All.FirstOrDefault(m => left.Any(n => CastList.ByName(n) == m) && !walkerBodies.Contains(m.body) && OtherPalette(m) != null)
                              ?? CastList.All.FirstOrDefault(m => left.Any(n => CastList.ByName(n) == m) && OtherPalette(m) != null);
        bool another = who != null && left.Any(n => CastList.ByName(n) != who && !PolygonNpcVisual.CastNameWaits(n));
        if (who == null || !another)
        {
            // Nothing could hold a name back: no cast member still to come today has a body a stranger may wear (or no other name is
            // left to come instead). Said, not judged.
            Note($"G: not tried: no cast member still to come today has a colouring a stranger may wear, beside another name that " +
                 $"doesn't wait (today's names left: {string.Join(", ", left)})");
            yield break;
        }
        var before = new HashSet<PatronBrain>(Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude));
        lab.SendPatronsNow(1);
        yield return Frames(3);
        PatronBrain guestBrain = Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).FirstOrDefault(p => !before.Contains(p));
        PolygonNpcVisual guest = guestBrain != null ? guestBrain.GetComponent<PolygonNpcVisual>() : null;
        string other = OtherPalette(who);
        bool wearing = guest != null && guest.Wear(who.body, other);
        int named = 0;
        for (int i = 0; i < 60; i++) if (CastList.ByName(customerSpawner.WhoWouldComeNext()) == who) named++;
        Check(wearing && named == 0 && PolygonNpcVisual.CastNameWaits(who.name),
            $"G: while a guest in {who.body} ({Colouring(other)}) is in the café, {who.name}'s name waits: {named} of 60 draws named {who.name} " +
            $"({left.Count} names left today: {string.Join(", ", left)}){(wearing ? "" : "; the guest could NOT be put in the body")}");
        if (guestBrain != null) Object.Destroy(guestBrain.gameObject);
        yield return Frames(3);
        int after = 0;
        for (int i = 0; i < 60; i++) if (CastList.ByName(customerSpawner.WhoWouldComeNext()) == who) after++;
        bool walkerToo = walkerBodies.Contains(who.body);
        Check(walkerToo || !PolygonNpcVisual.CastNameWaits(who.name),
            $"G: with the guest gone, {who.name}'s name no longer waits ({after} of 60 draws named {who.name}" +
            $"{(walkerToo ? $"; a street walker wears {who.body} too, so it waits while that walker is in view" : "")})");
    }

    // E and F. THE CAST, EACH TWICE (the ledger's hole 8: "a named person wears a new body each visit"; the cart's spec: "the two
    // labs' Ninas are different women"). Each name on the cast list comes in by the spawner's own way in (SpawnNamedNow), twice,
    // with strangers in between; the faces read off the screen (CastLooks.Worn: the body and palette drawn), the colours from the
    // pixels. Before the first visit a street walker and a guest are put in the person's body (in a colouring a stranger may
    // wear), so their making way is seen, not left to luck.
    static IEnumerator TheCast(CafeLabDirector lab)
    {
        var cells = new List<(Texture2D shot, Color read, string label)>();
        var colours = new List<(string name, string family, string table)>();
        var drawn = new Dictionary<string, (string body, string palette)>(StringComparer.OrdinalIgnoreCase);
        // 16 Nov 2026, second pass: from a café with no walk-in in it. ClearTheRoom waits for the brains to go, but a walk-in out of
        // the door walks home with their body (CafeArrivals.BeginDeparture strips the brain, not the body), and a cast member on the
        // way home still has their body kept: the first run's E met B's Priya and Omar so, walking home, as it sent a second.
        var homeward = new List<string>();
        foreach (PolygonNpcVisual v in Object.FindObjectsByType<PolygonNpcVisual>(FindObjectsInactive.Exclude))
        {
            if (v == null || v.IsStreetWalker || v.GetComponent<AceBody>() != null || v.GetComponent<NpcJourney>() == null) continue;
            if (v.GetComponent<CustomerBrain>() != null || v.GetComponent<PatronBrain>() != null) continue;
            CustomerIdentity identity = v.GetComponent<CustomerIdentity>();
            if (identity != null && identity.IsRegular) continue;
            string named = identity != null && !string.IsNullOrEmpty(identity.DisplayName) && identity.DisplayName != "Customer" ? identity.DisplayName : "a patron or unnamed";
            homeward.Add($"{named} in {CastLooks.Key(CastLooks.Worn(v.gameObject))}");
            Object.Destroy(v.gameObject);
        }
        yield return Frames(3);
        Note($"E: the café emptied before the cast come: {homeward.Count} walk-in(s) and patron(s) on their way home removed" +
             (homeward.Count > 0 ? $" ({string.Join("; ", homeward)})" : ""));
        foreach (CastList.Member who in CastList.All)
        {
            (string body, string palette) theirs = CastLooks.CastKey(who);
            string other = OtherPalette(who);
            PolygonNpcVisual walker = null, guest = null;
            PatronBrain guestBrain = null;
            if (other != null)
            {
                List<PolygonNpcVisual> walkers = StreetWalkers();
                walker = walkers.FirstOrDefault(v => CastLooks.Worn(v.gameObject).body == who.body) ?? walkers.FirstOrDefault();
                if (walker != null && CastLooks.Worn(walker.gameObject).body != who.body && !walker.Wear(who.body, other)) walker = null;
                var before = new HashSet<PatronBrain>(Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude));
                lab.SendPatronsNow(1);
                yield return Frames(3);
                guestBrain = Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).FirstOrDefault(p => !before.Contains(p));
                guest = guestBrain != null ? guestBrain.GetComponent<PolygonNpcVisual>() : null;
                if (guest != null && !guest.Wear(who.body, other)) guest = null;
                Check(walker != null && guest != null, $"E: before {who.name} comes, a street walker ({(walker != null ? $"{walker.name}: {CastLooks.Key(CastLooks.Worn(walker.gameObject))}" : "none")}) " +
                                                       $"and a guest ({(guest != null ? $"{guest.name.Replace("(Clone)", "")}: {CastLooks.Key(CastLooks.Worn(guest.gameObject))}" : "none")}) " +
                                                       $"wear {who.body}, not in {who.name}'s palette ({Colouring(theirs.palette)})");
            }
            else Note($"E: {who.body} has no colouring but {who.name}'s, so no stranger may wear it and nobody has to make way for {who.name}");

            // Visit 1.
            int madeWay = PolygonNpcVisual.MadeWay;
            CustomerBrain first = customerSpawner.SpawnNamedNow(who.name);
            // 16 Nov 2026, second pass: whether they came, kept as a bool. After first.ForceRemove() (below) the brain is destroyed,
            // and a destroyed Unity object equals null, so the two-visit check asked "first != null" and always heard no.
            bool firstCame = first != null;
            yield return Frames(3);   // their Start deals their look, and whoever wore it makes way
            GameObject firstBody = first != null ? first.gameObject : null;
            (string body, string palette) worn1 = CastLooks.Worn(firstBody);
            Texture2D shot1 = null;
            Reading read1 = firstBody != null ? ReadAlone(firstBody, out shot1) : new Reading { family = "" };
            if (firstCame) drawn[who.name] = worn1;
            Check(firstCame && worn1 == theirs, $"E: {who.name} comes (visit 1) in {who.name}'s body and palette: {CastLooks.Key(worn1)} " +
                                                    $"(the cast list's: {CastLooks.Key(theirs)}); the pixels read {read1}");
            List<string> others = OthersIn(who.body, firstBody, out int looked);
            string walkerNow = walker != null ? $"; the walker now wears {CastLooks.Key(CastLooks.Worn(walker.gameObject))}" : "";
            string guestNow = guest != null ? $"; the guest now wears {CastLooks.Key(CastLooks.Worn(guest.gameObject))}" : "";
            Check(firstCame && others.Count == 0, $"E: nobody but {who.name} wears {who.body} while {who.name} is here ({looked} people looked at, " +
                                                     $"the café's and the street's: {(others.Count == 0 ? "nobody else" : string.Join(", ", others))}; " +
                                                     $"{PolygonNpcVisual.MadeWay - madeWay} made way{walkerNow}{guestNow})");
            if (shot1 != null) cells.Add((shot1, read1.colour, $"{who.name} 1"));
            colours.Add((who.name, read1.family ?? "", PolygonNpcVisual.CastFamilyOf(who)));

            // Away: gone, and six strangers come in.
            if (first != null) first.ForceRemove();
            if (guestBrain != null) Object.Destroy(guestBrain.gameObject);
            yield return Frames(3);
            var present = new HashSet<PatronBrain>(Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude));
            lab.SendPatronsNow(6);
            yield return Frames(4);
            List<PatronBrain> away = Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Where(p => !present.Contains(p)).ToList();
            int inBody = away.Count(p => CastLooks.Worn(p.gameObject).body == who.body);
            int inPair = away.Count(p => CastLooks.Worn(p.gameObject) == theirs);
            int walkersInPair = StreetWalkers().Count(v => CastLooks.Worn(v.gameObject) == theirs);
            Check(inPair == 0 && walkersInPair == 0, $"E: with {who.name} away a stranger may wear {who.body}, never in {who.name}'s palette " +
                                                     $"({inBody} of {away.Count} new guests in the body, {inPair} in the palette; {walkersInPair} street walkers in the palette)");

            // Visit 2, those strangers still in.
            madeWay = PolygonNpcVisual.MadeWay;
            CustomerBrain second = customerSpawner.SpawnNamedNow(who.name);
            yield return Frames(3);
            GameObject secondBody = second != null ? second.gameObject : null;
            (string body, string palette) worn2 = CastLooks.Worn(secondBody);
            Texture2D shot2 = null;
            Reading read2 = secondBody != null ? ReadAlone(secondBody, out shot2) : new Reading { family = "" };
            bool secondCame = second != null;
            Check(firstCame && secondCame && worn2 == worn1 && worn2 == theirs,
                $"E: {who.name} wore the same body and palette on two visits: {CastLooks.Key(worn1)}, then {CastLooks.Key(worn2)} (the pixels: {read1.family}, then {read2.family})");
            others = OthersIn(who.body, secondBody, out looked);
            Check(secondCame && others.Count == 0, $"E: nobody but {who.name} wears {who.body} on the second visit either ({looked} people looked at: " +
                                                      $"{(others.Count == 0 ? "nobody else" : string.Join(", ", others))}; {inBody} guest(s) wore it before {who.name} came, " +
                                                      $"{PolygonNpcVisual.MadeWay - madeWay} made way)");
            if (shot2 != null) cells.Add((shot2, read2.colour, $"{who.name} 2"));
            if (second != null) second.ForceRemove();
            foreach (PatronBrain p in away) if (p != null) Object.Destroy(p.gameObject);
            yield return Frames(3);
        }

        // F. Their colours (16 Nov 2026, second pass): THE PROMISE CastList.Choose MAKES, by the colour table, on what each of them
        // was drawn in at their first visit. Nobody wears yellow or green; and in the order they chose (least choice first), anyone
        // who shares a family with someone before them had no family left that nobody had taken (their body offers none). Two
        // sharing is not by itself a failure: with the bodies he owns the seven have only red, grey, white and blue between them.
        // Which colour each wears is his to decide (E-the-cast-two-visits.png); the pixels' reading is a note.
        NpcLookColours colourTable = NpcLookColours.Current;
        PolygonNpcVisual carrier = PolygonNpcVisual.PaletteCarrier;
        IReadOnlyList<string> order = PolygonNpcVisual.CastChoiceOrder;
        var takenBy = new Dictionary<string, string>(StringComparer.Ordinal);
        var problems = new List<string>();
        var said = new List<string>();
        int judged = 0;
        foreach (string name in order)
        {
            CastList.Member member = CastList.ByName(name);
            if (member == null) continue;
            if (!drawn.TryGetValue(member.name, out var worn)) { problems.Add($"{member.name} never came"); continue; }
            judged++;
            string family = colourTable != null ? colourTable.FamilyOf(worn.body, worn.palette) : "";
            if (family.Length == 0) { problems.Add($"{member.name} in {CastLooks.Key(worn)}, which the colour table doesn't know"); said.Add($"{member.name} ?"); continue; }
            if (CastList.IsSpoken(family)) problems.Add($"{member.name} wears {family}, kept for {(family == "yellow" ? "Grace" : "Ace")}");
            if (takenBy.TryGetValue(family, out string before))
            {
                var free = new List<string>();
                if (carrier != null)
                    foreach (string palette in carrier.PaletteOptionsOf(member.body))
                    {
                        string other = colourTable.FamilyOf(member.body, palette);
                        if (other.Length > 0 && !CastList.IsSpoken(other) && !takenBy.ContainsKey(other) && !free.Contains(other)) free.Add(other);
                    }
                if (free.Count > 0) problems.Add($"{member.name} shares {family} with {before} though {member.body} offers {string.Join(", ", free)}, which nobody had taken");
                said.Add($"{member.name} {family} (shared with {before}: {(free.Count > 0 ? "NOT forced" : $"{member.body} offers nothing else free")})");
                takenBy[family] = before + " and " + member.name;
            }
            else
            {
                said.Add($"{member.name} {family}");
                takenBy[family] = member.name;
            }
        }
        Check(colourTable != null && order.Count == CastList.All.Count && judged == CastList.All.Count && problems.Count == 0,
            $"F: none of the {CastList.All.Count} wears Grace's saffron (yellow) or Ace's green, and no two share a colour family unless the one who " +
            $"chose later had none left that nobody had taken, by the colour table (in the order they chose: {string.Join("; ", said)})" +
            (problems.Count > 0 ? $"; WRONG: {string.Join("; ", problems)}" : "") + (colourTable == null ? "; NO colour table" : ""));
        Note("F: what the pixels read at their first visits (a note; the light moves it): " +
             string.Join("; ", colours.Select(c => $"{c.name} {(c.family.Length > 0 ? c.family : "unread")} (the table: {(c.table.Length > 0 ? c.table : "-")})")));
        Note("F: the cast's palettes this session, to pin in CastList if he likes them: " +
             string.Join("; ", CastList.All.Select(m => $"{m.name}: {m.body} / {Colouring(PolygonNpcVisual.CastPaletteOf(m))}")));
        try
        {
            WriteSheet(Path.Combine(folder, "E-the-cast-two-visits.png"), cells);
            photos++;
        }
        finally { foreach (var c in cells) if (c.shot != null) Object.Destroy(c.shot); }
    }

    // One round: each of the ten read alone from the pixels, the bar checked, the photos.
    static IEnumerator Round(string label, List<GameObject> people)
    {
        Vector3 eye = OverheadEye(out Vector3 aim);
        Photo($"{label}-room-from-above", eye, aim, 44f);
        var cells = new List<(Texture2D shot, Color read, string label)>();
        var families = new List<string>();
        var tableFamilies = new List<string>();
        var lines = new List<string>();
        NpcLookColours table = NpcLookColours.Current;
        foreach (GameObject who in people)
        {
            if (who == null) continue;
            Reading read = ReadAlone(who, out Texture2D shot);
            // 16 Nov 2026, second pass: a walk-in by their name (the cast list deals by it), as the café spells it.
            CustomerIdentity identity = who.GetComponent<CustomerIdentity>();
            string named = identity != null && !string.IsNullOrEmpty(identity.DisplayName) && identity.DisplayName != "Customer" ? $" {identity.DisplayName}" : "";
            cells.Add((shot, read.colour, who.name.Replace("(Clone)", "") + named));
            families.Add(read.family);
            PolygonNpcVisual visual = who.GetComponent<PolygonNpcVisual>();
            string look = visual != null && visual.VisualInstance != null
                ? visual.ActiveAppearanceName + (visual.ActivePaletteName.Length > 0 ? " / " + visual.ActivePaletteName : "")
                : "CC0 " + (who.GetComponent<NpcVisualVariants>() is NpcVisualVariants o ? o.ActiveAppearanceName : "original");
            string dealt = table != null && visual != null ? PolygonNpcVisual.FamilyNow(visual, table) : "";
            tableFamilies.Add(dealt);
            lines.Add($"{who.name.Replace("(Clone)", "")}{named}: {look}: {read}{(dealt.Length > 0 ? $" (the table: {dealt})" : " (not in the table)")}");
            yield return null;
        }
        try
        {
            string sheet = Path.Combine(folder, $"{label}-torsos.png");
            WriteSheet(sheet, cells);
            photos++;
        }
        finally { foreach (var c in cells) if (c.shot != null) Object.Destroy(c.shot); }
        int unread = families.Count(string.IsNullOrEmpty);
        Check(families.Count >= 10 && unread == 0, $"{label}: every one of the ten read from the pixels ({families.Count - unread} of {families.Count})");
        // 16 Nov 2026, second pass: the bar by the colour table, the dealing's own measure (the pixels: the notes below). Someone the
        // table doesn't know can't be counted, so they fail it rather than pass it unseen.
        var counts = tableFamilies.Where(f => !string.IsNullOrEmpty(f)).GroupBy(f => f).OrderByDescending(g => g.Count()).ToList();
        int unknown = tableFamilies.Count(string.IsNullOrEmpty);
        int most = counts.Count > 0 ? counts[0].Count() : 0;
        Check(tableFamilies.Count >= 10 && unknown == 0 && most <= MostInOneColour,
            $"{label}: no more than {MostInOneColour} of 10 in one colour family, by the colour table (most: {(counts.Count > 0 ? counts[0].Key + " x" + most : "-")}; " +
            $"{string.Join(", ", counts.Select(g => g.Key + " " + g.Count()))}{(unknown > 0 ? $"; {unknown} not in the table" : "")}{(table == null ? "; NO colour table" : "")})");
        foreach (string line in lines) Note("  " + line);
    }

    // Who: their own renderers on a spare layer for one render (a camera that sees only that layer, the backdrop behind), from
    // the front and a little above their chest; the torso band read from the pixels. The shot is the caller's to destroy.
    static Reading ReadAlone(GameObject who, out Texture2D shot)
    {
        shot = null;
        int layer = SpareLayer();
        Transform cityLook = null;
        PolygonNpcVisual visual = who.GetComponent<PolygonNpcVisual>();
        if (visual != null && visual.VisualInstance != null) cityLook = visual.VisualInstance.transform;
        Transform hips = Bone(who.transform, "Hips", cityLook), neck = Bone(who.transform, "Neck", cityLook);
        if (cityLook != null)
        {
            hips = Bone(cityLook, "Hips") ?? hips;
            neck = Bone(cityLook, "Neck") ?? neck;
        }
        if (hips == null || neck == null) return new Reading { family = "" };
        var parts = who.GetComponentsInChildren<Renderer>(false)
            .Where(r => r != null && r.enabled && r.gameObject.activeInHierarchy && (r is SkinnedMeshRenderer || r is MeshRenderer)
                        && r.GetComponentInParent<Canvas>() == null && !r.name.StartsWith("Cup", StringComparison.Ordinal))
            .ToList();
        var layers = parts.Select(r => r.gameObject.layer).ToList();
        var go = new GameObject("NPC looks lab camera") { hideFlags = HideFlags.HideAndDontSave };
        var camera = go.AddComponent<Camera>();
        camera.enabled = false;
        const int size = 256;
        var rt = new RenderTexture(size, size, 24);
        RenderTexture previous = RenderTexture.active;
        try
        {
            for (int i = 0; i < parts.Count; i++) parts[i].gameObject.layer = layer;
            Vector3 chest = Vector3.Lerp(hips.position, neck.position, .55f);
            Vector3 forward = who.transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            float span = Vector3.Distance(hips.position, neck.position);
            Vector3 eye = chest + forward * (span * 4.2f) + Vector3.up * (span * 1.6f);
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(chest - eye));
            camera.fieldOfView = 26f;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 20f;
            camera.cullingMask = 1 << layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Backdrop;
            camera.allowMSAA = false;
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            shot = new Texture2D(size, size, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            shot.Apply();
            RectInt torso = TorsoRect(camera, hips.position, neck.position, size, size);
            return ReadPixels(shot, torso);
        }
        finally
        {
            for (int i = 0; i < parts.Count; i++) if (parts[i] != null) parts[i].gameObject.layer = layers[i];
            RenderTexture.active = previous;
            camera.targetTexture = null;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(rt);
        }
    }

    // A layer nothing in the scene uses (the highest unnamed one).
    static int SpareLayer()
    {
        for (int i = 31; i >= 8; i--)
            if (string.IsNullOrEmpty(LayerMask.LayerToName(i))) return i;
        return 31;
    }

    static IEnumerator ClearTheRoom(CafeLabDirector lab)
    {
        lab.CustomersLeaveNow();
        lab.PatronsLeaveNow();
        float until = Time.realtimeSinceStartup + 40f;
        while (Time.realtimeSinceStartup < until && (Object.FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Length > 0
                                                    || Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Length > 0))
            yield return null;
        int left = 0;
        foreach (CustomerBrain c in Object.FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude)) { c.ForceRemove(); left++; }
        foreach (PatronBrain p in Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude)) { Object.Destroy(p.gameObject); left++; }
        if (left > 0) Note($"{left} still inside after 40 s were removed (a slow way out, not this lab's subject).");
        yield return Frames(3);
    }

    static Vector3 OverheadEye(out Vector3 aim)
    {
        GameObject cam = GameObject.Find("CmShopCam");
        aim = new Vector3(0f, 0f, 7f);
        if (cam != null)
        {
            aim = cam.transform.position + cam.transform.forward * 34f;
            return cam.transform.position;
        }
        return new Vector3(0f, 23.79f, -15.87f);
    }

    // isometric: as the roof view presents the café (its overhead fixtures and the walls in the way hidden); false for first person.
    static void Photo(string name, Vector3 eye, Vector3 target, float fov, bool isometric = true)
    {
        try
        {
            CafeSecondPassSteps.Capture(Path.Combine(folder, name + ".png"), eye, target, fov, isometric);
            photos++;
        }
        catch (Exception e) { Note($"photo {name} failed: {e.Message}"); }
    }
}
#endif
