using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

// ---------------------------------------------------------------------------
// THE ICONS, ONE FOLDER, ONE REGISTRY (8 Nov 2026, Round 6; his call 7)
//
// His 7 Nov verdict: "I will be reworking on all the artwork so make sure to have all those as placeholders, for example the
// icons of the apps, the icons on the beverage machine." And "More icons and less words are always better." His call 7, approved
// as recommended: icons as PNG files, one folder, one registry with the code-drawn picture as the fallback, a list for his art
// pass (Docs/Studio/art-placeholders.md). So every picture the game shows that can be a flat file is one, here:
//
//   Assets/Art/Resources/Icons/<family>/<family>-<what it is>.png
//
// (a Resources folder, so a name loads while playing with nothing in the scene pointing at it), and every lookup asks this
// file for it by name. He replaces a file by drawing over it; nothing else has to change. The families:
//   glyph drink note kind furn item app pack upg stat   PACKED: drawn by Tools/UI/draw_button_icons.py, and packed into the
//        one sheet TextMesh Pro draws inline (<sprite name="ps_cross">) by Fixit Fidget › UI › Button icons - Make. Text can
//        only draw from one sheet, so an Image of one of these is cut from the same sheet (Packed), and the words and the
//        pictures always show the same drawing. After replacing one of these files, run that step (Art › Icons 2 does it).
//   hud bark mark app (app-glyph-*) photo   DRAWN IN CODE until now: each has an Entry (its name, its size, its painter)
//        beside the code that draws it (HudArt.Pictures, Juice.Pictures, ...). Get(entry) loads the file, else calls the painter
//        and keeps what it drew, so nothing breaks while he works: with no file the game draws exactly what it drew before.
//        Fixit Fidget › Art › Icons 1 (IconBakeSteps) writes each painter's picture as its file, the placeholder he draws over.
//   tool   the bench's tool, part and cover icons (the Blender lead's renders, Tools/Blender/render_bench_icons.py): files only.
//
// Nothing on screen changes this round (the brief's law: same pictures, now files). A placeholder IS its painter's picture,
// pixel for pixel, imported with the painter's own texture settings (IconImportRules: no compression, the painter's mipmaps
// and filter, its colours untouched), and its sprite is made with the painter's own shape (Entry: pixels per unit, pivot).
// A file of his may be any size with the same proportions: its sprite is scaled to the painter's size (PixelsPerUnit is per
// painter's pixel), so a picture drawn at twice the size shows at the same size, sharper.
//
// Sprites are kept for the session by name (the textures are the project's PNGs, or DontSave textures a painter drew); the
// cache empties on a domain reload, and Forget empties it (the bake does, after writing files). SourceOf says where each came
// from (the Icons check and the labs: a picture asked for is a file once the bake has run).
// ---------------------------------------------------------------------------
public static class IconLibrary
{
    /// <summary>The folder's Resources path: a file loads as Icons/&lt;family&gt;/&lt;name&gt;.</summary>
    public const string Root = "Icons";
    /// <summary>The folder as an asset path.</summary>
    public const string AssetFolder = "Assets/Art/Resources/" + Root;

    /// <summary>Every family, a folder each under AssetFolder.</summary>
    public static readonly string[] Families = { "glyph", "drink", "note", "kind", "furn", "item", "app", "pack", "upg", "stat", "hud", "bark", "mark", "photo", "tool" };

    /// <summary>The families packed into the text icons' sheet (the app family's tiles and cafés too; its app-glyph-* are drawn).</summary>
    public static readonly string[] PackedFamilies = { "glyph", "drink", "note", "kind", "furn", "item", "app", "pack", "upg", "stat" };

    /// <summary>The prefix of the phone's own glyphs (RecapPhone): in the app family, but drawn in code, never packed.</summary>
    public const string PhoneGlyphPrefix = "app-glyph-";

    /// <summary>Where a picture came from this session.</summary>
    public enum Source { None, File, Painted, Sheet }

