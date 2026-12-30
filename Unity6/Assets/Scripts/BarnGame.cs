using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        bool ledger;
        int salePen=-1;
        Livestock naming;
        string animalName="";
        bool focusName;
        Vector3 barnEntry,barnFace;
        string barnMessage="";
        float barnUntil;
        int heartPen=-1;
        float heartUntil;

        // Point to the front door. The footprint extends two tiles either side and three north.
        void SiteBarn(int doorX,int doorZ,bool click)
        {
            var origin=state.At(doorX-2,doorZ);
            var door=new Vector3(doorX,0,doorZ);
            bool nearby=(pos-door).sqrMagnitude<=49;
            bool outside=Mathf.Abs(pos.x-doorX)>2.75f || pos.z<doorZ-.75f || pos.z>doorZ+3.75f;
            string reason=state.Barn!=null?"One barn per ranch":
                !nearby?"Stand within 7 tiles of the front door":
                !outside?"Step outside the barn footprint":
                !state.OpenGround(doorX-2,doorZ,RanchState.BarnWidth,RanchState.BarnDepth)?"Clear 5 × 4 tiles of bare ground":
                state.wood<RanchState.BarnWood || state.stone<RanchState.BarnStone?
                    "Wood "+state.wood+"/18     Stone "+state.stone+"/6":
                state.energy<2?"Rest before building":"";
            bool ready=reason=="" && state.CanBuild(origin);
            if(nearby) view.Preview(origin??new Plot{x=doorX-2,z=doorZ},ready);
            target=ready?"Barn    /    Left click to build    •    18 wood, 6 stone":"Barn    /    "+reason;
            if(!click || cooldown>0) return;
            if(!ready || !state.Construct(origin)) { Play("Cancel2"); Tell(reason); return; }
            view.Structure(origin); view.Selection(null); view.Swing(); Play("Success4");
            state.plan=Piece.Fence; cooldown=.4f;
            Tell("Barn built! Press E beside it to enter, then L to buy animals.",6);
        }

        bool NearBarn(bool press)
        {
            var barn=state.Barn;
            if(barn==null) return false;
            float x=Mathf.Clamp(pos.x,barn.x-.5f,barn.x+Plans.Width(barn)-.5f),z=Mathf.Clamp(pos.z,barn.z-.5f,barn.z+Plans.Depth(barn)-.5f);
            if((new Vector3(x,0,z)-pos).sqrMagnitude>2.2f) return false;
            prompt="E    Enter barn    /    "+state.herd.Count+" of 6 animals";
            if(press)
            {
                barnEntry=pos;
                barnFace=(pos-new Vector3(x,0,z)).normalized;
                if(barnFace.sqrMagnitude<.1f) barnFace=Vector3.back;
                Door(Place.Barn,new(0,0,-3.55f),Vector3.forward);
                if(state.herd.Count==0) Tell("Press L to buy a calf or chick.",6);
            }
            return true;
        }

        bool InsideBarn(bool press)
        {
            if(pos.z< -3.86f && Mathf.Abs(pos.x)<1.15f)
            {
                prompt="E    Step outside";
                if(press) Door(Place.Ranch,barnEntry,barnFace);
                return press;
            }
            if(state.Outside)
            {
                prompt="Herd grazing    /    P    Call in    /    L    Ledger";
                if(press) OpenLedger();
                return press;
            }
            int row=Mathf.Clamp(1-Mathf.RoundToInt(pos.z/3.16f),0,2);
            int pen=pos.x<0?row:row+3;
            var a=state.InPen(pen);
            if(Mathf.Abs(pos.x)<.43f)
            {
                prompt="L    Barn ledger    /    Walk to either rail to tend an animal";
                if(press) OpenLedger();
            }
            else if(a==null)
            {
                prompt=pen<3?"E    Empty stall    /    Buy a calf":"E    Empty nest    /    Buy a chick";
                if(press) OpenLedger();
            }
            else
            {
                prompt=(a.petted?"Petted   ":"E    Pet   ")+a.name+"    /    "+a.Kind+"    /    "+CareLabel(a);
                if(press) PetAnimal(a);
            }
            return press;
        }

        static string CareLabel(Livestock a) => !a.fed && !a.watered?"Needs feed and water":
            !a.fed?"Needs feed":!a.watered?"Needs water":"Fed and watered";

        void OpenLedger()
        {
            ClosePanels(); ledger=true; barnUntil=0; noticeUntil=0; Play("Menu8");
        }
        void BarnNote(string message,bool success=true)
        {
            if(ledger) { barnMessage=message; barnUntil=Time.time+3; }
            else Tell(message,3);
            Play(success?"Move1":"Cancel2");
        }

        bool BarnKeys()
        {
            if(Input.GetKeyDown(KeyCode.P)) { TurnOut(); return true; }
            if(Input.GetKeyDown(KeyCode.L))
            {
                if(ledger) ClosePanels(); else OpenLedger();
                return true;
            }
            if(!ledger)
            {
                if(Input.GetKeyDown(KeyCode.F)) TendHerd(true);
                if(Input.GetKeyDown(KeyCode.R)) TendHerd(false);
                if(Input.GetKeyDown(KeyCode.G)) Gather();
                if(!state.Outside && Input.GetMouseButtonDown(0))
                {
                    foreach(var animal in state.herd)
                    {
                        var center=cam.WorldToScreenPoint(view.PenPosition(animal.pen)+Vector3.up*(animal.Cow?.84f:.45f));
                        if(Vector2.Distance(center,Input.mousePosition)<(animal.Cow?55:41)*Scale)
                        { PetAnimal(animal); break; }
                    }
                }
                return false;
            }
            if(Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab)) ClosePanels();
            return true;
        }

        void Purchase(bool cow,int pen=-1)
        {
            var error=state.PurchaseError(cow);
            if(error!="") { BarnNote(error,false); return; }
            var animal=state.BuyAnimal(cow,pen);
            if(animal==null) return;
            salePen=-1; Play("Coin2");
            BarnNote(animal.name+" has arrived. Feed and water your new "+animal.Kind.ToLower()+" today.");
            view.Draw(state,pos,face,false,false,0);
        }

        void PetAnimal(Livestock a)
        {
            if(!state.Pet(a)) { BarnNote(a.name+" has already been petted today.",false); return; }
            view.Affection(a.pen); heartPen=a.pen; heartUntil=Time.time+1.3f;
            BarnNote(a.name+" enjoyed the attention."); Play("Bonus3");
        }

        void TendHerd(bool feed)
        {
            int left=feed?state.Hungry:state.Thirsty;
            if(left==0) { BarnNote(state.herd.Count==0?"Buy a calf or chick first.":"All taken care of.",false); return; }
            int done=state.Tend(feed);
            if(done==0) BarnNote(feed?"Cut brush with the scythe or buy feed in the ledger.":"Bring a filled watering can.",false);
            else
            {
                Play(feed?"Grass2":"Water10");
                BarnNote((feed?"Fed ":"Watered ")+done+(left>done?"    /    "+(left-done)+" still waiting":"    /    All done"));
                view.Equip(tool,false);
            }
            view.Draw(state,pos,face,false,false,0);
        }

        void Gather()
        {
            int milk=state.Ready(Tool.Milk),eggs=state.Ready(Tool.Egg);
            if(milk+eggs==0) { BarnNote("Adults produce overnight after feed and water.",false); return; }
            int count=state.CollectProduce();
            if(count==0) BarnNote("Make room in your backpack. Produce stays here.",false);
            else
            {
                BarnNote("Collected "+(milk-state.Ready(Tool.Milk))+" milk and "+(eggs-state.Ready(Tool.Egg))+" eggs"+
                    (count<milk+eggs?"    /    Pack full":""));
                view.Equip(tool,false); Play("Bonus3");
            }
        }
    }
}
