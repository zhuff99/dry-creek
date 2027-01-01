using System;
using UnityEngine;

namespace DryCreek
{
    // Going through boxes. The world carries on behind the window, and each thing takes a moment to turn up.
    public partial class RanchGame
    {
        Opened loot; string lootName=""; Vector3 lootAt; int dragLoot=-1; float rummaged; int turnedUp;
        const float Rummaging=.42f;
        Rect LootSlot(int i) => new(PackFrame.x+38+i%4*65,PackFrame.y+98+i/4*65,60,60);
        static Vector3 CacheSpot(Cache c) => new(Country.Sites[c.site].x+c.x,0,Country.Sites[c.site].z+c.z);

        void OpenLoot(Opened o,string name,Vector3 at)
        {
            ClosePanels(); loot=o; lootName=name; lootAt=at; rummaged=0; turnedUp=0; backpack=true; armed=aiming=false; view.Equip(tool,false); Play("Accept4");
        }
        void Unpack(float dt)
        {
            if(loot==null) return;
            rummaged+=dt; int seen=Mathf.Min(RanchState.LootSlots,(int)(rummaged/Rummaging));
            for(;turnedUp<seen;turnedUp++) if(loot.goods[turnedUp].count>0) Play(loot.goods[turnedUp].item==Tool.Cash?"Coin2":"Move1");
        }
        bool Hidden(int i) => i>=turnedUp && loot.goods[i].count>0;
        int LastFull() { int n=0; for(int i=0;i<loot.goods.Length;i++) if(loot.goods[i].count>0) n=i+1; return n; }

        void TakeLoot(int i,int into=-1)
        {
            var s=loot.goods[i]; if(s.count==0 || Hidden(i)) return;
            if(!state.Loot(loot.goods,i,into)) { Mutter("No room for "+state.Title(s.item).ToLower()+"."); Play("Cancel2"); return; }
            Play(s.item==Tool.Cash?"Coin2":"Menu8"); Mutter(s.item==Tool.Cash?"+$"+s.count:state.Title(s.item)+(s.count>1?"    × "+s.count:"")); view.Equip(tool,armed);
        }
        // E empties the box, then closes it.
        void LootAll()
        {
            if(LastFull()==0) { ClosePanels(); return; }
            turnedUp=RanchState.LootSlots; rummaged=99; int cash=state.cash; bool left=false;
            for(int i=0;i<loot.goods.Length;i++) if(loot.goods[i].count>0) { state.Loot(loot.goods,i); left|=loot.goods[i].count>0; }
            view.Equip(tool,armed); Play(state.cash>cash?"Coin2":"Bonus3");
            if(left) Mutter("Your pack is full."); else { string got=state.cash>cash?"Took it all    /    +$"+(state.cash-cash):"Took it all"; ClosePanels(); Tell(got); }
        }

        void LootSide(Vector2 mouse)
        {
            var f=PackFrame; var rim=new Color(.41f,.306f,.22f);
            Text(f.x+22,f.y+13,304,lootName,23,Gold,true,TextAnchor.MiddleCenter);
            int full=LastFull(); bool looking=turnedUp<full;
            Text(f.x+22,f.y+52,304,looking?"Searching…":full==0?"Empty":"Drag things across, or put some back",14,Muted,false,TextAnchor.MiddleCenter);
            for(int i=0;i<loot.goods.Length;i++)
            {
                var r=LootSlot(i); var s=loot.goods[i]; bool hidden=Hidden(i) || looking && i>=turnedUp;
                Cell(r,s.item,hidden?0:s.count,r.Contains(mouse)?Ivory:i==turnedUp && looking?Gold:rim,hidden?new Color(.16f,.11f,.09f):Ebony,i==dragLoot);
                if(hidden) Text(r.x,r.y+14,60,"?",22,Muted,true,TextAnchor.MiddleCenter);
            }
            var all=new Rect(f.x+70,f.y+312,208,44);
            if(Button(all,full==0?"Close":"Take everything","E")) LootAll();
            Text(f.x+16,f.y+372,316,"Right-click takes one pile",14,Muted,false,TextAnchor.MiddleCenter);
        }
        // True when the click was about the box.
        bool LootMouse(EventType type,int button,Vector2 mouse)
        {
            int slot=-1; for(int i=0;i<loot.goods.Length;i++) if(LootSlot(i).Contains(mouse)) slot=i;
            if(type==EventType.MouseDown)
            {
                if(slot<0 || drag>=0 || dragLoot>=0) return false;
                if(loot.goods[slot].count>0 && !Hidden(slot)) { if(button==1) TakeLoot(slot); else if(button==0) dragLoot=slot; }
                return true;
            }
            if(type!=EventType.MouseUp) return false;
            if(dragLoot>=0)
            {
                int from=dragLoot,hover=-1; dragLoot=-1; for(int i=0;i<27;i++) if(PackSlot(i).Contains(mouse)) hover=i;
                if(hover>=0) TakeLoot(from,hover); else if(slot>=0 && slot!=from && loot.goods[slot].count==0) { loot.goods[slot]=loot.goods[from]; loot.goods[from]=default; Play("Move1"); }
                return true;
            }
            if(drag>=0 && slot>=0)
            {
                int from=drag; drag=-1; bool put=!Hidden(slot) && state.Stow(loot.goods,from,slot,quantity); if(put && slot>=turnedUp) turnedUp=RanchState.LootSlots;
                if(put) rummaged=99; Play(put?"Menu8":"Cancel2"); view.Equip(tool,armed); return true;
            }
            return false;
        }

