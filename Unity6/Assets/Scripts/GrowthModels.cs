using System;
using static DryCreek.Model;

namespace DryCreek
{
    // Everything that stands on ranch land until somebody clears it. One tile each, centred.
    public static class GrowthModels
    {
        const int Bark=0x6b4a38,Cut=0xe6aa61,Heart=0xc98a4a,Silver=0xb9a68c;

        // Far is the version seen from across the ranch: the same shapes with a fraction of the detail.
        public static void Build(Model m,Plot p,bool far=false)
        {
            var kind=Growth.Of(p.obstacle);
            float done=p.hits/(float)kind.hits,n=RanchLand.Noise(p.x,p.z,8);
            // The tree models take their shape from where they stand.
            float a=RanchLand.Noise(p.x,p.z,11)*40,b=RanchLand.Noise(p.x,p.z,12)*40;
            void Notch(float y,float r)
            {
                if(p.hits==0) return;
                m.offset=default;
                if(Kits.Real)
                {
                    // Painted into the bark, so it follows the trunk wherever that leans.
                    int k=m.stands.Count-1; var s=m.stands[k]; m.stands[k]=new(s.kit,s.at,s.turn,s.size,s.tone,s.pale>.9f?1+done:s.pale>0?2+done:-done);
                    for(int i=0;i<3+p.hits;i++) { double way=i*2.4+n*6; float far_=r*1.5f+m.Rand(.05f,.35f); m.Box(far_*(float)Math.Cos(way),.02f,far_*(float)Math.Sin(way),.08f,.02f,.05f,Cut,0,i*37); }
                    return;
                }
                // A cut opening on the near side, with chips below.
                m.Box(0,y,-r*.72f,r*(1+done*.7f),.07f+.10f*done,r*.75f,Cut);
                m.Box(0,y,-r*.98f,r*.7f,.05f,r*.3f,Heart);
                for(int i=0;i<3+p.hits;i++) m.Box(m.Rand(-.4f,.4f),.03f,-r-m.Rand(.05f,.35f),.09f,.03f,.06f,Cut,0,i*37);
            }
            switch(p.obstacle)
            {
                case Obstacle.Oak:
                    m.offset=P(-a,0,-b); Frontier.Tree(m,a,b,.83f+n*.36f-done*.1f,far?.1f:1); Notch(.5f,.24f); break;
                case Obstacle.Sapling:
                    m.offset=P(-a,0,-b); Frontier.Tree(m,a,b,.40f+n*.12f,far?.1f:.5f); Notch(.2f,.1f); break;
                case Obstacle.Elder:
                    m.offset=P(-a,0,-b); Frontier.Tree(m,a,b,1.34f+n*.16f,far?.1f:1.15f); m.offset=default; if(far) break;
                    if(!Kits.Real) Roots(m,.22f,.75f,.62f,5,n);
                    Notch(.55f,.36f); break;
                case Obstacle.Giant: Giant(m,a,b,n,far); Notch(.72f,.62f); break;
                case Obstacle.Pine: m.offset=P(-a,0,-b); Outskirts.Pine(m,a,b,.92f+n*.32f,far?.1f:1); Notch(.4f,.16f); break;
                case Obstacle.Snag: m.offset=P(-a,0,-b); Outskirts.Snag(m,a,b,.85f+n*.25f); Notch(.45f,.16f); break;
                case Obstacle.Aspen: Aspen(m,p,n); Notch(.45f,.10f); break;
                case Obstacle.Stump: if(Kits.Real) { float tall=(.44f+.12f*n)*(1-done*.5f),wide=.60f+.10f*n; m.Put(n<.5f?Kit.Stump1:Kit.Stump2,P(0,-.02f,0),n*40,P(wide,tall,wide),0xa08c68); } else if(far) m.Post(0,0,0,.46f,.36f,Bark,7); else Stump(m,done,n); break;
                case Obstacle.Stone: case Obstacle.Rubble: case Obstacle.Slab: case Obstacle.Boulder: case Obstacle.Outcrop:
                    foreach(var s in Rocks(p)) if(!far) Stones.Draw(m,s); else if(Math.Max(s.w,s.h)>.22f) Stones.Draw(m,s,s.w>.6f?1:0);
                    if(far) break;
                    if(p.obstacle==Obstacle.Outcrop)
                    {
                        // Quartz, with a little color in it.
                        for(int i=0;i<9;i++) { float t=i/8f; m.Rock(-.34f+t*.9f,.62f+(float)Math.Sin(t*3+n*4)*.17f,-.66f-.20f*(float)Math.Sin(t*3.1f),.10f,.06f,.055f,i%3==1?0xffc54a:0xf4e6da,5); }
                        for(int i=0;i<4;i++) Frontier.Grass(m,m.Rand(-1.3f,1.3f),(i%2*2-1)*m.Rand(.95f,1.35f),1.3f,0x8a8a3f);
                        Cracks(m,p,1.3f,.95f);
                    }
                    else if(p.obstacle==Obstacle.Slab) Cracks(m,p,.72f,.42f); else if(p.obstacle==Obstacle.Boulder) Cracks(m,p,.85f,.56f);
                    break;
                case Obstacle.Brush: if(Kits.Real) { m.offset=P(-a,0,-b); Foliage.Shrub(m,a,b,(.50f+.35f*n)*(1-done*.45f),Mix(0x90885a,0xb09a58,RanchLand.Noise(p.x,p.z,9))); m.offset=default; break; } Brush(m,p,far); break;
                case Obstacle.Thicket: if(Kits.Real) { m.offset=P(-a,0,-b); for(int i=0;i<3;i++) Foliage.Shrub(m,a+.26f*(float)Math.Cos(i*2.1f+n*6),b+.26f*(float)Math.Sin(i*2.1f+n*6),(1.15f-.16f*i+.3f*n)*(1-done*.5f),0x86845f); m.offset=default; } else if(far) Foliage.Brush(m,0,0,1.5f,true); else Thicket(m,1-done*.55f); break;
                case Obstacle.Pear: m.offset=P(-a,0,-b); Foliage.Prickly(m,a,b,1.12f+n*.4f-done*.4f,far); m.offset=default; m.Rock(.3f,.06f,-.2f,.1f,.09f,.1f,0xa38a71,5); break;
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
                Stones.Lay(m,c*(reach+.18f),.05f,s*(reach+.15f),.07f,.07f,.07f,Stone(p,.6f));
            }
        }

