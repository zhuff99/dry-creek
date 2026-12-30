using Func=System.Func<DryCreek.Model>;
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
            readonly Transform[] reins;
            readonly bool saddle;
            int coat;
            float phase,graze,effort,walk;
            public float Run {get; private set;}
            public Vector3 Seat => body.TransformPoint(new Vector3(0,.98f,.015f));
            public float Bob {get; private set;}
            public float Post {get; private set;}
            public float Bank {get; private set;}

            // Horses of one color share their shapes.
            string Name(string part) => "Horse "+coat+(saddle?" saddled ":" ")+part;
            // Every shape of one horse, for sculpting ahead of time.
            public static (string,Func)[] Shapes(int coat,bool saddle)
            {
                string n="Horse "+coat+(saddle?" saddled ":" ");
                return new (string,Func)[]{(n+"Body",()=>HorseModels.Body(coat,saddle)),(n+"Neck",()=>HorseModels.Neck(coat,false)),(n+"Head",()=>HorseModels.Head(coat,saddle)),(n+"Tail",()=>HorseModels.Tail(coat)),
                    (n+"Haunch",()=>HorseModels.Thigh(coat,true)),(n+"Shoulder",()=>HorseModels.Thigh(coat,false)),(n+"Hind",()=>Shin(coat,true)),(n+"Fore",()=>Shin(coat,false))};
            }
            static float KneeZ(int i) => i>1?.09f:.005f;
            public HorseRig(RanchView view,Transform parent,int coat,bool saddle)
            {
                this.coat=coat; this.saddle=saddle;
                root=new GameObject("Horse").transform;
                root.SetParent(parent,false);
                body=view.Keep(Name("Body"),()=>HorseModels.Body(coat,saddle),Vector3.zero,root);
                neck=view.Keep(Name("Neck"),()=>HorseModels.Neck(coat,false),new(0,1.25f,-.74f),body);
                head=view.Keep(Name("Head"),()=>HorseModels.Head(coat,saddle),new(0,.64f,-.37f),neck);
                tail=view.Keep(Name("Tail"),()=>HorseModels.Tail(coat),new(0,1.29f,.93f),body);
                if(saddle)
                {
                    reins=new Transform[4];
                    for(int k=0;k<4;k++) reins[k]=view.Make("Rein",HorseModels.Rein(),Vector3.zero,root);
                }
                for(int i=0;i<4;i++)
                {
                    bool rear=i>1; thighs[i]=view.Keep(Name(rear?"Haunch":"Shoulder"),()=>HorseModels.Thigh(coat,rear),new(HorseModels.LegX[i],HorseModels.Hip,HorseModels.LegZ[i]),root);
                    shins[i]=view.Keep(Name(rear?"Hind":"Fore"),()=>Shin(coat,rear),new(0,HorseModels.Knee,KneeZ(i)),thighs[i]);
                }
            }

            // Moves the joint to the middle of the knee.
            static Model Shin(int coat,bool rear)
            {
                var m=HorseModels.Shin(coat,rear);
                for(int k=0;k<m.points.Count;k++) m.points[k]-=new System.Numerics.Vector3(0,0,KneeZ(rear?2:0));
                return m;
            }

            public void Paint(int next)
            {
                if(coat==next) return;
                coat=next;
                var all=Shapes(coat,saddle); void Coat(Transform part,int i) => part.GetComponent<MeshFilter>().sharedMesh=Stock(all[i].Item1,all[i].Item2);
                Coat(body,0); Coat(neck,1); Coat(head,2); Coat(tail,3);
                for(int i=0;i<4;i++) { Coat(thighs[i],i>1?4:5); Coat(shins[i],i>1?6:7); }
            }

            // Endpoints move independently with the head and the rider's hands.
            public void Reins(Transform[] sleeves=null,bool oneHand=false)
            {
                if(reins==null) return;
                void Strap(int index,Vector3 a,Vector3 b)
                {
                    var d=b-a;
                    reins[index].SetPositionAndRotation(a,Quaternion.LookRotation(d));
                    reins[index].localScale=new Vector3(1,1,d.magnitude);
                }
                for(int i=0;i<2;i++)
                {
                    int sign=2*i-1;
                    var bit=head.TransformPoint(new Vector3(sign*.122f,-.17f,-.325f));
                    var grip=sleeves==null?body.TransformPoint(new Vector3(sign*.04f,1.68f,-.27f)):
                        sleeves[oneHand?1:i].TransformPoint(new Vector3(0,-.21f,0));
                    var bend=(bit+grip)*.5f+root.right*(sign*.055f)-root.up*(sleeves==null?.22f:.085f);
                    Strap(2*i,bit,bend); Strap(2*i+1,bend,grip);
                }
            }

            public void Animate(float speed,bool gallop,bool eating,float dt,bool mounted=false,Jump jump=default,float bend=0)
            {
                effort=Mathf.MoveTowards(effort,Mathf.Clamp01(speed/2.4f),dt*7);
                Run=Toward(Run,gallop?Mathf.InverseLerp(8.8f,12.5f,speed):0,10,dt);
                walk=Toward(walk,1-Mathf.InverseLerp(2,5.5f,speed),12,dt);
                graze=Mathf.MoveTowards(graze,eating && speed<.2f?1:0,dt*1.3f);
                float length=Mathf.Lerp(Mathf.Lerp(4.05f,2.1f,walk),5.9f,Run);
                float air=jump.tuck;
                phase=Mathf.Repeat(phase+dt*speed*(1-air)/length,1);
                float beat=phase*2*Mathf.PI;
                float contact=Mathf.Lerp(.92f,1.08f,Run)/length;
                float trot=-.038f*Mathf.Cos(2*beat-1.2f);
                // The rider rises out of the saddle on alternating diagonal beats.
                Post=effort*(1-air)*Mathf.Lerp(.046f*(1-Mathf.Cos(beat-.7f)),.05f+.022f*Mathf.Sin(beat),Run);
                Bank=Toward(Bank,Mathf.Clamp(bend/52,-1,1)*effort*(1-air),10,dt);
                Bob=effort*(1-air)*(Mathf.Lerp(trot,.084f*Mathf.Sin(beat-1),Run)-.026f)-jump.crouch*.124f;
                body.localPosition=Vector3.up*Bob;
                float pitch=Mathf.Sin(beat)*5.3f*Run*(1-air)+jump.pitch*24;
                body.localRotation=Quaternion.Euler(pitch,0,Mathf.Sin(beat)*walk*effort*1.8f+Bank*5);
                for(int i=0;i<4;i++)
                {
                    // Four beats at a walk, diagonal pairs at a trot, then a leading foreleg.
                    bool rear=i>1;
                    float offset=i==0 || i==3?0:.5f;
                    if(rear) offset+=.25f*walk;
                    offset+=Run*(i switch { 1=>-.365f, 2=>.035f, 3=>-.33f, _=>0 });
                    FootPath(phase+offset,length,contact,out float forward,out float lift);
                    float z=KneeZ(i),rest=Mathf.Atan2(z,.44f)*Mathf.Rad2Deg;
                    float upper=Mathf.Sqrt(.44f*.44f+z*z);
                    // Forelegs fold on takeoff, then stretch to meet the dirt.
                    // The hind legs trail and gather later in the arc.
                    float reach=rear?-.11f-.47f*jump.pitch:.12f-.5f*jump.pitch;
                    float advance=Mathf.Lerp(forward*effort,reach,air)-z;
                    float shoulder=advance*.26f;
                    advance-=shoulder;
                    float y=HorseModels.Hip+Bob-HorseModels.LegZ[i]*pitch*Mathf.Deg2Rad;
                    float fold=rear?.28f-.18f*jump.pitch:.39f+.32f*jump.pitch;
                    float rise=Mathf.Lerp(lift*(.16f+.14f*Run-.055f*walk)*effort,fold,air);
                    float maxDrop=Mathf.Sqrt(Mathf.Max(.01f,(upper+.455f)*(upper+.455f)-advance*advance));
                    float drop=Mathf.Min(maxDrop,y-rise);
                    LegAngles(advance,drop,upper,.455f,rear,out float hip,out float knee);
                    // Shoulder and haunch travel under the barrel while the foot is planted.
                    thighs[i].localPosition=new Vector3(HorseModels.LegX[i],drop+rise,HorseModels.LegZ[i]-shoulder);
                    thighs[i].localRotation=Quaternion.Euler(hip+rest,0,0);
                    shins[i].localRotation=Quaternion.Euler(knee-rest,0,0);
                }
                float t=Time.time,down=Mathf.SmoothStep(0,1,graze);
                float idle=Mathf.Sin(t*.9f)*2.4f*(1-effort);
                neck.localRotation=Quaternion.Euler(Mathf.Lerp(idle-(5+12*Run)*effort+Mathf.Sin(beat+.9f)*(3+4*Run)*effort,-112+Mathf.Sin(t*2.6f)*2.5f,down)-air*19,
                    Mathf.Sin(t*.43f)*7*(1-effort)*(1-down)+Bank*14,0);
                head.localRotation=Quaternion.Euler(Mathf.Lerp((2+9*Run)*effort,60+Mathf.Sin(t*5.2f)*3,down),0,0);
                tail.localRotation=Quaternion.Euler(-(14+34*Run)*effort-air*16,0,Mathf.Sin(t*1.7f)*11+Mathf.Sin(beat)*5*effort-Bank*16);
                if(!mounted) Reins();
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
                    mount.root.position=OnGround(h.x,h.z)+Vector3.up*(riding?jump.height:0);
                    // Lean with the slope.
                    float a=h.heading*Mathf.Deg2Rad,sx=Mathf.Sin(a)*.8f,sz=Mathf.Cos(a)*.8f;
                    float climb=Mathf.Atan2(Country.Ground(h.x+sx,h.z+sz)-Country.Ground(h.x-sx,h.z-sz),1.6f)*Mathf.Rad2Deg;
                    var facing=Quaternion.Euler(climb,h.heading+180,0);
                    mount.root.rotation=dt<=0?facing:Quaternion.Slerp(mount.root.rotation,facing,1-Mathf.Exp(-dt*14));
                    mount.Animate(horseSpeed,galloping,grazingHorse && !riding,dt,riding,riding?jump:default,
                        Mathf.DeltaAngle(mount.root.eulerAngles.y,h.heading+180));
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
            bool wet=ranch.Winter || Rain>0 || Snow>0;
            if(here && !jump.airborne && horseSpeed>4 && puffWait<=0)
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
            float rise=mount.Post+jump.tuck*.105f;
            player.position=mount.Seat+mount.root.up*rise;
            player.rotation=seat;
            float twist=0;
            if(aimed>0) twist=Smooth(aimed)*Mathf.Clamp(Mathf.DeltaAngle(seat.eulerAngles.y,Quaternion.LookRotation(-face).eulerAngles.y),-125,125);
            float lean=-3-10*mount.Run-mount.Bob*34-rise*64-16*jump.tuck;
            body.localRotation=Quaternion.Euler(lean+kick*.16f,twist+mount.Bank*8,mount.Bank*13);
            body.localPosition=Vector3.up*.55f-body.localRotation*(Vector3.up*.55f);
            head.localRotation=Quaternion.Euler(-lean*.78f+pitched*.6f*Smooth(aimed),mount.Bank*17,-mount.Bank*8);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                legs[i].localPosition=new Vector3(s*.234f,.51f,0);
                legs[i].localRotation=Quaternion.Euler(39-rise*95,0,s*(46-rise*33));
                knees[i].localRotation=Quaternion.Euler(-63+rise*155,0,-s*28);
                boots[i].localRotation=Quaternion.Inverse(legs[i].localRotation*knees[i].localRotation)*Quaternion.Euler(6,0,s*4);
                elbows[i].localRotation=Quaternion.Euler(gunShown && i==0?0:31-13*jump.tuck+mount.Bob*65,0,0);
                var reins=Quaternion.Euler(38-mount.Bob*40+24*jump.tuck+s*mount.Bank*8,0,-s*14);
                arms[i].localRotation=GunArm(i,reins,Smooth(aimed)*Smooth(reach),Smooth(loading)*Smooth(reach),Smooth(reach),0);
            }
            mount.Reins(elbows,gunShown);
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
            bool warm=light<.35f && !ranch.Winter && Rain+DustLoad+Snow<.05f;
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
                weeds[i].gameObject.SetActive(!ranch.Winter && Rain+Snow<.05f);
                weeds[i].position=new(x,.31f+hop*.26f,z);
                weeds[i].rotation=Quaternion.Euler(0,0,-x*150);
            }
        }
    }
}
