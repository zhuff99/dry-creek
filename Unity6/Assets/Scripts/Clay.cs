using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Soft shapes that melt into each other, for faces, hands, hair and cloth. Lumps are pressed together with a
    // blend k, or carved away when k is negative. Cast wraps one smooth skin around the result.
    public sealed class Clay
    {
        sealed class Lump { public Func<V,float> far; public V low,high; public float k; }
        readonly List<Lump> lumps=new();
        static V P(float x,float y,float z) => new(x,y,z);
        public static float Clamp(float v,float low,float high) => v<low?low:v>high?high:v;

        // Any shape that can say how far away a point is, inside a box.
        public Clay Shape(V low,V high,float k,Func<V,float> far) { lumps.Add(new Lump{far=far,low=low,high=high,k=k}); return this; }

        public Clay Egg(float x,float y,float z,float w,float h,float d,float k=0)
        {
            V c=P(x,y,z),r=P(w,h,d); float least=Math.Min(w,Math.Min(h,d));
            return Shape(c-r,c+r,k,p =>
            {
                V q=(p-c)/r; float a=q.Length(); if(a<.0001f) return -least;
                return a*(a-1)/(q/r).Length();
            });
        }
        // The same on both sides.
        public Clay Eggs(float x,float y,float z,float w,float h,float d,float k=0) => Egg(-x,y,z,w,h,d,k).Egg(x,y,z,w,h,d,k);

        // A limb between two round ends of different sizes.
        public Clay Bone(V a,V b,float ra,float rb,float k=0)
        {
            V ends=P(ra,ra,ra),other=P(rb,rb,rb),way=b-a; float length=way.LengthSquared();
            return Shape(V.Min(a-ends,b-other),V.Max(a+ends,b+other),k,p =>
            {
                float t=length<1e-9f?0:Clamp(V.Dot(p-a,way)/length,0,1);
                return (p-a-way*t).Length()-(ra+(rb-ra)*t);
            });
        }
        public Clay Bones(V a,V b,float ra,float rb,float k=0) => Bone(P(-a.X,a.Y,a.Z),P(-b.X,b.Y,b.Z),ra,rb,k).Bone(a,b,ra,rb,k);

        // Ovals stacked on top of each other: (height, depth of the middle, half width, half depth).
        // Square above 2 fills out the corners. Fold adds to the radius by angle and height.
        public Clay Form((float y,float z,float w,float d)[] ribs,float k=0,float square=2,Func<float,float,float> fold=null)
        {
            float low=ribs[0].y,high=ribs[ribs.Length-1].y,wide=0,front=9,back=-9;
            foreach(var r in ribs) { wide=Math.Max(wide,r.w); front=Math.Min(front,r.z-r.d); back=Math.Max(back,r.z+r.d); }
            float spare=fold==null?0:.05f;
            return Shape(P(-wide-spare,low,front-spare),P(wide+spare,high,back+spare),k,p =>
            {
                var o=Rib(ribs,p.Y); float x=Math.Abs(p.X)/o.w,z=Math.Abs(p.Z-o.z)/o.d;
                float a=square==2?(float)Math.Sqrt(x*x+z*z):(float)Math.Pow(Math.Pow(x,square)+Math.Pow(z,square),1/square);
                float side=(a-1)*Math.Min(o.w,o.d);
                if(fold!=null) side-=fold((float)Math.Atan2(p.X,-(p.Z-o.z)),p.Y);
                float cap=Math.Max(low-p.Y,p.Y-high);
                // Round the rims a little.
                const float soft=.012f; float u=side+soft,v=cap+soft;
                return Math.Min(Math.Max(u,v),0)+(float)Math.Sqrt(Math.Max(u,0)*Math.Max(u,0)+Math.Max(v,0)*Math.Max(v,0))-soft;
            });
        }
        // The oval at any height, eased from one rib to the next.
        public static (float w,float d,float z) Rib((float y,float z,float w,float d)[] ribs,float y)
        {
            int n=ribs.Length,i=0; y=Clamp(y,ribs[0].y,ribs[ribs.Length-1].y); while(i<n-2 && y>ribs[i+1].y) i++;
            var a=ribs[Math.Max(0,i-1)]; var b=ribs[i]; var c=ribs[i+1]; var e=ribs[Math.Min(n-1,i+2)]; float t=(y-b.y)/Math.Max(1e-5f,c.y-b.y);
            float Ease(float p,float q,float r,float s) => .5f*(2*q+(r-p)*t+(2*p-5*q+4*r-s)*t*t+(3*q-p-3*r+s)*t*t*t);
            return (Math.Max(.004f,Ease(a.w,b.w,c.w,e.w)),Math.Max(.004f,Ease(a.d,b.d,c.d,e.d)),Ease(a.z,b.z,c.z,e.z));
        }

        // A slab with rounded edges.
        public Clay Slab(float x,float y,float z,float w,float h,float d,float round,float k=0,float pitch=0,float yaw=0,float roll=0)
        {
            var turn=System.Numerics.Quaternion.CreateFromYawPitchRoll(yaw*.0174533f,pitch*.0174533f,roll*.0174533f); var undo=System.Numerics.Quaternion.Conjugate(turn);
            V c=P(x,y,z),half=P(w/2-round,h/2-round,d/2-round); float reach=.5f*(float)Math.Sqrt(w*w+h*h+d*d);
            bool flat=pitch==0 && yaw==0 && roll==0; V box=flat?P(w,h,d)*.5f:P(reach,reach,reach);
            return Shape(c-box,c+box,k,p =>
            {
                V q=V.Abs(V.Transform(p-c,undo))-half;
                return V.Max(q,V.Zero).Length()+Math.Min(Math.Max(q.X,Math.Max(q.Y,q.Z)),0)-round;
            });
        }

        // Keep only what is on one side of a plane.
        public Clay Slice(V at,V away,float k=.004f)
        {
            away=V.Normalize(away); return Shape(at-P(9,9,9),at+P(9,9,9),-k,p => V.Dot(at-p,away));
        }

        public float Far(V p)
        {
            float d=9;
            foreach(var l in lumps)
            {
                float k=Math.Abs(l.k);
                // Too far off to matter.
                V gap=V.Max(V.Max(l.low-p,p-l.high),V.Zero); float near=gap.Length();
                if(l.k>=0 ? near>d+k : near>k-d) continue;
                float v=l.far(p); if(l.k<0) v=-v;
                float h=k>0?Math.Max(0,k-Math.Abs(d-v))/k:0,melt=h*h*k*.25f;
                d=l.k>=0?Math.Min(d,v)-melt:Math.Max(d,v)+melt;
            }
            return d;
        }
        V Slope(V p)
        {
            const float e=.0025f;
            V n=P(Far(p+P(e,0,0))-Far(p-P(e,0,0)),Far(p+P(0,e,0))-Far(p-P(0,e,0)),Far(p+P(0,0,e))-Far(p-P(0,0,e)));
            return n.LengthSquared()<1e-14f?V.UnitY:n/(2*e);
        }

        // Above 1 casts everything coarser, for people seen in a crowd.
        [ThreadStatic] public static float Grain;

        // Covers the clay in a skin of roughly cell-sized triangles. Mirror adds the same thing on the other side.
        public void Cast(Model m,int color,float cell=.022f,bool mirror=false,Func<V,int> paint=null)
        {
            m.Part(); if(Grain>0) cell*=Grain;
            V low=P(99,99,99),high=-low;
            foreach(var l in lumps) if(l.k>=0) { low=V.Min(low,l.low-P(l.k,l.k,l.k)*.3f); high=V.Max(high,l.high+P(l.k,l.k,l.k)*.3f); }
            // Off the round numbers, so a flat side never lies exactly on the grid.
            low-=P(cell,cell,cell)*1.37f; high+=P(cell,cell,cell)*1.37f;
            const int B=4; int Count(float s) => (int)Math.Ceiling(s/cell/B)*B+1;
            int nx=Count(high.X-low.X),ny=Count(high.Y-low.Y),nz=Count(high.Z-low.Z);
            var far=new float[nx*ny*nz]; int At(int x,int y,int z) => x+nx*(y+ny*z);
            V Point(int x,int y,int z) => low+P(x,y,z)*cell;
            // Work out only the blocks the surface could pass through.
            var full=new bool[far.Length];
            float reach=B*cell*.87f*1.5f+cell;
            for(int z=0;z<nz-1;z+=B) for(int y=0;y<ny-1;y+=B) for(int x=0;x<nx-1;x+=B)
            {
                float mid=Far(Point(x,y,z)+P(B,B,B)*cell*.5f); bool skip=Math.Abs(mid)>reach;
                for(int c=z;c<=z+B;c++) for(int b=y;b<=y+B;b++) for(int a=x;a<=x+B;a++)
                {
                    int i=At(a,b,c); if(full[i]) continue;
                    if(skip) { if(far[i]==0) far[i]=mid; } else { far[i]=Far(Point(a,b,c)); full[i]=true; }
                }
            }
            var index=new int[far.Length]; var spots=new List<(V p,V n)>();
            for(int z=0;z<nz-1;z++) for(int y=0;y<ny-1;y++) for(int x=0;x<nx-1;x++)
            {
                int mask=0; V sum=default; int crossings=0;
                for(int i=0;i<8;i++) if(far[At(x+(i&1),y+(i>>1&1),z+(i>>2))]<0) mask|=1<<i;
                if(mask==0 || mask==255) continue;
                for(int i=0;i<8;i++) for(int axis=0;axis<3;axis++)
                {
                    int j=i|1<<axis; if(j==i || (mask>>i&1)==(mask>>j&1)) continue;
                    V a=Point(x+(i&1),y+(i>>1&1),z+(i>>2)),b=Point(x+(j&1),y+(j>>1&1),z+(j>>2));
                    float u=far[At(x+(i&1),y+(i>>1&1),z+(i>>2))],w=far[At(x+(j&1),y+(j>>1&1),z+(j>>2))];
                    sum+=a+(b-a)*(u/(u-w)); crossings++;
                }
                V p=sum/crossings,home=Point(x,y,z)+P(1,1,1)*cell*.5f;
                // Settle onto the true surface without leaving the neighborhood.
                for(int i=0;i<2;i++) { V g=Slope(p); p-=g*(Far(p)/Math.Max(.25f,g.LengthSquared())); }
                p=V.Clamp(p,home-P(1,1,1)*cell*.62f,home+P(1,1,1)*cell*.62f);
                V n=Slope(p); spots.Add((p,V.Normalize(n))); index[At(x,y,z)]=spots.Count;
            }
            void Face(int a,int b,int c,int d)
            {
                if(a==0 || b==0 || c==0 || d==0) return;
                Tri(spots[a-1],spots[b-1],spots[c-1]); Tri(spots[a-1],spots[c-1],spots[d-1]);
            }
            void Tri((V p,V n) a,(V p,V n) b,(V p,V n) c)
            {
                int rgb=paint==null?color:paint((a.p+b.p+c.p)/3);
                m.Skin(a.p,b.p,c.p,a.n,b.n,c.n,rgb);
                if(!mirror) return;
                V flip=P(-1,1,1); m.Skin(a.p*flip,c.p*flip,b.p*flip,a.n*flip,c.n*flip,b.n*flip,rgb);
            }
            for(int z=1;z<nz-1;z++) for(int y=1;y<ny-1;y++) for(int x=1;x<nx-1;x++)
            {
                bool inside=far[At(x,y,z)]<0;
                if(inside!=far[At(x+1,y,z)]<0) Face(index[At(x,y-1,z-1)],index[At(x,y,z-1)],index[At(x,y,z)],index[At(x,y-1,z)]);
                if(inside!=far[At(x,y+1,z)]<0) Face(index[At(x-1,y,z-1)],index[At(x,y,z-1)],index[At(x,y,z)],index[At(x-1,y,z)]);
                if(inside!=far[At(x,y,z+1)]<0) Face(index[At(x-1,y-1,z)],index[At(x,y-1,z)],index[At(x,y,z)],index[At(x-1,y,z)]);
            }
        }
    }
}
