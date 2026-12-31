using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DryCreek
{
    // A real person's body, moved by recordings of real people. The game still decides where the rancher is and where the
    // hands need to be. This plays the walk or run that suits the speed, then bends the arms and legs onto their marks.
    sealed class Human : IDisposable
    {
        public readonly Transform root,hips,head,chest;
        public readonly Transform[] foot=new Transform[2],hand=new Transform[2],shoulder=new Transform[2];
        readonly Transform[] spine,thigh=new Transform[2],shin=new Transform[2],upper=new Transform[2],fore=new Transform[2];
        readonly Transform[][] fingers=new Transform[2][];
        readonly Vector3[] palm=new Vector3[2],along=new Vector3[2],across=new Vector3[2],inward=new Vector3[2];
        readonly Quaternion[] standing=new Quaternion[2];
        readonly Vector3 gaze;
        readonly Performer cast;
        readonly PlayableGraph graph;
        readonly AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable[] clips;
        float pace,phase,clock;
        readonly Material[] hair;
        readonly Material cloth,strap,shaft,kerchief;
        public readonly Renderer[] skin;
        public Transform Holster=>cast.holster;
        public Transform Crown=>cast.crown;
        public float Phase=>phase;
        public bool Bound=>graph.IsValid() && cast.animator.isHuman && hips;

        public static Human Create(Transform actor,float scale)
        {
            var prefab=Resources.Load<Performer>("People/Rancher");
            return prefab?new Human(UnityEngine.Object.Instantiate(prefab),actor,scale):null;
        }
        Human(Performer cast,Transform actor,float scale)
        {
            this.cast=cast; root=cast.transform; root.SetParent(actor,false); root.localRotation=Quaternion.Euler(0,180,0); root.localScale=Vector3.one*scale;
            var a=cast.animator; a.applyRootMotion=false; a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            Transform B(HumanBodyBones b)=>a.GetBoneTransform(b);
            hips=B(HumanBodyBones.Hips); head=B(HumanBodyBones.Head); chest=B(HumanBodyBones.UpperChest)??B(HumanBodyBones.Chest);
            spine=Array.FindAll(new[]{B(HumanBodyBones.Spine),B(HumanBodyBones.Chest),B(HumanBodyBones.UpperChest)},t=>t);
            gaze=head.InverseTransformDirection(root.forward);
            for(int k=0;k<2;k++)
            {
                bool r=k==0;
                thigh[k]=B(r?HumanBodyBones.RightUpperLeg:HumanBodyBones.LeftUpperLeg); shin[k]=B(r?HumanBodyBones.RightLowerLeg:HumanBodyBones.LeftLowerLeg); foot[k]=B(r?HumanBodyBones.RightFoot:HumanBodyBones.LeftFoot);
                shoulder[k]=B(r?HumanBodyBones.RightShoulder:HumanBodyBones.LeftShoulder); upper[k]=B(r?HumanBodyBones.RightUpperArm:HumanBodyBones.LeftUpperArm); fore[k]=B(r?HumanBodyBones.RightLowerArm:HumanBodyBones.LeftLowerArm); hand[k]=B(r?HumanBodyBones.RightHand:HumanBodyBones.LeftHand);
                standing[k]=Quaternion.Inverse(root.rotation)*foot[k].rotation;
                int first=(int)(r?HumanBodyBones.RightIndexProximal:HumanBodyBones.LeftIndexProximal); fingers[k]=new Transform[12];
                for(int i=0;i<12;i++) fingers[k][i]=B((HumanBodyBones)(first+i));
                // How this hand holds things: along the fingers, across the knuckles to the thumb, and into the palm.
                Vector3 In(Vector3 v)=>hand[k].InverseTransformPoint(v);
                Vector3 index=In(fingers[k][0].position),middle=In(fingers[k][3].position),little=In(fingers[k][9].position),tip=In(fingers[k][5].position);
                along[k]=middle.normalized; across[k]=Vector3.ProjectOnPlane(index-little,along[k]).normalized;
                var side=Vector3.Cross(along[k],across[k]); inward[k]=Vector3.Dot(tip-middle,side)>=0?side:-side;
                palm[k]=middle*.86f+inward[k]*(.030f/root.lossyScale.x);
            }
            Material Own(Renderer r) { var all=r.sharedMaterials; for(int i=0;i<all.Length;i++) all[i]=new Material(all[i]){hideFlags=HideFlags.DontSave}; r.sharedMaterials=all; return all[0]; }
            cloth=Own(cast.body); strap=Own(cast.belt); shaft=Own(cast.boots); kerchief=Own(cast.scarf); hair=new[]{cast.body.sharedMaterials[1],cast.body.sharedMaterials[2]}; skin=new Renderer[]{cast.body,cast.belt,cast.boots,cast.scarf};
            graph=PlayableGraph.Create("Rancher recordings"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer=AnimationMixerPlayable.Create(graph,cast.gaits.Length+1); clips=new AnimationClipPlayable[cast.gaits.Length+1];
            for(int i=0;i<clips.Length;i++)
            {
                clips[i]=AnimationClipPlayable.Create(graph,i==0?cast.idle:cast.gaits[i-1].clip); clips[i].SetApplyFootIK(true); clips[i].SetSpeed(0);
                mixer.ConnectInput(i,clips[i],0,i==0?1:0);
            }
            AnimationPlayableOutput.Create(graph,"Body",a).SetSourcePlayable(mixer); graph.Play();
        }

        // Dyes the cloth to match what is worn. Somebody without a shirt is in red flannels.
        public void Dress(Tool[] worn)
        {
            const int flannels=0xb4513f; Garment At(Worn slot)=>Garment.Of(worn[(int)slot]);
            Color Dye(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            Garment vest=At(Worn.Vest),boots=At(Worn.Boots),belt=At(Worn.Belt),scarf=At(Worn.Scarf); var shirt=Dye(At(Worn.Shirt)?.color??flannels); bool coat=vest!=null && vest.wear is Wear.Sack or Wear.Frock;
            cloth.SetColor("_Shirt",shirt); cloth.SetColor("_Sleeve",coat?Dye(vest.color):shirt); cloth.SetColor("_Vest",vest!=null?Dye(vest.color):shirt); cloth.SetColor("_Trousers",Dye(At(Worn.Trousers)?.color??flannels)); cloth.SetColor("_Boots",Dye(boots?.color??0xc9a184));
            cast.body.sharedMesh=boots!=null?cast.tucked:cast.plain; cast.belt.enabled=belt!=null; cast.boots.enabled=boots!=null; cast.scarf.enabled=scarf!=null;
            strap.SetColor("_Vest",Dye(belt?.color??0)); shaft.SetColor("_Vest",Dye(boots?.color??0)); kerchief.SetColor("_Vest",Dye(scarf?.color??0));
        }

        // Plays the recordings on either side of this speed, in step with each other, as far along as the ground covered.
        public void Travel(float speed,float covered,float dt)
        {
            pace=dt<=0?speed:Mathf.Lerp(pace,speed,1-Mathf.Exp(-dt*(speed>pace?9:11))); if(speed<=0 && pace<.05f) pace=0;
            clock+=dt; var g=cast.gaits; int high=0; while(high<g.Length-1 && g[high].speed<pace) high++;
            float low=high==0?0:g[high-1].speed,w=Mathf.Clamp01((pace-low)/(g[high].speed-low));
            float stride=high==0?g[0].stride:Mathf.Lerp(g[high-1].stride,g[high].stride,w); if(pace>g[^1].speed) stride=g[^1].stride*Mathf.Lerp(1,pace/g[^1].speed,.15f);
            if(pace<.06f && speed>0) phase=.12f;
            phase=Mathf.Repeat(phase+covered/stride,1);
            for(int i=0;i<clips.Length;i++) mixer.SetInputWeight(i,0);
            mixer.SetInputWeight(high,1-w); mixer.SetInputWeight(high+1,w);
            clips[0].SetTime(Mathf.Repeat(clock,cast.idle.length));
            for(int i=0;i<g.Length;i++) clips[i+1].SetTime(Mathf.Repeat(phase+g[i].lead,1)*g[i].clip.length);
            graph.Evaluate(0);
        }

        // Turn the upper body, a third at each joint of the back.
        public void Lean(Quaternion turn)
        {
            var part=Quaternion.Slerp(Quaternion.identity,turn,1f/spine.Length);
            foreach(var t in spine) t.rotation=part*t.rotation;
        }
        // Point a limb the way another one points.
        static void Match(Transform bone,Transform end,Vector3 way,float w)
        {
            if(w<=0) return;
            var turn=Quaternion.FromToRotation(end.position-bone.position,way); bone.rotation=Quaternion.Slerp(Quaternion.identity,turn,w)*bone.rotation;
        }
        // Foot in a stirrup, with the knee out over the saddle.
        public void Stirrup(int k,Vector3 ankle,Vector3 knee,Quaternion sole)
        {
            Reach(thigh[k],shin[k],foot[k],ankle,knee-thigh[k].position,1); foot[k].rotation=sole*root.rotation*standing[k];
        }
        // Eyes ahead: people watch where they are going, not their boots.
        public void Look(Vector3 way,float w)=>head.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(head.TransformDirection(gaze),way),w)*head.rotation;
        public void Leg(int k,Vector3 thighWay,Vector3 shinWay,Quaternion sole,float w)
        {
            Match(thigh[k],shin[k],thighWay,w); Match(shin[k],foot[k],shinWay,w); foot[k].rotation=Quaternion.Slerp(Quaternion.identity,sole,w)*foot[k].rotation;
        }
        // Two bones to a point, keeping the joint on the side it is already bent to, or on the side of the hint.
        static void Reach(Transform a,Transform b,Transform c,Vector3 goal,Vector3? hint,float w)
        {
            if(w<=0) return;
            Vector3 from=a.position,to=Vector3.Lerp(c.position,goal,w)-from; float one=Vector3.Distance(from,b.position),two=Vector3.Distance(b.position,c.position),d=Mathf.Clamp(to.magnitude,Mathf.Abs(one-two)+.01f,one+two-.002f);
            var way=to.normalized; var bent=Vector3.ProjectOnPlane(b.position-from,way); if(hint.HasValue) bent=Vector3.Slerp(bent.normalized,Vector3.ProjectOnPlane(hint.Value,way).normalized,w);
            float x=(one*one-two*two+d*d)/(2*d); var knee=way*x+bent.normalized*Mathf.Sqrt(Mathf.Max(0,one*one-x*x));
            a.rotation=Quaternion.FromToRotation(b.position-from,knee)*a.rotation; b.rotation=Quaternion.FromToRotation(c.position-b.position,from+way*d-b.position)*b.rotation;
        }
        // Closes a hand around a handle that runs toward the thumb, and brings it to a point.
        public void Grip(int k,Vector3 at,Vector3 handle,Vector3 reach,Vector3 elbow,float w,float close)
        {
            if(w>0)
            {
                var finger=Vector3.ProjectOnPlane(reach,handle).normalized;
                var turn=Quaternion.LookRotation(finger,handle)*Quaternion.Inverse(Quaternion.LookRotation(along[k],across[k]));
                Reach(upper[k],fore[k],hand[k],at-turn*(palm[k]*root.lossyScale.x),elbow,w);
                hand[k].rotation=Quaternion.Slerp(hand[k].rotation,turn,w);
            }
            Close(k,close);
        }
        public void Close(int k,float close)
        {
            if(close<=0) return;
            var axis=hand[k].TransformDirection(Vector3.Cross(along[k],inward[k]));
            for(int i=0;i<12;i++) { var t=fingers[k][i]; if(t) t.rotation=Quaternion.AngleAxis(close*(i%3==0?52:i%3==1?62:38),axis)*t.rotation; }
        }
        // Hair goes under a hat instead of through it.
        public void Cover(Transform hat)
        {
            var plane=new Vector4(0,0,0,0);
            if(hat.gameObject.activeSelf) { Vector3 up=hat.up,at=hat.TransformPoint(new Vector3(0,Figures.HatBand,0))+up*.018f; plane=new(up.x,up.y,up.z,-Vector3.Dot(up,at)); }
            foreach(var m in hair) m.SetVector("_Brim",plane);
        }
        public bool Shown { get=>root.gameObject.activeSelf; set=>root.gameObject.SetActive(value); }
        public Vector3 Along(int k)=>hand[k].TransformDirection(along[k]);
        public Vector3 Across(int k)=>hand[k].TransformDirection(across[k]);
        public Vector3 Palm(int k)=>hand[k].TransformPoint(palm[k]);
        // Follow the lie of the land: each foot goes up or down with the ground under it, and the hips follow the lower one.
        public void Stand(Func<float,float,float> ground,float level,float sink)
        {
            if(ground==null && sink<=0) return;
            Span<float> up=stackalloc float[2]; for(int k=0;k<2;k++) { var p=foot[k].position; up[k]=ground==null?0:Mathf.Clamp(ground(p.x,p.z)-level,-.16f,.20f); }
            var at0=foot[0].position; var at1=foot[1].position; var r0=foot[0].rotation; var r1=foot[1].rotation;
            hips.position+=Vector3.up*(Mathf.Min(0,Mathf.Min(up[0],up[1]))-sink);
            Reach(thigh[0],shin[0],foot[0],at0+Vector3.up*up[0],null,1); Reach(thigh[1],shin[1],foot[1],at1+Vector3.up*up[1],null,1); foot[0].rotation=r0; foot[1].rotation=r1;
        }
        public void Dispose()
        {
            if(graph.IsValid()) graph.Destroy();
            foreach(var r in skin) if(r) foreach(var m in r.sharedMaterials) if(m) { if(Application.isPlaying) UnityEngine.Object.Destroy(m); else UnityEngine.Object.DestroyImmediate(m); }
        }
    }
}
