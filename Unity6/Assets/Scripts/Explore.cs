using UnityEngine;

namespace DryCreek
{
    // Riding out: finding places, reading signs, and the map of the whole country.
    public partial class RanchGame
    {
        bool Outdoors => place==Place.Ranch;
        bool OnRanch => Outdoors && Country.Ranch(pos.x,pos.z);
        bool InTown => Outdoors && Country.Town(pos.x,pos.z);
        // Main Street has its own handy coordinates, measured from the middle of the street.
        static Vector3 Street(float x,float z) => new(Country.TownX+x,0,Country.TownZ+z);
        static Vector3 SiteSpot(int i)
        {
            var spot=Landmarks.Spot(i);
            return new(Country.Sites[i].x+spot.x,0,Country.Sites[i].z+spot.z);
        }

        string banner="",bannerNote="",country="";
        float bannerUntil;
        int gusTalk;
        static readonly string[] gusLines={
            "Name's Gus. Pan that creek if you like. There's color in it some days.",
            "Climb Lookout Hill, south of the road. You can see every place there is from up there.",
            "Hot water comes up out of the ground north of Halfway Station. Good for what ails you.",
            "They shut the Lucky Strike in a hurry. Left ore in the cart, I heard.",
            "Harlan never came back for his things. The ford's just past the ranch.",
            "The stage went over on the bend before town. Nobody ever found the strongbox."};

        void Banner(string title,string note) { banner=title; bannerNote=note; bannerUntil=Time.time+3.6f; }

        // Announces new places, and the ranch and town as you ride in.
        void Discover()
        {
            if(!Outdoors) return;
            int site=Country.SiteAt(pos.x,pos.z);
            if(site>=0 && state.Discover(site))
            {
                Banner(Country.Sites[site].name,"New place    /    "+state.FoundCount+" of "+Country.Sites.Length+" found");
                Play("Success4");
            }
            string next=OnRanch?"River Ranch":InTown?"Dry Creek":Country.TownDistance(pos.x,pos.z)>12 && (Mathf.Abs(pos.x)>42 || pos.z< -48)?"":country;
            if(next!=country)
            {
                if(next!="" && country=="" && bannerUntil>=0) Banner(next,next=="Dry Creek"?"Population "+(Townsfolk.All.Length-3):"Home");
                country=next;
            }
        }

        // Everything to use between the ranch and town.
        bool Countryside(bool press)
        {
            if(NearHorse(press)) return press;
            foreach(var sign in Country.Signs)
                if((new Vector3(sign.x,0,sign.z-.5f)-pos).sqrMagnitude<2.6f)
                {
                    prompt="E    Read the sign";
                    if(press) Tell(sign.text,6);
                    return press;
                }
            var gus=view.Gus.position-pos; gus.y=0;
            if(gus.sqrMagnitude<3.4f && view.Gus.gameObject.activeSelf)
            {
                prompt="E    Talk to Gus";
                if(press) Tell(armed?"Gus    /    Put that away. I've got nothing but beans.":"Gus    /    "+gusLines[gusTalk++%gusLines.Length],7);
                return press;
            }
            int site=Country.SiteAt(pos.x,pos.z);
            bool close=site>=0 && (SiteSpot(site)-pos).sqrMagnitude<3.6f;
            if(close && site==Country.Lookout)
            {
                prompt="E    Look out over the country";
                if(press) { state.surveyed=true; Tell("You can see for miles.    /    Every place is marked on your map.",6); Play("Success4"); }
            }
            else if(close && site==Country.BootHill)
            {
                prompt="E    Read the markers";
                if(press) Tell(graves[graveTalk++%graves.Length],5);
            }
            else if(close && site==Country.Spring)
            {
                prompt=state.soaked==state.day?"You've had your soak today":"E    Soak in the hot spring    /    1 hour";
                if(press)
                {
                    if(state.Soak()) { Tell("You feel new.    /    Health and energy restored",4); Play("Water9"); }
                }
            }
            else if(close && state.Unsearched(site))
            {
                prompt="E    "+(site==Country.Arch?"Look under the arch":site==Country.Homestead?"Search the hearth":site==Country.Station?"Check the shelf":
                    site==Country.Mine?"Search the ore cart":site==Country.Mission?"Search behind the altar":"Search the strongbox");
                if(press)
                {
                    Tell(state.Search(site),5);
                    Play(state.Unsearched(site)?"Cancel2":"Bonus3"); view.Equip(tool,armed);
                }
            }
            else if(Country.CreekDistance(pos.x,pos.z)<3.6f && (SiteSpot(Country.Camp)-pos).magnitude<20)
            {
                prompt=state.panned==state.day?"Worked out until tomorrow":"E    Pan for gold    /    30 minutes, "+RanchState.PanCost+" energy";
                if(press) { int before=state.panned; Tell(state.Pan(),4); Play(state.panned==before?"Cancel2":"Water10"); view.Equip(tool,armed); }
            }
            else if(RanchLand.AtWater(pos.x,pos.z) && state.Own(Tool.Water) && state.water<RanchState.Capacity)
            {
                prompt="E    Fill watering can";
                if(press) { state.water=RanchState.Capacity; Play("Water9"); Tell("Can filled."); }
            }
            else if(pos.x>MapEast) prompt="The badlands road is washed out";
            return press && prompt!="";
        }
        const float MapEast=Country.MaxX-6;
        int graveTalk;
        static readonly string[] graves={
            "Here lies Tom Pruitt. He was right about the snake.","Ezra Crane, 1831 to 1874. Undertaker. Did this one himself.",
            "Unknown. Drew second.","Mary Boone. Kept the only garden in town.","J. Harlan. Gone to find water."};

