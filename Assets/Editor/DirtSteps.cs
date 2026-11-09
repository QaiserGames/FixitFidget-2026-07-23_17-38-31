#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// THE DIRT'S EDITOR STEPS (8 Nov 2026, Round 6 E; his 7 Nov verdict on the dust)
//
//   Fixit Fidget > Bench > Grime 1 - Import the dirt's pictures (reimport)
//       Reimports Assets/Art/Grime (the tiles, the spots' pictures, the coat's shader) with the settings below and checks that
//       each loads by its name from Resources, is readable (the spots compose their masks from the pictures' pixels) and that the
//       coat's shader compiled. No scene or prefab changes; no Undo needed (import settings only, which the importer below sets
//       again on every import). Run it once after the pull; run it again whenever he drops his own pictures in.
//   Fixit Fidget > Bench > Dirt - a check (lab, Play Mode)
//       The dirt lab (DirtCheck): the target's close-up, the pixels, the gradual wipe, the cost, no lag in first person.
//
// THE IMPORTER (GrimeTextureImport): every texture under Assets/Art/Grime is imported readable and uncompressed (its alpha is a
// dirt's density: block compression would crumble it), mipmapped, at most 512 a side; the three tiles repeat (they are box-
// projected over a part), the spots' pictures clamp. Set at import, so a picture he replaces at the same name comes in right
// without a step; the step above is the hand that reimports the folder after a pull. Fix E2 (8 Nov 2026): Dust_Fine, the
// coat's specks, is read as data, not sRGB (its R is each speck's rank and its G the film's grain, numbers, not colours).
// ---------------------------------------------------------------------------
internal static class DirtSteps
{
    const string Menu = "Fixit Fidget/Bench/";
    const string Tag = "[Grime 1] ";
    public const string Folder = "Assets/Art/Grime";
    public const string Pictures = "Assets/Art/Grime/Resources/Grime";
    static readonly string[] Textures =
    {
        "Dust_Fine", "Lint", "Grime_Tint", "Fingerprint_1", "Fingerprint_2", "Fingerprint_3", "Dust_Patch_1", "Dust_Patch_2", "Grime_Caked_1", "Grime_Caked_2",
    };

    [MenuItem(Menu + "Grime 1 - Import the dirt's pictures (reimport)")]
    static void Reimport()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError(Tag + "Stop Play first."); return; }
        var report = new StringBuilder();
        int failures = 0;
        if (!AssetDatabase.IsValidFolder(Pictures))
        {
            Debug.LogError(Tag + "FAILED: " + Pictures + " isn't in the project (pull Round 6 E's files: Tools/Blender/draw_grime_tiles.py writes them).");
            return;
        }
        foreach (string name in Textures)
        {
            string path = Pictures + "/" + name + ".png";
            if (!File.Exists(path)) { failures++; report.AppendLine("FAIL  " + path + " is missing"); continue; }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var t = Resources.Load<Texture2D>("Grime/" + name);
            if (t == null) { failures++; report.AppendLine($"FAIL  {name}: doesn't load from Resources (Grime/{name})"); continue; }
            if (!t.isReadable) { failures++; report.AppendLine($"FAIL  {name}: not readable after the import (the importer should have set it)"); continue; }
            report.AppendLine($"PASS  {name}: {t.width} x {t.height}, readable, {(t.wrapMode == TextureWrapMode.Repeat ? "repeats" : "clamps")}, {t.mipmapCount} mip(s)");
        }
        string shaderPath = Pictures + "/Dust coat.shader";
        if (!File.Exists(shaderPath)) { failures++; report.AppendLine("FAIL  " + shaderPath + " is missing"); }
        else
        {
            AssetDatabase.ImportAsset(shaderPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            Shader shader = Shader.Find(DeviceGrime.ShaderName);
            bool errors = shader != null && ShaderUtil.ShaderHasError(shader);
            if (shader == null) { failures++; report.AppendLine($"FAIL  the shader \"{DeviceGrime.ShaderName}\" isn't found"); }
            else if (errors || !shader.isSupported)
            {
                failures++;
                var messages = ShaderUtil.GetShaderMessages(shader);
                report.AppendLine($"FAIL  the shader \"{DeviceGrime.ShaderName}\" didn't compile: " + string.Join(" | ", messages.Select(m => $"{m.message} (line {m.line})")));
            }
            else report.AppendLine($"PASS  the shader \"{DeviceGrime.ShaderName}\" compiled ({shader.passCount} pass)");
        }
        string line = Tag + (failures == 0 ? "PASS: the dirt's pictures and the coat's shader are in, readable and compiled." : failures + " FAILED.") + "\n" + report;
        if (failures == 0) Debug.Log(line); else Debug.LogError(line);
    }

    // ------------------------------------------------------------------ the lab

    [MenuItem(Menu + "Dirt - a check (lab, Play Mode)")]
    static void DirtLabStart()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("[Dirt check] Stop Play first."); return; }
        if (SceneManager.GetActiveScene().path != AcesCafeLayoutSetup.ScenePath)
        {
            Debug.LogError("[Dirt check] Open the café scene (" + AcesCafeLayoutSetup.ScenePath + ") first.");
            return;
        }
        BenchStage stage = Object.FindAnyObjectByType<BenchStage>(FindObjectsInactive.Include);
        if (stage == null || stage.matFrame == null || stage.toolRest == null)
        {
            Debug.LogError("[Dirt check] The bench has no repair mat or tool rest yet: run Fixit Fidget > Bench > Bench 7 - The forgiving stage (scene) first.");
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        SaveCheckpointStorage.Write(path, new SaveData());   // a fresh game: Day 1's morning, in the lab's own save
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(DirtCheck.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log("[Dirt check] The dirt: a lab session on a fresh Day 1 that stages the gunked phone and Grace's dusty camera, photographs them as the target " +
                  $"frames them, wipes with the pad's own cursor and measures the dust. Keep the Game view in front and leave the mouse and keyboard alone until it reports. Test save {path}.");
        EditorApplication.EnterPlaymode();
    }

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequests()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (PlayerPrefs.GetInt(DirtCheck.PendingKey, 0) != 0) { PlayerPrefs.DeleteKey(DirtCheck.PendingKey); PlayerPrefs.Save(); }
    }
}

/// <summary>The dirt's pictures imported readable and uncompressed, the tiles repeating and the spots' pictures clamping (the header).</summary>
internal sealed class GrimeTextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(DirtSteps.Folder + "/", System.StringComparison.Ordinal)) return;
        var importer = (TextureImporter)assetImporter;
        string name = Path.GetFileNameWithoutExtension(assetPath);
        bool tile = name == "Dust_Fine" || name == "Lint" || name == "Grime_Tint";
        importer.textureType = TextureImporterType.Default;
        importer.isReadable = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = true;
        // Fix E2: the specks' tile is data (R each speck's rank, G the film's grain: numbers the shader reads), the rest colour.
        importer.sRGBTexture = name != "Dust_Fine";
        importer.alphaIsTransparency = false;   // alpha is a density, never premultiplied or dilated
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Trilinear;
        importer.maxTextureSize = 512;
        importer.npotScale = TextureImporterNPOTScale.None;
    }
}
#endif
