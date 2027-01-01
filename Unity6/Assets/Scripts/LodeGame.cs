using UnityEngine;

namespace DryCreek
{
    // Hollow Hill: working the silver, reading the daybook, and what happens at the bottom.
    public partial class RanchGame
    {
        readonly int[] blows=new int[Lode.Seams.Length]; int daybookPage; float dark;
        static Vector3 InLode(float x,float z) => new(Country.Sites[Country.Lode].x+x,0,Country.Sites[Country.Lode].z+z);
        bool Underground => Outdoors && Lode.Within(pos.x,pos.z);

        // From overhead there is only the hill to see, so look over the shoulder down here.
        void Burrow()
        {
            if(!prefs.overhead || place!=Place.Ranch || livery) return;
            if(!view.Following && Underground && Lode.Within(pos.x,pos.z+.8f)) view.SetFollow(true,pos,face); else if(view.Following && !Underground) view.SetFollow(false,pos,face);
        }
        bool Mining(bool free)
        {
            if(!Underground || armed || riding) return false; int best=-1; float near=5.3f;
            for(int i=0;i<Lode.Seams.Length;i++) { var to=InLode(Lode.Seams[i].x,Lode.Seams[i].z)-pos; if(to.sqrMagnitude>=near || Vector3.Dot(view.Forward,to.normalized)<.35f) continue; best=i; near=to.sqrMagnitude; }
            if(best<0) return false; view.Selection(null);
            string wrong=state.SeamError(best); bool pick=tool==Tool.Pick; toolMark=!state.Silver(best)?Mark.Idle:pick?Mark.Ready:Mark.Wrong; target="Silver seam    /    "+(!state.Silver(best)?wrong:!pick?"Use your pickaxe":RanchState.SeamBlows-blows[best]+" swings left");
            if(!free || !Input.GetMouseButton(0) || cooldown>0) return true;
            if(!pick || wrong!="") { if(Input.GetMouseButtonDown(0)) { Tell(pick?wrong:"You need a pickaxe for that."); Play("Cancel2"); } return true; }
            Blow(best); return true;
        }
        void Blow(int i)
        {
            var at=InLode(Lode.Seams[i].x,Lode.Seams[i].z); face=Vector3.ProjectOnPlane(at-pos,Vector3.up).normalized; state.Chip(); view.Swing(); Play("Impact3"); cooldown=.52f; view.Spall(at);
            if(++blows[i]<RanchState.SeamBlows) return;
            blows[i]=0; var (n,gold)=state.WorkSeam(i,luck); Play("Bonus3"); Tell("Silver ore + "+n+(gold?"    /    and a gold nugget":"")); view.Equip(tool,armed);
        }
        // The lamps at the bottom go out the first time each day that you stand by the hole.
        void Haunt(float dt)
        {
            view.lampsOut=dark>0; if(dark>0) dark-=dt; if(!Underground) return;
            if(state.spooked==state.day || (pos-InLode(Lode.ChamberX,Lode.ChamberZ)).sqrMagnitude>6.8f) return;
            state.spooked=state.day; dark=6.5f; view.Bats(InLode(Lode.ChamberX,Lode.ChamberZ)); Play("Wings"); Tell("The lamps go out.    /    Something down there breathes in.",6);
        }
        bool Daybook(bool press)
        {
            if((pos-InLode(9.45f,5.12f)).sqrMagnitude>2.6f) return false; prompt="E    Read the foreman's daybook"; if(press) { Tell(Lode.Daybook[daybookPage++%Lode.Daybook.Length],8); Play("Move1"); } return true;
        }
        void CheckLode(System.Action<bool,string> require)
        {
            var was=(pos,face,state.energy,state.limit,state.hunger,state.thirst,dark,state.minutes); const float dt=1f/30; state.energy=100; state.minutes=720;
            // In at the mouth and down to the bottom on foot, without touching a wall.
            var way=new[]{(0f,21f),(0,9),(-3,4.5f),(-9,3),(-11.3f,-3.4f),(-6,-9.5f),(-.5f,-8.5f),(1.2f,-8f)}; foreach(var (a,b) in new[]{(0,1),(1,2),(2,3),(3,4),(4,5),(5,6),(6,7)}) for(float t=0;t<=1;t+=.04f) { var p=Vector3.Lerp(InLode(way[a].Item1,way[a].Item2),InLode(way[b].Item1,way[b].Item2),t); require(!Solid(p),"a clear way down the mine "+a+" "+t); }
            require(Solid(InLode(5,9)) && Solid(InLode(-15.8f,2)),"rock between the tunnels"); pos=InLode(-11.3f,-3.4f); require(Underground && Lode.Gloom(pos.x,pos.z)==1 && Lode.Gloom(InLode(0,15).x,InLode(0,15).z)==0,"dark below, light at the mouth");
            bool above=prefs.overhead,over=view.Following; prefs.overhead=true; Burrow(); require(view.Following,"down with you, even from overhead"); for(int yaw=0;yaw<360;yaw+=30) { view.Orbit(30,0,0); view.Track(pos,false,false,0); var eye=cam.transform.position; float floor=Country.Ground(pos.x,pos.z); var s=Country.Sites[Country.Lode]; require(Lode.Open(eye.x-s.x,eye.z-s.z)<0 && eye.y-floor<Lode.Roof(eye.x-s.x,eye.z-s.z),"the view stays in the tunnel at "+yaw); }
            pos=InLode(0,24); Burrow(); require(!view.Following,"back overhead outside"); prefs.overhead=above; view.SetFollow(over,pos,face); pos=InLode(-11.3f,-3.4f);
            int had=state.Count(Tool.Silver); for(int k=0;k<RanchState.SeamBlows;k++) Blow(0); require(state.Count(Tool.Silver)>=had+2 && !state.Silver(0),"silver from a seam"); state.day+=RanchState.SeamDays; require(state.Silver(0),"the seam comes back"); state.day-=RanchState.SeamDays;
            pos=InLode(1.2f,-8); state.spooked=0; dark=0; Haunt(dt); require(dark>0 && state.spooked==state.day,"the lamps go out"); dark=0; Haunt(dt); require(dark<=0,"only once a day"); pos=InLode(8.6f,4.3f); require(Daybook(true),"the daybook");
            (pos,face,state.energy,state.limit,state.hunger,state.thirst,dark,state.minutes)=was; cooldown=0; noticeUntil=0;
        }
    }
}
