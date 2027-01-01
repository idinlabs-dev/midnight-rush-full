Shader "MidnightRush/V4/Sky"
{
    Properties { _City("City", Float) = 1 _Ridge("Ridge", Float) = 0 _Mesa("Mesa", Float) = 0 _Stars("Stars", Float) = 1 _Cloud("Cloud", Float) = 0.6
        _CloudColor("CloudColor", Color) = (0.15,0.14,0.25,1) _RidgeColor("RidgeColor", Color) = (0.05,0.08,0.1,1)
        _Pano("Panorama foto", 2D) = "black" {} _PanoOn("Pakai panorama", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MRCommon.cginc"
            float _City, _Ridge, _Mesa, _Stars, _Cloud; float4 _CloudColor, _RidgeColor;
            sampler2D _Pano; float _PanoOn;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(float4 v : POSITION) { v2f o; o.pos = UnityObjectToClipPos(v); o.dir = v.xyz; return o; }

            // satu lapis skyline: a = azimut 0..1, e = elevasi (tan)
            void City(float a, float e, float cols, float minH, float maxH, float seed, float3 body, float winAmt, inout float3 c)
            {
                float x = a * cols, id = floor(x), fx = frac(x);
                float r = mrHash(float2(id, seed));
                float h = minH + (maxH - minH) * r * r;
                float w = 0.36 + 0.14 * mrHash(float2(id, seed + 3));
                float tower = step(abs(fx - 0.5), w);
                float spire = step(0.86, r) * step(abs(fx - 0.5), 0.035) * step(e, h * 1.35);
                if ((tower > 0 && e < h) || spire > 0)
                {
                    float3 col = body;
                    float2 g = float2(fx * 9, e * 260);
                    float2 gf = frac(g);
                    float lit = step(0.66, mrHash(floor(g) + float2(id * 13.1, seed)));
                    float win = lit * step(0.25, gf.x) * step(gf.x, 0.75) * step(0.3, gf.y) * step(gf.y, 0.75);
                    float hue = mrHash(float2(id, seed + 7));
                    float3 wc = hue < 0.5 ? float3(1.0, 0.72, 0.38) : hue < 0.78 ? float3(0.45, 0.75, 1.0) : float3(0.9, 0.4, 1.0);
                    col += wc * win * winAmt;
                    // garis neon tepi gedung & puncak
                    float edge = step(w - 0.035, abs(fx - 0.5)) * step(0.72, mrHash(float2(id, seed + 11)));
                    float cap = step(h - 0.004, e) * step(0.55, mrHash(float2(id, seed + 13)));
                    col += (hue < 0.55 ? _MR_NeonA.rgb : _MR_NeonB.rgb) * (edge + cap + spire) * winAmt;
                    c = lerp(col, c, saturate(0.25 - e * 3));
                }
            }

            float Ridge(float a, float seed)
            {
                float t = a * 6.2831853;
                return 0.55 + 0.22 * sin(t * 3 + seed) + 0.13 * sin(t * 7 + seed * 2.3) + 0.07 * sin(t * 17 + seed * 4.1) + 0.035 * sin(t * 41 + seed);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                float a = atan2(d.x, d.z) / 6.2831853 + 0.5;
                float e = y / max(length(d.xz), 0.001);
                if (_PanoOn > 0.5)
                {
                    // langit foto: diulang cermin 3x keliling agar tanpa sambungan; cakrawala di v = 0.22
                    float pu = abs(frac(a * 1.5) * 2.0 - 1.0);
                    float pv = 0.22 + asin(clamp(y, -1.0, 1.0)) / 0.95;
                    float3 f = tex2Dlod(_Pano, float4(pu, clamp(pv, 0.004, 0.996), 0, 0)).rgb;
                    float3 puncak = tex2Dlod(_Pano, float4(0.5, 0.99, 0, 5)).rgb;
                    f = lerp(f, puncak, smoothstep(0.75, 1.0, pv));
                    if (y < 0) f = lerp(f, _MR_Fog.rgb, saturate(-y * 10));
                    return float4(f, 1);
                }
                float3 c = lerp(_MR_Horizon.rgb, _MR_Zenith.rgb, pow(saturate(y * 2.2), 0.6));
                float sd = saturate(dot(d, normalize(_MR_SunDir.xyz)));
                c += _MR_SunColor.rgb * (pow(sd, 6) * 0.35 + pow(sd, 60) * 0.5) * (1 - _MR_Night * 0.7);
                c += _MR_SunColor.rgb * smoothstep(0.9993, 0.9997, sd) * 2;
                if (y > 0)
                {
                    float2 cp = d.xz / (y + 0.12);
                    float cl = smoothstep(0.45, 0.85, mrFbm(cp * 1.3 + _Time.y * 0.004));
                    cl *= _Cloud * saturate(y * 7);
                    c = lerp(c, _CloudColor.rgb + _MR_SunColor.rgb * pow(sd, 4) * 0.5, cl);
                    float2 sp = cp * 90;
                    float s = step(0.996, mrHash(floor(sp))) * smoothstep(0.45, 0.1, length(frac(sp) - 0.5));
                    c += s * _Stars * (1 - cl) * saturate(y * 4);
                }
                if (_Ridge > 0.5)
                {
                    float h1 = Ridge(a, 1.7) * 0.17;
                    float h2 = Ridge(a, 4.2) * 0.095;
                    if (_Mesa > 0.5) { h1 = floor(Ridge(a, 2.0) * 7) / 7 * 0.14; h2 = floor(Ridge(a, 5.0) * 6) / 6 * 0.085; }
                    float3 far = lerp(_RidgeColor.rgb, _MR_Horizon.rgb, 0.55);
                    if (e < h1) c = far + _MR_SunColor.rgb * 0.08 * pow(sd, 3);
                    float strata = 1 + _Mesa * 0.18 * sin(e * 700);
                    if (e < h2) c = lerp(_RidgeColor.rgb, _MR_Horizon.rgb, 0.18) * strata;
                }
                if (_City > 0.5 && e > -0.02)
                {
                    City(a, e, 130, 0.035, 0.19, 1.0, lerp(_MR_Horizon.rgb, float3(0.02, 0.03, 0.08), 0.6), 0.55, c);
                    City(a + 0.0031, e, 84, 0.015, 0.14, 9.0, float3(0.008, 0.012, 0.03), 0.95 * saturate(_MR_Night + 0.25), c);
                }
                // cahaya kota / haze di cakrawala
                c += lerp(_MR_NeonA.rgb, _MR_NeonB.rgb, 0.5 + 0.5 * sin(a * 25.13)) * exp(-abs(y) * 24) * 0.22 * _MR_Night;
                if (y < 0) c = lerp(_MR_Fog.rgb, _MR_Ground.rgb, saturate(-y * 8));
                return float4(mrTone(c), 1);
            }
            ENDHLSL
        }
    }
}
