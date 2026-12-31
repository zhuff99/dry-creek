using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DryCreek
{
    // The animated model lives below the game actor. Clips cannot move the
    // collision capsule or change the heading used for interaction and shooting.
    sealed class Biped : IDisposable
    {
        public readonly Transform pelvis,spine,chest;
        public readonly Transform[] hand=new Transform[2];
        readonly Transform root;
        readonly Transform[] thigh,shin,boot,goal=new Transform[2];
        readonly Vector3[] target=new Vector3[2];
        readonly Quaternion[] sole=new Quaternion[2];
        readonly Skin[] skins=new Skin[3];
        readonly PlayableGraph graph;
        readonly AnimationMixerPlayable gait,action;
        readonly AnimationLayerMixerPlayable layers;
        readonly AnimationClipPlayable[] clips;
        readonly float[] duration;
        readonly AvatarMask upper;
        readonly Animator animator;
        static readonly string[] names={"Idle","Walk","Jog","Sprint","Strafe","Aim","Fire","Reload","Flinch"};
        public static Vector3 HeadSize(Look k)=>new(Figures.HeadWidth(k),Figures.HeadHeight(k),Figures.HeadWidth(k)*1.12f);
        static Transform Joint(string name,Transform parent,float y=0)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=Vector3.up*y;
            return t;
        }

        // Bind once in the neutral pose. The source filter remains the slot
        // the wardrobe changes. New shirts use the original rest matrices,
        // even if the player is mid-stride when they change.
        sealed class Skin
        {
            readonly MeshFilter slot;
            readonly SkinnedMeshRenderer renderer;
            readonly Matrix4x4[] bind;
            readonly bool torso;
            public Skin(Transform part,Transform a,Transform b,Transform c,bool torso)
            {
                this.torso=torso;
                slot=part.GetComponent<MeshFilter>();
                var original=part.GetComponent<MeshRenderer>();
                original.enabled=false;
                renderer=Joint("Skin",part).gameObject.AddComponent<SkinnedMeshRenderer>();
                renderer.sharedMaterial=original.sharedMaterial;
                renderer.bones=new[]{a,b,c}; renderer.rootBone=a;
                renderer.quality=SkinQuality.Bone4;
                bind=Array.ConvertAll(renderer.bones,t=>t.worldToLocalMatrix*part.localToWorldMatrix);
                Refresh();
                renderer.localBounds=new Bounds(Vector3.zero,Vector3.one*(torso?2.6f:1.6f));
            }
            public bool Bound=>renderer.sharedMesh && renderer.sharedMesh.bindposeCount==3;
            public void Refresh()
            {
                var mesh=slot.sharedMesh;
                if(mesh==renderer.sharedMesh) return;
                if(mesh.bindposeCount==0)
                {
                    var vertices=mesh.vertices; var weights=new BoneWeight[vertices.Length];
                    for(int i=0;i<weights.Length;i++)
                    {
                        float y=vertices[i].y;
                        float a=torso?Mathf.InverseLerp(1.07f,.87f,y):.43f*Mathf.InverseLerp(-.079f,.033f,y);
                        float c=torso?Mathf.InverseLerp(1.05f,1.25f,y):Mathf.InverseLerp(-.20f,-.273f,y);
                        a=Mathf.SmoothStep(0,1,a); c=Mathf.SmoothStep(0,1,c);
                        weights[i]=new BoneWeight{boneIndex0=1,weight0=1-a-c,boneIndex1=0,weight1=a,boneIndex2=2,weight2=c};
                    }
                    mesh.bindposes=bind; mesh.boneWeights=weights;
                }
                renderer.sharedMesh=mesh;
            }
        }

        public Biped(Transform actor,Transform body,Transform head,Transform[] arms,Transform[] elbows,
            Transform[] legs,Transform[] knees,Transform[] boots,bool combat)
        {
            root=Joint("Skeleton",actor); thigh=legs; shin=knees; boot=boots;
            pelvis=Joint("Pelvis",root,Figures.Waist); spine=Joint("Spine",pelvis,.105f);
            chest=Joint("Chest",spine,.20f);
            body.SetParent(pelvis,true);
            head.SetParent(chest,true); head.name="Head";
            skins[0]=new Skin(body,pelvis,spine,chest,true);
            for(int k=0;k<2;k++)
            {
                string side=k==0?".R":".L";
                arms[k].SetParent(chest,true); arms[k].name="UpperArm"+side; elbows[k].name="Forearm"+side;
                hand[k]=Joint("Hand"+side,elbows[k],-Figures.GripY);
                skins[k+1]=new Skin(elbows[k],arms[k],elbows[k],hand[k],false);
                legs[k].SetParent(pelvis,true); legs[k].name="Thigh"+side;
                knees[k].name="Shin"+side; boots[k].name="Foot"+side;
                goal[k]=Joint("AnkleGoal"+side,root,.11f);
            }
            animator=root.gameObject.AddComponent<Animator>();
            animator.applyRootMotion=false; animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            graph=PlayableGraph.Create(actor.name+" motion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            gait=AnimationMixerPlayable.Create(graph,5);
            var output=AnimationPlayableOutput.Create(graph,"Pose",animator);
            if(combat)
            {
                layers=AnimationLayerMixerPlayable.Create(graph,2);
                action=AnimationMixerPlayable.Create(graph,4);
                layers.ConnectInput(0,gait,0,1);
                layers.ConnectInput(1,action,0,0);
                upper=new AvatarMask { hideFlags=HideFlags.DontSave,transformCount=8 };
                const string path="Pelvis/Spine/Chest";
                void Bone(int i,string key) { upper.SetTransformPath(i,key); upper.SetTransformActive(i,true); }
                Bone(0,path); Bone(1,path+"/Head");
                for(int k=0;k<2;k++)
                {
                    string side=k==0?".R":".L",arm=path+"/UpperArm"+side,elbow=arm+"/Forearm"+side;
                    Bone(2+3*k,arm); Bone(3+3*k,elbow); Bone(4+3*k,elbow+"/Hand"+side);
                }
                layers.SetLayerMaskFromAvatarMask(1,upper);
                output.SetSourcePlayable(layers);
            }
            else output.SetSourcePlayable(gait);
            clips=new AnimationClipPlayable[combat?names.Length:5]; duration=new float[clips.Length];
            for(int i=0;i<clips.Length;i++)
            {
                var source=Resources.Load<AnimationClip>("Motion/"+names[i]);
                if(!source) throw new InvalidOperationException("Missing motion "+names[i]);
                duration[i]=source.length;
                clips[i]=AnimationClipPlayable.Create(graph,source);
                clips[i].SetSpeed(0);
                if(i<5) gait.ConnectInput(i,clips[i],0,i==0?1:0);
                else action.ConnectInput(i-5,clips[i],0,i==5?1:0);
            }
            graph.Play();
        }

        public void Refresh() { foreach(var skin in skins) skin.Refresh(); }
        public bool Bound => graph.IsValid() && animator.isInitialized && skins[0].Bound && skins[1].Bound && skins[2].Bound &&
            Mathf.Abs(goal[0].localPosition.x)>.05f && Mathf.Abs(goal[1].localPosition.x)>.05f;
        public float ChestWeight=>layers.GetInputWeight(1);
        public float RecoilWeight=>action.GetInputWeight(1);
        public float LoadWeight=>action.GetInputWeight(2);
        public float HurtWeight=>action.GetInputWeight(3);

        // The aim track plays forwards or backwards with the hand. When the
        // revolver is raised the feet keep playing the same underlying gait.
        public void Combat(float aim,float shot,float load,float insert,float hurt)
        {
            float hit=Mathf.Clamp01(Mathf.Min(hurt/.046f,(duration[8]-hurt)/.18f));
            float fire=shot<duration[6]?Mathf.Clamp01((duration[6]-shot)/.07f)*aim:0;
            float weight=Mathf.Max(aim,load,hit);
            layers.SetInputWeight(1,weight);
            clips[5].SetTime(duration[5]*aim);
            clips[6].SetTime(Mathf.Min(shot,duration[6]));
            clips[7].SetTime(duration[7]*insert);
            clips[8].SetTime(Mathf.Min(hurt,duration[8]));
            float h=weight>0?hit/weight:0;
            float l=(1-h)*(weight>0?load/weight:0);
            float f=(1-h-l)*fire;
            action.SetInputWeight(0,Mathf.Max(0,1-h-l-f));
            action.SetInputWeight(1,f); action.SetInputWeight(2,l); action.SetInputWeight(3,h);
        }

        public void Sample(float clock,float phase,float walk,float jog,float run,float strafe)
        {
            float forward=walk*(1-strafe);
            gait.SetInputWeight(0,1-walk); gait.SetInputWeight(1,forward*(1-jog));
            gait.SetInputWeight(2,forward*jog*(1-run)); gait.SetInputWeight(3,forward*jog*run);
            gait.SetInputWeight(4,walk*strafe);
            clips[0].SetTime(Mathf.Repeat(clock,duration[0]));
            for(int i=1;i<5;i++) clips[i].SetTime(phase*duration[i]);
            graph.Evaluate(0);
        }

        // A foot target is animated in rig space. Redirect it along travel,
        // then resolve a common pelvis height before solving either leg.
        // The joints never stretch, even during a fast reversal on a slope.
        public void Feet(Vector3 travel,float strideScale,float stance,float turn,float step,
            float air,bool terrain,float play=0)
        {
            const float leg=Figures.Upper+Figures.Lower;
            float lower=0;
            for(int k=0;k<2;k++)
            {
                int s=k*2-1;
                Vector3 p=goal[k].localPosition;
                float advance=-p.z*strideScale;
                p.z=advance*travel.z+s*.096f*stance;
                float sideways=Mathf.Abs(travel.x);
                p.x+=s*(.035f*stance+.047f*sideways)+Mathf.Clamp(advance*travel.x,-.117f,.117f);
                p.z+=s*sideways*.064f;
                p.y+=Mathf.Abs(turn)*.099f*Mathf.Max(0,Mathf.Sin((step+.5f*k)*2*Mathf.PI));
                if(terrain)
                {
                    var w=root.TransformPoint(p);
                    p.y+=Mathf.Clamp((Country.Ground(w.x,w.z)-Country.Ground(root.position.x,root.position.z))/root.lossyScale.y,-.09f,.09f);
                }
                target[k]=Vector3.Lerp(p,new Vector3(s*.15f,k==0?.418f:.302f,s*.24f-.035f),air);
                sole[k]=Quaternion.Slerp(goal[k].localRotation,Quaternion.Euler(k==0?-12:-42,0,s*7),air);
                Vector3 hip=pelvis.localPosition+pelvis.localRotation*new Vector3(s*Figures.LegX,0,0);
                var delta=hip-target[k];
                lower=Mathf.Max(lower,delta.y-Mathf.Sqrt(Mathf.Max(.01f,leg*leg-delta.x*delta.x-delta.z*delta.z)));
            }
            // A back foot that can't quite reach just peels off the ground sooner. The hips only sink for a real drop, as on a slope.
            pelvis.localPosition-=Vector3.up*Mathf.Max(0,lower-.016f);
            for(int k=0;k<2;k++)
            {
                var offset=target[k]-pelvis.localPosition-pelvis.localRotation*thigh[k].localPosition;
                float drop=Mathf.Sqrt(offset.x*offset.x+offset.y*offset.y);
                RanchView.LegAngles(-offset.z,drop,Figures.Upper,Figures.Lower,false,out float hip,out float knee);
                var plane=Quaternion.Euler(0,0,Mathf.Atan2(offset.x,-offset.y)*Mathf.Rad2Deg);
                var pitch=plane*Quaternion.Euler(hip+(k==0?play:-play),0,0);
                thigh[k].localRotation=Quaternion.Inverse(pelvis.localRotation)*pitch;
                shin[k].localRotation=Quaternion.Euler(knee,0,0);
                boot[k].localRotation=Quaternion.Inverse(pitch*shin[k].localRotation)*sole[k];
            }
        }

        public void Dispose()
        {
            if(graph.IsValid()) graph.Destroy();
            if(!upper) return;
            if(Application.isPlaying) UnityEngine.Object.Destroy(upper); else UnityEngine.Object.DestroyImmediate(upper);
        }
    }
}
