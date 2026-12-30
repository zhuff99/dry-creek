using System;
using System.Collections.Generic;

namespace DryCreek
{
    public enum Plant { None, Corn, Beans, Hay }
    // Part of the save format. Growth.cs describes each one. Append new kinds at the end.
    public enum Obstacle { None, Oak, Stone, Brush, Sapling, Pine, Aspen, Snag, Stump, Elder, Giant, Rubble, Slab, Boulder, Outcrop, Thicket, Pear }

    [Serializable]
    public class Plot
    {
        public int x, z, growth, dry, hits, broken, freshOn;
        public bool bundled;
        public Piece piece;
        public int turn, paint, stored, batch;
        public long finish;
        public Tool output;
        public bool tilled, wet;
        public Plant plant;
        public Obstacle obstacle;
        [NonSerialized] public Plot under;  // The giant whose roots reach this ground, if any.
        public int Days => plant == Plant.Corn ? 4 : 3;
        public bool Ripe => plant != Plant.None && growth >= Days;
        public bool Thirsty => dry >= 2 && !wet;
        public int HitsNeeded => Math.Max(1,Growth.Of(obstacle).hits);

        public string Status()
        {
            if (obstacle != Obstacle.None)
                return Growth.Of(obstacle).name;
            if (Ripe) return plant==Plant.Hay?"Hay ready    /    Scythe to cut 4 portions":"Pick " + plant;
            if (plant == Plant.None) return tilled ? (wet ? "Watered soil" : "Tilled soil") : "Open ground";
            return plant + "   " + growth + "/" + Days + "   /   " +
                (Thirsty ? "Water today!" : wet ? "Watered" : "Needs water");
        }

        public void ClearPlant()
        {
            plant = Plant.None;
            growth = dry = 0;
        }

        public void Overnight(ref int lost, ref int urgent)
        {
            if (plant != Plant.None && !Ripe)
            {
                if (wet) { growth++; dry = 0; }
                else if (++dry >= 3) { ClearPlant(); lost++; }
                else if (Thirsty) urgent++;
            }
            wet = false;
        }
    }

    // Plain data independent of scene objects. Saved at dawn, after the shipment settles.
    [Serializable]
    public partial class RanchState
    {
        public const int Capacity = 20;
        public int version = 2, day = 1, cash = 150, water = Capacity;
        public int shipment,health = 10, loaded = 6;
        public bool well, repairs;
        public float minutes = 360, energy = 100, limit = 100, rest;
        public List<Plot> plots = new();
        [NonSerialized] Dictionary<(int,int),Plot> grid;
        public Plot At(int x,int z)
        {
            if(grid==null || grid.Count!=plots.Count)
            {
                grid=new();
                foreach(var p in plots) grid[(p.x,p.z)]=p;
            }
            return grid.TryGetValue((x,z),out var found)?found:null;
        }

        public static RanchState Start(bool expand=true)
        {
            var state = new RanchState();
            state.ImportBag(new LegacyInventory {cornSeed=12, beanSeed=12, reserve=24});
            // A small inherited planting gives the player something to harvest on arrival.
            for (int z = -5; z <= -2; z++)
            for (int x = -5; x <= 5; x++)
            {
                if (x == 0) continue;
                bool starter = z >= -3 && Math.Abs(x) > 2;
                state.plots.Add(new Plot {
                    x = x, z = z, tilled = z > -5, plant = !starter ? Plant.None : x < 0 ? Plant.Beans : Plant.Corn,
                    growth = starter ? Math.Min(x < 0 ? 3 : 4, Math.Abs(x) - 2 + (z == -2 ? 1 : 0)) : 0
                });
            }
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 5; i++)
            {
                state.plots.Add(new Plot { x = side * (8 + i), z = -3, obstacle = Obstacle.Stone });
                state.plots.Add(new Plot { x = side * (8 + i), z = -5, obstacle = Obstacle.Brush });
                state.plots.Add(new Plot { x = side * (8 + i), z = -7, obstacle = Obstacle.Oak });
            }
            // Leave the lane, paths and fence line free for travel.
            for (int x = -12; x <= 12; x++)
            for (int z = -9; z <= -2; z++)
            {
                if (x == 0 || Math.Abs(x) == 6 || z == -6 && Math.Abs(x) <= 7) continue;
                if (z == -2 && (Math.Abs(x) == 7 || x == 8)) continue;
                if (state.At(x,z) == null) state.plots.Add(new Plot { x=x, z=z });
            }
            if(expand) { state.ExpandRanch(); state.version=8; }
            return state;
        }

