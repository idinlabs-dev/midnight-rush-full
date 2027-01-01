// PBR ringan arena Cikampek-Purwakarta: albedo + normal + ARM (AO/rough/metal),
// matahari GGX, pantulan langit HDRI, AO vertex, variasi makro, angin, ACES, kabut.
// Tanpa keyword varian.
Shader "MidnightRush/Cikampek/Pbr"
{
    Properties
    {
        _BaseMap("Base", 2D) = "white" {}
        _BumpMap("Normal", 2D) = "bump" {}
        _ArmMap("AO Rough Metal", 2D) = "white" {}
        _Col("Color (linear)", Vector) = (1,1,1,1)
        _Params("rough metal normal cut", Vector) = (0.8,0,0,0)
        _Glow("glow: batas uv.y, kekuatan (0 = mati)", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "MRSkyUv.cginc"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_ArmMap); SAMPLER(sampler_ArmMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Col, _Params, _Glow;
            CBUFFER_END
            float4 _MRW_SunDir, _MRW_Sun, _MRW_AmbSky, _MRW_AmbGround, _MRW_Fog;

            // variasi skala besar supaya tanah/rumput/aspal tidak terlihat berulang
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            // kurva film ACES (pendekatan Narkowicz), tampilan sinematik ala Unreal
            float3 Aces(float3 x) { return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float ao : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                o.wp = TransformObjectToWorld(v.vertex.xyz);
                if (_Params.w > 0.5)   // daun/ilalang bergoyang ditiup angin
                {
                    float sway = sin(_Time.y * 1.6 + o.wp.x * 0.45 + o.wp.z * 0.61) * 0.035 * saturate(o.wp.y * 0.25);
                    o.wp.xz += float2(sway, sway * 0.6);
                }
                o.pos = TransformWorldToHClip(o.wp);
                o.n = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv; o.ao = v.color.r;
                return o;
            }

            float3 Bump(float3 N, float3 wp, float2 uv)
            {
                float3 t = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv).xyz * 2 - 1;
                float3 dp1 = ddx(wp), dp2 = ddy(wp);
                float2 du1 = ddx(uv), du2 = ddy(uv);
                float3 p2 = cross(dp2, N), p1 = cross(N, dp1);
                float3 T = p2 * du1.x + p1 * du2.x, B = p2 * du1.y + p1 * du2.y;
                float m = max(dot(T, T), dot(B, B));
                if (m < 1e-12) return N;
                float s = rsqrt(m);
                return normalize(T * s * t.x + B * s * t.y + N * t.z);
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                bool cut = _Params.w > 0.5;
                if (cut) clip(tex.a - 0.45);
                #ifdef UNITY_COLORSPACE_GAMMA
                tex.rgb *= tex.rgb;
                #endif
                float3 base = tex.rgb * _Col.rgb;
                float3 arm = SAMPLE_TEXTURE2D(_ArmMap, sampler_ArmMap, i.uv).rgb;
                float rough = clamp(arm.g * _Params.x, 0.06, 1.0), metal = _Params.y;

                float3 V = normalize(_WorldSpaceCameraPos - i.wp);
                float3 N = normalize(i.n);
                if (!cut && dot(N, V) < 0) N = -N;
                if (i.wp.y < 0.4 && i.n.y > 0.9)
                {
                    float macro = Noise(i.wp.xz * 0.071) * 0.65 + Noise(i.wp.xz * 0.31) * 0.35;
                    base *= 0.76 + 0.48 * macro;
                }
                if (_Params.z > 0.5) N = Bump(N, i.wp, i.uv);
                float3 L = _MRW_SunDir.xyz;
                float nl = saturate(dot(N, L));
                if (cut) nl = nl * 0.65 + 0.3;   // daun tembus cahaya
                float NoV = saturate(dot(N, V)) + 1e-4;

                float ao = i.ao * lerp(1.0, arm.r, 0.8);
                float3 amb = lerp(_MRW_AmbGround.rgb, _MRW_AmbSky.rgb, N.y * 0.5 + 0.5);
                float3 F0 = lerp(float3(0.04, 0.04, 0.04), base, metal);
                float3 c = base * (1 - metal) * (amb + _MRW_Sun.rgb * nl) * ao;

                float3 H = normalize(L + V);
                float nh = saturate(dot(N, H)), vh = saturate(dot(V, H));
                float a2 = rough * rough; a2 *= a2;
                float d = nh * nh * (a2 - 1) + 1;
                float D = a2 / max(3.14159 * d * d, 1e-5);
                float k = (rough + 1) * (rough + 1) / 8;
                float G = 1.0 / ((NoV * (1 - k) + k) * (saturate(dot(N, L)) * (1 - k) + k) * 4);
                float3 F = F0 + (1 - F0) * pow(1 - vh, 5);
                if (!cut) c += min(D * G * F, 8.0) * _MRW_Sun.rgb * saturate(dot(N, L));

                if (!cut)
                {
                    float3 env = MRSkySample(reflect(-V, N), rough * 7.0);
                    env = lerp(env, amb, saturate(rough * 1.2));
                    float3 Fe = F0 + (max(1 - rough, F0.r) - F0) * pow(1 - NoV, 5);
                    c += env * Fe * ao;
                }

                // lampu/etalase arena malam: bagian atlas di bawah batas memancar sendiri (tanpa draw call tambahan)
                c += base * (_Glow.y * step(i.uv.y, _Glow.x));

                float fd = distance(i.wp, _WorldSpaceCameraPos) * _MRW_Fog.w;
                float glow = pow(saturate(dot(-V, L)), 6);   // kabut hangat ke arah matahari
                float3 fog = _MRW_Fog.rgb + float3(0.30, 0.20, 0.08) * glow;
                c = lerp(fog, c, exp(-fd * fd));
                c = Aces(c * 0.92);
                #ifdef UNITY_COLORSPACE_GAMMA
                c = sqrt(c);
                #endif
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
