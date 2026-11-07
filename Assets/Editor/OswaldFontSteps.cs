#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE DRINK NAMES' FONT: OSWALD SEMIBOLD (7 Nov 2026, Round 3, his N2 b)
//
// His 6 Nov playtest: "the writing and logos of the beverage machine just look lazy, it seems very ai slop ... can we improve
// on the way the labels look and are". His pick from the label mock (/root/pt27/mock-labels, look B): six enamel plates, one
// under each cap, rimmed in the cap's colour, the names in Oswald SemiBold, a condensed sans with the shape of a sign-writer's
// plate, where the HUD's rounded Baloo 2 read as UI pasted on a model. In Title case, not the mock's capitals: his 19 Oct
// standard reads every word at a glance, and capitals lose the word shape a slow reader uses. The names stay TextMesh Pro, so
// every lab measures them as it measures any word on the screen; this step makes their font asset.
//
//   Fixit Fidget › Drinks › Font - Oswald for the names under the caps (with Undo)
//     A dynamic TMP_FontAsset from Assets/Fonts/Oswald/Oswald-SemiBold.ttf, made as UiFontSteps makes the UI font (SDFAA,
//     sampling 90, padding 9, a 1024 atlas, dynamic, multi-atlas on) but at a face scale of 1 with Oswald's own line metrics
//     (it carries six one-line names, each set on its baseline by Buttons 2: nothing to match to the HUD's line box). Every
//     printable ASCII letter goes into its atlas at once, so the names are there before any word asks; TMP's default font is
//     its fallback. Saved at Assets/Fonts/Oswald/Oswald-SemiBold SDF.asset with its atlas and material inside it, then read
//     back from the disk and checked: Oswald SemiBold, face scale 1, dynamic, made from that .ttf, a material, every letter
//     of the six names in it. A second run finds it made and changes nothing: the scene's words hold it by its GUID, so it is
//     never made afresh over itself (UiFontSteps can: nothing holds the UI font by GUID). Buttons 2 calls it when the asset
//     isn't there yet, so this menu is needed only to make or check the font on its own.
//   Fixit Fidget › Drinks › Font - Undo (remove the names' Oswald asset)
//     Deletes the asset; the .ttf and OFL.txt stay. Words that used it show TextMesh Pro's default font until Buttons 2 runs.
//   Last line: "[Oswald font] PASS: <what it did>. All <n> checks passed." or "[Oswald font] FAILED: <why>" (the lab queue's
//   words: the details are logged first, without the tag, so the queue's pattern finds only the last line).
//
// The asset's name keeps "SemiBold": ReviewScreen counts a regular-weight text as thin by its font's name (HeavyName), and a
// thin word under 32 px is flagged. The font: Oswald, Copyright 2016 The Oswald Project Authors, SIL Open Font License 1.1
// (Assets/Fonts/Oswald/OFL.txt; it reserves no font name), the static SemiBold (600) instance made with fontTools 4.65
// (varLib.instancer, its names from the font's own STAT table) from Google Fonts' Oswald[wght].ttf as the label mock fetched it.
// ---------------------------------------------------------------------------
public static class OswaldFontSteps
{
    const string Tag = "[Oswald font] ";
    public const string FontFolder = "Assets/Fonts/Oswald";
    public const string FontFile = FontFolder + "/Oswald-SemiBold.ttf";
    /// <summary>The names' TextMesh Pro font asset (the manifest's words.font).</summary>
    public const string AssetPath = FontFolder + "/Oswald-SemiBold SDF.asset";
    const string AssetName = "Oswald-SemiBold SDF";

    const string MakeMenu = "Fixit Fidget/Drinks/Font - Oswald for the names under the caps (with Undo)";
    const string UndoMenu = "Fixit Fidget/Drinks/Font - Undo (remove the names' Oswald asset)";

