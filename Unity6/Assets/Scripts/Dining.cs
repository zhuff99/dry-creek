using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        bool dining;
        string mealNote="";
        float mealUntil;
        static readonly Color FoodColor=new(.69f,.83f,.36f);
        bool AtEatery => place==Place.Indoors && visiting>=0 && Dish.Menu(Town.Lots[visiting].kind).Length>0;

        // The long bar and the kitchen counter sit along the rear wall of their respective rooms.
        bool AtCounter()
        {
            if(!AtEatery) return false;
            bool bar=Town.Lots[visiting].kind==Kind.Saloon;
            float reach=Rooms.Deep(place)+1.55f-pos.z;
            return reach>=0 && reach<2.3f && Mathf.Abs(pos.x+(bar?3.1f:1.9f))<(bar?5:4.3f);
        }

        void OpenDining()
        {
            if(!AtEatery) return;
            if(!Town.Lots[visiting].Open(state.minutes)) { Tell("Service has ended for the day."); return; }
            ClosePanels(); dining=true; mealNote=""; mealUntil=noticeUntil=0;
            Play("Menu8");
        }

        void BuyDish(int index)
        {
            if(!dining || !AtEatery) return;
            var kind=Town.Lots[visiting].kind;
            mealUntil=Time.time+2.5f;
            if(!state.OrderMeal(kind,index)) { mealNote=state.OrderBlock(kind,index); return; }
            var dish=Dish.Menu(kind)[index];
            mealNote=dish.packed==Tool.None?dish.name+" served.":dish.name+" packed.    Close the menu, then press Tab.";
            if(dish.cost>0) mealNote+="    −$"+dish.cost;
            view.Equip(tool,armed);
            Play(dish.cost>0?"Coin2":"Water9");
        }

        void EatFromPack(int slot)
        {
            var item=state.bag[slot].item; if(UseFind(slot)) return;
            var portion=Serving.From(item);
            if(portion.food==0 && portion.drink==0) return;
            mealUntil=Time.time+2.5f;
            if(!state.Consume(slot)) { mealNote="Already full."; return; }
            bool drink=portion.drink>portion.food;
            mealNote=(drink?"Drank ":"Ate ")+state.Title(item).ToLower()+".    Food "+Mathf.RoundToInt(state.Food)+"%    Water "+Mathf.RoundToInt(state.Hydration)+"%";
            view.Equip(tool,armed);
            Play(drink?"Water9":"Accept4");
        }

        void DrinkAtWell(bool press)
        {
            bool can=state.Own(Tool.Water) && state.water<RanchState.Capacity;
            prompt=can?"E    Drink and fill watering can":"E    Drink from the well";
            if(!press) return;
            state.thirst=0;
            if(can) state.water=RanchState.Capacity;
            Play("Water9"); Tell(can?"Thirst quenched.    Can filled.":"Thirst quenched.");
        }

        void NeedMeter(float top,string label,float value,Color color)
        {
            bool low=value<25;
            Text(39,top,76,label+(low?" !":""),12,low?Gold:Muted);
            Meter(111,top+9,value/100,low?new Color(1,.44f,.19f):color);
        }

        void DiningShortcut()
        {
            bool home=place==Place.Cabin;
            var r=new Rect(Width-211,sandbox?238:197,187,36);
            Fill(r,r.Contains(Event.current.mousePosition)?new Color(.45f,.27f,.15f):new Color(.13f,.28f,.24f));
            Text(r.x+14,r.y+4,24,home?"K":"N",15,Gold,true);
            Text(r.x+38,r.y+4,145,home?"Cabin kitchen":Town.Lots[visiting].Open(state.minutes)?"Food & drinks":"Service ended",15,Ivory);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none))
            {
                if(home) OpenKitchen(); else OpenDining();
            }
        }

        void DiningHud()
        {
            var lot=Town.Lots[visiting];
            var menu=Dish.Menu(lot.kind);
            bool cafe=lot.kind==Kind.Cafe;
            Color house=cafe?new(.13f,.30f,.25f):new(.44f,.16f,.12f);
            Color page=new(.96f,.88f,.72f),ink=new(.21f,.13f,.09f),faint=new(.43f,.33f,.24f);
            float x=Width/2-384,y=Height/2-279;
            Fill(new Rect(0,0,Width,Height),new Color(.05f,.025f,.01f,.42f));
            Frame(x,y,768,558);
            Fill(new Rect(x+8,y+8,752,76),house);
            Center(y+11,lot.name,30,Ivory,true);
            Center(y+51,"D R Y   C R E E K      •      "+ClockTime(lot.Hours.from)+" to "+ClockTime(lot.Hours.to),14,Ivory);
            Text(x+31,y+94,150,"$"+state.cash,20,Gold,true);
            void Gauge(float left,string name,float amount,Color color)
            {
                Text(left,y+96,114,name+"   "+Mathf.RoundToInt(amount)+"%",15,Ivory);
                Meter(left+107,y+106,amount/100,color);
            }
            Gauge(x+192,"Food",state.Food,FoodColor);
            Gauge(x+491,"Water",state.Hydration,Ocean);

            Fill(new Rect(x+8,y+136,752,344),page);
            Fill(new Rect(x+383,y+152,2,209),new Color(.5f,.3f,.1f,.3f));
            void HeadingAt(float left,string label)
            {
                Text(left,y+146,334,label,18,house,true,TextAnchor.MiddleCenter);
                Fill(new Rect(left,y+181,334,1),house);
            }
            HeadingAt(x+28,cafe?"From the skillet":"From the smokehouse");
            HeadingAt(x+406,"Drinks");
            Fill(new Rect(x+8,y+372,752,37),house);
            Center(y+375,"For the trail     •     Packed to go",16,Ivory,true);
            string hint="";
            for(int i=0;i<menu.Length;i++)
            {
                var dish=menu[i];
                bool pack=dish.packed!=Tool.None;
                float left=x+(i<3 || i==6?28:406),top=y+(pack?414:186+i%3*60);
                var r=new Rect(left,top,334,56);
                string issue=state.OrderBlock(lot.kind,i);
                bool hover=r.Contains(Event.current.mousePosition),ok=issue=="";
                if(hover)
                {
                    Fill(r,new Color(.6f,.36f,.1f,.13f));
                    hint=ok?(pack?"Pack one":"Order now")+"    /    "+dish.name:issue;
                }
                if(pack) GUI.DrawTexture(new Rect(left,top+3,50,50),Icon(dish.packed));
                float nameX=left+(pack?51:6);
                Text(nameX,top,233,dish.name,17,ink,true);
                Text(nameX,top+25,228,dish.serving.Benefits,15,faint);
                Fill(new Rect(left+263,top+9,68,37),ok?hover?ink:house:new Color(.73f,.65f,.52f));
                Text(left+263,top+12,68,dish.cost==0?"Free":"$"+dish.cost,17,ok?Ivory:ink,true,TextAnchor.MiddleCenter);
                if(!pack && i%3!=2) Fill(new Rect(left,top+58,334,1),new Color(.5f,.3f,.1f,.23f));
                if(ok && GUI.Button(r,GUIContent.none,GUIStyle.none)) BuyDish(i);
            }
            Text(x+27,y+503,558,Time.time<mealUntil?mealNote:hint!=""?hint:"Click a dish or drink to enjoy it here.    Time is paused.",16,Ivory);
            if(Button(new Rect(x+609,y+496,133,41),"Close","E")) ClosePanels();
        }
    }
}
