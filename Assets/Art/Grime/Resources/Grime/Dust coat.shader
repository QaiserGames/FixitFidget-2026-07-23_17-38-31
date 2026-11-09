// THE DUST COAT: the dirt that lies all over a dirty device, and comes off only where a tool passes (8 Nov 2026, Round 6 E;
// Fix E2 the same day, on the director's review of run 1).
//
// His 7 Nov verdict: "when i was in first person mode, and i had the camera that had dust all over, it would lag off the
// camera, and when i rubbed the cloth for literally a second, it went away entirely, remember i just wanted more gunk on the
// items so that the player really uses the tools that we've given them ... i would like more of it, and for it to look better
// and for the game to better well optimized."
//
// The director's review of run 1 (§2a, Fail): one coat on everything turned the phone's glass into "a grey-mauve frost,
// (118,111,117) between the marks against the target's dark blue glass (74,97,133)", sanded the dark bezel and the green frame,
// and its 1 px grain read as "texture, not dust"; "the camera's attic dust reads as believable". His target
// (/root/r6/targets/dirt-target-full.jpg) is dirt ON glass: the glass dark between the marks, crisp specks, ridged prints,
// brown patches, a few lint arcs, the frame and the bezel left alone.
//
// What this draws: each coated part of the device drawn AGAIN with its own mesh (shared, no copy), pushed out 0.12 mm along
// the normal so it never fights the surface for the pixel, as a see-through matte film lit by URP's own lights and shadows
// (UniversalFragmentBlinnPhong: an unlit coat would glow in the device's shadow). Three layers, each weighted by what the part
// is made of (_Weights, per part: DeviceGrime.SurfaceOf / WeightsOf: glass a sprinkle, a hard body a light film, a soft one
// the attic dust), box-projected in the part's own frame so no UVs are needed:
//   * THE FILM (_GrimeTex's cloud, 60 mm; its colour the sand _FilmTint in the open and the tile's brown at the seams): the
//     haze. Thicker toward the device's edges and corners (the seam along the frame), its lower end, and on faces that look up.
//   * THE SPECKS (_DustTex, 80 mm: A the speck, R its rank, G a fine grain for the film): crisp motes. A tool THINS them: each
//     speck goes when what's left under it falls below its rank, so one pass leaves the lane's specks thinned and the rest
//     still crisp, and the fourth leaves it bare (the director: "four passes should look plainly different from one").
//   * THE LINT (_LintTex, 80 mm): a few fibres.
//
// What takes it off: a small 3D brick per part (_Wipe, R8, 2-4 mm voxels in the part's own frame; DeviceGrime rasterises every
// pass of the cloth or the brush into it with the same chord-share rule the spots use). The shader only reads it: what's left
// at a pixel is 1 - the brick there. _Fade is the whole coat's alpha (the clean-out, the labs' hidden frame).
Shader "Fixit Fidget/Dust coat"
{
    Properties
    {
        _DustTex ("Specks (A the speck; R its rank, 1 to the last; G a fine grain for the film; tiles, read as data)", 2D) = "white" {}
        _LintTex ("Lint fibres (A the fibre, RGB its cream; tiles)", 2D) = "black" {}
        _GrimeTex ("The film (A its cloud, RGB its brown at the seams; tiles)", 2D) = "black" {}
        _SpeckTint ("Specks: their grey-white (RGB) and alpha (A)", Color) = (0.88, 0.87, 0.84, 0.8)
        _FilmTint ("Film: its sand (RGB) and alpha on a soft body (A)", Color) = (0.70, 0.67, 0.61, 0.24)
        _DustTile ("Metres the specks' tile covers", Float) = 0.08
        _LintTile ("Metres the lint tile covers", Float) = 0.08
        _GrimeTile ("Metres the film's tile covers", Float) = 0.06
        _LintStrength ("Lint", Range(0, 1)) = 0.8
        _GrimeStrength ("The seams' brown", Range(0, 1)) = 0.55
        _EdgeWidth ("How far in from an edge the film gathers, metres", Float) = 0.012
        _EdgeGather ("How much denser at the edges and corners", Range(0, 2)) = 0.8
        _EndGather ("How much denser toward the lower end", Range(0, 1)) = 0.35
        _SettleBias ("How much less on faces that don't look up", Range(0, 1)) = 0.5
        _Smoothness ("Smoothness (dust is matte)", Range(0, 1)) = 0.1
        _Push ("Pushed out along the normal, metres", Float) = 0.00012
        // Per part, set by DeviceGrime through a MaterialPropertyBlock (the defaults draw a whole soft coat on an unscaled part):
        _Weights ("The part's weights: x film, y specks, z lint, w the seams' brown", Vector) = (1, 1, 1, 1)
        _Wipe ("The wipe brick (R: how much has been wiped off)", 3D) = "black" {}
        _WipeMin ("The brick's min corner, part units", Vector) = (-1, -1, -1, 0)
        _WipeScale ("1 / the brick's size, part units", Vector) = (0.5, 0.5, 0.5, 0)
        _ObjectScale ("Metres per part unit", Float) = 1
        _TileOffset ("This part's own tile offset", Vector) = (0, 0, 0, 0)
        _DeviceUp ("The device's up (the face it settled on) in part space", Vector) = (0, 1, 0, 0)
        _DeviceMin ("The device's box, min corner (device frame)", Vector) = (-1, -1, -1, 0)
        _DeviceSize ("The device's box, size (device frame)", Vector) = (2, 2, 2, 0)
        _Fade ("The whole coat's alpha", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+1" "IgnoreProjector" = "True" }

        Pass
        {
            Name "DustCoat"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            // URP's lights and shadows, as Lit declares them (Unity 6: the cluster light loop; 6.0 called it Forward+).
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP _FORWARD_PLUS
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fog

            #define _SURFACE_TYPE_TRANSPARENT 1

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_DustTex);  SAMPLER(sampler_DustTex);
            TEXTURE2D(_LintTex);  SAMPLER(sampler_LintTex);
            TEXTURE2D(_GrimeTex); SAMPLER(sampler_GrimeTex);
            TEXTURE3D(_Wipe);     SAMPLER(sampler_Wipe);

            CBUFFER_START(UnityPerMaterial)
            float4 _SpeckTint;
            float4 _FilmTint;
            float _DustTile;
            float _LintTile;
            float _GrimeTile;
            float _LintStrength;
            float _GrimeStrength;
            float _EdgeWidth;
            float _EdgeGather;
            float _EndGather;
            float _SettleBias;
            float _Smoothness;
            float _Push;
            float4 _Weights;
            float4 _WipeMin;
            float4 _WipeScale;
            float _ObjectScale;
            float4 _TileOffset;
            float4 _DeviceUp;
            float4 _DeviceMin;
            float4 _DeviceSize;
            float _Fade;
            CBUFFER_END

            // The part's frame into the device's (its root's), set per part (a matrix can't be a Property; it is a plain uniform).
            float4x4 _ToDevice;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float3 normalOS : TEXCOORD3;
                float4 fogAndVertexLight : TEXCOORD4;   // x fog, yzw the vertex lights (when URP keeps lights per vertex)
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 nOS = normalize(IN.normalOS);
                // Pushed out along the normal in the part's own units (its scale turns the push into metres).
                float3 pOS = IN.positionOS.xyz + nOS * (_Push / max(_ObjectScale, 1e-5));
                OUT.positionOS = IN.positionOS.xyz;
                OUT.normalOS = nOS;
                OUT.positionWS = TransformObjectToWorld(pOS);
                OUT.normalWS = normalize(TransformObjectToWorldNormal(nOS));
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                half3 vertexLight = half3(0, 0, 0);
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                vertexLight = VertexLighting(OUT.positionWS, OUT.normalWS);
                #endif
                OUT.fogAndVertexLight = float4(ComputeFogFactor(OUT.positionCS.z), vertexLight);
                return OUT;
            }

            // The tiles laid on by the face's own direction (a box projection in the part's frame, metres), so a part without
            // UVs is dusted all over and no seam runs where a UV island ends.
            float2 BoxUV(float3 pMetres, float3 n)
            {
                float3 a = abs(n);
                if (a.x >= a.y && a.x >= a.z) return pMetres.zy;
                if (a.y >= a.z) return pMetres.xz;
                return pMetres.xy;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 pOS = IN.positionOS;
                float3 nOS = normalize(IN.normalOS);
                float scale = max(_ObjectScale, 1e-5);
                float2 uv = BoxUV(pOS * scale, nOS) + _TileOffset.xy;

                half4 specks = SAMPLE_TEXTURE2D(_DustTex, sampler_DustTex, uv / max(_DustTile, 1e-4));
                half4 lint = SAMPLE_TEXTURE2D(_LintTex, sampler_LintTex, uv / max(_LintTile, 1e-4) + float2(0.37, 0.19));
                half4 grime = SAMPLE_TEXTURE2D(_GrimeTex, sampler_GrimeTex, uv / max(_GrimeTile, 1e-4) + float2(0.61, 0.73));

                // What the tools have taken off here (the brick, trilinear: a soft edge to every stroke).
                float3 uvw = (pOS - _WipeMin.xyz) * _WipeScale.xyz;
                half wiped = SAMPLE_TEXTURE3D(_Wipe, sampler_Wipe, uvw).r;
                half left = saturate(1.0 - wiped);

                // Where dust settles: on faces that look up (the device's own up), at the edges and corners of the device's
                // box (the seam along the frame), and toward its lower end.
                half up = saturate(dot(nOS, normalize(_DeviceUp.xyz)) * 0.5 + 0.5);
                half settle = lerp(1.0 - _SettleBias, 1.0, up);
                float3 pd = mul(_ToDevice, float4(pOS, 1.0)).xyz;
                float3 toMin = pd - _DeviceMin.xyz;
                float3 toMax = _DeviceMin.xyz + _DeviceSize.xyz - pd;
                float ew = max(_EdgeWidth, 1e-4);
                half gx = 1.0 - smoothstep(0.0, ew, min(toMin.x, toMax.x));
                half gz = 1.0 - smoothstep(0.0, ew, min(toMin.z, toMax.z));
                half gather = saturate(max(gx, gz) + 0.5 * min(gx, gz));
                half end = 1.0 - smoothstep(0.0, 0.35, toMin.z / max(_DeviceSize.z, 1e-4));
                half4 w = _Weights;

                // The film: the sand haze, its cloud from the film's tile and a fine grain from the specks' (G), thicker at the
                // seams and the lower end, thinned as a tool takes it. On glass its weight is a whisper.
                half grain = 0.75 + 0.5 * specks.g;
                half aFilm = saturate(_FilmTint.a * w.x * (0.55 + 0.9 * grime.a) * grain * settle * (1.0 + _EdgeGather * gather + _EndGather * end) * left);
                // The seams' brown: the film's tile's colour where the edges gather it.
                half aSeam = saturate(grime.a * _GrimeStrength * w.w * gather * settle * left);
                // The specks: crisp motes, THINNED by a tool (each goes when what's left falls below its rank, R; the ranks run
                // 0.06-0.96, so all show on an untouched coat and none on a wiped-clean one), never faded as a whole.
                half rank = specks.r;
                half keep = smoothstep(1.0 - rank - 0.04, 1.0 - rank + 0.04, left);
                half aSpeck = saturate(specks.a * _SpeckTint.a * w.y * keep * settle);
                half aLint = saturate(lint.a * _LintStrength * w.z * left);

                // The layers laid over one another: the film, the seams' brown on it, the specks, the lint on top (premultiplied "over").
                half3 C = _FilmTint.rgb * aFilm;
                half A = aFilm;
                C = C * (1.0 - aSeam) + grime.rgb * aSeam;
                A = A * (1.0 - aSeam) + aSeam;
                C = C * (1.0 - aSpeck) + _SpeckTint.rgb * aSpeck;
                A = A * (1.0 - aSpeck) + aSpeck;
                C = C * (1.0 - aLint) + lint.rgb * aLint;
                A = A * (1.0 - aLint) + aLint;
                A = saturate(A);
                half3 albedo = C / max(A, 1e-4);   // the straight colour the light falls on
                A *= _Fade;
                clip(A - 0.003);

                InputData inputData;
                ZERO_INITIALIZE(InputData, inputData);
                inputData.positionWS = IN.positionWS;
                inputData.positionCS = IN.positionCS;
                inputData.normalWS = normalize(IN.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                inputData.fogCoord = IN.fogAndVertexLight.x;
                inputData.vertexLighting = IN.fogAndVertexLight.yzw;
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surfaceData;
                ZERO_INITIALIZE(SurfaceData, surfaceData);
                surfaceData.albedo = saturate(albedo);
                surfaceData.alpha = A;
                surfaceData.specular = half3(0.02, 0.02, 0.02);
                surfaceData.smoothness = _Smoothness;
                surfaceData.occlusion = 1.0;
                surfaceData.normalTS = half3(0, 0, 1);

                half4 color = UniversalFragmentBlinnPhong(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = A;
                return color;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
