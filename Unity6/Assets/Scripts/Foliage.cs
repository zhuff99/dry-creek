using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;
using static DryCreek.Model;

namespace DryCreek
{
    // Trees and wild plants. A few of each are grown once, then stamped out turned, resized and tinted, so a whole
    // country of them costs little. Leaf colors are stored as a shade from 0 to 255 and tinted when planted.
    public static class Foliage
    {
        const int Bark=0x6f4d3a, BarkDark=0x4b3229, BarkLight=0x8d6a4e, Silver=0xb9a68c, SilverDark=0x86745f;
        static readonly Dictionary<int,Lazy<Model>> grown=new();
        static Model Kept(int key,Action<Model> grow)
        {
            Lazy<Model> one;
            lock(grown) if(!grown.TryGetValue(key,out one)) grown[key]=one=new Lazy<Model>(() => { var m=new Model(); grow(m); return m; });
            return one.Value;
        }
        static int Tier(float detail) => detail>.8f?0:detail>.5f?1:detail>.26f?2:3;
        static readonly float[] amount={1,.52f,.27f,.15f};
        static float N(float x,float z,int seed) => RanchLand.Noise((int)Math.Round(x*3),(int)Math.Round(z*3),seed);
        static int Shade(float t) { int v=(int)(255*Clay.Clamp(t,0,1)); return v<<16|v<<8|v; }
        // Leaves take the tint. Everything else keeps its own color, a little lighter or darker from tree to tree.
        static Func<int,byte,int> Tint(int dark,int light,float bark=0) => (rgb,kind) => kind<=Leaf?Mix(dark,light,(rgb&255)/255f):bark>0?Mix(rgb,0xffffff,bark):Mix(rgb,0,-bark);

        // A mass of leaves made of several lobes. Leaves grow only on the outside, are darker in the folds between lobes,
        // and shade as one soft shape.
        public static void Canopy(Model m,(V at,float r,float tall)[] lobes,int leaves,float leaf,float sway,float slim=.62f,float core=.80f)
        {
            m.sway=sway; V low=P(99,99,99),high=-low,middle=default; float area=0;
            foreach(var l in lobes) { low=V.Min(low,l.at-P(l.r,l.tall,l.r)); high=V.Max(high,l.at+P(l.r,l.tall,l.r)); middle+=l.at/lobes.Length; area+=l.r*l.r; }
            float Outside(V p,int skip)
            {
                float best=9;
                for(int i=0;i<lobes.Length;i++) if(i!=skip) { var l=lobes[i]; V q=(p-l.at)/P(l.r,l.tall,l.r); best=Math.Min(best,(q.Length()-1)*Math.Min(l.r,l.tall)); }
                return best;
            }
            float Light(V p,V n,int skip)
            {
                float up=(p.Y-low.Y)/(high.Y-low.Y),fold=Clay.Clamp(Outside(p,skip)/(.34f*(high.X-low.X)*.5f),0,1);
                return .10f+.40f*up+.20f*(n.Y*.5f+.5f)+.26f*fold;
            }
            for(int k=0;k<lobes.Length;k++)
            {
                var l=lobes[k]; V size=P(l.r,l.tall,l.r); m.Part();
                // A dark heart, so gaps between leaves look into the tree and not through it.
                int across=leaves<400?6:8,down=leaves<400?4:5; V Unit(int i,int j) { double a=i*2*Math.PI/across+k,b=j*Math.PI/down; return P((float)(Math.Sin(b)*Math.Cos(a)),(float)Math.Cos(b),(float)(Math.Sin(b)*Math.Sin(a))); }
                for(int j=0;j<down;j++) for(int i=0;i<across;i++)
                {
                    V a=Unit(i,j),b=Unit(i+1,j),c=Unit(i+1,j+1),d=Unit(i,j+1),mid=V.Normalize(a+b+c+d); if(Outside(l.at+mid*size*core,k)<-.12f*l.r) continue;
                    int tone=Shade(Light(l.at+mid*size*core,mid,k)*.55f-.04f);
                    if(j>0) m.Skin(l.at+a*size*core,l.at+b*size*core,l.at+c*size*core,a,b,c,tone); if(j<down-1) m.Skin(l.at+a*size*core,l.at+c*size*core,l.at+d*size*core,a,c,d,tone);
                }
                int n=(int)(leaves*l.r*l.r/area);
                for(int i=0;i<n;i++)
                {
                    float up=1-(i+.5f)*1.86f/n,angle=i*2.39996f+m.Rand(-.3f,.3f),flat=(float)Math.Sqrt(Math.Max(0,1-up*up));
                    V dir=P(flat*(float)Math.Cos(angle),up,flat*(float)Math.Sin(angle)),at=l.at+dir*size*m.Rand(.80f,1.07f); if(Outside(at,k)<-.03f) continue;
                    V side=V.Normalize(V.Cross(dir,Math.Abs(dir.Y)>.9f?V.UnitX:V.UnitY)),hang=V.Cross(side,dir);
                    float turn=m.Rand(-1.2f,1.2f),c=(float)Math.Cos(turn),s=(float)Math.Sin(turn),big=leaf*m.Rand(.7f,1.3f);
                    V over=side*c+hang*s,along=hang*c-side*s;
                    V tip=at+along*big+dir*big*m.Rand(.05f,.5f),stem=at-along*big*.9f-dir*big*.15f,left=at-over*big*slim+along*big*.12f,right=at+over*big*slim+along*big*.12f;
                    V soft=V.Normalize(dir+V.Normalize(at-middle)*.75f+P(0,.3f,0)); int tone=Shade(Light(at,dir,k)*(.62f+.38f*Clay.Clamp((V.Dot(at-l.at,dir)/(dir*size).Length()-.80f)/.2f,0,1))+m.Rand(-.07f,.12f));
                    m.Skin(stem,left,tip,soft,soft,soft,tone); m.Skin(stem,tip,right,soft,soft,soft,tone);
                }
            }
            m.sway=0;
        }

