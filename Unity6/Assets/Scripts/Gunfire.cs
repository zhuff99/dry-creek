using UnityEngine;

namespace DryCreek
{
    // What a shot looks like: the streak, what it kicks up, and game that falls or bolts.
    public sealed partial class RanchView
    {
        public float aimPitch;      // Degrees above level, set by the game while aiming.
        float pitched,punch,punchTo,sideways,sidewaysTo;
        public bool GunReady => gunShown && GunLevel>.8f && loading<.3f;
        public void StopLoading() => loadWait=0;

        // Dirt, wood, stone, water, glass, hide.
        static readonly int[] kicked={0xe2bf8c,0xb58255,0xc9bfb6,0xd9ecef,0x6fc0b2,0xc79a72};
        readonly Transform[] impact=new Transform[24];
        readonly float[] impactAge=new float[24];
        readonly Vector3[] impactWay=new Vector3[24];
        Vector3 streakFrom,streakTo;
        float streakAge=-1;
        int nextImpact;

        public void Shoot(Vector3 end,int kick)
        {
            Fire(); Startle(player.position,70);
            streakFrom=muzzle.position; streakTo=end; streakAge=0;
            // Impulse in degrees per second. Holding breath steadies the kick.
            punchTo+=braced?46:75; sidewaysTo+=Random.Range(-17f,17f)*(braced?.6f:1);
            if(kick>=0) Kick(end,(streakFrom-end).normalized,kick);
        }
        void Kick(Vector3 end,Vector3 back,int kick)
        {
            for(int n=0;n<4;n++)
            {
                int i=nextImpact++%4+kick*4;
                if(!impact[i]) impact[i]=Puff("Impact",kicked[kick],root);
                impact[i].position=end+back*.06f; impactAge[i]=1;
                impactWay[i]=back*(.5f+.35f*n)+Vector3.up*(kick==3?1.5f:.55f+n*.18f)+new Vector3(Mathf.Sin(n*2.2f+end.x),0,Mathf.Cos(n*2.2f+end.z))*.45f;
            }
        }

        void DrawGunfire(float dt)
        {
            if(streakAge>=0)
            {
                // A short bright streak runs the length of the shot.
                streakAge+=dt;
                Vector3 path=streakTo-streakFrom; float far=path.magnitude,time=Mathf.Clamp(far/330,.035f,.15f),at=streakAge/time;
                bool on=at<1.25f && far>.1f;
                tracer.gameObject.SetActive(on);
                if(on)
                {
                    float head=Mathf.Min(far,at*far+1.2f),tail=Mathf.Clamp(at*far-far*.25f-1,0,far);
                    float size=1.1f-at*.6f;
                    tracer.SetPositionAndRotation(streakFrom+path*(tail/far),Quaternion.LookRotation(path));
                    tracer.localScale=new Vector3(size,size,Mathf.Max(.01f,head-tail));
                }
                else streakAge=-1;
            }
            for(int i=0;i<impact.Length;i++)
            {
                if(impactAge[i]<=0) continue;
                impactAge[i]-=dt*2.3f;
                bool on=impactAge[i]>0; impact[i].gameObject.SetActive(on);
                if(!on) continue;
                float t=1-impactAge[i];
                impactWay[i]*=Mathf.Exp(-dt*3.5f);
                impact[i].position+=impactWay[i]*dt*2;
                impact[i].localScale=Vector3.one*(.10f+t*.48f);
                Fade(impact[i],impactAge[i]*.75f);
            }
        }

        // The muzzle climbs, then settles back to where it was pointing.
        void Punch(float dt)
        {
            // Exact critically damped spring. No frame-dependent peak or
            // permanent change to the direction the player chose.
            const float spring=16;
            float decay=Mathf.Exp(-spring*dt);
            void Relax(ref float offset,ref float velocity)
            {
                float c=velocity+spring*offset;
                offset=(offset+c*dt)*decay;
                velocity=(velocity-spring*c*dt)*decay;
            }
            Relax(ref punch,ref punchTo); Relax(ref sideways,ref sidewaysTo);
        }

        // Pronghorn can be hunted. The herd is whole again each morning.
        readonly int[] gameLife=new int[10];
        readonly float[] fallen=new float[10];
        public int GameCount => herd.Length;
        public Transform Game(int i) => herd[i];
        public bool GameAlive(int i) => gameLife[i]>0;
        public Vector3 GameAt(int i) => herd[i].position;
        public Transform HorseBody => mount?.root;
        public Transform Grazing(int i) => residents[i] && residents[i].parent==layers[0]?residents[i]:null;

        public int HurtGame(int i,int harm)
        {
            gameLife[i]-=harm;
            if(gameLife[i]<=0) fallen[i]=.001f;
            return gameLife[i];
        }

        public void RestoreGame()
        {
            for(int i=0;i<herd.Length;i++)
            {
                if(fallen[i]>0 || gameLife[i]<=0) { herd[i].position=OnGround(roam[i].x,roam[i].z); herd[i].rotation=Quaternion.Euler(0,i*73,0); }
                gameLife[i]=2; fallen[i]=0;
            }
        }

        // A gunshot carries. Anything that hears it runs.
        public void Startle(Vector3 pos)
        {
            for(int i=0;i<herd.Length;i++)
            {
                var gap=herd[i].position-pos; gap.y=0;
                if(gameLife[i]<=0 || gap.sqrMagnitude>70*70 || gap.sqrMagnitude<.01f) continue;
                flee[i]=Quaternion.Euler(0,(i%5-2)*13,0)*gap.normalized; fright[i]=3.2f+.25f*(i%5);
            }
        }

        // True once an animal is down, so it no longer grazes.
        bool Felled(int i,float dt)
        {
            if(gameLife[i]>0) return false;
            var beast=herd[i];
            if(fallen[i]<=0 || fallen[i]>9) { if(beast.gameObject.activeSelf) beast.gameObject.SetActive(false); return true; }
            float Down(float t) { t=Mathf.Clamp01(t/.5f); return t*t*(3-2*t); }
            float before=fallen[i]; fallen[i]+=dt;
            beast.Rotate(0,0,(Down(fallen[i])-Down(before))*86,Space.Self);
            var at=beast.position; at.y=Level(at)+.17f*Down(fallen[i])-Mathf.Max(0,fallen[i]-8)*.6f; beast.position=at;
            for(int k=0;k<4;k++) herdLegs[i*4+k].localRotation=Quaternion.Slerp(herdLegs[i*4+k].localRotation,Quaternion.Euler(k<2?24:-18,0,0),1-Mathf.Exp(-dt*6));
            return true;
        }
    }
}
