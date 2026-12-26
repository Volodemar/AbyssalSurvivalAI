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
                float t = _Time.y*.36;
                float2 wave = surface*float2(1.6,4.7);
                wave += float2(sin(wave.y*.41+t),sin(wave.x*.72+t))*1.18;
                float rip = sin(wave.y-t+sin(wave.x))+.53*cos(wave.x*1.6+t+wave.y)
                          + .53*sin(wave.y*1.83+wave.x+.46*t+cos(wave.x*1.58));
                float ripple = smoothstep(.94,1.95,rip);
                float window = smoothstep(.28,.70,d.y);
                float light = saturate(dot(normalize(float3(.51,.68,.56)),d));
                col *= 1-window*(.39-.3*ripple);
                col += half3(.38,.57,.45)*window*(.09+.77*light*light*light)*
                    (ripple*.56+.98*Caustic(surface)+.52*smoothstep(.86,.998,light));
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
