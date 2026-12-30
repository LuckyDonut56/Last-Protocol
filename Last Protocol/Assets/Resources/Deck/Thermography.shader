Shader "Hidden/Last Protocol/Thermography"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        // Store temperature separately from surface detail. Lights and colour grading
        // must not affect the temperature indicated by the crosshair.
        Pass
        {
            Cull Off
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4x4 _SensorVP, _ToThermalSurface;
            float4 _HeatProfile;
            float4 _HeatCenter;
            float4 _HeatRadius;
            struct Data { float4 pos:SV_POSITION; float3 local:TEXCOORD0; float3 normal:TEXCOORD1; };
            Data Vert(float4 p:POSITION, float3 normal:NORMAL)
            {
                Data o;
                o.pos=mul(_SensorVP,mul(unity_ObjectToWorld,p));
                o.local=mul(_ToThermalSurface,p).xyz;
                o.normal=TransformObjectToWorldNormal(normal);
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                float3 n=normalize(i.normal);
                float temp=_HeatProfile.x;
                if (_HeatProfile.z>0)
                {
                    float3 q=abs(i.local-_HeatCenter.xyz)/max(.001,_HeatRadius.xyz);
                    float d=max(length(q.xy),q.z);
                    // Keep the strongest signal on the motor, not on its support plate.
                    float core=(1-smoothstep(.93,1.42,d))*(1-smoothstep(.74,1.01,q.y));
                    temp=lerp(temp,_HeatProfile.y,core);
                }
                else if (_HeatProfile.w>0) temp-=2*abs(n.y);
                float light=.62+.38*abs(dot(n,normalize(float3(.43,.83,-.35))));
                return half4(temp*.01,light,_HeatProfile.w<0 ? 1 : 0,1);
            }
            ENDHLSL
        }
    }
}
