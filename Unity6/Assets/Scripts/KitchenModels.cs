using System;
using static DryCreek.Model;

namespace DryCreek
{
    public static class KitchenModels
    {
        const int Ivory=0xffedc4, Enamel=0x28736e, Iron=0x383039, Brass=0xe4a348, Loaf=0xba5927;

        public static void Hearth(Model m)
        {
            // Swinging crane, bail and cast iron pot above the glowing logs.
            const float x=2.96f,z=2.49f;
            m.Post(2.17f,z,.21f,1.46f,.047f,Iron);
            m.Rod(P(2.17f,1.5f,z),P(3.2f,1.5f,z),.044f,.044f,Iron);
            m.Rod(P(2.17f,1.22f,z),P(2.49f,1.5f,z),.029f,.029f,Iron);
            m.Post(x,z,1.32f,.19f,.025f,Brass);
            for(int s=-1;s<=1;s+=2)
            {
                m.Rod(P(x,1.34f,z),P(x+s*.41f,.99f,z),.022f,.022f,Iron);
                m.Post(x+s*.39f,z,.91f,.09f,.064f,Brass);
            }
            m.Post(x,z,.62f,.17f,.25f,Iron,16,1.6f);
            m.Post(x,z,.79f,.23f,.4f,Iron,16,.87f);
            m.Post(x,z,1.02f,.048f,.38f,0x635054,16);
            m.Post(x,z,1.068f,.008f,.32f,0xa64525,16);
            m.Rod(P(3.1f,1.07f,z),P(3.42f,1.42f,z+.09f),.027f,.039f,0xb16839);
            // Copper skillet on a brass peg.
            const float a=1.31f,b=2.09f;
            m.Rod(P(a,b,3.49f),P(a,b+.58f,3.49f),.045f,.038f,Iron);
            m.Rod(P(a,b,3.5f),P(a,b,3.34f),.18f,.235f,0xcd703e,14);
            m.Rod(P(a,b,3.34f),P(a,b,3.32f),.19f,.19f,Iron,14);
            m.Rod(P(a,b+.54f,3.7f),P(a,b+.54f,3.4f),.042f,.058f,Brass);
            // Carving board and a half-cut loaf on the supper table.
            m.Box(3.46f,1.105f,.04f,.58f,.06f,.43f,0x8a4227);
            m.Ball(3.56f,1.18f,.04f,.145f,.13f,.183f,Loaf);
            for(int i=0;i<3;i++)
                m.Box(3.35f-i*.067f,1.168f,.04f,.058f,.085f,.269f,0xffc36c,0,0,16);
            m.Box(2.49f,1.1f,.12f,.47f,.054f,.32f,0x8a3222,0,-12);
            m.Box(2.49f,1.133f,.12f,.435f,.028f,.31f,Ivory,0,-12);
            m.Box(2.49f,1.16f,.12f,.46f,.028f,.32f,0x34645b,0,-12);
            m.Box(2.49f,1.18f,.12f,.132f,.016f,.132f,Brass,0,33);
        }

        public static Model Plate(Tool dish)
        {
            var m=new Model {round=true};
            bool bowl=dish==Tool.CampBeans || dish==Tool.Chowder || dish==Tool.Chili;
            int rim=dish==Tool.Chili || dish==Tool.RoastCorn || dish==Tool.Hotcakes?0xad412d:Enamel;
            m.Post(0,0,-.11f,.045f,.195f,rim,20);
            m.Post(0,0,-.065f,bowl?.19f:.065f,.217f,Ivory,20,1.55f);
            float top=bowl?.125f:0;
            m.Post(0,0,top,.027f,.346f,rim,20);
            m.Post(0,0,top+.027f,.006f,.312f,Ivory,20);
            if(bowl)
            {
                bool soup=dish==Tool.Chowder;
                m.Post(0,0,.16f,.006f,.286f,soup?0xffd57a:dish==Tool.Chili?0x9e2d18:0x894126,20);
                for(int i=0;i<21;i++)
                {
                    float a=i*2.4f,r=.054f*(float)Math.Sqrt(i);
                    int color=i%6==2?0x6b9535:soup?0xffb120:dish==Tool.Chili?0xe15c29:0xc97647;
                    m.Ball((float)Math.Sin(a)*r,.172f,(float)Math.Cos(a)*r,.043f,.032f,.033f,color);
                }
                m.Rod(P(.14f,.17f,.14f),P(.34f,.34f,.21f),.021f,.036f,Brass);
            }
            else if(dish==Tool.RoastCorn)
            {
                for(int j=-1;j<=1;j+=2)
                for(int i=0;i<9;i++)
                for(int k=-1;k<=1;k++)
                    m.Ball(-.202f+i*.05f,.098f+(k==0?.028f:0),j*.1f+k*.05f,.033f,.049f,.042f,
                        (i*7+k+j)%8==0?Loaf:i%2==0?0xf9aa1c:0xffda45);
            }
            else if(dish==Tool.FriedEgg)
            {
                for(int i=0;i<7;i++) m.Ball(.097f*(float)Math.Cos(i),.058f,.086f*(float)Math.Sin(i),.16f,.032f,.143f,0xfffbed);
                m.Ball(.019f,.091f,-.02f,.119f,.079f,.111f,0xffac15);
            }
            else if(dish==Tool.FriedTrout)
            {
                if(Kits.Real) m.Put(Kit.Trout,P(0,.035f,.02f),1.35f,new(2f,.95f,1.25f),0x9a6a38); else m.Ball(0,.07f,0,.27f,.05f,.10f,0xa5713a);
                for(int i=0;i<3;i++) m.Ball(-.13f+i*.11f,.045f,-.19f+i%2*.02f,.05f,.018f,.05f,0xf0d04e);
                for(int i=0;i<7;i++) m.Ball(-.17f+i*.058f,.05f,.17f+i%2*.035f,.032f,.022f,.030f,i%3==0?0x86a84e:0x5f8a3c);
            }
            else if(dish==Tool.Cornbread)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    m.Box(.115f*i,.114f,0,.21f,.16f,.31f,0xffbc47,0,i*7);
                    m.Box(.115f*i,.198f,0,.213f,.038f,.314f,Loaf,0,i*7);
                    m.Box(.115f*i,.23f,0,.106f,.028f,.123f,0xffe583,0,21);
                }
            }
            else if(dish==Tool.Hotcakes)
            {
                for(int i=0;i<3;i++)
                {
                    m.Post(0,0,.033f+i*.065f,.05f,.235f,0xf8b64e,16);
                    m.Post(0,0,.083f+i*.065f,.016f,.218f,Loaf,16);
                }
                m.Box(.03f,.254f,0,.13f,.051f,.121f,0xffe373,0,24);
            }
            else
            {
                m.Ball(0,.093f,0,.281f,.084f,.178f,0xf2a225);
                m.Ball(0,.131f,.04f,.262f,.087f,.146f,0xffce48);
                for(int i=0;i<6;i++) m.Box(-.15f+i*.06f,.219f-i%2*.017f,.03f,.033f,.018f,.062f,0x5c8c32,0,i*28);
            }
            return m;
        }
    }
}
