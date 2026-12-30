using System;
using static DryCreek.Model;
using V=System.Numerics.Vector3;

namespace DryCreek
{
    public enum Fowl { Meadowlark,Bluebird,Goldfinch,Robin,Magpie,Raven,Vulture,Hawk,Quail,Duck,Goose,Roadrunner }

    // Small wild things: birds, bugs and whatever darts off through the grass. Noses point along -Z.
    // Birds stand with their feet at 0. In the air the same bird is one body and two wings, hinged at Shoulder.
    public static class Critters
    {
        sealed class Plumage
        {
            public int back,belly,head,wing,tip,beak=0x3a3230; public float size=1,tail=.10f,neck=.05f,bill=.030f,span=.17f,chord=.085f,leg=.045f,plump=1; public bool soars;
        }
        static readonly Plumage[] all={
            new(){back=0x8a6a45,belly=0xf2c53a,head=0x9a7a50,wing=0x7a5c3e,tip=0x5a4432,size=1.05f},
            new(){back=0x3f7fc4,belly=0xc9744a,head=0x4a90d4,wing=0x3a74b8,tip=0x2c4a72},
            new(){back=0xf0c838,belly=0xf7dc62,head=0xf0c838,wing=0x35302c,tip=0xf4efe0,beak=0xe08a4a,size=.88f},
            new(){back=0x6a5c50,belly=0xc95f34,head=0x3f3834,wing=0x5f5248,tip=0x453b34,beak=0xe2b04a,size=1.08f},
            new(){back=0x23262e,belly=0xf4f1ea,head=0x1f2128,wing=0x2a4a66,tip=0xf0eee8,size=1.35f,tail=.24f},
            new(){back=0x24242c,belly=0x2a2a34,head=0x202028,wing=0x26262f,tip=0x1b1b22,size=1.9f,tail=.12f,bill=.045f,span=.23f,chord=.10f,soars=true},
            new(){back=0x3a2c28,belly=0x33272a,head=0xb8483e,wing=0x35292a,tip=0x8f857c,beak=0xe9dcc0,size=2.9f,tail=.12f,neck=.030f,span=.31f,chord=.125f,soars=true},
            new(){back=0x7a5232,belly=0xecdcc0,head=0x6f4a2e,wing=0x7a5434,tip=0x4e382a,size=2.3f,tail=.12f,span=.25f,chord=.12f,soars=true},
            new(){back=0x7f8792,belly=0xcdb48c,head=0x3a3436,wing=0x8a7660,tip=0x6a5b4c,size=1.25f,tail=.055f,plump=1.28f,leg=.05f,span=.12f},
            new(){back=0x8a7a66,belly=0xb9ab96,head=0x2f7a55,wing=0x8d8272,tip=0x3a5a8c,beak=0xe8b83e,size=1.75f,tail=.07f,neck=.075f,bill=.050f,plump=1.12f,span=.19f},
            new(){back=0x7c6a56,belly=0xd6c8b2,head=0x2a2626,wing=0x6f5f4e,tip=0x463c34,size=2.6f,tail=.07f,neck=.13f,bill=.04f,span=.25f,chord=.10f},
            new(){back=0x7a6248,belly=0xe6d8bc,head=0x5a4434,wing=0x6f5840,tip=0xe8dcc4,size=1.8f,tail=.24f,neck=.07f,bill=.060f,leg=.105f,span=.12f}};

        public static float Size(Fowl f) => all[(int)f].size;
        public static bool Soars(Fowl f) => all[(int)f].soars;
        // Where the wings are hinged, for the right side.
        public static V Shoulder(Fowl f) { var k=all[(int)f]; return P(.030f*k.plump,.125f+k.leg-.045f,-.020f)*k.size; }
        static int Shade(int c,float by) => by>=0?Mix(c,0xffffff,by):Mix(c,0x000000,-by);

