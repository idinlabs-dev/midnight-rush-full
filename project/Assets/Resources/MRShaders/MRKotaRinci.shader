// Midnight Rush - detail kota Karawang: unlit, warna vertex, uv2 = (teduh, pancar).
// _Emis 1: alpha tekstur = masker lampu (atlas "bangun"). _Cutoff > 0: alpha = potongan (atlas "prop").
Shader "MidnightRush/KotaRinci"
{
    Properties
    {
        _MainTex ("Atlas", 2D) = "white" {}
        _Cutoff ("Potong alpha", Float) = 0
        _Emis ("Lampu dari alpha", Float) = 0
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
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Cutoff, _Emis, _Cull;
            CBUFFER_END
            float _MRKwMalam;

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float2 teduh : TEXCOORD1; half4 warna : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 teduh : TEXCOORD1; float kabut : TEXCOORD2; float3 dunia : TEXCOORD3; half3 warna : COLOR; };

            V vert(A i)
            {
                V o;
                o.dunia = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(o.dunia);
                o.uv = i.uv;
                o.teduh = i.teduh;
                o.warna = i.warna.rgb;
                o.kabut = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(t.a - _Cutoff);
                half lampu = saturate(t.a * _Emis + i.teduh.y);
                half3 ambien = lerp(half3(0.95h, 0.95h, 0.95h), half3(0.82h, 0.84h, 1.00h), _MRKwMalam);
                // normal bidang dari turunan posisi: cahaya bulan + pantulan lampu jalan dari bawah
                float3 n = normalize(cross(ddy(i.dunia), ddx(i.dunia)));
                if (dot(n, _WorldSpaceCameraPos - i.dunia) < 0) n = -n;
                half bulan = saturate(dot(n, normalize(float3(0.35, 0.75, -0.55))));
                half3 cahaya = ambien * (0.82h + 0.38h * bulan);
                half bawah = saturate(1.0 - i.dunia.y / 5.5) * (1.0h - abs(n.y)) * _MRKwMalam;
                cahaya += half3(0.22h, 0.13h, 0.05h) * bawah;
                half3 gelap = t.rgb * i.warna * i.teduh.x * cahaya;
                half3 terang = t.rgb * lerp(half3(1, 1, 1), i.warna, 0.35h) * 1.12h;
                half3 c = lerp(gelap, terang, lampu);
                return half4(MixFog(c, i.kabut), 1);
            }
            ENDHLSL
        }
    }
}
