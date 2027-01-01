using System;
using static DryCreek.Model;
using V=System.Numerics.Vector3;

namespace DryCreek
{
    public static class FarmModels
    {
        const int Ink=0x392632, Leather=0x81432a, Straw=0xffbd55, Brass=0xf1ae44,
            Skin=0xd58b5c, Shirt=0x297d86, Bandana=0xd9472a, Denim=0x30425a;

        const int Canvas=0xf7dfb7;

        public static Model Held(Tool tool, bool gun, int level=1)
        {
            var m=new Model();
            if(gun) return new Model();
            if(tool!=Tool.None && (tool<=Tool.Saw || tool is Tool.HaySeed or Tool.Rod)) return ItemModels.Edge(ItemModels.Tool(tool),tool,level);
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
            if(p.obstacle!=Obstacle.None) { GrowthModels.Build(m,p); return m; }
            if(!p.tilled) return m;
            Furrows(m,p);
            if(p.plant==Plant.None) return m;
            if(Kits.Real) Crop(m,p);
            m.sway=.13f;
            if(Kits.Real) { }
            else if(p.growth==0)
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
            m.sway=0;
            if(p.Thirsty)
            {
                m.Box(0,1.59f,0,.063f,.216f,.063f,0xff3a1b);
                m.Rock(0,1.398f,0,.054f,.054f,.054f,0xff3a1b);
            }
            return m;
        }
        // Three rows of turned soil, crumbling away at the edges.
        static void Furrows(Model m,Plot p)
        {
            const int wide=18,deep=8; int color=p.wet?0x7a563c:0xbd8c62;
            float Lump(float x,float z) => RanchLand.Noise((int)Math.Round((p.x+x)*18),(int)Math.Round((p.z+z)*8),71)-.5f;
            V At(int i,int j)
            {
                float x=i/(float)wide-.5f,z=j/(float)deep-.5f,rim=Math.Min(1,Math.Min(.5f-Math.Abs(x),.5f-Math.Abs(z))/.07f);
                return P(x*1.0f,-.012f+rim*(.066f+.040f*(float)Math.Cos(x*6.2832f*3)+.022f*Lump(x,z)),z);
            }
            V Normal(int i,int j) => V.Normalize(V.Cross(At(i,j+1)-At(i,j-1),At(i+1,j)-At(i-1,j)));
            m.Part(); m.dirt=true;
            for(int i=0;i<wide;i++) for(int j=0;j<deep;j++)
            {
                V a=At(i,j),b=At(i,j+1),c=At(i+1,j+1),d=At(i+1,j),na=Normal(i,j),nb=Normal(i,j+1),nc=Normal(i+1,j+1),nd=Normal(i+1,j);
                m.Skin(a,b,c,na,nb,nc,color); m.Skin(a,c,d,na,nc,nd,color);
            }
            m.dirt=false;
        }
        // Real plants, from the first leaves to harvest. Thirsty ones turn the colour of straw.
        static void Crop(Model m,Plot p)
        {
            float R(int seed) => RanchLand.Noise(p.x,p.z,seed); int tone=p.dry>0?0xb89a62:0x808080,g=p.growth; const float soil=.085f;
            void Row(int count,Func<int,(Kit kit,float size)> kind,float wide=1)
            {
                for(int i=0;i<count;i++) { var (kit,size)=kind(i); float s=size*(.90f+.20f*R(81+i)); m.Put(kit,P((i-(count-1)*.5f)/count*.92f+(R(84+i)-.5f)*.07f,soil,(R(87+i)-.5f)*.30f),R(90+i)*6.28f,P(s*wide,s,s*wide),tone); }
            }
            if(p.plant==Plant.Corn) { if(p.Ripe) Row(2,_=>(Kit.Corn4,.74f),1.05f); else if(g==0) Row(3,_=>(Kit.Corn1,.20f)); else if(g==1) Row(2,_=>(Kit.Corn1,.85f)); else if(g==2) Row(2,_=>(Kit.Corn2,.58f)); else Row(2,_=>(Kit.Corn3,.64f)); }
            else if(p.plant==Plant.Beans) { if(p.Ripe) Row(2,_=>(Kit.Bean4,1.08f)); else if(g==0) Row(3,_=>(Kit.Bean1,.42f)); else if(g==1) Row(2,_=>(Kit.Bean2,.72f)); else Row(2,_=>(Kit.Bean3,.95f)); }
            else for(int i=0;i<(p.Ripe?5:9);i++)
            {
                float a=i*2.4f+R(80)*6,r=.40f*(float)Math.Sqrt((i+.5f)/(p.Ripe?5:9)),x=r*(float)Math.Cos(a),z=r*(float)Math.Sin(a),q=R(81+i);
                if(p.Ripe) { float s=.88f+.2f*q; m.Put(i%2==0?Kit.Hay1:Kit.Hay2,P(x*.8f,soil,z*.8f),q*6.28f,P(s,s,s)); }
                else Kits.Grass(m,x,soil-.01f,z,(.08f+.19f*g)*(.85f+.3f*q),p.dry>0?0xb7a04a:q<.5f?0x7f9c3c:0x6d9038,q);
            }
        }

    }
}
