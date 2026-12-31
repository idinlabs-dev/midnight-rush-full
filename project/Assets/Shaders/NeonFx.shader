// Midnight Rush - NeonFx.shader : unlit partikel/efek untuk URP (asap, percikan, api nitro, halo).
// Aditif : _SrcBlend=5 (SrcAlpha), _DstBlend=1 (One),  _FogToBlack=1
// Alpha  : _SrcBlend=5 (SrcAlpha), _DstBlend=10 (OneMinusSrcAlpha), _FogToBlack=0
// Warna HDR lewat _Tint (warna vertex partikel dibatasi 0..1, jadi intensitas > 1 taruh di sini).
Shader "MidnightRush/NeonFx"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        [HDR] _Tint ("Tint (HDR)", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 1
        _FogToBlack ("Fog ke hitam (1 = aditif)", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off

        Pass
        {
            Name "NeonFx"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _Tint;
                half _FogToBlack;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings  { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; half fog : TEXCOORD1; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.color = v.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _Tint * i.color;
                half3 fogged = MixFog(c.rgb, i.fog);
                half3 toBlack = MixFogColor(c.rgb, half3(0,0,0), i.fog);
                c.rgb = lerp(fogged, toBlack, _FogToBlack);
                return c;
            }
            ENDHLSL
        }
    }
}
