Shader "Last Protocol/Conservatory"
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
            // The mesh stores sRGB paint in COLOR, finish and local occlusion in UV0.
            struct In { float4 pos:POSITION; float3 normal:NORMAL; half4 color:COLOR; float2 data:TEXCOORD0; };
            struct Out { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half3 base:COLOR; float2 data:TEXCOORD2; };
            Out Vert(In v)
            {
                Out o;
                o.world=TransformObjectToWorld(v.pos.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(v.normal);
                o.base=SRGBToLinear(v.color.rgb);
                o.data=v.data;
                return o;
            }
            half4 Frag(Out i, FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target
            {
                float3 n=normalize(i.n)*IS_FRONT_VFACE(side,1.0,-1.0);
                float3 p=i.world;
                float3 v=normalize(GetCameraPositionWS()-p);
                float r=length(p.xz);
                float h=p.y+8.4;
                float2 radial=p.xz/max(r,.1);
                float3 toLamp=normalize(float3(radial.x*(21.55-r),5.6-h,radial.y*(21.55-r)));
                float3 sun=normalize(float3(.69,.45,-1));
                float rim=1-saturate(dot(n,v));
                float a=i.data.y;
                float f=i.data.x;
                float d=dot(n,toLamp);
                float3 c=i.base;
                if(f>.5 && f<1.5) return half4(c*a,1);
                float3 warm=float3(1,.925,.81);
                float3 light=float3(.124,.147,.16)+warm*(.38*saturate(d)+.12*saturate(dot(n,sun)));
                if(f>1.5 && f<2.5)
                {
                    // Light passing through thin blades and leaf edges.
                    light+=warm*(.46*abs(d)+.19*saturate(dot(-v,toLamp)));
                    c*=light*a;
                    c+=a*(.042*pow(saturate(dot(n,normalize(v+toLamp))),19)+.026*rim*rim)*float3(.92,1,.65);
                }
                else
                {
                    float highlight=saturate(dot(n,normalize(toLamp+v)));
                    float grain=frac(52.982*frac(dot(floor(p*370),float3(.06711,.00583,.0341))))-.5;
                    c*=light*a*(1+grain*.042);
                    c+=a*(.025*pow(highlight,24)+.017*rim*rim);
                    if(f>3.5 && f<4.5)
                    {
                        float2 path=p.xz;
                        float arc=atan2(path.x,path.y)*15.2788745;
                        float seam=abs(frac(arc+.5)-.5);
                        float edge=abs(r-21.46);
                        float2 pixel=max(float2(.001,.001),fwidth(float2(arc,r)));
                        float2 joints=saturate(.5+(float2(.004,.005)-float2(seam,edge))/pixel)*saturate(float2(.009,.011)/pixel);
                        float3 ray=reflect(-v,n);
                        float2 onCeiling=p.xz+ray.xz*5.2/max(.15,ray.y);
                        float gap=abs(length(onCeiling)-21.55);
                        c+=warm*a*(.075*exp2(-gap*1.7)+.029*exp2(-gap*.5));
                        c*=1-.64*max(joints.x,joints.y);
                        // Soft shadows below the perimeter planters and across the aisle.
                        float beds=smoothstep(1.1,2.6,min(abs(p.x),abs(p.z)));
                        float ribs=smoothstep(.12,.19,abs(frac(arc*.5-.25)-.5));
                        float sideLight=saturate(dot(radial,sun.xz));
                        c*=1-.39*beds*smoothstep(22.32,23.15,r);
                        c+=warm*(.035*sideLight*ribs*smoothstep(19.5,22.4,r));
                    }
                    else if (r<19 && h>0 && h<5.24)
                    {
                        float door=min(abs(p.x),abs(p.z));
                        float beam=exp2(-.37*door*door-.4*(h-3.05)*(h-3.05));
                        c+=i.base*warm*beam*.46;
                    }
                }
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
