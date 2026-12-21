Shader "SOMETHING WAITS/Creature Flesh"
{
    // Carne esculpida por código: color por vértice, poros y arrugas finas por ruido 3D y luz que se filtra en rojo.
    Properties
    {
        _Smoothness("Brillo", Range(0,1)) = 0.45
        _Wet("Variación húmeda", Range(0,1)) = 0.3
        _Bump("Relieve", Range(0,2)) = 0.6
        _Scale("Escala del relieve", Float) = 260
        _Mottle("Manchas", Range(0,1)) = 0.5
        _Scatter("Luz filtrada", Range(0,1)) = 0.35
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Caras ocultas", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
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
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Smoothness, _Wet, _Bump, _Scale, _Mottle, _Scatter, _Cull;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; float4 c : COLOR; float fog : TEXCOORD3; };
            V vert(A i)
            {
                V v; v.w = TransformObjectToWorld(i.p.xyz); v.p = TransformWorldToHClip(v.w); v.n = TransformObjectToWorldNormal(i.n);
                v.o = i.p.xyz; v.c = i.c; v.fog = ComputeFogFactor(v.p.z); return v;
            }
            float hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float noise(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + 1), f.x), f.y), f.z);
            }
            float relief(float3 p)
            {
                float h = noise(p * _Scale) * 0.5 + noise(p * _Scale * 2.7) * 0.3 + noise(p * _Scale * 6.1) * 0.12;
                float crease = noise(p * _Scale * float3(0.5, 1.6, 0.5)); // arruguitas
                return h + crease * 0.45;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n) * (front ? 1 : -1);
                float e = 0.12 / _Scale, h = relief(i.o);
                float3 g = float3(relief(i.o + float3(e,0,0)), relief(i.o + float3(0,e,0)), relief(i.o + float3(0,0,e))) - h;
                g = TransformObjectToWorldDir(g, false) / 0.12;
                float3 bumped = normalize(n - (g - n * dot(g, n)) * _Bump * 0.35 * (1 - 0.8 * i.c.a));
                float blot = noise(i.o * 42) * 0.6 + noise(i.o * 130) * 0.4;
                float3 col = i.c.rgb * lerp(1, 0.55 + 0.9 * blot, _Mottle);
                InputData inputData = (InputData)0;
                inputData.positionWS = i.w; inputData.normalWS = bumped; inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.w);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.w); inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p);
                inputData.bakedGI = SampleSH(bumped); inputData.shadowMask = half4(1,1,1,1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = col; s.occlusion = 1; s.alpha = 1;
                s.smoothness = lerp(saturate(_Smoothness + (blot - 0.5) * _Wet), 0.93, i.c.a); // alfa = piel mojada
                half4 o = UniversalFragmentPBR(inputData, s);
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light l = GetAdditionalLight(lightIndex, i.w, half4(1,1,1,1));
                    float nl = dot(n, l.direction);
                    float3 wrap = saturate((nl + float3(0.45, 0.16, 0.10)) / (1 + float3(0.45, 0.16, 0.10))) - saturate(nl);
                    o.rgb += max(wrap, 0) * col * float3(1.2, 0.5, 0.4) * l.color * l.distanceAttenuation * lerp(0.25, 1, l.shadowAttenuation) * _Scatter;
                LIGHT_LOOP_END
                #endif
                o.rgb = MixFog(o.rgb, i.fog);
                return half4(o.rgb, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
