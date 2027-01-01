using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DryCreek
{
    // Every animal but the horses and cattle: a skin over a skeleton that plays movement made for it (Tools/fauna).
    public sealed partial class RanchView
    {
        sealed class Moves { public int frames; public float seconds,travel; public bool loops; public short[] turn; public float[] at; }
        static readonly Dictionary<string,Dictionary<string,Moves>> moves=new();
        static Dictionary<string,Moves> Learn(string name,int bones)
        {
            if(moves.TryGetValue(name,out var all)) return all; all=moves[name]=new(); var d=Resources.Load<TextAsset>("Herd/"+name+"_clips").bytes; int at=0;
            int Int() { at+=4; return BitConverter.ToInt32(d,at-4); } float Num() { at+=4; return BitConverter.ToSingle(d,at-4); }
            for(int k=Int();k>0;k--)
            {
                int n=d[at]; at+=1+n; string word=System.Text.Encoding.ASCII.GetString(d,at-n,n); var m=all[word]=new Moves{frames=Int(),seconds=Num(),loops=Int()!=0,travel=Num()}; m.turn=new short[m.frames*bones*4]; m.at=new float[m.frames*bones*3];
                for(int i=0;i<m.frames*bones;i++) { for(int j=0;j<4;j++,at+=2) m.turn[i*4+j]=BitConverter.ToInt16(d,at); for(int j=0;j<3;j++) m.at[i*3+j]=Num(); }
            }
            return all;
        }

        sealed class Creature
        {
            public readonly Transform root; readonly Breed kind; readonly Transform[] bone; readonly Dictionary<string,Moves> known; readonly SkinnedMeshRenderer[] skin;
            readonly Quaternion[] fromTurn; readonly Vector3[] fromAt; Moves now; public string doing; public float clock; float left,ease; bool fresh=true;
            public Creature(Transform parent,string breed,Material hide,bool shadow=true)
            {
                kind=Raise(breed,null); known=Learn(breed,kind.bone.Length); root=new GameObject(breed).transform; root.SetParent(parent,false); int n=kind.bone.Length; bone=new Transform[n]; fromTurn=new Quaternion[n]; fromAt=new Vector3[n];
                for(int i=0;i<n;i++) { bone[i]=new GameObject(kind.bone[i]).transform; int a=kind.above[i]; bone[i].SetParent(a<0?root:bone[a],false); bone[i].localPosition=kind.at[i]-(a<0?Vector3.zero:kind.at[a]); }
                skin=new SkinnedMeshRenderer[Detail(kind)]; var box=kind.mesh[0].bounds; box.Expand(box.size.magnitude*.35f); box.center-=kind.at[0];
                for(int k=0;k<skin.Length;k++) { var o=new GameObject("Skin "+k); o.transform.SetParent(root,false); var r=skin[k]=o.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh=kind.mesh[k]; r.bones=bone; r.rootBone=bone[0]; r.sharedMaterial=hide; r.quality=SkinQuality.Bone4; r.localBounds=box; if(!shadow) r.shadowCastingMode=ShadowCastingMode.Off; }
                Fade(root,skin);
            }
            public void Paint(Material hide) { foreach(var r in skin) r.sharedMaterial=hide; }
            public Transform Bone(string name) => bone[kind.Bone(name)];
            public Moves Move(string name) => known[name];
            public bool Done => now!=null && !now.loops && clock>=now.seconds;
            // How fast a movement must be played for feet to keep up with the ground.
            public float Pace(string name,float speed) { var m=known[name]; return speed*m.seconds/(m.travel*Mathf.Max(.01f,root.lossyScale.y)); }
            public void Play(string name,float dt,float rate=1,float ease=.16f)
            {
                if(doing!=name)
                {
                    for(int i=0;i<bone.Length;i++) { fromTurn[i]=bone[i].localRotation; fromAt[i]=bone[i].localPosition; }
                    now=known[name]; doing=name; this.ease=left=fresh?0:ease; clock=fresh && now.loops?UnityEngine.Random.value*now.seconds:0; fresh=false;
                }
                clock+=dt*rate; if(now.loops) clock=Mathf.Repeat(clock,now.seconds); else clock=Mathf.Min(clock,now.seconds); left=Mathf.Max(0,left-dt);
                bool seen=dt<=0; foreach(var r in skin) seen|=r.isVisible; if(!seen) return;
                float f=clock/now.seconds*(now.loops?now.frames:now.frames-1); int a=Mathf.Min((int)f,now.frames-1),b=now.loops?(a+1)%now.frames:Mathf.Min(a+1,now.frames-1),n=bone.Length; f-=a; float keep=ease>0?left/this.ease:0; if(this.ease<=0) keep=0; keep=keep*keep*(3-2*keep);
                for(int i=0;i<n;i++)
                {
                    int p=(a*n+i)*4,q=(b*n+i)*4; var t=now.turn; var turn=Quaternion.Lerp(new(t[p],t[p+1],t[p+2],t[p+3]),new(t[q],t[q+1],t[q+2],t[q+3]),f); p=(a*n+i)*3; q=(b*n+i)*3; var s=now.at; var at=Vector3.Lerp(new(s[p],s[p+1],s[p+2]),new(s[q],s[q+1],s[q+2]),f);
                    if(keep>0) { turn=Quaternion.Slerp(turn,fromTurn[i],keep); at=Vector3.Lerp(at,fromAt[i],keep); } bone[i].localRotation=turn; bone[i].localPosition=at;
                }
            }
            public void Photo(int layer,string name,float at)
            {
                Play(name,0); clock=at; Play(name,0); foreach(var r in skin) { r.gameObject.layer=layer; r.updateWhenOffscreen=true; var f=new MaterialPropertyBlock(); f.SetFloat("_Mode",5); r.SetPropertyBlock(f); }
            }
        }
        static int Detail(Breed b) { int n=0; while(n<3 && b.mesh[n]) n++; return n; }
        static void Fade(Transform root,Renderer[] skin)
        {
            var fade=root.gameObject.AddComponent<LODGroup>(); var levels=new LOD[skin.Length]; for(int k=0;k<levels.Length;k++) levels[k]=new LOD(k==levels.Length-1?.0045f:k==0?.16f:.045f,new[]{skin[k]}); fade.SetLODs(levels); fade.RecalculateBounds();
        }
        // One that never changes its pose.
        static Transform Statue(Transform parent,string breed,Material hide,bool shadow=true)
        {
            var kind=Raise(breed,null); var root=new GameObject(breed).transform; root.SetParent(parent,false); var skin=new Renderer[Detail(kind)];
            for(int k=0;k<skin.Length;k++) { var o=new GameObject("Skin "+k); o.transform.SetParent(root,false); o.AddComponent<MeshFilter>().sharedMesh=kind.mesh[k]; var r=o.AddComponent<MeshRenderer>(); r.sharedMaterial=hide; if(!shadow) r.shadowCastingMode=ShadowCastingMode.Off; skin[k]=r; }
            Fade(root,skin); return root;
        }

        // ---- The hen house ----
        // A chick until it has feathers, then a small hen, then a hen.
        sealed class Hen { public Transform root; public Creature hen,chick; public Vector3 at,goal; public float wait; public string doing="look"; public bool placed; public Creature Body(bool young) { if(hen.root.gameObject.activeSelf==young) { hen.root.gameObject.SetActive(!young); chick.root.gameObject.SetActive(young); } return young?chick:hen; } }
        readonly Hen[] hens=new Hen[3];
        Transform NewHen(int pen,Transform parent)
        {
            var h=hens[pen-3]=new Hen{root=new GameObject("Hen").transform}; h.root.SetParent(parent,false); h.hen=new Creature(h.root,"Hen",Hide("Hen"+(pen-2)+"_color")); h.chick=new Creature(h.root,"Chick",Hide("Chick_color")); h.chick.root.gameObject.SetActive(false); return h.root;
        }
        static float HenSize(Livestock a) => a.Adult?1.12f:a.caredDays<2?1.9f+a.caredDays*.3f:.56f+a.caredDays*.10f;
        void MoveHen(int pen,Livestock a,float speed,string idle,float dt)
        {
            bool young=!a.Adult && a.caredDays<2; var b=hens[pen-3].Body(young); if(speed>0) { string way=!young && speed>1.2f?"run":"walk"; b.Play(way,dt,Mathf.Clamp(b.Pace(way,speed),.5f,3)); } else b.Play(young?"look":idle,dt,1,.25f);
        }
        void PenHen(int pen,Livestock a,float love,float dt)
        {
            var h=hens[pen-3]; var mid=new Vector3(3.75f,0,3.16f*(1-pen%3)); if(!h.placed || (h.at-mid).sqrMagnitude>4) { h.placed=true; h.at=h.goal=mid; h.wait=pen; h.root.rotation=Quaternion.Euler(0,pen*70,0); }
            var gap=h.goal-h.at; float speed=0;
            if(gap.sqrMagnitude>.0004f) { speed=.34f; h.at=Vector3.MoveTowards(h.at,h.goal,dt*speed); h.root.rotation=Quaternion.RotateTowards(h.root.rotation,Quaternion.LookRotation(-gap),dt*260); }
            else if((h.wait-=dt)<0)
            {
                float what=UnityEngine.Random.value; if(what<.45f) { h.goal=mid+new Vector3(UnityEngine.Random.Range(-.62f,.62f),0,UnityEngine.Random.Range(-.72f,.72f)); h.wait=UnityEngine.Random.Range(2.5f,6); h.doing="look"; }
                else { h.doing=what<.78f?"peck":what<.90f?"look":"sit"; h.wait=h.doing=="sit"?UnityEngine.Random.Range(8f,16f):h.doing=="peck"?6.4f:4.5f; }
            }
            h.root.localScale=Vector3.one*HenSize(a); h.root.position=h.at+Vector3.up*(.034f+.09f*Mathf.Abs(Mathf.Sin(love*9))*love); MoveHen(pen,a,speed,love>0?"look":h.doing,dt);
        }

        // ---- Coyotes and pronghorn run like the horses do, on shorter legs ----
        readonly Beast[] hunters=new Beast[3],deer=new Beast[10]; readonly float[] hunterPace=new float[3],deerPace=new float[10],deerDown=new float[10];
        public Transform NewCoyote(int i) { hunters[i]=new Beast(layers[0],"Coyote","Horse_gaits",new[]{Hide("Coyote_color")}); return hunters[i].root; }
        public void MoveCoyote(int i,float speed,bool dig,bool dead,float dt)
        {
            var b=hunters[i]; float t=Time.time+b.Seed; hunterPace[i]=Mathf.MoveTowards(hunterPace[i],dead?1.25f:speed>.1f?1:0,dt*6); float go=hunterPace[i],run=Mathf.Clamp01((speed-3)/2);
            b.Step(0,dead?0:1-run,dead?1:run,dead?0:speed*2.1f,go,dt); float busy=dig?1:0;
            b.Head(dead?0:busy*(.55f+.25f*Mathf.Sin(t*13)),dead?0:(1-go)*(1-busy)*(Mathf.PerlinNoise(t*.3f,b.Seed)-.5f)*90,dead?-.25f:-.10f*go,dig?.18f*Mathf.Abs(Mathf.Sin(t*11)):0); b.Ears(dead?0:Mathf.Max(0,Mathf.Sin(t*1.3f)*Mathf.Sin(t*.7f)-.4f)*50); b.Tail(dead?0:go*.55f,Mathf.Sin(t*2.3f)*(dead?0:7)); b.Stand();
        }
        Transform NewDeer(int i,bool buck) { deer[i]=new Beast(layers[0],"Pronghorn","Horse_gaits",new[]{Hide("Pronghorn_color")}); deer[i].Size("hornL",buck?1:.32f); deer[i].Size("hornR",buck?1:.32f); return deer[i].root; }
        void MoveDeer(int i,float speed,bool graze,bool alert,float dt)
        {
            var b=deer[i]; float t=Time.time+b.Seed; deerPace[i]=Mathf.MoveTowards(deerPace[i],Mathf.Clamp01(speed*2),dt*3); deerDown[i]=Mathf.MoveTowards(deerDown[i],graze?1:0,dt*(alert?3:.9f)); float go=deerPace[i],run=Mathf.Clamp01((speed-3)/3),down=Mathf.SmoothStep(0,1,deerDown[i]);
            b.Step(1-run,0,run,speed*1.45f,go,dt); b.Head(down,(1-go)*(1-down*.7f)*(Mathf.PerlinNoise(t*.21f,b.Seed)-.5f)*80,(alert?.35f:.08f)*(1-down)*(1-run),(1-go)*(.03f+.03f*Mathf.Sin(t*6))); b.Ears(Mathf.Max(0,Mathf.Sin(t*1.9f)*Mathf.Sin(t*.57f)-.4f)*70); b.Tail(run*.5f,Mathf.Sin(t*5)*Mathf.Max(0,Mathf.Sin(t*.8f)-.5f)*40); b.Stand();
        }
        void DropDeer(int i,float dt) { deerPace[i]=Mathf.MoveTowards(deerPace[i],1.25f,dt*4); var b=deer[i]; b.Step(0,0,1,0,deerPace[i],dt); b.Head(0,0,-.25f); b.Stand(); }

        // ---- Rattlesnakes ----
        readonly List<Creature> snakes=new(); public const float SnakeSize=1.3f;
        public Transform NewSnake() { var c=new Creature(layers[0],"Rattler",Hide("Rattler_color")); c.root.localScale=Vector3.one*SnakeSize; snakes.Add(c); return c.root; }
        // 0 basking, 1 rattling, 2 striking.
        public void MoveSnake(Transform which,int mood,float dt) { foreach(var c in snakes) if(c.root==which) { if(mood==2) c.Play("strike",dt,1,.05f); else if(c.doing!="strike" || c.Done || mood==0) c.Play(mood==1?"rattle":"rest",dt,1,.22f); else c.Play("strike",dt); return; } }

        // What sits for its picture in the guide book.
        Transform Pose(string animal,Transform parent,int layer)
        {
            Creature c; switch(animal)
            {
                case "coyote": case "pronghorn": { bool wolf=animal=="coyote"; var b=new Beast(parent,wolf?"Coyote":"Pronghorn","Horse_gaits",new[]{Hide(wolf?"Coyote_color":"Pronghorn_color")}); b.Rest(); b.Hooves(); b.Stand(); b.Photo(layer); return b.root; }
                case "hen": c=new Creature(parent,"Hen",Hide("Hen1_color")); c.Photo(layer,"look",.2f); break;
                case "rattler": c=new Creature(parent,"Rattler",Hide("Rattler_color")); c.Photo(layer,"rattle",.2f); break;
                case "quail": c=new Creature(parent,"Quail",Hide("Quail_color")); c.Photo(layer,"look",.2f); break;
                case "prairie dog": c=new Creature(parent,"PrairieDog",Hide("PrairieDog_color")); c.Photo(layer,"look",.2f); break;
                case "rabbit": c=new Creature(parent,"Rabbit",Hide("Rabbit_color")); c.Photo(layer,"sit",.2f); break;
                default: return null;
            }
            return c.root;
        }
    }
}
