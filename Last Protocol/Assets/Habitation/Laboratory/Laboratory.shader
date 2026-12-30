Shader "Last Protocol/Laboratory"
{
    Properties
    {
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
            float4 _HabitationEmergency;

            // UV0 carries finish index and baked occlusion, UV1 is in room space.
            struct Input { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float3 room:TEXCOORD1; };
            struct Data { float4 p:SV_POSITION; float3 view:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; float3 room:TEXCOORD3; };
            half3 Finish(int k)
            {
                if(k==0) return half3(0.79692, 0.73720, 0.65237);
                if(k==1) return half3(0.57955, 0.54180, 0.47618);
                if(k==2) return half3(0.48777, 0.45346, 0.39929);
                if(k==3) return half3(0.18355, 0.16044, 0.13321);
                if(k==4) return half3(0.05284, 0.04943, 0.05284);
                if(k==5) return half3(0.00503, 0.00456, 0.00552);
                if(k==6) return half3(0.22714, 0.50543, 0.38891);
                if(k==7) return half3(0.83553, 0.47618, 0.02422);
                if(k==8) return half3(0.77423, 0.19046, 0.02201);
                if(k==9) return half3(0.51740, 0.03703, 0.01431);
                if(k==10) return half3(0.02310, 0.02095, 0.02201);
                if(k==11) return half3(0.14198, 0.13610, 0.12753);
                if(k==12) return half3(0.86714, 0.80456, 0.70830);
                if(k==13) return half3(0.29322, 0.08690, 0.01113);
                if(k==14) return half3(1.00000, 0.94896, 0.89938);
                if(k==15) return half3(1.00000, 0.95737, 0.93228);
                if(k==16) return half3(0.76674, 0.92399, 1.00000);
                if(k==17) return half3(0.00026, 0.01891, 0.01794);
                if(k==18) return half3(0.22714, 0.94060, 0.61207);
                if(k==19) return half3(1.00000, 0.55423, 0.04943);
                if(k==20) return half3(0.59244, 1.00000, 0.75930);
                if(k==21) return half3(0.37868, 0.57316, 0.57955);
                if(k==22) return half3(0.17677, 1.00000, 0.62534);
                if(k==23) return half3(0.12753, 0.11392, 0.10616);
                if(k==24) return half3(0.73720, 0.68703, 0.61869);
                if(k==25) return half3(0.06973, 0.06003, 0.05459);
                return half3(.25,.25,.25);
            }
            Data Vert(Input v)
            {
                Data o;
                float3 w=TransformObjectToWorld(v.p.xyz);
                o.p=TransformWorldToHClip(w);
                o.view=GetWorldSpaceViewDir(w);
                o.n=TransformObjectToWorldNormal(v.n);
                o.uv=v.uv;
                o.room=v.room;
                return o;
            }
            half4 Frag(Data i):SV_Target
            {
                float3 p=i.room, v=SafeNormalize(i.view), n=SafeNormalize(i.n);
                float3 r=reflect(-v,n);
                float rim=pow(1-saturate(abs(dot(n,v))),4);
                int k=(int)round(i.uv.x);
                half3 paint=Finish(k);
                float inner=smoothstep(2.2,4.2,abs(p.x));
                float glow=exp(-2.2*dot(p.yz-float2(1.59,1.12),p.yz-float2(1.59,1.12)))*inner;
                half3 normalLight=lerp(half3(1,.974,.951),half3(.98,.995,1),inner)+glow*half3(.64,.36,.10);
                half3 emergency=half3(.98,.068,.025);
                half3 lightColor=lerp(normalLight,emergency*_HabitationEmergency.y+.026*_HabitationEmergency.z,_HabitationEmergency.x);
                // Crew quarters finishes, in laboratory room coordinates.
                if(k==24 || k==26)
                {
                    float radius=length(p.xz);
                    half3 lamp=half3(1,.933,.822);
                    half3 fill=half3(.193,.225,.25);
                    if(k==24)
                    {
                        float d=abs(radius-3.56);
                        float aa=max(fwidth(radius),.0001);
                        float trim=1-smoothstep(.15-aa,.15+aa,d);
                        float ring=1-smoothstep(.075-aa,.075+aa,d);
                        half3 ceiling=half3(.301,.328,.319)*(fill+lamp*(.23+.78*exp2(-d*2.3)));
                        ceiling=lerp(ceiling,half3(.036,.039,.043),trim);
                        return half4(lerp(ceiling,2.1*lamp,ring)*lightColor,1);
                    }
                    float u=atan2(p.z,p.x)*5.092958;
                    float2 panel=abs(frac(float2(u+.5,p.y/2.23+.175))-.5);
                    float2 delta=max(fwidth(float2(u,p.y/2.23)),.0001);
                    float2 seam=saturate((float2(.006,.003)-panel)/delta+.5)*saturate(float2(.012,.006)/delta);
                    float ao=lerp(.54,1,smoothstep(0,1.52,p.y))*(1-.45*smoothstep(2.7,3.32,p.y));
                    float3 key=normalize(float3(p.x*(3.56-radius)/radius,3.65-p.y,p.z*(3.56-radius)/radius));
                    half3 light=fill+lamp*(.54*saturate(dot(n,key))+.09*saturate(n.y));
                    light+=lamp*(.28+.28*cos(6.28318*u*.25))*exp2(-1.2*(p.y-2.48)*(p.y-2.48));
                    return half4(half3(.672,.638,.578)*light*ao*(1-.46*max(seam.x,seam.y))*lightColor,1);
                }
                float strip=smoothstep(.88,.97,cos(19*r.y))*smoothstep(.15,.24,r.y);
                if(k==21) return half4((paint*.66+strip*.42)*lightColor,.096+rim*.36+strip*.09);
                if(k>=14 && k<=16) return half4(paint*lightColor*1.65,1);
                if(k>=17 && k<=22) return half4(paint*(1-.80*_HabitationEmergency.x*(1-_HabitationEmergency.z)),1);

                float grain=frac(52.982*frac(dot(i.p.xy,float2(.06711,.005837))))-.5;
                float diffuse=.66+.24*n.y+.20*max(0,dot(n,normalize(float3(.45,.7,.52))));
                diffuse*=.8+.2*smoothstep(0.,.37,p.y);
                float spec=.036*rim+.032*pow(saturate(r.y),9);
                if(k==2 || k==3 || k==25) spec+=.25*pow(saturate(r.y),12)+.13*strip+.12*rim;
                if(k==13)
                {
                    paint*=.82+.55*r.y;
                    spec+=.32*strip+.21*rim;
                }
                if(k==23)
                {
                    float2 islandDist=max(abs(p.xz+float2(0,.336))-float2(.73,1.69),float2(0,0));
                    float2 sideDist=max(abs(p.xz-float2(0,0))-float2(0,2.54),float2(0,0));
                    float contact=min(length(islandDist),length(float2(max(4.29-abs(p.x),0),sideDist.y)));
                    contact=min(contact,length(max(abs(p.xz-float2(0,4.7))-float2(1.69,.46),float2(0,0))));
                    float2 deskDelta=float2(abs(p.x)-2.87,p.z+3.884);
                    float2 deskLocal=float2(dot(deskDelta,float2(.809,.588)),dot(deskDelta,float2(.588,-.809)));
                    contact=min(contact,length(max(abs(deskLocal)-float2(1.07,.42),float2(0,0))));
                    paint*=.35+.65*smoothstep(0.,.66,contact);
                    float2 seam=abs(frac(p.xz+.5)-.5);
                    float2 fade=smoothstep(0,.003+fwidth(p.xz),seam);
                    paint*=.64+.36*min(fade.x,fade.y);
                    spec+=.055*pow(saturate(cos(3.2*p.x)),6);
                }
                half3 lit=paint*diffuse*(1+grain*(k==12?.105:.036))+spec;
                return half4(lit*lightColor*i.uv.y,1);
            }
            ENDHLSL
        }
    }
}
