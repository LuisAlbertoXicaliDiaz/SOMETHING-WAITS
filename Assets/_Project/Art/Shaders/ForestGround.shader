Shader "SOMETHING WAITS/Forest Ground"
{
    // Suelo del bosque: hojarasca, musgo y sendero mezclados por el color de los vértices (R sendero, G musgo, B barro mojado).
    Properties
    {
        _Litter("Hojarasca", 2D) = "white" {}
        [Normal] _LitterN("Relieve hojarasca", 2D) = "bump" {}
        _Moss("Musgo", 2D) = "white" {}
        [Normal] _MossN("Relieve musgo", 2D) = "bump" {}
        _Path("Sendero", 2D) = "white" {}
        [Normal] _PathN("Relieve sendero", 2D) = "bump" {}
        _Meters("Metros por repetición", Float) = 2.6
        _Bump("Relieve", Range(0,2)) = 1
        [HideInInspector] _BaseMap("", 2D) = "white" {}
        [HideInInspector] _BaseColor("", Color) = (1,1,1,1)
        [HideInInspector] _Cutoff("", Float) = 0
        [HideInInspector] _BumpScale("", Float) = 1
        [HideInInspector] _Smoothness("", Float) = 0.1
        [HideInInspector] _Cull("", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Litter); TEXTURE2D(_LitterN); TEXTURE2D(_Moss); TEXTURE2D(_MossN); TEXTURE2D(_Path); TEXTURE2D(_PathN);
            SAMPLER(sampler_Litter);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half _Cutoff, _Meters, _Bump, _Cull;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float fog : TEXCOORD2; };
            V vert(A i)
            {
                V v; v.w = TransformObjectToWorld(i.p.xyz); v.p = TransformWorldToHClip(v.w); v.n = TransformObjectToWorldNormal(i.n);
                v.c = i.c; v.fog = ComputeFogFactor(v.p.z); return v;
            }
            half4 both(TEXTURE2D_PARAM(t, s), float2 uv) // dos escalas giradas: no se ve la repetición
            {
                float2 far = float2(uv.x * 0.8 - uv.y * 0.6, uv.x * 0.6 + uv.y * 0.8) * 0.37;
                return lerp(SAMPLE_TEXTURE2D(t, s, uv), SAMPLE_TEXTURE2D(t, s, far), 0.38);
            }
            half4 frag(V i) : SV_Target
            {
                float2 uv = i.w.xz / _Meters;
                half3 litter = both(TEXTURE2D_ARGS(_Litter, sampler_Litter), uv).rgb;
                half3 moss = both(TEXTURE2D_ARGS(_Moss, sampler_Litter), uv * 1.2).rgb;
                half3 track = both(TEXTURE2D_ARGS(_Path, sampler_Litter), uv * 0.9).rgb;
                half broken = Luminance(litter) * 2.2 - 0.25;                       // el borde sigue la textura, no una línea
                half path = smoothstep(0.35, 0.65, i.c.r + broken * 0.35 * (1 - abs(i.c.r * 2 - 1)));
                half green = smoothstep(0.35, 0.70, i.c.g + broken * 0.3) * (1 - path);
                half3 col = lerp(lerp(litter, moss, green), track, path);
                half wet = i.c.b;
                col *= lerp(1, 0.42, wet);
                half3 nt = UnpackNormalScale(lerp(lerp(SAMPLE_TEXTURE2D(_LitterN, sampler_Litter, uv), SAMPLE_TEXTURE2D(_MossN, sampler_Litter, uv * 1.2), green), SAMPLE_TEXTURE2D(_PathN, sampler_Litter, uv * 0.9), path), _Bump * lerp(1, 0.4, wet));
                float3 n = normalize(i.n), tx = normalize(cross(n, float3(0, 0, 1)) * -1), tz = cross(tx, n);
                tx = normalize(float3(1, 0, 0) - n * n.x); tz = normalize(float3(0, 0, 1) - n * n.z);
                InputData d = (InputData)0;
                d.positionWS = i.w;
                d.normalWS = normalize(tx * nt.x + tz * nt.y + n * nt.z);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.w);
                d.shadowCoord = TransformWorldToShadowCoord(i.w);
                d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.p);
                d.shadowMask = half4(1, 1, 1, 1);
                SurfaceData s = (SurfaceData)0;
                s.albedo = col; s.occlusion = 1; s.alpha = 1; s.normalTS = nt;
                s.smoothness = lerp(lerp(0.08, 0.24, path), 0.62, wet);
                half4 o = UniversalFragmentPBR(d, s);
                return half4(MixFog(o.rgb, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
