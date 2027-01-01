using System;
using static DryCreek.Model;

namespace DryCreek
{
    // Everything you can carry. Tools are also what the rancher holds: the grip runs along Z, the blade hangs below.
    public static class ItemModels
    {
        const int Ash=0xb2713f, Grip=0x7d4427, Steel=0xc3ced0, Iron=0x59656f, Tin=0x93a9ae, Dark=0x3f4a54,
            Brass=0xe9b04c, Sack=0xe9d3a4, Twine=0x9a6a3c, Gold=0xffc24a, Red=0xc23f2e, Green=0x6f9440, Cream=0xfff0cd;

        // Worn tools are dull and rusty, iron ones clean, and steel ones bright with a brass collar.
        public static Model Edge(Model m,Tool tool,int level)
        {
            if(tool!=DryCreek.Tool.Axe && tool!=DryCreek.Tool.Pick && tool!=DryCreek.Tool.Scythe) return m;
            if(m.stands!=null) { for(int i=0;i<m.stands.Count;i++) { var s=m.stands[i]; m.stands[i]=new(s.kit,s.at,s.turn,s.size,Kits.Wear(level),0); } return m; }
            for(int i=0;i<m.colors.Count;i++)
            {
                if(m.colors[i]==Steel) m.colors[i]=level==1?0x9c8a7c:level==2?0xb9c6ca:0xeaf6fb;
                else if(m.colors[i]==Iron) m.colors[i]=level==1?0x7a5a49:level==2?0x59656f:0x34506b;
                else if(m.colors[i]==Ash && level==1) m.colors[i]=0x96694a;
            }
            if(level==3) { m.Rod(P(0,0,-.50f),P(0,0,-.55f),.046f,.046f,Brass,10); m.Rod(P(0,0,-.44f),P(0,0,-.46f),.042f,.042f,Brass,10); }
            return m;
        }

