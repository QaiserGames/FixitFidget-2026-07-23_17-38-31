#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE ICONS' PLACEHOLDERS, BAKED (8 Nov 2026, Round 6; his 7 Nov verdict: "I will be reworking on all the artwork so make sure
// to have all those as placeholders, for example the icons of the apps, the icons on the beverage machine"; his call 7, icons
// as PNG files, one folder, one registry with the code-drawn picture as the fallback, a list for his art pass)
//
//   Fixit Fidget › Art › Icons 1 - Bake the code-drawn pictures to files (with Undo)
//     Every picture the game drew in code that can be a flat file (Catalogue: the HUD's 19, the badges and her mark and the
//     bubble's tail, the bench card's tick and flip arrow, the job tag's disc and "$", the fixed stamp's frame, the night's
//     arrow and its rim, the lessons' four badges, the spark and the dust mote, the phone's 14 glyphs, the notebook's drawings
//     where a subject has no photo) is drawn by its own painter and written, pixel for pixel, as its file in
//     Assets/Art/Resources/Icons/<family>/ (IconLibrary). From then on the game reads the file; the painter is the fallback.
//     It never writes over his: a file that is no longer what this step wrote (its importer's userData keeps the fingerprint)
//     is his, and kept. A placeholder whose painter has changed since is written again. A notebook subject with a photo in
//     UI/NotePhotos (the photo step's, 12 of 13 on his Mac) gets no file: the photo is what shows, and his to replace there.
//     The pictures that stay drawn in code are listed with why (StaysInCode), and in Docs/Studio/art-placeholders.md.
//     Last line: "[Icons] PASS: baked ..." or "[Icons] FAILED: ...". The scene doesn't matter (nothing in it changes).
//   Fixit Fidget › Art › Icons 1 - Undo the bake (delete the placeholders it wrote, never his)
//     Deletes every file the bake wrote that is still exactly what it wrote; the game draws those in code again.
//   Fixit Fidget › Art › Icons 2 - After replacing a picture: pack the sheet and check (edit mode)
//     His step after drawing over any file: Button icons - Make (packs the folder into the text icons' sheet), then the Icons
//     check. A code-drawn picture needs nothing (it is read when the game starts); the step is the same for every file.
//
// How the pixels are read: a painter's texture is made unreadable (as it should be, at runtime), so the step copies it off the
// GPU (AsyncGPUReadback, the texture's own bytes: no colour conversion), after checking that copy against a picture that stays
// readable (the bubble's tail); without that, it draws the texture into a render texture and reads that. The PNG is the 8-bit
// RGBA the painter's texture holds, so its import (IconImportRules: no compression, the painter's own mipmaps and filter, the
// clear pixels left as drawn) gives back the very same texture: the first run shows the same pictures.
// ---------------------------------------------------------------------------
public static class IconBakeSteps
{
    const string Tag = "[Icons]";
    const string BakeMenu = "Fixit Fidget/Art/Icons 1 - Bake the code-drawn pictures to files (with Undo)";
    const string UndoMenu = "Fixit Fidget/Art/Icons 1 - Undo the bake (delete the placeholders it wrote, never his)";
    const string PackMenu = "Fixit Fidget/Art/Icons 2 - After replacing a picture: pack the sheet and check (edit mode)";

    /// <summary>Every picture drawn in code that is a file in the icons' folder (each beside the code that draws it).</summary>
    public static IEnumerable<IconLibrary.Entry> Catalogue
    {
        get
        {
            IconLibrary.Entry[][] lists =
            {
                HudArt.Pictures, Juice.Pictures, NoticeMark.Pictures, Barks.Pictures, HerSteps.Pictures, BenchCards.Pictures, JobMarker.Pictures,
                FixedStamp.Pictures, NightPointer.Pictures, LessonCard.Pictures, RecapPhone.Pictures, NotePhotos.Pictures,
            };
            foreach (IconLibrary.Entry[] list in lists)
                foreach (IconLibrary.Entry e in list)
                    if (e != null) yield return e;
        }
    }

