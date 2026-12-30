Shader "DryCreek/Frontier"
{
    Properties
    {
        _BaseMap ("Base", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
        _Cutoff ("Cutoff", Float) = 0.5
        _Cull ("Cull", Float) = 0
        _Mode ("Mode", Float) = 0
        _Hurt ("Hit flash", Float) = 0
        _Tree ("Clearable tree", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float3 paint:TEXCOORD2; };
            float _Mode, _SunUp, _Evening, _Room, _Hurt, _Range, _Tree, _Frost;
            float4 _Lamp;
            float4 _Posts[16];
            int _PostCount;
            Pixel Vert(Attributes v)
            {
                Pixel o;
                o.world = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.paint = SRGBToLinear(v.color.rgb);
                return o;
            }
            float glitter(float2 uv)
            {
                float3 p = frac(uv.xyx * float3(.1431,.1243,.1921));
                p += dot(p, p.yzx+15.17);
                return frac((p.x+p.y)*p.z);
            }
            half4 Frag(Pixel p, FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target
            {
                if (_Mode > 2.5)
                {
                    // Preserve the façade and roof detail so the entrance is clear while rotating.
                    float3 tint=_Mode<3.5?float3(.04,.81,.44):float3(1,.05,.02);
                    float shade=.57+.31*abs(p.normal.y)+.12*p.normal.x;
                    return half4(lerp(p.paint,tint,_Mode<3.5?.42:.66)*shade,1);
                }
                if (_Mode > 1.5) return half4(p.paint*1.35,1);
                float3 n = normalize(p.normal) * IS_FRONT_VFACE(side,1,-1);
                float3 w = p.world;
                // Cut a dithered sightline through scenery between camera and rancher.
                float3 sight = normalize(_WorldSpaceCameraPos-_Lamp.xyz);
                float3 rel = w-_Lamp.xyz;
                float along = dot(rel,sight);
                float radius = length(rel-sight*along);
                if (_Tree>.5)
                {
                    // Cut away an obstructing crown while leaving its stump visible for targeting.
                    float3 crown=TransformObjectToWorld(float3(0,2.12,0))-_Lamp.xyz;
                    float depth=dot(crown,sight);
                    if(depth>.33 && length(crown-depth*sight)<2.04) clip(.74-w.y);
                }
                else if(along>1.15 && w.y>.3 && radius<1.25)
                    clip(glitter(floor(p.pos.xy)) - 1.05*(1-smoothstep(.72,1.25,radius)));
                Light sun = GetMainLight(TransformWorldToShadowCoord(w));
                float key = saturate(dot(n,sun.direction)*.88+.12) * sun.shadowAttenuation;
                float3 sky = lerp(float3(.14,.18,.33),float3(.46,.48,.54),_SunUp);
                float3 ambient = sky * (.82+.22*n.y) + float3(.14,.069,.025)*_SunUp*(1-n.y);
                float3 albedo = p.paint;
                albedo=lerp(albedo,float3(2,.32,.16),_Hurt);
                float emission=0;
                if(_Mode > .5)
                {
                    float2 uv = w.xz;
                    float wave = sin(uv.x*3+uv.y*7+_Time.y*1.7)+sin(uv.y*14-uv.x*1.25+_Time.y);
                    float edge = uv.y<0 ? length((uv-float2(-16,-25))/float2(4.65,3.48)) : abs(uv.y-10.5)*.63;
                    albedo = lerp(float3(.013,.18,.26),float3(.052,.55,.47),saturate(edge*edge+wave*.076));
                    float sparkle = glitter(floor(uv*float2(2,18)-float2(_Time.y,0)));
                    emission = (smoothstep(1.42,1.98,wave)*.44 + step(.97,sparkle)*.36)*_SunUp;
                }
                else if(w.y < .04 && n.y>.9)
                {
                    float2 uv=w.xz;
                    if (_Range>.5 && abs(w.y)<.001 && w.z<8.5)
                    {
                        float patchiness=sin(uv.x*.52+sin(uv.y*.77))+cos(uv.y*.68+sin(uv.x*.41))+.64*sin(uv.x*2.0+uv.y*1.36);
                        float lush=max(smoothstep(6,17,-uv.x),smoothstep(9,28,-uv.y));
                        lush*=smoothstep(.75,2,abs(uv.y))*smoothstep(.42,1,abs(uv.x))*smoothstep(.41,1,abs(uv.y+17));
                        float grass=smoothstep(-1.45,1.62,patchiness)*.78+.22;
                        albedo=lerp(albedo,float3(.34,.42,.094),lush*grass);
                    }
                    albedo *= .944+.072*glitter(floor(uv*48))+.042*sin(uv.x*1.6+sin(uv.y*2.4));
                }
                if(_Frost>.5 && _Mode<.5)
                {
                    float drift=sin(w.x*.91+w.z*.63)*.09+cos(w.z*1.79)*.06;
                    float snow=smoothstep(.54,.95,n.y+drift);
                    float path=smoothstep(.32,1.25,min(abs(w.x),min(abs(w.z),abs(w.z+17))));
                    albedo=lerp(albedo,float3(.77,.88,1),snow*(w.y<.05?.52+.42*path:.65));
                }
                float3 color = albedo * (ambient+sun.color*key);
                if (_Room > .5)
                {
                    float fire = saturate(1-distance(w,float3(2.96,1,2.48))/5.4);
                    float candle = saturate(1-distance(w,float3(2.95,1.55,-.1))/2.85);
                    float windowLight = saturate(1-distance(w,float3(-2.42,2,3.4))/5);
                    float flicker = .94+.055*sin(_Time.y*11)+.044*cos(_Time.y*17);
                    float3 glow = float3(1.1,.5,.174)*flicker*(fire*fire*2.1+candle*candle*1.3);
                    if (_Room>1.5) glow = float3(.58,.39,.23);
                    else glow += float3(.22,.34,.46)*_SunUp*windowLight;
                    float day = _Room>1.5 ? 1 : _SunUp;
                    float3 indirect = lerp(float3(.108,.108,.235),float3(.61,.50,.48),day);
                    float3 direct = lerp(float3(.094,.102,.216),float3(.70,.56,.41),day);
                    glow *= 1.85-.85*day;
                    if (w.z>3.5 && albedo.b>.55 && albedo.r<.35)
                        return half4(lerp(float3(.034,.073,.207),float3(.48,.84,.92),day),1);
                    float edge = min(5.02-abs(w.x),3.74-abs(w.z));
                    float contact = lerp(.68,1,smoothstep(0,.55,max(edge,w.y)));
                    return half4(albedo*(indirect+glow+direct*key)*contact,1);
                }
                float lantern = saturate(1-distance(w,_Lamp.xyz)/3.7);
                [loop] for(int i=0;i<_PostCount;i++)
                    lantern=max(lantern,saturate(1-distance(w,_Posts[i].xyz)/4.8));
                float porch = saturate(1-distance(w,float3(-4.6,1,2))/4.8);
                color += (1-_SunUp)*albedo*float3(2.3,1.36,.57)*(lantern*lantern+porch*porch);
                if(albedo.r>.97 && albedo.g>.61 && albedo.b<.28) color += albedo*.6;
                color += float3(.78,1,1)*emission;
                float haze = smoothstep(30,68,distance(w,_WorldSpaceCameraPos))*.84;
                float3 air=lerp(float3(.057,.066,.18),float3(.88,.66,.45),_SunUp);
                air=lerp(air,float3(.95,.39,.16),_Evening*.63);
                air=lerp(air,float3(.62,.79,.94),_Frost*_SunUp);
                return half4(lerp(color,air,haze),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
