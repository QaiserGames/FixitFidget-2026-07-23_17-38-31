#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Run = Playtest4Shared.Run;

// ---------------------------------------------------------------------------
// FIXIT FIDGET > ART > MARKER 1 - CHECK THE FLOOR MARKER'S FILES (8 Nov 2026, Round 6, Builder A; his call 2 of 7 Nov: the
// GTA-style column of light at Day 1's four moments)
//
// The marker is built in code while playing (FloorMarker.cs), so there is no scene step and nothing to save. Two things live
// as files, under Assets/Art/Resources/Marks/ (a Resources folder: a build keeps them, and the game loads them by name with no
// scene reference):
//   * FloorMarker.shader ("Fixit Fidget/Floor marker"): the column's and the disc's shader;
//   * marker-ring.png: the ring on the floor disc, a PLACEHOLDER for his art (painted by Tools/UI/draw_floor_marker.py; his
//     words of 7 Nov: "I will be reworking on all the artwork so make sure to have all those as placeholders"). Drop a file of
//     the same name over it and the game uses it.
// This check (read-only, Edit Mode) says whether both are in and sound: the shader compiles and is supported, the ring loads
// from Resources at 256 x 256 with the import settings the marker wants, its rim is pale gold, its middle a faint warm glow and
// its corner clear. Its last Console line: "[Floor marker] PASS: ..." or "[Floor marker] FAILED: ...". Report:
// Logs/Art/marker-1-check-<time>.txt.
//
// THE IMPORT SETTINGS come from the postprocessor below, for every PNG dropped into that folder (his file gets them too, no step
// to run): a plain texture (not a sprite: it is laid on a mesh), sRGB, alpha is transparency, mipmaps on (it is seen from 3 m and
// from 30 m), clamped (the quad's edge must not wrap the rim round), bilinear, anisotropic 8, uncompressed (the soft gradients
// band under DXT), at most 256 px.
//
// 8 Nov 2026 (Fix A3, after run 2's photos; the director: "Run 2's ring is a darker mustard line ... the target is pale gold ...
// with a soft halo and a warm glow just inside the rim"): the ring is repainted (draw_floor_marker.py: the rim at 0.757 of the
// quad's radius, a halo out to its edge, a warm glow inside, the hue #FFC76D), and the shader gained the disc's brightness and
// glow (_Intensity, _GlowPower), set per view by FloorMarker; the depth test is LEqual in both views now (never through a
// person). Anisotropic 8 on the ring, because the floor disc is seen at a slant from both cameras and plain trilinear blurs its
// rim into the floor there (the model of the post chain that chose the colours sampled it so).
// ---------------------------------------------------------------------------
public static class FloorMarkerSteps
{
    const string Menu = "Fixit Fidget/Art/";
    const string Tag = "[Floor marker] ";
    public const string Folder = "Assets/Art/Resources/Marks";
    public const string RingPath = Folder + "/marker-ring.png";
    public const string ShaderPath = Folder + "/FloorMarker.shader";
    public const string MenuCheck = Menu + "Marker 1 - Check the floor marker's files (read-only)";

    [MenuItem(MenuCheck, false, 40)]
    static void Check() => Perform("Marker 1 - Check the floor marker's files", "marker-1-check");

    [MenuItem(MenuCheck, true)]
    static bool CanRun() => Playtest4Shared.NotPlaying();

