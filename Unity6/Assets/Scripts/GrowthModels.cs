using System;
using static DryCreek.Model;

namespace DryCreek
{
    // Everything that stands on ranch land until somebody clears it. One tile each, centred.
    public static class GrowthModels
    {
        const int Bark=0x6b4a38,Cut=0xe6aa61,Heart=0xc98a4a,Silver=0xb9a68c;

        public static void Build(Model m,Plot p)
        {
            var kind=Growth.Of(p.obstacle);
            float done=p.hits/(float)kind.hits,n=RanchLand.Noise(p.x,p.z,8);
            // The tree models take their shape from where they stand.
            float a=RanchLand.Noise(p.x,p.z,11)*40,b=RanchLand.Noise(p.x,p.z,12)*40;
            void Notch(float y,float r)
            {
                if(p.hits==0) return;
                m.offset=default;
                // A cut opening on the near side, with chips below.
                m.Box(0,y,-r*.72f,r*(1+done*.7f),.07f+.10f*done,r*.75f,Cut);
                m.Box(0,y,-r*.98f,r*.7f,.05f,r*.3f,Heart);
                for(int i=0;i<3+p.hits;i++) m.Box(m.Rand(-.4f,.4f),.03f,-r-m.Rand(.05f,.35f),.09f,.03f,.06f,Cut,0,i*37);
            }
            switch(p.obstacle)
            {
                case Obstacle.Oak:
                    m.offset=P(-a,0,-b); Frontier.Tree(m,a,b,.83f+n*.36f-done*.1f); Notch(.5f,.24f); break;
                case Obstacle.Sapling:
                    m.offset=P(-a,0,-b); Frontier.Tree(m,a,b,.40f+n*.12f,.5f); Notch(.2f,.1f); break;
                case Obstacle.Elder:
                    m.offset=P(-a,0,-b); Frontier.Tree(m,a,b,1.34f+n*.16f,1.15f); m.offset=default;
                    for(int i=0;i<5;i++)
                    {
                        float t=i*1.257f+n*6; float c=(float)Math.Cos(t),s=(float)Math.Sin(t);
                        m.Rod(P(c*.18f,.22f,s*.18f),P(c*.62f,-.03f,s*.62f),.13f,.04f,Bark,6);
                    }
                    m.Rock(.27f,.75f,-.12f,.11f,.14f,.10f,0x5a3d30,6);
                    Notch(.55f,.36f); break;
                case Obstacle.Giant: Giant(m,a,b,n); Notch(.72f,.62f); break;
                case Obstacle.Pine: m.offset=P(-a,0,-b); Outskirts.Pine(m,a,b,.92f+n*.32f); Notch(.4f,.16f); break;
                case Obstacle.Snag: m.offset=P(-a,0,-b); Outskirts.Snag(m,a,b,.85f+n*.25f); Notch(.45f,.16f); break;
                case Obstacle.Aspen: Aspen(m,n); Notch(.45f,.10f); break;
                case Obstacle.Stump: Stump(m,done,n); break;
                case Obstacle.Stone:
                {
                    float size=RanchLand.Noise(p.x,p.z,4);
                    int tone=Red(p)?(size>.45f?0xb96a46:0x95533a):0x857779;
                    m.Rock(0,.2f,0,.46f+size*.09f,.32f+size*.54f,.48f,p.hits==0?tone:0x68565b,6);
                    m.Rock(.35f,.14f,-.14f,.24f,.21f,.23f,0xa38a71,5);
                    if(size>.48f) m.Rock(-.31f,.11f,.23f,.246f,.33f,.19f,tone,5);
                    break;
                }
                case Obstacle.Rubble:
                    for(int i=0;i<7;i++) m.Rock(m.Rand(-.36f,.36f),.07f,m.Rand(-.34f,.34f),m.Rand(.08f,.17f),m.Rand(.09f,.17f),m.Rand(.08f,.16f),Stone(p,m.Rand(0,1)),5+i%3);
                    break;
                case Obstacle.Slab:
                    // Flat courses of sandstone, coming apart along the seams.
                    for(int i=0;i<4;i++)
                        m.Box(m.Rand(-.07f,.07f)+done*i*.05f,.09f+i*.165f,m.Rand(-.06f,.06f),.98f-i*.14f,.155f,.80f-i*.11f,new[]{0xb0643f,0xd09159,0xbb7147,0xdfa66c}[i],m.Rand(-3,3),m.Rand(-12,12)+done*i*7,m.Rand(-3,3));
                    m.Rock(.42f,.1f,-.34f,.2f,.18f,.17f,0xd09159,6); m.Rock(-.45f,.08f,.27f,.16f,.15f,.17f,0xb0643f,5);
                    Cracks(m,p,.72f,.42f); break;
                case Obstacle.Boulder:
                {
                    float s=1-.16f*done;
                    m.Rock(0,.42f*s,0,.66f*s,(.70f+n*.18f)*s,.61f*s,Stone(p,n),9); m.Rock(.22f,.30f,-.22f,.46f*s,.46f*s,.42f*s,Stone(p,1-n),8);
                    m.Rock(-.44f,.14f,.24f,.25f,.25f,.23f,Stone(p,.7f),6); m.Rock(.50f,.10f,.26f,.18f,.17f,.19f,Stone(p,.2f),5);
                    // Moss on the shady side.
                    if(!Red(p)) m.Rock(-.18f,.88f*s,.16f,.32f*s,.12f,.27f*s,0x71804a,7);
                    Cracks(m,p,.85f,.56f); break;
                }
                case Obstacle.Outcrop: Outcrop(m,p,done,n); break;
                case Obstacle.Brush: Brush(m,p); break;
                case Obstacle.Thicket: Thicket(m,1-done*.55f); break;
                case Obstacle.Pear: m.offset=P(-a,0,-b); Outskirts.Pear(m,a,b,1.12f+n*.4f-done*.4f); m.offset=default; m.Rock(.3f,.06f,-.2f,.1f,.09f,.1f,0xa38a71,5); break;
            }
            m.offset=default;
        }