        public static Model Bird(Fowl f,bool flying)
        {
            var k=all[(int)f]; var m=new Model{round=true}; float up=k.leg-.045f,s=k.size,fat=k.plump; const float cell=.0155f;
            var body=new Clay(); V chest=P(0,.105f+up,-.030f),rump=P(0,.100f+up,.055f),skull=P(0,.150f+up+(flying?-.022f:0)+k.neck*(flying?.10f:.72f),-.075f-k.neck*(flying?.95f:.30f));
            body.Egg(0,.102f+up,.0f,.050f*fat,.053f*fat,.086f).Egg(0,.112f+up,-.035f,.046f*fat,.050f*fat,.050f,.05f).Bone(chest+P(0,.02f,-.015f),skull,.036f,.026f,.04f);
            body.Cast(m,k.back,cell,false,p => p.Y<.098f+up+.10f*Math.Max(0,-p.Z-.02f)?k.belly:p.Z<skull.Z+.035f && p.Y>skull.Y-.040f?k.head:k.back);
            new Clay().Egg(skull.X,skull.Y,skull.Z,.034f,.034f,.038f).Cast(m,k.head,.012f,false,p =>
                f==Fowl.Goldfinch && p.Y>skull.Y+.012f && p.Z<skull.Z+.004f?0x2b2726:f==Fowl.Quail && p.Y<skull.Y-.006f && p.Z<skull.Z?0x262224:f==Fowl.Goose && Math.Abs(p.X)>.016f && p.Y<skull.Y?0xf4f0e8:k.head);
            // Collars and bibs.
            if(f==Fowl.Meadowlark) new Clay().Egg(0,.118f+up,-.066f,.028f,.018f,.022f).Cast(m,0x2c2624,.010f);
            if(f==Fowl.Duck) m.Loft(0,new[]{(skull.Y-.044f,skull.Z+.018f,.031f,.031f),(skull.Y-.034f,skull.Z+.015f,.031f,.031f)},0xf4efe6,12);
            V nose=skull+P(0,-.004f,-.034f);
            if(f is Fowl.Duck or Fowl.Goose) new Clay().Egg(nose.X,nose.Y-.004f,nose.Z-k.bill*.45f,.016f,.008f,k.bill*.70f).Cast(m,k.beak,.008f);
            else if(f is Fowl.Hawk or Fowl.Vulture) new Clay().Bone(nose+P(0,.002f,.006f),nose+P(0,.0f,-k.bill*.55f),.013f,.009f).Bone(nose+P(0,0,-k.bill*.55f),nose+P(0,-.016f,-k.bill*.75f),.008f,.003f,.006f).Cast(m,k.beak,.007f);
            else m.Rod(nose+P(0,0,.010f),nose+P(0,-.003f,-k.bill),.0100f,.0012f,k.beak,8);
            foreach(int i in new[]{-1,1}) { m.Ball(i*.0285f,skull.Y+.007f,skull.Z-.013f,.0072f,.0085f,.0085f,0x17121a); m.Ball(i*.0345f,skull.Y+.0105f,skull.Z-.0165f,.0024f,.0026f,.0026f,0xffffff); }
            // Tail feathers, spread in flight.
            float open=flying?.30f:.09f,lift=f==Fowl.Roadrunner && !flying?.35f:-.10f;
            for(int i=-2;i<=2;i++)
            {
                float a=i*open; V from=rump+P(i*.006f,.004f-.002f*Math.Abs(i),.015f),way=P((float)Math.Sin(a),lift,(float)Math.Cos(a)),tip=from+way*(k.tail*(1-.05f*Math.Abs(i)*(f==Fowl.Magpie?3.4f:1))),side=P((float)Math.Cos(a),0,-(float)Math.Sin(a))*.0125f;
                Feather(m,from,tip,side,Shade(k.wing,i%2==0?-.05f:.05f),Math.Abs(i)==2 && f is Fowl.Magpie or Fowl.Roadrunner or Fowl.Quail?k.tip:Shade(k.wing,-.12f));
            }
            if(f==Fowl.Quail) for(int i=0;i<2;i++) { V top=skull+P(0,.030f,-.012f); m.Rod(top,top+P(0,.030f,-.014f),.0022f,.0030f,0x262224,5); m.Ball(0,top.Y+.034f,top.Z-.020f,.006f,.010f,.006f,0x262224); }
            if(f==Fowl.Roadrunner) for(int i=0;i<4;i++) { V top=skull+P(0,.026f-.003f*i,-.008f+i*.012f); m.Rod(top,top+P(0,.026f,.016f),.006f,.001f,i%2==0?0x3f3028:0x7a6248,5); }
            if(!flying)
            {
                // Folded wings lie along the back with their tips crossed over the tail.
                new Clay().Eggs(.040f*fat,.114f+up,.016f,.017f,.034f,.068f).Eggs(.024f*fat,.112f+up,.078f,.011f,.016f,.045f,.03f).Cast(m,k.wing,.0125f,false,p => p.Z>.062f?k.tip:p.Y>.132f+up?Shade(k.wing,.07f):k.wing);
                int shin=f is Fowl.Duck or Fowl.Goose?0xe08a3a:f==Fowl.Robin?0xc09050:0x5a4a42;
                if(f!=Fowl.Duck) foreach(int i in new[]{-1,1})
                {
                    V hip=P(i*.018f,.065f+up,.004f),foot=P(i*.020f,.004f,-.004f); m.Rod(hip,foot,.0052f,.0032f,shin,6);
                    foreach(float t in new[]{-.5f,0,.5f}) m.Rod(foot,foot+P(t*.026f,-.002f,-.022f),.0030f,.0018f,shin,4); m.Rod(foot,foot+P(0,-.002f,.014f),.0028f,.0016f,shin,4);
                }
            }
            for(int i=0;i<m.points.Count;i++) m.points[i]*=s;
            return m;
        }
        static void Feather(Model m,V from,V tip,V side,int color,int end)
        {
            V mid=V.Lerp(from,tip,.72f),n=V.Normalize(V.Cross(side,tip-from)); if(n.Y<0) n=-n;
            m.Skin(from-side*.5f,from+side*.5f,mid+side,n,n,n,color); m.Skin(from-side*.5f,mid+side,mid-side,n,n,n,color); m.Skin(mid-side,mid+side,tip,n,n,n,end);
        }

