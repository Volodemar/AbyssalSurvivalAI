Shader "Abyss/Preview"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 world:TEXCOORD1; half3 normal:TEXCOORD2; half3 color:COLOR; };
            V Vert(float3 p:POSITION,float3 n:NORMAL,half4 c:COLOR)
            {
                V o;
                o.local=p;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n);
                o.color=c.rgb;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float3 n=normalize(i.normal);
                float3 eye=normalize(_WorldSpaceCameraPos-i.world);
                float rim=pow(1-saturate(dot(n,eye)),2.35);
                float3 p=i.local*5;
                float3 cell=abs(frac(p+.5)-.5)/max(fwidth(p),.0001);
                float3 ink=(1-smoothstep(.15,.95,cell))*(1-pow(abs(n),6));
                float grid=max(ink.x,max(ink.y,ink.z));
                float scan=pow(saturate(cos(i.local.y*4-_Time.y*2)),30);
                half3 tint=half3(.055,.48,.40)+i.color*half3(.18,.32,.32);
                half3 light=tint*(.61+.28*n.y)+half3(.46,1,.91)*(.46*grid+1.65*rim+.37*scan);
                return half4(light,saturate(.31+rim+.18*grid+.14*scan));
            }
            ENDHLSL
        }
    }
}
