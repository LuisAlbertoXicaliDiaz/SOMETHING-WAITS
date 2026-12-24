// Huellas que revela el Investigador, como con luminol: salen del suelo desde sus pies hacia fuera, una onda las recorre
// de la más vieja a la más nueva y se apagan. Detrás de una pared se adivinan, muy tenues.
Shader "SOMETHING WAITS/Creature Trail"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Huellas", 2D) = "white" {}
        [HDR] _Fresh ("Reciente", Color) = (0.55, 1.35, 1.9, 1)
        [HDR] _Old ("Vieja", Color) = (0.06, 0.20, 0.42, 1)
        _Origin ("Desde", Vector) = (0, 0, 0, 0)
        _Clock ("Segundos, duración, onda", Vector) = (0, 12, 1, 0)
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
    CBUFFER_START(UnityPerMaterial)
    half4 _Fresh, _Old;
    float4 _Origin, _Clock;
    CBUFFER_END
    struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float2 data : TEXCOORD1; };
    struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float2 data : TEXCOORD1; float3 w : TEXCOORD2; };
    V Vert(A v)
    {
        V o;
        o.w = TransformObjectToWorld(v.p.xyz);
        o.p = TransformWorldToHClip(o.w);
        o.uv = v.uv;
        o.data = v.data; // x: lo reciente que es (0-1; negativo = la onda del aparato); y: su orden en el rastro
        return o;
    }
    half3 Shine(V i)
    {
        float away = distance(i.w.xz, _Origin.xz), t = _Clock.x, front = t * 9;
        float fade = 1 - smoothstep(_Clock.y - 2.5, _Clock.y, t);
        if (i.data.x < 0)
        {
            float ring = exp(-pow((away - front) / 0.22, 2)) + 0.25 * saturate(1 - (front - away) / 2.5) * step(away, front);
            return _Fresh.rgb * ring * saturate(1 - away / _Origin.w) * 0.22;
        }
        half print = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
        float wave = exp(-6 * frac(t * 0.55 - i.data.y * 0.045)) * _Clock.z;
        float shown = smoothstep(0, 1.6, front - away), burst = exp(-2.2 * max(0, front - away) / 9) * shown;
        half3 color = lerp(_Old.rgb, _Fresh.rgb, i.data.x * i.data.x);
        return color * (print * shown * fade * (0.75 + wave * 1.1 + burst * 1.4));
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            Name "Seen"
            Tags { "LightMode" = "UniversalForward" }
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target { return half4(Shine(i), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "Behind"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZTest Greater
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            half4 Frag(V i) : SV_Target
            {
                // Lo que se lleva en la mano no es una pared: ahí no se transparentan.
                float cover = LinearEyeDepth(SampleSceneDepth(i.p.xy / _ScaledScreenParams.xy), _ZBufferParams);
                return half4(i.data.x < 0 || cover < 1.3 ? 0 : Shine(i) * 0.10, 1);
            }
            ENDHLSL
        }
    }
}
