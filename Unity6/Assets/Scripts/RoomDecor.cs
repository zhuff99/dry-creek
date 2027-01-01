using System;
using System.Collections.Generic;
using static DryCreek.Model;

namespace DryCreek
{
    // What each building looks like inside and whose belongings are in it.
    public static partial class Rooms
    {
        // Homes: how much wider and deeper than the cabin, the floor plan, and which way round it is.
        static readonly Dictionary<int,(float wide,float deep,char plan,int flip)> homes=new(){
            [19]=(1.8f,1.1f,'A',1),[20]=(1.1f,1.1f,'C',-1),[21]=(1.5f,1.3f,'B',1),[22]=(.8f,1f,'A',-1),[23]=(.9f,.9f,'B',-1),[24]=(1f,1f,'C',1),[25]=(1.9f,1.2f,'B',1),[26]=(2.1f,1.4f,'C',-1),
            [27]=(1.2f,1f,'A',1),[28]=(1.5f,1.2f,'C',1),[29]=(1.1f,1f,'A',-1),[30]=(1.3f,1.1f,'B',1),[31]=(.8f,.9f,'A',1),[32]=(.8f,.8f,'C',-1),[33]=(1f,1f,'B',-1),[34]=(1f,.9f,'C',1)};

        static Look LookOf(int index,Kind kind) => kind switch
        {
            Kind.Store=>new(){finish=Finish.Boards,a=0x8fa691,b=0x86a08b,trim=0x5a4030,weave=Green},
            Kind.Carpenter=>new(){finish=Finish.Battens,a=0xc99559,b=0xb98449,trim=0x6b4128,floor=Pale,rug=Rug.Stripes,weave=0x864a2c},
            Kind.Smithy=>new(){finish=Finish.Brick,a=0x8a5445,b=0x74463b,trim=0x3e2e2a,floor=Grey,rug=Rug.Hide,weave=0x5a4034},
            Kind.Sheriff=>new(){finish=Finish.Battens,a=0x9a8d78,b=0x8b7e6b,trim=0x4a3a30,floor=Grey,rug=Rug.Hide,weave=0x8a5a38},
            Kind.Bank=>new(){finish=Finish.Paper,a=0x5f7d68,b=0x54715d,low=0x5f3a2a,trim=0x4a2c22,floor=Dark,rug=Rug.Bordered,weave=0x7a2f35},
            Kind.Barber=>new(){finish=Finish.Paper,a=0xdfe0d2,b=0xa9c0c4,low=0xe6dfcc,trim=0x6f4634,floor=Pale,check=0x4a4a50,rug=Rug.Stripes,weave=0x9c3a30},
            Kind.Saloon=>new(){finish=Finish.Paper,a=0x8a3437,b=0x7b2c31,low=0x5a3026,trim=0x40241d,floor=Ruddy,weave=Red},
            Kind.Hotel=>new(){finish=Finish.Paper,a=0xe0c794,b=0xd4b880,low=0x7a4a34,trim=0x5a3426,floor=Dark,rug=Rug.Bordered,weave=0x3f5a52},
            Kind.Land=>new(){finish=Finish.Plaster,a=0xe2d3ae,b=0xc9b78e,low=0x6c7450,trim=0x5a4030,floor=Pale,rug=Rug.Hide,weave=0x6a4630},
            Kind.Doctor=>new(){finish=Finish.Boards,a=0xdfe2d6,b=0xd0d6cb,trim=0x5d6d68,floor=Pale,rug=Rug.Braided,weave=0x5f7f8a},
            Kind.Gazette=>new(){finish=Finish.Brick,a=0xa8634c,b=0x935341,trim=0x4a3028,floor=Grey,rug=Rug.Stripes,weave=0x4a4a5a},
            Kind.Undertaker=>new(){finish=Finish.Paper,a=0x70627a,b=0x645770,low=0x3f3034,trim=0x2e2428,floor=Dark,rug=Rug.Bordered,weave=0x33303a},
            Kind.Cafe=>new(){finish=Finish.Boards,a=0xe8cf8c,b=0xdfc27c,trim=0x7a5638,floor=Pale,check=0x5f8f8a,rug=Rug.Stripes,weave=0xb8574a},
            Kind.Tailor=>new(){finish=Finish.Paper,a=0xdcb0a4,b=0xd2a296,low=0xe2d6bf,trim=0x7a4c3c,floor=Pale,rug=Rug.Braided,weave=0x4a6a7a},
            Kind.Feed=>new(){finish=Finish.Battens,a=0xb08d62,b=0x9c7b54,trim=0x5d4430,floor=Grey,rug=Rug.Stripes,weave=0x7a6a44},
            Kind.Church=>new(){finish=Finish.Boards,a=0xe9e5d6,b=0xdedacb,trim=0x6a4a38,floor=Honeyed,rug=Rug.Bordered,weave=0x7a2f35},
            Kind.School=>new(){finish=Finish.Plaster,a=0xe6dbbd,b=0xd2c6a4,low=0x5f7f68,trim=0x5a4030,floor=Honeyed,rug=Rug.Stripes,weave=0x3f6a72},
            Kind.Depot=>new(){finish=Finish.Battens,a=0xd0a765,b=0xc29957,trim=0x6b3527,floor=Grey,rug=Rug.Bordered,weave=0x5a3a30},
            _=>index switch
            {
                19=>new(){finish=Finish.Paper,a=0x9fb7bd,b=0x90abb3,low=0xe2d8c0,trim=0x6a4638,floor=Honeyed,rug=Rug.Stripes,weave=0x3f6a72},
                20=>new(){finish=Finish.Logs,floor=Ruddy,rug=Rug.Hide,weave=0x7a4a30},
                21=>new(){finish=Finish.Battens,a=0xd8ab6c,b=0xcb9c5c,trim=0x7a4a2c,floor=Pale,rug=Rug.Stripes,weave=0x5d6f43},
                22=>new(){finish=Finish.Boards,a=0xe4c37c,b=0xd9b56c,trim=0x7b4132,floor=Pale,check=0xa8574a,rug=Rug.Braided,weave=0xa8443c},
                23=>new(){finish=Finish.Paper,a=0x5c5a6a,b=0x51505f,low=0x3a2c2e,trim=0x2a2022,floor=Dark,rug=Rug.Bordered,weave=0x4a2f3a},
                24=>new(){finish=Finish.Logs,a=0x7f5a3e,b=0x8d6747,floor=Grey,rug=Rug.Hide,weave=0x9a6a42},
                25=>new(){finish=Finish.Plaster,a=0xe8c79a,b=0xd6ac7c,low=0xb0573a,trim=0x7a4a30,floor=Ruddy,rug=Rug.Diamonds,weave=0x2f6f74},
                26=>new(){finish=Finish.Paper,a=0x7c9478,b=0x6f886c,low=0x5a3324,trim=0x43261c,floor=Dark,rug=Rug.Bordered,weave=0x7a2f35},
                27=>new(){finish=Finish.Plaster,a=0xd9cfb6,b=0xc3b799,low=0x4e5f49,trim=0x4a3a30,floor=Honeyed,rug=Rug.Stripes,weave=0x4a4a5a},
                28=>new(){finish=Finish.Paper,a=0xc9b48c,b=0xbda67d,low=0x48615f,trim=0x4f3a30,floor=Dark,rug=Rug.Braided,weave=0x48615f},
                29=>new(){finish=Finish.Plaster,a=0xeadfc8,b=0xd8cbb0,low=0x8a3a30,trim=0x5a2c26,floor=Pale,rug=Rug.Bordered,weave=0xa8342c},
                30=>new(){finish=Finish.Boards,a=0xa97b52,b=0x9a6d46,trim=0x5a3a28,floor=Honeyed,rug=Rug.Hide,weave=0x4a3028},
                31=>new(){finish=Finish.Boards,a=0xe4e0d0,b=0xd8d3c2,trim=0x5e4a42,floor=Honeyed,rug=Rug.Braided,weave=0x5d6b52},
                32=>new(){finish=Finish.Battens,a=0xcfa25e,b=0xbf924f,trim=0x6b3527,floor=Grey,rug=Rug.Stripes,weave=0x6b3527},
                33=>new(){finish=Finish.Paper,a=0xe3cfa8,b=0xd8b7a4,low=0x7d9a8c,trim=0x7d4334,floor=Pale,rug=Rug.Braided,weave=0xa8627a},
                _=>new(){finish=Finish.Battens,a=0x94836d,b=0x7f6f5b,trim=0x4a3c30,floor=Grey,rug=Rug.Hide,weave=0x6a4a34}
            }
        };

