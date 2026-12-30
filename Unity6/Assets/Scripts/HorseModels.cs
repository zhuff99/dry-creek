using System;
using static DryCreek.Model;

namespace DryCreek
{
    // Built in parts so the neck, tail and each half of every leg can move. The nose points along -Z.
    public static class HorseModels
    {
        const int Tack=0x5a2e1f, Hide=0x7d4427, Brass=0xe0a544, Hoof=0x3a2e2c, Ink=0x241a1c,
            Wool=0xb23a2c, Cream=0xf3dfb6, Teal=0x2c7078;
        // Coat, mane and tail, lower leg, muzzle.
        static readonly int[][] Coats={
            new[]{0xa8562c,0x6b2f1b,0xf0e2cc,0x7a4030},
            new[]{0xd3a35c,0x2c2122,0x35282a,0x5a4538},
            new[]{0xb1b3b6,0x575a66,0x7c7f89,0x6a666a},
            new[]{0xf2e6d2,0x40251f,0xf2e6d2,0xc79a86}};
        const int Patch=0x77412a;
        public const float SaddleTop=1.52f;
        public static readonly float[] LegX={-.19f,.19f,-.19f,.19f}, LegZ={-.55f,-.55f,.60f,.60f};
        public const float Hip=.90f, Knee=-.44f;

        static readonly (float y,float z,float w,float h)[] Barrel={
            (1.13f,-.90f,.08f,.12f),(1.12f,-.82f,.21f,.28f),(1.13f,-.58f,.30f,.37f),(1.10f,-.22f,.335f,.375f),
            (1.09f,.15f,.345f,.375f),(1.13f,.48f,.335f,.36f),(1.16f,.76f,.28f,.31f),(1.15f,.93f,.13f,.18f),(1.14f,.98f,.04f,.06f)};

        public static Model Body(int coat,bool saddle)
        {
            var c=Coats[coat];
            var m=new Model{round=true};
            m.Loft(0,Barrel,c[0],20);
            for(int s=-1;s<=1;s+=2)
            {
                m.Ball(s*.17f,1.03f,-.53f,.165f,.31f,.23f,c[0]);
                m.Ball(s*.165f,1.05f,.60f,.19f,.33f,.30f,c[0]);
            }
            if(coat==3)
            {
                m.Ball(.13f,1.17f,.50f,.235f,.27f,.34f,Patch);
                m.Ball(-.15f,1.10f,.10f,.215f,.24f,.27f,Patch);
                m.Ball(-.12f,1.22f,-.58f,.20f,.27f,.24f,Patch);
                m.Ball(.14f,1.05f,-.38f,.215f,.20f,.21f,Patch);
            }
            if(!saddle) return m;
            (float,float,float,float)[] Over(float front,float back,float grow,float lift)
            {
                var ribs=new (float,float,float,float)[5];
                for(int i=0;i<5;i++)
                {
                    float z=front+(back-front)*i/4;
                    ribs[i]=(1.10f+lift,z,.345f+grow,.375f+grow);
                }
                return ribs;
            }
            // Striped wool blanket, then the skirts, seat, horn and cantle.
            m.Loft(0,Over(-.36f,.44f,.022f,0),Wool,18,-8,188);
            m.Loft(0,Over(-.31f,-.24f,.030f,0),Cream,18,-8,188);
            m.Loft(0,Over(.32f,.39f,.030f,0),Cream,18,-8,188);
            m.Loft(0,Over(-.20f,-.17f,.030f,0),Teal,18,-8,188);
            m.Loft(0,Over(.25f,.28f,.030f,0),Teal,18,-8,188);
            m.Loft(0,Over(-.25f,.29f,.045f,.006f),Tack,18,22,158);
            m.Loft(0,Over(-.05f,.03f,.018f,-.012f),Tack,20);
            m.Loft(0,new[]{(1.515f,-.24f,.10f,.05f),(1.505f,-.12f,.16f,.055f),(1.495f,.03f,.19f,.05f),(1.515f,.16f,.19f,.055f),(1.56f,.25f,.15f,.05f)},Hide,16);
            m.Ball(0,1.575f,.245f,.185f,.085f,.055f,Tack);
            m.Ball(0,1.545f,-.225f,.115f,.085f,.075f,Tack);
            m.Rod(P(0,1.58f,-.235f),P(0,1.69f,-.27f),.032f,.026f,Hide,8);
            m.Ball(0,1.70f,-.272f,.052f,.026f,.052f,Brass);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(s*.392f,1.235f,-.08f,.045f,.26f,.15f,Hide,0,0,s*5);
                m.Box(s*.44f,1.02f,-.13f,.19f,.033f,.155f,Hide);
                for(int f=-1;f<=1;f+=2) m.Box(s*.51f,1.115f,-.13f+f*.068f,.026f,.19f,.023f,Tack);
                m.Box(s*.457f,1.202f,-.13f,.13f,.022f,.153f,Hide);
                m.Ball(s*.39f,1.30f,-.18f,.03f,.045f,.045f,Brass);
                m.Rod(P(s*.17f,1.565f,.40f),P(s*.21f,1.565f,.40f),.118f,.118f,Tack,10);
            }
            m.Rod(P(-.33f,1.56f,.40f),P(.33f,1.56f,.40f),.105f,.105f,Cream,12);
            // Breast strap.
            m.Loft(0,new[]{(1.10f,-.885f,.17f,.045f),(1.10f,-.80f,.268f,.045f),(1.12f,-.60f,.318f,.045f),(1.15f,-.30f,.348f,.045f)},Tack,20);
            return m;
        }

