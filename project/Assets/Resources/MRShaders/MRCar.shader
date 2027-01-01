Shader "MidnightRush/V4/Car"
{
    Properties
    {
        _BaseMap("Base", 2D) = "white" {}
        _BaseColor("Color", Color) = (0.5,0.5,0.5,1)
        _Metallic("Metallic", Range(0,1)) = 0.5
        _Smoothness("Smoothness", Range(0,1)) = 0.9
        [HDR] _EmissionColor("Emission", Color) = (0,0,0,1)
        _HueGeser("Geser hue cat garasi", Float) = 0
        _SatKali("Kali saturasi cat garasi", Float) = 1
        _ValKali("Kali terang cat garasi", Float) = 1
        _StripeMode("Livery lawan (0 = polos)", Float) = 0
        _StripeColor("Warna livery", Color) = (1,1,1,1)
        [HideInInspector] _CarSize("Ukuran mobil", Vector) = (2,1.3,4.4,0)
        [HideInInspector] _Lumpur("Lumpur di bodi", Float) = 0
        [HideInInspector] _SrcBlend("s", Float) = 1 [HideInInspector] _DstBlend("d", Float) = 0 [HideInInspector] _ZWrite("z", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Back Blend [_SrcBlend] [_DstBlend] ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MRCommon.cginc"
            #include "MRSkyUv.cginc"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); float4 _BaseMap_ST;
            float4 _BaseColor, _EmissionColor; float _Metallic, _Smoothness;
            float _StripeMode; float4 _StripeColor, _CarSize; float4x4 _CarW2L; float _Lumpur;
            float _HueGeser, _SatKali, _ValKali;
            float MudNoise(float3 p)
            {
                float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                float2 o = float2(37, 17);
                float a = mrHash(i.xy + o * i.z), b = mrHash(i.xy + float2(1, 0) + o * i.z);
                float c = mrHash(i.xy + float2(0, 1) + o * i.z), d = mrHash(i.xy + 1 + o * i.z);
                float e = mrHash(i.xy + o * (i.z + 1)), g = mrHash(i.xy + float2(1, 0) + o * (i.z + 1));
                float h = mrHash(i.xy + float2(0, 1) + o * (i.z + 1)), k = mrHash(i.xy + 1 + o * (i.z + 1));
                return lerp(lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y), lerp(lerp(e, g, f.x), lerp(h, k, f.x), f.y), f.z);
            }
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - i.wp);
                float3 N = normalize(i.n);
                if (dot(N, V) < -0.2) N = -N;               // cermin lantai membalik normal
                float nv = saturate(dot(N, V));
                float3 R = reflect(-V, N);
                float4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                // Cat garasi pada tekstur bodi (material livery mobil baru): geser hue +
                // skala saturasi/terang, gradasi & detail tekstur tetap utuh. Karbon/
                // hitam/putih (saturasi rendah) nyaris tidak berubah.
                if (abs(_HueGeser) > 0.0005 || abs(_SatKali - 1) > 0.0005 || abs(_ValKali - 1) > 0.0005)
                {
                    float3 rgb = saturate(base.rgb);
                    float mx = max(rgb.r, max(rgb.g, rgb.b)), mn = min(rgb.r, min(rgb.g, rgb.b));
                    float d = mx - mn;
                    float h = 0;
                    if (d > 0.00001)
                    {
                        if (mx == rgb.r) h = fmod((rgb.g - rgb.b) / d, 6.0);
                        else if (mx == rgb.g) h = (rgb.b - rgb.r) / d + 2.0;
                        else h = (rgb.r - rgb.g) / d + 4.0;
                        h /= 6.0; if (h < 0) h += 1.0;
                    }
                    float s = mx > 0.00001 ? d / mx : 0;
                    h = frac(h + _HueGeser);
                    s = saturate(s * _SatKali);
                    float v = saturate(mx * _ValKali);
                    float3 p = abs(frac(h + float3(1.0, 2.0/3.0, 1.0/3.0)) * 6.0 - 3.0);
                    base.rgb = v * lerp(float3(1,1,1), saturate(p - 1.0), s);
                }
                // Day 2: livery lawan dalam ruang lokal mobil, menempel mengikuti lekuk bodi
                if (_StripeMode > 0.5)
                {
                    float3 l = mul(_CarW2L, float4(i.wp, 1)).xyz;
                    float ax = abs(l.x), h = l.y / max(_CarSize.y, 0.5), mask = 0;
                    if (_StripeMode < 1.5)       // garis balap ganda di kap, atap, buntut
                        mask = step(0.10, ax) * step(ax, 0.34) * step(0.35, abs(N.y));
                    else if (_StripeMode < 2.5)  // sabuk samping
                        mask = step(_CarSize.x * 0.30, ax) * step(0.30, h) * step(h, 0.48);
                    else                         // atap two-tone
                        mask = step(0.70, h);
                    base.rgb = lerp(base.rgb, _StripeColor.rgb, mask);
                }
                // Bukit Halimun: cipratan lumpur naik dari bawah, lebih tebal di buntut
                float mud = 0;
                if (_Lumpur > 0.001)
                {
                    float3 l = mul(_CarW2L, float4(i.wp, 1)).xyz;
                    float n = MudNoise(l * 5) * 0.65 + MudNoise(l * 17) * 0.35;
                    float rear = saturate(-l.z * 0.3);
                    mud = saturate((_Lumpur * (1.5 + rear * 0.6) - l.y * 1.15 + n * 1.3 - 0.95) * 4);
                    base.rgb = lerp(base.rgb, float3(0.075, 0.042, 0.018) * (0.7 + n), mud);
                    base.a = lerp(base.a, 1, mud * 0.9);
                }
                float3 L = normalize(_MR_SunDir.xyz);
                float wrap = saturate(dot(N, L) * 0.6 + 0.4);
                float3 amb = lerp(_MR_AmbGround.rgb, _MR_Amb.rgb, N.y * 0.5 + 0.5);
                float3 diff = base.rgb * (amb * 1.5 + _MR_SunColor.rgb * wrap * 0.9) * (1 - _Metallic * 0.45);

                // lingkungan studio/kota analitik: mobil TIDAK PERNAH hitam walau probe kosong
                float3 env = R.y > 0 ? lerp(_MR_Horizon.rgb, _MR_Zenith.rgb, saturate(R.y * 1.6)) : lerp(_MR_Horizon.rgb * 0.5, _MR_Ground.rgb, saturate(-R.y * 3));
                env += float3(0.75, 0.8, 0.95) * smoothstep(0.30, 0.42, R.y) * smoothstep(0.66, 0.52, R.y) * 0.8;
                env += float3(0.9, 0.95, 1.0) * smoothstep(0.88, 0.97, R.y) * 0.7;
                // v0.5: saat balap, cat memantulkan langit/kota foto yang sama dengan dunia
                if (_MRW_Look.x > 0) env = MRSkySample(R, (1 - _Smoothness) * 6) * 1.25 + env * 0.3;
                float3 camR = UNITY_MATRIX_V[0].xyz;
                float side = dot(R, camR);
                float band = exp(-abs(R.y - 0.06) * 11);
                env += _MR_NeonA.rgb * band * smoothstep(0.15, 0.7, -side) * 1.3;
                env += _MR_NeonB.rgb * band * smoothstep(0.15, 0.7, side) * 1.3;
                env += (step(0.82, mrHash(floor(float2(atan2(R.z, R.x) * 22, R.y * 30)))) * band) * float3(1.0, 0.7, 0.35) * 0.6;

                float F = 0.045 + 0.955 * pow(1 - nv, 4);
                float3 metalRefl = env * base.rgb * _Metallic * _Smoothness * 1.5;
                float3 coat = env * F * _Smoothness;
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), 8 + 500 * _Smoothness * _Smoothness) * _Smoothness;
                float3 sun = _MR_SunColor.rgb * spec * 1.4;
                float3 rim = lerp(_MR_NeonA.rgb, _MR_NeonB.rgb, saturate(side * 2 + 0.5)) * pow(1 - nv, 3) * 0.55 * _MR_Night * _Smoothness;

                metalRefl *= 1 - mud; coat *= 1 - mud * 0.85; sun *= 1 - mud * 0.8; rim *= 1 - mud;
                float alpha = base.a;
                float3 c = diff * alpha + metalRefl + coat + sun + rim + _EmissionColor.rgb;
                c = mrFog(c, i.wp);
                return float4(mrTone(c), saturate(alpha + F * 0.4 * step(alpha, 0.99)));
            }
            ENDHLSL
        }
    }
}
