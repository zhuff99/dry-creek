using UnityEngine;

namespace DryCreek
{
    // How the rancher stands, walks and handles the revolver. Every pose blends into the next.
    public sealed partial class RanchView
    {
        Transform colt,drum,hammer,muzzle;
        readonly Transform[] gunSmoke=new Transform[5];
        readonly float[] smokeAge=new float[5];
        bool gunOut,gunShown;       // Wanted in hand, and actually drawn there.
        Tool carried;
        float reach=1;              // 0 with the hand at the holster, 1 with it back in front.
        float aimed,gait,stride,kick,kickSpeed,loading,loadWait,cocked,drumTurn,drumGoal,sinceShot=9;
        Vector3 lastStep;
        float turn,turnStep,drive,brakeLean,braceWeight,loadDuration,hitTime=2,hitSide,idleClock;
        float stow;
        MeshRenderer equipment,realTool;
        internal bool FreeHands => !equipment.enabled && stow>.92f;
        internal Biped PlayerRig=>skeleton;
        Vector3 motion=Vector3.back;

        // The eyes lead a turn. Limit how far the boots can pivot in one second,
        // even on a full reversal. Short steps keep the outside foot moving.
        void Turn(Vector3 face,bool aiming,float dt)
        {
            float yaw=player.eulerAngles.y;
            float error=Mathf.DeltaAngle(yaw,Mathf.Atan2(-face.x,-face.z)*Mathf.Rad2Deg);
            float rotate=error*(1-Mathf.Exp(-dt*(aiming?38:19)));
            float limit=dt*(aiming?1440:1000);
            rotate=Mathf.Clamp(rotate,-limit,limit);
            player.rotation=Quaternion.Euler(0,yaw+rotate,0);
            turn=Toward(turn,Mathf.Clamp(error/75,-1,1),19,dt);
            turnStep=Mathf.Repeat(turnStep+Mathf.Abs(rotate)/120,1);
        }

        // 0 holstered or carried low, 1 leveled, above 1 while it kicks.
        public float GunLevel => aimed*reach*(1+Mathf.Max(0,kick)*.02f);

        void CreateSidearm()
        {
            equipment=held.GetComponent<MeshRenderer>();
            colt=Forge("Revolver",0,held,Vector3.zero);
            drum=Forge("Cylinder",1,colt,On(Sidearm.DrumPin)); hammer=Forge("Hammer",2,colt,On(Sidearm.HammerPin));
            muzzle=Make("Muzzle flash",Sidearm.Flash(),new(0,Sidearm.Bore,Sidearm.Muzzle),held,2);
            muzzle.gameObject.SetActive(false);
            for(int i=0;i<gunSmoke.Length;i++) { gunSmoke[i]=Puff("Gun smoke",0xe8e2da,root); gunSmoke[i].gameObject.SetActive(false); }
            ShowHeld();
        }

        void ShowHeld()
        {
            gunShown=gunOut;
            held.localScale=Vector3.one;
            held.localPosition=Vector3.zero;
            equipment.enabled=true;
            var m=FarmModels.Held(riding && !gunOut?Tool.None:carried,gunOut,ranch.Level(carried)); Fill(held.GetComponent<MeshFilter>().sharedMesh,m); Furnish(held,Things(m)); realTool=null; foreach(Transform c in held) if(c.name=="Real thing") realTool=c.GetComponent<MeshRenderer>();
            colt.gameObject.SetActive(gunOut); sheathed.gameObject.SetActive(!gunOut && ranch.Armed);
        }

        public void Equip(Tool t,bool gun)
        {
            if(carried!=t || gun || riding) workLeft=0;
            carried=t;
            if(gun==gunOut) { if(gunShown==gunOut) ShowHeld(); return; }
            // The hand goes to the holster first. What it holds changes there.
            gunOut=gun; reach=Mathf.Min(reach,.999f); loading=0; kick=kickSpeed=0;
        }

        public void Reload(float time) { loadDuration=time; loadWait=time+.22f; drumGoal+=60; }

        void Fire()
        {
            kickSpeed+=430; sinceShot=0; drumGoal+=60;
            for(int i=0;i<gunSmoke.Length;i++) { smokeAge[i]=1+i*.07f; gunSmoke[i].position=muzzle.position; }
        }

        static float Smooth(float t) => t*t*(3-2*t);
        static float Toward(float from,float to,float rate,float dt) => Mathf.Lerp(from,to,1-Mathf.Exp(-rate*dt));

