using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // The railroad's timetable and its rolling stock. Where the train is depends only on the clock.
    public static class Railroad
    {
        public const int MorningIn=570,MorningOut=630,EveningIn=990,EveningOut=1050,Freight=1320;
        // Engine, tender, express car and two coaches, from the front.
        public static readonly float[] Lengths={9,5,7.6f,8.8f,8.8f};
        public const float Gap=.5f,Total=41.2f,NorthStop=47,SouthStop=6,NorthMouth=168,SouthMouth=-248,HalfWidth=1.45f;
        const float Cruise=10,Braking=80;

        public struct Now { public bool running,freight,stopped; public float nose,speed; public int way; public int coming; }
        // stretch is how many times longer than usual the day has been set to last, so the train keeps its speed.
        public static Now At(float minutes,float stretch=1)
        {
            float v=Cruise*stretch,a=v*v/(2*Braking),slow=v/a;
            (float far,float speed) Run(float u) => u<slow?(.5f*a*u*u,a*u):(Braking+v*(u-slow),v);
            Now Stop(int from,int to,float stop,int way)
            {
                if(minutes>=from && minutes<=to) return new Now{running=true,stopped=true,nose=stop,way=way};
                bool early=minutes<from; var (far,speed)=Run(early?from-minutes:minutes-to); float nose=stop+(early?-1:1)*way*far;
                return new Now{running=On(nose,way),nose=nose,speed=speed,way=way};
            }
            var am=Stop(MorningIn,MorningOut,NorthStop,1); if(am.running) return am;
            var pm=Stop(EveningIn,EveningOut,SouthStop,-1); if(pm.running) return pm;
            float n=SouthMouth+(minutes-Freight)*v; return new Now{running=minutes>=Freight && On(n,1),freight=true,nose=n,speed=v,way=1};
        }
        static bool On(float nose,int way) { float tail=nose-way*Total; return Math.Max(nose,tail)>SouthMouth && Math.Min(nose,tail)<NorthMouth; }
        // The middle of each car, and whether it is out of the tunnel.
        public static float Middle(Now t,int car) { float back=0; for(int i=0;i<car;i++) back+=Lengths[i]+Gap; return t.nose-t.way*(back+Lengths[car]/2); }
        public static bool Shown(float z) => z>SouthMouth-6 && z<NorthMouth+6;
        // Where the train is in the way, in town coordinates.
        public static bool Hits(Now t,float x,float z,float room=.3f)
        {
            if(!t.running || Math.Abs(x-Town.Rail)>HalfWidth+room) return false; float tail=t.nose-t.way*Total;
            return z>Math.Min(t.nose,tail)-room && z<Math.Max(t.nose,tail)+room;
        }
        public static string Next(float minutes) => minutes<MorningIn?"The westbound is due at 9:30 this morning.":minutes<MorningOut?"The westbound is in. She leaves at 10:30.":
            minutes<EveningIn?"The eastbound is due at 4:30 this afternoon.":minutes<EveningOut?"The eastbound is in. She leaves at 5:30.":minutes<Freight?"No more passenger trains tonight. A freight goes through at ten.":"Nothing more until 9:30 in the morning.";

        const int Black=0x2c2a30,Jacket=0x4d5a68,Brass=0xd8a648,Red=0x9c3328,Steel=0xb4b2b0,Dark=0x3a3238,Cream=0xeadcb6,Lamp=0xffda82,Glass=0xffca6d;
        public const float RailTop=.235f,DriverRadius=.74f,Crank=.29f,WheelRadius=.37f;
        public static readonly float[] Drivers={.15f,-1.75f};
        public const float RodY=RailTop+DriverRadius,RodX=1.02f,Cross=1.55f;

        // Everything points toward +z, with the ground at zero.
        public static Model Engine()
        {
            var m=new Model{round=true}; const float axis=2.08f;
            // Frame, boiler and smokebox.
            foreach(int s in new[]{-1,1}) { m.Box(s*.44f,1.02f,-.4f,.12f,.26f,7.4f,Black); m.Box(s*1.05f,1.44f,.35f,.62f,.07f,5.6f,0x6b4a34); m.Box(s*1.36f,1.4f,.35f,.05f,.13f,5.6f,Brass); }
            m.Rod(P(0,axis,-2.1f),P(0,axis,2.75f),.68f,.62f,Jacket,20); m.Rod(P(0,axis,2.72f),P(0,axis,3.42f),.66f,.66f,Black,20); m.Rod(P(0,axis,3.40f),P(0,axis,3.47f),.60f,.56f,Dark,20); m.Rod(P(0,axis,3.46f),P(0,axis,3.53f),.15f,.12f,Brass,12); m.Box(0,axis,3.50f,.9f,.05f,.04f,Black,0,0,20);
            for(int i=0;i<5;i++) { float z=-1.75f+i*1.1f,r=.68f-.06f*(z+2.1f)/4.85f; m.Rod(P(0,axis,z-.035f),P(0,axis,z+.035f),r+.018f,r+.018f,Brass,20); }
            m.Box(0,1.35f,-1.5f,1.16f,1.2f,1.5f,Jacket);
            // The big stack that catches sparks.
            m.Post(0,3.02f,axis+.55f,.62f,.21f,Black,14); m.Post(0,3.02f,axis+1.1f,.55f,.24f,Black,16,2.15f); m.Post(0,3.02f,axis+1.65f,.36f,.52f,Black,16,.68f); m.Post(0,3.02f,axis+1.62f,.06f,.54f,Brass,16);
            // Sand dome, bell and steam dome.
            m.Post(0,1.0f,axis+.55f,.42f,.29f,Red,14); m.Ball(0,axis+1.0f,1.0f,.30f,.18f,.30f,Brass); m.Post(0,-.75f,axis+.6f,.55f,.34f,Red,14); m.Ball(0,axis+1.18f,-.75f,.35f,.24f,.35f,Brass); m.Post(0,-.75f,axis+1.38f,.16f,.05f,Brass,8); m.Post(.18f,-.75f,axis+1.3f,.3f,.045f,Brass,8);
            foreach(int s in new[]{-1,1}) m.Rod(P(s*.24f,axis+.5f,2.0f),P(s*.24f,axis+1.02f,2.0f),.03f,.03f,Brass,7); m.Rod(P(-.26f,axis+1.02f,2.0f),P(.26f,axis+1.02f,2.0f),.03f,.03f,Brass,7); m.Post(0,2.0f,axis+.68f,.3f,.21f,Brass,12,.55f);
            // Headlamp.
            m.Box(0,axis+.72f,3.5f,.62f,.08f,.62f,Black); m.Box(0,axis+1.08f,3.5f,.52f,.64f,.5f,Red); m.Box(0,axis+1.44f,3.5f,.62f,.08f,.6f,Black); m.Rod(P(0,axis+1.08f,3.72f),P(0,axis+1.08f,3.79f),.24f,.24f,Brass,16); m.Rod(P(0,axis+1.08f,3.78f),P(0,axis+1.08f,3.81f),.20f,.20f,Lamp,16);
            // Cylinders and guide bars.
            foreach(int s in new[]{-1,1}) { m.Rod(P(s*RodX,RodY,1.72f),P(s*RodX,RodY,2.78f),.31f,.31f,Red,16); foreach(float z in new[]{1.72f,2.78f}) m.Rod(P(s*RodX,RodY,z-.05f),P(s*RodX,RodY,z+.05f),.34f,.34f,Brass,16); m.Box(s*RodX,RodY+.42f,2.25f,.42f,.32f,.85f,Black); m.Box(s*.72f,RodY+.1f,2.25f,.5f,.5f,.9f,Black); foreach(int t in new[]{-1,1}) m.Box(s*RodX,RodY+t*.13f,1.25f,.06f,.05f,1.0f,Steel); }
            // Cowcatcher.
            m.Box(0,.98f,3.55f,2.3f,.26f,.2f,Red); for(int i=0;i<13;i++) { float x=-1.02f+i*.17f; m.Rod(P(x,.92f,3.64f),P(x*.94f,.34f,4.47f-Math.Abs(x)*.55f),.035f,.035f,Red,6); } foreach(int s in new[]{-1,1}) m.Rod(P(s*1.02f,.34f,3.92f),P(0,.34f,4.47f),.05f,.05f,Red,7); m.Rod(P(0,.98f,3.6f),P(0,.82f,4.35f),.06f,.05f,Black,7);
            // Cab.
            const float b0=-3.95f,b1=-2.05f,mid=(b0+b1)/2; m.Box(0,1.37f,mid-.15f,2.5f,.1f,2.3f,0x6b4a34);
            foreach(int s in new[]{-1,1})
            {
                m.Box(s*1.2f,1.82f,mid,.08f,.84f,b1-b0,Red); m.Box(s*1.2f,3.07f,mid,.08f,.24f,b1-b0,Red); foreach(float z in new[]{b0+.09f,mid,b1-.09f}) m.Box(s*1.2f,2.6f,z,.09f,.8f,.17f,Red); m.Box(s*1.245f,1.82f,mid,.02f,.52f,1.5f,Mix(Red,Brass,.35f)); m.Box(s*1.255f,1.82f,mid,.02f,.42f,1.38f,Red);
                m.Box(s*.98f,2.45f,b1-.04f,.46f,1.46f,.07f,Red); m.Box(s*.98f,2.6f,b1,.3f,.55f,.03f,Glass);
            }
            m.Box(0,3.02f,b1-.04f,2.4f,.3f,.07f,Red); for(int i=0;i<7;i++) { float a=(i-3)*.27f; m.Box(1.62f*(float)Math.Sin(a),3.24f+1.6f*((float)Math.Cos(a)-1)+.22f,mid-.08f,.46f,.07f,2.35f,Black,0,0,-a*57.3f); }
            m.Box(0,1.95f,b1-.2f,1.2f,1.1f,.3f,Black); m.Rock(0,2.1f,b1-.38f,.13f,.13f,.05f,Brass); m.Box(0,1.72f,b1-.37f,.42f,.3f,.04f,0xff7626);
            m.Box(0,.95f,-4.2f,1.7f,.2f,.5f,Black); foreach(int s in new[]{-1,1}) m.Box(s*1.05f,.75f,-3.85f,.36f,.05f,.4f,Black);
            Lettering.Write(m,"NO. 9",(u,y,o)=>P(1.27f+o,y,mid+u),0,1.82f,.27f,1.2f,Brass); Lettering.Write(m,"NO. 9",(u,y,o)=>P(-1.27f-o,y,mid-u),0,1.82f,.27f,1.2f,Brass);
            return m;
        }
        // A pair of wheels on an axle, centered on the axle.
        public static Model Wheels(float r,int spokes,int color)
        {
            var m=new Model{round=true};
            foreach(int s in new[]{-1,1})
            {
                float x=s*.74f; V Rim(int i) => P(x,r*.90f*(float)Math.Cos(i*Math.PI/12),r*.90f*(float)Math.Sin(i*Math.PI/12)); for(int i=0;i<24;i++) { m.Rod(Rim(i),Rim(i+1),r*.10f,r*.10f,Dark,6); }
                if(spokes==0) m.Rod(P(x-.03f,0,0),P(x+.03f,0,0),r*.86f,r*.86f,color,18); else for(int i=0;i<spokes;i++) { double a=i*Math.PI*2/spokes; m.Rod(P(x,0,0),P(x,r*.86f*(float)Math.Cos(a),r*.86f*(float)Math.Sin(a)),r*.07f,r*.05f,color,6); }
                m.Rod(P(x-.09f,0,0),P(x+.09f,0,0),r*.2f,r*.2f,color,10);
                if(spokes>10) { m.Box(x,-r*.55f,0,.08f,r*.34f,r*.8f,color); m.Rod(P(x,Crank,0),P(RodX*s+s*.05f,Crank,0),.055f,.055f,Steel,8); }
            }
            m.Rod(P(-.74f,0,0),P(.74f,0,0),.06f,.06f,Dark,8); return m;
        }
        // The bar joining the drivers on one side, and the long one from the piston.
        public static Model SideRod() { var m=new Model{round=true}; float l=Drivers[0]-Drivers[1]; m.Box(0,0,-l/2,.05f,.10f,l,Steel); foreach(float z in new[]{0,-l}) m.Rod(P(-.04f,0,z),P(.04f,0,z),.11f,.11f,Steel,10); return m; }
        public static Model MainRod() { var m=new Model{round=true}; m.Box(0,0,.5f,.05f,.10f,1,Steel); return m; }

        static void Trucks(Model m,params float[] at) { foreach(float z in at) foreach(int s in new[]{-1,1}) { m.Box(s*.86f,WheelRadius+RailTop+.03f,z,.10f,.14f,1.75f,Dark); m.Box(s*.86f,WheelRadius+RailTop+.13f,z,.13f,.22f,.5f,Black); foreach(int t in new[]{-1,1}) m.Rod(P(s*.84f,WheelRadius+RailTop,z+t*.58f),P(s*.95f,WheelRadius+RailTop,z+t*.58f),.12f,.10f,Black,8); } }
        public static Model Tender()
        {
            var m=new Model{round=true}; m.Box(0,1.05f,0,2.4f,.22f,4.8f,Black); Trucks(m,1.35f,-1.35f); m.Box(0,1.78f,-.05f,2.3f,1.25f,4.5f,Red); m.Box(0,2.42f,-.05f,2.44f,.08f,4.64f,Brass);
            foreach(int s in new[]{-1,1}) { m.Box(s*1.157f,1.78f,-.05f,.02f,.94f,4.1f,Brass); m.Box(s*1.168f,1.78f,-.05f,.02f,.84f,4.0f,Red); m.Box(s*1.14f,2.6f,.75f,.05f,.32f,2.7f,Red); } m.Box(0,2.45f,.75f,2.1f,.1f,2.6f,Black);
            // Cordwood, and the hatch for water.
            for(int row=0;row<3;row++) for(int i=0;i<7-row;i++) for(int k=0;k<2;k++) { float x=-.87f+i*.29f+row*.145f,z=.12f+k*1.28f; m.Rod(P(x,2.62f+row*.24f,z-.58f),P(x,2.62f+row*.24f,z+.58f),.14f,.13f,new[]{0x8a6242,0x77523a,0x9a7450}[(i+row+k)%3],8); foreach(int s in new[]{-1,1}) m.Rod(P(x,2.62f+row*.24f,z+s*.575f),P(x,2.62f+row*.24f,z+s*.59f),.115f,.115f,0xd9b57e,8); }
            m.Post(0,-1.55f,2.44f,.14f,.34f,Black,14); m.Post(0,-1.55f,2.57f,.05f,.37f,Brass,14); m.Box(0,.95f,2.5f,.3f,.16f,.35f,Black); m.Box(0,.95f,-2.5f,.3f,.16f,.35f,Black);
            foreach(int s in new[]{-1,1}) Lettering.Write(m,"D. C. & W.",(u,y,o)=>s>0?P(1.18f+o,y,-.05f+u):P(-1.18f-o,y,-.05f-u),0,1.78f,.42f,3.5f,Brass);
            return m;
        }
        // Arched roof along the car.
        static void Roof(Model m,float w,float l,float eave,float rise,int color)
        {
            const int n=10; for(int i=0;i<n;i++) { float a=-1+2f*i/n,b=-1+2f*(i+1)/n,ya=eave+rise*(1-a*a),yb=eave+rise*(1-b*b); V p=P(a*w/2,ya,-l/2),q=P(b*w/2,yb,-l/2),d=P(0,0,l); m.Plank(p,q,q+d,p+d,color,V.UnitY); foreach(int s in new[]{-1,1}) { V e=P(0,0,s*l/2); m.Plank(P(a*w/2,ya,0)+e,P(b*w/2,yb,0)+e,P(b*w/2,eave-.1f,0)+e,P(a*w/2,eave-.1f,0)+e,Mix(color,Black,.4f),P(0,0,s)); } }
            foreach(int s in new[]{-1,1}) m.Box(s*w/2,eave-.05f,0,.08f,.13f,l,Mix(color,Black,.35f));
        }
        public static Model Coach(int number)
        {
            var m=new Model{round=true}; int body=0x6f2f29,trim=0xd9b25e; const float l=8.8f,hall=7.0f,w=2.6f;
            m.Box(0,1.02f,0,2.3f,.2f,l-.1f,Black); Trucks(m,2.75f,-2.75f); foreach(int s in new[]{-1,1}) { m.Rod(P(s*.9f,.92f,-1.9f),P(s*.9f,.62f,-.8f),.03f,.03f,Dark,6); m.Rod(P(s*.9f,.62f,-.8f),P(s*.9f,.62f,.8f),.03f,.03f,Dark,6); m.Rod(P(s*.9f,.62f,.8f),P(s*.9f,.92f,1.9f),.03f,.03f,Dark,6); }
            m.Box(0,1.55f,0,w,.95f,hall,body); m.Box(0,3.08f,0,w,.36f,hall,body); m.Box(0,2.45f,0,w-.3f,1.1f,hall-.1f,0x4a2a26);
            const int n=9; for(int i=0;i<=n;i++) foreach(int s in new[]{-1,1}) m.Box(s*(w/2-.05f),2.45f,-hall/2+.1f+i*(hall-.2f)/n,.1f,1.0f,.22f,body);
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<n;i++) { float z=-hall/2+.1f+(i+.5f)*(hall-.2f)/n; m.Box(s*(w/2-.10f),2.44f,z,.03f,.86f,.56f,Glass); m.Box(s*(w/2-.06f),2.44f,z,.05f,.05f,.56f,body); m.Box(s*(w/2-.07f),2.75f,z,.05f,.26f,.56f,i%3==1?0xd8c9a0:0xc9b586); }
                foreach(float y in new[]{1.14f,1.98f,2.90f}) m.Box(s*(w/2+.012f),y,0,.03f,.05f,hall,trim); for(int i=0;i<30;i++) m.Box(s*(w/2+.005f),1.56f,-hall/2+.12f+i*(hall-.24f)/29,.015f,.74f,.03f,Mix(body,Black,.35f));
                Lettering.Write(m,"DRY CREEK & WESTERN",(u,y,o)=>s>0?P(w/2+.01f+o,y,u):P(-w/2-.01f-o,y,-u),0,3.09f,.21f,5.2f,trim); Lettering.Write(m,number.ToString(),(u,y,o)=>s>0?P(w/2+.02f+o,y,u):P(-w/2-.02f-o,y,-u),0,1.56f,.36f,1,trim);
            }
            Roof(m,w+.18f,l,3.27f,.24f,0x4b4648); m.Box(0,3.58f,0,1.25f,.34f,hall-.5f,body); for(int i=0;i<8;i++) foreach(int s in new[]{-1,1}) m.Box(s*.63f,3.58f,-hall/2+.75f+i*.79f,.03f,.17f,.46f,Glass); Roof(m,1.5f,hall-.2f,3.74f,.13f,0x4b4648); m.Post(.42f,2.4f,3.5f,.62f,.08f,Black,9);
            foreach(int e in new[]{-1,1})
            {
                // Open platforms, with steps on both sides.
                float z=e*(hall/2+.43f); m.Box(0,1.12f,z,2.4f,.08f,.86f,0x7a5a40); m.Box(0,2.15f,e*(hall/2+.03f),.8f,1.95f,.06f,Mix(body,0xffffff,.12f)); m.Box(0,2.55f,e*(hall/2+.07f),.5f,.7f,.03f,Glass); foreach(int s in new[]{-1,1}) { m.Rod(P(s*.95f,1.15f,e*4.32f),P(s*.95f,3.2f,e*4.32f),.03f,.03f,Dark,7); foreach(float y in new[]{1.55f,1.95f}) m.Rod(P(s*.95f,y,e*4.32f),P(s*.3f,y,e*4.32f),.025f,.025f,Dark,6); m.Rod(P(s*.3f,1.15f,e*4.32f),P(s*.3f,1.95f,e*4.32f),.025f,.025f,Dark,6); for(int k=0;k<3;k++) m.Box(s*(1.05f+k*.13f),.98f-k*.24f,z,.32f,.05f,.66f,Dark); foreach(int t in new[]{-1,1}) m.Box(s*1.2f,.76f,z+t*.34f,.5f,.62f,.04f,Dark); } m.Box(0,.95f,e*4.35f,.3f,.16f,.3f,Black);
            }
            return m;
        }
        public static Model Boxcar(int color,string words,bool express)
        {
            var m=new Model{round=true}; float l=express?7.6f:8.4f; const float w=2.6f; m.Box(0,1.02f,0,2.3f,.2f,l-.1f,Black); Trucks(m,l*.31f,-l*.31f); m.Box(0,2.15f,0,w-.06f,2.1f,l-.1f,Mix(color,Black,.4f));
            foreach(int s in new[]{-1,1})
            {
                int n=(int)(l/.24f); for(int i=0;i<n;i++) m.Box(s*(w/2-.02f),2.15f,-l/2+.05f+(i+.5f)*(l-.1f)/n,.05f,2.1f,(l-.1f)/n-.02f,Mix(color,i*7%3==0?0x3a2c26:0x8c7b69,.06f+.05f*(i*5%4)));
                for(int i=0;i<10;i++) m.Box(-w/2+(i+.5f)*w/10,2.15f,s*(l/2-.04f),w/10-.02f,2.1f,.05f,Mix(color,0x3a2c26,.05f*(i%4)));
                // A sliding door on its rail.
                m.Box(s*(w/2+.035f),2.1f,0,.07f,1.95f,1.7f,Mix(color,0xffffff,.09f)); m.Box(s*(w/2+.06f),3.1f,.4f,.06f,.07f,2.8f,Dark); foreach(int t in new[]{-1,1}) { m.Box(s*(w/2+.08f),2.1f,t*.8f,.04f,1.95f,.1f,Mix(color,Black,.3f)); m.Rod(P(s*(w/2+.08f),1.2f,-.72f*t),P(s*(w/2+.08f),3.0f,.72f*t),.03f,.03f,Mix(color,Black,.3f),5); }
                for(int k=0;k<6;k++) m.Rod(P(s*(w/2+.07f),1.25f+k*.33f,l/2-.7f),P(s*(w/2+.07f),1.25f+k*.33f,l/2-.25f),.02f,.02f,Dark,6); if(words!="") Lettering.Write(m,words,(u,y,o)=>s>0?P(w/2+.01f+o,y,-l*.31f+u):P(-w/2-.01f-o,y,l*.31f-u),0,2.5f,.3f,l*.3f,Cream);
                if(express) foreach(int t in new[]{-1,1}) m.Box(s*(w/2+.02f),2.45f,t*l*.42f,.04f,.5f,.4f,Glass);
            }
            Roof(m,w+.18f,l,3.2f,.36f,0x5a5052); for(int i=0;i<3;i++) m.Box((i-1)*.2f,3.62f,0,.18f,.05f,l,0x8f7050); foreach(int e in new[]{-1,1}) { m.Box(0,.95f,e*(l/2),.3f,.16f,.4f,Black); m.Rod(P(.5f,2.9f,e*(l/2+.05f)),P(.5f,3.95f,e*(l/2+.05f)),.03f,.03f,Dark,6); m.Rod(P(.5f,3.92f,e*(l/2+.05f)-.03f),P(.5f,3.92f,e*(l/2+.05f)+.03f),.2f,.2f,Dark,12); }
            return m;
        }

        // A timbered mouth in a pile of red rock, where the line leaves the map.
        public static void Tunnel(Model m,float z,int way,Func<float,float,float> land)
        {
            float x=Town.Rail; var r=new Random(41+way); float R(float a,float b) => a+(b-a)*(float)r.NextDouble();
            for(int row=0;row<4;row++) for(int i=0;i<15;i++)
            {
                float a=(i/14f*2-1),px=x+a*(12.5f-row*2.1f)+R(-.5f,.5f),pz=z+way*(1.6f+row*3.2f+R(0,1.4f)),size=R(2.0f,3.1f),high=(6.6f-row*.3f)*(float)Math.Sqrt(Math.Max(.05,1-a*a*.92))-1.2f;
                if(Math.Abs(px-x)<4.7f && row<4) continue;
                for(int k=0;k<4;k++) { float y=high*k/3.2f; if(k>0 && y>high) break; m.Rock(px+R(-.4f,.4f),land(px,pz)+y,pz+R(-.3f,.3f),size,size*.85f,size,k%2==0?0xb86a45:0xa65b3d,8); }
            }
            // Over the top.
            for(int row=0;row<4;row++) for(int i=0;i<6;i++) { float px=x-4.6f+i*1.84f; m.Rock(px,5.9f+R(-.1f,.5f)+(i is 0 or 5?-.5f:.2f),z+way*(1.9f+row*3.1f),1.9f,1.35f,2.1f,(i+row)%2==0?0xb86a45:0xc27650,8); }
            foreach(int s in new[]{-1,1}) { m.Box(x+s*2.35f,2.35f,z,.5f,4.7f,.5f,0x6d5440); m.Box(x+s*2.35f,2.35f,z+way*3,.5f,4.7f,.5f,0x5a4434); m.Box(x+s*3.0f,2.3f,z+way*6.5f,.4f,4.6f,13,0x2a2024); Lagging(s); }
            m.Box(x,4.7f,z,5.9f,.55f,.6f,0x7a5f48); m.Box(x,4.6f,z+way*6.6f,5.6f,.3f,12.8f,0x2a2024); m.Box(x,2.3f,z+way*9,5.8f,4.6f,.3f,0x141014);
            void Lagging(int s) { for(int k=0;k<6;k++) m.Box(x+s*2.72f,.45f+k*.74f,z+way*1.6f,.12f,.66f,3.2f,0x5a4434); }
        }
    }
}
