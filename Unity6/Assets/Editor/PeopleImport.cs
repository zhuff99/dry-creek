using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Settings for the Microsoft Rocketbox people and their motion. Everyone gets a humanoid rig, so any motion fits any body.
sealed class PeopleImport : AssetPostprocessor
{
    const string Folder="Assets/People/Rocketbox/";
    bool Mine => assetPath.StartsWith(Folder);
    bool Guns => assetPath.StartsWith("Assets/Resources/Guns/");
    bool Motion => assetPath.StartsWith(Folder+"Motion/");

    public override uint GetVersion()=>9;

    void OnPreprocessModel()
    {
        if(!Mine) return;
        var m=(ModelImporter)assetImporter;
        m.animationType=ModelImporterAnimationType.Human; m.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        m.materialImportMode=Motion?ModelImporterMaterialImportMode.None:ModelImporterMaterialImportMode.ImportViaMaterialDescription; m.importCameras=m.importLights=m.importBlendShapes=false;
        m.importAnimation=Motion; m.isReadable=!Motion; m.optimizeGameObjects=false;
        if(Motion) { m.resampleCurves=true; m.animationCompression=ModelImporterAnimationCompression.Off; if(assetPath.Contains("/Folk/")) { m.animationCompression=ModelImporterAnimationCompression.Optimal; m.animationRotationError=.35f; m.animationPositionError=.35f; m.animationScaleError=1; } }
    }

    // The bodies come with four levels of detail. Only the finest is used.
    void OnPostprocessMeshHierarchy(GameObject root)
    {
        if(!Mine) return;
        string n=root.name.ToLowerInvariant();
        if(n.Contains("midpoly") || n.Contains("lowpoly") || Motion && n.Contains("poly")) UnityEngine.Object.DestroyImmediate(root);
    }

    void OnPreprocessAnimation()
    {
        if(!Motion) return;
        var m=(ModelImporter)assetImporter; var clips=m.defaultClipAnimations;
        foreach(var c in clips)
        {
            // Travel is taken out of the pose, since the game moves the body. Height stays in.
            c.loopTime=true; c.loopPose=c.name.Length>0 && !assetPath.Contains("start") && !assetPath.Contains("stop") && !assetPath.Contains("_to_"); c.lockRootPositionXZ=false; if(assetPath.Contains("/Folk/")) c.lastFrame=Mathf.Min(c.lastFrame,c.firstFrame+16*30); c.lockRootHeightY=true; c.keepOriginalPositionY=true; c.lockRootRotation=true; c.keepOriginalOrientation=true;
        }
        m.clipAnimations=clips;
    }

    // Scanned ground, rock and timber. Their bumps are read as plain numbers.
    bool Surface => assetPath.StartsWith("Assets/Resources/Surfaces/");
    // Real trees, rocks and tools. Leaves are cut out by their alpha, which must hold its area as the picture shrinks.
    bool Wild => assetPath.StartsWith("Assets/Resources/Wild/") || assetPath.StartsWith("Assets/Resources/Herd/") || assetPath.StartsWith("Assets/Resources/Props/");
    void OnPreprocessTexture()
    {
        if(Wild)
        {
            var w=(TextureImporter)assetImporter; bool bump=assetPath.Contains("_normal"),leaf=assetPath.Contains("_leaf"); w.textureType=bump?TextureImporterType.NormalMap:TextureImporterType.Default; w.sRGBTexture=!bump && !assetPath.Contains("_mask");
            w.maxTextureSize=2048; w.mipmapEnabled=true; w.streamingMipmaps=false; w.anisoLevel=leaf?4:8; w.wrapMode=leaf?TextureWrapMode.Clamp:TextureWrapMode.Repeat; w.textureCompression=TextureImporterCompression.CompressedHQ;
            w.alphaIsTransparency=false; if(leaf) { w.mipMapsPreserveCoverage=true; w.alphaTestReferenceValue=.45f; } return;
        }
        if(Surface) { var s=(TextureImporter)assetImporter; s.sRGBTexture=assetPath.Contains("color"); s.wrapMode=TextureWrapMode.Repeat; s.anisoLevel=8; s.mipmapEnabled=true; s.streamingMipmaps=false; s.textureCompression=TextureImporterCompression.CompressedHQ; return; }
        if(!Mine && !Guns) return;
        var t=(TextureImporter)assetImporter; bool bumps=assetPath.Contains("normal"); t.textureType=bumps?TextureImporterType.NormalMap:TextureImporterType.Default;
        t.maxTextureSize=2048; t.mipmapEnabled=true; t.streamingMipmaps=false; t.anisoLevel=4; t.alphaIsTransparency=assetPath.Contains("opacity") || assetPath.Contains("_hair"); t.textureCompression=TextureImporterCompression.CompressedHQ; t.sRGBTexture=!bumps && !assetPath.Contains("mask");
        if(assetPath.Contains("opacity") || assetPath.Contains("_hair")) t.mipMapsPreserveCoverage=true;
    }

