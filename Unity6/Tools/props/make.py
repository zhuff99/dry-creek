# blender -b --factory-startup -P make.py -- sources out [name ...]
# Turns each downloaded model in list.py into what the game reads: real size, feet on the ground, three levels of detail, and one
# picture of its colours and one of its bumps, whatever the model came with.
import sys,os,struct; HERE=__file__.replace('\\','/').rsplit('/',1)[0]; sys.path[:0]=[HERE,HERE+'/../wild']; from kit import *; from list import PROPS; from mathutils import Vector; import bmesh
src,out,*want=sys.argv[sys.argv.index('--')+1:]
src,out=os.path.abspath(src),os.path.abspath(out) # Blender takes a short path to start at the root of the drive
def device():
    sc=bpy.context.scene; sc.render.engine='CYCLES'; pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='CUDA'; pr.get_devices()
    for d in pr.devices: d.use=d.type=='CUDA'
    sc.cycles.device='GPU'; sc.cycles.samples=2
    if sc.world is None: sc.world=bpy.data.worlds.new('w')
def jpg(im,path,px,space='sRGB'):
    if max(im.size)>px: im.scale(px,px)
    im.file_format='JPEG'; im.filepath_raw=path; im.save(quality=86)
def find(mat,name):
    return next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None).inputs[name] if mat and mat.use_nodes else None
def bake(o,name,px,canvas=False):
    """Lays the model out afresh and copies its colours and bumps onto the new layout."""
    m=o.data; old=m.uv_layers.active.name if m.uv_layers else None; new=m.uv_layers.new(name='atlas'); m.uv_layers.active=new
    if old: m.uv_layers[old].active_render=True
    for x in bpy.data.objects: x.select_set(x is o)
    bpy.context.view_layer.objects.active=o; bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=1.15,island_margin=.002); bpy.ops.uv.pack_islands(margin=.003); bpy.ops.object.mode_set(mode='OBJECT')
    for i,s in enumerate(o.material_slots):
        if s.material is None: s.material=bpy.data.materials.new('plain')
        s.material.use_nodes=True
        for n in s.material.node_tree.nodes: # pictures that name no layout must keep reading the old one
            if n.type=='TEX_IMAGE' and not n.inputs[0].is_linked and old: u=s.material.node_tree.nodes.new('ShaderNodeUVMap'); u.uv_map=old; s.material.node_tree.links.new(u.outputs[0],n.inputs[0])
    device(); made=[]
    for kind in ('NORMAL','EMIT'):
        im=bpy.data.images.new(name+kind,px*2,px*2,is_data=kind=='NORMAL'); made.append(im)
        for s in o.material_slots:
            t=s.material.node_tree; n=t.nodes.new('ShaderNodeTexImage'); n.image=im; t.nodes.active=n
            if kind=='EMIT':
                p=next((q for q in t.nodes if q.type=='BSDF_PRINCIPLED'),None); e=t.nodes.new('ShaderNodeEmission'); o2=next(q for q in t.nodes if q.type=='OUTPUT_MATERIAL' and q.is_active_output)
                if p:
                    c=p.inputs['Base Color']
                    if c.is_linked: t.links.new(c.links[0].from_socket,e.inputs[0])
                    else: e.inputs[0].default_value=c.default_value
                t.links.new(e.outputs[0],o2.inputs[0])
        bpy.ops.object.bake(type=kind,margin=8,use_clear=True)
    if canvas: # gray mould to sun-bleached cloth
        w,h=made[1].size; a=np.empty(w*h*4,np.float32); made[1].pixels.foreach_get(a); a=a.reshape(-1,4); top=a[:,:3].max(1); gray=np.clip(1-(top-a[:,:3].min(1))/np.maximum(top,.02)*5,0,1)[:,None]; a[:,:3]=a[:,:3]*(1-gray)+gray*np.clip(.30+top[:,None]*1.25,0,.86)*np.array([1,.95,.83]); made[1].pixels.foreach_set(a.ravel())
    jpg(made[1],f'{out}/{name}_color.jpg',px); jpg(made[0],f'{out}/{name}_normal.jpg',px)
    if old: m.uv_layers.remove(m.uv_layers[old])
