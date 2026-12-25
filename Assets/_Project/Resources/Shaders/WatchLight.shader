// «Echar aguas»: columnas de luz roja sobre lo que se mueve, cerco en el suelo y la onda que sale de la vigía.
// La niebla no las apaga. Detrás de una pared se ven más tenues.
Shader "SOMETHING WAITS/Watch Light"
{
    Properties
    {
        [HDR] _Hot ("Luz", Color) = (2.6, 0.34, 0.10, 1)
        [HDR] _Wave ("Onda", Color) = (1.5, 0.62, 0.22, 1)
        _Origin ("Desde y alcance", Vector) = (0, 0, 0, 60)
        _Clock ("Segundos, duración, pulso", Vector) = (0, 9, 1, 0)
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    half4 _Hot, _Wave;
    float4 _Origin, _Clock;
    CBUFFER_END
    #define SPEED 30.0
    struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float2 kind : TEXCOORD1; };
    struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float2 data : TEXCOORD1; float3 w : TEXCOORD2; }; // data: tipo, segundos desde que le llegó la onda
    V Vert(A v)
    {
        V o;
        float3 base = TransformObjectToWorld(float3(0, 0, 0));
        o.w = TransformObjectToWorld(v.p.xyz);
        o.uv = v.uv;
        o.data = float2(v.kind.x, _Clock.x - distance(base.xz, _Origin.xz) / SPEED);
        if (v.kind.x < 0.5)
        {
            float3 to = _WorldSpaceCameraPos - base;
            float away = length(to.xz);
            float3 side = normalize(float3(to.z, 0, -to.x) + float3(1e-4, 0, 0));
            o.w = base + float3(0, v.p.y, 0) + side * v.uv.x * max(1.0, away * 0.045); // de lejos no se queda en un hilo
        }
        else if (v.kind.x > 1.5)
        {
            float r = max(0.1, _Clock.x * SPEED);
            o.w = base + float3(v.p.x * r, v.p.y * 5.0 - 0.6, v.p.z * r);
            o.data.y = r;
        }
        o.p = TransformWorldToHClip(o.w);
        return o;
    }
    half3 Shine(V i)
    {
        float t = i.data.y;
        if (i.data.x > 1.5)
        {
            float fade = saturate(1 - t / _Origin.w) * smoothstep(0.5, 4, t);
            return _Wave.rgb * fade * pow(saturate(1 - i.uv.y), 2.2) * 0.34;
        }
        if (t <= 0) return 0;
        float last = 1 - smoothstep(_Clock.y - 1.4, _Clock.y, _Clock.x);
        float beat = 1 + _Clock.z * 0.28 * sin(t * 5.2);
        float burst = 1 + 1.6 * exp(-t * 3.2);
        if (i.data.x > 0.5)
        {
            float d = length(i.uv);
            float ring = exp(-pow((d - 0.62) / 0.06, 2)) + 0.6 * exp(-pow((d - frac(t * 0.6)) / 0.05, 2)) * _Clock.z + 0.18 * saturate(1 - d);
            return _Hot.rgb * ring * step(d, 1) * last * beat * 0.75;
        }
        float x = i.uv.x, y = i.uv.y, grown = saturate(t * 1.9);
        float core = exp(-x * x * 90) * 1.1 + exp(-x * x * 9) * 0.26;
        float rise = 0.82 + 0.18 * sin(y * 46 - t * 9) * _Clock.z;
        float tall = pow(saturate(1 - y), 1.25) * smoothstep(0, 0.02, y) * smoothstep(grown + 0.02, grown - 0.12, y);
        return _Hot.rgb * core * tall * rise * last * beat * burst;
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+200" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            Name "Seen"
            Tags { "LightMode" = "UniversalForward" }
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
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(V i) : SV_Target { return half4(i.data.x > 1.5 ? 0 : Shine(i) * 0.55, 1); }
            ENDHLSL
        }
    }
}
