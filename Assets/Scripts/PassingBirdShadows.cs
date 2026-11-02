using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// THE PASSING BIRDS CAST NO SHADOWS (playtest 1 Nov 2026, N076; Round 0)
//
// His words (18:14): "I see birds' shadows when the cafe itself is closed. So birds or any shadow itself should not be coming
// from top, regardless that it's open. Because when we're in first person and the cafe is closed, I shouldn't be seeing
// shadows of birds flying and stuff like that." By "closed" he means the room has a roof.
//
// Why it happened: two street actors, "Passing bird 1" and "Passing bird 2" (an Eagle model at 0.095 scale, moved by
// StreetLife), loop round the café 8-11 m up (Editor/CafeStreetUpgrade.cs, V3Neighbors). Their renderers kept the model's own
// Cast Shadows (on). Nothing over the room casts a shadow (the beams, the skylight wells and the inside-only ceiling are all
// Cast Shadows Off, so the sun lights the room from above), and the low morning sun (about 37° at 9 AM, CafeDaylight) threw a
// bird-shaped shadow 12-13 m sideways, across the counter by the till (clip c1808, k0043-k0047).
//
// The fix, while playing, with no scene edit: as the scene starts, every renderer under an object named "Passing bird ..." (the
// street's own actors first, then a search of the scene by name; never their "... route" markers) stops casting shadows, and
// the log says which. A shadow from a bird 9 m up only ever showed where it shouldn't; nothing else about the birds changes.
// Every second it looks again: one found casting is put back off, with one warning naming it (something turned it back on,
// a bug; under the lab rule that warning fails the lab that sees it). It is made by itself after each scene load, and again
// after the start screen's reload (TitleScreen runs the AfterSceneLoad hooks again: this one finds its own first).
// The lab: Fixit Fidget › Playtest › World looks - play check (WorldLooksCheck).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class PassingBirdShadows : MonoBehaviour
{
    /// <summary>The street actors' names start with this ("Passing bird 1", "Passing bird 2").</summary>
    public const string BirdPrefix = "Passing bird";
    const float LookAgainEvery = 1f, FindAgainEvery = 10f;

    public static PassingBirdShadows Instance { get; private set; }

    readonly List<Renderer> birds = new List<Renderer>();
    readonly HashSet<Renderer> warned = new HashSet<Renderer>();
    float nextLook, nextFind;

    /// <summary>The birds' renderers kept from casting shadows (labs).</summary>
    public IReadOnlyList<Renderer> Birds => birds;
    /// <summary>How many it switched off as the scene started (labs).</summary>
    public int SwitchedOff { get; private set; }
    /// <summary>How often it found one casting again afterwards (something turned it back on; labs).</summary>
    public int TurnedBackOn { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AfterSceneLoad()
    {
        // One per scene: the start screen's reload runs this again once the new scene is in (the old one's went with it).
        if (Instance != null && Instance.gameObject.scene == SceneManager.GetActiveScene()) return;
        var go = new GameObject("Passing birds without shadows (while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        Instance = go.AddComponent<PassingBirdShadows>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        Find();
        var names = new List<string>();
        foreach (Renderer r in birds)
        {
            if (r == null || r.shadowCastingMode == ShadowCastingMode.Off) continue;
            r.shadowCastingMode = ShadowCastingMode.Off;
            SwitchedOff++;
            names.Add(PathOf(r.transform));
        }
        Debug.Log(birds.Count == 0
            ? "[Birds] No passing birds in this scene: no shadows to switch off."
            : $"[Birds] The passing birds cast no shadows now (they showed through the café's roof, his playtest of 1 Nov): " +
              $"{SwitchedOff} of {birds.Count} renderer(s) switched off" + (names.Count > 0 ? ": " + string.Join(", ", names) : "") + ".");
        nextLook = Time.unscaledTime + LookAgainEvery;
        nextFind = Time.unscaledTime + FindAgainEvery;
    }

    void Update()
    {
        if (Time.unscaledTime < nextLook) return;
        nextLook = Time.unscaledTime + LookAgainEvery;
        // A renderer added under a bird since (a model swapped in) is found too; the street's actors only, so it costs little.
        // A new one is switched off as at the start, with a line in the log (not a warning: nothing turned it back on).
        if (Time.unscaledTime >= nextFind)
        {
            nextFind = Time.unscaledTime + FindAgainEvery;
            int known = birds.Count;
            FindFromTheStreet(birds);
            for (int i = known; i < birds.Count; i++)
            {
                Renderer r = birds[i];
                if (r == null || r.shadowCastingMode == ShadowCastingMode.Off) continue;
                r.shadowCastingMode = ShadowCastingMode.Off;
                SwitchedOff++;
                Debug.Log($"[Birds] {PathOf(r.transform)}, found since the scene started, casts no shadow now either.");
            }
        }
        foreach (Renderer r in birds)
        {
            if (r == null || r.shadowCastingMode == ShadowCastingMode.Off) continue;
            r.shadowCastingMode = ShadowCastingMode.Off;
            TurnedBackOn++;
            if (warned.Add(r))
                Debug.LogWarning($"[Birds] {PathOf(r.transform)} was casting a shadow again: switched back off. Something turned it on " +
                                 "(a bird's shadow shows through the café's roof, playtest 1 Nov N076).");
        }
    }

    void Find()
    {
        birds.Clear();
        FindFromTheStreet(birds);
        if (birds.Count > 0) return;
        // No street life names them: by name, anywhere in the scene (once, as it starts).
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t != null && IsBird(t.name)) Add(t, birds);
    }

    static void FindFromTheStreet(List<Renderer> into)
    {
        foreach (StreetLife life in FindObjectsByType<StreetLife>(FindObjectsInactive.Include))
        {
            if (life == null || life.actors == null) continue;
            foreach (StreetLife.Actor a in life.actors)
                if (a != null && a.actor != null && IsBird(a.actor.name)) Add(a.actor, into);
        }
    }

    static void Add(Transform root, List<Renderer> into)
    {
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            if (r != null && !into.Contains(r)) into.Add(r);
    }

    /// <summary>A passing bird ("Passing bird 1"), never one of their route markers ("Passing bird 1 route").</summary>
    public static bool IsBird(string name) =>
        !string.IsNullOrEmpty(name) && name.StartsWith(BirdPrefix, StringComparison.Ordinal) && name.IndexOf("route", StringComparison.OrdinalIgnoreCase) < 0;

    static string PathOf(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null && p.parent != null; p = p.parent) path = p.name + "/" + path;
        return path;
    }
}