        // Bark that runs up the limb in ridges.
        static Func<float,float,int> Rind(int dark,int mid,int light,int seed) => (t,u) => { float n=RanchLand.Noise((int)(u*40),3,seed); return n<.34f?Mix(dark,mid,.62f):n>.74f?Mix(mid,light,.40f):mid; };

        static void Cottonwood(Model m,int kind,int tier)
        {
            float R(int k) => RanchLand.Noise(kind*7+k,kind*3-k,211); bool near=tier<2; float lean=(R(1)-.5f)*.34f,skew=(R(2)-.5f)*.3f;
            V fork=P(lean*.6f,1.02f+.2f*R(3),skew*.6f);
            int toes=5+(int)(R(4)*2);
            m.Tube(new[]{P(0,-.14f,0),P(lean*.05f,.12f,skew*.05f),P(lean*.25f,.55f,skew*.3f),fork,P(lean*1.1f,1.62f,skew*1.1f),P(lean*1.5f,2.45f,skew*1.4f)},
                (t,u) => { float foot=(float)Math.Pow(Math.Max(0,1-t*4.4f),2.2f); return (.205f-.150f*t)*(1+foot*(.55f+.85f*(float)Math.Pow(.5+.5*Math.Cos((u+R(5))*toes*2*Math.PI),2)))+.012f*(float)Math.Sin(t*17+u*9); },
                near?15:7,near?13:7,Rind(BarkDark,Bark,BarkLight,kind+31));
            var lobes=new List<(V,float,float)>(); int limbs=4+kind%2; float turn=R(6)*6.28f;
            for(int i=0;i<limbs;i++)
            {
                float a=turn+(i+.35f*(R(20+i)-.5f))*6.283f/limbs,c=(float)Math.Cos(a),s=(float)Math.Sin(a),out_=.60f+.30f*R(30+i),up=1.68f+.55f*R(40+i),r=.52f+.16f*R(50+i);
                V tip=P(lean+c*out_,up,skew+s*out_),from=P(lean*.45f,.80f+.13f*(i%3),skew*.45f);
                m.Tube(new[]{from,from+P(c*.17f,.20f,s*.17f),P(lean*.7f+c*out_*.62f,up*.76f,skew*.7f+s*out_*.62f),tip},(t,u) => .098f-.072f*t,near?8:5,near?6:3,Rind(BarkDark,Bark,BarkLight,kind+33));
                lobes.Add((tip+P(c*.06f,.20f,s*.06f),r,r*(.72f+.12f*R(60+i))));
                // A smaller tuft riding on the shoulder of each big one.
                lobes.Add((tip+P(-s*.36f-c*.02f,.10f+.42f*R(70+i),c*.36f-s*.02f),r*.70f,r*.55f)); if((i+kind)%2==0) lobes.Add((tip+P(s*.30f+c*.16f,-.10f+.10f*R(75+i),-c*.30f+s*.16f),r*.52f,r*.38f));
            }
            lobes.Add((P(lean*1.4f,2.62f+.14f*R(8),skew*1.3f),.72f+.1f*R(9),.55f+.08f*R(10))); lobes.Add((P(lean*1.4f-.32f*(float)Math.Cos(turn),3.0f+.12f*R(11),skew*1.3f-.32f*(float)Math.Sin(turn)),.46f,.38f));
            lobes.Add((P(lean,2.12f,skew),.74f,.52f));
            Canopy(m,lobes.ToArray(),(int)(2050*amount[tier]),.092f/(float)Math.Pow(amount[tier],.47f),.08f);
        }

