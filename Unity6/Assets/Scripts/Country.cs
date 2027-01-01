using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Everything outdoors is one map. The ranch sits at the origin, so its grid never moves, and Main Street
    // is a long ride east. The country is far wider than its places, so there is room to add more of them. Terrain, growth, collisions and the painted ground all come from the functions here.
    public static class Country
    {
        // What is drawn, and the smaller part that can be walked.
        public const float West=-160,South=-225,East=840,North=245,Cell=1.25f;
        public const int Columns=800,Rows=376,Chunk=32;
        public const float MinX=-124,MaxX=782,MinZ=-186,MaxZ=202;
        public const float TownX=600,TownZ=48;

        public sealed class Site
        {
            public readonly string name;
            public readonly float x,z,reach,clear;
            public Site(string name,float x,float z,float reach,float clear) { this.name=name; this.x=x; this.z=z; this.reach=reach; this.clear=clear; }
        }

        // The order is part of the save format. Append new places at the end.
        public const int Arch=0,Bridge=1,Homestead=2,Station=3,Camp=4,Mine=5,Lookout=6,Spring=7,Mission=8,BootHill=9,Coach=10,Flats=11,Roost=12,Lode=13;
        static readonly Func<float,float> road=Road,creek=CreekLine;
        static readonly float crossing=Crossing();
        public static readonly Site[] Sites={
            new("Red Arch",124,-72,11,6), new("Plank Bridge",crossing,Road(crossing),9,5.5f), new("Harlan Place",144,92,13,9.2f),
            new("Halfway Station",320,Road(320)+8,11,7), new("Prospector's Camp",304,CreekLine(304)+9.5f,11,6.5f), new("Lucky Strike Mine",370,-152,12,6),
            new("Lookout Hill",480,-68,9,3.5f), new("Hot Spring",356,144,12,8), new("Old Mission",236,148,14,8.5f),
            new("Boot Hill",508,156,12,8), new("Wrecked Stage",428,72,10,5),
            new("Silver Flats",292,58,17,13), new("Rattler Roost",742,-50,17,13), new("Hollow Hill Mine",430,-38,23,20)};

        // Side paths, as x, z pairs.
        public static readonly float[][] Trails={
            new[]{90,Road(90),113,-20,115,-46,110,-62,119,-71.4f}, new float[]{0,RanchLand.South,10,-86,37,-102,68,-99,96,-90,117,-77}, new[]{98,Road(98),108,14,113,34,125,53,137.4f,84},
            new[]{262,Road(262),252,60,247,82,237,102,240,122,236,139}, new[]{334,Road(334),339,48,346,72,340,95,346,118,352,136}, new[]{280,Road(280),293,-18,286,-46,297,-72,302,CreekLine(304)+16},
            new[]{304,CreekLine(304)+8.5f,313,-116,327,-122,343,-134,366,-151}, new[]{444,Road(444),462,-6,468,-34,480,-60}, new[]{486,Road(486),483,84,496,108,491,128,506,145},
            new[]{412,Road(412),425,44,428,64}, new[]{286,Road(286),289,28,292,43,292,57}, new[]{728,Road(728),733,24,741,2,739,-20,742.4f,-36}, new[]{422,Road(422),427,6,430,-6,430,-16},
            // Two that only join one place to another, for anybody in no hurry.
            new float[]{240,156,263,147,293,144,322,150,346,152}, new float[]{430,79,447,103,468,116,482,137,502,149}};

        // Ground kept free of rock towers for places still to come: x, z, radius.
        public static readonly (float x,float z,float r)[] Reserved={(-62,160,28),(-74,52,28),(-20,-116,28),(178,142,28),(616,-80,26)};

        // Red rock with names of its own on the way to town, by hand, and then everything farther off. x, z, radius, height.
        public static readonly (float x,float z,float r,float h)[] Buttes=Raise(new (float x,float z,float r,float h)[]{
            (82,-22.4f,5.4f,9.1f),(97.4f,-45.6f,7.4f,10.4f),(79.8f,-37.2f,1.4f,7.2f),(85.6f,-68.8f,4.6f,5.7f),(144,-47.4f,6.1f,13),(94.4f,48,5.9f,9.1f),(77.2f,49.4f,2f,4.3f),(-43.4f,106.8f,13.5f,11.1f),(13,130.2f,18.9f,16.9f),(54.8f,93.6f,8.1f,8.3f),
            (71.2f,124.4f,3.1f,13.2f),(-93,105.8f,12.2f,9.8f),(-110.6f,75.2f,8.1f,14.3f),(27.8f,86.6f,3f,3.7f),(-122.4f,-32,9.5f,11.7f),(-112,-84.6f,9.5f,7.8f),(-113.6f,40.8f,6.8f,10.4f),(-63.8f,-153.8f,16.2f,9.1f),(18.6f,-158.4f,16.2f,10.4f),(87,-141.6f,10.8f,9.1f),
            (46.8f,-124.2f,4.1f,4.7f),(173.2f,-90.8f,9.5f,13),(149,-119.4f,4.1f,11.7f),(215.4f,-120,12.2f,16.9f),(261.8f,-148.6f,8.1f,10.4f),(285.6f,-133.2f,4.1f,13),(316,-169.8f,10.8f,15.6f),(380.5f,-153,6.5f,14),(422.2f,-165.6f,10.8f,13),(448.6f,-142.2f,4.1f,10.4f),
            (507,-158.8f,10.8f,15.6f),(550.8f,-147.4f,5.4f,11.7f),(601.2f,-164,13.5f,18.2f),(657,-92.6f,9.5f,14.3f),(651.4f,-69.2f,5.4f,9.1f),(537.8f,-55.8f,4.1f,6.5f),(577.6f,-62.4f,8.1f,10.4f),(396,-77.6f,5.4f,9.1f),(354.4f,-42.2f,2.8f,8.4f),(230.2f,-66.8f,4.1f,6.5f),
            (184.6f,72.6f,8.1f,11.7f),(199,184,10.8f,11.7f),(114.8f,143.4f,9.5f,11.7f),(281.2f,102.8f,4.6f,7.8f),(293,174.2f,12.2f,13),(409.4f,165.6f,10.8f,11.7f),(393.8f,106.4f,4.1f,6.5f),(461.6f,133.8f,6.8f,9.8f),(452,185.2f,9.5f,14.3f),(586.4f,172.6f,12.2f,15.6f),
            (650.2f,164,9.5f,11.7f),(674,150,4.1f,10.4f),(769,-81.2f,6.8f,10.4f),(770.8f,162.2f,8.1f,13),(809.2f,-14.4f,8.1f,11.7f),(817,90.4f,10.8f,14.3f),(803.4f,145.8f,6.8f,10.4f),(811.8f,-66.8f,8.1f,13),(671,-155.4f,8.1f,11.7f)});

        // Fills the empty quarters with towers of their own, well back from anything built or walked.
        static (float x,float z,float r,float h)[] Raise((float x,float z,float r,float h)[] known)
        {
            var all=new List<(float x,float z,float r,float h)>(known);
            for(int j=0;j<10;j++) for(int i=0;i<22;i++)
            {
                float N(int seed) => RanchLand.Noise(i+70,j+70,seed);
                if(N(701)>.62f) continue;
                float x=-138+i*43+N(702)*34,z=-200+j*43+N(703)*34,size=N(704),r=2.4f+10.5f*size*size,h=4+r*(.7f+.55f*N(705)),room=r*1.5f;
                if(RanchDistance(x,z)<room+26 || TownDistance(x,z)<room+16 || RoadDistance(x,z)<room+14 || CreekDistance(x,z)<room+9 || TrailDistance(x,z)<room+9 || RailDistance(x)<room+12) continue;
                bool Near(float a,float b,float reach) => (a-x)*(a-x)+(b-z)*(b-z)<reach*reach;
                bool clear=true;
                foreach(var s in Sites) clear&=!Near(s.x,s.z,s.reach+room+8);
                foreach(var p in Reserved) clear&=!Near(p.x,p.z,p.r+r);
                foreach(var b in all) clear&=!Near(b.x,b.z,b.r*1.3f+room+3);
                if(clear) all.Add((x,z,r,h));
            }
            return all.ToArray();
        }

        public static readonly (float x,float z,int heading,string text)[] Signs={
            (RanchLand.Edge+6,1.9f,1,"East    /    Dry Creek, 4 miles        South    /    Red Arch"),
            (94.5f,Road(94.5f)+2.6f,0,"North    /    Harlan place, over the ford"),
            (258,Road(258)+2.6f,0,"North    /    Old mission        South    /    Panning camp"),
            (290,Road(290)+2.7f,0,"North    /    Silver Flats. Nobody left."),
            (416,Road(416)+2.6f,0,"South    /    Hollow Hill Mine. Shut."),
            (439,Road(439)+2.6f,1,"East    /    Dry Creek, 1 mile        South    /    Lookout Hill"),
            (481,Road(481)+2.7f,0,"North    /    Boot Hill. Mind your step.")};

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
        public static float Road(float x) => TownZ*Ease(330,515,x)-19*(float)Math.Sin((x-62)*.0235f)*Ease(58,130,x)*(1-Ease(468,522,x))+4*(float)Math.Sin(x*.057f)*Ease(110,160,x)*(1-Ease(470,515,x));
        public static float CreekLine(float x) => 10.5f-130*Ease(96,360,x)+6*(float)Math.Sin(x*.037f)*Ease(66,120,x);
        static float Off(Func<float,float> line,float x,float z)
        {
            float slope=line(x+.5f)-line(x-.5f);
            return Math.Abs(z-line(x))/(float)Math.Sqrt(1+slope*slope);
        }
        public static float RoadDistance(float x,float z) => Off(road,x,z);
        public static float CreekDistance(float x,float z) => Off(creek,x,z);
        static float Crossing()
        {
            float a=120,b=210;
            for(int i=0;i<40;i++) { float mid=(a+b)/2; if(Road(mid)<CreekLine(mid)) a=mid; else b=mid; }
            return a;
        }

        static float Beyond(float x,float z,float west,float east,float south,float north)
        {
            float a=Math.Max(0,Math.Max(west-x,x-east)),b=Math.Max(0,Math.Max(south-z,z-north));
            return (float)Math.Sqrt(a*a+b*b);
        }
        // Inside the ranch fences.
        public static bool Ranch(float x,float z) => Math.Abs(x)<RanchLand.Fence+.06f && z>RanchLand.Gate-.06f && z<8.6f;
        public static float RanchDistance(float x,float z) => Beyond(x,z,-RanchLand.Edge-2.5f,RanchLand.Edge+2.5f,RanchLand.South-1.5f,13.6f);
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
            // Long swells you climb for a while before you see what is over them.
            float swell=Ease(.32f,.86f,Drift(x*.0115f+30,z*.0115f+30,58))*Ease(4,64,RanchDistance(x,z))*Ease(4,52,TownDistance(x,z))*Ease(5,54,CreekDistance(x,z))*Ease(5,48,RailDistance(x));
            h+=9.5f*swell;
            float a=(x-Sites[Lookout].x)/40,b=(z-Sites[Lookout].z)/40,t=Math.Max(0,1-a*a-b*b);
            return h+12.5f*t*t*Ease(0,9,TownDistance(x,z));
        }
        // The creek runs wide and narrow, shallow over riffles and deeper in the pools. It is steady under the bridge.
        public const float CreekTop=-.19f;
        public const int CreekWater=0x359999,PondWater=0x80a040,HotWater=0xf0b0a0;
        public static float SpringTop => Ground(Sites[Spring].x,Sites[Spring].z-5)-.17f;
        static float Steady(float x) => Ease(5,13,Math.Abs(x-Sites[Bridge].x));
        static float Wander(float x,float z)
        {
            float s=z>CreekLine(x)?2.1f:5.3f,near=RanchDistance(x,0)<=0?.55f:1;
            return ((float)Math.Sin(x*.23f+s)*.20f+(float)Math.Sin(x*.61f+s*3)*.15f+(float)Math.Sin(x*1.37f+s*7)*.08f)*Steady(x)*near;
        }
        static float Bed(float x) => .62f+(.11f*(float)Math.Sin(x*.17f+1)+.06f*(float)Math.Sin(x*.47f+2))*Steady(x);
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
            if(creek<3) { float w=Wander(x,z); h-=Bed(x)*(1-Ease(1.1f+w*.6f,2.25f+w,creek)); }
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
            float near=Ramp(50,74,x)*(1-Ramp(150,206,x))*(1-.8f*Ramp(52,92,z));
            float breaks=Ramp(-10,-58,z)*Ramp(198,262,x)*(1-.85f*Ramp(560,640,x));
            // Stray outcrops of it turn up well away from the main body.
            float stray=x<-RanchLand.Edge-6 || x>150?.9f*Ramp(.70f,.84f,Drift(x*.021f+7,z*.021f+7,59))*Ramp(20,44,RanchDistance(x,z))*Ramp(8,30,TownDistance(x,z)):0;
            return Math.Max(Math.Max(near,breaks),stray)*Ramp(3,14,x>100?CreekDistance(x,z):99);
        }
        public static float Lush(float x,float z)
        {
            float creek=CreekDistance(x,z);
            float home=(1-Ramp(120,200,x))*Math.Max(Ease(6,17,-x),Ease(9,28,-z));
            float bank=Ease(12.6f,16,z)*.8f*(1-Ramp(110,180,x));
            float meadow=.85f*Ease(186,250,x)*(1-Ease(470,535,x))*Ease(-30,12,z)*(.35f+.85f*Drift(x*.028f,z*.028f,55));
            float woods=.85f*Ease(74,116,z)*(.6f+.5f*Drift(x*.02f,z*.02f,56));
            float lush=Math.Max(Math.Max(home,bank),Math.Max(Math.Max(meadow,woods),1-Ease(4,17,creek)));
            float town=TownDistance(x,z);
            // Yards behind the buildings keep some grass.
            float yard=town>0?0:.62f*Ease(1,5,DryCreek.Town.Street(x-TownX,z-TownZ))*Ease(22,34,Math.Abs(z-TownZ))*(.5f+Drift(x*.21f,z*.21f,57));
            return Math.Max(Math.Min(1,lush)*Ease(0,16,town),Math.Min(.8f,yard));
        }

        // Distance outside the nearest bare track. Negative on it.
        public static float Bare(float x,float z)
        {
            float street=.95f+1.4f*(1-Ease(2,16,TownDistance(x,z)));
            float best=Math.Min(RoadDistance(x,z)-street,TrailDistance(x,z)-.6f);
            if(TownDistance(x,z)<8) best=Math.Min(best,DryCreek.Town.Street(x-TownX,z-TownZ));
            best=Math.Min(best,RailDistance(x)-1.9f);
            // Nothing grows under Hollow Hill.
            if(DryCreek.Lode.Deep(x-Sites[Lode].x,z-Sites[Lode].z)>-.2f) best=Math.Min(best,-1.5f);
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
        public const int MapWidth=1600,MapHeight=752;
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
        const int BinsWide=(int)((East-West)/Bin),BinsDeep=(int)((North-South)/Bin);

        static void Solid(Block b)
        {
            float d=b.d<0?b.w:b.d;
            int x0=(int)((b.x-b.w-West)/Bin),x1=(int)((b.x+b.w-West)/Bin),z0=(int)((b.z-d-South)/Bin),z1=(int)((b.z+d-South)/Bin);
            for(int j=Math.Max(0,z0);j<=Math.Min(BinsDeep-1,z1);j++)
            for(int i=Math.Max(0,x0);i<=Math.Min(BinsWide-1,x1);i++) (blocks[j*BinsWide+i]??=new()).Add(b);
        }

        // Left lying outside the south gate.
        public const float WagonX=-9.5f,WagonZ=RanchLand.South-5.4f,SkullX=6.3f,SkullZ=RanchLand.South-3.6f;
        // Clear of the ranch, the creek, roads, rock towers, places and town.
        public static bool Free(float x,float z,float margin)
        {
            if(Math.Abs(x)<RanchLand.Edge+1.6f+margin && z>RanchLand.South-1.4f-margin && z<13.2f+margin*.4f) return false;
            if(TownDistance(x,z)<1+margin || CreekDistance(x,z)<2.6f+margin*.4f || RoadDistance(x,z)<1.7f+margin || RailDistance(x)<4.9f+margin || TrailDistance(x,z)<.8f+margin) return false;
            foreach(var b in Buttes) if((b.x-x)*(b.x-x)+(b.z-z)*(b.z-z)<(b.r*1.45f+margin)*(b.r*1.45f+margin)) return false;
            foreach(var s in Sites) if((s.x-x)*(s.x-x)+(s.z-z)*(s.z-z)<(s.clear+margin)*(s.clear+margin)) return false;
            foreach(var s in Signs) if(Math.Abs(s.x-x)<1+margin && z<s.z+.6f && z>s.z-3-margin) return false;
            bool Near(float a,float b,float r) => (a-x)*(a-x)+(b-z)*(b-z)<r*r;
            return !Near(WagonX,WagonZ,2.8f) && !Near(SkullX,SkullZ,1.2f);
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
            const int across=(int)((East-West-36)/gap),deep=(int)((North-South-36)/gap);
            var rows=new List<Growth>[deep];
            Parallel.For(0,deep,j =>
            {
                var row=rows[j]=new();
                for(int i=0;i<across;i++)
                {
                    float Roll(int seed) => RanchLand.Noise(i+400,j+400,seed);
                    float x=West+18+i*gap+(Roll(62)-.5f)*2.5f,z=South+18+j*gap+(Roll(63)-.5f)*2.5f;
                    // Groves in some places, and long stretches of open range in others.
                    float open=Drift(x*.0155f+11,z*.0155f+11,68)-.5f;
                    if(Roll(69)<open*1.5f) continue;
                    if(!Free(x,z,.9f)) continue;
                    float clump=Drift(x*.12f,z*.12f,64),pick=Roll(65),size=Roll(66),wander=(Drift(x*.13f,z*.13f,61)-.5f)*14;
                    float creek=CreekDistance(x,z),trail=Math.Min(RoadDistance(x,z),TrailDistance(x,z)),edge=Beyond(x,z,MinX,MaxX,MinZ,MaxZ);
                    bool red=Red(x,z)>.45f+wander*.02f,near=creek<9 || z>8 && x<120;
                    bool woods=!red && (x<-RanchLand.Edge-2-Math.Max(0,-wander) || z>98+wander*2),bank=!red && !woods && near;
                    // Fewer leaves where nobody gets close.
                    float detail=RanchDistance(x,z)<9?.9f:edge>0?.3f:trail<14?.9f:.6f;
                    if(creek<6 && pick<.42f && !red) { row.Add(new(Flora.Reeds,x,z,1,1)); continue; }
                    if(edge>4 && (i+j)%2!=0) continue;
                    if((i+j)%2==0 && Free(x,z,1.5f) && clump>(red?.88f:woods?.44f:bank?.52f:.68f)+open*.36f)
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
            // Stones the creek could not move.
            for(float x=West+6;x<East-6;x+=4.1f)
            {
                float a=RanchLand.Noise((int)(x*3)+900,7,71),b=RanchLand.Noise((int)(x*3)+900,7,72),c=RanchLand.Noise((int)(x*3)+900,7,73); if(a>.55f || Steady(x)<1) continue;
                float z=CreekLine(x)+(b<.5f?-1:1)*(1.15f+c*1.1f); var g=new Growth(Flora.Grey,x,z,.45f+.65f*c*b+.25f*a,1); growth[(int)((z-South)/(Cell*Chunk))*ChunksWide+(int)((x-West)/(Cell*Chunk))].Add(g); foreach(var k in Pile(g)) Loose(k);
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
            void Fence(float x0,float x1,float z0,float z1) => Solid(new((x0+x1)/2,(z0+z1)/2,Math.Max(.4f,(x1-x0)/2),Math.Max(.4f,(z1-z0)/2),1,Stuff.Open));
            const float side=RanchLand.Fence,south=RanchLand.Gate;
            Fence(side,side,south-.3f,-1.85f); Fence(side,side,1.85f,8.05f); Fence(-side,-side,south-.3f,8.3f); Fence(-side-.3f,-1.8f,south,south); Fence(1.8f,side+.3f,south,south);
            Solid(new(WagonX,WagonZ,1.4f,.8f));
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
            if(far && !Kits.Real && (g.kind is Flora.Tufts or Flora.Reeds or Flora.Yucca)) return;
            // Real things thin themselves out with distance, so only the light tile, which is always up, holds them.
            if(Kits.Real && !far && g.kind is not (Flora.Red or Flora.Grey)) return;
            // A trunk stands on the lowest ground under it. Low growth and loose stones follow the slope.
            if(g.kind is Flora.Red or Flora.Grey) { foreach(var stone in Pile(g)) { float size=Math.Max(stone.w,stone.h); if(!far) { if(!Kits.Real || size<=.22f) Stones.Draw(m,stone); } else if(size>.22f) Stones.Draw(m,stone,size>1.3f?2:size>.5f?1:0); } return; }
            bool stiff=g.kind<=Flora.Snag || g.kind==Flora.Cactus;
            float under=Lie(g.x,g.z),reach=.1f+.22f*g.size; int first=m.points.Count,planted=m.stands?.Count??0;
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
                case Flora.Tufts: Outskirts.Tufts(m,x,z,x<-RanchLand.Edge || z>84?0x6f8234:0x9a8d3f); break;
                case Flora.Reeds: Outskirts.Reeds(m,x,z); break;
            }
            m.offset=default;
            if(stiff) return;
            for(int i=first;i<m.points.Count;i++) { var v=m.points[i]; m.points[i]=P(v.X,v.Y+Lie(v.X,v.Z)-under,v.Z); }
            for(int i=planted;m.stands!=null && i<m.stands.Count;i++) { var k=m.stands[i]; if(Kits.Low(k.kit)) m.stands[i]=new(k.kit,P(k.at.X,k.at.Y+Lie(k.at.X,k.at.Z)-under+.03f,k.at.Z),k.turn,k.size,k.tone,k.pale); }
        }
        public static void Tower(Model m,int i,bool far=false)
        {
            towers[i].Draw(m,lie,far); foreach(var s in Fallen(i)) if(far?s.w>.35f:!Kits.Real || s.w<=.35f) Stones.Draw(m,s,far?1:-1);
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
                float left=West+i*Cell,low=South+j*Cell;
                if(Math.Abs(left+Cell/2)<RanchLand.Edge+2.5f && low+Cell/2>RanchLand.South-1.5f && low+Cell/2<7.5f) continue;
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
            const float level=CreekTop,half=3.05f;
            const int color=CreekWater;
            V Edge(int i,int side)
            {
                float x=West+i,slope=CreekLine(x+.5f)-CreekLine(x-.5f),l=(float)Math.Sqrt(1+slope*slope);
                return P(x-slope/l*half*side,level,CreekLine(x)+half*side/l);
            }
            for(int i=0;i<(int)(East-West);i++) m.Quad(Edge(i,-1),Edge(i,1),Edge(i+1,1),Edge(i+1,-1),color);
            var spring=Sites[Spring];
            float y=SpringTop;
            foreach(var p in Pools)
                for(int i=0;i<28;i++)
                {
                    V Rim(int k) => P(spring.x+p.x+p.r*1.14f*(float)Math.Cos(k*Math.PI/14),y,spring.z+p.z+p.r*1.14f*(float)Math.Sin(k*Math.PI/14));
                    m.Tri(P(spring.x+p.x,y,spring.z+p.z),Rim(i+1),Rim(i),HotWater);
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
            if(RoadDistance(x,z)<4) return x<-RanchLand.Edge?"West Road":"Town Road";
            if(CreekDistance(x,z)<8) return "Creek Bottoms";
            if(x<-RanchLand.Edge) return "West Woods";
            if(Red(x,z)>.5f) return x<200?"Red Rock Flats":"The Breaks";
            if(x>TownX+DryCreek.Town.Rail) return "Eastern Plains";
            return z>92?"Pine Hills":z<-62?"South Range":x<120?"North Bank":"Long Meadow";
        }
    }
}
