using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;
using Spot2 = System.Numerics.Vector2;

namespace DryCreek
{
    // Triangles batched by place or moving part. Packed RGB is sRGB.
    // Boxes have bevelled edges and rounded shapes carry smooth normals. Rocks and mesas stay faceted.
    public class Model
    {
        // How the shader treats a triangle. Values up to 200 are foliage, and say how far it bends in the wind.
        public const byte Flat=255, Glow=254, Crafted=253, Soft=252, Earth=251, Rocky=250, Dirt=249, Wet=248,
            Board=247, Paint=246, Brick=245, Rubble=244, Mud=243, Tin=242, Pane=241, Display=240, Cliff=239, Blocks=238, Leaf=200;
        // Paint anything this colour and it is drawn as standing water.
        public const int Still=0x2f6f74;
        public readonly List<V> points = new();
        // Matches points. A zero normal is worked out from the face.
        public readonly List<V> normals = new();
        public readonly List<int> colors = new();
        // One per triangle, like colors.
        public readonly List<byte> surface = new();
        public readonly List<ushort> part = new();
        // Real models that stand among the triangles.
        public List<Stood> stands;
        public string animal;                // For a portrait of a horse or a cow, which have real bodies.
        public void Put(Kit kit,V at,float turn,V size,int tone=0x808080,float pale=0) => (stands??=new()).Add(new(kit,at+offset,turn,size,tone,pale));
        // Something somebody made, turned this many degrees.
        public void Set(Kit kit,float x,float y,float z,float degrees=0,float size=1,int tone=0x808080) => Put(kit,P(x,y,z),-degrees*.0174533f,P(size,size,size),tone);
        // Made to measure. A side left at 0 keeps its proportions.
        public void Fit(Kit kit,float x,float y,float z,float degrees,float w,float h=0,float d=0,int tone=0x808080)
        {
            var s=Kits.Span(kit); float a=w/s.X,b=h/s.Y,c=d/s.Z,sum=a+b+c; int n=(w>0?1:0)+(h>0?1:0)+(d>0?1:0); float rest=n>0?sum/n:1; Put(kit,P(x,y,z),-degrees*.0174533f,P(w>0?a:rest,h>0?b:rest,d>0?c:rest),tone);
        }
        // Moves everything stood up since then over by this much.
        public void Shift(int from,float x,float z) { for(int i=from;stands!=null && i<stands.Count;i++) { var s=stands[i]; stands[i]=new(s.kit,s.at+P(x,0,z),s.turn,s.size,s.tone,s.pale); } }
        public void Flip(int from) { for(int i=from;stands!=null && i<stands.Count;i++) { var s=stands[i]; stands[i]=new(s.kit,P(-s.at.X,s.at.Y,s.at.Z),-s.turn,s.size,s.tone,s.pale); } }
        public int Stood => stands?.Count??0;
        public V offset;
        public float sway;      // Above 0, everything added is foliage.
        public bool round;      // Skin, hide and cloth: rocks become smooth balls and nothing gets wood grain.
        public bool rocky;      // Limbs and sheets are stone.
        public bool dirt;       // Skins are turned soil.
        // Carpentry. Whatever is added is bare wood or painted wood, going by its colour, and takes its looks from scans of the real thing.
        public bool built;
        // While this is set, everything built is made of it instead.
        public byte stuff;
        // Which way the grain of the next planks runs. Left at zero, it runs the long way.
        public V grain;
        // Where each point falls on the scan. Matches points, or is ignored.
        public readonly List<Spot2> lay=new();
        ushort shape;
        public readonly Random rng = new(711);
        public float Rand(float a, float b) => a + (b - a) * (float)rng.NextDouble();
        public static V P(float x, float y, float z) => new(x,y,z);

