using System;
using System.Collections.Generic;
using UnityEngine;

namespace DryCreek
{
    // The stage, freight wagons, a family in a covered wagon and riders, going back and forth along the town road all day.
    // They keep to their own side, and pull up for people, for each other, and for the train.
    public sealed partial class RanchView
    {
        enum Wayfarer { Stage,Freight,Homesteaders,Rider }
        // From and to are places along the road. Stops are in town coordinates, going east and going west.
        sealed class Journey
        {
            public Wayfarer kind; public float from,to,pace,rest,x,speed,wait,stuck; public int way=1; public float east=999,west=999,pause; public int coat; public string body; public Townsfolk.Hat hat; public int brim,tint; public bool stopped;
            public Transform root,driver,hat_,pole; public readonly List<(Transform wheel,float radius)> wheels=new(); public readonly List<HorseRig> team=new(); public readonly List<(float ahead,float side)> yoke=new(); public Transform[] reins; public Human person;
            public Vector3 at,facing; public float front,rear,half,rolled; public bool shown;
        }
        readonly Journey[] journeys={
            new(){kind=Wayfarer.Stage,from=330,to=768,pace=3.9f,x=560,east=17,west=-3,pause=26,rest=45,coat=1,body="Pete Hanlon",hat=Townsfolk.Hat.Rancher,brim=0x3a2a20,tint=0xb0987c},
            new(){kind=Wayfarer.Freight,from=470,to=748,pace=2.1f,x=640,way=-1,east=62,west=-34,pause=30,rest=30,coat=0,body="Cal Jessup",hat=Townsfolk.Hat.Flat,brim=0x4b3a2c,tint=0xc8b89c},
            new(){kind=Wayfarer.Homesteaders,from=270,to=768,pace=2.0f,x=520,rest=60,coat=3,body="Otis Grady",hat=Townsfolk.Hat.Straw,brim=0xc9a86a,tint=0xa9b39a},
            new(){kind=Wayfarer.Rider,from=420,to=768,pace=1.75f,x=585,east=-13,west=30,pause=14,rest=20,coat=2,body="Wes Tully",hat=Townsfolk.Hat.Rancher,brim=0x2e2622,tint=0xa88f78},
            new(){kind=Wayfarer.Rider,from=150,to=768,pace=3.5f,x=655,way=-1,rest=15,coat=0,body="Li Jun",hat=Townsfolk.Hat.Rancher,brim=0x8d6b47,tint=0xc4a78a},
            new(){kind=Wayfarer.Rider,from=470,to=730,pace=1.7f,x=690,way=-1,east=45,west=-49,pause=20,rest=35,coat=1,body="Hattie Tully",hat=Townsfolk.Hat.Rancher,brim=0xc9a86a,tint=0xb7a0b0}};
        public bool roads=true;

