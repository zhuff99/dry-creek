using UnityEngine;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        // A jointed horse. Legs swing from the hip and fold at the knee.
        sealed class HorseRig
        {
            public readonly Transform root;
            readonly Transform body,neck,head,tail;
            readonly Transform[] thighs=new Transform[4],shins=new Transform[4];
            readonly bool saddle;
            int coat;
            float phase,graze,effort;
            public float Bob {get; private set;}

            static float KneeZ(int i) => i>1?.09f:.005f;
            public HorseRig(RanchView view,Transform parent,int coat,bool saddle)
            {
                this.coat=coat; this.saddle=saddle;
                root=new GameObject("Horse").transform;
                root.SetParent(parent,false);
                body=view.Make("Barrel",HorseModels.Body(coat,saddle),Vector3.zero,root);
                neck=view.Make("Neck",HorseModels.Neck(coat,saddle),new(0,1.25f,-.74f),body);
                head=view.Make("Head",HorseModels.Head(coat,saddle),new(0,.64f,-.37f),neck);
                tail=view.Make("Tail",HorseModels.Tail(coat),new(0,1.29f,.93f),body);
                for(int i=0;i<4;i++)
                {
                    thighs[i]=view.Make("Leg",HorseModels.Thigh(coat,i>1),new(HorseModels.LegX[i],HorseModels.Hip,HorseModels.LegZ[i]),root);
                    shins[i]=view.Make("Hoof",Shin(i),new(0,HorseModels.Knee,KneeZ(i)),thighs[i]);
                }
            }

            // Moves the joint to the middle of the knee.
            Model Shin(int i)
            {
                var m=HorseModels.Shin(coat,i>1);
                for(int k=0;k<m.points.Count;k++) m.points[k]-=new System.Numerics.Vector3(0,0,KneeZ(i));
                return m;
            }

            public void Paint(int next)
            {
                if(coat==next) return;
                coat=next;
                void Coat(Transform part,Model m) => Fill(part.GetComponent<MeshFilter>().sharedMesh,m);
                Coat(body,HorseModels.Body(coat,saddle)); Coat(neck,HorseModels.Neck(coat,saddle));
                Coat(head,HorseModels.Head(coat,saddle)); Coat(tail,HorseModels.Tail(coat));
                for(int i=0;i<4;i++) { Coat(thighs[i],HorseModels.Thigh(coat,i>1)); Coat(shins[i],Shin(i)); }
            }

            public void Animate(float speed,bool gallop,bool eating,float dt)
            {
                effort=Mathf.MoveTowards(effort,Mathf.Clamp01(speed/4.5f),dt*5);
                graze=Mathf.MoveTowards(graze,eating && speed<.2f?1:0,dt*1.3f);
                if(speed>.1f) phase+=dt*Mathf.Min(15,3.2f+speed*(gallop?.85f:1.15f));
                float reach=(gallop?43:27)*effort,fold=(gallop?70:52)*effort;
                for(int i=0;i<4;i++)
                {
                    // Diagonal pairs at a trot. Fore and hind pairs at a gallop.
                    float at=phase+(gallop?(i>1?Mathf.PI*.9f:0)+(i%2)*.65f:i==0 || i==3?0:Mathf.PI);
                    thighs[i].localRotation=Quaternion.Euler(Mathf.Sin(at)*reach,0,0);
                    shins[i].localRotation=Quaternion.Euler(-Mathf.Max(0,Mathf.Cos(at))*fold,0,0);
                }
                Bob=(gallop?.075f*Mathf.Sin(phase+.6f):.035f*Mathf.Abs(Mathf.Sin(phase)))*effort;
                body.localPosition=Vector3.up*Bob;
                body.localRotation=Quaternion.Euler(gallop?Mathf.Sin(phase)*4.2f*effort:0,0,0);
                float t=Time.time,down=Mathf.SmoothStep(0,1,graze);
                float idle=Mathf.Sin(t*.9f)*2.4f*(1-effort);
                neck.localRotation=Quaternion.Euler(Mathf.Lerp(idle-(gallop?17:5)*effort+Mathf.Sin(phase+.9f)*(gallop?7:3)*effort,-112+Mathf.Sin(t*2.6f)*2.5f,down),
                    Mathf.Sin(t*.43f)*7*(1-effort)*(1-down),0);
                head.localRotation=Quaternion.Euler(Mathf.Lerp((gallop?11:2)*effort,60+Mathf.Sin(t*5.2f)*3,down),0,0);
                tail.localRotation=Quaternion.Euler(-(gallop?48:14)*effort,0,Mathf.Sin(t*1.7f)*11+Mathf.Sin(phase)*5*effort);
            }
        }

        HorseRig mount,trade;
        readonly Transform[] puffs=new Transform[16];
        readonly float[] puffAge=new float[16];
        int nextPuff;
        float puffWait,lift;
        // Set by the game every frame.
        public bool riding,grazingHorse,galloping;
        public float horseSpeed;
        public int tradeCoat;
        public float SaddleLift => riding?.96f:0;

        void DrawHorse(float dt)
        {
            var h=ranch.horse;
            bool here=h.owned && h.area==place;
            if(here && mount==null) mount=new HorseRig(this,root,h.coat,true);
            if(mount!=null)
            {
                mount.root.gameObject.SetActive(here);
                if(here)
                {
                    mount.Paint(h.coat);
                    mount.root.position=OnGround(h.x,h.z);
                    // Lean with the slope.
                    float a=h.heading*Mathf.Deg2Rad,sx=Mathf.Sin(a)*.8f,sz=Mathf.Cos(a)*.8f;
                    float climb=Mathf.Atan2(Country.Ground(h.x+sx,h.z+sz)-Country.Ground(h.x-sx,h.z-sz),1.6f)*Mathf.Rad2Deg;
                    var facing=Quaternion.Euler(climb,h.heading+180,0);
                    mount.root.rotation=dt<=0?facing:Quaternion.Slerp(mount.root.rotation,facing,1-Mathf.Exp(-dt*9));
                    mount.Animate(horseSpeed,galloping,grazingHorse && !riding,dt);
                }
            }
            if(!Rooms.Inside(place))
            {
                trade??=new HorseRig(this,layers[(int)Place.Town],tradeCoat,false);
                trade.Paint(tradeCoat);
                trade.root.SetPositionAndRotation(new(Country.TownX+HorseModels.LiveryX+.15f,0,Country.TownZ+HorseModels.LiveryZ+.35f),Quaternion.Euler(0,64,0));
                trade.Animate(0,false,false,dt);
            }
            Dust(here,dt);
        }

        Transform Puff(string name,int color,Transform parent=null)
        {
            var m=new Model();
            m.Quad(new(-.5f,-.5f,0),new(-.5f,.5f,0),new(.5f,.5f,0),new(.5f,-.5f,0),color);
            return Make(name,m,Vector3.zero,parent,6);
        }
        readonly MaterialPropertyBlock haze=new();
        void Fade(Transform puff,float strength)
        {
            haze.SetFloat("_Fade",strength);
            puff.GetComponent<MeshRenderer>().SetPropertyBlock(haze);
        }

        void Dust(bool here,float dt)
        {
            puffWait-=dt;
            bool wet=ranch.Winter;
            if(here && horseSpeed>4 && puffWait<=0)
            {
                puffWait=galloping?.055f:.12f;
                int i=nextPuff++%puffs.Length;
                if(!puffs[i])
                {
                    puffs[i]=Puff("Dust",0xe9c795,root);
                }
                puffAge[i]=wet?0:1;
                puffs[i].position=mount.root.position+mount.root.forward*Random.Range(.35f,.9f)+mount.root.right*Random.Range(-.3f,.3f)+Vector3.up*.05f;
            }
            for(int i=0;i<puffs.Length;i++)
            {
                if(!puffs[i]) continue;
                puffAge[i]-=dt*1.9f;
                puffs[i].gameObject.SetActive(puffAge[i]>0);
                if(puffAge[i]<=0) continue;
                puffs[i].position+=Vector3.up*dt*.55f;
                puffs[i].localScale=Vector3.one*(1.9f-puffAge[i]*1.25f);
                Fade(puffs[i],puffAge[i]*.55f);
            }
        }

        // Rider's seat, legs around the barrel, hands on the reins or one on the revolver.
        void Ride(Vector3 face)
        {
            var seat=mount.root.rotation;
            player.position=mount.root.position+Vector3.up*(.96f+mount.Bob);
            player.rotation=seat;
            float twist=0;
            if(aimed>0) twist=Smooth(aimed)*Mathf.Clamp(Mathf.DeltaAngle(seat.eulerAngles.y,Quaternion.LookRotation(-face).eulerAngles.y),-125,125);
            body.localPosition=Vector3.zero;
            body.localRotation=Quaternion.Euler((galloping?-13:-2)+kick*.16f,twist,0);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                legs[i].localRotation=Quaternion.Euler(20,0,s*31);
                var reins=Quaternion.Euler(47+mount.Bob*120,0,-s*9);
                arms[i].localRotation=GunArm(i,reins,Smooth(aimed)*Smooth(reach),Smooth(loading)*Smooth(reach),Smooth(reach),0);
            }
        }

        // Turns the camera away from the rancher, toward the livery corral.
        public Vector3 look;
        public void Closer(float reach) => distance=reach;

        public void Discard(Transform part)
        {
            var mesh=part.GetComponent<MeshFilter>().sharedMesh;
            meshes.Remove(mesh);
            Object.DestroyImmediate(part.gameObject); Object.DestroyImmediate(mesh);
        }

        // Fireflies over the grass on warm nights and a tumbleweed or two on the wind.
        readonly Transform[] sparks=new Transform[26],weeds=new Transform[2];
        void CreateAmbience()
        {
            for(int i=0;i<sparks.Length;i++)
            {
                var m=new Model();
                m.Box(0,0,0,.045f,.045f,.045f,0xf6ff8a);
                sparks[i]=Make("Firefly",m,Vector3.zero,null,2);
                sparks[i].gameObject.SetActive(false);
            }
            for(int i=0;i<weeds.Length;i++)
            {
                var m=new Model();
                for(int k=0;k<46;k++)
                {
                    var a=Tumble(m); var b=Tumble(m);
                    m.Rod(a,b,.014f,.009f,k%2==0?0xa87d49:0xc79c5e,4);
                }
                weeds[i]=Make("Tumbleweed",m,Vector3.zero);
            }
        }
        static System.Numerics.Vector3 Tumble(Model m)
        {
            var v=new System.Numerics.Vector3(m.Rand(-1,1),m.Rand(-1,1),m.Rand(-1,1));
            return System.Numerics.Vector3.Normalize(v)*m.Rand(.24f,.33f);
        }

        void DrawAmbience(float light,Vector3 pos)
        {
            bool warm=light<.35f && !ranch.Winter;
            for(int i=0;i<sparks.Length;i++)
            {
                float t=Time.time*.23f+i*7.3f;
                float glow=Mathf.Sin(Time.time*(1.1f+i%5*.23f)+i*2.1f);
                bool on=warm && glow>.1f;
                sparks[i].gameObject.SetActive(on);
                if(!on) continue;
                // Scattered over the grove and the pond.
                float x=i%2==0?-19+i%7*2.1f:-20+i%9*1.4f,z=i%2==0?-4-i%6*1.9f:-21-i%5*2;
                sparks[i].position=new(x+Mathf.Sin(t)*2.2f,.65f+.45f*Mathf.Sin(t*1.7f),z+Mathf.Cos(t*.8f)*2.2f);
                sparks[i].localScale=Vector3.one*(glow*1.25f);
            }
            for(int i=0;i<weeds.Length;i++)
            {
                float cycle=Time.time*.024f+i*.47f,t=Mathf.Repeat(cycle,1);
                float x=Mathf.Lerp(-36,36,t),hop=Mathf.Abs(Mathf.Sin(Time.time*2.3f+i));
                float z=(i==0?-.55f:-17.1f)+Mathf.Sin(t*19)*.3f;
                weeds[i].gameObject.SetActive(!ranch.Winter);
                weeds[i].position=new(x,.31f+hop*.26f,z);
                weeds[i].rotation=Quaternion.Euler(0,0,-x*150);
            }
        }
    }
}