        public static int Mix(int a,int b,float t)
        {
            t=Math.Max(0,Math.Min(1,t));
            int Channel(int shift) => (int)(((a>>shift)&255)*(1-t)+((b>>shift)&255)*t+.5f)<<shift;
            return Channel(16)|Channel(8)|Channel(0);
        }

        static bool Lit(int rgb) => rgb==0xffda82 || rgb==0xfedc73 || rgb==0xffdb52 || rgb==0xffca6d ||
            rgb==0xffce77 || rgb==0xffc057 || rgb==0xf9c569 || rgb==0xffc35a;

        const int Glass=0x4f6670;
        const float Length=1.6f,Width=.2f;   // One board on the scans, in metres. They are stacked eight high.
        static byte Made(int rgb)
        {
            int r=(rgb>>16)&255,g=(rgb>>8)&255,b=rgb&255,most=Math.Max(r,Math.Max(g,b)),least=Math.Min(r,Math.Min(g,b));
            if(rgb==Glass) return Pane;
            if(most<0x42 || b>=r && most<0x62) return Crafted;                                        // Ink, iron and shadow.
            float much=(most-least)/(float)most,hue=r>=g && g>=b && r>b?(g-b)/(float)(r-b):-1;      // 0 is red and 1 is yellow.
            return hue>.17f && hue<.72f && much>.17f && much<.76f && most<0xdc?Board:Paint;
        }
        // The thing being built: its middle, its three directions and how far it reaches in each, and which of them the grain follows.
        bool fitted; V heart; readonly V[] axis=new V[3]; readonly float[] reach=new float[3]; int length;
        void Fitted(V o,V a,V b,V c,float w,float h,float d,int along) { fitted=built; heart=o; axis[0]=a; axis[1]=b; axis[2]=c; reach[0]=w; reach[1]=h; reach[2]=d; length=along; }
        float Luck(float times) { float f=shape*times; return f-(float)Math.Floor(f); }
        Spot2 Place(V p,V n,byte kind)
        {
            if(kind is Brick or Rubble or Mud)
            {
                float size=kind==Brick?3:2.2f; if(Math.Abs(n.Y)>.75f) return new(p.X/size,p.Z/size);
                V flat=V.Normalize(V.Cross(V.UnitY,n)); return new(V.Dot(p,flat)/size,p.Y/size);
            }
            int face=0; for(int i=1;i<3;i++) if(Math.Abs(V.Dot(n,axis[i]))>Math.Abs(V.Dot(n,axis[face]))) face=i;
            int a=face==length?(length+1)%3:length,c=3-face-a; float u=V.Dot(p-heart,axis[a]),v=V.Dot(p-heart,axis[c]),wide=reach[c];
            if(kind is Tin or Pane or Display) return new(u/2.7f,v/2.7f);
            int row=(int)(Luck(.7548777f)*8);
            if(wide<Width*1.7f) return new(u/Length+Luck(.618034f),(row+.5f+v/Math.Max(.001f,wide)*.9f)/8);
            return new(u/Length+Luck(.618034f),(row+(v/wide+.5f)*(float)Math.Round(wide/Width))/8);
        }
        void Add(V a,V b,V c,V na,V nb,V nc,int rgb,byte kind,Spot2 ua=default,Spot2 ub=default,Spot2 uc=default)
        {
            lay.Add(ua); lay.Add(ub); lay.Add(uc);
            points.Add(a+offset); points.Add(b+offset); points.Add(c+offset);
            normals.Add(na); normals.Add(nb); normals.Add(nc);
            colors.Add(rgb);
            surface.Add(sway>0?(byte)(1+Math.Min(1,sway)*(Leaf-1)):rgb==Still?Wet:Lit(rgb)?Glow:kind);
            part.Add(shape);
        }
        void Curve(V a,V b,V c,V na,V nb,V nc,int rgb)
        {
            byte kind=dirt?Dirt:round?Soft:rocky?Rocky:!fitted || sway>0?Crafted:stuff!=0?stuff:Made(rgb);
            if(kind<Wet) Add(a,b,c,na,nb,nc,rgb,kind,Place(a,na,kind),Place(b,na,kind),Place(c,na,kind)); else Add(a,b,c,na,nb,nc,rgb,kind);
        }

