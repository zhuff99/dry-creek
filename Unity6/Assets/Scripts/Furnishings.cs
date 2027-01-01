using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Furniture somebody really made, at the sizes the rooms were planned for. The rule checks see the drawn kind instead.
    public static partial class Rooms
    {
        // Leans the wood toward a colour without hiding its grain.
        static int Tint(int color,float much=.34f) => Mix(0x808080,color,much);

        // What sacks are made of, and glass in a mirror on a dim wall.
        const int Burlap=0xf0d8b0,Silver=0x5e686c;
        static void Fit(Model m,Kit kit,float x,float y,float z,float degrees,float w,float h=0,float d=0,int tone=0x808080) => m.Fit(kit,x,y,z,degrees,w,h,d,tone);

        static void RealTable(Model m,float x,float z,float w,float d,int color,float top=.845f)
        {
            if(w>=1.6f) Fit(m,Kit.Longtable,x,0,z,0,w,top,d,Tint(color)); else Fit(m,Kit.Table,x,0,z,0,w,top,d,Tint(color));
        }
        // Half the beds are wood with a blanket over them. The others are iron, and keep their quilts.
        static bool Iron_(int quilt) => (quilt>>4&1)==1;
        static void RealBed(Model m,float x,float z,int quilt,float l,float w)
        {
            if(!Iron_(quilt)) { Fit(m,Kit.Bed,x,0,z,0,w+.06f,1.40f,l+.06f,Tint(quilt,.22f)); return; }
            Fit(m,Kit.Ironbed,x,0,z,0,w+.10f,1.25f,l+.12f);
        }
        // A counter is as many lengths as it needs, closed at both ends.
        static void RealBar(Model m,float x,float z,float w,float d,int face,float top=1.13f)
        {
            int n=Math.Max(1,(int)Math.Round(w/2.3f)); float k=(d+.18f)/.81f; for(int i=0;i<n;i++) Fit(m,Kit.Counter,x-w/2+(i+.5f)*w/n,0,z-.085f*k,0,w/n+.01f,top,.99f*k,Mix(0xb49c84,face,.28f));
            foreach(int s in new[]{-1,1}) m.Box(x+s*(w/2+.01f),top/2-.03f,z,.05f,top-.05f,d+.06f,Mix(Walnut,Black,.35f));
        }
        static void RealBottles(Model m,float x,float y,float z,int n,float gap)
        {
            for(int i=0;i<n;i++) { int k=(i*5+n*3)%7; var kit=k<3?Kit.Bottle:k<5?Kit.Flask:Kit.Phial; float s=kit==Kit.Flask?.72f:kit==Kit.Phial?1.05f:.86f+.06f*(i*3%3); m.Set(kit,x+i*gap+.02f*(i*7%3-1),y,z+.03f*(i*5%3-1),i*47,s*Math.Min(1,gap/.15f),new[]{0xd8c49a,0x8cc49a,0xe0945a,0xa8b4c4,0xc4a878}[(i*3+n)%5]); }
        }
        // Tins, jars, boxes and sacks. Height is how much room there is above the board.
        static void Goods(Model m,float x,float y,float z,int pick)
        {
            switch(pick%9)
            {
                case 0: m.Set(Kit.Jug,x,y,z,pick*40,.95f,new[]{0x9a9a9a,0xb08a6a,0x7c94a4}[pick/9%3]); break;
                case 1: m.Set(Kit.Box,x,y,z,pick*7%16-8,.26f,new[]{0xd8c4a0,0xc07a60,0x88a89a}[pick/9%3]); m.Set(Kit.Box,x+.02f,y+.13f,z,pick*11%20-10,.22f,0xd8c4a0); break;
                case 2: m.Set(Kit.Basket,x,y,z,pick*31,.30f,0xe0c8a0); break;
                case 3: RealBottles(m,x-.10f,y,z,3,.11f); break;
                case 4: Fit(m,Kit.Sack,x,y,z,pick*25,.30f,.17f,.26f,Burlap); break;
                case 5: m.Set(Kit.Books,x,y,z-.04f,pick*3%8-4,.52f,0xa89a88); break;
                case 6: m.Set(Kit.Bowl,x,y,z,pick*50,.9f,0xc0a890); m.Set(Kit.Bowl,x,y+.045f,z,pick*80,.85f,0xc0a890); break;
                case 7: foreach(int s in new[]{-1,1}) { int c=new[]{0xb8453a,0x3f6a72,0xc7973f,0x5d6f43}[(pick+s+1)%4]; m.Post(x+s*.075f,z,y,.17f,.062f,c,14); m.Post(x+s*.075f,z,y+.045f,.075f,.0635f,Linen,14); m.Post(x+s*.075f,z,y+.17f,.012f,.065f,0xb8b4a8,14); } break;
                default: m.Set(Kit.Fruit,x,y,z,pick*35,.52f,0xa89a88); break;
            }
        }
        static readonly float[] boards={.075f,.47f,.82f,1.17f,1.53f,1.98f};
        // Shelves with something on them. Which things depends on where they stand.
        static void RealShelf(Model m,float x,float z,int kind=-1,float w=1.55f,float h=2.46f)
        {
            Fit(m,Kit.Shelves,x,0,z,0,w,h,.56f,0x947a62); int seed=Math.Abs((int)(x*13+z*7));
            for(int k=0;k<boards.Length;k++) { float y=boards[k]*h/2.46f; if(kind==1) { RealBottles(m,x-w*.36f,y,z-.05f,(int)(w*4.6f),.155f); continue; } for(int i=0;i<4;i++) { int p=seed+k*5+i*7; if(p%6==0) continue; Goods(m,x+(i-1.5f)*w*.225f,y,z-.06f,p); } }
        }
        // Shelves of books, a few of them lying about.
        static void RealBooks(Model m,float w,float h,int wood,bool papers,Action<int,float,float,float> odd)
        {
            Fit(m,Kit.Shelves,0,0,-.24f,0,w+.04f,h,.46f,Mix(0x947a62,wood,.30f));
            for(int k=0;k<boards.Length;k++)
            {
                float y=boards[k]*h/2.46f,room=(k<5?boards[k+1]-boards[k]:.42f)*h/2.46f-.04f,tall=Math.Min(.27f,room),from=-w/2+.13f,end=w/2-.13f;
                while(from<end-.14f)
                {
                    float r=m.Rand(0,1); if(r<.16f) { from+=m.Rand(.08f,.20f); continue; }
                    if(r<(papers?.5f:.27f) && end-from>.34f) { odd(papers && r<.42f?1:0,from+.16f,y,-.24f); from+=.35f; continue; }
                    float wide=Math.Min(end-from,m.Rand(.24f,.52f)); Fit(m,Kit.Books,from+wide/2,y,-.26f,0,wide,tall*m.Rand(.86f,1),.17f,new[]{0xa09080,0x7c9c98,0xa89468,0xb07c70,0x8088a0}[m.rng.Next(5)]); from+=wide+.01f;
                }
            }
        }
        static void RealBench(Model m,float x,float z,float w,int heading,int seats)
        {
            // Pews for the church, settles and benches for everywhere else.
            if(seats>=4) { for(int i=0;i<2;i++) Fit(m,Kit.Pew,x+(i-.5f)*w/2,0,z,heading,w/2+.02f,1.05f,.62f); return; }
            int n=w>2.4f?2:1; for(int i=0;i<n;i++) if(((int)Math.Abs(x*3+z*5)&1)==0) Fit(m,Kit.Settee,x+(i-(n-1)*.5f)*w/n,0,z,heading==180?0:180,w/n,1.02f,.60f); else Fit(m,Kit.Seat,x+(i-(n-1)*.5f)*w/n,0,z,heading==180?0:180,w/n,1.05f,.62f);
        }
        static void RealFire(Model m,float x,float z)
        {
            // The scanned hearth, with a plastered breast above it where its own chimney would be.
            m.Box(x,2.85f,z+.38f,2.3f,1.2f,.60f,0xa58a70); Fit(m,Kit.Fireplace,x,0,z,0,2.9f,2.26f,1.32f);
            // The scan has no sides.
            foreach(int s in new[]{-1,1}) m.Box(x+s*1.455f,1.10f,z+.16f,.05f,2.18f,1.0f,0x8c7c6a);
        }
    }
}