        static void Pane(Model m,float x,float deep) { int from=m.points.Count; Window(m,x); for(int i=from;i<m.points.Count;i++) m.points[i]+=P(0,0,deep); }
        // A round-bellied stove with its pipe up the wall.
        static void Potbelly(Room r,float x,float z) { var m=r.model; if(Kits.Real) { Fit(m,Kit.Stove,x,0,z,0,.80f,3.42f,.80f); r.solids.Add(new(x,z,.6f)); return; } m.Post(x,z,0,.08f,.42f,Iron,14); m.Post(x,z,.18f,.42f,.24f,Iron,14,1.5f); m.Post(x,z,.60f,.42f,.36f,Iron,14,.6f); m.Post(x,z,1.0f,.07f,.27f,0x4a484f,14); m.Post(x,z,1.05f,2.35f,.09f,Iron,10); m.Box(x,.62f,z-.36f,.24f,.2f,.05f,0xff7626); r.solids.Add(new(x,z,.6f)); }

        // ---- Homes ----
        static void House(Room r,int index,int people,bool child,char plan,int flip)
        {
            var m=r.model; float W=r.wide,D=r.deep; int shell=m.points.Count,stood=m.Stood; var b=new Deco(r); float X=b.X;
            int[] quilts={0x3f6a72,0x8c3f36,0x5d6f43,0x6a4a72,0xa8733a}; float side=plan=='B'?1:-1;
            for(int i=0;i<people;i++) { bool kid=child && i==people-1; Bed(r,side*(X-1.23f-i*1.85f),(kid?2.42f:2.25f)+D,quilts[(index+i)%5],kid?.76f:1,1.22f); }
            float edge=X-2.05f-(people-1)*1.85f; int cloth=new[]{0x8c3f36,0x3f6a72,0x5d6f43,0x7a5a3a}[index%4],wood=new[]{Oak,Pine2,Walnut,0x7a4632}[index%4];
            if(plan=='B')
            {
                // A stone hearth with chairs drawn up to it, and a long table with benches.
                float hx=-(1.9f+.5f*W); if(Kits.Real) { RealFire(m,hx,3.02f+D); for(int i=0;i<7;i++) m.Rod(P(hx-.24f+i*.08f,.84f,3.06f+D),P(hx-.24f+i*.08f+m.Rand(-.05f,.05f),1.02f+m.Rand(0,.24f),3.09f+D),.06f,.005f,i%2==0?0xffb62e:0xff7626,6); } else { int from=m.points.Count; Fireside(m,false); for(int i=0;i<2;i++) for(int j=-2;j<=2;j++) m.Box(2.96f+j*.54f,2.751f+i*.366f,3.257f,.531f,.35f,m.Rand(.84f,.96f),new[]{0xc59565,0xb17c56,0xae8364,0xe5b67f}[(i+j+2)%4]); for(int i=0;i<9;i++) m.Rod(P(2.5f+i*.115f,.40f,2.95f),P(2.5f+i*.115f+m.Rand(-.06f,.06f),.62f+m.Rand(0,.28f),2.98f),.07f,.005f,i%2==0?0xffb62e:0xff7626,6); for(int i=from;i<m.points.Count;i++) m.points[i]+=P(hx-2.96f,0,D); } 
                r.solids.Add(new(hx,3.0f+D,1.55f,.8f)); r.work.Add((hx+.2f,1.72f+D,0,0)); if(edge-(hx+1.5f)>2.5f) Pane(m,(edge+hx+1.5f)/2,D);
                Lay(m,Rug.Braided,hx,.85f+D*.4f,3.2f,2.1f,cloth); b.Rocker(hx-1.0f,.95f+D*.5f,205,cloth); r.seats.Add((hx-1.0f,.95f+D*.5f,25,.52f)); Seat(r,hx+1.05f,.9f+D*.5f,335,wood);
                float tx=-(X-2.35f); Table(r,tx,-1.5f,1.9f,.95f,wood); Bench(r,tx,-2.45f,1.7f,0,2); Bench(r,tx,-.55f,1.7f,180,2); Plate(m,tx-.5f,-1.5f); Plate(m,tx+.45f,-1.42f); Crates(r,X-1.0f,-2.5f-D*.8f,.75f);
            }
            else
            {
                Stove(r,X-1.13f,2.75f+D); r.work.Add((X-2.15f,1.75f+D,30,0)); Pane(m,(X-1.9f-edge)/2+(people>1?.1f:-.2f),D);
                if(plan=='A')
                {
                    float tx=2.45f+.6f*W; Table(r,tx,-.65f,1.7f,1.15f,wood); Seat(r,tx-1.25f,-.6f,90); Seat(r,tx+1.27f,-.7f,270); Seat(r,tx,.32f,180); Plate(m,tx-.59f,-.65f); Plate(m,tx+.6f,-.65f); Plate(m,tx,-.32f);
                    float mx=-(3.05f+.7f*W),mz=-.7f-.5f*D; bool hide=index%2==0; Lay(m,hide?Rug.Hide:Rug.Bordered,mx,mz,hide?3.3f:2.9f,hide?2.5f:1.9f,hide?0x8a5a3a:cloth); Seat(r,mx+.72f,mz+.05f,250,Walnut); b.Rocker(mx-.72f,mz+.1f,-75,cloth); r.seats.Add((mx-.72f,mz+.1f,105,.52f)); Crates(r,-(X-.95f),-2.5f-D,.75f);
                }
                else
                {
                    // The table in the middle of everything on a braided rug.
                    Lay(m,Rug.Braided,0,.45f,4.6f,3.0f,cloth); Table(r,0,.45f,1.5f,1.5f,wood); Seat(r,-1.2f,.5f,90,index is 26 or 28?Red:0x6a3c2a); Seat(r,1.2f,.4f,270,index is 26 or 28?Red:0x6a3c2a); Seat(r,.05f,1.5f,180,index is 26 or 28?Red:0x6a3c2a); Plate(m,-.45f,.45f); Plate(m,.48f,.4f);
                    b.Rocker(X-1.25f,-1.75f,70,cloth); r.seats.Add((X-1.25f,-1.75f,250,.52f)); Crates(r,-(X-1.0f),-1.75f,.75f);
                }
            }
            if(flip>0) return; m.Flip(stood);
            for(int i=shell;i<m.points.Count;i+=3)
            {
                for(int k=0;k<3;k++) { var p=m.points[i+k]; m.points[i+k]=P(-p.X,p.Y,p.Z); var n=m.normals[i+k]; m.normals[i+k]=P(-n.X,n.Y,n.Z); }
                (m.points[i+1],m.points[i+2])=(m.points[i+2],m.points[i+1]); (m.normals[i+1],m.normals[i+2])=(m.normals[i+2],m.normals[i+1]);
            }
            for(int i=0;i<r.solids.Count;i++) { var s=r.solids[i]; r.solids[i]=new(-s.x,s.z,s.w,s.d); }
            void Over(List<(float x,float z,int heading,float up)> list) { for(int i=0;i<list.Count;i++) { var a=list[i]; list[i]=(-a.x,a.z,(360-a.heading)%360,a.up); } }
            Over(r.seats); Over(r.work); Over(r.beds);
        }

