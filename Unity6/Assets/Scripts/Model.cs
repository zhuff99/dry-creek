using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Flat shaded triangles, batched by place or moving part. Packed RGB is sRGB.
    public class Model
    {
        public readonly List<V> points = new();
        public readonly List<int> colors = new();
        public V offset;
        public readonly Random rng = new(711);
        public float Rand(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        public static V P(float x, float y, float z) => new(x,y,z);
        public void Tri(V a, V b, V c, int rgb)
        {
            points.Add(a + offset); points.Add(b + offset); points.Add(c + offset);
            colors.Add(rgb);
        }
        public void Quad(V a, V b, V c, V d, int rgb)
        {
            Tri(a,b,c,rgb); Tri(c,d,a,rgb);
        }
        public void Box(float x,float y,float z,float w,float h,float d,int color, float pitch=0,float yaw=0,float roll=0)
        {
            var rot = System.Numerics.Quaternion.CreateFromYawPitchRoll(yaw*0.0174533f,pitch*0.0174533f,roll*0.0174533f);
            V center = P(x,y,z);
            V r = V.Transform(P(w/2,0,0),rot), u = V.Transform(P(0,h/2,0),rot), f = V.Transform(P(0,0,d/2),rot);
            void Side(V n,V a,V b) => Quad(center+n-a-b,center+n+a-b,center+n+a+b,center+n-a+b,color);
            Side(r,u,f); Side(-r,f,u); Side(u,f,r); Side(-u,r,f); Side(f,r,u); Side(-f,u,r);
        }
        public void Rod(V a,V b,float bottom,float top,int color,int sides=8)
        {
            V axis = V.Normalize(b-a);
            V x = V.Normalize(V.Cross(axis, Math.Abs(axis.Y) < 0.95f ? V.UnitY : V.UnitZ));
            V z = V.Cross(x,axis);
            V last = x;
            for(int i=1;i<=sides;i++)
            {
                float t = 6.283185f*i/sides;
                V next = (float)Math.Cos(t)*x + (float)Math.Sin(t)*z;
                V p=a+last*bottom, q=b+last*top, r=b+next*top, s=a+next*bottom;
                if(top > 0) { Tri(p,q,r,color); Tri(b,r,q,color); }
                Tri(p,r,s,color); Tri(a,p,s,color);
                last=next;
            }
        }
        public void Post(float x,float z,float y,float h,float radius,int c,int sides=9,float taper=1)
            => Rod(P(x,y,z),P(x,y+h,z),radius,radius*taper,c,sides);

        public void Rock(float x,float y,float z,float w,float h,float d,int color,int sides=8)
        {
            V center=P(x,y,z);
            V Ring(int i,float phase,float height,float width)
            {
                float t = i*6.283185f/sides + phase;
                return center + P(w*width*(float)Math.Cos(t),height*h,d*width*(float)Math.Sin(t));
            }
            for(int i=0;i<sides;i++)
            {
                V a=Ring(i,0,-0.4f,0.98f),b=Ring(i+1,0,-0.4f,0.98f);
                V l=Ring(i,0.38f,0.44f,0.89f),r=Ring(i+1,0.38f,0.44f,0.89f);
                Tri(a,l,b,color); Tri(l,r,b,color);
                Tri(center+P(-w*0.15f,h,0),r,l,color);
                Tri(center-P(0,h,0),a,b,color);
            }
        }
    }
}
