// The crimson veil: painterly cloth with shades of red — dark wine edges, a glowing core,
// streaks flowing along the length, ragged soft edges and a tail that dissolves into smoke.
// uv.x = 0 at the neck → 1 at the tip, uv.y = 0..1 across the ribbon.
// uv2.x = hardness (0 cloth → 1 weapon), uv2.y = strand seed. Vertex colour = tint * alpha.
// Normal = the cloth's bright face (VeilRenderer.RibbonFace): with _Volume the side turned away from the camera is
// the dark wine reverse and a soft key light runs across the folds. (Its strands are painted back to front:
// VeilRenderer.PaintOrder.)
Shader "CrimsonVeil/Veil"
{
    Properties
    {
        _Deep ("Deep Colour", Color) = (0.28, 0.0, 0.02, 1)
        _Mid ("Mid Colour", Color) = (0.85, 0.02, 0.04, 1)
        _Glow ("Core Glow (HDR)", Color) = (1.8, 0.12, 0.1, 1)
        _FlowSpeed ("Flow Speed", Float) = 1.4
        _EdgeSoftness ("Edge Softness", Range(0.05, 1)) = 0.45
        _Erosion ("Tail Erosion", Range(0, 1)) = 0.75
        _Cloth ("Cloth Look (the scarf painted in red ink)", Range(0, 1)) = 0
        _WeaponInk ("Ink Look on Weapons", Range(0, 1)) = 1
        _WeaponTone ("A Weapon's Tone Against the Scarf (lit all over and solid, it stood brighter than the cloth's layers)", Range(0.4, 1)) = 0.74
        _WeaponHeat ("Heat in a Weapon's Core and Glint (it lifted the weapons a third brighter and pinker than the scarf)", Range(0, 1)) = 0.25
        _WeaponStroke ("Brush Strokes on Weapons (dry bristles, a sheaf of fine strands)", Range(0, 1)) = 0.3
        _ClothDeep ("Cloth Wine", Color) = (0.36, 0.0, 0.01, 1)
        _ClothMid ("Cloth Crimson", Color) = (0.8, 0.02, 0.03, 1)
        _ClothLight ("Cloth Light", Color) = (1.0, 0.04, 0.04, 1)
        _Volume ("Volume (two-sided cloth, light across its folds)", Range(0, 1)) = 0
        [Toggle] _SolidDepth ("Solid Cloth Writes Depth (strands crossing hide each other per pixel)", Float) = 0
        _BackShade ("Reverse Shade", Range(0, 1)) = 0.6
        _KeyLight ("Key Light Direction (towards the light)", Vector) = (-0.45, 0.8, -0.4, 0)
        _LightAmount ("Light Across the Folds", Range(0, 1)) = 0.45
        _Glint ("Glint on Weapons (their ridge and edges catch the light)", Range(0, 2)) = 0.9
        _InkWash ("Ink Wash (the loose scarf as translucent layered red ink: veil_forms_v1)", Range(0, 1)) = 0
        _WeaponWash ("Ink Wash on the Weapons too (veil_forms_v1 panels 2-6: a weapon of the same translucent ink)", Range(0, 1)) = 0
        _WeaponSolid ("Weapons as Solid Strokes (veil_forms_v1: crimson, a deep ridge, a bright rim, a crisp edge)", Range(0, 1)) = 0
        _WashDeep ("Wash Deep Ink", Color) = (0.2, 0.0, 0.006, 1)
        _WashMid ("Wash Crimson", Color) = (0.62, 0.004, 0.012, 1)
        _WashLight ("Wash Light", Color) = (0.9, 0.025, 0.035, 1)
        _WashDensity ("Wash Density", Range(0.2, 1.5)) = 1
        [NoScaleOffset] _StrokeTex ("Painted Ink Strokes (rows: wide wash, ribbon, hairline fibres; Art/Veil/VeilStroke.png)", 2D) = "white" {}
        _StrokeAmount ("Painted Strokes on the Loose Scarf", Range(0, 1)) = 0
        _StrokeFlow ("Painted Strokes Drift Along (per second)", Float) = 0.04
        _StrokeContrast ("Painted Strokes: Deeper Cores (power)", Range(1, 2)) = 1.35
        _StrokeWine ("Painted Strokes: the Darker Layers' Wine", Range(0.2, 1)) = 0.45
        _StrokeBright ("Painted Strokes: the Lighter Layers' Brightness", Range(0, 1)) = 0.35
        _StrokeHeart ("Painted Strokes: a Deeper Heart Mid-Scarf", Range(0, 0.6)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Cull Off

        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CVCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Mid;
                half4 _Glow;
                float _FlowSpeed;
                float _EdgeSoftness;
                float _Erosion;
                float _Cloth;
                float _WeaponInk;
                float _WeaponHeat;
                float _WeaponTone;
                float _WeaponStroke;
                half4 _ClothDeep;
                half4 _ClothMid;
                half4 _ClothLight;
                float _Volume;
                float _SolidDepth;
                float _BackShade;
                float4 _KeyLight;
                float _LightAmount;
                float _Glint;
                float _InkWash;
                float _WeaponWash;
                float _WeaponSolid;
                half4 _WashDeep;
                half4 _WashMid;
                half4 _WashLight;
                float _WashDensity;
                float _StrokeAmount;
                float _StrokeFlow;
                float _StrokeContrast;
                float _StrokeWine;
                float _StrokeBright;
                float _StrokeHeart;
            CBUFFER_END
            TEXTURE2D(_StrokeTex);
            SAMPLER(sampler_StrokeTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
                float2 uv3 : TEXCOORD2;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 data : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                float2 stroke : TEXCOORD4;   // the painted stroke's row and its repeats along the strand
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS, false);
                o.color = v.color;
                o.uv = v.uv;
                o.data = v.uv2;
                o.stroke = v.uv3;
                return o;
            }

            // How much of the ink wash a piece of the veil takes: all of it while loose (the flowing scarf keeps a little
            // hardness: taken as 1 - hard, it was never all wash), none once it is set into a weapon.
            float WashLoose(float hard) { return 1.0 - smoothstep(0.2, 0.6, saturate(hard)); }

            // ... and how much a weapon takes too (the concept's weapons are the same ink, not a glossy solid)
            float WashOf(float hard) { return max(WashLoose(hard), _WeaponWash); }

            // The cloth's shade from its real orientation (1 for a face turned to the camera): its reverse is deep wine,
            // and a soft key light runs across the bow of the cloth and its twists.
            // (glint: the light caught by a set weapon - the ridge of a blade, the round of a shaft)
            half VolumeShade(Varyings i, out half glint)
            {
                glint = 0.0;
                if (_Volume <= 0.0) return 1.0;
                float3 n = i.normalWS;
                float len2 = dot(n, n);
                if (len2 < 1e-6) return 1.0;
                n *= rsqrt(len2);
                float3 toCam = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float facing = dot(n, toCam);
                float face = smoothstep(-0.12, 0.12, facing);
                half shade = lerp(_BackShade, 1.0, face);
                n = facing < 0.0 ? -n : n;                  // the side we see is lit, front or reverse
                float3 key = normalize(_KeyLight.xyz);
                float lit = saturate(dot(n, key) * 0.5 + 0.5);
                float flat = saturate(dot(toCam, key) * 0.5 + 0.5);   // a face square to the camera keeps its colour
                float hard = saturate(i.data.x);
                // a set weapon is solid: the light models it more firmly than soft cloth
                shade *= 1.0 + _LightAmount * (1.0 + hard) * (lit - flat) * 1.6;
                float3 h = normalize(key + toCam);
                glint = pow(saturate(dot(n, h)), 18.0) * hard * _Glint * _Volume;
                shade *= lerp(0.92, 1.0, saturate(abs(facing) * 3.0));   // the cloth's edge, turned away, a shade deeper
                return lerp(1.0, shade, _Volume);
            }

            half4 Shade(Varyings i)
            {
                half glint;
                half3 vtint = i.color.rgb * lerp(1.0, VolumeShade(i, glint), 1.0 - _InkWash * WashOf(i.data.x));                float along = i.uv.x;
                float across = i.uv.y * 2.0 - 1.0;           // -1 .. 1
                float hard = saturate(i.data.x);
                float seed = i.data.y * 17.31;
                float t = _Time.y * _FlowSpeed;

                float loose = 1.0 - hard;
                float edge = 1.0 - abs(across);
                float core = pow(saturate(edge), 1.6);

                // Flame streaks: long stripes running along the cloth, their lateral position bent by a slow
                // domain warp so they ripple and lick like the tongues of a fire.
                float warp = (CV_Fbm(float2(along * 3.0 - t * 0.5, seed)) - 0.5) * 1.4;
                float stripeCoord = across * 1.7 + warp + seed;
                float stripes = CV_Fbm(float2(stripeCoord * 1.8, along * 1.4 - t * 0.8));
                float fine = CV_ValueNoise(float2(stripeCoord * 5.0, along * 2.5 - t * 1.3));
                float streak = saturate(stripes * 0.8 + fine * 0.3 + 0.12);

                // Ragged, flickering edges, stretched along the flow.
                float edgeNoise = CV_Fbm(float2(along * 6.0 - t * 0.9, seed + across * 0.4));
                // Even a hardened weapon keeps smoky, wandering edges — it is still the veil.
                float soft = lerp(_EdgeSoftness, 0.24, hard);
                float alpha = smoothstep(0.0, soft, edge - (edgeNoise - 0.5) * lerp(0.7, 0.34, hard));

                // Translucent gaps between the streaks: the flame is layered, you see one tongue through another.
                alpha *= lerp(1.0, lerp(0.75, 1.0, smoothstep(0.25, 0.65, streak)), loose * (1.0 - core * 0.6));

                // Tail dissolves into smoke; a weapon's tip smoulders away more subtly.
                // (the strand's end curl lives at along 0.75..0.9, so erosion only frays its very tip)
                float erode = smoothstep(lerp(0.8, 0.84, hard), 1.0, along + (streak - 0.5) * 0.3) * _Erosion * lerp(1.0, 0.15, hard); // weapons keep their ends (a bow ends in its lower limb)
                alpha *= 1.0 - erode;

                // Palette of a fire seen in red ink: near-black wine → deep crimson → red → hot bright red.
                half3 wine = _Deep.rgb * 0.55;
                half3 col = lerp(wine, _Deep.rgb, smoothstep(0.05, 0.3, streak));
                col = lerp(col, _Mid.rgb, smoothstep(0.28, 0.6, streak));
                col = lerp(col, _Glow.rgb, smoothstep(0.62, 0.95, streak) * (0.45 + core * 0.55));
                // Edges sink into darker wine, the body is lit from within.
                col *= lerp(0.7, 1.0, saturate(core * 1.4));
                // A weapon glows more evenly along its blade.
                col = lerp(col, lerp(_Mid.rgb, _Glow.rgb, core * 0.6 * (0.6 + streak * 0.6)), hard * 0.4);

                // The loose scarf as in the key art (_Cloth): a ribbon painted in red ink - saturated crimson with a
                // lighter sheen along it and darker wine where the layers of the wash overlap; firm dry-brush edges
                // (streaks running along the stroke), nearly opaque in the body, thinning to a translucent wash and
                // fine strokes in the curls at the end. No grey smoke. Weapons are the same ink, solid, with a little heat.
                float cloth = _Cloth * lerp(1.0, _WeaponInk, hard);
                if (cloth > 0.0)
                {
                    float brush = CV_ValueNoise(float2(across * 14.0 + seed * 3.0, along * 2.0 - t * 0.15));
                    float rag = CV_Fbm(float2(along * 7.0 - t * 0.3, seed + across * 0.3));
                    // loose: a clean, soft edge (its ragged bristles read as zigzags); a weapon keeps its rough brush edge
                    // (a weapon is the same cloth set solid: its brush strokes only hint, _WeaponStroke - at full
                    // strength the dry bristles hatched it into thin bright scribbles unlike the scarf)
                    float hs = hard * _WeaponStroke;
                    float clothAlpha = smoothstep(0.0, lerp(0.2, 0.12, hard), edge - (rag - 0.5) * lerp(0.1, 0.3, hs) - (brush - 0.5) * lerp(0.04, 0.25, hs) * (1.0 - core));
                    // the wash: opaque body, translucent overlapping layers towards the curls
                    // the sheet: opaque crimson at the neck, ~70 % through the middle, a translucent pink-red wash in
                    // the whorls
                    // (the key art: a solid flame body, thinning only into its smoke curls)
                    float wash = lerp(lerp(1.0, 0.92, smoothstep(0.55, 0.92, along)), 1.0, hard);  // a weapon is solid ink
                    // (a weapon's body is solid: thin between its streaks, the grey behind it showed through as pink)
                    clothAlpha *= wash * lerp(lerp(0.82, 1.0, smoothstep(0.3, 0.6, streak)), 1.0, hard);
                    clothAlpha *= 1.0 - smoothstep(0.86, 0.9, along + (rag - 0.5) * 0.1);   // stroke ends in a point
                    // dry brush: the bristles leave streaks along the stroke - at its edges and all over the thin,
                    // fast strokes of the curls
                    float dry = CV_ValueNoise(float2(across * 9.0 + seed * 5.0, along * 2.0 + seed));
                    clothAlpha *= lerp(1.0, smoothstep(0.15, 0.45, dry), saturate(pow(1.0 - core, 2.0) * 0.6 + smoothstep(0.6, 0.88, along) * 0.25) * hs);   // (no bristle streaks on the loose cloth: stacked, they read as stripes)
                    float sheen = CV_Fbm(float2(across * lerp(1.5, 2.4, hard) + warp * 0.5 + seed, along * 1.5 - t * 0.25));
                    // the sheet's scarf is a sheaf of fine strands running along it: thin darker and brighter
                    // streaks, a little translucent between them
                    float strands = CV_ValueNoise(float2(across * 13.0 + warp * 1.2 + seed * 2.0, along * 0.9 - t * 0.2));
                    float strands2 = CV_ValueNoise(float2(across * 27.0 + warp * 2.0 + seed * 5.0, along * 1.6 - t * 0.3));
                    float sheaf = strands * 0.65 + strands2 * 0.35;
                    // loose: broad strokes of darker crimson through a bright body (the key art), barely a hair of the
                    // sheaf; set into a weapon: the sheaf of fine strands
                    sheen = lerp(saturate(sheen * 1.05 - 0.02), saturate(sheen * 0.6 + sheaf * 0.55 - 0.08), hs);
                    clothAlpha *= lerp(1.0, lerp(0.78, 1.0, smoothstep(0.25, 0.6, sheaf)), hs);
                    // (a weapon is the scarf's own crimson: the same wine and crimson strokes, as many of them - with
                    // lower thresholds and all its heat it stood a third brighter than the scarf, and pink)
                    half3 cc = lerp(_ClothDeep.rgb, _ClothMid.rgb, smoothstep(0.32, 0.56, sheen));   // darker crimson strokes
                    cc = lerp(cc, _ClothLight.rgb * 1.15, smoothstep(0.58, 0.82, sheen) * (0.5 + core * 0.5) * lerp(1.0, _WeaponHeat, hard));   // and hot bright ones
                    cc *= lerp(lerp(0.93, 0.72, hard), 1.0, smoothstep(0.0, 0.3, edge));   // a weapon's edges a shade deeper (the loose cloth's layers stacked them into stripes)
                    col = lerp(col, cc, cloth);
                    // a weapon's ink still smoulders: a little heat in its core
                    col += _ClothLight.rgb * (0.3 * _WeaponHeat * hard * core) * cloth;
                    alpha = lerp(alpha, clothAlpha, cloth);
                }

                // On the cloth the vertex shade (the ribbon's dark reverse, the darker layers) blends towards the deep
                // wine instead of darkening to black, and a thin wash turns a lighter, clear red - watercolour on
                // paper, never grey.
                float clothV = _Cloth * lerp(1.0, _WeaponInk, hard);
                float shadeV = saturate(max(vtint.r, max(vtint.g, vtint.b)));
                half3 clothCol = lerp(_ClothDeep.rgb, col, smoothstep(0.25, 1.0, shadeV));
                // a thin wash is clear bright red (pink on the paper), never a dark shade seen through
                // (a weapon's thin places - between the strands of its sheaf, at its brushed edge - stay crimson)
                clothCol = lerp(lerp(_ClothLight.rgb, _ClothMid.rgb, hard * (1.0 - _WeaponHeat)), clothCol, smoothstep(0.3, 0.85, alpha * i.color.a));
                col = lerp(col * vtint, clothCol * max(1.0, vtint.r), clothV);
                // the ribbon is painted, not smoke: the layers' soft vertex alpha is lifted on the cloth
                float va = lerp(i.color.a, saturate(i.color.a * 1.6), clothV);
                float outA = saturate(alpha * va);
                // where the dark reverse or a dense dark layer shows it is thick ink: opaque, so it reads as deep
                // wine and never as a grey veil over the background
                float darkInk = (1.0 - smoothstep(0.3, 1.0, shadeV)) * clothV * (1.0 - smoothstep(0.3, 0.55, along));
                outA = lerp(outA, saturate(outA * 2.2), darkInk);
                // (a weapon is the scarf's own crimson, not a brighter red beside it)
                col *= lerp(1.0, _WeaponTone, hard * clothV);
                // a red sheen, a touch of white at its heart (a quarter of it white, it paled the whole weapon)
                col += _ClothLight.rgb * glint * lerp(0.45, 0.8, _WeaponHeat) + glint * 0.25 * _WeaponHeat;

                // The ink wash (veil_forms_v1, the key art): the loose scarf is translucent red ink brushed in water - no
                // light or sheen on it, flat; each layer a thin wash with its ink pooled a little at its rim, darker and
                // denser along long strokes, and where layers overlap the ink deepens on its own (alpha over alpha).
                float wash = _InkWash * WashOf(hard);                if (wash > 0.0)
                {
                    float dens = CV_Fbm(float2(across * 2.2 + warp * 0.6 + seed, along * 1.3 - t * 0.2));
                    float fib = CV_ValueNoise(float2(across * 16.0 + warp * 1.5 + seed * 3.0, along * 0.9 - t * 0.2));
                    float wrag = CV_Fbm(float2(along * 8.0 - t * 0.35, seed * 2.0 + across * 0.3));
                    // A strand a pixel or two wide on screen (a hairline stroke) is drawn as one even line: its few pixels
                    // fell at random across the painted stroke's fibres and its soft edges, and it broke into dots and
                    // dashes (the user saw dotted hairlines).
                    float hair = 1.0 - smoothstep(1.5, 5.0, 1.0 / max(fwidth(i.uv.y), 1e-4));
                    float e = lerp(edge - (wrag - 0.5) * 0.18, 1.0, hair);
                    float body = smoothstep(0.0, 0.6, e);
                    // (dense: the final grade (InkGrade) greys every pixel whose red does not dominate, and a thin dark
                    // wash over the grey paper is such a pixel - the wash's translucency lives in its soft edges and in
                    // lighter, pinker ink, not in a thin body)
                    float wa = body * lerp(0.86, 1.0, smoothstep(0.25, 0.78, dens));
                    wa *= lerp(0.9, 1.0, fib);
                    // the brush's fibres: fine darker lines running along the stroke
                    float fs = CV_ValueNoise(float2(across * 26.0 + warp * 2.0 + seed * 7.0, along * 0.7 - t * 0.15)) * 0.6
                             + CV_ValueNoise(float2(across * 55.0 + warp * 3.0 + seed * 11.0, along * 1.1 - t * 0.2)) * 0.4;
                    wa *= lerp(1.3, 1.0, smoothstep(0.0, 0.3, along));                          // dense at the neck's wrap
                    wa *= 1.0 - 0.9 * smoothstep(0.78, 1.0, along + (dens - 0.5) * 0.25);       // thins out in its whorls
                    wa = saturate(wa * _WashDensity * saturate(i.color.a * 1.25));
                    // the layer's own tint: below 1 a deeper ink, above 1 a lighter one
                    float lum = dot(i.color.rgb, half3(0.34, 0.33, 0.33));
                    // a stroke's middle holds the most ink: deeper crimson down its core, the bright red to its sides
                    half3 wc = lerp(_WashDeep.rgb, _WashMid.rgb, smoothstep(0.2, 0.8, dens * 0.55 + (1.0 - core) * 0.45));
                    // the darker layers (the wine under-layer, a tint below 1) a deeper ink
                    wc = lerp(_WashDeep.rgb, wc, 0.35 + 0.65 * smoothstep(0.8, 1.0, lum));
                    wc = lerp(wc, _WashLight.rgb, saturate((lum - 1.0) * 2.5) * (0.4 + fib * 0.6));
                    wc = lerp(wc, _WashDeep.rgb, smoothstep(0.6, 0.9, fs) * 0.3);               // darker fibres
                    wc = lerp(wc, _WashLight.rgb, (1.0 - smoothstep(0.0, 0.7, e)) * 0.75);     // lighter, pinker edges
                    // thin ink is light ink: a dark wash seen half through over the grey paper lost its red to the
                    // grade and read as grey lines (watercolour: the thinner the wash, the paler and pinker)
                    // (a deep ink needs all its density: at 0.85 over the paper it already read half grey)
                    half3 thin = lerp(_WashLight.rgb, _WashMid.rgb, smoothstep(0.45, 0.85, wa));
                    wc = lerp(thin, wc, smoothstep(0.85, 0.98, wa));
                    // The painted strokes (Art/Veil/VeilStroke.png, painted from the concept): each strand is drawn with
                    // a real brush stroke of layered ink - its row picked by the strand's width, repeated along it and
                    // drifting slowly down the scarf as the ink flows.
                    if (_StrokeAmount > 0.0)
                    {
                        float reps = max(i.stroke.y, 1.0);
                        float2 suv = float2(i.uv.x / 0.9 * reps + seed * 0.37 - _Time.y * _StrokeFlow,
                                            (i.stroke.x + 0.03 + saturate(i.uv.y) * 0.94) / 3.0);
                        // (the painted stroke doesn't tile: repeated as it is, its edges jumped where it began again - a
                        // straight cut across the band, one of the user's "strange breaks"; mirrored, its waves folded
                        // into V notches. So two copies half a repeat apart are blended, each faded out where it begins
                        // again; sampled with the unwrapped coordinate's gradients, so the wrap leaves no mip seam.)
                        float2 sdx = ddx(suv), sdy = ddy(suv);
                        // (a hairline takes the stroke's row as a whole - its mean ink - not one fibre of it)
                        sdx = lerp(sdx, max(abs(sdx), 0.31), hair);
                        sdy = lerp(sdy, max(abs(sdy), 0.31), hair);
                        float twin = smoothstep(0.55, 0.95, abs(frac(suv.x) * 2.0 - 1.0));
                        half4 sk = lerp(SAMPLE_TEXTURE2D_GRAD(_StrokeTex, sampler_StrokeTex, float2(frac(suv.x), suv.y), sdx, sdy),
                                        SAMPLE_TEXTURE2D_GRAD(_StrokeTex, sampler_StrokeTex, float2(frac(suv.x + 0.5), suv.y), sdx, sdy), twin);
                        float sa = sk.a * saturate(i.color.a * 1.25) * _WashDensity;
                        sa = lerp(sa, max(sa, 0.8 * saturate(i.color.a * 1.25) * _WashDensity), hair);
                        sa *= 1.0 - smoothstep(0.8, 1.0, along + (dens - 0.5) * 0.15);         // thins out at its tip
                        // Shades as the concept paints them (the user: "add better shades"): the painted stroke's own
                        // dark cores deepened, the darker layers (the wine under-layer) a deep wine, the lighter ones a
                        // brighter crimson, and the heart of the mass - the middle of the scarf - a shade deeper than its
                        // neck and its whorls.
                        half3 sc = pow(max(sk.rgb, 1e-4), _StrokeContrast);
                        sc *= lerp(_StrokeWine, 1.0, smoothstep(0.84, 0.97, lum));
                        sc = lerp(sc, _WashLight.rgb, saturate((lum - 1.02) * 6.0) * _StrokeBright);
                        float heart = exp(-pow((along - 0.45) / 0.24, 2.0));
                        sc *= 1.0 - _StrokeHeart * heart;
                        // (a deep ink keeps its density: thinned, it read grey over the paper - InkGrade)
                        sa = max(sa, sa * (1.0 + 0.6 * (1.0 - smoothstep(0.84, 0.97, lum))));
                        // thin ink is light ink here too: the stroke's thin, dark fringes read as a grey rim over the
                        // paper (InkGrade) - where it thins out it turns a light translucent red, as the concept's washes
                        sc = lerp(_WashLight.rgb * float3(1.0, 1.6, 1.6), sc, smoothstep(0.3, 0.8, saturate(sa)));
                        wc = lerp(wc, sc, _StrokeAmount);
                        wa = lerp(wa, saturate(sa), _StrokeAmount);
                    }
                    // (a weapon is dense ink: the concept's weapons are bold saturated strokes - washed as thin as the
                // loose scarf they read as pale ghosts of themselves)
                wa = lerp(wa, saturate(wa * 2.2), smoothstep(0.3, 0.7, hard));
                    wc = lerp(wc, wc * 0.85, smoothstep(0.3, 0.7, hard) * smoothstep(0.4, 1.0, edge));
                    // A weapon as the concept paints it: one bold stroke of saturated crimson, its ridge a fine deep
                    // line down its middle, its rim a bright light red, its edge crisp - not the brush's fibres (with
                    // them the blade read as a fuzzy feather).
                    float solid = smoothstep(0.3, 0.7, hard) * _WeaponSolid;
                    if (solid > 0.0)
                    {
                        float aa = max(fwidth(edge), 1e-4);
                        // (its colour keeps the layered strokes of the ink - flat, a blade read as plastic and the whip
                        // as a tube; the concept's weapons are strokes laid over strokes)
                        // (a stroke only a few pixels wide - a flame - is one even crimson line: given a ridge and a
                        // rim, it was all rim, and the faded flames laid a pale pink haze over the blade)
                        float broad = smoothstep(5.0, 14.0, 1.0 / max(fwidth(i.uv.y), 1e-4));
                        // (its own saturated crimson, not the wash's colour: through the wash a broad blade and the
                        // spearhead came out a pale pink)
                        half3 bc = lerp(_WashMid.rgb * 1.05, _WashDeep.rgb * 1.2, lerp(0.3, 0.2, broad));
                        bc = lerp(bc, _WashDeep.rgb * 1.3, smoothstep(0.62, 0.97, edge) * 0.6 * broad);   // the ridge
                        // strokes laid over strokes: long darker lines running along it (the concept's whip is a band
                        // of them, its blade streaked by them), and a few lighter
                        float lay = CV_ValueNoise(float2(across * 13.0 + seed * 5.0, along * 0.5 - t * 0.08));
                        bc = lerp(bc, _WashDeep.rgb * 1.05, smoothstep(0.5, 0.8, lay) * 0.7 * broad);
                        bc = lerp(bc, _WashLight.rgb * 1.1, (1.0 - smoothstep(0.1, 0.3, lay)) * 0.2 * broad);
                        bc = lerp(bc, _WashLight.rgb * 1.2, (1.0 - smoothstep(0.0, 0.25, edge)) * 0.45 * broad);   // the bright rim
                        // a stroke laid over the weapon keeps its own tint (VeilWeaponInk.Layer: below 1 a deeper
                        // crimson) - solid, every stroke came out one colour and the layers vanished
                        bc = lerp(bc, _WashDeep.rgb * 0.85, saturate((0.95 - lum) * 4.0) * 0.8);
                        // (a fading flame thins out, it does not pale: its alpha straight from its own)
                        float ba = max(wa, smoothstep(0.0, aa * 1.6, edge) * lerp(saturate(i.color.a), saturate(i.color.a * 2.5), broad) * 0.94);   // (a weapon is dense ink: its braided layers at their own light alpha left the blade a pale pink by the hilt)
                        wc = lerp(wc, bc, solid);
                        wa = lerp(wa, ba, solid);
                    }
                    // (all wash: the cloth's own colour and alpha are not blended in at all - a NaN in them, times 0,
                    // still turned the wash grey)
                    col = wash >= 0.999 ? wc : lerp(col, wc, wash);
                    outA = wash >= 0.999 ? wa : lerp(outA, wa, wash);
                }
                return half4(col, outA);
            }
        ENDHLSL

        // The scarf's cloth is solid ink: the solid body of every strand writes its depth first, so where two strands
        // cross the nearer hides the other pixel by pixel - no seam where the painted order (VeilRenderer.PaintOrder)
        // of two pieces flips. Only the solid body: a soft edge writing depth hid what lay behind it and the background
        // showed through it in pale holes. (The smoke threads stay a wash: no depth.)
        Pass
        {
            Name "VeilDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragDepth
            half4 fragDepth(Varyings i) : SV_Target
            {
                half4 c = Shade(i);
                // (the ink wash is not solid cloth: its layers show through each other, no depth - written, it cut the
                // layers behind into jagged steps)
                clip(c.a * _SolidDepth * (1.0 - _InkWash * WashLoose(i.data.x)) - 0.9);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { return Shade(i); }
            ENDHLSL
        }
    }
}