        // One open wing, reaching out along X from its hinge. Side is 1 for the right.
        public static Model Wing(Fowl f,int side)
        {
            var k=all[(int)f]; var m=new Model{round=true}; const int n=6; var lead=new V[n+1]; var trail=new V[n+1]; bool fingers=k.soars;
            float L=k.span*1.22f,C=k.chord*1.25f;
            for(int i=0;i<=n;i++)
            {
                float t=i/(float)n,x=t*L,front=-C*(.42f+.20f*(float)Math.Sin(t*3.1416f*.8f))+C*.55f*t*t,wide=C*(1.02f-.22f*t-(fingers?.10f:.46f)*t*t*t),bow=.10f*L*(float)Math.Sin(t*2.4f)*.6f;
                lead[i]=P(side*x,bow,front); trail[i]=P(side*x,bow-.004f,front+wide);
            }
            V up=V.UnitY; int covert=Shade(k.wing,.06f);
            for(int i=0;i<n;i++)
            {
                V a=lead[i],b=lead[i+1],c=trail[i+1],d=trail[i]; V Mid(V p,V q,float t) => V.Lerp(p,q,t);
                V n0=V.Normalize(up+P(side*-.25f+side*.5f*i/n,0,-.35f)),n1=V.Normalize(up+P(side*.2f*i/n,0,.25f));
                void Strip(float from,float to,int color) { V e=Mid(a,d,from),g=Mid(b,c,from),h=Mid(b,c,to),j=Mid(a,d,to); m.Skin(e,g,h,V.Lerp(n0,n1,from),V.Lerp(n0,n1,from),V.Lerp(n0,n1,to),color); m.Skin(e,h,j,V.Lerp(n0,n1,from),V.Lerp(n0,n1,to),V.Lerp(n0,n1,to),color); }
                Strip(0,.45f,covert); Strip(.45f,1,f is Fowl.Magpie && i>=3 || f==Fowl.Vulture?k.tip:f==Fowl.Goldfinch?(i%2==0?k.wing:Shade(k.wing,.12f)):Shade(k.wing,i%2==0?-.10f:-.18f));
            }
            m.Tube(new[]{lead[0],lead[2],lead[4],lead[6]},(t,u) => .007f*(1.1f-.7f*t),6,6,(t,u) => covert);
            // Feathers at the tip: long separate fingers on anything that soars.
            int count=fingers?5:4; for(int i=0;i<count;i++)
            {
                float t=i/(count-1f); V from=V.Lerp(lead[n],trail[n],t*.86f+.06f)-P(side*.012f,0,0); float a=.05f+t*(fingers?1.05f:1.25f),l=(fingers?.105f:.060f)*(L/.23f)*(1-.28f*t);
                V tip=from+P(side*(float)Math.Cos(a)*l,.012f*(1-t),(float)Math.Sin(a)*l),wide=P(-(float)Math.Sin(a)*side,0,(float)Math.Cos(a))*(fingers?.0095f:.0135f)*(L/.21f);
                Feather(m,from,tip,wide,Shade(k.wing,-.08f),f==Fowl.Goldfinch || f==Fowl.Vulture?Shade(k.wing,-.15f):k.tip);
            }
            for(int i=0;i<m.points.Count;i++) m.points[i]*=k.size;
            return m;
        }

