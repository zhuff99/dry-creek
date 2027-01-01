using System;
using V = System.Numerics.Vector3;
using static DryCreek.Model;

namespace DryCreek
{
    public static class Frontier
    {
        const int Wood=0x92502e, Dark=0x553329, Pine=0xda9351, Iron=0x394250, Teal=0x317372,
            Light=0xffda82, Red=0xa53d2b, Canvas=0xffe6af, Leaf=0x648442;

        public static Model Landscape()
        {
            var m = new Model();
            // Level ground inside the fences. Country draws the rest, creek bed included.
            const float over=RanchLand.Edge+2.5f,low=RanchLand.South-1.5f; 
            void Slab(float x0,float x1,float z0,float z1) => m.Box((x0+x1)/2,-.6f,(z0+z1)/2,x1-x0,1.2f,z1-z0,0xdba161);
            const float px0=RanchLand.PondX-7,px1=RanchLand.PondX+7,pz0=RanchLand.PondZ-6,pz1=RanchLand.PondZ+6;
            Slab(-over,px0,low,7.5f); Slab(px1,over,low,7.5f); Slab(px0,px1,low,pz0); Slab(px0,px1,pz1,7.5f); Basin(m,px0,pz0,14,12);
            for (int side=-1; side<=1; side+=2)
            {
                for (int i=0;i<156;i++)
                {
                    float x=m.Rand(-over+.5f,over-.5f), z=10.5f+side*m.Rand(1.78f,2.25f);
                    Stones.Lay(m,x,-0.18f,z,m.Rand(.25f,.7f),m.Rand(.22f,.5f),.38f,i%2==0?0xaa795c:0xbf8659);
                    if(i%4==0) Grass(m,x,z+side*.3f,1.8f,0x78954e);
                }
            }
            // Wagon trail and dusty tracks.
            m.Box(0,.006f,0,over*2,.018f,1.9f,0xedbd7b);
            m.Box(0,.012f,3.35f,1.7f,.014f,8.3f,0xedbd7b);
            for (int i=0;i<240;i++)
            {
                m.Box(m.Rand(-over+1.5f,over-1.5f),.021f,(i%2==0?.57f:-.57f)+m.Rand(-.046f,.046f),
                    m.Rand(.15f,1.3f),.01f,m.Rand(.027f,.095f),0xd7a069);
            }
            BackForty(m);
            Tree(m,-9,5.5f,1.45f); Tree(m,3.6f,6.7f,1.12f);
            Cactus(m,-7.7f,1.7f,1.1f); Cactus(m,8,-1.6f,.83f); Cactus(m,1.9f,5.8f,.91f);
            for (int s=-1;s<=1;s+=2)
            {
                for (int i=1;i<6;i+=2) Fence(m,s*i,-6.3f,s*(i+2),-6.3f);
                Fence(m,s*6.2f,-6.3f,s*6.2f,-4.55f);
                Fence(m,s*6.2f,-4.55f,s*6.2f,-2.8f);
                for(int i=0;i<4;i++) Fence(m,s*(2+i*2),7.4f,s*(4+i*2),7.4f);
            }
            Yard(m);
            HorseModels.Rail(m,RanchState.RailX,RanchState.RailZ);
            Sign(m,13.42f,1.34f,1);
            Sign(m,-1.21f,4.92f,0);
            Tower(m);
            Wagon(m);
            Crate(m,-2.2f,1.72f);
            Barrel(m,-7.05f,2.14f);
            Barrel(m,-7.46f,2.84f);
            // Clumps of flowering sage along the path and the fence corners.
            foreach(var anchor in new[] { P(-6.91f,0,-2.3f),P(6.94f,0,-2.2f),P(-1.47f,0,2.73f),
                P(4.93f,0,2.02f),P(7.86f,0,3.72f),P(-1.47f,0,5.47f),P(-8.13f,0,2.38f),
                P(-5.93f,0,-5.7f),P(5.84f,0,-5.83f),P(-7.8f,0,-6.46f) })
            {
                for(int i=0;i<12;i++)
                {
                    float x=anchor.X+m.Rand(-.44f,.44f), z=anchor.Z+m.Rand(-.23f,.23f);
                    float h=m.Rand(.15f,.41f);
                    if(Kits.Real) { if(i%3==0) Kits.Flowers(m,x,-.01f,z,.95f+h*2,(anchor.X*anchor.X+i*.137f)%1); else if(i%3==1) Grass(m,x,z,.6f+h*1.6f,0x7c8a40); continue; }
                    m.Rock(x,h*.4f,z,.19f,h*.77f,.2f,i%2==0?0x64773b:0x919744,6);
                    m.Rock(x,h*1.21f,z,.073f,.069f,.079f,i%3==0?0xffcf38:0xeb5d2b,5);
                }
            }
            return m;
        }

