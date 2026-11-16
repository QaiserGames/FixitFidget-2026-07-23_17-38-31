using System;
using UnityEngine;

// ---------------------------------------------------------------------------
// A LAMP IN GRACE'S NEW HOUSE (16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md §2)
//
// One of the thirteen in the plan (GraceHomePlan.Lamps: her standard lamp, the TV, the hall light, the landing light, her bedside
// lamp...), named as the plan names it, in its room on its storey: its light, and the parts that glow while it's on (a bulb, a
// shade's inside: the fitting's "Glow" child, emissive through a property block so its material stays shared). GraceHouse
// switches them (SetLamp) for her routine (GraceAtHome), and says which rooms are lit (her eyes: 7 m in a lit room, 3 m in a dark
// one). Off by day. Built by Fixit Fidget > Night > Grace's new house (GraceHomeBuild).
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

    public bool On => on;

    void Awake() => Set(false);

    /// <summary>Switches it on or off: its light and its glow.</summary>
    public void Set(bool to)
    {
        on = to;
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
