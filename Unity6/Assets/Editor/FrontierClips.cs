using System;
using System.IO;
using UnityEngine;
using UnityEditor;

// Original key poses for the generic rig. Bake once, then artists can edit the
// .anim files in Unity directly. Building and entering Play never rebake them.
public static class FrontierClips
{
    const string Dir="Assets/Resources/Motion";
    const string H="Pelvis", S=H+"/Spine", C=S+"/Chest", N=C+"/Head";
    static AnimationClip clip;
    static float duration;
    static bool cyclic;

    static void Begin(string name,float seconds,bool loop=false)
    {
        clip=new AnimationClip {name=name,frameRate=60};
        duration=seconds; cyclic=loop;
    }
    static void Save()
    {
        clip.EnsureQuaternionContinuity();
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=cyclic;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        string path=Dir+"/"+clip.name+".anim";
        var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(old) { EditorUtility.CopySerialized(clip,old); EditorUtility.SetDirty(old); UnityEngine.Object.DestroyImmediate(clip); }
        else AssetDatabase.CreateAsset(clip,path);
    }

    static void Curve(string path,string key,float[] time,float[] value)
    {
        var track=new AnimationCurve();
        for(int i=0;i<time.Length;i++) track.AddKey(time[i]*duration,value[i]);
        for(int i=0;i<time.Length;i++) track.SmoothTangents(i,0);
        if(cyclic)
        {
            var a=track[0]; var b=track[track.length-1];
            float slope=(a.outTangent+b.inTangent)*.5f;
            a.inTangent=a.outTangent=b.inTangent=b.outTangent=slope;
            track.MoveKey(0,a); track.MoveKey(track.length-1,b);
        }
        clip.SetCurve(path,typeof(Transform),key,track);
    }
    static void Keys(string path,float[] time,Vector3[] poses,bool position=false)
    {
        for(int component=0;component<(position?3:4);component++)
        {
            float[] values=new float[time.Length];
            for(int i=0;i<poses.Length;i++)
                values[i]=position?poses[i][component]:Quaternion.Euler(poses[i])[component];
            Curve(path,(position?"localPosition.":"localRotation.")+"xyzw"[component],time,values);
        }
    }

    // Hips and shoulders oppose each other. Each half step is keyed at
    // contact, compression, passing, and extension. Feet have their own
    // timing for heel strike and toe release, expressed in metres.
    static void Travel(string name,float seconds,float stride,float contact,float[] height,
        float sway,float twist,float lean,float[] upper,float[] lower,float lift,float roll)
    {
        Begin(name,seconds,true);
        bool rest=stride==0;
        float[] t={0,.125f,.25f,.375f,.5f,.625f,.75f,.875f,1};
        float[] shift={.1f,.86f,1,.48f,-.1f,-.86f,-1,-.48f,.1f};
        float[] wind={1,.78f,.19f,-.58f,-1,-.78f,-.19f,.58f,1};
        void Track(string path,Func<int,Vector3> key,bool pos=false)
        {
            var v=new Vector3[9];
            for(int i=0;i<9;i++) v[i]=key(i%8);
            Keys(path,t,v,pos);
        }
        Track(H,i=>new(-shift[i]*sway,.81f+height[i%height.Length],0),true);
        Track(H,i=>new(0,-wind[i]*twist*.47f,shift[i]*(rest?.65f:2.3f)));
        Track(S,i=>new(-lean*.6f+height[i%height.Length]*21,wind[i]*twist*.66f,-shift[i]*2));
        Track(C,i=>new(-lean*.4f,wind[i]*twist*.81f,-shift[i]*(rest?.45f:2.5f)));
        Track(N,i=>new(lean*.78f-height[i%height.Length]*17,-wind[i]*twist*.83f,shift[i]*1.6f));
        for(int k=0;k<2;k++)
        {
            int sign=2*k-1;
            string side=k==0?".R":".L", arm=C+"/UpperArm"+side, elbow=arm+"/Forearm"+side;
            Track(arm,i=>new(upper[(i+k*4)%8],-sign*3,sign*(8+wind[i]*1.8f)));
            Track(elbow,i=>new(lower[(i+k*4)%8],-sign*4,0));
            Track(elbow+"/Hand"+side,i=>new(wind[i]*3,sign*4,0));
            string foot="AnkleGoal"+side;
            if(rest)
            {
                Track(foot,i=>new(sign*.112f,.110f,sign*.034f),true);
                Track(foot,i=>new(0,-sign*7,0));
                continue;
            }
            float span=stride*contact*.5f;
            float[] marks={0,contact*.30f,contact*.75f,contact,contact+.11f,contact+.24f,
                contact+(1-contact)*.62f,contact+(1-contact)*.88f,1};
            float[] fwd={span,span*.4f,-span*.5f,-span,-span*1.16f,-span*.75f,span*.34f,span*.99f,span};
            float[] up={.017f,0,.002f,.060f,lift*.88f,lift,lift*.66f,.045f,.017f};
            float[] toe={11,0,0,-22,-roll,-roll*.83f,-9,10,11};
            // Both feet use the same keys. Split the left cycle exactly at
            // the half turn using the sampled right foot and matching tangents.
            var times=new System.Collections.Generic.List<float>();
            for(int j=0;j<marks.Length-1;j++) times.Add(Mathf.Repeat(marks[j]+k*.5f,1));
            if(!times.Contains(0)) times.Add(0);
            times.Add(1); times.Sort();
            float[] at=times.ToArray();
            float Sample(float[] a,float u)
            {
                float x=Mathf.Repeat(u+k*.5f,1);
                for(int j=1;j<marks.Length;j++)
                    if(x<=marks[j]) return Mathf.Lerp(a[j-1],a[j],Mathf.InverseLerp(marks[j-1],marks[j],x));
                return a[0];
            }
            Keys(foot,at,Array.ConvertAll(at,u=>new Vector3(sign*.112f,.110f+Sample(up,u),-Sample(fwd,u))),true);
            Keys(foot,at,Array.ConvertAll(at,u=>new Vector3(Sample(toe,u),-sign*4,0)));
        }
        Save();
    }