        // ---- A jackrabbit: ears up at rest, or stretched out in mid bound.
        public static Model Rabbit(bool bound)
        {
            const int fur=0xb08d64,pale=0xeadcc2,dark=0x3a2c28; var m=new Model{round=true}; var c=new Clay();
            V head=bound?P(0,.235f,-.225f):P(0,.315f,-.130f);
            if(bound)
            {
                c.Bone(P(0,.185f,-.13f),P(0,.190f,.12f),.066f,.082f).Bone(P(0,.200f,-.14f),head,.055f,.045f,.04f);
                c.Bones(P(.040f,.165f,-.13f),P(.036f,.060f,-.265f),.028f,.013f,.03f).Bones(P(.055f,.175f,.13f),P(.060f,.105f,.255f),.052f,.022f,.03f).Bones(P(.060f,.105f,.255f),P(.058f,.050f,.345f),.021f,.015f,.02f);
            }
            else
            {
                c.Egg(0,.150f,.050f,.092f,.120f,.115f).Egg(0,.190f,-.050f,.070f,.095f,.075f,.06f).Bone(P(0,.22f,-.07f),head,.055f,.046f,.05f);
                c.Eggs(.070f,.095f,.055f,.040f,.070f,.075f,.03f).Eggs(.066f,.020f,.000f,.024f,.021f,.085f,.02f).Bones(P(.036f,.150f,-.085f),P(.034f,.020f,-.110f),.022f,.017f,.03f);
            }
            c.Egg(head.X,head.Y,head.Z,.050f,.052f,.062f,.02f).Egg(head.X,head.Y-.012f,head.Z-.052f,.030f,.028f,.030f,.03f).Eggs(.026f,head.Y-.016f,head.Z-.030f,.024f,.022f,.030f,.02f);
            c.Cast(m,fur,.0175f,false,p => p.Y<(bound?.150f:.070f) && Math.Abs(p.X)<.045f || (p-head).Length()<.075f && p.Y<head.Y-.022f?pale:N(p)>.60f?Shade(fur,-.09f):fur);
            // Long ears with black tips, laid back when it runs.
            foreach(int s in new[]{-1,1})
            {
                V root=head+P(s*.022f,.040f,.018f),way=bound?P(s*.10f,.30f,.90f):P(s*.16f,1,.16f); way=V.Normalize(way); V tip=root+way*.185f;
                m.Tube(new[]{root,V.Lerp(root,tip,.45f)+P(s*.006f,.004f,0),tip},(t,u) => .024f*(float)Math.Sin(.55+t*2.45)*(.42f+.58f*Math.Abs((float)Math.Cos(u*6.2832f))),10,9,(t,u) => t>.80f?dark:u>.55f && u<.95f?0xd9a58c:fur);
                m.Ball(s*.043f,head.Y+.012f,head.Z-.018f,.0110f,.0135f,.0135f,0x1a1416); m.Ball(s*.0520f,head.Y+.0175f,head.Z-.0235f,.0035f,.004f,.004f,0xffffff);
            }
            m.Ball(0,head.Y-.004f,head.Z-.082f,.009f,.007f,.007f,0x5a3a38); m.Ball(0,bound?.225f:.120f,bound?.205f:.165f,.036f,.036f,.034f,0xf8f2e6);
            return m;
        }
        static float N(V p) => Country.Drift(p.X*28+40,p.Z*28+p.Y*21+40,71);

