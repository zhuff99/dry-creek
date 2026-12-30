using UnityEngine;

namespace DryCreek
{
    // Keep world positions on the map. Only the moving character gets vertical
    // clearance, so a jump never changes collision for animals or pathfinding.
    public struct Jump
    {
        public float height, tuck, crouch, pitch;
        public bool airborne;
    }

    public partial class RanchGame
    {
        float jumpTime;
        Vector3 lastClear;
        bool Jumping => jumpTime>0;
        float AirTime => riding?.76f:.64f;
        const float PushOff=.065f, Settle=.16f;

        void StartJump()
        {
            if(!Outdoors || Jumping || Panel || aiming || cooldown>0 || reload>0) return;
            if(!riding) { if((footAt-pos).sqrMagnitude>1e-6f) { Alight(); footAt=pos; } if(breath<6) return; if(!god) breath-=6; }
            jumpTime=.0001f;
            lastClear=pos;
            view.Selection(null);
            prompt="";
        }

        // Run inside the same substeps as horizontal movement. Always keep the
        // last walkable point in case a short jump would end inside a fence.
        void JumpStep(float dt)
        {
            if(!Jumping) return;
            var arc=new Jump();
            float flight=AirTime;
            bool wasFlying=view.jump.airborne;
            jumpTime+=dt;
            float t=(jumpTime-PushOff)/flight;
            if(t<0)
                arc.crouch=Mathf.Sin(jumpTime/PushOff*Mathf.PI);
            else if(t<1)
            {
                arc.airborne=true;
                arc.height=(riding?1.58f:1.32f)*4*t*(1-t);
                arc.tuck=Mathf.SmoothStep(0,1,Mathf.Min(t*5,(1-t)*4));
                arc.pitch=arc.tuck*(1-2*t);
            }
            else
            {
                if(wasFlying)
                {
                    if(riding) sound.PlayOneShot(hoof,.5f);
                    else Play(Wading<1?"Water10":"Grass2");
                }
                float land=(jumpTime-PushOff-flight)/Settle;
                if(land>=1) jumpTime=0;
                else arc.crouch=Mathf.Sin(Mathf.Sqrt(land)*Mathf.PI);
            }
            view.jump=arc; feet=Country.Ground(pos.x,pos.z);
            if(!wasFlying && !arc.airborne) return;
            if(Fits(pos)) lastClear=pos;
            else if(!Fits(pos,arc.height))
            {
                pos=lastClear;
                pace=footVelocity=Vector3.zero;
            }
        }
    }
}