        public static Model Tool(Tool tool)
        {
            var m=new Model();
            if(Kits.Real && Kits.Find(tool,out var kit)) { m.Put(kit,default,0,System.Numerics.Vector3.One); return m; }
            void Handle(float back,float front,float r=.031f)
            {
                m.Rod(P(0,0,back),P(0,0,front),r*1.12f,r,Ash,9);
                m.Rod(P(0,0,back),P(0,0,back-.07f),r*1.35f,r*1.25f,Grip,9);
            }
            switch(tool)
            {
                case DryCreek.Tool.Hoe:
                    Handle(.2f,-.72f);
                    m.Rod(P(0,0,-.66f),P(0,0,-.76f),.043f,.043f,Iron,9);
                    m.Rod(P(0,-.01f,-.73f),P(0,-.13f,-.78f),.024f,.024f,Iron,7);
                    m.Box(0,-.215f,-.745f,.33f,.20f,.036f,Steel,-18);
                    break;
                case DryCreek.Tool.Axe:
                    Handle(.2f,-.74f,.034f);
                    m.Box(0,-.005f,-.64f,.085f,.15f,.15f,Iron);
                    m.Box(0,-.13f,-.64f,.066f,.14f,.19f,Iron);
                    m.Box(0,-.225f,-.64f,.040f,.09f,.27f,Steel);
                    break;
                case DryCreek.Tool.Pick:
                    Handle(.2f,-.72f,.034f);
                    m.Box(0,0,-.65f,.095f,.14f,.12f,Iron);
                    m.Rod(P(0,.05f,-.655f),P(0,.25f,-.625f),.048f,.038f,Iron,7); m.Rod(P(0,.25f,-.625f),P(0,.40f,-.55f),.038f,.006f,Steel,7);
                    m.Rod(P(0,-.05f,-.655f),P(0,-.25f,-.625f),.048f,.038f,Iron,7); m.Rod(P(0,-.25f,-.625f),P(0,-.40f,-.55f),.038f,.006f,Steel,7);
                    break;
                case DryCreek.Tool.Scythe:
                    Handle(.22f,-.68f);
                    m.Rod(P(0,0,-.60f),P(0,0,-.70f),.044f,.044f,Iron,9);
                    var last=P(0,-.01f,-.69f);
                    for(int i=1;i<=7;i++)
                    {
                        float a=i*.30f;
                        var next=P(0,-.30f*(float)Math.Sin(a),-.69f-.13f*(float)Math.Sin(a*1.35f)+.30f*(1-(float)Math.Cos(a)));
                        m.Rod(last,next,.052f-.006f*i,.047f-.006f*i,i<3?Iron:Steel,6);
                        last=next;
                    }
                    break;
                case DryCreek.Tool.Hammer:
                    Handle(.14f,-.40f,.034f);
                    m.Box(0,.02f,-.34f,.12f,.15f,.12f,Iron);
                    m.Rod(P(0,-.05f,-.34f),P(0,-.17f,-.34f),.064f,.072f,Steel,10);
                    m.Box(0,.15f,-.335f,.095f,.14f,.045f,Steel,-14);
                    break;
                case DryCreek.Tool.Saw:
                    m.Box(0,.07f,-.02f,.062f,.066f,.23f,Ash); m.Box(0,-.10f,-.02f,.062f,.066f,.23f,Ash);
                    m.Box(0,-.015f,.075f,.062f,.18f,.06f,Ash); m.Box(0,-.015f,-.12f,.062f,.21f,.066f,Ash);
                    m.Quad(P(0,.075f,-.12f),P(0,.02f,-.76f),P(0,-.07f,-.76f),P(0,-.12f,-.12f),Steel);
                    for(int i=0;i<13;i++) { float t=i/13f,z=-.13f-.63f*t,y=-.12f+.05f*t; m.Tri(P(0,y,z),P(0,y-.034f,z-.024f),P(0,y+.004f,z-.048f),Tin); }
                    break;
                case DryCreek.Tool.Water:
                    m.Post(0,0,-.27f,.29f,.18f,Tin,14,.88f);
                    foreach(float y in new[]{-.27f,-.02f}) m.Post(0,0,y,.034f,.188f,Dark,14);
                    m.Rod(P(0,-.20f,-.13f),P(0,.05f,-.45f),.052f,.030f,Tin,10);
                    m.Rod(P(0,.035f,-.43f),P(0,.085f,-.50f),.040f,.088f,Brass,12);
                    m.Rod(P(0,.01f,-.13f),P(0,.16f,-.05f),.017f,.017f,Dark,7); m.Rod(P(0,.16f,-.05f),P(0,.13f,.13f),.017f,.017f,Dark,7);
                    m.Rod(P(0,.13f,.13f),P(0,-.18f,.18f),.017f,.017f,Dark,7);
                    break;
                case DryCreek.Tool.Rod:
                    if(Kits.Real) { m.Put(Kit.Rod,P(.012f,-.40f,-.74f),(float)(Math.PI/2),System.Numerics.Vector3.One); break; }
                    Handle(.3f,-.2f,.018f); m.Rod(P(0,0,-.2f),P(0,0,-1.75f),.012f,.004f,Ash,8); break;
                case DryCreek.Tool.Corn: Bag(m,Gold); break;
                case DryCreek.Tool.Beans: Bag(m,Red); break;
                case DryCreek.Tool.HaySeed: Bag(m,Green); break;
            }
            return m;
        }

        static void Bag(Model m,int badge)
        {
            m.round=true;
            m.Loft(0,new[]{(-.17f,-.06f,.11f,.09f),(-.13f,-.06f,.145f,.12f),(.0f,-.06f,.14f,.115f),(.09f,-.06f,.07f,.06f),(.16f,-.06f,.115f,.085f)},Sack,14);
            m.Post(0,-.06f,.075f,.034f,.077f,Twine,12);
            m.Ball(0,-.03f,-.165f,.077f,.086f,.028f,badge);
            m.round=false;
        }

        static void Jar(Model m,int fill,int cloth)
        {
            m.Post(0,0,-.22f,.36f,.17f,fill,16);
            m.Post(0,0,-.235f,.03f,.178f,0xd9efe9,16); m.Post(0,0,.12f,.045f,.178f,0xd9efe9,16);
            m.Post(0,0,.165f,.05f,.15f,Brass,16);
            m.round=true;
            m.Ball(0,.225f,0,.165f,.05f,.165f,cloth);
            for(int i=0;i<12;i++) { double a=i*.5236; m.Ball(.175f*(float)Math.Cos(a),.175f,.175f*(float)Math.Sin(a),.045f,.05f,.045f,i%2==0?cloth:Cream); }
            m.round=false;
            m.Box(0,-.05f,-.172f,.2f,.15f,.02f,Cream);
        }