        void BannerHud()
        {
            float left=bannerUntil-Time.time;
            if(left<=0) return;
            float shown=Mathf.Clamp01(left*1.6f)*Mathf.Clamp01((3.6f-left)*3);
            var ink=GUI.color;
            GUI.color=new Color(1,1,1,shown);
            Fill(new Rect(Width/2-190,96,380,1),Gold); Fill(new Rect(Width/2-190,170,380,1),Gold);
            for(int s=1;s>=0;s--) Text(Width/2-300+s*2,102+s*2,600,banner,38,s==1?new Color(.05f,.03f,.03f,.85f):Ivory,true,TextAnchor.MiddleCenter);
            for(int s=1;s>=0;s--) Text(Width/2-300+s,146+s,600,bannerNote,15,s==1?new Color(.05f,.03f,.03f,.9f):Gold,false,TextAnchor.MiddleCenter);
            GUI.color=ink;
        }

        // The whole country, drawn once from the painted ground.
        bool wideMap;
        Texture2D wideChart;
        const float ChartWest=-66,ChartSouth=-107.5f,ChartWide=464,ChartDeep=223;
        void DrawCountry()
        {
            if(wideChart) return;
            const int w=928,h=446;
            var paint=Country.Paint;
            var dots=new Color32[w*h];
            float At(float x,float z,int part)
            {
                int i=Mathf.Clamp((int)((x-Country.West)/Country.Texel),0,Country.MapWidth-1),j=Mathf.Clamp((int)((z-Country.South)/Country.Texel),0,Country.MapHeight-1);
                return paint[(j*Country.MapWidth+i)*4+part];
            }
            Color sand=Ink(0xe0b57c),grass=Ink(0xb0ad6a),red=Ink(0xc98058),track=Ink(0xfbe3ad),water=Ink(0x37888c),bank=Ink(0x8a6a45);
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++)
            {
                float x=ChartWest+i*.5f,z=ChartSouth+j*.5f;
                var c=Color.Lerp(Color.Lerp(sand,grass,At(x,z,1)*.85f),red,At(x,z,2)*.8f);
                // Light from the northwest picks out the hills.
                c*=1+Mathf.Clamp((At(x+1.3f,z-1.3f,3)-At(x-1.3f,z+1.3f,3))*-.16f,-.34f,.26f);
                float creek=Country.CreekDistance(x,z);
                c=Color.Lerp(c,bank,1-Mathf.Clamp01((creek-2.0f)*.9f));
                c=Color.Lerp(c,track,1-Mathf.Clamp01(At(x,z,0)*1.1f+.35f));
                if(creek<2) c=water;
                float edge=Mathf.Min(Mathf.Min(x-Country.MinX,Country.MaxX-x),Mathf.Min(z-Country.MinZ,Country.MaxZ-z));
                if(edge<0) c=Color.Lerp(c,bank,.45f);
                c.a=1; dots[j*w+i]=c;
            }
            void Stamp(float x,float z,float wide,float deep,int color)
            {
                Color32 c=Ink(color);
                for(int j=(int)((z-deep-ChartSouth)*2);j<(z+deep-ChartSouth)*2;j++)
                for(int i=(int)((x-wide-ChartWest)*2);i<(x+wide-ChartWest)*2;i++) if(i>=0 && j>=0 && i<w && j<h) dots[j*w+i]=c;
            }
            foreach(var b in Country.Buttes) { Stamp(b.x+.6f,b.z-.8f,b.r*.9f,b.r*.75f,0x8a4c33); Stamp(b.x,b.z,b.r*.8f,b.r*.65f,0xb9683f); }
            // The railroad, and every roof in town.
            float rail=Country.TownX+Town.Rail; Stamp(rail,4,.35f,Country.MaxZ,0x4a3a34); for(float z=Country.MinZ;z<Country.MaxZ;z+=2.5f) Stamp(rail,z,1.2f,.25f,0x4a3a34);
            foreach(var l in Town.Lots) { var c=l.At(0,-l.d/2); bool side=l.turn%180!=0; Stamp(Country.TownX+c.x,Country.TownZ+c.z,(side?l.d:l.w)/2,(side?l.w:l.d)/2,l.Home?0x8a5236:0x653326); }
            foreach(int s in new[]{-1,1}) { Stamp(s*30.6f,-14.3f,.3f,22.3f,0x7a4a30); Stamp(s*16.4f,-36.6f,14.4f,.3f,0x7a4a30); }
            Stamp(30.6f,0,.5f,1.9f,0xfbe3ad); Stamp(-4.6f,4.4f,2.6f,2.2f,0xa34b31);
            wideChart=new Texture2D(w,h,TextureFormat.RGBA32,false,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            wideChart.SetPixels32(dots); wideChart.Apply(false);
        }

