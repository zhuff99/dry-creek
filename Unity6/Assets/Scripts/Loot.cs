using System;
using System.Collections.Generic;

namespace DryCreek
{
    // Boxes, barrels and trunks with something in them, out past the ranch fence.
    // What is inside is settled the first time a lid is lifted, and somebody fills them again after a while.
    public enum Hoard { Pantry,Camp,Strongbox,Diggings,Buried,Pockets }

    public sealed class Cache
    {
        public readonly int id,site; public readonly float x,z,turn; public readonly Kit kit; public readonly string name; public readonly Hoard hoard; public readonly int again;
        Cache(int id,int site,float x,float z,float turn,Kit kit,string name,Hoard hoard,int again=6) { this.id=id; this.site=site; this.x=x; this.z=z; this.turn=turn; this.kit=kit; this.name=name; this.hoard=hoard; this.again=again; }
        // Numbers are saved, so they never change hands. x and z are measured from the middle of the place.
        public static readonly Cache[] All={
            new(1,Country.Homestead,-2.15f,1.75f,90,Kit.Trunk,"Harlan's trunk",Hoard.Pantry,0), new(2,Country.Station,-2.1f,2.3f,84,Kit.Box,"Freight crate",Hoard.Pantry),
            new(3,Country.Coach,-2.7f,1.7f,24,Kit.Trunk,"Traveler's trunk",Hoard.Strongbox,0), new(4,Country.Mine,1.7f,3.5f,8,Kit.Box,"Powder crate",Hoard.Diggings),
            new(10,Country.Flats,-9.9f,10.3f,0,Kit.Barrel,"Barrel behind the bar",Hoard.Pantry), new(11,Country.Flats,-2.9f,10.4f,-8,Kit.Trunk,"Gambler's trunk",Hoard.Strongbox,10),
            new(12,Country.Flats,8.4f,9.3f,5,Kit.Box,"Store crate",Hoard.Pantry), new(13,Country.Flats,3.7f,9.5f,-12,Kit.Cask,"Cask",Hoard.Camp),
            new(14,Country.Flats,8.8f,-8.9f,182,Kit.Chest,"Assayer's chest",Hoard.Diggings,8), new(15,Country.Flats,-8.6f,-8.7f,90,Kit.Trunk,"Trunk by the bed",Hoard.Pantry),
            new(20,Country.Roost,-1.2f,-9.4f,4,Kit.Chest,"The gang's strongbox",Hoard.Strongbox,5), new(21,Country.Roost,8.1f,-3.1f,84,Kit.Box,"Stolen freight",Hoard.Camp,5),
            new(22,Country.Roost,-4.6f,-4.5f,20,Kit.Trunk,"Stolen luggage",Hoard.Camp,5),
            new(30,Country.Lode,12.9f,3.9f,-70,Kit.Trunk,"The foreman's trunk",Hoard.Diggings), new(31,Country.Lode,5.9f,-5.3f,-140,Kit.Chest,"The chest at the bottom",Hoard.Strongbox)};
        public static Cache Of(int id) => Array.Find(All,c=>c.id==id);
        public static IEnumerable<Cache> At(int site) { foreach(var c in All) if(c.site==site) yield return c; }
        // Half the width and depth of each, for walking into.
        public static (float w,float d,float h) Size(Kit kit) => kit switch { Kit.Trunk=>(.47f,.34f,.60f),Kit.Chest=>(.41f,.30f,.55f),Kit.Box=>(.59f,.30f,.5f),Kit.Barrel=>(.39f,-1,.92f),_=>(.36f,-1,.9f) };
        public Country.Block Solid { get { var (w,d,h)=Size(kit); bool across=Math.Abs(Math.Sin(turn*Math.PI/180))>.7; return new(x,z,across && d>0?d:w,across && d>0?w:d,h); } }
    }

    [Serializable]
    public class Opened { public int id,day; public Stack[] goods; }

    public partial class RanchState
    {
        public const int LootSlots=12;
        public List<Opened> opened=new();
        // Where the map says to dig. Nothing is buried while digDay is 0.
        public float digX,digZ; public int digDay;

