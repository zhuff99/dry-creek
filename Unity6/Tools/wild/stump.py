# Saws a scanned oak off near the ground. stump.py -- out name scan height
import sys; sys.path.insert(0,__file__.replace('\\','/').rsplit('/',1)[0]); from kit import *; import bmesh
out,name,src,cut=sys.argv[sys.argv.index('--')+1:]; cut=float(cut); fresh(); bpy.ops.import_scene.gltf(filepath=src); o=sorted([o for o in bpy.data.objects if o.type=='MESH'],key=lambda o:o.name)[0]; o.location=(0,0,0); bpy.context.view_layer.update(); g=grab(o); say([m.name for m in g.mats])
z=g.p[g.t][:,:,2]; n=np.cross(g.p[g.t[:,1]]-g.p[g.t[:,0]],g.p[g.t[:,2]]-g.p[g.t[:,0]]); n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9; main=[i for i,m in enumerate(g.mats) if 'branch' not in m.name and 'lea' not in m.name][0]
sel=np.flatnonzero((g.m==main)&(z.min(1)<cut+.35)&~((z.max(1)<.25)&(n[:,2]>.55))); lab,k=parts(g,sel); sel=sel[lab==np.bincount(lab,g.a[sel]).argmax()]; say('tris',len(sel))
levels=[]
for count in (1700,420,110):
    ob=build('s',g,sel); weld(ob,.0005); thin(ob,count); b=bmesh.new(); b.from_mesh(ob.data); uv=b.loops.layers.uv.active
    plane=np.array([.05,-.04,1]); r=bmesh.ops.bisect_plane(b,geom=b.verts[:]+b.edges[:]+b.faces[:],plane_co=(0,0,cut),plane_no=plane,clear_outer=True)
    rim=np.array([p for e in r['geom_cut'] if isinstance(e,bmesh.types.BMEdge) for p in [np.array(e.verts[0].co)*(1-k/6)+np.array(e.verts[1].co)*(k/6) for k in range(7)]]); b.to_mesh(ob.data); b.free()
    for q in ob.data.polygons: q.use_smooth=True
    P,N,U,T,mi=corner(ob); C=np.zeros((len(P),4)); C[:,0]=1; C[:,1]=np.clip(P[:,2]/cut,0,1)
    # The sawn face is a fan out to the bark, following its outline.
    c=(rim.min(0)+rim.max(0))/2; k=(72,36,16)[len(levels)]; ang=np.arctan2(rim[:,1]-c[1],rim[:,0]-c[0]); far=np.linalg.norm((rim-c)[:,:2],axis=1); at=np.linspace(-np.pi,np.pi,k,endpoint=False); R=np.array([far[np.abs(np.angle(np.exp(1j*(ang-q))))<3.6/k].max(initial=0) for q in at]); R=np.where(R<=0,np.median(R[R>0]),R)
    lift=lambda x,y:cut-(x*plane[0]+y*plane[1])/plane[2]; ex,ey=c[0]+R*np.cos(at)*1.004,c[1]+R*np.sin(at)*1.004; Q=np.vstack([[c[0],c[1],lift(c[0],c[1])],np.stack([ex,ey,lift(ex,ey)],1)]); big=R.max(); V=np.vstack([[.5,.5],np.stack([.5+np.cos(at)*.48,.5+np.sin(at)*.48],1)])
    nn=plane/np.linalg.norm(plane); K=np.zeros((k+1,4)); K[:,:2]=1; F=np.array([[0,1+i,1+(i+1)%k] for i in range(k)]); levels.append(merge((P,N,U,C,T,0),(Q,np.tile(nn,(k+1,1)),V,K,F,2))); say('cap radius',round(float(big),2),round(float(R.min()),2),'rim',len(rim)); bpy.data.objects.remove(ob)
save(f'{out}/{name}.bytes',levels)
if name=='Stump1':
    # The sawn face: growth rings, darker heartwood, and cracks from drying.
    n=512; y,x=np.mgrid[0:n,0:n]/n*2-1; rng=np.random.default_rng(5)
    def noise(f):
        G=rng.random((f+2,f+2)); u=(x+1)/2*f; v=(y+1)/2*f; i=u.astype(int); j=v.astype(int); a=u-i; b=v-j; a=a*a*(3-2*a); b=b*b*(3-2*b); return (G[j,i]*(1-a)+G[j,i+1]*a)*(1-b)+(G[j+1,i]*(1-a)+G[j+1,i+1]*a)*b
    x2=x+.10+.08*(noise(3)-.5); y2=y-.06+.08*(noise(3)-.5); r=np.hypot(x2,y2)*(1+.10*(noise(4)-.5)); a=np.arctan2(y2,x2); q=r*21+1.6*noise(5); w=q-np.floor(q); late=np.clip((w-.55)/.4,0,1)**2
    c=np.array([.76,.56,.33])*np.ones((n,n,1)); heart=np.clip((.58-r)/.12,0,1)[...,None]; c=c*(1-heart)+np.array([.58,.36,.19])*heart; c*=(1-.34*late*(.6+.7*noise(40)))[...,None]; c*=(.86+.28*noise(9))[...,None]*(.93+.14*noise(120))[...,None]; c*=(1-.10*(np.sin(x*150+6*noise(6))>.5))[...,None]
    for i in range(11):
        t=rng.uniform(-3.14,3.14); long=rng.uniform(.45,1.0); d=np.abs(np.angle(np.exp(1j*(a-t-.10*np.sin(r*9+i)))))*r; c*=(1-.72*np.clip(1-d/(.004+.012*r),0,1)*(r<long)*(r>.05))[...,None]
    c*=(1-.55*np.clip((r-.92)/.1,0,1))[...,None]
    im=bpy.data.images.new('cut',n,n); im.pixels.foreach_set(np.concatenate([np.clip(c,0,1),np.ones((n,n,1))],2).astype(np.float32).ravel()); im.file_format='PNG'; im.filepath_raw=out+'/StumpCut_color.png'; im.save()