        // ---- Prairie dogs stand up to see who is coming.
        public static Model PrairieDog()
        {
            const int fur=0xcfa063,pale=0xf0dcb4; var m=new Model{round=true}; V head=P(0,.300f,-.022f);
            new Clay().Egg(0,.105f,.010f,.080f,.105f,.078f).Bone(P(0,.15f,.0f),P(0,.24f,-.004f),.066f,.052f,.05f).Egg(head.X,head.Y,head.Z,.052f,.047f,.056f,.03f).Egg(0,head.Y-.012f,head.Z-.046f,.028f,.022f,.024f,.025f)
                .Eggs(.042f,head.Y+.030f,head.Z+.022f,.014f,.013f,.010f,.012f).Eggs(.048f,.012f,-.040f,.022f,.015f,.040f,.02f).Bones(P(.052f,.200f,-.020f),P(.024f,.160f,-.080f),.020f,.012f,.02f)
                .Cast(m,fur,.0165f,false,p => p.Z<-.028f && p.Y<.245f && Math.Abs(p.X)<.046f?pale:N(p)>.62f?Shade(fur,-.08f):fur);
            m.Tube(new[]{P(0,.030f,.075f),P(0,.022f,.130f),P(0,.030f,.175f)},(t,u) => .018f*(1.1f-.5f*t),7,4,(t,u) => t>.7f?0x4a3428:fur);
            foreach(int s in new[]{-1,1}) { m.Ball(s*.040f,head.Y+.010f,head.Z-.030f,.010f,.012f,.012f,0x1a1416); m.Ball(s*.047f,head.Y+.015f,head.Z-.036f,.0032f,.0036f,.0036f,0xffffff); }
            m.Ball(0,head.Y-.004f,head.Z-.072f,.010f,.008f,.007f,0x33241f); m.Box(0,head.Y-.032f,head.Z-.062f,.014f,.014f,.004f,0xfff8e4);
            return m;
        }
        // The heap of dirt round a burrow.
        public static Model Burrow(int kind)
        {
            var m=new Model{rocky=false}; const int rings=5,around=16; int soil=0xc48a50;
            float Lump(int i) => 1+.13f*(float)Math.Sin(i*1.9f+kind*2.1f)+.07f*(float)Math.Sin(i*3.7f+kind);
            V At(int r,int i) { float a=i*6.28318f/around,q=r/(float)rings,rad=.10f+.50f*q*Lump(i%around),h=.17f*(1-q*q)*(1+.25f*(float)Math.Sin(a+kind)); return P((float)Math.Cos(a)*rad,h-.03f*q,(float)Math.Sin(a)*rad); }
            V Up(int r,int i) { float a=i*6.28318f/around; return V.Normalize(P((float)Math.Cos(a)*.55f*(r+.3f)/rings,1,(float)Math.Sin(a)*.55f*(r+.3f)/rings)); }
            m.round=true;
            for(int r=0;r<rings;r++) for(int i=0;i<around;i++)
            {
                int c=Shade(soil,((i*7+r*3+kind)%5-2)*.03f); m.Skin(At(r,i),At(r+1,i),At(r+1,i+1),Up(r,i),Up(r+1,i),Up(r+1,i+1),c); m.Skin(At(r,i),At(r+1,i+1),At(r,i+1),Up(r,i),Up(r+1,i+1),Up(r,i+1),c);
            }
            for(int i=0;i<around;i++) { V down=P(0,.02f,0); m.Skin(At(0,i),At(0,i+1),down,V.UnitY,V.UnitY,V.UnitY,0x2c1c18); }
            for(int i=0;i<6;i++) { float a=i*1.05f+kind; m.Ball((float)Math.Cos(a)*.44f,.035f,(float)Math.Sin(a)*.44f,.030f+.008f*(i%3),.022f,.028f,Shade(soil,.12f)); }
            return m;
        }

        // ---- A fence lizard, flat to the ground.
        public static Model Lizard(int kind)
        {
            int skin=kind%2==0?0x9a7b52:0x7f8a5a,spot=kind%2==0?0x4a3a2c:0x3f4a34; var m=new Model{round=true};
            new Clay().Egg(0,.028f,0,.026f,.017f,.062f).Egg(0,.036f,-.075f,.020f,.015f,.027f,.02f).Egg(0,.033f,-.100f,.012f,.009f,.012f,.012f)
                .Bones(P(.018f,.026f,-.038f),P(.056f,.022f,-.052f),.009f,.006f,.01f).Bones(P(.056f,.022f,-.052f),P(.060f,.004f,-.070f),.006f,.004f).Bones(P(.018f,.026f,.040f),P(.058f,.024f,.034f),.010f,.007f,.01f).Bones(P(.058f,.024f,.034f),P(.066f,.004f,.052f),.006f,.004f)
                .Cast(m,skin,.0085f,false,p => Math.Abs(p.X)<.018f && ((p.Z*42+20)%1<.40f)?spot:p.Y<.018f?0x5a86a8:skin);
            m.Tube(new[]{P(0,.028f,.055f),P(.012f,.018f,.105f),P(-.006f,.010f,.155f),P(-.020f,.007f,.200f)},(t,u) => .015f*(1-t)+.002f,7,9,(t,u) => (t*9)%1<.4f?spot:skin);
            foreach(int s in new[]{-1,1}) m.Ball(s*.015f,.044f,-.085f,.0045f,.0050f,.0050f,0x17121a);
            return m;
        }

