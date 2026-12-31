// Brillo aditivo sin textura para linternas: halo circular (_Beam = 0) o haz en el aire (_Beam = 1).
Shader "SomethingWaits/LightGlow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.95, 0.85, 1)
        _Strength ("Intensidad", Float) = 1
        [Toggle] _Beam ("Es haz", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Strength;
                float _Beam;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 viewWS : TEXCOORD2; float3 around : TEXCOORD3; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.viewWS = GetCameraPositionWS() - ws;
                o.around = float3(v.positionOS.xy, v.normalOS.z / max(1e-4, length(v.normalOS.xy)));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float a;
                if (_Beam > 0.5)
                {
                    // uv.y: 0 en la lente, 1 al final. Los bordes del cono se difuminan con el ángulo de vista.
                    float along = saturate(1 - i.uv.y);
                    // La normal se calcula aquí: interpolada entre los vértices del cono, el haz salía a rayas.
                    float3 normalWS = TransformObjectToWorldNormal(float3(normalize(i.around.xy), i.around.z));
                    float edge = abs(dot(normalWS, normalize(i.viewWS)));
                    a = along * along * edge * edge;
                    a *= saturate(length(i.viewWS) - 0.3); // no deslumbra con la cámara dentro
                }
                else
                {
                    float r = saturate(1 - length(i.uv * 2 - 1));
                    a = r * r * r + 4 * pow(r, 12);
                }
                // Un grano mínimo: en lo oscuro, 8 bits dejan escalones.
                float grain = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.5;
                return half4(max(0, _Color.rgb * (_Strength * a) + grain * saturate(_Strength * a * 60) / 255), 1);
            }
            ENDHLSL
        }
    }
}
