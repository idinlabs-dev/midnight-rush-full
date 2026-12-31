// Midnight Rush Day 2 - lapisan detail aspal Pegunungan/Gurun: butiran, tambalan, retakan,
// jalur ban, dan debu tipis di tepi jalan. uv.x = meter dari tengah, uv.y = meter sepanjang trek.
Shader "MidnightRush/Day2/RoadDetail"
{
    Properties
    {
        _Half("Setengah lebar jalan", Float) = 5
        _Dust("Warna debu (linear)", Vector) = (0.45,0.27,0.13,1)
        _DustAmount("Jumlah debu", Range(0,1)) = 0.8
    }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Half, _DustAmount; float4 _Dust;
            float4 _MRW_Sun, _MRW_AmbSky, _MRW_Fog;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.wp = TransformObjectToWorld(v.vertex.xyz); o.pos = TransformWorldToHClip(o.wp); o.uv = v.uv; return o; }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            float Fbm(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.13) * 0.30 + Noise(p * 4.37) * 0.15; }
            float4 frag(v2f i) : SV_Target
            {
                float x = i.uv.x, y = i.uv.y, ax = abs(x);
                float dist = distance(i.wp, _WorldSpaceCameraPos);
                float dekat = saturate(1 - dist / 55);                       // butiran halus hanya dekat (anti kedip)
                float onRoad = 1 - smoothstep(_Half - 0.15, _Half, ax);

                // aspal: tambalan besar, retakan, jalur ban gelap, butiran
                float tambal = smoothstep(0.58, 0.72, Fbm(float2(x * 0.45, y * 0.11)));
                float crack = 1 - smoothstep(0.0, 0.035, abs(Fbm(float2(x * 1.3, y * 0.55)) - 0.5));
                crack *= smoothstep(0.45, 0.7, Noise(float2(x * 0.3, y * 0.07))) * dekat;
                float lane = abs(ax - _Half * 0.5);
                float tyre = (exp(-pow((lane - 0.78) * 3.2, 2))) * (0.55 + 0.45 * Noise(float2(x, y * 0.2)));
                float dark = saturate(tambal * 0.22 + crack * 0.40 + tyre * 0.20) * onRoad;
                float grain = Hash(floor(float2(x, y) * 22));
                float speck = step(0.90, grain) * 0.20 * dekat * onRoad;       // kerikil terang
                dark = saturate(dark + step(grain, 0.12) * 0.22 * dekat * onRoad);

                // debu di tepi
                float edge = smoothstep(_Half - 1.7, _Half + 0.15, ax) * (1 - smoothstep(_Half + 0.55, _Half + 1.25, ax));
                float dn = Fbm(float2(x * 1.1, y * 0.28)) * 0.75 + Noise(float2(x * 4, y * 2.2)) * 0.25;
                float dust = saturate(edge * smoothstep(0.22, 0.72, dn) * 1.35) * _DustAmount;

                float3 terang = _MRW_AmbSky.rgb + _MRW_Sun.rgb * 0.6;
                float3 dustCol = _Dust.rgb * terang;
                float3 speckCol = float3(0.32, 0.27, 0.21) * terang;
                float a = 1 - (1 - dark) * (1 - speck) * (1 - dust);
                float3 c = lerp(float3(0, 0, 0), speckCol, speck > 0 ? 1 : 0);
                c = lerp(c, dustCol, saturate(dust / max(a, 0.001)));

                float f = dist * _MRW_Fog.w; float fk = exp(-f * f);
                c = lerp(_MRW_Fog.rgb, c, fk);
                a *= saturate(1 - dist / 420);
                #ifdef UNITY_COLORSPACE_GAMMA
                c = sqrt(c);
                #endif
                return float4(c, a);
            }
            ENDHLSL
        }
    }
}