        static bool Red(Plot p) => p.x>13 && p.z>RanchLand.Cross;
        static int Stone(Plot p,float t) => Red(p)?Mix(0x9a5237,0xcf8c5a,t):Mix(0x716669,0xa89887,t);

        static void Cracks(Model m,Plot p,float top,float reach)
        {
            for(int i=0;i<p.hits;i++)
            {
                float a=i*2.2f+.6f,c=(float)Math.Cos(a),s=(float)Math.Sin(a);
                m.Rod(P(c*.05f,top+.06f,s*.05f),P(c*reach,top*.72f,s*reach),.022f,.01f,0x3b2d30,4);
                m.Rock(c*(reach+.18f),.05f,s*(reach+.15f),.07f,.07f,.07f,Stone(p,.6f),5);
            }
        }

        // White bark with dark scars, and a narrow crown of coin-shaped leaves.
        static void Aspen(Model m,float n)
        {
            int leaf=Mix(0x9fae3e,0xe0ac35,n);
            for(int t=0;t<2;t++)
            {
                float x=t==0?-.06f:.22f,z=t==0?.04f:-.14f,h=t==0?1.12f+n*.2f:.82f;
                m.Rod(P(x,-.03f,z),P(x+.04f,2.3f*h,z),.085f*h,.035f*h,0xeee4d2,8);
                for(int i=0;i<6;i++) m.Box(x+.02f*i/6f+(i%2*2-1)*.03f,(.22f+i*.21f)*h,z-.066f*h,.05f,.022f,.03f,0x47383a);
                m.sway=.10f;
                for(int i=0;i<4;i++)
                {
                    float r=(.45f-.075f*i)*h;
                    m.Crown(x+(i%2*2-1)*.08f*h,(1.30f+i*.40f)*h,z+(i%3-1)*.07f*h,r,.34f*h,Mix(0x52662c,leaf,.25f),Mix(leaf,0xf4d76a,.18f*i),46-i*7,.088f*h);
                }
                m.sway=0;
            }
        }

        static void Stump(Model m,float done,float n)
        {
            m.Rod(P(0,-.05f,0),P(.03f,.48f-done*.22f,0),.42f,.34f,0x5f4335,11);
            float top=.48f-done*.22f;
            for(int i=0;i<4;i++) m.Rod(P(.03f,top+.002f+i*.003f,0),P(.03f,top+.005f+i*.003f,0),.325f-i*.08f,.32f-i*.08f,i%2==0?0xcf9a5e:0xa8733f,11);
            for(int i=0;i<6;i++)
            {
                float a=i*1.047f+n*5,c=(float)Math.Cos(a),s=(float)Math.Sin(a),l=.62f+.14f*(i%2);
                m.Rod(P(c*.24f,.17f,s*.24f),P(c*l,-.04f,s*l),.115f,.035f,0x5f4335,6);
            }
            // Shelf fungus and a sprig that never gave up.
            m.Rock(.33f,.24f,-.2f,.12f,.035f,.10f,0xe3b06a,7); m.Rock(.35f,.14f,-.15f,.09f,.03f,.08f,0xd3934e,7);
            m.sway=.1f; m.Crown(-.26f,.56f,.18f,.17f,.15f,0x55702f,0x93ad44,14,.07f); m.sway=0;
            for(int i=0;i<(int)(done*8);i++) m.Box(m.Rand(-.6f,.6f),.03f,m.Rand(-.6f,.6f),.1f,.03f,.06f,Cut,0,i*41);
        }

