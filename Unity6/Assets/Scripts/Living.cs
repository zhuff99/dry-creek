using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace DryCreek
{
    // What a wild thing just said or did, for the ears.
    public enum Cry { Song,Flutter,Whir,Caw,Screech,Honk,Quack,Bark,Tick,Splash,Rustle,Step }

    // Birds, bugs and small game. There are only a few dozen of each and they keep to wherever the rancher is, settling
    // out of sight ahead, so the whole country feels lived in for the price of one meadow.
    public sealed partial class RanchView
    {
        public readonly List<(Cry cry,Vector3 at,int kind)> cries=new();
        void Say(Cry cry,Vector3 at,int kind=0) { if(cries.Count<24) cries.Add((cry,at,kind)); }
        // A dice cup of its own, so nothing wild ever changes what the farm rolls.
        readonly System.Random dice=new(90210);
        float Roll(float a,float b) => a+(b-a)*(float)dice.NextDouble();
        Vector3 Around(Vector3 at,float near,float far) { float a=Roll(0,6.2832f),r=Roll(near,far); return new(at.x+r*Mathf.Sin(a),0,at.z+r*Mathf.Cos(a)); }
        // The same, but in the half of the world somebody is walking into.
        Vector3 Ahead(Vector3 at,float near,float far) { float a=Mathf.Atan2(bearing.x,bearing.z)+Roll(-1.7f,1.7f),r=Roll(near,far); return new(at.x+r*Mathf.Sin(a),0,at.z+r*Mathf.Cos(a)); }
        Vector3 bearing=Vector3.forward,lastSpot; float pace;
        static float Flat(Vector3 a,Vector3 b) { float x=a.x-b.x,z=a.z-b.z; return Mathf.Sqrt(x*x+z*z); }
        static float SurfaceOf(Vector3 at) => Country.CreekDistance(at.x,at.z)<1.5f?Country.CreekTop:RanchLand.Shore(at.x,at.z)<.9f?RanchLand.PondTop:Level(at);

        // ---- Birds ----
        enum Haunt { Perch,Meadow,Water,Covey }
        sealed class Bird
        {
            public Transform root,sat,air; public Creature perch,fly; public Vector3 from,mid,to,at,way=Vector3.forward;
            public float t=1,seconds=1,delay=-1,wait,peck,phase; public bool flying; public Vector3 hopFrom,hopTo; public float hop=1;
        }
        sealed class Flock { public float away; public Fowl kind; public Haunt haunt; public Bird[] birds; public Vector3 home; public bool placed; public float restless,walk,sing; }
        readonly List<Flock> flocks=new();
        static Task<Vector3[][]> perching;
        const float PerchCell=24; const int PerchWide=(int)((Country.East-Country.West)/PerchCell)+1,PerchDeep=(int)((Country.North-Country.South)/PerchCell)+1;
        static int PerchBin(float x,float z) => Mathf.Clamp((int)((z-Country.South)/PerchCell),0,PerchDeep-1)*PerchWide+Mathf.Clamp((int)((x-Country.West)/PerchCell),0,PerchWide-1);

        static readonly (Fowl kind,Haunt haunt,int count)[] resident={
            (Fowl.Meadowlark,Haunt.Meadow,4),(Fowl.Bluebird,Haunt.Perch,4),(Fowl.Goldfinch,Haunt.Meadow,8),(Fowl.Robin,Haunt.Meadow,3),
            (Fowl.Magpie,Haunt.Perch,2),(Fowl.Raven,Haunt.Perch,2),(Fowl.Duck,Haunt.Water,4),(Fowl.Quail,Haunt.Covey,7)};

        static void SculptCritters()
        {
            perching??=Task.Run(()=>
            {
                // Bare branches, cactus crowns, treetops, fence posts and signs.
                var bins=new List<Vector3>[PerchWide*PerchDeep]; void Add(float x,float y,float z) { (bins[PerchBin(x,z)]??=new()).Add(new(x,y,z)); }
                foreach(var g in Country.Wild) if(g.kind<=Country.Flora.Snag || g.kind==Country.Flora.Cactus) { var p=Country.Top(g); Add(p.X,p.Y,p.Z); }
                foreach(var s in Country.Signs) Add(s.x,Level(new(s.x,0,s.z))+1.86f,s.z);
                for(int i=RanchLand.South;i<=6;i+=2) foreach(int s in new[]{-1,1}) if(s<0 || i>=2 || i<-2) Add(s*RanchLand.Fence,1.0f,i);
                for(int i=2;i<=RanchLand.Edge;i+=2) foreach(int s in new[]{-1,1}) Add(s*i,1.0f,RanchLand.Gate);
                var all=new Vector3[bins.Length][]; for(int i=0;i<all.Length;i++) all[i]=bins[i]?.ToArray()??System.Array.Empty<Vector3>(); return all;
            });
        }

        Bird Hatch(Fowl f)
        {
            var b=new Bird{root=new GameObject(f.ToString()).transform,phase=Roll(0,6)}; b.root.SetParent(layers[0],false);
            // Larger than life, or nobody would notice them from the saddle.
            b.root.localScale=Vector3.one*(f switch { Fowl.Meadowlark=>2.0f,Fowl.Robin=>2.0f,Fowl.Bluebird=>1.65f,Fowl.Goldfinch=>1.4f,Fowl.Magpie=>1.35f,Fowl.Quail=>1.35f,_=>1.2f });
            var (shape,tail,wide)=f switch { Fowl.Vulture or Fowl.Hawk or Fowl.Goose=>(f.ToString(),1f,1f),Fowl.Raven=>("Wader",1.2f,1.65f),Fowl.Magpie=>("Wader",2f,1.05f),Fowl.Duck=>("Wader",.7f,1.45f),Fowl.Quail=>("Wader",.7f,.72f),_=>("Flyer",1f,1f) };
            b.fly=new Creature(b.root,shape,Hide(f+(shape==f.ToString()?"_color":"Fly_color"))); b.air=b.fly.root; if(shape=="Wader") b.fly.Bone("tail").localScale=new(1,1,tail); b.air.localScale=Vector3.one*wide; b.air.localPosition=Vector3.up*.06f;
            if(f==Fowl.Duck) b.sat=Statue(b.root,"Duck",Hide(ducks++%2==0?"Duck1_color":"Duck2_color"));
            else if(shape==f.ToString()) { b.sat=new GameObject("Perch").transform; b.sat.SetParent(b.root,false); }
            else { b.perch=new Creature(b.root,shape=="Flyer"?"Songbird":f.ToString(),Hide(f+"_color")); b.sat=b.perch.root; }
            b.air.gameObject.SetActive(false); b.root.gameObject.SetActive(false); return b;
        }
        int ducks;

        void CreateWild()
        {
            foreach(var (kind,haunt,count) in resident) { var f=new Flock{kind=kind,haunt=haunt,birds=new Bird[count]}; for(int i=0;i<count;i++) f.birds[i]=Hatch(kind); f.away=flocks.Count<2?0:Roll(30,200); flocks.Add(f); }
            for(int i=0;i<soaring.Length;i++) { soaring[i]=Hatch(i<3?Fowl.Vulture:Fowl.Hawk); soaring[i].air.gameObject.SetActive(true); soaring[i].sat.gameObject.SetActive(false); }
            for(int k=0;k<skeins.Length;k++) { var s=skeins[k]=new Skein{kind=k==0?Fowl.Goose:Fowl.Raven,birds=new Bird[k==0?9:4],wait=k==0?55:18}; for(int i=0;i<s.birds.Length;i++) { s.birds[i]=Hatch(s.kind); s.birds[i].air.gameObject.SetActive(true); s.birds[i].sat.gameObject.SetActive(false); } }
            CreateGame(); CreateBugs(); CreateWeatherlings();
        }

        // Somewhere a flock like this would sit. False if this try found nothing.
        bool Roost(Flock f,Vector3 near,float spread,out Vector3 at)
        {
            at=near; if(!Country.Inside(near.x,near.z)) return false;
            if(f.haunt==Haunt.Water)
            {
                if(Flat(near,new(RanchLand.PondX,0,RanchLand.PondZ))<30) { float a=Roll(0,6.2832f),r=Roll(.1f,.62f); at=new(RanchLand.PondX+4.65f*r*Mathf.Cos(a),0,RanchLand.PondZ+3.48f*r*Mathf.Sin(a)); return true; }
                float x=near.x+Roll(-spread,spread); at=new(x,0,Country.CreekLine(x)+Roll(-.9f,.9f)); return Country.Inside(at.x,at.z) && Flat(at,new(Country.Sites[Country.Bridge].x,0,Country.Sites[Country.Bridge].z))>4;
            }
            if(f.haunt==Haunt.Perch && perching.IsCompleted)
            {
                var bin=perching.Result[PerchBin(near.x,near.z)]; if(bin.Length==0) return false;
                at=bin[dice.Next(bin.Length)]; if(Flat(at,near)>spread*2.4f || Country.Town(at.x,at.z)) return false;
                foreach(var o in flocks) if(o.haunt==Haunt.Perch) foreach(var b in o.birds) if(((b.flying?b.to:b.at)-at).sqrMagnitude<.05f) return false;
                return true;
            }
            at=new(near.x+Roll(-spread,spread),0,near.z+Roll(-spread,spread)); return Open(at,f.haunt==Haunt.Covey);
        }
        // Clear ground a small animal could stand on.
        bool Open(Vector3 at,bool shy=false)
        {
            if(!Country.Inside(at.x,at.z) || Country.SiteAt(at.x,at.z)>=0 || Country.CreekDistance(at.x,at.z)<2.6f || Country.Blocked(at.x,at.z) || Country.TownDistance(at.x,at.z)<(shy?8:2)) return false;
            if(Country.RanchDistance(at.x,at.z)>0) return true;
            if(shy || Mathf.Abs(at.x)<8 && at.z>-8 || RanchLand.Shore(at.x,at.z)<1.3f || at.z>0) return false;
            var p=ranch.At(Mathf.RoundToInt(at.x),Mathf.RoundToInt(at.z)); return p==null || !p.tilled && p.piece==Piece.None && p.obstacle==Obstacle.None;
        }

        void Settle(Flock f,Vector3 pos)
        {
            for(int go=0;go<4;go++)
            {
                var spot=Ahead(pos,32,62);
                if(f.haunt==Haunt.Water)
                {
                    bool pond=Flat(pos,new(RanchLand.PondX,0,RanchLand.PondZ))<54; if(pond) spot=new(RanchLand.PondX,0,RanchLand.PondZ);
                    else { if(Country.CreekDistance(pos.x,pos.z)>40) return; spot.z=Country.CreekLine(spot.x); }
                }
                if(!Roost(f,spot,3,out _)) continue;
                f.home=spot; f.placed=true; f.restless=Roll(18,50); f.sing=Roll(1,8);
                foreach(var b in f.birds)
                {
                    b.flying=false; b.t=b.hop=1; b.delay=-1; b.at=spot; for(int k=0;k<10;k++) if(Roost(f,spot,2+k*.5f,out var at)) { b.at=at; break; }
                    if(f.haunt!=Haunt.Perch || b.at.y==0) b.at.y=SurfaceOf(b.at); b.wait=Roll(.3f,3); float a=Roll(0,6.2832f); b.way=new(Mathf.Sin(a),0,Mathf.Cos(a)); b.root.gameObject.SetActive(true); Show(b,false);
                }
                return;
            }
        }
        static void Show(Bird b,bool flying) { b.flying=flying; if(b.air.gameObject.activeSelf!=flying) { b.air.gameObject.SetActive(flying); b.sat.gameObject.SetActive(!flying); } }

        // Up and away from whatever frightened them, all within a breath of each other.
        void Flush(Flock f,Vector3 from,bool scared)
        {
            var away=f.home-from; away.y=0; if(away.sqrMagnitude<.01f || !scared) away=new(Roll(-1,1),0,Roll(-1,1)); away.Normalize();
            for(int go=0;go<9;go++)
            {
                var way=Quaternion.Euler(0,Roll(-28,28)*(1+go*.5f),0)*away; var spot=f.home+way*Roll(scared?22:9,scared?38:18);
                if(f.haunt==Haunt.Water) { if(Flat(spot,new(RanchLand.PondX,0,RanchLand.PondZ))>30) spot.z=Country.CreekLine(spot.x); if(!scared) return; }
                if(!Roost(f,spot,3,out _) && go<8) continue;
                f.home=spot; f.restless=Roll(20,60); f.walk=0;
                for(int i=0;i<f.birds.Length;i++)
                {
                    var b=f.birds[i]; Vector3 to=spot; for(int k=0;k<10;k++) if(Roost(f,spot,2+k*.5f,out var at)) { to=at; break; }
                    if(f.haunt!=Haunt.Perch || to.y==0) to.y=SurfaceOf(to); b.to=to; b.delay=scared?Roll(0,.32f):Roll(0,1.8f);
                }
                if(scared) Say(f.haunt==Haunt.Covey?Cry.Whir:Cry.Flutter,f.birds[0].at,(int)f.kind); return;
            }
        }
        // For the checks: no waiting for a flock to come by.
        public void Muster() { foreach(var f in flocks) f.away=0; }
        public void Startle(Vector3 at,float reach)
        {
            foreach(var f in flocks) if(f.placed && Flat(f.home,at)<reach) Flush(f,at,true);
            foreach(var r in runners) if(r.root.gameObject.activeSelf && Flat(r.at,at)<reach) r.fear=Roll(2.6f,3.8f);
            if(Flat(burrowAt,at)<reach) alarm=Roll(5,9);
        }

        void DrawBirds(float light,Vector3 pos,float dt)
        {
            bool cold=ranch.Winter,day=light>.16f && Rain<.55f && Storm<.2f; float reach=5.2f+Mathf.Min(4,pace*.45f); int about=0; foreach(var f in flocks) if(f.placed) about++;
            foreach(var f in flocks)
            {
                bool out_=day && !(cold && f.kind is Fowl.Meadowlark or Fowl.Goldfinch or Fowl.Duck or Fowl.Bluebird);
                float gone=f.placed?Flat(f.home,pos):999;
                if(f.placed && (gone>88 || !out_ && gone>30)) { f.placed=false; f.away=Roll(40,150); about--; foreach(var b in f.birds) b.root.gameObject.SetActive(false); }
                // Most of the country is quiet. Only a flock or two is ever about, with long gaps between them.
                if(!f.placed) { f.away-=dt; if(out_ && f.away<0 && about<2) { Settle(f,pos); if(f.placed) about++; } continue; }
                bool calm=true; foreach(var b in f.birds) calm&=!b.flying && b.delay<0;
                if(calm)
                {
                    float shy=f.haunt==Haunt.Covey?reach*.72f:reach; bool alarm=false;
                    foreach(var b in f.birds) { float up=Mathf.Max(0,b.at.y-Level(pos)-1.4f); alarm|=Flat(b.at,pos)+up*1.1f<shy; }
                    f.restless-=dt; if(alarm) Flush(f,pos,true); else if(f.restless<0) { f.restless=Roll(20,60); if(f.haunt!=Haunt.Covey) Flush(f,pos,false); }
                    f.sing-=dt; if(f.sing<0) { f.sing=Roll(20,60); Say(f.kind==Fowl.Duck?Cry.Quack:f.kind is Fowl.Raven or Fowl.Magpie?Cry.Caw:Cry.Song,f.birds[dice.Next(f.birds.Length)].at,(int)f.kind); }
                }
                if(f.haunt==Haunt.Covey && calm) March(f,pos,dt);
                else foreach(var b in f.birds) { if(b.delay>=0) { b.delay-=dt; if(b.delay<0) TakeOff(f.kind,b); } if(b.flying) Fly(f.kind,b,dt); else Potter(f,b,dt); }
            }
        }
        void TakeOff(Fowl kind,Bird b)
        {
            b.from=b.at; float far=Flat(b.from,b.to),size=Critters.Size(kind); b.mid=Vector3.Lerp(b.from,b.to,.42f); b.mid.y=Mathf.Max(b.from.y,b.to.y)+2.2f+far*(kind==Fowl.Quail?.10f:.24f)+Roll(0,1.4f); b.mid+=new Vector3(Roll(-3,3),0,Roll(-3,3));
            b.t=0; b.seconds=Mathf.Max(.7f,far/(kind==Fowl.Quail?12.5f:9.2f)); Show(b,true);
        }
        static float Beat(Fowl k) => k switch { Fowl.Vulture=>7,Fowl.Hawk=>10,Fowl.Raven=>15,Fowl.Goose=>13,Fowl.Duck=>31,Fowl.Magpie=>22,Fowl.Quail=>46,_=>33 };
        void Fly(Fowl kind,Bird b,float dt)
        {
            b.t+=dt/b.seconds; float t=Mathf.Min(1,b.t),e=t*t*(3-2*t)*.35f+t*.65f;
            Vector3 p=(1-e)*(1-e)*b.from+2*e*(1-e)*b.mid+e*e*b.to,step=p-b.at; b.at=p; if(step.sqrMagnitude>1e-8f) b.way=step.normalized;
            var flat=new Vector3(b.way.x,Mathf.Clamp(b.way.y,-.5f,.6f)*.8f,b.way.z); if(new Vector2(flat.x,flat.z).sqrMagnitude<.0001f) flat=Vector3.forward;
            var turn=Quaternion.LookRotation(-flat); float flare=Mathf.Clamp01((t-.88f)/.12f);
            b.root.SetPositionAndRotation(p,Quaternion.Slerp(b.root.rotation,turn*Quaternion.Euler(flare*38,0,0),1-Mathf.Exp(-dt*14)));
            // Small birds bound: a burst of beats, then a moment with the wings shut.
            float beat=Beat(kind); b.phase+=dt*beat; bool rest=beat>30 && kind!=Fowl.Duck && kind!=Fowl.Quail && t>.25f && t<.86f && Mathf.Sin(b.phase*.17f)>.55f;
            b.fly.Play("flap",dt,beat/6.2832f*b.fly.Move("flap").seconds*(rest?.15f:1));
            if(t>=1) { b.flying=false; b.at=b.to; b.wait=Roll(.5f,2.5f); b.way=new(b.way.x,0,b.way.z); Show(b,false); if(kind==Fowl.Duck) Splash(b.at,.7f); }
        }

        // Pecking, hopping, looking about, or paddling round.
        void Potter(Flock f,Bird b,float dt)
        {
            if(f.haunt==Haunt.Water)
            {
                b.phase+=dt; b.way=Quaternion.Euler(0,Mathf.Sin(b.phase*.31f)*26*dt,0)*b.way; var next=b.at+b.way.normalized*dt*.34f;
                bool wet=Country.CreekDistance(next.x,next.z)<1.15f || RanchLand.Shore(next.x,next.z)<.62f; if(wet) b.at=next; else b.way=Quaternion.Euler(0,150*dt,0)*b.way;
                b.at.y=SurfaceOf(b.at)-.018f+Mathf.Sin(b.phase*2.1f)*.008f; float dab=Mathf.Max(0,Mathf.Sin(b.phase*.37f)-.86f)*7.1f;
                b.root.SetPositionAndRotation(b.at,Quaternion.LookRotation(-b.way)*Quaternion.Euler(-Mathf.Min(1,dab)*64,0,Mathf.Sin(b.phase*1.7f)*2)); return;
            }
            b.wait-=dt; b.peck=Mathf.Max(0,b.peck-dt);
            if(b.hop<1) { b.hop=Mathf.Min(1,b.hop+dt*5.5f); b.at=Vector3.Lerp(b.hopFrom,b.hopTo,b.hop)+Vector3.up*Mathf.Sin(b.hop*Mathf.PI)*.055f; }
            else if(b.wait<0)
            {
                b.wait=Roll(.35f,2.2f); float what=Roll(0,1);
                if(f.haunt==Haunt.Perch && b.at.y>Level(b.at)+.4f) b.way=Quaternion.Euler(0,Roll(-110,110),0)*b.way;
                else if(what<.5f) { b.peck=b.wait=3.1f; if(b.perch?.doing=="peck") b.perch.doing=null; }
                else { b.way=Quaternion.Euler(0,Roll(-75,75),0)*b.way; var to=b.at+b.way.normalized*Roll(.14f,.30f); if(Open(to)) { to.y=Level(to); b.hopFrom=b.at; b.hopTo=to; b.hop=0; } }
            }
            if(b.way.sqrMagnitude<.01f) b.way=Vector3.forward;
            b.perch?.Play(b.peck>0?"peck":"look",dt,1,.12f);
            b.root.SetPositionAndRotation(b.at,Quaternion.Slerp(b.root.rotation,Quaternion.LookRotation(-new Vector3(b.way.x,0,b.way.z)),1-Mathf.Exp(-dt*16)));
        }
        // Quail walk in single file and break into a trot when somebody is near.
        void March(Flock f,Vector3 pos,float dt)
        {
            var lead=f.birds[0]; f.walk-=dt; bool near=Flat(lead.at,pos)<11; float speed=near?2.5f:f.walk>0?.75f:0;
            if(f.walk<-2.5f) { f.walk=Roll(2,6); lead.way=Quaternion.Euler(0,Roll(-80,80),0)*lead.way; }
            for(int i=0;i<f.birds.Length;i++)
            {
                var b=f.birds[i]; float go=speed; if(i>0) { var gap=f.birds[i-1].at-b.at; gap.y=0; float d=gap.magnitude; if(d>.05f) b.way=Vector3.Slerp(b.way,gap/d,dt*7); go=d>.60f?Mathf.Max(speed,.8f)*Mathf.Clamp(d/.74f,.7f,2):0; }
                else if(near) { var away=b.at-pos; away.y=0; b.way=Vector3.Slerp(b.way,away.normalized,dt*3); }
                b.way.y=0; if(b.way.sqrMagnitude<.01f) b.way=Vector3.forward; b.way.Normalize();
                if(go>0) { var to=b.at+b.way*go*dt; if(Open(to,true)) b.at=to; else b.way=Quaternion.Euler(0,170*dt,0)*b.way; } b.at.y=Level(b.at); b.phase+=dt*go*9;
                if(go>0) b.perch.Play("walk",dt,Mathf.Min(4.5f,b.perch.Pace("walk",go)),.08f); else b.perch.Play(Mathf.Sin(Time.time*.5f+i*1.9f)>-.2f?"peck":"look",dt);
                b.root.SetPositionAndRotation(b.at,Quaternion.LookRotation(-b.way));
            }
            f.home=lead.at;
        }

        // ---- High up: vultures and a hawk on the warm air, and flights passing over ----
        readonly Bird[] soaring=new Bird[4]; Vector3 kettle,beat; float screech=9;
        sealed class Skein { public Fowl kind; public Bird[] birds; public Vector3 at,way; public float wait,left,call; }
        readonly Skein[] skeins=new Skein[2];
        void DrawHigh(float light,Vector3 pos,float dt)
        {
            bool fine=light>.34f && Rain+Snow+Storm<.12f && DustLoad<.5f;
            if(Flat(kettle,pos)>120) kettle=pos+new Vector3(Roll(-40,40),0,Roll(-40,40)); if(Flat(beat,pos)>95) beat=pos+new Vector3(Roll(-24,24),0,Roll(-24,24));
            var drift=pos-kettle; drift.y=0; if(drift.magnitude>30) kettle+=drift.normalized*dt*1.7f; drift=pos-beat; drift.y=0; if(drift.magnitude>18) beat+=drift.normalized*dt*2.2f;
            for(int i=0;i<soaring.Length;i++)
            {
                var b=soaring[i]; bool hawk=i==3; bool on=fine && i!=2 && !(ranch.Winter && !hawk) && Country.Drift(pos.x*.006f+i*9,pos.z*.006f+ranch.day*3.7f,79)>.5f; if(b.root.gameObject.activeSelf!=on) b.root.gameObject.SetActive(on); if(!on) continue;
                float r=hawk?15:12+i*4.5f,speed=hawk?8:6.5f; b.phase+=dt*speed/r*(i==1?-1:1); float a=b.phase+i*2.1f,way=i==1?-1:1; var mid=hawk?beat:kettle;
                var at=new Vector3(mid.x+r*Mathf.Sin(a),Level(mid)+(hawk?17:21+i*3.6f)+Mathf.Sin(Time.time*.13f+i)*2,mid.z+r*Mathf.Cos(a)); b.at=at;
                b.root.SetPositionAndRotation(at,Quaternion.LookRotation(-new Vector3(Mathf.Cos(a)*way,0,-Mathf.Sin(a)*way))*Quaternion.Euler(0,0,(hawk?15:18)*way)); b.root.localScale=Vector3.one*1.3f;
                // Now and then a few slow beats to hold height.
                bool burst=Mathf.Sin(Time.time*.41f+i*1.7f)>.84f; b.fly.Play(burst?"flap":"glide",dt,burst?Beat(hawk?Fowl.Hawk:Fowl.Vulture)/6.2832f*b.fly.Move("flap").seconds:.5f,.45f);
            }
            screech-=dt; if(screech<0) { screech=Roll(60,150); if(fine) Say(Cry.Screech,beat+Vector3.up*15); }
            for(int k=0;k<skeins.Length;k++)
            {
                var s=skeins[k]; bool geese=k==0;
                if(s.left<=0)
                {
                    s.wait-=dt; if(s.wait>0) continue; s.wait=geese?Roll(240,520):Roll(160,380); if(!(light>.2f && Rain+Storm<.3f)) continue;
                    // Geese follow the seasons. The rest of the year it is ravens on their way somewhere.
                    if(geese && ranch.SeasonIndex is 1 or 3) continue;
                    float a=geese?(ranch.SeasonIndex==0?Roll(-.5f,.5f):Mathf.PI+Roll(-.5f,.5f)):Roll(0,6.2832f); s.way=new(Mathf.Sin(a),0,Mathf.Cos(a)); var side=new Vector3(s.way.z,0,-s.way.x);
                    s.at=pos-s.way*105+side*Roll(-22,22)+Vector3.up*(Level(pos)+(geese?Roll(22,29):Roll(10,14))); s.left=210; s.call=2; foreach(var b in s.birds) b.root.gameObject.SetActive(true);
                }
                float speed=geese?12.5f:9; s.at+=s.way*speed*dt; s.left-=speed*dt; s.call-=dt; var right=new Vector3(s.way.z,0,-s.way.x);
                if(s.call<0) { s.call=geese?Roll(2.5f,5):Roll(6,14); Say(geese?Cry.Honk:Cry.Caw,s.at,(int)s.kind); }
                for(int i=0;i<s.birds.Length;i++)
                {
                    int row=(i+1)/2,arm=i%2==0?1:-1; var b=s.birds[i]; var off=geese?-s.way*row*1.5f+right*arm*row*1.35f:-s.way*(i*1.9f)+right*Mathf.Sin(i*2.6f+Time.time*.4f)*2.4f+Vector3.up*Mathf.Sin(i*1.7f+Time.time*.7f);
                    b.at=s.at+off+Vector3.up*Mathf.Sin(Time.time*1.1f+i)*.22f; b.phase+=dt*Beat(s.kind)*(1+.05f*(i%3)); b.root.SetPositionAndRotation(b.at,Quaternion.LookRotation(-s.way)); b.root.localScale=Vector3.one*1.15f;
                    bool glide=!geese && Mathf.Sin(Time.time*.8f+i*2)>.2f; b.fly.Play("flap",dt,Beat(s.kind)*(1+.05f*(i%3))/6.2832f*b.fly.Move("flap").seconds*(glide?.12f:1)); if(s.left<=0) b.root.gameObject.SetActive(false);
                }
            }
        }

        // ---- Small game ----
        enum Prey { Rabbit,Roadrunner,Lizard }
        sealed class Runner { public Prey kind; public Transform root; public Creature body; public Vector3 at,way=Vector3.forward; public float fear,wait,go,weave; public bool placed; }
        readonly List<Runner> runners=new();
        readonly Creature[] diggers=new Creature[5]; readonly Transform[] dogs=new Transform[5],mounds=new Transform[Critters.Burrows]; readonly float[] peek=new float[5],down=new float[5]; readonly int[] hole=new int[5]; readonly float[] turned=new float[5];
        int colony=-1; Vector3 burrowAt=new(9999,0,0); float alarm; Task<(float x,float z)[]> digging; bool barked;
        void CreateGame()
        {
            for(int i=0;i<4;i++)
            {
                var r=new Runner{kind=i<2?Prey.Rabbit:i<3?Prey.Roadrunner:Prey.Lizard,root=new GameObject("Critter").transform,weave=i*1.7f}; r.root.SetParent(layers[0],false); int k=i%2;
                r.body=r.kind==Prey.Rabbit?new Creature(r.root,"Rabbit",Hide("Rabbit_color")):r.kind==Prey.Roadrunner?new Creature(r.root,"Roadrunner",Hide("Roadrunner_color")):new Creature(r.root,"Lizard",Hide("Lizard"+(k+1)+"_color")); r.root.localScale=Vector3.one*(r.kind==Prey.Rabbit?1.05f:1.3f);
                r.root.gameObject.SetActive(false); runners.Add(r);
            }
            digging=Task.Run(()=>Critters.Colonies);
            for(int i=0;i<mounds.Length;i++) { int k=i%3; mounds[i]=Keep("Burrow "+k,()=>Critters.Burrow(k),Vector3.zero); mounds[i].gameObject.SetActive(false); }
            for(int i=0;i<dogs.Length;i++) { diggers[i]=new Creature(layers[0],"PrairieDog",Hide("PrairieDog_color")); dogs[i]=diggers[i].root; dogs[i].gameObject.SetActive(false); }
        }
        void DrawGame(float light,Vector3 pos,float dt)
        {
            foreach(var r in runners)
            {
                bool lizard=r.kind==Prey.Lizard; float leash=lizard?20:66,gone=r.placed?Flat(r.at,pos):999; bool on=!(lizard && (ranch.Winter || light<.3f || Rain+Snow>.05f)) && !(r.kind==Prey.Roadrunner && (light<.2f || ranch.Winter));
                if(gone>leash || !on) { if(r.placed) { r.placed=false; r.wait=Roll(25,110); r.root.gameObject.SetActive(false); } }
                if(!r.placed)
                {
                    r.wait-=dt; if(!on || r.wait>0) continue; var at=lizard?Ahead(pos,8,17):Ahead(pos,30,58);
                    if(!Open(at,!lizard) || lizard && Country.Lush(at.x,at.z)>.45f || r.kind==Prey.Roadrunner && Country.TrailDistance(at.x,at.z)>14 && Country.RoadDistance(at.x,at.z)>14) continue;
                    r.at=at; r.placed=true; r.fear=r.go=0; r.wait=Roll(1,4); float a=Roll(0,6.2832f); r.way=new(Mathf.Sin(a),0,Mathf.Cos(a)); r.root.gameObject.SetActive(true); r.root.position=OnGround(at.x,at.z); r.root.rotation=Quaternion.LookRotation(-r.way); continue;
                }
                float shy=lizard?2.6f:6.4f+Mathf.Min(4,pace*.4f);
                if(gone<shy) { if(r.fear<=0) { var off=r.at-pos; off.y=0; r.way=Quaternion.Euler(0,Roll(-35,35),0)*(off.sqrMagnitude>.01f?off.normalized:r.way); Say(Cry.Rustle,r.at); } r.fear=lizard?Roll(.5f,.9f):Roll(1.8f,3); }
                r.fear-=dt; r.wait-=dt; r.go-=dt; if(r.fear<=0 && r.wait<0) { r.wait=Roll(1.5f,6); r.go=lizard?Roll(.15f,.4f):r.kind==Prey.Rabbit?Roll(.2f,.8f):Roll(.8f,2.4f); r.way=Quaternion.Euler(0,Roll(-100,100),0)*r.way; }
                float speed=r.fear>0?lizard?3.4f:r.kind==Prey.Rabbit?9.6f:8.4f:r.go>0?lizard?1.6f:r.kind==Prey.Rabbit?1.5f:2.2f:0;
                if(speed>0)
                {
                    // Jackrabbits run in zigzags.
                    var way=r.fear>0 && !lizard?Quaternion.Euler(0,Mathf.Sin(Time.time*(r.kind==Prey.Rabbit?5.2f:2)+r.weave)*(r.kind==Prey.Rabbit?34:12),0)*r.way:r.way; var next=r.at+way*speed*dt; bool ok=Open(next,!lizard);
                    for(int k=1;k<=5 && !ok;k++) { way=Quaternion.Euler(0,(k%2==0?1:-1)*k*30,0)*r.way; next=r.at+way*speed*dt; ok=Open(next,!lizard); if(ok) r.way=way; }
                    if(ok) r.at=next; else r.way=Quaternion.Euler(0,137,0)*r.way; r.root.rotation=Quaternion.Slerp(r.root.rotation,Quaternion.LookRotation(-way),1-Mathf.Exp(-dt*13));
                }
                r.at.y=Level(r.at); var c=r.body;
                if(r.kind==Prey.Rabbit) { if(speed>0) c.Play("run",dt,speed>5?1.75f:1.05f,.10f); else c.Play("sit",dt,1,.14f); }
                else if(r.kind==Prey.Roadrunner) { if(speed>0) { string gait=speed>3?"run":"walk"; c.Play(gait,dt,Mathf.Min(3.2f,c.Pace(gait,speed)),.12f); } else c.Play("look",dt); }
                else if(speed>0) c.Play("run",dt,speed>2?1.7f:1,.06f); else c.Play("look",dt,1,.10f);
                r.root.position=r.at;
            }
            // The nearest prairie dog town.
            if(!digging.IsCompleted) return;
            var all=digging.Result; int best=-1; float near=78; for(int i=0;i<all.Length;i++) { float d=Mathf.Sqrt((all[i].x-pos.x)*(all[i].x-pos.x)+(all[i].z-pos.z)*(all[i].z-pos.z)); if(d<near) { near=d; best=i; } }
            if(best!=colony)
            {
                colony=best; burrowAt=best<0?new(9999,0,0):new(all[best].x,0,all[best].z);
                if(best>=0) { var dug=Critters.Dig(best); for(int i=0;i<mounds.Length;i++) { mounds[i].position=OnGround(dug[i].x,dug[i].z,-.02f); mounds[i].rotation=Quaternion.Euler(0,i*77,0); mounds[i].localScale=Vector3.one*(.82f+.07f*(i%4)); } }
                for(int i=0;i<mounds.Length;i++) mounds[i].gameObject.SetActive(best>=0); for(int i=0;i<dogs.Length;i++) { hole[i]=i; peek[i]=0; down[i]=Roll(0,2); dogs[i].gameObject.SetActive(best>=0); }
            }
            if(best<0) return;
            bool up=light>.18f && !ranch.Winter && Rain+Storm<.4f; if(near<8.5f) { if(!barked) { barked=true; Say(Cry.Bark,burrowAt); } alarm=Mathf.Max(alarm,Roll(2.5f,5)); } else if(near>17) barked=false; alarm-=dt;
            for(int i=0;i<dogs.Length;i++)
            {
                down[i]-=dt; bool hide=!up || alarm>0; if(hide) down[i]=Mathf.Max(down[i],.4f+i*.7f);
                float want=down[i]>0?0:1; if(peek[i]<=0 && want>0) { do hole[i]=dice.Next(mounds.Length); while(System.Array.FindIndex(hole,h=>h==hole[i])!=i || System.Array.FindLastIndex(hole,h=>h==hole[i])!=i); turned[i]=Roll(0,360); }
                peek[i]=Mathf.MoveTowards(peek[i],want,dt*(want>0?2.2f:5.5f)); bool seen=peek[i]>0; if(dogs[i].gameObject.activeSelf!=seen) dogs[i].gameObject.SetActive(seen); if(!seen) continue;
                var at=mounds[hole[i]].position; float yip=Mathf.Max(0,Mathf.Sin(Time.time*.33f+i*2.4f)-.93f)*14; if(yip>.5f && near<30 && Roll(0,1)<dt*.3f) Say(Cry.Bark,at,1);
                var look=pos-at; look.y=0; float face=near<24?Quaternion.LookRotation(-look).eulerAngles.y:turned[i]+Mathf.Sin(Time.time*.4f+i)*40;
                diggers[i].Play(yip>.1f?"bark":"look",dt,1,.15f); dogs[i].position=at+Vector3.up*(-.34f+.44f*peek[i]); dogs[i].rotation=Quaternion.Slerp(dogs[i].rotation,Quaternion.Euler(0,face,0),1-Mathf.Exp(-dt*6)); dogs[i].localScale=Vector3.one*1.12f;
            }
        }

        // For the checks: how much is about.
        public (int birds,int flying,int bugs,int game) Alive
        {
            get
            {
                int a=0,b=0,c=0,d=0; foreach(var f in flocks) foreach(var o in f.birds) if(o.root.gameObject.activeSelf) { a++; if(o.flying) b++; } foreach(var o in soaring) if(o.root.gameObject.activeSelf) { a++; b++; }
                foreach(var o in flutter) if(o.root.gameObject.activeSelf) c++; foreach(var o in sparks) if(o.gameObject.activeSelf) c++; foreach(var o in runners) if(o.root.gameObject.activeSelf) d++; foreach(var o in dogs) if(o.gameObject.activeSelf) d++; return (a,b,c,d);
            }
        }

        void DrawWild(float light,Vector3 pos,float dt)
        {
            if(dt<=0) return; dt=Mathf.Min(dt,.1f);
            var went=pos-lastSpot; went.y=0; float moved=went.magnitude; if(moved>6) { pace=0; foreach(var f in flocks) if(Flat(f.home,pos)>64) f.placed=false; } else { pace=Mathf.Lerp(pace,moved/dt,1-Mathf.Exp(-dt*6)); if(moved>dt*.5f) bearing=Vector3.Slerp(bearing,went/moved,1-Mathf.Exp(-dt*3)); } lastSpot=pos;
            DrawBirds(light,pos,dt); DrawHigh(light,pos,dt); DrawGame(light,pos,dt); DrawBugs(light,pos,dt); DrawAdrift(light,pos,dt);
        }
    }
}
