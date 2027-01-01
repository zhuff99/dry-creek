using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DryCreek
{
    // Draws every real tree, bush, rock and cactus. There are thousands, but only a few dozen different ones, so the graphics
    // card is handed one list of places for each. Close ones have all their detail and far ones a twentieth of it.
    public sealed partial class RanchView
    {
        const int Levels=3,Lot=400;
        sealed class Sort { public Mesh[] mesh=new Mesh[Levels]; public Material[] skin; public Material[] inside; public float reach,fade; public Vector3 middle; public bool leafy,low; }
        static Sort[] sorts;
        // Everything that came with one model. Its owner says whether it is in the world, and carries it about until it is first drawn.
        sealed class Bed
        {
            public Transform owner; public bool up=true; public Stood[] all; public Plot[] of; public int count;
            public Matrix4x4[] at; public Vector4[] tone; public Vector3[] spot; public float[] wide; public Vector3 middle; public float reach,fade=245; public bool still;
        }
        readonly List<Bed> beds=new(); readonly Dictionary<Transform,List<Bed>> bedOf=new();
        // One order to the graphics card.
        sealed class Load { public readonly Matrix4x4[] at=new Matrix4x4[Lot]; public readonly Vector4[] tone=new Vector4[Lot]; public int n; public readonly MaterialPropertyBlock flags=new(); }
        readonly List<Load>[] loads=new List<Load>[Kits.Count*Levels*2]; readonly int[] filled=new int[Kits.Count*Levels*2];
        readonly Plane[] sides=new Plane[6];
        public int WildDrawn {get; private set;} public long WildFaces {get; private set;}
        static readonly int toneId=Shader.PropertyToID("_Tone");

        // Bark, leaves and second bark for each, by the name of their pictures.
        static readonly (Kit from,Kit to,string bark,string leaf,string limb)[] skins=
        {
            (Kit.Oak1,Kit.Oak1,"OakA","Oak1","OakLimb"),(Kit.Oak2,Kit.Oak2,"OakB","Oak1","OakLimb"),(Kit.Oak3,Kit.Oak3,"OakCLimb","Oak3","OakC"),(Kit.Tall1,Kit.Tall1,"TallLimb","Tall1","Tall"),
            (Kit.Fir1,Kit.Fir3,"Fir","Fir1","Fir"),(Kit.Pine1,Kit.Pine3,"Pine","Pine1","Pine"),(Kit.Snag1,Kit.Snag1,"OakB","Oak1","OakLimb"),(Kit.Snag2,Kit.Snag2,"Pine","Pine1","Pine"),(Kit.Snag3,Kit.Snag3,"OakCLimb","Oak3","OakC"),
            (Kit.Bush1,Kit.Bush6,"Bush","Bush1","Bush")
        };
        // The scans were made in different light. These bring each to about the same brightness, by the measured middle of its picture.
        static readonly Dictionary<string,float> gains=new()
        {
            ["OakA"]=2.0f,["OakB"]=2.1f,["OakC"]=1.7f,["OakCLimb"]=1.3f,["OakLimb"]=1.25f,["Pine"]=3.4f,["Fir"]=2.8f,["Tall"]=3.4f,["TallLimb"]=3.2f,["Bush"]=2.2f,["Log1"]=4.2f,["Log2"]=1.8f,["Cactus1"]=1.25f,["Pear1"]=1.15f,
            ["Rock1"]=1.7f,["Rock2"]=2.3f,["Rock3"]=1.7f,["Rock4"]=1.6f,["Rock5"]=.75f,["Rock6"]=1.65f,["Rock7"]=1.5f,["Rock8"]=3.2f
        };
        // Grass, flowers and crops: how bright the picture is made, how far off they are still drawn, how much they take the colour
        // of the ground they grow in, and whether their petals can be given another.
        static readonly (string name,float gain,float fade,float lean,float bloom)[] lows=
        {
            ("Turf",1.9f,46,.72f,0),("Grass",.55f,78,.72f,0),("Weed",1.9f,46,0,0),("Gazania",1.35f,66,0,1),("Ursinia",1.2f,66,0,1),("Posy",1.15f,66,0,1),
            ("Reed",.85f,130,0,0),("Yucca",.52f,130,0,0),("Lily",.95f,90,0,0),("Corn",1.05f,190,0,0),("Bean",1.25f,120,0,0),("Hay",.75f,150,0,0)
        };
        static Texture2D Wild(string name) => Resources.Load<Texture2D>("Wild/"+name);
        // Made things are kept apart from what grew. These were painted rather than photographed, or are darker than the rest.
        static readonly Dictionary<Kit,float> polish=new() { [Kit.Chair]=.62f,[Kit.Bedroll]=.8f,[Kit.Tent]=.8f,[Kit.Sack]=2.1f,[Kit.Wagon]=1.4f };

        // Reads the files once. The things they hold outlive any one view.
        internal static void Unpack()
        {
            if(sorts!=null && sorts[0].mesh[0]) return;
            // A saved material, or the build would leave out the part of the shader that draws many at once.
            var bark=Resources.Load<Material>("Wild/Growing"); var tool=Resources.Load<Shader>("Person"); if(!bark || !Resources.Load<TextAsset>("Wild/Oak1")) return;
            sorts=new Sort[Kits.Count]; var made=new Dictionary<string,Material>();
            Material Skin(string name,bool leaf,bool tree,bool rock)
            {
                string key=name+leaf+tree; if(made.TryGetValue(key,out var m)) return m;
                m=new Material(bark){name="Wild "+key,hideFlags=HideFlags.DontSave,enableInstancing=true}; made[key]=m; m.SetTexture("_BaseMap",Wild(name+(leaf?"_leaf":"_color"))); var bump=leaf?null:Wild(name+"_normal"); if(bump) m.SetTexture("_BumpMap",bump);
                m.SetFloat("_Leaf",leaf?1:0); m.SetFloat("_Tree",tree?1:0); m.SetFloat("_Rock",rock?1:0); m.SetFloat("_Gain",leaf?1.25f:gains.TryGetValue(name,out float g)?g:1); m.SetFloat("_Ever",name.StartsWith("Fir") || name.StartsWith("Pine")?1:0); return m;
            }
            for(int i=0;i<sorts.Length;i++)
            {
                var kit=(Kit)i; var s=sorts[i]=new Sort{leafy=Kits.Leafy(kit)}; Read((Kits.Prop(kit)?"Props/":"Wild/")+kit,s,Kits.Tool(kit) || Kits.Prop(kit));
                var box=s.mesh[0].bounds; s.middle=box.center; s.reach=box.extents.magnitude;
                if(Kits.Low(kit))
                {
                    string family=kit.ToString().TrimEnd('1','2','3','4'); var look=Array.Find(lows,l=>l.name==family); if(!made.TryGetValue(family,out var leaf))
                    {
                        made[family]=leaf=new Material(bark){name="Wild "+family,hideFlags=HideFlags.DontSave,enableInstancing=true}; leaf.SetTexture("_BaseMap",Wild(family+"_leaf")); leaf.SetFloat("_Leaf",1); leaf.SetFloat("_Tree",1); leaf.SetFloat("_Gain",look.gain); leaf.SetFloat("_Low",look.fade); leaf.SetFloat("_Lean",look.lean); leaf.SetFloat("_Bloom",look.bloom);
                    }
                    s.low=true; s.fade=look.fade; s.skin=new[]{leaf,leaf}; continue;
                }
                if(Kits.Prop(kit))
                {
                    var color=Resources.Load<Texture2D>("Props/"+kit+"_color"); var bump=Resources.Load<Texture2D>("Props/"+kit+"_normal"); float gain=polish.TryGetValue(kit,out float g)?g:1.15f;
                    var m=new Material(bark){name="Made "+kit,hideFlags=HideFlags.DontSave,enableInstancing=true}; var r=new Material(tool){name="Made "+kit+" indoors",hideFlags=HideFlags.DontSave};
                    foreach(var q in new[]{m,r}) { q.SetTexture("_BaseMap",color); if(bump) q.SetTexture("_BumpMap",bump); } m.SetFloat("_Gain",gain); r.SetFloat("_Fabric",2); r.SetFloat("_Shine",.05f); s.fade=90+s.reach*70; s.skin=new[]{m,m,m}; s.inside=new[]{r,r,r}; continue;
                }
                if(Kits.Tool(kit))
                {
                    var m=new Material(tool){name=kit.ToString(),hideFlags=HideFlags.DontSave}; m.SetTexture("_BaseMap",Wild(kit+"_color")); m.SetTexture("_BumpMap",Wild(kit+"_normal")); m.SetTexture("_MaskMap",Wild(kit+"_mask")); m.SetFloat("_Metal",1); m.SetFloat("_Shine",.07f); s.skin=new[]{m,m,m}; continue;
                }
                if(!s.leafy && kit is not (Kit.Stump1 or Kit.Stump2)) { var all=Skin(kit.ToString(),false,false,Kits.Rock(kit)); s.skin=new[]{all,all,all}; continue; }
                if(kit is Kit.Stump1 or Kit.Stump2) { var side=Skin(kit==Kit.Stump1?"OakA":"OakB",false,false,false); s.skin=new[]{side,side,Skin("StumpCut",false,false,false)}; continue; }
                foreach(var (from,to,wood,leaf,limb) in skins) if(kit>=from && kit<=to) s.skin=new[]{Skin(wood,false,true,false),Skin(leaf,true,true,false),Skin(limb,false,true,false)};
            }
            Kits.Real=true;
        }
        // Points of 28 bytes: place, facing, colour and where on the picture.
        static void Read(string name,Sort s,bool tool)
        {
            var d=Resources.Load<TextAsset>(name).bytes; int at=8,levels=BitConverter.ToInt32(d,4);
            for(int k=0;k<levels && k<Levels;k++)
            {
                int n=BitConverter.ToInt32(d,at),sheets=BitConverter.ToInt32(d,at+4); at+=8;
                var m=s.mesh[k]=new Mesh{name=name+" "+k,hideFlags=HideFlags.DontSave};
                m.SetVertexBufferParams(n,new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2));
                m.SetVertexBufferData(d,at,0,n*28); at+=n*28; m.indexFormat=n>65535?IndexFormat.UInt32:IndexFormat.UInt16; m.subMeshCount=sheets; int wide=n>65535?4:2;
                for(int j=0;j<sheets;j++)
                {
                    int count=BitConverter.ToInt32(d,at)*3; at+=4; var t=new int[count]; for(int i=0;i<count;i++) t[i]=wide==4?BitConverter.ToInt32(d,at+i*4):BitConverter.ToUInt16(d,at+i*2); at+=count*wide; m.SetTriangles(t,j,false);
                }
                m.RecalculateBounds(); if(tool) { m.normals=m.normals; m.RecalculateTangents(); }
            }
            for(int k=1;k<Levels;k++) if(!s.mesh[k]) s.mesh[k]=s.mesh[k-1];
        }
        static Vector4 Ink(Stood s) { var c=new Color32((byte)(s.tone>>16),(byte)(s.tone>>8),(byte)s.tone,255); var v=Kits.Rock(s.kit) || Kits.Grassy(s.kit) || Kits.Flower(s.kit) && s.pale>0?((Color)c).linear:(Color)c*(255f/128); return new(v.r,v.g,v.b,s.pale); }

        // Hands the real things in a model to whoever draws them. Replaces what its owner had before.
        void Furnish(Transform owner,Stood[] all,Plot[] of=null,int layer=-1)
        {
            if(bedOf.TryGetValue(owner,out var old)) { foreach(var b in old) beds.Remove(b); bedOf.Remove(owner); }
            for(int i=owner.childCount-1;i>=0;i--) { var c=owner.GetChild(i); if(c.name=="Real thing") { c.gameObject.SetActive(false); c.SetParent(null); // Off at once: it is only destroyed when the frame ends.
                 if(Application.isPlaying) UnityEngine.Object.Destroy(c.gameObject); else UnityEngine.Object.DestroyImmediate(c.gameObject); } }
            if(all==null || all.Length==0 || sorts==null) return;
            // Tools move about in somebody's hands, and photographs have a camera of their own, so each is a thing of its own.
            bool indoors=Rooms.Inside(place) && !owner.IsChildOf(layers[0]) && !owner.IsChildOf(layers[(int)Place.Town]);
            if(Kits.Tool(all[0].kit) || layer>=0 || indoors)
            {
                foreach(var s in all)
                {
                    var sort=sorts[(int)s.kit]; var o=new GameObject("Real thing"); o.transform.SetParent(owner,false); o.transform.localPosition=On(s.at); o.transform.localRotation=Quaternion.Euler(0,-s.turn*Mathf.Rad2Deg,0); o.transform.localScale=On(s.size); if(layer>=0) o.layer=layer;
                    o.AddComponent<MeshFilter>().sharedMesh=sort.mesh[0]; var r=o.AddComponent<MeshRenderer>(); var skin=sort.inside??sort.skin; r.sharedMaterials=sort.mesh[0].subMeshCount>1?skin:new[]{skin[0]}; var flags=new MaterialPropertyBlock(); var ink=Ink(s); flags.SetColor("_Wear",new Color(ink.x,ink.y,ink.z)); flags.SetVector(toneId,ink); if(layer>=0) flags.SetFloat(Kits.Tool(s.kit) || sort.inside!=null?"_Mode":"_Photo",5); r.SetPropertyBlock(flags);
                }
                return;
            }
            var plots=bedOf[owner]=new List<Bed>();
            if(of!=null || all.Length<60) plots.Add(new Bed{owner=owner,all=all,of=of,count=all.Length});
            else
            {
                // Grass has small beds of its own, so all of it that is too far off to draw is passed over at once.
                var part=new Dictionary<(int,int,bool),List<Stood>>(); foreach(var s in all) { bool low=Kits.Low(s.kit); float wide=low?14:40; var key=(Mathf.FloorToInt(s.at.X/wide),Mathf.FloorToInt(s.at.Z/wide),low); if(!part.TryGetValue(key,out var list)) part[key]=list=new(); list.Add(s); }
                foreach(var list in part.Values) plots.Add(new Bed{owner=owner,all=list.ToArray(),count=list.Count});
            }
            beds.AddRange(plots);
        }
        static Stood[] Things(Model m) => m.stands?.ToArray();

        static void Settle(Bed b)
        {
            b.still=true; int n=b.count; float fade=0; b.at=new Matrix4x4[n]; b.tone=new Vector4[n]; b.spot=new Vector3[n]; b.wide=new float[n]; var home=b.owner.localToWorldMatrix; Vector3 low=Vector3.one*float.MaxValue,high=-low;
            for(int i=0;i<n;i++)
            {
                var s=b.all[i]; var sort=sorts[(int)s.kit]; var size=On(s.size); var m=b.at[i]=home*Matrix4x4.TRS(On(s.at),Quaternion.Euler(0,-s.turn*Mathf.Rad2Deg,0),size);
                fade=Mathf.Max(fade,sort.low?sort.fade:245); b.tone[i]=Ink(s); b.spot[i]=m.MultiplyPoint3x4(sort.middle); b.wide[i]=Kits.Rock(s.kit) || s.kit is Kit.Log1 or Kit.Log2?size.magnitude:sort.reach*Mathf.Max(size.x,Mathf.Max(size.y,size.z));
                low=Vector3.Min(low,b.spot[i]-Vector3.one*b.wide[i]); high=Vector3.Max(high,b.spot[i]+Vector3.one*b.wide[i]);
            }
            b.middle=(low+high)*.5f; b.reach=(high-low).magnitude*.5f; if(n>0) b.fade=fade;
        }
        // Takes out what grew on one plot.
        static void Uproot(Bed b,Plot p)
        {
            if(b?.of==null) return; int keep=0;
            for(int i=0;i<b.count;i++) if(b.of[i]!=p) { b.of[keep]=b.of[i]; b.all[keep]=b.all[i]; if(b.still) { b.at[keep]=b.at[i]; b.tone[keep]=b.tone[i]; b.spot[keep]=b.spot[i]; b.wide[keep]=b.wide[i]; } keep++; }
            b.count=keep;
        }

        const float Shade=62;
        void DrawBeds()
        {
            if(sorts==null || !camera || !root || !root.gameObject.activeInHierarchy) return;
            Array.Clear(filled,0,filled.Length); WildDrawn=0; WildFaces=0; var eye=camera.transform.position; float zoom=Mathf.Tan(Mathf.Clamp(camera.fieldOfView,10,70)*.5f*Mathf.Deg2Rad)/.45f; GeometryUtility.CalculateFrustumPlanes(camera,sides);
            var sunny=sun?-sun.transform.forward:Vector3.up; bool Seen(Vector3 at,float r) { for(int i=0;i<5;i++) if(sides[i].GetDistanceToPoint(at)<-r) return false; return true; }
            for(int k=beds.Count-1;k>=0;k--)
            {
                var b=beds[k]; if(!b.owner) { beds.RemoveAt(k); bedOf.Remove(b.owner); continue; }
                if(!b.up || b.count==0 || !b.owner.gameObject.activeInHierarchy) continue; if(!b.still) Settle(b);
                float gap=Vector3.Distance(b.middle,eye)-b.reach; if(gap>b.fade) continue; bool look=Seen(b.middle,b.reach),shade=gap<Shade; if(!look && !shade) continue;
                for(int i=0;i<b.count;i++)
                {
                    var at=b.spot[i]; int kit=(int)b.all[i].kit; var sort=sorts[kit]; float r=b.wide[i],far=Vector3.Distance(at,eye); if(sort.fade>0 && far>sort.fade) continue;
                    bool seen=look && Seen(at,r),casts=sort.low?far<8+r*14:far-r<Shade; if(!seen && !casts) continue;
                    float small=far*zoom/r; if(small>300) continue; int level=sort.low?small<9?0:small<25?1:2:sort.leafy?small<7.5f?0:small<24?1:2:small<16?0:small<48?1:2;
                    // A shadow comes from the same leaves you see, or the two would not agree. Out of sight, a rough one will do.
                    if(seen) Take(kit*Levels+level,b,i); if(casts) Take((Kits.Count+kit)*Levels+(seen?level:Mathf.Max(1,level)),b,i);
                }
            }
            for(int k=0;k<filled.Length;k++)
            {
                if(filled[k]==0) continue; bool shade=k>=filled.Length/2; int kit=k/Levels%Kits.Count; var sort=sorts[kit]; var mesh=sort.mesh[k%Levels];
                for(int j=0;j*Lot<filled[k];j++)
                {
                    var load=loads[k][j]; load.n=Mathf.Min(Lot,filled[k]-j*Lot); load.flags.SetVectorArray(toneId,load.tone);
                    for(int part=0;part<mesh.subMeshCount;part++)
                    {
                        int faces=(int)mesh.GetIndexCount(part)/3; if(faces==0) continue; WildFaces+=faces*load.n;
                        var how=new RenderParams(sort.skin[part]){camera=camera,matProps=load.flags,worldBounds=new Bounds(eye,Vector3.one*600),shadowCastingMode=shade?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.Off,receiveShadows=true,layer=0};
                        Graphics.RenderMeshInstanced(how,mesh,part,load.at,load.n);
                    }
                    if(!shade) WildDrawn+=load.n;
                }
            }
            void Take(int k,Bed b,int i)
            {
                int n=filled[k]++; var list=loads[k]??=new(); if(n/Lot>=list.Count) list.Add(new()); var load=list[n/Lot]; load.at[n%Lot]=b.at[i]; load.tone[n%Lot]=b.tone[i];
            }
        }
        void BeforeDrawing(ScriptableRenderContext context,List<Camera> all) { if(camera && all.Contains(camera)) DrawBeds(); }
    }
}
