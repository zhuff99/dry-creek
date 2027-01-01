using System;

namespace DryCreek
{
    public enum Water { None,Creek,Pond,Falls }

    // What lives in the water, when it feeds, and how it fights.
    public static class Angling
    {
        public static Water At(float x,float z)
        {
            if(Country.CreekDistance(x,z)<2.15f) return Water.Creek;
            if(RanchLand.Shore(x,z)<.86f) return Water.Pond;
            var s=Country.Sites[Country.Spring]; foreach(var p in Country.Pools) { float dx=x-s.x-p.x,dz=z-s.z-p.z; if(dx*dx+dz*dz<p.r*p.r*.9f) return Water.Falls; }
            return Water.None;
        }
        public static float Level(Water w) { var s=Country.Sites[Country.Spring]; return w==Water.Pond?.036f:w==Water.Falls?Country.Ground(s.x,s.z-5)-.17f:-.19f; }
        // Fish feed in the cool of the day and while it rains. Water that has given up a lot of fish goes quiet.
        public static float Wait(Random r,float minutes,bool rain,int today)
        {
            float t=4.5f+(float)r.NextDouble()*9; if(Cool(minutes)) t*=.6f; else if(minutes>660 && minutes<960) t*=1.3f; if(rain) t*=.7f; return t*(1+Math.Max(0,today-6)*.4f);
        }
        static bool Cool(float minutes) => minutes>=300 && minutes<510 || minutes>=1050 && minutes<1290;
        // What takes the hook, and its weight in tenths of a pound.
        public static (Tool item,int tenths) Bite(Random r,Water w,float minutes)
        {
            double a=r.NextDouble(); if(a<.055) { double b=r.NextDouble(); return (b<.5?Tool.Whiskey:b<.72?Tool.Watch:b<.86?Tool.Locket:Tool.Map,0); }
            bool big=r.NextDouble()<(w==Water.Falls?.42:w==Water.Creek?.18:.12)+(Cool(minutes)?.1:0); double k=Math.Pow(r.NextDouble(),1.7);
            return big?(Tool.Rainbow,(int)(16+k*78)):(Tool.Trout,(int)(6+k*32));
        }

        // Winding in tightens the line, and a fish running against it tightens it fast. Give it line when it runs, wind when it rests.
        public sealed class Fight
        {
            public float strain=.3f,gap=1,slack,turn,power,sway; public bool running=true; readonly Random r;
            public Fight(Random random,int tenths) { r=random; power=tenths==0?.12f:Math.Min(1.3f,.45f+tenths*.011f); turn=.8f; }
            // 1 is landed, -1 a broken line, -2 a fish that shook the hook out.
            public int Step(float dt,bool reel)
            {
                turn-=dt; if(turn<=0) { running=!running; turn=running?.7f+(float)r.NextDouble()*(.5f+power):1.3f+(float)r.NextDouble()*1.5f; sway=(float)r.NextDouble()*2-1; }
                if(reel) { strain+=(.45f-strain)*1.2f*dt+(running?.72f*power*dt:0); gap-=(running?.03f:.20f/(.7f+power*.6f))*dt; }
                else { strain-=(running?.45f:.8f)*dt; gap+=running?.07f*power*dt:0; }
                strain=Math.Max(0,strain); gap=Math.Min(1.15f,gap); slack=strain<=.01f && !reel && !running?slack+dt:0;
                return strain>=1?-1:slack>1.6f?-2:gap<=0?1:0;
            }
        }
    }

    public partial class RanchState
    {
        // Weights are in tenths of a pound.
        public int fishDay,fishToday,bestTrout,bestRainbow;
        public int Fished => fishDay==day?fishToday:0;
        // True when it is the biggest of its kind so far.
        public bool Landed(Tool item,int tenths)
        {
            Add(item,1); if(tenths==0) return false; fishToday=Fished+1; fishDay=day; ref int best=ref (item==Tool.Rainbow?ref bestRainbow:ref bestTrout); bool record=best>0 && tenths>best; best=Math.Max(best,tenths); return record;
        }
        public static string Pounds(int tenths) => tenths/10+"."+tenths%10+" lb";
    }
}
