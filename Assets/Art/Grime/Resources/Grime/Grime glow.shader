// THE HELP GLOW, DRAWN AFTER THE POST CHAIN (9 Nov 2026, the director's run 3 of Round 6).
//
// His call of 8 Nov: the Help glow is the outline's lemon-gold. Fix E3 lit each spot's dirt by its material's emission, a
// scene-linear (3.09, 1.51, 0.17) worked out so the café's post chain (exposure +0.2, the Neutral tonemapper, saturation +8)
// would turn it into lemon. The director's review of run 3: "egg-yolk, with an orange bloom fringe". The model was right about
// the tonemapper and wrong about bloom: lemon needs a red channel of 2.6 times white in the scene, and bloom (threshold 1) lifts
// anything brighter than white into a haze round it, the same haze that put the bench outline after the post chain (Fix B2;
// BenchOutlinePass says how and why it is safe). Under the threshold the best the chain gives is an amber (217,180,49), not the
// outline's colour. So the glow goes where the outline went: this shader has one pass, under the outline pass's own LightMode
// ("BenchOutlineAfterPost"), which no URP pass draws; BenchOutlinePass draws it into the finished frame while any spot flashes
// (GrimeSpot.AnyFlashing), against the scene's own depth, so a tool in the hand still hides the dirt under it. What the material
// says is what is written: BenchOutline.GuideBand, exactly the outline's lemon, no bloom, no tonemapper.
//
// How a spot uses it (GrimeSpot): the patch's renderer has two materials, the dirt's (URP Lit, the look of the dirt itself) and
// this one; both read the spot's block, so _BaseMap is the spot's own mask (its dirt's alpha, raised to FlashFloor wherever
// there is any while it flashes) and _GlowLevel is the flash's level, 0 to 1. The glow is the lemon wherever the mask has dirt,
// at the mask's own silhouette (alpha / FlashFloor, so dense dirt is solid lemon and a soft edge stays soft), blended over the
// frame; at _GlowLevel 0 it writes nothing. While BenchOutlinePass isn't there (no URP, an upscaled frame), the spot falls back
// to Fix E3's emission, and this pass is simply never drawn.
Shader "Fixit Fidget/Grime glow"
{
    Properties
    {
        _BaseMap ("The spot's mask (A the dirt)", 2D) = "black" {}
        _Color ("The glow's colour (the outline's lemon-gold)", Color) = (1, 0.906, 0.369, 1)
        _GlowLevel ("The flash's level, 0 to 1", Range(0, 1)) = 0
        _Floor ("The mask's alpha that reads as solid (GrimeSpot.FlashFloor)", Range(0.05, 1)) = 0.85
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+2" "IgnoreProjector" = "True" }

        // After URP's post-processing only (BenchOutlinePass, RenderPassEvent.AfterRenderingPostProcessing): its LightMode is no
        // URP pass's, so the scene's own passes never draw it, and the dirt's own material draws the dirt as before.
        Pass
        {
            Name "GlowAfterPost"
            Tags { "LightMode" = "BenchOutlineAfterPost" }
            Cull Back
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _Color;
            float _GlowLevel;
            float _Floor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionHCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half alpha = saturate(mask.a / max(_Floor, 0.05)) * saturate(_GlowLevel);
                // The clumps' own texture shows through the lemon (the director, run 3: "with the clumps' texture showing"): the
                // mask's dark middles shade it a sixth at most, its thin edges not at all, so it stays the outline's colour.
                half lum = dot(mask.rgb, half3(0.30, 0.59, 0.11));
                half shade = lerp(0.84, 1.0, saturate(lum * 1.6));
                return half4(_Color.rgb * shade, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
