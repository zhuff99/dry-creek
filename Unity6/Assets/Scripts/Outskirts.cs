using System;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // The country around the ranch, drawn but never walked on. Woods to the west, red rock to the east,
    // open grass to the south and groves along the far bank of the creek.
    public static class Outskirts
    {
        const int Bark=0x6b4a38, Bleached=0xb9a68c, Timber=0x74482f, Dark=0x3d2a27, Sand=0xdba161, NorthSand=0xe5ac66,
            Sandstone=0xb9613c;

        // x, z, radius, height. Nothing close to the fence is tall enough to swallow the camera.
        public static readonly (float x,float z,float r,float h)[] Buttes={
            (42.5f,-10,4,7),(51,-23,6.5f,8),(39,-19.5f,1.25f,6),(44,-35,3.4f,4.4f),(60,-9,6,11),(46,20,4.4f,7),(62,29,9,12),(39.5f,25,1.7f,3.6f),
            (-22,54,10,8.5f),(5,66,14,13),(28,48,6,6.4f),(35,61,2.7f,11),(-45,52,9,7.5f),(-62,38,8,11),(13,43,2.6f,3.1f),
            (-64,-13,9,9),(-60,-38,7,6),(-66,19,6,8),(-31,-76,12,7),(9,-84,14,8),(42,-68,8,7),(24,-63,3,3.6f)};

        static float Ease(float a,float b,float t)
        {
            t=Math.Max(0,Math.Min(1,(t-a)/(b-a)));
            return t*t*(3-2*t);
        }

        static float Drift(float x,float z,int seed)
        {
            int cx=(int)Math.Floor(x),cz=(int)Math.Floor(z);
            float fx=Ease(0,1,x-cx),fz=Ease(0,1,z-cz);
            float Mixed(int row) => RanchLand.Noise(cx,row,seed)*(1-fx)+RanchLand.Noise(cx+1,row,seed)*fx;
            return Mixed(cz)*(1-fz)+Mixed(cz+1)*fz;
        }

        // Distance beyond the fences and the creek.
        static float Beyond(float x,float z)
        {
            float a=Math.Max(0,Math.Abs(x)-32.5f),b=z>0?Math.Max(0,z-13.6f):Math.Max(0,-38-z);
            return (float)Math.Sqrt(a*a+b*b);
        }

        // Rolling ground. It sits just under the level ranch and climbs away from it, leaving the creek and the road open.
        public static float Rise(float x,float z)
        {
            float d=Beyond(x,z);
            float open=Ease(3.1f,9,Math.Abs(z-10.5f))*Ease(2.3f,7,Math.Abs(z));
            float roll=.12f+2.5f*Drift(x*.075f,z*.075f,51)+.8f*Drift(x*.21f+9,z*.21f,52);
            return -.05f+Ease(0,15,d)*open*roll+Math.Max(0,d-24)*.075f*open;
        }

        public static Model Land()
        {
            var m=new Model();
            const float cell=2.5f;
            V Point(int i,int j) { float x=-95+i*cell,z=-95+j*cell; return P(x,Rise(x,z),z); }
            V Up(V p) => V.Normalize(P(Rise(p.X-.6f,p.Z)-Rise(p.X+.6f,p.Z),1.2f,Rise(p.X,p.Z-.6f)-Rise(p.X,p.Z+.6f)));
            for(int j=0;j<76;j++)
            for(int i=0;i<76;i++)
            {
                V a=Point(i,j),b=Point(i,j+1),c=Point(i+1,j+1),d=Point(i+1,j);
                if(Math.Max(Math.Max(a.Y,b.Y),Math.Max(c.Y,d.Y))<=0) continue;
                int tone=a.Z>10?NorthSand:Sand;
                m.Land(a,b,c,Up(a),Up(b),Up(c),tone);
                m.Land(a,c,d,Up(a),Up(c),Up(d),tone);
            }
            return m;
        }

        public static readonly string[] Sides={"West woods","East red rock","South grassland","North bank"};
        static int Side(float x,float z)
        {
            // Ragged borders, so one kind of country runs into the next.
            float wander=(Drift(x*.13f,z*.13f,61)-.5f)*14;
            if(x>32+Math.Max(0,wander) && z>-60) return 1;
            if(x<-32-Math.Max(0,-wander) && z>-60) return 0;
            return z>8?3:2;
        }

        public static Model Growth(int side)
        {
            var m=new Model();
            for(int j=0;j<50;j++)
            for(int i=0;i<50;i++)
            {
                float Roll(int seed) => RanchLand.Noise(i+400,j+400,seed);
                float x=-64+i*2.62f+(Roll(62)-.5f)*2.5f, z=-66+j*2.62f+(Roll(63)-.5f)*2.5f;
                if(Side(x,z)!=side || !Free(x,z,.9f)) continue;
                float d=Beyond(x,z);
                float clump=Drift(x*.12f,z*.12f,64), pick=Roll(65), size=Roll(66);
                bool room=(i+j)%2==0 && Free(x,z,1.5f);
                m.offset=P(0,Math.Max(0,Rise(x,z))-.03f,0);
                if(side==3 && z<16.5f && pick<.42f) { Reeds(m,x,z); continue; }
                if(room && clump>(side==0?.40f:side==3?.50f:side==2?.66f:.86f))
                {
                    float h=.85f+size*1.05f, leaves=d<9?1:d<20?.62f:.4f;
                    if(pick<(side==0?.56f:side==3?.28f:.45f)) Pine(m,x,z,h*1.05f,leaves);
                    else if(pick>.95f) Snag(m,x,z,h);
                    else Frontier.Tree(m,x,z,h,leaves);
                    continue;
                }
                if(side==1)
                {
                    if(clump>.52f && pick<.55f) Boulders(m,x,z,.45f+size*size*1.7f,true);
                    else if(pick<.10f) Frontier.Cactus(m,x,z,.7f+size*1.1f);
                    else if(pick<.24f) Pear(m,x,z,.6f+size*.8f);
                    else if(pick<.40f) Sage(m,x,z,.7f+size*.7f);
                    else if(pick<.44f && d<20) Snag(m,x,z,.7f+size*.6f);
                    else if(pick<.52f) Yucca(m,x,z,.6f+size*.6f);
                    else if(pick<.70f) Boulders(m,x,z,.2f+size*.4f,true);
                    continue;
                }
                if(pick<.05f) Boulders(m,x,z,.35f+size*1.1f,false);
                else if(pick<.09f && side==2) Pear(m,x,z,.6f+size*.6f);
                else if(pick<.105f && side==2) Frontier.Cactus(m,x,z,.7f+size*.7f);
                else if(pick<.25f) Sage(m,x,z,.6f+size*.8f);
                else if(pick<.28f && side==0) Log(m,x,z,size*6.2f);
                else if(pick<.80f && d<26) Tufts(m,x,z,side==2?0x9a8d3f:0x6f8234);
            }
            m.offset=default;
            for(int i=0;i<Buttes.Length;i++)
            {
                var b=Buttes[i];
                if((b.x>32?1:b.x<-40?0:b.z>0?3:2)==side) Butte(m,b.x,b.z,b.r,b.h,i,Math.Max(-.05f,Rise(b.x,b.z)-.6f));
            }
            if(side==1) { Mine(m,36.3f,-10); Arch(m,39.5f,-28.5f); }
            if(side==2) { Wreck(m,-9.5f,-41.4f); Skull(m,6.3f,-39.6f); }
            m.offset=default;
            return m;
        }

        // Clear of the ranch, the creek, the road, the rock towers and the landmarks.
        public static bool Free(float x,float z,float margin)
        {
            if(Math.Abs(x)<31.6f+margin && z>-37.4f-margin && z<13.2f+margin*.4f) return false;
            if(Math.Abs(z-10.5f)<2.6f+margin*.4f || Math.Abs(z)<1.7f+margin) return false;
            foreach(var b in Buttes) if((b.x-x)*(b.x-x)+(b.z-z)*(b.z-z)<(b.r*1.45f+margin)*(b.r*1.45f+margin)) return false;
            bool Near(float a,float b,float r) => (a-x)*(a-x)+(b-z)*(b-z)<r*r;
            return !Near(35.2f,-10,3.4f) && !Near(39.5f,-28.5f,4) && !Near(-9.5f,-41.4f,2.8f) && !Near(6.3f,-39.6f,1.2f);
        }

        // Weathered sandstone: a skirt of rubble, a fluted cliff in layers, and a harder cap.
        public static void Butte(Model m,float x,float z,float r,float h,int seed,float y=0)
        {
            int sides=9+(int)Math.Min(8,r);
            var rings=new (float r,float y)[]{(1.45f,0),(1.2f,.17f),(1.0f,.33f),(.95f,.58f),(1.0f,.62f),(.88f,.86f),(.94f,.89f),(.88f,1)};
            float turn=RanchLand.Noise(seed,3,71)*6.28f, squash=.72f+.4f*RanchLand.Noise(seed,4,71);
            V Ring(int k,int i)
            {
                i%=sides;
                double a=turn+i*2*Math.PI/sides;
                float jag=.76f+.46f*RanchLand.Noise(i,seed,72)+(RanchLand.Noise(i*7+k,seed,73)-.5f)*.13f;
                float top=k==0?0:rings[k].y*h*(1+(RanchLand.Noise(i,seed*9+k,74)-.5f)*.09f);
                // Lone spires lean and narrow toward the top.
                float thin=h>r*3?1-.42f*rings[k].y:1, lean=h>r*3?rings[k].y*r*.35f:0;
                if(h>r*3) jag+=(RanchLand.Noise(i*5+k*3,seed,80)-.5f)*.30f;
                return P(x+lean+r*rings[k].r*jag*thin*(float)Math.Cos(a),y+top,z+r*rings[k].r*jag*thin*squash*(float)Math.Sin(a));
            }
            int[] tone={0xc98d5a,0xc07a4c,Sandstone,0xd08a55,Sandstone,0xd79a62,0xa8573a};
            for(int k=0;k<rings.Length-1;k++)
            for(int i=0;i<sides;i++)
                m.Quad(Ring(k,i),Ring(k+1,i),Ring(k+1,i+1),Ring(k,i+1),tone[k]);
            V peak=P(x,y+h*1.02f,z);
            for(int i=0;i<sides;i++) m.Tri(Ring(rings.Length-1,i),peak,Ring(rings.Length-1,i+1),0xdca469);
            // Fallen blocks around the foot.
            for(int i=0;i<5+r;i++)
            {
                double a=RanchLand.Noise(i,seed,75)*6.28;
                float out_=r*(1.28f+.4f*RanchLand.Noise(i,seed,76)),s=.2f+.55f*RanchLand.Noise(i,seed,77);
                float bx=x+out_*(float)Math.Cos(a),bz=z+out_*squash*(float)Math.Sin(a);
                if(Math.Abs(bz)<2.3f || Math.Abs(bz-10.5f)<3) continue;
                m.Rock(bx,y+.55f+s*.3f,bz,s,s*.8f,s*.9f,i%2==0?0xb56a45:0xcb8a58,6);
            }
        }

        // An evergreen: ragged skirts of needles, darker and bluer than the cottonwoods.
        public static void Pine(Model m,float x,float z,float h,float detail=1)
        {
            int dark=0x213f36,light=0x4d7a60;
            float lean=(RanchLand.Noise((int)(x*3),(int)(z*3),78)-.5f)*.16f;
            m.Rod(P(x,-.05f,z),P(x+lean*h,3.1f*h,z),.14f*h,.03f*h,0x5a3d30,8);
            m.sway=.05f;
            for(int i=0;i<5;i++)
            {
                float y=(.86f+i*.55f)*h,r=(.98f-.185f*i)*h;
                m.Crown(x+lean*y/3.1f,y,z,r,.40f*h,dark,Mix(light,0x5f8f70,i*.16f),Math.Max(14,(int)((74-i*11)*detail)),.13f*h/(float)Math.Sqrt(detail));
            }
            m.sway=0;
        }

        // A dead tree, silver from the sun.
        static void Snag(Model m,float x,float z,float h)
        {
            float turn=RanchLand.Noise((int)(x*5),(int)(z*5),79)*6.28f;
            V top=P(x+.16f*h,2.1f*h,z);
            m.Rod(P(x,-.05f,z),P(x+.05f*h,1.1f*h,z),.17f*h,.11f*h,Bleached,7); m.Rod(P(x+.05f*h,1.1f*h,z),top,.11f*h,.03f*h,Bleached,7);
            for(int i=0;i<5;i++)
            {
                float a=turn+i*2.4f,y=(.85f+.22f*i)*h,l=(.75f-.09f*i)*h,c=(float)Math.Cos(a),s=(float)Math.Sin(a);
                V start=P(x+.06f*h,y,z),knee=start+P(c*l*.55f,l*.22f,s*l*.55f);
                m.Rod(start,knee,.065f*h,.04f*h,Bleached,5);
                m.Rod(knee,knee+P(c*l*.35f-s*.12f,l*.5f,s*l*.35f+c*.12f),.04f*h,.008f,Bleached,5);
            }
        }

        static void Log(Model m,float x,float z,float turn)
        {
            float c=(float)Math.Cos(turn)*1.25f,s=(float)Math.Sin(turn)*1.25f;
            m.Rod(P(x-c,.16f,z-s),P(x+c,.2f,z+s),.24f,.17f,Bark,9);
            m.Rod(P(x+c*1.0f,.2f,z+s),P(x+c*1.012f,.2f,z+s*1.012f),.14f,.14f,0xd9a066,9);
            m.Rod(P(x+c*.3f,.25f,z+s*.3f),P(x+c*.4f-s*.3f,.72f,z+s*.4f+c*.3f),.06f,.02f,Bark,5);
            for(int i=0;i<3;i++) Frontier.Grass(m,x+c*(i-1)*.7f+s*.25f,z+s*(i-1)*.7f-c*.25f,1.3f,0x5f7a35);
        }

        static void Boulders(Model m,float x,float z,float size,bool red)
        {
            int n=1+(int)(m.Rand(0,3.4f));
            for(int i=0;i<n;i++)
            {
                float s=size*(i==0?1:m.Rand(.28f,.62f)),a=m.Rand(0,6.28f),r=i==0?0:size*m.Rand(.85f,1.35f);
                int tone=red?Mix(0xa85a3b,0xcf8c5a,m.Rand(0,1)):Mix(0x786c6a,0xa89785,m.Rand(0,1));
                m.Rock(x+r*(float)Math.Cos(a),s*.32f,z+r*(float)Math.Sin(a),s*m.Rand(.8f,1.15f),s*m.Rand(.55f,.95f),s*m.Rand(.75f,1.05f),tone,m.rng.Next(5,9));
            }
        }

        static void Sage(Model m,float x,float z,float s)
        {
            int n=2+m.rng.Next(3);
            m.sway=.09f;
            for(int i=0;i<n;i++)
                m.Crown(x+m.Rand(-.55f,.55f)*s,.2f*s,z+m.Rand(-.5f,.5f)*s,m.Rand(.26f,.44f)*s,m.Rand(.24f,.4f)*s,0x5a6a4a,i%2==0?0xa3ab7c:0x8d9c62,22,.085f*s);
            m.sway=0;
        }

        static void Tufts(Model m,float x,float z,int color)
        {
            int n=3+m.rng.Next(6);
            for(int i=0;i<n;i++) Frontier.Grass(m,x+m.Rand(-1.2f,1.2f),z+m.Rand(-1.2f,1.2f),m.Rand(.7f,1.75f),Mix(color,0xc3a552,m.Rand(0,.6f)));
        }

        static void Reeds(Model m,float x,float z)
        {
            for(int i=0;i<4;i++) Frontier.Grass(m,x+m.Rand(-.6f,.6f),z+m.Rand(-.4f,.4f),m.Rand(1.7f,2.7f),0x58803f);
            for(int i=0;i<5;i++)
            {
                float a=x+m.Rand(-.6f,.6f),b=z+m.Rand(-.4f,.4f),h=m.Rand(.6f,1.05f);
                m.Post(a,b,0,h,.02f,0x55753a,5); m.Post(a,b,h*.9f,.22f,.052f,0x7b4327,6);
            }
        }

        // Prickly pear.
        static void Pear(Model m,float x,float z,float s)
        {
            m.round=true;
            for(int i=0;i<5;i++)
            {
                float a=i*1.35f+x,c=(float)Math.Cos(a)*.26f*s,t=(float)Math.Sin(a)*.2f*s,y=(.22f+.24f*(i%3))*s;
                m.Ball(x+c,y,z+t,.2f*s,.24f*s,.07f*s,i%2==0?0x4f8b5a:0x67a063);
                if(i>1) m.Ball(x+c,y+.25f*s,z+t,.045f*s,.06f*s,.045f*s,i%2==0?0xe0503f:0xf2b13c);
            }
            m.round=false;
        }

        static void Yucca(Model m,float x,float z,float s)
        {
            m.sway=.03f;
            for(int i=0;i<20;i++)
            {
                double a=i*2.4; float up=.25f+.75f*i/20f,l=.62f*s;
                float c=(float)Math.Cos(a),t=(float)Math.Sin(a),w=.035f*s;
                m.Tri(P(x-t*w,.06f,z+c*w),P(x+c*l*(1.15f-up),.1f+l*up,z+t*l*(1.15f-up)),P(x+t*w,.06f,z-c*w),i%2==0?0x7f9a68:0x9db07a);
            }
            m.sway=0;
            if(s<.95f) return;
            m.Post(x,z,0,1.5f*s,.03f*s,0x8d8a4c,6,.6f);
            for(int i=0;i<9;i++) m.Rock(x+.09f*s*(float)Math.Cos(i*2.4f),(1.02f+i*.055f)*s,z+.09f*s*(float)Math.Sin(i*2.4f),.06f*s,.07f*s,.06f*s,0xfff0cf,5);
        }

        // A closed prospect: timbers, a dark mouth, and an ore cart left on its rails.
        static void Mine(Model m,float x,float z)
        {
            m.offset=P(x,0,z);
            m.Box(.5f,.85f,0,.9f,1.7f,1.5f,0x1d1518);
            m.Rock(1.75f,.7f,.1f,1.35f,1.9f,1.75f,0xb56a45,9); m.Rock(1.3f,.5f,1.35f,.95f,1.3f,.8f,0xc98d5a,7); m.Rock(1.35f,.5f,-1.4f,.9f,1.15f,.85f,0xa8573a,7);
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
            for(int i=0;i<7;i++) m.Rock(m.Rand(-.32f,.32f),.82f,m.Rand(-.22f,.22f),.15f,.13f,.14f,i%3==0?0xd9a441:0x94614a,5);
            for(int i=0;i<9;i++) m.Rock(m.Rand(-1.2f,1.5f),.07f,(i%2*2-1)*m.Rand(.75f,1.3f),.15f,.12f,.14f,0x94614a,5);
        }

        static void Arch(Model m,float x,float z)
        {
            m.offset=P(x,-.2f,z);
            V At(int i) { double a=Math.PI*i/9; return P(-(float)Math.Cos(a)*.7f,4.3f*(float)Math.Pow(Math.Sin(a),.72),-(float)Math.Cos(a)*2.7f); }
            for(int i=0;i<9;i++)
            {
                float a=1.35f-.17f*Math.Min(i,9-i),b=1.35f-.17f*Math.Min(i+1,8-i);
                int tone=Mix(Sandstone,0xcc8152,m.Rand(0,1));
                m.Rod(At(i),At(i+1)+P(0,.04f,0),a*m.Rand(.82f,1.05f),b*m.Rand(.82f,1.05f),tone,7);
                // Rubble knits the courses together so it reads as one worn stone.
                V mid=(At(i)+At(i+1))*.5f;
                for(int k=0;k<4;k++) m.Rock(mid.X+m.Rand(-.75f,.75f)*a,mid.Y+m.Rand(-.45f,.55f)*a,mid.Z+m.Rand(-.6f,.6f)*a,a*m.Rand(.55f,.85f),a*m.Rand(.5f,.8f),a*m.Rand(.6f,.95f),Mix(tone,0xd79a62,m.Rand(0,.5f)),7);
            }
            for(int i=0;i<8;i++) m.Rock(m.Rand(-1.6f,1.6f),.3f,(i%2*2-1)*m.Rand(1.8f,3.4f),m.Rand(.3f,.8f),m.Rand(.25f,.6f),m.Rand(.3f,.7f),0xb56a45,6);
        }

        static void Wheel(Model m,V at,V axle,float r)
        {
            axle=V.Normalize(axle);
            V a=V.Normalize(V.Cross(axle,Math.Abs(axle.Y)<.9f?V.UnitY:V.UnitX)),b=V.Cross(a,axle);
            V Rim(int i) => at+(a*(float)Math.Cos(i*Math.PI/7)+b*(float)Math.Sin(i*Math.PI/7))*r;
            for(int i=0;i<14;i++) m.Rod(Rim(i),Rim(i+1),.05f,.05f,Dark,6);
            for(int i=0;i<14;i+=2) if(i!=6) m.Rod(at,Rim(i),.032f,.026f,Bleached,5);
            m.Rod(at-axle*.1f,at+axle*.1f,.09f,.09f,Dark,9);
        }

        // Somebody's wagon that got no farther.
        static void Wreck(Model m,float x,float z)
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

        static void Skull(Model m,float x,float z)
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
