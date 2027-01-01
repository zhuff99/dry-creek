import bpy,sys,os,math,struct,time,numpy as np
from mathutils import Matrix
T0=time.time()
def say(*a): print('KIT','%.0fs'%(time.time()-T0),*a,flush=True)
class Geo: pass
def fresh(): bpy.ops.wm.read_factory_settings(use_empty=True)
def grab(o):
    """Everything about a mesh as plain numbers, in world space."""
    m=o.data; m.calc_loop_triangles(); n=len(m.loop_triangles); g=Geo()
    get=lambda c,k,w,t: (lambda a:(c.foreach_get(k,a),a)[1])(np.empty(len(c)*w,t)).reshape(-1,w) if w>1 else (lambda a:(c.foreach_get(k,a),a)[1])(np.empty(len(c)*w,t))
    p=get(m.vertices,'co',3,np.float32); M=np.array(o.matrix_world); g.p=(p@M[:3,:3].T+M[:3,3]).astype(np.float32)
    g.t=get(m.loop_triangles,'vertices',3,np.int32); g.l=get(m.loop_triangles,'loops',3,np.int32); g.m=get(m.loop_triangles,'material_index',1,np.int32); g.a=get(m.loop_triangles,'area',1,np.float32)*abs(np.linalg.det(M[:3,:3]))**(2/3)
    g.uv=get(m.uv_layers.active.data,'uv',2,np.float32) if m.uv_layers.active else np.zeros((len(m.loops),2),np.float32); g.mats=[s.material for s in o.material_slots]; return g
def parts(g,sel):
    """Labels the connected pieces among the chosen triangles."""
    t=g.t[sel]; lab=np.arange(len(g.p))
    for _ in range(400):
        lo=lab[t].min(1); new=lab.copy(); np.minimum.at(new,t.ravel(),np.repeat(lo,3)); new=new[new]
        if (new==lab).all(): break
        lab=new
    u,inv=np.unique(lab[t[:,0]],return_inverse=True); return inv,len(u)
def build(name,g,tris,mat=None,xf=None):
    """A new mesh object from some of the triangles."""
    t=g.t[tris]; used,inv=np.unique(t,return_inverse=True); p=g.p[used]
    if xf is not None: p=xf(p)
    m=bpy.data.meshes.new(name); m.vertices.add(len(used)); m.vertices.foreach_set('co',p.astype(np.float32).ravel()); m.loops.add(len(t)*3); m.loops.foreach_set('vertex_index',inv.reshape(-1).astype(np.int32)); m.polygons.add(len(t)); m.polygons.foreach_set('loop_start',np.arange(0,len(t)*3,3,dtype=np.int32)); m.polygons.foreach_set('loop_total',np.full(len(t),3,np.int32))
    uv=m.uv_layers.new(name='uv'); uv.data.foreach_set('uv',g.uv[g.l[tris].ravel()].ravel())
    mi=g.m[tris]; ids=np.unique(mi); re=np.zeros(mi.max()+1,int)
    for k,i in enumerate(ids): m.materials.append(mat or g.mats[i]); re[i]=k
    m.polygons.foreach_set('material_index',re[mi].astype(np.int32)); m.update(); m.validate(); o=bpy.data.objects.new(name,m); bpy.context.scene.collection.objects.link(o); return o
def weld(o,d):
    import bmesh; b=bmesh.new(); b.from_mesh(o.data); bmesh.ops.remove_doubles(b,verts=b.verts,dist=d); b.to_mesh(o.data); b.free()
def thin(o,count):
    """Simplifies a mesh to about this many triangles, keeping its texture layout."""
    n=sum(len(p.vertices)-2 for p in o.data.polygons)
    if n>count:
        d=o.modifiers.new('d','DECIMATE'); d.ratio=count/n; d.use_collapse_triangulate=True; dg=bpy.context.evaluated_depsgraph_get(); m=bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.data=m
    for p in o.data.polygons: p.use_smooth=True
    return o
def corner(o):
    """Per-corner numbers with duplicates merged: position, normal, uv, triangles, material."""
    m=o.data; m.calc_loop_triangles(); n=len(m.loop_triangles); L=np.empty(n*3,np.int32); m.loop_triangles.foreach_get('loops',L); mi=np.empty(n,np.int32); m.loop_triangles.foreach_get('material_index',mi)
    vi=np.empty(len(m.loops),np.int32); m.loops.foreach_get('vertex_index',vi); co=np.empty(len(m.vertices)*3,np.float32); m.vertices.foreach_get('co',co); co=co.reshape(-1,3); no=np.empty(len(m.loops)*3,np.float32); m.corner_normals.foreach_get('vector',no); no=no.reshape(-1,3); uv=np.empty(len(m.loops)*2,np.float32); m.uv_layers.active.data.foreach_get('uv',uv); uv=uv.reshape(-1,2)
    P,N,U=co[vi[L]],no[L],uv[L]; key=np.concatenate([np.round(P*20000),np.round(N*60),np.round(U*8192)],1).astype(np.int64); _,first,inv=np.unique(key,axis=0,return_index=True,return_inverse=True); return P[first],N[first],U[first],inv.reshape(-1,3),mi
