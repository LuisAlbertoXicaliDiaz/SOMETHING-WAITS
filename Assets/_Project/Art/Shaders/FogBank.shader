// Banco de niebla: lámina de pie con el color de la niebla del mapa, que se deshace en los bordes, contra lo que toca y al acercarse.
// La linterna y los faroles lo encienden un poco. Dentro de los edificios (_FogRooms) no se dibuja.
Shader "SomethingWaits/FogBank"
{
    Properties
    {
        _Lit ("Luz que recoge", Float) = 0.045
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+13" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ SW_FOG_LOW   // equipos modestos (FogBanks): una octava y sin luces
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Lit;
            CBUFFER_END
            float4 _FogRooms[16];
            float _FogRoomCount;

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.color = v.color;
                o.uv = v.uv * 2 - 1;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                // Lo barato primero: el borde del óvalo y la profundidad descartan antes de calcular el ruido.
                float oval = smoothstep(1.0, 0.25, length(i.uv * float2(1, 1.05))) * i.color.a;
                clip(oval - 0.003);
                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float behind = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams), here = i.positionCS.w;
                float a = saturate((behind - here) / 1.8) * saturate((here - 1.2) / 3.5);   // ni corta contra los troncos ni tapa la cara
                a *= oval;
                clip(a - 0.003);
                float2 p = i.uv * 1.5 + i.ws.xz * 0.05 + float2(_Time.y * 0.035, 0);
                #if defined(SW_FOG_LOW)
                float n = 0.5 + (noise(p) - 0.5) * 0.65;   // misma media y un contraste parecido al de las tres octavas
                #else
                float n = noise(p) * 0.5 + noise(p * 2.3 + 5) * 0.3 + noise(p * 5.1 - _Time.y * 0.05) * 0.2;
                #endif
                a *= smoothstep(0.26, 0.74, n);
                for (int k = 0; k < (int)_FogRoomCount; k++)
                {
                    float2 d = max(_FogRooms[k].xy - i.ws.xz, i.ws.xz - _FogRooms[k].zw);
                    a *= saturate(max(d.x, d.y) * 1.4);
                }
                clip(a - 0.003);
                half3 light = 0;
                #if defined(_ADDITIONAL_LIGHTS) && !defined(SW_FOG_LOW)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws;
                inputData.normalizedScreenSpaceUV = screen;
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light l = GetAdditionalPerObjectLight(lightIndex, i.ws);
                    light += min(l.color * l.distanceAttenuation, 12);
                LIGHT_LOOP_END
                #endif
                return half4((unity_FogColor.rgb * 1.18 + light * _Lit) * a, a);
            }
            ENDHLSL
        }
    }
}
