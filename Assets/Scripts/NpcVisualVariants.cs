using System;
using UnityEngine;

/// <summary>
/// Temporary walk-in appearances. Only renderers change: the original skeleton,
/// Animator, interaction targets, navigation and patience UI stay on the actor.
/// Authored regulars keep their existing appearance until their own art is ready.
///
/// An outfit that looks like a look kept for someone (playtest 1 Nov 2026: the "Suit", a dark jacket, a red tie and
/// sunglasses, is the man at the bins' look in all but its colour; CustomerProfile.IsKeptOutfit) is never worn while that look
/// is kept: asked for it, the next outfit along is worn instead (SkipKept), whoever asks (this Start's own pick, the dealing in
/// PolygonNpcVisual, a fixed outfit).
/// </summary>
[DisallowMultipleComponent]
public sealed class NpcVisualVariants : MonoBehaviour
{
    [Serializable]
    public sealed class Appearance
    {
        public string label;
        public SkinnedMeshRenderer[] renderers = Array.Empty<SkinnedMeshRenderer>();
    }

    [SerializeField] private SkinnedMeshRenderer[] originalRenderers = Array.Empty<SkinnedMeshRenderer>();
    [SerializeField] private Appearance[] appearances = Array.Empty<Appearance>();
    [SerializeField] private int fixedAppearance = -1;
    private static uint anonymousSequence;

    public int AppearanceCount => appearances.Length;
    public int ActiveAppearance { get; private set; } = -1;
    public string ActiveAppearanceName => ActiveAppearance >= 0
        ? appearances[ActiveAppearance].label : "Original";
    /// <summary>Outfit <paramref name="index"/>'s label, or "" (PolygonNpcVisual deals these least-worn first, 14 Oct 2026).</summary>
    public string LabelOf(int index) => index >= 0 && index < appearances.Length && appearances[index] != null ? appearances[index].label ?? "" : "";
    /// <summary>Outfit <paramref name="index"/> looks like a look kept for someone (the man at the bins'), so nobody here wears it.</summary>
    public bool IsKept(int index) => CustomerProfile.IsKeptOutfit(LabelOf(index));

    // A kept outfit asked for: the next one along that isn't (as PolygonNpcVisual's SkipStandIns does for city looks).
    private int SkipKept(int index)
    {
        int count = appearances.Length;
        if (index < 0 || index >= count) return index;
        for (int step = 0; step < count; step++)
        {
            int i = (index + step) % count;
            if (!IsKept(i)) return i;
        }
        return index;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSequence() => anonymousSequence = 0;

    private void Start()
    {
        if (fixedAppearance >= 0)
        {
            ApplyAppearance(fixedAppearance);
            return;
        }

        // Spawners assign identity immediately after Instantiate, before Start.
        CustomerIdentity identity = GetComponent<CustomerIdentity>();
        if (identity != null && identity.IsRegular)
        {
            ApplyAppearance(-1);
            return;
        }

        string identityName = identity != null ? identity.DisplayName : null;
        uint choice = string.IsNullOrEmpty(identityName) || identityName == "Customer"
            ? anonymousSequence++ : StableHash(identityName);
        ApplyAppearance(appearances.Length == 0 ? -1 : (int)(choice % (uint)appearances.Length));
    }

    public void Configure(SkinnedMeshRenderer[] originals, Appearance[] choices, int fixedIndex = -1)
    {
        originalRenderers = originals ?? Array.Empty<SkinnedMeshRenderer>();
        appearances = choices ?? Array.Empty<Appearance>();
        fixedAppearance = fixedIndex;
        ApplyAppearance(fixedIndex);
    }

    public bool ApplyAppearance(int index)
    {
        index = SkipKept(index);   // playtest 1 Nov 2026: never the man at the bins' look-alike (see the class notes)
        bool valid = index >= 0 && index < appearances.Length
            && appearances[index] != null && appearances[index].renderers != null
            && appearances[index].renderers.Length > 0;
        if (valid)
            foreach (SkinnedMeshRenderer renderer in appearances[index].renderers)
                if (renderer == null || renderer.sharedMesh == null || renderer.rootBone == null)
                    valid = false;

        ActiveAppearance = valid ? index : -1;
        foreach (SkinnedMeshRenderer renderer in originalRenderers)
            if (renderer != null) renderer.enabled = !valid;
        for (int i = 0; i < appearances.Length; i++)
            if (appearances[i] != null && appearances[i].renderers != null)
                foreach (SkinnedMeshRenderer renderer in appearances[i].renderers)
                    if (renderer != null) renderer.enabled = valid && i == index;
        return valid;
    }

    private static uint StableHash(string text)
    {
        unchecked
        {
            uint hash = 2166136261;
            foreach (char c in text) hash = (hash ^ c) * 16777619;
            return hash;
        }
    }
}
