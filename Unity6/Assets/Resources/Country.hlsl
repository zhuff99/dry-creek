// Shared by everything outdoors: the painted map of the country, noise, wind and air.
#ifndef DRY_CREEK_COUNTRY
#define DRY_CREEK_COUNTRY
float _SunUp, _Evening, _Room, _Range, _Frost, _Fall;
float4 _Lamp,_Hall;
float4 _FrontSky, _FrontWind, _FrontAir; // cover, rain, fog, dust / snow, wind, lightning, dampness
// Painted by Country.cs over everything outdoors: distance off the track, grass, red rock, height.
TEXTURE2D(_CountryMap); SAMPLER(sampler_CountryMap);
float4 _CountryBox;
float4 Land(float2 at)
{
    if(_Room>.5) return float4(6,0,0,0);
    return SAMPLE_TEXTURE2D_LOD(_CountryMap,sampler_CountryMap,(at-_CountryBox.xy)*_CountryBox.zw,0);
}
// Country.CreekLine, repeated.
float CreekLine(float x)
{
    return 10.5-130*smoothstep(96,360,x)+6*sin(x*.037)*smoothstep(66,120,x);
}
// Signed distance from the middle of the creek.
float Creek(float2 at)
{
    float slope=CreekLine(at.x+.5)-CreekLine(at.x-.5);
    return (at.y-CreekLine(at.x))/sqrt(1+slope*slope);
}
// RanchLand.Edge and South, repeated.
#define RANCH_EDGE 50.0
#define RANCH_SOUTH 66.0
bool OnRanch(float2 at) { return abs(at.x)<RANCH_EDGE+.7 && at.y>-RANCH_SOUTH-.7 && at.y<8.4; }

float Hash(float2 uv)
{
    float3 p = frac(uv.xyx * float3(.1431,.1243,.1921));
    p += dot(p, p.yzx+15.17);
    return frac((p.x+p.y)*p.z);
}
float Noise(float2 uv)
{
    float2 cell=floor(uv), f=frac(uv);
    f=f*f*(3-2*f);
    return lerp(lerp(Hash(cell),Hash(cell+float2(1,0)),f.x),
        lerp(Hash(cell+float2(0,1)),Hash(cell+float2(1,1)),f.x),f.y);
}
float Fbm(float2 uv)
{
    return Noise(uv)*.55+Noise(uv*2.13+17.3)*.29+Noise(uv*4.37+41.7)*.16;
}

// 0 in a lull, 1 as a gust goes by. Gusts roll east across the country in long uneven fronts.
float Gust(float2 at)
{
    float a=dot(at,float2(.973,.23)),b=dot(at,float2(-.23,.973));
    return smoothstep(.34,.86,Noise(float2(a*.055-_Time.y*.55,b*.035)));
}

// RanchLand.PondTop and the top of the hot pools: x, z and height.
float4 _SpringTop; float _PondTop;
#define CREEK_TOP -.19
// How far a point lies under the water near it. Less than nothing on dry land.
float Sunk(float3 w)
{
    if(_Room>.5) return -9;
    float2 pond=w.xz-float2(-16,-25),spring=w.xz-_SpringTop.xy;
    if(abs(pond.x)<7 && abs(pond.y)<6) return _PondTop-w.y;
    if(dot(spring,spring)<72) return _SpringTop.z-w.y;
    return abs(Creek(w.xz))<4.6?CREEK_TOP-w.y:-9;
}
float RainRings(float2 at)
{
    float2 tile=at*1.9;
    float seed=Hash(floor(tile));
    float age=frac(_Time.y*2.4+seed*15);
    float r=length(frac(tile)-.5+.31*(float2(seed,frac(seed*81))-.5));
    return (1-smoothstep(.012,.05,abs(r-age*.39)))*(1-age)*_FrontSky.y;
}

float3 Air(float3 color,float3 at,float reach)
{
    float haze=max(smoothstep(38,165,reach)*.84,smoothstep(165,228,reach));
    float mist=max(_FrontSky.z,_FrontSky.w*.88);
    if(mist>.001)
    {
        float distancePastPlayer=reach-distance(_WorldSpaceCameraPos,_Lamp.xyz);
        float bank=Noise(at.xz*.095-float2(.09,.014)*_Time.y);
        float density=.17+.19*bank+.68*smoothstep(-3,31,distancePastPlayer);
        haze=max(haze,saturate(density*mist));
    }
    color=lerp(color,_FrontAir.rgb,haze);
    return color*(1+_FrontWind.z)+float3(.17,.22,.32)*_FrontWind.z;
}
#endif
