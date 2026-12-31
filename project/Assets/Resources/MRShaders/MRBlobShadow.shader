// Midnight Rush Day 2 - bayangan kolong lembut (prosedural, tanpa tekstur, tanpa kotak putih).
Shader "MidnightRush/Day2/BlobShadow"
{
    Properties
    {
        _Strength("Kekuatan", Range(0,1)) = 0.82
        _Size("Ukuran quad (x,z meter)", Vector) = (2.8,5.2,0,0)
        _Car("Setengah ukuran mobil (x,z meter)", Vector) = (1.0,2.2,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-30" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Strength; float4 _Size, _Car;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = TransformObjectToHClip(v.vertex.xyz); o.uv = v.uv; return o; }
            float RoundBox(float2 p, float2 b, float r) { float2 q = abs(p) - b + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
            float4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * _Size.xy;
                float d = RoundBox(p, _Car.xy - 0.12, 0.55);
                float soft = 1 - smoothstep(-0.45, 0.36, d);    // penumbra lebar
                float core = 1 - smoothstep(-0.85, 0.02, d);    // inti gelap di bawah sasis
                float a = soft * 0.62 + core * 0.28;
                // titik kontak 4 ban supaya mobil "menapak"
                float2 w = (abs(p) - _Car.xy * float2(0.80, 0.62)) / float2(0.30, 0.46);
                a = max(a, exp(-dot(w, w)) * 0.95);
                // tepi quad selalu 0
                float2 e = smoothstep(0.0, 0.06, i.uv) * smoothstep(0.0, 0.06, 1 - i.uv);
                return float4(0, 0, 0, saturate(a * _Strength) * e.x * e.y);
            }
            ENDHLSL
        }
    }
}
