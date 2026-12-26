Shader "Last Protocol/Venus sky"
{
    Properties
    {
        _Noise ("Seamless noise", 2D) = "gray" {}
        _Direction ("Planet direction", Vector) = (0.22,0.27,-1,0)
        _Radius ("Angular radius (degrees)", Range(2,40)) = 16
        _Light ("Sun direction in disc space", Vector) = (-0.89,0.43,0.18,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+490" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _Direction, _Light;
                float _Radius;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 vertex : POSITION)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(vertex);
                o.positionCS = TransformWorldToHClip(p);
                o.ray = p - GetCameraPositionWS();
                return o;
            }

            float noise(float2 uv)
            {
                return SAMPLE_TEXTURE2D_LOD(_Noise,sampler_Noise,uv,0).r;
            }

            float clouds(float2 p)
            {
                return noise(p)*.52 + noise(p*2.16+.41)*.26 + noise(p*4.39)*.135
                     + noise(p*9.04)*.062 + noise(p*18.2)*.023;
            }

            float3 hash(float3 p)
            {
                p = frac(p*float3(.1031,.1030,.0973));
                p += dot(p,p.yxz+33.33);
                return frac((p.xxy+p.yxx)*p.zyx);
            }

            // Sample cells on the unit sphere. Stars stay fixed as the camera turns.
            float3 stars(float3 ray, float scale, float size, float pixel)
            {
                float3 p=ray*scale;
                float3 seed=hash(floor(p));
                float3 v=frac(p)-(.23+.54*seed);
                float distanceSq=dot(v,v);
                float brightness=hash(seed*972.18).x;
                float width=min(.095,scale*max(size,.44*pixel));
                float pin=exp2(-distanceSq/(width*width));
                float glow=exp2(-distanceSq/(12*width*width));
                float3 tint=lerp(float3(.48,.70,1),float3(1,.90,.72),seed.y);
                return tint*(pin+glow*.034)*(.07+2.9*pow(brightness,8)) * saturate(.0011/pixel);
            }

            float3 space(float3 d, float pixel)
            {
                float2 uv = d.xy*.48+d.z*float2(.27,-.43);
                float dust=clouds(uv);
                float distance=dot(d,normalize(float3(.39,.86,.33)))+.26*(dust-.5);
                float belt=exp2(-abs(distance)*8);
                float field=clouds(uv*1.84+dust*.07);
                float3 sky=float3(.002,.004,.009)+float3(.014,.027,.061)*dust*dust;
                sky+=belt*(float3(.055,.093,.17)*field*field+float3(.17,.072,.032)*pow(dust,4));
                sky+=stars(d,48,.0013,pixel)+stars(d,85,.00058,pixel)*.48;
                sky+=stars(d,143,.00034,pixel)*(.015+.39*belt*field);
                return sky;
            }

            float3 venus(float3 n, float3 sun)
            {
                // Flow lines in a tilted atmosphere, warped into long swirls.
                float2 p=float2(.98*n.x-.20*n.y,.20*n.x+.98*n.y);
                p.y+=.19*(1-n.z)+.11*p.x*p.x-.055*p.x;
                p*=float2(.165,.355);
                float2 drift=float2(clouds(p*.43+.25),clouds(p*.51+.63))-.5;
                p+=drift*.19;
                p.y+=.027*(clouds(p*.92)-.5);
                float vapor=clouds(p+float2(.017,.011)*clouds(2*p));
                float wisps=clouds(p*float2(2.1,3.1)+drift*.079);
                float density=saturate((vapor*.69+wisps*.31-.47)*2.6+.52);
                float3 albedo=lerp(float3(.57,.19,.039),float3(1.15,.83,.49),density);
                float incidence=dot(n,sun);
                float daylight=saturate(incidence);
                float twilight=smoothstep(-.18,.18,incidence);
                float3 color=albedo*(.007+.85*pow(daylight,.64)+.23*twilight);
                float haze=pow(1-n.z,3);
                color+=haze*float3(1.7,1.05,.42)*(.025+daylight);
                color+=float3(.084,.034,.009)*smoothstep(-.16,.06,dot(n,sun));
                return color;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d=normalize(i.ray);
                float pixel=max(.0001,length(ddy(d)));
                float3 axis=normalize(_Direction.xyz);
                float3 right=normalize(cross(float3(0,1,0),axis));
                float3 up=cross(axis,right);
                float radius=sin(radians(_Radius));
                float2 q=float2(dot(d,right),dot(d,up))/radius;
                float r=length(q);
                float3 sky=space(d,pixel);
                [branch] if (dot(d,axis)>0 && r<1.35)
                {
                    float3 sun=normalize(_Light.xyz);
                    float3 n=float3(q,sqrt(saturate(1-dot(q,q))));
                    float limb=saturate(dot(q,sun.xy));
                    float h=max(0,r-1);
                    sky+=float3(1,.57,.22)*(.035+limb)*(.53*exp(-150*h)+.083*exp(-23*h));
                    float aa=pixel/radius*.65;
                    if(r<1+aa) sky=lerp(venus(n,sun),sky,smoothstep(1-aa,1+aa,r));
                }
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
