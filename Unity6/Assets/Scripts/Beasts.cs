using System;
using static DryCreek.Model;
using V=System.Numerics.Vector3;

namespace DryCreek
{
    // Livestock and wild animals, each part cast as one smooth skin. Noses point along -Z.
    // Every part keeps the pivot the game turns it around.
    public static class Beasts
    {
        const int Ink=0x241a1c,Horn=0xf0dfba,Pink=0xd99282;
        static readonly int[] Coats={0x55332a,0x3a333c,0xac5530,0xfff1d6,0xd2873c,0x7d472c};
        static float N(V p,float s,int seed) => Country.Drift(p.X*s+p.Y*s*.7f+40,p.Z*s-p.Y*s*.4f+40,seed);
        static int Shade(int color,float by) => by>=0?Mix(color,0xffffff,by):Mix(color,0x000000,-by);

        // An eye with a glint, set into both sides of a head.
        static void Eyes(Model m,float x,float y,float z,float r,int iris=Ink)
        {
            for(int s=-1;s<=1;s+=2)
            {
                m.Ball(s*x,y,z,r*.72f,r*1.05f,r,iris);
                m.Ball(s*(x+r*.52f),y+r*.42f,z-r*.42f,r*.26f,r*.28f,r*.28f,0xffffff);
            }
        }

        public static Model Body(int pen)
        {
            var m=new Model{round=true}; int coat=Coats[pen];
            if(pen>=3)
            {
                // A plump hen: full breast, folded wings and a fan of tail feathers.
                var hen=new Clay().Egg(0,.46f,.02f,.30f,.29f,.40f).Egg(0,.50f,-.18f,.23f,.27f,.23f,.14f).Bone(P(0,.60f,-.22f),P(0,.80f,-.30f),.17f,.125f,.12f).Bone(P(0,.52f,.26f),P(0,.70f,.50f),.17f,.06f,.12f).Eggs(.12f,.32f,.04f,.12f,.15f,.15f,.08f);
                int tip=pen==3?0xd9b98a:pen==4?0x5a2f22:0x3a2422;
                hen.Cast(m,coat,.034f,false,p => p.Y>.70f && p.Z<0?Shade(coat,.10f):p.Y<.30f?Shade(coat,.14f):N(p,9,3)>.62f?Shade(coat,-.09f):coat);
                new Clay().Egg(.255f,.49f,.05f,.075f,.17f,.27f).Egg(.262f,.45f,.24f,.045f,.09f,.17f,.05f).Cast(m,coat,.028f,true,p => p.Z+p.Y*.6f>.44f?tip:Shade(coat,-.12f));
                for(int i=-3;i<=3;i++) for(int j=0;j<2;j++)
                {
                    float a=i*.17f,h=.40f-.05f*j-Math.Abs(i)*.025f; V from=P(i*.022f,.60f,.38f+j*.03f);
                    m.Tube(new[]{from,from+P((float)Math.Sin(a)*h*.5f,h*.62f,h*.42f),from+P((float)Math.Sin(a)*h*1.1f,h*.86f,h*.95f)},(t,u) => .052f*(float)Math.Sin(.45+t*2.5)*(.45f+.55f*Math.Abs((float)Math.Cos(u*6.2832f))),8,5,(t,u) => t>.55f?tip:Shade(tip,.12f));
                }
                return m;
            }
            var c=new Clay().Form(new[]{(.62f,.05f,.10f,.40f),(.70f,.03f,.34f,.76f),(.90f,.01f,.47f,.92f),(1.10f,.01f,.485f,.95f),(1.30f,.03f,.40f,.90f),(1.46f,.05f,.20f,.78f),(1.52f,.06f,.06f,.55f)},0,2.35f);
            // Shoulders, hips and the hollow in front of them.
            c.Eggs(.27f,1.04f,-.58f,.20f,.38f,.27f,.12f).Eggs(.27f,1.08f,.62f,.21f,.38f,.27f,.12f).Bone(P(0,1.20f,-.70f),P(0,1.34f,-.92f),.30f,.23f,.18f).Egg(0,.90f,-.82f,.19f,.27f,.18f,.14f).Bone(P(0,1.47f,-.50f),P(0,1.48f,.80f),.07f,.07f,.12f).Eggs(.17f,1.42f,.80f,.09f,.08f,.09f,.10f).Eggs(.50f,1.30f,.36f,.10f,.10f,.12f,-.12f);
            // The dark ones wear big patches, the red one a white belly and a star of a face, as Herefords do.
            c.Cast(m,coat,.058f,false,p =>
            {
                if(pen==2) return p.Y<.80f+.10f*N(p,5,9) || p.Z<-.60f && p.Y>1.32f?0xf7e8cd:N(p,3,5)>.66f?Shade(coat,-.07f):coat;
                float patch=N(p,2.1f,20+pen)+(p.X>0?.03f:-.02f); return patch>.51f || p.Y<.70f?0xf7ecd8:N(p,4,5)>.62f?Shade(coat,.05f):coat;
            });
            new Clay().Egg(0,.68f,.42f,.19f,.15f,.21f).Eggs(.075f,.55f,.36f,.032f,.075f,.032f,.04f).Eggs(.075f,.55f,.49f,.032f,.075f,.032f,.04f).Cast(m,Pink,.036f);
            m.Tube(new[]{P(0,1.44f,.90f),P(.02f,1.30f,1.04f),P(.05f,.95f,1.07f),P(.08f,.66f,1.05f)},(t,u) => .040f-.014f*t,8,10,(t,u) => coat);
            new Clay().Egg(.09f,.55f,1.05f,.060f,.15f,.060f).Bone(P(.09f,.48f,1.05f),P(.10f,.34f,1.04f),.045f,.012f,.04f).Cast(m,pen==2?0xf7e8cd:Shade(coat,-.25f),.030f);
            // Bell and collar.
            m.Loft(0,new[]{(1.21f,-.90f,.285f,.285f),(1.23f,-.84f,.30f,.30f)},0x5a2e1f,18);
            m.Post(0,-1.10f,.835f,.13f,.075f,0xe0a544,12,.72f); m.Ball(0,.835f,-1.10f,.026f,.03f,.026f,Ink);
            return m;
        }

