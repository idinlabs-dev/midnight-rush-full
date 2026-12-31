// Midnight Rush - NeonPuddleReflection.shader  v0.2.1
// Pantulan neon palsu / kolam cahaya di aspal basah (quad aditif, tanpa planar reflection).
// v0.2.1: kenapa dulu jadi TRAPESIUM PUTIH:
//   - _BaseMap default "white": kalau tekstur streak tidak terpasang/gagal dimuat, seluruh quad = warna penuh.
//   - _Tint HDR (x2 warna lama) + blend aditif + bloom = kotak menyala bertepi keras.
// Sekarang: tepi dilembutkan secara prosedural (rect lembut atau elips) walau tanpa tekstur,
//   output dibatasi _MaxBright, fresnel bisa dimatikan (untuk glow di bawah mobil).
Shader "MidnightRush/NeonPuddleReflection"
{
    Properties
    {
        _BaseMap ("Streak (gradien, opsional)", 2D) = "white" {}
        [HDR] _Tint ("Warna (HDR)", Color) = (0, 0.9, 1.3, 0.25)
        [Enum(SoftRect,0,Ellipse,1)] _Shape ("Bentuk", Float) = 0
        _EdgeSoft ("Kelembutan tepi", Range(0.05, 0.5)) = 0.35
        _UseFresnel ("Pakai fresnel", Range(0, 1)) = 1
        _RippleAmp ("Amplitudo riak", Range(0, 0.2)) = 0.04
        _RippleFreq ("Frekuensi riak", Float) = 38
        _RippleSpeed ("Kecepatan riak", Float) = 2.2
        _FresnelPow ("Fresnel", Range(0.5, 8)) = 2.0
        _Flicker ("Kedip neon", Range(0, 1)) = 0.1
        _MaxBright ("Batas terang", Range(0.2, 8)) = 2.0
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
                half _Shape, _EdgeSoft, _UseFresnel;
                half _RippleAmp, _RippleFreq, _RippleSpeed, _FresnelPow, _Flicker, _MaxBright;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;      // tiled untuk tekstur
                float2 uv0 : TEXCOORD1;     // 0..1 mentah untuk bentuk
                float3 positionWS : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.uv0 = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv;
                float wob = sin(i.uv0.y * _RippleFreq + t * _RippleSpeed) * 0.6
                          + sin(i.uv0.y * _RippleFreq * 2.37 - t * _RippleSpeed * 1.7 + i.positionWS.x) * 0.4;
                uv.x += wob * _RippleAmp;
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);

                // bentuk lembut prosedural
                float2 q = i.uv0;
                half e = _EdgeSoft;
                half rect = smoothstep(0.0, e, q.x) * smoothstep(1.0, 1.0 - e, q.x)
                          * smoothstep(0.0, e * 0.6, q.y) * smoothstep(1.0, 1.0 - e * 0.6, q.y);
                rect *= 0.75 + 0.25 * sin(q.x * 3.14159);                  // inti lebih terang
                half d = length((q - 0.5) * 2.0);
                half ell = saturate(1.0 - d); ell *= ell;
                half shape = lerp(rect, ell, saturate(_Shape));

                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fres = pow(1.0h - saturate((half)V.y), _FresnelPow);
                fres = lerp(1.0h, max(fres, 0.2h), saturate(_UseFresnel));
                half blink = step(0.93, frac(sin(floor(t * 12.0) * 12.9898 + i.positionWS.x * 0.37) * 43758.5453));
                half flick = 1.0h - _Flicker * blink;

                half4 c = tex * _Tint;
                c.a = saturate(c.a * shape * fres * flick);
                c.rgb = min(c.rgb, _MaxBright.xxx);
                c.rgb = MixFogColor(c.rgb, half3(0, 0, 0), i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
