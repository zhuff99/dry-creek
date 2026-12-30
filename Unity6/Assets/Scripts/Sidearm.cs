using static DryCreek.Model;

namespace DryCreek
{
    // A single-action revolver of the 1870s. The grip sits in the hand and the barrel points along -Z.
    // The cylinder and the hammer are separate so they can turn and cock.
    public static class Sidearm
    {
        const int Steel=0x5d6672, Blued=0x3c4450, Bright=0x8b95a1, Walnut=0xa8602f, WalnutDark=0x6b371e, Brass=0xe0a040;
        public const float Bore=.13f, DrumZ=-.135f, Muzzle=-.70f;
        public static readonly System.Numerics.Vector3 HammerPin=P(0,.115f,.035f);

        public static Model Frame()
        {
            var m=new Model();
            // Barrel, muzzle, front sight and the ejector rod slung underneath.
            m.Rod(P(0,Bore,-.22f),P(0,Bore,Muzzle),.041f,.036f,Steel,14);
            m.Rod(P(0,Bore,Muzzle),P(0,Bore,Muzzle-.006f),.022f,.022f,0x14161a,10);
            m.Box(0,Bore+.052f,Muzzle+.035f,.014f,.042f,.062f,Brass);
            m.Rod(P(.022f,Bore-.052f,-.235f),P(.022f,Bore-.052f,-.55f),.019f,.017f,Blued,9);
            // Frame around the cylinder window.
            m.Box(0,Bore+.083f,-.12f,.05f,.026f,.24f,Steel);
            m.Box(0,Bore-.085f,-.12f,.062f,.034f,.25f,Steel);
            m.Box(0,Bore-.005f,-.232f,.07f,.166f,.034f,Steel);
            m.Box(0,Bore-.012f,-.012f,.088f,.17f,.07f,Steel);
            m.Rod(P(-.035f,Bore,-.045f),P(.035f,Bore,-.045f),.066f,.066f,Blued,12);
            // Trigger guard and trigger.
            var guard=new[]{P(0,.03f,-.17f),P(0,-.022f,-.165f),P(0,-.046f,-.125f),P(0,-.046f,-.08f),P(0,-.02f,-.045f),P(0,.03f,-.035f)};
            for(int i=0;i<guard.Length-1;i++) m.Rod(guard[i],guard[i+1],.0125f,.0125f,Brass,7);
            m.Rod(P(0,.035f,-.105f),P(0,-.018f,-.118f),.011f,.008f,Bright,6);
            // The plow-handle grip: brass strap, walnut sides, a flared butt that shows below the fist.
            m.round=true;
            m.Loft(0,new[]{(.115f,.0f,.036f,.05f),(.05f,.045f,.040f,.052f),(-.03f,.085f,.043f,.052f),(-.12f,.122f,.050f,.060f),(-.21f,.172f,.060f,.076f),(-.275f,.215f,.066f,.086f),(-.30f,.232f,.055f,.074f)},Walnut,14);
            m.Loft(0,new[]{(.10f,.048f,.013f,.014f),(.055f,.096f,.013f,.012f),(-.03f,.138f,.013f,.012f),(-.12f,.184f,.013f,.012f),(-.21f,.248f,.013f,.012f),(-.27f,.297f,.013f,.012f)},Brass,8);
            m.round=false;
            for(int s=-1;s<=1;s+=2) m.Ball(s*.046f,-.05f,.093f,.008f,.014f,.014f,Brass);
            m.Rod(P(0,-.297f,.23f),P(0,-.312f,.238f),.055f,.049f,WalnutDark,12);
            return m;
        }

        // Around its own axis, so it can turn in place.
        public static Model Drum()
        {
            var m=new Model();
            m.Rod(P(0,0,.078f),P(0,0,-.08f),.069f,.069f,Bright,18);
            for(int i=0;i<6;i++)
            {
                double a=i*System.Math.PI/3+.5236;
                float x=(float)System.Math.Cos(a),y=(float)System.Math.Sin(a);
                m.Rod(P(x*.066f,y*.066f,.02f),P(x*.066f,y*.066f,-.082f),.013f,.016f,Blued,8);
                a+=.5236; x=(float)System.Math.Cos(a); y=(float)System.Math.Sin(a);
                m.Rod(P(x*.042f,y*.042f,.078f),P(x*.042f,y*.042f,.084f),.017f,.017f,Brass,8);
            }
            return m;
        }

        public static Model Hammer()
        {
            var m=new Model();
            m.Box(0,.045f,.005f,.026f,.1f,.034f,Steel,10);
            m.Box(0,.098f,.030f,.034f,.022f,.062f,Bright,-24);
            return m;
        }

        public static Model Flash()
        {
            var m=new Model();
            m.Rod(P(0,0,0),P(0,0,-.34f),.07f,.004f,0xfff3c0,7);
            for(int i=0;i<6;i++)
            {
                double a=i*System.Math.PI/3; float x=(float)System.Math.Cos(a),y=(float)System.Math.Sin(a),r=i%2==0?.22f:.14f;
                m.Tri(P(-y*.04f,x*.04f,0),P(x*r,y*r,-.12f),P(y*.04f,-x*.04f,0),0xffb648);
            }
            return m;
        }
    }
}