        static void Aspen(Model m,Plot p,float n)
        {
            float a=RanchLand.Noise(p.x,p.z,11)*40,b=RanchLand.Noise(p.x,p.z,12)*40; m.offset=P(-a,0,-b); Foliage.Birch(m,a,b,n); m.offset=default;
        }

        static void Stump(Model m,float done,float n)
        {
            float top=.48f-done*.22f;
            m.Tube(new[]{P(0,-.12f,0),P(.01f,.16f,0),P(.03f,top,0)},(t,u) => .335f+.05f*(1-t)+(float)Math.Pow(1-t,2.2f)*(.10f+.26f*(float)Math.Pow(.5+.5*Math.Cos((u+n)*6*6.2832),2))+.010f*(float)Math.Sin(u*62.8f),30,8,(t,u) => RanchLand.Noise((int)(u*30),4,31)>.6f?0x74533f:0x5f4335);
            for(int i=0;i<4;i++) m.Rod(P(.03f,top+.002f+i*.003f,0),P(.03f,top+.005f+i*.003f,0),.325f-i*.08f,.32f-i*.08f,i%2==0?0xcf9a5e:0xa8733f,11);
            // Shelf fungus and a sprig that never gave up.
            m.Rock(.33f,.24f,-.2f,.12f,.035f,.10f,0xe3b06a,7); m.Rock(.35f,.14f,-.15f,.09f,.03f,.08f,0xd3934e,7);
            m.sway=.1f; m.Crown(-.26f,.56f,.18f,.17f,.15f,0x55702f,0x93ad44,14,.07f); m.sway=0;
            for(int i=0;i<(int)(done*8);i++) m.Box(m.Rand(-.6f,.6f),.03f,m.Rand(-.6f,.6f),.1f,.03f,.06f,Cut,0,i*41);
        }

        // Older than the ranch. Its roots take up all the ground around it.
        // The spreading foot of a big old tree, all one piece with the trunk above it.
        static void Roots(Model m,float trunk,float high,float reach,int count,float n)
        {
            m.Tube(new[]{P(0,-.10f,0),P(0,high*.12f,0),P(0,high*.45f,0),P(0,high,0)},(t,u) =>
            {
                float low=(float)Math.Pow(1-t,3.2f),ridge=(float)Math.Pow(.5+.5*Math.Cos((u+n)*count*6.2832),2.2),far=.70f+.30f*RanchLand.Noise((int)(((u+n)%1)*count+.5f)%count,3,33);
                return trunk*(1.04f-.10f*t)+low*(trunk*.45f+(reach-trunk*1.4f)*ridge*far)+.012f*(float)Math.Sin(u*75.4f);
            },count*8,12,(t,u) => RanchLand.Noise((int)(u*count*8),4,31)>.6f?Mix(Bark,0xffffff,.06f):Bark);
        }

        static void Giant(Model m,float a,float b,float n,bool far)
        {
            m.offset=P(-a,0,-b); Frontier.Tree(m,a,b,1.95f+n*.18f,far?.3f:1.75f); m.offset=default; if(far || Kits.Real) return;
            Roots(m,.36f,1.35f,1.30f,8,n);
            for(int i=0;i<9;i++) Frontier.Grass(m,m.Rand(-1.35f,1.35f),m.Rand(-1.35f,1.35f),m.Rand(1,1.7f),0x64803a);
        }