        // The things people have collected. Left and right swap in homes that are built the other way round.
        static void Dress(Room r,int index,Kind kind,int flip)
        {
            var d=new Deco(r,flip); var m=r.model; float X=d.X,Z=d.Z,W=d.W,D=d.D; const float top=.846f,bar=1.131f;
            switch(kind)
            {
                case Kind.Saloon:
                    d.Buffalo(0,5.35f,2.55f); d.Pic(0,7.25f,2.55f,1.25f,.8f,Art.Horse,0); d.Longhorn(0,2.45f,2.85f); d.Sign(0,2.4f,1.85f,1.25f,.36f,"NO CREDIT",0x2a1a1a,0xe9c877,-3); d.Kegs(-8.65f,5.75f); d.Bucket(2.35f,5.95f,true); d.Firewood(0,5.0f,1.0f);
                    d.Pic(1,4.6f,2.25f,1.9f,1.2f,Art.Mesa); d.Deer(1,3.05f,2.45f); d.Luck(1,1.55f,2.05f); d.Pic(1,.1f,2.25f,.85f,1.15f,Art.Lady,0,2); d.Sconce(1,-.85f,2.1f);
                    d.Strings(2,4.75f,2.55f,2,8); d.Pic(2,3.2f,2.3f,1.7f,1.05f,Art.Cattle,1,-2); d.Pegs(2,1.4f,2.1f,5,3); d.Pic(2,-.25f,2.2f,.75f,1.0f,Art.Boxer,2,3); d.Pic(2,-.95f,1.9f,.5f,.66f,Art.Wanted,-1,-5);
                    d.Barrel(-8.8f,3.0f); d.Put(-8.8f,.90f,3.0f,Bit.Bottles); d.Crate(-8.75f,-.75f,14); d.Plant(8.95f,3.3f); d.Barrel(8.85f,-.75f,-1,.9f); d.Put(8.85f,.81f,-.75f,Bit.Lamp);
                    d.Spittoon(-4.9f,3.35f); d.Spittoon(.95f,3.4f); d.Spittoon(5.2f,-3.3f); d.Litter(-2.5f,3.2f,4.2f,.5f,46,Mess.Shells); d.Litter(-3.4f,-3.1f,1.2f,.7f,14,Mess.Shells); d.Litter(6.6f,.1f,1.1f,.5f,16,Mess.Shells); d.Litter(-6.3f,-.6f,.9f,.45f,6,Mess.Cards); d.Litter(4.1f,-3.1f,.6f,.4f,5,Mess.Coins);
                    d.Put(-6.4f,.81f,.6f,Bit.Cards,20); d.Put(-.95f,.81f,.75f,Bit.Bottles,40); d.Put(6.3f,.81f,1.05f,Bit.Lamp); d.Put(-3.1f,.81f,-2.6f,Bit.Money,70); d.Put(3.4f,.81f,-2.0f,Bit.Chess,24); d.Put(7.4f,.81f,-3.35f,Bit.Mug,130); d.Put(-.3f,bar,4.45f,Bit.Bottles); d.Put(-4.4f,bar,4.3f,Bit.Mug); d.Put(-6.6f,bar,4.4f,Bit.Jar); d.Cat(-8.4f,-5.1f,30,0x3a3236);
                    break;
                case Kind.Hotel:
                    d.Bookcase(0,-6.3f,1.5f,2.1f); d.Plant(-7.35f,3.3f); d.Plant(5.15f,5.1f,2); d.Put(-4.9f,bar,3.7f,Bit.Vase); d.Put(-3.6f,bar,3.75f,Bit.Ink); d.Pic(0,.75f,2.35f,1.5f,.95f,Art.Mesa,0); d.Sign(0,-.75f,2.65f,1.15f,.38f,"ROOMS",0x3a2a26,0xe9c877); d.Mirror(0,-1.15f,1.75f,.6f,.8f); d.Luggage(-.75f,3.6f,14); d.Side(1.7f,5.05f,Bit.Clock,0x7a2f35);
                    d.Pic(1,4.1f,2.25f,1.6f,1.0f,Art.Arch); d.Pic(1,2.4f,2.3f,.8f,1.05f,Art.Lady,0); d.Sconce(1,1.5f,2.15f); d.Pic(1,.3f,2.25f,1.5f,.95f,Art.Ship,1); d.Pic(2,1.1f,2.3f,1.3f,.9f,Art.Lake); d.Pic(2,-.35f,2.25f,.72f,.95f,Art.Gentleman,1); d.Sconce(0,4.35f,2.2f);
                    d.HatStand(-7.3f,1.7f); d.Side(-6.5f,-2.65f,Bit.Papers,-1,.32f); d.Rocker(-6.9f,.35f,-70,0x3f5a52); d.Cat(-4.35f,-1.25f,-20,0x8a8078); d.Side(7.2f,-1.4f,Bit.Lamp,0x7a2f35); d.Put(.6f,top,.15f,Bit.Vase); d.Put(3.25f,top,-2.05f,Bit.Candle); d.Luggage(6.9f,-4.2f,-20); d.Plant(-7.3f,-4.4f,2);
                    break;
                case Kind.Cafe:
                    d.Slates(0,-5.75f,2.2f,1.9f,1.7f,"TODAY","BEEF STEW","PEACH PIE","COFFEE"); d.Herbs(0,2.45f,2.95f,1.5f); d.Hutch(0,4.3f,0x6f9a92); d.Sacks(-7.0f,4.85f,4); d.Barrel(-7.1f,3.3f,0xe6dcc4); d.Churn(7.35f,3.55f); d.Cat(6.2f,3.35f,15,0xe0a45a);
                    d.Blanket(1,3.7f,2.15f,1.5f,1.2f,0xa8443c); d.Pic(1,1.9f,2.2f,1.2f,.85f,Art.Fruit); d.Ledge(1,.2f,1.95f,1.7f,Bit.Teapot,Bit.Plate,Bit.Jar,Bit.Cactus); d.Pegs(2,2.2f,2.05f,4,1); d.Pic(2,.7f,2.25f,.85f,1.05f,Art.Flowers,3); d.Pic(2,-.35f,2.1f,.6f,.45f,Art.Child,-1,5); d.Pans(2,3.75f,2.75f,3);
                    d.Put(-4.9f,bar,3.55f,Bit.Loaf); d.Put(-.1f,bar,3.5f,Bit.Eggs); d.Put(1.55f,bar,3.6f,Bit.Candy); d.Put(-5.2f,.865f,.85f,Bit.Vase); d.Put(-.2f,.865f,.55f,Bit.Teapot); d.Put(5.05f,.865f,.7f,Bit.Lamp); d.Put(-3.45f,.865f,-2.75f,Bit.Apples); d.Put(3.4f,.865f,-2.45f,Bit.Candle); d.Plant(-7.2f,-1.0f,1); d.Basket(7.2f,-.95f,0); d.Broom(2,3.0f); d.Litter(-3.2f,-3.3f,.8f,.5f,12,Mess.Shells); d.Boots(-7.1f,1.9f,200); break;
                case Kind.Church:
                    d.Slates(1,5.3f,2.1f,.95f,1.35f,"HYMNS","XII","XL","CIV"); d.Pic(2,5.3f,2.15f,.95f,1.25f,Art.Bird,1); foreach(float u in new[]{3.9f,1.6f,-.7f}) { d.Sconce(1,u,2.1f); d.Sconce(2,u,2.1f); } d.Blanket(1,2.75f,2.2f,1.1f,1.5f,0x7a2f35); d.Blanket(2,2.75f,2.2f,1.1f,1.5f,0x3f5a72); d.Pic(1,.45f,2.15f,.9f,1.15f,Art.Lake,3); d.Pic(2,.45f,2.15f,.9f,1.15f,Art.Certificate,1);
                    d.Plant(-5.55f,6.15f,2); d.Plant(5.55f,6.15f,2); d.Put(-2.7f,.2f,6.4f,Bit.Vase); d.Put(3.3f,1.13f,6.45f,Bit.Candle); d.Put(2.75f,1.13f,6.4f,Bit.Pile); d.Side(-3.7f,-4.6f,Bit.Money,Linen); d.HatStand(5.6f,-4.4f); d.Side(3.6f,-4.7f,Bit.Pile,-1); foreach(var (x,z) in new[]{(-1.55f,3.6f),(5.2f,2.1f),(-5.2f,.6f),(1.6f,-.9f),(-5.1f,-2.4f),(4.6f,-2.4f)}) d.Put(x,.49f,z,Bit.Glasses,x*9); d.Litter(-2.4f,5.2f,.7f,.2f,8,Mess.Petals); d.Boots(-5.7f,-4.6f,160,0x3a2a26); break;
                case Kind.School:
                    d.Sign(0,-.4f,3.12f,5.2f,.24f,"A B C D E F G H I J K L M N O P",0xe6dcc4,0x3a2a26); d.Pic(0,4.75f,2.45f,1.5f,.95f,Art.Flag,-1); d.Bookcase(0,5.1f,1.7f,1.35f,Oak); d.Put(4.75f,1.40f,5.25f,Bit.Globe); d.Put(5.5f,1.40f,5.25f,Bit.Trophy); d.Firewood(0,-4.25f,1.0f);
                    d.Pic(1,2.6f,2.15f,2.1f,1.5f,Art.Map,1); d.Pic(1,.95f,2.2f,.7f,.9f,Art.Gentleman,2); d.Pegs(1,-.35f,1.65f,3,2); d.Pic(2,3.7f,2.35f,.6f,.45f,Art.Child,-1,-4); d.Pic(2,2.95f,2.15f,.6f,.45f,Art.Child,-1,6); d.Pic(2,2.2f,2.4f,.55f,.45f,Art.Flowers,-1,-3); d.Pic(2,1.3f,2.2f,.8f,.62f,Art.Buffalo,3); d.Ledge(2,.0f,1.9f,1.5f,Bit.Books,Bit.Jar,Bit.Pile);
                    d.Put(2.05f,top,3.8f,Bit.Apples); d.Put(-3.75f,.71f,1.8f,Bit.Pile,10); d.Put(-.55f,.71f,.12f,Bit.Papers,-12); d.Put(2.25f,.71f,-1.5f,Bit.Ink,9); d.Put(-3.5f,.71f,-1.5f,Bit.Apples); d.Stool(4.35f,4.35f); d.At(4.35f,4.35f,()=>m.Post(0,0,.52f,.48f,.15f,Linen,12,.05f)); d.Litter(-5.2f,-3.6f,.8f,.5f,7,Mess.Blocks); d.Litter(4.2f,-2.9f,1.0f,.7f,5,Mess.Papers); d.Put(5.9f,0,-3.4f,Bit.Doll); d.Plant(6.15f,.9f,1); d.Bucket(-6.25f,2.6f); break;
                case Kind.Bank:
                    d.Pic(0,-5.7f,2.4f,.95f,1.2f,Art.Gentleman,0); d.Clock(0,-.75f,2.5f); d.Pic(0,-3.3f,2.6f,.85f,.65f,Art.Map,1); d.Bookcase(0,.95f,1.6f,2.0f,Walnut,true); d.Pic(0,2.75f,2.35f,1.0f,.75f,Art.Certificate,1); d.Plant(2.75f,4.6f); d.Sconce(0,3.65f,2.1f);
                    d.Pic(1,3.4f,2.3f,.8f,1.05f,Art.Lady,0); d.Pic(1,1.5f,2.3f,1.8f,1.1f,Art.Train,0); d.Sconce(1,.2f,2.1f); d.Pic(2,2.3f,2.3f,1.5f,.95f,Art.Lake,0); d.Pic(2,.8f,2.25f,.8f,.6f,Art.Map,1); d.Sconce(2,3.3f,2.1f);
                    Lay(m,Rug.Bordered,4.5f,-.35f,3.6f,3.0f,0x3f5a52); d.Put(-5.4f,bar,2.75f,Bit.Scales); d.Put(-3.9f,bar,2.7f,Bit.Ink); d.Put(-2.2f,bar,2.8f,Bit.Money); d.Put(.6f,bar,2.75f,Bit.Pile); d.Put(5.1f,top,-.5f,Bit.Lamp); d.HatStand(6.3f,1.75f); d.Plant(-6.3f,-.9f); d.Spittoon(-3.2f,-1.3f); d.Side(-6.3f,-3.3f,Bit.Papers); d.Litter(5.3f,3.2f,.7f,.3f,4,Mess.Coins); d.Put(4.4f,0,3.45f,Bit.Money,20); d.Luggage(2.6f,-1.9f,30); break;
                case Kind.Sheriff:
                    d.Bookcase(0,-5.65f,1.2f,1.9f,Oak,true); Potbelly(r,2.0f,4.15f); d.Firewood(0,.65f,.9f); d.Clock(0,.05f,2.6f); d.Pic(0,.85f,2.3f,.5f,.66f,Art.Wanted,-1,4); d.Broom(0,-.7f);
                    d.Pic(1,3.1f,2.3f,1.4f,.9f,Art.Flag,1); d.Deer(1,1.7f,2.35f); d.Pic(1,.65f,2.25f,.52f,.7f,Art.Wanted,-1,-4); d.Pic(1,.0f,2.0f,.52f,.7f,Art.Wanted,-1,3); d.Pegs(1,-.05f,1.45f,2,0); d.Pic(2,.9f,2.2f,1.2f,.8f,Art.Map,1); d.Horseshoe(2,-.1f,2.2f);
                    d.Put(-2.6f,top,1.6f,Bit.Mug); d.Put(-3.7f,top,1.5f,Bit.Papers); d.Saddle(-5.35f,-1.35f,80); d.Spittoon(-1.75f,.75f); d.Boots(1.9f,1.0f,130); d.Litter(1.2f,2.4f,.5f,.4f,5,Mess.Cards); d.Side(6.0f,-3.4f,Bit.Chess); d.Crate(5.9f,.3f,8,Bit.Loaf); d.Litter(1.5f,3.2f,.9f,.3f,5,Mess.Soot); d.Put(-5.7f,.83f,-3.5f,Bit.Lamp); d.Cat(-3.9f,-2.6f,40,0x8a7a6a); break;
                case Kind.Doctor:
                    d.Pic(0,3.85f,2.25f,.85f,1.2f,Art.Letters,1); d.Pic(1,2.5f,2.15f,1.05f,1.45f,Art.Chart,1); d.Pic(1,1.2f,2.3f,.8f,.6f,Art.Certificate,0); d.Pic(1,-.2f,2.25f,.75f,.95f,Art.Lady,2); d.Screen(-4.5f,3.75f,0,0x8fb0a8); d.Washstand(1,.35f); d.Bookcase(2,3.0f,1.7f,2.1f); d.Pegs(2,.9f,2.05f,3,4); d.Pic(2,-.25f,2.2f,.8f,.55f,Art.Ship,1);
                    d.Put(2.85f,top,1.75f,Bit.Skull); d.Put(3.95f,top,1.65f,Bit.Brass); d.Put(3.5f,top,1.5f,Bit.Glasses); d.Side(-2.45f,-1.5f,Bit.Vase,Linen); d.Side(-2.05f,2.7f,Bit.Bottles,Linen,.30f); d.Plant(2.15f,4.05f,0); d.Plant(5.2f,-2.7f,1); d.Bucket(-2.45f,.35f); d.Rocker(4.9f,-1.0f,60,0x5f7f8a); d.Litter(-4.6f,-.5f,.5f,.3f,3,Mess.Papers); break;
                case Kind.Barber:
                    d.Tub(-4.55f,3.15f,0); d.Sign(0,-4.55f,2.6f,1.9f,.42f,"HOT BATHS",0x9c3a30,0xf4e6c4); d.Bucket(-3.15f,2.2f); d.Pegs(1,2.5f,2.1f,3,5); d.Pic(1,1.05f,2.25f,.8f,1.05f,Art.Boxer,2,2); d.Pic(1,.0f,2.15f,.6f,.8f,Art.Gentleman,1); d.Boots(-5.35f,2.05f,40); d.HatStand(4.9f,3.85f); d.Clock(0,3.65f,2.5f); d.Pic(2,2.6f,2.25f,1.4f,.95f,Art.Horse,1); d.Pic(2,1.1f,2.25f,.8f,1.05f,Art.Boxer,0,-2); d.Pic(2,.1f,2.1f,.55f,.7f,Art.News,-1,4);
                    d.Litter(-1.9f,1.3f,.9f,.6f,60,Mess.Hair); d.Litter(1.7f,1.3f,.9f,.6f,42,Mess.Hair); d.Spittoon(-.15f,.35f); d.Side(5.25f,-.45f,Bit.Papers); d.Plant(5.3f,1.4f); d.Broom(0,4.15f,-8); d.Put(-3.9f,.49f,-1.6f,Bit.Papers,12); d.Side(-5.3f,-.4f,Bit.Pipe,-1,.32f); break;
                case Kind.Gazette:
                    d.Bookcase(0,2.2f,1.5f,2.0f,Oak,true); d.Sign(0,4.4f,2.65f,1.9f,.40f,"PRINT SHOP",0x2f2a30,0xe9c877); d.Clock(0,4.4f,1.95f); d.Barrel(5.25f,3.9f,0x1f1a20,.85f); d.Stack(-5.25f,.75f,.95f,4); d.Stack(-5.3f,-.05f,.55f,-9); d.Stack(-4.4f,.3f,.36f,20); d.Stack(5.2f,-2.75f,.8f,7); d.Stack(2.6f,-1.6f,.45f,-14);
                    d.Pic(1,3.1f,2.3f,.75f,1.0f,Art.News,1); d.Pic(1,2.1f,2.15f,.75f,1.0f,Art.News,-1,-3); d.Ledge(1,.6f,1.95f,1.5f,Bit.Ink,Bit.Jar,Bit.Candle); d.Pic(2,3.3f,2.25f,.7f,.95f,Art.News,-1,3); d.Pic(2,2.35f,2.2f,.7f,.95f,Art.News,-1,-4); d.Pic(2,1.3f,2.25f,.8f,1.0f,Art.Gentleman,1); d.Pegs(2,.15f,2.0f,2,5);
                    d.Put(4.0f,top,1.5f,Bit.Mug); d.Put(2.95f,top,1.75f,Bit.Glasses); d.Litter(-1.6f,-.5f,1.5f,.7f,9,Mess.Papers); d.Litter(-2.3f,0,1.1f,.3f,5,Mess.Soot); d.Litter(3.4f,.6f,.9f,.35f,5,Mess.Papers); d.Crate(-5.1f,-2.6f,10,Bit.Pile); d.Cat(1.0f,-.6f,-30,0x2e2a30); d.Spittoon(4.95f,.7f); break;
                case Kind.Undertaker:
                    d.Pic(0,1.0f,2.35f,.95f,.72f,Art.Snow,2); d.Drape(1,2.4f,2.95f,2.6f,0x4a2f4a); d.Pic(1,.35f,2.25f,.8f,1.0f,Art.Gentleman,2); d.Clock(0,-2.25f,2.45f); d.Side(-2.3f,3.75f,Bit.Candle,0x2e2830); d.Side(-4.9f,3.85f,Bit.Vase,0x2e2830); d.Plant(5.2f,4.0f,2); d.Tools(2,2.5f,2.15f,5,1); d.Lumber(2,.45f,1.9f); d.Pic(2,-.2f,2.25f,.75f,.55f,Art.Certificate,1); d.Pic(0,-3.6f,2.35f,1.1f,.8f,Art.Ship,2);
                    d.Litter(2.7f,1.1f,1.5f,.7f,30,Mess.Shavings); d.HatStand(-5.25f,-1.0f); d.Side(3.5f,-1.4f,Bit.Books,0x4a2f4a); d.Put(2.0f,top+.03f,2.2f,Bit.Box); d.Litter(-3.9f,1.55f,1.0f,.2f,7,Mess.Petals); d.Crate(-5.0f,-2.8f,-9,Bit.Candle); d.Broom(0,1.75f); d.Cat(-3.6f,-.9f,160,0x26222a); break;
                case Kind.Tailor:
                    d.Pic(0,-1.65f,2.3f,.72f,1.0f,Art.Dress,3); d.Pic(0,-.65f,2.3f,.72f,1.0f,Art.Dress,3,-2); d.Mirror(2,2.75f,1.45f,.95f,2.2f,Walnut); d.Pic(2,1.4f,2.2f,.55f,1.45f,Art.Scroll,-1); d.Pegs(2,.2f,2.0f,3,1); d.Screen(4.6f,-1.9f,-14,0x8fae9e); d.Pegs(1,2.35f,2.1f,4,2); d.Ledge(1,.55f,1.95f,1.5f,Bit.Yarn,Bit.Box,Bit.Teapot);
                    d.Basket(-5.35f,.35f,1); d.Basket(-1.1f,3.85f,1); d.Side(-5.2f,3.7f,Bit.Teapot,0xa8627a); d.Plant(5.25f,4.0f,2); d.Litter(-3.0f,.6f,1.6f,.5f,30,Mess.Scraps); d.Put(-3.55f,top,1.45f,Bit.Yarn); d.Cat(-3.3f,-.7f,20,0xd9c8ae); d.Dresser(0,-2.55f,Oak,false,Bit.Yarn,Bit.Box); d.Put(1.0f,0,.35f,Bit.Yarn); break;
                case Kind.Land:
                    d.Bookcase(0,-4.75f,1.4f,2.2f,Walnut,true); d.Longhorn(0,1.15f,2.7f); d.Plant(1.05f,4.05f,1); d.Put(3.15f,2.11f,4.2f,Bit.Globe); d.Put(4.4f,2.11f,4.2f,Bit.Trophy); d.Pic(1,2.9f,2.25f,1.5f,.95f,Art.Buffalo,1); d.Pic(1,1.4f,2.3f,.75f,.55f,Art.Certificate,0); d.Pegs(1,.2f,2.0f,3,6); d.Pic(2,2.9f,2.25f,1.4f,.95f,Art.Arch,3); d.Pic(2,1.2f,2.2f,1.2f,.85f,Art.Map,-1,-2); d.Rifle(2,-.1f,2.4f,4);
                    d.Transit(4.7f,-1.5f); d.Side(-5.25f,2.5f,Bit.Lamp); d.Put(-1.35f,top,1.6f,Bit.Mug); d.Put(-2.35f,top,1.55f,Bit.Papers,14); d.Litter(-3.4f,.6f,.5f,.4f,3,Mess.Papers); d.Barrel(5.2f,2.6f,0x7a5a3a,.8f); d.Boots(-5.3f,-.6f,60); d.Spittoon(.35f,.7f); d.Stool(2.5f,1.2f); d.Put(2.5f,.53f,1.2f,Bit.Pile); break;
                case Kind.Feed:
                    d.Slates(0,-5.95f,2.2f,1.15f,1.35f,"SEED","BRAN","OATS"); d.WagonWheel(0,-1.7f); d.Horseshoe(0,-.65f,2.35f); d.Longhorn(0,.9f,2.55f); d.Sign(0,4.3f,2.75f,2.7f,.46f,"HAY & GRAIN",0x4a3a2a,0xe9d8a4); d.Sacks(1.25f,4.4f,5); d.Tools(1,2.6f,2.25f,6,0); d.Pegs(1,.35f,2.0f,3,4); d.Pic(2,2.6f,2.25f,1.5f,.95f,Art.Cattle,1); d.Tools(2,.6f,2.2f,4,4);
                    d.Hay(-6.15f,1.4f,90); d.Hay(6.1f,1.3f,90); d.Hay(6.15f,2.65f,90); d.Saddle(2.9f,.6f,25); d.Litter(0,0,3.8f,2.6f,90,Mess.Straw); d.Litter(5.2f,1.8f,.9f,1.4f,40,Mess.Straw); d.Cat(3.0f,3.0f,-15,0x8f7a62); d.Bucket(-2.0f,2.4f); d.Broom(0,-.0f); d.Put(-4.9f,bar,3.1f,Bit.Jar); d.Put(-3.95f,bar,3.05f,Bit.Papers); d.Crate(3.9f,-3.6f,-12,Bit.Eggs); d.Sacks(-4.0f,-3.4f,3,0xd8caa0); break;
                case Kind.Depot:
                    d.Slates(0,.2f,2.3f,1.25f,1.3f,"TRAINS","EAST","WEST"); d.Pic(0,3.15f,2.3f,1.35f,1.0f,Art.Track,1); d.Pic(1,3.3f,2.3f,1.7f,1.05f,Art.Train,1); d.Pic(1,1.7f,2.2f,.85f,1.1f,Art.Arch,-1,-2); d.Pegs(1,.3f,2.0f,3,1); d.Pic(2,2.5f,2.3f,1.1f,.8f,Art.Ship,3); d.Pic(2,1.0f,2.25f,.85f,1.1f,Art.Lake,-1,3); d.Clock(2,-.1f,2.2f);
                    d.MailSacks(.25f,4.2f); d.Luggage(-6.1f,.95f,80); d.Crate(6.2f,-3.7f,-8,Bit.Jar); d.Put(-1.75f,bar,2.75f,Bit.Brass); d.Put(-2.7f,bar,2.7f,Bit.Papers); d.Put(-4.9f,bar,2.75f,Bit.Lamp); d.HatStand(6.6f,2.35f); d.Spittoon(2.35f,-.75f); d.Put(5.4f,.49f,-1.9f,Bit.Papers,20); d.Put(3.5f,.49f,.6f,Bit.Box); d.Firewood(0,4.55f,1.0f); d.Luggage(-3.5f,.5f,-24); d.Boots(-6.5f,-2.6f,130); d.Barrel(-6.4f,-3.6f,-1,.9f); d.Litter(2.9f,-3.0f,.9f,.4f,4,Mess.Papers); break;
                case Kind.House: Belongings(r,d,index); break;
            }
        }

