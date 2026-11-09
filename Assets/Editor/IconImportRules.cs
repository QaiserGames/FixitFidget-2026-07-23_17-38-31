#if UNITY_EDITOR
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE ICONS' IMPORT (8 Nov 2026, Round 6; his call 7: icons as PNG files in one folder)
//
// Every PNG in Assets/Art/Resources/Icons gets its settings here the moment it is imported, so a file he drops in arrives right
// with nothing to click (IconImport, below), and the Icons check holds every file to the same rule (Wanted). The rule is the
// texture each picture came from, because this round nothing on screen may change (the brief: "same pictures, now files"):
//   * every file: Sprite (2D and UI), single, no compression (flat colours and hard edges would ring), Clamp, anisotropy 1,
//     sRGB (every painter's texture is sRGB), not readable, its alpha from the file;
//   * mipmaps and the filter as its painter's texture had them: none and bilinear, except the notebook's drawings (photo-*:
//     NotePhotos draws them with mipmaps), the job tag's "$" (mark-job-tag-price: mipmaps and trilinear, "drawn about 9 px tall
//     on a 1080p tag, where a texture without them sparkles") and the bench's tool icons (tool-*: mipmaps, at most 256 px, the
//     Blender lead's import, BenchStageImportSteps' BenchIconImport, copied exactly);
//   * Alpha Is Transparency off for a code-drawn picture's PLACEHOLDER (the bake's file, still as the bake wrote it: its
//     importer's userData holds the file's fingerprint), because the code's own textures leave a clear pixel black, and
//     Unity's dilation would brighten every soft edge by a few levels; on for everything else: his drawings (so an edge never
//     picks up a dark or white fringe from the clear pixels round it, Unity's usual sprite import), the packed icons (the
//     sheet's own importer has it on) and the tool icons (as the Blender lead's import had it).
// The sprite's own shape on import (100 pixels per unit, the pivot in the middle, a full-rect mesh) is only what a file shows
// if it is dragged into a scene by hand: the game makes each sprite itself, with its painter's shape (IconLibrary.Entry). The
// tool icons keep the Blender import's defaults untouched (BenchCards draws the importer's own sprite).
// ---------------------------------------------------------------------------
public static class IconImportRules
{
    /// <summary>The userData mark the bake leaves on a placeholder: "placeholder sha1=&lt;the PNG's fingerprint&gt;".</summary>
    public const string PlaceholderMark = "placeholder sha1=";

    /// <summary>What a file's import should be.</summary>
    public struct Want
    {
        public bool mipmaps, trilinear, alphaIsTransparency, shaped;
        public int maxSize;
        public override string ToString() =>
            $"mipmaps {(mipmaps ? "on" : "off")}, {(trilinear ? "trilinear" : "bilinear")}, alpha is transparency {(alphaIsTransparency ? "on" : "off")}, at most {maxSize} px";
    }