        public void Tick(float delta, bool fast,float clockRate=1)
        {
            AdvanceMinutes(delta * (fast ? 50 : 10f / 7)*clockRate);
            rest -= delta;
            if (rest <= 0) energy = Math.Min(limit, energy + 14 * delta * Recovery);
        }

        public int Ship()
        {
            int value = Value;
            shipment += value;
            for(int i=0;i<bag.Length;i++) if(Shippable(bag[i].item)) bag[i]=default;
            return value;
        }

        static int Cost(Tool t) => t switch {
            Tool.Hoe => 3, Tool.Water => 1, Tool.Axe or Tool.Pick => 4, Tool.Scythe => 2, _ => 0
        };

        public string Blocked(Plot p, Tool t, int amount = 1)
        {
            if (p == null) return "Keep the path clear";
            if(p.Ripe && p.plant==Plant.Hay)
                return t==Tool.Scythe && Own(t)?"":"Use a scythe to cut hay";
            if (p.Ripe) return Room(p.plant==Plant.Corn?Tool.Ear:Tool.Pintos)<(p.plant==Plant.Corn?2:3)?"Backpack full":"";
            if(p.piece!=Piece.None || t==Tool.None || t>Tool.Scythe && t!=Tool.HaySeed) return "Choose a tool";
            if(p.obstacle!=Obstacle.None && p.hits+Power(p.obstacle)>=p.HitsNeeded &&
                Room(Growth.Of(p.obstacle).gives)<Growth.Of(p.obstacle).count) return "Backpack full";
            if (p.obstacle != Obstacle.None)
            {
                Tool required = Growth.Of(p.obstacle).tool;
                if (t != required) return "Use your " + Names[(int)required].ToLower();
                if (!Able(p.obstacle)) return Growth.Needs(p.obstacle)+". The blacksmith in town can forge one.";
            }
            else if(Giant(p)!=null) return "The "+Growth.Of(p.under.obstacle).name.ToLower()+" holds this ground. Clear it first.";
            else if (Winter && (t==Tool.HaySeed || p.plant==Plant.Hay)) return "Hay grows from spring through fall";
            else if (t == Tool.Hoe && p.tilled) return "Already tilled";
            else if (t != Tool.Hoe && !p.tilled) return "Till with the hoe first";
            else if (t == Tool.Water && p.wet) return "Already watered";
            else if ((t == Tool.Corn || t == Tool.Beans || t==Tool.HaySeed) && p.plant != Plant.None) return "Already planted";
            else if (t >= Tool.Axe && t!=Tool.HaySeed) return "Find debris to clear";
            if (!Own(t)) return "Check your backpack";
            if (t == Tool.Water && water < amount) return "Refill at the river or repaired well";
            if (t == Tool.Corn && cornSeed < amount || t == Tool.Beans && beanSeed < amount || t==Tool.HaySeed && Count(t)<amount) return "Out of seed";
            if (limit < Cost(t) * amount) return "Time to sleep";
            return energy < Cost(t) * amount ? "Catch your breath" : "";
        }

        public List<Plot> Plan(Plot p, Tool t, bool row, bool horizontal)
        {
            var result = new List<Plot>(3);
            if (Blocked(p, t) != "") return result;
            result.Add(p);
            bool mowing=p.Ripe && p.plant==Plant.Hay;
            if (!row || p.Ripe && !mowing || t >= Tool.Axe && t!=Tool.Scythe && t!=Tool.HaySeed) return result;
            for (int step = -1; step <= 1; step += 2)
            {
                var next = At(p.x + (horizontal ? step : 0), p.z + (horizontal ? 0 : step));
                if (next != null && (mowing?next.Ripe && next.plant==Plant.Hay:!next.Ripe) && Blocked(next, t, result.Count + 1) == "") result.Add(next);
            }
            return result;
        }

