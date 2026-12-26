Shader "Last Protocol/Bridge glazing"
{
    Properties { _Tint ("Edge tint", Color) = (.21,.40,.52,.18) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END
            struct Varyings {float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float3 view : TEXCOORD1;};
            Varyings Vert(float3 p:POSITION,float3 normal:NORMAL)
            {
                Varyings o;
                float3 world=TransformObjectToWorld(p);
                o.pos=TransformWorldToHClip(world);
                o.view=GetCameraPositionWS()-world;
                o.normal=TransformObjectToWorldNormal(normal);
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float grazing=1-saturate(abs(dot(normalize(i.normal),normalize(i.view))));
                return half4(_Tint.rgb,.018+_Tint.a*grazing*grazing*grazing);
            }
            ENDHLSL
        }
    }
}
