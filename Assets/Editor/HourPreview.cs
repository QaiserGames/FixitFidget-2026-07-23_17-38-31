#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// AN HOUR OF THE GAME'S DAY, IN EDIT MODE, FOR A PHOTOGRAPH (14 Nov 2026)
//
// The game's light is CafeDaylight's, and it runs only in play ("Edit-mode tools should use EvaluateAtHour rather than
// leaving unsaved clone references"). An edit-mode photograph was therefore always taken in the scene's authored light:
// one sun, and every lamp at its evening brightness. That is no way to judge a shop at dawn or a lit window at dusk.
//
//   using (new HourPreview(18.6f, 1f)) { ...photograph... }
//
// puts the scene in CafeDaylight's own light for that hour (its sample, applied the way ApplyAtHour applies it: the sun's
// place, colour and strength, the three ambient colours, the haze, a private copy of the sky, the warm lights scaled to
// the hour, the window and lamp glow on private copies of their materials), and puts every one of those back when it is
// disposed, an exception or not. interiorLamps scales the café's own lamps, as SetNight's does (0: a shut shop's).
// Nothing is saved and no asset is touched; the copies are destroyed.
// ---------------------------------------------------------------------------
internal sealed class HourPreview : IDisposable
{
    static readonly int Emission = Shader.PropertyToID("_EmissionColor");
    static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
    static readonly int Exposure = Shader.PropertyToID("_Exposure");
    static readonly int GroundColor = Shader.PropertyToID("_GroundColor");
    static readonly int AtmosphereThickness = Shader.PropertyToID("_AtmosphereThickness");

    /// <summary>What was applied, for a report ("" when there was nothing to apply to).</summary>
    public readonly string Said = "";

    readonly bool applied;
    readonly Light sun;
    readonly Quaternion sunRotation;
    readonly Color sunColor;
    readonly float sunIntensity;
    readonly Material previousSky;
    readonly Light previousSun;
    readonly AmbientMode ambientMode;
    readonly Color ambientSky, ambientEquator, ambientGround, fogColor;
    readonly float reflectionIntensity, fogStart, fogEnd;
    readonly bool fog;
    readonly FogMode fogMode;
    readonly List<(Light light, float intensity)> lights = new List<(Light, float)>();
    readonly List<(Renderer renderer, Material[] materials)> renderers = new List<(Renderer, Material[])>();
    readonly List<Material> copies = new List<Material>();