        // Boughs in tiers, each one a drooping spray with a ragged edge.
        static void Pine(Model m,int kind,int tier)
        {
            float R(int k) => RanchLand.Noise(kind*5+k,kind*9-k,223); float lean=(R(1)-.5f)*.22f; bool near=tier<2;
            m.Tube(new[]{P(0,-.12f,0),P(lean*.1f,.5f,0),P(lean*.5f,1.7f,0),P(lean,3.22f,0)},(t,u) => (.135f-.118f*t)*(1+.8f*(float)Math.Pow(Math.Max(0,1-t*7),2)*(.6f+.4f*(float)Math.Cos(u*31.4f))),near?9:6,near?8:4,Rind(0x3f2a24,0x60423a,0x7d5b48,kind+41));
            m.sway=.05f; int tiers=near?12:7;
            // A dark core, so there is no daylight between the boughs.
            { m.Part(); const int q=8; for(int i=0;i<q;i++) { double a=i*Math.PI*2/q,b=(i+1)*Math.PI*2/q; V u=P((float)Math.Cos(a),0,(float)Math.Sin(a)),v=P((float)Math.Cos(b),0,(float)Math.Sin(b)); m.Skin(P(lean*.2f,.66f,0)+u*.62f,P(lean,3.28f,0),P(lean*.2f,.66f,0)+v*.62f,u,V.UnitY,v,Shade(.03f)); m.Skin(P(lean*.2f,.66f,0)+u*.62f,P(lean*.2f,.78f,0),P(lean*.2f,.66f,0)+v*.62f,-V.UnitY,-V.UnitY,-V.UnitY,0); } }
            for(int i=0;i<tiers;i++)
            {
                float t=i/(tiers-1f),y=.60f+2.58f*(float)Math.Pow(t,.94f),r=(1.04f-.84f*t)*(1+(i%2==0?.07f:-.05f)); int n=Math.Max(5,(int)((near?12:8)*(1-.40f*t))); m.Part();
                for(int k=0;k<n;k++)
                {
                    float a=(k+(i%2)*.5f+(R(i*13+k)-.5f)*.5f)*6.283f/n,c=(float)Math.Cos(a),s=(float)Math.Sin(a),l=r*(.84f+.3f*R(i*17+k+3)),drop=(.30f+.16f*R(i+k*5))*l,w=(near?.33f:.50f)*l+.07f;
                    V root=P(lean*y/3.2f,y+.10f*(1-t),0),way=P(c,0,s),side=P(-s,0,c); int teeth=near?5:3;
                    V Ridge(float q) => root+way*(l*q)+P(0,.10f*l*(float)Math.Sin(q*2.6f)-drop*q*q,0);
                    float tone=.18f+.40f*t+.12f*(R(i*7+k*3)-.5f);
                    for(int e=0;e<teeth;e++)
                    {
                        float q0=e/(float)teeth,q1=(e+1f)/teeth,wide=w*(1-.62f*q0)*(e==0?.62f:1); V a0=Ridge(q0),a1=Ridge(q1),n1=V.Normalize(way*.35f+P(0,1,0)); int lit=Shade(tone+.34f*q1),dim=Shade(tone+.10f*q1-.03f);
                        for(int h=-1;h<=1;h+=2)
                        {
                            V tooth=Ridge(q0+.13f+(e==teeth-1?.02f:.05f))+side*(h*wide)-P(0,.32f*wide+.05f*l,0),out_=V.Normalize(n1+side*h*.7f);
                            m.Skin(a0,tooth,a1,n1,out_,n1,h>0?lit:Shade(tone+.27f*q1)); if(near) m.Skin(a0-P(0,.02f,0),tooth-P(0,.07f*l,0)-way*.05f*l,a0-way*.02f-P(0,.13f*l,0),way,out_,way,dim);
                        }
                    }
                }
            }
            for(int k=0;k<5;k++) { float a=k*1.257f; V d=P((float)Math.Cos(a),0,(float)Math.Sin(a)); m.Skin(P(lean,3.42f,0),P(lean,3.0f,0)+d*.13f,P(lean,3.0f,0)+P((float)Math.Cos(a+1.257f),0,(float)Math.Sin(a+1.257f))*.13f,V.UnitY,d,d,Shade(.62f+.05f*(k%2))); }
            m.sway=0;
        }

