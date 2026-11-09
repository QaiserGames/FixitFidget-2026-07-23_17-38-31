#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

// ---------------------------------------------------------------------------
// THE ICONS, EDIT-MODE CHECK (8 Nov 2026, Round 6; his call 7: icons as PNG files, one folder, one registry with the code-drawn
// picture as the fallback, a list for his art pass)
//
//   Fixit Fidget › Checks › Icons (edit mode)
//
// Proves, with no scene and no save, that the folder is the one place his art goes and that nothing on screen changed:
//   1. the folder: every file in its family's folder (Assets/Art/Resources/Icons/<family>/), named <family>-<what>, kebab-case;
//   2. every file's import is the rule (IconImportRules: his dropped-in files arrive right by themselves);
//   3. every picture the code asks for has a file or a painter: the code-drawn ones (IconBakeSteps.Catalogue) each draw at
//      their size and have their file (after Fixit Fidget › Art › Icons 1), read through the registry with the painter's shape;
//      the packed ones (the sheet's JSON) each have their file; the bench's tool icons (BenchCards.ToolKeys) each have theirs;
//   4. a placeholder is its painter's picture, byte for byte (the first run shows the same pictures); a file that isn't is his
//      (listed, never a failure);
//   5. the sprite asset is in step with the folder: every packed file is in its cell on the sheet (copied, or the cell made
//      from it: "src"), every cell in TextMesh Pro's default sprite asset at the JSON's rect, every JSON "file" the name
//      IconLibrary.FileOf gives (the Python script and the game agree), the six drinks 512 px (his format, the source of truth);
//   6. no file is unused: each is a code-drawn picture, a packed icon or a tool icon;
//   7. the list (Docs/Studio/art-placeholders.md) has a row for every file in the folder, and none for a file that isn't.
// Report: Logs/Icons/check-<time>/report.txt (every file and its status: placeholder, his, packed, tool).
// Last line: "[Icons] All N checks passed." or "[Icons] k of N checks FAILED.".
// ---------------------------------------------------------------------------
public static class IconChecks
{
    const string Tag = "[Icons]";
    static readonly Regex Kebab = new Regex("^[a-z0-9]+(-[a-z0-9]+)*$");

