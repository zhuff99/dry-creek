using System;
using System.Collections.Generic;

namespace DryCreek
{
    // The numeric values form part of the Unity save format. Append new items at the end.
    public enum Tool { None, Hoe, Water, Corn, Beans, Axe, Pick, Scythe, Hammer, Saw,
        Ear, Pintos, Wood, Stone, Fiber, Pelt, Meat, Rounds, Milk, Egg, HaySeed,
        Cheese, Butter, Meal, Smoked, Preserves, Pickles, Aged, Bench, Arbor,
        Nugget, Watch, Lunch, Lemonade,
        CampBeans, RoastCorn, FriedEgg, Chowder, Chili, Omelet, Cornbread, Hotcakes,
        TrailHat, BlackHat, FlatHat, Bowler, StrawHat, RedScarf, BlueScarf, GoldScarf, WorkShirt, LinenShirt, FlannelShirt, GreyShirt,
        LeatherVest, BlackVest, SackCoat, Duster, Denims, Buckskins, BlackTrousers, BrownBoots, BlackBoots, TanBelt, BlackBelt, Revolver,
        Jerky, Whiskey, Bandage, Silver, Locket, Map, Cash, Rod, Trout, Rainbow, FriedTrout }
    public enum Piece { None, Fence, Gate, Lantern, Shed, Foundation, Barn,
        Dairy, Mill, Smokehouse, Cannery, Workshop, Silo, Trough,
        Dirt, Gravel, Boards, Flowers, Hitch, Bench, Arbor, Cellar, Pasture }

    [Serializable]
    public struct Stack
    {
        public Tool item;
        public int count;
        public Stack(Tool kind,int amount) { item=kind; count=amount; }
        public int Value => count*RanchState.Price(item);
    }

    [Serializable]
    public class Loose
    {
        public Stack stack;
        public Place area;
        public float x,z;
    }

    [Serializable]
    public class LegacyInventory
    {
        public int cornSeed,beanSeed,corn,beans,wood,stone,fiber,pelts,reserve;
        public bool axe,pick,scythe;
    }

