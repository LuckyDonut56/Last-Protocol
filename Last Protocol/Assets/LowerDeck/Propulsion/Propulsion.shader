Shader "Last Protocol/Propulsion"
{
    Properties
    {
        _Markings ("Service markings", 2D) = "white" {}
        _Contact ("Floor shading", 2D) = "white" {}
        [HideInInspector] _Dst ("Destination blend", Float) = 0
        [HideInInspector] _Depth ("Write depth", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            Blend SrcAlpha [_Dst]
            ZWrite [_Depth]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_Markings);
            SAMPLER(sampler_Markings);
            TEXTURE2D(_Contact);
            SAMPLER(sampler_Contact);
            float4 _HabitationEmergency;
            // UV0.xy is the decal atlas, z selects finish. UV1 stores bay coordinates.
            struct Input { float4 p:POSITION; half3 n:NORMAL; half4 color:COLOR; float3 uv:TEXCOORD0; float3 bay:TEXCOORD1; };
            struct Data { float4 p:SV_POSITION; float3 view:TEXCOORD0; float3 n:TEXCOORD1; half3 base:COLOR; float3 uv:TEXCOORD2; float3 bay:TEXCOORD3; };
            Data Vert(Input v)
            {
                Data o;
                float3 w=TransformObjectToWorld(v.p.xyz);
                o.p=TransformWorldToHClip(w);
                o.view=GetCameraPositionWS()-w;
                o.n=TransformObjectToWorldNormal(v.n);
                o.base=SRGBToLinear(v.color.rgb);
                o.uv=v.uv;
                o.bay=v.bay;
                return o;
            }
            float grid(float2 p, float width)
            {
                float2 aa=max(fwidth(p),.0001);
                float2 seam=saturate((width-abs(frac(p+.5)-.5))/aa+.5)*saturate(2*width/aa);
                return max(seam.x,seam.y);
            }
            half4 Frag(Data i):SV_Target
            {
                float3 p=i.bay;
                float3 v=normalize(i.view), n=normalize(i.n);
                n*=dot(n,v)<0?-1:1;
                float3 r=reflect(-v,n);
                float k=round(i.uv.z);
                float main=1-_HabitationEmergency.x;
                half3 alarm=half3(1,.052,.017)*_HabitationEmergency.y;
                half3 base=i.base;
                if(k==1) return half4(2.3*base*main+alarm,1);
                if(k==2) return half4(1.55*base,1);
                if(k==3 || k==4)
                {
                    clip(SAMPLE_TEXTURE2D(_Markings,sampler_Markings,i.uv.xy).r-.46);
                    if(k==4) return half4(base,1);
                }
                float grain=frac(52.982*frac(dot(floor(p*620),float3(.06711,.00583,.0341))))-.5;
                float edge=1-saturate(dot(n,v));
                float3 l=normalize(float3(-.76,1.55,.36));
                float shine=pow(saturate(dot(l,r)),26);
                float band=pow(saturate(1-abs(r.y-.54)),15);
                half3 spec=.023*shine+.012*edge*edge;
                float ao=lerp(.49,1,smoothstep(0,.42,p.y));
                float diffuse=.405+.435*saturate(dot(l,n))+.14*n.y+.104*saturate(dot(n,-l));
                float bayWidth=p.z-2.55;
                float wall=min(bayWidth-abs(p.x),18.64-length(p.xz-float2(0,0)));
                float2 offset=float2(p.x/2.3,(p.z-.975)/1.45);
                float2 lamp=frac(offset+.5)-.5;
                float glow=exp2(-8*dot(lamp,lamp));
                diffuse+=.18*smoothstep(.1,2.65,p.y);
                ao*=.89+.11*smoothstep(0,.52,wall);
                if(k==0 && p.y<3.45) ao*=.93+.07*smoothstep(0,.37,abs(p.y-2.18));
                if(k==5) // brushed steel
                {
                    base*=.42+.38*abs(r.y)+.018*sin(p.y*1470)+.092*sin(r.x*12+r.z*6);
                    spec+=.66*band+.40*shine+.13*pow(abs(r.z),15)+.18*pow(abs(r.x),18);
                }
                if(k==6) // vent perforations, fade to their average at distance
                {
                    float2 f=float2(p.x+p.z,p.y)*64;
                    float w=max(.01,length(fwidth(f)));
                    float hole=smoothstep(.27-w*.38,.33+w*.38,length(frac(f)-.5));
                    base*=lerp(.16,1,hole);
                }
                if(k==7) // raised access floor
                {
                    float2 f=p.xz/1.05;
                    float2 corner=abs(frac(f+.5)-.5);
                    float rivet=length(corner-.036);
                    base*=1-.62*grid(f,.003)-.45*(1-smoothstep(.005,.011,rivet));
                    base*=1+.145*grain;
                    ao*=.42+.58*smoothstep(-.1,.6,min(min(length(p.xz-float2(-4.4,12.45))-2.28,length(p.xz-float2(.04,13.23))-1.27),min(length(p.xz-float2(7.46,13.84))-1.64,length(p.xz-float2(4.07,9.79))-.65)));
                    diffuse=.69+.22*glow;
                    ao*=.59+.41*smoothstep(0,.74,wall);
                    float2 reflected=p.xz+float2(.38268*r.x-.92388*r.z,.92388*r.x+.38268*r.z)*3.72/max(r.y,.04);
                    float2 d=frac((reflected-float2(0,.975))/float2(2.3,1.45)+.5)-.5;
                    spec=.008+.029*edge*edge+.035*exp2(-11*dot(d,d))*(1-smoothstep(3,5,abs(reflected.x)));
                }
                if(k==8) // overhead panels
                {
                    base*=1-.55*grid(p.xz/float2(1.15,1.45),.004);
                    diffuse=(.63+.52*glow)*(.69+.31*smoothstep(0,.65,wall));
                    diffuse*=1-.36*exp2(-15*abs(abs(p.x)-1.38));
                    spec=0;
                }
                if(k==9) return half4((base+.27*band+.10*edge*edge)*main+alarm*.15,.23+.34*edge*edge);
                if(k==10)
                {
                    base*=1-.44*grid(float2(p.z*1.08,p.y)/1.24,.004);
                    diffuse+=.21*glow;
                    ao*=.72+.28*smoothstep(0,.51,5.3-p.y);
                }
                if(k==11) base*=1+.19*grain;
                ao*=1-.34*smoothstep(15.6,16.6,length(p.xz))*(1-smoothstep(1.96,2.23,p.y));
                if(k==7 && p.z>10.5) ao*=.62+.38*smoothstep(0,.9,abs(p.x-2.92)+max(0,11.5-p.z));
                float overhead=1-.13*smoothstep(3.25,3.8,p.y);
                half3 lit=(base*diffuse*overhead*(1+.04*grain)+spec)*main;
                lit+=base*(.025*_HabitationEmergency.z+alarm*(.15+.38*saturate(n.y)));
                return half4(lit*ao,1);
            }
            ENDHLSL
        }
    }
}