        public static Model Head(int pen)
        {
            var m=new Model{round=true}; int coat=Coats[pen];
            if(pen>=3)
            {
                new Clay().Egg(0,.02f,0,.145f,.145f,.155f).Bone(P(0,-.05f,.02f),P(0,-.16f,.04f),.12f,.13f,.08f).Cast(m,Shade(coat,.10f),.026f);
                new Clay().Eggs(.10f,-.005f,-.085f,.050f,.062f,.060f).Cast(m,0xd8452f,.024f);
                Eyes(m,.128f,.035f,-.075f,.026f);
                var comb=new Clay(); for(int i=0;i<5;i++) comb.Bone(P(0,.12f,-.10f+i*.05f),P(0,.225f-.018f*(i-1.6f)*(i-1.6f),-.105f+i*.060f),.026f,.020f,.03f); comb.Cast(m,0xd43429,.018f);
                new Clay().Eggs(.032f,-.135f,-.125f,.028f,.062f,.028f,.02f).Cast(m,0xc62f27,.018f);
                m.Tube(new[]{P(0,.005f,-.125f),P(0,-.002f,-.19f),P(0,-.035f,-.255f)},(t,u) => .046f*(1-t)+.006f,9,5,(t,u) => t>.6f?0xc9822e:0xeab04a);
                return m;
            }
            int face=pen==2?0xf7e8cd:pen==0?0xf7ecd8:coat;
            var c=new Clay().Egg(0,.05f,.04f,.265f,.275f,.27f).Bone(P(0,.02f,-.12f),P(0,-.16f,-.42f),.225f,.165f,.14f).Egg(0,-.20f,-.52f,.205f,.155f,.150f,.10f).Bone(P(0,-.12f,-.06f),P(0,-.24f,-.36f),.17f,.12f,.10f).Eggs(.17f,.13f,-.14f,.085f,.07f,.09f,.08f).Eggs(.085f,-.16f,-.655f,.030f,.026f,.030f,-.02f);
            c.Cast(m,coat,.041f,false,p =>
            {
                if(p.Z<-.47f || p.Y<-.20f && p.Z<-.40f) return p.Z<-.62f && Math.Abs(p.X)>.055f && Math.Abs(p.X)<.115f && p.Y>-.20f?Shade(Pink,-.35f):Pink;
                if(pen==2) return p.Z<.12f?face:coat;
                return Math.Abs(p.X)<.085f+.05f*N(p,7,8) && p.Z<.02f?0xf7ecd8:coat;
            });
            for(int s=-1;s<=1;s+=2) { m.Ball(s*.205f,.055f,-.215f,.060f,.064f,.064f,pen==2?0x7d4330:Shade(coat,-.35f)); }
            Eyes(m,.238f,.055f,-.235f,.042f);
            // Ears stick straight out under the horns.
            new Clay().Bone(P(.22f,.11f,.05f),P(.44f,.07f,.07f),.060f,.080f,.05f).Egg(.50f,.055f,.07f,.09f,.060f,.045f,.06f).Egg(.44f,.06f,.005f,.12f,.040f,.045f,-.03f).Cast(m,coat,.030f,true,p => p.Z<.035f && p.X>.34f?Pink:coat);
            for(int s=-1;s<=1;s+=2) m.Tube(new[]{P(s*.13f,.24f,.03f),P(s*.27f,.33f,.02f),P(s*.38f,.44f,-.04f),P(s*.40f,.56f,-.10f)},(t,u) => .058f*(1-t)+.008f,10,9,(t,u) => t>.72f?0x5a4636:t<.12f?Shade(Horn,-.2f):Horn);
            // A curly forelock.
            var lock_=new Clay(); for(int i=0;i<6;i++) lock_.Egg((i-2.5f)*.055f,.275f-.012f*(i%2),-.08f-.05f*(i%3),.058f,.055f,.075f,.03f); lock_.Cast(m,pen==2?Shade(coat,.05f):Shade(coat,-.14f),.028f);
            return m;
        }