        // Everything here that might be in a box, and how likely.
        static readonly (Hoard hoard,Tool item,int low,int high,float chance)[] finds={
            (Hoard.Pantry,Tool.Jerky,1,3,.6f),(Hoard.Pantry,Tool.Cash,2,14,.5f),(Hoard.Pantry,Tool.Bandage,1,2,.4f),(Hoard.Pantry,Tool.Whiskey,1,1,.35f),(Hoard.Pantry,Tool.Rounds,4,10,.4f),(Hoard.Pantry,Tool.Meal,1,1,.2f),(Hoard.Pantry,Tool.Beans,3,8,.3f),(Hoard.Pantry,Tool.Fiber,2,6,.3f),(Hoard.Pantry,Tool.Watch,1,1,.06f),(Hoard.Pantry,Tool.Map,1,1,.12f),
            (Hoard.Camp,Tool.Rounds,6,18,.75f),(Hoard.Camp,Tool.Whiskey,1,3,.6f),(Hoard.Camp,Tool.Jerky,1,4,.6f),(Hoard.Camp,Tool.Cash,8,35,.7f),(Hoard.Camp,Tool.Bandage,1,3,.5f),(Hoard.Camp,Tool.Watch,1,1,.18f),(Hoard.Camp,Tool.Silver,1,3,.25f),(Hoard.Camp,Tool.Map,1,1,.14f),
            (Hoard.Strongbox,Tool.Cash,45,110,1),(Hoard.Strongbox,Tool.Locket,1,1,.45f),(Hoard.Strongbox,Tool.Nugget,1,2,.5f),(Hoard.Strongbox,Tool.Watch,1,1,.35f),(Hoard.Strongbox,Tool.Silver,2,5,.5f),(Hoard.Strongbox,Tool.Map,1,1,.5f),
            (Hoard.Diggings,Tool.Silver,2,6,1),(Hoard.Diggings,Tool.Nugget,1,2,.35f),(Hoard.Diggings,Tool.Stone,3,8,.5f),(Hoard.Diggings,Tool.Bandage,1,1,.3f),(Hoard.Diggings,Tool.Cash,5,20,.4f),(Hoard.Diggings,Tool.Map,1,1,.10f),
            (Hoard.Buried,Tool.Cash,90,180,1),(Hoard.Buried,Tool.Nugget,2,4,1),(Hoard.Buried,Tool.Locket,1,2,.7f),(Hoard.Buried,Tool.Silver,3,8,.6f),(Hoard.Buried,Tool.Watch,1,1,.5f),
            (Hoard.Pockets,Tool.Cash,3,16,.9f),(Hoard.Pockets,Tool.Rounds,3,9,.8f),(Hoard.Pockets,Tool.Whiskey,1,1,.3f),(Hoard.Pockets,Tool.Jerky,1,2,.35f),(Hoard.Pockets,Tool.Bandage,1,1,.25f),(Hoard.Pockets,Tool.Watch,1,1,.08f),(Hoard.Pockets,Tool.Map,1,1,.07f)};
        public static Stack[] Fill(Hoard hoard,int seed)
        {
            var dice=new Random(seed*7919+17); var all=new List<Stack>();
            foreach(var f in finds) if(f.hoard==hoard && dice.NextDouble()<f.chance) all.Add(new(f.item,dice.Next(f.low,f.high+1)));
            if(all.Count==0) all.Add(new(Tool.Cash,dice.Next(2,6)));
            for(int i=all.Count-1;i>0;i--) { int k=dice.Next(i+1); var t=all[i]; all[i]=all[k]; all[k]=t; }
            var goods=new Stack[LootSlots]; for(int i=0;i<all.Count && i<LootSlots;i++) goods[i]=all[i]; return goods;
        }
        // Lifts a lid. Places that are visited again fill up again after some days.
        public Opened Open(int id,Hoard hoard,int again)
        {
            var o=opened.Find(q=>q.id==id); if(o!=null && (again==0 || day-o.day<again)) return o;
            if(o==null) { o=new Opened{id=id}; opened.Add(o); }
            o.day=day; o.goods=Fill(hoard,id*131+day*17+cash%7); return o;
        }
        public Opened Open(Cache c) => Open(c.id,c.hoard,c.again);
        public bool Emptied(Cache c) { var o=opened.Find(q=>q.id==c.id); return o!=null && (c.again==0 || day-o.day<c.again) && Array.TrueForAll(o.goods,g=>g.count==0); }

