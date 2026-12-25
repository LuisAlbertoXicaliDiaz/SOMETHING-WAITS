// Lluvia del bosque: miles de trazos en una sola malla que se enrolla alrededor de la cámara, así que siempre llueve donde se mira.
// Cada trazo trae en el color su sitio (rgb, de 0 a 1) y su turno (a): con poca lluvia solo se ven los primeros. Bajo techo (_FogRooms) no cae.
Shader "SomethingWaits/ForestRain"
{
    Properties
    {
        _Amount ("Lluvia", Range(0, 1)) = 1
        _Size ("Caja (m)", Vector) = (22, 12, 22, 0)
        _Fall ("Caída (m/s)", Vector) = (1.3, -11.5, 0.5, 0)
        _Shape ("Ancho y largo (m)", Vector) = (0.0075, 0.46, 0, 0)
        _Lit ("Luz que recoge", Float) = 0.10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+14" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Amount;
                float4 _Size, _Fall, _Shape;
                float _Lit;
            CBUFFER_END
            float4 _FogRooms[16];
            float _FogRoomCount;

            struct Attributes { float4 positionOS : POSITION; float4 seed : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float fade : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float speed = 0.82 + 0.36 * frac(v.seed.a * 37.7);
                float3 cam = _WorldSpaceCameraPos, size = _Size.xyz;
                // Vuelve a entrar por el lado contrario al salir de la caja: nunca se acaba ni se mueve con quien mira.
                float3 p = cam + (frac((v.seed.rgb * size + _Fall.xyz * speed * _Time.y - cam) / size) - 0.5) * size;
                float3 along = normalize(_Fall.xyz), side = normalize(cross(along, p - cam) + 1e-5);
                float away = length(p - cam);
                p += side * (v.uv.x - 0.5) * max(_Shape.x, away * 0.0011) + along * (v.uv.y - 0.5) * _Shape.y * (0.7 + 0.6 * frac(v.seed.a * 91.3));
                o.ws = p;
                o.uv = v.uv;
                float3 edge = abs((p - cam) / size) * 2;
                o.fade = saturate((1 - max(edge.x, edge.z)) * 4) * saturate((1 - edge.y) * 5) * saturate((away - 0.5) * 1.6);
                o.positionCS = v.seed.a > _Amount ? float4(0, 0, -10, 1) : TransformWorldToHClip(p);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                for (int k = 0; k < (int)_FogRoomCount; k++)
                {
                    float2 d = max(_FogRooms[k].xy - i.ws.xz, i.ws.xz - _FogRooms[k].zw);
                    clip(max(d.x, d.y) - 0.25); // ni pegado a la pared por dentro, ni bajo el alero
                }
                float a = i.fade * (1 - abs(i.uv.x * 2 - 1)) * smoothstep(0, 0.35, i.uv.y) * smoothstep(1, 0.8, i.uv.y) * 0.34;
                half3 light = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light l = GetAdditionalPerObjectLight(lightIndex, i.ws);
                    light += min(l.color * l.distanceAttenuation, 14);
                LIGHT_LOOP_END
                #endif
                return half4((unity_FogColor.rgb * 2.1 + light * _Lit) * a, a);
            }
            ENDHLSL
        }
    }
}
