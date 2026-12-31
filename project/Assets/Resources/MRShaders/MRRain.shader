Shader "MidnightRush/V4/Rain"
{
    Properties { _Amount("Amount", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "MRCommon.cginc"
            float _Amount;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; return o; }
            float h(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float layer(float2 uv, float cols, float speed)
            {
                float2 p = float2((uv.x - (uv.x - 0.5) * (1 - uv.y) * 0.25) * cols, uv.y * 3.2 + _Time.y * speed);
                p.y += h(float2(floor(p.x), 1.3)) * 7;
                float2 id = floor(p), f = frac(p);
                return step(0.86, h(id)) * smoothstep(0.07, 0.0, abs(f.x - 0.5)) * f.y * (1 - f.y) * 3;
            }
            float4 frag(v2f i) : SV_Target
            {
                float r = layer(i.uv, 70, 6) * 0.6 + layer(i.uv, 130, 4.5) * 0.35;
                return float4(float3(0.35, 0.45, 0.65) * r * 0.16 * _Amount, 1);
            }
            ENDHLSL
        }
    }
}
