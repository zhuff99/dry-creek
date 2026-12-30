using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        bool journal;
        string receipt="";
        static Vector3 BoardSpot => Street(-45.2f,6.45f);
        bool AtBoard => place==Place.Ranch && !riding && (pos-BoardSpot).sqrMagnitude<2.25f;
        int DeliveryLot => place==Place.Indoors?visiting:place==Place.Store?Town.Index(Kind.Store):-1;
        static readonly Posting[] rows={Posting.Story,Posting.Field,Posting.Barn};

        void OpenJournal()
        {
            ClosePanels(); journal=true; receipt=""; noticeUntil=0;
            view.Selection(null); HideCone(); Play("Menu8");
        }

        void MarkOrder(TownOrder order)
        {
            var step=order?.Door.Step;
            waypoint=step.HasValue?Street(step.Value.x,step.Value.z):BoardSpot;
            ClosePanels(); Play("Move1");
            Tell("Marked    /    "+(order?.Door.name??"Notice board beside the sheriff's office"),5);
        }

        void OrderAction(Posting row)
        {
            var order=state.Offer(row);
            if(order==null || state.Paid(row)) return;
            if(!state.Signed(row))
            {
                if(!AtBoard || !state.Sign(row)) return;
                receipt="Signed for "+order.Customer+". Bring "+order.quantity+" × "+order.Goods+" to "+order.Door.name+".";
                Play("Accept4");
                return;
            }
            int pay=state.Payment(row);
            if(!state.Deliver(row,DeliveryLot)) return;
            receipt=order.Customer+" paid $"+pay+"."+(row==Posting.Story?
                "   Daily orders now earn an extra $"+state.TownBonus+".":"   Come back tomorrow for more work.");
            view.Equip(tool,armed);
            Play("Success4");
        }

        void JournalShortcut()
        {
            int active=0; bool here=false;
            foreach(var row in rows)
            {
                if(!state.Signed(row)) continue;
                active++;
                var order=state.Offer(row);
                if(DeliveryLot==Town.Index(order.destination) && order.Door.Open(state.minutes) && state.InStock(order)>=order.quantity) here=true;
            }
            var r=new Rect(Width-211,120,187,32);
            Fill(r,here?new Color(.09f,.32f,.29f):r.Contains(Event.current.mousePosition)?new Color(.42f,.26f,.16f):Ebony);
            Text(r.x+14,r.y+2,24,"J",15,Gold,true);
            Text(r.x+38,r.y+2,145,here?"Deliver here":active==0?"Town journal":"Town orders    "+active,15,Ivory);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)) OpenJournal();
        }

        void JournalHud()
        {
            Fill(new Rect(0,0,Width,Height),new Color(.045f,.027f,.04f,.60f));
            float x=Width/2-478,y=Height/2-300;
            Frame(x,y,956,600);
            Text(x+26,y+14,440,AtBoard?"Dry Creek Notice Board":"Ranch Journal",28,Gold,true);
            Text(x+460,y+19,330,"Day "+state.day+"     /     "+Clock()+"     /     $"+state.cash,17,Ivory,false,TextAnchor.MiddleRight);
            if(Button(new(x+808,y+16,122,37),"Close","J")) { ClosePanels(); return; }
            Text(x+27,y+60,890,"Deliveries    "+state.townDeliveries+"        •        Story    "+state.townChapter+" / "+RanchState.Chapters+
                "        •        Daily bonus    $"+state.TownBonus+"        •        Daily orders last four days",16,Muted);

            foreach(var row in rows)
            {
                float top=y+100+134*(int)row;
                bool story=row==Posting.Story, signed=state.Signed(row);
                Color ink=story?Gold:Ocean;
                Fill(new Rect(x+26,top,904,125),new Color(.195f,.14f,.115f));
                Fill(new Rect(x+26,top,3,125),ink);
                float left=x+45;
                string category=story?"STORY":row==Posting.Field?"FIELD":"BARN";
                if(state.Paid(row))
                {
                    Text(left,top+19,760,category+"    /    "+(story?"COMPLETE":"PAID"),15,ink,true);
                    Text(left,top+53,840,story?"The crew knows your name. Your $"+state.TownBonus+" daily bonus is permanent.":
                        "Delivery settled. A fresh notice goes up at dawn.",19,Ivory);
                    continue;
                }
                var order=state.Offer(row);
                bool here=DeliveryLot==Town.Index(order.destination);
                int amount=state.InStock(order);
                bool ready=amount>=order.quantity;
                var hours=order.Door.Hours;
                string deadline=story?"No deadline":!signed?"Posted today":state.Due(row)==state.day?"Due today":"Due day "+state.Due(row);
                Text(left,top+6,495,category+"    /    "+(signed?"SIGNED":"OPEN")+"     •     "+deadline,13,ink,true);
                Text(left,top+30,480,order.title,21,Ivory,true);
                Text(left,top+62,506,order.note,14,Ivory);
                Text(left,top+90,512,order.Customer+"    /    "+order.Door.name+"    /    "+ClockTime(hours.from)+" – "+ClockTime(hours.to),14,Muted);
                float stock=x+558;
                Fill(new Rect(stock,top+17,1,91),new Color(.48f,.34f,.22f));
                GUI.DrawTexture(new Rect(stock+10,top+12,44,44),Icon(order.item==Tool.None?Tool.HaySeed:order.item));
                Text(stock+60,top+20,127,order.Goods+" × "+order.quantity,16,Ivory,true);
                Text(stock+17,top+58,159,(order.item==Tool.None?"In loft    ":"In pack    ")+amount+" / "+order.quantity,15,ready?Ocean:Muted);
                Text(stock+17,top+85,160,"Pays    $"+state.Payment(row),17,Gold,true);
                float right=x+754;
                bool can=signed?here && ready && order.Door.Open(state.minutes):AtBoard;
                string label=!signed?(AtBoard?"Accept":"Sign in town"):!ready?"Need "+(order.quantity-amount)+" more":
                    !here?"Ready to take":!order.Door.Open(state.minutes)?"Closed":"Deliver";
                var action=new Rect(right,top+21,157,39);
                if(can)
                {
                    Fill(action,action.Contains(Event.current.mousePosition)?new Color(.18f,.47f,.40f):new Color(.10f,.33f,.29f));
                    if(GUI.Button(action,GUIContent.none,GUIStyle.none)) { OrderAction(row); return; }
                }
                Text(right,top+25,157,label,16,can?Ivory:Muted,true,TextAnchor.MiddleCenter);
                bool board=!signed && !AtBoard;
                if(Button(new(right,top+67,157,38),board?"Mark board":"Mark door","›")) { MarkOrder(board?null:order); return; }
            }
            string help=AtBoard?"Accept work here. Take the goods inside the listed building, then press J to deliver.":
                "Sign at the board by the sheriff's office. Press J inside the customer's building to deliver.";
            Text(x+28,y+507,900,receipt==""?help:receipt,16,receipt==""?Ivory:Ocean);
            Fill(new Rect(x+28,y+544,900,1),new Color(.48f,.34f,.22f));
            if(AtBoard)
            {
                Text(x+28,y+553,730,notices[noticeTalk],14,Muted);
                if(Button(new(x+771,y+550,159,36),"Next notice","›")) noticeTalk=(noticeTalk+1)%notices.Length;
            }
            else Text(x+28,y+553,900,"Mark a destination to follow the compass outside. Deliveries use your backpack or hayloft.",15,Muted);
        }
    }
}
