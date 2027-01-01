using UnityEngine;

namespace DryCreek
{
    // How the gang behaves. They loaf until you come near, warn you once, and then fight from behind whatever is handy.
    public partial class RanchGame
    {
        enum Mood { Calm,Warned,Fighting }
        sealed class Gunman { public int life,spot=-1,burst; public Vector3 pos,goal,face; public float duck,level,wait,flinch,blind; public bool moving,hiding,sees; public System.Collections.Generic.List<(float x,float z)> way=new(); }
        const int Outlaws=24; const float Warned=27,Close=12.5f,GiveUp=52;
        Gunman[] gang; Mood mood; float patience,nextShot,lostFor,fleet; Vector3 wasAt,lastLine; int looker;
        static Vector3 Camp_((float x,float z) at) => new(Country.Sites[Country.Roost].x+at.x,0,Country.Sites[Country.Roost].z+at.z);
        static Vector3 PostOf(int i) => Camp_((Gang.Men[i].x,Gang.Men[i].z));
        Vector3 Vitals => pos+Vector3.up*(Country.Ground(pos.x,pos.z)+view.jump.height+(riding?1.95f:1.12f));

        void Gangs(float dt)
        {
            var gap=pos-Camp_((0,0)); gap.y=0; float far=gap.magnitude; fleet=Mathf.Lerp(fleet,dt>0?(pos-wasAt).magnitude/dt:0,.2f); wasAt=pos;
            if(!Outdoors || far>160) { if(gang!=null) { gang=null; mood=Mood.Calm; view.ClearGang(); view.DrawRoost(false,dt); } return; }
            if(state.GangBack()) { gang=null; view.ClearGang(); }
            if(gang==null) { gang=new Gunman[Gang.Size]; mood=Mood.Calm; for(int i=0;i<gang.Length;i++) gang[i]=new Gunman{life=Gang.Men[i].life,pos=PostOf(i),goal=PostOf(i),face=Quaternion.Euler(0,Gang.Men[i].heading,0)*Vector3.forward}; }
            nextShot-=dt; looker=(looker+1)%gang.Length; if(state.Stands(looker)) gang[looker].sees=Spies(gang[looker]);
            bool seen=false; for(int i=0;i<gang.Length;i++) seen|=state.Stands(i) && gang[i].sees;
            if(!state.GangGone) Temper(far,seen,dt);
            for(int i=0;i<gang.Length;i++)
            {
                if(!state.Stands(i) && !view.BanditBodyLies(i) || !view.RaiseGang(i)) continue;
                var g=gang[i]; var before=g.pos; if(state.Stands(i)) { if(mood==Mood.Fighting) Fight(i,g,dt); else Loaf(i,g,dt); }
                g.flinch=Mathf.MoveTowards(g.flinch,0,dt*3.4f); float covered=(g.pos-before).magnitude; bool idle=mood==Mood.Calm && !g.moving;
                view.ShowBandit(i,g.pos,g.face,dt>0?covered/dt:0,covered,g.moving?null:idle?Gang.Men[i].act:"idle",g.level,g.duck,g.flinch,mood==Mood.Calm?default:Vitals,idle && Gang.Men[i].act=="sit",mood!=Mood.Calm,dt);
            }
            view.DrawRoost(true,dt);
        }
        bool Spies(Gunman g)
        {
            var eye=g.pos+Vector3.up*(Country.Ground(g.pos.x,g.pos.z)+1.38f); var way=Vitals-eye; float d=way.magnitude; return d<62 && Wall(eye,way/d,d,out _)>d-.45f;
        }
        void Temper(float far,bool seen,float dt)
        {
            if(mood==Mood.Fighting) { lostFor=far>GiveUp || !seen && far>30?lostFor+dt:0; if(lostFor>9) { mood=Mood.Calm; lostFor=0; for(int i=0;i<gang.Length;i++) { gang[i].life=Gang.Men[i].life; gang[i].spot=-1; } Tell("They've lost you."); } return; }
            if(seen && aiming && sighted==null && far<45 && sight==Sight.Prey) { Provoke(); return; }
            if(mood==Mood.Calm) { if(seen && far<Warned) { mood=Mood.Warned; patience=7; Tell("Bandit    /    "+Gang.Warnings[Random.Range(0,Gang.Warnings.Length)],5); Play("Cancel2"); } return; }
            if(far>Warned+7) { mood=Mood.Calm; return; }
            if(seen) patience-=dt*(armed?1.8f:1); if(far<Close && seen || patience<=0 && far<Warned-3) Provoke();
        }
        void Provoke()
        {
            if(gang==null || mood==Mood.Fighting || state.GangGone) return;
            mood=Mood.Fighting; lostFor=0; nextShot=1.4f; foreach(var g in gang) { g.wait=Random.Range(.1f,.7f); g.spot=-1; g.hiding=false; } Tell("Bandit    /    "+Gang.Shouts[Random.Range(0,Gang.Shouts.Length)],3); Play("Whoosh");
        }
        void Step(Gunman g,float pace,float dt)
        {
            var next=g.way.Count>0?Camp_(g.way[0]):g.goal; var way=next-g.pos; way.y=0; float left=way.magnitude; if(left<.04f) { if(g.way.Count>0) g.way.RemoveAt(0); g.moving=g.way.Count>0; return; }
            g.moving=true; g.face=way/left; g.pos+=way/left*Mathf.Min(left,pace*dt); if(left<=pace*dt) { if(g.way.Count>0) g.way.RemoveAt(0); g.moving=g.way.Count>0; }
        }
        void Send(Gunman g,Vector3 to)
        {
            var c=Country.Sites[Country.Roost]; var path=Gang.Route((g.pos.x-c.x,g.pos.z-c.z),(to.x-c.x,to.z-c.z)); if(path==null) return; g.goal=to; g.way=path;
        }
        void Loaf(int i,Gunman g,float dt)
        {
            g.level=Mathf.MoveTowards(g.level,0,dt*3); g.duck=Mathf.MoveTowards(g.duck,0,dt*3);
            if(mood==Mood.Warned) { g.moving=false; g.face=Vector3.ProjectOnPlane(pos-g.pos,Vector3.up).normalized; g.wait=1; return; }
            var post=PostOf(i); bool watch=i==Gang.Watch;
            if(g.moving || (g.pos-g.goal).sqrMagnitude>.01f) { Step(g,1.25f,dt); if(!g.moving) g.wait=Random.Range(6f,12f); return; }
            if(!watch && (g.pos-post).sqrMagnitude>.05f) { Send(g,post); g.wait=3; Step(g,1.25f,dt); return; }
            g.wait-=dt; g.face=Quaternion.Euler(0,Gang.Men[i].heading,0)*Vector3.forward; if(watch && g.wait<=0) Send(g,(g.pos-post).sqrMagnitude<1?Camp_(Gang.Far):post);
        }
        void Fight(int i,Gunman g,float dt)
        {
            if(g.spot<0) Relocate(i,g);
            if(g.moving || (g.pos-g.goal).sqrMagnitude>.01f) { g.level=Mathf.MoveTowards(g.level,0,dt*4); g.duck=Mathf.MoveTowards(g.duck,.25f,dt*3); Step(g,3.5f,dt); if(!g.moving) { g.hiding=true; g.wait=Random.Range(.3f,1.1f); } return; }
            g.face=Vector3.ProjectOnPlane(pos-g.pos,Vector3.up).normalized; g.wait-=dt; g.duck=Mathf.MoveTowards(g.duck,g.hiding?1:0,dt*3.6f); g.level=Mathf.MoveTowards(g.level,g.hiding?0:1,dt*3.2f);
            if(g.hiding) { if(g.wait<=0) { g.hiding=false; g.burst=Random.Range(1,4); g.wait=Random.Range(.5f,.85f); g.blind=0; } return; }
            if(!g.sees) { g.blind+=dt; if(g.blind>2.4f) Relocate(i,g); return; }
            if(g.wait>0 || g.level<1 || nextShot>0) return;
            Blaze(i,g); nextShot=Random.Range(.9f,1.8f); g.wait=Random.Range(.7f,1.3f); if(--g.burst>0) return;
            if(Random.value<.35f) Relocate(i,g); else { g.hiding=true; g.wait=Random.Range(.9f,2.1f); }
        }
        // Somewhere else to shoot from, unless another man is there.
        void Relocate(int i,Gunman g)
        {
            var cover=Gang.Men[i].cover; g.blind=0; g.hiding=true; g.wait=.5f; int first=g.spot<0?0:g.spot+1;
            for(int k=0;k<cover.Length;k++)
            {
                int n=(first+k)%cover.Length; var at=Camp_(cover[n]); bool free=(at-pos).sqrMagnitude>9; for(int o=0;o<gang.Length;o++) free&=o==i || !state.Stands(o) || (gang[o].goal-at).sqrMagnitude>1.2f;
                if(free) { g.spot=n; Send(g,at); return; }
            }
            g.spot=Mathf.Max(0,g.spot);
        }
        void Blaze(int i,Gunman g)
        {
            var chest=Vitals; var from=g.pos+Vector3.up*(Country.Ground(g.pos.x,g.pos.z)+1.36f); float d=Vector3.Distance(from,chest); sound.PlayOneShot(Resources.Load<AudioClip>("Sounds/Explosion3"),capture?0:.34f*Mathf.Lerp(1,.35f,d/55));
            float chance=Mathf.Lerp(.40f,.07f,Mathf.InverseLerp(6,42,d))*(fleet>5?.5f:fleet>2?.72f:1)*(state.minutes>1230 || state.minutes<330?.7f:1); bool hit=Random.value<chance;
            var line=(chest-from).normalized; if(!hit) { var miss=Random.insideUnitCircle.normalized*Random.Range(.55f,1.3f); line=(chest+Vector3.Cross(line,Vector3.up)*miss.x+Vector3.up*miss.y-from).normalized; }
            float reach=hit?d-.25f:Wall(from,line,90,out _); var stuff=Country.Stuff.Dirt; if(!hit) Wall(from,line,90,out stuff); view.BanditShoots(i,from+line*reach,hit?5:reach<89?(int)stuff:-1);
            if(hit) Struck(-line,1);
        }
        void Struck(Vector3 source,int harm)
        {
            if(god) return;
            state.health=Mathf.Max(0,state.health-harm); view.Hit(source); Play("Hit7"); if(state.health==3) Tell("You're hurt bad. Find cover, or patch up from your pack.",4);
        }
        void HurtBandit(int i,int harm,bool head)
        {
            if(gang==null || !state.Stands(i)) return;
            var g=gang[i]; g.life-=harm; g.flinch=1; Provoke(); markTime=.22f; markKill=g.life<=0; Play("Hit7"); if(g.life>0) { g.hiding=true; g.wait=Random.Range(.8f,1.5f); return; }
            bool last=state.Downed(i); view.DropBandit(i,new Vector3(lastLine.x,0,lastLine.z),head);
            if(last) { mood=Mood.Calm; Banner("The gang is finished","Bounty    /    $"+state.bounty+" from the sheriff in Dry Creek"); Play("Success4"); } else Tell((head?"Clean shot    /    ":"")+"Bounty + $"+Gang.Each);
        }
        // Rides in, gets warned, stands still to be shot at, hides, shoots back and collects.
        void CheckGang(System.Action<bool,string> require)
        {
            var was=(pos,face,state.health,state.cash,state.loaded,state.minutes,armed); const float dt=1f/30; state.minutes=840; state.health=10; pos=Camp_((0,60)); Gangs(dt); require(gang!=null && mood==Mood.Calm,"the gang is in camp");
            void Run(float seconds) { for(float t=0;t<seconds && state.health>0;t+=dt) Gangs(dt); }
            Run(20); require(mood==Mood.Calm && view.BanditUp(4) && (gang[0].pos-PostOf(0)).magnitude<.3f,"they mind their own business"); var strolled=(gang[Gang.Watch].pos-PostOf(Gang.Watch)).magnitude; Run(6); require((gang[Gang.Watch].pos-PostOf(Gang.Watch)).magnitude!=strolled || gang[Gang.Watch].wait>0,"one keeps watch");
            pos=Camp_((1,22)); Run(1); require(mood==Mood.Warned && state.health==10,"a warning first"); Run(9); require(mood==Mood.Fighting,"then they mean it");
            float stood=0; while(state.health>4 && stood<90) { Run(1); stood++; } require(stood>4 && stood<90,"shot at in the open for "+stood+" seconds"); Debug.Log("Gang took six health in "+stood+" seconds at 22 metres");
            pos=Camp_((-11.4f,4.6f+14)); int left=state.health; pos=Camp_((0,75)); Run(12); require(mood==Mood.Calm && state.health>=left-1 && left>0,"they give up the chase"); state.health=10;
            pos=Camp_((.5f,15)); Run(.3f); int paid=state.bounty;
            for(int i=0;i<gang.Length;i++) for(int k=0;k<40 && state.Stands(i);k++)
            {
                state.health=10; state.loaded=6; Gangs(dt); var (_,_,neck,skull)=view.BanditBody(i); var line=(neck-Barrel).normalized; if(Target(Barrel,line,Wall(Barrel,line,90,out _),out _,out _)==Outlaws+i) ShootAt(neck); else { pos=gang[i].pos+Quaternion.Euler(0,k*47,0)*Vector3.forward*3; if(Solid(pos)) continue; }
            }
            require(state.GangGone && state.bounty==paid+150 && mood==Mood.Calm,"the gang can be beaten"); for(int i=0;i<Gang.Size;i++) require(view.BanditBodyLies(i),"bandit "+i+" went down");
            var body=view.BanditAt(1); pos=new(body.x,0,body.z); require(Frisk(true) && loot!=null,"search a bandit"); LootAll(); ClosePanels();
            var saved=Decode(JsonUtility.ToJson(state)); require(saved!=null && saved.GangGone && saved.bounty==state.bounty,"the gang stays beaten after a save");
            state.day+=Gang.Back; Gangs(dt); require(state.Stands(3) && view.BanditUp(3),"others take their place"); state.day-=Gang.Back;
            pos=Camp_((0,400)); Gangs(dt); require(gang==null,"nobody there once you are miles away"); (pos,face,state.health,state.cash,state.loaded,state.minutes,armed)=was; state.bounty=0; noticeUntil=bannerUntil=0;
        }
        // Going through the pockets of anybody who is down.
        bool Frisk(bool press)
        {
            if(gang==null) return false;
            for(int i=0;i<gang.Length;i++)
            {
                if(state.Stands(i) || !view.BanditBodyLies(i)) continue; var at=view.BanditAt(i); at.y=0; if((at-pos).sqrMagnitude>2.4f) continue;
                var been=state.opened.Find(o=>o.id==Gang.Pockets+i); bool empty=been!=null && System.Array.TrueForAll(been.goods,s=>s.count==0);
                prompt=empty?"Nothing left on him":"E    Search the bandit"; if(press && !empty) OpenLoot(state.Open(Gang.Pockets+i,Hoard.Pockets,0),"Bandit's pockets",at); return true;
            }
            return false;
        }
    }
}
