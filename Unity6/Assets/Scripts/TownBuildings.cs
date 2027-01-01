using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    public static partial class TownBuild
    {
        // The building and, apart from it, the window glass that lights up at night.
        public static (Model walls,Model lit) Build(int index)
        {
            var l=Town.Lots[index]; var m=new Model{built=true}; var lit=new Model(); flue=default;
            for(int i=0;i<index*7;i++) m.Rand(0,1);
            switch(l.kind)
            {
                case Kind.Bank: Bank(m,lit,l); break;
                case Kind.Sheriff: Jail(m,lit,l); break;
                case Kind.Saloon: Saloon(m,lit,l); break;
                case Kind.Hotel: Hotel(m,lit,l); break;
                case Kind.Smithy: Smithy(m,lit,l); break;
                case Kind.Stable: Stable(m,lit,l); break;
                case Kind.Feed: Feed(m,lit,l); break;
                case Kind.Church: Church(m,lit,l); break;
                case Kind.School: School(m,lit,l); break;
                case Kind.Depot: Depot(m,lit,l); break;
                case Kind.House: House(m,lit,l); break;
                case Kind.Land: case Kind.Doctor: Office(m,lit,l); break;
                default: Shop(m,lit,l); break;
            }
            if(flue!=default) Flues[index]=Spin(flue,l.turn)+P(l.x,0,l.z);
            m.Turn(0,l.turn,l.x,l.z,0); lit.Turn(0,l.turn,l.x,l.z);
            return (m,lit);
        }
        const float Foot=.16f;

        static void Sides(Model m,Model lit,Lot l,float y,int trim,int style=0,int each=2,float from=0)
        {
            for(int side=2;side<4;side++) for(int i=0;i<each;i++) Window(m,lit,side,side==2?-l.w/2:l.w/2,from+(l.d-from)*(i+.5f)/each,y,.78f,1.25f,trim,style);
        }
        static void Rear(Model m,Model lit,Lot l,float plane,int trim)
        {
            Door(m,lit,1,plane,-l.w*.22f,Foot,.95f,2.05f,Mix(l.wall,Ink,.35f),trim,false); Window(m,lit,1,plane,l.w*.22f,1.75f,.8f,1.1f,trim);
        }

        static void Shop(Model m,Model lit,Lot l)
        {
            float w=l.w,top=l.kind==Kind.Store?5.15f:l.w<6.2f?4.75f:4.95f; int cladding=l.look==3?1:0;
            Shell(m,w,l.d,.2f,3.35f,1.15f,true,cladding,Mix(l.wall,Raw,.35f),l.trim,false);
            Gable(m,-w/2,w/2,.24f,l.d+.35f,3.35f,1.15f,true,.32f,Shake,l.trim);
            FalseFront(m,w,top,cladding,l.wall,l.trim,l.accent,l.look);
            float glass=Math.Min(2.5f,(w-1.9f)/2-.42f),off=.78f+(w/2-.78f)/2-.04f;
            foreach(int s in new[]{-1,1}) Shopfront(m,lit,s*off,glass,Foot,l.trim,l.accent,l.kind is Kind.Store or Kind.Feed or Kind.Tailor);
            Door(m,lit,0,0,0,Foot,1.12f,2.22f,l.accent,l.trim);
            Awning(m,w-.05f,Town.Walk-.12f,3.42f,Mix(l.accent,Shake,.55f),l.trim,w>9?5:4,Town.WalkHeight);
            float sign=l.look==1?top-.03f:top-.72f; if(l.look==1) Board(m,l.sign,top-.02f,Math.Min(w*.60f,l.sign.Length*.52f+.5f),.78f,.18f,Mix(l.accent,Ink,.35f),l.trim,0xf0d9a4);
            else Board(m,l.sign,sign,Math.Min(w-.7f,l.sign.Length*.52f+.7f),.72f,.09f,Mix(l.accent,Ink,.35f),l.trim,0xf0d9a4);
            Sides(m,lit,l,1.75f,l.trim); Rear(m,lit,l,l.d,l.trim);
            Stovepipe(m,w*.27f,l.d*.62f,3.6f,5.45f);
            if(l.kind==Kind.Barber)
            {
                // Striped pole.
                var p=new[]{0xb23a30,0xe8e2d2,0x36527a}; for(int i=0;i<9;i++) m.Post(w/2-.42f,-.32f,.75f+i*.155f,.157f,.085f,p[i%3],10);
                m.Rock(w/2-.42f,2.25f,-.32f,.12f,.12f,.12f,0xc99a45,10); m.Post(w/2-.42f,-.32f,Foot,.62f,.12f,Ink,10);
            }
        }

        // A one-room office with its gable to the street.
        static void Office(Model m,Model lit,Lot l)
        {
            float w=l.w,x=w/2;
            Shell(m,w,l.d,0,3.05f,1.75f,true,0,l.wall,l.trim); Gable(m,-x,x,-.42f,l.d+.35f,3.05f,1.75f,true,.42f,Shake,l.trim);
            foreach(int s in new[]{-1,1}) Window(m,lit,0,0,s*w*.31f,1.72f,.98f,1.5f,l.trim,1);
            Door(m,lit,0,0,0,Foot,1.05f,2.15f,l.accent,l.trim);
            Awning(m,w-.1f,Town.Walk-.12f,3.12f,Mix(l.accent,Shake,.5f),l.trim,4,Town.WalkHeight);
            Board(m,l.sign,3.62f,Math.Min(w*.62f,l.sign.Length*.45f+.6f),.6f,.1f,Mix(l.accent,Ink,.4f),l.trim,0xf0d9a4);
            Sides(m,lit,l,1.72f,l.trim); Rear(m,lit,l,l.d,l.trim); Chimney(m,-w*.26f,l.d*.7f,3.1f,5.35f);
            if(l.kind==Kind.Land) { Trim(m,0,0,w*.31f+.86f,1.75f,.42f,.6f,.02f,.06f,0xe3d6b4); for(int i=0;i<4;i++) Trim(m,0,0,w*.31f+.86f,1.58f+i*.11f,.3f,.022f,.055f,.066f,Ink); }
        }

        static void Bank(Model m,Model lit,Lot l)
        {
            float w=l.w; const float top=5.35f;
            Shell(m,w,l.d,.2f,4.3f,.0f,true,2,l.wall,l.trim,false); FalseFront(m,w,top,2,l.wall,l.trim,Mix(l.wall,l.trim,.45f),0);
            Shingles(m,P(-w/2,4.32f,l.d+.2f),P(w/2,4.32f,l.d+.2f),P(w/2,4.95f,.2f),P(-w/2,4.95f,.2f),0x5b534e,.5f,true);
            foreach(int s in new[]{-1,1}) { m.Box(s*(w/2+.0f),4.62f,l.d/2,.22f,.75f,l.d,Mix(l.wall,Ink,.12f)); m.Box(s*(w/2),5.02f,l.d/2+.05f,.34f,.1f,l.d-.05f,l.trim); }
            // Stone base, corners and arched heads.
            Trim(m,0,0,0,.42f,w+.12f,.55f,0,.09f,0xb4a68c);
            foreach(int s in new[]{-1,1})
            {
                for(int k=0;k<11;k++) Trim(m,0,0,s*(w/2-(k%2==0?.21f:.14f)),.85f+k*.37f,k%2==0?.46f:.32f,.33f,0,.07f,Mix(0xc9bb9d,Ink,k%2*.05f));
                Window(m,lit,0,0,s*w*.29f,2.0f,1.15f,1.95f,l.trim,2);
                for(int k=-3;k<=3;k++) { float a=k*.36f; Trim(m,0,0,s*w*.29f+.82f*(float)Math.Sin(a),2.72f+.62f*(float)Math.Cos(a),.3f,.34f,.02f,.11f,k==0?0xe2d6b8:0xc4b595,-a*57.3f); }
            }
            Door(m,lit,0,0,0,Foot+.08f,1.35f,2.35f,0x4d3426,0xc9bb9d);
            Trim(m,0,0,0,3.32f,2.25f,.2f,0,.42f,0xc9bb9d); foreach(int s in new[]{-1,1}) { Trim(m,0,0,s*.98f,1.7f,.25f,3.08f,0,.26f,0xd5c8aa); Trim(m,0,0,s*.98f,3.12f,.36f,.18f,0,.34f,0xe2d6b8); }
            Board(m,"BANK",4.28f,3.2f,.74f,.1f,Mix(l.accent,Ink,.2f),0xd9c08a,0xe9c877);
            for(int side=2;side<4;side++) for(int i=0;i<2;i++) { Window(m,lit,side,side==2?-w/2:w/2,l.d*(i+.55f)/2,2.1f,.85f,1.5f,l.trim); for(int k=-1;k<=1;k++) Trim(m,side,side==2?-w/2:w/2,l.d*(i+.55f)/2+k*.2f,2.1f,.04f,1.5f,.13f,.16f,Iron); }
            Rear(m,lit,l,l.d,l.trim); Chimney(m,w*.28f,l.d*.72f,4.3f,6.1f);
        }

        static void Jail(Model m,Model lit,Lot l)
        {
            float w=l.w;
            Shell(m,w,l.d,.2f,3.35f,1.05f,true,3,l.wall,l.trim,false); Gable(m,-w/2,w/2,.24f,l.d+.35f,3.35f,1.05f,true,.3f,Shake,l.trim);
            FalseFront(m,w,4.85f,3,l.wall,l.trim,l.accent,3);
            foreach(int s in new[]{-1,1}) { Window(m,lit,0,0,s*w*.3f,1.8f,1.25f,1.35f,l.trim); Trim(m,0,0,s*w*.3f,2.62f,1.9f,.3f,0,.14f,0xb7ab95); }
            Door(m,lit,0,0,0,Foot,1.15f,2.2f,0x5d4030,l.trim,false); foreach(float y in new[]{.7f,1.95f}) Trim(m,0,0,0,y,1.1f,.09f,.1f,.14f,Iron);
            Awning(m,w-.05f,Town.Walk-.12f,3.3f,Mix(l.accent,Shake,.5f),l.trim,4,Town.WalkHeight,false);
            Board(m,l.sign,4.2f,4.4f,.76f,.1f,0x3a2f2a,l.trim,0xf0d9a4);
            // A tin star at each end of the board.
            foreach(int s in new[]{-1,1}) Star(m,s*3.05f,4.2f,-.12f,.3f,0xe0b659);
            for(int side=2;side<4;side++)
            {
                float plane=side==2?-w/2:w/2; for(int i=0;i<3;i++) { float u=l.d*(i+.6f)/3; Trim(m,side,plane,u,2.35f,.8f,.75f,0,.05f,Ink); lit.Plank(At(side,plane,u-.32f,2.06f,.054f),At(side,plane,u+.32f,2.06f,.054f),At(side,plane,u+.32f,2.64f,.054f),At(side,plane,u-.32f,2.64f,.054f),Lamplight,Out(side));
                    for(int k=-2;k<=2;k++) Trim(m,side,plane,u+k*.15f,2.35f,.045f,.78f,.05f,.10f,Iron); Trim(m,side,plane,u,1.93f,1,.12f,0,.12f,0xb7ab95); }
            }
            Rear(m,lit,l,l.d,l.trim); Stovepipe(m,-w*.3f,l.d*.3f,3.6f,5.3f);
        }
        static void Star(Model m,float x,float y,float z,float r,int c)
        {
            for(int i=0;i<5;i++) { float t=i*1.25664f,u=.8f; V mid=P(x,y,z-.02f),tip=P(x+r*(float)Math.Sin(t),y+r*(float)Math.Cos(t),z),a=P(x+r*.42f*(float)Math.Sin(t-u*.7854f),y+r*.42f*(float)Math.Cos(t-u*.7854f),z),b=P(x+r*.42f*(float)Math.Sin(t+u*.7854f),y+r*.42f*(float)Math.Cos(t+u*.7854f),z); m.Plank(mid,a,tip,b,c,-V.UnitZ); m.Box(tip.X,tip.Y,z+.015f,.07f,.07f,.05f,c); }
            m.Box(x,y,z+.05f,r*.8f,r*.8f,.12f,Mix(c,Ink,.2f));
        }

        static void Balcony(Model m,float w,float deep,float floor,int trim,int rail,int posts,float foot)
        {
            m.Box(0,floor-.1f,-deep/2,w,.14f,deep,Mix(trim,Raw,.5f)); m.Box(0,floor-.16f,-deep,w+.08f,.24f,.12f,trim);
            int n=(int)(w/.3f); for(int i=0;i<n;i++) m.Plank(P(-w/2+i*w/n+.01f,floor-.02f,-deep),P(-w/2+(i+1)*w/n-.01f,floor-.02f,-deep),P(-w/2+(i+1)*w/n-.01f,floor-.02f,0),P(-w/2+i*w/n+.01f,floor-.02f,0),Worn(m,Raw),V.UnitY);
            Railing(m,P(-w/2+.06f,floor,-deep+.05f),P(w/2-.06f,floor,-deep+.05f),.95f,rail); foreach(int s in new[]{-1,1}) Railing(m,P(s*(w/2-.06f),floor,-deep+.05f),P(s*(w/2-.06f),floor,0),.95f,rail);
            for(int i=0;i<posts;i++) Post(m,-w/2+.16f+(w-.32f)*i/(posts-1),-deep+.06f,foot,floor-.16f,trim);
        }

        // The biggest front in town: three bays, a gallery the whole width and a corner on the side street.
        static void Saloon(Model m,Model lit,Lot l)
        {
            float w=l.w,deep=Town.Walk-.08f; const float top=8.35f,floor=3.62f;
            Shell(m,w,l.d,.2f,7.0f,1.1f,true,0,Mix(l.wall,Raw,.4f),l.trim,false); Gable(m,-w/2,w/2,.24f,l.d+.35f,7.0f,1.1f,true,.3f,Shake,l.trim);
            FalseFront(m,w,top,0,l.wall,l.trim,l.accent,2);
            foreach(int s in new[]{-1,1})
            {
                Shopfront(m,lit,s*2.95f,2.3f,Foot,l.trim,l.accent); Shopfront(m,lit,s*6.0f,2.3f,Foot,l.trim,l.accent);
                foreach(float u in new[]{1.9f,4.1f,6.3f}) Window(m,lit,0,0,s*u,5.05f,1.0f,1.9f,l.trim,1);
                // Pilasters between the bays.
                Trim(m,0,0,s*4.48f,4.2f,.26f,8.1f,0,.13f,l.trim); Trim(m,0,0,s*4.48f,.62f,.36f,.92f,.0f,.17f,l.accent);
                // Brass lanterns either side of the doors.
                Trim(m,0,0,s*1.48f,2.72f,.07f,.07f,.05f,.42f,Iron); m.Post(s*1.48f,-.40f,2.30f,.34f,.10f,0xffda82,6,1.3f); m.Post(s*1.48f,-.40f,2.64f,.12f,.17f,Iron,6,.3f); m.Post(s*1.48f,-.40f,2.25f,.06f,.12f,Iron,6);
                // Barrels painted on boards at the ends of the sign.
                Trim(m,0,0,s*5.9f,7.35f,1.5f,.95f,0,.10f,0xd9b25c); Trim(m,0,0,s*5.9f,7.35f,1.36f,.81f,.09f,.13f,0x2f2322);
                m.Rod(P(s*5.9f-.34f,7.35f,-.15f),P(s*5.9f+.34f,7.35f,-.15f),.24f,.24f,0xa8703c,14); foreach(float u in new[]{-.26f,0,.26f}) m.Rod(P(s*5.9f+u-.03f,7.35f,-.15f),P(s*5.9f+u+.03f,7.35f,-.15f),.262f,.262f,0xd9b25c,14);
            }
            Door(m,lit,0,0,0,floor,1.05f,2.15f,l.accent,l.trim,false);
            // Swinging doors in a wide open doorway.
            Trim(m,0,0,0,1.65f,2.6f,3.15f,0,.09f,l.trim); Trim(m,0,0,0,1.5f,2.0f,2.65f,.085f,.1f,0x231a1b); lit.Plank(At(0,0,-.99f,1.78f,.103f),At(0,0,.99f,1.78f,.103f),At(0,0,.99f,2.8f,.103f),At(0,0,-.99f,2.8f,.103f),Lamplight,-V.UnitZ);
            foreach(int s in new[]{-1,1})
            {
                Trim(m,0,0,s*.50f,1.25f,.94f,1.2f,.1f,.16f,0x9c6a3f); for(int k=0;k<6;k++) Trim(m,0,0,s*.50f,.85f+k*.16f,.72f,.08f,.155f,.19f,0xb98352); Trim(m,0,0,s*.50f,1.88f,.94f,.09f,.095f,.17f,0xb98352);
            }
            Balcony(m,w,deep,floor,l.trim,Mix(l.trim,0xffffff,.2f),7,Town.WalkHeight);
            Board(m,"SALOON",7.42f,7.2f,1.12f,.11f,0x2f2322,0xd9b25c,0xf2c65b); Board(m,"LUCKY SPUR",3.12f,3.4f,.42f,deep+.12f,0x2f2322,0xd9b25c,0xf0d9a4);
            Sides(m,lit,l,1.75f,l.trim,0,4,.4f); Sides(m,lit,l,5.05f,l.trim,0,4,.4f); Rear(m,lit,l,l.d,l.trim); Chimney(m,w*.3f,l.d*.55f,7.0f,9.5f);
            // Beer, whiskey and cards for anyone coming down the side street.
            m.Box(w/2+.10f,3.55f,4.4f,.08f,1.1f,5.0f,0xd9b25c); m.Box(w/2+.13f,3.55f,4.4f,.08f,.96f,4.86f,0x2f2322); Lettering.Write(m,"WHISKEY & CARDS",(a,b,c)=>P(w/2+.17f+c,b,4.4f+a),0,3.55f,.52f,4.4f,0xf0d9a4);
        }

        static void Hotel(Model m,Model lit,Lot l)
        {
            float w=l.w,deep=Town.Walk-.08f; const float top=7.1f,floor=3.32f;
            Shell(m,w,l.d,.2f,6.1f,1.0f,true,0,Mix(l.wall,Raw,.25f),l.trim,false); Gable(m,-w/2,w/2,.24f,l.d+.35f,6.1f,1.0f,true,.3f,Shake,l.trim);
            FalseFront(m,w,top,0,l.wall,l.trim,l.accent,1);
            foreach(int s in new[]{-1,1}) { foreach(float u in new[]{2.0f,4.35f}) { Window(m,lit,0,0,s*u,1.85f,1.15f,1.85f,l.trim,1); Window(m,lit,0,0,s*u,4.65f,.95f,1.7f,l.trim,1); } }
            foreach(int s in new[]{-1,1}) Door(m,lit,0,0,s*.42f,Foot,.82f,2.25f,l.accent,l.trim); Door(m,lit,0,0,0,floor,1,2.05f,l.accent,l.trim,false);
            Balcony(m,w,deep,floor,l.trim,l.trim,5,Town.WalkHeight);
            // A second gallery roof over the balcony.
            Shingles(m,P(-w/2-.05f,5.72f,-deep-.12f),P(w/2+.05f,5.72f,-deep-.12f),P(w/2+.05f,6.12f,.02f),P(-w/2-.05f,6.12f,.02f),Mix(l.accent,Shake,.4f),.34f,true); m.Box(0,5.56f,-deep+.06f,w-.05f,.16f,.13f,l.trim);
            for(int i=0;i<5;i++) Post(m,-w/2+.16f+(w-.32f)*i/4,-deep+.06f,floor,5.5f,l.trim);
            Board(m,l.sign,7.03f,5.9f,.84f,.19f,Mix(l.accent,Ink,.3f),0xd9b25c,0xf2d9a0);
            Sides(m,lit,l,1.8f,l.trim,0,3,.4f); Sides(m,lit,l,4.65f,l.trim,0,3,.4f); Rear(m,lit,l,l.d,l.trim); Chimney(m,-w*.3f,l.d*.4f,6.1f,8.3f); Chimney(m,w*.3f,l.d*.7f,6.1f,8.3f);
        }

        static void Smithy(Model m,Model lit,Lot l)
        {
            const float bay=2.9f; float w=l.w,x=w/2;
            // The open bay across the front, with the shop behind it.
            Shell(m,w,l.d,bay,3.45f,1.35f,true,1,l.wall,l.trim); Gable(m,-x,x,-.3f,l.d+.35f,3.45f,1.35f,true,.35f,Shake,l.trim);
            foreach(int s in new[]{-1,1}) { m.Box(s*(x-.1f),1.75f,.12f,.24f,3.4f,.24f,l.trim); Batten(m,s<0?2:3,s*x,Foot,3.45f,Flat(.1f,bay),l.wall); Batten(m,s<0?3:2,s*(x-.06f),Foot,3.45f,Flat(.1f,bay),Mix(l.wall,Ink,.25f)); m.Box(s*(x-.03f),1.8f,bay/2,.05f,3.3f,bay-.1f,Mix(l.wall,Ink,.3f)); }
            m.Box(0,3.36f,.12f,w,.3f,.24f,l.trim); Batten(m,0,-.02f,3.5f,4.76f,Peak(-x,x,3.45f,4.8f),l.wall); m.Box(0,3.95f,.06f,w*.62f,.95f,.1f,Mix(l.wall,Ink,.3f));
            foreach(int s in new[]{-1,1}) Beam(m,P(s*(x-.15f),2.5f,.12f),P(s*(x-1.15f),3.3f,.12f),.14f,.14f,l.trim);
            Board(m,l.sign,3.98f,5.2f,.72f,.14f,0x2f2826,l.trim,0xf0d9a4);
            m.Box(0,.03f,bay/2,w-.3f,.06f,bay,0x4c4038);
            Door(m,lit,0,bay,0,Foot,1.15f,2.2f,0x6a4a35,l.trim,false); Window(m,lit,0,bay,2.6f,1.75f,1.2f,1.3f,l.trim);
            // Brick forge with a hood and live coals.
            m.Box(-2.6f,.45f,1.9f,2.2f,.9f,1.35f,Mortar); Brick(m,0,1.22f,.02f,.9f,-3.7f,-1.5f,0x8f5140); Brick(m,3,-1.5f,.02f,.9f,1.22f,2.58f,0x8f5140); m.Box(-2.6f,.93f,1.9f,2.35f,.1f,1.5f,0x6c5a50);
            for(int i=0;i<16;i++) m.Rock(-2.6f+m.Rand(-.6f,.6f),1.0f,1.9f+m.Rand(-.36f,.36f),.13f,.09f,.12f,i%3==0?0x37302f:Coal,5);
            foreach(int s in new[]{-1,1}) Beam(m,P(-2.6f+s*1.05f,1.9f,1.25f),P(-2.6f+s*.45f,3.1f,2.3f),.1f,.1f,Iron); m.Box(-2.6f,2.05f,2.05f,2.2f,.24f,1.5f,0x4a4242); m.Box(-2.6f,2.4f,2.2f,1.6f,.5f,1.2f,0x4a4242); m.Box(-2.6f,2.85f,2.35f,1.0f,.5f,.95f,0x4a4242); Chimney(m,-2.6f,2.45f,2.9f,5.9f,0x8f5140,.86f);
            foreach(int s in new[]{-1,1}) m.Box(-2.6f+s*1.0f,1.45f,2.55f,.12f,1.1f,.12f,Iron);
            // Bellows, anvil on a stump, and a slack tub.
            m.Box(-4.05f,.75f,1.9f,.5f,.28f,.9f,0x7a4a30,14); m.Box(-4.05f,.35f,1.9f,.4f,.7f,.5f,Raw);
            m.Post(1.35f,1.35f,0,.55f,.3f,0x76583c,12); m.Box(1.35f,.62f,1.35f,.36f,.14f,.24f,Iron); m.Box(1.35f,.76f,1.35f,.2f,.16f,.16f,Iron); m.Box(1.35f,.88f,1.35f,.62f,.13f,.22f,0x55565e); m.Rod(P(1.02f,.89f,1.35f),P(.72f,.91f,1.35f),.09f,.02f,0x55565e,8);
            Barrel(m,3.35f,1.0f,.62f,Raw); m.Post(3.35f,1.0f,.52f,.02f,.27f,0x3f6d78,12);
            // Work on the walls: shoes, tongs, and a pair of wheels to mend.
            for(int i=0;i<6;i++) { float u=1.4f+i*.38f; for(int k=0;k<5;k++) { float a=(k-2)*.7f; m.Box(u+.1f*(float)Math.Sin(a),2.78f-.1f*(float)Math.Cos(a),bay-.05f,.055f,.075f,.05f,Iron,0,0,a*57); } }
            Outskirts.Wheel(m,P(x+.18f,.62f,3.9f),P(1,.12f,0),.6f); Outskirts.Wheel(m,P(x+.18f,.55f,5.3f),P(1,.12f,0),.53f);
            Sides(m,lit,l,1.8f,l.trim,0,2,bay); Rear(m,lit,l,l.d,l.trim);
        }

        static void Stable(Model m,Model lit,Lot l)
        {
            float w=l.w,x=w/2;
            Shell(m,w,l.d,0,3.7f,2.9f,true,1,l.wall,l.trim); Gable(m,-x,x,-.35f,l.d+.35f,3.7f,2.9f,true,.4f,Shake,l.trim);
            // Big doors standing open on a dark aisle with straw on the floor.
            Trim(m,0,0,0,1.6f,3.1f,3.05f,0,.06f,l.trim); Trim(m,0,0,0,1.55f,2.75f,2.85f,.055f,.075f,0x241b1a); lit.Plank(At(0,0,-1.3f,.4f,.078f),At(0,0,1.3f,.4f,.078f),At(0,0,1.3f,2.8f,.078f),At(0,0,-1.3f,2.8f,.078f),0xffc057,-V.UnitZ);
            foreach(int s in new[]{-1,1})
            {
                float u=s*2.32f; Trim(m,0,0,u,1.55f,1.5f,2.9f,.03f,.12f,Mix(l.wall,Ink,.12f)); foreach(float y in new[]{.28f,1.55f,2.82f}) Trim(m,0,0,u,y,1.5f,.15f,.115f,.15f,l.trim);
                foreach(int t in new[]{-1,1}) Trim(m,0,0,u+t*.68f,1.55f,.14f,2.7f,.115f,.15f,l.trim); foreach(int k in new[]{0,1}) Beam(m,At(0,0,u-.6f*s,.38f+k*1.27f,.135f),At(0,0,u+.6f*s,1.45f+k*1.27f,.135f),.05f,.13f,l.trim);
                Window(m,lit,0,0,s*4.1f,2.0f,.75f,.8f,l.trim,2);
            }
            // Loft door, hoist and hay.
            Trim(m,0,0,0,4.75f,1.55f,1.6f,0,.07f,l.trim); Trim(m,0,0,0,4.72f,1.3f,1.35f,.065f,.08f,0x2a1f1b); for(int i=0;i<9;i++) m.Rock(-.45f+i%5*.23f,4.16f+i/5*.2f,-.16f,.2f,.13f,.12f,0xcfa650,5);
            Beam(m,P(0,6.05f,.4f),P(0,6.05f,-1.25f),.16f,.18f,Raw); m.Post(0,-1.1f,5.25f,.75f,.022f,0xc9b083,6); m.Rock(0,5.2f,-1.1f,.08f,.11f,.05f,Iron);
            Board(m,l.sign,3.55f,5.4f,.7f,.12f,0x33262a,l.trim,0xf0d9a4);
            for(int side=2;side<4;side++) for(int i=0;i<4;i++) Window(m,lit,side,side==2?-x:x,l.d*(i+.5f)/4,1.9f,.7f,.65f,l.trim,2);
            m.Box(0,6.95f,l.d*.5f,1.1f,.9f,1.1f,l.wall); foreach(int s in new[]{-1,1}) { m.Box(s*.33f,7.6f,l.d*.5f,.95f,.09f,1.5f,Shake,0,0,-s*38); for(int k=0;k<4;k++) m.Box(0,6.7f+k*.16f,l.d*.5f+s*.56f,.8f,.05f,.05f,l.trim); }
            m.Post(0,l.d*.5f,7.7f,.6f,.03f,Iron,6); m.Box(0,8.25f,l.d*.5f,.75f,.05f,.05f,Iron,0,35);
            Rear(m,lit,l,l.d,l.trim);
        }

        static void Feed(Model m,Model lit,Lot l)
        {
            float w=l.w,x=w/2;
            Shell(m,w,l.d,.2f,3.7f,1.3f,true,1,l.wall,l.trim,false); Gable(m,-x,x,.24f,l.d+.35f,3.7f,1.3f,true,.3f,Shake,l.trim); FalseFront(m,w,5.3f,1,l.wall,l.trim,l.accent,3);
            // Sliding freight door beside a small office door.
            Trim(m,0,0,-1.5f,1.55f,2.6f,2.75f,0,.05f,0x261d1b); Trim(m,0,0,-2.35f,1.55f,1.9f,2.75f,.05f,.13f,Mix(l.wall,Ink,.15f)); Beam(m,At(0,0,-3.2f,.3f,.15f),At(0,0,-1.5f,2.8f,.15f),.05f,.16f,l.trim); Trim(m,0,0,-1.6f,2.98f,4.2f,.1f,.05f,.18f,Iron);
            Door(m,lit,0,0,.75f,Foot,1.05f,2.15f,l.accent,l.trim); Window(m,lit,0,0,2.75f,1.8f,1.2f,1.4f,l.trim,2);
            Awning(m,w-.05f,Town.Walk-.12f,3.5f,Mix(l.accent,Shake,.6f),l.trim,4,Town.WalkHeight,false);
            Board(m,l.sign,4.42f,5.9f,.82f,.1f,0xd8c59b,l.trim,0x5b2f22);
            Sides(m,lit,l,1.9f,l.trim); Rear(m,lit,l,l.d,l.trim);
        }

        static void Pointed(Model m,Model lit,int side,float plane,float u,float y,float w,float h,int trim)
        {
            Window(m,lit,side,plane,u,y,w,h,trim,2); float top=y+h/2+.1f;
            for(int i=0;i<5;i++) { float t=i/5f; Trim(m,side,plane,u,top+i*.13f,(w+.2f)*(1-t*t),.14f,.0f,.085f,trim); if(i<4) Trim(m,side,plane,u,top+i*.13f,w*(1-t*t)-.14f,.14f,.08f,.1f,Glass); }
        }
        static void Church(Model m,Model lit,Lot l)
        {
            float w=l.w,x=w/2;
            Shell(m,w,l.d,1.2f,3.9f,3.3f,true,0,l.wall,l.trim); Gable(m,-x,x,.8f,l.d+.35f,3.9f,3.3f,true,.35f,Mix(Shake,l.accent,.5f),l.trim);
            for(int side=2;side<4;side++) for(int i=0;i<4;i++) Pointed(m,lit,side,side==2?-x:x,1.2f+(l.d-1.2f)*(i+.5f)/4,2.15f,.72f,1.6f,l.trim);
            foreach(int s in new[]{-1,1}) Pointed(m,lit,0,1.2f,s*2.6f,2.1f,.7f,1.5f,l.trim);
            // The tower stands forward of the nave.
            const float half=1.3f,deep=2.6f,belfry=7.1f;
            m.Box(0,belfry/2,deep/2,half*2-.04f,belfry,deep-.04f,Mix(l.wall,Ink,.25f));
            Lapped(m,0,0,.16f,belfry,Flat(-half,half),l.wall); foreach(int side in new[]{2,3}) Lapped(m,side,side==2?-half:half,.16f,belfry,Flat(0,deep),l.wall); Lapped(m,1,deep,5.4f,belfry,Flat(-half,half),l.wall);
            foreach(int s in new[]{-1,1}) foreach(float z in new[]{.02f,deep-.02f}) { m.Box(s*half,belfry/2,z,.2f,belfry,.2f,l.trim); m.Box(s*(half-.08f),belfry+1.05f,z+(z<1?.1f:-.1f),.24f,1.9f,.24f,l.trim); }
            m.Box(0,belfry+.06f,deep/2,half*2+.4f,.18f,deep+.4f,l.trim); m.Box(0,belfry+2.05f,deep/2,half*2+.4f,.2f,deep+.4f,l.trim); m.Box(0,belfry+.32f,deep/2,half*2-.2f,.06f,deep-.2f,Old);
            for(int side=0;side<4;side++) { float plane=side==0?0:side==1?deep:side==2?-half:half; float mid=side<2?0:deep/2; Trim(m,side,plane,mid,belfry+1.72f,half*2-.4f,.5f,-.22f,-.02f,l.trim); Trim(m,side,plane,mid,belfry+.55f,half*2-.4f,.09f,-.2f,-.06f,l.trim); for(int k=-3;k<=3;k++) Trim(m,side,plane,mid+k*.28f,belfry+.4f,.05f,.4f,-.16f,-.1f,l.trim); }
            // The bell.
            m.Box(0,belfry+1.55f,deep/2,.12f,.12f,deep-.3f,Raw); m.Post(0,deep/2,belfry+.85f,.68f,.42f,0xa67f3c,14,.45f); m.Post(0,deep/2,belfry+.8f,.08f,.46f,0x8d6a30,14); m.Rock(0,belfry+.76f,deep/2,.09f,.09f,.09f,Iron);
            // Spire.
            float foot=belfry+2.13f,tip=foot+3.7f; V[] c={P(-half-.22f,foot,-.22f),P(half+.22f,foot,-.22f),P(half+.22f,foot,deep+.22f),P(-half-.22f,foot,deep+.22f)}; V peak=P(0,tip,deep/2);
            for(int i=0;i<4;i++) { V a=c[i],b=c[(i+1)%4],near=V.UnitY*.001f; Shingles(m,a,b,V.Lerp(b,peak,.985f)+near,V.Lerp(a,peak,.985f)+near,Mix(Shake,l.accent,.5f),.36f); }
            m.Post(0,deep/2,tip-.25f,.5f,.07f,l.trim,8); m.Box(0,tip+.6f,deep/2,.1f,.95f,.1f,0xc9a04c); m.Box(0,tip+.75f,deep/2,.52f,.1f,.1f,0xc9a04c);
            foreach(int s in new[]{-1,1}) { Trim(m,0,0,s*.46f,1.4f,.88f,2.45f,.05f,.13f,0x6b4430); for(int k=0;k<4;k++) Trim(m,0,0,s*(.18f+k*.19f),1.4f,.02f,2.4f,.125f,.135f,Ink); foreach(float y in new[]{.65f,2.2f}) Trim(m,0,0,s*.46f,y,.8f,.06f,.125f,.15f,Iron); }
            Trim(m,0,0,0,1.42f,2.2f,2.7f,0,.055f,l.trim); for(int i=0;i<5;i++) { float t=i/5f; Trim(m,0,0,0,2.82f+i*.17f,2.2f*(1-t*t),.18f,0,.1f,l.trim); if(i<4) { Trim(m,0,0,0,2.82f+i*.17f,1.9f*(1-t*t)-.1f,.17f,.095f,.115f,Glass); } }
            Pointed(m,lit,0,0,0,4.9f,.8f,1.2f,l.trim); Trim(m,0,0,0,6.35f,1.05f,1.05f,0,.08f,l.trim,45);
            Steps(m,1.7f,1.5f); Rear(m,lit,l,l.d,l.trim); Stovepipe(m,2.2f,l.d*.8f,5.1f,7.2f);
        }
        static void Steps(Model m,float half,float deep) { m.Box(0,Town.WalkHeight/2,-deep/2,half*2,Town.WalkHeight,deep,Pale); m.Box(0,.045f,-deep-.18f,half*1.6f,.09f,.36f,Raw); }

        static void School(Model m,Model lit,Lot l)
        {
            float w=l.w,x=w/2;
            Shell(m,w,l.d,0,3.4f,2.2f,true,0,l.wall,l.trim); Gable(m,-x,x,-.4f,l.d+.35f,3.4f,2.2f,true,.38f,Shake,l.trim);
            foreach(int s in new[]{-1,1}) Window(m,lit,0,0,s*2.3f,1.85f,.95f,1.6f,l.trim,2); Door(m,lit,0,0,0,Foot,1.2f,2.25f,0x4c5f56,l.trim);
            for(int side=2;side<4;side++) for(int i=0;i<3;i++) Window(m,lit,side,side==2?-x:x,l.d*(i+.5f)/3,1.9f,.95f,1.7f,l.trim,2);
            Board(m,l.sign,3.85f,3.2f,.62f,.1f,0xe4dcc6,l.trim,0x3f2a26);
            m.Box(0,5.55f,1.0f,1.1f,.8f,1.1f,l.wall); foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) m.Box(s*.46f,6.3f,1+t*.46f,.12f,.9f,.12f,l.trim); m.Post(0,1,6.05f,.5f,.28f,0xa67f3c,12,.45f); m.Box(0,6.55f,1,1.04f,.09f,.09f,Raw); foreach(int e in new[]{-1,1}) m.Box(e*.46f,6.55f,1,.1f,.1f,1.0f,Raw); m.Box(0,6.78f,1,1.25f,.1f,1.25f,l.trim); m.Post(0,1,6.8f,.75f,.85f,Shake,4,.02f);
            Steps(m,1.7f,1.5f); Rear(m,lit,l,l.d,l.trim); Chimney(m,w*.24f,l.d*.8f,3.8f,6.1f);
        }

        static void Depot(Model m,Model lit,Lot l)
        {
            float w=l.w,x=w/2;
            // The trackside front, with the platform roof on heavy brackets.
            Shell(m,w,l.d,0,3.6f,1.8f,false,1,l.wall,l.trim); Gable(m,-x-.7f,x+.7f,0,l.d,3.6f,1.8f,false,1.55f,0x6d5348,l.trim);
            for(int side=0;side<2;side++)
            {
                float plane=side==0?0:l.d; Trim(m,side,plane,0,1.12f,w+.05f,.14f,0,.09f,l.trim);
                for(int i=0;i<7;i++) { float u=-x+.35f+(w-.7f)*i/6; Trim(m,side,plane,u,1.9f,.17f,3.35f,0,.1f,l.trim); Beam(m,At(side,plane,u,2.25f,.06f),At(side,plane,u,2.93f,1.25f),.13f,.13f,l.trim); Beam(m,At(side,plane,u,2.98f,0),At(side,plane,u,2.98f,1.42f),.13f,.13f,l.trim); }
            }
            // Ticket bay, waiting room, and freight door.
            m.Box(0,1.75f,-.35f,2.3f,3.1f,.8f,Mix(l.wall,l.trim,.2f)); foreach(int s in new[]{-1,0,1}) Window(m,lit,0,-.75f,s*.68f,1.9f,.52f,1.3f,l.trim,2); m.Box(0,3.3f,-.4f,2.6f,.12f,1.0f,l.trim);
            Door(m,lit,0,0,3.4f,PlatformStep,1.15f,2.15f,l.accent,l.trim); Window(m,lit,0,0,6.3f,1.85f,1.15f,1.5f,l.trim); Window(m,lit,0,0,-2.6f,1.85f,.95f,1.5f,l.trim);
            Trim(m,0,0,-5.6f,1.75f,2.6f,2.5f,0,.06f,l.trim); Trim(m,0,0,-5.6f,1.72f,2.35f,2.3f,.055f,.1f,Mix(l.wall,Ink,.25f)); Beam(m,At(0,0,-6.7f,.7f,.12f),At(0,0,-4.5f,2.75f,.12f),.05f,.16f,l.trim); Beam(m,At(0,0,-4.5f,.7f,.12f),At(0,0,-6.7f,2.75f,.12f),.05f,.16f,l.trim);
            Door(m,lit,1,l.d,-3.4f,Foot,1.15f,2.15f,l.accent,l.trim); foreach(float u in new[]{-6.4f,0,2.9f,6.2f}) Window(m,lit,1,l.d,u,1.85f,1.1f,1.5f,l.trim); m.Box(-3.4f,.09f,l.d+.6f,2.2f,.18f,1.1f,Pale);
            for(int side=2;side<4;side++)
            {
                float plane=side==2?-x:x; Window(m,lit,side,plane,l.d/2,1.9f,1.2f,1.5f,l.trim);
                // The town's name on both ends, for people on the train.
                float sum=l.d; Func<float,float,float,V> face=(a,b,c)=>At(side,plane,side==2?sum-a:a,b,.21f+c);
                Trim(m,side,plane,l.d/2,3.75f,4.3f,.78f,0,.17f,l.trim); Trim(m,side,plane,l.d/2,3.75f,4.1f,.6f,.15f,.21f,0xe9dfc4); Lettering.Write(m,"DRY CREEK",face,l.d/2,3.75f,.4f,3.7f,0x3a2a26);
            }
            // Signs over both long sides.
            Func<float,float,float,V> track=(a,b,c)=>At(0,-1.5f,a,b,.11f+c),town=(a,b,c)=>At(1,l.d+1.5f,-a,b,.11f+c);
            foreach(var (side,plane,face) in new[]{(0,-1.5f,track),(1,l.d+1.5f,town)}) { Trim(m,side,plane,0,3.18f,4.6f,.72f,0,.08f,l.trim); Trim(m,side,plane,0,3.18f,4.4f,.55f,.07f,.11f,0xe9dfc4); Lettering.Write(m,"DRY CREEK",face,0,3.18f,.38f,3.9f,0x3a2a26); foreach(int s in new[]{-1,1}) Trim(m,side,plane,s*1.9f,3.0f,.1f,.5f,-.4f,.02f,l.trim); }
            Chimney(m,2.2f,l.d*.45f,4.6f,6.6f); Chimney(m,-3.2f,l.d*.45f,4.6f,6.6f);
        }
        const float PlatformStep=.44f;

        static void House(Model m,Model lit,Lot l)
        {
            float w=l.w,d=l.d,x=w/2; int leaf=l.accent; bool tall=l.floors==2;
            float eave=tall?5.3f:2.85f; bool deep=l.look==1 || l.look==2 && w<6.1f; float rise=(deep?w:d)*(l.look==4?.42f:.30f);
            int door=Mix(l.trim,l.accent,.6f);
            if(l.look==2) { Logs(m,w,d,eave,rise,deep,l.wall); } else if(l.look==3) { Adobe(m,w,d,l.wall); eave=3.05f; rise=0; } else Shell(m,w,d,0,eave,rise,deep,0,l.wall,l.trim);
            if(l.look!=3) Gable(m,deep?-x:-x-.35f,deep?x:x+.35f,deep?-.38f:0,deep?d+.35f:d,eave,rise,deep,.4f,l.look==4?0x565055:Shake,l.trim);
            float off=w*.30f,half=Town.Porch(l);
            foreach(int s in new[]{-1,1}) { Window(m,lit,0,0,s*off,1.68f,.82f,1.3f,l.trim,l.look==1 || tall?1:0); if(tall) Window(m,lit,0,0,s*off,4.2f,.78f,1.25f,l.trim,1); }
            if(tall) Window(m,lit,0,0,0,4.2f,.78f,1.25f,l.trim,1); if(deep && l.look==1) Window(m,lit,0,0,0,eave+rise*.36f,.5f,.62f,l.trim);
            Door(m,lit,0,0,0,Foot,.98f,2.08f,door,l.trim,false);
            for(int side=2;side<4;side++) { float plane=side==2?-x:x; foreach(float t in new[]{.28f,.72f}) { Window(m,lit,side,plane,d*t,1.68f,.76f,1.15f,l.trim); if(tall) Window(m,lit,side,plane,d*t,4.2f,.74f,1.15f,l.trim); } }
            Rear(m,lit,l,d,l.trim);
            // Porch: deck, roof, posts, and rails on the grander ones.
            m.Box(0,Town.WalkHeight/2,-Town.PorchDepth/2,half*2,Town.WalkHeight,Town.PorchDepth,Mix(Raw,l.trim,.12f)); int n=(int)(half*2/.24f); for(int i=0;i<n;i++) m.Plank(P(-half+i*half*2/n+.01f,Town.WalkHeight+.004f,-Town.PorchDepth),P(-half+(i+1)*half*2/n-.01f,Town.WalkHeight+.004f,-Town.PorchDepth),P(-half+(i+1)*half*2/n-.01f,Town.WalkHeight+.004f,0),P(-half+i*half*2/n+.01f,Town.WalkHeight+.004f,0),Worn(m,Pale),V.UnitY);
            float roof=l.look==3?2.75f:2.82f;
            if(l.look==3) { m.Box(0,2.62f,-.85f,half*2+.2f,.16f,Town.PorchDepth+.1f,Raw); for(int i=0;i<9;i++) m.Rod(P(-half+.15f+i*(half*2-.3f)/8,2.75f,.1f),P(-half+.15f+i*(half*2-.3f)/8,2.75f,-Town.PorchDepth-.25f),.06f,.06f,0x8a6444,7); foreach(int s in new[]{-1,1}) m.Post(s*(half-.2f),-Town.PorchDepth+.15f,Town.WalkHeight,2.4f,.11f,0x8a6444,9); }
            else
            {
                Shingles(m,P(-half-.1f,roof-.42f,-Town.PorchDepth-.16f),P(half+.1f,roof-.42f,-Town.PorchDepth-.16f),P(half+.1f,roof,.02f),P(-half-.1f,roof,.02f),l.look==4?0x565055:Mix(Shake,leaf,.3f),.33f);
                m.Box(0,roof-.56f,-Town.PorchDepth+.08f,half*2,.14f,.12f,l.trim); int posts=l.look==2?2:4; for(int i=0;i<posts;i++) Post(m,-half+.12f+(half*2-.24f)*i/(posts-1),-Town.PorchDepth+.08f,Town.WalkHeight,roof-.56f,l.trim,l.look!=2);
                if(l.look==1 || l.look==4 || tall) foreach(int s in new[]{-1,1}) { float a=half-.12f,b=a-(half*2-.24f)/3; Railing(m,P(s*b,Town.WalkHeight,-Town.PorchDepth+.08f),P(s*a,Town.WalkHeight,-Town.PorchDepth+.08f),.8f,l.trim); Railing(m,P(s*a,Town.WalkHeight,-Town.PorchDepth+.08f),P(s*a,Town.WalkHeight,0),.8f,l.trim); }
            }
            if(l.look==4)
            {
                // Bay window, gingerbread and an iron crest.
                foreach(int s in new[]{-1,1}) for(int i=0;i<6;i++) m.Box(s*(.35f+i*.55f),2.2f,-Town.PorchDepth+.06f,.1f,.24f,.05f,l.trim,0,0,s*35); for(int i=0;i<13;i++) m.Post(-x+.3f+i*(w-.6f)/12,d/2,eave+rise+.05f,.26f,.025f,Iron,5,.2f);
                m.Box(0,eave+.55f,.35f,1.9f,1.5f,1.2f,l.wall); Window(m,lit,0,-.25f,0,eave+.55f,.7f,.85f,l.trim); Gable(m,-1,1,-.4f,d/2,eave+1.2f,.9f,true,.2f,0x565055,l.trim);
            }
            Chimney(m,x*(l.look%2==0?-.55f:.55f),d*.62f,l.look==3?2.9f:eave,(l.look==3?3.4f:eave+rise)+.95f,l.look==2 || l.look==3?0x9d8a72:0x9a5e49,.72f,l.look==2 || l.look==3);
            // Out back: a privy, and firewood along the wall.
            float px=w*.32f*(l.look%2==0?1:-1),pz=d+3.4f; Privy(m,px,pz,Mix(l.wall,Raw,.6f)); Woodpile(m,-px,d+.42f,1.9f);
            // Flower boxes and a rocking chair.
            if(l.look!=2) foreach(int s in new[]{-1,1}) { m.Box(s*off,.86f,-.24f,.95f,.17f,.24f,door); for(int i=0;i<6;i++) if(Kits.Real) { if(i%2==0) Kits.Flowers(m,s*off-.30f+i*.15f,.93f,-.25f,1.15f,(l.look*.31f+i*.17f)%1,new[]{0xc4513d,0xe0b04e,0xd8c8d8}[l.look%3]); } else m.Rock(s*off-.38f+i*.15f,1.0f,-.25f,.09f,.11f,.09f,i%2==0?0x6f8a4a:new[]{0xc4513d,0xe0b04e,0xd8c8d8}[l.look%3],5); }
            Chair(m,-half+.75f,-.8f,Town.WalkHeight,l.trim);
        }
        static void Logs(Model m,float w,float d,float eave,float rise,bool deep,int color)
        {
            float x=w/2; m.Box(0,eave/2+.05f,d/2,w-.12f,eave-.1f,d-.12f,0xb9a88c); int n=(int)Math.Round((eave-.1f)/.27f); float h=(eave-.08f)/n;
            for(int k=0;k<n;k++)
            {
                float y=.1f+h*(k+.5f); int c=Worn(m,color,.3f);
                foreach(float z in new[]{.08f,d-.08f}) m.Rod(P(-x-.22f,y,z),P(x+.22f,y,z),h*.52f,h*.50f,c,8); foreach(int s in new[]{-1,1}) m.Rod(P(s*(x-.08f),y+h*.5f,-.18f),P(s*(x-.08f),y+h*.5f,d+.18f),h*.50f,h*.52f,Mix(c,Ink,.08f),8);
            }
            for(int i=0;i<6;i++) { float t=(i+.5f)/6; m.Box(0,eave+rise*t,d/2,deep?(w-.05f)*(1-t-.09f):w-.1f,rise/6+.01f,deep?d-.1f:(d-.05f)*(1-t-.09f),Mix(color,Ink,.35f)); }
            foreach(int side in deep?new[]{0,1}:new[]{2,3}) { float a=side<2?-x:0,b=side<2?x:d; Batten(m,side,side==0?.02f:side==1?d-.02f:side==2?-x+.02f:x-.02f,eave-.05f,eave+rise-.04f,Peak(a,b,eave,eave+rise),Mix(color,Raw,.4f)); }
        }
        static void Adobe(Model m,float w,float d,int color)
        {
            m.stuff=Mud; float x=w/2; m.Box(0,1.62f,d/2,w,3.24f,d,color); foreach(int s in new[]{-1,1}) { m.Box(s*(x-.12f),3.32f,d/2,.3f,.3f,d+.04f,Mix(color,0xffffff,.05f)); m.Box(0,3.32f,s<0?.12f:d-.12f,w+.04f,.3f,.3f,Mix(color,0xffffff,.05f)); }
            m.Box(0,.2f,d/2,w+.1f,.42f,d+.1f,Mix(color,0x7a5a42,.35f)); m.stuff=0; for(int i=0;i<8;i++) foreach(int s in new[]{0,1}) m.Rod(P(-x+.45f+i*(w-.9f)/7,2.98f,s==0?.1f:d-.1f),P(-x+.45f+i*(w-.9f)/7,2.98f,s==0?-.3f:d+.3f),.08f,.08f,0x7a5638,8);
        }

        static void Barrel(Model m,float x,float z,float high=.86f,int color=0x7d5638,float foot=0)
        {
            if(Kits.Real) { bool wide=color!=0x7d5638; m.Set(wide?Kit.Cask:Kit.Barrel,x,foot,z,x*97+z*41,high/.9f); return; }
            m.Post(x,z,foot,high/2,.29f,color,12,1.16f); m.Post(x,z,foot+high/2,high/2,.336f,color,12,.862f); foreach(float t in new[]{.12f,.36f,.64f,.88f}) m.Post(x,z,foot+high*t-.02f,.045f,.30f+.045f*(1-Math.Abs(t-.5f)*2),Iron,12); m.Post(x,z,foot+high-.02f,.03f,.26f,Mix(color,Ink,.3f),12);
        }
        static void Crate(Model m,float x,float z,float s,float foot=0,float turn=0)
        {
            if(Kits.Real) { m.Set(Kit.Tray,x,foot,z,turn,s/.58f); return; }
            m.Box(x,foot+s/2,z,s*.94f,s*.96f,s*.94f,Mix(Pale,Ink,.35f),0,turn); for(int i=0;i<4;i++) m.Box(x,foot+s*(.13f+i*.247f),z,s,s*.21f,s,Mix(Pale,i%2==0?Raw:Old,.35f),0,turn);
        }
        static void Privy(Model m,float x,float z,int color)
        {
            if(Kits.Real) { m.Set(Kit.Outhouse,x,0,z); return; }
            m.Box(x,1.1f,z,1.12f,2.2f,1.12f,Mix(color,Ink,.35f)); foreach(int side in new[]{0,1}) Batten(m,side,z+(side==0?-1:1)*.57f,.02f,2.2f,Flat(x-.57f,x+.57f),color); foreach(int side in new[]{2,3}) Batten(m,side,x+(side==2?-1:1)*.57f,.02f,2.2f,Flat(z-.57f,z+.57f),color);
            Trim(m,0,z-.57f,x,1.02f,.72f,1.85f,.03f,.08f,Mix(color,0xffffff,.1f)); m.Post(x,z-.655f,1.6f,.02f,.01f,Ink); Trim(m,0,z-.57f,x,1.6f,.2f,.2f,.075f,.09f,Ink,45);
            Shingles(m,P(x-.72f,2.15f,z+.72f),P(x+.72f,2.15f,z+.72f),P(x+.72f,2.55f,z-.72f),P(x-.72f,2.55f,z-.72f),Shake);
        }
        static void Woodpile(Model m,float x,float z,float w) { int n=(int)(w/.2f); for(int row=0;row<4;row++) for(int i=0;i<n-row%2;i++) { float u=x-w/2+.1f+(i+row%2*.5f)*.2f,y=.1f+row*.17f; m.Rod(P(u,y,z-.24f),P(u,y,z+.24f),.1f,.095f,Worn(m,0x8a6a48,.3f),7); m.Rod(P(u,y,z-.245f),P(u,y,z-.25f),.075f,.075f,0xcaa878,7); } }
        public static void Chair(Model m,float x,float z,float foot,int color)
        {
            if(Kits.Real) { m.Set(Kit.Chair,x,foot,z,0,1,Mix(color,0x2e1a10,.45f)); return; }
            m.Box(x,foot+.44f,z,.5f,.06f,.48f,color); foreach(int s in new[]{-1,1}) { m.Box(x+s*.22f,foot+.23f,z-.2f,.05f,.46f,.05f,color); m.Box(x+s*.22f,foot+.56f,z+.22f,.05f,1.12f,.05f,color); } for(int i=0;i<3;i++) m.Box(x,foot+.68f+i*.17f,z+.22f,.44f,.08f,.03f,color);
        }

        // The ranch house: squared-off logs chinked with mud, a cedar roof and a fieldstone chimney. Paint goes on the roof, the door and the trim.
        public static Model Cabin(int swatch,bool expanded)
        {
            const float w=4.75f,d=3.46f,x=w/2,floor=.3f,eave=2.3f,rise=1.22f; const int log=0x8a6a4a,Teal=0x3c6a68;
            var m=new Model{built=true}; int trim=swatch==0?0x6e4d33:Mix(RanchBuildings.Colors[swatch],0xd9ccb0,.15f),door=swatch==0?Teal:RanchBuildings.Colors[swatch],roof=swatch==0?Shake:Mix(RanchBuildings.Colors[swatch],Shake,.45f);
            m.offset=P(-4.6f,0,2.67f); var kept=flue;
            m.stuff=Rubble; m.Box(0,floor/2,d/2,w+.1f,floor,d+.1f,0x8d8272); m.stuff=0;
            m.offset+=P(0,floor-.1f,0); Logs(m,w,d,eave,rise,true,log); m.offset-=P(0,floor-.1f,0);
            float top=eave+floor-.1f; Gable(m,-x,x,-.5f,d+.38f,top,rise,true,.38f,roof,trim);
            foreach(int s in new[]{-1,1})
            {
                Window(m,m,0,-.1f,s*1.46f,1.52f,.84f,.98f,trim); foreach(int k in new[]{-1,1}) { float u=s*1.46f+k*.66f; Trim(m,0,-.1f,u,1.52f,.3f,1.14f,.0f,.05f,door); foreach(float y in new[]{1.18f,1.86f}) Trim(m,0,-.1f,u,y,.28f,.07f,.05f,.08f,Mix(door,Ink,.3f)); }
                Window(m,m,3,x+.05f,d/2+s*.62f,1.55f,.66f,.84f,trim); Window(m,m,2,-x-.05f,d/2+s*.62f,1.55f,.66f,.84f,trim);
            }
            // A plank door on iron straps.
            Trim(m,0,-.1f,0,floor+.98f,1.24f,2.06f,0,.07f,trim); for(int i=-2;i<=2;i++) Trim(m,0,-.1f,i*.192f,floor+.95f,.186f,1.86f,.06f,.11f,Mix(door,Ink,.05f*(i&1)+.04f));
            foreach(float y in new[]{floor+.3f,floor+1.62f}) { Trim(m,0,-.1f,-.14f,y,.66f,.06f,.11f,.13f,Iron); m.Post(-.47f,-.24f,y-.05f,.1f,.022f,Iron,8); } m.Ball(.36f,floor+.92f,-.26f,.035f,.035f,.035f,0xa8823c);
            // Porch, clear of the shipping crate at the side.
            const float deep=1.55f,deck=.28f,half=1.8f; m.Box(0,deck/2-.03f,-deep/2,half*2-.06f,deck-.06f,deep,Mix(Old,Ink,.35f)); for(int i=0;i<18;i++) m.Box(-half+half*2*(i+.5f)/18,deck-.025f,-deep/2-.03f,half*2/18-.012f,.05f,deep+.08f,Worn(m,Raw,.35f));
            m.Box(0,.08f,-deep-.24f,1.5f,.16f,.42f,Worn(m,Old));
            Shingles(m,P(-half-.2f,2.18f,-deep-.22f),P(half+.2f,2.18f,-deep-.22f),P(half+.2f,2.62f,-.02f),P(-half-.2f,2.62f,-.02f),roof,.33f); m.Rod(P(-half-.14f,2.08f,-deep),P(half+.14f,2.08f,-deep),.085f,.08f,log,9);
            foreach(float u in new[]{-half+.1f,-.78f,.78f,half-.1f}) { m.Rod(P(u,deck,-deep),P(u+.02f,2.06f,-deep),.085f,.075f,log,9); foreach(int s in new[]{-1,1}) if(Math.Abs(u+s*.34f)<half+.15f) Beam(m,P(u,1.68f,-deep),P(u+s*.34f,2.02f,-deep),.07f,.07f,log); }
            // Lantern by the steps, and the star over the door.
            m.Post(.66f,-deep,1.86f,.16f,.012f,Iron,7); if(Kits.Real) m.Set(Kit.Lantern,.66f,1.56f,-deep,20,.95f); else m.Post(.66f,-deep,1.6f,.26f,.09f,0xffda82,8);
            Star(m,0,3.02f,-.06f,.25f,0xc9a663);
            Chimney(m,1.57f,2.56f,2.5f,4.05f,0x8d8272,.68f,true);
            if(Kits.Real) { m.Set(Kit.Rocker,-1.35f,deck,-.78f,14); m.Set(Kit.Sack,1.5f,deck,-.5f,40,.9f); }
            if(expanded)
            {
                // A dormer, porch rails and flowers under the windows.
                foreach(int s in new[]{-1,1})
                {
                    Railing(m,P(s*.78f,deck,-deep),P(s*(half-.1f),deck,-deep),.72f,trim); Trim(m,0,-.1f,s*1.46f,.86f,1.0f,.2f,.02f,.28f,trim);
                    for(int i=0;i<5;i++) if(Kits.Real) Kits.Flowers(m,s*1.46f-.38f+i*.19f,.94f,-.26f,1.1f,(i*.23f+.1f)%1,i%2==0?0xc4513d:0xe0b04e);
                }
                m.Box(0,top+.66f,.55f,1.5f,.84f,1.3f,Mix(log,Ink,.2f)); Batten(m,0,-.1f,top+.24f,top+1.5f,Peak(-.75f,.75f,top+1.05f,top+1.52f),Mix(log,Raw,.5f)); Window(m,m,0,-.1f,0,top+.68f,.62f,.62f,trim); Gable(m,-.75f,.75f,-.38f,1.9f,top+1.05f,.46f,true,.2f,roof,trim);
            }
            m.offset=default; flue=kept; return m;
        }
    }
}
