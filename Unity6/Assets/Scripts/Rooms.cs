using System;
using static DryCreek.Model;

namespace DryCreek
{
    // Ranch covers everything outdoors. Town is only still found in older saves.
    public enum Place { Ranch, Cabin, Town, Store, Workshop, Barn, Cellar }

    // Interior coordinates are shared by the model, movement and interaction tests.
    public static class Rooms
    {
        const int Walnut=0x613629, Cedar=0x9c542e, Honey=0xc68141, Black=0x30202a,
            Gold=0xf5b548, Cream=0xffe3ad, Red=0xb33536, Green=0x296762, Slate=0x55505a;

        public static bool Inside(Place area) => area==Place.Cellar || area==Place.Barn || area==Place.Cabin || area==Place.Store || area==Place.Workshop;

        public static bool Blocked(Place room,float x,float z)
        {
            bool Near(float a,float b,float w,float d) => Math.Abs(x-a)<w && Math.Abs(z-b)<d;
            if(room==Place.Barn) return Math.Abs(x)>1.34f || z>4.15f || z< -4.62f;
            if(Math.Abs(x)>4.64f || Math.Abs(z)>3.36f) return true;
            if(room!=Place.Cabin) return z>.54f || (Math.Abs(x)>3.54f && z> -1.8f);
            return Near(-3.72f,1.43f,1.23f,1.85f) || Near(-1.91f,2.91f,.88f,.77f)
                || Near(.11f,3.16f,1.01f,.69f) || Near(2.96f,3.18f,1.67f,1.08f)
                || Near(2.95f,-.34f,1.97f,.94f) || Near(-3.42f,-2.77f,1.48f,.82f)
                || Near(3.79f,-2.81f,1.01f,.78f);
        }

        static void Shell(Model m,int rug)
        {
            m.Box(0,-.27f,0,10.72f,.44f,7.98f,Black);
            m.Box(0,-.052f,0,10.24f,.058f,7.61f,Walnut);
            for(int i=0;i<19;i++)
            {
                float z=-3.6f+i*.4f;
                float seam=m.Rand(-3.2f,3.2f);
                for(int s=-1;s<=1;s+=2)
                {
                    float end=s*5.12f;
                    int c=new[]{0xc47c46,0xb86c39,0xcd8950,0xb96e3e}[m.rng.Next(4)];
                    m.Box((end+seam)/2,-.04f,z,Math.Abs(end-seam)-.014f,.08f,.389f,c);
                    m.Post(seam+s*.094f,z,.001f,.005f,.019f,Walnut,6);
                }
            }
            for(int j=0;j<11;j++)
            {
                float y=.155f+.306f*j;
                int wood=j%2==0?0x915032:0xa45e36;
                m.Box(0,y,3.87f,10.64f,.298f,.34f,wood);
                for(int s=-1;s<=1;s+=2)
                {
                    // Cut away the near side of the room to keep furniture and exits visible.
                    m.Box(s*5.16f,y,j<3?0:1.74f,.33f,.298f,j<3?7.85f:4.44f,wood);
                    if(j<2) m.Box(s*3.11f,y,-3.87f,4.14f,.291f,.24f,wood);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(s*5.16f,3.45f,1.74f,.43f,.18f,4.54f,Walnut);
                m.Box(s*5.16f,1,-2.19f,.42f,.16f,3.45f,Walnut);
                m.Box(s*3.11f,.648f,-3.88f,4.18f,.096f,.32f,Walnut);
                m.Box(s*1.04f,.43f,-3.88f,.25f,.87f,.32f,Honey);
                m.Box(s*4.93f,1.7f,3.6f,.24f,3.49f,.31f,Walnut);
            }
            m.Box(0,3.48f,3.87f,10.75f,.19f,.52f,Walnut);
            for(int j=0;j<3;j++) m.Box(0,-.068f*j,-3.86f-.28f*j,1.87f,.11f,.26f,Honey);
            // Handwoven runner with stepped diamonds and a fringe.
            m.Box(0,.013f,-1.45f,3.16f,.023f,1.6f,rug);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(0,.03f,-1.45f+s*.68f,3.13f,.01f,.085f,Cream);
                m.Box(0,.031f,-1.45f+s*.54f,3.13f,.009f,.046f,Gold);
                for(int i=0;i<17;i++) m.Box(s*1.63f,.021f,-2.19f+i*.092f,.13f,.02f,.038f,Cream);
            }
            for(int i=-2;i<=2;i++)
            {
                m.Box(i*.59f,.032f,-1.45f,.37f,.012f,.37f,Cream,0,45);
                m.Box(i*.59f,.042f,-1.45f,.202f,.012f,.202f,Green,0,45);
            }
        }

        static void Window(Model m,float x)
        {
            m.Box(x,2.06f,3.65f,1.95f,1.63f,.12f,Walnut);
            m.Box(x,2.06f,3.566f,1.72f,1.42f,.056f,0x92d6dc);
            m.Box(x,2.05f,3.51f,.075f,1.47f,.09f,Honey);
            m.Box(x,2.06f,3.5f,1.75f,.066f,.09f,Honey);
            m.Box(x,1.26f,3.43f,2.15f,.12f,.4f,Honey);
            m.Box(x,2.96f,3.42f,2.32f,.083f,.089f,Walnut);
            for(int s=-1;s<=1;s+=2)
            for(int i=0;i<3;i++)
            {
                m.Box(x+s*(.91f-i*.109f),2.42f,3.38f,.147f,1.1f,.124f,i==1?0x38817a:Green,0,0,-s*9);
                m.Box(x+s*(.91f-i*.096f),1.66f,3.36f,.16f,.52f,.117f,Green,0,0,s*16);
            }
        }