# ---- game file: 'DCM1', levels; each level: vertices, sheets; pos f32x3, normal i8x4, uv f32x2, colour u8x4; triangles per sheet.   Blender (x,y,z up) becomes Unity (x,z,y) with the winding turned.
def save(path,levels):
    with open(path,'wb') as f:
        f.write(b'DCM1'+struct.pack('<i',len(levels)))
        for P,N,U,C,sheets in levels:
            f.write(struct.pack('<ii',len(P),len(sheets))); N=N/np.maximum(1e-6,np.linalg.norm(N,axis=1,keepdims=True))
            d=np.zeros(len(P),dtype=[('p','<f4',3),('n','i1',4),('u','<f4',2),('c','u1',4)]); d['p']=P[:,[0,2,1]]; d['n'][:,:3]=np.round(N[:,[0,2,1]]*127); d['u']=U; d['c']=np.clip(np.round(C*255),0,255); f.write(d.tobytes())
            for T in sheets: f.write(struct.pack('<i',len(T))); f.write(T[:,[0,2,1]].astype('<u4' if len(P)>65535 else '<u2').tobytes())
    say(os.path.basename(path),[(len(l[0]),[len(t) for t in l[4]]) for l in levels],os.path.getsize(path)//1000,'KB')
def merge(*bits):
    """Joins (P,N,U,C,T,sheet) pieces into one level."""
    n=0; P=[];N=[];U=[];C=[];S={}
    for p,nn,u,c,t,s in bits:
        P.append(p);N.append(nn);U.append(u);C.append(c);S.setdefault(s,[]).append(t+n); n+=len(p)
    return np.concatenate(P),np.concatenate(N),np.concatenate(U),np.concatenate(C),[np.concatenate(S[k]) if k in S else np.zeros((0,3),int) for k in range(max(S)+1)]
def base_image(mat):
    if not mat or not mat.use_nodes: return None
    for nd in mat.node_tree.nodes:
        if nd.type=='BSDF_PRINCIPLED':
            s=nd.inputs['Base Color']; seen=0
            while s.is_linked and seen<6:
                q=s.links[0].from_node; seen+=1
                if q.type=='TEX_IMAGE': return q.image
                ss=[i for i in q.inputs if i.is_linked]
                if not ss: break
                s=ss[0]
    for nd in mat.node_tree.nodes:
        if nd.type=='TEX_IMAGE' and nd.image: return nd.image
    return None
def flat(mat,ao=.55,reach=.12,gain=1,alpha=True):
    """The scan's own colour, unlit but darkened where it is sheltered."""
    img=base_image(mat); m=bpy.data.materials.new('flat'); m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; n.clear(); out=n.new('ShaderNodeOutputMaterial'); em=n.new('ShaderNodeEmission'); em.inputs[1].default_value=gain
    a=n.new('ShaderNodeAmbientOcclusion'); a.inputs['Distance'].default_value=reach; a.samples=8; r=n.new('ShaderNodeMapRange'); r.inputs[3].default_value=1-ao; r.inputs[4].default_value=1; l.new(a.outputs['AO'],r.inputs[0]); mx=n.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=1
    if img: t=n.new('ShaderNodeTexImage'); t.image=img; l.new(t.outputs[0],mx.inputs[6])
    else: mx.inputs[6].default_value=(.3,.3,.3,1)
    l.new(r.outputs[0],mx.inputs[7]); l.new(mx.outputs[2],em.inputs[0]); s=em
    if img and alpha and img.depth==32:
        tr=n.new('ShaderNodeBsdfTransparent'); mi=n.new('ShaderNodeMixShader'); l.new(t.outputs[1],mi.inputs[0]); l.new(tr.outputs[0],mi.inputs[1]); l.new(em.outputs[0],mi.inputs[2]); s=mi
    l.new(s.outputs[0],out.inputs[0]); return m
def shoot(path,w,h,span,samples=24):
    """Photographs the scene from above, w x h pixels, span units wide, with a clear background; fills colour out past the edges."""
    sc=bpy.context.scene; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); cam.data.type='ORTHO'; cam.data.ortho_scale=span; cam.location=(0,0,50); cam.data.clip_end=200; sc.collection.objects.link(cam); sc.camera=cam
    sc.render.engine='CYCLES'; pr=bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type='OPTIX'; pr.get_devices()
    for d in pr.devices: d.use=d.type=='OPTIX'
    sc.cycles.device='GPU'; sc.cycles.samples=samples; sc.cycles.use_denoising=False; sc.cycles.transparent_max_bounces=32; sc.render.film_transparent=True; sc.render.resolution_x=w; sc.render.resolution_y=h; sc.view_settings.view_transform='Standard'; sc.render.image_settings.file_format='PNG'; sc.render.image_settings.color_mode='RGBA'; sc.render.filepath=path; bpy.ops.render.render(write_still=True)
    bleed(path); bpy.data.objects.remove(cam)
def bleed(path):
    im=bpy.data.images.load(path,check_existing=False); im.alpha_mode='CHANNEL_PACKED'; w,h=im.size; a=np.empty(w*h*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(h,w,4); al=a[...,3:4]; wt=np.where(al>.92,1,np.where(al>.35,.002,0)).astype(np.float32); col=a[...,:3]*wt; full=[(col,wt)]
    while full[-1][0].shape[0]>1 and full[-1][0].shape[0]%2==0 and full[-1][0].shape[1]%2==0:
        c,k=full[-1]; f=lambda x:(x[::2,::2]+x[1::2,::2]+x[::2,1::2]+x[1::2,1::2]); full.append((f(c),f(k)))
    c,k=full[-1]; fill=c/np.maximum(k,1e-6)
    for c,k in reversed(full[:-1]): up=np.repeat(np.repeat(fill,2,0),2,1); fill=np.where(k>(.01 if c.shape[0]==h else 0),c/np.maximum(k,1e-6),up)
    a[...,:3]=fill; im.pixels.foreach_set(a.ravel()); im.filepath_raw=path; im.file_format='PNG'; im.save(); bpy.data.images.remove(im)