    /// <summary>
    /// The pictures that stay drawn in code this round, and why (the brief: "the fills/rings/primitives stay in code and are
    /// listed as such"; the list doc carries the same).
    /// </summary>
    public static readonly (string what, string place, string why)[] StaysInCode =
    {
        ("the skin's rounded plate, soft shadow and circle", "UiSkin.Rounded/Soft/Circle", "primitives every panel is cut from (9-sliced, tinted): not pictures"),
        ("the phone's plates, outline ring, focus ring and circle", "RecapPhone.MakeSprites", "the phone's skin, 9-sliced at its corner radius: not pictures"),
        ("a ring or a disc of any other size", "HudArt.Ring/Disc", "primitives for any size; their four uses are files (the chain links, the money rings, the patience ring, the sun)"),
        ("the HUD window's frame, gilt, glass shadow, reflections and stars", "HudSky", "drawn to the window's own box and tinted by the hour; Later, with the city"),
        ("the HUD window's city layers (about 15 a city)", "HudCity", "re-tinted by the hour as layers; Later: tinted PNGs"),
        ("the sky's gradient", "HudGradient", "a graphic of vertex colours that follow the clock: no picture to draw"),
        ("the money board", "HudMoney.BoardSprite", "drawn for each height it takes; a 9-slice file would do: Later"),
        ("the notebook's street maps", "NotePhotos.Map", "turned the way the overhead camera looks, the street of tonight lit; map_<key>.png in UI/NotePhotos already replaces one"),
        ("the fixed stamp's ink fleck", "FixedStamp.FleckSprite", "a soft dot: a primitive"),
        ("the pour ring and the hold ring", "BeverageStation.RingSprite", "a ring filled by the pour and the hold (a fill); the machine is redone in Round 2"),
        ("Arrange's chevrons and hold ring", "ArrangeUI.Chevron/Ring", "the strip's arrows and a hold fill: chrome, not pictures"),
        ("Arrange's stand ring, planner's page and turn arrow", "ArrangeGhost", "textures of world quads with mipmaps (the planner's look), not sprites"),
        ("the pad's cursor ring", "PadCursor.MakeRing", "drawn at the size the cursor asks: a primitive"),
        ("the start screen's vignette", "TitleMenuUI.VignetteSprite", "a full-screen falloff: a primitive"),
        ("the lit rooms' glow at night", "NightHomes.Gradient", "a material's gradient: a primitive"),
        ("the till's display copy", "TillDisplay.ReadableCopy", "a drawing surface copied from the till's own picture"),
        ("the screw hole", "Screw.DrawnHole", "already a file first: Resources/Bench/BT_ScrewHole.png, this its fallback"),
        ("the grime masks, dust and fingerprints", "GrimeSpot, DeviceGrime", "Builder E's this round (PNG tiles under Assets/Art/Grime/, his list lines)"),
        ("the support call's handset", "SupportCallIcon", "a vector mesh, not a texture: a dark disc and a handset tinted by the call's phase, waves only while ringing; as a file it would be three Images and filtered edges, a visible change: Later"),
        ("the guide pin's and the You pin's pointer", "UiPins.Pointer", "Builder A removes both pins this round (removal before addition): not baked"),
    };

    // ------------------------------------------------------------------ Icons 1: the bake

    [MenuItem(BakeMenu)]
    public static void Bake()
    {
        if (Application.isPlaying) { Debug.LogError(Tag + " FAILED: the bake is for Edit Mode (stop Play first)."); return; }
        var report = new StringBuilder("Icons 1 - Bake the code-drawn pictures to files\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n\n");
        var problems = new List<string>();
        int written = 0, rewritten = 0, upToDate = 0, his = 0, photographed = 0, entries = 0;
        string folder = LogFolder("bake");
        try
        {
            if (!ReadbackAgrees(out string why)) { Debug.LogError($"{Tag} FAILED: {why} Nothing was written."); return; }
            report.AppendLine(why).AppendLine();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (IconLibrary.Entry e in Catalogue)
            {
                entries++;
                if (!seen.Add(e.Name)) { problems.Add($"{e.Name}: two pictures share the name"); continue; }
                string path = IconLibrary.AssetPathOf(e.Name), full = IconImportRules.FullPath(path);
                if (Photographed(e))
                {
                    photographed++;
                    report.AppendLine($"photo    {e.Name}: the subject has its photo in UI/NotePhotos (that is what shows): no file");
                    continue;
                }
                Color32[] px = Painted(e, out int w, out int h, out string how);
                if (px == null) { problems.Add($"{e.Name}: {how}"); continue; }
                byte[] png = Png(px, w, h);
                bool existed = File.Exists(full);
                if (existed)
                {
                    byte[] had = File.ReadAllBytes(full);
                    Color32[] hadPx = ButtonIconSteps.PixelsOfPng(had, out int hw, out int hh);
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (hadPx != null && hw == w && hh == h && Same(hadPx, px))
                    {
                        Mark(path, had);
                        upToDate++;
                        report.AppendLine($"same     {e.Name}: the file is its painter's picture");
                        continue;
                    }
                    if (!IconImportRules.IsPlaceholder(path, importer))
                    {
                        his++;
                        report.AppendLine($"his      {e.Name}: not what this step wrote: kept");
                        continue;
                    }
                }
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllBytes(full, png);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                Mark(path, png);
                if (existed) { rewritten++; report.AppendLine($"again    {e.Name}: its painter changed since the last bake ({w} x {h}, {how})"); }
                else { written++; report.AppendLine($"wrote    {e.Name}: {w} x {h} ({how})"); }
            }
            IconLibrary.Forget();   // the next ask reads the files
            report.AppendLine().AppendLine($"Stay drawn in code ({StaysInCode.Length}):");
            foreach (var (what, place, reason) in StaysInCode) report.AppendLine($"  {what} ({place}): {reason}");
        }
        catch (Exception ex)
        {
            problems.Add("the bake ran to its end (" + ex.Message + ")");
            Debug.LogException(ex);
        }
        string summary = $"{entries} pictures: {written} written, {rewritten} written again, {upToDate} already their painter's, {his} his (kept), " +
                         $"{photographed} photographed (no file); {StaysInCode.Length} stay drawn in code";
        report.AppendLine().AppendLine(summary);
        foreach (string p in problems) report.AppendLine("PROBLEM  " + p);
        WriteReport(folder, report);
        if (problems.Count == 0) Debug.Log($"{Tag} PASS: baked {summary}. Report: {folder}\n{report}");
        else Debug.LogError($"{Tag} FAILED: {problems.Count} picture(s) not baked ({string.Join("; ", problems.GetRange(0, Math.Min(4, problems.Count)))}). {summary}. Report: {folder}\n{report}");
    }