        static void Chest(Model m,float x,float z)
        {
            m.Box(x,.35f,z,1.18f,.59f,.75f,Cedar);
            m.Box(x,.73f,z,1.22f,.19f,.78f,Honey);
            for(int s=-1;s<=1;s+=2) m.Box(x+s*.405f,.46f,z,.092f,.783f,.805f,Slate);
            m.Box(x,.51f,z-.412f,.2f,.235f,.061f,Gold);
            m.Box(x,.519f,z-.45f,.042f,.08f,.019f,Black);
        }

        static void Shelf(Model m,float x,float z)
        {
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

        public static Model Cabin()
        {
            var m=new Model();
            Shell(m,Red);
            Window(m,-2.42f);
            // Turned posts, slatted headboard and a stitched quilt.
            const float x=-3.72f, z=1.43f;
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
            Chest(m,-1.91f,2.91f);
            Shelf(m,.11f,3.16f);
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
            m.Box(2.96f,2.44f,2.733f,1.078f,.91f,.146f,Walnut);
            m.Box(2.96f,2.44f,2.645f,.916f,.75f,.054f,0xf49146);
            m.Rod(P(3.16f,2.59f,2.61f),P(3.16f,2.59f,2.57f),.107f,.107f,Cream,12);
            m.Tri(P(2.51f,2.079f,2.6f),P(2.87f,2.62f,2.6f),P(3.41f,2.079f,2.6f),0x6f3940);
            // Table with mismatched chairs, candle, place setting and pitcher.
            for(int s=-1;s<=1;s+=2)
            {
                float xx=2.95f+s*1.205f;
                m.Post(xx,-.34f,0,.58f,.111f,Walnut);
                m.Box(xx,.565f,-.34f,.57f,.133f,.586f,Honey);
                if(s<0) m.Box(xx-.25f,.951f,-.34f,.095f,.86f,.563f,Cedar);
                for(int f=-1;f<=1;f+=2) m.Box(2.95f+s*.6f,.49f,-.34f+f*.445f,.121f,.98f,.121f,Walnut);
            }
            m.Box(2.95f,1,-.34f,1.76f,.147f,1.35f,Honey);
            m.Box(2.95f,1.079f,-.34f,.47f,.02f,1.34f,Green);
            m.Post(2.48f,-.46f,1.079f,.047f,.244f,Cream,12);
            m.Post(3.43f,-.58f,1.079f,.219f,.111f,Green);
            m.Post(2.95f,-.1f,1.094f,.076f,.183f,Gold);
            m.Post(2.95f,-.1f,1.17f,.34f,.072f,Cream);
            m.Box(-3.42f,.63f,-2.77f,2.14f,1.17f,.88f,Walnut);
            m.Box(-3.42f,1.247f,-2.77f,2.27f,.133f,.98f,Honey);
            for(int i=0;i<3;i++)
            {
                m.Box(-3.42f,.279f+i*.352f,-3.235f,1.984f,.31f,.082f,Cedar);
                for(int s=-1;s<=1;s+=2) m.Box(-3.42f+s*.49f,.279f+i*.352f,-3.31f,.123f,.078f,.071f,Gold);
            }
            m.Post(-3.86f,-2.77f,1.31f,.32f,.165f,Green);
            for(int i=-2;i<=2;i++)
            {
                m.Rod(P(-3.86f,1.5f,-2.77f),P(-3.86f+i*.1f,1.95f,-2.77f),.019f,.01f,Green);
                m.Rock(-3.86f+i*.1f,1.975f,-2.77f,.094f,.082f,.079f,i%2==0?Gold:Red);
            }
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
                for(int i=-1;i<=1;i++)
                {
                    m.Post(s*4.163f,i*1.377f,0,1.37f,.618f,Cedar,12);
                    for(int j=0;j<3;j++) m.Post(s*4.163f,i*1.377f,.103f+j*.543f,.081f,.634f,Slate,12);
                }
            }
            m.Box(0,.55f,1.421f,6.757f,1.1f,.894f,Walnut);
            m.Box(0,1.151f,1.421f,6.895f,.112f,1.03f,Honey);
            for(int i=-2;i<=2;i++)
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

        public static Model Shop(bool workshop)
        {
            var m=new Model();
            Shell(m,workshop?0x864a2c:Green);
            Window(m,0);
            for(int i=-1;i<=1;i+=2)
            {
                Shelf(m,i*3.51f,3.14f);
                for(int j=0;j<3;j++) Chest(m,i*4.29f,1.13f-j*1.12f);
            }
            m.Box(0,.525f,1.31f,8.13f,1.05f,.905f,Cedar);
            for(int i=-6;i<=6;i++) m.Box(i*.603f,.54f,.837f,.534f,.85f,.084f,Walnut);
            m.Box(0,1.106f,1.31f,8.34f,.16f,1.16f,Honey);
            if(workshop)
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
            return m;
        }
    }
}
