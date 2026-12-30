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

        void Pose(Vector3 pos,bool moving,bool aiming,bool running,float dt)
        {
            // Legs follow the ground covered, and slow to a stand instead of snapping to one.
            float covered=(pos-lastStep).magnitude; lastStep=pos;
            float pace=dt>0 && covered<1?covered/dt:0;
            gait=Mathf.MoveTowards(gait,moving && !riding?1:0,dt*7);
            stride=Toward(stride,running?46:Mathf.Clamp(pace*7,14,32),9,dt);
            if(gait>0) phase+=dt*Mathf.Lerp(5,running?16.8f:11,Mathf.Clamp01(pace/4.54f)); else phase=0;
            float step=Mathf.Sin(phase)*stride*Smooth(gait);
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
            body.localRotation=Quaternion.Euler((running?-8:0)*Smooth(gait)+kick*.16f,brace,0);
            body.localPosition=Vector3.up*(Mathf.Abs(step)*.0018f+breath*.006f);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float swing=s*step;
                legs[i].localRotation=Quaternion.Euler(swing-(i==0?-6:6)*raise*(1-gait),0,0);
                Quaternion rest;
                if(i==0) rest=Quaternion.Euler((gunShown?9:13+Mathf.Sin(swipe*9.24f)*67)-swing*(gunShown?.4f:.69f)+breath*1.2f,0,-9);
                else rest=Quaternion.Euler(-swing*.69f*(1-raise*.6f)+16*raise+breath*1.2f,0,9+13*raise);
                arms[i].localRotation=GunArm(i,rest,raise,load,ready,-brace);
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
