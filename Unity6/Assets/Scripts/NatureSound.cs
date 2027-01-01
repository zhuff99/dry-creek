using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace DryCreek
{
    // The voices of the country: birdsong by day, crickets and owls by night, frogs by the water, and boots on the ground.
    // All of it is worked out from sine waves and noise in the background, and comes from where the animal is.
    public partial class RanchGame
    {
        static Task<Dictionary<string,float[]>> voices; readonly Dictionary<string,AudioClip> heard=new();
        readonly AudioSource[] throats=new AudioSource[10]; int nextThroat; AudioSource crickets,cicadas; float frog=4,owl=20,peckers=15,farOff=40,chorus=3;
        const int Rate=22050;

        static Dictionary<string,float[]> Compose()
        {
            var random=new System.Random(1876); float Noise() => (float)random.NextDouble()*2-1; var all=new Dictionary<string,float[]>();
            void Put(string name,float seconds,Func<float,float> wave) { var data=new float[(int)(Rate*seconds)]; for(int i=0;i<data.Length;i++) data[i]=Mathf.Clamp(wave(i/(float)Rate),-.95f,.95f); all[name]=data; }
            // Notes sliding from one pitch to another: from, to, length, rest after.
            void Song(string name,float loud,float edge,float rough,params (float from,float to,float hold,float rest)[] notes)
            {
                float total=.05f; foreach(var n in notes) total+=n.hold+n.rest; var data=new float[(int)(Rate*total)]; float at=0; double turn=0; float hiss=0;
                foreach(var n in notes)
                {
                    int from=(int)(at*Rate),count=(int)(n.hold*Rate);
                    for(int i=0;i<count && from+i<data.Length;i++)
                    {
                        float t=i/(float)count,sec=i/(float)Rate; turn+=(n.from+(n.to-n.from)*t*t*(3-2*t))*(1+.012f*Mathf.Sin(sec*170))*2*Math.PI/Rate; hiss+=(Noise()-hiss)*.4f;
                        float tone=(float)(Math.Sin(turn)+edge*Math.Sin(turn*2)+edge*.7*Math.Sin(turn*3)+edge*.45*Math.Sin(turn*4)); data[from+i]=Mathf.Clamp(tone*(1-rough+rough*(1+hiss*2.2f))*loud*Mathf.Min(1,sec*160)*Mathf.Min(1,(1-t)*n.hold*70)*(1-.35f*t),-.95f,.95f);
                    }
                    at+=n.hold+n.rest;
                }
                all[name]=data;
            }
            Song("Song0",.34f,.05f,0,(2950,2850,.20f,.03f),(2300,2250,.20f,.03f),(2750,2050,.13f,.01f),(2050,2600,.09f,.01f),(2350,1650,.24f,0));
            Song("Song0b",.34f,.05f,0,(2500,2450,.18f,.04f),(3000,2900,.14f,.02f),(2200,2700,.08f,.01f),(2700,1900,.12f,.01f),(1900,1700,.22f,0));
            Song("Song1",.26f,.08f,0,(1900,2350,.13f,.05f),(2300,1750,.16f,.10f),(2050,2400,.11f,0));
            Song("Song2",.20f,.04f,0,(3900,4500,.05f,.03f),(4400,3700,.05f,.03f),(3800,4700,.06f,.03f),(4500,3500,.09f,0));
            Song("Song3",.28f,.06f,0,(2100,2900,.13f,.03f),(2800,2100,.13f,.05f),(2300,3000,.12f,.03f),(2900,2250,.15f,.12f),(2100,2700,.12f,.03f),(2750,2000,.16f,0));
            Song("Song8",.30f,.12f,.1f,(1500,1700,.09f,.05f),(1750,2350,.20f,.04f),(1900,1450,.13f,0));
            Song("Caw",.30f,.75f,.75f,(560,480,.24f,.14f),(540,440,.30f,0)); Song("Chatter",.24f,.7f,.8f,(1050,900,.05f,.04f),(1050,900,.05f,.04f),(1080,900,.05f,.04f),(1080,900,.05f,.04f),(1050,820,.07f,0));
            Song("Screech",.34f,.32f,.35f,(2700,3050,.12f,0),(3050,1850,1.15f,0)); Song("Honk",.26f,.8f,.25f,(390,560,.07f,0),(560,520,.13f,0));
            Song("Quack",.26f,.9f,.45f,(430,390,.13f,.06f),(420,370,.12f,.06f),(400,340,.13f,0)); Song("Bark",.28f,.18f,.2f,(2300,3300,.030f,0),(3300,1900,.055f,.13f),(2300,3300,.030f,0),(3300,1900,.055f,.13f),(2300,3200,.030f,0),(3200,1800,.055f,0)); Song("Yip",.24f,.16f,.1f,(1700,3100,.12f,0),(3100,2200,.10f,0));
            Song("Owl",.40f,.05f,0,(330,335,.16f,.14f),(335,330,.12f,.10f),(335,330,.12f,.22f),(345,325,.42f,.18f),(340,320,.50f,0));
            Song("Howl",.30f,.10f,.05f,(420,760,.35f,0),(760,820,.9f,0),(820,470,1.1f,0)); Song("Yips",.22f,.14f,.08f,(600,980,.12f,.07f),(700,1040,.10f,.06f),(640,1100,.12f,.05f),(760,980,.35f,0),(980,520,.8f,0));
            float low=0,mid=0; float Soft(float k) { low+=(Noise()-low)*k; return low; }
            Put("Whir",1.0f,t => Soft(.35f)*1.6f*Mathf.Pow(.5f+.5f*Mathf.Sin(t*2*Mathf.PI*(27-6*t)),2)*Mathf.Min(1,t*30)*Mathf.Exp(-t*2.6f)); low=0;
            Put("Flutter",.55f,t => Soft(.30f)*1.1f*Mathf.Pow(.5f+.5f*Mathf.Sin(t*2*Mathf.PI*17),2)*Mathf.Min(1,t*40)*Mathf.Exp(-t*5)); low=0;
            Put("Tick",.22f,t => Noise()*.22f*(Mathf.Sin(t*2*Mathf.PI*85)>.2f?1:.1f)*Mathf.Sin(t/.22f*Mathf.PI)); Put("Rustle",.45f,t => { float n=Noise(); low+=(n-low)*.5f; return (n-low)*.28f*Mathf.Pow(Mathf.Abs(Mathf.Sin(t*19)),3)*Mathf.Exp(-t*4); }); low=0;
            double drop=0; Put("Splash",.55f,t => { low+=(Noise()-low)*(.34f-.4f*Mathf.Min(.7f,t)); drop+=(520+900*t)*2*Math.PI/Rate; return low*1.3f*Mathf.Min(1,t*90)*Mathf.Exp(-t*8)+(float)Math.Sin(drop)*.13f*Mathf.Exp(-Mathf.Pow((t-.13f)*16,2)); });
            for(int v=0;v<3;v++)
            {
                float pitch=1+.10f*v; low=mid=0; Put("Step0"+v,.13f,t => { float n=Noise(); low+=(n-low)*.13f; mid+=(n-mid)*.5f; return (low*1.9f*Mathf.Exp(-t*46)+(mid-low)*.18f*Mathf.Exp(-Mathf.Pow((t-.035f)*46,2)))*Mathf.Min(1,t*400)*pitch; });
                low=0; Put("Step1"+v,.20f,t => { float n=Noise(); low+=(n-low)*.42f; return (n-low)*.20f*Mathf.Sin(Mathf.Min(1,t/.2f)*Mathf.PI)*(.6f+.4f*Mathf.Sin(t*170*pitch)); });
                low=0; Put("Step2"+v,.16f,t => { low+=(Noise()-low)*.25f; return (Mathf.Sin(t*2*Mathf.PI*(168*pitch-240*t))*.42f*Mathf.Exp(-t*42)+low*.55f*Mathf.Exp(-t*70))*Mathf.Min(1,t*600); });
                low=0; Put("Step3"+v,.30f,t => { low+=(Noise()-low)*(.36f-.5f*t); return low*.8f*Mathf.Min(1,t*70)*Mathf.Exp(-t*13)*pitch; });
                low=0; Put("Step4"+v,.19f,t => { float n=Noise(); low+=(n-low)*.3f; return low*.62f*(Mathf.Sin(t*430*pitch)>-.2f?1:.25f)*Mathf.Sin(Mathf.Min(1,t/.19f)*Mathf.PI); });
            }
            Put("Frog",.62f,t => { float gate=Mathf.Pow(.5f+.5f*Mathf.Sin(t*2*Mathf.PI*31),3); return (Mathf.Sin(t*2*Mathf.PI*(820+260*t))+.4f*Mathf.Sin(t*2*Mathf.PI*(1640+520*t)))*.20f*gate*Mathf.Sin(t/.62f*Mathf.PI); });
            Put("Knock",.95f,t => { float beat=t*17%1/17; return Mathf.Sin(beat*2*Mathf.PI*980)*Mathf.Exp(-beat*210)*.42f*Mathf.Min(1,t*8)*Mathf.Exp(-t*1.5f)*(t<.88f?1:0); });
            // Loops come round to exactly where they began.
            float Chirp(float t,float every,float off,float pitch) { t=(t+off)%every; if(t>.135f) return 0; float p=t%.045f; return p<.030f?Mathf.Sin(t*2*Mathf.PI*pitch)*Mathf.Sin(p/.030f*Mathf.PI):0; }
            Put("Crickets",6,t => (Chirp(t,.6f,0,4300)*.5f+Chirp(t,.75f,.31f,4050)*.34f+Chirp(t,.5f,.18f,4620)*.22f+Chirp(t,1,.62f,3800)*.3f)*.42f);
            low=mid=0; Put("Cicadas",6,t => { float n=Noise(); low+=(n-low)*.55f; mid+=(low-mid)*.55f; float swell=.55f+.45f*Mathf.Sin(t*2*Mathf.PI/6-1.5f); return (n-low)*.16f*swell*(.55f+.45f*Mathf.Sin(t*2*Mathf.PI*110))+Mathf.Sin(t*2*Mathf.PI*4800)*.03f*swell; });
            return all;
        }
        void InitNature()
        {
            if(capture) return; voices??=Task.Run(Compose);
            for(int i=0;i<throats.Length;i++)
            {
                var s=throats[i]=new GameObject("Voice "+i).AddComponent<AudioSource>(); s.transform.SetParent(transform,false); s.playOnAwake=false; s.spatialBlend=1; s.rolloffMode=AudioRolloffMode.Linear; s.minDistance=5; s.maxDistance=58; s.dopplerLevel=0; s.spread=50;
            }
            crickets=gameObject.AddComponent<AudioSource>(); cicadas=gameObject.AddComponent<AudioSource>(); foreach(var s in new[]{crickets,cicadas}) { s.loop=true; s.playOnAwake=false; s.volume=0; }
        }
        AudioClip Voice(string name)
        {
            if(heard.TryGetValue(name,out var clip)) return clip; if(!voices.Result.TryGetValue(name,out var data)) return null;
            clip=AudioClip.Create(name,data.Length,1,Rate,false); clip.SetData(data,0); return heard[name]=clip;
        }
        void Utter(string name,Vector3 at,float loud,float pitch=1,float reach=58)
        {
            var clip=Voice(name); if(!clip) return; var s=throats[nextThroat++%throats.Length]; s.transform.position=at; s.maxDistance=reach; s.pitch=pitch*UnityEngine.Random.Range(.94f,1.06f); s.clip=clip; s.volume=loud*prefs.effects; s.Play();
        }

        // Animals take turns. One call, then a good stretch of quiet before anything else idly speaks up.
        float hush; readonly float[] spoke=new float[Enum.GetValues(typeof(Cry)).Length];
        bool Turn() { if(hush>0) return false; hush=UnityEngine.Random.Range(7f,18f); return true; }
        bool Again(Cry cry,float gap) { if(spoke[(int)cry]>0) return false; spoke[(int)cry]=gap; return true; }

        void NatureSound(float dt)
        {
            if(capture || voices==null || voices.Status!=TaskStatus.RanToCompletion) { view.cries.Clear(); return; }
            bool out_=Outdoors && summaryTime<=0 && !Underground; float hour=state.minutes/60,wet=view.Rain+view.Storm; bool winter=state.Winter,night=hour>20.4f || hour<5.6f;
            hush-=dt; for(int i=0;i<spoke.Length;i++) spoke[i]-=dt;
            foreach(var (cry,at,kind) in view.cries)
            {
                if(!out_) continue;
                // Kept well under the footsteps. Only what the rancher sets off is much louder than the breeze.
                switch(cry)
                {
                    case Cry.Song: if(Turn()) Utter(kind==0 && UnityEngine.Random.value<.5f?"Song0b":"Song"+kind,at,.15f); break;
                    case Cry.Caw: if(Turn()) Utter(kind==(int)Fowl.Magpie?"Chatter":"Caw",at,.10f,1,75); break;
                    case Cry.Screech: if(Turn()) Utter("Screech",at,.11f,1,95); break;
                    case Cry.Honk: if(Again(cry,2.5f)) Utter("Honk",at,.10f,1,110); break;
                    case Cry.Quack: if(Turn()) Utter("Quack",at,.11f); break;
                    case Cry.Bark: if(kind==1?Turn():Again(cry,12)) Utter(kind==1?"Yip":"Bark",at,.15f); break;
                    case Cry.Flutter: if(Again(cry,4)) Utter("Flutter",at,.32f); break;
                    case Cry.Whir: if(Again(cry,4)) Utter("Whir",at,.34f); break;
                    case Cry.Tick: if(Again(cry,14)) Utter("Tick",at,.12f); break;
                    case Cry.Splash: if(Again(cry,5)) Utter("Splash",at,.22f); break;
                    case Cry.Rustle: if(Again(cry,8)) Utter("Rustle",at,.32f); break;
                    case Cry.Step: Utter("Step"+kind+UnityEngine.Random.Range(0,3),at,kind==1?.62f:kind==3?.80f:.55f*(sprinting?1.25f:1)); break;
                }
            }
            view.cries.Clear();
            void Loop(AudioSource s,string name,float want) { if(want>0 && !s.clip) s.clip=Voice(name); s.volume=Mathf.MoveTowards(s.volume,want*prefs.effects,dt*.02f); if(s.volume>0 && !s.isPlaying) s.Play(); else if(s.volume==0 && s.isPlaying) s.Pause(); }
            float shelter=out_?1:title || summaryTime>0?0:.25f,quiet=InTown?.35f:1;
            Loop(crickets,"Crickets",winter || wet>.2f?0:(night?.050f:hour>19.2f?.025f:0)*shelter*quiet); Loop(cicadas,"Cicadas",winter || wet>.05f || state.SeasonIndex==2 || hour<11 || hour>18?0:(state.SeasonIndex==1?.030f:.012f)*shelter*quiet);
            if(!out_ || title) return;
            // Voices from animals nobody ever quite sees.
            Vector3 Somewhere(float near,float far) { float a=UnityEngine.Random.Range(0,6.2832f),r=UnityEngine.Random.Range(near,far); return pos+new Vector3(r*Mathf.Sin(a),3,r*Mathf.Cos(a)); }
            bool water=Country.CreekDistance(pos.x,pos.z)<26 || Mathf.Abs(pos.x-RanchLand.PondX)<24 && Mathf.Abs(pos.z-RanchLand.PondZ)<24;
            chorus-=dt; if(chorus<0) { bool dawn=hour<8.5f; chorus=UnityEngine.Random.Range(dawn?8f:22,dawn?20:55); if(!winter && !night && wet<.3f && !InTown && Turn()) Utter("Song"+new[]{"0","0b","1","2","3"}[UnityEngine.Random.Range(0,5)],Somewhere(16,38),.12f); }
            frog-=dt; if(frog<0) { frog=UnityEngine.Random.Range(3f,10f); if(water && !winter && (night || hour>18.8f || wet>.3f)) { var at=Somewhere(6,20); at.y=0; at.z=Mathf.Lerp(at.z,Country.CreekLine(at.x),Country.CreekDistance(pos.x,pos.z)<26?1:0); Utter("Frog",at,.12f,UnityEngine.Random.Range(.8f,1.25f)); } }
            owl-=dt; if(owl<0) { owl=UnityEngine.Random.Range(60f,150f); if(night && wet<.3f && Turn()) Utter("Owl",Somewhere(18,36),.15f); }
            farOff-=dt; if(farOff<0) { farOff=UnityEngine.Random.Range(120f,300f); if(night && Turn()) Utter(UnityEngine.Random.value<.6f?"Howl":"Yips",Somewhere(55,80),.20f,1,120); }
            peckers-=dt; if(peckers<0) { peckers=UnityEngine.Random.Range(90f,200f); if(!night && wet<.2f && !InTown && Turn()) Utter("Knock",Somewhere(18,34),.18f); }
        }
    }
}
