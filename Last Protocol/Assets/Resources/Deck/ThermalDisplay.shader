Shader "Hidden/Last Protocol/Thermal display"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sensor", 2D) = "black" {}
        _WhiteHot ("White hot", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Display
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _WhiteHot;
            float3 Palette(float t)
            {
                if(_WhiteHot>0) return pow(saturate(t/90),1.55).xxx;
                float3 c=lerp(float3(.001,.002,.035),float3(.015,.04,.62),saturate(t/10));
                c=lerp(c,float3(.006,.63,.96),saturate((t-10)/10));
                c=lerp(c,float3(.01,.79,.22),saturate((t-20)/10));
                c=lerp(c,float3(.96,.89,.018),saturate((t-30)/15));
                c=lerp(c,float3(1,.23,.004),saturate((t-45)/20));
                c=lerp(c,float3(1,.014,.005),saturate((t-65)/12));
                return lerp(c,1,saturate((t-77)/9));
            }
            half4 Display(v2f_img i):SV_Target
            {
                float2 data=tex2D(_MainTex,i.uv).rg;
                float3 rgb=Palette(data.x*100)*data.y;
                if(i.uv.x>.95) rgb=Palette(i.uv.y*90);
                return half4(rgb,1);
            }
            ENDHLSL
        }
    }
}
