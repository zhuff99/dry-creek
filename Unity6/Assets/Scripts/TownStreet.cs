using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Everything out of doors in town: walks, lamps, wagons, yards, and the railroad with its platform.
    public static partial class TownBuild
    {
        public enum Prop { Barrels,Crates,Bench,Trough,Buggy,Freight,Coffins,Sawhorse,Sacks,Luggage,Hay,Laundry,Garden,Coop,Stocks,Swing,Notice }
        // w and d are half the ground each one takes up. Zero can be walked through.
        public static readonly (Prop kind,float x,float z,int turn,float w,float d)[] Props={
            (Prop.Barrels,-30.8f,9.25f,0,.75f,.4f),(Prop.Crates,-38.9f,9.2f,0,.6f,.45f),(Prop.Bench,-37.5f,9.35f,0,.85f,.3f),(Prop.Bench,-63.8f,9.35f,0,.85f,.3f),(Prop.Notice,-69.6f,9.5f,0,.5f,.2f),(Prop.Barrels,2,9.25f,0,.75f,.4f),(Prop.Bench,-10.7f,9.35f,0,.85f,.3f),(Prop.Bench,26.9f,9.35f,0,.85f,.3f),(Prop.Bench,19.2f,9.35f,0,.85f,.3f),
            (Prop.Sawhorse,37.4f,9.1f,0,1.05f,.4f),(Prop.Barrels,60.8f,9.3f,0,.75f,.4f),(Prop.Bench,-46.3f,-9.35f,180,.85f,.3f),(Prop.Coffins,-22.9f,-9.45f,180,1,.35f),(Prop.Bench,-3.4f,-9.35f,180,.85f,.3f),(Prop.Barrels,-9.4f,-9.3f,180,.6f,.4f),(Prop.Sacks,62.6f,-9.25f,180,.95f,.45f),(Prop.Crates,67.8f,-9.2f,180,.6f,.45f),
            (Prop.Trough,-19.9f,-6.7f,0,1.1f,.4f),(Prop.Trough,-37,6.6f,0,1.1f,.4f),(Prop.Trough,41,6.6f,0,1.1f,.4f),(Prop.Buggy,-62,-5.3f,0,1.7f,.9f),(Prop.Freight,64.4f,4.9f,0,2.3f,1.1f),(Prop.Hay,28.2f,-19.6f,0,1.2f,.9f),(Prop.Freight,72.1f,-11.6f,90,1.1f,2.3f),
            (Prop.Luggage,92.2f,9.6f,0,.85f,.5f),(Prop.Bench,90.7f,21.4f,270,.3f,.85f),(Prop.Crates,90.9f,25.6f,0,.6f,.6f),(Prop.Barrels,90.8f,28.6f,90,.4f,.75f),(Prop.Freight,84,29.6f,0,2.3f,1.1f),
            (Prop.Laundry,-4.8f,-48.7f,0,0,0),(Prop.Laundry,-16.9f,48.1f,0,0,0),(Prop.Laundry,110.2f,24.6f,90,0,0),(Prop.Laundry,24.5f,-49.6f,0,0,0),
            (Prop.Garden,-38.1f,43.6f,0,0,0),(Prop.Garden,57.5f,41.4f,0,0,0),(Prop.Garden,-17.9f,41.9f,0,0,0),(Prop.Garden,-25.6f,-43.5f,0,0,0),(Prop.Garden,-55.6f,-42.6f,0,0,0),(Prop.Garden,40.8f,-42.6f,0,0,0),(Prop.Garden,110.6f,12.6f,0,0,0),
            (Prop.Coop,-8.9f,42.9f,0,.9f,.7f),(Prop.Coop,26,-43.6f,0,.9f,.7f),(Prop.Swing,33.6f,43.9f,0,1.6f,.5f),(Prop.Stocks,16.4f,38.6f,0,1.1f,.35f)};

        // Single things left about: what, where, which way round, how big, and half the ground it blocks. Zero can be stepped over.
        public static readonly (Kit kit,float x,float z,float turn,float size,float w,float d)[] Dressing={
            // On the boardwalks.
            (Kit.Rocker,-61.9f,9.3f,180,1,.35f,.4f),(Kit.Barrel,-70,9.45f,0,1,.38f,.35f),(Kit.Seat,-55.2f,9.55f,0,1,.75f,.3f),(Kit.Basket,-40.0f,9.5f,20,.7f,0,0),(Kit.Churn,-32.0f,9.5f,0,.9f,.2f,.2f),(Kit.Grindstone,-33.4f,9.5f,0,.9f,.5f,.25f),(Kit.Stool,-23.4f,9.4f,0,.75f,.25f,.25f),
            (Kit.Cask,-12.6f,9.45f,40,1,.34f,.34f),(Kit.Rocker,-.9f,9.3f,165,1,.35f,.4f),(Kit.Lantern,-12.6f,9.45f,20,1.1f,0,0),(Kit.Trunk,20.4f,9.5f,0,.7f,.5f,.3f),(Kit.Rocker,25.1f,9.3f,190,1,.35f,.4f),(Kit.Ladder,43.6f,9.45f,90,.8f,.4f,.35f),(Kit.Bucket,36.0f,9.5f,0,1,0,0),(Kit.Anvil,53.6f,8.9f,70,.95f,.36f,.36f),(Kit.Bucket,54.4f,9.3f,120,1,0,0),(Kit.Cask,62.5f,8.6f,0,1,.34f,.34f),
            (Kit.Rocker,-64.9f,-9.3f,0,1,.35f,.4f),(Kit.Crate,-38.2f,-9.55f,90,.8f,.5f,.25f),(Kit.Boxes,-43.4f,-10.9f,10,.9f,.8f,.75f),(Kit.Basket,-3.5f,-9.7f,0,.6f,0,0),(Kit.Cask,-1.9f,-9.45f,0,1,.34f,.34f),(Kit.Bale,69.3f,-9.1f,80,1,.33f,.5f),(Kit.Bale,69.3f,-9.1f,86,.96f,0,0),(Kit.Rocker,50.0f,-9.3f,10,1,.35f,.4f),
            // Alleys between the buildings.
            (Kit.Boxes,-28.7f,11.6f,70,1,.85f,.9f),(Kit.Barrel,-27.1f,10.6f,0,1,.4f,.4f),(Kit.Cask,-26.8f,11.5f,60,1,.36f,.36f),(Kit.Handcart,-15.6f,12.2f,80,1,.65f,1.3f),(Kit.Outhouse,-44.0f,21.5f,10,1,.6f,.95f),(Kit.Barrel,46.4f,10.8f,0,1,.4f,.4f),(Kit.Boxes,47.9f,12.3f,20,.95f,.85f,.8f),(Kit.Ladder,45.6f,12.6f,10,1,.9f,.5f),
            (Kit.Barrel,-28.3f,-10.9f,0,1,.4f,.4f),(Kit.Cask,-29.1f,-11.4f,0,1,.36f,.36f),(Kit.Tray,-28.4f,-12.0f,24,1.1f,.35f,.3f),(Kit.Haycart,-56.9f,-13.2f,4,.8f,.9f,2.4f),(Kit.Skull,16.3f,-7.9f,40,1,0,0),(Kit.Pump,13.4f,-18.2f,200,1,.35f,.3f),(Kit.Bucket,13.3f,-17.4f,0,1,0,0),(Kit.Bale,31.6f,-20.4f,0,1,.52f,.32f),(Kit.Bale,31.7f,-20.35f,7,1,0,0),(Kit.Bale,30.7f,-21.2f,80,1,.33f,.52f),
            // The market, past the forge.
            (Kit.Stall,70.2f,10.6f,0,1,1.6f,.85f),(Kit.Stall,77.5f,10.8f,-3,1,1.6f,.85f),(Kit.Fruit,67.7f,9.7f,15,1,.28f,.28f),(Kit.Fruit,67.8f,10.35f,-8,1,.28f,.28f),(Kit.Sack,73.6f,10.9f,30,.8f,.6f,.6f),(Kit.Barrel,74.9f,10.2f,0,1,.4f,.4f),(Kit.Basket,75.0f,9.3f,0,.8f,0,0),(Kit.Handcart,81.6f,11.6f,190,1,1.3f,.65f),(Kit.Crate,79.6f,9.6f,95,.9f,.5f,.26f),(Kit.Boxes,67.2f,12.9f,8,.95f,.85f,.8f),(Kit.Bale,80.8f,9.4f,12,1,.52f,.32f),
            // Homesteaders camped where the wagons turn round.
            (Kit.Wagon,80.2f,-16.2f,-14,1,2.3f,1.1f),(Kit.Campfire,79.8f,-11.9f,20,.9f,.75f,.6f),(Kit.Tent,86.0f,-16.4f,8,1,1.5f,2.6f),(Kit.Trunk,76.4f,-13.9f,15,.7f,.5f,.35f),(Kit.Stool,77.3f,-11.2f,0,.7f,0,0),(Kit.Bedroll,82.9f,-13.2f,70,.95f,0,0),(Kit.Barrel,77.2f,-17.6f,0,.9f,.36f,.36f),(Kit.Bucket,81.2f,-12.9f,50,1,0,0),
            // The depot yard.
            (Kit.Trunk,91.0f,11.1f,90,.7f,.33f,.5f),(Kit.Boxes,86.3f,27.0f,0,1,.9f,.85f),(Kit.Sack,85.9f,25.0f,10,.9f,.7f,.7f),(Kit.Coach,78.8f,24.6f,76,1,1.3f,2.1f)};
        // Five sacks of something, thrown down the way a tired man throws them.
        public static void Pile(Model m,float x,float y,float z,float turn,float size)
        {
            float a=turn*.0174533f,c=(float)Math.Cos(a),s=(float)Math.Sin(a); foreach(var (u,v,w,r) in new[]{(-.27f,0f,0f,84f),(.05f,0f,.06f,97f),(.36f,0f,-.03f,88f),(-.10f,.17f,.02f,91f),(.20f,.18f,.05f,80f)}) m.Set(Kit.Sack,x+(u*c+w*s)*size,y+v*size,z+(w*c-u*s)*size,turn+r,size);
        }
        static void Strew(Model m,bool north)
        {
            if(!Kits.Real) return;
            foreach(var p in Dressing)
            {
                if(p.z>0!=north) continue; float foot=0; foreach(var k in Town.Decks) if(p.x>k.x0 && p.x<k.x1 && p.z>k.z0 && p.z<k.z1) foot=k.h; if(p.x>Town.PlatformWest && p.x<Town.PlatformEast && p.z>5) foot=Town.PlatformHeight;
                // A bale on a bale, and a lamp on a cask.
                if(p.w==0) foreach(var q in Dressing) if(q.w>0 && Math.Abs(q.x-p.x)<.12f && Math.Abs(q.z-p.z)<.12f) foot+=q.kit==Kit.Bale?.37f:.90f; if(p.kit==Kit.Sack) Pile(m,p.x,foot,p.z,p.turn,p.size); else m.Set(p.kit,p.x,foot,p.z,p.turn,p.size);
            }
        }

        // The parts share nothing, so they can be made side by side. The last ones are the railroad.
        public const int StreetParts=6;
        public static Model Street(int part)
        {
            var m=new Model(); for(int i=0;i<part*11;i++) m.Rand(0,1);
            switch(part)
            {
                case 0: Walks(m,true); break;
                case 1: Walks(m,false); break;
                case 2: for(int i=0;i<Props.Length;i++) if(Props[i].z<0) Place(m,i); Strew(m,false); HorseModels.Livery(m); break;
                case 3: for(int i=0;i<Props.Length;i++) if(Props[i].z>=0) Place(m,i); Strew(m,true); Arch(m); break;
                case 4: Track(m); break;
                case 5: Platform(m); break;
            }
            return m;
        }
        public static Model Shade() { var m=new Model(); foreach(var t in Town.Trees) Frontier.Tree(m,t.x,t.z,t.size,.9f); return m; }

        static void Walks(Model m,bool north)
        {
            foreach(var k in Town.Decks)
            {
                if(k.x1-k.x0<12 || k.z0>0!=north) continue;
                float mid=(k.z0+k.z1)/2,deep=k.z1-k.z0; int n=(int)((k.x1-k.x0)/.29f); float w=(k.x1-k.x0)/n;
                m.Box((k.x0+k.x1)/2,Town.WalkHeight*.4f,mid,k.x1-k.x0,Town.WalkHeight*.8f,deep-.1f,Mix(Old,Ink,.4f));
                for(int i=0;i<n;i++)
                {
                    int c=Worn(m,Pale,.35f); float x=k.x0+(i+.5f)*w,end=m.Rand(-.04f,.04f);
                    m.Box(x,Town.WalkHeight-.025f,mid+end,w-.018f,.05f,deep+.04f,c);
                }
                float edge=north?k.z0:k.z1; m.Box((k.x0+k.x1)/2,Town.WalkHeight-.09f,edge,k.x1-k.x0,.12f,.07f,Raw);
            }
            foreach(var (x,z) in Town.Lamps) if(z>0==north && x<Town.PlatformWest-1) Lamp(m,x,z,0);
            foreach(var r in Town.Rails) if(r.z>0==north) HorseModels.Rail(m,r.x,r.z);
            // Steps where the side streets leave the walk.
            foreach(var l in Town.Lots)
            {
                if(l.turn!=(north?0:180) || l.Home || l.kind is Kind.Church or Kind.School or Kind.Stable) continue;
                var s=l.At(0,Town.Walk+.2f); m.Box(s.x,.05f,s.z,1.7f,.1f,.42f,Raw);
            }
            // Loose stones, tracks and dung swept to the edges.
            for(int i=0;i<900;i++)
            {
                float x=m.Rand(-73,88),z=(north?1:-1)*m.Rand(.2f,7.4f);
                m.Rock(x,.012f,z,m.Rand(.03f,.16f),.016f,.06f,i%3==0?0xc2a27a:i%3==1?0xb18558:0xdcc096,5);
            }
            if(north) return;
            // Ruts down the middle.
            for(int s=-1;s<=1;s+=2) for(int k=0;k<2;k++) for(float x=-74;x<94;x+=1.5f)
            {
                float a=s*(1.5f+k*1.45f)+.22f*(float)Math.Sin(x*.13f+k+s),b=s*(1.5f+k*1.45f)+.22f*(float)Math.Sin((x+1.5f)*.13f+k+s);
                m.Plank(P(x,.006f,a-.07f),P(x+1.5f,.006f,b-.07f),P(x+1.5f,.006f,b+.07f),P(x,.006f,a+.07f),0xb98a58,V.UnitY);
            }
        }

        static void Lamp(Model m,float x,float z,float foot)
        {
            m.Post(x,z,foot,.35f,.11f,Iron,8,.75f); m.Post(x,z,foot+.3f,2.15f,.05f,Iron,8); m.Post(x,z,foot+2.4f,.07f,.14f,Iron,6);
            m.Post(x,z,foot+2.46f,.36f,.115f,0xffda82,6,1.35f); for(int i=0;i<4;i++) { float a=i*1.5708f+.78f; m.Rod(P(x+.11f*(float)Math.Cos(a),foot+2.45f,z+.11f*(float)Math.Sin(a)),P(x+.17f*(float)Math.Cos(a),foot+2.84f,z+.17f*(float)Math.Sin(a)),.014f,.014f,Iron,4); }
            m.Post(x,z,foot+2.82f,.2f,.2f,Iron,6,.25f); m.Rock(x,foot+3.05f,z,.05f,.06f,.05f,Iron,6); m.Box(x,foot+2.2f,z,.5f,.03f,.03f,Iron);
        }

        static void Arch(Model m)
        {
            const float g=Town.Gate; foreach(int s in new[]{-1,1}) { m.Post(g,s*6.3f,0,5.3f,.19f,0x7a5a40,10,.88f); foreach(int t in new[]{-1,1}) m.Rod(P(g+t*1.0f,0,s*6.3f),P(g+t*.05f,1.8f,s*6.3f),.09f,.08f,0x7a5a40,8); for(int i=0;i<7;i++) m.Rock(g+.5f*(float)Math.Cos(i*.9f),.12f,s*6.3f+.5f*(float)Math.Sin(i*.9f),.24f,.2f,.2f,0x9a8c7c,6); }
            m.Rod(P(g,5.0f,-7.1f),P(g,5.0f,7.1f),.16f,.15f,0x7a5a40,10); m.Rod(P(g,3.85f,-6.4f),P(g,3.85f,6.4f),.09f,.09f,0x7a5a40,8);
            m.Box(g,4.42f,0,.12f,.98f,6.6f,0x5b3f2e); m.Box(g,4.42f,0,.17f,.8f,6.3f,0x6e4d37);
            Lettering.Write(m,"DRY CREEK",(a,b,c)=>At(2,g-.085f,-a,b,c),0,4.42f,.56f,5.6f,0xf0dcae); Lettering.Write(m,"DRY CREEK",(a,b,c)=>At(3,g+.085f,a,b,c),0,4.42f,.56f,5.6f,0xf0dcae);
            // Longhorns over the sign.
            m.Rock(g,5.32f,0,.15f,.24f,.17f,0xe6dcc6,8); foreach(int s in new[]{-1,1}) { m.Rod(P(g,5.4f,s*.12f),P(g,5.5f,s*.85f),.075f,.055f,0xd9c9a4,8); m.Rod(P(g,5.5f,s*.85f),P(g-.08f,5.95f,s*1.25f),.055f,.012f,0x6d5a48,8); m.Rock(g-.13f,5.36f,s*.07f,.04f,.05f,.04f,Ink,6); }
        }

        static void Place(Model m,int index)
        {
            var p=Props[index]; int first=m.points.Count,stood=m.Stood; float foot=0; foreach(var k in Town.Decks) if(p.x>k.x0 && p.x<k.x1 && p.z>k.z0 && p.z<k.z1) foot=k.h; if(p.x>Town.PlatformWest && p.x<Town.PlatformEast && p.z>5) foot=Town.PlatformHeight;
            switch(p.kind)
            {
                case Prop.Crates when Kits.Real: m.Set(Kit.Box,0,foot,0,4,.95f); m.Set(Kit.Tray,-.2f,foot+.475f,0,-14,.85f); m.Set(Kit.Fruit,.32f,foot+.47f,.02f,11,.72f); break;
                case Prop.Buggy when Kits.Real: m.Set(Kit.Handcart,0,0,0,0,1.1f); Pile(m,-.1f,.72f,0,20,.8f); break;
                case Prop.Freight when Kits.Real: m.Set(Kit.Haycart,0,0,0,90,.80f); m.Set(Kit.Barrel,-.9f,.62f,.12f,30,.85f); m.Set(Kit.Cask,-.2f,.62f,-.15f,80,.85f); m.Set(Kit.Box,.9f,.62f,0,84,.8f); break;
                case Prop.Sacks when Kits.Real: Pile(m,-.2f,foot,0,10,1); m.Set(Kit.Sack,.62f,foot,.05f,70); break;
                case Prop.Luggage when Kits.Real: m.Set(Kit.Trunk,-.3f,foot,0,6,.66f); m.Set(Kit.Trunk,-.26f,foot+.45f,0,-11,.5f); m.Set(Kit.Crate,.55f,foot,.05f,8,.7f); m.Set(Kit.Basket,.56f,foot+.34f,0,70,.6f); break;
                case Prop.Hay when Kits.Real: for(int i=0;i<7;i++) m.Set(Kit.Bale,i<4?(i%2-.5f)*1.08f:i<6?(i-4.5f)*1.0f:.05f,i<4?0:i<6?.37f:.74f,i<4?(i/2-.5f)*.66f:.04f,i*7%5*2-4+(i%3==0?180:0)); break;
                case Prop.Barrels: Barrel(m,-.38f,0,.86f,0x7d5638,foot); Barrel(m,.34f,.06f,.8f,0x8b6646,foot); break;
                case Prop.Crates: Crate(m,-.22f,0,.72f,foot,6); Crate(m,.42f,.12f,.5f,foot,-12); Crate(m,-.2f,.04f,.46f,foot+.72f,20); break;
                case Prop.Bench: m.Box(0,foot+.45f,0,1.6f,.07f,.42f,Pale); m.Box(0,foot+.78f,.21f,1.6f,.24f,.05f,Pale); foreach(int s in new[]{-1,1}) { m.Box(s*.68f,foot+.22f,0,.08f,.44f,.38f,Raw); m.Box(s*.68f,foot+.65f,.21f,.07f,.5f,.06f,Raw); } break;
                case Prop.Trough: m.Box(0,.32f,0,2,.44f,.62f,Raw); m.Box(0,.52f,0,1.8f,.05f,.44f,Model.Still); foreach(int s in new[]{-1,1}) m.Box(s*.8f,.12f,0,.18f,.24f,.72f,Old); for(int s=-1;s<=1;s+=2) m.Box(s*.55f,.32f,0,.06f,.46f,.66f,Iron); break;
                case Prop.Buggy:
                    foreach(int s in new[]{-1,1}) { Outskirts.Wheel(m,P(-.85f,.62f,s*.72f),P(0,0,1),.62f); Outskirts.Wheel(m,P(.75f,.52f,s*.72f),P(0,0,1),.52f); }
                    foreach(float x in new[]{-.85f,.75f}) { m.Rod(P(x,.57f,-.75f),P(x,.57f,.75f),.045f,.045f,Iron,8); m.Box(x,.65f,0,.3f,.09f,.5f,Iron); } m.Box(-.05f,.74f,0,2.2f,.12f,.86f,0x3a2a28); m.Box(-.45f,.98f,0,.75f,.36f,.92f,0x54342c); m.Box(-.45f,1.2f,0,.7f,.12f,.88f,0x7a3b30); m.Box(-.82f,1.42f,0,.12f,.5f,.9f,0x7a3b30,0,0,8); m.Box(.95f,.95f,0,.06f,.45f,.86f,0x3a2a28,0,0,-14);
                    foreach(int s in new[]{-1,1}) { m.Rod(P(-.8f,1.2f,s*.46f),P(-.5f,2.05f,s*.46f),.022f,.022f,Iron,6); m.Rod(P(-.15f,1.1f,s*.46f),P(-.2f,2.05f,s*.46f),.022f,.022f,Iron,6); m.Rod(P(1.0f,.62f,s*.36f),P(2.6f,.35f,s*.36f),.035f,.03f,Raw,7); } m.Box(-.35f,2.1f,0,1.15f,.07f,1.05f,0x2f2628,0,0,3); m.Box(-.93f,1.85f,0,.05f,.5f,1.03f,0x2f2628,0,0,8); break;
                case Prop.Freight:
                    foreach(int s in new[]{-1,1}) { Outskirts.Wheel(m,P(-1.25f,.68f,s*.88f),P(0,0,1),.68f); Outskirts.Wheel(m,P(1.2f,.55f,s*.88f),P(0,0,1),.55f); } foreach(float x in new[]{-1.25f,1.2f}) { m.Rod(P(x,.61f,-.9f),P(x,.61f,.9f),.06f,.06f,Iron,8); m.Box(x,.76f,0,.2f,.2f,1.2f,Raw); }
                    m.Box(0,.92f,0,3.7f,.12f,1.35f,Raw); foreach(int s in new[]{-1,1}) for(int k=0;k<3;k++) m.Box(0,1.08f+k*.19f,s*.66f,3.7f,.17f,.06f,Worn(m,0x6f7f6a)); foreach(int s in new[]{-1,1}) m.Box(s*1.83f,1.25f,0,.06f,.55f,1.3f,0x6f7f6a);
                    m.Rod(P(1.8f,.8f,0),P(3.3f,.3f,0),.055f,.045f,Raw,8); Crate(m,-.9f,.05f,.75f,.98f,8); Crate(m,-.05f,-.15f,.6f,.98f,-15); Barrel(m,.85f,.2f,.8f,0x7d5638,.98f); m.Box(.75f,1.12f,-.36f,.7f,.26f,.42f,0xcbb68a,0,12); break;
                case Prop.Coffins: foreach(int s in new[]{-1,1}) { m.Box(s*.42f,foot+.92f,.1f,.62f,1.85f,.3f,s<0?0x7a5a3e:0x8f6c4a,-7); m.Box(s*.42f,foot+1.02f,-.09f,.5f,1.6f,.05f,s<0?0x8a6848:0xa07c58,-7); m.Box(s*.42f,foot+1.35f,-.12f,.07f,.42f,.03f,0xc9a04c,-7); m.Box(s*.42f,foot+1.42f,-.13f,.24f,.07f,.03f,0xc9a04c,-7); } break;
                case Prop.Sawhorse: foreach(int s in new[]{-1,1}) { m.Box(s*.65f,foot+.72f,0,.12f,.1f,.7f,Raw); foreach(int t in new[]{-1,1}) m.Rod(P(s*.65f+.05f,foot,t*.3f),P(s*.65f,foot+.7f,t*.1f),.04f,.04f,Raw,6); } for(int i=0;i<3;i++) m.Box(0,foot+.80f+i*.055f,-.12f+i*.1f,2.1f,.05f,.26f,Worn(m,0xc79c66)); for(int i=0;i<9;i++) m.Rock(m.Rand(-.5f,.6f),foot+.015f,m.Rand(-.4f,.3f),.09f,.015f,.06f,0xdcc08c,5); break;
                case Prop.Sacks: for(int i=0;i<7;i++) m.Ball(-.62f+i%4*.42f+(i>3?.2f:0),foot+.17f+(i>3?.27f:0),i%2*.08f,.26f,.19f,.33f,Mix(0xcbb68a,0xa58a60,i%3*.3f)); break;
                case Prop.Luggage:
                    m.Box(0,foot+.42f,0,1.6f,.08f,.8f,Raw); foreach(int s in new[]{-1,1}) { foreach(int t in new[]{-1,1}) Outskirts.Wheel(m,P(s*.5f,foot+.24f,t*.42f),P(0,0,1),.23f); m.Rod(P(s*.5f,foot+.24f,-.42f),P(s*.5f,foot+.24f,.42f),.03f,.03f,Iron,6); m.Box(s*.5f,foot+.33f,0,.08f,.14f,.7f,Iron); } m.Rod(P(.78f,foot+.42f,0),P(1.3f,foot+.95f,0),.03f,.03f,Iron,6);
                    m.Box(-.38f,foot+.65f,0,.72f,.38f,.55f,0x6b4430); m.Box(-.38f,foot+.86f,0,.74f,.06f,.57f,0x53342a); foreach(int s in new[]{-1,1}) m.Box(-.38f+s*.2f,foot+.67f,0,.05f,.44f,.59f,0xb8913f); m.Box(.32f,foot+.6f,.05f,.5f,.28f,.4f,0x5d6d54,0,14); m.Box(.3f,foot+.82f,.03f,.42f,.16f,.32f,0x8c3f34,0,-10); break;
                case Prop.Hay: for(int i=0;i<40;i++) { float a=i*2.4f,r=.95f*(float)Math.Sqrt(1-i/44f); m.Rock(r*(float)Math.Cos(a),.12f+i*.031f,r*.75f*(float)Math.Sin(a),.36f,.2f,.3f,i%3==0?0xd6b25e:0xc79f4c,6); } m.Rod(P(.6f,.6f,-.5f),P(1.15f,1.7f,-.8f),.022f,.022f,Raw,6); break;
                case Prop.Laundry:
                    foreach(int s in new[]{-1,1}) { m.Post(s*2.4f,0,0,1.9f,.06f,Raw,8); m.Box(s*2.4f,1.85f,0,.07f,.07f,.7f,Raw); } foreach(int s in new[]{-1,1}) m.Rod(P(-2.4f,1.85f,s*.28f),P(2.4f,1.85f,s*.28f),.012f,.012f,0xd9ccb0,4);
                    for(int i=0;i<7;i++) { float u=-1.9f+i*.63f,h=i%3==0?1.05f:.65f; int c=new[]{0xe9e2d0,0x7f8fa0,0xb8654c,0xe9e2d0,0xc9a86a,0x8b9a78,0xe9e2d0}[i]; m.Quad(P(u-.24f,1.84f,-.28f),P(u+.24f,1.84f,-.28f),P(u+.25f,1.84f-h,-.24f),P(u-.22f,1.84f-h,-.31f),c); } break;
                case Prop.Garden:
                    for(int r=0;r<3;r++) { m.Box(-1.1f+r*1.1f,.045f,0,.62f,.09f,2.6f,0x7a5236); for(int i=0;i<6;i++) { float z=-1.1f+i*.44f; for(int k=0;k<4;k++) m.Rock(-1.1f+r*1.1f+.1f*(float)Math.Cos(k*1.6f+i),.15f,z+.1f*(float)Math.Sin(k*1.6f+i),.11f,.13f,.10f,r==1?0x8aa050:0x5f7f3e,5); if(r==2) m.Rock(1.1f,.2f,z,.08f,.08f,.08f,0xc2482f,6); } }
                    foreach(int s in new[]{-1,1}) { for(int i=0;i<13;i++) m.Box(-1.9f+i*.32f,.32f,s*1.65f,.09f,.64f,.03f,0xd8d0bc); m.Box(0,.42f,s*1.65f,3.95f,.06f,.04f,0xd8d0bc); } for(int i=0;i<11;i++) m.Box(1.95f,.32f,-1.6f+i*.32f,.03f,.64f,.09f,0xd8d0bc); m.Box(1.95f,.42f,0,.04f,.06f,3.3f,0xd8d0bc); break;
                case Prop.Coop: m.Box(0,.62f,0,1.5f,.8f,1.1f,Mix(Raw,Ink,.25f)); Batten(m,0,-.55f,.3f,1.02f,Flat(-.75f,.75f),Raw); foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) m.Box(s*.66f,.2f,t*.45f,.09f,.4f,.09f,Raw); Shingles(m,P(-.9f,.98f,-.75f),P(.9f,.98f,-.75f),P(.9f,1.42f,.7f),P(-.9f,1.42f,.7f),Shake); m.Box(-.3f,.58f,-.585f,.36f,.42f,.03f,Ink); m.Box(-.3f,.2f,-.95f,.3f,.04f,.9f,Raw,-27); break;
                case Prop.Stocks: foreach(int s in new[]{-1,1}) { m.Post(s*.95f,0,0,1.05f,.07f,Raw,8); } foreach(float y in new[]{.55f,1.0f}) m.Rod(P(-1.05f,y,0),P(1.05f,y,0),.045f,.045f,Raw,7); break;
                case Prop.Swing: foreach(int s in new[]{-1,1}) { m.Rod(P(s*1.5f,0,-.5f),P(s*1.3f,2.5f,0),.07f,.06f,Raw,8); m.Rod(P(s*1.5f,0,.5f),P(s*1.3f,2.5f,0),.07f,.06f,Raw,8); m.Rod(P(s*.62f-.2f,.5f,0),P(s*.62f-.2f,2.48f,0),.012f,.012f,0xc9b083,4); m.Rod(P(s*.62f+.2f,.5f,0),P(s*.62f+.2f,2.48f,0),.012f,.012f,0xc9b083,4); m.Box(s*.62f,.5f,0,.52f,.05f,.24f,Pale); } m.Rod(P(-1.45f,2.48f,0),P(1.45f,2.48f,0),.065f,.065f,Raw,8); break;
                case Prop.Notice: foreach(int s in new[]{-1,1}) m.Post(s*.42f,0,foot,1.75f,.05f,Raw,8); m.Box(0,foot+1.32f,0,1.0f,.85f,.07f,Pale); m.Box(0,foot+1.79f,-.03f,1.15f,.07f,.22f,Raw); foreach(int s in new[]{-1,1}) { m.Box(s*.23f,foot+1.33f,-.045f,.36f,.56f,.02f,0xe6d9b6); m.Box(s*.23f,foot+1.38f,-.058f,.2f,.22f,.015f,0x8d7a60); m.Box(s*.23f,foot+1.56f,-.058f,.28f,.055f,.015f,Ink); m.Box(s*.23f,foot+1.15f,-.058f,.26f,.05f,.015f,0x8c3228); } break;
            }
            m.Turn(first,p.turn,p.x,p.z,stood);
        }

        // Rails on ties and stone, clear across the map, with a trestle at the creek.
        static void Track(Model m)
        {
            float south=Country.South-Country.TownZ+1,north=Country.North-Country.TownZ-1,x=Town.Rail,creek=Country.CreekLine(Country.TownX+x)-Country.TownZ;
            for(float z=south;z<north;z+=.62f)
            {
                bool over=Math.Abs(z-creek)<4.4f; int c=Worn(m,0x5d4a3d,.35f); m.Box(x+m.Rand(-.05f,.05f),over?.05f:.03f,z,2.45f,.13f,.25f,c);
            }
            foreach(int s in new[]{-1,1}) for(float z=south;z<north;z+=9) { float e=Math.Min(north,z+9); m.Box(x+s*.74f,.15f,(z+e)/2,.075f,.13f,e-z,0x6b5a52); m.Box(x+s*.74f,.215f,(z+e)/2,.1f,.035f,e-z,0xa9a6a2); }
            for(int i=0;i<1500;i++) { float z=m.Rand(south,north); if(Math.Abs(z-creek)<4) continue; m.Rock(x+m.Rand(-1.45f,1.45f),.035f,z,m.Rand(.08f,.18f),.05f,m.Rand(.08f,.16f),i%3==0?0x8b8178:i%3==1?0xa39786:0x776c66,5); }
            // The creek trestle.
            foreach(int s in new[]{-1,1}) m.Box(x+s*.74f,-.12f,creek,.24f,.26f,9.4f,0x5d4a3d); for(int i=-1;i<=1;i++) { foreach(int s in new[]{-1,1}) m.Rod(P(x+s*1.15f,-1.1f,creek+i*2.2f),P(x+s*.72f,-.05f,creek+i*2.2f),.13f,.12f,0x5d4a3d,8); m.Box(x,-.27f,creek+i*2.2f,2.2f,.16f,.2f,0x5d4a3d); }
            // Planks where the road crosses.
            for(int i=0;i<8;i++) foreach(float a in new[]{-1.55f,-1.15f,-.36f,0,.36f,1.15f,1.55f}) m.Box(x+a,.1f,-4.4f+i*1.25f,Math.Abs(a)>1.3f?.36f:.34f,.17f,1.23f,Worn(m,Old,.3f));
            foreach(float z in new[]{-6.6f,6.0f}) { float a=x+(z<0?-3.2f:3.2f); m.Post(a,z,0,2.9f,.08f,0xe4ded0,8); foreach(int s in new[]{-1,1}) m.Box(a,2.45f,z-.07f,1.9f,.24f,.05f,0xe4ded0,0,0,s*28); Lettering.Write(m,"RAILROAD",(u,y,o)=>P(a+u*.88f,y+u*.47f,z-.1f-o),0,2.45f,.15f,1.5f,Ink); m.Box(a,2.45f,z-.09f,1.86f,.22f,.03f,0xe4ded0,0,0,28); }
            Railroad.Tunnel(m,Railroad.NorthMouth,1,(a,b)=>Country.Lie(Country.TownX+a,Country.TownZ+b)); Railroad.Tunnel(m,Railroad.SouthMouth,-1,(a,b)=>Country.Lie(Country.TownX+a,Country.TownZ+b));
            // Telegraph line.
            const float wire=Town.Rail+4.4f; for(float z=Town.FirstPole;z<Town.LastPole;z+=22)
            {
                float land=Country.Lie(Country.TownX+wire,Country.TownZ+z); m.Post(wire,z,land-.05f,5.6f,.11f,0x6d5440,9,.75f); m.Box(wire,land+5.1f,z,1.5f,.12f,.1f,0x6d5440); foreach(int s in new[]{-1,1}) m.Post(wire+s*.6f,z,land+5.15f,.15f,.045f,0x7fb0a8,7);
                if(z+22>=Town.LastPole) continue; float next=Country.Lie(Country.TownX+wire,Country.TownZ+z+22);
                foreach(int s in new[]{-1,1}) for(int k=0;k<8;k++) { float A(float t) => land+(next-land)*t+5.27f-1.9f*t*(1-t); float a=k/8f,b=(k+1)/8f; m.Rod(P(wire+s*.6f,A(a),z+22*a),P(wire+s*.6f,A(b),z+22*b),.014f,.014f,Ink,4); }
            }
        }

        static void Platform(Model m)
        {
            const float h=Town.PlatformHeight; const float x0=Town.PlatformWest,x1=Town.PlatformEast-.05f,z0=Town.PlatformSouth,z1=Town.PlatformNorth; float mid=(x0+x1)/2;
            m.Box(mid,h/2-.03f,(z0+z1)/2,x1-x0-.06f,h-.06f,z1-z0-4.6f,Mix(Old,Ink,.45f));
            int n=(int)((z1-z0)/.3f); float w=(z1-z0)/n;
            for(int i=0;i<n;i++) { float z=z0+(i+.5f)*w,y=h*Math.Min(1,Math.Min(z-z0,z1-z)/2.2f),tilt=z-z0<2.2f?-10.8f:z1-z<2.2f?10.8f:0; m.Box(mid,y-.03f,z,x1-x0,.06f,w-(tilt==0?.016f:-.01f),Worn(m,Pale,.35f),tilt); }
            for(float z=z0+2.6f;z<z1-2;z+=2.3f) m.Box(x1-.05f,h/2,z,.16f,h,.16f,Raw);
            foreach(var (x,z) in Town.Lamps) if(x>Town.PlatformWest-1) Lamp(m,x,z,h);
            // Water tank for the engines.
            const float tx=Town.TankX,tz=Town.TankZ; foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) { m.Box(tx+s*1.2f,1.75f,tz+t*1.2f,.26f,3.5f,.26f,0x6d5440); m.Box(tx+s*1.2f,.06f,tz+t*1.2f,.5f,.16f,.5f,0x9a8c7c); }
            foreach(int s in new[]{-1,1}) { Beam(m,P(tx-1.2f,.4f,tz+s*1.2f),P(tx+1.2f,3.2f,tz+s*1.2f),.12f,.12f,0x6d5440); Beam(m,P(tx+1.2f,.4f,tz+s*1.2f),P(tx-1.2f,3.2f,tz+s*1.2f),.12f,.12f,0x6d5440); Beam(m,P(tx+s*1.2f,.4f,tz-1.2f),P(tx+s*1.2f,3.2f,tz+1.2f),.12f,.12f,0x6d5440); m.Box(tx+s*1.2f,3.5f,tz,.3f,.26f,3.6f,0x6d5440); }
            for(int i=0;i<9;i++) m.Box(tx-1.6f+i*.4f,3.68f,tz,.37f,.1f,3.7f,Raw); m.Post(tx,tz,3.7f,2.6f,1.62f,0x8a5f42,18); for(int i=0;i<24;i++) { float a=i*.2618f; m.Box(tx+1.63f*(float)Math.Cos(a),5.0f,tz+1.63f*(float)Math.Sin(a),.05f,2.56f,.06f,0x5f4030,0,-a*57.3f); } for(int i=0;i<5;i++) m.Post(tx,tz,3.9f+i*.53f,.07f,1.67f,Iron,20);
            for(int i=0;i<16;i++) { float a=i*.3927f,b=a+.3927f; V low=P(tx+1.95f*(float)Math.Cos(a),6.22f,tz+1.95f*(float)Math.Sin(a)),lob=P(tx+1.95f*(float)Math.Cos(b),6.22f,tz+1.95f*(float)Math.Sin(b)),top=P(tx,7.45f,tz); m.Plank(low,lob,V.Lerp(lob,top,.98f),V.Lerp(low,top,.98f),Worn(m,Shake,.4f),V.UnitY+(low+lob)*.5f-P(tx,6,tz)); m.Plank(low,lob,P(tx,6.25f,tz),low,Ink,-V.UnitY); } m.Post(tx,tz,7.3f,.4f,.07f,Iron,8,.2f);
            // The spout swings down over the tender.
            m.Rod(P(tx-1.5f,4.0f,tz),P(tx-2.0f,4.0f,tz),.16f,.16f,Iron,10); m.Rod(P(tx-1.95f,4.0f,tz),P(tx-2.5f,5.6f,tz),.14f,.18f,Iron,10); m.Rod(P(tx-2.4f,5.3f,tz),P(tx-1.5f,5.9f,tz),.015f,.015f,Iron,4);
        }
    }
}
