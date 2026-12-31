using System;
using V = System.Numerics.Vector3;
using static DryCreek.Model;

namespace DryCreek
{
    // Rock. One formula shapes each stone and each butte. It draws them, and it also says how high they stand at any
    // point, so what you see is what you bump into, climb on and shoot.
    public static class Stones
    {
        // A stone is a lump cut by planes. The higher the power, the sharper the edges between the cuts.
        sealed class Cut { public V[] n; public float power; }
        public const int Chunky=0,Flat=8,Shard=14,Worn=18,Kinds=24;
        static readonly Cut[] cuts=Chisel();

        static Cut[] Chisel()
        {
            var all=new Cut[Kinds];
            for(int k=0;k<Kinds;k++)
            {
                var rng=new Random(900+k*17); float R(float a,float b) => a+(b-a)*(float)rng.NextDouble();
                bool flat=k>=Flat && k<Shard,shard=k>=Shard && k<Worn,worn=k>=Worn;
                int n=worn?18:shard?12:14; var list=new V[n+2];
                for(int i=0;i<n;i++)
                {
                    float up=1-(i+.5f)*2/n,a=i*2.39996f+R(-.45f,.45f); up=Clay.Clamp(up+R(-.16f,.16f),-.97f,.97f);
                    if(flat && up>0) up*=.42f;
                    if(shard) up*=.72f;
                    float s=(float)Math.Sqrt(1-up*up); V d=V.Normalize(P(s*(float)Math.Cos(a),up,s*(float)Math.Sin(a)));
                    list[i]=d/(worn?R(.88f,1):R(.74f,1));
                }
                // The top: level on a ledge, slanting on a shard.
                list[n]=V.Normalize(flat?P(R(-.05f,.05f),1,R(-.05f,.05f)):shard?P(R(-.7f,.7f),1,R(-.4f,.4f)):P(R(-.3f,.3f),1,R(-.3f,.3f)))/(flat?.80f:shard?.92f:R(.8f,.95f));
                list[n+1]=P(0,-1.1f,0);
                all[k]=new Cut{n=list,power=worn?7:flat?20:15};
            }
            return all;
        }
        // 1 on the surface, less inside. It grows evenly outward, so the surface in any direction is 1 over this.
        static float Reach(Cut c,V p,out V slope)
        {
            float sum=0; slope=default;
            foreach(var n in c.n) { float d=V.Dot(p,n); if(d<=0) continue; float q=(float)Math.Pow(d,c.power-1); sum+=q*d; slope+=n*q; }
            return sum<=0?0:(float)Math.Pow(sum,1/c.power);
        }

        // One stone where it lies. Y is the height of its middle.
        public readonly struct Set
        {
            public readonly float x,y,z,w,h,d,turn; public readonly int kind,tone;
            public Set(float x,float y,float z,float w,float h,float d,float turn,int kind,int tone) { this.x=x; this.y=y; this.z=z; this.w=w; this.h=h; this.d=d; this.turn=turn; this.kind=kind; this.tone=tone; }
            public float Wide => Math.Max(w,d)*1.12f;

            // Its height at a point, or nothing where it doesn't reach.
            public float Top(float a,float b)
            {
                a-=x; b-=z; if(a*a+b*b>Wide*Wide*1.2f) return float.MinValue;
                float c=(float)Math.Cos(turn),s=(float)Math.Sin(turn);
                if(Kits.Real) { float up_=Kits.Height(Kits.Cut(kind),(a*c+b*s)/(w*Kits.Fill),(b*c-a*s)/(d*Kits.Fill)); return up_<-1.5f?float.MinValue:y+up_*h*Kits.Fill; }
                V p=P((a*c+b*s)/w,0,(b*c-a*s)/d);
                var cut=cuts[kind]; float up=1.3f;
                for(;up>-.6f;up-=.12f) { p.Y=up; if(Reach(cut,p,out _)<1) break; }
                if(up<=-.6f) return float.MinValue;
                float lo=up,hi=up+.12f;
                for(int i=0;i<6;i++) { p.Y=(lo+hi)*.5f; if(Reach(cut,p,out _)<1) lo=p.Y; else hi=p.Y; }
                return y+lo*h;
            }
        }

