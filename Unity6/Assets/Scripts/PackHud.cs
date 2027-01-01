using System;
using System.Threading.Tasks;
using UnityEngine;

namespace DryCreek
{
    // The backpack with the rancher beside it, and the tailor's counter.
    public partial class RanchGame
    {
        const float PackWide=970,PackTall=430,TailorWide=940,TailorTall=560;
        int dragWorn=-1; float mirrorTurn=-22; bool turning; Tool trying; Vector3 tradingAt;
        bool AtTailor => place==Place.Indoors && visiting==Town.Index(Kind.Tailor);
        Rect PackFrame => new(Width/2-PackWide/2,Height/2-PackTall/2+44,PackWide,PackTall);
        Rect PackSlot(int i) => new(PackFrame.x+358+i%9*65,PackFrame.y+117+i/9*65+(i>=9?16:0),60,60);
        Rect WornSlot(int i) => new(PackFrame.x+(i<4?22:266),PackFrame.y+77+i%4*76,60,60);
        Rect PackGlass => new(PackFrame.x+90,PackFrame.y+77,168,302);

        // Clothes are sculpted in the background at the start, and photographed a few at a time.
        Task<Model>[] fittings; int fitted;
        void PictureClothes()
        {
            if(fittings==null) { fittings=new Task<Model>[Garment.All.Length]; for(int i=0;i<fittings.Length;i++) { var item=Garment.All[i].item; fittings[i]=Task.Run(()=>ItemModels.Icon(item)); } }
            if(fitted>=fittings.Length || !fittings[fitted].IsCompleted) return;
            Pictures(take =>
            {
                for(int n=0;n<3 && fitted<fittings.Length && fittings[fitted].IsCompleted;n++,fitted++)
                {
                    var g=Garment.All[fitted]; var photo=take(fittings[fitted].Result,g.slot==Worn.Sidearm?Quaternion.Euler(0,0,24):Quaternion.Euler(g.slot==Worn.Hat?-16:-9,24,0));
                    if(photo) icons[(int)g.item]=photo; fittings[fitted]=null;
                }
            });
        }

        // Once a frame while the figure can be seen.
        void Mirror()
        {
            if(!backpack && !(shopping && AtTailor)) return;
            var worn=state.worn; var g=Garment.Of(trying);
            if(shopping && g!=null) { worn=(Tool[])worn.Clone(); worn[(int)g.slot]=trying; }
            view.Mirror(worn,mirrorTurn);
        }
        void Glass(Rect r)
        {
            Fill(r,new Color(.36f,.25f,.17f)); var inside=new Rect(r.x+3,r.y+3,r.width-6,r.height-6); Fill(inside,new Color(.70f,.55f,.39f));
            if(view.Reflection) GUI.DrawTexture(inside,view.Reflection,ScaleMode.ScaleAndCrop,false);
            var e=Event.current;
            if(e.type==EventType.MouseDown && e.button==0 && drag<0 && dragWorn<0 && r.Contains(e.mousePosition)) { turning=true; e.Use(); }
            else if(turning && e.type==EventType.MouseDrag) { mirrorTurn-=e.delta.x*.9f; e.Use(); }
            else if(turning && e.type==EventType.MouseUp) { turning=false; e.Use(); }
        }

        void Mutter(string words) { mealNote=words; mealUntil=Time.time+2.5f; }
        // After anything goes on or comes off.
        void Rearm()
        {
            if(armed && !state.Armed) armed=aiming=false;
            view.Equip(tool,armed); Play("Menu8");
        }
        void Wear(int slot)
        {
            var item=state.bag[slot].item;
            if(!state.PutOn(slot)) { if(item!=Tool.None) { Mutter(state.Title(item)+" isn't something to wear."); Play("Cancel2"); } return; }
            Rearm(); Mutter("Wearing    /    "+state.Title(item));
        }
        void Undress(int slot,int into=-1)
        {
            var item=state.worn[slot]; if(item==Tool.None) return;
            if(!state.TakeOff((Worn)slot,into)) { Mutter("Your backpack is full."); Play("Cancel2"); return; }
            Rearm(); Mutter("Taken off    /    "+state.Title(item));
        }

        // One square with whatever is in it.
        void Cell(Rect r,Tool item,int count,Color edge,Color back,bool faded=false)
        {
            Fill(r,edge); Fill(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),back);
            if(count==0) return;
            GUI.color=faded?Muted*.55f:Color.white; GUI.DrawTexture(new Rect(r.x+6,r.y+5,r.width-12,r.width-12),Icon(item)); GUI.color=Color.white;
            if(RanchState.Max(item)>1) Quantity(r,count);
        }

