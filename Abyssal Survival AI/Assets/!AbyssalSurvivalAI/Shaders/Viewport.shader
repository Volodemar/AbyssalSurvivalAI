Shader "Abyss/Viewport"
{
    SubShader
    {
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half _BoardFocus;
            struct V { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2; };
            V Vert(float3 p:POSITION,float3 n:NORMAL)
            {
                V o;
                o.local=p;
                o.world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float3 n=normalize(i.normal);
                float3 v=normalize(_WorldSpaceCameraPos-i.world);
                float r=pow(1-abs(dot(v,n)),3);
                float3 p=i.local;
                float band=1-smoothstep(.02,.124,min(abs(p.z+.664),abs(p.z-2.67)));
                float3 ray=reflect(-v,n);
                float reflected=pow(saturate(ray.y),6);
                float gleam=pow(saturate(dot(ray,normalize(float3(-.25,.84,.18)))),54);
                float seal=.019+.08*band;
                bool exterior=distance(TransformWorldToObject(_WorldSpaceCameraPos),float3(0,.82,-.45))>.6;
                float fade=exterior ? .27+.56*r+.18*band : seal+.121*r;
                float3 color=exterior ? float3(.021,.164,.214) : float3(.15,.55,.69);
                if (exterior)
                    color+=half3(.09,.8,.68)*_BoardFocus*(.15+.55*r+.27*band);
                float streak=pow(saturate(1-abs(ray.y-.596)*5),3);
                float light=reflected*.38+gleam*.68+(exterior ? streak*.19 : 0);
                return half4(color+float3(.58,.93,1)*light,saturate(fade+light*(exterior ? .34 : .084)));
            }
            ENDHLSL
        }
    }
}