        // A new part, and one triangle of a sculpted surface that brings its own normals.
        public void Part() => shape++;
        public void Skin(V a,V b,V c,V na,V nb,V nc,int rgb) => Curve(a,b,c,na,nb,nc,rgb);

        // A sheet bent into any shape: brims, skirts, collars. u and v run from 0 to 1.
        public void Sheet(int across,int along,int rgb,Func<float,float,V> at)
        {
            shape++;
            const float e=.004f;
            (V p,V n) Spot(int i,int j)
            {
                float u=i/(float)across,v=j/(float)along;
                float v0=Math.Max(.001f,v-e),v1=Math.Min(.999f,v+e);
                V n=V.Cross(at(u+e,(v0+v1)/2)-at(u-e,(v0+v1)/2),at(u,v1)-at(u,v0));
                return (at(u,v),n.LengthSquared()<1e-14f?V.UnitY:V.Normalize(n));
            }
            var spots=new (V p,V n)[(across+1)*(along+1)]; V middle=default; float outward=0;
            for(int j=0;j<=along;j++) for(int i=0;i<=across;i++) { var q=spots[j*(across+1)+i]=Spot(i,j); middle+=q.p/spots.Length; }
            // Whichever way round it was drawn, the sheet faces away from its own middle.
            for(int j=0;j<along;j++)
            for(int i=0;i<across;i++)
            {
                var a=spots[j*(across+1)+i]; var b=spots[j*(across+1)+i+1]; var c=spots[(j+1)*(across+1)+i+1]; var d=spots[(j+1)*(across+1)+i];
                outward+=V.Cross(c.p-a.p,d.p-b.p).Length()*V.Dot(a.n+b.n+c.n+d.n,(a.p+b.p+c.p+d.p)*.25f-middle);
            }
            float side=outward<0?-1:1;
            for(int j=0;j<along;j++)
            for(int i=0;i<across;i++)
            {
                var a=spots[j*(across+1)+i]; var b=spots[j*(across+1)+i+1]; var c=spots[(j+1)*(across+1)+i+1]; var d=spots[(j+1)*(across+1)+i];
                Curve(a.p,b.p,c.p,a.n*side,b.n*side,c.n*side,rgb); Curve(a.p,c.p,d.p,a.n*side,c.n*side,d.n*side,rgb);
            }
        }

        // Rock face. The shader adds layers, cracks and whatever has settled on top.
        public void Stone(V a,V b,V c,V na,V nb,V nc,int rgb) => Add(a,b,c,na,nb,nc,rgb,Rocky);

        // A cliff, wearing a scan of a real one. Each corner says where on the scan it falls.
        public void Wall(V a,V b,V c,V na,V nb,V nc,Spot2 ua,Spot2 ub,Spot2 uc,bool blocks,int rgb) => Add(a,b,c,na,nb,nc,rgb,blocks?Blocks:Cliff,ua,ub,uc);

