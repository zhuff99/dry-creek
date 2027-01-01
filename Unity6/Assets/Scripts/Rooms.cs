using System;
using static DryCreek.Model;

namespace DryCreek
{
    // Ranch covers everything outdoors. Town is only still found in older saves.
    public enum Place { Ranch, Cabin, Town, Store, Workshop, Barn, Cellar, Smithy, Indoors }

    // Interior coordinates are shared by the model, movement and interaction tests.
    public static partial class Rooms
    {
        const int Walnut=0x613629, Cedar=0x9c542e, Honey=0xc68141, Black=0x30202a,
            Gold=0xf5b548, Cream=0xffe3ad, Red=0xb33536, Green=0x296762, Slate=0x55505a;

        public static bool Inside(Place area) => area==Place.Cellar || area==Place.Barn || area==Place.Cabin || area==Place.Store || area==Place.Workshop || area==Place.Smithy || area==Place.Indoors;

        // How much further each wall stands from the middle than it does in the cabin.
        static bool Trade(Place area) => area==Place.Store || area==Place.Workshop || area==Place.Smithy;
        public static float Wide(Place area) => area==Place.Indoors?Current?.wide??0:Trade(area)?1.8f:0;
        public static float Deep(Place area) => area==Place.Indoors?Current?.deep??0:Trade(area)?1.4f:0;

        public static bool Blocked(Place room,float x,float z)
        {
            bool Near(float a,float b,float w,float d) => Math.Abs(x-a)<w && Math.Abs(z-b)<d;
            if(room==Place.Indoors) return Current==null || Current.Blocked(x,z);
            if(room==Place.Barn) return Math.Abs(x)>1.34f || z>4.15f || z< -4.62f;
            float wide=Wide(room),deep=Deep(room);
            if(Math.Abs(x)>4.64f+wide || Math.Abs(z)>3.36f+deep) return true;
            if(room==Place.Store && Math.Abs(x)>3.65f+wide && z< -2.1f) return true;
            if(Trade(room)) foreach(var b in Stock(room)) if(b.Hit(x,z)) return true;
            if(room!=Place.Cabin) return z>.54f+deep || (Math.Abs(x)>3.54f+wide && z> -1.8f+deep);
            return Near(-3.72f,1.43f,1.23f,1.85f) || Near(-1.91f,2.91f,.88f,.77f)
                || Near(.11f,3.16f,1.01f,.69f) || Near(2.96f,3.18f,1.67f,1.08f)
                || Near(2.95f,-.34f,1.97f,.94f) || Near(-3.42f,-2.77f,1.48f,.82f)
                || Near(3.79f,-2.81f,1.01f,.78f);
        }