        // ---- Bugs ----
        static readonly (int wing,int edge)[] butterflies={(0xf08a24,0x2a2024),(0xf6d84a,0x3a2e22),(0x6aa8e4,0x2c3a58),(0xf4f0e4,0x55505a),(0xc8503a,0x2a2024),(0xb8a98c,0x7d6c56)};
        public const int Butterflies=5;     // The last pattern is a moth.
        public static Model Flutter(int kind,int side)
        {
            var (wing,edge)=butterflies[kind]; var m=new Model{round=true}; V up=V.UnitY;
            void Pane(V[] rim,float inner,int color,int border)
            {
                V mid=default; foreach(var p in rim) mid+=p/rim.Length; mid=V.Lerp(mid,P(side*.004f,0,0),.25f);
                for(int i=0;i<rim.Length;i++) { V a=rim[i],b=rim[(i+1)%rim.Length],c=V.Lerp(mid,a,inner),d=V.Lerp(mid,b,inner); m.Skin(mid,c,d,up,up,up,color); m.Skin(c,a,b,up,up,up,border); m.Skin(c,b,d,up,up,up,border); }
            }
            V S(float x,float z) => P(side*x,0,z);
            Pane(new[]{S(.004f,-.010f),S(.040f,-.062f),S(.072f,-.058f),S(.076f,-.028f),S(.050f,.004f),S(.004f,.008f)},.76f,wing,edge);
            Pane(new[]{S(.004f,.004f),S(.048f,.004f),S(.060f,.026f),S(.040f,.054f),S(.018f,.046f)},.72f,Mix(wing,0xffffff,.12f),edge);
            if(kind!=3) { m.Ball(side*.060f,.001f,-.044f,.0045f,.0015f,.0045f,0xfff6e0); m.Ball(side*.042f,.001f,.032f,.0045f,.0015f,.0045f,0xfff6e0); }
            return m;
        }
        public static Model Midge() { var m=new Model{round=true}; m.Tube(new[]{P(0,0,-.028f),P(0,.002f,0),P(0,-.003f,.040f)},(t,u) => .0065f*(1-.5f*t),6,5,(t,u) => 0x2a2024); foreach(int s in new[]{-1,1}) m.Rod(P(s*.002f,.003f,-.028f),P(s*.014f,.012f,-.050f),.0010f,.0010f,0x2a2024,4); return m; }
        public static Model Dragonfly(int kind)
        {
            int c=kind%2==0?0x2f8fc8:0xc8482e; var m=new Model{round=true}; m.Ball(0,0,-.040f,.015f,.013f,.012f,Mix(c,0x101014,.45f)); m.Ball(0,0,-.018f,.012f,.012f,.018f,c);
            m.Tube(new[]{P(0,0,0),P(0,.002f,.050f),P(0,0,.110f)},(t,u) => .0062f*(1.1f-.45f*t),6,10,(t,u) => (t*7)%1<.3f?Mix(c,0x101014,.5f):c); return m;
        }
        public static Model Gauze()
        {
            var m=new Model{round=true}; V up=V.UnitY; foreach(int s in new[]{-1,1}) foreach(float z in new[]{-.022f,-.004f}) { V a=P(s*.006f,.004f,z),b=P(s*.085f,.010f,z-.016f+(z>-.01f?.020f:0)),c=P(s*.092f,.010f,z+(z>-.01f?.018f:0)),d=P(s*.040f,.006f,z+.012f); m.Skin(a,b,c,up,up,up,0xdfeef4); m.Skin(a,c,d,up,up,up,0xcfe2ec); } return m;
        }
        public static Model Hopper(int kind)
        {
            int c=kind%3==0?0x8fae3e:kind%3==1?0xb59a58:0x9a7444; var m=new Model{round=true};
            new Clay().Egg(0,.022f,.004f,.011f,.011f,.038f).Egg(0,.026f,-.032f,.010f,.012f,.012f,.01f).Cast(m,c,.0065f); foreach(int s in new[]{-1,1}) { m.Rod(P(s*.012f,.020f,.006f),P(s*.017f,.050f,.034f),.0045f,.0026f,Shade(c,-.12f),5); m.Rod(P(s*.017f,.050f,.034f),P(s*.016f,.004f,.052f),.0020f,.0016f,Shade(c,-.25f),4); m.Ball(s*.008f,.031f,-.038f,.0032f,.004f,.003f,0x1a1416); }
            return m;
        }

