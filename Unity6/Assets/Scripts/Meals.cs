using System;

namespace DryCreek
{
    public readonly struct Serving
    {
        public readonly int food,drink;
        public Serving(int food,int drink=0) { this.food=food; this.drink=drink; }
        public string Benefits => (food>0?"+"+food+" food":"")+(food>0 && drink>0?"    ":"")+(drink>0?"+"+drink+" water":"");
        public static Serving From(Tool item) => item switch {
            Tool.Lunch=>new(45,5), Tool.Lemonade=>new(0,60),
            Tool.Ear=>new(20), Tool.Milk=>new(12,35), Tool.Cheese=>new(45),
            Tool.Aged=>new(65), Tool.Smoked=>new(40), Tool.Preserves=>new(32,10),
            Tool.Pickles=>new(25), Tool.Jerky=>new(24), Tool.Whiskey=>new(0,12), _=>KitchenRecipe.For(item)?.serving??default };
    }

    public readonly struct Dish
    {
        public readonly string name;
        public readonly int cost;
        public readonly Serving serving;
        public readonly Tool packed;
        Dish(string name,int cost,int food,int drink=0)
        {
            this.name=name; this.cost=cost; serving=new(food,drink); packed=Tool.None;
        }
        Dish(Tool item,int cost)
        {
            name=RanchState.Names[(int)item]; this.cost=cost; serving=Serving.From(item); packed=item;
        }

        static readonly Dish[] kitchen={
            new("Skillet cornbread",4,22), new("Eggs & pintos",9,48), new("Sunday pot roast",16,80,15),
            new("Cold buttermilk",4,12,40), new("Honey iced tea",6,0,80), new("Well water",0,0,30),
            new(Tool.Lunch,11), new(Tool.Lemonade,5) };
        static readonly Dish[] saloon={
            new("Salted peanuts",3,16), new("Chuckwagon chili",10,50,10), new("Brisket & biscuits",15,78),
            new("Camp coffee",3,0,42), new("Sarsaparilla",7,8,85), new("Well water",0,0,30),
            new(Tool.Lunch,11), new(Tool.Lemonade,5) };
        public static Dish[] Menu(Kind kind) => kind switch {
            Kind.Cafe=>kitchen, Kind.Saloon=>saloon, _=>Array.Empty<Dish>() };
    }

    public partial class RanchState
    {
        // Save deficits so older saves with neither field start fully fed and hydrated.
        public float hunger,thirst;
        public float Food => 100-hunger;
        public float Hydration => 100-thirst;
        public bool ValidNeeds => hunger>=0 && hunger<=100 && thirst>=0 && thirst<=100;
        public float Recovery => (Food<25?.7f:1)*(Hydration<25?.6f:1);

        void SpendNeeds(float food,float drink)
        {
            hunger=Math.Min(100,hunger+food);
            thirst=Math.Min(100,thirst+drink);
        }
        void NeedsUntil(float end)
        {
            float hours=(end-minutes)/60;
            if(hours>0) SpendNeeds(4*hours,(5+(SeasonIndex==1?1:0)+(WeatherNow==Sky.Dust?2:0))*hours);
        }
        bool BenefitsFrom(Serving portion) => portion.food>0 && hunger>=1 || portion.drink>0 && thirst>=1;
        void Restore(Serving portion)
        {
            hunger=Math.Max(0,hunger-portion.food);
            thirst=Math.Max(0,thirst-portion.drink);
        }

        public string OrderBlock(Kind venue,int index)
        {
            var menu=Dish.Menu(venue);
            if(index<0 || index>=menu.Length) return "Unavailable";
            if(!Town.Lots[Town.Index(venue)].Open(minutes)) return "Closed";
            var dish=menu[index];
            if(dish.packed!=Tool.None)
            {
                if(Room(dish.packed)==0) return "Backpack full";
            }
            else if(!BenefitsFrom(dish.serving)) return "Already full";
            return cash<dish.cost?"Short of cash":"";
        }

        public bool OrderMeal(Kind venue,int index)
        {
            if(OrderBlock(venue,index)!="") return false;
            var dish=Dish.Menu(venue)[index];
            if(dish.packed==Tool.None) Restore(dish.serving);
            else if(!Add(dish.packed,1)) return false;
            cash-=dish.cost;
            return true;
        }

        public bool Consume(int slot)
        {
            if(slot<0 || slot>=bag.Length || bag[slot].count<=0) return false;
            var portion=Serving.From(bag[slot].item);
            if(!BenefitsFrom(portion)) return false;
            Take(slot,1);
            Restore(portion);
            return true;
        }
    }
}
