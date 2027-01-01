using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Silver Flats: four buildings either side of a short street, and nobody in any of them.
    public static class Ghost
    {
        const int Dark=0x3d2a27,Iron=0x4a4a50;
        static readonly int[] boards={0x8f7d6b,0x7f6d5e,0x9a8976,0x74655a,0x86735f};
        readonly struct Shell
        {
            public readonly float x,z,w,d,h,ruin; public readonly int side,seed; public readonly string sign;
            // Side is which way the front faces: -1 looks south, 1 looks north.
            public Shell(float x,float z,float w,float d,float h,int side,float ruin,int seed,string sign) { this.x=x; this.z=z; this.w=w; this.d=d; this.h=h; this.side=side; this.ruin=ruin; this.seed=seed; this.sign=sign; }
        }
        static readonly Shell[] shells={ new(-6.6f,8.4f,8.6f,6.2f,3.1f,-1,.25f,3,"SALOON"), new(6.2f,8f,7f,5.4f,2.9f,-1,.45f,8,"DRY GOODS"),
            new(8f,-8f,5.8f,4.8f,2.8f,1,.15f,14,"ASSAY"), new(-8f,-7.8f,5.6f,4.6f,2.5f,1,.6f,21,"") };
        const float Door=.95f;

        public static Country.Block[] Solids()
        {
            var all=new List<Country.Block>();
            foreach(var s in shells)
            {
                float front=s.z+s.side*s.d/2,back=s.z-s.side*s.d/2,part=(s.w/2-Door)/2;
                all.Add(new(s.x,back,s.w/2,.16f,s.h)); foreach(int k in new[]{-1,1}) { all.Add(new(s.x+k*s.w/2,s.z,.16f,s.d/2,s.h)); all.Add(new(s.x+k*(Door+part),front,part,.16f,s.h+1)); all.Add(new(s.x+k*(s.w/2-.1f),front+s.side*1.75f,.12f,-1,2.3f)); }
            }
            // The bar, the well, and everything left standing in the street.
            all.Add(new(-8.4f,9.7f,1.5f,.36f,1.1f)); all.Add(new(1.0f,2.3f,.95f,-1,.8f,Country.Stuff.Stone)); all.Add(new(-3.2f,-3.2f,1.5f,.8f,1.1f)); all.Add(new(-12.6f,-2.2f,.34f,-1,3)); all.Add(new(13f,2.6f,.62f,.62f,2.2f)); all.Add(new(4.6f,-4.2f,.36f,-1,.9f));
            return all.ToArray();
        }

        public static void Town(Model m)
        {
            foreach(var s in shells) Ruin(m,s);
            m.offset=default;
            // A bar with nothing behind it, and the table nobody finished a hand at.
            m.Box(-8.4f,.58f,9.7f,2.9f,1.06f,.5f,0x5f4334); m.Box(-8.4f,1.13f,9.65f,3.1f,.07f,.68f,0x6f5040); m.Box(-8.4f,1.3f,11.25f,2.8f,.05f,.3f,0x6a5244); foreach(int k in new[]{-1,1}) m.Box(-8.4f+k*1.2f,.75f,11.25f,.07f,1.35f,.28f,0x5a4438);
            for(int i=0;i<5;i++) m.Post(-9.4f+i*.5f,11.25f,1.32f,.24f,.045f,i%2==0?0x6a8a72:0x8a5a2c,9,.7f);
            m.Set(Kit.Round,-4.6f,.1f,8f,20); m.Set(Kit.Chair,-3.7f,.1f,8.3f,100); m.Set(Kit.Stool,-5.5f,.1f,7.6f,10); m.Set(Kit.Stool,-9.2f,.1f,8.6f,40);
            m.Set(Kit.Crate,8.9f,.1f,7.2f,14); m.Set(Kit.Basket,4.0f,.1f,6.9f,0); m.Set(Kit.Table,-8.2f,.1f,-9f,90); m.Set(Kit.Bedroll,-9.7f,.1f,-7.5f,0); m.Set(Kit.Lantern,8.1f,.1f,-9.2f,0); m.Set(Kit.Seat,7.0f,.1f,-7.9f,40);
            // Out in the street.
            m.Set(Kit.Cart,-3.2f,0,-3.2f,24); m.Set(Kit.Outhouse,13f,0,2.6f,-80); m.Set(Kit.Barrel,4.6f,0,-4.2f,0); m.Set(Kit.Skull,-.9f,.02f,-5.6f,150); m.Set(Kit.Bucket,2.2f,0,1.9f,0); m.Set(Kit.Ladder,10.1f,0,4.4f,20);
            for(int i=0;i<20;i++) { double a=i*.628+(i/10)*.31; Stones.Lay(m,1.0f+.78f*(float)Math.Cos(a),.16f+.28f*(i/10),2.3f+.78f*(float)Math.Sin(a),.27f,.2f,.24f,i%2==0?0x9a8a7c:0x786c6a); }
            m.Post(1.0f,2.3f,.03f,.05f,.62f,0x15110f,16); foreach(int k in new[]{-1,1}) m.Rod(P(1.0f+k*.92f,0,2.3f),P(1.0f+k*.86f,1.95f,2.3f),.07f,.06f,boards[0],8); m.Rod(P(.05f,1.7f,2.3f),P(1.95f,1.74f,2.3f),.06f,.06f,boards[3],8); m.Rod(P(1.0f,1.72f,2.3f),P(1.0f,.9f,2.3f),.012f,.012f,0xa08a62,5);
            Outskirts.Snag(m,-12.6f,-2.2f,1.8f);
            // The name of the place, on a board that has slipped a nail.
            foreach(int k in new[]{-1,1}) m.Rod(P(k*2.2f,0,-12.2f),P(k*2.15f,3.3f,-12.2f),.12f,.1f,boards[1],9);
            m.Rod(P(-2.5f,3.15f,-12.2f),P(2.5f,3.2f,-12.2f),.09f,.08f,boards[3],9); m.Box(0,2.62f,-12.2f,3.5f,.62f,.08f,boards[2],0,0,-6); foreach(int k in new[]{-1,1}) m.Post(k*1.5f,-12.2f,2.75f-k*.12f,.45f,.014f,Dark,5);
            float c=(float)Math.Cos(-6*.01745),t=(float)Math.Sin(-6*.01745); Lettering.Write(m,"SILVER FLATS",(a,b,o)=>P(a*c-b*t,2.62f+a*t+b*c,-12.24f-o),0,0,.34f,3.1f,0x2f2422);
            for(int i=0;i<46;i++) { float x=m.Rand(-14,14),z=m.Rand(-11.5f,11.5f); if(Math.Abs(z)<4 && m.Rand(0,1)<.55f || x*x+z*z>150) continue; Frontier.Grass(m,x,z,m.Rand(.8f,2f),0x94884a); }
        }

        static void Ruin(Model m,Shell s)
        {
            var dice=new Random(s.seed); float R(float a,float b) => a+(b-a)*(float)dice.NextDouble(); int Board() => boards[dice.Next(boards.Length)];
            float hw=s.w/2,hd=s.d/2; V At(float x,float y,float z) => P(s.x+x,y,s.z+s.side*z);
            void Plank(float x,float y,float z,float w,float h,float d,float roll=0,float yaw=0,float pitch=0) => m.Box(s.x+x,y,s.z+s.side*z,w,h,d,Board(),pitch*s.side,yaw,roll);
            // Floor, with the porch in front. z runs from the back wall at -hd to the front at hd.
            for(float x=-hw+.2f;x<hw-.1f;x+=.4f) if(dice.NextDouble()>.07*s.ruin) Plank(x,.05f,0,.385f,.1f,s.d-.1f);
            for(float x=-hw+.2f;x<hw-.1f;x+=.4f) if(dice.NextDouble()>.25*s.ruin) Plank(x,.05f,hd+1f,.385f,.09f,1.9f,0,R(-1,1));
            foreach(int k in new[]{-1,1}) { m.Rod(At(k*hw,0,-hd),At(k*hw,s.h*(1-.3f*s.ruin),-hd),.1f,.1f,boards[3],8); m.Rod(At(k*hw,0,hd),At(k*hw,s.h+1.0f,hd),.11f,.1f,boards[3],8); }
            // A wall of upright boards on two rails. Some have gone and the tops are ragged.
            void Wall(float x0,float z0,float x1,float z1,float top0,float top1,float gone)
            {
                float l=(float)Math.Sqrt((x1-x0)*(x1-x0)+(z1-z0)*(z1-z0)); int n=Math.Max(1,(int)(l/.27f)); bool across=Math.Abs(x1-x0)>Math.Abs(z1-z0);
                foreach(float f in new[]{.16f,.72f}) { float y=f*Math.Min(top0,top1); Plank((x0+x1)/2,y,(z0+z1)/2,across?l:.07f,.11f,across?.07f:l); }
                for(int i=0;i<n;i++)
                {
                    float t=(i+.5f)/n; if(dice.NextDouble()<gone) continue;
                    float h=(top0+(top1-top0)*t)*(1-gone*R(0,.35f)),x=x0+(x1-x0)*t,z=z0+(z1-z0)*t,lean=R(-1.4f,1.4f)*(1+gone*2);
                    if(across) Plank(x,h/2,z+.05f,l/n-.012f,h,.035f,lean); else Plank(x+(x>0?.05f:-.05f),h/2,z,.035f,h,l/n-.012f,0,0,lean);
                }
            }
            float low=s.h*(1-.3f*s.ruin);
            Wall(-hw,-hd,hw,-hd,low,s.h,.10f+.3f*s.ruin); Wall(-hw,-hd,-hw,hd,low,s.h,.08f+.3f*s.ruin); Wall(hw,-hd,hw,hd,s.h,s.h,.06f+.2f*s.ruin);
            Wall(-hw,hd,-Door,hd,s.h+.9f,s.h+1.05f,.05f+.12f*s.ruin); Wall(Door,hd,hw,hd,s.h+1.05f,s.h+.8f,.05f+.12f*s.ruin);
            // Over the door, and the door itself hanging by what is left of it.
            Plank(0,2.25f,hd,Door*2+.3f,.14f,.12f); for(int i=0;i<7;i++) { float h=s.h+1.05f-2.2f-R(0,.12f); Plank(-Door+.14f+i*.272f,2.2f+h/2,hd+.05f,.262f,h,.035f); }
            Plank(0,s.h+.55f,hd-.02f,s.w,.1f,.07f); m.Box(s.x,s.h+1.07f,s.z+s.side*hd,s.w*.72f,.1f,.24f,boards[3],0,0,s.ruin*1.5f);
            Plank(-Door+.06f,1.06f,hd-.5f,.06f,2.0f,1.0f,-4,-s.side*13);
            if(s.sign!="")
            {
                float y=s.h+.34f,w=Math.Min(s.w*.66f,s.sign.Length*.5f+.5f); m.Box(s.x,y,s.z+s.side*(hd+.11f),w,.66f,.07f,0xb5a58c); Lettering.Write(m,s.sign,(a,b,o)=>P(s.x-s.side*a,b,s.z+s.side*(hd+.15f+o)),0,y,.42f,w*.86f,0x3a2c28);
            }
            // Rafters, most of them, and the boards the wind hasn't had yet.
            int rafters=(int)(s.w/1.1f); var kept=new List<float>();
            for(int i=0;i<=rafters;i++)
            {
                float x=-hw+.12f+i*(s.w-.24f)/rafters; if(i>0 && i<rafters && dice.NextDouble()<s.ruin*.5) continue;
                float back=low+(s.h-low)*i/rafters; kept.Add(x); m.Rod(At(x,back-.05f,-hd-.15f),At(x,s.h+.25f,hd),.06f,.055f,boards[3],6);
            }
            for(int j=0;j<(int)(s.d/.34f);j++)
            {
                float z=-hd+.1f+j*.34f,t=(z+hd)/s.d; if(dice.NextDouble()<.25+.6*s.ruin) continue;
                float from=R(0,1)<.6f?-hw:R(-hw,0),to=R(0,1)<.6f?hw:R(0,hw),mid=(from+to)/2,l=to-from; if(l<1.5f) continue;
                float y=(low+(s.h-low)*((mid+hw)/s.w))*(1-t)+(s.h+.25f)*t; m.Box(s.x+mid,y+.06f,s.z+s.side*z,l,.04f,.31f,Board(),-s.side*(float)(Math.Atan2(s.h+.25f-low,s.d)*57.3*.55f),0,(float)(Math.Atan2(s.h-low,s.w)*57.3)*(1-t));
            }
            // The porch roof, one post of it gone to its knees.
            foreach(int k in new[]{-1,1}) m.Rod(At(k*(hw-.1f),0,hd+1.75f),At(k*(hw-.1f),2.3f,hd+1.75f),.075f,.07f,boards[0],8);
            m.Rod(At(-hw-.1f,2.28f,hd+1.75f),At(hw+.1f,2.28f,hd+1.75f),.06f,.06f,boards[3],7);
            for(float x=-hw+.2f;x<hw;x+=.42f) { if(dice.NextDouble()<.12+.55*s.ruin) continue; m.Box(s.x+x,2.47f,s.z+s.side*(hd+.93f),.39f,.04f,1.95f,Board(),s.side*11,R(-2,2)); }
        }
    }
}
