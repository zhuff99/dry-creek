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
        readonly HashSet<Loose> justDropped=new();
        readonly List<Transform> pickups=new();

        void Change(Place next,Vector3 point,Vector3 direction)
        {
            layingPasture=false;
            ClosePanels();
            place=next; pos=point; face=direction; sprinting=false;
            jumpTime=0; view.jump=default;
            view.braced=false; filling=false; trigger=0;
            if(Rooms.Inside(next)) riding=false;
            if(riding)
            {
                state.horse.area=next; state.horse.x=pos.x; state.horse.z=pos.z;
                state.horse.heading=Mathf.Atan2(face.x,face.z)*Mathf.Rad2Deg;
            }
            else { called=spooked=0; stray=HorseAt; }
            pace=riding?direction*4:Vector3.zero;
            groundSpeed=0; footVelocity=Vector3.zero; winded=false;
            armed=aiming=false; last=null; target=prompt="";
            fade=capture?0:.24f;
           
            HorseTick(0);
            view.Show(place,pos,face);
            if(Outdoors && !title && !prefs.overhead) view.SetFollow(true,pos,face);
            view.Equip(tool,false);
            justDropped.Clear();
            Parcels(false);
            if(Outdoors || next==Place.Indoors) Stroll();
            if(Outdoors) { country=OnRanch?"River Ranch":InTown?"Dry Creek":""; }
            view.Draw(state,pos,face,false,false,0);
        }

        void Door(Place next,Vector3 destination,Vector3 direction)
        {
            Play("Hit2");
            noticeUntil=0;
            Change(next,destination,direction);
        }

        bool Interact(bool press)
        {
            prompt="";
            if(place==Place.Barn) return InsideBarn(press);
            if(Rooms.Inside(place))
            {
                if(pos.z< -2.25f-Rooms.Deep(place) && Mathf.Abs(pos.x)<1.3f)
                {
                    bool home=place==Place.Cabin;
                    prompt=home || place==Place.Indoors?"E    Step outside":"E    Main Street";
                    if(press)
                    {
                        if(place==Place.Cellar) Door(Place.Cabin,trapdoor,Vector3.back);
                        else if(home) Door(Place.Ranch,new(-4.6f,0,.32f),Vector3.back);
                        else LeaveTownRoom();
                    }
                }
                else if(place==Place.Cabin)
                {
                    if((pos-new Vector3(2.96f,0,2.49f)).sqrMagnitude<4.5f)
                    {
                        prompt="E    Cook at the hearth";
                        if(press) OpenKitchen();
                    }
                    else if(state.expanded && (pos-trapdoor).sqrMagnitude<.93f)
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
                else if(place==Place.Indoors)
                {
                    int who=NearestPerson(2.2f);
                    if(AtCounter() && Town.Lots[visiting].Open(state.minutes) && !(Shift && who>=0))
                    {
                        prompt="E    Food & drinks"+(who>=0?"    /    Shift + E    Talk to "+Townsfolk.All[who].name:"");
                        if(press) OpenDining();
                    }
                    else if(who>=0) TalkTo(who,press);
                }
                else if(place==Place.Cellar && pos.z>-.59f)
                {
                    prompt="E    Age cheese at the counter";
                    if(press) OpenStation(state.cellar);
                }
                else if(pos.z>-.59f+Rooms.Deep(place))
                {
                    bool open=RanchState.Open(place,state.minutes);
                    string trade=place==Place.Store?"Trade":place==Place.Smithy?"Improve a tool":"Hire";
                    prompt=open ? "E    Talk to "+Townsfolk.All[Keeper].name+"    /    Shift + E    "+trade : "Closed for the day";
                    if(open) Sitting(Keeper);
                    if(press && open) { if(Shift) { shopping=true; noticeUntil=0; Play("Accept4"); } else OpenTalk(Keeper); }
                }
                return press && prompt!="";
            }
            if(InTown) return InTownKeys(press);
            if(!OnRanch) return Countryside(press);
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
            else if(Vector3.Distance(pos,well)<2.04f)
            {
                if(state.well) { DrinkAtWell(press); return press; }
                prompt="Well collapsed    /    Visit the carpenter in town";
            }
            else if(RanchLand.AtWater(pos.x,pos.z))
            {
                prompt="E    Fill watering can";
                if(press)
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
            else if(pos.x>9 && Mathf.Abs(pos.z)<1.6f || Vector3.Distance(pos,wagon)<3) prompt="East along the road    /    Town, 4 miles";
            return press && prompt!="";
        }

        bool CabinClick()
        {
            var bounds=new Bounds(cabin+new Vector3(0,1.5f,2.98f),new Vector3(5.1f,3.1f,3.6f));
            return bounds.IntersectRay(cam.ScreenPointToRay(Pointer));
        }

        void Drop(Stack stack,Vector3 location,bool leaveFirst)
        {
            if(stack.count==0) return;
            // Nothing gets left on somebody else's floor.
            if(place==Place.Indoors) { state.Add(stack.item,stack.count); Tell("Not in here."); return; }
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
                var at=new Vector3(d.x,0,d.z); float level=Outdoors?Country.Ground(d.x,d.z):0;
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
                item.position=at+Vector3.up*(level+.13f+.072f*Mathf.Sin(Time.time*3));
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
            if(delta.sqrMagnitude>.01f) face=delta.normalized;
            view.Selection(null); view.Structure(p); view.Swing(); Play("Impact3"); cooldown=.32f;
        }
    }
}
