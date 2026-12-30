using System;
using static DryCreek.Model;

namespace DryCreek
{
    public static class FarmModels
    {
        const int Ink=0x392632, Leather=0x81432a, Straw=0xffbd55, Brass=0xf1ae44,
            Skin=0xd58b5c, Shirt=0x297d86, Bandana=0xd9472a, Denim=0x30425a;

        public static Model Body()
        {
            var m=new Model();
            m.Post(0,0,.51f,.56f,.255f,Shirt,8,1.07f);
            m.Post(0,0,.51f,.135f,.28f,Leather);
            m.Box(0,.59f,-.278f,.145f,.107f,.04f,Brass);
            m.Box(-.29f,.53f,0,.146f,.296f,.182f,Leather,0,0,-9);
            m.Post(0,0,.962f,.12f,.283f,Bandana);
            m.Box(0,.912f,-.255f,.155f,.155f,.053f,Bandana,0,0,45);
            m.Rock(0,1.31f,0,.337f,.376f,.324f,Skin,10);
            m.Rock(0,1.335f,.12f,.35f,.392f,.304f,Ink);
            for(int i=-1;i<=1;i+=2)
            {
                m.Box(.117f*i,1.299f,-.284f,.05f,.084f,.046f,Ink);
                m.Box(.123f*i,1.36f,-.275f,.105f,.026f,.047f,Ink,0,0,i*9);
                m.Rock(.311f*i,1.275f,0,.058f,.075f,.065f,Skin);
            }
            m.Box(0,1.197f,-.29f,.21f,.05f,.049f,Leather);
            m.Post(0,0,1.458f,.063f,.554f,0xbd752f,14,1.03f);
            m.Post(0,0,1.52f,.274f,.358f,Straw,10,.83f);
            m.Post(0,0,1.53f,.087f,.367f,Leather,10,.98f);
            m.Box(.13f,1.574f,-.34f,.095f,.085f,.032f,Brass,0,-20,45);
            return m;
        }

        public static Model Limb(bool arm)
        {
            var m=new Model();
            if(arm)
            {
                m.Post(0,0,-.32f,.39f,.11f,Shirt,7,1.13f);
                m.Post(0,0,-.355f,.071f,.118f,Canvas,7);
                m.Rock(0,-.432f,0,.11f,.128f,.11f,Skin);
            }
            else
            {
                m.Box(0,-.21f,0,.186f,.45f,.213f,Denim);
                m.Box(0,-.43f,-.039f,.208f,.209f,.29f,Leather);
                m.Box(0,-.546f,-.042f,.219f,.047f,.29f,Ink);
            }
            return m;
        }
        const int Canvas=0xf7dfb7;

        public static Model Held(Tool tool, bool gun)
        {
            var m=new Model();
            if(gun)
            {
                m.Box(0,0,-.188f,.09f,.142f,.548f,Denim);
                m.Box(0,.082f,-.407f,.055f,.047f,.052f,Brass);
                m.Box(0,0,-.08f,.15f,.16f,.16f,Ink);
            }
            else if(tool==Tool.None || tool>Tool.Saw && tool!=Tool.HaySeed) return m;
            else if(tool==Tool.Hammer || tool==Tool.Saw)
            {
                m.Box(0,0,-.11f,.084f,.084f,.46f,Leather);
                if(tool==Tool.Hammer) m.Box(0,0,-.31f,.114f,.362f,.114f,Denim);
                else
                {
                    m.Box(0,0,-.45f,.047f,.18f,.54f,0xb8c3c2);
                    for(int i=0;i<6;i++) m.Box(0,-.102f,-.245f-i*.082f,.041f,.053f,.053f,Denim,45);
                }
            }
            else if(tool==Tool.Water)
            {
                m.Post(0,0,-.25f,.279f,.185f,0x6598a9);
                m.Rod(P(0,-.18f,-.11f),P(0,.062f,-.45f),.083f,.042f,Denim);
                m.Rock(0,.06f,-.455f,.086f,.088f,.06f,Brass);
            }
            else if(tool==Tool.Corn || tool==Tool.Beans || tool==Tool.HaySeed)
            {
                m.Box(0,0,-.06f,.208f,.254f,.12f,Canvas);
                m.Rock(0,0,-.133f,.075f,.088f,.039f,tool==Tool.HaySeed?0x91ae42:tool==Tool.Corn?Straw:Bandana);
            }
            else
            {
                m.Box(0,0,-.26f,.062f,.06f,.885f,Leather);
                m.Box(0,-.06f,-.66f,.086f,tool==Tool.Pick?.58f:.32f,.129f,Denim);
                m.Box(0,-.207f,-.66f,tool==Tool.Hoe?.34f:.12f,.074f,.15f,0xb8c3c2);
            }
            return m;
        }

