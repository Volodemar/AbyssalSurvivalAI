Shader "Abyss/Reef"
{
    Properties
    {
        _BaseColor("Color", Color)=(1,1,1,1)
        _Motion("Current", Float)=0
        _Glow("Light", Float)=0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Ocean.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Motion;
                half _Glow;
            CBUFFER_END
            struct A { float3 pos:POSITION; float3 normal:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; half3 color:COLOR; half3 n:TEXCOORD1; };
            V Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o;
                o.p=TransformObjectToWorld(i.pos);
                o.p.x+=_Motion*max(0,i.pos.y)*sin(_Time.y*1.25+o.p.z*.62831853+i.pos.y*.78);
                o.pos=TransformWorldToHClip(o.p);
                o.n=TransformObjectToWorldNormal(i.normal);
                o.color=pow(max(i.color.rgb,0.001),2.1)*_BaseColor.rgb;
                return o;
            }
            half4 Frag(V i, FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                half3 n = normalize(i.n)*IS_FRONT_VFACE(face,1,-1);
                half3 d = normalize(_WorldSpaceCameraPos-i.p);
                half l = saturate(dot(n,half3(-.32,.82,.46)));
                half rim = pow(1-saturate(dot(n,d)),3.0);
                half3 color = i.color*(half3(.35,.47,.59)+l*half3(.79,.76,.62)+_Glow);
                color += half3(.031,.076,.099)*rim + l*Caustic(i.p.xz+i.p.y*.22)*half3(.11,.18,.16);
                return half4(Submerge(color,i.p),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
