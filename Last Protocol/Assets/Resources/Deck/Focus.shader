Shader "LastProtocol/Focus"
{
    Properties
    {
        _Offset ("Pixel offset", Vector) = (0,0,0,0)
        _Compare ("Stencil comparison", Float) = 8
        _Pass ("Stencil operation", Float) = 2
        _Write ("Color channels", Float) = 0
        _Tint ("Tint", Color) = (0.898,0.725,0.31,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            ColorMask [_Write]
            // Cover the entire projected mesh even where depth precision rejects coplanar fragments.
            Stencil { Ref 1 ReadMask 1 WriteMask 1 Comp [_Compare] Pass [_Pass] ZFail [_Pass] }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Offset, _Tint;
            float4 Vert(float3 position : POSITION) : SV_POSITION
            {
                float4 p = TransformObjectToHClip(position);
                p.xy += _Offset.xy * p.w * 2.0 / _ScaledScreenParams.xy;
                return p;
            }
            half4 Frag() : SV_Target { return _Tint; }
            ENDHLSL
        }
    }
}