        // Unit balls of evenly spread triangles, coarse to fine.
        static readonly (V[] at,int[] tri)[] balls=Balls();
        static (V[],int[])[] Balls()
        {
            float g=1.618034f; var at=new System.Collections.Generic.List<V>{P(-1,g,0),P(1,g,0),P(-1,-g,0),P(1,-g,0),P(0,-1,g),P(0,1,g),P(0,-1,-g),P(0,1,-g),P(g,0,-1),P(g,0,1),P(-g,0,-1),P(-g,0,1)};
            for(int i=0;i<12;i++) at[i]=V.Normalize(at[i]);
            var tri=new System.Collections.Generic.List<int>{0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
            var all=new (V[],int[])[4]; all[0]=(at.ToArray(),tri.ToArray());
            for(int k=1;k<4;k++)
            {
                var mid=new System.Collections.Generic.Dictionary<long,int>(); var next=new System.Collections.Generic.List<int>();
                int Mid(int a,int b) { long key=a<b?(long)a<<32|(uint)b:(long)b<<32|(uint)a; if(mid.TryGetValue(key,out int m)) return m; at.Add(V.Normalize(at[a]+at[b])); return mid[key]=at.Count-1; }
                for(int i=0;i<tri.Count;i+=3)
                {
                    int a=tri[i],b=tri[i+1],c=tri[i+2],x=Mid(a,b),y=Mid(b,c),z=Mid(c,a);
                    next.AddRange(new[]{a,x,z,x,b,y,z,y,c,x,y,z});
                }
                tri=next; all[k]=(at.ToArray(),tri.ToArray());
            }
            return all;
        }

        public static void Draw(Model m,Set s,int fine=-1)
        {
            if(Kits.Real) { m.Put(Kits.Cut(s.kind),P(s.x,s.y,s.z),s.turn,P(s.w,s.h,s.d)*Kits.Fill,s.tone); return; }
            float size=Math.Max(s.w,Math.Max(s.h,s.d)); if(fine<0) fine=size>1.05f?3:size>.24f?2:1;
            var (at,tri)=balls[fine]; var cut=cuts[s.kind]; float c=(float)Math.Cos(s.turn),q=(float)Math.Sin(s.turn);
            var p=new V[at.Length]; var n=new V[at.Length]; V scale=P(s.w,s.h,s.d),mid=P(s.x,s.y,s.z);
            V Spin(V v) => P(v.X*c-v.Z*q,v.Y,v.X*q+v.Z*c);
            for(int i=0;i<at.Length;i++) { float r=Reach(cut,at[i],out var slope); p[i]=mid+Spin(at[i]/r*scale); n[i]=V.Normalize(Spin(slope/scale)); }
            m.Part();
            for(int i=0;i<tri.Length;i+=3)
            {
                int a=tri[i],b=tri[i+1],e=tri[i+2];
                // Nobody sees the underside.
                if(at[a].Y+at[b].Y+at[e].Y<-2.35f && size>.3f) continue;
                m.Stone(p[a],p[b],p[e],n[a],n[b],n[e],s.tone);
            }
        }
        // A smooth little ball for berries and blossoms, a fraction of the cost of Model.Ball.
        public static void Bead(Model m,V at,float w,float h,int color)
        {
            var (p,tri)=balls[0]; m.Part(); V size=P(w,h,w);
            for(int i=0;i<tri.Length;i+=3) m.Skin(at+p[tri[i]]*size,at+p[tri[i+1]]*size,at+p[tri[i+2]]*size,p[tri[i]],p[tri[i+1]],p[tri[i+2]],color);
        }
        // A loose stone, by its half sizes.
        public static void Lay(Model m,float x,float y,float z,float w,float h,float d,int tone,int kind=-1,float turn=0)
        {
            if(kind<0) { kind=(int)(RanchLand.Noise((int)Math.Round(x*37),(int)Math.Round(z*37),(int)Math.Round(y*11)+5)*Shard); turn+=x*5+z*3; }
            Draw(m,new Set(x,y,z,w,h,d,turn,kind,tone));
        }

        // What lies at one spot in the country: a big stone, and smaller ones that came off it.
        public static Set[] Pile(float x,float z,float size,bool red,Func<float,float,float> land)
        {
            float N(int i) => RanchLand.Noise((int)Math.Round(x*13)+i*7,(int)Math.Round(z*13)-i*3,97);
            int n=size<.42f?1+(int)(N(0)*3):2+(int)(N(0)*3.4f); var all=new Set[n];
            for(int i=0;i<n;i++)
            {
                float s=size*(i==0?1:.24f+.38f*N(i*9+1)),a=N(i*9+2)*6.28f,r=i==0?0:size*(.78f+.42f*N(i*9+3));
                float px=x+r*(float)Math.Cos(a),pz=z+r*(float)Math.Sin(a),pick=N(i*9+4);
                int kind=red?pick<.45f?Flat+(int)(pick*13):Chunky+(int)(pick*7.9f):pick<.5f?Worn+(int)(pick*11.9f):pick<.72f?Flat+(int)((pick-.5f)*27):Chunky+(int)(pick*7.9f);
                bool flat=kind>=Flat && kind<Shard;
                float w=s*(.88f+.34f*N(i*9+5))*(flat?1.16f:1),h=s*(flat?.52f+.3f*N(i*9+6):.62f+.36f*N(i*9+6)),d=s*(.76f+.3f*N(i*9+7));
                int tone=red?Mix(0xa8573a,0xd08a55,N(i*9+8)):Mix(0x81766f,0xaa9c8b,N(i*9+8));
                float low=Math.Min(land(px,pz),Math.Min(Math.Min(land(px-w*.6f,pz),land(px+w*.6f,pz)),Math.Min(land(px,pz-d*.6f),land(px,pz+d*.6f))));
                all[i]=new Set(px,low+h*.36f,pz,w,h,d,N(i*9)*6.28f,kind,tone);
            }
            return all;
        }

        // A butte: a skirt of fallen rock, then cliffs that have split into columns, stepping in at every ledge.
        public sealed class Butte
        {
            public readonly float x,z,r,h,foot; readonly int seed,columns; readonly float turn,squash; readonly bool spire;
            readonly float[] edge; readonly float[] set,rise; readonly float reach;
            public Butte(float x,float z,float r,float h,int seed,float foot)
            {
                this.x=x; this.z=z; this.r=r; this.h=h; this.seed=seed; this.foot=foot; spire=h>r*2.4f;
                float N(int i,int k) => RanchLand.Noise(i,seed*5+k,171);
                turn=N(1,0)*6.28f; squash=.76f+.32f*N(2,0); columns=(spire?6:8)+(int)Math.Min(9,r);
                edge=new float[columns+1]; for(int i=0;i<=columns;i++) edge[i]=(i+(i==0 || i==columns?0:(N(i,1)-.5f)*.66f))/columns;
                set=new float[columns]; rise=new float[columns];
                for(int i=0;i<columns;i++) { set[i]=(N(i,2)-.5f)*.27f; rise[i]=(N(i,3)-.5f)*.15f; }
                for(int i=0;i<48;i++) reach=Math.Max(reach,Skirt(i/48f)*1.5f);
            }
            public float Reach => reach;
            // The outline of the whole thing from above.
            float Skirt(float u)
            {
                double a=u*2*Math.PI+turn; float bend=.10f*(float)Math.Sin(a*2+seed)+.07f*(float)Math.Sin(a*3+seed*2.3f)+.035f*(float)Math.Sin(a*5+seed*4.1f);
                double c=Math.Cos(u*2*Math.PI),s=Math.Sin(u*2*Math.PI); return r*(1+bend)*(float)(1/Math.Sqrt(c*c+s*s/(squash*squash)));
            }
            // Which column a direction falls in, and how close to the crack beside it. 0 in the crack.
            void Column(float u,out float into,out float up,out float crack)
            {
                int i=0; while(i<columns-1 && u>=edge[i+1]) i++;
                float t=(u-edge[i])/(edge[i+1]-edge[i]),near=Math.Min(t,1-t); int j=(t<.5f?i+columns-1:i+1)%columns;
                float mix=.5f-.5f*Country.Ease(0,.10f,near); crack=Country.Ease(0,.17f,near);
                into=set[i]+(set[j]-set[i])*mix; up=rise[i]+(rise[j]-rise[i])*mix;
            }
            // How wide it is at a height from 0 to 1, as a share of its outline.
            float Wide(float u,float t)
            {
                Column(u,out float into,out float up,out float crack);
                float v=t-up*.45f*Country.Ease(.22f,.6f,t),rough=(Country.Drift(u*columns*2.2f+seed,t*9,88)-.5f)*.05f;
                float skirt=1.46f-.42f*(float)Math.Pow(Clay.Clamp(v/.30f,0,1),.62f); // Shallow at the foot, steep under the cliff.
                float stand=Country.Ease(.24f,.33f,v);
                float cliff=.97f-.05f*Country.Ease(.33f,.62f,v)-.04f*Country.Ease(.535f,.55f,v)-.10f*Country.Ease(.70f,.735f,v)-.03f*Country.Ease(.74f,.95f,v)-.045f*Country.Ease(.855f,.87f,v);
                cliff+=into*(1-.35f*Country.Ease(.68f,.74f,v))-.085f*(1-crack)+rough; if(spire) cliff*=1-.26f*Country.Ease(.3f,1,t);
                float edgeRound=1-.10f*Country.Ease(.965f,1.0f,t)*Country.Ease(.965f,1.0f,t);
                // Gullies washed down the loose skirt.
                float gully=.075f*(Country.Drift(u*columns*3+seed*3,2.5f,89)-.5f)*Country.Ease(-.05f,.12f,v);
                return (skirt+gully+(cliff-skirt)*stand)*edgeRound;
            }
            float Lean(float t) => spire?t*t*r*.34f:0;
            float Height(float u,float t) { Column(u,out _,out float up,out _); return foot+h*(t+up*Country.Ease(.55f,1,t)*.55f); }

            V Point(float u,float t)
            {
                double a=u*2*Math.PI; float w=Skirt(u)*Wide(u,t); return P(x+Lean(t)+w*(float)Math.Cos(a),Height(u,t),z+w*(float)Math.Sin(a));
            }
            // How high it stands at a point, or nothing past its foot.
            public float Top(float a,float b)
            {
                float dx=a-x,dz=b-z; if(dx*dx+dz*dz>reach*reach) return float.MinValue;
                float past=0,pastY=0;
                for(int i=0;i<=26;i++)
                {
                    float t=1-i/26f,ex=dx-Lean(t),far=(float)Math.Sqrt(ex*ex+dz*dz),u=(float)(Math.Atan2(dz,ex)/(2*Math.PI)); if(u<0) u+=1;
                    float gap=Skirt(u)*Wide(u,t)-far,y=Height(u,t);
                    if(gap>=0) return i==0?y:y+(pastY-y)*gap/Math.Max(1e-4f,gap-past);
                    past=gap; pastY=y;
                }
                return float.MinValue;
            }

            static readonly float[] levels={0,.05f,.11f,.17f,.23f,.27f,.30f,.33f,.36f,.41f,.47f,.53f,.555f,.60f,.66f,.695f,.72f,.745f,.79f,.845f,.865f,.88f,.92f,.96f,.98f,1};
            static readonly float[] rough={0,.13f,.25f,.34f,.53f,.56f,.69f,.75f,.85f,.88f,.97f,1};
            public void Draw(Model m,Func<float,float,float> land,bool far=false)
            {
                var levels=far?rough:Butte.levels;
                int across=columns*(far?4:r>5?6:5); var spots=new V[levels.Length,across]; var ups=new V[levels.Length,across];
                // Keep a line of corners down every crack and beside it.
                float[] turns=new float[across]; int per=across/columns;
                float[] part=per==4?new[]{0,.16f,.5f,.84f}:per==6?new[]{0,.07f,.2f,.5f,.8f,.93f}:new[]{0,.09f,.3f,.7f,.91f};
                for(int i=0;i<across;i++) { int c=i/per; turns[i]=edge[c]+(edge[c+1]-edge[c])*part[i%per]; }
                for(int k=0;k<levels.Length;k++) for(int i=0;i<across;i++)
                {
                    float u=turns[i],t=levels[k]; V p=Point(u,t); const float e=.006f;
                    V along=Point((u+e)%1,t)-Point((u-e+1)%1,t),rise_=Point(u,Math.Min(1,t+e*1.6f))-Point(u,Math.Max(0,t-e*1.6f));
                    ups[k,i]=V.Normalize(V.Cross(rise_,along)); if(k==levels.Length-1) ups[k,i]=V.Normalize(ups[k,i]*.35f+V.UnitY);
                    // The foot follows the land all the way round, dug well in.
                    if(k==0) p.Y=Math.Min(p.Y,land(p.X,p.Z)-.8f);
                    spots[k,i]=p;
                }
                m.Part();
                for(int k=0;k<levels.Length-1;k++) for(int i=0;i<across;i++)
                {
                    int j=(i+1)%across,tone=k==0?0xc98d5a:levels[k]<.29f?Mix(0xc07a4c,0xb0653f,levels[k]/.3f):Mix(0xb96540,0xcf8350,.15f+.6f*RanchLand.Noise(i/per*3+(levels[k]>.7f?40:0),seed,75));
                    m.Stone(spots[k,i],spots[k+1,i],spots[k+1,j],ups[k,i],ups[k+1,i],ups[k+1,j],tone);
                    m.Stone(spots[k,i],spots[k+1,j],spots[k,j],ups[k,i],ups[k+1,j],ups[k,j],tone);
                }
                int last=levels.Length-1; V mid=default; for(int i=0;i<across;i++) mid+=spots[last,i]/across; mid.Y+=.02f*h;
                for(int i=0;i<across;i++)
                {
                    int j=(i+1)%across; V a=spots[last,i],b=spots[last,j],c=V.Lerp(a,mid,.4f),d=V.Lerp(b,mid,.4f); c.Y+=.010f*h; d.Y+=.010f*h;
                    m.Stone(a,c,d,ups[last,i],V.UnitY,V.UnitY,0xdca469); m.Stone(a,d,b,ups[last,i],V.UnitY,ups[last,j],0xdca469); m.Stone(c,mid,d,V.UnitY,V.UnitY,V.UnitY,0xdca469);
                }
            }
            // Blocks that have come down around the foot.
            public Set[] Fallen(Func<float,float,float> land,Func<float,float,bool> clear)
            {
                var all=new System.Collections.Generic.List<Set>(); int n=6+(int)r;
                for(int i=0;i<n;i++)
                {
                    float N(int k) => RanchLand.Noise(i*11+k,seed,176); float u=N(0),out_=1.12f+.52f*N(1),s=.26f+N(2)*N(2)*1.05f; double a=u*2*Math.PI;
                    float w=Skirt(u)*out_,px=x+w*(float)Math.Cos(a),pz=z+w*(float)Math.Sin(a); if(!clear(px,pz)) continue;
                    float y=Math.Max(land(px,pz),Top(px,pz));
                    all.Add(new Set(px,y+s*.18f,pz,s,s*(.6f+.4f*N(3)),s*(.75f+.3f*N(4)),N(5)*6.28f,(int)(N(6)*Shard),i%2==0?0xb56a45:0xcb8a58));
                }
                return all.ToArray();
            }
        }
    }
}
