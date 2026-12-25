// Partículas de la hoguera: humo deshilachado (_Spark = 0) o chispa redonda que brilla (_Spark = 1). Usa el color de la partícula.
Shader "SomethingWaits/CampSmoke"
{
    Properties
    {
        [Toggle] _Spark ("Es chispa", Float) = 0
        _Strength ("Intensidad", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+12" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Spark, _Strength;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float fog : TEXCOORD2; };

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
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.uv), clear = ComputeFogIntensity(i.fog);
                if (_Spark > 0.5)
                {
                    float s = saturate(1 - r);
                    return half4(i.color.rgb * (s * s * i.color.a * _Strength * clear), 0);
                }
                float n = noise(i.uv * 1.7 + i.ws.xz * 0.9) * 0.6 + noise(i.uv * 4.1 - i.ws.y * 1.3) * 0.4;
                float a = smoothstep(1.0, 0.15, r + (n - 0.5) * 0.9) * i.color.a * _Strength;
                a *= clear * saturate((length(GetCameraPositionWS() - i.ws) - 0.5) * 0.8); // no tapa la cara al acercarse
                return half4(i.color.rgb * a, a);
            }
            ENDHLSL
        }
    }
}