        static void Snag(Model m,int kind)
        {
            float R(int k) => RanchLand.Noise(kind*5+k,kind*11-k,227); float lean=.10f+.16f*R(1); int toes=4+kind%3; var rind=Rind(SilverDark,Silver,0xd8c9ad,kind+51);
            var trunk=new[]{P(0,-.12f,0),P(.02f,.3f,0),P(lean*.3f,.95f,.05f*(R(2)-.5f)),P(lean*.65f,1.55f,.1f*(R(3)-.5f)),P(lean*1.2f,2.12f,.04f)};
            m.Tube(trunk,(t,u) => (.150f-.112f*t)*(1+(float)Math.Pow(Math.Max(0,1-t*4.6f),2)*(.5f+.9f*(float)Math.Pow(.5+.5*Math.Cos(u*toes*6.283),2)))+.014f*(float)Math.Sin(u*6.283f*3+t*9),11,13,rind);
            for(int i=0;i<6;i++)
            {
                float a=R(4)*6.28f+i*2.4f,y=.82f+.215f*i,l=(.86f-.10f*i)*(.75f+.4f*R(10+i)),c=(float)Math.Cos(a),s=(float)Math.Sin(a); V from=P(lean*(y-.4f)*.62f,y,0),knee=from+P(c*l*.5f,l*(.14f+.2f*R(20+i)),s*l*.5f),tip=knee+P(c*l*.42f-s*.16f,l*.46f,s*l*.42f+c*.16f);
                m.Tube(new[]{from,knee,tip},(t,u) => .056f*(1-.12f*i)*(1.02f-t)+.002f,6,6,rind);
                m.Tube(new[]{knee,knee+P(-s*l*.24f,l*.20f,c*l*.24f),knee+P(-s*l*.30f+c*.05f,l*.42f,c*l*.30f)},(t,u) => .026f*(1.02f-t)+.001f,5,4,rind);
            }
        }

        static void Aspen(Model m,int kind)
        {
            float R(int k) => RanchLand.Noise(kind*5+k,kind*13-k,229);
            for(int t=0;t<2;t++)
            {
                float x=t==0?-.08f:.24f,z=t==0?.05f:-.15f,h=t==0?1.12f+.2f*R(1):.80f+.1f*R(2),lean=(t==0?-1:1)*.10f;
                m.Tube(new[]{P(x,-.1f,z),P(x+lean*.1f,.5f*h,z),P(x+lean*.5f,1.5f*h,z),P(x+lean,2.5f*h,z)},(v,u) => .088f*h*(1-.66f*v)*(1+.7f*(float)Math.Pow(Math.Max(0,1-v*8),2)),10,20,(v,u) => RanchLand.Noise((int)(u*10),2,kind+61+t)>.6f?0xdfd4c2:0xeee5d5);
                m.Part(); for(int i=0;i<13;i++) { float v=.05f+i*.052f,a=i*2.4f+kind,c=(float)Math.Cos(a),s=(float)Math.Sin(a),g=.088f*h*(1-.66f*v)*1.03f,w=.55f*g+.012f; V o=P(x+lean*v*v,-.1f+2.6f*h*v,z),n=P(c,0,s),e=P(-s,0,c); V Up(float k) => P(0,k*.020f*h,0); m.Skin(o+n*g*.86f-e*w,o+n*g*1.03f+Up(1),o+n*g*.86f+e*w,n,n,n,0x4a3b39); m.Skin(o+n*g*.86f-e*w,o+n*g*1.03f+Up(-1),o+n*g*.86f+e*w,n,n,n,0x4a3b39); }
                for(int i=0;i<4;i++) { float a=i*2.4f+t,y=(1.05f+i*.3f)*h; m.Tube(new[]{P(x+lean*.4f,y,z),P(x+lean*.4f+.22f*h*(float)Math.Cos(a),y+.24f*h,z+.22f*h*(float)Math.Sin(a))},(v,u) => .026f*h*(1.1f-v),5,2,(v,u) => 0xdcd0bd); }
                var lobes=new (V,float,float)[6]; for(int i=0;i<6;i++) { float a=i*2.4f+t*2+kind,r=(.40f-.042f*i)*h; lobes[i]=(P(x+lean*.6f+.17f*h*(float)Math.Cos(a)*(1-i*.13f),(1.36f+i*.27f)*h,z+.17f*h*(float)Math.Sin(a)*(1-i*.13f)),r,r*.80f); }
                Canopy(m,lobes,(int)(620*h),.062f*h,.10f,.78f);
            }
        }