        static void Shell(Model m,int rug,float wide=0,float deep=0,Look look=null)
        {
            look??=new Look(); int trim=look.trim; m.built=true;
            m.Box(0,-.27f,0,10.72f+2*wide,.44f,7.98f+2*deep,Black);
            m.Box(0,-.052f,0,10.24f+2*wide,.058f,7.61f+2*deep,Walnut);
            int rows=19+(int)Math.Round(deep*5); float row=(7.2f+2*deep)/(rows-1);
            for(int i=0;i<rows;i++)
            {
                float z=-3.6f-deep+i*row;
                float seam=m.Rand(-3.2f-wide*.6f,3.2f+wide*.6f);
                for(int s=-1;s<=1;s+=2)
                {
                    float end=s*(5.12f+wide);
                    int c=look.floor[m.rng.Next(4)];
                    m.Box((end+seam)/2,-.04f,z,Math.Abs(end-seam)-.014f,.08f,row-.011f,c);
                    m.Post(seam+s*.094f,z,.001f,.005f,.019f,Walnut,6);
                }
            }
            // The side walls stand full height at the back and drop toward the camera.
            float drop=-.48f-deep*.3f,back=3.96f+deep,front=-3.915f-deep;
            for(int j=0;j<11;j++)
            {
                float y=.155f+.306f*j;
                int wood=j%2==0?look.a:look.b;
                m.Box(0,y,3.87f+deep,10.64f+2*wide,.298f,.34f,wood);
                for(int s=-1;s<=1;s+=2)
                {
                    // Cut away the near side of the room to keep furniture and exits visible.
                    m.Box(s*(5.16f+wide),y,j<3?0:(drop+back)/2,.33f,.298f,j<3?7.85f+2*deep:back-drop,wood);
                    if(j<2) m.Box(s*(3.11f+wide/2),y,-3.87f-deep,4.14f+wide,.291f,.24f,wood);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(s*(5.16f+wide),3.45f,(drop+back)/2,.43f,.18f,back-drop+.1f,trim);
                m.Box(s*(5.16f+wide),1,(front+drop)/2,.42f,.16f,drop-front+.015f,trim);
                m.Box(s*(3.11f+wide/2),.648f,-3.88f-deep,4.18f+wide,.096f,.32f,trim);
                m.Box(s*1.04f,.43f,-3.88f-deep,.25f,.87f,.32f,Honey);
                m.Box(s*(4.93f+wide),1.7f,3.6f+deep,.24f,3.49f,.31f,trim);
            }
            // Posts along a long back wall.
            for(int i=1;i<(int)(wide/1.3f)+1 && wide>2;i++) for(int s=-1;s<=1;s+=2) m.Box(s*((4.93f+wide)*i/((int)(wide/1.3f)+1)),1.7f,3.71f+deep,.2f,3.49f,.1f,trim);
            m.Box(0,3.48f,3.87f+deep,10.75f+2*wide,.19f,.52f,trim);
            Lining(m,look,wide,deep);
            for(int j=0;j<3;j++) m.Box(0,-.068f*j,-3.86f-deep-.28f*j,1.87f,.11f,.26f,Honey);
            // Handwoven runner with stepped diamonds and a fringe.
            float at=-1.45f-deep;
            if(look.rug!=Rug.Diamonds) { Lay(m,look.rug,0,at,look.rug==Rug.Hide?3.0f:3.1f,look.rug==Rug.Braided?1.9f:look.rug==Rug.Hide?2.3f:1.6f,look.weave); return; }
            rug=look.weave==Red?rug:look.weave;
            m.Box(0,.013f,at,3.16f,.023f,1.6f,rug);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(0,.03f,at+s*.68f,3.13f,.01f,.085f,Cream);
                m.Box(0,.031f,at+s*.54f,3.13f,.009f,.046f,Gold);
                for(int i=0;i<17;i++) m.Box(s*1.63f,.021f,at-.74f+i*.092f,.13f,.02f,.038f,Cream);
            }
            for(int i=-2;i<=2;i++)
            {
                m.Box(i*.59f,.032f,at,.37f,.012f,.37f,Cream,0,45);
                m.Box(i*.59f,.042f,at,.202f,.012f,.202f,Green,0,45);
            }
        }

        static void Window(Model m,float x)
        {
            bool was=m.built; m.built=true;
            m.Box(x,2.06f,3.65f,1.95f,1.63f,.12f,Walnut);
            m.Box(x,2.06f,3.566f,1.72f,1.42f,.056f,0x92d6dc);
            m.Box(x,2.05f,3.51f,.075f,1.47f,.09f,Honey);
            m.Box(x,2.06f,3.5f,1.75f,.066f,.09f,Honey);
            m.Box(x,1.26f,3.43f,2.15f,.12f,.4f,Honey);
            m.Box(x,2.96f,3.42f,2.32f,.083f,.089f,Walnut); m.built=was;
            for(int s=-1;s<=1;s+=2)
            for(int i=0;i<3;i++)
            {
                m.Box(x+s*(.91f-i*.109f),2.42f,3.38f,.147f,1.1f,.124f,i==1?0x38817a:Green,0,0,-s*9);
                m.Box(x+s*(.91f-i*.096f),1.66f,3.36f,.16f,.52f,.117f,Green,0,0,s*16);
            }
        }

        static void Chest(Model m,float x,float z)
        {
            if(Kits.Real) { if(((int)Math.Abs(x*3+z*5)&1)==0) { Fit(m,Kit.Trunk,x,0,z,(x*50+z*30)%9-4,1.25f,.62f,.76f); m.Set(Kit.Box,x+.15f,.62f,z+.05f,8,.50f); } else { Fit(m,Kit.Chest,x,0,z,(x*50+z*30)%9-4,1.15f,.72f,.68f); m.Set(Kit.Basket,x-.05f,.72f,z,x*40,.55f); } return; }
            m.Box(x,.35f,z,1.18f,.59f,.75f,Cedar);
            m.Box(x,.73f,z,1.22f,.19f,.78f,Honey);
            for(int s=-1;s<=1;s+=2) m.Box(x+s*.405f,.46f,z,.092f,.783f,.805f,Slate);
            m.Box(x,.51f,z-.412f,.2f,.235f,.061f,Gold);
            m.Box(x,.519f,z-.45f,.042f,.08f,.019f,Black);
        }

