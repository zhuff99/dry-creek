using System;
using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        // Run with -homeCheck. No disk saves are loaded or written during this route.
        void CaptureCheck()
        {
            try { CheckRoute(++captureFrame); }
            catch(Exception e) { Debug.LogException(e); Application.Quit(2); }
        }

        float timer;
        bool motionPreview;
        void AskFor(Ask ask)
        {
            int i=replies.FindIndex(r=>r.ask==ask); if(i<0) throw new InvalidOperationException("Home check failed at asking for "+ask);
            Choose(i);
        }
        // Pete on the store porch, and then an order taken and delivered by talking.
        void CheckTalk(Action<bool,string> Require)
        {
            Require(talk==26 && Panel && replies.Count==4,"conversation with Pete, not "+talk);
            for(int i=0;i<30;i++) { state.minutes+=.5f; HoldTalk(); Stroll(); } Require(listener==26 && Talking,"Pete stays to talk");
            if(sittings.TryGetValue(26,out var sitting)) { sitting.Wait(); HoldTalk(); } Require(portraits.TryGetValue(26,out var photo) && photo,"Pete's portrait");
            AskFor(Ask.Life); string first=talkWords; AskFor(Ask.Life); Require(first!=talkWords && state.Heard(26)==2,"Pete's story goes on");
            AskFor(Ask.News); var old=waypoint; int found=state.found; state.found=0; AskFor(Ask.Places); AskFor(Ask.Mark); state.found=found; Require(waypoint.HasValue && replies.Count==4,"directions on the map"); waypoint=old;
            AskFor(Ask.Work); AskFor(Ask.Back);
            var stood=pos; pos+=Vector3.back*6; HoldTalk(); Require(!Talking,"walking off ends it"); pos=stood;
            OpenTalk(4); AskFor(Ask.Wares); Require(!shopping && Talking && replies.Count==2,"no trade away from the counter"); ClosePanels();
            int chapter=state.townChapter,cash=state.cash,sent=state.townDeliveries; bool signed=state.storySigned; float now=state.minutes; var back=(place,pos,face,visiting);
            state.townChapter=0; state.storySigned=false; int beans=state.Count(Tool.Pintos); if(beans<2) state.Add(Tool.Pintos,2-beans);
            state.minutes=700; Visit(Town.Index(Kind.Cafe)); Stroll(); view.Draw(state,pos,face,false,false,0); Require(view.Seen(0).HasValue,"Ada in her kitchen");
            var at=view.Seen(0).Value; pos=new(at.x,0,at.z-1.2f); OpenTalk(0); AskFor(Ask.Work); AskFor(Ask.Take); Require(state.storySigned,"take Ada's order in person");
            int had=state.cash; AskFor(Ask.Deliver); Require(state.townChapter==1 && state.cash==had+40,"deliver it by talking");
            AskFor(Ask.Wares); Require(dining && !Talking,"Ada's menu"); ClosePanels();
            state.townChapter=chapter; state.storySigned=signed; state.townDeliveries=sent; state.cash=cash; int spare=beans-state.Count(Tool.Pintos); if(spare>0) state.Add(Tool.Pintos,spare); state.minutes=now;
            LeaveTownRoom(); CheckClothes(Require); state.cash=cash; state.minutes=now;
            visiting=back.visiting; Change(back.place,back.pos,back.face);
        }
        // New clothes from Li Mei, then on and off by hand.
        void CheckClothes(Action<bool,string> Require)
        {
            var had=(Stack[])state.bag.Clone(); int drops=state.drops.Count;
            state.minutes=700; state.cash=200; Visit(Town.Index(Kind.Tailor)); Stroll(); view.Draw(state,pos,face,false,false,0); Require(view.Seen(21).HasValue,"Li Mei in her shop");
            var at=view.Seen(21).Value; pos=new(at.x,0,at.z-1.2f); OpenTalk(21); AskFor(Ask.Wares); Require(shopping && !Talking && AtTailor && !TradeOver && !LeftCounter,"Li Mei shows her clothes");
            BuyClothes(Tool.Duster,false); BuyClothes(Tool.Duster,false); BuyClothes(Tool.StrawHat,true); Require(state.cash==72 && state.Own(Tool.Duster) && state.Wearing(Worn.Hat)==Tool.StrawHat && state.Own(Tool.TrailHat),"buy a coat once, and a hat to wear");
            pos+=Vector3.back*4; Require(LeftCounter,"leaving the tailor"); ClosePanels(); LeaveTownRoom();
            void Haul(Vector2 from,Vector2 to) { Require(PackMouse(EventType.MouseDown,0,false,from) && PackMouse(EventType.MouseUp,0,false,to) && drag<0 && dragWorn<0,"drag and let go"); }
            int In(Tool t) => Array.FindIndex(state.bag,s=>s.item==t);
            backpack=true; Haul(PackSlot(In(Tool.Duster)).center,PackGlass.center); Require(state.Wearing(Worn.Vest)==Tool.Duster && state.Own(Tool.LeatherVest),"drag a coat onto the rancher");
            Haul(PackSlot(In(Tool.Hoe)).center,PackGlass.center); Require(state.Own(Tool.Hoe),"a hoe is not clothing");
            armed=true; view.Equip(tool,true); int free=Array.FindLastIndex(state.bag,s=>s.count==0); Haul(WornSlot((int)Worn.Belt).center,PackSlot(free).center);
            Require(!armed && !state.Armed && state.bag[free].item==Tool.TanBelt && state.GunError!="","no gun without a belt"); PackMouse(EventType.MouseDown,1,false,PackSlot(free).center); Require(state.Armed,"right-click puts the belt back on");
            Haul(WornSlot((int)Worn.Scarf).center,new Vector2(4,Height/2)); Require(state.Wearing(Worn.Scarf)==Tool.None && state.drops.Count==drops+1 && state.drops[drops].stack.item==Tool.RedScarf,"drop a bandana on the ground");
            for(int i=0;i<400 && !view.Dressed;i++) { System.Threading.Thread.Sleep(10); view.Draw(state,pos,face,false,false,.01f); } Require(view.Dressed,"new clothes show in the world");
            Mirror(); Require(view.Reflection,"the rancher beside the pack");
            var kept=Decode(JsonUtility.ToJson(state)); if(kept==null) Debug.Log("Unreadable: needs "+state.ValidNeeds+" barn "+state.ValidBarn()+" building "+state.ValidConstruction()+" horse "+state.ValidHorse()+" tools "+state.ValidTools()+" loot "+state.ValidLoot()+" town "+state.ValidTown()); Require(kept!=null && kept.Wearing(Worn.Vest)==Tool.Duster && kept.Wearing(Worn.Scarf)==Tool.None && kept.Wearing(Worn.Hat)==Tool.StrawHat,"clothes survive a save");
            var older=System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(state),"\"worn\":\\[[^\\]]*\\],?",""); var plain=Decode(older); Require(older.IndexOf("\"worn\"")<0 && plain!=null && plain.Armed && plain.Wearing(Worn.Hat)==Tool.TrailHat,"older saves start dressed and armed");
            ClosePanels(); state.worn=Garment.Starting(); state.bag=had; state.drops.RemoveRange(drops,state.drops.Count-drops); view.Equip(tool,false);
        }
        (int birds,int flying,int bugs,int game) calm;
        // Every animal voice and footstep, played once with the sound output paused.
        void Voices()
        {
            float hour=state.minutes; capture=false;
            try
            {
                InitNature(); voices.Wait(); int asked=0;
                void Ask(Cry cry,int kind) { view.cries.Clear(); hush=0; Array.Clear(spoke,0,spoke.Length); throats[nextThroat%throats.Length].clip=null; view.cries.Add((cry,pos,kind)); NatureSound(.02f); asked++; if(!throats[(nextThroat-1)%throats.Length].clip) throw new InvalidOperationException("No sound for "+cry+" "+kind); }
                foreach(Cry cry in Enum.GetValues(typeof(Cry))) if(cry!=Cry.Song && cry!=Cry.Step) Ask(cry,0);
                foreach(var f in new[]{Fowl.Meadowlark,Fowl.Bluebird,Fowl.Goldfinch,Fowl.Robin,Fowl.Quail}) Ask(Cry.Song,(int)f); for(int i=0;i<5;i++) for(int k=0;k<6;k++) Ask(Cry.Step,i);
                foreach(float at in new[]{420f,720f,1320f}) { state.minutes=at; frog=owl=peckers=farOff=chorus=-1; NatureSound(.02f); }
                foreach(var name in voices.Result.Keys) if(!Voice(name)) throw new InvalidOperationException("Silent voice "+name);
                // Every flock begging to be heard at once still has to leave the country mostly quiet.
                foreach(float at in new[]{420f,720f,1320f})
                {
                    state.minutes=at; int from=nextThroat; float loudest=0; foreach(var s in throats) { s.Stop(); s.volume=0; }
                    for(int i=0;i<1800;i++) { view.cries.Clear(); foreach(var cry in new[]{Cry.Song,Cry.Caw,Cry.Quack,Cry.Screech,Cry.Tick}) view.cries.Add((cry,pos,0)); NatureSound(.1f); foreach(var s in throats) loudest=Mathf.Max(loudest,s.volume); }
                    float calls=(nextThroat-from)/3f; Debug.Log("Calls a minute at "+at/60+": "+calls+", loudest "+loudest);
                    if(calls>22 || loudest>.3f*prefs.effects) throw new InvalidOperationException("Animals too noisy");
                }
                Debug.Log("Voices "+heard.Count+", asked "+asked);
            }
            finally { capture=true; state.minutes=hour; foreach(var s in throats) s.Stop(); crickets.Stop(); cicadas.Stop(); }
        }
        void CheckRoute(int frame)
        {
            void Require(bool ok,string label)
            {
                if(!ok) throw new InvalidOperationException("Home check failed at "+label);
                Debug.Log("Verified "+label);
            }
            void Use(float x,float z)
            {
                pos=new(x,0,z);
                Require(!Solid(pos),"walkable approach "+place+" "+pos);
                Interact(true);
            }
            void UseDoor(int lot) { var step=Town.Lots[lot].Step; Stroll(); Use(Country.TownX+step.x,Country.TownZ+step.z); }
            void Walk(float x,float z) { pos=new(x,0,z); Require(!Solid(pos),"open ground "+pos); }
            // Steers along a line the way a player would, one frame at a time.
            float Head(Vector3 goal,float near)
            {
                float t=0;
                while((goal-pos).sqrMagnitude>near*near && t<40) { MoveRancher((goal-pos).normalized,1f/60,false); t+=1f/60; }
                Require(t<40,"way to "+goal+" from "+pos); return t;
            }
            float FollowRoad(bool home)
            {
                float t=0;
                for(int i=0;i<=150;i++)
                {
                    float x=Mathf.Lerp(28,Country.TownX-20,(home?150-i:i)/150f);
                    t+=Head(new(x,0,Country.Road(x)),1.2f);
                }
                return t;
            }
            switch(frame)
            {
                case 1:
                    // The original route includes staged overhead views. Test the chase view separately below.
                    SwitchView(true); break;
                case 2:
                    foreach(bool godot in new[]{false,true})
                    {
                        var paths=new System.Collections.Generic.List<string>(MorningFiles(godot,"oldest"));
                        Require(paths[0].EndsWith(godot?"frontier-godot-v7.json":"frontier-v7.json") &&
                            paths[1]==paths[0]+".bak" && paths[2]==Slot(godot,6) && paths[3]==paths[2]+".bak" &&
                            paths[12]=="oldest","separate v7 morning and v6 fallback, imported="+godot);
                    }
                    noticeUntil=0; state.minutes=570;
                    var old=Decode("{\"version\":1,\"day\":3,\"plots\":[{\"x\":4,\"z\":-4}],\"axe\":true,\"reserve\":11,\"cornSeed\":7,\"beans\":4}");
                    Require(old!=null && old.Own(Tool.Axe) && old.cornSeed==7 && old.reserve==11 && old.beans==4 && old.version==8,"prototype save import");
                    Require(old.Food==100 && old.Hydration==100,"older save starts fed and hydrated");
                    for(int i=1;i<icons.Length;i++) Require(icons[i]!=null,"icon "+i);
                    break;
                case 7:
                    foreach(var song in trackNames) Require(Resources.Load<AudioClip>("Music/"+song)!=null,"playlist "+song);
                    Require(river.clip!=null,"river audio");
                    imported=GodotRanch.Read("{\"version\":1,\"day\":5,\"state\":{\"money\":99,\"inventory\":[{\"item\":\"watering_can\",\"charge\":5},{\"item\":\"hoe\"}],\"farm\":{}}}");
                    title=hasSave=true; break;
                case 10: ScreenCapture.CaptureScreenshot("title.png"); Snapshot(); break;
                case 12: title=hasSave=false; break;
                case 14: Require(!framing && System.IO.File.Exists(lastPicture) && new System.IO.FileInfo(lastPicture).Length>10000,"F9 saves a picture"); System.IO.File.Delete(lastPicture); noticeUntil=0; break;
                case 15: ScreenCapture.CaptureScreenshot("homestead.png"); break;
                case 18:
                    Use(-4.6f,.42f);
                    Require(place==Place.Cabin && !Solid(pos),"front door");
                    Use(-1.79f,1.23f);
                    Require(state.day==1,"morning sleep rejected");
                    noticeUntil=0;
                    break;
                case 33: ScreenCapture.CaptureScreenshot("cabin.png"); break;
                case 34:
                    Use(-1.59f,1.94f);
                    Require(storing && state.Transfer(3,true,false),"cabin chest");
                    Require(Decode(JsonUtility.ToJson(state)).chest[0].count==12,"stored goods persist");
                    break;
                case 36:
                    Require(state.Transfer(0,false,false),"withdraw");
                    ClosePanels();
                    state.minutes=1270; pos=new(-.42f,0,-.66f); face=Vector3.back;
                    break;
                case 50: ScreenCapture.CaptureScreenshot("hearth.png"); break;
                case 53:
                    state.shipment=40; Use(-1.79f,1.23f);
                    Require(state.day==2 && state.cash==190 && state.minutes==360 && place==Place.Cabin && pos==Bedside,"overnight payout and wake");
                    Use(0,-2.8f); Require(place==Place.Ranch && !Solid(pos),"porch return");
                    state.minutes=630; Walk(28.5f,0); FollowRoad(false); Require(InTown,"Main Street on foot");
                    pos=Street(-2,-2); view.ResetCamera(pos);
                    break;
                case 70: ScreenCapture.CaptureScreenshot("street.png"); break;
                case 74:
                    UseDoor(Town.Index(Kind.Store)); Require(place==Place.Store,"store entry");
                    pos=new(0,0,-.77f);
                    break;
                case 87: ScreenCapture.CaptureScreenshot("store.png"); break;
                case 89:
                    Use(0,Rooms.Deep(place));
                    Require(talk==4,"talk to Amos"); AskFor(Ask.Wares); Require(shopping && !Talking && state.Buy(0) && state.cornSeed==13,"store purchase"); break;
                case 100: ScreenCapture.CaptureScreenshot("trading.png"); break;
                case 102:
                    ClosePanels(); Use(0,-2.7f-Rooms.Deep(place)); Require(InTown && !Solid(pos),"store return");
                    UseDoor(Town.Index(Kind.Carpenter)); Require(place==Place.Workshop,"carpenter entry");
                    Use(0,Rooms.Deep(place)); state.damage=3;
                    Require(talk==5,"talk to Elias"); AskFor(Ask.Wares); Require(shopping && state.Buy(9),"book repair");
                    ClosePanels(); break;
                case 113: ScreenCapture.CaptureScreenshot("workshop.png"); break;
                case 115:
                    Use(0,-2.7f-Rooms.Deep(place)); Require(InTown,"carpenter return");
                    Change(Place.Ranch,new(RanchLand.Edge-1,0,0),Vector3.left);
                    Drop(state.Take(2,4),pos,true); Parcels();
                    Require(state.cornSeed==9 && state.drops.Count==1,"drop");
                    var saved=Decode(JsonUtility.ToJson(state));
                    Require(saved.cornSeed==9 && saved.drops[0].stack.count==4 && saved.mending,"save round trip");
                    pos.x-=2; Parcels(); pos.x+=2; Parcels();
                    Require(state.cornSeed==13 && state.drops.Count==0,"pickup");
                    backpack=true; break;
                case 119:
                    ClosePanels(); state.wood=12;
                    pos=new(1,0,-3.2f); view.ResetCamera(pos);
                    var site=state.At(1,-5);
                    state.plan=Piece.Fence;
                    Require(state.Construct(site) && Solid(RanchView.Spot(site)),"fence collision");
                    view.Structure(site);
                    state.plan=Piece.Gate; var gate=state.At(2,-5);
                    Require(state.Construct(gate) && !Solid(RanchView.Spot(gate)) && Solid(RanchView.Spot(gate),true),"gate access");
                    view.Structure(gate);
                    state.plan=Piece.Lantern; var lamp=state.At(3,-5);
                    Require(state.Construct(lamp),"lantern placement");
                    view.Structure(lamp); view.Preview(state.At(4,-5),true);
                    state.minutes=1300; noticeUntil=0;
                    break;
                case 122: ScreenCapture.CaptureScreenshot("lantern.png"); break;
                case 123: view.Selection(null); building=true; break;
                case 124: ScreenCapture.CaptureScreenshot("plans.png"); break;
                case 125: building=false; backpack=true; break;
                case 126: Mirror(); ScreenCapture.CaptureScreenshot("pack.png"); break;
                case 128:
                    ClosePanels();
                    Require(life[3]>0 && (animals[3].position-cabin).magnitude>=12,"safe snake spawn");
                    animals[3].position=new(13,0,-3);
                    pos=new(13,0,-1.7f);
                    Wildlife(.1f); Wildlife(.8f); Require(state.health==8,"snake bite");
                    ShootAt(animals[3].position+Vector3.up*.25f); Require(state.Count(Tool.Meat)==1 && toppled[3]>0,"snake loot");
                    state.minutes=1320; pos=Vector3.zero; Wildlife(.05f);
                    Require(attacked && animals[0].gameObject.activeSelf,"night attack");
                    pos=new(0,0,6);
                    int plants=state.plots.FindAll(p=>p.plant!=Plant.None).Count;
                    for(int step=0;step<270;step++) Wildlife(.05f);
                    Require(state.damage>3,"coyote path to cabin");
                    Require(state.plots.FindAll(p=>p.plant!=Plant.None).Count<plants,"coyote path to crops");
                    pos=new(-9.74f,0,-1);
                    face=Vector3.forward;
                    ShootAt(animals[7].position+Vector3.up*.3f); Require(life[7]==0 && markKill,"practice rail");
                    CheckShooting(Require);
                    Dawn(true); Require(state.day==3 && state.damage==0 && place==Place.Cabin,"pass out and repair");
                    { var kept3=state; state=Decode(JsonUtility.ToJson(state)); state.health=0; WakeAtDoctor(); Require(state.day==4 && state.health==10 && place==Place.Indoors && Town.Lots[visiting].kind==Kind.Doctor && !Solid(pos),"wake at the doctor's"); state=kept3; view.NewDay(state); summaryTime=0; Change(Place.Cabin,Bedside,Vector3.back); }
                    break;
                case 133:
                    StartDay(true);
                    Require(place==Place.Cabin && pos==Bedside,"Continue starts at home");
                    break;
                case 136:
                    hasSave=true; StartDay(false);
                    Require(state.day==1 && place==Place.Ranch && state.drops.Count==0,"New Game resets the world");
                    break;
                case 139:
                    StartDay(true,true);
                    Require(state.day==5 && state.Own(Tool.Hoe) && place==Place.Cabin && SaveFile==ImportedFile,"independent Godot slot");
                    break;
                case 141:
                    var oldFarm=RanchState.Start(false);
                    var upgraded=Decode(JsonUtility.ToJson(oldFarm));
                    Require(upgraded.version==8 && upgraded.plots.Count==6454 && upgraded.Own(Tool.Saw),"Homestead save expansion");
                    Change(Place.Ranch,Vector3.zero,Vector3.back);
                    noticeUntil=0; state.minutes=620;
                    float energy=state.energy;
                    MoveRancher(Vector3.right,.5f,false); float walk=pos.x;
                    pos=footVelocity=Vector3.zero; MoveRancher(Vector3.right,.5f,true);
                    Require(pos.x>walk*1.35f && state.energy==energy,"sprint speed and energy");
                    footVelocity=Vector3.zero; pos=new(3,0,-5.7f);
                    MoveRancher(Vector3.back,.1f,true);
                    Require(pos.z> -6.3f,"sprint respects narrow fence");
                    pos=new(0,0,-1);
                    this.breath=FullBreath; for(int n=0;n<50;n++) MoveRancher(Vector3.back,.1f,true);
                    Require(pos.z< -31,"sprint to south pasture");
                    pos=new(-11,0,-25); state.water=0;
                    Interact(true); Require(state.water==RanchState.Capacity,"Willow Pond refill");
                    MoveRancher(Vector3.left,.1f,true);
                    Require(pos.x> -11.4f,"pond collision");
                    sprinting=false; pos=new(-12,0,-22); view.ResetCamera(pos); noticeUntil=0;
                    break;
                case 153: ScreenCapture.CaptureScreenshot("pond.png"); break;
                case 155:
                    var field=state.plots.Find(p=>p.obstacle==Obstacle.Oak && p.z< -17);
                    for(int n=0;n<3;n++) state.Work(field,Tool.Axe);
                    view.Refresh(field);
                    var roundTrip=Decode(JsonUtility.ToJson(state));
                    Require(roundTrip.wood==3 && roundTrip.At(field.x,field.z).obstacle==Obstacle.None,"cleared acreage persists");
                    pos=new(-14,0,-10); view.ResetCamera(pos);
                    break;
                case 167: ScreenCapture.CaptureScreenshot("grove.png"); break;
                case 169: mapOpen=true; DrawMap(); break;
                case 173: ScreenCapture.CaptureScreenshot("ranch-map.png"); break;
                case 177: mapOpen=false; pos=new(14,0,-10); view.ResetCamera(pos); break;
                case 185: ScreenCapture.CaptureScreenshot("quarry.png"); break;
                case 187:
                    state.wood=12; state.plan=Piece.Shed;
                    var site2=state.At(2,-12);
                    for(int x=2;x<4;x++)
                    for(int z=-12;z< -10;z++)
                    {
                        var tile=state.At(x,z);
                        while(tile.obstacle!=Obstacle.None)
                        {
                            var t=Growth.Of(tile.obstacle).tool;
                            Require(state.Work(tile,t),"shed site preparation");
                        }
                        view.Refresh(tile);
                    }
                    Require(state.Construct(site2) && Solid(new(3,0,-11)),"field shed footprint");
                    view.Structure(site2);
                    pos=new(2.5f,0,-13.36f); view.ResetCamera(pos);
                    break;
                case 196: ScreenCapture.CaptureScreenshot("shed.png"); break;
                case 198:
                    Use(2.5f,-13.36f); Require(storing,"shed storage access"); ClosePanels();
                    var restore=Decode(JsonUtility.ToJson(state));
                    Require(restore.Anchor(restore.At(3,-11)).piece==Piece.Shed && restore.Dismantle(restore.At(3,-11))
                        && restore.OpenGround(2,-12,2,2),"shed save and removal");
                    break;
                case 201:
                    Require(state.herd.Count==0,"empty herd on old slot");
                    for(int x=2;x<7;x++)
                    for(int z=-16;z< -12;z++)
                    {
                        var plot=state.At(x,z);
                        state.Raze(x,z,1,1); foreach(var g in state.plots) if(Math.Abs(g.x-x)<2 && Math.Abs(g.z-z)<2) view.Refresh(g);
                    }
                    state.wood=18; state.stone=6; state.plan=Piece.Barn;
                    state.fiber=30; state.water=20;
                    state.cash=400; state.minutes=570;
                    pos=new(4,0,-17.35f); view.ResetCamera(pos);
                    Require(state.CanBuild(state.At(2,-16)),"barn site");
                    cooldown=0; SiteBarn(4,-16,false);
                    break;
                case 207: ScreenCapture.CaptureScreenshot("barn-preview.png"); break;
                case 209:
                    SiteBarn(4,-16,true);
                    Require(state.Barn!=null && Solid(new(6,0,-13)),"barn construction");
                    noticeUntil=0; target="";
                    break;
                case 222: ScreenCapture.CaptureScreenshot("barn.png"); break;
                case 225:
                    Use(4,-17.35f); Require(place==Place.Barn && !Solid(pos),"enter barn from ranch");
                    OpenLedger(); Purchase(true); Purchase(false);
                    Require(state.herd.Count==2 && state.cash==310,"buy calf and chick");
                    naming=state.InPen(0); animalName="Rosie"; SaveName();
                    ClosePanels(); noticeUntil=0;
                    break;
                case 239: ScreenCapture.CaptureScreenshot("young.png"); break;
                case 241:
                    Use(-1,3.1f); Use(1,3.1f);
                    Require(state.herd.TrueForAll(a=>a.petted),"pet both animals");
                    TendHerd(true); TendHerd(false);
                    Require(state.Hungry==0 && state.Thirsty==0,"fill both troughs");
                    Use(0,-4.26f); Require(place==Place.Ranch && !Solid(pos),"exit barn");
                    for(int d=0;d<3;d++)
                    {
                        if(d>0)
                        {
                            state.Tend(true); state.Tend(false);
                            foreach(var a in state.herd) state.Pet(a);
                        }
                        Dawn();
                    }
                    var savedHerd=Decode(JsonUtility.ToJson(state));
                    Require(savedHerd!=null && savedHerd.herd.Count==2 && savedHerd.Ready(Tool.Milk)==2 &&
                        savedHerd.Ready(Tool.Egg)==3 && savedHerd.InPen(0).name=="Rosie" && savedHerd.ValidBarn(),"named mature herd and uncollected goods persist");
                    Use(0,-2.82f); Use(4,-17.35f);
                    Require(place==Place.Barn,"revisit after three mornings");
                    Purchase(true); Purchase(false); Purchase(false);
                    TendHerd(true); TendHerd(false); noticeUntil=0;
                    pos=new(0,0,-.55f);
                    break;
                case 260: ScreenCapture.CaptureScreenshot("herd.png"); break;
                case 262: OpenLedger(); break;
                case 267: ScreenCapture.CaptureScreenshot("ledger.png"); break;
                case 270:
                    Gather(); Gather();
                    Require(state.Count(Tool.Milk)==2 && state.Count(Tool.Egg)==3,"collect goods once");
                    ClosePanels(); Use(0,-4.26f);
                    int proceeds=state.Ship(),beforeSale=state.cash;
                    Dawn();
                    Require(proceeds==78 && state.cash==beforeSale+78,"barn shipment settled");
                    break;
                case 275:
                    state.day=18; state.wood=23; state.energy=90;
                    for(int x=7;x<=17;x++)
                    for(int z=-16;z<=-11;z++)
                    {
                        state.Raze(x,z,1,1); foreach(var g in state.plots) if(Math.Abs(g.x-x)<2 && Math.Abs(g.z-z)<2) view.Refresh(g);
                    }
                    Change(Place.Ranch,new(10,0,-17.35f),Vector3.forward);
                    Select(Array.FindIndex(state.bag,s=>s.item==Tool.Saw));
                    cooldown=0; layingPasture=true; SitePasture(10,-16,false);
                    Require(Decode(JsonUtility.ToJson(state).Replace("\"version\":7","\"version\":4")).herd.Count==5,"stockyard save upgrade");
                    break;
                case 277:
                    mapOpen=true; DrawMap();
                    Require(pasturePin!=null && clearing==0,"pasture recommendation");
                    break;
                case 278: ScreenCapture.CaptureScreenshot("pasture-map.png"); break;
                case 280: mapOpen=false; break;
                case 281: ScreenCapture.CaptureScreenshot("pasture-plan.png"); break;
                case 283:
                    SitePasture(10,-16,true);
                    Require(state.wood==0 && state.pastures.Count==1 && !Solid(new(10,0,-16)) && Solid(new(9,0,-16)),"pasture gate and fence collision");
                    TurnOut(NearbyGate());
                    Require(state.Outside && state.Hungry==0 && state.Thirsty==5,"grazing without free water");
                    state.Add(Tool.HaySeed,13);
                    for(int x=14;x<=16;x++)
                    for(int z=-16;z<=-13;z++)
                    {
                        var p=state.At(x,z);
                        Require(state.Work(p,Tool.Hoe) && state.Work(p,Tool.HaySeed),"sow hay");
                    }
                    for(int d=0;d<3;d++)
                    {
                        state.water=20;
                        for(int x=14;x<=16;x++)
                        for(int z=-16;z<=-13;z++) state.Work(state.At(x,z),Tool.Water);
                        state.Tend(false); Dawn();
                    }
                    state.minutes=585;
                    Change(Place.Ranch,new(10,0,-17.25f),Vector3.back);
                    view.Orbit(0,6,3);
                    var outdoor=Decode(JsonUtility.ToJson(state));
                    Require(outdoor.Outside && outdoor.grazing.Fresh(outdoor.day)==10 && outdoor.At(15,-15).Ripe && outdoor.Own(Tool.HaySeed),"grazing, regrowth and hay save");
                    break;
                case 319: ScreenCapture.CaptureScreenshot("pasture.png"); break;
                case 320:
                    pos=new(14,0,-17.15f); view.ResetCamera(pos); view.Orbit(0,6,6);
                    Select(Array.FindIndex(state.bag,s=>s.item==Tool.Scythe));
                    break;
                case 348: ScreenCapture.CaptureScreenshot("hay.png"); break;
                case 350:
                    foreach(var a in state.herd)
                    {
                        var spot=view.PenPosition(a.pen);
                        Require(spot.x>=8 && spot.x<=12 && spot.z>=-15 && spot.z<=-12,"animal stays on pasture");
                    }
                    for(int z=-16;z<=-13;z++)
                        foreach(var p in state.Plan(state.At(15,z),Tool.Scythe,true,true)) { state.Work(p,Tool.Scythe); view.Refresh(p); }
                    Require(state.hay==48,"harvest four hay rows");
                    state.minutes=1080; Use(4,-17.35f);
                    Require(!state.Outside && place==Place.Barn,"herd returns at dusk");
                    state.water=20; TendHerd(false); Dawn();
                    Require(state.Winter && !state.Outside && state.WinterNeed==35 && Decode(JsonUtility.ToJson(state)).hay==48,"winter hayloft save");
                    Change(Place.Ranch,new(10,0,-17.35f),Vector3.back);
                    state.minutes=600;
                    break;
                case 365: ScreenCapture.CaptureScreenshot("winter.png"); break;
                case 366:
                    Use(4,-17.35f); OpenLedger(); TendHerd(true); TendHerd(false);
                    Require(state.hay==43 && state.WinterNeed==30 && state.Hungry==0,"loft feeds herd through winter");
                    barnUntil=0;
                    break;
                case 373: ScreenCapture.CaptureScreenshot("winter-ledger.png"); break;
                case 375:
                    ClosePanels();
                    var v5=Decode(JsonUtility.ToJson(state).Replace("\"version\":7","\"version\":5"));
                    Require(v5!=null && v5.version==8 && v5.hay==43 && v5.herd.Count==5,"pastures migration");
                    EnterDev();
                    Require(sandbox && !Save() && state!=original && state.hay==43,"dev copy cannot save");
                    god=wealth=freeBuild=true; state.health=2; state.water=0; state.hunger=state.thirst=90; ApplyDev();
                    Require(state.Food==100 && state.Hydration==100,"god mode restores player needs");
                    Require(state.health==10 && state.water==20 && state.freedom && state.cash==999999,"dev overrides");
                    DevAdvance(60);
                    Require(state.minutes==660 && original.minutes==600,"time isolation");
                    state.wood=state.stone=0;
                    var freePlot=state.plots.Find(p=>state.OpenGround(p.x,p.z));
                    Require(state.PlacePiece(Piece.Bench,freePlot.x,freePlot.z,0) && state.Dismantle(freePlot) && !state.Own(Tool.Bench),"dev unlimited construction");
                    // Everywhere on the map can be reached by clicking it.
                    int landed=0;
                    for(float jx=Country.MinX+3;jx<Country.MaxX-3;jx+=48) for(float jz=Country.MinZ+3;jz<Country.MaxZ-3;jz+=36)
                    { OpenJump(); JumpTo(new(jx,0,jz)); Require(!mapOpen && !jumping && !Solid(pos) && (pos-new Vector3(jx,0,jz)).magnitude<16,"teleport to "+jx+", "+jz); landed++; }
                    Debug.Log("Teleported to "+landed+" spots");
                    LeaveDev();
                    Require(!sandbox && !god && !wealth && !freeBuild && state.minutes==600 && place==Place.Barn && state.hay==43,"return to player ranch");
                    // The panel's switches come back with it, and never reach the real ranch.
                    int wallet=state.cash; var owned=JsonUtility.ToJson(state);
                    EnterDev(); Require(!god && !wealth && !unlockAll && state.testSky==Sky.Auto,"developer switches start off");
                    god=wealth=freeze=unlockAll=true; state.testSky=Sky.Rain; KeepDev(); LeaveDev();
                    Require(!god && !wealth && !freeze && !unlockAll && JsonUtility.ToJson(state)==owned,"remembered switches stay off the real ranch");
                    prefs=JsonUtility.FromJson<Preferences>(JsonUtility.ToJson(prefs)); prefs.Tidy();
                    EnterDev();
                    Require(god && wealth && freeze && unlockAll && !instant && !freeBuild && state.testSky==Sky.Rain && state.cash==999999 && cashBefore==wallet && state.expanded,"developer switches remembered");
                    LeaveDev(); prefs.dev=new();
                    Require(JsonUtility.ToJson(state)==owned && state.cash==wallet,"real ranch untouched by remembered switches");
                    title=true; EnterDev();
                    Require(state.ValidBarn() && state.ValidConstruction() && state.Outside && state.expanded,"working demo ranch");
                    break;
                case 381: ScreenCapture.CaptureScreenshot("developer.png"); break;
                case 383:
                    devOpen=false;
                    Select(0);
                    break;
                case 393: ScreenCapture.CaptureScreenshot("production.png"); break;
                case 395:
                    Use(7,-17.06f);
                    Require(station?.piece==Piece.Mill && state.Collect(station),"collect mill order");
                    ClosePanels(); Use(3,-17.04f);
                    Require(station?.piece==Piece.Dairy && state.Remaining(station)==240,"dairy station");
                    break;
                case 399: ScreenCapture.CaptureScreenshot("order.png"); break;
                case 400:
                    FinishOrders(); state.Collect(station); noticeUntil=0;
                    break;
                case 401:
                    ScreenCapture.CaptureScreenshot("recipes.png"); break;
                case 402:
                    state.StartOrder(station,Tool.Cheese,1);
                    ClosePanels();
                    BeginBuild();
                    focus=new(8,0,-15); zoom=24;
                    ChoosePlan(Piece.Workshop);
                    DesignAt(9,-20,false);
                    break;
                case 407: ScreenCapture.CaptureScreenshot("construction.png"); break;
                case 409:
                    var hit=view.StructureUnder(cam.ScreenPointToRay(cam.WorldToScreenPoint(new Vector3(3,1.5f,-15.5f))));
                    Require(hit==state.At(2,-16),"select a building under the pointer");
                    DesignAt(9,-20,true);
                    Require(state.At(8,-20).piece==Piece.Workshop,"construction placement");
                    action=BuildAction.Move;
                    DesignAt(3,-16,true); turn=1; DesignAt(4,-21,true);
                    var relocated=state.At(4,-22);
                    Require(relocated.piece==Piece.Dairy && relocated.turn==1 && state.At(2,-16).piece==Piece.None,"move and rotate dairy");
                    action=BuildAction.Paint; swatch=3; DesignAt(4,-22,true);
                    var afterMove=Decode(JsonUtility.ToJson(state));
                    Require(afterMove!=null && afterMove.At(4,-22).paint==3 && afterMove.Remaining(afterMove.At(4,-22))==240,"order and paint save");
                    ChoosePlan(Piece.Boards); DesignAt(6,-22,true);
                    Require(!Solid(new(6,0,-22)) && Solid(new(4,0,-21)),"walk on paths and collide with buildings");
                    action=BuildAction.Reclaim; DesignAt(6,-22,true);
                    Require(state.At(6,-22).piece==Piece.None,"reclaim path");
                    HomeView(); view.HidePlan(); break;
                case 414: ScreenCapture.CaptureScreenshot("homestead.png"); break;
                case 416:
                    EndBuild(); FinishOrders();
                    Require(state.Collect(state.At(4,-22)),"dev finish all");
                    Change(Place.Cabin,Bedside,Vector3.back);
                    Use(-1.63f,-.39f); Require(place==Place.Cellar,"cellar hatch");
                    Use(0,Rooms.Deep(place));
                    Require(station==state.cellar && state.StartOrder(station,Tool.Aged,1),"cellar order");
                    ClosePanels(); break;
                case 422: ScreenCapture.CaptureScreenshot("cellar.png"); break;
                case 424:
                    Use(0,-2.82f); Require(place==Place.Cabin,"exit cellar");
                    DevAdvance(1440);
                    Require(state.Ready(state.cellar) && state.Collect(state.cellar),"next day dev tool");
                    LeaveDev();
                    Require(title && !sandbox && state.hay==43,"leave sample ranch");
                    break;
                case 428: ScreenCapture.CaptureScreenshot("title-new.png"); break;
                case 430:
                    title=false; noticeUntil=0;
                    state.cash=500; state.minutes=600; state.day=9;
                    Change(Place.Ranch,Street(-20,0),Vector3.right);
                    Use(liveryGate.x,liveryGate.z);
                    Require(livery && !state.horse.owned,"livery");
                    coatPick=1; horseName="Dusty"; break;
                case 445: ScreenCapture.CaptureScreenshot("livery.png"); break;
                case 446:
                    float clock=state.minutes;
                    for(int i=0;i<30;i++) LiveryTick(1f/60);
                    Require(livery && state.minutes>clock && horseName=="Dusty","time runs at the livery");
                    horseName="   "; BuyHorse();
                    Require(!state.horse.owned && state.cash==500,"horse needs a name");
                    horseName="Dusty"; BuyHorse();
                    Require(state.horse.owned && state.cash==260 && !livery && HorseHere && !Solid(HorseAt),"buy a horse");
                    var papers=Decode(JsonUtility.ToJson(state)).horse;
                    Require(papers.name=="Dusty" && papers.coat==1 && papers.x>250 && papers.hitched,"horse save");
                    Require(Decode(JsonUtility.ToJson(state).Replace("\"horse\"","\"gone\""))?.horse.owned==false,"saves from before horses");
                    pos=HorseAt+Vector3.forward*1.2f;
                    Interact(true); Require(riding,"mount");
                    pos.z=Country.TownZ; float from=pos.x,breath=state.horse.wind;
                    for(int i=0;i<60;i++) MoveRancher(Vector3.left,1f/60,true);
                    Require(from-pos.x>9 && state.horse.wind<breath && HorseAt==pos,"gallop");
                    pos.x=Country.TownX-2; noticeUntil=0; view.ResetCamera(pos); break;
                case 454: ScreenCapture.CaptureScreenshot("street-ride.png"); break;
                case 456:
                    pos=Street(-22,0); float seconds=FollowRoad(true);
                    Require(OnRanch && riding && HorseAt==pos && seconds>40 && seconds<150,"ride home in "+seconds.ToString("0")+" seconds");
                    pos=new(RanchState.RailX-.3f,0,1.2f);
                    Interact(true);
                    Require(!riding && state.horse.hitched && !Solid(pos) && Mathf.Abs(state.horse.x-RanchState.RailX)<.01f,"hitch at the rail");
                    state.hay=5; state.horse.fed=state.horse.watered=false;
                    Groom(); Require(state.horse.Cared && state.hay+state.fiber>0,"feed, water and brush");
                    pos=new(5.2f,0,.9f); face=new Vector3(.8f,0,.5f).normalized; noticeUntil=0;
                    view.ResetCamera(pos); view.Closer(11); break;
                case 470: ScreenCapture.CaptureScreenshot("horse.png"); break;
                case 471:
                    state.horse.hitched=false; pos=new(0,0,-3);
                    Whistle();
                    for(int i=0;i<240;i++) HorseTick(1f/60);
                    Require((HorseAt-pos).magnitude<2.2f && !Solid(HorseAt,true),"whistle");
                    Mount(); state.minutes=1000;
                    pos=new(-6,0,-17); face=Vector3.left; pace=Vector3.left*13; groundSpeed=13; sprinting=true;
                    state.horse.x=pos.x; state.horse.z=pos.z; state.horse.heading=-90;
                    view.ResetCamera(pos); view.Closer(13); break;
                case 482: ScreenCapture.CaptureScreenshot("gallop.png"); break;
                case 483:
                    state.minutes=1290; pos=new(-10,0,-22); pace=Vector3.zero; groundSpeed=0; sprinting=false;
                    state.horse.x=pos.x; state.horse.z=pos.z;
                    armed=aiming=true; face=new Vector3(.3f,0,-.95f).normalized; view.Equip(tool,true);
                    view.ResetCamera(pos); view.Closer(15); break;
                case 514: Require(view.GunLevel>.98f,"revolver raised in the saddle"); ScreenCapture.CaptureScreenshot("night-ride.png"); break;
                case 515:
                    int trust=state.horse.bond;
                    Dawn();
                    Require(!riding && state.horse.bond==trust+1 && state.horse.hitched && state.horse.area==Place.Ranch,"horse home by morning");
                    break;
                case 517:
                    Change(Place.Ranch,new(3,0,-9),new Vector3(-.75f,0,-.66f));
                    armed=aiming=true; view.Equip(tool,true); view.Closer(5.2f); break;
                case 550:
                    Require(view.GunLevel>.98f,"revolver raised");
                    view.Shoot(Barrel+face*20,0); break;
                case 553: Require(view.GunLevel>1.02f,"recoil"); ScreenCapture.CaptureScreenshot("revolver.png"); break;
                case 580:
                    Require(Mathf.Abs(view.GunLevel-1)<.02f,"recoil settles");
                    armed=aiming=false; view.Equip(tool,false); break;
                case 610: Require(view.GunLevel==0,"holstered"); break;
                case 611:
                    // Out along every trail to every place, on foot.
                    foreach(var t in Country.Trails)
                    {
                        Walk(t[0],t[1]);
                        for(int i=2;i<t.Length;i+=2) Head(new(t[i],0,t[i+1]),.8f);
                        int there=Country.SiteAt(pos.x,pos.z);
                        if(there<0) continue;
                        Discover(); Require(state.Found(there),"find "+Country.Sites[there].name);
                    }
                    foreach(int i in new[]{Country.Station,Country.Bridge}) { pos=SiteSpot(i); Discover(); }
                    for(int i=0;i<Country.Sites.Length;i++) Require(state.Found(i),"every place found, "+Country.Sites[i].name);
                    pos=SiteSpot(Country.Mine); int gold=state.Count(Tool.Nugget);
                    Interact(true); Require(state.Count(Tool.Nugget)==gold+3,"ore cart");
                    pos=SiteSpot(Country.Lookout); Interact(true); Require(state.surveyed,"survey from the hill");
                    // Ruth's forge, and a giant brought down with what she makes.
                    int purse=state.cash; state.cash=600; state.wood=60; state.stone=60; state.minutes=660;
                    UseDoor(Town.Index(Kind.Smithy)); Require(place==Place.Smithy,"blacksmith entry");
                    Use(0,.1f+Rooms.Deep(place)); Require(talk==6,"talk to Ruth"); AskFor(Ask.Wares); Require(shopping && state.Improve(Tool.Axe) && state.Improve(Tool.Axe) && state.axeLevel==3,"forge a steel axe");
                    ClosePanels(); Use(0,-2.7f-Rooms.Deep(place)); Require(InTown && !Solid(pos),"blacksmith return");
                    var elder=state.plots.Find(p=>p.obstacle==Obstacle.Giant);
                    Require(elder!=null && Solid(RanchView.Spot(elder)+new Vector3(.8f,0,0)),"giants are solid");
                    while(elder.obstacle!=Obstacle.None) { state.energy=state.limit=100; Require(state.Work(elder,Tool.Axe),"chop the giant"); }
                    view.Refresh(elder); state.cash=purse;
                    var reread=Decode(JsonUtility.ToJson(state)); Require(reread.axeLevel==3 && reread.At(elder.x,elder.z).obstacle==Obstacle.None,"tool levels are saved");
                    pos=SiteSpot(Country.Camp); var gus=view.Gus.position; gus.y=0; Head(gus,1.7f); Interact(true); Require(talk==Conversations.Gus && replies.Count==4,"talk to Gus from "+pos); AskFor(Ask.Places); ClosePanels(); Require(!Talking && !Panel,"leave Gus be");
                    state.horse.hitched=false;
                    // From all around the camp, rocks and creek and all.
                    int came=0,tried=0;
                    for(int i=0;i<12;i++)
                    {
                        var far=pos+Quaternion.Euler(0,i*30,0)*Vector3.forward*(18+i%3*13);
                        if(!Country.Inside(far.x,far.z) || Solid(far,true)) continue;
                        tried++; state.horse.x=far.x; state.horse.z=far.z; Whistle();
                        for(int k=0;k<1500 && called>0;k++) HorseTick(1f/60);
                        if((HorseAt-pos).magnitude<3) came++; else Debug.Log("Horse stuck at "+HorseAt+" coming from "+far);
                    }
                    Require(tried>6 && came==tried,"whistle across country "+came+" of "+tried);
                    noticeUntil=bannerUntil=0; break;
                case 612:
                    Change(Place.Ranch,SiteSpot(Country.Camp)+new Vector3(.4f,0,-1.6f),Vector3.left); break;
                case 616: ScreenCapture.CaptureScreenshot("camp.png"); break;
                case 618: OpenMap(); break;
                case 620: ScreenCapture.CaptureScreenshot("country-map.png"); break;
                case 621: mapOpen=false; Require(!InTown && place==Place.Ranch,"map closes");
                    { var shut=Cache.Of(11); pos=CacheSpot(shut)+new Vector3(0,0,-1.3f); Require(!Solid(pos),"room to kneel by the trunk"); Interact(true); Require(loot!=null && backpack && lootName==shut.name,"lift a lid"); Unpack(.9f); Require(turnedUp==2,"things turn up one at a time"); } break;
                case 622: { int n=LastFull(); Unpack(9); Require(n>0 && !Hidden(n-1),"everything found"); ScreenCapture.CaptureScreenshot("loot.png"); } break;
                case 623: { int before=state.cash; var first=loot.goods[0].item; PackMouse(EventType.MouseDown,0,false,LootSlot(0).center); Require(dragLoot==0,"pick something out of the trunk"); PackMouse(EventType.MouseUp,0,false,PackSlot(26).center); Require(loot.goods[0].count==0 && (first==Tool.Cash?state.cash>before:state.Own(first)),"drag it to the pack");
                    LootAll(); if(loot!=null) LootAll(); Require(loot==null && !Panel,"take everything"); state.bag[25]=new Stack(Tool.Map,1); EatFromPack(25); Require(state.digDay==state.day && waypoint.HasValue && !Panel,"read a map"); bannerUntil=0; waypoint=null; state.digX=SiteSpot(Country.Flats).x; state.digZ=SiteSpot(Country.Flats).z; pos=SiteSpot(Country.Flats)+new Vector3(.2f,0,-1.5f); Treasure(); state.energy=state.limit=100; Interact(true); Require(loot!=null && lootName=="Buried chest" && state.digDay==0,"dig up a chest"); Treasure(); LootAll(); if(loot!=null) ClosePanels(); CheckGang(Require); CheckFishing(Require); CheckLode(Require); } break;
                case 624:
                    // A timed stretch of the open range with vertical sync off.
                    Change(Place.Ranch,new(0,0,-9),Vector3.back); view.Closer(36); state.minutes=720;
                    QualitySettings.vSyncCount=0; Application.targetFrameRate=-1; break;
                case 635: view.Muster(); timer=Time.realtimeSinceStartup; break;
                case 790: calm=view.Alive; view.Startle(pos,70); break;
                case 834:
                {
                    // Birds and small game live round the rancher, and a shot puts the birds up.
                    var wary=view.Alive; Debug.Log("Living things "+calm+", after a shot "+wary);
                    Require(calm.birds>=1 && wary.flying>calm.flying,"birds about, and startled"); break;
                }
                case 835:
                    Debug.Log("Average frame "+((Time.realtimeSinceStartup-timer)*5).ToString("0.00")+" ms at "+Screen.width+" x "+Screen.height);
                    Change(Place.Ranch,new(0,0,-6),Vector3.back); noticeUntil=bannerUntil=0;
                    var kept=JsonUtility.FromJson<Preferences>("{\"music\":7,\"zoom\":0.5,\"day\":2}"); kept.Tidy();
                    Require(kept.music==1 && kept.zoom==.5f && kept.day==2 && kept.master==1,"settings read back");
                    float noon=state.minutes; prefs.day=2; Pass(1,false); float slow=state.minutes-noon;
                    noon=state.minutes; prefs.day=1; Pass(1,false); Require(Mathf.Abs(state.minutes-noon-slow*2)<.01f,"longer days");
                    OpenSettings(); Require(paused && settingsOpen && !guideOpen,"settings open"); break;
                case 836: Voices(); break;
                case 838: ScreenCapture.CaptureScreenshot("settings.png"); break;
                case 840: confirmQuit=true; break;
                case 842: ScreenCapture.CaptureScreenshot("settings-quit.png"); break;
                case 844:
                    CloseMenus(); Require(!paused,"settings close"); timer=Time.realtimeSinceStartup;
                    OpenGuide(); Require(paused && guideOpen && !settingsOpen,"guide open");
                    Debug.Log("Guide bound in "+((Time.realtimeSinceStartup-timer)*1000).ToString("0")+" ms with "+plates.Count+" pictures");
                    foreach(var plate in plates) Require(plate.Value,"picture of "+plate.Key);
                    for(int i=0;i<Tabs.Length;i++) Require(Array.Exists(Spreads,s=>s.tab==i),"pages for "+Tabs[i].name);
                    break;
                case 846:
                {
                    // In at every door in town and out again, at an hour when somebody would answer.
                    CloseMenus(); if(armed) armed=false; int doors=0; state.day=8;
                    for(int i=0;i<Town.Lots.Length;i++)
                    {
                        var l=Town.Lots[i]; if(!l.Enter) continue;
                        for(state.minutes=l.Home?360:l.Hours.from+1;state.minutes<1500;state.minutes+=10) { Stroll(); if(Shut(i)=="") break; }
                        UseDoor(i); Require(Rooms.Inside(place) && !Solid(pos),"way into "+l.name);
                        Use(0,-2.7f-Rooms.Deep(place)); Require(InTown && !Solid(pos),"way out of "+l.name); doors++;
                    }
                    Require(doors==Town.Lots.Length-1,"every door in town");
                    prefs.day=2; state.minutes=1250; Stroll();
                    Require(view.now[0].lot==22 && Shut(22)=="","Ada answers her door on longest days");
                    prefs.day=1; Stroll(); Require(Shut(22)=="Nobody is home.","Ada still walking on normal days");
                    state.minutes=570; Stroll(); pos=view.Seen(26)??Vector3.zero;
                    state.minutes=600; Change(Place.Ranch,Street(-37.5f,7.6f),Vector3.forward); view.Draw(state,pos,face,false,false,0);
                    Require(view.Seen(26).HasValue,"Pete on the store porch"); Interact(true); CheckTalk(Require);
                    // The train is in, and won't share the track.
                    Require(view.train.stopped && TrainAt(Street(Town.Rail,20)),"morning train"); pos=Street(Town.Rail,20); Stroll(); Require(!TrainAt(pos) && !Solid(pos),"stand clear");
                    noticeUntil=bannerUntil=0; listenUntil=0; Change(Place.Ranch,Street(-6,-1),Vector3.back); view.Orbit(35,-4,-6); break;
                }
                case 852: ScreenCapture.CaptureScreenshot("town-day.png"); break;
                case 853: Change(Place.Ranch,Street(88,14),Vector3.right); view.Orbit(62,-6,-6); break;
                case 860: ScreenCapture.CaptureScreenshot("town-train.png"); break;
                case 861: state.minutes=1200; Change(Place.Ranch,Street(3,0),Vector3.back); view.Orbit(-20,-4,-4); break;
                case 868: ScreenCapture.CaptureScreenshot("town-night.png"); break;
                case 869: Visit(Town.Index(Kind.Saloon)); pos=new(-1,0,-2); noticeUntil=0; break;
                case 876: Require(view.Seen(10).HasValue && view.Seen(11).HasValue,"Lottie and Fitch at the Spur"); ScreenCapture.CaptureScreenshot("town-saloon.png"); break;
                case 877:
                    EnterDev();
                    Require(sandbox && place==Place.Indoors && view.visiting==Town.Index(Kind.Saloon),"test copy inside saloon");
                    LeaveTownRoom(); Visit(19); LeaveDev();
                    Require(!sandbox && place==Place.Indoors && visiting==Town.Index(Kind.Saloon) && view.visiting==visiting,"discard test restores original saloon");
                    LeaveTownRoom(); state.minutes=1420; Stroll(); Visit(19); noticeUntil=0; break;
                case 884:
                    foreach(int i in new[]{4,7,24}) Require(view.Seen(i).HasValue && view.now[i].act==Act.Sleep,Townsfolk.All[i].name+" in bed");
                    ScreenCapture.CaptureScreenshot("town-asleep.png"); break;
                case 886:
                    LeaveTownRoom(); state.minutes=690; state.day=9;
                    Change(Place.Ranch,Vector3.zero,Vector3.back);
                    OpenJournal(); OrderAction(Posting.Story);
                    Require(!state.storySigned,"journal cannot sign from ranch");
                    MarkOrder(null);
                    Require(waypoint==BoardSpot && !journal,"journal points to town board");
                    Change(Place.Ranch,BoardSpot,Vector3.forward);
                    Use(BoardSpot.x,BoardSpot.z);
                    Require(journal && AtBoard,"read notice board beside sheriff");
                    state.beans=3;
                    break;
                case 889: ScreenCapture.CaptureScreenshot("town-board.png"); break;
                case 890:
                    OrderAction(Posting.Story); OrderAction(Posting.Field); OrderAction(Posting.Barn);
                    var copy=Decode(JsonUtility.ToJson(state));
                    Require(copy!=null && copy.storySigned && copy.Signed(Posting.Field) && copy.Due(Posting.Barn)==12,"signed orders survive save");
                    MarkOrder(state.Offer(Posting.Story));
                    var cafeStep=Town.Find(Kind.Cafe).Step;
                    Require(waypoint==Street(cafeStep.x,cafeStep.z),"journal marks cafe");
                    UseDoor(Town.Index(Kind.Cafe));
                    Require(DeliveryLot==Town.Index(Kind.Cafe),"enter cafe with order");
                    OpenJournal(); break;
                case 894: ScreenCapture.CaptureScreenshot("town-journal.png"); break;
                case 895:
                    int funds=state.cash;
                    OrderAction(Posting.Story); OrderAction(Posting.Story);
                    var paid=Decode(JsonUtility.ToJson(state));
                    Require(paid!=null && paid.cash==funds+40 && paid.beans==1 && paid.townChapter==1 &&
                        !paid.storySigned && paid.TownBonus==5,"Ada pays once and refers ranch to saloon");
                    break;
                case 899: ScreenCapture.CaptureScreenshot("town-paid.png"); break;
                case 900:
                    ClosePanels(); state.minutes=780; state.hunger=73; state.thirst=62; state.cash=150;
                    Use(-2,2.35f);
                    Require(dining && AtEatery && Panel,"order at Finch's counter");
                    break;
                case 903: ScreenCapture.CaptureScreenshot("finch-menu.png"); break;
                case 904:
                    BuyDish(1); BuyDish(3); BuyDish(6); BuyDish(7);
                    var diner=Decode(JsonUtility.ToJson(state));
                    Require(diner!=null && diner.hunger==13 && diner.thirst==22 && diner.cash==121 &&
                        diner.Own(Tool.Lunch) && diner.Own(Tool.Lemonade),"meal, drink and provisions survive save");
                    ClosePanels(); state.minutes=1230; OpenDining(); Require(!dining,"kitchen closes while inside");
                    LeaveTownRoom(); UseDoor(Town.Index(Kind.Saloon));
                    state.hunger=86; state.thirst=79; Use(-3,3.1f);
                    Require(dining && visiting==Town.Index(Kind.Saloon),"order at saloon bar");
                    break;
                case 908: ScreenCapture.CaptureScreenshot("saloon-menu.png"); break;
                case 909:
                    BuyDish(0); BuyDish(3);
                    Require(state.hunger==70 && state.thirst==37 && state.cash==115,"saloon prices and servings");
                    ClosePanels(); backpack=true; break;
                case 912: Mirror(); ScreenCapture.CaptureScreenshot("trail-pack.png"); break;
                case 913:
                    EatFromPack(Array.FindIndex(state.bag,s=>s.item==Tool.Lunch));
                    EatFromPack(Array.FindIndex(state.bag,s=>s.item==Tool.Lemonade));
                    Require(state.hunger==25 && state.thirst==0 && !state.Own(Tool.Lunch) && !state.Own(Tool.Lemonade),"use provisions from pack");
                    ClosePanels(); LeaveTownRoom(); state.water=0; state.thirst=90;
                    var tap=Street(Town.WellX,Town.WellZ-1.7f); Use(tap.x,tap.z);
                    Require(state.thirst==0 && state.water==RanchState.Capacity && state.cash==115,"town well for rancher and can");
                    break;
                case 916:
                    Change(Place.Ranch,new(0,0,-6),Vector3.back);
                    bool repaired=state.well;
                    state.thirst=50; state.well=false; Use(well.x,well.z-1.6f);
                    Require(state.thirst==50,"collapsed well stays dry");
                    state.well=true; Use(well.x,well.z-1.6f);
                    Require(state.thirst==0,"drink at repaired ranch well with a full can");
                    state.well=repaired;
                    break;
                case 920:
                    OpenKitchen(); Require(!cooking,"hearth restricted to cabin");
                    Change(Place.Cabin,new(0,0,-2.77f),Vector3.forward);
                    noticeUntil=0; state.minutes=780; state.hunger=65; state.thirst=58;
                    state.corn=3; state.beans=4; state.Add(Tool.Egg,3); state.Add(Tool.Meal,2);
                    state.chest[0]=new Stack(Tool.Milk,2);
                    Head(new Vector3(.6f,0,1.45f),.12f); Head(new Vector3(1.78f,0,1.45f),.12f);
                    break;
                case 924: ScreenCapture.CaptureScreenshot("cabin-kitchen.png"); break;
                case 925:
                    Require(Interact(true) && cooking && Panel && !useChest,"reach and open hearth from cabin door");
                    chosenDish=KitchenRecipe.For(Tool.Chowder); PrepareMeal(false);
                    Require(state.minutes==780 && state.corn==3 && state.chest[0].count==2,"chest protected by default");
                    useChest=true; break;
                case 929: ScreenCapture.CaptureScreenshot("cookbook.png"); break;
                case 930:
                    PrepareMeal(true);
                    Require(state.minutes==810 && state.corn==2 && state.chest[0].count==1 &&
                        state.Count(Tool.Chowder)==1 && state.Food>70 && state.Hydration>70,"eat chowder and pack leftovers");
                    chosenDish=KitchenRecipe.For(Tool.Cornbread); PrepareMeal(false);
                    var supper=Decode(JsonUtility.ToJson(state));
                    Require(supper!=null && supper.Count(Tool.Cornbread)==2 && supper.Count(Tool.Chowder)==1 &&
                        supper.chest[0].count==1 && supper.minutes==840,"save homemade meals and remaining ingredients");
                    break;
                case 934: ScreenCapture.CaptureScreenshot("kitchen-batch.png"); break;
                case 935:
                    ClosePanels(); OpenKitchen();
                    Require(cooking && !useChest,"reopening kitchen resets chest access");
                    ClosePanels(); EatFromPack(Array.FindIndex(state.bag,s=>s.item==Tool.Chowder));
                    Require(!state.Own(Tool.Chowder) && state.Food==100 && state.Hydration==100,"eat packed homemade serving");
                    break;
                case 940:
                    SwitchView(false);
                    Require(!view.Following,"indoor cutaway with travel camera selected");
                    Change(Place.Ranch,new(0,0,-6),Vector3.forward);
                    state.testSky=Sky.Clear; state.minutes=730;
                    Require(view.Following && LookMode && !mouseCaptured && cam.fieldOfView==54 &&
                        Resources.Load<Shader>("FrontierSky").isSupported,"third person starts outdoors without capturing test cursor");
                    CheckTravel(Require); CheckBody(Require); CheckFooting(Require);
                    Change(Place.Ranch,new(0,0,-7),Vector3.forward);
                    noticeUntil=bannerUntil=0; break;
                case 946: Require(Kits.Real && view.WildDrawn>200,"real trees and rocks in view"); ScreenCapture.CaptureScreenshot("third-ranch.png"); break;
                case 947:
                    Change(Place.Ranch,new(-4.6f,0,.32f),Vector3.back);
                    Require(Vector3.Distance(pos,cam.transform.position)<4,"camera pulls forward by the cabin wall"); break;
                case 951: ScreenCapture.CaptureScreenshot("third-porch.png"); break;
                case 952:
                    Change(Place.Ranch,new(0,0,-4),Vector3.right);
                    Select(0);
                    view.Orbit(0,26,0);
                    view.Draw(state,pos,face,false,false,0);
                    var soil=PointAt(cam.ScreenPointToRay(Pointer),true);
                    Require((soil-pos).magnitude<2.81f && Vector3.Dot(soil-pos,face)>.5f,"centered tool reaches ground ahead");
                    Farm(soil,false);
                    var plotScreen=cam.WorldToViewportPoint(new Vector3(Mathf.Round(soil.x),0,Mathf.Round(soil.z)));
                    var headScreen=cam.WorldToViewportPoint(pos+Vector3.up*1.55f);
                    Require(plotScreen.x>headScreen.x+.07f && plotScreen.y>.2f,"selected soil visible past shoulder"); break;
                case 954:
                    // Whatever the middle of the screen covers is what gets worked.
                    void Sight(Vector3 at)
                    {
                        for(int i=0;i<60;i++) { var v=cam.WorldToViewportPoint(at); view.Orbit((v.x-.5f)*18,(.5f-v.y)*14,0); view.Track(pos,false,false,0); }
                        Farm(PointAt(cam.ScreenPointToRay(Pointer),true),false);
                    }
                    var pocket=state.bag[0]; void Hold(Tool t) { state.bag[0]=new Stack(t,1); Select(0); } var stone=state.At(2,-12); var oak=state.At(2,-14); var soilAt=state.At(2,-13); var beyond=state.At(6,-12);
                    Change(Place.Ranch,new(0,0,-12),Vector3.right); var patch=state.plots.FindAll(q=>q.x>-5 && q.x<8 && q.z>-18 && q.z< -7); var was=patch.ConvertAll(q=>(q.obstacle,q.piece,q.plant,q.tilled)); foreach(var q in patch) (q.obstacle,q.piece,q.plant,q.tilled)=(Obstacle.None,Piece.None,Plant.None,false);
                    stone.obstacle=Obstacle.Stone; oak.obstacle=Obstacle.Oak;
                    Hold(Tool.Pick); Sight(new(2,.2f,-12)); Require(sighted==stone && toolMark==Mark.Ready && target.Contains("swing"),"crosshair on a stone, "+sighted?.x+" "+sighted?.z+" "+toolMark+" "+target);
                    Hold(Tool.Hoe); Sight(new(2,.2f,-12)); Require(sighted==stone && toolMark==Mark.Wrong,"wrong tool for a stone");
                    Hold(Tool.Axe); Sight(new(2,.9f,-14)); Require(sighted==oak && toolMark==Mark.Ready,"crosshair on a tree, "+sighted?.x+" "+sighted?.z+" "+toolMark);
                    Hold(Tool.Hoe); Sight(new(2,0,-13)); Require(sighted==soilAt && toolMark==Mark.Ready,"crosshair on soil between them, "+sighted?.x+" "+sighted?.z+" "+toolMark);
                    stone.obstacle=Obstacle.None; Sight(new(6,0,-12)); Require(sighted==beyond && toolMark==Mark.Far,"soil out of reach, "+sighted?.x+" "+sighted?.z+" "+toolMark);
                    for(int i=0;i<patch.Count;i++) (patch[i].obstacle,patch[i].piece,patch[i].plant,patch[i].tilled)=was[i]; state.bag[0]=pocket; Select(0);
                    Change(Place.Ranch,new(0,0,-4),Vector3.right); view.Orbit(0,26,0); view.Draw(state,pos,face,false,false,0); Farm(PointAt(cam.ScreenPointToRay(Pointer),true),false); break;
                case 956:
                    Require(target=="Open ground","work preview targets a nearby open plot");
                    ScreenCapture.CaptureScreenshot("third-farm.png"); break;
                case 957:
                    Change(Place.Ranch,new(RanchLand.Edge-10,0,0),Vector3.right);
                    armed=aiming=true; view.Equip(tool,true);
                    for(int i=0;i<40;i++) { view.Draw(state,pos,face,false,true,1f/60); Aim(); }
                    spread=gun.steady;
                    Require(cam.fieldOfView<45 && Vector3.Dot(shotLine,Vector3.right)>.9f && view.GunReady,"shoulder aim points forward");
                    break;
                case 966: ScreenCapture.CaptureScreenshot("third-aim.png"); break;
                case 967:
                    Change(Place.Ranch,Street(-22,0),Vector3.right);
                    backpack=true; Require(!LookMode,"backpack frees pointer");
                    ClosePanels(); Require(LookMode,"resume mouse look");
                    break;
                case 973: ScreenCapture.CaptureScreenshot("third-town.png"); break;
                case 974:
                    SwitchView(true); Require(!LookMode && cam.fieldOfView==35,"overhead restores wide farming view");
                    state.testSky=Sky.Auto;
                    Change(Place.Ranch,new(0,0,-6),Vector3.back); OpenGuide(); break;
            }
            // Every spread in the guide, one after another.
            const int firstSpread=978;
            int motion=frame-firstSpread-Spreads.Length*4;
            if(frame>=firstSpread && motion<=0)
            {
                int page=(frame-firstSpread)/4;
                if(page==Spreads.Length)
                {
                    Require(bookSpill=="","every page fits    "+bookSpill);
                    CloseMenus(); Require(!paused,"guide closes");
                    CheckRiding(Require);
                    motionPreview=Array.IndexOf(Environment.GetCommandLineArgs(),"-motionPreview")>=0;
                    SwitchView(false);
                    Change(Place.Ranch,Street(-31,0),Vector3.right);
                    view.Orbit(-49,-5,0);
                    cooldown=reload=0;
                    state.minutes=750; state.testSky=Sky.Clear;
                    noticeUntil=bannerUntil=0;
                }
                else if(page<Spreads.Length && (frame-firstSpread)%4==0) { spread_=page; flipAt=-9; }
                else if(page<Spreads.Length && (frame-firstSpread)%4==2) ScreenCapture.CaptureScreenshot("guide-"+page.ToString("00")+".png");
            }
            if(motion>984) { CheckWeather(motion-984,Require); return; }
            if(motion>744) { CheckDraw(motion-745,Require); return; }
            if(motion>504) { CheckStreet(motion-505,Require); return; }
            if(motion>264)
            {
                CheckTools(motion-265,Require);
                return;
            }
            if(motion>0)
            {
                const float dt=1f/60;
                if(motion==132)
                {
                    Require(!Jumping && view.jump.height==0,"back on foot after landing");
                    state.horse.x=pos.x; state.horse.z=pos.z; state.horse.heading=90;
                    state.horse.tired=false; state.horse.wind=state.horse.MaxWind;
                    Mount();
                }
                if(motion is 63 or 196) StartJump();
                bool run=motion>38 && motion<132 || motion>172;
                var input=motion>=110 && motion<132?Vector3.left:Vector3.right;
                MoveRancher(input,dt,run); HorseTick(dt);
                view.Draw(state,pos,input,true,false,dt,running:sprinting);
                if(motion==58) Require(view.FreeHands || view.BothHands,"both hands on a long tool, or it is put away, while sprinting");
                if(motion is 85 or 222) Require(view.jump.height>1.25f,"tucked jump at apex");
                if(motionPreview ? motion%3==0 : motion is 37 or 58 or 85 or 108 or 116 or 171 or 190 or 222 or 245)
                    ScreenCapture.CaptureScreenshot("motion-"+motion+".png");
                if(motion==264)
                {
                    Require(!Jumping && Fits(pos),"horse lands on clear ground");
                    Require(groundSpeed>12 && riding && sprinting,"rider and horse at full stride");
                }
                return;
            }
            if(!Panel && !livery) Interact(false);
            if(frame>430) HorseTick(1f/60);
            view.Draw(state,pos,face,false,aiming,1f/60);
            if(designing) view.Survey(focus,zoom,angle,shelf==3);
        }

        static readonly Tool[] demoTools={Tool.Hoe,Tool.Corn,Tool.Water,Tool.Scythe,Tool.Axe,Tool.Pick,Tool.Saw,Tool.Hammer};
        void CheckTools(int frame,Action<bool,string> require)
        {
            if(frame==0)
            {
                riding=false;
                Change(Place.Ranch,new(0,0,-4),Vector3.right);
                view.Orbit(-76,-1,3);
                noticeUntil=bannerUntil=0;
            }
            int tick=frame%30;
            if(tick==0)
            {
                state.bag[0]=new Stack(demoTools[frame/30],1);
                Select(0);
            }
            if(tick==5) view.Swing();
            view.Draw(state,pos,face,false,false,1f/60);
            if(motionPreview ? frame%3==0 : tick is 10 or 16)
                ScreenCapture.CaptureScreenshot("tool-"+frame+".png");
            if(frame==239)
            {
                state.testSky=Sky.Auto;
                require(!riding && !Jumping && tool==Tool.Hammer,"complete eight tool strokes");
            }
        }

        // A controlled crossing on Main Street. Use the normal character and
        // dialogue rendering paths with a reproducible route, independent of
        // who happens to be scheduled outside on this day.
        void CheckStreet(int frame,Action<bool,string> require)
        {
            const float dt=1f/60;
            const int rose=28;
            if(frame==0)
            {
                Change(Place.Ranch,Street(-15,-2),Vector3.forward);
                state.testSky=Sky.Clear; view.Orbit(0,-10,3);
                noticeUntil=bannerUntil=0; view.listening=-1;
                Sitting(rose);
                for(int i=0;i<view.now.Length;i++) view.now[i]=new Townsfolk.Now{away=true,lot=-1};
            }
            void Actor(int who,float x,float z,bool moving,float yaw)
            {
                view.now[who]=new Townsfolk.Now{lot=-1,stop=-1,at=new(-15+x,0,-2+z),walking=moving,heading=yaw,act=Act.Stand};
            }
            Actor(rose,.5f+Mathf.Max(0,75-frame)*dt*2.55f,1.65f,frame<75,-90);
            Actor(8,-4.6f+frame*dt*2.45f,3.4f,true,90);
            Actor(26,2.6f,4.4f,false,210);
            if(frame==76) { view.listening=rose; OpenTalk(rose); }
            if(frame==145) AskFor(Ask.Life);
            if(Talking) HoldTalk();
            view.Draw(state,pos,face,false,false,dt);
            if(frame==52) require(view.Seen(rose).HasValue && view.Striding(rose),"town walk transfers weight and articulates boots");
            if(frame==161) require(Talking && view.Answering(rose),"speaker gestures and looks at the rancher");
            if(motionPreview?frame%3==0:frame is 52 or 161) ScreenCapture.CaptureScreenshot("street-pose-"+frame+".png");
            if(frame==239)
            {
                ClosePanels(); view.listening=listener=-1; state.testSky=Sky.Auto;
                view.Orbit(0,0,-3);
            }
        }

        Vector3 swapMark;
        void CheckDraw(int frame,Action<bool,string> require)
        {
            const float dt=1f/60;
            if(frame==0)
            {
                Change(Place.Ranch,new(20,0,0),Vector3.right);
                view.Orbit(0,-6,0);
                state.testSky=Sky.Clear; state.loaded=6;
                breath=FullBreath; puffed=filling=false;
                reload=cooldown=0; spread=gun.snap; noticeUntil=bannerUntil=0;
                armed=true; view.Equip(tool,true);
            }
            aiming=frame>=14 && frame<202;
            if(frame==130) view.SwapShoulder();
            if(frame==139) view.Reload(.38f);
            if(frame==205) view.Hit(Vector3.forward);
            var move=frame>=145 && frame<202?Vector3.back:Vector3.zero;
            MoveRancher(move,dt,frame>=42 && frame<95);
            view.Track(pos,aiming,false,dt);
            SettleAim(dt,move!=Vector3.zero);
            if(aiming) Aim();
            if(frame==63)
            {
                require(view.braced && view.GunReady,"steady before firing");
                Fire();
            }
            if(frame==94)
            {
                swapMark=mark;
                view.SwapShoulder(Vector3.Dot(mark-pos,view.Forward));
            }
            if(frame==125) require(Mathf.Abs(cam.WorldToViewportPoint(swapMark).x-.5f)<.025f,"shoulder swap keeps the sighted point near center");
            view.Draw(state,pos,face,move!=Vector3.zero,aiming,dt);
            var rig=view.PlayerRig;
            if(frame==60) require(rig.Bound && rig.ChestWeight>.98f,"animated pelvis, hands, weighted torso and aimed upper body");
            if(frame==61) require(Vector3.Distance(rig.hand[0].position,rig.hand[1].position)<.155f,"support hand meets the revolver grip");
            if(frame==66) require(rig.RecoilWeight>.9f,"firing plays the recoil clip");
            if(frame==157) require(rig.LoadWeight>.9f && !view.GunReady,"reload animation while sidestepping");
            if(frame==210) require(rig.HurtWeight>.9f,"hit reaction on the upper body");
            if(frame==237) require(rig.ChestWeight<.01f && rig.Bound,"release the upper body after recovery");
            if(motionPreview?frame%3==0:frame is 63 or 120 or 157 or 210) ScreenCapture.CaptureScreenshot("shooting-"+frame+".png");
            if(frame==239)
            {
                require(state.loaded==5,"one round spent during shoulder change");
                state.testSky=Sky.Auto;
                armed=aiming=false; cooldown=0; view.Equip(tool,false);
            }
        }

        int thunderCues;
        void CheckWeather(int frame,Action<bool,string> require)
        {
            switch(frame)
            {
                case 1:
                    title=true; EnterDev(); devOpen=false;
                    Change(Place.Cabin,Bedside,Vector3.back);
                    state.minutes=839;
                    var plant=state.At(3,-3); plant.wet=false; plant.dry=2;
                    int can=state.water;
                    Pass(.1f,true);
                    require(plant.wet && plant.dry==0 && state.water==can && state.Raining,"rain waters ranch from indoors");
                    require(!view.Falling,"no indoor precipitation");
                    state.minutes=900;
                    Change(Place.Ranch,new(0,0,-4),Vector3.back);
                    view.Orbit(22,1,0); noticeUntil=bannerUntil=0;
                    break;
                case 8:
                    require(Resources.Load<Shader>("Precipitation").isSupported,"weather shader supported by player");
                    require(view.Falling && view.Rain>0,"rain visible in the yard");
                    ScreenCapture.CaptureScreenshot("weather-rain.png"); break;
                case 9: OpenForecast(); break;
                case 12: ScreenCapture.CaptureScreenshot("weather-forecast.png"); break;
                case 13:
                    ClosePanels(); TestWeather(Sky.Storm);
                    require(Decode(JsonUtility.ToJson(state)).testSky==Sky.Auto,"test weather stays out of saves");
                    break;
                case 20: ScreenCapture.CaptureScreenshot("weather-storm.png"); break;
                case 21: TestWeather(Sky.Clear); require(!view.Falling && state.At(3,-3).wet,"fields stay wet in clearing weather"); break;
                case 24: ScreenCapture.CaptureScreenshot("weather-clear.png"); break;
                case 25: TestWeather(Sky.Fog); break;
                case 29: ScreenCapture.CaptureScreenshot("weather-fog.png"); break;
                case 30: TestWeather(Sky.Dust); break;
                case 34: ScreenCapture.CaptureScreenshot("weather-dust.png"); break;
                case 35: state.day=22; TestWeather(Sky.Snow); break;
                case 39: ScreenCapture.CaptureScreenshot("weather-snow.png"); break;
                case 40: TestWeather(Sky.Auto); devOpen=true; break;
                case 43: ScreenCapture.CaptureScreenshot("weather-tools.png"); break;
                case 44:
                    if(Array.IndexOf(Environment.GetCommandLineArgs(),"-weatherPreview")>=0)
                    {
                        devOpen=false; state.day=1; TestWeather(Sky.Storm);
                        Time.captureFramerate=20;
                    }
                    break;
            }
            if(frame>=44)
            {
                if(devOpen || frame>=237)
                {
                    LeaveDev();
                    require(state.testSky==Sky.Auto && !sandbox,"forecast restored after test");
                    Debug.Log("Home route PASSED"); Application.Quit(0); return;
                }
                view.Draw(state,pos,face,false,false,.05f);
                if(frame>=170 && frame<234) ScreenCapture.CaptureScreenshot("squall-"+(frame-170)+".png");
                if(view.TakeThunder()) thunderCues++;
                if(frame==232) require(thunder && thunderCues==1,"one delayed thunder cue in storm preview");
                return;
            }
            view.Draw(state,pos,face,false,false,1f/60);
        }

        void CheckTravel(Action<bool,string> require)
        {
            view.Orbit(90,0,0);
            require(Vector3.Dot(TravelInput(1,0),Vector3.right)>.999f && Mathf.Abs(TravelInput(1,1).magnitude-1)<.001f,"free look steers forward and limits diagonals");
            view.Recenter(Vector3.back);
            require(Vector3.Dot(view.Forward,Vector3.back)>.999f,"recenter follows facing");
            pos=new(0,0,-8); footVelocity=Vector3.zero; breath=FullBreath; puffed=false;
            aiming=true; filling=false; reload=0;
            for(int i=0;i<24;i++) { MoveRancher(Vector3.zero,1f/60,true); SettleAim(1f/60,false); view.Track(pos,true,false,1f/60); }
            require(view.braced && breath<FullBreath && spread<gun.steady && cam.fieldOfView<37,"brace narrows aim and spends breath");
            view.SwapShoulder();
            for(int i=0;i<22;i++) view.Track(pos,true,false,1f/60);
            require(Vector3.Dot(cam.transform.position-pos,view.Right)<-.5f,"camera crosses to left shoulder without changing yaw");
            view.SwapShoulder(); MoveRancher(Vector3.right,.05f,true);
            require(!view.braced && !sprinting,"moving breaks steady aim without sprinting");
            aiming=false; spread=gun.snap;
            view.jump.height=1.3f;
            require(Barrel.y>Country.Ground(pos.x,pos.z)+2.2f,"barrel follows footing on ledges");
            view.jump.height=0;
            foreach(int fps in new[]{10,30,60,120})
            {
                float dt=1f/fps;
                pos=new(0,0,-8); footVelocity=Vector3.zero; breath=FullBreath;
                for(int i=0;i<fps;i++) MoveRancher(TravelInput(1,0),dt,true);
                require(pos.z< -13.7f && pos.z> -14.5f,"consistent running speed at "+fps+" Hz, "+pos.z);
                float z=pos.z;
                for(int i=0;i<fps/4;i++) MoveRancher(Vector3.zero,dt,false);
                require(z-pos.z<.62f && footVelocity==Vector3.zero,"braking distance at "+fps+" Hz");
                // A second at a jog, then a second at a walk. A sprint still works from either.
                float Second(bool walk,bool fast) { prefs.walk=walk; pos=new(0,0,-8); footVelocity=Vector3.zero; breath=FullBreath; for(int i=0;i<fps;i++) MoveRancher(TravelInput(1,0),dt,fast); return -8-pos.z; }
                float jog=Second(false,false),walk=Second(true,false),run=Second(true,true); prefs.walk=false;
                require(jog>3.4f && jog<3.9f && walk>1.4f && walk<1.55f && run>5.7f,"jog, walk and sprint at "+fps+" Hz, "+jog+" "+walk+" "+run);
            }
        }

        // The body does what it is told: feet stay where they are put down, and hands stay on the handle.
        void CheckBody(Action<bool,string> require)
        {
            var body=view.Person; require(body!=null && body.Bound,"the rancher has a body");
            const float dt=1f/60; Vector3 wasAt=pos,wasFace=face; face=Vector3.back; pos=new(0,0,-9);
            foreach(float speed in new[]{1.5f,3.8f})
            {
                view.Equip(Tool.None,false); var last=new Vector3[2]; float least=9; var slides=new System.Collections.Generic.List<(float high,float slide)>();
                for(int i=0;i<150;i++)
                {
                    pos.z=-9-(i*speed*dt)%9; view.Draw(state,pos,face,true,false,dt);
                    for(int k=0;k<2;k++) { var at=body.foot[k].position; at.y-=Country.Ground(at.x,at.z); if(i>60 && (at-last[k]).magnitude<.5f) { slides.Add((at.y,Mathf.Abs(at.z-last[k].z)/dt)); least=Mathf.Min(least,at.y); } last[k]=at; }
                }
                float sum=0; int n=0; foreach(var (high,slide) in slides) if(high<least+.012f) { sum+=slide; n++; }
                Debug.Log($"Planted feet at {speed} m/s slide {sum/n:0.00} m/s, lowest ankle {least:0.000}"); require(n>4 && sum/n<speed*.22f && least>.05f && least<.13f,$"feet stay put at {speed} m/s, {sum/n} {least}");
            }
            // Up a hill and down again, no foot may jump from one frame to the next.
            foreach(int way in new[]{1,-1})
            {
                var ahead=Vector3.right*way; var at=new Vector3(way>0?54:68,0,-66); pos=at; view.Equip(Tool.None,false); var last=new Vector3[2]; var before=new Vector3[2]; float worst=0;
                for(int i=0;i<190;i++)
                {
                    pos=at+ahead*(i*3.6f*dt); view.Draw(state,pos,ahead,true,false,dt);
                    for(int k=0;k<2;k++) { var b=body.foot[k].position; if(i>40) worst=Mathf.Max(worst,Mathf.Abs(b.y-2*last[k].y+before[k].y)); before[k]=last[k]; last[k]=b; }
                }
                Debug.Log($"Feet on a hill, way {way}, jolt {worst*100:0.0} cm"); require(worst<.04f,$"feet don't snap on a hill, {worst}");
            }
            foreach(var item in new[]{Tool.Hoe,Tool.Axe,Tool.Pick,Tool.Scythe})
            {
                view.Equip(item,false); for(int i=0;i<30;i++) view.Draw(state,pos,face,false,false,dt); view.Swing(); float worst=0;
                for(int i=0;i<50;i++) { view.Draw(state,pos,face,false,false,dt); worst=Mathf.Max(worst,Mathf.Max(view.gripMiss.x,view.gripMiss.y)); }
                require(worst<.015f,"both hands stay on the "+item+", "+worst);
            }
            view.Realistic(false); view.Draw(state,pos,face,false,false,dt); require(!body.Shown,"the old rancher can still be chosen"); view.Realistic(true); require(body.Shown,"and the new one again");
            pos=wasAt; face=wasFace; view.Equip(tool,armed);
        }

        // Everything solid is solid, and anything low enough can be climbed.
        void CheckFooting(Action<bool,string> require)
        {
            var previous=state; state=RanchState.Start(); state.Raze(10,-35,17,17);
            bool wasGod=god; god=false; cooldown=reload=0; const float dt=1f/60;
            void Put(float x,float z) { pos=new(x,0,z); footVelocity=Vector3.zero; breath=FullBreath; puffed=false; }
            void Go(Vector3 way,int frames,int jumpAt=-1,bool run=false) { for(int i=0;i<frames;i++) { if(i==jumpAt) StartJump(); MoveRancher(way,dt,run); } }
            Put(8.98f,4.2f); Go(Vector3.forward,60); require(pos.z<5.3f && feet<.1f,"hay stops a walk, "+pos);
            Go(Vector3.zero,5); StartJump(); Go(Vector3.forward,30); Go(Vector3.zero,40); require(feet>.6f && standing,"jump up on the hay, "+feet+" "+pos);
            Go(Vector3.back,60); require(feet<.05f && standing && view.jump.height<.05f,"step down off the hay, "+feet);
            foreach(var kind in new[]{Obstacle.Stone,Obstacle.Boulder})
            {
                state.At(13,-28).obstacle=kind; float top=0; for(float a=-.5f;a<=.5f;a+=.05f) top=Mathf.Max(top,Rise(new(13+a,0,-28)));
                if(kind==Obstacle.Boulder) { Put(13,-30); Go(Vector3.forward,90); require(pos.z< -28.3f && feet<.45f,"a boulder stops a walk, "+pos+" "+feet); }
                Put(13,-28.95f); float best=0; for(int i=0;i<90;i++) { if(i==1) StartJump(); MoveRancher(Vector3.forward*Mathf.Clamp((-28-pos.z)*3-footVelocity.z*.6f,-1,1),dt,false); if(standing) best=Mathf.Max(best,feet); }
                require(best>.3f && best<=top+.3f,"climb on a "+kind+", "+best+" of "+top);
                state.At(13,-28).obstacle=Obstacle.None;
            }
            state.At(13,-28).obstacle=Obstacle.Oak; Put(13,-29.6f); Go(Vector3.forward,60,10); require(pos.z< -28.3f,"a trunk can't be climbed, "+pos); state.At(13,-28).obstacle=Obstacle.None;
            // Straight at every butte. Nobody ends up inside one. The lowest have ledges to hop up, the rest are cliffs.
            int inside=0,high=0,tried=0;
            foreach(var b in Country.Buttes) for(int side=Array.IndexOf(Country.Buttes,b)%2;side<4;side+=2)
            {
                float a=side*1.571f+.4f; var way=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)); var from=new Vector3(b.x,0,b.z)-way*(b.r*1.5f+2.5f);
                if(!Country.Inside(from.x,from.z) || Country.Blocked(from.x,from.z) || Rise(from)-Country.Ground(from.x,from.z)>.3f) continue;
                Put(from.x,from.z); tried++; for(int i=0;i<200;i++) { if(i%50==20) StartJump(); MoveRancher(way,dt,true); breath=FullBreath; if(standing && Country.Rock(pos.x,pos.z)>feet+StepUp+.03f) inside++; }
                if(feet>Country.Ground(b.x,b.z)+b.h*.8f && b.h>6.5f) high++;
            }
            require(tried>20 && inside==0 && high==0,"buttes are solid, "+tried+" tried, "+inside+" inside, "+high+" on top");
            Put(0,-8); for(int i=0;i<500 && !puffed;i++) { MoveRancher(i/100%2==0?Vector3.back:Vector3.forward,dt,true); }
            require(puffed && breath<1,"running out of breath"); MoveRancher(Vector3.back,dt,true); require(!sprinting,"winded walks");
            Go(Vector3.zero,120); require(!puffed && breath>40,"standing still brings breath back, "+breath); breath=FullBreath;
            god=wasGod; state=previous; Put(0,-8); quarry.Clear();
        }

        void CheckRiding(Action<bool,string> require)
        {
            var previous=state;
            state=RanchState.Start();
            state.Raze(10,-35,17,17);
            state.GrantHorse(0,"Copper");
            var horse=state.horse;
            for(int x=11;x<=25;x++) state.At(x,-26).piece=x==18?Piece.Gate:Piece.Fence;
            void StartAt(float x,float z)
            {
                horse.x=x; horse.z=z; horse.wind=horse.MaxWind; horse.tired=false; Mount();
            }
            cooldown=reload=0;
            void Leap(float dt,int fps,bool mounted)
            {
                if(mounted)
                {
                    // Enter the jump at a gallop, centered on the fence at the apex.
                    StartAt(13,-31.85f); pace=Vector3.forward*13.2f;
                }
                else
                {
                    riding=view.riding=false; pos=new(13,0,-27.8f);
                    footVelocity=Vector3.forward*3.9f;
                }
                StartJump();
                bool cleared=false;
                for(int i=0;i<fps+1;i++)
                {
                    float before=pos.z;
                    MoveRancher(Vector3.forward,dt,mounted);
                    if(i==fps/3) StartJump();
                    // At 10 Hz a galloping horse can cross a whole tile in one frame.
                    if(before<=-26 && pos.z> -26 && view.jump.height>=.94f) cleared=true;
                }
                require(cleared && !Jumping && view.jump.height==0 && pos.z> -25.5f && !Solid(pos),
                    (mounted?"horse":"rancher")+" clears fence and cannot double jump at "+fps+" Hz, "+pos);
            }
            foreach(int fps in new[]{10,30,60,120})
            {
                float dt=1f/fps;
                Leap(dt,fps,false);
                Leap(dt,fps,true);
                StartAt(17.32f,-33);
                for(int i=0;i<fps;i++) MoveRancher(Vector3.forward,dt,true);
                require(pos.z> -24 && Mathf.Abs(pos.x-18)<.45f && !Solid(pos),"ride through offset gate at "+fps+" Hz, "+pos);
                float before=pos.z;
                for(int i=0;i<fps/4;i++) MoveRancher(Vector3.zero,dt,false);
                require(pos.z-before<1 && pace==Vector3.zero,"short gallop stop at "+fps+" Hz");
                StartAt(13,-33);
                for(int i=0;i<fps;i++) MoveRancher(Vector3.forward,dt,true);
                require(pos.z< -26.5f && pos.x==13 && !Solid(pos) && !sprinting,"solid fence stops horse at "+fps+" Hz");
                MoveRancher(Vector3.back,.1f,false);
                require(pos.z< -26.8f,"back away from fence");
                StartAt(18,-33);
                state.At(18,-30).obstacle=Obstacle.Oak;
                for(int i=0;i<fps*.6f;i++) MoveRancher(Vector3.forward,dt,true);
                require(pos.z> -29.4f && !Solid(pos),"steer around a trunk at "+fps+" Hz, "+pos);
                state.At(18,-30).obstacle=Obstacle.None;
            }
            riding=view.riding=false;
            pos=new(13,0,-28); footVelocity=Vector3.zero;
            StartJump();
            for(int i=0;i<60;i++) MoveRancher(i<20?Vector3.forward:Vector3.zero,1f/60,false);
            require(!Jumping && !Solid(pos) && pos.z< -26.5f,"short jump lands safely before fence");
            StartAt(13,-29.6f);
            StartJump();
            for(int i=0;i<11;i++) MoveRancher(Vector3.forward,.1f,true);
            require(!Jumping && Fits(pos) && pos.z< -26.5f,"horse needs a run-up to clear a distant fence");
            riding=view.riding=false; pos=new(13,0,-32);
            StartJump();
            for(int i=0;i<10;i++) MoveRancher(Vector3.zero,.1f,false);
            require(!Jumping && pos==new Vector3(13,0,-32),"standing jump lands in place");
            state.At(13,-28).obstacle=Obstacle.Oak;
            require(Solid(new(13,0,-28),clearance:1.58f) && Solid(new(-4,0,3),clearance:1.58f),"trees and cabin still block jumps");
            state.At(13,-28).obstacle=Obstacle.None;
            StartAt(18,-33); horse.wind=.1f;
            for(int i=0;i<40;i++) MoveRancher(Vector3.forward,1f/60,true);
            require(winded && !sprinting && horse.wind>2,"recover breath without switching gaits every frame");
            StartAt(16,-31); riding=false; pos=new(16,0,-22); Whistle();
            bool crossed=false,clean=true;
            for(int i=0;i<240 && called>0;i++)
            {
                HorseTick(1f/60);
                if(Mathf.Abs(horse.z+26)<.49f) crossed=true;
                if(Solid(HorseAt)) clean=false;
            }
            require(crossed && clean && (HorseAt-pos).magnitude<2,"whistle routes through pasture gate");
            state=previous; winded=false; called=0; riding=false; view.riding=false;
        }

        // Real shots across the country: range, height, cover, clean hits, game and who is off limits.
        void CheckShooting(Action<bool,string> Require)
        {
            Vector3 home=pos,look=face;
            void Rounds() { state.loaded=6; cooldown=reload=trigger=0; }
            Vector3 On(float x) => new(x,0,Country.Road(x));
            Vector3 Place(int i,Vector3 at,int hearts) { at.y=Country.Ground(at.x,at.z); animals[i].position=at; animals[i].rotation=Quaternion.Euler(0,90,0); animals[i].gameObject.SetActive(true); life[i]=hearts; toppled[i]=0; return at; }
            pos=On(100); Rounds();
            var near=Place(0,On(112),2);
            ShootAt(near+Vector3.up*.5f); Require(life[0]==1 && !markKill && anger[0]>0,"a body shot wounds a coyote at 12 paces");
            ShootAt(near+Vector3.up*.5f); Require(life[0]==0 && toppled[0]>0 && markKill,"a second one drops it");
            near=Place(1,On(108),2);
            ShootAt(animals[1].TransformPoint(0,.76f,-.42f)); Require(life[1]==0,"a clean shot to the head drops a coyote");
            near=Place(2,On(108),2);
            ShootAt(near+Vector3.up*1.9f); Require(life[2]==2,"a high shot goes over");
            Topple(.5f); Require(Mathf.Abs(Mathf.DeltaAngle(animals[1].eulerAngles.z,84))<2,"it falls on its side");
            Topple(9); Require(!animals[0].gameObject.activeSelf && animals[2].gameObject.activeSelf,"and is gone after a while");
            Require(state.loaded==2,"every shot uses a round");
            // Rock, over it and into it.
            Country.Growth rock=default;
            foreach(var g in Country.Wild) if(g.kind==Country.Flora.Grey && g.size>1 && Country.RanchDistance(g.x,g.z)>12 && Country.TownDistance(g.x,g.z)>12 &&
                !Hits(new Vector3(g.x-1.6f,Country.Ground(g.x,g.z)+.35f,g.z),out _)) { rock=g; break; }
            var middle=new Vector3(rock.x,Country.Ground(rock.x,rock.z),rock.z);
            float into=Wall(middle+new Vector3(-1.6f,.35f,0),Vector3.right,1.5f,out var stuff);
            Require(into<1.5f && stuff==Country.Stuff.Stone,"a rock stops a bullet");
            Require(!Country.Struck(rock.x,middle.y+rock.size+.3f,rock.z,out _),"and one passes over it");
            // Hunting.
            view.RestoreGame(); Rounds();
            var game=view.Game(0); game.gameObject.SetActive(true); int meat=state.Count(Tool.Meat);
            var stand=On(100)+Vector3.right*9; stand.y=Country.Ground(stand.x,stand.z); game.position=stand;
            ShootAt(game.TransformPoint(0,.94f,-.53f)); Require(!view.GameAlive(0) && state.Count(Tool.Meat)==meat+2,"pronghorn hunted for meat");
            view.RestoreGame(); Require(view.GameAlive(0),"the herd is whole again in the morning");
            // Never the horse, Gus or anyone in town.
            Require(Target(view.Gus.position+new Vector3(-3,1,0),Vector3.right,9,out _,out _)>=Gentle,"Gus is off limits");
            pos=Street(-10,0); Rounds(); sight=Sight.Open; armed=aiming=true; Fire(); Require(state.loaded==6,"no gunfire in town");
            pos=On(100); sight=Sight.Friend; Fire(); Require(state.loaded==6,"no gunfire at friends");
            sight=Sight.Open; shotLine=Vector3.right; spread=gun.steady; Fire(); Require(state.loaded==5 && spread>gun.steady,"recoil opens the crosshair");
            state.loaded=0; state.reserve=Mathf.Max(4,state.reserve); Fire(); Require(filling && state.loaded==0,"an empty revolver starts loading");
            for(int i=0;i<9 && filling;i++) { reload=0; Load(); } Require(state.loaded>=4 && !filling,"reload fills the cylinder");
            filling=true; reload=.32f; PressTrigger();
            Require(!filling && reload==0 && trigger>0,"a shot can interrupt a partial reload");
            trigger=0;
            // The crosshair and the bullet agree, uphill and down, at any distance.
            view.SetFollow(true,pos,Vector3.right); int near_=0;
            for(int step=0;step<24;step++)
            {
                view.Draw(state,pos,face,false,true,1f/60); view.Orbit(0,step<12?-1.6f:2.2f,0);
                Aim(); if(!view.Following || step<4) continue;
                var ray=cam.ScreenPointToRay(new Vector3(Screen.width*.5f,Screen.height*.5f)); var spot=Barrel+shotLine*(mark-Barrel).magnitude;
                Require(Vector3.Cross(ray.direction,spot-ray.origin).magnitude<.05f,"the bullet goes where the crosshair points"); near_++;
            }
            Require(near_>10,"shoulder aim checked");
            var watch=System.Diagnostics.Stopwatch.StartNew(); for(int i=0;i<200;i++) Aim(); Debug.Log("Aiming costs "+(watch.Elapsed.TotalMilliseconds/200).ToString("0.000")+" ms");
            armed=aiming=filling=false; view.Equip(tool,false); view.aimPitch=0; view.SetFollow(false,home,look); pos=home; face=look; Rounds();
        }
    }
}
