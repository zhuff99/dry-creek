using UnityEngine;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        // A horse somebody can ride.
        sealed class HorseRig
        {
            public readonly Transform root;
            readonly Beast beast; readonly Transform[] reins;
            int coat;
            float graze,effort,walk=1,run,crouch;
            public float Run {get; private set;}
            // The rancher sits with the hips a hand above the leather.
            public Vector3 Seat => beast.Mark("seat")-beast.Bone("back").up*.455f;
            public Vector3 Bit(int k) => beast.Mark(k==0?"bitR":"bitL");
            public float Bob {get; private set;}
            public float Post {get; private set;}
            public float Bank {get; private set;}
            public Vector3 Stirrup(int k) => beast.Mark(k==0?"stirrupR":"stirrupL");

            public HorseRig(RanchView view,Transform parent,int coat,bool saddle,bool harness=false)
            {
                this.coat=coat; beast=new Beast(parent,"Horse","Horse_gaits",HorseHide(coat),saddle?"Tack":harness?"Bridle":null,saddle || harness?Leather(coat):null); root=beast.root; root.name="Horse";
                if(!saddle) return;
                reins=new Transform[4]; for(int k=0;k<4;k++) reins[k]=view.Make("Rein",HorseModels.Rein(),Vector3.zero,root);
            }
            // Something buckled on, drawn where it goes on a horse standing square.
            public void Buckle(Transform what,string bone) { what.SetParent(beast.Bone(bone),false); what.localPosition=-beast.kind.at[beast.kind.Bone(bone)]; what.localRotation=Quaternion.identity; }
            public void Paint(int next) { if(coat==next) return; coat=next; beast.Paint(HorseHide(coat)); }

            // Endpoints move independently with the head and the rider's hands.
            public void Reins(Transform[] sleeves=null,bool oneHand=false,Human rider=null)
            {
                if(reins==null) return;
                void Strap(int index,Vector3 a,Vector3 b)
                {
                    var d=b-a; if(d.sqrMagnitude<.0001f) return;
                    reins[index].SetPositionAndRotation(a,Quaternion.LookRotation(d)); reins[index].localScale=new Vector3(1,1,d.magnitude);
                }
                for(int i=0;i<2;i++)
                {
                    int sign=2*i-1; var bit=beast.Mark(i==0?"bitR":"bitL");
                    var grip=rider!=null?rider.Palm(oneHand?1:i):sleeves==null?beast.Near("back",new(sign*.05f,1.66f,-.44f)):sleeves[oneHand?1:i].TransformPoint(new Vector3(0,-Figures.GripY,0));
                    // They pass either side of the neck.
                    var bend=beast.Near("neck1",new(sign*.19f,1.36f,-.80f)); bend=Vector3.Lerp(bend,(bit+grip)*.5f+root.right*(sign*.16f)-Vector3.up*.05f,rider!=null?.72f:.35f);
                    Strap(2*i,bit,bend); Strap(2*i+1,bend,grip);
                }
            }

            public void Animate(float speed,bool gallop,bool eating,float dt,bool mounted=false,Jump jump=default,float bend=0)
            {
                effort=Mathf.MoveTowards(effort,Mathf.Clamp01(speed/1.3f),dt*5); float air=jump.tuck;
                Run=Toward(Run,gallop?Mathf.InverseLerp(8.8f,12.5f,speed):0,10,dt);
                walk=Toward(walk,1-Mathf.InverseLerp(2,4.1f,speed),9,dt); run=Toward(run,Mathf.InverseLerp(5.9f,7.8f,speed),7,dt);
                graze=Mathf.MoveTowards(graze,eating && speed<.2f?1:0,dt*.8f); crouch=Toward(crouch,jump.crouch,20,dt);
                beast.Step(walk*(1-run),(1-walk)*(1-run),run,speed,effort,dt,air,jump.pitch);
                float beat=beast.phase*2*Mathf.PI,t=Time.time+beast.Seed,down=Mathf.SmoothStep(0,1,graze),still=1-effort;
                // The rider rises out of the saddle on alternating diagonal beats of a trot, and rocks with a gallop.
                Post=effort*(1-air)*Mathf.Lerp(.040f*(1-Mathf.Cos(beat-.7f))*(1-walk),.045f+.022f*Mathf.Sin(beat),run);
                Bank=Toward(Bank,Mathf.Clamp(bend/52,-1,1)*effort*(1-air),10,dt); Bob=effort*(1-air)*(-.03f+.05f*run*Mathf.Sin(beat-1))-crouch*.1f;
                float look=(Mathf.PerlinNoise(t*.13f,beast.Seed)-.5f)*still; beast.Head(down,look*(mounted?26:64)*(1-down)+Bank*16+Mathf.Sin(t*.6f)*8*down,Mathf.Sin(t*.9f)*.025f*still+air*.16f,down*(.07f+.07f*Mathf.Sin(t*5.2f)));
                beast.Ears(Mathf.Max(0,Mathf.Sin(t*1.3f)*Mathf.Sin(t*.53f+1)-.5f)*90*still);
                beast.Tail((.18f+.65f*run)*effort+air*.3f,(Mathf.Sin(t*1.7f)*Mathf.Max(0,Mathf.Sin(t*.41f))*24)*still+Mathf.Sin(beat)*5*effort,-Bank*16);
                beast.Stand(Bank*5+Mathf.Sin(beat)*walk*effort*.8f,.1f);
                root.GetChild(0).localPosition+=Vector3.down*(crouch*.11f); if(crouch<.01f && jump.pitch!=0) root.GetChild(0).localRotation*=Quaternion.Euler(jump.pitch*24*air,0,0);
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
        public float SaddleLift => riding?1.04f:0;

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
            player.position=mount.Seat+mount.root.up*(rise-(Figures.Waist-.55f));
            player.rotation=seat;
            float twist=0;
            if(aimed>0) twist=Smooth(aimed)*Mathf.Clamp(Mathf.DeltaAngle(seat.eulerAngles.y,Quaternion.LookRotation(-face).eulerAngles.y),-125,125);
            float lean=-3-10*mount.Run-mount.Bob*34-rise*64-16*jump.tuck;
            skeleton.pelvis.SetLocalPositionAndRotation(Vector3.up*Figures.Waist,Quaternion.identity);
            skeleton.spine.localRotation=Quaternion.identity;
            skeleton.chest.localRotation=Quaternion.Euler(lean+kick*.16f,twist+mount.Bank*8,mount.Bank*13);
            head.localRotation=Quaternion.Euler(-lean*.78f+pitched*.6f*Smooth(aimed),mount.Bank*17,-mount.Bank*8);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                skeleton.hand[i].localRotation=Quaternion.identity;
                legs[i].localPosition=new Vector3(s*.217f,-.04f,0);
                legs[i].localRotation=Quaternion.Euler(48-rise*95,0,s*(38-rise*33));
                knees[i].localRotation=Quaternion.Euler(-76+rise*155,0,-s*26);
                boots[i].localRotation=Quaternion.Inverse(legs[i].localRotation*knees[i].localRotation)*Quaternion.Euler(6,0,s*4);
                elbows[i].localRotation=Quaternion.Euler(gunShown && i==0?0:31-13*jump.tuck+mount.Bob*65,0,0);
                var reins=Quaternion.Euler(38-mount.Bob*40+24*jump.tuck+s*mount.Bank*8,0,-s*14);
                arms[i].localRotation=GunArm(i,reins,Smooth(aimed)*Smooth(reach),Smooth(loading)*Smooth(reach),Smooth(reach),0);
            }
            if(!Real) mount.Reins(elbows,gunShown);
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
    }
}
