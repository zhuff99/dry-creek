using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        bool mapOpen;
        Plot barnPin;
        Plot pasturePin;
        int clearing;
        Texture2D chart;
        int treeCount,rockCount,brushCount,openCount,usedCount,toughCount;
        Vector3? waypoint;
        // Dots to a plot on the chart, and points to a plot on the screen.
        const int Unit=10; const float Inch=6;
        static Color32 Ink(int rgb) => new((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

        void DrawMap()
        {
            barnPin=state.Barn??state.SuggestedSite();
            pasturePin=layingPasture?state.SuggestedGate(out clearing):null;
            if(layingPasture && state.Barn==null) barnPin=null;
            const int w=RanchLand.Width*Unit,h=RanchLand.Height*Unit;
            if(!chart) chart=new Texture2D(w,h,TextureFormat.RGBA32,false,false){filterMode=FilterMode.Bilinear};
            var dots=new Color32[w*h];
            treeCount=rockCount=brushCount=openCount=usedCount=toughCount=0;
            var giants=new System.Collections.Generic.List<(int u,int v,bool tree)>();
            void Block(int x,int y,int width,int height,int color)
            {
                Color32 c=Ink(color);
                for(int b=Mathf.Max(0,y);b<Mathf.Min(h,y+height);b++)
                for(int a=Mathf.Max(0,x);a<Mathf.Min(w,x+width);a++) dots[b*w+a]=c;
            }
            for(int x=-RanchLand.Edge;x<=RanchLand.Edge;x++)
            for(int z=RanchLand.South;z<=RanchLand.North;z++)
            {
                int u=(x+RanchLand.Edge)*Unit,v=(z-RanchLand.South)*Unit;
                bool track=z==0 || z==RanchLand.Cross && Mathf.Abs(x)<=RanchLand.HomeEdge || x==0;
                var p=state.At(x,z);
                int baseColor=x<0 && z<-6 || z<-21 ? 0xbaba73:0xe4bc79;
                if(p==null) baseColor=track?0xf7d899:0xc99255;
                if(p!=null && !RanchLand.Home(x,z)) baseColor=x>RanchLand.HomeEdge?0xc79a62:0xa3a363;
                if(RanchLand.Shore(x,z)<1.2f || z==8) baseColor=0x37888c;
                Block(u,v,10,10,baseColor);
                if(p==null) continue;
                // Giants fill the ground they hold. Anything your tools can't take yet is drawn darker.
                var giant=state.Giant(p); bool able=state.Able(p.obstacle);
                if(giant!=null) Block(u,v,10,10,Growth.Tree(giant.obstacle)?0x94a35c:0xc08f63);
                if(!able) toughCount++;
                switch(p.obstacle==Obstacle.None?Obstacle.None:Growth.Of(p.obstacle).tool==Tool.Axe?Obstacle.Oak:Growth.Of(p.obstacle).tool==Tool.Pick?Obstacle.Stone:Obstacle.Brush)
                {
                    case Obstacle.Oak when giant!=null: giants.Add((u,v,true)); treeCount++; break;
                    case Obstacle.Stone when giant!=null: giants.Add((u,v,false)); rockCount++; break;
                    case Obstacle.Oak:
                        treeCount++;
                        Block(u+4,v,2,5,0x593428); Block(u+1,v+3,8,5,able?0x265840:0x16362c);
                        Block(u+3,v+6,4,4,able?0x3d7848:0x23503c); break;
                    case Obstacle.Stone:
                        rockCount++;
                        Block(u+1,v+1,8,6,able?0x685757:0x3f3238); Block(u+2,v+4,6,4,able?0x8d7b71:0x5f5050); break;
                    case Obstacle.Brush:
                        brushCount++;
                        Block(u+2,v+3,5,2,0x73712e); Block(u+4,v+4,2,4,0x656426); break;
                    default:
                        if(p.piece!=Piece.None || p.tilled)
                        {
                            usedCount++;
                            Block(u,v,10,10,p.piece!=Piece.None?0x673c31:0xa25f35);
                            if(p.plant!=Plant.None) Block(u+2,v+2,6,6,0xfdd642);
                        }
                        else openCount++;
                        break;
                }
            }
            foreach(var (u,v,tree) in giants)
            {
                if(tree) { Block(u+3,v-6,4,10,0x593428); Block(u-7,v-1,24,13,0x16362c); Block(u-4,v+6,18,11,0x23503c); }
                else { Block(u-7,v-5,24,13,0x3f3238); Block(u-3,v+2,16,12,0x5f5050); Block(u+2,v+6,4,3,0xe0b04c); }
            }
            foreach(var field in state.pastures)
            {
                foreach(var plot in field.ground)
                    Block((plot.x+RanchLand.Edge)*Unit,(plot.z-RanchLand.South)*Unit,10,10,state.Winter?0xbdd9e1:field==state.grazing?0x489343:0x93af53);
                foreach(var gate in field.gates)
                    Block((gate.x+RanchLand.Edge)*Unit,(gate.z-RanchLand.South)*Unit,10,10,0xffd55a);
            }
            const int hx=(RanchLand.Edge-RanchLand.HomeEdge)*Unit,hy=(RanchLand.HomeSouth-RanchLand.South)*Unit;
            Block(hx+235,hy+375,50,49,0x653326);
            Block(hx+238,hy+379,44,43,0xa34b31);
            Block(hx+251,hy+379,16,13,0xfbd68f);
            Block(hx+330,hy+380,13,15,0x3e7e89);
            Block(hx+397,hy+382,26,21,0x32665c);
            chart.SetPixels32(dots); chart.Apply(false);
        }

        void RanchMap()
        {
            float x=Width/2-493,y=Height/2-298;
            Frame(x,y,986,596);
            Text(x+26,y+16,546,"River Ranch",29,Gold,true);
            Text(x+335,y+23,298,"NORTH    ↑     /     Creek",16,Muted,false,TextAnchor.MiddleRight);
            var r=new Rect(x+26,y+70,RanchLand.Width*Inch,RanchLand.Height*Inch);
            GUI.DrawTexture(r,chart);
            Vector2 Point(float a,float b) => new(r.x+(a+RanchLand.Edge+.5f)*Inch,r.y+(RanchLand.North+.5f-b)*Inch);
            void Label(float a,float b,string name,int width)
            {
                var t=Point(a,b);
                if(pasturePin!=null && Mathf.Abs(a-pasturePin.x)<width*.08f+5 && Mathf.Abs(b-pasturePin.z-2.5f)<7) return;
                Fill(new Rect(t.x-width/2,t.y-13,width,26),Ebony);
                Text(t.x-width/2,t.y-14,width,name,14,Ivory,false,TextAnchor.MiddleCenter);
            }
            Label(-19,-8,"Cottonwood Grove",150);
            Label(18,-8,"Red Rock Flats",129);
            Label(-16,-25,"Willow Pond",110);
            Label(15,-25,"South Pasture",120);
            Label(41,0,"Town   →",81);
            Label(-40,-32,"West Forty",96); Label(40,-32,"East Forty",94); Label(0,-52,"Back Forty",96);
            bool built=barnPin?.piece==Piece.Barn;
            Rect site=default;
            if(barnPin!=null)
            {
                int w=built?Plans.Width(barnPin):5,d=built?Plans.Depth(barnPin):4;
                Vector2 corner=Point(barnPin.x,barnPin.z+d-1);
                site=new Rect(corner.x-Inch/2,corner.y-Inch/2,w*Inch,d*Inch);
                Fill(site,Ebony);
                Fill(new Rect(site.x+2,site.y+2,site.width-4,site.height-4),built?new Color(.8f,.22f,.13f):new Color(.16f,.95f,.94f));
                var door=site.center+new Vector2(-Mathf.Sin(barnPin.turn*Mathf.PI/2),Mathf.Cos(barnPin.turn*Mathf.PI/2))*9;
                Fill(new Rect(door.x-3,door.y-3,6,6),Ebony);
            }
            Rect suggested=default;
            if(pasturePin!=null)
            {
                var t=Point(pasturePin.x,pasturePin.z);
                suggested=new Rect(t.x-3.5f*Inch,t.y-5.5f*Inch,7*Inch,6*Inch);
                Color cyan=new(.16f,.95f,.94f);
                Fill(new Rect(suggested.x,suggested.y,suggested.width,2),cyan);
                Fill(new Rect(suggested.x,suggested.yMax-2,suggested.width,2),cyan);
                Fill(new Rect(suggested.x,suggested.y,2,suggested.height),cyan);
                Fill(new Rect(suggested.xMax-2,suggested.y,2,suggested.height),cyan);
                Fill(new Rect(t.x-3,t.y-3,6,6),Ebony);
            }
            void Pin(Vector3 location,Color color)
            {
                Vector2 t=Point(location.x,location.z);
                Fill(new Rect(t.x-8,t.y-8,16,16),Ebony);
                Fill(new Rect(t.x-5,t.y-5,10,10),color);
            }
            if(state.horse.owned && Country.Ranch(HorseAt.x,HorseAt.z) && !riding) Pin(HorseAt,new Color(.93f,.62f,.2f));
            if(waypoint.HasValue && Country.Ranch(waypoint.Value.x,waypoint.Value.z)) Pin(waypoint.Value,Color.white);
            if(!Outdoors || OnRanch) Pin(place==Place.Cabin?cabin:pos,new Color(1,.28f,.12f));
            var evt=Event.current;
            if(evt.type==EventType.MouseDown && r.Contains(evt.mousePosition))
            {
                int a=Mathf.FloorToInt((evt.mousePosition.x-r.x)/Inch)-RanchLand.Edge;
                int b=RanchLand.North-Mathf.FloorToInt((evt.mousePosition.y-r.y)/Inch);
                if(Jumps(evt)) { evt.Use(); JumpTo(new(a,0,b)); return; }
                waypoint=evt.button==0?new Vector3(a,0,b):null;
                if(evt.button==0 && site.Contains(evt.mousePosition))
                    waypoint=new Vector3(barnPin.x+(site.width/Inch-1)/2,0,barnPin.z+(site.height/Inch-1)/2)
                        +Quaternion.Euler(0,barnPin.turn*90,0)*Vector3.back*2.5f;
                if(evt.button==0 && suggested.Contains(evt.mousePosition))
                    waypoint=new Vector3(pasturePin.x,0,pasturePin.z-1);
                evt.Use();
            }
            float side=x+671;
            Text(side,y+61,282,"Land survey",21,Gold,true);
            void Row(int n,string name,string value)
            {
                Text(side,y+106+n*33,209,name,16,Ivory);
                Text(side+195,y+106+n*33,83,value,16,Gold,true,TextAnchor.MiddleRight);
            }
            Row(0,"Open ground",openCount.ToString());
            Row(1,"Farmed or built",usedCount.ToString());
            Row(2,"Trees   /   Axe",treeCount.ToString());
            Row(3,"Rocks   /   Pickaxe",rockCount.ToString());
            Row(4,"Brush   /   Scythe",brushCount.ToString());
            Row(5,"Need a better tool",toughCount.ToString());
            Fill(new Rect(side,y+301,277,1),Muted);
            Text(side,y+309,290,"Working the land",20,Gold,true);
            string[] lines={state.pastures.Count>0?"Pastures   "+state.pastures.Count+"    /    Gold gates":"Hold left click to clear debris.","Shift + click to cut a row of brush.","Hoe to till. Right click to level.","Equip the saw and press B to build.",
                built?"Click the red barn to mark its door.":barnPin!=null?"Click the cyan plot for a barn site.":"Clear a 5 × 4 plot for a barn."};
            if(layingPasture) lines=new[]{
                pasturePin==null?"No suitable site found.":"Cyan outline    /    Suggested pasture",
                pasturePin==null?"Find 7 × 6 tiles of bare ground.":clearing==0?"This site is ready to build.":"Obstacles to clear    "+clearing,
                "Click the site to mark the approach.","Aim at the black gate tile.","23 wood    /    10 energy"};
            for(int i=0;i<lines.Length;i++) Text(side,y+347+30*i,299,lines[i],15,Ivory);
            if(sandbox) Text(r.x,y+538,630,jumping?"Click any spot to stand there.":"Test mode    /    Shift and click to jump there.",16,Ivory);
            else Text(r.x,y+538,630,"Red marks you"+(state.horse.owned?". Gold marks "+state.horse.name:"")+". Click to set a destination. Right click clears it.",16,Ivory);
            if(Button(new(side,y+532,277,40),"Map of the country","Tab")) TurnMap();
        }

        void LocationHint()
        {
            int site=Country.SiteAt(pos.x,pos.z);
            string area=site>=0?Country.Sites[site].name:Country.Area(pos.x,pos.z);
            float x=Width-263;
            Fill(new Rect(x,Height-81,238,60),Ebony);
            Text(x+11,Height-79,216,area,16,Ivory,true,TextAnchor.MiddleCenter);
            string help=riding?(sprinting?"Galloping      •      M   Map":"Shift   Gallop      •      M   Map"):sprinting?"Sprinting      •      M   Map":"Shift   Sprint      •      M   Map";
            if(waypoint.HasValue)
            {
                Vector3 d=waypoint.Value-pos;
                float angle=Mathf.Atan2(Vector3.Dot(d,view.Right),Vector3.Dot(d,view.Forward));
                string[] arrows={"↑","↗","→","↘","↓","↙","←","↖"};
                help=arrows[(Mathf.RoundToInt(angle*4/Mathf.PI)+8)%8]+"    "+Mathf.CeilToInt(d.magnitude)+" tiles    •    M   Map";
            }
            Text(x+10,Height-52,218,help,15,Gold,false,TextAnchor.MiddleCenter);
        }
    }
}
