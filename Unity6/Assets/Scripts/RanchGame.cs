using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DryCreek
{
    [RequireComponent(typeof(Camera))]
    public partial class RanchGame : MonoBehaviour
    {
        RanchState state, imported;
        bool legacySlot;
        static string Slot(bool godot,int version) => Path.Combine(Application.persistentDataPath,
            (godot?"frontier-godot-v":"frontier-v")+version+".json");
        string ImportedFile => Slot(true,7);
        RanchView view;
        Camera cam;
        AudioSource sound;
        Tool tool => state.bag[state.selected].item;
        Place place;
        bool backpack, selling, building, storing;
        float fade, summaryTime;
        string[] summary;
        bool Panel => backpack || shopping || building || ledger || station!=null || journal || forecastOpen || dining || cooking || Talking;
        bool Shift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        Vector3 pos, face = Vector3.back;
        bool armed, aiming, shopping, attacked;
        float cooldown, reload, grace, noticeUntil;
        string prompt="", notice="", target="";
        Plot last;
        readonly Vector3 cabin = new(-4.6f,0,1.06f), crate = new(-2.2f,0,1.72f),
            well = new(3.45f,0,2.23f), wagon = new(10.4f,0,2.83f);
        bool capture, title, confirmNew, hasSave;
        string saveMessage="";
        int captureFrame;
        string SaveFile => Slot(legacySlot,7);

        // Early Frontier builds wrote v7 data under v6 names. Read both, but never write to Foundry's slots.
        static IEnumerable<string> MorningFiles(bool godot,string oldest)
        {
            for(int v=7;v>=1;v--)
            {
                string path=v==1?oldest:Slot(godot,v);
                yield return path;
                yield return path+".bak";
            }
        }

        void Awake()
        {
            capture = Array.IndexOf(Environment.GetCommandLineArgs(),"-homeCheck")>=0;
            RanchView.Unpack();
            state = capture ? RanchState.Start() : LoadState();
            // Checks run without a sound.
            if(capture) AudioListener.pause=true;
            if(!capture) imported=LoadImported();
            state.SoakFields();
            imported?.SoakFields();
            cam=GetComponent<Camera>();
            sound=gameObject.AddComponent<AudioSource>();
            sound.playOnAwake=false;
            gun=Revolver.Read(); RanchView.LoadGuns();
            LoadPrefs();
            InitHud();
            InitAudio();
            InitHorse(); InitTown();
            title=!capture;
            CreateWorld();
        }

        void CreateWorld()
        {
            riding=livery=false;
            view=new RanchView(cam,state); view.Realistic(prefs.realistic);
            InitAnimals();
            Change(Place.Ranch,Vector3.zero,Vector3.back);
        }

        void StartDay(bool resume,bool fromGodot=false)
        {
            title=confirmNew=false;
            legacySlot=fromGodot;
            if(fromGodot || !resume && hasSave)
            {
                view.Dispose();
                pickups.Clear();
                state=fromGodot?imported:RanchState.Start();
                CreateWorld();
            }
            if(resume) Change(Place.Cabin,Bedside,Vector3.back);
            else Change(Place.Ranch,Vector3.zero,Vector3.back);
            Tell(resume?"E at the steps to go outside    /    Shift to sprint    /    M for ranch map":
                "B   Construction    /    H   Field guide    /    F2   Dev tools",6);
            Play("Accept4");
        }

        void OnDestroy()
        {
            if(rainLoop) Destroy(rainLoop.clip);
            if(windLoop) Destroy(windLoop.clip);
            if(thunder) Destroy(thunder); foreach(var c in heard.Values) if(c) Destroy(c);
            view?.Dispose();
            DisposeHud();
            if(chart) Destroy(chart);
            if(wideChart) Destroy(wideChart);
        }

        RanchState LoadImported()
        {
            string source=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Godot","app_userdata","Dry Creek","ranch.json");
            foreach(string path in MorningFiles(true,source))
            {
                if(!File.Exists(path)) continue;
                try
                {
                    string text=File.ReadAllText(path);
                    var game=path.StartsWith(source)?GodotRanch.Read(text):Decode(text);
                    if(game==null) continue;
                    Debug.Log("Separate Godot ranch ready, day "+game.day+" ("+Path.GetFileName(path)+")");
                    return game;
                }
                catch(Exception ex) { Debug.LogWarning("Cannot import "+Path.GetFileName(path)+" / "+ex.Message); }
            }
            return null;
        }

        RanchState LoadState()
        {
            var legacy=Slot(false,1);
            bool found=false;
            foreach(var path in MorningFiles(false,legacy))
            {
                if(!File.Exists(path)) continue;
                found=true;
                try
                {
                    var loaded=Decode(File.ReadAllText(path));
                    if(loaded==null) continue;
                    hasSave=true;
                    Debug.Log("Ranch ready for Continue, day "+loaded.day+" ("+Path.GetFileName(path)+")");
                    if(path.StartsWith(legacy)) saveMessage="The original Unity save will stay intact.";
                    else if(path.EndsWith(".bak")) saveMessage="Recovered the previous morning.";
                    return loaded;
                }
                catch(Exception error) { Debug.LogWarning(error.Message); }
            }
            if(found) saveMessage="Could not read the saved ranch.";
            return RanchState.Start();
        }

        static RanchState Decode(string json)
        {
            var s=JsonUtility.FromJson<RanchState>(json);
            if(s==null || s.plots==null || s.plots.Count==0 || s.day<1 || s.version<1 || s.version>8 || s.hay<0) return null;
            if(s.version==1) s.ImportBag(JsonUtility.FromJson<LegacyInventory>(json));
            if(s.bag?.Length!=27 || s.selected<0 || s.selected>=9) return null;
            foreach(var array in new[]{s.bag,s.chest??Array.Empty<Stack>()})
            foreach(var stack in array)
                if(stack.item<Tool.None || (int)stack.item>=RanchState.Names.Length || stack.count<0 || stack.count>RanchState.Max(stack.item)) return null;
            s.drops??=new();
            if(s.chest==null || s.chest.Length==0) s.chest=new Stack[18];
            if(s.chest.Length!=18) return null;
            if(s.plan<Piece.Fence || s.plan>Piece.Barn || s.plan==Piece.Foundation) s.plan=Piece.Fence;
            foreach(var p in s.plots)
                if(p==null || p.obstacle<Obstacle.None || (int)p.obstacle>=Growth.Count || p.piece<Piece.None || p.piece>Piece.Arbor || p.plant<Plant.None || p.plant>Plant.Hay || s.At(p.x,p.z)!=p) return null;
            foreach(var d in s.drops)
                if(d==null || d.stack.item<=Tool.None || (int)d.stack.item>=RanchState.Names.Length || d.stack.count<1 ||
                   d.stack.count>RanchState.Max(d.stack.item)) return null;
            s.TidyClothes();
            bool older=s.version<7; s.Resettle();
            if(!s.ValidNeeds || !s.ValidBarn() || !s.ValidConstruction() || !s.ValidHorse() || !s.ValidTools() || !s.ValidLoot() || !s.ValidTown()) return null;
            if(!older) s.Root();
            s.FindPastures();
            // Main Street has grown since older saves. Anything left where a building now stands is set down beside it.
            if(s.horse.area==Place.Ranch && Country.TownDistance(s.horse.x,s.horse.z)<=0) (s.horse.x,s.horse.z)=Country.Open(s.horse.x,s.horse.z);
            foreach(var d in s.drops) if(d.area==Place.Ranch && Country.TownDistance(d.x,d.z)<=0) (d.x,d.z)=Country.Open(d.x,d.z);
            return s;
        }

        [Serializable] sealed class Edition { public int version=0; }
        bool Save()
        {
            if(sandbox) return false;
            if(capture) return true;
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(SaveFile+".new",JsonUtility.ToJson(state));
                if(Decode(File.ReadAllText(SaveFile+".new"))==null) throw new InvalidDataException("Save validation failed");
                if(File.Exists(SaveFile))
                {
                    bool valid; string last=File.ReadAllText(SaveFile);
                    try
                    {
                        valid=Decode(last)!=null;
                        // The first save on the bigger map puts the old one away for good, in case it is ever wanted.
                        if(valid && JsonUtility.FromJson<Edition>(last).version<8 && !File.Exists(SaveFile+".old-map")) File.WriteAllText(SaveFile+".old-map",last);
                    }
                    catch(ArgumentException) { valid=false; }
                    File.Replace(SaveFile+".new",SaveFile,valid?SaveFile+".bak":null);
                }
                else File.Move(SaveFile+".new",SaveFile);
                return true;
            }
            catch(Exception error) { Debug.LogException(error); Tell("Save failed. Check the player log.",10); return false; }
        }

        void Tell(string text,float seconds=2.5f) { notice=text; noticeUntil=Time.time+seconds; }
        void Play(string clip)
        {
            if(capture) return;
            var fx=Resources.Load<AudioClip>("Sounds/"+clip);
            if(fx) sound.PlayOneShot(fx,.39f);
        }

        void Dawn(bool faint=false)
        {
            riding=false;
            summary=state.Dawn(faint).Split(new[]{"   |   "},StringSplitOptions.None);
            summaryTime=capture?0:3.6f;
            noticeUntil=0;
            ResetAnimals();
            view.NewDay(state);
            Change(Place.Cabin,Bedside,Vector3.back);
            saveMessage=sandbox?"Test ranch    /    Saving off":Save()?"Saved":"Save failed";
            Play(faint?"Hit2":"Success4");
            WakeAudio();
        }

        void Select(int next)
        {
            layingPasture=false;
            state.selected=next;
            armed=aiming=false;
            last=null;
            view.Equip(tool,false);
            Play("Move1");
        }

        void ClosePanels()
        {
            mealUntil=0; CloseTalk();
            cooking=dining=forecastOpen=journal=shopping=backpack=building=selling=storing=ledger=false;
            salePen=-1; naming=null; station=null;
            drag=dragWorn=dragLoot=-1; loot=null; turning=false; trying=Tool.None;
            view.Selection(null);
        }

        void Update()
        {
            if(!pictured) PictureItems(); else PictureClothes();
            if(capture) { CaptureCheck(); return; }
            float dt=Mathf.Min(.1f,Time.deltaTime);
            AudioTick(dt);
            if(sandbox) ApplyDev();
            if(Input.GetKeyDown(KeyCode.F9)) Snapshot();
            if(Input.GetKeyDown(KeyCode.F2) && naming==null && summaryTime<=0)
            {
                if(designing) EndBuild();
                if(livery) LeaveLivery();
                if(devOpen) { devOpen=false; view.Equip(tool,false); view.Draw(state,pos,face,false,false,0); }
                else { ClosePanels(); CloseMenus(); mapOpen=false; EnterDev(); }
                return;
            }
            if(devOpen)
            {
                if(Input.GetKeyDown(KeyCode.Escape)) { devOpen=false; view.Equip(tool,false); view.Draw(state,pos,face,false,false,0); }
                return;
            }
            if(title)
            {
                if(confirmNew && Input.GetKeyDown(KeyCode.Escape)) { confirmNew=false; return; }
                if(MenuKeys() || paused) { GuideKeys(); return; }
                if(Input.GetKeyDown(KeyCode.Return) && !confirmNew) StartDay(hasSave);
                else view.Draw(state,pos,face,false,false,dt);
                return;
            }
            if(summaryTime>0)
            {
                summaryTime-=dt;
                if(Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0)) summaryTime=0;
                return;
            }
            fade-=dt;
            if(fade>0) return;
            if(naming!=null)
            {
                if(Input.GetKeyDown(KeyCode.Escape)) naming=null;
                else if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) SaveName();
                return;
            }
            if(livery) { LiveryTick(dt); return; }
            if(designing) { DesignTick(dt); return; }
            if(cooking)
            {
                if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.K)) ClosePanels();
                return;
            }
            if(!paused && !mapOpen && !Panel && place==Place.Cabin && Input.GetKeyDown(KeyCode.K)) { OpenKitchen(); return; }
            if(dining)
            {
                if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.N)) ClosePanels();
                return;
            }
            if(!paused && !mapOpen && !Panel && AtEatery && Input.GetKeyDown(KeyCode.N)) { OpenDining(); return; }
            if(forecastOpen)
            {
                if(Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)) ClosePanels();
                return;
            }
            if(!paused && !mapOpen && !Panel && Input.GetKeyDown(KeyCode.V)) { OpenForecast(); return; }
            if(journal)
            {
                if(Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)) ClosePanels();
                return;
            }
            if(!paused && !mapOpen && !Panel && Input.GetKeyDown(KeyCode.J)) { OpenJournal(); return; }
            if(!paused && !mapOpen && !Panel && OnRanch && Input.GetKeyDown(KeyCode.B))
            {
                if(Jumping) return;
                if(riding) Tell("Dismount to build."); else BeginBuild();
                return;
            }
            if(Talking && !paused && !mapOpen && TalkKeys()) return;
            if(station!=null)
            {
                if(Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab)) ClosePanels();
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.H))
            {
                if(layingPasture && !Panel && !mapOpen && !paused) layingPasture=false;
                else if(mapOpen) mapOpen=false; else if(Panel) ClosePanels(); else MenuKeys();
                view.Selection(null);
                return;
            }
            if(Input.GetKeyDown(KeyCode.M) && (place==Place.Ranch || place==Place.Cabin))
            {
                OpenMap(); return;
            }
            if(mapOpen && Input.GetKeyDown(KeyCode.Tab)) { TurnMap(); return; }
            if(guideOpen) GuideKeys();
            if(paused || mapOpen) return;