        public static Model Leg(bool cow,int pen=0)
        {
            var m=new Model{round=true};
            if(cow)
            {
                new Clay().Bone(P(0,.20f,0),P(0,-.16f,.01f),.165f,.105f).Bone(P(0,-.16f,.01f),P(0,-.52f,0),.092f,.072f,.06f).Egg(0,-.24f,0,.092f,.09f,.092f,.05f).Egg(0,-.53f,-.01f,.088f,.06f,.095f,.05f).Slice(P(0,-.575f,0),P(0,-1,0)).Cast(m,0xf5e8d0,.042f,false,p => pen==2 && p.Y>-.08f+.05f*(float)Math.Sin(p.X*40+p.Z*25)?Coats[2]:0xf5e8d0);
                new Clay().Eggs(.048f,-.640f,-.045f,.060f,.095f,.105f,.01f).Slice(P(0,-.721f,0),P(0,-1,0)).Slice(P(0,-.555f,0),P(0,1,0)).Cast(m,0x3a2e2c,.030f);
                return m;
            }
            m.Tube(new[]{P(0,.10f,.02f),P(0,-.10f,.03f),P(0,-.29f,0)},(t,u) => t<.3f?.055f-.07f*t:.026f,8,7,(t,u) => 0xe2a03a);
            foreach(float a in new[]{-.55f,0f,.55f,3.14f}) m.Rod(P(0,-.295f,0),P(-(float)Math.Sin(a)*.13f*(a>3?.6f:1),-.312f,-(float)Math.Cos(a)*.13f*(a>3?.6f:1)),.021f,.010f,0xe2a03a,6);
            return m;
        }

