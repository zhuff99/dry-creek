using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // The insides of every building in town that isn't one of the three shops with something to sell.
    public static partial class Rooms
    {
        public sealed class Room
        {
            public readonly Model model; public Room(Model m=null) { model=m??new(); } public readonly List<Country.Block> solids=new();
            // Where people sit, work, sleep and stand: x, z, heading, and how high the seat or bed is.
            public readonly List<(float x,float z,int heading,float up)> seats=new(),work=new(),beds=new(),stand=new(); public readonly List<int> quilts=new();
            // How far the walls stand out past the size of the cabin.
            public float wide,deep;
            // The furniture comes first in solids. Everything from here on is decoration.
            public int dressed;
            public bool Blocked(float x,float z)
            {
                if(Math.Abs(x)>4.64f+wide || Math.Abs(z)>3.36f+deep) return true;
                foreach(var s in solids) if(s.Hit(x,z)) return true; return false;
            }
        }
        // The building you are in, set when you step through its door.
        public static Room Current; static int built=-1;
        public static Room Enter(int lot) { if(built!=lot || Current==null) { Current=Furnish(lot); built=lot; } return Current; }

        const int Oak=0x8d5a35,Pine2=0xb98753,Iron=0x3a383e,Linen=0xe6dcc4,Brass=0xd0a048,Rust=0x8f4a34,Paper=0xe9dfc2;

        static void Table(Room r,float x,float z,float w,float d,int color=Oak)
        {
            var m=r.model; if(Kits.Real) { RealTable(m,x,z,w,d,color); } else { m.Box(x,.80f,z,w,.09f,d,color); m.Box(x,.70f,z,w-.16f,.12f,d-.16f,Mix(color,Black,.25f)); foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) m.Box(x+s*(w/2-.13f),.38f,z+t*(d/2-.13f),.10f,.76f,.10f,color); } r.solids.Add(new(x,z,w/2+.18f,d/2+.18f));
        }
        static void Seat(Room r,float x,float z,int heading,int color=Pine2)
        {
            // Nobody pushes a chair in quite straight.
            var m=r.model; int first=m.points.Count; float askew=heading-180+m.Rand(-7,7); if(Kits.Real && color==Walnut) m.Set(Kit.Armchair,x,0,z,askew,.95f); else if(Kits.Real && color==Red) m.Set(Kit.Carver,x,0,z,askew,.92f); else if(Kits.Real) m.Set(Kit.Chair,x,0,z,askew,1,Mix(color,0x2e1a10,.52f)); else TownBuild.Chair(m,0,0,0,color); float a=askew*.0174533f,c=(float)Math.Cos(a),s=(float)Math.Sin(a);
            for(int i=first;i<m.points.Count;i++) { var p=m.points[i]; m.points[i]=P(p.X*c+p.Z*s+x,p.Y,-p.X*s+p.Z*c+z); var n=m.normals[i]; m.normals[i]=P(n.X*c+n.Z*s,n.Y,-n.X*s+n.Z*c); }
             r.seats.Add((x,z,heading,.47f)); r.solids.Add(new(x,z,.30f));
        }
        static void Plate(Model m,float x,float z) { m.Post(x,z,.85f,.02f,.16f,Linen,12); m.Rock(x,.89f,z,.09f,.04f,.08f,0xa86a3c,8); m.Post(x+.24f,z+.05f,.85f,.11f,.045f,0x6f8791,9); }
        static void Bed(Room r,float x,float z,int quilt,float size=1,float wide=1.25f)
        {
            // Head to the north wall.
            var m=r.model; float l=2.25f*size,w=wide*size; if(Kits.Real) RealBed(m,x,z,quilt,l,w); else { m.Box(x,.32f,z,w,.22f,l,Oak); m.Box(x,.72f,z+l/2,w+.08f,1.1f,.1f,Walnut); m.Box(x,.52f,z-l/2,w+.08f,.68f,.09f,Walnut); }
            if(!Kits.Real || Iron_(quilt)) {
            m.Box(x,.49f,z,w-.08f,.18f,l-.1f,Linen); m.Box(x,.65f,z+l/2-.32f,w*.66f,.15f,.40f,0xf4efe0,-10);
            m.Box(x,.63f,z-.28f*size,w+.02f,.16f,l*.70f,quilt); for(int i=0;i<3;i++) for(int j=0;j<4;j++) m.Box(x-w*.31f+i*w*.31f,.715f,z-l*.38f+j*l*.165f,w*.23f,.012f,l*.12f,(i+j)%2==0?Linen:Mix(quilt,Gold,.45f)); m.Box(x,.70f,z+.24f*size,w+.03f,.05f,.18f,Linen); }
            r.beds.Add((x,z,0,size)); r.quilts.Add(quilt); r.solids.Add(new(x,z,w/2+.18f,l/2+.2f));
        }
        // From the middle of a bed to its headboard.
        public const float Crown=1.125f;
        // The quilt drawn up over whoever is in the bed. Measured from the middle of the bed.
        public static Model Tucked(int who,int quilt,float size,float scale,float tall=0)
        {
            var m=new Model{round=true}; float k=scale,wide=1.25f*size/2+.02f,foot=-1.07f*size,chin=tall>0?Crown*size-.12f-.33f:-.5f*size+1.03f*k;
            float High(float x,float t) { float a=x/(.56f*k),arch=a*a<1?(float)Math.Sqrt(1-a*a):0; return Math.Max(.725f,.62f+(tall>0?.30f:.36f)*k/1.12f*arch*(.72f+.28f*Math.Min(1,t*2.6f))); }
            const int across=12,along=10; V At(int i,int j) { float x=-wide+2*wide*i/across,t=j/(float)along; return P(x,High(x,t),foot+(chin-foot)*t); }
            for(int i=0;i<across;i++) for(int j=0;j<along;j++)
            {
                int c=j==along-1?Linen:(i/2+j/2)%2==0?Mix(quilt,Linen,.72f):(i/2)%3==1?Mix(quilt,Gold,.45f):quilt;
                m.Quad(At(i,j),At(i,j+1),At(i+1,j+1),At(i+1,j),c);
            }
            for(int i=0;i<across;i++) { V a=At(i,along),b=At(i+1,along),low=P(0,.08f,-.02f); m.Quad(a,a-low,b-low,b,Linen); }
            return m;
        }
        static void Stove(Room r,float x,float z)
        {
            var m=r.model; if(Kits.Real) { Fit(m,Kit.Range,x,0,z,0,1.22f,.88f,.78f); m.Post(x+.3f,z+.2f,.87f,2.7f,.09f,Iron,12); m.Set(Kit.Kettle,x-.3f,.87f,z,35,1.1f); m.Set(Kit.Bowl,x+.12f,.87f,z-.14f,0,.8f); } else { m.Box(x,.50f,z,1.15f,.66f,.75f,Iron); m.Box(x,.86f,z,1.25f,.07f,.85f,0x4a484f); foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) m.Post(x+s*.47f,z+t*.28f,0,.2f,.05f,Iron,7); m.Box(x-.22f,.52f,z-.385f,.46f,.34f,.03f,0x57545c); m.Box(x-.22f,.50f,z-.405f,.28f,.09f,.02f,0xff7626); m.Post(x+.3f,z+.18f,.88f,2.7f,.10f,Iron,10);
            m.Post(x-.3f,z,.9f,.22f,.19f,0x5e6f78,12); m.Post(x+.18f,z-.18f,.9f,.24f,.13f,0x44525e,10,.7f); m.Rod(P(x+.3f,1.05f,z-.18f),P(x+.43f,1.14f,z-.18f),.03f,.02f,0x44525e,6); } r.solids.Add(new(x,z,.72f,.55f));
        }
        static void Desk(Room r,float x,float z,float w,int heading=180)
        {
            var m=r.model; if(Kits.Real) { Fit(m,w<1.85f?Kit.Bureau:Kit.Desk,x,0,z,heading==180?180:0,w,.845f,.85f); } else { m.Box(x,.80f,z,w,.09f,.85f,Oak); foreach(int s in new[]{-1,1}) { m.Box(x+s*(w/2-.24f),.40f,z,.44f,.76f,.78f,Walnut); for(int k=0;k<3;k++) { m.Box(x+s*(w/2-.24f),.17f+k*.24f,z+(heading==180?.395f:-.395f),.36f,.2f,.03f,Oak); m.Rock(x+s*(w/2-.24f),.17f+k*.24f,z+(heading==180?.42f:-.42f),.025f,.025f,.025f,Brass); } }
            m.Box(x,.45f,z+(heading==180?-.3f:.3f),w-.5f,.6f,.05f,Walnut); } m.Box(x-.2f,.855f,z,.5f,.015f,.36f,Paper,0,7); m.Box(x+.3f,.88f,z+.1f,.26f,.06f,.2f,Rust,0,-9); m.Post(x+w/2-.2f,z+.2f,.85f,.09f,.045f,Black,8); Lampstand(m,x-w/2+.22f,.85f,z+.16f); r.solids.Add(new(x,z,w/2+.16f,.62f));
        }
        static void Lampstand(Model m,float x,float y,float z) { if(Kits.Real) { m.Set(Kit.Lamp,x,y,z,x*70,.86f); return; } m.Post(x,z,y,.10f,.075f,Brass,10,.6f); m.Post(x,z,y+.10f,.03f,.05f,Brass,8); m.Post(x,z,y+.13f,.20f,.055f,0xffda82,9,.8f); }
        static void Bar(Room r,float x,float z,float w,float d,int face,int top)
        {
            var m=r.model; if(Kits.Real) { RealBar(m,x,z,w,d,face); } else { m.Box(x,.52f,z,w,1.04f,d,face); int n=(int)(w/.62f); for(int i=0;i<n;i++) m.Box(x-w/2+(i+.5f)*w/n,.55f,z-d/2-.02f,w/n-.12f,.70f,.05f,Mix(face,0xffffff,.10f)); m.Box(x,1.08f,z,w+.16f,.10f,d+.18f,top); m.Rod(P(x-w/2,.17f,z-d/2-.16f),P(x+w/2,.17f,z-d/2-.16f),.035f,.035f,Brass,8); } r.solids.Add(new(x,z,w/2+.18f,d/2+.24f));
        }
        static void Bottles(Model m,float x,float y,float z,int n,float gap=.17f) { if(Kits.Real) { RealBottles(m,x,y,z,n,gap); return; } for(int i=0;i<n;i++) { int c=new[]{0x4c6b3f,0x7a4527,0x9a5f2c,0x365a5c,0xb9853f}[(i*3+n)%5]; float h=.20f+(i*7%3)*.03f; m.Post(x+i*gap,z,y,h,.05f,c,8); m.Post(x+i*gap,z,y+h,.09f,.022f,c,7); } }
        static void Bench(Room r,float x,float z,float w,int heading,int seats)
        {
            var m=r.model; int s=heading==180?1:-1; if(Kits.Real) { RealBench(m,x,z,w,heading,seats); } else { m.Box(x,.44f,z,w,.08f,.46f,Pine2); m.Box(x,.80f,z+s*.23f,w,.42f,.06f,Pine2); foreach(int t in new[]{-1,1}) m.Box(x+t*(w/2-.05f),.5f,z,.08f,1.0f,.5f,Oak); } for(int i=0;i<seats;i++) r.seats.Add((x+(i-(seats-1)*.5f)*w/(seats+.2f),z,heading,.47f)); r.solids.Add(new(x,z,w/2+.12f,.42f));
        }
        static void Picture(Model m,float x,float y,float w,float h,int color,int kind=0)
        {
            m.Box(x,y,3.67f,w+.14f,h+.14f,.05f,Brass); m.Box(x,y,3.64f,w,h,.04f,color); if(kind==1) { m.Box(x,y-h*.22f,3.615f,w,h*.5f,.02f,0x7d8a56); m.Box(x+w*.15f,y+.02f,3.612f,w*.3f,h*.3f,.02f,0xa05a3a); }
            if(kind==2) for(int i=0;i<5;i++) m.Box(x-w*.1f+(i%2)*.1f,y+h*.34f-i*h*.16f,3.612f,w*.62f,.022f,.02f,Black);
        }
        static void Crates(Room r,float x,float z,float s=.8f) { if(!Kits.Real) Chest(r.model,x,z); else if(r.model.Rand(0,1)<.5f) r.model.Set(Kit.Boxes,x,0,z,r.model.Rand(-12,12),.85f); else { r.model.Set(Kit.Trunk,x,0,z,r.model.Rand(-9,9),.95f); r.model.Set(Kit.Basket,x+.1f,.645f,z,r.model.Rand(0,90),.6f); } r.solids.Add(new(x,z,s,.55f)); }
        static void Case(Room r,float x,float z) { Shelf(r.model,x,z); r.solids.Add(new(x,z,.95f,.5f)); }

        static Room Furnish(int index)
        {
            var l=Town.Lots[index]; var r=new Room(); var m=r.model; for(int i=0;i<index;i++) m.Rand(0,1);
            int people=0; foreach(var p in Townsfolk.All) if(p.home==index && !p.dog) people++;
            (r.wide,r.deep)=l.kind switch { Kind.House=>(homes[index].wide,homes[index].deep), Kind.Saloon=>(4.4f,2.8f), Kind.Hotel=>(3f,2f), Kind.Cafe=>(2.8f,2f), Kind.Church=>(1.4f,3.4f), Kind.School=>(1.8f,1.8f), Kind.Bank=>(1.9f,1.4f), Kind.Depot=>(2.2f,1.2f), Kind.Feed=>(2f,1.6f), Kind.Sheriff=>(1.5f,1.2f), _=>(1.0f,.9f) };
            float W=r.wide,D=r.deep;
            // Everything placed after a call to Go is moved over by that much, along with its seats and what blocks the way.
            float ox=0,oz=0; int p0=0,t0=0,s0=0,e0=0,w0=0,b0=0;
            void Go(float x,float z)
            {
                for(int i=p0;i<m.points.Count;i++) m.points[i]+=P(ox,0,oz); p0=m.points.Count; m.Shift(t0,ox,oz); t0=m.Stood;
                for(;s0<r.solids.Count;s0++) { var b=r.solids[s0]; r.solids[s0]=new(b.x+ox,b.z+oz,b.w,b.d); }
                void Over(List<(float x,float z,int heading,float up)> list,ref int from) { for(;from<list.Count;from++) { var a=list[from]; list[from]=(a.x+ox,a.z+oz,a.heading,a.up); } }
                Over(r.seats,ref e0); Over(r.work,ref w0); Over(r.beds,ref b0); ox=x; oz=z;
            }
            void Mat(float x,float z,float w,float d,int color) { for(int i=0;i<4;i++) { m.Box(x,.012f+i*.004f,z,w-i*.34f,.02f,d-i*.34f,new[]{Mix(color,Black,.35f),color,Cream,Mix(color,Gold,.3f)}[i]); } }
            Shell(m,Red,W,D,LookOf(index,l.kind)); int flip=l.Home?homes[index].flip:1;
            foreach(var (x,z,h) in new[]{(-1.6f,-2.3f,60),(1.7f,-2.4f,300),(-2.6f,-2.6f,40),(2.7f,-2.6f,320)}) r.stand.Add((x,z-D,h,0));
            void Glass(float x) => Window(m,x);
            switch(l.kind)
            {
                case Kind.House:
                {
                    bool small=false; foreach(var p in Townsfolk.All) if(p.home==index && !p.dog) small|=p.child;
                    House(r,index,people,small,homes[index].plan,flip); break;
                }
                case Kind.Saloon:
                    // A long bar with a mirror behind it.
                    Go(-3.1f,D); Bar(r,0,1.55f,9.4f,.66f,0x6b3a28,0xa86a3c); r.work.Add((.4f,2.6f,180,0)); r.work.Add((-2.6f,2.6f,180,0)); if(Kits.Real) { foreach(int s in new[]{-1,1}) { Fit(m,Kit.Backbar,s*2.92f,0,3.34f,0,3.5f,2.75f,.62f); foreach(float y in new[]{.935f,1.43f,2.02f}) RealBottles(m,s*2.92f-1.45f,y,3.30f,19,.16f); } Fit(m,Kit.Dresser,0,0,3.32f,0,2.1f,1.02f,.62f,Tint(0x6b3a28)); Fit(m,Kit.Mirror,0,1.08f,3.58f,0,1.75f,2.0f,0,Silver); m.Set(Kit.Urn,-.72f,1.02f,3.25f); m.Set(Kit.Mantelclock,0,1.02f,3.25f); } else { m.Box(0,1.95f,3.55f,9.2f,2.3f,.14f,Walnut); m.Box(0,3.13f,3.5f,9.4f,.12f,.24f,0x7a4632); m.Box(0,2.2f,3.46f,3.2f,1.45f,.05f,Brass); m.Box(0,2.2f,3.43f,3.02f,1.27f,.04f,0x9db7ba); } 
                    if(!Kits.Real) foreach(int s in new[]{-1,1}) { m.Box(s*3.05f,.5f,3.4f,2.7f,1.0f,.4f,0x5a3226); for(int k=0;k<3;k++) { m.Box(s*3.05f,1.40f+k*.54f,3.40f,2.6f,.05f,.26f,Honey); Bottles(m,s*3.05f-1.18f,1.425f+k*.54f,3.40f,14,.18f); } } for(int i=0;i<7;i++) m.Post(-3.9f+i*1.25f,1.42f,1.13f,.13f,.05f,0xc99b4e,9); foreach(int s in new[]{-1,1}) Lampstand(m,s*4.35f,1.13f,1.6f);
                    for(int i=0;i<3;i++) { float x=-3.3f+i*3.2f; m.Post(x+1.5f,.92f,0,.05f,.17f,Brass,12); m.Post(x+1.5f,.92f,.05f,.16f,.10f,Brass,12,1.7f); }
                    // Room to lean on the bar. No chair, so nobody sits.
                    foreach(float x in new[]{-3.4f,-1.5f,1.2f,3.2f}) r.seats.Add((x,.86f,0,0));
                    Go(3.5f,D);
                    // Upright piano against the wall.
                    if(Kits.Real) { Fit(m,Kit.Piano,3.75f,0,2.95f,0,1.7f,1.40f,.72f); m.Box(3.75f,1.10f,2.55f,.5f,.30f,.02f,Paper,-12); Lampstand(m,3.2f,1.40f,2.98f); m.Set(Kit.Urn,4.3f,1.40f,2.98f); } else { m.Box(3.75f,.68f,2.95f,1.6f,1.36f,.62f,0x4c2a22); m.Box(3.75f,1.4f,2.93f,1.7f,.07f,.7f,0x5d3529); m.Box(3.75f,.78f,2.52f,1.5f,.09f,.36f,0x4c2a22); m.Box(3.75f,.835f,2.47f,1.38f,.025f,.2f,0xf0e8d2); for(int i=0;i<16;i++) if(i%7!=2 && i%7!=6) m.Box(3.12f+i*.084f,.855f,2.51f,.04f,.03f,.12f,0x221a1c); m.Box(3.75f,1.12f,2.62f,.6f,.36f,.03f,Paper,-12); Lampstand(m,3.2f,1.44f,2.95f); } r.solids.Add(new(3.75f,2.8f,.95f,.55f));
                    if(Kits.Real) { Fit(m,Kit.Barstool,3.75f,0,1.72f,180,.48f,.52f,.48f); } else { m.Post(3.75f,1.72f,0,.46f,.2f,Oak,12); m.Post(3.75f,1.72f,.46f,.06f,.24f,Red,12); } r.beds.Add((3.75f,1.72f,0,-1)); r.solids.Add(new(3.75f,1.72f,.28f));
                    Mat(3.75f,2.2f,2.6f,2.4f,0x7a2f35);
                    // A potbelly stove with its pipe up the wall, and a billiard table.
                    Go(0,0); Potbelly(r,3.6f,5.6f);
                    if(Kits.Real) { Fit(m,Kit.Billiards,-6.9f,0,-3.4f,0,3.1f,1.0f,1.75f,0x685048); m.Rod(P(-7.7f,.99f,-3.9f),P(-6.6f,.97f,-3.35f),.014f,.008f,Honey,7); } else { m.Box(-6.9f,.78f,-3.4f,3.1f,.18f,1.75f,0x6b3a28); m.Box(-6.9f,.875f,-3.4f,2.8f,.02f,1.45f,0x2f6b4a); foreach(int s in new[]{-1,1}) { m.Box(-6.9f,.91f,-3.4f+s*.80f,3.1f,.09f,.15f,0x7d4730); m.Box(-6.9f+s*1.47f,.91f,-3.4f,.15f,.09f,1.75f,0x7d4730); foreach(int t in new[]{-1,1}) { m.Post(-6.9f+s*1.3f,-3.4f+t*.62f,0,.7f,.09f,0x5a3226,10,1.5f); m.Post(-6.9f+s*1.38f,-3.4f+t*.72f,.90f,.062f,.07f,Black,10); } }
                    for(int i=0;i<5;i++) m.Ball(-6.3f-i*.37f,.93f,-3.2f-(i*3%4)*.17f,.05f,.05f,.05f,new[]{Linen,Red,Linen,0xb9853f,Red}[i]); m.Rod(P(-7.7f,.99f,-3.9f),P(-6.6f,.96f,-3.35f),.025f,.012f,Honey,7); } r.solids.Add(new(-6.9f,-3.4f,1.78f,1.1f));
                    foreach(var (x,z) in new[]{(-6.5f,.7f),(-.9f,.6f),(6.3f,1.0f),(-3.0f,-2.6f),(3.4f,-2.0f),(7.3f,-3.4f)})
                    {
                        if(Kits.Real) { Fit(m,Kit.Round,x,0,z,x*40,1.26f,.81f,1.26f); } else { m.Post(x,z,.74f,.07f,.62f,Oak,16); m.Post(x,z,0,.74f,.07f,Walnut,9); m.Post(x,z,0,.06f,.34f,Walnut,12); } r.solids.Add(new(x,z,.72f)); Seat(r,x-.98f,z+.05f,90); Seat(r,x+.98f,z+.05f,270); Seat(r,x+.02f,z+.98f,180);
                        for(int i=0;i<3;i++) m.Box(x-.18f+i*.15f,.815f,z-.14f+i*.05f,.1f,.008f,.14f,i==1?Red:Linen,0,i*31); m.Post(x+.3f,z+.16f,.81f,.13f,.045f,0xc99b4e,9); m.Post(x-.28f,z+.2f,.81f,.13f,.045f,0xc99b4e,9);
                    }
                    break;
                case Kind.Cafe:
                    Go(W,D); Stove(r,3.7f,2.8f); Go(-1.2f,D); Bar(r,-.7f,1.55f,8.0f,.6f,0x4d6a5c,Honey); r.work.Add((-1.1f,2.55f,180,0)); r.work.Add((.9f,2.55f,180,0)); Glass(-1.6f); m.Box(1.4f,1.6f,3.55f,1.9f,.06f,.3f,Honey); Bottles(m,.6f,1.63f,3.55f,10); for(int i=0;i<4;i++) { m.Post(-2.9f+i*.55f,1.5f,1.13f,.10f,.17f,0xb87a3f,12,.85f); m.Post(-2.9f+i*.55f,1.5f,1.22f,.04f,.15f,0xd9a662,12); }
                    foreach(var (x,z) in new[]{(-5.2f,.7f),(-.2f,.8f),(5.0f,.5f),(-3.5f,-2.5f),(3.4f,-2.7f)}) { Go(0,0); Table(r,x,z,1.05f,1.0f); m.Box(x,.855f,z,.9f,.012f,.85f,z<-.9f || x>4?0xb8574a:0xd8c8a8); Seat(r,x-.92f,z,90); Seat(r,x+.92f,z,270); Seat(r,x,z+.88f,180); Plate(m,x-.28f,z); Plate(m,x+.26f,z+.1f); } break;
                case Kind.Hotel:
                    Go(-1.4f,D); Bar(r,-2.1f,1.7f,3.4f,.66f,0x6d4a34,Honey); r.work.Add((-2.1f,2.62f,180,0)); m.Box(-2.1f,2.0f,3.62f,2.6f,1.25f,.10f,Walnut); for(int i=0;i<4;i++) for(int j=0;j<3;j++) { m.Box(-3.1f+i*.66f,1.62f+j*.38f,3.55f,.54f,.29f,.05f,Black); m.Box(-3.1f+i*.66f,1.66f+j*.38f,3.5f,.05f,.13f,.03f,Brass); } m.Box(-1.3f,1.15f,1.6f,.55f,.05f,.4f,Paper,0,8); m.Rock(-2.9f,1.19f,1.6f,.10f,.08f,.10f,Brass);
                    // A tall clock, a carpet for the dining tables and stairs up to the rooms.
                    Go(0,D); if(Kits.Real) { m.Set(Kit.Tallclock,3.0f,0,3.42f,0,1.12f); } else { m.Box(3.0f,.35f,3.42f,.72f,.7f,.44f,Walnut); m.Box(3.0f,1.25f,3.45f,.52f,1.2f,.36f,0x7a4632); m.Box(3.0f,2.15f,3.42f,.70f,.72f,.42f,Walnut); m.Rod(P(3.0f,2.15f,3.22f),P(3.0f,2.15f,3.18f),.26f,.26f,Linen,20); m.Box(3.0f,2.21f,3.17f,.025f,.17f,.02f,Black); m.Box(2.94f,2.15f,3.17f,.13f,.025f,.02f,Black); m.Box(3.0f,2.56f,3.42f,.80f,.10f,.48f,0x7a4632); m.Box(3.0f,1.25f,3.26f,.30f,.86f,.02f,Black); m.Rock(3.0f,1.02f,3.24f,.085f,.085f,.02f,Brass); } r.solids.Add(new(3.0f,3.4f,.5f,.4f));
                    Go(0,0); Mat(1.95f,-.45f,6.4f,4.1f,0x3f5a52);
                    Go(W,D);
                    for(int i=0;i<9;i++) { m.Box(4.0f-i*.02f,.12f+i*.27f,.55f+i*.33f,1.5f,.24f+0*i,.36f,Oak); m.Box(4.0f,.255f+i*.27f,.55f+i*.33f,.9f,.02f,.35f,Red); } m.Rod(P(3.18f,.95f,.45f),P(3.18f,3.2f,3.2f),.05f,.05f,Walnut,8); for(int i=0;i<8;i++) m.Rod(P(3.18f,.2f+i*.27f,.6f+i*.34f),P(3.18f,1.08f+i*.27f,.6f+i*.34f),.028f,.028f,Walnut,6); r.solids.Add(new(4.0f,2,.98f,1.75f));
                    Go(0,D); Go(W,-1.2f); Seat(r,3.9f,-1.3f,270,Walnut); Go(-W,-.9f); Mat(-3.3f,-.9f,3.0f,2.4f,0x7a2f35); if(Kits.Real) { Fit(m,Kit.Sofa,-3.6f,0,-.6f,0,1.85f); r.seats.Add((-4.0f,-.6f,180,.44f)); r.seats.Add((-3.2f,-.6f,180,.44f)); r.solids.Add(new(-3.6f,-.6f,1.0f,.45f)); } else Bench(r,-3.6f,-.6f,1.7f,180,2); Seat(r,-2.2f,-1.3f,270,Red); for(int k=0;k<2;k++) { Go(k*2.6f-.6f,k*-2.1f+.6f); Table(r,1.15f,-.55f,1.2f,1.0f); Seat(r,.15f,-.55f,90,Red); Seat(r,2.15f,-.55f,270,Red); Seat(r,1.15f,.38f,180,Red); Plate(m,.85f,-.55f); Plate(m,1.5f,-.5f); } break;
                case Kind.Church:
                    // Pulpit on a low stage under a tall window.
                    Go(0,D); m.Box(0,.10f,2.85f,7.6f,.2f,1.6f,Oak); m.Box(0,.75f,2.25f,.95f,1.1f,.55f,Walnut); m.Box(0,1.34f,2.2f,1.1f,.08f,.62f,Honey,-14); m.Box(0,1.41f,2.16f,.5f,.05f,.36f,Paper,-14); r.solids.Add(new(0,2.85f,3.95f,.78f)); r.work.Add((0,2.85f,180,.2f));
                    m.Box(0,2.45f,3.62f,1.5f,2.2f,.08f,Walnut); m.Box(0,2.4f,3.56f,1.26f,1.95f,.05f,0x92d6dc); m.Box(0,2.45f,3.51f,.10f,1.7f,.05f,Gold); m.Box(0,2.8f,3.51f,.82f,.10f,.05f,Gold); foreach(int s in new[]{-1,1}) Lampstand(m,s*.42f,1.38f,2.35f);
                    if(Kits.Real) { Fit(m,Kit.Piano,3.1f,.2f,3.0f,0,1.45f,.93f+.0f,.62f); } else { m.Box(3.1f,.65f,3.0f,1.3f,.95f,.6f,Walnut); m.Box(3.1f,.95f,2.62f,1.1f,.06f,.24f,Linen); } Glass(-4.6f); Glass(4.6f); Go(0,0); m.Box(0,.012f,.4f,1.5f,.02f,8.6f,0x7a2f35); for(int row=0;row<5;row++) foreach(int s in new[]{-1,1}) Bench(r,s*3.35f,3.6f-row*1.5f,4.2f,0,4); break;
                case Kind.School:
                    Go(0,D); m.Box(-.4f,2.15f,3.62f,4.4f,1.55f,.09f,Oak); m.Box(-.4f,2.15f,3.56f,4.15f,1.32f,.05f,0x2f3f3a); for(int i=0;i<3;i++) Lettering.Write(m,new[]{"A B C D E","READING","WRITING"}[i],(a,b,c)=>P(a,b,3.53f-c),i==0?-1.2f:.6f,2.5f-i*.38f,.22f,1.9f,0xe8e6d8); Desk(r,2.3f,2.1f,1.7f); r.work.Add((2.3f,2.85f,180,0)); r.work.Add((-1.4f,2.75f,180,0));
                    Go(0,0); for(int i=0;i<3;i++) for(int j=0;j<3;j++) { float x=-3.6f+j*2.9f,z=2.0f-i*1.65f; if(Kits.Real) { Fit(m,Kit.Table,x,0,z,180,1.15f,.69f,.55f,Tint(Pine2)); m.Box(x,.70f,z,.4f,.02f,.3f,0x3c4448,0,(i*7+j*5)%5*4-8); Fit(m,Kit.Pew,x,0,z-.66f,0,1.15f,.88f,.46f); } else { m.Box(x,.66f,z,1.15f,.06f,.55f,Pine2,-8); foreach(int s in new[]{-1,1}) m.Box(x+s*.48f,.33f,z,.07f,.66f,.45f,Iron); m.Box(x,.70f,z,.4f,.02f,.3f,0x3c4448,-8); m.Box(x,.38f,z-.62f,1.15f,.06f,.36f,Pine2); foreach(int s in new[]{-1,1}) m.Box(x+s*.48f,.19f,z-.62f,.07f,.38f,.32f,Iron); } r.solids.Add(new(x,z-.25f,.68f,.7f)); r.seats.Add((x-.22f,z-.62f,0,.40f)); }
                    Go(-W,D); Stove(r,-4.0f,2.8f); Go(W,D); m.Ball(3.85f,1.25f,.9f,.24f,.24f,.24f,0x5f8a94); m.Post(3.85f,.9f,0,1.02f,.05f,Walnut,9); m.Post(3.85f,.9f,0,.06f,.26f,Walnut,12); r.solids.Add(new(3.85f,.9f,.4f)); break;
                case Kind.Bank:
                    Go(-W+.2f,D); Bar(r,-.6f,1.35f,7.8f,.6f,0x5a3427,0xb98753); for(int i=0;i<16;i++) m.Post(-4.3f+i*.48f,1.35f,1.12f,1.15f,.02f,Brass,6); m.Box(-.6f,2.3f,1.35f,7.8f,.1f,.14f,Walnut); r.work.Add((-1.6f,2.4f,180,0)); r.work.Add((.6f,2.4f,180,0));
                    // The vault.
                    Go(W-.1f,D); if(Kits.Real) { Fit(m,Kit.Safe,3.15f,0,3.1f,0,1.35f,2.15f,1.05f); Fit(m,Kit.Safe,4.38f,0,3.2f,-6,.86f,1.25f,.85f); m.Set(Kit.Trunk,4.38f,1.25f,3.22f,4,.42f); } else { m.Box(3.55f,1.35f,3.25f,2.3f,2.7f,.9f,0x4a4a52); m.Rod(P(3.55f,1.4f,2.82f),P(3.55f,1.4f,2.62f),.92f,.92f,0x6d6f79,24); m.Rod(P(3.55f,1.4f,2.62f),P(3.55f,1.4f,2.55f),.72f,.70f,0x868994,24); for(int i=0;i<3;i++) m.Box(3.55f,1.4f,2.5f,.95f,.06f,.06f,Brass,0,0,i*60); m.Rock(3.55f,1.4f,2.5f,.12f,.12f,.08f,Brass); for(int i=0;i<8;i++) m.Rock(3.55f+.82f*(float)Math.Cos(i*.785f),1.4f+.82f*(float)Math.Sin(i*.785f),2.6f,.05f,.05f,.04f,Brass); } r.solids.Add(new(3.55f,3.1f,1.35f,.85f));
                    Go(W*.8f,-.2f); Desk(r,3.1f,-.3f,1.6f); Seat(r,3.1f,.62f,180); Go(-W,-D*.6f); Bench(r,-2.9f,-1.4f,2.2f,0,2); break;
                case Kind.Sheriff:
                    Go(-W*.5f,D*.6f); Desk(r,-2.3f,1.0f,1.9f); r.work.Add((-2.3f,1.85f,180,0)); r.work.Add((.2f,1.3f,200,0)); Seat(r,-2.3f,-.45f,0); Go(-W*.5f,D); m.Box(-3.0f,2.15f,3.62f,2.1f,1.3f,.08f,Walnut); if(Kits.Real) { for(int i=0;i<4;i++) m.Set(Kit.Rifle,-3.0f+(i%2)*.10f,1.60f+i*.29f,3.52f,i%2*180,1.45f); } else { for(int i=0;i<4;i++) { float x=-3.75f+i*.5f; m.Rod(P(x,1.55f,3.5f),P(x,2.72f,3.5f),.032f,.025f,Iron,8); m.Box(x,1.62f,3.5f,.10f,.36f,.07f,Oak); } } Picture(m,-1.35f,2.35f,.5f,.68f,Paper,2); Picture(m,-.6f,2.35f,.5f,.68f,Paper,2);
                    // A cell behind bars.
                    Go(W,D); if(Kits.Real) { Fit(m,Kit.Cell,3.13f,0,.35f,0,3.4f,2.6f); Fit(m,Kit.Cell,1.45f,0,2.0f,90,3.3f,2.6f); Fit(m,Kit.Bed,3.8f,0,2.8f,90,.95f,.95f,2.0f,0x8a8478); m.Set(Kit.Bucket,2.1f,0,3.0f,30,1); m.Box(3.2f,2.3f,3.62f,.9f,.7f,.06f,0x92d6dc); for(int i=-1;i<=1;i++) m.Box(3.2f+i*.24f,2.3f,3.55f,.05f,.75f,.05f,Iron); } else { for(int i=0;i<11;i++) m.Post(1.45f+i*.33f,.35f,0,2.55f,.03f,Iron,7); for(int i=0;i<9;i++) m.Post(1.45f,.68f+i*.33f,0,2.55f,.03f,Iron,7); foreach(float y in new[]{.12f,1.3f,2.55f}) { m.Box(3.1f,y,.35f,3.4f,.07f,.07f,Iron); m.Box(1.45f,y,1.95f,.07f,.07f,3.3f,Iron); } m.Box(3.7f,.46f,2.75f,1.9f,.1f,.8f,Oak); m.Box(3.7f,.55f,2.75f,1.8f,.12f,.7f,0x8b8374); m.Box(4.35f,.66f,2.75f,.36f,.12f,.5f,Linen); m.Box(3.2f,2.3f,3.62f,.9f,.7f,.06f,0x92d6dc); for(int i=-1;i<=1;i++) m.Box(3.2f+i*.24f,2.3f,3.55f,.05f,.75f,.05f,Iron); } r.solids.Add(new(3.1f,2.0f,1.75f,1.7f)); Go(W*.8f,-D*.4f); Bench(r,3.4f,-1.0f,1.8f,0,2); Go(-W,-D); Crates(r,-3.9f,-2.3f); break;
                case Kind.Doctor:
                    Go(-W,D*.6f); if(Kits.Real) { Fit(m,Kit.Longtable,-2.9f,0,1.5f,0,2.15f,.74f,.95f); m.Box(-2.9f,.78f,1.5f,2.05f,.10f,.84f,Linen); } else { m.Box(-2.9f,.62f,1.5f,2.1f,.14f,.95f,Oak); m.Box(-2.9f,.76f,1.5f,2.05f,.16f,.9f,Linen); } m.Box(-3.7f,.90f,1.5f,.45f,.14f,.7f,0xf4efe0); if(Kits.Real) {  } else { foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) m.Post(-2.9f+s*.9f,1.5f+t*.36f,0,.6f,.05f,Walnut,8); } r.solids.Add(new(-2.9f,1.5f,1.2f,.62f)); r.work.Add((-1.5f,.6f,300,0)); Go(W*.8f,D*.6f); Desk(r,2.6f,1.3f,1.7f); r.work.Add((2.6f,2.1f,180,0)); Seat(r,2.6f,-.1f,0); Go(-W,-D*.6f); Bench(r,-3.3f,-1.1f,1.9f,0,2); Go(0,D);
                    if(Kits.Real) { RealShelf(m,.2f,3.36f,1,1.75f,2.6f); } else { m.Box(.2f,1.35f,3.45f,1.7f,2.7f,.42f,Linen); for(int k=0;k<4;k++) { m.Box(.2f,.55f+k*.6f,3.23f,1.5f,.05f,.1f,Honey); Bottles(m,-.4f,.58f+k*.6f,3.2f,8); } } Picture(m,2.6f,2.4f,.6f,.8f,Paper,2); Glass(-2.6f); r.solids.Add(new(.2f,3.3f,1,.5f)); break;
                case Kind.Barber:
                    Go(0,D); foreach(float x in new[]{-1.9f,1.7f}) { if(Kits.Real) { m.Set(Kit.Barberchair,x,0,.85f,180+(x>0?-9:6),1); } else { m.Post(x,.8f,0,.08f,.42f,Iron,14); m.Post(x,.8f,0,.5f,.11f,Iron,10); m.Box(x,.60f,.8f,.68f,.16f,.66f,Red); m.Box(x,1.05f,.50f,.66f,.85f,.13f,Red,10); foreach(int s in new[]{-1,1}) m.Box(x+s*.36f,.85f,.82f,.08f,.08f,.5f,Oak); m.Box(x,.28f,1.35f,.5f,.05f,.3f,Iron); } r.solids.Add(new(x,.85f,.6f,.72f)); if(Kits.Real) { Fit(m,Kit.Mirror,x,1.28f,3.62f,0,1.25f,1.65f,0,Silver); } else { m.Box(x,2.05f,3.62f,1.25f,1.35f,.07f,Brass); m.Box(x,2.05f,3.57f,1.1f,1.2f,.04f,0xa9c2c4); } }
                    if(Kits.Real) { for(int i=-1;i<=1;i++) Fit(m,Kit.Dresser,i*1.8f,0,3.36f,0,1.78f,1.03f,.56f,0x98805f); } else { m.Box(0,.98f,3.35f,5.4f,.1f,.6f,Linen); m.Box(0,.5f,3.4f,5.2f,.9f,.45f,Oak); } Bottles(m,-2.4f,1.03f,3.4f,7); Bottles(m,.6f,1.03f,3.4f,9); if(Kits.Real) { m.Set(Kit.Bowl,2.35f,1.03f,3.3f,20,1.1f); m.Set(Kit.Jug,2.0f,1.03f,3.4f,200,1);  } else { m.Post(2.4f,3.3f,1.03f,.12f,.2f,Linen,12); } r.solids.Add(new(0,3.3f,2.9f,.5f)); r.work.Add((-.45f,1.1f,300,0)); r.work.Add((2.3f,1.2f,300,0)); Go(W,-D*.5f); Bench(r,3.6f,-1.1f,1.7f,0,2); Go(-W,-D*.5f); Bench(r,-3.5f,-1.1f,1.7f,0,2); break;
                case Kind.Gazette:
                    // A hand press in the middle of the floor.
                    Go(-W*.4f,D*.3f); if(Kits.Real) { Fit(m,Kit.Press,-1.9f,0,1.1f,0,1.75f,2.1f,1.25f); } else { m.Box(-1.9f,.42f,1.1f,1.5f,.84f,1.1f,Iron); m.Box(-1.9f,.90f,1.0f,1.3f,.1f,1.7f,0x55565e); foreach(int s in new[]{-1,1}) m.Box(-1.9f+s*.68f,1.5f,1.1f,.18f,1.5f,.3f,Iron); m.Box(-1.9f,2.25f,1.1f,1.6f,.24f,.36f,Iron); m.Post(-1.9f,1.1f,1.25f,1.0f,.09f,0x868994,10); m.Box(-1.9f,1.22f,1.1f,.95f,.12f,.75f,0x868994); m.Rod(P(-1.9f,1.75f,1.1f),P(-1.0f,1.85f,.55f),.035f,.03f,Oak,8); m.Rock(-1.9f,2.45f,1.1f,.16f,.13f,.12f,Brass); } if(!Kits.Real) m.Box(-1.9f,.965f,.45f,.75f,.02f,.55f,Paper); r.solids.Add(new(-1.9f,.95f,.98f,1.05f)); r.work.Add((-.65f,1.0f,270,0)); Go(W*.8f,D*.5f); r.work.Add((2.7f,2.0f,180,0));
                    Desk(r,2.7f,1.15f,1.8f); Go(-W*.5f,D); foreach(float x in new[]{-3.9f,.4f}) { if(Kits.Real) { Fit(m,Kit.Drawers,x,0,3.3f,0,1.5f,1.24f,.72f); } else { m.Box(x,.6f,3.3f,1.5f,1.2f,.7f,Oak); for(int k=0;k<5;k++) m.Box(x,.2f+k*.22f,2.93f,1.35f,.17f,.04f,Honey); } m.Box(x,1.3f,3.2f,1.5f,.06f,.8f,Honey,-22); r.solids.Add(new(x,3.2f,.9f,.6f)); } Go(-W,-D*.6f); for(int i=0;i<4;i++) m.Box(-3.6f+i*.03f,.12f+i*.15f,-.9f,.8f,.14f,.6f,i%2==0?Paper:Linen,0,i*4); Go(-W*.5f,D); m.Rod(P(-4.4f,2.7f,3.2f),P(1.4f,2.7f,3.2f),.012f,.012f,Black,4); for(int i=0;i<6;i++) m.Box(-3.9f+i*.95f,2.42f,3.2f,.55f,.6f,.02f,Paper); Go(W,-D*.4f); Seat(r,3.6f,-1.1f,0); break;
                case Kind.Undertaker:
                    Go(-W,D*.7f); foreach(var (x,z,c) in new[]{(-3.0f,1.7f,0x7a4a30),(-3.0f,.2f,0x9a6a42)}) { if(Kits.Real) { foreach(int s in new[]{-1,1}) Fit(m,Kit.Nightstand,x+s*.72f,0,z,90,.62f,.50f,.34f,Tint(Walnut)); Fit(m,Kit.Coffin,x,.50f,z,90,.84f,.50f,2.25f,c==0x7a4a30?0x808080:0x96886e); } else { foreach(int s in new[]{-1,1}) m.Box(x+s*.7f,.27f,z,.1f,.54f,.8f,Oak); m.Box(x,.74f,z,2.2f,.4f,.72f,c); m.Box(x,.97f,z,2.26f,.07f,.78f,Mix(c,Black,.15f)); foreach(int s in new[]{-1,0,1}) m.Box(x+s*.7f,.74f,z-.38f,.24f,.05f,.05f,Brass); } r.solids.Add(new(x,z,1.32f,.55f)); }
                    Go(W*.7f,D*.6f); Table(r,2.2f,1.6f,2.6f,.9f,Pine2); for(int i=0;i<3;i++) m.Box(2.1f+i*.05f,.88f+i*.05f,1.6f,2.0f,.045f,.3f,Honey,0,i*3-3); m.Box(1.3f,.93f,1.4f,.3f,.12f,.12f,Iron); r.work.Add((2.2f,2.55f,180,0)); r.work.Add((.4f,1.2f,90,0)); Go(0,D); if(Kits.Real) { Fit(m,Kit.Casket,-1.25f,0,3.4f,0,.76f,2.15f,.48f); Fit(m,Kit.Casket,-.38f,0,3.4f,4,.72f,2.02f,.48f,0x94866c); } else { m.Box(-1.2f,1.2f,3.5f,.62f,2.2f,.3f,0x8f6c4a); m.Box(-.4f,1.2f,3.5f,.62f,2.2f,.3f,0x6d4a34); } Glass(3.1f); Go(W,-D*.4f); Seat(r,3.6f,-.9f,270,Walnut); break;
                case Kind.Tailor:
                    Go(-W,D*.5f); if(Kits.Real) { Fit(m,Kit.Treadle,-2.85f,0,1.3f,180,1.15f,1.18f,.72f); Table(r,-1.55f,1.3f,1.3f,1.0f,Pine2); r.solids.Add(new(-2.85f,1.3f,.72f,.55f)); } else { Table(r,-2.2f,1.3f,2.4f,1.0f,Pine2); m.Box(-2.7f,.92f,1.3f,.85f,.14f,.5f,Oak); m.Box(-2.7f,1.12f,1.3f,.5f,.24f,.14f,Black); m.Box(-2.95f,1.02f,1.3f,.12f,.3f,.14f,Black); m.Post(-2.42f,1.3f,1.0f,.2f,.11f,Brass,10); } m.Box(-1.6f,.87f,1.3f,.95f,.04f,.7f,0x4a5a7a,0,10); r.work.Add((-2.2f,2.25f,180,0)); r.work.Add((.3f,1.5f,90,0));
                    Go(W*.7f,D); for(int k=0;k<3;k++) { m.Box(1.7f,.65f+k*.75f,3.4f,4.2f,.07f,.55f,Honey); for(int i=0;i<9;i++) m.Rod(P(-.15f+i*.45f,.82f+k*.75f,3.62f),P(-.15f+i*.45f,.82f+k*.75f,3.15f),.15f,.15f,new[]{Red,Green,0x4a5a7a,0xb9853f,Linen,0x6a4a72}[(i+k*2)%6],10); } r.solids.Add(new(1.7f,3.3f,2.2f,.5f)); Go(W*.7f,D*.3f); foreach(var (x,c) in new[]{(1.7f,0x7c2f3a),(3.1f,0x3f6a70)}) { if(Kits.Real) { m.Set(Kit.Dressform,x,0,.7f,x*20-40,1.08f,Mix(0x909090,c,.55f)); } else { m.Post(x,.7f,0,.7f,.04f,Walnut,8); m.Post(x,.7f,0,.05f,.24f,Walnut,12); m.Post(x,.7f,.35f,.62f,.42f,c,14,.45f); m.Post(x,.7f,.95f,.5f,.19f,c,12,1.2f); m.Rock(x,1.45f,.7f,.21f,.10f,.17f,c,10); m.Post(x,.7f,1.5f,.14f,.06f,Linen,8); } r.solids.Add(new(x,.7f,.45f)); } Go(-W,-D*.5f); Seat(r,-3.7f,-1.0f,90); Go(-W,D); Glass(-2.6f); break;
                case Kind.Land:
                    Go(-W*.5f,D*.5f); Desk(r,-1.4f,1.35f,2.2f); r.work.Add((-1.4f,2.15f,180,0)); Seat(r,-1.9f,-.1f,0); Seat(r,-.8f,-.1f,0); Go(-W*.5f,D); m.Box(-1.3f,2.25f,3.62f,3.3f,1.75f,.07f,Oak); m.Box(-1.3f,2.25f,3.57f,3.1f,1.55f,.04f,Paper); m.Box(-1.2f,2.35f,3.54f,2.7f,.10f,.02f,0x6a94a0,0,0,-9); m.Box(-1.2f,2.05f,3.538f,2.8f,.04f,.02f,Red,0,0,5); for(int i=0;i<7;i++) m.Box(-2.5f+i*.4f,2.25f,3.536f,.015f,1.4f,.02f,0xb09a74); for(int i=0;i<6;i++) m.Rock(-2.3f+i*.42f,1.8f+(i*5%3)*.38f,3.53f,.05f,.05f,.02f,0x7d5a3a);
                    Go(W,D); foreach(float x in new[]{2.1f,3.5f}) { if(Kits.Real) { Fit(m,x<3?Kit.Cupboard:Kit.Drawers,x,0,3.3f,0,1.3f,x<3?2.1f:1.05f,.68f); if(x>3) Fit(m,Kit.Drawers,x,1.05f,3.3f,0,1.3f,1.05f,.68f); } else { m.Box(x,1.05f,3.3f,1.2f,2.1f,.65f,Walnut); for(int k=0;k<5;k++) foreach(int s in new[]{-1,1}) { m.Box(x+s*.28f,.27f+k*.4f,2.96f,.5f,.34f,.04f,Oak); m.Rock(x+s*.28f,.27f+k*.4f,2.92f,.03f,.03f,.03f,Brass); } } } r.solids.Add(new(2.8f,3.2f,1.5f,.55f)); Go(W,D*.4f); for(int i=0;i<5;i++) m.Rod(P(3.4f+i*.13f,0,.9f),P(3.5f+i*.17f,1.2f,1.0f),.05f,.05f,Paper,9); if(Kits.Real) { Fit(m,Kit.Cask,3.75f,0,.95f,0,.66f,.62f,.66f); } else { m.Post(3.75f,.95f,0,.6f,.34f,Oak,12); } r.solids.Add(new(3.75f,.95f,.5f)); Go(-W,-D*.6f); Bench(r,-3.2f,-1.3f,2.0f,0,2); break;
                case Kind.Feed:
                    Go(-W*.7f,D); Bar(r,-2.6f,1.5f,2.9f,.6f,0x7a5a3e,Pine2); Glass(-2.7f); r.work.Add((-2.6f,2.35f,180,0)); r.work.Add((.6f,.4f,60,0)); m.Post(-1.7f,1.5f,1.13f,.3f,.05f,Brass,8); m.Box(-1.7f,1.45f,1.5f,.8f,.04f,.05f,Brass); foreach(int s in new[]{-1,1}) m.Post(-1.7f+s*.36f,1.5f,1.24f,.03f,.16f,Brass,12); Go(W*.8f,D); if(Kits.Real) { for(int row=0;row<4;row++) for(int i=0;i<4-row;i++) Fit(m,Kit.Sack,1.45f+i*.84f+row*.42f,row*.27f,2.75f+(i*5+row)%3*.04f,(i*7+row*5)%3*180+(i*3+row*7)%5*5-10,.92f,.32f,.82f,(row+i)%3==0?0xd8b890:Burlap); } else { for(int row=0;row<3;row++) for(int i=0;i<5-row;i++) m.Ball(1.2f+i*.72f+row*.36f,.24f+row*.36f,2.7f,.40f,.22f,.46f,Mix(0xcbb68a,0xa58a60,(i+row)%3*.35f)); } r.solids.Add(new(2.7f,2.8f,2.0f,.75f));
                    Go(0,0); for(int i=0;i<6;i++) { float x=i<3?3.95f+W:-4.05f-W,z=i%3*.95f-2.1f; if(Kits.Real) { m.Set(i%2==0?Kit.Cask:Kit.Barrel,x,0,z,i*50,1); m.Post(x,z,.90f,.03f,.29f,new[]{0xd9b25a,0xb98a4a,0xc97a3a,0xe0d2a0}[i%4],14); } else { m.Post(x,z,0,.95f,.36f,0x7d5638,12); m.Post(x,z,.93f,.03f,.31f,new[]{0xd9b25a,0xb98a4a,0xc97a3a,0xe0d2a0}[i%4],12); for(int k=0;k<2;k++) m.Post(x,z,.2f+k*.5f,.05f,.375f,Iron,12); } r.solids.Add(new(x,z,.5f)); } break;
                case Kind.Depot:
                    Go(-W*.7f,D); Bar(r,-1.9f,1.55f,4.4f,.6f,0x6b3527,Pine2); for(int i=0;i<10;i++) m.Post(-3.95f+i*.456f,1.55f,1.12f,1.05f,.018f,Brass,6); m.Box(-1.9f,2.2f,1.55f,4.4f,.1f,.12f,Walnut); r.work.Add((-1.4f,2.5f,180,0)); r.work.Add((-3.2f,2.5f,180,0)); Lettering.Write(m,"TICKETS",(a,b,c)=>P(a,b,1.46f-c),-1.9f,2.42f,.26f,1.8f,0xe9c877); m.Box(-1.9f,2.42f,1.52f,2.1f,.38f,.08f,0x3a2a26);
                    // The wall clock, stopped at train time.
                    Go(0,D); m.Post(1.6f,3.55f,1.5f,.01f,.01f,Walnut); m.Rod(P(1.6f,2.6f,3.66f),P(1.6f,2.6f,3.56f),.42f,.42f,Walnut,24); m.Rod(P(1.6f,2.6f,3.56f),P(1.6f,2.6f,3.53f),.35f,.35f,Linen,24); m.Box(1.51f,2.53f,3.51f,.2f,.035f,.02f,Black,0,0,35); m.Box(1.6f,2.45f,3.505f,.03f,.3f,.02f,Black); m.Box(1.6f,1.95f,3.6f,.36f,.6f,.12f,Walnut);
                    Go(W,D); Stove(r,3.9f,2.6f); Picture(m,2.55f,2.5f,.8f,1.0f,Paper,2); Go(0,0); Bench(r,4.4f,.6f,3.0f,180,3); Bench(r,4.4f,-1.9f,3.0f,0,3); Bench(r,-4.6f,-1.4f,3.0f,0,3); Go(.2f,.6f); if(Kits.Real) { m.Set(Kit.Trunk,1.4f,0,.9f,12,.55f); } else { m.Box(1.4f,.3f,.9f,.7f,.6f,.5f,Rust,0,12); } r.solids.Add(new(1.4f,.9f,.5f,.4f)); break;
            }
            Go(0,0); r.dressed=r.solids.Count; Dress(r,index,l.kind,flip); return r;
        }
    }
}