        // A limb of any thickness along a curve. Radius and paint take the way along it and the way around it, both 0 to 1.
        public void Tube(V[] path,Func<float,float,float> radius,int sides,int rings,Func<float,float,int> paint)
        {
            shape++;
            V Along(float t)
            {
                float f=t*(path.Length-1); int k=Math.Min((int)f,path.Length-2); f-=k;
                V a=path[Math.Max(0,k-1)],b=path[k],c=path[k+1],d=path[Math.Min(path.Length-1,k+2)];
                return .5f*(2*b+(c-a)*f+(2*a-5*b+4*c-d)*f*f+(3*b-a-3*c+d)*f*f*f);
            }
            var at=new V[(rings+1)*sides]; V side=default; float length=0; for(int i=1;i<path.Length;i++) length+=(path[i]-path[i-1]).Length();
            var mids=new V[rings+1];
            for(int j=0;j<=rings;j++)
            {
                float t=j/(float)rings; V mid=mids[j]=Along(t),way=V.Normalize(Along(Math.Min(1,t+.02f))-Along(Math.Max(0,t-.02f)));
                if(j==0) side=V.Normalize(V.Cross(way,Math.Abs(way.Z)<.9f?V.UnitZ:V.UnitX));
                side=V.Normalize(side-way*V.Dot(side,way)); V over=V.Cross(way,side);
                for(int i=0;i<sides;i++) { double a=i*2*Math.PI/sides; at[j*sides+i]=mid+(side*(float)Math.Cos(a)+over*(float)Math.Sin(a))*radius(t,i/(float)sides); }
            }
            V Out(int j,int i)
            {
                V round_=at[j*sides+(i+1)%sides]-at[j*sides+(i+sides-1)%sides],on=at[Math.Min(rings,j+1)*sides+i]-at[Math.Max(0,j-1)*sides+i];
                V n=V.Cross(round_,on),away=at[j*sides+i]-mids[j]; if(n.LengthSquared()<1e-14f) return V.Normalize(mids[Math.Min(rings,j+1)]-mids[Math.Max(0,j-1)])*(j>rings/2?1:-1);
                n=V.Normalize(n); return V.Dot(n,away)<0?-n:n;
            }
            var ns=new V[at.Length]; for(int j=0;j<=rings;j++) for(int i=0;i<sides;i++) ns[j*sides+i]=Out(j,i);
            for(int j=0;j<rings;j++) for(int i=0;i<sides;i++)
            {
                int a=j*sides+i,b=a+sides,c=(j+1)*sides+(i+1)%sides,d=j*sides+(i+1)%sides,rgb=paint((j+.5f)/rings,(i+.5f)/sides);
                Curve(at[a],at[b],at[c],ns[a],ns[b],ns[c],rgb); Curve(at[a],at[c],at[d],ns[a],ns[c],ns[d],rgb);
            }
        }

        // A copy of something modelled before, turned, resized and recolored.
        public void Stamp(Model from,V at,float turn,float size,float tall,Func<int,byte,int> paint)
        {
            shape++; float c=(float)Math.Cos(turn),s=(float)Math.Sin(turn);
            V Spin(V v) => P(v.X*c-v.Z*s,v.Y,v.X*s+v.Z*c);
            if(from.stands!=null) foreach(var k in from.stands) Put(k.kit,at+Spin(P(k.at.X*size,k.at.Y*tall,k.at.Z*size)),k.turn+turn,P(k.size.X*size,k.size.Y*tall,k.size.Z*size),k.tone,k.pale);
            for(int i=0;i<from.points.Count;i++) { V p=from.points[i]; points.Add(at+offset+Spin(P(p.X*size,p.Y*tall,p.Z*size))); normals.Add(Spin(from.normals[i])); }
            for(int i=0;i<from.colors.Count;i++) { colors.Add(paint(from.colors[i],from.surface[i])); surface.Add(from.surface[i]); part.Add(shape); }
            bool laid=from.lay.Count==from.points.Count; for(int i=0;i<from.points.Count;i++) lay.Add(laid?from.lay[i]:default);
        }

        // Rolling ground, shaded like the level ground around it.
        public void Land(V a,V b,V c,V na,V nb,V nc,int rgb) => Add(a,b,c,na,nb,nc,rgb,Earth);

        public void Tri(V a, V b, V c, int rgb)
        {
            shape++;
            Add(a,b,c,default,default,default,rgb,Flat);
        }
        public void Quad(V a, V b, V c, V d, int rgb)
        {
            Tri(a,b,c,rgb); shape--; Tri(c,d,a,rgb);
        }

