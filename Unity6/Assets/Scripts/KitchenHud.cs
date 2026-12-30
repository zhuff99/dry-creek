using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        bool cooking,useChest;
        KitchenRecipe chosenDish;
        string kitchenNote="";

        void OpenKitchen()
        {
            if(place!=Place.Cabin) return;
            ClosePanels(); cooking=true; useChest=false; noticeUntil=0;
            kitchenNote="";
            chosenDish=System.Array.Find(KitchenRecipe.All,r=>state.HasIngredients(r,false))??KitchenRecipe.All[0];
            BookMaterials(); HideCone(); Play("Menu8");
        }

        void PrepareMeal(bool eat)
        {
            if(!cooking || place!=Place.Cabin || !state.Cook(chosenDish,useChest,eat)) return;
            int n=chosenDish.portions-(eat?1:0);
            kitchenNote=eat?n>0?"Ate one and packed "+n+".":"Ate one serving.":"Packed "+n+(n==1?" serving.":" servings.");
            kitchenNote+="    "+chosenDish.minutes+" min elapsed.";
            mealUntil=Time.time+3;
            view.Equip(tool,armed);
            Play("Success4");
        }

        static string IngredientSource(Tool item) => item switch {
            Tool.Ear or Tool.Pintos=>"Harvest",
            Tool.Milk=>"Cow",
            Tool.Egg=>"Hen",
            Tool.Cheese or Tool.Butter=>"Dairy",
            Tool.Meal=>"Mill",
            Tool.Meat=>"Snake",
            _=>"" };

        void KitchenHud()
        {
            const float w=446,h=550;
            float mid=Width/2,y=Height/2-h/2,left=mid-w+29,right=mid+31;
            var green=new Color(.12f,.32f,.26f);
            var line=new Color(.42f,.22f,.08f,.36f);
            var mouse=Event.current.mousePosition;
            Fill(new Rect(0,0,Width,Height),new Color(.045f,.027f,.04f,.46f));
            GUI.DrawTexture(new Rect(mid-w-22,y-20,2*w+44,h+40),leather);
            for(int side=0;side<2;side++)
            {
                var uv=new Rect(1-side,0,side==0?-1:1,1);
                float edge=side==0?mid-w:mid;
                Fill(new Rect(edge+(side==0?-4:4),y+5,w,h),new Color(.67f,.52f,.31f));
                GUI.DrawTextureWithTexCoords(new Rect(edge,y,w,h),paper,uv);
                GUI.DrawTextureWithTexCoords(new Rect(mid-42+side*42,y,42,h),shade,uv);
                for(int row=0;row<2;row++)
                    GUI.DrawTextureWithTexCoords(new Rect(side==0?mid-w-22:mid+w-12,row==0?y-20:y+h-14,34,34),brass,new Rect(side,row,side==0?1:-1,row==0?1:-1));
            }

            Text(left,y+17,389,"Cabin cookbook",27,Oxblood,true,TextAnchor.MiddleCenter);
            Text(left,y+58,389,Clock()+"     •     Food "+Mathf.RoundToInt(state.Food)+"%     •     Water "+Mathf.RoundToInt(state.Hydration)+"%",16,Sepia,false,TextAnchor.MiddleCenter);
            Fill(new Rect(left,y+93,385,1),line);
            for(int i=0;i<KitchenRecipe.All.Length;i++)
            {
                var r=KitchenRecipe.All[i];
                float top=y+99+49*i;
                var row=new Rect(left,top,385,46);
                bool ready=state.HasIngredients(r,useChest),current=chosenDish==r;
                if(current || row.Contains(mouse)) Fill(row,current?green:new Color(.66f,.38f,.13f,.17f));
                GUI.DrawTexture(new Rect(left+6,top+2,42,42),Icon(r.dish));
                Text(left+58,top+8,214,r.Name,17,current?Ivory:Sepia,true);
                string status=state.minutes+r.minutes>=1560?"Too late":ready?"Ready":"Need items";
                Text(left+263,top+9,108,status,15,current?Ivory:ready?green:Faded,false,TextAnchor.MiddleRight);
                if(GUI.Button(row,GUIContent.none,GUIStyle.none))
                {
                    chosenDish=r; kitchenNote=""; Play("Move1");
                }
            }
            var toggle=new Rect(left,y+496,385,36);
            Fill(toggle,toggle.Contains(mouse)?new Color(.59f,.32f,.11f,.21f):new Color(.53f,.29f,.12f,.11f));
            Fill(new Rect(left+11,y+505,18,18),useChest?green:Faded);
            if(!useChest) Fill(new Rect(left+13,y+507,14,14),Ivory);
            else Text(left+11,y+501,18,"×",15,Ivory,true,TextAnchor.MiddleCenter);
            Text(left+37,y+500,345,"Use chest for missing ingredients",16,Sepia);
            if(GUI.Button(toggle,GUIContent.none,GUIStyle.none)) { useChest=!useChest; kitchenNote=""; Play("Move1"); }

            var dish=chosenDish;
            Text(right,y+17,292,"R I V E R   R A N C H",14,Oxblood,true);
            var close=new Rect(right+292,y+15,92,32);
            Fill(close,close.Contains(mouse)?Oxblood:Sepia);
            Text(close.x,close.y+2,92,"Close   E",15,Ivory,false,TextAnchor.MiddleCenter);
            if(GUI.Button(close,GUIContent.none,GUIStyle.none)) { ClosePanels(); return; }
            Fill(new Rect(right,y+55,384,1),line);
            GUI.DrawTexture(new Rect(right,y+65,125,125),Icon(dish.dish));
            Text(right+137,y+75,250,dish.Name,22,Oxblood,true);
            Text(right+137,y+115,245,dish.minutes+" min     •     "+dish.portions+(dish.portions==1?" serving":" servings"),16,Sepia);
            Text(right+137,y+144,245,"Sells for $"+dish.price+" each",15,Faded);

            Fill(new Rect(right,y+198,384,36),green);
            Text(right,y+202,384,"Each serving      "+dish.serving.Benefits,16,Ivory,true,TextAnchor.MiddleCenter);
            Text(right,y+241,167,"Ingredients",17,Sepia,true);
            Text(right+162,y+245,119,"Have / Need",14,Faded,false,TextAnchor.MiddleCenter);
            Text(right+290,y+245,90,"Source",14,Faded,false,TextAnchor.MiddleRight);
            for(int i=0;i<dish.ingredients.Length;i++)
            {
                var (item,need)=dish.ingredients[i];
                int have=state.KitchenStock(item,useChest);
                float top=y+276+42*i;
                Fill(new Rect(right,top,384,1),line);
                GUI.DrawTexture(new Rect(right,top+3,36,36),Icon(item));
                Text(right+42,top+7,132,state.Title(item),16,Sepia);
                Text(right+162,top+6,119,have+" / "+need,17,have>=need?green:Oxblood,true,TextAnchor.MiddleCenter);
                Text(right+290,top+7,90,IngredientSource(item),15,Faded,false,TextAnchor.MiddleRight);
            }

            string serve=state.CookingBlock(dish,useChest,true),pack=state.CookingBlock(dish,useChest,false);
            string help=dish.portions==1?"Eat now or put the meal in your pack.":"Eat one now and pack the rest, or pack them all.";
            if(serve!="" && pack!="") help=pack;
            else if(serve!="") help="You're full. Pack this batch for later.";
            else if(pack!="") help="Backpack full. You can still eat one here.";
            Text(right,y+408,384,Time.time<mealUntil && kitchenNote!=""?kitchenNote:help,15,Sepia,false,TextAnchor.MiddleCenter);

            bool Action(float x,string label,string issue)
            {
                var rect=new Rect(x,y+450,186,48);
                Fill(rect,issue!=""?new Color(.71f,.59f,.44f):rect.Contains(mouse)?Sepia:green);
                Text(x,rect.y+9,186,label,17,issue!=""?Faded:Ivory,true,TextAnchor.MiddleCenter);
                return issue=="" && GUI.Button(rect,GUIContent.none,GUIStyle.none);
            }
            if(Action(right,"Cook & eat",serve)) PrepareMeal(true);
            if(Action(right+198,"Cook & pack",pack)) PrepareMeal(false);
            Text(right,y+503,384,"Time passes only when you cook.",14,Faded,false,TextAnchor.MiddleCenter);
        }
    }
}