    public HourPreview(float hour, float interiorLamps)
    {
        CafeDaylight daylight = CafeSecondPassSteps.InScene<CafeDaylight>().FirstOrDefault();
        if (daylight == null) { Said = "no CafeDaylight in this scene: the scene's own light"; return; }
        CafeDaylight.LightingSample sample = CafeDaylight.EvaluateAtHour(hour);

        // ---- what is about to change, as it is now
        sun = daylight.sun;
        if (sun != null)
        {
            sunRotation = sun.transform.rotation;
            sunColor = sun.color;
            sunIntensity = sun.intensity;
        }
        previousSky = RenderSettings.skybox;
        previousSun = RenderSettings.sun;
        ambientMode = RenderSettings.ambientMode;
        ambientSky = RenderSettings.ambientSkyColor;
        ambientEquator = RenderSettings.ambientEquatorColor;
        ambientGround = RenderSettings.ambientGroundColor;
        reflectionIntensity = RenderSettings.reflectionIntensity;
        fog = RenderSettings.fog;
        fogMode = RenderSettings.fogMode;
        fogStart = RenderSettings.fogStartDistance;
        fogEnd = RenderSettings.fogEndDistance;
        fogColor = RenderSettings.fogColor;
        applied = true;

        // ---- CafeDaylight.ApplyAtHour, by hand
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(sample.altitude,
                Mathf.LerpAngle(daylight.morningSunAzimuth, daylight.eveningSunAzimuth, Mathf.InverseLerp(9f, 20f, sample.hour)), 0f);
            sun.color = sample.sunColor;
            sun.intensity = daylight.daylightIntensity * sample.sunStrength;
            RenderSettings.sun = sun;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = sample.ambientSky;
        RenderSettings.ambientEquatorColor = sample.ambientEquator;
        RenderSettings.ambientGroundColor = sample.ambientGround;
        RenderSettings.reflectionIntensity = Mathf.Lerp(reflectionIntensity, .2f, sample.night);
        if (daylight.useDistanceHaze)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = daylight.hazeStart;
            RenderSettings.fogEndDistance = Mathf.Max(daylight.hazeStart + 1f, daylight.hazeEnd);
            RenderSettings.fogColor = sample.hazeColor;
        }
        Material sourceSky = daylight.sky != null ? daylight.sky : previousSky;
        if (sourceSky != null)
        {
            var skyCopy = new Material(sourceSky) { name = sourceSky.name + " (hour preview)", hideFlags = HideFlags.HideAndDontSave };
            copies.Add(skyCopy);
            if (skyCopy.HasProperty(SkyTint)) skyCopy.SetColor(SkyTint, sample.skyTint);
            if (skyCopy.HasProperty(GroundColor)) skyCopy.SetColor(GroundColor, sample.ambientGround);
            if (skyCopy.HasProperty(Exposure)) skyCopy.SetFloat(Exposure, sample.skyExposure);
            if (skyCopy.HasProperty(AtmosphereThickness)) skyCopy.SetFloat(AtmosphereThickness, Mathf.Lerp(1f, 1.2f, sample.dusk));
            RenderSettings.skybox = skyCopy;
        }
        float evening = Mathf.Max(sample.night, Smooth(17f, 19.3f, sample.hour));
        float lamps = Mathf.Lerp(daylight.daytimeLampStrength, 1f, evening);
        foreach (Light light in daylight.warmLights)
        {
            if (light == null || light == sun) continue;
            Vector3 p = light.transform.position;
            bool inside = CafeDaylight.CafeInside.Contains(new Vector2(p.x, p.z));
            lights.Add((light, light.intensity));
            light.intensity = light.intensity * lamps * (inside ? Mathf.Max(0f, interiorLamps) : 1f);
        }
        var glow = new Dictionary<Material, Material>();
        Color emission = daylight.eveningGlow * Mathf.Lerp(.035f, 1f, evening) * (1f + .2f * sample.goldenHour);
        foreach (Material material in daylight.emissiveMaterials)
        {
            if (material == null || glow.ContainsKey(material) || !material.HasProperty(Emission)) continue;
            var copy = new Material(material) { name = material.name + " (hour preview)", hideFlags = HideFlags.HideAndDontSave };
            copy.EnableKeyword("_EMISSION");
            copy.SetColor(Emission, emission);
            glow.Add(material, copy);
            copies.Add(copy);
        }
        foreach (Renderer renderer in daylight.emissiveRenderers)
        {
            if (renderer == null) continue;
            Material[] originals = renderer.sharedMaterials;
            var replacements = (Material[])originals.Clone();
            bool changed = false;
            for (int i = 0; i < replacements.Length; i++)
                if (replacements[i] != null && glow.TryGetValue(replacements[i], out Material replacement))
                {
                    replacements[i] = replacement;
                    changed = true;
                }
            if (!changed) continue;
            renderers.Add((renderer, originals));
            renderer.sharedMaterials = replacements;
        }
        Said = $"{hour:0.0} h (sun {sample.altitude:0} deg up at strength {sample.sunStrength:0.00}, dusk {sample.dusk:0.00}, night {sample.night:0.00}; " +
               $"lamps at {lamps:0.00}, the café's own times {Mathf.Max(0f, interiorLamps):0.0}; {lights.Count} lights, {renderers.Count} glowing renderers)";
    }

    public void Dispose()
    {
        if (!applied) return;
        foreach ((Renderer renderer, Material[] materials) in renderers) if (renderer != null) renderer.sharedMaterials = materials;
        foreach ((Light light, float intensity) in lights) if (light != null) light.intensity = intensity;
        if (sun != null)
        {
            sun.transform.rotation = sunRotation;
            sun.color = sunColor;
            sun.intensity = sunIntensity;
        }
        RenderSettings.skybox = previousSky;
        RenderSettings.sun = previousSun;
        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientSkyColor = ambientSky;
        RenderSettings.ambientEquatorColor = ambientEquator;
        RenderSettings.ambientGroundColor = ambientGround;
        RenderSettings.reflectionIntensity = reflectionIntensity;
        RenderSettings.fog = fog;
        RenderSettings.fogMode = fogMode;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
        RenderSettings.fogColor = fogColor;
        foreach (Material copy in copies) if (copy != null) Object.DestroyImmediate(copy);
        copies.Clear();
        renderers.Clear();
        lights.Clear();
    }

    static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
}
#endif
