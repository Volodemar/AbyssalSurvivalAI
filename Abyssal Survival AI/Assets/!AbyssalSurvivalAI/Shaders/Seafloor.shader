Shader "Abyss/Seafloor"
{
    Properties
    {
        [HideInInspector] _Control("Control",2D)="white" {}
        [HideInInspector] _Splat0("Sand",2D)="white" {}
        [HideInInspector] _TerrainHolesTexture("Holes",2D)="white" {}
        [HideInInspector] _MainTex("BaseMap",2D)="white" {}
        [HideInInspector] _BaseColor("Color",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Geometry-100" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "TerrainCompatible"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Ocean.hlsl"
            struct A { float4 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            V Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                TerrainInstancing(i.position,i.normal,i.uv);
                V o;
                o.p=TransformObjectToWorld(i.position.xyz);
                o.pos=TransformWorldToHClip(o.p);
                o.n=TransformObjectToWorldNormal(i.normal);
                o.uv=TRANSFORM_TEX(i.uv,_Splat0);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 p=i.p.xz;
                half3 n=normalize(i.n);
                float2 w = p*.062831853;
                float patch = sin(2*w.x+cos(4*w.y))+cos(3*w.y-w.x)+.62*sin(6*w.x+7*w.y);
                half3 sand=SAMPLE_TEXTURE2D(_Splat0,sampler_Splat0,i.uv+patch*.021).rgb;
                float rock = smoothstep(.10,.51,1.0-n.y + patch*.105);
                half3 albedo=lerp(sand*half3(.56,.78,.79),half3(.06,.172,.158),rock);
                half shadow=MainLightRealtimeShadow(TransformWorldToShadowCoord(i.p));
                half l=saturate(dot(n,half3(-.32,.82,.46)));
                half3 col=albedo*(half3(.15,.31,.40)+l*shadow*(.65+Caustic(p)*.72+patch*.088));
                return half4(Submerge(col,i.p),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Terrain/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Terrain/Lit/DepthOnly"
    }
    Dependency "BaseMapShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Base Pass)"
    Dependency "BaseMapGenShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Basemap Gen)"
    FallBack "Universal Render Pipeline/Terrain/Lit"
}
