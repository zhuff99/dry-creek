using System.Collections.Generic;
using UnityEngine;

namespace DryCreek
{
    // Photographs each carried item once, so the pack matches the world.
    public partial class RanchGame
    {
        public const int PhotoLayer=31; const int PhotoSize=144;
        readonly List<Texture2D> photos=new();
        bool pictured;

        readonly Texture2D[,] edges=new Texture2D[3,4];
        static int EdgeRow(Tool t) => t==Tool.Axe?0:t==Tool.Pick?1:t==Tool.Scythe?2:-1;
        Texture2D Icon(Tool item) => Icon(item,state.Level(item));
        Texture2D Icon(Tool item,int level)
        {
            int row=EdgeRow(item);
            return row>=0 && edges[row,level]?edges[row,level]:icons[(int)item];
        }

        void PictureItems()
        {
            pictured=true;
            Pictures(take =>
            {
                for(int i=1;i<icons.Length;i++)
                {
                    var item=(Tool)i; if(Garment.Of(item)!=null) continue;
                    // Long tools lie across the frame. Everything else sits at a slight angle.
                    bool tool_=item!=Tool.None && item<=Tool.Saw && item!=Tool.Corn && item!=Tool.Beans && item!=Tool.Water;
                    var turn=item==Tool.Rod?Quaternion.Euler(0,0,-44)*Quaternion.Euler(0,80,0):item is Tool.Trout or Tool.Rainbow?Quaternion.Euler(-12,68,0)*Quaternion.Euler(0,0,0):item==Tool.Water?Quaternion.Euler(-14,68,0):tool_?Quaternion.Euler(0,0,-44)*Quaternion.Euler(0,item==Tool.Hoe?38:72,0):
                        KitchenRecipe.For(item)!=null?Quaternion.Euler(-41,19,0):
                        item==Tool.Wood?Quaternion.Euler(-22,34,0):Quaternion.Euler(-20,24,0);
                    int row=EdgeRow(item);
                    for(int level=1;row>=0 && level<=RanchState.BestLevel(item);level++) edges[row,level]=take(ItemModels.Edge(ItemModels.Icon(item),item,level),turn);
                    var photo=row>=0?edges[row,1]:take(ItemModels.Icon(item),turn);
                    // Keep the old icon if the graphics device could not take the picture.
                    if(photo) icons[i]=photo;
                }
            });
        }

        // Sets up a small studio, lends out its camera, and packs it away again.
        void Pictures(System.Action<System.Func<Model,Quaternion,Texture2D>> session,int PhotoSize=RanchGame.PhotoSize)
        {
            var rig=new GameObject("Item camera"){hideFlags=HideFlags.HideAndDontSave};
            var lens=rig.AddComponent<Camera>();
            lens.enabled=false; lens.orthographic=true; lens.cullingMask=1<<PhotoLayer;
            lens.clearFlags=CameraClearFlags.SolidColor; lens.backgroundColor=Color.clear;
            lens.allowHDR=false; lens.nearClipPlane=.1f; lens.farClipPlane=20;
            var film=new RenderTexture(PhotoSize,PhotoSize,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=8};
            lens.targetTexture=film;
            lens.transform.SetPositionAndRotation(new Vector3(0,0,-10),Quaternion.identity);
            var before=RenderTexture.active;
            session(Take);
            RenderTexture.active=before;
            lens.targetTexture=null;
            DestroyImmediate(rig);
            film.Release(); Destroy(film);

            Texture2D Take(Model model,Quaternion turn)
            {
                var subject=view.Make("Item",model,Vector3.zero,view.World,5);
                subject.gameObject.layer=PhotoLayer;
                var sitter=model.animal==null?null:view.Sitter(model.animal,subject,PhotoLayer);
                subject.rotation=turn;
                var mesh=sitter?new[]{(part:sitter,points:sitter.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.vertices)}:System.Array.ConvertAll(subject.GetComponentsInChildren<MeshFilter>(),f=>(part:f.transform,points:f.sharedMesh.vertices));
                // Tight bounds of the turned mesh, not its box.
                Vector3 low=Vector3.one*99,high=-low;
                foreach(var (part,points) in mesh) foreach(var v in points) { var at=part.TransformPoint(v); low=Vector3.Min(low,at); high=Vector3.Max(high,at); }
                if(high.x>=low.x) subject.position-=(low+high)*.5f;
                lens.orthographicSize=Mathf.Max(.1f,Mathf.Max(high.x-low.x,high.y-low.y)*.53f);
                lens.Render();
                RenderTexture.active=film;
                var photo=new Texture2D(PhotoSize,PhotoSize,TextureFormat.RGBA32,true){name="Picture",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
                photo.ReadPixels(new Rect(0,0,PhotoSize,PhotoSize),0,0);
                bool seen=photo.GetPixel(PhotoSize/2,PhotoSize/2).a>0 || System.Array.Exists(photo.GetPixels32(),c=>c.a>0);
                view.Discard(subject);
                if(!seen) { Destroy(photo); return null; }
                photo.Apply(true);
                photos.Add(photo);
                return photo;
            }
        }
    }
}
