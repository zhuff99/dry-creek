using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace DryCreek
{
    // Talking with people: what they say, the choices underneath, and what each choice does.
    // Time keeps passing. The other person stays put and faces you until you part.
    public partial class RanchGame
    {
        int talk=-1,newsTurn,placeTurn; bool askedNews;
        string talkWords="",talkNote=""; float talkSince;
        List<Reply> replies=new(); Posting talkRow; Vector3? talkMark; string talkMarkName="";
        readonly Dictionary<int,Texture2D> portraits=new(); readonly Dictionary<int,Task<Model>> sittings=new();
        bool Talking => talk>=0;

        // The person behind the counter of a shop with one keeper.
        int Keeper => place==Place.Store?4:place==Place.Smithy?6:place==Place.Workshop?5:-1;
        Vector3? Speaker => talk==Conversations.Gus?view.Gus.gameObject.activeSelf?view.Gus.position:(Vector3?)null:
            talk==Keeper?new Vector3(0,0,.9f+Rooms.Deep(place)):talk>=0?view.Seen(talk):null;

        void OpenTalk(int who)
        {
            ClosePanels(); talk=who; noticeUntil=0; target=""; askedNews=false; newsTurn=placeTurn=0; talkMark=null;
            bool again=state.Knows(who); state.Meet(who,state.Heard(who));
            string hello=who==Conversations.Gus?again?"Back again? Mind the pan, it's just how I like it.":"Name's Gus. Sit, if you can find a rock that isn't mine.":
                Keeper==who?again?ShopGreeting(who):Townsfolk.All[who].lines[0]:
                Townsfolk.Say(who,state.minutes,view.now[who],false,again?1+conversations[who]++%3:0);
            view.Selection(null); Play("Menu8"); Answer(hello); FaceSpeaker();
        }
        string ShopGreeting(int who) => who==4?state.minutes<720?"Morning. Mind the step, I've just swept it.":"Afternoon. Have a look about, take your time.":
            who==6?"Stand clear of the sparks. What do you need?":"Come in, come in. Don't lean on that, it isn't dry.";
        void FaceSpeaker()
        {
            var at=Speaker; if(!at.HasValue) return;
            var gap=at.Value-pos; gap.y=0; if(gap.sqrMagnitude>.01f && !riding) face=gap.normalized;
            view.Converse(at,pos);
        }
        void CloseTalk()
        {
            if(talk<0) return;
            talk=-1; listenUntil=Time.time+.8f; view.Converse(null,pos);
        }

        // Shows what was said, with either the usual choices or the ones that go with it.
        void Answer(string words,string note="",params Reply[] next)
        {
            talkWords=words; talkNote=note; talkSince=Time.time; replies.Clear();
            view.Speak(talk,words.Length);
            if(next.Length>0) replies.AddRange(next);
            else replies.AddRange(Conversations.Menu(state,talk,DeliveryLot,askedNews));
        }
        static readonly Reply notNow=new(Ask.Back,"Maybe another time.");

        void Choose(int i)
        {
            if(talk<0 || i<0 || i>=replies.Count) return;
            var pick=replies[i]; Play("Move1");
            switch(pick.ask)
            {
                case Ask.Life: Answer(Conversations.Life(state,talk)); break;
                case Ask.News: askedNews=true; Answer(Conversations.News(state,talk,newsTurn++)); break;
                case Ask.Trains: Answer(Railroad.Next(state.minutes)); break;
                case Ask.Work:
                {
                    string words=Conversations.Work(state,talk,out var offer,out var lead);
                    if(offer.HasValue) { talkRow=offer.Value; Answer(words,Conversations.Terms(state,talkRow),new(Ask.Take,"I'll see to it.",talkRow),notNow); break; }
                    if(lead==null) { Answer(words); break; }
                    var door=lead.Door.Step; talkMark=Street(door.x,door.z); talkMarkName=lead.Door.name;
                    bool mine=Conversations.Owes(state,talk,out var row) && state.Signed(row);
                    Answer(words,mine?Conversations.Terms(state,row):"",new(Ask.Mark,mine?"Remind me where to bring it.":"Where would I find them?"),new(Ask.Back,"Good to know."));
                    break;
                }
                case Ask.Take:
                {
                    if(!state.Sign(pick.row)) { Answer("Somebody has seen to it already. Thank you, though."); break; }
                    var order=state.Offer(pick.row); Play("Accept4");
                    Answer("Much obliged. Bring it to "+Conversations.Lower(order.Door.name)+" when you have it all.",Conversations.Terms(state,pick.row)); break;
                }
                case Ask.Deliver:
                {
                    var order=state.Offer(pick.row); int pay=state.Payment(pick.row);
                    if(!state.Deliver(pick.row,DeliveryLot)) { Answer("Hold on, that isn't all of it."); break; }
                    view.Equip(tool,armed); Play("Success4");
                    Answer(order.who==talk?"You came through. Here's what I promised, and I won't forget it.":"I'll see "+order.Customer+" gets it. Here's your money, all counted.",
                        "+ $"+pay+(pick.row==Posting.Story?"    /    Daily orders now pay $"+state.TownBonus+" more":"")); break;
                }
                case Ask.Places:
                {
                    int site=Conversations.Place(state,talk,placeTurn++,out string words);
                    if(site<0) { Answer(words); break; }
                    talkMark=SiteSpot(site); talkMarkName=Country.Sites[site].name;
                    Answer(words,"",new(Ask.Mark,"Mark it on my map."),new(Ask.Places,"Anywhere else?"),new(Ask.Back,"I'll keep it in mind.")); break;
                }
                case Ask.Mark:
                    waypoint=talkMark; Answer(Outdoors?"There. Follow your compass and you can't miss it.":"There. Follow your compass once you're outside.","Marked    /    "+talkMarkName); break;
                case Ask.Doctor:
                {
                    int bill=state.DoctorBill;
                    if(state.SeeDoctor()) { Play("Coin2"); Answer("Hold still. There. You'll have a scar to tell lies about.","Health restored    /    − $"+bill); }
                    else Answer("Money first is a poor way to run a practice, but I do have to eat. Come back when you've got it.","Costs $"+bill+"    /    You have $"+state.cash);
                    break;
                }
                case Ask.Bounty: { bool all=state.GangGone; int pay=state.CollectBounty(); Play("Coin2"); Answer(all?"All five? Then the stage runs on time this month. Sign here. And thank you.":"That's some of them. The rest will be sore about it. Here's what I can pay.","+ $"+pay); break; }
                case Ask.Wares: ShowWares(); break;
                case Ask.Leave: ClosePanels(); break;
                default: Answer("Anything else?"); break;
            }
            if(Talking) FaceSpeaker();
        }

        // Opens whatever they sell, if they are where they sell it.
        void ShowWares()
        {
            var kind=Conversations.Shop(talk);
            if(!kind.HasValue) { Answer("Sold the last bottle in the next town over. There's more coming on the evening train. There's always more on the evening train."); return; }
            int lot=Town.Index(kind.Value);
            if(kind==Kind.Stable)
            {
                if(state.minutes>=LiveryOpen && state.minutes<LiveryClose && Outdoors && !riding && (pos-liveryGate).sqrMagnitude<196) { OpenLivery(); return; }
                talkMark=liveryGate;
            }
            else
            {
                if(talk==Keeper && RanchState.Open(place,state.minutes)) { ClosePanels(); shopping=true; Play("Accept4"); return; }
                if(kind==Kind.Tailor && AtTailor && Town.Lots[lot].Open(state.minutes)) { OpenTailor(); return; }
                if(AtEatery && visiting==lot && Town.Lots[lot].Open(state.minutes)) { OpenDining(); return; }
                var step=Town.Lots[lot].Step; talkMark=Street(step.x,step.z);
            }
            talkMarkName=Town.Lots[lot].name;
            Answer(Conversations.ShopHours(talk),"",new(Ask.Mark,"Mark the door for me."),new(Ask.Back,"I'll come by."));
        }

        // Runs every frame while you are talking. True when a key was meant for the conversation.
        bool TalkKeys()
        {
            if(Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)) { ClosePanels(); return true; }
            for(int i=0;i<replies.Count;i++)
                if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)) || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1+i))) { Choose(i); return true; }
            return false;
        }
        // They wait for you, and the talk ends if either of you walks off.
        void HoldTalk()
        {
            if(!Talking) return;
            TakePortrait(); var at=Speaker; float gap=at.HasValue?new Vector2(at.Value.x-pos.x,at.Value.z-pos.z).magnitude:99;
            if(gap>(talk==Keeper?4.6f:3.8f)) { CloseTalk(); return; }
            if(talk<Townsfolk.All.Length) { listener=talk; listenUntil=Time.time+1; }
            view.Converse(at,pos);
        }

        // Sculpted off to one side as you walk up, then photographed once between frames.
        void Sitting(int who)
        {
            if(who!=Townsfolk.All.Length-1 && !portraits.ContainsKey(who) && !sittings.ContainsKey(who)) sittings[who]=Task.Run(()=>Figures.Bust(who==Conversations.Gus?Figures.Gus:Townsfolk.Looks[who]));
        }
        bool portraitsReal=true;
        void TakePortrait()
        {
            if(talk<0) return;
            if(portraitsReal!=prefs.realistic) { portraitsReal=prefs.realistic; portraits.Clear(); sittings.Clear(); }
            if(portraits.ContainsKey(talk)) return;
            var taken=view.Portrait(talk,236,284); if(taken) { photos.Add(taken); portraits[talk]=taken; return; }
            Sitting(talk); if(!sittings.TryGetValue(talk,out var figure) || !figure.IsCompleted) return;
            sittings.Remove(talk); Texture2D whole=null;
            Pictures(take => whole=take(figure.Result,Quaternion.Euler(-4,0,0)*Quaternion.Euler(0,-22,0)),380);
            Texture2D bust=null;
            if(whole)
            {
                // Head and shoulders, without the rest.
                const int wide=236,tall=284; bust=new Texture2D(wide,tall,TextureFormat.RGBA32,true){name="Portrait",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
                bust.SetPixels(whole.GetPixels(190-wide/2,378-tall,wide,tall)); bust.Apply(true); photos.Remove(whole); Destroy(whole); photos.Add(bust);
            }
            portraits[talk]=bust;
        }

        void TalkHud()
        {
            const float w=1000,h=212; float x=Width/2-w/2,y=Height-h-24,side=132;
            Frame(x,y,w,h);
            var card=new Rect(x+18,y+20,side,side+22); Fill(card,new Color(.36f,.25f,.17f)); Fill(new Rect(card.x+3,card.y+3,card.width-6,card.height-6),new Color(.74f,.58f,.40f));
            if(portraits.TryGetValue(talk,out var photo) && photo) GUI.DrawTexture(new Rect(card.x+3,card.y+3,card.width-6,card.height-6),photo,ScaleMode.ScaleAndCrop);
            float left=x+side+38,column=424;
            Text(left,y+14,column,Conversations.Name(talk),24,Gold,true); Text(left,y+44,column,Conversations.Job(talk),14,Muted);
            float shown=Mathf.Clamp01((Time.time-talkSince)*5+(capture?1:0));
            Passage(new Rect(left,y+70,column,110),talkWords,18,new Color(Ivory.r,Ivory.g,Ivory.b,shown));
            if(talkNote!="") Text(left,y+h-35,column+10,talkNote,13,Ocean);
            float right=x+w-378; Fill(new Rect(right-14,y+18,1,h-36),new Color(.48f,.34f,.22f));
            for(int i=0;i<replies.Count;i++)
            {
                var r=new Rect(right,y+16+i*41,360,36); bool over=r.Contains(Event.current.mousePosition);
                Fill(r,over?new Color(.45f,.27f,.15f):new Color(.24f,.17f,.13f)); Fill(new Rect(r.x,r.y,3,r.height),over?Gold:new Color(.8f,.55f,.28f,.38f));
                Text(r.x+12,r.y+3,20,(i+1).ToString(),17,Gold,true); Text(r.x+36,r.y+3,r.width-44,replies[i].text,16,Ivory);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) { Choose(i); return; }
            }
            var bye=new Rect(right,y+h-31,360,24); bool leave=bye.Contains(Event.current.mousePosition);
            Text(bye.x+12,bye.y-2,24,"E",14,Gold,true); Text(bye.x+36,bye.y-2,300,"Goodbye",14,leave?Ivory:Muted);
            if(GUI.Button(bye,GUIContent.none,GUIStyle.none)) ClosePanels();
        }
        // Text over several lines.
        void Passage(Rect r,string words,int size,Color ink)
        {
            var style=new GUIStyle(GUI.skin.label){font=sans,fontSize=size,alignment=TextAnchor.UpperLeft,wordWrap=true,clipping=TextClipping.Clip}; style.normal.textColor=ink;
            GUI.Label(r,words,style);
        }
    }
}
