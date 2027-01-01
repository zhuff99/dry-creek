using System;
using System.Collections.Generic;
using static DryCreek.Model;

namespace DryCreek
{
    // Five men who hold up stages and keep what they take in the rocks east of the tracks.
    public static class Gang
    {
        public const int Size=5,Back=5,Each=15,Whole=75,Pockets=950,Everyone=(1<<Size)-1;
        public sealed class Man
        {
            public string body,act; public Townsfolk.Hat hat; public int brim,tint,mask,life; public float x,z,heading;
            public (float x,float z)[] cover;
        }
        // Where each one loafs, in metres from the fire, and the places he shoots from.
        public static readonly Man[] Men={
            new(){body="Silas Crane",act="talk2",hat=Townsfolk.Hat.Flat,brim=0x1e1a1c,tint=0xa09490,mask=0x2a2a30,life=4,x=-1.5f,z=-1.9f,heading=38,cover=new[]{(-1.9f,-2.8f),(-3.6f,3.9f),(.2f,-3.9f)}},
            new(){body="Cal Jessup",act="sit",hat=Townsfolk.Hat.Rancher,brim=0x3a2a20,tint=0x9a7a66,mask=0x8a2f2a,life=2,x=1.95f,z=.75f,heading=250,cover=new[]{(3.7f,4.9f),(2.6f,-2.6f),(1.0f,3.2f)}},
            new(){body="Wes Tully",act="look",hat=Townsfolk.Hat.Rancher,brim=0x5a4230,tint=0x8a8068,mask=0x35506a,life=2,x=1.6f,z=9.4f,heading=0,cover=new[]{(-5.3f,4.0f),(-1.2f,3.3f),(-7.6f,7.3f)}},
            new(){body="Tobias Reed",act="idle",hat=Townsfolk.Hat.Flat,brim=0x2c2420,tint=0x77685a,mask=0x6a2622,life=3,x=-3.3f,z=-7.1f,heading=10,cover=new[]{(-3.3f,-7.1f),(-4.9f,-2.3f),(2.5f,-6.1f)}},
            new(){body="Pete Hanlon",act="work",hat=Townsfolk.Hat.Rancher,brim=0x241e1c,tint=0x8d7f78,mask=0x3a3a3c,life=2,x=5.9f,z=1.4f,heading=90,cover=new[]{(6.4f,.7f),(6.2f,5.2f),(4.6f,-2.2f)}}};
        // The one on watch goes back and forth to here.
        public const int Watch=2; public static readonly (float x,float z) Far=(-6.3f,8.4f);
        static bool Free(float x,float z) { var s=Country.Sites[Country.Roost]; for(int i=0;i<5;i++) if(Country.Blocked(s.x+x+(i==1?.22f:i==2?-.22f:0),s.z+z+(i==3?.22f:i==4?-.22f:0))) return false; return true; }
        static bool Clear((float x,float z) a,(float x,float z) b) { float l=(float)Math.Sqrt((a.x-b.x)*(a.x-b.x)+(a.z-b.z)*(a.z-b.z)); int n=Math.Max(1,(int)(l/.25f)); for(int i=1;i<n;i++) if(!Free(a.x+(b.x-a.x)*i/n,a.z+(b.z-a.z)*i/n)) return false; return true; }
        // The way round whatever is standing in the camp, as corners to turn at. Nothing when there is no way.
        public static List<(float x,float z)> Route((float x,float z) from,(float x,float z) to)
        {
            if(Clear(from,to)) return new(){to};
            const int R=15,W=R*2+1; var far=new int[W*W]; var back=new int[W*W]; for(int i=0;i<far.Length;i++) far[i]=-1;
            int Cell((float x,float z) p) => Math.Max(0,Math.Min(W-1,(int)Math.Round(p.z)+R))*W+Math.Max(0,Math.Min(W-1,(int)Math.Round(p.x)+R)); (float x,float z) At(int c) => (c%W-R,c/W-R);
            var open=new Queue<int>();
            for(int c=0;c<far.Length;c++) { var p=At(c); if((p.x-from.x)*(p.x-from.x)+(p.z-from.z)*(p.z-from.z)<4 && Free(p.x,p.z) && Clear(from,p)) { far[c]=0; back[c]=-1; open.Enqueue(c); } }
            while(open.Count>0)
            {
                int c=open.Dequeue(); var p=At(c);
                if((p.x-to.x)*(p.x-to.x)+(p.z-to.z)*(p.z-to.z)<4 && Clear(p,to))
                {
                    var way=new List<(float x,float z)>{to}; for(int k=c;k>=0;k=back[k]) way.Insert(0,At(k)); way.Insert(0,from);
                    for(int i=0;i+2<way.Count;) { if(Clear(way[i],way[i+2])) way.RemoveAt(i+1); else i++; } way.RemoveAt(0); return way;
                }
                foreach(int d in new[]{1,-1,W,-W}) { int n=c+d; if(n<0 || n>=far.Length || far[n]>=0 || Math.Abs(n%W-c%W)>1) continue; var q=At(n); if(!Free(q.x,q.z)) continue; far[n]=far[c]+1; back[n]=c; open.Enqueue(n); }
            }
            return null;
        }
        public static readonly string[] Warnings={"\"That's close enough. Turn that horse around.\"","\"You're lost, friend. Get un-lost.\"","\"Nothing for you here. Walk away.\""};
        public static readonly string[] Shouts={"\"Get him!\"","\"You were told!\"","\"Don't let him ride out!\""};
    }