        // Pivots at the withers.
        public static Model Neck(int coat,bool saddle)
        {
            var c=Coats[coat];
            var m=new Model{round=true};
            var ribs=new[]{(-.16f,.16f,.16f,.24f),(0f,.02f,.175f,.255f),(.22f,-.14f,.135f,.205f),(.44f,-.27f,.112f,.165f),(.60f,-.35f,.10f,.14f)};
            m.Loft(0,ribs,c[0],16);
            if(coat==3) m.Ball(.03f,.12f,-.06f,.165f,.24f,.17f,Patch);
            for(int i=0;i<13;i++)
            {
                float t=i/12f;
                m.Ball(.028f+.022f*(i%2),.24f+.52f*t,.15f-.36f*t,.052f,.115f-.02f*t,.082f,i%3==0?Mix(c[1],0xffffff,.09f):c[1]);
                if(i>1 && i<11) m.Ball(.105f-.03f*t,.11f+.50f*t,.09f-.35f*t,.034f,.125f,.058f,c[1]);
            }
            if(saddle)
                // The reins hang in a loop back to the saddle horn.
                for(int s=-1;s<=1;s+=2)
                {
                    m.Rod(P(s*.12f,.40f,-.62f),P(s*.19f,.20f,-.12f),.012f,.012f,Tack,5);
                    m.Rod(P(s*.19f,.20f,-.12f),P(s*.05f,.36f,.42f),.012f,.012f,Tack,5);
                }
            return m;
        }

        public static Model Rein()
        {
            var m=new Model();
            m.Rod(P(0,0,0),P(0,0,1),.011f,.011f,Tack,6);
            return m;
        }

