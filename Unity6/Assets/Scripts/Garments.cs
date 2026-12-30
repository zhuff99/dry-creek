using System;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Clothes on their own, for the pack, the tailor and the ground. Cut from the same shapes people wear.
    public static partial class Figures
    {
        public static Model Garment(Tool item)
        {
            var g=DryCreek.Garment.Of(item); const int nothing=0x010203; Model m;
            var k=new Look{shirt=0xe9e0cc,pants=nothing,boots=0x7c4428,wear=Wear.Shirt};
            switch(g.slot)
            {
                case Worn.Hat: k.hat=g.hat; k.brim=g.color; k.cloth=0x5a4a3c; m=Hat(k); break;
                case Worn.Scarf: k.cloth=g.color; k.throat=Throat.Bandana; m=New(k); Collar(k,m,Trunk(k),k.shirt); break;
                case Worn.Shirt:
                    k.shirt=g.color; m=Keep(Body(k),(p,c)=>p.Y>.641f && Math.Abs(p.X)<.5f); Sleeves(m,k); break;
                case Worn.Vest:
                    k.coat=g.color; k.wear=g.wear; k.cloth=0x5a3a34; if(k.wear==Wear.Vest) { k.shirt=nothing; m=Keep(Body(k),(p,c)=>p.Y>.600f && (c==k.coat || c==Dark(k.coat,.35f) || c==Dark(k.coat,.30f) || c==Brass)); break; }
                    m=Keep(Body(k),(p,c)=>p.Y>.606f && c!=nothing); if(k.wear!=Wear.Vest) { Sleeves(m,k); Join(m,Skirt(k),0,0,0); } break;
                case Worn.Trousers:
                {
                    k.pants=g.color; m=Keep(Body(k),(p,c)=>p.Y<.640f && c!=k.shirt);
                    foreach(int s in new[]{-1,1}) { Join(m,Keep(Leg(k,s,1),(p,c)=>p.Y<.005f),s*LegX,Hip,s*.05f); Join(m,Keep(Leg(k,s,2),(p,c)=>true),s*(LegX+.012f),Hip+Knee,s*.05f); } break;
                }
                case Worn.Boots:
                    k.boots=g.color; k.tall=true; m=New(k); foreach(int s in new[]{-1,1}) Join(m,Keep(Leg(k,s,4),(p,c)=>c!=nothing && p.Y>-.99f),s*.105f,.33f,0); break;
                case Worn.Belt: k.holster=true; k.belt=g.color; m=New(k); GunBelt(k,m,.004f); Join(m,Buckle(g.color),0,0,0); break;
                default: m=Side(); break;
            }
            return Fit(m,item==Tool.Revolver?.62f:g.slot==Worn.Hat?.66f:.60f);
        }
        static void Sleeves(Model m,Look k)
        {
            foreach(int s in new[]{-1,1}) { Join(m,Arm(k,s,1),s*(ArmX(k)-.004f),ArmY,s*.42f); Join(m,Keep(Arm(k,s,2),(p,c)=>p.Y>-.180f && c!=k.skin),s*(ArmX(k)-.004f+.22f*Sin(.42f)),ArmY-.22f*Cos(.42f),s*.34f); }
        }
        static Model Buckle(int hide)
        {
            var m=new Model{round=true}; new Clay().Slab(0,.571f,-.196f,.050f,.040f,.012f,.006f).Slab(0,.571f,-.200f,.028f,.020f,.030f,.004f,-.003f).Cast(m,Brass,.0095f); return m;
        }
        // The revolver lying on its side, muzzle to the left.
        static Model Side()
        {
            var m=new Model(); void Lay(Model part,V at) { for(int i=0;i<part.points.Count;i++) { V p=part.points[i]+at,n=part.normals[i]; m.points.Add(P(p.Z,p.Y,-p.X)); m.normals.Add(P(n.Z,n.Y,-n.X)); } m.colors.AddRange(part.colors); m.surface.AddRange(part.surface); m.part.AddRange(part.part); }
            Lay(Sidearm.Frame(),default); Lay(Sidearm.Drum(),P(0,Sidearm.Bore,Sidearm.DrumZ)); Lay(Sidearm.Hammer(),Sidearm.HammerPin); return m;
        }
        // Only the triangles that pass, judged by their middle and color.
        static Model Keep(Model from,Func<V,int,bool> pass)
        {
            var m=new Model{round=from.round};
            for(int t=0;t<from.colors.Count;t++)
            {
                if(!pass((from.points[t*3]+from.points[t*3+1]+from.points[t*3+2])/3,from.colors[t])) continue;
                for(int i=t*3;i<t*3+3;i++) { m.points.Add(from.points[i]); m.normals.Add(from.normals[i]); }
                m.colors.Add(from.colors[t]); m.surface.Add(from.surface[t]); m.part.Add(from.part[t]);
            }
            return m;
        }
        // Centered, and no larger than this across.
        static Model Fit(Model m,float size)
        {
            V low=P(9,9,9),high=P(-9,-9,-9); foreach(V p in m.points) { low=V.Min(low,p); high=V.Max(high,p); }
            V mid=(low+high)/2,wide=high-low; float s=size/Math.Max(wide.X,Math.Max(wide.Y,wide.Z)); for(int i=0;i<m.points.Count;i++) m.points[i]=(m.points[i]-mid)*s; return m;
        }
    }
}
