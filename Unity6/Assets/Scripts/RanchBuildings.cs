using System;
using static DryCreek.Model;

namespace DryCreek
{
    public static class RanchBuildings
    {
        const int Cream=0xffe4ad,Iron=0x4b4c50,Oak=0xb56a36,Dark=0x593524,Sun=0xffbc3d,Pane=0xffc35a,Teal=0x317979;
        public static readonly int[] Colors={0xe5ad59,0xb63e30,0x37867c,0x526fa2,0xe1b361};

        public static Model Finish(Model m,Plot p)
        {
            if(p.paint>0)
                for(int i=0;i<m.colors.Count;i++)
                {
                    int c=m.colors[i];
                    if(p.piece==Piece.Barn && (c==0xb43e2c || c==0x982c25) ||
                       p.piece==Piece.Shed && (c==0x387573 || c==0x468981) ||
                       p.piece<=Piece.Lantern && c==0xa75932) m.colors[i]=Colors[p.paint];
                }
            if(p.turn!=0 && p.piece!=Piece.Fence && p.piece!=Piece.Gate)
            {
                var plan=Plans.Info(p.piece);
                for(int i=0;i<m.points.Count;i++)
                {
                    var v=m.points[i]; var n=m.normals[i];
                    m.points[i]=p.turn switch {
                        1=>P(v.Z,v.Y,plan.w-1-v.X),2=>P(plan.w-1-v.X,v.Y,plan.d-1-v.Z),
                        _=>P(plan.d-1-v.Z,v.Y,v.X)};
                    m.normals[i]=p.turn switch {1=>P(n.Z,n.Y,-n.X),2=>P(-n.X,n.Y,-n.Z),_=>P(-n.Z,n.Y,n.X)};
                }
            }
            return m;
        }
        public static Model Make(Plot p)
        {
            var k=p.piece; var m=new Model{built=k!=Piece.Dirt && k!=Piece.Gravel};
            int color=p.paint>0?Colors[p.paint]:k switch {
                Piece.Dairy=>0x86a097,Piece.Smokehouse=>0x7d5c44,Piece.Mill=>0xb79a68,
                Piece.Workshop=>0x5d7078,Piece.Cannery=>0x8e3f33,Piece.Silo=>0x94714f,_=>Oak};
            if(Plans.Path(k))
            {
                m.Box(0,.025f,0,1,.048f,1,k==Piece.Dirt?0xeac07d:k==Piece.Gravel?0x827169:Dark);
                if(k==Piece.Dirt)
                    for(int j=0;j<11;j++) m.Rock(m.Rand(-.43f,.43f),.049f,m.Rand(-.46f,.46f),.063f,.009f,.037f,j%2==0?0xce9149:0xf2d68d,5);
                if(k==Piece.Gravel)
                    for(int j=-1;j<=1;j++)
                    for(int i=-1;i<=1;i++)
                        m.Rock(i*.33f,.053f,j*.331f,.18f,.04f,.176f,(i+j)%2==0?0xb9b2a1:0x999697,6);
                if(k==Piece.Boards)
                    for(int i=-2;i<=2;i++)
                    {
                        m.Box(0,.067f,i*.2f,.98f,.052f,.186f,i%2==0?0xd49053:0xb9733a);
                        for(int s=-1;s<=1;s+=2) m.Post(.39f*s,i*.2f,.092f,.005f,.016f,Iron,4);
                    }
            }
            else if(k==Piece.Silo)
            {
                m.offset=P(.5f,0,.5f);
                m.Post(0,0,0,3.51f,.93f,color,16);
                for(int j=0;j<5;j++) m.Post(0,0,.11f+.83f*j,.092f,.963f,Iron,16);
                m.Post(0,0,3.48f,.72f,1.055f,Iron,16,.1f);
                m.Post(0,0,4.09f,.21f,.16f,Cream);
                m.Box(0,.74f,-.928f,.68f,1.45f,.085f,Dark);
                for(int j=0;j<6;j++) m.Box(0,.14f+.227f*j,-.98f,.58f,.211f,.062f,Oak);
                for(int i=-1;i<=1;i+=2) m.Box(.944f,1.82f,i*.21f,.07f,3.57f,.061f,Cream);
                for(int i=0;i<13;i++) m.Box(.971f,.18f+.265f*i,0,.063f,.049f,.433f,Cream);
            }
            else if(k==Piece.Trough)
            {
                m.offset=P(.5f,0,0);
                m.Box(0,.139f,0,1.96f,.16f,.826f,Dark);
                for(int i=-1;i<=1;i+=2)
                {
                    m.Box(0,.34f,.39f*i,1.92f,.42f,.11f,color);
                    m.Box(.916f*i,.34f,0,.12f,.42f,.735f,color);
                    m.Box(.61f*i,.337f,0,.105f,.48f,.91f,Iron);
                }
                if(p.stored>0) m.Box(0,.25f+.014f*p.stored,0,1.71f,.039f,.655f,Model.Still);
            }
            else if(k==Piece.Flowers || k==Piece.Arbor)
            {
                bool arch=k==Piece.Arbor;
                if(!arch)
                {
                    m.Box(0,.147f,0,.959f,.28f,.87f,Oak);
                    m.Box(0,.285f,0,.878f,.032f,.781f,Dark);
                }
                else
                {
                    for(int s=-1;s<=1;s+=2) m.Box(s*.441f,1.03f,0,.09f,2.06f,.39f,Cream);
                    for(int i=-2;i<=2;i++) m.Box(i*.222f,2.19f-i*i*.044f,0,.254f,.102f,.52f,Cream,0,0,-i*19);
                }
                if(Kits.Real)
                {
                    float R(int seed) => RanchLand.Noise(p.x,p.z,seed); int petals=p.paint>0?color:arch?0xde3842:0;
                    if(!arch) for(int i=0;i<7;i++) Kits.Flowers(m,(i%4-1.5f+i/4*.5f)*.21f,.28f,(i/4-.5f)*.34f,1.25f+.35f*R(60+i),(R(70)*.6f+i*.29f)%1,petals);
                    else for(int i=0;i<19;i++) { float t=i/18f*2-1,x=Math.Abs(t)>.5f?Math.Sign(t)*.47f:t*.94f,y=Math.Abs(t)>.5f?(1-Math.Abs(t))*3.9f:2.02f-x*x*.35f,s=1.35f+.3f*R(60+i); m.Put(i%2==0?Kit.Posy1:Kit.Posy2,P(x,y,(R(80+i)-.5f)*.3f),i*2.4f,P(s,s,s),petals,1); }
                }
                else for(int i=0;i<19;i++)
                {
                    float x=m.Rand(-.43f,.43f),z=m.Rand(-.33f,.33f),y=arch?2.22f-x*x:m.Rand(.37f,.66f);
                    if(!arch) m.Post(x,z,.28f,y-.28f,.019f,0x47703b,4);
                    m.Rock(x,y,z,.127f,.122f,.135f,i%2==0?0x44692d:0x71953e,5);
                    m.Rock(x,y+.102f,z-.04f,.087f,.082f,.09f,i%3==0?Cream:p.paint>0?color:arch?0xde3842:Sun,5);
                }
            }
            else if(k==Piece.Hitch || k==Piece.Bench)
            {
                bool bench=k==Piece.Bench;
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(.382f*s,.5f,.22f,.106f,1,.12f,Dark);
                    if(bench) m.Box(.382f*s,.212f,-.18f,.104f,.43f,.12f,Dark);
                }
                m.Box(0,.841f,.219f,1,.18f,.139f,color);
                if(bench)
                {
                    m.Box(0,.644f,.213f,1,.146f,.096f,color);
                    for(int j=-1;j<=1;j++) m.Box(0,.456f,j*.152f,1,.067f,.139f,color);
                }
                else for(int i=0;i<10;i++)
                {
                    float a=i*.62832f;
                    m.Box(.208f+.144f*(float)Math.Cos(a),.673f+.267f*(float)Math.Sin(a),.122f,.09f,.159f,.032f,Cream,0,0,i*36);
                }
            }
            else if(Plans.Processor(k)) Producer(m,k,color);
            return m;
        }

