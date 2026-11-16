using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// A scene-bound lighting pass driven by the existing shop clock. It owns no
/// timers or closing rules; the same day progression drives work and sunset.
/// A night walk (night step 4, <see cref="NightWalk"/>) can hold the hour at night,
/// add a moon and dim the café's own lights through <see cref="SetNight"/>; by
/// default all three are neutral, so the day plays exactly as before. While the
/// moon is up, stars and the moon itself are drawn in the sky (<see cref="NightSky"/>,
/// the second playtest, 29 Sept); by day nothing of it exists.
///
/// THE LAST HOUR IS GOLDEN (19 Oct 2026, his answer to playtest 7: the orange tint at
/// last orders and the red tint at closing "doesnt fit the overall cozy aesthetic
/// despite we needing something like that but not that"). The HUD's screen tints are
/// gone; the light through the windows tells the last hour instead. The dusk was
/// already warm from 16:24, but night fell from 18:48, so by last orders (19:00) the
/// room was going blue and dark. Now: night falls from 19:06 and is down by 20:06, so
/// the first half of the last hour stays in the warm dusk; the evening ambient on the
/// walls (the equator term) warms toward honey with the dusk instead of staying the
/// day's cool grey; and the window and lamp glow lifts by a fifth from last orders
/// until the night takes over (<c>goldenHour</c> in the sample). No new lights; the
/// sun's path and the night's own look are unchanged.
///
/// THE STREET'S DARK (16 Nov 2026, Round 2; the ledger's hole 4, the audit's LC3; his M72: the night "should feel very
/// scared"). The night street read as easily as the day: from the roof, median 29-40 of 255 with 20-33% of the frame in deep
/// dark, where the café's own evening is median 15 with 64%. The night's own scales are <see cref="NightLook"/>: the moon, the
/// three ambient colours, the reflections, the haze and the outdoor warm lights, each 1 for the look as it was. They apply only
/// on a night walk, outdoors, in step with the night (the sample's night), so the day, the dusk, the café's own evening and the
/// inside of a house (Indoor Ambient's dark) are untouched. No serialized value changes. The lab that tries them is
/// NightLookSweep (Fixit Fidget > Night > Night look - the sweep); the lead picks, and sets the Chosen constants.
/// The same day's second sweep found the hole the dark was hiding (Ace, away from every lamp, luma 12 on a road of 14): the
/// people of the night keep a light of their own (<see cref="MoonOnPeople"/>; NightLook.People is its strength).
///
/// CHOSEN (16 Nov 2026, from four runs of the sweep on his Mac; reports night-look-sweep-2026-11-16_124542, _125629, _131456,
/// _132043): the moon x0.28, the ambient, reflections and haze x0.4, the outdoor warm lights as they were; the people's moon
/// 0.3. From the roof the street went from median 39.6-40.1 with 19-22% in deep dark to 22.9-24.1 with 52-54% (the target:
/// 25 or less, 40% or more), first person from 35.6 / 34% to 22.1 / 53%, every lamp pool whole. The first candidates to meet
/// the target in every roof place were the moon x0.28 with the ambient x0.5 and x0.4; x0.4 has the wider margin (23.9 for
/// 24.6 at the bins) and no eye could tell them apart. In the street's dark Ace's figure went from 1.1 to 1 on the ground
/// behind it (never made out, before any of this) to 4.2 to 1.
/// </summary>
[DisallowMultipleComponent]
public sealed class CafeDaylight : MonoBehaviour
{
    [Header("Scene references")]
    public DayClock clock;
    public Light sun;
    [Tooltip("Use Skybox/Procedural with a sun disk. A private copy is used during play.")]
    public Material sky;
    [Tooltip("Authored intensities are the evening brightness; use a few shadowless lights.")]
    public Light[] warmLights = Array.Empty<Light>();
    [Tooltip("Only these renderers' matching materials receive the evening window/lamp glow.")]
    public Renderer[] emissiveRenderers = Array.Empty<Renderer>();
    public Material[] emissiveMaterials = Array.Empty<Material>();