        // One board, brick or shingle: a single face with wood grain that looks toward out.
        public void Plank(V a,V b,V c,V d,int rgb,V toward)
        {
            shape++;
            V n=V.Cross(b-a,c-a); if(n.LengthSquared()<1e-10f) n=V.Cross(c-a,d-a);
            if(n.LengthSquared()<1e-10f) return;
            n=V.Normalize(n); if(V.Dot(n,toward)<0) n=-n;
            if(built)
            {
                V side=(b-a).LengthSquared()>=(d-a).LengthSquared()?b-a:d-a,way=grain-n*V.Dot(grain,n);
                // Cut across the grain, as on the butt of a shingle, there is none to follow.
                if(way.LengthSquared()<=grain.LengthSquared()*1e-3f) way=side-n*V.Dot(side,n);
                way=V.Normalize(way); V over=V.Cross(n,way),mid=(a+b+c+d)/4;
                float Span(V to) { float w=0; foreach(var p in new[]{a,b,c,d}) w=Math.Max(w,Math.Abs(V.Dot(p-mid,to))); return w*2; }
                Fitted(mid,way,over,n,Span(way),Span(over),.02f,0);
            }
            Curve(a,b,c,n,n,n,rgb); Curve(c,d,a,n,n,n,rgb); fitted=false;
        }

        // Turns everything added since a point, in steps of 90 degrees, and moves it. 90 makes a south front face west.
        public void Turn(int first,int degrees,float x,float z,int stood=int.MaxValue)
        {
            for(int i=stood;stands!=null && i<stands.Count;i++) { var s=stands[i]; stands[i]=new(s.kit,Spin(s.at,degrees)+P(x,0,z),s.turn-degrees*.0174533f,s.size,s.tone,s.pale); }
            for(int i=first;i<points.Count;i++) { points[i]=Spin(points[i],degrees)+P(x,0,z); normals[i]=Spin(normals[i],degrees); }
        }
        public static V Spin(V v,int degrees) => degrees switch { 90=>P(v.Z,v.Y,-v.X), 180=>P(-v.X,v.Y,-v.Z), 270=>P(-v.Z,v.Y,v.X), _=>v };

        public void Box(float x,float y,float z,float w,float h,float d,int color, float pitch=0,float yaw=0,float roll=0)
        {
            shape++;
            var rot = System.Numerics.Quaternion.CreateFromYawPitchRoll(yaw*0.0174533f,pitch*0.0174533f,roll*0.0174533f);
            V center=P(x,y,z), r=V.Transform(V.UnitX,rot), u=V.Transform(V.UnitY,rot), f=V.Transform(V.UnitZ,rot);
            float thin=Math.Min(w,Math.Min(h,d)), wide=Math.Max(w,Math.Max(h,d));
            // Slivers, floors and terrain keep square edges.
            float edge=thin<.05f || wide>13?0:Math.Min(.05f,thin*.2f);
            V Axis(int k) => k==0?r:k==1?u:f;
            Fitted(center,r,u,f,w,h,d,w>=h && w>=d?0:h>=d?1:2);
            float Half(int k) => .5f*(k==0?w:k==1?h:d);
            // A corner of the face that points along one axis, pulled in from its edges.
            V Corner(int face,int sr,int su,int sf) => center+r*(sr*(Half(0)-(face==0?0:edge)))
                +u*(su*(Half(1)-(face==1?0:edge)))+f*(sf*(Half(2)-(face==2?0:edge)));
            V At(int face,int a,int sa,int b,int sb,int sc)
            {
                int c=3-a-b;
                int Sign(int k) => k==a?sa:k==b?sb:sc;
                return Corner(face,Sign(0),Sign(1),Sign(2));
            }
            for(int k=0;k<3;k++)
            for(int s=-1;s<=1;s+=2)
            {
                int a=(k+1)%3;
                V n=Axis(k)*s;
                V p0=At(k,k,s,a,-1,-1),p1=At(k,k,s,a,1,-1),p2=At(k,k,s,a,1,1),p3=At(k,k,s,a,-1,1);
                Curve(p0,p1,p2,n,n,n,color); Curve(p2,p3,p0,n,n,n,color);
                if(edge<=0) continue;
                for(int t=-1;t<=1;t+=2)
                {
                    V side=Axis(a)*t;
                    V q0=At(k,k,s,a,t,-1),q1=At(k,k,s,a,t,1),q2=At(a,k,s,a,t,1),q3=At(a,k,s,a,t,-1);
                    Curve(q0,q1,q2,n,n,side,color); Curve(q2,q3,q0,side,side,n,color);
                }
            }
            if(edge<=0) { fitted=false; return; }
            for(int i=0;i<8;i++)
            {
                int sr=(i&1)*2-1,su=(i&2)-1,sf=(i&4)/2-1;
                Curve(Corner(0,sr,su,sf),Corner(1,sr,su,sf),Corner(2,sr,su,sf),r*sr,u*su,f*sf,color);
            }
            fitted=false;
        }

