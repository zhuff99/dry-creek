using System;
using static DryCreek.Model;

namespace DryCreek
{
    public static class BarnModels
    {
        const int Paint=0xb43e2c, Red=0x982c25, Cream=0xffe2ae, Wood=0x985c34, Dark=0x50302a,
            Steel=0x353746, Hay=0xe2a73d, Light=0xfedc73, Black=0x2e2630, White=0xffedcf;

        public static Model Outside(int damage)
        {
            var m=new Model();
            m.offset=P(2,0,1.5f);
            m.Box(0,.14f,0,4.92f,.29f,3.95f,0x715447);
            m.Box(0,1.41f,0,4.8f,2.58f,3.8f,Red);
            for(int i=-10;i<=10;i++)
            {
                float x=.226f*i;
                float top=4.54f-Math.Max(0,Math.Abs(x)-1.52f)*1.42f-Math.Abs(x)*.32f;
                m.Box(x,top/2,0,.219f,top,3.87f,i%3==0?Red:Paint);
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int t=-1;t<=1;t+=2)
                    m.Box(2.379f*s,1.47f,t*1.93f,.14f,2.87f,.13f,Cream);
                for(int n=-7;n<=7;n++)
                    m.Box(s*2.418f,1.49f,n*.236f,.056f,2.42f,.212f,n%3==0?Red:Paint);
                for(int n=-1;n<=1;n++)
                {
                    float z=n*1.17f;
                    m.Box(2.46f*s,1.69f,z,.071f,1.05f,.87f,Cream);
                    m.Box(2.5f*s,1.69f,z,.039f,.908f,.715f,0xffc057);
                    m.Box(2.53f*s,1.69f,z,.04f,.939f,.063f,Dark);
                    m.Box(2.53f*s,1.69f,z,.04f,.058f,.731f,Dark);
                }
                m.Box(2.44f*s,2.72f,0,.16f,.16f,4.09f,Cream);
                // Double-pitch metal roof and painted bargeboards.
                for(int j=0;j<2;j++)
                {
                    float x=j==0?.801f:2.08f,y=j==0?4.361f:3.34f;
                    float tilt=-s*(j==0?18:58),length=j==0?1.735f:1.848f;
                    m.Box(x*s,y,0,length,.151f,4.39f,Steel,0,0,tilt);
                    for(int k=-7;k<=7;k++) m.Box(x*s,y+.079f,k*.286f,length,.062f,.043f,0x596070,0,0,tilt);
                    for(int k=-1;k<=1;k+=2) m.Box(x*s,y,k*2.207f,length,.161f,.092f,Cream,0,0,tilt);
                }
                m.Box(.59f*s,1.28f,-1.985f,1.134f,2.47f,.112f,Red);
                for(int i=-2;i<=2;i++) m.Box(.59f*s+i*.224f,1.27f,-2.056f,.205f,2.28f,.062f,Paint);
                for(int t=-1;t<=1;t+=2)
                    m.Box(.59f*s,1.268f,-2.112f,.084f,2.415f,.076f,Cream,0,0,t*24);
                m.Box(1.215f*s,1.29f,-2.098f,.137f,2.58f,.113f,Cream);
                m.Box(1.76f*s,2.23f,-2.005f,.22f,.39f,.143f,Dark);
                m.Box(1.76f*s,2.23f,-2.107f,.176f,.253f,.087f,Light);
            }
            m.Box(0,1.27f,-2.125f,.092f,2.56f,.08f,Cream);
            m.Box(0,2.58f,-2.09f,4.96f,.169f,.116f,Cream);
            m.Box(0,3.39f,-1.992f,1.43f,1.25f,.116f,Cream);
            m.Box(0,3.39f,-2.06f,1.258f,1.096f,.087f,Dark);
            for(int i=-1;i<=1;i++) m.Box(i*.382f,3.05f,-2.11f,.351f,.376f,.34f,Hay);
            m.Box(0,4.64f,0,.211f,.16f,4.56f,Steel);
            m.Box(0,4.91f,0,.74f,.59f,.78f,Cream);
            for(int i=0;i<3;i++) m.Box(0,4.76f+i*.152f,-.401f,.55f,.079f,.046f,Dark);
            m.Post(0,0,5.19f,.47f,.779f,Steel,4,0);
            m.Post(0,0,5.54f,.65f,.029f,Dark);
            m.Box(0,6,0,.88f,.056f,.06f,Hay);
            m.Box(.36f,6,0,.191f,.191f,.086f,Hay,0,0,45);
            for(int i=0;i<damage;i++) m.Box(i*.24f-1.9f,.94f,-2,.083f,.58f,.073f,Dark,0,0,-26);
            return m;
        }

