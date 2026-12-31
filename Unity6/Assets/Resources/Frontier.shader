Shader "DryCreek/Frontier"
{
    Properties
    {
        _Mode ("Mode", Float) = 0
        _Hurt ("Hit flash", Float) = 0
        _SightGap ("Clear the rancher's sight", Float) = 0
        _Tree ("Clearable tree", Float) = 0
        _Open ("Building stepped aside", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Mode, _Hurt, _Tree, _Open;
            float _SightGap;
        CBUFFER_END
        #include "Country.hlsl"

        // Vertex alpha says what a surface is. See the constants in Model.cs.
        struct Attributes { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
        bool IsLeaf(float kind) { return kind<.79; }
        bool IsGlow(float kind) { return abs(kind*255-254)<.5; }
        bool IsFlat(float kind) { return kind*255>254.5; }
        bool IsEarth(float kind) { return abs(kind*255-251)<.5; }
        bool IsRock(float kind) { return abs(kind*255-250)<.5; }
        bool IsDirt(float kind) { return abs(kind*255-249)<.5; }
        bool IsSoft(float kind) { return abs(kind*255-252)<.5; }

        // Every pass must bend leaves the same way or their shadows and shading would come loose.
        float3 Breeze(float3 w,float kind)
        {
            if(!IsLeaf(kind)) return w;
            float t=_Time.y*1.55+dot(w.xz,float2(.42,.31));
            float blow=Gust(w.xz),gust=.42+.95*blow;
            float2 push=float2(sin(t)+.42*sin(t*2.3+w.z*1.9),.6*cos(t*.83+w.x*1.3));
            push+=float2(.76,.18)*(_FrontWind.y+.9*blow);
            w.xz+=push*gust*(kind/.784)*(.5+.34*_FrontWind.y)*saturate(w.y-Land(w.xz).a);
            return w;
        }

        // How much of a surface to draw where it stands between the camera and the rancher.
        // Walls open completely. A tree keeps its whole shape and only turns see-through over the rancher.
        float Showing(float3 w,float kind)
        {
            if(IsEarth(kind) || _Mode>.5 && _Mode<1.5) return 1;
            float up=w.y-Land(w.xz).a;
            // A whole building in the way fades down to the ground.
            if(_Open>0) return 1-_Open;
            float3 sight=normalize(_WorldSpaceCameraPos-_Lamp.xyz);
            float3 rel=w-_Lamp.xyz;
            float along=dot(rel,sight);
            float radius=length(rel-sight*along);
            if(_Tree>.5 || IsLeaf(kind))
            {
                // Ease through the outer branches when orbiting in close quarters.
                float lens=smoothstep(.4,1.6,distance(w,_WorldSpaceCameraPos));
                return lens*lerp(1,lerp(.42,1,smoothstep(.55,1.5,radius)),smoothstep(.35,1.1,along)*smoothstep(.3,.8,up));
            }
            if(along<1.15 || up<.3) return 1;
            return smoothstep(.72,1.25,radius);
        }
        // A fixed, even pattern. It never changes from one frame to the next.
        float Stipple(float2 pixel) { return frac(52.9829189*frac(dot(floor(pixel),float2(.06711056,.00583715)))); }
        // Only the rancher's renderers opt in. Keep the hat's shadow intact.
        void ClearSight(float2 pixel)
        {
            if(_SightGap>.5)
            {
                float radius=length(pixel-.5*_ScaledScreenParams.xy)/_ScaledScreenParams.y;
                clip(smoothstep(.045,.145,radius)-Stipple(pixel)*.98-.01);
            }
        }
        void CutAway(float3 w,float kind,float2 pixel)
        {
            ClearSight(pixel);
            clip(Showing(w,kind)-Stipple(pixel)*.98-.01);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            // Edge smoothing also blends the see-through parts.
            AlphaToMask On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _Posts[16];
            int _PostCount;
            struct Pixel
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float3 paint:TEXCOORD2;
                float3 local:TEXCOORD3;
                nointerpolation float kind:TEXCOORD4;
            };
            Pixel Vert(Attributes v)
            {
                Pixel o;
                o.world=Breeze(TransformObjectToWorld(v.pos.xyz),v.color.a);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.paint=SRGBToLinear(v.color.rgb);
                o.local=v.pos.xyz;
                o.kind=v.color.a;
                return o;
            }

            // Scanned surfaces. Each is divided by its own average, so it only adds what the painted colours lack.
            TEXTURE2D(_TrackMap); TEXTURE2D(_TrackBump); TEXTURE2D(_SoilMap); TEXTURE2D(_SoilBump); TEXTURE2D(_GrassMap); TEXTURE2D(_GrassBump);
            TEXTURE2D(_CliffMap); TEXTURE2D(_CliffBump); TEXTURE2D(_StoneMap); TEXTURE2D(_StoneBump); TEXTURE2D(_TimberMap); TEXTURE2D(_TimberBump);
            SAMPLER(sampler_TrackMap);
            #define SCAN(map,uv) SAMPLE_TEXTURE2D(map,sampler_TrackMap,uv).rgb
            // Two patches of the same ground, so that no pattern repeats across a field.
            float3 Scatter(TEXTURE2D_PARAM(map,s),float2 uv,float mix) { return lerp(SAMPLE_TEXTURE2D(map,s,uv).rgb,SAMPLE_TEXTURE2D(map,s,uv.yx*.83+.37).rgb,mix); }
            float2 ScatterBump(TEXTURE2D_PARAM(map,s),float2 uv,float mix) { return lerp(SAMPLE_TEXTURE2D(map,s,uv).rg*2-1,SAMPLE_TEXTURE2D(map,s,uv.yx*.83+.37).gr*2-1,mix); }
            // Laid on from three sides.
            float3 Around(TEXTURE2D_PARAM(map,s),float3 at,float3 side) { return SAMPLE_TEXTURE2D(map,s,at.zy).rgb*side.x+SAMPLE_TEXTURE2D(map,s,at.xz).rgb*side.y+SAMPLE_TEXTURE2D(map,s,at.xy).rgb*side.z; }
            float3 AroundBump(TEXTURE2D_PARAM(map,s),float3 at,float3 side)
            {
                float2 a=SAMPLE_TEXTURE2D(map,s,at.zy).rg*2-1,b=SAMPLE_TEXTURE2D(map,s,at.xz).rg*2-1,c=SAMPLE_TEXTURE2D(map,s,at.xy).rg*2-1;
                return float3(0,a.y,a.x)*side.x+float3(b.x,0,b.y)*side.y+float3(c.x,c.y,0)*side.z;
            }

            // Brushed grain that stays on the object when it moves.
            float Grain(float3 at,float3 n)
            {
                float3 side=pow(abs(n),4);
                side/=dot(side,1);
                float3 g=float3(Noise(at.zy*float2(2.6,17)),Noise(at.xz*float2(2.6,17)),Noise(at.xy*float2(2.6,17)));
                float3 fine=float3(Noise(at.zy*float2(9,43)),Noise(at.xz*float2(9,43)),Noise(at.xy*float2(9,43)));
                return dot(g*.65+fine*.35,side);
            }

            float Ripple(float2 uv,float2 flow)
            {
                return Noise(uv*float2(1.1,2.7)-flow)*.55+Noise(uv*float2(3.1,5.6)-flow*2.2+9)*.3+Noise(uv*float2(9,13)-flow*4)*.15;
            }

            float RainRings(float2 at)
            {
                float2 tile=at*1.9;
                float seed=Hash(floor(tile));
                float age=frac(_Time.y*2.4+seed*15);
                float r=length(frac(tile)-.5+.31*(float2(seed,frac(seed*81))-.5));
                return (1-smoothstep(.012,.05,abs(r-age*.39)))*(1-age)*_FrontSky.y;
            }

            float3 Water(float3 w,float3 toEye,Light sun,float3 sky,float clouds)
            {
                float2 uv=w.xz;
                bool pond=abs(uv.x+16)<7 && abs(uv.y+25)<6;
                float across=Creek(uv);
                bool creek=!pond && abs(across)<4;
                float2 flow=creek?float2(_Time.y*.62,0):float2(.08,.05)*_Time.y;
                float h=Ripple(uv,flow);
                float3 n=normalize(float3(h-Ripple(uv+float2(.07,0),flow),creek?.17:.3,h-Ripple(uv+float2(0,.07),flow)));
                float edge=creek?abs(across)/1.62:pond?length((uv-float2(-16,-25))/float2(4.65,3.48)):.62;
                float3 tint=lerp(float3(.010,.105,.150),float3(.060,.360,.320),smoothstep(.25,1.02,edge+(h-.5)*.35));
                float3 light=sky*.75+sun.color*sun.shadowAttenuation*clouds*.62*saturate(sun.direction.y);
                float3 color=tint*light*1.25;
                float grazing=pow(1-saturate(dot(n,toEye)),3);
                color+=sky*lerp(float3(.9,1.05,1.2),float3(1.5,.85,.5),_Evening)*(.05+.75*grazing);
                float3 half_=normalize(sun.direction+toEye);
                color+=sun.color*sun.shadowAttenuation*clouds*pow(saturate(dot(n,half_)),190)*3.2;
                float lace=Noise(uv*float2(1.7,6)-flow*1.5)*.6+Noise(uv*float2(5,11)-flow*2.6)*.4;
                float bank=smoothstep(.70,1,edge);
                float foam=smoothstep(.60,.70,lace+bank*.32-.12)*bank+smoothstep(.76,.82,lace)*.35*(creek?1:0);
                color=lerp(color,float3(.80,.90,.90)*light*1.15,saturate(foam)*.72);
                if(_Frost>.5) color=lerp(color,float3(.62,.78,.88)*light,smoothstep(.62,.9,edge+(h-.5)*.3)*.8);
                if(_FrontSky.y>0) color+=RainRings(uv)*sky*.62;
                return color;
            }

            float3 bareside(float3 n) { float3 s=pow(abs(n)+1e-4,4); return s/dot(s,1); }
            float side_wall(float3 n) { return smoothstep(.55,.2,abs(n.y)); }

            half4 Frag(Pixel p,FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target
            {
                if(_Mode>4.5)
                {
                    // Inventory pictures have their own fixed lamp.
                    float3 m=normalize(p.normal+float3(0,1e-5,0))*(IsFlat(p.kind)?IS_FRONT_VFACE(side,1,-1):1);
                    float lit=saturate(dot(m,normalize(float3(-.45,.75,-.6)))*.6+.4);
                    float glint=pow(saturate(dot(m,normalize(float3(-.35,.6,-.9)))),24)*.22;
                    return half4(p.paint*(float3(.36,.36,.46)+float3(1.18,1.06,.88)*lit)+glint,1);
                }
                if(_Mode>2.5)
                {
                    // Preserve the façade and roof detail so the entrance is clear while rotating.
                    float3 tint=_Mode<3.5?float3(.04,.81,.44):float3(1,.05,.02);
                    float shade=.57+.31*abs(p.normal.y)+.12*p.normal.x;
                    return half4(lerp(p.paint,tint,_Mode<3.5?.42:.66)*shade,1);
                }
                if(_Mode>1.5) return half4(p.paint*1.35,1);
                ClearSight(p.pos.xy);
                float solid=Showing(p.world,p.kind);
                if(solid<=0) discard;
                if(solid<.999) solid=saturate(solid+(Stipple(p.pos.xy)-.5)*.3);
                clip(solid-.02);

                bool leaf=IsLeaf(p.kind), glow=IsGlow(p.kind), inside=_Room>.5;
                float3 w=p.world;
                float4 land=Land(w.xz);
                float up=w.y-land.a;
                bool ranch=OnRanch(w.xz);
                float3 n=normalize(p.normal+float3(0,1e-5,0));
                if(IsFlat(p.kind)) n*=IS_FRONT_VFACE(side,1,-1);
                float3 toEye=normalize(_WorldSpaceCameraPos-w);
                float reach=distance(w,_WorldSpaceCameraPos);
                AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(p.pos));
                // Leaves and grass take shadows from what stands over them, not from each other.
                // The ground is sampled just above itself, or the thin edges of trails would draw lines.
                bool earth=IsEarth(p.kind), rock=IsRock(p.kind), dirt=IsDirt(p.kind);
                bool ground=earth || !leaf && !rock && !dirt && !IsSoft(p.kind) && !inside && w.y<.04 && w.y>-.005 && abs(land.a)<.01;
                Light sun=GetMainLight(TransformWorldToShadowCoord(leaf?w+_MainLightPosition.xyz*.9:ground?w+float3(0,.04,0):w));
                if(leaf) { ao.indirectAmbientOcclusion=lerp(1,ao.indirectAmbientOcclusion,.45); ao.directAmbientOcclusion=1; }
                float clouds=inside?1:lerp(1,.60,smoothstep(.46,.64,Fbm(w.xz*.042+_Time.y*float2(.016,.009)))*_SunUp);

                // Cool light from above and warm light off the sand.
                float3 sky=lerp(float3(.105,.150,.300),float3(.46,.545,.70),_SunUp);
                sky=lerp(sky,float3(.56,.45,.52),_Evening*.55);
                float3 bounce=lerp(float3(.060,.066,.125),float3(.40,.295,.205),_SunUp);
                sky*=lerp(float3(1,1,1),float3(.68,.78,.97),_FrontSky.x);
                bounce*=1-.39*_FrontSky.x;
                if(_Mode>.5) return half4(Air(Water(w,toEye,sun,sky,clouds),w,reach),solid);

                float3 albedo=lerp(p.paint,float3(2,.32,.16),_Hurt);
                if(ground && !earth) n=float3(0,1,0);
                if(ground)
                {
                    float2 uv=w.xz;
                    float broad=Fbm(uv*.21), mid=Noise(uv*4.7), fine=Noise(uv*21);
                    // The cross lane only runs through the old home ranch.
                    float lane=max(abs(uv.y+17),abs(uv.x)-29.6),road=smoothstep(.62,1.05,min(abs(uv.y),min(abs(uv.x),lane)));
                    // Trails fray into the sand instead of ending on a ruled line.
                    float edge=ranch?min(abs(uv.y)-.95,min(uv.y>0?max(abs(uv.x)-.85,uv.y-7.9):max(abs(uv.x)-.48,-RANCH_SOUTH-1-uv.y),
                        max(abs(uv.y+17)-.48,abs(uv.x)-30))):land.r;
                    float ragged=edge+(Noise(uv*2.7+11)-.5)*.34+(fine-.5)*.16;
                    float3 trail=float3(.846,.509,.198),sand=float3(.708,.356,.120);
                    bool meets=!earth && abs(edge)<.45 && w.y<.0245;
                    float worn=earth || meets?smoothstep(.10,-.10,ragged):smoothstep(.72,.80,p.paint.r);
                    float3 tone=meets?1:clamp(p.paint/lerp(sand,trail,earth?0:worn),.2,1.5);
                    float patch=smoothstep(.36,.64,Noise(uv*.43+17));
                    float3 soil=Scatter(TEXTURE2D_ARGS(_SoilMap,sampler_TrackMap),uv*.36,patch)*1.22,track=Scatter(TEXTURE2D_ARGS(_TrackMap,sampler_TrackMap),uv*.30,patch)*.92;
                    albedo=earth?lerp(soil*tone,track,worn):lerp(soil,track,worn)*tone;
                    float2 relief=lerp(ScatterBump(TEXTURE2D_ARGS(_SoilBump,sampler_TrackMap),uv*.36,patch),ScatterBump(TEXTURE2D_ARGS(_TrackBump,sampler_TrackMap),uv*.30,patch),worn);
                    // Packed earth, drifted sand and small stones.
                    albedo*=(.80+.25*broad+.10*mid+.08*fine)*float3(.97,.95,1.02);
                    albedo=lerp(albedo,albedo*float3(.86,.75,.66),smoothstep(.50,.72,Fbm(uv*.13+7))*.8*(ranch?road:smoothstep(-.1,.6,edge)));
                    albedo=lerp(albedo,albedo*float3(1.10,1.06,.98),smoothstep(.70,.86,Noise(uv*float2(1.1,2.7)+3)));
                    if(earth || abs(w.y)<.001)
                    {
                        float patchiness=sin(uv.x*.52+sin(uv.y*.77))+cos(uv.y*.68+sin(uv.x*.41))+.64*sin(uv.x*2.0+uv.y*1.36);
                        // Grass thins out toward the red rock and stays off the tracks.
                        float lush=land.g*(ranch?smoothstep(.75,2,abs(uv.y))*smoothstep(.42,1,abs(uv.x))*smoothstep(.41,1,lane):smoothstep(-.1,1.1,edge));
                        float dry=smoothstep(0,1,land.b+(broad-.5)*1.2*saturate(land.b*8));
                        lush*=1-.85*dry;
                        albedo=lerp(albedo,albedo*float3(1.04,.68,.55),dry*.8);
                        float turf=lush*(smoothstep(-1.45,1.62,patchiness)*.78+.22);
                        turf=smoothstep(.20,.62,turf+(mid-.5)*.34+(fine-.5)*.42);
                        float3 blade=lerp(float3(.235,.300,.070),float3(.420,.430,.120),saturate(fine*.75+broad*.4));
                        blade=lerp(blade,float3(.50,.36,.11),_Fall*.6);
                        // Gusts lay the grass over and show its pale side.
                        blade*=1+.24*(Gust(uv)-.3)*saturate(1.4-reach/70);
                        float3 sward=Scatter(TEXTURE2D_ARGS(_GrassMap,sampler_TrackMap),uv*.42,patch)/float3(.293,.250,.113);
                        albedo=lerp(albedo,blade*lerp(1,sward,.85)*.82,turf*.86);
                        relief=lerp(relief,ScatterBump(TEXTURE2D_ARGS(_GrassBump,sampler_TrackMap),uv*.42,patch),turf);
                        albedo*=lerp(.70,1,smoothstep(2.1,3.3,abs(Creek(uv))));
                        // Slopes too steep for soil show the layers of stone.
                        float bare=smoothstep(.84,.68,normalize(p.normal+float3(0,1e-5,0)).y);
                        float strata=Noise(float2(w.y*1.7+Noise(uv*.3)*1.6,3.1));
                        albedo=lerp(albedo,lerp(float3(.40,.150,.062),float3(.66,.33,.155),smoothstep(.2,.8,strata))*.82*lerp(1,Around(TEXTURE2D_ARGS(_CliffMap,sampler_TrackMap),w*.16,bareside(p.normal))/float3(.216,.089,.029),.8),bare);
                    }
                    n=normalize(n+float3(relief.x,0,relief.y)*1.1*saturate(1.35-reach/60));
                }
                else if(dirt)
                {
                    float patch=smoothstep(.36,.64,Noise(w.xz*.43+17));
                    albedo*=Scatter(TEXTURE2D_ARGS(_SoilMap,sampler_TrackMap),w.xz*.55,patch)*1.22/float3(.708,.356,.120)*(.72+.40*Noise(w.xz*13)+.22*Noise(w.xz*41))*lerp(.55,1.08,smoothstep(.01,.09,up));
                    float2 relief=ScatterBump(TEXTURE2D_ARGS(_SoilBump,sampler_TrackMap),w.xz*.55,patch); n=normalize(n+float3(relief.x,0,relief.y)*1.7*saturate(1.35-reach/60));
                }
                else if(rock)
                {
                    float3 side=pow(abs(n),4); side/=dot(side,1);
                    float3 at=w*float3(1,1.15,1);
                    float near=saturate(1.3-reach/60);
                    float blotch=Noise(at.zy*.9)*side.x+Noise(at.xz*.9)*side.y+Noise(at.xy*.9)*side.z;
                    float grit=Noise(at.zy*8)*side.x+Noise(at.xz*8)*side.y+Noise(at.xy*8)*side.z;
                    float3 base=albedo;
                    bool red=p.paint.r>p.paint.b*2.1;
                    if(red)
                    {
                        // Sandstone was laid down in bands, thick and thin.
                        float bend=w.y+(Noise(w.xz*.23)-.5)*1.1;
                        float band=Noise(float2(bend*1.35,3.7))*.62+Noise(float2(bend*4.6,9.1))*.38;
                        albedo=lerp(base*float3(.70,.60,.56),base*float3(1.22,1.24,1.22),smoothstep(.28,.72,band));
                        // Dark streaks where rain runs down the face.
                        float streak=smoothstep(.60,.80,Noise(float2((w.x+w.z)*1.7,w.y*.16+4)))*side_wall(n);
                        albedo*=1-.26*streak;
                    }
                    else albedo*=.82+.36*blotch;
                    float3 scan=red?Around(TEXTURE2D_ARGS(_CliffMap,sampler_TrackMap),at*.24,side)/float3(.216,.089,.029):Around(TEXTURE2D_ARGS(_StoneMap,sampler_TrackMap),at*.42,side)/float3(.236,.146,.081);
                    albedo*=lerp(1,min(scan,2.4),red?.80:.95)*.94;
                    // Cracks.
                    float seam=abs(Noise(at.zy*float2(1.9,.55)+3)*side.x+Noise(at.xz*1.3+7)*side.y+Noise(at.xy*float2(1.9,.55)+11)*side.z-.5);
                    albedo*=1-.34*near*smoothstep(.56,.74,Noise(at.xz*.8+at.y*.7+21))*(1-smoothstep(.004,.034,seam));
                    // Edges wear pale. Dust and grass settle on whatever is level.
                    float level=smoothstep(.72,.94,n.y+(blotch-.5)*.3);
                    float3 settled=lerp(float3(.70,.40,.17),lerp(float3(.30,.34,.10),float3(.42,.42,.13),grit),saturate(land.g*1.3-land.b)*smoothstep(.35,.62,blotch+land.g*.2));
                    albedo=lerp(albedo,settled*(.82+.3*grit),level*(red?.62:.50)*(up<2.4 || red?1:.8));
                    // The foot of a stone is stained by the soil it sits in.
                    albedo=lerp(albedo*float3(.86,.76,.66),albedo,smoothstep(-.04,.26,up+(blotch-.5)*.2));
                    float3 bump=red?AroundBump(TEXTURE2D_ARGS(_CliffBump,sampler_TrackMap),at*.24,side):AroundBump(TEXTURE2D_ARGS(_StoneBump,sampler_TrackMap),at*.42,side);
                    n=normalize(n+bump*1.15*near);
                }
                else if(!leaf && !IsSoft(p.kind) && !glow)
                {
                    // Old timber, with the grain running the long way. Iron and china take much less of it.
                    float3 side=pow(abs(p.normal),4)+1e-4; side/=dot(side,1); float3 at=p.local*.62;
                    float most=max(p.paint.r,max(p.paint.g,p.paint.b)),least=min(p.paint.r,min(p.paint.g,p.paint.b)),dyed=smoothstep(.10,.42,(most-least)/(most+.02));
                    float grain=dot(SCAN(_TimberMap,at.yz)*side.x+SCAN(_TimberMap,at.zx)*side.y+SCAN(_TimberMap,at.yx)*side.z,float3(.3,.59,.11))/.128;
                    albedo*=lerp(1,clamp(grain,.38,1.55),lerp(.30,.72,dyed)*saturate(1.5-reach/70));
                }
                // Layered sandstone on the distant bluffs.
                if(!inside && !ranch && IsFlat(p.kind) && !earth && up>.3 && p.paint.r>p.paint.b*2.2 && land.r<20 && !(w.x>248 && w.x<388 && w.z>-13 && w.z<67))
                {
                    float band=w.y*2.1+Noise(w.xz*.4)*1.2;
                    albedo*=.84+.30*smoothstep(.25,.75,Noise(float2(band,3.7)));
                }
                if(leaf)
                {
                    // Cottonwoods and grass turn gold in the fall.
                    float green=saturate((albedo.g-albedo.r*.72)*5)*step(albedo.b,albedo.r*1.25); // Not the evergreens.
                    float turning=saturate(_Fall*(.62+.55*Noise(w.xz*.31)))*green;
                    float bright=dot(albedo,float3(.35,.55,.1));
                    albedo=lerp(albedo,lerp(float3(1.9,.62,.06),float3(2.2,1.25,.12),Noise(w.xz*.31+5))*bright*1.35,turning);
                }
                if(_Frost>.5)
                {
                    float drift=sin(w.x*.91+w.z*.63)*.09+cos(w.z*1.79)*.06;
                    float snow=smoothstep(.54,.95,n.y+drift);
                    float path=ranch?smoothstep(.32,1.25,min(abs(w.x),min(abs(w.z),abs(w.z+17)))):smoothstep(-.6,.5,land.r);
                    // It brushes off people, horses and cattle.
                    if(!IsSoft(p.kind)) albedo=lerp(albedo,float3(.77,.88,1),snow*(earth || w.y<.05?.52+.42*path:.65));
                }

                float facing=dot(n,sun.direction);
                float key=(leaf?saturate(facing*.62+.38):saturate(facing*.92+.08))*sun.shadowAttenuation*ao.directAmbientOcclusion*clouds;
                if(inside)
                {
                    float fire=saturate(1-distance(w,float3(2.96,1,2.48))/5.4);
                    float candle=saturate(1-distance(w,float3(2.95,1.55,-.1))/2.85);
                    float windowLight=saturate(1-distance(w,float3(-2.42,2,3.4))/5);
                    float flicker=.94+.055*sin(_Time.y*11)+.044*cos(_Time.y*17);
                    float3 warm=float3(1.1,.5,.174)*flicker*(fire*fire*2.1+candle*candle*1.3);
                    if(_Room>1.5) warm=float3(.58,.39,.23);
                    else warm+=float3(.22,.34,.46)*_SunUp*windowLight;
                    float day=_Room>1.5?1:_SunUp;
                    float3 indirect=lerp(float3(.108,.108,.235),float3(.61,.50,.48),day)*(.86+.2*n.y);
                    float3 direct=lerp(float3(.094,.102,.216),float3(.78,.62,.44),day);
                    warm*=1.85-.85*day;
                    if(w.z>3.5 && p.paint.b>.55 && p.paint.r<.35)
                        return half4(lerp(float3(.034,.073,.207),float3(.48,.84,.92),_SunUp),solid);
                    float edge=min(_Hall.x-abs(w.x),_Hall.y-abs(w.z));
                    float contact=lerp(.68,1,smoothstep(0,.55,max(edge,w.y)));
                    float shine=pow(saturate(dot(n,normalize(sun.direction+toEye))),30)*.12;
                    float3 lit=albedo*((indirect+warm)*ao.indirectAmbientOcclusion+direct*key)*contact+direct*key*shine;
                    if(glow) lit+=p.paint*.55;
                    return half4(lit,solid);
                }

                float3 ambient=lerp(bounce,sky,n.y*.5+.5)*ao.indirectAmbientOcclusion;
                if(!ground) ambient*=lerp(.72,1,smoothstep(0,.7,up));
                float3 color=albedo*(ambient+sun.color*key);
                if(_FrontWind.w>0 && !leaf && !glow && !IsSoft(p.kind))
                {
                    float damp=_FrontWind.w*saturate(n.y);
                    color*=1-damp*.32;
                    if(ground)
                    {
                        float puddle=smoothstep(.56,.70,Fbm(w.xz*.52+14))*damp;
                        float gleam=.17+.34*(1-saturate(dot(n,toEye)));
                        color=lerp(color,color*.57+sky*gleam,puddle);
                        if(_FrontSky.y>0) color+=RainRings(w.xz)*sky*(.07+.55*puddle);
                    }
                }
                if(leaf)
                {
                    float through=pow(saturate(dot(-toEye,sun.direction)*.5+.5),3);
                    color+=albedo*sun.color*through*.55*lerp(.25,1,sun.shadowAttenuation)*clouds;
                }
                else if(!ground)
                {
                    color+=sun.color*key*pow(saturate(dot(n,normalize(sun.direction+toEye))),26)*.09;
                    color+=albedo*sky*pow(1-saturate(dot(n,toEye)),3)*saturate(n.y*.6+.5)*.75;
                }
                float dark=1-_SunUp;
                if(glow)
                {
                    // Glass mirrors the sky by day and shows the lamps after sunset.
                    float streak=smoothstep(.45,.5,frac((w.x+w.y+w.z)*.62))*smoothstep(.75,.7,frac((w.x+w.y+w.z)*.62));
                    color=lerp(color,color*.62+sky*(.10+.16*streak),_SunUp*.8);
                    color+=p.paint*(.16+1.9*dark+.5*_Evening);
                }
                float lantern=saturate(1-distance(w,_Lamp.xyz)/3.7);
                [loop] for(int i=0;i<_PostCount;i++)
                    lantern=max(lantern,saturate(1-distance(w,_Posts[i].xyz)/4.8));
                float porch=_Range>.5?saturate(1-distance(w,float3(-4.6,1,2))/4.8):0;
                color+=dark*albedo*float3(2.3,1.30,.50)*(lantern*lantern+porch*porch)*ao.indirectAmbientOcclusion;
                return half4(Air(color,w,reach),solid);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex Cast
            #pragma fragment Nothing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Cast(Attributes v):SV_POSITION
            {
                float3 w=Breeze(TransformObjectToWorld(v.pos.xyz),v.color.a);
                float3 n=TransformObjectToWorldNormal(v.normal);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w,n,_LightDirection)));
            }
            half4 Nothing():SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Deep
            #pragma fragment Depth
            struct Point { float4 pos:SV_POSITION; float3 world:TEXCOORD0; nointerpolation float kind:TEXCOORD1; };
            Point Deep(Attributes v)
            {
                Point o;
                o.world=Breeze(TransformObjectToWorld(v.pos.xyz),v.color.a);
                o.pos=TransformWorldToHClip(o.world);
                o.kind=v.color.a;
                return o;
            }
            half Depth(Point p):SV_Target
            {
                if(_Mode<1.5) CutAway(p.world,p.kind,p.pos.xy);
                return p.pos.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Deep
            #pragma fragment Normals
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct Point { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; nointerpolation float kind:TEXCOORD2; };
            Point Deep(Attributes v)
            {
                Point o;
                o.world=Breeze(TransformObjectToWorld(v.pos.xyz),v.color.a);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.kind=v.color.a;
                return o;
            }
            half4 Normals(Point p,FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target
            {
                if(_Mode<1.5) CutAway(p.world,p.kind,p.pos.xy);
                float3 n=normalize(p.normal+float3(0,1e-5,0));
                if(IsFlat(p.kind)) n*=IS_FRONT_VFACE(side,1,-1);
                // Trails and pebbles lie flat, so their thin sides must not collect shade.
                if(_Room<.5 && !IsLeaf(p.kind) && !IsDirt(p.kind) && !IsSoft(p.kind) && !IsEarth(p.kind) && p.world.y<.04 && p.world.y>-.005) n=float3(0,1,0);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),0);
                #else
                    return half4(n,0);
                #endif
            }
            ENDHLSL
        }
    }
}
