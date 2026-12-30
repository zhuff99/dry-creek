using System;
using System.Collections.Generic;

namespace DryCreek
{
    // Derived from the actual fence line. Only the gate coordinates and grazing preference are saved.
    public sealed class Pasture
    {
        public Plot gate;
        public readonly List<Plot> ground=new();
        public readonly List<Plot> gates=new();
        public int Fresh(int day) => ground.FindAll(p=>p.freshOn<=day).Count;
    }

    public partial class RanchState
    {
        public const int PastureWood=23, PastureWidth=7, PastureDepth=6, HayYield=4;
        public const int SeasonLength=7, Dusk=1080;
        public int hay,gateX,gateZ;
        public bool turnout;
        [NonSerialized] public List<Pasture> pastures;
        [NonSerialized] public Pasture grazing;
        [NonSerialized] public int grassRevision;
        public int SeasonIndex => (day-1)/SeasonLength%4;
        public int SeasonDay => (day-1)%SeasonLength+1;
        public string Season => SeasonIndex switch {0=>"Spring",1=>"Summer",2=>"Fall",_=>"Winter"};
        public bool Winter => SeasonIndex==3;
        public int WinterNeed => Mouths*(Winter?SeasonLength-SeasonDay:SeasonLength)+(Winter?Hungry+(horse.owned && !horse.fed?1:0):0);
        public bool Outside => grazing!=null && turnout && herd.Count>0 && !Winter && minutes<Dusk;
        public int Feed => hay+fiber;

        // Suggest a gate near the barn, preferring light clearing over a long walk.
        // Never direct the player to tear down buildings, cross a road or replace crops.
        public Plot SuggestedGate(out int debris)
        {
            var barn=Barn;
            int homeX=barn==null?0:barn.x+2,homeZ=barn?.z??0;
            int best=int.MaxValue;
            Plot choice=null;
            debris=0;
            foreach(var gate in plots)
            {
                int x=gate.x,z=gate.z;
                var entry=At(x,z-1);
                if(entry==null && z-1!=RanchLand.Cross && z-1!=1) continue;
                if(entry!=null && (entry.obstacle!=Obstacle.None || entry.piece!=Piece.None && entry.piece!=Piece.Gate)) continue;
                int cost=Math.Abs(x-homeX)+Math.Abs(z-homeZ),count=0;
                for(int dx=-3;dx<=3 && cost<best;dx++)
                for(int dz=0;dz<PastureDepth && cost<best;dz++)
                {
                    var p=At(x+dx,z+dz);
                    if(p==null || p.piece!=Piece.None || p.tilled || !Able(p.obstacle) || Giant(p)!=null) { cost=int.MaxValue; break; }
                    if(p.obstacle==Obstacle.None) continue;
                    count++;
                    cost+=15+p.HitsNeeded*3;
                }
                if(cost>=best) continue;
                choice=gate; best=cost; debris=count;
            }
            return choice;
        }

        public bool BuildPasture(int x,int z)
        {
            if(!freedom && (!Own(Tool.Saw) || wood<PastureWood || energy<10) ||
               !OpenGround(x-3,z,PastureWidth,PastureDepth)) return false;
            for(int dx=-3;dx<=3;dx++)
            for(int dz=0;dz<PastureDepth;dz++)
            {
                if(Math.Abs(dx)!=3 && dz!=0 && dz!=PastureDepth-1) continue;
                var rail=At(x+dx,z+dz);
                rail.piece=dx==0 && dz==0?Piece.Gate:Piece.Fence;
                rail.bundled=true;
            }
            if(!freedom) { wood-=PastureWood; Exert(10); }
            FindPastures();
            return true;
        }

        // Flood from both sides of every gate. Reject gaps, including missing corner posts.
        public void FindPastures()
        {
            grassRevision++;
            pastures=new();
            var seen=new HashSet<Plot>();
            foreach(var gate in plots)
            {
                if(gate.piece!=Piece.Gate) continue;
                Inspect(At(gate.x,gate.z+1)); Inspect(At(gate.x,gate.z-1));
                Inspect(At(gate.x+1,gate.z)); Inspect(At(gate.x-1,gate.z));
            }
            void Inspect(Plot start)
            {
                if(start==null || start.piece!=Piece.None || !seen.Add(start)) return;
                var field=new Pasture();
                field.ground.Add(start);
                bool closed=true;
                for(int i=0;i<field.ground.Count;i++)
                {
                    var p=field.ground[i];
                    if(p.tilled || p.obstacle!=Obstacle.None) closed=false;
                    for(int dx=-1;dx<=1;dx++)
                    for(int dz=-1;dz<=1;dz++)
                    {
                        if(dx==0 && dz==0) continue;
                        var q=At(p.x+dx,p.z+dz);
                        if(q==null) { closed=false; continue; }
                        if(q.piece==Piece.Fence) continue;
                        if(q.piece==Piece.Gate)
                        {
                            if((dx==0 || dz==0) && !field.gates.Contains(q)) field.gates.Add(q);
                            continue;
                        }
                        if(q.piece!=Piece.None) { closed=false; continue; }
                        if(dx!=0 && dz!=0)
                        {
                            if(At(p.x+dx,p.z)?.piece!=Piece.None && At(p.x,p.z+dz)?.piece!=Piece.None) closed=false;
                            continue;
                        }
                        if(seen.Add(q)) field.ground.Add(q);
                    }
                }
                if(!closed || field.ground.Count<4 || field.gates.Count==0) return;
                field.gate=field.gates[0];
                pastures.Add(field);
            }
            grazing=turnout?FieldAt(At(gateX,gateZ)):null;
            if(grazing==null || grazing.ground.Count<herd.Count) { grazing=null; turnout=false; }
        }

        public Pasture FieldAt(Plot gate) => pastures?.Find(f=>f.gates.Contains(gate));

        public string ToggleGrazing(Plot gate=null)
        {
            if(herd.Count==0) return "Buy animals in the barn first.";
            if(pastures==null) FindPastures();
            if(turnout && (gate==null || grazing.gates.Contains(gate)))
            {
                turnout=false; grazing=null;
                return "Herd indoors. Daily grazing off.";
            }
            if(Winter) return "Winter    /    Feed hay or fiber in the barn.";
            if(minutes>=Dusk) return "The herd stays indoors from 6 PM until morning.";
            var field=gate!=null?FieldAt(gate):pastures.Find(f=>f.ground.Count>=herd.Count);
            if(field==null) return "Fence in at least 4 bare tiles. Include a gate and close every corner.";
            if(field.ground.Count<herd.Count) return "Allow at least one grass tile per animal.";
            grazing=field; turnout=true;
            gateX=field.gate.x; gateZ=field.gate.z;
            int fed=Graze();
            return "Daily grazing on    /    "+fed+" fed"+(Hungry>0?"    /    "+Hungry+" need feed":"    /    Water in the barn");
        }

        public int Graze()
        {
            if(!Outside) return 0;
            int count=0;
            foreach(var animal in herd)
            {
                if(animal.fed) continue;
                var patch=grazing.ground.Find(p=>p.freshOn<=day);
                if(patch==null) break;
                patch.freshOn=day+2;
                animal.fed=true;
                count++;
            }
            if(count>0) grassRevision++;
            return count;
        }
    }
}
