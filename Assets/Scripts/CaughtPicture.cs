using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// ---------------------------------------------------------------------------
// THE "CAUGHT." CARD'S PICTURE (16 Nov 2026, FX6: the scare in the picture; claude/fx6-scare-plan-2026-11-16.md, call D)
//
// The card was words (the scare lab's 24d, his Mac, 16 Nov): "Caught." over "Grace saw Ace in her hall. Whatever Ace took tonight
// goes back." and "She'll remember it in the morning.", 22 words, for players his girlfriend's playtest (19 Oct, dyslexic: "I
// couldn't read it fast enough") showed read slowly. His law: more icons, fewer words. Now the card shows what she saw: a camera
// at her eye looks at Ace's middle and renders once, the moment she catches him (on her stairs, in her hall, at her window, at her
// door), its lens wide enough for all of him at that distance, and nothing nearer her eye than ClearOfHerEye in it (her own head,
// her window's frame, her banister: 17 Nov, the lab's first cards). Her eyes saw him, so the line between them is clear by the
// very rule that caught him. The world as the game draws it (the main camera's layers and its post-processing), with Ace's body
// drawn for that one render whatever the view (first person hides it). Nothing stays: the camera is gone before the call returns,
// and the picture is the card's until the card goes (NightCycle lets it go). Rendered by hand as the labs' cameras are on his Mac
// (EyeSight, the drink buttons lab: a camera switched off, Camera.Render).
// ---------------------------------------------------------------------------
public static class CaughtPicture
{
    /// <summary>The picture's size, pixels: 4:3, as her photos are.</summary>
    public const int Width = 800, Height = 600;
    /// <summary>
    /// 17 Nov 2026 (the lab's cards: in her front room she caught him a metre away and the 34° lens held only his chest). The lens is
    /// worked out from how far he is: wide enough for Ace from his feet to over his head with room round him (FrameHalfHeight either
    /// side of his middle), between the narrowest and the widest (degrees, up and down).
    /// </summary>
    public const float FrameHalfHeight = 1.2f, LensNarrowest = 30f, LensWidest = 75f;
    /// <summary>
    /// 17 Nov 2026 (the lab's cards: at her window its frame's bars crossed him; on her stairs the newel post stood in front of him).
    /// Nothing nearer her eye than this is in the picture (metres): her own head, her window's frame, her banister. Less when Ace is
    /// nearer than twice it, so he never is.
    /// </summary>
    public const float ClearOfHerEye = .6f;

    /// <summary>
    /// What she saw: from <paramref name="eye"/>, looking at <paramref name="at"/> (Ace's middle), rendered now, with
    /// <paramref name="body"/> drawn for it. Null when it can't be taken (no main camera to copy, her eye on Ace, or the render
    /// failed), <paramref name="why"/> saying which.
    /// </summary>
    public static RenderTexture Take(Vector3 eye, Vector3 at, AceBody body, out string why)
    {
        why = "";
        Camera main = Camera.main;
        if (main == null) { why = "no main camera to copy"; return null; }
        Vector3 look = at - eye;
        if (look.sqrMagnitude < .04f) { why = "her eye is on Ace"; return null; }
        var texture = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { name = "The Caught card's picture", antiAliasing = 4 };
        var go = new GameObject("The Caught card's camera") { hideFlags = HideFlags.DontSave };
        try
        {
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look, Vector3.up));
            Camera cam = go.AddComponent<Camera>();
            cam.enabled = false;   // rendered once, by hand
            cam.cullingMask = main.cullingMask;
            cam.clearFlags = main.clearFlags;
            cam.backgroundColor = main.backgroundColor;
            float distance = look.magnitude;
            cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(FrameHalfHeight / distance) * Mathf.Rad2Deg, LensNarrowest, LensWidest);
            cam.nearClipPlane = Mathf.Clamp(Mathf.Min(ClearOfHerEye, distance - .6f), .05f, ClearOfHerEye);
            cam.farClipPlane = Mathf.Max(200f, main.farClipPlane);
            cam.targetTexture = texture;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            UniversalAdditionalCameraData mainData = main.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = mainData == null || mainData.renderPostProcessing;
                if (mainData != null) data.volumeLayerMask = mainData.volumeLayerMask;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }
            if (body != null) body.DrawnFor(cam.Render);
            else cam.Render();
            cam.targetTexture = null;
            return texture;
        }
        catch (Exception e)
        {
            why = "the render failed: " + e.Message;
            Let(texture);
            return null;
        }
        finally
        {
            UnityEngine.Object.Destroy(go);
        }
    }

    /// <summary>Lets a picture go (its card has gone).</summary>
    public static void Let(RenderTexture texture)
    {
        if (texture == null) return;
        texture.Release();
        UnityEngine.Object.Destroy(texture);
    }
}
