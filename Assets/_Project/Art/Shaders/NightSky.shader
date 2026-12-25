Shader "SOMETHING WAITS/Night Sky"
{
    // Cielo nocturno: sigue a la cámara y no le afecta la niebla. En el horizonte tiene el color de la niebla, para que los árboles se fundan con él.
    Properties
    {
        _Horizon("Horizonte", Color) = (0.03,0.04,0.05,1)
        _Zenith("Cénit", Color) = (0.008,0.012,0.022,1)
        _Moon("Luna", Color) = (0.7,0.8,1,1)
        _Haze("Niebla que tapa el cielo", Range(0,1)) = 0
        _MoonDir("Hacia la luna", Vector) = (0.4,0.6,0.5,0)
    }
    SubShader
    {
        Tags { "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+450" }
        Pass
        {
            Name "Sky"
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon, _Zenith, _Moon; float4 _MoonDir; half _Haze;
            CBUFFER_END
            float _SkyDim; // desde dentro de un edificio, el cielo de la ventana no deslumbra (FogBanks)
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION)
            {
                V v; v.d = p.xyz;
                v.p = TransformWorldToHClip(GetCameraPositionWS() + normalize(p.xyz) * 50);
                #if UNITY_REVERSED_Z
                v.p.z = v.p.w * 1e-6;
                #else
                v.p.z = v.p.w * 0.999999;
                #endif
                return v;
            }
            float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d), m = normalize(_MoonDir.xyz);
                float up = saturate(d.y);
                half3 col = lerp(_Horizon.rgb, _Zenith.rgb, smoothstep(0.02, 0.55, up));
                float2 flat = d.xz / (up + 0.25);
                float cloud = noise(flat * 1.6) * 0.55 + noise(flat * 3.7 + 7) * 0.3 + noise(flat * 8.1 + 3) * 0.15;
                cloud = smoothstep(0.42, 0.78, cloud);
                float toMoon = dot(d, m);
                float2 cell = floor(flat * 46); float star = hash(cell);
                float2 local = frac(flat * 46) - 0.5;
                col += step(0.985, star) * smoothstep(0.10, 0.02, length(local)) * (star - 0.985) * 24 * (1 - cloud) * smoothstep(0.15, 0.5, up);
                float disc = smoothstep(0.99905, 0.99925, toMoon);
                float face = 0.72 + 0.28 * noise(d.xy * 90);
                col += _Moon.rgb * disc * face * (1 - cloud * 0.55);
                float halo = pow(saturate(toMoon), 180) * 0.16 + pow(saturate(toMoon), 14) * 0.035;
                col += _Moon.rgb * halo * (0.55 + 0.9 * cloud);
                col += _Horizon.rgb * cloud * 0.22 * smoothstep(0.05, 0.4, up);
                col = lerp(col, _Horizon.rgb, _Haze * (1 - 0.35 * smoothstep(0.35, 1.0, up)));
                return half4(col * (1 - _SkyDim), 1);
            }
            ENDHLSL
        }
    }
}