        // ---- Coyote. Legs hang from LegY, the head turns at (0,HeadY,HeadZ).
        const int Fur=0xb28350,Back=0x7a5c42,Belly=0xe6cfa4,Rust=0xa8653a;
        public const float WolfLegY=.42f,WolfFront=-.29f,WolfRear=.30f,WolfLegX=.095f,WolfHeadY=.66f,WolfHeadZ=-.47f;
        static int Pelt(V p,float top,float low) { float n=N(p,11,40)*.10f-.05f; return p.Y+n>top?Back:p.Y+n<low?Belly:n>.022f?Shade(Fur,.07f):Fur; }
        public static Model WolfBody()
        {
            var m=new Model{round=true};
            var c=new Clay().Bone(P(0,.52f,-.24f),P(0,.535f,.26f),.165f,.130f).Egg(0,.47f,-.25f,.150f,.195f,.20f,.10f).Egg(0,.52f,.27f,.145f,.165f,.17f,.10f).Bone(P(0,.56f,-.30f),P(0,.66f,-.46f),.150f,.110f,.10f).Egg(0,.55f,-.40f,.130f,.155f,.10f,.08f);
            // The ruff is shaggy, so break its outline.
            for(int i=0;i<5;i++) c.Bones(P(.07f+.018f*(i%2),.62f-.055f*i,-.36f+.01f*i),P(.125f+.01f*(i%2),.54f-.055f*i,-.23f),.055f,.012f,.03f);
            c.Cast(m,Fur,.036f,false,p => Pelt(p,.635f,.43f));
            // Brush, carried low.
            new Clay().Bone(P(0,.585f,.38f),P(0,.47f,.56f),.050f,.080f,.04f).Bone(P(0,.47f,.56f),P(0,.29f,.74f),.088f,.070f,.06f).Bone(P(0,.29f,.74f),P(0,.17f,.86f),.066f,.008f,.05f).Cast(m,Fur,.028f,false,p => p.Y<.25f?0x3a2d2a:p.Y+p.Z>1.08f?Back:Fur);
            return m;
        }
        public static Model WolfHead()
        {
            var m=new Model{round=true};
            var c=new Clay().Egg(0,.035f,-.06f,.130f,.122f,.135f).Eggs(.075f,-.02f,-.06f,.075f,.085f,.10f,.05f).Bone(P(0,-.010f,-.15f),P(0,-.045f,-.345f),.074f,.042f,.05f).Bone(P(0,-.055f,-.14f),P(0,-.088f,-.30f),.050f,.026f,.02f).Bone(P(0,-.02f,.02f),P(0,-.06f,.10f),.12f,.13f,.08f);
            c.Cast(m,Fur,.024f,false,p => p.Y<-.045f-.05f*Clamp01(p.Z*4+.9f) || Math.Abs(p.X)>.085f && p.Z>-.12f && p.Y<-.01f?Belly:p.Z<-.17f && p.Y>-.02f?Rust:p.Y>.105f?Back:Fur);
            m.Ball(0,-.026f,-.382f,.027f,.023f,.022f,Ink);
            m.Rod(P(-.026f,-.073f,-.335f),P(.026f,-.073f,-.335f),.006f,.006f,Ink,5);
            for(int s=-1;s<=1;s+=2)
            {
                m.Ball(s*.063f,.050f,-.166f,.020f,.017f,.018f,0xf0b23a); m.Ball(s*.066f,.050f,-.180f,.009f,.012f,.008f,Ink);
                m.Rod(P(s*.030f,.055f,-.186f),P(s*.098f,.088f,-.150f),.010f,.006f,Shade(Back,-.25f),5);
            }
            // Big upright ears.
            new Clay().Bone(P(.070f,.115f,-.03f),P(.108f,.275f,-.005f),.050f,.008f,.03f).Egg(.088f,.165f,-.055f,.026f,.075f,.026f,-.02f).Cast(m,Rust,.016f,true,p => p.Z<-.030f && p.Y>.11f?0xe9c8a4:p.Y>.24f?Ink:Rust);
            return m;
        }
        static float Clamp01(float v) => v<0?0:v>1?1:v;
        public static Model WolfLeg(bool rear)
        {
            var m=new Model{round=true}; var c=new Clay();
            if(rear) c.Egg(0,.07f,.0f,.066f,.135f,.115f).Bone(P(0,.0f,-.01f),P(0,-.13f,.065f),.062f,.036f,.05f).Bone(P(0,-.13f,.065f),P(0,-.36f,.03f),.034f,.025f,.03f);
            else c.Egg(0,.06f,0,.060f,.115f,.080f).Bone(P(0,-.02f,0),P(0,-.18f,.01f),.050f,.033f,.05f).Bone(P(0,-.18f,.01f),P(0,-.36f,0),.032f,.026f,.03f);
            float z=rear?.03f:0; c.Egg(0,-.388f,z-.022f,.040f,.032f,.060f,.02f).Slice(P(0,-.418f,0),P(0,-1,0)).Cast(m,Fur,.026f,false,p => p.Y<-.30f?Belly:p.Y<-.12f?Rust:Fur);
            return m;
        }
        // The whole animal standing still, for the guide book.
        public static Model Coyote()
        {
            var m=new Model{round=true}; void Add(Model part,float x,float y,float z) { Join(m,part,P(x,y,z)); }
            Add(WolfBody(),0,0,0); Add(WolfHead(),0,WolfHeadY,WolfHeadZ);
            for(int i=0;i<4;i++) Add(WolfLeg(i>1),(i%2*2-1)*WolfLegX,WolfLegY,i<2?WolfFront:WolfRear);
            return m;
        }
        static void Join(Model to,Model part,V at)
        {
            for(int i=0;i<part.points.Count;i++) { to.points.Add(part.points[i]+at); to.normals.Add(part.normals[i]); }
            to.colors.AddRange(part.colors); to.surface.AddRange(part.surface); to.part.AddRange(part.part);
        }

