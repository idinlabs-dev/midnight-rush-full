// Bayangan matahari arena Cikampek: mesh yang sama digambar ulang, digepengkan ke
// tanah searah matahari. Stencil mencegah bayangan menumpuk jadi hitam pekat.
Shader "MidnightRush/Cikampek/SunShadow"
{
    Properties
    {
        _BaseMap("Base", 2D) = "white" {}
        _Params("x y z cut", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry+400" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend DstColor Zero
            Offset -1, -1
            Stencil { Ref 1 ReadMask 1 WriteMask 1 Comp NotEqual Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Params;
            CBUFFER_END
            float4 _MRW_SunDir;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float dist : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = TransformObjectToWorld(v.vertex.xyz);
                const float ground = 0.128;   // tepat di atas paving trotoar (0,12)
                float h = max(wp.y - ground, 0);
                wp -= _MRW_SunDir.xyz * (h / max(_MRW_SunDir.y, 0.2));
                wp.y = ground;
                o.pos = TransformWorldToHClip(wp);
                o.uv = v.uv;
                o.dist = distance(wp, _WorldSpaceCameraPos);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_Params.w > 0.5) clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.45);
                float k = saturate((i.dist - 90) / 70);   // memudar di kejauhan
                return float4(lerp(float3(0.52, 0.56, 0.68), float3(1, 1, 1), k), 1);
            }
            ENDHLSL
        }
    }
}
