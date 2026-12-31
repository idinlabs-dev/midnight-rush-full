Shader "MidnightRush/V4/Glow"
{
    Properties { [HDR] _Color("Color", Color) = (1,1,1,1) _Billboard("Billboard", Float) = 0 _Solid("Solid", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MRCommon.cginc"
            float4 _Color; float _Billboard, _Solid;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 size : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                if (_Billboard > 0.5)
                {
                    float3 vp = mul(UNITY_MATRIX_V, float4(wp, 1)).xyz;
                    vp.xy += (v.uv - 0.5) * v.size;
                    o.pos = mul(UNITY_MATRIX_P, float4(vp, 1));
                }
                else o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv; o.wp = wp; return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float a = 1;
                if (_Solid < 0.5) { float d = length(i.uv - 0.5) * 2; a = saturate(1 - d); a = a * a * a * 0.9 + smoothstep(0.22, 0.08, d); }
                float dist = distance(i.wp, _WorldSpaceCameraPos) * _MR_FogDensity * 0.6;
                return float4(_Color.rgb * a * _Color.a * exp(-dist * dist), 1);
            }
            ENDHLSL
        }
    }
}
