using System;
using System.Collections.Generic;

namespace DryCreek
{
    public sealed class PlanInfo
    {
        public readonly string name,note;
        public readonly int w,d,wood,stone,fiber;
        public readonly Tool kit;
        public PlanInfo(string name,string note,int wood=0,int stone=0,int w=1,int d=1,int fiber=0,Tool kit=Tool.None)
        {
            this.name=name; this.note=note; this.wood=wood; this.stone=stone;
            this.w=w; this.d=d; this.fiber=fiber; this.kit=kit;
        }
        public int Width(int turn) => turn%2==0?w:d;
        public int Depth(int turn) => turn%2==0?d:w;
        public string Cost
        {
            get
            {
                if(kit!=Tool.None) return "Workshop kit";
                var parts=new List<string>();
                if(wood>0) parts.Add(wood+" wood");
                if(stone>0) parts.Add(stone+" stone");
                if(fiber>0) parts.Add(fiber+" fiber");
                return parts.Count==0?"Free":string.Join("   ",parts);
            }
        }
    }

    public static class Plans
    {
        static readonly Dictionary<Piece,PlanInfo> catalog=new()
        {
            [Piece.None]=new("",""),
            [Piece.Fence]=new("Rail fence","Drag to join posts into a fence.",2),
            [Piece.Gate]=new("Gate","Ranchers can pass. Livestock stay in.",3),
            [Piece.Lantern]=new("Lantern","Lights the yard at night.",4),
            [Piece.Shed]=new("Field shed","Access the cabin chest in the field.",12,0,2,2),
            [Piece.Barn]=new("Livestock barn","Shelter for three cows and three hens.",18,6,5,4),
            [Piece.Pasture]=new("Pasture","A complete fence with a south gate.",23,0,7,6),
            [Piece.Dairy]=new("Dairy","Churn butter or press cheese from milk.",10,4,3,2),
            [Piece.Mill]=new("Corn mill","Grind ears of corn into cornmeal.",8,4,3,2),
            [Piece.Smokehouse]=new("Smokehouse","Smoke meat over a wood fire.",6,6,3,2),
            [Piece.Cannery]=new("Preserving shed","Jar beans or pickle eggs.",8,3,3,2),
            [Piece.Workshop]=new("Workshop","Craft benches and rose arbors.",8,2,3,2),
            [Piece.Silo]=new("Hay silo","Feeds hungry animals at dawn from stored hay.",8,5,2,2),
            [Piece.Trough]=new("Water trough","Fill with E. Waters animals at dawn.",3,2,2,1),
            [Piece.Dirt]=new("Dirt trail","Drag to lay a walkable trail."),
            [Piece.Gravel]=new("Stone path","Drag to set rounded paving stones.",0,1),
            [Piece.Boards]=new("Boardwalk","Drag to lay cedar planks.",1),
            [Piece.Flowers]=new("Flower bed","Choose a flower color with Paint.",0,0,1,1,1),
            [Piece.Hitch]=new("Hitching post","A timber rail with a loop of rope.",2),
            [Piece.Bench]=new("Garden bench","Craft a bench in the workshop.",kit:Tool.Bench),
            [Piece.Arbor]=new("Rose arbor","Craft a walkable arch in the workshop.",kit:Tool.Arbor),
            [Piece.Cellar]=new("Cheese cellar","Age wheels of cheese overnight.")
        };
        public static PlanInfo Info(Piece k) => catalog.TryGetValue(k,out var info)?info:catalog[Piece.None];
        public static bool Processor(Piece k) => k>=Piece.Dairy && k<=Piece.Workshop || k==Piece.Cellar;
        public static bool Path(Piece k) => k>=Piece.Dirt && k<=Piece.Boards;
        public static bool Walkable(Piece k) => k==Piece.None || Path(k) || k==Piece.Arbor;
        public static bool Brush(Piece k) => Path(k) || k==Piece.Fence || k==Piece.Flowers;
        public static bool Paintable(Piece k) => k!=Piece.None && k!=Piece.Foundation && !Path(k) && k!=Piece.Pasture;
        public static int Width(Plot p) => Info(p.piece).Width(p.turn);
        public static int Depth(Plot p) => Info(p.piece).Depth(p.turn);
    }

    public partial class RanchState
    {
        [NonSerialized] public bool freedom;
        public Plot Anchor(Plot p)
        {
            if(p==null || p.piece!=Piece.Foundation) return p;
            for(int x=p.x-4;x<=p.x;x++)
            for(int z=p.z-4;z<=p.z;z++)
            {
                var a=At(x,z);
                if(a!=null && a.piece!=Piece.Foundation && x+Plans.Width(a)>p.x && z+Plans.Depth(a)>p.z) return a;
            }
            return null;
        }

        public bool ValidFootprint(Plot a)
        {
            for(int x=0;x<Plans.Width(a);x++)
            for(int z=0;z<Plans.Depth(a);z++)
                if((x!=0 || z!=0) && At(a.x+x,a.z+z)?.piece!=Piece.Foundation) return false;
            return true;
        }

