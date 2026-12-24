// Silueta de los compañeros durante la llamada de la Comunicadora: primero sus cuerpos en una máscara, sin mirar la profundidad,
// y luego el borde de esa máscara sobre la imagen. Así se ve a través de las paredes y el trazo mide siempre lo mismo.
Shader "SOMETHING WAITS/Team Outline"
{
    Properties { _Tint ("Color", Color) = (0.89, 0.66, 0.32, 1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off
        Pass
        {
            Name "Mask"
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            CBUFFER_END
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 Frag() : SV_Target { return half4(_Tint.rgb, 1); }
            ENDHLSL
        }
        Pass
        {
            Name "Compose"
            Cull Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 _Look; // xy: un píxel; z: fuerza; w: segundos (0 = sin barrido)
            half4 Mask(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0); }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                half4 here = Mask(uv);
                half4 near = 0, far = 0;
                half least = 1;
                [unroll] for (int k = 0; k < 12; k++)
                {
                    float2 d;
                    sincos(k * 0.5235988, d.y, d.x);
                    half4 a = Mask(uv + d * _Look.xy * 2.2), b = Mask(uv + d * _Look.xy * 7.0), c = Mask(uv + d * _Look.xy * 4.2);
                    near = a.a > near.a ? a : near;
                    far += (b + c) / 24;
                    least = min(least, a.a);
                }
                half outside = 1 - here.a;
                half edge = near.a * outside;                       // el trazo
                half glow = far.a * outside * 0.9;                  // el halo de fuera
                half rim = here.a * (1 - least) * 0.55;             // el borde por dentro
                half line_ = 0.65 + 0.35 * sin(uv.y / _Look.y * 0.9 - _Look.w * 5);
                half fill = here.a * 0.085 * line_;                 // relleno tenue, como una pantalla
                half3 color = here.a > 0.01 ? here.rgb / here.a : near.a > 0.01 ? near.rgb / near.a : far.rgb / max(far.a, 0.001);
                half light = edge * 1.25 + glow * 0.5 + rim + fill;
                return half4(color * light, saturate(edge * 0.85 + rim * 0.4)) * _Look.z;
            }
            ENDHLSL
        }
    }
}
