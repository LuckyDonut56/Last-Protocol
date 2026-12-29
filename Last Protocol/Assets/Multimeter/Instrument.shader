Shader "Last Protocol/Service instrument"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            struct Input { float4 p:POSITION; half3 n:NORMAL; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Data { float4 p:SV_POSITION; float3 n:TEXCOORD0; half3 color:COLOR; float finish:TEXCOORD1; };
            float4 _HabitationEmergency;
            Data Vert(Input i)
            {
                Data o;
                o.p=TransformObjectToHClip(i.p.xyz);
                o.n=mul((float3x3)UNITY_MATRIX_V,TransformObjectToWorldNormal(i.n));
                o.color=SRGBToLinear(i.color.rgb);
                o.finish=i.uv.x;
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                if(i.finish>1.5) return half4(i.color,1);
                float3 n=i.n;
                float3 l=normalize(float3(-.4,.8,.65));
                float diffuse=.45+.64*saturate(dot(n,l));
                float shine=pow(saturate(dot(n,normalize(l+float3(0,0,1)))),23);
                float3 tint=lerp(float3(1,1,1),float3(.62,.57,.55),_HabitationEmergency.x);
                tint+=float3(.32,.02,.01)*_HabitationEmergency.y;
                return half4(tint*(i.color*diffuse+shine*lerp(.045,.43,i.finish)),1);
            }
            ENDHLSL
        }
    }
}
