using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// THE QUALITY PRESET (30 Sept 2026): Low, Medium, High
//
// The three quality levels the Performance 2 step makes (see QualityPresetSteps). On the first run
// the game guesses one from the machine: a small graphics memory or an integrated GPU means Low, a
// modest card means Medium, anything else High. The guess is only a default: once the player has
// chosen (F4 cycles the presets for now; a settings screen is the phone session's), the choice is
// kept in PlayerPrefs and the guess is never made again. The editor is left alone: it runs whatever
// level is selected in Project Settings > Quality, so the labs and checks measure what they say.
//
// Why a guess at all: Mansoor's machine holds 240 fps at 4K on High, but the game should run well
// on a laptop too, and a laptop that starts on High and stutters is what a bad first impression is.
//
// THE CAMERA'S ANTI-ALIASING, PER LEVEL (his playtest of 6 Nov 2026, M70: "this little glitching
// that happens that I notice on certain pavements... when I walk or move"; fix 3.14). The likeliest
// cause (E2 §5) is no anti-aliasing at all: the main camera's post AA is off and MSAA is off at every
// level, so a curb lip or a slab joint a pixel thin blinks as the view moves a fraction of a degree.
// Fixit Fidget > Performance > Pavement AA (PavementAASteps, with Undo) turns AA on for the A/B with
// him in the editor, one of two ways: MSAA in each level's own pipeline asset, or the camera's post
// AA. The camera's setting is one for every level, so this keeps it per level: once the camera has a
// post AA (the step's B ran), High runs SMAA at high quality, Medium SMAA at medium and Low FXAA (the
// cheapest). A camera with none, as he played it, is left alone (and TAA, which no step sets), so
// nothing changes until the step has run. In the editor as well (unlike the level itself), so the
// A/B shows each level's own AA when a level is picked in Project Settings > Quality.
// ---------------------------------------------------------------------------
public static class QualityPreset
{
    public const string PrefKey = "FixitFidget.Quality";
    public static readonly string[] Names = { "Low", "Medium", "High" };

    /// <summary>The preset in force, as a name from <see cref="Names"/> (the quality level's name when it is not one of them).</summary>
    public static string Current => QualitySettings.names[QualitySettings.GetQualityLevel()];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyOnLaunch()
    {
        if (Application.isEditor) return;
        string wanted = PlayerPrefs.GetString(PrefKey, "");
        if (string.IsNullOrEmpty(wanted) || System.Array.IndexOf(Names, wanted) < 0) wanted = Suggested();
        Set(wanted, remember: false);
        Debug.Log($"[Quality] {Current} ({SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsMemorySize} MB; " +
                  (PlayerPrefs.HasKey(PrefKey) ? "the player's choice" : "the first-run guess") + ")");
    }

    /// <summary>The preset for this machine, from what the runtime can see: only used until the player chooses.</summary>
    public static string Suggested()
    {
        if (Application.isMobilePlatform) return "Low";
        string gpu = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant();
        int memory = SystemInfo.graphicsMemorySize;   // MB; integrated GPUs report little or a shared pool
        bool integrated = gpu.Contains("intel") && !gpu.Contains("arc") || gpu.Contains("iris") || gpu.Contains("uhd graphics") ||
                          gpu.Contains("radeon(tm) graphics") || gpu.Contains("radeon graphics") || gpu.Contains("vega 8") ||
                          gpu.Contains("apple m1") && !gpu.Contains("pro") && !gpu.Contains("max");
        if (integrated || memory > 0 && memory < 2048) return "Low";
        if (memory > 0 && memory < 6144 || gpu.Contains("geforce mx") || gpu.Contains("gtx 10") || gpu.Contains("gtx 16")) return "Medium";
        return "High";
    }

    /// <summary>Switch to a preset by name. Levels not made by the step (an old project state) fall back to the nearest index.</summary>
    public static void Set(string name, bool remember)
    {
        int level = System.Array.IndexOf(QualitySettings.names, name);
        if (level < 0)
        {
            int wanted = Mathf.Max(0, System.Array.IndexOf(Names, name));
            level = Mathf.Clamp(Mathf.RoundToInt(wanted * (QualitySettings.names.Length - 1) / 2f), 0, QualitySettings.names.Length - 1);
        }
        if (level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level, applyExpensiveChanges: true);
        ApplyCameraAntiAliasing();   // 6 Nov 2026 (3.14): the camera's post AA follows the level (the note at the top)
        GameSettings.ApplyFrameRate();   // 16 Nov 2026: a level carries its own V-sync; the player's frame rate stands over it
        if (remember)
        {
            PlayerPrefs.SetString(PrefKey, QualitySettings.names[level]);
            PlayerPrefs.Save();
        }
    }

    // 6 Nov 2026 (3.14): each scene's main camera gets its level's post AA as it loads (the note at the top).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CameraAntiAliasingOnLoad()
    {
        ApplyCameraAntiAliasing();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyCameraAntiAliasing();

    /// <summary>
    /// 6 Nov 2026 (3.14): the main camera's post AA for the level in force, once it has one at all (Pavement AA's B): SMAA high on
    /// High, SMAA medium on Medium, FXAA on Low. None (as he played it) and TAA are left as they are. Returns what the camera runs.
    /// </summary>
    public static AntialiasingMode ApplyCameraAntiAliasing()
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.TryGetComponent(out UniversalAdditionalCameraData data)) return AntialiasingMode.None;
        if (data.antialiasing != AntialiasingMode.SubpixelMorphologicalAntiAliasing && data.antialiasing != AntialiasingMode.FastApproximateAntialiasing)
            return data.antialiasing;
        string level = Current;
        if (level == "Low") data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        else
        {
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = level == "Medium" ? AntialiasingQuality.Medium : AntialiasingQuality.High;
        }
        return data.antialiasing;
    }

    /// <summary>The next preset round (Low, Medium, High, Low ...), remembered.</summary>
    public static string Cycle()
    {
        int at = System.Array.IndexOf(Names, Current);
        string next = Names[(at + 1 + Names.Length) % Names.Length];
        Set(next, remember: true);
        return Current;
    }
}