        static void Wheel(Model m,int rind,int cut)
        {
            // A cheese with a wedge taken out of the front.
            const float r=.30f,low=-.13f,top=.11f;
            for(int i=0;i<20;i++)
            {
                float a=(-50+i*14.0f+.0f)*.0174533f,b=(-50+(i+1)*14.0f)*.0174533f;
                var p=P(r*(float)Math.Cos(a),0,r*(float)Math.Sin(a)); var q=P(r*(float)Math.Cos(b),0,r*(float)Math.Sin(b));
                var up=P(0,top,0); var down=P(0,low,0);
                m.Tri(up,p+up,q+up,rind); m.Tri(down,q+down,p+down,rind); m.Quad(p+down,p+up,q+up,q+down,rind);
                if(i==0) m.Quad(down,up,p+up,p+down,cut);
                if(i==19) m.Quad(down,q+down,q+up,up,cut);
            }
        }

        public static Model Icon(Tool item)
        {
            if(item<=DryCreek.Tool.Saw || item is DryCreek.Tool.HaySeed or DryCreek.Tool.Rod) return Tool(item);
            if(item==DryCreek.Tool.Bench) return FarmModels.Tile(new Plot{piece=Piece.Bench});
            if(item==DryCreek.Tool.Arbor) return FarmModels.Tile(new Plot{piece=Piece.Arbor});
            if(Garment.Of(item)!=null) return Figures.Garment(item);
            if(KitchenRecipe.For(item)!=null) return KitchenModels.Plate(item);
            var m=new Model();
            switch(item)
            {
                case DryCreek.Tool.Ear:
                    m.round=true;
                    m.Rod(P(0,-.26f,0),P(0,.30f,0),.12f,.04f,0xe59a2b,12);
                    for(int j=0;j<13;j++) for(int i=0;i<12;i++)
                    {
                        float t=j/12f,r=.128f-.085f*t*t; double a=(i+j%2*.5f)*.5236;
                        m.Ball(r*(float)Math.Cos(a),-.22f+.53f*t,r*(float)Math.Sin(a),.036f,.028f,.036f,(i+j)%4==0?0xffd76c:Gold);
                    }
                    for(int i=0;i<4;i++)
                    {
                        double a=i*1.57+.5; float c=(float)Math.Cos(a),s=(float)Math.Sin(a);
                        m.Rod(P(c*.08f,-.32f,s*.08f),P(c*.19f,-.08f,s*.19f),.075f,.06f,Green,8); m.Rod(P(c*.19f,-.08f,s*.19f),P(c*.27f,.12f,s*.27f),.06f,.004f,0x8bac4d,8);
                    }
                    break;
                case DryCreek.Tool.Pintos:
                    m.round=true;
                    foreach(var b in new[]{(-.16f,-.1f,0f),(.15f,-.12f,-.02f),(0f,-.03f,-.16f),(-.02f,.10f,.06f),(.19f,.07f,.1f),(-.2f,.08f,.12f)})
                    {
                        m.Ball(b.Item1,b.Item2,b.Item3,.135f,.082f,.09f,0xc98a63);
                        for(int i=0;i<5;i++) m.Ball(b.Item1+m.Rand(-.08f,.08f),b.Item2+.045f,b.Item3-.055f+m.Rand(-.02f,.03f),.02f,.016f,.016f,0x7e3f2c);
                    }
                    break;
                case DryCreek.Tool.Wood:
                    foreach(var l in new[]{(-.13f,-.12f),(.13f,-.12f),(0f,.09f)})
                    {
                        m.Rod(P(l.Item1,l.Item2,-.36f),P(l.Item1,l.Item2,.36f),.125f,.12f,0x7c4a2f,12);
                        m.Rod(P(l.Item1,l.Item2,-.37f),P(l.Item1,l.Item2,-.355f),.105f,.105f,0xe3ae72,12); m.Rod(P(l.Item1,l.Item2,-.378f),P(l.Item1,l.Item2,-.365f),.055f,.055f,0xc58850,10);
                    }
                    break;
                case DryCreek.Tool.Stone:
                    m.Rock(-.09f,-.02f,.03f,.24f,.21f,.2f,0xa3a0a8,7); m.Rock(.19f,-.11f,-.06f,.15f,.12f,.14f,0x858591,6); m.Rock(-.02f,-.16f,-.2f,.1f,.075f,.09f,0xb8b2ae,6);
                    break;
                case DryCreek.Tool.Fiber:
                    for(int i=0;i<34;i++)
                    {
                        float x=m.Rand(-.075f,.075f),z=m.Rand(-.075f,.075f);
                        m.Rod(P(x*2.1f,-.32f,z*2),P(x,-.03f,z),.02f,.022f,Mix(Green,0xc9b155,m.Rand(0,.8f)),5); m.Rod(P(x,-.03f,z),P(x*4.0f,m.Rand(.24f,.38f),z*3.4f),.022f,.003f,Mix(Green,0xd9c468,m.Rand(0,.8f)),5);
                    }
                    m.Post(0,0,-.08f,.08f,.108f,Twine,12);
                    break;
                case DryCreek.Tool.Pelt:
                    m.round=true;
                    m.Loft(0,new[]{(-.30f,.02f,.10f,.03f),(-.22f,.02f,.25f,.04f),(-.10f,.01f,.17f,.05f),(.06f,0f,.18f,.05f),(.17f,.01f,.27f,.04f),(.25f,.02f,.11f,.035f),(.34f,.02f,.08f,.03f)},0xb07c4c,16);
                    m.Loft(0,new[]{(-.24f,-.02f,.05f,.03f),(-.05f,-.035f,.07f,.04f),(.18f,-.03f,.06f,.03f)},0x7a5033,12);
                    m.Loft(0,new[]{(-.29f,.02f,.05f,.04f),(-.40f,.03f,.075f,.06f),(-.50f,.02f,.02f,.02f)},0x8a5c3a,10);
                    break;
                case DryCreek.Tool.Meat:
                    m.round=true;
                    m.Loft(0,new[]{(.0f,-.10f,.24f,.17f),(.0f,-.05f,.30f,.21f),(.0f,.05f,.30f,.21f),(.0f,.10f,.24f,.17f)},0xe9a08a,20);
                    m.Loft(0,new[]{(.0f,-.115f,.205f,.135f),(.0f,-.09f,.24f,.16f)},0xc9503f,20);
                    m.Ball(.02f,.0f,-.115f,.062f,.055f,.03f,Cream);
                    break;
                case DryCreek.Tool.Rounds:
                    for(int i=-1;i<=1;i++)
                    {
                        float z=i==0?-.08f:.05f;
                        m.Post(i*.17f,z,-.27f,.03f,.082f,Brass,12); m.Post(i*.17f,z,-.24f,.32f,.07f,Brass,12);
                        m.round=true; m.Loft(i*.17f,new[]{(.08f,z,.062f,.062f),(.17f,z,.058f,.058f),(.24f,z,.036f,.036f),(.275f,z,.006f,.006f)},0x9aa0a8,12); m.round=false;
                    }
                    break;
                case DryCreek.Tool.Trout: case DryCreek.Tool.Rainbow:
                    bool big=item==DryCreek.Tool.Rainbow; float s1=big?1.3f:1;
                    if(Kits.Real) { m.Put(Kit.Trout,P(0,-.064f*s1,0),0,new(s1,s1,s1),big?0x8f8690:0x8a8464); break; }
                    m=Critters.Trout(); break;
                case DryCreek.Tool.Jerky:
                    for(int i=0;i<4;i++) { float x=-.21f+i*.14f; m.Box(x,m.Rand(-.03f,.03f),i%2*.04f,.10f,.52f,.03f,i%2==0?0x6a2f22:0x7d3a28,0,m.Rand(-8,8),m.Rand(-7,7)); }
                    m.Box(0,-.02f,-.01f,.56f,.05f,.10f,Twine);
                    break;
                case DryCreek.Tool.Whiskey:
                    m.round=true; m.Loft(0,new[]{(-.34f,0f,.125f,.125f),(-.32f,0f,.14f,.14f),(.06f,0f,.14f,.14f),(.15f,0f,.06f,.06f),(.31f,0f,.05f,.05f)},0x9a5520,18); m.round=false;
                    m.Post(0,0,.29f,.07f,.058f,0x5a3a22,12); m.Post(0,0,.34f,.06f,.04f,Twine,10);
                    m.Post(0,0,-.22f,.19f,.144f,Cream,18); m.Post(0,0,-.14f,.03f,.146f,Red,18);
                    break;
                case DryCreek.Tool.Bandage:
                    m.Rod(P(-.17f,0,0),P(.17f,0,0),.17f,.17f,0xf1e8d6,20); foreach(int s in new[]{-1,1}) for(int i=0;i<3;i++) m.Rod(P(s*(.172f+i*.002f),0,0),P(s*(.176f+i*.002f),0,0),.13f-i*.045f,.13f-i*.045f,i%2==0?0xcfc3aa:0xf1e8d6,18);
                    m.Box(0,-.155f,-.17f,.33f,.02f,.24f,0xe7dcc6,8); m.Box(0,.03f,-.172f,.10f,.03f,.012f,Red); m.Box(0,.03f,-.173f,.03f,.10f,.012f,Red);
                    break;
                case DryCreek.Tool.Silver:
                    m.Rock(-.08f,-.02f,.03f,.25f,.21f,.2f,0x8c8a94,7); m.Rock(.19f,-.11f,-.06f,.15f,.12f,.14f,0xd7dde4,6); m.Rock(-.04f,-.15f,-.2f,.11f,.08f,.09f,0xc9d1da,6); m.Rock(-.06f,.11f,-.08f,.11f,.07f,.08f,0xe6ecf2,6);
                    break;
                case DryCreek.Tool.Locket:
                    m.round=true; m.Ball(0,-.13f,0,.15f,.18f,.05f,Gold); m.Ball(0,-.13f,-.042f,.07f,.09f,.02f,0xb33a3a); m.round=false;
                    for(int i=0;i<26;i++) { double a=i*.2417; m.Ball(.21f*(float)Math.Sin(a),.20f-.155f*(float)Math.Cos(a),0,.022f,.022f,.022f,Brass); }
                    break;
                case DryCreek.Tool.Map:
                    m.Box(0,0,0,.62f,.46f,.015f,0xdcc491); foreach(int s in new[]{-1,1}) m.Rod(P(s*.32f,-.24f,-.01f),P(s*.32f,.24f,-.01f),.035f,.035f,0xc9ad76,12);
                    for(int i=0;i<7;i++) m.Box(-.20f+i*.055f,-.12f+.05f*(i%3)+i*.018f,-.012f,.034f,.014f,.008f,0x5a3a26,0,0,i*17-40);
                    foreach(int s in new[]{-1,1}) m.Box(.20f,.08f,-.013f,.13f,.026f,.01f,Red,0,0,s*45);
                    m.Tri(P(-.16f,.06f,-.012f),P(-.10f,.16f,-.012f),P(-.04f,.06f,-.012f),0x7a5a3a); m.Tri(P(-.08f,.06f,-.013f),P(-.03f,.13f,-.013f),P(.02f,.06f,-.013f),0x8a6a46);
                    break;
                case DryCreek.Tool.Cash:
                    for(int i=0;i<3;i++) m.Box(-.03f*i,-.10f+i*.05f,.05f*i,.62f,.045f,.29f,i%2==0?0x9aa878:0x87986a,0,i*9-8);
                    m.Box(-.03f,-.05f,.03f,.10f,.17f,.31f,Cream,0,1); for(int i=0;i<4;i++) m.Post(.20f-.01f*i,-.16f,-.13f+.035f*i,.03f,.085f,i%2==0?Gold:0xd7dde4,16);
                    break;
                case DryCreek.Tool.Lunch:
                    m.Box(0,0,0,.55f,.31f,.36f,Sack);
                    m.Box(0,.08f,0,.565f,.04f,.37f,0xcba26f);
                    m.Box(0,0,0,.025f,.325f,.38f,Red); m.Box(0,0,0,.57f,.325f,.025f,Red);
                    for(int s=-1;s<=1;s+=2) m.Box(s*.06f,.198f,0,.13f,.034f,.048f,Red,0,0,s*24);
                    m.Box(.145f,.025f,-.186f,.146f,.13f,.012f,Cream);
                    m.Box(.145f,.025f,-.195f,.063f,.063f,.01f,Green,0,0,45);
                    break;
                case DryCreek.Tool.Lemonade:
                    m.round=true;
                    m.Post(0,0,-.32f,.38f,.132f,Gold,16); m.Post(0,0,.06f,.1f,.132f,Gold,16,.45f);
                    m.Post(0,0,.16f,.13f,.06f,0xffe492,16); m.Post(0,0,.29f,.05f,.068f,Twine,16);
                    m.Post(0,0,-.33f,.025f,.136f,0xe79b25,16); m.Post(0,0,-.22f,.2f,.137f,Cream,16);
                    m.Ball(0,-.126f,-.136f,.077f,.055f,.014f,Gold);
                    m.Box(.046f,-.064f,-.134f,.07f,.032f,.018f,Green,0,0,24);
                    break;
                case DryCreek.Tool.Milk:
                    m.Post(0,0,-.28f,.34f,.18f,Tin,16); m.Post(0,0,.06f,.11f,.18f,Tin,16,.58f); m.Post(0,0,.17f,.08f,.108f,Tin,16);
                    m.Post(0,0,.245f,.03f,.135f,Steel,16); m.Post(0,0,.245f,.036f,.105f,0xfffaf0,16);
                    m.Post(0,0,-.29f,.035f,.188f,Dark,16); m.Post(0,0,.03f,.03f,.187f,Dark,16);
                    for(int s=-1;s<=1;s+=2) { m.Rod(P(s*.17f,.0f,0),P(s*.24f,.08f,0),.016f,.016f,Dark,7); m.Rod(P(s*.24f,.08f,0),P(s*.13f,.19f,0),.016f,.016f,Dark,7); }
                    break;
                case DryCreek.Tool.Egg:
                    m.round=true;
                    m.Loft(0,new[]{(-.22f,.06f,.01f,.01f),(-.19f,.06f,.10f,.10f),(-.07f,.06f,.165f,.165f),(.06f,.06f,.135f,.135f),(.15f,.06f,.07f,.07f),(.19f,.06f,.005f,.005f)},0xfff3dc,18);
                    m.Loft(.2f,new[]{(-.22f,-.12f,.01f,.01f),(-.20f,-.12f,.08f,.08f),(-.10f,-.12f,.13f,.13f),(.01f,-.12f,.105f,.105f),(.08f,-.12f,.055f,.055f),(.115f,-.12f,.005f,.005f)},0xd9a072,18);
                    break;
                case DryCreek.Tool.Cheese:
                    m.Tri(P(-.3f,.15f,.2f),P(.3f,.15f,.2f),P(0,.15f,-.32f),0xffd766); m.Tri(P(-.3f,-.15f,.2f),P(0,-.15f,-.32f),P(.3f,-.15f,.2f),0xe9a83a);
                    m.Quad(P(-.3f,-.15f,.2f),P(-.3f,.15f,.2f),P(0,.15f,-.32f),P(0,-.15f,-.32f),0xffc94f); m.Quad(P(.3f,-.15f,.2f),P(0,-.15f,-.32f),P(0,.15f,-.32f),P(.3f,.15f,.2f),0xffc94f);
                    m.Quad(P(-.3f,-.15f,.2f),P(.3f,-.15f,.2f),P(.3f,.15f,.2f),P(-.3f,.15f,.2f),0xe08c2e);
                    m.round=true;
                    foreach(var h in new[]{(-.19f,.04f,.018f,.055f),(-.09f,-.06f,-.155f,.045f),(-.05f,.07f,-.225f,.03f),(.19f,-.05f,.018f,.05f),(.08f,.05f,-.17f,.04f)}) m.Ball(h.Item1,h.Item2,h.Item3,h.Item4,h.Item4,h.Item4,0xe39d33);
                    break;
                case DryCreek.Tool.Butter:
                    m.Box(0,-.13f,0,.62f,.035f,.42f,Cream,0,8); m.Box(0,.0f,0,.46f,.22f,.27f,0xffe18a); m.Box(-.27f,-.02f,-.02f,.045f,.2f,.26f,0xffeaa8,0,0,14);
                    break;
                case DryCreek.Tool.Meal:
                    m.round=true;
                    m.Loft(0,new[]{(-.29f,0f,.17f,.14f),(-.22f,0f,.23f,.18f),(.0f,0f,.225f,.175f),(.14f,0f,.12f,.10f),(.25f,0f,.19f,.13f)},Sack,16);
                    m.Post(0,0,.125f,.045f,.128f,Twine,14); m.Ball(0,-.05f,-.175f,.12f,.12f,.03f,Gold); m.Ball(0,-.05f,-.198f,.05f,.09f,.02f,0xe08c2e);
                    break;
                case DryCreek.Tool.Smoked:
                    m.round=true;
                    m.Loft(0,new[]{(-.27f,0f,.03f,.03f),(-.23f,0f,.15f,.13f),(-.08f,0f,.20f,.17f),(.08f,0f,.14f,.12f),(.17f,0f,.06f,.06f)},0x9a4a30,18);
                    m.Rod(P(0,.14f,0),P(0,.29f,0),.035f,.035f,Cream,10); m.Ball(-.03f,.30f,0,.045f,.04f,.045f,Cream); m.Ball(.03f,.30f,0,.045f,.04f,.045f,Cream);
                    for(int i=0;i<3;i++) m.Loft(0,new[]{(-.16f+.09f*i,0f,.2f-.028f*i,.17f-.02f*i),(-.145f+.09f*i,0f,.203f-.032f*i,.173f-.022f*i)},0xe0b679,18);
                    break;
                case DryCreek.Tool.Preserves: Jar(m,0x9a3627,Red); break;
                case DryCreek.Tool.Pickles:
                    Jar(m,0x93a95a,Green); m.round=true;
                    for(int i=0;i<5;i++) m.Ball((i%2==0?-1:1)*.085f,-.15f+.06f*i,-.12f,.06f,.075f,.06f,0xfff3d5);
                    break;
                case DryCreek.Tool.Nugget:
                    foreach(var (x,y,z,r) in new[]{(0f,0f,0f,.2f),(.15f,.07f,-.03f,.13f),(-.14f,-.05f,-.05f,.14f),(.05f,.15f,.02f,.1f),(-.06f,-.02f,-.15f,.1f)}) m.Rock(x,y,z,r,r*.8f,r*.9f,x>0?0xffc93f:0xe9a52a,7);
                    break;
                case DryCreek.Tool.Watch:
                    m.round=true;
                    m.Rod(P(0,-.04f,.04f),P(0,-.04f,-.04f),.25f,.25f,Steel,24); m.Rod(P(0,-.04f,-.04f),P(0,-.04f,-.055f),.205f,.205f,Cream,24);
                    for(int i=0;i<12;i++) m.Box(.165f*(float)Math.Sin(i*.5236f),-.04f+.165f*(float)Math.Cos(i*.5236f),-.06f,.015f,i%3==0?.05f:.026f,.012f,Dark,0,0,-i*30);
                    m.Box(.035f,.005f,-.066f,.02f,.12f,.012f,Dark,0,0,-38); m.Box(-.03f,-.085f,-.066f,.016f,.16f,.012f,Dark,0,0,-34);
                    m.Rod(P(0,.2f,0),P(0,.28f,0),.035f,.04f,Steel,12);
                    for(int i=0;i<7;i++) m.Ball(.05f+.055f*i,.31f-.004f*i*i,0,.03f,.022f,.02f,i%2==0?Steel:Tin);
                    break;
                case DryCreek.Tool.Aged: Wheel(m,0x9b5a2c,0xffd070); break;
            }
            return m;
        }
    }
}
