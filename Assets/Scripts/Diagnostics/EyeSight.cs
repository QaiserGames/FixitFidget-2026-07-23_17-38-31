using System;
using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// WHAT AN EYE SEES OF A THING, IN PIXELS (7 Nov 2026, Round 3 fix 3.7)
//
// His note (6 Nov, M50, first person): "the cash register literally sits right in front of one of the intake tray. So if I get 3
// items, it's gonna be literally impossible for me to just put it up there." The tray step had measured the 8 mm between the
// till and slot 2's tray from above and from the customers' side, never from Ace's eye. This measures it the way he saw it: a
// camera at the eye draws the thing alone (every other renderer off) in a flat marker colour, then the whole scene with the thing
// still in that colour, and counts the marker's pixels both times. What the second count lacks is what the rest of the world
// hides: the till, a jar, anything with a mesh (a ray would miss the till: it has no collider). The thing's own unmarked parts are
// drawn black both times, so they hide what they hide in both (a tray's rims over its felt) and only other things count. Glass
// lets the marker through tinted, as it lets the eye through, and the tint still counts. Ace's own body can be left out.
//
// Used by Fixit Fidget › Playtest 4 › Tray (edit mode: Camera.Render, as its photos are taken) and the till lab (play mode, as
// the drink buttons lab renders its silhouettes). It changes nothing it doesn't put back in the same call: the renderers'
// forceRenderingOff (never saved with a scene) and the thing's materials. It never throws: a failure is 0 pixels and `why`.
// ---------------------------------------------------------------------------
public static class EyeSight
{
    /// <summary>One look: the marker's pixels with the thing alone and in the world, and what of it the world hides.</summary>
    public struct Result
    {
        public int alone, seen;
        public string why;
        /// <summary>The share of the thing the eye sees (0 when it isn't in view at all).</summary>
        public float Seen => alone > 0 ? Mathf.Clamp01(seen / (float)alone) : 0f;
        /// <summary>The share the rest of the world hides.</summary>
        public float Hidden => 1f - Seen;
        public override string ToString() => alone > 0 ? $"{100f * Hidden:0}% hidden ({seen} of {alone} px seen)" : $"not in view ({why ?? "no pixels"})";
    }

    /// <summary>The marker's colour (magenta, as the drink buttons lab's silhouettes use) and how near a pixel must be to count.</summary>
    static bool IsMarker(Color32 c) => c.r >= 190 && c.g <= 90 && c.b >= 190;

    /// <summary>
    /// What a camera at <paramref name="eye"/> sees of <paramref name="parts"/>: each submesh <paramref name="marked"/> says yes to
    /// (all of them when null) in the marker, the others black. <paramref name="leaveOut"/> (Ace) is never drawn in the world.
    /// </summary>
    public static Result Measure(Vector3 eye, IList<Renderer> parts, Func<Renderer, int, bool> marked = null, IList<Renderer> leaveOut = null, int size = 256)
    {
        var result = new Result();
        if (parts == null || parts.Count == 0) { result.why = "nothing to look at"; return result; }
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit == null) unlit = Shader.Find("Unlit/Color");
        if (unlit == null) { result.why = "no unlit shader"; return result; }

        bool any = false;
        Bounds box = default;
        foreach (Renderer p in parts)
        {
            if (p == null) continue;
            if (!any) { box = p.bounds; any = true; }
            else box.Encapsulate(p.bounds);
        }
        if (!any) { result.why = "nothing to look at"; return result; }

        Material marker = Flat(unlit, Color.magenta), dark = Flat(unlit, Color.black);
        var saved = new Material[parts.Count][];
        var switchedOff = new List<Renderer>();
        var go = new GameObject("Eye sight (temporary)") { hideFlags = HideFlags.HideAndDontSave };
        RenderTexture rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var read = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        RenderTexture before = RenderTexture.active;
        Camera cam = null;
        try
        {
            for (int i = 0; i < parts.Count; i++)
            {
                Renderer p = parts[i];
                if (p == null) continue;
                saved[i] = p.sharedMaterials;
                var looks = new Material[saved[i].Length];
                for (int k = 0; k < looks.Length; k++) looks[k] = marked == null || marked(p, k) ? marker : dark;
                p.sharedMaterials = looks;
            }
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            Vector3 to = box.center - eye;
            float distance = Mathf.Max(.05f, to.magnitude);
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to / distance));
            cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(box.extents.magnitude / distance) * Mathf.Rad2Deg * 1.1f, 1f, 120f);
            cam.nearClipPlane = .01f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.targetTexture = rt;

            var own = new HashSet<Renderer>();
            foreach (Renderer p in parts) if (p != null) own.Add(p);
            // 1. The thing alone.
            foreach (Renderer x in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (x != null && !own.Contains(x) && !x.forceRenderingOff) { x.forceRenderingOff = true; switchedOff.Add(x); }
            result.alone = Count(cam, rt, read, size);
            foreach (Renderer x in switchedOff) if (x != null) x.forceRenderingOff = false;
            switchedOff.Clear();
            // 2. The thing in the world, less what's left out.
            if (leaveOut != null)
                foreach (Renderer x in leaveOut)
                    if (x != null && !own.Contains(x) && !x.forceRenderingOff) { x.forceRenderingOff = true; switchedOff.Add(x); }
            result.seen = Count(cam, rt, read, size);
            if (result.alone == 0) result.why = "the thing has no pixels from there (behind the eye, or too small)";
        }
        catch (Exception e)
        {
            result.alone = result.seen = 0;
            result.why = e.Message;
        }
        finally
        {
            foreach (Renderer x in switchedOff) if (x != null) x.forceRenderingOff = false;
            for (int i = 0; i < parts.Count; i++) if (parts[i] != null && saved[i] != null) parts[i].sharedMaterials = saved[i];
            RenderTexture.active = before;
            if (cam != null) cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Gone(read);
            Gone(go);
            Gone(marker);
            Gone(dark);
        }
        return result;
    }

    static int Count(Camera cam, RenderTexture rt, Texture2D read, int size)
    {
        cam.Render();
        RenderTexture.active = rt;
        read.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        read.Apply(false);
        int n = 0;
        foreach (Color32 c in read.GetPixels32()) if (IsMarker(c)) n++;
        return n;
    }

    static Material Flat(Shader unlit, Color colour)
    {
        var m = new Material(unlit) { hideFlags = HideFlags.HideAndDontSave };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
        if (m.HasProperty("_Color")) m.SetColor("_Color", colour);
        return m;
    }

    static void Gone(UnityEngine.Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(o);
        else UnityEngine.Object.DestroyImmediate(o);
    }
}
