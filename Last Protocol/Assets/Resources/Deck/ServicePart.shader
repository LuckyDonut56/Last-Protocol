Shader "Last Protocol/Service part"
{
    Properties { _Color ("Colour",Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Color;
            struct Data { float4 p:SV_POSITION; half diffuse:TEXCOORD0; };
            Data Vert(float4 p:POSITION,float3 n:NORMAL)
            {
                Data o;
                o.p=TransformObjectToHClip(p.xyz);
                o.diffuse=.58+.42*abs(dot(TransformObjectToWorldNormal(n),normalize(float3(.5,1,.24))));
                return o;
            }
            half4 Frag(Data i):SV_Target { return half4(_Color.rgb*i.diffuse,1); }
            ENDHLSL
        }
    }
}