        static void Sage(Model m,int kind,bool far)
        {
            float R(int k) => RanchLand.Noise(kind*5+k,kind*17-k,233); int n=4+kind%3; var lobes=new (V,float,float)[n];
            for(int i=0;i<n;i++) { float a=i*2.4f+R(1)*6,o=(i==0?.05f:.26f+.16f*R(2+i)),r=.21f+.11f*R(9+i); lobes[i]=(P(o*(float)Math.Cos(a),.20f+.15f*R(15+i)+(i==0?.10f:0),o*(float)Math.Sin(a)*.9f),r,r*.86f); }
            if(far) { Canopy(m,lobes,54,.17f,.09f,.5f,.70f); return; }
            for(int i=0;i<n;i++) m.Tube(new[]{P(0,-.05f,0),lobes[i].Item1*.6f+P(0,-.03f,0),lobes[i].Item1},(t,u) => .022f*(1.2f-t),5,3,(t,u) => 0x6b5846);
            Canopy(m,lobes,210,.098f,.09f,.40f,.62f);
            // Seed heads standing over the leaves.
            m.sway=.14f; m.Part(); for(int i=0;i<9;i++) { var l=lobes[i%n]; float a=i*2.1f; V f=l.Item1+P(.10f*(float)Math.Cos(a),l.Item3*.8f,.10f*(float)Math.Sin(a)),t=f+P(.05f*(float)Math.Cos(a),.17f+.08f*R(30+i),.05f*(float)Math.Sin(a)); V w=P(.014f*(float)Math.Sin(a),0,-.014f*(float)Math.Cos(a)); m.Skin(f-w,t,f+w,V.UnitY,V.UnitY,V.UnitY,Shade(.98f)); }
            m.sway=0;
        }

        // Ribs run up the trunk and out along every arm.
        static void Saguaro(Model m,int kind,bool far)
        {
            float R(int k) => RanchLand.Noise(kind*5+k,kind*19-k,239);
            Func<float,float,int> Skin(int ribs) => (t,u) => { float f=.5f+.5f*(float)Math.Cos(u*ribs*6.2832f); return f>.72f?0x7ba56c:f>.3f?0x62966a:0x4a805c; };
            Func<float,float,float> Round(float r,int ribs,float blunt) => (t,u) => r*(float)Math.Sqrt(Math.Max(0,1-Math.Pow(Math.Max(0,(t-blunt)/(1-blunt)),2)))*(1+.085f*(float)Math.Cos(u*ribs*6.2832f))*(.86f+.14f*Country.Ease(0,.22f,t))+.0015f;
            m.Tube(new[]{P(0,-.10f,0),P(.01f,.6f,0),P(.02f*(R(1)-.5f),1.25f,0),P(.03f,1.95f,0)},Round(.172f,9,.86f),far?9:27,far?5:12,Skin(9));
            int arms=1+(int)(R(2)*2.99f); void Bloom(V at) { if(!far) for(int i=0;i<3;i++) { float a=i*2.1f; Stones.Bead(m,at+P(.05f*(float)Math.Cos(a),0,.05f*(float)Math.Sin(a)),.032f,.038f,i==0?0xf6e9cf:0xd8563f); } }
            Bloom(P(.03f,1.94f,0));
            for(int i=0;i<arms;i++)
            {
                float a=(i%2==0?0:3.1416f)+(R(5+i)-.5f)*1.1f,c=(float)Math.Cos(a),s=(float)Math.Sin(a),y=.72f+.30f*R(8+i),o=.36f+.09f*R(11+i),h=.42f+.42f*R(14+i);
                m.Tube(new[]{P(c*.06f,y,s*.06f),P(c*o*.62f,y+.015f,s*o*.62f),P(c*o,y+.15f,s*o),P(c*o*1.04f,y+.15f+h*.55f,s*o*1.04f),P(c*o*1.02f,y+.15f+h,s*o*1.02f)},Round(.112f,8,.84f),far?6:24,far?5:10,Skin(8)); Bloom(P(c*o*1.02f,y+.15f+h,s*o*1.02f));
            }
        }

