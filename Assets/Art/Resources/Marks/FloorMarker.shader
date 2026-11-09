// The floor marker: a column of light on the floor where Ace should stand (8 Nov 2026, Round 6, Builder A; his call 2 of 7 Nov:
// "The floor marker: a GTA-style column of light, gold, world-space, at Day 1's four moments"; his words: "all i wanted was
// that gta highlight where if a player dropped an item, the player knows where on the floor they must be on ... only in the
// tutorial aspect of the game ... that is a law, everything i say must LOOK exceptional on both first person and isometric").
//
// The marker is a thing in the room, seen by whichever camera looks (the disc it replaces was a screen-space ellipse, and
// could never pass that law). FloorMarker.cs builds it in code: a flat quad on the floor wearing the ring texture
// (marker-ring.png, his to replace), and over it an open cylinder, radius 0.6 m, 1.3 m tall (his approved size; 1.8 m in
// run 2, back to 1.3 m on 8 Nov, Fix A3), its faces drawn from both sides. One shader for both, in two modes:
//
//   _Column 0, THE DISC: the texture times the tint times _Intensity (an HDR colour, past 1), its alpha the texture's to the
//          power _GlowPower, times _Alpha.
//   _Column 1, THE COLUMN: no texture. Its alpha is
//          (1 - v)^_HeightPower  x  (_EdgeFloor + (1 - _EdgeFloor) x (1 - |dot(N, V)|)^_EdgePower)  x  _ColorBase.a  x  _Strength
//          x  _Alpha
//     with v the height up the column (uv.y, 0 at the floor, 1 at the top): the silhouette edges read bright (the Fresnel
//     term), the middle stays thin (the term's floor), and it fades to nothing well before the top; plus a faint rim in the last
//     _RimBand of its height, so the open cylinder's top edge reads from the roof the way a glass tube's does (the target's
//     overhead picture). Gold (#F2C14E) at the base to cream (#FFECAA) at the top.
//     The constants (8 Nov 2026, Fix A2; the director's review of run 1: "The column lifts the dark cabinet behind it by about
//     80 levels ... where the target's glass tube lifts it by about 20"): fitted to the target's own column, its alpha measured
//     across and up it through a model of the café's post chain: _HeightPower 1.8 (was 1.4), _EdgeFloor 0.05 (was 0.18),
//     _EdgePower 1.4 (was 1.2), _Strength 0.37 in first person and 0.42 from above, _Rim 0.55 (was 0.35, so the mouth still
//     reads at the lower strength). Modelled, a dark cabinet behind the middle rises by about 10 to 20 levels, behind the edges
//     by 40 to 70 (run 1: 55 to 110).
//
// No ZWrite, alpha blended, both faces (Cull Off: the far wall of the tube is seen from inside), no shadows (the only pass is
// the forward one), one draw per mesh. It lives in Resources so a build keeps it (as Bench outline.shader does); FloorMarker
// loads it by that path, and by its name if the path fails.
//
// 8 NOV 2026 (Fix A2, after run 1's photos from his Mac, Logs/UI/day1-guide-2026-11-07_2201):
//   * THE DEPTH TEST IS THE MATERIAL'S (_ZTest). (A2 set it to Always, 8, from above, so the disc behind the front counter
//     drew through it; Fix A3 put it back to LEqual in both views: below.)
//   * THE COLUMN'S STRENGTH (_Strength): its alpha times 0.37 in first person and 0.42 from above (above). FloorMarker sets it
//     with the view. (The integrator asked first for 1.3x and 1.6x of run 1's; the director's numbers, after, asked for
//     about a third.)
//   * THE TOP RIM AT LEAST _RimPixels TALL ON THE SCREEN. From the roof its 2 % band was under a pixel, and it drew as a
//     dashed ellipse (01a, the column's mouth over the back counter). Its band is now 2 % of the height or 2.5 pixels' worth,
//     whichever is more (fwidth), so the mouth reads as one line from the roof and is unchanged a few metres away.
// (Run 1 drew this shader, not a fallback: its column faded upward, wore its top rim and was three times brighter at its edges
// than in its middle, measured on 03b through a model of the post chain. What was missing was the disc: see FloorMarker.cs.)
//
// 8 NOV 2026 (Fix A3, after run 2's photos; the director's review, /root/r6/reports/director-run2.md §1):
//   * LEQUAL IN BOTH VIEWS (_ZTest 4). Drawn through everything from the roof, the ring lay over Grace at the tray ("her head is
//     inside the ring", 02a) and on the front counter at the till; his call 2 says "never on a person". FloorMarker now stands
//     the marker on floor the roof camera sees, so the depth test can stay on: a person in front of it hides it, as in first
//     person.
//   * THE DISC'S BRIGHTNESS (_Intensity) AND GLOW (_GlowPower). Run 2's ring was "a darker mustard line, (204,180,85) at its rim
//     with +9 to +16 in red inside it"; the target's is pale gold, (228,201,123), brightest (242,218,144), with "a warm glow just
//     inside the rim that lifts the floor by +50 to +70 in red". An sRGB colour drawn at 1 comes out of the café's post chain
//     (exposure +0.2, Neutral, saturation +8) no brighter than about 215, so the disc's colour is drawn past 1 (the render target
//     is HDR): 1.6 from above, 1.35 in first person. Its alpha to the power 0.7 from above lifts the faint glow inside the rim
//     (a 0.16 alpha becomes 0.28) and leaves the solid rim solid; 1.3 in first person, where the ring is bigger on the screen.
//     FloorMarker sets both with the view, and the ring file's paint is draw_floor_marker.py's.
Shader "Fixit Fidget/Floor marker"
{
    Properties
    {
        _MainTex ("The ring (the disc's texture)", 2D) = "white" {}
        _Color ("The disc's tint", Color) = (1, 1, 1, 1)
        _Intensity ("The disc's colour times this (past 1: HDR; 1.35 in first person, 1.6 from above: FloorMarker sets it)", Float) = 1.35
        _GlowPower ("The disc's alpha to this power (1.3 in first person, 0.7 from above: FloorMarker sets it)", Float) = 1.3
        _ColorBase ("The column at its base", Color) = (0.949, 0.757, 0.306, 1)
        _ColorTop ("The column at its top", Color) = (1, 0.925, 0.667, 1)
        _Column ("0 the disc, 1 the column", Float) = 0
        _Alpha ("The whole marker's alpha (its pop in, its pop out)", Range(0, 1)) = 1
        _HeightPower ("Up the column: (1 - v) to this power", Float) = 1.8
        _EdgeFloor ("The edge term's floor: how much the middle keeps", Float) = 0.05
        _EdgePower ("The edge term's power", Float) = 1.4
        _Rim ("The top rim's alpha", Float) = 0.55
        _RimBand ("The top rim's band, as a share of the height", Float) = 0.02
        _RimPixels ("...and at least this many pixels tall on the screen", Float) = 2.5
        _Strength ("The column's alpha times this (0.37 in first person, 0.42 from above: FloorMarker sets it)", Float) = 0.37
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest (4 LEqual in both views since Fix A3: FloorMarker sets it)", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Marker"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            ZTest [_ZTest]
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float _Intensity;
            float _GlowPower;
            float4 _ColorBase;
            float4 _ColorTop;
            float _Column;
            float _Alpha;
            float _HeightPower;
            float _EdgeFloor;
            float _EdgePower;
            float _Rim;
            float _RimBand;
            float _RimPixels;
            float _Strength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // How much v changes from one pixel to the next (taken before the branch: a derivative wants every pixel).
                float perPixel = fwidth(IN.uv.y);
                if (_Column < 0.5)
                {
                    half4 ring = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                    // Fix A3: brighter than 1 (the target's pale gold before the tonemapper), the glow inside the rim lifted by
                    // the power (saturate: never a negative base; the power kept above 0, so a clear texel stays clear).
                    float glow = pow(saturate(ring.a), max(_GlowPower, 0.05));
                    return half4(ring.rgb * _Color.rgb * _Intensity, glow * _Color.a * _Alpha);
                }
                float v = saturate(IN.uv.y);
                float3 toEye = normalize(_WorldSpaceCameraPos - IN.positionWS);
                // Both faces are drawn (Cull Off), so the normal may face away: the edge is the same either way.
                float facing = abs(dot(normalize(IN.normalWS), toEye));
                float edge = _EdgeFloor + (1.0 - _EdgeFloor) * pow(saturate(1.0 - facing), _EdgePower);
                float height = pow(saturate(1.0 - v), _HeightPower);
                // The rim's band: its share of the height, or _RimPixels pixels' worth from the roof (capped at a fifth).
                float band = max(_RimBand, min(perPixel * _RimPixels, 0.2));
                float rim = _Rim * smoothstep(1.0 - band, 1.0, v);
                float3 colour = lerp(_ColorBase.rgb, _ColorTop.rgb, v);
                float alpha = (height * edge + rim) * _ColorBase.a * _Strength * _Alpha;
                return half4(colour, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