        // The pond is dug out of the yard.
        static void Basin(Model m,float x0,float z0,int wide,int deep)
        {
            const int fine=3; int w=wide*fine,d=deep*fine;
            V At(int i,int j) { float x=x0+(float)i/fine,z=z0+(float)j/fine; return P(x,RanchLand.Basin(x,z),z); }
            V Up(V p) => V.Normalize(P(RanchLand.Basin(p.X-.2f,p.Z)-RanchLand.Basin(p.X+.2f,p.Z),.4f,RanchLand.Basin(p.X,p.Z-.2f)-RanchLand.Basin(p.X,p.Z+.2f)));
            for(int j=0;j<d;j++) for(int i=0;i<w;i++)
            {
                V a=At(i,j),b=At(i,j+1),c=At(i+1,j+1),e=At(i+1,j);
                m.Land(a,b,c,Up(a),Up(b),Up(c),0xdba161); m.Land(a,c,e,Up(a),Up(c),Up(e),0xdba161);
            }
        }

        static void BackForty(Model m)
        {
            const int e=RanchLand.Edge, south=RanchLand.South;
            m.Box(0,.006f,south*.5f,.96f,.017f,-south,0xe9b873);
            m.Box(0,.006f,RanchLand.Cross,RanchLand.HomeEdge*2,.017f,.96f,0xe9b873);
            for(int i=0;i<8200;i++)
            {
                float x=m.Rand(-e-1,e+1), z=m.Rand(south-1,8);
                // Trodden bare near home, and rougher where nobody has been.
                if(i%3==0 && !RanchLand.Home(x,z)) continue;
                if(RanchLand.Shore(x,z)<1.3f) continue;
                float w=m.Rand(.055f,.29f);
                m.Rock(x,.016f,z,w,.012f,w*.67f,i%3==0?0xc99454:0xe6bf71,5);
                if(Math.Abs(x)<.91f || Math.Abs(z)<1 || Math.Abs(z-RanchLand.Cross)<.82f && Math.Abs(x)<RanchLand.HomeEdge) continue;
                // Low ground cover stays below planted soil. Tall growth belongs to clearable cells.
                // Lush in the grove and the south pasture, sparse on the open flats.
                bool meadow=x<-7 || z<-10;
                if(i%2==0 || meadow) Grass(m,x,z,m.Rand(.24f,meadow?.52f:.38f),i%3==0?0x8f8a3c:meadow?0x6f8234:0xa8954a);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=south;i<8;i+=2)
                    if(side<0 || i>=2 || i< -2) RangeFence(m,side*RanchLand.Fence,i,side*RanchLand.Fence,i+2);
                for(int i=1;i<e/2;i++) RangeFence(m,i*2*side,RanchLand.Gate,(i+1)*2*side,RanchLand.Gate);
            }
            // A low bank of sandstone, reeds, flowering pads and a small plank landing.
            m.offset=P(RanchLand.PondX,0,RanchLand.PondZ);
            for(int i=0;i<92;i++)
            {
                float a=i*.0682955f,s=(float)Math.Sin(a),c=(float)Math.Cos(a);
                if(s<-.68f || c>.83f) continue;
                float x=4.68f*c,z=3.52f*s;
                float w=m.Rand(.117f,.54f);
                Stones.Lay(m,x,.045f,z,w,w*.63f,w*.81f,i%2==0?0xbd8262:0x95684e);
                if(i%3==0)
                {
                    Grass(m,x*1.057f,z*1.056f,Kits.Real?1.6f:2.38f,0x53803f);
                    if(Kits.Real) { float k=.62f+.30f*(i*7%10)/10; m.Put(i%2==0?Kit.Reed1:Kit.Reed2,P(x,-.02f,z),i*2.3f,P(k,k*1.05f,k)); continue; }
                    m.Post(x,z,0,.75f,.025f,0x45652b,5);
                    m.Post(x,z,.73f,.24f,.062f,0x834229,6);
                }
            }
            for(int i=0;i<19;i++)
            {
                float x=m.Rand(-3.4f,3.4f),z=m.Rand(.77f,2.05f);
                if(Kits.Real) { float k=.75f+m.Rand(.16f,.31f)*2; m.Put(i%4==0?Kit.Lily2:Kit.Lily1,P(x,RanchLand.PondTop+.016f,z),i*2.1f,P(k,k,k),i%4==0?0x9a8890:0x808080); continue; }
                m.Post(x,z,.049f,.025f,m.Rand(.16f,.31f),i%2==0?0x7ca443:0x449260,8);
                if(i%4==0) m.Rock(x,.124f,z,.117f,.081f,.12f,0xff9b83);
            }
            for(int i=-4;i<6;i++) m.Box(4.05f+i*.29f,.099f,0,.274f,.15f,1.64f,Wood);
            for(int i=-1;i<=1;i+=2) { m.Post(4.13f,.734f*i,-.5f,1.06f,.106f,Dark); m.Post(3.0f,.734f*i,-.8f,1.36f,.1f,Dark); }
            m.offset=P(0,0,0);
        }

