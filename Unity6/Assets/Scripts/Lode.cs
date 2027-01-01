using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Hollow Hill: a hill of red rock with a silver mine inside. You walk in at the north end. Everything is measured
    // from the middle of the hill, and the floor is the ground outside.
    public static class Lode
    {
        public const float Mouth=18,ChamberX=3.2f,ChamberZ=-7.8f; const int Timber=0x6d5440,Red=0xb56743;
        // Tunnels as lines with a width, and rooms as lines of no length.
        static readonly (float ax,float az,float bx,float bz,float r)[] ways={
            (0,20.5f,0,9,1.55f),(0,9,-3,4.5f,1.5f),(-3,4.5f,-9,3,1.45f),(-9,3,-11.3f,-2.5f,1.45f),(-11.3f,-3.4f,-11.3f,-3.4f,3.2f),
            (-3,4.5f,4,2.5f,1.45f),(4,2.5f,9.5f,3.5f,1.45f),(10.8f,3.2f,10.8f,3.2f,2.9f),(-11.3f,-3.4f,-6,-9.5f,1.4f),(-6,-9.5f,-.5f,-8.5f,1.4f),(ChamberX,ChamberZ,ChamberX,ChamberZ,4.4f)};
        public static readonly (float x,float z)[] Lamps={(1.05f,12.4f),(-2.4f,7.35f),(-6.2f,2.5f),(-9.4f,-1.2f),(-13.2f,-4.6f),(2.0f,4.1f),(6.2f,1.9f),(12.3f,4.6f),(-7.9f,-8.6f),(-2.6f,-7.7f),(.2f,-5.4f),(6.2f,-10.2f)};
        // Silver in the walls: where it shows, and which way it faces.
        public static readonly (float x,float z,float turn)[] Seams=Find((-11.3f,-3.4f,3.2f,200),(-11.3f,-3.4f,3.2f,262),(-11.3f,-3.4f,3.2f,150),(10.8f,3.2f,2.9f,20),(10.8f,3.2f,2.9f,300),(ChamberX,ChamberZ,4.4f,35),(ChamberX,ChamberZ,4.4f,330));
        static (float,float,float)[] Find(params (float x,float z,float r,float a)[] at) => Array.ConvertAll(at,s => { double a=s.a*Math.PI/180; return (s.x+(s.r-.06f)*(float)Math.Cos(a),s.z+(s.r-.06f)*(float)Math.Sin(a),s.a); });

        // How far outside the workings. Below zero is open space.
        public static float Open(float x,float z)
        {
            float best=99; foreach(var w in ways)
            {
                float dx=w.bx-w.ax,dz=w.bz-w.az,l=dx*dx+dz*dz,t=l<=0?0:Math.Max(0,Math.Min(1,((x-w.ax)*dx+(z-w.az)*dz)/l)),a=x-w.ax-dx*t,b=z-w.az-dz*t; best=Math.Min(best,(float)Math.Sqrt(a*a+b*b)-w.r);
            }
            return best;
        }
        static float Rough(float x,float z,int seed) => Country.Drift(x*.9f+40,z*.9f+40,seed)-.5f;
        // How far inside the foot of the hill.
        public static float Deep(float x,float z) { double a=Math.Atan2(z-1,x); return 17.9f+.55f*(float)Math.Sin(a*3+1)+.4f*(float)Math.Sin(a*7)-(float)Math.Sqrt(x*x+(z-1)*(z-1)); }
        public static float Top(float x,float z) { float t=Deep(x,z); return t<=0?-.4f:3.1f*Math.Min(1,t/.7f)+5.6f*(1-(float)Math.Exp(-t/4.5f))+1.9f*Rough(x*.35f,z*.35f,811)*Math.Min(1,t/2); }
        public static float Roof(float x,float z) { float d=-Open(x,z); return d<=0?0:2.45f*(float)Math.Sqrt(Math.Min(1,d/.5f))+.44f*Math.Max(0,d-.5f)+.3f*Rough(x,z,812)*Math.Min(1,d*2); }

        static (float x,float z) Local(float x,float z) { var s=Country.Sites[Country.Lode]; return (x-s.x,z-s.z); }
        // Under the hill, in world places.
        public static bool Within(float x,float z) { var (a,b)=Local(x,z); return a>-17 && a<17 && b>-15 && b<Mouth && Open(a,b)<.3f; }
        // How dark it is: none at the mouth, all of it past the first bend.
        public static float Gloom(float x,float z) { if(!Within(x,z)) return 0; float t=Math.Max(0,Math.Min(1,(12.5f-Local(x,z).z)/5.5f)); return t*t*(3-2*t); }
        // How far a camera can back away before it meets rock.
        public static float Sight(V from,V back,float want)
        {
            var (x,z)=Local(from.X,from.Z); if(x*x+z*z>900) return want; float floor=Country.Ground(Country.Sites[Country.Lode].x,Country.Sites[Country.Lode].z); bool inside=Within(from.X,from.Z);
            for(float t=.15f;t<want+.2f;t+=.12f)
            {
                float a=x+back.X*t,b=z+back.Z*t,y=from.Y+back.Y*t-floor; bool open=Open(a,b)<-.24f;
                if(b<Mouth+.6f && open?y<Roof(a,b)-.22f || !inside && y>Top(a,b)+.3f:Deep(a,b)<-.3f || y>Top(a,b)+.3f) continue;
                return Math.Min(want,Math.Max(.35f,t-.2f));
            }
            return want;
        }
        // Over the shoulder, but not through the wall.
        public static float Shoulder(float x,float z,float sx,float sz,float want) { var (a,b)=Local(x,z); while(want>.05f && Open(a+sx*want,b+sz*want)>-.3f) want-=.06f; return Math.Max(0,want); }

        public static Country.Block[] Solids()
        {
            var all=new List<Country.Block>(); const float step=.4f;
            for(float z=-17.6f;z<19.6f;z+=step)
            {
                float from=99;
                for(float x=-18.8f;x<19.4f;x+=step)
                {
                    bool rock=Deep(x,z)>.1f && Open(x,z)>.06f && x<18.8f; if(rock) { if(from>90) from=x; continue; }
                    if(from<90) all.Add(new((from+x-step)/2,z,(x-from)/2,step/2,3.4f,Country.Stuff.Stone)); from=99;
                }
            }
            all.Add(new(9.6f,5.2f,.62f,.45f,.8f)); all.Add(new(-8.95f,-2.9f,.45f,.78f,.8f)); all.Add(new(5.2f,19.6f,.45f,.78f,.8f)); return all.ToArray();
        }

        public static void Build(Model m)
        {
            // The hill. Bands of colour run level through it, as they do in the cliffs.
            V Hill(float x,float z) => P(x,Top(x,z),z); V Out(float x,float z) { const float e=.5f; return V.Normalize(P(Top(x-e,z)-Top(x+e,z),2*e,Top(x,z-e)-Top(x,z+e))); }
            m.rocky=true; const float g=.62f;
            for(float z=-18.6f;z<19.6f;z+=g) for(float x=-19.2f;x<19.2f;x+=g)
            {
                float a=x+g,b=z+g; if(Deep(x,z)<0 && Deep(a,z)<0 && Deep(x,b)<0 && Deep(a,b)<0) continue;
                if(b>Mouth-.9f && Open(x+g/2,z+g/2)<.35f) continue;
                int c=Tint(Top(x+g/2,z+g/2)); m.Skin(Hill(x,z),Hill(x,b),Hill(a,b),Out(x,z),Out(x,b),Out(a,b),c); m.Skin(Hill(x,z),Hill(a,b),Hill(a,z),Out(x,z),Out(a,b),Out(a,z),c);
            }
            // The walls and the roof of the workings, seen from underneath.
            V Vault(float x,float z) => P(x,Open(x,z)>0?-.06f:Roof(x,z),z); V In(float x,float z) { const float e=.16f; return V.Normalize(P(Roof(x+e,z)-Roof(x-e,z),-2*e,Roof(x,z+e)-Roof(x,z-e))); }
            const float s=.3f;
            for(float z=-13.2f;z<Mouth-.35f;z+=s) for(float x=-15.6f;x<14.7f;x+=s)
            {
                float a=x+s,b=z+s; if(Open(x,z)>0 && Open(a,z)>0 && Open(x,b)>0 && Open(a,b)>0) continue;
                int c=Mix(0x8a5742,0x6a463c,.5f+Rough(x*1.7f,z*1.7f,813)); m.Skin(Vault(x,z),Vault(a,b),Vault(x,b),In(x,z),In(a,b),In(x,b),c); m.Skin(Vault(x,z),Vault(a,z),Vault(a,b),In(x,z),In(a,z),In(a,b),c);
            }
            m.rocky=false;
            // Boulders on it and round the foot of it, and a heap either side of the way in.
            for(int i=0;i<58;i++)
            {
                double a=i*2.39996; float r=i<34?15.8f+m.Rand(0,2.6f):m.Rand(3,15),x=r*(float)Math.Cos(a),z=1+r*(float)Math.Sin(a),k=i<34?m.Rand(.7f,1.9f):m.Rand(.5f,1.3f); if(Math.Abs(x)<3.4f && z>12) continue;
                float y=Math.Max(0,Top(x,z)); Stones.Lay(m,x,y+k*.1f,z,k,k*m.Rand(.55f,.95f),k*m.Rand(.7f,1),Tint(y+k));
            }
            foreach(int k in new[]{-1,1}) { Stones.Lay(m,k*3.35f,1.1f,18.1f,1.6f,2.1f,1.5f,Red); Stones.Lay(m,k*4.6f,.5f,19.0f,1.1f,1.0f,1.1f,0xa65b3d); Stones.Lay(m,k*2.9f,3.2f,17.2f,1.2f,1.1f,1.2f,0xa65b3d); Stones.Lay(m,k*2.25f,1.3f,17.35f,.95f,2.9f,1.0f,Red); Stones.Lay(m,k*1.25f,3.7f,16.2f,2.1f,1.3f,.9f,Red); }
            Stones.Lay(m,0,3.95f,16.1f,2.7f,1.6f,1.2f,Red);
            // The timbered mouth, with its name.
            foreach(int k in new[]{-1,1}) m.Box(k*1.5f,1.35f,Mouth,.34f,2.8f,.36f,Timber,0,0,k*2); m.Box(0,2.78f,Mouth,3.9f,.36f,.4f,0x7a5f48,0,0,1); m.Box(0,3.3f,Mouth+.26f,2.9f,.56f,.08f,0x9b8a78,0,0,-2); foreach(int k in new[]{-1,1}) m.Box(k*1.1f,3.1f,Mouth+.2f,.1f,.8f,.06f,Timber);
            Lettering.Write(m,"HOLLOW HILL",(a,b,o)=>P(-a,3.3f+b+a*.035f,Mouth+.305f+o),0,0,.3f,2.5f,0x2f2422);
            // Frames hold the roof up along every tunnel.
            foreach(var w in ways)
            {
                float dx=w.bx-w.ax,dz=w.bz-w.az,l=(float)Math.Sqrt(dx*dx+dz*dz); if(l<1) continue; float turn=(float)(Math.Atan2(dx,dz)*180/Math.PI);
                for(float t=1.1f;t<l-.5f;t+=2.9f) { float x=w.ax+dx*t/l,z=w.az+dz*t/l; if(z>Mouth-1.5f) continue; m.Put(Kit.Timbers,P(x,-.02f,z),-turn*.0174533f,P(w.r/1.16f,Math.Min(1.05f,(Roof(x,z)-.02f)/2.5f),1.1f),0x77706a); }
            }
            // Rails from the face out to the tip.
            Rails(m,(0,21.2f),(0,9),(-3,4.5f),(-9,3),(-11.3f,-2.2f)); m.Set(Kit.Orecart,-8.95f,0,-2.9f,4); m.Set(Kit.Orecart,5.2f,0,19.6f,12);
            foreach(var (x,z) in Lamps) { float y=Roof(x,z); m.Rod(P(x,1.98f,z),P(x,y+.05f,z),.012f,.012f,0x35343a,5); m.Set(Kit.Lantern,x,1.68f,z,x*40); }
            // Where they kept their tools, and ate.
            m.Set(Kit.Table,9.6f,0,5.2f,0,.9f); m.Set(Kit.Stool,8.7f,0,4.5f,30); m.Set(Kit.Crate,12.9f,0,2.2f,70); m.Set(Kit.Barrel,12.6f,0,1.3f); m.Set(Kit.Bucket,11.2f,0,.9f); m.Box(9.45f,.79f,5.12f,.26f,.05f,.34f,0x5a2f25,0,12); m.Box(9.45f,.815f,5.12f,.235f,.02f,.31f,0xe6d6b0,0,12);
            foreach(var (x,z,k) in new[]{(-13.4f,-2.1f,.5f),(-9.3f,-1.7f,.4f),(-12.1f,-5.9f,.45f),(7.9f,1.9f,.35f),(12.1f,5.3f,.4f),(-1.9f,10.4f,.3f)}) { Stones.Lay(m,x,k*.3f,z,k,k*.7f,k*.9f,0x7a5042); for(int i=0;i<5;i++) Stones.Lay(m,x+m.Rand(-.7f,.7f),.05f,z+m.Rand(-.6f,.6f),.13f,.10f,.12f,i%3==0?0xaeb4bd:0x7a5042); }
            // The bottom. Six hats' worth of men came down here, and somebody has kept the candles lit.
            for(int i=0;i<15;i++) { double a=i*Math.PI*2/15; float x=ChamberX+2.05f*(float)Math.Cos(a),z=ChamberZ+2.05f*(float)Math.Sin(a); Stones.Lay(m,x,.07f,z,.2f,.15f,.17f,i%2==0?0x8d8a90:0x6e6a72); }
            for(int i=0;i<6;i++) { double a=i*Math.PI/3+.3; float x=ChamberX+1.55f*(float)Math.Cos(a),z=ChamberZ+1.55f*(float)Math.Sin(a); m.Post(x,z,-.01f,.13f+.04f*(i%3),.032f,0xe9dcc0,8); m.Set(Kit.Skull,ChamberX+2.9f*(float)Math.Cos(a+.4),0,ChamberZ+2.9f*(float)Math.Sin(a+.4),(float)(-a*57.3)+60,.55f); }
            m.Post(ChamberX,ChamberZ,-.05f,.07f,1.0f,0x0d0a10,20); m.Post(ChamberX,ChamberZ,.02f,.055f,.84f,0x050407,20);
        }
        static int Tint(float y) { int band=(int)Math.Floor(y*1.3f+40); return Mix(0xb86a45,0xc98a5c,.1f+.75f*RanchLand.Noise(band,3,814)); }
        static void Rails(Model m,params (float x,float z)[] way)
        {
            for(int i=0;i+1<way.Length;i++)
            {
                var (ax,az)=way[i]; var (bx,bz)=way[i+1]; float dx=bx-ax,dz=bz-az,l=(float)Math.Sqrt(dx*dx+dz*dz),nx=dz/l*.3f,nz=-dx/l*.3f,turn=(float)(Math.Atan2(dx,dz)*180/Math.PI);
                foreach(int s in new[]{-1,1}) m.Rod(P(ax+nx*s,.06f,az+nz*s),P(bx+nx*s,.06f,bz+nz*s),.03f,.03f,0x6b5a52,5);
                for(float t=.3f;t<l;t+=.62f) m.Box(ax+dx*t/l,.015f,az+dz*t/l,.95f,.06f,.15f,Timber,0,turn);
            }
        }
        public static readonly string[] Daybook={
            "\"Good color in the west drift. Mr. Hale says we'll all be rich by Christmas.\"",
            "\"Broke through into an open place at the bottom. Nobody dug it. There was a fire ring in it, and it was warm.\"",
            "\"Hale went down to look at the hole. He says it goes down for good. He says it breathes.\"",
            "\"Six went down Tuesday. The lamps went out and we heard them singing. I am leaving the lamps lit for them. Somebody should.\""};
    }

    public partial class RanchState
    {
        public const int SeamDays=6,SeamBlows=4;
        // The day each seam was last worked out, and the last day you went to the bottom.
        public int[] seams=new int[Lode.Seams.Length]; public int spooked;
        public bool Silver(int i) => seams[i]==0 || day-seams[i]>=SeamDays;
        public string SeamError(int i) => !Silver(i)?"Worked out. Give it a few days":energy<4?"You're worn out":Room(Tool.Silver)<4?"Your pack is full":"";
        public void Chip() => Exert(4);
        // What the last blow brings down.
        public (int silver,bool nugget) WorkSeam(int i,Random r)
        {
            seams[i]=day; int n=2+r.Next(3); Add(Tool.Silver,n); bool gold=r.NextDouble()<.1 && Room(Tool.Nugget)>0; if(gold) Add(Tool.Nugget,1); return (n,gold);
        }
        bool ValidLode() { if(seams==null || seams.Length!=Lode.Seams.Length) Array.Resize(ref seams,Lode.Seams.Length); for(int i=0;i<seams.Length;i++) seams[i]=Math.Max(0,Math.Min(day,seams[i])); spooked=Math.Max(0,Math.Min(day,spooked)); return true; }
    }
}