        static void Producer(Model m,Piece k,int color)
        {
            m.offset=P(1,0,.5f);
            bool mill=k==Piece.Mill, smoke=k==Piece.Smokehouse;
            m.stuff=Rubble; m.Box(0,.19f,0,2.96f,.37f,1.97f,0x8d8272); m.stuff=0;
            m.Box(0,1.1f,0,2.8f,1.94f,1.81f,Model.Mix(color,Dark,.5f));
            // Upright boards all round, cut to the slope of the roof at the ends.
            for(int i=0;i<15;i++) { float x=-1.32f+i*.1886f,top=2.02f+.80f*(1-Math.Abs(x)/1.44f); for(int s=-1;s<=1;s+=2) m.Box(x,(.3f+top)/2,s*.925f,.182f,top-.3f,.05f,Model.Mix(color,i%3==0?Dark:0x8c7b69,.05f+.05f*(i%4))); }
            for(int i=0;i<10;i++) for(int s=-1;s<=1;s+=2) m.Box(s*1.42f,1.16f,-.84f+i*.1866f,.05f,1.76f,.18f,Model.Mix(color,i%3==1?Dark:0x8c7b69,.05f+.05f*(i%3)));
            m.Box(0,2.2f,0,1.0f,.5f,1.8f,Dark); m.Box(0,2.87f,0,.2f,.06f,2.27f,0x5a5b5e);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(s*1.422f,1.06f,-.941f,.12f,2.05f,.129f,Cream);
                m.stuff=Tin; m.Box(s*.771f,2.436f,0,1.822f,.07f,2.24f,Iron,0,0,-s*29); m.stuff=0;
                m.Box(s*.771f,2.436f,-1.133f,1.846f,.132f,.092f,Cream,0,0,-s*29);
                m.Box(s*1.449f,1.235f,0,.092f,.889f,.928f,Cream);
                m.Box(s*1.502f,1.235f,0,.033f,.718f,.768f,Pane);
                m.Box(s*1.532f,1.236f,0,.035f,.73f,.062f,Dark);
                m.Box(s*1.532f,1.236f,0,.035f,.062f,.768f,Dark);
            }
            m.Box(-.57f,.94f,-1,.976f,1.866f,.081f,Cream);
            for(int i=-2;i<=2;i++) m.Box(-.57f+i*.155f,.9f,-1.07f,.15f,1.707f,.076f,Dark);
            m.Box(-.57f,1.41f,-1.116f,.56f,.52f,.06f,0xf9c569);
            m.Box(-.57f,1.41f,-1.15f,.045f,.53f,.031f,Dark);
            m.Rock(-.291f,.81f,-1.14f,.058f,.062f,.05f,Sun);
            m.Box(.67f,1.16f,-1.005f,.908f,.847f,.107f,Cream);
            m.Box(.67f,1.16f,-1.074f,.787f,.724f,.06f,Pane);
            m.Box(.67f,1.16f,-1.123f,.068f,.737f,.066f,Dark);
            m.Box(.67f,1.16f,-1.123f,.79f,.067f,.066f,Dark);
            m.Box(.67f,.732f,-1.133f,1.063f,.123f,.317f,Oak);
            if(mill)
            {
                m.Post(.48f,.11f,2.22f,1.754f,.572f,Cream,10,.78f);
                m.Post(.48f,.11f,3.93f,.501f,.634f,0x9b442a,10,.06f);
                m.Rod(P(.48f,3.59f,.12f),P(.48f,3.59f,-.816f),.129f,.129f,Dark);
            }
            if(smoke || k==Piece.Cannery)
            {
                m.stuff=Brick; m.Box(.868f,2.9f,.352f,.465f,1.3f,.425f,0x9a5e49); m.stuff=0;
                m.Box(.868f,3.64f,.352f,.53f,.144f,.5f,Iron);
            }
            if(!mill)
            {
                m.Box(0,2.179f,-1.034f,1.267f,.568f,.141f,Cream);
                m.Box(0,2.179f,-1.118f,1.157f,.491f,.038f,Dark);
                if(k==Piece.Dairy)
                {
                    m.Box(0,2.175f,-1.154f,.562f,.31f,.061f,Sun);
                    for(int i=-1;i<=1;i++) m.Rock(.16f*i,2.165f+i%2*.061f,-1.193f,.051f,.045f,.027f,Oak);
                }
                else if(k==Piece.Workshop)
                {
                    m.Box(0,2.15f,-1.167f,.656f,.077f,.066f,Sun,0,0,26);
                    m.Box(.247f,2.274f,-1.166f,.118f,.31f,.085f,Cream,0,0,26);
                }
                else for(int i=-1;i<=1;i++)
                {
                    m.Box(i*.237f,2.171f,-1.17f,.164f,.243f,.073f,smoke?0xcc6a39:0xc64b4f);
                    m.Box(i*.237f,2.304f,-1.17f,.178f,.063f,.073f,Cream);
                }
            }
            for(int j=-2;j<=2;j++) m.Post(.667f+j*.184f,-1.159f,.792f,.216f,.071f,j%2==0?Cream:color,6,.8f);
        }

        public static Model Sails()
        {
            var m=new Model{built=true};
            for(int i=0;i<4;i++)
            {
                float a=i*90+31,x=(float)Math.Cos(a*.0174533),y=(float)Math.Sin(a*.0174533);
                m.Box(.602f*x,.602f*y,0,1.26f,.072f,.055f,Dark,0,0,a);
                m.Box(.806f*x,.806f*y,-.054f,.833f,.25f,.068f,Cream,0,0,a);
                m.Box(1.14f*x,1.14f*y,-.093f,.106f,.254f,.032f,0xab402d,0,0,a);
            }
            m.Rock(0,0,-.075f,.155f,.155f,.133f,Sun);
            return m;
        }
    }
}
