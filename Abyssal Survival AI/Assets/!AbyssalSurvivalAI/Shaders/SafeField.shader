Shader "Abyss/SafeField"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 w:TEXCOORD1; };
            V Vert(float3 pos:POSITION)
            {
                V o;
                o.local=pos;
                o.w=TransformObjectToWorld(pos);
                o.pos=TransformWorldToHClip(o.w);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float3 n = normalize(i.local);
                float3 eye = TransformWorldToObject(_WorldSpaceCameraPos);
                float rim = pow(1-abs(dot(normalize(i.local-eye),n)),3);
                float2 uv = float2(atan2(n.z,n.x)*12.732395,asin(clamp(n.y,-1,1))*12.732395);
                float2 stripe = abs(frac(uv+.5)-.5);
                float grid = 1.0-smoothstep(.0,.032,min(stripe.x,stripe.y));
                float scan = pow(saturate(.5+.5*cos(n.y*13-_Time.y*1.9)),28);
                float band = 1.0-smoothstep(.003,.011,abs(n.y));
                float near = 1-smoothstep(.02,.23,abs(length(eye)-.5));
                float visibility = 1-smoothstep(42,94,distance(_WorldSpaceCameraPos,i.w));
                float energy = .003 + .29*rim + (.18+.24*near)*band + (.006+.098*near)*grid + (.018+.09*near)*scan;
                return half4(.035,.91,.74,energy*visibility);
            }
            ENDHLSL
        }
    }
}
