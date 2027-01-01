Shader "DryCreek/Person"
{
    // Skin, hair and cloth from photographs, under the same sun, lamps and air as everything in Frontier.shader.
    Properties
    {
        _BaseMap ("Colour, grey where it is dyed", 2D) = "grey" {}
        [Normal] _BumpMap ("Bumps", 2D) = "bump" {}
        _MaskMap ("Vest, sleeves, trousers, boots", 2D) = "black" {}
        _Vest ("Vest", Color) = (.4,.25,.18,1)
        _Sleeve ("Sleeves", Color) = (.4,.45,.45,1)
        _Shirt ("Shirt front", Color) = (.4,.45,.45,1)
        _Trousers ("Trousers", Color) = (.25,.3,.4,1)
        _Boots ("Boots", Color) = (.4,.25,.15,1)
        _Gear ("Painted by its points instead", Float) = 0
        _Metal ("Steel and wood", Float) = 0
        _Fabric ("Mostly cloth", Float) = 0
        _Cutoff ("Hair edge", Float) = 0
        _Shine ("Shine", Float) = .1
        _Brim ("Nothing shows above the hat brim", Vector) = (0,0,0,0)
        _Wear ("Rust or polish", Color) = (1,1,1,1)
        _Mode ("Mode", Float) = 0
        _Hurt ("Hit flash", Float) = 0
        _SightGap ("Clear the rancher's sight", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MaskMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _Vest,_Sleeve,_Shirt,_Trousers,_Boots,_Brim,_Wear;
            float _Gear,_Metal,_Fabric,_Cutoff,_Shine,_Mode,_Hurt,_SightGap;
        CBUFFER_END
        #include "Country.hlsl"
        struct Attributes { float4 pos:POSITION; float3 normal:NORMAL; float4 tangent:TANGENT; float2 uv:TEXCOORD0; float4 color:COLOR; };
        float Stipple(float2 pixel) { return frac(52.9829189*frac(dot(floor(pixel),float2(.06711056,.00583715)))); }
        void Trim(float2 pixel,float2 uv,float3 w)
        {
            clip(-dot(float4(w,1),_Brim));
            if(_SightGap>.5) clip(smoothstep(.045,.145,length(pixel-.5*_ScaledScreenParams.xy)/_ScaledScreenParams.y)-Stipple(pixel)*.98-.01);
            if(_Cutoff>0) clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).a-_Cutoff);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _Posts[16];
            int _PostCount;
            struct Pixel { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float4 tangent:TEXCOORD2; float2 uv:TEXCOORD3; float4 paint:TEXCOORD4; };
            Pixel Vert(Attributes v)
            {
                Pixel o; o.world=TransformObjectToWorld(v.pos.xyz); o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal); o.tangent=float4(TransformObjectToWorldDir(v.tangent.xyz),v.tangent.w*GetOddNegativeScale()); o.uv=v.uv; o.paint=float4(SRGBToLinear(v.color.rgb),v.color.a); return o;
            }
            half4 Frag(Pixel p,FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target
            {
                Trim(p.pos.xy,p.uv,p.world);
                float3 n=SafeNormalize(p.normal)*IS_FRONT_VFACE(side,1,-1),albedo; float skin=0,steel=0,rough=1;
                if(_Gear>.5) albedo=lerp(p.paint.rgb,_Vest.rgb*p.paint.rgb*4.67,p.paint.a)*_Wear.rgb;
                else
                {
                    float3 t=SafeNormalize(p.tangent.xyz),b=cross(SafeNormalize(p.normal),t)*p.tangent.w;
                    float3 bump=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BaseMap,p.uv));
                    n=SafeNormalize(t*bump.x+b*bump.y+n*bump.z);
                    albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.uv).rgb; if(_Fabric>1.5) albedo*=_Wear.rgb;
                    float4 m=SAMPLE_TEXTURE2D(_MaskMap,sampler_BaseMap,p.uv); float front=min(m.r,m.g); m.rg-=front;
                    if(_Metal>.5) { steel=m.b; rough=max(.18,m.g+front); albedo*=lerp(float3(1,1,1),_Wear.rgb,.3+.7*steel); m=0; front=0; }
                    float dyed=saturate(m.r+m.g+m.b+m.a+front); skin=(1-dyed)*(1-step(.5,_Metal+_Fabric));
                    float3 dye=_Vest.rgb*m.r+_Sleeve.rgb*m.g+_Shirt.rgb*front+_Trousers.rgb*m.b+_Boots.rgb*m.a;
                    albedo=albedo*(1-dyed)+dye*albedo.g*4.67;
                }
                float3 w=p.world,toEye=normalize(_WorldSpaceCameraPos-w);
                if(_Mode>4.5)
                {
                    float lit=saturate(dot(n,normalize(float3(-.45,.75,-.6)))*.6+.4),glint=pow(saturate(dot(n,normalize(float3(-.35,.6,-.9)))),20)*(_Shine+steel*.5);
                    if(_Metal>.5) albedo=pow(max(albedo,0),.82)*1.25;
                    return half4(albedo*(float3(.36,.36,.46)+float3(1.18,1.06,.88)*lit)+glint,1);
                }
                albedo=lerp(albedo,float3(2,.32,.16),_Hurt);
                float reach=distance(w,_WorldSpaceCameraPos),up=w.y-Land(w.xz).a; bool inside=_Room>.5;
                AmbientOcclusionFactor ao=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(p.pos));
                Light sun=GetMainLight(TransformWorldToShadowCoord(w));
                float clouds=inside?1:lerp(1,.60,smoothstep(.46,.64,Fbm(w.xz*.042+_Time.y*float2(.016,.009)))*_SunUp);
                float3 sky=lerp(float3(.105,.150,.300),float3(.46,.545,.70),_SunUp); sky=lerp(sky,float3(.56,.45,.52),_Evening*.55);
                float3 bounce=lerp(float3(.060,.066,.125),float3(.40,.295,.205),_SunUp);
                sky*=lerp(float3(1,1,1),float3(.68,.78,.97),_FrontSky.x); bounce*=1-.39*_FrontSky.x;
                float facing=dot(n,sun.direction),shade=sun.shadowAttenuation*ao.directAmbientOcclusion*clouds;
                // Light goes a little way into skin and comes out red.
                float3 key=lerp(saturate(facing*.92+.08).xxx,saturate(float3(facing*.80+.20,facing*.90+.10,facing*.93+.07)),skin)*shade;
                float3 half_=normalize(sun.direction+toEye); float gloss=pow(saturate(dot(n,half_)),skin>.5?22:16)*_Shine;
                // Steel takes its light from the sky and the ground around it.
                float3 round_=reflect(-toEye,n); if(steel>.01) gloss=lerp(gloss,pow(saturate(dot(n,half_)),lerp(150,18,rough))*lerp(1.5,.4,rough),steel);
                if(inside)
                {
                    float fire=saturate(1-distance(w,float3(2.96,1,2.48))/5.4),candle=saturate(1-distance(w,float3(2.95,1.55,-.1))/2.85),windowLight=saturate(1-distance(w,float3(-2.42,2,3.4))/5);
                    float3 warm=float3(1.1,.5,.174)*(.94+.055*sin(_Time.y*11)+.044*cos(_Time.y*17))*(fire*fire*2.1+candle*candle*1.3);
                    if(_Room>1.5) warm=float3(.58,.39,.23); else warm+=float3(.22,.34,.46)*_SunUp*windowLight;
                    float day=_Room>1.5?1:_SunUp;
                    float3 indirect=lerp(float3(.108,.108,.235),float3(.61,.50,.48),day)*(.86+.2*n.y),direct=lerp(float3(.094,.102,.216),float3(.78,.62,.44),day);
                    warm*=1.85-.85*day;
                    return half4(albedo*((indirect+warm)*ao.indirectAmbientOcclusion+direct*key)+direct*key*gloss,1);
                }
                float3 ambient=lerp(bounce,sky,n.y*.5+.5)*ao.indirectAmbientOcclusion*lerp(.72,1,smoothstep(0,.7,up));
                float3 color=albedo*(ambient+sun.color*key)*(1-steel*.55)+sun.color*key*gloss;
                color+=steel*albedo*lerp(bounce,sky*1.25,smoothstep(-.25,.35,round_.y))*ao.indirectAmbientOcclusion*1.5;
                color+=albedo*sky*pow(1-saturate(dot(n,toEye)),3)*saturate(n.y*.6+.5)*.75;
                color*=1-_FrontWind.w*.18;
                float lantern=saturate(1-distance(w,_Lamp.xyz)/3.7);
                [loop] for(int i=0;i<_PostCount;i++) lantern=max(lantern,saturate(1-distance(w,_Posts[i].xyz)/4.8));
                float porch=_Range>.5?saturate(1-distance(w,float3(-4.6,1,2))/4.8):0;
                color+=(1-_SunUp)*albedo*float3(2.3,1.30,.50)*(lantern*lantern+porch*porch)*ao.indirectAmbientOcclusion;
                return half4(Air(color,w,reach),1);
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
            struct Point { float4 pos:SV_POSITION; float3 world:TEXCOORD0; };
            Point Cast(Attributes v) { Point o; o.world=TransformObjectToWorld(v.pos.xyz); o.pos=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world,TransformObjectToWorldNormal(v.normal),_LightDirection))); return o; }
            // Hair under a hat is not there, so it casts nothing on the crown.
            half4 Nothing(Point p):SV_Target { clip(-dot(float4(p.world,1),_Brim)); return 0; }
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
            struct Point { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD2; };
            Point Deep(Attributes v) { Point o; o.world=TransformObjectToWorld(v.pos.xyz); o.pos=TransformObjectToHClip(v.pos.xyz); o.uv=v.uv; return o; }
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
            struct Point { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1; float3 world:TEXCOORD2; };
            Point Deep(Attributes v) { Point o; o.world=TransformObjectToWorld(v.pos.xyz); o.pos=TransformObjectToHClip(v.pos.xyz); o.uv=v.uv; o.normal=TransformObjectToWorldNormal(v.normal); return o; }
            half4 Normals(Point p,FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target
            {
                Trim(p.pos.xy,p.uv,p.world); float3 n=SafeNormalize(p.normal)*IS_FRONT_VFACE(side,1,-1);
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
