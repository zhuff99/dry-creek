using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Frontier buildings, put up board by board. Each is made facing south with the middle of its front at zero,
    // then turned into place. Sides are 0 front, 1 back, 2 left and 3 right.
    public static partial class TownBuild
    {
        const int Raw=0x8f6d4b,Old=0x7c6a58,Pale=0xb59a78,Ink=0x2e2426,Iron=0x3b3a40,Glass=0x4f6670,Curtain=0xd8c9ac,Mortar=0xb7a48c,Shake=0x7a6552,Lamplight=0xffca6d,Coal=0xff7626;

        // The top of each building's chimney, once it has been built.
        public static readonly V[] Flues=new V[64];
        [ThreadStatic] static V flue;
        static V At(int side,float plane,float u,float y,float o) => side switch { 0=>P(u,y,plane-o),1=>P(u,y,plane+o),2=>P(plane-o,y,u),_=>P(plane+o,y,u) };
        static V Out(int side) => side switch { 0=>-V.UnitZ,1=>V.UnitZ,2=>-V.UnitX,_=>V.UnitX };
        // A squared piece of trim that stands off a wall.
        static void Trim(Model m,int side,float plane,float u,float y,float w,float h,float near,float far,int c,float roll=0)
        {
            var p=At(side,plane,u,y,(near+far)/2); float t=far-near;
            if(side<2) m.Box(p.X,p.Y,p.Z,w,h,t,c,0,0,roll); else m.Box(p.X,p.Y,p.Z,t,h,w,c,roll);
        }
        static int Worn(Model m,int color,float much=.2f) => m.Rand(0,1)<.5f?Mix(color,0x8c7b69,m.Rand(0,much)):Mix(color,0x3a2c26,m.Rand(0,much*.7f));

        // How wide a wall is at each height, so gables can be boarded too.
        static Func<float,(float a,float b)> Flat(float a,float b) => _=>(a,b);
        static Func<float,(float a,float b)> Peak(float a,float b,float eave,float ridge) => y => { float t=Math.Max(0,Math.Min(1,(y-eave)/(ridge-eave)))*.5f*(b-a); return (a+t,b-t); };

        static void Lapped(Model m,int side,float plane,float y0,float y1,Func<float,(float a,float b)> span,int color,float course=.205f)
        {
            int n=Math.Max(1,(int)Math.Round((y1-y0)/course)); float h=(y1-y0)/n;
            for(int k=0;k<n;k++)
            {
                float y=y0+k*h; var lo=span(y); var hi=span(y+h);
                float wide=lo.b-lo.a; if(wide<.05f) continue;
                for(float s=0;s<1;)
                {
                    float e=Math.Min(1,s+m.Rand(2.3f,4.2f)/wide); if(e>.82f) e=1;
                    int c=Worn(m,color);
                    float A(float t) => lo.a+wide*t; float B(float t) => hi.a+(hi.b-hi.a)*t;
                    m.Plank(At(side,plane,A(s),y,.05f),At(side,plane,A(e),y,.05f),At(side,plane,B(e),y+h,.016f),At(side,plane,B(s),y+h,.016f),c,Out(side));
                    m.Plank(At(side,plane,A(s),y,.05f),At(side,plane,A(e),y,.05f),At(side,plane,A(e),y,-.01f),At(side,plane,A(s),y,-.01f),Mix(c,Ink,.55f),-V.UnitY);
                    s=e;
                }
            }
        }
        // Upright boards with a batten over each joint.
        static void Batten(Model m,int side,float plane,float y0,float y1,Func<float,(float a,float b)> span,int color)
        {
            var foot=span(y0); float wide=foot.b-foot.a; int n=Math.Max(1,(int)Math.Round(wide/.31f)); float w=wide/n;
            float Top(float u) { float lo=y0,hi=y1; for(int i=0;i<12;i++) { float mid=(lo+hi)/2; var s=span(mid); if(u>=s.a-.001f && u<=s.b+.001f) lo=mid; else hi=mid; } return lo; }
            for(int i=0;i<n;i++)
            {
                float a=foot.a+i*w,b=a+w,ta=Top(a),tb=Top(b);
                m.Plank(At(side,plane,a,y0,.022f),At(side,plane,b,y0,.022f),At(side,plane,b,tb,.022f),At(side,plane,a,ta,.022f),Worn(m,color,.26f),Out(side));
                if(i>0 && ta>y0+.1f)
                {
                    int c=Worn(m,Mix(color,Ink,.10f));
                    m.Plank(At(side,plane,a-.035f,y0,.055f),At(side,plane,a+.035f,y0,.055f),At(side,plane,a+.035f,ta,.055f),At(side,plane,a-.035f,ta,.055f),c,Out(side));
                    V along=side<2?V.UnitX:V.UnitZ;
                    for(int s=-1;s<=1;s+=2) m.Plank(At(side,plane,a+s*.035f,y0,.055f),At(side,plane,a+s*.035f,y0,0),At(side,plane,a+s*.035f,ta,0),At(side,plane,a+s*.035f,ta,.055f),c,along*s);
                }
            }
        }
        static void Brick(Model m,int side,float plane,float y0,float y1,float a,float b,int color,float w=.44f,float h=.145f,bool stone=false)
        {
            m.Plank(At(side,plane,a,y0,.004f),At(side,plane,b,y0,.004f),At(side,plane,b,y1,.004f),At(side,plane,a,y1,.004f),stone?0x7d7468:Mortar,Out(side));
            int rows=(int)Math.Round((y1-y0)/h); h=(y1-y0)/rows;
            for(int k=0;k<rows;k++)
                for(float u=a-(k%2==0?0:w/2);u<b-.03f;)
                {
                    float wide=stone?w*m.Rand(.6f,1.45f):w,l=Math.Max(a,u),r=Math.Min(b,u+wide)-.022f,lo=y0+k*h+.011f,hi=y0+(k+1)*h-.011f,o=stone?m.Rand(.015f,.05f):m.Rand(.012f,.02f);
                    if(r-l>.04f)
                    {
                        int c=stone?Mix(color,m.Rand(0,1)<.5f?0x6e665d:0xc2b49b,m.Rand(0,.45f)):Mix(color,m.Rand(0,1)<.4f?0x5a3430:0xb87a5c,m.Rand(0,.4f));
                        m.Plank(At(side,plane,l,lo,o),At(side,plane,r,lo,o),At(side,plane,r,hi,o),At(side,plane,l,hi,o),c,Out(side));
                    }
                    u+=wide;
                }
        }

        // A sloping sheet of split shingles from the low edge up to the ridge, on a board deck.
        static void Shingles(Model m,V lowA,V lowB,V highB,V highA,int color,float row=.33f,bool boards=false)
        {
            V up=highA-lowA,along=lowB-lowA,n=V.Normalize(V.Cross(up,along)); if(n.Y<0) n=-n;
            const float thick=.09f; V drop=n*-thick; int under=Mix(color,Ink,.45f);
            m.Plank(lowA+drop,lowB+drop,highB+drop,highA+drop,under,-n);
            m.Plank(lowA,lowB,lowB+drop,lowA+drop,under,-V.Normalize(up)); m.Plank(highA,highB,highB+drop,highA+drop,under,V.Normalize(up));
            m.Plank(lowA,highA,highA+drop,lowA+drop,under,-V.Normalize(along)); m.Plank(lowB,highB,highB+drop,lowB+drop,under,V.Normalize(along));
            int rows=Math.Max(1,(int)Math.Round(up.Length()/row)); float wide=along.Length();
            for(int k=0;k<rows;k++)
            {
                float a=k/(float)rows,b=(k+1)/(float)rows;
                V L(float s,float t) => lowA+along*s*(1-t)+up*t+(highB-highA)*s*t;
                for(float s=0;s<1;)
                {
                    float e=Math.Min(1,s+(boards?m.Rand(2.4f,3.8f):m.Rand(.42f,.86f))/wide); if(1-e<.2f/wide) e=1;
                    int c=Mix(color,m.Rand(0,1)<.5f?0xa39480:0x43352f,m.Rand(0,.36f)); float o=.045f+(boards?0:m.Rand(-.012f,.014f)),slip=boards?0:m.Rand(-.04f,.03f)/up.Length();
                    V p=L(s,a+slip)+n*o,q=L(e,a+slip)+n*o;
                    m.Plank(p,q,L(e,b)+n*.012f,L(s,b)+n*.012f,c,n);
                    m.Plank(p,q,q-n*o,p-n*o,Mix(c,Ink,.5f),-V.Normalize(up));
                    s=e;
                }
            }
        }
        // Ridge front to back, or side to side.
        static void Gable(Model m,float x0,float x1,float z0,float z1,float eave,float rise,bool deep,float over,int color,int trim)
        {
            if(deep)
            {
                float mid=(x0+x1)/2,half=(x1-x0)/2,drop=over*rise/half;
                foreach(int s in new[]{-1,1})
                {
                    Shingles(m,P(mid+s*(half+over),eave-drop,z0),P(mid+s*(half+over),eave-drop,z1),P(mid,eave+rise,z1),P(mid,eave+rise,z0),color);
                    foreach(float z in new[]{z0,z1}) Beam(m,P(mid+s*(half+over),eave-drop-.05f,z),P(mid,eave+rise-.05f,z),.2f,.07f,trim);
                    Beam(m,P(mid+s*(half+over),eave-drop-.04f,z0),P(mid+s*(half+over),eave-drop-.04f,z1),.15f,.06f,trim);
                }
                m.Box(mid,eave+rise+.05f,(z0+z1)/2,.24f,.07f,z1-z0+.02f,Mix(color,Ink,.2f));
            }
            else
            {
                float mid=(z0+z1)/2,half=(z1-z0)/2,drop=over*rise/half;
                foreach(int s in new[]{-1,1})
                {
                    Shingles(m,P(x0,eave-drop,mid+s*(half+over)),P(x1,eave-drop,mid+s*(half+over)),P(x1,eave+rise,mid),P(x0,eave+rise,mid),color);
                    foreach(float x in new[]{x0,x1}) Beam(m,P(x,eave-drop-.05f,mid+s*(half+over)),P(x,eave+rise-.05f,mid),.07f,.2f,trim);
                    Beam(m,P(x0,eave-drop-.04f,mid+s*(half+over)),P(x1,eave-drop-.04f,mid+s*(half+over)),.06f,.15f,trim);
                }
                m.Box((x0+x1)/2,eave+rise+.05f,mid,x1-x0+.02f,.07f,.24f,Mix(color,Ink,.2f));
            }
        }
        // A straight timber between two points. For slanted runs, w is measured level and h upright.
        static void Beam(Model m,V a,V b,float w,float h,int color)
        {
            V d=V.Normalize(b-a),side=Math.Abs(d.Y)>.98f?V.UnitX:V.Normalize(V.Cross(d,V.UnitY)),up=V.Cross(side,d);
            // Level thickness goes across when the timber runs front to back, and the other way when it runs along the front.
            bool lengthwise=Math.Abs(d.X)>Math.Abs(d.Z); float s=(lengthwise?h:w)/2,u=(lengthwise?w:h)/2;
            if(Math.Abs(d.Y)>.98f) { s=w/2; u=h/2; }
            V[] c={-side*s-up*u,side*s-up*u,side*s+up*u,-side*s+up*u};
            for(int i=0;i<4;i++) { V p=c[i],q=c[(i+1)%4]; m.Plank(a+p,a+q,b+q,b+p,color,p+q); }
            m.Plank(a+c[0],a+c[1],a+c[2],a+c[3],color,-d); m.Plank(b+c[0],b+c[1],b+c[2],b+c[3],color,d);
        }

        // lit collects the panes that glow when somebody is home after dark.
        static void Window(Model m,Model lit,int side,float plane,float u,float y,float w,float h,int trim,int style=0)
        {
            Trim(m,side,plane,u,y,w+.24f,h+.2f,0,.075f,trim);
            Trim(m,side,plane,u,y+h/2+.14f,w+.4f,.11f,0,.15f,trim); Trim(m,side,plane,u,y-h/2-.13f,w+.36f,.085f,0,.17f,Mix(trim,Ink,.12f));
            void Pane(Model to,float a,float b,float lo,float hi,float o,int c) => to.Plank(At(side,plane,a,lo,o),At(side,plane,b,lo,o),At(side,plane,b,hi,o),At(side,plane,a,hi,o),c,Out(side));
            Pane(m,u-w/2,u+w/2,y-h/2,y+h/2,.077f,Glass);
            Pane(lit,u-w/2,u+w/2,y-h/2,y+h/2,.084f,Lamplight);
            if(style!=2)
            {
                // Curtains drawn to the sides.
                foreach(int s in new[]{-1,1}) Pane(m,u+s*w/2,u+s*w*.27f,y-h/2,y+h/2,.087f,Mix(Curtain,trim,.12f));
                Pane(m,u-w/2,u+w/2,y+h*.33f,y+h/2,.088f,Curtain);
            }
            int sash=Mix(trim,0xf4efe2,.25f);
            foreach(int s in new[]{-1,1}) { Trim(m,side,plane,u+s*(w/2-.02f),y,.06f,h,.076f,.125f,sash); Trim(m,side,plane,u,y+s*(h/2-.02f),w,.06f,.076f,.125f,sash); }
            Trim(m,side,plane,u,y,w,.055f,.078f,.13f,sash);
            int bars=style==2?Math.Max(1,(int)Math.Round(w/.6f)-1):1;
            for(int i=1;i<=bars;i++) Trim(m,side,plane,u-w/2+w*i/(bars+1),y,.032f,h,.079f,.115f,sash);
            if(style==1) foreach(int s in new[]{-1,1})
            {
                // Louvered shutters.
                float x=u+s*(w/2+.36f); int c=Mix(trim,Ink,.35f); Trim(m,side,plane,x,y,.42f,h+.1f,0,.07f,c);
                for(int k=0;k<6;k++) Trim(m,side,plane,x,y-h/2+.12f+k*(h-.2f)/5,.31f,.05f,.068f,.095f,Mix(c,0xffffff,.10f));
            }
        }
        static void Door(Model m,Model lit,int side,float plane,float u,float foot,float w,float h,int color,int trim,bool transom=true)
        {
            Trim(m,side,plane,u,foot+h/2,w+.26f,h+(transom?.62f:.22f),0,.08f,trim); if(transom) Trim(m,side,plane,u,foot+h+.42f,w+.44f,.1f,0,.17f,trim);
            Trim(m,side,plane,u,foot+h/2,w,h,.075f,.105f,color);
            foreach(int s in new[]{-1,1})
            {
                Trim(m,side,plane,u+s*w*.23f,foot+h*.24f,w*.33f,h*.32f,.1f,.128f,Mix(color,0xffffff,.09f));
                Trim(m,side,plane,u+s*w*.23f,foot+h*.70f,w*.33f,h*.44f,.1f,.128f,Mix(color,0xffffff,.06f));
            }
            if(transom)
            {
                m.Plank(At(side,plane,u-w/2,foot+h+.05f,.084f),At(side,plane,u+w/2,foot+h+.05f,.084f),At(side,plane,u+w/2,foot+h+.29f,.084f),At(side,plane,u-w/2,foot+h+.29f,.084f),Glass,Out(side));
                lit.Plank(At(side,plane,u-w/2,foot+h+.05f,.088f),At(side,plane,u+w/2,foot+h+.05f,.088f),At(side,plane,u+w/2,foot+h+.29f,.088f),At(side,plane,u-w/2,foot+h+.29f,.088f),Lamplight,Out(side));
            }
            var k=At(side,plane,u+w*.38f,foot+h*.47f,.15f); m.Rock(k.X,k.Y,k.Z,.045f,.045f,.045f,0xb8913f);
            Trim(m,side,plane,u,foot+.03f,w+.2f,.07f,0,.24f,Old);
        }
        // Tall shop glass over a panelled base.
        static void Shopfront(Model m,Model lit,float u,float w,float foot,int trim,int accent)
        {
            Trim(m,0,0,u,foot+.3f,w+.2f,.62f,0,.12f,accent);
            int n=Math.Max(1,(int)Math.Round(w/.85f)); for(int i=0;i<n;i++) Trim(m,0,0,u-w/2+w*(i+.5f)/n,foot+.3f,w/n-.16f,.38f,.115f,.145f,Mix(accent,0xffffff,.13f));
            Window(m,lit,0,0,u,foot+1.55f,w,1.72f,trim,2);
        }

        static void Post(Model m,float x,float z,float foot,float top,int color,bool fancy=true)
        {
            m.Box(x,(foot+top)/2,z,.13f,top-foot,.13f,color);
            if(!fancy) return;
            m.Box(x,foot+.13f,z,.2f,.26f,.2f,color); m.Box(x,top-.12f,z,.2f,.1f,.2f,color);
            foreach(int s in new[]{-1,1}) { m.Box(x+s*.2f,top-.17f,z,.42f,.07f,.07f,color,0,0,s*42); }
        }
        // A lean-to roof over the walk, on posts.
        static void Awning(Model m,float w,float deep,float high,int roof,int trim,int posts,float foot,bool fancy=true)
        {
            Shingles(m,P(-w/2,high-.42f,-deep-.14f),P(w/2,high-.42f,-deep-.14f),P(w/2,high,.02f),P(-w/2,high,.02f),roof,.34f,true);
            m.Box(0,high-.58f,-deep+.02f,w-.05f,.17f,.13f,trim);
            foreach(int s in new[]{-1,1}) Beam(m,P(s*(w/2-.1f),high-.62f,-deep+.02f),P(s*(w/2-.1f),high-.2f,.02f),.1f,.1f,trim);
            for(int i=0;i<posts;i++) Post(m,-w/2+.16f+(w-.32f)*i/(posts-1),-deep+.02f,foot,high-.58f,trim,fancy);
        }
        static void Railing(Model m,V a,V b,float high,int color,float step=.24f)
        {
            Beam(m,a+V.UnitY*high,b+V.UnitY*high,.1f,.1f,color); Beam(m,a+V.UnitY*.12f,b+V.UnitY*.12f,.07f,.07f,color);
            int n=(int)Math.Round((b-a).Length()/step);
            for(int i=1;i<n;i++) { V p=V.Lerp(a,b,i/(float)n); Beam(m,p+V.UnitY*.1f,p+V.UnitY*high,.045f,.045f,color); }
        }
        static void Chimney(Model m,float x,float z,float foot,float top,int color=0x9a5e49,float w=.72f)
        {
            m.Box(x,(foot+top)/2,z,w-.03f,top-foot,w-.03f,Mortar);
            foreach(int side in new[]{0,1}) Brick(m,side,z+(side==0?-1:1)*w/2,foot,top,x-w/2,x+w/2,color,.36f,.135f);
            foreach(int side in new[]{2,3}) Brick(m,side,x+(side==2?-1:1)*w/2,foot,top,z-w/2,z+w/2,color,.36f,.135f);
            m.Box(x,top+.05f,z,w+.16f,.14f,w+.16f,Mix(color,Ink,.2f)); m.Post(x,z,top+.1f,.24f,.17f,0x7a4c3c,10); flue=P(x,top+.35f,z);
        }
        static void Stovepipe(Model m,float x,float z,float foot,float top) { flue=P(x,top+.2f,z); m.Post(x,z,foot,top-foot,.095f,Iron,9); m.Post(x,z,top-.05f,.07f,.15f,Iron,9); m.Post(x,z,top+.06f,.12f,.17f,Iron,9,.15f); for(int i=0;i<3;i++) m.Post(x+(float)Math.Cos(i*2.1f)*.1f,z+(float)Math.Sin(i*2.1f)*.1f,top-.02f,.12f,.015f,Iron,5); }

        // Walls under a roof. Cladding is 0 lapped, 1 board and batten, 2 brick, 3 stone.
        static void Shell(Model m,float w,float d,float z0,float eave,float rise,bool deep,int cladding,int color,int trim,bool front=true)
        {
            const float foot=.16f; float x=w/2,z1=d,mid=(z0+z1)/2;
            m.Box(0,foot/2+.02f,mid,w+.06f,foot+.04f,z1-z0+.06f,0x77695c);
            m.Box(0,(foot+eave)/2,mid,w-.02f,eave-foot,z1-z0-.02f,Mix(color,Ink,.35f));
            // Solid under the gables.
            if(rise>0) for(int i=0;i<6;i++) { float t=(i+.5f)/6; m.Box(0,eave+rise*t,mid,deep?(w-.05f)*(1-t-.09f):w-.02f,rise/6+.01f,deep?z1-z0-.02f:(z1-z0-.05f)*(1-t-.09f),Mix(color,Ink,.35f)); }
            for(int side=front?0:1;side<4;side++)
            {
                float plane=side==0?z0:side==1?z1:side==2?-x:x,a=side<2?-x:z0,b=side<2?x:z1; bool gabled=rise>0 && deep==side<2; float top=gabled?eave+rise-.04f:eave;
                var span=gabled?Peak(a,b,eave,eave+rise):Flat(a,b);
                if(cladding==0) Lapped(m,side,plane,foot,top,span,color);
                else if(cladding==1) Batten(m,side,plane,foot,top,span,color);
                else { Brick(m,side,plane,foot,eave,a,b,color,cladding==3?.66f:side==0?.44f:.62f,cladding==3?.34f:side==0?.145f:.19f,cladding==3); if(gabled) Lapped(m,side,plane,eave,top,span,Mix(color,Pale,.3f)); }
            }
            if(cladding<2) foreach(int s in new[]{-1,1}) foreach(float z in front?new[]{z0,z1}:new[]{z1}) m.Box(s*(x+.01f),(foot+eave)/2,z,.17f,eave-foot,.17f,trim);
        }

        // A row of brackets under a moulded top board.
        static void Cornice(Model m,float w,float y,int trim,int accent,float u=0,bool brackets=true)
        {
            m.Box(u,y+.09f,-.17f,w+.44f,.13f,.56f,trim); m.Box(u,y,-.11f,w+.24f,.11f,.4f,Mix(trim,Ink,.10f)); m.Box(u,y-.24f,-.05f,w,.36f,.12f,accent);
            if(!brackets) return;
            int n=Math.Max(2,(int)Math.Round(w/.95f)); for(int i=0;i<=n;i++) m.Box(u-w/2+.08f+(w-.16f)*i/n,y-.23f,-.18f,.11f,.36f,.24f,trim);
        }
        static void Board(Model m,string text,float y,float w,float h,float o,int back,int edge,int ink,float u=0)
        {
            if(text=="") return;
            Trim(m,0,0,u,y,w+.16f,h+.14f,0,o,edge); Trim(m,0,0,u,y,w,h,o-.02f,o+.03f,back);
            Lettering.Write(m,text,(a,b,c)=>At(0,0,a,b,o+.03f+c),u,y,h*.62f,w*.90f,ink);
        }

        // The tall front that makes a small shop look like a big one.
        static void FalseFront(Model m,float w,float top,int cladding,int color,int trim,int accent,int shape)
        {
            m.Box(0,(top+.16f)/2,.1f,w-.02f,top-.16f,.2f,Mix(color,Ink,.3f));
            if(cladding==2) Brick(m,0,0,.16f,top,-w/2,w/2,color); else if(cladding==3) Brick(m,0,0,.16f,top,-w/2,w/2,color,.66f,.34f,true);
            else if(cladding==1) Batten(m,0,0,.16f,top,Flat(-w/2,w/2),color); else Lapped(m,0,0,.16f,top,Flat(-w/2,w/2),color);
            // Bare boards and braces behind.
            Batten(m,1,.2f,3.1f,top,Flat(-w/2,w/2),Raw);
            foreach(int s in new[]{-1,1}) { m.Box(s*(w/2-.06f),top/2+.08f,-.04f,.2f,top-.16f,.17f,trim); Beam(m,P(s*w*.3f,top-.3f,.2f),P(s*w*.3f,3.2f,1.6f),.09f,.09f,Raw); }
            if(shape==1)
            {
                // Stepped up in the middle.
                float wide=w*.56f; m.Box(0,top+.3f,.1f,wide,.62f,.2f,Mix(color,Ink,.2f)); Lapped(m,0,0,top,top+.6f,Flat(-wide/2,wide/2),color); Batten(m,1,.2f,top,top+.6f,Flat(-wide/2,wide/2),Raw);
                foreach(int s in new[]{-1,1}) Cornice(m,(w-wide)/2-.24f,top,trim,accent,s*(w+wide)/4+s*.12f,false);
                Cornice(m,wide,top+.62f,trim,accent);
            }
            else if(shape==2)
            {
                // A low pediment.
                Cornice(m,w,top,trim,accent);
                for(int i=0;i<4;i++) { float t=i/4f; m.Box(0,top+.24f+i*.15f,.0f,w*.72f*(1-t)+.1f,.16f,.2f,Mix(color,Ink,.05f*i)); }
                foreach(int s in new[]{-1,1}) Beam(m,P(s*w*.41f,top+.18f,-.1f),P(0,top+.86f,-.1f),.09f,.3f,trim);
                m.Post(0,-.02f,top+.8f,.36f,.05f,trim,8,.3f);
            }
            else Cornice(m,w,top,trim,accent,0,shape!=3);
        }
    }
}