        public static void Sign(Model m,float x,float z,int heading)
        {
            m.Post(x,z,0,1.91f,.097f,Wood,6);
            m.Box(x,1.47f,z-.125f,1.51f,.62f,.147f,Dark);
            m.Box(x,1.47f,z-.211f,1.44f,.55f,.06f,Pine);
            int s=heading==0?1:heading;
            if(heading==0)
            {
                m.Box(x,1.45f,z-.252f,.07f,.36f,.034f,Dark);
                for(int side=-1;side<=1;side+=2) m.Box(x+side*.097f,1.55f,z-.252f,.061f,.29f,.034f,Dark,0,0,side*45);
            }
            else
            {
                m.Box(x,1.47f,z-.252f,.88f,.076f,.038f,Dark);
                for(int side=-1;side<=1;side+=2) m.Box(x+.349f*s,1.47f+side*.084f,z-.252f,.323f,.082f,.038f,Dark,0,0,-side*s*37);
            }
            for(int side=-1;side<=1;side+=2) m.Rock(x+side*.622f,1.47f,z-.264f,.042f,.043f,.025f,Iron);
        }

        static void Yard(Model m)
        {
            // Drying line between the cottonwood and the practice rail.
            for(int s=-1;s<=1;s+=2) m.Post(-11.82f+s*1.86f,5.02f,0,2.29f,.087f,Wood,7);
            for(int i=-2;i<=2;i++)
            {
                float x=-11.82f+i*.74f,h=1.919f+.032f*i*i;
                m.Box(x,h,5.01f,.76f,.032f,.032f,Dark,0,0,i*5);
                for(int s=-1;s<=1;s+=2) m.Box(x+s*.18f,h,4.96f,.043f,.18f,.059f,Pine);
            }
            // Saw logs, stacked hay and a field sentinel.
            for(int i=0;i<3;i++)
            for(int j=0;j<4-i;j++)
            {
                float x=-1.48f+j*.334f+i*.167f,y=.18f+.285f*i;
                m.Rod(P(x,y,6),P(x,y,6.97f),.168f,.17f,Wood,9);
                m.Rod(P(x,y,5.982f),P(x,y,6),.14f,.14f,Pine,9);
            }
            for(int j=0;j<3;j++)
            {
                float x=8.37f+(j==2?.61f:1.23f*j),y=j==2?.96f:.33f;
                m.Box(x,y,5.84f,1.21f,.621f,.86f,0xe4ac42);
                for(int side=-1;side<=1;side+=2) m.Box(x+side*.32f,y,5.84f,.049f,.648f,.885f,Wood);
            }
            m.offset=P(5.82f,0,-5.94f);
            m.Post(0,0,0,1.89f,.066f,Wood);
            m.Box(0,1.38f,0,1.43f,.067f,.084f,Wood);
            m.Post(0,0,.7f,.761f,.263f,Teal,7,.84f);
            for(int s=-1;s<=1;s+=2) m.Box(s*.385f,1.345f,0,.41f,.234f,.237f,Teal,0,0,s*11);
            m.Rock(0,1.72f,0,.262f,.278f,.225f,Canvas);
            m.Post(0,0,1.86f,.072f,.42f,Pine);
            m.Post(0,0,1.92f,.225f,.287f,Pine,8,.69f);
            m.Post(0,0,1.43f,.097f,.241f,Red);
            for(int i=-1;i<=1;i+=2) m.Box(.097f*i,1.735f,-.205f,.05f,.076f,.026f,Iron);
            m.offset=P(0,0,0);
        }