    [Header("Neighborhood atmosphere")]
    [Range(0f, 360f)] public float morningSunAzimuth = 110f;
    [Range(0f, 360f)] public float eveningSunAzimuth = 255f;
    [Min(0f)] public float daylightIntensity = 1.25f;
    [Range(0f, 1f)] public float daytimeLampStrength = .4f;
    [ColorUsage(false, true)] public Color eveningGlow = new Color(1.35f, .70f, .27f);
    public bool useDistanceHaze = true;
    [Min(1f)] public float hazeStart = 55f;
    [Min(2f)] public float hazeEnd = 160f;

    [Header("Night walk: the moon (only while a night walk runs)")]
    [Range(10f, 80f)] public float moonAltitude = 42f;
    [Range(0f, 360f)] public float moonAzimuth = 215f;
    public Color moonColor = new Color(.62f, .72f, 1f);
    [Min(0f)] public float moonIntensity = .32f;
    [Tooltip("Stars, and the moon where the moonlight comes from, drawn in the sky while the moon is up (NightSky). Off: the night sky as before.")]
    public bool nightSky = true;

    [Header("Indoors at night (the break-ins)")]
    [Tooltip("How much of the night's ambient light reaches the rooms of a house Ace is in (1 = all of it). Lower, and a room goes dark between its lamps, which is what makes the lamps read; the street outside dims with it while Ace is indoors (5 Oct 2026, the house interiors plan).")]
    [Range(0f, 1f)] public float indoorAmbient = .35f;
    [Tooltip("Seconds for the ambient to settle after Ace steps in or out.")]
    [Min(.05f)] public float indoorSeconds = .5f;

    /// <summary>
    /// The night's own look (16 Nov 2026, Round 2; see the header): scales on the night walk's light, 1 = the look as it was
    /// before. Each is applied as Lerp(1, scale, night), the night counted only on a night walk and outdoors, so nothing by
    /// day, at dusk, in the café's own evening or inside a house changes. The Chosen constants are the shipped look (the lead
    /// sets them from the sweep's report); the statics are what a lab may try for one Play session, put back at every Play.
    /// </summary>
    public static class NightLook
    {
        /// <summary>The look the game ships with (chosen 16 Nov 2026: see the header). The look as it was before is 1 for every one.</summary>
        public const float ChosenMoon = .28f, ChosenAmbient = .4f, ChosenReflections = .4f, ChosenHaze = .4f, ChosenLampsOutdoors = 1f;
        /// <summary>The moon kept on people (MoonOnPeople): the strength of a moon of their own, 0 for none (the look as it was).</summary>
        public const float ChosenPeople = .3f;
        /// <summary>The moonlight's strength (times Moon Intensity and the night walk's moon).</summary>
        public static float Moon = ChosenMoon;
        /// <summary>The three ambient colours' strength (sky, equator, ground) at night.</summary>
        public static float Ambient = ChosenAmbient;
        /// <summary>The reflections' strength at night (the night's 0.2, times this).</summary>
        public static float Reflections = ChosenReflections;
        /// <summary>The distance haze's colour at night (its brightness: distant things fade to a darker blue).</summary>
        public static float Haze = ChosenHaze;
        /// <summary>The warm lights outside the café room (Warm Lights; not the street lamps of the night walk, which stay).</summary>
        public static float LampsOutdoors = ChosenLampsOutdoors;
        /// <summary>The moon kept on people while a night walk runs, indoors and out (MoonOnPeople reads it every frame).</summary>
        public static float People = ChosenPeople;

        /// <summary>Back to the shipped look (every Play, and after a lab).</summary>
        public static void Reset()
        {
            Moon = ChosenMoon; Ambient = ChosenAmbient; Reflections = ChosenReflections; Haze = ChosenHaze; LampsOutdoors = ChosenLampsOutdoors;
            People = ChosenPeople;
        }