        // ---- Horse hide, under the tack. Same measurements the saddle was cut to.
        static readonly (float y,float z,float w,float d)[] Barrel={(-1.0f,1.12f,.05f,.08f),(-.90f,1.12f,.13f,.19f),(-.80f,1.12f,.225f,.29f),(-.58f,1.13f,.30f,.365f),(-.22f,1.10f,.335f,.375f),
            (.15f,1.09f,.345f,.375f),(.48f,1.13f,.335f,.36f),(.76f,1.16f,.28f,.31f),(.93f,1.15f,.15f,.19f),(1.0f,1.14f,.05f,.08f)};
        static Clay Along(Clay c,(float y,float z,float w,float d)[] ribs,float k)
        {
            float low=ribs[0].y,high=ribs[ribs.Length-1].y; return c.Shape(P(-.36f,.70f,low),P(.36f,1.52f,high),k,p =>
            {
                var o=Clay.Rib(ribs,p.Z); float x=p.X/o.w,y=(p.Y-o.z)/o.d,side=((float)Math.Sqrt(x*x+y*y)-1)*Math.Min(o.w,o.d),cap=Math.Max(low-p.Z,p.Z-high);
                return Math.Max(side,cap);
            });
        }
        // Pintos wear brown patches on cream. The others are a touch darker along the back.
        static int Hide(V p,int color,int coat,int patch) => coat==3?N(p,1.9f,61)>.54f?patch:color:N(p,3.5f,62)>.64f?Shade(color,.045f):p.Y>1.42f?Shade(color,-.06f):color;
        public static void HorseBody(Model m,int color,int coat,int patch)
        {
            var c=Along(new Clay(),Barrel,0);
            c.Eggs(.165f,1.04f,-.55f,.165f,.33f,.23f,.10f).Eggs(.155f,1.08f,.62f,.205f,.34f,.29f,.10f).Bone(P(0,1.22f,-.66f),P(0,1.36f,-.90f),.235f,.18f,.16f).Egg(0,.98f,-.80f,.18f,.22f,.16f,.12f).Bone(P(0,1.43f,-.42f),P(0,1.42f,-.28f),.075f,.06f,.12f).Bone(P(0,1.40f,.55f),P(0,1.30f,.92f),.14f,.10f,.14f);
            c.Cast(m,color,.055f,false,p => Hide(p,color,coat,patch));
        }
        public static void HorseNeck(Model m,int color,int mane,int coat,int patch)
        {
            // A crest above, a windpipe below and the jaw's hollow at the top.
            new Clay().Egg(0,-.02f,.06f,.170f,.27f,.24f).Bone(P(0,.05f,.02f),P(0,.56f,-.30f),.165f,.098f,.12f).Bone(P(0,.10f,.12f),P(0,.64f,-.24f),.085f,.070f,.10f).Bone(P(0,-.02f,-.15f),P(0,.48f,-.36f),.110f,.080f,.10f).Bone(P(0,.56f,-.30f),P(0,.66f,-.38f),.105f,.110f,.06f)
                .Cast(m,color,.043f,false,p => Hide(p+P(0,1.25f,-.74f),color,coat,patch));
            // The mane falls to the right in locks.
            var hair=new Clay();
            for(int i=0;i<11;i++)
            {
                float t=i/10f; V top=P(0,.17f+.58f*t,.165f-.36f*t); float fall=.24f-.07f*t+.03f*(i%2);
                hair.Bone(top,top+P(.105f,-.045f,-.02f),.052f,.045f,.035f).Bone(top+P(.105f,-.045f,-.02f),top+P(.150f-.03f*t,-fall,-.05f+.03f*(i%3)),.046f,.014f,.03f);
            }
            hair.Cast(m,mane,.031f,false,p => N(p,17,63)>.56f?Shade(mane,.10f):mane);
        }
        public static void HorseHead(Model m,int color,int mane,int muzzle,int coat,int patch)
        {
            bool blaze=coat<2;
            var c=new Clay().Egg(0,.015f,-.07f,.128f,.150f,.165f).Eggs(.062f,-.085f,-.13f,.070f,.125f,.125f,.05f).Bone(P(0,-.03f,-.16f),P(0,-.235f,-.45f),.112f,.078f,.08f).Egg(0,-.290f,-.525f,.086f,.088f,.090f,.06f).Egg(0,-.350f,-.500f,.058f,.044f,.066f,.03f).Eggs(.098f,.055f,-.150f,.040f,.032f,.052f,.04f).Eggs(.050f,-.278f,-.603f,.022f,.027f,.018f,-.02f);
            c.Cast(m,color,.026f,false,p =>
            {
                float along=-p.Z*.80f-p.Y*.60f;
                if(along>.555f) return Math.Abs(p.X)>.030f && p.Z<-.585f && p.Y>-.31f?Shade(muzzle,-.35f):muzzle;
                float front=p.Y*.80f-p.Z*.60f; if(blaze && front>.100f && Math.Abs(p.X)<.036f+.012f*(float)Math.Sin(along*17)) return 0xf3dfb6;
                return coat==3?(p.X>0 && p.Y>-.06f?patch:color):along>.46f?Mix(color,muzzle,.45f):color;
            });
            Eyes(m,.130f,.030f,-.165f,.034f,0x2a1a18);
            for(int s=-1;s<=1;s+=2) m.Rod(P(s*.122f,.066f,-.125f),P(s*.120f,.062f,-.205f),.011f,.008f,Shade(color,-.2f),6);
            new Clay().Bone(P(.064f,.125f,.018f),P(.078f,.285f,.0f),.046f,.010f,.03f).Egg(.074f,.195f,-.040f,.024f,.070f,.022f,-.016f).Cast(m,color,.017f,true,p => p.Z<-.018f && p.Y>.15f?Shade(color,-.32f):color);
            var lock_=new Clay(); for(int i=0;i<5;i++) lock_.Bone(P((i-2)*.022f,.165f,.0f),P((i-2)*.034f+.01f,.07f-.03f*(i%2),-.185f-.02f*(i%2)),.036f,.010f,.03f); lock_.Cast(m,mane,.020f);
        }
        public static void HorseThigh(Model m,int color,bool rear,int coat,int patch)
        {
            var c=rear?new Clay().Egg(0,.04f,0,.118f,.230f,.185f).Bone(P(0,-.10f,.01f),P(0,-.32f,.08f),.108f,.066f,.08f).Bone(P(0,-.32f,.08f),P(0,-.46f,.09f),.062f,.052f,.04f).Egg(0,-.40f,.125f,.038f,.055f,.040f,.03f):
                new Clay().Egg(0,.03f,0,.105f,.205f,.150f).Bone(P(0,-.10f,0),P(0,-.30f,.005f),.094f,.064f,.08f).Bone(P(0,-.30f,.005f),P(0,-.45f,.005f),.062f,.054f,.04f);
            c.Cast(m,color,.040f,false,p => coat==3?Hide(p+P(.2f,.90f,rear?.6f:-.55f),color,coat,patch):color);
        }
        public static void HorseShin(Model m,int upper,int sock,int hoof,float z)
        {
            new Clay().Egg(0,-.01f,z,.060f,.075f,.066f).Bone(P(0,-.04f,z),P(0,-.29f,z-.008f),.050f,.039f,.04f).Bone(P(0,-.08f,z+.022f),P(0,-.30f,z+.014f),.024f,.024f,.02f).Egg(0,-.325f,z-.008f,.053f,.050f,.056f,.03f).Bone(P(0,-.33f,z-.012f),P(0,-.395f,z-.034f),.048f,.060f,.03f).Slice(P(0,-.405f,0),P(0,-1,0)).Cast(m,sock,.024f,false,p => p.Y>-.12f?upper:sock);
            m.Loft(0,new[]{(-.375f,z-.032f,.060f,.066f),(-.395f,z-.034f,.066f,.074f),(-.458f,z-.048f,.082f,.096f)},hoof,16);
        }
        public static void HorseTail(Model m,int color)
        {
            var c=new Clay().Bone(P(0,.01f,-.03f),P(0,.0f,.09f),.045f,.055f,.02f);
            for(int i=0;i<7;i++)
            {
                float a=i*.898f,x=(float)Math.Sin(a)*.045f,z=(float)Math.Cos(a)*.040f,end=-.90f+.09f*(i%3);
                c.Bone(P(0,.0f,.07f),P(x,-.20f,.165f+z),.050f,.050f,.04f).Bone(P(x,-.20f,.165f+z),P(x*1.35f,-.58f,.185f+z),.052f,.042f,.025f).Bone(P(x*1.35f,-.58f,.185f+z),P(x*.5f,end,.13f+z*.5f),.042f,.008f,.02f);
            }
            c.Cast(m,color,.032f,false,p => N(P(p.X*3,0,p.Z*3),9,64)>.55f?Shade(color,.09f):color);
        }

