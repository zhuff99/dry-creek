using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        enum BuildAction { Place, Move, Paint, Reclaim }
        static readonly Piece[][] shelves={
            new[]{Piece.Fence,Piece.Gate,Piece.Pasture,Piece.Barn,Piece.Shed,Piece.Silo,Piece.Trough},
            new[]{Piece.Dairy,Piece.Mill,Piece.Smokehouse,Piece.Cannery,Piece.Workshop},
            new[]{Piece.Dirt,Piece.Gravel,Piece.Boards,Piece.Flowers,Piece.Lantern,Piece.Hitch,Piece.Bench,Piece.Arbor}
        };
        static readonly string[] shelfNames={"Ranch","Trade","Yard","Home"};
        static readonly string[] actions={"Build","Move","Paint","Reclaim"};
        bool designing,brushDown;
        Vector3 focus;
        float zoom=21,angle;
        BuildAction action;
        int shelf=1,turn,swatch=2;
        Plot lift,confirmRemove;
        Piece planKind=Piece.Dairy;
        string planHint="";
        bool canPlace;

        void BeginBuild()
        {
            if(!state.freedom && !state.Own(Tool.Saw)) { Tell("Bring your saw to start construction."); return; }
            ClosePanels(); armed=aiming=layingPasture=false; view.Equip(tool,false);
            designing=true; focus=pos; angle=-8; zoom=21;
            noticeUntil=0; view.Blueprint(true);
            ChoosePlan(planKind);
            view.Survey(focus,zoom,angle);
        }

        void EndBuild()
        {
            view.Blueprint(false); designing=false; lift=confirmRemove=null;
            view.Equip(tool,false); view.Draw(state,pos,face,false,false,0);
            noticeUntil=0; target=prompt=""; cooldown=.23f;
        }

        void ChoosePlan(Piece k)
        {
            planKind=k; brushDown=false; turn=0; action=BuildAction.Place; lift=confirmRemove=null;
            for(int i=0;i<shelves.Length;i++) if(System.Array.IndexOf(shelves[i],k)>=0) shelf=i;
            planHint=Plans.Info(k).note;
        }

        void HomeView()
        {
            shelf=3; action=BuildAction.Place; lift=confirmRemove=null;
            focus=new(-4.6f,1.48f,3.79f); angle=-15; zoom=17; canPlace=true;
            planHint="Choose a roof color or upgrade the farmhouse.";
        }

        void DesignTick(float dt)
        {
            if(Input.GetKeyDown(KeyCode.B)) { EndBuild(); return; }
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
            {
                if(lift!=null || confirmRemove!=null) { lift=confirmRemove=null; turn=0; }
                else EndBuild();
                return;
            }
            var dir=Quaternion.Euler(0,angle,0);
            focus+=dir*Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")),1)*dt*(Shift?19:9);
            focus.x=Mathf.Clamp(focus.x,-RanchLand.Edge,RanchLand.Edge); focus.z=Mathf.Clamp(focus.z,RanchLand.South,RanchLand.North);
            if(Input.GetKeyDown(KeyCode.C)) { if(shelf==3) HomeView(); else { focus=pos; angle=-8; } }
            if(Input.GetKey(KeyCode.Q)) angle-=dt*70;
            if(Input.GetKey(KeyCode.E)) angle+=dt*70;
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*1.6f,10,36);
            view.Survey(focus,zoom,angle,shelf==3);
            view.HidePlan();
            if(shelf==3) return;
            if(Input.GetKeyDown(KeyCode.R) && (lift!=null || action==BuildAction.Place && planKind!=Piece.Pasture)) turn=(turn+1)%4;
            if(!Input.GetMouseButton(0)) brushDown=false;
            if(Input.mousePosition.x<357*Scale || Input.mousePosition.y<91*Scale || Input.mousePosition.y>Screen.height-80*Scale)
            { brushDown=false; return; }
            var ray=cam.ScreenPointToRay(Input.mousePosition);
            if(!new Plane(Vector3.up,0).Raycast(ray,out float distance)) return;
            var point=ray.GetPoint(distance);
            var hit=action!=BuildAction.Place && lift==null?view.StructureUnder(ray):null;
            int x=hit?.x??Mathf.RoundToInt(point.x),z=hit?.z??Mathf.RoundToInt(point.z);
            bool click=Input.GetMouseButtonDown(0);
            if(click) brushDown=true;
            DesignAt(x,z,click,brushDown && !click);
        }

        void DesignAt(int x,int z,bool click,bool drag=false)
        {
            if(action!=BuildAction.Place && lift==null)
            {
                var selected=state.Anchor(state.At(x,z));
                canPlace=selected!=null && selected.piece!=Piece.None;
                planHint="Point at the base of a structure to "+actions[(int)action].ToLower()+" it";
                if(!canPlace) return;
                var kind=selected.piece;
                view.ShowPlan(kind,selected.x,selected.z,selected.turn,true,true);
                string label=Plans.Info(kind).name;
                planHint=actions[(int)action]+"    /    "+label;
                if(action==BuildAction.Move)
                {
                    if(click) { lift=selected; turn=selected.turn; Play("Move1"); }
                    return;
                }
                if(action==BuildAction.Paint)
                {
                    canPlace=Plans.Paintable(kind);
                    if(!canPlace) { planHint="Choose a structure or flower bed"; return; }
                    if((click || drag) && selected.paint!=swatch)
                    { selected.paint=swatch; view.Refresh(selected); Play("Grass2"); }
                    return;
                }
                string issue=state.RemovalError(selected);
                if(issue!="") { canPlace=false; planHint=issue; return; }
                bool simple=Plans.Brush(kind);
                if(!simple) planHint=confirmRemove==selected?"Click again to reclaim "+label:"Click twice to reclaim "+label;
                if(!click && !(simple && drag)) return;
                if(!simple && confirmRemove!=selected) { confirmRemove=selected; return; }
                if(!state.Dismantle(selected)) { Tell("Make room for the reclaimed materials."); return; }
                confirmRemove=null;
                view.Structure(selected); Play("Impact3"); return;
            }
            var k=lift==null?planKind:lift.piece;
            var info=Plans.Info(k);
            int w=info.Width(turn),d=info.Depth(turn);
            x-=(w-1)/2; z-=(d-1)/2;
            string reason=state.SiteError(k,x,z,turn,lift);
            if(!Plans.Walkable(k) && pos.x>x-.69f && pos.x<x+w-.31f && pos.z>z-.69f && pos.z<z+d-.31f)
                reason="Move the rancher out of the way";
            canPlace=reason=="";
            planHint=canPlace?(lift==null?"Place ":"Relocate ")+info.name+"    /    "+w+" × "+d:reason;
            view.ShowPlan(k,x,z,turn,canPlace,false);
            if(!click && !(drag && lift==null && Plans.Brush(k))) return;
            if(!canPlace) { if(click) Play("Cancel2"); return; }
            bool grazing=state.Outside;
            if(!state.PlacePiece(k,x,z,turn,0,lift)) return;
            if(lift!=null) view.Structure(lift);
            view.Structure(state.At(x+(w-1)/2,z+(d-1)/2));
            if(grazing && !state.Outside) Tell("Pasture opened. The herd returned to the barn.");
            Play(Plans.Brush(k)?"Impact3":"Success4");
            lift=null; view.HidePlan();
        }

        void DesignHud()
        {
            float x=18,y=Height/2-342;
            Frame(x,y,324,684);
            Text(x+15,y+11,291,"Construction",26,Gold,true);
            Text(x+15,y+48,300,"Wood "+state.wood+"    Stone "+state.stone+"    Fiber "+state.fiber+"    Energy "+(int)state.energy,15,Ivory);
            bool Tab(Rect r,string name,bool active)
            {
                Fill(r,active?Gold:r.Contains(Event.current.mousePosition)?new Color(.39f,.28f,.18f):new Color(.25f,.18f,.14f));
                Text(r.x,r.y+5,r.width,name,15,active?Ebony:Ivory,true,TextAnchor.MiddleCenter);
                return GUI.Button(r,GUIContent.none,GUIStyle.none);
            }
            for(int i=0;i<4;i++)
                if(Tab(new(x+14+i*75,y+88,71,38),shelfNames[i],shelf==i))
                {
                    if(i==3) HomeView();
                    else { if(shelf==3) { focus=pos; zoom=21; } ChoosePlan(shelves[i][0]); }
                }
            if(shelf==3)
            {
                Text(x+16,y+151,295,"Farmhouse roof",21,Gold,true);
                Swatches(x+17,y+201,true);
                Text(x+16,y+275,295,"Porch & cheese cellar",20,Ivory,true);
                Text(x+16,y+316,292,"Add porch rails, flowers and a dormer.",15,Muted);
                Text(x+16,y+346,292,"Enter through the hatch by the bed.",15,Muted);
                Text(x+16,y+376,292,"Age cheese for 24 hours to sell for $140.",15,Muted);
                if(!state.expanded)
                {
                    if(Button(new(x+15,y+438,294,46),"Upgrade","14 wood    8 stone"))
                    {
                        if(state.UpgradeHouse()) { view.RefreshHouse(); Play("Success4"); }
                        else Tell("Bring 14 wood and 8 stone.");
                    }
                }
                else Text(x+16,y+440,292,"Upgrade complete",20,Ocean,true);
            }
            else
            {
                for(int i=0;i<4;i++)
                    if(Tab(new(x+14+i*75,y+136,71,37),actions[i],action==(BuildAction)i))
                    { action=(BuildAction)i; turn=0; lift=confirmRemove=null; brushDown=false; }
                if(action==BuildAction.Place)
                {
                    int j=0;
                    foreach(var k in shelves[shelf])
                    {
                        var info=Plans.Info(k);
                        var r=new Rect(x+14,y+187+46*j++,296,41);
                        bool selected=k==planKind;
                        Fill(r,selected?new Color(.18f,.36f,.31f):r.Contains(Event.current.mousePosition)?new Color(.38f,.26f,.18f):new Color(.245f,.172f,.14f));
                        if(selected) Fill(new Rect(r.x,r.y,4,r.height),Ocean);
                        Text(r.x+10,r.y+6,149,info.name,16,Ivory,true);
                        string price=info.kit==Tool.None?info.Cost:state.Count(info.kit)+" in pack";
                        Text(r.x+152,r.y+6,135,price,14,Gold,false,TextAnchor.MiddleRight);
                        if(GUI.Button(r,GUIContent.none,GUIStyle.none)) ChoosePlan(k);
                    }
                    Text(x+15,y+558,300,Plans.Info(planKind).note,14,Muted);
                    Text(x+15,y+588,300,Plans.Brush(planKind)?"Hold and drag to lay a row.":"Left click to build on bare ground.",15,Ivory);
                }
                else
                {
                    Text(x+16,y+204,300,action==BuildAction.Paint?"Paint color":action==BuildAction.Move?"Move a structure":"Reclaim materials",21,Gold,true);
                    if(action==BuildAction.Paint) Swatches(x+17,y+258,false);
                    string[] tips=action==BuildAction.Paint?new[]{"Click or drag over structures.","The first swatch restores original colors.","Paint the farmhouse from Home."}:
                        action==BuildAction.Move?new[]{"Click the base, then the new site.","R rotates. Right click cancels.","Animals and orders stay with the building."}:
                        new[]{"Click twice to reclaim buildings.","Drag to lift paths, fences and flowers.","Collect orders and empty troughs first."};
                    for(int i=0;i<tips.Length;i++) Text(x+16,y+327+i*35,297,tips[i],15,Ivory);
                }
            }
            if(Button(new(x+14,y+625,296,42),"Return to ranch","B")) EndBuild();
            float mid=(Width+345)/2;
            Frame(mid-307,20,614,45);
            Text(mid-307,29,614,"TIME PAUSED      •      WASD  Pan      Q / E  Orbit      Wheel  Zoom      C  Center",15,Ivory,false,TextAnchor.MiddleCenter);
            Frame(mid-326,Height-76,652,53);
            Text(mid-318,Height-65,636,Time.time<noticeUntil?notice:planHint+(shelf!=3 && (action==BuildAction.Place || lift!=null) && (lift?.piece??planKind)!=Piece.Pasture?"     •     R   Rotate":""),17,canPlace?Ocean:Gold,true,TextAnchor.MiddleCenter);
        }

        void Swatches(float x,float y,bool home)
        {
            for(int i=0;i<5;i++)
            {
                var r=new Rect(x+i*59,y,52,46);
                Fill(r,(home?state.housePaint:swatch)==i?Ivory:Ebony);
                Fill(new Rect(r.x+4,y+4,44,38),Ink(RanchBuildings.Colors[i]));
                if(i==0) Text(r.x,r.y+8,r.width,"Reset",13,Ebony,true,TextAnchor.MiddleCenter);
                if(!GUI.Button(r,GUIContent.none,GUIStyle.none)) continue;
                if(home) { state.housePaint=i; view.RefreshHouse(); }
                else swatch=i;
            }
        }
    }
}