        // A wagon's wheels come off its model so that they can turn.
        static readonly Dictionary<Kit,(Mesh hull,Mesh[] wheels)[]> carved=new();
        static (Mesh hull,Mesh[] wheels)[] Carve(Kit kit,(Vector3 hub,float radius)[] wheels,bool sideways,float inner,float outer)
        {
            if(carved.TryGetValue(kit,out var done) && done[0].hull) return done;
            done=new (Mesh,Mesh[])[2];
            for(int level=0;level<2;level++)
            {
                var from=sorts[(int)kit].mesh[level]; var p=from.vertices; var n=from.normals; var c=from.colors32; var uv=from.uv; var t=from.triangles; var part=new List<int>[wheels.Length+1]; for(int i=0;i<part.Length;i++) part[i]=new();
                int Of(int v) { float side=sideways?p[v].x:p[v].z; if(Mathf.Abs(side)<inner || Mathf.Abs(side)>outer) return -1; for(int i=0;i<wheels.Length;i++) { var h=wheels[i].hub; if(side*(sideways?h.x:h.z)<0) continue; float a=sideways?p[v].z-h.z:p[v].x-h.x,b=p[v].y-h.y; if(a*a+b*b<wheels[i].radius*wheels[i].radius*1.09f) return i; } return -1; }
                for(int i=0;i<t.Length;i+=3) { int a=Of(t[i]); if(a<0 || Of(t[i+1])!=a || Of(t[i+2])!=a) a=wheels.Length; part[a].Add(t[i]); part[a].Add(t[i+1]); part[a].Add(t[i+2]); }
                Mesh Cut(List<int> keep,Vector3 middle)
                {
                    var map=new Dictionary<int,int>(); var P=new List<Vector3>(); var N=new List<Vector3>(); var C=new List<Color32>(); var U=new List<Vector2>(); var T=new int[keep.Count];
                    for(int i=0;i<T.Length;i++) { int v=keep[i]; if(!map.TryGetValue(v,out int k)) { map[v]=k=P.Count; P.Add(p[v]-middle); N.Add(n[v]); C.Add(c[v]); U.Add(uv[v]); } T[i]=k; }
                    var m=new Mesh{name=kit+" part",hideFlags=HideFlags.DontSave}; if(P.Count>65000) m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(P); m.SetNormals(N); m.SetColors(C); m.SetUVs(0,U); m.SetTriangles(T,0); return m;
                }
                done[level]=(Cut(part[wheels.Length],Vector3.zero),new Mesh[wheels.Length]); for(int i=0;i<wheels.Length;i++) done[level].wheels[i]=Cut(part[i],wheels[i].hub);
            }
            return carved[kit]=done;
        }
        // Something real that moves about by itself, apart from the thousands that don't.
        Transform Loose(string name,Kit kit,Mesh near,Mesh far,Transform parent)
        {
            var o=new GameObject(name); o.transform.SetParent(parent,false); var flags=new MaterialPropertyBlock(); flags.SetVector(toneId,new Vector4(1,1,1,0)); var levels=new LOD[2];
            for(int i=0;i<2;i++) { var q=new GameObject("Level "+i); q.transform.SetParent(o.transform,false); q.AddComponent<MeshFilter>().sharedMesh=i==0?near:far; var r=q.AddComponent<MeshRenderer>(); r.sharedMaterial=sorts[(int)kit].skin[0]; r.SetPropertyBlock(flags); levels[i]=new LOD(i==0?.16f:.006f,new Renderer[]{r}); }
            var group=o.AddComponent<LODGroup>(); group.SetLODs(levels); group.RecalculateBounds(); return o.transform;
        }

