// What floats on the air round the rancher: seed fluff in the sun, loose leaves, and dust running low over bare ground.
// Each quad carries a number and is placed here, wrapping round the observer, so none ever has to be moved by hand.
Shader "DryCreek/Drift"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Country.hlsl"
            float4 _Feet;
            struct In { float3 seed:POSITION; float2 corner:TEXCOORD0; };
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; float leaf:TEXCOORD1; };
            Out Vert(In v)
            {
                Out o;
                float t=_Time.y; float3 eye=TransformObjectToWorld(float3(0,0,0)),seed=v.seed;
                float id=frac(seed.x*101+seed.z*47),own=frac(seed.y*83+seed.x*29);
                bool dust=id<.30,leaf=id>.74;
                // Every speck keeps one steady speed. Changing it would throw them all across the sky.
                float3 speed=dust?float3(4.6+own*2.6,0,1.1):leaf?float3(1.5+own*1.4,-.42-own*.25,.35):float3(.42+own*.4,.05*(own-.6),.12);
                float3 span=float3(38,leaf?6:4.2,38);
                float3 path=seed*span+t*speed;
                path+=(leaf?float3(sin(t*1.7+own*40),sin(t*2.3+own*31)*.5,cos(t*1.4+own*23))*.45:dust?0:float3(sin(t*.7+own*40),sin(t*.9+own*31),cos(t*.6+own*23))*.5);
                float3 rel=(frac((path-eye)/span+.5)-.5)*span;
                float2 xz=eye.xz+rel.xz; float4 land=Land(xz);
                float up=dust?.05+own*.22:rel.y+span.y*.5;
                float3 world=float3(xz.x,land.a+up,xz.y);
                float blow=Gust(xz),bare=saturate(1-land.g*1.3)*step(-.15,land.a),far=length(rel.xz),alpha;
                float3 tint; float2 radius;
                if(dust) { radius=float2(.42,.030)*(.7+own*.8); tint=float3(.93,.72,.44); alpha=.34*bare*blow*blow*(1+_FrontWind.y); }
                else if(leaf)
                {
                    radius=float2(.040,.024)*(.8+own*.7);
                    tint=lerp(float3(.33,.42,.10),float3(.62,.46,.14),own); tint=lerp(tint,lerp(float3(.85,.40,.05),float3(.92,.68,.10),frac(own*7)),_Fall);
                    alpha=step(frac(own*13),(.16+.75*_Fall)*saturate(land.g*1.5))*saturate(up*5)*(1-_Frost)*.95;
                }
                else { radius=.009+.009*own; tint=float3(1,.96,.82); alpha=(.05+.60*land.g)*step(frac(own*19),.55)*_SunUp*(1-_Frost)*(1-.7*_FrontSky.x)*saturate(up*3); }
                float3 p=TransformWorldToView(world); float2 axis;
                if(dust) { axis=mul((float3x3)UNITY_MATRIX_V,float3(.973,0,.23)).xy; axis=normalize(axis+float2(.0001,0)); p.xy+=axis*v.corner.x*radius.x+float2(-axis.y,axis.x)*v.corner.y*radius.y; }
                else
                {
                    float a=t*(leaf?2.6+own*2:0)+own*40,turn=leaf?cos(t*(3+own*2)+own*9):1; axis=float2(cos(a),sin(a));
                    p.xy+=axis*v.corner.x*radius.x+float2(-axis.y,axis.x)*v.corner.y*radius.y*(.25+.75*abs(turn)); tint*=leaf?.75+.35*abs(turn):1;
                }
                o.pos=TransformWViewToHClip(p); o.uv=v.corner; o.leaf=leaf;
                // Never against the lens, where a speck of fluff looks like a snowflake.
                alpha*=dust||leaf?smoothstep(.5,2,-p.z):smoothstep(3.5,6,-p.z)*(1-smoothstep(13,18.5,far));
                float3 light=lerp(float3(.10,.13,.24),lerp(float3(1,.97,.90),float3(1.1,.72,.48),_Evening),_SunUp);
                o.color=half4(tint*light*(leaf?.9:1),alpha*(_Room>.5?0:1));
                if(alpha<=.004) o.pos=float4(0,0,-2,1);
                return o;
            }
            half4 Frag(Out i):SV_Target
            {
                float r=dot(i.uv,i.uv);
                float a=i.leaf>.5?1-smoothstep(.55,.75,abs(i.uv.y)+i.uv.x*i.uv.x*.7):1-smoothstep(.10,1,r);
                return half4(i.color.rgb,i.color.a*a);
            }
            ENDHLSL
        }
    }
}