        static void Shelf(Model m,float x,float z)
        {
            if(Kits.Real) { RealShelf(m,x,z); return; }
            for(int s=-1;s<=1;s+=2) m.Box(x+s*.725f,1.23f,z,.117f,2.46f,.59f,Walnut);
            for(int i=0;i<5;i++) m.Box(x,.17f+.55f*i,z,1.55f,.092f,.595f,Honey);
            for(int i=0;i<15;i++)
            {
                float xx=x-.5f+i%4*.34f, y=.22f+i/4*.55f;
                int c=new[]{Green,Red,Slate,Cream,Honey}[i%5];
                if(i%3==0) m.Box(xx,y+.17f,z,.29f,.34f,.41f,c);
                else
                {
                    m.Post(xx,z,y,.268f,.112f,c);
                    m.Post(xx,z,y+.268f,.117f,.055f,Gold);
                    m.Post(xx,z,y+.067f,.112f,.116f,Cream);
                }
            }
        }

        static void Fireside(Model m,bool picture)
        {
            if(Kits.Real) { RealFire(m,2.96f,3.02f); if(picture) new Deco(new Room(m)).Mantelpiece(2.96f); return; }
            // Sandstone hearth, iron grate, stacked logs and mantel.
            m.Box(2.96f,1.2f,3.41f,2.68f,2.4f,.58f,0x634a40);
            m.Box(2.96f,.74f,3.05f,1.92f,1.42f,.164f,0x2b1a1a);
            for(int i=0;i<7;i++)
            for(int j=-2;j<=2;j++)
            {
                if(i<4 && Math.Abs(j)<2) continue;
                m.Box(2.96f+j*.54f,.19f+i*.366f,3.257f,.531f,.35f,m.Rand(.84f,.96f),
                    new[]{0xc59565,0xb17c56,0xae8364,0xe5b67f}[(i+j+3)%4]);
            }
            m.Box(2.96f,.103f,2.81f,2.88f,.205f,1.17f,0x9e7959);
            m.Box(2.96f,1.869f,2.97f,3.04f,.178f,1.055f,Walnut);
            for(int i=-2;i<=2;i++) m.Box(2.96f+i*.252f,.34f,2.796f,.17f,.184f,.586f,0x6a3423,0,i*12);
            m.Box(2.96f,.385f,2.489f,1.64f,.054f,.064f,Slate);
            for(int s=-1;s<=1;s+=2) m.Post(2.96f+s*.74f,2.489f,.208f,.46f,.046f,Slate);
            if(!picture) return;
            m.Box(2.96f,2.44f,2.733f,1.078f,.91f,.146f,Walnut);
            m.Box(2.96f,2.44f,2.645f,.916f,.75f,.054f,0xf49146);
            m.Rod(P(3.16f,2.59f,2.61f),P(3.16f,2.59f,2.57f),.107f,.107f,Cream,12);
            m.Tri(P(2.51f,2.079f,2.6f),P(2.87f,2.62f,2.6f),P(3.41f,2.079f,2.6f),0x6f3940);
        }