        // Older than the ranch. Its roots take up all the ground around it.
        static void Giant(Model m,float a,float b,float n)
        {
            m.offset=P(-a,0,-b); Frontier.Tree(m,a,b,1.95f+n*.18f,1.75f); m.offset=default;
            for(int i=0;i<8;i++)
            {
                float t=i*.785f+n*6,c=(float)Math.Cos(t),s=(float)Math.Sin(t),l=1.12f+.24f*(i%3)*.5f;
                m.Rod(P(c*.30f,.55f,s*.30f),P(c*.74f,.10f,s*.74f),.22f,.13f,Bark,7);
                m.Rod(P(c*.74f,.10f,s*.74f),P(c*l,-.05f,s*l),.13f,.035f,Bark,6);
            }
            m.Rock(-.42f,1.15f,-.30f,.17f,.24f,.12f,0x3f2b25,8);
            for(int i=0;i<9;i++) Frontier.Grass(m,m.Rand(-1.35f,1.35f),m.Rand(-1.35f,1.35f),m.Rand(1,1.7f),0x64803a);
        }

        static void Outcrop(Model m,Plot p,float done,float n)
        {
            float s=1-done*.2f;
            m.Rock(-.15f,.85f*s,.18f,.92f*s,1.55f*s,.82f*s,Stone(p,.45f),9); m.Rock(.55f,.55f*s,.05f,.70f*s,1.0f*s,.72f*s,Stone(p,.75f),8);
            m.Rock(-.72f,.45f,-.22f,.58f,.80f,.56f,Stone(p,.25f),8); m.Rock(.12f,.34f,-.66f,.66f,.60f,.46f,Stone(p,.60f),8);
            m.Rock(.86f,.22f,-.58f,.36f,.38f,.36f,Stone(p,.35f),6); m.Rock(-.80f,.2f,.66f,.40f,.36f,.38f,Stone(p,.85f),6);
            // Quartz, with a little color in it.
            for(int i=0;i<9;i++)
            {
                float t=i/8f;
                m.Rock(-.34f+t*.9f,.62f+(float)Math.Sin(t*3+n*4)*.17f,-.62f-.20f*(float)Math.Sin(t*3.1f),.10f,.06f,.055f,i%3==1?0xffc54a:0xf4e6da,5);
            }
            for(int i=0;i<6;i++) m.Rock(m.Rand(-1.3f,1.3f),.07f,m.Rand(-1.35f,-.9f)*(i%2*2-1),.14f,.12f,.13f,Stone(p,m.Rand(0,1)),5);
            for(int i=0;i<4;i++) Frontier.Grass(m,m.Rand(-1.3f,1.3f),(i%2*2-1)*m.Rand(.95f,1.35f),1.3f,0x8a8a3f);
            Cracks(m,p,1.3f,.95f);
        }

        static void Brush(Model m,Plot p)
        {
            float tint=RanchLand.Noise(p.x,p.z,9);
            m.sway=.17f;
            for(int i=0;i<34;i++)
            {
                float x=m.Rand(-.37f,.37f),z=m.Rand(-.33f,.33f),h=m.Rand(.21f,.54f)+tint*.25f;
                var tip=P(x*1.4f,h,z*1.3f);
                int c=i%3==0?0x648433:tint<.53f?0x8ca43e:0xc39739;
                m.Tri(P(x-.055f,0,z),P(x+.055f,0,z),tip,Mix(c,0xe0c46a,i%5*.09f));
                m.Tri(P(x,0,z-.05f),P(x,0,z+.05f),tip,c);
                if(i<4 && tint>.66f) m.Rock(tip.X,h,tip.Z,.076f,.089f,.063f,tint>.84f?0xf79032:0xffdf81,5);
            }
            m.sway=0;
        }

        // Mesquite: a knot of thorny stems under a haze of leaves.
        static void Thicket(Model m,float s)
        {
            for(int i=0;i<13;i++)
            {
                float a=i*2.4f,c=(float)Math.Cos(a),t=(float)Math.Sin(a),r=.18f+.27f*(i%4)/3f,h=(.62f+.10f*(i%5))*s;
                m.Rod(P(c*.1f,-.02f,t*.1f),P(c*r*1.1f,h*.55f,t*r*1.1f),.032f,.024f,0x4a3330,5);
                m.Rod(P(c*r*1.1f,h*.55f,t*r*1.1f),P(c*r*.7f-t*.22f,h*1.22f,t*r*.7f+c*.22f),.024f,.007f,0x5d423a,5);
                for(int k=0;k<3;k++) { float y=h*(.35f+k*.28f); m.Rod(P(c*r*.9f,y,t*r*.9f),P(c*(r+.16f),y+.06f,t*(r+.16f)),.010f,.002f,0xd9c39a,4); }
            }
            m.sway=.06f;
            for(int i=0;i<5;i++) m.Crown((float)Math.Cos(i*1.26f)*.27f,(.74f+.10f*(i%2))*s,(float)Math.Sin(i*1.26f)*.25f,.27f,.20f,0x46552f,i%2==0?0x7f8c48:0x99984e,26,.065f);
            m.sway=0;
        }
    }
}