    /// <summary>
    /// A picture drawn in code, and how its file is read: its name ("hud-coin"), the painter's size in pixels, its sprite's
    /// pixels per unit at that size and pivot, and the painter's texture settings the import copies (mipmaps, trilinear).
    /// </summary>
    public sealed class Entry
    {
        public readonly string Name;
        public readonly int Width, Height;
        public readonly float PixelsPerUnit;
        public readonly Vector2 Pivot;
        public readonly bool Mipmaps, Trilinear;
        /// <summary>The picture as the code draws it: the fallback while there is no file, and what the bake writes.</summary>
        public readonly Func<Sprite> Paint;

        public Entry(string name, int width, int height, Func<Sprite> paint, float pixelsPerUnit = 100f, Vector2? pivot = null,
            bool mipmaps = false, bool trilinear = false)
        {
            Name = name;
            Width = width;
            Height = height;
            Paint = paint;
            PixelsPerUnit = pixelsPerUnit;
            Pivot = pivot ?? new Vector2(.5f, .5f);
            Mipmaps = mipmaps;
            Trilinear = trilinear;
        }

        public string Family => FamilyOf(Name);
        public override string ToString() => Name;
    }

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);
    static readonly Dictionary<string, Source> sources = new Dictionary<string, Source>(StringComparer.Ordinal);
    static readonly HashSet<string> asked = new HashSet<string>(StringComparer.Ordinal);
    static readonly Dictionary<string, Sprite> packed = new Dictionary<string, Sprite>(StringComparer.Ordinal);
    static TMP_SpriteAsset packedFrom;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        cache.Clear();
        sources.Clear();
        asked.Clear();
        packed.Clear();
        packedFrom = null;
    }

    // ------------------------------------------------------------------ names

    /// <summary>A name's family: the part before its first '-' ("hud" for "hud-coin").</summary>
    public static string FamilyOf(string name)
    {
        if (string.IsNullOrEmpty(name)) return "";
        int dash = name.IndexOf('-');
        return dash > 0 ? name.Substring(0, dash) : name;
    }

    /// <summary>A name's Resources path: Icons/&lt;family&gt;/&lt;name&gt;.</summary>
    public static string PathOf(string name) => Root + "/" + FamilyOf(name) + "/" + name;

    /// <summary>A name's file as an asset path (the editor's steps and checks).</summary>
    public static string AssetPathOf(string name) => AssetFolder + "/" + FamilyOf(name) + "/" + name + ".png";

    // The packed icons' sheet names and their files: draw_button_icons.py's file_of, the same rule (the Icons check holds the
    // JSON's "file" for every icon to this).
    static readonly string[] GlyphPrefixes = { "ps_", "xb_", "sw_", "dpad_", "key_", "mouse_", "press_" };
    static readonly string[] GlyphNames = { "ls", "rs", "ls_press", "rs_press" };
    static readonly (string prefix, string family)[] FamilyPrefixes =
    {
        ("drink_", "drink"), ("note_", "note"), ("kind_", "kind"), ("furn_", "furn"), ("item_", "item"), ("app_", "app"),
        ("pack_", "pack"), ("upg_", "upg"), ("stat_", "stat"),
    };
    static readonly Dictionary<string, string> FileStems = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        { "drink_hotchocolate", "drink-hot-chocolate" },
        { "cafe_ace", "app-franchise-cafe-ace" },
        { "cafe_second", "app-franchise-cafe-second" },
    };

    /// <summary>
    /// A packed icon's file name by its sheet name ("ps_cross" is "glyph-ps-cross", "drink_latte" "drink-latte",
    /// "app_notes" "app-notes"), or "" for a name the rule has no family for.
    /// </summary>
    public static string FileOf(string sheetName)
    {
        if (string.IsNullOrEmpty(sheetName)) return "";
        if (FileStems.TryGetValue(sheetName, out string stem)) return stem;
        foreach (string g in GlyphNames) if (sheetName == g) return "glyph-" + sheetName.Replace('_', '-');
        foreach (string p in GlyphPrefixes) if (sheetName.StartsWith(p, StringComparison.Ordinal)) return "glyph-" + sheetName.Replace('_', '-');
        foreach (var (prefix, family) in FamilyPrefixes)
            if (sheetName.StartsWith(prefix, StringComparison.Ordinal)) return family + "-" + sheetName.Substring(prefix.Length).Replace('_', '-');
        return "";
    }

    /// <summary>The bench's icon key ("screwdriver", "part_watch", "newpart") as its file's name in the tool family.</summary>
    public static string ToolName(string key)
    {
        if (string.IsNullOrEmpty(key)) return "";
        return "tool-" + (key == "newpart" ? "new-part" : key.Replace('_', '-'));
    }

    // ------------------------------------------------------------------ lookups

    /// <summary>
    /// The picture <paramref name="name"/>: its file (the importer's own sprite), else what <paramref name="paint"/> draws, else
    /// null. Kept for the session.
    /// </summary>
    public static Sprite Get(string name, Func<Sprite> paint = null)
    {
        if (string.IsNullOrEmpty(name)) return paint != null ? paint() : null;
        if (Cached(name, out Sprite had)) return had;
        asked.Add(name);
        Sprite sprite = Resources.Load<Sprite>(PathOf(name));
        Source from = Source.File;
        if (sprite == null && paint != null) { sprite = paint(); from = Source.Painted; }
        if (sprite == null) from = Source.None;
        cache[name] = sprite;
        sources[name] = from;
        return sprite;
    }

    /// <summary>
    /// The picture <paramref name="entry"/> names: its file, made a sprite with the painter's shape (scaled for a file drawn
    /// at another size), else the painter's own picture. Kept for the session. Null only when there is neither.
    /// </summary>
    public static Sprite Get(Entry entry)
    {
        if (entry == null) return null;
        if (Cached(entry.Name, out Sprite had)) return had;
        asked.Add(entry.Name);
        Sprite sprite = null;
        Source from = Source.None;
        Texture2D texture = Resources.Load<Texture2D>(PathOf(entry.Name));
        if (texture != null) { sprite = FromFile(entry, texture); from = Source.File; }
        else if (entry.Paint != null) { sprite = entry.Paint(); from = sprite != null ? Source.Painted : Source.None; }
        cache[entry.Name] = sprite;
        sources[entry.Name] = from;
        return sprite;
    }

    /// <summary>The painter's picture alone, never the file, never kept (the bake writes it; the Icons check compares it).</summary>
    public static Sprite Paint(Entry entry) => entry != null && entry.Paint != null ? entry.Paint() : null;

    /// <summary>
    /// A packed icon (its sheet name, "note_table") as a Sprite for an Image: cut from TextMesh Pro's default sprite asset (the
    /// sheet the step packed from the folder, so an Image and a line of text show one drawing), else its file while the sheet
    /// hasn't got it yet (a file added and the step not run), else null. Made again when the step rebuilt the asset.
    /// </summary>
    public static Sprite Packed(string sheetName)
    {
        if (string.IsNullOrEmpty(sheetName)) return null;
        TMP_SpriteAsset sheet = TMP_Settings.instance != null ? TMP_Settings.defaultSpriteAsset : null;
        if (!ReferenceEquals(sheet, packedFrom)) { packed.Clear(); packedFrom = sheet; }
        if (packed.TryGetValue(sheetName, out Sprite made))
        {
            if (made != null) return made;
            if (ReferenceEquals(made, null)) return null;   // not on this sheet nor in the folder: asked before, not looked for again
        }
        asked.Add(sheetName);
        Sprite sprite = null;
        Source from = Source.None;
        Texture2D texture = sheet != null ? sheet.spriteSheet as Texture2D : null;
        int index = texture != null ? sheet.GetSpriteIndexFromName(sheetName) : -1;
        if (index >= 0 && index < sheet.spriteCharacterTable.Count)
        {
            TMP_SpriteCharacter character = sheet.spriteCharacterTable[index];
            Glyph glyph = character != null ? character.glyph : null;
            if (glyph != null && glyph.glyphRect.width > 0 && glyph.glyphRect.height > 0)
            {
                var rect = new Rect(glyph.glyphRect.x, glyph.glyphRect.y, glyph.glyphRect.width, glyph.glyphRect.height);
                sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 100f);
                sprite.name = "Icon - " + sheetName;
                sprite.hideFlags = HideFlags.DontSave;
                from = Source.Sheet;
            }
        }
        if (sprite == null)
        {
            string file = FileOf(sheetName);
            Texture2D loose = file.Length > 0 ? Resources.Load<Texture2D>(PathOf(file)) : null;
            if (loose != null)
            {
                sprite = Sprite.Create(loose, new Rect(0f, 0f, loose.width, loose.height), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect);
                sprite.name = "Icon - " + sheetName;   // as a cut one is named: the labs find a picture by it (FurnitureCheck, DrinkButtonsCheck)
                sprite.hideFlags = HideFlags.DontSave;
                from = Source.File;
            }
        }
        packed[sheetName] = sprite;
        sources[sheetName] = from;
        return sprite;
    }

    /// <summary>True when the folder has a file for <paramref name="name"/> (a Resources load; the editor's checks look on disk).</summary>
    public static bool HasFile(string name) => !string.IsNullOrEmpty(name) && Resources.Load<Texture2D>(PathOf(name)) != null;

    /// <summary>Where the picture <paramref name="name"/> (or a packed icon's sheet name) came from this session; None if never asked.</summary>
    public static Source SourceOf(string name) => !string.IsNullOrEmpty(name) && sources.TryGetValue(name, out Source s) ? s : Source.None;

    /// <summary>Every name asked for this session (the labs).</summary>
    public static IReadOnlyCollection<string> Asked => asked;

    /// <summary>
    /// Forgets the pictures kept (every one, or those whose names start with <paramref name="prefix"/>), so the next ask reads
    /// the folder again (the bake, after writing files). With <paramref name="destroyPainted"/> a painter's picture is let go
    /// with its texture (NotePhotos.Forget's way); anything read from a file is only forgotten, never destroyed (its texture is
    /// the project's, and an Image may still show it).
    /// </summary>
    public static void Forget(string prefix = null, bool destroyPainted = false)
    {
        var names = new List<string>(cache.Keys);
        foreach (string name in names)
        {
            if (prefix != null && !name.StartsWith(prefix, StringComparison.Ordinal)) continue;
            Sprite sprite = cache[name];
            if (destroyPainted && sprite != null && SourceOf(name) == Source.Painted) Destroy(sprite, true);
            cache.Remove(name);
            sources.Remove(name);
        }
        if (prefix == null) { packed.Clear(); packedFrom = null; }
    }

    // ------------------------------------------------------------------ helpers

    // A kept picture, or false. A picture destroyed by someone else (a domain's end, an old Forget) is made again.
    static bool Cached(string name, out Sprite sprite)
    {
        if (!cache.TryGetValue(name, out sprite)) return false;
        if (sprite != null) return true;
        if (ReferenceEquals(sprite, null)) return true;   // asked before, and there was neither a file nor a painter
        cache.Remove(name);
        return false;
    }

    // A file as a sprite with the painter's shape: the same pixels per unit for the painter's size, so a file drawn larger
    // (his, at twice the size) is drawn the same size; FullRect, as every painter's sprite is used (a quad, never a cut mesh).
    static Sprite FromFile(Entry entry, Texture2D texture)
    {
        float scale = entry.Width > 0 ? texture.width / (float)entry.Width : 1f;
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), entry.Pivot,
            entry.PixelsPerUnit * scale, 0, SpriteMeshType.FullRect);
        sprite.name = "Icon - " + entry.Name;
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    static void Destroy(Sprite sprite, bool andTexture)
    {
        Texture2D texture = andTexture ? sprite.texture : null;
        if (Application.isPlaying)
        {
            UnityEngine.Object.Destroy(sprite);
            if (texture != null) UnityEngine.Object.Destroy(texture);
        }
        else
        {
            UnityEngine.Object.DestroyImmediate(sprite);
            if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