        public static Model Cabin()
        {
            var m=new Model();
            Shell(m,Red);
            Window(m,-2.42f);
            // Turned posts, slatted headboard and a stitched quilt.
            const float x=-3.72f, z=1.43f;
            if(Kits.Real) { Fit(m,Kit.Bed,x,0,z,0,1.95f,1.62f,2.94f,Mix(0x868080,Red,.22f)); }
            else {
            m.Box(x,.38f,z,1.89f,.24f,2.88f,Walnut);
            m.Box(x,.62f,z,1.8f,.32f,2.76f,Cream);
            m.Box(x,.94f,z+1.398f,1.94f,1.08f,.14f,Honey);
            for(int s=-1;s<=1;s+=2)
            {
                for(int t=-1;t<=1;t+=2)
                {
                    float top=t>0?1.66f:1.045f;
                    m.Post(x+s*.901f,z+t*1.376f,0,top,.094f,Walnut);
                    m.Rock(x+s*.901f,top,z+t*1.376f,.127f,.136f,.127f,0xcc8a47);
                }
                m.Rock(x+s*.411f,.854f,z+.934f,.47f,.194f,.38f,0xffedd0);
            }
            m.Box(x,.78f,z-.388f,1.875f,.211f,1.98f,Red);
            for(int j=-1;j<=1;j++)
            for(int i=-1;i<=1;i++)
            {
                m.Box(x+j*.56f,.893f,z-.388f+i*.49f,.32f,.012f,.32f,0xe96742,0,45);
                m.Box(x+j*.56f,.902f,z-.388f+i*.49f,.155f,.011f,.155f,Cream,0,45);
            }
            m.Box(x,.906f,z+.461f,1.84f,.056f,.24f,Cream);
            m.Box(x,.589f,z-1.416f,1.675f,.6f,.096f,Red);
            m.Box(x,.43f,z-1.47f,1.688f,.101f,.034f,Gold);
            }
            Chest(m,-1.91f,2.91f);
            Shelf(m,.11f,3.16f);
            Fireside(m,true);
            KitchenModels.Hearth(m);
            // Table with mismatched chairs, candle, place setting and pitcher.
            if(Kits.Real)
            {
                RealTable(m,2.95f,-.34f,1.95f,1.35f,Honey,1.075f); m.Set(Kit.Carver,1.68f,0,-.36f,262,1.18f); m.Set(Kit.Stool,4.2f,0,-.30f,20,1.0f);
            }
            else {
            for(int s=-1;s<=1;s+=2)
            {
                float xx=2.95f+s*1.205f;
                m.Post(xx,-.34f,0,.58f,.111f,Walnut);
                m.Box(xx,.565f,-.34f,.57f,.133f,.586f,Honey);
                if(s<0) m.Box(xx-.25f,.951f,-.34f,.095f,.86f,.563f,Cedar);
                for(int f=-1;f<=1;f+=2) m.Box(2.95f+s*.6f,.49f,-.34f+f*.445f,.121f,.98f,.121f,Walnut);
            }
            m.Box(2.95f,1,-.34f,1.76f,.147f,1.35f,Honey);
            }
            m.Box(2.95f,1.079f,-.34f,.47f,.02f,1.34f,Green);
            m.Post(2.48f,-.46f,1.079f,.047f,.244f,Cream,12);
            m.Post(3.43f,-.58f,1.079f,.219f,.111f,Green);
            m.Post(2.95f,-.1f,1.094f,.076f,.183f,Gold);
            m.Post(2.95f,-.1f,1.17f,.34f,.072f,Cream);
            if(Kits.Real) { Fit(m,Kit.Dresser,-3.42f,0,-2.77f,0,2.2f,1.31f,.95f,0x98805f); m.Set(Kit.Jug,-3.86f,1.31f,-2.77f,140,1.35f); m.Set(Kit.Books,-2.95f,1.31f,-2.72f,4,.9f); m.Set(Kit.Candle,-2.52f,1.31f,-2.85f,0,1.1f); }
            else {
            m.Box(-3.42f,.63f,-2.77f,2.14f,1.17f,.88f,Walnut);
            m.Box(-3.42f,1.247f,-2.77f,2.27f,.133f,.98f,Honey);
            for(int i=0;i<3;i++)
            {
                m.Box(-3.42f,.279f+i*.352f,-3.235f,1.984f,.31f,.082f,Cedar);
                for(int s=-1;s<=1;s+=2) m.Box(-3.42f+s*.49f,.279f+i*.352f,-3.31f,.123f,.078f,.071f,Gold);
            }
            m.Post(-3.86f,-2.77f,1.31f,.32f,.165f,Green);
            }
            for(int i=-2;i<=2;i++)
            {
                m.Rod(P(-3.86f,1.5f,-2.77f),P(-3.86f+i*.1f,1.95f,-2.77f),.019f,.01f,Green);
                m.Rock(-3.86f+i*.1f,1.975f,-2.77f,.094f,.082f,.079f,i%2==0?Gold:Red);
            }
            if(Kits.Real) { m.Set(Kit.Cask,4.064f,0,-2.81f,40,1.17f); m.Set(Kit.Bucket,3.14f,0,-2.81f,25,1.35f); return m; }
            m.Post(4.064f,-2.81f,0,1.049f,.457f,Cedar,12);
            for(int i=0;i<3;i++) m.Post(4.064f,-2.81f,.086f+i*.429f,.068f,.47f,Slate,12);
            m.Post(3.14f,-2.81f,0,.49f,.243f,Slate,8,1.28f);
            m.Post(3.14f,-2.81f,.49f,.018f,.29f,0x4a9fab);
            return m;
        }

