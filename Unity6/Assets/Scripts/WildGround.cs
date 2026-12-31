using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace DryCreek
{
    // Thousands of trees, rocks and bushes stand on the uncleared ranch. Until somebody lays an axe to one it is drawn
    // together with its neighbors, a patch of ground at a time, with a light version of each patch for a distance.
    public sealed partial class RanchView
    {
        const int Patch=10;
        sealed class Thicket
        {
            public Vector3 middle; public Task<Growing[]> work; public bool up;
            public readonly MeshRenderer[] stand=new MeshRenderer[3]; public readonly int[][] corners=new int[3][];
            public Bed bed; public readonly Dictionary<Plot,(int mesh,int from,int count)[]> where=new(); public readonly List<Plot> gone=new();
        }
        // Trees, everything else, and the far version of both.
        sealed class Growing { public Baked shape; public readonly List<Stood> stands=new(); public readonly List<Plot> of=new(); public List<(Plot plot,int from,int count)> parts=new(); }
        readonly List<Thicket> thickets=new(); readonly Dictionary<Plot,(Thicket patch,Obstacle kind)> rooted=new();

        static bool Untouched(Plot p,Obstacle kind) => p.obstacle==kind && p.hits==0 && p.piece==Piece.None && !p.tilled;
        void Sow()
        {
            var beds=new Dictionary<(int,int),List<Plot>>();
            foreach(var p in ranch.plots)
            {
                if(p.obstacle==Obstacle.None || !Untouched(p,p.obstacle)) continue;
                var key=(Mathf.FloorToInt((p.x+RanchLand.Edge)/(float)Patch),Mathf.FloorToInt((p.z-RanchLand.South)/(float)Patch));
                if(!beds.TryGetValue(key,out var bed)) beds[key]=bed=new(); bed.Add(p);
            }
            foreach(var ((x,z),bed) in beds)
            {
                var t=new Thicket{middle=new(-RanchLand.Edge+(x+.5f)*Patch,0,RanchLand.South+(z+.5f)*Patch)}; thickets.Add(t);
                // The work happens in the background, so it goes by a copy that no axe can change.
                var copies=new List<(Plot,Plot)>(); foreach(var p in bed) { rooted[p]=(t,p.obstacle); copies.Add((p,new Plot{x=p.x,z=p.z,obstacle=p.obstacle})); }
                t.work=Task.Run(()=>Grow(copies));
            }
        }
        static Growing[] Grow(List<(Plot,Plot)> bed)
        {
            var all=new Growing[3];
            for(int k=0;k<3;k++)
            {
                var g=all[k]=new Growing(); var points=new List<Vector3>(); var normals=new List<Vector3>(); var colors=new List<Color32>();
                foreach(var (plot,copy) in bed)
                {
                    bool tree=Growth.Tree(copy.obstacle) && copy.obstacle!=Obstacle.Stump; if(k<2 && tree!=(k==0)) continue;
                    Model m; if(k<2) m=FarmModels.Tile(copy); else { m=new Model(); GrowthModels.Build(m,copy,true); }
                    // Real things are one lot for the whole patch, near or far.
                    if(k<2 && m.stands!=null) foreach(var s in m.stands) { all[0].stands.Add(new(s.kit,s.at+new System.Numerics.Vector3(copy.x,0,copy.z),s.turn,s.size,s.tone,s.pale)); all[0].of.Add(plot); }
                    var b=Bake(m); if(b==null || b.points.Length==0) continue; var at=new Vector3(copy.x,0,copy.z);
                    g.parts.Add((plot,points.Count,b.points.Length)); foreach(var p in b.points) points.Add(p+at); normals.AddRange(b.normals); colors.AddRange(b.colors);
                }
                if(points.Count==0) continue;
                var order=new int[points.Count]; for(int i=0;i<order.Length;i++) order[i]=i;
                g.shape=Share(new Baked{points=points.ToArray(),normals=normals.ToArray(),colors=colors.ToArray(),triangles=order});
            }
            return all;
        }
        void Raise(Thicket t)
        {
            var all=t.work.Result; t.work=null; t.up=true;
            if(all[0].stands.Count>0) { var o=new GameObject("Wild stand"); o.transform.SetParent(layers[0],false); Furnish(o.transform,all[0].stands.ToArray(),all[0].of.ToArray()); t.bed=bedOf[o.transform][0]; }
            for(int k=0;k<3;k++)
            {
                if(all[k].shape==null) continue;
                foreach(var (plot,from,count) in all[k].parts) { t.where.TryGetValue(plot,out var had); var list=new List<(int,int,int)>(had??System.Array.Empty<(int,int,int)>()){(k,from,count)}; t.where[plot]=list.ToArray(); }
                var mesh=new Mesh{name="Wild ground",hideFlags=HideFlags.DontSave}; Upload(mesh,all[k].shape); meshes.Add(mesh); t.corners[k]=all[k].shape.triangles;
                var stand=Stand("Wild ground",mesh,layers[0],Vector3.zero).GetComponent<MeshRenderer>(); t.stand[k]=stand;
                if(k!=0) continue; var flags=new MaterialPropertyBlock(); flags.SetFloat("_Tree",1); stand.SetPropertyBlock(flags);
            }
            foreach(var p in t.gone) Pull(t,p); t.gone.Clear();
        }
        // Takes one plot's share out of the patch, so it can be drawn on its own or not at all.
        void Pull(Thicket t,Plot p)
        {
            Uproot(t.bed,p); if(!t.where.TryGetValue(p,out var parts)) return; t.where.Remove(p);
            foreach(var (k,from,count) in parts)
            {
                var c=t.corners[k]; for(int i=from;i<from+count;i++) c[i]=0;
                t.stand[k].GetComponent<MeshFilter>().sharedMesh.SetTriangles(c,0,false);
            }
        }
        // True while a plot still looks just as it did when its patch was drawn.
        bool Rooted(Plot p)
        {
            if(!rooted.TryGetValue(p,out var r)) return false; if(Untouched(p,r.kind)) return true;
            rooted.Remove(p); if(r.patch.up) Pull(r.patch,p); else r.patch.gone.Add(p);
            return false;
        }
        void DrawWildGround(Vector3 pos,bool all=false)
        {
            int raised=0; var eye=camera.transform.position;
            foreach(var t in thickets)
            {
                float far=Mathf.Max(0,Mathf.Min(Flat(t.middle,pos),Flat(t.middle,eye)+eye.y)-Patch*.7f);
                if(!t.up) { if(!all && far>36 && (raised>1 || !t.work.IsCompleted)) continue; Raise(t); raised++; }
                bool full=far<(t.stand[0] && t.stand[0].enabled || t.stand[1] && t.stand[1].enabled?44:40);
                for(int k=0;k<3;k++) if(t.stand[k] && t.stand[k].enabled!=(k<2==full)) t.stand[k].enabled=k<2==full;
            }
        }
    }
}
