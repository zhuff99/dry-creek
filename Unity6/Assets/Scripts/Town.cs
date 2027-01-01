using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    public enum Kind { Sheriff,Bank,Store,Barber,Saloon,Hotel,Carpenter,Smithy,Land,Doctor,Gazette,Undertaker,Cafe,Stable,Tailor,Feed,Church,School,Depot,House }

    // One building. x and z are the middle of its front, measured from the middle of town.
    // turn 0 faces south, 90 west, 180 north and 270 east.
    public sealed class Lot
    {
        public readonly Kind kind; public readonly string name,sign; public readonly float x,z,w,d; public readonly int turn,floors,look;
        public readonly int wall,trim,accent;
        public Lot(Kind kind,string name,string sign,float x,float z,int turn,float w,float d,int floors,int wall,int trim,int accent,int look=0)
        { this.kind=kind; this.name=name; this.sign=sign; this.x=x; this.z=z; this.turn=turn; this.w=w; this.d=d; this.floors=floors; this.wall=wall; this.trim=trim; this.accent=accent; this.look=look; }
        // From along the front, and out toward the street, to town coordinates.
        public (float x,float z) At(float along,float outward) { var v=Spin(P(along,0,-outward),turn); return (x+v.X,z+v.Z); }
        public (float x,float z) Step => At(kind==Kind.Depot?3.4f:0,1.15f);
        public bool Home => kind==Kind.House;
        // Minutes of the day when anyone may walk in.
        public (int from,int to) Hours => kind switch {
            Kind.Store=>(360,1200), Kind.Carpenter or Kind.Smithy=>(480,1080), Kind.Bank=>(540,960), Kind.Barber or Kind.Tailor or Kind.Land or Kind.Gazette or Kind.Undertaker=>(510,1050),
            Kind.Feed=>(420,1080), Kind.Cafe=>(360,1230), Kind.Saloon=>(660,1560), Kind.School=>(480,930), Kind.Depot=>(480,1140), Kind.Doctor=>(480,1140), _=>(0,1560) };
        public bool Open(float minutes) => minutes>=Hours.from && minutes<Hours.to;
        public bool Enter => kind!=Kind.Stable;
    }

    // Where everything in Dry Creek stands. The buildings themselves are in TownBuild.
    public static class Town
    {
        public const float West=-78,East=122,South=-54,North=57,Rail=96;
        // Main Street runs between these two rows of fronts, with a boardwalk along each.
        public const float Front=10,Walk=2.3f,WalkHeight=.16f,Cross=9.5f;
        const int Cream=0xe2d3b0,White=0xe9e4d6,Bare=0xa07a55,Grey=0x9a8a76,Barn=0x8a3b2c,Sage=0x7d8a63,Slate=0x5f7480,Ochre=0xc1934c,Rust=0x9c5434,Teal=0x3f6f6c,Dark=0x4b3328,Umber=0x6d4a34;

        // The order is used by the townsfolk and must not change. Append new buildings at the end.
        public static readonly Lot[] Lots={
            new(Kind.Sheriff,"Sheriff's office","SHERIFF",-66,Front,0,8.4f,8,1,0xa39682,Dark,Umber),
            new(Kind.Bank,"Bank","BANK",-51.5f,Front,0,8,9,1,0x9a5a45,Cream,0x3d5248),
            new(Kind.Store,"General store","GENERAL STORE",-35,Front,0,10.2f,10,1,Teal,Cream,0x8a3f2b,1),
            new(Kind.Barber,"Barber shop","BARBER",-21,Front,0,5.6f,7,1,White,Slate,0x9c3a30,2),
            new(Kind.Saloon,"Lucky Spur Saloon","SALOON",-5,Front,0,15.6f,12,2,0x8d4434,Cream,0x3b4a3f),
            new(Kind.Hotel,"Grand Hotel","GRAND HOTEL",23,Front,0,12,11,2,Ochre,White,0x5d3a2b),
            new(Kind.Carpenter,"Carpenter","CARPENTER",40,Front,0,8.8f,9,1,Bare,Umber,0x4c6256,3),
            new(Kind.Smithy,"Blacksmith","BLACKSMITH",57,Front,0,9.2f,9.5f,1,Grey,Dark,0x5a3427),
            new(Kind.Land,"Land office","LAND OFFICE",-63,-Front,180,7,7,1,Cream,0x54683f,0x7a4a2f,4),
            new(Kind.Doctor,"Doctor","DOCTOR",-48.5f,-Front,180,7,8,1,White,0x40605f,0x5b6d74,4),
            new(Kind.Gazette,"Dry Creek Gazette","GAZETTE",-35,-Front,180,7.6f,8,1,0x73805f,Cream,0x7a4a2f,1),
            new(Kind.Undertaker,"Undertaker","UNDERTAKER",-20.5f,-Front,180,7.8f,8,1,0x5a544e,Grey,0x3a3030,2),
            new(Kind.Cafe,"Finch's Kitchen","FINCH'S KITCHEN",-6,-Front,180,8.4f,8,1,0xb9764a,White,0x466a5b,1),
            new(Kind.Stable,"Livery stable","LIVERY STABLE",22,-Front-1,180,10,11,1,Barn,Cream,0x5c463a),
            new(Kind.Tailor,"Tailor","TAILOR",52,-Front,180,5.8f,7,1,Slate,Cream,0x8c5a34,3),
            new(Kind.Feed,"Feed and grain","FEED & GRAIN",64.5f,-Front,180,8.6f,9,1,0x9c6b45,Dark,0x6b4a34),
            new(Kind.Church,"Church","",Cross,41,0,7.6f,12.5f,1,White,White,0x51453f),
            new(Kind.School,"Schoolhouse","SCHOOL",27.5f,41.5f,0,7.6f,9,1,Barn,White,0x5a4a3e),
            new(Kind.Depot,"Depot","DRY CREEK",90,14,270,17,6.4f,1,0xb98a4e,0x6b3527,0x4f4038),
            new(Kind.House,"The Pruitts' house","",-33,40.5f,0,7,6.4f,2,0xd9c9a4,White,0x6a4638,0),
            new(Kind.House,"The Reeds' house","",45,41,0,6.4f,5.8f,1,Bare,Umber,0x6f5a49,2),
            new(Kind.House,"The Boones' house","",62,39.5f,0,6.6f,6,1,0x86916d,White,0x6b4232,1),
            new(Kind.House,"Ada Finch's house","",-6,-39,180,6,5.6f,1,0xcaa06a,White,0x7b4132,1),
            new(Kind.House,"Silas Crane's house","",-21,-40.5f,180,6,6,1,0x6f6a66,0xa9a198,0x3f383a,0),
            new(Kind.House,"The sheriff's house","",-67,41,0,6.2f,5.8f,1,Grey,Dark,0x6c4a36,2),
            new(Kind.House,"The Ortegas' house","",-13.5f,39.5f,0,6.8f,6,1,0xc99a6b,Umber,0x8b5b3c,3),
            new(Kind.House,"The Whitcombs' house","",-50.5f,42,0,8,7,2,0x8fa0a0,White,0x4c4a50,4),
            new(Kind.House,"The Webbs' house","",-36.5f,-38.5f,180,6.6f,6,1,0xb7a98a,0x4e5f49,0x6a4433,1),
            new(Kind.House,"Doc Marlow's house","",-51,-40,180,6.4f,6,2,0xe0d8c4,0x48615f,0x59535a,0),
            new(Kind.House,"The Lis' house","",111,18,90,6.4f,5.8f,1,0x9a7f5c,0x7c2f2a,0x5b4a42,2),
            new(Kind.House,"The Tullys' house","",20.5f,-41,180,6.8f,6,1,0xa9805a,Cream,0x6b3f2f,2),
            new(Kind.House,"The parsonage","",-67,-39,180,6,5.8f,1,White,0x5d6b52,0x5e4a42,1),
            new(Kind.House,"Walter Pike's house","",112,-21,90,6,5.6f,1,0xb98a4e,0x6b3527,0x4f4038,1),
            new(Kind.House,"The schoolteacher's cottage","",36,-39.5f,180,5.8f,5.6f,1,0xc7b489,0x7d4334,0x6d5544,1),
            new(Kind.House,"The cowhands' shack","",53,-39,180,6,5.4f,1,0x8b7257,Dark,0x6a5a4a,2),
        };
        public static Lot Find(Kind kind) => Array.Find(Lots,l=>l.kind==kind);
        public static int Index(Kind kind) => Array.FindIndex(Lots,l=>l.kind==kind);

        // Hitching rails: x, z, and the way a horse stands at them.
        public static readonly (float x,float z,int heading)[] Rails={(-24.8f,-6.9f,180),(-10.6f,-6.9f,180),(27.6f,-6.9f,180),(-40.1f,6.9f,0),(-.5f,6.9f,0),(18.4f,6.9f,0),(52.2f,6.9f,0)};
        // Horses that belong to somebody else. Rail number, side, coat, and when they are there.
        public static readonly (int rail,float side,int coat,int from,int to)[] Hitched={(3,-.55f,0,540,1020),(4,-.5f,2,1020,1500),(4,.55f,1,1080,1560),(5,0,3,600,1260),(6,.4f,0,480,960)};
        public static readonly (float x,float z)[] Lamps={(-61.3f,7.35f),(-40.6f,7.35f),(-24.1f,7.35f),(-13.1f,7.35f),(2.8f,7.35f),(16.6f,7.35f),(29.6f,7.35f),(51.8f,7.35f),(-58.8f,-7.35f),(-39.4f,-7.35f),(-25.1f,-7.35f),(-10.4f,-7.35f),(-1.6f,-7.35f),(14.6f,-8),(60.1f,-7.35f),(69.3f,-7.35f),(6.4f,36.6f),(91.2f,6.4f),(91.2f,22.4f)};
        public static readonly (float x,float z,float size)[] Trees={(-45.4f,39.6f,1.15f),(-28.1f,43.6f,1.25f),(-7.1f,44.5f,1.5f),(14.8f,45.1f,1.45f),(39.8f,48.5f,1.3f),(57.1f,46.6f,1.2f),(-72.4f,45.9f,1.3f),(-55.8f,50.6f,1.35f),(-55.6f,-44.6f,1.25f),(-46.4f,-45.4f,1.2f),(-16,-45.3f,1.3f),(0,-43.9f,1.45f),(16,-46,1.2f),(31.2f,-44.4f,1.25f),(48.1f,-43.6f,1.1f),(58.9f,-45.4f,1.4f),(115.6f,24.4f,1.2f),(116.4f,-26.4f,1.3f),(115.8f,6.4f,1.05f)};
        public const float WellX=Cross,WellZ=-16;
        // The railroad's own water tower, beside the track.
        public const float TankX=100.6f,TankZ=35;
        // Raised floors: boardwalks, porches and the platform. The last number is a sloping end, where there is one.
        public static readonly (float x0,float x1,float z0,float z1,float h)[] Decks=Floors();
        public const float PlatformWest=90,PlatformEast=94.15f,PlatformSouth=3.6f,PlatformNorth=42;
        public const float PlatformHeight=.42f;
        static (float,float,float,float,float)[] Floors()
        {
            var list=new List<(float,float,float,float,float)>{
                (-70.6f,3.2f,Front-Walk,Front,WalkHeight),(16.7f,61.9f,Front-Walk,Front,WalkHeight),
                (-66.8f,-1.5f,-Front,-Front+Walk,WalkHeight),(48.8f,69.1f,-Front,-Front+Walk,WalkHeight)};
            foreach(var l in Lots) if(l.Home || l.kind==Kind.Church || l.kind==Kind.School)
            {
                float half=Porch(l),deep=l.Home?PorchDepth:1.5f; var a=l.At(-half,0); var b=l.At(half,deep);
                list.Add((Math.Min(a.x,b.x),Math.Max(a.x,b.x),Math.Min(a.z,b.z),Math.Max(a.z,b.z),WalkHeight));
            }
            return list.ToArray();
        }
        public const float PorchDepth=1.75f;
        public static float Porch(Lot l) => !l.Home?1.7f:l.look==2?1.5f:l.w/2-.1f;

        public static float Floor(float x,float z,float land)
        {
            if(x>PlatformWest-.05f && x<PlatformEast && z>PlatformSouth && z<PlatformNorth)
                return Math.Max(land,PlatformHeight*Math.Min(1,Math.Min(z-PlatformSouth,PlatformNorth-z)/2.2f));
            foreach(var d in Decks) if(x>d.x0 && x<d.x1 && z>d.z0 && z<d.z1) return Math.Max(land,d.h);
            // Ties and rails across the road.
            return land;
        }

        // Streets and lanes, packed bare: x0, x1, z0, z1.
        static readonly (float,float,float,float)[] streets={
            (-90,126,-7.8f,7.8f),(Cross-3.6f,Cross+3.6f,-36,41),(-75,69,34,37.4f),(-75,65,-36.2f,-32.8f),(71,90,-9,37.4f),(27.1f,37.2f,-17.6f,-7),(14,28.1f,-12,-7),
            (97.8f,108.8f,-24,21),(13,27,35.5f,41.5f)};
        // Distance outside the nearest street. Below zero on it.
        public static float Street(float x,float z)
        {
            float best=99;
            foreach(var (x0,x1,z0,z1) in streets)
            {
                float a=Math.Max(x0-x,x-x1),b=Math.Max(z0-z,z-z1);
                best=Math.Min(best,a>0 && b>0?(float)Math.Sqrt(a*a+b*b):Math.Max(a,b));
            }
            return best;
        }

        // Things in the way, in town coordinates.
        public static List<Country.Block> Solids()
        {
            var list=new List<Country.Block>();
            void Box(float x,float z,float w,float d,float h=1.2f) => list.Add(new(x,z,w,d,h));
            void On(Lot l,float along,float outward,float w,float d,float h=1.2f)
            {
                var p=l.At(along,outward); bool side=l.turn%180!=0; Box(p.x,p.z,side?d:w,side?w:d,h);
            }
            foreach(var l in Lots)
            {
                // The smithy works out of an open front.
                float open=l.kind==Kind.Smithy?2.9f:0;
                On(l,0,-(l.d+open)/2,l.w/2+.28f,(l.d-open)/2+.28f,1+3.3f*l.floors);
                if(l.kind==Kind.Smithy) { foreach(int s in new[]{-1,1}) On(l,s*(l.w/2-.1f),-open/2,.28f,open/2); On(l,-2.6f,-1.9f,1.25f,.85f); On(l,1.35f,-1.35f,.5f,.45f); }
                if(l.Home) { On(l,l.w*.32f*(l.look%2==0?1:-1),-l.d-3.4f,.95f,.95f); }
            }
            foreach(var r in Rails) list.Add(new(r.x,r.z,.98f,.2f,1,Country.Stuff.Open));
            foreach(var (x,z) in Lamps) list.Add(new(x,z,.2f));
            foreach(var t in Trees) list.Add(new(t.x,t.z,.16f+.24f*t.size,-1,2.6f*t.size));
            list.Add(new(WellX,WellZ,1.21f,1.21f)); list.Add(new(TankX,TankZ,1.9f,1.9f,7));
            Box(HorseModels.LiveryX,HorseModels.LiveryZ,3.98f,2.62f,3.4f);
            foreach(var p in TownBuild.Props) if(p.w>0) Box(p.x,p.z,p.w,p.d);
            foreach(var p in TownBuild.Dressing) if(p.w>0) Box(p.x,p.z,p.w,p.d,p.kit is Kit.Stall or Kit.Wagon or Kit.Coach or Kit.Tent or Kit.Outhouse?2.4f:1);
            foreach(int s in new[]{-1,1}) list.Add(new(Gate,s*6.3f,.35f));
            for(float z=FirstPole;z<LastPole;z+=22) list.Add(new(Rail+4.4f,z,.22f));
            return list;
        }
        // The arch over the road into town.
        public const float Gate=-73.5f;
        // The telegraph follows the rails from one tunnel to the other.
        public const float FirstPole=Railroad.SouthMouth+12,LastPole=Railroad.NorthMouth-8;
    }
}
