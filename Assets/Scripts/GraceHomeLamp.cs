using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// ---------------------------------------------------------------------------
// A LAMP IN GRACE'S NEW HOUSE (16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md §2)
//
// One of the thirteen in the plan (GraceHomePlan.Lamps: her standard lamp, the TV, the hall light, the landing light, her bedside
// lamp...), named as the plan names it, in its room on its storey: its light, and the parts that glow while it's on (a bulb, a
// shade's inside: the fitting's "Glow" child, emissive through a property block so its material stays shared). GraceHouse
// switches them (SetLamp) for her routine (GraceAtHome), and says which rooms are lit (her eyes: 7 m in a lit room, 3 m in a dark
// one). Off by day. Built by Fixit Fidget > Night > Grace's new house (GraceHomeBuild).
//
// A lamp lights its own room (16 Nov 2026): a light with no shadow shines through walls and floors, so each lamp lights only
// its room's light layer (GraceHouse.LightLayerOf), and the room beside it stays as dark in the picture as it is for her eyes.
// A lamp that casts a shadow lights every room's layer, since its walls stop it: light falls through her doorways as it should.
// Where the quality level draws no such shadows (Low), it keeps to its own room like the rest.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class GraceHomeLamp : MonoBehaviour
{
    [Tooltip("The lamp's name in the plan (GraceHomePlan.Lamps).")]
    public string lampName = "";
    [Tooltip("0 the ground floor, 1 upstairs.")]
    public int storey;
    [Tooltip("Its room in the plan's words (GraceHomePlan.Rooms): a room is lit while one of its lamps is on.")]
    public string room = "";
    [Tooltip("Its light (point or spot).")]
    public Light source;
    [Tooltip("The parts that glow while it's on (the fitting's Glow child; the TV's screen is GraceAtHome's).")]
    public Renderer[] glow = Array.Empty<Renderer>();
    public Color glowColour = new Color(1f, .74f, .45f);
    [Range(0f, 12f)] public float glowStrength = 3f;

    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    MaterialPropertyBlock block;
    bool on;

    /// <summary>Whether it's on: its light, if it has one (whoever switched it: her routine switches some of her lamps by their
    /// lights), so a room is never called lit or dark against what is seen.</summary>
    public bool On => source != null ? source.enabled : on;

    void Awake() => Set(false);

    // A lamp switched by its light alone (not through Set) takes its glow with it.
    void LateUpdate()
    {
        if (source != null && source.enabled != on) Set(source.enabled);
        else if (on && (Time.frameCount & 63) == 0) LightItsRoom();   // the quality level can change while it is on (Settings)
    }

    /// <summary>The light layers it lights now: its room's; every room's if it casts a shadow that is drawn; 0 if its room has none
    /// (a lamp of her old house: left as it was).</summary>
    public uint Layers
    {
        get
        {
            int layer = GraceHouse.LightLayerOf(room);
            if (layer <= 0) return 0u;
            return CastsItsShadow ? GraceHouse.AllRoomLayers : 1u << layer;
        }
    }

    /// <summary>Whether its light casts a shadow that this quality level draws.</summary>
    public bool CastsItsShadow
    {
        get
        {
            if (source == null || source.shadows == LightShadows.None || QualitySettings.shadows == UnityEngine.ShadowQuality.Disable) return false;
            UniversalRenderPipelineAsset pipeline = UniversalRenderPipeline.asset;
            return pipeline == null || pipeline.supportsAdditionalLightShadows;
        }
    }

    /// <summary>Sets its light to its room's layers (as it is switched on, and when the house is built).</summary>
    public void LightItsRoom()
    {
        if (source == null) return;
        uint layers = Layers;
        if (layers == 0u) return;
        UniversalAdditionalLightData data = source.GetUniversalAdditionalLightData();
        if (data != null && (uint)data.renderingLayers != layers) data.renderingLayers = layers;
    }

    /// <summary>Switches it on or off: its light and its glow.</summary>
    public void Set(bool to)
    {
        on = to;
        if (to) LightItsRoom();
        if (source != null) source.enabled = to;
        block ??= new MaterialPropertyBlock();
        foreach (Renderer r in glow)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor(EmissionColor, to ? glowColour * glowStrength : Color.black);
            r.SetPropertyBlock(block);
        }
    }
}
