Shader "Abyss/OvenWindow"
{
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
            V Vert(float3 p:POSITION)
            {
                V o;
                o.pos=TransformObjectToHClip(p);
                o.p=p.xy;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 uv=i.p-float2(.151,.128);
                float2 d=abs(uv);
                float rim=smoothstep(.71,.99,max(d.x/.275,d.y/.23));
                float glare=1-smoothstep(.02,.129,abs(uv.x-.47*uv.y-.148));
                float edgeLight=1-smoothstep(.006,.018,abs(uv.y-.211));
                return half4(float3(.054,.132,.178)+glare*.34+edgeLight*.54,
                             .051+.36*rim+.076*glare+.138*edgeLight);
            }
            ENDHLSL
        }
    }
}