        // A flat pad that grows from one edge.
        static void Pad(Model m,V foot,V up,V face,float tall,float wide,int color,int rim)
        {
            up=V.Normalize(up); face=V.Normalize(face-up*V.Dot(face,up)); V side=V.Cross(up,face); m.Part(); const int n=11; V Rim(int i) { double a=i*2*Math.PI/n; float s=(float)Math.Sin(a),c=(float)Math.Cos(a); return foot+up*(tall*(.5f-.5f*c))+side*(wide*.5f*s*(1-.24f*c)); }
            V mid=foot+up*(tall*.54f); float thick=wide*.13f;
            for(int h=-1;h<=1;h+=2) for(int i=0;i<n;i++)
            {
                V a=Rim(i),b=Rim(i+1),c=V.Lerp(a,mid,.42f)+face*(thick*h),d=V.Lerp(b,mid,.42f)+face*(thick*h),top=mid+face*(thick*1.18f*h),na=V.Normalize(a-mid),nb=V.Normalize(b-mid),nc=V.Normalize(na*.35f+face*h),nd=V.Normalize(nb*.35f+face*h);
                m.Skin(a,c,d,na,nc,nd,rim); m.Skin(a,d,b,na,nd,nb,rim); m.Skin(c,top,d,nc,face*h,nd,color);
            }
        }
        static void Pear(Model m,int kind,bool far)
        {
            float R(int k) => RanchLand.Noise(kind*5+k,kind*23-k,241); m.round=true; int stems=3+kind%2;
            for(int i=0;i<stems;i++)
            {
                float a=i*6.283f/stems+R(i)*.8f,c=(float)Math.Cos(a),s=(float)Math.Sin(a); V foot=P(c*.10f,-.04f,s*.10f),up=P(c*(.3f+.5f*R(3+i)),1,s*(.3f+.5f*R(3+i))),face=P(-s+c*.4f,.1f,c+s*.4f); float tall=.36f+.10f*R(6+i);
                Pad(m,foot,up,face,tall,.30f,0x6c9f66,0x7bab6c); V top=foot+V.Normalize(up)*tall*.94f;
                for(int k=0;k<2;k++)
                {
                    float o=(k==0?-1:1)*(.45f+.3f*R(10+i*2+k)); V lean=up+P(-s*o,.1f,c*o),turn=face+P(c*.6f,0,s*.6f)*(k-.5f); float t2=.24f+.09f*R(20+i*2+k); V base_=top+P(-s*o*.12f,-.03f,c*o*.12f);
                    Pad(m,base_,lean,turn,t2,.22f,0x7bac6b,0x8cb973); V tip=base_+V.Normalize(lean)*t2;
                    if(!far) for(int q=0;q<2+(kind+i+k)%2;q++) { float w=(q-.7f)*.07f; Stones.Bead(m,tip+P(-s*w,.012f-Math.Abs(w)*.3f,c*w),.023f,.036f,(i+k)%2==0?0xc63d4c:0xf0a93e); }
                }
            }
            m.round=false;
        }

        static void Log(Model m,int kind)
        {
            float R(int k) => RanchLand.Noise(kind*5+k,kind*29-k,251); var rind=Rind(BarkDark,Bark,BarkLight,kind+71); float bow=.10f*(R(1)-.5f);
            float Girth(float t,float u) => (.235f-.055f*t)*(1+.05f*(float)Math.Sin(u*6.283f*3+t*5)+.035f*(float)Math.Sin(u*6.283f*7+t*11));
            var way=new[]{P(-1.3f,.16f,0),P(-.4f,.18f,bow),P(.5f,.18f,bow),P(1.28f,.17f,0)}; m.Tube(way,Girth,14,12,rind);
            foreach(int e in new[]{0,1})
            {
                V mid=way[e*3],out_=e==0?-V.UnitX:V.UnitX; float r0=Girth(e,0); m.Part();
                for(int ring=0;ring<4;ring++) for(int i=0;i<14;i++)
                {
                    V At(int q,float k) { float u=q/14f; return mid+out_*(-.03f+.045f*k)*(ring==0?1:.2f)+P(0,(float)Math.Sin(u*6.283f),(float)Math.Cos(u*6.283f))*Girth(e,u)*k; }
                    float a=1-ring*.25f,b=1-(ring+1)*.25f; int tone=ring==0?0x8a6446:ring%2==1?0xd9a56c:0xc08a54; if(e==0 && kind%2==0 && ring>1) tone=0x33231f;
                    m.Skin(At(i,a),At(i+1,a),At(i+1,b),out_,out_,out_,tone); m.Skin(At(i,a),At(i+1,b),At(i,b),out_,out_,out_,tone);
                }
            }
            m.Tube(new[]{P(.35f,.24f,bow),P(.46f,.46f,bow+.16f),P(.60f,.66f,bow+.20f)},(t,u) => .062f*(1.15f-t),7,4,rind); m.Tube(new[]{P(-.6f,.22f,bow*.5f),P(-.66f,.30f,-.24f)},(t,u) => .05f*(1.3f-t),7,2,rind);
            for(int i=0;i<4;i++) m.Ball(-.8f+i*.13f,.30f-.05f*(i%2),-.19f-.02f*(i%2),.075f-.01f*i,.022f,.06f,i%2==0?0xe5b474:0xcf8f52);
            for(int i=0;i<7;i++) m.Ball(-.5f+i*.17f,.375f-.012f*(i%3),bow*.8f+.05f*(i%2),.12f,.03f,.09f,i%2==0?0x73844a:0x86965a);
        }

