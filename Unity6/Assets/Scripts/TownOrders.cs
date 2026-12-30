using System;

namespace DryCreek
{
    public enum Posting { Story, Field, Barn }

    public sealed class TownOrder
    {
        public readonly string title, note;
        public readonly int who, quantity, pay;
        public readonly Kind destination;
        public readonly Tool item;
        public Lot Door => Town.Find(destination);
        public string Customer => Townsfolk.All[who].name;
        public string Goods => item==Tool.None?"Hay":RanchState.Names[(int)item];

        // Hay is stored in the hayloft, outside the backpack.
        public TownOrder(string title,int who,Kind destination,Tool item,int quantity,int pay,string note)
        {
            this.title=title; this.who=who; this.destination=destination;
            this.item=item; this.quantity=quantity; this.pay=pay; this.note=note;
        }
    }

    [Serializable]
    public struct TownTicket
    {
        public int taken,paid;
        public bool Valid(int day) => taken>=0 && taken<=day && paid>=0 && paid<=day &&
            (taken==0 || taken>paid && day-taken<4);
    }

    public partial class RanchState
    {
        // One continuing story and two independent daily notices. Keep the rotation order stable
        // because the date the player signed is what identifies a repeat order in an older save.
        static readonly TownOrder[] story={
            new("Supper for the crew",0,Kind.Cafe,Tool.Pintos,2,40,"The track crew stayed late. Two measures of beans will stretch my stew."),
            new("A word from Ada",10,Kind.Saloon,Tool.Egg,3,60,"Ada swears by your farm. Bring fresh eggs for the miners' breakfast."),
            new("The westbound run",19,Kind.Depot,Tool.Cheese,2,245,"Lottie sent you, did she? Pack two wheels of cheese for the westbound.")
        };
        static readonly TownOrder[] field={
            new("Corn for the counter",4,Kind.Store,Tool.Ear,2,85,"I sold my last ear this morning. Got any left from your harvest?"),
            new("Feed for the team",22,Kind.Feed,Tool.None,6,42,"Six bundles from your loft will keep the freight team fed."),
            new("Sunday supper",17,Kind.Church,Tool.Pintos,4,60,"There'll be a place at the table for every soul in town."),
            new("Cornbread for twelve",14,Kind.Hotel,Tool.Meal,2,135,"The miller's late and I've a full house. Can you grind some corn?")
        };
        static readonly TownOrder[] barn={
            new("A baker's favor",10,Kind.Saloon,Tool.Egg,2,35,"Fitch has a birthday coming. Don't tell him about the cake."),
            new("The school milk pail",18,Kind.School,Tool.Milk,2,70,"The children have been sharing one pail. Could you spare two?"),
            new("Butter for biscuits",0,Kind.Cafe,Tool.Butter,2,105,"The first pan came out dry. Your butter would save the second."),
            new("A parcel for the pass",19,Kind.Depot,Tool.Cheese,1,120,"The men up the line miss a good wedge of ranch cheese.")
        };
        public int townChapter, townDeliveries;
        public bool storySigned;
        public TownTicket fieldTicket,barnTicket;
        public int TownBonus => townChapter*5;
        public static int Chapters => story.Length;
        public bool ValidTown() => townChapter>=0 && townChapter<=Chapters && (!storySigned || townChapter<Chapters) &&
            townDeliveries>=townChapter && fieldTicket.Valid(day) && barnTicket.Valid(day);

        TownTicket Ticket(Posting row) => row==Posting.Field?fieldTicket:barnTicket;
        public bool Signed(Posting row) => row==Posting.Story?storySigned:Ticket(row).taken>0;
        public int Due(Posting row) => row==Posting.Story || !Signed(row)?0:Ticket(row).taken+3;
        public bool Paid(Posting row) => row==Posting.Story?townChapter==Chapters:Ticket(row).paid==day;
        public TownOrder Offer(Posting row)
        {
            if(row==Posting.Story) return townChapter==Chapters?null:story[townChapter];
            var pool=row==Posting.Field?field:barn;
            int date=Signed(row)?Ticket(row).taken:day;
            return pool[(date-1)%pool.Length];
        }
        public int InStock(TownOrder order) => order.item==Tool.None?hay:Count(order.item);
        public int Payment(Posting row) => Offer(row).pay+(row==Posting.Story?0:TownBonus);

        public bool Sign(Posting row)
        {
            if(Signed(row) || Paid(row)) return false;
            if(row==Posting.Story) storySigned=true;
            else if(row==Posting.Field) fieldTicket.taken=day;
            else barnTicket.taken=day;
            return true;
        }

        public bool Deliver(Posting row,int lot)
        {
            if(!Signed(row) || Paid(row) || row!=Posting.Story && day>Due(row)) return false;
            var order=Offer(row);
            if(lot!=Town.Index(order.destination) || !order.Door.Open(minutes) || InStock(order)<order.quantity) return false;
            if(order.item==Tool.None) hay-=order.quantity;
            else SetCount(order.item,Count(order.item)-order.quantity);
            cash+=Payment(row);
            townDeliveries++;
            if(row==Posting.Story) { storySigned=false; townChapter++; }
            else if(row==Posting.Field) fieldTicket=new TownTicket{paid=day};
            else barnTicket=new TownTicket{paid=day};
            return true;
        }

        string TownMorning()
        {
            int expired=0;
            if(Signed(Posting.Field) && day>Due(Posting.Field)) { fieldTicket=default; expired++; }
            if(Signed(Posting.Barn) && day>Due(Posting.Barn)) { barnTicket=default; expired++; }
            return expired>0?"   |   Town orders expired    "+expired:"";
        }
    }
}
