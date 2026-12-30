using UnityEngine;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        int speaking=-1;
        internal bool Striding(int id) => folk[id].walk>.9f &&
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
            var look=Townsfolk.Looks[i];
            bool bed=f.asleep,sits=f.seated;
            float style=Mathf.Repeat(i*.618034f+.23f,1);
            float length=(look.dress?1.19f:1.36f)+style*.15f-.09f*look.age;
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
            float beat=2*Mathf.PI*f.step,weight=Mathf.Sin(beat+.28f)*walk;
            float swing=Mathf.Cos(beat-.60f)*walk;
            float breath=bed?0:Mathf.Sin(t*1.88f)*idle;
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
            twist=Mathf.Lerp(twist,lead*accent*12,talk)*idle+10*swing+f.turn*12;
            lean=Mathf.Lerp(lean,2+accent*5,talk)*idle+walk*(3+look.age*4);
            float bank=f.turn*6+shift*2-3*weight;
            float lateral=.022f*shift-.029f*weight;
            float bob=walk*(-.039f+.025f*Mathf.Cos(2*beat-2.65f))+.006f*breath;
            var torso=Quaternion.Euler(-lean+breath*.8f,twist,bank);
            var belt=Vector3.up*Figures.Hip;
            f.body.localRotation=torso;
            f.body.localPosition=new Vector3(lateral,bob,0)+belt-torso*belt;
            float flutter=Mathf.Sin(beat-.7f)*walk;
            f.skirt.localRotation=Quaternion.Euler(lean*.8f+walk*4,-twist*.73f+flutter*5,-bank*.5f+flutter*2.8f);
            f.skirt.localScale=new Vector3(1,1-(look.dress?.075f:0)*walk,1);
            f.skirt.localPosition=belt-f.skirt.localRotation*(belt*f.skirt.localScale.y);
            float follow=reset?1:1-Mathf.Exp(-dt*(n.act==Act.Hammer?29:18));
            for(int k=0;k<2;k++)
            {
                int s=k*2-1;
                float arm=Mathf.Lerp(k==0?l:r,5,walk)+s*swing*(24+style*8);
                float bend=bed?6:Mathf.Lerp(Mathf.Clamp(10+arm*.64f,10,88),21+s*12*Mathf.Cos(beat-1.24f),walk);
                float outwards=Mathf.Lerp(spread,8,walk)+s*shift*2;
                var upper=Quaternion.Euler(arm-bend*.48f,s*accent*22,s*outwards);
                f.arms[k].localRotation=Quaternion.Slerp(f.arms[k].localRotation,upper,follow);
                f.elbows[k].localRotation=Quaternion.Slerp(f.elbows[k].localRotation,Quaternion.Euler(bend,-s*accent*36,s*(4*accent+shift*2)),follow);
                f.legs[k].gameObject.SetActive(!sits);
                if(!sits) StreetStep(f,k,walk,length,lateral,bob,stride,look.dress);
            }
            f.bent.gameObject.SetActive(sits); f.skirt.gameObject.SetActive(!sits && !bed);

            // Glance first, lead the shoulders around a corner, then let the
            // eyes return to the person speaking or to the task at hand.
            bool intent=!walking && !watch && n.act is Act.Eat or Act.Read or Act.Work or Act.Tend or Act.Saw or Act.Hammer;
            float glance=watch?gaze:(Mathf.PerlinNoise(t*.31f,i*3.1f)-.5f)*(intent?22:48)+f.turn*32;
            float nod=lean*.66f-(intent?14:0)+Mathf.Sin(t*1.6f)*2-accent*6+(watch && look.child?14:0);
            var head=bed?Quaternion.identity:Quaternion.Euler(nod,Mathf.Clamp(glance-twist*.82f,-56,56),-bank*.63f+lead*accent*5);
            f.head.localRotation=Quaternion.Slerp(f.head.localRotation,head,follow);
            float syllable=pulse*Mathf.Max(0,Mathf.Sin(phrase*24)+.32f*Mathf.Sin(phrase*11));
            // Keep the ink strokes flush with the rounded cheek as the jaw drops.
            f.smile.localScale=new Vector3(1-.08f*syllable,1+.64f*syllable,1);
            f.smile.localPosition=new(0,Figures.SmileY-Figures.Neck-.004f*syllable,-.002f*syllable);
            f.brows.localPosition=new(0,Figures.BrowY-Figures.Neck+.010f*accent,-.001f*accent);
            f.brows.localRotation=Quaternion.Euler(0,0,lead*accent*3.4f);
            bool shut=bed || Blinking(t);
            if(f.lids.gameObject.activeSelf!=shut) f.lids.gameObject.SetActive(shut);
            if(f.hat) f.hat.gameObject.SetActive(place!=Place.Indoors);
        }

        static void StreetStep(Folk f,int k,float walk,float length,float lateral,float bob,float play,bool dress)
        {
            int s=2*k-1;
            float cycle=Mathf.Repeat(f.step+.5f*k,1);
            const float contact=.395f;
            FootPath(cycle,length,contact,out float along,out float lift);
            float forward=along*walk-s*.036f*(1-walk);
            float pivot=Mathf.Max(0,s*f.turn)*(1-walk);
            float push=Mathf.Clamp01((cycle-.27f)/(contact-.27f));
            float swing=Mathf.Clamp01((cycle-contact)/(1-contact));
            float pitch=walk*(cycle<contact?-18*Smooth(push):Mathf.Lerp(-18,9,Smooth(swing)));
            float rise=lift*walk*(dress?.078f:.111f)+pivot*.075f+Mathf.Max(0,-pitch)*.0025f;
            float ankle=Figures.Hip-.121f+bob-rise;
            float drop=Mathf.Min(ankle,Mathf.Sqrt(.46f*.46f-forward*forward));
            LegAngles(forward,drop,-Figures.Knee,-Figures.Ankle,false,out float hip,out float knee);
            f.legs[k].localPosition=new(s*Figures.LegX+lateral*.5f,Figures.Hip+bob+drop-ankle,0);
            f.legs[k].localRotation=Quaternion.Euler(hip-s*play,0,0);
            f.knees[k].localRotation=Quaternion.Euler(knee,0,0);
            f.boots[k].localRotation=Quaternion.Euler(pitch-hip-knee,-s*6+f.turn*11,0);
        }
    }
}
