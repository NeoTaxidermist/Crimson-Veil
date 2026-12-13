// Ink silhouette: flat value + painterly grain + optional stone cracks; sinks into distance fog and
// ground mist; optional wind sway (weight from uv2.y) and alpha-clipped texture (maple leaves).
Shader "CrimsonVeil/Silhouette"
{
    Properties
    {
        _BaseColor ("Ink Color", Color) = (0.03, 0.03, 0.035, 1)
        [NoScaleOffset] _MainTex ("Shape (alpha)", 2D) = "white" {}
        [HideInInspector][NoScaleOffset] _CVNoise ("Ink Grain (baked, set on the shader)", 2D) = "gray" {}
        [HideInInspector][NoScaleOffset] _CVCracks ("Stone Cracks (baked distance, set on the shader)", 2D) = "white" {}
        [NoScaleOffset] _AlbedoMap ("Albedo Detail (the generated character texture)", 2D) = "grey" {}
        _AlbedoMix ("Albedo Detail Mix (0 flat ink .. 1 the texture)", Range(0, 1)) = 0
        _AlbedoGain ("Albedo Detail Gain", Range(0, 2)) = 1
        _AlbedoInk ("Albedo to Ink (0 its own colours .. 1 only its light and shade, on the ink)", Range(0, 1)) = 0
        [Toggle] _AlphaClip ("Alpha Clip", Float) = 0
        _Cutoff ("Cutoff", Range(0, 1)) = 0.5
        _GrainScale ("Ink Grain Scale", Float) = 0.6
        _GrainStrength ("Ink Grain Strength", Range(0, 1)) = 0.35
        _Cracks ("Stone Cracks", Range(0, 1)) = 0
        _CrackScale ("Crack Scale", Float) = 1.2
        _EdgeLight ("Top Edge Light", Range(0, 1)) = 0.08
        _FormShade ("Form Shading (moonlight)", Range(0, 1)) = 0
        _FormLift ("Moonlit Form (light added on near-black ink)", Range(0, 0.3)) = 0
        _Relief ("Stone Relief (moonlit tops, shaded sides)", Range(0, 1.5)) = 0
        _VertexTint ("Vertex Tone (stones / mortar)", Range(0, 1)) = 0
        [Toggle(_GROUND_ON)] _Ground ("Ground Look (stone: washes, beds in relief, a moonlit lip, shade with depth)", Float) = 0
        _GroundAll ("Ground: on every mesh (1: plain blocks) or only where vertex alpha is 0 (terrain bodies)", Range(0, 1)) = 0
        _GroundScale ("Ground: pattern scale", Float) = 1
        _GroundBeds ("Ground: the stones' stretch on a face (x along, y across: long flat stones lie like beds)", Vector) = (0.75, 1.5, 0, 0)
        _GroundWash ("Ground: washes (broad lighter and darker patches)", Range(0, 1)) = 0.3
        _GroundEmboss ("Ground: the stones' relief (joints, lit and shaded rims)", Range(0, 1.5)) = 1
        _GroundBevel ("Ground: a stone's bevel (share of a stone)", Range(0.01, 0.3)) = 0.07
        _GroundGlint ("Ground: light added on the stones' lit rims", Range(0, 0.2)) = 0.05
        _GroundLip ("Ground: light added under the top edge", Range(0, 0.4)) = 0.05
        _GroundLipDepth ("Ground: the lip's depth (m)", Float) = 0.3
        _GroundLipTail ("Ground: the lip's long soft tail (share of the lip, six times as deep)", Range(0, 1)) = 0.4
        _GroundDeep ("Ground: shade with depth under the top", Range(0, 1)) = 0.4
        _GroundDeepDepth ("Ground: depth of the full shade (m)", Float) = 3
        _GroundTopY ("Ground: the top in the mesh's own space", Float) = 0
        _RimLight ("Rim Light", Range(0, 1)) = 0
        _RimColor ("Rim Color", Color) = (0.62, 0.62, 0.66, 1)
        _RimWidth ("Rim Width", Range(0.5, 8)) = 3
        _FootShade ("Darker Towards the Feet", Range(0, 1)) = 0
        _FootHeight ("Feet-to-Head Height (m)", Float) = 2
        _MistStrength ("Ground Mist Strength", Range(0, 2)) = 1
        [Toggle] _Wind ("Wind Sway", Float) = 0
        _WindWeight ("Wind Weight", Float) = 1
        [Toggle] _PinTop ("Pin Top (banners)", Float) = 0
        _InkStreaks ("Ink Streaks (the scarf's painted crimson: the hero's collar)", Range(0, 1)) = 0
        _StreakDeep ("Streak Deep", Color) = (0.17, 0.02, 0.02, 1)
        _StreakLight ("Streak Light", Color) = (0.55, 0.07, 0.06, 1)
        _StreakAlong ("Streaks Along (bark: furrows along its length, not strokes round it)", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [HideInInspector] _HitFlash ("Hit Flash (set by HitFlash)", Range(0, 1)) = 0
        [HideInInspector] _FlashColor ("Hit Flash Color", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "CVCommon.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        // The character's own texture (AI base meshes come painted): leather, buckles, folds and skin read inside the
        // ink, which still lays its grain, mist, rim and form light over it. Only materials with _ALBEDO_ON read it.
        TEXTURE2D(_AlbedoMap);
        SAMPLER(sampler_AlbedoMap);
        // The grain, baked (NoiseTextureBaker): five octaves of value noise spanning 32 lattice cells, tiling.
        TEXTURE2D(_CVNoise);
        SAMPLER(sampler_CVNoise);
        #define CV_NOISE_PERIOD 32.0
        // The cracks, baked too (NoiseTextureBaker.BakeCracks): the distance to the nearest crack, 64 cells across,
        // stored up to 0.5. Worked out per pixel (nine cells of Voronoi on a warped lattice) they were 3.3 ms of a
        // 16.6 ms frame on an integrated GPU.
        TEXTURE2D(_CVCracks);
        SAMPLER(sampler_CVCracks);
        #define CV_CRACK_PERIOD 64.0
        #define CV_CRACK_RANGE 0.5

        // (v0.226.0, TEMPORARY - the user: "dočasně vypni ve hře to obarvení na černo") 1: the characters drawn in their
        // own texture, plainly lit, not ink - to judge their models and moves. Set by CrimsonVeil.TrueColours.
        float _CV_TrueColour;

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _AlbedoMix;
            float _AlbedoGain;
            float _AlbedoInk;
            float _AlphaClip;
            float _Cutoff;
            float _GrainScale;
            float _GrainStrength;
            float _Cracks;
            float _CrackScale;
            float _EdgeLight;
            float _FormShade;
            float _FormLift;
            float _Relief;
            float _VertexTint;
            float _GroundAll;
            float _GroundScale;
            float4 _GroundBeds;
            float _GroundWash;
            float _GroundEmboss;
            float _GroundBevel;
            float _GroundGlint;
            float _GroundLip;
            float _GroundLipDepth;
            float _GroundLipTail;
            float _GroundDeep;
            float _GroundDeepDepth;
            float _GroundTopY;
            float _RimLight;
            half4 _RimColor;
            float _RimWidth;
            float _FootShade;
            float _FootHeight;
            float _MistStrength;
            float _Wind;
            float _WindWeight;
            float _PinTop;
            float _Cull;
            float _InkStreaks;
            half4 _StreakDeep;
            half4 _StreakLight;
            float _StreakAlong;
            float _HitFlash;
            half4 _FlashColor;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float2 uv2 : TEXCOORD1;
            float4 color : COLOR;
        };

        float3 DisplaceWS(Attributes v)
        {
            float3 ws = TransformObjectToWorld(v.positionOS.xyz);
            if (_Wind > 0.5)
            {
                float w = _PinTop > 0.5 ? (1.0 - v.uv2.y) : v.uv2.y;
                ws += CV_WindOffset(ws, w * w * _WindWeight);
            }
            return ws;
        }

        // Only the variant for cut-out shapes (maple leaves) has a clip() in it at all: a shader that may discard
        // keeps the GPU from rejecting hidden pixels before they are shaded, and with it every layer of ruins,
        // grass and stone behind another paid the full grain-and-crack cost (~1.9 ms a frame at 1080p).
        // CV_Fbm read instead of worked out (one texture read for ~20 hashes: the noise was 1.7 ms of a 4.5 ms frame)
        float FbmT(float2 p)
        {
            return SAMPLE_TEXTURE2D_LOD(_CVNoise, sampler_CVNoise, p * (1.0 / CV_NOISE_PERIOD), 0).r;
        }

        void ClipShape(float2 uv)
        {
            #if defined(_ALPHACLIP_ON)
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a - _Cutoff);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma shader_feature_local _ALPHACLIP_ON
            #pragma shader_feature_local _ALBEDO_ON
            #pragma shader_feature_local _GROUND_ON

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 tint : TEXCOORD4;
                float3 positionOS : TEXCOORD5;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = DisplaceWS(v);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.uv = v.uv;
                o.tint = v.color;
                o.positionOS = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                ClipShape(i.uv);
                float2 p = i.positionWS.xy * _GrainScale + i.positionWS.z * 0.37;
                float grain = FbmT(p) + 0.35 * FbmT(p * 6.0 + float2(11.3, 5.9));
                half3 col = _BaseColor.rgb * (1.0 + (grain - 0.65) * _GrainStrength * 2.0);
                #if defined(_ALBEDO_ON)
                    half3 albedo = SAMPLE_TEXTURE2D(_AlbedoMap, sampler_AlbedoMap, i.uv).rgb * _AlbedoGain;
                    half3 painted = albedo * (1.0 + (grain - 0.65) * _GrainStrength * 2.0);
                    // On the ink: the texture's light and shade only (folds, seams, buckles, bark) darken or lift the
                    // ink's own colour a little - its colours (the skin's brown, the stone's and bark's grey) would
                    // break the dark, almost silhouette look (the user, after the AI models came in)
                    half lum = dot(albedo, half3(0.299, 0.587, 0.114));
                    half3 inked = col * lerp(0.45, 1.8, saturate(lum * 1.6));
                    col = lerp(col, lerp(painted, inked, _AlbedoInk), _AlbedoMix);
                #endif
                // (v0.226.0, temporary) the characters as they are, in their own colours, plainly lit
                if (_CV_TrueColour > 0.5 && (_FormShade > 0.001 || _FormLift > 0.0001))
                {
                    half3 own = half3(0.55, 0.55, 0.57);
                    #if defined(_ALBEDO_ON)
                        own = SAMPLE_TEXTURE2D(_AlbedoMap, sampler_AlbedoMap, i.uv).rgb;
                    #endif
                    float3 nn = normalize(i.normalWS);
                    float3 sun = normalize(float3(0.35, 0.85, -0.6));
                    half lit = 0.35 + 0.75 * saturate(dot(nn, sun)) + 0.15 * saturate(-nn.z);
                    half3 c2 = own * lit * 1.5;
                    c2 = lerp(c2, _FlashColor.rgb, saturate(_HitFlash));
                    return half4(c2, 1);
                }
                // Per-vertex tone (masonry): each dressed stone its own shade, the mortar behind them darker.
                // Meshes without vertex colours read as white here, i.e. unchanged.
                col *= lerp(1.0, i.tint.rgb, _VertexTint);

                // The ground's stone (v0.252.0 - the user: the terrain's textures look flat, in the test room too):
                // broad lighter and darker washes, beds of rock in relief lit from the moon's side, a moonlit lip
                // under the top edge and shade falling with the depth under it. Only on meshes that flag themselves
                // (vertex alpha 0: a TerrainBlock's body - the props that wear the same material stay as they were)
                // or on every face of a plain block (_GroundAll: the test room's and the halls' cubes).
                half groundTone = 1.0, groundOn = 0.0;
                #if defined(_GROUND_ON)
                {
                    // (v0.258.0) vertex alpha 0: ground with the fitted stones; a half: ground that is one stone already
                    // (a brick and its bed, a stone standing proud of the rock) - the lip, the washes and the shade, no
                    // joints across it; 1: no ground, unless _GroundAll (a plain block has no vertex colours)
                    groundOn = saturate(_GroundAll + (1.0 - i.tint.a) * 2.0);
                    half fitted = saturate(abs(i.tint.a - 0.5) * 4.0 - 0.5);
                    float3 gn = abs(normalize(i.normalWS));
                    // the pattern lies in the face's own plane (a top read in x-y was streaks: its y does not change)
                    float2 face = gn.y > 0.7 ? i.positionWS.xz : (gn.x > 0.7 ? i.positionWS.zy : i.positionWS.xy);
                    float2 gq = face * _GroundScale;
                    float wash = FbmT(gq * 0.21 + float2(17.3, 4.1));
                    // Fitted stones: the baked cracks are the joints between them. A stone's face is level and its rim
                    // bevelled: the joints are read again a little towards the moon (up and to its side) - where the
                    // stone ends that way its rim is lit, where it begins it lies in its neighbour's shade.
                    // (First it was the grain read twice, a soft relief: in the test room that looked like water.)
                    float top = 1.0, bump = 0.0;
                    if (_GroundEmboss > 0.001)
                    {
                        // (a top's stones are even flags; a face's are long and flat, like beds of rock)
                        float2 cq = gq * (gn.y > 0.7 ? float2(1.0, 1.0) : _GroundBeds.xy) + float2(3.7, 1.9);
                        float2 toMoon = float2(0.38, 0.92) * _GroundBevel;
                        float e0 = SAMPLE_TEXTURE2D_LOD(_CVCracks, sampler_CVCracks, cq * (1.0 / CV_CRACK_PERIOD), 0).r * CV_CRACK_RANGE;
                        float e1 = SAMPLE_TEXTURE2D_LOD(_CVCracks, sampler_CVCracks, (cq + toMoon) * (1.0 / CV_CRACK_PERIOD), 0).r * CV_CRACK_RANGE;
                        top = smoothstep(0.0, _GroundBevel, e0);
                        bump = (top - smoothstep(0.0, _GroundBevel, e1)) * _GroundEmboss * fitted;
                        top = lerp(1.0, top, fitted);
                    }
                    float sy = length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21));
                    float under = max(0.0, (_GroundTopY - i.positionOS.y) * sy);
                    float deep = 1.0 - _GroundDeep * smoothstep(0.0, max(0.1, _GroundDeepDepth), under);
                    // (the lip's lower edge wanders with the stone; a top itself has none - _EdgeLight is its light)
                    float lip = exp(-under / max(0.02, _GroundLipDepth * (0.6 + 0.8 * wash)));
                    lip = (lip + _GroundLipTail * exp(-under / max(0.1, _GroundLipDepth * 6.0))) * (1.0 - gn.y);
                    float joint = (1.0 - top) * _GroundEmboss;
                    groundTone = (1.0 + (wash - 0.5) * 2.0 * _GroundWash) * (1.0 + bump * 0.5 - joint * 0.45) * deep;
                    groundTone = lerp(1.0, groundTone, groundOn);
                    col *= groundTone;
                    // (the light falls on stone, not on a flat face: its washes, joints and shaded rims cut into it;
                    // added, not multiplied - on near-black rock a multiply shows nothing)
                    float stone = saturate(0.55 + (wash - 0.5) * 1.4 + bump * 0.9 - joint * 0.6);
                    col += groundOn * deep * (lip * _GroundLip * (0.3 + stone) + max(bump, 0.0) * _GroundGlint) * half3(0.92, 0.94, 1.0);
                }
                #endif

                // The hero's collar painted like his scarf: broad strokes of deep and bright crimson running round the
                // neck (in the body's own space, so they stay on the cloth), not one flat red.
                if (_InkStreaks > 0.001)
                {
                    float3 q = i.positionOS;
                    float around = atan2(q.z, q.x);
                    // (v0.247.0) bark: the strokes run along what stands up (the Ent's roots), fine furrows side by side,
                    // as on its own trunk - not round it in bands
                    float2 broad = lerp(float2(1.3, 6.0), float2(4.0, 1.1), _StreakAlong);
                    float2 fine = lerp(float2(1.6, 26.0), float2(9.0, 2.4), _StreakAlong);
                    float warp = (CV_Fbm(float2(around * broad.x, q.y * broad.y)) - 0.5) * 1.2;
                    float s = CV_Fbm(float2(around * fine.x + warp, q.y * fine.y + warp * 2.0));
                    half3 ink = lerp(_StreakDeep.rgb, _BaseColor.rgb, smoothstep(0.3, 0.55, s));
                    ink = lerp(ink, _StreakLight.rgb, smoothstep(0.6, 0.85, s) * 0.85);
                    col = lerp(col, ink * (1.0 + (grain - 0.65) * _GrainStrength), _InkStreaks);
                }

                if (_Cracks > 0.001)
                {
                    float2 cp = i.positionWS.xy * _CrackScale + i.positionWS.z * 0.21;
                    float edge = SAMPLE_TEXTURE2D_LOD(_CVCracks, sampler_CVCracks, cp * (1.0 / CV_CRACK_PERIOD), 0).r * CV_CRACK_RANGE;
                    float crack = 1.0 - smoothstep(0.0, 0.06, edge);
                    // cracks read as lighter lines on dark stone and darker on light stone
                    // (not on the ground's stones: their joints are the cracks there)
                    col = lerp(col, col * 0.55 + 0.035, crack * _Cracks * (1.0 - groundOn));
                }

                // Only (near-)level tops get the edge light; chamfers and slopes are left to _Relief.
                float up = saturate(i.normalWS.y);
                col += up * up * up * up * _EdgeLight * groundTone;

                // Creatures: modelled by the moon (from above, slightly behind the camera), darker towards the
                // feet, and a pale rim along the outline so they never melt into a dark background.
                float3 n = normalize(i.normalWS);
                if (_FormShade > 0.001)
                {
                    float3 moon = normalize(float3(0.35, 0.85, -0.4));
                    float lit = saturate(dot(n, moon) * 0.5 + 0.5);
                    col *= lerp(1.0, lerp(0.55, 1.9, lit), _FormShade);
                }
                // The hero: still ink-black, but the moon catches the planes turned up towards it (shoulders, the
                // top of the head and arms, the folds of the tunic) - a few percent of cool grey, added rather than
                // multiplied (on near-black a multiply changes nothing), so the body reads as a 3D form.
                if (_FormLift > 0.0001)
                {
                    float3 moon = normalize(float3(0.35, 0.85, -0.4));
                    float lit = saturate(dot(n, moon));
                    float wrap = saturate(dot(n, moon) * 0.5 + 0.5);
                    col += _FormLift * (lit * lit * 0.8 + wrap * wrap * 0.2) * float3(0.82, 0.85, 0.95);
                }
                // Environment relief: faces towards the camera keep the layer's flat value; stone tops, ledges
                // and the upper sides of carved blocks catch the moon, undersides and left sides fall into shade,
                // so masonry joints, voussoirs and strata read inside the silhouette.
                if (_Relief > 0.001)
                {
                    float3 moon = normalize(float3(0.35, 0.85, -0.4));
                    float d = dot(n, moon) - dot(float3(0, 0, -1), moon);
                    col *= 1.0 + _Relief * (d > 0 ? d * 1.1 : d * 0.75);
                    col += _Relief * max(d, 0) * 0.07; // so carved tops still glint on near-black rock
                }
                if (_FootShade > 0.001)
                {
                    float h = saturate((i.positionWS.y - UNITY_MATRIX_M._m13) / max(0.1, _FootHeight));
                    col *= lerp(1.0, lerp(0.55, 1.15, h), _FootShade);
                }
                if (_RimLight > 0.001)
                {
                    float3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                    float rim = pow(saturate(1.0 - abs(dot(n, view))), _RimWidth);
                    col = lerp(col, _RimColor.rgb, rim * _RimLight);
                }
                // (the collar painted like the scarf takes no fog either: the scarf has none, and beside it the fog's
                // grey made the collar read as another cloth)
                col = lerp(MixFog(col, i.fogFactor), col, step(0.5, _InkStreaks));
                float mist = CV_GroundMistW(i.positionWS, _MistStrength, FbmT(CV_MistWobbleAt(i.positionWS)));
                col = lerp(col, _CV_MistColor.rgb, mist);
                // struck: the whole body flashes for a moment (pale for a foe, crimson for the hero) - over the mist,
                // so a hit far off still reads
                col = lerp(col, _FlashColor.rgb, saturate(_HitFlash));
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ALPHACLIP_ON

            struct V2F { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            V2F vert(Attributes v)
            {
                V2F o;
                o.positionCS = TransformWorldToHClip(DisplaceWS(v));
                o.uv = v.uv;
                return o;
            }

            half frag(V2F i) : SV_Target
            {
                ClipShape(i.uv);
                return 0;
            }
            ENDHLSL
        }
    }
}
