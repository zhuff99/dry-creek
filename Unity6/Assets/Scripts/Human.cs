using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DryCreek
{
    // A real person's body, moved by recordings of real people. The game still decides where the rancher is and where the
    // hands need to be. This plays the walk or run that suits the speed, then bends the arms and legs onto their marks.
    sealed partial class Human : IDisposable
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
        float pace,phase,clock,settle; readonly Performer.Act[] acts; readonly float[] doing,since; int act=-1;
        readonly Material[] hair;
        readonly Material cloth,strap,shaft,kerchief;
        public readonly Renderer[] skin;
        public Transform Holster=>cast.holster;
        public Transform Crown=>cast.crown;
        public Vector3 Skull=>cast.skull;
        public float Phase=>phase;
        public bool Bound=>graph.IsValid() && cast.animator.isHuman && hips;

        public static Human Create(Transform actor,float scale) => Create(Resources.Load<Performer>("People/Rancher"),actor,scale);
        public static Human Create(Performer prefab,Transform actor,float scale) => prefab?new Human(UnityEngine.Object.Instantiate(prefab),actor,scale):null;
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
            foreach(var t in root.GetComponentsInChildren<Transform>()) for(int i=0;i<featureNames.Length;i++) if(t.name.EndsWith(featureNames[i])) { feature[i]=t; rested[i]=t.localPosition; turned[i]=t.localRotation; }
            Material Own(Renderer r) { if(!r) return null; var all=r.sharedMaterials; for(int i=0;i<all.Length;i++) all[i]=new Material(all[i]){hideFlags=HideFlags.DontSave}; r.sharedMaterials=all; return all[0]; }
            cloth=Own(cast.body); strap=Own(cast.belt); shaft=Own(cast.boots); kerchief=Own(cast.scarf); hair=cast.body.sharedMaterials; skin=Array.FindAll(new Renderer[]{cast.body,cast.belt,cast.boots,cast.scarf},r=>r);
            graph=PlayableGraph.Create("Rancher recordings"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            acts=cast.acts??new Performer.Act[0]; doing=new float[acts.Length]; since=new float[acts.Length]; int own=cast.gaits.Length+1; mixer=AnimationMixerPlayable.Create(graph,own+acts.Length); clips=new AnimationClipPlayable[own+acts.Length];
            for(int i=0;i<clips.Length;i++)
            {
                clips[i]=AnimationClipPlayable.Create(graph,i==0?cast.idle:i<own?cast.gaits[i-1].clip:acts[i-own].clip); clips[i].SetApplyFootIK(true); clips[i].SetSpeed(0);
                mixer.ConnectInput(i,clips[i],0,i==0?1:0);
            }
            AnimationPlayableOutput.Create(graph,"Body",a).SetSourcePlayable(mixer); graph.Play();
        }

        // Another colour over clothes that came with one of their own.
        public void Tint(int color)
        {
            var dye=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
            foreach(var r in new Renderer[]{cast.body,cast.belt}) if(r) r.sharedMaterials=Array.ConvertAll(r.sharedMaterials,m=>{ if(m.GetFloat("_Fabric")<.5f && m.GetFloat("_Gear")<.5f) return m; var n=new Material(m){hideFlags=HideFlags.DontSave}; if(n.GetFloat("_Gear")<.5f) n.SetFloat("_Fabric",2); n.SetColor("_Wear",dye); return n; });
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
            // Stride was measured on the unscaled import. The drawn body is smaller, so the cycle has to shorten with it.
            float size=Mathf.Max(.01f,root.lossyScale.y);
            if(dt<=0) { pace=speed; settle=0; }
            else if(speed>.04f)
            {
                settle=0; pace=Mathf.Lerp(pace,speed,1-Mathf.Exp(-dt*(speed>pace?26:22)));
            }
            else
            {
                // The capsule has stopped. Keep the stride turning while the gait blends out, instead of freezing a mid-step pose.
                if(settle<=0 && pace>.08f) settle=pace;
                settle=Mathf.MoveTowards(settle,0,dt*Mathf.Max(18f,settle*9f)); pace=settle;
            }
            if(speed<=0 && pace<.05f) { pace=0; settle=0; }
            clock+=dt; var g=cast.gaits; int high=0; while(high<g.Length-1 && g[high].speed<pace) high++;
            float low=high==0?0:g[high-1].speed,w=Mathf.Clamp01((pace-low)/(g[high].speed-low));
            // Keep the recorded stride. Past the fastest clip the cycle simply turns faster, which is what keeps the feet with the capsule.
            float stride=(high==0?g[0].stride:Mathf.Lerp(g[high-1].stride,g[high].stride,w))*size;
            if(pace>g[^1].speed) stride=g[^1].stride*size;
            float step=covered; if(speed<=.04f && settle>0 && dt>0) step=settle*dt;
            if(stride>1e-4f) phase=Mathf.Repeat(phase+step/stride,1);
            for(int i=0;i<clips.Length;i++) mixer.SetInputWeight(i,0);
            float busy=0; for(int i=0;i<acts.Length;i++) { doing[i]=dt<=0?(i==act?1:0):Mathf.MoveTowards(doing[i],i==act?1:0,dt*2.8f); since[i]+=dt; busy+=doing[i]; }
            float free=1-Mathf.Clamp01(busy); mixer.SetInputWeight(high,(1-w)*free); mixer.SetInputWeight(high+1,w*free);
            for(int i=0;i<acts.Length;i++) if(doing[i]>0) { int k=g.Length+1+i; float s=Mathf.Clamp01(doing[i]); mixer.SetInputWeight(k,s*s*(3-2*s)/Mathf.Max(1,busy)); clips[k].SetTime(Mathf.Repeat(since[i],acts[i].clip.length)); }
            clips[0].SetTime(Mathf.Repeat(clock,cast.idle.length));
            for(int i=0;i<g.Length;i++) clips[i+1].SetTime(Mathf.Repeat(phase+g[i].lead,1)*g[i].clip.length);
            graph.Evaluate(0);
        }

        // A running man carries his forearms up and drives his elbows back. The recordings were made by people jogging with loose arms.
        public void Pump(float w)
        {
            if(w<=0) return; var side=root.right;
            for(int k=0;k<2;k++)
            {
                Vector3 up=fore[k].position-upper[k].position,low=hand[k].position-fore[k].position; float bent=Vector3.Angle(up,low),swing=Mathf.Asin(Mathf.Clamp(Vector3.Dot(up.normalized,root.forward),-1,1))*Mathf.Rad2Deg;
                // The elbow opens a little as it goes back and closes as it comes through.
                float want=Mathf.Max(bent,Mathf.Clamp(94+swing*.35f,80,112)); var hinge=Vector3.Cross(up,low); hinge=Vector3.Slerp(hinge.sqrMagnitude<.0004f?-side:hinge.normalized,-side,.45f);
                fore[k].rotation=Quaternion.AngleAxis((want-bent)*w,hinge)*fore[k].rotation;
                upper[k].rotation=Quaternion.AngleAxis(10*w,side)*upper[k].rotation;
            }
        }

        // Something other than walking or standing about, by its name. Nothing goes back to that.
        public void Do(string name,float from=0)
        {
            int next=name==null?-1:Array.FindIndex(acts,a=>a.name==name); if(next==act) return;
            act=next; if(act>=0 && doing[act]<=0) since[act]=from;
        }
        public bool Doing(string name) => act>=0 && acts[act].name==name;

        // The bones of the face: lids, jaw, lower lip and brows.
        static readonly string[] featureNames={"LEyeBlinkTop","REyeBlinkTop","LEyeBlinkBottom","REyeBlinkBottom","MJaw","LInnerEyebrow","RInnerEyebrow","LEye","REye"};
        readonly Transform[] feature=new Transform[9]; readonly Vector3[] rested=new Vector3[9]; readonly Quaternion[] turned=new Quaternion[9];
        // The other working recording of the men has their hands up at their faces.
        public bool Gentle => acts.Length>0 && acts[0].clip.name[0]=='f';
        public bool HasFace => feature[0] && feature[4];
        // Shut runs from 0 to 1, as do the open mouth and the raised brows.
        public void Face(float shut,float mouth,float brows)
        {
            for(int i=0;i<7;i++) if(feature[i]) { feature[i].localPosition=rested[i]; feature[i].localRotation=turned[i]; }
            var right=root.right; float size=root.lossyScale.x;
            if(shut>0) for(int i=0;i<4;i++) if(feature[i] && feature[7+i%2]) feature[i].RotateAround(feature[7+i%2].position,right,(i<2?LidTop:-LidLow)*shut);
            if(mouth>0 && feature[4]) feature[4].RotateAround(feature[4].position,right,JawDrop*mouth);
            if(brows>0) for(int i=5;i<7;i++) if(feature[i]) feature[i].position+=root.up*(.004f*brows*size);
        }
        internal static float LidTop=34,LidLow=8,JawDrop=9;
        // What is worn over the clothes comes off for bed, and boots would only tent the quilt.
        bool undressed;
        public void Undress(bool off) { if(undressed==off) return; undressed=off; if(cast.belt) cast.belt.enabled=!off; for(int k=0;k<2;k++) foot[k].localScale=Vector3.one*(off?.3f:1); }
        // Brings a hand to a point without closing it.
        public void Hand(int k,Vector3 at,Vector3 elbow,float w) => Reach(upper[k],fore[k],hand[k],at,elbow,w);
        // Hips on a seat and boots on the floor.
        public void Sit(Vector3 seat,float floor)
        {
            Vector3 a=foot[0].position,b=foot[1].position,shift=seat-hips.position; shift.y=0; var r0=foot[0].rotation; var r1=foot[1].rotation; float ankle=.098f*root.lossyScale.x;
            hips.position=seat; a+=shift; b+=shift; a.y=b.y=floor+ankle; Reach(thigh[0],shin[0],foot[0],a,null,1); Reach(thigh[1],shin[1],foot[1],b,null,1); foot[0].rotation=r0; foot[1].rotation=r1;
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
            if(hat.gameObject.activeSelf) { Vector3 up=hat.up,at=hat.TransformPoint(new Vector3(0,Figures.HatBand,0))+up*.001f; plane=new(up.x,up.y,up.z,-Vector3.Dot(up,at)); }
            foreach(var m in hair) m.SetVector("_Brim",plane);
        }
        public bool Shown { get=>root.gameObject.activeSelf; set=>root.gameObject.SetActive(value); }
        public Vector3 Along(int k)=>hand[k].TransformDirection(along[k]);
        public Vector3 Across(int k)=>hand[k].TransformDirection(across[k]);
        public Vector3 Palm(int k)=>hand[k].TransformPoint(palm[k]);
        // Follow the lie of the land: a planted foot moves only when its own ground differs, and a swing foot is never locked down.
        public void Stand(Func<float,float,float> ground,float level,float sink)
        {
            if(ground==null && sink<=0) return;
            const float flat=.012f,plant=.145f;
            Span<Vector3> at=stackalloc Vector3[2]; Span<Quaternion> turn=stackalloc Quaternion[2];
            Span<float> lift=stackalloc float[2]; Span<bool> planted=stackalloc bool[2];
            float drop=0; bool any=sink>0;
            for(int k=0;k<2;k++)
            {
                at[k]=foot[k].position; turn[k]=foot[k].rotation; lift[k]=0; planted[k]=true;
                if(ground==null) continue;
                float g=ground(at[k].x,at[k].z),hover=at[k].y-g;
                planted[k]=hover<=plant;
                if(!planted[k]) { if(hover<flat) { lift[k]=flat-hover; any=true; } continue; }
                if(Mathf.Abs(g-level)>flat) { lift[k]=Mathf.Clamp(g-level,-.16f,.20f); any=true; drop=Mathf.Min(drop,lift[k]); }
                else if(hover<flat) { lift[k]=flat-hover; any=true; }
            }
            if(!any) return;
            hips.position+=Vector3.up*(drop-sink);
            for(int k=0;k<2;k++)
            {
                // Sink keeps a planted foot where the recording put it. A swing foot stays on the clip unless it would pass through the ground.
                if(planted[k] && (sink>0 || Mathf.Abs(lift[k])>0)) Reach(thigh[k],shin[k],foot[k],at[k]+Vector3.up*lift[k],null,1);
                else if(!planted[k] && lift[k]>0) Reach(thigh[k],shin[k],foot[k],at[k]+Vector3.up*lift[k],null,1);
                else continue;
                foot[k].rotation=turn[k];
            }
        }
        public void Dispose()
        {
            if(graph.IsValid()) graph.Destroy();
            foreach(var r in skin) if(r) foreach(var m in r.sharedMaterials) if(m) { if(Application.isPlaying) UnityEngine.Object.Destroy(m); else UnityEngine.Object.DestroyImmediate(m); }
        }
    }
}
