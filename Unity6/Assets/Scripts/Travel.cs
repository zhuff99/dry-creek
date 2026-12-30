using System.Collections.Generic;
using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        static readonly Vector3 Bedside=new(-1.79f,0,1.23f);
        static readonly Vector3 trunk=new(-1.91f,0,2.91f);
        Vector3 storagePoint;
        Plot storageAnchor;
        readonly int[] conversations=new int[4];
        readonly HashSet<Loose> justDropped=new();
        readonly List<Transform> pickups=new();

        void Change(Place next,Vector3 point,Vector3 direction)
        {
            layingPasture=false;
            ClosePanels();
            place=next; pos=point; face=direction; sprinting=false;
            if(Rooms.Inside(next)) riding=false;
            if(riding)
            {
                state.horse.area=next; state.horse.x=pos.x; state.horse.z=pos.z;
                state.horse.heading=Mathf.Atan2(face.x,face.z)*Mathf.Rad2Deg;
            }
            else { called=spooked=0; stray=HorseAt; }
            pace=riding?direction*4:Vector3.zero;
            armed=aiming=false; last=null; target=prompt="";
            fade=capture?0:.24f;
            HideCone();
            HorseTick(0);
            view.Show(place,pos,face);
            view.Equip(tool,false);
            justDropped.Clear();
            Parcels(false);
            if(place==Place.Town) Stroll();
            view.Draw(state,pos,face,false,false,0);
        }

        void Door(Place next,Vector3 destination,Vector3 direction)
        {
            Play("Hit2");
            noticeUntil=0;
            Change(next,destination,direction);
        }

        void Stroll()
        {
            for(int i=0;i<4;i++)
            {
                var actor=view.Person(i);
                actor.gameObject.SetActive(state.minutes<1200);
                float t=state.minutes*.026f+i*2;
                actor.position=new(-11+i*7+Mathf.Sin(t)*1.74f,0,.21f+Mathf.Cos(t*2)*1.53f);
                var look=actor.position-pos;
                actor.rotation=look.sqrMagnitude<4 && look.sqrMagnitude>.01f?
                    Quaternion.LookRotation(look):Quaternion.Euler(0,-58*Mathf.Cos(t),0);
            }
        }

        bool Interact(bool press)
        {
            prompt="";
            if(place==Place.Barn) return InsideBarn(press);
            if(Rooms.Inside(place))
            {
                if(pos.z< -2.25f && Mathf.Abs(pos.x)<1.3f)
                {
                    bool home=place==Place.Cabin;
                    prompt=home?"E    Step outside":"E    Main Street";
                    if(press)
                    {
                        if(place==Place.Cellar) Door(Place.Cabin,trapdoor,Vector3.back);
                        else if(home) Door(Place.Ranch,new(-4.6f,0,.32f),Vector3.back);
                        else Door(Place.Town,new(MainStreet.Door(place==Place.Store?1:3),0,2.6f),Vector3.back);
                    }
                }
                else if(place==Place.Cabin)
                {
                    if(state.expanded && (pos-trapdoor).sqrMagnitude<.93f)
                    {
                        prompt="E    Descend to cheese cellar";
                        if(press) Door(Place.Cellar,new(0,0,-2.82f),Vector3.forward);
                    }
                    else if((pos-trunk).sqrMagnitude<1.9f)
                    {
                        prompt="E    Open storage chest";
                        if(press) { storagePoint=trunk; storing=backpack=true; Play("Menu8"); }
                    }
                    else if(Vector3.Distance(pos,new(-3.72f,0,1.43f))<2.32f)
                    {
                        prompt=state.CanSleep?"E    Sleep and save":"Bedtime at 8 PM    /    Hold T to wait";
                        if(press && state.CanSleep) Dawn();
                        else if(press) Tell("It's too early to sleep.");
                    }
                    else if(Vector3.Distance(pos,new(-3.42f,0,-2.77f))<1.86f)
                    {
                        prompt="E    Organize backpack";
                        if(press) { backpack=true; Play("Menu8"); }
                    }
                }
                else if(place==Place.Cellar && pos.z>-.59f)
                {
                    prompt="E    Age cheese at the counter";
                    if(press) OpenStation(state.cellar);
                }
                else if(pos.z>-.59f)
                {
                    bool open=RanchState.Open(place,state.minutes);
                    prompt=open ? place==Place.Store?"E    Trade with Amos":"E    Hire Elias" : "Closed for the day";
                    if(press && open) { shopping=true; noticeUntil=0; Play("Accept4"); }
                }
                return press && prompt!="";
            }
            if(place==Place.Town)
            {
                if(pos.x< -21.1f && Mathf.Abs(pos.z)<1.65f)
                { Door(Place.Ranch,new(RanchLand.Edge-1.3f,0,0),Vector3.left); return true; }
                if(riding) { NearHorse(press); return press; }
                if(Mathf.Abs(Mathf.Abs(pos.x)-19.43f)<1.48f && Mathf.Abs(pos.z-1.47f)<1.53f)
                {
                    prompt="E    Read the sign";
                    if(press) Tell(pos.x<0?"West    /    The river ranch":"East    /    Badlands road washed out");
                    return press;
                }
                if(pos.x< -17) prompt="West along the road    /    Home";
                else if(pos.x>18) prompt="Badlands road washed out";
                int i=MainStreet.NearestDoor(pos.x);
                if(pos.z>2 && Mathf.Abs(pos.x-MainStreet.Door(i))<1.4f)
                {
                    Place shop=i==1?Place.Store:Place.Workshop;
                    bool open=(i==1 || i==3) && RanchState.Open(shop,state.minutes);
                    prompt=open?"E    "+MainStreet.Signs[i]:MainStreet.Signs[i]+
                        (i==1?"    /    6 AM to 8 PM":i==3?"    /    8 AM to 6 PM":"    /    Closed");
                    if(press && open)
                    {
                        if(armed) Tell("Press Q to holster your revolver first.");
                        else Door(shop,new(0,0,-2.77f),Vector3.forward);
                    }
                    return press;
                }
                if(NearHorse(press) || NearLivery(press)) return press;
                for(int j=0;j<4;j++)
                {
                    var neighbor=view.Person(j);
                    if(!neighbor.gameObject.activeSelf || (neighbor.position-pos).sqrMagnitude>3) continue;
                    prompt="E    Talk to "+MainStreet.Folk[j];
                    if(press) Tell(MainStreet.Folk[j]+"    /    "+MainStreet.Lines[j][armed?3:conversations[j]++%3],5);
                    break;
                }
                return press;
            }
            if(pos.x>RanchLand.Exit && Mathf.Abs(pos.z)<1.65f)
            { Door(Place.Town,new(-20.12f,0,0),Vector3.right); return true; }
            if(NearHorse(press)) return press;
            if(NearProduction(press)) return press;
            if(NearBarn(press)) return press;
            int px=Mathf.RoundToInt(pos.x),pz=Mathf.RoundToInt(pos.z);
            for(int x=px-3;x<=px+2;x++)
            for(int z=pz-3;z<=pz+2;z++)
            {
                var shed=state.At(x,z);
                if(shed?.piece!=Piece.Shed) continue;
                var center=new Vector3(x+.5f,0,z+.5f);
                if((center-pos).sqrMagnitude>4.86f) continue;
                prompt="E    Field shed    /    Cabin storage";
                if(press)
                {
                    storageAnchor=shed; storagePoint=center;
                    storing=backpack=true; view.Selection(null); Play("Menu8");
                }
                return press;
            }
            if(Vector3.Distance(pos,cabin)<1.68f)
            {
                bool fix=!armed && tool==Tool.Hammer && state.damage>0;
                prompt="E    Enter home"+(state.damage>0?"    /    "+state.damage+" damage":"")+(fix?"    F    Mend":"");
                if(press) Door(Place.Cabin,new(0,0,-2.8f),Vector3.forward);
                else if(fix && (Input.GetKeyDown(KeyCode.F) || (Input.GetMouseButtonDown(0) && !PointerOnHud() && CabinClick())))
                {
                    if(state.Mend(null)) { view.Damage(state.damage); Play("Impact3"); view.Swing(); }
                    else Tell("Mending costs 1 wood and 2 energy.");
                    return true;
                }
            }
            else if(Vector3.Distance(pos,crate)<1.95f)
            {
                int price=state.bag[state.selected].Value;
                prompt=(price>0?"E    Ship "+RanchState.Names[(int)tool]+" $"+price+"    /    ":"")+
                    "Shift + E    Ship harvest $"+state.Value;
                if(press)
                {
                    int value=Shift?state.Ship():state.Sell(state.selected,true,true);
                    Tell(value>0?"Shipping tonight   +$"+value:"Select a stack to ship or use Shift + E.");
                    if(value>0) { Play("Coin2"); view.Equip(tool,armed); }
                }
            }
            else if(RanchLand.AtWater(pos.x,pos.z) || Vector3.Distance(pos,well)<2.04f)
            {
                bool available=RanchLand.AtWater(pos.x,pos.z) || state.well;
                prompt=available ? "E    Fill watering can" : "Well collapsed    /    Visit the carpenter in town";
                if(available && press)
                {
                    if(!state.Own(Tool.Water)) Tell("Retrieve your watering can.");
                    else { state.water=RanchState.Capacity; Play("Water9"); Tell("Can filled."); }
                    return true;
                }
            }
            else if(Vector3.Distance(pos,new(13.42f,0,1.34f))<1.64f || Vector3.Distance(pos,new(-1.21f,0,4.92f))<1.64f)
            {
                prompt="E    Read the sign";
                if(press) Tell(pos.x>10?"East    /    Dry Creek, 4 miles":"North    /    River crossing and fresh water");
            }
            else if(pos.x>9 && Mathf.Abs(pos.z)<1.6f || Vector3.Distance(pos,wagon)<3) prompt="East along the road    /    Main Street";
            return press && prompt!="";
        }

        bool CabinClick()
        {
            var bounds=new Bounds(cabin+new Vector3(0,1.5f,2.98f),new Vector3(5.1f,3.1f,3.6f));
            return bounds.IntersectRay(cam.ScreenPointToRay(Input.mousePosition));
        }

        void Drop(Stack stack,Vector3 location,bool leaveFirst)
        {
            if(stack.count==0) return;
            var d=new Loose { stack=stack,area=place,x=location.x,z=location.z };
            state.drops.Add(d);
            if(leaveFirst) justDropped.Add(d);
        }

        void Parcels(bool collect=true)
        {
            int n=0;
            for(int i=state.drops.Count-1;i>=0;i--)
            {
                var d=state.drops[i];
                if(d.area!=place) continue;
                var at=new Vector3(d.x,0,d.z);
                if((at-pos).sqrMagnitude>1) justDropped.Remove(d);
                else if(collect && !justDropped.Contains(d) && state.Add(d.stack.item,d.stack.count))
                {
                    state.drops.RemoveAt(i); Play("Bonus3"); view.Equip(tool,armed);
                    Tell("Picked up "+RanchState.Names[(int)d.stack.item]+"  × "+d.stack.count);
                    continue;
                }
                if(n==pickups.Count)
                {
                    var m=new Model();
                    m.Box(0,.19f,0,.4f,.29f,.31f,0xd19243);
                    m.Box(0,.19f,0,.11f,.31f,.32f,0xffdd81);
                    m.Box(0,.19f,0,.41f,.31f,.06f,0xffdd81);
                    pickups.Add(view.Make("Parcel",m,at,view.World,2));
                }
                var item=pickups[n++];
                item.gameObject.SetActive(true);
                item.position=at+Vector3.up*(.13f+.072f*Mathf.Sin(Time.time*3));
            }
            for(;n<pickups.Count;n++) pickups[n].gameObject.SetActive(false);
        }

        void Build(Plot p,Vector3 delta)
        {
            bool saw=tool==Tool.Saw, exists=p.piece!=Piece.None;
            view.Selection(new(){p});
            bool clearOfPlayer=delta.magnitude>=.84f;
            if(state.plan==Piece.Shed) clearOfPlayer=Mathf.Max(Mathf.Abs(delta.x+.5f),Mathf.Abs(delta.z+.5f))>1.23f;
            if(saw && !exists) view.Preview(p,clearOfPlayer && state.CanBuild(p));
            p=state.Anchor(p);
            target=exists?p.piece+"    /    "+(3-p.broken)+" of 3    /    "+(saw?"X to remove":"Hammer to mend"):
                saw?state.plan+"    /    "+RanchState.Lumber(state.plan)+" wood    /    B to change":"Hammer    /    Click a damaged structure";
            if(cooldown>0) return;
            bool wasOut=state.Outside;
            if(saw && exists && (Input.GetKeyDown(KeyCode.X) || Input.GetMouseButtonDown(2)))
            {
                if(p.piece==Piece.Barn && state.herd.Count>0)
                { Tell("Sell your animals before removing the barn."); return; }
                string blocked=state.RemovalError(p);
                if(blocked!="") { Tell(blocked); return; }
                if(!state.Dismantle(p)) { Tell("Make room for reclaimed materials."); return; }
            }
            else if(!Input.GetMouseButtonDown(0)) return;
            else if(saw)
            {
                if(!clearOfPlayer || !state.Construct(p))
                { Tell(state.plan==Piece.Shed?"Clear a 2 × 2 site and step aside. Requires 12 wood.":"Choose bare ground away from your feet. Check wood and energy."); return; }
            }
            else if(tool!=Tool.Hammer || !state.Mend(p))
            { Tell("Mending needs a hammer, damage, 1 wood and 2 energy."); return; }
            if(wasOut && !state.Outside) Tell("Pasture opened. The herd is safe in the barn.");
            view.Selection(null); view.Structure(p); view.Swing(); Play("Impact3"); cooldown=.32f;
        }
    }
}
