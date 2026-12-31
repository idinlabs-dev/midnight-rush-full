// Halo lampu & pantulan cahaya di aspal basah (additive, tanpa variant, aman GLES3).
Shader "MidnightRush/V6/Glow"
{
    Properties
    {
        _BaseMap("Base", 2D) = "black" {}
        _Col("Color (linear)", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Col;
            CBUFFER_END
            float4 _MRW_Fog;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float2 uv : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                o.wp = TransformObjectToWorld(v.vertex.xyz);
                o.pos = TransformWorldToHClip(o.wp);
                o.uv = v.uv;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float g = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r;
                #ifdef UNITY_COLORSPACE_GAMMA
                g *= g;
                #endif
                float d = distance(i.wp, _WorldSpaceCameraPos) * _MRW_Fog.w;
                float3 c = _Col.rgb * g * g * exp(-d * d * 0.5);
                #ifdef UNITY_COLORSPACE_GAMMA
                c = sqrt(c);
                #endif
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
