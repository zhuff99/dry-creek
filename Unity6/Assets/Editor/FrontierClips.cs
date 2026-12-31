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

    // ---- Gaits ----
    // Built the way a person moves instead of from waves. A planted foot stays put on the ground and rolls from heel to
    // toe, the knee follows from that, and only the leg in the air is posed: thigh and knee angles for each part of the swing.
    // Everything is in cycles from the moment that foot lands. The legs match the rig: .37 thigh, .33 shin, .11 ankle.
    const float Thigh=.37f,Shin=.33f,Ankle=.11f,Heel=.055f,Ball=.125f,Tau=2*Mathf.PI;
    sealed class Gait
    {
        public string name; public float seconds,cycle,duty,lead,hips,bob,high;     // High: when the hips are at the top.
        public float[] pitchAt,pitch,swingAt,thigh,knee;                            // Swing times run 0 to 1 from toe-off to landing.
        public float width,sway,drop,pelvis,chest,lean,tilt,arm,armSwing,elbow,elbowSwing,late,open;
        public float Hips(float t) => hips+bob*Mathf.Cos(2*Tau*(t-high));
    }
    // A smooth line through the keys, without overshooting between them.
    static float Through(float[] x,float[] y,float t)
    {
        int n=x.Length,i=0; while(i<n-2 && t>x[i+1]) i++;
        float Slope(int k) => (y[k+1]-y[k])/(x[k+1]-x[k]);
        float Lean(int k) { if(k==0) return Slope(0); if(k==n-1) return Slope(n-2); float a=Slope(k-1),b=Slope(k); return a*b<=0?0:2*a*b/(a+b); }
        float h=x[i+1]-x[i],u=(t-x[i])/h,u2=u*u,u3=u2*u;
        return (2*u3-3*u2+1)*y[i]+(u3-2*u2+u)*h*Lean(i)+(3*u2-2*u3)*y[i+1]+(u3-u2)*h*Lean(i+1);
    }
    static float Roll(Gait g,float u) => Through(g.pitchAt,g.pitch,u);
    static Vector2 Planted(Gait g,float u)
    {
        float a=Roll(g,u)*Mathf.Deg2Rad,ground=g.lead-g.cycle*u;
        if(a>=0) return new(ground-Heel+Heel*Mathf.Cos(a)-Ankle*Mathf.Sin(a),Heel*Mathf.Sin(a)+Ankle*Mathf.Cos(a));
        // The sole rolls forward from the ball to the tip of the toe as the heel comes up.
        a=-a; float tip=Mathf.Lerp(Ball,.182f,Mathf.SmoothStep(0,1,a/.75f)); return new(ground+tip-tip*Mathf.Cos(a)+Ankle*Mathf.Sin(a),tip*Mathf.Sin(a)+Ankle*Mathf.Cos(a));
    }
    static void Bend(Vector2 foot,float hips,out float thigh,out float knee,out float reach)
    {
        float down=hips-foot.y; reach=Mathf.Sqrt(foot.x*foot.x+down*down); float d=Mathf.Min(reach,Thigh+Shin-.0004f);
        knee=Mathf.PI-Mathf.Acos((Thigh*Thigh+Shin*Shin-d*d)/(2*Thigh*Shin));
        thigh=Mathf.Atan2(foot.x,down)+Mathf.Acos(Mathf.Clamp((Thigh*Thigh+d*d-Shin*Shin)/(2*Thigh*d),-1,1));
    }
    static Vector2 Foot(Gait g,float u)
    {
        u=Mathf.Repeat(u,1); if(u<=g.duty) return Planted(g,u);
        int n=g.swingAt.Length; var x=new float[n+4]; var a=new float[n+4]; var b=new float[n+4];
        void Set(int i,float at) { float v=Mathf.Repeat(at,1); Bend(Planted(g,v),g.Hips(v),out a[i],out b[i],out _); x[i]=at; }
        Set(0,g.duty-.03f); Set(1,g.duty); Set(n+2,1); Set(n+3,1.03f);
        for(int i=0;i<n;i++) { x[i+2]=g.duty+(1-g.duty)*g.swingAt[i]; a[i+2]=g.thigh[i]*Mathf.Deg2Rad; b[i+2]=g.knee[i]*Mathf.Deg2Rad; }
        float t=Through(x,a,u),k=Through(x,b,u); return new(Thigh*Mathf.Sin(t)+Shin*Mathf.Sin(t-k),g.Hips(u)-Thigh*Mathf.Cos(t)-Shin*Mathf.Cos(t-k));
    }
    static void Bake(Gait g)
    {
        const int count=36; Begin(g.name,g.seconds,true); var at=new float[count+1]; for(int i=0;i<=count;i++) at[i]=i/(float)count;
        void Track(string path,Func<float,Vector3> key,bool position=false) => Keys(path,at,Array.ConvertAll(at,t=>key(t)),position);
        // Right foot lands at 0. Each side of the body carries the weight in turn.
        float mid=g.duty*.5f; float Side(float t) => Mathf.Cos(Tau*(t-mid)); float Wind(float t,float lag) => Mathf.Cos(Tau*(t-lag)); float Beat(float t) => Mathf.Cos(2*Tau*(t-mid*.7f));
        Track(H,t=>new(-Side(t)*g.sway,g.Hips(t),0),true);
        // The hip on the free side sinks, and the ribs lean back over the standing leg.
        Track(H,t=>new(-g.lean*.28f,-Wind(t,.03f)*g.pelvis,-Side(t)*g.drop));
        Track(S,t=>new(-g.lean*.40f-Beat(t-.04f)*g.tilt,Wind(t,.05f)*(g.pelvis+g.chest*.42f),Side(t-.03f)*g.drop*.80f));
        Track(C,t=>new(-g.lean*.32f-Beat(t-.08f)*g.tilt*.6f,Wind(t,.08f)*g.chest*.58f,Side(t-.05f)*g.drop*.62f));
        // Eyes stay on the horizon.
        Track(N,t=>new(g.lean*.90f+Beat(t-.05f)*g.tilt*1.35f,-Wind(t,.06f)*g.chest*.92f,-Side(t-.04f)*g.drop*.40f));
        for(int k=0;k<2;k++)
        {
            int sign=2*k-1; string side=k==0?".R":".L",arm=C+"/UpperArm"+side,elbow=arm+"/Forearm"+side; float half=k*.5f;
            // Arms swing against the legs and trail the shoulders a little. The elbow opens at the back and closes in front.
            float Swing(float t,float lag) => -Mathf.Cos(Tau*(t+half-g.late-lag));
            Track(arm,t=>new(g.arm+g.armSwing*Swing(t,0),sign*(2+g.open*.25f*(1+Swing(t,.03f))),sign*(g.open-1.5f*Swing(t,0))));
            Track(elbow,t=>new(g.elbow+g.elbowSwing*Swing(t,.055f),sign*(4+g.open*.45f*(1+Swing(t,.05f))),0));
            Track(elbow+"/Hand"+side,t=>new(-4*Swing(t,.11f),sign*4,0));
            string foot="AnkleGoal"+side;
            Track(foot,t=>{ var f=Foot(g,t+half); return new(sign*g.width,f.y,-f.x); },true);
            Track(foot,t=>new(Roll(g,Mathf.Repeat(t+half,1)),-sign*5,0));
        }
        float far=0,most=0,least=9,toe=9;
        for(int i=0;i<200;i++) { float u=i/200f; var f=Foot(g,u); Bend(f,g.Hips(u),out _,out float knee,out float reach); if(u<=g.duty) { far=Mathf.Max(far,reach); least=Mathf.Min(least,knee); } most=Mathf.Max(most,knee); if(u>g.duty+.04f && u<.96f) { float a=Roll(g,u)*Mathf.Deg2Rad; toe=Mathf.Min(toe,f.y-Ankle*Mathf.Cos(a)+.17f*Mathf.Sin(a)); } }
        Debug.Log($"GAIT {g.name}: reach {far:0.000} of .700, knee {least*Mathf.Rad2Deg:0} standing to {most*Mathf.Rad2Deg:0} in the swing, toe clears by {toe*100:0.0} cm");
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
    public static void Rebuild()
    {
        Directory.CreateDirectory(Dir); AssetDatabase.Refresh();
        Travel("Idle",3.7f,0,0,new[]{-.023f,-.018f,-.015f,-.017f,-.022f,-.024f,-.025f,-.024f},
            .013f,2,2,new float[]{1,2,3,4,4,3,2,1},new float[]{12,11,10,11,13,14,14,13},0,0);
        Bake(new Gait{name="Walk",seconds=.80f,cycle=1.33f,duty=.60f,lead=.318f,hips=.776f,bob=.0155f,high=.31f,width=.108f,
            pitchAt=new[]{0,.07f,.12f,.30f,.42f,.52f,.60f,.67f,.76f,.86f,.94f,1},pitch=new float[]{18,3,0,0,-7,-27,-57,-55,-20,8,19,18},
            swingAt=new[]{.22f,.47f,.72f,.90f},thigh=new float[]{8,25,28,25},knee=new float[]{61,54,22,5},
            sway=.007f,drop=.8f,pelvis=1.5f,chest=6,lean=3.5f,tilt=.8f,arm=-3,armSwing=19,elbow=17,elbowSwing=8,late=.05f,open=10});
        Bake(new Gait{name="Jog",seconds=.66f,cycle=2.80f,duty=.26f,lead=.232f,hips=.757f,bob=.017f,high=.385f,width=.092f,
            pitchAt=new[]{0,.035f,.06f,.12f,.18f,.26f,.36f,.52f,.68f,.82f,.93f,1},pitch=new float[]{6,1,0,0,-14,-46,-55,-48,-24,-2,8,6},
            swingAt=new[]{.18f,.40f,.60f,.78f,.92f},thigh=new float[]{-17,9,32,39,34},knee=new float[]{50,76,71,45,23},
            sway=.005f,drop=1.0f,pelvis=2,chest=10,lean=11,tilt=1.6f,arm=-7,armSwing=30,elbow=60,elbowSwing=17,late=.045f,open=13});
        Bake(new Gait{name="Sprint",seconds=.57f,cycle=3.70f,duty=.20f,lead=.222f,hips=.752f,bob=.019f,high=.355f,width=.080f,
            pitchAt=new[]{0,.03f,.10f,.14f,.20f,.32f,.50f,.68f,.84f,.94f,1},pitch=new float[]{1,0,0,-13,-52,-88,-84,-46,-10,2,1},
            swingAt=new[]{.18f,.40f,.60f,.78f,.92f},thigh=new float[]{-20,15,53,62,46},knee=new float[]{66,112,106,66,31},
            sway=.004f,drop=1.2f,pelvis=3,chest=14,lean=16,tilt=1.6f,arm=-9,armSwing=42,elbow=76,elbowSwing=20,late=.04f,open=12});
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