        // Moves one pile to the pack, into a chosen square or wherever it fits. Money goes straight in your pocket.
        public bool Loot(Stack[] from,int slot,int into=-1)
        {
            var s=from[slot]; if(s.count<1) return false;
            if(s.item==Tool.Cash) { cash+=s.count; from[slot]=default; return true; }
            if(into>=0 && (bag[into].count==0 || bag[into].item==s.item))
            {
                int k=Math.Min(s.count,Max(s.item)-bag[into].count); if(k<1) return false;
                bag[into]=new Stack(s.item,bag[into].count+k); from[slot]=k==s.count?default:new Stack(s.item,s.count-k); return true;
            }
            int room=Math.Min(s.count,Room(s.item)); if(room<1) return false;
            Add(s.item,room); from[slot]=room==s.count?default:new Stack(s.item,s.count-room); return true;
        }
        public bool Stow(Stack[] to,int from,int slot,int n)
        {
            var s=bag[from]; if(n<1 || n>s.count || to[slot].count>0 && to[slot].item!=s.item) return false;
            int k=Math.Min(n,Max(s.item)-to[slot].count); if(k<1) return false;
            Take(from,k); to[slot]=new Stack(s.item,to[slot].count+k); return true;
        }

        public const int Dressing=4;
        public bool Bind(int slot)
        {
            if(bag[slot].item!=Tool.Bandage || health>=10) return false;
            Take(slot,1); health=Math.Min(10,health+Dressing); return true;
        }

        // Somewhere lonely that can be walked to, a different one each time.
        public bool ReadMap(int slot)
        {
            if(bag[slot].item!=Tool.Map || digDay>0) return false;
            var dice=new Random(day*977+cash*13+opened.Count*31);
            for(int i=0;i<4000;i++)
            {
                float x=Country.MinX+25+(float)dice.NextDouble()*(Country.MaxX-Country.MinX-50),z=Country.MinZ+25+(float)dice.NextDouble()*(Country.MaxZ-Country.MinZ-50);
                if(!Lonely(x,z)) continue;
                Take(slot,1); digX=x; digZ=z; digDay=day; return true;
            }
            return false;
        }
        public static bool Lonely(float x,float z)
        {
            if(Country.RanchDistance(x,z)<25 || Country.TownDistance(x,z)<30 || Country.RoadDistance(x,z)<16 || Country.CreekDistance(x,z)<9 || Country.RailDistance(x)<12 || Country.SiteAt(x,z)>=0) return false;
            for(int a=-2;a<=2;a++) for(int b=-2;b<=2;b++) if(Country.Blocked(x+a*.8f,z+b*.8f) || Math.Abs(Country.Ground(x+a*.8f,z+b*.8f)-Country.Ground(x,z))>.7f) return false;
            return true;
        }
        public const int DigCost=12,BuriedId=900;
        // Nobody ever buries two in the same place, so the old hole is forgotten.
        public Opened Dig()
        {
            if(digDay==0 || energy<DigCost || limit<DigCost) return null;
            AdvanceMinutes(30); Exert(DigCost); digDay=0; opened.RemoveAll(o=>o.id==BuriedId); return Open(BuriedId,Hoard.Buried,0);
        }

        // Somebody finds you and brings you in. The doctor is paid first, out of whatever you have.
        public const int Rescue=25;
        public int RescueBill => Math.Min(cash,Rescue+cash/20);
        public string Rescued()
        {
            int bill=RescueBill; string news=Dawn(false); cash-=bill; minutes=540;
            return news+"   |   Doctor's bill -$"+bill;
        }

        public bool ValidLoot()
        {
            opened??=new();
            foreach(var o in opened)
            {
                if(o==null || o.goods==null || o.goods.Length!=LootSlots) return false;
                o.day=Math.Max(1,Math.Min(day,o.day));
                foreach(var g in o.goods) if(g.item<Tool.None || (int)g.item>=Names.Length || g.count<0 || g.count>Max(g.item) && g.item!=Tool.Cash) return false;
            }
            digDay=Math.Max(0,Math.Min(day,digDay)); return ValidGang() && ValidLode() && !float.IsNaN(digX) && !float.IsNaN(digZ);
        }
    }
}
