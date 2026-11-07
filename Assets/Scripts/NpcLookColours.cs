using System;
using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE CAFÉ PEOPLE'S COLOURS (Round 5, 7 Nov 2026)
//
// His N140 of 1 Nov (33:34, F1984): "Everyone just wears red. It's like everyone's just wearing red. It's like a redded-up place."
// The 13 Oct veteran playtester saw the same ("8 of 10 in the same red shirt"), and the 23 Oct art review ("about half the guests
// wear the same red jacket"). 14 Oct's fix dealt the looks evenly (PolygonNpcVisual: the look fewest people wear), but the looks'
// own colours come from the Synty atlas they share, where a dozen bodies wear the same red; spreading the bodies couldn't spread
// the colours (E2 C3). The lab's bar for Round 5: no more than 3 of 10 people in one colour.
//
// So the colours are measured, not guessed: Fixit Fidget › NPC › Looks 1 renders every walk-in look in every palette its body can
// take (and the CC0 outfits) front on in a plain studio, reads the colour of the torso from the pixels, and writes this table
// (Assets/Data/Resources/NpcLookColours.asset). PolygonNpcVisual then deals a newcomer the look and palette whose colour the
// fewest people in the café wear right now, and only then the least-worn body. Without the table (the step not run, or a fresh
// clone without the purchased art) the dealing is exactly as before. The families are plain words a player would use.
// ---------------------------------------------------------------------------
public sealed class NpcLookColours : ScriptableObject
{
    public const string ResourceName = "NpcLookColours";

    /// <summary>One look in one palette: its torso's colour family and mean colour, as measured.</summary>
    [Serializable]
    public sealed class Entry
    {
        [Tooltip("The look's name (a city look's prefab name), or \"CC0/\" and the outfit's label for the actor's own body.")]
        public string look = "";
        [Tooltip("The palette alternate's material name, or empty for the look's own colouring.")]
        public string palette = "";
        [Tooltip("The torso's colour family (Family): red, orange, brown, yellow, green, teal, blue, purple, pink, grey, black, white.")]
        public string family = "";
        [Tooltip("The torso's mean colour within that family, as rendered in the studio.")]
        public Color colour = Color.grey;
        [Tooltip("The share of the torso's pixels in that family (0-1).")]
        public float share;
    }

    public Entry[] entries = Array.Empty<Entry>();
    [Tooltip("When and how it was measured (Looks 1 writes it).")]
    public string measured = "";

    private static NpcLookColours loaded;
    private static bool tried;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        loaded = null;
        tried = false;
    }

    /// <summary>The measured table, or null before Looks 1 has run (the dealing is then as before).</summary>
    public static NpcLookColours Current
    {
        get
        {
            if (!tried)
            {
                tried = true;
                loaded = Resources.Load<NpcLookColours>(ResourceName);
            }
            return loaded != null && loaded.entries != null && loaded.entries.Length > 0 ? loaded : null;
        }
    }

    /// <summary>Forget the loaded table (the step rewrote it).</summary>
    public static void Reload() => tried = false;

    /// <summary>The colour family of <paramref name="look"/> in <paramref name="palette"/> ("" its own), or "" if not measured.</summary>
    public string FamilyOf(string look, string palette)
    {
        if (string.IsNullOrEmpty(look) || entries == null) return "";
        string p = palette ?? "";
        foreach (Entry e in entries)
            if (e != null && e.look == look && e.palette == p) return e.family ?? "";
        return "";
    }

    /// <summary>Every palette measured for <paramref name="look"/> ("" its own), in the table's order.</summary>
    public IEnumerable<Entry> PalettesOf(string look)
    {
        if (string.IsNullOrEmpty(look) || entries == null) yield break;
        foreach (Entry e in entries)
            if (e != null && e.look == look) yield return e;
    }

    // ---------- the families (the step, the dealing and the labs share them) ----------

    /// <summary>The families, in the order the reports list them.</summary>
    public static readonly string[] Families = { "red", "orange", "brown", "yellow", "green", "teal", "blue", "purple", "pink", "grey", "black", "white" };

    /// <summary>
    /// A colour's family, as a player would name it: black, white and grey by lightness when it has little colour; else by hue
    /// (red 345-15 degrees, orange 15-40 or brown when it's dark, yellow 40-70, green 70-160, teal 160-200, blue 200-255, purple
    /// 255-290, pink 290-345).
    /// </summary>
    public static string Family(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        if (v < .16f) return "black";
        if (s < .16f) return v > .82f ? "white" : "grey";
        if (s < .26f && v < .35f) return "grey";
        float deg = h * 360f;
        if (deg >= 345f || deg < 15f) return "red";
        if (deg < 40f) return v < .55f ? "brown" : "orange";
        if (deg < 70f) return v < .4f ? "brown" : "yellow";
        if (deg < 160f) return "green";
        if (deg < 200f) return "teal";
        if (deg < 255f) return "blue";
        if (deg < 290f) return "purple";
        return "pink";
    }

    /// <summary>
    /// Skin, as the measure leaves it out of a torso (a bare arm or a neck in the frame isn't the shirt): warm, light-to-mid, not
    /// strongly saturated. A tan or beige shirt can read as skin and be left out too; the shirt's other pixels still count.
    /// </summary>
    public static bool LooksLikeSkin(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        float deg = h * 360f;
        return deg >= 8f && deg <= 42f && s >= .18f && s <= .62f && v >= .35f;
    }
}