    public partial class RanchState
    {
        public Stack[] bag=new Stack[27], chest=new Stack[18];
        public bool Transfer(int index,bool deposit,bool single)
        {
            Stack[] from=deposit?bag:chest, to=deposit?chest:bag;
            var src=from[index];
            if(src.count==0) return false;
            int remaining=single?1:src.count, moved=0;
            for(int pass=0;pass<2;pass++)
            for(int i=0;i<to.Length && remaining>0;i++)
            {
                if(pass==0 ? to[i].item!=src.item : to[i].count!=0) continue;
                int qty=Math.Min(remaining,Max(src.item)-to[i].count);
                to[i]=new Stack(src.item,to[i].count+qty);
                remaining-=qty; moved+=qty;
            }
            src.count-=moved;
            from[index]=src.count==0?default:src;
            return moved>0;
        }
        public List<Loose> drops=new();
        public int damage;
        public bool mending;
        public Piece plan=Piece.Fence;
        public int selected;
        public static readonly string[] Names={"Empty","Hoe","Watering can","Corn seeds","Bean seeds","Axe","Pickaxe","Scythe",
            "Hammer","Saw","Corn","Beans","Wood","Stone","Fiber","Coyote pelt","Snake meat","Rounds","Milk","Egg","Hay seeds",
            "Cheese","Butter","Cornmeal","Smoked meat","Bean preserves","Pickled eggs","Aged cheese","Garden bench","Rose arbor",
            "Gold nugget","Silver watch","Trail lunch","Bottled lemonade",
            "Camp beans","Fire-roasted corn","Fried egg","Corn chowder","Rattler chili","Cheese omelet","Skillet cornbread","Butter hotcakes",
            "Trail hat","Black felt hat","Flat-crowned hat","Brown bowler","Straw hat","Red bandana","Blue bandana","Gold bandana","Blue work shirt","White linen shirt","Red flannel shirt","Grey trail shirt",
            "Leather vest","Black wool vest","Brown sack coat","Canvas duster","Denim trousers","Buckskin trousers","Black wool trousers","Brown riding boots","Black riding boots","Tan gun belt","Black gun belt","Revolver",
            "Beef jerky","Whiskey","Bandage","Silver ore","Gold locket","Treasure map","Cash","Fishing rod","Cutthroat trout","Rainbow trout","Pan-fried trout"};
        public static readonly string[] Goods={"Corn seeds","Bean seeds","Axe","Pickaxe","Scythe","Revolver rounds","Repair well","Hammer","Saw","Mend damage","Hay seeds","Fishing rod"};
        public static readonly int[] Prices={12,8,150,150,80,2,250,120,120,5,4,35};
        static readonly Tool[] Stock={Tool.Corn,Tool.Beans,Tool.Axe,Tool.Pick,Tool.Scythe,Tool.Rounds,Tool.None,Tool.Hammer,Tool.Saw,Tool.None,Tool.HaySeed,Tool.Rod};
        public static int Price(Tool item) => item switch {
            Tool.Ear=>30,Tool.Pintos=>10,Tool.Wood=>4,Tool.Stone=>3,
            Tool.Fiber=>1,Tool.Pelt=>35,Tool.Meat=>12,Tool.Milk=>24,Tool.Egg=>10,
            Tool.Cheese=>84,Tool.Butter=>36,Tool.Meal=>48,Tool.Smoked=>36,Tool.Preserves=>38,
            Tool.Pickles=>35,Tool.Aged=>140,Tool.Bench=>32,Tool.Arbor=>55,
            Tool.Nugget=>30,Tool.Watch=>65,Tool.Jerky=>6,Tool.Whiskey=>9,Tool.Bandage=>5,Tool.Silver=>14,Tool.Locket=>48,Tool.Cash=>1,Tool.Rod=>12,Tool.Trout=>13,Tool.Rainbow=>26,_=>Garment.Of(item)!=null?Garment.Of(item).price/3:KitchenRecipe.For(item)?.price??0
        };
        public static int Max(Tool item) => item==Tool.Corn || item==Tool.Beans || item>Tool.Saw && item<Tool.TrailHat || item>Tool.Revolver && item!=Tool.Map && item!=Tool.Rod ? 99 : 1;
        // Bulk shipping leaves cooked meals in the pack. A selected stack can still be shipped or sold.
        static bool Shippable(Tool t) => t==Tool.Ear || t==Tool.Pintos || t==Tool.Pelt || t==Tool.Meat ||
            t==Tool.Milk || t==Tool.Egg || t==Tool.Trout || t==Tool.Rainbow || t>=Tool.Cheese && t<=Tool.Aged;
        public int Value
        {
            get { int total=0; foreach(var stack in bag) if(Shippable(stack.item)) total+=stack.Value; return total; }
        }
        public int cornSeed {get=>Count(Tool.Corn);set=>SetCount(Tool.Corn,value);}
        public int beanSeed {get=>Count(Tool.Beans);set=>SetCount(Tool.Beans,value);}
        public int corn {get=>Count(Tool.Ear);set=>SetCount(Tool.Ear,value);}
        public int beans {get=>Count(Tool.Pintos);set=>SetCount(Tool.Pintos,value);}
        public int wood {get=>Count(Tool.Wood);set=>SetCount(Tool.Wood,value);}
        public int stone {get=>Count(Tool.Stone);set=>SetCount(Tool.Stone,value);}
        public int fiber {get=>Count(Tool.Fiber);set=>SetCount(Tool.Fiber,value);}
        public int pelts {get=>Count(Tool.Pelt);set=>SetCount(Tool.Pelt,value);}
        public int reserve {get=>Count(Tool.Rounds);set=>SetCount(Tool.Rounds,value);}
        public int TotalDamage
        {
            get { int total=damage; foreach(var p in plots) total+=p.broken; return total; }
        }

        public void ImportBag(LegacyInventory old)
        {
            bag=new Stack[27];
            Add(Tool.Hoe,1); Add(Tool.Water,1);
            cornSeed=old.cornSeed; beanSeed=old.beanSeed;
            if(old.axe) Add(Tool.Axe,1);
            if(old.pick) Add(Tool.Pick,1);
            if(old.scythe) Add(Tool.Scythe,1);
            reserve=old.reserve;
            corn=old.corn; beans=old.beans; wood=old.wood; stone=old.stone; fiber=old.fiber; pelts=old.pelts;
            version=2;
        }

        public int Count(Tool item)
        {
            int n=0;
            foreach(var s in bag) if(s.item==item) n+=s.count;
            return n;
        }
        public bool Own(Tool t) => Count(t)>0;
        public int Room(Tool t)
        {
            int n=0;
            foreach(var s in bag) if(s.count==0 || s.item==t) n+=Max(t)-s.count;
            return n;
        }