        public static void Tree(Model m,float x,float z,float h,float detail=1) => Foliage.Tree(m,x,z,h,detail);

        public static void Grass(Model m,float x,float z,float scale,int color)
        {
            if(Kits.Real)
            {
                // Takes as many turns at the dice as the drawn one, so everything after it stays where it was.
                float pick=0,dry=0; for(int j=0;j<35;j++) { float r=m.Rand(0,1); if(j==0) pick=r; if(j==1) dry=r; }
                Kits.Grass(m,x,-.012f,z,(.27f+.12f*dry)*scale,Mix(color,0xd9c46a,dry*.45f),pick); return;
            }
            m.sway=.2f;
            for(int j=0;j<7;j++)
            {
                float a=j*2.4f+x, c=(float)Math.Cos(a),s=(float)Math.Sin(a);
                float w=.026f*scale,out_=m.Rand(.02f,.09f)*scale;
                float bx=x+c*out_,bz=z+s*out_;
                var tip=P(bx+c*m.Rand(.03f,.16f)*scale,m.Rand(.16f,.36f)*scale,bz+s*m.Rand(.03f,.16f)*scale);
                m.Tri(P(bx-s*w,0,bz+c*w),tip,P(bx+s*w,0,bz-c*w),Mix(color,0xd9c46a,m.Rand(0,.45f)));
            }
            m.sway=0;
        }

        public static void Cactus(Model m,float x,float z,float s) => Foliage.Cactus(m,x,z,s);

        // The boundary fence: hand-split rails on posts that have settled every which way.
        static void RangeFence(Model m,float x,float z,float x2,float z2)
        {
            float Off(float a,float b,int seed) => RanchLand.Noise((int)Math.Round(a*2),(int)Math.Round(b*2),seed)-.5f;
            void Upright(float a,float b)
            {
                float h=.98f+Off(a,b,41)*.26f;
                m.Rod(P(a,-.05f,b),P(a+Off(a,b,42)*.16f,h,b+Off(a,b,43)*.16f),.085f+Off(a,b,44)*.03f,.07f,Wood,8);
                if(Off(a,b,45)>.02f) for(int i=0;i<3;i++) Grass(m,a+m.Rand(-.25f,.25f),b+m.Rand(-.25f,.25f),m.Rand(.8f,1.5f),0x8a8a3f);
            }
            Upright(x,z); Upright(x2,z2);
            for(int i=0;i<2;i++)
            {
                float y=.36f+i*.38f;
                bool down=i==1 && Off(x+x2,z+z2,46)>.44f;
                float dip=down?-y+.08f:Off(x2,z2,47+i)*.13f;
                m.Rod(P(x,y+Off(x,z,47+i)*.13f,z),P(x2,y+dip,z2),.056f,.047f,Mix(Pine,Wood,.25f+Off(x,z2,49)*.7f),7);
            }
        }

