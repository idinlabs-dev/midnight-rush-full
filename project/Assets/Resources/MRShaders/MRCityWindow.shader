// Jendela garasi: skyline kota malam + pantulan di teluk (sesuai referensi menu utama)
Shader "MidnightRush/V4/CityWindow"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MRCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; return o; }
            float3 City(float x, float y)
            {
                float3 c = lerp(float3(0.10, 0.10, 0.30), float3(0.006, 0.012, 0.045), saturate(y * 1.5));
                for (int l = 0; l < 2; l++)
                {
                    float cols = l == 0 ? 46 : 27;
                    float px = x * cols + l * 0.37, id = floor(px), fx = frac(px);
                    float r = mrHash(float2(id, l * 17 + 2));
                    float centre = 1 - saturate(abs(x - 0.45) * 1.7);
                    float h = (l == 0 ? 0.22 : 0.08) + r * r * (l == 0 ? 0.55 : 0.42) * (0.35 + centre);
                    if (abs(fx - 0.5) < 0.42 && y < h)
                    {
                        float3 body = l == 0 ? float3(0.02, 0.03, 0.10) : float3(0.006, 0.010, 0.030);
                        float2 g = float2(fx * 8, y * 70), gf = frac(g);
                        float lit = step(0.6, mrHash(floor(g) + id * 7.7)) * step(0.3, gf.x) * step(gf.x, 0.75) * step(0.35, gf.y) * step(gf.y, 0.7);
                        float hue = mrHash(float2(id, 9 + l));
                        float3 wc = hue < 0.4 ? float3(1.0, 0.7, 0.35) : hue < 0.8 ? float3(0.3, 0.75, 1.0) : float3(1.0, 0.25, 0.8);
                        c = body + wc * lit * (l == 0 ? 0.7 : 1.0);
                        c += wc * (step(0.38, abs(fx - 0.5)) * step(0.7, mrHash(float2(id, 4))) + step(h - 0.008, y)) * 0.8;
                    }
                }
                return c;
            }
            float4 frag(v2f i) : SV_Target
            {
                float x = i.uv.x, y = i.uv.y, water = 0.24;
                float3 c;
                if (y > water) c = City(x, y - water);
                else
                {
                    float d = water - y;
                    float wob = (mrNoise(float2(x * 90, y * 160 - _Time.y * 1.5)) - 0.5) * 0.016;
                    c = City(x + wob, d * 1.3) * (0.65 - d * 1.6);
                    c += float3(0.01, 0.02, 0.06);
                }
                c += float3(0.05, 0.65, 0.9) * exp(-abs(y - water) * 120) * 0.6;   // jembatan / promenade
                return float4(mrTone(c), 1);
            }
            ENDHLSL
        }
    }
}
