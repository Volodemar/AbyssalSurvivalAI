Shader "Abyss/Reef"
{
    Properties
    {
        _BaseColor("Color", Color)=(1,1,1,1)
        _Motion("Current", Float)=0
        _Glow("Light", Float)=0
        _Rock("Rock", Float)=0
        _Growth("Growth", Float)=0
        _Focus("Focus", Float)=0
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
                half _Growth;
                half _Focus;
                half _Wreck;
            CBUFFER_END
            float4x4 _HullSpace;
            float3 _HullExtent;
            struct A { float3 pos:POSITION; float3 normal:NORMAL; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; half3 color:COLOR; half3 n:TEXCOORD1; };
            V Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o;
                o.p=TransformObjectToWorld(i.pos);
                o.p.x+=_Motion*max(0,i.pos.y)*sin(_Time.y*1.25+o.p.z*.62831853+i.pos.y*.78);
                if (_Growth > .5 && _HullExtent.x > 0)
                {
                    float3 local=mul(_HullSpace,float4(o.p,1)).xyz;
                    float3 gap=abs(local)-_HullExtent;
                    float press=1-smoothstep(-.4,.75,max(max(gap.x,gap.z),gap.y));
                    float bend=press*saturate(i.pos.y*1.3);
                    float3 push=float3(0,-max(0,_HullExtent.y+local.y+.09),0);
                    if (_Motion > .001)
                    {
                        float2 sideways=normalize(local.xz+float2(.001,.001));
                        push.xz=sideways*min(1.05,max(0,.68-max(gap.x,gap.z)));
                    }
                    o.p+=mul(push*bend,(float3x3)_HullSpace);
                }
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
                if (_Growth > .5 && _HullExtent.x > 0)
                {
                    float3 gap=abs(mul(_HullSpace,float4(i.p,1)).xyz)-_HullExtent;
                    clip(max(gap.x,max(gap.z,gap.y)));
                }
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
                color=Submerge(color,i.p);
                if (abs(_Focus) > .5)
                {
                    half3 hue=_Focus < 0 ? half3(1,.095,.044) : _Focus > 1.5 ? half3(1,.56,.11) : half3(.12,.98,.85);
                    half sweep=pow(saturate(cos(i.p.y*3.1-_Time.y*3.6)),12);
                    half contour=smoothstep(.15,.83,1-abs(dot(n,d)));
                    color+=hue*(.085+.54*contour+.095*sweep);
                }
                return half4(color,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
