#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;

// ---------------------------------------------------------------------------
// BUTTON ICONS (19 Oct 2026, playtest 7)
//
// His girlfriend is dyslexic and plays on a PlayStation pad: "Instead of writing out square, just put the icon." "I like how
// you gotta see what button you press, but I can't read fast enough. So icons would look better." From today every button
// name the game shows is a TextMesh Pro sprite (PadInput.Label, ControlHints: `<sprite name="ps_cross">`), and this step
// makes the asset those tags draw from:
//
//   Fixit Fidget › UI › Button icons - Make the icon sprite asset and TextMesh Pro's default (with Undo)
//     1. sets the sheet's importer (Tools/UI/draw_button_icons.py wrote it: no compression, no mipmaps, alpha is
//        transparency, not readable);
//     2. builds a TMP_SpriteAsset at Assets/Data/Resources/UI/ButtonIcons/Button icons.asset: the sheet as its sprite
//        sheet, a material on the TextMeshPro/Sprite shader as a sub-asset, one glyph and one named character per entry
//        of button_icons.json (the JSON's rects are top-left origin; TMP's glyph rects are bottom-left, so y is flipped);
//     3. sets its metrics so an icon sits on the text line at about 1.6 x the cap height of the UI font (the icon's
//        middle on the middle of the cap band), whatever size the text is;
//     4. makes it TextMesh Pro's default sprite asset (TMP Settings' m_defaultSpriteAsset, through a SerializedObject),
//        remembering the old default for the undo.
//   Fixit Fidget › UI › Button icons - Undo
//     puts the old default back and removes the asset. The game then shows the words again (PadInput.Word: the fallback
//     when the default sprite asset is missing or lacks a name), never a raw tag.
//
// Why a sprite asset and not images beside the text: a tag inside the string goes everywhere a word went (the prompt line,
// the strip, the replies' plates, the tickets, the phone's hint), in one change, and scales with the text.
//
// THE LABELS READ (1 Nov 2026, his playtest; N024: "it's literally impossible for me to read L1 or R1 to take a cup"; N037:
// "I can't see what that button is for, what's left"). The sheet draws every pad label by its letters' height now and the
// three word pills wide (draw_button_icons.py, its header). After pulling a new sheet, run the Make step above again: it
// rebuilds the asset from the JSON, and the JSON's rects for Options, Share and Create have moved.
//   Fixit Fidget › UI › Button icons - Check the pad labels' height (edit mode, photographed)
//     reads the JSON's label heights and the asset's point size: every pad label at least LabelFloor px tall beside
//     SmallestText px words (the HUD's smallest), and the asset the same as the sheet (no stale rect). It writes
//     Logs/ButtonIcons/labels-<time>/labels.png (every labelled icon at its size beside 22, 24 and 30 px words, a 12 px gold
//     bar beside each for scale) and report.txt. Last line: "[Button icons] Labels: All N checks passed." or "... FAILED.".
//
// THE CHIPS' SIZE (7 Nov 2026, Round 3; his 6 Nov playtest, Day 1's first screen: "the icons were brighter and bigger than the
// notes were on the top left. Like Grace's icons were enormous"). The note chips (note_*: the Now line's, the pins', the goal's
// second café on Day 1's card and the star toasts, the notebook's Tonight entry) are 208 px on the sheet, 1.625 x a disc, and
// this step drew every icon at its sheet size: a chip came out about 46 px beside the card's 26 px words (2.6 x the capitals),
// while the line's box is set for the 128 px discs, so it poked about 9 px into the lines above and below (it covered "Gr" of
// "Grace is on her way."). Now each note chip's glyph has a scale (ChipScale: KindChip / its height, 144 / 208), so it draws at
// the notebook's kind chips' size, the ones he praised that night ("now it's just more icons, less words"): about 32 px beside
// 26 px words, centred on the cap band like every icon (its bearing is worked out for the scale), clear of the lines above and
// below. Every chip drawn as text shrinks together; a chip drawn as an Image (NoteIcons.SpriteOf: the phone's pictures) is cut
// from the sheet's pixels and keeps its own size. Fixit Fidget › Checks › Note icons measures it in a line (its height rule).
// And the sheet is 2048 x 2560 since 7 Nov (its new rows under the old: the press glyphs, the Shop's and Details' pictures, the
// pause phone's tiles), so the importer takes up to 4096 (it took 2048, which would have shrunk the taller sheet).
//
// THE SHEET FROM THE FOLDER (8 Nov 2026, Round 6; his 7 Nov "I will be reworking on all the artwork so make sure to have all
// those as placeholders, for example the icons of the apps, the icons on the beverage machine"; his call 7, icons as files).
// Every icon on the sheet is a file in Assets/Art/Resources/Icons/<family>/ (draw_button_icons.py writes them; the JSON names
// each one's "file"), and Make now starts by packing the FOLDER into the sheet (PackFolder): each file goes into its icon's
// cell, so his workflow is "draw over a file, run Make, done".
//   * A file the cell's size is copied in as it is (a placeholder is the cell exactly, so packing them gives back the very
//     same sheet and the step writes nothing: nothing on screen changes).
//   * A file of another size is shrunk (or grown) to the cell, an area average with its alpha weighing its colour (no dark
//     fringe): the drinks' 512 px files (his format) go into their 128 px cells. The JSON's "src" is the fingerprint of the
//     file a cell was made from, so a cell is only made again when its file changed (the placeholders' drink cells stay the
//     drawing as the script drew it at 128, exactly as today).
//   * A cell whose file is missing keeps its picture, and the step says so (the Icons check fails it).
// The old sheet is copied to Logs/ButtonIcons/ before it is written over (the file's undo; git is the other).
// ---------------------------------------------------------------------------
public static class ButtonIconSteps
{
    public const string Folder = "Assets/Data/Resources/UI/ButtonIcons";
    public const string PngPath = Folder + "/button_icons.png";
    public const string JsonPath = Folder + "/button_icons.json";
    /// <summary>The sprite asset the step makes (and the undo removes).</summary>
    public const string AssetPath = Folder + "/Button icons.asset";
    /// <summary>An icon's height on the line, as a share of the UI font's cap height.</summary>
    // 20 Oct, the first lab photos on his Mac: at 1.25 the discs drew about as tall as the capitals, so the letter inside one
    // (A, B, R) was ~8 px: an icon a dyslexic reader has to squint at. 1.6 makes a disc ~27 px beside 24 px text, its letter
    // ~12 px, still inside the line (a 24 px line is ~28 px tall).
    public const float IconToCapHeight = 1.6f;
    /// <summary>The tallest icon on the sheet (the discs and keycaps), sheet pixels: it is the one drawn at IconToCapHeight.</summary>
    public const float TallestIcon = 128f;
    /// <summary>7 Nov 2026 (3.6): the notebook's kind chips' height on the sheet (kind_*, 144 px): every note chip draws at it.</summary>
    public const float KindChip = 144f;
    /// <summary>The note chips (note_*), drawn as text at the kind chips' size (THE CHIPS' SIZE, in the header).</summary>
    public const string NoteChipPrefix = "note_";
    /// <summary>The sheet's largest side the importer keeps (7 Nov 2026: 2048 x 2560).</summary>
    public const int MaxSheetSide = 4096;

