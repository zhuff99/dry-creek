// Soft puffs that always face the camera: chimney smoke and trail dust.
Shader "DryCreek/Haze"
{
    Properties { _Fade ("Fade", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Fade;
            CBUFFER_END
            float _SunUp, _Evening;
            struct Attributes { float4 pos:POSITION; float4 color:COLOR; };
            struct Pixel { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 paint:TEXCOORD1; float seed:TEXCOORD2; };
            Pixel Vert(Attributes v)
            {
                Pixel o;
                float3 center=TransformObjectToWorld(float3(0,0,0));
                float size=length(TransformObjectToWorldDir(float3(1,0,0),false));
                float3 eye=TransformWorldToView(center);
                eye.xy+=v.pos.xy*size;
                eye.z+=.12;
                o.pos=TransformWViewToHClip(eye);
                o.uv=v.pos.xy; o.paint=SRGBToLinear(v.color.rgb);
                o.seed=dot(TransformObjectToWorldDir(float3(0,1,0),false).xz,float2(3,5));
                return o;
            }
            half4 Frag(Pixel p):SV_Target
            {
                float r=length(p.uv)*2;
                float curl=sin(p.uv.x*9+p.seed*4+_Time.y)*sin(p.uv.y*8-_Time.y*.7)*.16;
                float body=smoothstep(1,.12,r+curl);
                float light=lerp(.17,1,_SunUp)*(1+p.uv.y*.35);
                float3 warm=lerp(float3(1,1,1),float3(1.15,.82,.62),_Evening*.7);
                return half4(p.paint*light*warm,body*_Fade);
            }
            ENDHLSL
        }
    }
}
