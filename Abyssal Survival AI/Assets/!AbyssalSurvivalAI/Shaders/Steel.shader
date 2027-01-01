Shader "Abyss/Steel"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half _Highlight;
            float _Coins;
            half4 _Keys;
            struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 local:TEXCOORD1; float3 n:TEXCOORD2; half4 c:COLOR; };
            V Vert(float3 pos:POSITION, float3 normal:NORMAL, half4 color:COLOR)
            {
                V o;
                o.local=pos;
                half key = pos.z > 0 ? _Keys.x : pos.x < -.064 ? _Keys.y : pos.x > .064 ? _Keys.w : _Keys.z;
                pos.y -= .012 * key * step(.078, pos.y);
                o.p=TransformObjectToWorld(pos);
                o.pos=TransformWorldToHClip(o.p);
                o.n=TransformObjectToWorldNormal(normal);
                o.c=color;
                o.c.rgb=lerp(o.c.rgb,half3(.24,1,.85),key*step(.078,o.local.y)*.65);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                if(i.c.a < .99)
                    clip(_Coins + .5 - i.c.a*255);
                float3 n=normalize(i.n);
                float3 v=normalize(_WorldSpaceCameraPos-i.p);
                float3 l=normalize(float3(-.44,.78,-.31));
                float diffuse=saturate(dot(n,l));
                float3 r=reflect(-v,n);
                float gloss=pow(saturate(dot(r,l)),26);
                float edge=pow(1-saturate(dot(n,v)),4);
                float grain=frac(sin(dot(floor(i.local*430),float3(20.37,58.81,30.23)))*4684.21);
                float brush=.93+.14*grain+.04*sin(i.local.y*2400);
                float3 albedo=pow(max(i.c.rgb,0.001),2.18);
                float3 c=albedo*(float3(.39,.51,.63)+diffuse*.66)*brush;
                c+=float3(.21,.32,.38)*(gloss+.24*edge+.23*pow(saturate(r.y),9));
                float led=step(.987,max(i.c.g,i.c.r)) + step(.99,i.c.b);
                float id = floor(i.local.x*9.0);
                float blink = smoothstep(.1,.35,sin(id*3.1 + (3.4+.7*sin(id))*_Time.y)+1);
                c+=led*albedo*(.51+blink*1.36);
                return half4(c+_Highlight*half3(.11,.38,.32),1);
            }
            ENDHLSL
        }
    }
}
