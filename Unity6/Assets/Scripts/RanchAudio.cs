using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        readonly string[] trackNames={"calm_village","chill","clearing"};
        readonly float[] gains={-2,1,-7};
        AudioSource music, river;
        AudioSource rainLoop,windLoop;
        AudioClip thunder;
        int track=-1, passes;
        bool finishingPair;
        float gap, morning;
        int chirps;
        static readonly float[] callTimes={.5f,1.25f,2.55f};

        void InitAudio()
        {
            music=gameObject.AddComponent<AudioSource>();
            river=gameObject.AddComponent<AudioSource>();
            music.playOnAwake=river.playOnAwake=false;
            music.volume=river.volume=0;
            river.clip=Resources.Load<AudioClip>("Sounds/river_loop");
            river.loop=true;
            if(!capture) river.Play();
            InitWeatherSound(); InitNature();
        }

        // Shape noise into rain patter, low gusts and one rolling rumble.
        void InitWeatherSound()
        {
            var random=new System.Random(913);
            float Noise() => (float)random.NextDouble()*2-1;
            AudioSource Loop(AudioClip clip)
            {
                var source=gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false; source.clip=clip; source.loop=true; source.volume=0;
                if(!capture) source.Play();
                return source;
            }
            float low=0,mid=0,tap=0;
            rainLoop=Loop(Synth("Rain on the prairie",6,t=>{
                float n=Noise();
                mid+=(n-mid)*.58f; low+=(mid-low)*.092f;
                tap=Noise()>.996f?.46f:tap*.96f;
                return (mid-low)*(.34f+tap);
            }));
            float gust=0,bass=0;
            windLoop=Loop(Synth("Wind through cottonwoods",9,t=>{
                gust+=(Noise()-gust)*.043f; bass+=(gust-bass)*.012f;
                return (gust-bass)*(.94f+.39f*Mathf.Sin(t*Mathf.PI*4/9)+.24f*Mathf.Sin(t*Mathf.PI*10/9));
            }));
            float a=0,b=0;
            thunder=Synth("Distant thunder",5,t=>{
                a+=(Noise()-a)*.062f; b+=(a-b)*.044f;
                float envelope=Mathf.Clamp01(t*22)*Mathf.Exp(-t*.9f)+.46f*Mathf.Exp(-Mathf.Pow((t-1.5f)*2,2));
                return Mathf.Clamp((b*3.2f+a*.4f)*envelope,-.95f,.95f);
            });
        }

        void WeatherSound(float dt)
        {
            float shelter=title || summaryTime>0?0:Outdoors?1:.22f;
            rainLoop.volume=Mathf.MoveTowards(rainLoop.volume,view.Rain*.47f*shelter*prefs.effects,dt*.52f);
            windLoop.volume=Mathf.MoveTowards(windLoop.volume,(view.Wind*.44f+.035f+(Outdoors?.10f*view.Gust(pos):0))*shelter*prefs.effects,dt*.42f);
            if(view.TakeThunder() && shelter>0) sound.PlayOneShot(thunder,.48f*shelter);
        }

        void WakeAudio()
        {
            morning=0; chirps=3;
            passes=0; gap=3; finishingPair=false;
        }

        void AudioTick(float dt)
        {
            WeatherSound(dt); NatureSound(dt);
            float riverDistance=Mathf.Min(Country.CreekDistance(pos.x,pos.z)-2,(Mathf.Sqrt(RanchLand.Shore(pos.x,pos.z))-1)*6+3);
            float near=place==Place.Ranch && !title ? Mathf.Clamp01(1-riverDistance/12):0;
            river.volume=Mathf.Lerp(river.volume,.63f*near*near*prefs.effects,4*dt);
            if(summaryTime>0)
            {
                music.volume=Mathf.MoveTowards(music.volume,0,dt/1.2f);
                if(music.volume==0) music.Stop();
                return;
            }
            if(chirps>0)
            {
                morning+=dt;
                if(morning>callTimes[3-chirps]) { Play("Bird"); chirps--; }
            }
            if(gap>0)
            {
                if(music.isPlaying) music.Stop();
                gap-=dt;
                return;
            }
            if(!music.isPlaying)
            {
                if(finishingPair) { finishingPair=false; gap=15; return; }
                if(passes<=0)
                {
                    track=track<0?Random.Range(0,3):(track+Random.Range(1,3))%3;
                    music.clip=Resources.Load<AudioClip>("Music/"+trackNames[track]);
                    music.volume=0;
                    passes=2;
                }
                if(!music.clip) { gap=15; passes=0; return; }
                music.Play(); passes--; finishingPair=passes==0;
            }
            float full=Mathf.Pow(10,(gains[track]-6)/20);
            // At the default of 70% the music plays as loud as it always has.
            music.volume=Mathf.MoveTowards(music.volume,Mathf.Min(1,full*prefs.music/.7f),dt*full/1.2f);
        }
    }
}