    /// <summary>
    /// 7 Nov 2026 (3.6): the glyph scale an icon of this name and height draws at in a line: a note chip taller than the kind
    /// chips at KindChip / its height (144 / 208 = 0.69), so it draws at a kind chip's size; every other icon at 1.
    /// </summary>
    public static float ChipScale(string name, float height) =>
        !string.IsNullOrEmpty(name) && name.StartsWith(NoteChipPrefix, StringComparison.Ordinal) && height > KindChip ? KindChip / height : 1f;

    const string MakeMenu = "Fixit Fidget/UI/Button icons - Make the icon sprite asset and TextMesh Pro's default (with Undo)";
    const string UndoMenu = "Fixit Fidget/UI/Button icons - Undo (put TMP's old default back, remove the asset)";
    // The old default sprite asset (its GUID, "" for none), kept for the undo (EditorPrefs: per machine, like the step).
    const string PreviousDefaultKey = "FixitFidget.ButtonIcons.PreviousDefault";
    const string PreviousDefaultKnownKey = "FixitFidget.ButtonIcons.PreviousDefaultKnown";

    // The JSON the Python script writes: the sheet's size and one entry per icon, top-left origin; a pad label's letters' height
    // on the sheet (label_h, 1 Nov 2026), 0 for an icon that is a shape. 8 Nov 2026 (Round 6): each icon's file in the icons'
    // folder (relative, "glyph/glyph-ps-cross.png"), the fingerprint of the placeholder the script wrote (drawn: so the script
    // never overwrites his) and of the file a resized cell was made from (src).
    [Serializable] public class Entry { public string name; public int x, y, w, h; public float label_h; public string file, drawn, src; }
    [Serializable] public class Sheet { public string png, origin, font; public int width, height; public Entry[] icons; }

    /// <summary>The sheet's JSON, or null (the Icons check reads it too).</summary>
    public static Sheet ReadSheet() => File.Exists(JsonPath) ? JsonUtility.FromJson<Sheet>(File.ReadAllText(JsonPath)) : null;

    const string CheckMenu = "Fixit Fidget/UI/Button icons - Check the pad labels' height (edit mode, photographed)";
    /// <summary>1 Nov 2026: a pad label is at least this tall (px on a 1080p screen) beside the HUD's smallest words.</summary>
    public const float LabelFloor = 12f, SmallestText = 22f;

