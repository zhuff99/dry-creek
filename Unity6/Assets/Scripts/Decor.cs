using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Wall finishes, floors, pictures and all the odds and ends people keep around them.
    public static partial class Rooms
    {
        enum Finish { Logs, Boards, Paper, Plaster, Battens, Brick }
        enum Rug { Diamonds, Stripes, Braided, Hide, Bordered }
        sealed class Look
        {
            // The two wall colors, the lower part of the wall, the woodwork and the floor.
            public Finish finish; public int a=0x915032,b=0xa45e36,low=0x6b3f2c,trim=Walnut; public int[] floor=Honeyed; public int check=-1; public Rug rug; public int weave=Red;
        }
        static readonly int[] Honeyed={0xc47c46,0xb86c39,0xcd8950,0xb96e3e},Dark={0x7d4f35,0x744830,0x845639,0x6c432d},Pale={0xd8ab72,0xcf9f66,0xdfb57d,0xc8975f},Grey={0xa08a72,0x958069,0xab957b,0x8b7761},Ruddy={0xa25a3a,0x985235,0xad6340,0x8e4b31};

        // Boards, paper, plaster or brick over the inside of the log walls.
        static void Lining(Model m,Look k,float wide,float deep)
        {
            float back=3.69f+deep,side=4.985f+wide,drop=-.48f-deep*.3f,front=-3.76f-deep;
            if(k.check>=0)
            {
                // Painted squares worn through in places.
                const float s=.62f; int across=(int)Math.Ceiling(side/s),rows=(int)((back-front)/s)+1; bool soft=m.round; m.round=true;
                for(int i=-across;i<across;i++) for(int j=0;j<rows;j++)
                {
                    float x0=Math.Max(-side,i*s),x1=Math.Min(side,(i+1)*s),z0=back-(j+1)*s,z1=back-j*s; z0=Math.Max(front,z0); if(x1-x0<.05f || z1-z0<.05f || m.Rand(0,1)<.018f) continue;
                    int c=Mix(((i+j)&1)==0?k.check:0xe6dabb,0x8a6a4c,m.Rand(.04f,.20f)); m.Plank(P(x0,.004f,z0),P(x1,.004f,z0),P(x1,.004f,z1),P(x0,.004f,z1),c,V.UnitY);
                }
                m.round=soft;
            }
            if(k.finish==Finish.Logs) return;
            foreach(var (wall,a,b,top) in new[]{(0,-side,side,3.38f),(1,drop,back,3.36f),(2,drop,back,3.36f),(1,front,drop,.92f),(2,front,drop,.92f)})
            {
                V At(float u,float y,float o) => wall==0?P(u,y,back-o):wall==1?P(-side+o,y,u):P(side-o,y,u);
                V toward=wall==0?-V.UnitZ:wall==1?V.UnitX:-V.UnitX;
                void Face(float u0,float u1,float y0,float y1,float o,int c) { if(u1-u0>.004f && y1-y0>.004f) m.Plank(At(u0,y0,o),At(u1,y0,o),At(u1,y1,o),At(u0,y1,o),c,toward); }
                switch(k.finish)
                {
                    case Finish.Boards:
                    {
                        const float h=.21f; for(int j=0;j*h<top;j++) { float y=j*h,cut=a+(b-a)*m.Rand(.2f,.8f); foreach(var (u0,u1) in new[]{(a,cut-.005f),(cut+.005f,b)}) Face(u0,u1,y+.007f,Math.Min(top,y+h),0,Mix(k.a,k.b,m.Rand(0,1))); Face(a,b,y,Math.Min(top,y+.007f),0,Mix(k.b,Black,.45f)); }
                        break;
                    }
                    case Finish.Battens:
                    {
                        int n=Math.Max(1,(int)Math.Round((b-a)/.42f)); float w=(b-a)/n; for(int i=0;i<n;i++) { Face(a+i*w,a+(i+1)*w,0,top,0,Mix(k.a,k.b,m.Rand(0,1))); Face(a+i*w-.03f,a+i*w+.03f,0,top,.012f,Mix(k.b,Black,.28f)); }
                        break;
                    }
                    case Finish.Brick:
                    {
                        Face(a,b,0,top,0,0x9d8a78); const float h=.155f,w=.46f; int row=0;
                        for(float y=0;y<top-.03f;y+=h,row++) for(float u=a-(row%2)*w/2;u<b-.03f;u+=w) Face(Math.Max(a,u)+.009f,Math.Min(b,u+w)-.009f,y+.009f,Math.Min(top,y+h)-.007f,.006f,Mix(k.a,k.b,m.Rand(0,1)));
                        break;
                    }
                    case Finish.Plaster:
                    {
                        bool soft=m.round; m.round=true; Face(a,b,0,top,0,k.a);
                        // Hand-smoothed patches, and a few where the lath shows.
                        for(int i=0;i<(int)((b-a)*1.6f);i++) { float u=m.Rand(a+.4f,b-.4f),y=m.Rand(1.2f,3.1f),w=m.Rand(.25f,.8f),h=m.Rand(.12f,.4f); if(y+h>top || b-a<1.6f) continue; Face(Math.Max(a,u-w),Math.Min(b,u+w),y,Math.Min(top,y+h),.002f+.0006f*i,Mix(k.a,k.b,m.Rand(.12f,.42f))); }
                        m.round=soft; Face(a,b,0,Math.Min(top,.95f),.024f,k.low); Face(a,b,.95f,1.0f,.026f,Mix(k.low,Black,.3f)); break;
                    }
                    default:
                    {
                        // Striped paper with a sprig on every other stripe, over paneling.
                        bool soft=m.round; m.round=true; const float w=.30f; int i=0;
                        if(top>1) for(float u=a;u<b;u+=w,i++)
                        {
                            float r=Math.Min(b,u+w); Face(u,r,1.0f,top,0,i%2==0?k.a:k.b); if(r-u<w*.9f || i%2!=0) continue;
                            for(float y=1.28f+(i%4==0?0:.22f);y<top-.1f;y+=.44f) { float c=u+w/2; int ink=Mix(k.a,Gold,.42f); m.Plank(At(c-.045f,y,.003f),At(c,y+.075f,.003f),At(c+.045f,y,.003f),At(c,y-.075f,.003f),ink,toward); }
                        }
                        m.round=soft; Face(a,b,0,Math.Min(top,.98f),.02f,k.low);
                        int panels=Math.Max(1,(int)Math.Round((b-a)/.72f)); float pw=(b-a)/panels; for(int p=0;p<panels;p++) { Face(a+p*pw+.09f,a+(p+1)*pw-.09f,.20f,.80f,.024f,Mix(k.low,Black,.25f)); Face(a+p*pw+.13f,a+(p+1)*pw-.13f,.24f,.76f,.028f,Mix(k.low,0xffffff,.10f)); }
                        Face(a,b,.90f,1.0f,.045f,Mix(k.low,0xffffff,.16f)); break;
                    }
                }
                if(top>1) Face(a,b,3.24f,top,.035f,k.trim);
                Face(a,b,.0f,.13f,.045f,k.trim);
            }
        }

        // Ground coverings that aren't the old diamond runner.
        static void Lay(Model m,Rug rug,float x,float z,float w,float d,int color)
        {
            if(rug==Rug.Bordered) { for(int i=0;i<4;i++) m.Box(x,.012f+i*.004f,z,w-i*.34f,.02f,d-i*.34f,new[]{Mix(color,Black,.35f),color,Cream,Mix(color,Gold,.3f)}[i]); return; }
            if(rug==Rug.Stripes)
            {
                int n=(int)(w/.17f); for(int i=0;i<n;i++) m.Box(x-w/2+(i+.5f)*w/n,.016f,z,w/n+.002f,.024f,d,new[]{color,color,Cream,Mix(color,Black,.4f),Gold,Mix(color,Black,.4f),Cream}[i%7]);
                foreach(int s in new[]{-1,1}) for(int i=0;i<(int)(d/.1f);i++) m.Box(x+s*(w/2+.06f),.012f,z-d/2+.05f+i*.1f,.13f,.014f,.035f,Cream);
                return;
            }
            if(rug==Rug.Braided)
            {
                const int around=26; int rings=6; for(int k=0;k<rings;k++)
                {
                    float o=1-k/(float)rings,q=1-(k+1)/(float)rings; int c=new[]{color,Cream,Mix(color,Black,.35f),0xb98a4a,color,Cream}[k%6];
                    for(int i=0;i<around;i++) { float a=i*6.2832f/around,b=(i+1)*6.2832f/around; V R(float t,float s) => P(x+s*w/2*(float)Math.Cos(t),.022f,z+s*d/2*(float)Math.Sin(t)); m.Plank(R(a,o),R(b,o),R(b,q),R(a,q),(i&1)==0?c:Mix(c,Black,.13f),V.UnitY); }
                }
                return;
            }
            // A steer hide: neck to the east, a leg at each corner, darker along the back, with a few pale patches.
            const int parts=56; float Rim(float a)
            {
                float t=1; foreach(var (at,much,wide) in new[]{(.62f,.34f,.17f),(2.52f,.34f,.17f),(3.76f,.34f,.17f),(5.66f,.34f,.17f),(0,.20f,.24f),(3.14f,.10f,.10f)}) { float o=(float)Math.IEEERemainder(a-at,6.28318f)/wide; t+=much*(float)Math.Exp(-o*o); }
                return .74f*t+.018f*(float)Math.Sin(a*9)+.012f*(float)Math.Sin(a*17+1);
            }
            for(int k=0;k<3;k++) { float s=1-k*.30f; int c=Mix(color,Black,k*.13f); for(int i=0;i<parts;i++) { float a=i*6.28318f/parts,b=(i+1)*6.28318f/parts; V R(float t) => P(x+s*w/2*Rim(t)*(float)Math.Cos(t),.016f+k*.003f,z+s*(1-k*.12f)*d/2*Rim(t)*(float)Math.Sin(t)); m.Plank(P(x,.016f+k*.003f,z),R(a),R(b),R(b),c,V.UnitY); } }
            foreach(var (px,pz,size) in new[]{(-.24f,.14f,.13f),(.17f,-.17f,.11f),(.06f,.20f,.07f),(-.12f,-.20f,.08f),(.31f,.08f,.06f)}) for(int i=0;i<14;i++) { float a=i*.4488f,b=a+.4488f; V R(float t) { float q=size*(1+.22f*(float)Math.Sin(t*3+px*20)+.12f*(float)Math.Sin(t*5)); return P(x+px*w+q*w*.62f*(float)Math.Cos(t),.026f,z+pz*d+q*d*.62f*(float)Math.Sin(t)); } m.Plank(P(x+px*w,.026f,z+pz*d),R(a),R(b),R(b),Mix(color,0xefe2ca,.72f),V.UnitY); }
        }

        enum Art { Mesa,Lake,Horse,Gentleman,Lady,Flowers,Buffalo,Train,Ship,Snow,Map,Wanted,Sampler,Photograph,Certificate,Scroll,Arch,Letters,Boxer,Child,Fruit,News,Dress,Cattle,Bird,Track,Flag,Chart }
        enum Bit { Books,Jar,Vase,Plate,Candle,Teapot,Box,Bottles,Cactus,Apples,Skull,Pile,Mug,Loaf,Candy,Lamp,Clock,Ink,Money,Papers,Scales,Chess,Toy,Doll,Pie,Cards,Eggs,Globe,Brass,Glasses,Yarn,Pipe,Abacus,Trophy,Radish }
        enum Mess { Shavings,Straw,Papers,Hair,Shells,Cards,Scraps,Blocks,Petals,Soot,Coins }

        // Puts things on walls and floors. Everything is drawn at the origin facing south, then turned and moved into place.
        // Walls: 0 is the back, 1 the left and 2 the right. A flip of -1 swaps left and right for the whole room.
        sealed class Deco
        {
            public readonly Model m; readonly Room r; readonly int flip; public readonly float W,D,X,Z; int first;
            public Deco(Room room,int flip=1) { r=room; m=room.model; this.flip=flip; W=room.wide; D=room.deep; X=4.985f+W; Z=3.69f+D; }

            public void Hang(int wall,float u,Action draw,float tilt=0,float y=0)
            {
                first=m.points.Count; int stood=m.Stood; draw(); if(tilt!=0) Tip(first,tilt,y);
                if(flip<0) { if(wall==0) u=-u; else wall=3-wall; }
                m.Turn(first,wall==1?270:wall==2?90:0,wall==0?u:wall==1?-X:X,wall==0?Z:u,stood);
            }
            void Tip(int from,float degrees,float y)
            {
                float a=degrees*.0174533f,c=(float)Math.Cos(a),s=(float)Math.Sin(a);
                for(int i=from;i<m.points.Count;i++) { var p=m.points[i]; m.points[i]=P(p.X*c-(p.Y-y)*s,y+p.X*s+(p.Y-y)*c,p.Z); var n=m.normals[i]; m.normals[i]=P(n.X*c-n.Y*s,n.X*s+n.Y*c,n.Z); }
            }
            // Furniture that stands against a wall. Width runs along the wall.
            public void Against(int wall,float u,float w,float d,Action draw)
            {
                Hang(wall,u,draw); if(flip<0) { if(wall==0) u=-u; else wall=3-wall; }
                if(wall==0) r.solids.Add(new(u,Z-d/2,w/2+.12f,d/2+.14f)); else r.solids.Add(new((wall==1?-1:1)*(X-d/2),u,d/2+.14f,w/2+.12f));
            }
            // Something on the floor. w and d are half of what it blocks; leave them out for things you can walk over.
            public void At(float x,float z,Action draw,float yaw=0,float w=0,float d=0)
            {
                int from=m.points.Count,stood=m.Stood; draw(); if(flip<0) { x=-x; yaw=-yaw; }
                Yaw(from,yaw,x,z,stood); if(w<=0) return; if(d>0 && Math.Abs(Math.Sin(yaw*.0174533f))>.7) (w,d)=(d,w); r.solids.Add(new(x,z,w,d>0?d:-1));
            }
            void Yaw(int from,float yaw,float x,float z,int stood=int.MaxValue)
            {
                float a=yaw*.0174533f,c=(float)Math.Cos(a),s=(float)Math.Sin(a); for(int i=stood;m.stands!=null && i<m.stands.Count;i++) { var k=m.stands[i]; m.stands[i]=new(k.kit,P(k.at.X*c+k.at.Z*s+x,k.at.Y,-k.at.X*s+k.at.Z*c+z),k.turn-a,k.size,k.tone,k.pale); }
                for(int i=from;i<m.points.Count;i++) { var p=m.points[i]; m.points[i]=P(p.X*c+p.Z*s+x,p.Y,-p.X*s+p.Z*c+z); var n=m.normals[i]; m.normals[i]=P(n.X*c+n.Z*s,n.Y,-n.X*s+n.Z*c); }
            }
            public void Pic(int wall,float u,float y,float w,float h,Art art,int frame=0,float tilt=0) => Hang(wall,u,()=>Paint(y,w,h,art,frame),tilt,y);
            // Over a mantel, on the front of the chimney.
            public void Mantel(float u,Art art,int frame=1) { int from=m.points.Count; Pic(0,u,2.78f,1.15f,.72f,art,frame); for(int i=from;i<m.points.Count;i++) m.points[i]-=P(0,0,.90f); }
            // What the rancher keeps over the fire.
            public void Mantelpiece(float u) { Mantel(u,Art.Mesa,1); foreach(var (x,b) in new[]{(-1.05f,Bit.Candle),(1.0f,Bit.Clock)}) Put(u+x,1.96f,3.0f,b); }
            public void Put(float x,float y,float z,Bit bit,float yaw=0) => At(x,z,()=>Knick(bit,0,y,0),yaw);

            // ---- Pictures ----
            // Frame -1 is a sheet pinned to the wall. The painting is a stack of flat shapes measured from -1 to 1.
            void Paint(float y,float w,float h,Art art,int frame)
            {
                bool soft=m.round; float o=.012f;
                if(frame>=0) { int edge=new[]{Brass,Walnut,0x2e2529,0xa5713f,0x7c8a6a}[frame%5]; m.Box(0,y,-.03f,w+.17f,h+.17f,.06f,edge); m.Box(0,y,-.05f,w+.05f,h+.05f,.04f,Mix(edge,Black,.35f)); o=.072f; }
                m.round=true; float narrow=1;
                void Poly(int c,params float[] q) { o+=.0022f; V T(int i) => P(q[i*2]*w/2*narrow,y+q[i*2+1]*h/2,-o); for(int i=1;i+1<q.Length/2;i++) m.Plank(T(0),T(i),T(i+1),T(i+1),c,-V.UnitZ); }
                void Rect(int c,float x0,float y0,float x1,float y1) => Poly(c,x0,y0,x1,y0,x1,y1,x0,y1);
                void Oval(int c,float x,float t,float rx,float ry) { var q=new float[28]; for(int i=0;i<14;i++) { q[i*2]=x+rx*(float)Math.Cos(i*.4488f); q[i*2+1]=t+ry*(float)Math.Sin(i*.4488f); } Poly(c,q); }
                void Line(int c,float x0,float y0,float x1,float y1,float t) { float dx=x1-x0,dy=y1-y0,l=(float)Math.Sqrt(dx*dx+dy*dy); dx*=t/l; dy*=t/l; Poly(c,x0-dy,y0+dx,x1-dy,y1+dx,x1+dy,y1-dx,x0+dy,y0-dx); }
                void Word(string text,float t,float tall,int c) { o+=.002f; float b=o; Lettering.Write(m,text,(a,q,k)=>P(a,q,-b-k),0,y+t*h/2,tall*h,w*.84f,c); }
                void Pine(float x,float t,float s,int c) { Poly(c,x-s*.42f,t,x+s*.42f,t,x,t+s*1.3f); Poly(c,x-s*.32f,t+s*.5f,x+s*.32f,t+s*.5f,x,t+s*1.6f); }
                switch(art)
                {
                    case Art.Mesa: Rect(0xe7a25c,-1,-1,1,1); Rect(0xf0c47e,-1,-.2f,1,.35f); Oval(0xfbe3a6,.42f,.38f,.15f,.15f*w/h); Poly(0xb06a5e,-1,-.15f,-1,.2f,-.72f,.25f,-.6f,-.15f); Poly(0x9c4f3c,-.35f,-.2f,-.28f,.42f,.22f,.42f,.32f,-.2f); Poly(0x7f3c33,-.05f,-.2f,0,.42f,.22f,.42f,.32f,-.2f); Rect(0xb9713f,-1,-1,1,-.2f); Poly(0x8f5233,-1,-1,-1,-.5f,-.1f,-.75f,.4f,-1); Line(0x46603f,-.66f,-.9f,-.66f,-.35f,.035f); Line(0x46603f,-.8f,-.6f,-.66f,-.6f,.03f); break;
                    case Art.Lake: Rect(0x9cc0cc,-1,-1,1,1); Poly(0x5f7486,-1,-.1f,-.45f,.7f,.1f,-.1f); Poly(0xe9eef0,-.62f,.45f,-.45f,.7f,-.29f,.45f,-.45f,.38f); Poly(0x4d6273,-.2f,-.1f,.4f,.55f,1,-.1f); Poly(0xe3eaee,.24f,.36f,.4f,.55f,.57f,.36f,.4f,.30f); Rect(0x3f7486,-1,-.62f,1,-.1f); Rect(0x7fb0b8,-.6f,-.3f,.1f,-.26f); Rect(0x56703f,-1,-1,1,-.62f); for(int i=0;i<5;i++) Pine(-.9f+i*.17f,-.7f+(i%2)*.07f,.34f,i%2==0?0x2f4d3a:0x3a5a41); Pine(.82f,-.75f,.5f,0x2f4d3a); break;
                    case Art.Horse: Rect(0xcaa572,-1,-1,1,1); Rect(0xa9814f,-1,-1,1,-.62f); { int c=0x6a3a26,k=0x2c1c1a; foreach(float x in new[]{-.42f,-.28f,.20f,.34f}) Line(c,x,-.1f,x+.02f,-.78f,.045f); Oval(c,-.03f,.02f,.48f,.30f); Poly(c,.18f,.1f,.42f,.0f,.66f,.62f,.46f,.72f); Poly(c,.48f,.74f,.58f,.50f,.86f,.34f,.92f,.44f,.66f,.76f); Poly(k,.16f,.24f,.28f,.22f,.52f,.78f,.44f,.78f); Poly(k,-.48f,.14f,-.42f,.2f,-.66f,-.45f,-.72f,-.3f); Poly(c,.5f,.72f,.56f,.92f,.61f,.72f); } break;
                    case Art.Gentleman: Rect(0x40352f,-1,-1,1,1); Oval(0x5d4c3f,0,.1f,.8f,.8f); Poly(0x23222a,-.85f,-1,-.6f,-.35f,0,-.1f,.6f,-.35f,.85f,-1); Poly(0xe9e2cf,-.2f,-.2f,.2f,-.2f,0,-.72f); Poly(0x7a2f35,-.07f,-.28f,.07f,-.28f,0,-.7f); Oval(0xd9a47c,0,.24f,.30f,.40f); Poly(0x4a3a30,-.32f,.34f,-.26f,.66f,.1f,.74f,.32f,.5f,.3f,.34f,.2f,.52f,-.16f,.5f); Poly(0x574439,-.28f,.12f,.28f,.12f,.2f,-.18f,0,-.28f,-.2f,-.18f); foreach(int s in new[]{-1,1}) Oval(0x241c1c,s*.11f,.30f,.03f,.03f); break;
                    case Art.Lady: Rect(0x59655c,-1,-1,1,1); Oval(0x7b8676,0,.1f,.84f,.85f); Poly(0x7a3440,-.8f,-1,-.5f,-.4f,-.15f,-.22f,.15f,-.22f,.5f,-.4f,.8f,-1); Oval(0x4b2e25,0,.36f,.36f,.42f); Oval(0x4b2e25,0,.80f,.17f,.15f); Rect(0xe2b08d,-.09f,-.3f,.09f,0); Oval(0xe6b793,0,.22f,.25f,.36f); Poly(0x4b2e25,-.27f,.36f,-.02f,.62f,0,.44f); Poly(0x4b2e25,.27f,.36f,.02f,.62f,0,.44f); foreach(int s in new[]{-1,1}) Oval(0x2a1d1c,s*.09f,.22f,.025f,.03f); Oval(Gold,0,-.36f,.05f,.05f); break;
                    case Art.Flowers: Rect(0x3b4a48,-1,-1,1,1); Rect(0x6d4a34,-1,-1,1,-.55f); for(int i=0;i<7;i++) Line(0x55764a,0,-.1f,-.55f+i*.18f,.32f+(i%3)*.18f,.018f); for(int i=0;i<8;i++) { float x=-.58f+i*.166f,t=.30f+(i*5%4)*.14f; int c=new[]{0xd8574a,0xf0c45a,0xe9e2d2,0xc77a9a}[i%4]; Oval(c,x,t,.13f,.13f*w/h); Oval(Mix(c,Black,.35f),x,t,.045f,.045f*w/h); } Poly(0x8fa9b0,-.18f,-.72f,-.28f,-.3f,-.14f,.02f,.14f,.02f,.28f,-.3f,.18f,-.72f); break;
                    case Art.Buffalo: Rect(0xd9b98a,-1,-1,1,1); Rect(0xb9a05c,-1,-1,1,-.05f); Rect(0x9b8a4e,-1,-1,1,-.5f); foreach(var (x,t,s) in new[]{(-.62f,.02f,.5f),(.7f,.05f,.42f),(.0f,-.38f,1.0f)}) { int c=Mix(0x4a3024,0xb9a05c,(1-s)*.5f); foreach(float k in new[]{-.3f,-.2f,.14f,.24f}) Line(c,x+k*s,t,x+k*s,t-.34f*s,.035f*s); Oval(c,x-.04f*s,t+.06f*s,.40f*s,.22f*s); Oval(Mix(c,Black,.2f),x+.2f*s,t+.18f*s,.24f*s,.30f*s); Oval(Mix(c,Black,.35f),x+.42f*s,t+.0f,.13f*s,.17f*s); Line(0xe6dcc4,x+.42f*s,t+.12f*s,x+.52f*s,t+.26f*s,.022f*s); } break;
                    case Art.Train: Rect(0xd8c39a,-1,-1,1,1); Poly(0x9a8a6c,-1,-.3f,-.5f,.2f,.1f,-.1f,.6f,.3f,1,-.3f); Rect(0x8a7448,-1,-1,1,-.42f); for(int i=0;i<5;i++) Oval(Mix(0xf0ead8,0xa89c88,i*.2f),.32f-i*.28f,.42f+i*.10f,.10f+i*.045f,.11f+i*.05f); Rect(0x2a2a30,-.15f,-.35f,.62f,.05f); Rect(0x7a2f2a,-.55f,-.38f,-.12f,.36f); Rect(0xe9c877,-.44f,.0f,-.24f,.24f); Poly(0x2a2a30,.36f,.05f,.30f,.36f,.50f,.36f,.44f,.05f); Oval(Brass,.10f,.08f,.07f,.1f); Poly(0x7a2f2a,.6f,-.35f,.62f,-.2f,.86f,-.56f,.6f,-.56f); foreach(float x in new[]{-.4f,-.1f,.18f,.46f}) { Oval(0x7a2f2a,x,-.42f,.11f,.11f*w/h); Oval(0x2a2a30,x,-.42f,.04f,.04f*w/h); } Rect(0x4a3a34,-1,-.66f,1,-.60f); break;
                    case Art.Ship: Rect(0xb7c4c0,-1,-1,1,1); Oval(0xd9dcd0,.5f,.55f,.4f,.18f); Rect(0x3e6a73,-1,-1,1,-.35f); for(int i=0;i<6;i++) Rect(0x7fa5a6,-.9f+i*.32f,-.55f-(i%3)*.12f,-.72f+i*.32f,-.52f-(i%3)*.12f); Poly(0x5a3a2a,-.55f,-.2f,-.42f,-.5f,.40f,-.5f,.62f,-.16f); foreach(var (x,t) in new[]{(-.28f,.62f),(.04f,.80f),(.34f,.58f)}) { Line(0x4a3226,x,-.25f,x,t+.06f,.014f); Poly(0xeee4cc,x-.15f,-.1f,x+.13f,-.1f,x+.17f,t*.45f,x-.11f,t*.45f); Poly(0xe0d3b6,x-.11f,t*.5f,x+.13f,t*.5f,x+.10f,t,x-.08f,t); } break;
                    case Art.Snow: Rect(0x5c6f8c,-1,-1,1,1); Rect(0xd59a78,-1,-.2f,1,.12f); Oval(0xf5ecd2,-.55f,.6f,.10f,.10f*w/h); Poly(0xc9d3df,-1,-.1f,-.3f,.3f,.3f,.02f,.8f,.34f,1,.1f,1,-.4f,-1,-.4f); Rect(0xe8edf1,-1,-1,1,-.32f); for(int i=0;i<3;i++) Pine(-.86f+i*.2f,-.42f,.42f,0x35514a); Rect(0x6b4230,-.12f,-.6f,.56f,-.12f); Poly(0xf3f5f6,-.22f,-.14f,-.02f,.24f,.46f,.24f,.66f,-.14f); Rect(0xf6c96a,.02f,-.42f,.18f,-.22f); Rect(0x3e2822,.30f,-.6f,.44f,-.24f); Rect(0x7d5a4a,.34f,.12f,.42f,.42f); Oval(0xb9bfca,.44f,.56f,.09f,.10f); break;
                    case Art.Arch: Rect(0x9cc3cc,-1,-1,1,1); Rect(0xe3c795,-1,-.3f,1,.05f); Poly(0xb3573a,-.9f,-.4f,-.7f,.5f,-.38f,.62f,-.36f,-.4f); Poly(0xb3573a,.36f,-.4f,.4f,.6f,.7f,.4f,.86f,-.4f); Poly(0xc0663f,-.62f,.44f,-.4f,.74f,.42f,.72f,.62f,.42f,.36f,.38f,-.34f,.38f); Poly(0x94442f,-.42f,-.4f,-.40f,.42f,-.34f,.38f,-.30f,-.4f); Rect(0xb98652,-1,-1,1,-.4f); Poly(0x4f8790,-.3f,-1,-.06f,-.4f,.08f,-.4f,.3f,-1); Oval(0x5e7348,-.7f,-.55f,.13f,.10f); Oval(0x5e7348,.62f,-.62f,.16f,.11f); break;
                    case Art.Cattle: Rect(0xd8b487,-1,-1,1,1); Poly(0xa77a5c,-1,.1f,-.6f,.5f,-.2f,.2f,.3f,.55f,1,.1f); Rect(0xc09a62,-1,-1,1,.1f); for(int i=0;i<7;i++) { float x=-.8f+i*.26f,t=-.1f-(i*3%4)*.17f,s=.75f+(i*3%4)*.12f; int c=new[]{0x7a4028,0xe3d6be,0x4b2f26,0x9a5a34}[i%4]; foreach(float k in new[]{-.08f,.08f}) Line(c,x+k*s,t,x+k*s,t-.16f*s,.018f); Oval(c,x,t+.03f,.14f*s,.10f*s); Oval(c,x+.16f*s,t+.09f,.05f*s,.06f*s); Line(Linen,x+.10f*s,t+.18f,x+.24f*s,t+.18f,.012f); } break;
                    case Art.Bird: Rect(0xe4d9bd,-1,-1,1,1); Line(0x6b4a34,-1,-.42f,1,-.2f,.04f); Line(0x6b4a34,.3f,-.28f,.7f,.3f,.022f); Oval(0x5e7348,.7f,.3f,.14f,.09f); Oval(0x5e7348,.55f,.05f,.12f,.08f); Oval(0x3f6a8a,-.12f,.02f,.32f,.26f); Oval(0xb8683c,-.02f,-.05f,.2f,.18f); Oval(0x3f6a8a,.18f,.32f,.17f,.17f); Poly(0x2e4f6a,-.36f,.05f,-.85f,-.12f,-.8f,-.26f,-.28f,-.1f); Poly(0x2a2422,.33f,.36f,.33f,.28f,.48f,.31f); Oval(0x1f1a1a,.23f,.37f,.025f,.03f); break;
                    case Art.Map: Rect(0xe3d3a6,-1,-1,1,1); Poly(0xd2bd86,-.92f,-.8f,-.95f,.4f,-.5f,.85f,.4f,.7f,.92f,.86f,.85f,-.5f,.3f,-.88f); Line(0x5f8d9a,-.8f,.55f,-.2f,.2f,.03f); Line(0x5f8d9a,-.2f,.2f,.2f,-.25f,.03f); Line(0x5f8d9a,.2f,-.25f,.8f,-.45f,.03f); for(int i=0;i<4;i++) Poly(0x9a7a54,-.55f+i*.13f,.35f,-.48f+i*.13f,.52f,-.41f+i*.13f,.35f); for(int i=0;i<9;i++) { float a=-.75f+i*.17f; Line(0x9c3a30,a,-.45f+i*.1f,a+.1f,-.39f+i*.1f,.014f); } foreach(var (x,t) in new[]{(-.62f,-.38f),(.05f,.02f),(.68f,.42f),(.4f,-.6f)}) Oval(0x3a2a26,x,t,.035f,.035f*w/h); Poly(0x7a5a3a,.7f,-.78f,.76f,-.6f,.82f,-.78f,.76f,-.72f); break;
                    case Art.Wanted: Rect(0xe2cd9c,-1,-1,1,1); Rect(0xd3bb84,-1,-1,1,-.88f); Word("WANTED",.74f,.15f,0x3a2420); Rect(0xcdb27a,-.55f,-.34f,.55f,.5f); Oval(0x5b4236,0,.02f,.26f,.24f); Oval(0x3a2a26,0,.2f,.46f,.07f); Oval(0x3a2a26,0,.31f,.22f,.14f); Poly(0x3a2a26,-.45f,-.34f,-.3f,-.16f,.3f,-.16f,.45f,-.34f); Word("REWARD",-.54f,.11f,0x7a2f2a); Rect(0x5b4236,-.6f,-.76f,.6f,-.72f); break;
                    case Art.Sampler: Rect(0xe9dfc6,-1,-1,1,1); for(int i=0;i<11;i++) foreach(int s in new[]{-1,1}) Poly(i%2==0?0xa8443c:0x4d6f55,-.9f+i*.18f,s*.86f,-.84f+i*.18f,s*.93f,-.78f+i*.18f,s*.86f,-.84f+i*.18f,s*.79f); Word("HOME",.42f,.15f,0x3f5c6a); Word("SWEET",.02f,.15f,0xa8443c); Word("HOME",-.38f,.15f,0x3f5c6a); break;
                    case Art.Photograph: Rect(0xd8c7a3,-1,-1,1,1); Oval(0x8e7455,0,0,.80f,.86f); Oval(0xb39a74,0,0,.74f,.80f); foreach(var (x,t,s) in new[]{(-.24f,-.05f,1f),(.26f,-.12f,.92f)}) { Poly(0x4a382c,x-.26f*s,-.62f,x-.18f*s,t-.05f,x+.18f*s,t-.05f,x+.26f*s,-.62f); Oval(0xd9bf95,x,t+.17f,.12f*s,.17f*s); Oval(0x3b2b22,x,t+.29f,.13f*s,.08f*s); } break;
                    case Art.Certificate: Rect(0xeee4c8,-1,-1,1,1); foreach(int s in new[]{-1,1}) { Rect(0x7a6a4a,-.92f,s*.88f-.02f,.92f,s*.88f+.02f); Rect(0x7a6a4a,s*.92f-.012f,-.88f,s*.92f+.012f,.88f); } Word("CERTIFICATE",.5f,.13f,0x3a2f3a); for(int i=0;i<4;i++) Rect(0x7d7062,-.62f+(i==3?.2f:0),.18f-i*.18f,.62f-(i==3?.2f:0),.21f-i*.18f); Oval(0xc89a3a,.52f,-.58f,.13f,.13f*w/h); Poly(0xa8443c,.45f,-.66f,.42f,-.86f,.5f,-.8f,.52f,-.68f); break;
                    case Art.Scroll: Rect(0x7a3a34,-1,-1,1,1); Rect(0xb98a4a,-.90f,-.93f,.90f,.93f); narrow=.84f; Rect(0xe9e1cb,-1,-.9f,1,.9f); Poly(0xb9c0b4,-1,.1f,-.5f,.72f,-.1f,.2f,.2f,.55f,.7f,0,-1,0); Poly(0x7f8f88,-.3f,-.05f,.35f,.42f,1,-.05f); Rect(0xe9e1cb,-1,-.2f,1,-.03f); for(int i=0;i<3;i++) { float x=-.72f+i*.17f; Line(0x3d5a48,x,-.88f,x+.08f,.1f+i*.12f,.022f); for(int k=0;k<4;k++) Poly(0x4a6a52,x+.03f+k*.02f,-.6f+k*.22f,x+.34f,-.52f+k*.22f,x+.10f,-.48f+k*.22f); } Poly(0x5a4436,.3f,-.6f,.4f,-.68f,.72f,-.68f,.82f,-.58f); Rect(0xa8342c,.66f,.76f,.84f,.88f); break;
                    case Art.Letters: Rect(0xefe9d8,-1,-1,1,1); { string[] rows={"E","F P","T O Z","L P E D","P E C F D"}; float t=.68f; for(int i=0;i<5;i++) { Word(rows[i],t,.20f-i*.032f,0x231c1e); t-=.42f-i*.045f; } } break;
                    case Art.Boxer: Rect(0xd8c49c,-1,-1,1,1); Rect(0xb79d72,-1,-1,1,-.7f); Line(0x33262a,-.12f,-.2f,-.3f,-.76f,.10f); Line(0x33262a,.1f,-.2f,.3f,-.76f,.10f); Poly(0xd59f76,-.26f,-.24f,-.32f,.32f,.3f,.32f,.24f,-.24f); Rect(0xa8342c,-.28f,-.28f,.26f,-.18f); Oval(0xd59f76,0,.52f,.14f,.17f); Poly(0x33262a,-.15f,.55f,-.1f,.72f,.12f,.71f,.15f,.55f); Line(0x33262a,-.09f,.46f,.09f,.46f,.02f); Line(0xd59f76,-.28f,.24f,-.55f,.02f,.07f); Line(0xd59f76,-.55f,.02f,-.36f,.4f,.065f); Line(0xd59f76,.28f,.24f,.58f,.10f,.07f); Line(0xd59f76,.58f,.10f,.52f,.46f,.065f); Oval(0xd59f76,-.35f,.44f,.09f,.08f); Oval(0xd59f76,.52f,.5f,.09f,.08f); break;
                    case Art.Child: Rect(0xf0e8d2,-1,-1,1,1); Oval(0xe6b03a,.66f,.62f,.17f,.17f*w/h); for(int i=0;i<6;i++) Line(0xe6b03a,.66f+.24f*(float)Math.Cos(i*1.05f),.62f+.24f*(float)Math.Sin(i*1.05f)*w/h,.66f+.34f*(float)Math.Cos(i*1.05f),.62f+.34f*(float)Math.Sin(i*1.05f)*w/h,.014f); Poly(0xa8443c,-.8f,-.5f,-.8f,0,-.2f,0,-.2f,-.5f); Poly(0x4a5a7a,-.9f,0,-.5f,.42f,-.1f,0); Rect(0x3a2a26,-.58f,-.5f,-.42f,-.2f); Line(0x5e7348,-.95f,-.52f,.95f,-.56f,.03f); Oval(0x3a2a26,.35f,-.02f,.09f,.10f); Line(0x3a2a26,.35f,-.1f,.35f,-.34f,.018f); foreach(int s in new[]{-1,1}) { Line(0x3a2a26,.35f,-.34f,.35f+s*.10f,-.54f,.018f); Line(0x3a2a26,.35f,-.18f,.35f+s*.15f,-.1f,.018f); } break;
                    case Art.Fruit: Rect(0x4a3a34,-1,-1,1,1); Rect(0x8a5a3a,-1,-1,1,-.4f); Poly(0x7f98a0,-.52f,-.2f,-.32f,-.62f,.34f,-.62f,.54f,-.2f); foreach(var (x,t,c) in new[]{(-.30f,-.06f,0xb8453a),(-.04f,.02f,0xd0883a),(.24f,-.06f,0x9aa04a),(.08f,.22f,0xb8453a),(-.17f,.22f,0xc7a243),(.72f,-.5f,0xb8453a)}) { Oval(c,x,t,.16f,.16f*w/h); Oval(Mix(c,0xffffff,.45f),x-.05f,t+.05f,.035f,.035f*w/h); } break;
                    case Art.News: Rect(0x9a8a68,-1,-1,1,1); Rect(0xe4d9b8,-.97f,-.98f,.97f,.98f); Word("DRY CREEK GAZETTE",.82f,.10f,0x2a2224); Rect(0x3a3230,-.9f,.64f,.9f,.67f); for(int c=0;c<3;c++) for(int i=0;i<11;i++) { if(c==1 && i<5) continue; float x=-.9f+c*.62f; Rect(0x9a9080,x,.5f-i*.13f,x+.54f-(i*7%3)*.06f,.53f-i*.13f); } Rect(0x8d8272,-.26f,-.02f,.26f,.54f); break;
                    case Art.Dress: Rect(0xeee4cc,-1,-1,1,1); Poly(0xb0687a,-.12f,.1f,-.62f,-.82f,.62f,-.82f,.12f,.1f); Poly(0x96546a,-.2f,.44f,-.13f,.08f,.13f,.08f,.2f,.44f); Line(0x96546a,-.2f,.42f,-.42f,.08f,.05f); Line(0x96546a,.2f,.42f,.42f,.08f,.05f); Oval(0xe2b08d,0,.62f,.09f,.12f); Oval(0x4a5a7a,0,.76f,.18f,.07f); for(int i=0;i<4;i++) Line(0x7d4456,-.5f+i*.06f,-.6f+i*.18f,.5f-i*.06f,-.6f+i*.18f,.012f); break;
                    case Art.Track: Rect(0xe8dfc4,-1,-1,1,1); Word("RAILROAD",.78f,.12f,0x7a2f2a); Line(0x2f2a2c,-.85f,-.5f,-.2f,-.1f,.022f); Line(0x2f2a2c,-.2f,-.1f,.3f,.1f,.022f); Line(0x2f2a2c,.3f,.1f,.85f,.45f,.022f); Line(0x2f2a2c,-.2f,-.1f,.1f,-.6f,.018f); foreach(var (x,t) in new[]{(-.85f,-.5f),(-.2f,-.1f),(.3f,.1f),(.85f,.45f),(.1f,-.6f)}) { Oval(0xa8342c,x,t,.055f,.055f*w/h); Rect(0x5d5450,x-.12f,t-.17f,x+.12f,t-.14f); } break;
                    case Art.Flag: Rect(0xe9e2d0,-1,-1,1,1); for(int i=0;i<7;i++) Rect(0xa8383a,-1,1-(i*2+1)*.1538f,1,1-i*2*.1538f); Rect(0x35466e,-1,-.077f,-.2f,1); for(int i=0;i<5;i++) for(int j=0;j<4;j++) Oval(0xe9e2d0,-.9f+i*.15f,.85f-j*.25f,.032f,.032f*w/h); break;
                    case Art.Chart: Rect(0xe8dcbc,-1,-1,1,1); Word("THE BODY",.84f,.09f,0x3a2a26); Oval(0xc88a68,0,.56f,.13f,.13f); Poly(0xc88a68,-.30f,.38f,.30f,.38f,.19f,-.18f,-.19f,-.18f); foreach(int s in new[]{-1,1}) { Line(0xc88a68,s*.1f,-.15f,s*.17f,-.88f,.075f); Line(0xc88a68,s*.28f,.33f,s*.45f,-.2f,.05f); Rect(0x7a6a58,s*.72f-.18f,.2f,s*.72f+.18f,.225f); Rect(0x7a6a58,s*.72f-.16f,-.3f,s*.72f+.16f,-.275f); } Oval(0xa8342c,-.05f,.2f,.075f,.07f); Oval(0x8f5a62,.09f,-.02f,.07f,.05f); Line(0x5d3a34,-.5f,.22f,-.1f,.2f,.007f); break;
                }
                m.round=soft; if(frame<0) foreach(int s in new[]{-1,1}) m.Ball(s*w*.42f,y+h*.45f,-o-.01f,.016f,.016f,.014f,s<0?Brass:Rust);
            }

            // ---- On the wall ----
            public void Longhorn(int wall,float u,float y) => Hang(wall,u,() =>
            {
                bool soft=m.round; m.round=true; m.Ball(0,y,-.13f,.12f,.15f,.10f,0xe9dfca); m.Ball(0,y-.20f,-.15f,.08f,.18f,.07f,0xe0d3b8); foreach(int s in new[]{-1,1}) { m.Ball(s*.075f,y-.03f,-.21f,.035f,.04f,.03f,0x3a2a26); m.Ball(s*.03f,y-.33f,-.20f,.016f,.03f,.02f,0x3a2a26); m.Rod(P(s*.08f,y+.10f,-.13f),P(s*.48f,y+.10f,-.14f),.055f,.047f,0xcdb893,9); m.Rod(P(s*.48f,y+.10f,-.14f),P(s*.82f,y+.24f,-.16f),.047f,.032f,0xb99f78,9); m.Rod(P(s*.82f,y+.24f,-.16f),P(s*.98f,y+.48f,-.17f),.032f,.006f,0x5a463a,9); } m.round=soft;
            });
            public void Buffalo(int wall,float u,float y) => Hang(wall,u,() =>
            {
                m.Box(0,y-.05f,-.04f,.72f,.95f,.08f,Walnut); bool soft=m.round; m.round=true;
                m.Ball(0,y+.10f,-.22f,.40f,.42f,.24f,0x35221d); m.Ball(0,y-.02f,-.40f,.25f,.32f,.24f,0x4a3024); m.Ball(0,y+.17f,-.46f,.24f,.17f,.18f,0x2c1c19); m.Ball(0,y-.24f,-.56f,.135f,.12f,.13f,0x2a1b1a); m.Ball(0,y-.46f,-.42f,.11f,.19f,.10f,0x2c1c19); foreach(int s in new[]{-1,1}) { m.Ball(s*.17f,y+.02f,-.56f,.03f,.03f,.03f,0x120c0c); m.Ball(s*.30f,y+.0f,-.34f,.09f,.045f,.05f,0x3a251f); m.Rod(P(s*.22f,y+.20f,-.38f),P(s*.42f,y+.27f,-.38f),.055f,.042f,0x4a4038,9); m.Rod(P(s*.42f,y+.27f,-.38f),P(s*.43f,y+.50f,-.40f),.042f,.008f,0x2a2422,9); } m.round=soft;
            });
            public void Deer(int wall,float u,float y) => Hang(wall,u,() =>
            { if(Kits.Real) { m.Set(Kit.Stag,0,y-.48f,-.40f,0,1); return; }
                m.Box(0,y-.12f,-.03f,.46f,.62f,.06f,Oak); bool soft=m.round; m.round=true; const int hide=0x9a6a42;
                m.Rod(P(0,y-.18f,-.04f),P(0,y+.10f,-.34f),.17f,.11f,hide,12); m.Ball(0,y+.14f,-.40f,.115f,.12f,.14f,hide); m.Ball(0,y+.07f,-.55f,.065f,.065f,.12f,0xb58a60); m.Ball(0,y+.08f,-.67f,.035f,.03f,.025f,0x241a1a);
                foreach(int s in new[]{-1,1}) { m.Ball(s*.09f,y+.19f,-.48f,.022f,.025f,.022f,0x120c0c); m.Ball(s*.20f,y+.20f,-.36f,.10f,.045f,.04f,hide); V a=P(s*.06f,y+.24f,-.37f),b=P(s*.26f,y+.46f,-.32f),c=P(s*.40f,y+.72f,-.36f),e=P(s*.30f,y+.96f,-.42f); m.Rod(a,b,.026f,.022f,0xcdb893,7); m.Rod(b,c,.022f,.018f,0xcdb893,7); m.Rod(c,e,.018f,.005f,0xcdb893,7); m.Rod(b,P(s*.18f,y+.70f,-.42f),.018f,.005f,0xcdb893,7); m.Rod(c,P(s*.55f,y+.88f,-.34f),.016f,.005f,0xcdb893,7); } m.round=soft;
            });
            public void Fish(int wall,float u,float y) => Hang(wall,u,() =>
            {
                m.Box(0,y,-.025f,.95f,.42f,.05f,Walnut); bool soft=m.round; m.round=true; m.Ball(-.05f,y,-.10f,.30f,.10f,.05f,0x7d8a62); m.Ball(-.05f,y-.03f,-.105f,.27f,.06f,.05f,0xd2c69a); m.Plank(P(.2f,y,-.10f),P(.40f,y+.13f,-.10f),P(.35f,y,-.10f),P(.40f,y-.13f,-.10f),0x5f6d4a,-V.UnitZ); m.Plank(P(-.1f,y+.08f,-.10f),P(.0f,y+.17f,-.10f),P(.1f,y+.08f,-.10f),P(.1f,y+.08f,-.10f),0x5f6d4a,-V.UnitZ); m.Ball(-.26f,y+.02f,-.145f,.016f,.016f,.01f,0x120c0c); m.round=soft;
            });
            void Hat(float x,float y,float z,int c,bool flat=false)
            {
                if(flat) { m.Post(x,z,y,.022f,.23f,c,14); m.Post(x,z,y+.015f,.15f,.13f,c,12,.8f); m.Post(x,z,y+.02f,.035f,.135f,Mix(c,Black,.5f),12); }
                else { m.Rod(P(x,y,z),P(x,y,z-.025f),.22f,.215f,c,14); m.Rod(P(x,y,z-.02f),P(x,y+.01f,z-.18f),.13f,.10f,c,12); m.Rod(P(x,y,z-.025f),P(x,y,z-.06f),.134f,.132f,Mix(c,Black,.5f),12); }
            }
            // A rail of pegs with whatever people took off when they came in.
            public void Pegs(int wall,float u,float y,int n,int seed) => Hang(wall,u,() =>
            {
                float gap=.46f; m.Box(0,y,-.025f,n*gap+.1f,.13f,.05f,Oak);
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*gap; m.Rod(P(x,y,-.04f),P(x,y+.03f,-.15f),.018f,.022f,Pine2,7); int k=(seed*3+i*5+i/2)%7,c=new[]{0x5c4636,0x3f4a5a,0x7a3a32,0x6d6a4a,0x2f2a2e,0x8a6a44}[(seed+i*2)%6];
                    if(k<2) Hat(x,y-.02f,-.10f,c);
                    else if(k<4) { m.Rod(P(x,y-.02f,-.10f),P(x,y-.18f,-.11f),.05f,.15f,c,9); m.Rod(P(x,y-.18f,-.11f),P(x,y-.98f,-.12f),.15f,.19f,c,10); foreach(int s in new[]{-1,1}) m.Rod(P(x+s*.11f,y-.16f,-.12f),P(x+s*.20f,y-.74f,-.13f),.055f,.05f,Mix(c,Black,.16f),8); m.Box(x,y-.55f,-.30f,.02f,.75f,.015f,Mix(c,Black,.4f)); }
                    else if(k==4) { m.Rod(P(x,y,-.1f),P(x-.09f,y-.36f,-.09f),.012f,.012f,Walnut,6); m.Rod(P(x,y,-.1f),P(x+.09f,y-.36f,-.09f),.012f,.012f,Walnut,6); m.Box(x,y-.48f,-.10f,.32f,.27f,.12f,0x7a4a30); m.Box(x,y-.42f,-.165f,.33f,.13f,.02f,0x693e29); m.Box(x,y-.48f,-.18f,.05f,.06f,.02f,Brass); }
                    else if(k==5) { m.Box(x,y-.34f,-.09f,.30f,.62f,.03f,Linen); m.Box(x,y-.44f,-.11f,.18f,.16f,.02f,Mix(Linen,Black,.14f)); }
                    else { m.Post(x,-.12f,y-.34f,.05f,.075f,Iron,9); m.Post(x,-.12f,y-.29f,.15f,.055f,0xffda82,9); m.Post(x,-.12f,y-.14f,.06f,.07f,Iron,9,.4f); m.Rod(P(x,y-.08f,-.12f),P(x,y+.02f,-.12f),.01f,.01f,Iron,5); }
                }
            });
            public void Ledge(int wall,float u,float y,float w,params Bit[] bits) => Hang(wall,u,() =>
            {
                m.Box(0,y,-.15f,w,.05f,.30f,Oak); foreach(int s in new[]{-1,1}) { m.Box(s*(w/2-.12f),y-.10f,-.04f,.05f,.17f,.08f,Walnut); m.Rod(P(s*(w/2-.12f),y-.17f,-.05f),P(s*(w/2-.12f),y-.03f,-.24f),.018f,.018f,Walnut,6); }
                for(int i=0;i<bits.Length;i++) Knick(bits[i],-w/2+(i+.5f)*w/bits.Length,y+.025f,-.15f);
            });
            // A fiddle, a guitar or a banjo.
            public void Strings(int wall,float u,float y,int kind,float tilt=0) => Hang(wall,u,() =>
            {
                int c=kind==0?0x8a4326:kind==1?0xb9783f:0xe6dcc4; float s=kind==0?.72f:1;
                if(kind==2) { m.Rod(P(0,y-.34f,-.02f),P(0,y-.34f,-.10f),.24f,.24f,Brass,20); m.Rod(P(0,y-.34f,-.09f),P(0,y-.34f,-.112f),.21f,.21f,c,20); }
                else { foreach(var (t,rad) in new[]{(-.42f,.23f),(-.12f,.17f)}) m.Rod(P(0,y+t*s,-.02f),P(0,y+t*s,-.11f),rad*s,rad*s,c,20); m.Box(0,y-.28f*s,-.065f,.27f*s,.26f*s,.085f,c); m.Rod(P(0,y-.22f*s,-.11f),P(0,y-.22f*s,-.114f),.07f*s,.07f*s,Black,14); m.Box(0,y-.46f*s,-.12f,.16f*s,.025f,.02f,Walnut); }
                m.Box(0,y+.30f*s,-.10f,.055f,.85f*s,.035f,0x4a2c22); m.Box(0,y+.78f*s,-.09f,.10f,.18f*s,.03f,0x4a2c22); foreach(int k in new[]{-1,1}) for(int i=0;i<2;i++) m.Ball(k*.065f,y+(.74f+i*.08f)*s,-.09f,.018f,.018f,.018f,Linen); foreach(int k in new[]{-1,1}) m.Box(k*.012f,y+.15f*s,-.122f,.005f,1.2f*s,.004f,Linen);
                if(kind==0) m.Rod(P(.24f,y-.5f,-.05f),P(.26f,y+.45f,-.05f),.010f,.010f,Oak,5);
            },tilt,y);
            public void Clock(int wall,float u,float y) => Hang(wall,u,() =>
            {
                m.Box(0,y,-.07f,.46f,.50f,.14f,Walnut); m.Box(0,y-.38f,-.06f,.30f,.34f,.12f,Oak); m.Box(0,y+.29f,-.08f,.54f,.08f,.18f,Oak); m.Rod(P(0,y,-.14f),P(0,y,-.16f),.18f,.18f,Brass,20); m.Rod(P(0,y,-.155f),P(0,y,-.17f),.155f,.155f,Linen,20); m.Box(.03f,y+.03f,-.175f,.09f,.02f,.008f,Black,0,0,40); m.Box(0,y+.055f,-.178f,.016f,.12f,.008f,Black); m.Ball(0,y-.40f,-.13f,.055f,.055f,.015f,Brass); m.Rod(P(0,y-.24f,-.13f),P(0,y-.38f,-.13f),.008f,.008f,Brass,5);
            });
            public void Mirror(int wall,float u,float y,float w,float h,int frame=Brass) => Hang(wall,u,() => { if(Kits.Real) { Fit(m,Kit.Mirror,0,y-h/2-.06f,-.03f,0,w+.14f,h+.12f,0,Silver); return; } m.Box(0,y,-.03f,w+.16f,h+.16f,.06f,frame); m.Box(0,y,-.055f,w,h,.03f,0xa9c2c4); m.Box(-w*.18f,y+h*.1f,-.072f,w*.10f,h*.6f,.004f,0xd5e2e2,0,0,-18); });
            // Bunches of herbs, peppers and garlic on a line.
            public void Herbs(int wall,float u,float y,float w) => Hang(wall,u,() =>
            {
                m.Rod(P(-w/2,y,-.12f),P(w/2,y,-.12f),.016f,.016f,Oak,6); int n=(int)(w/.27f);
                for(int i=0;i<n;i++)
                {
                    float x=-w/2+(i+.5f)*w/n; int k=i%4; m.Rod(P(x,y,-.12f),P(x,y-.1f,-.12f),.006f,.006f,Linen,4);
                    if(k==0) m.Rod(P(x,y-.08f,-.12f),P(x,y-.42f,-.12f),.025f,.10f,0x5f7a48,8);
                    else if(k==1) for(int j=0;j<9;j++) m.Rod(P(x+(j%3-1)*.035f,y-.10f-j*.04f,-.12f),P(x+(j%3-1)*.08f,y-.20f-j*.04f,-.14f),.022f,.004f,j%3==0?0xc2442f:0xa8301f,6);
                    else if(k==2) for(int j=0;j<6;j++) m.Ball(x+(j%2)*.07f-.035f,y-.13f-j*.055f,-.12f,.045f,.045f,.045f,0xe9e0cc);
                    else m.Rod(P(x,y-.08f,-.12f),P(x,y-.36f,-.12f),.02f,.085f,0x9a86a2,8);
                }
            });
            public void Pans(int wall,float u,float y,int n) => Hang(wall,u,() =>
            {
                m.Box(0,y,-.03f,n*.40f+.1f,.08f,.06f,Oak);
                for(int i=0;i<n;i++) { float x=(i-(n-1)*.5f)*.40f,s=.12f+.045f*(i*2%3); int c=i%3==1?0xb8703f:Iron; m.Rod(P(x,y,-.08f),P(x,y-.30f,-.08f),.014f,.018f,c,6); m.Rod(P(x,y-.30f-s,-.05f),P(x,y-.30f-s,-.12f),s,s*1.12f,c,14); m.Rod(P(x,y-.30f-s,-.10f),P(x,y-.30f-s,-.125f),s*.95f,s*.95f,Mix(c,Black,.35f),14); }
            });
            // Hand tools on nails.
            public void Tools(int wall,float u,float y,int n,int seed=0) => Hang(wall,u,() =>
            {
                m.Box(0,y,-.03f,n*.42f+.2f,.09f,.06f,Walnut);
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.42f; int steel=0x8c98a0;
                    switch((i+seed)%6)
                    {
                        case 0: m.Rod(P(x,y+.02f,-.07f),P(x,y-.62f,-.07f),.02f,.024f,Honey,7); m.Box(x,y+.02f,-.08f,.26f,.10f,.09f,Iron); break;
                        case 1: m.Plank(P(x-.05f,y-.02f,-.06f),P(x+.12f,y-.02f,-.06f),P(x+.05f,y-.72f,-.06f),P(x-.02f,y-.72f,-.06f),steel,-V.UnitZ); m.Box(x+.03f,y+.06f,-.06f,.17f,.20f,.04f,Oak); break;
                        case 2: m.Rod(P(x,y,-.07f),P(x,y-.46f,-.07f),.022f,.022f,Honey,7); m.Box(x-.04f,y-.02f,-.08f,.26f,.18f,.035f,steel,0,0,8); break;
                        case 3: m.Rod(P(x,y-.02f,-.06f),P(x-.09f,y-.50f,-.06f),.012f,.012f,Iron,6); m.Rod(P(x,y-.02f,-.06f),P(x+.09f,y-.50f,-.06f),.012f,.012f,Iron,6); m.Rod(P(x-.04f,y-.14f,-.065f),P(x+.04f,y+.10f,-.065f),.016f,.012f,Iron,6); break;
                        case 4: for(int k=0;k<14;k++) { float a=k*.4488f,b=a+.4488f; m.Rod(P(x+.16f*(float)Math.Cos(a),y-.20f+.20f*(float)Math.Sin(a),-.07f-.03f*(k%2)),P(x+.16f*(float)Math.Cos(b),y-.20f+.20f*(float)Math.Sin(b),-.07f-.03f*((k+1)%2)),.024f,.024f,0xb99a68,6); } break;
                        default: m.Box(x,y-.26f,-.07f,.09f,.52f,.06f,Oak); m.Box(x,y-.30f,-.11f,.05f,.10f,.05f,steel); break;
                    }
                }
            });
            public void Horseshoe(int wall,float u,float y) => Hang(wall,u,() => { for(int k=0;k<7;k++) { float a=-3.45f+k*.6f+.01f,b=a+.6f; m.Rod(P(.14f*(float)Math.Cos(a),y+.16f*(float)Math.Sin(a),-.03f),P(.14f*(float)Math.Cos(b),y+.16f*(float)Math.Sin(b),-.03f),.028f,.028f,0x7b8791,6); } });
            // Spokes and a rim. Lean one on a wall, or hang a painted one up to gamble on.
            void Wheel(float y,float radius,int rim,int spoke,int spokes,bool lucky=false)
            {
                if(lucky) for(int i=0;i<spokes*2;i++) { float a=i*3.14159f/spokes,b=(i+1)*3.14159f/spokes; m.Plank(P(0,y,-.06f),P(radius*(float)Math.Cos(a),y+radius*(float)Math.Sin(a),-.06f),P(radius*(float)Math.Cos(b),y+radius*(float)Math.Sin(b),-.06f),P(radius*(float)Math.Cos(b),y+radius*(float)Math.Sin(b),-.06f),i%3==0?Red:i%3==1?Cream:0x2f4a52,-V.UnitZ); }
                for(int i=0;i<24;i++) { float a=i*.2618f,b=a+.2618f; m.Rod(P(radius*(float)Math.Cos(a),y+radius*(float)Math.Sin(a),-.07f),P(radius*(float)Math.Cos(b),y+radius*(float)Math.Sin(b),-.07f),.042f,.042f,rim,7); }
                for(int i=0;i<spokes;i++) { float a=i*6.2832f/spokes+.13f; if(lucky) m.Ball(radius*(float)Math.Cos(a),y+radius*(float)Math.Sin(a),-.12f,.025f,.025f,.03f,Brass); else m.Rod(P(0,y,-.07f),P(radius*(float)Math.Cos(a),y+radius*(float)Math.Sin(a),-.07f),.026f,.022f,spoke,6); }
                m.Rod(P(0,y,-.02f),P(0,y,-.16f),.085f,.07f,lucky?Brass:spoke,10);
            }
            public void WagonWheel(int wall,float u,float y=.62f) => Hang(wall,u,()=>Wheel(y,.58f,0x6d4a34,0x8a5f3f,10));
            public void Luck(int wall,float u,float y) => Hang(wall,u,() => { Wheel(y,.62f,Brass,Oak,12,true); m.Box(0,y+.72f,-.10f,.07f,.20f,.05f,Red); });
            public void Sconce(int wall,float u,float y) => Hang(wall,u,() => { m.Rod(P(0,y,-.03f),P(0,y,-.05f),.09f,.08f,Brass,12); m.Rod(P(0,y,-.05f),P(0,y-.03f,-.20f),.016f,.016f,Brass,6); m.Post(0,-.20f,y-.03f,.09f,.065f,Brass,10,.7f); m.Post(0,-.20f,y+.07f,.20f,.055f,0xffda82,9,.75f); });
            public void Rifle(int wall,float u,float y,float tilt=0) => Hang(wall,u,() => { m.Rod(P(-.1f,y,-.08f),P(.72f,y+.02f,-.08f),.024f,.018f,Iron,8); m.Box(-.16f,y-.01f,-.08f,.30f,.09f,.045f,0x9c8a5a); m.Box(-.46f,y-.05f,-.08f,.36f,.12f,.045f,Oak,0,0,7); m.Box(.22f,y-.03f,-.08f,.44f,.05f,.045f,Oak); foreach(float x in new[]{-.3f,.45f}) m.Rod(P(x,y-.07f,-.0f),P(x,y-.05f,-.13f),.016f,.016f,Walnut,6); },tilt,y);
            public void Sign(int wall,float u,float y,float w,float h,string text,int back=0x3a2a26,int ink=0xe9c877,float tilt=0) => Hang(wall,u,() => { m.Box(0,y,-.03f,w+.10f,h+.10f,.05f,ink); m.Box(0,y,-.05f,w,h,.04f,back); Lettering.Write(m,text,(a,b,c)=>P(a,b,-.073f-c),0,y,h*.60f,w*.88f,ink); },tilt,y);
            // Slate board with chalk writing on it.
            public void Slates(int wall,float u,float y,float w,float h,params string[] lines) => Hang(wall,u,() => { m.Box(0,y,-.03f,w+.12f,h+.12f,.05f,Oak); m.Box(0,y,-.05f,w,h,.04f,0x2f3f3a); for(int i=0;i<lines.Length;i++) Lettering.Write(m,lines[i],(a,b,c)=>P(a,b,-.073f-c),0,y+h/2-(i+.5f)*h/lines.Length,h/lines.Length*.62f,w*.82f,i==0?0xf0d9a4:0xe8e6d8); });
            // A blanket or quilt hung for show.
            public void Blanket(int wall,float u,float y,float w,float h,int color) => Hang(wall,u,() =>
            {
                m.Rod(P(-w/2-.1f,y+h/2,-.05f),P(w/2+.1f,y+h/2,-.05f),.025f,.025f,Oak,7); int n=9; for(int i=0;i<n;i++) m.Box(0,y+h/2-(i+.5f)*h/n,-.035f,w,h/n+.002f,.03f,new[]{color,Cream,color,Mix(color,Black,.4f),Gold,Mix(color,Black,.4f),color,Cream,color}[i]);
                for(int i=-1;i<=1;i++) m.Plank(P(i*w*.3f-.09f,y,-.056f),P(i*w*.3f,y+h*.13f,-.056f),P(i*w*.3f+.09f,y,-.056f),P(i*w*.3f,y-h*.13f,-.056f),Cream,-V.UnitZ); for(int i=0;i<(int)(w/.08f);i++) m.Box(-w/2+.04f+i*.08f,y-h/2-.05f,-.035f,.02f,.10f,.012f,Cream);
            });
            public void Drape(int wall,float u,float y,float w,int color) => Hang(wall,u,() => { m.Rod(P(-w/2,y,-.08f),P(w/2,y,-.08f),.025f,.025f,Brass,7); int n=(int)(w/.14f); for(int i=0;i<n;i++) m.Rod(P(-w/2+(i+.5f)*w/n,y-.02f,-.08f),P(-w/2+(i+.5f)*w/n,.08f,-.08f),.05f,.075f,i%2==0?color:Mix(color,Black,.2f),7); });

            // ---- Furniture and things on the floor ----
            public void Bookcase(int wall,float u,float w=1.5f,float h=2.3f,int wood=Walnut,bool papers=false) => Against(wall,u,w,.42f,() =>
            { if(Kits.Real) { RealBooks(m,w,h,wood,papers,(kind,a,y,z)=>{ if(kind==1) Knick(Bit.Papers,a,y,z); else Goods(m,a,y,z,Math.Abs((int)(a*31+y*17))); }); return; }
                m.Box(0,h/2,-.04f,w,h,.06f,Mix(wood,Black,.3f)); foreach(int s in new[]{-1,1}) m.Box(s*(w/2-.03f),h/2,-.21f,.07f,h,.42f,wood); m.Box(0,h,-.22f,w+.10f,.08f,.48f,wood); int rows=(int)(h/.44f); float gap=(h-.1f)/rows;
                for(int k=0;k<rows;k++)
                {
                    float y=.10f+k*gap; m.Box(0,y,-.21f,w-.08f,.05f,.40f,wood);
                    for(float x=-w/2+.12f;x<w/2-.16f;)
                    {
                        if(m.Rand(0,1)<.10f) { x+=m.Rand(.08f,.22f); continue; }
                        if(papers && m.Rand(0,1)<.4f) { float t=m.Rand(.08f,.24f); if(x+.32f<w/2-.08f) m.Box(x+.14f,y+.025f+t/2,-.22f,.26f,t,.30f,m.Rand(0,1)<.5f?Paper:Linen,0,m.Rand(-4,4)); x+=.33f; continue; }
                        float b=m.Rand(.045f,.085f),tall=Math.Min(gap-.09f,m.Rand(.22f,.33f)); int c=new[]{0x7a2f35,0x2f5a56,0x8a6a3a,0x4a3a5a,0x3f4a6a,0x9a5a34,0x5a6a44,0x2e2a2e}[m.rng.Next(8)]; bool lean=m.Rand(0,1)<.08f; m.Box(x+b/2,y+.025f+tall/2,-.25f,b,tall,.24f,c,0,0,lean?-12:0); m.Box(x+b/2,y+.025f+tall*.72f,-.372f,b*.9f,.022f,.008f,Brass,0,0,lean?-12:0); x+=b+(lean?.07f:.005f);
                    }
                }
            });
            public void Hutch(int wall,float u,int color=0x6f8a86) => Against(wall,u,1.5f,.52f,() =>
            { if(Kits.Real) { bool warm=(color>>16&255)>(color&255)+20; if(warm) { Fit(m,Kit.Sideboard,0,0,-.27f,0,1.62f,2.35f,.54f); Knick(Bit.Loaf,.25f,.95f,-.36f); m.Set(Kit.Jug,-.45f,.95f,-.40f,30,.9f); } else { Fit(m,Kit.Hutch,-.22f,0,-.27f,0,1.05f,2.3f,.54f,Tint(color,.22f)); m.Set(Kit.Tea,-.22f,1.05f,-.26f,0,.72f); m.Set(Kit.Jug,-.45f,1.42f,-.10f,70,.7f); m.Set(Kit.Bowl,0,1.42f,-.11f,0,.6f); Fit(m,Kit.Nightstand,.56f,0,-.27f,0,.46f,.78f,.48f); Knick(Bit.Loaf,.56f,.78f,-.27f); } return; }
                m.Box(0,.45f,-.26f,1.5f,.90f,.52f,color); m.Box(0,.93f,-.28f,1.6f,.07f,.60f,Honey); foreach(int s in new[]{-1,1}) { m.Box(s*.36f,.42f,-.53f,.60f,.66f,.03f,Mix(color,0xffffff,.14f)); m.Ball(s*.10f,.46f,-.56f,.025f,.025f,.025f,Brass); m.Box(s*.72f,1.65f,-.16f,.06f,1.4f,.32f,color); } m.Box(0,1.65f,-.03f,1.45f,1.4f,.05f,Mix(color,Black,.3f)); m.Box(0,2.38f,-.18f,1.6f,.08f,.40f,color);
                for(int k=0;k<2;k++) { float y=1.38f+k*.5f; m.Box(0,y,-.16f,1.4f,.045f,.30f,color); for(int i=0;i<4;i++) if((i+k*3)%5!=2) { m.Rod(P(-.50f+i*.33f,y+.17f,-.08f),P(-.50f+i*.33f,y+.17f,-.10f),.14f,.14f,(i+k)%3==0?0x6a94a8:Linen,14); m.Rod(P(-.50f+i*.33f,y+.17f,-.10f),P(-.50f+i*.33f,y+.17f,-.104f),.085f,.085f,Mix(Linen,0x6a94a8,.25f),12); } else m.Post(-.50f+i*.33f,-.17f,y+.02f,.2f,.09f,0xb8703f,10); }
                Knick(Bit.Teapot,-.45f,.97f,-.30f); Knick(Bit.Loaf,.35f,.97f,-.30f);
            });
            public void Dresser(int wall,float u,int wood=Oak,bool glass=true,Bit left=Bit.Vase,Bit right=Bit.Box) => Against(wall,u,1.3f,.55f,() =>
            { if(Kits.Real) { Fit(m,wood==Pine2?Kit.Cabinet:Kit.Dresser,0,0,-.28f,0,1.3f,1.03f,.56f,wood==Walnut?0x786450:wood==Pine2?0x808080:0x98805f); if(glass) Fit(m,Kit.Mirror,0,1.05f,-.05f,0,.84f,1.2f,0,Silver); m.Box(0,1.036f,-.30f,.7f,.012f,.42f,Linen); Knick(left,-.44f,1.03f,-.28f); Knick(right,.44f,1.03f,-.28f); return; }
                m.Box(0,.52f,-.27f,1.25f,.94f,.52f,wood); m.Box(0,1.02f,-.28f,1.36f,.06f,.60f,Mix(wood,Black,.25f)); for(int k=0;k<3;k++) { m.Box(0,.24f+k*.28f,-.54f,1.12f,.24f,.03f,Mix(wood,0xffffff,.10f)); foreach(int s in new[]{-1,1}) m.Ball(s*.32f,.24f+k*.28f,-.57f,.028f,.028f,.02f,Brass); }
                if(glass) { m.Box(0,1.75f,-.06f,.80f,1.15f,.06f,wood); m.Box(0,1.75f,-.10f,.66f,1.0f,.02f,0xa9c2c4); m.Box(-.12f,1.85f,-.112f,.06f,.6f,.004f,0xd5e2e2,0,0,-18); } m.Box(0,1.055f,-.30f,.7f,.012f,.42f,Linen); Knick(left,-.44f,1.05f,-.28f); Knick(right,.44f,1.05f,-.28f);
            });
            public void Washstand(int wall,float u) => Against(wall,u,.85f,.5f,() =>
            { if(Kits.Real) { Fit(m,Kit.Nightstand,0,0,-.26f,0,.85f,.80f,.50f); m.Set(Kit.Bowl,-.14f,.80f,-.26f,0,1.05f); m.Set(Kit.Jug,.25f,.80f,-.24f,40,1); m.Box(-.44f,.55f,-.30f,.02f,.40f,.24f,0x9fb0b0); return; }
                m.Box(0,.78f,-.25f,.85f,.06f,.50f,Pine2); m.Box(0,.24f,-.25f,.75f,.05f,.42f,Pine2); foreach(int s in new[]{-1,1}) foreach(float z in new[]{-.06f,-.44f}) m.Box(s*.37f,.40f,z,.06f,.78f,.06f,Oak); m.Post(-.12f,-.26f,.81f,.10f,.12f,Linen,14,1.75f); m.Post(-.12f,-.26f,.89f,.02f,.18f,0x6f9aa6,14); m.Post(.27f,-.24f,.81f,.22f,.09f,Linen,12,.75f); m.Post(.27f,-.24f,1.03f,.05f,.065f,Linen,12,1.3f); m.Rod(P(.35f,.90f,-.24f),P(.35f,1.03f,-.24f),.015f,.015f,Linen,5); m.Box(-.44f,.60f,-.30f,.03f,.40f,.24f,0x7f9aa0); m.Post(0,-.24f,.27f,.26f,.13f,0x8a9aa0,12,1.2f);
            });
            public void Rocker(float x,float z,float yaw,int cushion=Red) => At(x,z,() =>
            {
                if(Kits.Real) { m.Set(Kit.Rocker,0,0,0,0,1); return; }
                m.Box(0,.45f,0,.58f,.06f,.54f,Walnut); m.Box(0,.50f,-.02f,.50f,.07f,.46f,cushion); foreach(int s in new[]{-1,1}) { m.Rod(P(s*.26f,.42f,-.22f),P(s*.26f,.07f,-.26f),.024f,.024f,Walnut,6); m.Rod(P(s*.26f,.42f,.22f),P(s*.26f,.07f,.24f),.024f,.024f,Walnut,6); m.Rod(P(s*.26f,.45f,.24f),P(s*.25f,1.28f,.38f),.028f,.024f,Walnut,7); m.Box(s*.29f,.72f,0,.06f,.04f,.56f,Walnut); m.Rod(P(s*.29f,.46f,-.22f),P(s*.29f,.72f,-.24f),.02f,.02f,Walnut,6); V[] arc={P(s*.26f,.13f,-.52f),P(s*.26f,.045f,-.24f),P(s*.26f,.03f,.05f),P(s*.26f,.05f,.32f),P(s*.26f,.14f,.60f)}; for(int i=0;i<4;i++) m.Rod(arc[i],arc[i+1],.026f,.026f,Walnut,6); }
                for(int i=0;i<5;i++) m.Rod(P(-.18f+i*.09f,.5f,.25f),P(-.18f+i*.09f,1.2f,.37f),.014f,.014f,Oak,5); m.Box(0,1.25f,.375f,.56f,.13f,.05f,Walnut,10);
            },yaw,.45f);
            public void Cradle(float x,float z,float yaw) => At(x,z,() => { m.Box(0,.32f,0,.55f,.06f,.95f,Honey); foreach(int s in new[]{-1,1}) { m.Box(s*.28f,.48f,0,.05f,.34f,.95f,Honey,0,0,-s*10); m.Box(0,.46f+(s>0?.1f:0),s*.47f,.62f,.42f+(s>0?.2f:0),.05f,Oak); m.Rod(P(-.36f,.07f,s*.38f),P(.36f,.07f,s*.38f),.04f,.04f,Oak,7); m.Box(0,.19f,s*.38f,.10f,.24f,.05f,Oak); } m.Box(0,.42f,-.05f,.46f,.14f,.75f,0xd9b7a6); m.Box(0,.50f,.30f,.34f,.10f,.22f,Linen); },yaw,.45f,.6f);
            public void Spinning(float x,float z,float yaw) => At(x,z,() => { if(Kits.Real) { m.Set(Kit.Spinner,0,0,0,90,1.12f); return; } m.Box(0,.42f,0,.95f,.06f,.24f,Oak,0,0,6); foreach(float a in new[]{-.38f,.36f}) foreach(int s in new[]{-1,1}) m.Rod(P(a,.42f,s*.05f),P(a*1.2f,0,s*.20f),.026f,.02f,Oak,6); int first=m.points.Count; Wheel(.80f,.40f,Oak,Pine2,10); for(int i=first;i<m.points.Count;i++) m.points[i]+=P(.24f,0,.07f); foreach(int s in new[]{-1,1}) m.Rod(P(.24f,.42f,s*.09f),P(.24f,.84f,s*.09f),.022f,.022f,Oak,6); m.Rod(P(-.36f,.42f,0),P(-.36f,1.05f,0),.022f,.018f,Oak,6); m.Ball(-.36f,1.12f,0,.09f,.15f,.09f,0xe6dcc4); },yaw,.55f,.4f);
            public void Barrel(float x,float z,int fill=-1,float s=1) => At(x,z,() => { if(Kits.Real) { bool lid=fill<0; Fit(m,((int)Math.Abs(x*7+z*5)&1)==0?Kit.Cask:Kit.Barrel,0,0,0,x*60+z*40,.76f*s,.90f*s,.76f*s); if(!lid) m.Post(0,0,.885f*s,.03f,.29f*s,fill,16); return; } m.Post(0,0,0,.45f*s,.33f*s,0x8a5c3a,14,1.13f); m.Post(0,0,.45f*s,.45f*s,.373f*s,0x8a5c3a,14,.885f); foreach(float y in new[]{.10f,.36f,.54f,.80f}) m.Post(0,0,y*s-.02f,.045f*s,(.345f+.035f*(1-Math.Abs(y-.45f)*2.2f))*s,Iron,14); m.Post(0,0,.875f*s,.02f,.30f*s,fill<0?0x6d4a30:fill,14); },0,.46f*s);
            public void Kegs(float x,float z) => At(x,z,() => { void Lie(float a,float y) { m.Rod(P(a,y,-.30f),P(a,y,0),.24f,.28f,0x8a5c3a,14); m.Rod(P(a,y,0),P(a,y,.30f),.28f,.24f,0x8a5c3a,14); foreach(float q in new[]{-.22f,-.08f,.08f,.22f}) m.Rod(P(a,y,q-.02f),P(a,y,q+.02f),.285f-.35f*q*q,.285f-.35f*q*q,Iron,14); m.Rod(P(a,y-.12f,-.30f),P(a,y-.12f,-.40f),.028f,.022f,Brass,7); } Lie(-.31f,.30f); Lie(.31f,.30f); Lie(0,.80f); },0,.66f,.42f);
            public void Sacks(float x,float z,int n,int color=0xcbb68a) => At(x,z,() => { if(Kits.Real) { for(int i=0;i<n;i++) Fit(m,Kit.Sack,i<4?(i%2-.5f)*.56f*(n>3?1:0):0,(n>3?i/2:i)*.26f,i*5%3*.03f,i*180+(i*3%5)*6-12+x*9%10,.66f,.30f,.74f,Mix(Burlap,color,.25f)); return; } for(int i=0;i<n;i++) { float a=i*2.1f; bool top=i>=3; m.Ball(top?.05f:.27f*(float)Math.Cos(a),top?.52f+.2f*(i-3):.21f,top?0:.24f*(float)Math.Sin(a),.30f,.22f,.24f,Mix(color,0xa58a60,(i%3)*.3f)); } m.Rod(P(.27f,.40f,-.02f),P(.27f,.50f,-.02f),.05f,.09f,Mix(color,0xa58a60,.2f),8); },0,.56f);
            public void Basket(float x,float z,int kind) => At(x,z,() => { if(Kits.Real) { if(kind==0) { m.Set(Kit.Fruit,0,0,0,x*50,1); return; } m.Set(Kit.Basket,0,0,0,x*50,.66f); if(kind==1) for(int i=0;i<5;i++) m.Ball(.12f*(float)Math.Cos(i*1.26f),.24f,.12f*(float)Math.Sin(i*1.26f),.09f,.09f,.09f,new[]{Red,0x4a6a8a,Gold,Linen,0x5f7a48}[i]); else { m.Ball(0,.22f,0,.24f,.08f,.19f,Linen); m.Ball(.08f,.27f,.05f,.14f,.07f,.12f,0x7f9aa0); } return; } m.Post(0,0,0,.28f,.22f,0xb08a52,14,1.3f); m.Post(0,0,.25f,.05f,.30f,0x8f6d3e,14); if(kind==0) for(int i=0;i<9;i++) m.Ball(.15f*(float)Math.Cos(i*2.3f)*(i%3+.4f)*.6f,.31f,.15f*(float)Math.Sin(i*2.3f)*(i%3+.4f)*.6f,.07f,.07f,.07f,i%3==0?0xc7a243:0xb8453a); else if(kind==1) for(int i=0;i<5;i++) m.Ball(.12f*(float)Math.Cos(i*1.26f),.33f,.12f*(float)Math.Sin(i*1.26f),.10f,.10f,.10f,new[]{Red,0x4a6a8a,Gold,Linen,0x5f7a48}[i]); else { m.Ball(0,.31f,0,.25f,.09f,.25f,Linen); m.Ball(.08f,.36f,.05f,.14f,.07f,.12f,0x7f9aa0); } },0,.30f);
            public void Crate(float x,float z,float yaw,Bit bit=Bit.Bottles) => At(x,z,() => { if(Kits.Real) { Fit(m,Kit.Box,0,0,0,0,.82f,.44f,.54f); foreach(float a in new[]{-.2f,.18f}) Knick(bit,a,.44f,0); return; } foreach(int s in new[]{-1,1}) for(int k=0;k<3;k++) { m.Box(0,.08f+k*.15f,s*.26f,.80f,.13f,.03f,Pine2); m.Box(s*.40f,.08f+k*.15f,0,.03f,.13f,.52f,Pine2); } m.Box(0,.03f,0,.78f,.03f,.5f,Oak); m.Box(0,.30f,0,.74f,.04f,.46f,0xc9b27a); foreach(float a in new[]{-.2f,.18f}) Knick(bit,a,.31f,0); },yaw,.5f,.4f);
            public void Firewood(int wall,float u,float w=1.1f) => Against(wall,u,w,.5f,() => { int n=(int)(w/.17f); for(int k=0;k<4;k++) for(int i=0;i<n-k%2;i++) { float x=-w/2+.085f+i*.17f+(k%2)*.085f,s=.075f+(i*7+k*3)%4*.004f; m.Rod(P(x,.09f+k*.145f,-.02f),P(x,.09f+k*.145f,-.48f-(i*k%3)*.03f),s,s,0x6d4a34,8); m.Rod(P(x,.09f+k*.145f,-.48f-(i*k%3)*.03f),P(x,.09f+k*.145f,-.495f-(i*k%3)*.03f),s*.86f,s*.86f,0xcda06a,8); } });
            public void Plant(float x,float z,int kind=0) => At(x,z,() =>
            { if(Kits.Real && kind!=1) { m.Set(kind==0?Kit.Fern:Kit.Ivy,0,0,0,x*50+z*20,kind==0?1.05f:1.1f); return; }
                int pot=kind==1?0xb8653c:kind==2?0x4d6f78:0xa8703c; m.Post(0,0,0,.34f,.17f,pot,14,1.35f); m.Post(0,0,.31f,.06f,.25f,pot,14); m.Post(0,0,.34f,.035f,.21f,0x4a3428,12);
                if(kind==1) { m.Ball(0,.62f,0,.15f,.28f,.15f,0x5f8a52); m.Ball(.17f,.66f,0,.07f,.12f,.07f,0x5f8a52); m.Ball(-.15f,.56f,.02f,.06f,.10f,.06f,0x5f8a52); for(int i=0;i<10;i++) { float a=i*2.4f,y=.45f+i*.04f; m.Rod(P(.14f*(float)Math.Cos(a),y,.14f*(float)Math.Sin(a)),P(.19f*(float)Math.Cos(a),y+.02f,.19f*(float)Math.Sin(a)),.008f,.002f,Cream,4); } m.Ball(0,.92f,0,.05f,.04f,.05f,0xd8574a); return; }
                for(int i=0;i<16;i++)
                {
                    float a=i*2.4f,l=.42f+.20f*(i%3),up=.95f-.26f*(i%4)*.6f; V b=P(0,.37f,0); int c=i%3==0?0x4f7a48:i%3==1?0x5f8a52:0x446c42; V side=P(-(float)Math.Sin(a),0,(float)Math.Cos(a)); V Pt(float t) => P(l*t*(float)Math.Cos(a),.37f+up*(t-.62f*t*t*1.15f),l*t*(float)Math.Sin(a));
                    for(int k=0;k<4;k++) { float t=k/4f,u=(k+1)/4f,w=.055f*(1-t*.8f)+.01f,v=.055f*(1-u*.8f)*(k==3?0:1)+.004f; m.Plank(Pt(t)-side*w,Pt(u)-side*v,Pt(u)+side*v,Pt(t)+side*w,c,V.UnitY); }
                }
                if(kind==2) for(int i=0;i<5;i++) { float a=i*1.26f; m.Ball(.20f*(float)Math.Cos(a),.86f+.05f*(i%2),.20f*(float)Math.Sin(a),.06f,.055f,.06f,i%2==0?0xd8574a:0xf0c45a); }
            },0,.32f);
            public void HatStand(float x,float z) => At(x,z,() => { m.Post(0,0,0,1.95f,.035f,Walnut,9); for(int i=0;i<4;i++) { float a=i*1.5708f+.4f,c=(float)Math.Cos(a),s=(float)Math.Sin(a); m.Rod(P(0,.22f,0),P(c*.30f,.02f,s*.30f),.025f,.02f,Walnut,6); m.Rod(P(0,1.62f,0),P(c*.24f,1.80f,s*.24f),.018f,.018f,Walnut,6); } Hat(.20f,1.78f,-.10f,0x4a3a34,true); Hat(-.20f,1.80f,.06f,0x8a6a44,true); m.Rod(P(-.04f,1.66f,-.16f),P(-.05f,.72f,-.17f),.07f,.17f,0x4a4a5a,9); m.Rod(P(.24f,.02f,.10f),P(.15f,.85f,.06f),.035f,.016f,0x2f2a30,7); },0,.34f);
            public void Spittoon(float x,float z) => At(x,z,() => { m.Post(0,0,0,.05f,.15f,Brass,14); m.Post(0,0,.05f,.10f,.15f,Brass,14,.6f); m.Post(0,0,.15f,.08f,.09f,Brass,14,1.9f); m.Post(0,0,.225f,.008f,.13f,0x4a3a2a,12); });
            public void Bucket(float x,float z,bool mop=false) => At(x,z,() => { if(Kits.Real) { m.Set(Kit.Bucket,0,0,0,x*40,1.1f); if(mop) m.Rod(P(.05f,.2f,0),P(.42f,1.55f,.12f),.018f,.018f,Honey,6); return; } m.Post(0,0,0,.30f,.15f,0x8a6040,12,1.25f); foreach(float y in new[]{.06f,.22f}) m.Post(0,0,y,.03f,.165f+y*.10f,Iron,12); m.Post(0,0,.27f,.012f,.165f,0x6f9aa6,12); if(mop) { m.Rod(P(.05f,.2f,0),P(.42f,1.55f,.12f),.018f,.018f,Honey,6); } },0,.2f);
            public void Broom(int wall,float u,float lean=9) => Hang(wall,u,() => { m.Rod(P(0,.35f,-.16f),P(0,1.55f,-.05f),.018f,.016f,Honey,7); m.Rod(P(0,.38f,-.16f),P(0,.02f,-.20f),.045f,.15f,0xc9a758,9); m.Post(0,-.16f,.30f,.05f,.06f,Red,8); },lean,0);
            public void Boots(float x,float z,float yaw,int c=0x5a3a2a) => At(x,z,() => { foreach(int s in new[]{-1,1}) { float a=s*.12f,t=s>0?.05f:0; m.Post(a,.05f+t,.05f,.36f,.075f,c,10,1.12f); m.Box(a,.05f,-.05f+t,.13f,.10f,.32f,c); m.Box(a,.015f,-.04f+t,.14f,.03f,.34f,Black); m.Post(a,.05f+t,.40f,.012f,.068f,Black,10); } },yaw);
            public void Cat(float x,float z,float yaw,int c=0xc98a4a) => At(x,z,() =>
            {
                if(Kits.Real) { m.Set((c>>16&255)>(c&255)+50?Kit.Cat2:Kit.Cat1,0,0,0,0); return; }
                bool soft=m.round; m.round=true; m.Ball(0,.11f,0,.27f,.12f,.20f,c); m.Ball(-.08f,.14f,.03f,.15f,.10f,.14f,Mix(c,Black,.10f)); m.Ball(.19f,.12f,-.12f,.095f,.085f,.09f,c); foreach(int s in new[]{-1,1}) m.Rod(P(.19f+s*.05f,.17f,-.10f),P(.19f+s*.065f,.255f,-.10f),.034f,.004f,c,6); m.Ball(.20f,.10f,-.20f,.035f,.028f,.03f,Linen); foreach(int s in new[]{-1,1}) m.Ball(.20f+s*.04f,.135f,-.198f,.018f,.005f,.006f,Black);
                for(int i=0;i<7;i++) { float a=2.6f+i*.42f,b=a+.42f; m.Rod(P(.28f*(float)Math.Cos(a),.05f,.21f*(float)Math.Sin(a)),P(.28f*(float)Math.Cos(b),.05f,.21f*(float)Math.Sin(b)),.036f,.036f,i==6?Linen:c,7); } for(int i=0;i<3;i++) m.Box(-.10f+i*.10f,.229f,.0f,.03f,.012f,.16f,Mix(c,Black,.3f)); m.round=soft;
            },yaw);
            public void Saddle(float x,float z,float yaw) => At(x,z,() => { foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) m.Rod(P(s*.32f,.66f,0),P(s*.42f,0,t*.26f),.03f,.03f,Oak,6); m.Rod(P(-.45f,.70f,0),P(.45f,.70f,0),.06f,.06f,Pine2,8); bool soft=m.round; m.round=true; m.Ball(0,.80f,0,.36f,.12f,.21f,0x7a4128); m.Ball(-.26f,.92f,0,.08f,.11f,.18f,0x693621); m.Ball(.24f,.90f,0,.07f,.09f,.10f,0x693621); m.Post(.27f,0,.95f,.10f,.03f,0x4a2a20,8); m.Ball(.27f,1.07f,0,.05f,.025f,.05f,0x4a2a20); foreach(int s in new[]{-1,1}) { m.Box(-.02f,.66f,s*.25f,.40f,.34f,.03f,0x7a4128,s*8); m.Box(.04f,.42f,s*.29f,.07f,.24f,.02f,0x4a2a20); m.Box(.04f,.27f,s*.30f,.17f,.04f,.12f,Oak); } m.round=soft; },yaw,.55f,.42f);
            public void Tub(float x,float z,float yaw) => At(x,z,() => { int c=0xb8703f; const int n=18; for(int i=0;i<n;i++) { float a=i*6.2832f/n,b=(i+1)*6.2832f/n; V R(float t,float s,float y) => P(.92f*s*(float)Math.Cos(t),y+(float)Math.Cos(t)*.09f*(y>.3f?1:0),.44f*s*(float)Math.Sin(t)); m.Plank(R(a,.8f,.06f),R(b,.8f,.06f),R(b,1,.62f),R(a,1,.62f),c,P((float)Math.Cos(a),0,(float)Math.Sin(a))); m.Rod(R(a,1,.62f),R(b,1,.62f),.028f,.028f,Mix(c,0xffffff,.2f),6); m.Plank(P(0,.48f,0),R(a,.9f,.44f),R(b,.9f,.44f),R(b,.9f,.44f),0xd4e2e0,V.UnitY); } for(int i=0;i<9;i++) m.Ball(-.5f+i*.12f,.50f,.16f*(float)Math.Sin(i*2.1f),.12f,.07f,.11f,0xf2f4f0); },yaw,1.05f,.58f);
            // Folding screen of three panels.
            public void Screen(float x,float z,float yaw,int color) => At(x,z,() => { for(int i=-1;i<=1;i++) { float turn=i==0?0:i*28; float a=turn*.0174533f; float cx=i*.60f,cz=i==0?0:-.16f; m.Box(cx,.98f,cz,.62f,1.85f,.05f,Walnut,0,turn); m.Box(cx,.98f,cz-.032f,.50f,1.68f,.02f,color,0,turn); for(int k=0;k<3;k++) m.Ball(cx+(k-1)*.12f,.7f+k*.34f,cz-.05f-(k-1)*.12f*(float)Math.Sin(a),.07f,.07f,.012f,k==1?0xd8574a:0xf0c45a); } },yaw,.95f,.32f);
            public void MailSacks(float x,float z) => At(x,z,() => { m.Ball(-.2f,.28f,0,.26f,.30f,.24f,0xb9a888); m.Ball(.26f,.24f,-.08f,.28f,.25f,.24f,0xa89672); m.Rod(P(-.2f,.52f,0),P(-.24f,.70f,.02f),.08f,.14f,0xb9a888,9); m.Box(.26f,.30f,-.325f,.24f,.16f,.015f,0x7a2f2a); for(int i=0;i<4;i++) m.Box(-.42f+i*.24f,.02f,-.40f-(i%2)*.12f,.18f,.012f,.12f,i%2==0?Paper:Linen,0,i*37); },0,.52f,.36f);
            public void Luggage(float x,float z,float yaw=0) => At(x,z,() => { if(Kits.Real) { m.Set(Kit.Trunk,0,0,0,0,.64f); m.Set(Kit.Chest,-.05f,.43f,.02f,8,.72f); return; } m.Box(0,.24f,0,.95f,.46f,.55f,0x7a4a30); foreach(int s in new[]{-1,1}) m.Box(s*.30f,.24f,0,.07f,.48f,.57f,0x4a2c22); m.Box(-.06f,.60f,.02f,.70f,.26f,.42f,0x4d5f56,0,8); m.Box(-.06f,.60f,-.20f,.12f,.05f,.03f,Brass,0,8); m.Rod(P(-.34f,.82f,.05f),P(.34f,.82f,.05f),.10f,.10f,0x9a6a5a,10); foreach(float a in new[]{-.2f,.2f}) m.Rod(P(a-.02f,.82f,.05f),P(a+.02f,.82f,.05f),.106f,.106f,0x4a2c22,10); },yaw,.6f,.42f);
            public void Transit(float x,float z) => At(x,z,() => { for(int i=0;i<3;i++) { float a=i*2.094f+.5f; m.Rod(P(0,1.18f,0),P(.40f*(float)Math.Cos(a),0,.40f*(float)Math.Sin(a)),.026f,.02f,Honey,6); } m.Post(0,0,1.16f,.06f,.10f,Brass,12); m.Post(0,0,1.22f,.10f,.05f,Brass,10); m.Rod(P(-.20f,1.37f,0),P(.22f,1.40f,0),.04f,.05f,Brass,10); m.Rod(P(.22f,1.40f,0),P(.25f,1.402f,0),.045f,.045f,Black,10); },0,.42f);
            public void Hay(float x,float z,float yaw=0) => At(x,z,() => { if(Kits.Real) { Fit(m,Kit.Bale,0,0,0,0,1.1f,.50f,.66f,0xb8a070); return; } m.Box(0,.28f,0,1.05f,.54f,.62f,0xd6b45c); foreach(float a in new[]{-.25f,.25f}) m.Box(a,.28f,0,.025f,.555f,.635f,0x9a7a3a); for(int i=0;i<24;i++) { float a=m.Rand(-.5f,.5f),y=m.Rand(.05f,.5f); m.Rod(P(a,y,-.31f),P(a+m.Rand(-.12f,.12f),y+m.Rand(-.06f,.06f),-.37f),.008f,.004f,0xe6cb7c,4); } },yaw,.62f,.42f);
            public void Stack(float x,float z,float h,float yaw=0) => At(x,z,() => { int n=(int)(h/.12f); for(int i=0;i<n;i++) m.Box((i*7%3)*.015f,.06f+i*.12f,(i*5%4)*.012f,.62f,.112f,.46f,i%2==0?Paper:Linen,0,(i*11%7)*1.5f-4); m.Box(0,h/2,-.24f,.03f,h,.01f,0x8a6a44); },yaw,.40f,.34f);
            public void Lumber(int wall,float u,float w) => Against(wall,u,w,.62f,() => { for(int k=0;k<5;k++) for(int i=0;i<3;i++) m.Box((i*k%3)*.05f-.05f,.10f+k*.115f,-.12f-i*.19f,w-.15f*(k%3),.095f,.175f,new[]{Honey,Pine2,0xd8ab72}[(i+k)%3],0,(k*5+i*3)%5*.4f-.8f); });
            public void Coal(float x,float z,float yaw=0) => At(x,z,() => { m.Box(0,.26f,.36f,1.1f,.5f,.06f,Oak); foreach(int s in new[]{-1,1}) m.Box(s*.54f,.22f,0,.06f,.42f,.76f,Oak); m.Box(0,.13f,-.36f,1.1f,.25f,.06f,Oak); for(int i=0;i<34;i++) m.Rock(m.Rand(-.45f,.45f),m.Rand(.12f,.36f),m.Rand(-.26f,.3f),.10f,.085f,.09f,i%4==0?0x3a383e:0x241f24,6); m.Rod(P(.2f,.30f,-.1f),P(.52f,1.05f,.25f),.02f,.02f,Honey,6); },yaw,.68f,.48f);
            public void Stool(float x,float z,int c=Oak) => At(x,z,() => { if(Kits.Real) { Fit(m,Kit.Stool,0,0,0,x*70,.46f,.52f,.46f); return; } m.Post(0,0,.46f,.06f,.20f,c,14); for(int i=0;i<3;i++) { float a=i*2.094f; m.Rod(P(.10f*(float)Math.Cos(a),.47f,.10f*(float)Math.Sin(a)),P(.19f*(float)Math.Cos(a),0,.19f*(float)Math.Sin(a)),.024f,.02f,c,6); } },0,.26f);
            // A small round table with something on it.
            public void Side(float x,float z,Bit bit,int cloth=-1,float radius=.36f) => At(x,z,() => { if(Kits.Real) { if(radius>.38f || cloth<0 && radius<.33f) Fit(m,Kit.Nightstand,0,0,0,x*9%14-7,radius*1.75f,.70f,radius*1.75f); else Fit(m,Kit.Pedestal,0,0,0,x*40,radius*2,.70f,radius*2); if(cloth>=0) m.Post(0,0,.70f,.012f,radius*.82f,cloth,18); Knick(bit,0,.713f,0); return; } m.Post(0,0,.66f,.045f,radius,Oak,18); m.Post(0,0,.08f,.6f,.045f,Walnut,9); for(int i=0;i<3;i++) { float a=i*2.094f+.5f; m.Rod(P(0,.16f,0),P(.26f*(float)Math.Cos(a),.02f,.26f*(float)Math.Sin(a)),.028f,.022f,Walnut,6); } if(cloth>=0) { m.Post(0,0,.70f,.012f,radius+.02f,cloth,18); m.Post(0,0,.56f,.148f,radius+.05f,cloth,18,.93f); } Knick(bit,0,.715f,0); },0,radius+.08f);
            public void Churn(float x,float z) => At(x,z,() => { if(Kits.Real) { m.Set(Kit.Churn,0,0,0,x*30,1); return; } m.Post(0,0,0,.62f,.19f,Pine2,12,.72f); foreach(float y in new[]{.08f,.30f,.52f}) m.Post(0,0,y,.035f,.195f-y*.085f,Iron,12); m.Post(0,0,.62f,.04f,.15f,Oak,12); m.Post(0,0,.64f,.48f,.016f,Honey,7); },0,.26f);
            public void Globe(float x,float z) => At(x,z,() => { m.Post(0,0,0,.06f,.26f,Walnut,12); m.Post(0,0,0,.72f,.045f,Walnut,9); for(int i=0;i<20;i++) { float a=i*.31416f,b=a+.31416f; m.Rod(P(.34f*(float)Math.Cos(a),.92f,.34f*(float)Math.Sin(a)),P(.34f*(float)Math.Cos(b),.92f,.34f*(float)Math.Sin(b)),.022f,.022f,Oak,6); } m.Ball(0,.94f,0,.27f,.27f,.27f,0x5f8a94); foreach(var (a,b,c) in new[]{(-.1f,.1f,-.20f),(.12f,-.04f,-.21f),(-.04f,-.12f,-.20f),(.1f,.18f,-.12f)}) m.Ball(a,.94f+b,c,.10f,.075f,.06f,0xb99a5a); },0,.36f);
            public void Easel(float x,float z,float yaw,Art art) => At(x,z,() => { foreach(int s in new[]{-1,1}) m.Rod(P(s*.10f,1.75f,.02f),P(s*.42f,0,-.16f),.022f,.022f,Honey,6); m.Rod(P(0,1.7f,.02f),P(0,0,.42f),.02f,.02f,Honey,6); m.Box(0,.72f,-.14f,.85f,.05f,.10f,Honey); int from=m.points.Count; Paint(1.15f,.78f,.72f,art,3); for(int i=from;i<m.points.Count;i++) m.points[i]+=P(0,0,-.06f); },yaw,.45f,.35f);

            public void Litter(float x,float z,float rx,float rz,int n,Mess kind) => At(x,z,() =>
            {
                for(int i=0;i<n;i++)
                {
                    float q=(float)Math.Sqrt(m.Rand(0,1)),t=m.Rand(0,6.283f),a=rx*q*(float)Math.Cos(t),b=rz*q*(float)Math.Sin(t),yaw=m.Rand(0,180),y=.008f+.0004f*(i%20),c=(float)Math.Cos(yaw),s=(float)Math.Sin(yaw);
                    switch(kind)
                    {
                        case Mess.Shavings: for(int k=0;k<4;k++) { float u=k*1.25f,v=u+1.25f; m.Rod(P(a+.045f*(float)Math.Cos(u)*c+k*.012f,.045f+.035f*(float)Math.Sin(u),b+.045f*(float)Math.Cos(u)*s),P(a+.045f*(float)Math.Cos(v)*c+k*.012f+.012f,.045f+.035f*(float)Math.Sin(v),b+.045f*(float)Math.Cos(v)*s),.011f,.011f,i%2==0?0xe6c07c:0xd8a95f,4); } break;
                        case Mess.Straw: m.Rod(P(a,y,b),P(a+c*.20f,y+.006f,b+s*.20f),.009f,.007f,i%3==0?0xe6cb7c:0xcda950,4); break;
                        case Mess.Papers: m.Box(a,y,b,.24f,.008f,.32f,i%3==0?Linen:Paper,0,yaw); for(int k=0;k<4;k++) { float o=-.09f+k*.055f; m.Box(a+o*(float)Math.Sin(yaw*.0174533f),y+.006f,b+o*(float)Math.Cos(yaw*.0174533f),.16f,.003f,.012f,0x8d8272,0,yaw); } break;
                        case Mess.Hair: m.Rod(P(a,y,b),P(a+c*.07f,y+.01f,b+s*.07f),.012f,.004f,new[]{0x3a2820,0x6a4a30,0xa07a48,0x2a2022}[i%4],4); break;
                        case Mess.Shells: m.Ball(a,.014f,b,.022f,.012f,.014f,i%2==0?0xcda872:0xb58d58); break;
                        case Mess.Cards: m.Box(a,y,b,.11f,.006f,.16f,Linen,0,yaw); m.Box(a,y+.005f,b,.035f,.003f,.045f,i%2==0?Red:Black,0,yaw+45); break;
                        case Mess.Scraps: m.Box(a,y,b,m.Rand(.07f,.20f),.008f,m.Rand(.05f,.12f),new[]{Red,Green,0x4a5a7a,0xb9853f,Linen,0x6a4a72}[i%6],0,yaw); break;
                        case Mess.Blocks: m.Box(a,.055f,b,.11f,.11f,.11f,new[]{Red,0x4a6a8a,Gold,0x5f7a48}[i%4],0,yaw); break;
                        case Mess.Petals: m.Ball(a,.012f,b,.028f,.006f,.020f,i%2==0?0xd8574a:0xf0d9c8); break;
                        case Mess.Soot: for(int k=0;k<4;k++) m.Rock(a+m.Rand(-.13f,.13f),.014f,b+m.Rand(-.13f,.13f),m.Rand(.014f,.045f),.016f,m.Rand(.014f,.04f),k%3==0?0x4a444a:0x2a252a,5); break;
                        case Mess.Coins: m.Post(a,b,.004f,.010f,.034f,i%3==0?0xb8bcc0:Brass,10); break;
                    }
                }
            });

            // ---- Small things for shelves, tables and counters ----
            public void Knick(Bit bit,float x,float y,float z)
            {
                switch(bit)
                {
                    case Bit.Books: if(Kits.Real) { Fit(m,Kit.Books,x,y,z,0,.40f,.22f,.17f,new[]{0x808080,0x6e8480,0x8a6a66}[(int)Math.Abs(x*7+y*5)%3]); break; } { float a=x-.17f; for(int i=0;i<5;i++) { float w=.05f+.012f*(i%3),h=.21f+.035f*((i*2)%3); m.Box(a+w/2,y+h/2,z,w,h,.17f,new[]{0x7a2f35,0x2f5a56,0x8a6a3a,0x3f4a6a,0x5a6a44}[(i+(int)Math.Abs(x*7+y*5))%5],0,0,i==4?-14:0); a+=w+.006f; } break; }
                    case Bit.Pile: for(int i=0;i<4;i++) m.Box(x+(i%2)*.015f,y+.025f+i*.05f,z,.28f-.02f*i,.046f,.20f,new[]{0x4a3a5a,0x9a5a34,0x2f5a56,0x7a2f35}[i],0,i*13-14); break;
                    case Bit.Jar: if(Kits.Real) { m.Set(Kit.Jug,x,y,z,200,.85f); m.Set(Kit.Phial,x+.20f,y,z+.02f,0,1); break; } m.Post(x,z,y,.20f,.075f,0x8fa58e,12); m.Post(x,z,y+.20f,.035f,.065f,Brass,12); m.Post(x+.17f,z+.02f,y,.15f,.06f,0xb8653c,12); m.Post(x+.17f,z+.02f,y+.15f,.03f,.05f,Linen,12); break;
                    case Bit.Vase: if(Kits.Real) { m.Set(Kit.Jug,x,y,z,140,.92f); for(int i=0;i<7;i++) { float a=i*.9f,h=.36f+.05f*(i%3); V t=P(x+.10f*(float)Math.Cos(a),y+h,z+.08f*(float)Math.Sin(a)); m.Rod(P(x,y+.16f,z),t,.007f,.006f,0x55764a,4); m.Ball(t.X,t.Y,t.Z,.040f,.034f,.040f,new[]{0xd8574a,0xf0c45a,0xe9e2d2}[i%3]); } break; } m.Post(x,z,y,.12f,.045f,0x5f86a0,12,1.6f); m.Post(x,z,y+.12f,.10f,.072f,0x5f86a0,12,.55f); for(int i=0;i<6;i++) { float a=i*1.05f,h=.36f+.05f*(i%3); V t=P(x+.10f*(float)Math.Cos(a),y+h,z+.08f*(float)Math.Sin(a)); m.Rod(P(x,y+.2f,z),t,.007f,.006f,0x55764a,4); m.Ball(t.X,t.Y,t.Z,.045f,.038f,.045f,new[]{0xd8574a,0xf0c45a,0xe9e2d2}[i%3]); } break;
                    case Bit.Plate: m.Rod(P(x,y+.15f,z+.05f),P(x,y+.16f,z+.02f),.15f,.15f,Linen,16); m.Rod(P(x,y+.16f,z+.02f),P(x,y+.161f,z+.015f),.09f,.09f,0x6a94a8,14); break;
                    case Bit.Candle: if(Kits.Real) { m.Set(Kit.Candle,x,y,z,0,.95f); m.Post(x,z,y+.228f,.05f,.014f,0xffda82,6,.1f); break; } m.Post(x,z,y,.02f,.075f,Brass,12); m.Post(x,z,y+.02f,.05f,.028f,Brass,8); m.Post(x,z,y+.07f,.15f,.022f,Linen,8); m.Post(x,z,y+.22f,.055f,.016f,0xffda82,6,.1f); break;
                    case Bit.Teapot: if(Kits.Real) { m.Set(Kit.Tea,x,y,z,0,.62f); break; } m.Ball(x,y+.09f,z,.11f,.085f,.10f,0x5f7f8a); m.Post(x,z,y+.165f,.02f,.05f,0x4d6a74,10); m.Ball(x,y+.20f,z,.018f,.018f,.018f,Brass); m.Rod(P(x+.09f,y+.07f,z),P(x+.19f,y+.15f,z),.024f,.014f,0x5f7f8a,7); m.Post(x-.20f,z-.03f,y,.07f,.04f,Linen,10,1.2f); break;
                    case Bit.Box: if(Kits.Real) { m.Set(Kit.Trunk,x,y,z,0,.21f); break; } m.Box(x,y+.07f,z,.28f,.14f,.19f,0x7a4632); m.Box(x,y+.15f,z,.30f,.03f,.21f,Oak); m.Box(x,y+.09f,z-.10f,.04f,.05f,.015f,Brass); break;
                    case Bit.Bottles: Bottles(m,x-.12f,y,z,3,.12f); break;
                    case Bit.Cactus: m.Post(x,z,y,.11f,.06f,0xb8653c,10,1.3f); m.Ball(x,y+.18f,z,.06f,.10f,.06f,0x5f8a52); m.Ball(x+.06f,y+.19f,z,.03f,.045f,.03f,0x5f8a52); m.Ball(x,y+.28f,z,.022f,.018f,.022f,0xd8574a); break;
                    case Bit.Apples: if(Kits.Real) { m.Set(Kit.Bowl,x,y,z,0,1); for(int i=0;i<5;i++) m.Ball(x+.07f*(float)Math.Cos(i*1.57f)*(i<4?1:0),y+(i<4?.08f:.14f),z+.07f*(float)Math.Sin(i*1.57f)*(i<4?1:0),.048f,.048f,.048f,i%2==0?0xb8453a:0xc7a243); break; } m.Post(x,z,y,.09f,.09f,0x8a6a4a,14,1.7f); for(int i=0;i<5;i++) m.Ball(x+.075f*(float)Math.Cos(i*1.57f)*(i<4?1:0),y+(i<4?.11f:.18f),z+.075f*(float)Math.Sin(i*1.57f)*(i<4?1:0),.055f,.055f,.055f,i%2==0?0xb8453a:0xc7a243); break;
                    case Bit.Skull: m.Ball(x,y+.12f,z,.085f,.09f,.10f,0xe6dcc4); m.Box(x,y+.045f,z-.045f,.09f,.06f,.08f,0xdccfb2); foreach(int s in new[]{-1,1}) m.Ball(x+s*.035f,y+.115f,z-.088f,.022f,.024f,.016f,0x2a2022); m.Ball(x,y+.08f,z-.098f,.010f,.016f,.008f,0x2a2022); break;
                    case Bit.Mug: m.Post(x,z,y,.11f,.048f,0x5e7f9a,11); m.Post(x,z,y+.108f,.004f,.040f,0x3a241c,11); m.Rod(P(x+.045f,y+.03f,z),P(x+.075f,y+.055f,z),.009f,.009f,0x5e7f9a,5); m.Rod(P(x+.075f,y+.055f,z),P(x+.045f,y+.09f,z),.009f,.009f,0x5e7f9a,5); break;
                    case Bit.Loaf: m.Box(x,y+.012f,z,.38f,.024f,.22f,Oak); m.Ball(x-.03f,y+.075f,z,.14f,.075f,.075f,0xb87a3f); for(int i=0;i<3;i++) m.Box(x-.09f+i*.06f,y+.142f,z,.012f,.012f,.08f,0xe0b679,0,24); m.Box(x+.14f,y+.05f,z,.02f,.09f,.10f,0xe9cf9c,0,0,-20); break;
                    case Bit.Candy: for(int k=0;k<2;k++) { float a=x+(k-.5f)*.21f; m.Post(a,z,y,.20f,.08f,k==0?0xd9b7a6:0xb9cfc4,12); for(int i=0;i<5;i++) m.Ball(a+.055f*(float)Math.Cos(i*1.26f),y+.05f+i*.028f,z-.055f,.028f,.028f,.028f,i%2==0?Red:Linen); m.Post(a,z,y+.20f,.035f,.055f,Brass,12); } break;
                    case Bit.Lamp: Lampstand(m,x,y,z); break;
                    case Bit.Clock: if(Kits.Real) { m.Set(Kit.Mantelclock,x,y,z,0,1.1f); break; } m.Box(x,y+.03f,z,.34f,.06f,.16f,Walnut); m.Box(x,y+.17f,z,.24f,.24f,.13f,Oak); m.Rod(P(x,y+.17f,z-.065f),P(x,y+.17f,z-.075f),.09f,.09f,Linen,16); m.Box(x,y+.195f,z-.08f,.012f,.06f,.006f,Black); m.Box(x+.02f,y+.17f,z-.08f,.05f,.012f,.006f,Black); m.Ball(x,y+.30f,z,.03f,.03f,.03f,Brass); break;
                    case Bit.Ink: m.Post(x,z,y,.075f,.05f,0x2f3a4a,8,.75f); m.Rod(P(x,y+.05f,z),P(x+.11f,y+.30f,z+.03f),.004f,.016f,Linen,5); m.Box(x-.18f,y+.008f,z,.22f,.012f,.28f,Paper,0,12); break;
                    case Bit.Money: m.Ball(x,y+.09f,z,.11f,.10f,.09f,0xc9b27a); m.Post(x,z,y+.17f,.05f,.035f,0xc9b27a,9,1.7f); m.Post(x,z,y+.165f,.02f,.04f,Red,9); for(int i=0;i<4;i++) m.Post(x+.18f,z-.03f,y+i*.014f,.013f,.035f,Brass,10); break;
                    case Bit.Papers: for(int i=0;i<4;i++) m.Box(x+(i%2)*.02f,y+.006f+i*.010f,z,.24f,.009f,.32f,i%2==0?Paper:Linen,0,i*9-12); break;
                    case Bit.Scales: m.Post(x,z,y,.03f,.09f,Brass,12); m.Post(x,z,y,.30f,.012f,Brass,7); m.Rod(P(x-.17f,y+.30f,z),P(x+.17f,y+.28f,z),.009f,.009f,Brass,5); foreach(int s in new[]{-1,1}) { m.Rod(P(x+s*.17f,y+.29f-s*.01f,z),P(x+s*.17f,y+.14f-s*.01f,z),.003f,.003f,Brass,3); m.Post(x+s*.17f,z,y+.12f-s*.01f,.022f,.055f,Brass,12,1.25f); } break;
                    case Bit.Chess: m.Box(x,y+.015f,z,.42f,.03f,.42f,Walnut); for(int i=0;i<6;i++) for(int j=0;j<6;j++) if((i+j)%2==0) m.Box(x-.15f+i*.06f,y+.032f,z-.15f+j*.06f,.058f,.004f,.058f,Linen); for(int i=0;i<9;i++) m.Post(x-.15f+(i*4%6)*.06f,z-.15f+(i*5%6)*.06f,y+.032f,.05f+.02f*(i%3),.018f,i%2==0?Black:0xd8b98a,7,.5f); break;
                    case Bit.Toy: m.Box(x,y+.14f,z,.20f,.09f,.07f,0xa8443c); m.Box(x+.11f,y+.22f,z,.06f,.14f,.06f,0xa8443c,0,0,-18); m.Box(x+.16f,y+.27f,z,.11f,.05f,.055f,0xa8443c); foreach(int s in new[]{-1,1}) { m.Box(x+s*.07f,y+.07f,z,.03f,.09f,.06f,Oak); foreach(int t in new[]{-1,1}) m.Rod(P(x+s*.08f,y+.035f,z+t*.04f),P(x+s*.08f,y+.035f,z+t*.06f),.035f,.035f,Gold,10); } break;
                    case Bit.Doll: m.Post(x,z,y,.17f,.09f,0x6f8fb0,10,.3f); m.Ball(x,y+.22f,z,.05f,.052f,.048f,0xe6b793); m.Ball(x,y+.245f,z+.012f,.053f,.042f,.05f,0x9a5a34); foreach(int s in new[]{-1,1}) m.Rod(P(x+s*.035f,y+.15f,z),P(x+s*.10f,y+.08f,z-.03f),.015f,.013f,0xe6b793,5); break;
                    case Bit.Pie: m.Post(x,z,y,.05f,.13f,Slate,14,1.25f); m.Post(x,z,y+.045f,.03f,.145f,0xc98d4c,14,.9f); for(int i=-1;i<=1;i++) { m.Box(x+i*.06f,y+.078f,z,.018f,.008f,.2f,0x9a4a34); } break;
                    case Bit.Cards: for(int i=0;i<5;i++) { m.Box(x-.14f+i*.07f,y+.004f+i*.001f,z-.05f+(i*3%4)*.04f,.09f,.006f,.13f,Linen,0,i*23); m.Box(x-.14f+i*.07f,y+.009f+i*.001f,z-.05f+(i*3%4)*.04f,.03f,.002f,.04f,i%2==0?Red:Black,0,i*23); } for(int i=0;i<5;i++) m.Post(x+.20f+(i%2)*.06f,z+.08f-(i%3)*.05f,y,.012f*(1+i%3),.03f,i%2==0?Brass:0xb8bcc0,10); break;
                    case Bit.Eggs: if(Kits.Real) { m.Set(Kit.Basket,x,y,z,20,.30f); for(int i=0;i<7;i++) m.Ball(x+(i<6?.06f*(float)Math.Cos(i*1.05f):0),y+.085f,z+(i<6?.05f*(float)Math.Sin(i*1.05f):0),.030f,.038f,.030f,i%3==0?0xd9b18c:0xf0e6d2); break; } m.Post(x,z,y,.09f,.11f,0xb08a52,12,1.4f); for(int i=0;i<7;i++) m.Ball(x+(i<6?.075f*(float)Math.Cos(i*1.05f):0),y+.10f,z+(i<6?.075f*(float)Math.Sin(i*1.05f):0),.034f,.042f,.034f,i%3==0?0xd9b18c:0xf0e6d2); break;
                    case Bit.Globe: m.Post(x,z,y,.02f,.08f,Walnut,12); m.Post(x,z,y,.09f,.015f,Brass,7); m.Ball(x,y+.21f,z,.12f,.12f,.12f,0x5f8a94); foreach(var (a,b) in new[]{(-.04f,.05f),(.05f,-.02f),(-.02f,-.06f)}) m.Ball(x+a,y+.21f+b,z-.085f,.045f,.035f,.035f,0xb99a5a); break;
                    case Bit.Brass: m.Box(x,y+.015f,z,.14f,.03f,.18f,Black); m.Rod(P(x,y+.03f,z+.05f),P(x,y+.20f,z+.05f),.014f,.014f,Brass,6); m.Rod(P(x,y+.10f,z-.03f),P(x,y+.34f,z+.02f),.022f,.028f,Brass,9); m.Box(x,y+.09f,z-.01f,.11f,.012f,.10f,Black); break;
                    case Bit.Glasses: foreach(int s in new[]{-1,1}) { for(int i=0;i<8;i++) { float a=i*.7854f,b=a+.7854f; m.Rod(P(x+s*.045f+.034f*(float)Math.Cos(a),y+.012f,z+.03f*(float)Math.Sin(a)),P(x+s*.045f+.034f*(float)Math.Cos(b),y+.012f,z+.03f*(float)Math.Sin(b)),.005f,.005f,Brass,4); } } m.Box(x-.02f,y+.004f,z+.02f,.30f,.008f,.22f,Paper,0,-8); break;
                    case Bit.Yarn: m.Ball(x-.08f,y+.065f,z,.075f,.065f,.07f,0xa8443c); m.Ball(x+.07f,y+.06f,z+.03f,.065f,.06f,.065f,0x4a6a8a); m.Rod(P(x-.16f,y+.04f,z-.05f),P(x+.10f,y+.16f,z+.04f),.007f,.005f,Honey,5); m.Rod(P(x-.02f,y+.15f,z-.06f),P(x+.02f,y+.02f,z+.12f),.007f,.005f,Honey,5); break;
                    case Bit.Pipe: m.Post(x-.08f,z,y,.14f,.065f,0x7a4632,12); m.Ball(x-.08f,y+.16f,z,.025f,.025f,.025f,Brass); m.Post(x+.09f,z-.02f,y+.01f,.06f,.026f,0x5a3226,9); m.Rod(P(x+.09f,y+.03f,z-.02f),P(x+.21f,y+.06f,z+.02f),.009f,.008f,Black,5); break;
                    case Bit.Abacus: m.Box(x,y+.13f,z,.36f,.26f,.03f,Walnut,-10); m.Box(x,y+.13f,z-.012f,.31f,.21f,.02f,Linen,-10); for(int i=0;i<4;i++) for(int k=0;k<6;k++) m.Ball(x-.12f+k*.036f+(k>2+i%2?.06f:0),y+.055f+i*.05f,z-.045f+i*.009f,.015f,.017f,.015f,i%2==0?Red:0x3a2a26); break;
                    case Bit.Trophy: m.Post(x,z,y,.05f,.07f,Walnut,12); m.Post(x,z,y+.05f,.07f,.018f,Brass,8); m.Post(x,z,y+.12f,.13f,.035f,Brass,12,2.1f); foreach(int s in new[]{-1,1}) { m.Rod(P(x+s*.06f,y+.22f,z),P(x+s*.11f,y+.18f,z),.009f,.009f,Brass,5); m.Rod(P(x+s*.11f,y+.18f,z),P(x+s*.045f,y+.14f,z),.009f,.009f,Brass,5); } break;
                    case Bit.Radish: for(int i=0;i<4;i++) { float a=x-.12f+i*.08f; m.Ball(a,y+.045f,z,.04f,.045f,.04f,0xd08a3a); m.Rod(P(a,y+.05f,z+.03f),P(a+.02f,y+.09f,z+.18f),.012f,.022f,0x5f8a52,5); } break;
                }
            }
        }
    }
}
