// Bayangan kontak (multiply) di bawah bangunan dan pohon.
Shader "MidnightRush/Cikampek/Shadow"
{
    Properties { _BaseMap("Shadow", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = TransformObjectToHClip(v.xyz); o.uv = uv; return o; }
            float4 frag(v2f i) : SV_Target { float s = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r; return float4(s, s, s, 1); }
            ENDHLSL
        }
    }
}
