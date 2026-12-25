// Llamas de hoguera sin textura: lenguas que miran a la cámara y suben con ruido. _Smoke = 1 dibuja humo para partículas.
// Malla: POSITION = pie de la lengua, uv = esquina (-1..1, 0..1), uv2 = (ancho, alto), uv3.x = semilla.
Shader "SomethingWaits/Campfire"
{
    Properties
    {
        _Strength ("Intensidad", Float) = 1
        _Speed ("Velocidad", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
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
                float _Strength, _Speed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 size : TEXCOORD1; float2 seed : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 seed : TEXCOORD1; float fog : TEXCOORD2; float near : TEXCOORD3; };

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
                float3 foot = TransformObjectToWorld(v.positionOS.xyz);
                float3 view = GetCameraPositionWS() - foot;
                float3 right = normalize(cross(float3(0, 1, 0), float3(view.x, 0, view.z) + float3(1e-4, 0, 0)));
                // Desde arriba la lengua se tumba un poco hacia atrás: vista en picado no se queda en una raya.
                float3 up = normalize(float3(0, 1, 0) - normalize(view) * 0.55 * saturate(normalize(view).y));
                float t = _Time.y * _Speed;
                float breathe = 0.88 + 0.24 * noise(float2(t * 1.9, v.seed.x * 7.3));
                float sway = (noise(float2(t * 1.3 + v.seed.x * 5, 2.7)) - 0.5) * 0.34 * v.uv.y * v.uv.y;
                float3 ws = foot + right * ((v.uv.x + sway) * v.size.x * 0.5) + up * (v.uv.y * v.size.y * breathe);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.seed = v.seed;
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.near = saturate((length(view) - 0.25) * 2);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed, s = i.seed.x * 17.3, y = i.uv.y, x = i.uv.x;
                // El aire que sube arrastra la llama a los lados, más cuanto más arriba.
                x += (fbm(float2(x * 1.3 + s, y * 1.6 - t * 1.15)) - 0.5) * 1.5 * smoothstep(0.0, 0.7, y);
                float lick = fbm(float2(x * 2.3 - s, y * 2.1 - t * 2.1));
                float width = lerp(0.74, 0.10, pow(saturate(y), 0.85)) * smoothstep(-0.10, 0.16, y);
                float body = saturate(1 - abs(x) / max(width, 0.01));
                float heat = body * 1.25 + (lick - 0.52) * lerp(0.7, 2.3, y) - y * 0.62;
                float a = smoothstep(0.04, 0.42, heat) * smoothstep(0.0, 0.07, y) * smoothstep(1.0, 0.82, y);
                clip(a - 0.004);
                // Rojo en el borde, naranja, y casi blanco solo en el corazón, abajo.
                float core = saturate(heat * 1.05 - y * 0.35);
                float3 col = lerp(float3(0.85, 0.09, 0.01), float3(2.5, 0.72, 0.09), smoothstep(0.10, 0.48, core));
                col = lerp(col, float3(4.4, 2.35, 0.75), smoothstep(0.45, 0.95, core));
                col = lerp(col, float3(0.35, 0.55, 1.5), smoothstep(0.13, 0.0, y) * 0.35 * smoothstep(0.7, 0.2, body));
                float clear = ComputeFogIntensity(i.fog) * i.near;
                return half4(col * (a * _Strength * clear), a * 0.45 * clear);
            }
            ENDHLSL
        }
    }
}
