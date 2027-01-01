// The creek, the pond and the hot pools. You see down through it to the real bed, bent by the ripples and dimmed by the
// depth, and it mirrors the sky and whatever stands along the bank.
Shader "DryCreek/Water"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-100" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Country.hlsl"
            #include "Sky.hlsl"
            TEXTURE2D(_WaterMap); SAMPLER(sampler_WaterMap);

            struct Attributes { float4 pos:POSITION; float4 color:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float3 world:TEXCOORD0; nointerpolation float kind:TEXCOORD1; };
            // Red tells the creek, the pond and the hot pools apart.
            Pixel Vert(Attributes v)
            {
                Pixel o; o.world=TransformObjectToWorld(v.pos.xyz); o.pos=TransformWorldToHClip(o.world); o.kind=v.color.r<.35?0:v.color.r<.7?1:2; return o;
            }

            float4 Ripple(float2 uv) { return SAMPLE_TEXTURE2D(_WaterMap,sampler_WaterMap,uv); }
            float2 Lean(float2 uv) { return Ripple(uv).rg*2-1; }
            float3 Behind(float2 uv,out float raw) { raw=SampleSceneDepth(uv); return ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP); }

            // Looks along the mirrored ray for something already on the screen.
            float4 Mirror(float3 from,float3 way,float dither)
            {
                float4 a=TransformWorldToHClip(from); float stride=.16,far=stride*(.3+dither); float3 last=from;
                [loop] for(int i=0;i<22;i++)
                {
                    float3 at=from+way*far; float4 clip_=TransformWorldToHClip(at); if(clip_.w<.1) break;
                    float2 uv=ComputeNormalizedDeviceCoordinates(clip_.xyz/clip_.w); if(any(uv<0) || any(uv>1)) break;
                    float seen=LinearEyeDepth(SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture,sampler_PointClamp,UnityStereoTransformScreenSpaceTex(uv),0).r,_ZBufferParams),gap=clip_.w-seen;
                    if(gap>0 && gap<stride*1.7+.25)
                    {
                        // Halve the last step a few times to find the edge.
                        float3 lo=last,hi=at;
                        [loop] for(int k=0;k<4;k++)
                        {
                            float3 mid=(lo+hi)*.5; clip_=TransformWorldToHClip(mid); uv=ComputeNormalizedDeviceCoordinates(clip_.xyz/clip_.w);
                            seen=LinearEyeDepth(SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture,sampler_PointClamp,UnityStereoTransformScreenSpaceTex(uv),0).r,_ZBufferParams); if(clip_.w>seen) hi=mid; else lo=mid;
                        }
                        float2 rim=smoothstep(0,.09,uv)*smoothstep(1,.91,uv);
                        return float4(SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture,sampler_LinearClamp,UnityStereoTransformScreenSpaceTex(uv),0).rgb,rim.x*rim.y);
                    }
                    last=at; stride*=1.24; far+=stride;
                }
                return 0;
            }

            half4 Frag(Pixel p):SV_Target
            {
                float3 w=p.world,toEye=normalize(_WorldSpaceCameraPos-w); float reach=distance(w,_WorldSpaceCameraPos); float2 screen=GetNormalizedScreenSpaceUV(p.pos),uv=w.xz;
                bool creek=p.kind<.5,hot=p.kind>1.5; float gust=Gust(uv),t=_Time.y,raw;
                float3 bed=Behind(screen,raw); float deep=max(0,w.y-bed.y);
                float2 tilt; float foam=0,quick=0;
                if(creek)
                {
                    // Ripples ride the current, faster in the middle. Two copies take turns, so the shear never piles up.
                    float across=Creek(uv),slope=CreekLine(uv.x+.5)-CreekLine(uv.x-.5); float2 along=normalize(float2(1,slope)),at=float2(uv.x+slope*(uv.y-CreekLine(uv.x))/(1+slope*slope),across);
                    quick=lerp(.22,.95,smoothstep(2.4,.5,abs(across)+(Noise(at*float2(.5,1.1))-.5)*.9));
                    float beat=t*.42+Noise(uv*.35)*.9,a=frac(beat),b=frac(beat+.5),mix=abs(1-2*a); float2 run=float2(quick*2.2,0);
                    float2 pa=at-run*(a-.5),pb=at-run*(b-.5)+float2(3.7,1.3);
                    float2 swirl=(float2(Noise(at*.9-float2(t*.3,0)),Noise(at*.9+7-float2(t*.3,0)))-.5)*.35; pa+=swirl; pb+=swirl;
                    tilt=lerp(Lean(pa*float2(.34,.52)),Lean(pb*float2(.34,.52)),mix)*.85+lerp(Lean(pa*float2(.93,1.27)),Lean(pb*float2(.93,1.27)),mix)*.38;
                    float riffle=smoothstep(.40,.16,deep)*quick; tilt*=.13+.17*quick+.20*riffle;
                    tilt=along*tilt.x+float2(-along.y,along.x)*tilt.y;
                    float lace=smoothstep(.10,.80,lerp(Ripple(pa*.55).b,Ripple(pb*.55).b,mix)),broken=Noise(at*float2(.8,1.9)-float2(t*.55,0));
                    foam=lace*(smoothstep(.20,.02,deep)*.55*smoothstep(.35,.65,broken)+riffle*smoothstep(.60,.80,broken)*.8);
                }
                else
                {
                    // Cat's paws wander over still water.
                    float2 wind=float2(.973,.23)*t;
                    tilt=Lean(uv*.21-wind*.021)+Lean(uv.yx*.37+float2(.3,-.7)*t*.023)*.8+Lean(uv*1.05-wind*.05+.3)*.5;
                    tilt*=hot?.045:.035+.075*gust+.10*_FrontWind.y; foam=hot?0:Ripple(uv*.38-wind*.006).b*smoothstep(.07,.0,deep)*.25;
                    if(hot) { float boil=Noise(uv*2.6+float2(0,t*.5)); tilt+=(float2(Noise(uv*3.1+t*.8),Noise(uv*3.1+9-t*.7))-.5)*.16*boil; }
                }
                if(_FrontSky.y>0) { float e=.03,r=RainRings(uv); tilt+=float2(r-RainRings(uv+float2(e,0)),r-RainRings(uv+float2(0,e)))*.45; }
                float ice=_Frost>.5 && !hot?smoothstep(.34,.14,deep+(Noise(uv*1.9)-.5)*.16)*(creek?.9:1):0; tilt*=1-ice*.9;
                tilt/=1+reach*.05; float3 n=normalize(float3(tilt.x,1,tilt.y));

                // Bend the view of the bed, unless that would pick up something standing in front of the water.
                float2 shift=mul((float3x3)UNITY_MATRIX_V,float3(tilt.x,0,tilt.y)).xy*min(deep,.5)*.30/max(1,reach*.34); float raw2; float2 bent=saturate(screen+shift); float3 bed2=Behind(bent,raw2);
                if(bed2.y<w.y+.02 && distance(bed2,_WorldSpaceCameraPos)>reach) { bed=bed2; deep=max(0,w.y-bed.y); } else bent=screen;
                float through=min(distance(bed,w),deep*3.2+.02);
                float3 seen=SampleSceneColor(bent);

                Light sun=GetMainLight(TransformWorldToShadowCoord(w)); float clouds=lerp(1,.60,smoothstep(.46,.64,Fbm(uv*.042+t*float2(.016,.009)))*_SunUp);
                float3 above=lerp(float3(.105,.150,.300),float3(.46,.545,.70),_SunUp); above=lerp(above,float3(.56,.45,.52),_Evening*.55)*lerp(float3(1,1,1),float3(.68,.78,.97),_FrontSky.x);
                float3 shine=sun.color*sun.shadowAttenuation*clouds,light=above*.8+shine*.42*saturate(sun.direction.y+.15);
                // Clear snowmelt, green pond, and the milky blue of a mineral spring.
                float3 soak=hot?float3(2.9,.75,.55):creek?float3(.95,.48,.62):float3(2.1,1.35,2.2),murk=hot?float3(.10,.40,.42):creek?float3(.060,.098,.070):float3(.050,.078,.032);
                float3 clear=exp(-soak*through); float3 color=seen*clear+murk*light*(1-clear);

                // Mirror. Small waves far away even out, so the tilt is eased before it is used.
                float3 m=normalize(float3(tilt.x*.75,1,tilt.y*.75)),way=reflect(-toEye,m); way.y=abs(way.y)+.012; way=normalize(way);
                float facing=saturate(dot(n,toEye)),fresnel=.022+.978*pow(1-facing,5); fresnel=saturate(fresnel*1.12+.018);
                float3 mirror=Sky(way); mirror=lerp(mirror,float3(.085,.095,.050)*light*1.6,smoothstep(.34,.04,way.y)*.62*(1-max(_FrontSky.z,_FrontSky.w)));
                if(reach<70) { float4 hit=Mirror(w+float3(0,.01,0),way,InterleavedGradientNoise(p.pos.xy,0)); mirror=lerp(mirror,hit.rgb,hit.a*smoothstep(70,50,reach)); }
                color=lerp(color,mirror,fresnel);
                float3 half_=normalize(sun.direction+toEye); float glint=saturate(dot(n,half_)); color+=shine*(pow(glint,900)*9+pow(glint,120)*.28);

                color=lerp(color,float3(.78,.84,.83)*light*1.05,saturate(foam)*.8);
                if(ice>0) { float crack=Ripple(uv*.33).a; color=lerp(color,lerp(float3(.50,.62,.70),float3(.86,.92,.96),saturate(.35+crack*1.6+Noise(uv*6)*.35))*light,ice*.82); }
                if(_FrontSky.y>0) color+=RainRings(uv)*above*.16;
                float lantern=saturate(1-distance(w,_Lamp.xyz)/3.7); color+=(1-_SunUp)*murk*float3(2.3,1.3,.5)*lantern*lantern;
                color=Air(color,w,reach);
                // It thins to nothing at the very edge.
                return half4(lerp(SampleSceneColor(screen),color,smoothstep(0,.045,max(0,w.y-Behind(screen,raw).y))),1);
            }
            ENDHLSL
        }
    }
}
