// Mar de niebla visto desde lo alto de la torre: capas horizontales que esconden el suelo del bosque. Las copas asoman.
// Cada capa aparece al dejarla por debajo de los ojos: desde el suelo no existe. uv.x = capa (0 abajo, 1, 2).
Shader "SomethingWaits/FogSea"
{
    Properties
    {
        _Bright ("Claridad", Float) = 1.12
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+12" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Bright;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 ws : TEXCOORD0; float layer : TEXCOORD1; };

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }
            float fbm(float2 p) { return noise(p) * 0.55 + noise(p * 2.1 + 3.7) * 0.30 + noise(p * 4.3 + 9.1) * 0.15; }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.layer = v.uv.x;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float rise = smoothstep(0.15, 2.4, _WorldSpaceCameraPos.y - i.ws.y);
                clip(rise - 0.002);
                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams), here = i.positionCS.w;
                float soft = saturate((behind - here) / 1.7); // se deshace contra troncos y copas
                float2 drift = _Time.y * float2(0.028, 0.011) * (1 + i.layer * 0.6);
                float n = fbm(i.ws.xz * (0.075 + 0.03 * i.layer) + drift + i.layer * 13.7);
                float puff = fbm(i.ws.xz * 0.21 - drift * 1.7 + 4.1);
                float a = i.layer < 0.5 ? 0.99 : i.layer < 1.5 ? 0.82 * smoothstep(0.26, 0.60, n) : 0.60 * smoothstep(0.38, 0.72, n * 0.7 + puff * 0.3);
                a *= rise * soft;
                clip(a - 0.003);
                float away = 1 - exp(-distance(i.ws, _WorldSpaceCameraPos) * 0.022);
                half3 col = unity_FogColor.rgb * _Bright * (0.62 + 0.52 * n + 0.26 * puff + 0.07 * i.layer);
                col = lerp(col, unity_FogColor.rgb, away);
                return half4(col * a, a);
            }
            ENDHLSL
        }
    }
}
