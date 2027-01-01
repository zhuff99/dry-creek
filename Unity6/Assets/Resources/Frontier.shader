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
        struct Attributes { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 lay:TEXCOORD0; };
        bool IsLeaf(float kind) { return kind<.79; }
        bool IsGlow(float kind) { return abs(kind*255-254)<.5; }
        bool IsFlat(float kind) { return kind*255>254.5; }
        bool IsEarth(float kind) { return abs(kind*255-251)<.5; }
        bool IsRock(float kind) { return abs(kind*255-250)<.5; }
        bool IsDirt(float kind) { return abs(kind*255-249)<.5; }
        bool IsSoft(float kind) { return abs(kind*255-252)<.5; }
        bool IsStill(float kind) { return abs(kind*255-248)<.5; }
        // Scanned building materials, from window glass at 241 up to bare boards at 247. A shop window, 240, has goods behind it.
        // The walls of a butte, which wear scans of real cliffs.
        bool IsCliff(float kind) { return abs(kind*255-238.5)<1; }
        bool IsMade(float kind) { return abs(kind*255-243.5)<4; }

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
            if(IsEarth(kind)) return 1;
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
            #include "Sky.hlsl"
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
                float2 lay:TEXCOORD5;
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
                o.lay=v.lay;
                return o;
            }

            // Scanned surfaces. Each is divided by its own average, so it only adds what the painted colours lack.
            TEXTURE2D(_TrackMap); TEXTURE2D(_TrackBump); TEXTURE2D(_SoilMap); TEXTURE2D(_SoilBump); TEXTURE2D(_GrassMap); TEXTURE2D(_GrassBump);
            TEXTURE2D(_FaceMap); TEXTURE2D(_FaceBump); TEXTURE2D(_BlockMap); TEXTURE2D(_BlockBump); TEXTURE2D(_ScreeMap); TEXTURE2D(_ScreeBump); TEXTURE2D(_CliffMap); TEXTURE2D(_CliffBump); TEXTURE2D(_StoneMap); TEXTURE2D(_StoneBump); TEXTURE2D(_TimberMap); TEXTURE2D(_TimberBump); TEXTURE2D(_PebbleMap); TEXTURE2D(_PebbleBump); TEXTURE2D(_WaterMap);
            TEXTURE2D(_BoardMap); TEXTURE2D(_BoardBump); TEXTURE2D(_PaintMap); TEXTURE2D(_PaintBump); TEXTURE2D(_BrickMap); TEXTURE2D(_BrickBump); TEXTURE2D(_RubbleMap); TEXTURE2D(_RubbleBump); TEXTURE2D(_ClayMap); TEXTURE2D(_ClayBump); TEXTURE2D(_TinMap); TEXTURE2D(_TinBump); TEXTURE2D(_RustMap);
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

            // A little standing water in something built: a trough, a tub, a well.
            float3 Still(float3 w,float3 toEye,Light sun,float3 sky,float clouds)
            {
                float2 a=SAMPLE_TEXTURE2D(_WaterMap,sampler_TrackMap,w.xz*.45+_Time.y*float2(.011,.017)).rg-.5,b=SAMPLE_TEXTURE2D(_WaterMap,sampler_TrackMap,w.zx*.61-_Time.y*float2(.013,.009)).rg-.5;
                float3 n=normalize(float3((a.x+b.y)*.16,1,(a.y+b.x)*.16)); float grazing=.03+.97*pow(1-saturate(dot(n,toEye)),5);
                float3 color=float3(.030,.040,.030)*(sky+sun.color*sun.shadowAttenuation*clouds*.5)+sky*(grazing*1.15+.05);
                color+=sun.color*sun.shadowAttenuation*clouds*pow(saturate(dot(n,normalize(sun.direction+toEye))),420)*3;
                return color+RainRings(w.xz*1.6)*sky*.5*(_Room<.5);
            }

            // What something built is made of. Takes the painter's colour and gives back the real thing in that colour, and its relief.
            float3 Built(float kind,float2 uv,float3 paint,float3 w,float up,float3 n,out float2 relief)
            {
                float k=kind*255,bright=dot(paint,float3(.3,.59,.11)); relief=0;
                float soiled=smoothstep(.75,.0,up+(Noise(float2((w.x+w.z)*1.9,w.y*.6))-.5)*.5)*(_Room<.5)*(abs(n.y)<.6);
                float3 made=paint;
                if(k>246.5)
                {
                    // Bare boards go grey and brown in the weather, whatever colour they were cut.
                    const float3 mean=float3(.125,.077,.046); float3 scan=SCAN(_BoardMap,uv); relief=SCAN(_BoardBump,uv).rg*2-1;
                    made=lerp(paint,mean*(bright/.0866),.58)*min(scan/mean,2.6);
                }
                else if(k>245.5)
                {
                    // Paint chalks and fades. It comes off first near the ground, and in patches where the weather gets at it.
                    float3 scan=SCAN(_PaintMap,uv); relief=(SCAN(_PaintBump,uv).rg*2-1)*.9;
                    float3 coat=lerp(bright,paint,.74); coat*=.80/max(.80,max(coat.r,max(coat.g,coat.b))+.12);
                    float patchy=smoothstep(.30,.72,Fbm(float2(w.x+w.z,w.y*1.4)*.55)+soiled*.35);
                    made=lerp(coat*(scan.r*2)*(.90+.16*Noise(float2(w.x+w.z,w.y)*.8)),float3(.235,.180,.125)*scan.b*2,scan.g*lerp(.18,.95,patchy)*(_Room>.5?.25:1));
                }
                else if(k>244.5) { float3 scan=SCAN(_BrickMap,uv); relief=SCAN(_BrickBump,uv).rg*2-1; made=scan*lerp(.62,paint/float3(.4336,.1928,.1014),.38); }
                else if(k>243.5) { float3 scan=SCAN(_RubbleMap,uv); relief=(SCAN(_RubbleBump,uv).rg*2-1)*1.2; made=scan*lerp(1,paint/float3(.188,.137,.076),.55); }
                else if(k>242.5)
                {
                    // Mud plaster, patched by hand every spring.
                    float3 scan=SCAN(_ClayMap,uv); relief=(SCAN(_ClayBump,uv).rg*2-1)*1.5;
                    made=scan/float3(.1696,.1021,.0450)*lerp(bright,paint,.9)*(.80+.34*Fbm(float2(w.x+w.z,w.y)*.9));
                }
                else if(k>241.5)
                {
                    float rust=smoothstep(.44,.74,Fbm(w.xz*.55+w.y*.3)+.10*Noise(w.xz*7)); relief=(SCAN(_TinBump,uv).rg*2-1)*1.2;
                    made=lerp(SCAN(_TinMap,uv)*lerp(1.7,paint/.09,.35),SCAN(_RustMap,uv)*1.9,rust*.8);
                }
                // Mud splashes up the foot of every wall.
                return lerp(made,made*.55+float3(.17,.105,.055)*.5,soiled*.55);
            }
            // The room behind a pane, drawn as if the glass were a hole: a floor, a back wall, and shelves of goods where there is something to sell.
            float3 Behind(float3 w,float3 n,float3 toEye,float shop,float3 light)
            {
                float3 in_=-toEye,along=normalize(cross(float3(0,1,0),n)); float go=max(.12,-dot(in_,n));
                float deep=shop>.5?.75:2.2; float3 at=w+in_*(deep/go); float fall=w.y-at.y; float s=dot(at,along),y=at.y;
                if(shop<.5) return light*lerp(float3(.075,.052,.036),float3(.032,.022,.016),saturate(Noise(float2(s*1.7,y*1.3))))*(.7+.5*smoothstep(.5,2.5,y));
                float shelf=.44,k=floor(y/shelf),v=frac(y/shelf),cell=floor(s/.17+k*3.7),u=frac(s/.17+k*3.7),h=Noise(float2(cell*7.3+.5,k*5.1+.5)),tone=Noise(float2(cell*3.1+9.5,k*9.7+.5));
                float3 back=float3(.060,.036,.022)*(.75+.5*Noise(float2(s*9,y*1.5)));
                float3 goods=tone<.3?float3(.34,.075,.045):tone<.45?float3(.42,.31,.15):tone<.6?float3(.09,.15,.13):tone<.75?float3(.42,.37,.28):float3(.16,.09,.05);
                float tall=.34+.5*h,wide=.30+.17*tone; bool here=h>.24 && v<tall && abs(u-.5)<wide;
                if(here) { back=goods*(.55+.6*saturate(1-abs(u-.42)*2.2)); if(v>tall*.35 && v<tall*.68 && tone>.2) back=lerp(back,float3(.48,.42,.30),.55); }
                if(v>.92) back=float3(.16,.098,.056);
                back*=lerp(.55,1,smoothstep(.95,.55,v));
                return back*light*.92;
            }
            // Old glass is never quite flat. It mirrors the sky and the street, and there is a dim room behind it.
            float3 Pane(float3 w,float3 n,float3 toEye,float3 room,float3 sky,Light sun,float clouds)
            {
                float3 warp=float3(Noise(w.zy*3.1+w.x)-.5,Noise(w.xy*2.3+7)-.5,Noise(w.xy*3.1+w.z)-.5)*.05; n=normalize(n+warp);
                float3 ray=reflect(-toEye,n); float mirror=.085+.915*pow(1-saturate(dot(n,toEye)),4);
                float3 seen=lerp(float3(.62,.43,.27)*(sky*.6+sun.color*.35)*(.55+.5*Noise(ray.xz*5+ray.y*9)),Sky(float3(ray.x,max(ray.y,.02),ray.z)),smoothstep(.0,.16,ray.y));
                float3 color=room+seen*mirror*lerp(1.35,1,mirror);
                return color+sun.color*sun.shadowAttenuation*clouds*pow(saturate(dot(ray,sun.direction)),900)*6;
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
                bool made=IsMade(p.kind), pane=p.kind*255<241.5 && p.kind*255>239.5; float3 wx=ddx(w),wy=ddy(w); float2 lx=ddx(p.lay),ly=ddy(p.lay);
                AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(p.pos));
                // Leaves and grass take shadows from what stands over them, not from each other.
                // The ground is sampled just above itself, or the thin edges of trails would draw lines.
                float sunk=Sunk(w);
                bool earth=IsEarth(p.kind), rock=IsRock(p.kind), dirt=IsDirt(p.kind), cliff=IsCliff(p.kind);
                bool ground=earth || !leaf && !rock && !dirt && !made && !cliff && !IsSoft(p.kind) && !inside && w.y<.04 && w.y>-.005 && (ranch || abs(land.a)<.01);
                Light sun=GetMainLight(TransformWorldToShadowCoord(leaf?w+_MainLightPosition.xyz*.9:ground?w+float3(0,.04,0):w));
                if(leaf) { ao.indirectAmbientOcclusion=lerp(1,ao.indirectAmbientOcclusion,.45); ao.directAmbientOcclusion=1; }
                float clouds=inside?1:lerp(1,.60,smoothstep(.46,.64,Fbm(w.xz*.042+_Time.y*float2(.016,.009)))*_SunUp);

                // Cool light from above and warm light off the sand.
                float3 sky=lerp(float3(.105,.150,.300),float3(.46,.545,.70),_SunUp);
                sky=lerp(sky,float3(.56,.45,.52),_Evening*.55);
                float3 bounce=lerp(float3(.060,.066,.125),float3(.40,.295,.205),_SunUp);
                sky*=lerp(float3(1,1,1),float3(.68,.78,.97),_FrontSky.x);
                bounce*=1-.39*_FrontSky.x;

                float3 albedo=lerp(p.paint,float3(2,.32,.16),_Hurt);
                if(ground && !earth) n=float3(0,1,0);
                if(ground)
                {
                    float2 uv=w.xz; float cut_=0;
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
                        float3 sward=Scatter(TEXTURE2D_ARGS(_GrassMap,sampler_TrackMap),uv*.42,patch)/float3(.293,.250,.113);
                        albedo=lerp(albedo,blade*lerp(1,sward,.85)*.82,turf*.86);
                        relief=lerp(relief,ScatterBump(TEXTURE2D_ARGS(_GrassBump,sampler_TrackMap),uv*.42,patch),turf);
                        // Slopes too steep for soil show the layers of stone.
                        float bare=smoothstep(.84,.68,normalize(p.normal+float3(0,1e-5,0)).y);
                        float strata=Noise(float2(w.y*1.7+Noise(uv*.3)*1.6,3.1));
                        albedo=lerp(albedo,lerp(float3(.40,.150,.062),float3(.66,.33,.155),smoothstep(.2,.8,strata))*.82*pow(max(0,Around(TEXTURE2D_ARGS(_BlockMap,sampler_TrackMap),w*.14,bareside(p.normal))/float3(.328,.226,.139)),1.2),bare);
                        relief*=1-bare; cut_=bare;
                    }
                    if(sunk>-1)
                    {
                        // Washed stones on the bed and along the edge. Anything the water reaches is dark.
                        float dry=sunk*(abs(uv.x+16)<7 && abs(uv.y+25)<6?2.1:1); float stony=smoothstep(-.17,-.02,(sunk<0?dry:sunk)+(Noise(uv*1.3+5)-.5)*.22+(fine-.5)*.05);
                        float3 stones=Scatter(TEXTURE2D_ARGS(_PebbleMap,sampler_TrackMap),uv*.47,patch)*float3(.92,.94,.90);
                        albedo=lerp(albedo,stones,stony); relief=lerp(relief,ScatterBump(TEXTURE2D_ARGS(_PebbleBump,sampler_TrackMap),uv*.47,patch)*1.5,stony);
                        albedo*=lerp(1,.50,smoothstep(-.12,-.01,(sunk<0?dry:sunk)+(mid-.5)*.06));
                        // Silt and weed gather where it is deep.
                        albedo=lerp(albedo,albedo*float3(.74,.80,.60),smoothstep(.25,.60,sunk)*.6);
                    }
                    // Wheels have cut ruts down Main Street.
                    float2 st=uv-float2(600,48);
                    if(st.x>-76 && st.x<84 && abs(st.y)<4.4)
                    {
                        float cut=0; for(int r=0;r<5;r++) { float line_=-3.1+r*1.52+.34*sin(st.x*(.071+r*.013)+r*2.3)+.16*sin(st.x*.31+r*4.1); cut=max(cut,smoothstep(.17,.03,abs(st.y-line_)+(fine-.5)*.07)*smoothstep(.34,.58,Noise(float2(st.x*.16+r*7.7,r*3.3)))); }
                        albedo*=1-.27*cut; 
                    }
                    n=normalize(n+float3(relief.x,0,relief.y)*1.1*saturate(1.35-reach/60));
                    if(cut_>0) n=normalize(n+AroundBump(TEXTURE2D_ARGS(_BlockBump,sampler_TrackMap),w*.14,bareside(p.normal))*1.2*cut_*saturate(1.4-reach/130));
                }
                else if(dirt)
                {
                    float patch=smoothstep(.36,.64,Noise(w.xz*.43+17));
                    albedo*=Scatter(TEXTURE2D_ARGS(_SoilMap,sampler_TrackMap),w.xz*.55,patch)*1.22/float3(.708,.356,.120)*(.72+.40*Noise(w.xz*13)+.22*Noise(w.xz*41))*lerp(.55,1.08,smoothstep(.01,.09,up));
                    float2 relief=ScatterBump(TEXTURE2D_ARGS(_SoilBump,sampler_TrackMap),w.xz*.55,patch); n=normalize(n+float3(relief.x,0,relief.y)*1.7*saturate(1.35-reach/60));
                }
                else if(cliff)
                {
                    float near=saturate(1.4-reach/130),patch=smoothstep(.36,.64,Noise(w.xz*.43+17)); float3 scan; float2 relief;
                    if(p.kind*255<238.5) { scan=SCAN(_BlockMap,p.lay)/float3(.328,.226,.139); relief=SCAN(_BlockBump,p.lay).rg*2-1; }
                    else { scan=SCAN(_FaceMap,p.lay)/float3(.553,.397,.286); relief=SCAN(_FaceBump,p.lay).rg*2-1; }
                    float lit=dot(scan,float3(.3,.59,.11)); scan=lerp(lit,scan,.5);
                    // Sandstone was laid down in beds, rust red and buff, with a pale one here and there.
                    float bend=w.y+(Noise(w.xz*.11)-.5)*1.6+(lit-1)*.25;
                    float bed=Noise(float2(bend*.40,3.7))*.62+Noise(float2(bend*1.7,9.1))*.38;
                    float3 stone=lerp(float3(.370,.118,.050),float3(.700,.335,.150),smoothstep(.32,.68,bed));
                    stone=lerp(stone,float3(.80,.53,.32),smoothstep(.68,.78,Noise(float2(bend*.50+40,1.3)))*.5);
                    albedo=stone*pow(max(scan,.02),1.15);
                    // Rain has left dark varnish in streaks down from the rim.
                    float run=Noise(float2(p.lay.x*17,p.lay.y*.8))*.65+Noise(float2(p.lay.x*53,p.lay.y*1.7))*.35;
                    albedo*=lerp(1,float3(.52,.44,.44),smoothstep(.50,.72,run)*.75*side_wall(n));
                    // Broken stone and dirt lie wherever it is not too steep for them.
                    float lies=smoothstep(.36,.58,normalize(p.normal+float3(0,1e-5,0)).y+(lit-1)*.16+(Noise(w.xz*1.9)-.5)*.16);
                    float3 rubble=Scatter(TEXTURE2D_ARGS(_ScreeMap,sampler_TrackMap),w.xz*.46,patch)/float3(.2006,.1759,.1378)*lerp(stone,float3(.50,.205,.090),.85);
                    float3 dirt_=Scatter(TEXTURE2D_ARGS(_SoilMap,sampler_TrackMap),w.xz*.36,patch)*1.22*(.84+.3*Noise(w.xz*.9))*lerp(1,float3(1.04,.68,.55),smoothstep(0,1,land.b)*.85);
                    float soft_=saturate(smoothstep(.50,.72,Noise(w.xz*.55+5)*.7+Noise(w.xz*3.1)*.3)*.8+smoothstep(.9,.05,up));
                    albedo=lerp(albedo,lerp(rubble,dirt_,soft_),lies);
                    float2 loose=lerp(ScatterBump(TEXTURE2D_ARGS(_ScreeBump,sampler_TrackMap),w.xz*.46,patch)*1.3,ScatterBump(TEXTURE2D_ARGS(_SoilBump,sampler_TrackMap),w.xz*.36,patch),soft_);
                    float3 a=cross(wy,n),b=cross(n,wx),t=a*lx.x+b*ly.x,c=a*lx.y+b*ly.y; float size=rsqrt(max(max(dot(t,t),dot(c,c)),1e-20));
                    n=normalize(n+((t*relief.x+c*relief.y)*size*1.35*(1-lies)+float3(loose.x,0,loose.y)*1.1*lies)*near);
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
                    float3 scan=red?Around(TEXTURE2D_ARGS(_FaceMap,sampler_TrackMap),at*.13,side)/float3(.553,.397,.286)*lerp(1,Around(TEXTURE2D_ARGS(_CliffMap,sampler_TrackMap),at*.5,side)/float3(.216,.089,.029),.35*near):Around(TEXTURE2D_ARGS(_StoneMap,sampler_TrackMap),at*.42,side)/float3(.236,.146,.081);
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
                    float3 bump=red?AroundBump(TEXTURE2D_ARGS(_FaceBump,sampler_TrackMap),at*.13,side)*1.2+AroundBump(TEXTURE2D_ARGS(_CliffBump,sampler_TrackMap),at*.5,side)*.4:AroundBump(TEXTURE2D_ARGS(_StoneBump,sampler_TrackMap),at*.42,side);
                    n=normalize(n+bump*1.15*near);
                }
                else if(made && !pane)
                {
                    float2 relief; albedo=lerp(Built(p.kind,p.lay,p.paint,w,up,n,relief),albedo,_Hurt);
                    // The scan's own directions, worked out from how it lies across the screen.
                    float3 a=cross(wy,n),b=cross(n,wx),t=a*lx.x+b*ly.x,c=a*lx.y+b*ly.y; float size=rsqrt(max(max(dot(t,t),dot(c,c)),1e-20));
                    n=normalize(n+(t*relief.x+c*relief.y)*size*1.25*saturate(1.3-reach/55));
                }
                else if(!leaf && !IsSoft(p.kind) && !glow && !pane)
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
                    float snow=smoothstep(.54,.95,n.y+drift)*smoothstep(.03,-.05,sunk);
                    float path=ranch?smoothstep(.32,1.25,min(abs(w.x),min(abs(w.z),abs(w.z+17)))):smoothstep(-.6,.5,land.r);
                    // It brushes off people, horses and cattle.
                    if(!IsSoft(p.kind)) albedo=lerp(albedo,float3(.77,.88,1),snow*(earth || w.y<.05?.52+.42*path:.65));
                }

                float facing=dot(n,sun.direction);
                float key=(leaf?saturate(facing*.62+.38):saturate(facing*.92+.08))*sun.shadowAttenuation*ao.directAmbientOcclusion*clouds;
                if(inside && IsStill(p.kind)) return half4(Still(w,toEye,sun,lerp(float3(.10,.10,.16),float3(.50,.47,.45),_Room>1.5?1:_SunUp),1),solid);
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

                if(IsStill(p.kind)) return half4(Air(Still(w,toEye,sun,sky,clouds),w,reach),solid);
                if(pane) return half4(Air(Pane(w,n,toEye,dot(p.paint,float3(.3,.59,.11))>.3?p.paint*sky*.36:Behind(w,normalize(p.normal),toEye,p.kind*255<240.5,sky+sun.color*.12),sky,sun,clouds),w,reach),solid);
                // Sunlight gathered by the ripples plays over the bed.
                if(sunk>0) { float2 at=w.xz+sun.direction.xz*sunk; float play=min(SAMPLE_TEXTURE2D(_WaterMap,sampler_TrackMap,at*.37+_Time.y*float2(.021,.013)).a,SAMPLE_TEXTURE2D(_WaterMap,sampler_TrackMap,at*.31-_Time.y*float2(.017,-.019)+.4).a); key*=lerp(1,.62+play*5.5,saturate(sunk*6)*saturate(1.5-reach/24)); }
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
                    if(abs(p.normal.y)<.2) color=lerp(color,Pane(w,n,toEye,float3(.105,.082,.058)*sky,sky,sun,clouds),_SunUp*.92);
                    else color=lerp(color,color*.62+sky*.15,_SunUp*.8);
                    // A lamp stands somewhere in the room, so no pane is lit evenly.
                    float pool=abs(p.normal.y)<.2?.38+.95*smoothstep(.25,.75,Noise(float2((w.x+w.z)*.9,w.y*1.1+3)))*lerp(.75,1,Noise(float2((w.x+w.z)*5,w.y*.7))):1;
                    color+=p.paint*float3(1,.90,.74)*(.05+(1.9*dark+.5*_Evening)*pool);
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
