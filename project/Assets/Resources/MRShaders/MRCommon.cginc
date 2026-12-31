// Midnight Rush v0.4 - fungsi bersama. Semua shader ada di Resources: tidak ikut ter-strip,
// tanpa multi_compile, tanpa post-processing (aman di Android).
#ifndef MR_COMMON
#define MR_COMMON
// v0.4.2: WAJIB pakai library URP. Dengan UnityCG.cginc (Built-in) mesh bergerak bisa digambar
// memakai matriks objek yang salah: balon/kereta/mobil hias muncul di tengah aspal dan menembus mobil.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#define UnityObjectToClipPos(v) TransformObjectToHClip((v).xyz)
#define UnityObjectToWorldNormal(n) TransformObjectToWorldNormal(n)
#define GammaToLinearSpace(c) SRGBToLinear(c)

float4 _MR_Zenith, _MR_Horizon, _MR_Ground, _MR_NeonA, _MR_NeonB, _MR_SunColor, _MR_Amb, _MR_AmbGround, _MR_Fog;
float4 _MR_SunDir;
float _MR_FogDensity, _MR_Night, _MR_Wet;

float mrHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float mrNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(mrHash(i), mrHash(i + float2(1, 0)), f.x), lerp(mrHash(i + float2(0, 1)), mrHash(i + 1), f.x), f.y);
}
float mrFbm(float2 p) { return mrNoise(p) * 0.55 + mrNoise(p * 2.13) * 0.30 + mrNoise(p * 4.37) * 0.15; }

// highlight digulung halus supaya lampu terang tidak jadi putih rata
float3 mrTone(float3 c) { float3 h = 0.75 + 0.25 * (1 - exp(-max(c - 0.75, 0) * 3)); return lerp(c, h, step(0.75, c)); }

float3 mrFog(float3 c, float3 wp)
{
    float d = distance(wp, _WorldSpaceCameraPos) * _MR_FogDensity;
    return lerp(_MR_Fog.rgb, c, exp(-d * d));
}
#endif
