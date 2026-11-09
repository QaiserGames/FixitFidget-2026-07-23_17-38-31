// The line round a part at the bench (the bench, v2, 7 Oct 2026; claude/bench-spec-v2.md §2.1): white under the cursor, gold
// while a hold is under way (BenchOutline.Set: the pointer's line), and since 8 Nov 2026 the one outline round the device or the
// suggested tool (BenchOutline.Glow, driven by BenchGlow).
//
// An inverted hull: the part's mesh drawn again with its back faces only, pushed out along smoothed normals, so the line stays
// about the same thickness on screen whether the part is a 4 mm screw or a 14 cm cover. BenchOutline.cs makes the hull objects
// and their materials; this lives in Resources so a build keeps it.
//
// ONE SHADER, EVERY STATE A MATERIAL'S (8 Nov 2026, Round 6). His 7 Nov verdict on the bench: "i loved the highlight of the overal
// item but i just wanted it to be more apparent, yet we went backwards", and his call 4: outline only, the 2 Nov look at twice the
// weight with a soft glow and a slow breath, on the device and the suggested tool, nothing drawn on parts. The 7 Nov band painted
// the crack lines gold and filled the rim because every piece of the device had its own hull and each one's band showed wherever
// it lay over the device itself. So the cull, the depth test and write, the blend, the colour mask and the stencil are the
// material's now (properties below), and BenchOutline builds the one outline from layers of this same pass:
//   * the MASK writes the thing's own footprint into the stencil (InsideBit, 8), whatever is in front of it: no colour, no depth;
//   * the INK, the BAND and the GLOW draw only where neither InsideBit nor DrawnBit (4) is set, and set DrawnBit where they do:
//     nothing of the outline ever lands on the device or the tool itself (the screen stays untouched: no gold on the cracks, no
//     band on a piece), and each pixel outside it is coloured once, by the narrowest layer that reaches it (the glow's rings never
//     stack, and two pieces' bands make one band);
//   * the pointer's line (the default states) sets DrawnBit where it draws, before the guide's layers: the white hover stays white
//     where it meets the gold.
// The guide's widths are in pixels at 1080p (_WidthPx): the world size of a pixel at that distance, from the projection, so the
// band is the same weight at any screen size and at any lens zoom. The pointer keeps its width per metre (_Width), as before.
//
// AFTER THE POST CHAIN (8 Nov 2026, Fix B2 of Round 6). The director's review of run 1: the 10 px band was the right shape in the
// wrong colour, "sand (212,188,128)", within 5-8 levels of the 7 Nov band he rejected, where the approved picture reads lemon-gold
// (255,232,114) and 2 Nov's line, the one he loved, amber (214,188,77). No colour drawn in the scene reaches lemon-gold through
// the café's post chain (exposure +0.2, the Neutral tonemapper, then saturation +8: URP's LDR grading); an HDR colour can (about
// 2.9 times white), but bloom (threshold 1) then spills it 8-11 levels onto the device's own dark rim and the screen's edge, the
// rejected 7 Nov look in miniature. So the guide's layers have a second pass, "OutlineAfterPost", the same states and the same
// code under its own LightMode, which only BenchOutlinePass draws, after URP's post-processing: what the material says is what is
// written, the band and the glow exactly the colours BenchOutline gives them, no bloom, no tonemapper. BenchOutline switches each
// material to one pass or the other ("UniversalForward" in the scene, as before, whenever the pass isn't there); the pointer's
// material keeps the scene's pass only. The depth test and the stencil are the scene's own: after post-processing the camera's
// depth-stencil is still the target (BenchOutlinePass says why).
//
// PULLED TOWARD THE EYE (_Pull). The 2 Nov band was missing along the device's near edge: there the hull's bottom face lies under
// the mat's top, and a tool's band sank behind the rest's slot and the cloth's tray walls ("19 Oct: a tray's walls hid the cloth's
// line"). The guide's layers are drawn a share of the distance nearer the eye, along each point's own line of sight, so nothing
// moves on screen, only the depth: a hair above the mat, still behind a tool in the hand or anything really in front. The mask
// keeps the pulled band off the thing itself. (A tool lying in its stand doesn't depth-test at all since Fix B2: its stand's far
// bar stands 10-20 mm in front of the blade's band along the view, more than any pull, and notched it; BenchOutline says why.)
//
// HIDDEN PARTS (checklist v2, §5.4; KeenGamer on ReStory: "highlight parts hidden under other parts"). With _XRay at 1 a second
// pass draws the hull's front faces only where something nearer covers them (ZTest Greater), near the silhouette only (the rim:
// the smoothed normal across the view), in diagonal dashes 4 px on and 4 px off at 1080p, at 70 % of the colour. With _XRay at 0
// it draws nothing. Only the pointer's line can ask for it now (BenchOutline.Set's xray, which nothing asks for today); the
// guide's materials switch the pass off (Round 6: no dashed "underneath" lines).
//
// The hidden pass is tagged SRPDefaultUnlit: URP draws one pass per LightMode tag in its forward pass, so a second
// UniversalForward pass would never be drawn.
//
// (7 Nov 2026's band sized to each piece, the island thickness in TEXCOORD7 and BandScale, came out on 8 Nov: the band is one
// band round the whole thing, and a piece has no band of its own to size.)
Shader "Fixit Fidget/Bench outline"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Width ("Width per metre of distance (the pointer's)", Float) = 0.0035
        _WidthPx ("Width in pixels at 1080p (the guide's; the same at any lens zoom)", Float) = 0
        _Pull ("Drawn nearer the eye by this share of the distance (depth only)", Float) = 0
        _XRay ("Drawn dashed where hidden (0 off, 1 on)", Float) = 0
        _Dash ("Dash length, pixels at 1080p", Float) = 4
        _Rim ("Hidden: how near the silhouette (0 all of it, 1 only the very edge)", Range(0, 1)) = 0.35

        // The render state, per material. The defaults are the pointer's line: back faces, depth tested and written, opaque,
        // marking DrawnBit (4) where it draws.
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
        [Enum(Off, 0, On, 1)] _ZWrite ("Depth write", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Blend, source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Blend, destination", Float) = 0
        _ColorMask ("Colour mask (15 all, 0 none)", Float) = 15
        _StencilRef ("Stencil reference", Float) = 4
        _StencilReadMask ("Stencil read mask", Float) = 255
        _StencilWriteMask ("Stencil write mask", Float) = 4
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil test", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilPass ("Stencil on pass", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+5" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _Color;
        float _Width;
        float _WidthPx;
        float _Pull;
        float _XRay;
        float _Dash;
        float _Rim;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };

        // The world size of one pixel of a 1080-line screen at this distance: the screen's height spans 2·d / P[1][1] at distance d
        // (perspective), 2 / P[1][1] for an orthographic camera. P[1][1]'s sign flips when a pass renders into a texture.
        float PixelAt1080(float distanceToEye)
        {
            float span = unity_OrthoParams.w > 0.5 ? 2.0 : 2.0 * distanceToEye;
            return span / max(abs(UNITY_MATRIX_P[1][1]), 1e-4) / 1080.0;
        }

        // The way to the eye along this point's own line of sight (an orthographic camera's lines of sight are all the view's).
        float3 TowardEye(float3 positionWS)
        {
            if (unity_OrthoParams.w > 0.5) return normalize(UNITY_MATRIX_V[2].xyz);
            return normalize(_WorldSpaceCameraPos - positionWS);
        }

        // The hull's point: pushed out along the smoothed normal (per metre of distance, plus pixels at 1080p), then pulled toward
        // the eye by _Pull of the distance, which changes its depth and not its place on the screen.
        float3 HullPoint(Attributes IN, out float3 normalWS, out float distanceToEye)
        {
            float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
            normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
            distanceToEye = max(distance(positionWS, _WorldSpaceCameraPos), 0.05);
            positionWS += normalWS * (_Width * distanceToEye + _WidthPx * PixelAt1080(distanceToEye));
            positionWS += TowardEye(positionWS) * (_Pull * distanceToEye);
            return positionWS;
        }

        // The outline's own vertex and fragment, shared by its two passes (in the scene, and after the post chain): the same hull,
        // the same colour; only when it is drawn differs.
        struct Varyings { float4 positionHCS : SV_POSITION; };

        Varyings vert(Attributes IN)
        {
            Varyings OUT;
            float3 normalWS;
            float distanceToEye;
            OUT.positionHCS = TransformWorldToHClip(HullPoint(IN, normalWS, distanceToEye));
            return OUT;
        }

        half4 frag(Varyings IN) : SV_Target { return _Color; }
        ENDHLSL

        // In the scene, with the opaque geometry (URP's forward pass): the pointer's line always, the guide's layers whenever
        // BenchOutlinePass isn't there to draw them after the post chain.
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Blend [_SrcBlend] [_DstBlend]
            ColorMask [_ColorMask]
            Stencil
            {
                Ref [_StencilRef]
                ReadMask [_StencilReadMask]
                WriteMask [_StencilWriteMask]
                Comp [_StencilComp]
                Pass [_StencilPass]
            }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }

        // After URP's post-processing (BenchOutlinePass, RenderPassEvent.AfterRenderingPostProcessing): the guide's layers, the
        // same states as above, drawn into the finished frame against the scene's own depth and stencil. Its LightMode is no
        // URP pass's, so nothing else ever draws it.
        Pass
        {
            Name "OutlineAfterPost"
            Tags { "LightMode" = "BenchOutlineAfterPost" }
            Cull [_Cull]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Blend [_SrcBlend] [_DstBlend]
            ColorMask [_ColorMask]
            Stencil
            {
                Ref [_StencilRef]
                ReadMask [_StencilReadMask]
                WriteMask [_StencilWriteMask]
                Comp [_StencilComp]
                Pass [_StencilPass]
            }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }

        Pass
        {
            Name "Hidden"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Back
            ZWrite Off
            ZTest Greater
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vertHidden
            #pragma fragment fragHidden

            struct VaryingsHidden { float4 positionHCS : SV_POSITION; float rim : TEXCOORD0; };

            VaryingsHidden vertHidden(Attributes IN)
            {
                VaryingsHidden OUT;
                float3 positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                float3 toEye = _WorldSpaceCameraPos - positionWS;
                float distanceToEye = max(length(toEye), 1e-4);
                OUT.rim = 1.0 - abs(dot(normalWS, toEye / distanceToEye));
                positionWS += normalWS * _Width * max(distanceToEye, 0.05);
                // 26 Oct 2026 (Art fixes) a25: "the amber help line breaks into dashes along the frame's edge and floats in pieces
                // over the middle" (the art audit, 23 Oct; "two surfaces fight at the same depth"). The hidden pass took any surface a
                // hair in front of the hull as "covering" it, so a part lying flush in the phone's frame drew dashes along the frame
                // and over the coil. Now it is tested a little nearer the eye (1.5 mm plus 1 % of the distance, about 5.5 mm at the
                // bench's 0.4 m): only something really in front of the part counts as covering it (the camera body, a tool:
                // centimetres), and a flush neighbour doesn't.
                positionWS += (toEye / distanceToEye) * (0.0015 + 0.01 * distanceToEye);
                OUT.positionHCS = TransformWorldToHClip(positionWS);
                return OUT;
            }

            half4 fragHidden(VaryingsHidden IN) : SV_Target
            {
                clip(_XRay - 0.5);
                clip(IN.rim - _Rim);
                // Diagonal dashes in screen pixels, sized for 1080p: every other band of _Dash pixels is left out.
                float band = max(_Dash, 1.0) * max(_ScreenParams.y / 1080.0, 0.5);
                float stripe = floor((IN.positionHCS.x + IN.positionHCS.y) / band);
                clip(fmod(stripe, 2.0) - 0.5);
                return half4(_Color.rgb, _Color.a * 0.7);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
