using UnityEngine;

namespace DryCreek
{
    // Casting, waiting, striking and bringing it in.
    public partial class RanchGame
    {
        enum Cast { None,Flying,Waiting,Biting,Fighting,Landing }
        Cast cast; float castTime,biteIn,reelTick; Vector3 castFrom,castAt; Water castOn; Angling.Fight fight; (Tool item,int tenths) onHook; readonly System.Random luck=new();

        // Where the crosshair meets water, within a good throw.
        bool WaterAhead(out Vector3 at,out Water kind)
        {
            var ray=cam.ScreenPointToRay(Pointer);
            for(float d=1;d<34;d+=.12f)
            {
                at=ray.GetPoint(d); kind=Angling.At(at.x,at.z); float level=Angling.Level(kind),ground=Country.Ground(at.x,at.z);
                if(kind!=Water.None && at.y<=level) { at.y=level; float far=new Vector2(at.x-pos.x,at.z-pos.z).magnitude; return far>1.8f && far<15; }
                if(kind==Water.None && at.y<ground) break;
            }
            at=default; kind=Water.None; return false;
        }
        bool Angle(bool free,float dt)
        {
            bool rod=tool==Tool.Rod && Outdoors && !armed && !riding && !Jumping;
            if(!rod) { if(cast!=Cast.None) PutAway(); view.Angling(false,default,0,0,Tool.None,dt); return false; }
            view.Selection(null); bool press=free && Input.GetMouseButtonDown(0); castTime+=dt;
            if(cast!=Cast.None && cast!=Cast.Landing && ((pos-castFrom).sqrMagnitude>3 || free && Input.GetMouseButtonDown(1))) { PutAway(); Tell("You wind in the line.",1.6f); }
            if(cast==Cast.None)
            {
                if(WaterAhead(out var at,out var kind))
                {
                    toolMark=Mark.Ready; target="Click to cast"+(kind==Water.Falls?"    /    Deep water":"");
                    if(press && cooldown<=0) Throw(at,kind);
                }
                else if(press) Tell("Point at water to cast.",1.6f);
            }
            else { face=Vector3.ProjectOnPlane(castAt-pos,Vector3.up).normalized; toolMark=Mark.Ready; Fish(dt,press,!Panel && Input.GetMouseButton(0)); }
            view.Angling(cast!=Cast.None,Float(),cast==Cast.Flying?castTime:-1,fight?.strain??0,cast==Cast.Landing?onHook.item:Tool.None,dt,cast==Cast.Biting,cast==Cast.Landing?castTime/.9f:0);
            return true;
        }
        void Throw(Vector3 at,Water kind) { cast=Cast.Flying; castTime=0; castFrom=pos; castAt=at; castOn=kind; fight=null; Play("Whoosh"); }
        void PutAway() { cast=Cast.None; fight=null; cooldown=.25f; }
        // The float sits where it fell, and comes in with the fish.
        Vector3 Float()
        {
            if(fight==null || cast!=Cast.Fighting) return castAt;
            var way=castAt-pos; way.y=0; float far=way.magnitude; way/=Mathf.Max(.1f,far); float near=far; while(near>1 && Angling.At(pos.x+way.x*near,pos.z+way.z*near)!=Water.None) near-=.25f; near=Mathf.Min(far,near+.45f);
            var at=pos+way*Mathf.LerpUnclamped(near,far,fight.gap)+Vector3.Cross(way,Vector3.up)*Mathf.Sin(castTime*1.1f+fight.sway*3)*.9f*fight.gap; if(Angling.At(at.x,at.z)==Water.None) at=pos+way*Mathf.Lerp(near,far,fight.gap); at.y=castAt.y; return at;
        }
        void Fish(float dt,bool press,bool held)
        {
            if(cast==Cast.Flying)
            {
                if(castTime<.95f) return; cast=Cast.Waiting; castTime=0; biteIn=Angling.Wait(luck,state.minutes,state.Raining,state.Fished); view.Ripple(castAt,.6f); Play("Water9");
            }
            else if(cast==Cast.Waiting)
            {
                target="Wait for a bite    /    Right click to wind in"; if(press) { PutAway(); return; }
                if(castTime<biteIn) return; cast=Cast.Biting; castTime=0; onHook=Angling.Bite(luck,castOn,state.minutes); view.Ripple(castAt,1); Play("Water10");
            }
            else if(cast==Cast.Biting)
            {
                target="A bite!    /    Click now"; if(press) { cast=Cast.Fighting; castTime=0; fight=new(luck,onHook.tenths); view.Ripple(castAt,1.1f); Play("Water10"); return; }
                if(castTime>1.25f) { cast=Cast.Waiting; castTime=0; biteIn=Angling.Wait(luck,state.minutes,state.Raining,state.Fished+2); Tell("It took the bait and left.",2); }
            }
            else if(cast==Cast.Fighting)
            {
                int end=fight.Step(dt,held); target=fight.running?"It's running!    /    Let go":"Hold to wind it in"; reelTick-=dt;
                if(reelTick<=0) { reelTick=fight.running?.45f:.9f; view.Ripple(Float(),fight.running?1:.5f); if(held) Play("Move1"); }
                if(end==0) return; if(end<0) { PutAway(); Tell(end==-1?"The line snapped.":"It shook the hook loose.",2.5f); Play("Cancel2"); return; }
                castAt=Float(); cast=Cast.Landing; castTime=0; view.Ripple(castAt,1.2f); Play("Water10");
            }
            else if(cast==Cast.Landing && castTime>1.5f)
            {
                var (item,tenths)=onHook; string name=RanchState.Names[(int)item]; if(state.Room(item)==0) { Tell("Your pack is full. You let it go."); PutAway(); return; }
                bool record=state.Landed(item,tenths); Tell(name+(tenths>0?"    /    "+RanchState.Pounds(tenths)+(record?"    /    Your biggest yet":""):"    /    Somebody lost this"),3.5f); Play(record?"Success4":"Bonus3"); view.Equip(tool,false); PutAway();
            }
        }
        // A line gauge under the crosshair. It turns red as the line is about to part.
        void LineHud()
        {
            if(cast!=Cast.Fighting || fight==null) return; float x=Width/2-110,y=Height/2+54; Fill(new Rect(x-4,y-4,228,30),Ebony); Fill(new Rect(x,y,220,9),new Color(1,1,1,.13f)); Fill(new Rect(x,y+14,220,8),new Color(1,1,1,.13f));
            float s=Mathf.Clamp01(fight.strain); Fill(new Rect(x,y,220*s,9),s>.78f?new Color(.90f,.28f,.16f):s>.55f?Gold:new Color(.52f,.70f,.42f)); Fill(new Rect(x,y+14,220*Mathf.Clamp01(1-fight.gap),8),new Color(.47f,.68f,.76f));
            Text(x-96,y-7,86,"Line",15,Ivory,false,TextAnchor.MiddleRight); Text(x-96,y+9,86,"Fish",15,Ivory,false,TextAnchor.MiddleRight);
        }
        void CheckFishing(System.Action<bool,string> require)
        {
            var was=(pos,face,state.minutes,state.selected,armed); const float dt=1f/30; armed=false; int slot=System.Array.FindIndex(state.bag,s=>s.item==Tool.Rod); if(slot<0) { slot=8; state.bag[8]=new Stack(Tool.Rod,1); } state.selected=slot; view.Equip(Tool.Rod,false); state.minutes=1100;
            float z=Country.CreekLine(20); pos=new(20,0,z-4.2f); var at=new Vector3(20,Angling.Level(Water.Creek),z); require(Angling.At(at.x,at.z)==Water.Creek,"creek to fish in"); int had=state.Count(Tool.Trout)+state.Count(Tool.Rainbow),landed=0;
            for(int go=0;go<4;go++)
            {
                Throw(at,Water.Creek); for(float t=0;t<60 && cast!=Cast.Biting && cast!=Cast.None;t+=dt) { castTime+=dt; Fish(dt,false,false); } require(cast==Cast.Biting,"a bite"); onHook=(go==3?Tool.Rainbow:Tool.Trout,10+go*14);
                Fish(dt,true,false); require(cast==Cast.Fighting,"hooked"); for(float t=0;t<90 && cast==Cast.Fighting;t+=dt) { castTime+=dt; Fish(dt,false,!fight.running && fight.strain<.85f); view.Angling(true,Float(),-1,fight?.strain??0,Tool.None,dt); }
                if(cast==Cast.Landing) { landed++; for(float t=0;t<3 && cast!=Cast.None;t+=dt) { castTime+=dt; Fish(dt,false,false); } } cast=Cast.None;
            }
            require(landed>=3 && state.Count(Tool.Trout)+state.Count(Tool.Rainbow)==had+landed && state.Fished==landed,"fish landed "+landed); view.Angling(false,default,0,0,Tool.None,1); (pos,face,state.minutes,state.selected,armed)=was; cooldown=0; view.Equip(tool,armed);
        }
    }
}