        // Cycle in turns. During contact the foot goes backward at travel speed. Lift and
        // return it during the rest of the cycle, landing on the next stretch of ground.
        static void FootPath(float cycle,float length,float contact,out float forward,out float lift)
        {
            float t=Mathf.Repeat(cycle,1);
            float span=length*contact;
            if(t<contact) { forward=span*.5f-t*length; lift=0; return; }
            float swing=(t-contact)/(1-contact);
            forward=span*(Smooth(swing)-.5f);
            lift=Mathf.Sin(swing*Mathf.PI);
            lift*=lift;
        }

        // Both rigs face local -Z. Solve for hip and knee pitch in the plane of travel.
        internal static void LegAngles(float forward,float drop,float upper,float lower,bool hock,out float hip,out float knee)
        {
            float cosine=(forward*forward+drop*drop-upper*upper-lower*lower)/(2*upper*lower);
            float bend=Mathf.Acos(Mathf.Clamp(cosine,-1,1))*(hock?1:-1);
            hip=(Mathf.Atan2(forward,drop)-Mathf.Atan2(lower*Mathf.Sin(bend),upper+lower*Mathf.Cos(bend)))*Mathf.Rad2Deg;
            knee=bend*Mathf.Rad2Deg;
        }

        // Eyes shut for an instant every few seconds, and now and then twice.
        static bool Blinking(float t) { float beat=Mathf.Repeat(t,4.3f); return beat<.11f || beat>.31f && beat<.41f && Mathf.Repeat(t,12.9f)<4.3f; }

