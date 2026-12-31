using System;
using static DryCreek.Model;

namespace DryCreek
{
    // The Colt Single Action Army of 1873, with the five and a half inch barrel. Everything is in metres. The barrel points
    // along -Z, and the cylinder and the hammer are separate so they can turn and cock.
    public static class Sidearm
    {
        // How high the barrel is, where it ends, and the pins the cylinder and the hammer turn on.
        public const float Bore=.0387f, Muzzle=-.1455f;
        public static readonly System.Numerics.Vector3 DrumPin=P(0,.0261f,.0231f), HammerPin=P(0,.0050f,.0610f);
        // The middle of the grip, where the palm goes.
        public static readonly System.Numerics.Vector3 Hold=P(0,-.0330f,.1010f);

        public sealed class Part { public float[] points; public ushort[] corners; public int[] colors; }
        // Frame, cylinder, hammer. Each point is a place, a normal and a spot on the picture.
        public static Part[] Parts { get; private set; }

        public static void Load(byte[] file)
        {
            if(Parts!=null) return;
            var parts=new Part[BitConverter.ToInt32(file,0)]; int at=4;
            for(int i=0;i<parts.Length;i++)
            {
                int points=BitConverter.ToInt32(file,at),corners=BitConverter.ToInt32(file,at+4); at+=8;
                var p=parts[i]=new Part{points=new float[points*8],corners=new ushort[corners],colors=new int[corners/3]};
                Buffer.BlockCopy(file,at,p.points,0,points*32); at+=points*32;
                Buffer.BlockCopy(file,at,p.corners,0,corners*2); at+=corners*2;
                Buffer.BlockCopy(file,at,p.colors,0,p.colors.Length*4); at+=p.colors.Length*4;
            }
            Parts=parts;
        }

        // The whole gun as a painted model, for the pack and the book.
        public static Model Whole()
        {
            var m=new Model{round=true}; if(Parts==null) return m;
            var pins=new[]{P(0,0,0),DrumPin,HammerPin};
            for(int i=0;i<Parts.Length;i++)
            {
                var p=Parts[i]; var f=p.points; m.Part();
                System.Numerics.Vector3 Spot(int k) => P(f[k*8],f[k*8+1],f[k*8+2])+pins[i];
                System.Numerics.Vector3 Way(int k) => P(f[k*8+3],f[k*8+4],f[k*8+5]);
                for(int t=0;t<p.colors.Length;t++)
                {
                    int a=p.corners[t*3],b=p.corners[t*3+1],c=p.corners[t*3+2]; if((Spot(b)-Spot(a)).LengthSquared()<1e-12f || (Spot(c)-Spot(a)).LengthSquared()<1e-12f || (Spot(c)-Spot(b)).LengthSquared()<1e-12f) continue;
                    m.Skin(Spot(a),Spot(b),Spot(c),Way(a),Way(b),Way(c),p.colors[t]);
                }
            }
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