        void Pack()
        {
            var f=PackFrame; var e=Event.current; var mouse=e.mousePosition; var rim=new Color(.41f,.306f,.22f);
            float left=f.x+338,wide=f.width-344;
            void Line(float y,string text,int size,Color ink,bool heading=false) => Text(left,f.y+y,wide,text,size,ink,heading,TextAnchor.MiddleCenter);
            Frame(f.x,f.y,f.width,f.height); Fill(new Rect(f.x+338,f.y+18,1,f.height-36),new Color(.48f,.34f,.22f));
            Line(13,"Backpack",29,Gold,true);
            Text(f.x+358,f.y+22,152,"Food    "+Mathf.RoundToInt(state.Food)+"%",16,FoodColor);
            Text(f.x+786,f.y+22,152,"Water    "+Mathf.RoundToInt(state.Hydration)+"%",16,Ocean,false,TextAnchor.MiddleRight);
            Line(63,"Top row is your tool bar, keys 1–9    /    Wood "+state.wood+"    Stone "+state.stone+"    Fiber "+state.fiber,16,Ivory);
            if(loot!=null) LootSide(mouse);
            else {
            Text(f.x+22,f.y+13,304,"Your outfit",25,Gold,true,TextAnchor.MiddleCenter);
            Text(f.x+22,f.y+45,304,"Drag clothes on or off",14,Muted,false,TextAnchor.MiddleCenter);
            Text(f.x+16,f.y+389,316,armed?"Revolver drawn":state.Armed?"Q    Draws your revolver":state.GunError,14,state.Armed?Muted:Gold,false,TextAnchor.MiddleCenter);
            }

            // The tool bar stands on a strip of its own.
            Fill(new Rect(PackSlot(0).x-7,PackSlot(0).y-7,594,74),new Color(.55f,.37f,.17f));
            var held=drag>=0?state.bag[drag].item:dragWorn>=0?state.worn[dragWorn]:dragLoot>=0?loot.goods[dragLoot].item:Tool.None; var garment=Garment.Of(held);
            int hover=-1,over=-1,box=-1;
            if(loot!=null) for(int i=0;i<loot.goods.Length;i++) if(LootSlot(i).Contains(mouse) && !Hidden(i)) box=i;
            for(int i=0;i<27;i++)
            {
                var r=PackSlot(i); var s=state.bag[i]; bool active=!armed && i==state.selected;
                if(r.Contains(mouse)) hover=i;
                Cell(r,s.item,s.count,hover==i?Ivory:active?Gold:rim,active?new Color(.44f,.27f,.13f):Ebony,i==drag);
                if(i<9) Text(r.x+4,r.y,19,(i+1).ToString(),12,active?Ivory:Muted);
            }
            if(loot==null) for(int i=0;i<Garment.Slots;i++)
            {
                var r=WornSlot(i); var item=state.worn[i]; if(r.Contains(mouse)) over=i;
                bool wanted=drag>=0 && garment!=null && (int)garment.slot==i;
                Cell(r,item,item==Tool.None?0:1,over==i?Ivory:wanted?Gold:rim,wanted?new Color(.44f,.27f,.13f):Ebony,i==dragWorn);
                if(item==Tool.None) Text(r.x,r.y+17,60,Garment.SlotNames[i],12,Muted,false,TextAnchor.MiddleCenter);
            }
            if(loot==null) Glass(PackGlass);

            if(PackMouse(e.type,e.button,e.shift,mouse)) { e.Use(); return; }

            string info=loot!=null?"Drag between the box and your pack":"Drag to swap    /    Shift to split    /    Drag outside to drop",note="Right-click    Eat, drink or put on    /    Tab    Close";
            var shown=held!=Tool.None?held:hover>=0?state.bag[hover].item:over>=0?state.worn[over]:box>=0?loot.goods[box].item:Tool.None;
            if(shown!=Tool.None)
            {
                int count=hover>=0 && held==Tool.None?state.bag[hover].count:dragLoot>=0?loot.goods[dragLoot].count:box>=0 && held==Tool.None?loot.goods[box].count:1; int price=RanchState.Price(shown); var portion=Serving.From(shown); var g=Garment.Of(shown);
                info=state.Title(shown)+(RanchState.Max(shown)>1?"    × "+count:"")+(price>0?"    /    $"+price+(RanchState.Max(shown)>1?" each":""):"");
                note=g!=null?g.note:portion.food>0 || portion.drink>0?"Right-click    "+portion.Benefits:shown==Tool.Bandage?"Right-click    Heals "+RanchState.Dressing:shown==Tool.Map?"Right-click to read it. Somebody buried something.":shown==Tool.Cash?"Goes straight in your pocket":shown is Tool.Silver or Tool.Locket or Tool.Watch or Tool.Nugget?"The store pays for these":note;
                if(held!=Tool.None && dragLoot<0) note=dragWorn>=0?"Drop it in your pack, or outside to leave it here":g!=null?"Drop it on yourself to put it on":note;
            }
            else if(over>=0) { info=Garment.SlotNames[over]; note="Nothing worn"; }
            bool heard=Time.time<mealUntil; Line(341,info,16,Gold); Line(382,heard?mealNote:note,15,heard?Ocean:Muted);

            if(held!=Tool.None)
            {
                float size=garment!=null?52:38; GUI.DrawTexture(new Rect(mouse.x-size/2,mouse.y-size/2,size,size),Icon(held));
                if(drag>=0 && RanchState.Max(held)>1) Text(mouse.x+12,mouse.y+5,55,quantity.ToString(),16,Ivory,true);
            }
        }
        // Picks up, puts down, wears and takes off. True when the click meant something.
        bool PackMouse(EventType type,int button,bool shift,Vector2 mouse)
        {
            if(type!=EventType.MouseDown && type!=EventType.MouseUp) return false;
            int hover=-1,over=-1; for(int i=0;i<27;i++) if(PackSlot(i).Contains(mouse)) hover=i; for(int i=0;i<Garment.Slots;i++) if(WornSlot(i).Contains(mouse)) over=i;
            if(loot!=null) { over=-1; if(LootMouse(type,button,mouse)) return true; }
            if(type==EventType.MouseDown)
            {
                if(drag>=0 || dragWorn>=0 || hover<0 && over<0) return false;
                if(button==1) { if(over>=0) Undress(over); else if(Garment.Of(state.bag[hover].item)!=null) Wear(hover); else EatFromPack(hover); }
                else if(button==0 && over>=0) { if(state.worn[over]!=Tool.None) dragWorn=over; }
                else if(button==0)
                {
                    int n=state.bag[hover].count; if(n>0) { drag=hover; quantity=shift?(n+1)/2:n; }
                    if(hover<9) Select(hover);
                }
                return true;
            }
            if(drag<0 && dragWorn<0) return false;
            bool outside=!PackFrame.Contains(mouse); int from=drag,off=dragWorn; drag=dragWorn=-1;
            if(from>=0)
            {
                if(loot==null && (over>=0 || PackGlass.Contains(mouse))) Wear(from);
                else if(hover>=0) state.Move(from,hover,quantity);
                else if(outside) Drop(state.Take(from,quantity),pos,true);
                view.Equip(tool,armed);
            }
            else if(hover>=0) Undress(off,hover);
            else if(outside) ThrowOff(off);
            return true;
        }
        // Nothing gets left on somebody else's floor, and a full pack must not lose it.
        void ThrowOff(int slot)
        {
            if(place==Place.Indoors) { Mutter("Not in here."); return; }
            Drop(state.Shed((Worn)slot),pos,true); Rearm();
        }