        // A trout, caught at the top of its jump.
        public static Model Trout()
        {
            const int back=0x6f8a5a,side=0xd9c7a2; var m=new Model{round=true}; var way=new V[7]; for(int i=0;i<7;i++) { float t=i/6f-.5f; way[i]=P(0,-.55f*t*t,t*.34f); }
            m.Tube(way,(t,u) => .052f*(float)Math.Pow(Math.Sin(.30+t*2.55),.8)*(.60f+.40f*Math.Abs((float)Math.Sin(u*6.2832f))),12,16,(t,u) => { float up=(float)Math.Sin(u*6.2832f); return Math.Abs(up)<.22f?0xd98a78:up>0?(((int)(t*19)+(int)(u*23))%4==0?0x3a4630:back):side; });
            V end=way[6]; foreach(int s in new[]{-1,1}) { m.Skin(end+P(0,0,-.02f),end+P(0,s*.062f-.03f,.055f),end+P(0,-.012f,.030f),V.UnitX,V.UnitX,V.UnitX,back); m.Ball(s*.022f,-.108f,-.140f,.007f,.008f,.008f,0x17121a); }
            m.Skin(way[3]+P(0,.045f,-.03f),way[3]+P(0,.090f,.025f),way[3]+P(0,.045f,.045f),V.UnitX,V.UnitX,V.UnitX,back); return m;
        }
        // A ring spreading on the water.
        public static Model Ring()
        {
            var m=new Model{round=true}; const int n=26; for(int i=0;i<n;i++) { V At(float r,int k) => P(r*(float)Math.Cos(k*6.28318f/n),0,r*(float)Math.Sin(k*6.28318f/n)); m.Skin(At(.90f,i),At(1,i),At(1,i+1),V.UnitY,V.UnitY,V.UnitY,0xe6f4f2); m.Skin(At(.90f,i),At(1,i+1),At(.90f,i+1),V.UnitY,V.UnitY,V.UnitY,0xe6f4f2); } return m;
        }

        // Where prairie dogs have dug in: open, level ground away from everything. The same places in every game.
        static (float x,float z)[] towns;
        public static (float x,float z)[] Colonies
        {
            get
            {
                if(towns!=null) return towns; var found=new System.Collections.Generic.List<(float x,float z)>();
                for(int i=0;i<1400 && found.Count<7;i++)
                {
                    float x=-108+RanchLand.Noise(i,3,611)*840,z=-168+RanchLand.Noise(i,7,612)*352; if(!Country.Free(x,z,4.2f) || Country.RoadDistance(x,z)>34 && Country.TrailDistance(x,z)>30) continue;
                    if(found.Exists(o => (o.x-x)*(o.x-x)+(o.z-z)*(o.z-z)<130*130)) continue;
                    float mid=Country.Ground(x,z); bool good=true; for(int k=0;k<8 && good;k++) { float a=k*.7854f,u=x+4*(float)Math.Cos(a),v=z+4*(float)Math.Sin(a); good=Math.Abs(Country.Ground(u,v)-mid)<1.1f && !Country.Blocked(u,v); }
                    if(good) found.Add((x,z));
                }
                return towns=found.ToArray();
            }
        }
        // The burrows of one town, each on clear ground.
        public const int Burrows=7;
        public static (float x,float z)[] Dig(int town)
        {
            var (x,z)=Colonies[town]; var all=new (float,float)[Burrows];
            for(int i=0;i<Burrows;i++)
            {
                float a=i*2.39996f+town,r=.6f+1.55f*(float)Math.Sqrt(i)+.4f*RanchLand.Noise(i,town,613),u=x+r*(float)Math.Cos(a),v=z+r*(float)Math.Sin(a);
                for(int k=0;k<12 && Country.Blocked(u,v);k++) { a+=.4f; u=x+r*(float)Math.Cos(a); v=z+r*(float)Math.Sin(a); }
                all[i]=(u,v);
            }
            return all;
        }
    }
}
