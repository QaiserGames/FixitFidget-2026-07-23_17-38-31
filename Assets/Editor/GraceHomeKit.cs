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
                foreach (string key in new[] { "materials", "grace_materials" })
                    if (top.TryGetValue(key, out object ms) && ms is Dictionary<string, object> mats)
                        foreach (var pair in mats)
                            if (pair.Value is Dictionary<string, object> mat) m.materials[pair.Key] = mat;
                if (top.TryGetValue("finishes", out object fs) && fs is Dictionary<string, object> fin)
                    foreach (var pair in fin)
                        if (pair.Value is string s) m.finishes[pair.Key] = s;
                        else if (pair.Value is Dictionary<string, object> d && d.TryGetValue("material", out object mm) && mm is string ms2) m.finishes[pair.Key] = ms2;
            }
            catch (Exception e) { report.AppendLine($"  PROBLEM reading {Path.GetFileName(path)}: {e.Message}"); }
        }
        report.AppendLine($"  manifests: {(m.files.Count == 0 ? "none yet" : string.Join(", ", m.files))}; {m.pieces.Count} pieces, {m.materials.Count} materials, {m.finishes.Count} finish words");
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
            string hex = Str(pair.Value, "hex", "B0A89C");
            float smooth = Num(pair.Value, "smoothness", .3f);
            string texture = Str(pair.Value, "texture", null);
            Vector2 repeat = Vec2(pair.Value, "repeat_m", Vector2.one);
            Material mat = Make(name, hex, smooth, texture, repeat, ref made, ref textured);
            result[name] = mat;
        }
        AssetDatabase.SaveAssets();
        report.AppendLine($"  materials: {result.Count} in all ({made} new GHM_, {textured} with a texture)");
        return result;
    }

    /// <summary>A material of the house's own (GHM_ or the build's finishes): made once, brought up to date every build.</summary>
    public static Material Make(string name, string hex, float smoothness, string texture, Vector2 repeat, ref int made, ref int textured)
    {
        string path = NewMaterials + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Lit) { name = name, enableInstancing = true };
            AssetDatabase.CreateAsset(mat, path);
            made++;
        }
        if (mat.shader != Lit) mat.shader = Lit;
        ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out Color colour);
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));
        Texture2D tex = null;
        if (!string.IsNullOrEmpty(texture))
        {
            string tpath = texture.Replace('\\', '/');
            if (!tpath.StartsWith("Assets/", StringComparison.Ordinal)) tpath = Textures + "/" + Path.GetFileName(tpath);
            PrepareTexture(tpath);
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(tpath);
        }
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", tex != null ? Color.white * new Color(1f, 1f, 1f, colour.a) : colour);
        if (tex != null)
        {
            textured++;
            mat.SetTextureScale("_BaseMap", new Vector2(1f / Mathf.Max(.01f, repeat.x), 1f / Mathf.Max(.01f, repeat.y)));
        }
        bool seeThrough = name.Contains("Glass") || name.Contains("Net") || colour.a < .99f;
        SetSurface(mat, seeThrough);
        if (name.Contains("Glow"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);   // GraceHomeLamp lights it through a property block
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(mat);
        return mat;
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

    // A texture of the house: tiles, sRGB, mipmapped, seen at a glancing angle (floors, walls): anisotropic.
    static void PrepareTexture(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return;
        bool changed = ti.wrapMode != TextureWrapMode.Repeat || ti.anisoLevel < 8 || !ti.mipmapEnabled || !ti.sRGBTexture;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.anisoLevel = 8;
        ti.mipmapEnabled = true;
        ti.sRGBTexture = true;
        if (ti.DoesSourceTextureHaveAlpha() && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; changed = true; }
        if (changed) ti.SaveAndReimport();
    }

    // ------------------------------------------------------------------ models

    /// <summary>The model by name (the new folder first, then the old house's), its import settings and materials put right once a build.</summary>
    public static GameObject Model(string name, Dictionary<string, Material> materials, HashSet<string> configured, SortedSet<string> unmapped)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (string folder in new[] { NewModels, OldModels })
        {
            string path = folder + "/" + name + ".fbx";
            if (!File.Exists(path)) continue;
            if (folder == NewModels && configured.Add(path)) Configure(path, materials, unmapped);
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        return null;
    }

    static void Configure(string path, Dictionary<string, Material> materials, SortedSet<string> unmapped)
    {
        if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) return;
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.bakeAxisConversion = false;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importCameras = false;
        importer.importLights = false;
        importer.importVisibility = false;
        importer.importBlendShapes = false;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.isReadable = false;
        importer.addCollider = false;
        importer.importNormals = ModelImporterNormals.Import;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model != null)
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    string n = m.name.Replace(" (Instance)", "");
                    if (materials.TryGetValue(n, out Material target)) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), target);
                    else unmapped.Add(n);
                }
        importer.SaveAndReimport();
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
