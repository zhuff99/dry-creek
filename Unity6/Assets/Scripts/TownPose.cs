using UnityEngine;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        int speaking=-1;
        internal bool Striding(int id) => folk[id].rig.Bound && folk[id].walk>.9f &&
            (Mathf.Abs((folk[id].boots[0].localRotation*Vector3.forward).y)>.02f ||
             Mathf.Abs((folk[id].boots[1].localRotation*Vector3.forward).y)>.02f);
        internal bool Answering(int id) => speaking==id && folk[id].gesture>.9f && folk[id].accent>.05f;
        float wordsLeft,phrase;
        public void Speak(int who,int letters)
        {
            speaking=who; phrase=0;
            wordsLeft=Mathf.Clamp(letters*.041f,.9f,5.4f);
        }

        // Keep a person's natural cadence even when the game clock changes.
        // Route positions remain authoritative. Only distance on this stretch
        // of pavement contributes to the stride, never a room or clock jump.
        void Gesture(Folk f,Townsfolk.Now n,int i,bool walking,bool watch,bool listening,
            float distance,float angle,float gaze,float dt,bool reset)
        {
            var look=Passersby.Look(Passersby.Body(i));
            bool bed=f.asleep,sits=f.seated;
            float style=Mathf.Repeat(i*.618034f+.23f,1);
            float length=(look.dress?1.25f:1.33f)+style*.10f-.09f*look.age;
            if(reset)
            {
                f.clock=i*1.73f; f.step=style; f.turn=f.gesture=f.accent=0;
                f.walk=walking?1:0;
            }
            f.clock+=dt*(.93f+.14f*style);
            if(walking && !reset) f.step=Mathf.Repeat(f.step+distance/length,1);
            f.walk=Mathf.MoveTowards(f.walk,walking?1:0,dt*(walking?9:6));
            f.turn=Toward(f.turn,Mathf.Clamp(angle/60,-1,1),14,dt);
            float walk=Smooth(f.walk),idle=1-walk,t=f.clock;
            float beat=2*Mathf.PI*f.step;
            float shift=bed || sits?0:Mathf.Sin(t*.87f+i)*idle;
            bool saying=listening && i==speaking && wordsLeft>0 && !bed;
            if(saying) { wordsLeft-=dt; phrase+=dt; }
            float pulse=saying?Mathf.Clamp01(Mathf.Min(phrase*7,wordsLeft*4)):0;
            float stress=Mathf.Max(0,Mathf.Sin(phrase*5.2f+.33f));
            f.accent=Toward(f.accent,pulse*(.26f+.74f*stress),12,dt);
            f.gesture=Toward(f.gesture,listening && !bed?1:0,11,dt);
            float talk=f.gesture,accent=f.accent;
            Activity(f,n,i,t,out float l,out float r,out float spread,out float lean,out float stride,out float twist);
            float lead=(i%3==0?-1:1);
            float hand=24+accent*54;
            l=Mathf.Lerp(l,lead>0?hand:10+accent*14,talk);
            r=Mathf.Lerp(r,lead<0?hand:10+accent*14,talk);
            spread=Mathf.Lerp(spread,10+accent*13,talk);
            twist=Mathf.Lerp(twist,lead*accent*12,talk)*idle+f.turn*12;
            lean=Mathf.Lerp(lean,2+accent*5,talk)*idle+walk*look.age*4;
            var rig=f.rig;
            rig.Sample(t,f.step,walk,0,0,0);
            if(sits) rig.pelvis.localPosition-=Vector3.up*(Figures.Waist-Figures.Hip);
            rig.spine.localRotation*=Quaternion.Euler(-lean,twist,f.turn*6+shift*1.3f);
            var belt=Vector3.up*Figures.Waist;
            float flutter=Mathf.Sin(beat-.7f)*walk;
            f.skirt.localRotation=Quaternion.Euler(walk*3,flutter*4,-shift+flutter*2.5f);
            f.skirt.localScale=new Vector3(1,1-(look.dress?.055f:0)*walk,1);
            f.skirt.localPosition=belt-f.skirt.localRotation*(belt*f.skirt.localScale.y);
            float task=bed || sits || n.act!=Act.Stand?1:0;
            f.task=reset?task:Toward(f.task,task,12,dt);
            float acting=Mathf.Max(f.task,talk)*idle;
            for(int k=0;k<2;k++)
            {
                int s=k*2-1;
                float arm=k==0?l:r;
                float bend=bed?6:Mathf.Clamp(10+arm*.64f,10,88);
                var upper=Quaternion.Euler(arm-bend*.48f,s*accent*22,s*(spread+shift*2));
                f.arms[k].localRotation=Quaternion.Slerp(f.arms[k].localRotation,upper,acting);
                var elbow=Quaternion.Euler(bend,-s*accent*36,s*(4*accent+shift*2));
                f.elbows[k].localRotation=Quaternion.Slerp(f.elbows[k].localRotation,elbow,acting);
                rig.hand[k].localRotation*=Quaternion.Euler(8*accent,-s*23*accent,s*accent*12);
                if(f.legs[k].gameObject.activeSelf==sits) f.legs[k].gameObject.SetActive(!sits);
            }
            if(!sits) rig.Feet(Vector3.back,length/1.33f,0,f.turn*idle,t*.92f,0,!bed && place==Place.Ranch,stride*idle);
            f.bent.gameObject.SetActive(sits); f.skirt.gameObject.SetActive(!sits && !bed);

            // Glance first, lead the shoulders around a corner, then let the
            // eyes return to the person speaking or to the task at hand.
            bool intent=!walking && !watch && n.act is Act.Eat or Act.Read or Act.Work or Act.Tend or Act.Saw or Act.Hammer;
            float glance=watch?gaze:(Mathf.PerlinNoise(t*.31f,i*3.1f)-.5f)*(intent?22:48)+f.turn*32;
            float nod=lean*.82f-(intent?14:0)+Mathf.Sin(t*1.6f)*2-accent*4+(watch?(look.child?14:4):0);
            f.gaze=reset?glance:Toward(f.gaze,glance,14,dt);
            var head=bed?Quaternion.identity:Quaternion.Euler(nod,Mathf.Clamp(f.gaze-twist*.82f,-56,56),-f.turn*4+lead*accent*5);
            f.head.localRotation*=head;
            float syllable=pulse*Mathf.Max(0,Mathf.Sin(phrase*24)+.32f*Mathf.Sin(phrase*11));
            // Keep the ink strokes flush with the rounded cheek as the jaw drops.
            f.smile.localScale=new Vector3(1-.08f*syllable,1+.64f*syllable,1);
            f.smile.localPosition=new(0,Figures.SmileY-Figures.Neck-.004f*syllable,-.002f*syllable);
            f.brows.localPosition=new(0,Figures.BrowY-Figures.Neck+.010f*accent,-.001f*accent);
            f.brows.localRotation=Quaternion.Euler(0,0,lead*accent*3.4f);
            bool shut=bed || Blinking(t);
            if(f.lids.gameObject.activeSelf!=shut) f.lids.gameObject.SetActive(shut);
            if(f.hat) f.hat.gameObject.SetActive(place!=Place.Indoors || NeverBareheaded(f));
        }

    }
}
