// Midnight Rush v0.4.1 - warna per-vertex; alpha = kekuatan nyala (jendela, lampu, neon).
Shader "MidnightRush/V4/Life"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "MRCommon.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 col : COLOR; };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.n = UnityObjectToWorldNormal(v.normal); o.col = v.color;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                o.col.rgb = GammaToLinearSpace(o.col.rgb);
                #endif
                return o;
            }
            float4 frag(v2f i, float facing : VFACE) : SV_Target
            {
                float3 N = normalize(i.n) * (facing > 0 ? 1 : -1);
                float nl = saturate(dot(N, normalize(_MR_SunDir.xyz)));
                float3 amb = lerp(_MR_AmbGround.rgb, _MR_Amb.rgb, N.y * 0.5 + 0.5);
                float3 lit = i.col.rgb * (amb * 1.35 + _MR_SunColor.rgb * nl * 1.15);
                float3 glow = i.col.rgb * lerp(0.95, 1.45, _MR_Night);
                float3 c = lerp(lit, glow, i.col.a);
                // benda menyala tetap menembus kabut sedikit
                float3 fogged = mrFog(c, i.wp);
                return float4(mrTone(lerp(fogged, c, i.col.a * 0.3)), 1);
            }
            ENDHLSL
        }
    }
}
