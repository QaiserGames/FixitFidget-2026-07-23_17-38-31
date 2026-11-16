#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// GRACE'S NEW HOUSE: THE ART, AS THE BUILD FINDS IT (16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md §4, §5)
//
// The new house's pieces come from two Blender scripts made in the cloud (Tools/Blender/grace_home_arch.py: the stairs, windows,
// doors, kitchen, bath and lamps; grace_home_furniture.py and grace_home_textures.py: the furniture, the wallpapers, floors and
// tiles), each exported as GHM_*.fbx with a manifest (grace_home_arch.json, grace_home_furniture.json) in
// Assets/Art/Models/GraceHome; the old house's furniture that still fits is GH_*.fbx in Assets/Art/Models/GraceHouse. This reads
// the manifests, makes or updates the new materials (URP Lit, in Assets/Art/Materials/GraceHome: colour, smoothness, a texture
// tiled at its real size, glass and nets see-through, the lamps' glow), points every FBX's materials at them by name (the old
// GH_ ones in Assets/Art/Materials/GraceHouse and the café's CC_/DC_ ones are used as they are), and hands the build a model by
// name, or a grey stand-in the size of the plan's footprint while a piece hasn't landed: the build never waits for the art.
// ---------------------------------------------------------------------------
static class GraceHomeKit
{
    public const string NewModels = "Assets/Art/Models/GraceHome", OldModels = "Assets/Art/Models/GraceHouse";
    public const string NewMaterials = "Assets/Art/Materials/GraceHome", OldMaterials = "Assets/Art/Materials/GraceHouse";
    public const string CafeMaterials = "Assets/Art/Materials", Textures = "Assets/Art/Textures/GraceHome";

    /// <summary>What the manifests say: pieces by name, materials by name, the plan's finish words to material names.</summary>
    public sealed class Manifest
    {
        public readonly Dictionary<string, Dictionary<string, object>> pieces = new();
        public readonly Dictionary<string, Dictionary<string, object>> materials = new();
        public readonly Dictionary<string, string> finishes = new();
        /// <summary>A room's own finishes where they differ from the plan's words (the hall's boards drawn to its width, the bath's
        /// floor as one picture, its tiles to 1.2 m): "floor", "walls_to" (metres), "walls_above" (a material's name). By room name,
        /// whatever its capitals.</summary>
        public readonly Dictionary<string, Dictionary<string, object>> rooms = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>The ceilings' material, if the art names one.</summary>
        public string ceiling;
        /// <summary>A model's material that stands for one of the plan's finishes (a bay's floor is its room's floor; "ceiling"
        /// is the ceilings' paint): the material's name to the finish word.</summary>
        public readonly Dictionary<string, string> finishKeys = new(StringComparer.Ordinal);
        public readonly List<string> files = new();
    }