    [MenuItem(BakeMenu, true)]
    static bool CanBake() => !Application.isPlaying;

    [MenuItem(UndoMenu)]
    public static void UndoBake()
    {
        if (Application.isPlaying) { Debug.LogError(Tag + " FAILED: the undo is for Edit Mode (stop Play first)."); return; }
        int deleted = 0, kept = 0;
        try
        {
            foreach (IconLibrary.Entry e in Catalogue)
            {
                string path = IconLibrary.AssetPathOf(e.Name);
                if (!File.Exists(IconImportRules.FullPath(path))) continue;
                if (IconImportRules.IsPlaceholder(path, AssetImporter.GetAtPath(path) as TextureImporter))
                {
                    if (AssetDatabase.DeleteAsset(path)) deleted++;
                }
                else kept++;
            }
            IconLibrary.Forget();
            Debug.Log($"{Tag} PASS: the bake undone: {deleted} placeholder(s) deleted (the game draws them in code again), {kept} of his kept.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"{Tag} FAILED: the undo stopped ({ex.Message}); {deleted} deleted so far.");
        }
    }

    [MenuItem(UndoMenu, true)]
    static bool CanUndo() => !Application.isPlaying;

    // ------------------------------------------------------------------ Icons 2: after replacing a picture

    [MenuItem(PackMenu)]
    public static void PackAndCheck()
    {
        if (Application.isPlaying) { Debug.LogError(Tag + " FAILED: for Edit Mode (stop Play first)."); return; }
        ButtonIconSteps.Make();
        IconLibrary.Forget();
        IconChecks.Run();
    }

    [MenuItem(PackMenu, true)]
    static bool CanPack() => !Application.isPlaying;

    // ------------------------------------------------------------------ helpers (the Icons check uses them too)

    /// <summary>True for a notebook subject whose picture is a photo in UI/NotePhotos (no file is baked: the photo shows).</summary>
    public static bool Photographed(IconLibrary.Entry e) =>
        e.Family == "photo" && NotePhotos.HasPhoto(e.Name.Substring(NotePhotos.PhotoPrefix.Length));

    /// <summary>The painter's picture as pixels (rows bottom first), its size, or null and why.</summary>
    public static Color32[] Painted(IconLibrary.Entry e, out int w, out int h, out string how) => Painted(e, out w, out h, out how, out _);

    /// <summary>The same, and how its texture is sampled (LookOf: the file's import must give the same).</summary>
    public static Color32[] Painted(IconLibrary.Entry e, out int w, out int h, out string how, out string look)
    {
        w = h = 0;
        look = "";
        Sprite sprite = IconLibrary.Paint(e);
        if (sprite == null) { how = "its painter drew nothing"; return null; }
        try
        {
            Texture2D texture = sprite.texture;
            Rect r = sprite.rect;
            if (texture == null || r.x != 0f || r.y != 0f || (int)r.width != texture.width || (int)r.height != texture.height)
            {
                how = "its sprite isn't its whole texture";
                return null;
            }
            w = texture.width;
            h = texture.height;
            look = LookOf(texture);
            if (w != e.Width || h != e.Height) { how = $"drawn {w} x {h}, its entry says {e.Width} x {e.Height}"; return null; }
            return PixelsOf(texture, out how);
        }
        finally
        {
            Texture2D texture = sprite.texture;
            Object.DestroyImmediate(sprite);
            if (texture != null) Object.DestroyImmediate(texture);
        }
    }

    /// <summary>How a texture is sampled: its format (sRGB or not), filter, wrap, mip count and anisotropy, as one line.</summary>
    public static string LookOf(Texture texture) => texture == null ? "none"
        : $"{texture.graphicsFormat}, {texture.filterMode}, {texture.wrapMode}, {texture.mipmapCount} mip(s), aniso {texture.anisoLevel}";

    /// <summary>A texture's own 8-bit pixels (rows bottom first): read when it is readable, else copied off the GPU.</summary>
    public static Color32[] PixelsOf(Texture2D texture, out string how)
    {
        how = "";
        if (texture == null) { how = "no texture"; return null; }
        if (texture.format != TextureFormat.RGBA32) { how = $"its texture is {texture.format}, not RGBA32"; return null; }
        if (texture.isReadable) { how = "read"; return texture.GetPixels32(0); }
        if (SystemInfo.supportsAsyncGPUReadback)
        {
            AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(texture, 0);
            request.WaitForCompletion();
            if (!request.hasError)
            {
                var data = request.GetData<Color32>();
                if (data.Length == texture.width * texture.height) { how = "copied off the GPU"; return data.ToArray(); }
            }
        }
        how = "drawn through a render texture";
        return ThroughRenderTexture(texture);
    }

    static Color32[] ThroughRenderTexture(Texture2D texture)
    {
        RenderTexture rt = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture previous = RenderTexture.active;
        var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false, false);
        try
        {
            Graphics.Blit(texture, rt);
            RenderTexture.active = rt;
            copy.ReadPixels(new Rect(0f, 0f, texture.width, texture.height), 0, 0, false);
            copy.Apply(false, false);
            return copy.GetPixels32();
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(copy);
        }
    }