        void Harness(Journey j)
        {
            j.root=new GameObject(j.kind.ToString()).transform; j.root.SetParent(layers[0],false); int body=Array.FindIndex(Townsfolk.All,p=>p.name==j.body); var cast=coming[body]?.asset as Performer;
            var spot=Vector3.zero;
            if(j.kind==Wayfarer.Rider) { var h=new HorseRig(this,j.root,j.coat,true); j.team.Add(h); j.yoke.Add((0,0)); j.front=1.5f; j.rear=1.4f; j.half=.5f; }
            else
            {
                var (kit,scale,turn)=j.kind switch { Wayfarer.Stage=>(Kit.Coach,1f,-90f),Wayfarer.Freight=>(Kit.Haycart,.82f,180f),_=>(Kit.Wagon,1f,90f) }; bool side=kit==Kit.Haycart;
                (Vector3,float)[] hubs=kit switch {
                    Kit.Coach=>new[]{(new Vector3(-1.13f,.566f,1.06f),.58f),(new Vector3(-1.13f,.566f,-1.06f),.58f),(new Vector3(1.21f,.77f,1.06f),.78f),(new Vector3(1.21f,.77f,-1.06f),.78f)},
                    Kit.Wagon=>new[]{(new Vector3(-2.18f,.59f,.73f),.60f),(new Vector3(-2.18f,.59f,-.73f),.60f),(new Vector3(-.14f,.59f,.73f),.60f),(new Vector3(-.14f,.59f,-.73f),.60f)},
                    _=>new[]{(new Vector3(.96f,.66f,-2.46f),.65f),(new Vector3(-.96f,.66f,-2.46f),.65f),(new Vector3(.96f,.66f,.80f),.65f),(new Vector3(-.96f,.66f,.80f),.65f)}};
                var (inner,outer)=kit switch { Kit.Coach=>(.97f,1.2f),Kit.Wagon=>(.64f,.9f),_=>(.88f,1.1f) };
                var parts=Carve(kit,hubs,side,inner,outer); var box=new GameObject("Wagon").transform; box.SetParent(j.root,false); box.localRotation=Quaternion.Euler(0,turn,0); box.localScale=Vector3.one*scale; Loose("Body",kit,parts[0].hull,parts[1].hull,box);
                for(int i=0;i<hubs.Length;i++) { var w=Loose("Wheel",kit,parts[0].wheels[i],parts[1].wheels[i],box); w.localPosition=hubs[i].Item1; j.wheels.Add((w,hubs[i].Item2*scale)); }
                j.pole=box; j.rear=j.kind==Wayfarer.Stage?2.1f:3.1f; j.half=1.0f;
                // Two horses to a wagon and four to the stage, either side of the pole.
                float first=j.kind switch { Wayfarer.Stage=>3.45f,Wayfarer.Freight=>2.55f,_=>2.5f }; int pairs=j.kind==Wayfarer.Stage?2:1;
                for(int k=0;k<pairs*2;k++) { var h=new HorseRig(this,j.root,(j.coat+(k==1 || k==2?1:0)*(j.kind==Wayfarer.Stage?1:0))%4,false,true); float ahead=first+k/2*2.75f,aside=(k%2*2-1)*.52f; h.root.localPosition=new(aside,0,-ahead); j.team.Add(h); j.yoke.Add((ahead,aside)); h.Buckle(Make("Collar",Collar(),Vector3.zero,h.root),"chest"); h.Buckle(Make("Girth",Girth(),Vector3.zero,h.root),"back"); }
                j.front=first+(pairs-1)*2.75f+1.4f; Make("Traces",Traces(first,pairs,j.kind==Wayfarer.Stage),Vector3.zero,j.root);
                spot=j.kind switch { Wayfarer.Stage=>new(0,1.98f,-1.02f),Wayfarer.Freight=>new(0,1.36f,-.70f),_=>new(0,1.47f,-.28f) };
                if(j.kind==Wayfarer.Freight) { var load=new Model(); load.Set(Kit.Box,0,.66f,1.5f,3,.85f); load.Set(Kit.Barrel,-.3f,.66f,.65f,0,.85f); load.Set(Kit.Cask,.32f,.66f,.55f,50,.85f); TownBuild.Pile(load,0,.66f,-.05f,0,.9f); foreach(var s in load.stands) { var sort=sorts[(int)s.kit]; var o=Loose("Load",s.kit,sort.mesh[0],sort.mesh[1],j.root); o.localPosition=On(s.at); o.localRotation=Quaternion.Euler(0,-s.turn*Mathf.Rad2Deg,0); o.localScale=On(s.size); } }
                j.reins=new Transform[pairs*2]; for(int k=0;k<j.reins.Length;k++) j.reins[k]=Make("Rein",HorseModels.Rein(),Vector3.zero,j.root);
            }
            j.driver=new GameObject("Driver").transform; j.driver.SetParent(j.root,false); j.driver.localPosition=spot; j.person=Human.Create(cast,j.driver,Stature); if(j.person==null) return; j.person.Tint(j.tint);
            var like=Townsfolk.All[body]; int which=Array.IndexOf(journeys,j); j.hat_=Stand("hat",Stock("Driver hat "+which,()=>Figures.Hat(new Look{grain=1.2f,skin=like.skin,hair=like.hair,hat=j.hat,brim=j.brim,woman=like.dress})),j.person.Crown,Vector3.zero); Fit(j.hat_,j.hat_.GetComponent<MeshFilter>().sharedMesh,j.person);
        }
        // A padded collar with its brass-tipped hames, and the band round the barrel that holds the traces up.
        static Model Collar()
        {
            var m=new Model{round=true}; static System.Numerics.Vector3 N(Vector3 v) => new(v.x,v.y,v.z); Vector3 middle=new(0,1.31f,-.84f); var ring=Around("collar",middle,.55f,.86f); int n=ring.Length;
            for(int i=0;i<n;i++) { Vector3 a=ring[i],b=ring[(i+1)%n],u=(a-middle).normalized,v=(b-middle).normalized; m.Rod(N(a+u*.012f),N(b+v*.012f),.046f,.046f,0x3a2a22,8); if(i>1 && i<n-2) m.Rod(N(a+u*.055f),N(b+v*.055f),.013f,.013f,0x8a6a3c,6); }
            return m;
        }
        static Model Girth()
        {
            var m=new Model{round=true}; static System.Numerics.Vector3 N(Vector3 v) => new(v.x,v.y,v.z); Vector3 middle=new(0,1.15f,-.22f); var ring=Around("girth",middle,0,.7f); int n=ring.Length;
            for(int i=0;i<n;i++) { Vector3 a=ring[i],b=ring[(i+1)%n],u=(a-middle).normalized*.006f,v=(b-middle).normalized*.006f; foreach(float z in new[]{-.022f,0,.022f}) m.Rod(N(a+u+Vector3.forward*z),N(b+v+Vector3.forward*z),.012f,.012f,0x2f2420,5); }
            return m;
        }
        static Model Traces(float first,int pairs,bool stage)
        {
            var m=new Model(); float end=stage?1.5f:1.0f,far=first+(pairs-1)*2.75f+.9f; System.Numerics.Vector3 P(float x,float y,float z) => new(x,y,z);
            if(stage) m.Rod(P(0,.62f,-1.1f),P(0,.88f,-far-.3f),.045f,.035f,0x6a4a34,8);
            for(int k=0;k<pairs;k++) { float a=first+k*2.75f; foreach(int s in new[]{-1,1}) foreach(int t in new[]{-1,1}) m.Rod(P(s*.52f+t*.315f,1.16f,-a-.93f),P(s*.52f+t*.315f,.80f,-(k==0?end:a-1.45f)),.013f,.013f,0x2f2420,5); float bar=k==0?end:a-1.45f; m.Rod(P(-.86f,.80f,-bar),P(.86f,.80f,-bar),.03f,.03f,0x6a4a34,7); m.Rod(P(-.52f,.90f,-a-1.16f),P(.52f,.90f,-a-1.16f),.022f,.022f,0x6a4a34,7); }
            return m;
        }

