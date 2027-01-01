# Shared tools for the animals: takes a scan or a rigged model, turns it to face -y with its feet on the ground, paints it,
# gives it joints and movement, and writes the same kind of file as the horses and cattle (Tools/herd).
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/herd')
from kit import *; from mathutils import Vector,Quaternion; from mathutils.kdtree import KDTree
ARG=sys.argv[sys.argv.index('--')+1:]; SRC,OUT=ARG[0],ARG[1]
def smooth(a,b,x): x=np.clip((x-a)/(b-a),0,1); return x*x*(3-2*x)
def verts(m): a=np.empty(len(m.vertices)*3,np.float32); m.vertices.foreach_get('co',a); return a.reshape(-1,3)
class Animal: pass

# ---- bringing one in ----
def turnto(yaw,pitch=0,roll=0): return Matrix.Rotation(math.radians(yaw),4,'Z')@Matrix.Rotation(math.radians(pitch),4,'X')@Matrix.Rotation(math.radians(roll),4,'Y')
def bring(uid,yaw,pitch=0,roll=0,frame=None,rest=False,without=(),turned=None,beside=False):
    """One mesh in its own pose, turned but not yet sized."""
    if not beside: fresh()
    had=set(bpy.context.scene.objects); bpy.ops.import_scene.gltf(filepath=f'{SRC}/{uid}.glb'); sc=bpy.context.scene; a=Animal(); a.uid=uid
    arms=[o for o in sc.objects if o.type=='ARMATURE' and o not in had]; a.arm=arms[0] if arms else None
    if a.arm and rest: a.arm.data.pose_position='REST'
    if frame is not None: sc.frame_set(frame)
    bpy.context.view_layer.update(); dg=bpy.context.evaluated_depsgraph_get(); a.R=turned or turnto(yaw,pitch,roll); new=[]
    for o in list(sc.objects):
        if o in had or o.type!='MESH' or o.name.startswith('Icosphere') or any(w in o.name or any(s.material and w==s.material.name for s in o.material_slots) for w in without) or (rest and a.arm and not o.find_armature()): continue
        m=bpy.data.meshes.new_from_object(o.evaluated_get(dg),preserve_all_data_layers=True,depsgraph=dg); m.transform(a.R@o.matrix_world); n=bpy.data.objects.new('part',m); sc.collection.objects.link(n)
        if a.arm:
            for g in o.vertex_groups: n.vertex_groups.new(name=g.name)
        new.append(n)
    if a.arm: a.restB={b.name:a.R@a.arm.matrix_world@b.matrix_local for b in a.arm.data.bones}; a.up={b.name:b.parent.name if b.parent else None for b in a.arm.data.bones}
    for o in list(sc.objects):
        if o.type=='MESH' and o not in new and o not in had: bpy.data.objects.remove(o)
    bpy.ops.object.select_all(action='DESELECT'); [n.select_set(True) for n in new]; bpy.context.view_layer.objects.active=new[0]
    if len(new)>1: bpy.ops.object.join()
    a.o=bpy.context.view_layer.objects.active; a.G=Matrix.Identity(4); return a
def size(a,long=None,tall=None,middle=None,ground=None,lift=0):
    """Sizes it by its length or height, centres it and stands it on the ground."""
    p=verts(a.o.data); lo,hi=p.min(0),p.max(0); k=long/(hi[1]-lo[1]) if long else tall/(hi[2]-lo[2]); mid=(lo[1]+hi[1])/2 if middle is None else lo[1]+middle*(hi[1]-lo[1]); low=lo[2] if ground is None else ground
    a.G=Matrix.Translation((0,0,lift))@Matrix.Scale(k,4)@Matrix.Translation((-float((lo[0]+hi[0])/2),-float(mid),-float(low))); a.o.data.transform(a.G); return a
def keep(a,f):
    """Cuts away the perch, stump or blanket."""
    import bmesh; p=verts(a.o.data); ok=f(p); b=bmesh.new(); b.from_mesh(a.o.data); b.verts.ensure_lookup_table(); bmesh.ops.delete(b,geom=[v for v in b.verts if not ok[v.index]],context='VERTS'); b.to_mesh(a.o.data); b.free(); return a
