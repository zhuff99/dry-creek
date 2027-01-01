using System;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Rock and wild growth. Country decides what stands where.
    public static class Outskirts
    {
        const int Bark=0x6b4a38, Bleached=0xb9a68c, Timber=0x74482f, Dark=0x3d2a27, Sandstone=0xb9613c;

        public static void Pine(Model m,float x,float z,float h,float detail=1) => Foliage.Evergreen(m,x,z,h,detail);
        // A dead tree, silver from the sun.
        public static void Snag(Model m,float x,float z,float h) => Foliage.Dead(m,x,z,h);
        public static void Sage(Model m,float x,float z,float s) => Foliage.Brush(m,x,z,s);
        // Prickly pear.
        public static void Pear(Model m,float x,float z,float s) => Foliage.Prickly(m,x,z,s);

        public static void Log(Model m,float x,float z,float turn)
        {
            Foliage.Fallen(m,x,z,turn); float c=(float)Math.Cos(turn),s=(float)Math.Sin(turn);
            for(int i=0;i<4;i++) Frontier.Grass(m,x+c*(i-1.5f)*.75f+s*(i%2==0?.27f:-.27f),z+s*(i-1.5f)*.75f-c*(i%2==0?.27f:-.27f),1.4f,0x5f7a35);
        }

        public static void Tufts(Model m,float x,float z,int color)
        {
            int n=3+m.rng.Next(6);
            for(int i=0;i<n;i++) Frontier.Grass(m,x+m.Rand(-1.2f,1.2f),z+m.Rand(-1.2f,1.2f),m.Rand(.7f,1.75f),Mix(color,0xc3a552,m.Rand(0,.6f)));
            // Here and there a weed, or something in flower.
            if(!Kits.Real) return; float luck=RanchLand.Noise((int)(x*3),(int)(z*3),61),which=RanchLand.Noise((int)(x*3),(int)(z*3),62);
            if(luck<.26f) Kits.Flowers(m,x+luck*3-.4f,-.01f,z+which-.5f,1.15f+which*.7f,which); else if(luck<.6f) { float k=1.3f+which*1.5f; m.Put(which<.5f?Kit.Weed1:Kit.Weed2,P(x+which*2-1,-.005f,z+luck*2-1),luck*40,P(k,k,k)); }
        }

        public static void Reeds(Model m,float x,float z)
        {
            for(int i=0;i<4;i++) Frontier.Grass(m,x+m.Rand(-.6f,.6f),z+m.Rand(-.4f,.4f),m.Rand(1.7f,2.7f),0x58803f);
            for(int i=0;i<5;i++)
            {
                float a=x+m.Rand(-.6f,.6f),b=z+m.Rand(-.4f,.4f),h=m.Rand(.6f,1.05f);
                if(Kits.Real) { if(i%2==0) m.Put(i==2?Kit.Reed2:Kit.Reed1,P(a,-.02f,b),h*31,P(h,h*1.1f,h)); continue; }
                m.Post(a,b,0,h,.02f,0x55753a,5); m.Post(a,b,h*.9f,.22f,.052f,0x7b4327,6);
            }
        }

        public static void Yucca(Model m,float x,float z,float s)
        {
            if(Kits.Real) { m.Put(s<.95f?Kit.Yucca1:Kit.Yucca2,P(x,-.03f,z),x*7+z*3,P(s*1.05f,s,s*1.05f)); return; }
            m.sway=.03f;
            for(int i=0;i<20;i++)
            {
                double a=i*2.4; float up=.25f+.75f*i/20f,l=.62f*s;
                float c=(float)Math.Cos(a),t=(float)Math.Sin(a),w=.035f*s;
                m.Tri(P(x-t*w,-.02f,z+c*w),P(x+c*l*(1.15f-up),.1f+l*up,z+t*l*(1.15f-up)),P(x+t*w,-.02f,z-c*w),i%2==0?0x7f9a68:0x9db07a);
            }
            m.sway=0;
            if(s<.95f) return;
            m.Post(x,z,-.05f,1.55f*s,.03f*s,0x8d8a4c,6,.6f);
            for(int i=0;i<9;i++) m.Rock(x+.09f*s*(float)Math.Cos(i*2.4f),(1.02f+i*.055f)*s,z+.09f*s*(float)Math.Sin(i*2.4f),.06f*s,.07f*s,.06f*s,0xfff0cf,5);
        }

        // A closed prospect: timbers, a dark mouth, and an ore cart left on its rails.
        public static void Mine(Model m,float x,float z)
        {
            m.offset=P(x,0,z);
            m.Box(.5f,.85f,0,.9f,1.7f,1.5f,0x1d1518);
            Stones.Lay(m,1.85f,.7f,.1f,1.45f,2.0f,1.85f,0xb56a45,3); Stones.Lay(m,1.35f,.5f,1.5f,1.0f,1.45f,.9f,0xc98d5a,15,.6f); Stones.Lay(m,1.4f,.45f,-1.55f,1.0f,1.3f,.95f,0xa8573a,10,.3f); Stones.Lay(m,.55f,.25f,2.25f,.6f,.62f,.55f,0xb9704a,1);
            foreach(float f in new[]{-.05f,.75f})
            {
                for(int s=-1;s<=1;s+=2) m.Box(f,.95f,s*.86f,.22f,1.9f,.22f,Timber,s*-3);
                m.Box(f,1.95f,0,.26f,.24f,2.2f,Timber);
            }
            m.Box(-.2f,1.05f,.1f,.07f,.17f,2.0f,Bleached,27); m.Box(-.24f,1.0f,-.05f,.07f,.17f,2.0f,Bleached,-24);
            for(int s=-1;s<=1;s+=2) m.Box(-1.5f,.07f,s*.3f,3.2f,.06f,.06f,0x4a4a50);
            for(int i=0;i<6;i++) m.Box(-2.9f+i*.55f,.03f,0,.16f,.06f,.95f,Timber,0,i%2*5);
            m.offset=P(x-2.1f,0,z);
            m.Box(0,.5f,0,.95f,.5f,.68f,0x5b514e); m.Box(0,.77f,0,1.03f,.07f,.76f,0x4a4a50);
            for(int s=-1;s<=1;s+=2) for(int f=-1;f<=1;f+=2) m.Rod(P(f*.28f,.2f,s*.27f),P(f*.28f,.2f,s*.34f),.15f,.15f,0x35343a,12);
            for(int i=0;i<7;i++) Stones.Lay(m,m.Rand(-.32f,.32f),.82f,m.Rand(-.22f,.22f),.15f,.13f,.14f,i%3==0?0xd9a441:0x94614a);
            for(int i=0;i<9;i++) Stones.Lay(m,m.Rand(-1.2f,1.5f),.07f,(i%2*2-1)*m.Rand(.75f,1.3f),.15f,.12f,.14f,0x94614a);
        }

        // One worn span of sandstone, thick at the feet.
        public static void Arch(Model m,float x,float z,float big=1)
        {
            m.offset=P(x,-.2f,z); m.rocky=true; var way=new V[11];
            for(int i=0;i<=10;i++) { double a=Math.PI*i/10; way[i]=P(-(float)Math.Cos(a)*.7f*big,4.3f*big*(float)Math.Pow(Math.Sin(a),.72)-(i%10==0?.5f:0),-(float)Math.Cos(a)*2.7f*big); }
            m.Tube(way,(t,u) =>
            {
                float foot=Math.Abs(t-.5f)*2,r=big*(.74f+.62f*foot*foot+.24f*(float)Math.Pow(foot,9)),slab=(float)Math.Round(t*13)*.7f;
                return r*(1+.13f*(Country.Drift(u*7,t*13,301)-.5f)*2+.07f*(RanchLand.Noise((int)(t*13),3,302)-.5f)+.05f*(float)Math.Sin(u*12.566f+slab)+.30f*(Stones.Depth(0,u*.55f,t*1.1f)-.6f));
            },40,84,(t,u) => Mix(0xb9613c,0xd08a55,.2f+.6f*RanchLand.Noise((int)(t*13),5,303)));
            m.rocky=false;
            for(int i=0;i<14;i++) { float s=m.Rand(.2f,.75f); Stones.Lay(m,m.Rand(-1.9f,1.9f),s*.32f+.1f,(i%2*2-1)*big*m.Rand(2.0f,3.5f),s,s*m.Rand(.6f,.9f),s*m.Rand(.7f,1),Mix(0xb0643f,0xcf8a55,m.Rand(0,1))); }
        }

        public static void Wheel(Model m,V at,V axle,float r)
        {
            axle=V.Normalize(axle);
            V a=V.Normalize(V.Cross(axle,Math.Abs(axle.Y)<.9f?V.UnitY:V.UnitX)),b=V.Cross(a,axle);
            V Rim(int i) => at+(a*(float)Math.Cos(i*Math.PI/7)+b*(float)Math.Sin(i*Math.PI/7))*r;
            for(int i=0;i<14;i++) m.Rod(Rim(i),Rim(i+1),.05f,.05f,Dark,6);
            for(int i=0;i<14;i+=2) if(i!=6) m.Rod(at,Rim(i),.032f,.026f,Bleached,5);
            m.Rod(at-axle*.1f,at+axle*.1f,.09f,.09f,Dark,9);
        }

        // Somebody's wagon that got no farther.
        public static void Wreck(Model m,float x,float z)
        {
            m.offset=P(x,0,z);
            m.Box(0,.52f,0,2.6f,.1f,1.2f,Bleached,0,14,-13);
            for(int s=-1;s<=1;s+=2) m.Box(s*.15f,.75f,s*.57f,2.5f,.34f,.07f,0x9b7a5a,0,14,-13);
            for(int i=0;i<3;i++)
            {
                float a=-.9f+i*.85f;
                for(int k=0;k<6;k++)
                {
                    if(i==2 && k>2) break;
                    double p=Math.PI*k/6,q=Math.PI*(k+1)/6;
                    m.Rod(P(a,.7f-.2f*a+.95f*(float)Math.Sin(p),-.58f*(float)Math.Cos(p)),P(a,.7f-.2f*a+.95f*(float)Math.Sin(q),-.58f*(float)Math.Cos(q)),.025f,.025f,Bleached,5);
                }
            }
            Wheel(m,P(-.85f,.6f,.85f),P(.2f,.15f,1),.58f);
            Wheel(m,P(-1.0f,.6f,-.6f),P(.25f,.1f,1),.58f);
            Wheel(m,P(1.75f,.1f,-1.0f),P(.1f,1,.14f),.5f);
            m.Rod(P(1.2f,.25f,.2f),P(2.9f,.08f,.75f),.05f,.04f,Bleached,7);
            for(int i=0;i<7;i++) Frontier.Grass(m,m.Rand(-1.4f,1.6f),m.Rand(-.9f,.9f),m.Rand(1.2f,2.1f),0x9a8d3f);
        }

        public static void Skull(Model m,float x,float z)
        {
            m.offset=P(x,0,z); m.round=true;
            m.Loft(0,new[]{(.16f,.12f,.12f,.1f),(.17f,0f,.14f,.12f),(.11f,-.2f,.08f,.075f),(.07f,-.36f,.07f,.05f)},0xf1e4c8,12);
            for(int s=-1;s<=1;s+=2)
            {
                m.Ball(s*.1f,.19f,-.06f,.035f,.035f,.045f,Dark);
                m.Rod(P(s*.1f,.22f,.08f),P(s*.33f,.26f,.06f),.045f,.032f,0xd9c7a2,8);
                m.Rod(P(s*.33f,.26f,.06f),P(s*.43f,.44f,-.02f),.032f,.006f,0xb39b77,8);
            }
            m.round=false;
        }
    }
}
