using UnityEngine;

namespace DryCreek
{
    // The revolver you see in the hand and in the holster: a real one, with its own pictures of steel and walnut.
    public sealed partial class RanchView
    {
        Mesh[] steel; Material gunmetal;
        public static void LoadGuns() => Sidearm.Load(Resources.Load<TextAsset>("Guns/Peacemaker").bytes);

        // One part of it, on its pin.
        Transform Forge(string name,int part,Transform parent,Vector3 at)
        {
            if(steel==null)
            {
                LoadGuns(); steel=new Mesh[Sidearm.Parts.Length];
                Texture2D Picture(string n)=>Resources.Load<Texture2D>("Guns/Peacemaker_"+n);
                gunmetal=new Material(Resources.Load<Shader>("Person")){name="Gunmetal",hideFlags=HideFlags.DontSave}; materials.Add(gunmetal);
                gunmetal.SetTexture("_BaseMap",Picture("color")); gunmetal.SetTexture("_BumpMap",Picture("normal")); gunmetal.SetTexture("_MaskMap",Picture("mask")); gunmetal.SetFloat("_Metal",1); gunmetal.SetFloat("_Shine",.12f);
            }
            if(!steel[part])
            {
                var p=Sidearm.Parts[part]; int n=p.points.Length/8; var points=new Vector3[n]; var normals=new Vector3[n]; var uv=new Vector2[n];
                for(int i=0;i<n;i++) { int k=i*8; points[i]=new(p.points[k],p.points[k+1],p.points[k+2]); normals[i]=new(p.points[k+3],p.points[k+4],p.points[k+5]); uv[i]=new(p.points[k+6],p.points[k+7]); }
                var m=steel[part]=new Mesh{name="Peacemaker "+part,hideFlags=HideFlags.DontSave,vertices=points,normals=normals,uv=uv}; m.SetTriangles(p.corners,0); m.RecalculateTangents(); meshes.Add(m);
            }
            var o=new GameObject(name); o.transform.SetParent(parent,false); o.transform.localPosition=at; o.AddComponent<MeshFilter>().sharedMesh=steel[part]; o.AddComponent<MeshRenderer>().sharedMaterial=gunmetal; return o.transform;
        }
        static Vector3 On(System.Numerics.Vector3 p) => new(p.X,p.Y,p.Z);
        // Frame, cylinder and hammer together, for a gun that is only carried.
        Transform Forge(string name,Transform parent,Vector3 at)
        {
            var gun=Forge(name,0,parent,at); Forge("Cylinder",1,gun,On(Sidearm.DrumPin)); Forge("Hammer",2,gun,On(Sidearm.HammerPin)); return gun;
        }
    }
}
