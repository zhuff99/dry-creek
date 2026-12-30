using System;

namespace DryCreek
{
    // One saddle horse per ranch. It stays where you leave it and walks home overnight.
    [Serializable]
    public sealed class Horse
    {
        public const int Price=240;
        public static readonly string[] Coats={"Chestnut","Buckskin","Dapple grey","Paint"};
        public static readonly string[] Names={"Copper","Dusty","Ash","Domino"};

        public bool owned,fed,watered,petted,tired,hitched;
        public string name="";
        public int coat,bond;
        public Place area;
        // Heading is in degrees. North, toward the creek, is 0.
        public float x,z,heading,wind=100;

        public float MaxWind => 70+bond*6;
        public bool Cared => fed && watered && petted;
        public string Mood => tired?"Tired    /    Won't gallop today":!fed && !watered?"Needs feed and water":
            !fed?"Needs feed":!watered?"Needs water":!petted?"Would like some attention":"Content";

        // Breath for a gallop. Returns false once the horse is spent.
        public bool Gallop(float seconds)
        {
            if(tired || wind<=0) return false;
            wind=Math.Max(0,wind-14*seconds);
            return wind>0;
        }
        public void Breathe(float seconds) => wind=Math.Min(MaxWind,wind+10*seconds);

        public void Overnight()
        {
            tired=!(fed && watered);
            if(tired) bond=Math.Max(0,bond-1);
            else if(petted) bond=Math.Min(5,bond+1);
            fed=watered=petted=false;
            wind=MaxWind;
        }
    }

    public partial class RanchState
    {
        public Horse horse=new();
        // The hitching rail between the well and the wagon.
        public const float RailX=6.7f,RailZ=2.75f;
        public int Mouths => herd.Count+(horse.owned?1:0);

        static bool GoodName(string name)
        {
            if(string.IsNullOrWhiteSpace(name) || name.Length>12) return false;
            foreach(char ch in name) if(char.IsControl(ch) || ch=='<' || ch=='>') return false;
            return true;
        }

        public string HorseError(string name) => horse.owned?"You already have a horse":
            !GoodName(name?.Trim())?"Choose a name of up to 12 characters":cash<Horse.Price?"Not enough cash":"";

        public bool BuyHorse(int coat,string name)
        {
            if(HorseError(name)!="" || coat<0 || coat>=Horse.Coats.Length) return false;
            cash-=Horse.Price;
            GrantHorse(coat,name.Trim());
            return true;
        }

        // Arrives fed, watered and saddled.
        public void GrantHorse(int coat,string name)
        {
            horse=new Horse{owned=true,coat=coat,name=name,fed=true,watered=true};
            horse.wind=horse.MaxWind;
            StableHorse();
        }

        public bool RenameHorse(string name)
        {
            name=name?.Trim();
            if(!horse.owned || !GoodName(name)) return false;
            horse.name=name;
            return true;
        }

        // One visit covers feed, water and a pat, with whatever is at hand.
        public string TendHorse()
        {
            if(!horse.owned) return "";
            if(horse.Cared) return horse.name+" is well looked after today.";
            var done=new System.Collections.Generic.List<string>();
            var need=new System.Collections.Generic.List<string>();
            if(!horse.fed)
            {
                if(Feed>0) { EatFeed(); horse.fed=true; done.Add("fed"); }
                else need.Add("hay or fiber");
            }
            if(!horse.watered)
            {
                if(Own(Tool.Water) && water>0) { water--; horse.watered=true; done.Add("watered"); }
                else need.Add("water in the can");
            }
            if(!horse.petted) { horse.petted=true; done.Add("brushed"); }
            string text=horse.name+": "+string.Join(", ",done);
            return need.Count>0?text+"    /    Still needs "+string.Join(" and ",need):text;
        }

        // Loose fiber goes first while the loft is being saved for winter.
        void EatFeed()
        {
            if(Winter && hay>0 || fiber==0) hay--;
            else fiber--;
        }

        // Home for the night: beside the first hitching post with room, or the rail by the wagon.
        public void StableHorse()
        {
            horse.area=Place.Ranch; horse.hitched=true;
            foreach(var p in plots)
            {
                if(p.piece!=Piece.Hitch) continue;
                for(int side=0;side<4;side++)
                {
                    int dx=side==1?-1:side==2?1:0,dz=side==0?-1:side==3?1:0;
                    var spot=At(p.x+dx,p.z+dz);
                    if(spot==null || spot.obstacle!=Obstacle.None || spot.tilled || !Plans.Walkable(spot.piece)) continue;
                    horse.x=p.x+dx*1.15f; horse.z=p.z+dz*1.15f;
                    horse.heading=side==0?0:side==1?90:side==2?-90:180;
                    return;
                }
            }
            horse.x=RailX; horse.z=RailZ-1.15f; horse.heading=0;
        }

        string HorseMorning()
        {
            if(!horse.owned) return "";
            horse.Overnight(); StableHorse();
            return horse.tired?"   |   "+horse.name+" went without. No galloping today.":"";
        }

        public bool ValidHorse()
        {
            horse??=new Horse();
            if(!horse.owned) return true;
            if(horse.coat<0 || horse.coat>=Horse.Coats.Length || horse.bond<0 || horse.bond>5) return false;
            if(!GoodName(horse.name)) horse.name=Horse.Names[horse.coat];
            if(float.IsNaN(horse.wind) || horse.wind<0 || horse.wind>100) horse.wind=horse.MaxWind;
            bool lost=horse.area!=Place.Ranch && horse.area!=Place.Town || float.IsNaN(horse.x+horse.z+horse.heading) ||
                Math.Abs(horse.x)>RanchLand.Edge || horse.z<RanchLand.South || horse.z>RanchLand.North;
            if(lost) StableHorse();
            return true;
        }
    }
}