def biggest(a,share=.02):
    """Drops loose scraps the cut left behind."""
    import bmesh; b=bmesh.new(); b.from_mesh(a.o.data); b.verts.ensure_lookup_table(); seen=set(); all_=[]
    for v in b.verts:
        if v.index in seen: continue
        st=[v]; seen.add(v.index); isl=[]
        while st:
            x=st.pop(); isl.append(x)
            for e in x.link_edges:
                y=e.other_vert(x)
                if y.index not in seen: seen.add(y.index); st.append(y)
        all_.append(isl)
    n=max(map(len,all_)); bmesh.ops.delete(b,geom=[v for i in all_ if len(i)<n*share for v in i],context='VERTS'); b.to_mesh(a.o.data); b.free(); return a
def move(a,f): p=f(verts(a.o.data).copy()); a.o.data.vertices.foreach_set('co',p.astype(np.float32).ravel()); a.o.data.update(); return a

# ---- pictures ----
def pixels(im): w,h=im.size; a=np.empty(w*h*im.channels,np.float32); im.pixels.foreach_get(a); return a.reshape(h,w,-1)[...,:3]
def shrink(a,n):
    while a.shape[0]>n or a.shape[1]>n:
        if a.shape[0]>n: a=(a[::2]+a[1::2])/2
        if a.shape[1]>n: a=(a[:,::2]+a[:,1::2])/2
    return a
def smoothed(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
    try: bpy.ops.mesh.customdata_custom_splitnormals_clear()
    except RuntimeError: pass
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.shade_smooth()
def rebake(a,tris,px,reach=.02,near=2e-4,voxel=0):
    """A light copy with a fresh, tidy layout, and the scan's own colours painted across."""
    hi=a.o; lo=hi.copy(); lo.data=hi.data.copy(); sc=bpy.context.scene; sc.collection.objects.link(lo); smoothed(lo); weld(lo,float(max(lo.dimensions))*near)
    if voxel: lo.data.remesh_voxel_size=voxel; lo.data.remesh_voxel_adaptivity=0; bpy.ops.object.voxel_remesh()
    thin(lo,tris); smoothed(lo); lo.data.materials.clear()
    for l in list(lo.data.uv_layers)[::-1]: lo.data.uv_layers.remove(l)
    bpy.ops.object.select_all(action='DESELECT'); lo.select_set(True); bpy.context.view_layer.objects.active=lo; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(70),island_margin=.006); bpy.ops.object.mode_set(mode='OBJECT')
    for s in hi.material_slots:
        im=base_image(s.material); m=bpy.data.materials.new('f'); m.use_nodes=True; n=m.node_tree.nodes; n.clear(); out=n.new('ShaderNodeOutputMaterial'); em=n.new('ShaderNodeEmission'); m.node_tree.links.new(em.outputs[0],out.inputs[0])
        if im: t=n.new('ShaderNodeTexImage'); t.image=im; m.node_tree.links.new(t.outputs[0],em.inputs[0])
        else:
            c=(.3,.3,.3,1)
            if s.material and s.material.use_nodes:
                for q in s.material.node_tree.nodes:
                    if q.type=='BSDF_PRINCIPLED': c=tuple(q.inputs['Base Color'].default_value)
            em.inputs[0].default_value=c
        s.material=m
    im=bpy.data.images.new('bake',px,px); m=bpy.data.materials.new('to'); m.use_nodes=True; t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=im; m.node_tree.nodes.active=t; lo.data.materials.append(m)
    sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=4; b=sc.render.bake; b.use_selected_to_active=True; b.cage_extrusion=reach; b.max_ray_distance=reach*2.5; b.margin=6; hi.select_set(True); lo.select_set(True); bpy.context.view_layer.objects.active=lo; bpy.ops.object.bake(type='EMIT',use_selected_to_active=True,cage_extrusion=reach,max_ray_distance=reach*2.5,margin=6); a.pic=pixels(im).copy(); bpy.data.objects.remove(hi); a.o=lo; return a