        // ---- A diamondback coiled up with its head raised and its rattle in the air.
        public static Model Rattler()
        {
            var m=new Model{round=true}; const int n=34; var way=new V[n+1];
            for(int i=0;i<=n;i++)
            {
                float t=i/(float)n,a=t*2.55f*6.2832f+.6f,r=.335f-.155f*t,y=.062f+(float)Math.Floor(t*2.55f)*.012f+.165f*t;
                way[i]=P((float)Math.Cos(a)*r,y,(float)Math.Sin(a)*r);
            }
            const int sand=0xc79a5e,dark=0x6b4630,edge=0xeed7a6;
            m.Tube(way,(t,u) => .072f*Math.Min(1,.30f+t*7)*(1-.18f*t),10,110,(t,u) =>
            {
                // Diamonds along the back with a pale border, plain cream below.
                float side=Math.Abs(u-.72f); side=Math.Min(side,1-side)*4; if(side>1.25f) return edge;
                float d=Math.Abs((t*21)%1-.5f)*2+side*.95f; return d<.72f?dark:d<.98f?edge:sand;
            });
            V last=way[n];
            m.Tube(new[]{last,P(last.X*.6f,.27f,last.Z*.5f),P(.02f,.36f,.05f),P(.0f,.43f,-.05f),P(0,.445f,-.13f)},(t,u) => .058f-.016f*t,10,14,(t,u) => (t*7)%1<.45f?dark:sand);
            new Clay().Egg(0,.448f,-.205f,.076f,.044f,.085f).Eggs(.045f,.444f,-.165f,.040f,.038f,.045f,.03f).Egg(0,.440f,-.285f,.047f,.034f,.055f,.04f).Cast(m,sand,.015f,false,p => p.Y<.432f?edge:Math.Abs(p.X)<.018f && p.Z>-.23f || Math.Abs(p.X)>.045f && p.Y<.462f?dark:sand);
            Eyes(m,.058f,.463f,-.245f,.014f,0xd8a22e);
            m.Rod(P(0,.424f,-.335f),P(0,.418f,-.395f),.004f,.004f,0x8e2433,4); foreach(int s in new[]{-1,1}) m.Rod(P(0,.418f,-.395f),P(s*.020f,.424f,-.432f),.004f,.002f,0x8e2433,4);
            // Rattle.
            V tail=way[0]; m.Tube(new[]{tail,tail+P(.04f,.05f,.03f),tail+P(.06f,.15f,.05f)},(t,u) => .026f,8,5,(t,u) => dark);
            for(int i=0;i<6;i++) m.Ball(tail.X+.062f+i*.003f,tail.Y+.165f+i*.026f,tail.Z+.052f+i*.004f,.030f-.0026f*i,.018f,.030f-.0026f*i,i%2==0?0xe3c48c:0xc99f62);
            return m;
        }

