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

            // Rotate each octave to keep fine detail off the texture axes.
            float turbulence(float2 p)
            {
                const float2x2 turn = float2x2(1.72, 1.27, -1.27, 1.72);
                float sum = 0;
                float weight = .43;
                [unroll] for (int k=0; k<6; ++k)
                {
                    sum += weight * (noise(p) - .5);
                    p = mul(turn, p) + .37;
                    weight *= .61;
                }
                return sum;
            }

            float3 hash(float3 p)
            {
                p = frac(p*float3(.1031,.1030,.0973));
                p += dot(p,p.yxz+33.33);
                return frac((p.xxy+p.yxx)*p.zyx);
            }

            // Fixed angular positions. Widen subpixel stars without increasing
            // the brightness or the number of stars when resolution changes.
            float3 stars(float3 d, float scale, float size, float pixel)
            {
                float3 cell = d * scale;
                float3 seed = hash(floor(cell));
                float3 offset = frac(cell) - (.18 + .64 * seed);
                float depth = dot(offset,d);
                float3 delta = offset - depth*d;
                float magnitude = frac(dot(seed, float3(12.7,6.3,31.4)));
                float power = exp2(-abs(depth)*32 - 6.6*magnitude);
                float width2 = size*size + .22*pixel*pixel;
                float r2 = dot(delta,delta)/(scale*scale*width2);
                float core = exp2(-r2) * (size*size/width2);
                float halo = .008 * exp2(-r2*.12);
                float color = frac(dot(seed, float3(19.7,33.1,7.3)));
                float3 tint = lerp(float3(.69,.81,1),float3(1,.96,.88),smoothstep(.1,.8,color));
                tint.b *= 1 - .43*smoothstep(.88,1,color);
                return tint * (core+halo) * power * (1-smoothstep(.09,.17,abs(depth)));
            }

            // Turn the sampling plane between octaves so dust doesn't stretch
            // into parallel lines at the sides of the panorama.
            float dust(float3 p)
            {
                float sum = 0;
                float weight = .37;
                [unroll] for (int k=0; k<5; ++k)
                {
                    sum += weight * (noise(float2(p.x+.38*p.z,p.y-.24*p.z)) - .5);
                    p = p.zxy*2.14 + .37;
                    weight *= .69;
                }
                return sum;
            }

            float3 space(float3 d, float pixel)
            {
                float3 normal = normalize(float3(-.52,.83,.22));
                float lat = dot(d,normal);
                float3 center = normalize(cross(normal,float3(-.94,-.34,.15)));
                float3 across = cross(center,normal);
                float facing = dot(d,center);
                float3 sky = float3(.00048,.00083,.00165);
                float band = exp2(-9*abs(lat));
                float clusters = 0;
                [branch] if (abs(lat)<.78)
                {
                    float3 uv = float3(dot(d,across)*.49,lat*.78,facing*.53);
                    float warp = dust(uv*.63);
                    float wisps = dust(uv*1.45 + .16*warp);
                    float fine = dust(uv*5.6 + wisps*.34);
                    float axis = lat + .18*warp + .058*wisps;
                    float bulge = pow(saturate(facing),6);
                    float starlight = exp2(-abs(axis)*(14-6*bulge));
                    float paths = exp2(-abs(axis + .21*wisps + .048*fine)*31);
                    float extinction = exp2(-paths*(3.3 + 5*warp));
                    float grains = noise((uv.xy + uv.z*float2(.74,-.31))*26.0 + fine*.11) - .5;
                    float density = exp2(6.8*wisps + 4.5*fine + 2.1*warp + grains*1.13);
                    clusters = (band*.28 + starlight*density) * extinction * (1+1.8*bulge);
                    float3 tint = lerp(float3(.61,.76,1),float3(1,.83,.67),saturate(.28+bulge+2*warp));
                    sky += tint * clusters * .068 + float3(.002,.003,.005)*band;
                }
                sky += stars(d,39,.00065,pixel)*5.8;
                sky += stars(d.yzx,85,.00034,pixel)*1.38;
                sky += stars(d.zxy,159,.00025,pixel)*(.048+clusters*2.0);
                return sky;
            }

            float3 venus(float3 n, float3 sun)
            {
                // Cloud decks on the sphere. Winds shear fine streaks along
                // latitude, curving toward the poles and the planet's limb.
                float2 p = float2(.957*n.x-.29*n.y,.29*n.x+.957*n.y);
                float latitude = asin(clamp(p.y,-1,1));
                float longitude = atan2(p.x,max(n.z,.0001));
                float2 uv = float2(longitude*.105,latitude*.356);
                uv.x += .073*sin(3.6*latitude);
                uv.y += .094*longitude*abs(latitude) - .059*longitude;
                float flow = turbulence(uv*.54+.17);
                float eddies = turbulence(uv*1.35+.096*flow);
                float2 wind = uv + float2(.23,.134)*flow + float2(.11,.061)*eddies;
                float vapor = turbulence(wind*float2(1.5,1.94));
                wind.y += .032*vapor;
                float filaments = turbulence(wind*float2(3.2,7.6));
                float optical = saturate(.54 + flow*.86 + eddies*.96 + vapor*1.22 + filaments*.57);
                float3 cloud = lerp(float3(.65,.415,.212),float3(1.04,.971,.822),optical);
                float mu = dot(n,sun);
                float grazing = 1-saturate(n.z);
                float dusk = smoothstep(-.095,.18,mu);
                float lit = pow(max(mu,0),.67);
                float3 direct = lerp(float3(1,.56,.23),float3(1,.98,.96),smoothstep(0,.51,mu));
                float3 light = direct*(lit*1.3 + .088*dusk);
                float3 color = cloud * light;
                // Atmospheric scattering hides cloud detail at grazing angles.
                float haze = grazing*grazing;
                color = lerp(color,float3(1,.925,.79)*(1.04*lit+.20*dusk),haze);
                color += float3(1,.73,.42) * (.15*haze+1.28*pow(grazing,7)) * smoothstep(-.17,.48,mu);
                return color + float3(.00035,.00042,.00055) + float3(.0034,.0019,.0009)*haze;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.ray);
                float pixel = max(.0001,sqrt(length(cross(ddx(d),ddy(d)))));
                float3 axis = normalize(_Direction.xyz);
                float3 right = normalize(cross(float3(0,1,0),axis));
                float3 up = cross(axis,right);
                float radius = sin(radians(_Radius));
                float2 q = float2(dot(d,right),dot(d,up))/radius;
                float r = length(q);
                float aa = .6*pixel/radius;
                bool nearPlanet = dot(d,axis)>0 && r<1.12;
                float3 sky = 0;
                [branch] if (!nearPlanet || r>1-aa)
                    sky = space(d,pixel);
                [branch] if (nearPlanet)
                {
                    float3 sun = normalize(_Light.xyz);
                    float limb = smoothstep(-.17,.48,dot(q,sun.xy));
                    float h = max(0,r-1);
                    sky += float3(1,.83,.59)*limb*(1.41*exp(-390*h)+.074*exp(-56*h));
                    if (r<1+aa)
                    {
                        // Ray/sphere intersection in the camera-facing basis.
                        float z = sqrt(saturate(1-dot(q,q)));
                        float cosAngle = dot(d,axis);
                        float3 n = float3(q*(cosAngle-radius*z),radius*dot(q,q)+cosAngle*z);
                        sky = lerp(venus(normalize(n),sun),sky,smoothstep(1-aa,1+aa,r));
                    }
                }
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
