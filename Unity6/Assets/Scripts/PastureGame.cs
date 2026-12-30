using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        bool layingPasture;

        void SitePasture(int x,int z,bool click)
        {
            bool nearby=(pos-new Vector3(x,0,z)).sqrMagnitude<=64;
            bool clear=state.OpenGround(x-3,z,RanchState.PastureWidth,RanchState.PastureDepth);
            string reason=!nearby?"Stand within 8 tiles of the gate":
                !clear?"Clear 7 × 6 bare tiles. The pen extends north.":
                Mathf.Abs(pos.x-x)<3.65f && pos.z>z-.7f && pos.z<z+5.7f?"Stand outside the fence line":
                state.wood<RanchState.PastureWood?"Wood    "+state.wood+" / "+RanchState.PastureWood:
                state.energy<10?"Rest until you have 10 energy":"";
            if(nearby) view.PreviewPasture(x,z,reason=="");
            target="Pasture    /    "+(reason==""?"Click to build    •    23 wood    •    10 energy":reason);
            if(!click || cooldown>0) return;
            if(reason!="" || !state.BuildPasture(x,z)) { Tell(reason); Play("Cancel2"); return; }
            view.Structure(state.At(x,z+2));
            view.Selection(null); view.Swing(); Play("Success4");
            layingPasture=false; cooldown=.43f;
            Tell("Pasture built. Press P beside the gate or in the barn to start daily grazing.",6);
        }

        void TurnOut(Plot gate=null)
        {
            string message=state.ToggleGrazing(gate);
            BarnNote(message,state.turnout || message.StartsWith("Herd indoors"));
            view.Draw(state,pos,face,false,false,0);
        }

        Plot NearbyGate()
        {
            Plot closest=null;
            float limit=5;
            int x=Mathf.RoundToInt(pos.x),z=Mathf.RoundToInt(pos.z);
            for(int dx=-2;dx<=2;dx++)
            for(int dz=-2;dz<=2;dz++)
            {
                var p=state.At(x+dx,z+dz);
                if(p?.piece!=Piece.Gate) continue;
                float d=(pos-RanchView.Spot(p)).sqrMagnitude;
                if(d<limit) { limit=d; closest=p; }
            }
            return closest;
        }

        bool PastureInput(bool overHud)
        {
            var gate=NearbyGate();
            if(gate!=null && Input.GetKeyDown(KeyCode.P)) { TurnOut(gate); return true; }
            if(!state.Outside || overHud) return false;
            foreach(var a in state.herd)
            {
                Vector3 at=view.PenPosition(a.pen);
                if((at-pos).sqrMagnitude>12.25f) continue;
                var screen=cam.WorldToScreenPoint(at+Vector3.up*(a.Cow?.61f:.31f));
                if(screen.z<0 || Vector2.Distance(screen,Input.mousePosition)>(a.Cow?37:23)*Scale) continue;
                target=a.name+"    /    "+CareLabel(a)+(a.petted?"    /    Petted":"    /    Click to pet");
                if(Input.GetMouseButtonDown(0)) PetAnimal(a);
                return true;
            }
            return false;
        }

        void PastureHint()
        {
            var gate=NearbyGate();
            if(gate==null) return;
            var field=state.FieldAt(gate);
            string label=field==null?"P    Check enclosure":state.Winter?"Winter    /    Herd indoors":
                state.minutes>=RanchState.Dusk?"Dusk    /    Herd indoors":
                "P    "+(field==state.grazing?"Call herd in":"Start grazing")+"    /    "+field.Fresh(state.day)+" grass";
            Frame(Width-278,Height-129,253,40);
            Text(Width-274,Height-123,245,label,15,Gold,false,TextAnchor.MiddleCenter);
        }
    }
}