    static void Perform(string title, string label)
    {
        var run = new Run(title, label);
        run.Text.AppendLine($"{title}   ({DateTime.Now:yyyy-MM-dd HH:mm:ss})");
        try
        {
            run.Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play Mode first (Edit › Play Mode › Play).");

            run.Section("The shader");
            Shader shader = Shader.Find(FloorMarker.ShaderName);
            run.Check(shader != null, $"\"{FloorMarker.ShaderName}\" is found ({ShaderPath})");
            // 8 Nov 2026 (Fix A2): the way the game asks for it first, by its file under Resources (FloorMarker.ShaderResource).
            Shader byPath = Resources.Load<Shader>(FloorMarker.ShaderResource);
            run.Check(byPath != null && byPath == shader, $"...and by its file, Resources/{FloorMarker.ShaderResource}, the same shader (the game asks that way first)");
            if (shader != null)
            {
                run.Check(shader.isSupported, "...and compiles for this platform (Shader.isSupported)");
                run.Check(AssetDatabase.GetAssetPath(shader) == ShaderPath, $"...from {AssetDatabase.GetAssetPath(shader)} (expected {ShaderPath}: a Resources folder, so a build keeps it)");
                var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                try
                {
                    run.Check(material.HasProperty("_Column") && material.HasProperty("_Alpha") && material.HasProperty("_ColorBase") && material.HasProperty("_ColorTop"),
                        "...with the marker's properties (_Column, _Alpha, _ColorBase, _ColorTop)");
                    // 8 Nov 2026 (Fix A2): the depth test and the column's strength are the material's (FloorMarker sets them with the
                    // view), and the top rim has its pixel floor. Fix A3: LEqual in both views (never drawn over a person), and the
                    // disc's brightness and glow (_Intensity, _GlowPower: 1.6 and 0.7 from above, 1.35 and 1.3 in first person).
                    run.Check(material.HasProperty("_ZTest") && material.HasProperty("_Strength") && material.HasProperty("_RimPixels"),
                        "...and the view's (_ZTest, _Strength) and the rim's pixel floor (_RimPixels)");
                    run.Check(material.HasProperty("_Intensity") && material.HasProperty("_GlowPower"),
                        "...and the disc's brightness and glow (_Intensity, _GlowPower: Fix A3, the target's pale gold)");
                    if (material.HasProperty("_ZTest") && material.HasProperty("_Strength"))
                        run.Check(Mathf.Approximately(material.GetFloat("_ZTest"), 4f) && Mathf.Approximately(material.GetFloat("_Strength"), FloorMarker.FirstPersonStrength),
                            $"...its defaults first person's: ZTest {material.GetFloat("_ZTest"):0} (4, LEqual, both views), the column's strength {material.GetFloat("_Strength"):0.00} ({FloorMarker.FirstPersonStrength:0.00})");
                    if (material.HasProperty("_Intensity") && material.HasProperty("_GlowPower"))
                        run.Check(Mathf.Approximately(material.GetFloat("_Intensity"), FloorMarker.FirstPersonIntensity) && Mathf.Approximately(material.GetFloat("_GlowPower"), FloorMarker.FirstPersonGlow),
                            $"...the disc's defaults first person's too: intensity {material.GetFloat("_Intensity"):0.00} ({FloorMarker.FirstPersonIntensity:0.00}), glow power {material.GetFloat("_GlowPower"):0.00} ({FloorMarker.FirstPersonGlow:0.00})");
                    run.Check(material.renderQueue >= 3000, $"...drawn in the transparent queue ({material.renderQueue})");
                }
                finally { UnityEngine.Object.DestroyImmediate(material); }
            }

            run.Section("The ring");
            var ring = Resources.Load<Texture2D>(FloorMarker.RingTexture);
            run.Check(ring != null, $"Resources/{FloorMarker.RingTexture} loads ({RingPath})");
            var importer = AssetImporter.GetAtPath(RingPath) as TextureImporter;
            run.Check(importer != null, "...its importer is a TextureImporter");
            if (ring != null && importer != null)
            {
                run.Check(ring.width == 256 && ring.height == 256, $"...256 x 256 ({ring.width} x {ring.height})");
                bool settings = MarkerSettings(importer);
                if (!settings)
                {
                    // The postprocessor sets them on import; a file imported before this round gets them now (a reimport, idempotent).
                    run.Info("its import settings weren't the marker's: reimporting it through the postprocessor below");
                    AssetDatabase.ImportAsset(RingPath, ImportAssetOptions.ForceUpdate);
                    importer = AssetImporter.GetAtPath(RingPath) as TextureImporter;
                    settings = importer != null && MarkerSettings(importer);
                    ring = Resources.Load<Texture2D>(FloorMarker.RingTexture);
                }
                run.Check(settings, "...a plain sRGB texture, alpha as transparency, mipmaps on, clamped, bilinear, anisotropic 8, uncompressed, at most 256 px");
                // The pixels, read from the file itself (the imported texture may not be readable). Fix A3: the rim pale gold and
                // solid at its middle, FloorMarker.RimMiddle of the radius (0.757); the middle a faint warm glow, not clear (so the
                // inside never reads as a hole: the director's 04b); the corner, outside the disc, clear.
                var file = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                try
                {
                    bool loaded = file.LoadImage(File.ReadAllBytes(RingPath));
                    run.Check(loaded, "...its PNG decodes");
                    if (loaded)
                    {
                        int w = file.width, h = file.height;
                        Color rim = file.GetPixel(Mathf.RoundToInt(w * (.5f + FloorMarker.RimMiddle * .5f)), h / 2);
                        Color middle = file.GetPixel(w / 2, h / 2);
                        Color corner = file.GetPixel(2, 2);
                        bool gold = rim.a > .9f && rim.r > .9f && rim.g > .7f && rim.g < .85f && rim.b > .35f && rim.b < .5f;
                        run.Check(gold, $"...its rim at {FloorMarker.RimMiddle:0.000} of the radius is pale gold and solid (#{ColorUtility.ToHtmlStringRGBA(rim)}; the hue #FFC76D, drawn brighter by the shader)");
                        run.Check(middle.a > .1f && middle.a < .25f, $"...its middle a faint warm glow, not clear and not filled (alpha {middle.a:0.00}; 0.16 painted)");
                        run.Check(corner.a < .05f, $"...and its corner, outside the disc, clear (alpha {corner.a:0.00})");
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(file); }
            }

            run.Section("The drawing script");
            run.Check(File.Exists("Tools/UI/draw_floor_marker.py"), "Tools/UI/draw_floor_marker.py paints the placeholder (his file replaces it)");

            if (run.Failures > 0) throw new Playtest4Shared.Refused($"{run.Failures} check(s) failed.");
            run.Text.AppendLine().AppendLine($"PASS: the floor marker's shader and ring are in; {run.Passes} check(s) passed.");
            Debug.Log(Tag + $"PASS: the floor marker's shader and ring are in ({run.Passes} check(s) passed). Report: {Write(run)}");
        }
        catch (Exception e)
        {
            bool refused = e is Playtest4Shared.Refused;
            run.Text.AppendLine().AppendLine((refused ? "REFUSED: " : "ERROR: ") + e.Message);
            if (!refused) run.Text.AppendLine(e.ToString());
            Debug.LogError(Tag + $"FAILED: {title}: {e.Message}  Report: {Write(run)}");
        }
    }

    // The ring's import settings, as the postprocessor below sets them.
    static bool MarkerSettings(TextureImporter importer) =>
        importer.textureType == TextureImporterType.Default && importer.alphaIsTransparency && importer.sRGBTexture
        && importer.mipmapEnabled && importer.wrapMode == TextureWrapMode.Clamp && importer.filterMode == FilterMode.Bilinear
        && importer.anisoLevel >= 8 && importer.textureCompression == TextureImporterCompression.Uncompressed && importer.maxTextureSize <= 256;

    static string Write(Run run)
    {
        string root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "Art");
        Directory.CreateDirectory(root);
        string path = Path.Combine(root, $"{run.Label}-{DateTime.Now:yyyy-MM-dd_HHmmss}.txt");
        File.WriteAllText(path, run.Text.ToString());
        File.WriteAllText(Path.Combine(root, $"{run.Label}-last.txt"), run.Text.ToString());
        return path;
    }
}

/// <summary>
/// Every PNG under Assets/Art/Resources/Marks/ imports as the marker wants it (see FloorMarkerSteps' header), his dropped-in
/// files included: no step to run after a replacement.
/// </summary>
public sealed class FloorMarkerTexturePostprocessor : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(FloorMarkerSteps.Folder + "/", StringComparison.Ordinal) || !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.anisoLevel = 8;   // Fix A3: the disc is seen at a slant from both cameras (FloorMarkerSteps' header)
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 256;
    }
}
#endif
