Shader "DryCreek/Wild"
{
    // Scanned rocks, bark, cactus and leaves, under the same sun, wind and air as everything in Frontier.shader.
    Properties
    {
        _BaseMap ("Colour, and the shape of the leaves", 2D) = "grey" {}
        [Normal] _BumpMap ("Bumps", 2D) = "bump" {}
        _Leaf ("Leaves", Float) = 0
        _Tree ("Bends, and clears the rancher's sight", Float) = 0
        _Rock ("Leans toward the colour of its country", Float) = 0
        _Ever ("Evergreen", Float) = 0
        _Photo ("Taken for the field guide", Float) = 0
        _Low ("Grass, flowers and crops: how far off they are drawn", Float) = 0
        _Lean ("Takes the colour of its ground", Float) = 0
        _Bloom ("Petals can be another colour", Float) = 0
        _Gain ("Evens out how brightly each was photographed", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile_instancing
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); float4 _BaseMap_TexelSize;
        CBUFFER_START(UnityPerMaterial)
            float _Leaf,_Tree,_Rock,_Ever,_Gain,_Photo,_Low,_Lean,_Bloom;
        CBUFFER_END
        UNITY_INSTANCING_BUFFER_START(Each)
            UNITY_DEFINE_INSTANCED_PROP(float4,_Tone)
        UNITY_INSTANCING_BUFFER_END(Each)
        #include "Country.hlsl"
        // Colour holds how open to the sky it is, how high on the plant, how near the tip of a spray, and a number of its own.
        struct Attributes { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

        // How pale the bark is, and how deep an axe has gone into it.
        float2 Pale(float a) { return a>=2?float2(.35,a-2):a>1?float2(1,a-1):a<0?float2(0,-a):float2(a,0); }

        // Every pass must bend a tree the same way or its shadow would come loose.
        float3 Bend(float3 w,float4 part)
        {
            if(_Tree<.5 || _Photo>.5) return w;
            float3 foot=float3(UNITY_MATRIX_M._m03,UNITY_MATRIX_M._m13,UNITY_MATRIX_M._m23); float tall=length(float3(UNITY_MATRIX_M._m01,UNITY_MATRIX_M._m11,UNITY_MATRIX_M._m21));
            if(_Low>.5)
            {
                // Gusts lay it over, boots part it, and it sinks into the ground before it is too far to draw.
                float high=max(0,w.y-foot.y),blow=Gust(foot.xz),t=_Time.y*2.4+dot(foot.xz,float2(.7,.5)),stiff=1/(1+high*2.2);
                float2 lean=float2(.973,.23)*(.04+.44*blow+.32*_FrontWind.y)+float2(sin(t+part.a*5),cos(t*.8+part.a*3))*(.04+.10*blow),away=foot.xz-_Lamp.xz; float gap=length(away);
                float tread=(1-smoothstep(.18,.72,gap))*step(abs(foot.y-_Lamp.y),2.2); lean=lerp(lean,away/max(gap,.05)*1.15,tread);
                w.xz+=lean*high*part.g*stiff; w.y-=.34*high*part.g*stiff*dot(lean,lean); return lerp(w,foot,smoothstep(_Low*.80,_Low*.98,distance(foot,_WorldSpaceCameraPos)));
            }
            // Most leaves are down in winter. Sagebrush and evergreens keep theirs.
            float kind=Pale(UNITY_ACCESS_INSTANCED_PROP(Each,_Tone).a).x; if(_Leaf>.5 && _Ever<.5 && _Frost>.5 && (kind<.3 || kind>.9) && part.a>.11) return foot;
            float blow=Gust(foot.xz),gust=.42+.95*blow,t=_Time.y*1.55+dot(foot.xz,float2(.42,.31));
            float2 lean=float2(sin(t)+.42*sin(t*2.3+foot.z*1.9),.6*cos(t*.83+foot.x*1.3))*.5+float2(.76,.18)*(_FrontWind.y+.9*blow);
            float strong=gust*(.5+.34*_FrontWind.y);
            w.xz+=lean*strong*part.g*part.g*tall*.012;
            float f=_Time.y*2.6+part.a*21+dot(w.xz,float2(1.1,.8));
            w+=float3(sin(f)+.5*sin(f*2.7),.5*cos(f*1.3),cos(f*.9))*strong*part.b*min(tall,5)*.0065;
            return w;
        }
        float Stipple(float2 pixel) { return frac(52.9829189*frac(dot(floor(pixel),float2(.06711056,.00583715)))); }
        // The same clearing as in Frontier.shader: a tree turns see-through over the rancher, and a rock opens up.
        float Showing(float3 w)
        {
            if(_Photo>.5) return 1;
            float up=w.y-Land(w.xz).a; float3 sight=normalize(_WorldSpaceCameraPos-_Lamp.xyz),rel=w-_Lamp.xyz; float along=dot(rel,sight),radius=length(rel-sight*along);
            // From overhead the whole crown is in the way, so the gap is wider.
            float wide=lerp(1,2.7,smoothstep(.42,.75,sight.y));
            if(_Tree>.5) return smoothstep(.4,1.6,distance(w,_WorldSpaceCameraPos))*lerp(1,lerp(_Leaf>.5?.16:.42,1,smoothstep(.55*wide,1.7*wide,radius)),smoothstep(.35,1.1,along)*smoothstep(.3,.8,up));
            if(along<1.15 || up<.3) return 1;
            return smoothstep(.72,1.25,radius);
        }
        // Far leaves are drawn fuller, as the small gaps between them are lost.
        float Shape(float2 uv)
        {
            float a=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).a; float2 px=uv*_BaseMap_TexelSize.zw; float mip=max(0,.5*log2(max(dot(ddx(px),ddx(px)),dot(ddy(px),ddy(px)))));
            return a*(1+mip*.22);
        }
        void Trim(float2 pixel,float2 uv,float3 w)
        {
            if(_Leaf>.5) clip(Shape(uv)-.45);
            clip(Showing(w)-Stipple(pixel)*.98-.01);
        }
        float3 Tint(float3 c,float bright,float4 tone)
        {
            if(_Lean>0) return lerp(c,tone.rgb*.92*clamp(bright/.147,.25,2.4),_Lean);
            if(_Bloom>0 && tone.a>.5) { float top=max(c.r,max(c.g,c.b)); return lerp(c,tone.rgb*clamp(bright/.22,.45,1.8),smoothstep(.10,.32,(c.r-c.g)/max(top,.02))*smoothstep(.10,.26,top)); }
            return c*tone.rgb;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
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
            struct Pixel { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float4 part:TEXCOORD2; float2 uv:TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Pixel Vert(Attributes v)
            {
                Pixel o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v,o); o.world=Bend(TransformObjectToWorld(v.pos.xyz),v.color); o.pos=TransformWorldToHClip(o.world); o.normal=TransformObjectToWorldNormal(v.normal); o.part=v.color; o.uv=v.uv; return o;
            }
            half4 Frag(Pixel p,FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(p); float4 tone=UNITY_ACCESS_INSTANCED_PROP(Each,_Tone); float2 bark=Pale(tone.a); tone.a=bark.x; bool leaf=_Leaf>.5,rock=_Rock>.5;
                float solid=Showing(p.world); if(solid<=0) discard; if(solid<.999) solid=saturate(solid+(Stipple(p.pos.xy)-.5)*.3);
                if(leaf) { float a=Shape(p.uv); solid*=saturate((a-.45)/max(fwidth(a),.02)+.5); } clip(solid-.02);
                float3 w=p.world,n=SafeNormalize(p.normal),albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.uv).rgb*_Gain,toEye=normalize(_WorldSpaceCameraPos-w); float reach=distance(w,_WorldSpaceCameraPos); float4 land=Land(w.xz); float up=w.y-land.a;
                if(!leaf)
                {
                    // The bumps are laid along the picture, found from how it runs across the screen.
                    float3 dx=ddx(w),dy=ddy(w),t,b; float2 ux=ddx(p.uv),uy=ddy(p.uv); float3 across=cross(dy,n),along=cross(n,dx); t=across*ux.x+along*uy.x; b=across*ux.y+along*uy.y; float s=rsqrt(max(1e-20,max(max(dot(t,t),dot(b,b)),1e-20)));
                    float3 bump=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,p.uv)); s*=dot(cross(dx,dy),n)<0?-1:1; n=SafeNormalize(t*s*bump.x+b*s*bump.y+n*bump.z);
                }
                float bright=dot(albedo,float3(.3,.59,.11));
                if(_Photo>.5)
                {
                    albedo=_Low>.5?Tint(albedo,bright,tone):rock?lerp(albedo,tone.rgb*1.25*clamp(bright/.20,.25,2.6),.62):leaf?lerp(albedo*tone.rgb*1.4,bright*float3(1.4,1.4,1.07),tone.a*step(tone.a,.9)):tone.a>.9?bright*float3(2.7,2.6,2.3):albedo*lerp(1,tone.rgb,_Tree>.5?.5:1);
                    return half4(albedo*lerp(.45,1,p.part.r)*(float3(.44,.44,.54)+float3(1.35,1.22,1.0)*saturate(dot(n,normalize(float3(-.45,.75,-.6)))*.6+.4)),solid);
                }
                if(_Low>.5)
                {
                    albedo=Tint(albedo,bright,tone);
                    if(_Lean>0) { float part_=Noise(w.xz*.31); albedo=lerp(albedo,lerp(float3(.44,.27,.07),float3(.56,.42,.15),part_)*bright/.147,_Fall*(.45+.4*part_)); albedo=lerp(albedo,float3(.56,.50,.38)*bright/.147,_Frost*.8); }
                }
                else if(rock) albedo=lerp(albedo,tone.rgb*1.25*clamp(bright/.20,.25,2.6),.62);
                else if(leaf)
                {
                    albedo*=tone.rgb*(.86+.28*p.part.a)*(_Ever>.5?float3(1.0,1.18,.92):1.18); albedo=lerp(albedo,dot(albedo,float3(.3,.59,.11))*float3(1.12,1.12,.86)*1.25,tone.a*(1-_Ever)*step(tone.a,.9));
                    float turning=saturate(_Fall*(.62+.55*Noise(w.xz*.31)))*(1-_Ever)*(1-tone.a);
                    albedo=lerp(albedo,lerp(float3(1.9,.62,.06),float3(2.2,1.25,.12),Noise(w.xz*.31+5))*bright*1.6,turning);
                    if(_Frost>.5 && _Ever<.5 && (tone.a<.3 || tone.a>.9)) albedo=bright*float3(1.9,1.15,.55);
                }
                else albedo=lerp(albedo*lerp(1,tone.rgb,_Tree>.5?.5:1),bright*(tone.a>.9?float3(2.7,2.6,2.3):float3(1.35,1.25,1.12)),tone.a*_Tree);
                if(_Tree>.5 && !leaf) albedo*=float3(1.12,1,.84);
                if(bark.y>0 && !leaf)
                {
                    // Chips are gone all round, deepest in the middle, down to the red heartwood.
                    float high=.18+.034*UNITY_MATRIX_M._m11+.03*sin(atan2(n.z,n.x)*2),deep=(.045+.15*bark.y)-abs(w.y-UNITY_MATRIX_M._m13-high)+.028*(Noise(w.xz*23+w.y*31)-.5);
                    float3 fresh=lerp(float3(.95,.60,.27),float3(.62,.25,.10),smoothstep(.02,.16,deep)*bark.y)*(.72+.4*Noise(float2(w.y*70,dot(w.xz,float2(9,7)))));
                    albedo=lerp(albedo,fresh*lerp(.45,1,smoothstep(.0,.03,deep)),smoothstep(-.004,.004,deep));
                }
                float open=p.part.r;
                if(rock)
                {
                    // Dust and grass settle on whatever is level, and the soil stains its foot.
                    float grit=Noise(w.xz*8),level=smoothstep(.70,.95,n.y); float3 settled=lerp(float3(.62,.36,.16),float3(.36,.37,.12),saturate(land.g*1.3-land.b)*smoothstep(.35,.62,Noise(w.xz*.9)));
                    albedo=lerp(albedo,settled*(.7+.4*grit),level*.38*smoothstep(2.6,.4,up)); albedo=lerp(albedo*float3(.80,.68,.58),albedo,smoothstep(-.05,.30,up));
                }
                if(!leaf) albedo*=lerp(1,.52,smoothstep(-.10,-.02,Sunk(w)+(Noise(w.xz*5)-.5)*.05));
                if(_Frost>.5) { float drift=sin(w.x*.91+w.z*.63)*.09+cos(w.z*1.79)*.06; albedo=lerp(albedo,float3(.77,.88,1),smoothstep(.54,.95,n.y+drift)*smoothstep(.03,-.05,Sunk(w))*(leaf?.62*open:.72)); }

                AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(p.pos)); if(leaf) { ao.indirectAmbientOcclusion=lerp(1,ao.indirectAmbientOcclusion,.45); ao.directAmbientOcclusion=1; }
                Light sun=GetMainLight(TransformWorldToShadowCoord(leaf?w+_MainLightPosition.xyz*(_Low>.5?.22:.7):w)); float clouds=lerp(1,.60,smoothstep(.46,.64,Fbm(w.xz*.042+_Time.y*float2(.016,.009)))*_SunUp);
                float3 sky=lerp(float3(.105,.150,.300),float3(.46,.545,.70),_SunUp); sky=lerp(sky,float3(.56,.45,.52),_Evening*.55); float3 bounce=lerp(float3(.060,.066,.125),float3(.40,.295,.205),_SunUp);
                sky*=lerp(float3(1,1,1),float3(.68,.78,.97),_FrontSky.x); bounce*=1-.39*_FrontSky.x;
                float facing=dot(n,sun.direction),key=(leaf?saturate(facing*.62+.38)*lerp(.35,1,open):saturate(facing*.92+.08))*sun.shadowAttenuation*ao.directAmbientOcclusion*clouds;
                float3 ambient=lerp(bounce,sky,n.y*.5+.5)*ao.indirectAmbientOcclusion*lerp(.72,1,smoothstep(0,.7,up))*lerp(.42,1,open);
                float3 color=albedo*(ambient+sun.color*key);
                if(_FrontWind.w>0 && !leaf) color*=1-_FrontWind.w*saturate(n.y*.6+.4)*.34;
                if(leaf) color+=albedo*sun.color*pow(saturate(dot(-toEye,sun.direction)*.5+.5),3)*.8*open*lerp(.25,1,sun.shadowAttenuation)*clouds;
                else { color+=sun.color*key*pow(saturate(dot(n,normalize(sun.direction+toEye))),22)*(.05+.22*_FrontWind.w); color+=albedo*sky*pow(1-saturate(dot(n,toEye)),3)*saturate(n.y*.6+.5)*.6; }
                float lantern=saturate(1-distance(w,_Lamp.xyz)/3.7);
                [loop] for(int i=0;i<_PostCount;i++) lantern=max(lantern,saturate(1-distance(w,_Posts[i].xyz)/4.8));
                float porch=_Range>.5?saturate(1-distance(w,float3(-4.6,1,2))/4.8):0;
                color+=(1-_SunUp)*albedo*float3(2.3,1.30,.50)*(lantern*lantern+porch*porch)*ao.indirectAmbientOcclusion;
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
            struct Point { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Point Cast(Attributes v) { Point o; UNITY_SETUP_INSTANCE_ID(v); float3 w=Bend(TransformObjectToWorld(v.pos.xyz),v.color); o.pos=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w,TransformObjectToWorldNormal(v.normal),_LightDirection))); o.uv=v.uv; return o; }
            half4 Nothing(Point p):SV_Target { if(_Leaf>.5) clip(Shape(p.uv)-.45); return 0; }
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
            struct Point { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; };
            Point Deep(Attributes v) { Point o; UNITY_SETUP_INSTANCE_ID(v); o.world=Bend(TransformObjectToWorld(v.pos.xyz),v.color); o.pos=TransformWorldToHClip(o.world); o.uv=v.uv; return o; }
            half Depth(Point p):SV_Target { Trim(p.pos.xy,p.uv,p.world); return p.pos.z; }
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
            struct Point { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float3 normal:TEXCOORD2; };
            Point Deep(Attributes v) { Point o; UNITY_SETUP_INSTANCE_ID(v); o.world=Bend(TransformObjectToWorld(v.pos.xyz),v.color); o.pos=TransformWorldToHClip(o.world); o.uv=v.uv; o.normal=TransformObjectToWorldNormal(v.normal); return o; }
            half4 Normals(Point p):SV_Target
            {
                Trim(p.pos.xy,p.uv,p.world); float3 n=SafeNormalize(p.normal);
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