        // Anything to search close by. True when it has taken over the prompt.
        bool Rummage(bool press)
        {
            foreach(var c in Cache.All)
            {
                var at=CacheSpot(c); var d=at-pos; d.y=0; if(d.sqrMagnitude>2.7f) continue;
                bool empty=state.Emptied(c); prompt=empty?c.name+"    /    Empty":"E    Search    /    "+c.name; if(press) OpenLoot(state.Open(c),c.name,at); return true;
            }
            var hole=new Vector3(state.digX,0,state.digZ); var far=hole-pos; far.y=0;
            if(far.sqrMagnitude<5)
            {
                if(state.digDay>0)
                {
                    bool spade=state.Own(Tool.Hoe) || state.Own(Tool.Pick); prompt=spade?"E    Dig here    /    30 minutes, "+RanchState.DigCost+" energy":"This is the spot. Bring a hoe or a pickaxe.";
                    if(press && spade) { var o=state.Dig(); if(o==null) { Tell("You're too tired to dig."); Play("Cancel2"); } else { Play("Success4"); OpenLoot(o,"Buried chest",hole); } }
                    return true;
                }
                var old=state.opened.Find(o=>o.id==RanchState.BuriedId);
                if(old!=null && Array.Exists(old.goods,g=>g.count>0)) { prompt="E    Search    /    Buried chest"; if(press) OpenLoot(old,"Buried chest",hole); return true; }
            }
            return false;
        }

        // Things from the pack that are used and aren't a meal.
        bool UseFind(int slot)
        {
            var item=state.bag[slot].item;
            if(item==Tool.Bandage)
            {
                bool done=state.Bind(slot); Mutter(done?"Patched up    /    Health "+state.health+" of 10":"You aren't hurt."); Play(done?"Accept4":"Cancel2"); return true;
            }
            if(item!=Tool.Map) return false;
            if(!state.ReadMap(slot)) { Mutter("Finish the map you're on first."); Play("Cancel2"); return true; }
            waypoint=new Vector3(state.digX,0,state.digZ); ClosePanels(); Banner("X marks the spot","Marked on your map    /    Bring a hoe or a pickaxe"); Play("Success4"); return true;
        }

        void Treasure() => view.MarkDig(state.digX,state.digZ,state.digDay>0?1:state.opened.Exists(o=>o.id==RanchState.BuriedId)?2:0);

        void WakeAtDoctor()
        {
            riding=false; int lot=Town.Index(Kind.Doctor);
            summary=state.Rescued().Split(new[]{"   |   "},StringSplitOptions.None); summaryTime=capture?0:3.6f; noticeUntil=0;
            ResetAnimals(); view.NewDay(state); visiting=view.visiting=lot; Rooms.Enter(lot); Change(Place.Indoors,new(0,0,-1.4f-Rooms.Deep(Place.Indoors)),Vector3.back);
            saveMessage=sandbox?"Test ranch    /    Saving off":Save()?"Saved":"Save failed"; Play("Hit2"); WakeAudio();
        }
    }

    public sealed partial class RanchView
    {
        Transform digMark; (float,float,int) dug;
        // Two crossed planks over something buried, then the chest in its hole.
        public void MarkDig(float x,float z,int what)
        {
            if(dug==(x,z,what)) return;
            dug=(x,z,what); if(digMark) UnityEngine.Object.Destroy(digMark.gameObject); digMark=null; if(what==0) return;
            var m=new Model();
            for(int i=0;i<13;i++) { float a=i*.483f; Stones.Lay(m,(what==1?.95f:1.05f)*Mathf.Cos(a),.05f,(what==1?.95f:1.05f)*Mathf.Sin(a),.17f,.12f,.15f,i%2==0?0x9a7a58:0x7d6146); }
            if(what==1) { m.Box(0,.06f,0,1.25f,.05f,.17f,0x8f7d6b,0,43); m.Box(0,.10f,0,1.25f,.05f,.17f,0x74655a,0,-47); }
            else { m.Box(0,.012f,0,1.5f,.02f,1.3f,0x4a3526,0,8); m.Set(Kit.Chest,0,-.14f,0,172); }
            digMark=Make("Dig here",m,OnGround(x,z));
        }
    }
}