def keep(o,name,px,lift):
    """One material with a layout of its own: its pictures will do, made smaller."""
    mat=next(s.material for s in o.material_slots if s.material); im=base_image(mat); w,h=im.size; k=min(w,h,px); im.scale(k,k); a=np.empty(k*k*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(k,k,4); a[...,:3]=a[...,:3].mean(2,keepdims=True)*.75*np.array([.93,1,.92])+a[...,:3]*.12 if lift=='dull' else a[...,:3]*lift
    c=find(mat,'Base Color'); f=None
    if c is not None and c.is_linked and c.links[0].from_node.type=='MIX': f=[i.default_value for i in c.links[0].from_node.inputs if i.type=='RGBA' and not i.is_linked]
    if f: a[...,:3]*=np.array(f[0][:3])**(1/2.2)
    q=bpy.data.images.new('c',k,k); a[...,3]=1; q.pixels.foreach_set(np.clip(a,0,1).ravel()); jpg(q,f'{out}/{name}_color.jpg',px)
    n=find(mat,'Normal')
    while n is not None and n.is_linked and n.links[0].from_node.type!='TEX_IMAGE': n=next((i for i in n.links[0].from_node.inputs if i.is_linked),None)
    if n is not None and n.is_linked: g=n.links[0].from_node.image; g.colorspace_settings.name='sRGB'; g.pixels[0]; b=np.empty(g.size[0]*g.size[1]*4,np.float32); g.pixels.foreach_get(b); q=bpy.data.images.new('n',*g.size); q.pixels.foreach_set(b); jpg(q,f'{out}/{name}_normal.jpg',px)
def write(path,levels):
    """The same file as the rocks and trees, laid out in the order the graphics card wants it."""
    with open(path,'wb') as f:
        f.write(b'DCM1'+struct.pack('<i',len(levels)))
        for P,N,U,T in levels:
            d=np.zeros(len(P),dtype=[('p','<f4',3),('n','i1',4),('c','u1',4),('u','<f4',2)]); N=N/np.maximum(1e-6,np.linalg.norm(N,axis=1,keepdims=True)); d['p']=P[:,[0,2,1]]; d['n'][:,:3]=np.round(N[:,[0,2,1]]*127); d['c']=255; d['u']=U
            f.write(struct.pack('<ii',len(P),1)+d.tobytes()+struct.pack('<i',len(T))+T[:,[0,2,1]].astype('<u4' if len(P)>65535 else '<u2').tobytes())
for name,(file,pick,axis,size,turn,tris,px,mode,*cut) in PROPS.items():
    if want and name not in want: continue
    fresh(); path=f'{src}/{file}'; bpy.ops.import_scene.gltf(filepath=path); skip=[p[1:] for p in pick if p[0]=='!']; yes=[p for p in pick if p[0]!='!']
    objs=[o for o in bpy.data.objects if o.type=='MESH' and (not yes or any(o.name==p or p.endswith('*') and o.name.startswith(p[:-1]) for p in yes)) and not any(o.name==p or p.endswith('*') and o.name.startswith(p[:-1]) for p in skip)]
    for o in objs:
        if o.data.users>1: o.data=o.data.copy()
        o.data.transform(o.matrix_world); o.parent=None; o.matrix_world=Matrix()
        if o.data.uv_layers: o.data.uv_layers.active.name='uv0'; [o.data.uv_layers.remove(o.data.uv_layers[n]) for n in [l.name for l in o.data.uv_layers] if n!='uv0']
    for o in list(bpy.data.objects):
        if o not in objs: bpy.data.objects.remove(o)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    if len(objs)>1: bpy.ops.object.join()
    o=bpy.context.view_layer.objects.active; extra=[x for x in mode if x in ('low','canvas')]; mode=tuple(x for x in mode if x not in extra)
    if 'low' in extra: # a heap of them, and only the one on the ground is wanted
        weld(o,.0004); b=bmesh.new(); b.from_mesh(o.data); seen=set(); parts=[]
        for v in b.verts:
            if v in seen: continue
            todo=[v]; seen.add(v); part=[]
            while todo:
                q=todo.pop(); part.append(q)
                for e in q.link_edges:
                    w=e.other_vert(q)
                    if w not in seen: seen.add(w); todo.append(w)
            parts.append(part)
        best=min(parts,key=lambda P:sum(v.co.z for v in P)/len(P)); bmesh.ops.delete(b,geom=[v for P in parts if P is not best for v in P],context='VERTS'); b.to_mesh(o.data); b.free()
    o.data.transform(Matrix.Rotation(math.radians(turn),4,'Z'))
    if len(mode)>1: o.data.transform(Matrix.Rotation(math.radians(mode[1]),4,mode[2]))
    if len(mode)>3: # what it was photographed on, cut away
        z=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',z); z=z[2::3]; b=bmesh.new(); b.from_mesh(o.data); b.verts.ensure_lookup_table(); low=z.min()+np.ptp(z)*mode[3]; bmesh.ops.delete(b,geom=[v for v in b.verts if z[v.index]<low],context='VERTS'); b.to_mesh(o.data); b.free()
    if cut: # only part of it
        b=bmesh.new(); b.from_mesh(o.data); ends=[(min(v.co[i] for v in b.verts),max(v.co[i] for v in b.verts)) for i in range(3)]
        for side,a,z in cut[0]:
            i='xyz'.index(side); lo,hi=ends[i]; way=Vector([float(k==i) for k in range(3)])
            if a>0: bmesh.ops.bisect_plane(b,geom=b.verts[:]+b.edges[:]+b.faces[:],plane_co=way*(lo+(hi-lo)*a),plane_no=-way,clear_outer=True)
            if z<1: bmesh.ops.bisect_plane(b,geom=b.verts[:]+b.edges[:]+b.faces[:],plane_co=way*(lo+(hi-lo)*z),plane_no=way,clear_outer=True)
        b.to_mesh(o.data); b.free()
    c=np.empty(len(o.data.vertices)*3,np.float32); o.data.vertices.foreach_get('co',c); c=c.reshape(-1,3); lo,hi=c.min(0),c.max(0); k=size/((hi-lo)['xyz'.index(axis)]); mid=(lo+hi)/2; mid[2]=lo[2]; o.data.transform(Matrix.Scale(k,4)@Matrix.Translation(Vector(-mid)))
    weld(o,.0004); lv=[o]; thin(o,tris)
    if mode[0]=='bake' or not any(base_image(s.material) for s in o.material_slots): bake(o,name,px,'canvas' in extra)
    else: keep(o,name,px,mode[0])
    for f in (.3,.08):
        d=o.copy(); d.data=o.data.copy(); bpy.context.scene.collection.objects.link(d); lv.append(thin(d,int(tris*f)))
    R=[]
    for d in lv: P,N,U,T,mi=corner(d); R.append((P,N,U,T))
    write(f'{out}/{name}.bytes',R); P=R[0][0]; print('FACT',name,P.min(0).round(2),P.max(0).round(2),flush=True)
