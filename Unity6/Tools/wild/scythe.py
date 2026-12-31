import sys; sys.path.insert(0,__file__.replace('\\','/').rsplit('/',1)[0]); from kit import *
from mathutils import Vector
out,wood,steel=sys.argv[sys.argv.index('--')+1:]; fresh(); sc=bpy.context.scene
P=[];U=[];F=[]
def tube(pts,rad,turns=14,u0=0,u1=.5,vscale=.75,cap=True):
    """A round bar along a curve; wood grain runs along it."""
    b=len(P); pts=[Vector(p) for p in pts]; run=0; ref=Vector((1,0,0))
    for i,p in enumerate(pts):
        t=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized(); a=t.cross(ref).normalized(); c=t.cross(a); run+=(p-pts[i-1]).length if i else 0; r=rad(i/(len(pts)-1))
        for k in range(turns+1): q=k/turns*2*math.pi; P.append(p+(a*math.cos(q)+c*math.sin(q))*r); U.append((u0+(u1-u0)*(.02+.96*k/turns),(run*vscale)%1 if False else run*vscale))
    for i in range(len(pts)-1):
        for k in range(turns): x=b+i*(turns+1)+k; F.append((x,x+1,x+turns+2,x+turns+1))
    if cap:
        for e,fl in ((0,1),(len(pts)-1,0)):
            c=len(P); P.append(pts[e]); U.append(((u0+u1)/2,U[b+e*(turns+1)][1]))
            for k in range(turns): x=b+e*(turns+1)+k; F.append((c,x,x+1) if fl else (c,x+1,x))
def curve(cs,n):
    c=[Vector(x) for x in cs]; r=[]
    for i in range(n):
        t=i/(n-1)*(len(c)-1); j=min(int(t),len(c)-2); f=t-j; a,b,d,e=c[max(j-1,0)],c[j],c[j+1],c[min(j+2,len(c)-1)]; r.append(.5*((2*b)+(d-a)*f+(2*a-5*b+4*d-e)*f*f+(3*b-a-3*d+e)*f**3))
    return r
# the snath: 1.5 m of steam-bent ash, Z along it, bowed in Y; blade end at the top
snath=curve([(0,.02,-.02),(0,-.035,.25),(0,-.06,.55),(0,-.005,.85),(0,.075,1.12),(0,.085,1.36),(0,.03,1.52)],56); tube(snath,lambda t:.0165+.004*math.sin(t*3.14)-.002*t)
def at(z): return min(snath,key=lambda p:abs(p.z-z))
for z,a in ((.42,-.35),(.84,.35)): # nibs: turned grips on iron loops
    p=at(z); d=Vector((-math.cos(a),math.sin(a)*.6,.12)).normalized(); tube([p-Vector((0,0,.012)),p+Vector((0,0,.012))],lambda t:.0225,14,.52,.72,.75); tube([p+d*(.015+.0085*i) for i in range(16)],lambda t:.0085+.0075*math.sin(min(1,t*1.15)*2.7)+.002*t,12)
e=snath[-1]; tube([e-Vector((0,0,.075)),e-Vector((0,0,.004))],lambda t:.0205,14,.52,.74,.75); tube([e-Vector((0,0,.03)),e-Vector((0,0,.018))],lambda t:.0235,14,.52,.74,.75)
# blade: 70 cm, curved, thin with a rolled back rib
n=40; b=len(P); base=e+Vector((0,.018,-.035)); rows=[]
for i in range(n+1):
    t=i/n; ang=t*.62; x=.74*(math.sin(ang)/.62) if ang else 0; drop=.74*(1-math.cos(ang))/.62; c=base+Vector((-x*1.02-.0,.0,-drop*1.0+.03*math.sin(t*3.1)))
    tan=Vector((-math.cos(ang),0,-math.sin(ang))); nor=Vector((math.sin(ang),0,-math.cos(ang))); w=.062*min(1,.35+t*7)*(1-t**3.2)+.002; up=Vector((0,1,0))
    prof=[c-nor*.004+up*.0045,c+nor*.004+up*.0045,c+nor*.007+up*.0012,c+nor*w,c+nor*.007-up*.0012,c-nor*.004-up*.0025]
    for k,q in enumerate(prof): P.append(q); U.append((.76+.22*(k/5),t*.9+.05))
for i in range(n):
    for k in range(6): x=b+i*6+k; y=b+i*6+(k+1)%6; F.append((x,x+6,y+6,y))
F.append(tuple(b+k for k in range(6)))
m=bpy.data.meshes.new('Scythe'); m.from_pydata([tuple(p) for p in P],[],F); u=m.uv_layers.new(name='uv')
for l in m.loops: u.data[l.index].uv=U[l.vertex_index]
import bmesh; bm=bmesh.new(); bm.from_mesh(m); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bmesh.ops.triangulate(bm,faces=bm.faces); bm.to_mesh(m); bm.free()
for p in m.polygons: p.use_smooth=True
o=bpy.data.objects.new('Scythe',m); sc.collection.objects.link(o); md=o.modifiers.new('e','EDGE_SPLIT'); md.split_angle=.7; o.data=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear()
p,nn,uu,t,mi=corner(o); C=np.zeros((len(p),4)); C[:,0]=1; save(f'{out}/Scythe.bytes',[(p,nn,uu,C,[t])])
def px(path,w,h):
    im=bpy.data.images.load(path); im.scale(w,h); a=np.empty(w*h*4,np.float32); im.pixels.foreach_get(a); return a.reshape(h,w,4)[...,:3]
for kind in ('base','normal'):
    a=np.zeros((1024,1024,4),np.float32); a[...,3]=1; w=px(wood%('diff' if kind=='base' else 'nor_gl'),1024,1024); s=px(steel%('diff' if kind=='base' else 'nor_gl'),1024,1024)
    if kind=='base': w=np.clip((w-w.mean((0,1)))*.75+np.array([.44,.31,.19]),0,1); s=np.clip((s-s.mean())*.9+np.array([.36,.355,.35]),0,1); s[:,770:]=np.clip(s[:,770:]*(1+.5*np.clip((np.arange(254)/254)[None,:,None],0,1)**2),0,1)
    a[:,:532,:3]=w[:,246:778]; a[:,532:,:3]=s[:,532:]
    im=bpy.data.images.new(kind,1024,1024); im.pixels.foreach_set(a.ravel()); im.filepath_raw=f'{out}/Scythe_{kind}.png'; im.file_format='PNG'; im.save()