        // In test mode, Shift and a click on either map jumps there. From the developer panel, a plain click does.
        bool jumping;
        void OpenJump() { devOpen=false; ClosePanels(); CloseMenus(); mapOpen=wideMap=jumping=true; }
        bool Jumps(Event e) => sandbox && e.button==0 && (jumping || e.shift);
        void JumpTo(Vector3 to)
        {
            mapOpen=jumping=false; waypoint=null;
            var open=Country.Open(to.x,to.z,(a,b)=>!Country.Inside(a,b) || Closed(new Vector3(a,0,b)));
            Change(Place.Ranch,new(open.x,0,open.z),Vector3.back); Play("Whoosh");
            int site=Country.SiteAt(pos.x,pos.z);
            devNote="At "+(site>=0?Country.Sites[site].name:Country.Area(pos.x,pos.z))+"."; Tell(devNote);
        }
        // Outdoors, wherever the rancher happens to be now.
        bool Closed(Vector3 at) { var now=place; place=Place.Ranch; bool shut=Solid(at); place=now; return shut; }

        void OpenMap()
        {
            ClosePanels(); CloseMenus(); mapOpen=!mapOpen; jumping=false;
            if(!mapOpen) return;
            wideMap=Outdoors && !OnRanch;
            if(!wideMap) DrawMap();
        }
        void TurnMap() { wideMap=!wideMap; if(!wideMap) DrawMap(); Play("Menu8"); }

