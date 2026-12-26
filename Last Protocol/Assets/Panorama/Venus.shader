Shader "Last Protocol/Venus sky"
{
    Properties
    {
        _Noise ("Seamless noise", 2D) = "gray" {}
        _Dust ("Milky Way", 2D) = "black" {}
        _Clouds ("Venus cloud cover", 2D) = "gray" {}
        _Direction ("Planet direction", Vector) = (.12,.235,-1,0)
        _Radius ("Angular radius (degrees)", Range(2,40)) = 16
        _SunDirection ("Sun direction in world space", Vector) = (.69,.085,-1,0)
        _SunRadius ("Sun angular radius (degrees)", Range(.2,2)) = .85
        _SunIntensity ("Sun intensity", Range(0,16)) = 3.6
        _Phase ("Venus phase bias", Range(-1,1)) = -.45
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
            TEXTURE2D(_Dust);
            SAMPLER(sampler_Dust);
            TEXTURE2D(_Clouds);
            SAMPLER(sampler_Clouds);
            CBUFFER_START(UnityPerMaterial)
                float4 _Direction, _SunDirection, _Dust_TexelSize, _Clouds_TexelSize;
                float _Radius, _SunRadius, _SunIntensity, _Phase;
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
                float3 normal = normalize(float3(-.52,.83,.22));
                float lat = dot(d,normal);
                // Deep Star Maps 2020, NASA SVS / Ernie Wright, Gaia DR2 (ESA/Gaia/DPAC).
                // https://science.nasa.gov/svs/deep-star-maps-2020/
                float3 target = float3(-.52,-.102,-.846);
                float3 center = normalize(target-normal*dot(normal,target));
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
                    float core = pow(saturate(facing),5);
                    float3 tint = lerp(float3(.63,.76,.96),float3(1,.84,.69),.1+.8*core);
                    sky += tint * clusters * .089;
                }
                // Interstellar dust dims the background stars more than nearby ones.
                sky += stars(d,39,.00065,pixel)*5.8;
                sky += stars(d.yzx,85,.00034,pixel)*1.38;
                sky += stars(d.zxy,159,.00027,pixel)*(.079+clusters*3.6);
                return sky;
            }

            float noise(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_Noise,sampler_Noise,uv,0).r; }
            float3 solarLight(float3 d, float3 sun, float pixel)
            {
                float radius = sin(radians(_SunRadius));
                float3 delta = d-sun;
                float dist2 = dot(delta,delta)/(radius*radius);
                [branch] if (dist2 >= 400) return 0;

                float r = sqrt(dist2);
                float aa = .6*pixel/radius;
                float edge = max(0,r-1);
                float3 radial = delta*rsqrt(max(1e-10,dot(delta,delta)));
                float2 uv = float2(radial.x-.57*radial.z,radial.y);
                float rays = noise(uv*.31+.18) + .45*noise(uv*1.67) - .725;
                float streamers = exp2(2.1*rays);
                float glow = .32*exp2(-4.8*edge) + .13*streamers/(1+edge*edge);
                glow += .018*exp2(-.26*edge);
                float3 corona = float3(1,.58,.26)*glow*(1-smoothstep(10,20,r));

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
                float deck = (optical-.5)*1.65;
                // Low contrast in direct sunlight, longer shadows toward dusk.
                float twilight = 1-smoothstep(-.08,.55,mu);
                float3 albedo = float3(.96,.88,.735) + float3(.28,.37,.44)*deck*(1+.53*twilight);
                float3 scatter = lerp(float3(1,.615,.31),float3(1,.974,.93),smoothstep(-.07,.48,mu));
                float beam = max(0,mu+deck*.033*twilight);
                float irradiance = .5*(beam + sqrt(beam*beam+.012));
                float direct = pow(irradiance,.75)*smoothstep(-.12,.035,mu);
                float3 color = 1.39 * albedo * scatter * direct;
                // Multiple scattering softens the terminator and washes out
                // local contrast along the long line of sight near the limb.
                float diffuse = smoothstep(-.18,.32,mu);
                color += float3(.126,.09,.065)*diffuse;
                float rim = smoothstep(-.15,.31,mu);
                color = lerp(color,float3(.97,.97,1.02)*rim,path*.79);
                color += float3(.48,.65,.83)*pow(grazing,5)*rim;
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
                    float visibility = lerp(.28,.95,smoothstep(.002,.20,distanceSq));
                    sky = space(d,pixel)*visibility + solarLight(d,sunDir,pixel);
                }
                [branch] if (nearPlanet)
                {
                    // Align the bright side to the Sun, retaining an art-directed phase.
                    float2 projected = float2(dot(sunDir,right),dot(sunDir,up));
                    float3 sun = normalize(float3(projected,_Phase*length(projected)) + float3(0,0,1e-6));
                    float limb = smoothstep(-.17,.48,dot(q,sun.xy));
                    float h = max(0,r-1);
                    sky += float3(.86,.935,1)*limb*(1.16*exp(-430*h)+.047*exp(-68*h));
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

