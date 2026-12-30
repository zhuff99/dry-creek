using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        static Texture2D ProduceIcon(bool egg)
        {
            string[] art=egg?new[]{
                ".....ddd.....","....dwwwd....","...dwwwwwd...","..dwwwwwwgd..",
                "..dwwwwwwgd..",".dwwwwwwwggd.",".dwwwwwwwggd.",".dwwwwwwgggd.",
                ".dwwwwwggggd.","..dwwgggggd..","...dgggggd...","....ddddd...."
            }:new[]{
                "....ddddd....","...drrrrrd...","...ddddddd...","....dwwbd....",
                "....dwwbd....","...dwwwbbd...","..dwwwwwbbd..","..dwwwwwbbd..",
                "..drrrrrrrd..","..drrrrrrrd..","..dwwwwwbbd..","..dwwwwbbbd..","...ddddddd..."
            };
            var result=new Texture2D(13,art.Length,TextureFormat.RGBA32,false);
            for(int y=0;y<art.Length;y++)
            for(int x=0;x<13;x++)
                result.SetPixel(x,art.Length-1-y,art[y][x] switch {
                    'd'=>Ink(0x472a29),'w'=>Ink(0xfff5d6),'g'=>Ink(0xf0bf7a),'b'=>Ink(0x83becb),
                    'r'=>Ink(0xd55236),_=>new Color32(0,0,0,0)});
            result.Apply(); result.filterMode=FilterMode.Point;
            return result;
        }

        static Texture2D HayIcon()
        {
            string[] art={
                ".....d......","....dyd..d..","..d.dyd.dyd.",".dyd.g.dyd..",
                "..dygggy....",".dddddddddd.",".dccwwwwccd.",".dcggggggcd.",
                ".dcgwywggcd.",".dcggywggcd.",".dccwwwwccd.",".dddddddddd."
            };
            var icon=new Texture2D(12,12,TextureFormat.RGBA32,false);
            for(int y=0;y<12;y++)
            for(int x=0;x<12;x++)
                icon.SetPixel(x,11-y,art[y][x] switch {
                    'd'=>Ink(0x44272a),'y'=>Ink(0xffc137),'g'=>Ink(0x648041),'c'=>Ink(0xd59856),
                    'w'=>Ink(0xffedac),_=>new Color32(0,0,0,0)});
            icon.Apply(); icon.filterMode=FilterMode.Point;
            return icon;
        }

        void BarnOverlay()
        {
            for(int i=0;i<6;i++)
            {
                var a=state.InPen(i);
                if(a==null || state.Outside) continue;
                Vector3 p=cam.WorldToScreenPoint(view.PenPosition(i)+Vector3.up*(a.Cow?(a.Adult?2.22f:1.68f):1.42f));
                float x=p.x/Scale,y=Height-p.y/Scale;
                if(i==1 || i==2) x-=64;
                bool selected=i==heartPen && Time.time<heartUntil;
                string label=selected?"♥   "+a.name:a.name+(a.ready>0?"    +"+a.ready:"");
                float width=Mathf.Max(80,17+label.Length*9);
                Fill(new Rect(x-width/2,y-14,width,28),Ebony);
                Text(x-width/2,y-14,width,label,15,selected?new Color(1,.55f,.47f):a.ready>0?Gold:Ivory,true,TextAnchor.MiddleCenter);
            }
            Frame(Width/2-335,Height-111,670,39);
            Center(Height-106,"L   Ledger     •     F   Feed     •     R   Water     •     G   Gather     •     P   Grazing",16,Ivory);
            float side=Width-216;
            Frame(side,Height-155,194,135);
            Text(side+13,Height-148,173,"Barn chores",18,Gold,true);
            Text(side+13,Height-116,173,"Hungry     "+state.Hungry+"     /     "+state.Feed+" feed",15,Ivory);
            Text(side+13,Height-88,173,"Thirsty     "+state.Thirsty+"     /     "+state.water+" water",15,Ocean);
            Text(side+13,Height-59,173,"Milk  "+state.Ready(Tool.Milk)+"       Eggs  "+state.Ready(Tool.Egg),15,Ivory);
        }

        void SaveName()
        {
            if(!state.Rename(naming,animalName)) { BarnNote("Choose a name of up to 12 characters.",false); return; }
            naming=null;
            BarnNote("Name saved.");
        }

        void EditName()
        {
            float x=Width/2-219,y=Height/2-132;
            Frame(x,y,438,264);
            Center(y+17,"Name your "+naming.Kind.ToLower(),25,Gold,true);
            GUI.SetNextControlName("AnimalName");
            var style=new GUIStyle(GUI.skin.textField){font=sans,fontSize=21,alignment=TextAnchor.MiddleCenter};
            animalName=GUI.TextField(new Rect(x+40,y+76,358,46),animalName,12,style);
            if(focusName) { GUI.FocusControl("AnimalName"); focusName=false; }
            if(Button(new(x+40,y+148,165,41),"Cancel")) naming=null;
            if(Button(new(x+232,y+148,166,41),"Save name")) SaveName();
            Center(y+205,Time.time<barnUntil?barnMessage:"Enter to save    /    Escape to cancel",15,Muted);
        }

        void BarnLedger()
        {
            if(naming!=null) { EditName(); return; }
            float x=Width/2-475,y=Height/2-322;
            Frame(x,y,950,644);
            Text(x+24,y+15,470,"Barn ledger",30,Gold,true);
            Text(x+291,y+23,634,state.Season+"   "+state.SeasonDay+" / 7     •     $"+state.cash+"     •     "+state.fiber+" fiber     •     "+state.water+" water     •     "+state.hay+" hay",17,Ivory,false,TextAnchor.MiddleRight);
            Text(x+25,y+62,910,state.Outside?"Grazing until 6 PM. Keep water topped up. Click animals outside to pet them.":"Each animal needs 1 hay or fiber and 1 water per day. Click a name to change it.",16,Muted);
            string[] headings={"ANIMAL    /    EDIT","GROWTH","CONDITION","BOND","TODAY","READY"};
            int[] offsets={38,194,327,444,533,697};
            for(int i=0;i<headings.Length;i++) Text(x+offsets[i],y+103,145,headings[i],13,Gold);
            for(int i=0;i<6;i++)
            {
                float top=y+135+i*53;
                var a=state.InPen(i);
                Fill(new Rect(x+24,top,902,48),new Color(.24f,.167f,.13f));
                if(a==null)
                {
                    bool cow=i<3;
                    Text(x+38,top+9,289,(cow?"Cattle stall   ":"Nest box   ")+(i%3+1),16,Muted);
                    Text(x+327,top+9,403,cow?"Calf    /    3 days of care for milk":"Chick    /    2 days of care for eggs",16,Ivory);
                    if(Button(new(x+694,top+5,217,38),cow?"Buy calf":"Buy chick","$"+RanchState.AnimalCost(cow))) Purchase(cow,i);
                    continue;
                }
                var nameRect=new Rect(x+30,top+2,149,44);
                bool hover=nameRect.Contains(Event.current.mousePosition);
                Text(x+38,top+1,150,a.name,16,hover?Gold:Ivory,true);
                if(GUI.Button(nameRect,GUIContent.none,GUIStyle.none))
                {
                    naming=a; animalName=a.name; salePen=-1; barnUntil=0; focusName=true;
                }
                Text(x+38,top+22,150,a.Kind,13,Muted);
                if(salePen==i)
                {
                    Text(x+194,top+9,316,"Sell "+a.name+" for $"+a.Sale+"?",17,Gold);
                    if(Button(new(x+541,top+5,177,38),"Keep")) salePen=-1;
                    if(Button(new(x+732,top+5,179,38),"Confirm sale"))
                    {
                        salePen=-1;
                        if(state.SellAnimal(a))
                        {
                            BarnNote(a.name+" sold for $"+a.Sale+"."); Play("Coin2");
                            view.Draw(state,pos,face,false,false,0);
                        }
                        else BarnNote("Gather produce before selling.",false);
                    }
                    continue;
                }
                Text(x+194,top+9,124,a.Adult?"Adult":a.caredDays+" / "+a.GrowDays+" days",16,Ivory);
                for(int n=0;n<5;n++)
                    Fill(new Rect(x+328+n*16,top+20,13,9),n<a.condition?Ocean:Ebony);
                Text(x+444,top+9,82,a.affection+" / 5",16,Gold);
                Text(x+533,top+3,158,a.fed?"Fed":"Needs feed",14,a.fed?Ocean:Gold);
                Text(x+533,top+23,158,a.watered?"Watered":"Needs water",14,a.watered?Ocean:Gold);
                GUI.DrawTexture(new Rect(x+696,top+11,25,25),icons[(int)a.Product]);
                Text(x+728,top+9,58,a.ready.ToString(),16,Ivory);
                if(Button(new(x+786,top+5,125,38),"Sell","$"+a.Sale)) salePen=i;
            }
            if(Button(new(x+24,y+470,202,41),"Feed all",state.Hungry+" left")) TendHerd(true);
            if(Button(new(x+235,y+470,202,41),"Water all",state.Thirsty+" left")) TendHerd(false);
            if(Button(new(x+446,y+470,220,41),"Gather produce","›")) Gather();
            if(Button(new(x+675,y+470,251,41),"Buy 5 fiber","$10"))
            {
                if(state.cash<10) BarnNote("Not enough cash.",false);
                else if(!state.Add(Tool.Fiber,5)) BarnNote("Backpack full.",false);
                else { state.cash-=10; Play("Coin2"); BarnNote("Five portions of feed added."); }
            }
            if(Button(new(x+24,y+520,305,41),state.turnout?"Stop daily grazing":"Start daily grazing","P")) TurnOut();
            if(Button(new(x+338,y+520,247,41),"Buy hay seeds","$4"))
            {
                if(state.Buy(10)) { BarnNote("Seeds in pack. Sow on tilled soil, water for 3 days, then cut with a scythe."); view.Equip(tool,false); }
                else BarnNote(state.ShopError(10),false);
            }
            Text(x+597,y+526,330,"Winter hay     "+state.hay+" / "+state.WinterNeed+" portions",17,state.hay>=state.WinterNeed?Ocean:Gold,true,TextAnchor.MiddleCenter);
            string tip=state.Winter?"Winter    /    Grass is dormant. Feeding uses stored hay first, then fiber.":
                state.Outside?state.grazing.Fresh(state.day)+" grass tiles left. Grass regrows in two mornings. Herd returns at 6 PM.":
                state.pastures.Count==0?"Use the saw and B → Fencing → Pasture. Enclose bare ground with a gate.":
                "Grazing feeds the herd daily. Water as usual. Store seven hay per animal before winter.";
            Center(y+569,Time.time<barnUntil?barnMessage:tip,16,Gold);
            Center(y+603,"Hay    /    Water 3 days, scythe for 4 portions         •         L or E    Close",15,Muted);
        }
    }
}
