using System.Collections.Generic;
using UnityEngine;

namespace DryCreek
{
    // Walking, running, jumping and climbing on foot. The ground is whatever is highest under the boots: land, rock,
    // a log, a hay bale. Small steps are walked up, ledges are climbed from a jump, and steep rock can't be held.
    public partial class RanchGame
    {
        const float StepUp=.42f,Pull=.95f,Steep=1.15f,Fall=25.8f,Spring_=8.25f;
        float feet,rise;       // Height of the boots, and how fast it is changing in the air.
        float perch;           // How far the boots are above the land, eased over steps.
        bool standing=true;
        Vector3 footAt=new(9999,0,0);

        // Breath for running. Walking brings it back slowly and standing still quickly.
        public const float FullBreath=100;
        float breath=FullBreath,breathShown;
        bool puffed;

        void Breathe(bool running,bool moving,float dt)
        {
            if(running && !god) { breath=Mathf.Max(0,breath-(view.braced?24:16)*dt); if(breath<=0 && !puffed) { puffed=true; Play("Whoosh"); } }
            else breath=Mathf.Min(FullBreath,breath+(moving && !riding?11:24)*dt);
            if(breath>=FullBreath*.35f) puffed=false;
            breathShown=Mathf.MoveTowards(breathShown,breath<FullBreath-.5f && !riding?1:0,dt*3);
        }

        // What stands on the ranch itself and how high it is. Sheer means nobody gets on top.
        readonly Dictionary<int,(Obstacle kind,int hits,Stones.Set[] all)> quarry=new();
        float RockTop(Plot p,Vector3 at)
        {
            int key=(p.x+512)*2048+p.z+512;
            if(!quarry.TryGetValue(key,out var o) || o.kind!=p.obstacle || o.hits!=p.hits) quarry[key]=o=(p.obstacle,p.hits,GrowthModels.Rocks(p));
            var spot=RanchView.Spot(p); float top=0; foreach(var s in o.all) top=Mathf.Max(top,s.Top(at.x-spot.x,at.z-spot.z)); return top;
        }
        static bool Rocky(Obstacle o) => o is Obstacle.Stone or Obstacle.Slab or Obstacle.Boulder or Obstacle.Outcrop or Obstacle.Rubble;

        float RanchRock(Vector3 at)
        {
            if(!Country.Ranch(at.x,at.z)) return 0;
            float top=0; int x=Mathf.RoundToInt(at.x),z=Mathf.RoundToInt(at.z);
            for(int i=-1;i<=1;i++) for(int j=-1;j<=1;j++)
            {
                var p=state.At(x+i,z+j); if(p!=null && Rocky(p.obstacle)) top=Mathf.Max(top,RockTop(p,at));
            }
            return top;
        }

        // Bare land and rock, for judging slopes.
        float Natural(Vector3 at) => Mathf.Max(Country.Rock(at.x,at.z),RanchRock(at));

        // The highest thing at a point.
        float Rise(Vector3 at)
        {
            float x=at.x,z=at.z; if(TrainAt(at)) return Country.Sheer;
            float top=Country.Rise(x,z); if(top>=Country.Sheer || !Country.Ranch(x,z)) return top;
            top=Mathf.Max(top,RanchRock(at));
            void Box(float bx,float bz,float w,float d,float h) { if(Mathf.Abs(x-bx)<w && Mathf.Abs(z-bz)<d) top=Mathf.Max(top,h); }
            if(RanchLand.Shore(x,z)<1.04f || x> -7.24f && x< -1.96f && z>1.04f && z<6.45f) return Country.Sheer;
            Box(-1,6.48f,.86f,.62f,.90f);                                                  // Saw logs
            Box(8.98f,5.84f,1.36f,.60f,.64f); Box(8.98f,5.84f,.74f,.60f,1.27f);            // Hay bales
            Box(-11.82f,5.02f,2.12f,.34f,Country.Sheer); Box(13.42f,1.34f,.33f,.33f,Country.Sheer); Box(-1.21f,4.92f,.33f,.33f,Country.Sheer);
            Box(-9.74f,2.1f,1.96f,.30f,.85f); Box(10.4f,2.83f,1.83f,1.18f,Country.Sheer); Box(6,4.5f,1.05f,1.08f,Country.Sheer);
            if((at-well).sqrMagnitude<1.17f) return Country.Sheer;
            Box(crate.x,crate.z,.74f,.60f,.95f);
            var p=state.At(Mathf.RoundToInt(x),Mathf.RoundToInt(z)); if(p==null) return top;
            var giant=state.Giant(p); if(giant!=null && giant.obstacle!=Obstacle.Outcrop && (at-RanchView.Spot(giant)).sqrMagnitude<.95f) return Country.Sheer;
            var kind=Growth.Of(p.obstacle);
            if(p.piece==Piece.None && kind.solid && !kind.giant && !Rocky(p.obstacle))
            {
                float radius=p.obstacle switch { Obstacle.Aspen or Obstacle.Snag=>.32f, Obstacle.Oak or Obstacle.Pine or Obstacle.Stump=>.39f, _=>.5f };
                if((at-RanchView.Spot(p)).sqrMagnitude<radius*radius) return p.obstacle==Obstacle.Stump?Mathf.Max(top,.48f-.22f*p.hits/(float)kind.hits):Country.Sheer;
            }
            if(!Plans.Walkable(p.piece) && p.piece!=Piece.Gate && p.piece!=Piece.Fence) return Country.Sheer;
            return top;
        }