        public static Model Hatch()
        {
            var m=new Model();
            m.Box(0,.03f,0,1.26f,.054f,1.163f,Black);
            for(int i=-2;i<=2;i++) m.Box(i*.23f,.061f,0,.214f,.052f,1.092f,Honey);
            for(int s=-1;s<=1;s+=2) m.Box(s*.429f,.102f,0,.127f,.041f,1.16f,Slate);
            m.Box(0,.142f,-.319f,.246f,.073f,.082f,Gold);
            return m;
        }

        public static Model Cellar()
        {
            var m=new Model();
            Shell(m,Green);
            for(int s=-1;s<=1;s+=2)
            {
                Shelf(m,3.61f*s,3.17f);
                if(Kits.Real) { for(int i=-1;i<=1;i++) Fit(m,i*s>0?Kit.Barrel:Kit.Cask,s*4.163f,0,i*1.377f,i*70+s*20,1.20f,1.37f,1.20f); } else { for(int i=-1;i<=1;i++)
                {
                    m.Post(s*4.163f,i*1.377f,0,1.37f,.618f,Cedar,12);
                    for(int j=0;j<3;j++) m.Post(s*4.163f,i*1.377f,.103f+j*.543f,.081f,.634f,Slate,12);
                } }             }
            if(Kits.Real) { RealBar(m,0,1.421f,6.757f,.894f,Walnut,1.207f); } else { m.Box(0,.55f,1.421f,6.757f,1.1f,.894f,Walnut);
            m.Box(0,1.151f,1.421f,6.895f,.112f,1.03f,Honey); }             for(int i=-2;i<=2;i++)
            {
                m.Box(i*1.163f,1.327f,3.31f,.106f,2.654f,.615f,Walnut);
                if(i==2) continue;
                for(int j=0;j<4;j++)
                {
                    float x=i*1.163f+.572f,y=.189f+j*.637f;
                    m.Box(x,y,3.301f,1.119f,.091f,.712f,Honey);
                    m.Post(x,3.297f,y+.068f,.31f,.439f,(i+j)%2==0?Gold:0xe09133,12);
                }
            }
            for(int i=-1;i<=1;i++) m.Post(i*.832f,1.433f,1.207f,.289f,.392f,Gold,12);
            return m;
        }

