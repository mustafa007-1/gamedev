// Hivewreck/UI Subsurface
//
// A uGUI shader that makes a flat UI rectangle read as a slab of translucent wax, ice
// or alabaster. Everything is analytic and per-pixel: one rounded-rectangle distance
// field gives the shape, the thickness and the bevel normal, so there is no raytracing
// and at most two texture samples (sprite + optional thickness map).
//
// The UISubsurfaceElement component feeds per-element data through the vertex stream.
// The Unity 2020.1 canvas keeps only the first two components of every UV channel
// (checked in a batch-mode render: z and w arrive as 0), so every slot is a pair:
//   uv0.xy = (x 0..1, y 0..1) across the quad, halo margin included
//   uv1.xy = (width, height) in canvas units
//   uv2.xy = (hover 0..1, press 0..1)
//   uv3.xy = (selected 0..1, disabled 0..1)
// uv0 is overwritten, so a sprite is mapped over the whole shape (no atlas sub-rect).
// The setup tool clears the sprite: the shader draws the shape itself.
// Corner radius and halo margin are per-material (_CornerRadius, _HaloPx).
// The canvas must have Additional Shader Channels TexCoord1, TexCoord2 and TexCoord3
// enabled (the component does this for you).
//
// Lighting model, in order:
//   1. Thickness   : distance inside the edge, so the centre is dense and the rim is thin.
//   2. Bevel normal: quarter-round profile across the bevel band, from the SDF gradient.
//   3. Diffuse     : per-channel wrap lighting, a cheap stand-in for a pre-integrated
//                    SSS lookup table. Channels with a stronger scatter tint wrap further
//                    past the terminator, which is what makes the shadow side bleed colour.
//   4. Transmission: DICE-style fast translucency from a back light, scaled by thinness.
//   5. Specular    : one broad, low-exponent lobe plus a grazing sheen, no hard hotspot.
//   6. Rim         : light caught on the bevel, stronger on the side facing the light.
//   7. States      : hover lifts transmission and an outer halo, press compresses and
//                    inverts the bevel, selected draws a focus ring, disabled goes flat.
//
// Works on Screen Space Overlay, Screen Space Camera and World Space canvases under URP
// (uGUI draws through its own path, like the built-in UI/Default shader).
Shader "Hivewreck/UI Subsurface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        [Header(Palette)]
        _BaseColor ("Base Albedo (dense core)", Color) = (0.976, 0.839, 0.627, 1)
        _ScatterColor ("Subsurface Scatter Tint", Color) = (1.0, 0.549, 0.259, 1)
        _RimColor ("Rim Light", Color) = (1.0, 0.910, 0.722, 1)
        _InkColor ("Ink (reference only, set on the Text)", Color) = (0.169, 0.086, 0.220, 1)

        [Header(Shape and Thickness)]
        _CornerRadius ("Corner Radius (canvas units)", Range(0, 64)) = 9
        _HaloPx ("Hover Halo Margin (canvas units)", Range(0, 32)) = 7
        _BevelPx ("Bevel Width (px)", Range(1, 64)) = 10
        _BevelStrength ("Bevel Normal Strength", Range(0, 3)) = 1.2
        _ThicknessPx ("Distance To Full Density (px)", Range(1, 128)) = 22
        _ThicknessMap ("Thickness Map (R, optional)", 2D) = "white" {}
        _ThicknessMapStrength ("Thickness Map Strength", Range(0, 1)) = 0
        _CoreAlpha ("Core Opacity", Range(0, 1)) = 0.97
        _EdgeAlpha ("Edge Opacity", Range(0, 1)) = 0.74
        _SpriteDetail ("Sprite RGB Detail", Range(0, 1)) = 0

        [Header(Lighting)]
        _LightDir ("Light Direction (xy screen, z toward viewer)", Vector) = (-0.45, 0.6, 0.66, 0)
        _Ambient ("Ambient", Range(0, 1)) = 0.38
        _Wrap ("Scatter Wrap", Range(0, 1)) = 0.55
        _ScatterEdge ("Scatter Bleed At Edges", Range(0, 1)) = 0.55

        [Header(Transmission)]
        _TransmissionStrength ("Transmission", Range(0, 2)) = 0.45
        _TransmissionPower ("Transmission Falloff", Range(0.5, 8)) = 2.2
        _TransmissionDistortion ("Normal Distortion", Range(0, 1)) = 0.35
        _HoverTransmission ("Extra Transmission On Hover", Range(0, 2)) = 0.7
        _HaloStrength ("Hover Halo", Range(0, 1)) = 0.55

        [Header(Specular)]
        _SpecStrength ("Soft Specular", Range(0, 1)) = 0.16
        _SpecPower ("Specular Exponent (low = velvety)", Range(2, 64)) = 10
        _SheenStrength ("Grazing Sheen", Range(0, 1)) = 0.22

        [Header(Rim and Focus)]
        _RimStrength ("Rim", Range(0, 2)) = 0.7
        _RimPower ("Rim Falloff", Range(0.5, 8)) = 2.5
        _FocusRingPx ("Focus Ring Width (px)", Range(0.5, 6)) = 2
        _FocusInsetPx ("Focus Ring Inset (px)", Range(0, 12)) = 3

        [Header(Press and Disabled)]
        _PressDepth ("Press Thickness Loss", Range(0, 1)) = 0.35
        _PressInvert ("Press Bevel Inversion", Range(0, 1)) = 0.6
        _DisabledDesaturate ("Disabled Desaturation", Range(0, 1)) = 0.85
        _DisabledAlpha ("Disabled Opacity", Range(0, 1)) = 0.62

        // uGUI masking support, same block as UI/Default.
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 local    : TEXCOORD0; // x01, y01 across the expanded quad
                float2 size     : TEXCOORD1; // width, height
                float2 pointer  : TEXCOORD2; // hover, press
                float2 focus    : TEXCOORD3; // selected, disabled
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float4 worldPosition : TEXCOORD1;
                float4 state         : TEXCOORD2; // hover, press, selected, disabled
                float4 sizeLocal     : TEXCOORD3; // width, height, x01, y01
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            fixed4 _Color;

            fixed4 _BaseColor, _ScatterColor, _RimColor;
            sampler2D _ThicknessMap;
            float _CornerRadius, _HaloPx;
            float _BevelPx, _BevelStrength, _ThicknessPx, _ThicknessMapStrength;
            float _CoreAlpha, _EdgeAlpha, _SpriteDetail;
            float4 _LightDir;
            float _Ambient, _Wrap, _ScatterEdge;
            float _TransmissionStrength, _TransmissionPower, _TransmissionDistortion;
            float _HoverTransmission, _HaloStrength;
            float _SpecStrength, _SpecPower, _SheenStrength;
            float _RimStrength, _RimPower, _FocusRingPx, _FocusInsetPx;
            float _PressDepth, _PressInvert, _DisabledDesaturate, _DisabledAlpha;

            static const float HALF_PI = 1.5707963;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(o.worldPosition);
                o.color = v.color * _Color;
                o.state = float4(v.pointer, v.focus);
                o.sizeLocal = float4(v.size, v.local);
                return o;
            }

            // Signed distance to a rounded rectangle centred on the origin (negative inside).
            float RoundedRectSdf(float2 p, float2 halfSize, float radius, out float2 gradient)
            {
                float2 q = abs(p) - (halfSize - radius);
                float2 outer = max(q, 0.0);
                float outerLen = length(outer);
                // Inside the straight part the nearest edge is along the larger q axis.
                float2 inner = (q.x > q.y) ? float2(1.0, 0.0) : float2(0.0, 1.0);
                float2 dir = (outerLen > 1e-4) ? outer / outerLen : inner;
                float2 signP = float2(p.x < 0.0 ? -1.0 : 1.0, p.y < 0.0 ? -1.0 : 1.0);
                gradient = dir * signP; // points outward
                return outerLen + min(max(q.x, q.y), 0.0) - radius;
            }

            float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 size = max(IN.sizeLocal.xy, 1.0);
                float2 local = IN.sizeLocal.zw;
                float hover = IN.state.x;
                float press = IN.state.y;
                float selected = IN.state.z;
                float disabled = IN.state.w;
                float halo = _HaloPx;
                float live = 1.0 - disabled;

                // Local pixel position, centred, with the halo margin removed.
                float2 quadSize = size + 2.0 * halo;
                float2 p = (local - 0.5) * quadSize;
                float radius = min(_CornerRadius, 0.5 * min(size.x, size.y));
                float2 g;
                float d = RoundedRectSdf(p, 0.5 * size, radius, g);

                float aa = max(fwidth(d), 1e-3);
                float coverage = saturate(0.5 - d / aa);
                float depth = max(-d, 0.0);

                // 1. Thickness: thin at the rim, dense in the middle; pressing squeezes it.
                float2 shapeUV = p / size + 0.5;
                float mapT = tex2D(_ThicknessMap, shapeUV).r;
                float thickness = saturate(depth / _ThicknessPx);
                thickness = thickness * thickness * (3.0 - 2.0 * thickness);
                thickness *= lerp(1.0, mapT, _ThicknessMapStrength);
                thickness *= 1.0 - _PressDepth * press;
                float thin = 1.0 - thickness;

                // 2. Bevel normal: quarter-round profile, inverted (concave) when pressed.
                float bevel = saturate(depth / _BevelPx);
                float slope = cos(bevel * HALF_PI);
                float bevelSign = lerp(1.0, -_PressInvert, press);
                float3 n = normalize(float3(g * slope * _BevelStrength * bevelSign, 1.0));

                float3 L = normalize(_LightDir.xyz);
                float3 V = float3(0.0, 0.0, 1.0);
                float NdotL = dot(n, L);

                // 3. Per-channel wrap diffuse (LUT stand-in). Channels with more scatter tint
                //    wrap further, so the shaded side of the bevel bleeds the scatter colour.
                float3 wrap = _Wrap * (0.35 + 0.65 * _ScatterColor.rgb);
                float3 diffuse = saturate((NdotL + wrap) / (1.0 + wrap));
                diffuse = _Ambient + (1.0 - _Ambient) * diffuse;

                // Albedo: dense core colour, shifting toward the scatter tint where it is thin.
                fixed4 tex = tex2D(_MainTex, TRANSFORM_TEX(shapeUV, _MainTex)) + _TextureSampleAdd;
                float3 albedo = _BaseColor.rgb * IN.color.rgb;
                albedo *= lerp(float3(1.0, 1.0, 1.0), tex.rgb, _SpriteDetail);
                albedo = lerp(albedo, _ScatterColor.rgb, thin * _ScatterEdge);

                float3 color = albedo * diffuse;

                // 4. Transmission: light from behind the slab, strongest where it is thin.
                float3 backLight = normalize(float3(-L.xy * 0.35, -1.0));
                float3 H = normalize(backLight + n * _TransmissionDistortion);
                float through = saturate(dot(V, -H));
                float transAmount = (_TransmissionStrength + _HoverTransmission * hover) * live;
                float transmission = pow(thin, _TransmissionPower) * through * transAmount;
                color += _ScatterColor.rgb * transmission;

                // 5. Soft specular: one broad lobe plus grazing sheen on the bevel.
                float3 halfVec = normalize(L + V);
                float spec = pow(saturate(dot(n, halfVec)), _SpecPower) * _SpecStrength;
                float sheen = pow(1.0 - saturate(n.z), 1.5) * _SheenStrength;
                color += (spec + sheen) * _RimColor.rgb * live * (1.0 - 0.5 * press);

                // 6. Rim: light caught on the bevel, brighter on the side facing the light.
                float rimMask = pow(1.0 - bevel, _RimPower);
                float facing = saturate(dot(g, normalize(L.xy + 1e-4)) * 0.5 + 0.5);
                float rim = rimMask * lerp(0.35, 1.0, facing) * _RimStrength;
                rim *= lerp(1.0, 1.35, hover) * lerp(1.0, 0.6, press);
                color += _RimColor.rgb * rim * lerp(0.35, 1.0, live);

                // Focus ring: a crisp inset line in the rim colour, separate from hover.
                float ringDist = abs(d + _FocusInsetPx + 0.5 * _FocusRingPx) - 0.5 * _FocusRingPx;
                float ring = saturate(0.5 - ringDist / aa) * selected * live * coverage;
                color = lerp(color, _RimColor.rgb, ring * 0.9);

                // Opacity: dense centre, translucent edges.
                float alpha = lerp(_EdgeAlpha, _CoreAlpha, thickness) * coverage;

                // Outer halo: the scatter colour glowing past the edge on hover.
                float haloFade = 1.0 - saturate(d / max(halo, 1e-3));
                float haloAlpha = (d > 0.0) ? haloFade * haloFade * hover * _HaloStrength * live : 0.0;
                color = lerp(color, _ScatterColor.rgb * 1.15, saturate(haloAlpha / max(alpha + haloAlpha, 1e-4)));
                alpha = alpha + haloAlpha * (1.0 - alpha);

                // 7. Disabled: flat, desaturated and dimmer; no glow (zeroed above via 'live').
                float3 grey = Luma(color).xxx * 0.92;
                color = lerp(color, grey, _DisabledDesaturate * disabled);
                alpha *= lerp(1.0, _DisabledAlpha, disabled);

                // A sprite only masks inside the shape, so the halo is never cut off.
                fixed4 result = fixed4(color, alpha * IN.color.a * lerp(1.0, tex.a, coverage));

                #ifdef UNITY_UI_CLIP_RECT
                result.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a - 0.001);
                #endif

                return result;
            }
            ENDCG
        }
    }

    Fallback "UI/Default"
}
