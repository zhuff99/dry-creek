using UnityEngine;

namespace DryCreek
{
    // How the rancher stands, walks and handles the revolver. Every pose blends into the next.
    public sealed partial class RanchView
    {
        Transform drum,hammer,muzzle;
        readonly Transform[] gunSmoke=new Transform[5];
        readonly float[] smokeAge=new float[5];
        bool gunOut,gunShown;       // Wanted in hand, and actually drawn there.
        Tool carried;
        float reach=1;              // 0 with the hand at the holster, 1 with it back in front.
        float aimed,gait,stride,kick,kickSpeed,loading,loadWait,cocked,drumTurn,drumGoal,sinceShot=9;
        Vector3 lastStep;
        float turn,turnStep,drive,brakeLean,braceWeight;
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
            drum=Make("Cylinder",Sidearm.Drum(),new(0,Sidearm.Bore,Sidearm.DrumZ),held);
            hammer=Make("Hammer",Sidearm.Hammer(),new(Sidearm.HammerPin.X,Sidearm.HammerPin.Y,Sidearm.HammerPin.Z),held);
            muzzle=Make("Muzzle flash",Sidearm.Flash(),new(0,Sidearm.Bore,Sidearm.Muzzle),held,2);
            muzzle.gameObject.SetActive(false);
            for(int i=0;i<gunSmoke.Length;i++) { gunSmoke[i]=Puff("Gun smoke",0xe8e2da,root); gunSmoke[i].gameObject.SetActive(false); }
            ShowHeld();
        }

        void ShowHeld()
        {
            gunShown=gunOut;
            Fill(held.GetComponent<MeshFilter>().sharedMesh,FarmModels.Held(riding && !gunOut?Tool.None:carried,gunOut,ranch.Level(carried)));
            drum.gameObject.SetActive(gunOut); hammer.gameObject.SetActive(gunOut); sheathed.gameObject.SetActive(!gunOut && ranch.Armed);
        }

        public void Equip(Tool t,bool gun)
        {
            if(carried!=t || gun || riding) workLeft=0;
            carried=t;
            if(gun==gunOut) { if(gunShown==gunOut) ShowHeld(); return; }
            // The hand goes to the holster first. What it holds changes there.
            gunOut=gun; reach=Mathf.Min(reach,.999f); loading=0; kick=kickSpeed=0;
        }

        public void Reload(float time) { loadWait=time+.22f; drumGoal+=60; }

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
        static void LegAngles(float forward,float drop,float upper,float lower,bool hock,out float hip,out float knee)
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
            brakeLean=Toward(brakeLean,Mathf.Clamp((effort-drive)*14,-8,7),20,dt);
            drive=Toward(drive,effort,8,dt);
            braceWeight=Toward(braceWeight,aiming && braced?1:0,12,dt);
            gait=Mathf.MoveTowards(gait,Mathf.Clamp01(pace/2.6f),dt*9);
            stride=Toward(stride,Mathf.InverseLerp(3.05f,6.5f,pace),12,dt);
            float blend=Smooth(gait),length=Mathf.Lerp(1.94f,3.12f,stride);
            if(aiming) length=Mathf.Lerp(length,1.12f,Mathf.Abs(motion.x));
            if(pace>0)
            {
                if(!jump.airborne) phase=Mathf.Repeat(phase+covered/length,1);
                motion=Vector3.Lerp(motion,player.InverseTransformDirection(travel.normalized),1-Mathf.Exp(-25*dt));
            }
            float beat=phase*2*Mathf.PI;
            float step=Mathf.Cos(beat-.63f)*blend*(-motion.z);
            // Forearms and head trail the shoulders. A walk is loose, a sprint is held tight.
            float loose=(1-stride)*blend,trail=Mathf.Cos(beat-1.28f)*blend*(-motion.z);
            float breath=Mathf.Sin(Time.time*1.9f)*(1-gait);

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
            if(lit) { muzzle.localRotation=Quaternion.Euler(0,0,drumGoal*1.7f); muzzle.localScale=Vector3.one*(1.25f-sinceShot*9); }

