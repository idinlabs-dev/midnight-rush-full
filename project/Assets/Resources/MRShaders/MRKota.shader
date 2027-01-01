// Midnight Rush - kota Karawang: unlit + teduh per vertex (uv2.x) + kabut.
// Alpha tekstur = masker lampu jendela (_Emis) atau potongan daun (_Cutoff).
// Malam (_MRKwMalam) dan jalan basah (_Basah) hanya aktif di Jelajah Karawang.
Shader "MidnightRush/Kota"
{
    Properties
    {
        _MainTex ("Tekstur", 2D) = "white" {}
        _Cutoff ("Potong alpha", Float) = 0
        _Emis ("Lampu dari alpha", Float) = 0
        _Basah ("Pantulan basah", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Cutoff, _Emis, _Basah, _Cull;
            CBUFFER_END
            float _MRKwMalam;

            // variasi luas (tambalan, lembap, debu) agar ubin foto tidak terlihat berulang
            float MRAcak(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            // periodik: titik nol dunia digeser kelipatan 1000 m, pola tidak boleh ikut melompat
            float MRSel(float2 i, float periode) { return MRAcak(i - periode * floor(i / periode)); }
            float MRDesir(float2 meter, float perKm)
            {
                float2 p = meter * (perKm / 1000.0);
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(MRSel(i, perKm), MRSel(i + float2(1, 0), perKm), f.x), lerp(MRSel(i + float2(0, 1), perKm), MRSel(i + float2(1, 1), perKm), f.x), f.y);
            }

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float2 teduh : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float teduh : TEXCOORD1; float kabut : TEXCOORD2; float3 dunia : TEXCOORD3; };

            V vert(A i)
            {
                V o;
                o.dunia = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(o.dunia);
                o.uv = i.uv;
                o.teduh = i.teduh.x;
                o.kabut = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(t.a - _Cutoff);
                half lampu = t.a * _Emis;
                half3 ambien = lerp(half3(1.1h, 1.1h, 1.1h), half3(0.86h, 0.88h, 1.02h), _MRKwMalam);
                half3 c = t.rgb * lerp(i.teduh * 0.8h * ambien, half3(1.15h, 1.15h, 1.15h), lampu);
                c *= 0.80h + 0.28h * MRDesir(i.dunia.xz, 90) + 0.14h * MRDesir(i.dunia.xz, 710);
                half basah = _Basah * _MRKwMalam;
                if (basah > 0.001h)
                {
                    float3 v = normalize(_WorldSpaceCameraPos - i.dunia);
                    half f = 1.0h - saturate(v.y);
                    f = f * f * f;
                    // genangan + guratan pantulan lampu toko (murah, tanpa tekstur tambahan)
                    float2 p = i.dunia.xz;
                    half genang = saturate(sin(p.x * 0.23 + sin(p.y * 0.17) * 2.0) * sin(p.y * 0.19 + sin(p.x * 0.11) * 2.0) * 2.0);
                    float lebar = dot(p, float2(UNITY_MATRIX_V[0].x, UNITY_MATRIX_V[0].z));
                    half guratan = saturate(sin(lebar * 1.7) * sin(lebar * 0.61 + 1.3) * 2.5 - 0.6);
                    half3 langit = half3(0.16h, 0.17h, 0.30h);
                    half3 neon = lerp(half3(0.55h, 0.34h, 0.12h), half3(0.14h, 0.34h, 0.55h), saturate(sin(lebar * 0.13) * 2.0 + 0.5));
                    c += basah * f * (langit * (0.5h + genang) + neon * guratan * (0.2h + genang * 0.45h));
                }
                return half4(MixFog(c, i.kabut), 1);
            }
            ENDHLSL
        }
    }
}
