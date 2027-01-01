using System;

namespace DryCreek
{
    public sealed class KitchenRecipe
    {
        public readonly Tool dish;
        public readonly int minutes,portions,price;
        public readonly Serving serving;
        public readonly (Tool item,int count)[] ingredients;
        public string Name => RanchState.Names[(int)dish];

        KitchenRecipe(Tool dish,int minutes,int portions,int price,Serving serving,params (Tool,int)[] ingredients)
        {
            this.dish=dish; this.minutes=minutes; this.portions=portions;
            this.price=price; this.serving=serving; this.ingredients=ingredients;
        }

        // Times and ingredients are per batch. Nutrition and sale price are per serving.
        public static readonly KitchenRecipe[] All={
            new(Tool.CampBeans,20,1,14,new(32,15),(Tool.Pintos,1)),
            new(Tool.RoastCorn,10,1,33,new(34,0),(Tool.Ear,1)),
            new(Tool.FriedEgg,10,1,13,new(25,0),(Tool.Egg,1)),
            new(Tool.Chowder,30,2,32,new(42,35),(Tool.Ear,1),(Tool.Milk,1)),
            new(Tool.Chili,40,2,22,new(54,20),(Tool.Meat,1),(Tool.Pintos,2)),
            new(Tool.Omelet,20,2,57,new(58,5),(Tool.Egg,2),(Tool.Cheese,1)),
            new(Tool.Cornbread,30,2,34,new(48,0),(Tool.Meal,1),(Tool.Egg,1)),
            new(Tool.Hotcakes,30,3,40,new(45,10),(Tool.Meal,1),(Tool.Milk,1),(Tool.Butter,1)),
            new(Tool.FriedTrout,20,1,24,new(52,0),(Tool.Trout,1))
        };

        public static KitchenRecipe For(Tool dish)
        {
            foreach(var recipe in All) if(recipe.dish==dish) return recipe;
            return null;
        }
    }

    public partial class RanchState
    {
        public int KitchenStock(Tool item,bool useChest)
        {
            int count=Count(item);
            if(useChest) foreach(var s in chest) if(s.item==item) count+=s.count;
            return count;
        }

        public bool HasIngredients(KitchenRecipe recipe,bool useChest)
        {
            foreach(var part in recipe.ingredients)
                if(KitchenStock(part.item,useChest)<part.count) return false;
            return true;
        }

        // Preview and commit use the same slot order. Finishing a stack can make room for the meal.
        static int UseIngredient(Stack[] source,Tool item,int left,bool commit,ref int emptied)
        {
            for(int i=0;i<source.Length && left>0;i++)
            {
                var stack=source[i];
                if(stack.item!=item || stack.count==0) continue;
                int take=Math.Min(left,stack.count);
                left-=take;
                stack.count-=take;
                if(stack.count==0) emptied++;
                if(commit) source[i]=stack.count==0?default:stack;
            }
            return left;
        }

        public string CookingBlock(KitchenRecipe recipe,bool useChest,bool eat)
        {
            if(recipe==null) return "Unknown recipe";
            if(minutes+recipe.minutes>=1560) return "Too late to cook";
            if(!HasIngredients(recipe,useChest)) return "Missing ingredients";
            if(eat && !BenefitsFrom(recipe.serving)) return "Already full";
            if(Room(recipe.dish)>=recipe.portions-(eat?1:0)) return "";
            int emptied=0;
            foreach(var part in recipe.ingredients)
                UseIngredient(bag,part.item,part.count,false,ref emptied);
            return emptied>0?"":"Backpack full";
        }

        public bool Cook(KitchenRecipe recipe,bool useChest,bool eat)
        {
            if(CookingBlock(recipe,useChest,eat)!="") return false;
            int emptied=0;
            foreach(var part in recipe.ingredients)
            {
                int left=UseIngredient(bag,part.item,part.count,true,ref emptied);
                if(left>0 && useChest) UseIngredient(chest,part.item,left,true,ref emptied);
            }
            int packed=recipe.portions-(eat?1:0);
            if(packed>0) Add(recipe.dish,packed);
            AdvanceMinutes(recipe.minutes);
            if(eat) Restore(recipe.serving);
            return true;
        }
    }
}
