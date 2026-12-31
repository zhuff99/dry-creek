using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Turns the Microsoft Rocketbox people into the residents of Dry Creek.
static class FolkImport
{
    const string Folder="Assets/People/Rocketbox/Folk/";
    static string Scratch => Environment.GetEnvironmentVariable("FOLK_MAPS") ?? "Temp/Folk";

    const string Made="Assets/Resources/People/Folk/",Motion="Assets/People/Rocketbox/Motion/";
    sealed class Outfit
    {
        public string name,body; public int skirt=-1,apron=-1,tails=-1,scarf=-1,bow=-1,sash=-1,scalp=-1; public bool star,glasses,bib=true; public float full=1;
        public Rect[] bare=new Rect[0];      // Parts of the head's picture that are modern hats.
    }
    // Everything that is worn on top of the painted clothes.
    static readonly Outfit[] Cast={
        new(){name="Wes Tully",body="Male_Adult_07",scarf=0xd09a3a}, new(){name="Silas Crane",body="Business_Male_01",tails=0x2b272e},
        new(){name="Tobias Reed",body="Wood_Male_01",scalp=0x1c1512,bare=new[]{Rect.MinMaxRect(0,.83f,1,1.01f),Rect.MinMaxRect(.18f,0,1,.36f)}}, new(){name="Amos Pruitt",body="Male_Adult_14",apron=0xe2dac6,bib=false,bow=0x7a2f2a,glasses=true},
        new(){name="Elias Boone",body="Delivery_Male_01",apron=0x6b4632}, new(){name="Josiah Harte",body="Male_Adult_03",tails=0x38343a,bow=0x2e2830,star=true},
        new(){name="Ben Ortega",body="Business_Male_05",scarf=0x33557a,star=true}, new(){name="Fitch Malloy",body="Business_Male_04",bow=0x33262e},
        new(){name="Horace Whitcomb",body="Business_Male_07",tails=-1}, new(){name="Luis Ortega",body="Pilot_Male_03",apron=0xeee8da,bow=0x5a2a34,bare=new[]{Rect.MinMaxRect(.30f,0,1,.355f),Rect.MinMaxRect(.20f,.255f,.37f,.43f),Rect.MinMaxRect(.66f,0,1,.44f),Rect.MinMaxRect(.115f,.255f,.226f,.385f),Rect.MinMaxRect(.18f,.155f,.30f,.25f)}},
        new(){name="Cyrus Webb",body="Business_Male_02",glasses=true}, new(){name="Reverend Dunn",body="Male_Adult_13",tails=0x2a282d},
        new(){name="Walter Pike",body="Pilot_Male_02"}, new(){name="Li Jun",body="Male_Adult_10"}, new(){name="Otis Grady",body="Business_Male_06",bow=0x4a6a5a}, new(){name="Pete Hanlon",body="Medical_Male_03"},
        new(){name="Cal Jessup",body="Male_Adult_12",scarf=0x8a2f2a}, new(){name="Percival Lane",body="Male_Adult_02",bow=0xb04a3a}, new(){name="Sam Pruitt",body="Male_Child_01"},
        new(){name="Ada Finch",body="Female_Adult_15",skirt=0x973644,apron=0xe8dfcc}, new(){name="Ruth Reed",body="Female_Adult_11",skirt=0x4a4650,apron=0x6b4632,full=.86f},
        new(){name="Clara Pruitt",body="Female_Adult_02",skirt=0x7f8fae,sash=0x5a6688}, new(){name="Lottie Vance",body="Female_Adult_09",skirt=0x7a2f52,sash=0xc98a3a,full=1.1f},
        new(){name="Doc Marlow",body="Business_Female_02",skirt=0x4f5a63,sash=0x3a4249,full=.92f}, new(){name="Josephine Bell",body="Business_Female_01",skirt=0x6a4a7a,sash=0xd9b04a,full=1.1f},
        new(){name="Grace Holloway",body="Female_Adult_07",skirt=0x54705a,sash=0x3f5444}, new(){name="Li Mei",body="Chef_Female_01",scalp=0x17120f,skirt=0x2f5f5a,sash=0xd9b04a,full=.84f,bare=new[]{Rect.MinMaxRect(0,.82f,1,1.01f),Rect.MinMaxRect(.60f,0,1,.32f)}},
        new(){name="Hattie Tully",body="Female_Adult_04",scarf=0x7a3a5a}, new(){name="Rose Webb",body="Female_Adult_01",skirt=0x4f6a58,sash=0x6b4632,glasses=true,bow=0xa8443a,full=.95f},
        new(){name="Dolores Ortega",body="Business_Female_03",skirt=0x7a4a3a,apron=0xd8c8a0,bib=false}, new(){name="Adeline Frost",body="Female_Adult_14",skirt=0xa87f9a,sash=0x7f5a76,full=1.12f},
        new(){name="Nell Boone",body="Female_Child_01",skirt=0x7a96b4,apron=0xe8dfcc}};
    static readonly string[] Acts={"idle_neutral_02","gestic_talk_neutral_01","gestic_talk_neutral_02","gestic_talk_relaxed_01","gestic_listen_neutral_01","sit_chair_idle_neutral_01","sit_table_idle_neutral_01","work_table","work_mid","newspaper_hand_idle","drink_drinking","wave_01","idle_look_around_01"};

