using System;
using UnityEngine;

namespace DryCreek
{
    // The rancher you see. The jointed figure from before still works out where the hands go for tools, the revolver and the
    // reins, unseen, and this body does the walking and brings its hands to the same places.
    public sealed partial class RanchView
    {
        const float Stature=.93f,GripSlant=22;
        Human human;
        Vector3 bodyAt;
        float bodyPace,sidestep,pumping;
        WorkPose toil;
        internal Vector2 gripMiss;           // How far each palm is from the handle.
        internal Human Person=>human;

        bool Real=>human!=null && human.Shown;

        void CreateBody()
        {
            human=Embody(cowboy,ranch.worn); if(human==null) return;
            Array.Resize(ref avatar,avatar.Length+human.skin.Length); human.skin.CopyTo(avatar,avatar.Length-human.skin.Length);
        }
        // Gives a figure the real body. The hat is shared, and rides on whichever head is showing.
        Human Embody(Figure f,Tool[] worn)
        {
            var old=Array.FindAll(f.root.GetComponentsInChildren<Renderer>(true),r=>r.transform!=f.part[Brim] && !(held && r.transform.IsChildOf(held)));
            var on=Human.Create(f.root,Stature); if(on==null) return null;
            f.person=on; f.old=old; on.Dress(worn);
            f.gun=Forge("Revolver in the holster",on.Holster,new(0,.002f,-.046f));
            Swap(f,true); return on;
        }
        static void Swap(Figure f,bool real)
        {
            f.person.Shown=real; foreach(var r in f.old) if(r) r.forceRenderingOff=real;
            var hat=f.part[Brim]; hat.SetParent(real?f.person.Crown:f.part[Face],false); f.hatted=null;
            if(!real) { hat.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity); hat.localScale=Vector3.one; }
            Settle(f);
        }
        // The brim rests just above the ears, however tall the hat.
        static void Settle(Figure f)
        {
            var mesh=f.part[Brim].GetComponent<MeshFilter>().sharedMesh; if(f.person==null || !f.person.Shown || !mesh || mesh==f.hatted) return; f.hatted=mesh;
            Fit(f.part[Brim],mesh,f.person);
        }
        // Made to measure: a finger's width of felt around the head, and a crown just tall enough to clear it.
        static void Fit(Transform hat,Mesh mesh,Human person)
        {
            const float felt=.006f; var head=person.Skull; var shape=mesh.bounds; bool bonnet=shape.min.y<Figures.HatBand-.2f;
            var size=new Vector3((head.x*.5f+felt)/Figures.HatWide,bonnet?.43f:Mathf.Clamp(.104f/(shape.max.y-Figures.HatBand),.375f,.50f),((head.z-head.y)*.5f+felt)/Figures.HatDeep);
            var tilt=Quaternion.Euler(5,0,0); hat.localRotation=tilt; hat.localScale=size;
            hat.localPosition=new Vector3(0,-.086f,(head.y+head.z)*.5f)-tilt*Vector3.Scale(new Vector3(0,Figures.HatBand,Figures.HatMiddle),size);
        }
        // The rancher from before is still here, for anybody who would rather have that one.
        public void Realistic(bool on)
        {
            if(human==null || human.Shown==on) return;
            Swap(cowboy,on); held.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity); if(doll?.person!=null) Swap(doll,on); furnished=-1; foreach(var f in folk) if(f?.person!=null) Swap(f,on);
        }

        void Embody(Vector3 pos,float dt)
        {
            if(!Real) return;
            Settle(cowboy); bool slung=!gunShown && ranch.Armed; if(cowboy.gun.gameObject.activeSelf!=slung) cowboy.gun.gameObject.SetActive(slung);
            float covered=Vector3.Distance(new(pos.x,0,pos.z),new(bodyAt.x,0,bodyAt.z)); bodyAt=pos; if(covered>1 || riding) covered=0;
            bodyPace=dt>0?covered/dt:0;
            float air=riding?0:jump.tuck,ready=Smooth(reach),raise=gunShown?Smooth(aimed)*ready:0,load=gunShown?Smooth(loading)*ready:0,work=riding?0:toil.weight;
            // With the gun up the legs go one way and the shoulders another. Backing away plays the walk backwards.
            float way=0,back=1;
            if(raise>.3f && bodyPace>.2f) { way=Mathf.Atan2(-motion.x,-motion.z)*Mathf.Rad2Deg; if(Mathf.Abs(way)>105) { way-=180*Mathf.Sign(way); back=-1; } way=Mathf.Clamp(way,-80,80); }
            sidestep=Toward(sidestep,way,12,dt);
            human.root.localRotation=Quaternion.Euler(0,180+sidestep,0);
            human.Travel(bodyPace,covered*back,dt);
            pumping=Mathf.MoveTowards(pumping,!riding && !gunShown && !carrying && work<=0 ? Mathf.InverseLerp(2.5f,3.9f,bodyPace)*(1-air):0,dt*4); human.Pump(Mathf.SmoothStep(0,1,pumping));

            float spine=riding?1:Mathf.Max(raise,Mathf.Max(work,air));
            if(riding)
            {
                human.hips.position=skeleton.pelvis.position;
                for(int k=0;k<2;k++) human.Stirrup(k,mount.Stirrup(k)+player.up*(.10f+.35f*mount.Post)+player.forward*.05f,player.position+player.rotation*new Vector3((2*k-1)*.42f,.50f,-.42f),player.rotation*Quaternion.Euler(6,0,0)*Quaternion.Inverse(player.rotation));
            }
            else
            {
                for(int k=0;k<2;k++) human.Leg(k,knees[k].position-legs[k].position,boots[k].position-knees[k].position,Quaternion.identity,air);
                float sink=jump.crouch*.125f+work*toil.sink+.053f*braceWeight*(1-Mathf.Clamp01(bodyPace));
                bool land=place==Place.Ranch && !jump.airborne && jump.height<.08f;
                human.Stand(land?(x,z)=>Country.Ground(x,z):null,Country.Ground(pos.x,pos.z),sink);
            }
            var facing=Quaternion.Inverse(player.rotation);
            human.Lean(Quaternion.Slerp(Quaternion.identity,skeleton.chest.rotation*facing,spine)*Quaternion.AngleAxis(-sidestep,Vector3.up));
            // Into a start, and back on the heels in a stop.
            if(!riding) human.Lean(Quaternion.AngleAxis(brakeLean*(1-spine),player.right));

            human.Look(Quaternion.AngleAxis(-pitched*Smooth(aimed)*.6f,player.right)*-player.forward,.72f);
            human.Face(Blinking(Time.time)?1:0,0,0);
            human.Cover(cowboy.part[Brim]);
            Vector3 ahead=-player.forward,shift=(human.shoulder[0].position+human.shoulder[1].position-arms[0].position-arms[1].position)*.5f;
            if(gunShown)
            {
                float up=Mathf.Max(raise,Mathf.Max(load,1-ready)); if(riding) up=1;
                // The grip slants, so the fist sits back from the line of the barrel.
                var slant=Quaternion.Euler(-GripSlant,0,0); var fist=held.rotation*slant;
                human.Grip(0,skeleton.hand[0].position,fist*Vector3.up,fist*Vector3.back,-player.right*.6f-Vector3.up,up,1);
                held.rotation=Quaternion.LookRotation(-human.Along(0),human.Across(0))*Quaternion.Inverse(slant); held.position=human.Palm(0)-held.rotation*On(Sidearm.Hold);
                float help=riding?1:Mathf.Max(braceWeight*raise,load);
                human.Grip(1,skeleton.hand[1].position,riding?Vector3.up:held.up,riding?ahead:-held.forward+player.right*-.5f,player.right*.6f-Vector3.up,help,help*.8f);
            }
            else if(riding) for(int k=0;k<2;k++) human.Grip(k,skeleton.hand[k].position,Vector3.up,ahead,player.right*(k==0?-.7f:.7f)-Vector3.up,1,.9f);
            else if(longTool)
            {
                held.position+=shift*(1-work);
                // Neither hand lets go. A stroke that would go past the end of an arm is brought in by what is missing.
                for(int i=0;i<3;i++)
                {
                    var near=held.position; var far=held.TransformPoint(new Vector3(0,0,-hold)); var shaft=-held.forward;
                    human.Grip(0,near,shaft,ahead*.8f-Vector3.up*.6f,-player.right*.8f-Vector3.up*.7f-ahead*.4f,1,i==0?1:0);
                    human.Grip(1,far,shaft,ahead*.8f+Vector3.up*.25f,player.right*.6f-Vector3.up,1,i==0?1:0);
                    var short_=far-human.Palm(1); gripMiss=new(Vector3.Distance(human.Palm(0),near),short_.magnitude); if(short_.magnitude<.004f) break; held.position-=short_*1.04f;
                }
            }
            else if(carrying && equipment.enabled)
            {
                var near=skeleton.hand[0].position; if(carried==Tool.Rod) near+=(player.right*.15f-ahead*.10f+Vector3.up*.03f)*work;
                human.Grip(0,near,-held.forward,ahead*.4f-Vector3.up,-player.right*.5f-Vector3.up,work,1);
                held.position=human.Palm(0);
                for(int i=0;i<4 && carried==Tool.Rod && work>.5f;i++)
                {
                    var far=held.TransformPoint(new Vector3(0,0,-toil.apart)); human.Grip(1,far,-held.forward,ahead*.8f+Vector3.up*.3f,player.right*.6f-Vector3.up,i==0?Mathf.InverseLerp(.5f,1,work):1,i==0?1:0);
                    var miss=far-human.Palm(1); if(miss.magnitude<.006f || work<1) break; near-=miss; human.Grip(0,near,-held.forward,ahead*.4f-Vector3.up,-player.right*.5f-Vector3.up,1,0); held.position=human.Palm(0);
                }
            }
            if(riding) mount.Reins(elbows,gunShown,human);
        }
    }
}
