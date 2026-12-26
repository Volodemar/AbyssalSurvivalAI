Shader "Abyss/Reef"
{
    Properties
    {
        _BaseColor("Color", Color)=(1,1,1,1)
        _Motion("Current", Float)=0
        _Glow("Light", Float)=0
        _Rock("Rock", Float)=0
        _Wreck("Wreck", Float)=0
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
                half _Rock;
                half _Wreck;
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
            float Grain(float2 st)
            {
                float2 uv = floor(st);
                float2 f = frac(st);
                f = f*f*(3.0-2.0*f);
                float4 k = dot(uv,float2(74.7,161.9))+float4(0.,74.7,161.9,236.6);
                float4 h = frac(sin(k)*4728.51);
                return lerp(lerp(h.x,h.y,f.x),lerp(h.z,h.w,f.x),f.y);
            }
            half4 Frag(V i, FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                half3 n = normalize(i.n)*IS_FRONT_VFACE(face,1,-1);
                half3 d = normalize(_WorldSpaceCameraPos-i.p);
                half l = saturate(dot(n,half3(-.32,.82,.46)));
                half rim = pow(1-saturate(dot(n,d)),3.0);
                half3 color = i.color*(half3(.35,.47,.59)+l*half3(.79,.76,.62)+_Glow);
                if (_Rock > .5 && i.color.b > i.color.r && i.color.g > i.color.r)
                {
                    float2 uv = frac(i.p.xz/500.0)*500.0 + i.p.y*float2(.45,1.26);
                    float grit = .53*Grain(uv*5.0)+.29*Grain(uv*14.0)+.18*Grain(uv*42.0);
                    float strata = smoothstep(.26,.55,abs(sin(i.p.y*18+grit*6)));
                    color *= (.27+grit*1.38)*(.68+.32*strata);
                    color += half3(.062,.095,.028)*smoothstep(.41,.70,grit)*saturate(n.y);
                }
                if (_Wreck > .5)
                {
                    float2 st = i.p.xz + i.p.y * float2(.51,.91);
                    float salt = Grain(st*2)*.5 + Grain(st*13)*.32 + Grain(st*39)*.18;
                    float streaks = Grain(i.p.xz*float2(7,8)+i.p.y*.62);
                    color *= .56 + salt*.65 + streaks*.31;
                    color = lerp(color, half3(.036,.103,.071), saturate((salt-.57)*4)*saturate(n.y+.32)*.65);
                    color += i.color*smoothstep(.72,.93,i.color.g)*(.75+.19*sin(_Time.y*2));
                }
                color += half3(.031,.076,.099)*rim + l*Caustic(i.p.xz+i.p.y*.22)*half3(.11,.18,.16);
                return half4(Submerge(color,i.p),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
