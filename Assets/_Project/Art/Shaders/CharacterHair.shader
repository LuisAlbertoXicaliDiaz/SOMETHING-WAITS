Shader "SOMETHING WAITS/Character Hair"
{
    // Pelo en láminas recortadas: la luz lo rodea como a un volumen y el brillo es una banda suave a lo largo de las hebras.
    // Con el material normal, la linterna sacaba manchas blancas sueltas en cada tira.
    Properties
    {
        _BaseMap("Hebras (alfa = recorte)", 2D) = "white" {}
        _BaseColor("Color", Color) = (1,1,1,1)
        _Cutoff("Recorte", Range(0,1)) = 0.4
        _Shine("Brillo", Range(0,1)) = 0.5
        _Wrap("Luz que rodea", Range(0,1)) = 0.35
        [HideInInspector] _BumpScale("", Float) = 1
        [HideInInspector] _Smoothness("", Float) = 0.2
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Caras ocultas", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half _Cutoff, _Shine, _Wrap, _Cull;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float3 w : TEXCOORD1; float3 n : TEXCOORD2; float3 s : TEXCOORD3; float fog : TEXCOORD4; };
            V vert(A i)
            {
                V v; v.w = TransformObjectToWorld(i.p.xyz); v.p = TransformWorldToHClip(v.w); v.n = TransformObjectToWorldNormal(i.n);
                float3 t = TransformObjectToWorldDir(i.t.xyz); v.s = cross(v.n, t) * i.t.w * GetOddNegativeScale(); // a lo largo de la hebra
                v.uv = TRANSFORM_TEX(i.uv, _BaseMap); v.fog = ComputeFogFactor(v.p.z); return v;
            }
            half band(float3 s, float3 l, float3 view, half power)
            {
                half th = dot(s, normalize(l + view)); return smoothstep(-1.0, 0.0, th) * pow(saturate(sqrt(saturate(1.0 - th * th))), power);
            }
            half3 lit(Light l, float3 n, float3 s, float3 view, half3 col, half tone)
            {
                half nl = dot(n, l.direction), wrap = saturate((nl + _Wrap) / (1 + _Wrap)); wrap *= wrap;
                half shadow = saturate(l.shadowAttenuation + 0.10); // algo de luz pasa entre las hebras
                float3 s1 = normalize(s + n * (tone - 0.12)), s2 = normalize(s + n * (tone + 0.10));
                half3 shine = (band(s1, l.direction, view, 90) * 0.55 + band(s2, l.direction, view, 22) * 0.6 * (col * 3 + 0.04)) * _Shine * saturate(nl * 1.6 + 0.15);
                return l.color * l.distanceAttenuation * shadow * (col * wrap + shine * (col + 0.05) * 1.6);
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(tex.a - _Cutoff);
                float3 n = normalize(i.n), s = normalize(i.s), view = GetWorldSpaceNormalizeViewDir(i.w);
                half3 col = tex.rgb * (front ? 1 : 0.45);                       // por dentro la melena se da sombra a sí misma
                if (!front) n = normalize(lerp(-n, n, 0.35));
                half tone = (Luminance(tex.rgb) - 0.12) * 0.5;                   // cada hebra corre un poco la banda de brillo
                half3 o = SampleSH(n) * col;
                InputData inputData = (InputData)0;
                inputData.positionWS = i.w; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p);
                o += lit(GetMainLight(TransformWorldToShadowCoord(i.w)), n, s, view, col, tone);
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP // las otras luces direccionales van aparte: sin esto el lado contrario a la luna quedaba negro
                [loop] for (uint k = 0; k < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); k++)
                    o += lit(GetAdditionalLight(k, i.w, half4(1,1,1,1)), n, s, view, col, tone);
                #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    o += lit(GetAdditionalLight(lightIndex, i.w, half4(1,1,1,1)), n, s, view, col, tone);
                LIGHT_LOOP_END
                #endif
                return half4(MixFog(o, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