        void OpenTailor() { ClosePanels(); shopping=true; tradingAt=pos; trying=Tool.None; noticeUntil=0; Play("Accept4"); }
        bool TradeOver => place==Place.Indoors?!AtTailor || !Town.Lots[visiting].Open(state.minutes):!RanchState.Open(place,state.minutes);
        bool LeftCounter => place==Place.Indoors?(pos-tradingAt).sqrMagnitude>6:pos.z<-.65f;

        void Tailor()
        {
            float x=Width/2-TailorWide/2,y=Height/2-TailorTall/2; var e=Event.current; Tool hover=Tool.None;
            Frame(x,y,TailorWide,TailorTall);
            Center(y+14,"Li Mei, Tailor",28,Gold,true); Center(y+56,"$"+state.cash,17,Ivory);
            Glass(new Rect(x+26,y+100,216,378));
            Text(x+26,y+484,216,Garment.Of(trying)!=null?"How it would look":"Drag to turn",14,Muted,false,TextAnchor.MiddleCenter);
            int n=0;
            foreach(var g in Garment.All)
            {
                if(g.price==0) continue;
                var r=new Rect(x+266+n%6*109,y+100+n/6*96,102,88); n++;
                bool over=r.Contains(e.mousePosition),mine=state.Has(g.item); if(over) hover=g.item;
                Fill(r,over?Gold:new Color(.41f,.306f,.22f)); Fill(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),over?new Color(.40f,.25f,.14f):Ebony);
                GUI.color=mine?Muted:Color.white; GUI.DrawTexture(new Rect(r.x+21,r.y+3,60,60),Icon(g.item)); GUI.color=Color.white;
                Text(r.x,r.y+60,r.width,mine?"Yours":"$"+g.price,15,mine?Muted:state.cash>=g.price?Gold:new Color(1,.6f,.4f),false,TextAnchor.MiddleCenter);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) BuyClothes(g.item,e.shift);
            }
            if(e.type==EventType.Repaint) trying=hover;
            var look=Garment.Of(hover); string reason=look==null?"":state.TailorError(hover);
            Text(x+260,y+484,TailorWide-280,Time.time<noticeUntil?notice:look!=null?RanchState.Names[(int)hover]+"    /    "+look.note:"Point at something to see it on you.",16,Gold,false,TextAnchor.MiddleCenter);
            Text(x+260,y+516,TailorWide-280,reason!=""?reason:"Click    Buy    /    Shift + click    Buy and put on    /    E    Close",15,Muted,false,TextAnchor.MiddleCenter);
        }
        void BuyClothes(Tool item,bool wear)
        {
            string reason=state.TailorError(item);
            if(reason!="") { Tell(reason+"."); Play("Cancel2"); return; }
            state.BuyGarment(item); Play("Coin2");
            if(wear) state.PutOn(Array.FindIndex(state.bag,s=>s.item==item));
            view.Equip(tool,false); Tell(RanchState.Names[(int)item]+(wear?"    /    It suits you.":"    /    Folded into your pack."));
        }
    }
}
