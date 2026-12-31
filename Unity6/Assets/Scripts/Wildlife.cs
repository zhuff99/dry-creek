using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        readonly Transform[] animals=new Transform[12];
        readonly float[] wait=new float[12], anger=new float[3];
        readonly int[] life=new int[12];
        bool howled;

        // Coyotes trot, and dip their heads when they stop to dig at something.
        readonly Transform[,] paws=new Transform[3,4];
        readonly Transform[] muzzles=new Transform[3];
        readonly Vector3[] tracks=new Vector3[3];
        readonly float[] trot=new float[3],pacing=new float[3];
        void Trot(int i,float dt)
        {
            if(dt<=0) return;
            var wolf=animals[i]; float moved=(wolf.position-tracks[i]).magnitude; tracks[i]=wolf.position; if(moved>1) moved=0;
            trot[i]+=moved*5.2f; pacing[i]=Mathf.MoveTowards(pacing[i],life[i]>0 && moved>dt*.4f?1:0,dt*6);
            for(int k=0;k<4;k++) paws[i,k].localRotation=Quaternion.Euler((k==0 || k==3?1:-1)*Mathf.Sin(trot[i])*30*pacing[i],0,0);
            float dig=life[i]>0 && wait[i]>0?1:0;
            muzzles[i].localRotation=Quaternion.Euler(-6*pacing[i]*Mathf.Sin(trot[i]*2)-dig*(30+22*Mathf.Sin(Time.time*13)),(1-pacing[i])*(1-dig)*18*Mathf.Sin(Time.time*.9f+i*2),0);
        }

        void InitAnimals()
        {
            for(int i=0;i<3;i++)
            {
                animals[i]=view.Keep("Coyote body",Beasts.WolfBody,Vector3.zero);
                muzzles[i]=view.Keep("Coyote head",Beasts.WolfHead,new(0,Beasts.WolfHeadY,Beasts.WolfHeadZ),animals[i]);
                for(int k=0;k<4;k++) { bool rear=k>1; paws[i,k]=view.Keep("Coyote leg "+rear,()=>Beasts.WolfLeg(rear),new((k%2*2-1)*Beasts.WolfLegX,Beasts.WolfLegY,k<2?Beasts.WolfFront:Beasts.WolfRear),animals[i]); }
                animals[i+3]=view.Keep("Rattlesnake",Beasts.Rattler,new(i==1?-14:13,0,i==2?-6:i==1?-8:-3));
                animals[i+9]=view.Keep("Rattlesnake",Beasts.Rattler,Vector3.zero);
                var bottle=new Model();
                bottle.Post(0,0,0,.38f,.104f,0x268177);
                bottle.Post(0,0,.36f,.19f,.05f,0x215450);
                bottle.Post(0,0,.12f,.127f,.106f,0xffdf94);
                animals[i+6]=view.Make("Bottle",bottle,new(-11+i*1.26f,.85f,2.1f));
            }
            var rail=new Model();
            rail.Box(0,.78f,0,3.6f,.144f,.29f,0x7c432c);
            for(int s=-1;s<=1;s+=2) rail.Box(s*1.53f,.35f,0,.16f,.81f,.16f,0x994626);
            view.Make("Practice rail",rail,new(-9.74f,0,2.1f));
            ResetAnimals();
        }

        void ResetAnimals()
        {
            attacked=howled=filling=false; grace=cooldown=reload=trigger=markTime=0; spread=gun.snap;
            view.RestoreGame();
            for(int i=0;i<12;i++)
            {
                life[i]=i<3?2:1;
                animals[i].gameObject.SetActive(i>=3);
                animals[i].rotation=Quaternion.identity; toppled[i]=0;
                wait[i]=0;
                if(i<3) anger[i]=0;
            }
            PlaceSnakes();
        }

        void PlaceSnakes()
        {
            var candidates=new System.Collections.Generic.List<Vector3>();
            foreach(var p in state.plots)
            {
                var at=RanchView.Spot(p);
                if(p.tilled || p.piece!=Piece.None || p.obstacle!=Obstacle.None || (at-cabin).sqrMagnitude<144) continue;
                foreach(var direction in directions)
                {
                    var neighbor=state.At(p.x+direction.x,p.z+direction.y);
                    if(neighbor==null || neighbor.obstacle==Obstacle.None) continue;
                    candidates.Add(at);
                    break;
                }
            }
            var rng=new System.Random(state.day+381);
            for(int i=3;i<6;i++)
            {
                if(candidates.Count==0) { life[i]=0; animals[i].gameObject.SetActive(false); continue; }
                var point=candidates[rng.Next(candidates.Count)];
                animals[i].position=point;
                animals[i].localScale=Vector3.one;
                candidates.RemoveAll(at=>(at-point).sqrMagnitude<8);
            }
            // Three more sun themselves out in the red rock and the tall grass, somewhere new each day.
            for(int i=9;i<12;i++)
            {
                float x=0,z=0;
                do { x=RanchLand.Edge+34+(float)rng.NextDouble()*420; z=-112+(float)rng.NextDouble()*232; }
                while(!Country.Free(x,z,1.5f) || Country.TrailDistance(x,z)>9 && Country.RoadDistance(x,z)>14 || Country.Blocked(x,z));
                animals[i].position=new(x,Country.Ground(x,z),z); animals[i].localScale=Vector3.one;
            }
        }

        void Bite(Vector3 source=default)
        {
            if(god || grace>0) return;
            state.health-=2; view.Hit(source); grace=1.25f; Play("Slash");
            Tell("Bitten!    /    "+state.health+" health left");
        }

        void Wildlife(float dt)
        {
            Topple(dt);
            for(int i=3;i<12;i++)
            {
                if(i>5 && i<9 || life[i]==0) continue;
                var snake=animals[i];
                Vector3 away=snake.position-pos; away.y=0;
                if(away.magnitude>3.1f) { wait[i]=0; snake.localScale=Vector3.one; continue; }
                if(wait[i]==0) { Play("Wings"); Tell("Rattlesnake! Back away."); }
                if(away.sqrMagnitude>.001f) snake.rotation=Quaternion.LookRotation(away);
                wait[i]+=dt;
                snake.localScale=Vector3.one+Vector3.up*(.34f+.14f*Mathf.Sin(Time.time*17));
                if(wait[i]>.8f && away.magnitude<1.62f) { Bite(away); wait[i]=-1; }
            }
            if(state.minutes>=1290 && !howled && OnRanch)
            { howled=true; Play("Dog"); Tell("Howling in the hills. Coyotes arrive at 10 PM.",5); }
            if(state.minutes<1320) return;
            if(!attacked)
            {
                attacked=true; Tell(!OnRanch?"It's past 10 PM.    /    Coyotes are at the ranch.":"Coyotes!    Q draw    /    Hold right to aim, left to fire    /    R reload",6);
                for(int i=0;i<3;i++)
                {
                    animals[i].gameObject.SetActive(true);
                    animals[i].position=new(i==1?-14:14,0,i-1);
                }
            }
            for(int i=0;i<3;i++) { if(life[i]>0) Hunt(i,dt); Trot(i,dt); }
        }

        void Hunt(int i,float dt)
        {
            Transform wolf=animals[i];
            var at=wolf.position;
            anger[i]-=dt; wait[i]-=dt;
            if(wait[i]>0) return;
            bool chase=OnRanch && (anger[i]>0 || Vector3.Distance(at,pos)<3.1f);
            Plot crop=null;
            Vector3 goal=chase?pos:cabin;
            if(!chase && i!=0)
            {
                float best=float.MaxValue;
                foreach(var p in state.plots)
                {
                    if(p.plant==Plant.None) continue;
                    var distance=(RanchView.Spot(p)-at).sqrMagnitude;
                    if(distance<best) { best=distance; crop=p; goal=RanchView.Spot(p); }
                }
            }
            if((goal-at).magnitude<.92f)
            {
                if(chase) Bite(at-pos);
                else if(crop!=null) { crop.ClearPlant(); view.Refresh(crop); Tell("A coyote ate a crop."); }
                else { state.Strike(null); view.Damage(state.damage); Tell("Coyotes are clawing the front door!"); }
                wait[i]=chase?1.2f:2.5f;
                return;
            }
            Vector3 next=NextStep(at,goal,i);
            if((next-at).sqrMagnitude<.000001f) return;
            wolf.rotation=Quaternion.LookRotation(at-next);
            var step=Vector3.MoveTowards(at,next,dt*2.25f);
            if(Solid(step,true))
            {
                var block=state.At(Mathf.RoundToInt(step.x),Mathf.RoundToInt(step.z));
                if(block!=null && block.piece!=Piece.None)
                { state.Strike(block); view.Structure(block); wait[i]=1.3f; Play("Impact3"); }
            }
            else wolf.position=step;
        }

        // Route around buildings, rails and rocks. Player-built barriers can be chewed through.
        // The search covers a square around the animal, so it works anywhere outdoors.
        const int Scent=34,Span=Scent*2+1,HorseRoute=15;
        readonly Vector2Int[] queue=new Vector2Int[Span*Span];
        readonly int[] visited=new int[Span*Span],cameFrom=new int[Span*Span];
        static readonly Vector2Int[] directions={Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down};
        int search;
        // Each animal keeps to its own route until it gets there or whatever it is after moves off.
        readonly Vector3[] heads=new Vector3[16],afters=new Vector3[16];
        readonly bool[] routed=new bool[16];

        bool Clear(Vector3 from,Vector3 to,bool horse=false)
        {
            int n=Mathf.CeilToInt((to-from).magnitude/(horse?.25f:.3f));
            for(int i=1;i<n;i++) if(Solid(Vector3.Lerp(from,to,i/(float)n),!horse,!horse)) return false;
            return true;
        }

        Vector3 NextStep(Vector3 at,Vector3 goal,int who)
        {
            // Close enough to see: go straight there. The goal itself may be a wall or a person.
            var gap=goal-at;
            bool horse=who==HorseRoute;
            // A called horse uses the same gates as its rider. Only predators may plan through a fence.
            bool Blocked(Vector3 p) => Solid(p,!horse,!horse);
            if(gap.sqrMagnitude<.5f || Clear(at,goal-gap.normalized*.5f,horse)) { routed[who]=false; return goal; }
            if(routed[who] && (heads[who]-at).sqrMagnitude>.04f && (afters[who]-goal).sqrMagnitude<2.3f && !Blocked(Vector3.MoveTowards(at,heads[who],.25f))) return heads[who];
            var start=new Vector2Int(Mathf.RoundToInt(at.x),Mathf.RoundToInt(at.z));
            int Cell(Vector2Int v) => v.x-start.x+Scent+Span*(v.y-start.y+Scent);
            Vector3 Spot(int cell) => new(cell%Span-Scent+start.x,0,cell/Span-Scent+start.y);
            bool far=Mathf.Max(Mathf.Abs(gap.x),Mathf.Abs(gap.z))>Scent-1;
            float best=gap.sqrMagnitude;
            int head=0,tail=1,origin=Cell(start),end=-1;
            queue[0]=start; visited[origin]=++search; cameFrom[origin]=-1;
            while(head<tail)
            {
                var cell=queue[head++];
                bool there=false;
                foreach(var d in directions)
                {
                    var v=cell+d;
                    if(Mathf.Abs(v.x-start.x)>Scent || Mathf.Abs(v.y-start.y)>Scent || visited[Cell(v)]==search) continue;
                    var spot=new Vector3(v.x,0,v.y);
                    var stride=new Vector3(d.x,0,d.y)*.25f;
                    if(Blocked(spot) || Blocked(spot-stride*2) || horse && (Blocked(spot-stride) || Blocked(spot-stride*3))) continue;
                    visited[Cell(v)]=search; cameFrom[Cell(v)]=Cell(cell);
                    float left=(spot-goal).sqrMagnitude;
                    if(left<1.1f) { end=Cell(v); there=true; break; }
                    if(far && left<best) { best=left; end=Cell(v); }
                    queue[tail++]=v;
                }
                if(there) break;
            }
            if(end<0) { routed[who]=false; return at; }
            // Cut the corners: make for the farthest point of the route in plain sight.
            int step=end;
            while(cameFrom[step]!=origin && cameFrom[step]>=0 && !Clear(at,Spot(step),horse)) step=cameFrom[step];
            heads[who]=Clear(at,Spot(step),horse)?Spot(step):Spot(origin);
            afters[who]=goal; routed[who]=true;
            return heads[who];
        }
    }
}
