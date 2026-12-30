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
        float cornerLean;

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
            drum.gameObject.SetActive(gunOut); hammer.gameObject.SetActive(gunOut);
        }

        public void Equip(Tool t,bool gun)
        {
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

        void Pose(Vector3 pos,bool moving,bool aiming,bool running,float dt)
        {
            // Legs follow the ground covered, and slow to a stand instead of snapping to one.
            Vector3 travel=pos-lastStep; lastStep=pos;
            float covered=travel.magnitude;
            float pace=dt>0 && moving && !riding && covered<1?covered/dt:0;
            gait=Mathf.MoveTowards(gait,Mathf.Clamp01(pace/2.6f),dt*10);
            stride=Toward(stride,running?Mathf.InverseLerp(4.6f,8,pace):0,12,dt);
            float blend=Smooth(gait),length=Mathf.Lerp(1.94f,2.87f,stride);
            if(pace>0) phase=Mathf.Repeat(phase+covered/length,1);
            Vector3 local=player.InverseTransformDirection(travel.normalized);
            float beat=phase*2*Mathf.PI;
            float step=Mathf.Cos(beat-1)*Mathf.Lerp(27,43,stride)*blend;
            float breath=Mathf.Sin(Time.time*1.9f)*(1-gait);

            // Draw and holster: down to the hip, swap, and up again.
            bool swapping=gunShown!=gunOut;
            reach=Mathf.MoveTowards(reach,swapping?0:1,dt*(swapping?9:6));
            if(swapping && reach<=0) ShowHeld();
            float ready=Smooth(reach);

            aimed=gunShown && !swapping?Mathf.MoveTowards(aimed,aiming?1:0,dt*(aiming?7.5f:5)):Mathf.MoveTowards(aimed,0,dt*9);
            float raise=Smooth(aimed)*ready;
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

            swipe=Mathf.Max(swipe-dt,0);
            float brace=raise*-13;
            float lean=-(3+stride*9)*blend*(1-raise);
            float sway=Mathf.Sin(beat)*blend;
            float bob=blend*(-.046f-.027f*Mathf.Cos(2*beat-.4f)+stride*.02f)+breath*.006f;
            cornerLean=Toward(cornerLean,Following && !aiming && !riding?local.x*stride*10:0,10,dt);
            body.localRotation=Quaternion.Euler(lean+kick*.16f,brace-step*.14f*(1-raise),-sway*2-cornerLean);
            // Pivot about the belt instead of tipping the whole figure around its feet.
            body.localPosition=new Vector3(.018f*sway,bob,0)+Vector3.up*.57f-body.localRotation*(Vector3.up*.57f);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                FootPath(phase+i*.5f,length,Mathf.Lerp(.285f,.215f,stride),out float reachZ,out float lift);
                float travelZ=reachZ*blend;
                float advance=-local.z*travelZ;
                float ankle=.46f+bob-lift*blend*(.105f+.105f*stride);
                float extension=Mathf.Sqrt(Mathf.Max(.001f,.46f*.46f-advance*advance));
                float drop=Mathf.Min(ankle,extension);
                LegAngles(advance,drop,.25f,.21f,false,out float hip,out float knee);
                legs[i].localPosition=new Vector3(s*.124f+.018f*sway+local.x*travelZ*.56f,.57f+bob+drop-ankle,0);
                legs[i].localRotation=Quaternion.Euler(hip-s*6*raise*(1-gait),0,0);
                knees[i].localRotation=Quaternion.Euler(knee,0,0);
                boots[i].localRotation=Quaternion.Euler(-hip-knee-lift*blend*(9+stride*19),0,0);
                float swing=-s*step;
                Quaternion rest;
                if(i==0) rest=Quaternion.Euler((gunShown?9:13+Mathf.Sin(swipe*9.24f)*67)-swing*(gunShown?.4f:.69f)+breath*1.2f,0,-9);
                else rest=Quaternion.Euler(-swing*.69f*(1-raise*.6f)+16*raise+breath*1.2f,0,9+13*raise);
                float curl=(9+stride*32)*blend*(gunShown?0:1)*ready;
                elbows[i].localRotation=Quaternion.Euler(curl,0,0);
                arms[i].localRotation=GunArm(i,rest*Quaternion.Euler(-curl*.54f,0,0),raise,load,ready,-brace);
            }
            PoseHand(raise,load);
            DriftSmoke(dt);
        }

        // Rest, reach for the holster, aim with recoil, and both hands together to load.
        Quaternion GunArm(int i,Quaternion rest,float raise,float load,float ready,float square)
        {
            var arm=rest;
            if(i==0)
            {
                arm=Quaternion.Slerp(Quaternion.Euler(-34,0,-13),arm,ready);
                arm=Quaternion.Slerp(arm,Quaternion.Euler(84+kick*.62f,square,0),raise);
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
