using System;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // The places out in the country. Each model stands around its own middle, on level ground.
    // Solids lists what you can't walk through, in the same coordinates.
    public static class Landmarks
    {
        const int Timber=0x74482f,Pine=0xb27a4a,Grey=0x9b8a78,Dark=0x3d2a27,Canvas=0xf0dcb4,Iron=0x4a4a50,Adobe=0xc68c5c,AdobeDark=0xa87048,
            Stone=0x9a8a7c,StoneDark=0x786c6a,Brass=0xe0a63f,Red=0x9c3a2c;

        public static Country.Block[] Solids(int site) => site switch {
            Country.Arch => new Country.Block[]{new(-4,-1,1.7f,-1,6.8f,Country.Stuff.Stone),new(4,1,1.7f,-1,6.8f,Country.Stuff.Stone)},
            Country.Homestead => new Country.Block[]{new(0,2.6f,3.1f,.25f,1.5f),new(-3,.4f,.25f,2.4f,1.5f),new(3.2f,.6f,.75f,.95f,3.9f,Country.Stuff.Stone),new(3,2.0f,.25f,.6f,1.2f),new(-2.1f,-2.4f,1.0f,.25f,0.65f),
                new(-5.6f,-2.2f,1.0f,-1,0.6f),new(5.2f,-3.4f,.9f,.5f,0.6f)},
            Country.Station => new Country.Block[]{new(0,4.3f,2.9f,.25f,2.7f),new(-2.8f,3.2f,.2f,1.2f,2.6f),new(2.8f,3.2f,.2f,1.2f,2.6f),new(0,3.85f,1.5f,.35f,1.9f),new(-2.75f,1,.18f,-1,2.5f),new(2.75f,1,.18f,-1,2.5f),
                new(-4.8f,.2f,.6f,1.2f,0.6f),new(3.7f,1.5f,.42f,-1,0.9f),new(0,-3.2f,.98f,.2f,1f,Country.Stuff.Open)},
            Country.Camp => new Country.Block[]{new(-2.6f,1.6f,1.35f,1.6f,1.6f),new(0,0,.62f,-1,0.3f,Country.Stuff.Stone),new(2.2f,2.2f,.6f,.45f,0.7f),new(1.7f,-.9f,1.0f,.25f,0.4f)},
            Country.Mine => new Country.Block[]{new(1.2f,.2f,1.6f,1.9f,2.4f),new(-2.1f,0,.55f,.42f,0.9f),new(-1.4f,2.9f,.75f,.5f,1.25f)},
            Country.Lookout => new Country.Block[]{new(0,0,.72f,-1,1.5f,Country.Stuff.Stone),new(-1.9f,1.5f,.34f,-1,3.8f,Country.Stuff.Stone)},
            Country.Spring => new Country.Block[]{new(-1.2f,-4.1f,.42f,-1,0.42f,Country.Stuff.Stone),new(6.7f,1.2f,.7f,-1,1f,Country.Stuff.Stone),new(-5.9f,1.7f,.6f,-1,0.9f,Country.Stuff.Stone)},
            Country.Mission => new Country.Block[]{new(-3.1f,.1f,.42f,4.2f,3.1f,Country.Stuff.Stone),new(3.1f,.1f,.42f,4.2f,3.3f,Country.Stuff.Stone),new(0,4.1f,3.5f,.42f,3.3f,Country.Stuff.Stone),new(-2.15f,-4,1.3f,.45f,4.6f,Country.Stuff.Stone),new(2.15f,-4,1.3f,.45f,4.6f,Country.Stuff.Stone),new(0,3.0f,.85f,.4f,1.1f,Country.Stuff.Stone),new(5.6f,-2.6f,.9f,-1,4.5f,Country.Stuff.Stone)},
            Country.BootHill => new Country.Block[]{new(-3.6f,3.4f,.34f,-1,2.6f),new(-1.3f,-4.6f,.16f,-1,2.5f),new(1.3f,-4.6f,.16f,-1,2.5f),new(-3.8f,-4.6f,2.3f,.12f,0.9f,Country.Stuff.Open),new(3.8f,-4.6f,2.3f,.12f,0.9f,Country.Stuff.Open),
                new(-3,.2f,.36f,.16f,1.1f,Country.Stuff.Stone),new(0,.2f,.36f,.16f,1.1f,Country.Stuff.Stone),new(3,.2f,.36f,.16f,1.1f,Country.Stuff.Stone),new(-1.6f,2.8f,.36f,.16f,1f,Country.Stuff.Stone),new(1.5f,2.8f,.36f,.16f,1.1f,Country.Stuff.Stone)},
            Country.Coach => new Country.Block[]{new(0,0,1.45f,1.0f,1.4f),new(2.5f,-.8f,.5f,.4f,0.5f)},
            _ => Array.Empty<Country.Block>()};

        // Where to stand to use a place, measured from its middle.
        public static (float x,float z) Spot(int site) => site switch {
            Country.Arch=>(0,0),Country.Homestead=>(1.9f,.6f),Country.Station=>(0,2.9f),Country.Camp=>(3.6f,.4f),Country.Mine=>(-2.1f,-1.1f),Country.Lookout=>(0,-1.2f),
            Country.Spring=>(0,-3.2f),Country.Mission=>(0,2.1f),Country.BootHill=>(0,-.6f),Country.Coach=>(2.5f,-1.8f),_=>(0,0)};

        public static Model Build(int site)
        {
            var m=new Model();
            switch(site)
            {
                case Country.Arch:
                    Outskirts.Arch(m,0,0,1.5f);
                    // Turned to stand across the way in.
                    for(int i=0;i<m.points.Count;i++)
                    {
                        V p=m.points[i],n=m.normals[i];
                        m.points[i]=P(p.Z,p.Y,p.X); m.normals[i]=P(n.Z,n.Y,n.X);
                    }
                    break;
                case Country.Bridge: Bridge(m); break;
                case Country.Homestead: Homestead(m); break;
                case Country.Station: Station(m); break;
                case Country.Camp: Camp(m); break;
                case Country.Mine: Outskirts.Mine(m,0,0); m.offset=default; Tools(m,-1.4f,2.9f); break;
                case Country.Lookout: Lookout(m); break;
                case Country.Spring: Spring(m); break;
                case Country.Mission: Mission(m); break;
                case Country.BootHill: BootHill(m); break;
                case Country.Coach: Coach(m); break;
            }
            m.offset=default;
            return m;
        }

        static void Bridge(Model m)
        {
            float deck=Country.DeckLength,half=Country.DeckWidth;
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(0,.02f,s*1.05f,deck*2-2.4f,.26f,.26f,Dark);
                foreach(float x in new[]{-2.6f,2.6f}) m.Rod(P(x,-.9f,s*1.2f),P(x,.3f,s*1.2f),.16f,.15f,Timber,9);
                for(int i=-2;i<=2;i++)
                {
                    float x=i*2.4f,y=Country.DeckHeight(x);
                    m.Box(x,y+.45f,s*half,.16f,1.05f,.16f,Timber,0,i*3);
                    if(i<2) m.Rod(P(x-.15f,y+.88f,s*half),P(x+2.55f,Country.DeckHeight(x+2.4f)+.88f,s*half),.065f,.06f,Pine,8);
                }
            }
            int n=(int)(deck*2/.36f);
            for(int i=0;i<=n;i++)
            {
                float x=-deck+i*.36f,y=Country.DeckHeight(x),tilt=(Country.DeckHeight(x+.1f)-Country.DeckHeight(x-.1f))/.2f*57;
                m.Box(x,y,0,.335f,.09f,half*2+m.Rand(.1f,.34f),i%3==0?0x9b6a42:i%3==1?0xa9784c:0x8d5f3c,0,m.Rand(-1.6f,1.6f),tilt);
            }
            foreach(int s in new[]{-1,1}) for(int i=0;i<9;i++) m.Rock(s*m.Rand(2.0f,3.4f),-.18f,m.Rand(-2.6f,2.6f),m.Rand(.2f,.5f),m.Rand(.2f,.4f),m.Rand(.2f,.45f),i%2==0?Stone:StoneDark,7);
        }

        // Round logs with squared ends, missing more of them the farther up you look.
        static void Logs(Model m,V a,V b,int rows,float ruin)
        {
            for(int i=0;i<rows;i++)
            {
                float y=.16f+i*.29f,cut=ruin*i*.12f;
                V end=a+(b-a)*(1-Math.Min(.8f,cut*m.Rand(.7f,1.2f)));
                m.Rod(a+P(0,y,0),end+P(0,y,0),.155f,.14f,i%2==0?Grey:0x86705e,9);
            }
        }

        static void Homestead(Model m)
        {
            Logs(m,P(-3.1f,0,2.6f),P(3.1f,0,2.6f),7,.4f); Logs(m,P(-3,0,2.7f),P(-3,0,-2),7,.7f);
            Logs(m,P(3,0,2.7f),P(3,0,1.4f),6,.2f); Logs(m,P(-3.1f,0,-2.4f),P(-1.1f,0,-2.4f),3,.5f);
            for(int i=0;i<9;i++) m.Box(-1.2f+i*.45f,.02f,.4f+.1f*(i%2),.4f,.04f,3.6f,i%2==0?0x8d6f58:0x79604d,0,m.Rand(-2,2));
            // The chimney is all that stands to its full height.
            for(int j=0;j<13;j++) for(int i=0;i<4;i++)
            {
                float y=.16f+j*.31f,w=j<4?.72f:.5f;
                if(j<3 && i==0) continue;
                float a=i*1.57f;
                m.Rock(3.3f+(float)Math.Round(Math.Cos(a))*w*.75f+m.Rand(-.05f,.05f),y,.6f+(float)Math.Round(Math.Sin(a))*w*.8f+m.Rand(-.05f,.05f),w*.62f,.2f,w*.66f,Mix(StoneDark,0xb09c88,m.Rand(0,1)),7);
            }
            m.Box(3.35f,2,.6f,.75f,3.9f,.8f,0x7a6c62); m.Box(2.72f,.5f,.6f,.3f,.9f,.85f,0x1d1518); m.Box(2.68f,1.05f,.6f,.32f,.16f,1.3f,StoneDark);
            foreach(var (x,z,turn) in new[]{(-1.2f,.6f,24f),(.4f,1.2f,-31f),(1.0f,-.9f,68f)}) m.Box(x,.42f,z,3.0f,.17f,.17f,Grey,0,turn,14);
            m.Box(-.4f,.38f,1.5f,.9f,.06f,.5f,Timber,0,12); foreach(int s in new[]{-1,1}) m.Box(-.4f+s*.36f,.18f,1.5f,.07f,.36f,.4f,Timber,0,12);
            // The old well, and a plough left in the weeds.
            for(int i=0;i<16;i++) m.Rock(-5.6f+.8f*(float)Math.Cos(i*.785f),.18f+.28f*(i/8),-2.2f+.8f*(float)Math.Sin(i*.785f+i/8*.4f),.32f,.2f,.28f,i%2==0?Stone:StoneDark,7);
            m.Post(-5.6f,-2.2f,.02f,.05f,.62f,0x1d1518,14);
            m.Rod(P(4.6f,.15f,-3.4f),P(6.1f,.62f,-3.15f),.05f,.04f,Grey,7); m.Rod(P(4.6f,.15f,-3.4f),P(6.1f,.66f,-3.65f),.05f,.04f,Grey,7);
            m.Box(4.5f,.14f,-3.4f,.55f,.3f,.05f,0x6e5a50,0,0,28); m.Rod(P(3.9f,.2f,-3.3f),P(3.9f,.2f,-3.42f),.2f,.2f,Iron,12);
            for(int i=0;i<5;i++) { float x=-6.4f+i*1.9f; m.Rod(P(x,-.05f,-5.2f),P(x+m.Rand(-.2f,.2f),.85f,-5.2f+m.Rand(-.2f,.2f)),.08f,.065f,Grey,8); if(i%2==0) m.Rod(P(x,.6f,-5.2f),P(x+1.9f,i==2?.1f:.55f,-5.2f),.05f,.045f,Grey,7); }
            for(int i=0;i<26;i++) Frontier.Grass(m,m.Rand(-6,6),m.Rand(-5.4f,4.4f),m.Rand(1,2.2f),0x8f8a3c);
        }

        static void Station(Model m)
        {
            m.Box(0,1.35f,4.3f,5.8f,2.7f,.16f,Timber); foreach(int s in new[]{-1,1}) { m.Box(s*2.8f,1.3f,3.2f,.16f,2.6f,2.3f,0x7d4f34); m.Rod(P(s*2.75f,0,1),P(s*2.75f,2.5f,1),.1f,.09f,Pine,9); }
            for(int i=0;i<13;i++) m.Box(-3+i*.5f,1.35f,4.2f,.05f,2.6f,.06f,Dark);
            m.Box(0,2.72f,2.55f,6.4f,.1f,4.2f,0x8b5a3b,-9); for(int i=0;i<8;i++) m.Box(-2.8f+i*.8f,2.8f,2.55f,.12f,.06f,4.2f,Dark,-9);
            m.Box(0,.03f,2.6f,5.6f,.06f,3.3f,0xa9784c);
            m.Box(0,.46f,3.85f,3,.08f,.5f,Pine); foreach(int s in new[]{-1,1}) m.Box(s*1.3f,.24f,3.85f,.1f,.44f,.42f,Timber);
            // Shelf, tins and a lamp for anybody caught out late.
            m.Box(0,1.6f,4.08f,3,.06f,.3f,Pine);
            for(int i=0;i<6;i++) m.Post(-1.2f+i*.32f,4.06f,1.63f,.2f+.05f*(i%2),.085f,i%3==0?Red:i%3==1?Brass:0x5e7d78,10);
            m.Post(1.15f,4.05f,1.63f,.06f,.11f,Iron,10); m.Post(1.15f,4.05f,1.69f,.2f,.075f,0xffda82,10); m.Post(1.15f,4.05f,1.89f,.05f,.1f,Iron,10);
            m.Box(0,3.0f,.45f,3.1f,.56f,.09f,Dark); m.Box(0,3.0f,.4f,2.95f,.44f,.06f,Pine);
            for(int i=0;i<3;i++) m.Box(-.85f+i*.85f,3.0f,.36f,.6f,.07f,.03f,Dark);
            // Trough, barrel and hitching rail.
            foreach(int s in new[]{-1,1}) { m.Box(-4.8f+s*.42f,.42f,.2f,.1f,.5f,2.2f,Timber); m.Box(-4.8f,.42f,.2f+s*1.05f,.9f,.5f,.1f,Timber); }
            foreach(int s in new[]{-1,1}) m.Box(-4.8f,.09f,.2f+s*.75f,1.0f,.22f,.18f,Dark);
            m.Box(-4.8f,.22f,.2f,.8f,.12f,2.1f,Timber); m.Box(-4.8f,.56f,.2f,.76f,.04f,2.0f,0x3f8a90);
            m.Post(3.7f,1.5f,0,.45f,.32f,0x8d5f3c,14,1.12f); m.Post(3.7f,1.5f,.45f,.45f,.36f,0x8d5f3c,14,.89f); foreach(float y in new[]{.14f,.44f,.72f}) m.Post(3.7f,1.5f,y,.06f,.37f,Iron,14);
            HorseModels.Rail(m,0,-3.2f);
        }

        static void Camp(Model m)
        {
            // A canvas wedge tent with the near flap tied back.
            m.offset=P(-2.6f,0,1.6f);
            foreach(int s in new[]{-1,1})
            {
                m.Quad(P(0,1.75f,-1.5f),P(s*1.25f,.03f,-1.5f),P(s*1.25f,.03f,1.5f),P(0,1.75f,1.5f),s<0?Canvas:0xe2caa0);
                m.Rod(P(0,0,s*1.5f),P(0,1.85f,s*1.5f),.045f,.04f,Timber,7);
                for(int i=-1;i<=1;i++) m.Rod(P(s*1.22f,.05f,i*1.4f),P(s*1.6f,-.03f,i*1.45f),.012f,.012f,Dark,5);
            }
            m.Tri(P(0,1.72f,1.48f),P(-1.2f,.03f,1.48f),P(1.2f,.03f,1.48f),0xd8bd90); m.Tri(P(0,1.72f,-1.5f),P(-1.22f,.03f,-1.5f),P(-.75f,.03f,-1.62f),0xe8d2a6); m.Tri(P(0,1.72f,-1.5f),P(1.22f,.03f,-1.5f),P(.75f,.03f,-1.62f),0xe8d2a6);
            m.Box(0,.08f,.2f,.7f,.12f,1.9f,Red); m.Box(0,.17f,.95f,.6f,.12f,.35f,Canvas);
            m.offset=default;
            for(int i=0;i<10;i++) m.Rock(.5f*(float)Math.Cos(i*.628f),.08f,.5f*(float)Math.Sin(i*.628f),.15f,.13f,.14f,i%2==0?Stone:StoneDark,7);
            for(int i=0;i<4;i++) m.Rod(P(.3f*(float)Math.Cos(i*1.57f),.05f,.3f*(float)Math.Sin(i*1.57f)),P(-.06f*(float)Math.Cos(i*1.57f),.26f,-.06f*(float)Math.Sin(i*1.57f)),.05f,.04f,0x2b1d1a,7);
            // A pot hung from three poles.
            for(int i=0;i<3;i++) m.Rod(P(.72f*(float)Math.Cos(i*2.09f+.5f),0,.72f*(float)Math.Sin(i*2.09f+.5f)),P(0,1.35f,0),.03f,.026f,Timber,6);
            m.Rod(P(0,1.3f,0),P(0,.8f,0),.01f,.01f,Iron,5); m.Post(0,0,.52f,.24f,.15f,Iron,12,1.15f);
            m.Rod(P(.75f,.22f,-.9f),P(2.65f,.24f,-.9f),.22f,.2f,Timber,10);
            m.Box(2.2f,.25f,2.2f,.8f,.5f,.6f,Pine); m.Box(2.35f,.62f,2.2f,.5f,.24f,.45f,Timber,0,16); Tools(m,2.2f,3.1f);
            // Gold pan, bright from use.
            m.Post(3.2f,-.5f,0,.09f,.17f,0xa9b4b6,16,1.5f); m.Post(3.2f,-.5f,.07f,.02f,.2f,0x7d8a8c,16);
            m.Rod(P(-.9f,0,-2.6f),P(-.9f,1.7f,-2.6f),.05f,.045f,Timber,7); m.Rod(P(-.9f,1.6f,-2.6f),P(-3.4f,1.5f,-2.4f),.012f,.012f,Dark,5); m.Rod(P(-3.4f,0,-2.4f),P(-3.4f,1.6f,-2.4f),.05f,.045f,Timber,7);
            m.Box(-1.9f,1.2f,-2.5f,.5f,.65f,.03f,Red); m.Box(-2.7f,1.22f,-2.45f,.42f,.6f,.03f,0x5e7d9a);
        }

        // Pick and shovel leaning on a crate.
        static void Tools(Model m,float x,float z)
        {
            m.Box(x,.28f,z,1.1f,.56f,.6f,Pine); for(int i=-1;i<=1;i++) m.Box(x+i*.36f,.28f,z-.31f,.08f,.5f,.03f,Timber);
            m.Rod(P(x-.3f,.02f,z-.75f),P(x-.2f,1.2f,z-.33f),.03f,.03f,0xb2713f,7); m.Box(x-.2f,1.18f,z-.34f,.62f,.06f,.07f,Iron,0,0,4);
            m.Rod(P(x+.25f,.18f,z-.7f),P(x+.3f,1.3f,z-.33f),.026f,.026f,0xb2713f,7); m.Box(x+.24f,.14f,z-.72f,.22f,.32f,.04f,Iron,-18);
        }

        static void Lookout(Model m)
        {
            for(int i=0;i<34;i++)
            {
                float t=i/34f,a=i*2.4f,r=.62f*(1-t);
                m.Rock(r*(float)Math.Cos(a),.12f+1.15f*t,r*(float)Math.Sin(a),.27f-.1f*t,.14f,.24f-.09f*t,Mix(StoneDark,0xc0ac95,m.Rand(0,1)),7);
            }
            m.Rod(P(0,1,0),P(.05f,2.6f,0),.04f,.03f,Timber,7); m.Quad(P(.05f,2.55f,0),P(.95f,2.42f,.12f),P(.9f,2.02f,.1f),P(.05f,2.1f,0),Red);
            Outskirts.Pine(m,-1.9f,1.5f,1.25f);
            m.Rod(P(1.2f,.2f,1.5f),P(2.9f,.22f,.9f),.2f,.18f,Timber,10);
        }

        static void Spring(Model m)
        {
            foreach(var p in Country.Pools)
            {
                int n=(int)(p.r*8.5f);
                for(int i=0;i<n;i++)
                {
                    float a=i*6.283f/n+m.Rand(-.06f,.06f),r=p.r+m.Rand(.22f,.42f);
                    m.Rock(p.x+r*(float)Math.Cos(a),.05f,p.z+r*(float)Math.Sin(a),m.Rand(.2f,.42f),m.Rand(.14f,.3f),m.Rand(.18f,.36f),Mix(0xe8dcc0,0xb98a5c,m.Rand(0,1)),7);
                }
            }
            m.Rock(6.7f,.3f,1.2f,.75f,.75f,.6f,0xb09a80,9); m.Rock(-5.9f,.3f,1.7f,.65f,.62f,.6f,0xa08b74,9);
            // Somebody hauled a washtub and a bench up here.
            m.Post(-1.2f,-4.1f,0,.42f,.36f,0x8d5f3c,14,1.15f); foreach(float y in new[]{.08f,.3f}) m.Post(-1.2f,-4.1f,y,.05f,.41f,Iron,14); m.Post(-1.2f,-4.1f,.4f,.02f,.37f,0x4fb0a0,14);
            m.Box(1.4f,.36f,-4.3f,1.5f,.08f,.36f,Pine,0,8); foreach(int s in new[]{-1,1}) m.Box(1.4f+s*.6f,.18f,-4.3f-s*.08f,.1f,.34f,.3f,Timber,0,8);
            m.Box(1.6f,.43f,-4.3f,.5f,.05f,.32f,0xe9e2d0,0,14);
            for(int i=0;i<14;i++) Frontier.Grass(m,m.Rand(-6,6),i%2==0?m.Rand(-4.6f,-3.4f):m.Rand(5.2f,6.4f),m.Rand(1.2f,2.4f),0x6f8a3c);
        }

        static void Mission(Model m)
        {
            // Mud brick, slumped where the roof let the rain in.
            void Wall(float x,float z,float w,float d,float h)
            {
                m.Box(x,h/2,z,w,h,d,Adobe); m.Box(x,.22f,z,w+.12f,.44f,d+.12f,AdobeDark);
                for(int i=0;i<4;i++) m.Rock(x+m.Rand(-.5f,.5f)*w,h,z+m.Rand(-.5f,.5f)*d,m.Rand(.2f,.42f),m.Rand(.1f,.26f),m.Rand(.2f,.4f),Adobe,7);
            }
            foreach(int s in new[]{-1,1}) for(int i=0;i<4;i++) Wall(s*3.1f,-2.9f+i*2.1f,.75f,2.12f,(s<0?new[]{3.3f,2.9f,1.7f,2.8f}:new[]{3.2f,1.2f,2.2f,3f})[i]);
            Wall(-1.55f,4.1f,3.1f,.75f,3.2f); Wall(1.55f,4.1f,3.1f,.75f,3.0f);
            foreach(int s in new[]{-1,1}) Wall(s*2.15f,-4,2.5f,.8f,3.5f);
            m.Box(0,3.0f,-4,1.9f,1.15f,.8f,Adobe); m.Box(0,2.42f,-4,1.95f,.16f,.95f,Timber);
            // Bell gable.
            foreach(int s in new[]{-1,1}) m.Box(s*.72f,4.35f,-4,.5f,1.7f,.72f,Adobe);
            m.Box(0,5.3f,-4,2.1f,.36f,.78f,Adobe); m.Box(0,5.6f,-4,1.2f,.3f,.7f,Adobe);
            m.Rod(P(-.55f,4.98f,-4),P(.55f,4.98f,-4),.05f,.05f,Timber,7);
            m.Post(0,-4,4.72f,.24f,.045f,Iron,8); m.Post(0,-4,4.38f,.12f,.34f,Brass,16,.86f); m.Post(0,-4,4.5f,.3f,.28f,Brass,16,.6f); m.Post(0,-4,4.24f,.16f,.05f,Iron,8);
            m.Box(0,6.2f,-4,.1f,.95f,.1f,Timber); m.Box(0,6.35f,-4,.52f,.1f,.1f,Timber);
            // Roof beams that are left, and one that is not.
            foreach(float z in new[]{-2.6f,-.9f,3.1f}) m.Rod(P(-3.7f,2.95f,z),P(3.7f,3.0f,z),.13f,.12f,Timber,9);
            m.Rod(P(-2.4f,2.0f,1.2f),P(1.7f,.14f,.4f),.13f,.12f,Timber,9);
            m.Box(0,.45f,3.0f,1.6f,.9f,.7f,AdobeDark); m.Box(0,.93f,3.0f,1.8f,.09f,.85f,Timber);
            foreach(int s in new[]{-1,1}) { m.Post(s*.55f,3.0f,.97f,.22f,.045f,0xefe2c4,8); m.Post(s*1.5f,.6f-s*.8f,.0f,.02f,.02f,Timber,5); m.Box(s*1.55f,.3f,-1.6f,1.5f,.08f,.36f,Timber,0,s*7); m.Box(s*1.55f,.14f,-1.6f,1.1f,.28f,.08f,Timber,0,s*7); }
            // The old tree in the yard.
            Frontier.Tree(m,5.6f,-2.6f,1.7f,.9f);
            for(int i=0;i<16;i++) Frontier.Grass(m,m.Rand(-6,6),i%2==0?m.Rand(4.9f,6.5f):m.Rand(-6.5f,-4.9f),m.Rand(1,2),0x8f8a3c);
        }

        static void BootHill(Model m)
        {
            void Mound(float x,float z) { m.Rock(x,.02f,z-.95f,.42f,.2f,.95f,0xb98552,9); for(int i=0;i<5;i++) m.Rock(x+m.Rand(-.45f,.45f),.08f,z-m.Rand(.2f,1.8f),.12f,.09f,.11f,Stone,6); }
            foreach(var (x,z,kind) in new[]{(-3f,.2f,0),(0f,.2f,1),(3f,.2f,0),(-1.6f,2.8f,2),(1.5f,2.8f,0)})
            {
                Mound(x,z);
                if(kind==1) { m.Box(x,.45f,z,.62f,.9f,.16f,Stone); m.Rod(P(x,.9f,z-.08f),P(x,.9f,z+.08f),.31f,.31f,Stone,14); m.Box(x,.62f,z-.09f,.4f,.05f,.02f,StoneDark); m.Box(x,.5f,z-.09f,.3f,.04f,.02f,StoneDark); }
                else if(kind==2) { m.Box(x,.5f,z,.55f,1f,.07f,Grey,0,0,5); m.Box(x,.7f,z-.045f,.36f,.045f,.02f,Dark,0,0,5); m.Box(x,.58f,z-.045f,.28f,.04f,.02f,Dark,0,0,5); }
                else { float lean=m.Rand(-7,7); m.Box(x,.6f,z,.11f,1.25f,.09f,Grey,0,0,lean); m.Box(x,.88f,z-.02f,.66f,.11f,.08f,Grey,0,0,lean); }
            }
            foreach(int s in new[]{-1,1})
            {
                m.Rod(P(s*1.3f,0,-4.6f),P(s*1.3f,2.5f,-4.6f),.1f,.09f,Timber,9);
                for(int i=0;i<13;i++) m.Box(s*(1.62f+i*.36f),.4f,-4.6f,.13f,.82f+.06f*(i%2),.045f,Grey,0,0,m.Rand(-4,4));
                foreach(float y in new[]{.25f,.6f}) m.Box(s*3.8f,y,-4.56f,4.6f,.07f,.04f,Grey);
            }
            foreach(int s in new[]{-1,1}) m.Post(s*.6f,-4.6f,2.24f,.16f,.018f,Dark,6);
            m.Box(0,2.45f,-4.6f,3.3f,.2f,.2f,Timber); m.Box(0,2.08f,-4.6f,1.7f,.42f,.08f,Grey); m.Box(0,2.08f,-4.65f,1.2f,.07f,.03f,Dark);
            Outskirts.Snag(m,-3.6f,3.4f,1.7f);
            for(int i=0;i<20;i++) Frontier.Grass(m,m.Rand(-5.5f,5.5f),m.Rand(-4.2f,5.4f),m.Rand(.8f,1.7f),0x9a8d3f);
        }

        static void Coach(Model m)
        {
            // On its side with two wheels in the air.
            const float roll=82;
            var turn=System.Numerics.Quaternion.CreateFromAxisAngle(V.UnitX,roll*.0174533f);
            V At(float x,float y,float z) => V.Transform(P(x,y-.95f,z),turn)+P(0,.60f,0);
            void Part(float x,float y,float z,float w,float h,float d,int color) { V p=At(x,y,z); m.Box(p.X,p.Y,p.Z,w,h,d,color,roll); }
            Part(0,1.1f,0,2.1f,1.15f,1.25f,Red); Part(0,1.72f,0,2.35f,.09f,1.45f,Dark); Part(0,.5f,0,2.3f,.1f,1.2f,Dark);
            foreach(int s in new[]{-1,1}) foreach(int f in new[]{-1,0,1}) { Part(f*.62f,1.32f,s*.635f,.42f,.5f,.03f,0x1d1518); Part(f*.62f,.82f,s*.635f,.46f,.34f,.03f,Brass); }
            Part(1.5f,.95f,0,.7f,.1f,1.2f,Timber); Part(-1.35f,.85f,0,.6f,.08f,1.1f,Timber);
            foreach(float x in new[]{-.95f,1.05f}) m.Rod(At(x,.42f,-.86f),At(x,.42f,.86f),.06f,.06f,Timber,8);
            foreach(var (x,s,r) in new[]{(-.95f,1,.62f),(-.95f,-1,.62f),(1.05f,1,.48f)}) { V at=At(x,.42f,s*.82f); Outskirts.Wheel(m,at,V.Transform(V.UnitZ,turn),r); }
            Outskirts.Wheel(m,P(-2.9f,.08f,-1.5f),P(.1f,1,.12f),.48f);
            m.Rod(P(1.7f,.35f,.2f),P(4.1f,.03f,.9f),.05f,.04f,Timber,7);
            // Trunks thrown clear, and the strongbox.
            m.Box(2.5f,.25f,-.8f,.85f,.48f,.55f,0x5a4a42,0,14); foreach(float o in new[]{-.27f,.27f}) m.Box(2.5f+o,.25f,-.8f-o*.24f,.07f,.51f,.58f,Iron,0,14); m.Box(2.42f,.3f,-1.09f,.14f,.16f,.05f,Brass,0,14);
            m.Box(-1.7f,.2f,-1.9f,.9f,.4f,.5f,0x8d5f3c,0,-32); m.Box(-2.1f,.09f,.9f,.5f,.06f,.7f,0xe2caa0,0,20); m.Box(.4f,.03f,-2.2f,.6f,.05f,.4f,0x5e7d9a,0,50);
            for(int i=0;i<9;i++) Frontier.Grass(m,m.Rand(-2.6f,3.2f),i%2==0?1.3f:-1.5f,m.Rand(1,1.8f),0x9a8d3f);
        }

        public static Model Pronghorn(bool horns)
        {
            const int tan=0xc98a4e,white=0xf6ead2;
            var m=new Model{round=true};
            m.Loft(0,new[]{(.80f,-.52f,.13f,.17f),(.82f,-.34f,.19f,.23f),(.80f,0f,.20f,.23f),(.84f,.34f,.19f,.21f),(.84f,.54f,.10f,.13f)},tan,14);
            m.Loft(0,new[]{(.70f,-.30f,.16f,.15f),(.68f,0f,.175f,.155f),(.72f,.28f,.15f,.14f)},white,12);
            m.Ball(0,.90f,.53f,.13f,.15f,.09f,white); m.Ball(0,1.0f,.60f,.04f,.06f,.05f,0x6b4a38);
            m.Rod(P(0,.86f,-.46f),P(0,1.24f,-.70f),.115f,.075f,tan,12); m.Rod(P(0,.92f,-.56f),P(0,1.06f,-.665f),.107f,.098f,white,12);
            m.Loft(0,new[]{(1.30f,-.62f,.07f,.08f),(1.30f,-.74f,.085f,.095f),(1.24f,-.90f,.055f,.06f),(1.215f,-.99f,.042f,.042f)},tan,12);
            m.Ball(0,1.22f,-1.01f,.034f,.03f,.03f,0x33241f);
            for(int s=-1;s<=1;s+=2)
            {
                m.Ball(s*.08f,1.30f,-.77f,.018f,.024f,.024f,0x33241f); m.Rod(P(s*.06f,1.36f,-.66f),P(s*.15f,1.47f,-.62f),.032f,.008f,tan,8);
                if(!horns) continue;
                m.Rod(P(s*.045f,1.37f,-.72f),P(s*.085f,1.58f,-.74f),.024f,.018f,0x3d2a27,8); m.Rod(P(s*.085f,1.58f,-.74f),P(s*.06f,1.68f,-.66f),.018f,.005f,0x3d2a27,8);
                m.Rod(P(s*.075f,1.51f,-.74f),P(s*.09f,1.55f,-.83f),.014f,.005f,0x3d2a27,6);
            }
            return m;
        }
        public static Model PronghornLeg()
        {
            var m=new Model{round=true};
            m.Rod(P(0,.08f,0),P(0,-.26f,.015f),.062f,.032f,0xc98a4e,10); m.Rod(P(0,-.26f,.015f),P(0,-.60f,0),.032f,.022f,0xe9d6b4,9); m.Rod(P(0,-.60f,0),P(0,-.66f,-.012f),.028f,.032f,0x33241f,8);
            return m;
        }

        public static Model Prospector() => Figures.Whole(Figures.Gus);
    }
}
