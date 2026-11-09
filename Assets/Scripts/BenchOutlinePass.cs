using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// ---------------------------------------------------------------------------
// THE BENCH'S ONE OUTLINE, DRAWN AFTER THE POST CHAIN (8 Nov 2026, Fix B2 of Round 6)
//
// The director's review of run 1 (his Mac, 8 Nov): the bench outline had the right shape, "a 10 px band with 2 px of ink inside,
// closed on all four edges", in the wrong colour: "The band reads sand (212,188,128): hue 43°, saturation 40 %", within 5-8 levels
// of the 7 Nov band he rejected, where the picture he approved reads lemon-gold (255,232,114) and 2 Nov's line, the one he loved,
// amber (214,188,77). His own words on the bench, 7 Nov: "i loved the highlight of the overal item but i just wanted it to be more
// apparent". A sand outline that is wider and paler is the opposite of apparent.
//
// Why the colour can't be fixed in the scene. Everything the camera draws goes through the café's post chain (SampleSceneProfile
// on PC_RPAsset, URP's LDR grading): post exposure +0.2, the Neutral tonemapper, then saturation +8, then bloom from anything
// brighter than white (threshold 1, intensity 0.25). Modelled from URP 17.5's own shaders and checked against three photographed
// bands (2 Nov, 7 Nov, run 1: within 1-5 levels a channel): any colour up to white comes out no brighter than a mustard (Guide:
// 216,173,0) or a sand (GuideSoft: 212,190,125 at the breath's middle). Lemon-gold needs about 2.9 times white in the scene, and
// bloom then lifts the phone's own dark rim 8-11 levels and the screen's edge 3-5, a gold haze on the device, the 7 Nov look in
// miniature. So the outline is drawn where the chain can't touch it: this pass runs at RenderPassEvent.AfterRenderingPostProcessing,
// into the finished frame, and draws the shader's "OutlineAfterPost" pass (its own LightMode, which no URP pass draws) of every
// guide layer BenchOutline has switched to it. What the material says is what is written: the band exactly BenchOutline.GuideBand
// blended by the breath, the glow exactly its rings.
//
// Why that is safe in URP 17.5 (Unity 6000.5, its source read for this): with a pass queued after post-processing,
// UniversalRenderer.OnAfterRendering doesn't let the post chain write to the back buffer; the uber pass writes a texture like the
// camera's own colour and makes it the active colour, the active depth stays the camera's own depth-stencil, and a final blit
// copies the frame out after this pass. So this pass draws into the post-processed frame with the scene's depth (a tool in the
// hand still hides the device's band) and the scene's stencil (the pointer's white line, marked there, keeps its pixels). The
// camera's matrices are still the scene's: nothing in post-processing sets them (URP's own RenderObjects feature draws renderers
// at this event the same way). The overlay HUD is drawn after it, so it stays on top.
//
// How it is hooked in: by script, never by editing the renderer asset. URP lets a pass be queued on a camera's renderer from
// RenderPipelineManager.beginCameraRendering (its manual's "inject a render pass via scripting"): the café's main camera, and only
// while BenchOutline has an outline showing this frame (no outline: no pass, and the frame goes straight to the screen as before).
// So no editor step is needed, and every quality level (Low, Medium, High: Performance 2's copies of the PC renderer) has it.
//
// 9 Nov 2026: the Help glow (GrimeSpot's "Fixit Fidget/Grime glow" material, one pass under this LightMode) is drawn by the same
// pass, for the same reason (the director's run 3: the emission's lemon came out egg-yolk with a bloom fringe), so the pass is
// queued while any spot flashes as well as while the outline shows.
//
// The fallback. BenchOutline asks Ready each frame: true while the main camera began rendering lately on URP's Universal renderer
// at render scale 1 (an upscaled frame's colour after post-processing can be bigger than its depth, and a mismatch is never
// drawn). While Ready is false (no URP, an upscaled frame, a pass that had to give up), the guide's layers draw in the scene's
// forward pass, as before this fix: the outline never disappears, it only loses its colour to the chain.
//
// Cost while an outline shows: one renderer list (a small draw per layer and mesh of the outlined thing, SRP-batched, the same
// draws the scene's pass made before) and the frame's copy to the screen (the final blit), about what FXAA costs. Nothing while no
// outline shows.
// ---------------------------------------------------------------------------
public sealed class BenchOutlinePass : ScriptableRenderPass
{
    /// <summary>The LightMode of the shader's pass this draws ("Fixit Fidget/Bench outline", pass "OutlineAfterPost").</summary>
    public const string LightMode = "BenchOutlineAfterPost";

    static readonly ShaderTagId Tag = new ShaderTagId(LightMode);
    const int Never = int.MinValue / 2;

    static BenchOutlinePass pass;
    static bool hooked, broken;
    static int readyFrame = Never, drawnFrame = Never;

    /// <summary>The pass is there for the main camera now (it began rendering in the last two frames on URP's Universal renderer at
    /// render scale 1, and the pass hasn't had to give up): BenchOutline draws the guide's layers after the post chain while this
    /// holds, and in the scene's forward pass otherwise.</summary>
    public static bool Ready => hooked && !broken && Time.frameCount - readyFrame <= 2;

