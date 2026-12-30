using System;
using System.Collections.Generic;

namespace DryCreek
{
    // What each kind of growth and rock takes to clear, and what it leaves behind.
    public static class Growth
    {
        public readonly struct Kind
        {
            public readonly string name; public readonly Tool tool,gives; public readonly int level,hits,count;
            public readonly bool solid,giant; public readonly float height;
            public Kind(string label,Tool with,int edge,int swings,Tool item,int amount,float tall,bool blocks=true,bool big=false)
            { name=label; tool=with; level=edge; hits=swings; gives=item; count=amount; height=tall; solid=blocks; giant=big; }
        }
        // In the order of Obstacle, which is also the order saves use.
        static readonly Kind[] kinds={
            default,
            new("Oak",Tool.Axe,1,3,Tool.Wood,3,2.45f), new("Rock",Tool.Pick,1,2,Tool.Stone,2,.65f), new("Brush",Tool.Scythe,1,1,Tool.Fiber,1,.65f,false),
            new("Sapling",Tool.Axe,1,1,Tool.Wood,1,1.3f,false), new("Pine",Tool.Axe,1,4,Tool.Wood,4,2.9f), new("Aspen",Tool.Axe,1,2,Tool.Wood,2,2.9f),
            new("Dead tree",Tool.Axe,1,2,Tool.Wood,2,1.9f), new("Old stump",Tool.Axe,2,4,Tool.Wood,4,.7f), new("Old oak",Tool.Axe,2,6,Tool.Wood,9,3.4f),
            new("Giant cottonwood",Tool.Axe,3,10,Tool.Wood,24,4.6f,true,true),
            new("Loose rocks",Tool.Pick,1,1,Tool.Stone,1,.35f,false), new("Sandstone slab",Tool.Pick,2,4,Tool.Stone,5,.7f), new("Boulder",Tool.Pick,2,6,Tool.Stone,8,1.2f),
            new("Rock outcrop",Tool.Pick,3,10,Tool.Stone,22,2.4f,true,true),
            new("Thicket",Tool.Scythe,2,3,Tool.Fiber,5,1.1f), new("Prickly pear",Tool.Scythe,1,2,Tool.Fiber,2,.75f,false)};
        public static int Count => kinds.Length;
        public static Kind Of(Obstacle o) => kinds[(int)o];
        public static bool Tree(Obstacle o) => o!=Obstacle.None && Of(o).tool==Tool.Axe;
        public static readonly string[] Edges={"","Worn","Iron","Steel"};
        public static string Edge(Tool t,int level) => Edges[level].ToLower()+" "+RanchState.Names[(int)t].ToLower();
        static string An(string word) => ("aeiou".IndexOf(word[0])>=0?"an ":"a ")+word;
        public static string Needs(Obstacle o) => "Needs "+An(Edge(Of(o).tool,Of(o).level));
    }

    public static class RanchGrowth
    {
        // The yard by the house stays easy, so a new ranch always has something to work with.
        public static bool Yard(int x,int z) => Math.Abs(x)<=14 && z>=-10;

        // Mixes the plain oaks, rocks and brush into everything that grows out here.
        public static Obstacle Vary(int x,int z,Obstacle plain)
        {
            if(Yard(x,z)) return plain;
            float n=RanchLand.Noise(x,z,51);
            bool west=x<0,south=z<RanchLand.Cross;
            switch(plain)
            {
                case Obstacle.Oak:
                    if(n<.15f) return Obstacle.Sapling;
                    if(n<.42f) return Obstacle.Oak;
                    if(n<.56f) return west?Obstacle.Pine:Obstacle.Snag;
                    if(n<.70f) return south || west?Obstacle.Aspen:Obstacle.Oak;
                    if(n<.77f) return Obstacle.Snag;
                    return n<.87f?Obstacle.Stump:Obstacle.Elder;
                case Obstacle.Stone:
                    if(n<.24f) return Obstacle.Rubble;
                    if(n<.62f) return Obstacle.Stone;
                    return n<.81f?Obstacle.Slab:Obstacle.Boulder;
                case Obstacle.Brush:
                    if(n<.50f) return Obstacle.Brush;
                    if(n<.59f) return Obstacle.Sapling;
                    if(n<.70f) return west && !south?Obstacle.Brush:Obstacle.Pear;
                    if(n<.80f) return Obstacle.Thicket;
                    // Every other tile, so there is always a way through on foot.
                    if((x+z)%2!=0) return Obstacle.Brush;
                    return n<.87f?west || south?Obstacle.Pine:Obstacle.Snag:n<.93f?west || south?Obstacle.Aspen:Obstacle.Slab:n<.97f?Obstacle.Stump:Obstacle.Elder;
            }
            return plain;
        }
    }

    public partial class RanchState
    {
        public int axeLevel=1,pickLevel=1,scytheLevel=1;
        public int Level(Tool t) => t==Tool.Axe?axeLevel:t==Tool.Pick?pickLevel:t==Tool.Scythe?scytheLevel:1;
        void SetLevel(Tool t,int level) { if(t==Tool.Axe) axeLevel=level; else if(t==Tool.Pick) pickLevel=level; else scytheLevel=level; }
        public static int BestLevel(Tool t) => t==Tool.Scythe?2:3;
        public string Title(Tool t) => t==Tool.Axe || t==Tool.Pick || t==Tool.Scythe?Growth.Edges[Level(t)]+" "+Names[(int)t].ToLower():Names[(int)t];