    [MenuItem("Dry Creek/Rebuild the rancher's body")]
    public static void Build()
    {
        const string made="Assets/Resources/People/";
        Material Skin(string name)
        {
            string path=Folder+name+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path); var shader=Shader.Find("DryCreek/Person"); if(!m) { m=new Material(shader); AssetDatabase.CreateAsset(m,path); }
            m.shader=shader; m.shaderKeywords=new string[0]; m.renderQueue=-1; Texture2D Picture(string n)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Textures/"+n+".png");
            string set=name=="body"?"rancher_body":"m009_"+name; m.SetTexture("_BaseMap",Picture(set+"_color")); m.SetTexture("_BumpMap",Picture(set+"_normal")); m.SetTexture("_MaskMap",Picture(set+"_mask"));
            m.SetFloat("_Gear",name=="gear"?1:0); m.SetFloat("_Cutoff",name=="opacity"?.42f:0); m.SetFloat("_Shine",name=="head"?.10f:name=="gear"?.12f:.05f);
            EditorUtility.SetDirty(m); return m;
        }
        var body=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Male_Adult_05.fbx"));
        var mesh=body.GetComponentInChildren<SkinnedMeshRenderer>(); Debug.Log("MEASURE materials "+string.Join(", ",mesh.sharedMaterials.Select(m=>m?m.name:"none")));
        mesh.sharedMaterials=mesh.sharedMaterials.Select(m=>Skin(m.name.Contains("head")?"head":m.name.Contains("opacity")?"opacity":"body")).ToArray(); for(int i=0;i<mesh.sharedMesh.subMeshCount;i++) { var d=mesh.sharedMesh.GetSubMesh(i); Debug.Log($"MEASURE part {i} {d.indexCount/3} faces {d.bounds}"); } mesh.updateWhenOffscreen=false; mesh.localBounds=new Bounds(mesh.localBounds.center,mesh.localBounds.size*1.6f);
        var cast=body.AddComponent<DryCreek.Performer>(); cast.animator=body.GetComponent<Animator>();
        AnimationClip Clip(string n)=>AssetDatabase.LoadAllAssetsAtPath(Folder+"Motion/"+n+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__"));
        Outfit(cast,mesh,Skin("gear"));
        cast.idle=Clip("idle_neutral_01");
        cast.gaits=new[]{"walk_slow_01","walk_neutral_01","walk_fast_01","run_slow_02","run_neutral_01","run_fast_01"}.Select(n=>Study(n,Clip(n),cast.animator)).ToArray();
        cast.idle.SampleAnimation(body,0);
        PrefabUtility.SaveAsPrefabAsset(body,made+"Rancher.prefab"); UnityEngine.Object.DestroyImmediate(body); AssetDatabase.SaveAssets();
    }

