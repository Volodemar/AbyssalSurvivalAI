Shader "Abyss/WaterColumn"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Ocean.hlsl"
            struct V { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
            V Vert(float3 pos:POSITION)
            {
                V o;
                o.pos = TransformObjectToHClip(pos);
                o.ray = pos;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float3 d = normalize(i.ray);
                float2 surface = d.xz*12/max(.12,d.y);
                half3 col = Water(d);
                col += half3(.16,.29,.26)*Caustic(surface)*smoothstep(.35,.9,d.y);
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
