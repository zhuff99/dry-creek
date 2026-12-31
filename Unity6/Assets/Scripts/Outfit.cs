using System;

namespace DryCreek
{
    // Where a thing is worn. Part of the save format, like Tool.
    public enum Worn { Hat,Scarf,Shirt,Vest,Trousers,Boots,Belt,Sidearm }

    public sealed class Garment
    {
        public readonly Tool item; public readonly Worn slot; public readonly int color,price; public readonly Townsfolk.Hat hat; public readonly Wear wear; public readonly string note;
        public Garment(Tool item,Worn slot,int color,int price,string note,Townsfolk.Hat hat=Townsfolk.Hat.None,Wear wear=Wear.Vest) { this.item=item; this.slot=slot; this.color=color; this.price=price; this.note=note; this.hat=hat; this.wear=wear; }

        // In the order of Tool, starting at the trail hat.
        public static readonly Garment[] All={
            new(Tool.TrailHat,Worn.Hat,0x966b44,40,"Sweat-stained, and shaped to your head.",Townsfolk.Hat.Rancher),
            new(Tool.BlackHat,Worn.Hat,0x3a3236,60,"Beaver felt. People step aside for it.",Townsfolk.Hat.Rancher),
            new(Tool.FlatHat,Worn.Hat,0x7d7468,50,"A flat crown and a level brim, for level heads.",Townsfolk.Hat.Flat),
            new(Tool.Bowler,Worn.Hat,0x5a3f30,45,"Stays on at a gallop, they say.",Townsfolk.Hat.Bowler),
            new(Tool.StrawHat,Worn.Hat,0xd9bb6a,18,"Cool, light, and the hens like it.",Townsfolk.Hat.Straw),
            new(Tool.RedScarf,Worn.Scarf,0x923f2f,10,"Keeps the dust out."),
            new(Tool.BlueScarf,Worn.Scarf,0x35588a,10,"Indigo cotton, washed soft."),
            new(Tool.GoldScarf,Worn.Scarf,0xd39a34,14,"You can be found in a dust storm."),
            new(Tool.WorkShirt,Worn.Shirt,0x586969,24,"Mended twice at the elbow."),
            new(Tool.LinenShirt,Worn.Shirt,0xe9e0cc,30,"For church, or for getting beans on."),
            new(Tool.FlannelShirt,Worn.Shirt,0x9c3a30,28,"Warm red flannel, double stitched."),
            new(Tool.GreyShirt,Worn.Shirt,0x7f8a8e,22,"Hides the trail better than most."),
            new(Tool.LeatherVest,Worn.Vest,0x634332,45,"Good hide, with two small pockets."),
            new(Tool.BlackVest,Worn.Vest,0x35303a,40,"Black wool with brass buttons."),
            new(Tool.SackCoat,Worn.Vest,0x6f5741,75,"Brown wool, cut square. Respectable.",wear:Wear.Sack),
            new(Tool.Duster,Worn.Vest,0xb39a72,110,"Oiled canvas down to the knee.",wear:Wear.Frock),
            new(Tool.Denims,Worn.Trousers,0x384a68,32,"Riveted at the pockets."),
            new(Tool.Buckskins,Worn.Trousers,0xb18652,48,"Soft, tough, and slow to dry."),
            new(Tool.BlackTrousers,Worn.Trousers,0x3b363c,36,"Black wool. Mind the hens."),
            new(Tool.BrownBoots,Worn.Boots,0x7c4428,55,"Tall riding boots, well broken in."),
            new(Tool.BlackBoots,Worn.Boots,0x352b2d,65,"Polished. For now."),
            new(Tool.TanBelt,Worn.Belt,0x8a4f2a,50,"A holster on the right, and loops for cartridges."),
            new(Tool.BlackBelt,Worn.Belt,0x3a2c28,60,"Black harness leather with a brass buckle."),
            new(Tool.Revolver,Worn.Sidearm,0x9aa0a6,0,"Six shots. It was your grandfather's.")};
        public static Garment Of(Tool item) => item>=Tool.TrailHat && (int)(item-Tool.TrailHat)<All.Length?All[item-Tool.TrailHat]:null;
        public static Tool[] Starting() => new[]{Tool.TrailHat,Tool.RedScarf,Tool.WorkShirt,Tool.LeatherVest,Tool.Denims,Tool.BrownBoots,Tool.TanBelt,Tool.Revolver};
        public const int Slots=8;
        public static readonly string[] SlotNames={"Hat","Bandana","Shirt","Vest","Trousers","Boots","Gun belt","Sidearm"};