    /// <summary>The last frame the pass recorded its draw (labs).</summary>
    public static int DrawnFrame => drawnFrame;

    BenchOutlinePass()
    {
        renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
        // The frame stays in the camera's own textures while this pass is queued (URP's word for "can't draw straight into the back
        // buffer"): it needs the scene's depth and stencil, which the back buffer doesn't have. With post-processing on, as in the
        // café, URP renders that way anyway.
        requiresIntermediateTexture = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        // A Play session without a domain reload keeps statics, and a static event's subscribers with them.
        RenderPipelineManager.beginCameraRendering -= BeginCamera;
        hooked = false;
        broken = false;
        readyFrame = Never;
        drawnFrame = Never;
        pass = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Hook();

    /// <summary>Hooks the pass in (once per Play session; BenchOutline calls it too, before its first outline).</summary>
    public static void Hook()
    {
        if (hooked) return;
        hooked = true;
        if (pass == null) pass = new BenchOutlinePass();
        RenderPipelineManager.beginCameraRendering -= BeginCamera;
        RenderPipelineManager.beginCameraRendering += BeginCamera;
    }

    // Each camera, before URP gathers its passes: the café's main camera (the close-up's) on the Universal renderer at render scale
    // 1 is ready, and gets the pass while an outline shows. Anything else (a preview, the scene view, a camera rendering elsewhere)
    // is left alone.
    static void BeginCamera(ScriptableRenderContext context, Camera camera)
    {
        if (broken || pass == null || camera == null || camera.cameraType != CameraType.Game || !camera.CompareTag("MainCamera")) return;
        UniversalRenderPipelineAsset asset = UniversalRenderPipeline.asset;
        if (asset == null || Mathf.Abs(asset.renderScale - 1f) > .01f) return;
        if (!camera.TryGetComponent(out UniversalAdditionalCameraData data)) return;
        if (!(data.scriptableRenderer is UniversalRenderer renderer)) return;
        readyFrame = Time.frameCount;
        // 9 Nov 2026: the Help glow's material (GrimeSpot: "Fixit Fidget/Grime glow") lives under this pass's LightMode too, so
        // the pass runs while any spot flashes, outline or no outline.
        if (BenchOutline.GuideShowing || GrimeSpot.AnyFlashing) renderer.EnqueuePass(pass);
    }

    // Gives up for the rest of the session (BenchOutline falls back to the scene's pass from the next frame), saying why once.
    static void GiveUp(string why)
    {
        if (broken) return;
        broken = true;
        Debug.LogWarning("[Bench outline] Drawn in the scene from now on, not after the post chain: " + why);
    }

    sealed class PassData
    {
        public RendererListHandle list;
    }

    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        try
        {
            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            UniversalRenderingData rendering = frameData.Get<UniversalRenderingData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalLightData lights = frameData.Get<UniversalLightData>();
            TextureHandle colour = resources.activeColorTexture;
            TextureHandle depth = resources.activeDepthTexture;
            // Never into the back buffer (its depth isn't the scene's), never without a depth to test and mark, never into
            // targets of different sizes (an upscaled frame).
            if (resources.isActiveTargetBackBuffer || !colour.IsValid() || !depth.IsValid())
            {
                GiveUp("after post-processing the frame is already on the screen, with no depth of the scene's to test against");
                return;
            }
            TextureDesc colourDesc = renderGraph.GetTextureDesc(colour);
            TextureDesc depthDesc = renderGraph.GetTextureDesc(depth);
            if (colourDesc.sizeMode == TextureSizeMode.Explicit && depthDesc.sizeMode == TextureSizeMode.Explicit
                && (colourDesc.width != depthDesc.width || colourDesc.height != depthDesc.height || colourDesc.msaaSamples != depthDesc.msaaSamples))
            {
                GiveUp($"the frame after post-processing ({colourDesc.width}x{colourDesc.height}) doesn't match its depth ({depthDesc.width}x{depthDesc.height})");
                return;
            }

            // The guide's layers in their queue order (the mask, the ink, the band, the glow's rings narrowest first: their stencil
            // needs that order), every layer BenchOutline has switched to this pass.
            DrawingSettings drawing = RenderingUtils.CreateDrawingSettings(Tag, rendering, cameraData, lights, SortingCriteria.RenderQueue);
            var filtering = new FilteringSettings(RenderQueueRange.all);
            var list = new RendererListParams(rendering.cullResults, drawing, filtering);

            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass<PassData>("Bench outline (after the post chain)", out PassData data))
            {
                data.list = renderGraph.CreateRendererList(list);
                builder.UseRendererList(data.list);
                // The band and the glow blend over the finished frame (read and written); the depth is tested and the stencil read
                // and marked.
                builder.SetRenderAttachment(colour, 0, AccessFlags.ReadWrite);
                builder.SetRenderAttachmentDepth(depth, AccessFlags.ReadWrite);
                builder.SetRenderFunc(static (PassData p, RasterGraphContext context) => context.cmd.DrawRendererList(p.list));
            }
            drawnFrame = Time.frameCount;
        }
        catch (Exception e)
        {
            GiveUp(e.GetType().Name + ": " + e.Message);
        }
    }
}