        void CountryMap()
        {
            DrawCountry();
            float x=Width/2-548,y=Height/2-326;
            Frame(x,y,1096,652);
            Text(x+26,y+14,546,jumping?"Go anywhere":"Dry Creek Country",29,Gold,true);
            Text(x+400,y+23,300,"NORTH    ↑",16,Muted,false,TextAnchor.MiddleCenter);
            Text(x+670,y+21,400,state.FoundCount+" of "+Country.Sites.Length+" places found",18,Ivory,true,TextAnchor.MiddleRight);
            var r=new Rect(x+28,y+64,1040,500);
            Fill(new Rect(r.x-3,r.y-3,r.width+6,r.height+6),Ink(0x5a3a26));
            GUI.DrawTexture(r,wideChart);
            Vector2 Point(float a,float b) => new(r.x+(a-ChartWest)/ChartWide*r.width,r.yMax-(b-ChartSouth)/ChartDeep*r.height);
            void Label(float a,float b,string name,Color ink,float down=0)
            {
                var t=Point(a,b); float w=name.Length*7.6f+18;
                Fill(new Rect(t.x-w/2,t.y-12+down,w,24),Ebony);
                Text(t.x-w/2,t.y-13+down,w,name,14,ink,false,TextAnchor.MiddleCenter);
            }
            Label(0,-14,"River Ranch",Gold); Label(Country.TownX+5,Country.TownZ+46,"Dry Creek",Gold);
            for(int i=0;i<Country.Sites.Length;i++)
            {
                var s=Country.Sites[i];
                bool known=state.Found(i) || jumping;
                if(!known && !state.surveyed) continue;
                var t=Point(s.x,s.z);
                Fill(new Rect(t.x-6,t.y-6,12,12),Ebony); Fill(new Rect(t.x-4,t.y-4,8,8),known?Gold:Muted);
                Label(s.x,s.z,known?s.name:"?",known?Ivory:Muted,21);
            }
            void Pin(Vector3 at,Color color)
            {
                Vector2 t=Point(at.x,at.z);
                Fill(new Rect(t.x-8,t.y-8,16,16),Ebony); Fill(new Rect(t.x-5,t.y-5,10,10),color);
            }
            if(state.horse.owned && !riding) Pin(HorseAt,new Color(.93f,.62f,.2f));
            if(waypoint.HasValue) Pin(waypoint.Value,Color.white);
            Pin(place==Place.Cabin?cabin:pos,new Color(1,.28f,.12f));
            var e=Event.current;
            if(e.type==EventType.MouseDown && r.Contains(e.mousePosition))
            {
                var at=new Vector3(ChartWest+(e.mousePosition.x-r.x)/r.width*ChartWide,0,ChartSouth+(r.yMax-e.mousePosition.y)/r.height*ChartDeep);
                if(Jumps(e))
                {
                    for(int i=0;i<Country.Sites.Length;i++) if((new Vector3(Country.Sites[i].x,0,Country.Sites[i].z)-at).sqrMagnitude<64) at=SiteSpot(i);
                    e.Use(); JumpTo(at); return;
                }
                waypoint=e.button==0?at:null;
                if(e.button==0)
                    for(int i=0;i<Country.Sites.Length;i++)
                        if((state.Found(i) || state.surveyed) && (new Vector3(Country.Sites[i].x,0,Country.Sites[i].z)-at).sqrMagnitude<64) waypoint=SiteSpot(i);
                e.Use();
            }
            if(jumping) Text(x+28,y+578,760,"Click any spot to stand there. Click a name to go to that place.",16,Ivory);
            else Text(x+28,y+578,760,"Red marks you"+(state.horse.owned?". Gold marks "+state.horse.name:"")+". Click to set a destination. Right click clears it.",16,Ivory);
            Text(x+28,y+607,760,jumping?"Tab opens the ranch map, which works the same way. Escape goes back to the game.":sandbox?"Test mode    /    Shift and click to jump there.":state.surveyed?"A question mark is a place you have seen from the hill but not visited.":"Trails lead off the road. Climb a high place to see more of them.",15,Muted);
            if(Button(new(x+806,y+578,262,40),"Ranch survey","Tab")) TurnMap();
        }
    }
}