        static void Fence(Model m,float x,float z,float x2,float z2)
        {
            for(int i=0;i<2;i++)
            {
                m.Box(i==0?x:x2,.45f,i==0?z:z2,.15f,.9f,.15f,Wood);
                float y=.32f+i*.39f;
                m.Box((x+x2)/2,y,(z+z2)/2,Math.Abs(x2-x)+.094f,.128f,Math.Abs(z2-z)+.094f,Pine);
            }
        }

        public static Model House(int swatch,bool expanded)
        {
            var m=new Model();
            int trim=swatch==0?Red:RanchBuildings.Colors[swatch];
            m.offset=P(-4.6f,0,4.4f);
            m.Box(0,.2f,0,4.9f,.4f,3.7f,Dark);
            for(int i=0;i<10;i++)
            {
                float y=.41f+.215f*i;
                m.Box(0,y,0,4.75f,.211f,3.46f,i%3==0?0xb86436:0xc77b40);
                for(int s=-1;s<=1;s+=2) m.Box(s*2.26f,y,0,.24f,.21f,3.86f,i%2==0?Wood:Pine);
            }
            for(int i=0;i<6;i++) m.Box(0,2.51f+i*.175f,0,4.62f-i*.73f,.18f,3.46f,Wood);
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*1.46f;
                m.Box(x,1.58f,-1.79f,1.08f,1.13f,.14f,Dark);
                m.Box(x,1.58f,-1.88f,.91f,.96f,.06f,Light);
                m.Box(x,1.58f,-1.94f,.064f,.99f,.07f,Wood);
                m.Box(x,1.6f,-1.94f,.94f,.062f,.07f,Wood);
                m.Box(x,1,-1.92f,1.23f,.12f,.27f,Pine);
                m.Box(s*2.12f,1.59f,-1.85f,.21f,1.16f,.08f,Teal);
                for(int i=0;i<14;i++)
                {
                    m.Box(s*1.32f,3.02f,-2.02f+i*.31f,2.99f,.15f,.301f,swatch==0 && i%3==0?0x96362b:trim,0,0,-s*24);
                    m.Box(s*1.32f,3.12f,-2.16f+i*.31f,3,.045f,.037f,swatch==0?0xce603c:trim,0,0,-s*24);
                }
                m.Box(s*1.32f,2.99f,-2.18f,3.02f,.219f,.13f,Pine,0,0,-s*24);
                m.Box(s*2.29f,1.21f,-2.61f,.155f,2.4f,.155f,Wood);
                m.Box(s*1.97f,2.04f,-2.61f,.9f,.12f,.12f,Wood,0,0,-s*45);
            }
            m.Box(0,3.67f,0,.19f,.17f,4.49f,Dark);
            m.Box(0,1.28f,-1.8f,1.17f,2.08f,.18f,Dark);
            for(int i=-2;i<=2;i++) m.Box(i*.195f,1.26f,-1.92f,.188f,1.88f,.091f,Teal);
            m.Rock(.34f,1.21f,-2,.079f,.079f,.079f,Light);
            m.Box(0,2.46f,-2.31f,5.39f,.13f,1.56f,swatch==0?0x7e392c:trim,-12);
            for(int i=-8;i<9;i++) m.Box(i*.306f,2.54f,-2.31f,.032f,.035f,1.56f,0xb96139,-12);
            m.Box(0,2.31f,-3.06f,5.44f,.116f,.13f,Pine);
            for(int i=0;i<2;i++)
            {
                float z=i*.9f-.95f;
                m.Box(2.408f,1.57f,z,.055f,.92f,.74f,Dark);
                m.Box(2.451f,1.57f,z,.044f,.771f,.634f,Light);
                m.Box(2.489f,1.57f,z,.036f,.805f,.058f,Wood);
                m.Box(2.489f,1.57f,z,.036f,.074f,.693f,Wood);
            }
            // Lantern hanging from the porch and a wooden star on the gable.
            m.Post(.91f,-2.75f,1.68f,.6f,.025f,Iron);
            m.Post(.91f,-2.75f,1.69f,.29f,.121f,Light,6);
            m.Post(.91f,-2.75f,1.62f,.079f,.146f,Iron,6);
            m.Post(.91f,-2.75f,1.98f,.11f,.155f,Iron,6,.42f);
            for(int i=0;i<5;i++)
            {
                float t=i*1.25664f;
                var center=P(0,2.95f,-1.81f);
                var side=P(.103f*(float)Math.Cos(t),-.103f*(float)Math.Sin(t),0);
                var tip=P(.284f*(float)Math.Sin(t),.284f*(float)Math.Cos(t),0);
                m.Tri(center-side,center+tip,center+side,Light);
            }
            for(int i=0;i<18;i++) m.Box(-2.46f+i*.29f,.225f,-2.35f,.278f,.16f,1.17f,Pine);
            m.Box(0,.09f,-3.14f,1.86f,.18f,.49f,Wood);
            for(int i=0;i<7;i++) m.Box(1.57f,2.72f+i*.224f,.83f,.62f,.214f,.76f,i%2==0?0x926458:0xb57a50);
            m.Box(1.57f,4.28f,.83f,.79f,.2f,.91f,Dark);
            if(expanded)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<6;i++) m.Box(s*(1.09f+i*.209f),.622f,-2.891f,.066f,.62f,.077f,Canvas);
                    m.Box(s*1.618f,.949f,-2.891f,1.216f,.095f,.112f,Canvas);
                    m.Box(s*1.62f,.53f,-3.071f,1.1f,.36f,.32f,trim);
                    for(int i=0;i<9;i++) m.Rock(s*1.62f+i*.106f-.413f,.769f,-3.08f,.109f,.153f,.124f,
                        i%2==0?Leaf:0xe24748,6);
                    m.Box(s*.584f,3.825f,-1.55f,1.339f,.109f,1.65f,trim,0,0,-s*26);
                    m.Box(s*.584f,3.825f,-2.395f,1.339f,.117f,.079f,Canvas,0,0,-s*26);
                }
                m.Box(0,3.324f,-1.488f,1.948f,.752f,1.677f,Wood);
                for(int j=0;j<4;j++) m.Box(0,3.706f+j*.09f,-1.49f,1.812f-j*.41f,.114f,1.656f,Wood);
                m.Box(0,3.458f,-2.361f,.932f,.498f,.101f,Canvas);
                for(int i=-1;i<=1;i++) m.Box(i*.279f,3.458f,-2.428f,.214f,.397f,.042f,Light);
            }
            return m;
        }

        static void Tower(Model m)
        {
            for(int s=-1;s<=1;s+=2)
            {
                for(int f=-1;f<=1;f+=2)
                    m.Rod(P(6+s*.91f,0,4.5f+f*.91f),P(6+s*.2f,4.58f,4.5f+f*.2f),.092f,.071f,Wood,5);
                m.Rod(P(6+s*.84f,.4f,3.69f),P(6-s*.43f,3.43f,4.11f),.056f,.056f,Pine,5);
                m.Rod(P(5.19f,.4f,4.5f+s*.84f),P(5.61f,3.43f,4.5f-s*.43f),.056f,.056f,Pine,5);
            }
            m.Box(6,3.58f,4.5f,1.55f,.13f,1.55f,Wood);
            m.Box(6,4.71f,4.51f,.32f,.24f,1.3f,Iron);
            m.Box(6,4.72f,5.52f,.08f,.74f,.95f,Red);
        }

        public static Model Rotor()
        {
            var m=new Model();
            m.Rod(P(0,0,-.16f),P(0,0,.19f),.24f,.24f,Red,12);
            for(int i=0;i<14;i++)
            {
                float a=i*(360f/14),t=a*.0174533f;
                float x=(float)Math.Cos(t),y=(float)Math.Sin(t);
                m.Box(.83f*x,.83f*y,0,1.42f,.035f,.048f,Iron,0,0,a);
                m.Box(1.21f*x,1.21f*y,0,.83f,.275f,.066f,i%2==0?Canvas:0xb1bcb3,0,0,a+7);
                m.Box(1.54f*x,1.54f*y,-.04f,.12f,.275f,.068f,Red,0,0,a+7);
            }
            return m;
        }

        static void Wagon(Model m)
        {
            m.offset=P(10.4f,0,2.83f);
            for (int s=-1;s<=1;s+=2)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    m.Rod(P(s*.98f,.51f,j*.78f),P(s*.98f,.51f,j*.93f),.52f,.52f,Dark,12);
                    m.Rod(P(s*.98f,.51f,j*.94f),P(s*.98f,.51f,j*.98f),.42f,.42f,Wood,12);
                    for(int k=0;k<5;k++) m.Box(s*.98f,.51f,j, .87f,.05f,.035f,Pine,0,0,k*36);
                    m.Rod(P(s*.98f,.51f,j),P(s*.98f,.51f,j*1.09f),.12f,.12f,Iron,9);
                }
                m.Box(s*1.35f,1.51f,-.58f,.1f,2,.1f,Wood);
            }
            m.Box(0,.95f,0,3,.58f,1.59f,Wood);
            for (int j=0;j<11;j++)
            {
                m.Box(-1.55f+j*.31f,2.53f,0,.31f,.094f,2.24f,j%2==0?Teal:Canvas,-9);
                m.Box(-1.55f+j*.31f,2.2f,-1.09f,.31f,.29f,.058f,j%2==0?Teal:Canvas);
            }
            for (int i=-3;i<=3;i++) m.Rock(i*.3f,1.32f,-.54f,.18f,.16f,.18f,i%2==0?Red:Leaf);
            m.offset=default;
        }

        static void Barrel(Model m,float x,float z)
        {
            m.Post(x,z,0,.86f,.34f,Wood,12);
            for(int i=0;i<3;i++) m.Post(x,z,.07f+i*.35f,.061f,.351f,Iron,12);
        }

        static void Crate(Model m,float x,float z)
        {
            m.Box(x,.42f,z,1.21f,.78f,.89f,Wood);
            for(int i=-1;i<=1;i+=2) m.Box(x,.42f,z-.47f,1.24f,.099f,.06f,Pine,0,0,i*31);
            m.Box(x,.87f,z,1.31f,.13f,.98f,Pine);
            m.Box(x,.97f,z,.66f,.1f,.5f,Canvas);
        }

        public static Model Well(bool fixedUp)
        {
            var m = new Model();
            m.Post(0,0,.01f,.64f,.88f,0x947362,12);
            m.Post(0,0,.64f,.14f,.94f,0xc49e78,12);
            m.Post(0,0,.78f,.01f,.68f,fixedUp?Model.Still:Dark,12);
            for(int i=-1;i<=1;i+=2)
            {
                m.Box(i*.74f,1.11f,0,.125f,fixedUp?1.78f:1,.15f,Wood);
                m.Box(i*.48f,fixedUp?2.08f:1,.0f,1.2f,.16f,1.9f,Red,0,0,fixedUp?-i*23:19);
            }
            return m;
        }
    }
}
