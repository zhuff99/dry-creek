using System;
using System.Collections.Generic;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // The field guide: a leather book with a tab for every part of life at Dry Creek.
    // GuidePages.cs holds the words. This is the binding.
    public partial class RanchGame
    {
        const float BookW=1280,BookH=720,PageW=478,PageH=596,PageY=58,LeftX=104,RightX=LeftX+PageW,TextW=398;
        static readonly Color Sepia=new(.225f,.135f,.085f),Faded=new(.43f,.30f,.20f),Oxblood=new(.50f,.135f,.095f),Rust=new(.70f,.33f,.13f),Moss=new(.27f,.38f,.17f);
        Texture2D paper,leather,tabShape,shade,brass,roundel;
        Font hand;
        int spread_;
        float flipAt=-9;
        bool flipBack;
        readonly Dictionary<string,Texture2D> plates=new();
        float cx,cy;              // Where the next line goes.
        public string bookSpill=""; // Pages with more on them than fits. The checks read this.

        void OpenGuide(int tab=-1)
        {
            ClosePanels(); mapOpen=settingsOpen=confirmQuit=false; guideOpen=true;
            if(tab>=0) spread_=Array.FindIndex(Spreads,s=>s.tab==tab);
            state.Milestones(); BindBook(); Play("Menu8");
        }

        void GuideKeys()
        {
            if(!guideOpen) return;
            if(Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.PageDown) || Input.mouseScrollDelta.y<-.1f) TurnTo(spread_+1);
            else if(Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.PageUp) || Input.mouseScrollDelta.y>.1f) TurnTo(spread_-1);
            int tab=Spreads[spread_].tab,next=tab+(Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)?1:Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)?-1:0);
            if(next!=tab && next>=0 && next<Tabs.Length) TurnTo(Array.FindIndex(Spreads,s=>s.tab==next));
        }

        void TurnTo(int next)
        {
            next=Mathf.Clamp(next,0,Spreads.Length-1);
            if(next==spread_ || Time.unscaledTime-flipAt<.12f) return;
            flipBack=next<spread_; spread_=next; flipAt=Time.unscaledTime;
            Play("Grass2");
        }

        // Makes the paper, the cover and the pictures the first time the book is opened.
        void BookMaterials()
        {
            if(paper) return;
            hand=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Book Antiqua","Times New Roman"},17);
            Texture2D Draw(int w,int h,Func<float,float,Color> ink)
            {
                var t=new Texture2D(w,h,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,hideFlags=HideFlags.DontSave};
                var dots=new Color[w*h];
                for(int y=0;y<h;y++) for(int x=0;x<w;x++) dots[y*w+x]=ink(x,y);
                t.SetPixels(dots); t.Apply(true); return t;
            }
            float Cloud(float x,float y) => Mathf.PerlinNoise(x,y)*.6f+Mathf.PerlinNoise(x*2.3f+9,y*2.3f+4)*.28f+Mathf.PerlinNoise(x*6.1f+2,y*6.1f+7)*.12f;
            paper=Draw(480,600,(x,y) =>
            {
                var c=Color.Lerp(new Color(.955f,.885f,.725f),new Color(.875f,.765f,.565f),Mathf.SmoothStep(0,1,Cloud(x*.011f,y*.011f)*1.5f-.35f));
                // Darker and rougher toward the three outer edges. The fourth is sewn into the spine.
                float edge=Mathf.Min(480-x,Mathf.Min(y,600-y))+Cloud(x*.05f,y*.05f)*13-7;
                c=Color.Lerp(new Color(.61f,.425f,.24f),c,Mathf.SmoothStep(.12f,1,edge/42));
                float fiber=Mathf.PerlinNoise(x*.55f,y*.05f+3)-.5f; c*=1+fiber*.045f+(Mathf.PerlinNoise(x*.9f,y*.9f)-.5f)*.05f;
                // A ring where somebody set down a cup.
                float ring=Mathf.Abs(Mathf.Sqrt((x-395)*(x-395)+(y-92)*(y-92))-46+Cloud(x*.08f,y*.08f)*4);
                c=Color.Lerp(c,new Color(.66f,.47f,.27f),Mathf.Clamp01(1-ring/3.2f)*.26f*Mathf.Clamp01(Cloud(x*.03f+5,y*.03f)*2.2f-.5f));
                c.a=Mathf.Clamp01(edge/2.2f+.6f); return c;
            });
            leather=Draw(320,200,(x,y) =>
            {
                float n=Cloud(x*.05f,y*.05f),grain=Mathf.PerlinNoise(x*.42f,y*.42f);
                var c=Color.Lerp(new Color(.235f,.115f,.070f),new Color(.385f,.205f,.115f),n*.75f+grain*.35f-.1f);
                float edge=Mathf.Min(Mathf.Min(x,320-x),Mathf.Min(y,200-y));
                if(edge>5.2f && edge<6.4f) c=Color.Lerp(c,new Color(.80f,.60f,.29f),.75f);
                c*=Mathf.Lerp(.55f,1,edge/9); float r=5,dx=Mathf.Max(0,r-Mathf.Min(x,319-x)),dy=Mathf.Max(0,r-Mathf.Min(y,199-y));
                c.a=Mathf.Clamp01(r-Mathf.Sqrt(dx*dx+dy*dy)+.5f); return c;
            });
            tabShape=Draw(128,44,(x,y) =>
            {
                float dx=Mathf.Max(0,x-117),dy=Mathf.Max(0,Mathf.Abs(y-21.5f)-11.5f),light=.90f+.10f*Mathf.PerlinNoise(x*.3f,y*.3f)-(y<4?.22f:0)+(y>39?.10f:0)-Mathf.Clamp01((14-x)/14)*.35f;
                return new Color(light,light,light,Mathf.Clamp01(10.5f-Mathf.Sqrt(dx*dx+dy*dy)));
            });
            shade=Draw(64,2,(x,y)=>new Color(.16f,.08f,.04f,Mathf.Pow(1-x/63,2.2f)*.62f));
            brass=Draw(48,48,(x,y) =>
            {
                float d=x+(47-y),rivet=Mathf.Sqrt((x-13)*(x-13)+(y-34)*(y-34));
                var c=Color.Lerp(new Color(.93f,.74f,.38f),new Color(.56f,.38f,.15f),Mathf.Clamp01(d/47+(Mathf.PerlinNoise(x*.2f,y*.2f)-.5f)*.5f));
                if(d>39) c*=.72f; if(rivet<4) c=Color.Lerp(new Color(1,.93f,.67f),new Color(.45f,.28f,.1f),rivet/4);
                c.a=Mathf.Clamp01(45-d); return c;
            });
            roundel=Draw(48,48,(x,y)=>new Color(1,1,1,Mathf.Clamp01(23-Mathf.Sqrt((x-23.5f)*(x-23.5f)+(y-23.5f)*(y-23.5f)))));
            photos.AddRange(new[]{paper,leather,tabShape,shade,brass,roundel});
        }

        void BindBook()
        {
            BookMaterials();
            if(plates.Count>0) return;
            Pictures(take => Plates((name,model,tilt,spin)=>plates[name]=take(model,Quaternion.Euler(-tilt,0,0)*Quaternion.Euler(0,spin,0))),256);
        }

        // Adds one model to another, turned about its own joint.
        static void Join(Model into,Model part,float x,float y,float z,float pitch=0,float scale=1)
        {
            double r=pitch*Math.PI/180; float c=(float)Math.Cos(r),s=(float)Math.Sin(r);
            V Turn(V p) => new(p.X,p.Y*c-p.Z*s,p.Y*s+p.Z*c);
            for(int i=0;i<part.points.Count;i++) { into.points.Add(Turn(part.points[i])*scale+new V(x,y,z)); into.normals.Add(Turn(part.normals[i])); }
            into.colors.AddRange(part.colors); into.surface.AddRange(part.surface); into.part.AddRange(part.part);
        }

        // Everything pictured in the book, taken from the models in the game.
        static void Plates(Action<string,Model,float,float> take)
        {
            Model Plot_(Plot p) { p.x=20; p.z=-8; return FarmModels.Tile(p); }
            take("corn",Plot_(new Plot{tilled=true,plant=Plant.Corn,growth=4}),18,25); take("beans",Plot_(new Plot{tilled=true,plant=Plant.Beans,growth=3}),18,25);
            take("hay",Plot_(new Plot{tilled=true,plant=Plant.Hay,growth=3}),18,25);
            take("soil",Plot_(new Plot{tilled=true}),32,25); take("seeded",Plot_(new Plot{tilled=true,wet=true,plant=Plant.Corn}),32,25); take("sprout",Plot_(new Plot{tilled=true,wet=true,plant=Plant.Corn,growth=2}),26,25);
            for(int k=1;k<Growth.Count;k++) { var kind=(Obstacle)k; take(kind.ToString(),FarmModels.Tile(new Plot{x=kind==Obstacle.Slab || kind==Obstacle.Boulder?20:-20,z=-12,obstacle=kind}),14,28); }
            foreach(var piece in new[]{Piece.Barn,Piece.Shed,Piece.Dairy,Piece.Mill,Piece.Smokehouse,Piece.Cannery,Piece.Workshop,Piece.Silo,Piece.Trough,Piece.Fence,Piece.Gate,Piece.Lantern,Piece.Hitch,Piece.Bench,Piece.Arbor,Piece.Flowers})
                take(piece.ToString(),Plot_(new Plot{piece=piece}),16,28);
            Model Beast(int pen)
            {
                bool cow=pen<3; var m=new Model(); Join(m,Beasts.Body(pen),0,0,0); Join(m,Beasts.Head(pen),0,cow?1.419f:.869f,cow?-.975f:-.308f);
                for(int k=0;k<(cow?4:2);k++) Join(m,Beasts.Leg(cow,pen),(k%2==0?-1:1)*(cow?.32f:.112f),cow?.721f:.324f,cow?(k<2?-.59f:.58f):0);
                return m;
            }
            take("cow",Beast(0),8,58); take("hen",Beast(3),8,50);
            var horse=new Model(); Join(horse,HorseModels.Body(0,true),0,0,0); Join(horse,HorseModels.Neck(0,true),0,1.25f,-.74f); Join(horse,HorseModels.Head(0,true),0,1.89f,-1.11f); Join(horse,HorseModels.Tail(0),0,1.29f,.93f);
            for(int i=0;i<4;i++) { Join(horse,HorseModels.Thigh(0,i>1),HorseModels.LegX[i],HorseModels.Hip,HorseModels.LegZ[i]); Join(horse,HorseModels.Shin(0,i>1),HorseModels.LegX[i],HorseModels.Hip+HorseModels.Knee,HorseModels.LegZ[i]); }
            take("horse",horse,5,62);
            var antelope=Beasts.Pronghorn(true); for(int k=0;k<4;k++) Join(antelope,Beasts.PronghornLeg(),(k%2*2-1)*.13f,.66f,k<2?-.36f:.36f);
            take("pronghorn",antelope,5,60); take("coyote",Beasts.Coyote(),8,55); take("rattler",Beasts.Rattler(),24,40); take("quail",Critters.Bird(Fowl.Quail,false),8,55); take("prairie dog",Critters.PrairieDog(),6,30); take("rabbit",Critters.Rabbit(false),8,58);
            var gun=Sidearm.Frame(); Join(gun,Sidearm.Drum(),0,Sidearm.Bore,Sidearm.DrumZ); Join(gun,Sidearm.Hammer(),Sidearm.HammerPin.X,Sidearm.HammerPin.Y,Sidearm.HammerPin.Z); take("revolver",gun,0,90);
            var people=new (string name,Func<Model> make)[]{("rancher",()=>Figures.Whole(Figures.Rancher)),("ruth",()=>MainStreet.Person(6)),("amos",()=>MainStreet.Person(4)),("elias",()=>MainStreet.Person(5)),("gus",Landmarks.Prospector)};
            var sitting=Array.ConvertAll(people,one=>System.Threading.Tasks.Task.Run(one.make)); for(int i=0;i<people.Length;i++) take(people[i].name,sitting[i].Result,4,20);
            take("house",Frontier.House(0,false),14,28);
            foreach(int i in new[]{Country.Arch,Country.Homestead,Country.Station,Country.Camp,Country.Mine,Country.Mission,Country.BootHill,Country.Coach,Country.Bridge}) take("site"+i,Landmarks.Build(i),22,24);
        }

        void Guide()
        {
            BindBook();
            var before=GUI.matrix;
            // The book is laid out once at its own size, so nothing ever falls off a page.
            float fit=Mathf.Min(Screen.width/BookW,Screen.height/BookH);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-BookW*fit)/2,(Screen.height-BookH*fit)/2,0),Quaternion.identity,new Vector3(fit,fit,1));
            Fill(new Rect(-900,-900,3200,2700),new Color(.045f,.027f,.04f,.42f));
            void Pic(Rect r,Texture2D t,Color c) { GUI.color=c; GUI.DrawTexture(r,t); GUI.color=Color.white; }
            void Flip(Rect r,Texture2D t,Rect uv) => GUI.DrawTextureWithTexCoords(r,t,uv);
            var open=Spreads[spread_];

            // Tabs first, so all but the open one tuck in behind the pages.
            Pic(new Rect(LeftX-32,PageY-26,PageW*2+64,PageH+58),shade,new Color(0,0,0,0));
            Fill(new Rect(LeftX-20,PageY-12,PageW*2+54,PageH+42),new Color(0,0,0,.30f));
            Pic(new Rect(LeftX-28,PageY-24,PageW*2+56,PageH+48),leather,Color.white);
            for(int i=0;i<Tabs.Length;i++) if(i!=open.tab) DrawTab(i,false);
            // The rest of the pages, stacked up on either side.
            float read=spread_/(float)(Spreads.Length-1);
            for(int i=3;i>=1;i--)
            {
                float l=1+i*3.2f*(.35f+read),r=1+i*3.2f*(1.35f-read);
                Fill(new Rect(LeftX-l,PageY+3+i,PageW,PageH-5),i%2==0?new Color(.80f,.69f,.50f):new Color(.68f,.55f,.37f)); Fill(new Rect(RightX+r,PageY+3+i,PageW,PageH-5),i%2==0?new Color(.80f,.69f,.50f):new Color(.68f,.55f,.37f));
            }
            Flip(new Rect(LeftX,PageY,PageW,PageH),paper,new Rect(1,0,-1,1)); Flip(new Rect(RightX,PageY,PageW,PageH),paper,new Rect(0,0,1,1));
            Flip(new Rect(RightX-62,PageY,62,PageH),shade,new Rect(1,0,-1,1)); Flip(new Rect(RightX,PageY,62,PageH),shade,new Rect(0,0,1,1));
            foreach(int s in new[]{0,1}) foreach(int t in new[]{0,1})
                Flip(new Rect(s==0?LeftX-28:RightX+PageW-12,t==0?PageY-24:PageY+PageH-16,40,40),brass,new Rect(s,t,s==0?1:-1,t==0?1:-1));
            DrawTab(open.tab,true);

            for(int side=0;side<2;side++)
            {
                cx=side==0?LeftX+36:RightX+44; cy=PageY+30;
                (side==0?open.left:open.right)();
                if(cy>PageY+PageH-34 && !bookSpill.Contains(Tabs[open.tab].name+spread_+side)) bookSpill+=Tabs[open.tab].name+spread_+side+" by "+(cy-PageY-PageH+34).ToString("0")+"; ";
                Ink(cx,PageY+PageH-34,TextW,(spread_*2+side+1).ToString(),14,Faded,hand,false,TextAnchor.MiddleCenter);
            }

            // A turning leaf.
            float flip=(Time.unscaledTime-flipAt)/.26f;
            if(flip>=0 && flip<1)
            {
                float t=flipBack?1-flip:flip; bool right=t<.5f; float wide=PageW*Mathf.Abs(Mathf.Cos(t*Mathf.PI));
                GUI.color=Color.Lerp(new Color(.80f,.72f,.60f),Color.white,Mathf.Abs(t-.5f)*2);
                Flip(right?new Rect(RightX,PageY-5,wide,PageH+10):new Rect(RightX-wide,PageY-5,wide,PageH+10),paper,right?new Rect(0,0,1,1):new Rect(1,0,-1,1)); GUI.color=Color.white;
            }

            if(spread_>0 && Corner(new Rect(LeftX+16,PageY+PageH-40,96,30),"‹  Back",TextAnchor.MiddleLeft)) TurnTo(spread_-1);
            if(spread_<Spreads.Length-1 && Corner(new Rect(RightX+PageW-118,PageY+PageH-40,96,30),"Next  ›",TextAnchor.MiddleRight)) TurnTo(spread_+1);
            var shut=new Rect(BookW/2-250,PageY+PageH+27,500,28);
            Ink(shut.x,shut.y,shut.width,"H  or  Esc   Close          A  D  or  wheel   Turn the page          W  S   Next tab",14,Ivory,sans,false,TextAnchor.MiddleCenter);
            var cross=new Rect(RightX+PageW+34,PageY-42,64,30);
            Fill(cross,cross.Contains(Event.current.mousePosition)?new Color(.45f,.27f,.15f):Ebony); Ink(cross.x,cross.y,cross.width,"Close",15,Gold,sans,true,TextAnchor.MiddleCenter);
            if(GUI.Button(cross,GUIContent.none,GUIStyle.none)) CloseMenus();
            GUI.matrix=before;

            bool Corner(Rect r,string text,TextAnchor side)
            {
                Ink(r.x,r.y,r.width,text,15,r.Contains(Event.current.mousePosition)?Rust:Faded,hand,true,side);
                return GUI.Button(r,GUIContent.none,GUIStyle.none);
            }

            void DrawTab(int i,bool front)
            {
                var r=new Rect(RightX+PageW-(front?16:8),PageY+14+i*47,front?150:142,43);
                bool over=r.Contains(Event.current.mousePosition);
                var c=Tabs[i].color;
                Pic(new Rect(r.x+2,r.y+3,r.width,r.height),tabShape,new Color(0,0,0,.35f));
                Pic(r,tabShape,front?new Color(.96f,.89f,.73f):over?Color.Lerp(c,Color.white,.22f):c);
                Ink(r.x+(front?22:29),r.y+7,r.width-30,Tabs[i].name,16,front?Oxblood:new Color(1,.95f,.83f),serif,true,TextAnchor.MiddleLeft);
                if(GUI.Button(new Rect(r.x+8,r.y,r.width-8,r.height),GUIContent.none,GUIStyle.none)) TurnTo(Array.FindIndex(Spreads,s=>s.tab==i));
            }
        }

        // One line of lettering.
        void Ink(float x,float y,float w,string text,int size,Color c,Font font,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var style=new GUIStyle(GUI.skin.label){font=font,fontSize=size,alignment=align,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,wordWrap=false,clipping=TextClipping.Overflow,richText=true,padding=new RectOffset()};
            style.normal.textColor=style.hover.textColor=c; GUI.Label(new Rect(x,y,w,size+14),text,style);
        }

        // A paragraph. Returns its height.
        float Prose(float x,float y,float w,string text,int size,Color c)
        {
            var style=new GUIStyle(GUI.skin.label){font=hand,fontSize=size,alignment=TextAnchor.UpperLeft,wordWrap=true,richText=true,padding=new RectOffset()};
            style.normal.textColor=style.hover.textColor=c;
            var words=new GUIContent(text); float h=style.CalcHeight(words,w);
            GUI.Label(new Rect(x,y,w,h+4),words,style); return h;
        }

        void Heading(string text)
        {
            Ink(cx,cy,TextW,text,29,Oxblood,serif,true,TextAnchor.MiddleCenter); cy+=46;
            Rule(); cy+=12;
        }
        void Rule()
        {
            float mid=cx+TextW/2;
            foreach(int s in new[]{-1,1}) { Fill(new Rect(s<0?cx+34:mid+16,cy,TextW/2-50,2),Faded); Fill(new Rect(s<0?cx+34:mid+16,cy+4,TextW/2-50,1),Faded); }
            var was=GUI.matrix; GUIUtility.RotateAroundPivot(45,GUI.matrix.MultiplyPoint(new Vector3(mid,cy+2.5f,0))); Fill(new Rect(mid-4.5f,cy-2,9,9),Oxblood); GUI.matrix=was;
        }
        void Title2(string text) { cy+=6; Ink(cx,cy,TextW,text,19,Oxblood,serif,true); cy+=32; }
        void Para(string text,int size=17) => cy+=Prose(cx,cy,TextW,text,size,Sepia)+9;
        void Step(int n,string text)
        {
            GUI.color=Oxblood; GUI.DrawTexture(new Rect(cx,cy-1,27,27),roundel); GUI.color=Color.white;
            Ink(cx,cy-3,27,n.ToString(),15,new Color(1,.93f,.78f),serif,true,TextAnchor.MiddleCenter);
            cy+=Mathf.Max(28,Prose(cx+40,cy,TextW-40,text,17,Sepia))+8;
        }
        void Point(string text)
        {
            Ink(cx+3,cy-3,20,"•",19,Rust,hand,true); cy+=Prose(cx+22,cy,TextW-22,text,17,Sepia)+7;
        }
        // Keys set in type, then what they do.
        void Keys(string keys,string text,float width=150)
        {
            float x=cx,top=cy;
            foreach(string part in keys.Split(' '))
            {
                if(part=="+" || part=="or" || part=="to") { Ink(x,cy-1,part=="+"?14:22,part,14,Faded,hand,false,TextAnchor.MiddleCenter); x+=part=="+"?16:24; continue; }
                string key=part.Replace('_',' ');
                float w=Mathf.Max(27,14+key.Length*8.6f);
                Fill(new Rect(x,cy+1,w,26),Sepia); Fill(new Rect(x+1.5f,cy+2.5f,w-3,21),new Color(.985f,.945f,.85f));
                Ink(x,cy-2,w,key,14,Sepia,sans,true,TextAnchor.MiddleCenter); x+=w+4;
            }
            cy=top+Mathf.Max(27,Prose(cx+width,cy+2,TextW-width,text,16,Sepia)+2)+6;
        }
        void Tip(string text)
        {
            cy+=4; var style=new GUIStyle(GUI.skin.label){font=hand,fontSize=16,wordWrap=true,richText=true,padding=new RectOffset()};
            float h=style.CalcHeight(new GUIContent(text),TextW-32)+20;
            Fill(new Rect(cx,cy,TextW,h),new Color(.62f,.40f,.16f,.17f)); Fill(new Rect(cx,cy,4,h),Rust);
            Prose(cx+18,cy+10,TextW-32,text,16,Sepia); cy+=h+10;
        }
        void Plate(string name,float x,float y,float size)
        {
            if(plates.TryGetValue(name,out var t) && t) GUI.DrawTexture(new Rect(x,y,size,size),t,ScaleMode.ScaleToFit);
        }
        // Mounted pictures in a row, each with a caption.
        void Row(float size,params (string plate,string caption)[] items)
        {
            float gap=TextW/items.Length;
            for(int i=0;i<items.Length;i++)
            {
                float x=cx+gap*i+(gap-size)/2;
                Fill(new Rect(x-3,cy,size+6,size+6),Faded); Fill(new Rect(x-1.5f,cy+1.5f,size+3,size+3),new Color(.93f,.85f,.68f));
                Plate(items[i].plate,x+4,cy+7,size-8);
                Ink(cx+gap*i,cy+size+5,gap,items[i].caption,14,Sepia,hand,false,TextAnchor.MiddleCenter);
            }
            cy+=size+38;
        }
        // A picture beside a name and a line about it.
        void Entry(string plate,string name,string right,string text,float size=50)
        {
            Fill(new Rect(cx,cy,size,size),new Color(.93f,.85f,.68f)); Fill(new Rect(cx,cy,size,1),Faded); Fill(new Rect(cx,cy+size-1,size,1),Faded); Fill(new Rect(cx,cy,1,size),Faded); Fill(new Rect(cx+size-1,cy,1,size),Faded);
            if(plate.StartsWith("#")) GUI.DrawTexture(new Rect(cx+5,cy+5,size-10,size-10),Icon((Tool)Enum.Parse(typeof(Tool),plate.Substring(1)),1)); else Plate(plate,cx+2,cy+2,size-4);
            float x=cx+size+13,w=TextW-size-13;
            Ink(x,cy-4,w,name,17,Sepia,hand,true); Ink(x,cy-4,w,right,15,Rust,hand,true,TextAnchor.MiddleRight);
            float h=text==""?0:Prose(x,cy+25,w,text,15,Faded);
            cy+=Mathf.Max(size,25+h)+7;
        }
        void Check(bool done,string text,string how)
        {
            Fill(new Rect(cx,cy+2,19,19),Sepia); Fill(new Rect(cx+1.5f,cy+3.5f,16,16),new Color(.98f,.93f,.81f));
            if(done) Ink(cx,cy-7,24,"✓",24,Moss,sans,true,TextAnchor.MiddleCenter);
            Ink(cx+32,cy-3,TextW-32,text,17,done?Moss:Sepia,hand,true);
            if(!done) Prose(cx+32,cy+23,TextW-32,how,14,Faded);
            cy+=done?30:47;
        }
        // A ruled table. Column positions are fractions of the page.
        void Line(float[] at,Color c,bool bold,params string[] cells)
        {
            for(int i=0;i<cells.Length;i++) Ink(cx+at[i]*TextW,cy-3,(i+1<at.Length?at[i+1]-at[i]:1-at[i])*TextW,cells[i],15,c,hand,bold);
            Fill(new Rect(cx,cy+23,TextW,1),new Color(.43f,.30f,.20f,bold?.8f:.25f)); cy+=29;
        }
    }
}
