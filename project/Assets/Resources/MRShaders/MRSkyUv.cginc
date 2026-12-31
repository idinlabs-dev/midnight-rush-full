// Langit equirect bersama (dunia, skybox, pantulan cat mobil)
#ifndef MR_SKYUV
#define MR_SKYUV
TEXTURE2D(_MRW_SkyTex); SAMPLER(sampler_MRW_SkyTex);
float4 _MRW_Look; // eksposur, rotasi, malam, emisi
float3 MRSkySample(float3 d, float lod)
{
    d = normalize(d);
    float2 uv = float2(0.5 - atan2(d.z, d.x) / 6.2831853 + _MRW_Look.y, 0.5 + asin(clamp(d.y, -1, 1)) / 3.14159265);
    float3 c = SAMPLE_TEXTURE2D_LOD(_MRW_SkyTex, sampler_MRW_SkyTex, uv, lod).rgb;
    #ifdef UNITY_COLORSPACE_GAMMA
    c *= c;
    #endif
    return c * _MRW_Look.x;
}
#endif