        public bool Work(Plot p, Tool t)
        {
            if (Blocked(p, t) != "") return false;
            if (p.Ripe)
            {
                if(p.plant==Plant.Hay) { hay+=HayYield; p.ClearPlant(); return true; }
                int bonus = (p.x * 7 + p.z * 5 + day) & 1;
                if (p.plant == Plant.Corn) { corn += 1 + bonus; p.ClearPlant(); }
                else { beans += 2 + bonus; p.growth = 1; }
                return true;
            }
            int cost = Cost(t);
            Exert(cost);
            if((t==Tool.Hoe || t==Tool.Corn || t==Tool.Beans || t==Tool.HaySeed) && Raining)
            { p.wet=true; p.dry=0; }
            switch (t)
            {
                case Tool.Hoe: p.tilled = true; if(pastures?.Count>0) FindPastures(); break;
                case Tool.HaySeed: SetCount(t,Count(t)-1); p.plant=Plant.Hay; break;
                case Tool.Water: water--; p.wet = true; p.dry = 0; break;
                case Tool.Corn: cornSeed--; p.plant = Plant.Corn; break;
                case Tool.Beans: beanSeed--; p.plant = Plant.Beans; break;
                default:
                    p.hits+=Power(p.obstacle);
                    if (p.hits < p.HitsNeeded) break;
                    var kind=Growth.Of(p.obstacle);
                    Add(kind.gives,kind.count);
                    // There is a little gold in the big outcrops.
                    if(p.obstacle==Obstacle.Outcrop && !Add(Tool.Nugget,1)) drops.Add(new Loose{area=Place.Ranch,x=p.x,z=p.z,stack=new Stack(Tool.Nugget,1)});
                    p.obstacle = Obstacle.None;
                    p.hits = 0;
                    if(pastures!=null) FindPastures();
                    break;
            }
            return true;
        }

        public string Dawn(bool fainted)
        {
            int lost = 0, urgent = 0;
            Milestones();
            foreach (var p in plots)
                if(Winter && p.plant==Plant.Hay) p.wet=false;
                else p.Overnight(ref lost, ref urgent);
            int penalty = fainted ? cash / 10 : 0;
            cash += shipment - penalty;
            string news = "Day " + (++day) + "   |   Shipped +$" + shipment;
            if (fainted) news += "   |   Passed out -$" + penalty;
            if (lost > 0) news += "   |   Withered " + lost;
            if (repairs) { news += "   |   Well repaired"; well = true; repairs = false; }
            if(mending) { damage=0; foreach(var p in plots) p.broken=0; mending=false; news+="   |   Ranch mended"; }
            news+=BarnMorning()+HorseMorning();
            health = 10;
            energy = limit = 100-5*damage;
            // A simple breakfast keeps a penniless rancher on their feet.
            hunger=Math.Min(hunger,60); thirst=Math.Min(thirst,60);
            if(damage>0) news+="   |   Drafts -"+(5*damage)+" stamina";
            rest = shipment = 0;
            minutes = 360;
            if(SoakFields()>0) news+="   |   Rain watered the fields";
            else if(urgent>0) news+="   |   Water "+urgent+" today!";
            if(SeasonDay==1) news+="   |   "+Season+(Winter?"    /    Herd indoors":" begins");
            if(SeasonIndex==2 && SeasonDay==4) news+="   |   Winter in 4 days    /    Store hay";
            if(turnout)
            {
                if(pastures==null) FindPastures();
                int grazed=Graze();
                if(grazed>0) news+="   |   Grazing    "+grazed+" fed";
            }
            news+=MorningSupplies()+TownMorning();
            return news;
        }
    }
}
