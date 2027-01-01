// Midnight Rush - kilau aditif: halo lampu, genang cahaya, dan pantulan jalan basah.
Shader "MidnightRush/KotaKilau"
{
    Properties { _MainTex ("Kilau", 2D) = "black" {} }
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
            CBUFFER_END
            float _MRKwMalam;

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; half4 warna : COLOR; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 warna : COLOR; float kabut : TEXCOORD1; };

            V vert(A i)
            {
                V o;
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.uv = i.uv;
                o.warna = i.warna;
                o.kabut = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half k = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                half3 c = i.warna.rgb * (k * i.warna.a * _MRKwMalam);
                c = MixFogColor(c, half3(0, 0, 0), i.kabut);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
