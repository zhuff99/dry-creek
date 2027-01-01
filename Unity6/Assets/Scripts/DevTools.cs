using System;
using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        RanchState original;
        bool sandbox => original!=null;
        bool devOpen,wasTitle,god,wealth,freeze,instant,freeBuild;
        bool unlockAll;
        int cashBefore;
        Place returnPlace;
        int returnLot;
        Vector3 returnPos,returnFace,oldBarnEntry,oldBarnFace;
        Vector3? oldWaypoint;
        string devNote="",previousMessage;
        readonly Vector3 marketLane=new(8,0,-17);

        void LoadWorld(RanchState next,Place area,Vector3 at,Vector3 direction,int lot=-1)
        {
            state=next;
            view.World.gameObject.SetActive(false);
            view.Dispose(); pickups.Clear();
            ResetTestPanels();
            CreateWorld();
            visiting=view.visiting=lot;
            Change(area,at,direction);
        }

        void ResetTestPanels()
        {
            livery=false;
            CloseMenus();
            mapOpen=confirmNew=designing=layingPasture=false;
            summaryTime=fade=noticeUntil=0;
            lift=confirmRemove=null; last=null; waypoint=null;
        }

        void EnterDev()
        {
            if(sandbox) { devOpen=true; return; }
            var copy=Decode(JsonUtility.ToJson(state));
            if(copy==null) { Tell("Could not create the test copy."); return; }
            original=state; wasTitle=title; title=false;
            returnPlace=place; returnLot=visiting; returnPos=pos; returnFace=face; previousMessage=saveMessage;
            oldBarnEntry=barnEntry; oldBarnFace=barnFace; oldWaypoint=waypoint;
            if(wasTitle) DemoRanch(); // Picks the switches back up itself.
            else
            {
                LoadWorld(copy,returnPlace,returnPos,returnFace,returnLot);
                devNote="Testing a temporary copy of your current ranch.";
                RecallDev();
            }
            devOpen=true;
        }

        // Only clicks in the panel are remembered, never what a check sets directly.
        (bool,bool,bool,bool,bool,bool,bool,Sky) DevSwitches => (god,wealth,freeBuild,freeze,instant,unlockAll,hudInPictures,state.testSky);
        void KeepDev()
        {
            prefs.dev=new DevChoices { god=god,money=wealth,building=freeBuild,freeze=freeze,instant=instant,unlocked=unlockAll,hud=hudInPictures,weather=state.testSky };
            SavePrefs();
        }

        void RecallDev()
        {
            var d=prefs.dev;
            god=d.god; freeBuild=d.building; freeze=d.freeze; instant=d.instant; unlockAll=d.unlocked; hudInPictures=d.hud;
            cashBefore=state.cash; wealth=d.money;
            state.testSky=d.weather; state.SoakFields();
            if(unlockAll) UnlockEverything();
            if(instant) FinishOrders();
            ApplyDev();
            if(god || wealth || freeBuild || freeze || instant || unlockAll || d.weather!=Sky.Auto) devNote+="    Your last switches are back on.";
        }

        void UnlockEverything() { Unlock(); view.NewDay(state); view.RefreshHouse(); view.Show(place,pos,face); }

        void LeaveDev()
        {
            if(!sandbox) return;
            devOpen=god=wealth=freeze=instant=freeBuild=unlockAll=false;
            LoadWorld(original,returnPlace,returnPos,returnFace,returnLot);
            original=null; title=wasTitle;
            barnEntry=oldBarnEntry; barnFace=oldBarnFace; waypoint=oldWaypoint;
            saveMessage=previousMessage;
            if(!title) Tell("Back on your regular ranch.");
        }

        void Supply(Tool kind,int quantity)
        {
            int n=Math.Min(state.Room(kind),quantity-state.Count(kind));
            if(n>0) state.Add(kind,n);
            if(state.Count(kind)<quantity) devNote="Backpack full. Store items in the chest, then retry.";
        }

        void Unlock()
        {
            foreach(var tool in new[]{Tool.Hoe,Tool.Water,Tool.Axe,Tool.Pick,Tool.Hammer,Tool.Scythe,Tool.Saw,Tool.Rod}) Supply(tool,1);
            state.BestTools(); state.well=state.expanded=true; state.repairs=state.mending=false;
            state.damage=0;
            foreach(var p in state.plots) p.broken=0;
            state.energy=state.limit=100; state.water=RanchState.Capacity;
            Supply(Tool.Bench,3); Supply(Tool.Arbor,3);
            if(!state.horse.owned) state.GrantHorse(0,Horse.Names[0]);
        }

        void Stock(bool materials)
        {
            if(materials)
            {
                foreach(var t in new[]{Tool.Wood,Tool.Stone,Tool.Fiber,Tool.Rounds}) Supply(t,99);
                state.hay=Math.Max(100,state.hay); state.water=20;
            }
            else foreach(var t in new[]{Tool.Corn,Tool.Beans,Tool.HaySeed,Tool.Ear,Tool.Pintos,Tool.Meat,Tool.Milk,Tool.Egg,Tool.Cheese,Tool.Meal,Tool.Butter}) Supply(t,20);
        }

        void DemoRanch()
        {
            var sample=RanchState.Start();
            sample.cash=2500; sample.wood=99; sample.stone=99; sample.fiber=60;
            sample.minutes=570;
            foreach(var p in sample.plots)
                if(p.x==1 && p.z==-8) { sample.Raze(1,-25,18,18); break; }
            void Put(Piece k,int x,int z,int rotation=0,int paint=0)
            {
                if(!sample.PlacePiece(k,x,z,rotation,paint)) throw new InvalidOperationException("Demo layout "+k+" at "+x+","+z);
            }
            Put(Piece.Barn,2,-12); Put(Piece.Pasture,8,-13);
            Put(Piece.Dairy,2,-16); Put(Piece.Mill,6,-16); Put(Piece.Cannery,10,-16);
            sample.wood=99;
            Put(Piece.Smokehouse,14,-16); Put(Piece.Workshop,15,-12);
            Put(Piece.Silo,15,-9); Put(Piece.Trough,5,-13);
            for(int i=1;i<=17;i++) Put(Piece.Gravel,i,-14);
            for(int i=2;i<12;i++) Put(Piece.Boards,i,-18);
            foreach(int i in new[]{1,5,9,13,17})
            {
                Put(Piece.Lantern,i,-15); Put(Piece.Flowers,i,-16,0,1+i%4);
            }
            for(int i=0;i<5;i++)
            {
                var a=sample.BuyAnimal(i<2);
                a.caredDays=i==1?1:4; a.ready=a.Adult?2:0;
            }
            Put(Piece.Hitch,13,-18);
            sample.GrantHorse(0,Horse.Names[0]);
            sample.ToggleGrazing(); sample.FillTrough(sample.At(5,-13));
            sample.Add(Tool.Bench,1); sample.Add(Tool.Arbor,1);
            Put(Piece.Bench,2,-13); Put(Piece.Arbor,7,-13);
            sample.Add(Tool.Milk,4); sample.Add(Tool.Ear,4);
            sample.StartOrder(sample.At(2,-16),Tool.Cheese,1);
            sample.StartOrder(sample.At(6,-16),Tool.Meal,1);
            sample.At(6,-16).finish=sample.Now;
            sample.expanded=sample.well=true;
            sample.selected=0;
            LoadWorld(sample,Place.Ranch,marketLane,Vector3.back);
            devNote="Demo ranch loaded. The mill has a finished order. Press F2 to play.";
            Unlock(); Stock(true); Stock(false);
            RecallDev();
            view.Equip(tool,false);
        }

        void FinishOrders()
        {
            foreach(var p in state.plots) if(p.output!=Tool.None) p.finish=state.Now;
            if(state.cellar.output!=Tool.None) state.cellar.finish=state.Now;
        }

        void ApplyDev()
        {
            if(god)
            {
                state.health=10; state.energy=state.limit=100; state.hunger=state.thirst=0;
                state.loaded=6; state.water=20; reload=0;
                state.horse.wind=100; state.horse.tired=false;
            }
            if(wealth) state.cash=999999;
            if(instant && station!=null && station.output!=Tool.None) station.finish=state.Now;
            state.freedom=freeBuild;
        }

        void DevAdvance(int minutes)
        {
            float until=state.minutes+minutes;
            if(until>=1560)
            {
                state.AdvanceMinutes(1560-state.minutes);
                state.Dawn(false);
                until=Mathf.Max(360,until-1440);
                ResetAnimals(); view.NewDay(state);
                Change(Place.Cabin,Bedside,Vector3.back);
            }
            state.AdvanceMinutes(until-state.minutes);
            devNote=state.Season+"   "+state.SeasonDay+"   /   Day "+state.day+"   /   "+Clock();
            view.Draw(state,pos,face,false,false,0);
        }

        int devStop;
        void DevPanel()
        {
            var switches=DevSwitches;
            DevControls();
            if(sandbox && !switches.Equals(DevSwitches)) KeepDev();
        }

        void DevControls()
        {
            float x=Width/2-452,y=Height/2-333;
            Fill(new Rect(0,0,Width,Height),new Color(.05f,.03f,.02f,.53f));
            Frame(x,y,904,666);
            Text(x+27,y+16,440,"Developer tools",29,Gold,true);
            Text(x+428,y+22,448,state.Season+"  "+state.SeasonDay+"     /     Day "+state.day+"     /     "+Clock()+"     /     $"+state.cash,17,Ivory,false,TextAnchor.MiddleRight);
            Text(x+27,y+63,862,"TEST RANCH     •     Saving is off. Leaving test mode discards all changes made here.",16,Ocean,true);
            bool Key(int col,int row,string text,string suffix="") =>
                Button(new(x+26+col*286,y+112+row*54,277,45),text,suffix);
            string Flag(bool on) => on?"ON":"OFF";
            if(Key(0,0,"God mode",Flag(god))) god=!god;
            if(Key(1,0,"Infinite money",Flag(wealth)))
            {
                if(!wealth) cashBefore=state.cash;
                else state.cash=cashBefore;
                wealth=!wealth;
            }
            if(Key(2,0,"Unlimited building",Flag(freeBuild)))
            {
                freeBuild=!freeBuild;
                devNote=freeBuild?"Build for free with B. Reclaim clears items without a refund.":"Regular material costs restored.";
            }
            if(Key(0,1,"Freeze clock",Flag(freeze))) freeze=!freeze;
            if(Key(1,1,"Instant production",Flag(instant))) { instant=!instant; if(instant) FinishOrders(); }
            if(Key(2,1,"Unlock all upgrades",Flag(unlockAll)))
            {
                unlockAll=!unlockAll;
                devNote=unlockAll?"Tools, a horse, furniture kits, well, farmhouse and cellar unlocked. All plans available.":"Upgrades will be your own the next time you open test mode.";
                if(unlockAll) UnlockEverything();
            }
            if(Key(0,2,"Advance 1 hour","+1 h")) DevAdvance(60);
            if(Key(1,2,"Advance 6 hours","+6 h")) DevAdvance(360);
            if(Key(2,2,"Next morning","6 AM")) DevAdvance(1800-(int)state.minutes);
            if(Key(0,3,"Next season","›"))
            {
                for(int n=8-state.SeasonDay;n>0;n--) DevAdvance(1800-(int)state.minutes);
            }
            if(Key(1,3,"Finish all orders","›")) { FinishOrders(); devNote="All orders are ready to collect."; }
            if(Key(2,3,"Grow all crops","›"))
            {
                foreach(var p in state.plots) if(p.plant!=Plant.None) { p.growth=p.Days; p.dry=0; view.Refresh(p); }
                devNote="All planted crops are ripe.";
            }
            if(Key(0,4,"Materials, hay & ammo","+")) { devNote="Supplies restocked."; Stock(true); }
            if(Key(1,4,"Seeds & ingredients","+")) { devNote="Seeds and ingredients restocked."; Stock(false); }
            if(Key(2,4,"Fill barn & mature herd","›"))
            {
                if(state.Barn==null) devNote="Build a barn first, or load the demo ranch.";
                else
                {
                    int balance=state.cash; state.cash=10000;
                    for(int i=0;i<6;i++)
                    {
                        var a=state.InPen(i)??state.BuyAnimal(i<3,i);
                        a.caredDays=5; a.fed=a.watered=a.petted=true; a.condition=a.affection=5; a.ready+=2;
                    }
                    state.cash=balance; devNote="Herd mature, fed, watered and ready to gather.";
                }
            }
            if(Key(0,5,"Clear nearby debris","9 × 9"))
            {
                if(place!=Place.Ranch) devNote="Go outside on the ranch first.";
                else
                {
                    foreach(var p in state.plots)
                        if(Mathf.Abs(p.x-pos.x)<=4.5f && Mathf.Abs(p.z-pos.z)<=4.5f && p.obstacle!=Obstacle.None)
                        { p.hits=0; p.obstacle=Obstacle.None; view.Refresh(p); }
                    state.FindPastures(); devNote="Nearby debris cleared. Crops and structures preserved.";
                }
            }
            if(Button(new(x+312,y+382,136,45),"Teleport","›")) { OpenJump(); return; }
            if(Button(new(x+453,y+382,136,45),"Next place","›"))
            {
                // Steps through town and every place in the country.
                int n=devStop++%(Country.Sites.Length+1);
                var to=n==0?Street(-17,-.6f):SiteSpot(n-1)+Vector3.back*(n-1==Country.Bridge?0:1.2f);
                for(int i=0;i<8 && Solid(to);i++) to.z-=.6f;
                Change(Place.Ranch,to,Vector3.forward); devNote=n==0?"Main Street.":Country.Sites[n-1].name+".";
            }
            if(Key(2,5,"Reset to demo ranch","›")) DemoRanch();
            WeatherControls(x+26,y+437);
            PictureControls(x+26,y+491);
            Center(y+544,devNote,15,Gold);
            if(Button(new(x+26,y+590,418,49),wasTitle?"Discard test and return to title":"Discard test and resume ranch","›")) { LeaveDev(); return; }
            if(Button(new(x+457,y+590,417,49),"Play test ranch","F2")) { devOpen=false; view.Equip(tool,false); view.Draw(state,pos,face,false,false,0); }
        }
    }
}