        public static Model Interior()
        {
            var m=new Model();
            m.Box(0,-.26f,0,13.78f,.42f,10.44f,Dark);
            for(int i=-12;i<=12;i++)
                m.Box(0,-.04f,i*.4f,13.45f,.078f,.39f,i%3==0?0xab6c42:0xb47744);
            for(int i=-22;i<=22;i++)
                m.Box(i*.303f,1.74f,5.06f,.297f,3.5f,.273f,i%2==0?0x8a4a32:0x9a5235);
            for(int i=-2;i<=2;i++) m.Box(i*3.21f,1.85f,4.811f,.264f,3.73f,.339f,Dark);
            m.Box(0,3.4f,4.77f,13.77f,.26f,.33f,Dark);
            m.Box(0,2.136f,4.72f,2.085f,1.39f,.143f,Red);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(0,2.14f,4.59f,2.29f,.119f,.097f,Cream,0,0,32*s);
                m.Box(s*6.73f,.55f,0,.23f,1.17f,10.2f,Wood);
                m.Box(s*6.73f,1.14f,0,.29f,.135f,10.32f,Dark);
                m.Box(s*3.92f,.34f,-4.96f,5.84f,.7f,.21f,Wood);
                m.Box(s*3.92f,.71f,-4.96f,5.87f,.101f,.267f,Dark);
                m.Box(s*4.8f,2.01f,4.706f,2.18f,1.91f,.12f,Cream);
                m.Box(s*4.8f,2.01f,4.606f,1.931f,1.66f,.115f,0x92d6dc);
                m.Box(s*4.8f,2.01f,4.51f,.106f,1.73f,.091f,Wood);
                m.Box(s*4.8f,2.03f,4.51f,2,.086f,.091f,Wood);
                m.Box(s*1.29f,2.34f,4.31f,.312f,.558f,.324f,Steel);
                m.Box(s*1.29f,2.34f,4.124f,.249f,.371f,.286f,Light);
                m.Box(s*4.32f,.006f,0,4.72f,.013f,9.6f,0xcc9043);
                for(int k=0;k<480;k++)
                    m.Box(m.Rand(2.13f,6.49f)*s,m.Rand(.017f,.029f),m.Rand(-4.68f,4.61f),.229f,.008f,.032f,
                        k%2==0?0xeca94c:0xffcf71,0,m.Rand(-67,67));
                for(int i=-1;i<=1;i++)
                {
                    float z=i*3.16f;
                    m.Box(s*2.1f,.325f,z,.14f,.15f,3.17f,Wood);
                    m.Box(s*2.1f,.75f,z,.145f,.132f,3.17f,Wood);
                    if(i>-1) for(int k=0;k<2;k++) m.Box(4.385f*s,.29f+k*.339f,z-1.58f,4.5f,.128f,.116f,Wood);
                    m.Box(s*2.09f,.236f,z,.74f,.44f,1.61f,Dark);
                    m.Box(s*2.09f,.469f,z,.78f,.092f,1.65f,Wood);
                    for(int k=-1;k<=1;k+=2) m.Box(s*2.09f,.53f,z+k*.375f,.558f,.044f,.631f,Dark);
                    if(s==1)
                    {
                        m.Box(5.91f,.551f,z,1.03f,1.08f,1.32f,Wood);
                        m.Box(5.365f,.55f,z,.12f,.81f,1.13f,Dark);
                        m.Box(5.218f,.222f,z,.36f,.31f,1.067f,Hay);
                        m.Box(5.878f,1.15f,z,1.22f,.161f,1.48f,Red);
                    }
                    else
                    {
                        for(int k=-1;k<=1;k++) m.Box(-5.95f,.34f+k*.012f,z+k*.72f,.94f,.603f,.7f,Hay);
                        m.Box(-5.9f,.95f,z,.94f,.599f,.993f,0xf0bb50);
                        for(int k=-1;k<=1;k+=2) m.Box(-5.9f,.961f,z+k*.285f,.958f,.609f,.058f,Wood);
                    }
                }
                for(int i=0;i<4;i++)
                {
                    float z=i*3.16f-4.74f;
                    m.Box(s*2.1f,.546f,z,.25f,1.081f,.258f,Dark);
                    m.Box(s*2.1f,1.1f,z,.272f,.117f,.272f,Hay);
                }
            }
            for(int i=0;i<3;i++) m.Box(0,-.044f-i*.07f,-5.13f-i*.26f,2,.11f,.276f,Wood);
            return m;
        }
        public static Model Body(int pen)
        {
            var m=new Model{round=true};
            int coat=Coat(pen);
            if(pen<3)
            {
                m.Rock(0,1,0,.604f,.594f,1.022f,White,12);
                m.Rock(0,1.04f,.48f,.596f,.591f,.556f,coat,10);
                m.Rock(0,1.101f,-.55f,.549f,.556f,.478f,coat,11);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Rock(s*.446f,1.176f,-.164f,.172f,.27f,.261f,coat,7);
                    m.Rock(s*.422f,1.029f,.45f,.181f,.261f,.169f,White,7);
                }
                m.Rod(P(0,1.286f,.948f),P(.158f,.562f,1.13f),.055f,.044f,White);
                m.Rock(.158f,.51f,1.13f,.089f,.158f,.074f,coat);
                m.Post(0,-.703f,1.08f,.145f,.479f,Red,10);
                m.Rock(0,.932f,-1.131f,.143f,.137f,.089f,Light);
            }
            else
            {
                m.Rock(0,.479f,0,.401f,.372f,.493f,coat,9);
                for(int s=-1;s<=1;s+=2)
                    m.Rock(s*.314f,.475f,.065f,.157f,.268f,.31f,pen==3?0xe0bc85:0x985336,7);
                for(int i=-1;i<=1;i++) m.Rod(P(0,.39f,.19f),P(i*.15f,.92f,.62f),.157f,.048f,pen==3?Cream:Dark,6);
            }
            return m;
        }

        static int Coat(int pen) => new[]{0x4a2c25,0x302b36,0xac512b,White,0xd78939,0x80452d}[pen];

        public static Model Head(int pen)
        {
            var m=new Model{round=true};
            int coat=Coat(pen);
            if(pen<3)
            {
                m.Rock(0,0,0,.512f,.528f,.475f,coat,11);
                m.Rock(0,.098f,-.431f,.153f,.348f,.08f,White,8);
                m.Rock(0,-.213f,-.426f,.446f,.254f,.241f,0xea9a85,10);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Rock(s*.199f,-.182f,-.63f,.059f,.058f,.042f,Dark);
                    m.Rock(s*.273f,.083f,-.365f,.076f,.085f,.057f,Black);
                    m.Rock(s*.258f,.107f,-.417f,.019f,.017f,.011f,White);
                    m.Rock(.524f*s,.2f,0,.24f,.131f,.169f,coat);
                    m.Rock(.54f*s,.213f,-.094f,.145f,.072f,.085f,0xeea490);
                    m.Rod(P(.266f*s,.341f,0),P(.36f*s,.657f,-.123f),.104f,.021f,Cream);
                }
            }
            else
            {
                m.Rock(0,0,0,.266f,.277f,.253f,coat);
                for(int s=-1;s<=1;s+=2) m.Rock(s*.133f,.036f,-.199f,.042f,.05f,.029f,Black);
                for(int i=-1;i<=1;i++) m.Rock(0,.262f-i*i*.037f,i*.112f,.068f,.119f,.083f,0xd43429);
                m.Rock(0,-.139f,-.199f,.063f,.134f,.056f,Red);
                m.Rod(P(0,-.033f,-.212f),P(0,-.041f,-.435f),.111f,0,Hay,5);
            }
            return m;
        }

        public static Model Leg(bool cow)
        {
            var m=new Model{round=true};
            if(cow)
            {
                m.Post(0,0,-.62f,.667f,.125f,Cream,7,1.39f);
                m.Box(0,-.634f,-.044f,.255f,.177f,.292f,Black);
            }
            else
            {
                m.Post(0,0,-.295f,.313f,.039f,Hay,5);
                m.Box(0,-.288f,-.048f,.081f,.071f,.218f,Hay);
            }
            return m;
        }
    }
}
