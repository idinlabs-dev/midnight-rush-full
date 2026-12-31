Shader "MidnightRush/V5/Pbr"
{
    Properties
    {
        _BaseMap("Base", 2D) = "white" {}
        _BumpMap("Normal", 2D) = "bump" {}
        _Col("Color (linear)", Vector) = (1,1,1,1)
        _Emis("Emission", Vector) = (0,0,0,0)
        _Params("rough metal emisTex normal", Vector) = (0.8,0,0,0)
        _Flags("cut wet water", Vector) = (0,0,0,0)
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
            CBUFFER_START(UnityPerMaterial)
                float4 _Col, _Emis, _Params, _Flags;
            CBUFFER_END
            float4 _MRW_SunDir, _MRW_Sun, _MRW_AmbSky, _MRW_AmbGround, _MRW_Fog;

            float4 _MR_CarPos[4], _MR_CarDir[4]; float _MR_CarCount;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float ao : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                o.wp = TransformObjectToWorld(v.vertex.xyz);
                o.pos = TransformWorldToHClip(o.wp);
                o.n = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv; o.ao = v.color.r;
                return o;
            }

            // normal map tanpa tangent mesh (kerangka dari turunan layar)
            float3 Bump(float3 N, float3 wp, float2 uv, float strength)
            {
                float3 t = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv).xyz * 2 - 1;
                t.xy *= strength;
                float3 dp1 = ddx(wp), dp2 = ddy(wp);
                float2 du1 = ddx(uv), du2 = ddy(uv);
                float3 p2 = cross(dp2, N), p1 = cross(N, dp1);
                float3 T = p2 * du1.x + p1 * du2.x, B = p2 * du1.y + p1 * du2.y;
                float m = max(dot(T, T), dot(B, B));
                if (m < 1e-12) return N;
                float s = rsqrt(m);
                return normalize(T * s * t.x + B * s * t.y + N * t.z);
            }

            float Hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

            float4 frag(v2f i) : SV_Target
            {
                float rough = _Params.x, metal = _Params.y;
                float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                if (_Flags.x > 0.5) clip(tex.a - 0.45);
                #ifdef UNITY_COLORSPACE_GAMMA
                tex.rgb *= tex.rgb;
                #endif
                float3 base = tex.rgb * _Col.rgb;
                float3 V = normalize(_WorldSpaceCameraPos - i.wp);
                float3 N = normalize(i.n);
                if (dot(N, V) < 0) N = -N;
                if (_Params.w > 0) N = Bump(N, i.wp, i.uv, _Params.w);
                float NoV = saturate(dot(N, V));

                float nl = _Flags.x > 0.5 ? 0.45 : saturate(dot(N, _MRW_SunDir.xyz));
                float3 amb = lerp(_MRW_AmbGround.rgb, _MRW_AmbSky.rgb, N.y * 0.5 + 0.5);
                float3 c = base * (amb + _MRW_Sun.rgb * nl) * (1 - metal * 0.7);

                float3 R = reflect(-V, N);
                float3 env = MRSkySample(R, _Flags.y > 0.5 || _Flags.z > 0.5 ? 2.0 : rough * 7.0);
                env = lerp(env, (_MRW_AmbSky.rgb + _MRW_AmbGround.rgb) * 0.5, saturate(rough * 1.3));
                float fres = pow(1 - NoV, 4);
                c += env * (0.04 + fres * max(0, 0.96 - rough));
                c += env * _Col.rgb * metal * (1 - rough * 0.7);

                // aspal basah: pantulan papan neon memanjang
                if (_Flags.y > 0.5)
                {
                    float az = atan2(R.x, R.z) * 20;
                    float h = Hash(floor(az));
                    float3 lc = h < 0.28 ? float3(0.02, 0.5, 1) : h < 0.52 ? float3(1, 0.04, 0.45) : h < 0.66 ? float3(1, 0.35, 0.05) : float3(0, 0, 0);
                    float band = sin(frac(az) * 3.14159) * max(0, 1 - R.y * 2.6);
                    c += lc * band * (0.07 + fres * 0.9) * 1.3 * _MRW_Look.z;
                    // pantulan lampu belakang (merah) & sorot lampu depan
                    for (int k = 0; k < 4; k++)
                    {
                        if (k >= _MR_CarCount) break;
                        float3 dv = i.wp - _MR_CarPos[k].xyz;
                        if (abs(dv.y) > 2.5) continue;
                        float2 f = _MR_CarDir[k].xz, rr = float2(f.y, -f.x);
                        float along = dot(dv.xz, f), sd = dot(dv.xz, rr);
                        float back = -along - 1.9;
                        if (back > 0 && back < 9)
                        {
                            float s = abs(abs(sd) - 0.66);
                            c += float3(1, 0.02, 0.03) * exp(-s * s * 22) * exp(-back * 0.42) * saturate(back * 1.5) * 0.35 * _MRW_Look.z;
                        }
                        float fr = along - 2.0;
                        if (fr > 0 && fr < 30)
                        {
                            float w = 1.1 + fr * 0.16;
                            c += float3(0.5, 0.6, 0.8) * smoothstep(w, w * 0.35, abs(sd)) * saturate(fr * 0.4) * (1 - fr / 30) * (base + 0.02) * _MRW_Look.z;
                        }
                    }
                }

                float3 e = _Emis.rgb * _MRW_Look.w;
                float ao = i.ao;
                if (_Params.z > 0.5) { c += tex.rgb * e.r; ao = 1; }
                else if (max(e.r, max(e.g, e.b)) > 0) { c += e; ao = 1; }
                c *= ao;

                float d = distance(i.wp, _WorldSpaceCameraPos) * _MRW_Fog.w;
                float fk = exp(-d * d);
                if (max(e.r, max(e.g, e.b)) > 1) fk = pow(abs(fk), 0.4);
                c = lerp(_MRW_Fog.rgb, c, fk);
                float3 hi = 0.75 + 0.25 * (1 - exp(-max(c - 0.75, 0) * 3));
                c = min(c, hi);
                #ifdef UNITY_COLORSPACE_GAMMA
                c = sqrt(c);
                #endif
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