    // UiFontSteps' creation settings: SDFAA, sampling 90, padding 9, a 1024 atlas, dynamic, multi-atlas on.
    const int SamplingPointSize = 90, AtlasPadding = 9, AtlasSize = 1024;
    /// <summary>The six names under the caps (Tools/UI/drink_pictures.py DRINKS' words): every letter must be in the asset.</summary>
    public const string Names = "Coffee Tea Cocoa Espresso Americano Latte";
    // Every printable ASCII character, so a renamed drink or a price on a plate later finds its letters too.
    static readonly string Printable = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray());

    [MenuItem(MakeMenu)]
    static void Make()
    {
        var log = new StringBuilder("Oswald font asset for the drink names\n");
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("This one is for Edit Mode: stop Play first.");
            TMP_FontAsset asset = LoadOrMake(log, out bool made);
            List<string> problems = Problems(asset, out int checks);
            if (problems.Count > 0) throw new InvalidOperationException(string.Join("; ", problems));
            Debug.Log(log.ToString().TrimEnd());
            Debug.Log($"{Tag}PASS: {(made ? "made" : "already made, nothing changed:")} {AssetPath} ({Describe(asset)}). All {checks} checks passed.");
        }
        catch (Exception e)
        {
            Debug.Log(log.ToString().TrimEnd());
            Debug.LogError($"{Tag}FAILED: {e.Message}");
        }
    }

    [MenuItem(MakeMenu, true)]
    static bool CanMake() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem(UndoMenu)]
    static void UndoStep()
    {
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("This one is for Edit Mode: stop Play first.");
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath) == null)
            {
                Debug.Log($"{Tag}PASS: nothing to undo (no {AssetPath}).");
                return;
            }
            int users = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include)
                .Count(t => t.font != null && AssetDatabase.GetAssetPath(t.font) == AssetPath);
            if (!AssetDatabase.DeleteAsset(AssetPath)) throw new InvalidOperationException($"Unity didn't delete {AssetPath}.");
            AssetDatabase.SaveAssets();
            Debug.Log($"{Tag}PASS: undone: {AssetPath} removed (the .ttf and OFL.txt stay in {FontFolder})." +
                      (users > 0 ? $" {users} word(s) in the open scene used it: they show TextMesh Pro's default font until " +
                                   "Fixit Fidget › Drinks › Buttons 2 runs again (it makes the asset afresh)." : ""));
        }
        catch (Exception e) { Debug.LogError($"{Tag}FAILED: {e.Message}"); }
    }

    [MenuItem(UndoMenu, true)]
    static bool CanUndo() => !EditorApplication.isPlayingOrWillChangePlaymode && AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath) != null;

    /// <summary>
    /// The names' font asset: the one in the project, or made now from Oswald-SemiBold.ttf (made = true), saved and read back
    /// from the disk. Never made afresh over an existing one (the scene's words hold it by its GUID). Throws, saying why, when
    /// the .ttf is missing or TextMesh Pro can't make it.
    /// </summary>
    public static TMP_FontAsset LoadOrMake(StringBuilder log, out bool made)
    {
        made = false;
        TMP_FontAsset have = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
        if (have != null)
        {
            log.AppendLine($"  {AssetPath}: already made ({Describe(have)})");
            return have;
        }
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontFile)
                   ?? throw new InvalidOperationException($"{FontFile} isn't in the project ({FontFolder} holds it with its OFL.txt): copy it over and reimport first.");
        TMP_FontAsset fresh = TMP_FontAsset.CreateFontAsset(font, SamplingPointSize, AtlasPadding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize,
            AtlasPopulationMode.Dynamic, true) ?? throw new InvalidOperationException("TextMesh Pro could not make a font asset from " + font.name + ".");
        // Its own metrics at a face scale of 1: TMP's size is then the letters' em, as drink_buttons.WORD_EM draws them.
        FaceInfo face = fresh.faceInfo;
        face.scale = 1f;
        fresh.faceInfo = face;
        fresh.name = AssetName;
        AssetDatabase.CreateAsset(fresh, AssetPath);
        AddSubAssets(fresh);
        // The letters into the atlas now (in the editor TMP writes them into the asset), then any atlas page that took.
        bool all = fresh.TryAddCharacters(Printable, out string missing);
        AddSubAssets(fresh);
        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
        if (fallback != null && fallback != fresh)
        {
            List<TMP_FontAsset> fallbacks = fresh.fallbackFontAssetTable;
            if (fallbacks == null) { fallbacks = new List<TMP_FontAsset>(); fresh.fallbackFontAssetTable = fallbacks; }
            if (!fallbacks.Contains(fallback)) fallbacks.Add(fallback);
        }
        EditorUtility.SetDirty(fresh);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        TMP_FontAsset back = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath)
                             ?? throw new InvalidOperationException($"{AssetPath} was saved but didn't load back.");
        made = true;
        log.AppendLine($"  {AssetPath}: made from {Path.GetFileName(FontFile)} ({SamplingPointSize} pt sampling, padding {AtlasPadding}, " +
                       $"{AtlasSize} atlas, dynamic, SDFAA, face scale 1); as read back: {Describe(back)}" +
                       (all ? "" : $"; letters Oswald lacks: \"{missing}\" (TextMesh Pro's default font draws them)") +
                       (fallback != null ? $"; fallback {fallback.name}" : "; no TMP default font to fall back on"));
        return back;
    }

    /// <summary>What is wrong with the names' font asset, if anything (empty: it is right), and how many things were checked.</summary>
    public static List<string> Problems(TMP_FontAsset asset, out int checks)
    {
        var problems = new List<string>();
        int asked = 0;     // counted here: a local function can't write an out parameter (CS1628)
        void Want(bool ok, string why)
        {
            asked++;
            if (!ok) problems.Add(why);
        }
        Want(asset != null, $"no font asset at {AssetPath}");
        if (asset == null)
        {
            checks = asked;
            return problems;
        }
        FaceInfo face = asset.faceInfo;
        string family = (face.familyName ?? "") + " " + (face.styleName ?? "");
        Want(family.StartsWith("Oswald", StringComparison.Ordinal) && family.Contains("SemiBold"), $"it isn't Oswald SemiBold (its face reads \"{family.Trim()}\")");
        Want(Mathf.Abs(face.scale - 1f) < .001f, $"its face scale is {face.scale:0.###}, not 1 (TMP's size would no longer be the letters' em)");
        Want(asset.atlasPopulationMode == AtlasPopulationMode.Dynamic, $"it is {asset.atlasPopulationMode}, not dynamic");
        Font source = asset.sourceFontFile;
        Want(source != null && AssetDatabase.GetAssetPath(source) == FontFile, $"it isn't made from {FontFile} ({(source != null ? AssetDatabase.GetAssetPath(source) : "no source font")})");
        Want(asset.material != null && asset.material.shader != null, "it has no material");
        Want(asset.name.Contains("SemiBold"), $"its name \"{asset.name}\" lacks SemiBold (ReviewScreen would count its words as thin)");
        // Every letter of the six names in it (a dynamic asset adds a missing one when asked; this asks).
        var lacking = new List<char>();
        foreach (char c in Names.Distinct())
        {
            if (c == ' ') continue;
            if (!asset.characterLookupTable.ContainsKey(c) && !asset.TryAddCharacters(c.ToString())) lacking.Add(c);
        }
        Want(lacking.Count == 0, $"it can't draw \"{new string(lacking.ToArray())}\" of the six names");
        checks = asked;
        return problems;
    }

    static string Describe(TMP_FontAsset asset)
    {
        if (asset == null) return "nothing";
        FaceInfo face = asset.faceInfo;
        int pages = asset.atlasTextures != null ? asset.atlasTextures.Count(t => t != null) : 0;
        return $"{face.familyName} {face.styleName}, face scale {face.scale:0.##}, sampled at {face.pointSize:0} pt, " +
               $"{(asset.characterTable != null ? asset.characterTable.Count : 0)} letters on {pages} atlas page(s), {asset.atlasPopulationMode}";
    }

    // The atlas pages and the material go into the asset file (as TMP's own creator and UiFontSteps do).
    static void AddSubAssets(TMP_FontAsset asset)
    {
        if (asset.atlasTextures != null)
            for (int i = 0; i < asset.atlasTextures.Length; i++)
            {
                Texture2D atlas = asset.atlasTextures[i];
                if (atlas == null || AssetDatabase.GetAssetPath(atlas) == AssetPath) continue;
                atlas.name = AssetName + " Atlas" + (i > 0 ? " " + i : "");
                AssetDatabase.AddObjectToAsset(atlas, asset);
            }
        Material material = asset.material;
        if (material != null && AssetDatabase.GetAssetPath(material) != AssetPath)
        {
            material.name = AssetName + " Material";
            AssetDatabase.AddObjectToAsset(material, asset);
        }
    }
}
#endif