        public void Rod(V a,V b,float bottom,float top,int color,int sides=8)
        {
            shape++;
            float thick=Math.Max(bottom,top);
            if(built && sides<7 && thick<1.6f) sides=7;
            bool smooth=sides>=7 && thick<1.6f;
            if(smooth && thick>.09f) sides=Math.Max(sides,thick>.3f?18:12);
            V axis = V.Normalize(b-a);
            V x = V.Normalize(V.Cross(axis, Math.Abs(axis.Y) < 0.95f ? V.UnitY : V.UnitZ));
            V z = V.Cross(x,axis);
            V lean=axis*((bottom-top)/Math.Max(.001f,(b-a).Length()));
            V last = x;
            byte kind=dirt?Dirt:round?Soft:rocky?Rocky:!built || sway>0?Crafted:stuff!=0?stuff:Made(color);
            float run=(b-a).Length()/Length,from=Luck(.618034f); int row=(int)(Luck(.7548777f)*8),turns=Math.Max(1,(int)Math.Round(thick*6.283f/Width));
            Spot2 On(float along,int step) => new(from+along*run,(row+step/(float)sides*turns)/8);
            Spot2 End(V n) => new(from+V.Dot(n,x)*.05f,(row+.5f+V.Dot(n,z)*.42f)/8);
            void Side(V p0,V p1,V p2,V n0,V n1,V n2,Spot2 u0,Spot2 u1,Spot2 u2) { if(kind<Wet) Add(p0,p1,p2,n0,n1,n2,color,kind,u0,u1,u2); else Curve(p0,p1,p2,n0,n1,n2,color); }
            for(int i=1;i<=sides;i++)
            {
                float t = 6.283185f*i/sides;
                V next = (float)Math.Cos(t)*x + (float)Math.Sin(t)*z;
                V p=a+last*bottom, q=b+last*top, r=b+next*top, s=a+next*bottom;
                if(smooth)
                {
                    V n0=V.Normalize(last+lean), n1=V.Normalize(next+lean);
                    if(top>0) { Side(p,q,r,n0,n0,n1,On(0,i-1),On(1,i-1),On(1,i)); Side(b,r,q,axis,axis,axis,End(default),End(next),End(last)); }
                    Side(p,r,s,n0,n1,n1,On(0,i-1),On(1,i),On(0,i)); Side(a,p,s,-axis,-axis,-axis,End(default),End(last),End(next));
                }
                else
                {
                    if(top>0) { Add(p,q,r,default,default,default,color,Flat); Add(b,r,q,default,default,default,color,Flat); }
                    Add(p,r,s,default,default,default,color,Flat); Add(a,p,s,default,default,default,color,Flat);
                }
                last=next;
            }
        }
        public void Post(float x,float z,float y,float h,float radius,int c,int sides=9,float taper=1)
            => Rod(P(x,y,z),P(x,y+h,z),radius,radius*taper,c,sides);

