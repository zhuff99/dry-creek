using System;

namespace DryCreek
{
    // The country as it was before it doubled in size, and where everything in it went.
    // Only older saves need this. The ranch stood at the middle of both maps, so nothing on it ever moved.
    public static class OldMap
    {
        public const float TownX=300,TownZ=24;
        // In the order of Country.Sites and Town.Lots.
        static readonly (float x,float z)[] sites={(62,-36),(101.4f,-4.8f),(72,46),(160,17.6f),(152,-35),(185,-76),(240,-34),(178,72),(118,74),(254,78),(214,36)};
        static readonly (float x,float z)[] lots={
            (-41.6f,8),(-32.3f,8),(-22,8),(-13.4f,8),(-2.1f,8),(20,8),(31.6f,8),(41.8f,8),(-41,-8),(-32.4f,-8),(-23.4f,-8),(-14.2f,-8),(-4.8f,-8),(18.4f,-9),(37,-8),(45.4f,-8),(9.5f,27.5f),(22.5f,27),
            (60,14),(-20.5f,26.5f),(35,26),(44.5f,26.5f),(-4.8f,-24.5f),(-14.8f,-25),(-42,26.5f),(-10,26),(-31.5f,27),(-24.4f,-24.5f),(-34,-25),(76,14),(16.5f,-26),(-43.4f,-24.5f),(76,-12),(27,-24.5f),(37.5f,-25)};
        static float Road(float x) => TownZ*Country.Ease(150,262,x)-10*(float)Math.Sin((x-40)*.043f)*Country.Ease(38,75,x)*(1-Country.Ease(235,268,x));

        // Where something left at an old spot belongs now: by the same doorstep, at the same landmark, or as far along the same road.
        public static (float x,float z) Moved(float x,float z)
        {
            if(Math.Abs(x)<30.7f && z> -36.7f && z<13) return (x,z);
            float to=float.MaxValue; int near=0;
            if(x>TownX-60 && x<TownX+94 && z>TownZ-42 && z<TownZ+48)
            {
                for(int i=0;i<lots.Length;i++) { float a=x-TownX-lots[i].x,b=z-TownZ-lots[i].z,d=a*a+b*b; if(d<to) { to=d; near=i; } }
                return (Country.TownX+Town.Lots[near].x+x-TownX-lots[near].x,Country.TownZ+Town.Lots[near].z+z-TownZ-lots[near].z);
            }
            for(int i=0;i<sites.Length;i++) { float a=x-sites[i].x,b=z-sites[i].z,d=a*a+b*b; if(d<to) { to=d; near=i; } }
            if(to<15*15) return (Country.Sites[near].x+x-sites[near].x,Country.Sites[near].z+z-sites[near].z);
            float far=x*2,off=z-Road(x); if(Math.Abs(off)>9) off*=2;
            return (Math.Max(Country.MinX+4,Math.Min(Country.MaxX-4,far)),Math.Max(Country.MinZ+4,Math.Min(Country.MaxZ-4,Country.Road(far)+off)));
        }
    }

    public partial class RanchState
    {
        // The town used to be a separate area with its own coordinates.
        public void JoinMaps()
        {
            if(horse!=null && horse.area==Place.Town) { horse.area=Place.Ranch; horse.x+=OldMap.TownX; horse.z+=OldMap.TownZ; }
            foreach(var d in drops) if(d.area==Place.Town) { d.area=Place.Ranch; d.x+=OldMap.TownX; d.z+=OldMap.TownZ; }
        }

        // Brings a ranch from the smaller map onto this one. Its own land keeps its place and gains the wild ground around it.
        public void Resettle()
        {
            if(version>=8) return;
            ExpandRanch(); JoinMaps(); version=8;
            (float,float) Settle(float x,float z) { var (a,b)=OldMap.Moved(x,z); return Country.Ranch(a,b)?(a,b):Country.Open(a,b); }
            if(horse!=null && horse.owned && !float.IsNaN(horse.x+horse.z)) (horse.x,horse.z)=Settle(horse.x,horse.z);
            foreach(var d in drops) if(d.area==Place.Ranch) (d.x,d.z)=Settle(d.x,d.z);
        }
    }
}