    public partial class RanchState
    {
        // One bit for each man who is down, the day the last one fell, and what the sheriff owes you.
        public int gangDown,gangDay,bounty;
        public bool Stands(int i) => (gangDown&1<<i)==0;
        public bool GangGone => gangDown==Gang.Everyone;
        // Others turn up to take their places after some days.
        public bool GangBack()
        {
            if(gangDown==0 || day-gangDay<Gang.Back) return false;
            gangDown=0; opened.RemoveAll(o=>o.id>=Gang.Pockets && o.id<Gang.Pockets+Gang.Size); return true;
        }
        // True when that was the last of them.
        public bool Downed(int i)
        {
            if(!Stands(i)) return false;
            gangDown|=1<<i; gangDay=day; bounty+=Gang.Each; if(!GangGone) return false;
            bounty+=Gang.Whole; return true;
        }
        public int CollectBounty() { int pay=bounty; cash+=pay; bounty=0; return pay; }
        bool ValidGang() { gangDown&=Gang.Everyone; gangDay=Math.Max(0,Math.Min(day,gangDay)); bounty=Math.Max(0,bounty); return true; }
    }

    // Their camp: a ring of boulders with one way in, and everything they have stolen.
    public static class Roost
    {
        // x, z, half sizes. Big stones to stand behind.
        static readonly (float x,float z,float w,float h,float d)[] stones={
            (-11.4f,1.2f,1.9f,1.8f,2.5f),(-10.8f,-9.6f,2.4f,2.3f,2.1f),(11.8f,-5.6f,2f,2f,2.6f),(3.4f,-13.4f,3f,2.3f,1.7f),(-4.2f,-13.4f,2.8f,2.6f,1.8f),(12f,8.2f,1.7f,1.5f,1.7f),(-10.6f,10.2f,2f,1.7f,1.5f),(.1f,5.1f,1.15f,.72f,.75f),(9.6f,-11.2f,1.9f,1.7f,1.8f),(.9f,-5.1f,.85f,.62f,.6f)};
        public static Country.Block[] Solids()
        {
            var all=new System.Collections.Generic.List<Country.Block>{ new(0,0,.72f,-1,.5f,Country.Stuff.Stone),new(-7.4f,-6.2f,1.5f,2.4f,1.75f),new(6.2f,-8.4f,2.4f,1.5f,1.75f),new(8.6f,2.6f,1.1f,2.3f,2.4f),
                new(-4.4f,5.5f,.85f,.7f,1.0f),new(-6.0f,5.3f,.7f,.85f,1.0f),new(3.3f,6.3f,.4f,-1,.92f),new(4.15f,6.05f,.4f,-1,.92f),new(1.95f,.75f,.24f,-1,.45f),new(-1.9f,1.3f,.24f,-1,.45f),
                new(-3.1f,-10.6f,.1f,-1,1.8f),new(.7f,-10.6f,.1f,-1,1.8f),new(-3.1f,-8.0f,.1f,-1,2.3f),new(.7f,-8.0f,.1f,-1,2.3f),new(4.9f,-4.1f,.5f,.35f,.6f) };
            foreach(var s in stones) all.Add(new(s.x,s.z,(s.w+s.d)*.42f,-1,s.h*1.45f,Country.Stuff.Stone));
            return all.ToArray();
        }
        public static void Build(Model m)
        {
            const int Canvas=0xe2d0a8,Timber=0x74482f,Red=0x8a3a2c;
            foreach(var s in stones) Stones.Lay(m,s.x,s.h*.5f,s.z,s.w,s.h,s.d,(int)(s.x*7+50)%2==0?0xa8795a:0x96705a);
            foreach(var s in stones) if(s.h>1) for(int k=0;k<4;k++) { double a=k*1.7+s.x; Stones.Lay(m,s.x+(s.w+.4f)*(float)Math.Cos(a),.02f,s.z+(s.d+.4f)*(float)Math.Sin(a),m.Rand(.2f,.45f),m.Rand(.15f,.3f),m.Rand(.2f,.4f),0x9a765c); }
            m.Set(Kit.Campfire,0,0,0,30,.85f); m.Set(Kit.Tent,-7.4f,0,-6.2f,0,.95f,0x86806f); m.Set(Kit.Tent,6.2f,0,-8.4f,90,.95f,0x7d7a72); m.Set(Kit.Wagon,8.6f,0,2.6f,90,1);
            m.Set(Kit.Boxes,-4.4f,0,5.5f,6,.95f); m.Set(Kit.Boxes,-6.0f,0,5.3f,94,.95f); m.Set(Kit.Barrel,3.3f,0,6.3f); m.Set(Kit.Barrel,4.15f,0,6.05f,70); m.Set(Kit.Stool,1.95f,0,.75f,20,.95f); m.Set(Kit.Stool,-1.9f,0,1.3f,80,.95f); m.Set(Kit.Trunk,4.9f,0,-4.1f,20,.8f);
            m.Set(Kit.Bedroll,-7.5f,.05f,-5.4f,4); m.Set(Kit.Bedroll,6.4f,.05f,-8.5f,94); m.Set(Kit.Kettle,.95f,0,-.75f,40); m.Set(Kit.Bucket,2.9f,0,1.9f); m.Set(Kit.Lantern,-4.4f,.98f,5.5f,0,.9f); m.Set(Kit.Skull,2.2f,0,11.6f,190); m.Set(Kit.Sack,7.1f,0,-1.2f,40,.8f); m.Set(Kit.Cask,2.0f,0,-9.2f);
            // Canvas on four poles over the strongbox.
            foreach(var (x,z,h) in new[]{(-3.1f,-10.6f,1.85f),(.7f,-10.6f,1.85f),(-3.1f,-8f,2.35f),(.7f,-8f,2.35f)}) m.Rod(P(x,0,z),P(x,h,z),.06f,.05f,Timber,8);
            System.Numerics.Vector3 At(float u,float v) => P(-3.25f+4.1f*u,2.36f-.5f*v-.16f*(float)Math.Sin(u*Math.PI)*(float)Math.Sin(v*Math.PI),-7.85f-2.9f*v);
            for(int i=0;i<8;i++) for(int j=0;j<5;j++) { float u=i/8f,v=j/5f,a=1/8f,b=1/5f; m.Quad(At(u,v),At(u,v+b),At(u+a,v+b),At(u+a,v),Canvas); m.Quad(At(u+a,v),At(u+a,v+b),At(u,v+b),At(u,v),0xc9b68c); }
            // A washing line of somebody else's clothes, and a board by the way in with holes shot through it.
            m.Rod(P(2.2f,0,12.26f),P(2.1f,1.7f,12.26f),.06f,.055f,Timber,8); m.Box(2.12f,1.38f,12.34f,1.25f,.42f,.06f,0x9b8a78,0,0,4); Lettering.Write(m,"KEEP OUT",(a,b,o)=>P(2.12f-a*.996f-b*.07f,1.38f-a*.07f+b,12.34f+.035f+o),0,0,.24f,1.05f,Red);
            for(int i=0;i<4;i++) m.Post(1.75f+i*.24f,12.38f,1.2f+.09f*(i*3%4),.03f,.022f,0x1d1518,7);
            for(int i=0;i<26;i++) { float x=m.Rand(-12,12),z=m.Rand(-12,12); if(x*x+z*z>150 || x*x+z*z<12) continue; Frontier.Grass(m,x,z,m.Rand(.7f,1.5f),0x94884a); }
        }
    }
}
