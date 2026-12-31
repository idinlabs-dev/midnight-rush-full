Shader "MidnightRush/V4/Road"
{
    Properties { _BaseColor("Color", Color) = (0.03,0.035,0.05,1) _WetScale("Wet", Float) = 1
        [HideInInspector] _SrcBlend("s", Float) = 1 [HideInInspector] _DstBlend("d", Float) = 0 [HideInInspector] _ZWrite("z", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off Blend [_SrcBlend] [_DstBlend] ZWrite [_ZWrite]
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MRCommon.cginc"
            float4 _BaseColor; float _WetScale;
            float4 _MR_CarPos[4], _MR_CarDir[4]; float _MR_CarCount;
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.wp = mul(unity_ObjectToWorld, v).xyz; return o; }

            float4 frag(v2f i) : SV_Target
            {
                float3 wp = i.wp;
                float3 V = normalize(_WorldSpaceCameraPos - wp);
                float dist = distance(_WorldSpaceCameraPos, wp);
                float detail = saturate(1 - dist / 70);
                float grain = (mrNoise(wp.xz * 9) - 0.5) * detail;
                float puddle = smoothstep(0.38, 0.68, mrFbm(wp.xz * 0.11));
                float wet = saturate(_MR_Wet * _WetScale);
                float3 albedo = _BaseColor.rgb * (1 + grain * 0.7 + (mrNoise(wp.xz * 1.3) - 0.5) * 0.3);
                albedo *= 1 - wet * puddle * 0.45;
                float3 c = albedo * (_MR_Amb.rgb + _MR_SunColor.rgb * saturate(_MR_SunDir.y)) * 1.6;

                float2 rip = float2(mrNoise(wp.xz * 2.6 + _Time.y * 0.7), mrNoise(wp.zx * 2.6 - _Time.y * 0.6)) - 0.5;
                float3 N = normalize(float3(rip.x * 0.06 * detail + grain * 0.08, 1, rip.y * 0.06 * detail));
                float3 R = reflect(-V, N);
                float F = 0.06 + 0.94 * pow(1 - saturate(dot(N, V)), 3.5);
                float3 env = lerp(_MR_Horizon.rgb, _MR_Zenith.rgb, saturate(R.y * 2.5));
                // kolom cahaya neon memanjang vertikal (pantulan papan neon di aspal basah)
                float az = atan2(R.x, R.z) * 20;
                float id = floor(az), fx = frac(az);
                float h = mrHash(float2(id, 5.3));
                float3 lc = h < 0.34 ? _MR_NeonA.rgb : h < 0.62 ? _MR_NeonB.rgb : h < 0.8 ? float3(1.0, 0.55, 0.2) : float3(0, 0, 0);
                float col = smoothstep(0, 0.45, fx) * smoothstep(1, 0.55, fx);
                float br = 0.45 + 0.75 * mrNoise(float2(wp.x + wp.z, wp.x - wp.z) * float2(0.35, 0.9));
                env += lc * col * br * saturate(1 - R.y * 2.2) * _MR_Night * 1.5;
                c = lerp(c, env, F * wet * (0.35 + 0.65 * puddle));

                for (int k = 0; k < 4; k++)
                {
                    if (k >= _MR_CarCount) break;
                    float3 dv = wp - _MR_CarPos[k].xyz;
                    if (abs(dv.y) > 2.5) continue;
                    float2 f = _MR_CarDir[k].xz, r = float2(f.y, -f.x);
                    float along = dot(dv.xz, f), side = dot(dv.xz, r);
                    // lampu belakang: dua garis merah memanjang di aspal basah
                    float back = -along - 1.9;
                    if (back > 0 && back < 9)
                    {
                        float s = abs(abs(side + rip.x * 0.25) - 0.66);
                        float streak = exp(-s * s * 22) * exp(-back * 0.42) * saturate(back * 1.5) * saturate((9 - back) * 0.5);
                        c += float3(1.0, 0.025, 0.04) * streak * 0.42 * (0.15 + wet * 0.85) * _MR_Night * (0.55 + 0.6 * br) * _MR_CarDir[k].w;
                    }
                    // lampu depan
                    float fr = along - 2.0;
                    if (fr > 0 && fr < 34)
                    {
                        float wdt = 1.1 + fr * 0.16;
                        float beam = smoothstep(wdt, wdt * 0.35, abs(side)) * saturate(fr * 0.4) * (1 - fr / 34);
                        c += float3(0.55, 0.68, 0.9) * beam * (albedo * 3 + 0.03) * _MR_Night * 1.4;
                    }
                    // neon kolong
                    float2 el = float2(side / 1.45, along / 2.9);
                    c += _MR_NeonA.rgb * exp(-dot(el, el) * 2.6) * 0.22 * _MR_Night;
                }
                c = mrFog(c, wp);
                return float4(mrTone(c), _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
