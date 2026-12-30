using System;

namespace DryCreek
{
    // What has been found out in the country. Each place is one bit, in the order of Country.Sites.
    public partial class RanchState
    {
        public int found,searched;
        public bool surveyed;       // The view from Lookout Hill marks every place on the map.
        public int soaked,panned;   // The last day you did either.

        public bool Found(int site) => (found&1<<site)!=0;
        public int FoundCount
        {
            get { int n=0; for(int i=0;i<Country.Sites.Length;i++) if(Found(i)) n++; return n; }
        }
        public bool Discover(int site)
        {
            if(site<0 || Found(site)) return false;
            found|=1<<site;
            return true;
        }

        static (Tool item,int count,int cash,string text) Stash(int site) => site switch {
            Country.Arch=>(Tool.Nugget,1,0,"A gold nugget, caught in a crack in the rock."),
            Country.Homestead=>(Tool.Watch,1,0,"A silver watch, wrapped in oilcloth behind the hearth."),
            Country.Station=>(Tool.Rounds,12,0,"Twelve revolver rounds in a tobacco tin."),
            Country.Mine=>(Tool.Nugget,3,0,"Three gold nuggets under the ore."),
            Country.Mission=>(Tool.None,0,40,"$40 in coins, buried in a jar behind the altar."),
            Country.Coach=>(Tool.None,0,55,"The strongbox still holds $55."),
            _=>default};
        public bool Unsearched(int site) => Stash(site).text!=null && (searched&1<<site)==0;

        // Empties a place once. Anything that won't fit in the pack stays put.
        public string Search(int site)
        {
            var s=Stash(site);
            if(!Unsearched(site)) return "";
            if(s.item!=Tool.None && Room(s.item)<s.count) return "Make room in your backpack first.";
            searched|=1<<site;
            if(s.item!=Tool.None) Add(s.item,s.count);
            cash+=s.cash;
            return s.text;
        }

        // One soak a day. It takes an hour and leaves you fresh.
        public bool Soak()
        {
            if(soaked==day) return false;
            soaked=day; AdvanceMinutes(60);
            energy=limit=Math.Max(limit,100-5*damage); health=10;
            return true;
        }

        public const int PanCost=8;
        // Half an hour at the creek. The day decides whether there is color in the pan.
        public string Pan()
        {
            if(panned==day) return "This gravel is worked out until tomorrow.";
            if(energy<PanCost || limit<PanCost) return "You're too tired to pan.";
            if(Room(Tool.Nugget)<1) return "Make room in your backpack first.";
            panned=day; AdvanceMinutes(30); Exert(PanCost);
            if(RanchLand.Noise(day,17,95)>.5f) return "Nothing but gravel today.";
            Add(Tool.Nugget,1);
            return "Color in the pan!    /    +1 gold nugget";
        }

        // The checklist in the guide. A goal stays ticked once it has been met, even if the crop is eaten or the barn moves.
        public int goals;
        public void Milestones()
        {
            void Met(int goal,bool yes) { if(yes) goals|=1<<goal; }
            Met(0,day>1 || shipment>0 || corn+beans>0);
            Met(1,plots.Exists(p=>p.plant!=Plant.None && !(p.z>=-3 && p.z<=-2 && Math.Abs(p.x)<=5)));
            Met(2,shipment>0); Met(3,day>1);
            Met(4,plots.Exists(p=>p.piece!=Piece.None && p.piece!=Piece.Foundation));
            Met(5,Own(Tool.Hammer)); Met(6,well || repairs); Met(7,horse.owned);
            Met(8,Barn!=null); Met(9,herd.Count>0); Met(10,axeLevel>1 || pickLevel>1 || scytheLevel>1); Met(11,FoundCount>=5);
            Met(12,plots.Exists(p=>Plans.Processor(p.piece))); Met(13,hay>=WinterNeed && Mouths>0); Met(14,expanded); Met(15,FoundCount==Country.Sites.Length);
        }
        public bool Goal(int i) => (goals&1<<i)!=0;

        // The town used to be a separate area with its own coordinates.
        public void JoinMaps()
        {
            if(horse!=null && horse.area==Place.Town) { horse.area=Place.Ranch; horse.x+=Country.TownX; horse.z+=Country.TownZ; }
            foreach(var d in drops) if(d.area==Place.Town) { d.area=Place.Ranch; d.x+=Country.TownX; d.z+=Country.TownZ; }
        }
    }
}