        static float Lane(float x) => Mathf.Lerp(1.0f,2.25f,Mathf.InverseLerp(500,522,x)*(1-Mathf.InverseLerp(716,730,x)));
        static Vector3 OnRoad(float x,int way) { float a=Country.Road(x),b=Country.Road(x+1); var along=new Vector3(1,0,b-a).normalized; var side=new Vector3(along.z,0,-along.x); return new Vector3(x,0,a)+side*(way*Lane(x)); }
        // True while somebody or something is close in front.
        bool Ahead(Journey j,Vector3 what,float room,float wide) { var gap=what-j.at; gap.y=0; float along=Vector3.Dot(gap,j.facing),across=Mathf.Abs(Vector3.Dot(gap,new Vector3(j.facing.z,0,-j.facing.x))); return along>0 && along<j.front+room && across<j.half+wide; }

        // Time passes for them everywhere, but they are only drawn near you.
        void DriveRoads(Vector3 pos,float dt)
        {
            if(sorts==null || !Kits.Real || !roads) return; bool dark=ranch.minutes>1290 || ranch.minutes<330; var you=new Vector3(pos.x,0,pos.z); int building=0;
            foreach(var j in journeys)
            {
                float goal=j.pace; bool held=false;
                if(j.wait>0) { j.wait-=dt; goal=0; }
                else
                {
                    bool town=j.x>505 && j.x<705; if(town && j.pace>2.4f) goal=2.2f; float stop=Country.TownX+(j.way>0?j.east:j.west);
                    if(!j.stopped && j.pause>0 && (stop-j.x)*j.way<1.6f && (stop-j.x)*j.way>-2) { j.stopped=true; j.wait=j.pause; goal=0; } else if(!j.stopped && j.pause>0 && (stop-j.x)*j.way is > 0 and < 7) goal=Mathf.Min(goal,1.2f);
                    if((you-j.at).sqrMagnitude<400 && place==Place.Ranch && Ahead(j,you,2.4f,.55f)) held=true;
                    if(j.shown && town) foreach(var f in folk) if(f!=null && f.shown && (f.root.position-j.at).sqrMagnitude<180 && Ahead(j,f.root.position,1.6f,.3f)) { held|=j.stuck<7; break; }
                    foreach(var o in journeys) if(o!=j && o.way==j.way && Ahead(j,o.at-o.facing*o.rear,2.5f,.6f)) held=true;
                    float rail=Country.TownX+Town.Rail,to=(rail-j.x)*j.way-j.front; if(train.running && Mathf.Abs(train.nose)<75 && to>0 && to<4.5f) held=true;
                }
                if(held) { goal=0; j.stuck+=dt; } else if(j.speed>.6f) j.stuck=0;
                j.speed=Mathf.MoveTowards(j.speed,goal,dt*(goal<j.speed?2.6f:.9f)); float before=j.x; var old=OnRoad(j.x,j.way); j.x+=j.way*j.speed*dt*Mathf.Cos(Mathf.Atan(Country.Road(j.x+.5f)-Country.Road(j.x-.5f)));
                if(j.way>0?j.x>j.to:j.x<j.from) { j.way=-j.way; j.stopped=false; j.wait=j.rest; j.speed=0; if(j.root) j.root.gameObject.SetActive(false); j.shown=false; }
                // After dark nobody new sets out.
                if(dark && j.wait>0 && (j.x>=j.to-2 || j.x<=j.from+2)) j.wait=Mathf.Max(j.wait,5);
                bool resting=j.wait>0 && (j.x>=j.to-2 || j.x<=j.from+2); j.at=OnRoad(j.x,j.way); j.facing=(OnRoad(j.x+j.way*1.5f,j.way)-OnRoad(j.x-j.way*1.5f,j.way)).normalized;
                float far=(you-j.at).magnitude; bool show=!resting && place==Place.Ranch && far<(j.shown?150:140); if(!show) { if(j.shown) { j.shown=false; j.root.gameObject.SetActive(false); } continue; }
                if(!j.root) { if(building++>0 && dt>0) continue; Harness(j); }
                if(!j.shown) { j.shown=true; j.root.gameObject.SetActive(true); }
                Pose(j,far,dt);
            }
        }
        void Pose(Journey j,float far,float dt)
        {
            float Ground(float ahead) { var p=j.at+j.facing*ahead; return Country.Ground(p.x,p.z); }
            if(j.kind==Wayfarer.Rider)
            {
                float up=Ground(.8f),down=Ground(-.8f); j.root.SetPositionAndRotation(new(j.at.x,(up+down)*.5f,j.at.z),Quaternion.LookRotation(-j.facing-Vector3.up*((up-down)/1.6f))); var h=j.team[0]; h.Animate(j.speed,false,false,dt,true); if(j.person==null) return;
                var p=j.person; p.Do("idle"); p.Travel(0,0,dt); p.hips.position=h.Seat+j.root.up*(h.Post*.6f); for(int k=0;k<2;k++) p.Stirrup(k,h.Stirrup(k)+j.root.up*(.10f+.35f*h.Post)+j.root.forward*.05f,j.root.TransformPoint(new((2*k-1)*.42f,.50f,-.42f)),j.root.rotation*Quaternion.Euler(6,0,0)*Quaternion.Inverse(j.root.rotation));
                for(int k=0;k<2;k++) p.Grip(k,j.root.TransformPoint(new((2*k-1)*.07f,1.60f+h.Bob*.5f,-.50f)),Vector3.up,-j.root.forward,-j.root.right*(k==0?.7f:-.7f)-Vector3.up,1,.9f); h.Reins(null,false,p); p.Cover(j.hat_); return;
            }
            float fore=Ground(1),aft=Ground(-2); j.root.SetPositionAndRotation(new(j.at.x,(fore*2+aft)/3,j.at.z),Quaternion.LookRotation(-j.facing-Vector3.up*((fore-aft)/3)));
            j.rolled+=j.speed*dt; foreach(var (wheel,r) in j.wheels) { var hinge=wheel.parent.InverseTransformDirection(j.root.right); wheel.localRotation=Quaternion.AngleAxis(-j.rolled/r*Mathf.Rad2Deg,hinge); }
            // A spring or two, and a rutted road.
            float shake=Mathf.Clamp01(j.speed/2); j.pole.localPosition=Vector3.up*(.008f*Mathf.Sin(j.rolled*5.1f)*shake);
            for(int k=0;k<j.team.Count;k++) { var h=j.team[k]; var (ahead,side)=j.yoke[k]; float g=Ground(ahead)-j.root.position.y; h.root.localPosition=new(side,g+ahead*Mathf.Tan(Mathf.Asin(Mathf.Clamp((fore-aft)/3,-.5f,.5f)))*-1,-ahead); h.root.position=new(h.root.position.x,Ground(ahead),h.root.position.z); h.Animate(j.speed,false,false,dt,true); }
            if(j.person==null) return; var d=j.person; if(far>60 && (Time.frameCount+j.coat)%3!=0 && dt>0) return;
            d.Do("sit"); d.Travel(0,0,dt); float floor=j.kind==Wayfarer.Stage?-.62f:j.kind==Wayfarer.Freight?-.55f:-.50f; d.Sit(j.driver.position,j.driver.position.y+floor);
            for(int k=0;k<2;k++) d.Grip(k,j.driver.TransformPoint(new((2*k-1)*.10f,.26f,-.40f)),Vector3.up,-j.root.forward,-j.root.right*(k==0?.7f:-.7f)-Vector3.up,1,.9f); d.Cover(j.hat_);
            for(int k=0;k<j.reins.Length;k++) { var a=d.Palm(k%2); var b=j.team[k].Bit(k%2); j.reins[k].SetPositionAndRotation(b,Quaternion.LookRotation(a-b)); j.reins[k].localScale=new(1,1,(a-b).magnitude); }
        }
        // Where you end up when a wagon is where you were standing.
        public bool Shoulder(ref Vector3 pos)
        {
            if(!roads) return false; bool hit=false;
            foreach(var j in journeys)
            {
                if(!j.shown) continue; var gap=pos-j.at; gap.y=0; if(gap.sqrMagnitude>100) continue; var side=new Vector3(j.facing.z,0,-j.facing.x); float along=Vector3.Dot(gap,j.facing),across=Vector3.Dot(gap,side),wide=(along>1.2f && j.kind!=Wayfarer.Rider?.95f:j.half)+.32f;
                if(along<-j.rear-.3f || along>j.front || Mathf.Abs(across)>wide) continue; pos+=side*((across<0?-wide:wide)-across); hit=true;
            }
            return hit;
        }
        // How near the closest team is, and how fast it goes.
        public (float far,float speed,bool wheels) Hoofbeats(Vector3 pos) { float best=99,speed=0; bool wheels=false; if(roads) foreach(var j in journeys) if(j.shown && j.speed>.3f) { float d=(j.at-pos).magnitude; if(d<best) { best=d; speed=j.speed; wheels=j.kind!=Wayfarer.Rider; } } return (best,speed,wheels); }
    }
}
