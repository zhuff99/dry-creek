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
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Out Vert(In v)
            {
                Out o;
                float t=_Time.y; float3 eye=TransformObjectToWorld(float3(0,0,0)),seed=v.seed;
                float own=frac(seed.y*83+seed.x*29);
                // Only leaves ride the wind. Streaks of dust and white fluff looked like lines drawn on the lens.
                // Every speck keeps one steady speed. Changing it would throw them all across the sky.
                float3 speed=float3(1.5+own*1.4,-.42-own*.25,.35);
                float3 span=float3(38,6,38);
                float3 path=seed*span+t*speed;
                path+=float3(sin(t*1.7+own*40),sin(t*2.3+own*31)*.5,cos(t*1.4+own*23))*.45;
                float3 rel=(frac((path-eye)/span+.5)-.5)*span;
                float2 xz=eye.xz+rel.xz; float4 land=Land(xz);
                float up=rel.y+span.y*.5;
                float3 world=float3(xz.x,land.a+up,xz.y);
                float alpha; float3 tint; float2 radius;
                radius=float2(.040,.024)*(.8+own*.7);
                tint=lerp(float3(.33,.42,.10),float3(.62,.46,.14),own); tint=lerp(tint,lerp(float3(.85,.40,.05),float3(.92,.68,.10),frac(own*7)),_Fall);
                alpha=step(frac(own*13),(.16+.75*_Fall)*saturate(land.g*1.5))*saturate(up*5)*(1-_Frost)*.95;
                float3 p=TransformWorldToView(world); float2 axis;
                float a=t*(2.6+own*2)+own*40,turn=cos(t*(3+own*2)+own*9); axis=float2(cos(a),sin(a));
                p.xy+=axis*v.corner.x*radius.x+float2(-axis.y,axis.x)*v.corner.y*radius.y*(.25+.75*abs(turn)); tint*=.75+.35*abs(turn);
                o.pos=TransformWViewToHClip(p); o.uv=v.corner;
                alpha*=smoothstep(.5,2,-p.z);
                float3 light=lerp(float3(.10,.13,.24),lerp(float3(1,.97,.90),float3(1.1,.72,.48),_Evening),_SunUp);
                o.color=half4(tint*light*.9,alpha*(_Room>.5?0:1));
                if(alpha<=.004) o.pos=float4(0,0,-2,1);
                return o;
            }
            half4 Frag(Out i):SV_Target
            {
                float a=1-smoothstep(.55,.75,abs(i.uv.y)+i.uv.x*i.uv.x*.7);
                return half4(i.color.rgb,i.color.a*a);
            }
            ENDHLSL
        }
    }
}