        void Pose(Vector3 pos,bool moving,bool aiming,bool running,float dt)
        {
            bool shut=Blinking(Time.time); if(lids.gameObject.activeSelf!=shut) lids.gameObject.SetActive(shut);
            // Legs follow the ground covered, and slow to a stand instead of snapping to one.
            Vector3 travel=pos-lastStep; lastStep=pos;
            float covered=travel.magnitude;
            float pace=dt>0 && moving && !riding && covered<1?covered/dt:0;
            float effort=Mathf.Clamp01(pace/6.5f);
            // Weight comes on and goes off more slowly than the feet do: into a start, and back on the heels in a stop.
            brakeLean=Toward(brakeLean,Mathf.Clamp((effort-drive)*17,-9,8),14,dt);
            drive=Toward(drive,effort,effort>drive?9:7,dt);
            braceWeight=Toward(braceWeight,aiming && braced?1:0,12,dt);
            // Set off on the same foot, already swinging, and settle over a moment at the end.
            if(gait<.02f && pace>0) phase=.60f;
            float going=Mathf.Clamp01(pace/1.35f); gait=Mathf.MoveTowards(gait,going,dt*(going>gait?8:4.6f));
            stride=Toward(stride,Mathf.InverseLerp(3.05f,6.5f,pace),12,dt);
            if(pace>0) motion=Vector3.Lerp(motion,player.InverseTransformDirection(travel.normalized),1-Mathf.Exp(-25*dt));
            float blend=Smooth(gait),jog=Smooth(Mathf.InverseLerp(1.85f,3.5f,drive*6.5f)),run=Mathf.InverseLerp(4.35f,6.4f,drive*6.5f);
            float strafe=aiming?Mathf.Clamp01(Mathf.Abs(motion.x)+Mathf.Max(0,motion.z)*.45f):0;
            float length=Mathf.Lerp(Mathf.Lerp(1.33f,Mathf.Lerp(2.80f,3.70f,run),jog),1.13f,strafe);
            if(pace>0 && !jump.airborne) phase=Mathf.Repeat(phase+covered/length,1);
            idleClock+=dt; hitTime+=dt;

            // Draw and holster: down to the hip, swap, and up again.
            bool swapping=gunShown!=gunOut;
            reach=Mathf.MoveTowards(reach,swapping?0:1,dt*(swapping?9:6));
            if(swapping && reach<=0) ShowHeld();
            float ready=Smooth(reach);

            aimed=gunShown && !swapping?Mathf.MoveTowards(aimed,aiming?1:0,dt*(aiming?7.5f:5)):Mathf.MoveTowards(aimed,0,dt*9);
            float raise=Smooth(aimed)*ready;
            pitched=Toward(pitched,aiming?aimPitch:0,aiming?26:9,dt);
            loadWait-=dt;
            loading=Mathf.MoveTowards(loading,loadWait>0 && gunShown?1:0,dt*6);
            float load=Smooth(loading)*ready;
            bool putAway=!gunShown && !gunOut && !riding && carrying && !longTool && workLeft<=0 &&
                (running || jump.airborne || talkBlend>.25f);
            stow=dt<=0 || gunShown || workLeft>0?0:Mathf.MoveTowards(stow,putAway?1:0,dt*8);
            equipment.enabled=stow<.55f; if(realTool) realTool.enabled=equipment.enabled;

            // Recoil is a stiff spring, stepped finely so it behaves the same at any frame rate.
            for(float left=Mathf.Min(dt,.1f);left>0;left-=.004f)
            {
                float t=Mathf.Min(left,.004f);
                kickSpeed+=(-260*kick-26*kickSpeed)*t; kick+=kickSpeed*t;
            }
            sinceShot+=dt;
            // The hammer falls with the shot and the thumb draws it back once the barrel settles.
            float cock=gunShown?sinceShot<.17f?0:raise>.4f?1:0:0;
            cocked=Mathf.MoveTowards(cocked,cock,dt*(cock<cocked?30:9));
            hammer.localRotation=Quaternion.Euler(38*Smooth(cocked),0,0);
            drumTurn=Mathf.MoveTowards(drumTurn,drumGoal,dt*520);
            drum.localRotation=Quaternion.Euler(0,0,drumTurn);
            bool lit=gunShown && sinceShot<.055f;
            muzzle.gameObject.SetActive(lit);
            if(lit) { muzzle.localRotation=Quaternion.Euler(0,0,drumGoal*1.7f); muzzle.localScale=Vector3.one*(.52f-sinceShot*3.7f); }

            if(!riding)
            {
                workLeft=Mathf.Max(0,workLeft-dt);
                var work=Stroke(); toil=work;
                if(Real && !gunShown) held.localPosition=Vector3.zero;
                float air=jump.tuck;
                float insert=Mathf.Clamp01(1-(loadWait-.22f)/Mathf.Max(.05f,loadDuration));
                skeleton.Combat(raise,sinceShot,load,.24f+.53f*insert,hitTime);
                skeleton.Sample(idleClock,phase,blend*(1-air),jog,run,strafe);
                for(int k=0;k<2;k++) legs[k].localPosition=new((k*2-1)*Figures.LegX,0,0);
                var hips=skeleton.pelvis; var spine=skeleton.spine; var chest=skeleton.chest;
                var hurt=skeleton.HurtWeight;
                float free=(1-raise)*(1-work.weight)*(1-air);
                float bank=turn*(3+stride*8)*free;
                float lean=-brakeLean*free-9*air-14*jump.crouch+work.lean-4*braceWeight;
                hips.localPosition-=Vector3.up*(jump.crouch*.125f+work.sink+.053f*braceWeight+.058f*hurt);
                spine.localRotation*=Quaternion.Euler(lean,turn*12*(1-raise)+work.twist,bank+hitSide*hurt*11);
                head.localRotation*=Quaternion.Euler(-lean*.73f-work.weight*11+pitched*.62f*raise,turn*23*(1-raise),-bank*.61f);
                skeleton.Feet(Vector3.Lerp(Vector3.back,motion,blend),1,raise*(1-blend),turn*(1-blend),turnStep,air,
                    place==Place.Ranch && !jump.airborne && jump.height<.08f);

                for(int i=0;i<2;i++)
                {
                    int s=i*2-1;
                    var arm=arms[i].localRotation;
                    var curl=elbows[i].localRotation;
                    if(i==0)
                    {
                        if(gunShown)
                        {
                            float low=(1-raise)*(1-load)*(1-hurt);
                            arm=Quaternion.Slerp(arm,Quaternion.Euler(13,0,-10),low);
                            curl=Quaternion.Slerp(curl,Quaternion.Euler(13,0,0),low);
                            // The upper body clips set the recoil. Compensate for
                            // travel twist and elevation when sighting the barrel.
                            float align=raise*(1-load)*(1-hurt);
                            // Draw the gun toward the midline for a two-handed grip.
                            var aimedArm=Quaternion.Inverse(chest.rotation)*player.rotation*
                                Quaternion.Euler(80+pitched+kick*.64f-braceWeight*12,-braceWeight*30,-3);
                            curl=Quaternion.Slerp(curl,Quaternion.Euler(33,0,0),braceWeight*align);
                            arm=Quaternion.Slerp(arm,aimedArm,align);
                        }
                        else if(carrying)
                        {
                            var rest=Quaternion.Euler(10-27*Mathf.Sin(stow*Mathf.PI),0,-10);
                            // Only as much as the weight in the hand holds the arm still.
                            float carryWeight=(1-hurt)*(1-Smooth(stow))*(carried==Tool.Water?.9f:Mathf.Lerp(.85f,.45f,blend));
                            arm=Quaternion.Slerp(arm,rest,carryWeight);
                            curl=Quaternion.Slerp(curl,Quaternion.Euler(12,0,0),carryWeight);
                        }
                        arm=Quaternion.Slerp(Quaternion.Euler(-21,0,-9),arm,ready);
                        curl=Quaternion.Slerp(Quaternion.Euler(9,0,0),curl,ready);
                    }
                    else if(braceWeight>0)
                    {
                        arm=Quaternion.Slerp(arm,Quaternion.Euler(31,29,5),braceWeight*(1-load)*(1-hurt));
                        curl=Quaternion.Slerp(curl,Quaternion.Euler(54,0,0),braceWeight*(1-load)*(1-hurt));
                    }
                    arm=Quaternion.Slerp(arm,Quaternion.Euler(s*44+5+15*jump.pitch,0,s*27),air);
                    curl=Quaternion.Slerp(curl,Quaternion.Euler(41,0,0),air);
                    arms[i].localRotation=Quaternion.Slerp(arm,i==0?work.arm:work.support,work.weight);
                    elbows[i].localRotation=Quaternion.Slerp(curl,Quaternion.Euler(i==0?work.curl:25,0,0),work.weight);
                }
                PoseHand(raise,load);
                if(gunShown)
                {
                    var sight=player.rotation*Quaternion.Euler(pitched+kick*(braced?1.05f:1.65f),0,0);
                    held.rotation=Quaternion.Slerp(held.rotation,sight,raise*(1-load)*(1-hurt));
                    SupportGun(Mathf.Max(braceWeight*raise,load)*(1-hurt),load);
                }
                if(!gunShown && longTool) Haul(blend,work,hurt,ready);
                else if(!gunShown && carrying)
                {
                    // Keep a heavy implement level as the arm swings. The wrist
                    // controls the blade or spout independently on the work stroke.
                    float restPitch=carried==Tool.Water?0:Mathf.Lerp(12+stride*11,-25,talkBlend);
                    var carry=Quaternion.Euler(restPitch,6+talkBlend*52,0);
                    held.rotation=player.rotation*Quaternion.Slerp(carry,work.tool,work.weight);
                    if(carried==Tool.Rod && work.weight>0) { hold=work.apart; Reach(1,held.TransformPoint(new Vector3(0,0,-hold)),player.right*.75f-Vector3.up,work.weight*(1-hurt)); }
                }
                Pour(work.pour);
            }
            else { PoseHand(raise,load); Pour(0); }
            if(gunShown) held.localPosition=held.localRotation*-On(Sidearm.Hold);
            DriftSmoke(dt);
        }