    public static Manifest ReadManifests(StringBuilder report)
    {
        var m = new Manifest();
        if (!Directory.Exists(NewModels)) { report.AppendLine($"  no {NewModels} yet: every new piece is a stand-in"); return m; }
        foreach (string path in Directory.GetFiles(NewModels, "*.json").OrderBy(p => p, StringComparer.Ordinal))
        {
            try
            {
                if (!(Json.Parse(File.ReadAllText(path)) is Dictionary<string, object> top)) continue;
                m.files.Add(Path.GetFileName(path));
                if (top.TryGetValue("pieces", out object ps) && ps is List<object> list)
                    foreach (object o in list)
                        if (o is Dictionary<string, object> piece && piece.TryGetValue("name", out object n) && n is string name)
                            m.pieces[name] = piece;
                // A material both manifests name (the stair runner: one draws it, the other wears it) is one material: the later
                // file's words win, the earlier one's others are kept (which faces to draw, say).
                foreach (string key in new[] { "materials", "grace_materials" })
                    if (top.TryGetValue(key, out object ms) && ms is Dictionary<string, object> mats)
                        foreach (var pair in mats)
                        {
                            if (!(pair.Value is Dictionary<string, object> mat)) continue;
                            if (m.materials.TryGetValue(pair.Key, out var had)) foreach (var kv in mat) had[kv.Key] = kv.Value;
                            else m.materials[pair.Key] = new Dictionary<string, object>(mat, StringComparer.Ordinal);
                            if (mat.TryGetValue("finish_key", out object fk) && fk is string word) m.finishKeys[pair.Key] = word;
                        }
                if (top.TryGetValue("finishes", out object fs) && fs is Dictionary<string, object> fin)
                    foreach (var pair in fin)
                        if (pair.Value is string s) m.finishes[pair.Key] = s;
                        else if (pair.Value is Dictionary<string, object> d && d.TryGetValue("material", out object mm) && mm is string ms2) m.finishes[pair.Key] = ms2;
                if (top.TryGetValue("finishes_by_room", out object fr) && fr is Dictionary<string, object> byRoom)
                    foreach (var pair in byRoom)
                        if (pair.Value is Dictionary<string, object> d) m.rooms[pair.Key] = d;
                if (top.TryGetValue("ceiling", out object ce) && ce is string ceiling) m.ceiling = ceiling;
                if (top.TryGetValue("finish_keys", out object fks) && fks is Dictionary<string, object> keys)
                    foreach (var pair in keys)
                        if (pair.Value is string word) m.finishKeys[pair.Key] = word;
            }
            catch (Exception e) { report.AppendLine($"  PROBLEM reading {Path.GetFileName(path)}: {e.Message}"); }
        }
        report.AppendLine($"  manifests: {(m.files.Count == 0 ? "none yet" : string.Join(", ", m.files))}; {m.pieces.Count} pieces, {m.materials.Count} materials, " +
                          $"{m.finishes.Count} finish words, {m.rooms.Count} rooms with finishes of their own");
        return m;
    }

    // ------------------------------------------------------------------ materials

    static Shader lit;
    static Shader Lit => lit != null ? lit : lit = Shader.Find("Universal Render Pipeline/Lit")
                         ?? throw new InvalidOperationException("The URP Lit shader was not found.");

