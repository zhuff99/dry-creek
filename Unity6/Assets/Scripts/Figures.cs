using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    public enum Hair { Short,Shaggy,Slick,Curly,Thin,Bun,LowBun,Updo,Braids,Braid }
    public enum Beard { None,Full,Long,Moustache,Handlebar,Chops,Stubble }
    public enum Wear { Shirt,Vest,Sack,Frock,Tunic,Dress }
    public enum Throat { Open,Bandana,Bow,Ribbon,Lace,Clerical,Buttoned }

    // What one person looks like. Everybody, the rancher included, is made from the same parts.
    public sealed class Look
    {
        public int skin=0xdf9d72,hair=0x5a3524,eyes=0x4a3326,shirt=0xe9e0cc,coat=0x6d5a48,pants=0x4a4038,boots=0x5f3a28,cloth=0xa8382c,apron;
        public Hair style; public Beard beard; public Wear wear; public Throat throat; public Townsfolk.Hat hat; public int brim;
        public float girth=1,belly,age; public float grain=1; public bool woman,child,rolled,braces,glasses,chain,star,garters,leather,pinafore,puff,flower,holster,tall,sock,drawers; public int belt=0x8a4f2a;
        public bool dress => wear==Wear.Dress;
    }

    // People, sculpted. The nose points along -Z and the soles stand on the ground.
    // Joints: head at Neck, arms at ArmX and ArmY, elbow and hand below them, legs at LegX and Hip, then knee and ankle.
    public static partial class Figures
    {
        public const float Neck=1.055f,ArmY=.918f,Elbow=-.22f,Hand=-.21f,LegX=.112f,Hip=.581f,Knee=-.25f,Ankle=-.21f;
        public static float ArmX(Look k) => k.child?.215f:k.woman?.222f:.250f+(k.girth-1)*.12f;
        const int Ink=0x33262e,Brass=0xdba845,White=0xf4eee2,Linen=0xeee5d0,Steel=0x9aa0a6;

        static int Dark(int c,float t=.3f) => Mix(c,0x2a1c28,t);
        static int Pale(int c,float t=.2f) => Mix(c,0xfff4e0,t);
        static float Sin(float a) => (float)Math.Sin(a);
        static float Cos(float a) => (float)Math.Cos(a);
        static float Root(float a) => (float)Math.Sqrt(Math.Max(0,a));
        static float Clamp(float v,float low,float high) => Clay.Clamp(v,low,high);
        // A sheet cut for the other side winds the other way round, so turn it to face out.
        static void Outward(Model m,int from,Func<V,V> way) { float sum=0; for(int i=from;i<m.points.Count;i++) sum+=V.Dot(m.normals[i],way(m.points[i])); if(sum<0) for(int i=from;i<m.points.Count;i++) m.normals[i]=-m.normals[i]; }
        static Model New(Look k) { Clay.Grain=k.grain; return new(){round=true}; }

        // ---- Head ----
        // The same cut of clothing is used for individual inventory items
        // and for a dressed figure. Fit it to the skeleton only at assembly.
        public const float Waist=.81f,Shoulder=1.252f,HeadJoint=1.45f,Upper=.37f,Lower=.33f,Reach=.30f,GripY=.276f,HatBand=1.442f-Neck,HatWide=.246f,HatDeep=.260f,HatMiddle=.012f;
        public static float HeadWidth(Look k) => k.child?.61f:.485f;
        public static float HeadHeight(Look k) => k.child?.70f:.602f;
        public static Model Tailor(Model m,float x,float y,float z,float oy=0)
        {
            for(int i=0;i<m.points.Count;i++)
            {
                var p=m.points[i]; var n=m.normals[i];
                m.points[i]=P(x*p.X,y*p.Y+oy,z*p.Z);
                if(n!=V.Zero) m.normals[i]=V.Normalize(P(n.X/x,n.Y/y,n.Z/z));
            }
            // Retain some facets on the broad planes of cloth and leather.
            for(int i=0;i<m.points.Count;i+=3)
            {
                var n=V.Cross(m.points[i+1]-m.points[i],m.points[i+2]-m.points[i]);
                if(n.LengthSquared()<1e-15f) continue;
                n=V.Normalize(n);
                for(int j=i;j<i+3;j++)
                {
                    var a=m.normals[j]; if(a==V.Zero) continue;
                    m.normals[j]=V.Normalize(V.Lerp(a,V.Dot(a,n)<0?-n:n,.46f));
                }
            }
            return m;
        }
        public static Model Coat(Model m) => Tailor(m,1,1.35f,.94f,Waist-Hip*1.35f);
        public static Model SleeveModel(Look k,int s,int part,bool loose=false) =>
            Tailor(Arm(k,s,part,loose),.96f,part==1?Reach/-Elbow:GripY/-Hand,.96f);
        public static Model LegModel(Look k,int s,int part) =>
            part==3?Leg(k,s,part):Tailor(Leg(k,s,part),.97f,part==1?Upper/-Knee:Lower/-Ankle,.97f);
        public static Model SkullModel(Look k,Model m) => Tailor(m,HeadWidth(k),HeadHeight(k),HeadWidth(k)*1.12f);
        // Eye sockets and the bridge of the nose give the face a profile
        // even in the long shadows on the street.
        const float EyeX=.080f,EyeY=1.262f;
        static bool Soft(Look k) => k.woman || k.child;
        static Clay Skull(Look k)
        {
            var c=new Clay(); bool soft=Soft(k);
            c.Egg(0,1.335f,.012f,.228f,.232f,.232f);
            // Full cheeks and one round chin. Men are a little squarer.
            c.Egg(0,1.208f,-.036f,soft?.186f:.190f,soft?.132f:.140f,soft?.184f:.186f,.10f);
            if(!soft) c.Eggs(.070f,1.128f,-.082f,.070f,.050f,.078f,.09f);
            c.Bone(P(0,.860f,.022f),P(0,1.140f,.020f),soft?.109f:.125f,soft?.086f:.106f,.04f);
            float n=k.child?.70f:k.woman?.78f:1;
            c.Bone(P(0,1.319f,-.202f),P(0,1.220f,-.246f),.027f*n,.031f*n,.018f);
            c.Egg(0,1.214f,-.247f,.031f*n,.022f*n,.028f*n,.014f);
            c.Eggs(.075f,1.312f,-.184f,.062f,.025f,.026f,.025f);
            c.Eggs(.022f,1.206f,-.230f,.016f,.014f,.022f,.014f);
            c.Eggs(.234f,1.262f,.004f,.026f,.050f,.036f,.020f);
            c.Eggs(.262f,1.264f,-.014f,.013f,.026f,.018f,-.014f);
            return c;
        }
        // Where the face is at a point seen from the front, so eyes and mouths lie right on it.
        static Func<float,float,float> Front(Look k)
        {
            var bare=Skull(k); return (x,y) => { float near=-.34f,far=-.05f; for(int i=0;i<13;i++) { float mid=(near+far)/2; if(bare.Far(P(x,y,mid))>0) near=mid; else far=mid; } return far; };
        }
        // A round button of color lying on the face.
        static void Button(Model m,Func<float,float,float> front,float x,float y,float rx,float ry,float up,int color,int around=20)
        {
            int from=m.points.Count; m.Sheet(around,4,color,(u,v) => { float a=u*6.28318f,px=x+rx*v*Cos(a),py=y+ry*v*Sin(a); return P(px,py,front(px,py)+.002f-(up+.002f)*Root(1-v*v)); });
            for(int i=from;i<m.points.Count;i++) m.normals[i]=V.Normalize(P((m.points[i].X-x)/rx*.55f+x*2.2f,(m.points[i].Y-y)/ry*.55f+.1f,-1));
        }

        public const float SmileY=1.158f,BrowY=1.307f;
        public static Model Head(Look k,bool animated=false)
        {
            var m=New(k); m.offset=P(0,-Neck,0);
            int blush=Mix(k.skin,0xd8543e,Soft(k)?.13f:.09f),nose=Mix(k.skin,0xc8503c,.20f);
            bool rough=k.beard==Beard.Stubble; Skull(k).Cast(m,k.skin,.0205f,false,p =>
            {
                float x=Math.Abs(p.X);
                if(rough && p.Z<.05f)
                {
                    // Two days without a razor.
                    float line=1.184f+.03f*Clamp((x-.12f)/.07f,0,1),shade=Clamp((line-p.Y)/.055f,0,1)*Clamp((.05f-p.Z)/.09f,0,1);
                    if(shade>0) return Mix(k.skin,k.hair,.45f*shade);
                }
                if(p.Z>-.06f) return k.skin;
                float cheek=1-Root((x-.134f)*(x-.134f)+(p.Y-1.204f)*(p.Y-1.204f)*1.4f)/.064f;
                if(cheek>0) return Mix(k.skin,blush,cheek*cheek*(3-2*cheek));
                return p.Z<-.236f && p.Y<1.25f?nose:k.skin;
            });
            var front=Front(k); float own=RanchLand.Noise(k.shirt%977,k.hair%883,5);
            if(!animated) Expression(k,m,front,false);
            if((own>.67f || k.child) && !rough)
                foreach(int side in new[]{-1,1})
                for(int j=0;j<4;j++)
                {
                    float x=side*(.086f+.016f*j),y=1.211f+.012f*Sin(j*2.4f+side+own);
                    Button(m,front,x,y,.0039f,.0034f,.002f,Mix(k.skin,0x793719,.44f),8);
                }
            if(k.beard is Beard.Full or Beard.Long or Beard.Chops) Whiskers(k).Cast(m,k.hair,.0235f);
            if(k.beard is not (Beard.None or Beard.Stubble)) Moustache(k,k.beard==Beard.Handlebar).Cast(m,Mix(k.hair,0xffffff,.05f),.0110f);
            Locks(k,m);
            if(!animated) Expression(k,m,front,true);
            Eyes(k,m,front);
            if(k.glasses)
            {
                float lens=front(EyeX,EyeY)-.026f,side=lens+.034f;
                foreach(int s in new[]{-1,1})
                {
                    m.Sheet(20,5,Brass,(u,v) => { float a=u*6.283f,b=v*6.283f,x=(.050f+.0042f*Cos(b))*Cos(a); return P(s*EyeX+x,EyeY+(.047f+.0042f*Cos(b))*Sin(a),lens+.0042f*Sin(b)+Math.Max(0,x*s)*.42f); });
                    m.Rod(P(s*(EyeX+.050f),EyeY+.006f,lens+.021f),P(s*.236f,EyeY+.014f,.0f),.0036f,.0036f,Brass,5);
                }
                m.Rod(P(-.032f,EyeY+.004f,lens),P(.032f,EyeY+.004f,lens),.0040f,.0040f,Brass,5);
            }
            return m;
        }

        // Portraits bake in the same marks that move separately on the town rigs.
        public static Model Expression(Look k,bool brows)
        {
            var m=New(k); m.offset=P(0,-(brows?BrowY:SmileY),0);
            Expression(k,m,Front(k),brows);
            return m;
        }

        static void Expression(Look k,Model m,Func<float,float,float> front,bool brows)
        {
            float own=RanchLand.Noise(k.shirt%977,k.hair%883,5);
            if(!brows)
            {
                float wide=(k.child?.040f:k.woman?.038f:.046f)*(.89f+.23f*own);
                float curl=k.child?.010f:.001f+.006f*own,skew=(own-.5f)*.006f;
                int ink=Mix(k.skin,0x4b2420,.76f);
                Line(m,Mix(k.skin,0x822e22,.34f),16,t=>{ float q=t*2-1,x=q*wide,y=SmileY-.006f+curl*q*q;
                    return (P(x,y,front(x,y)-.001f),.008f*Root(1-q*q)); });
                Line(m,ink,18,t => { float q=t*2-1,x=q*wide,y=SmileY+curl*(q*q-.5f)+skew*q;
                    return (P(x,y,front(x,y)-.0018f),.0054f*Root(1-q*q*.8f)); });
                return;
            }
            int brow=Mix(k.hair,Ink,k.age>.5f?.05f:.35f);
            float bold=(k.woman?.0070f:k.child?.0074f:.0118f)*(.85f+.32f*own);
            foreach(int s in new[]{-1,1}) Line(m,brow,14,t =>
            {
                float x=.043f+.081f*t,arch=.009f+.011f*own;
                float y=BrowY+arch*Sin(t*2.86f)-.006f*t+(own-.5f)*(s*.006f+.023f*(t-.5f));
                float r=bold*Root(1-(t*2-1)*(t*2-1)*.62f)*(1.1f-.3f*t);
                return (P(s*x,y,front(x,y)-r*.42f),r);
            },1.15f);
        }

        // A line drawn from side to side with a soft brush. At gives the middle and the radius along the way.
        static void Line(Model m,int color,int along,Func<float,(V p,float r)> at,float tall=1) => m.Sheet(6,along,color,(u,v) => { var o=at(v); float a=u*6.28318f; return o.p+P(0,o.r*tall*Sin(a),o.r*Cos(a)); });

        static void Eyes(Look k,Model m,Func<float,float,float> front)
        {
            float w=.033f*Big(k),h=.013f*Big(k); int dark=Mix(0x1d1418,k.eyes,.16f);
            foreach(int s in new[]{-1,1})
            {
                float cx=s*EyeX;
                Button(m,front,cx,EyeY,w,h,.005f,Mix(k.skin,0xe5d4bb,.84f));
                Button(m,front,cx,EyeY,.014f,h,.0085f,Dark(k.eyes,.32f));
                Button(m,front,cx,EyeY,.0075f,.010f,.0105f,dark,12);
                Button(m,front,cx+.004f,EyeY+.004f,.0035f,.0032f,.0118f,0xdecda9,8);
                Line(m,dark,14,t=>{float q=t*2-1,x=cx+q*w*1.14f,y=EyeY+h*(1-q*q)+.002f*q*s;
                    return (P(x,y,front(x,y)-.007f),.0039f*(1-.3f*q*q));});
                Line(m,Mix(k.skin,0x50281c,.32f+k.age*.21f),12,t=>{float q=t*2-1,x=cx+q*w,y=EyeY-h*(1-q*q)-.003f;
                    return (P(x,y,front(x,y)-.002f),.003f*(1-.6f*q*q));});
            }
        }
        static float Big(Look k) => k.child?1.16f:k.woman?1.08f:1;
        // Closed eyes, drawn over the open ones to blink or sleep.
        public static Model Lids(Look k)
        {
            var m=New(k); m.offset=P(0,-Neck,0); var front=Front(k); float w=.031f*Big(k),h=.019f*Big(k);
            foreach(int s in new[]{-1,1})
            {
                int from=m.points.Count; Button(m,front,s*EyeX,EyeY,w*1.5f,h*1.3f,.0170f,k.skin);
                // Lit like the cheek around it, so nothing shows but the lash line.
                for(int i=from;i<m.points.Count;i++) { float x=m.points[i].X,y=m.points[i].Y; m.normals[i]=V.Normalize(P(front(x+.012f,y)-front(x-.012f,y),front(x,y+.012f)-front(x,y-.012f),-.024f)); }
                Line(m,Mix(k.skin,0x3a1c1c,.86f),10,t => { float q=t*2-1,x=EyeX+q*w*1.25f,y=EyeY-.006f+q*q*.010f; return (P(s*x,y,front(x,y)-.0175f),.0056f*Root(1-q*q*.7f)); });
            }
            return m;
        }

        static Clay Whiskers(Look k)
        {
            var c=new Clay(); float n=k.beard==Beard.Stubble?0:1;
            if(k.beard==Beard.Chops)
            {
                c.Bones(P(.214f,1.300f,-.045f),P(.168f,1.140f,-.120f),.026f,.050f).Bones(P(.168f,1.140f,-.120f),P(.110f,1.110f,-.165f),.046f,.028f,.03f);
                return c;
            }
            c.Egg(0,1.176f,-.052f,.176f+.012f*n,.118f+.018f*n,.166f+.018f*n);
            c.Egg(0,1.094f,-.142f,.076f+.014f*n,.050f+.014f*n,.058f+.016f*n,.06f);
            if(n>0) c.Bones(P(.216f,1.300f,-.030f),P(.196f,1.190f,-.050f),.018f,.036f,.03f);
            if(k.beard==Beard.Long) for(int i=-2;i<=2;i++) c.Bone(P(i*.050f,1.08f,-.150f+Math.Abs(i)*.018f),P(i*.034f,.935f+Math.Abs(i)*.026f,-.205f+Math.Abs(i)*.012f),.050f,.020f,.022f);
            else if(n>0) for(int i=-2;i<=2;i++) c.Bone(P(i*.048f,1.09f,-.150f+Math.Abs(i)*.020f),P(i*.036f,1.030f+Math.Abs(i)*.018f,-.172f+Math.Abs(i)*.016f),.040f,.020f,.022f);
            // Leave the cheeks and the back of the neck clean.
            c.Egg(0,1.312f,-.190f,.178f,.110f,.150f,-.03f);
            c.Slice(P(0,0,.045f),P(0,-.35f,1),.02f);
            return c;
        }
        static Clay Moustache(Look k,bool curled)
        {
            var c=new Clay(); c.Bones(P(.012f,1.192f,-.246f),P(.052f,1.180f,-.234f),.016f,.0155f,.012f);
            if(curled) c.Bones(P(.052f,1.180f,-.234f),P(.092f,1.176f,-.212f),.0155f,.009f,.012f).Bones(P(.092f,1.176f,-.212f),P(.110f,1.202f,-.204f),.0095f,.0082f,.008f);
            else c.Bones(P(.052f,1.180f,-.234f),P(.086f,1.148f,-.206f),.0155f,.0095f,.012f);
            return c;
        }

        // A cap of hair with the face and ears cut out of it, then combed into locks.
        static Clay Cap(Look k,float thick,float nape)
        {
            var c=new Clay(); c.Egg(0,1.345f,.022f,.230f+thick,.236f+thick,.232f+thick);
            if(nape>0) c.Egg(0,1.215f,.105f,.168f+thick*.6f,.080f+nape,.118f+thick,.06f);
            return c;
        }
        static Clay Trim(Clay c,float line=0,float side=0)
        {
            c.Egg(0,1.250f-line,-.255f,.186f-side,.206f,.190f,-.03f);
            c.Eggs(.262f,1.248f,-.022f,.070f,.066f,.052f,-.018f);
            return c;
        }
        // Strands combed straight back over the head and tapering into the nape, shallow enough to read as hair.
        static void Comb(Clay c,float size,float front,float r)
        {
            for(int i=-5;i<=5;i++) for(int j=0;j<6;j++)
            {
                V Along(float t) { float side=i*.215f+.02f*Sin(i*2.3f),over=front+t*(2.35f-front); return P(size*Sin(side),1.345f+size*Cos(side)*Cos(over),.022f+size*Cos(side)*Sin(over)); }
                float Thick(float t) => r*(1-.45f*t*t); c.Bone(Along(j/6f),Along((j+1)/6f),Thick(j/6f),Thick((j+1)/6f),.028f);
            }
        }
        static void Locks(Look k,Model m)
        {
            int c=k.hair; const float cell=.0225f; var h=new Clay();
            // Clumps that sweep from a side parting across the brow.
            void Fringe(Clay q,float lift)
            {
                for(int i=0;i<6;i++)
                {
                    float t=i/5f,x=.13f-.30f*t; q.Bone(P(.070f-.030f*t,1.560f+lift,-.070f),P(x,1.448f+lift*.6f-.050f*(t-.35f)*(t-.35f)*4,-.206f+Math.Abs(x)*Math.Abs(x)*1.9f),.046f,.020f,.020f);
                }
            }
            switch(k.style)
            {
                case Hair.Short:
                    h=Cap(k,.012f,.010f); Comb(h,.236f,-.55f,.030f); h=Trim(h); h.Bones(P(.222f,1.320f,-.052f),P(.216f,1.236f,-.058f),.024f,.012f,.02f); Fringe(h,0);
                    for(int i=-3;i<=3;i++) h.Bone(P(i*.052f,1.330f,.232f-i*i*.009f),P(i*.048f,1.180f,.196f-i*i*.007f),.034f,.017f,.020f); break;
                case Hair.Shaggy:
                    h=Cap(k,.018f,.030f); Comb(h,.240f,-.55f,.032f); h=Trim(h); h.Bones(P(.226f,1.330f,-.046f),P(.216f,1.222f,-.062f),.026f,.011f,.02f); Fringe(h,.004f);
                    for(int i=-3;i<=3;i++) { h.Bone(P(i*.060f,1.400f,.232f-i*i*.0105f),P(i*.066f,1.240f,.250f-i*i*.0115f),.036f,.040f,.008f); h.Bone(P(i*.066f,1.240f,.250f-i*i*.0115f),P(i*.058f+(i%2)*.012f,1.104f+Math.Abs(i%3)*.020f+(Math.Abs(i)==3?.070f:0),.196f-i*i*.0070f),.040f,.012f,.008f); }; break;
                case Hair.Slick:
                    h=Trim(Cap(k,.012f,.004f),-.014f); h.Bones(P(.220f,1.320f,-.052f),P(.214f,1.226f,-.058f),.020f,.012f,.02f);
                    Comb(h,.236f,-1.0f,.034f); break;
                case Hair.Curly:
                    h=Trim(Cap(k,.012f,.004f)); h.Bones(P(.222f,1.320f,-.052f),P(.214f,1.240f,-.058f),.022f,.014f,.02f);
                    for(int i=0;i<46;i++) { float up=1-(i+.5f)*1.32f/46,a=i*2.39996f,r=Root(1-up*up); V n=P(r*Cos(a),up,r*Sin(a)); if(n.Z<-.30f && n.Y<.52f || n.Y<-.12f && n.Z<.2f || Math.Abs(n.X)>.82f && n.Y<.05f) continue; V at=P(0,1.345f,.022f)+n*P(.236f,.240f,.240f); h.Egg(at.X,at.Y,at.Z,.043f,.041f,.043f,.012f); } break;
                case Hair.Thin:
                    // Bald on top, combed at the sides.
                    h=Trim(Cap(k,.016f,.008f),.02f); h.Egg(0,1.560f,-.045f,.196f,.175f,.235f,-.03f); h.Bones(P(.222f,1.320f,-.040f),P(.214f,1.236f,-.055f),.022f,.014f,.02f);
                    for(int i=-3;i<=3;i++) h.Bone(P(i*.054f,1.330f,.226f-i*i*.009f),P(i*.050f,1.186f,.194f-i*i*.007f),.032f,.017f,.020f); break;
                default:
                    // Long hair, parted in the middle and drawn back.
                    h=Cap(k,.014f,.004f); Comb(h,.238f,-.50f,.030f); h=Trim(h,-.006f);
                    foreach(int s in new[]{-1,1})
                    {
                        for(int i=0;i<4;i++) h.Bone(P(s*.014f,1.572f-i*.004f,-.105f+i*.05f),P(s*(.196f+i*.012f),1.412f-i*.030f,-.128f+i*.062f),.036f,.032f,.014f);
                        h.Bone(P(s*.214f,1.400f,-.090f),P(s*.236f,1.315f,.030f),.030f,.030f,.02f);
                        if(k.style!=Hair.Braids) h.Bone(P(s*.225f,1.330f,-.058f),P(s*.226f,1.240f,-.064f),.013f,.006f,.012f);
                    }
                    void Knot(float y,float z,float r)
                    {
                        // A coil pinned at the back.
                        var b=new Clay(); for(int i=0;i<13;i++) { float a=i*.483f,w=.46f+.10f*Sin(i*2.1f); b.Bone(P(Cos(a)*r*w,y+Sin(a)*r*w,z+.010f*Sin(i*1.7f)),P(Cos(a+.7f)*r*.62f,y+Sin(a+.7f)*r*.62f,z+.004f),r*.40f,r*.36f,.008f); }
                        b.Egg(0,y,z,r*.62f,r*.62f,r*.60f,.01f); b.Cast(m,Mix(c,0xffffff,.03f),.0220f);
                    }
                    if(k.style==Hair.Bun) Knot(1.520f,.205f,.112f);
                    if(k.style==Hair.LowBun) Knot(1.255f,.262f,.108f);
                    if(k.style==Hair.Updo)
                    {
                        Knot(1.600f,.105f,.128f); var u=new Clay(); for(int i=0;i<7;i++) { float a=-1.2f+i*.4f; u.Egg(.120f*Sin(a),1.605f+.018f*Cos(a*2),-.052f-.036f*Cos(a),.044f,.040f,.042f,.012f); }
                        foreach(int s in new[]{-1,1}) for(int i=0;i<4;i++) u.Egg(s*(.226f+.010f*(i%2)),1.300f-i*.040f,-.078f+.010f*(i%2),.017f,.024f,.017f,.010f);
                        u.Cast(m,c,.0175f);
                    }
                    if(k.style==Hair.Braids)
                        foreach(int s in new[]{-1,1}) { Plait(m,c,P(s*.205f,1.250f,-.010f),P(s*.140f,.905f,-.195f),.038f,7); m.Ball(s*.140f,.910f,-.196f,.030f,.022f,.030f,k.cloth); foreach(int t in new[]{-1,1}) new Clay().Egg(s*.140f+t*.030f,.910f,-.206f,.028f,.020f,.012f).Cast(m,k.cloth,.012f); }
                    if(k.style==Hair.Braid) { Plait(m,c,P(0,1.240f,.225f),P(0,.740f,.205f),.050f,9); m.Ball(0,.735f,.205f,.030f,.022f,.030f,k.cloth); }
                    break;
            }
            h.Cast(m,c,cell);
        }
        static void Plait(Model m,int color,V a,V b,float r,int turns)
        {
            var c=new Clay(); V side=V.Normalize(V.Cross(b-a,P(0,0,1)));
            for(int i=0;i<turns;i++) { float t=i/(float)turns,size=r*(1-.38f*t); V at=a+(b-a)*t; at+=side*(i%2==0?1:-1)*size*.30f; V next=a+(b-a)*(t+1f/turns); c.Bone(at,next,size*.92f,size*.62f,.007f); }
            c.Cast(m,color,.0195f);
            m.Ball(b.X,b.Y-.035f,b.Z,r*.42f,r*.95f,r*.42f,color);
        }

        // ---- Hats ----
        public static Model Hat(Look k)
        {
            var m=New(k); m.offset=P(0,-Neck,0); int c=k.brim,band=Mix(c,Ink,.62f);
            // A brim is one thin sheet folded over its own edge. Lift says how high it stands at each angle, 0 in front.
            void Brim(float y,float inner,float outer,float deep,float thick,int color,Func<float,float> lift,int around=40)
            {
                m.Sheet(around,12,color,(u,v) =>
                {
                    float a=u*6.28318f,t=v<.42f?v/.42f:v>.58f?(1-v)/.42f:1,e=v<.42f?thick:v>.58f?-thick:thick*(.5f-v)/.08f;
                    float w=inner+(outer-inner)*t,d=(inner*1.05f)+(deep-inner*1.05f)*t; return P(w*Sin(a),y+lift(a)*t*t+e*.5f,-d*Cos(a)+.012f);
                });
            }
            void Band(float y,float tall,float w,float d,int color,float z=.012f) => m.Sheet(30,4,color,(u,v) => { float a=u*6.28318f,o=.006f*Sin(v*3.1416f); return P((w+o)*Sin(a),y+tall*v,z-(d+o)*Cos(a)); });
            switch(k.hat)
            {
                case Townsfolk.Hat.Rancher: case Townsfolk.Hat.Star:
                {
                    // Felt, with the brim rolled up at the sides, a pinched front and a crease along the crown.
                    Brim(1.442f,.222f,.388f,.400f,.016f,Dark(c,.07f),a => { float s=Math.Abs(Sin(a)); return .098f*s*s*s-.030f*Math.Abs(Cos(a)); });
                    new Clay().Form(new[]{(1.432f,.012f,.246f,.260f),(1.500f,.014f,.240f,.254f),(1.590f,.018f,.220f,.240f),(1.668f,.022f,.198f,.222f),(1.722f,.026f,.150f,.182f)})
                        .Bone(P(0,1.775f,-.180f),P(0,1.748f,.190f),.058f,.050f,-.045f).Eggs(.182f,1.690f,-.150f,.066f,.078f,.082f,-.055f).Cast(m,c,.023f);
                    Band(1.452f,.040f,.247f,.261f,band); m.Box(-.238f,1.474f,-.060f,.014f,.036f,.040f,Brass,0,-16);
                    if(k.hat==Townsfolk.Hat.Star) Star(m,0,1.545f,-.244f,.030f);
                    break;
                }
                case Townsfolk.Hat.Flat:
                    if(k.child) { new Clay().Egg(0,1.505f,.014f,.278f,.150f,.280f).Egg(0,1.470f,-.215f,.155f,.022f,.100f,.03f).Slice(P(0,1.440f,0),P(0,-1,0),.015f).Cast(m,c,.022f); m.Ball(0,1.655f,.014f,.018f,.012f,.018f,Dark(c)); Band(1.440f,.024f,.250f,.256f,Dark(c,.22f)); break; }
                    Brim(1.446f,.222f,k.woman?.350f:.362f,k.woman?.352f:.362f,.015f,Dark(c,.07f),a => .012f-.010f*Cos(a));
                    new Clay().Form(new[]{(1.436f,.012f,.250f,.264f),(1.560f,.012f,.250f,.264f),(1.662f,.012f,.240f,.254f)}).Egg(0,1.680f,.012f,.180f,.018f,.190f,-.02f).Cast(m,c,.024f); Band(1.454f,.044f,.253f,.267f,k.woman?k.cloth:band);
                    if(k.woman) { m.Ball(.205f,1.500f,-.165f,.042f,.036f,.036f,Pale(k.cloth,.35f)); m.Ball(.236f,1.474f,-.120f,.032f,.028f,.030f,k.cloth); }
                    break;
                case Townsfolk.Hat.Bowler:
                    Brim(1.446f,.222f,.318f,.328f,.017f,Dark(c,.05f),a => .042f*Sin(a)*Sin(a)-.006f);
                    new Clay().Form(new[]{(1.436f,.012f,.246f,.260f),(1.500f,.012f,.244f,.257f)}).Egg(0,1.505f,.012f,.242f,.170f,.255f,.02f).Slice(P(0,1.436f,0),P(0,-1,0)).Cast(m,c,.024f); Band(1.454f,.044f,.248f,.262f,band); break;
                case Townsfolk.Hat.Tall:
                    Brim(1.446f,.222f,.322f,.330f,.016f,c,a => .050f*Sin(a)*Sin(a)-.008f);
                    new Clay().Form(new[]{(1.436f,.012f,.244f,.258f),(1.560f,.014f,.228f,.240f),(1.700f,.016f,.230f,.242f),(1.815f,.018f,.246f,.258f)}).Cast(m,c,.026f); Band(1.454f,.066f,.243f,.257f,Mix(c,0x8a6a6a,.42f)); break;
                case Townsfolk.Hat.Straw:
                    Brim(1.452f,.215f,.430f,.432f,.018f,c,a => -.040f+.008f*Sin(a*5)); for(int i=0;i<3;i++) { float r=.28f+i*.050f; m.Sheet(36,3,Dark(c,.16f),(u,v) => { float a=u*6.28318f,t=(r-.215f)/(.430f-.215f),b=v*6.28318f; return P(r*Sin(a),1.4605f+(-.040f+.008f*Sin(a*5))*t*t+.0035f*Sin(b),.012f-(r+.012f)*Cos(a)+.0035f*Cos(b)); }); }
                    new Clay().Form(new[]{(1.440f,.012f,.246f,.258f),(1.510f,.012f,.234f,.246f),(1.590f,.014f,.186f,.198f),(1.622f,.014f,.120f,.130f)}).Cast(m,Pale(c,.12f),.024f); Band(1.456f,.036f,.245f,.258f,k.cloth); break;
                case Townsfolk.Hat.Bonnet:
                {
                    // A soft cap gathered at the back, and a stiff brim that frames the face.
                    new Clay().Egg(0,1.368f,.046f,.302f,.292f,.292f).Egg(0,1.250f,-.260f,.205f,.250f,.250f,-.03f).Slice(P(0,1.130f,0),P(0,-1,.35f),.03f).Cast(m,c,.026f);
                    m.Sheet(26,8,Pale(c,.16f),(u,v) => { float a=(u-.5f)*4.05f,t=v<.45f?v/.45f:v>.55f?(1-v)/.45f:1,e=v<.45f?.007f:v>.55f?-.007f:.007f*(.5f-v)/.05f,r=.286f+.062f*t+e,frill=.006f*Sin(u*60)*t; return P((r+frill)*Sin(a)*.98f,1.345f+(r+frill)*Cos(a),-.085f-.155f*t*(.72f+.28f*Cos(a))); });
                    Band2(m,k.cloth,1.12f); foreach(int s in new[]{-1,1}) { m.Rod(P(s*.232f,1.230f,-.085f),P(s*.055f,1.040f,-.176f),.010f,.010f,k.cloth,7); new Clay().Egg(s*.042f,1.030f,-.186f,.040f,.024f,.016f).Cast(m,k.cloth,.013f); m.Rod(P(s*.012f,1.024f,-.190f),P(s*.040f,.945f,-.196f),.011f,.014f,k.cloth,7); }
                    m.Ball(0,1.030f,-.192f,.015f,.017f,.015f,Dark(k.cloth,.2f)); break;
                }
                case Townsfolk.Hat.Cap:
                    new Clay().Form(new[]{(1.436f,.012f,.246f,.258f),(1.520f,.012f,.250f,.262f),(1.600f,.010f,.270f,.282f),(1.640f,.008f,.256f,.268f)}).Cast(m,c,.024f); Band(1.444f,.048f,.249f,.261f,0x201c24);
                    m.Sheet(20,8,0x201c24,(u,v) => { float a=(u-.5f)*2.3f,t=v<.45f?v/.45f:v>.55f?(1-v)/.45f:1,e=v<.45f?.005f:v>.55f?-.005f:.005f*(.5f-v)/.05f; return P((.244f+.060f*t)*Sin(a),1.452f-.034f*t+e,-(.250f+.098f*t*Cos(a))*Cos(a)+.012f); });
                    m.Ball(0,1.540f,-.266f,.036f,.028f,.012f,Brass); for(int i=-1;i<=1;i+=2) m.Ball(i*.216f,1.468f,-.140f,.010f,.010f,.010f,Brass); break;
            }
            return m;
        }
        static void Band2(Model m,int color,float s) => m.Sheet(24,4,color,(u,v) => { float a=(u-.5f)*4.0f,o=.005f*Sin(v*3.1416f); return P((.270f*s+o)*Sin(a),1.350f+(.266f*s+o)*Cos(a),-.085f+.034f*v); });
        static void Star(Model m,float x,float y,float z,float r)
        {
            for(int i=0;i<10;i++) { float a=i*.62832f,b=a+.62832f,ra=i%2==0?r:r*.44f,rb=i%2==0?r*.44f:r; V p=P(x+ra*Sin(a),y+ra*Cos(a),z),q=P(x+rb*Sin(b),y+rb*Cos(b),z); m.Skin(P(x,y,z-.010f),p,q,-V.UnitZ,V.Normalize(P(Sin(a),Cos(a),-1.4f)),V.Normalize(P(Sin(b),Cos(b),-1.4f)),0xe4b955); }
            for(int i=0;i<5;i++) { float a=i*1.25664f; m.Ball(x+r*Sin(a),y+r*Cos(a),z-.001f,r*.17f,r*.17f,r*.17f,0xe4b955); }
        }

        // ---- Trunk ----
        // The bare shape of a chest under a shirt. Every layer of clothing is cut from the same shape, a little further out.
        static (float y,float z,float w,float d)[] Ribs(Look k)
        {
            float g=k.girth;
            return k.woman
                ? new[]{(.560f,.004f,.192f*g,.158f*g),(.640f,.004f,.158f*g,.126f*g),(.690f,.002f,.154f*g,.122f*g),(.800f,-.012f,.182f*g,.146f*g),(.890f,-.006f,.180f*g,.132f*g),(.955f,.006f,.140f,.104f),(1.005f,.014f,.088f,.082f),(1.030f,.016f,.082f,.080f)}
                : new[]{(.560f,0f,.194f*g,.150f*g),(.640f,0f,.188f*g,.145f*g),(.710f,-.004f,.192f*g,.146f*g),(.810f,-.010f,.212f*g,.158f*g),(.900f,-.004f,.212f*g,.146f*g),(.960f,.006f,.172f,.114f),(1.005f,.014f,.096f,.088f),(1.030f,.016f,.088f,.084f)};
        }
        static Clay Trunk(Look k)
        {
            var c=new Clay().Form(Ribs(k),0,2.3f); float x=ArmX(k);
            c.Eggs(x-.030f,.916f,.002f,k.woman?.060f:.078f,k.woman?.056f:.068f,k.woman?.064f:.078f,.085f);
            if(k.woman && !k.child) c.Eggs(.070f,.822f,-.090f,.070f,.062f,.064f,.05f);
            if(k.belly>0) c.Egg(0,.700f,-.055f-.045f*k.belly,.150f+.030f*k.belly,.120f,.110f+.020f*k.belly,.08f);
            return c;
        }
        // Cloth laid over the trunk. Cut gives the angle round the body, 0 in front, and the height for every u and v.
        // The edges turn under, so it reads as a piece of cloth and not a change of paint.
        static void Wrap(Model m,Clay trunk,int color,float grow,int across,int along,Func<float,float,(float a,float y)> cut,bool closed=false)
        {
            int start=m.points.Count; m.Sheet(across,along,color,(u,v) =>
            {
            float hem=closed?Math.Min(v,1-v):Math.Min(Math.Min(u,1-u)*across,Math.Min(v,1-v)*along)/Math.Min(across,along); u=closed?u:Clamp(u,0,1); var (a,y)=cut(u,Clamp(v,0,1));
            float over=grow*Root(Math.Min(1,hem*(closed?along:Math.Min(across,along))*1.0f))-.003f*(hem<=0?1:0); V way=P(Sin(a),0,-Cos(a)),from=P(0,y,.004f); float near=0,far=.40f;
            for(int i=0;i<15;i++) { float mid=(near+far)/2; if(trunk.Far(from+way*mid)<over) near=mid; else far=mid; } return from+way*far;
            });
            Outward(m,start,q => P(q.X,0,q.Z));
        }
        // The same, cut flat and pressed on from the front, or from behind.
        static void Press(Model m,Clay trunk,int color,float grow,int across,int along,Func<float,float,(float x,float y)> cut,bool behind=false)
        {
            int start=m.points.Count; m.Sheet(across,along,color,(u,v) =>
            {
            u=Clamp(u,0,1); v=Clamp(v,0,1); float hem=Math.Min(Math.Min(u,1-u)*across,Math.Min(v,1-v)*along); var (x,y)=cut(u,v); float over=grow*Root(Math.Min(1,hem))-(hem<=0?.003f:0); return P(x,y,behind?Rear(trunk,x,y,over):Front(trunk,x,y,over));
            });
            Outward(m,start,q => P(0,0,behind?1:-1));
        }
        // A band that goes up over the shoulder, from the front to the back.
        static void Strap(Model m,Clay trunk,int color,float grow,float from,float to,int across=3)
        {
            int start=m.points.Count; m.Sheet(across,12,color,(u,v) =>
            {
                float a=Lerp(-.12f,3.26f,v),near=0,far=.30f,over=grow*Root(Math.Min(1,Math.Min(u,1-u)*across))-(u<=0 || u>=1?.003f:0); V at=P(Lerp(from,to,Clamp(u,0,1)),.900f,.006f),way=P(0,Sin(a),-Cos(a));
                for(int i=0;i<15;i++) { float mid=(near+far)/2; if(trunk.Far(at+way*mid)<over) near=mid; else far=mid; } return at+way*far;
            });
            Outward(m,start,q => q-P(0,.90f,0));
        }
        // How far forward the chest comes, for buttons and badges.
        static float Front(Clay trunk,float x,float y,float grow=0) { float near=-.36f,far=-.02f; for(int i=0;i<16;i++) { float mid=(near+far)/2; if(trunk.Far(P(x,y,mid))>grow) near=mid; else far=mid; } return far; }
        static float Rear(Clay trunk,float x,float y,float grow=0) { float near=.36f,far=.02f; for(int i=0;i<16;i++) { float mid=(near+far)/2; if(trunk.Far(P(x,y,mid))>grow) near=mid; else far=mid; } return far; }
        static float Max(params float[] v) { float m=v[0]; foreach(float f in v) if(f>m) m=f; return m; }
        static float Lerp(float a,float b,float t) => a+(b-a)*t;

        public static Model Body(Look k)
        {
            var m=New(k); var trunk=Trunk(k); float x=ArmX(k); bool coat=k.wear is Wear.Sack or Wear.Frock;
            int main=k.dress || k.wear==Wear.Tunic?k.coat:k.shirt;
            Trunk(k).Slice(P(0,.585f,0),P(0,-1,0)).Cast(m,main,.026f,false,coat?p => p.Z<.02f && Math.Abs(p.X)<Math.Max(0,p.Y-.73f)*.38f?main:k.coat:(Func<V,int>)null);
            if(k.dress) Gown(k,m,trunk);
            else
            {
                new Clay().Form(new[]{(.475f,.004f,.110f,.100f),(.520f,.004f,.180f*k.girth,.142f*k.girth),(.575f,.002f,.198f*k.girth,.154f*k.girth),(.622f,0f,.194f*k.girth,.151f*k.girth)}).Eggs(LegX,.545f,.004f,.100f,.080f,.106f,.04f).Cast(m,k.pants,.026f);
                if(k.wear!=Wear.Tunic && !coat) { if(!k.drawers) Belt(k,m,trunk); if(k.holster) GunBelt(k,m,0); }
            }
            void Buttons(float from,float to,int n,int color,float grow,float at=0,float r=.0085f) { for(int i=0;i<n;i++) { float y=from+(to-from)*i/Math.Max(1,n-1); m.Ball(at,y,Front(trunk,at,y,grow)-.002f,r,r,.006f,color); } }
            if(!k.dress && k.wear!=Wear.Tunic)
            {
                // The placket down the front of the shirt.
                Press(m,trunk,Dark(k.shirt,.10f),.006f,4,12,(u,v) => (Lerp(-.021f,.021f,u),Lerp(.610f,.985f,v))); Buttons(.700f,.945f,5,Mix(k.shirt,White,.6f),.007f);
            }
            if(k.wear==Wear.Tunic)
            {
                // Fastened on one side with knotted loops.
                m.Sheet(34,5,k.coat,(u,v) => { float a=u*6.28318f,y=.625f-.150f*v,r=1+.10f*v; return P(.208f*k.girth*r*Sin(a),y,.002f-.166f*k.girth*r*Cos(a)); });
                for(int i=0;i<4;i++) { float y=.690f+i*.080f,z=Front(trunk,.030f,y,.014f); m.Rod(P(-.002f,y,Front(trunk,-.002f,y,.014f)),P(.060f,y,Front(trunk,.060f,y,.014f)),.0060f,.0060f,Dark(k.coat,.45f),6); m.Ball(.030f,y,z-.003f,.0095f,.0095f,.0085f,Dark(k.coat,.45f)); }
            }
            if(k.braces && k.wear==Wear.Shirt)
            {
                // Straps over the shoulders that cross behind.
                int strap=k.leather?0x6b4632:Dark(k.pants,.35f);
                foreach(int s in new[]{-1,1})
                {
                    Press(m,trunk,strap,.008f,3,14,(u,v) => (s*(.112f+.012f*v)+Lerp(-.0165f,.0165f,u),Lerp(.630f,.930f,v)));
                    Press(m,trunk,strap,.008f,3,14,(u,v) => (s*.124f*Math.Min(1,v*1.25f)+Lerp(-.0165f,.0165f,u),Lerp(.630f,.930f,v)),true);
                    Strap(m,trunk,strap,.008f,s*.1075f,s*.1405f);
                }
                foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) { float a=t<0?.112f:.0f; if(t>0 && s>0) continue; m.Box(s*a,.645f,t<0?Front(trunk,s*a,.645f,.010f):Rear(trunk,0,.645f,.010f),.030f,.026f,.010f,Brass); }
            }
            // One side of a vest or a coat, from the opening in front round to the middle of the back.
            void Side(int s,int color,float grow,float low,float hem,float point,float hole,float lap)
            {
                Wrap(m,trunk,color,grow,34,16,(u,v) =>
                {
                    float a=u*3.20f,shoulder=1-Clamp(Math.Abs(a-1.46f)/.62f,0,1),top=.980f-hole*Root(1-(1-shoulder)*(1-shoulder)),y=Lerp(hem-point*Math.Max(0,1-Math.Abs(a-.30f)/.24f),top,v);
                    // The front edge runs straight up to the top button, then opens in a V.
                    float open=y<low?-lap:(y-low)*.46f,edge=(float)Math.Atan2(open,.150f); return (s*Math.Max(a,edge+(a<.75f?(a/.75f)*(.75f-edge)-0:a-edge)),y);
                });
            }
            if(k.wear==Wear.Vest || coat)
            {
                int vest=k.wear==Wear.Vest?k.coat:Mix(k.cloth,k.coat,.35f);
                // Two fronts, a back and the sides under the arms, with the armholes cut away.
                float hem=k.wear==Wear.Vest?.634f:.600f,g=k.girth; float Hole(float y) => (.176f-.036f*Sin(Clamp((y-.815f)/.165f,0,1)*2.6f))*Math.Min(1.05f,.5f+.5f*g);
                foreach(int s in new[]{-1,1})
                {
                    Press(m,trunk,vest,.013f,12,20,(u,v) => { float y=Lerp(hem,.984f,v),open=y<.745f?(s>0?-.002f:-.012f):(y-.745f)*.40f,x=Lerp(open,Hole(y),u); return (s*x,y-.030f*(1-v)*(1-v)*Math.Max(0,1-Math.Abs(x-.050f)/.050f)); });
                    Wrap(m,trunk,vest,.009f,8,12,(u,v) => (s*Lerp(.86f,2.30f,u),Lerp(hem,.838f-.040f*Sin(u*3.1416f),v)));
                }
                Press(m,trunk,vest,.013f,22,20,(u,v) => { float y=Lerp(hem,.984f,v); return (Lerp(-1,1,u)*Hole(y),y); },true);
                if(k.wear==Wear.Vest) foreach(int s in new[]{-1,1}) Strap(m,trunk,vest,.013f,s*.088f,s*Hole(.955f),6);
                if(k.apron==0) Buttons(.655f,.735f,4,Brass,.014f,.004f,.0080f);
                if(k.wear==Wear.Vest)
                {
                    // The back has a strap to take it in, and the front two small pockets.
                    Press(m,trunk,Dark(vest,.35f),.018f,16,3,(u,v) => (Lerp(-.135f,.135f,u),Lerp(.694f,.716f,v)),true); m.Box(0,.705f,Rear(trunk,0,.705f,.020f),.036f,.036f,.010f,Brass);
                    foreach(int s in new[]{-1,1}) Press(m,trunk,Dark(vest,.30f),.018f,8,3,(u,v) => (s*Lerp(.066f,.140f,u),Lerp(.700f,.716f,v)+.008f*u));
                }
                if(k.chain && k.apron==0) m.Sheet(14,4,Brass,(u,v) => { float cx=-.095f+.108f*u,cy=.712f-.030f*Sin(u*3.1416f),b=v*6.283f; return P(cx,cy+.0048f*Sin(b),Front(trunk,cx,cy,.018f)+.0048f*Cos(b)); });
            }
            if(coat)
            {
                const float low=.725f;
                foreach(int s in new[]{-1,1}) Side(s,k.coat,.024f,low,.625f,0,0,s>0?-.010f:.030f);
                // The skirts of the coat are apart, in Skirt.
                foreach(int s in new[]{-1,1})
                {
                    // Lapels fold back along the opening, and pockets sit low.
                    Press(m,trunk,Mix(k.coat,Ink,.20f),.034f,5,14,(u,v) => { float y=Lerp(low+.01f,.965f,v),at=(y-low)*.46f,wide=.056f*Clamp((y-low)/.10f,0,1)*(y>.885f && y<.903f?.60f:1); return (s*(at-.004f+wide*u),y); });
                }
                m.Ball(.012f,.715f,Front(trunk,.012f,.715f,.030f)-.002f,.0115f,.0115f,.007f,k.hat==Townsfolk.Hat.Cap?Brass:Ink);
                if(k.hat==Townsfolk.Hat.Cap) for(int i=0;i<3;i++) foreach(int s in new[]{-1,1}) m.Ball(s*(.052f+i*.014f),.680f+i*.062f,Front(trunk,s*(.052f+i*.014f),.680f+i*.062f,.030f)-.002f,.0105f,.0105f,.007f,Brass);
                foreach(int s in new[]{-1,1}) if(k.wear==Wear.Frock) m.Ball(s*.040f,.640f,.202f*k.girth,.0115f,.0115f,.008f,Ink);
            }
            Collar(k,m,trunk,main);
            // A coat has a collar of its own that rolls over at the neck.
            if(coat) m.Sheet(26,8,Mix(k.coat,Ink,.20f),(u,v) => { float a=.62f+(6.28318f-1.24f)*u,t=v<.45f?v/.45f:v>.55f?(1-v)/.45f:1,e=v<.45f?.009f:v>.55f?-.006f:.002f; return P((.150f-.036f*t+e)*Sin(a),.948f+.056f*t+.010f*(1-Cos(a)),.018f-(.132f-.020f*t+e)*Cos(a)); });
            if(k.apron!=0 && !k.dress)
            {
                int c=k.apron; Press(m,trunk,c,.020f,12,12,(u,v) => (Lerp(-1,1,u)*(.112f+.045f*(1-v)*(1-v)),Lerp(.632f,.905f,v)));
                m.Sheet(34,4,Dark(c,.22f),(u,v) => { float a=u*6.28318f,o=.006f*Sin(v*3.1416f); return P((.214f*k.girth+o)*Sin(a),.624f+.028f*v,.002f-(.178f*k.girth+.050f*k.belly*Math.Max(0,Cos(a))+o)*Cos(a)); });
                foreach(int s in new[]{-1,1}) { new Clay().Egg(s*.030f,.640f,.194f*k.girth,.036f,.022f,.013f).Cast(m,Dark(c,.16f),.014f); m.Rod(P(s*.008f,.632f,.192f*k.girth),P(s*.030f,.520f,.204f*k.girth),.010f,.014f,Dark(c,.16f),7); Press(m,trunk,Dark(c,.16f),.018f,3,6,(u,v) => (s*(.098f-.014f*v)+Lerp(-.012f,.012f,u),Lerp(.888f,.978f,v))); }
            }
            if(coat && k.holster) { GunBelt(k,m,.034f); m.Box(0,.571f,-.150f*k.girth-.062f,.060f,.044f,.012f,Brass); }
            if(k.star) Star(m,-.098f,.862f,Front(trunk,-.098f,.862f,coat?.034f:k.wear==Wear.Vest?.018f:.006f)-.004f,.034f);
            return m;
        }

        static void Belt(Look k,Model m,Clay trunk)
        {
            float g=k.girth,b=k.belly; int hide=Mix(k.boots,0x7a4526,.35f);
            void Ring(float y,float tall,float grow,int color,float tilt=0) => m.Sheet(36,6,color,(u,v) =>
            {
                float a=u*6.28318f,o=.009f*Sin(v*3.1416f)+grow; return P((.194f*g+o)*Sin(a),y+tall*v+tilt*Sin(a),.001f-((.150f*g+o)+.030f*b*Math.Max(0,Cos(a)))*Cos(a));
            });
            Ring(.592f,.040f,.004f,hide); float front=-.150f*g-.030f*b-.018f;
            new Clay().Slab(0,.612f,front,.062f,.046f,.014f,.006f).Slab(0,.612f,front-.004f,.036f,.022f,.030f,.004f,-.003f).Cast(m,Brass,.0095f); m.Rod(P(-.004f,.612f,front-.004f),P(.024f,.612f,front-.006f),.0042f,.0036f,Brass,6);
            if(k.wear!=Wear.Vest) foreach(int s in new[]{-1,1}) { m.Box(s*.108f*g,.612f,-.132f*g-.012f,.015f,.052f,.012f,Dark(k.pants,.15f),0,s*-33); m.Box(s*.100f*g,.612f,.140f*g+.010f,.015f,.052f,.012f,Dark(k.pants,.15f),0,s*30); }
        }
        // Slung low on the right, with loops of cartridges behind. Out is how far it stands off, over a coat.
        static float HolsterX(Look k) => -.226f*k.girth-(k.wear is Wear.Sack or Wear.Frock?.030f:0);
        static void GunBelt(Look k,Model m,float out_)
        {
            float g=k.girth; int tan=k.belt;
            void Ring(float y,float tall,float grow,int color,float tilt=0) => m.Sheet(36,6,color,(u,v) =>
            {
                float a=u*6.28318f,o=.009f*Sin(v*3.1416f)+grow+out_; return P((.194f*g+o)*Sin(a),y+tall*v+tilt*Sin(a),.001f-(.150f*g+o)*Cos(a));
            });
            Ring(.553f,.036f,.018f,tan,.020f);
            for(int i=0;i<9;i++) { float a=2.28f+i*.20f; m.Rod(P((.194f*g+.030f+out_)*Sin(a),.558f+.020f*Sin(a),.001f-(.150f*g+.030f+out_)*Cos(a)),P((.194f*g+.030f+out_)*Sin(a),.590f+.020f*Sin(a),.001f-(.150f*g+.030f+out_)*Cos(a)),.0072f,.0072f,Brass,6); }
            float hx=HolsterX(k); new Clay().Form(new[]{(.350f,-.034f,.027f,.032f),(.420f,-.026f,.032f,.042f),(.500f,-.012f,.037f,.055f),(.578f,.004f,.041f,.070f)},0,2.6f).Egg(0,.598f,-.004f,.024f,.052f,.046f,-.012f).Cast(Shift(m,hx),tan,.0155f); m.offset=default;
            m.Box(hx-.003f,.515f,-.010f,.086f,.018f,.122f,Dark(tan,.35f)); m.Ball(hx-.046f,.515f,-.008f,.006f,.010f,.010f,Brass);
        }
        static Model Shift(Model m,float x) { m.offset=P(x,0,0); return m; }

        // The butt of the revolver, standing out of the holster while it is put away.
        public static Model Grip(Look k)
        {
            var m=New(k); const int walnut=0x5a3322; float x=HolsterX(k);
            new Clay().Bone(P(x,.590f,-.010f),P(x,.632f,.010f),.019f,.0165f).Bone(P(x,.632f,.010f),P(x,.664f,.052f),.0185f,.0225f,.01f).Cast(m,walnut,.0125f);
            new Clay().Slab(x,.606f,-.020f,.030f,.050f,.052f,.008f).Cast(m,Steel,.0125f); m.Rod(P(x,.634f,-.014f),P(x,.658f,-.004f),.0065f,.0050f,Steel,7); m.Ball(x-.019f,.640f,.024f,.004f,.006f,.006f,Brass);
            return m;
        }

        static void Collar(Look k,Model m,Clay trunk,int main)
        {
            // A band that stands round the neck, open at the front by gap.
            void Stand(float y,float tall,float w,int color,float gap,float lean=.012f) => m.Sheet(26,8,color,(u,v) =>
            {
                float a=gap+(6.28318f-2*gap)*u,t=v<.45f?v/.45f:v>.55f?(1-v)/.45f:1,e=v<.45f?.005f:v>.55f?-.004f:0; return P((w+lean*(1-t)+e)*Sin(a),y+tall*t+.014f*(1-Cos(a)),.018f-(w+lean*(1-t)+e)*Cos(a));
            });
            void Wings(int color) { foreach(int s in new[]{-1,1}) Press(m,trunk,color,.015f,6,6,(u,v) => (s*(.006f+.080f*u),Lerp(.992f-.010f*u,.905f+.052f*u*u+.012f*(1-u),v))); }
            int dark=Dark(k.cloth,.28f);
            switch(k.throat)
            {
                case Throat.Bandana:
                    // Folded round the neck, knotted behind, with the point hanging over the chest.
                    new Clay().Form(new[]{(.962f,.012f,.128f,.116f),(.992f,.014f,.128f,.120f),(1.020f,.016f,.116f,.110f),(1.044f,.018f,.098f,.096f)},0,2,(a,y) => .0050f*Sin(a*5+y*70)+.003f*Sin(a*11)).Cast(m,k.cloth,.0185f);
                    float lift=k.wear==Wear.Shirt?.020f:.030f;
                    Press(m,trunk,k.cloth,lift,16,12,(u,v) => { float t=1-v,x=Lerp(-1,1,u)*(.006f+.140f*t); return (x,.842f+.140f*t+.006f*Sin(u*16)*t); });
                    foreach(int s in new[]{-1,1})
                    {
                        Press(m,trunk,Pale(k.cloth,.50f),lift+.0035f,3,12,(u,v) => (s*(.004f+.110f*v+.0075f*u),.868f+.115f*v));
                        new Clay().Bone(P(s*.010f,.985f,.142f),P(s*.044f,.905f,.160f),.017f,.023f,.01f).Bone(P(s*.044f,.905f,.160f),P(s*.050f,.880f,.162f),.021f,.007f,.01f).Cast(m,k.cloth,.0185f);
                    }
                    m.Ball(0,.992f,.146f,.027f,.024f,.022f,dark); break;
                case Throat.Bow:
                    Stand(.985f,.045f,.090f,White,.26f); Wings(White); { float z=Front(trunk,0,.985f,.014f)-.006f; foreach(int s in new[]{-1,1}) new Clay().Egg(s*.036f,.982f,z,.034f,.023f,.013f).Egg(s*.064f,.982f,z,.010f,.026f,.010f,.012f).Cast(m,k.cloth,.0115f); m.Ball(0,.982f,z-.005f,.013f,.015f,.012f,dark); } break;
                case Throat.Ribbon:
                    Stand(.985f,.045f,.090f,White,.26f); Wings(White); { float z=Front(trunk,0,.975f,.014f); m.Ball(0,.976f,z-.006f,.018f,.016f,.014f,dark); foreach(int s in new[]{-1,1}) new Clay().Bone(P(s*.006f,.968f,z-.004f),P(s*.020f,.860f,Front(trunk,s*.020f,.860f,.012f)),.012f,.017f).Cast(m,k.cloth,.0125f); } break;
                case Throat.Clerical: Stand(.985f,.050f,.092f,Dark(k.coat,.2f),.18f); m.Box(0,1.005f,-.082f,.050f,.034f,.012f,White); break;
                case Throat.Buttoned: Stand(.985f,.044f,.092f,k.dress || k.wear==Wear.Tunic?Dark(main,.18f):main,.05f); if(!k.dress && k.wear!=Wear.Tunic) Wings(Dark(main,.08f)); break;
                case Throat.Lace:
                    m.Sheet(40,5,Linen,(u,v) => { float a=u*6.28318f,r=.088f+.050f*v+.004f*Sin(a*18)*v; return P(r*Sin(a)*1.06f,1.030f-.058f*v*v-.012f*v,.016f-r*Cos(a)); }); Stand(1.000f,.040f,.088f,Linen,.0f,.004f);
                    { float z=-.108f; m.Ball(0,.995f,z,.017f,.021f,.011f,Brass); m.Ball(0,.995f,z-.007f,.010f,.013f,.008f,Mix(k.cloth,White,.25f)); } break;
                default: Stand(.985f,.040f,.092f,main,.42f); Wings(Dark(main,.08f)); break;
            }
        }

        static void Gown(Look k,Model m,Clay trunk)
        {
            float g=k.girth; int trim=Dark(k.coat,.34f);
            m.Sheet(34,5,k.pinafore || k.apron!=0?Dark(k.apron,.14f):trim,(u,v) => { float a=u*6.28318f,o=.008f*Sin(v*3.1416f)+.006f; return P((.158f*g+o)*Sin(a),.632f+.038f*v,.004f-(.126f*g+o)*Cos(a)); });
            if(k.wear==Wear.Dress && k.apron==0)
            {
                Press(m,trunk,trim,.007f,3,12,(u,v) => (Lerp(-.016f,.016f,u),Lerp(.665f,.988f,v)));
                for(int i=0;i<6;i++) { float y=.690f+i*.052f; m.Ball(0,y,Front(trunk,0,y,.008f)-.002f,.0085f,.0085f,.006f,Brass); }
            }
            else
            {
                int c=k.apron;
                Press(m,trunk,c,.013f,12,12,(u,v) => (Lerp(-1,1,u)*(.092f+.020f*v),Lerp(.655f,.905f,v)));
                foreach(int s in new[]{-1,1})
                {
                    Press(m,trunk,c,.012f,3,6,(u,v) => (s*(.098f+.004f*v)+Lerp(-.017f,.017f,u),Lerp(.880f,.930f,v)));
                    Press(m,trunk,c,.012f,3,14,(u,v) => (s*Lerp(.012f,.104f,Math.Min(1,v*1.1f))+Lerp(-.017f,.017f,u),Lerp(.665f,.930f,v)),true);
                    Strap(m,trunk,c,.012f,s*.087f,s*.121f);
                    // The bow behind.
                    float z=.006f+.126f*g; new Clay().Egg(s*.050f,.662f,z+.022f,.050f,.032f,.018f).Egg(s*.055f,.662f,z+.030f,.026f,.014f,.014f,-.008f).Cast(m,c,.0150f);
                }
                m.Ball(0,.660f,.006f+.126f*g+.026f,.020f,.022f,.016f,Dark(c,.10f));
            }
            if(k.flower) { var f=new Clay(); for(int i=0;i<5;i++) { float a=i*1.2566f; f.Egg(.108f+.019f*Sin(a),.905f+.019f*Cos(a),Front(trunk,.108f,.905f)-.012f,.015f,.015f,.009f,.004f); } f.Cast(m,Pale(k.cloth,.3f),.010f); m.Ball(.108f,.905f,Front(trunk,.108f,.905f)-.019f,.009f,.009f,.007f,Brass); }
        }

        // What hangs from the waist: a dress, the tails of a coat, an apron. Put away when somebody sits down.
        public static Model Skirt(Look k)
        {
            var m=New(k); float g=k.girth;
            if(k.dress)
            {
                int trim=Dark(k.coat,.34f); float hem=k.child?.215f:.109f,out_=k.child?.300f:.395f;
                // Pleats start flat at the waist and deepen toward the hem. The back is gathered fuller.
                V Fold(float a,float v,float grow)
                {
                    float y=.655f-(.655f-hem)*v,ease=1-(1-v)*(1-v)*(1-.35f*v),w=.160f*g+(out_-.160f*g)*(.55f*ease+.45f*v),back=Math.Max(0,-Cos(a));
                    float pleat=1+(.010f+.040f*v)*Math.Min(1,v*5)*Sin(a*13+.6f*Sin(a*3)); w=w*pleat+grow;
                    return P(w*Sin(a),y,.006f-(w*.97f)*Cos(a)+(k.child?.02f:.062f)*back*Sin(Math.Min(1,v*1.7f)*1.5708f));
                }
                m.Sheet(78,12,k.coat,(u,v) => Fold(u*6.28318f,v,0));
                m.Sheet(78,3,trim,(u,v) => Fold(u*6.28318f,.895f+.052f*v,.0045f)); m.Sheet(78,2,trim,(u,v) => Fold(u*6.28318f,.850f+.016f*v,.0045f));
                if(!k.child) m.Sheet(78,2,Linen,(u,v) => { V p=Fold(u*6.28318f,1,-.006f); return P(p.X,hem-.024f*v,p.Z); });
                if(k.apron==0) return m;
                int c=k.apron;
                m.Sheet(26,10,c,(u,v) => Fold((u-.5f)*2.15f,.02f+(k.pinafore?.80f:.70f)*v,.012f)); m.Sheet(26,2,Dark(c,.10f),(u,v) => Fold((u-.5f)*2.15f,(k.pinafore?.765f:.665f)+.055f*v,.015f));
                foreach(int s in new[]{-1,1})
                    m.Sheet(4,8,c,(u,v) => { V p=Fold(3.14159f-s*(.10f+.10f*v+(u-.5f)*(.10f+.05f*v)),.44f*v,.014f); return p; });
                return m;
            }
            if(k.wear is Wear.Sack or Wear.Frock)
            {
                float hang=k.wear==Wear.Frock?.260f:.455f,fall=k.wear==Wear.Frock?.012f:.004f;
                m.Sheet(36,14,k.coat,(u,v) =>
                {
                    float t=v<.48f?v/.48f:v>.52f?(1-v)/.48f:1,e=v<.48f?.007f:v>.52f?-.007f:.007f*(.5f-v)/.02f,gap=.20f+.30f*t,a=gap+(6.28318f-2*gap)*u,y=.640f-(.640f-hang)*t,flare=1+.24f*t*(k.wear==Wear.Frock?1.25f:.55f);
                    float r=1+fall*4*t*Sin(a*7),w=(.214f*k.girth*flare+e)*r,d=(.180f*k.girth*flare+.040f*k.belly*(1-t)+e)*r; return P(w*Sin(a),y,.004f-d*Cos(a));
                });
                foreach(int s in new[]{-1,1})
                    m.Box(s*.150f*k.girth,.560f,-.166f*k.girth,.085f,.022f,.014f,Mix(k.coat,Ink,.25f),0,-s*34);
            }
            if(k.apron!=0)
            {
                int c=k.apron;
                m.Sheet(16,10,c,(u,v) => { float a=(u-.5f)*2.35f,y=.640f-.285f*v,r=1+.10f*v+.012f*v*Sin(u*19); return P(.226f*k.girth*r*Sin(a),y,.004f-(.186f*k.girth+.050f*k.belly*(1-v))*r*Cos(a)); });
                m.Sheet(10,4,Dark(c,.14f),(u,v) => { float a=(u-.5f)*1.0f,y=.520f-.080f*v,r=1.05f; return P(.226f*k.girth*r*Sin(a),y,.004f-(.194f*k.girth+.03f*k.belly)*r*Cos(a)); });
            }
            return m;
        }

        // ---- Arms ----
        static int Sleeve(Look k) => k.dress || k.wear is Wear.Sack or Wear.Frock or Wear.Tunic?k.coat:k.shirt;
        // part 1 hangs from the shoulder, 2 from the elbow. 0 is both in one piece.
        public static Model Arm(Look k,int side,int part=0,bool relaxed=false)
        {
            var m=New(k); int c=Sleeve(k); bool thick=k.wear is Wear.Sack or Wear.Frock; float big=(k.woman?.86f:1)*(thick?1.10f:1)*(1+(k.girth-1)*.5f);
            if(part!=2)
            {
                var a=new Clay().Bone(P(0,0,0),P(0,-.215f,0),.074f*big,.065f*big); if(k.puff) a.Egg(0,-.030f,0,.100f,.092f,.096f,.03f);
                else a.Egg(side*.010f,-.150f,.018f,.060f*big,.030f,.062f*big,.03f).Egg(-side*.012f,-.190f,-.020f,.055f*big,.022f,.055f*big,.02f);
                a.Cast(m,c,.0225f);
                if(k.garters) m.Sheet(20,4,Dark(k.cloth,.15f),(u,v) => { float t=u*6.28318f,o=.075f*big+.006f*Sin(v*3.1416f); return P(o*Sin(t),-.128f+.022f*v,.004f+o*Cos(t)); });
            }
            if(part==1) return m;
            int first=m.points.Count;
            void Cuff(float y,float tall,float r,int color) => m.Sheet(18,6,color,(u,v) => { float t=u*6.28318f,w=v<.4f?v/.4f:v>.6f?(1-v)/.4f:1; return P((r-.012f+.012f*Math.Min(1,w*3))*Sin(t),y+tall*(v<.4f?0:v>.6f?1:(v-.4f)/.2f),(r-.012f+.012f*Math.Min(1,w*3))*Cos(t)); });
            if(k.rolled)
            {
                new Clay().Bone(P(0,0,0),P(0,-.045f,0),.066f*big,.066f*big).Cast(m,c,.0225f); Cuff(-.076f,.032f,.073f*big,Pale(c,.18f));
                new Clay().Bone(P(0,-.050f,0),P(0,-.105f,0),.050f*big,.052f*big).Bone(P(0,-.105f,0),P(0,-.180f,0),.052f*big,.036f*big,.02f).Cast(m,k.skin,.0215f);
            }
            else
            {
                new Clay().Bone(P(0,0,0),P(0,-.135f,0),.066f*big,.057f*big).Egg(side*.012f,-.030f,.012f,.060f*big,.022f,.060f*big,.02f).Cast(m,c,.0225f);
                if(thick) { Cuff(-.160f,.030f,.063f*big,Mix(c,Ink,.18f)); Cuff(-.174f,.026f,.050f*big,White); }
                else { Cuff(-.168f,.038f,.061f*big,k.dress?Linen:Pale(c,.16f)); m.Ball(side*.061f*big,-.150f,.0f,.006f,.008f,.008f,k.dress?Brass:White); }
                m.Rod(P(0,-.150f,0),P(0,-.190f,0),.036f*big,.034f*big,k.skin,8);
            }
            HandShape(m,k.skin,side,k.woman||k.child?.90f:1,relaxed);
            if(part==0) for(int i=first;i<m.points.Count;i++) m.points[i]+=P(0,Elbow,0);
            return m;
        }
        // Half closed, as a hand hangs. A tool lies along Z through the middle of it.
        static void HandShape(Model m,int skin,int side,float s,bool relaxed)
        {
            V At(float x,float y,float z) => P(side*x*s,Hand+y*s,z*s);
            var h=new Clay(); h.Bone(At(.006f,.050f,.002f),At(.022f,.010f,.004f),.034f*s,.036f*s); h.Bone(At(.024f,.006f,-.020f),At(.024f,.004f,.026f),.032f*s,.030f*s,.02f);
            for(int i=0;i<4;i++)
            {
                float z=-.034f+i*.0235f,r=(i==3?.0125f:i==0?.0145f:.0152f)*s,low=i==3?-.040f:i==1?-.052f:-.047f;
                if(relaxed)
                {
                    var knuckle=At(.029f,low+.009f,z);
                    h.Bone(At(.036f,-.006f,z),knuckle,r*1.08f,r,.010f).Bone(knuckle,At(.008f-i*.003f,low-.022f,z*1.13f),r,r*.84f,.005f);
                    continue;
                }
                h.Bone(At(.036f,-.006f,z),At(.032f,low+.006f,z),r*1.08f,r,.010f).Bone(At(.032f,low+.006f,z),At(.004f,low-.004f,z-.002f),r,r*.96f,.005f).Bone(At(.004f,low-.004f,z-.002f),At(-.016f,low+.018f,z-.003f),r*.96f,r*.84f,.005f);
            }
            h.Bone(At(.014f,.030f,-.028f),At(-.004f,.006f,-.052f),.0185f*s,.0160f*s,.016f).Bone(At(-.004f,.006f,-.052f),At(-.016f,-.020f,-.048f),.0160f*s,.0125f*s,.006f);
            h.Cast(m,skin,.0118f);
        }

        // ---- Legs ----
        // part 1 is the thigh, 2 from the knee down to the ankle, 3 the foot. 0 is the whole leg and 4 is 2 and 3 together.
        public static Model Leg(Look k,int side,int part=0)
        {
            var m=New(k); int c=k.dress?Mix(k.coat,Ink,.55f):k.pants; float g=(k.woman?.92f:1)*(1+(k.girth-1)*.5f); bool tucked=k.hat is Townsfolk.Hat.Rancher or Townsfolk.Hat.Star && !k.dress && !k.sock || k.tall;
            void Drop(int from,float y) { for(int i=from;i<m.points.Count;i++) m.points[i]+=P(0,y,0); }
            if(k.dress && part is 0 or 1) new Clay().Bone(P(0,-.080f,0),P(0,-.245f,0),.064f,.070f).Cast(m,c,.030f);
            else if(part is 0 or 1) new Clay().Bone(P(0,.010f,.002f),P(0,-.245f,0),.101f*g,.078f*g).Egg(0,-.232f,-.014f,.070f*g,.028f,.070f*g,.03f).Cast(m,c,.026f);
            if(part==1) return m;
            int first=m.points.Count;
            if(part!=3)
            {
                if(tucked)
                {
                    // Trousers bag over the top of tall boots.
                    new Clay().Bone(P(0,0,0),P(0,-.050f,.002f),.077f*g,.072f*g).Egg(0,-.034f,.004f,.083f*g,.026f,.085f*g,.03f).Cast(m,c,.025f);
                    m.Sheet(26,10,k.boots,(u,v) => { float a=u*6.28318f,top=-.050f+.022f*Cos(a*2),t=v<.8f?v/.8f:1,y=-.235f+(top+.235f)*t,r=.062f+.031f*t*t-.004f*Sin(t*9); if(v>.8f) { r-=.030f*(v-.8f)/.2f; y-=.006f*(v-.8f)/.2f; } return P(r*Sin(a),y,.006f+(r*1.06f)*Cos(a)); });
                    m.Sheet(22,3,Pale(k.boots,.30f),(u,v) => { float a=u*6.28318f,y=-.098f+.018f*Cos(a*2)+.007f*v; return P(.0830f*Sin(a),y,.006f+.0880f*Cos(a)); });
                }
                else
                {
                    new Clay().Bone(P(0,0,0),P(0,-.120f,.004f),.078f*g,.074f*g).Cast(m,c,.026f);
                    m.Sheet(24,7,c,(u,v) => { float a=u*6.28318f,t=v<.85f?v/.85f:1,r=(.074f+.010f*t)*g-(v>.85f?(v-.85f)*.12f:0); return P(r*Sin(a),-.100f-.125f*t+.010f*Cos(a)*t,.004f+r*1.08f*Cos(a)); });
                    m.Sheet(24,3,Dark(c,.12f),(u,v) => { float a=u*6.28318f,r=.0845f*g; return P(r*Sin(a),-.216f+.004f*v+.010f*Cos(a),.004f+r*1.08f*Cos(a)); });
                }
            }
            if(part==2) return m;
            int foot=m.points.Count;
            if(k.sock) Sock(m,k.boots); else Boot(m,k.boots,tucked,k.tall); if(part!=3) Drop(foot,Ankle);
            if(part==0) Drop(first,Knee);
            return m;
        }
        static void Sock(Model m,int color)
        {
            new Clay().Bone(P(0,.050f,.008f),P(0,-.050f,.014f),.056f,.050f).Bone(P(0,-.066f,.030f),P(0,-.070f,-.060f),.044f,.044f,.045f).Bone(P(0,-.070f,-.060f),P(0,-.078f,-.128f),.044f,.034f,.030f).Slice(P(0,-.108f,0),P(0,-1,0),.010f).Cast(m,color,.0205f);
            m.Sheet(20,3,Dark(color,.25f),(u,v) => { float a=u*6.28318f; return P(.062f*Sin(a),.030f+.012f*v,.008f+.062f*Cos(a)); });
        }
        static void Boot(Model m,int color,bool riding,bool spur)
        {
            const float ground=-.110f; float toe=riding?.034f:.042f;
            new Clay().Bone(P(0,.050f,.008f),P(0,-.040f,.014f),.060f,.054f).Bone(P(0,-.050f,.030f),P(0,-.062f,-.060f),.050f,.050f,.045f).Bone(P(0,-.062f,-.060f),P(0,-.076f,-.150f),.050f,toe,.030f)
                .Slice(P(0,ground+.018f,0),P(0,-1,0),.010f).Cast(m,color,.0205f);
            // Sole and stacked heel.
            V Print(float a,float grow)
            {
                // The outline of a sole: narrow at the toe, wide at the ball, waisted in front of the heel.
                float t=(1+Cos(a))/2,z=Lerp(.082f+grow,-.190f-grow,t),w=(.043f*Root(1-(float)Math.Pow(2*t-1,8))*(1+.36f*(float)Math.Exp(-(t-.66f)*(t-.66f)*14)-.16f*(float)Math.Exp(-(t-.34f)*(t-.34f)*60))+grow)*(t>.8f?1-(t-.8f)*(riding?1.35f:.9f):1);
                return P(Math.Sign(Sin(a))*w*Math.Min(1,Math.Abs(Sin(a))*3.2f),0,z);
            }
            m.Sheet(32,6,Dark(color,.62f),(u,v) => { V p=Print(u*6.28318f,v<.2f?-.012f:.004f); float y=v<.2f?0:v<.4f?.001f:v<.8f?.017f*(v-.4f)/.4f:.017f; if(v<.001f || v>.999f) p=P(0,0,-.055f); return P(p.X,ground+.004f+y+(p.Z>-.03f && v<.5f?.008f:0),p.Z); });
            new Clay().Form(new[]{(ground,.044f,.038f,.036f),(ground+.026f,.042f,.043f,.041f)},0,2.8f).Cast(m,Dark(color,.70f),.0150f);
            if(!spur) return;
            m.Sheet(16,4,Steel,(u,v) => { float a=(u-.5f)*3.6f,b=v*6.283f; return P((.061f+.0045f*Cos(b))*Sin(a),-.050f+.0045f*Sin(b),.022f+(.064f+.0045f*Cos(b))*Cos(a)); });
            m.Rod(P(0,-.050f,.084f),P(0,-.046f,.122f),.0065f,.0052f,Steel,7); for(int i=0;i<8;i++) { float a=i*.7854f; m.Rod(P(0,-.046f,.126f),P(0,-.046f+.021f*Sin(a),.126f+.021f*Cos(a)),.0046f,.0015f,Brass,7); }
            m.Box(0,-.034f,-.034f,.112f,.016f,.012f,Dark(color,.35f),-30);
        }
        // Both legs with the knees bent, for chairs and benches.
        public static Model Seated(Look k)
        {
            var m=New(k); float g=k.girth;
            if(k.dress)
            {
                // The skirt lies over the lap and falls from the knees.
                m.Sheet(44,16,k.coat,(u,v) =>
                {
                    float a=u*6.28318f,t=v,front=Math.Max(0,Cos(a)),lap=Math.Min(1,t/.42f),fall=Clamp((t-.42f)/.58f,0,1),pleat=1+.030f*fall*Sin(a*13);
                    float w=(.165f+.085f*lap+.045f*fall)*g*pleat,z=.02f-(.140f+(.300f*lap+.055f*fall)*front)*Cos(a),y=.655f-.115f*lap-(front>.02f?(.430f*fall)*Math.Min(1,front*2.4f):.05f*fall); if(Cos(a)<0) z=.02f-(.150f+.05f*lap)*Cos(a); return P(w*Sin(a),y,z);
                });
                m.Sheet(44,3,Dark(k.coat,.34f),(u,v) => { float a=(u-.5f)*2.9f,front=Math.Max(0,Cos(a)),w=.297f*g*(1+.03f*Sin(a*13)); return P(w*Sin(a),.140f+.028f*v+(1-Math.Min(1,front*2.4f))*.38f,.02f-(.140f+.357f*front)*Cos(a)-.004f); });
            }
            else
            {
                new Clay().Bones(P(.105f,.550f,.030f),P(.122f,.545f,-.330f),.102f*g,.084f*g).Bones(P(.122f,.545f,-.330f),P(.128f,.230f,-.360f),.084f*g,.074f*g,.03f).Egg(0,.560f,.010f,.185f*g,.088f,.135f*g,.05f).Cast(m,k.pants,.027f);
                foreach(int s in new[]{-1,1}) m.Sheet(20,4,k.pants,(u,v) => { float a=u*6.28318f,r=(.072f+.012f*v)*g; return P(s*.128f+r*Sin(a),.260f-.105f*v,-.360f+r*1.06f*Cos(a)); });
            }
            foreach(int s in new[]{-1,1}) { int from=m.points.Count; Boot(m,k.boots,false,false); for(int i=from;i<m.points.Count;i++) m.points[i]+=P(s*.128f,.112f,-.372f); }
            return m;
        }

        // Down to the waist, without the arms, for portraits.
        public static Model Bust(Look k,bool sleeves=true)
        {
            var m=Coat(Body(k)); Join(m,SkullModel(k,Head(k)),0,HeadJoint,0);
            if(sleeves) foreach(int s in new[]{-1,1}) Join(m,SleeveModel(k,s,1),s*ArmX(k),Shoulder,s*.09f);
            if(k.hat!=Townsfolk.Hat.None) Join(m,SkullModel(k,Hat(k)),0,HeadJoint,0);
            return m;
        }
        // Everything in one piece, standing, for pictures.
        public static Model Whole(Look k)
        {
            var m=Bust(k,false); Join(m,Coat(Skirt(k)),0,0,0);
            foreach(int s in new[]{-1,1})
            {
                Join(m,SleeveModel(k,s,1),s*ArmX(k),Shoulder,s*.09f);
                Join(m,SleeveModel(k,s,2),s*(ArmX(k)+.027f),Shoulder-Reach,s*.09f);
                Join(m,LegModel(k,s,1),s*LegX,Waist,0);
                Join(m,LegModel(k,s,2),s*LegX,Waist-Upper,0);
                Join(m,LegModel(k,s,3),s*LegX,Waist-Upper-Lower,0);
            }
            return m;
        }
        static void Join(Model m,Model part,float x,float y,float roll)
        {
            float c=Cos(roll),s=Sin(roll);
            for(int i=0;i<part.points.Count;i++) { V v=part.points[i],n=part.normals[i]; m.points.Add(P(v.X*c-v.Y*s+x,v.X*s+v.Y*c+y,v.Z)); m.normals.Add(P(n.X*c-n.Y*s,n.X*s+n.Y*c,n.Z)); }
            m.colors.AddRange(part.colors); m.surface.AddRange(part.surface); m.part.AddRange(part.part);
        }

        public static readonly Look Gus=new()
        {
            skin=0xd8955f,hair=0xe6e0d4,eyes=0x4a7390,shirt=0xa9553c,coat=0x8a5a3a,pants=0x5a4a3c,cloth=0x7a6a3c,age=1,
            style=Hair.Shaggy,beard=Beard.Long,wear=Wear.Shirt,braces=true,leather=true,rolled=true,hat=Townsfolk.Hat.Rancher,brim=0x8a6a48
        };

        // ---- The rancher ----
        public static readonly Look Rancher=new()
        {
            skin=0xd8955f,hair=0x4a2c20,eyes=0x3f6a5a,shirt=0x586969,coat=0x634332,pants=0x384a68,boots=0x7c4428,cloth=0x923f2f,
            style=Hair.Shaggy,beard=Beard.Stubble,wear=Wear.Vest,throat=Throat.Bandana,hat=Townsfolk.Hat.Rancher,brim=0x966b44,holster=true,tall=true
        };
    }
}