        public bool Add(Tool item,int n)
        {
            if(item==Tool.None || n<1 || Room(item)<n) return false;
            for(int pass=0;pass<2;pass++)
            for(int i=0;i<bag.Length && n>0;i++)
            {
                if(pass==0 ? bag[i].item!=item : bag[i].count!=0) continue;
                int k=Math.Min(n,Max(item)-bag[i].count);
                bag[i]=new Stack(item,bag[i].count+k);
                n-=k;
            }
            return true;
        }

        public Stack Take(int index,int n)
        {
            var s=bag[index];
            if(n<1 || n>s.count) return default;
            bag[index]=n==s.count?default:new Stack(s.item,s.count-n);
            return new Stack(s.item,n);
        }
        void SetCount(Tool item,int n)
        {
            int left=Count(item)-n;
            if(left<0) { Add(item,-left); return; }
            if(bag[selected].item==item) left-=Take(selected,Math.Min(left,bag[selected].count)).count;
            for(int i=0;i<bag.Length && left>0;i++)
                if(bag[i].item==item) left-=Take(i,Math.Min(left,bag[i].count)).count;
        }

        public bool Move(int from,int to,int n)
        {
            var src=bag[from]; var dst=bag[to];
            if(from==to || n<=0 || n>src.count) return false;
            if(dst.count>0 && dst.item!=src.item)
            {
                if(n!=src.count) return false;
                bag[from]=dst; bag[to]=src;
                return true;
            }
            int k=Math.Min(n,Max(src.item)-dst.count);
            if(k<1) return false;
            Take(from,k);
            bag[to]=new Stack(src.item,dst.count+k);
            return true;
        }

        public int Sell(int index,bool all,bool ship=false)
        {
            var s=bag[index];
            if(s.Value==0) return 0;
            int total=Take(index,all?s.count:1).Value;
            if(ship) shipment+=total;
            else cash+=total;
            return total;
        }

        public int OrderPrice(int id) => id==9?TotalDamage*5:Prices[id];
        public string ShopError(int id)
        {
            if(id<0 || id>=Stock.Length) return "Unavailable";
            if(id==6)
            {
                if(well || repairs) return "Already purchased";
                if(wood<8 || stone<10) return "Needs 8 wood and 10 stone";
            }
            else if(id==9)
            {
                if(mending) return "Already purchased";
                if(TotalDamage==0) return "Nothing needs mending";
            }
            else
            {
                if(Max(Stock[id])==1 && (Own(Stock[id]) || Array.Exists(chest,s=>s.item==Stock[id]) || drops.Exists(d=>d.stack.item==Stock[id]))) return "Already purchased";
                if(Room(Stock[id])==0) return "Your backpack is full";
            }
            return cash<OrderPrice(id)?"Not enough cash":"";
        }
        public bool Buy(int id)
        {
            if(ShopError(id)!="") return false;
            cash-=OrderPrice(id);
            if(id==6) { wood-=8; stone-=10; repairs=true; }
            else if(id==9) mending=true;
            else Add(Stock[id],1);
            return true;
        }

        public bool CanSleep => minutes>=1200 && minutes<1560;
        public static bool Open(Place area,float minutes) => area==Place.Store ? minutes>=360 && minutes<1200 :
            (area==Place.Workshop || area==Place.Smithy) && minutes>=480 && minutes<1080;
        public static int Lumber(Piece piece) => Plans.Info(piece).wood;
        public bool CanBuild(Plot p) => p!=null && SiteError(plan,p.x,p.z,0)=="" && plan<=Piece.Barn;
        public bool Construct(Plot p) => CanBuild(p) && PlacePiece(plan,p.x,p.z,0);
        public bool Mend(Plot p)
        {
            p=Anchor(p);
            if(!Own(Tool.Hammer) || energy<2 || wood==0 || (p==null?damage:p.broken)==0) return false;
            if(p==null) damage--; else p.broken--;
            wood--; Exert(2);
            return true;
        }
        public void Strike(Plot p)
        {
            p=Anchor(p);
            if(p==null) damage=Math.Min(8,damage+1);
            else if(p.piece==Piece.Barn || Plans.Processor(p.piece) || p.piece==Piece.Silo || p.piece==Piece.Trough)
                p.broken=Math.Min(2,p.broken+1);
            else if(p.piece!=Piece.None && ++p.broken>=3) RemovePiece(p);
        }
        void Exert(int cost)
        {
            if(cost>0) SpendNeeds(cost*.035f,cost*.05f);
            energy-=cost;
            limit=Math.Max(0,limit-cost*.25f);
            if(cost>0) rest=1.2f;
        }
    }
}
