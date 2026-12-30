using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        Font serif, sans;
        readonly Texture2D[] icons=new Texture2D[RanchState.Names.Length];
        int drag=-1,quantity,job=6;
        static readonly int[] stock={0,1,10,5,4,2,3,7,8}, jobs={6,9};
        static readonly Color Ebony=new(.105f,.075f,.066f,.95f), Ivory=new(1,.945f,.803f),
            Gold=new(.993f,.706f,.31f), Muted=new(.811f,.727f,.601f), Ocean=new(.29f,.795f,.78f);
        // The tallest panels have no room to grow past 5%.
        float Scale => Mathf.Min(Screen.width/1280f, Screen.height/720f)*(designing || mapOpen || ledger || devOpen?Mathf.Min(prefs.size,1.05f):prefs.size);
        float Width => Screen.width/Scale;
        float Height => Screen.height/Scale;
        Rect Slot(int i,bool grid=false) => new(Width/2-290+i%9*65,grid?Height/2-85+i/9*65:Height-86,60,60);

        void InitHud()
        {
            serif=Font.CreateDynamicFontFromOSFont(new[]{"Rockwell","Georgia","Arial"},26);
            sans=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},17);
            string[] keys={"","Hoe","WateringCan","corn_seed","bean_seed","Axe","Pickaxe","Sickle","Hammer","saw","ear","pintos","Branch","Rock","Grass","coyote_pelt","Meat","revolver_rounds"};
            icons[(int)Tool.Egg]=ProduceIcon(true); icons[(int)Tool.Milk]=ProduceIcon(false);
            icons[(int)Tool.HaySeed]=HayIcon();
            for(int i=(int)Tool.Cheese;i<icons.Length;i++) icons[i]=ProductIcon((Tool)i);
            for(int i=1;i<keys.Length;i++)
            {
                icons[i]=Resources.Load<Texture2D>("Items/"+keys[i]);
                if(icons[i]) icons[i].filterMode=FilterMode.Point;
            }
        }
        void DisposeHud()
        {
            if(icons[(int)Tool.Egg]) Destroy(icons[(int)Tool.Egg]);
            if(icons[(int)Tool.Milk]) Destroy(icons[(int)Tool.Milk]);
            if(icons[(int)Tool.HaySeed]) Destroy(icons[(int)Tool.HaySeed]);
            for(int i=(int)Tool.Cheese;i<icons.Length;i++) if(icons[i]) Destroy(icons[i]);
            foreach(var photo in photos) if(photo) Destroy(photo);
            if(serif) Destroy(serif);
            if(sans) Destroy(sans);
            foreach(var icon in skyIcons) if(icon) Destroy(icon);
        }

        bool PointerOnHud()
        {
            if(LookMode) return false;
#if UNITY_EDITOR
            if(OverTuner()) return true;
#endif
            Vector2 mouse=Input.mousePosition;
            return mouse.y<130*Scale && Mathf.Abs(mouse.x-Screen.width/2f)<310*Scale || mouse.y<58*Scale && mouse.x<314*Scale ||
                   mouse.y>Screen.height-192*Scale && mouse.x<275*Scale ||
                   mouse.y>Screen.height-196*Scale && mouse.x>Screen.width-235*Scale;
        }

        static void Fill(Rect rect,Color c)
        {
            GUI.color=c;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        static void Frame(float x,float y,float w,float h)
        {
            Fill(new Rect(x+3,y+5,w,h),new Color(0,0,0,.28f));
            Fill(new Rect(x,y,w,h),Ebony);
            Fill(new Rect(x,y,w,2),Gold);
            Fill(new Rect(x+5,y+h-5,w-10,1),new Color(.8f,.55f,.28f,.38f));
        }

        void Text(float x,float y,float w,string value,int size,Color c,bool title=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var style=new GUIStyle(GUI.skin.label) {font=title?serif:sans,fontSize=size,alignment=align,
                fontStyle=title?FontStyle.Bold:FontStyle.Normal,wordWrap=false,clipping=TextClipping.Clip};
            style.normal.textColor=c;
            GUI.Label(new Rect(x,y,w,size+12),value,style);
        }

        void Center(float y,string text,int size,Color color,bool title=false) =>
            Text(Width/2-355,y,710,text,size,color,title,TextAnchor.MiddleCenter);

        void Meter(float x,float y,float fraction,Color color)
        {
            Fill(new Rect(x,y,134,7),new Color(.34f,.265f,.22f));
            Fill(new Rect(x,y,134*Mathf.Clamp01(fraction),7),color);
        }

        string Clock()
        {
            int m=(int)(state.minutes/10)*10;
            int h=(m/60)%24;
            return ((h+11)%12+1)+":"+(m%60).ToString("00")+(h<12?" AM":" PM");
        }

        void Title()
        {
            float x=Width-463,y=Height/2-252;
            Fill(new Rect(0,0,Width,Height),new Color(.083f,.042f,.044f,.16f));
            Frame(x,y,396,504);
            void Label(float top,string value,int size,Color ink,bool heading=false) =>
                Text(x+12,y+top,372,value,size,ink,heading,TextAnchor.MiddleCenter);
            Label(28,"D R Y   C R E E K",35,Gold,true);
            Label(88,confirmNew?"Start a new ranch?":"H  O  M  E  S  T  E  A  D",16,Ivory);
            if(confirmNew)
            {
                Label(148,"This replaces your Unity ranch",17,Ivory);
                Label(175,"after your first night. Godot stays separate.",17,Ivory);
                if(Button(new(x+31,y+232,334,44),"Start new ranch","›")) StartDay(false);
                if(Button(new(x+31,y+288,334,44),"Go back")) confirmNew=false;
                return;
            }
            if(hasSave && Button(new(x+31,y+147,334,44),"Continue Unity","Day "+state.day+"     $"+state.cash)) StartDay(true);
            if(imported!=null && Button(new(x+31,y+203,334,44),"Godot ranch","Day "+imported.day+"     $"+imported.cash)) StartDay(true,true);
            if(Button(new(x+31,y+259,334,44),"New Game","›"))
            {
                if(hasSave) confirmNew=true;
                else StartDay(false);
            }
            if(Button(new(x+31,y+327,161,44),"Field guide","H")) { OpenGuide(); return; }
            if(Button(new(x+204,y+327,161,44),"Settings","Esc")) { OpenSettings(); return; }
            if(Button(new(x+31,y+383,214,44),"Dev ranch","F2")) { EnterDev(); return; }
            if(Button(new(x+256,y+383,109,44),"Quit")) Application.Quit();
            Label(445,saveMessage==""?"Enter    Play":saveMessage,15,Muted);
        }

        void OnGUI()
        {
            if(state==null || !sans || framing && !hudInPictures) return;
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            if(devOpen && !framing) { DevPanel(); GUI.matrix=old; return; }
            if(sandbox && !forecastOpen && !dining && !cooking)
            {
                Fill(new Rect(Width-258,198,234,36),Ebony);
                Text(Width-254,203,226,"F2   TEST   /   SAVING OFF",14,Ocean,true,TextAnchor.MiddleCenter);
            }
            if(title) { if(settingsOpen) SettingsMenu(); else if(guideOpen) Guide(); else Title(); GUI.matrix=old; return; }
            if(designing) { DesignHud(); GUI.matrix=old; return; }
            if(mapOpen)
            {
                Fill(new Rect(0,0,Width,Height),new Color(.045f,.027f,.04f,.62f));
                if(wideMap) CountryMap(); else RanchMap();
                GUI.matrix=old; return;
            }
            if(paused) { if(settingsOpen) SettingsMenu(); else Guide(); GUI.matrix=old; return; }
            if(journal) { JournalHud(); GUI.matrix=old; return; }
            if(forecastOpen) { ForecastHud(); GUI.matrix=old; return; }
            if(dining) { DiningHud(); GUI.matrix=old; return; }
            if(cooking) { KitchenHud(); GUI.matrix=old; return; }
            Frame(24,22,241,170);
            Text(39,31,105,"Day "+state.day,23,Ivory,true);
            Text(145,34,102,Clock(),18,state.minutes>=1320?Gold:Ivory,false,TextAnchor.MiddleRight);
            Text(39,65,76,"HEALTH",12,Muted);
            Meter(111,74,state.health/10f,new Color(.91f,.34f,.23f));
            Text(39,87,76,"ENERGY",12,Muted);
            Meter(111,96,state.energy/100,Gold);
            Fill(new Rect(110+state.limit*1.34f,94,2,11),Ivory);

            NeedMeter(109,"FOOD",state.Food,FoodColor);
            NeedMeter(131,"WATER",state.Hydration,Ocean);
            Text(39,155,223,state.Season+"   "+state.SeasonDay+" / 7      •      Hay   "+state.hay,16,state.Winter?Ocean:Ivory);
            Frame(Width-211,22,187,96);
            Text(Width-194,29,150,"$"+state.cash,25,Gold,true);
            Text(Width-194,63,158,"Watering can    "+state.water+" / 20",15,Ocean);
            Text(Width-194,84,155,"Shipping   $"+state.shipment,15,Ivory);
            if(!Panel && !paused && summaryTime<=0) HorseHud();
            float x=Width/2;
            if(!Panel && !paused && summaryTime<=0)
            {
                if(Time.time<noticeUntil)
                {
                    float w=Mathf.Clamp(26+notice.Length*8.9f,192,718);
                    Fill(new Rect(x-w/2,25,w,38),Ebony);
                    Center(30,notice,16,Ivory);
                }
                bool interior=Rooms.Inside(place);
                if(Outdoors) { LocationHint(); BannerHud(); if(OnRanch) { PastureHint(); OrderMarkers(); } }
                if(place==Place.Barn) BarnOverlay();
                string hint=target!="" && target!="Move closer"?target:prompt!=""?prompt:target;
                if(prompt.StartsWith("E    ") && (target=="" || target=="Move closer" || target.StartsWith("Open ground") ||
                    target.Contains("Hammer to mend") || target.Contains("X to remove"))) hint=prompt;
                bool compact=LookMode;
                if(compact && sprinting && !armed) hint=prompt;
                float hintY=Height-(interior?65:compact?103:173);
                if(hint!="")
                {
                    float w=36+hint.Length*8.9f;
                    Fill(new Rect(x-w/2,hintY,w,35),Ebony);
                    Center(hintY+2,hint,17,Gold);
                }
                if(!interior)
                {
                    string label=armed ? "Revolver     "+state.loaded+" / 6     •     "+state.reserve+" spare" :
                        state.Title(tool)+(tool==Tool.Saw?layingPasture?"    /    Pasture    •    M to find a site":"    /    "+state.plan:"");
                    if(compact)
                    {
                        if(!riding || armed)
                        {
                            float w=Mathf.Max(220,112+label.Length*9);
                            Frame(x-w/2,Height-62,w,48);
                            if(!armed && tool!=Tool.None) GUI.DrawTexture(new Rect(x-w/2+10,Height-58,38,38),Icon(tool));
                            Center(Height-53,armed?label:(state.selected+1)+"    "+label,16,Ivory,true);
                        }
                    }
                    else
                    {
                        Frame(x-301,Height-127,602,114);
                        Center(Height-123,label,17,Ivory,true);
                        Slots(false,false);
                    }
                }
                if(compact)
                {
                    Fill(new Rect(24,Height-55,252,33),Ebony);
                    Text(35,Height-53,233,"Alt   Pointer      /      F5   Overhead",15,Ivory);
                }
                else CornerKeys();
                JournalShortcut();
                WeatherShortcut();
                if(AtEatery || place==Place.Cabin) DiningShortcut();
                if(armed)
                {
                    Vector2 cursor=LookMode?new Vector2(Width/2,Height/2):Event.current.mousePosition;
                    float inset=aiming?3+spread:12;
                    foreach(int side in new[]{-1,1})
                    {
                        Fill(new Rect(cursor.x+side*inset-4,cursor.y-1,9,4),Ebony);
                        Fill(new Rect(cursor.x-1,cursor.y+side*inset-4,4,9),Ebony);
                        Fill(new Rect(cursor.x+side*inset-3,cursor.y,7,2),Gold);
                        Fill(new Rect(cursor.x,cursor.y+side*inset-3,2,7),Gold);
                    }
                    if(aiming) Fill(new Rect(cursor.x-1,cursor.y-1,3,3),Ivory);
                }
            }
            else
            {
                Fill(new Rect(0,0,Width,Height),new Color(.045f,.027f,.04f,.52f));
                if(summaryTime>0)
                {
                    float y=Height/2-60-summary.Length*18;
                    Frame(x-214,y,428,120+summary.Length*36);
                    Center(y+18,summary[0],32,Gold,true);
                    for(int i=1;i<summary.Length;i++) Center(y+46+i*36,summary[i],19,Ivory);
                    Center(y+72+summary.Length*36,saveMessage+"      /      E    Wake up",15,Muted);
                }
                else if(station!=null) StationHud();
                else if(ledger) BarnLedger();
                else if(shopping) Shop();
                else if(storing) Chest();
                else if(backpack) Pack();
                else if(building) QuickPlans();
            }
            if(livery) LiveryHud();
#if UNITY_EDITOR
            if(tuning && !paused && !Panel && summaryTime<=0) WeaponTuner();
#endif
            if(fade>0) Fill(new Rect(0,0,Width,Height),new Color(.066f,.04f,.054f,fade/.24f));
            GUI.matrix=old;
        }

        // Outlined so it reads over a bright picture.
        void Quantity(Rect r,int count)
        {
            foreach(var d in new[]{Vector2.left,Vector2.right,Vector2.up,Vector2.down,Vector2.one})
                Text(r.x+2+d.x,r.y+37+d.y,54,count.ToString(),14,Color.black,true,TextAnchor.MiddleRight);
            Text(r.x+2,r.y+37,54,count.ToString(),14,Ivory,true,TextAnchor.MiddleRight);
        }

        void Slots(bool grid,bool sell)
        {
            var e=Event.current;
            var mouse=e.mousePosition;
            int hover=-1;
            for(int i=0;i<(grid?27:9);i++)
            {
                var r=Slot(i,grid);
                var s=state.bag[i];
                bool active=!armed && i==state.selected;
                if(r.Contains(mouse)) hover=i;
                Fill(r,hover==i?Ivory:active?Gold:new Color(.41f,.306f,.22f));
                Fill(new Rect(r.x+2,r.y+2,56,56),active?new Color(.44f,.27f,.13f):Ebony);
                if(i<9) Text(r.x+3,r.y,19,(i+1).ToString(),12,active?Ivory:Muted);
                if(s.count==0) continue;
                GUI.color=(sell && s.Value==0 || i==drag)?Muted*.55f:Color.white;
                GUI.DrawTexture(new Rect(r.x+6,r.y+5,48,48),Icon(s.item));
                GUI.color=Color.white;
                if(RanchState.Max(s.item)>1) Quantity(r,s.count);
            }
            if(grid && !sell && hover>=0 && drag<0 && e.type==EventType.MouseDown && e.button==1)
            {
                EatFromPack(hover);
                e.Use();
            }
            if(hover>=0 && e.type==EventType.MouseDown && e.button==0)
            {
                if(!grid) { Select(hover); drag=hover; quantity=e.shift?(state.bag[hover].count+1)/2:state.bag[hover].count; }
                else if(sell)
                {
                    int total=state.Sell(hover,e.shift);
                    Tell(total>0?"Sold for $"+total:"Choose goods or raw materials.");
                    if(total>0) { Play("Coin2"); view.Equip(tool,armed); }
                }
                else
                {
                    int n=state.bag[hover].count;
                    if(n>0) { drag=hover; quantity=e.shift?(n+1)/2:n; }
                    if(hover<9) Select(hover);
                }
                e.Use();
            }
            if(!grid)
            {
                if(drag>=0 && e.type==EventType.MouseUp)
                {
                    if(hover>=0) state.Move(drag,hover,quantity);
                    else if(mouse.y<Height-127 && quantity>0) Drop(state.Take(drag,quantity),pos,true);
                    view.Equip(tool,armed); drag=-1; e.Use();
                }
                else if(drag>=0 && quantity>0 && state.bag[drag].count>0 && hover!=drag)
                    GUI.DrawTexture(new Rect(mouse.x-19,mouse.y-19,38,38),Icon(state.bag[drag].item));
                return;
            }
            string info=sell?"Click to sell one    /    Shift + click to sell a stack":"Drag to swap    /    Shift to split    /    Drag outside to drop";
            if(hover>=0 && state.bag[hover].count>0)
            {
                var s=state.bag[hover];
                info=state.Title(s.item)+"    × "+s.count+(s.Value>0?"    /    $"+RanchState.Price(s.item)+" each":"");
                var portion=Serving.From(s.item);
                if(!sell && (portion.food>0 || portion.drink>0)) info+="    /    Right-click    "+portion.Benefits;
            }
            if(sell && Time.time<noticeUntil) info=notice;
            Center(Height/2+118,info,16,Gold);
            if(drag<0) return;
            var source=state.bag[drag];
            if(e.type==EventType.MouseUp)
            {
                if(hover>=0) state.Move(drag,hover,quantity);
                else if(!new Rect(Width/2-320,Height/2-192,640,384).Contains(mouse))
                    Drop(state.Take(drag,quantity),pos,true);
                view.Equip(tool,armed); drag=-1; e.Use();
            }
            else if(source.count>0)
            {
                GUI.DrawTexture(new Rect(mouse.x-19,mouse.y-19,38,38),Icon(source.item));
                Text(mouse.x+12,mouse.y+5,55,quantity.ToString(),16,Ivory,true);
            }
        }

        void Chest()
        {
            float x=Width/2-320,y=Height/2-287;
            Frame(x,y,640,574);
            Center(y+15,place==Place.Ranch?"Field shed    /    Cabin chest":"Cabin chest",28,Gold,true);
            Center(y+221,"Backpack",20,Ivory,true);
            string info="Click a stack to transfer it    /    Shift + click for one";
            for(int n=0;n<45;n++)
            {
                bool deposit=n>=18;
                int i=deposit?n-18:n;
                var s=deposit?state.bag[i]:state.chest[i];
                Rect r=new(x+30+i%9*65,y+(deposit?267:73)+i/9*65,60,60);
                bool hover=r.Contains(Event.current.mousePosition);
                Fill(r,hover?Ivory:deposit && i==state.selected?Gold:new Color(.41f,.306f,.22f));
                Fill(new Rect(r.x+2,r.y+2,56,56),Ebony);
                if(s.count==0) continue;
                GUI.DrawTexture(new Rect(r.x+6,r.y+5,48,48),Icon(s.item));
                if(s.count>1) Quantity(r,s.count);
                if(hover) info=(deposit?"Store   ":"Take   ")+state.Title(s.item);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    if(state.Transfer(i,deposit,Shift)) { Play("Move1"); view.Equip(tool,false); }
                    else Tell("No room for that stack.");
                }
            }
            Center(y+480,Time.time<noticeUntil?notice:info,16,Gold);
            Center(y+520,"E    Close",15,Muted);
        }

        void Pack()
        {
            Frame(Width/2-320,Height/2-192,640,384);
            Center(Height/2-179,"Backpack",29,Gold,true);
            Text(Width/2-290,Height/2-170,152,"Food    "+Mathf.RoundToInt(state.Food)+"%",16,FoodColor);
            Text(Width/2+138,Height/2-170,152,"Water    "+Mathf.RoundToInt(state.Hydration)+"%",16,Ocean,false,TextAnchor.MiddleRight);
            Center(Height/2-132,"Top row equips to keys 1–9    /    Wood "+state.wood+"    Stone "+state.stone+"    Fiber "+state.fiber,16,Ivory);
            Center(Height/2+150,Time.time<mealUntil?mealNote:"Right-click food or drink to use one    /    Tab    Close",15,Time.time<mealUntil?Ocean:Muted);
            Slots(true,false);
        }

        bool Button(Rect r,string name,string price="")
        {
            Fill(r,r.Contains(Event.current.mousePosition)?new Color(.45f,.27f,.15f):new Color(.24f,.17f,.13f));
            Text(r.x+12,r.y+4,r.width-24,name,17,Ivory);
            Text(r.x+12,r.y+4,r.width-24,price,17,Gold,false,TextAnchor.MiddleRight);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }

        int planTab;
        void QuickPlans()
        {
            float x=Width/2-243,y=Height/2-213;
            Frame(x,y,486,426);
            Center(y+15,"Ranch construction",26,Gold,true);
            Center(y+57,"Wood    "+state.wood+"      /      Stone    "+state.stone,16,Muted);
            for(int i=0;i<4;i++)
            {
                var tab=new Rect(x+19+i*113,y+103,109,38);
                string label=i==0?"Fencing":i==1?"Lighting":i==2?"Storage":"Barn";
                Fill(tab,planTab==i?Gold:new Color(.24f,.17f,.13f));
                Text(tab.x,tab.y+5,109,label,16,planTab==i?Ebony:Ivory,true,TextAnchor.MiddleCenter);
                if(GUI.Button(tab,GUIContent.none,GUIStyle.none)) planTab=i;
            }
            if(planTab==3)
            {
                bool built=state.Barn!=null;
                bool enough=state.wood>=RanchState.BarnWood && state.stone>=RanchState.BarnStone;
                var barn=new Rect(x+24,y+159,438,86);
                Fill(barn,new Color(.24f,.17f,.13f));
                Text(barn.x+16,barn.y+10,388,"Livestock barn     /     5 × 4 tiles",20,Ivory,true);
                Text(barn.x+16,barn.y+45,408,built?"Already built":"18 wood    •    6 stone    •    Click to select",16,enough?Gold:new Color(1,.6f,.4f));
                if(GUI.Button(barn,GUIContent.none,GUIStyle.none) && !built)
                { state.plan=Piece.Barn; ClosePanels(); Play("Move1"); Tell("Aim at the front door tile. The barn extends north.",5); }
                Center(y+261,"Three cattle stalls and three nest boxes",16,Ivory);
                Center(y+293,"E to enter    /    L to buy and tend animals",16,Muted);
                Center(y+348,"M to find a site    /    Aim at the front door tile",16,Gold);
                return;
            }
            Piece focus=planTab==2?Piece.Shed:planTab==1?Piece.Lantern:state.plan==Piece.Gate?Piece.Gate:Piece.Fence;
            for(int i=planTab==0?1:planTab+2;i<=planTab+2;i++)
            {
                var type=(Piece)i;
                float left=x+(planTab>0?137:25+(i-1)*221);
                var r=new Rect(left,y+159,215,88);
                int cost=RanchState.Lumber(type);
                bool affordable=state.wood>=cost;
                if(r.Contains(Event.current.mousePosition)) focus=type;
                Fill(r,focus==type?Gold:Muted);
                Fill(new Rect(left+2,r.y+2,211,84),Ebony);
                Color ink=affordable?Ivory:new Color(.94f,.4f,.27f);
                Text(left+84,r.y+9,122,type.ToString(),18,Ivory,true);
                Text(left+84,r.y+44,122,cost+" wood",16,ink);
                if(type==Piece.Shed)
                {
                    Fill(new Rect(left+23,r.y+30,44,39),Ocean);
                    Fill(new Rect(left+33,r.y+42,24,27),Ebony);
                    Fill(new Rect(left+17,r.y+21,56,12),Gold);
                    Fill(new Rect(left+28,r.y+16,34,6),Gold);
                }
                else if(type==Piece.Lantern)
                {
                    Fill(new Rect(left+44,r.y+17,5,55),Muted);
                    Fill(new Rect(left+33,r.y+18,27,27),Gold);
                    Fill(new Rect(left+28,r.y+13,37,6),Muted);
                }
                else
                {
                    for(int j=0;j<2;j++)
                    {
                        Fill(new Rect(left+16+j*47,r.y+18,8,52),Muted);
                        Fill(new Rect(left+18,r.y+26+j*20,50,8),type==Piece.Gate?Ocean:Gold);
                    }
                }
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                { state.plan=type; ClosePanels(); Play("Move1"); }
            }
            Center(y+265,focus==Piece.Shed?"2 × 2 shed    /    Access the cabin chest from the field.":focus==Piece.Lantern?"Lights nearby ground after sunset.":focus==Piece.Gate?
                "Walk through freely while keeping coyotes out.":"Join lengths side by side to protect crops.",16,Ivory);
            if(planTab==0)
            {
                if(Button(new(x+24,y+307,438,44),"Pasture     /     7 × 6 with gate","23 wood"))
                {
                    state.plan=Piece.Fence; layingPasture=true; ClosePanels(); Play("Move1");
                    Tell("M to find a site. Aim at the gate. Esc cancels.",6);
                }
                Center(y+365,"P at the gate to graze. Keep the inside clear.",15,Muted);
            }
            else Center(y+319,"Click to choose    /    X to reclaim    /    Esc to close",15,Muted);
        }

        void Shop()
        {
            if(place==Place.Smithy) { Smithy(); return; }
            bool store=place==Place.Store;
            float x=Width/2-320,y=Height/2-277;
            Frame(x,y,640,554);
            Center(y+14,store?"Amos' General Store":"Boone Carpentry",28,Gold,true);
            Center(y+60,"$"+state.cash+"    /    "+state.wood+" wood    /    "+state.stone+" stone    /    "+state.fiber+" fiber",16,Ivory);
            if(store && Button(new(x+222,y+99,196,35),selling?"Browse supplies":"Sell from pack","›")) { selling=!selling; noticeUntil=0; }
            if(selling) Slots(true,true);
            else
            {
                int row=0;
                foreach(int id in store?stock:jobs)
                {
                    bool sold=state.ShopError(id)=="Already purchased";
                    if(Button(new(x+33,y+143+row++*36,574,33),RanchState.Goods[id],sold?"Purchased":"$"+state.OrderPrice(id)))
                    {
                        if(!store) { job=id; noticeUntil=0; }
                        else
                        {
                            int n=0,requested=Shift && (id==0 || id==1 || id==5 || id==10)?10:1;
                            while(n<requested && state.Buy(id)) n++;
                            if(n>0) { Play("Coin2"); Tell("Purchased "+RanchState.Goods[id]+"  × "+n); view.Equip(tool,false); }
                            else Tell(state.ShopError(id));
                        }
                    }
                }
                if(!store)
                {
                    Center(y+254,job==6?"Repair well    /    8 wood, 10 stone and $250":"Cabin and fences    /    $5 per damage point",18,Ivory);
                    Center(y+296,"Work finishes the next morning.",17,Muted);
                    string reason=state.ShopError(job);
                    if(Button(new(x+116,y+360,408,44),reason==""?"Have it done":reason,"$"+state.OrderPrice(job)) && state.Buy(job))
                    { Play("Coin2"); Tell("Booked for tonight."); }
                }
                Center(y+471,Time.time<noticeUntil?notice:store?"Shift + click   Buy up to ten seeds or rounds":"",16,Gold);
            }
            Center(y+509,"E    Close",16,Muted);
        }
    }
}
