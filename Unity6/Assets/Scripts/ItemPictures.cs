using System.Collections.Generic;
using UnityEngine;

namespace DryCreek
{
    // Photographs each carried item once, so the pack matches the world.
    public partial class RanchGame
    {
        const int PhotoLayer=31, PhotoSize=144;
        readonly List<Texture2D> photos=new();
        bool pictured;

        void PictureItems()
        {
            pictured=true;
            var rig=new GameObject("Item camera"){hideFlags=HideFlags.HideAndDontSave};
            var lens=rig.AddComponent<Camera>();
            lens.enabled=false; lens.orthographic=true; lens.cullingMask=1<<PhotoLayer;
            lens.clearFlags=CameraClearFlags.SolidColor; lens.backgroundColor=Color.clear;
            lens.allowHDR=false; lens.nearClipPlane=.1f; lens.farClipPlane=20;
            var film=new RenderTexture(PhotoSize,PhotoSize,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){antiAliasing=8};
            lens.targetTexture=film;
            lens.transform.SetPositionAndRotation(new Vector3(0,0,-10),Quaternion.identity);
            var before=RenderTexture.active;
            for(int i=1;i<icons.Length;i++)
            {
                var item=(Tool)i;
                var subject=view.Make("Item",ItemModels.Icon(item),Vector3.zero,view.World,5);
                subject.gameObject.layer=PhotoLayer;
                // Long tools lie across the frame. Everything else sits at a slight angle.
                bool tool_=item!=Tool.None && item<=Tool.Saw && item!=Tool.Corn && item!=Tool.Beans && item!=Tool.Water;
                subject.rotation=item==Tool.Water?Quaternion.Euler(-14,68,0):tool_?Quaternion.Euler(0,0,-44)*Quaternion.Euler(0,item==Tool.Hoe?38:72,0):
                    item==Tool.Wood?Quaternion.Euler(-22,34,0):Quaternion.Euler(-20,24,0);
                var mesh=subject.GetComponent<MeshFilter>().sharedMesh.vertices;
                // Tight bounds of the turned mesh, not its box.
                Vector3 low=Vector3.one*99,high=-low;
                foreach(var v in mesh) { var at=subject.TransformPoint(v); low=Vector3.Min(low,at); high=Vector3.Max(high,at); }
                if(mesh.Length>0) subject.position-=(low+high)*.5f;
                lens.orthographicSize=Mathf.Max(.1f,Mathf.Max(high.x-low.x,high.y-low.y)*.53f);
                lens.Render();
                RenderTexture.active=film;
                var photo=new Texture2D(PhotoSize,PhotoSize,TextureFormat.RGBA32,true){name=item+" picture",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
                photo.ReadPixels(new Rect(0,0,PhotoSize,PhotoSize),0,0);
                // Keep the old icon if the graphics device could not take the picture.
                bool seen=photo.GetPixel(PhotoSize/2,PhotoSize/2).a>0 || System.Array.Exists(photo.GetPixels32(),c=>c.a>0);
                view.Discard(subject);
                if(!seen) { Destroy(photo); continue; }
                photo.Apply(true);
                photos.Add(photo); icons[i]=photo;
            }
            RenderTexture.active=before;
            lens.targetTexture=null;
            DestroyImmediate(rig);
            film.Release(); Destroy(film);
        }
    }
}
