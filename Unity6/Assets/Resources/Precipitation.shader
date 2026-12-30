Shader "DryCreek/Precipitation"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+2" }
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
            float4 _FrontSky,_FrontWind;
            float _SunUp;
            struct In { float3 seed:POSITION; float2 corner:TEXCOORD0; };
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Out Vert(In v)
            {
                Out o;
                float t=_Time.y, rain=_FrontSky.y, snow=_FrontWind.x, dust=_FrontSky.w;
                float3 eye=TransformObjectToWorld(float3(0,0,0));
                float3 seed=v.seed;
                float id=frac(seed.x*101+seed.z*47);
                float size=.6+seed.y*.8;
                float3 speed=float3(1+_FrontWind.y*5,-14-id*5,1.1);
                float2 radius=float2(.014,.29)*size;
                float3 tint=float3(.66,.83,1);
                float alpha=.56*rain;
                if(snow>0)
                {
                    speed=float3(1.22,-1.25-id*1.6,.32);
                    radius=.061*size; tint=float3(.9,.95,1); alpha=.97*snow;
                }
                else if(dust>0)
                {
                    speed=float3(6+id*3,.15,.76);
                    radius=float2(.079,.023)*size; tint=float3(1,.48,.12); alpha=.67*dust;
                }
                float3 pathPos=seed*float3(44,19,44)+t*speed;
                if(snow>0 || dust>0)
                    pathPos+=float3(sin(t*1.5+id*30),sin(t*2+seed.x*31)*.34,cos(t+id*19))*.72;
                float3 span=float3(44,dust>0?10:19,44);
                float3 rel=(frac((pathPos-eye)/span+float3(.5,.18,.5))-float3(.5,.18,.5))*span;
                float3 world=eye+rel;
                float3 p=TransformWorldToView(world);
                float2 axis=mul((float3x3)UNITY_MATRIX_V,speed).xy;
                axis=normalize(axis+float2(0,.0001));
                p.xy+=(float2(axis.y,-axis.x)*v.corner.x*radius.x+axis*v.corner.y*radius.y);
                o.pos=TransformWViewToHClip(p);
                o.uv=v.corner;
                alpha*=smoothstep(1.8,5,-p.z)*(1-smoothstep(15,22,length(rel.xz)));
                alpha*=1-smoothstep(.62,.82,rel.y/span.y);
                if(dust>0) alpha*=1-smoothstep(1,5,rel.y);
                o.color=half4(tint*(.36+.64*_SunUp+_FrontWind.z),alpha);
                return o;
            }
            half4 Frag(Out i):SV_Target
            {
                float a=1-smoothstep(.14,1,dot(i.uv,i.uv));
                return half4(i.color.rgb,i.color.a*a);
            }
            ENDHLSL
        }
    }
}
