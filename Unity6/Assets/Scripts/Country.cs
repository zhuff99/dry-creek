using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Everything outdoors is one map. The ranch sits at the origin, so its grid never moves, and Main Street
    // is a long ride east. Terrain, growth, collisions and the painted ground all come from the functions here.
    public static class Country
    {
        // What is drawn, and the smaller part that can be walked.
        public const float West=-100,South=-130,East=450,North=140,Cell=1.25f;
        public const int Columns=440,Rows=216,Chunk=32;
        public const float MinX=-62,MaxX=394,MinZ=-92,MaxZ=100;
        public const float TownX=300,TownZ=24;

        public sealed class Site
        {
            public readonly string name;
            public readonly float x,z,reach,clear;
            public Site(string name,float x,float z,float reach,float clear) { this.name=name; this.x=x; this.z=z; this.reach=reach; this.clear=clear; }
        }

        // The order is part of the save format. Append new places at the end.
        public const int Arch=0,Bridge=1,Homestead=2,Station=3,Camp=4,Mine=5,Lookout=6,Spring=7,Mission=8,BootHill=9,Coach=10;
        static readonly float crossing=Crossing();
        public static readonly Site[] Sites={
            new("Red Arch",62,-36,11,6), new("Plank Bridge",crossing,Road(crossing),9,5.5f), new("Harlan Place",72,46,13,8),
            new("Halfway Station",160,Road(160)+8,11,7), new("Prospector's Camp",152,-35,11,6.5f), new("Lucky Strike Mine",185,-76,12,6),
            new("Lookout Hill",240,-34,9,3.5f), new("Hot Spring",178,72,12,8), new("Old Mission",118,74,14,8.5f),
            new("Boot Hill",254,78,12,8), new("Wrecked Stage",214,36,10,5)};

        // x, z, radius, height.
        public static readonly (float x,float z,float r,float h)[] Buttes={
            (42.5f,-10,4,7),(49,-24,5.5f,8),(39,-19.5f,1.25f,6),(44,-35,3.4f,4.4f),(72,-24,4.5f,10),(46,24,4.4f,7),(39.5f,25,1.7f,3.6f),
            (-22,54,10,8.5f),(5,66,14,13),(28,48,6,6.4f),(35,61,2.7f,11),(-45,52,9,7.5f),(-55,37,6,11),(13,43,2.6f,3.1f),
            (-60,-16,7,9),(-56,-42,7,6),(-58,21,5,8),(-31,-76,12,7),(9,-78,12,8),(42,-72,8,7),(24,-63,3,3.6f),
            (86,-46,7,10),(76,-60,3,9),(108,-60,9,13),(130,-74,6,8),(144,-66,3,10),(158,-84,8,12),(195.5f,-77,6,12),(212,-84,8,10),(224,-72,3,8),
            (252,-80,8,12),(276,-74,4,9),(300,-82,10,14),(330,-46,7,11),(326,-34,4,7),(268,-27,3,5),(290,-30,6,8),(198,-40,4,7),(176,-22,2.4f,7),(116,-34,3,5),
            (92,36,6,9),(98,92,8,9),(58,72,7,9),(140,52,3.4f,6),(148,88,9,10),(205,84,8,9),(196,52,3,5),(232,66,5,7.5f),(226,92,7,11),
            (292,86,9,12),(326,82,7,9),(345,79,3,8),(383,-40,5,8),(386,82,6,10),(404,-6,6,9),(410,44,8,11),(402,72,5,8),(405,-34,6,10),(352,-78,6,9)};

        // Side paths, as x, z pairs.
        public static readonly float[][] Trails={
            new[]{47,Road(47),58,-9,58,-24,56,-32,59.5f,-35.6f}, new float[]{0,-36,8,-47,33,-50,57,-39}, new[]{49,Road(49),55,8,61,26,68,40},
            new[]{131,Road(131),127,30,120,50,118,65}, new[]{167,Road(167),169,24,170,46,176,64}, new[]{140,Road(140),146,-8,151,-28},
            new float[]{152,-36,163,-52,172,-66,181,-75}, new[]{222,Road(222),232,-8,240,-30}, new[]{243,Road(243),242,42,250,58,253,67},
            new[]{206,Road(206),212,22,214,32}};

        public static readonly (float x,float z,int heading,string text)[] Signs={
            (36,1.9f,1,"East    /    Dry Creek, 4 miles        South    /    Red Arch"),
            (46.5f,Road(46.5f)+2.6f,0,"North    /    Harlan place, over the ford"),
            (127.5f,Road(127.5f)+2.6f,0,"North    /    Old mission        South    /    Panning camp"),
            (219,Road(219)+2.6f,1,"East    /    Dry Creek, 1 mile        South    /    Lookout Hill"),
            (239.5f,Road(239.5f)+2.7f,0,"North    /    Boot Hill. Mind your step.")};

        public static float Ease(float a,float b,float t)
        {
            t=Math.Max(0,Math.Min(1,(t-a)/(b-a)));
            return t*t*(3-2*t);
        }
        static float Ramp(float a,float b,float t) => Math.Max(0,Math.Min(1,(t-a)/(b-a)));

        public static float Drift(float x,float z,int seed)
        {
            int cx=(int)Math.Floor(x),cz=(int)Math.Floor(z);
            float fx=Ease(0,1,x-cx),fz=Ease(0,1,z-cz);
            float Mixed(int row) => RanchLand.Noise(cx,row,seed)*(1-fx)+RanchLand.Noise(cx+1,row,seed)*fx;
            return Mixed(cz)*(1-fz)+Mixed(cz+1)*fz;
        }

        // The middle of the wagon road and of the creek, by how far east you are. Frontier.shader repeats CreekLine.
        public static float Road(float x) => TownZ*Ease(150,262,x)-10*(float)Math.Sin((x-40)*.043f)*Ease(38,75,x)*(1-Ease(235,268,x));
        public static float CreekLine(float x) => 10.5f-72*Ease(58,196,x)+2.2f*(float)Math.Sin(x*.07f)*Ease(45,70,x);
        static float Off(Func<float,float> line,float x,float z)
        {
            float slope=line(x+.5f)-line(x-.5f);
            return Math.Abs(z-line(x))/(float)Math.Sqrt(1+slope*slope);
        }
        static readonly Func<float,float> road=Road,creek=CreekLine;
        public static float RoadDistance(float x,float z) => Off(road,x,z);
        public static float CreekDistance(float x,float z) => Off(creek,x,z);
        static float Crossing()
        {
            float a=85,b=125;
            for(int i=0;i<40;i++) { float mid=(a+b)/2; if(Road(mid)<CreekLine(mid)) a=mid; else b=mid; }
            return a;
        }

        static float Beyond(float x,float z,float west,float east,float south,float north)
        {
            float a=Math.Max(0,Math.Max(west-x,x-east)),b=Math.Max(0,Math.Max(south-z,z-north));
            return (float)Math.Sqrt(a*a+b*b);
        }
        // Inside the ranch fences.
        public static bool Ranch(float x,float z) => Math.Abs(x)<30.7f && z> -36.7f && z<8.6f;
        public static float RanchDistance(float x,float z) => Beyond(x,z,-32.5f,32.5f,-37.5f,13.6f);
        public static float TownDistance(float x,float z) => Beyond(x,z,TownX+DryCreek.Town.West,TownX+DryCreek.Town.East,TownZ+DryCreek.Town.South,TownZ+DryCreek.Town.North);
        public static bool Town(float x,float z) => TownDistance(x,z)<=0;
        // How far you are from the middle of the railroad, which runs north and south past the end of Main Street.
        public static float RailDistance(float x) => Math.Abs(x-TownX-DryCreek.Town.Rail);
        public static bool Inside(float x,float z) => x>MinX && x<MaxX && z>MinZ && z<MaxZ;

        public static float TrailDistance(float x,float z)
        {
            float a=x+2.4f*(Drift(x*.09f,z*.09f,90)-.5f),b=z+2.4f*(Drift(x*.09f,z*.09f,91)-.5f),best=99;
            foreach(var t in Trails)
                for(int i=0;i+3<t.Length;i+=2)
                {
                    float dx=t[i+2]-t[i],dz=t[i+3]-t[i+1],k=Math.Max(0,Math.Min(1,((a-t[i])*dx+(b-t[i+1])*dz)/(dx*dx+dz*dz)));
                    float px=a-t[i]-k*dx,pz=b-t[i+1]-k*dz;
                    best=Math.Min(best,px*px+pz*pz);
                }
            return best>=99?99:(float)Math.Sqrt(best);
        }

        // Plank bridge, set square to the road.
        public const float DeckLength=5.4f,DeckWidth=1.42f;
        public static readonly float BridgeTurn=(float)Math.Atan(Road(crossing+.5f)-Road(crossing-.5f));
        static (float along,float across) OnBridge(float x,float z)
        {
            float c=(float)Math.Cos(BridgeTurn),s=(float)Math.Sin(BridgeTurn),dx=x-Sites[Bridge].x,dz=z-Sites[Bridge].z;
            return (dx*c+dz*s,dz*c-dx*s);
        }
        public static float DeckHeight(float along) => .36f*Ramp(DeckLength,DeckLength-1.9f,Math.Abs(along));

        // x, z, radius of the hot pools, measured from the spring.
        public static readonly (float x,float z,float r)[] Pools={(0,0,2.7f),(4.3f,2.5f,1.6f),(-3.9f,2.6f,1.4f)};

        // Rolling ground before anything is levelled for a building.
        static float Raw(float x,float z)
        {
            float calm=Ease(0,15,RanchDistance(x,z))*Ease(0,17,TownDistance(x,z))*Ease(3.1f,14,CreekDistance(x,z))*Ease(3.5f,16,RailDistance(x));
            float hills=.12f+2.5f*Drift(x*.075f,z*.075f,51)+.8f*Drift(x*.21f+9,z*.21f,52);
            float h=calm*(2.1f*Drift(x*.024f,z*.024f,50)+hills*Ease(2.3f,9,RoadDistance(x,z)));
            float a=(x-Sites[Lookout].x)/27,b=(z-Sites[Lookout].z)/27,t=Math.Max(0,1-a*a-b*b);
            return h+8.5f*t*t*Ease(0,9,TownDistance(x,z));
        }
        static float Shape(float x,float z)
        {
            float h=Raw(x,z);
            for(int i=0;i<Sites.Length;i++)
            {
                if(i==Bridge) continue;
                var s=Sites[i];
                float far=(float)Math.Sqrt((s.x-x)*(s.x-x)+(s.z-z)*(s.z-z));
                if(far<s.clear*1.9f) h+=(level[i]-h)*(1-Ease(s.clear*.85f,s.clear*1.9f,far))*Ease(0,4,TownDistance(x,z));
            }
            float creek=CreekDistance(x,z);
            // Steep country walls it all in, open only where the creek comes and goes.
            float edge=Beyond(x,z,MinX,MaxX,MinZ,MaxZ);
            h+=15*Ease(1,12,edge)*(.75f+.6f*Drift(x*.09f,z*.09f,54))*Ease(3.4f,9,creek)*Ease(4,12,RailDistance(x));
            h-=.62f*(1-Ease(1.1f,2.25f,creek));
            foreach(var p in Pools)
            {
                float a=x-Sites[Spring].x-p.x,b=z-Sites[Spring].z-p.z;
                h-=.62f*(1-Ease(p.r-1.0f,p.r+.25f,(float)Math.Sqrt(a*a+b*b)));
            }
            return h;
        }

        // 0 on plain sand, 1 in the red rock. Frontier.shader frays the edge.
        public static float Red(float x,float z)
        {
            float near=Ramp(29,44,x)*(1-Ramp(74,104,x))*(1-.8f*Ramp(26,46,z));
            float breaks=Ramp(-4,-28,z)*Ramp(100,132,x);
            return Math.Max(near,breaks)*Ramp(3,14,x>70?CreekDistance(x,z):99);
        }
        public static float Lush(float x,float z)
        {
            float creek=CreekDistance(x,z);
            float home=(1-Ramp(70,110,x))*Math.Max(Ease(6,17,-x),Ease(9,28,-z));
            float bank=Ease(12.6f,16,z)*.8f*(1-Ramp(60,90,x));
            float meadow=.85f*Ease(96,126,x)*(1-Ease(236,268,x))*Ease(-14,6,z)*(.55f+.6f*Drift(x*.05f,z*.05f,55));
            float woods=.85f*Ease(38,60,z);
            float lush=Math.Max(Math.Max(home,bank),Math.Max(Math.Max(meadow,woods),1-Ease(4,17,creek)));
            float town=TownDistance(x,z);
            // Yards behind the buildings keep some grass.
            float yard=town>0?0:.62f*Ease(1,5,DryCreek.Town.Street(x-TownX,z-TownZ))*Ease(16,24,Math.Abs(z-TownZ))*(.5f+Drift(x*.21f,z*.21f,57));
            return Math.Max(Math.Min(1,lush)*Ease(0,16,town),Math.Min(.8f,yard));
        }

        // Distance outside the nearest bare track. Negative on it.
        public static float Bare(float x,float z)
        {
            float street=.95f+1.4f*(1-Ease(2,16,TownDistance(x,z)));
            float best=Math.Min(RoadDistance(x,z)-street,TrailDistance(x,z)-.6f);
            if(TownDistance(x,z)<8) best=Math.Min(best,DryCreek.Town.Street(x-TownX,z-TownZ));
            best=Math.Min(best,RailDistance(x)-1.9f);
            foreach(int i in yards)
            {
                var s=Sites[i];
                best=Math.Min(best,(float)Math.Sqrt((s.x-x)*(s.x-x)+(s.z-z)*(s.z-z))-s.clear*.62f);
            }
            return best;
        }
        static readonly int[] yards={Homestead,Station,Camp,Mission};

        // Everything worked out once and shared by every ranch opened in a session.
        static readonly object gate=new();
        static volatile bool ready;
        static float[] heights,paint;
        static readonly float[] level=new float[Sites.Length];
        public const int MapWidth=880,MapHeight=432;
        public const float Texel=.625f;
        static List<Growth>[] growth;
        static List<Block>[] blocks;
        // Every loose stone out here, and the buttes. Blocks point into these.
        static List<Stones.Set> rocks;
        static Stones.Butte[] towers;
        public static int ChunksWide => (Columns+Chunk-1)/Chunk;
        public static int ChunksDeep => (Rows+Chunk-1)/Chunk;

        public static void Prepare()
        {
            if(ready) return;
            lock(gate)
            {
                if(ready) return;
                for(int i=0;i<level.Length;i++) level[i]=Raw(Sites[i].x,Sites[i].z);
                var h=new float[(Columns+1)*(Rows+1)];
                Parallel.For(0,Rows+1,j => { for(int i=0;i<=Columns;i++) h[j*(Columns+1)+i]=Shape(West+i*Cell,South+j*Cell); });
                heights=h;
                Plant();
                var p=new float[MapWidth*MapHeight*4];
                Parallel.For(0,MapHeight,j =>
                {
                    for(int i=0;i<MapWidth;i++)
                    {
                        float x=West+(i+.5f)*Texel,z=South+(j+.5f)*Texel;
                        int k=(j*MapWidth+i)*4;
                        p[k]=Math.Max(-3,Math.Min(6,Bare(x,z))); p[k+1]=Lush(x,z); p[k+2]=Red(x,z); p[k+3]=Surface(x,z);
                    }
                });
                paint=p; ready=true;
            }
        }
        // Per texel: distance off the track, grass, red rock, height.
        public static float[] Paint { get { Prepare(); return paint; } }

        static float Surface(float x,float z)
        {
            float u=Math.Max(0,Math.Min(Columns-.001f,(x-West)/Cell)),v=Math.Max(0,Math.Min(Rows-.001f,(z-South)/Cell));
            int i=(int)u,j=(int)v,k=j*(Columns+1)+i;
            float fx=u-i,fz=v-j,a=heights[k],c=heights[k+Columns+2];
            return fz>fx?a+(heights[k+Columns+1]-a)*fz+(c-heights[k+Columns+1])*fx:a+(heights[k+1]-a)*fx+(c-heights[k+1])*fz;
        }

        // Banks are cut finer than the open ground. Farther out this is exactly the coarse surface, so tiles still meet.
        static float Bank(float x,float z)
        {
            float d=CreekDistance(x,z),near=1-Ease(2.9f,4.1f,d);
            foreach(var p in Pools)
            {
                float a=x-Sites[Spring].x-p.x,b=z-Sites[Spring].z-p.z;
                near=Math.Max(near,1-Ease(p.r+.7f,p.r+1.7f,(float)Math.Sqrt(a*a+b*b)));
            }
            float h=Surface(x,z);
            return near<=0?h:h+(Shape(x,z)-h)*near;
        }
        static bool Banked(float x,float z) => CreekDistance(x,z)<6.2f || Math.Abs(x-Sites[Spring].x)<9 && Math.Abs(z-Sites[Spring].z)<8;

        // How far the eye can back away before rock gets between it and the rancher.
        public static float Sight(V from,V back,float want)
        {
            // Feel a little to each side as well, so the lens never slips into the face of a cliff.
            float flat=(float)Math.Sqrt(back.X*back.X+back.Z*back.Z); if(flat<.05f) return want;
            float sx=-back.Z/flat*.34f,sz=back.X/flat*.34f;
            for(float t=.5f;t<want+.3f;t+=.3f)
            {
                float x=from.X+back.X*t,z=from.Z+back.Z*t,y=from.Y+back.Y*t-.22f;
                if(y>Rock(x,z) && y>Rock(x+sx,z+sz) && y>Rock(x-sx,z-sz)) continue;
                want=Math.Min(want,Math.Max(.7f,t-.45f)); break;
            }
            return want;
        }

        // The land itself, as drawn.
        public static float Lie(float x,float z) { Prepare(); return Banked(x,z)?Bank(x,z):Surface(x,z); }

        // Where feet and hooves stand, bridge deck and boardwalk included.
        public static float Ground(float x,float z)
        {
            Prepare();
            float h=Banked(x,z)?Bank(x,z):Surface(x,z);
            if(Math.Abs(x-Sites[Bridge].x)<8)
            {
                var (along,across)=OnBridge(x,z);
                if(Math.Abs(along)<DeckLength && Math.Abs(across)<DeckWidth+.2f) return Math.Max(h,DeckHeight(along)+.05f);
            }
            return TownDistance(x,z)<=0?DryCreek.Town.Floor(x-TownX,z-TownZ,h):h;
        }

        public enum Flora { Tree,Pine,Snag,Log,Red,Grey,Cactus,Pear,Sage,Yucca,Tufts,Reeds }
        public readonly struct Growth
        {
            public readonly Flora kind; public readonly float x,z,size,detail;
            public Growth(Flora kind,float x,float z,float size,float detail) { this.kind=kind; this.x=x; this.z=z; this.size=size; this.detail=detail; }
        }
        // What a bullet kicks up. It passes between the rails of anything open.
        public enum Stuff { Dirt, Wood, Stone, Water, Open }
        // A post when d is below zero, otherwise a box of half width w and half depth d.
        public readonly struct Block
        {
            public readonly float x,z,w,d,h; public readonly Stuff of; readonly int rock;
            // Rock counts stones from 1 and buttes from -1. Either one brings its own shape.
            public Block(float x,float z,float w,float d=-1,float h=2.4f,Stuff of=Stuff.Wood,int rock=0) { this.x=x; this.z=z; this.w=w; this.d=d; this.h=h; this.of=of; this.rock=rock; }
            public bool Hit(float a,float b)
            {
                if(rock!=0) return Top(a,b)-Surface(a,b)>(rock>0?.34f:.2f);
                a-=x; b-=z;
                return d<0?a*a+b*b<w*w:Math.Abs(a)<w && Math.Abs(b)<d;
            }
            public bool Natural => rock!=0;
            // Trunks, posts and pillars. Nobody stands on top of one.
            public bool Pole => rock==0 && d<0 && of==Stuff.Wood && h>1.2f;
            public float Top(float a,float b) => rock>0?rocks[rock-1].Top(a,b):rock<0?towers[-1-rock].Top(a,b):Hit(a,b)?Surface(x,z)+h:float.MinValue;
        }
        const float Bin=5;
        const int BinsWide=110,BinsDeep=54;

        static void Solid(Block b)
        {
            float d=b.d<0?b.w:b.d;
            int x0=(int)((b.x-b.w-West)/Bin),x1=(int)((b.x+b.w-West)/Bin),z0=(int)((b.z-d-South)/Bin),z1=(int)((b.z+d-South)/Bin);
            for(int j=Math.Max(0,z0);j<=Math.Min(BinsDeep-1,z1);j++)
            for(int i=Math.Max(0,x0);i<=Math.Min(BinsWide-1,x1);i++) (blocks[j*BinsWide+i]??=new()).Add(b);
        }

        // Clear of the ranch, the creek, roads, rock towers, places and town.
        public static bool Free(float x,float z,float margin)
        {
            if(Math.Abs(x)<31.6f+margin && z>-37.4f-margin && z<13.2f+margin*.4f) return false;
            if(TownDistance(x,z)<1+margin || CreekDistance(x,z)<2.6f+margin*.4f || RoadDistance(x,z)<1.7f+margin || RailDistance(x)<4.9f+margin || TrailDistance(x,z)<.8f+margin) return false;
            foreach(var b in Buttes) if((b.x-x)*(b.x-x)+(b.z-z)*(b.z-z)<(b.r*1.45f+margin)*(b.r*1.45f+margin)) return false;
            foreach(var s in Sites) if((s.x-x)*(s.x-x)+(s.z-z)*(s.z-z)<(s.clear+margin)*(s.clear+margin)) return false;
            foreach(var s in Signs) if(Math.Abs(s.x-x)<1+margin && z<s.z+.6f && z>s.z-3-margin) return false;
            bool Near(float a,float b,float r) => (a-x)*(a-x)+(b-z)*(b-z)<r*r;
            return !Near(-9.5f,-41.4f,2.8f) && !Near(6.3f,-39.6f,1.2f);
        }

        static readonly Func<float,float,float> lie=(x,z) => Banked(x,z)?Bank(x,z):Surface(x,z);
        static void Loose(Stones.Set s)
        {
            rocks.Add(s); float h=s.y+s.h*.8f-Surface(s.x,s.z);
            if(h>.24f) Solid(new(s.x,s.z,s.Wide,-1,h,Stuff.Stone,rocks.Count));
        }
        // The stones at one spot are worked out the same way for drawing and for walking.
        static Stones.Set[] Pile(Growth g)
        {
            var all=Stones.Pile(g.x,g.z,Math.Min(g.size,Room(g.x,g.z)/1.5f),g.kind==Flora.Red,lie);
            return Array.FindAll(all,s => s.x==g.x && s.z==g.z || Room(s.x,s.z)>s.Wide+.1f && Free(s.x,s.z,.1f));
        }
        // How big a stone can be before it is in somebody's way.
        static float Room(float x,float z) => Math.Max(.3f,Math.Min(Math.Min(RoadDistance(x,z)-1.5f,TrailDistance(x,z)-.95f),Math.Min(RanchDistance(x,z)+1.4f,Math.Min(TownDistance(x,z)+.6f,RailDistance(x)-4))));
        static Stones.Set[] Fallen(int i) => towers[i].Fallen(lie,(x,z) => CreekDistance(x,z)>3 && RoadDistance(x,z)>2.6f && TrailDistance(x,z)>1.9f && RailDistance(x)>4.5f && !(TownDistance(x,z)<3));

        static void Plant()
        {
            rocks=new(); towers=new Stones.Butte[Buttes.Length];
            for(int i=0;i<Buttes.Length;i++) { var b=Buttes[i]; towers[i]=new Stones.Butte(b.x,b.z,b.r,b.h,i,Surface(b.x,b.z)-.6f); }
            growth=new List<Growth>[ChunksWide*ChunksDeep];
            for(int i=0;i<growth.Length;i++) growth[i]=new();
            blocks=new List<Block>[BinsWide*BinsDeep];
            const float gap=2.62f;
            const int across=197,deep=92;
            var rows=new List<Growth>[deep];
            Parallel.For(0,deep,j =>
            {
                var row=rows[j]=new();
                for(int i=0;i<across;i++)
                {
                    float Roll(int seed) => RanchLand.Noise(i+400,j+400,seed);
                    float x=-82+i*gap+(Roll(62)-.5f)*2.5f,z=-112+j*gap+(Roll(63)-.5f)*2.5f;
                    if(!Free(x,z,.9f)) continue;
                    float clump=Drift(x*.12f,z*.12f,64),pick=Roll(65),size=Roll(66),wander=(Drift(x*.13f,z*.13f,61)-.5f)*14;
                    float creek=CreekDistance(x,z),trail=Math.Min(RoadDistance(x,z),TrailDistance(x,z)),edge=Beyond(x,z,MinX,MaxX,MinZ,MaxZ);
                    bool red=Red(x,z)>.45f+wander*.02f,near=creek<9 || z>8 && x<60;
                    bool woods=!red && (x<-32-Math.Max(0,-wander) || z>50+wander),bank=!red && !woods && near;
                    // Fewer leaves where nobody gets close.
                    float detail=RanchDistance(x,z)<9?.9f:edge>0?.3f:trail<14?.9f:.6f;
                    if(creek<6 && pick<.42f && !red) { row.Add(new(Flora.Reeds,x,z,1,1)); continue; }
                    if(edge>4 && (i+j)%2!=0) continue;
                    if((i+j)%2==0 && Free(x,z,1.5f) && clump>(red?.88f:woods?.44f:bank?.52f:.68f))
                    {
                        float h=.85f+size*1.05f;
                        row.Add(pick<(woods?.56f:bank?.28f:.40f)?new(Flora.Pine,x,z,h*1.05f,detail):pick>.95f?new(Flora.Snag,x,z,h,1):new(Flora.Tree,x,z,h,detail));
                        continue;
                    }
                    if(red)
                    {
                        if(clump>.52f && pick<.55f) row.Add(new(Flora.Red,x,z,.45f+size*size*1.7f,1));
                        else if(pick<.08f) row.Add(new(Flora.Cactus,x,z,.7f+size*1.1f,1));
                        else if(pick<.20f) row.Add(new(Flora.Pear,x,z,.6f+size*.8f,1));
                        else if(pick<.36f) row.Add(new(Flora.Sage,x,z,.7f+size*.7f,1));
                        else if(pick<.385f) row.Add(new(Flora.Snag,x,z,.7f+size*.6f,1));
                        else if(pick<.46f) row.Add(new(Flora.Yucca,x,z,.6f+size*.6f,1));
                        else if(pick<.64f) row.Add(new(Flora.Red,x,z,.2f+size*.4f,1));
                        continue;
                    }
                    bool plains=!woods && !bank;
                    if(pick<.045f) row.Add(new(Flora.Grey,x,z,.35f+size*1.1f,1));
                    else if(pick<.08f && plains) row.Add(new(Flora.Pear,x,z,.6f+size*.6f,1));
                    else if(pick<.095f && plains) row.Add(new(Flora.Cactus,x,z,.7f+size*.7f,1));
                    else if(pick<.23f) row.Add(new(Flora.Sage,x,z,.6f+size*.8f,1));
                    else if(pick<.26f && woods) row.Add(new(Flora.Log,x,z,size*6.2f,1));
                    else if(pick<.72f && Lush(x,z)>.3f) row.Add(new(Flora.Tufts,x,z,1,1));
                }
            });
            foreach(var row in rows) foreach(var g in row)
            {
                int cx=(int)((g.x-West)/(Cell*Chunk)),cz=(int)((g.z-South)/(Cell*Chunk));
                growth[cz*ChunksWide+cx].Add(g);
                switch(g.kind)
                {
                    case Flora.Tree: Solid(new(g.x,g.z,.16f+.24f*g.size,-1,2.6f*g.size)); break;
                    case Flora.Pine: case Flora.Snag: Solid(new(g.x,g.z,.16f+.16f*g.size,-1,(g.kind==Flora.Pine?3.2f:1.9f)*g.size)); break;
                    case Flora.Cactus: Solid(new(g.x,g.z,.32f,-1,1.85f*g.size)); break;
                    case Flora.Log: foreach(float t in new[]{-1f,-.5f,0,.5f,1}) Solid(new(g.x+t*(float)Math.Cos(g.size),g.z+t*(float)Math.Sin(g.size),.32f,-1,.40f)); break;
                    case Flora.Red: case Flora.Grey: foreach(var s in Pile(g)) Loose(s); break;
                }
            }
            for(int i=0;i<Buttes.Length;i++)
            {
                Solid(new(Buttes[i].x,Buttes[i].z,towers[i].Reach,-1,Buttes[i].h,Stuff.Stone,-1-i));
                foreach(var s in Fallen(i)) Loose(s);
            }
            for(int i=0;i<Sites.Length;i++) foreach(var b in Landmarks.Solids(i)) Solid(new(Sites[i].x+b.x,Sites[i].z+b.z,b.w,b.d,b.h,b.of));
            foreach(var b in DryCreek.Town.Solids()) Solid(new(TownX+b.x,TownZ+b.z,b.w,b.d,b.h,b.of));
            foreach(var s in Signs) Solid(new(s.x,s.z,.3f,.3f));
            // Ranch fences, with a gate east onto the road and another south onto the range.
            Solid(new(30.64f,-19.4f,.4f,17.55f,1,Stuff.Open)); Solid(new(30.64f,4.95f,.4f,3.1f,1,Stuff.Open)); Solid(new(-30.64f,-14.3f,.4f,22.6f,1,Stuff.Open));
            foreach(int s in new[]{-1,1}) Solid(new(s*16.4f,-36.64f,14.6f,.4f,1,Stuff.Open));
            Solid(new(-9.5f,-41.4f,1.4f,.8f));
            foreach(var e in new[]{MinX+1.2f,MaxX-1.6f}) Solid(new(e,Road(e),.5f,2.3f));
        }

        static List<Block> Nearby(float x,float z) => x<=West || z<=South || x>=East || z>=North?null:blocks[(int)((z-South)/Bin)*BinsWide+(int)((x-West)/Bin)];
        // Out here you can stand on anything you can get on top of. This is the height of whatever is highest at a point.
        public const float Sheer=1000;
        public static float Rise(float x,float z)
        {
            float top=Ground(x,z); if(!Inside(x,z)) return Sheer;
            var bin=Nearby(x,z); if(bin!=null) foreach(var b in bin) if(b.of!=Stuff.Open) top=Math.Max(top,b.Pole && b.Hit(x,z)?Sheer:b.Top(x,z));
            return top;
        }
        // The same for the land and bare rock alone.
        public static float Rock(float x,float z)
        {
            float top=Ground(x,z); var bin=Nearby(x,z);
            if(bin!=null) foreach(var b in bin) if(b.Natural) top=Math.Max(top,b.Top(x,z));
            return top;
        }
        // Rails and pickets: too thin to stand on, but a good jump clears them.
        public static bool Railed(float x,float z)
        {
            if(Rails(x,z)) return true;
            var bin=Nearby(x,z); if(bin!=null) foreach(var b in bin) if(b.of==Stuff.Open && b.Hit(x,z)) return true;
            return false;
        }
        static bool Rails(float x,float z)
        {
            if(Math.Abs(x-Sites[Bridge].x)>=8) return false;
            var (along,across)=OnBridge(x,z);
            return Math.Abs(along)<DeckLength && Math.Abs(Math.Abs(across)-DeckWidth)<.17f;
        }

        // True where nothing can stand. The yard, crops and buildings of the ranch are checked by the game.
        // Clearance is how high above the ground a leaping horse has its feet.
        public static bool Blocked(float x,float z,float clearance=0)
        {
            Prepare();
            if(!Inside(x,z)) return true;
            if(Rails(x,z)) return true;
            var bin=Nearby(x,z);
            if(bin!=null) foreach(var b in bin) if(b.Hit(x,z) && !(clearance>.3f && !b.Pole && b.Top(x,z)-Surface(x,z)<clearance)) return true;
            return false;
        }

        // Whether a point in the air is inside something solid. Rocks round off toward the top.
        public static bool Struck(float x,float y,float z,out Stuff of)
        {
            Prepare(); of=default;
            if(x<=West || z<=South || x>=East || z>=North) return true;
            var bin=blocks[(int)((z-South)/Bin)*BinsWide+(int)((x-West)/Bin)];
            if(bin!=null) foreach(var b in bin)
            {
                if(b.of==Stuff.Open) continue;
                if(b.Natural) { if(y<b.Top(x,z)) { of=b.of; return true; } continue; }
                if(!b.Hit(x,z)) continue;
                float up=(y-Surface(b.x,b.z))/b.h;
                if(up>=1) continue;
                float dx=x-b.x,dz=z-b.z;
                if(up>0 && b.of==Stuff.Stone && b.d<0 && b.h<3.5f && dx*dx+dz*dz>b.w*b.w*(1-up*up)) continue;
                of=b.of; return true;
            }
            return false;
        }

        // The nearest place to stand, looking outward in rings.
        public static (float x,float z) Open(float x,float z,Func<float,float,bool> closed=null)
        {
            closed??=(a,b) => Blocked(a,b);
            for(float r=0;r<60;r+=.5f)
                for(int i=0,n=Math.Max(1,(int)(r*8));i<n;i++)
                {
                    float a=x+r*(float)Math.Sin(i*6.283185f/n),b=z-r*(float)Math.Cos(i*6.283185f/n);
                    if(!closed(a,b) && !closed(a+.3f,b) && !closed(a-.3f,b) && !closed(a,b+.3f) && !closed(a,b-.3f)) return (a,b);
                }
            return (0,0);
        }

        // Everything wild, for the checks.
        public static IEnumerable<Growth> Wild { get { Prepare(); foreach(var list in growth) foreach(var g in list) yield return g; } }

        // The very top of a tree or a cactus, where a bird would sit.
        public static V Top(Growth g)
        {
            float reach=.1f+.22f*g.size,under=Math.Min(Lie(g.x,g.z),Math.Min(Math.Min(Lie(g.x-reach,g.z),Lie(g.x+reach,g.z)),Math.Min(Lie(g.x,g.z-reach),Lie(g.x,g.z+reach))));
            return P(g.x,under-.03f,g.z)+Foliage.Crown(g.kind,g.x,g.z,g.size,g.detail);
        }
        // Far is the version seen from a long way off: the same shapes with a fraction of the detail.
        public static void Stand(Model m,Growth g,bool far=false)
        {
            if(far && (g.kind is Flora.Tufts or Flora.Reeds or Flora.Yucca)) return;
            // A trunk stands on the lowest ground under it. Low growth and loose stones follow the slope.
            if(g.kind is Flora.Red or Flora.Grey) { foreach(var stone in Pile(g)) { float size=Math.Max(stone.w,stone.h); if(!far) Stones.Draw(m,stone); else if(size>.22f) Stones.Draw(m,stone,size>1.3f?2:size>.5f?1:0); } return; }
            bool stiff=g.kind<=Flora.Snag || g.kind==Flora.Cactus;
            float under=Lie(g.x,g.z),reach=.1f+.22f*g.size; int first=m.points.Count;
            if(stiff) under=Math.Min(under,Math.Min(Math.Min(Lie(g.x-reach,g.z),Lie(g.x+reach,g.z)),Math.Min(Lie(g.x,g.z-reach),Lie(g.x,g.z+reach))));
            m.offset=P(0,under-.03f,0);
            float x=g.x,z=g.z,s=g.size;
            switch(g.kind)
            {
                case Flora.Tree: Frontier.Tree(m,x,z,s,far?.1f:g.detail); break;
                case Flora.Pine: Outskirts.Pine(m,x,z,s,far?.1f:g.detail); break;
                case Flora.Snag: Outskirts.Snag(m,x,z,s); break;
                case Flora.Log: Outskirts.Log(m,x,z,s); break;
                case Flora.Cactus: Foliage.Cactus(m,x,z,s,far); break;
                case Flora.Pear: Foliage.Prickly(m,x,z,s,far); break;
                case Flora.Sage: Foliage.Brush(m,x,z,s,far); break;
                case Flora.Yucca: Outskirts.Yucca(m,x,z,s); break;
                case Flora.Tufts: Outskirts.Tufts(m,x,z,x<-30 || z>40?0x6f8234:0x9a8d3f); break;
                case Flora.Reeds: Outskirts.Reeds(m,x,z); break;
            }
            m.offset=default;
            if(stiff) return;
            for(int i=first;i<m.points.Count;i++) { var v=m.points[i]; m.points[i]=P(v.X,v.Y+Lie(v.X,v.Z)-under,v.Z); }
        }
        public static void Tower(Model m,int i,bool far=false)
        {
            towers[i].Draw(m,lie,far); foreach(var s in Fallen(i)) if(!far || s.w>.35f) Stones.Draw(m,s,far?1:-1);
        }

        // One tile of country: the ground and everything that grows on it.
        public static Model Tile(int cx,int cz,bool far=false)
        {
            Prepare();
            var m=new Model();
            const int wide=Columns+1;
            V Point(int i,int j) => P(West+i*Cell,heights[j*wide+i],South+j*Cell);
            V Up(int i,int j)
            {
                int l=Math.Max(0,i-1),r=Math.Min(Columns,i+1),d=Math.Max(0,j-1),u=Math.Min(Rows,j+1);
                return V.Normalize(P((heights[j*wide+l]-heights[j*wide+r])/((r-l)*Cell),1,(heights[d*wide+i]-heights[u*wide+i])/((u-d)*Cell)));
            }
            const int sand=0xdba161;
            for(int j=cz*Chunk;j<Math.Min(Rows,(cz+1)*Chunk);j++)
            for(int i=cx*Chunk;i<Math.Min(Columns,(cx+1)*Chunk);i++)
            {
                // The level ranch has its own ground.
                if(i>=54 && i<106 && j>=74 && j<110) continue;
                float left=West+i*Cell,low=South+j*Cell;
                if(Banked(left+Cell/2,low+Cell/2))
                {
                    const int fine=4; const float step=Cell/fine;
                    V Spot(int u,int v) => P(left+u*step,Bank(left+u*step,low+v*step),low+v*step);
                    V Lean(V p) => V.Normalize(P(Bank(p.X-.3f,p.Z)-Bank(p.X+.3f,p.Z),.6f,Bank(p.X,p.Z-.3f)-Bank(p.X,p.Z+.3f)));
                    var at=new V[(fine+1)*(fine+1)]; var lean=new V[at.Length];
                    for(int k=0;k<at.Length;k++) { at[k]=Spot(k%(fine+1),k/(fine+1)); lean[k]=Lean(at[k]); }
                    for(int v=0;v<fine;v++) for(int u=0;u<fine;u++)
                    {
                        int k=v*(fine+1)+u,k2=k+fine+1;
                        m.Land(at[k],at[k2],at[k2+1],lean[k],lean[k2],lean[k2+1],sand); m.Land(at[k],at[k2+1],at[k+1],lean[k],lean[k2+1],lean[k+1],sand);
                    }
                    continue;
                }
                V a=Point(i,j),b=Point(i,j+1),c=Point(i+1,j+1),d=Point(i+1,j),up=Up(i,j),over=Up(i+1,j+1);
                m.Land(a,b,c,up,Up(i,j+1),over,sand);
                m.Land(a,c,d,up,over,Up(i+1,j),sand);
            }
            foreach(var g in growth[cz*ChunksWide+cx]) Stand(m,g,far);
            m.offset=default;
            for(int i=0;i<Buttes.Length;i++)
            {
                var b=Buttes[i];
                if((int)((b.x-West)/(Cell*Chunk))==cx && (int)((b.z-South)/(Cell*Chunk))==cz) Tower(m,i,far);
            }
            m.offset=default;
            return m;
        }

        public static Model Water()
        {
            var m=new Model();
            const float level=-.19f,half=2.7f;
            const int color=0x359999;
            V Edge(int i,int side)
            {
                float x=West+i,slope=CreekLine(x+.5f)-CreekLine(x-.5f),l=(float)Math.Sqrt(1+slope*slope);
                return P(x-slope/l*half*side,level,CreekLine(x)+half*side/l);
            }
            for(int i=0;i<(int)(East-West);i++) m.Quad(Edge(i,-1),Edge(i,1),Edge(i+1,1),Edge(i+1,-1),color);
            var spring=Sites[Spring];
            float y=Ground(spring.x,spring.z-5)-.17f;
            foreach(var p in Pools)
                for(int i=0;i<28;i++)
                {
                    V Rim(int k) => P(spring.x+p.x+p.r*1.05f*(float)Math.Cos(k*Math.PI/14),y,spring.z+p.z+p.r*1.05f*(float)Math.Sin(k*Math.PI/14));
                    m.Tri(P(spring.x+p.x,y,spring.z+p.z),Rim(i+1),Rim(i),0x4fb0a0);
                }
            return m;
        }

        public static int SiteAt(float x,float z,float extra=0)
        {
            for(int i=0;i<Sites.Length;i++)
            {
                var s=Sites[i];
                if((s.x-x)*(s.x-x)+(s.z-z)*(s.z-z)<(s.reach+extra)*(s.reach+extra)) return i;
            }
            return -1;
        }

        public static string Area(float x,float z)
        {
            if(Ranch(x,z)) return RanchLand.Area(x,z);
            if(TownDistance(x,z)<4) return "Dry Creek";
            if(RailDistance(x)<4) return "The Railroad";
            if(RoadDistance(x,z)<4) return x<-30?"West Road":"Town Road";
            if(CreekDistance(x,z)<8) return "Creek Bottoms";
            if(x<-30) return "West Woods";
            if(Red(x,z)>.5f) return x<100?"Red Rock Flats":"The Breaks";
            return z>46?"Pine Hills":z<-30?"South Range":x<60?"North Bank":"Long Meadow";
        }
    }
}