    [MenuItem("Fixit Fidget/Checks/Icons (edit mode)")]
    public static void Run()
    {
        var report = new StringBuilder("Icons (edit mode)\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n\n");
        int checks = 0, failures = 0;
        void Check(bool ok, string what)
        {
            checks++;
            if (!ok) failures++;
            report.AppendLine((ok ? "pass  " : "FAIL  ") + what);
        }
        void Note(string what) => report.AppendLine("note  " + what);
        string Few(List<string> list) => list.Count == 0 ? "" : ": " + string.Join(", ", list.Take(8)) + (list.Count > 8 ? $" (and {list.Count - 8} more)" : "");
        string folder = IconBakeSteps.LogFolder("check");
        var status = new SortedDictionary<string, string>(StringComparer.Ordinal);   // file name -> what it is now

        try
        {
            if (Application.isPlaying) { Check(false, "the check is for Edit Mode (stop Play first)"); Finish(); return; }
            IconLibrary.Forget();

            // ---------- 1. the folder
            string root = IconImportRules.FullPath(IconLibrary.AssetFolder);
            Check(Directory.Exists(root), $"the icons' folder is there ({IconLibrary.AssetFolder})");
            if (!Directory.Exists(root)) { Finish(); return; }
            var files = new Dictionary<string, string>(StringComparer.Ordinal);   // name -> asset path
            var misplaced = new List<string>();
            var strangers = new List<string>();
            foreach (string full in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                if (full.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(full).StartsWith(".", StringComparison.Ordinal)) continue;
                string rel = full.Substring(root.Length).Replace('\\', '/').TrimStart('/');
                if (!rel.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) { strangers.Add(rel); continue; }
                string name = Path.GetFileNameWithoutExtension(rel), family = rel.Contains("/") ? rel.Substring(0, rel.IndexOf('/')) : "";
                if (family != IconLibrary.FamilyOf(name) || Array.IndexOf(IconLibrary.Families, family) < 0 || !Kebab.IsMatch(name) || rel.Count(c => c == '/') != 1)
                    misplaced.Add(rel);
                files[name] = IconLibrary.AssetFolder + "/" + rel;
            }
            Check(misplaced.Count == 0, $"every file is in its family's folder, named <family>-<what> in kebab-case ({files.Count} files, {IconLibrary.Families.Length} families){Few(misplaced)}");
            Check(strangers.Count == 0, "the folder holds pictures only (PNG)" + Few(strangers));

            // ---------- 2. the import
            var wrong = new List<string>();
            foreach (var pair in files)
            {
                string mismatch = IconImportRules.Mismatch(pair.Value, AssetImporter.GetAtPath(pair.Value) as TextureImporter);
                if (mismatch.Length > 0) wrong.Add($"{pair.Key} ({mismatch})");
            }
            Check(wrong.Count == 0, $"every file's import is the rule (IconImportRules: Sprite, no compression, the painter's mipmaps and filter){Few(wrong)}");

            // ---------- 3 and 4. the code-drawn pictures
            var drawn = new Dictionary<string, IconLibrary.Entry>(StringComparer.Ordinal);
            var badEntries = new List<string>();
            foreach (IconLibrary.Entry e in IconBakeSteps.Catalogue)
            {
                if (drawn.ContainsKey(e.Name)) { badEntries.Add(e.Name + " (twice)"); continue; }
                drawn[e.Name] = e;
                if (!IconImportRules.IsCodeDrawn(e.Name) || !Kebab.IsMatch(e.Name)) badEntries.Add(e.Name + " (not a code-drawn family's name)");
            }
            Check(drawn.Count > 0 && badEntries.Count == 0, $"the code-drawn pictures have one name each, in a code-drawn family ({drawn.Count}){Few(badEntries)}");
            var cannotPaint = new List<string>();
            var noFile = new List<string>();
            var notFromFile = new List<string>();
            var unlike = new List<string>();
            var unmarked = new List<string>();
            var sampled = new List<string>();
            int placeholders = 0, his = 0, photos = 0;
            foreach (IconLibrary.Entry e in drawn.Values)
            {
                Color32[] painted = IconBakeSteps.Painted(e, out int w, out int h, out string how, out string look);
                if (painted == null) { cannotPaint.Add($"{e.Name} ({how})"); continue; }
                if (!files.TryGetValue(e.Name, out string path))
                {
                    if (IconBakeSteps.Photographed(e)) { photos++; status[e.Name] = "photographed (UI/NotePhotos): no file"; }
                    else noFile.Add(e.Name);
                    continue;
                }
                // Through the registry: the file, with the painter's shape (pixels per unit for its size).
                Sprite got = IconLibrary.Get(e);
                float scale = got != null && e.Width > 0 ? got.rect.width / e.Width : 0f;
                if (got == null || IconLibrary.SourceOf(e.Name) != IconLibrary.Source.File || !Mathf.Approximately(got.pixelsPerUnit, e.PixelsPerUnit * scale))
                    notFromFile.Add(e.Name);
                // Sampled as the painter's texture was: the same format, filter, wrap, mips and anisotropy (the import's rule).
                string fileLook = got != null ? IconBakeSteps.LookOf(got.texture) : "none";
                // 8 Nov 2026 (run 1, photo-someone): the importer drops an all-opaque alpha (R8G8B8 for an RGBA painter), and a
                // drawing declared with mipmaps may be painted without them; the file follows the import's rule, so those two
                // differences are the importer's, not a wrong setting.
                string lookLoose = Loose(look), fileLoose = Loose(fileLook);
                if (got != null && got.texture != null && got.texture.width == w && fileLoose != lookLoose) sampled.Add($"{e.Name} (painted: {look}; file: {fileLook})");
                byte[] bytes = File.ReadAllBytes(IconImportRules.FullPath(path));
                Color32[] filed = ButtonIconSteps.PixelsOfPng(bytes, out int fw, out int fh);
                bool same = filed != null && fw == w && fh == h && IconBakeSteps.Same(filed, painted);
                bool marked = IconImportRules.IsPlaceholder(path, AssetImporter.GetAtPath(path) as TextureImporter);
                if (marked && same) { placeholders++; status[e.Name] = "placeholder (its painter's picture)"; }
                else if (marked) unlike.Add(e.Name);
                else if (same) unmarked.Add(e.Name);
                else
                {
                    his++;
                    status[e.Name] = $"his ({fw} x {fh}" + (fw * e.Height != fh * e.Width ? $", NOT the painter's proportions {e.Width} x {e.Height}" : "") + ")";
                    if (fw * e.Height != fh * e.Width) Note($"{e.Name}: his file is {fw} x {fh}, the picture's place is {e.Width} x {e.Height}: it will be stretched");
                }
            }
            Check(cannotPaint.Count == 0, "every code-drawn picture's painter draws it at its size (the fallback works)" + Few(cannotPaint));
            Check(noFile.Count == 0, $"every code-drawn picture has its file ({drawn.Count - noFile.Count - photos} of {drawn.Count - photos}; {photos} are photos in UI/NotePhotos){(noFile.Count > 0 ? ": run Fixit Fidget › Art › Icons 1" : "")}{Few(noFile)}");
            Check(notFromFile.Count == 0, "the registry reads each from its file, at the painter's size (IconLibrary.Get: the file, its pixels per unit scaled to the painter's)" + Few(notFromFile));
            Check(sampled.Count == 0, "every file's texture is sampled as its painter's was (format, filter, wrap, mipmaps, anisotropy)" + Few(sampled));
            Check(unlike.Count == 0, $"every placeholder is its painter's picture, byte for byte ({placeholders}; the first run shows the same pictures){(unlike.Count > 0 ? ": a painter changed since the bake: run Icons 1 again" : "")}{Few(unlike)}");
            Check(unmarked.Count == 0, "every file that is its painter's picture is marked a placeholder (imported with the painter's edges)" + (unmarked.Count > 0 ? ": run Icons 1 to mark it" : "") + Few(unmarked));
            Note($"code-drawn: {placeholders} placeholders, {his} his, {photos} photographed, {noFile.Count} without a file");

            // ---------- 5. the packed icons and the sheet
            ButtonIconSteps.Sheet sheet = ButtonIconSteps.ReadSheet();
            Check(sheet != null && sheet.icons != null && sheet.icons.Length > 0, $"the sheet's JSON reads ({ButtonIconSteps.JsonPath})");
            var packedFiles = new HashSet<string>(StringComparer.Ordinal);
            if (sheet != null && sheet.icons != null)
            {
                var ruleDiffers = new List<string>();
                var missingFiles = new List<string>();
                var offSheet = new List<string>();
                var notInAsset = new List<string>();
                var notFromSheet = new List<string>();
                var drinks = new List<string>();
                // (The size first, the read after: an out variable inside a ?: is never definitely assigned, CS0165.)
                int sw = 0, sh = 0;
                Color32[] sheetPx = null;
                if (File.Exists(ButtonIconSteps.PngPath)) sheetPx = ButtonIconSteps.PixelsOfPng(File.ReadAllBytes(ButtonIconSteps.PngPath), out sw, out sh);
                Check(sheetPx != null && sw == sheet.width && sh == sheet.height, $"the sheet is the JSON's size ({sheet.width} x {sheet.height})");
                TMP_SpriteAsset asset = TMP_Settings.instance != null ? TMP_Settings.defaultSpriteAsset : null;
                Check(asset != null && AssetDatabase.GetAssetPath(asset) == ButtonIconSteps.AssetPath, $"TextMesh Pro's default sprite asset is the icons' ({ButtonIconSteps.AssetPath}: Button icons - Make)");
                foreach (ButtonIconSteps.Entry e in sheet.icons)
                {
                    if (e == null || string.IsNullOrEmpty(e.name)) continue;
                    string stem = IconLibrary.FileOf(e.name);
                    string rule = stem.Length > 0 ? IconLibrary.FamilyOf(stem) + "/" + stem + ".png" : "";
                    if (rule.Length == 0 || e.file != rule) ruleDiffers.Add($"{e.name} ({e.file} / {rule})");
                    if (stem.Length > 0) packedFiles.Add(stem);
                    string full = ButtonIconSteps.FileOf(e);
                    if (full.Length == 0 || !File.Exists(full)) { missingFiles.Add(e.name); continue; }
                    byte[] bytes = File.ReadAllBytes(full);
                    Color32[] filed = ButtonIconSteps.PixelsOfPng(bytes, out int fw, out int fh);
                    bool placeholder = !string.IsNullOrEmpty(e.drawn) && IconImportRules.Sha1(bytes) == e.drawn;
                    status[stem] = (placeholder ? "packed, placeholder" : "packed, his") + $" ({fw} x {fh}; its cell {e.w} x {e.h})";
                    if (e.name.StartsWith("drink_", StringComparison.Ordinal) && (fw != 512 || fh != 512)) drinks.Add($"{stem} {fw} x {fh}");
                    bool inCell;
                    if (filed != null && fw == e.w && fh == e.h) inCell = sheetPx != null && SameCell(sheetPx, sheet.width, sheet.height, e, filed);
                    else inCell = e.src == IconImportRules.Sha1(bytes);
                    if (!inCell) offSheet.Add(e.name);
                    int i = asset != null ? asset.GetSpriteIndexFromName(e.name) : -1;
                    GlyphRect r = i >= 0 ? asset.spriteCharacterTable[i].glyph.glyphRect : default;
                    if (i < 0 || r.x != e.x || r.width != e.w || r.height != e.h || r.y != sheet.height - (e.y + e.h)) notInAsset.Add(e.name);
                    if (IconLibrary.Packed(e.name) == null || IconLibrary.SourceOf(e.name) != IconLibrary.Source.Sheet) notFromSheet.Add(e.name);
                }
                Check(ruleDiffers.Count == 0, "every packed icon's file is the one IconLibrary.FileOf names (draw_button_icons.py's file_of: the same rule)" + Few(ruleDiffers));
                Check(missingFiles.Count == 0, $"every packed icon has its file ({sheet.icons.Length - missingFiles.Count} of {sheet.icons.Length}){(missingFiles.Count > 0 ? ": run Tools/UI/draw_button_icons.py" : "")}{Few(missingFiles)}");
                Check(offSheet.Count == 0, "every packed file is on the sheet in its cell (copied, or the cell made from it): the sheet is the folder's" + (offSheet.Count > 0 ? ": run Fixit Fidget › Art › Icons 2 (or UI › Button icons - Make)" : "") + Few(offSheet));
                Check(notInAsset.Count == 0, "every packed icon is in TextMesh Pro's sprite asset at its cell (the text draws the folder's picture)" + (notInAsset.Count > 0 ? ": run Button icons - Make" : "") + Few(notInAsset));
                Check(notFromSheet.Count == 0, "every packed icon as an Image is cut from that sheet (IconLibrary.Packed: an Image and a line show one drawing)" + Few(notFromSheet));
                Check(drinks.Count == 0, "the six drinks' files are 512 x 512 (his format, the source of truth; their cells 128)" + Few(drinks));
            }

            // ---------- the tools
            var noTool = new List<string>();
            var toolFiles = new HashSet<string>(StringComparer.Ordinal);
            foreach (string key in BenchCards.ToolKeys)
            {
                string name = IconLibrary.ToolName(key);
                toolFiles.Add(name);
                if (!files.ContainsKey(name) || !BenchCards.HasIcon(key)) noTool.Add($"{key} ({name})");
                else status[name] = "tool (the Blender lead's render)";
            }
            Check(noTool.Count == 0, $"every bench icon key has its file in the tool family ({BenchCards.ToolKeys.Length}: RepairChecklist's steps, each device's part and cover){Few(noTool)}");

            // ---------- 6. no file unused
            var unused = files.Keys.Where(n => !drawn.ContainsKey(n) && !packedFiles.Contains(n) && !toolFiles.Contains(n)).ToList();
            Check(unused.Count == 0, "no file is unused: each is a code-drawn picture, a packed icon or a tool icon" + Few(unused));
            var shadowed = drawn.Values.Where(e => files.ContainsKey(e.Name) && IconBakeSteps.Photographed(e)).Select(e => e.Name).ToList();
            if (shadowed.Count > 0) Note($"these drawings have files but their subject's photo (UI/NotePhotos) is what shows: {string.Join(", ", shadowed)}");

            // ---------- 7. the list for his art pass
            string doc = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Studio", "art-placeholders.md"));
            Check(File.Exists(doc), "the list is there (Docs/Studio/art-placeholders.md)");
            if (File.Exists(doc))
            {
                string text = File.ReadAllText(doc);
                var listed = new HashSet<string>(Regex.Matches(text, @"`([a-z0-9]+(?:-[a-z0-9]+)*)\.png`").Cast<Match>().Select(m => m.Groups[1].Value), StringComparer.Ordinal);
                var unlisted = files.Keys.Where(n => !listed.Contains(n)).ToList();
                var gone = listed.Where(n => Array.IndexOf(IconLibrary.Families, IconLibrary.FamilyOf(n)) >= 0 && !files.ContainsKey(n)
                                             && !drawn.ContainsKey(n)).ToList();
                Check(unlisted.Count == 0, $"the list has a row for every file in the folder ({files.Count - unlisted.Count} of {files.Count})" + Few(unlisted));
                Check(gone.Count == 0, "the list names no picture the game doesn't have" + Few(gone));
            }

            report.AppendLine().AppendLine("Every file and what it is now:");
            foreach (var pair in status) report.AppendLine($"  {pair.Key,-34} {pair.Value}");
        }
        catch (Exception ex)
        {
            Check(false, "the check ran to its end (" + ex.Message + ")");
            Debug.LogException(ex);
        }
        finally { IconLibrary.Forget(); }
        Finish();

        void Finish()
        {
            report.AppendLine().AppendLine($"{checks} checks, {failures} failed.");
            IconBakeSteps.WriteReport(folder, report);
            if (failures == 0) Debug.Log($"{Tag} All {checks} checks passed. {folder}\n{report}");
            else Debug.LogError($"{Tag} {failures} of {checks} checks FAILED. {folder}\n{report}");
        }
    }

    // True when the sheet's cell (JSON rect, top-left origin) holds exactly these pixels (rows bottom first).
    static bool SameCell(Color32[] sheet, int width, int height, ButtonIconSteps.Entry e, Color32[] cell)
    {
        int bottom = height - (e.y + e.h);
        for (int row = 0; row < e.h; row++)
            for (int col = 0; col < e.w; col++)
            {
                Color32 a = sheet[(bottom + row) * width + e.x + col], b = cell[row * e.w + col];
                if (a.r != b.r || a.g != b.g || a.b != b.b || a.a != b.a) return false;
            }
        return true;
    }

    /// <summary>A texture's look with the importer's own liberties taken out: the alpha channel's presence and the mip count.</summary>
    static string Loose(string look) =>
        System.Text.RegularExpressions.Regex.Replace(look.Replace("R8G8B8A8_SRGB", "R8G8B8_SRGB").Replace("R8G8B8A8_UNorm", "R8G8B8_UNorm"), @", \d+ mip\(s\)", "");
}
#endif
