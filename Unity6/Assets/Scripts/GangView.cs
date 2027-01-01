using System;
using UnityEngine;

namespace DryCreek
{
    // The gang as you see them, the shots they fire, and how they go down.
    public sealed partial class RanchView
    {
        sealed class Outlaw { public Transform root,gun,flash,hat,mask; public Human h; public float flashed=-1,clock; }
        readonly Outlaw[] outlaws=new Outlaw[Gang.Size]; GameObject gangFloor; Transform[] gangFire;
        readonly Transform[] theirs=new Transform[4]; readonly Vector3[] theirFrom=new Vector3[4],theirTo=new Vector3[4]; readonly float[] theirAge={-1,-1,-1,-1}; int nextTheirs;

        static Vector3 Roosting(float x,float z) => new(Country.Sites[Country.Roost].x+x,0,Country.Sites[Country.Roost].z+z);
        public bool RaiseGang(int i)
        {
            if(outlaws[i]!=null) return true;
            var man=Gang.Men[i]; int who=Array.FindIndex(Passersby.Everyone,p=>p.name==man.body); if(who<0 || coming[who]==null || !coming[who].isDone) return false;
            var o=new Outlaw{root=new GameObject("Bandit").transform,clock=i*3.1f}; o.root.SetParent(layers[0],false); o.h=Human.Create(coming[who].asset as Performer,o.root,Stature); if(o.h==null) { UnityEngine.Object.Destroy(o.root.gameObject); return false; }
            o.h.Tint(man.tint); var like=Townsfolk.Looks[who];
            o.hat=Stand("Hat",Stock("Bandit hat "+i,()=>Figures.Hat(new Look{grain=1.2f,skin=like.skin,hair=like.hair,hat=man.hat,brim=man.brim})),o.h.Crown,Vector3.zero,0); Fit(o.hat,o.hat.GetComponent<MeshFilter>().sharedMesh,o.h); o.h.Cover(o.hat);
            o.mask=Make("Bandana",Kerchief(man.mask,o.h.Skull),Vector3.zero,o.h.Crown); o.gun=Forge("Revolver",o.h.hand[0],Vector3.zero); o.gun.SetParent(o.root,true); o.gun.localScale=Vector3.one;
            o.flash=Make("Muzzle flash",Sidearm.Flash(),new(0,Sidearm.Bore,Sidearm.Muzzle),o.gun,2); o.flash.gameObject.SetActive(false); outlaws[i]=o;
            // Nobody here is ever in the way of the view.
            var whole=new MaterialPropertyBlock(); whole.SetFloat("_Open",.001f); foreach(var r in o.root.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(whole); return true;
        }
        // Tied behind the head, over the nose, hanging to a point under the chin.
        static Model Kerchief(int color,Vector3 skull)
        {
            var m=new Model{round=true}; float wide=skull.x*.5f,front=-skull.y,back=skull.z; const int n=20; var rows=new Vector3[6][];
            for(int j=0;j<6;j++)
            {
                rows[j]=new Vector3[n+1]; float t=j/5f;
                for(int i=0;i<=n;i++)
                {
                    float a=Mathf.PI*(i/(float)n*1.5f-.75f),s=Mathf.Sin(a),c=Mathf.Cos(a),ahead=Mathf.Clamp01(c); float swell=j==0?1.03f:1.10f-.10f*t;
                    float y=-.150f-.030f*(1-ahead)-t*(.045f+.115f*ahead*ahead),r=c>0?front+.020f*ahead*(1-t*.6f):back*.86f;
                    rows[j][i]=new Vector3(s*(wide+.006f)*swell,y+.004f*Mathf.Sin(i*2.1f+j),-c*r*swell);
                }
            }
            for(int j=0;j<5;j++) for(int i=0;i<n;i++) { var a=On3(rows[j][i]); var b=On3(rows[j+1][i]); var c=On3(rows[j+1][i+1]); var d=On3(rows[j][i+1]); m.Quad(a,b,c,d,j==0?Model.Mix(color,0xffffff,.10f):color); m.Quad(d,c,b,a,color); }
            return m;
        }
        static System.Numerics.Vector3 On3(Vector3 v) => new(v.x,v.y,v.z);

        public void ShowBandit(int i,Vector3 at,Vector3 face,float speed,float covered,string act,float level,float duck,float flinch,Vector3 aim,bool seated,bool drawn,float dt)
        {
            var o=outlaws[i]; if(o==null) return; var h=o.h; o.clock+=dt;
            o.flashed-=dt; o.flash.gameObject.SetActive(o.flashed>0);
            o.gun.gameObject.SetActive(drawn || h.Down); if(h.Down) { h.Rest(dt); if(o.hat.parent==o.root) h.Bare(); else h.Cover(o.hat); return; }
            o.root.position=OnGround(at.x,at.z); if(face.sqrMagnitude>.001f) o.root.rotation=Quaternion.Slerp(o.root.rotation,Quaternion.LookRotation(-face),1-Mathf.Exp(-dt*9));
            h.Do(act); h.Travel(speed,covered,dt); var right=-o.root.right; var ahead=-o.root.forward;
            if(seated) h.Sit(o.root.position+Vector3.up*(.49f*Stature)+ahead*-.02f,o.root.position.y); else h.Stand((x,z)=>Country.Ground(x,z),o.root.position.y,duck*.34f);
            if(duck>0 || flinch>0) h.Lean(Quaternion.AngleAxis(26*duck-20*flinch,right));
            var eye=h.head.position; var way=(aim-eye).normalized; if(level>0) h.Lean(Quaternion.AngleAxis(-24*level,Vector3.up)); if(aim!=default) h.Look(Vector3.RotateTowards(ahead,way,1.1f,0),.85f);
            h.Face(Blinking(o.clock)?1:0,0,-.6f);
            if(level>0)
            {
                var from=h.shoulder[0].position+right*.1f; var line=(aim-from).normalized; var barrel=Quaternion.LookRotation(-line)*Quaternion.Euler(0,0,0); var fist=barrel*Quaternion.Euler(-GripSlant,0,0);
                h.Grip(0,from+line*.54f-right*.06f+Vector3.up*.02f*Mathf.Max(0,o.flashed)*8,fist*Vector3.up,fist*Vector3.back,right*.5f-Vector3.up,Smooth(level),1);
            }
            else if(drawn) h.Close(0,1);
            Draw_(o); h.Cover(o.hat);
        }
        // The revolver goes where the hand is.
        static void Draw_(Outlaw o) { var h=o.h; o.gun.rotation=Quaternion.LookRotation(-h.Along(0),h.Across(0))*Quaternion.Inverse(Quaternion.Euler(-GripSlant,0,0)); o.gun.position=h.Palm(0)-o.gun.rotation*On(Sidearm.Hold); }

        public Vector3 BanditAt(int i) => outlaws[i]==null?default:outlaws[i].h.hips.position;
        public (Vector3 feet,Vector3 hips,Vector3 neck,Vector3 head) BanditBody(int i) { var h=outlaws[i].h; return ((h.foot[0].position+h.foot[1].position)*.5f,h.hips.position,(h.shoulder[0].position+h.shoulder[1].position)*.5f,h.head.position+h.root.up*.08f); }
        public bool BanditUp(int i) => outlaws[i]!=null && !outlaws[i].h.Down;
        public bool BanditBodyLies(int i) => outlaws[i]!=null && outlaws[i].h.Down;

        public void BanditShoots(int i,Vector3 end,int kick)
        {
            var o=outlaws[i]; o.flashed=.055f; int k=nextTheirs++%4; if(!theirs[k]) theirs[k]=UnityEngine.Object.Instantiate(tracer.gameObject,tracer.parent).transform;
            theirFrom[k]=o.flash.position; theirTo[k]=end; theirAge[k]=0; if(kick>=0) Kick(end,(theirFrom[k]-end).normalized,kick);
        }
        public void DropBandit(int i,Vector3 push,bool head)
        {
            var o=outlaws[i]; if(o==null || o.h.Down) return; GangFloor(); o.h.Fall(push,head); o.flash.gameObject.SetActive(false);
            void Loose(Transform t,Vector3 size,float mass,Vector3 speed) { t.SetParent(o.root,true); var b=t.gameObject.AddComponent<Rigidbody>(); b.mass=mass; b.linearVelocity=speed; b.angularVelocity=new(3,2,4); b.interpolation=RigidbodyInterpolation.Interpolate; var c=new GameObject("shape"){layer=9}.transform; c.SetParent(t,false); var box=c.gameObject.AddComponent<BoxCollider>(); var s=t.lossyScale; box.size=new(size.x/s.x,size.y/s.y,size.z/s.z); var mesh=t.GetComponent<MeshFilter>(); if(mesh) box.center=mesh.sharedMesh.bounds.center; }
            Loose(o.gun,new(.04f,.12f,.26f),1,push*1.2f+Vector3.up*1.6f); if(head) Loose(o.hat,new(.32f,.13f,.36f),.3f,push*2.2f+Vector3.up*2.6f);
        }
        // Something solid for them to land on: the lie of the camp, and everything standing in it.
        void GangFloor()
        {
            if(gangFloor) return; gangFloor=new GameObject("Camp floor"){layer=10}; gangFloor.transform.SetParent(root,false); const int n=72; const float step=.6f; var points=new Vector3[(n+1)*(n+1)]; var corners=new int[n*n*6]; int k=0;
            for(int j=0;j<=n;j++) for(int i=0;i<=n;i++) { var p=Roosting((i-n/2)*step,(j-n/2)*step); points[j*(n+1)+i]=OnGround(p.x,p.z); }
            for(int j=0;j<n;j++) for(int i=0;i<n;i++) { int a=j*(n+1)+i,b=a+n+1; corners[k++]=a; corners[k++]=b; corners[k++]=b+1; corners[k++]=a; corners[k++]=b+1; corners[k++]=a+1; }
            gangFloor.AddComponent<MeshCollider>().sharedMesh=new Mesh{name="Camp floor",vertices=points,triangles=corners};
            foreach(var b in Landmarks.Solids(Country.Roost))
            {
                var t=new GameObject("Solid"){layer=10}.transform; t.SetParent(gangFloor.transform,false); var at=Roosting(b.x,b.z); t.position=OnGround(at.x,at.z)+Vector3.up*(b.h*.5f);
                if(b.d>=0) t.gameObject.AddComponent<BoxCollider>().size=new(b.w*2,b.h,b.d*2); else { var c=t.gameObject.AddComponent<CapsuleCollider>(); c.radius=b.w*.9f; c.height=Mathf.Max(b.h,b.w*1.8f); }
            }
        }
        public void ClearGang(int only=-1)
        {
            for(int i=0;i<outlaws.Length;i++) { if(outlaws[i]==null || only>=0 && i!=only) continue; outlaws[i].h.Dispose(); UnityEngine.Object.Destroy(outlaws[i].root.gameObject); outlaws[i]=null; }
            if(only<0 && gangFloor) { UnityEngine.Object.Destroy(gangFloor.GetComponent<MeshCollider>().sharedMesh); UnityEngine.Object.Destroy(gangFloor); gangFloor=null; }
        }
        public void DrawRoost(bool lit,float dt)
        {
            if(gangFire==null)
            {
                gangFire=new Transform[6]; var at=Roosting(0,0);
                for(int i=0;i<gangFire.Length;i++) { var flame=new Model(); flame.Post(0,0,0,.5f,.11f,i%2==0?0xff7626:0xffd35c,6,0); gangFire[i]=Make("Campfire",flame,OnGround(at.x+Mathf.Cos(i*1.9f)*.14f,at.z+Mathf.Sin(i*1.9f)*.14f,.1f),null,2); }
            }
            for(int i=0;i<gangFire.Length;i++)
            {
                gangFire[i].gameObject.SetActive(lit); float t=Time.time*7+i*2.1f;
                gangFire[i].localScale=new Vector3(1,.75f+.35f*Mathf.Sin(t)+.15f*Mathf.Cos(t*1.9f),1); gangFire[i].localRotation=Quaternion.Euler(8*Mathf.Sin(t*.8f),0,10*Mathf.Cos(t*.7f));
            }
            for(int k=0;k<4;k++)
            {
                if(theirAge[k]<0) continue; theirAge[k]+=dt; var path=theirTo[k]-theirFrom[k]; float far=path.magnitude,time=Mathf.Clamp(far/330,.035f,.15f),at=theirAge[k]/time; bool on=at<1.25f && far>.1f; theirs[k].gameObject.SetActive(on); if(!on) { theirAge[k]=-1; continue; }
                float head=Mathf.Min(far,at*far+1.2f),tail=Mathf.Clamp(at*far-far*.25f-1,0,far),size=1.1f-at*.6f; theirs[k].SetPositionAndRotation(theirFrom[k]+path*(tail/far),Quaternion.LookRotation(path)); theirs[k].localScale=new Vector3(size,size,Mathf.Max(.01f,head-tail));
            }
        }
    }
}