        // A coal hearth under a brick hood, bellows, an anvil on its stump and work waiting on the wall.
        static void Forge(Model m)
        {
            if(Kits.Real) { Fit(m,Kit.Forge,-3.35f,0,2.88f,0,2.35f,3.42f,1.60f); for(int i=0;i<26;i++) m.Rock(-3.35f+m.Rand(-.5f,.5f),.95f,2.80f+m.Rand(-.28f,.28f),.10f,.075f,.09f,i%3==0?0xffb62e:i%3==1?0xff6a22:0x3a2628,5); Fit(m,Kit.Bellows,-1.45f,0,2.85f,180,1.45f,1.30f,.95f);
 } else { m.Box(-3.35f,.52f,2.95f,2.3f,1.04f,1.35f,0x7a4236);
            for(int i=0;i<4;i++) for(int j=0;j<6;j++) m.Box(-4.33f+j*.39f+(i%2)*.1f,.14f+i*.255f,2.265f,.36f,.225f,.05f,new[]{0x8f4c3a,0xa35a43,0x7b4034}[(i+j)%3]);
            m.Box(-3.35f,1.09f,2.95f,2.42f,.10f,1.46f,0x5c5558);
            m.Box(-3.35f,1.13f,2.85f,1.35f,.06f,.85f,Black);
            for(int i=0;i<26;i++) m.Rock(-3.35f+m.Rand(-.6f,.6f),1.18f,2.85f+m.Rand(-.36f,.36f),.10f,.075f,.09f,i%3==0?0xffb62e:i%3==1?0xff6a22:0x3a2628,5);
            m.Box(-3.35f,2.42f,3.12f,1.9f,.24f,1.1f,0x8f4c3a); m.Box(-3.35f,2.75f,3.2f,1.5f,.44f,.95f,0xa35a43); m.Box(-3.35f,3.2f,3.3f,1.05f,.6f,.75f,0x7b4034);
            foreach(int s in new[]{-1,1}) m.Box(-3.35f+s*1.0f,1.75f,3.3f,.24f,1.3f,.7f,0x8f4c3a);
            // Bellows.
            m.Box(-1.75f,.98f,2.95f,.86f,.07f,.62f,Honey,0,0,8); m.Box(-1.75f,1.32f,2.95f,.86f,.07f,.62f,Honey,0,0,-9);
            for(int i=0;i<4;i++) m.Box(-1.80f,1.05f+i*.07f,2.95f,.72f+i%2*.08f,.055f,.52f+i%2*.08f,i%2==0?Walnut:0x7f4a35);
            m.Rod(P(-2.15f,1.14f,2.95f),P(-2.75f,1.12f,2.92f),.075f,.035f,Slate,8); m.Rod(P(-1.35f,1.38f,2.95f),P(-.82f,1.62f,2.95f),.03f,.03f,Walnut,7); }             // Anvil, on the counter side of the room.
            if(Kits.Real) { Fit(m,Kit.Anvil,2.35f,0,2.55f,-70,1.0f,1.12f,1.15f); m.Rod(P(2.2f,1.14f,2.42f),P(2.62f,1.14f,2.66f),.022f,.022f,Honey,7); m.Box(2.2f,1.15f,2.42f,.11f,.10f,.20f,Slate,0,30);
 } else { m.Post(2.35f,2.55f,0,.62f,.40f,Walnut,12); m.Post(2.35f,2.55f,.18f,.07f,.42f,Slate,12);
            m.Box(2.35f,.70f,2.55f,.62f,.14f,.40f,0x4d5560); m.Box(2.35f,.83f,2.55f,.36f,.16f,.26f,0x4d5560); m.Box(2.38f,.99f,2.55f,.84f,.18f,.33f,0x6d7882);
            m.Rod(P(1.98f,1.0f,2.55f),P(1.48f,1.05f,2.55f),.135f,.02f,0x6d7882,9);
            m.Rod(P(2.2f,1.13f,2.42f),P(2.72f,1.13f,2.72f),.03f,.03f,Honey,7); m.Box(2.2f,1.14f,2.42f,.13f,.12f,.24f,Slate,0,30); }             // Slack tub.
            if(Kits.Real) { Fit(m,Kit.Cask,3.95f,0,2.85f,0,.96f,.79f,.96f); } else { m.Post(3.95f,2.85f,0,.78f,.46f,Cedar,14); m.Post(3.95f,2.85f,.12f,.07f,.48f,Slate,14); m.Post(3.95f,2.85f,.58f,.07f,.48f,Slate,14); } m.Post(3.95f,2.85f,.775f,.03f,.37f,0x3f7f8c,14);
            // Tools and horseshoes on the wall.
            m.Box(1.2f,2.55f,3.6f,3.9f,.10f,.10f,Walnut); 
            for(int i=0;i<7;i++)
            {
                float x=-.45f+i*.55f;
                m.Rod(P(x,2.55f,3.52f),P(x,1.55f+i%3*.16f,3.52f),.028f,.024f,i%2==0?Honey:Slate,7);
                if(i%2==0) m.Box(x,1.52f+i%3*.16f,3.50f,.26f,.13f,.07f,0x6d7882); else m.Box(x+.07f,1.56f+i%3*.16f,3.50f,.07f,.22f,.05f,0x6d7882);
            }
            for(int i=0;i<4;i++) for(int k=0;k<6;k++)
            {
                double a=(k-.5)*Math.PI/5-.31,b=a+Math.PI/5; float x=3.55f+i%2*.55f,y=2.05f+i/2*.55f;
                m.Rod(P(x+.16f*(float)Math.Cos(a),y+.18f*(float)Math.Sin(a),3.55f),P(x+.16f*(float)Math.Cos(b),y+.18f*(float)Math.Sin(b),3.55f),.030f,.030f,0x7b8791,6);
            }
        }