        // Pivots at the poll, just behind the ears.
        public static Model Head(int coat,bool saddle)
        {
            var c=Coats[coat];
            var m=new Model{round=true};
            m.Loft(0,new[]{(.02f,.12f,.075f,.10f),(.02f,.03f,.125f,.155f),(-.04f,-.12f,.138f,.165f),(-.14f,-.28f,.112f,.130f)},c[0],16);
            m.Loft(0,new[]{(-.12f,-.25f,.117f,.137f),(-.22f,-.42f,.088f,.102f),(-.28f,-.52f,.086f,.092f)},c[0],16);
            m.Ball(0,-.295f,-.545f,.092f,.092f,.085f,c[3]);
            m.Ball(0,-.345f,-.51f,.066f,.052f,.07f,Mix(c[3],Ink,.25f));
            if(coat==0 || coat==1)
            {
                m.Loft(0,new[]{(.112f,-.10f,.022f,.014f),(.035f,-.245f,.034f,.014f),(-.105f,-.415f,.026f,.014f),(-.17f,-.50f,.03f,.014f)},Cream,8);
            }
            if(coat==3) m.Ball(.04f,.035f,-.05f,.115f,.13f,.14f,Patch);
            for(int s=-1;s<=1;s+=2)
            {
                m.Loft(s*.072f,new[]{(.12f,.03f,.036f,.026f),(.20f,.025f,.040f,.024f),(.29f,.005f,.012f,.008f)},c[0],8);
                m.Ball(s*.128f,.025f,-.155f,.026f,.042f,.038f,Ink);
                m.Ball(s*.146f,.043f,-.167f,.009f,.011f,.010f,0xffffff);
                m.Ball(s*.058f,-.275f,-.615f,.018f,.022f,.014f,Ink);
            }
            for(int i=0;i<4;i++) m.Ball(-.03f+.022f*i,.145f-.02f*i,-.045f-.03f*i,.032f,.055f,.062f,c[1]);
            if(saddle)
            {
                m.Loft(0,new[]{(-.150f,-.305f,.119f,.137f),(-.172f,-.345f,.112f,.128f)},Tack,16,0,360,2);
                m.Loft(0,new[]{(.012f,.012f,.136f,.165f),(.006f,-.022f,.140f,.170f)},Tack,16,0,360,2);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(s*.133f,-.075f,-.165f,.016f,.030f,.34f,Tack,-24);
                    m.Ball(s*.122f,-.17f,-.325f,.018f,.034f,.034f,Brass);
                }
            }
            return m;
        }

        public static Model Thigh(int coat,bool rear)
        {
            var c=Coats[coat];
            var m=new Model{round=true};
            m.Loft(0,rear?new[]{(.16f,-.02f,.10f,.17f),(-.02f,.01f,.118f,.175f),(-.22f,.05f,.088f,.115f),(-.38f,.09f,.062f,.078f),(-.47f,.09f,.055f,.066f)}:
                new[]{(.14f,0f,.09f,.14f),(-.02f,0f,.104f,.145f),(-.22f,.005f,.080f,.098f),(-.38f,.005f,.064f,.070f),(-.47f,.005f,.058f,.064f)},c[0],12);
            return m;
        }

        public static Model Shin(int coat,bool rear)
        {
            var c=Coats[coat];
            int sock=coat==0 && !rear?c[0]:c[2];
            var m=new Model{round=true};
            float z=rear?.09f:.005f;
            m.Loft(0,new[]{(.04f,z,.056f,.064f),(-.04f,z,.060f,.068f),(-.12f,z,.045f,.052f)},coat==3 || coat==0?c[0]:Mix(c[0],c[2],.5f),12);
            m.Loft(0,new[]{(-.10f,z,.046f,.053f),(-.24f,z-.005f,.042f,.047f),(-.32f,z-.015f,.053f,.058f),(-.385f,z-.03f,.060f,.066f)},sock,12);
            m.Loft(0,new[]{(-.375f,z-.03f,.062f,.070f),(-.455f,z-.045f,.078f,.092f)},Hoof,12);
            return m;
        }

        // Pivots at the dock.
        public static Model Tail(int coat)
        {
            int c=Coats[coat][1];
            var m=new Model{round=true};
            m.Loft(0,new[]{(.02f,-.04f,.045f,.045f),(.01f,.07f,.060f,.060f),(-.14f,.17f,.085f,.080f),(-.42f,.20f,.098f,.088f),(-.68f,.17f,.066f,.060f),(-.86f,.13f,.014f,.014f)},c,12);
            for(int s=-1;s<=1;s+=2)
                m.Loft(s*.045f,new[]{(-.10f,.17f,.030f,.040f),(-.40f,.23f,.050f,.060f),(-.74f,.20f,.012f,.014f)},Mix(c,0xffffff,.08f),8);
            return m;
        }

        // A rail on two posts, long enough for one horse.
        public static void Rail(Model m,float x,float z)
        {
            for(int s=-1;s<=1;s+=2) m.Post(x+s*.72f,z,0,1.04f,.075f,0x6d432d,9);
            m.Rod(P(x-.95f,.93f,z),P(x+.95f,.93f,z),.062f,.062f,0x8f5a38,9);
            for(int s=-1;s<=1;s+=2) m.Post(x+s*.72f,z,.86f,.14f,.088f,0x4a342c,9);
        }

        public const float LiveryX=28.7f,LiveryZ=-12.2f;
        // Corral, feed trough and hanging sign on the south side of Main Street.
        public static void Livery(Model m)
        {
            const int wood=0x874b2c,trim=0xffce84,dark=0x402936;
            m.offset=P(LiveryX,0,LiveryZ);
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<4;i++)
                {
                    float z=-2.4f+i*1.6f;
                    m.Box(s*3.8f,.58f,z,.17f,1.16f,.17f,wood);
                    if(i<3) for(int k=0;k<2;k++) m.Box(s*3.8f,.44f+k*.42f,z+.8f,.09f,.12f,1.6f,0xa2633b);
                }
                for(int i=0;i<3;i++)
                {
                    float x=s*(.65f+i*1.575f);
                    m.Box(x,.58f,2.4f,.17f,1.16f,.17f,wood);
                    if(i<2) for(int k=0;k<2;k++) m.Box(x+s*.79f,.44f+k*.42f,2.4f,1.58f,.12f,.09f,0xa2633b);
                }
                m.Box(s*1.05f,1.72f,2.4f,.16f,3.44f,.16f,wood);
            }
            for(int k=0;k<2;k++) m.Box(0,.44f+k*.42f,-2.4f,7.6f,.12f,.09f,0xa2633b);
            for(int i=-1;i<=1;i++) m.Box(i*1.9f,.58f,-2.4f,.17f,1.16f,.17f,wood);
            m.Box(0,3.42f,2.4f,2.6f,.17f,.2f,wood);
            m.Box(0,2.95f,2.4f,1.9f,.62f,.12f,dark);
            m.Box(0,2.95f,2.4f,2.02f,.70f,.08f,trim);
            for(int i=-4;i<=4;i++)
            {
                // Horseshoe on both faces of the board.
                float a=(i*32+90)*.0174533f;
                for(int f=-1;f<=1;f+=2)
                    m.Box(.21f*(float)Math.Cos(a),2.95f+.21f*(float)Math.Sin(a),2.4f+f*.085f,.09f,.075f,.05f,trim,0,0,i*32);
            }
            foreach(int s in new[]{-1,1}) m.Box(s*.95f,.09f,-1.75f,.16f,.2f,.62f,dark);
            m.Box(0,.30f,-1.75f,2.5f,.34f,.55f,wood);
            m.Box(0,.46f,-1.75f,2.3f,.06f,.40f,0xe0a83e);
            for(int j=0;j<2;j++) m.Box(-3.0f+j*.05f,.31f+j*.60f,-1.55f,1.05f,.60f,.80f,0xdfa744,0,j*9);
            m.offset=default;
        }
    }
}