def own(a,px=1024,k=0): a.pic=shrink(pixels(base_image(a.o.material_slots[k].material)),px).copy(); return a
def spread(U,T,val,w,h):
    """Lays numbers held at the corners over the picture, so paint can know where on the body it is."""
    out=np.full((h,w,val.shape[1]),np.nan,np.float32); uv=U[T]*[w,h]-.5; pos=val[T]
    for t,q in zip(uv,pos):
        lo=np.maximum(np.floor(t.min(0))-1,0).astype(int); hi=np.minimum(np.ceil(t.max(0))+2,[w,h]).astype(int)
        if (hi<=lo).any(): continue
        x,y=np.meshgrid(np.arange(lo[0],hi[0]),np.arange(lo[1],hi[1])); d=(t[1,1]-t[2,1])*(t[0,0]-t[2,0])+(t[2,0]-t[1,0])*(t[0,1]-t[2,1])
        if abs(d)<1e-9: continue
        i=((t[1,1]-t[2,1])*(x-t[2,0])+(t[2,0]-t[1,0])*(y-t[2,1]))/d; j=((t[2,1]-t[0,1])*(x-t[2,0])+(t[0,0]-t[2,0])*(y-t[2,1]))/d; c=1-i-j; k=(i>-.08)&(j>-.08)&(c>-.08); out[lo[1]:hi[1],lo[0]:hi[0]][k]=(i[...,None]*q[0]+j[...,None]*q[1]+c[...,None]*q[2])[k]
    for _ in range(6):
        bad=np.isnan(out[...,0]); acc=np.zeros_like(out); cnt=np.zeros(out.shape[:2])
        for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)): r=np.roll(out,(dy,dx),(0,1)); ok=~np.isnan(r[...,0]); acc[ok]+=r[ok]; cnt[ok]+=1
        k=bad&(cnt>0); out[k]=acc[k]/cnt[k][:,None]
    return np.nan_to_num(out)
def noise(p,f,seed):
    q=p*f; i=np.floor(q).astype(int); u=q-i; u=u*u*(3-2*u); g=np.random.default_rng(seed).random((64,64,64)); r=0
    for dx in (0,1):
        for dy in (0,1):
            for dz in (0,1): r=r+g[(i[...,0]+dx)&63,(i[...,1]+dy)&63,(i[...,2]+dz)&63]*(u[...,0] if dx else 1-u[...,0])*(u[...,1] if dy else 1-u[...,1])*(u[...,2] if dz else 1-u[...,2])
    return r
lum=lambda a:a@np.array([.3,.59,.11])
def dye(a,mask,c,g=.8,mean=None):
    """Changes the colour and keeps the feathering or fur drawn in it."""
    l=lum(a); m=mean or max(.02,float(np.median(l[mask>.5])) if (mask>.5).any() else .3); s=np.clip(l/m,.15,2.6)**g; return a*(1-mask[...,None])+np.clip(np.array(c)*s[...,None],0,1)*mask[...,None]