        // Fences and rails. A jump clears them, but they are no place to stand.
        bool Fenced(Vector3 at)
        {
            float x=at.x,z=at.z; if(Country.Railed(x,z)) return true; if(!Country.Ranch(x,z)) return false;
            return Mathf.Abs(x-RanchState.RailX)<.98f && Mathf.Abs(z-RanchState.RailZ)<.2f || Mathf.Abs(z+6.3f)<.23f && Mathf.Abs(x)>.75f && Mathf.Abs(x)<7.22f ||
                Mathf.Abs(Mathf.Abs(x)-6.2f)<.24f && z< -2.54f && z> -6.45f || Mathf.Abs(z-7.4f)<.26f && Mathf.Abs(x)>1.75f && Mathf.Abs(x)<10.25f ||
                state.At(Mathf.RoundToInt(x),Mathf.RoundToInt(z))?.piece==Piece.Fence;
        }

        // Whether the boots can go from here to there. In the air, a ledge within reach is grabbed and climbed.
        bool Passable(Vector3 next)
        {
            if(Bumps(next)) return false;
            if(Fenced(next) && feet<Country.Ground(next.x,next.z)+.90f && !Fenced(pos)) return false;
            var way=next-pos; if(way.sqrMagnitude<1e-10f) return true; way.Normalize();
            float top=Rise(next),step=standing?StepUp:.16f;
            if(top>feet+step) { if(top<Country.Sheer) Grab(next,way,top); return false; }
            // Keep a body's width off steep rock instead of sinking a shoulder into it.
            var ahead=next+way*.22f; float near=Natural(ahead);
            if(near>feet+step)
            {
                float here=Natural(next),past=Natural(ahead+way*.25f);
                if(near-here>.22f*Steep && (near>feet+StepUp || past-near>.10f)) { Grab(ahead,way,near); return Natural(pos+way*.22f)>near+.01f; }
            }
            // A long slope that is too steep to walk.
            if(standing)
            {
                float here=Natural(next);
                if(here>=top-.01f && near-here>.22f*Steep && Natural(ahead+way*.25f)-near>.25f*Steep) return false;
            }
            return true;
        }

        void Grab(Vector3 at,Vector3 way,float top)
        {
            if(standing || top-feet>Pull || rise<-7) return;
            // Only where there is somewhere to stand at the top.
            float a=Rise(at+way*.16f),b=Rise(at+way*.42f); if(a>=Country.Sheer || Mathf.Max(a,b)-feet>Pull+.25f || Mathf.Abs(b-a)>.34f) return;
            rise=Mathf.Max(rise,3.5f);
        }

        // One small step of time: legs, gravity, and what happens on landing.
        void FootStep(float dt)
        {
            float floor=Rise(pos); if(floor>=Country.Sheer) floor=Mathf.Min(feet,Country.Ground(pos.x,pos.z));
            var arc=view.jump; arc.airborne=!standing; arc.crouch=0; arc.pitch=0;
            if(standing)
            {
                if(jumpTime>0)
                {
                    jumpTime+=dt;
                    if(jumpTime<PushOff) arc.crouch=Mathf.Sin(jumpTime/PushOff*Mathf.PI);
                    else if(jumpTime<1) { standing=false; rise=Spring_; jumpTime=1; arc.airborne=true; }
                    else { float land=(jumpTime-2)/Settle; if(land>=1) jumpTime=0; else arc.crouch=Mathf.Sin(Mathf.Sqrt(Mathf.Clamp01(land))*Mathf.PI); }
                }
                if(standing && floor<feet-.45f) { standing=false; rise=0; jumpTime=1; }
                if(standing) { feet=floor; Slide(dt); }
            }
            if(!standing)
            {
                feet+=rise*dt-.5f*Fall*dt*dt; rise-=Fall*dt;
                if(rise<=0 && feet<=floor)
                {
                    if(Fenced(pos) && floor<Country.Ground(pos.x,pos.z)+.5f) { pos=lastClear; feet=Rise(pos); footVelocity=Vector3.zero; }
                    else feet=floor;
                    standing=true; jumpTime=2; if(rise< -4) Play(Wading<1?"Water10":"Grass2"); rise=0; arc.airborne=false;
                }
            }
            if(!Fenced(pos)) lastClear=pos;
            arc.tuck=Mathf.MoveTowards(arc.tuck,standing?0:jumpTime>0 && rise>-9?1:.6f,dt*(standing?14:9));
            if(!standing) arc.pitch=arc.tuck*Mathf.Clamp(rise/Spring_,-1,1);
            view.jump=arc;
        }

        // Boots don't hold on steep rock.
        void Slide(float dt)
        {
            float h=Natural(pos); if(h<feet-.02f) return;
            const float e=.16f; var down=new Vector3(Natural(pos-Vector3.right*e)-Natural(pos+Vector3.right*e),0,Natural(pos-Vector3.forward*e)-Natural(pos+Vector3.forward*e))/(2*e);
            float slope=down.magnitude; if(slope<Steep*1.06f || slope>6) return;
            var next=pos+down/slope*(Mathf.Min(5,1.5f+slope*1.6f)*dt); if(Rise(next)<=feet+.01f && !Fenced(next)) { pos=next; feet=Rise(pos); }
        }

        // Starting somewhere new: feet on the ground.
        void Alight()
        {
            feet=Rise(pos); if(feet>=Country.Sheer) feet=Country.Ground(pos.x,pos.z);
            perch=feet-Country.Ground(pos.x,pos.z); standing=true; rise=0; jumpTime=0; view.jump=default; lastClear=pos;
        }

        // Hills cost speed on the way up.
        float Uphill(Vector3 move)
        {
            if(!standing || move.sqrMagnitude<.01f) return 1;
            float climb=(Country.Ground(pos.x+move.x*.6f,pos.z+move.z*.6f)-Country.Ground(pos.x-move.x*.2f,pos.z-move.z*.2f))/.8f;
            return 1-.42f*Mathf.Clamp01(climb);
        }
    }
}
