using System;

namespace DryCreek
{
    public enum Sky { Auto, Clear, Cloudy, Fog, Rain, Storm, Dust, Snow }

    // The weather belongs to the game calendar. Reloading a morning never rerolls the forecast.
    public static class Weather
    {
        public const int First=360, Hours=4, Period=Hours*60, Count=5;
        public static int Slot(float minutes) => Math.Max(0,Math.Min(Count-1,(int)(minutes-First)/Period));
        public static int Start(int slot) => First+slot*Period;
        public static bool Waters(Sky sky) => sky==Sky.Rain || sky==Sky.Storm;
        public static string Name(Sky sky) => sky switch {
            Sky.Storm=>"Thunderstorm", Sky.Dust=>"Dust storm", Sky.Fog=>"Fog", Sky.Snow=>"Snowfall",
            Sky.Cloudy=>"Overcast", Sky.Rain=>"Rain", Sky.Clear=>"Clear", _=>"Auto" };

        public static Sky Forecast(int day,int slot)
        {
            // A first afternoon shower demonstrates rain on the inherited bean and corn plots.
            if(day==1) return slot switch { 1=>Sky.Cloudy, 2=>Sky.Rain, _=>Sky.Clear };
            int season=(day-1)/RanchState.SeasonLength%4;
            float Roll(int salt) => RanchLand.Noise(day,salt,128);
            bool winter=season==3;
            float chance=season switch {0=>.64f,1=>.32f,2=>.48f,_=>.66f};
            bool wet=Roll(1)<chance;
            int start=(int)(Roll(2)*4);
            int end=start+(Roll(3)<.34f?1:0);
            if(wet && slot>=start && slot<=end)
            {
                if(winter) return Sky.Snow;
                if(slot==end && Roll(4)<(season==1?.68f:.26f)) return Sky.Storm;
                return Sky.Rain;
            }
            if(slot==0 && Roll(5)<(season==2?.60f:.24f)) return Sky.Fog;
            if(!wet && slot==2 && (season==1 || season==2) && Roll(6)<(season==1?.64f:.33f)) return Sky.Dust;
            if(wet && (slot==start-1 || slot==end+1) || Roll(10+slot)<.24f) return Sky.Cloudy;
            return Sky.Clear;
        }
    }

    public partial class RanchState
    {
        [NonSerialized] public Sky testSky;
        [NonSerialized] public int rainRevision;
        public Sky SkyAt(int date,int slot) => testSky==Sky.Auto?Weather.Forecast(date,slot):testSky;
        public Sky WeatherNow => SkyAt(day,Weather.Slot(minutes));
        public bool Raining => Weather.Waters(WeatherNow);

        public int SoakFields()
        {
            if(!Raining) return 0;
            int count=0;
            foreach(var p in plots)
            {
                if(!p.tilled || p.wet && p.dry==0) continue;
                p.wet=true; p.dry=0; count++;
            }
            if(count>0) rainRevision++;
            return count;
        }

        // Visit every crossed period, including when a time skip passes over an entire shower.
        public void AdvanceMinutes(float delta)
        {
            float end=minutes+delta;
            int last=Weather.Slot(end);
            for(int i=Weather.Slot(minutes)+1;i<=last;i++)
            {
                NeedsUntil(Weather.Start(i));
                minutes=Weather.Start(i);
                SoakFields();
            }
            NeedsUntil(end);
            minutes=end;
        }
    }
}