    [MenuItem("Dry Creek/Rebuild the townsfolk")]
    public static void Build()
    {
        Directory.CreateDirectory(Made); var gear=AssetDatabase.LoadAssetAtPath<Material>("Assets/People/Rocketbox/gear.mat"); var shader=Shader.Find("DryCreek/Person");
        DryCreek.Stock Fresh(string path) { AssetDatabase.DeleteAsset(path); var s=ScriptableObject.CreateInstance<DryCreek.Stock>(); AssetDatabase.CreateAsset(s,path); return s; }
        AnimationClip Find(string path) { var c=AssetDatabase.LoadAllAssetsAtPath(path+".fbx").OfType<AnimationClip>().FirstOrDefault(x=>!x.name.StartsWith("__")); if(!c) throw new Exception("No recording at "+path); return c; }
        // Recordings, measured on one man and one woman and shared by the rest.
        var moves=Fresh("Assets/People/Rocketbox/Moves.asset"); var known=new (DryCreek.Performer.Gait[] gaits,DryCreek.Performer.Act[] acts,AnimationClip idle)[2];
        for(int sex=0;sex<2;sex++)
        {
            var body=(GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+(sex==0?"Male_Adult_07":"Female_Adult_15")+".fbx")); var a=body.GetComponent<Animator>(); string s=sex==0?"m_":"f_";
            AnimationClip Keep(string from,string name) { var c=UnityEngine.Object.Instantiate(Find(from)); c.name=name; AssetDatabase.AddObjectToAsset(c,moves); return c; }
            var walks=new[]{"walk_slow_01","walk_neutral_01","walk_fast_01"}; var acts=Acts.Select(n=>n=="idle_neutral_02" && sex==1?"idle_neutral_01":n).ToArray();
            known[sex].gaits=walks.Select(n=>PeopleImport.Study(n,sex==0?Find(Motion+n):Keep(Motion+"Folk/f_"+n,"f_"+n),a)).ToArray();
            known[sex].acts=acts.Select(n=>{ var c=Keep(Motion+"Folk/"+s+n,s+n); float h=0; for(int i=0;i<8;i++) { c.SampleAnimation(body,c.length*i/8); h+=a.GetBoneTransform(HumanBodyBones.Hips).position.y/8; } var foot=a.GetBoneTransform(HumanBodyBones.LeftFoot).position; var knee=a.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position; Debug.Log($"MEASURE act {s}{n} {c.length:0.0}s hips {h:0.00} at {a.GetBoneTransform(HumanBodyBones.Hips).position:0.00} knee {knee:0.00} foot {foot:0.00}"); return new DryCreek.Performer.Act{name=Short(n),clip=c,hips=h}; }).ToArray();
            known[sex].idle=known[sex].acts[0].clip; UnityEngine.Object.DestroyImmediate(body);
        }
        var stock=Fresh("Assets/People/Rocketbox/Folk.asset");
        foreach(var who in Cast)
        {
            var body=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+who.body+".fbx")); var skin=body.GetComponentInChildren<SkinnedMeshRenderer>(); bool woman=who.body.Contains("Female"); string file=who.name.Replace(' ','_');
            Material Paint(string part)
            {
                string path=Folder+file+"_"+part+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(!m) { m=new Material(shader); AssetDatabase.CreateAsset(m,path); } m.shader=shader;
                m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/People/Rocketbox/Textures/"+file+"_"+part+(part=="hair"?".png":".jpg"))); m.SetFloat("_Cutoff",part=="hair"?.42f:0); m.SetFloat("_Shine",part=="head"?.09f:part=="hair"?.06f:.04f); m.SetFloat("_Fabric",part=="body"?1:0); EditorUtility.SetDirty(m); return m;
            }
            // The game's mesh: without modern hats, name badges and stethoscopes, or the legs under a long skirt.
            var from=skin.sharedMesh; var mesh=UnityEngine.Object.Instantiate(from); mesh.name=who.name; var at=from.vertices.Select(v=>skin.transform.TransformPoint(v)).ToArray(); var uv=from.uv; var looks=new System.Collections.Generic.List<Material>(); var parts=new System.Collections.Generic.List<int[]>();
            float size=who.body.Contains("Child")?.82f:1;
            for(int i=0;i<from.subMeshCount;i++)
            {
                string kind=skin.sharedMaterials[i].name.ToLowerInvariant(); if(kind.Contains("stetoskop") || kind.Contains("glasses")) continue; kind=kind.Contains("opacity")?"hair":kind.Contains("head")?"head":"body"; var t=from.GetTriangles(i); var keep=new System.Collections.Generic.List<int>();
                for(int k=0;k<t.Length;k+=3)
                {
                    var middle=(uv[t[k]]+uv[t[k+1]]+uv[t[k+2]])/3; middle.x=Mathf.Repeat(middle.x,1); middle.y=Mathf.Repeat(middle.y,1); if(kind=="head" && who.bare.Any(r=>r.Contains(middle))) continue;
                    var p=(at[t[k]]+at[t[k+1]]+at[t[k+2]])/3; if(kind=="body" && who.skirt>=0 && p.y<.90f*size && p.y>.40f*size && Mathf.Abs(p.x)<.33f*size) continue;
                    keep.Add(t[k]); keep.Add(t[k+1]); keep.Add(t[k+2]);
                }
                parts.Add(keep.ToArray()); looks.Add(Paint(kind));
            }
            mesh.subMeshCount=parts.Count; for(int i=0;i<parts.Count;i++) mesh.SetTriangles(parts[i],i); AssetDatabase.AddObjectToAsset(mesh,stock);
            var cast=body.AddComponent<DryCreek.Performer>(); cast.animator=body.GetComponent<Animator>(); cast.body=skin;
            var tack=new Tack(skin,skin.sharedMesh.subMeshCount); Wear(tack,who,cast.animator,skin,size,woman);
            if(!tack.Empty) { var worn=tack.Sew("Outfit",gear,out var cloth); cloth.name=who.name+" outfit"; AssetDatabase.AddObjectToAsset(cloth,stock); cast.belt=worn; }
            var headBone=cast.animator.GetBoneTransform(HumanBodyBones.Head); var crown=new GameObject("Hat peg").transform; crown.SetParent(headBone,true); new Tack(skin,skin.sharedMesh.subMeshCount).Feel(new(0,2.4f,headBone.position.z+.01f),Vector3.down,out var scalp,out _); float top=headBone.position.y+(woman?.215f:.225f)*(size<1?.95f:1); crown.SetPositionAndRotation(new(0,Mathf.Min(scalp.y,top),scalp.z),Quaternion.Euler(0,180,0)); cast.crown=crown;
            skin.sharedMesh=mesh; skin.sharedMaterials=looks.ToArray(); int sex=woman?1:0; cast.gaits=known[sex].gaits; cast.acts=known[sex].acts; cast.idle=known[sex].idle; cast.idle.SampleAnimation(body,0);
            PrefabUtility.SaveAsPrefabAsset(body,Made+who.name+".prefab"); Debug.Log($"MEASURE {who.name}: {mesh.triangles.Length/3} faces, scalp {scalp.y:0.000}, head {headBone.position.y:0.000}"); UnityEngine.Object.DestroyImmediate(body);
        }
        AssetDatabase.SaveAssets(); Heads();
    }
    // Sews one or two outfits again without touching anybody else's: -mend "Li Mei,Tobias Reed"
    public static void Mend()
    {
        var args=Environment.GetCommandLineArgs(); int k=Array.IndexOf(args,"-mend"); var names=(k<0?"Li Mei,Tobias Reed,Cal Jessup":args[k+1]).Split(','); var gear=AssetDatabase.LoadAssetAtPath<Material>("Assets/People/Rocketbox/gear.mat");
        foreach(var who in Cast.Where(c=>names.Contains(c.name)))
        {
            var body=(GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+who.body+".fbx")); var skin=body.GetComponentInChildren<SkinnedMeshRenderer>(); var tack=new Tack(skin,skin.sharedMesh.subMeshCount);
            Wear(tack,who,body.GetComponent<Animator>(),skin,who.body.Contains("Child")?.82f:1,who.body.Contains("Female")); tack.Sew("Outfit",gear,out var cloth); cloth.name=who.name+" outfit";
            var worn=AssetDatabase.LoadAllAssetsAtPath("Assets/People/Rocketbox/Folk.asset").OfType<Mesh>().First(m=>m.name==cloth.name); worn.Clear(); worn.vertices=cloth.vertices; worn.normals=cloth.normals; worn.tangents=cloth.tangents; worn.colors32=cloth.colors32; worn.uv=cloth.uv; worn.boneWeights=cloth.boneWeights; worn.bindposes=cloth.bindposes; worn.triangles=cloth.triangles; worn.RecalculateBounds(); EditorUtility.SetDirty(worn); UnityEngine.Object.DestroyImmediate(body); Debug.Log($"MEASURE mended {who.name}, {worn.vertexCount} of {cloth.vertexCount} points, {worn.bounds}");
        }
        AssetDatabase.SaveAssets();
    }
    // Measures every head where a hat sits, above the ears, so that no two people have to share a size.
    [MenuItem("People/Measure heads")] public static void Heads()
    {
        foreach(var id in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Resources/People"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(id); var whole=PrefabUtility.LoadPrefabContents(path); var cast=whole.GetComponent<DryCreek.Performer>();
            if(cast && cast.crown)
            {
                var skin=cast.body; var baked=new Mesh(); skin.BakeMesh(baked,true); var at=baked.vertices; float wide=0,fore=0,aft=0;
                for(int s=0;s<baked.subMeshCount;s++) if(skin.sharedMaterials[s].name.EndsWith("head")) foreach(int i in baked.GetIndices(s))
                {
                    var p=cast.crown.InverseTransformPoint(skin.transform.TransformPoint(at[i])); if(p.y<-.10f || p.y>-.05f) continue;
                    if(p.y<-.09f) { fore=Mathf.Min(fore,p.z); continue; } wide=Mathf.Max(wide,Mathf.Abs(p.x)*2); fore=Mathf.Min(fore,p.z); aft=Mathf.Max(aft,p.z);
                }
                cast.skull=new(Mathf.Clamp(wide,.145f,.200f),Mathf.Clamp(fore,-.120f,-.085f),Mathf.Clamp(aft,.090f,.112f)); PrefabUtility.SaveAsPrefabAsset(whole,path);
                Debug.Log($"MEASURE {cast.name}: head {wide*100:0.0} wide, {fore*100:0.0}..{aft*100:0.0}; hat for {cast.skull*100}"); UnityEngine.Object.DestroyImmediate(baked);
            }
            PrefabUtility.UnloadPrefabContents(whole);
        }
        AssetDatabase.SaveAssets();
    }
    static string Short(string n)=>n.StartsWith("idle_look")?"look":n.StartsWith("idle")?"idle":n=="gestic_talk_neutral_01"?"talk1":n=="gestic_talk_neutral_02"?"talk2":n=="gestic_talk_relaxed_01"?"talk3":n.StartsWith("gestic_listen")?"listen":n.StartsWith("sit_chair")?"sit":n.StartsWith("sit_table")?"table":n=="work_table"?"work":n=="work_mid"?"busy":n.StartsWith("news")?"read":n.StartsWith("drink")?"drink":"wave";

    static void Wear(Tack tack,Outfit who,Animator a,SkinnedMeshRenderer skin,float size,bool woman)
    {
        int Bone(HumanBodyBones b)=>Array.IndexOf(skin.bones,a.GetBoneTransform(b)); Vector3 At(HumanBodyBones b)=>a.GetBoneTransform(b).position;
        int hips=Bone(HumanBodyBones.Hips),right=Bone(HumanBodyBones.RightUpperLeg),left=Bone(HumanBodyBones.LeftUpperLeg),rightShin=Bone(HumanBodyBones.RightLowerLeg),leftShin=Bone(HumanBodyBones.LeftLowerLeg); var head=new BoneWeight{boneIndex0=Bone(HumanBodyBones.Head),weight0=1};
        float waist=(woman?1.045f:.985f)*size,deep=0; tack.Feel(new(0,waist,.6f),Vector3.back,out var fore,out _); tack.Feel(new(0,waist,-.6f),Vector3.forward,out var aft,out _); deep=(fore.z+aft.z)*.5f;
        // Cloth from the waist goes with the hips at the top and with the legs further down.
        BoneWeight Hang(Vector3 p)
        {
            float down=Mathf.InverseLerp(.93f*size,.30f*size,p.y),side=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.10f,.10f,p.x/size)),leg=down*.80f,shin=Mathf.InverseLerp(.52f*size,.06f*size,p.y)*.55f; bool r=side>.5f;
            var b=new BoneWeight{boneIndex0=hips,weight0=1-leg,boneIndex1=right,weight1=leg*side*(1-(r?shin:0)),boneIndex2=left,weight2=leg*(1-side)*(1-(r?0:shin)),boneIndex3=r?rightShin:leftShin}; b.weight3=1-b.weight0-b.weight1-b.weight2; return b;
        }
        var reach=new System.Collections.Generic.Dictionary<(int,int),float>();
        float Body(float angle,float y) { int i=Mathf.RoundToInt(angle/(Mathf.PI/24)),j=Mathf.RoundToInt(y/size/.03f); if(!reach.TryGetValue((i,j),out var d)) { float q=i*Mathf.PI/24; var way=new Vector3(Mathf.Sin(q),0,Mathf.Cos(q)); var o=new Vector3(0,j*.03f*size,deep)+way*.40f; d=tack.Feel(o,-way,out var hit,out _)?Mathf.Min(.30f*size,.40f-Vector3.Distance(o,hit)):0; reach[(i,j)]=d; } return d; }
        float Round(float angle,float y) { float best=0; for(int k=-2;k<=2;k++) best+=Body(angle+k*.131f,y)*(k==0?.34f:Mathf.Abs(k)==1?.22f:.11f); return best; }
        Vector3 Spot(float angle,float y,float r)=>new(Mathf.Sin(angle)*r,y,deep+Mathf.Cos(angle)*r);
        const float turn=2*Mathf.PI; float hem=.035f*size;
        float Skirt(float angle,float y)
        {
            float t=Mathf.InverseLerp(waist,hem,y),r=Round(angle,waist)+.012f,c=Mathf.Cos(angle),wide=(.285f+.02f*Mathf.Abs(Mathf.Sin(angle))+(c<0?.055f*c*c:-.015f*c*c))*size*who.full;
            float bell=Mathf.Lerp(r,wide,Mathf.Pow(Mathf.Sin(t*Mathf.PI*.5f),.92f)*.62f+t*.38f)+(c<0?.035f*c*c*Mathf.Sin(Mathf.Clamp01(t*3.2f)*Mathf.PI)*who.full:0); if(y>.62f*size) bell=Mathf.Max(bell,Round(angle,y)+.014f);
            return bell+t*size*(.012f*Mathf.Sin(angle*11+1.3f)+.008f*Mathf.Sin(angle*17+.4f+t*2));
        }
        float Fold(float angle,float t)=>.94f+t*(.13f*Mathf.Sin(angle*11+2.0f)+.08f*Mathf.Sin(angle*17+1.1f+t*2));
        if(who.skirt>=0)
        {
            Tack.Ink=who.skirt; tack.Sheet(72,22,(u,v)=>{ float q=u*turn,y=Mathf.Lerp(waist,hem,v); var p=Spot(q,y,Skirt(q,y)); return (p,Fold(q,v)*(v>.955f?.80f:v>.93f?1.08f:1),Hang(p)); });
            Tack.Ink=who.sash>=0?who.sash:who.apron>=0?who.apron:who.skirt; tack.Sheet(48,5,(u,v)=>{ float q=u*turn,y=Mathf.Lerp(waist+.028f*size,waist-.030f*size,v); var p=Spot(q,y,Mathf.Max(Round(q,y),Skirt(q,Mathf.Min(y,waist)))+.004f+.007f*Mathf.Sin(v*Mathf.PI)); return (p,.80f+.30f*Mathf.Sin(v*Mathf.PI),Hang(p)); });
        }
        if(who.apron>=0)
        {
            Tack.Ink=who.apron; float low=(woman?.20f:.60f)*size,half=woman?1.02f:.92f; float Outer(float q) { float best=0; for(int k=-3;k<=3;k++) for(float y=waist-.24f;y<=waist;y+=.03f) best=Mathf.Max(best,Body(q+k*.131f,y)); return best; }
            var outer=new System.Collections.Generic.Dictionary<int,float>(); float Far(float q) { int i=Mathf.RoundToInt(q/.05f); if(!outer.TryGetValue(i,out var d)) outer[i]=d=Outer(i*.05f); return d; }
            float Tube(float q,float y) => woman?Skirt(q,y)+.010f:Mathf.Lerp(Round(q,waist)+.018f,Far(q)+.026f+.012f*Mathf.InverseLerp(waist,low,y),Mathf.Clamp01((waist-y)/.05f));
            tack.Sheet(26,16,(u,v)=>{ float q=Mathf.Lerp(-half,half,u)*(1-.14f*Mathf.Pow(v,6)),y=Mathf.Lerp(waist+.01f,low,v); var p=Spot(q,y,Tube(q,y)+.004f*Mathf.Sin(q*9)*v); return (p,(1+.05f*Mathf.Sin(q*9+.6f)*v)*(v>.97f || u<.03f || u>.97f?.80f:1),Hang(p)); });
            if(!woman) tack.Sheet(48,3,(u,v)=>{ float q=u*turn,y=waist+.012f-.024f*v; var p=Spot(q,y,Round(q,y)+.021f); return (p,.82f,Hang(p)); });
            if(who.bib)
            {
                float high=(woman?1.30f:1.33f)*size; tack.Drape(14,12,size<1?.021f:.015f,(u,v)=>{ float x=Mathf.Lerp(-1,1,u)*Mathf.Lerp(.095f,.135f,v)*size; return (x,Mathf.Lerp(high,waist-.01f,v),u<.04f || u>.96f || v<.04f?.80f:1); });
                foreach(int s in new[]{-1,1}) tack.Drape(2,8,.011f,(u,v)=>(s*(.082f+.012f*(1-v)*0)*size+(u-.5f)*.022f,Mathf.Lerp(high+.13f*size,high-.01f,v),.86f));
            }
        }
        if(who.tails>=0)
        {
            Tack.Ink=who.tails; const float gap=.42f; tack.Sheet(48,14,(u,v)=>{ float q=Mathf.Lerp(gap+.10f*v,turn-gap-.10f*v,u),y=Mathf.Lerp(waist-.02f,.52f,v),r=Mathf.Max(Round(q,.97f),Mathf.Max(Round(q,.88f),y>.70f?Round(q,y):0))+.013f+.035f*v+.006f*v*Mathf.Sin(q*8); var p=Spot(q,y,r); return (p,(.95f+.10f*v*Mathf.Sin(q*8+.6f))*(Mathf.Abs(u-.5f)<.006f?.7f:1),Hang(p)); });
        }
        if(who.scalp>=0)
        {
            // Two were modelled with nothing under their caps.
            Tack.Ink=who.scalp; var skull=At(HumanBodyBones.Head)+new Vector3(0,woman?.100f:.108f,woman?.010f:.012f); var half=woman?new Vector3(.079f,.112f,.098f):new Vector3(.080f,.112f,.100f);
            // Combed back from the brow, and long enough behind to meet the hair they do have.
            float Lock(float q,float v)=>1+(.011f*Mathf.Sin(q*23+Mathf.Sin(q*5)*2)+.007f*Mathf.Sin(q*41+1.7f))*Mathf.Sin(Mathf.Min(1,v*1.6f)*Mathf.PI*.5f);
            tack.Sheet(168,18,(u,v)=>{ float q=u*turn,back=Mathf.SmoothStep(0,1,Mathf.Clamp01(-Mathf.Cos(q)*1.8f)),h=v*Mathf.PI*(.56f+.17f*back),low=Mathf.Max(0,h-Mathf.PI*.5f),r=(low>0?1-.10f*low:Mathf.Sin(h))*Lock(q,v); return (skull+new Vector3(r*Mathf.Sin(q)*half.x,Mathf.Cos(h)*half.y,r*Mathf.Cos(q)*half.z),1+.30f*Mathf.Sin(q*23+Mathf.Sin(q*5)*2)*v+.18f*Mathf.Sin(q*41+1.7f),head); });
            if(woman) tack.Sheet(72,16,(u,v)=>{ float q=u*turn,h=v*Mathf.PI,twist=q*9+v*7,r=Mathf.Sin(h)*(1+.030f*Mathf.Sin(twist)); return (skull+new Vector3(r*Mathf.Sin(q)*.037f,.004f+r*Mathf.Cos(q)*-.034f,-half.z-.012f+Mathf.Cos(h)*.028f),1+.35f*Mathf.Sin(twist),head); });
        }
        var neck=At(HumanBodyBones.Neck);
        if(who.scarf>=0)
        {
            Tack.Ink=who.scarf; float y=neck.y+(woman?.022f:.030f); var axis=new Vector2(0,neck.z+(woman?.022f:.012f)); float Tip(float q)=>-.030f*Mathf.Cos(q); float Crease(float q,int r)=>.0035f*Mathf.Sin(q*7+r*1.3f)+.002f*Mathf.Sin(q*13-r);
            tack.Band(axis,.17f,44,new[]{(y-.030f,.004f,.70f),(y-.026f,.013f,.92f),(y-.010f,.019f,1.08f),(y+.006f,.017f,.88f),(y+.014f,.020f,1.06f),(y+.028f,.014f,1.0f),(y+.034f,.004f,.60f)},Tip,Crease);
            tack.Drape(18,12,.013f,(u,v)=>{ float half=.095f*(1-v)+.004f,x=Mathf.Lerp(-half,half,u); return (x,y-.035f-.130f*v+.012f*Mathf.Abs(u-.5f)*(1-v),(1.0f+.14f*Mathf.Sin(u*19+v*3)*(1-v*.5f))*(v>.93f || u<.04f || u>.96f?.75f:1)); });
        }
        if(who.bow>=0)
        {
            Tack.Ink=who.bow; float y=neck.y-(woman?.028f:.034f); tack.Feel(new(0,y,.5f),Vector3.back,out var throat,out var b); var o=throat+Vector3.forward*.012f;
            foreach(int s in new[]{-1,1}) tack.Sheet(6,4,(u,v)=>{ float x=.004f+u*.042f,h=(.008f+.013f*Mathf.Sqrt(u))*(1-2*v); return (o+new Vector3(s*x,h-.004f*u,.004f*Mathf.Sin(u*Mathf.PI)-.010f*u),.85f+.25f*Mathf.Sin(v*Mathf.PI)+.1f*Mathf.Sin(u*9),b); });
            tack.Solid(o+new Vector3(0,0,.003f),new(.012f,.014f,.009f),Quaternion.identity,Tack.Dyed(.8f),b);
        }
        Tack.Ink=-1;
        if(who.star) { tack.Feel(new(-.095f,1.335f,.5f),Vector3.back,out var chest,out var b); tack.Star(chest+Vector3.forward*.003f,new Vector3(-.25f,.10f,1).normalized,.027f,Tack.Plain(0xd9b45a),b); }
        if(who.glasses)
        {
            Vector3 l=Vector3.zero,r=Vector3.zero; foreach(var t in skin.bones) { if(t.name.EndsWith("LEye")) l=t.position; if(t.name.EndsWith("REye")) r=t.position; } var wire=Tack.Plain(0xc09a4c); float z=Mathf.Max(l.z,r.z)+.028f;
            foreach(var e in new[]{l,r}) { tack.Ring(new(e.x,e.y-.003f,z),.0195f,.0165f,.0010f,wire,head); float s=Mathf.Sign(e.x); tack.Solid(new(s*.069f,e.y+.002f,z-.045f),new(.0016f,.0016f,.092f),Quaternion.Euler(0,-s*4,0),wire,head); tack.Solid(new(s*(Mathf.Abs(e.x)+.029f),e.y+.002f,z),new(.020f,.0016f,.0016f),Quaternion.identity,wire,head); }
            tack.Solid(new(0,l.y+.002f,z+.001f),new(.022f,.0018f,.0018f),Quaternion.identity,wire,head);
        }
    }

    // What a bone belongs to: 1 hand, 2 forearm, 3 upper arm, 4 trunk, 5 hips, 6 thigh, 7 shin, 8 foot, 9 head.
    static byte Limb(string n)
    {
        n=n.ToLowerInvariant();
        if(n.Contains("hand") || n.Contains("finger")) return 1; if(n.Contains("forearm")) return 2; if(n.Contains("upperarm")) return 3;
        if(n.Contains("clavicle") || n.Contains("spine") || n.Contains("neck")) return 4; if(n.Contains("pelvis")) return 5; if(n.Contains("thigh")) return 6;
        if(n.Contains("calf")) return 7; if(n.Contains("foot") || n.Contains("toe")) return 8; return 9;
    }

    // For the painter: which part of the body, and which point on it, every spot of a picture ends up on.
    public static void Map()
    {
        const int size=1024; Directory.CreateDirectory(Scratch);
        foreach(var path in AssetDatabase.FindAssets("t:Model",new[]{Folder.TrimEnd('/')}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p))
        {
            var body=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); var name=Path.GetFileNameWithoutExtension(path); var a=body.GetComponent<Animator>(); var skins=body.GetComponentsInChildren<SkinnedMeshRenderer>();
            Vector3 B(HumanBodyBones b)=>a.GetBoneTransform(b)?a.GetBoneTransform(b).position:Vector3.zero;
            Debug.Log($"MEASURE {name} human {a.avatar && a.avatar.isHuman && a.avatar.isValid} skins {skins.Length} "+string.Join(" | ",skins.Select(r=>r.name+" "+string.Join(",",Enumerable.Range(0,r.sharedMesh.subMeshCount).Select(i=>r.sharedMaterials[i].name+":"+r.sharedMesh.GetSubMesh(i).indexCount/3))))+$" head {B(HumanBodyBones.Head):0.00} neck {B(HumanBodyBones.Neck):0.00} hips {B(HumanBodyBones.Hips):0.00} knee {B(HumanBodyBones.LeftLowerLeg):0.00} hand {B(HumanBodyBones.LeftHand):0.00} top {skins.Max(r=>r.bounds.max.y):0.00}");
            foreach(var r in skins) for(int sub=0;sub<r.sharedMesh.subMeshCount;sub++)
            {
                string mat=r.sharedMaterials[sub].name.ToLowerInvariant(); string kind=mat.Contains("opacity")?"opacity":mat.Contains("head")?"head":"body"; if(kind=="opacity" || mat.Contains("glasses") || mat.Contains("stetoskop")) continue;
                var m=r.sharedMesh; var turn=r.transform.localToWorldMatrix; var at=m.vertices.Select(v=>turn.MultiplyPoint3x4(v)).ToArray(); var uv=m.uv; var pull=m.boneWeights; var limb=r.bones.Select(b=>Limb(b.name)).ToArray(); var t=m.GetTriangles(sub);
                var spot=new float[size*size*4];
                for(int i=0;i<t.Length;i+=3)
                {
                    Vector2 p=uv[t[i]]*size,q=uv[t[i+1]]*size,s=uv[t[i+2]]*size; float det=(q.x-p.x)*(s.y-p.y)-(s.x-p.x)*(q.y-p.y); if(Mathf.Abs(det)<1e-6f) continue;
                    var tally=new float[10]; for(int j=0;j<3;j++) { var w=pull[t[i+j]]; tally[limb[w.boneIndex0]]+=w.weight0; tally[limb[w.boneIndex1]]+=w.weight1; tally[limb[w.boneIndex2]]+=w.weight2; tally[limb[w.boneIndex3]]+=w.weight3; } int part=Array.IndexOf(tally,tally.Max());
                    int x0=Mathf.FloorToInt(Mathf.Min(p.x,q.x,s.x))-1,x1=Mathf.CeilToInt(Mathf.Max(p.x,q.x,s.x))+1,y0=Mathf.FloorToInt(Mathf.Min(p.y,q.y,s.y))-1,y1=Mathf.CeilToInt(Mathf.Max(p.y,q.y,s.y))+1;
                    for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++)
                    {
                        float u=((x+.5f-p.x)*(s.y-p.y)-(s.x-p.x)*(y+.5f-p.y))/det,v=((q.x-p.x)*(y+.5f-p.y)-(x+.5f-p.x)*(q.y-p.y))/det; const float e=-.02f; if(u<e || v<e || u+v>1-e) continue;
                        int k=(((size-1-y)%size+size)%size*size+(x%size+size)%size)*4; var w=at[t[i]]*(1-u-v)+at[t[i+1]]*u+at[t[i+2]]*v; spot[k]=w.x; spot[k+1]=w.y; spot[k+2]=w.z; spot[k+3]=part;
                    }
                }
                var bytes=new byte[spot.Length*4]; Buffer.BlockCopy(spot,0,bytes,0,bytes.Length); File.WriteAllBytes($"{Scratch}/{name}_{kind}.raw",bytes);
            }
            UnityEngine.Object.DestroyImmediate(body);
        }
    }
}