        // One bark, one leaf color and one of the shapes for every spot.
        // Everything below plants the real thing when there is one, picked and turned by where it stands.
        const float Tall=1.45f;     // The drawn trees were a third shorter than real ones.
        static readonly Kit[] oaks={Kit.Oak1,Kit.Oak3,Kit.Tall1,Kit.Oak2,Kit.Oak3,Kit.Oak1,Kit.Oak2},pines={Kit.Fir1,Kit.Pine1,Kit.Fir2,Kit.Pine2,Kit.Fir3,Kit.Pine3,Kit.Fir1,Kit.Fir2},bare={Kit.Snag1,Kit.Snag2,Kit.Snag3,Kit.Snag2};
        static T Pick<T>(T[] of,float x,float z) => of[Math.Min(of.Length-1,(int)(N(x,z,23)*of.Length))];
        static (Kit kit,V size) Oak(float x,float z,float h) { var k=Pick(oaks,x,z); float tall=h*3.2f*Tall*(.92f+.16f*N(x,z,24))*(k==Kit.Oak2?.80f:k==Kit.Tall1?1.12f:1),wide=tall*(k==Kit.Tall1?.82f:k==Kit.Oak2?.86f:1); return (k,P(wide,tall,wide)); }
        static (Kit kit,V size) Conifer(float x,float z,float h) { float tall=h*3.45f*Tall*1.2f*(.92f+.2f*N(x,z,24)); return (Pick(pines,x,z),P(tall*1.05f,tall,tall*1.05f)); }
        static (Kit kit,V size) Bare(float x,float z,float h) { var k=Pick(bare,x,z); float tall=h*2.4f*Tall*(k==Kit.Snag1?.85f:k==Kit.Snag2?1.35f:1); return (k,P(tall,tall,tall)); }
        static V Saguaro(float s) => P(3.1f*s,3.1f*s,3.1f*s);
        static int Around(float hue,float spread,float warm) { int C(float v) => (int)(128*Clay.Clamp(v,.3f,1.9f)); float b=1+(hue-.5f)*spread; return C(b*(1+warm*(hue-.5f)))<<16|C(b)<<8|C(b*(1-warm*(hue-.5f))); }

