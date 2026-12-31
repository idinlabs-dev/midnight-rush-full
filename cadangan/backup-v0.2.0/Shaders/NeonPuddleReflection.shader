// Midnight Rush - NeonPuddleReflection.shader
// Pantulan neon palsu di aspal basah (trik standar game balap mobile: tanpa planar reflection).
// Pasang pada quad "streak" yang sudah dibuat Track.cs (PantulanCyan/Magenta/Hangat, KolamCahaya).
// - riak air: UV bergoyang sepanjang arah jalan
// - fresnel: pantulan makin kuat saat kamera rendah/menyapu (seperti aspal basah asli)
// - kedip neon sesekali
Shader "MidnightRush/NeonPuddleReflection"
{
    Properties
    {
        _BaseMap ("Streak (gradien)", 2D) = "white" {}
        [HDR] _Tint ("Warna (HDR)", Color) = (0, 1.6, 2.2, 0.35)
        _RippleAmp ("Amplitudo riak", Range(0, 0.2)) = 0.045
        _RippleFreq ("Frekuensi riak", Float) = 38
        _RippleSpeed ("Kecepatan riak", Float) = 2.2
        _FresnelPow ("Fresnel", Range(0.5, 8)) = 2.5
        _Flicker ("Kedip neon", Range(0, 1)) = 0.15
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Offset -1, -1

        Pass
        {
            Name "NeonPuddle"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Tint;
                half _RippleAmp, _RippleFreq, _RippleSpeed, _FresnelPow, _Flicker;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings  { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half fog : TEXCOORD2; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv;
                float wob = sin(uv.y * _RippleFreq + t * _RippleSpeed) * 0.6
                          + sin(uv.y * _RippleFreq * 2.37 - t * _RippleSpeed * 1.7 + i.positionWS.x) * 0.4;
                uv.x += wob * _RippleAmp;

                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fres = pow(1.0h - saturate((half)V.y), _FresnelPow);   // normal aspal = atas
                half blink = step(0.93, frac(sin(floor(t * 12.0) * 12.9898 + i.positionWS.x * 0.37) * 43758.5453));
                half flick = 1.0h - _Flicker * blink;

                half4 c = tex * _Tint;
                c.a *= fres * flick;
                c.rgb = MixFogColor(c.rgb, half3(0, 0, 0), i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