        public void Rock(float x,float y,float z,float w,float h,float d,int color,int sides=8)
        {
            if(round || sides>=10) { Ball(x,y,z,w,h,d,color); return; }
            shape++;
            V center=P(x,y,z);
            V Ring(int i,float phase,float height,float width)
            {
                float t = i*6.283185f/sides + phase;
                return center + P(w*width*(float)Math.Cos(t),height*h,d*width*(float)Math.Sin(t));
            }
            void Face(V a,V b,V c) => Add(a,b,c,default,default,default,color,Flat);
            for(int i=0;i<sides;i++)
            {
                V a=Ring(i,0,-0.4f,0.98f),b=Ring(i+1,0,-0.4f,0.98f);
                V l=Ring(i,0.38f,0.44f,0.89f),r=Ring(i+1,0.38f,0.44f,0.89f);
                Face(a,l,b); Face(l,r,b);
                Face(center+P(-w*0.15f,h,0),r,l);
                Face(center-P(0,h,0),a,b);
            }
        }

        public void Ball(float x,float y,float z,float w,float h,float d,int color)
        {
            shape++;
            float size=Math.Max(w,Math.Max(h,d));
            int across=size<.1f?8:size<.3f?12:18, down=size<.1f?5:size<.3f?7:10;
            V center=P(x,y,z);
            V Unit(int i,int j)
            {
                double a=i*2*Math.PI/across, b=j*Math.PI/down;
                return P((float)(Math.Sin(b)*Math.Cos(a)),(float)Math.Cos(b),(float)(Math.Sin(b)*Math.Sin(a)));
            }
            V Place(V n) => center+n*P(w,h,d);
            V Out(V n) => V.Normalize(n/P(w,h,d));
            for(int j=0;j<down;j++)
            for(int i=0;i<across;i++)
            {
                V a=Unit(i,j),b=Unit(i+1,j),c=Unit(i+1,j+1),e=Unit(i,j+1);
                if(j>0) Curve(Place(a),Place(b),Place(c),Out(a),Out(b),Out(c),color);
                if(j<down-1) Curve(Place(a),Place(c),Place(e),Out(a),Out(c),Out(e),color);
            }
        }

        // A smooth skin over oval ribs. The spine runs through the YZ plane, so left and right match.
        // Each rib is (y, z, half width, half height). From and to leave part of the circle open; 90 is the top.
        public void Loft(float x,(float y,float z,float w,float h)[] ribs,int color,int sides=14,float from=0,float to=360,int steps=3)
        {
            shape++;
            int n=(ribs.Length-1)*steps+1;
            var mid=new V[n]; var w=new float[n]; var h=new float[n];
            float Blend(float a,float b,float c,float d,float t) =>
                .5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t);
            for(int i=0;i<n;i++)
            {
                int k=Math.Min(i/steps,ribs.Length-2);
                float t=(i-k*steps)/(float)steps;
                var a=ribs[Math.Max(0,k-1)]; var b=ribs[k]; var c=ribs[k+1]; var d=ribs[Math.Min(ribs.Length-1,k+2)];
                mid[i]=P(x,Blend(a.y,b.y,c.y,d.y,t),Blend(a.z,b.z,c.z,d.z,t));
                w[i]=Math.Max(.002f,Blend(a.w,b.w,c.w,d.w,t)); h[i]=Math.Max(.002f,Blend(a.h,b.h,c.h,d.h,t));
            }
            V Along(int i) => V.Normalize(mid[Math.Min(n-1,i+1)]-mid[Math.Max(0,i-1)]);
            (V at,V normal) Skin(int i,int j)
            {
                double a=(from+(to-from)*j/sides)*Math.PI/180;
                float c=(float)Math.Cos(a),s=(float)Math.Sin(a);
                V along=Along(i), up=V.Cross(along,V.UnitX);
                int lo=Math.Max(0,i-1),hi=Math.Min(n-1,i+1);
                float gap=Math.Max(.001f,(mid[hi]-mid[lo]).Length());
                float slope=(Math.Abs(c)*(w[hi]-w[lo])+Math.Abs(s)*(h[hi]-h[lo]))/gap;
                V normal=V.Normalize(V.UnitX*(c/w[i])+up*(s/h[i]));
                return (mid[i]+V.UnitX*(c*w[i])+up*(s*h[i]),V.Normalize(normal-along*Math.Max(-2,Math.Min(2,slope))));
            }
            for(int i=0;i<n-1;i++)
            for(int j=0;j<sides;j++)
            {
                var a=Skin(i,j); var b=Skin(i,j+1); var c=Skin(i+1,j+1); var d=Skin(i+1,j);
                Curve(a.at,b.at,c.at,a.normal,b.normal,c.normal,color);
                Curve(a.at,c.at,d.at,a.normal,c.normal,d.normal,color);
            }
            if(to-from<360) return;
            for(int j=0;j<sides;j++)
            {
                V back=-Along(0),front=Along(n-1);
                Curve(mid[0],Skin(0,j).at,Skin(0,j+1).at,back,back,back,color);
                Curve(mid[n-1],Skin(n-1,j).at,Skin(n-1,j+1).at,front,front,front,color);
            }
        }

