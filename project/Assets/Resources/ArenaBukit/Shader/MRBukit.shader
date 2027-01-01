// Shader tunggal arena Bukit Halimun: tanpa keyword varian, tanpa bayangan realtime.
// Warna x AO vertex, cahaya lembut mendung, jalan basah (alpha albedo = basah)
// dengan pantulan langit, daun alpha-test dua sisi, kabut tipis.
Shader "MidnightRush/Bukit/Lumpur"
{
    Properties
    {
        _BaseMap("Base (A = basah / alpha daun)", 2D) = "white" {}
        _BumpMap("Normal jalan", 2D) = "bump" {}
        _Cutoff("Alpha test (0 = padat)", Float) = 0
        _Road("Jalan basah", Float) = 0
        _Sky("Cincin bukit (tanpa cahaya/kabut)", Float) = 0
        [HideInInspector] _ZWrite("z", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float _Cutoff, _Road, _Sky, _ZWrite;
            CBUFFER_END
            float4 _MRB_Fog, _MRB_SunDir;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float ao : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                o.wp = TransformObjectToWorld(v.vertex.xyz);
                if (_Cutoff > 0.01 && _Sky < 0.5)   // daun bergoyang halus
                {
                    float s = sin(_Time.y * 1.3 + o.wp.x * 0.37 + o.wp.z * 0.53) * 0.06 * frac(v.uv.y * 2.0);
                    o.wp.xz += float2(s, s * 0.5);
                }
                o.pos = TransformWorldToHClip(o.wp);
                o.n = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.ao = _Sky > 0.5 ? 1.0 : v.color.r;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                if (_Cutoff > 0.01) clip(tex.a - _Cutoff);
                if (_Sky > 0.5) return float4(tex.rgb, 1);

                float3 V = normalize(_WorldSpaceCameraPos - i.wp);
                float3 N = normalize(i.n);
                if (dot(N, V) < 0) N = -N;
                float wet = 0;
                if (_Road > 0.5)
                {
                    float3 t = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv).xyz * 2 - 1;
                    float3 dp1 = ddx(i.wp), dp2 = ddy(i.wp);
                    float2 du1 = ddx(i.uv), du2 = ddy(i.uv);
                    float3 p2 = cross(dp2, N), p1 = cross(N, dp1);
                    float3 T = p2 * du1.x + p1 * du2.x, B = p2 * du1.y + p1 * du2.y;
                    float m = max(dot(T, T), dot(B, B));
                    wet = saturate((tex.a - 0.35) * 1.4);
                    if (m > 1e-12)
                    {
                        float s = rsqrt(m);
                        N = normalize(lerp(normalize(T * s * t.x + B * s * t.y + N * t.z), N, wet));
                    }
                }
                float3 L = _MRB_SunDir.xyz;
                float light = (_Cutoff > 0.01) ? 0.80 : 0.52 + 0.55 * saturate(dot(N, L));
                float k = light * i.ao * 1.15;
                #ifndef UNITY_COLORSPACE_GAMMA
                k = pow(abs(k), 2.2);          // faktor cahaya ditulis dalam ruang gamma
                #endif
                float3 c = tex.rgb * k;
                if (_Road > 0.5)
                {
                    float fres = 0.05 + 0.75 * pow(1 - saturate(dot(N, V)), 4);
                    c = lerp(c, _MRB_Fog.rgb * 0.95, wet * fres);
                    float3 H = normalize(L + V);
                    c += pow(saturate(dot(N, H)), 90) * wet * 0.35;
                }
                float fd = distance(i.wp, _WorldSpaceCameraPos) * _MRB_Fog.w;
                c = lerp(_MRB_Fog.rgb, c, exp(-fd * fd));
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