#if UNITY_EDITOR
            if(Input.GetKeyDown(KeyCode.F3)) tuning=!tuning;
#endif
            if(place==Place.Barn && (ledger || !Panel) && BarnKeys()) return;
            if(Input.GetKeyDown(KeyCode.Tab))
            {
                bool open=!backpack;
                ClosePanels(); backpack=open;
                Play("Menu8"); return;
            }
            if(loot!=null && Input.GetKeyDown(KeyCode.E)) { LootAll(); return; }
            if(Panel && Input.GetKeyDown(KeyCode.E)) { ClosePanels(); return; }
            cooldown-=dt; grace-=dt; reload-=dt;
            float old=state.minutes;
            Pass(dt,Input.GetKey(KeyCode.T));
            if(state.minutes>=1560 || state.health<=0) { if(state.health<=0) WakeAtDoctor(); else Dawn(true); return; }
            if(old<RanchState.Dusk && state.minutes>=RanchState.Dusk && state.turnout && !state.Winter)
                Tell("Dusk    /    The herd is back in the barn.",4);
            if(old<1440 && state.minutes>=1440 || old<1500 && state.minutes>=1500) Tell("Get home to bed before 2 AM.",5);
            if(shopping && TradeOver) { ClosePanels(); Tell("Closed for the day."); }
            if(!Panel)
            {
                for(int i=0;i<9;i++) if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) Select(i);
                if(!Rooms.Inside(place) && Input.GetKeyDown(KeyCode.Q))
                {
                    if(!armed && !state.Armed) { Tell(state.GunError); Play("Cancel2"); }
                    else { armed=!armed; view.Equip(tool,armed); Play("Whoosh"); }
                }
                if(!Rooms.Inside(place) && Input.GetKeyDown(KeyCode.Z)) Whistle();
                if(!riding && Input.GetKeyDown(KeyCode.LeftControl)) { prefs.walk=!prefs.walk; SavePrefs(); Tell(prefs.walk?"Walking    /    Ctrl to jog":"Jogging    /    Ctrl to walk",1.8f); }
                if(!Jumping && OnRanch && !riding && !armed && tool==Tool.Saw && Input.GetMouseButtonDown(1))
                { layingPasture=false; building=true; planTab=state.plan==Piece.Barn?3:state.plan==Piece.Shed?2:state.plan==Piece.Lantern?1:0; view.Selection(null); }
            }
            aiming=Outdoors && !Panel && !Jumping && armed && Input.GetMouseButton(1);
            if(!aiming) trigger=0;
            if(!armed || Panel) filling=false;
            if(Input.GetKeyDown(KeyCode.Space)) StartJump();
            bool orbit=CameraInput();

            Vector3 move=TravelInput(Input.GetAxisRaw("Vertical"),Input.GetAxisRaw("Horizontal"));
            Vector3 before=pos;
            MoveRancher(move,dt,Shift && (aiming || !Input.GetMouseButton(0)) && !Panel);
            if(waypoint.HasValue && Outdoors && (pos-waypoint.Value).sqrMagnitude<(OnRanch?2.25f:12)) waypoint=null;
            if(move.sqrMagnitude>.01f && !aiming && (armed || cooldown<=0))
            {
                var travel=pos-before;
                face=travel.sqrMagnitude<.000001f || !riding && Vector3.Dot(travel,move)<0?move.normalized:travel.normalized;
            }

            Burrow(); if(view.Following) view.Track(pos,aiming,sprinting,dt);
            Vector3 aim=PointAt(cam.ScreenPointToRay(Pointer),LookMode);
            bool overHud=PointerOnHud() || orbit;
            target=""; toolMark=Mark.Idle; sighted=null;
            HoldTalk();
            if(Outdoors || place==Place.Indoors) Stroll();
            if(Outdoors) Discover();
            TownSounds(dt); AnvilTick(dt);
            if(!Jumping && !Panel && Interact(Input.GetKeyDown(KeyCode.E))) return;
            if(Outdoors)
            {
                bool rodding=Angle(!overHud && !Panel,dt);
                if(!Panel && !Jumping)
                {
                    if(rodding || Mining(!overHud)) {}
                    else if(armed) Gun(overHud,dt,(pos-before).sqrMagnitude>.09f*dt*dt);
                    else if(riding || !OnRanch) view.Selection(null);
                    else if(layingPasture || !PastureInput(overHud)) Farm(aim,overHud);
                    else { view.Selection(null); if(target!="") toolMark=Mark.Ready; }
                }
                Wildlife(dt);
            }
            if(shopping && LeftCounter || loot!=null && (pos-lootAt).sqrMagnitude>7.5f || storing && ((pos-storagePoint).sqrMagnitude>6.25f || place==Place.Ranch && storageAnchor?.piece!=Piece.Shed)) ClosePanels();
            Parcels(); HorseTick(dt); Unpack(dt); Treasure(); Gangs(dt); Haunt(dt);
            view.Draw(state,pos,face,(pos-before).sqrMagnitude>.000001f,aiming,dt,running:sprinting);
            Mirror();
        }

        const float JogPace=3.8f,StrollPace=1.5f;
        bool sprinting;
        Vector3 footVelocity;
        void MoveRancher(Vector3 move,float dt,bool fast)
        {
            view.braced=aiming && fast && !riding && !puffed && standing && !filling && reload<=0 &&
                move.sqrMagnitude<.01f && footVelocity.sqrMagnitude<.09f;
            if(riding) { Ride(move,dt,fast); Breathe(false,true,dt); footAt=new(9999,0,0); return; }
            bool careful=aiming || armed && reload>0;
            bool inside=Rooms.Inside(place);
            sprinting=fast && !careful && !inside && !puffed && move.sqrMagnitude>.01f;
            // Moved by something other than walking.
            if(!inside && (footAt-pos).sqrMagnitude>1e-6f) Alight();
            // A slow jog is the usual pace. Rooms and empty lungs slow it to a walk, and Ctrl to a stroll.
            // A walking jump springs forward, so it still carries over a fence.
            float stroll=prefs.walk?StrollPace:inside?2.4f:puffed?3.4f:JogPace;
            float speed=(sprinting?6.5f:careful?3.9f*gun.walk:Jumping?Mathf.Max(4.54f,stroll):stroll)*Wading*(inside?1:Uphill(move));
            // Accelerate the actual motion vector, not just its length. Integrate in
            // short steps so a reversal, a diagonal slide and a stop feel alike at low FPS.
            Vector3 goal=move*speed;
            bool brake=goal.sqrMagnitude<.0001f;
            Vector3 start=pos;
            for(float time=dt;time>0;time-=.0125f)
            {
                float step=Mathf.Min(time,.0125f);
                if(!inside) FootStep(step);
                bool reverse=Vector3.Dot(footVelocity,goal)<0;
                // Commit to a turn faster than a start. Keep the last few
                // inches of a stop for the planted foot to catch the weight.
                float rate=view.jump.airborne?(brake?6:15):brake?38:reverse?56:
                    careful?44:sprinting?34:Mathf.Abs(Vector3.Cross(footVelocity,move).y)>1?44:27;
                footVelocity=Vector3.MoveTowards(footVelocity,goal,step*rate);
                if(footVelocity.sqrMagnitude<.0001f && brake) continue;
                Vector3 delta=footVelocity*step;
                bool Free(Vector3 at) => inside?!Solid(at) && !Bumps(at):Passable(at);
                if(Free(pos+Vector3.right*delta.x)) pos.x+=delta.x;
                else footVelocity.x=0;
                if(Free(pos+Vector3.forward*delta.z)) pos.z+=delta.z;
                else footVelocity.z=0;
            }
            bool moving=(pos-start).sqrMagnitude>.09f*dt*dt;
            sprinting&=moving;
            Breathe(sprinting || view.braced,moving,dt);
            if(puffed) view.braced=false;
            if(inside) return;
            footAt=pos;
            // Ease the body over steps while it is on its feet, but never let it lag in the air.
            float above=feet-Country.Ground(pos.x,pos.z);
            perch=standing?Mathf.Lerp(perch,above,1-Mathf.Exp(-dt*24)):above; if(Mathf.Abs(perch-above)<.002f) perch=above;
            view.jump.height=perch;
        }

        bool Solid(Vector3 at,bool animal=false,bool ignorePieces=false,float clearance=0)
        {
            float x=at.x,z=at.z;
            if(Rooms.Inside(place)) return Rooms.Blocked(place,x,z);
            if(Country.Blocked(x,z,clearance) || TrainAt(at) || (animal || riding) && Lode.Within(x,z)) return true;
            if(!Country.Ranch(x,z)) return false;
            if(RanchLand.Shore(x,z)<1.04f) return true;
            if(x> -7.24f && x< -1.96f && z>1.04f && z<6.45f) return true;
            if(Mathf.Abs(x+1)<.94f && Mathf.Abs(z-6.48f)<.73f ||
                Mathf.Abs(x-9)<1.49f && Mathf.Abs(z-5.84f)<.73f ||
                Mathf.Abs(x+11.82f)<2.12f && Mathf.Abs(z-5.02f)<.34f ||
                Mathf.Abs(x-13.42f)<.33f && Mathf.Abs(z-1.34f)<.33f ||
                Mathf.Abs(x+1.21f)<.33f && Mathf.Abs(z-4.92f)<.33f) return true;
            if(Mathf.Abs(x+9.74f)<1.96f && Mathf.Abs(z-2.1f)<.38f) return true;
            if(Mathf.Abs(x-10.4f)<1.83f && Mathf.Abs(z-2.83f)<1.18f) return true;
            if(Mathf.Abs(x-6)<1.05f && Mathf.Abs(z-4.5f)<1.08f) return true;
            if((at-well).sqrMagnitude<1.17f || (at-crate).sqrMagnitude<.84f) return true;
            if(clearance<.94f)
            {
                if(Mathf.Abs(x-RanchState.RailX)<.98f && Mathf.Abs(z-RanchState.RailZ)<.2f) return true;
                if(Mathf.Abs(z+6.3f)<.23f && Mathf.Abs(x)>.75f && Mathf.Abs(x)<7.22f) return true;
                if(Mathf.Abs(Mathf.Abs(x)-6.2f)<.24f && z< -2.54f && z> -6.45f) return true;
                if(Mathf.Abs(z-7.4f)<.26f && Mathf.Abs(x)>1.75f && Mathf.Abs(x)<10.25f) return true;
            }
            Plot p=state.At(Mathf.RoundToInt(x),Mathf.RoundToInt(z));
            // Giants are too wide to squeeze past on the next tile.
            var giant=state.Giant(p);
            if(giant!=null && (at-RanchView.Spot(giant)).sqrMagnitude<(giant.obstacle==Obstacle.Outcrop?1.7f:.95f)) return true;
            if(clearance>=.94f && p?.piece==Piece.Fence) return false;
            if(p!=null && p.piece==Piece.None && Growth.Of(p.obstacle).solid && !Growth.Of(p.obstacle).giant)
            {
                if(clearance>=.7f && p.obstacle is Obstacle.Stone or Obstacle.Stump or Obstacle.Slab) return false;
                float radius=p.obstacle switch {
                    Obstacle.Aspen or Obstacle.Snag=>.32f,
                    Obstacle.Stone or Obstacle.Oak or Obstacle.Pine or Obstacle.Stump=>.39f,
                    _=>.5f };
                return (at-RanchView.Spot(p)).sqrMagnitude<radius*radius;
            }
            return p!=null && (Growth.Of(p.obstacle).solid ||
                !Plans.Walkable(p.piece) && (animal || p.piece!=Piece.Gate) &&
                (!ignorePieces || state.Anchor(p)?.piece is Piece.Barn or Piece.Silo or Piece.Trough ||
                 Plans.Processor(state.Anchor(p)?.piece??Piece.None)));
        }

        // What the crosshair is resting on, and whether the tool in hand can work it from here.
        enum Mark { Idle, Ready, Far, Wrong }
        Mark toolMark;
        Plot sighted;
        void Farm(Vector3 aim,bool overHud)
        {
            toolMark=Mark.Idle; sighted=null;
            view.Selection(null);
            if(overHud || drag>=0) return;
            int ax=Mathf.RoundToInt(aim.x),az=Mathf.RoundToInt(aim.z);
            Plot p=state.At(ax,az);
            if(layingPasture && tool==Tool.Saw)
            {
                SitePasture(ax,az,Input.GetMouseButtonDown(0)); return;
            }
            if(tool==Tool.Saw && state.plan==Piece.Barn && (p==null || p.piece==Piece.None) && !Input.GetKeyDown(KeyCode.X))
            {
                SiteBarn(ax,az,Input.GetMouseButtonDown(0));
                return;
            }
            // A tall crop projects over the soil behind it at low camera angles.
            Ray ray=cam.ScreenPointToRay(Pointer); bool centered=LookMode; int around=centered?5:3;
            float first=float.PositiveInfinity;
            int cx=Mathf.RoundToInt(pos.x),cz=Mathf.RoundToInt(pos.z);
            for(int x=cx-around;x<=cx+around;x++)
            for(int z=cz-around;z<=cz+around;z++)
            {
                var candidate=state.At(x,z);
                if(candidate==null) continue;
                if(candidate.plant==Plant.None && candidate.obstacle==Obstacle.None && candidate.piece==Piece.None) continue;
                float height=candidate.piece==Piece.Barn || candidate.piece==Piece.Shed || candidate.piece==Piece.Foundation?2.05f:candidate.piece!=Piece.None ? 1.1f : candidate.obstacle!=Obstacle.None ? Growth.Of(candidate.obstacle).height :
                    .18f+candidate.growth*(candidate.plant==Plant.Corn?.31f:.21f);
                var bounds=new Bounds(RanchView.Spot(candidate)+Vector3.up*height*.5f,Growth.Of(candidate.obstacle).giant?new Vector3(1.9f,height,1.9f):candidate.obstacle==Obstacle.Boulder || candidate.obstacle==Obstacle.Slab?new Vector3(.95f,height,.95f):new Vector3(.58f,height,.58f));
                if(bounds.IntersectRay(ray,out float dist) && dist<first)
                {
                    // Nothing between the camera and the rancher's back.
                    if(centered && Vector3.Dot(ray.GetPoint(dist)-pos,view.Forward)<.1f) continue;
                    first=dist;
                    p=candidate;
                }
            }
            if(tool==Tool.Water && state.water<RanchState.Capacity &&
                (RanchLand.AtWater(pos.x,pos.z) && (Country.CreekDistance(aim.x,aim.z)<2.25f || RanchLand.Shore(aim.x,aim.z)<1)
                || state.well && Vector3.Distance(pos,well)<2.04f && Vector3.Distance(aim,well)<1.12f))
            {
                toolMark=Mark.Ready; target="Fill the can    /    "+state.water+" of "+RanchState.Capacity;
                if(Input.GetMouseButtonDown(0)) { state.water=RanchState.Capacity; Play("Water9"); Tell("Can filled."); }
                return;
            }
            // Pointing anywhere at a giant means the giant, unless you are measuring the ground around it.
            if((tool==Tool.Axe || tool==Tool.Pick) && state.Giant(p)!=null) p=state.Giant(p);
            if(p==null) return;
            sighted=p;
            Vector3 delta=RanchView.Spot(p)-pos;
            float arm=centered?3.2f:2.8f;
            if(delta.magnitude>arm)
            {
                bool soil=p.obstacle==Obstacle.None && p.piece==Piece.None;
                if(!soil || delta.magnitude<7) toolMark=Mark.Far;
                if(centered && soil && toolMark==Mark.Far && tool!=Tool.None && Input.GetMouseButtonDown(0)) Tell("Too far. Look down or step closer.",1.6f);
                if(p.tilled || p.obstacle!=Obstacle.None || p.piece!=Piece.None) target="Move closer";
                return;
            }
            if(!p.Ripe && (tool==Tool.Saw || tool==Tool.Hammer || p.piece!=Piece.None))
            {
                toolMark=Mark.Ready; Build(p,delta); return;
            }
            bool row=Shift;
            var plan=state.Plan(p,tool,row,Mathf.Abs(delta.z)>=Mathf.Abs(delta.x));
            plan.RemoveAll(q => Vector3.Distance(pos,RanchView.Spot(q))>arm+.15f);
            toolMark=plan.Count>0?Mark.Ready:p.obstacle!=Obstacle.None?Mark.Wrong:Mark.Idle;
            // Outline the soil. A rock or a tree needs no box around it when the crosshair is on it.
            view.Selection(centered && p.obstacle!=Obstacle.None?null:plan);
            target=p.Status()+(plan.Count>1?"   /   x"+plan.Count:"");
            if(state.Winter && p.plant==Plant.Hay && !p.Ripe) target="Hay    /    Dormant until spring";
            if(p.obstacle!=Obstacle.None)
            {
                var kind=Growth.Of(p.obstacle); int left=state.Swings(p);
                target=kind.name+"    /    "+(!state.Able(p.obstacle)?Growth.Needs(p.obstacle):tool!=kind.tool?"Use your "+RanchState.Names[(int)kind.tool].ToLower():left+(left==1?" swing left":" swings left"));
            }
            if(tool==Tool.Hoe && p.tilled && p.plant==Plant.None)
            {
                target="Tilled soil    /    Right click to level";
                if(Input.GetMouseButtonDown(1) && state.Reclaim(p))
                { view.Refresh(p); view.Swing(); Play("Grass2"); cooldown=.25f; return; }
            }
            bool tap=Input.GetMouseButtonDown(0);
            if(!Input.GetMouseButton(0)) { last=null; return; }
            if(cooldown>0 || (!tap && p==last && p.obstacle==Obstacle.None)) return;
            if(plan.Count==0)
            {
                if(tap) { Tell(state.Blocked(p,tool)); Play("Cancel2"); }
                return;
            }
            if(delta.sqrMagnitude>.01f) face=delta.normalized;
            last=p;
            bool harvest=p.Ripe;
            string fx=harvest?"Bonus3":tool==Tool.Water?"Water10":tool==Tool.Corn || tool==Tool.Beans || tool==Tool.HaySeed?"Grass2":"Impact3";
            int oldHay=state.hay;
            bool wasOut=state.Outside;
            Tool usingTool=tool;
            foreach(Plot q in plan)
            {
                var debris=q.obstacle;
                if(!state.Work(q,usingTool)) continue;
                view.Refresh(q);
                if(debris==Obstacle.None) continue;
                view.Chips(q,debris);
                if(q.obstacle==Obstacle.None)
                {
                    var kind=Growth.Of(debris);
                    Tell("+"+kind.count+" "+RanchState.Names[(int)kind.gives].ToLower()+(debris==Obstacle.Outcrop?"    /    +1 gold nugget":kind.giant?"    /    Its ground is yours now":""),kind.giant?4:1.35f);
                    if(kind.giant) view.Refresh(q);
                    fx="Bonus3";
                }
            }
            if(wasOut && !state.Outside) Tell("The pasture changed. The herd is back in the barn.");
            if(state.hay>oldHay) Tell("Hayloft    +"+(state.hay-oldHay)+" hay    /    "+state.hay+" stored");
            if(usingTool==Tool.HaySeed) Tell("Water on 3 days, then cut golden hay with the scythe.",4);
            if(usingTool!=tool) view.Equip(tool,false);
            Play(fx); view.Swing(harvest);
            cooldown=.33f;
        }

    }
}