        // What somebody in these clothes looks like. Underneath it all is a suit of red flannels.
        public static Look Dress(Tool[] worn)
        {
            const int flannels=0xb4513f; Garment At(Worn slot) => Of(worn[(int)slot]);
            var r=Figures.Rancher; var k=new Look{skin=r.skin,hair=r.hair,eyes=r.eyes,style=r.style,beard=r.beard};
            Garment hat=At(Worn.Hat),scarf=At(Worn.Scarf),shirt=At(Worn.Shirt),vest=At(Worn.Vest),trousers=At(Worn.Trousers),boots=At(Worn.Boots),belt=At(Worn.Belt);
            if(hat!=null) { k.hat=hat.hat; k.brim=hat.color; }
            k.cloth=scarf?.color??r.cloth; k.throat=scarf!=null?Throat.Bandana:Throat.Open;
            k.shirt=shirt?.color??flannels; k.pants=trousers?.color??flannels;
            k.wear=vest?.wear??Wear.Shirt; k.coat=vest?.color??r.coat;
            k.braces=k.leather=vest==null && trousers!=null;
            k.boots=boots?.color??Model.Mix(flannels,0xfff4e0,.25f); k.tall=boots!=null; k.sock=boots==null; k.drawers=trousers==null;
            if(belt!=null) { k.holster=true; k.belt=belt.color; }
            return k;
        }
    }

    public partial class RanchState
    {
        // What the rancher has on, by Worn. Saves from before this started in the usual clothes.
        public Tool[] worn=Garment.Starting();
        public Tool Wearing(Worn slot) => worn[(int)slot];
        public bool Armed => Wearing(Worn.Sidearm)!=Tool.None && Wearing(Worn.Belt)!=Tool.None;
        public string GunError => Wearing(Worn.Sidearm)==Tool.None?"Your revolver is not on you.":Wearing(Worn.Belt)==Tool.None?"You need a gun belt to carry that.":"";

        // Anything that isn't what it should be is taken off.
        public void TidyClothes()
        {
            if(worn==null || worn.Length!=Garment.Slots) { worn=Garment.Starting(); return; }
            for(int i=0;i<worn.Length;i++) if(worn[i]!=Tool.None && (Garment.Of(worn[i])==null || (int)Garment.Of(worn[i]).slot!=i)) worn[i]=Tool.None;
        }

        // Out of the pack and on. What was there before goes back where the new one came from.
        public bool PutOn(int index)
        {
            var g=Garment.Of(bag[index].item); if(g==null || bag[index].count<1) return false;
            var old=worn[(int)g.slot]; worn[(int)g.slot]=g.item; bag[index]=old==Tool.None?default:new Stack(old,1); return true;
        }
        // Off, and into the pack. An index below 0 means the first place that is free.
        public bool TakeOff(Worn slot,int index=-1)
        {
            var item=Wearing(slot); if(item==Tool.None) return false;
            if(index<0 || bag[index].count>0)
            {
                if(index>=0 && Garment.Of(bag[index].item)?.slot==slot) return PutOn(index);
                // The hotbar is for tools, so look past it first.
                index=-1; for(int i=0;i<bag.Length && index<0;i++) { int k=(i+9)%bag.Length; if(bag[k].count==0) index=k; }
                if(index<0) return false;
            }
            bag[index]=new Stack(item,1); worn[(int)slot]=Tool.None; return true;
        }
        // Off, and out of the pack altogether.
        public Stack Shed(Worn slot) { var item=Wearing(slot); worn[(int)slot]=Tool.None; return item==Tool.None?default:new Stack(item,1); }

        public bool Has(Tool garment) => Array.IndexOf(worn,garment)>=0 || Own(garment) || Array.Exists(chest,s=>s.item==garment) || drops.Exists(d=>d.stack.item==garment);
        public string TailorError(Tool garment) => Garment.Of(garment)==null || Garment.Of(garment).price==0?"Unavailable":Has(garment)?"You have one":Room(garment)==0?"Your backpack is full":cash<Garment.Of(garment).price?"Not enough cash":"";
        public bool BuyGarment(Tool garment)
        {
            if(TailorError(garment)!="") return false;
            cash-=Garment.Of(garment).price;
            // Leave the hotbar for tools when there is room below it.
            for(int i=9;i<bag.Length;i++) if(bag[i].count==0) { bag[i]=new Stack(garment,1); return true; }
            return Add(garment,1);
        }
    }
}
