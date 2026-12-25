// Columna de humo de una señal encendida: una lámina de pie que mira a la cámara, con el fuego alumbrándola por debajo.
// Desde el suelo se la come la niebla enseguida; por encima del mar de niebla se distingue desde lejos.
Shader "SomethingWaits/SignalSmoke"
{
    Properties
    {
        [HDR] _Fire ("Luz del fuego", Color) = (1.5, 0.50, 0.15, 1)
        _Smoke ("Humo", Color) = (0.34, 0.33, 0.34, 1)
        _Height ("Alto (m)", Float) = 27
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+16" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "DisableBatching" = "True" }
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

            CBUFFER_START(UnityPerMaterial)
                float4 _Fire, _Smoke;
                float _Height;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float seed : TEXCOORD2; };

            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }
            float fbm(float2 p) { return noise(p) * 0.55 + noise(p * 2.1 + 3.7) * 0.30 + noise(p * 4.3 + 9.1) * 0.15; }

            // uv = (−1…1, 0…1)
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 foot = TransformObjectToWorld(float3(0, 0, 0)), to = _WorldSpaceCameraPos - foot;
                float3 side = normalize(float3(to.z, 0, -to.x) + float3(1e-4, 0, 0));
                float y = v.uv.y;
                o.seed = frac(foot.x * 0.137 + foot.z * 0.071) * 40;
                float3 lean = float3(0.85, 0, 0.32) * y * y * 4.5; // el aire la tumba arriba
                float sway = (noise(float2(y * 2.2 - _Time.y * 0.16, o.seed)) - 0.5) * 2.6 * y;
                o.ws = foot + float3(0, y * _Height, 0) + lean + side * (v.uv.x * lerp(0.75, 3.6, pow(y, 0.8)) + sway);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float x = i.uv.x, y = i.uv.y, t = _Time.y;
                float2 p = float2(x * 1.3 + i.seed, y * 7.5 - t * 0.42);
                float n = fbm(p + fbm(p * 1.7 - t * 0.1) * 0.9);
                float puffs = fbm(float2(x * 3.1 - i.seed, y * 21 - t * 0.95));
                float body = saturate(1 - abs(x + (n - 0.5) * 1.1 + (puffs - 0.5) * 0.7));
                float a = smoothstep(0.05, 0.75, body * (0.45 + n)) * smoothstep(0, 0.03, y) * pow(saturate(1 - y), 0.7) * 0.92;
                float high = smoothstep(5.0, 8.6, _WorldSpaceCameraPos.y), away = distance(i.ws, _WorldSpaceCameraPos);
                a *= lerp(exp(-away * 0.075), exp(-away * 0.007), high) * lerp(1, smoothstep(4.2, 7.4, i.ws.y), high) * saturate((away - 1) * 0.5);
                a *= lerp(0.55 + 0.6 * puffs, 1, high * 0.5) * lerp(0.72, 1, high);
                clip(a - 0.003);
                float lit = exp(-y * lerp(11, 3.2, high)) * lerp(0.42, 1, high) * (0.45 + 1.1 * puffs) * (0.92 + 0.08 * sin(t * 6.1 + i.seed));
                half3 col = _Smoke.rgb * (0.30 + 0.75 * n * puffs * 2) + _Fire.rgb * lit;
                return half4(col * a, a);
            }
            ENDHLSL
        }
    }
}