        static void Belongings(Room r,Deco d,int index)
        {
            var m=r.model; float X=d.X,Z=d.Z,W=d.W,D=d.D; const float top=.846f; float tx=2.45f+.6f*W,hx=-(1.9f+.5f*W),lx=-(X-2.35f);
            switch(index)
            {
                case 19: // The storekeepers and their boy.
                    d.Pic(0,-1.95f,2.2f,.6f,.45f,Art.Child,-1,-5); d.Pic(0,-1.25f,2.45f,.6f,.45f,Art.Child,-1,4); d.Pic(0,-4.6f,2.5f,.62f,.8f,Art.Photograph,1); d.Hutch(2,1.75f,0x7f9aa0); d.Pans(0,X-2.55f,2.75f,2); d.Pic(1,1.6f,2.3f,1.3f,.9f,Art.Snow,0); d.Pic(1,.2f,2.25f,.7f,.9f,Art.Flowers,3); d.Dresser(0,-.35f,Oak,false,Bit.Candy,Bit.Clock); d.Pic(0,-.3f,2.2f,.7f,.8f,Art.Sampler,3);
                    d.Litter(-.9f,.7f,.9f,.6f,9,Mess.Blocks); d.Put(-1.9f,0,.3f,Bit.Toy,25); d.Put(tx,top,-.95f,Bit.Vase); d.Crate(X-1.0f,-3.4f,12,Bit.Jar); d.Sacks(X-.95f,-2.2f,3); d.Boots(-1.5f,-3.4f,30); d.Cat(-3.8f,-2.1f,70,0xc98a4a); break;
                case 20: // A builder and a blacksmith.
                    d.Tools(1,.9f,2.25f,5,2); d.Pic(1,2.7f,2.4f,1.1f,.8f,Art.Horse,1); d.Horseshoe(0,-1.4f,2.55f); d.Horseshoe(0,-.95f,2.35f); d.Firewood(0,X-2.75f,1.2f); d.Ledge(0,X-2.75f,1.85f,1.3f,Bit.Mug,Bit.Jar,Bit.Candle); d.Dresser(2,1.55f,Oak,false,Bit.Box,Bit.Pipe); d.Pic(2,1.6f,2.2f,1.1f,.75f,Art.Mesa,3); d.WagonWheel(2,-.15f); d.Strings(0,-3.95f,2.65f,0,-12);
                    d.Put(.1f,top,.35f,Bit.Papers,18); d.Put(-.1f,top,.85f,Bit.Lamp); d.Boots(-1.6f,1.5f,20); d.Boots(-X+.75f,-3.0f,110); d.Coal(X-1.0f,-3.6f,0); d.Litter(-3.6f,-.4f,1.0f,.6f,16,Mess.Shavings); d.Stool(-3.4f,-1.1f); d.Easel(-2.9f,-3.2f,20,Art.Map); break;
                case 21: // The carpenter and his girl.
                    d.Pic(0,X-1.1f,2.45f,1.1f,.75f,Art.Cattle,3); d.Pic(0,X-2.9f,2.2f,.6f,.45f,Art.Child,-1,5); d.Tools(1,1.6f,2.2f,5,1); d.Hutch(0,-(X-1.0f),0xc9925a); d.Dresser(2,.9f,Pine2,true,Bit.Doll,Bit.Candle); d.Put(hx-.7f,1.96f,3.0f+D,Bit.Clock); d.Put(hx+.6f,1.96f,3.0f+D,Bit.Toy); d.Mantel(hx,Art.Snow,3);
                    // A chair that isn't finished yet.
                    d.At(2.7f,-1.2f,()=>{ foreach(int s in new[]{-1,1}) { m.Box(s*.45f,.60f,0,.10f,.08f,.75f,Pine2); foreach(int t in new[]{-1,1}) m.Rod(P(s*.45f,.58f,t*.10f),P(s*.62f,0,t*.32f),.032f,.03f,Pine2,6); } m.Box(0,.68f,0,1.5f,.06f,.34f,Honey); TownBuild.Chair(m,0,0,.70f,0xd8ab72); },12,.8f,.45f);
                    d.Litter(2.7f,-1.2f,1.4f,.9f,46,Mess.Shavings); d.Lumber(2,-.55f,1.1f); d.Litter(X-2.3f,1.0f,.6f,.3f,6,Mess.Blocks); d.Put(lx,top,-1.5f,Bit.Apples); d.Cat(hx+.2f,.6f,10,0x9a8a78); break;
                case 22: // The cook from Finch's Kitchen, and the town dog's bed.
                    d.Herbs(0,-2.35f,2.95f,1.8f); d.Pans(0,X-2.5f,2.7f,3); d.Hutch(2,1.5f,0xb8574a); d.Pic(1,1.8f,2.25f,1.0f,.75f,Art.Fruit,3); d.Pic(1,.5f,2.2f,.6f,.72f,Art.Sampler,1); d.Sacks(X-.9f,-2.9f,3); d.Basket(X-2.1f,-2.9f,0); d.Churn(-.85f,Z-.45f); d.Barrel(-1.75f,Z-.55f,0xe6dcc4,.85f); d.Put(tx,top,-.95f,Bit.Loaf); d.Put(tx-.1f,top,-.55f,Bit.Eggs);
                    d.At(-1.75f,1.3f,()=>{ m.Post(0,0,0,.16f,.40f,0xa07a48,16,1.1f); m.Post(0,0,.12f,.05f,.36f,0x8a4a40,16); m.Box(.75f,.03f,-.1f,.18f,.05f,.05f,Linen,0,30); },0,.45f); d.Ledge(0,-(X-1.2f),2.35f,1.4f,Bit.Jar,Bit.Candle,Bit.Vase); d.Plant(-X+.65f,.75f,1); break;
                case 23: // The undertaker, who reads a good deal.
                    d.Bookcase(0,-(X-.95f),1.4f,2.3f); d.Put(hx-.8f,1.96f,3.0f+D,Bit.Skull); d.Put(hx+.7f,1.96f,3.0f+D,Bit.Candle); d.Mantel(hx,Art.Ship,2); d.Bookcase(1,1.7f,1.4f,2.1f); d.Pic(0,X-1.2f,2.45f,.75f,.95f,Art.Gentleman,2); d.Dresser(2,1.0f,Walnut,true,Bit.Clock,Bit.Candle); d.Drape(2,-.1f,2.95f,.9f,0x4a2f3a);
                    d.Side(2.6f,-1.2f,Bit.Chess,-1,.42f); d.Stool(1.75f,-1.1f,Walnut); d.Stool(3.45f,-1.3f,Walnut); d.HatStand(X-.8f,-1.4f); d.Put(lx-.1f,top,-1.5f,Bit.Candle); d.Plant(1.2f,Z-.55f); d.Cat(hx+.1f,.7f,200,0x26222a); d.Put(lx+.7f,top,-1.65f,Bit.Pile); break;
                case 24: // The sheriff.
                    d.Deer(0,-2.35f,2.4f); d.Rifle(0,X-2.7f,2.55f); d.Rifle(0,X-2.7f,2.2f); d.Pegs(1,1.2f,2.05f,3,0); d.Pic(1,2.7f,2.4f,1.3f,.85f,Art.Flag,2); d.Dresser(2,1.45f,Oak,true,Bit.Trophy,Bit.Pipe); d.Firewood(0,X-2.7f,1.0f); d.Longhorn(2,-.05f,2.35f); d.Barrel(-(X-.75f),-3.35f); d.Put(-(X-.75f),.9f,-3.35f,Bit.Lamp); d.Saddle(-2.6f,-2.2f,-30);
                    d.Put(.35f,top,.95f,Bit.Mug); d.Put(-.15f,top,.05f,Bit.Chess); d.Boots(-2.1f,1.35f,-20); d.Washstand(1,.0f); d.Side(X-.85f,-.75f,Bit.Papers,-1,.3f); d.Cat(X-2.3f,-2.4f,-50,0x8a7a6a); d.Bucket(X-.7f,-3.6f); d.Litter(-.2f,-1.3f,.7f,.3f,8,Mess.Shells); break;
                case 25: // Three Ortegas: a barber, a deputy and the best garden in town.
                    d.Strings(0,.05f,2.75f,1,-8); d.Herbs(1,1.7f,2.9f,2.2f); d.Hutch(0,-(X-1.0f),0x3f8088); d.Put(hx-.9f,1.96f,3.0f+D,Bit.Cactus); d.Put(hx,1.96f,3.0f+D,Bit.Candle); d.Put(hx+.9f,1.96f,3.0f+D,Bit.Vase); d.Mantel(hx,Art.Arch,4); d.Blanket(0,X-2.2f,2.45f,1.4f,.95f,0xb0453a); d.Pic(0,X-.75f,2.45f,.6f,.75f,Art.Lady,3); d.Blanket(2,1.5f,2.15f,1.5f,1.2f,0x2f6f74); d.Dresser(2,-.05f,Pine2,false,Bit.Cactus,Bit.Vase);
                    d.Plant(-(X-.6f),.95f,2); d.Basket(2.6f,-1.0f,0); d.Side(3.4f,-1.8f,Bit.Teapot,0xb0453a); d.Stool(2.6f,-2.1f); d.Stool(4.2f,-1.5f); d.Plant(X-.65f,-1.5f,1); d.Put(lx,top,-1.5f,Bit.Radish); d.Put(lx-.05f,top,-1.2f,Bit.Apples); d.Boots(1.9f,.8f,30); break;
                case 26: // The banker's money, on show.
                    d.Pic(0,-(X-1.23f),2.5f,1.0f,1.25f,Art.Gentleman,0); d.Bookcase(0,-2.75f,1.8f,2.5f); d.Pic(1,1.8f,2.3f,1.7f,1.1f,Art.Lake,0); d.Pic(1,.2f,2.3f,.8f,1.05f,Art.Lady,0); d.Clock(0,X-2.35f,2.6f); d.Bookcase(2,1.5f,1.5f,2.5f); d.Sconce(2,.45f,2.1f); d.Sconce(0,-4.15f,2.15f); d.Pic(2,-.2f,2.3f,.9f,.7f,Art.Horse,0); d.Plant(X-2.5f,Z-.55f);
                    d.Dresser(1,.1f,Walnut,false,Bit.Trophy,Bit.Vase); d.Plant(-(X-.65f),-3.2f,2); d.Side(X-2.6f,-2.0f,Bit.Lamp,0x7a2f35); d.Globe(X-.9f,-3.3f); d.Put(.05f,top,.75f,Bit.Candle); d.Put(0,top,.1f,Bit.Money,20); d.HatStand(-2.9f,-2.8f); d.Rocker(X-3.7f,-1.7f,-70,0x3f5a52); d.Cat(-2.3f,-.9f,30,0xe6dfd2); break;
                case 27: // The newspaper comes home with them.
                    d.Pic(0,-1.55f,2.45f,.6f,.8f,Art.News,-1,-4); d.Pic(0,X-2.35f,2.45f,.6f,.8f,Art.News,-1,3); d.Pic(0,-3.0f,2.5f,1.0f,.7f,Art.Train,1); d.Pic(1,1.9f,2.3f,.62f,.82f,Art.News,-1,4); d.Pic(1,1.1f,2.1f,.62f,.82f,Art.News,-1,-3); d.Pic(1,.2f,2.25f,.75f,.55f,Art.Map,1); d.Bookcase(2,1.6f,1.6f,2.2f,Oak,true); d.Stack(X-.8f,-2.5f,.95f,6); d.Stack(X-.85f,-3.4f,.5f,-10); d.Stack(-.75f,Z-.5f,.7f,4); d.Stack(X-1.7f,-3.3f,.3f,25);
                    d.Put(tx-.05f,top,-1.0f,Bit.Ink); d.Put(tx+.1f,top,-.62f,Bit.Papers,30); d.Litter(1.2f,-2.2f,.9f,.5f,6,Mess.Papers); d.Litter(-2.2f,.9f,.8f,.5f,5,Mess.Papers); d.Put(-(3.05f+.7f*W),0,-2.5f,Bit.Pile,12); d.Pegs(2,.1f,2.05f,3,3); d.Boots(-2.0f,-3.3f,-30); d.Side(-(X-.7f),.75f,Bit.Lamp,-1,.3f); break;
                case 28: // The doctor's study.
                    d.Bookcase(0,X-3.1f,1.5f,2.4f); d.Pic(0,-2.2f,2.4f,.85f,1.15f,Art.Chart,1); d.Bookcase(1,.55f,1.6f,2.2f); d.Pic(1,2.3f,2.35f,1.3f,.9f,Art.Ship,1); d.Fish(0,-(X-1.25f),2.5f); d.Dresser(2,1.7f,Walnut,false,Bit.Skull,Bit.Brass); d.Pic(2,1.7f,2.2f,.8f,.6f,Art.Certificate,0); d.Pic(2,.4f,2.2f,.7f,.9f,Art.Bird,3); d.Plant(X-.65f,.35f); d.Side(X-2.4f,-2.1f,Bit.Pipe,-1,.34f); d.Globe(-(X-.8f),-3.4f);
                    d.Put(-.05f,top,.1f,Bit.Pile,10); d.Put(.1f,top,.85f,Bit.Lamp); d.Put(-1.9f,0,-.8f,Bit.Pile,30); d.Put(-2.4f,0,-1.1f,Bit.Pile,-20); d.Plant(X-.7f,-3.4f,1); d.HatStand(-2.9f,-2.6f); d.Cat(-3.2f,.6f,50,0x7a746e); break;
                case 29: // A section foreman and a tailor.
                    d.Pic(0,-1.5f,2.25f,.55f,1.5f,Art.Scroll,-1); d.Pic(0,X-2.35f,2.25f,.55f,1.5f,Art.Scroll,-1); d.Ledge(1,1.6f,1.95f,1.6f,Bit.Teapot,Bit.Abacus,Bit.Vase); d.Pic(1,.3f,2.25f,1.0f,.7f,Art.Train,1); d.Pic(0,-3.9f,2.5f,1.2f,.75f,Art.Bird,2); d.Hutch(2,1.6f,0x8a3a30); d.Screen(-1.15f,Z-.55f,0,0xe6d8b4); d.Dresser(2,-.12f,Walnut,false,Bit.Abacus,Bit.Candle);
                    d.Put(tx+.05f,top,-.95f,Bit.Teapot); d.Basket(-(X-.6f),.75f,1); d.Basket(X-.7f,-2.6f,2); d.Plant(X-.7f,-3.5f,2); d.Litter(-2.5f,.9f,.6f,.4f,10,Mess.Scraps); d.Stool(X-2.0f,-2.9f,0x8a3a30); d.Put(X-2.0f,.53f,-2.9f,Bit.Yarn); d.Boots(-1.0f,-3.2f,10); d.Tools(2,-.2f,2.3f,2,2); break;
                case 30: // Horse people.
                    d.Pic(0,X-1.6f,2.45f,1.5f,.95f,Art.Horse,1); d.Mantel(hx,Art.Cattle,3); d.Horseshoe(0,-(X-.6f),2.7f); d.Horseshoe(0,-(X-1.2f),2.55f); d.Pegs(1,1.5f,2.1f,4,0); d.Tools(1,.1f,2.0f,2,4); d.Saddle(2.4f,-1.1f,18); d.Saddle(3.9f,-1.9f,-24); d.Dresser(2,.85f,Oak,false,Bit.Trophy,Bit.Lamp); d.Longhorn(2,.9f,2.4f); d.Hay(X-1.1f,-.55f,0); d.Put(hx-.8f,1.96f,3.0f+D,Bit.Trophy); d.Put(hx+.7f,1.96f,3.0f+D,Bit.Toy);
                    d.Barrel(-(X-.7f),Z-.65f,0xd9b25a); d.Firewood(0,-(X-1.75f)-.05f,.75f); d.Litter(3.0f,-1.4f,1.6f,.8f,36,Mess.Straw); d.Boots(1.4f,1.2f,20); d.Boots(-(X-.7f),.6f,90,0x3f2c26); d.Put(lx,top,-1.5f,Bit.Mug); d.Put(lx+.1f,top,-1.25f,Bit.Loaf); d.Bucket(1.35f,Z-.5f); break;
                case 31: // The parsonage. Not much, and all of it neat.
                    d.At(-1.6f,Z-.04f,()=>{ m.Box(0,2.45f,0,.09f,.85f,.05f,Walnut); m.Box(0,2.6f,0,.5f,.09f,.05f,Walnut); }); d.Bookcase(2,1.55f,1.4f,2.1f,Oak); d.Pic(1,1.7f,2.25f,.9f,1.1f,Art.Lake,1); d.Pic(1,.45f,2.2f,.6f,.72f,Art.Sampler,1); d.Side(-1.55f,Z-.65f,Bit.Pile,Linen); d.Put(tx,top,-.95f,Bit.Candle); d.Plant(X-.7f,-3.0f,2); d.Washstand(0,X-2.45f); d.Strings(0,-(X-1.2f),2.7f,0,10); d.Put(tx+.1f,top,-.6f,Bit.Glasses,20); d.Pic(2,.05f,2.2f,.6f,.75f,Art.Photograph,1); d.Boots(-1.9f,1.5f,0,0x2e2628); break;
                case 32: // Walter Pike sets his clocks by the train.
                    foreach(var (u,y) in new[]{(-1.65f,2.6f),(-2.5f,2.3f),(X-2.45f,2.55f)}) d.Clock(0,u,y); d.Clock(1,.9f,2.45f); d.Clock(1,.3f,2.15f); d.Pic(1,2.1f,2.35f,1.5f,.95f,Art.Train,1); d.Pic(0,-3.6f,2.5f,1.1f,.75f,Art.Train,3); d.Dresser(2,1.35f,Oak,false,Bit.Clock,Bit.Lamp); d.Pic(2,1.4f,2.15f,1.2f,.85f,Art.Track,-1); d.Pegs(2,.05f,2.0f,2,3); d.Firewood(0,X-2.5f,.9f);
                    d.Put(-.05f,top,.9f,Bit.Clock); d.Put(.1f,top,.1f,Bit.Brass); d.MailSacks(-(X-.95f),-3.3f); d.Side(X-2.35f,-1.9f,Bit.Pipe,-1,.32f); d.Luggage(X-1.0f,-3.3f,-12); d.Cat(-2.4f,-.7f,-10,0xa86a3a); d.Sign(0,-2.1f,3.1f,1.6f,.24f,"MIND THE TRAIN",0x6b3527,0xf0d9a4); break;
                case 33: // The schoolteacher.
                    d.Bookcase(0,-(X-.95f),1.4f,2.3f,Oak); d.Bookcase(1,1.55f,1.6f,2.2f,Oak); d.Put(hx-.8f,1.96f,3.0f+D,Bit.Globe); d.Put(hx,1.96f,3.0f+D,Bit.Books); d.Put(hx+.8f,1.96f,3.0f+D,Bit.Vase); d.Mantel(hx,Art.Bird,3); d.Dresser(2,1.1f,Pine2,true,Bit.Vase,Bit.Box); d.Pic(0,X-1.2f,2.45f,.85f,1.05f,Art.Flowers,3); d.Pic(2,-.1f,2.25f,.8f,.6f,Art.Child,3); d.Plant(1.15f,Z-.55f,2);
                    d.Easel(3.0f,-1.4f,-15,Art.Arch); d.Side(2.1f,-1.0f,Bit.Jar); d.Litter(2.8f,-1.9f,.6f,.3f,5,Mess.Papers); d.Plant(X-.65f,-1.3f); d.Put(lx-.1f,top,-1.5f,Bit.Teapot); d.Put(lx+.7f,top,-1.6f,Bit.Pile,9); d.Basket(hx+1.75f,1.85f,1); d.Cat(hx+.15f,.65f,-15,0xd8cbb4); break;
                default: // Two cowhands who have never once swept.
                    d.Longhorn(0,-1.5f,2.55f); d.Pic(1,1.9f,2.3f,.75f,1.0f,Art.Boxer,-1,-5); d.Pic(1,.9f,2.2f,.52f,.7f,Art.Wanted,-1,6); d.Pic(0,-3.9f,2.4f,1.1f,.75f,Art.Cattle,-1,-3); d.Strings(0,X-2.5f,2.65f,2,14); d.Pegs(2,1.5f,2.1f,4,2); d.Barrel(X-.75f,.9f); d.Put(X-.75f,.9f,.9f,Bit.Bottles); d.Crate(X-2.55f,Z-.65f,6); d.Saddle(-2.5f,-2.0f,35);
                    d.Put(.0f,top,.35f,Bit.Cards,15); d.Put(.15f,top,.95f,Bit.Bottles,30); d.Litter(0,-.9f,1.7f,.5f,9,Mess.Cards); d.Litter(-.3f,-1.6f,1.6f,.8f,26,Mess.Shells); d.Boots(-2.0f,.9f,-40); d.Boots(-3.4f,.3f,65,0x3f2c26); d.Boots(X-2.7f,-3.3f,10,0x7a5238); d.Litter(X-2.2f,1.6f,.8f,.5f,18,Mess.Straw); d.Spittoon(1.9f,-.8f); d.Bucket(-(X-.6f),-.4f,true); d.Barrel(X-.75f,-3.3f,0x6f9aa6,.85f); d.WagonWheel(2,-.1f); d.Put(-2.7f,0,-3.3f,Bit.Bottles,70); break;
            }
        }

