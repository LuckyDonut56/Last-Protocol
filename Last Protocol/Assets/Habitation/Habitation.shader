Shader "Last Protocol/Habitation"
{
    Properties
    {
        _Origin ("Compartment centre and floor", Vector) = (0,0,0,0)
        _Contact ("Floor occlusion", 2D) = "white" {}
        _Lamp ("Overhead light colour", Color) = (1,.932,.826,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_Contact);
            SAMPLER(sampler_Contact);
            CBUFFER_START(UnityPerMaterial)
                float4 _Origin;
                half4 _Lamp;
            CBUFFER_END
            // ReactorPower sets mains loss, red pulse and standby lighting. Zero is normal power.
            float4 _HabitationEmergency;
            // Mesh UV stores surface type and local shading. Fixtures and upholstery
            // share a material so no additional lights or shadow maps are needed.
            struct Vertex { float4 p:POSITION; half3 n:NORMAL; half4 albedo:COLOR; float2 type:TEXCOORD0; };
            struct Data { float4 p:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half3 albedo:COLOR; float2 type:TEXCOORD2; };
            Data Vert(Vertex i)
            {
                Data o;
                o.world=TransformObjectToWorld(i.p.xyz);
                o.p=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(i.n);
                o.albedo=SRGBToLinear(i.albedo.rgb);
                o.type=i.type;
                return o;
            }
            half4 Frag(Data i, FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                half3 base=i.albedo;
                float kind=round(i.type.x);
                half ao=i.type.y;
                half mains=1-_HabitationEmergency.x;
                half pulse=_HabitationEmergency.y;
                half standby=_HabitationEmergency.z;
                if (kind==1)
                {
                    // Only the overhead ring and wall lamps flash. Equipment stays on standby.
                    if (ao>1.4 && i.world.y-_Origin.y>2.5)
                        return half4(base*ao*mains + half3(1,.053,.023)*pulse*ao,1);
                    return half4(base*ao*(mains+.18*standby),1);
                }
                float3 p=i.world-_Origin.xyz;
                float radius=length(p.xz);
                float2 radial=p.xz/max(.001,radius);
                float3 view=normalize(GetCameraPositionWS()-i.world);
                float3 n=normalize(i.n)*IS_FRONT_VFACE(face,1,-1);
                float3 key=normalize(float3(radial.x*(3.56-radius),3.65-p.y,radial.y*(3.56-radius)));
                half3 tint=_Lamp.rgb;
                float rim=1-saturate(dot(n,view));
                float grain=frac(52.982*frac(dot(floor(p*496),float3(.06711,.00583,.0341))))-.5;
                half3 light=half3(.193,.225,.25)+tint*(.54*saturate(dot(n,key))+.09*saturate(n.y));
                float shine=pow(saturate(dot(n,normalize(key+view))),32);
                float spec=.034*shine+.018*rim*rim;
                if(kind==2) { spec*=.37; base*=1+grain*.125; }
                if(kind==3)
                {
                    float h=p.y;
                    float u=atan2(p.z,p.x)*5.092958;
                    float2 panel=abs(frac(float2(u+.5,h/2.23+.175))-.5);
                    float2 delta=max(fwidth(float2(u,h/2.23)),.0001);
                    float2 seam=saturate((float2(.006,.003)-panel)/delta+.5)*saturate(float2(.012,.006)/delta);
                    ao*=lerp(.54,1,smoothstep(0,1.52,h))*(1-.45*smoothstep(2.7,3.32,h));
                    base*=1-.46*max(seam.x,seam.y);
                    light+=tint*(.28+.28*cos(6.28318*u*.25))*exp2(-1.2*(h-2.48)*(h-2.48));
                }
                if(kind==4)
                {
                    float2 f=p.xz*.91;
                    float2 aa=max(.0001,fwidth(f));
                    float2 seam=saturate((.004-abs(frac(f)-.5))/aa+.5)*saturate(.008/aa);
                    base*=1-.57*max(seam.x,seam.y);
                    float3 ray=reflect(-view,n);
                    float dist=abs(length(p.xz+ray.xz*3.2/max(.15,ray.y))-3.56);
                    spec+=.052*exp2(-dist*1.8);
                    ao*=SAMPLE_TEXTURE2D(_Contact,sampler_Contact,p.xz/12.4+.5).r*(1-.55*smoothstep(5.5,6.1,radius));
                }
                if(kind==5)
                {
                    // Matte ceiling above the ring has no point-like specular reflection.
                    light=half3(.193,.225,.25)+tint*(.23+.78*exp2(-abs(radius-3.56)*2.3));
                    spec=0;
                }
                if(kind==6) base*=1+.036*sin(dot(p.xz,float2(102,37))+sin(p.x*3.9)*3);
                if(kind==7) spec+=.17*shine+.083*rim*rim;
                if(kind<3 || kind>5) ao*=lerp(.48,1,smoothstep(0,.34,p.y));
                half3 rgb=base*light*(1+.038*grain)+tint*spec;
                if (mains<1)
                {
                    float falloff=abs(radius-3.56);
                    float ring=exp2(-falloff*falloff*.44);
                    float ceiling=kind==5 ? 1 : saturate(dot(n,key));
                    float pool=ring*(.09+.39*ceiling);
                    if(kind==3) pool+=.82*exp2(-1.45*(p.y-2.53)*(p.y-2.53));
                    half3 red=half3(1,.047,.026)*pulse;
                    half3 reserve=base*(half3(.019,.021,.027)+standby*half3(.082,.086,.10));
                    rgb=rgb*mains+reserve*(1-mains)+red*(base*(.075+pool)+spec*.72);
                }
                return half4(rgb*ao,1);
            }
            ENDHLSL
        }
    }
}
