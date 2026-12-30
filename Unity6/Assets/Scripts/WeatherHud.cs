using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        bool forecastOpen;
        readonly Texture2D[] skyIcons=new Texture2D[8];

        // Small illustrated weather symbols for the journal and corner of the screen.
        Texture2D SkyIcon(Sky kind)
        {
            if(skyIcons[(int)kind]) return skyIcons[(int)kind];
            var image=new Texture2D(64,64,TextureFormat.RGBA32,false);
            var pixels=new Color32[4096];
            void Disc(int x,int y,int radius,Color color)
            {
                for(int i=-radius;i<=radius;i++)
                for(int j=-radius;j<=radius;j++)
                    if(i*i+j*j<=radius*radius && x+i>=0 && x+i<64 && y+j>=0 && y+j<64)
                        pixels[x+i+64*(y+j)]=color;
            }
            void Stroke(int x,int y,int dx,int dy,int r,Color c)
            {
                for(int i=0;i<=32;i++) Disc(x+Mathf.RoundToInt(dx*i/32f),y+Mathf.RoundToInt(dy*i/32f),r,c);
            }
            var blue=new Color(.48f,.84f,1);
            if(kind==Sky.Clear || kind==Sky.Dust)
            {
                int y=kind==Sky.Clear?32:40;
                Disc(32,y,14,Gold); Disc(30,y+2,10,new Color(1,.855f,.53f));
                if(kind==Sky.Clear) for(int i=0;i<8;i++)
                {
                    int x=Mathf.RoundToInt(Mathf.Cos(i*.7854f)*7),z=Mathf.RoundToInt(Mathf.Sin(i*.7854f)*7);
                    Stroke(32+x*3,32+z*3,x,z,2,Gold);
                }
            }
            else
            {
                var c=kind==Sky.Storm?new Color(.54f,.63f,.78f):new Color(.81f,.87f,.92f);
                Disc(16,35,10,c); Disc(30,43,15,c); Disc(46,37,12,c);
                Stroke(15,33,34,0,8,c); Stroke(15,29,34,0,4,new Color(.5f,.64f,.73f));
            }
            if(kind==Sky.Fog || kind==Sky.Dust)
                for(int i=0;i<3;i++) Stroke(i==1?15:6,10+i*8,42,0,2,kind==Sky.Fog?Ivory:Gold);
            if(kind==Sky.Rain || kind==Sky.Snow)
                for(int i=0;i<4;i++)
                {
                    int x=15+i*11;
                    if(kind==Sky.Rain) Stroke(x,19,-4,-9-i%2*4,2,blue);
                    else Disc(x,10+i%2*7,3,Ivory);
                }
            if(kind==Sky.Storm)
            {
                Stroke(36,30,-11,-14,3,Gold); Stroke(25,16,12,2,3,Gold); Stroke(37,18,-10,-13,2,Gold);
            }
            image.SetPixels32(pixels); image.Apply(false,true);
            return skyIcons[(int)kind]=image;
        }

        void OpenForecast()
        {
            ClosePanels(); forecastOpen=true; view.Selection(null); HideCone(); Play("Menu8");
        }

        void WeatherShortcut()
        {
            Sky kind=state.WeatherNow;
            var r=new Rect(Width-211,154,187,40);
            Fill(r,r.Contains(Event.current.mousePosition)?new Color(.42f,.26f,.16f):Ebony);
            GUI.DrawTexture(new Rect(r.x+6,r.y+4,32,32),SkyIcon(kind));
            Text(r.x+43,r.y+6,118,Weather.Name(kind),15,Ivory);
            Text(r.x+161,r.y+6,24,"V",15,Gold,true);
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)) OpenForecast();
        }

        void ForecastHud()
        {
            float x=Width/2-412,y=Height/2-235;
            Fill(new Rect(0,0,Width,Height),new Color(.04f,.024f,.02f,.52f));
            Frame(x,y,824,470);
            Text(x+26,y+16,475,"Dry Creek Weather",28,Gold,true);
            Text(x+481,y+24,165,Clock(),17,Ivory,false,TextAnchor.MiddleRight);
            if(Button(new(x+669,y+17,130,37),"Close","V")) { ClosePanels(); return; }
            for(int d=0;d<2;d++)
            {
                float top=y+68+d*149;
                Text(x+28,top,410,(d==0?"Today":"Tomorrow")+"    /    Day "+(state.day+d),17,Ivory,true);
                for(int i=0;i<Weather.Count;i++)
                {
                    bool current=d==0 && i==Weather.Slot(state.minutes);
                    Sky sky=state.SkyAt(state.day+d,i);
                    float l=x+26+i*155;
                    Fill(new Rect(l,top+34,151,106),current?new Color(.08f,.275f,.26f):new Color(.212f,.154f,.117f));
                    if(current) Fill(new Rect(l,top+34,151,2),Ocean);
                    Text(l,top+36,151,ClockTime(Weather.Start(i)),15,current?Ivory:Muted,false,TextAnchor.MiddleCenter);
                    GUI.DrawTexture(new Rect(l+53,top+63,45,45),SkyIcon(sky));
                    Text(l,top+107,151,Weather.Name(sky),15,Weather.Waters(sky)?new Color(.48f,.86f,1):Ivory,true,TextAnchor.MiddleCenter);
                }
            }
            Text(x+28,y+380,763,state.Raining?"Rain is watering every tilled plot, including new plantings.":
                "Rain and thunderstorms water your fields, even when you're in town.",17,Gold,true);
            Text(x+28,y+414,760,state.testSky==Sky.Auto?"Soil stays watered until dawn. Snow, fog and dust leave the soil dry.":
                "Test weather is fixed. Select Auto in the F2 panel to restore the forecast.",16,Ivory);
        }

        void TestWeather(Sky kind)
        {
            state.testSky=kind;
            int watered=state.SoakFields();
            devNote=kind==Sky.Auto?"Seasonal weather restored.":Weather.Name(kind)+"    /    Test weather until you select Auto.";
            if(watered>0) devNote+="    Watered "+watered+" plots.";
            view.Draw(state,pos,face,false,false,0);
        }

        void WeatherControls(float x,float y)
        {
            Text(x,y+3,100,"Weather",16,Gold,true);
            for(int i=0;i<=7;i++)
            {
                var r=new Rect(x+88+96*i,y,92,37);
                var kind=(Sky)i;
                bool active=state.testSky==kind;
                Fill(r,active?new Color(.10f,.33f,.29f):r.Contains(Event.current.mousePosition)?new Color(.45f,.27f,.15f):new Color(.24f,.17f,.13f));
                Text(r.x,r.y+4,r.width,kind.ToString(),15,active?Ivory:Muted,active,TextAnchor.MiddleCenter);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) TestWeather(kind);
            }
        }
    }
}