    /// <summary>True when the asset path is a picture in the icons' folder.</summary>
    public static bool InFolder(string assetPath) =>
        !string.IsNullOrEmpty(assetPath) && assetPath.StartsWith(IconLibrary.AssetFolder + "/", StringComparison.Ordinal)
        && assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase);

    /// <summary>A file's name without ".png" (its registry name, "hud-coin").</summary>
    public static string NameOf(string assetPath) => Path.GetFileNameWithoutExtension(assetPath);

    /// <summary>True when the name is a packed icon's file (drawn on the text icons' sheet), not one drawn in code or a tool's.</summary>
    public static bool IsPacked(string name)
    {
        string family = IconLibrary.FamilyOf(name);
        if (name.StartsWith(IconLibrary.PhoneGlyphPrefix, StringComparison.Ordinal)) return false;
        return Array.IndexOf(IconLibrary.PackedFamilies, family) >= 0;
    }

    /// <summary>True when the name is a picture drawn in code (hud, bark, mark, the phone's glyphs, the notebook's drawings).</summary>
    public static bool IsCodeDrawn(string name) => !IsPacked(name) && IconLibrary.FamilyOf(name) != "tool";

    /// <summary>The settings a file should have (its importer's userData says whether it is still the bake's placeholder).</summary>
    public static Want Wanted(string assetPath, TextureImporter importer)
    {
        string name = NameOf(assetPath);
        string family = IconLibrary.FamilyOf(name);
        bool tool = family == "tool";
        bool price = name == "mark-job-tag-price";
        return new Want
        {
            mipmaps = tool || family == "photo" || price,
            trilinear = price,
            maxSize = tool ? 256 : 4096,
            alphaIsTransparency = !(IsCodeDrawn(name) && IsPlaceholder(assetPath, importer)),
            shaped = !tool,
        };
    }

    /// <summary>True when the file is still exactly the PNG the bake wrote (its fingerprint is the one in its importer's userData).</summary>
    public static bool IsPlaceholder(string assetPath, TextureImporter importer)
    {
        string mark = importer != null ? importer.userData : null;
        if (string.IsNullOrEmpty(mark) || !mark.StartsWith(PlaceholderMark, StringComparison.Ordinal)) return false;
        string full = FullPath(assetPath);
        return File.Exists(full) && Sha1(File.ReadAllBytes(full)) == mark.Substring(PlaceholderMark.Length).Trim();
    }

    /// <summary>Sets the importer to the rule; true when anything changed.</summary>
    public static bool Apply(string assetPath, TextureImporter t)
    {
        Want w = Wanted(assetPath, t);
        bool changed = false;
        if (t.textureType != TextureImporterType.Sprite) { t.textureType = TextureImporterType.Sprite; changed = true; }
        if (t.spriteImportMode != SpriteImportMode.Single) { t.spriteImportMode = SpriteImportMode.Single; changed = true; }
        if (t.textureCompression != TextureImporterCompression.Uncompressed) { t.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (t.mipmapEnabled != w.mipmaps) { t.mipmapEnabled = w.mipmaps; changed = true; }
        FilterMode filter = w.trilinear ? FilterMode.Trilinear : FilterMode.Bilinear;
        if (t.filterMode != filter) { t.filterMode = filter; changed = true; }
        if (t.wrapMode != TextureWrapMode.Clamp) { t.wrapMode = TextureWrapMode.Clamp; changed = true; }
        if (t.anisoLevel != 1) { t.anisoLevel = 1; changed = true; }   // a painter's texture's own (Texture2D's default)
        if (!t.sRGBTexture) { t.sRGBTexture = true; changed = true; }
        if (t.alphaSource != TextureImporterAlphaSource.FromInput) { t.alphaSource = TextureImporterAlphaSource.FromInput; changed = true; }
        if (t.alphaIsTransparency != w.alphaIsTransparency) { t.alphaIsTransparency = w.alphaIsTransparency; changed = true; }
        if (t.isReadable) { t.isReadable = false; changed = true; }
        if (t.maxTextureSize != w.maxSize) { t.maxTextureSize = w.maxSize; changed = true; }
        if (w.shaped)
        {
            if (!Mathf.Approximately(t.spritePixelsPerUnit, 100f)) { t.spritePixelsPerUnit = 100f; changed = true; }
            var s = new TextureImporterSettings();
            t.ReadTextureSettings(s);
            if (s.spriteMeshType != SpriteMeshType.FullRect || s.spriteAlignment != (int)SpriteAlignment.Center)
            {
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.spriteAlignment = (int)SpriteAlignment.Center;
                t.SetTextureSettings(s);
                changed = true;
            }
        }
        return changed;
    }

    /// <summary>What differs between a file's import and the rule, or "" (the Icons check).</summary>
    public static string Mismatch(string assetPath, TextureImporter t)
    {
        if (t == null) return "no texture importer";
        Want w = Wanted(assetPath, t);
        var wrong = new StringBuilder();
        void Note(bool ok, string what) { if (!ok) wrong.Append(wrong.Length > 0 ? ", " : "").Append(what); }
        Note(t.textureType == TextureImporterType.Sprite, "not a Sprite");
        Note(t.spriteImportMode == SpriteImportMode.Single, "not single");
        Note(t.textureCompression == TextureImporterCompression.Uncompressed, "compressed");
        Note(t.mipmapEnabled == w.mipmaps, w.mipmaps ? "no mipmaps" : "mipmaps on");
        Note(t.filterMode == (w.trilinear ? FilterMode.Trilinear : FilterMode.Bilinear), "filter " + t.filterMode);
        Note(t.wrapMode == TextureWrapMode.Clamp, "wrap " + t.wrapMode);
        Note(t.anisoLevel == 1, "aniso " + t.anisoLevel);
        Note(t.sRGBTexture, "not sRGB");
        Note(t.alphaIsTransparency == w.alphaIsTransparency, "alpha is transparency " + (t.alphaIsTransparency ? "on" : "off"));
        Note(!t.isReadable, "readable");
        Note(t.maxTextureSize == w.maxSize, "max size " + t.maxTextureSize);
        return wrong.ToString();
    }

    public static string FullPath(string assetPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));

    /// <summary>A file's fingerprint, as draw_button_icons.py writes it (lower-case hex SHA-1 of the bytes).</summary>
    public static string Sha1(byte[] bytes)
    {
        using (var sha = SHA1.Create())
        {
            byte[] hash = sha.ComputeHash(bytes);
            var hex = new StringBuilder(hash.Length * 2);
            foreach (byte b in hash) hex.Append(b.ToString("x2"));
            return hex.ToString();
        }
    }
}

/// <summary>Every picture imported into the icons' folder gets the rule (IconImportRules), his dropped-in files too.</summary>
internal sealed class IconImport : AssetPostprocessor
{
    // After the Blender lead's BenchIconImport (order 0), so a tool icon ends with this rule, which copies that one exactly.
    public override int GetPostprocessOrder() => 10;

    void OnPreprocessTexture()
    {
        if (!IconImportRules.InFolder(assetPath)) return;
        if (assetImporter is TextureImporter importer) IconImportRules.Apply(assetPath, importer);
    }
}
#endif