        /// <summary>For reports: the scales now.</summary>
        public static string Describe() =>
            $"moon x{Moon:0.00}, ambient x{Ambient:0.00}, reflections x{Reflections:0.00}, haze x{Haze:0.00}, outdoor warm lights x{LampsOutdoors:0.00}, " +
            $"the moon on people {People:0.00}";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetNightLook() => NightLook.Reset();

    /// <summary>The café room: lights inside it are the café's own, dimmed while it is closed for the night.</summary>
    public static readonly Rect CafeInside = Rect.MinMaxRect(-7.4f, .1f, 7.4f, 18f);

    /// <summary>Night walk: the hour held (null: the clock's), the moon (0-1) and the café's own lights (1: as by day).</summary>
    public float? HourOverride { get; private set; }
    public float MoonStrength { get; private set; }
    public float InteriorLampScale { get; private set; } = 1f;
    /// <summary>1 while Ace is inside a house at night (GraceHouse says so); the ambient is scaled by Indoor Ambient, smoothly.</summary>
    public float IndoorTarget { get; private set; }
    /// <summary>The smoothed indoors amount (0 outside, 1 inside) the ambient is dimmed by right now.</summary>
    public float Indoor => indoor;
    float indoor;

    public struct LightingSample
    {
        public float hour, altitude, sunStrength, dusk, night, skyExposure;
        /// <summary>The last hour's lift on the window and lamp glow (0 before last orders, up to 1 at about 19:40, back to 0 as night falls).</summary>
        public float goldenHour;
        public Color sunColor, skyTint, ambientSky, ambientEquator, ambientGround, hazeColor;
    }

    struct RendererState { public Renderer renderer; public Material[] materials; }
    struct LightState { public Light light; public float intensity; public bool inside; }

    readonly List<RendererState> rendererStates = new();
    readonly List<LightState> lightStates = new();
    readonly Dictionary<Material, Material> glowCopies = new();
    Material skyCopy, previousSky;
    NightSky nightSkyView;
    Light previousSun;
    Quaternion previousSunRotation;
    Color previousSunColor;
    float previousSunIntensity, previousReflectionIntensity;
    AmbientMode previousAmbientMode;
    Color previousAmbientSky, previousAmbientEquator, previousAmbientGround, previousFogColor;
    bool previousFog, captured;
    FogMode previousFogMode;
    float previousFogStart, previousFogEnd, lastAppliedHour = float.NaN, nextUpdate;

    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
    static readonly int Exposure = Shader.PropertyToID("_Exposure");
    static readonly int GroundColor = Shader.PropertyToID("_GroundColor");
    static readonly int AtmosphereThickness = Shader.PropertyToID("_AtmosphereThickness");

    void Start()
    {
        if (clock == null) clock = DayClock.Instance;
        Capture();
        ApplyAtHour(HourOverride ?? (clock != null ? clock.CurrentHour : 9f));
    }

    void Update()
    {
        // Unscaled scheduling lets the final closing light reach a paused recap,
        // while CurrentHour itself remains frozen when the player pauses.
        if (clock == null && !HourOverride.HasValue) return;
        // Indoors at night: the ambient settles toward Indoor Ambient every frame while Ace steps in or out.
        bool moving = !Mathf.Approximately(indoor, IndoorTarget);
        if (moving) indoor = Mathf.MoveTowards(indoor, IndoorTarget, Time.unscaledDeltaTime / Mathf.Max(.05f, indoorSeconds));
        if (!moving && Time.unscaledTime < nextUpdate) return;
        nextUpdate = Time.unscaledTime + .1f;
        float hour = HourOverride ?? clock.CurrentHour;
        if (!captured || moving || Mathf.Abs(hour - lastAppliedHour) > .0001f)
            ApplyAtHour(hour);
    }

    /// <summary>
    /// Ace is inside a house (true) or out again (false): at night the ambient light is scaled down to Indoor
    /// Ambient over Indoor Seconds, so the rooms are dark between their lamps. By day it changes nothing.
    /// </summary>
    public void SetIndoors(bool inside)
    {
        IndoorTarget = inside ? 1f : 0f;
    }