    // A separate upper body performance. The first and last frames of
    // Fire match Aim, so recoil recovers without a pop at the cut.
    static void Arms(string name,float seconds,float[] t,Vector3[] chest,Vector3[] head,
        Vector3[] right,Vector3[] left,float[] elbowR,float[] elbowL,float[] wrist)
    {
        Begin(name,seconds);
        Keys(C,t,chest); Keys(N,t,head);
        for(int k=0;k<2;k++)
        {
            string side=k==0?".R":".L",arm=C+"/UpperArm"+side,elbow=arm+"/Forearm"+side;
            Keys(arm,t,k==0?right:left);
            Keys(elbow,t,Array.ConvertAll(k==0?elbowR:elbowL,a=>new Vector3(a,0,0)));
            Keys(elbow+"/Hand"+side,t,Array.ConvertAll(wrist,a=>new Vector3(k==0?a:0,0,0)));
        }
        Save();
    }
    [MenuItem("Dry Creek/Rebuild original animation clips")]
    public static void Bake()
    {
        Directory.CreateDirectory(Dir); AssetDatabase.Refresh();
        Travel("Idle",3.7f,0,0,new[]{-.023f,-.018f,-.015f,-.017f,-.022f,-.024f,-.025f,-.024f},
            .013f,2,2,new float[]{1,2,3,4,4,3,2,1},new float[]{12,11,10,11,13,14,14,13},0,0);
        Travel("Walk",.77f,1.62f,.35f,new[]{-.058f,-.062f,-.022f,-.038f},
            .032f,9,4,new float[]{-26,-32,-19,0,18,22,14,-6},new float[]{11,14,19,23,27,22,17,12},.132f,36);
        Travel("Jog",.57f,2.30f,.25f,new[]{-.039f,-.093f,-.043f,.006f},
            .022f,12,9,new float[]{-36,-49,-35,-7,16,24,10,-9},new float[]{29,34,43,55,61,56,41,32},.226f,53);
        Travel("Sprint",.48f,3.04f,.20f,new[]{-.042f,-.106f,.005f,.048f},
            .016f,16,16,new float[]{-52,-65,-44,-4,28,32,14,-15},new float[]{42,50,67,78,84,72,52,42},.35f,68);
        Travel("Strafe",.66f,1.13f,.39f,new[]{-.102f,-.119f,-.089f,-.083f},
            .026f,4,7,new float[]{-10,-14,-11,-4,7,10,8,2},new float[]{23,22,24,27,29,28,27,25},.096f,19);

        Vector3 c=new(-4,-14,-3),n=new(2,13,3),r=new(82,14,-3),l=new(20,8,15);
        Arms("Aim",.18f,new[]{0f,.42f,.79f,1},
            new Vector3[]{new(0,-4,0),new(-6,-11,-2),new(-5,-16,-4),c},new Vector3[]{new(0,4,0),n,n,n},
            new Vector3[]{new(13,0,-8),new(42,6,-10),new(83,15,-3),r},new Vector3[]{new(0,0,10),new(9,0,17),l,l},
            new float[]{17,33,13,10},new float[]{19,33,41,37},new float[]{0,8,4,0});
        Arms("Fire",.34f,new[]{0f,.14f,.34f,.69f,1},
            new[]{c,new(3,-18,-6),new(0,-17,-4),new(-5,-14,-3),c},new[]{n,new(-2,14,6),n,n,n},
            new[]{r,new(88,18,-7),new(87,16,-4),new(81,14,-3),r},new[]{l,new(15,4,19),new(18,5,16),l,l},
            new float[]{10,15,14,11,10},new float[]{37,44,40,36,37},new float[]{0,14,7,-2,0});
        Arms("Reload",.38f,new[]{0f,.25f,.51f,.75f,1},
            new[]{c,new(-7,-5,0),new(-9,2,2),new(-8,1,1),c},new[]{n,new(-9,5,1),new(-13,0,0),new(-10,0,0),n},
            new[]{r,new(37,-25,-4),new(31,-36,-3),new(35,-30,-5),r},new[]{l,new(29,25,4),new(38,36,1),new(33,30,4),l},
            new float[]{10,53,69,59,10},new float[]{37,51,62,55,37},new float[]{0,10,16,12,0});
        Arms("Flinch",.42f,new[]{0f,.16f,.38f,.65f,1},
            new Vector3[]{new(0,0,0),new(17,21,-11),new(5,14,-9),new(-11,-5,4),new Vector3()},
            new Vector3[]{new(0,0,0),new(12,-13,6),new(-10,-9,6),new(-4,2,0),new Vector3()},
            new Vector3[]{new(0,0,-8),new(-23,0,-41),new(-13,0,-37),new(10,-14,-23),new(0,0,-8)},
            new Vector3[]{new(0,0,8),new(24,0,38),new(18,0,33),new(8,0,19),new(0,0,8)},
            new float[]{14,31,44,32,14},new float[]{14,46,57,40,14},new float[]{0,-10,8,4,0});
        AssetDatabase.SaveAssets();
        Debug.Log("Baked Frontier motion");
    }
}