        // A clump of leaves over a dark core. Normals point away from the middle so the clump shades as one soft mass.
        public void Crown(float x,float y,float z,float r,float tall,int dark,int light,int leaves,float leaf)
        {
            shape++;
            V center=P(x,y,z);
            const int across=8,down=5;
            V Unit(int i,int j)
            {
                double a=i*2*Math.PI/across,b=j*Math.PI/down;
                return P((float)(Math.Sin(b)*Math.Cos(a)),(float)Math.Cos(b),(float)(Math.Sin(b)*Math.Sin(a)));
            }
            V Core(V n) => center+n*P(r,tall,r)*.86f;
            for(int j=0;j<down;j++)
            for(int i=0;i<across;i++)
            {
                V a=Unit(i,j),b=Unit(i+1,j),c=Unit(i+1,j+1),d=Unit(i,j+1);
                int shade=Mix(dark,light,.32f-.09f*j);
                Curve(Core(a),Core(b),Core(c),a,b,c,shade);
                Curve(Core(a),Core(c),Core(d),a,c,d,shade);
            }
            for(int i=0;i<leaves;i++)
            {
                // An even spiral over the ball, loosened a little.
                float up=1-(i+.5f)*1.72f/leaves, angle=i*2.39996f+Rand(-.3f,.3f);
                float flat=(float)Math.Sqrt(Math.Max(0,1-up*up));
                V n=P(flat*(float)Math.Cos(angle),up,flat*(float)Math.Sin(angle));
                V at=center+n*P(r,tall,r)*Rand(.86f,1.05f);
                V side=V.Normalize(V.Cross(n,Math.Abs(n.Y)>.9f?V.UnitX:V.UnitY));
                V hang=V.Cross(side,n);
                float turn=Rand(-1.1f,1.1f),c=(float)Math.Cos(turn),s=(float)Math.Sin(turn);
                V across2=side*c+hang*s, along=hang*c-side*s;
                float size=leaf*Rand(.75f,1.3f);
                V tip=at+along*size+n*size*Rand(.1f,.5f), stem=at-along*size-n*size*.12f;
                V left=at-across2*size*.62f, right=at+across2*size*.62f;
                V soft=V.Normalize(n+P(0,.35f,0));
                int tint=Mix(dark,light,.38f+.42f*up+Rand(-.16f,.2f));
                Curve(stem,left,tip,soft,soft,soft,tint);
                Curve(stem,tip,right,soft,soft,soft,tint);
            }
        }
    }
}
