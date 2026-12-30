Shader "DryCreek/FrontierSky"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _FrontAir, _FrontSky, _FrontWind, _FrontSun;
            float _SunUp, _Evening;
            struct Pixel { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
            Pixel Vert(float4 vertex:POSITION)
            {
                Pixel p;
                float3 w=TransformObjectToWorld(vertex.xyz);
                p.pos=TransformWorldToHClip(w);
                p.pos.z=UNITY_RAW_FAR_CLIP_VALUE*p.pos.w;
                p.dir=w-_WorldSpaceCameraPos;
                return p;
            }
            float Hash(float2 p)
            {
                float3 h=frac(p.xyx*float3(.1031,.11369,.13787));
                h+=dot(h,h.yzx+19.19);
                return frac((h.x+h.y)*h.z);
            }
            float Noise(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                            lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }
            half4 Frag(Pixel p):SV_Target
            {
                float3 ray=normalize(p.dir);
                float height=saturate(ray.y);
                float cover=_FrontSky.x, veil=max(_FrontSky.z,_FrontSky.w);
                float3 high=lerp(float3(.009,.013,.052),float3(.086,.372,.78),_SunUp);
                high=lerp(high,float3(.23,.24,.46),_Evening*.7);
                high=lerp(high,_FrontAir.rgb*.67,cover);
                float3 sky=lerp(_FrontAir.rgb,high,1-exp(-height*5.3));
                float sun=saturate(dot(ray,_FrontSun.xyz));
                float3 gold=lerp(float3(1,.9,.65),float3(1,.48,.14),_Evening);
                sky+=gold*(pow(sun,24)*.25+smoothstep(.9986,.999,sun)*2.6)*(1-cover)*_SunUp;
                // Layered, wind-driven cloud banks over a warm, hazy horizon.
                float2 q=ray.xz/(height+.14)*1.7;
                q.x+=_Time.y*(.012+_FrontWind.y*.034);
                float n=Noise(q)*.59+Noise(q*2.6)*.26+Noise(q*6.4)*.11+Noise(q*15.3)*.04;
                float edge=.63-cover*.33;
                float c=smoothstep(edge,edge+.105,n);
                float3 cloud=lerp(_FrontAir.rgb*.81,lerp(float3(1,.975,.91),gold,_Evening),_SunUp*smoothstep(edge,edge+.22,n));
                cloud*=1-cover*.52;
                sky=lerp(sky,cloud,c*smoothstep(.012,.19,height));
                // Ranges far beyond the map: broken mountains behind, table mesas in front, each paler the farther it is.
                float2 way=normalize(ray.xz+float2(1e-5,0));
                float tilt=ray.y/max(.05,length(ray.xz));
                for(int k=0;k<3;k++)
                {
                    float2 at=way*(k==0?5.2:k==1?4.1:6.3)+k*19.7;
                    float crest;
                    if(k==0) crest=.052+.115*pow(abs(Noise(at)),1.5)+.030*(1-abs(Noise(at*3.7)*2-1))+.010*Noise(at*14);
                    else
                    {
                        float m=Noise(at*1.25),step1=smoothstep(.50,.525,m+.05*(Noise(at*9)-.5)),step2=smoothstep(.66,.68,m+.04*(Noise(at*12)-.5));
                        crest=(k==1?.030:.012)+.018*Noise(at*2.3)+(k==1?.040:.030)*step1+(k==1?.026:.018)*step2+.003*Noise(at*31);
                    }
                    float inside=smoothstep(crest+.0011,crest-.0011,tilt);
                    float3 stone=k==0?float3(.42,.47,.63):k==1?float3(.66,.44,.42):float3(.72,.42,.29);
                    float face=.84+.26*Noise(float2(dot(at,float2(9,5)),tilt*30))+(k>0?.16*(Noise(float2(tilt*170,k))-.5):.10*(Noise(at*6+tilt*40)-.5));
                    float3 lit=stone*face*lerp(float3(.10,.12,.24),lerp(float3(1,1,1),float3(1.15,.72,.60),_Evening),_SunUp);
                    float air=lerp(k==0?.66:k==1?.56:.44,1,saturate(1-tilt/max(.001,crest))*.62);
                    sky=lerp(sky,lerp(lit,_FrontAir.rgb,saturate(air+cover*.25)),inside);
                }
                sky=lerp(sky,_FrontAir.rgb,veil*.94);
                return half4(sky*(1+_FrontWind.z),1);
            }
            ENDHLSL
        }
    }
}
