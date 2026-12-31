using System;
using UnityEngine;

namespace DryCreek
{
    // Puts the rancher's clothes on: out in the world, and on the figure that stands beside the pack.
    public sealed partial class RanchView
    {
        // The pieces somebody is made of. Two of anything are the right one, then the left.
        const int Trunk=0,Face=1,Brim=2,Lashes=3,Sheath=4,Tail=5,Sleeve=6,Forearm=8,Thigh=10,Shin=12,Foot=14,Pieces=16;
        static readonly string[] pieceNames={"Cowboy","Head","Hat","Eyelids","Holstered revolver","Coat tails","Sleeve 0","Sleeve 1","Forearm 0","Forearm 1","Thigh 0","Thigh 1","Shin 0","Shin 1","Boot 0","Boot 1"};

        sealed class Figure
        {
            public Transform root; public readonly Transform[] part=new Transform[Pieces];
            public Tool[] wearing,wanted; public (string key,Func<Model> build)[] cloth; public readonly Transform[] hem=new Transform[2]; public bool saddled; public Human person; public Renderer[] old; public Transform gun; public Mesh hatted;
        }
        Figure doll; float dollAt; Camera mirror; RenderTexture glass;
        // The figure as last drawn by Mirror.
        public Texture Reflection => glass;

        // Every piece is named by the clothes that change its shape, so nothing is sculpted twice.
        static (string key,Func<Model> build)[] Cut(Tool[] worn)
        {
            var k=Garment.Dress(worn); var cloth=new (string,Func<Model>)[Pieces];
            void Piece(int i,Func<Model> build,params Worn[] by) { string key="Rancher "+pieceNames[i]; foreach(var slot in by) key+=" "+(int)worn[(int)slot]; cloth[i]=(key,build); }
            Piece(Trunk,()=>Figures.Coat(Figures.Body(k)),Worn.Shirt,Worn.Vest,Worn.Trousers,Worn.Scarf,Worn.Belt);
            Piece(Face,()=>Figures.Head(k)); Piece(Lashes,()=>Figures.Lids(k));
            if(k.hat!=Townsfolk.Hat.None) Piece(Brim,()=>Figures.Hat(k),Worn.Hat,Worn.Scarf);
            Piece(Sheath,()=>Figures.Coat(Figures.Grip(k)),Worn.Vest);
            if(k.wear is Wear.Sack or Wear.Frock) Piece(Tail,()=>Figures.Coat(Figures.Skirt(k)),Worn.Vest);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                Piece(Sleeve+i,()=>Figures.SleeveModel(k,s,1),Worn.Shirt,Worn.Vest); Piece(Forearm+i,()=>Figures.SleeveModel(k,s,2),Worn.Shirt,Worn.Vest);
                Piece(Thigh+i,()=>Figures.LegModel(k,s,1),Worn.Trousers,Worn.Boots); Piece(Shin+i,()=>Figures.LegModel(k,s,2),Worn.Trousers,Worn.Boots); Piece(Foot+i,()=>Figures.LegModel(k,s,3),Worn.Trousers,Worn.Boots);
            }
            return cloth;
        }