    /// <summary>Every material the house can use, by name: the manifests' (made or updated in GraceHome), her old ones, the café's.</summary>
    public static Dictionary<string, Material> Materials(Manifest m, StringBuilder report)
    {
        EnsureFolder(NewMaterials);
        var result = new Dictionary<string, Material>(StringComparer.Ordinal);
        foreach (string folder in new[] { CafeMaterials, OldMaterials })
        {
            if (!AssetDatabase.IsValidFolder(folder)) continue;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetDirectoryName(path)?.Replace('\\', '/') != folder) continue;
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null) result[mat.name] = mat;
            }
        }
        int made = 0, textured = 0;
        foreach (var pair in m.materials)
        {
            string name = pair.Key;
            if (result.ContainsKey(name) && !name.StartsWith("GHM_", StringComparison.Ordinal)) continue;   // hers and the café's stay theirs
            if (m.finishKeys.ContainsKey(name)) continue;   // it stands for one of the plan's finishes: the build points it there
            result[name] = Make(name, pair.Value, ref made, ref textured);
        }
        if (!Application.isPlaying) AssetDatabase.SaveAssets();
        report.AppendLine($"  materials: {result.Count} in all ({made} new GHM_, {textured} with a texture)");
        return result;
    }

    /// <summary>A plain material of the house's own (the build's trims, stand-ins and unpainted finishes).</summary>
    public static Material Make(string name, string hex, float smoothness, string texture, Vector2 repeat, ref int made, ref int textured)
    {
        var spec = new Dictionary<string, object>(StringComparer.Ordinal) { ["hex"] = hex, ["smoothness"] = (double)smoothness };
        if (!string.IsNullOrEmpty(texture))
        {
            spec["texture"] = texture;
            spec["repeat_m"] = new List<object> { (double)repeat.x, (double)repeat.y };
        }
        return Make(name, spec, ref made, ref textured);
    }

    /// <summary>
    /// A material of the house's own (GHM_), as a manifest says it: made once, brought up to date every build (never while playing:
    /// an asset written during Play re-imports, and a re-import during Play has cost him his bold fonts before, 15 Nov). Its words:
    /// "hex" and "smoothness"; "texture" (the colour picture) and "normal"; "repeat_m" (the metres one tile covers: the house's
    /// faces carry their texture coordinates in metres) and "offset_m" (where the picture's corner must fall); "tint" (the hex
    /// colours a grey picture: the paints; otherwise a picture is shown as painted); "clamp" (one picture over one set of faces);
    /// "transparent", with "alpha" (a number; or the picture's own) and "render_faces": "both"; "emission" (a lamp's glow: lit by
    /// GraceHomeLamp through a property block, black until then).
    /// </summary>
    public static Material Make(string name, Dictionary<string, object> spec, ref int made, ref int textured)
    {
        string path = NewMaterials + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool playing = Application.isPlaying;
        if (mat != null && playing) return mat;                   // as the last build in edit mode left it
        if (mat == null)
        {
            mat = new Material(Lit) { name = name, enableInstancing = true };
            if (!playing) AssetDatabase.CreateAsset(mat, path);   // while playing: for this session only
            made++;
        }
        if (mat.shader != Lit) mat.shader = Lit;
        ColorUtility.TryParseHtmlString("#" + Str(spec, "hex", "B0A89C").TrimStart('#'), out Color colour);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", Mathf.Clamp01(Num(spec, "smoothness", .3f)));
        bool clamp = Flag(spec, "clamp"), tint = Flag(spec, "tint");
        Texture2D tex = Picture(Str(spec, "texture", null), clamp, false);
        Texture2D bump = Picture(Str(spec, "normal", null), clamp, true);
        float alpha = Num(spec, "alpha", float.NaN);
        bool seeThrough = Flag(spec, "transparent") || name.Contains("Glass") || name.Contains("Net") || colour.a < .99f;
        Color baseColour = tex != null && !tint ? Color.white : new Color(colour.r, colour.g, colour.b, 1f);
        baseColour.a = seeThrough && !float.IsNaN(alpha) ? Mathf.Clamp01(alpha) : tex != null ? 1f : colour.a;
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", baseColour);
        Vector2 scale = Vector2.one, offset = Vector2.zero;
        if (tex != null)
        {
            textured++;
            if (spec.ContainsKey("repeat_m"))
            {
                Vector2 repeat = Vec2(spec, "repeat_m", Vector2.one), at = Vec2(spec, "offset_m", Vector2.zero);
                scale = new Vector2(1f / Mathf.Max(.01f, repeat.x), 1f / Mathf.Max(.01f, repeat.y));
                offset = new Vector2(-at.x * scale.x, -at.y * scale.y);
            }
        }
        mat.SetTextureScale("_BaseMap", scale);
        mat.SetTextureOffset("_BaseMap", offset);
        mat.SetTexture("_BumpMap", bump);
        if (bump != null) { mat.EnableKeyword("_NORMALMAP"); mat.SetFloat("_BumpScale", 1f); } else mat.DisableKeyword("_NORMALMAP");
        SetSurface(mat, seeThrough);
        // A pane takes no glint from a lamp: on glass this smooth a lamp's highlight is one white-hot dot, and the night's bloom
        // makes a ball of light of it, hanging in the street outside her bay (her television's, in the photo of 16 Nov). What the
        // pane mirrors of the sky stays. Glass that isn't seen through (her TV's screen, a green shade) keeps its glint.
        bool glint = !(seeThrough && name.Contains("Glass"));
        mat.SetFloat("_SpecularHighlights", glint ? 1f : 0f);
        if (glint) mat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF"); else mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        bool both = Str(spec, "render_faces", null) == "both";
        mat.SetFloat("_Cull", both ? (float)CullMode.Off : (float)CullMode.Back);
        mat.doubleSidedGI = both;
        if (name.Contains("Glow") || spec.ContainsKey("emission"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);   // GraceHomeLamp lights it through a property block
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        if (!playing) EditorUtility.SetDirty(mat);
        return mat;
    }

    static bool Flag(Dictionary<string, object> d, string key) => d != null && d.TryGetValue(key, out object v) && v is bool b && b;

    /// <summary>A lamp's glow as the art says it (a material's "emission" hex), or the fallback.</summary>
    public static Color Emission(Manifest m, string material, Color fallback)
    {
        if (m != null && m.materials.TryGetValue(material, out var spec) && Str(spec, "emission", null) is string hex
            && ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out Color c)) return c;
        return fallback;
    }

    static Texture2D Picture(string texture, bool clamp, bool normal)
    {
        if (string.IsNullOrEmpty(texture)) return null;
        string path = texture.Replace('\\', '/');
        if (!path.StartsWith("Assets/", StringComparison.Ordinal)) path = Textures + "/" + Path.GetFileName(path);
        if (!Application.isPlaying) PrepareTexture(path, clamp, normal);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void SetSurface(Material mat, bool transparent)
    {
        mat.SetFloat("_Surface", transparent ? 1f : 0f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", transparent ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
        mat.SetFloat("_DstBlend", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
        mat.SetFloat("_ZWrite", transparent ? 0f : 1f);
        if (transparent) mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;
        mat.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
    }

    // A texture of the house: it tiles (or covers one set of faces: clamped), mipmapped, seen at a glancing angle (floors, walls):
    // anisotropic; a colour picture is sRGB, a normal map is imported as one. Re-imported only when a setting changes.
    static void PrepareTexture(string path, bool clamp, bool normal)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return;
        TextureWrapMode wrap = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        bool changed = ti.wrapMode != wrap || ti.anisoLevel < 8 || !ti.mipmapEnabled || ti.textureType != type || !normal && !ti.sRGBTexture;
        ti.textureType = type;
        ti.wrapMode = wrap;
        ti.anisoLevel = 8;
        ti.mipmapEnabled = true;
        if (!normal)
        {
            ti.sRGBTexture = true;
            if (ti.DoesSourceTextureHaveAlpha() && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }
        }
        if (changed) ti.SaveAndReimport();
    }

    // ------------------------------------------------------------------ models

    /// <summary>The model by name (the new folder first, then the old house's), its import settings and materials put right once a build.</summary>
    public static GameObject Model(string name, Dictionary<string, Material> materials, HashSet<string> configured, SortedSet<string> unmapped,
                                   Manifest manifest = null)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (string folder in new[] { NewModels, OldModels })
        {
            string path = folder + "/" + name + ".fbx";
            if (!File.Exists(path)) continue;
            if (folder == NewModels && configured.Add(path) && !Application.isPlaying) Configure(path, name, materials, unmapped, manifest);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        return null;
    }

    /// <summary>How many models the last builds re-imported (a setting or a material's target changed), for the report.</summary>
    public static int Reimported { get; set; }

    // A new model's import settings, and each of its materials pointed at the house's own by name (the manifest's list for the
    // piece, and whatever the model itself shows). Saved and re-imported only when something changes: a second build of the same
    // art imports nothing. Never while playing (Model).
    static void Configure(string path, string name, Dictionary<string, Material> materials, SortedSet<string> unmapped, Manifest manifest)
    {
        if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) return;
        bool changed = false;
        void Set<T>(T has, T want, Action<T> set) { if (!EqualityComparer<T>.Default.Equals(has, want)) { set(want); changed = true; } }
        Set(importer.globalScale, 1f, v => importer.globalScale = v);
        Set(importer.useFileScale, true, v => importer.useFileScale = v);
        Set(importer.bakeAxisConversion, false, v => importer.bakeAxisConversion = v);
        Set(importer.importAnimation, false, v => importer.importAnimation = v);
        Set(importer.animationType, ModelImporterAnimationType.None, v => importer.animationType = v);
        Set(importer.importCameras, false, v => importer.importCameras = v);
        Set(importer.importLights, false, v => importer.importLights = v);
        Set(importer.importVisibility, false, v => importer.importVisibility = v);
        Set(importer.importBlendShapes, false, v => importer.importBlendShapes = v);
        Set(importer.meshCompression, ModelImporterMeshCompression.Off, v => importer.meshCompression = v);
        Set(importer.isReadable, false, v => importer.isReadable = v);
        Set(importer.addCollider, false, v => importer.addCollider = v);
        Set(importer.importNormals, ModelImporterNormals.Import, v => importer.importNormals = v);
        Set(importer.materialImportMode, ModelImporterMaterialImportMode.ImportStandard, v => importer.materialImportMode = v);
        Set(importer.materialLocation, ModelImporterMaterialLocation.InPrefab, v => importer.materialLocation = v);
        var names = new SortedSet<string>(StringComparer.Ordinal);
        if (manifest != null && manifest.pieces.TryGetValue(name, out var piece) && piece.TryGetValue("materials", out object listed) && listed is List<object> list)
            foreach (object o in list) if (o is string s) names.Add(s);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var now = importer.GetExternalObjectMap();
        if (model != null)
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    // A material already pointed at one of ours shows under ours' name: the source's name is the remap's key.
                    bool isTarget = false;
                    foreach (var pair in now) if (pair.Value == m) { names.Add(pair.Key.name); isTarget = true; }
                    if (!isTarget) names.Add(m.name.Replace(" (Instance)", ""));
                }
        foreach (string n in names)
        {
            if (!materials.TryGetValue(n, out Material target) || target == null) { unmapped.Add(n); continue; }
            var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), n);
            if (now.TryGetValue(id, out UnityEngine.Object had) && had == target) continue;
            importer.AddRemap(id, target);
            changed = true;
        }
        if (!changed) return;
        importer.SaveAndReimport();
        Reimported++;
    }

    /// <summary>A copy of the model under parent (a prefab instance in the scene; a plain copy while playing), or null.</summary>
    public static GameObject Instantiate(GameObject model, Transform parent)
    {
        if (model == null) return null;
        GameObject go = Application.isPlaying ? Object.Instantiate(model) : (GameObject)PrefabUtility.InstantiatePrefab(model);
        if (go == null) go = Object.Instantiate(model);
        go.name = model.name;
        go.transform.SetParent(parent, false);
        return go;
    }

    // ------------------------------------------------------------------ small things

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    public static string Str(Dictionary<string, object> d, string key, string fallback) =>
        d != null && d.TryGetValue(key, out object v) && v is string s ? s : fallback;

    public static float Num(Dictionary<string, object> d, string key, float fallback) =>
        d != null && d.TryGetValue(key, out object v) && v is double x ? (float)x : fallback;

    public static Vector2 Vec2(Dictionary<string, object> d, string key, Vector2 fallback)
    {
        if (d == null || !d.TryGetValue(key, out object v) || !(v is List<object> l) || l.Count < 2) return fallback;
        return l[0] is double a && l[1] is double b ? new Vector2((float)a, (float)b) : fallback;
    }

    public static Vector3 Vec3(Dictionary<string, object> d, string key, Vector3 fallback)
    {
        if (d == null || !d.TryGetValue(key, out object v) || !(v is List<object> l) || l.Count < 3) return fallback;
        return l[0] is double a && l[1] is double b && l[2] is double c ? new Vector3((float)a, (float)b, (float)c) : fallback;
    }

    // ------------------------------------------------------------------ a small JSON reader (the manifests; no package needed)

    public static class Json
    {
        public static object Parse(string text)
        {
            int i = 0;
            object v = Value(text, ref i);
            return v;
        }

        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("unexpected end");
            char c = s[i];
            if (c == '{') return Obj(s, ref i);
            if (c == '[') return Arr(s, ref i);
            if (c == '"') return Text(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i == start) throw new FormatException("unexpected '" + c + "' at " + i);
            return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
        }

        static Dictionary<string, object> Obj(string s, ref int i)
        {
            var d = new Dictionary<string, object>(StringComparer.Ordinal);
            i++;
            Skip(s, ref i);
            if (i < s.Length && s[i] == '}') { i++; return d; }
            while (true)
            {
                Skip(s, ref i);
                string key = Text(s, ref i);
                Skip(s, ref i);
                if (i >= s.Length || s[i] != ':') throw new FormatException("':' expected at " + i);
                i++;
                d[key] = Value(s, ref i);
                Skip(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == '}') { i++; return d; }
                throw new FormatException("',' or '}' expected at " + i);
            }
        }

        static List<object> Arr(string s, ref int i)
        {
            var l = new List<object>();
            i++;
            Skip(s, ref i);
            if (i < s.Length && s[i] == ']') { i++; return l; }
            while (true)
            {
                l.Add(Value(s, ref i));
                Skip(s, ref i);
                if (i < s.Length && s[i] == ',') { i++; continue; }
                if (i < s.Length && s[i] == ']') { i++; return l; }
                throw new FormatException("',' or ']' expected at " + i);
            }
        }

        static string Text(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("'\"' expected at " + i);
            var b = new StringBuilder();
            i++;
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return b.ToString();
                if (c != '\\') { b.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u': b.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: b.Append(e); break;
                }
            }
            throw new FormatException("unterminated string");
        }
    }
}
#endif
