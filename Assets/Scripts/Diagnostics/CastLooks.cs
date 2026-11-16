using System;
using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// WHAT A PERSON IS DRAWN IN, READ OFF THE SCREEN (16 Nov 2026; Round 1, the people lane)
//
// One key for "who wears what", read the same way by the café's NPC looks lab and the cart's lab: the city look whose body is
// drawn on the person (its instance under them) and the palette on that body's parts (an alternate's material on its renderers,
// else the look's own colouring). Not the dealing's own bookkeeping: what the renderers draw.
//
// (16 Nov 2026, second pass: a group is kept apart by the colour table's families, the dealing's measure; the pixels' reading is
// a note beside it, see AllApart.)
//
// And a person's colour family, read from pixels: their own renderers alone on a spare layer, one render from the front and a
// little above the chest against a backdrop no torso wears, the torso band read as the NPC looks lab reads it (the same band,
// skin left out, the family a player would name: NpcLookColours.Family). The NPC looks lab (an editor file) has its own copy of
// this reading, untouched; this one runs in a Play Mode lab too (the cart's). Nothing it changes outlives the call: the parts'
// layers are put back, the camera and its texture destroyed.
// ---------------------------------------------------------------------------
public static class CastLooks
{
    /// <summary>The body and palette drawn on <paramref name="who"/>: the city look's name and the palette alternate on its parts
    /// ("" its own colouring); for someone who kept the actor's own CC0 body, "CC0/" and its outfit's label; ("", "") with neither.</summary>
    public static (string body, string palette) Worn(GameObject who)
    {
        if (who == null) return ("", "");
        PolygonNpcVisual visual = who.GetComponent<PolygonNpcVisual>();
        if (visual == null || visual.VisualInstance == null)
        {
            NpcVisualVariants outfits = who.GetComponent<NpcVisualVariants>();
            return outfits != null && outfits.ActiveAppearance >= 0 ? ("CC0/" + outfits.ActiveAppearanceName, "") : ("", "");
        }
        string drawn = visual.VisualInstance.name;
        const string prefix = "City look - ";
        string body = drawn.StartsWith(prefix, StringComparison.Ordinal) ? drawn.Substring(prefix.Length) : visual.ActiveAppearanceName;
        var alternates = new HashSet<string>(StringComparer.Ordinal);
        if (visual.PaletteAlternates != null)
            foreach (Material m in visual.PaletteAlternates) if (m != null) alternates.Add(m.name);
        foreach (SkinnedMeshRenderer part in visual.VisualInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            foreach (Material m in part.sharedMaterials)
                if (m != null && alternates.Contains(m.name)) return (body, m.name);
        return (body, "");
    }

    /// <summary>The key as a report says it: "Character_Female_Jacket / PolygonCity_..." or "... / its own colouring".</summary>
    public static string Key((string body, string palette) worn) =>
        string.IsNullOrEmpty(worn.body) ? "no city look" : worn.body + " / " + (string.IsNullOrEmpty(worn.palette) ? "its own colouring" : worn.palette);

    /// <summary>The cast list's key for <paramref name="member"/>: their body and the palette chosen for them this Play session.</summary>
    public static (string body, string palette) CastKey(CastList.Member member) =>
        member != null ? (member.body, PolygonNpcVisual.CastPaletteOf(member)) : ("", "");

    /// <summary>Whether <paramref name="who"/>, named <paramref name="name"/>, wears that person's body and palette as the cast list
    /// has them (the same key the café's NPC looks lab reads), and the report's sentence.</summary>
    public static (bool ok, string line) WearsTheirOwn(GameObject who, string name)
    {
        CastList.Member member = CastList.ByName(name);
        if (member == null) return (false, $"{name} is on the cast list (it isn't)");
        (string body, string palette) worn = Worn(who), theirs = CastKey(member);
        string family = PolygonNpcVisual.CastFamilyOf(member);
        return (worn == theirs, $"{member.name} wears {member.name}'s body and palette: {Key(worn)} (the cast list's: {Key(theirs)}" +
                                (family.Length > 0 ? $", {family} by the colour table)" : ")"));
    }

    /// <summary>One of a group the cart's lab compares: their name, what they are drawn in, its colour family by the colour table
    /// (the dealing's measure), and their torso's family from the pixels (a note: it proves they are drawn).</summary>
    public struct Seen
    {
        public string name;
        public (string body, string palette) worn;
        public string table;
        public string family;
        public override string ToString() =>
            $"{name}: {Key(worn)}, {(string.IsNullOrEmpty(table) ? "not in the table" : table)} by the table (the pixels: {(string.IsNullOrEmpty(family) ? "unread" : family)})";
    }

    /// <summary>What <paramref name="who"/> is drawn in, its colour family by the colour table (NpcLookColours, as the dealing reads
    /// it: PolygonNpcVisual.FamilyNow), and their torso's colour family read from the pixels (the shot thrown away).</summary>
    public static Seen Look(GameObject who, string name)
    {
        Reading read = Torso(who, out Texture2D shot);
        Gone(shot);
        PolygonNpcVisual visual = who != null ? who.GetComponent<PolygonNpcVisual>() : null;
        string table = visual != null ? PolygonNpcVisual.FamilyNow(visual, NpcLookColours.Current) : "";
        return new Seen { name = name ?? "", worn = Worn(who), table = table ?? "", family = read.family ?? "" };
    }

    /// <summary>
    /// Whether everyone in <paramref name="group"/> differs from the others in body and in colour family by the colour table, each
    /// one's torso read from the pixels too (it proves they are drawn), and the report's sentence.
    /// 16 Nov 2026, second pass: by the table, not the pixels. The first run on his Mac read the same mustard coat orange in one
    /// light and brown in another, and an open red hoodie as the grey top under it: the pixels move with the light and the pose,
    /// and the dealing's own measure is the table. Each one's pixels stay in the sentence beside the table's word.
    /// </summary>
    public static (bool ok, string line) AllApart(IList<Seen> group, string who)
    {
        var bodies = new HashSet<string>(StringComparer.Ordinal);
        var families = new HashSet<string>(StringComparer.Ordinal);
        int read = 0, inTable = 0;
        foreach (Seen s in group)
        {
            if (!string.IsNullOrEmpty(s.worn.body)) bodies.Add(s.worn.body);
            if (!string.IsNullOrEmpty(s.table)) { families.Add(s.table); inTable++; }
            if (!string.IsNullOrEmpty(s.family)) read++;
        }
        bool ok = group.Count > 0 && bodies.Count == group.Count && families.Count == group.Count && inTable == group.Count && read == group.Count;
        var lines = new List<string>();
        foreach (Seen s in group) lines.Add(s.ToString());
        return (ok, $"{who} differ in body ({bodies.Count} bodies for {group.Count}) and in colour family by the colour table " +
                    $"({families.Count} families for {group.Count}; {inTable} of {group.Count} in the table; {read} of {group.Count} read from the pixels): " +
                    string.Join("; ", lines));
    }

    /// <summary>A torso read from pixels: the family most of its non-skin pixels fall in, their mean colour, their share, how many.</summary>
    public struct Reading
    {
        public string family;
        public Color colour;
        public float share;
        public int pixels;
        public override string ToString() => pixels == 0 ? "(no pixels)" : $"{family} ({share * 100f:0}% of {pixels} px, #{ColorUtility.ToHtmlStringRGB(colour)})";
    }

    // The backdrop: a colour no torso wears, left out of every reading (the NPC looks lab's).
    static readonly Color Backdrop = new Color(1f, 0f, 1f);

    /// <summary>
    /// <paramref name="who"/>'s torso colour, read from a render of them alone (the shot is the caller's to destroy; null when
    /// nothing could be rendered). Front on, from their own forward, a little above the chest.
    /// </summary>
    public static Reading Torso(GameObject who, out Texture2D shot)
    {
        shot = null;
        if (who == null) return new Reading { family = "" };
        Transform cityLook = null;
        PolygonNpcVisual visual = who.GetComponent<PolygonNpcVisual>();
        if (visual != null && visual.VisualInstance != null) cityLook = visual.VisualInstance.transform;
        Transform hips = cityLook != null ? Bone(cityLook, "Hips", null) : null;
        Transform neck = cityLook != null ? Bone(cityLook, "Neck", null) : null;
        if (hips == null) hips = Bone(who.transform, "Hips", cityLook);
        if (neck == null) neck = Bone(who.transform, "Neck", cityLook);
        if (hips == null || neck == null) return new Reading { family = "" };
        var parts = new List<Renderer>();
        foreach (Renderer r in who.GetComponentsInChildren<Renderer>(false))
            if (r != null && r.enabled && r.gameObject.activeInHierarchy && (r is SkinnedMeshRenderer || r is MeshRenderer)
                && r.GetComponentInParent<Canvas>() == null && !r.name.StartsWith("Cup", StringComparison.Ordinal))
                parts.Add(r);
        var layers = new int[parts.Count];
        for (int i = 0; i < parts.Count; i++) layers[i] = parts[i].gameObject.layer;
        int layer = SpareLayer();
        var go = new GameObject("Cast looks camera (temporary)") { hideFlags = HideFlags.HideAndDontSave };
        var camera = go.AddComponent<Camera>();
        camera.enabled = false;
        const int size = 256;
        var rt = new RenderTexture(size, size, 24);
        RenderTexture previous = RenderTexture.active;
        try
        {
            for (int i = 0; i < parts.Count; i++) parts[i].gameObject.layer = layer;
            Vector3 chest = Vector3.Lerp(hips.position, neck.position, .55f);
            Vector3 forward = who.transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            float span = Vector3.Distance(hips.position, neck.position);
            Vector3 eye = chest + forward * (span * 4.2f) + Vector3.up * (span * 1.6f);
            camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(chest - eye));
            camera.fieldOfView = 26f;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 20f;
            camera.cullingMask = 1 << layer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Backdrop;
            camera.allowMSAA = false;
            camera.allowHDR = false;
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            shot = new Texture2D(size, size, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            shot.Apply();
            return ReadPixels(shot, TorsoRect(camera, hips.position, neck.position, size, size));
        }
        finally
        {
            for (int i = 0; i < parts.Count; i++) if (parts[i] != null) parts[i].gameObject.layer = layers[i];
            RenderTexture.active = previous;
            camera.targetTexture = null;
            Gone(go);
            Gone(rt);
        }
    }

    // The torso band in the camera's pixels: from 35% to 78% of the way from the hips to the neck, a fifth of that length either
    // side of the spine (the NPC looks lab's band).
    static RectInt TorsoRect(Camera camera, Vector3 hips, Vector3 neck, int width, int height)
    {
        Vector3 axis = neck - hips;
        Vector3 low = hips + axis * .35f, high = hips + axis * .78f;
        Vector3 side = camera.transform.right * (axis.magnitude * .2f);
        var points = new[] { low - side, low + side, high - side, high + side };
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        foreach (Vector3 p in points)
        {
            Vector3 v = camera.WorldToViewportPoint(p);
            xMin = Mathf.Min(xMin, v.x); xMax = Mathf.Max(xMax, v.x);
            yMin = Mathf.Min(yMin, v.y); yMax = Mathf.Max(yMax, v.y);
        }
        return new RectInt(Mathf.FloorToInt(xMin * width), Mathf.FloorToInt(yMin * height),
                           Mathf.Max(1, Mathf.CeilToInt((xMax - xMin) * width)), Mathf.Max(1, Mathf.CeilToInt((yMax - yMin) * height)));
    }

    // The family most non-skin pixels in the band fall in (all of them when the top is mostly skin-coloured: a beige or tan top).
    static Reading ReadPixels(Texture2D shot, RectInt rect)
    {
        rect.xMin = Mathf.Clamp(rect.xMin, 0, shot.width - 1);
        rect.yMin = Mathf.Clamp(rect.yMin, 0, shot.height - 1);
        rect.xMax = Mathf.Clamp(rect.xMax, rect.xMin + 1, shot.width);
        rect.yMax = Mathf.Clamp(rect.yMax, rect.yMin + 1, shot.height);
        Color[] pixels = shot.GetPixels(rect.xMin, rect.yMin, rect.width, rect.height);
        var all = new Dictionary<string, (int n, Color sum)>(StringComparer.Ordinal);
        var cloth = new Dictionary<string, (int n, Color sum)>(StringComparer.Ordinal);
        int body = 0, skin = 0;
        foreach (Color c in pixels)
        {
            if (Mathf.Abs(c.r - Backdrop.r) + Mathf.Abs(c.g - Backdrop.g) + Mathf.Abs(c.b - Backdrop.b) < .45f) continue;
            body++;
            string family = NpcLookColours.Family(c);
            Add(all, family, c);
            if (NpcLookColours.LooksLikeSkin(c)) { skin++; continue; }
            Add(cloth, family, c);
        }
        Dictionary<string, (int n, Color sum)> use = body - skin >= .3f * body ? cloth : all;
        int total = 0;
        string top = "";
        (int n, Color sum) best = (0, Color.clear);
        foreach (var kv in use)
        {
            total += kv.Value.n;
            if (kv.Value.n > best.n) { best = kv.Value; top = kv.Key; }
        }
        if (total == 0 || best.n == 0) return new Reading { family = "", colour = Color.clear, share = 0f, pixels = 0 };
        return new Reading { family = top, colour = best.sum / best.n, share = best.n / (float)total, pixels = total };
    }

    static void Add(Dictionary<string, (int n, Color sum)> d, string key, Color c)
    {
        d.TryGetValue(key, out var v);
        d[key] = (v.n + 1, v.sum + c);
    }

    // A layer nothing in the scene uses (the highest unnamed one), as the NPC looks lab picks it.
    static int SpareLayer()
    {
        for (int i = 31; i >= 8; i--)
            if (string.IsNullOrEmpty(LayerMask.LayerToName(i))) return i;
        return 31;
    }

    // A bone by name under root, skipping anything under skip (the city look, when the rig's own bone is wanted).
    static Transform Bone(Transform root, string name, Transform skip)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name && (skip == null || !t.IsChildOf(skip))) return t;
        return null;
    }

    static void Gone(UnityEngine.Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(o);
        else UnityEngine.Object.DestroyImmediate(o);
    }
}