    static void Outfit(DryCreek.Performer cast,SkinnedMeshRenderer body,Material gear)
    {
        const string stock=Folder+"Gear.asset"; AssetDatabase.DeleteAsset(stock); var tack=new Tack(body,2); bool first=true;
        SkinnedMeshRenderer Sew(string name) { var r=tack.Sew(name,gear,out var mesh); if(first) AssetDatabase.CreateAsset(mesh,stock); else AssetDatabase.AddObjectToAsset(mesh,stock); first=false; return r; }
        int Bone(HumanBodyBones b)=>Array.IndexOf(body.bones,cast.animator.GetBoneTransform(b));
        var hips=new BoneWeight{boneIndex0=Bone(HumanBodyBones.Hips),weight0=1}; Vector3 At(HumanBodyBones b)=>cast.animator.GetBoneTransform(b).position;
        cast.body=body;

        // Gun belt: worn low, over the vest, down on the side the revolver hangs from.
        const float high=.945f,tall=.050f; float Slung(float a)=>-.020f*Mathf.Sin(a)-.006f*Mathf.Cos(a); var middle=new Vector2(0,At(HumanBodyBones.Hips).z);
        tack.Band(middle,.30f,56,new[]{(high-.001f,.001f,.40f),(high,.013f,.62f),(high+.006f,.0165f,.86f),(high+tall*.5f,.018f,.92f),(high+tall-.006f,.0165f,.86f),(high+tall,.013f,.62f),(high+tall+.001f,.001f,.40f)},Slung,null,1,(b,y)=>b);
        Vector3 On(float a,float y,float off,out BoneWeight b) { var way=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)); var from=new Vector3(middle.x,y+Slung(a),middle.y)+way*.30f; tack.Feel(from,-way,out var hit,out b); return hit+way*off; }
        {
            var brass=Tack.Plain(0xb8893c); var dark=Tack.Plain(0x3a2a1a); var p=On(.26f,high+tall*.5f,.026f,out var b); p.x=0; var level=Quaternion.identity;
            foreach(int s in new[]{-1,1}) { tack.Solid(p+new Vector3(s*.029f,0,0),new(.008f,.058f,.007f),level,brass,b); tack.Solid(p+new Vector3(0,s*.026f,0),new(.060f,.008f,.007f),level,brass,b); }
            tack.Solid(p+new Vector3(.006f,0,.001f),new(.046f,.006f,.006f),level,brass,b); tack.Solid(p-new Vector3(0,0,.003f),new(.050f,.044f,.004f),level,dark,b);
            for(int i=0;i<17;i++)
            {
                float a=Mathf.PI-1.05f+i*.105f; p=On(a,high+tall*.5f,.022f,out b); var turn=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
                tack.Tube(new[]{(p+Vector3.down*.022f,.0062f,.0062f,brass),(p+Vector3.up*.012f,.0062f,.0062f,brass),(p+Vector3.up*.018f,.0052f,.0052f,Tack.Plain(0x74706a)),(p+Vector3.up*.026f,.0020f,.0020f,Tack.Plain(0x74706a))},turn,b,8);
                tack.Solid(p+new Vector3(0,-.004f,0),new(.0165f,.020f,.0150f),turn,Tack.Dyed(.82f),b);
            }
        }
        // The holster hangs from it and swings a little with the leg.
        {
            float side=On(Mathf.PI*.5f,high,0,out _).x,low=On(Mathf.PI*.5f,high-.12f,0,out _).x; float x=Mathf.Max(side,low)+.034f,z=middle.y+.004f,top=high-.012f;
            var hang=new BoneWeight{boneIndex0=hips.boneIndex0,weight0=.62f,boneIndex1=Bone(HumanBodyBones.RightUpperLeg),weight1=.38f}; var lean=Quaternion.Euler(0,0,0);
            (Vector3,float,float,Color32) R(float down,float w,float d,float shade,float fore=0)=>(new Vector3(x-.004f*down/.1f,top-down,z+fore),w,d,Tack.Dyed(shade));
            tack.Tube(new[]{R(.022f,.021f,.043f,.40f,-.004f),R(.022f,.026f,.049f,.62f,-.004f),R(.028f,.027f,.050f,1.02f,-.004f),R(.085f,.026f,.044f,1.05f),R(.150f,.022f,.033f,1.0f,.006f),R(.225f,.019f,.026f,.96f,.010f),R(.240f,.019f,.026f,.62f,.010f),R(.246f,.012f,.018f,.40f,.010f)},lean,hang,18);
            tack.Solid(new(x-.030f,top-.030f,z),new(.010f,.125f,.074f),lean,Tack.Dyed(.92f),hang); tack.Solid(new(x-.002f,top-.098f,z+.001f),new(.060f,.017f,.100f),lean,Tack.Dyed(.78f),hang);
            var peg=new GameObject("Holster").transform; peg.SetParent(cast.animator.GetBoneTransform(HumanBodyBones.Hips),true); peg.SetPositionAndRotation(new(x,top-.022f,z),Quaternion.LookRotation(Vector3.up,Vector3.forward)); cast.holster=peg;
        }
        cast.belt=Sew("Gun belt");

        // Riding boots, up to below the knee, with the trousers tucked in.
        foreach(int k in new[]{0,1})
        {
            Vector3 knee=At(k==0?HumanBodyBones.RightLowerLeg:HumanBodyBones.LeftLowerLeg),ankle=At(k==0?HumanBodyBones.RightFoot:HumanBodyBones.LeftFoot); var axis=new Vector2(Mathf.Lerp(ankle.x,knee.x,.4f),Mathf.Lerp(ankle.z,knee.z,.4f)-.006f);
            int shin=Bone(k==0?HumanBodyBones.RightLowerLeg:HumanBodyBones.LeftLowerLeg),foot=Bone(k==0?HumanBodyBones.RightFoot:HumanBodyBones.LeftFoot);
            // Height, half width, half depth, how far back it sits, and shade.
            var rows=new[]{(.048f,.046f,.076f,.010f,.80f),(.075f,.046f,.069f,.005f,.92f),(.100f,.044f,.058f,-.002f,.96f),(.125f,.045f,.056f,-.004f,.88f),(.150f,.047f,.056f,-.006f,1.02f),(.180f,.050f,.057f,-.010f,.94f),(.215f,.055f,.061f,-.014f,1.04f),(.255f,.060f,.066f,-.017f,1.04f),(.300f,.064f,.070f,-.017f,1.06f),(.345f,.068f,.073f,-.014f,1.08f),(.372f,.071f,.076f,-.012f,1.05f),(.374f,.0725f,.0775f,-.012f,.62f),(.386f,.0725f,.0775f,-.012f,.70f),(.388f,.069f,.074f,-.012f,.45f),(.350f,.060f,.066f,-.012f,.30f)};
            tack.Pipe(rows,y=>{ float t=Mathf.InverseLerp(ankle.y,knee.y,y); return new Vector2(Mathf.Lerp(ankle.x,knee.x,t),Mathf.Lerp(ankle.z,knee.z,t)); },28,(a,y)=>y>.36f?.012f*Mathf.Cos(a*2):0,y=>{ float w=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.075f,.150f,y)); return new BoneWeight{boneIndex0=shin,weight0=w,boneIndex1=foot,weight1=1-w}; });
        }
        cast.boots=Sew("Boot tops");
        // With boots on, the bottoms of the trousers are inside them.
        {
            var tucked=UnityEngine.Object.Instantiate(body.sharedMesh); tucked.name="Tucked in"; var uv=tucked.uv; var up=tucked.vertices.Select(v=>body.transform.TransformPoint(v).y).ToArray(); var t=tucked.GetTriangles(0); var skinPoints=tucked.vertices; var where=skinPoints.Select(v=>body.transform.TransformPoint(v)).ToArray();
            foreach(int i in t.Distinct()) if(uv[i].y>.56f && up[i]<.46f)
            {
                int k=where[i].x>0?0:1; Vector3 knee=At(k==0?HumanBodyBones.RightLowerLeg:HumanBodyBones.LeftLowerLeg),ankle=At(k==0?HumanBodyBones.RightFoot:HumanBodyBones.LeftFoot); float h=Mathf.InverseLerp(ankle.y,knee.y,up[i]); var c=new Vector3(Mathf.Lerp(ankle.x,knee.x,h),up[i],Mathf.Lerp(ankle.z,knee.z,h)-.012f);
                var off=where[i]-c; float slim=Mathf.Lerp(.058f,.092f,Mathf.InverseLerp(.39f,.46f,up[i])); skinPoints[i]=body.transform.InverseTransformPoint(c+off.normalized*Mathf.Min(off.magnitude,slim));
            }
            tucked.vertices=skinPoints; var keep=new List<int>();
            for(int i=0;i<t.Length;i+=3) { bool cuff=true; for(int j=0;j<3;j++) cuff&=uv[t[i+j]].y>.56f && up[t[i+j]]<.375f; if(!cuff) keep.AddRange(new[]{t[i],t[i+1],t[i+2]}); }
            Debug.Log($"MEASURE tucked away {(t.Length-keep.Count)/3} faces"); tucked.SetTriangles(keep,0); AssetDatabase.AddObjectToAsset(tucked,stock); cast.plain=body.sharedMesh; cast.tucked=tucked;
        }

        // Bandana: rolled round the neck, with the point down the front.
        {
            var neck=At(HumanBodyBones.Neck); var axis=new Vector2(0,neck.z+.012f); float y=neck.y+.030f; float Tip(float a)=>-.030f*Mathf.Cos(a); float Fold(float a,int r)=>.0035f*Mathf.Sin(a*7+r*1.3f)+.002f*Mathf.Sin(a*13-r);
            tack.Band(axis,.17f,44,new[]{(y-.030f,.004f,.70f),(y-.026f,.013f,.92f),(y-.010f,.019f,1.08f),(y+.006f,.017f,.88f),(y+.014f,.020f,1.06f),(y+.028f,.014f,1.0f),(y+.034f,.004f,.60f)},Tip,Fold);
            tack.Drape(18,12,.013f,(u,v)=>{ float half=.105f*(1-v)+.004f,x=Mathf.Lerp(-half,half,u); return (x,y-.035f-.150f*v+.012f*Mathf.Abs(u-.5f)*(1-v),(1.0f+.14f*Mathf.Sin(u*19+v*3)*(1-v*.5f))*(v>.93f || u<.04f || u>.96f?.75f:1)); });
        }
        cast.scarf=Sew("Bandana");
        var crown=new GameObject("Hat peg").transform; crown.SetParent(cast.animator.GetBoneTransform(HumanBodyBones.Head),true); tack.Feel(new(0,2.2f,At(HumanBodyBones.Head).z+.01f),Vector3.down,out var scalp,out _); crown.SetPositionAndRotation(scalp,Quaternion.Euler(0,180,0)); cast.crown=crown;
        Debug.Log($"MEASURE scalp {scalp}, neck {At(HumanBodyBones.Neck)}, holster {cast.holster.position}");
    }

    // The true speed is how fast a planted foot goes back under the hips. In step means the feet are furthest apart together.
    internal static DryCreek.Performer.Gait Study(string name,AnimationClip clip,Animator a)
    {
        const int n=240; Transform hips=a.GetBoneTransform(HumanBodyBones.Hips); var toe=new[]{a.GetBoneTransform(HumanBodyBones.RightToes),a.GetBoneTransform(HumanBodyBones.LeftToes)}; var foot=new[]{a.GetBoneTransform(HumanBodyBones.RightFoot),a.GetBoneTransform(HumanBodyBones.LeftFoot)};
        var z=new float[2,n+1]; var y=new float[2,n+1]; float c=0,s=0,low=9,high=-9;
        for(int i=0;i<=n;i++)
        {
            clip.SampleAnimation(a.gameObject,clip.length*i/n); for(int k=0;k<2;k++) { z[k,i]=toe[k].position.z-hips.position.z*0; y[k,i]=Mathf.Min(toe[k].position.y,foot[k].position.y-.09f); }
            if(i<n) { float d=foot[0].position.z-foot[1].position.z,t=2*Mathf.PI*i/n; c+=d*Mathf.Cos(t); s+=d*Mathf.Sin(t); low=Mathf.Min(low,hips.position.y); high=Mathf.Max(high,hips.position.y); }
        }
        var speeds=new System.Collections.Generic.List<float>(); float floor=y.Cast<float>().Min();
        for(int k=0;k<2;k++) for(int i=0;i<n;i++) if(y[k,i]<floor+.022f && y[k,i+1]<floor+.022f) speeds.Add(-(z[k,i+1]-z[k,i])*n/clip.length);
        speeds.Sort(); float planted=speeds.Count>0?speeds[speeds.Count/2]:clip.averageSpeed.z,lead=Mathf.Repeat(Mathf.Atan2(s,c)/(2*Mathf.PI),1);
        Debug.Log($"MEASURE gait {name}: {clip.length:0.000}s, recorded {clip.averageSpeed.z:0.00} m/s, planted foot {planted:0.00} m/s over {speeds.Count}, lead {lead:0.00}, hips {low:0.000}..{high:0.000}");
        return new DryCreek.Performer.Gait{name=name,clip=clip,speed=clip.averageSpeed.z,stride=clip.averageSpeed.z*clip.length,lead=lead};
    }

    public static void Measure()
    {
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Male_Adult_05.fbx"); var body=UnityEngine.Object.Instantiate(model); var a=body.GetComponent<Animator>();
        Debug.Log($"MEASURE body human {a.avatar && a.avatar.isHuman} valid {a.avatar && a.avatar.isValid} scale {a.humanScale:0.000} meshes {string.Join(", ",body.GetComponentsInChildren<SkinnedMeshRenderer>().Select(r=>r.name+" "+r.sharedMesh.vertexCount+"v "+r.sharedMesh.subMeshCount+"m "+r.bounds.size))}");
        foreach(HumanBodyBones b in new[]{HumanBodyBones.Hips,HumanBodyBones.Chest,HumanBodyBones.UpperChest,HumanBodyBones.Head,HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,HumanBodyBones.RightToes,HumanBodyBones.RightIndexProximal})
        { var t=a.GetBoneTransform(b); Debug.Log($"MEASURE bone {b} = {(t?t.name+" "+t.position.ToString("0.000"):"none")}"); }
        foreach(var path in AssetDatabase.FindAssets("t:Model",new[]{Folder+"Motion"}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p))
        {
            var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__"));
            if(!clip) { Debug.Log("MEASURE no clip "+path); continue; }
            string feet=""; int n=Mathf.Min(24,Mathf.CeilToInt(clip.length*12));
            for(int i=0;i<n;i++)
            {
                clip.SampleAnimation(body,clip.length*i/n); var r=a.GetBoneTransform(HumanBodyBones.RightFoot).position; var h=a.GetBoneTransform(HumanBodyBones.Hips).position; var l=a.GetBoneTransform(HumanBodyBones.LeftFoot).position;
                feet+=$"{r.z-h.z:0.00}/{r.y:0.00}/{l.y:0.00} ";
            }
            Debug.Log($"MEASURE clip {System.IO.Path.GetFileNameWithoutExtension(path)} {clip.length:0.000}s human {clip.isHumanMotion} speed {clip.averageSpeed.ToString("0.00")} turn {clip.averageAngularSpeed:0.00} | {(clip.length<2.6f?feet:"")}");
        }
        UnityEngine.Object.DestroyImmediate(body);
    }
}
