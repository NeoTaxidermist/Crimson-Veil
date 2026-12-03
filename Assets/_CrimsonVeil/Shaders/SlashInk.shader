// The crescents of a cut (SlashTrail): thin brush strokes of red ink along the way the blade swept. uv.x runs along
// a stroke (0 where it begins, 1 where it ends), uv.y across it (0 its inner edge, 1 its outer). Brushed streaks run
// along it. Vertex alpha fades it; uv2.x is a seed so no two strokes are painted alike.
Shader "CrimsonVeil/SlashInk"
{
    Properties
    {
        _Deep ("Deep Ink (the edge's heart)", Color) = (0.3, 0.0, 0.02, 1)
        _Mid ("Ink", Color) = (0.82, 0.02, 0.05, 1)
        _Light ("Thin Wash", Color) = (1.0, 0.42, 0.45, 1)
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
                // One thin brush stroke across the band: soft at both edges (a little ragged, never toothed), the
                // outer edge - where the blade went - crisper and denser than the inner, which trails off as a dry
                // brush does. (v0.195.0: a broad wash with a stroke along its edge; the user: "srpek ztenčit".)
                float wobble = (CV_Fbm(float2(along * 4.0 + seed * 2.0, 3.1)) - 0.5) * 0.12;
                float outer = 1.0 - smoothstep(0.82, 1.0, across + wobble);
                float inner = smoothstep(0.0, 0.55, across - wobble * 0.5);
                float dry = smoothstep(0.25, 0.6, grain + across * 0.35);   // the dry brush breaks up on its inner side
                float a = saturate(outer * inner * lerp(0.55, 1.0, dry));
                // colour: crimson, its heart a deep wine along the outer middle, pale where the ink runs thin
                float heart = smoothstep(0.45, 0.8, across) * (1.0 - smoothstep(0.85, 1.0, across));
                half3 col = lerp(_Light.rgb, _Mid.rgb, smoothstep(0.1, 0.6, across));
                col = lerp(col, _Deep.rgb, heart * smoothstep(0.3, 0.8, grain) * 0.7);
                // thin ink is light ink (it must not turn grey under the grade as it fades)
                float shown = a * i.color.a;
                col = lerp(_Light.rgb, col, smoothstep(0.2, 0.7, shown));
                return half4(col * i.color.rgb, shown);
            }
            ENDHLSL
        }
    }
}
