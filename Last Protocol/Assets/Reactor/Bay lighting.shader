Shader "Last Protocol/Reactor bay"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Same power sequence as the server room. UV.x selects a finish on the static shell.
            float4 _HabitationEmergency;
            struct Input { float3 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct Data { float4 clipPos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float finish:TEXCOORD2; };

            Data Vert(Input v)
            {
                Data o;
                o.clipPos = TransformObjectToHClip(v.position);
                o.p = v.position;
                o.n = v.normal;
                o.finish = v.uv.x;
                return o;
            }

            half4 Frag(Data i):SV_Target
            {
                int k = (int)round(i.finish);
                float normalPower = 1 - _HabitationEmergency.x;
                float alarm = _HabitationEmergency.y;
                float standby = _HabitationEmergency.z;
                half3 white = half3(1,.943,.862);
                half3 red = half3(1,.029,.009);
                if (k==5 || k==6)
                    return half4(white*2.7*normalPower + red*(k==6 ? 3.2*alarm : 0) + .014,1);

                float3 p = i.p;
                float3 n = normalize(i.n);
                float3 eye = TransformWorldToObject(GetCameraPositionWS());
                float3 v = normalize(eye-p);
                float3 r = reflect(-v,n);
                float radius = length(p.xz);
                float grain = frac(52.982*frac(dot(floor(p*580),float3(.06711,.00583,.0341))))-.5;
                float rim = pow(1-saturate(dot(n,v)),4);
                float ao = .51+.49*smoothstep(0,.42,p.y);
                half3 albedo = half3(.028,.03,.032);                  // graphite
                if (k==1) albedo = half3(.79,.734,.655);              // powder coat
                if (k==2) albedo = half3(.006,.009,.009);             // gaskets
                if (k==3) albedo = half3(.36,.34,.32);                // steel
                if (k==4) albedo = half3(.22,.487,.369);              // coolant lines
                if (k==8) albedo = half3(.92,.56,.052);               // safety markings
                if (k==7 || k==8 || p.y<.03)
                {
                    if (k==7) albedo = half3(.112,.111,.115)*(1+.09*grain);
                    ao = .5+.5*smoothstep(0,.5,min(5.96-radius,radius-1.22));
                    // Contact under the four pressure cabinets.
                    float2 d = abs(p.xz);
                    float station = min(length(d-float2(5.336,1.631)),length(d-float2(3.12,4.626)));
                    ao *= .38+.62*smoothstep(.35,.91,station);
                }
                float band = pow(saturate(1-abs(r.y-.53)),16);
                float gloss = .017*rim + .034*band;
                if (k==3)
                {
                    albedo *= .49+.3*abs(r.y)+.07*sin(1640*p.y)+.025*grain;
                    gloss += .36*band+.31*pow(abs(r.x),18)+.21*pow(abs(r.z),16);
                }
                // Reflected segmented luminaires projected onto the deck.
                float3 hit = p+r*max(0,3.24-p.y)/max(.08,r.y);
                float arc = atan2(hit.z,hit.x+.00001)*1.27324;
                float pool = exp2(-3.6*abs(length(hit.xz)-1.81));
                float sector = pow(saturate(.5+.5*cos(arc*6.283185)),3);
                float lamp = .5+.5*abs(dot(normalize(p.xz+.0001),float2(.58,.814)));
                float diffuse = .62+.24*n.y+.18*saturate(dot(n,normalize(float3(-.6,.34,.83))));
                float flash = .16+.44*alarm*lamp+.12*p.y;
                half3 lit = white*normalPower*(albedo*diffuse*ao+gloss);
                lit += standby*(albedo*.058+red*flash*(albedo*ao+gloss));
                if (p.y < .03)
                {
                    lit += pool*(white*.17*normalPower + red*sector*.49*alarm);
                    lit += half3(.005,.073,.065)*normalPower*exp2(-2*abs(radius-1.4));
                }
                return half4(lit,1);
            }
            ENDHLSL
        }
    }
}