        // Two-bone reach with a low, outside elbow. Follow the grip as it
        // rises, then move the fingers to the gate for each cartridge.
        void SupportGun(float weight,float load)
        {
            if(weight<.001f) return;
            Reach(1,skeleton.hand[0].position+held.rotation*Vector3.Lerp(
                new(.048f,-.026f,.043f),new(.049f,.067f,-.067f),load),player.right*.49f-Vector3.up,weight);
        }
        // Bends one arm so the hand lands on a point, with the elbow falling the way of the hint.
        void Reach(int k,Vector3 grip,Vector3 hint,float weight)
        {
            if(weight<.001f) return;
            var a=arms[k]; var b=elbows[k];
            var delta=grip-a.position;
            const float upper=Figures.Reach,lower=Figures.GripY;
            float d=Mathf.Clamp(delta.magnitude,.05f,upper+lower-.001f);
            var axis=delta.normalized;
            var pole=Vector3.ProjectOnPlane(hint,axis).normalized;
            float along=(upper*upper-lower*lower+d*d)/(2*d);
            var bend=axis*along+pole*Mathf.Sqrt(Mathf.Max(0,upper*upper-along*along));
            var aim=Quaternion.FromToRotation(-a.up,bend)*a.rotation;
            var wrist=Quaternion.FromToRotation(aim*b.localRotation*Vector3.down,axis*d-bend)*aim*b.localRotation;
            a.rotation=Quaternion.Slerp(a.rotation,aim,weight);
            b.rotation=Quaternion.Slerp(b.rotation,wrist,weight);
        }

