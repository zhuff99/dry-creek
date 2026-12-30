using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        readonly string[] trackNames={"calm_village","chill","clearing"};
        readonly float[] gains={-2,1,-7};
        AudioSource music, river;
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
        }

        void WakeAudio()
        {
            morning=0; chirps=3;
            passes=0; gap=3; finishingPair=false;
        }

        void AudioTick(float dt)
        {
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
