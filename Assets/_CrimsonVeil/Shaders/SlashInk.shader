// The crescent of a cut (SlashTrail): the way the blade swept, laid in red ink. uv.x runs along the arc (0 where the
// cut began, 1 where it ended), uv.y across it (0 its inner edge, 1 its outer, where the blade's point went).
// A translucent light wash over the whole sweep, deepening outwards into a dense stroke along the edge the point
// drew; brushed streaks run along the arc. Vertex alpha fades it; uv2.x is a seed so no two cuts are painted alike.
Shader "CrimsonVeil/SlashInk"
{
    Properties
    {
        _Deep ("Deep Ink (the edge's heart)", Color) = (0.3, 0.0, 0.02, 1)
        _Mid ("Ink", Color) = (0.82, 0.02, 0.05, 1)
        _Light ("Thin Wash", Color) = (1.0, 0.42, 0.45, 1)
        _Wash ("Wash Opacity", Range(0, 1)) = 0.5
        _Edge ("Edge Stroke Width (share of the depth)", Range(0.05, 0.6)) = 0.26
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CVCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Mid;
                half4 _Light;
                float _Wash;
                float _Edge;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 data : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                o.data = v.uv2;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float along = i.uv.x, across = saturate(i.uv.y);
                float seed = i.data.x * 13.7;
                // brushed streaks along the arc (stretched along it, varying across it)
                float streak = CV_Fbm(float2(along * 2.5 + seed, across * 9.0));
                float fine = CV_ValueNoise(float2(along * 6.0 - seed, across * 26.0));
                float grain = saturate(streak * 0.75 + fine * 0.35);
                // the outer edge: soft, a little ragged, never toothed
                float wobble = (CV_Fbm(float2(along * 4.0 + seed * 2.0, 3.1)) - 0.5) * 0.07;
                float outer = 1.0 - smoothstep(0.9, 1.0, across + wobble);
                // the inner edge melts away
                float inner = smoothstep(0.0, 0.45, across);
                // the dense stroke the point drew, along the outer edge
                float edge = smoothstep(1.0 - _Edge - 0.12, 1.0 - _Edge * 0.4, across + (grain - 0.5) * 0.12);
                float wash = _Wash * inner * lerp(0.55, 1.15, grain);
                float a = saturate(max(wash, edge * lerp(0.8, 1.0, grain))) * outer;
                // colour: a pale pink wash, deepening to crimson and then to the wine heart of the edge stroke
                half3 col = lerp(_Light.rgb, _Mid.rgb, smoothstep(0.15, 0.75, across));
                col = lerp(col, _Deep.rgb, edge * smoothstep(0.35, 0.85, grain) * 0.75);
                // thin ink is light ink (it must not turn grey under the grade as it fades)
                float shown = a * i.color.a;
                col = lerp(_Light.rgb, col, smoothstep(0.2, 0.7, shown));
                return half4(col * i.color.rgb, shown);
            }
            ENDHLSL
        }
    }
}