        public string SiteError(Piece k,int x,int z,int turn,Plot moving=null)
        {
            if(k<=Piece.None || k==Piece.Foundation || k==Piece.Cellar || k>Piece.Pasture || turn<0 || turn>3) return "Choose a plan";
            if(!freedom && !Own(Tool.Saw)) return "Bring your saw";
            if(moving!=null && (moving.piece!=k || At(moving.x,moving.z)!=moving)) return "Select a building";
            var info=Plans.Info(k);
            if(k==Piece.Pasture && turn!=0) return "Gate faces south";
            if(k==Piece.Barn && moving==null && Barn!=null) return "One barn per ranch";
            for(int dx=0;dx<info.Width(turn);dx++)
            for(int dz=0;dz<info.Depth(turn);dz++)
            {
                var p=At(x+dx,z+dz);
                if(p==null) return "Keep roads and water clear";
                if(p.tilled || p.obstacle!=Obstacle.None) return "Clear the ground first";
                if(Giant(p)!=null) return "Too close to the "+Growth.Of(p.under.obstacle).name.ToLower();
                if(p.piece!=Piece.None && (moving==null || Anchor(p)!=moving)) return "Already occupied";
            }
            if(moving!=null || freedom) return "";
            if(wood<info.wood || stone<info.stone || fiber<info.fiber) return "Needs "+info.Cost;
            if(info.kit!=Tool.None && !Own(info.kit)) return "Craft this in the workshop first";
            if(energy<(k==Piece.Pasture?10:Plans.Path(k)?0:2)) return "Rest before building";
            return "";
        }

        void Footprint(Plot p,Piece fill)
        {
            int w=Plans.Width(p),d=Plans.Depth(p);
            for(int dx=0;dx<w;dx++)
            for(int dz=0;dz<d;dz++)
                if(dx!=0 || dz!=0) At(p.x+dx,p.z+dz).piece=fill;
        }

        public bool PlacePiece(Piece k,int x,int z,int turn,int paint=0,Plot moving=null)
        {
            if(SiteError(k,x,z,turn,moving)!="") return false;
            if(k==Piece.Pasture) return BuildPasture(x+3,z);
            var dest=At(x,z);
            if(moving==null)
            {
                var info=Plans.Info(k);
                if(!freedom)
                {
                    wood-=info.wood; stone-=info.stone; fiber-=info.fiber;
                    if(info.kit!=Tool.None) SetCount(info.kit,Count(info.kit)-1);
                    if(!Plans.Path(k)) Exert(2);
                }
                dest.paint=paint;
            }
            else if(moving!=dest)
            {
                Footprint(moving,Piece.None);
                dest.broken=moving.broken; dest.bundled=moving.bundled; dest.paint=moving.paint;
                dest.stored=moving.stored; dest.output=moving.output; dest.finish=moving.finish; dest.batch=moving.batch;
                ClearPiece(moving);
            }
            else Footprint(dest,Piece.None);
            dest.piece=k; dest.turn=turn; Footprint(dest,Piece.Foundation);
            FindPastures();
            return true;
        }

        static void ClearPiece(Plot p)
        {
            p.piece=Piece.None; p.broken=p.paint=p.turn=p.stored=p.batch=0;
            p.bundled=false; p.output=Tool.None; p.finish=0;
        }
        void RemovePiece(Plot p)
        {
            Footprint(p,Piece.None); ClearPiece(p); FindPastures();
        }

        public string RemovalError(Plot p)
        {
            p=Anchor(p);
            if(!freedom && !Own(Tool.Saw) || p==null || p.piece==Piece.None) return "Choose a structure";
            if(p.piece==Piece.Barn && herd.Count>0) return "Move this barn or sell the livestock first";
            if(p.output!=Tool.None) return "Collect the order before removing this building";
            if(!freedom && p.stored>0 && (p.stored>Capacity-water || !Own(Tool.Water))) return "Make room for trough water in the can";
            return "";
        }

        public bool Dismantle(Plot p)
        {
            if(RemovalError(p)!="") return false;
            p=Anchor(p);
            if(freedom) { RemovePiece(p); return true; }
            var data=Plans.Info(p.piece);
            int lumber=Math.Max(0,data.wood-p.broken-(p.bundled?1:0));
            // Reserve all refunds together. A single free slot cannot hold two different materials.
            var original=bag;
            bag=(Stack[])bag.Clone();
            if(lumber>0 && !Add(Tool.Wood,lumber) || data.stone>0 && !Add(Tool.Stone,data.stone)
                || data.fiber>0 && !Add(Tool.Fiber,data.fiber) || data.kit!=Tool.None && !Add(data.kit,1))
            { bag=original; return false; }
            water+=p.stored;
            RemovePiece(p);
            return true;
        }
    }
}
