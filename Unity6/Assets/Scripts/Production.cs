using System;
using System.Collections.Generic;

namespace DryCreek
{
    public sealed class Recipe
    {
        public readonly Piece station;
        public readonly Tool input,extra,product;
        public readonly int amount,second,minutes;
        Recipe(Piece site,Tool result,int hours,Tool item,int number,Tool other=Tool.None,int count=0)
        {
            station=site; product=result; minutes=hours*60;
            input=item; amount=number; extra=other; second=count;
        }
        public static readonly Recipe[] All={
            new(Piece.Dairy,Tool.Cheese,4,Tool.Milk,2),
            new(Piece.Dairy,Tool.Butter,2,Tool.Milk,1),
            new(Piece.Mill,Tool.Meal,2,Tool.Ear,1),
            new(Piece.Smokehouse,Tool.Smoked,3,Tool.Meat,1,Tool.Wood,1),
            new(Piece.Cannery,Tool.Preserves,3,Tool.Pintos,2),
            new(Piece.Cannery,Tool.Pickles,3,Tool.Egg,2),
            new(Piece.Workshop,Tool.Bench,2,Tool.Wood,3,Tool.Stone,1),
            new(Piece.Workshop,Tool.Arbor,4,Tool.Wood,4,Tool.Fiber,3),
            new(Piece.Cellar,Tool.Aged,24,Tool.Cheese,1)
        };
        public static Recipe For(Tool product) => Array.Find(All,r=>r.product==product);
    }

    public partial class RanchState
    {
        public int housePaint;
        public bool expanded;
        public Plot cellar=new(){piece=Piece.Cellar};
        public long Now => day*1440L+(int)minutes;
        public long Remaining(Plot p) => Math.Max(0L,p.finish-Now);
        public bool Ready(Plot p) => p.output!=Tool.None && Remaining(p)==0;
        public int Available(Recipe r)
        {
            int n=Count(r.input)/r.amount;
            if(r.second>0) n=Math.Min(n,Count(r.extra)/r.second);
            return Math.Min(n,5);
        }
        public bool StartOrder(Plot p,Tool product,int count)
        {
            var r=Recipe.For(product);
            if(r==null || count<1 || count>Available(r) || p==null || p.piece!=r.station || p.output!=Tool.None) return false;
            if(p==cellar?!expanded:At(p.x,p.z)!=p) return false;
            SetCount(r.input,Count(r.input)-count*r.amount);
            if(r.second>0) SetCount(r.extra,Count(r.extra)-count*r.second);
            p.output=product; p.batch=count; p.finish=Now+r.minutes*count;
            return true;
        }
        public bool Collect(Plot p)
        {
            if(!Ready(p) || !Add(p.output,p.batch)) return false;
            p.output=Tool.None; p.batch=0; p.finish=0;
            return true;
        }
        public bool UpgradeHouse()
        {
            if(expanded || !freedom && (wood<14 || stone<8 || !Own(Tool.Saw))) return false;
            if(!freedom) { wood-=14; stone-=8; }
            expanded=true;
            return true;
        }

        public int FillTrough(Plot p)
        {
            if(p?.piece!=Piece.Trough || !Own(Tool.Water)) return 0;
            int n=Math.Min(water,Capacity-p.stored);
            p.stored+=n; water-=n;
            WaterFrom(p);
            return n;
        }
        int WaterFrom(Plot p)
        {
            int n=0;
            foreach(var a in herd)
            {
                if(p.stored<=0) break;
                if(a.watered) continue;
                a.watered=true; p.stored--; n++;
            }
            if(horse.owned && !horse.watered && p.stored>0) { horse.watered=true; p.stored--; n++; }
            return n;
        }
        string MorningSupplies()
        {
            int fed=0,drank=0,orders=expanded && Ready(cellar)?1:0;
            bool silo=false;
            foreach(var p in plots)
            {
                if(p.piece==Piece.Silo) silo=true;
                if(p.piece==Piece.Trough) drank+=WaterFrom(p);
                if(Ready(p)) orders++;
            }
            if(silo)
                foreach(var a in herd)
                {
                    if(hay<=0) break;
                    if(a.fed) continue;
                    a.fed=true; hay--; fed++;
                }
            if(silo && horse.owned && !horse.fed && hay>0) { horse.fed=true; hay--; fed++; }
            string msg=fed+drank>0?"   |   Silo fed "+fed+"    /    Trough watered "+drank:"";
            if(orders>0) msg+="   |   Orders ready    "+orders;
            return msg;
        }

        static bool ValidJob(Plot p)
        {
            if(p.output==Tool.None) return p.batch==0 && p.finish==0;
            return p.batch>=1 && p.batch<=5 && Recipe.For(p.output)?.station==p.piece && p.finish>0;
        }
        public bool ValidConstruction()
        {
            if(housePaint<0 || housePaint>4) return false;
            if(!expanded) cellar=new Plot{piece=Piece.Cellar};
            if(cellar==null || cellar.piece!=Piece.Cellar || !ValidJob(cellar)) return false;
            var occupied=new HashSet<Plot>();
            foreach(var p in plots)
            {
                if(p.turn<0 || p.turn>3 || p.paint<0 || p.paint>4 || !ValidJob(p) ||
                    p.stored<0 || p.stored>(p.piece==Piece.Trough?Capacity:0)) return false;
                if(p.piece==Piece.None || p.piece==Piece.Foundation) continue;
                if(!ValidFootprint(p)) return false;
                for(int x=0;x<Plans.Width(p);x++)
                for(int z=0;z<Plans.Depth(p);z++)
                    if(!occupied.Add(At(p.x+x,p.z+z))) return false;
            }
            return !plots.Exists(p=>p.piece==Piece.Foundation && !occupied.Contains(p));
        }
    }
}