        public static void Tree(Model m,float x,float z,float h,float detail=1)
        {
            if(Kits.Real) { var (k,size)=Oak(x,z,h); m.Put(k,P(x,0,z),N(x,z,21)*6.28f,size,Around(N(x,z,22),.34f,.5f)); return; }
            int tier=Tier(detail),kind=(int)(N(x,z,23)*5.99f); float hue=N(x,z,22);
            m.Stamp(Kept(100+kind*4+tier,k => Cottonwood(k,kind,tier)),P(x,0,z),N(x,z,21)*6.28f,h,h*(.92f+.16f*N(x,z,24)),Tint(Mix(0x27452a,0x3d5527,hue),Mix(0x8fb045,0xb6bd4c,hue),(hue-.5f)*.12f));
        }
        public static void Evergreen(Model m,float x,float z,float h,float detail=1)
        {
            if(Kits.Real) { var (k,size)=Conifer(x,z,h); m.Put(k,P(x,0,z),N(x,z,21)*6.28f,size,Around(N(x,z,22),.30f,.25f)); return; }
            int tier=Tier(detail),kind=(int)(N(x,z,23)*3.99f); float hue=N(x,z,22);
            m.Stamp(Kept(200+kind*4+tier,k => Pine(k,kind,tier)),P(x,0,z),N(x,z,21)*6.28f,h,h*(.92f+.2f*N(x,z,24)),Tint(Mix(0x18352f,0x213c30,hue),Mix(0x5f9378,0x7da070,hue)));
        }
        static void Set(Model m,int key,int kinds,Action<Model,int> grow,float x,float z,float size,Func<int,byte,int> paint,float turn=-1)
        {
            int kind=(int)(N(x,z,23)*(kinds-.01f)); m.Stamp(Kept(key+kind,k => grow(k,kind)),P(x,0,z),turn<0?N(x,z,21)*6.28f:turn,size,size,paint);
        }
        // The highest point of a tree, a snag or a cactus, measured from its foot.
        static readonly Dictionary<int,V> crowns=new();
        public static V Crown(Country.Flora kind,float x,float z,float size,float detail)
        {
            if(Kits.Real)
            {
                var (k,wide)=kind==Country.Flora.Tree?Oak(x,z,size):kind==Country.Flora.Pine?Conifer(x,z,size):kind==Country.Flora.Snag?Bare(x,z,size):(Kit.Cactus1,Saguaro(size));
                V tip=Kits.Top(k)*wide; double r=N(x,z,21)*6.28f; float cos=(float)Math.Cos(r),sin=(float)Math.Sin(r); return P(tip.X*cos-tip.Z*sin,tip.Y,tip.X*sin+tip.Z*cos);
            }
            int tier=Tier(detail),pick; Model m; float tall=size;
            if(kind==Country.Flora.Tree) { pick=100+(int)(N(x,z,23)*5.99f)*4+tier; int k=(pick-100)/4; m=Kept(pick,q => Cottonwood(q,k,tier)); tall*=.92f+.16f*N(x,z,24); }
            else if(kind==Country.Flora.Pine) { pick=200+(int)(N(x,z,23)*3.99f)*4+tier; int k=(pick-200)/4; m=Kept(pick,q => Pine(q,k,tier)); tall*=.92f+.2f*N(x,z,24); }
            else if(kind==Country.Flora.Snag) { int k=(int)(N(x,z,23)*3.99f); pick=300+k; m=Kept(pick,q => Snag(q,k)); }
            else { int k=(int)(N(x,z,23)*5.99f); pick=330+k; m=Kept(pick,q => Saguaro(q,k,false)); }
            V top; lock(crowns) if(!crowns.TryGetValue(pick,out top)) { top=m.points[0]; foreach(var p in m.points) if(p.Y>top.Y) top=p; crowns[pick]=top; }
            float a=N(x,z,21)*6.28f,c=(float)Math.Cos(a),s=(float)Math.Sin(a); return P((top.X*c-top.Z*s)*size,top.Y*tall,(top.X*s+top.Z*c)*size);
        }
        public static void Dead(Model m,float x,float z,float h) { if(Kits.Real) { var (k,size)=Bare(x,z,h); m.Put(k,P(x,0,z),N(x,z,21)*6.28f,size,Around(N(x,z,22),.3f,.1f),.35f); } else Set(m,300,4,Snag,x,z,h,Tint(0,0,(N(x,z,22)-.5f)*.2f)); }
        public static void Birch(Model m,float x,float z,float n) { if(Kits.Real) { float tall=3.9f+.9f*n; m.Put(Kit.Oak3,P(x,0,z),N(x,z,21)*6.28f,P(tall*.72f,tall,tall*.72f),Mix(0x9a8c5a,0xd8a848,n),1); return; } int leaf=Mix(0x9fae3e,0xe6ae38,n); Set(m,310,3,Aspen,x,z,1,Tint(Mix(0x465a28,leaf,.22f),Mix(leaf,0xf8dd7e,.35f))); }
        public static void Brush(Model m,float x,float z,float s,bool far=false) { if(Kits.Real) { Shrub(m,x,z,.92f*s,Mix(0xb0a898,0x9c9a7c,N(x,z,22)),.55f); return; } float hue=N(x,z,22); Set(m,far?420:320,5,(k,i) => Sage(k,i,far),x,z,s,Tint(Mix(0x4d5d47,0x5a6141,hue),Mix(0xb5bf95,0xb0ae72,hue))); }
        public static void Cactus(Model m,float x,float z,float s,bool far=false) { if(Kits.Real) m.Put(Kit.Cactus1,P(x,0,z),N(x,z,21)*6.28f,Saguaro(s)*P(1,.86f+.28f*N(x,z,24),1),Mix(0x6a8c50,0x7f9560,N(x,z,22))); else Set(m,far?430:330,6,(k,i) => Saguaro(k,i,far),x,z,s,Tint(0,0,(N(x,z,22)-.5f)*.16f)); }
        public static void Prickly(Model m,float x,float z,float s,bool far=false) { if(Kits.Real) m.Put(Kit.Pear1,P(x,-.05f*s,z),N(x,z,21)*6.28f,P(.80f,.86f,.80f)*s,Mix(0x68904e,0x86955a,N(x,z,22))); else Set(m,far?440:340,4,(k,i) => Pear(k,i,far),x,z,s,Tint(0,0,(N(x,z,22)-.5f)*.16f)); }
        public static void Fallen(Model m,float x,float z,float turn) { if(Kits.Real) { bool big=N(x,z,23)<.5f; m.Put(big?Kit.Log2:Kit.Log1,P(x,big?.26f:.20f,z),turn,big?P(1.38f,.40f,.40f):P(1.38f,.21f,.24f),Around(N(x,z,22),.3f,.2f)); } else Set(m,350,4,Log,x,z,1,Tint(0,0,(N(x,z,22)-.5f)*.14f),turn); }
        // A bush by its height. Pale leaves are sagebrush, green ones mesquite.
        public static void Shrub(Model m,float x,float z,float tall,int tone,float pale=0) { var k=(Kit)((int)Kit.Bush1+Math.Min(5,(int)(N(x,z,23)*6))); float wide=tall*(1.25f+.35f*N(x,z,24)); m.Put(k,P(x,-.02f,z),N(x,z,21)*6.28f,P(wide,tall*(.85f+.3f*N(x,z,25)),wide),tone,pale); }
    }
}
