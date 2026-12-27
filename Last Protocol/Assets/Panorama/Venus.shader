Shader "Last Protocol/Venus sky"
{
    Properties
    {
        [Toggle] _WriteDepth ("Occlude hull behind windows", Float) = 0
        _Noise ("Seamless noise", 2D) = "gray" {}
        _Dust ("Milky Way", 2D) = "black" {}
        _Clouds ("Venus cloud cover", 2D) = "gray" {}
        _Direction ("Planet direction", Vector) = (-0.7920571, -0.2157966, -0.5710319, 0)
        _Radius ("Angular radius (degrees)", Range(2,40)) = 34
        _SunDirection ("Sun direction in world space", Vector) = (0.5506975, 0.1736482, -0.8164426, 0)
        _SunRadius ("Sun angular radius (degrees)", Range(.2,2)) = .36985
        _SunIntensity ("Sun intensity", Range(0,16)) = 5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+490" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite [_WriteDepth]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise);
            SAMPLER(sampler_Noise);
            TEXTURE2D(_Dust);
            SAMPLER(sampler_Dust);
            TEXTURE2D(_Clouds);
            SAMPLER(sampler_Clouds);
            CBUFFER_START(UnityPerMaterial)
                float4 _Direction, _SunDirection, _Dust_TexelSize, _Clouds_TexelSize;
                float _Radius, _SunRadius, _SunIntensity;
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
                float3 tint = lerp(float3(.73,.86,1),float3(1,.976,.936),smoothstep(.1,.8,color));
                tint.b *= 1 - .34*smoothstep(.9,1,color);
                return tint * (core+halo) * power * (1-smoothstep(.09,.17,abs(depth)));
            }

            float3 space(float3 d, float pixel)
            {
                // Earth departure 2178-06-05, Venus approach 2178-11-07.
                // JPL approximate J2000 elements, two-body transfer; incoming
                // v-infinity 3.09 km/s, periapsis radius 7100 km, range 10822 km.
                // Galactic north and l=0 in the same ship frame as the material.
                const float3 normal = float3(0.4002584, 0.8843335, 0.2403071);
                float lat = dot(d,normal);
                // Deep Star Maps 2020, NASA SVS / Ernie Wright, Gaia DR2 (ESA/Gaia/DPAC).
                // https://science.nasa.gov/svs/deep-star-maps-2020/
                const float3 center = float3(0.4831455, 0.0191839, -0.8753299);
                float3 across = cross(center,normal);
                float facing = dot(d,center);
                float3 sky = float3(.00043,.00062,.00108);
                float clusters = 0;
                [branch] if (abs(lat)<.7071)
                {
                    // Longitude wraps. Use angular pixel size for LOD so the
                    // seam never produces a discontinuity in the derivatives.
                    float2 uv = .5 + float2(atan2(dot(d,across),facing),4*asin(lat)) / (2*PI);
                    float lod = max(0,log2(pixel * _Dust_TexelSize.z / (2*PI)));
                    float field = SAMPLE_TEXTURE2D_LOD(_Dust,sampler_Dust,uv,lod).r;
                    clusters = field*field * 3.125 * (1-smoothstep(.51,.7071,abs(lat)));
                    float core = pow(saturate(facing),4);
                    // Keep the extinction lanes dark between warm star clouds.
                    float haze = SAMPLE_TEXTURE2D_LOD(_Dust,sampler_Dust,uv,lod+4).r;
                    float local = saturate(.42 + 3.3*(field-haze));
                    float3 tint = lerp(float3(.53,.66,1.05),float3(1,.57,.31),core*smoothstep(.34,.80,field));
                    tint = lerp(tint, float3(1,.91,.83),.64*smoothstep(.76,1,field));
                    sky += tint * clusters * (.051+.195*core) * (.26+local) * smoothstep(.08,.51,field);
                    sky += float3(.009,.013,.025)*core*haze*haze*(1-smoothstep(.28,.63,abs(lat)));
                }
                // Interstellar dust dims the background stars more than nearby ones.
                sky += stars(d,39,.00065,pixel)*8.6;
                sky += stars(d.yzx,85,.00034,pixel)*2.3;
                sky += stars(d.zxy,159,.00027,pixel)*(.15+clusters*4.75);
                sky += stars(d,283,.00021,pixel)*(.12+clusters*2.0);
                return sky;
            }

            float noise(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_Noise,sampler_Noise,uv,0).r; }
            float3 solarLight(float3 d, float3 sun, float pixel)
            {
                float radius = sin(radians(_SunRadius));
                float3 delta = d-sun;
                float dist2 = dot(delta,delta)/(radius*radius);
                [branch] if (dist2 >= 3600) return 0;

                float r = sqrt(dist2);
                float aa = .6*pixel/radius;
                float edge = max(0,r-1);
                float3 radial = delta*rsqrt(max(1e-10,dot(delta,delta)));
                float2 uv = float2(dot(radial,normalize(cross(float3(0,1,0),sun))),radial.y);
                float rays = noise(uv*.31+.18) + .45*noise(uv*1.67) - .725;
                float streamers = exp2(2.1*rays);
                float glow = .53*exp2(-1.8*edge) + .14*streamers/(1+.17*edge*edge);
                glow += .033*exp2(-.12*edge)+.0045*exp2(-.045*edge);
                float3 corona = lerp(float3(1,.54,.27),float3(1,.84,.63),exp2(-.73*edge))
                                * glow*(1-smoothstep(36,60,r));

                float mu = sqrt(saturate(1-dist2));
                float3 disc = lerp(float3(.74,.4,.155),float3(1,.89,.69),mu);
                return _SunIntensity * lerp(disc,corona,smoothstep(1-aa,1+aa,r));
            }

            float3 venus(float3 n, float3 sun, float footprint)
            {
                // Sample the pre-advected cloud deck on the curved hemisphere.
                float2 tilted = float2(.968*n.x-.251*n.y,.251*n.x+.968*n.y);
                float2 uv = .5 + float2(atan2(tilted.x,n.z),asin(clamp(tilted.y,-1,1))) / PI;
                float lod = max(0,log2(footprint*_Clouds_TexelSize.z / (PI*max(.35,n.z)))-.45);
                float optical = SAMPLE_TEXTURE2D_LOD(_Clouds,sampler_Clouds,uv,lod).r;
                float mu = dot(n,sun);
                float grazing = 1-saturate(n.z);
                float path = grazing*grazing;
                float small = SAMPLE_TEXTURE2D_LOD(_Clouds,sampler_Clouds,uv,lod+3).r;
                float deck = (optical-.5)*2.48 + (optical-small)*.83;
                // Low contrast in direct sunlight, longer shadows toward dusk.
                float twilight = 1-smoothstep(-.08,.55,mu);
                float3 albedo = float3(.78,.511,.345) + float3(.53,.48,.375)*deck*(1+.53*twilight);
                float3 scatter = lerp(float3(1,.615,.31),float3(1,.935,.88),smoothstep(-.07,.48,mu));
                float beam = max(0,mu+deck*.033*twilight);
                float irradiance = .5*(beam + sqrt(beam*beam+.012));
                float direct = pow(irradiance,.75)*smoothstep(-.12,.035,mu);
                float3 color = 1.12 * max(.05,albedo) * scatter * direct;
                // Multiple scattering softens the terminator and washes out
                // local contrast along the long line of sight near the limb.
                float diffuse = smoothstep(-.18,.32,mu);
                color += float3(.084,.047,.031)*diffuse + float3(.018,.012,.009)*saturate(.55+deck*.66);
                float rim = smoothstep(-.15,.31,mu);
                color = lerp(color,float3(2.06,1.67,1.38)*rim,path*.87);
                color += float3(.82,.77,.73)*pow(grazing,5)*rim;
                return color + float3(.00026,.00034,.00046);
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
                float3 sunDir = normalize(_SunDirection.xyz);
                float3 sky = 0;
                [branch] if (!nearPlanet || r>1-aa)
                {
                    float distanceSq = dot(d-sunDir,d-sunDir);
                    float visibility = lerp(.09,.96,smoothstep(.002,.105,distanceSq));
                    sky = space(d,pixel)*visibility + solarLight(d,sunDir,pixel);
                }
                [branch] if (nearPlanet)
                {
                    // The light direction is shared with the visible solar disc.
                    // Local +Z points back to the observer.
                    float3 sun = float3(dot(sunDir,right),dot(sunDir,up),-dot(sunDir,axis));
                    float limb = smoothstep(-.15,.4,dot(q,sun.xy)*sqrt(1-radius*radius)+radius*sun.z);
                    float h = max(0,r-1);
                    sky += float3(1,.75,.56)*limb*(1-smoothstep(.07,.12,h))*(1.72*exp(-245*h)+.159*exp(-47*h)+.011*exp(-23*h));
                    if (r<1+aa)
                    {
                        // Ray/sphere intersection in the camera-facing basis.
                        float z = sqrt(saturate(1-dot(q,q)));
                        float cosAngle = dot(d,axis);
                        float3 n = float3(q*(cosAngle-radius*z),radius*dot(q,q)+cosAngle*z);
                        sky = lerp(venus(normalize(n),sun,pixel/radius),sky,smoothstep(1-aa,1+aa,r));
                    }
                }
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
