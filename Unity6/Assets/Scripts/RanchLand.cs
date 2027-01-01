using System;
using System.Collections.Generic;

namespace DryCreek
{
    // Grid coordinates are permanent save keys. Keep the original porch and fields at the origin.
    public static class RanchLand
    {
        // The home ranch was once all there was. Everything outside it is the wild land that came later.
        public const int Edge=50, South=-66, North=8, Cross=-17, HomeEdge=30, HomeSouth=-36;
        public const int Width=Edge*2+1, Height=North-South+1;
        // The range fence, and the line of the south gate.
        public const float Fence=Edge+.64f, Gate=South-.64f;
        public const float Exit=Edge-.34f;
        public static bool Home(float x,float z) => Math.Abs(x)<HomeEdge && z>HomeSouth;
        public const int PondX=-16,PondZ=-25;
        public static float Shore(float x,float z)
        {
            float a=(x-PondX)/4.65f,b=(z-PondZ)/3.48f;
            return a*a+b*b;
        }
        // The pond: how high the water stands, and the ground under and around it. The edge wanders a little.
        public const float PondTop=-.09f;
        public static float Basin(float x,float z)
        {
            float r=(float)Math.Sqrt(Shore(x,z)),a=(float)Math.Atan2(z-PondZ,x-PondX); r/=1+.035f*(float)Math.Sin(a*3+1)+.025f*(float)Math.Sin(a*5+4)+.012f*(float)Math.Sin(a*11);
            return -.85f*(1-Country.Ease(.45f,1.07f,r));
        }
        public static bool AtWater(float x,float z) => Country.CreekDistance(x,z)<3.02f || Shore(x,z)<2.17f;
        public static bool Field(int x,int z)
        {
            if(Math.Abs(x)>=Edge || z<=South || z>=7 || Math.Abs(z)<2 || x==0 || z==Cross && Math.Abs(x)<=HomeEdge) return false;
            if(z>0) return Math.Abs(x)>=15;
            if(Math.Abs(x)==6 && z>=-6 || z==-6 && Math.Abs(x)<=7) return false;
            if(z==-2 && (Math.Abs(x)==7 || x==8)) return false;
            return Shore(x,z)>1.61f;
        }

        public static string Area(float x,float z)
        {
            if(z<HomeSouth) return "Back Forty";
            if(Math.Abs(x)>HomeEdge) return x<0?"West Forty":"East Forty";
            if(z>1 && Math.Abs(x)<15 || z>=-7 && Math.Abs(x)<8) return "Homestead";
            if(z<Cross && x<0) return "Willow Pond";
            if(z<Cross) return "South Pasture";
            return x<0?"Cottonwood Grove":"Red Rock Flats";
        }

        // Coordinate-based scatter makes untouched ground identical across sessions and migrations.
        public static float Noise(int x,int z,int seed)
        {
            unchecked
            {
                uint v=(uint)(x*73856093 ^ z*19349663 ^ seed*83492791);
                v^=v>>16; v*=0x7feb352d; v^=v>>15; v*=0x846ca68b; v^=v>>16;
                return (v&65535)/65536f;
            }
        }

        public static Obstacle Cover(int x,int z)
        {
            if(!Home(x,z)) return Wild(x,z);
            // Allow a broad walk down the center and across the middle of the property.
            if(Math.Abs(x)<=1 || Math.Abs(z-Cross)<=1 || z==-2 || z==2 || z==-35 ||
               Math.Abs(x)>=29 || Math.Abs(x)==14 || z==-10 || z==-31) return Obstacle.None;
            bool grove=x<0 && z>Cross, quarry=x>0 && z>Cross;
            double patch=Math.Sin(x*.47+z*.26)+Math.Cos(z*.58-x*.31);
            double density=(grove?.44:quarry?.38:.33)+patch*.13;
            if(Noise(x,z,1)>density) return Obstacle.None;
            float kind=Noise(x,z,2);
            if(kind<(grove?.48f:quarry?.11f:.18f) && (x+z)%2==0) return Obstacle.Oak;
            if(kind>(quarry?.48f:grove?.89f:.84f)) return Obstacle.Stone;
            return Obstacle.Brush;
        }

        // Land nobody has ever worked. Old timber to the west, broken rock to the east, and both to the south, with
        // glades in between and winding game trails that always let a person through.
        static Obstacle Wild(int x,int z)
        {
            if(Math.Abs(x)<=1 || Math.Abs(z)<=2 || Math.Abs(x)>=Edge-1 || z<=South+1) return Obstacle.None;
            if(Math.Abs(x-(int)Math.Round((x<0?-39:39)+4*Math.Sin(z*.23)))<=0 && z>HomeSouth-8 || Math.Abs(z-(int)Math.Round(-47+4*Math.Sin(x*.17)))<=0) return Obstacle.None;
            float glade=Country.Drift(x*.11f+60,z*.11f+60,71),rock=Country.Drift(x*.085f+20,z*.085f+20,72)+(x>0?.13f:-.13f);
            if(Noise(x,z,1)>.80f-.95f*Math.Max(0,glade-.42f)) return Obstacle.None;
            float kind=Noise(x,z,2);
            if(rock>.56f?kind>.36f:kind>.88f) return Obstacle.Stone;
            return kind<(rock>.56f?.14f:.52f) && (x+z)%2==0?Obstacle.Oak:Obstacle.Brush;
        }
    }

    public partial class RanchState
    {
        // Every acre there is now. Older ranches gain the wild land around them and keep all they had.
        public bool Whole { get { for(int z=RanchLand.South;z<=RanchLand.North;z++) for(int x=-RanchLand.Edge;x<=RanchLand.Edge;x++) if(RanchLand.Field(x,z) && At(x,z)==null) return false; return true; } }
        public void ExpandRanch()
        {
            var existing=new HashSet<(int,int)>();
            foreach(var p in plots) existing.Add((p.x,p.z));
            for(int z=RanchLand.South;z<=RanchLand.North;z++)
            for(int x=-RanchLand.Edge;x<=RanchLand.Edge;x++)
            {
                if(!RanchLand.Field(x,z) || existing.Contains((x,z))) continue;
                plots.Add(new Plot{x=x,z=z,obstacle=RanchLand.Cover(x,z)});
            }
            grid=null;
            foreach(var t in new[]{Tool.Axe,Tool.Pick,Tool.Scythe,Tool.Saw})
            {
                if(Own(t) || Array.Exists(chest,s=>s.item==t) || drops.Exists(d=>d.stack.item==t)) continue;
                if(Add(t,1)) continue;
                int i=Array.FindIndex(chest,s=>s.count==0);
                if(i>=0) chest[i]=new Stack(t,1);
                else drops.Add(new Loose{area=Place.Cabin,x=0,z=-1,stack=new Stack(t,1)});
            }
            Overgrow(existing);
        }

        // Future buildings can use the same contiguous footprint check as today's single-tile plans.
        public bool OpenGround(int x,int z,int width=1,int depth=1)
        {
            if(width<1 || depth<1) return false;
            for(int dz=0;dz<depth;dz++)
            for(int dx=0;dx<width;dx++)
            {
                var tile=At(x+dx,z+dz);
                if(tile==null || tile.tilled || tile.obstacle!=Obstacle.None || tile.piece!=Piece.None || Giant(tile)!=null) return false;
            }
            return true;
        }

        public bool Reclaim(Plot p)
        {
            if(p==null || !Own(Tool.Hoe) || !p.tilled || p.plant!=Plant.None || energy<1) return false;
            p.tilled=p.wet=false; Exert(1); FindPastures();
            return true;
        }
    }
}
