using System;
using System.Collections.Generic;

namespace DryCreek
{
    [Serializable]
    public sealed class Livestock
    {
        // Pens 0–2 are cattle stalls. Pens 3–5 have nest boxes.
        public int pen, caredDays, condition=3, affection, ready;
        public string name;
        public bool fed, watered, petted;
        public bool Cow => pen<3;
        public int GrowDays => Cow?3:2;
        public bool Adult => caredDays>=GrowDays;
        public string Kind => Cow?(Adult?"Cow":"Calf"):(Adult?"Hen":"Chick");
        public Tool Product => Cow?Tool.Milk:Tool.Egg;
        public int Sale => (Cow?35:12)+(Adult?(Cow?55:20):0)+affection*2;
        public int Overnight()
        {
            int produced=0;
            if(fed && watered)
            {
                caredDays++;
                condition=Math.Min(5,condition+1);
                if(petted) affection=Math.Min(5,affection+1);
                if(Adult && condition>=2)
                {
                    produced=affection>=3 && petted?2:1;
                    ready+=produced;
                }
            }
            else
            {
                condition=Math.Max(0,condition-1);
                affection=Math.Max(0,affection-1);
            }
            fed=watered=petted=false;
            return produced;
        }
    }

    public partial class RanchState
    {
        public const int BarnWood=18,BarnStone=6,BarnWidth=5,BarnDepth=4;
        public List<Livestock> herd=new();
        public Plot Barn => plots.Find(p=>p.piece==Piece.Barn);
        public Livestock InPen(int pen) => herd.Find(a=>a.pen==pen);
        public int Hungry => herd.FindAll(a=>!a.fed).Count;
        public int Thirsty => herd.FindAll(a=>!a.watered).Count;
        public int Ready(Tool t)
        {
            int sum=0;
            foreach(var a in herd) if(a.Product==t) sum+=a.ready;
            return sum;
        }
        public static int AnimalCost(bool cow) => cow?65:25;
        public static readonly string[] PenNames={"Clover","Juniper","Hazel","Penny","Poppy","Dot"};
        public string PurchaseError(bool cow)
        {
            if(Barn==null) return "Build a barn first.";
            if(herd.FindAll(a=>a.Cow==cow).Count>=3) return cow?"All cattle stalls are full.":"All nest boxes are full.";
            return cash<AnimalCost(cow)?"Not enough cash.":"";
        }
        public Livestock BuyAnimal(bool cow,int pen=-1)
        {
            if(PurchaseError(cow)!="") return null;
            if(pen==-1)
            {
                pen=cow?0:3;
                while(InPen(pen)!=null) pen++;
            }
            else if(pen<0 || pen>5 || (pen<3)!=cow || InPen(pen)!=null) return null;
            var a=new Livestock{pen=pen,name=PenNames[pen]};
            herd.Add(a);
            cash-=AnimalCost(cow);
            if(turnout) { FindPastures(); Graze(); }
            return a;
        }
        public bool Rename(Livestock a,string name)
        {
            name=name?.Trim();
            if(a==null || !herd.Contains(a) || string.IsNullOrWhiteSpace(name) || name.Length>12) return false;
            foreach(char ch in name) if(char.IsControl(ch) || ch=='<' || ch=='>') return false;
            a.name=name;
            return true;
        }

        public Plot SuggestedSite()
        {
            Plot best=null;
            int distance=int.MaxValue;
            foreach(var p in plots)
            {
                int x=p.x+2,z=p.z;
                if(z> -3 || z<=RanchLand.South+1) continue;
                int score=x*x+z*z;
                if(score>=distance || !OpenGround(p.x,p.z,BarnWidth,BarnDepth)) continue;
                var entry=At(x,z-1);
                if(entry==null && z-1!=RanchLand.Cross || entry!=null &&
                    (entry.obstacle!=Obstacle.None || entry.piece!=Piece.None)) continue;
                best=p; distance=score;
            }
            return best;
        }
        public bool SellAnimal(Livestock a)
        {
            if(a==null || a.ready>0 || !herd.Remove(a)) return false;
            cash+=a.Sale;
            if(herd.Count==0) { turnout=false; grazing=null; }
            return true;
        }
        public bool Pet(Livestock a)
        {
            if(a==null || a.petted || !herd.Contains(a)) return false;
            a.petted=true; return true;
        }
        public int Tend(bool feed)
        {
            int units=feed?Feed:Own(Tool.Water)?water:0,used=0;
            foreach(var a in herd)
            {
                if(used>=units) break;
                if(feed?a.fed:a.watered) continue;
                if(feed) a.fed=true; else a.watered=true;
                used++;
            }
            if(feed)
            {
                // Save the loft for winter while there is loose fiber in the pack.
                int fromLoft=Winter?Math.Min(hay,used):Math.Max(0,used-fiber);
                hay-=fromLoft;
                fiber-=used-fromLoft;
            }
            else water-=used;
            return used;
        }
        public int CollectProduce()
        {
            int count=0;
            foreach(var a in herd)
            {
                int n=Math.Min(Room(a.Product),a.ready);
                if(n<=0 || !Add(a.Product,n)) continue;
                a.ready-=n;
                count+=n;
            }
            return count;
        }
        string BarnMorning()
        {
            int milk=0,eggs=0,missed=0,grown=0;
            foreach(var a in herd)
            {
                bool young=!a.Adult;
                if(!a.fed || !a.watered) missed++;
                int yield=a.Overnight();
                if(a.Cow) milk+=yield; else eggs+=yield;
                if(young && a.Adult) grown++;
            }
            string result="";
            if(grown>0) result+="   |   Reached adulthood    "+grown;
            if(milk+eggs>0) result+="   |   Barn    +"+milk+" milk    +"+eggs+" eggs";
            if(missed>0) result+="   |   Missed food or water    "+missed;
            return result;
        }
        public bool ValidBarn()
        {
            herd??=new();
            if(herd.Count>6) return false;
            int pens=0;
            foreach(var a in herd)
            {
                if(a==null || a.pen<0 || a.pen>=6 || (pens & (1<<a.pen))!=0 ||
                    a.condition<0 || a.condition>5 || a.ready<0 || a.caredDays<0) return false;
                pens|=1<<a.pen;
                if(string.IsNullOrWhiteSpace(a.name)) a.name=PenNames[a.pen];
            }
            var barn=Barn;
            if(barn==null) return herd.Count==0;
            if(plots.FindAll(p=>p.piece==Piece.Barn).Count!=1) return false;
            return ValidFootprint(barn);
        }
    }
}
