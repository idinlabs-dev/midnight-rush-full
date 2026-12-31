Shader "MidnightRush/V4/Building"
{
    Properties { _BaseColor("Color", Color) = (0.05,0.06,0.1,1) }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MRCommon.cginc"
            float4 _BaseColor;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal); return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 N = normalize(i.n);
                float nl = saturate(dot(N, normalize(_MR_SunDir.xyz)));
                float3 wall = _BaseColor.rgb * (_MR_Amb.rgb * 1.4 + _MR_SunColor.rgb * nl);
                if (abs(N.y) > 0.5) return float4(mrFog(wall, i.wp), 1);
                float2 t = normalize(float2(-N.z, N.x));
                float u = dot(i.wp.xz, t), v = i.wp.y;
                float plane = floor(dot(i.wp.xz, N.xz) * 0.5 + 0.5);   // tetap per dinding
                float hb = mrHash(float2(plane, floor(N.x * 7 + N.z * 13)));
                float2 g = float2(u / 2.6, v / 3.3);
                float2 id = floor(g), f = frac(g);
                float aa = saturate(distance(i.wp, _WorldSpaceCameraPos) / 220);
                float shape = step(0.14, f.x) * step(f.x, 0.86) * step(0.22, f.y) * step(f.y, 0.84);
                float r = mrHash(id + hb * 37);
                float lit = step(0.64, r);
                float hc = mrHash(float2(floor(g.y / 5), hb * 91));
                float3 wc = hc < 0.55 ? float3(1.0, 0.68, 0.34) : hc < 0.82 ? float3(0.36, 0.68, 1.0) : float3(0.85, 0.35, 0.95);
                float3 glass = lerp(_MR_Horizon.rgb, _MR_Zenith.rgb, saturate(v / 60)) * 0.55;
                float3 win = lerp(glass, wc * (0.45 + 0.55 * mrHash(id * 3.1 + hb)), lit * saturate(_MR_Night + 0.05));
                float3 avg = lerp(wall, lerp(glass, wc * 0.7, 0.36 * _MR_Night), 0.46);
                float3 c = lerp(lerp(wall, win, shape), avg, aa);
                // lantai dasar: etalase toko terang
                if (v < 4.2)
                {
                    float shop = floor(u / 6);
                    float3 sc = mrHash(float2(shop, hb)) < 0.5 ? _MR_NeonA.rgb : _MR_NeonB.rgb;
                    float inner = step(0.06, frac(u / 6)) * step(v, 3.2) * step(0.3, v);
                    c = lerp(wall, lerp(float3(0.9, 0.62, 0.34), sc, 0.45) * (0.35 + 0.25 * step(0.5, frac(u / 1.5))), inner * _MR_Night);
                    c += sc * step(3.45, v) * step(v, 3.75) * 1.2 * _MR_Night;
                }
                // pipa neon vertikal
                float strip = step(0.82, mrHash(float2(floor(u / 9), hb * 3))) * step(abs(frac(u / 9) - 0.5), 0.018) * step(6, v) * step(v, 16 + 40 * hb);
                c += (hb < 0.5 ? _MR_NeonA.rgb : _MR_NeonB.rgb) * strip * 1.6 * _MR_Night;
                return float4(mrTone(mrFog(c, i.wp)), 1);
            }
            ENDHLSL
        }
    }
}
