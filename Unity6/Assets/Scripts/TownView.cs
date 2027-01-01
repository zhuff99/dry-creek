using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace DryCreek
{
    // Draws the town: its buildings, the people in it, and the train.
    public sealed partial class RanchView
    {
        // Built once in the background and kept for every view, like the land.
        static Task<(Baked walls,Baked lit)>[] raising;
        static readonly Dictionary<string,Mesh> stock=new();
        Transform[] raised,panes;
        int townPlaced;
        public bool TownPlaced => townPlaced==raising.Length;

        // Shapes that take a while to sculpt are started ahead of time, so nobody walks in late.
        static readonly Dictionary<string,Task<Baked>> sculpting=new();
        static void Sculpt(string name,Func<Model> build) { if(!stock.ContainsKey(name) && !sculpting.ContainsKey(name)) sculpting[name]=Task.Run(()=>Share(Bake(build()))); }
        static Mesh Stock(string name,Func<Model> build)
        {
            if(stock.TryGetValue(name,out var mesh) && mesh) return mesh;
            mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave}; Upload(mesh,sculpting.TryGetValue(name,out var ready)?ready.Result:Share(Bake(build()))); sculpting.Remove(name); stock[name]=mesh; return mesh;
        }
        // Something sculpted once and shared by everything that looks the same.
        public Transform Keep(string name,Func<Model> build,Vector3 at,Transform parent=null) => Stand(name,Stock(name,build),parent?parent:layers[0],at);
        static void SculptAnimals()
        {
            for(int i=0;i<3;i++) Sculpt(new[]{"Coyote body","Coyote head","Rattlesnake"}[i],new Func<Model>[]{Beasts.WolfBody,Beasts.WolfHead,Beasts.Rattler}[i]);
            foreach(bool b in new[]{false,true}) { bool x=b; Sculpt("Coyote leg "+x,()=>Beasts.WolfLeg(x)); Sculpt("Pronghorn "+x,()=>Beasts.Pronghorn(x)); }
            Sculpt("Pronghorn leg",Beasts.PronghornLeg);
            for(int i=3;i<6;i++) { int pen=i; Sculpt("Stock body "+pen,()=>Beasts.Body(pen)); Sculpt("Stock head "+pen,()=>Beasts.Head(pen)); Sculpt("Stock leg "+pen,()=>Beasts.Leg(pen<3,pen)); }
        }
        Transform Stand(string name,Mesh mesh,Transform parent,Vector3 at,int mode=0)
        {
            var obj=new GameObject(name); obj.transform.SetParent(parent,false); obj.transform.localPosition=at;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh; var r=obj.AddComponent<MeshRenderer>(); r.sharedMaterial=materials[mode];
            if(mode!=0) r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; return obj.transform;
        }

        // The trees and stones that belong to each part of town.
        static Stood[][] shade;
        void RaiseTown()
        {
            for(int i=0;i<Townsfolk.All.Length;i++) if(!Townsfolk.All[i].dog) foreach(var (name,build) in Shapes(i)) Sculpt("Folk "+i+" "+name,build);
            for(int i=Townsfolk.All.Length;i<Passersby.Everyone.Length;i++) { int who=i; Sculpt("Folk "+i+" hat",()=>Figures.Hat(Passersby.Look(who))); }
            int lots=Town.Lots.Length;
            raised=new Transform[lots+TownBuild.StreetParts+1]; panes=new Transform[lots]; shade??=new Stood[raised.Length][];
            if(raising!=null) return;
            raising=new Task<(Baked,Baked)>[raised.Length];
            for(int i=0;i<raising.Length;i++)
            {
                int k=i;
                raising[k]=Task.Run(()=>
                {
                    if(k<lots) { var (walls,lit)=TownBuild.Build(k); return (Share(Bake(walls)),Share(Bake(lit))); }
                    return (Share(Bake(k<lots+TownBuild.StreetParts?TownBuild.Street(k-lots):TownBuild.Shade())),(Baked)null);
                });
            }
        }
        // One finished building a frame, or all of them at once when you arrive.
        void PlaceTown(bool all)
        {
            var town=layers[(int)Place.Town];
            for(int i=0;i<raised.Length;i++)
            {
                if(raised[i] || !all && !raising[i].IsCompleted) continue;
                string name=i<Town.Lots.Length?Town.Lots[i].name:"Street "+(i-Town.Lots.Length);
                Mesh Put(string key,bool lit)
                {
                    if(stock.TryGetValue(key,out var m) && m) return m;
                    m=new Mesh{name=key,hideFlags=HideFlags.DontSave}; Upload(m,lit?raising[i].Result.lit:raising[i].Result.walls); m.UploadMeshData(true); if(!lit) shade[i]=raising[i].Result.walls?.stands; return stock[key]=m;
                }
                raised[i]=Stand(name,Put(name,false),town,Vector3.zero); Furnish(raised[i],shade[i]); townPlaced++;
                if(i<panes.Length)
                {
                    panes[i]=Stand("Lamplight",Put(name+" windows",true),town,Vector3.zero);
                    panes[i].GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; panes[i].gameObject.SetActive(false);
                }
                raising[i]=Task.FromResult<(Baked,Baked)>((null,null));
                if(!all) return;
            }
        }

        // ---- People ----
        sealed class Folk
        {
            public Transform root,body,head,hat,lids,skirt,bent; public readonly Transform[] arms=new Transform[2],elbows=new Transform[2],legs=new Transform[4],knees=new Transform[2];
            public Transform brows,smile; public Biped rig; public float task,gaze;
            public readonly Transform[] boots=new Transform[2];
            public float step,walk,turn,clock,gesture,accent;
            public Vector3 last; public bool shown,seated,asleep;
            public Human person; public Renderer[] old; public float hands,look,idle,held,due; public Vector3 toward; public int talks;
        }
        readonly Folk[] folk=new Folk[Passersby.Everyone.Length];
        public Townsfolk.Now[] now=new Townsfolk.Now[Passersby.Everyone.Length];
        // Where somebody is standing, or null when they can't be seen.
        public Vector3? Seen(int who) => folk[who]!=null && folk[who].shown?folk[who].root.position:null;

        static IEnumerable<(string name,Func<Model> build)> Shapes(int who)
        {
            var k=Townsfolk.Looks[who];
            yield return ("body",()=>Figures.Coat(Figures.Body(k))); yield return ("skirt",()=>Figures.Coat(Figures.Skirt(k))); yield return ("head",()=>Figures.Head(k,true)); yield return ("lids",()=>Figures.Lids(k)); yield return ("seated",()=>Figures.Seated(k));
            yield return ("brows",()=>Figures.Expression(k,true)); yield return ("smile",()=>Figures.Expression(k,false));
            if(k.hat!=Townsfolk.Hat.None) yield return ("hat",()=>Figures.Hat(k));
            for(int i=0;i<2;i++) { int s=2*i-1; yield return ("arm"+i,()=>Figures.SleeveModel(k,s,1)); yield return ("forearm"+i,()=>Figures.SleeveModel(k,s,2,true)); }
            yield return ("thigh",()=>Figures.LegModel(k,1,1)); yield return ("shin",()=>Figures.LegModel(k,1,2)); yield return ("boot",()=>Figures.LegModel(k,1,3));
        }
        Folk Meet(int i)
        {
            if(folk[i]!=null) return folk[i];
            var p=Passersby.Everyone[i]; var f=folk[i]=new Folk{root=new GameObject(p.name).transform}; f.root.SetParent(root,false);
            string key="Folk "+Passersby.Body(i)+" ";
            if(p.dog)
            {
                f.body=Stand("Dog",Stock(key+"body",Townsfolk.DogBody),f.root,Vector3.zero);
                for(int k=0;k<4;k++) f.legs[k]=Stand("Leg",Stock(key+"leg",Townsfolk.DogLeg),f.root,new((k%2*2-1)*.09f,.375f,k<2?-.2f:.24f)); return f;
            }
            int like=Passersby.Body(i); var look=Passersby.Look(like); var shapes=new Dictionary<string,Func<Model>>(); foreach(var (name,build) in Shapes(like)) shapes[name]=build;
            Transform Part(string name,Transform parent,Vector3 at) => Stand(name,Stock(key+name,shapes[name]),parent,at);
            f.body=Part("body",f.root,Vector3.zero); f.skirt=Part("skirt",f.body,Vector3.zero); f.head=Part("head",f.body,Vector3.up*Figures.HeadJoint); f.head.localScale=Biped.HeadSize(look);
            f.brows=Part("brows",f.head,Vector3.up*(Figures.BrowY-Figures.Neck));
            f.smile=Part("smile",f.head,Vector3.up*(Figures.SmileY-Figures.Neck));
            f.lids=Part("lids",f.head,Vector3.zero); f.lids.gameObject.SetActive(false); if(like!=i) f.hat=Stand("hat",Stock("Folk "+i+" hat",()=>Figures.Hat(Passersby.Look(i))),f.head,Vector3.zero); else if(look.hat!=Townsfolk.Hat.None) f.hat=Part("hat",f.head,Vector3.zero);
            for(int k=0;k<2;k++)
            {
                int s=2*k-1;
                f.arms[k]=Part("arm"+k,f.body,new(s*Figures.ArmX(look),Figures.Shoulder,0)); f.elbows[k]=Part("forearm"+k,f.arms[k],new(0,-Figures.Reach,0));
                f.legs[k]=Part("thigh",f.root,new(s*Figures.LegX,Figures.Waist,0)); f.knees[k]=Part("shin",f.legs[k],new(0,-Figures.Upper,0));
                f.boots[k]=Part("boot",f.knees[k],Vector3.up*-Figures.Lower);
            }
            f.rig=new Biped(f.root,f.body,f.head,f.arms,f.elbows,f.legs,f.knees,f.boots,false);
            f.bent=Part("seated",f.root,Vector3.zero); f.bent.gameObject.SetActive(false);
            Embody(f,i); return f;
        }

        static readonly Vector3 townAt=new(Country.TownX,0,Country.TownZ);
        // Puts everyone who can be seen where the clock says they are.
        public void DrawFolk(Vector3 pos,float light,float dt,int listening)
        {
            bool inside=place==Place.Indoors,near=inside || place==Place.Ranch && Country.TownDistance(pos.x,pos.z)<150;
            if(inside) foreach(var c in covers) c.gameObject.SetActive(false);
            bool met=false;
            for(int i=0;i<folk.Length;i++)
            {
                var n=now[i]; Vector3 at=default; float turn=n.heading; int seat=-1; bool bed=false,show=near;
                if(inside) { show=n.lot==visiting && !n.walking && Placed(i,n,out at,out turn,out seat,out bed); }
                else if(near) { at=townAt+new Vector3(n.at.X,0,n.at.Z); show=n.lot<0 && !n.away && (at-pos).sqrMagnitude<12100; at.y=Country.Ground(at.x,at.z); if(show && !n.walking) at+=Sitting(n); }
                var f=folk[i];
                if(!show) { if(f!=null && f.shown) { f.shown=false; f.root.gameObject.SetActive(false); } continue; }
                if(f==null && i>=Townsfolk.All.Length) { if(met && dt>0) continue; met=true; }
                // Somebody keeping another company falls in beside them, and doesn't snap to it.
                if(f!=null && f.shown && Passersby.Everyone[i].with>=0 && dt>0) { var beside=at-f.last; beside.y=0; if(beside.sqrMagnitude<6) { float y=at.y; at=Vector3.MoveTowards(f.last,at,dt*3.6f); at.y=y; } }
                f=Meet(i); bool reset=!f.shown || dt<=0 || (at-f.last).sqrMagnitude>2.25f;
                if(!f.shown) { f.shown=true; f.root.gameObject.SetActive(true); f.last=at; }
                var p=Passersby.Everyone[i]; var travel=at-f.last; travel.y=0; f.last=at;
                bool walking=n.walking && travel.sqrMagnitude>.00000001f && listening!=i;
                float tall=(inside?1.02f:1)*Grown(p); f.root.localScale=Vector3.one*tall;
                var gap=pos-at; gap.y=0; bool sits=seat>=0 || !inside && !n.walking && Sits(n);
                bool watch=!bed && (listening==i || !walking && n.act==Act.Stand && gap.sqrMagnitude<5) && gap.sqrMagnitude>.05f;
                var facing=watch && !sits?Quaternion.LookRotation(-gap):Quaternion.Euler(0,turn+180,0);
                reset|=f.seated!=sits || f.asleep!=bed;
                f.seated=sits; f.asleep=bed;
                float angle=reset || bed?0:Mathf.DeltaAngle(f.root.eulerAngles.y,facing.eulerAngles.y);
                if(bed) f.root.SetPositionAndRotation(at,Quaternion.LookRotation(Vector3.down,Vector3.forward));
                else f.root.SetPositionAndRotation(at,reset?facing:Quaternion.Slerp(f.root.rotation,facing,1-Mathf.Exp(-dt*(walking?13:6))));
                if(p.dog) { if(walking) f.step+=dt*8.6f; Hound(f,n,walking); continue; }
                var local=f.root.InverseTransformDirection(gap);
                float gaze=watch?Mathf.Clamp(Mathf.Atan2(-local.x,-local.z)*Mathf.Rad2Deg,-52,52):0;
                Gesture(f,n,i,walking,watch,listening==i,travel.magnitude/tall,angle,gaze,dt,reset);
                Enact(f,n,i,walking,watch,listening==i,travel.magnitude,(at-pos).magnitude,pos,dt,reset);
            }
        }
        static float Grown(Townsfolk.Person p) => p.child?.74f:p.dress?.955f:1;
        static bool Sits(Townsfolk.Now n) => n.stop>=Townsfolk.Outside && n.stop<200 && Townsfolk.Spots[n.stop-Townsfolk.Outside].name.Contains("bench") && n.act is Act.Sit or Act.Read or Act.Eat or Act.Drink;
        // Back onto the bench from where they walked up to it.
        static Vector3 Sitting(Townsfolk.Now n) => Sits(n)?Quaternion.Euler(0,n.heading,0)*Vector3.back*.36f:Vector3.zero;

        static void Activity(Folk f,Townsfolk.Now n,int i,float t,out float l,out float r,out float spread,out float lean,out float stride,out float twist)
        {
            l=r=lean=stride=twist=0; spread=8;
            switch(n.act)
            {
                case Act.Sweep: l=52+Mathf.Sin(t*2.2f)*14; r=38+Mathf.Sin(t*2.2f)*14; spread=-9; twist=Mathf.Sin(t*2.2f)*16; lean=7; break;
                case Act.Hammer: { float beat=Mathf.Repeat(t*.9f,1); r=beat<.62f?Mathf.Lerp(20,150,Mathf.SmoothStep(0,1,beat/.62f)):Mathf.Lerp(150,20,Mathf.Clamp01((beat-.62f)/.11f)); l=46; lean=9; break; }
                case Act.Saw: r=55+Mathf.Sin(t*5.5f)*24; l=42; lean=17; break;
                case Act.Work: { float busy=Mathf.PerlinNoise(t*.35f,i); r=30+busy*48+Mathf.Sin(t*3.1f)*8; l=26+(1-busy)*48+Mathf.Sin(t*2.7f)*8; lean=4; twist=Mathf.Sin(t*.6f)*13; break; }
                case Act.Tend: l=64+Mathf.Sin(t*2.6f)*13; r=64+Mathf.Sin(t*2.6f+1.7f)*13; lean=34; break;
                case Act.Eat: { float bite=Mathf.Max(0,Mathf.Sin(t*1.15f)); r=52+bite*66; l=48; lean=3+bite*4; break; }
                case Act.Drink: { float sip=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*.47f)),5); r=54+sip*76; l=f.seated?46:10; lean=-sip*7; break; }
                case Act.Read: l=r=66+Mathf.Sin(t*.5f)*3; spread=-13; lean=7; break;
                case Act.Piano: l=71+Mathf.Sin(t*8.3f)*9; r=71+Mathf.Sin(t*9.7f+1)*9; spread=-3; lean=3; twist=Mathf.Sin(t*1.1f)*9; break;
                case Act.Preach: r=70+Mathf.Sin(t*.9f)*50; l=40+Mathf.Sin(t*.7f+2)*30; spread=14; twist=Mathf.Sin(t*.4f)*22; break;
                case Act.Play: stride=Mathf.Sin(t*8)*20; l=60+Mathf.Sin(t*6)*70; r=60-Mathf.Sin(t*6)*70; twist=Mathf.Sin(t*1.7f)*45; if(f.walk<.01f && !n.walking) f.root.position+=Vector3.up*Mathf.Abs(Mathf.Sin(t*4))*.14f; break;
                case Act.Sit: l=44; r=44+Mathf.Max(0,Mathf.Sin(t*.6f)-.7f)*90; spread=-4; break;
                case Act.Sleep: l=r=0; spread=3; break;
                default: twist=Mathf.Sin(t*.51f)*5; break;
            }
        }

        void Hound(Folk f,Townsfolk.Now n,bool walking)
        {
            float t=Time.time; bool down=!walking && n.act==Act.Lie; float play=n.act==Act.Play && !walking?1:0;
            f.body.localPosition=Vector3.up*(down?-.27f:play*Mathf.Abs(Mathf.Sin(t*5))*.16f+(walking?Mathf.Abs(Mathf.Sin(f.step*1.3f))*.03f:0)); f.body.localRotation=Quaternion.Euler(0,Mathf.Sin(t*(down?1:9))*(down?1:3),0);
            for(int k=0;k<4;k++) f.legs[k].localRotation=Quaternion.Euler(down?k<2?82:-82:walking || play>0?Mathf.Sin(f.step*1.3f+t*play*9+(k==0 || k==3?0:Mathf.PI))*32:0,0,0);
            for(int k=0;k<4;k++) { var a=f.legs[k].localPosition; a.y=down?.09f:.375f; f.legs[k].localPosition=a; }
        }

        // ---- Indoors ----
        public int visiting=-1; int furnished=-1;
        Transform interior; readonly List<Transform> covers=new();
        readonly Dictionary<int,(char kind,int index)> taken=new();
        void EnterRoom()
        {
            var parent=layers[(int)Place.Indoors]; var room=Rooms.Enter(visiting); if(furnished==visiting) return;
            furnished=visiting; taken.Clear();
            if(!interior) interior=Make("Room",room.model,Vector3.zero,parent); else { Fill(interior.GetComponent<MeshFilter>().sharedMesh,room.model); Furnish(interior,Things(room.model)); }
            foreach(var c in covers) c.gameObject.SetActive(false);
            if(!Town.Lots[visiting].Home) return;
            for(int who=0,mine=0;who<Townsfolk.All.Length && mine<room.beds.Count;who++)
            {
                var p=Townsfolk.All[who]; if(p.home!=visiting || p.dog) continue; var b=room.beds[mine]; var tucked=Rooms.Tucked(who,room.quilts[mine],b.up,Grown(p)*1.12f,Lifelike?Height(p):0);
                if(mine>=covers.Count) covers.Add(Make("Quilt",tucked,Vector3.zero,parent)); else Fill(covers[mine].GetComponent<MeshFilter>().sharedMesh,tucked);
                covers[mine].localPosition=new(b.x,0,b.z); covers[mine++].gameObject.SetActive(false);
            }
        }
        // Finds somebody a chair, a bed or somewhere to stand, and keeps it theirs until they get up.
        bool Placed(int who,Townsfolk.Now n,out Vector3 at,out float turn,out int seat,out bool bed)
        {
            var room=Rooms.Current; at=default; turn=0; seat=-1; bed=false; if(room==null) return false;
            char want=n.act switch { Act.Sleep=>'b',Act.Piano=>'p',Act.Work or Act.Preach or Act.Hammer or Act.Saw=>'w',Act.Sit or Act.Eat or Act.Drink or Act.Read=>'s',_=>'n' };
            if(want=='p') { var stool=room.beds[0]; at=new(stool.x,.02f,stool.z); turn=0; seat=0; return true; }
            if(want=='b')
            {
                // Rooms upstairs are out of sight.
                int mine=0; for(int i=0;i<who;i++) if(Passersby.Everyone[i].home==visiting && !Passersby.Everyone[i].dog) mine++;
                if(!Town.Lots[visiting].Home || mine>=room.beds.Count) return false;
                var b=room.beds[mine]; float size=b.up; at=new(b.x,.62f,b.z-.50f*size); bed=true;
                if(Lifelike) at=new(b.x,.72f,b.z+Rooms.Crown*size-.12f-Height(Passersby.Everyone[who])); covers[mine].gameObject.SetActive(true); return true;
            }
            var list=want=='w'?room.work:want=='s'?room.seats:room.stand;
            if(!taken.TryGetValue(who,out var spot) || spot.kind!=want)
            {
                int start=want=='s'?(who*5)%Mathf.Max(1,list.Count):0,found=-1;
                for(int k=0;k<list.Count && found<0;k++) { int c=(start+k)%list.Count; bool free=true; foreach(var pair in taken) if(pair.Key!=who && pair.Value.kind==want && pair.Value.index==c && now[pair.Key].lot==visiting) free=false; if(free) found=c; }
                if(found<0) { want='n'; list=room.stand; found=who%list.Count; }
                spot=taken[who]=(want,found);
            }
            list=spot.kind=='w'?room.work:spot.kind=='s'?room.seats:room.stand; var s=list[spot.index%list.Count];
            at=new(s.x,spot.kind=='s'?.02f:s.up,s.z); turn=s.heading; seat=spot.kind=='s' && s.up>0?spot.index:-1; return true;
        }

        // ---- Windows, lamps and chimneys ----
        float lightCheck; readonly bool[] home=new bool[Town.Lots.Length];
        readonly Transform[] townSmoke=new Transform[32];
        void Hearths(float light,Vector3 pos,float dt)
        {
            lightCheck-=dt;
            if(lightCheck<=0 || dt<=0)
            {
                lightCheck=.4f; Array.Clear(home,0,home.Length);
                for(int i=0;i<now.Length;i++) if(now[i].lot>=0 && now[i].act!=Act.Sleep && !now[i].walking) home[now[i].lot]=true;
                for(int i=0;i<panes.Length;i++) if(panes[i]) panes[i].gameObject.SetActive(light<.62f && (home[i] || Town.Lots[i].kind is Kind.Hotel or Kind.Sheriff || Town.Lots[i].kind==Kind.Saloon && ranch.minutes>600));
            }
            // Four puffs each, over the nearest chimneys with somebody by the fire.
            int n=0; var at=pos-townAt;
            for(int pass=0;pass<2 && n<8;pass++) for(int i=0;i<home.Length && n<8;i++)
            {
                if(!home[i] && i!=Town.Index(Kind.Hotel) || aside[i]>0) continue; var f=TownBuild.Flues[i]; if(f==default) continue;
                float far=(new Vector3(f.X,0,f.Z)-new Vector3(at.x,0,at.z)).sqrMagnitude; if(pass==0?far>900:far<=900 || far>8100) continue;
                for(int k=0;k<4;k++)
                {
                    var puff=townSmoke[n*4+k]; if(!puff) puff=townSmoke[n*4+k]=Puff("Smoke",0xe6dfd8,layers[(int)Place.Town]); puff.gameObject.SetActive(true);
                    float t=Mathf.Repeat(Time.time*.21f+k*.25f+i*.13f,1); puff.localPosition=new(f.X+t*t*1.7f,f.Y+.1f+t*2.4f,f.Z+t*.4f*Mathf.Sin(i));
                    puff.localScale=Vector3.one*(.3f+t*1.35f); Fade(puff,Mathf.Min(1,t*6)*(1-t)*.55f);
                }
                n++;
            }
            for(int i=n*4;i<townSmoke.Length;i++) if(townSmoke[i]) townSmoke[i].gameObject.SetActive(false);
        }

        // Horses at the rails that belong to somebody else.
        readonly HorseRig[] waiting=new HorseRig[Town.Hitched.Length];
        void HitchedHorses(Vector3 pos,float dt)
        {
            bool made=false;
            for(int i=0;i<waiting.Length;i++)
            {
                var h=Town.Hitched[i]; bool here=ranch.minutes>=h.from && ranch.minutes<h.to && Country.TownDistance(pos.x,pos.z)<70;
                if(waiting[i]==null)
                {
                    if(!here || made) continue; made=true; waiting[i]=new HorseRig(this,layers[(int)Place.Town],h.coat,true); var r=Town.Rails[h.rail];
                    float out_=r.heading==0?-1.25f:1.25f; waiting[i].root.localPosition=new(r.x+h.side,0,r.z+out_); waiting[i].root.localRotation=Quaternion.Euler(0,r.heading+180,0);
                }
                waiting[i].root.gameObject.SetActive(here); if(here) waiting[i].Animate(0,false,false,dt);
            }
        }

        // ---- The train ----
        Transform trainRoot; Transform[] cars,boxes; readonly List<(Transform wheel,float radius)> wheels=new();
        readonly Transform[] sideRods=new Transform[2],mainRods=new Transform[2],steamPuffs=new Transform[22]; readonly float[] steamAge=new float[22]; readonly Vector3[] steamDrift=new Vector3[22];
        float rolled,steamWait; int nextSteam; public Railroad.Now train; public int listening=-1;
        void BuildTrain()
        {
            trainRoot=new GameObject("Train").transform; trainRoot.SetParent(layers[(int)Place.Town],false); trainRoot.localPosition=new(Town.Rail,0,0);
            cars=new Transform[5]; boxes=new Transform[5];
            for(int i=0;i<5;i++)
            {
                cars[i]=new GameObject("Car").transform; cars[i].SetParent(trainRoot,false);
                int k=i; Mesh mesh=i==0?Stock("Engine",Railroad.Engine):i==1?Stock("Tender",Railroad.Tender):i==2?Stock("Express",()=>Railroad.Boxcar(0x6f2f29,"EXPRESS",true)):Stock("Coach "+i,()=>Railroad.Coach(8+k*7));
                boxes[i]=Stand("Shell",mesh,cars[i],Vector3.zero);
                void Axle(float z,float r,int spokes) => wheels.Add((Stand("Wheels",Stock("Wheels "+r+spokes,()=>Railroad.Wheels(r,spokes,spokes>0?0xa8382c:0x55474a)),cars[i],new(0,r+Railroad.RailTop,z)),r));
                if(i==0) { foreach(float z in Railroad.Drivers) Axle(z,Railroad.DriverRadius,14); foreach(float z in new[]{1.62f,2.92f}) Axle(z,.33f,8); }
                else { float half=i==1?1.35f:i==2?Railroad.Lengths[2]*.31f:2.75f; foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) Axle(s*half+t*.58f,Railroad.WheelRadius,0); }
            }
            for(int s=0;s<2;s++) { sideRods[s]=Stand("Side rod",Stock("Side rod",Railroad.SideRod),cars[0],Vector3.zero); mainRods[s]=Stand("Main rod",Stock("Main rod",Railroad.MainRod),cars[0],Vector3.zero); }
        }
        public void DrawTrain(Railroad.Now t,Vector3 pos,float dt)
        {
            bool here=t.running && place==Place.Ranch && Country.TownDistance(pos.x,pos.z)<190;
            if(trainRoot && trainRoot.gameObject.activeSelf!=here) trainRoot.gameObject.SetActive(here);
            if(here)
            {
                if(!trainRoot) BuildTrain();
                float metres=t.nose*t.way; float turned=dt>0 && Mathf.Abs(metres-rolled)<30?1:0; rolled=metres;
                for(int i=0;i<cars.Length;i++)
                {
                    float z=Railroad.Middle(t,i); cars[i].gameObject.SetActive(Railroad.Shown(z));
                    cars[i].localPosition=new(0,0,z); cars[i].localRotation=Quaternion.Euler(0,t.way>0?0:180,0);
                    if(i>2) { var filter=boxes[i].GetComponent<MeshFilter>(); int k=i; filter.sharedMesh=t.freight?Stock("Boxcar "+i,()=>Railroad.Boxcar(k==3?0x7a4a34:0x5f6a4a,k==3?"D. C. & W.":"GRAIN",false)):Stock("Coach "+i,()=>Railroad.Coach(8+k*7)); }
                }
                foreach(var (wheel,r) in wheels) wheel.localRotation=Quaternion.Euler(metres/r*Mathf.Rad2Deg,0,0);
                // Crank pins start straight up and go round with the drivers. The far side is a quarter turn behind.
                for(int s=0;s<2;s++)
                {
                    float a=metres/Railroad.DriverRadius; var pin=new Vector3((s*2-1)*(Railroad.RodX+.03f),Railroad.RodY+Mathf.Cos(a)*Railroad.Crank,Railroad.Drivers[0]+Mathf.Sin(a)*Railroad.Crank);
                    sideRods[s].localPosition=pin; float drop=pin.y-Railroad.RodY,reach=1.42f; var cross=new Vector3((s*2-1)*(Railroad.RodX+.08f),Railroad.RodY,pin.z+Mathf.Sqrt(reach*reach-drop*drop)); pin.x=cross.x;
                    mainRods[s].localPosition=pin; mainRods[s].localRotation=Quaternion.LookRotation(cross-pin); mainRods[s].localScale=new(1,1,reach);
                }
            }
            Smoke(t,here,dt);
        }
        void Smoke(Railroad.Now t,bool here,float dt)
        {
            steamWait-=dt; float front=Railroad.Middle(t,0);
            if(here && steamWait<=0 && Railroad.Shown(front) && front<Railroad.NorthMouth-4 && front>Railroad.SouthMouth+4)
            {
                steamWait=t.stopped?.42f:.16f; int k=nextSteam++%steamPuffs.Length; if(!steamPuffs[k]) steamPuffs[k]=Puff("Engine smoke",0xd2ccc8,layers[(int)Place.Town]);
                steamPuffs[k].localPosition=new(Town.Rail,4.35f,front+t.way*3.02f); steamAge[k]=1; steamDrift[k]=new(.5f+.3f*Mathf.Sin(k*2.1f),t.stopped?.9f:1.7f,t.way*Mathf.Min(2.4f,t.speed*.2f));
            }
            for(int k=0;k<steamPuffs.Length;k++)
            {
                if(!steamPuffs[k]) continue; steamAge[k]-=dt*.42f; bool on=steamAge[k]>0 && place==Place.Ranch; if(steamPuffs[k].gameObject.activeSelf!=on) steamPuffs[k].gameObject.SetActive(on); if(!on) continue;
                float age=1-steamAge[k]; steamPuffs[k].localPosition+=steamDrift[k]*dt*(1-age*.6f); steamPuffs[k].localScale=Vector3.one*(.6f+age*2.6f); Fade(steamPuffs[k],Mathf.Min(1,age*9)*steamAge[k]*.8f);
            }
        }

        // The nearest lamps, forge and headlamp, as many as the shader can take.
        readonly List<Vector4> posts=new();
        int NearestLamps(Vector3 pos)
        {
            posts.Clear(); var camp=Country.Sites[Country.Camp]; var halfway=Country.Sites[Country.Station];
            posts.Add(OnGround(camp.x,camp.z,.7f)); posts.Add(OnGround(halfway.x+1.1f,halfway.z+3.6f,1.8f));
            foreach(var (x,z) in Town.Lamps) posts.Add(new Vector4(Country.TownX+x,2.5f,Country.TownZ+z,1));
            var forge=Town.Lots[Town.Index(Kind.Smithy)].At(-2.6f,-1.2f); if(home[Town.Index(Kind.Smithy)]) posts.Add(new Vector4(Country.TownX+forge.x,1.2f,Country.TownZ+forge.z,1));
            if(train.running) posts.Add(new Vector4(Country.TownX+Town.Rail,2.4f,Country.TownZ+train.nose+train.way*2.2f,1));
            for(int i=0;i<posts.Count;i++) { var p=posts[i]; p.w=1; posts[i]=p; }
            float Far(Vector4 v) => (v.x-pos.x)*(v.x-pos.x)+(v.z-pos.z)*(v.z-pos.z);
            posts.Sort((a,b)=>Far(a).CompareTo(Far(b)));
            int n=Mathf.Min(streetLamps.Length,posts.Count); for(int i=0;i<n;i++) streetLamps[i]=posts[i];
            Shader.SetGlobalVectorArray("_Posts",streetLamps); return n;
        }

        // Buildings standing between the camera and the rancher fade away, and come back once they are clear.
        readonly float[] aside=new float[Town.Lots.Length]; readonly MaterialPropertyBlock faded=new();
        void StepAside(Vector3 pos,float dt)
        {
            var eye=camera.transform.position-townAt; var chest=pos-townAt+Vector3.up*(1+Level(pos)); var across=camera.transform.right*(Following?.55f:2.1f);
            for(int i=0;i<aside.Length;i++)
            {
                if(!raised[i]) continue; var l=Town.Lots[i]; float goal=0;
                if(look==Vector3.zero)
                {
                    var a=l.At(-l.w/2,0); var b=l.At(l.w/2,-l.d); var low=new Vector3(Mathf.Min(a.x,b.x),0,Mathf.Min(a.z,b.z)); var high=new Vector3(Mathf.Max(a.x,b.x),l.kind==Kind.Church?9:l.floors>1?7.4f:5.2f,Mathf.Max(a.z,b.z));
                    for(int s=-1;s<=1 && goal==0;s++)
                    {
                        var from=chest+across*s; if(s!=0 && from.x>low.x && from.x<high.x && from.z>low.z && from.z<high.z) continue;
                        // Where the line of sight enters and leaves the building.
                        var way=eye-from; float near=0,far=1; for(int k=0;k<3;k++) { if(Mathf.Abs(way[k])<.0001f) { if(from[k]<low[k] || from[k]>high[k]) far=-1; continue; } float t0=(low[k]-from[k])/way[k],t1=(high[k]-from[k])/way[k]; near=Mathf.Max(near,Mathf.Min(t0,t1)); far=Mathf.Min(far,Mathf.Max(t0,t1)); }
                        if(near<far) goal=1;
                    }
                }
                float next=dt<=0?goal:Mathf.MoveTowards(aside[i],goal,dt*4.5f); if(next==aside[i]) continue; aside[i]=next;
                var skin=next>0?faded:null; if(next>0) faded.SetFloat("_Open",next); raised[i].GetComponent<MeshRenderer>().SetPropertyBlock(skin); panes[i].GetComponent<MeshRenderer>().SetPropertyBlock(skin);
            }
        }

        void DrawTown(float light,Vector3 pos,float dt)
        {
            if(!TownPlaced) PlaceTown(dt<=0 && Country.TownDistance(pos.x,pos.z)<90);
            DriveRoads(pos,dt); DrawTrain(train,pos,dt); DrawFolk(pos,light,dt,listening);
            if(Country.TownDistance(pos.x,pos.z)>150) return;
            Hearths(light,pos,dt); HitchedHorses(pos,dt); StepAside(pos,dt);
        }
    }
}
