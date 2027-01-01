// Midnight Rush - kota Karawang: unlit + teduh per vertex (uv2.x) + kabut.
// Alpha tekstur = masker lampu jendela (_Emis) atau potongan daun (_Cutoff).
Shader "MidnightRush/Kota"
{
    Properties
    {
        _MainTex ("Tekstur", 2D) = "white" {}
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Cutoff, _Emis, _Cull;
            CBUFFER_END

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; float2 teduh : TEXCOORD1; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float teduh : TEXCOORD1; float kabut : TEXCOORD2; };

            V vert(A i)
            {
                V o;
                o.pos = TransformObjectToHClip(i.pos.xyz);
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
                half3 c = t.rgb * lerp(i.teduh * 0.8h, 1.15h, lampu);
                return half4(MixFog(c, i.kabut), 1);
            }
            ENDHLSL
        }
    }
}