        public static Model Tile(Plot p,RanchState state=null)
        {
            var m=p.piece>Piece.Barn?RanchBuildings.Make(p):BaseTile(p,state);
            return RanchBuildings.Finish(m,p);
        }
        static Model BaseTile(Plot p,RanchState state)
        {
            var m=new Model();
            if(p.piece!=Piece.None)
            {
                if(p.piece==Piece.Foundation) return m;
                if(p.piece==Piece.Barn) return BarnModels.Outside(p.broken);
                if(p.piece==Piece.Shed)
                {
                    m.offset=P(.5f,0,.5f);
                    m.Box(0,.81f,0,1.8f,1.62f,1.78f,0x563423);
                    for(int i=-4;i<=4;i++)
                    {
                        m.Box(i*.195f,.89f,-.9f,.188f,1.69f,.11f,i%2==0?0x387573:0x468981);
                        for(int s=-1;s<=1;s+=2)
                            m.Box(.91f*s,.89f,i*.197f,.11f,1.72f,.19f,0x387573);
                    }
                    for(int s=-1;s<=1;s+=2)
                    {
                        m.Box(s*.884f,.94f,-.93f,.116f,1.86f,.15f,Canvas);
                        m.Box(.54f*s,2,0,1.21f,.139f,2.14f,0x9c4228,0,0,-s*23);
                        m.Box(.54f*s,2,-1.072f,1.21f,.108f,.081f,Canvas,0,0,-s*23);
                        for(int i=-4;i<=4;i++) m.Box(s*.545f,2.077f,i*.243f,1.18f,.04f,.049f,0xc05e38,0,0,-s*23);
                    }
                    for(int i=0;i<5;i++) m.Box(0,1.71f+i*.11f,0,1.8f-.34f*i,.131f,1.86f,0x2a605f);
                    m.Box(0,.81f,-.976f,1.15f,1.61f,.088f,Ink);
                    for(int s=-1;s<=1;s+=2) m.Box(.275f*s,.81f,-1.032f,.513f,1.51f,.062f,Leather);
                    for(int i=0;i<2;i++) m.Box(0,.207f+1.18f*i,-1.075f,1.1f,.109f,.066f,Straw);
                    m.Box(0,.785f,-1.074f,1.59f,.09f,.067f,Straw,0,0,48);
                    m.Box(0,2.26f,0,.145f,.117f,2.2f,Ink);
                    for(int i=0;i<p.broken;i++) m.Box(i*.26f-.15f,.93f,-1.115f,.063f,.47f,.05f,Ink,0,0,-26);
                    return m;
                }
                bool gate=p.piece==Piece.Gate;
                int wood=p.broken>0?0x75422c:0xa75932;
                if(!gate) m.Box(0,.54f,0,.17f,1.08f,.17f,wood);
                if(p.piece==Piece.Lantern)
                {
                    m.Post(0,0,.95f,.52f,.085f,wood);
                    m.Post(0,0,1.47f,.41f,.171f,0xffdb52,6);
                    m.Post(0,0,1.88f,.17f,.26f,Ink,6,.23f);
                    m.Post(0,0,1.42f,.075f,.207f,Ink,6);
                }
                else
                {
                    bool Join(int x,int z) => (state?.At(p.x+x,p.z+z)?.piece??Piece.None)!=Piece.None;
                    bool vertical=Join(0,1)||Join(0,-1);
                    bool horizontal=!vertical||Join(1,0)||Join(-1,0);
                    for(int s=-1;s<=1;s+=2)
                    {
                        if(gate) m.Box(horizontal?s*.445f:0,.46f,horizontal?0:s*.445f,.109f,.92f,.109f,wood);
                        for(int k=0;k<(p.broken==2?1:2);k++)
                        {
                            float y=.34f+.413f*k;
                            if(horizontal) m.Box(s*.25f,y,0,.51f,.109f,.092f,gate?Shirt:wood,0,0,p.broken*12*s);
                            if(vertical && (!gate || !horizontal)) m.Box(0,y,s*.25f,.092f,.109f,.51f,gate?Shirt:wood,p.broken*12*s);
                        }
                    }
                }
                return m;
            }
            switch(p.obstacle)
            {
                case Obstacle.Oak:
                    Frontier.Tree(m,0,0,.83f+RanchLand.Noise(p.x,p.z,8)*.36f-p.hits*.105f);
                    if(p.hits>0) m.Box(0,.56f,0,.29f,.105f,.386f,0xe6aa61);
                    return m;
                case Obstacle.Stone:
                    float size=RanchLand.Noise(p.x,p.z,4);
                    int tone=p.x>13 && p.z>RanchLand.Cross?(size>.45f?0xb96a46:0x95533a):0x857779;
                    m.Rock(0,.2f,0,.46f+size*.09f,.32f+size*.54f,.48f,p.hits==0?tone:0x68565b,6);
                    m.Rock(.35f,.14f,-.14f,.24f,.21f,.23f,0xa38a71,5);
                    if(size>.48f) m.Rock(-.31f,.11f,.23f,.246f,.33f,.19f,tone,5);
                    return m;
                case Obstacle.Brush:
                    float tint=RanchLand.Noise(p.x,p.z,9);
                    for(int i=0;i<15;i++)
                    {
                        float x=m.Rand(-.37f,.37f),z=m.Rand(-.33f,.33f),h=m.Rand(.21f,.54f)+tint*.25f;
                        var tip=P(x*1.4f,h,z*1.3f);
                        int c=i%3==0?0x648433:tint<.53f?0x8ca43e:0xc39739;
                        m.Tri(P(x-.092f,0,z),P(x+.092f,0,z),tip,c);
                        m.Tri(P(x,0,z-.088f),P(x,0,z+.088f),tip,c);
                        if(i<4 && tint>.66f) m.Rock(tip.X,h,tip.Z,.076f,.089f,.063f,tint>.84f?0xf79032:0xffdf81,5);
                    }
                    return m;
            }
            if(!p.tilled) return m;
            m.Box(0,.026f,0,.985f,.067f,.985f,p.wet?0x51332c:0x925239);
            for(int j=-1;j<=1;j++) m.Rock(j*.307f,.063f,0,.162f,.063f,.49f,p.wet?0x68412f:0xb86f46,7);
            if(p.plant==Plant.None) return m;
            if(p.growth==0)
            {
                for(int j=-1;j<=1;j++) m.Rock(j*.25f,.133f,.06f*j,.06f,.043f,.043f,Straw);
            }
            else if(p.plant==Plant.Hay)
            {
                for(int i=0;i<30;i++)
                {
                    float x=m.Rand(-.39f,.39f),z=m.Rand(-.39f,.39f);
                    float h=.14f+p.growth*m.Rand(.19f,.28f);
                    int stem=p.Ripe?0xc68734:p.dry>0?0xa7933c:0x689135;
                    float lean=m.Rand(-.11f,.11f);
                    var tip=P(x+lean,h,z+.04f);
                    m.Rod(P(x,.08f,z),tip,.018f,.012f,stem,4);
                    m.Tri(P(x-.053f,.11f,z),P(x+.053f,.11f,z),P(x-lean*2,h*.81f,z-.075f),p.Ripe?0xf4b444:0x99bf39);
                    if(p.Ripe) m.Rod(tip,tip+P(lean*.5f,.185f,0),.059f,.018f,i%3==0?0xffdf75:0xfcc053,5);
                }
            }
            else
            {
                bool corn=p.plant==Plant.Corn;
                float h=.14f+p.growth*(corn?.31f:.21f);
                int green=p.dry==0?0x599044:0xb39a3c;
                m.Post(0,0,.08f,h,.048f,green,6,.48f);
                for(int j=0;j<p.growth*2+1;j++)
                {
                    float a=2.4f*j,y=.11f+h*(.28f+.68f*j/(p.growth*2));
                    float x=(float)Math.Cos(a),z=(float)Math.Sin(a);
                    var tip=P(x*.424f,y+.144f,z*.424f);
                    var mid=P(x*.214f,y+.136f,z*.214f);
                    var width=P(z,0,-x)*(corn?.087f:.15f);
                    int c=p.dry>0?green:j%2==0?0x86b538:0x498541;
                    m.Tri(P(0,y,0),mid+width,tip,c);
                    m.Tri(P(0,y,0),tip,mid-width,c);
                    if(p.Ripe && j%2==0)
                    {
                        var v=P(x*.176f,y+.055f,z*.176f);
                        m.Rod(v,v+P(.05f*x,corn?.225f:-.188f,.05f*z),corn?.078f:.044f,.03f,corn?0xffc02c:0xe5532c,6);
                    }
                }
                if(p.Ripe && corn) m.Post(0,0,h+.06f,.19f,.038f,Straw,6,.17f);
            }
            if(p.Thirsty)
            {
                m.Box(0,1.59f,0,.063f,.216f,.063f,0xff3a1b);
                m.Rock(0,1.398f,0,.054f,.054f,.054f,0xff3a1b);
            }
            return m;
        }

        public static Model Coyote()
        {
            var m=new Model();
            m.Rock(0,.51f,0,.25f,.265f,.568f,0xb36b39);
            m.Rock(0,.725f,-.426f,.24f,.266f,.26f,0xcc893b);
            m.Rock(0,.634f,-.669f,.123f,.113f,.21f,Canvas);
            m.Rock(0,.667f,-.844f,.077f,.071f,.065f,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                m.Post(.145f*s,-.39f,.82f,.31f,.119f,Leather,4,.02f);
                m.Rock(.12f*s,.768f,-.608f,.037f,.034f,.039f,Ink);
                for(int f=-1;f<=1;f+=2) m.Post(s*.124f,f*.31f,0,.475f,.06f,Leather,6,1.5f);
            }
            m.Rod(P(0,.51f,.38f),P(0,.24f,.885f),.123f,.05f,Leather);
            return m;
        }
    }
}