        // Anything with a long handle is carried across the body and swung with both hands on it.
        bool longTool => carried is Tool.Hoe or Tool.Axe or Tool.Pick or Tool.Scythe;
        internal bool BothHands => (longTool || carried==Tool.Rod && angler>.5f) && equipment.enabled && (skeleton.hand[1].position-held.TransformPoint(new Vector3(0,0,-hold))).sqrMagnitude<.0025f;
        float hold=.33f;
        void Haul(float going,WorkPose work,float hurt,float ready)
        {
            var chest=skeleton.chest; float beat=2*Mathf.PI*phase;
            // Low across the thighs at rest, and up in front of the ribs on the move, riding with the shoulders.
            Vector3 near=Vector3.Lerp(new(-.215f,.815f,-.175f),new(-.185f,.905f,-.215f),going),far=Vector3.Lerp(new(.105f,.905f,-.265f),new(.105f,1.075f,-.285f),going);
            var frame=Quaternion.Slerp(player.rotation,chest.rotation,.62f); var line=far-near;
            var rest=frame*Quaternion.LookRotation(-line,Vector3.up)*Quaternion.Euler(Mathf.Sin(beat-.6f)*3.2f*going,Mathf.Cos(beat-.5f)*2.4f*going,0);
            var at=chest.position+frame*(near-Vector3.up*1.115f)+Vector3.up*(Mathf.Cos(2*beat-1.1f)*.007f*going);
            var stroke=player.rotation*work.tool; var strike=player.position+player.rotation*work.grip;
            hold=Mathf.Lerp(.33f,work.apart,work.weight);
            var turned=Quaternion.Slerp(rest,stroke,work.weight); var grip=Vector3.Lerp(at,strike,work.weight);
            // The front hand slides along the handle to stay in reach. Failing that, the tool is drawn in toward the body.
            const float span=Figures.Reach+Figures.GripY-.006f;
            Vector3 along=turned*Vector3.back,other=arms[1].position; float near1=Vector3.Dot(other-grip,along),off=(other-grip-along*near1).magnitude;
            float slack=Mathf.Sqrt(Mathf.Max(0,span*span-off*off));
            hold=Mathf.Max(.11f,Mathf.Min(hold,near1+slack));
            var front=grip+along*hold; float past=Vector3.Distance(front,other)-span;
            if(past>0) grip+=(other-front).normalized*past;
            Reach(0,grip,-player.right*.62f-Vector3.up+player.forward*.45f,ready);
            held.rotation=turned;
            Reach(1,held.TransformPoint(new Vector3(0,0,-hold)),player.right*.75f-Vector3.up+player.forward*.25f,(1-hurt)*ready);
        }

        // Mounted arms use the reins as their resting pose.
        // Rest, reach for the holster, aim with recoil, and both hands together to load.
        Quaternion GunArm(int i,Quaternion rest,float raise,float load,float ready,float square)
        {
            var arm=rest;
            if(i==0)
            {
                arm=Quaternion.Slerp(Quaternion.Euler(-34,0,-13),arm,ready);
                arm=Quaternion.Slerp(arm,Quaternion.Euler(84+pitched*.86f+4*braceWeight+kick*.62f,square,0),raise);
            }
            float push=loadWait>0?Mathf.Sin(Mathf.Clamp01((loadWait-.22f)*4)*Mathf.PI)*7:0;
            return Quaternion.Slerp(arm,i==0?Quaternion.Euler(61,-36,0):Quaternion.Euler(63-push,43,0),load);
        }

        void PoseHand(float raise,float load)
        {
            if(!gunShown) { held.localRotation=Quaternion.identity; return; }
            var hand=Quaternion.Slerp(Quaternion.Euler(-72,0,0),Quaternion.Euler(-84+kick*.75f,0,0),raise);
            held.localRotation=Quaternion.Slerp(hand,Quaternion.Euler(-24,14,20),load);
        }

        void DriftSmoke(float dt)
        {
            for(int i=0;i<gunSmoke.Length;i++)
            {
                if(smokeAge[i]<=0) continue;
                smokeAge[i]-=dt*1.5f;
                bool on=smokeAge[i]>0 && smokeAge[i]<=1;
                gunSmoke[i].gameObject.SetActive(on);
                if(!on) continue;
                float t=1-smokeAge[i];
                gunSmoke[i].position+=(Vector3.up*(.35f+i*.07f)+new Vector3(Mathf.Sin(i*2.4f),0,Mathf.Cos(i*2.4f))*.22f)*dt;
                gunSmoke[i].localScale=Vector3.one*(.16f+t*.62f);
                Fade(gunSmoke[i],smokeAge[i]*smokeAge[i]*.42f);
            }
        }
    }
}
