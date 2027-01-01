using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DryCreek
{
    // Horses and cattle with one skin over a skeleton. Their legs move as Eadweard Muybridge photographed them in 1887:
    // the joints were measured off his plates, picture by picture, and Tools/herd turned them into the tables read here.
    public sealed partial class RanchView
    {
        sealed class Breed
        {
            public string[] bone; public int[] above; public Vector3[] at; public Mesh[] mesh=new Mesh[3]; public Matrix4x4[] bind;
            public readonly Dictionary<string,(int bone,Vector3 at)> mark=new(); public Gait[] gaits;
            public int Bone(string name) => Array.IndexOf(bone,name);
        }
        sealed class Gait { public float stride; public float[] height,pitch,neck,head; public Leg[] legs=new Leg[4]; }
        // One leg over one stride, beginning when its hoof lands: how far each bone has swung from standing.
        sealed class Leg { public float land,duty; public int bones; public float[] turn; }
        const int Beats=32;
        static readonly Dictionary<string,Breed> breeds=new(); static readonly Dictionary<string,Material> hides=new();

        static Breed Raise(string name,string gaits)
        {
            if(breeds.TryGetValue(name,out var b) && b.mesh[0]) return b;
            b=breeds[name]=new Breed(); var d=Resources.Load<TextAsset>("Herd/"+name).bytes; int at=4;
            int Int() { at+=4; return BitConverter.ToInt32(d,at-4); } float Num() { at+=4; return BitConverter.ToSingle(d,at-4); }
            string Word() { int n=d[at]; at+=1+n; return System.Text.Encoding.ASCII.GetString(d,at-n,n); } Vector3 Point() => new(Num(),Num(),Num());
            int bones=Int(); b.bone=new string[bones]; b.above=new int[bones]; b.at=new Vector3[bones]; b.bind=new Matrix4x4[bones];
            for(int i=0;i<bones;i++) { b.bone[i]=Word(); b.above[i]=Int(); b.at[i]=Point(); b.bind[i]=Matrix4x4.Translate(-b.at[i]); }
            for(int i=Int();i>0;i--) { string what=Word(); int on=Int(); b.mark[what]=(on,Point()); }
            int levels=Int();
            for(int k=0;k<levels;k++)
            {
                int n=Int(),sheets=Int(); var m=b.mesh[k]=new Mesh{name=name+" "+k,hideFlags=HideFlags.DontSave};
                var points=new Vector3[n]; var faces=new Vector3[n]; var uv=new Vector2[n]; var skin=new BoneWeight[n];
                for(int i=0;i<n;i++)
                {
                    int p=at+i*32; points[i]=new(BitConverter.ToSingle(d,p),BitConverter.ToSingle(d,p+4),BitConverter.ToSingle(d,p+8)); faces[i]=new Vector3((sbyte)d[p+12],(sbyte)d[p+13],(sbyte)d[p+14]).normalized; uv[i]=new(BitConverter.ToSingle(d,p+16),BitConverter.ToSingle(d,p+20));
                    skin[i]=new BoneWeight{boneIndex0=d[p+24],boneIndex1=d[p+25],boneIndex2=d[p+26],boneIndex3=d[p+27],weight0=d[p+28]/255f,weight1=d[p+29]/255f,weight2=d[p+30]/255f,weight3=d[p+31]/255f};
                }
                at+=n*32; m.indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16; m.vertices=points; m.normals=faces; m.uv=uv; m.boneWeights=skin; m.bindposes=b.bind; m.subMeshCount=sheets; int wide=n>65535?4:2;
                for(int j=0;j<sheets;j++) { int count=Int()*3; var t=new int[count]; for(int i=0;i<count;i++) t[i]=wide==4?BitConverter.ToInt32(d,at+i*4):BitConverter.ToUInt16(d,at+i*2); at+=count*wide; m.SetTriangles(t,j,false); }
                m.RecalculateBounds(); m.RecalculateTangents();
            }
            if(gaits==null) return b;
            d=Resources.Load<TextAsset>("Herd/"+gaits).bytes; at=0; b.gaits=new Gait[Int()]; float[] Row(int n) { var r=new float[n]; for(int i=0;i<n;i++) r[i]=Num(); return r; }
            for(int g=0;g<b.gaits.Length;g++)
            {
                var q=b.gaits[g]=new Gait{stride=Num(),height=Row(Beats),pitch=Row(Beats),neck=Row(Beats),head=Row(Beats)};
                for(int i=0;i<4;i++) { var l=q.legs[i]=new Leg{land=Num(),duty=Num(),bones=Int()+1}; l.turn=Row(Beats*l.bones); }
            }
            return b;
        }
        // What a horse in harness wears on its head: the same tack without the saddle.
        static Breed Bridle()
        {
            if(breeds.TryGetValue("Bridle",out var b) && b.mesh[0]) return b;
            var from=Raise("Tack",null); b=breeds["Bridle"]=new Breed{bone=from.bone,above=from.above,at=from.at,bind=from.bind}; int neck=from.Bone("neck2"),ear=from.Bone("earL");
            for(int k=0;k<3 && from.mesh[k];k++)
            {
                var m=b.mesh[k]=UnityEngine.Object.Instantiate(from.mesh[k]); m.hideFlags=HideFlags.DontSave; var skin=m.boneWeights; var p=m.vertices; bool On(int v) { int i=skin[v].boneIndex0; return i>=neck && i<=ear && p[v].z<-1.05f && p[v].y>1.3f; }
                for(int j=0;j<m.subMeshCount;j++) { var t=m.GetTriangles(j); var keep=new List<int>(); for(int i=0;i<t.Length;i+=3) if(On(t[i]) && On(t[i+1]) && On(t[i+2])) { keep.Add(t[i]); keep.Add(t[i+1]); keep.Add(t[i+2]); } m.SetTriangles(keep,j,false); }
            }
            return b;
        }
        // A strap drawn snug round a horse where a slanting cut goes through it. Lean tips the top of the cut backward.
        static readonly Dictionary<string,Vector3[]> girths=new();
        static Vector3[] Around(string name,Vector3 middle,float lean,float low)
        {
            if(girths.TryGetValue(name,out var ring)) return ring; const int n=28; ring=girths[name]=new Vector3[n]; var horse=Raise("Horse","Horse_gaits").mesh[0]; var p=horse.vertices; var hide=horse.GetTriangles(0);
            Vector3 up=new Vector3(0,Mathf.Cos(lean),Mathf.Sin(lean)),out_=Vector3.Cross(Vector3.right,up); var far=new float[n];
            foreach(int v in hide) { var d=p[v]-middle; if(p[v].y<low || Mathf.Abs(Vector3.Dot(d,out_))>.035f) continue; float a=d.x,b=Vector3.Dot(d,up); int i=(int)Mathf.Repeat(Mathf.Round(Mathf.Atan2(a,b)/(2*Mathf.PI)*n),n); far[i]=Mathf.Max(far[i],Mathf.Sqrt(a*a+b*b)); }
            for(int i=0;i<n;i++) { float r=Mathf.Max(far[i],(far[(i+1)%n]+far[(i+n-1)%n])*.5f),t=i*2*Mathf.PI/n; ring[i]=middle+(Vector3.right*Mathf.Sin(t)+up*Mathf.Cos(t))*r; }
            return ring;
        }
        static float Along(float[] a,float t,int wide=1,int k=0)
        {
            t=Mathf.Repeat(t,1)*Beats; int i=(int)t%Beats,j=(i+1)%Beats; t-=Mathf.Floor(t); return a[i*wide+k]+(a[j*wide+k]-a[i*wide+k])*t;
        }

        static Material Hide(string picture,string bumps=null,Color? dye=null,bool hair=false,string mask=null,bool metal=false)
        {
            string key=picture+dye; if(hides.TryGetValue(key,out var m) && m) return m;
            m=hides[key]=new Material(Resources.Load<Shader>("Person")){name=key,hideFlags=HideFlags.DontSave}; Texture2D Get(string n) => Resources.Load<Texture2D>("Herd/"+n);
            m.SetTexture("_BaseMap",Get(picture)); if(bumps!=null) m.SetTexture("_BumpMap",Get(bumps)); m.SetFloat("_Shine",hair?.16f:.07f);
            if(metal) { m.SetTexture("_MaskMap",Get(mask)); m.SetFloat("_Metal",1); return m; }
            m.SetFloat("_Fabric",1); if(hair) { m.SetFloat("_Cutoff",.38f); m.SetTexture("_MaskMap",Texture2D.redTexture); } else if(mask!=null) m.SetTexture("_MaskMap",Get(mask));
            if(dye is Color c) m.SetColor("_Vest",c); m.SetColor("_Boots",Color.black); return m;
        }
        static readonly Color[] manes={new(.27f,.19f,.14f),new(.12f,.105f,.095f),new(.36f,.36f,.37f),new(.72f,.67f,.58f)},blankets={new(.56f,.20f,.15f),new(.20f,.33f,.37f),new(.45f,.16f,.14f),new(.60f,.42f,.20f)};
        static Material[] HorseHide(int coat) => new[]{Hide("Coat"+(coat+1)+"_color","Horse_normal"),Hide("Hair_leaf",null,manes[coat],true)};
        static Material[] Leather(int coat) => new[]{Hide("Saddle_color","Saddle_normal",null,false,"Saddle_mask",true),Hide("Tack_color",null,blankets[coat],false,"Tack_mask")};
        static Material[] CowHide(int coat) => new[]{Hide("Cow"+(coat+1)+"_color"),Hide("CowEye_color")};

        // One animal. Everything it does is how far each bone has turned from standing.
        sealed class Beast
        {
            public readonly Transform root; public readonly Breed kind; readonly Transform[] bone; readonly SkinnedMeshRenderer[] skin=new SkinnedMeshRenderer[3]; readonly float[] turn; readonly Quaternion[] twist;
            readonly int pelvis,loin,back,chest,neck1,neck2,neck3,head,jaw,tail; readonly int[][] legs=new int[4][]; readonly Vector3 middle; readonly float restNeck,restHead,grass;
            readonly float[] share=new float[3]; public float phase,settle; readonly Vector3[] sole=new Vector3[4]; readonly float seed;
            static readonly string[] hind={"femur","tibia","hcannon","hpastern","hhoof"},fore={"scapula","humerus","radius","fcannon","fpastern","fhoof"};

            public Beast(Transform parent,string breed,string gaits,Material[] hide,string tack=null,Material[] gear=null)
            {
                kind=Raise(breed,gaits); root=new GameObject(breed).transform; root.SetParent(parent,false); int n=kind.bone.Length; bone=new Transform[n]; turn=new float[n]; twist=new Quaternion[n]; seed=UnityEngine.Random.value*40;
                for(int i=0;i<n;i++) { bone[i]=new GameObject(kind.bone[i]).transform; int a=kind.above[i]; bone[i].SetParent(a<0?root:bone[a],false); bone[i].localPosition=kind.at[i]-(a<0?Vector3.zero:kind.at[a]); twist[i]=Quaternion.identity; }
                int B(string name) => kind.Bone(name);
                pelvis=B("pelvis"); loin=B("loin"); back=B("back"); chest=B("chest"); neck1=B("neck1"); neck2=B("neck2"); neck3=B("neck3"); head=B("head"); jaw=B("jaw"); tail=B("tail1");
                for(int k=0;k<4;k++) { legs[k]=Array.ConvertAll(k<2?hind:fore,s=>B(s+(k%2==0?"R":"L"))); var h=kind.at[legs[k][^1]]; sole[k]=new(0,-h.y,-.05f); }
                middle=(kind.at[legs[0][0]]+kind.at[legs[2][0]])*.5f; middle.x=0;
                var line=kind.at[head]-kind.at[neck1]; restNeck=Mathf.Atan2(line.y,-line.z); restHead=-.80f; grass=Reach(.045f);
                var fade=root.gameObject.AddComponent<LODGroup>(); var levels=new LOD[3]; var worn=tack==null?null:tack=="Bridle"?Bridle():Raise(tack,null);
                for(int k=0;k<3;k++)
                {
                    Renderer Dress(Breed from,Material[] with,bool body)
                    {
                        var o=new GameObject((body?"Hide ":"Tack ")+k); o.transform.SetParent(root,false); var r=o.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh=from.mesh[k]; r.bones=bone; r.rootBone=bone[back]; r.sharedMaterials=with; r.quality=SkinQuality.Bone4; r.updateWhenOffscreen=false;
                        r.localBounds=new Bounds(new(0,-.35f,0),new(1.5f,2.7f,4.2f)); if(body) skin[k]=r; return r;
                    }
                    var body=Dress(kind,hide,true); levels[k]=new LOD(new[]{.30f,.085f,.008f}[k],worn==null?new[]{body}:new[]{body,Dress(worn,gear,false)});
                }
                fade.SetLODs(levels); fade.RecalculateBounds();
            }
            public void Paint(Material[] hide) { foreach(var r in skin) r.sharedMaterials=hide; }
            public Vector3 Mark(string name) { var (on,at)=kind.mark[name]; return bone[on].TransformPoint(at-kind.at[on]); }
            public Vector3 Near(string name,Vector3 at) { int i=kind.Bone(name); return bone[i].TransformPoint(at-kind.at[i]); }
            public Transform Bone(string name) => bone[kind.Bone(name)];

            // How far the neck must come down for the lips to touch the grass.
            float Reach(float height)
            {
                var lips=kind.mark.TryGetValue("lips",out var m) && kind.bone[0]=="pelvis" && kind.at[head].y<1.2f?(m.at-kind.at[head]).magnitude>.1f?m.at-kind.at[head]:new Vector3(0,-.07f,-.22f):new Vector3(0,-.37f,-.36f);
                float low=0,high=2.5f;
                for(int i=0;i<18;i++)
                {
                    float a=(low+high)*.5f; Vector3 p=kind.at[neck1]; void Go(Vector3 to,Vector3 from,float t) { var v=to-from; p+=new Vector3(0,v.y*Mathf.Cos(t)+v.z*Mathf.Sin(t),-v.y*Mathf.Sin(t)+v.z*Mathf.Cos(t)); }
                    Go(kind.at[neck2],kind.at[neck1],a*.62f); Go(kind.at[neck3],kind.at[neck2],a*.86f); Go(kind.at[head],kind.at[neck3],a); Go(kind.at[head]+lips,kind.at[head],a*.52f);
                    if(p.y>height) low=a; else high=a;
                }
                return low;
            }

            public void Rest() { Array.Clear(turn,0,turn.Length); for(int i=0;i<twist.Length;i++) twist[i]=Quaternion.identity; }
            // A walk, a trot and a gallop, each as strong as its number says.
            public void Step(float walk,float trot,float run,float speed,float effort,float dt,float air=0,float rise=0)
            {
                Rest(); var gaits=kind.gaits; share[0]=walk; share[1]=gaits.Length>1?trot:0; share[2]=gaits.Length>2?run:0; if(gaits.Length==1) share[0]=1;
                float sum=share[0]+share[1]+share[2],stride=0,pace=0; for(int g=0;g<gaits.Length;g++) { share[g]/=sum; stride+=share[g]*gaits[g].stride; pace+=share[g]*(g==0?.86f:g==1?1.36f:1.92f); }
                float size=Mathf.Max(.2f,root.lossyScale.y); speed/=size; float reach=Mathf.Clamp(Mathf.Sqrt(speed/(stride*pace)),.62f,1.12f);
                phase=Mathf.Repeat(phase+dt*speed*(1-air)/(stride*reach),1); float amount=effort*reach*(1-air);
                // Where the three gaits stand in the stride when each leg lands, so one passes into the next without a stumble.
                float height=0,tip=0,neck=0,nod=0,first=0;
                for(int g=0;g<gaits.Length;g++) { if(share[g]<=0) continue; float t=phase-Early(g); height+=share[g]*Along(gaits[g].height,t); tip+=share[g]*Along(gaits[g].pitch,t); neck+=share[g]*Along(gaits[g].neck,t); nod+=share[g]*Along(gaits[g].head,t); }
                float under=0,held=0;
                for(int k=0;k<4;k++)
                {
                    float duty=0,land=0; first=float.NaN;
                    for(int g=0;g<gaits.Length;g++) { if(share[g]<=0) continue; var l=gaits[g].legs[k]; duty+=share[g]*l.duty; float a=l.land+Early(g); if(float.IsNaN(first)) first=a; land+=share[g]*(first+Mathf.Repeat(a-first+.5f,1)-.5f); }
                    float own=Mathf.Repeat(phase-land,1); bool down=own<duty; int n=legs[k].Length;
                    for(int j=0;j<n;j++)
                    {
                        float a=0; for(int g=0;g<gaits.Length;g++) { if(share[g]<=0) continue; var l=gaits[g].legs[k]; float t=down?own/duty*l.duty:l.duty+(own-duty)/(1-duty)*(1-l.duty); a+=share[g]*Along(l.turn,t,l.bones,j); }
                        turn[legs[k][j]]=a*amount;
                    }
                    if(down) held+=Mathf.Sin(own/duty*Mathf.PI);
                }
                // Over a jump the forelegs fold, and the hind legs trail and then gather.
                if(air>0) for(int k=0;k<4;k++)
                {
                    var l=legs[k]; float late=k%2*.12f;
                    if(k<2) { float trail=Mathf.Clamp(rise,-1,1); turn[l[0]]=Mathf.Lerp(turn[l[0]],-.35f-.55f*trail+late,air); turn[l[1]]=Mathf.Lerp(turn[l[1]],-.55f-.35f*trail,air); turn[l[2]]=Mathf.Lerp(turn[l[2]],-.25f-.5f*trail,air); turn[l[3]]=turn[l[4]]=Mathf.Lerp(turn[l[3]],-.9f-.4f*trail,air); }
                    else { float fold=.55f+.45f*Mathf.Clamp(rise+.35f,-1,1); turn[l[0]]=Mathf.Lerp(turn[l[0]],.18f*fold,air); turn[l[1]]=Mathf.Lerp(turn[l[1]],.55f*fold,air); turn[l[2]]=Mathf.Lerp(turn[l[2]],.45f+.55f*fold-late,air); turn[l[3]]=Mathf.Lerp(turn[l[3]],.35f-1.75f*fold,air); turn[l[4]]=turn[l[5]]=Mathf.Lerp(turn[l[4]],.2f-2.3f*fold,air); }
                }
                turn[pelvis]=tip*amount; foreach(int i in new[]{loin,back,chest}) turn[i]=turn[pelvis];
                float line=(neck-restNeck)*.75f*effort,face=(nod-restHead)*.7f*effort; if(gaits.Length==1) { line=(neck-Middle(gaits[0].neck))*effort; face=(nod-Middle(gaits[0].head))*effort; }
                turn[neck1]=line*.6f+tip*.4f*amount; turn[neck2]=line*.9f; turn[neck3]=line*1.05f; turn[head]=face; foot=held; lift=height*amount; this.air=air; dtNow=dt; under+=0;
            }
            float foot,lift,air,dtNow; static float Middle(float[] a) { float s=0; foreach(float v in a) s+=v; return s/a.Length; }
            // The gaits were photographed on different days, and their first pictures fall at different points of the stride.
            static float Early(int g) => g==0?0:g==1?.243f:.764f;

            public void Head(float down,float side,float up,float chew=0)
            {
                // Lowering a head to graze brings the whole neck down and leaves the face hanging from it.
                float g=grass*down; turn[neck1]=Mathf.Lerp(turn[neck1],-g*.62f,down)+up*.4f; turn[neck2]=Mathf.Lerp(turn[neck2],-g*.86f,down)+up*.7f; turn[neck3]=Mathf.Lerp(turn[neck3],-g,down)+up; turn[head]=Mathf.Lerp(turn[head],-g*.52f,down)+up*.6f;
                var s=Quaternion.Euler(0,side/3.6f,0); twist[neck1]=twist[neck2]=s; twist[neck3]=s; twist[head]=Quaternion.Euler(0,side/3.6f,side*.12f); this.chew=chew;
            }
            float chew;
            public void Ears(float flick) { int l=kind.Bone("earL"),r=kind.Bone("earR"); twist[l]=Quaternion.Euler(flick*.4f,-flick,0); twist[r]=Quaternion.Euler(flick*.4f,flick*.3f,0); }
            public void Tail(float raise,float swish,float bank=0) { for(int i=0;i<5;i++) { turn[tail+i]=-raise*Mathf.Lerp(1,.55f,i/4f); twist[tail+i]=Quaternion.Euler(0,0,swish*(.35f+.25f*i)+bank*.3f); } }
            // Stands it up: turns every bone, then sets the planted hooves on the ground.
            public void Stand(float roll=0,float shut=0)
            {
                float a=turn[pelvis]; var arm=kind.at[pelvis]-middle; float c=Mathf.Cos(a),s=Mathf.Sin(a); var seat=middle+new Vector3(arm.x,c*arm.y-s*arm.z,s*arm.y+c*arm.z); turn[jaw]=turn[head]+shut-chew;
                twist[pelvis]=Quaternion.Euler(0,0,roll);
                for(int i=0;i<bone.Length;i++) { int p=kind.above[i]; float more=turn[i]; if(p>=0) more-=turn[p]; bone[i].localRotation=Quaternion.AngleAxis(more*Mathf.Rad2Deg,Vector3.right)*twist[i]; }
                bone[pelvis].localPosition=seat+Vector3.up*(lift+settle);
                if(air>.02f) { settle=Mathf.MoveTowards(settle,0,dtNow*.6f); return; }
                // The lowest hoof is the one that carries weight.
                float low=9; for(int k=0;k<4;k++) low=Mathf.Min(low,root.InverseTransformPoint(bone[legs[k][^1]].TransformPoint(sole[k])).y);
                float want=settle-low; if(foot<.05f && low>0) want=Mathf.MoveTowards(settle,0,dtNow*.25f);
                float next=Mathf.Clamp(Mathf.Lerp(settle,want,1-Mathf.Exp(-dtNow*(low<0?26:11))),-.16f,.16f); bone[pelvis].localPosition+=Vector3.up*(next-settle); settle=next;
            }
            public void Size(string name,float k) => bone[kind.Bone(name)].localScale=Vector3.one*k;
            public void Hooves() { foot=0; lift=0; air=0; dtNow=1; }
            public void Photo(int layer) { foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.gameObject.layer=layer; r.updateWhenOffscreen=true; var f=new MaterialPropertyBlock(); f.SetFloat("_Mode",5); r.SetPropertyBlock(f); } }
            public float Seed => seed;
        }

        // ---- Cattle ----
        readonly Beast[] cattle=new Beast[3]; readonly float[] cowPace=new float[3],cowDown=new float[3];
        static readonly int[] cowCoats={1,0,2};
        Transform NewCow(int pen,Transform parent) { cattle[pen]=new Beast(parent,"Cow","Cow_gaits",CowHide(cowCoats[pen])); return cattle[pen].root; }
        // A calf is not a small cow: it has no horns yet, and a big head.
        void GrowCow(int pen,bool adult,float age)
        {
            var c=cattle[pen]; float horn=adult?1:Mathf.Clamp(age*.09f,.02f,.5f); c.Size("hornL",horn); c.Size("hornR",horn); c.Size("udder",adult?1:.12f); c.Size("head",adult?1:1.16f); c.Size("neck1",adult?1:.94f);
        }
        void MoveCow(int pen,float speed,bool graze,float love,float dt)
        {
            var c=cattle[pen]; float t=Time.time+c.Seed; cowPace[pen]=Mathf.MoveTowards(cowPace[pen],Mathf.Clamp01(speed*3),dt*3); cowDown[pen]=Mathf.MoveTowards(cowDown[pen],graze && love<=0?1:0,dt*.75f); float down=Mathf.SmoothStep(0,1,cowDown[pen]),still=1-cowPace[pen];
            c.Step(1,0,0,speed,cowPace[pen],dt); float look=Mathf.PerlinNoise(t*.17f,c.Seed)-.5f;
            c.Head(down,look*58*still*(1-down*.7f)+Mathf.Sin(t*.7f)*9*down,Mathf.Sin(t*1.1f)*.03f*still+love*.28f,(.06f+.06f*Mathf.Sin(t*5.5f))*still); c.Ears(Mathf.Max(0,Mathf.Sin(t*1.7f)*Mathf.Sin(t*.61f)-.45f)*80);
            c.Tail(0,Mathf.Sin(t*1.9f)*Mathf.Max(0,Mathf.Sin(t*.47f))*26); c.Stand();
        }
        internal Transform Sitter(string animal,Transform parent,int layer)
        {
            var other=Pose(animal,parent,layer); if(other) return other;
            var b=animal=="cow"?new Beast(parent,"Cow","Cow_gaits",CowHide(0)):new Beast(parent,"Horse","Horse_gaits",HorseHide(0),"Tack",Leather(0)); b.Rest(); b.Hooves(); b.Stand(0,.1f); b.Photo(layer); return b.root;
        }
    }
}
