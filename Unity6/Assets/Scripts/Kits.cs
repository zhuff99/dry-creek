using System;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Real things: scanned rocks, stumps and cactus, trees with their own bark and leaves, and proper tools. The files are in
    // Resources/Wild. A model doesn't hold their triangles, only which one stands where, so thousands of them cost little.
    public enum Kit : byte
    {
        Oak1,Oak2,Oak3,Tall1,Fir1,Fir2,Fir3,Pine1,Pine2,Pine3,Snag1,Snag2,Snag3,Bush1,Bush2,Bush3,Bush4,Bush5,Bush6,
        Cactus1,Pear1,Stump1,Stump2,Log1,Log2,Rock1,Rock2,Rock3,Rock4,Rock5,Rock6,Rock7,Rock8,
        Turf1,Turf2,Turf3,Grass1,Grass2,Grass3,Grass4,Weed1,Weed2,Gazania1,Gazania2,Ursinia1,Ursinia2,Posy1,Posy2,Reed1,Reed2,Yucca1,Yucca2,Lily1,Lily2,
        Corn1,Corn2,Corn3,Corn4,Bean1,Bean2,Bean3,Bean4,Hay1,Hay2,
        // Things people made, at full size with their feet on the ground.
        Anvil,Bale,Barrel,Basket,Bedroll,Box,Boxes,Bucket,Campfire,Cart,Cask,Chair,Chest,Churn,Coach,Crate,Fruit,Grindstone,Handcart,Haycart,Kettle,Ladder,Lantern,
        Ore,Orecart,Outhouse,Timbers,Pump,Rifle,Rocker,Rod,Round,Sack,Seat,Skull,Stall,Stool,Table,Tent,Tray,Trout,Trunk,
        // Furniture.
        Armchair,Backbar,Barberchair,Barstool,Bed,Bellows,Billiards,Books,Bottle,Bowl,Bureau,Cabinet,Candle,Carver,Casket,Cat1,Cat2,Cell,Coffin,Counter,
        Cupboard,Desk,Drawers,Dresser,Dressform,Fern,Fireplace,Flask,Forge,Hutch,Ironbed,Ivy,Jug,Lamp,Longtable,Mantelclock,Mirror,Nightstand,
        Pedestal,Pew,Phial,Piano,Press,Range,Safe,Settee,Shelves,Sideboard,Sofa,Spinner,Stag,Stove,Tallclock,Tea,Treadle,Urn,
        Wagon,
        Hoe,Axe,Pick,Scythe,Hammer,Saw,Water
    }
    // Trees and bushes are one unit tall and stand on their feet. Grass, flowers and crops are the size they grew. Rocks and logs reach from -1 to 1 every way. Tools are full size.
    public readonly struct Stood
    {
        public readonly Kit kit; public readonly V at,size; public readonly float turn,pale; public readonly int tone;
        // Tone multiplies the colours of leaves, and is the colour a rock leans toward. Pale is for the bark of an aspen.
        public Stood(Kit kit,V at,float turn,V size,int tone,float pale) { this.kit=kit; this.at=at; this.turn=turn; this.size=size; this.tone=tone; this.pale=pale; }
    }
    public static class Kits
    {
        public const int Count=(int)Kit.Water+1;
        // Off until the models are loaded, and for the rule checks, which look at drawn triangles.
        public static bool Real;
        public static bool Tool(Kit k) => k is Kit.Rod or Kit.Trout || k>=Kit.Hoe;
        public static bool Prop(Kit k) => k>=Kit.Anvil && k<=Kit.Wagon;
        // How wide, high and deep the furniture was made.
        static readonly System.Collections.Generic.Dictionary<Kit,V> spans=new()
        {
            [Kit.Armchair]=new(.84f,1.05f,.75f),[Kit.Backbar]=new(3.78f,2.65f,.67f),[Kit.Barberchair]=new(.72f,1.42f,1.27f),[Kit.Barstool]=new(.49f,.75f,.49f),[Kit.Bed]=new(1.01f,.87f,2.25f),[Kit.Bellows]=new(1.60f,1.38f,.99f),[Kit.Billiards]=new(2.70f,1.04f,1.48f),
            [Kit.Books]=new(.55f,.24f,.16f),[Kit.Bottle]=new(.11f,.31f,.11f),[Kit.Bowl]=new(.32f,.10f,.32f),[Kit.Bureau]=new(1.57f,.80f,.64f),[Kit.Cabinet]=new(.99f,.98f,.51f),[Kit.Candle]=new(.11f,.24f,.11f),[Kit.Carver]=new(.67f,1.05f,.66f),
            [Kit.Casket]=new(.78f,2.05f,.55f),[Kit.Cell]=new(3.34f,2.60f,.16f),[Kit.Coffin]=new(.89f,.52f,2.05f),[Kit.Counter]=new(2.56f,1.12f,.99f),[Kit.Cupboard]=new(1.39f,1.90f,.90f),[Kit.Desk]=new(2.15f,.80f,.92f),
            [Kit.Drawers]=new(1.20f,.76f,.70f),[Kit.Dresser]=new(1.30f,.81f,.56f),[Kit.Dressform]=new(.41f,1.50f,.47f),[Kit.Fern]=new(.50f,1.15f,.54f),[Kit.Fireplace]=new(2.60f,2.51f,1.55f),[Kit.Flask]=new(.20f,.33f,.21f),[Kit.Forge]=new(1.86f,3.40f,1.49f),
            [Kit.Hutch]=new(.82f,2.10f,.59f),[Kit.Ironbed]=new(1.02f,1.31f,2.27f),[Kit.Ivy]=new(.62f,.75f,.59f),[Kit.Jug]=new(.31f,.24f,.19f),[Kit.Lamp]=new(.14f,.50f,.14f),[Kit.Longtable]=new(2.56f,.78f,.93f),
            [Kit.Mantelclock]=new(.42f,.20f,.15f),[Kit.Mirror]=new(.85f,1.30f,.05f),[Kit.Nightstand]=new(.54f,.66f,.55f),[Kit.Pedestal]=new(.38f,.76f,.38f),[Kit.Pew]=new(1.45f,1.05f,.57f),[Kit.Phial]=new(.12f,.20f,.04f),[Kit.Piano]=new(1.55f,1.28f,.57f),
            [Kit.Press]=new(1.05f,1.55f,.69f),[Kit.Range]=new(1.15f,.84f,.72f),[Kit.Safe]=new(.70f,1.10f,.92f),[Kit.Settee]=new(1.95f,1.02f,.63f),[Kit.Shelves]=new(1.40f,2.10f,.59f),[Kit.Sideboard]=new(1.94f,2.15f,.64f),
            [Kit.Sofa]=new(1.75f,.89f,.73f),[Kit.Spinner]=new(.53f,1.05f,1.11f),[Kit.Stag]=new(.54f,.95f,.80f),[Kit.Stove]=new(.55f,3.30f,.55f),[Kit.Tallclock]=new(.64f,2.25f,.44f),[Kit.Tea]=new(.92f,.17f,.48f),[Kit.Treadle]=new(1.05f,1.16f,.63f),
            [Kit.Urn]=new(.12f,.36f,.12f),[Kit.Table]=new(1.08f,.76f,.67f),[Kit.Round]=new(1.06f,.76f,1.06f),[Kit.Chair]=new(.42f,.92f,.52f),[Kit.Trunk]=new(1.53f,.68f,.95f),
            [Kit.Chest]=new(.82f,.53f,.45f),[Kit.Box]=new(1.18f,.50f,.58f),[Kit.Cask]=new(.73f,.90f,.73f),[Kit.Barrel]=new(.78f,.92f,.80f),[Kit.Bucket]=new(.24f,.36f,.22f),[Kit.Basket]=new(.97f,.30f,.77f),[Kit.Fruit]=new(.50f,.38f,.50f),
            [Kit.Sack]=new(.82f,.22f,.79f),[Kit.Stool]=new(.60f,.62f,.63f),[Kit.Seat]=new(1.55f,1.18f,.66f),[Kit.Bale]=new(1.05f,.37f,.63f),[Kit.Anvil]=new(.82f,.95f,.99f),[Kit.Boxes]=new(1.78f,1.35f,1.61f),[Kit.Crate]=new(.55f,.48f,1.21f),
            [Kit.Churn]=new(.34f,1.05f,.33f),[Kit.Kettle]=new(.25f,.24f,.25f),[Kit.Rifle]=new(1.15f,.24f,.07f)
        };
        public static V Span(Kit k) => spans[k];
        public static bool Rock(Kit k) => k>=Kit.Rock1 && k<=Kit.Rock8;
        public static bool Leafy(Kit k) => k<=Kit.Bush6;
        // Grass, flowers and crops: small, light, and gone again a short way off.
        public static bool Low(Kit k) => k>=Kit.Turf1 && k<=Kit.Hay2;
        public static bool Grassy(Kit k) => k>=Kit.Turf1 && k<=Kit.Grass4;
        public static bool Flower(Kit k) => k>=Kit.Gazania1 && k<=Kit.Posy2;
        static readonly float[] tall={.147f,.169f,.218f,.185f,.232f,.260f,.403f};
        // A tuft of grass of this height, some kind that grows that high, leaning toward this colour.
        public static void Grass(Model m,float x,float y,float z,float high,int color,float pick)
        {
            var kit=high<.19f?(Kit)((int)Kit.Turf1+(int)(pick*2.99f)):high<.42f?(Kit)((int)Kit.Turf3+(int)(pick*4.99f)):(Kit)((int)Kit.Grass2+(int)(pick*2.99f)); float k=high/tall[kit-Kit.Turf1];
            m.Put(kit,P(x,y,z),pick*47,P(k*1.12f,k,k*1.12f),color);
        }
        // A clump of flowers. No colour leaves the petals as they grew.
        public static void Flowers(Model m,float x,float y,float z,float size,float pick,int petals=0)
        {
            var kit=(Kit)((int)Kit.Gazania1+(int)(pick*5.99f)); if(kit is Kit.Gazania1 or Kit.Gazania2) size*=1.25f; m.Put(kit,P(x,y,z),pick*61,P(size,size,size),petals==0?0x808080:petals,petals==0?0:1);
        }

        // The highest twig of everything a bird sits on.
        static readonly V[] tops=
        {
            new(0.105f,1f,0.198f),
            new(-0.321f,1f,0.169f),
            new(-0.014f,1f,0.076f),
            new(0.163f,1f,-0.106f),
            new(0.026f,1f,0.047f),
            new(-0.015f,1f,-0.016f),
            new(0.061f,1f,-0.07f),
            new(0.004f,1f,0.067f),
            new(0.162f,1f,-0.034f),
            new(0.073f,1f,-0.089f),
            new(0.076f,1f,-0.348f),
            new(0.094f,1f,-0.055f),
            new(-0.044f,1f,0.039f)
        };
        public static V Top(Kit k) => k<=Kit.Snag3?tops[(int)k]:P(.01f,1,.03f);
        static V P(float x,float y,float z) => new(x,y,z);

        // How high each rock stands over a grid of its own box, measured from the scans. Nothing where it doesn't reach.
        const int Grid=20;
        static readonly byte[][] heights=Array.ConvertAll(new[]
        {
            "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"
        },Convert.FromBase64String);
        // From -1 to 1, or far below where there is no rock.
        public static float Height(Kit k,float x,float z)
        {
            var h=heights[k-Kit.Rock1]; float a=(x+1)*.5f*Grid-.5f,b=(z+1)*.5f*Grid-.5f; int i=(int)Math.Floor(a),j=(int)Math.Floor(b); float u=a-i,v=b-j,sum=0,weight=0;
            for(int q=0;q<2;q++) for(int p=0;p<2;p++)
            {
                int c=i+p,r=j+q; if(c<0 || r<0 || c>=Grid || r>=Grid || h[r*Grid+c]==0) continue;
                float w=(p==0?1-u:u)*(q==0?1-v:v); sum+=w*((h[r*Grid+c]-1)/127f-1); weight+=w;
            }
            return weight<.35f?-9:sum/weight;
        }
        // Which scan stands in for each cut of stone: lumps, ledges, shards, then river stones.
        static readonly Kit[] cuts=
        {
            Kit.Rock1,Kit.Rock4,Kit.Rock6,Kit.Rock8,Kit.Rock4,Kit.Rock1,Kit.Rock6,Kit.Rock3, Kit.Rock5,Kit.Rock3,Kit.Rock7,Kit.Rock5,Kit.Rock3,Kit.Rock7,
            Kit.Rock2,Kit.Rock1,Kit.Rock2,Kit.Rock6, Kit.Rock8,Kit.Rock5,Kit.Rock4,Kit.Rock8,Kit.Rock5,Kit.Rock6
        };
        public static Kit Cut(int kind) => cuts[kind];
        // A stone cut by planes doesn't fill its box, and neither may the scan that takes its place.
        public const float Fill=.95f;

        static readonly Kit[] tools={Kit.Hoe,Kit.Water,Kit.Axe,Kit.Pick,Kit.Scythe,Kit.Hammer,Kit.Saw};
        static readonly Tool[] of={DryCreek.Tool.Hoe,DryCreek.Tool.Water,DryCreek.Tool.Axe,DryCreek.Tool.Pick,DryCreek.Tool.Scythe,DryCreek.Tool.Hammer,DryCreek.Tool.Saw};
        public static bool Find(Tool tool,out Kit kit) { int i=Array.IndexOf(of,tool); kit=i<0?default:tools[i]; return i>=0; }
        // Old iron is rusty, plain iron is as it was scanned, and good steel is bright.
        public static int Wear(int level) => level==1?0x84715f:level==3?0xa4abb4:0x909090;
    }
}