        // A better edge than the job calls for bites deeper.
        public int Power(Obstacle o) => 1+Math.Max(0,Level(Growth.Of(o).tool)-Growth.Of(o).level);
        public int Swings(Plot p) => (p.HitsNeeded-p.hits+Power(p.obstacle)-1)/Power(p.obstacle);
        public bool Able(Obstacle o) => o==Obstacle.None || Level(Growth.Of(o).tool)>=Growth.Of(o).level;

        public readonly struct Forging
        {
            public readonly int cash,wood,stone;
            public Forging(int money,int timber,int rock) { cash=money; wood=timber; stone=rock; }
        }
        public static Forging Forge(Tool t,int level) => t==Tool.Scythe?new(90,6,6):level==2?new(140,10,10):new(380,25,25);
        public string ForgeError(Tool t)
        {
            int next=Level(t)+1;
            if(next>BestLevel(t)) return "As good as they come";
            var f=Forge(t,next);
            if(!Own(t)) return "Bring your "+Names[(int)t].ToLower();
            if(cash<f.cash) return "Needs $"+f.cash;
            return wood<f.wood || stone<f.stone?"Needs "+f.wood+" wood and "+f.stone+" stone":"";
        }
        public bool Improve(Tool t)
        {
            if(ForgeError(t)!="") return false;
            var f=Forge(t,Level(t)+1);
            cash-=f.cash; wood-=f.wood; stone-=f.stone;
            SetLevel(t,Level(t)+1);
            return true;
        }
        public void BestTools() { axeLevel=pickLevel=3; scytheLevel=2; }
        public bool ValidTools() => axeLevel>=1 && axeLevel<=3 && pickLevel>=1 && pickLevel<=3 && scytheLevel>=1 && scytheLevel<=2;

        // Giants hold the ground around them. Nothing can be planted or built there until they come down.
        public Plot Giant(Plot p) => p?.under!=null && Growth.Of(p.under.obstacle).giant?p.under:null;
        public void Root()
        {
            foreach(var p in plots) p.under=null;
            foreach(var g in plots)
            {
                if(!Growth.Of(g.obstacle).giant) continue;
                bool room=true;
                for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++)
                {
                    var p=At(g.x+x,g.z+z);
                    if(p==null || p.tilled || p.piece!=Piece.None || p.under!=null) room=false;
                }
                // Something is already there, so it never grew that big.
                if(!room) { g.obstacle=Growth.Tree(g.obstacle)?Obstacle.Oak:Obstacle.Stone; g.hits=0; continue; }
                for(int x=-1;x<=1;x++) for(int z=-1;z<=1;z++)
                {
                    var p=At(g.x+x,g.z+z);
                    p.under=g; if(p!=g) { p.obstacle=Obstacle.None; p.hits=0; }
                }
            }
        }

        // Turns the plain cover of a new or older ranch into the varied one. Worked and cleared land is left alone.
        // A ranch that already had its varied growth keeps that too, and only the ground outside it changes.
        public void Overgrow(HashSet<(int,int)> existing=null)
        {
            bool settled=version>=7; version=Math.Max(version,7);
            for(int cx=-5;cx<5;cx++) for(int cz=-8;cz<0;cz++)
            {
                int x=cx*10+2+(int)(RanchLand.Noise(cx,cz,61)*7),z=cz*9+1+(int)(RanchLand.Noise(cx,cz,62)*7);
                if(RanchLand.Noise(cx,cz,63)>.82f || RanchGrowth.Yard(x-1,z+1) || RanchGrowth.Yard(x+1,z+1)) continue;
                int wild=0; bool free=true;
                for(int dx=-1;dx<=1;dx++) for(int dz=-1;dz<=1;dz++)
                {
                    var p=At(x+dx,z+dz);
                    if(p==null || p.tilled || p.piece!=Piece.None || p.hits>0) free=false;
                    else if(p.obstacle!=Obstacle.None) wild++;
                    // Bare land is protected unless this tile was just added in ExpandRanch.
                    else if(existing==null || existing.Contains((p.x,p.z))) free=false;
                    if(settled && existing!=null && existing.Contains((x+dx,z+dz))) free=false;
                }
                if(!free || wild<2 || drops.Exists(d=>d.area==Place.Ranch && Math.Abs(d.x-x)<2 && Math.Abs(d.z-z)<2)) continue;
                bool rock=x>0 && z>RanchLand.Cross?RanchLand.Noise(cx,cz,64)<.75f:RanchLand.Noise(cx,cz,64)<(x>0 && !RanchLand.Home(x,z)?.55f:.3f);
                At(x,z).obstacle=rock?Obstacle.Outcrop:Obstacle.Giant;
            }
            foreach(var p in plots)
                if((!settled || existing==null || !existing.Contains((p.x,p.z))) && p.hits==0 && p.obstacle>=Obstacle.Oak && p.obstacle<=Obstacle.Brush) p.obstacle=RanchGrowth.Vary(p.x,p.z,p.obstacle);
            Root();
        }

        // Test ranches and checks: bare ground, whatever stood there.
        public void Raze(int x,int z,int width,int depth)
        {
            foreach(var p in plots)
            {
                if(p.x<x || p.z<z || p.x>=x+width || p.z>=z+depth) continue;
                var giant=Giant(p); if(giant!=null) giant.obstacle=Obstacle.None;
                p.obstacle=Obstacle.None; p.hits=0;
            }
        }
    }
}