        // The stones on a tile, measured from its middle. Walking and climbing use the same list.
        public static Stones.Set[] Rocks(Plot p)
        {
            var kind=Growth.Of(p.obstacle); float done=p.hits/(float)Math.Max(1,kind.hits),n=RanchLand.Noise(p.x,p.z,8),s=1-.16f*done;
            float N(int i) => RanchLand.Noise(p.x*5+i,p.z*5-i,14); int Any(int i) => (int)(N(i)*7.99f); int Ledge(int i) => Stones.Flat+(int)(N(i)*5.99f);
            switch(p.obstacle)
            {
                case Obstacle.Stone:
                {
                    float size=RanchLand.Noise(p.x,p.z,4); int tone=Red(p)?(size>.45f?0xb96a46:0xa45c3e):p.hits==0?0x8b7f79:0x776c6a;
                    return new Stones.Set[]{new(0,.14f,0,.48f+size*.06f,.34f+size*.42f,.45f,n*6,N(1)<.4f?Ledge(2):Any(2),tone),new(.38f,.07f,-.16f,.21f,.19f,.18f,n*9,Any(3),0xa38a71),new(-.33f,.08f,.27f,.20f,.22f,.17f,n*4,Any(4),tone)};
                }
                case Obstacle.Rubble:
                {
                    var all=new Stones.Set[8]; for(int i=0;i<8;i++) { float w=.09f+.11f*N(i*4+1),a=i*2.4f+n*6,r=i==0?0:.17f+.21f*N(i*4+2); all[i]=new(r*(float)Math.Cos(a),w*.4f,r*(float)Math.Sin(a),w,w*.9f,w*.85f,N(i*4+3)*6,Any(i),Stone(p,N(i*4+4))); }
                    return all;
                }
                case Obstacle.Slab:
                    // Flat courses of sandstone, coming apart along the seams.
                    return new Stones.Set[]{new(0,.10f,0,.52f,.20f,.45f,n,Ledge(1),0xb0643f),new(.03f,.28f,-.02f,.46f,.18f,.40f,n+1+done*.4f,Ledge(2),0xd09159),new(-.04f-done*.05f,.45f,.03f,.41f,.17f,.35f,n+2+done*.8f,Ledge(3),0xbb7147),new(.02f+done*.08f,.62f,0,.33f,.16f,.29f,n+3+done*1.2f,Ledge(4),0xdfa66c),
                        new(.44f,.06f,-.34f,.17f,.15f,.15f,n,Any(5),0xd09159),new(-.44f,.05f,.30f,.14f,.13f,.15f,n*5,Any(6),0xb0643f)};
                case Obstacle.Boulder:
                    return new Stones.Set[]{new(0,.38f*s,0,.62f*s,(.68f+n*.18f)*s,.57f*s,n*6,n<.4f?Ledge(1):Any(1),Stone(p,n)),new(.28f,.20f,-.30f,.34f*s,.36f*s,.30f*s,n*9,Any(2),Stone(p,1-n)),new(-.46f,.10f,.28f,.23f,.23f,.21f,n*3,Any(3),Stone(p,.7f)),new(.48f,.06f,.30f,.17f,.15f,.18f,n*4,Any(4),Stone(p,.2f))};
                case Obstacle.Outcrop:
                    s=1-done*.2f;
                    return new Stones.Set[]{new(-.12f,.70f*s,.20f,.84f*s,1.45f*s,.76f*s,n*6,Any(1),Stone(p,.45f)),new(.62f,.38f*s,.02f,.66f*s,.86f*s,.70f*s,n*3+1,Ledge(2),Stone(p,.7f)),new(-.80f,.30f,-.28f,.54f,.66f,.50f,n*4+2,Ledge(3),Stone(p,.3f)),
                        new(.10f,.20f,-.80f,.58f,.46f,.42f,n*5,Any(4),Stone(p,.60f)),new(.98f,.14f,-.70f,.32f,.32f,.32f,n*7,Any(5),Stone(p,.35f)),new(-.88f,.12f,.76f,.37f,.30f,.34f,n*8,Any(6),Stone(p,.85f)),
                        new(.55f,.05f,-1.22f,.16f,.14f,.15f,n,Any(7),Stone(p,.2f)),new(-.62f,.05f,-1.15f,.14f,.13f,.15f,n*2,Any(8),Stone(p,.8f)),new(.7f,.05f,1.10f,.17f,.14f,.14f,n*3,Any(9),Stone(p,.5f))};
            }
            return Array.Empty<Stones.Set>();
        }

        static void Brush(Model m,Plot p,bool far)
        {
            float tint=RanchLand.Noise(p.x,p.z,9);
            m.sway=.17f;
            for(int i=0;i<(far?8:34);i++)
            {
                float x=m.Rand(-.37f,.37f),z=m.Rand(-.33f,.33f),h=m.Rand(.21f,.54f)+tint*.25f;
                var tip=P(x*1.4f,h,z*1.3f);
                int c=i%3==0?0x648433:tint<.53f?0x8ca43e:0xc39739;
                if(far) { m.Tri(P(x-.12f,0,z-.05f),P(x+.12f,0,z+.05f),tip,Mix(c,0xe0c46a,i%5*.09f)); continue; }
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