        // ---- The three shops ----
        // Extra things standing on a shop floor.
        static readonly Dictionary<Place,Country.Block[]> stock=new();
        static Country.Block[] Stock(Place kind) { if(!stock.TryGetValue(kind,out var list)) { Shop(kind); list=stock[kind]; } return list; }
        static void Outfit(Model m,Place kind)
        {
            var r=new Room(m){wide=Wide(kind),deep=Deep(kind)}; var d=new Deco(r); const float counter=1.187f; float z=1.31f+d.D;
            if(kind==Place.Store)
            {
                d.Sign(0,-2.25f,3.05f,2.0f,.34f,"DRY GOODS",0x2f4a44,0xe9d8a4); d.Sign(0,2.25f,3.05f,2.0f,.34f,"TOBACCO",0x7a2f2a,0xe9d8a4); d.Pans(1,3.6f,2.75f,4); d.Pic(1,2.0f,2.45f,.75f,1.0f,Art.Dress,-1,-2); d.Pic(1,.95f,2.35f,.75f,1.0f,Art.Train,-1,3); d.Strings(1,.1f,2.7f,1,6); d.Pegs(2,3.3f,2.5f,5,1); d.Pic(2,1.7f,2.4f,.9f,.7f,Art.Fruit,3); d.Clock(2,.7f,2.5f); d.Pic(2,-.2f,2.35f,.52f,.7f,Art.Wanted,-1,-4);
                d.Put(-5.0f,counter,z,Bit.Candy); d.Put(-4.2f,counter,z+.1f,Bit.Scales); d.Put(-.9f,counter,z+.05f,Bit.Eggs); d.Put(3.4f,counter,z,Bit.Loaf); d.Put(4.3f,counter,z+.1f,Bit.Candy); d.Put(5.1f,counter,z,Bit.Lamp);
                // Checkers on a barrel, bolts of cloth on a table and a cat who lives here.
                d.Barrel(-3.6f,-2.0f); d.Put(-3.6f,.9f,-2.0f,Bit.Chess,12); d.Stool(-4.45f,-1.75f); d.Stool(-2.75f,-2.3f); d.At(3.5f,-1.3f,()=>{ if(Kits.Real) RealTable(m,0,0,1.55f,1.0f,Oak,.755f); else { m.Box(0,.72f,0,1.5f,.07f,.95f,Oak); foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) m.Box(s*.66f,.35f,t*.38f,.08f,.70f,.08f,Oak); } for(int i=0;i<4;i++) m.Rod(P(-.55f+i*.24f,.86f,-.38f),P(-.55f+i*.24f,.86f,.34f),.105f,.105f,new[]{Red,0x4a6a8a,0xd9b25a,0x5f7a48}[i],12); m.Rod(P(-.43f,1.05f,-.36f),P(-.43f,1.05f,.36f),.105f,.105f,0xa8627a,12); m.Box(.55f,.80f,.1f,.30f,.10f,.42f,0x7a4632); },-8,.85f,.6f);
                d.Basket(2.2f,-2.4f,0); d.Broom(2,-.55f); d.Cat(4.75f,-2.75f,40,0xe0a45a); d.Litter(-3.7f,-1.3f,.8f,.4f,9,Mess.Shells);
            }
            else if(kind==Place.Workshop)
            {
                d.Tools(1,3.1f,2.45f,6,0); d.Tools(1,.7f,2.35f,4,3); d.Pic(2,3.6f,2.35f,1.3f,.95f,Art.Map,-1,-2); d.Pic(2,2.1f,2.35f,.6f,.45f,Art.Child,-1,5); d.Pic(2,1.0f,2.4f,1.1f,.75f,Art.Snow,3); d.Tools(2,-.1f,2.2f,2,5); d.Tools(0,-2.5f,2.95f,4,1); d.Clock(0,2.5f,2.85f); d.Lumber(1,-2.4f,3.2f);
                d.At(3.6f,-1.6f,()=>{ foreach(int s in new[]{-1,1}) { m.Box(s*.55f,.62f,0,.10f,.09f,.85f,Pine2); foreach(int t in new[]{-1,1}) m.Rod(P(s*.55f,.60f,t*.14f),P(s*.70f,0,t*.36f),.036f,.032f,Pine2,6); } for(int i=0;i<3;i++) m.Box(0,.70f,-.26f+i*.26f,2.0f,.06f,.24f,i==1?0xd8ab72:Honey,0,i-1); m.Box(.3f,.78f,.05f,.28f,.09f,.10f,Oak,0,14); m.Box(.28f,.86f,.05f,.05f,.10f,.06f,Walnut); m.Rod(P(-.5f,.76f,.2f),P(-.2f,.76f,-.1f),.02f,.02f,Honey,6); },10,1.1f,.62f);
                d.Litter(3.4f,-1.7f,1.7f,.9f,70,Mess.Shavings); d.Litter(-3.0f,-.6f,1.4f,.6f,24,Mess.Shavings); d.At(-3.3f,-.9f,()=>TownBuild.Chair(m,0,0,0,0xd8ab72),-150,.35f); d.Put(-4.8f,counter,z,Bit.Jar); d.Put(-3.9f,counter,z+.1f,Bit.Papers); d.Put(.5f,counter,z+.1f,Bit.Mug); d.Put(4.6f,counter,z,Bit.Lamp); d.Broom(2,-.75f); d.Bucket(5.9f,-3.9f);
            }
            else
            {
                d.WagonWheel(1,.3f,.62f); d.WagonWheel(1,-1.6f,.60f); d.Tools(1,3.0f,2.35f,6,3); d.Tools(2,3.2f,2.35f,5,0); d.Horseshoe(2,1.5f,2.5f); d.Horseshoe(2,1.0f,2.3f); d.Horseshoe(2,.5f,2.5f); d.Pic(2,-.2f,2.25f,.8f,.6f,Art.Horse,1); d.Longhorn(1,1.2f,2.45f); d.Coal(-5.4f,-3.2f,0); d.Barrel(5.7f,-3.4f,0x6f9aa6);
                d.At(5.6f,-2.1f,()=>{ m.Post(0,0,0,.62f,.30f,0x7d5638,12); foreach(float y in new[]{.10f,.44f}) m.Post(0,0,y,.05f,.315f,Iron,12); for(int i=0;i<9;i++) m.Rod(P(.20f*(float)Math.Cos(i*2.4f),.2f,.20f*(float)Math.Sin(i*2.4f)),P(.26f*(float)Math.Cos(i*2.4f),1.0f+.1f*(i%4),.26f*(float)Math.Sin(i*2.4f)),.018f,.018f,i%3==0?0x8c98a0:Iron,6); },0,.42f);
                d.Litter(-2.6f,-.6f,2.2f,.9f,12,Mess.Soot); d.Litter(3.2f,-.4f,1.6f,.7f,8,Mess.Soot); d.Put(-4.6f,counter,z,Bit.Lamp); d.Put(4.8f,counter,z,Bit.Mug); d.Boots(-4.2f,-3.9f,30,0x2e2628); d.Stool(3.4f,-2.6f); d.Bucket(4.4f,-3.9f);
            }
            stock[kind]=r.solids.ToArray();
        }
    }
}