    [MenuItem(MakeMenu)]
    public static void Make()   // 8 Nov 2026: public, so Art › Icons 2 runs it
    {
        try
        {
            // 7 Nov 2026 (the queue's lesson 4): every way out ends on one line, "[Button icons] PASS: ..." or "[Button icons] FAILED: ...".
            if (Application.isPlaying) { Debug.LogError("[Button icons] FAILED: not during Play mode."); return; }
            var log = new StringBuilder();
            if (!File.Exists(JsonPath) || !File.Exists(PngPath))
            {
                Debug.LogError($"[Button icons] FAILED: {PngPath} and {JsonPath} are made by Tools/UI/draw_button_icons.py (python3, Pillow). Run it, then this step.");
                return;
            }
            Sheet sheet = JsonUtility.FromJson<Sheet>(File.ReadAllText(JsonPath));
            if (sheet == null || sheet.icons == null || sheet.icons.Length == 0 || sheet.width <= 0 || sheet.height <= 0)
            {
                Debug.LogError("[Button icons] FAILED: the JSON has no icons (or no size).");
                return;
            }
            var failed = new List<string>();

            // 0. 8 Nov 2026 (Round 6): the icons' folder packed into the sheet (THE SHEET FROM THE FOLDER, in the header).
            PackFolder(sheet, log, failed);

            // 1. The sheet's importer.
            ImportSheet(log);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(PngPath);
            if (texture == null) { Debug.LogError("[Button icons] FAILED: the sheet did not import as a texture: " + PngPath); return; }
            if (texture.width != sheet.width || texture.height != sheet.height)
                Debug.LogWarning($"[Button icons] The texture is {texture.width} x {texture.height} but the JSON says {sheet.width} x {sheet.height}: the rects are flipped by the JSON's height.");

            // 2. The sprite asset (made once; rebuilt in place after a new sheet, so references to it hold).
            bool made = false;
            var spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(AssetPath);
            if (spriteAsset == null)
            {
                spriteAsset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                AssetDatabase.CreateAsset(spriteAsset, AssetPath);
                made = true;
            }
            Undo.RecordObject(spriteAsset, "Button icons");
            // The version first: UpdateLookupTables treats an asset with a material and no version as a legacy one and
            // rebuilds its tables from the (empty) legacy list, which would throw the entries below away.
            var so = new SerializedObject(spriteAsset);
            SerializedProperty version = so.FindProperty("m_Version");
            if (version != null) { version.stringValue = "1.1.0"; so.ApplyModifiedPropertiesWithoutUndo(); }
            else Debug.LogWarning("[Button icons] TMP_SpriteAsset has no m_Version field in this TextMesh Pro: if the icons come out empty, say so.");

            spriteAsset.spriteSheet = texture;
            Material material = spriteAsset.material;
            Shader shader = Shader.Find("TextMeshPro/Sprite");
            if (shader == null) { Debug.LogError("[Button icons] FAILED: the TextMeshPro/Sprite shader is missing (TMP Essentials not imported?)."); return; }
            if (material == null)
            {
                material = new Material(shader) { name = "Button icons (sprite material)", hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(material, spriteAsset);
                spriteAsset.material = material;
                log.AppendLine("  a material on TextMeshPro/Sprite, as a sub-asset");
            }
            else if (material.shader != shader) material.shader = shader;
            material.SetTexture(ShaderUtilities.ID_MainTex, texture);

            // 3. The metrics. The sprite asset's point size is the "em" its glyph units are read against: a glyph of
            // height h draws at h * (fontSize / pointSize) px. The tallest icon (128) should draw at IconToCapHeight x the
            // UI font's cap height, so pointSize = 128 / (IconToCapHeight x capHeight in em). Each icon is centred on the cap band:
            // its top sits at h/2 + capHeight/2 above the baseline (bearingY), which for a disc puts a tenth of it under
            // the line, like a lower-case descender would.
            float capEm = CapHeightEm(out string capFrom);
            float pointSize = TallestIcon / (IconToCapHeight * capEm);
            float capPx = TallestIcon / IconToCapHeight;   // the cap height in sheet pixels at that point size
            FaceInfo face = spriteAsset.faceInfo;
            face.pointSize = pointSize;
            face.scale = 1f;
            face.ascentLine = TallestIcon / 2f + capPx / 2f;
            face.descentLine = -(TallestIcon / 2f - capPx / 2f);
            face.baseline = 0f;
            face.lineHeight = TallestIcon * 1.1f;
            spriteAsset.faceInfo = face;

            // The glyphs and the characters, one each per entry; TMP's rects are bottom-left origin.
            List<TMP_SpriteGlyph> glyphs = spriteAsset.spriteGlyphTable;
            List<TMP_SpriteCharacter> characters = spriteAsset.spriteCharacterTable;
            glyphs.Clear();
            characters.Clear();
            var seen = new HashSet<string>();
            uint index = 0;
            int chips = 0;
            foreach (Entry e in sheet.icons)
            {
                if (e == null || string.IsNullOrEmpty(e.name) || e.w <= 0 || e.h <= 0) continue;
                if (!seen.Add(e.name)) { Debug.LogWarning("[Button icons] Duplicate icon name skipped: " + e.name); continue; }
                var glyph = new TMP_SpriteGlyph();
                glyph.index = index;
                // 7 Nov 2026 (3.6, THE CHIPS' SIZE): a note chip draws at the kind chips' size. TextMesh Pro scales a sprite's
                // metrics by its glyph's scale, its bearing too, so the bearing is set for the scale: the chip's middle stays on
                // the middle of the cap band (its top at h/2 x scale + capPx/2 above the baseline, as a kind chip's is).
                float scale = ChipScale(e.name, e.h);
                if (scale < 1f) chips++;
                glyph.metrics = new GlyphMetrics(e.w, e.h, 0f, e.h / 2f + capPx / (2f * scale), e.w);
                glyph.glyphRect = new GlyphRect(e.x, sheet.height - (e.y + e.h), e.w, e.h);
                glyph.scale = scale;
                glyph.atlasIndex = 0;
                glyphs.Add(glyph);
                var character = new TMP_SpriteCharacter(0xFFFE, glyph);
                character.glyphIndex = glyph.index;
                character.name = e.name;
                character.scale = 1f;
                characters.Add(character);
                index++;
            }
            spriteAsset.UpdateLookupTables();
            int probe = spriteAsset.GetSpriteIndexFromName("ps_cross");
            EditorUtility.SetDirty(spriteAsset);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            log.AppendLine($"  {characters.Count} icons on {texture.width} x {texture.height}; point size {pointSize:0.0} (cap height {capEm:0.000} em from {capFrom}): a disc draws at {IconToCapHeight:0.00} x the cap height");
            log.AppendLine($"  {chips} note chip(s) drawn at the kind chips' size ({KindChip:0} of their 208 px: about {KindChip / pointSize * 26f:0} px beside 26 px words)");
            if (probe < 0) failed.Add("the lookup can't find \"ps_cross\" after the build: the names won't resolve (say so)");

            // 4. TextMesh Pro's default sprite asset, with the old one remembered for the undo.
            TMP_Settings settings = TMP_Settings.instance;
            if (settings == null)
                failed.Add("TMP Settings (Assets/TextMesh Pro/Resources/TMP Settings.asset) is missing: the tags won't resolve until the asset is TMP's default sprite asset");
            else
            {
                var settingsObject = new SerializedObject(settings);
                SerializedProperty defaultSprite = settingsObject.FindProperty("m_defaultSpriteAsset");
                if (defaultSprite == null)
                    failed.Add("TMP Settings has no m_defaultSpriteAsset field in this TextMesh Pro: set Default Sprite Asset to Button icons by hand (Edit › Project Settings › TextMesh Pro › Settings)");
                else
                {
                    if (!EditorPrefs.GetBool(PreviousDefaultKnownKey, false))
                    {
                        var old = defaultSprite.objectReferenceValue;
                        string oldPath = old != null ? AssetDatabase.GetAssetPath(old) : "";
                        EditorPrefs.SetString(PreviousDefaultKey, string.IsNullOrEmpty(oldPath) ? "" : AssetDatabase.AssetPathToGUID(oldPath));
                        EditorPrefs.SetBool(PreviousDefaultKnownKey, true);
                        log.AppendLine("  TMP's default sprite asset was " + (old != null ? old.name : "none") + " (remembered for the undo)");
                    }
                    Undo.RecordObject(settings, "Button icons as TMP's default sprite asset");
                    defaultSprite.objectReferenceValue = spriteAsset;
                    settingsObject.ApplyModifiedProperties();
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                    log.AppendLine("  TMP Settings › Default Sprite Asset = Button icons");
                }
            }
            if (failed.Count > 0)
                Debug.LogError($"[Button icons] FAILED: {string.Join("; ", failed)}. {(made ? "Made" : "Rebuilt")} {AssetPath} all the same:\n{log}");
            else
                Debug.Log($"[Button icons] PASS: {(made ? "made" : "rebuilt")} {AssetPath} from the sheet ({characters.Count} icons):\n{log}" +
                          "Check: Fixit Fidget › Checks › Controller (Play Mode) and any HUD photo: button names are icons, never words or raw <sprite> tags.");
        }
        catch (Exception e)
        {
            Debug.LogError("[Button icons] FAILED: " + e.Message);
            Debug.LogException(e);
        }
    }

    [MenuItem(MakeMenu, true)]
    static bool CanMake() => !Application.isPlaying;

    [MenuItem(UndoMenu)]
    static void UndoStep()
    {
        try
        {
            if (Application.isPlaying) { Debug.LogError("[Button icons] Not during Play mode."); return; }
            TMP_Settings settings = TMP_Settings.instance;
            if (settings != null)
            {
                var settingsObject = new SerializedObject(settings);
                SerializedProperty defaultSprite = settingsObject.FindProperty("m_defaultSpriteAsset");
                if (defaultSprite != null)
                {
                    TMP_SpriteAsset old = null;
                    string guid = EditorPrefs.GetString(PreviousDefaultKey, "");
                    if (!string.IsNullOrEmpty(guid)) old = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(AssetDatabase.GUIDToAssetPath(guid));
                    Undo.RecordObject(settings, "Button icons undone");
                    defaultSprite.objectReferenceValue = old;
                    settingsObject.ApplyModifiedProperties();
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                }
                EditorPrefs.DeleteKey(PreviousDefaultKey);
                EditorPrefs.DeleteKey(PreviousDefaultKnownKey);
            }
            bool removed = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(AssetPath) != null && AssetDatabase.DeleteAsset(AssetPath);
            Debug.Log($"[Button icons] Undone: TMP's default sprite asset put back; {(removed ? "the asset removed" : "no asset to remove")}. The game shows the words again (PadInput.Word).");
        }
        catch (Exception e)
        {
            Debug.LogError("[Button icons] " + e.Message);
        }
    }

    [MenuItem(UndoMenu, true)]
    static bool CanUndo() => !Application.isPlaying && AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(AssetPath) != null;

    // ------------------------------------------------------------------ 1 Nov 2026: the pad labels' height

    [MenuItem(CheckMenu)]
    static void CheckLabels()
    {
        const string tag = "[Button icons] Labels: ";
        int checks = 0, failures = 0;
        var report = new StringBuilder();
        void Check(bool ok, string what)
        {
            checks++;
            if (!ok) failures++;
            report.AppendLine((ok ? "PASS  " : "FAIL  ") + what);
        }
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "ButtonIcons", "labels-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss")));
        try
        {
            Directory.CreateDirectory(folder);
            Sheet sheet = File.Exists(JsonPath) ? JsonUtility.FromJson<Sheet>(File.ReadAllText(JsonPath)) : null;
            Check(sheet != null && sheet.icons != null && sheet.icons.Length > 0, $"the sheet's JSON reads ({JsonPath})");
            var asset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(AssetPath);
            Check(asset != null && asset.faceInfo.pointSize > 0f, $"the sprite asset is made ({AssetPath}: Button icons - Make)");
            if (sheet == null || sheet.icons == null || asset == null || asset.faceInfo.pointSize <= 0f) { Finish(); return; }
            float pointSize = asset.faceInfo.pointSize;
            report.AppendLine($"note  the asset's point size {pointSize:0.0}: a sheet pixel is {SmallestText / pointSize:0.000} px beside {SmallestText:0} px words");

            // The asset is the sheet as drawn (a sheet pulled without running Make shows old rects' pictures).
            var stale = new List<string>();
            foreach (Entry e in sheet.icons)
            {
                if (e == null || string.IsNullOrEmpty(e.name)) continue;
                int i = asset.GetSpriteIndexFromName(e.name);
                if (i < 0) { stale.Add(e.name + " (missing)"); continue; }
                GlyphRect r = asset.spriteCharacterTable[i].glyph.glyphRect;
                if (r.x != e.x || r.width != e.w || r.height != e.h || r.y != sheet.height - (e.y + e.h)) stale.Add(e.name);
            }
            Check(stale.Count == 0, "the sprite asset is the sheet as drawn" + (stale.Count > 0 ? $": {stale.Count} differ ({string.Join(", ", stale.GetRange(0, Math.Min(8, stale.Count)))}): run Button icons - Make" : ""));

            // Every pad label at least LabelFloor px tall beside SmallestText px words.
            var labelled = new List<Entry>();
            foreach (Entry e in sheet.icons) if (e != null && e.label_h > 0f) labelled.Add(e);
            Check(labelled.Count >= 20, $"the sheet says how tall each pad label is ({labelled.Count} labels)");
            var under = new List<string>();
            float smallest = float.MaxValue;
            string smallestName = "";
            foreach (Entry e in labelled)
            {
                float px = e.label_h * SmallestText / pointSize;
                report.AppendLine($"note  {e.name,-12} label {px:0.0} px at {SmallestText:0}, {e.label_h * 24f / pointSize:0.0} at 24, {e.label_h * 30f / pointSize:0.0} at 30");
                if (px < smallest) { smallest = px; smallestName = e.name; }
                if (px < LabelFloor) under.Add($"{e.name} {px:0.0}");
            }
            Check(under.Count == 0 && labelled.Count > 0, $"every pad label is at least {LabelFloor:0} px tall beside {SmallestText:0} px words (smallest {smallest:0.0} px, {smallestName})" +
                (under.Count > 0 ? "; under: " + string.Join(", ", under) : ""));
            foreach (string name in new[] { "ps_l1", "ps_r1", "ps_create" })
                Check(labelled.Exists(e => e.name == name), $"{name} is a labelled pill (the three he couldn't read)");

            // The photo: every labelled icon at its size beside 22, 24 and 30 px words, from the sheet's own pixels.
            if (File.Exists(PngPath))
            {
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                source.LoadImage(File.ReadAllBytes(PngPath));
                string png = Path.Combine(folder, "labels.png");
                File.WriteAllBytes(png, Preview(source, sheet, labelled, pointSize));
                UnityEngine.Object.DestroyImmediate(source);
                report.AppendLine("note  photographed: " + png);
            }
        }
        catch (Exception e)
        {
            Check(false, "the check ran to its end (" + e.Message + ")");
            Debug.LogException(e);
        }
        Finish();

        void Finish()
        {
            report.AppendLine();
            report.AppendLine($"{checks} checks, {failures} failed.");
            try { File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString()); }
            catch (Exception e) { Debug.LogWarning(tag + "the report could not be written: " + e.Message); }
            if (failures == 0) Debug.Log($"{tag}All {checks} checks passed. {folder}\n{report}");
            else Debug.LogError($"{tag}{failures} of {checks} checks FAILED. {folder}\n{report}");
        }
    }

    [MenuItem(CheckMenu, true)]
    static bool CanCheckLabels() => !Application.isPlaying;

    // Each labelled icon shrunk to its size beside 22, 24 and 30 px words (an area average of the sheet's pixels: what a line
    // draws, near enough), on the HUD's dark band, with a 12 px gold bar beside each for scale. Rows of 3 columns.
    static byte[] Preview(Texture2D source, Sheet sheet, List<Entry> labelled, float pointSize)
    {
        float[] sizes = { SmallestText, 24f, 30f };
        const int columnWidth = 260, rowHeight = 56, pad = 16;
        int width = pad + sizes.Length * columnWidth, height = pad + labelled.Count * rowHeight;
        var pixels = new Color32[width * height];
        var band = new Color32(0x26, 0x22, 0x1E, 255);
        var gold = new Color32(0xF2, 0xA6, 0x1F, 255);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = band;
        for (int row = 0; row < labelled.Count; row++)
        {
            Entry e = labelled[row];
            for (int col = 0; col < sizes.Length; col++)
            {
                float k = sizes[col] / pointSize;
                int w = Mathf.Max(1, Mathf.RoundToInt(e.w * k)), h = Mathf.Max(1, Mathf.RoundToInt(e.h * k));
                int left = pad + col * columnWidth, bottom = height - pad - (row + 1) * rowHeight + (rowHeight - h) / 2;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        // The sheet's pixels under this one (the JSON's y is from the top; the texture's from the bottom).
                        float sx0 = e.x + x / k, sx1 = e.x + (x + 1) / k;
                        float syTop0 = e.y + (h - 1 - y) / k, syTop1 = e.y + (h - y) / k;
                        Color sum = Color.clear;
                        int n = 0;
                        for (int sy = Mathf.FloorToInt(syTop0); sy < Mathf.CeilToInt(syTop1); sy++)
                            for (int sx = Mathf.FloorToInt(sx0); sx < Mathf.CeilToInt(sx1); sx++)
                            {
                                sum += source.GetPixel(sx, sheet.height - 1 - sy);
                                n++;
                            }
                        if (n == 0) continue;
                        Color c = sum / n;
                        int at = (bottom + y) * width + left + x;
                        if (at < 0 || at >= pixels.Length) continue;
                        Color under = pixels[at];
                        pixels[at] = Color.Lerp(under, new Color(c.r, c.g, c.b, 1f), c.a);
                    }
                // A 12 px gold bar beside it: the floor, for the eye.
                int barX = left + w + 8, barBottom = bottom + (h - (int)LabelFloor) / 2;
                for (int y = 0; y < (int)LabelFloor; y++)
                    for (int x = 0; x < 3; x++)
                    {
                        int at = (barBottom + y) * width + barX + x;
                        if (at >= 0 && at < pixels.Length) pixels[at] = gold;
                    }
            }
        }
        var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        picture.SetPixels32(pixels);
        picture.Apply();
        byte[] bytes = picture.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(picture);
        return bytes;
    }

    // ------------------------------------------------------------------ 8 Nov 2026 (Round 6): the sheet from the folder

    /// <summary>A packed icon's file as a full path (its entry's "file", else IconLibrary.FileOf its name), or "".</summary>
    public static string FileOf(Entry e)
    {
        string rel = e.file;
        if (string.IsNullOrEmpty(rel))
        {
            string stem = IconLibrary.FileOf(e.name);
            rel = stem.Length > 0 ? IconLibrary.FamilyOf(stem) + "/" + stem + ".png" : "";
        }
        return rel.Length > 0 ? IconImportRules.FullPath(IconLibrary.AssetFolder + "/" + rel) : "";
    }

    /// <summary>A PNG's pixels from its bytes (bottom row first, as a texture's), or null.</summary>
    public static Color32[] PixelsOfPng(byte[] bytes, out int width, out int height)
    {
        width = height = 0;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!texture.LoadImage(bytes, false)) return null;
            width = texture.width;
            height = texture.height;
            return texture.GetPixels32();
        }
        finally { UnityEngine.Object.DestroyImmediate(texture); }
    }

    // Each icon's file into its cell of the sheet: as it is when it's the cell's size, else resized to it (a cell is made again
    // only when its file changed: "src"). Writes the sheet (its old self copied to Logs/ButtonIcons first) and the JSON only
    // when something changed. Missing files keep their cells (noted).
    static void PackFolder(Sheet sheet, StringBuilder log, List<string> failed)
    {
        int W = sheet.width, H = sheet.height;
        Color32[] before = null;
        int bw = 0, bh = 0;
        if (File.Exists(PngPath)) before = PixelsOfPng(File.ReadAllBytes(PngPath), out bw, out bh);
        var px = new Color32[W * H];
        if (before != null && bw == W && bh == H) Array.Copy(before, px, px.Length);
        else if (before != null) log.AppendLine($"  the old sheet is {bw} x {bh} but the JSON says {W} x {H}: every cell is packed afresh");
        int copied = 0, resized = 0, kept = 0, changedPixels = 0;
        bool jsonChanged = false;
        var missing = new List<string>();
        foreach (Entry e in sheet.icons)
        {
            if (e == null || string.IsNullOrEmpty(e.name) || e.w <= 0 || e.h <= 0) continue;
            if (e.x < 0 || e.y < 0 || e.x + e.w > W || e.y + e.h > H) { failed.Add($"{e.name}'s cell is off the sheet"); continue; }
            string path = FileOf(e);
            if (path.Length == 0 || !File.Exists(path)) { missing.Add(e.name); continue; }
            byte[] bytes = File.ReadAllBytes(path);
            Color32[] file = PixelsOfPng(bytes, out int fw, out int fh);
            if (file == null) { failed.Add($"{e.name}'s file isn't a PNG Unity can read ({path})"); continue; }
            Color32[] cell;
            if (fw == e.w && fh == e.h)
            {
                cell = file;
                copied++;
                if (!string.IsNullOrEmpty(e.src)) { e.src = null; jsonChanged = true; }
            }
            else
            {
                string fingerprint = IconImportRules.Sha1(bytes);
                if (e.src == fingerprint && before != null && bw == W && bh == H) { kept++; continue; }   // the cell was made from this very file
                cell = Resize(file, fw, fh, e.w, e.h);
                e.src = fingerprint;
                jsonChanged = true;
                resized++;
            }
            // The JSON's y is from the top; the texture's rows from the bottom: the cell's bottom row is H - (y + h).
            int bottom = H - (e.y + e.h);
            for (int row = 0; row < e.h; row++)
                for (int col = 0; col < e.w; col++)
                {
                    int at = (bottom + row) * W + e.x + col;
                    Color32 c = cell[row * e.w + col];
                    Color32 was = px[at];
                    if (was.r != c.r || was.g != c.g || was.b != c.b || was.a != c.a) { px[at] = c; changedPixels++; }
                }
        }
        log.AppendLine($"  the folder ({IconLibrary.AssetFolder}): {copied} copied into their cells, {resized} resized into them, {kept} kept (made from the same file), {changedPixels} pixels changed");
        if (missing.Count > 0)
            log.AppendLine($"  {missing.Count} icon(s) have no file, their cells kept as they were: {string.Join(", ", missing.GetRange(0, Math.Min(10, missing.Count)))}{(missing.Count > 10 ? ", ..." : "")} (draw_button_icons.py writes them)");
        bool sheetChanged = changedPixels > 0 || before == null || bw != W || bh != H;
        if (sheetChanged)
        {
            if (before != null)
            {
                string backup = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "ButtonIcons", "sheet-before-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".png"));
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                File.Copy(PngPath, backup, true);
                log.AppendLine("  the old sheet copied to " + backup);
            }
            var texture = new Texture2D(W, H, TextureFormat.RGBA32, false);
            texture.SetPixels32(px);
            texture.Apply(false, false);
            File.WriteAllBytes(PngPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(PngPath, ImportAssetOptions.ForceUpdate);
            log.AppendLine("  the sheet written from the folder: " + PngPath);
        }
        else log.AppendLine("  the sheet is already the folder's (nothing written)");
        if (jsonChanged)
        {
            File.WriteAllText(JsonPath, SheetJson(sheet));
            AssetDatabase.ImportAsset(JsonPath, ImportAssetOptions.ForceUpdate);
            log.AppendLine("  the JSON's src fingerprints brought up to date: " + JsonPath);
        }
    }

    /// <summary>
    /// A picture resized to w x h by area: each new pixel the average of the old ones under it, by how much of each it covers,
    /// its colour weighed by its alpha (a clear pixel's colour never darkens an edge). Rows bottom first, in and out.
    /// </summary>
    public static Color32[] Resize(Color32[] src, int sw, int sh, int w, int h)
    {
        var dst = new Color32[w * h];
        double kx = sw / (double)w, ky = sh / (double)h;
        for (int y = 0; y < h; y++)
        {
            double y0 = y * ky, y1 = (y + 1) * ky;
            for (int x = 0; x < w; x++)
            {
                double x0 = x * kx, x1 = (x + 1) * kx;
                double r = 0, g = 0, b = 0, a = 0, area = 0;
                for (int sy = (int)Math.Floor(y0); sy < Math.Min(sh, (int)Math.Ceiling(y1)); sy++)
                {
                    double wy = Math.Min(y1, sy + 1) - Math.Max(y0, sy);
                    if (wy <= 0) continue;
                    for (int sx = (int)Math.Floor(x0); sx < Math.Min(sw, (int)Math.Ceiling(x1)); sx++)
                    {
                        double wx = Math.Min(x1, sx + 1) - Math.Max(x0, sx);
                        if (wx <= 0) continue;
                        double cover = wx * wy;
                        Color32 c = src[sy * sw + sx];
                        double weight = cover * c.a / 255.0;
                        r += c.r * weight;
                        g += c.g * weight;
                        b += c.b * weight;
                        a += weight;
                        area += cover;
                    }
                }
                dst[y * w + x] = a <= 0 || area <= 0 ? new Color32(0, 0, 0, 0)
                    : new Color32(ToByte(r / a), ToByte(g / a), ToByte(b / a), ToByte(a / area * 255.0));
            }
        }
        return dst;
    }

    static byte ToByte(double v) => (byte)Math.Max(0, Math.Min(255, Math.Round(v)));

    // The JSON as draw_button_icons.py writes it (json.dump, indent 1), so the two tools' files read alike in a diff.
    static string SheetJson(Sheet sheet)
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        string Q(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        var j = new StringBuilder();
        j.Append("{\n");
        j.Append(" \"png\": ").Append(Q(sheet.png)).Append(",\n");
        j.Append(" \"width\": ").Append(sheet.width.ToString(ci)).Append(",\n");
        j.Append(" \"height\": ").Append(sheet.height.ToString(ci)).Append(",\n");
        j.Append(" \"origin\": ").Append(Q(string.IsNullOrEmpty(sheet.origin) ? "top-left" : sheet.origin)).Append(",\n");
        j.Append(" \"font\": ").Append(Q(sheet.font)).Append(",\n");
        j.Append(" \"icons\": [");
        for (int i = 0; i < sheet.icons.Length; i++)
        {
            Entry e = sheet.icons[i];
            j.Append(i == 0 ? "\n" : ",\n").Append("  {\n");
            j.Append("   \"name\": ").Append(Q(e.name)).Append(",\n");
            j.Append("   \"x\": ").Append(e.x.ToString(ci)).Append(",\n");
            j.Append("   \"y\": ").Append(e.y.ToString(ci)).Append(",\n");
            j.Append("   \"w\": ").Append(e.w.ToString(ci)).Append(",\n");
            j.Append("   \"h\": ").Append(e.h.ToString(ci));
            if (e.label_h > 0f) j.Append(",\n   \"label_h\": ").Append(e.label_h.ToString("0.0##", ci));
            if (!string.IsNullOrEmpty(e.file)) j.Append(",\n   \"file\": ").Append(Q(e.file));
            if (!string.IsNullOrEmpty(e.drawn)) j.Append(",\n   \"drawn\": ").Append(Q(e.drawn));
            if (!string.IsNullOrEmpty(e.src)) j.Append(",\n   \"src\": ").Append(Q(e.src));
            j.Append("\n  }");
        }
        j.Append("\n ]\n}");
        return j.ToString();
    }

    // The sheet as a flat 2D texture: no compression (flat colours and hard edges would ring), no mipmaps (it is drawn
    // near its size; TMP's sprite shader has none), its alpha the icons' edges, never read back by code.
    static void ImportSheet(StringBuilder log)
    {
        var importer = AssetImporter.GetAtPath(PngPath) as TextureImporter;
        if (importer == null) { AssetDatabase.ImportAsset(PngPath); importer = AssetImporter.GetAtPath(PngPath) as TextureImporter; }
        if (importer == null) throw new InvalidOperationException("No texture importer for " + PngPath);
        // 7 Nov 2026: the sheet is 2560 tall now, so the largest side kept is 4096 (2048 would have shrunk it, and every rect with it).
        bool changed = importer.textureType != TextureImporterType.Default || importer.textureCompression != TextureImporterCompression.Uncompressed
            || importer.mipmapEnabled || !importer.alphaIsTransparency || importer.isReadable || importer.npotScale != TextureImporterNPOTScale.None
            || importer.wrapMode != TextureWrapMode.Clamp || importer.filterMode != FilterMode.Bilinear || importer.maxTextureSize < MaxSheetSide || !importer.sRGBTexture;
        importer.textureType = TextureImporterType.Default;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.isReadable = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = MaxSheetSide;
        importer.sRGBTexture = true;
        if (changed) { importer.SaveAndReimport(); log.AppendLine("  the sheet's importer: uncompressed, no mipmaps, alpha is transparency, not readable"); }
        else log.AppendLine("  the sheet's importer was already right");
    }

    // The UI font's cap height in em: the swap point's font (Resources/UI/UI font, UiSkin), else TMP's default font, else
    // 0.70 (LiberationSans is 0.729; Baloo 2 is 0.602, drawn at a face scale of 1.12: 0.674).
    static float CapHeightEm(out string from)
    {
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>(UiSkin.FontResource);
        from = font != null ? "the UI font (" + font.name + ")" : "";
        if (font == null) { font = TMP_Settings.defaultFontAsset; from = font != null ? "TMP's default font (" + font.name + ")" : ""; }
        // The face scale counts: the UI font draws its glyphs at faceInfo.scale (UiFontSteps fits Baloo 2 to Liberation's x-height
        // with it), and a sprite's size doesn't carry that scale.
        if (font != null && font.faceInfo.pointSize > 0f && font.faceInfo.capLine > 0f)
            return Mathf.Clamp(font.faceInfo.capLine / font.faceInfo.pointSize * (font.faceInfo.scale > 0f ? font.faceInfo.scale : 1f), .5f, .9f);
        from = "the 0.70 em assumption (no font found)";
        return .7f;
    }
}
#endif
