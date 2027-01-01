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
            float4 _FrontAir, _FrontSky, _FrontWind;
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
            #include "Sky.hlsl"
            half4 Frag(Pixel p):SV_Target { return half4(Sky(normalize(p.dir)),1); }
            ENDHLSL
        }
    }
}