    /// <summary>
    /// Night walk: hold the hour (null hands it back to the clock), add a moon (0-1)
    /// and scale the café's own lights inside the room (1 = as by day). Applied at once.
    /// </summary>
    public void SetNight(float? hour, float moon, float interiorLamps)
    {
        HourOverride = hour.HasValue ? Mathf.Clamp(hour.Value, 0f, 24f) : (float?)null;
        MoonStrength = Mathf.Clamp01(moon);
        InteriorLampScale = Mathf.Max(0f, interiorLamps);
        if (Application.isPlaying) ApplyAtHour(HourOverride ?? (clock != null ? clock.CurrentHour : 9f));
    }

    /// <summary>Pure sampling for editor previews/checks; does not advance the day or change the scene.</summary>
    public static LightingSample EvaluateAtHour(float hour)
    {
        hour = Mathf.Clamp(hour, 0f, 24f);
        // Night falls from 19:06 (was 18:48), so the first half of the café's last hour (19:00-20:00) keeps the dusk's warmth.
        float night = Mathf.Max(1f - Smooth(5.8f, 7.2f, hour), Smooth(19.1f, 20.1f, hour));
        float dusk = Smooth(16.4f, 19f, hour);
        // The last hour's lift on the glow: up from last orders, gone again as the night takes over.
        float goldenHour = Smooth(19f, 19.6f, hour) * (1f - night);
        float altitude = Mathf.Sin((hour - 6.5f) / 12.75f * Mathf.PI) * 60f;
        float strength = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-1f, 28f, altitude));
        Color daylightSky = new Color(.59f, .70f, .84f);
        Color eveningSky = new Color(.58f, .43f, .40f);
        return new LightingSample
        {
            hour = hour,
            altitude = altitude,
            dusk = dusk,
            night = night,
            goldenHour = goldenHour,
            sunStrength = strength,
            sunColor = Color.Lerp(new Color(1f, .94f, .80f), new Color(1f, .42f, .18f), dusk),
            skyExposure = Mathf.Lerp(1.05f, .13f, night),
            skyTint = Color.Lerp(Color.Lerp(new Color(.49f, .52f, .56f),
                new Color(.65f, .46f, .36f), dusk), new Color(.18f, .23f, .36f), night),
            ambientSky = Color.Lerp(Color.Lerp(daylightSky, eveningSky, dusk), new Color(.10f, .14f, .23f), night),
            // The walls' ambient warms with the dusk (it used to stay the day's cool grey until night took it).
            ambientEquator = Color.Lerp(Color.Lerp(new Color(.40f, .43f, .47f), new Color(.50f, .41f, .33f), dusk), new Color(.12f, .11f, .16f), night),
            ambientGround = Color.Lerp(new Color(.25f, .22f, .19f), new Color(.055f, .055f, .07f), night),
            hazeColor = Color.Lerp(Color.Lerp(new Color(.68f, .77f, .83f),
                new Color(.79f, .57f, .42f), dusk), new Color(.075f, .10f, .17f), night)
        };
    }

    /// <summary>Apply a visual sample without changing the clock. The next clock tick resumes normal lighting.</summary>
    public void ApplyAtHour(float hour)
    {
        // Runtime copies protect the authored material assets. Edit-mode tools
        // should use EvaluateAtHour rather than leaving unsaved clone references.
        if (!Application.isPlaying) return;
        if (!captured) Capture();
        var sample = EvaluateAtHour(hour);
        lastAppliedHour = sample.hour;
        // The night's own look (NightLook, 16 Nov 2026): how much of it applies now. Only on a night walk, and not inside a
        // house (Indoor Ambient has the rooms' dark already), so the day, the dusk and the café's evening are as they were.
        NightWalk walk = NightWalk.Instance;
        float look = walk != null && walk.Active ? sample.night * (1f - indoor) : 0f;
        float ambientScale = Mathf.Lerp(1f, NightLook.Ambient, look);
        // Night walk only: once the sun is down, the same light becomes the moon.
        float moon = MoonStrength * sample.night * Mathf.Clamp01(1f - sample.sunStrength * 4f) * Mathf.Lerp(1f, NightLook.Moon, look);
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(sample.altitude,
                Mathf.LerpAngle(morningSunAzimuth, eveningSunAzimuth, Mathf.InverseLerp(9f, 20f, sample.hour)), 0f);
            sun.color = sample.sunColor;
            sun.intensity = daylightIntensity * sample.sunStrength;
            if (moon > 0f)
            {
                sun.transform.rotation = Quaternion.Euler(moonAltitude, moonAzimuth, 0f);
                sun.color = moonColor;
                sun.intensity = moonIntensity * moon;
            }
        }
        // Indoors at night: the ambient goes down to Indoor Ambient while Ace is in a house (GraceHouse; Update eases it).
        float keep = Mathf.Lerp(1f, indoorAmbient, indoor * sample.night);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = sample.ambientSky * (keep * ambientScale);
        RenderSettings.ambientEquatorColor = sample.ambientEquator * (keep * ambientScale);
        RenderSettings.ambientGroundColor = sample.ambientGround * (keep * ambientScale);
        RenderSettings.reflectionIntensity = Mathf.Lerp(previousReflectionIntensity, .2f, sample.night) * keep * Mathf.Lerp(1f, NightLook.Reflections, look);
        if (useDistanceHaze)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = hazeStart;
            RenderSettings.fogEndDistance = Mathf.Max(hazeStart + 1f, hazeEnd);
            Color haze = sample.hazeColor * Mathf.Lerp(1f, NightLook.Haze, look);
            haze.a = sample.hazeColor.a;
            RenderSettings.fogColor = haze;
        }
        if (skyCopy != null)
        {
            SetColor(skyCopy, SkyTint, sample.skyTint);
            SetColor(skyCopy, GroundColor, sample.ambientGround);
            SetFloat(skyCopy, Exposure, sample.skyExposure);
            SetFloat(skyCopy, AtmosphereThickness, Mathf.Lerp(1f, 1.2f, sample.dusk));
        }
        ShowNightSky(nightSky ? moon : 0f);
        float evening = Mathf.Max(sample.night, Smooth(17f, 19.3f, sample.hour));
        float lamps = Mathf.Lerp(daytimeLampStrength, 1f, evening);
        float outdoorLamps = Mathf.Lerp(1f, NightLook.LampsOutdoors, look);
        foreach (var state in lightStates)
            if (state.light != null) state.light.intensity = state.intensity * lamps * (state.inside ? InteriorLampScale : outdoorLamps);
        // The windows and lamps glow up with the evening, and a fifth brighter through the last hour (goldenHour, the header).
        foreach (var copy in glowCopies.Values)
            copy.SetColor(Emission, eveningGlow * Mathf.Lerp(.035f, 1f, evening) * (1f + .2f * sample.goldenHour));
    }

    // The stars and the moon (NightSky): made the first time the moon is up, and never by day.
    void ShowNightSky(float strength)
    {
        if (strength <= 0f && nightSkyView == null) return;
        if (nightSkyView == null) nightSkyView = NightSky.Create(transform);
        // The moonlight shines along the light's forward; the moon is the other way.
        nightSkyView.Show(strength, Quaternion.Euler(moonAltitude, moonAzimuth, 0f) * Vector3.back);
    }

    /// <summary>The night sky's state, for the night's reports.</summary>
    public string DescribeNightSky() => nightSkyView != null ? nightSkyView.Describe()
        : nightSky ? "Night sky: not made yet (it comes with the moon, on a night walk)."
        : "Night sky: switched off (Night Sky on CafeDaylight).";

    void Capture()
    {
        if (captured) return;
        captured = true;
        previousSky = RenderSettings.skybox;
        previousSun = RenderSettings.sun;
        previousAmbientMode = RenderSettings.ambientMode;
        previousAmbientSky = RenderSettings.ambientSkyColor;
        previousAmbientEquator = RenderSettings.ambientEquatorColor;
        previousAmbientGround = RenderSettings.ambientGroundColor;
        previousReflectionIntensity = RenderSettings.reflectionIntensity;
        previousFog = RenderSettings.fog;
        previousFogMode = RenderSettings.fogMode;
        previousFogStart = RenderSettings.fogStartDistance;
        previousFogEnd = RenderSettings.fogEndDistance;
        previousFogColor = RenderSettings.fogColor;
        if (sun != null)
        {
            previousSunRotation = sun.transform.rotation;
            previousSunColor = sun.color;
            previousSunIntensity = sun.intensity;
            RenderSettings.sun = sun;
        }
        Material sourceSky = sky != null ? sky : previousSky;
        if (sourceSky != null)
        {
            skyCopy = new Material(sourceSky) { name = sourceSky.name + " (day cycle)", hideFlags = HideFlags.DontSave };
            RenderSettings.skybox = skyCopy;
        }
        foreach (var light in warmLights)
            if (light != null && light != sun)
            {
                Vector3 p = light.transform.position;
                lightStates.Add(new LightState { light = light, intensity = light.intensity, inside = CafeInside.Contains(new Vector2(p.x, p.z)) });
            }
        foreach (var material in emissiveMaterials)
        {
            if (material == null || glowCopies.ContainsKey(material) || !material.HasProperty(Emission)) continue;
            var copy = new Material(material) { name = material.name + " (evening glow)", hideFlags = HideFlags.DontSave };
            copy.EnableKeyword("_EMISSION");
            glowCopies.Add(material, copy);
        }
        foreach (var renderer in emissiveRenderers)
        {
            if (renderer == null) continue;
            var originals = renderer.sharedMaterials;
            var replacements = (Material[])originals.Clone();
            bool changed = false;
            for (int i = 0; i < replacements.Length; i++)
                if (replacements[i] != null && glowCopies.TryGetValue(replacements[i], out var replacement))
                { replacements[i] = replacement; changed = true; }
            if (!changed) continue;
            rendererStates.Add(new RendererState { renderer = renderer, materials = originals });
            renderer.sharedMaterials = replacements;
        }
    }

    void OnDisable()
    {
        if (!captured) return;
        RenderSettings.skybox = previousSky;
        RenderSettings.sun = previousSun;
        RenderSettings.ambientMode = previousAmbientMode;
        RenderSettings.ambientSkyColor = previousAmbientSky;
        RenderSettings.ambientEquatorColor = previousAmbientEquator;
        RenderSettings.ambientGroundColor = previousAmbientGround;
        RenderSettings.reflectionIntensity = previousReflectionIntensity;
        RenderSettings.fog = previousFog;
        RenderSettings.fogMode = previousFogMode;
        RenderSettings.fogStartDistance = previousFogStart;
        RenderSettings.fogEndDistance = previousFogEnd;
        RenderSettings.fogColor = previousFogColor;
        if (sun != null)
        {
            sun.transform.rotation = previousSunRotation;
            sun.color = previousSunColor;
            sun.intensity = previousSunIntensity;
        }
        foreach (var state in lightStates)
            if (state.light != null) state.light.intensity = state.intensity;
        foreach (var state in rendererStates)
            if (state.renderer != null) state.renderer.sharedMaterials = state.materials;
        foreach (var copy in glowCopies.Values) Destroy(copy);
        if (skyCopy != null) Destroy(skyCopy);
        if (nightSkyView != null) Destroy(nightSkyView.gameObject);
        nightSkyView = null;
        glowCopies.Clear(); rendererStates.Clear(); lightStates.Clear();
        skyCopy = null;
        captured = false;
        lastAppliedHour = float.NaN;
        nextUpdate = 0f;
    }

    static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
    static void SetColor(Material material, int property, Color value)
    { if (material.HasProperty(property)) material.SetColor(property, value); }
    static void SetFloat(Material material, int property, float value)
    { if (material.HasProperty(property)) material.SetFloat(property, value); }
}
