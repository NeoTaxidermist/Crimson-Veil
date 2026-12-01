// Drops and flecks of red ink flung off the scarf (veil_forms_v1: the concept's scarf scatters little drops and short
// comet-tailed flecks round its sheaf). Each is a quad: uv.x runs from the tail (0) to the head (1), uv.y across it.
// The shape is drawn here, not from a texture: a round head and a tail that thins to nothing behind it.
Shader "CrimsonVeil/InkDrop"
{
    Properties
    {
        _Deep ("Deep Ink (the head's heart)", Color) = (0.42, 0.0, 0.03, 1)
        _Mid ("Ink", Color) = (0.86, 0.02, 0.06, 1)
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

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Mid;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 shape : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                o.shape = v.uv2;   // x: the head's radius in the quad's length (a round drop ~0.5, a fleck ~0.15)
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = i.shape.x;
                float x = i.uv.x, y = i.uv.y * 2.0 - 1.0;   // y -1 .. 1 across
                // the head: a circle of radius r (in the quad's length) at the front; across, the quad is 2r wide
                float hx = 1.0 - r;
                float dHead = length(float2((x - hx) / r, y)) - 1.0;
                // the tail: thinning to a point at x = 0
                float tw = saturate(x / hx);
                float dTail = x < hx ? abs(y) - tw * tw : 1.0;
                float d = min(dHead, dTail);
                float aa = max(fwidth(d), 1e-4);
                float a = 1.0 - smoothstep(-aa, aa, d);
                // denser, deeper ink in the head, lighter where the tail thins
                float heart = saturate(1.0 - length(float2((x - hx) / r, y)));
                half3 col = lerp(_Mid.rgb, _Deep.rgb, heart * 0.7);
                col = lerp(col * 1.0, _Mid.rgb, saturate(1.0 - x / hx) * 0.5);
                a *= lerp(0.55, 1.0, smoothstep(0.0, hx, x));
                // thin ink is light ink: a dark drop fading out over the grey paper turned grey under the final grade
                // (InkGrade) - it fades into a light pink red instead, as a wash thins
                float shown = a * i.color.a;
                col = lerp(half3(1.0, 0.45, 0.48), col, smoothstep(0.25, 0.8, shown));
                return half4(col * i.color.rgb, shown);
            }
            ENDHLSL
        }
    }
}
