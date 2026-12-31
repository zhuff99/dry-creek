using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Cuts belts, boots and bandanas to fit a body: the shape is found by feeling for the surface, and every point then moves
// with the same bones as the cloth underneath it. Points painted with alpha 1 take the dye, those with 0 keep their colour.
sealed class Tack
{
    readonly SkinnedMeshRenderer on; readonly Vector3[] at; readonly int[] faces; readonly BoneWeight[] pull; readonly Matrix4x4 back;
    readonly List<Vector3> points=new(); readonly List<Color32> paint=new(); readonly List<BoneWeight> weights=new(); readonly List<int> index=new();

    public Tack(SkinnedMeshRenderer body,int parts)
    {
        on=body; var m=body.sharedMesh; var turn=body.transform.localToWorldMatrix; back=turn.inverse;
        at=m.vertices.Select(v=>turn.MultiplyPoint3x4(v)).ToArray(); pull=m.boneWeights; faces=Enumerable.Range(0,parts).SelectMany(i=>m.GetTriangles(i)).ToArray();
    }
    // The first surface along a ray, and the bones that carry it.
    public bool Feel(Vector3 from,Vector3 way,out Vector3 hit,out BoneWeight bones)
    {
        float best=99; int near=0;
        for(int i=0;i<faces.Length;i+=3)
        {
            Vector3 a=at[faces[i]],e=at[faces[i+1]]-a,f=at[faces[i+2]]-a,p=Vector3.Cross(way,f); float det=Vector3.Dot(e,p); if(Mathf.Abs(det)<1e-9f) continue;
            var s=from-a; float u=Vector3.Dot(s,p)/det; if(u<0 || u>1) continue; var q=Vector3.Cross(s,e); float v=Vector3.Dot(way,q)/det; if(v<0 || u+v>1) continue;
            float t=Vector3.Dot(f,q)/det; if(t<0 || t>=best) continue; best=t; near=u>.5f?faces[i+1]:v>.5f?faces[i+2]:faces[i];
        }
        hit=from+way*best; bones=pull[near]; return best<99;
    }
    // Set, everything is painted this colour for good instead of taking the dye.
    public static int Ink=-1;
    public static Color32 Dyed(float shade) { if(Ink>=0) { byte C(int shift)=>(byte)Mathf.Clamp((Ink>>shift&255)*shade,0,255); return new(C(16),C(8),C(0),0); } return Dye(shade); }
    static Color32 Dye(float shade) { byte v=(byte)Mathf.Clamp(128*shade,0,255); return new(v,v,v,255); }
    public static Color32 Plain(int rgb) => new((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,0);

    // A band round a limb or the waist. Each row is a height, how far it stands off, and its shade.
    public void Band(Vector2 axis,float far,int around,(float y,float off,float shade)[] rows,Func<float,float> tilt=null,Func<float,int,float> fold=null,float smooth=1,Func<BoneWeight,float,BoneWeight> tie=null)
    {
        int start=points.Count; int n=around+1;
        for(int r=0;r<rows.Length;r++)
        {
            var reach=new float[around]; var bones=new BoneWeight[around]; var (y,off,shade)=rows[r];
            for(int i=0;i<around;i++)
            {
                float a=i*2*Mathf.PI/around; var way=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)); var from=new Vector3(axis.x,y+(tilt?.Invoke(a)??0),axis.y)+way*far;
                reach[i]=Feel(from,-way,out var hit,out bones[i])?far-Vector3.Distance(from,hit):0;
            }
            for(int pass=0;pass<3;pass++) { var old=(float[])reach.Clone(); for(int i=0;i<around;i++) { float side=(old[(i+1)%around]+old[(i+around-1)%around])*.5f; reach[i]=old[i]<.02f?side:Mathf.Max(old[i],Mathf.Lerp(old[i],side,smooth)); } }
            for(int i=0;i<n;i++)
            {
                int k=i%around; float a=k*2*Mathf.PI/around,o=reach[k]+off+(fold?.Invoke(a,r)??0); var p=new Vector3(axis.x+Mathf.Sin(a)*o,y+(tilt?.Invoke(a)??0),axis.y+Mathf.Cos(a)*o);
                points.Add(p); paint.Add(Dyed(shade*(.94f+.12f*Mathf.PerlinNoise(a*3+y*31,y*40)))); weights.Add(tie==null?bones[k]:tie(bones[k],y));
            }
        }
        for(int r=0;r+1<rows.Length;r++) for(int i=0;i<around;i++) { int a=start+r*n+i,b=a+n; index.AddRange(new[]{a,b,a+1,a+1,b,b+1}); }
    }
    // A sleeve of leather around a limb, with its own shape.
    public void Pipe((float y,float wide,float deep,float back,float shade)[] rows,Func<float,Vector2> axis,int around,Func<float,float,float> lift,Func<float,BoneWeight> bones)
    {
        int start=points.Count,n=around+1;
        foreach(var (y,wide,deep,set,shade) in rows) for(int i=0;i<n;i++)
        {
            float a=(i%around)*2*Mathf.PI/around; var c=axis(y); points.Add(new(c.x+Mathf.Sin(a)*wide,y+lift(a,y),c.y+set+Mathf.Cos(a)*deep));
            bool seam=y>.1f && Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(a*Mathf.Rad2Deg,0))-90)<3; paint.Add(Dyed(shade*(seam?.72f:.93f+.14f*Mathf.PerlinNoise(a*2.4f+5,y*26)))); weights.Add(bones(y));
        }
        for(int r=0;r+1<rows.Length;r++) for(int i=0;i<around;i++) { int a=start+r*n+i,b=a+n; index.AddRange(new[]{a,b,a+1,a+1,b,b+1}); }
    }
    // Cloth laid against the front of the chest.
    public void Drape(int across,int down,float off,Func<float,float,(float x,float y,float shade)> cut)
    {
        int start=points.Count,n=across+1; var lost=new List<int>();
        for(int j=0;j<=down;j++) for(int i=0;i<=across;i++)
        {
            var (x,y,shade)=cut(i/(float)across,j/(float)down); if(!Feel(new(x,y,.5f),Vector3.back,out var hit,out var bones) || hit.z<-.06f) lost.Add(points.Count);
            points.Add(hit+Vector3.forward*off); paint.Add(Dyed(shade)); weights.Add(bones);
        }
        // Where the coat hangs open there is nothing to lie on. The cloth goes straight across from whatever is nearest.
        var held=Enumerable.Range(start,n*(down+1)).Except(lost).ToArray();
        foreach(int i in lost) { int by=held.OrderBy(k=>((Vector2)points[k]-(Vector2)points[i]).sqrMagnitude).First(); points[i]=new(points[i].x,points[i].y,points[by].z); weights[i]=weights[by]; }
        for(int j=0;j<down;j++) for(int i=0;i<across;i++) { int a=start+j*n+i,b=a+n; index.AddRange(new[]{a,b,a+1,a+1,b,b+1}); }
    }
    // Cloth that hangs by itself.
    public void Sheet(int across,int down,Func<float,float,(Vector3 p,float shade,BoneWeight b)> cut)
    {
        int start=points.Count,n=across+1;
        for(int j=0;j<=down;j++) for(int i=0;i<=across;i++) { var (p,shade,b)=cut(i/(float)across,j/(float)down); points.Add(p); paint.Add(Dyed(shade)); weights.Add(b); }
        for(int j=0;j<down;j++) for(int i=0;i<across;i++) { int a=start+j*n+i,b=a+n; index.AddRange(new[]{a,b,a+1,a+1,b,b+1}); }
    }
    // Wire bent round in a ring, for spectacles.
    public void Ring(Vector3 middle,float wide,float tall,float thick,Color32 color,BoneWeight bones)
    {
        const int n=20,m=5; int start=points.Count;
        for(int i=0;i<=n;i++) for(int j=0;j<=m;j++) { float a=i*2*Mathf.PI/n,b=j*2*Mathf.PI/m; var way=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0); points.Add(middle+new Vector3(way.x*wide,way.y*tall,0)+(way*Mathf.Cos(b)+Vector3.forward*Mathf.Sin(b))*thick); paint.Add(color); weights.Add(bones); }
        for(int i=0;i<n;i++) for(int j=0;j<m;j++) { int a=start+i*(m+1)+j,b=a+m+1; index.AddRange(new[]{a,b,a+1,a+1,b,b+1}); }
    }
    // A lawman's star, flat on the cloth.
    public void Star(Vector3 middle,Vector3 way,float size,Color32 color,BoneWeight bones)
    {
        var turn=Quaternion.LookRotation(way); int k=points.Count; points.Add(middle+way*.007f); paint.Add(color); weights.Add(bones);
        for(int i=0;i<10;i++) { float a=i*Mathf.PI/5,r=i%2==0?size:size*.42f; points.Add(middle+turn*new Vector3(Mathf.Sin(a)*r,Mathf.Cos(a)*r,.002f)); paint.Add(color); weights.Add(bones); }
        for(int i=0;i<10;i++) index.AddRange(new[]{k,k+1+i,k+1+(i+1)%10});
    }
    public bool Empty=>points.Count==0;
    // A solid piece that is fixed to the bones given.
    public void Solid(Vector3 middle,Vector3 size,Quaternion turn,Color32 color,BoneWeight bones)
    {
        foreach(var axis in new[]{Vector3.right,Vector3.up,Vector3.forward}) foreach(int s in new[]{-1,1})
        {
            Vector3 n=axis*s,u=new(axis.z,axis.x,axis.y),v=Vector3.Cross(n,u); int k=points.Count;
            foreach(var (a,b) in new[]{(-1,-1),(1,-1),(1,1),(-1,1)}) { points.Add(middle+turn*Vector3.Scale(size*.5f,n+u*a+v*b)); paint.Add(color); weights.Add(bones); }
            index.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
    }
    // A tube through ovals, for a holster or a cartridge.
    public void Tube((Vector3 at,float wide,float deep,Color32 color)[] rings,Quaternion turn,BoneWeight bones,int sides=14,bool capped=true)
    {
        int start=points.Count,n=sides+1;
        foreach(var (c,w,d,color) in rings) for(int i=0;i<n;i++) { float a=(i%sides)*2*Mathf.PI/sides; points.Add(c+turn*new Vector3(Mathf.Sin(a)*w,0,Mathf.Cos(a)*d)); paint.Add(color); weights.Add(bones); }
        for(int r=0;r+1<rings.Length;r++) for(int i=0;i<sides;i++) { int a=start+r*n+i,b=a+n; index.AddRange(new[]{a,b,a+1,a+1,b,b+1}); }
        if(capped) foreach(int r in new[]{0,rings.Length-1}) for(int i=1;i+1<sides;i++) index.AddRange(new[]{start+r*n,start+r*n+i,start+r*n+i+1});
    }

    public SkinnedMeshRenderer Sew(string name,Material material,out Mesh mesh)
    {
        mesh=new Mesh{name=name}; mesh.SetVertices(points.Select(p=>back.MultiplyPoint3x4(p)).ToList()); mesh.SetColors(paint); mesh.SetUVs(0,points.Select(p=>new Vector2(p.x,p.y)).ToList()); mesh.boneWeights=weights.ToArray(); mesh.SetTriangles(index,0);
        mesh.bindposes=on.sharedMesh.bindposes;
        // Faces look away from the middle of whatever they go round, whichever way they were laid.
        mesh.RecalculateNormals(); mesh.tangents=Enumerable.Repeat(new Vector4(1,0,0,1),points.Count).ToArray(); mesh.RecalculateBounds();
        var obj=new GameObject(name); obj.transform.SetParent(on.transform.parent,false); obj.transform.SetLocalPositionAndRotation(on.transform.localPosition,on.transform.localRotation); obj.transform.localScale=on.transform.localScale;
        var r=obj.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh=mesh; r.bones=on.bones; r.rootBone=on.rootBone; r.sharedMaterial=material; r.localBounds=on.localBounds; r.updateWhenOffscreen=false;
        points.Clear(); paint.Clear(); weights.Clear(); index.Clear(); return r;
    }
}