        Figure Assemble(Transform on,Tool[] worn,int mode=0)
        {
            var f=new Figure{root=on}; var look=Figures.Rancher;
            void Part(int i,Vector3 at,Transform parent) => f.part[i]=Stand(pieceNames[i],null,parent,at,mode);
            Part(Trunk,Vector3.zero,on); Part(Face,Vector3.up*Figures.HeadJoint,f.part[Trunk]); Part(Brim,Vector3.zero,f.part[Face]); Part(Lashes,Vector3.zero,f.part[Face]); Part(Sheath,Vector3.zero,f.part[Trunk]);
            f.part[Face].localScale=Biped.HeadSize(look);
            f.part[Lashes].gameObject.SetActive(false);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                Part(Sleeve+i,new(s*Figures.ArmX(look),Figures.Shoulder,0),f.part[Trunk]); Part(Forearm+i,new(0,-Figures.Reach,0),f.part[Sleeve+i]);
                Part(Thigh+i,new(s*Figures.LegX,Figures.Waist,0),on); Part(Shin+i,new(0,-Figures.Upper,0),f.part[Thigh+i]); Part(Foot+i,new(0,-Figures.Lower,0),f.part[Shin+i]);
            }
            // Coat tails are cloth: still at the waist, and going along with the legs further down.
            var cloth=new GameObject(pieceNames[Tail]).AddComponent<SkinnedMeshRenderer>(); cloth.transform.SetParent(on,false); f.part[Tail]=cloth.transform;
            cloth.sharedMaterial=materials[mode]; for(int i=0;i<2;i++) { f.hem[i]=new GameObject("Coat hem "+i).transform; f.hem[i].SetParent(f.part[Thigh+i],false); }
            cloth.bones=new[]{f.part[Trunk],f.hem[0],f.hem[1]}; cloth.rootBone=f.part[Trunk]; cloth.localBounds=new Bounds(new(0,.45f,0),Vector3.one*1.6f); cloth.quality=SkinQuality.Bone4;
            Dress(f,worn,true); return f;
        }
        // In the saddle the knees are wide apart, so the cloth goes over them from the belt down.
        static void Drape(Figure f,bool saddle)
        {
            f.saddled=saddle; var (key,build)=f.cloth[Tail]; if(build==null) return;
            var mesh=Stock(key,build); string wide=key+" saddle";
            if(saddle) { if(!stock.TryGetValue(wide,out var over) || !over) { over=UnityEngine.Object.Instantiate(mesh); over.name=wide; over.hideFlags=HideFlags.DontSave; over.bindposes=new Matrix4x4[0]; stock[wide]=over; } mesh=over; }
            Hang(mesh,saddle?.80f:.775f,saddle?.735f:.606f); f.part[Tail].GetComponent<SkinnedMeshRenderer>().sharedMesh=mesh;
            foreach(var hem in f.hem) { hem.localScale=saddle?new Vector3(1.40f,1,1.30f):Vector3.one; hem.localPosition=saddle?new Vector3(0,.022f,0):Vector3.zero; }
        }
        static void Hang(Mesh mesh,float still,float loose)
        {
            if(mesh.bindposes.Length>0) return;
            var at=mesh.vertices; var pull=new BoneWeight[at.Length];
            for(int i=0;i<at.Length;i++)
            {
                float down=.97f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(still,loose,at[i].y)),left=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.09f,.09f,at[i].x));
                pull[i]=new BoneWeight{boneIndex0=0,weight0=1-down,boneIndex1=1,weight1=down*(1-left),boneIndex2=2,weight2=down*left};
            }
            mesh.boneWeights=pull; mesh.bindposes=new[]{Matrix4x4.identity,Matrix4x4.Translate(-new Vector3(-Figures.LegX,Figures.Waist,0)),Matrix4x4.Translate(-new Vector3(Figures.LegX,Figures.Waist,0))};
        }

        static bool Same(Tool[] a,Tool[] b)
        {
            if(a==null || b==null) return false;
            for(int i=0;i<a.Length;i++) if(a[i]!=b[i]) return false;
            return true;
        }
        // New clothes are sculpted off to one side, and go on together once all of them are ready.
        static bool Dress(Figure f,Tool[] worn,bool now=false)
        {
            if(Same(worn,f.wearing)) return true;
            if(!Same(worn,f.wanted))
            {
                f.wanted=(Tool[])worn.Clone(); f.cloth=Cut(f.wanted);
                foreach(var (key,build) in f.cloth) if(build!=null) Sculpt(key,build);
            }
            if(!now) foreach(var (key,build) in f.cloth) if(build!=null && sculpting.TryGetValue(key,out var task) && !task.IsCompleted) return false;
            for(int i=0;i<Pieces;i++)
            {
                var (key,build)=f.cloth[i];
                if(i==Tail) Drape(f,f.saddled);
                else if(build!=null) f.part[i].GetComponent<MeshFilter>().sharedMesh=Stock(key,build);
                if(i==Brim || i==Tail) f.part[i].gameObject.SetActive(build!=null);
            }
            f.wearing=f.wanted; if(f.person!=null) f.person.Dress(f.wearing); return true;
        }
        // True once the rancher in the world has everything on.
        public bool Dressed => Same(ranch.worn,cowboy.wearing);
        void DressRancher()
        {
            Dress(cowboy,ranch.worn); skeleton.Refresh(); if(cowboy.saddled!=riding) Drape(cowboy,riding);
            bool carried=!gunShown && ranch.Armed; if(sheathed.gameObject.activeSelf!=carried) sheathed.gameObject.SetActive(carried);
        }

        // Draws the figure in these clothes, turned this far. It is only in the world while its picture is taken.
        public bool Mirror(Tool[] worn,float turned)
        {
            if(doll==null)
            {
                var stand=new GameObject("Mirror").transform; stand.SetParent(root,false);
                doll=Assemble(stand,worn,5); if(human!=null && Embody(doll,worn)!=null) { foreach(var r in doll.person.skin) foreach(var m in r.sharedMaterials) m.SetFloat("_Mode",5); var shown=new Material(gunmetal){hideFlags=HideFlags.DontSave}; shown.SetFloat("_Mode",5); materials.Add(shown); foreach(var r in doll.gun.GetComponentsInChildren<Renderer>()) r.sharedMaterial=shown; if(!human.Shown) Swap(doll,false); } foreach(var t in stand.GetComponentsInChildren<Transform>(true)) t.gameObject.layer=RanchGame.PhotoLayer;
                for(int i=0;i<2;i++) { int s=2*i-1; doll.part[Thigh+i].localRotation=Quaternion.Euler(0,s*-5,s*1.5f); }
                stand.gameObject.SetActive(false);
                mirror=new GameObject("Mirror camera").AddComponent<Camera>(); mirror.transform.SetParent(root,false); mirror.transform.SetPositionAndRotation(new(0,.90f,-10),Quaternion.identity);
                mirror.enabled=false; mirror.orthographic=true; mirror.orthographicSize=1.025f; mirror.cullingMask=1<<RanchGame.PhotoLayer; mirror.clearFlags=CameraClearFlags.SolidColor;
                mirror.backgroundColor=new Color(.70f,.55f,.39f); mirror.allowHDR=false; mirror.nearClipPlane=.1f; mirror.farClipPlane=20;
                glass=new RenderTexture(420,756,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){name="Mirror",antiAliasing=4,hideFlags=HideFlags.DontSave}; mirror.targetTexture=glass;
            }
            bool on=Dress(doll,worn); float breath=Mathf.Sin(Time.time*1.9f);
            doll.root.localRotation=Quaternion.Euler(-5,turned,0);
            doll.part[Trunk].localPosition=Vector3.up*breath*.004f; doll.part[Face].localRotation=Quaternion.Euler(breath*1.4f,Mathf.Sin(Time.time*.43f)*5,0);
            doll.part[Lashes].gameObject.SetActive(Blinking(Time.time+1.7f));
            for(int i=0;i<2;i++) { int s=2*i-1; doll.part[Sleeve+i].localRotation=Quaternion.Euler(3+breath,0,s*(9+breath*.6f)); doll.part[Forearm+i].localRotation=Quaternion.Euler(11,0,0); }
            bool slung=worn[(int)Worn.Sidearm]!=Tool.None && worn[(int)Worn.Belt]!=Tool.None; doll.part[Sheath].gameObject.SetActive(slung); if(doll.gun) doll.gun.gameObject.SetActive(slung); Settle(doll);
            doll.root.gameObject.SetActive(true); if(doll.person?.Shown==true) { doll.person.Travel(0,0,Mathf.Min(.05f,Time.time-dollAt)); doll.person.Cover(doll.part[Brim]); } dollAt=Time.time; mirror.Render(); doll.root.gameObject.SetActive(false);
            return on;
        }
        void DropMirror() { if(!glass) return; if(mirror) mirror.targetTexture=null; glass.Release(); UnityEngine.Object.Destroy(glass); glass=null; }
    }
}