    // The GPU copy checked against a picture that stays readable (the bubble's tail: Barks draws it with Apply()), so a copy
    // that changed a byte can't write a single file.
    static bool ReadbackAgrees(out string why)
    {
        Sprite tail = IconLibrary.Paint(Barks.TailPicture);
        if (tail == null || tail.texture == null) { why = "the bubble's tail (the read check) drew nothing."; return false; }
        Texture2D texture = tail.texture;
        try
        {
            if (!texture.isReadable) { why = "the bubble's tail isn't readable any more: the read check has no reference."; return false; }
            Color32[] cpu = texture.GetPixels32(0);
            texture.Apply(false, true);   // now only the GPU has it, as with every other painter
            Color32[] gpu = PixelsOf(texture, out string how);
            if (gpu == null || !Same(cpu, gpu)) { why = $"the pixels {how} differ from the painter's (the read check, on the bubble's tail)."; return false; }
            why = $"The pixels are {how}, checked byte for byte against the bubble's tail.";
            return true;
        }
        finally
        {
            Object.DestroyImmediate(tail);
            Object.DestroyImmediate(texture);
        }
    }

    // The placeholder's fingerprint in its importer's userData (so the bake and the import know it as theirs), and the import
    // done again with the rule (a placeholder keeps the painter's edges: IconImportRules).
    static void Mark(string path, byte[] bytes)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        string mark = IconImportRules.PlaceholderMark + IconImportRules.Sha1(bytes);
        if (importer.userData == mark && IconImportRules.Mismatch(path, importer).Length == 0) return;
        importer.userData = mark;
        IconImportRules.Apply(path, importer);
        importer.SaveAndReimport();
    }

    /// <summary>Pixels (rows bottom first) as an 8-bit RGBA PNG.</summary>
    public static byte[] Png(Color32[] px, int w, int h)
    {
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
        try
        {
            texture.SetPixels32(px);
            texture.Apply(false, false);
            return texture.EncodeToPNG();
        }
        finally { Object.DestroyImmediate(texture); }
    }

    /// <summary>True when two pixel arrays are the same, byte for byte.</summary>
    public static bool Same(Color32[] a, Color32[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b || a[i].a != b[i].a) return false;
        return true;
    }

    public static string LogFolder(string what)
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Icons", what + "-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss")));
        Directory.CreateDirectory(folder);
        return folder;
    }

    public static void WriteReport(string folder, StringBuilder report)
    {
        try { File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString()); }
        catch (Exception e) { Debug.LogWarning(Tag + " the report could not be written: " + e.Message); }
    }
}
#endif