            if(!riding)
            {
                workLeft=Mathf.Max(0,workLeft-dt);
                var work=Stroke();
                float air=jump.tuck;
                float sway=Mathf.Sin(beat+.65f)*blend;
                float brace=-13*raise;
                float free=(1-raise)*(1-work.weight)*(1-air);
                float lean=-((4.5f+stride*10+loose*1.3f*Mathf.Sin(2*beat-.7f))*blend+brakeLean)*free-9*air-13*jump.crouch+work.lean-4*braceWeight;
                float bank=turn*(3+stride*9)*free;
                float twist=brace+step*(11.5f+stride*1.5f)*free+turn*13*(1-raise)+work.twist;
                // Walking, the body vaults over the standing leg. Running, it sinks into it.
                float bob=blend*(-.056f+Mathf.Lerp(.032f,-.051f,stride)*Mathf.Cos(2*beat-1.65f)+stride*.042f);
                bob=bob*(1-air)+breath*.007f*(1-braceWeight)-jump.crouch*.112f-work.sink-.034f*braceWeight;
                body.localRotation=Quaternion.Euler(lean+kick*.16f+pitched*.14f*raise,twist,bank-(2.6f+1.7f*loose)*sway*free);
                body.localPosition=new Vector3(-(.026f+.016f*loose)*sway,bob,0)+Vector3.up*.57f-body.localRotation*(Vector3.up*.57f);
                head.localRotation=Quaternion.Euler(-lean*.73f-work.weight*11+breath*1.8f*(1-raise)+pitched*.6f*raise+loose*1.7f*Mathf.Sin(2*beat-2.3f),
                    turn*25*(1-raise)-twist*.74f-loose*2*trail,-bank*.55f+(2+1.4f*loose)*sway);
                for(int i=0;i<2;i++)
                {
                    int s=2*i-1;
                    PlantBoot(i,length,blend,bob,sway,raise,step,loose);
                    // Arms oppose the advancing leg. A bent elbow brings the
                    // fist up beside the ribs as the walk opens into a run.
                    float swing=s*step*(31+stride*23);
                    float curl=(15+stride*48)*blend+loose*(9+15*s*trail);
                    float arm=swing+8-curl*.42f+breath*1.5f;
                    if(i==0)
                    {
                        if(gunShown) { arm=9+swing*.42f; curl=loose*(9+5*s*trail)*(1-raise); }
                        else if(carrying) { arm=Mathf.Lerp(13+swing*.55f-curl*.26f,-18,talkBlend); curl*=.64f; }
                    }
                    else { arm=Mathf.Lerp(arm,13+17*braceWeight,raise); curl=Mathf.Lerp(curl,25+braceWeight*26,raise); }
                    arm=Mathf.Lerp(arm,s*41+4+15*jump.pitch,air);
                    curl=Mathf.Lerp(curl,38,air)*(1-load)*ready;
                    var rest=Quaternion.Euler(arm,0,s*(10+14*air+raise*11+stride*4-loose*4*s*step));
                    if(work.weight>0)
                    {
                        rest=Quaternion.Slerp(rest,i==0?work.arm:work.support,work.weight);
                        curl=Mathf.Lerp(curl,i==0?work.curl:25,work.weight);
                    }
                    elbows[i].localRotation=Quaternion.Euler(curl,0,0);
                    arms[i].localRotation=GunArm(i,rest,raise,load,ready,-brace);
                }
                PoseHand(raise,load);
                if(!gunShown && carrying)
                {
                    // Keep a heavy implement level as the arm swings. The wrist
                    // controls the blade or spout independently on the work stroke.
                    float restPitch=carried==Tool.Water?0:Mathf.Lerp(12+stride*11,-25,talkBlend);
                    var carry=Quaternion.Euler(restPitch,6+talkBlend*52,0);
                    held.rotation=player.rotation*Quaternion.Slerp(carry,work.tool,work.weight);
                }
                Pour(work.pour);
            }
            else { PoseHand(raise,load); Pour(0); }
            DriftSmoke(dt);
        }

        void PlantBoot(int i,float length,float blend,float bob,float sway,float raise,float step,float loose)
        {
            int s=2*i-1;
            float contact=Mathf.Lerp(.34f,.196f,stride);
            float cycle=Mathf.Repeat(phase+i*.5f,1);
            FootPath(cycle,length,contact,out float forward,out float lift);
            float swung=Mathf.Clamp01((cycle-contact)/(1-contact)),stood=cycle/contact;
            // Walking, the heel comes up behind first, then the leg reaches out nearly straight.
            if(cycle>contact) { float early=Mathf.Sin(Mathf.Pow(swung,.68f)*Mathf.PI); lift=Mathf.Lerp(lift,early*early,loose); }
            // Land on the heel, roll flat, and push off from the toe.
            float tread=cycle<contact?stood<.22f?12*(1-stood/.22f):stood>.55f?-25*Smooth((stood-.55f)/.45f):0:
                swung<.24f?Mathf.Lerp(-25,-39,swung/.24f):Mathf.Lerp(-39,12,Smooth((swung-.24f)/.76f));
            float pivot=Mathf.Abs(turn)*(1-blend)*Mathf.Max(0,Mathf.Sin((turnStep+i*.5f)*2*Mathf.PI));
            float air=jump.tuck;
            float advance=-motion.z*forward*blend-s*.065f*raise*(1-blend);
            advance=Mathf.Lerp(advance,-s*.182f+.04f,air);
            float side=Mathf.Clamp(motion.x*forward*blend,-.174f,.174f)*(1-air);
            float rise=Mathf.Lerp(lift*blend*(.105f+.162f*stride)+pivot*.092f,i==0?.22f:.136f,air);
            // The hips swing with the leg and dip on the side that is off the ground.
            float hipForward=-s*step*.036f*loose,hipHigh=-s*sway*.012f*loose;
            advance-=hipForward*(1-air);
            float ankle=.46f+bob+hipHigh-rise-Mathf.Max(0,-Mathf.Sin(tread*Mathf.Deg2Rad))*.075f*loose*(1-air);
            float extension=Mathf.Sqrt(Mathf.Max(.001f,.46f*.46f-advance*advance-side*side));
            float drop=Mathf.Min(ankle,extension);
            LegAngles(advance,Mathf.Sqrt(drop*drop+side*side),.25f,.21f,false,out float hip,out float knee);
            var lateral=Quaternion.Euler(0,0,Mathf.Atan2(side,drop)*Mathf.Rad2Deg);
            legs[i].localPosition=new Vector3(s*(.124f+.029f*raise)-.02f*sway,.57f+bob+hipHigh+drop-ankle,-hipForward*(1-air));
            legs[i].localRotation=lateral*Quaternion.Euler(hip,0,0);
            knees[i].localRotation=Quaternion.Euler(knee,0,0);
            // Roll off the toe, then present the heel before contact.
            float roll=-lift*blend*(13+stride*26)*Mathf.Sin((cycle-contact)/(1-contact)*Mathf.PI*1.6f);
            roll=Mathf.Lerp(roll,tread*blend,loose);
            var sole=Quaternion.Euler(Mathf.Lerp(roll,i==0?-12:-42,air),turn*pivot*22-s*5,0);
            boots[i].localRotation=Quaternion.Inverse(legs[i].localRotation*knees[i].localRotation)*sole;
        }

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