        // ---- Pronghorn, with four legs hung at (.13,.66,.36).
        public static Model Pronghorn(bool horns)
        {
            const int tan=0xc58248,white=0xf8ecd4,dark=0x4a3028; var m=new Model{round=true};
            var c=new Clay().Bone(P(0,.83f,-.34f),P(0,.86f,.34f),.215f,.195f).Egg(0,.78f,-.30f,.175f,.235f,.23f,.12f).Egg(0,.85f,.40f,.180f,.21f,.20f,.12f).Bone(P(0,.93f,-.44f),P(0,1.22f,-.67f),.150f,.086f,.14f).Eggs(.10f,.74f,-.36f,.09f,.17f,.12f,.08f).Eggs(.10f,.78f,.38f,.10f,.17f,.13f,.08f);
            c.Cast(m,tan,.044f,false,p =>
            {
                if((p.X*p.X)/.020f+(p.Y-.90f)*(p.Y-.90f)/.030f<1 && p.Z>.44f) return white;
                if(p.Z<-.38f) { float up=(p.Y-.85f)/.35f,front=-.44f-.23f*up; if(p.Z<front-.03f && (up>.12f && up<.36f || up>.60f && up<.84f)) return white; return p.Y<.68f?white:tan; }
                return p.Y<.76f+.04f*(float)Math.Sin(p.Z*9)?white:tan;
            });
            m.Tube(new[]{P(0,.99f,.56f),P(0,.95f,.63f),P(0,.88f,.645f)},(t,u) => .036f-.02f*t,8,5,(t,u) => t>.6f?dark:tan);
            new Clay().Egg(0,1.31f,-.70f,.088f,.095f,.105f).Bone(P(0,1.29f,-.77f),P(0,1.225f,-.96f),.068f,.040f,.06f).Eggs(.045f,1.25f,-.74f,.045f,.055f,.07f,.04f).Cast(m,tan,.022f,false,p => p.Y<1.245f && p.Z>-.90f?white:p.Z<-.90f && p.Y>1.235f || Math.Abs(p.X)>.062f && p.Y<1.29f && p.Z>-.76f?dark:tan);
            m.Ball(0,1.222f,-.995f,.026f,.022f,.018f,Ink); Eyes(m,.080f,1.325f,-.765f,.025f);
            new Clay().Bone(P(.065f,1.38f,-.64f),P(.150f,1.50f,-.60f),.030f,.012f,.02f).Egg(.115f,1.45f,-.645f,.020f,.050f,.022f,-.012f).Cast(m,tan,.013f,true,p => p.Z<-.632f?white:tan);
            if(horns) for(int s=-1;s<=1;s+=2)
            {
                m.Tube(new[]{P(s*.045f,1.38f,-.715f),P(s*.080f,1.52f,-.735f),P(s*.105f,1.65f,-.725f),P(s*.085f,1.73f,-.665f),P(s*.055f,1.735f,-.625f)},(t,u) => (.030f*(1-t)+.005f)*(1+.10f*(float)Math.Sin(t*60)),8,16,(t,u) => dark);
                m.Tube(new[]{P(s*.082f,1.55f,-.74f),P(s*.092f,1.595f,-.80f),P(s*.098f,1.65f,-.825f)},(t,u) => .017f*(1-t)+.004f,6,5,(t,u) => dark);
            }
            return m;
        }
        public static Model PronghornLeg()
        {
            var m=new Model{round=true};
            new Clay().Bone(P(0,.09f,0),P(0,-.14f,.01f),.080f,.045f).Bone(P(0,-.14f,.01f),P(0,-.32f,.018f),.042f,.027f,.04f).Egg(0,-.31f,.016f,.033f,.036f,.035f,.02f).Bone(P(0,-.32f,.018f),P(0,-.585f,0),.024f,.021f,.02f).Cast(m,0xc58248,.029f,false,p => p.X*(p.X>0?1:-1)<.012f && p.Y<0 || p.Y<-.30f?0xecd9b4:0xc58248);
            new Clay().Eggs(.017f,-.620f,-.012f,.022f,.044f,.036f,.006f).Slice(P(0,-.658f,0),P(0,-1,0)).Cast(m,0x33241f,.016f);
            return m;
        }
    }
}
