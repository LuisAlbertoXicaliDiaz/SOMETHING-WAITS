Shader "SOMETHING WAITS/Item Outline"
{
    // Casco invertido: la misma forma, hinchada unos píxeles y vista solo por detrás. Respeta la profundidad: no se ve a través de nada.
    Properties
    {
        [HDR] _Color ("Color", Color) = (1.9, 1.35, 0.55, 1)
        _Pixels ("Grosor (píxeles a 1080p)", Range(0, 8)) = 2.6
        _FadeFrom ("Entero hasta (m)", Float) = 2.5
        _FadeTo ("Desaparece a (m)", Float) = 4
        _Pulse ("Latido", Range(0, 1)) = 0.22
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        // Antes, tapa el hueco del propio objeto: a través de un cristal no debe verse el contorno de detrás.
        Pass
        {
            Name "Mask"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Pixels, _FadeFrom, _FadeTo, _Pulse;
            CBUFFER_END
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p = TransformObjectToHClip(v.p.xyz);
                return o;
            }
            half4 Frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float _Pixels, _FadeFrom, _FadeTo, _Pulse;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = TransformObjectToWorld(v.p.xyz);
                float away = distance(_WorldSpaceCameraPos, TransformObjectToWorld(float3(0, 0, 0)));
                float fade = 1 - saturate((away - _FadeFrom) / max(0.01, _FadeTo - _FadeFrom));
                // Un píxel mide más metros cuanto más lejos: así el trazo tiene siempre el mismo grosor en pantalla.
                float depth = TransformWorldToHClip(w).w;
                float metres = _Pixels * depth * 2 / (1080 * abs(UNITY_MATRIX_P[1][1]));
                w += TransformObjectToWorldNormal(v.n) * metres * fade;
                o.p = TransformWorldToHClip(w);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                return half4(_Color.rgb * (1 - _Pulse * (0.5 + 0.5 * sin(_Time.y * 2.6))), 1);
            }
            ENDHLSL
        }
    }
}