        public static Model Shop(Place kind)
        {
            bool workshop=kind==Place.Workshop,smithy=kind==Place.Smithy;
            var m=new Model();
            float wide=Wide(kind),deep=Deep(kind); Shell(m,Green,wide,deep,LookOf(-1,smithy?Kind.Smithy:workshop?Kind.Carpenter:Kind.Store));
            // The wall behind the counter and everything on it stand back with the wall.
            int first=m.points.Count,stood=m.Stood;
            if(smithy) Forge(m); else Window(m,0);
            for(int i=-1;i<=1;i+=2)
            {
                if(!smithy) { Shelf(m,i*(3.51f+wide),3.14f); Shelf(m,i*(1.85f+wide),3.14f); }
                for(int j=0;j<(smithy?1:workshop?2:3);j++) Chest(m,i*(4.29f+wide),1.13f-j*1.12f);
            }
            if(Kits.Real) { RealBar(m,0,1.31f,8.20f+2*wide,.96f,smithy?0x5a4a44:workshop?0x9a6a3c:0x7a4a30,1.187f);
 } else { m.Box(0,.525f,1.31f,8.13f+2*wide,1.05f,.905f,Cedar);
            for(int i=-9;i<=9;i++) m.Box(i*.61f,.54f,.837f,.534f,.85f,.084f,Walnut);
            m.Box(0,1.106f,1.31f,8.34f+2*wide,.16f,1.16f,Honey); }             if(smithy)
            {
                // One finished edge of each kind laid out on the counter.
                m.Box(2.2f,1.20f,1.3f,1.9f,.03f,.75f,Red);
                for(int k=0;k<3;k++)
                {
                    float x=1.6f+k*.6f;
                    m.Rod(P(x,1.25f,1.02f),P(x+.1f,1.25f,1.62f),.026f,.024f,Honey,7);
                    if(k==0) m.Box(x+.02f,1.25f,1.58f,.24f,.05f,.15f,0xdfeef2); else if(k==1) m.Rod(P(x-.17f,1.25f,1.56f),P(x+.33f,1.25f,1.56f),.03f,.012f,0xdfeef2,6);
                    else m.Box(x-.06f,1.25f,1.62f,.36f,.03f,.06f,0xdfeef2,0,-14);
                }
                for(int i=0;i<5;i++) m.Rod(P(-2.9f+i*.16f,1.22f,1.05f),P(-2.9f+i*.16f,1.22f,1.65f),.045f,.045f,i%2==0?Slate:0x6d7882,6);
                m.Box(-1.2f,1.25f,1.35f,.55f,.13f,.4f,Walnut); m.Box(-1.2f,1.33f,1.35f,.5f,.03f,.36f,Cream);
            }
            else if(workshop)
            {
                for(int j=0;j<4;j++) m.Box(-2.3f,1.241f+j*.126f,1.33f,2.21f,.118f,.659f,Honey,0,j*3);
                m.Box(1.836f,1.26f,1.21f,.148f,.13f,.96f,Walnut,0,37);
                m.Box(2.11f,1.333f,1.58f,.65f,.279f,.237f,Slate,0,37);
                for(int i=-2;i<=2;i++) m.Box(i*.431f,1.634f,3.266f,.292f,3.28f,.2f,Honey,0,0,i*3);
            }
            else
            {
                m.Box(1.9f,1.46f,1.47f,.915f,.57f,.722f,Green);
                m.Box(1.9f,1.79f,1.65f,.75f,.14f,.34f,Gold);
                for(int j=-3;j<=3;j++) m.Post(1.9f+j*.108f,1.245f,1.742f,.045f,.04f,Cream);
                for(int j=0;j<5;j++) m.Rock(-3+j*.31f,1.34f,1.317f,.18f,.177f,.165f,j%2==0?Red:Gold);
            }
            for(int i=first;i<m.points.Count;i++) m.points[i]+=P(0,0,deep);
            m.Shift(stood,0,deep);
            if(!smithy && !workshop)
            {
                // Dry goods on the shop floor.
                foreach(int s in new[]{-1,1}) for(int j=0;j<3;j++) { float x=s*(4.35f+wide),z=-3.1f+j*.95f-deep*.4f; if(j==2) continue; if(Kits.Real) { Fit(m,j==0?Kit.Cask:Kit.Barrel,x,0,z,j*60+s*20,.84f,.86f,.84f); } else { m.Post(x,z,0,.86f,.40f,0x7d5638,12); } m.Post(x,z,.84f,.04f,.35f,new[]{0xd9b25a,0xb98a4a,0xc97a3a,0xe0d2a0}[j+(s+1)],12); if(!Kits.Real) foreach(float y in new[]{.16f,.62f}) m.Post(x,z,y,.05f,.415f,Slate,12); }
            }
            Outfit(m,kind); return m;
        }
    }
}