def picture(name,a):
    h,w=a.shape[:2]; im=bpy.data.images.new(name,w,h); b=np.ones((h,w,4),np.float32); b[...,:3]=np.clip(a,0,1); im.pixels.foreach_set(b.ravel()); im.filepath_raw=f'{OUT}/{name}_color.jpg'; im.file_format='JPEG'; im.save(quality=91); PICS[name]=im; say(name,a.shape,os.path.getsize(im.filepath_raw)//1000,'KB')
PICS={}

# ---- joints ----
def weigh(P,segs,sharp=5):
    """How much each joint holds each point: near bones win. segs: name -> (from, to, thickness, side)."""
    names=list(segs); W=np.zeros((len(P),len(names)))
    for i,n in enumerate(names):
        a,b,r,side=segs[n]; a,b=np.array(a,float),np.array(b,float); d=b-a; t=np.clip(((P-a)@d)/max(1e-9,d@d),0,1); e=np.linalg.norm(P-(a+t[:,None]*d),axis=1)/r; W[:,i]=(1/np.maximum(e,.05))**sharp
        if side: W[:,i]*=smooth(-.012,.012,P[:,0]*side)
    return W/W.sum(1,keepdims=True)
def settle(o,W,times):
    """Softens the joints by letting neighbouring points share."""
    e=np.empty(len(o.data.edges)*2,np.int32); o.data.edges.foreach_get('vertices',e); e=e.reshape(-1,2)
    for _ in range(times):
        s=W.copy(); n=np.ones(len(W)); np.add.at(s,e[:,0],W[e[:,1]]); np.add.at(s,e[:,1],W[e[:,0]]); np.add.at(n,e[:,0],1); np.add.at(n,e[:,1],1); W=s/n[:,None]
    return W
def given(a,to):
    """The artist's own weights, with the bones we have no use for folded into the ones above them."""
    names=[b[0] for b in a.bones]; ix={n:i for i,n in enumerate(names)}; W=np.zeros((len(a.o.data.vertices),len(names)),np.float32); g=[]
    for v in a.o.vertex_groups:
        n=v.name
        while n is not None and n not in to: n=a.up.get(n)
        g.append(ix[to[n]] if n is not None else 0)
    for v in a.o.data.vertices:
        for e in v.groups: W[v.index,g[e.group]]+=e.weight
    W[W.sum(1)<=0,0]=1; return W/W.sum(1,keepdims=True)
def skin(a,W,counts,extra=None):
    """Levels of detail, each with its weights."""
    full=verts(a.o.data).copy(); kd=KDTree(len(full)); [kd.insert(p,i) for i,p in enumerate(full)]; kd.balance(); a.levels=[]
    for c in counts:
        n=a.o.copy(); n.data=a.o.data.copy(); bpy.context.scene.collection.objects.link(n); n.modifiers.clear(); n.parent=None; thin(n,c); P,N,U,T,_=corner(n); w=np.zeros((len(P),W.shape[1]),np.float32)
        for i,p in enumerate(P):
            for _,j,d in kd.find_n(Vector(p),3): w[i]+=W[j]/(d+1e-5)
        bpy.data.objects.remove(n); a.levels.append([P,N,U,w/w.sum(1,keepdims=True),T])
    return a
def still(a,counts): a.bones=[('body',None,(0,0,0))]; return skin(a,np.ones((len(a.o.data.vertices),1),np.float32),counts)
def write(a,name,marks={}):
    ix={b[0]:i for i,b in enumerate(a.bones)}
    with open(f'{OUT}/{name}.bytes','wb') as f:
        f.write(b'DCS1'+struct.pack('<i',len(a.bones)))
        for n,p,x in a.bones: f.write(struct.pack('<B',len(n))+n.encode()+struct.pack('<i3f',ix[p] if p else -1,x[0],x[2],x[1]))
        f.write(struct.pack('<i',len(marks)))
        for n,(b,x) in marks.items(): f.write(struct.pack('<B',len(n))+n.encode()+struct.pack('<i3f',ix[b],x[0],x[2],x[1]))
        f.write(struct.pack('<i',len(a.levels)))
        for P,N,U,W,T in a.levels:
            N=np.where(np.linalg.norm(N,axis=1,keepdims=True)<.2,(0,0,1),N); N=N/np.maximum(1e-6,np.linalg.norm(N,axis=1,keepdims=True)); f.write(struct.pack('<ii',len(P),1)); k=min(4,W.shape[1]); o=np.argsort(-W,1)[:,:k]; w=np.take_along_axis(W,o,1); w/=w.sum(1,keepdims=True); q=np.floor(w*255); q[:,0]+=255-q.sum(1)
            if k<4: o=np.pad(o,((0,0),(0,4-k))); q=np.pad(q,((0,0),(0,4-k)))
            d=np.zeros(len(P),dtype=[('p','<f4',3),('n','i1',4),('u','<f4',2),('b','u1',4),('w','u1',4)]); d['p']=P[:,[0,2,1]]; d['n'][:,:3]=np.round(N[:,[0,2,1]]*127); d['u']=U; d['b']=o; d['w']=q; f.write(d.tobytes()); f.write(struct.pack('<i',len(T))); f.write(T[:,[0,2,1]].astype('<u4' if len(P)>65535 else '<u2').tobytes())
    say(name,'tris',[len(l[4]) for l in a.levels],'bones',len(a.bones),os.path.getsize(f'{OUT}/{name}.bytes')//1000,'KB','box',np.round(a.levels[0][0].min(0),3),np.round(a.levels[0][0].max(0),3)); a.name=name; return a

# ---- movement: for every frame, where each joint is and how far it has turned from standing ----
def sample(a,to,t0,t1,n,action=0,still_=True,closed=True,facing=0,floor=None,air=False):
    """Reads the artist's animation. to: their bone -> ours."""
    a.arm.data.pose_position='POSE'; sc=bpy.context.scene; ad=a.arm.animation_data or a.arm.animation_data_create(); act=bpy.data.actions[action]; ad.use_nla=False; ad.action=act
    if act.slots: ad.action_slot=act.slots[0]
    fps=sc.render.fps; back={v:k for k,v in to.items()}; out=[]; G=turnto(facing)@a.G; a.gone=0
    for i in range(n):
        t=(t0+(t1-t0)*i/(n if closed else max(1,n-1)))*fps; sc.frame_set(int(t),subframe=t-int(t)); row=[]
        for name,_,at in a.bones:
            b=back[name]; M=G@(a.R@a.arm.matrix_world@a.arm.pose.bones[b].matrix)@(a.G@a.restB[b]).inverted(); row.append((M@Vector(at),M.to_quaternion()))
        out.append(row)
    if still_: # walking on the spot
        p=np.array([[v for v in r[0][0]] for r in out]); q=np.arange(n)
        for ax in (0,1):
            k,c=np.polyfit(q,p[:,ax],1) if closed and n>2 else (0,p[:,ax].mean()); d=k*q+c-a.bones[0][2][ax]
            for r,s in zip(out,d):
                for j,(v,u) in enumerate(r): v=v.copy(); v[ax]-=s; r[j]=(v,u)
        a.gone=float(np.hypot(*[(p[-1]-p[0])[x]/max(1,n-1)*n for x in (0,1)]))
    if air: d=float(np.mean([r[0][0][2] for r in out]))-a.bones[0][2][2]; out=[[(v-Vector((0,0,d)),u) for v,u in r] for r in out]
    if floor is not None: # the lowest point of the skin stands on the ground
        P,N,U,W,T=a.levels[0]; at=np.array([b[2] for b in a.bones],float); low=[]
        for r in out: z=sum(W[:,j]*((P-at[j])@np.array(u.normalized().to_matrix())[2]+v[2]) for j,(v,u) in enumerate(r)); low.append(np.percentile(z,floor))
        d=float(np.median(low)); out=[[(v-Vector((0,0,d)),u) for v,u in r] for r in out]
    return out
def period(a,to,t0,t1,lo,hi,action=0,step=1/60):
    """Finds one whole stride or wingbeat inside a longer recording."""
    n=int((t1-t0)/step)+1; F=sample(a,to,t0,t1,n,action,False,False); q=np.array([[list(x[1]) for x in r] for r in F]); v=q/np.linalg.norm(q,axis=-1,keepdims=True); best=(9,0,0)
    for i in range(n):
        for j in range(i+int(lo/step),min(n-1,i+int(hi/step))+1):
            e=(1-np.abs((v[i]*v[j]).sum(-1))).mean()+(1-np.abs((v[i+1]*v[min(n-1,j+1)]).sum(-1))).mean() if j<n-1 and i<n-1 else 9
            if e<best[0]: best=(e,i,j)
    say(a.uid,'repeats',round(t0+best[1]*step,3),round(t0+best[2]*step,3),'off by',round(float(best[0]),5)); return t0+best[1]*step,t0+best[2]*step
def posed(a,turn,shift=(0,0,0),twist={}):
    """A pose from angles: turn[name] is how far that joint has swung forward (radians) from standing, measured against the world."""
    at={n:np.array(x,float) for n,_,x in a.bones}; up={n:p for n,p,_ in a.bones}; row=[]; where={}; spin={}
    for n,p,x in a.bones:
        t=turn.get(n); q=(Quaternion((1,0,0),t) if t is not None else spin[p].copy() if p else Quaternion()); q=q@twist[n] if n in twist else q; spin[n]=q; base=turn.get(p) if p else None
        where[n]=np.array(shift)+at[n] if p is None else where[p]+np.array(spin[p]@Vector(at[n]-at[p])); row.append((Vector(where[n]),q))
    return row
def clips(a,C,name=None):
    """C: name -> (frames, seconds, loops, ground covered in one round)"""
    S=Matrix(((1,0,0),(0,0,1),(0,1,0))); ix={b[0]:i for i,b in enumerate(a.bones)}
    with open(f'{OUT}/{name or a.name}_clips.bytes','wb') as f:
        f.write(struct.pack('<i',len(C)))
        for n,c in C.items():
            F,sec,loop=c[:3]; f.write(struct.pack('<B',len(n))+n.encode()+struct.pack('<ifif',len(F),sec,int(loop),c[3] if len(c)>3 else 0))
            for r in F:
                for i,(b,p,_) in enumerate(a.bones):
                    v,q=r[i]; q=q.normalized()
                    if p: w,z=r[ix[p]]; z=z.normalized().inverted(); v=z@(v-w); q=z@q
                    u=(S@q.to_matrix()@S).to_quaternion().normalized(); f.write(struct.pack('<4h',*[int(round(c*32767)) for c in (u.x,u.y,u.z,u.w)])+struct.pack('<3f',v.x,v.z,v.y))
    a.clips=C; say(name or a.name,'clips',{k:(len(v[0]),round(v[1],2),round(v[3],2) if len(v)>3 else 0) for k,v in C.items()},os.path.getsize(f'{OUT}/{name or a.name}_clips.bytes')//1000,'KB')

def bend(a,row,name,q):
    """Turns one joint of a pose, and everything hanging from it, by a further turn measured against the world."""
    up={n:p for n,p,_ in a.bones}; ix={b[0]:i for i,b in enumerate(a.bones)}; c=row[ix[name]][0]; out=[]
    def under(n):
        while n: 
            if n==name: return True
            n=up[n]
    for (n,_,_),(v,u) in zip(a.bones,row): out.append((c+q@(v-c),q@u) if under(n) else (v,u))
    return out
turned=lambda ax,t:Quaternion(ax,t); XX,YY,ZZ=(1,0,0),(0,1,0),(0,0,1)
def rigged(a,to,above,counts):
    """Takes over the artist's joints and weights. to: their bone -> ours; above: ours -> the one it hangs from."""
    inv={v:k for k,v in to.items()}; a.bones=[(n,above[n],tuple((a.G@a.restB[inv[n]]).translation)) for n in above]; return skin(a,given(a,to),counts)
def wide(a,w,lift=0): p=verts(a.o.data); k=w/float(np.ptp(p[:,0])); mid=(p.min(0)+p.max(0))/2; a.G=Matrix.Scale(k,4)@Matrix.Translation((0,-float(mid[1]),-float(np.median(p[:,2])))); a.o.data.transform(a.G); return a
def raw(a,c): # an all-over colour where there is no picture
    a.pic=np.ones((64,64,3),np.float32)*np.array(c,np.float32); return a

# ---- birds on foot: joints from a few points, and legs that reach for the ground ----
def birdrig(a,q,thick=1,slim=1,steps=3):
    """q: where things are. body, rump, neck1, neck2, head, beak, tail, tip, and for each side hip, hock, foot, toe."""
    a.bones=[('body',None,q['body']),('neck1','body',q['neck1']),('neck2','neck1',q['neck2']),('head','neck2',q['head']),('tail','body',q['tail'])]; L=np.linalg.norm(np.array(q['neck1'])-q['rump']); S={'body':(q['neck1'],q['rump'],L*.52*thick,0),'neck1':(q['neck1'],q['neck2'],L*.28*thick,0),'neck2':(q['neck2'],q['head'],L*.20*thick,0),'head':(q['head'],q['beak'],L*.17*thick,0),'tail':(q['tail'],q['tip'],L*.20,0)}
    for s,d in (('L',1),('R',-1)):
        a.bones+=[('thigh'+s,'body',q['hip'+s]),('shank'+s,'thigh'+s,q['hock'+s]),('foot'+s,'shank'+s,q['foot'+s])]; S['thigh'+s]=((np.array(q['hip'+s])+q['hock'+s])/2,q['hock'+s],L*.11*slim,d); S['shank'+s]=(q['hock'+s],q['foot'+s],L*.07*slim,d); S['foot'+s]=(q['foot'+s],q['toe'+s],L*.14*slim,d)
    P=verts(a.o.data); W=weigh(P,S,6); n=list(S); H=q['hockL'][2]-q['footL'][2]; flat=smooth(q['footL'][2]+H*.16,q['footL'][2]+H*.04,P[:,2])[:,None]; F=np.zeros_like(W); near=np.linalg.norm(P[:,None,:]-np.array([q['footL'],q['footR']]),axis=2).argmin(1); F[np.arange(len(P)),[n.index('footL') if k==0 else n.index('footR') for k in near]]=1; W=W*(1-flat)+F*flat
    return settle(a.o,W,steps)
def reach(H,F,l1,l2,bend):
    d=F-H; r=min(float(np.hypot(*d)),(l1+l2)*.998); base=math.atan2(d[1],d[0]); return base+bend*math.acos(np.clip((l1*l1+r*r-l2*l2)/(2*l1*r),-1,1)),r
def bird(a,pitch=0,down=0,fwd=0,feet=None,head=(0,0),face=0,look=0,tip=0,cock=0):
    """One pose. feet: side -> (forward, up, toes); head: how far the head has moved (forward, up) from standing; look: turned aside."""
    X={n:np.array(x,float) for n,_,x in a.bones}; root=X['body']+[0,-fwd,-down]; sp=Quaternion((1,0,0),pitch); w=lambda n:root+np.array(sp@Vector(X[n]-X['body'])); t={'body':pitch,'tail':pitch+tip}; ang=lambda v:math.atan2(v[1],v[0]); yz=lambda v:np.array([v[1],v[2]])
    for s in 'LR':
        f=(feet or {}).get(s,(0,0,0)); H=yz(w('thigh'+s)); mid=(X['footL'][1]+X['footR'][1])/2; F=np.array([(mid if feet else X['foot'+s][1])-f[0],X['foot'+s][2]+f[1]]); v1,v2=yz(X['shank'+s]-X['thigh'+s]),yz(X['foot'+s]-X['shank'+s]); l1,l2=np.hypot(*v1),np.hypot(*v2); up,r=reach(H,F,l1,l2,1); K=H+l1*np.array([math.cos(up),math.sin(up)]); d=F-K; t['thigh'+s]=up-ang(v1); t['shank'+s]=ang(d)-ang(v2); t['foot'+s]=f[2]
    N=yz(w('neck1')); G=yz(X['head'])+[-head[0],head[1]]; v1,v2=yz(X['neck2']-X['neck1']),yz(X['head']-X['neck2']); l1,l2=np.hypot(*v1),np.hypot(*v2); rest=yz(X['head']-X['neck1']); side=1 if v1[0]*rest[1]-v1[1]*rest[0]<0 else -1; up,r=reach(N,G,l1,l2,side); K=N+l1*np.array([math.cos(up),math.sin(up)]); G=N+(G-N)*min(1,(l1+l2)*.998/max(1e-6,np.hypot(*(G-N)))); wrap=lambda x:(x+math.pi)%(2*math.pi)-math.pi
    t['neck1']=wrap(up-ang(v1)); t['neck2']=wrap(ang(G-K)-ang(v2)); t['head']=face; t={k:wrap(v) for k,v in t.items()}; z=lambda x:Quaternion((0,0,1),x); return posed(a,t,root-X['body'],{'neck2':z(look*.35),'head':z(look*.65)@Quaternion((0,1,0),cock)})
def strut(a,step,lift,sec,n=24,bob=.5,duty=.62,pitch=0,run=False,low=0):
    """Walking: each foot is set down, carried under the body and picked up; the head stays where it is while the body passes, then darts on."""
    out=[]
    for i in range(n):
        u=i/n; feet={}
        for s,o in (('L',0),('R',.5)):
            t=(u+o)%1
            if t<duty: k=t/duty; feet[s]=(step*(1-2*k),0,max(0,k-.8)*2.2)
            else: k=(t-duty)/(1-duty); e=k*k*(3-2*k); feet[s]=(step*(2*e-1),lift*math.sin(k*pi)**.9,1.15*math.sin(k*pi)*(1-.35*k)+.44*(1-k)**3)
        h=(u*2+.1)%1; span=step/duty*.5*2*bob; dart=.34; f=span*(h/dart-.5) if h<dart else span*(.5-(h-dart)/(1-dart)); rise=abs(math.sin(u*2*pi))*lift*.16; out.append(bird(a,pitch+.02*math.sin(u*4*pi),low-rise,0,feet,(f*(0 if run else 1),-low+rise*.3),pitch*.3))
    return out,sec,True,2*step/duty
def smoothkeys(K,n):
    """K: list of (time 0..1, tuple). Eases from one to the next."""
    out=[]
    for i in range(n):
        u=i/n; j=max(k for k in range(len(K)) if K[k][0]<=u); a_=K[j]; b_=K[(j+1)%len(K)] if j+1<len(K) else (1,K[0][1]); t=(u-a_[0])/max(1e-6,b_[0]-a_[0]); t=t*t*(3-2*t); out.append(tuple(x+(y-x)*t for x,y in zip(a_[1],b_[1])))
    return out
def pecks(a,reachdown,fwd,pitch,sec=3.2,n=64,low=0):
    """Head down to the ground, three quick taps, up, a look round."""
    hi=(0,0,0,0,0,0); d=lambda k,look=0:(pitch*k,low*k,fwd*k,-reachdown*k,.55*k,look); K=[(0,hi),(.10,hi),(.20,d(.86)),(.24,d(1)),(.28,d(.88)),(.32,d(1)),(.37,d(.84,.25)),(.42,d(1,.25)),(.47,d(.86)),(.51,d(1)),(.56,d(.8)),(.66,hi),(.70,(0,0,0,0,0,.5)),(.80,(0,0,0,0,0,.5)),(.83,(0,0,0,0,0,-.35)),(.94,(0,0,0,0,0,-.35))]
    return [bird(a,p,l,0,None,(f,h),c,k,0) for p,l,f,h,c,k in smoothkeys(K,n)],sec,True
def looks(a,sec=4.5,n=72,far=.75,big=1.):
    """Standing about: quick turns of the head, a breath, a shake of the tail."""
    K=[(0,(0,0,0)),(.12,(0,0,0)),(.145,(far,0,.1)),(.32,(far,.0,.1)),(.345,(far*.2,.02,0)),(.50,(far*.2,.02,-.06)),(.525,(-far,.0,-.1)),(.72,(-far*.9,0,-.1)),(.75,(-.2,-.03,0)),(.88,(-.2,-.03,0)),(.91,(0,0,0))]; L=np.linalg.norm(np.array(a.bones[1][2])-a.bones[4][2])
    return [bird(a,.012*math.sin(i/n*4*pi),0,0,None,(.02*L*math.sin(i/n*4*pi),y*L*big),0,k,.05*math.sin(i/n*40*pi)*(1 if .9<i/n<.97 else 0),c) for i,(k,y,c) in enumerate(smoothkeys(K,n))],sec,True
def crouch(a,down,sec=5,n=60):
    """Settled on the ground with the legs folded away."""
    L=np.linalg.norm(np.array(a.bones[1][2])-a.bones[4][2]); K=[(0,(0,0)),(.3,(0,0)),(.33,(.6,0)),(.55,(.6,0)),(.58,(-.3,0)),(.9,(-.3,0))]
    return [bird(a,0,down,0,None,(-.02*L,-down*.95),0,k) for k,_ in smoothkeys(K,n)],sec,True
pi=math.pi

# ---- looking at the result, with the same sums the game does ----
def show(a,pic,shots,tag=None,yaw=68,px=230):
    """shots: list of (clip, frame) or None for standing."""
    d=ARG[2]; sc=bpy.context.scene
    for o in list(sc.objects): o.hide_render=True
    P,N,U,W,T=a.levels[0]; at=np.array([b[2] for b in a.bones],float); sc.render.engine='BLENDER_WORKBENCH'; sc.display.shading.light='STUDIO'; sc.display.shading.color_type='TEXTURE'; sc.view_settings.view_transform='Standard'; sc.view_settings.exposure=.8; sc.render.resolution_x=px; sc.render.resolution_y=px; sc.render.resolution_percentage=100
    if sc.world is None: sc.world=bpy.data.worlds.new('w')
    sc.world.color=(.25,.25,.25); m=bpy.data.materials.new('p'); m.use_nodes=True; t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=PICS[pic]; m.node_tree.nodes.active=t; l=m.node_tree.links; l.new(t.outputs[0],[n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'][0].inputs[0])
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.type='ORTHO'; lo,hi=P.min(0),P.max(0); r=float(np.linalg.norm(hi-lo)); cam.data.ortho_scale=r*1.1
    for i,s in enumerate(shots):
        y=yaw; q=P
        if isinstance(s,(int,float)): y=s
        elif s:
            if len(s)>2: y=s[2]
            F=a.clips[s[0]][0][s[1]%len(a.clips[s[0]][0])]; q=np.zeros_like(P,dtype=float)
            for j,(v,u) in enumerate(F): R=np.array(u.normalized().to_matrix()); q+=W[:,j:j+1]*((P-at[j])@R.T+np.array(v))
        me=bpy.data.meshes.new('v'); me.from_pydata(q.tolist(),[],T.tolist()); uv=me.uv_layers.new(); uv.data.foreach_set('uv',U[T.ravel()].astype(np.float32).ravel()); me.materials.append(m); [setattr(p,'use_smooth',True) for p in me.polygons]; o=bpy.data.objects.new('v',me); sc.collection.objects.link(o)
        c=Vector(((lo+hi)/2).tolist()); e=math.radians(y-90); up=.22 if y<900 else 9; k=Vector((math.cos(e),math.sin(e),up)).normalized(); cam.location=c+k*r*3; cam.rotation_euler=(-k).to_track_quat('-Z','Y').to_euler(); sc.render.filepath=f'{d}/{tag or pic}_{i}.png'; bpy.ops.render.render(write_still=True); bpy.data.objects.remove(o)
