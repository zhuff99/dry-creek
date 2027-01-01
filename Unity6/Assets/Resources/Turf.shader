// Prairie grass and wildflowers round the rancher. One mesh of numbered clumps, wrapped round the observer in steps of its
// own width, so every clump stays where it grew while the ground scrolls by. Country.cs's map says where grass grows.
Shader "DryCreek/Turf"
{
    Properties { _BaseMap ("Sixteen photographs of tufts and flowers", 2D) = "grey" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Cull Off
        Pass
        {
            AlphaToMask On
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Country.hlsl"
            float4 _Feet;       // Where the rancher stands, how wide a path they part, and how much is in bloom.
            float4 _TownBox;    // West, east, south, north.
            float4 _Posts[16]; int _PostCount;
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); float4 _BaseMap_TexelSize;
            struct In { float3 seed:POSITION; float4 blade:TEXCOORD0; float3 uv:TEXCOORD1; };
            struct Out { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 paint:TEXCOORD1; float2 tip:TEXCOORD2; float3 shade:TEXCOORD3; float3 uv:TEXCOORD4; };

            Out Vert(In v)
            {
                Out o; const float wide=46; o.uv=v.uv;
                float2 middle=TransformObjectToWorld(float3(0,0,0)).xz,grown=v.seed.xz*wide;
                float2 at=middle+(frac((grown-middle)/wide+.5)-.5)*wide;
                float a=v.blade.z,own=v.blade.w,id=v.seed.y; bool bloom=v.blade.y>1.5;
                float4 land=Land(at);
                // Thick in the meadows, thin and straw colored on dry ground, nothing on tracks, in water or indoors.
                float patch=Noise(at*.21+3)*.62+Noise(at*.83+19)*.38,lush=land.g*(1-.85*saturate(land.b*1.3));
                float cover=saturate((lush*1.05+patch*.95-.72)*2.3);
                float straw=smoothstep(.60,.76,Noise(at*.47+41))*(1-lush)*.62*(1-.6*land.b);
                float keep=max(cover,straw)*smoothstep(.05,.85,land.r)*smoothstep(-.16,-.04,land.a)*smoothstep(.0,-.10,Sunk(float3(at.x,land.a,at.y)));
                bool town=at.x>_TownBox.x && at.x<_TownBox.y && at.y>_TownBox.z && at.y<_TownBox.w;
                if(abs(at.x)<RANCH_EDGE+1.2 && at.y>-RANCH_SOUTH-1.2 && at.y<8.8 || town || _Room>.5) keep=0;
                float grow=saturate((keep-id*.82)*4);
                float2 off=at-middle; grow*=1-smoothstep(wide*.38,wide*.49,max(abs(off.x),abs(off.y)));
                float dry=saturate(straw*2.4-cover*2);
                float tall=grow*(.15+.30*own+.16*patch)*lerp(1,.80,dry)*lerp(1,.72,_Frost);
                float2 way=float2(cos(a),sin(a)); float2 root=at;
                float3 w=float3(root.x,Land(root).a-.02,root.y);
                float up=bloom?v.blade.y-2:v.blade.y;
                // Wind, then boots.
                float blow=Gust(root),t=_Time.y*2.6+dot(root,float2(.7,.5))+own*5;
                float2 lean=float2(.973,.23)*(.04+.62*blow+.45*_FrontWind.y)+float2(sin(t),cos(t*.8))*(.05+.11*blow);
                float2 away=root-_Feet.xy; float gap=length(away),tread=1-smoothstep(_Feet.z*.35,_Feet.z,gap);
                lean=lerp(lean,away/max(gap,.05)*.70,tread); tall*=1-.42*tread;
                float bend=up*up;
                w.xz+=lean*tall*bend; w.y+=tall*(up-.30*bend*saturate(dot(lean,lean)));
                float eye=distance(w,_WorldSpaceCameraPos); float near=smoothstep(.7,1.9,eye);
                float3 across=normalize(cross(float3(0,1,0),_WorldSpaceCameraPos-w)+1e-5);
                float3 green=lerp(float3(.145,.205,.045),float3(.290,.325,.095),saturate(own*.7+patch*.45));
                green=lerp(green,float3(.44,.335,.130),dry); green=lerp(green,lerp(float3(.40,.26,.08),float3(.50,.38,.14),own),_Fall*.7); green=lerp(green,float3(.60,.58,.50),_Frost*.8);
                float3 paint=green*lerp(.48,1.12,up)*(1+.22*(blow-.3)*up);
                if(bloom)
                {
                    // Each patch of country has its own flower.
                    float kind=Noise(at*.085+70)*1.35-.18+own*.10,open=step(frac(id*37),.74*_Feet.w)*step(.30,cover)*smoothstep(.42,.60,Noise(at*.16+130));
                    float3 petal=kind<.22?float3(.12,.16,.74):kind<.40?float3(.94,.62,.04):kind<.56?float3(.90,.86,.78):kind<.72?float3(.92,.22,.03):float3(.72,.16,.46);
                    float size=open*saturate(grow*3)*near; tall=size*(.20+.16*own); paint=petal; if(size<.05) near=0; w.xz=root;
                    lean*=.5; w.xz+=lean*tall*up*up;
                    w.y=Land(root).a-.02+tall*up; w.xz+=way*v.blade.x*tall;
                }
                else w.xz+=(way*v.blade.x+float2(-way.y,way.x)*(.07+.30*up))*tall*near;   // Each photograph leans out from the middle, or from above they would make a star.
                o.world=w; o.paint=paint; o.tip=float2(up,bloom);
                float lantern=saturate(1-distance(w,_Lamp.xyz)/3.7); for(int i=0;i<_PostCount;i++) lantern=max(lantern,saturate(1-distance(w,_Posts[i].xyz)/4.8));
                o.shade=float3(lantern*lantern,lerp(1,.60,smoothstep(.46,.64,Fbm(w.xz*.042+_Time.y*float2(.016,.009)))*_SunUp),0);
                o.pos=tall*near<.012?float4(0,0,-2,1):TransformWorldToHClip(w);
                return o;
            }
            half4 Frag(Out p):SV_Target
            {
                float4 tuft=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.uv.xy); float2 px=p.uv.xy*_BaseMap_TexelSize.zw; float cut=tuft.a*(1+.22*max(0,.5*log2(max(dot(ddx(px),ddx(px)),dot(ddy(px),ddy(px)))))); float solid=saturate((cut-.45)/max(fwidth(cut),.02)+.5); clip(solid-.03);
                // Photographs lend their light and dark, and the ground its colour. Of a flower only the petals are painted.
                float3 c=tuft.rgb; float bright=dot(c,float3(.3,.59,.11))/p.uv.z;
                if(p.tip.y>.5) { float top=max(c.r,max(c.g,c.b)); p.paint=lerp(c*1.2,p.paint*clamp(bright*.62,.45,1.8),smoothstep(.10,.32,(c.r-c.g)/max(top,.02))*smoothstep(.10,.26,top)); }
                else p.paint=lerp(c*.15/p.uv.z,p.paint*clamp(bright,.25,2.3),.74);
                float3 w=p.world,toEye=_WorldSpaceCameraPos-w; float reach=length(toEye); toEye/=reach;
                Light sun=GetMainLight(TransformWorldToShadowCoord(w+_MainLightPosition.xyz*.35)); float clouds=p.shade.y;
                float3 sky=lerp(float3(.105,.150,.300),float3(.46,.545,.70),_SunUp); sky=lerp(sky,float3(.56,.45,.52),_Evening*.55); sky*=lerp(float3(1,1,1),float3(.68,.78,.97),_FrontSky.x);
                float3 bounce=lerp(float3(.060,.066,.125),float3(.40,.295,.205),_SunUp)*(1-.39*_FrontSky.x);
                float key=saturate(sun.direction.y*.62+.38)*sun.shadowAttenuation*clouds;
                float3 color=p.paint*(lerp(bounce,sky,.86)*lerp(.70,1,p.tip.x)+sun.color*key);
                float through=pow(saturate(dot(-toEye,sun.direction)*.5+.5),3); color+=p.paint*sun.color*through*.38*lerp(.25,1,sun.shadowAttenuation)*clouds*p.tip.x;
                color+=(1-_SunUp)*p.paint*float3(2.3,1.30,.50)*p.shade.x;
                return half4(Air(color,w,reach),solid);
            }
            ENDHLSL
        }
    }
}
