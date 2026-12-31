# blender -b --factory-startup -P prop.py -- out name src k=v...   Light mesh + detail baked from the full scan.
import sys; sys.path.insert(0,__file__.replace('\\','/').rsplit('/',1)[0]); from kit import *; import json
a=sys.argv[sys.argv.index('--')+1:]; out,name,src=a[:3]; opt=dict(x.split('=',1) for x in a[3:]); G=lambda k,d:type(d)(opt.get(k,d))
fresh(); bpy.ops.import_scene.gltf(filepath=src); objs=sorted([o for o in bpy.data.objects if o.type=='MESH' and (not G('only','') or any(w==o.name or w in o.name.split('.') for w in G('only','').split(',')))],key=lambda o:o.name)
if G('idx',-1)>=0: objs=[objs[G('idx',-1)]]
bits=[grab(o) for o in objs]; mats=[]; g=Geo(); P=[];T=[];L=[];M=[];UV=[];A=[];nv=nl=0
for b in bits:
    ids=[]; 
    for m in b.mats:
        k=next((i for i,x in enumerate(mats) if x.name==m.name),-1)
        if k<0: mats.append(m); k=len(mats)-1
        ids.append(k)
    P.append(b.p); T.append(b.t+nv); L.append(b.l+nl); M.append(np.array(ids)[b.m]); UV.append(b.uv); A.append(b.a); nv+=len(b.p); nl+=len(b.uv)
g.p,g.t,g.l,g.m,g.uv,g.a,g.mats=np.concatenate(P),np.concatenate(T),np.concatenate(L),np.concatenate(M),np.concatenate(UV),np.concatenate(A),mats
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
sel=np.ones(len(g.t),bool); lo,hi=g.p.min(0),g.p.max(0); H=hi[2]-lo[2]; mid=g.p[g.t].mean(1)
if G('green',0.): # keep the plant, lose the ground around it
    im=base_image(mats[int(np.bincount(g.m,g.a).argmax())]); w,h=im.size; px=np.empty(w*h*im.channels,np.float32); im.pixels.foreach_get(px); px=px.reshape(h,w,-1); c=g.uv[g.l].mean(1)%1; q=px[(c[:,1]*h).astype(int)%h,(c[:,0]*w).astype(int)%w][:,:3]; score=(q[:,1]-q[:,0])+(q[:,1]-q[:,2])*.35
    v=np.zeros(len(g.p)); n=np.zeros(len(g.p)); np.add.at(v,g.t.ravel(),np.repeat(score,3)); np.add.at(n,g.t.ravel(),1); v/=np.maximum(n,1)
    for _ in range(G('smooth',12)): f=v[g.t].mean(1); v[:]=0; np.add.at(v,g.t.ravel(),np.repeat(f,3)); v/=np.maximum(n,1)
    sel&=v[g.t].mean(1)>G('green',0.); say('green kept',sel.mean())
if G('cut',0.): sel&=mid[:,2]>lo[2]+H*G('cut',0.)
if G('near',0.):
    top=mid[mid[:,2]>lo[2]+H*.5]; ax=top[:,:2].mean(0); sel&=(np.linalg.norm(mid[:,:2]-ax,axis=1)<H*G('near',0.))|(mid[:,2]>lo[2]+H*G('cut',0.)*3)
import bmesh
hi_=build('high',g,np.flatnonzero(sel)); b=bmesh.new(); b.from_mesh(hi_.data); bmesh.ops.remove_doubles(b,verts=b.verts,dist=H*G('weld',2e-4))
if G('largest',0):
    seen=set(); best=[]
    for v in b.verts:
        if v in seen: continue
        st=[v]; grp=[]; seen.add(v)
        while st:
            x=st.pop(); grp.append(x)
            for e in x.link_edges:
                y=e.other_vert(x)
                if y not in seen: seen.add(y); st.append(y)
        best.append(grp)
    best.sort(key=len,reverse=True); bmesh.ops.delete(b,geom=[v for gr in best[G('largest',0):] for v in gr],context='VERTS')
b.to_mesh(hi_.data); b.free()
for p in hi_.data.polygons: p.use_smooth=True
co=np.empty(len(hi_.data.vertices)*3,np.float32); hi_.data.vertices.foreach_get('co',co); co=co.reshape(-1,3); lo,hi=co.min(0),co.max(0); size=hi-lo; c=(lo+hi)/2
if G('foot',0): c=np.array([*np.median(co[co[:,2]<lo[2]+size[2]*.06][:,:2],axis=0),lo[2]]); s=1/size[2]
else: s=None
fit=(lambda p:(p-c)*s) if s else (lambda p:(p-c)/(size/2))
if G('raw',0): fit=lambda p:p
levels=[]; counts=[int(x) for x in G('tris','2400,500,120').split(',')]; lows=[]
for k,n in enumerate(counts): 
    d=hi_.copy(); d.data=hi_.data.copy(); bpy.context.scene.collection.objects.link(d); thin(d,n); lows.append(d)
if G('bake',1):
    sc=bpy.context.scene; sc.render.engine='CYCLES'; pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='OPTIX'; pr.get_devices()
    for d in pr.devices: d.use=d.type=='OPTIX'
    sc.cycles.device='CPU'; sc.cycles.samples=4; low=lows[0]; px=G('px',1024); keep=list(low.data.materials)
    for kind in ('NORMAL','AO'):
        im=bpy.data.images.new(kind,px,px,is_data=True); 
        for i in range(len(low.data.materials)):
            m=bpy.data.materials.new('b'); m.use_nodes=True; t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=im; m.node_tree.nodes.active=t; low.data.materials[i]=m
        for o in bpy.data.objects: o.select_set(o in (hi_,low)); o.hide_render=o not in (hi_,low)
        bpy.context.view_layer.objects.active=low; diag=float(np.linalg.norm(size)); sc.cycles.samples=4 if kind=='NORMAL' else 48
        if sc.world is None: sc.world=bpy.data.worlds.new('w')
        sc.world.light_settings.distance=diag*.12; bpy.ops.object.bake(type=kind,use_selected_to_active=True,cage_extrusion=diag*.012,max_ray_distance=diag*.04,margin=12); im.filepath_raw=f'{out}/{name}_{kind.lower()}.png'; im.file_format='PNG'; im.save()
    for i,m in enumerate(keep): low.data.materials[i]=m
for d in lows:
    P,N,U,T,mi=corner(d); Q=fit(P); N=N*(1 if s or G('raw',0) else size/2); C=np.zeros((len(P),4)); C[:,0]=1; C[:,1]=np.clip((P[:,2]-lo[2])/size[2],0,1); r=[]
    for m in np.unique(mi): t=T[mi==m]; u,inv=np.unique(t,return_inverse=True); r.append((Q[u],N[u],U[u],C[u],inv.reshape(-1,3),int(m)))
    levels.append(merge(*r))
save(f'{out}/{name}.bytes',levels)
for i,m in enumerate(mats):
    im=base_image(m)
    if im:
        im.pixels[0]; im.filepath_raw=f'{out}/{name}_base{i if i else ""}.png'; im.file_format='PNG'
        if max(im.size)>1024: im.scale(1024,1024)
        im.save()
json.dump({'size':[float(x) for x in size],'mats':[m.name for m in mats]},open(f'{out}/{name}.json','w'))
