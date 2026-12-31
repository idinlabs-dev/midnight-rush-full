Shader "MidnightRush/V4/Surface"
{
    Properties
    {
        _BaseMap("Base", 2D) = "white" {}
        _BaseColor("Color", Color) = (0.5,0.5,0.5,1)
        [HDR] _EmissionColor("Emission", Color) = (0,0,0,1)
        _Detail("Detail", Float) = 0.35
        _Strata("Strata", Float) = 0
        _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MRCommon.cginc"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); float4 _BaseMap_ST;
            float4 _BaseColor, _EmissionColor; float _Detail, _Strata;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal); o.uv = TRANSFORM_TEX(v.uv, _BaseMap); return o;
            }
            float4 frag(v2f i, float facing : VFACE) : SV_Target
            {
                float3 N = normalize(i.n) * (facing > 0 ? 1 : -1);
                float3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                float n = mrFbm(i.wp.xz * 0.35 + i.wp.y * 0.21) - 0.5;
                base *= 1 + n * _Detail * 2;
                base *= 1 + _Strata * 0.22 * sin(i.wp.y * 1.7 + mrNoise(i.wp.xz * 0.05) * 5);
                float nl = saturate(dot(N, normalize(_MR_SunDir.xyz)));
                float3 amb = lerp(_MR_AmbGround.rgb, _MR_Amb.rgb, N.y * 0.5 + 0.5);
                float3 c = base * (amb * 1.35 + _MR_SunColor.rgb * nl * 1.15) + _EmissionColor.rgb;
                float3 V = normalize(_WorldSpaceCameraPos - i.wp);
                c += _MR_Horizon.rgb * pow(1 - saturate(dot(N, V)), 4) * 0.12;
                return float4(mrTone(mrFog(c, i.wp)), 1);
            }
            ENDHLSL
        }
    }
}
