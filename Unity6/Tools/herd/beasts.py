# Turns the skinned horse and cow into what the game reads: three levels of detail, hair in locks, coats, and everything a saddle horse wears.
import sys,pickle,json; sys.path.insert(0,__file__.replace('\\','/').rsplit('/',1)[0]); from kit import *; from mathutils import Vector; from mathutils.bvhtree import BVHTree; from mathutils.kdtree import KDTree
S,which,OUT=sys.argv[sys.argv.index('--')+1:][:3]; rnd=np.random.default_rng(7); EYEX,EYEY,EYEZ=.080,-1.417,1.783; bpy.ops.wm.open_mainfile(filepath=S+f'/herd/{which}.blend'); sc=bpy.context.scene
BONES=pickle.load(open(S+f'/herd/{which}_bones.pkl','rb')); names=[b[0] for b in BONES]; NB=len(names); ix={n:i for i,n in enumerate(names)}; head={b[0]:np.array(b[2]) for b in BONES}
def smooth(a,b,x): x=np.clip((x-a)/(b-a),0,1); return x*x*(3-2*x)
def weights(o):
    W=np.zeros((len(o.data.vertices),NB),np.float32); g=[ix.get(v.name,0) for v in o.vertex_groups]
    for v in o.data.vertices:
        for e in v.groups: W[v.index,g[e.group]]+=e.weight
    return W
def level(o,count):
    n=o.copy(); n.data=o.data.copy(); sc.collection.objects.link(n); n.modifiers.clear(); n.parent=None; thin(n,count); W=weights(n); m=n.data; m.calc_loop_triangles(); P,N,U,T,_=corner(n)
    kd=KDTree(len(m.vertices)); [kd.insert(v.co,v.index) for v in m.vertices]; kd.balance(); w=W[[kd.find(p)[1] for p in P]]; bpy.data.objects.remove(n); return P,N,U,w,T
def rigid(n,b): W=np.zeros((n,NB),np.float32); W[:,ix[b]]=1; return W
def join(bits):
    n=0; P=[];N=[];U=[];W=[];T=[]
    for p,a,u,w,t in bits: P.append(p);N.append(a);U.append(u);W.append(w);T.append(np.asarray(t)+n); n+=len(p)
    return tuple(np.concatenate(x) for x in (P,N,U,W,T))
def write(path,levels,marks):
    with open(path,'wb') as f:
        f.write(b'DCS1'+struct.pack('<i',NB))
        for a,p,x,y in BONES: f.write(struct.pack('<B',len(a))+a.encode()+struct.pack('<i3f',ix[p] if p else -1,x[0],x[2],x[1]))
        f.write(struct.pack('<i',len(marks)))
        for a,(b,x) in marks.items(): f.write(struct.pack('<B',len(a))+a.encode()+struct.pack('<i3f',ix[b],x[0],x[2],x[1]))
        f.write(struct.pack('<i',len(levels)))
        for sheets in levels:
            P,N,U,W=[np.concatenate([s[k] for s in sheets]) for k in range(4)]; N=N/np.maximum(1e-6,np.linalg.norm(N,axis=1,keepdims=True)); f.write(struct.pack('<ii',len(P),len(sheets)))
            o=np.argsort(-W,1)[:,:4]; w=np.take_along_axis(W,o,1); w/=w.sum(1,keepdims=True); q=np.floor(w*255); q[:,0]+=255-q.sum(1)
            d=np.zeros(len(P),dtype=[('p','<f4',3),('n','i1',4),('u','<f4',2),('b','u1',4),('w','u1',4)]); d['p']=P[:,[0,2,1]]; d['n'][:,:3]=np.round(N[:,[0,2,1]]*127); d['u']=U; d['b']=o; d['w']=q; f.write(d.tobytes()); base=0
            for s in sheets: T=s[4]+base; base+=len(s[0]); f.write(struct.pack('<i',len(T))); f.write(T[:,[0,2,1]].astype('<u4' if len(P)>65535 else '<u2').tobytes())
    say(os.path.basename(path),[[len(s[4]) for s in l] for l in levels],os.path.getsize(path)//1000,'KB')
def picture(name,a,jpg=True,data=False):
    h,w=a.shape[:2]; im=bpy.data.images.new(name,w,h,alpha=a.shape[2]==4 and not jpg); im.colorspace_settings.name='Non-Color' if data else 'sRGB'; b=np.ones((h,w,4),np.float32); b[...,:a.shape[2]]=np.clip(a,0,1)
    if not jpg: im.alpha_mode='CHANNEL_PACKED'
    im.pixels.foreach_set(b.ravel()); im.filepath_raw=OUT+'/'+name+('.jpg' if jpg else '.png'); im.file_format='JPEG' if jpg else 'PNG'; sc.render.image_settings.quality=93; im.save(quality=93) if jpg else im.save(); say(name,a.shape,os.path.getsize(im.filepath_raw)//1000,'KB')
def load(p): im=bpy.data.images.load(p); w,h=im.size; a=np.empty(w*h*im.channels,np.float32); im.pixels.foreach_get(a); return a.reshape(h,w,-1)
def bigger(a): # twice the size, softly
    b=np.repeat(np.repeat(a,2,0),2,1); return (b+np.roll(b,1,0)+np.roll(b,1,1)+np.roll(np.roll(b,1,0),1,1))/4
def where(P,U,T,size):
    """The place on the body that every point of the picture is painted on."""
    out=np.full((size,size,3),np.nan,np.float32); uv=U[T]*size-.5; pos=P[T]
    for t,q in zip(uv,pos):
        lo=np.maximum(np.floor(t.min(0))-1,0).astype(int); hi=np.minimum(np.ceil(t.max(0))+2,size).astype(int)
        if (hi<=lo).any(): continue
        x,y=np.meshgrid(np.arange(lo[0],hi[0]),np.arange(lo[1],hi[1])); d=(t[1,1]-t[2,1])*(t[0,0]-t[2,0])+(t[2,0]-t[1,0])*(t[0,1]-t[2,1])
        if abs(d)<1e-9: continue
        a=((t[1,1]-t[2,1])*(x-t[2,0])+(t[2,0]-t[1,0])*(y-t[2,1]))/d; b=((t[2,1]-t[0,1])*(x-t[2,0])+(t[0,0]-t[2,0])*(y-t[2,1]))/d; c=1-a-b; k=(a>-.06)&(b>-.06)&(c>-.06); out[lo[1]:hi[1],lo[0]:hi[0]][k]=(a[...,None]*q[0]+b[...,None]*q[1]+c[...,None]*q[2])[k]
    for _ in range(5): # a little past the edges
        bad=np.isnan(out[...,0]); acc=np.zeros_like(out); cnt=np.zeros(out.shape[:2])
        for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)): r=np.roll(out,(dy,dx),(0,1)); ok=~np.isnan(r[...,0]); acc[ok]+=r[ok]; cnt[ok]+=1
        k=bad&(cnt>0); out[k]=acc[k]/cnt[k][:,None]
    return out
def lattice(p,f,seed):
    q=np.nan_to_num(p)*f; i=np.floor(q).astype(int); u=q-i; u=u*u*(3-2*u); g=np.random.default_rng(seed).random((64,64,64)); r=0
    for dx in (0,1):
        for dy in (0,1):
            for dz in (0,1): r=r+g[(i[...,0]+dx)&63,(i[...,1]+dy)&63,(i[...,2]+dz)&63]*(u[...,0] if dx else 1-u[...,0])*(u[...,1] if dy else 1-u[...,1])*(u[...,2] if dz else 1-u[...,2])
    return r
def cells(p,f,seed):
    q=np.nan_to_num(p)*f; i=np.floor(q).astype(int); r=np.random.default_rng(seed).random((32,32,32,3)); best=np.full(q.shape[:-1],9.)
    for dx in (-1,0,1):
        for dy in (-1,0,1):
            for dz in (-1,0,1): j=i+[dx,dy,dz]; c=j+r[j[...,0]&31,j[...,1]&31,j[...,2]&31]; best=np.minimum(best,np.linalg.norm(q-c,axis=-1))
    return best
body=bpy.data.objects['hide']; eyes=[o for o in sc.objects if o.name.startswith('eye')]
if which=='horse':
    for o in eyes:
        co=np.array([v.co for v in o.data.vertices]); 
        for s_ in (-1,1):
            k_=np.sign(co[:,0])==s_; c_=(co[k_].min(0)+co[k_].max(0))/2; r_=np.ptp(co[k_][:,1])/2; d_=Vector((s_*.3,-1.408,1.787)); co[k_]=(co[k_]-c_)/r_*.0205+[s_*EYEX,EYEY,EYEZ]
        o.data.vertices.foreach_set('co',co.astype(np.float32).ravel()); o.data.update()
def eye(o,count):
    n=o.copy(); n.data=o.data.copy(); sc.collection.objects.link(n); thin(n,count); P,N,U,T,_=corner(n); bpy.data.objects.remove(n); U=U if which=='cow' else U*0+[.07,.414]; return P,N,U,rigid(len(P),'head'),T
full=level(body,10**7); say('full',len(full[4])); skin=KDTree(len(full[0])); [skin.insert(p,i) for i,p in enumerate(full[0])]; skin.balance(); tree=BVHTree.FromPolygons([Vector(p) for p in full[0]],[tuple(int(i) for i in t) for t in full[4]])
def borrow(P): # the weights of the skin underneath
    W=np.zeros((len(P),NB),np.float32)
    for i,p in enumerate(P):
        for c,j,d in skin.find_n(Vector(p),4): W[i]+=full[3][j]/(d+.004)
    return W/W.sum(1,keepdims=True)
if which=='cow':
    counts=(15000,5000,1500); L=[]
    for k,c in enumerate(counts): L.append([level(body,c),join([eye(e,(300,90,30)[k]) for e in eyes])])
    write(OUT+'/Cow.bytes',L,dict(back=('back',head['back']))); a=load(S+'/beast/cow_Image_0.png')[...,:3]; lum=a@[.3,.59,.11]; mx,mn=a.max(-1),a.min(-1); warm=(mx-mn); dark=1-smooth(.30,.42,lum+warm*.9); dark=np.maximum(dark,(1-smooth(.06,.11,warm))*(1-smooth(.62,.72,lum))); dark=dark*(lum>.02)
    for i in range(2): dark=(dark+np.roll(dark,1,0)+np.roll(dark,-1,0)+np.roll(dark,1,1)+np.roll(dark,-1,1))/5
    picture('Cow1_color',a*[1,.97,.93])
    for n,c in (('Cow2',(.30,.18,.105)),('Cow3',(.43,.225,.13))): picture(n+'_color',a*(1-dark[...,None])+np.clip((lum/.2)[...,None]**.8*np.array(c),0,.8)*dark[...,None])
    e=load(S+'/beast/cow_Image_1.png')[...,:3]; e=e[::2,::2]; picture('CowEye_color',e*.55); sys.exit()
# ---- hair, along the artist's own strands
def path(v):
    c=v-v.mean(0); ax=np.linalg.svd(c,full_matrices=False)[2][0]; t=c@ax; o=np.argsort(t); g=np.diff(t[o]); cut=np.flatnonzero(g>.33*g.max())+1; q=np.array([v[s].mean(0) for s in np.split(o,cut)]); return q if q[0,2]>q[-1,2] else q[::-1]
locks=pickle.load(open(S+'/herd/locks.pkl','rb')); P0=[[path(v) for v in k if 8<=len(v)<=20 and np.linalg.norm(np.ptp(v,0))>.24] for k in locks]; P0=[[p for p in k if 3<=len(p)<=7] for k in P0]
tails=[p for p in P0[0] if p[:,1].min()>.35]; manes=[p for k in (1,3,4,5) for p in P0[k]]; say('paths',len(tails),len(manes))
def spread(all_,n):
    F=np.array([np.concatenate([p[0],p[-1]]) for p in all_]); pick=[int(np.argmin(F[:,1]))]; d=np.linalg.norm(F-F[pick[0]],axis=1)
    while len(pick)<min(n,len(F)): i=int(np.argmax(d)); pick.append(i); d=np.minimum(d,np.linalg.norm(F-F[i],axis=1))
    return [all_[i] for i in pick]
def curve(p,n):
    p=np.vstack([2*p[0]-p[1],p,2*p[-1]-p[-2]]); s=np.linspace(0,len(p)-3-1e-6,n); i=s.astype(int); f=(s-i)[:,None]; a,b,c,d=p[i],p[i+1],p[i+2],p[i+3]; return .5*(2*b+(c-a)*f+(2*a-5*b+4*c-d)*f*f+(3*b-a-3*c+d)*f**3)
tb=['tail1','tail2','tail3','tail4','tail5']; tz=np.array([head[b][2] for b in tb])
def lock(p,wide,rows,tail):
    q=curve(p,rows)
    if tail:
        m=np.interp(-q[:,2],-tz,[head[b][1] for b in tb]); k=np.interp(-q[:,2],[-1.45,-1.25,-1.0,-.7],[.45,.55,.8,1]); q[:,1]=m+(q[:,1]-m)*k; q[:,0]*=k; q[0]=[q[0,0]*.5,head['tail1'][1]-.03,min(q[0,2],head['tail1'][2])]
    tg=np.gradient(q,axis=0); tg/=np.linalg.norm(tg,axis=1,keepdims=True); n=np.empty_like(q)
    if tail:
        mid=np.stack([np.zeros(rows),np.interp(-q[:,2],-tz,[head[b][1] for b in tb])],1); n[:,:2]=q[:,:2]-mid; n[:,2]=0
    else:
        for i,x in enumerate(q): n[i]=full[1][skin.find(Vector(x))[1]]
        n[:,0]+=.35*np.sign(q[-1,0]); q=q+n/np.linalg.norm(n,axis=1,keepdims=True)*(rnd.uniform(.0,.02)*np.linspace(0,1,rows)[:,None]); q[0]-=[0,0,.012]
    n/=np.maximum(1e-4,np.linalg.norm(n,axis=1,keepdims=True)); b=np.cross(tg,n); b/=np.maximum(1e-4,np.linalg.norm(b,axis=1,keepdims=True)); n=np.cross(b,tg); a=rnd.uniform(-.45,.45); b=b*np.cos(a)+n*np.sin(a); w=wide*rnd.uniform(.75,1.25)*np.linspace(.8,1.15,rows)[:,None]
    P=np.concatenate([q-b*w/2,q+n*w*.10,q+b*w/2]); N=np.concatenate([n-b*.5,n,n+b*.5]); c=rnd.integers(0,4); flip=rnd.random()<.5; u=np.array([c,c+.5,c+1])/4; u=u[::-1] if flip else u; U=np.stack([np.repeat(u,rows),np.tile(np.linspace(.995,.02,rows),3)],1)
    T=[t for s in (0,1) for i in range(rows-1) for t in ((s*rows+i,s*rows+i+1,(s+1)*rows+i),((s+1)*rows+i,s*rows+i+1,(s+1)*rows+i+1))]
    if tail:
        W=np.zeros((3*rows,NB),np.float32); f=np.clip(np.interp(-np.tile(q[:,2],3),-tz,np.arange(5))-.35,0,4); i=np.minimum(f.astype(int),3)
        for r in range(3*rows): W[r,ix[tb[i[r]]]]=1-(f[r]-i[r]); W[r,ix[tb[i[r]+1]]]=f[r]-i[r]
    else: W=np.repeat(borrow(q[:1]),3*rows,0)
    return P,N,U,W,np.array(T)
manes+=[(lambda q:(q[0]+(q-q[0])*np.array([1,1,.62]))*[-1,1,1]*[1,1,1]+[2*q[0,0]*0,0,0])(p) for p in manes[::3]]
fore=[p[0]+(p-p[0])*.72 for p in manes if p.mean(0)[1]<-1.27]; say('forelock',len(fore)); hair=[]
for nt,nm,nf,wd,rows in ((54,110,8,1,8),(20,44,5,1.7,4),(9,18,2,2.9,3)): rnd=np.random.default_rng(3); hair.append(join([lock(p,.062*wd,rows,True) for p in spread(tails,nt)]+[lock(p,.066*wd,rows,False) for p in spread(manes,nm)]+[lock(p,.05*wd,rows,False) for p in spread(fore,nf)]))
H,Wd=1024,512; A=np.zeros((H,Wd)); C=np.zeros((H,Wd)); xs=np.arange(Wd)
for c in range(4):
    for s in range(64):
        x0=c*128+64+rnd.normal()*(22 if s>8 else 30); end=rnd.uniform(.55,1.0) if s>8 else rnd.uniform(.3,.8); y=np.arange(int(end*H)); f=y/H; x=x0+(x0-c*128-64)*f*.35+rnd.uniform(-10,10)*f+4*np.sin(f*rnd.uniform(2,6)+rnd.uniform(0,6)); x=np.clip(x,c*128+5,c*128+122); r=rnd.uniform(1.1,2.3)*np.clip((end-f)/.12,.25,1); tone=rnd.uniform(.55,1.25)
        for d in range(-4,5): xi=np.round(x).astype(int)+d; a=np.clip(r-np.abs(xi-x)+.5,0,1); k=H-1-y; C[k,xi]=C[k,xi]*(1-a)+tone*a; A[k,xi]=np.maximum(A[k,xi],a)
acc,wt=C.copy(),(A>.02).astype(float); acc*=wt
for r in (1,2,4,8,16): acc=sum(np.roll(acc,(a*r,b*r),(0,1)) for a in (-1,0,1) for b in (-1,0,1)); wt=sum(np.roll(wt,(a*r,b*r),(0,1)) for a in (-1,0,1) for b in (-1,0,1))
C=np.where(A>.02,C,acc/np.maximum(wt,1e-6)); g=np.clip(C*.48,0,1); picture('Hair_leaf',np.dstack([g,g,g,A]),False)
# ---- tack
def strap(c,u,v,a0,a1,n,wide,off,far,uv,closed=False):
    """A strap round the body: cast out from its middle to the skin, in the plane of u and v."""
    c,u,v=(np.array(x,float) for x in (c,u,v)); u/=np.linalg.norm(u); v/=np.linalg.norm(v); ax=np.cross(u,v); ax/=np.linalg.norm(ax); pts=[]; last=None
    for a in np.linspace(a0,a1,n):
        d=u*np.cos(a)+v*np.sin(a); o=c.copy(); hit=None; run=0
        while run<far:
            h=tree.ray_cast(Vector(o),Vector(d),far-run)
            if h[0] is None: break
            hit=np.array(h[0]); run=np.linalg.norm(hit-c)+.002; o=c+d*run
        pts.append(hit if hit is not None else (last if last is not None else c+d*far*.5)); last=pts[-1]
    q=np.array(pts)
    for _ in range(2): q[1:-1]=(q[:-2]+2*q[1:-1]+q[2:])/4
    if closed: q[0]=q[-1]=(q[1]+q[-2])/2
    return sew(q,ax,c,wide,off,uv)
def sew(q,ax,c,wide,off,uv):
    n=len(q); tg=np.gradient(q,axis=0); tg/=np.maximum(1e-6,np.linalg.norm(tg,axis=1,keepdims=True)); ax=np.broadcast_to(ax,q.shape); nn=np.cross(tg,ax); nn*=np.sign(((q-c)*nn).sum(1))[:,None]; nn/=np.linalg.norm(nn,axis=1,keepdims=True); s=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(q,axis=0),axis=1))])
    sect=((-.5,-.004,-1),(-.46,off,-.6),(.46,off,.6),(.5,-.004,1)); u0,v0,u1,v1,rep=uv; P=np.concatenate([q+ax*wide*a+nn*h for a,h,_ in sect]); N=np.concatenate([nn+ax*t for _,_,t in sect]); U=np.concatenate([np.stack([np.full(n,u0+(u1-u0)*f),v0+(v1-v0)*((s/rep)%1 if False else s/rep)],1) for f in (0,.06,.94,1)])
    T=[t for k in range(3) for i in range(n-1) for t in ((k*n+i,k*n+i+1,(k+1)*n+i),((k+1)*n+i,k*n+i+1,(k+1)*n+i+1))]; T=np.array(T); f=np.cross(P[T[:,1]]-P[T[:,0]],P[T[:,2]]-P[T[:,0]]); w=(f*N[T[:,0]]).sum(1)<0; T[w]=T[w][:,[0,2,1]]; return P,N,U,borrow(P),T
at=lambda u,v:np.array([0,-((u-.5)*4.5088*.8175-.025*4.5088*.8175),(.6615-v)*4.5088*.8175])
LEATHER=(.52,0,.70,1,.55); CORD=(.72,0,.98,1,.55); pi=np.pi; bits=[]
sx,sz=-.215,0 # where the saddle sits along the back
def top(y):
    h=tree.ray_cast(Vector((0,y,1.2)),Vector((0,0,1)),1.2); return h[0][2]
# blanket: a cloth laid over the back
nx,ny=21,15; cy=sx+.02; G=np.zeros((ny,nx,3))
for j in range(ny):
    y=cy+(j/(ny-1)-.5)*.80; c=Vector((0,y,1.18)); far=.55
    for i in range(nx):
        a=(i/(nx-1)-.5)*2*1.72; d=Vector((np.sin(a),0,np.cos(a))); h=tree.ray_cast(c,d,far); G[j,i]=h[0]
for _ in range(4): G[1:-1]=(G[:-2]+2*G[1:-1]+G[2:])/4; G[:,1:-1]=(G[:,:-2]+2*G[:,1:-1]+G[:,2:])/4
mid=np.array([0,0,1.2]); R=G-mid*[1,0,1]; R[...,1]=0; R/=np.linalg.norm(R,axis=-1,keepdims=True); G=G+R*.014
V=G.reshape(-1,3); tx=np.gradient(G,axis=1); ty=np.gradient(G,axis=0); NN=np.cross(tx,ty); NN*=np.sign((NN*R).sum(-1))[...,None]; UU=np.stack(np.meshgrid(np.linspace(.01,.49,ny),np.linspace(0,1,nx),indexing='ij'),-1)
T=[t for j in range(ny-1) for i in range(nx-1) for t in ((j*nx+i,j*nx+i+1,(j+1)*nx+i),((j+1)*nx+i,j*nx+i+1,(j+1)*nx+i+1))]; T=np.array(T); f=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); w=(f*NN.reshape(-1,3)[T[:,0]]).sum(1)<0; T[w]=T[w][:,[0,2,1]]
# its edge, turned down to the hide
rim=[(0,i) for i in range(nx)]+[(j,nx-1) for j in range(ny)]+[(ny-1,i) for i in range(nx-1,-1,-1)]+[(j,0) for j in range(ny-1,-1,-1)]; a=np.array([G[r] for r in rim]); b=a-np.array([R[r] for r in rim])*.018; nr=len(rim); ctr=V.mean(0); en=a-ctr
RT=np.array([t for i in range(nr-1) for t in ((i,i+1,nr+i),(nr+i,i+1,nr+i+1))]); ru=np.array([UU[r] for r in rim]); blanket=join([(V,NN.reshape(-1,3),UU.reshape(-1,2),borrow(V),T),(np.concatenate([a,b]),np.concatenate([en,en]),np.concatenate([ru,ru]),borrow(np.concatenate([a,b])),RT)])
bits.append(blanket)
girth=sx-.13; bits.append(strap((0,girth,1.12),(1,0,0),(0,0,1),-pi-.35,.35,40,.105,.012,.6,CORD)); bits.append(strap((0,sx+.24,1.12),(1,0,0),(0,0,1),-pi-.25,.25,36,.035,.008,.6,LEATHER))
# breast collar, from the saddle round the chest
bits.append(strap((0,sx-.25,1.10),(1,0,-.02),(0,-1,-.16),-.05,pi+.05,44,.045,.008,1.0,LEATHER)); q=np.array([tree.ray_cast(Vector((0,sx-.3,z)),Vector((0,-1,0)),1)[0] for z in np.linspace(1.0,.86,5)]); 
# bridle
poll,eye_,mouth,nose=at(.853,.128),at(.905,.177),at(.938,.262),at(.965,.25); hc=at(.885,.20); axis=at(.945,.235)-at(.865,.155); axis/=np.linalg.norm(axis); up=np.cross([1,0,0],axis); up*=np.sign(up[2]); X=np.array([1,0,0])
cp=mouth-poll; cp/=np.linalg.norm(cp); cc=(poll+mouth)/2+np.array([0,0,0]); perp=np.cross([1,0,0],cp)
m0=poll+(mouth-poll)*.30; bits.append(strap(m0,X,-cp,-1.31,pi+1.31,90,.022,.007,.47,LEATHER))           # cheeks, over the poll
b0=at(.884,.165); bits.append(strap(b0,X,up,-.05,pi+.05,40,.024,.008,.135,LEATHER))                      # brow
n0=at(.922,.215); bits.append(strap(n0,X,up,0,2*pi,64,.026,.008,.20,LEATHER,True))                       # nose
t0=at(.862,.178); bits.append(strap(t0,X,poll-t0+np.array([0,0,.0]),pi-.1,2*pi+.1,24,.018,.006,.30,LEATHER)) # throat
def rings(k):
    out=[]
    for s in (-1,1): # bit rings and shanks
        h=tree.ray_cast(Vector((s*.3,mouth[1],mouth[2]+.006)),Vector((-s,0,0)),.3); p=np.array(h[0])+[s*.008,0,0]; out.append(p); n,m=(14,6) if k==0 else (8,3); r,w=.030,.0045; a=np.linspace(0,2*pi,n,endpoint=False); b=np.linspace(0,2*pi,m,endpoint=False); PP=[];NN=[]
        for i in a:
            for j in b: d=np.array([0,np.cos(i),np.sin(i)]); e=d*np.cos(j)+np.array([1,0,0])*np.sin(j); PP.append(p+d*r+e*w); NN.append(e)
        T=[t for i in range(n) for j in range(m) for t in ((i*m+j,((i+1)%n)*m+j,i*m+(j+1)%m),(i*m+(j+1)%m,((i+1)%n)*m+j,((i+1)%n)*m+(j+1)%m))]; yield_.append((np.array(PP),np.array(NN),np.full((n*m,2),.99),rigid(n*m,'head'),np.array(T)))
    return out
yield_=[]; bitp=rings(0); tack0=join(bits+yield_)
# the saddle itself
before=set(sc.objects); bpy.ops.import_scene.gltf(filepath=S+'/obja/8bde6991.glb'); new=[o for o in sc.objects if o not in before]; sm=[o for o in new if o.type=='MESH']; sm.sort(key=lambda o:o.name); k=1.13; PP=[];geo=[]
for i,o in enumerate(sm):
    if i<8: continue
    M=np.array(o.matrix_world); co=np.array([v.co for v in o.data.vertices])@M[:3,:3].T+M[:3,3]; geo.append((o,co))
allp=np.concatenate([c for _,c in geo]); mids=allp[(abs(allp[:,1])<.03)&(abs(allp[:,0])<.18)]; low=min(mids[:,2]); say('saddle under',round(float(low),3),'back',round(top(sx),3)); lift=top(sx)+.028-low*k
fit=lambda c:np.stack([c[:,1]*k*1.06,-c[:,0]*k+sx,c[:,2]*k+lift],1)
cloth=BVHTree.FromPolygons([Vector(p) for p in V],[tuple(int(i) for i in t) for t in T])
def clear(q,wool=None):
    q=q.copy()
    for i,x in enumerate(q):
        if x[2]>1.47 and abs(x[0])<.10: continue
        c=Vector((0,x[1],min(x[2],1.2))); d=Vector(x)-c; l=d.length; h=cloth.ray_cast(c,d.normalized(),1)
        if h[0] is None: h=tree.ray_cast(c,d.normalized(),1)
        if h[0] is not None and h[3]+.007>l: q[i]=np.array(c+d.normalized()*(h[3]+(.001 if wool is not None and wool[i] else .009+.25*max(0,l-h[3]+.03))))
    return q
geo=[(o,c) for o,c in geo]; fit0=fit; fit=lambda c:clear(fit0(c))
def wool(o):
    m=o.data; f=np.zeros(len(m.vertices),bool)
    for l in m.loops:
        u=m.uv_layers.active.data[l.index].uv
        if u[0]<.43 and .33<u[1]<.80: f[l.vertex_index]=True
    return f
for o,c in geo: o.data.vertices.foreach_set('co',clear(fit0(c),wool(o)).astype(np.float32).ravel()); o.matrix_world=Matrix.Identity(4); o.parent=None; o.data.update()
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o,_ in geo]; bpy.context.view_layer.objects.active=geo[0][0]; bpy.ops.object.join(); sad=bpy.context.view_layer.objects.active; sad.matrix_world=Matrix.Identity(4)
def saddle(c): n=sad.copy(); n.data=sad.data.copy(); sc.collection.objects.link(n); weld(n,1e-5); thin(n,c); P,N,U,T,_=corner(n); bpy.data.objects.remove(n); return P,N,U,rigid(len(P),'back'),T
sp=fit(np.concatenate([c for i,(o,c) in enumerate(geo) if i+8 in (18,48)])) ; st={}
for s,n in ((-1,'R'),(1,'L')): q=sp[np.sign(sp[:,0])==s]; lo=q[q[:,2]<q[:,2].min()+.03]; st[n]=lo.mean(0)+[0,0,.02]
seatp=np.array([0,sx+.03,0]); z=fit0(allp); seat=z[(abs(z[:,0])<.03)&(abs(z[:,1]-seatp[1])<.03)][:,2].max(); marks=dict(bitR=('head',bitp[0]),bitL=('head',bitp[1]),stirrupR=('back',st['R']),stirrupL=('back',st['L']),seat=('back',np.array([0,seatp[1],seat])),back=('back',np.array([0,sx,top(sx)]))); say('marks',{a:np.round(b[1],3).tolist() for a,b in marks.items()})
def less(g,f): # every other ring of a strap is enough far away: thin by Blender
    m=bpy.data.meshes.new('t'); m.from_pydata(g[0].tolist(),[],g[4].tolist()); uv=m.uv_layers.new(); uv.data.foreach_set('uv',g[2][g[4].ravel()].astype(np.float32).ravel()); o=bpy.data.objects.new('t',m); sc.collection.objects.link(o); thin(o,int(len(g[4])*f)); P,N,U,T,_=corner(o); kd=KDTree(len(g[0])); [kd.insert(p,i) for i,p in enumerate(g[0])]; kd.balance(); return P,N,U,g[3][[kd.find(p)[1] for p in P]],T
write(OUT+'/Horse.bytes',[[join([level(body,c)]+[eye(e,(400,90,24)[k]) for e in eyes]),hair[k]] for k,c in enumerate((10**7,6000,1600))],marks)
write(OUT+'/Tack.bytes',[[saddle(9000),tack0],[saddle(2600),less(tack0,.35)],[saddle(700),less(tack0,.12)]],marks)
# ---- pictures
for n,f in (('color','0'),('mask','1'),('normal','2')): a=load(S+f'/beast/saddle_Image_{f}.png')[...,:3]; picture('Saddle_'+n,a*np.array([.80,.95,1.05]) if n=='color' else a,True,n!='color')
a=load(S+'/beast/horse_Image_2.png')[...,:3]; picture('Horse_normal',a,True,True)
N=1024; y,x=np.mgrid[0:N,0:N]/N; t=np.zeros((N,N,3)); mk=np.zeros((N,N,3)); weave=.86+.14*np.sin(x*N*pi/3)*np.sin(y*N*pi/3)+.06*(rnd.random((N,N))-.5); b=x/.5
band=lambda c,w:smooth(w,w*.86,abs(b-c)) ; z=np.abs(((y*14)%1)-.5)*2; col=np.ones((N,N,3))*[.5,.5,.5]; dye=np.ones((N,N)); cream=np.array([.80,.72,.56]); dark=np.array([.10,.085,.08]); teal=np.array([.10,.27,.28])
def lay(m,c):
    global col,dye
    col=col*(1-m[...,None])+np.array(c)*m[...,None]; dye=dye*(1-m)
for c in (.07,.93): lay(band(c,.030),cream); lay(band(c,.012),dark)
for c in (.20,.80): lay(band(c,.05),dark); lay(band(c,.040)*(smooth(.45,.55,z)),cream)
lay(band(.5,.13),cream); lay(band(.5,.115),dark); d=abs(b-.5)/.11+z*.9; lay(smooth(1.0,.94,d),cream); lay(smooth(.66,.60,d),teal); t[:]=col*weave[...,None]; mk[...,0]=dye
u=(x-.5)/.21; lea=(x>=.5)&(x<.71); n=lattice(np.dstack([x*40,y*40,x*0]),1,4)*.5+lattice(np.dstack([x*170,y*170,x*0]),1,5)*.5; L=np.array([.235,.115,.062])*(.72+.5*n)[...,None]; edge=np.clip(np.minimum(x-.52,.70-x)/.016,0,1); L*=(.55+.45*edge)[...,None]; stitch=(abs(np.minimum(x-.52,.70-x)-.022)<.004)&((y*64)%1<.6); L=np.where(stitch[...,None],[.62,.52,.36],L); t=np.where(lea[...,None],L,t); mk[lea]=0
cord=(x>=.71)&(x<.985); c=.5+.5*np.cos((x-.72)/.26*2*pi*13); t=np.where(cord[...,None],np.array([.62,.55,.42])*(.5+.5*c)[...,None]*(.85+.3*n)[...,None],t); steel=x>=.985; t=np.where(steel[...,None],[.55,.55,.56],t); mk[cord|steel]=0
picture('Tack_color',t); picture('Tack_mask',mk,True,True)
# coats
B=load(S+'/beast/horse_Image_0.png')[...,:3]; pos=where(full[0],full[2],full[4],1024); B2,p=bigger(B),np.repeat(np.repeat(pos,2,0),2,1); known=~np.isnan(p[...,0]); p=np.nan_to_num(p); lum=B2@[.3,.59,.11]; sat=(B2.max(-1)-B2.min(-1))/np.maximum(.02,B2.max(-1)); z=p[...,2]; y=p[...,1]
pink=smooth(.08,.16,B2[...,0]-B2[...,1])*smooth(.42,.55,B2[...,0])*smooth(.34,.44,B2[...,2]); white=smooth(.34,.22,sat)*smooth(.42,.58,lum)*(1-pink); inside=known&(y<-1.25)&(z<1.75)&(white>.3)
hoof=smooth(.115,.085,z); eyeb=np.zeros_like(z); brown=np.clip(1-pink-white,0,1); base=np.median(lum[(z>.8)&(y>-.6)&known]); say('bay',round(float(base),3)); shade=np.clip(lum/base,.35,1.7)**.62; grain=1+.10*(rnd.random(z.shape)-.5)+.14*(lattice(p*[1,.35,1],150,9)-.5)+.10*(lattice(p,9,10)-.5); leg=smooth(.78,.42,z); muzzle=smooth(-1.50,-1.60,y)*smooth(1.75,1.60,z); ears=smooth(1.88,1.97,z)*smooth(-1.18,-1.22,y); points=np.clip(np.maximum(np.maximum(leg,muzzle*.9),ears*.8),0,1); belly=smooth(1.05,.85,z)*(1-leg)
mix=lambda a,b,w:a*(1-w[...,None])+b*w[...,None]; whole=lambda c:np.ones(z.shape+(3,))*np.array(c,float)
def coat(name,c,pts,w,socks,extra=None,light=None):
    a=mix(whole(c),whole(light or np.array(c)*1.15),belly); a=mix(a,whole(pts),points*w)
    if extra is not None: a=extra(a)
    a=a*(shade*grain)[...,None]; keep=np.clip(pink+(white if socks else white*(z>.45)),0,1); a=mix(a,B2,keep); hc=whole((.30,.27,.235) if not socks else (.42,.37,.31))*(.8+.4*lattice(p*[1,1,.15],90,3))[...,None]; a=mix(a,hc,hoof); a=np.where(known[...,None],a,B2); picture(name+'_color',a)
coat('Coat1',(.44,.255,.150),(.27,.150,.092),.45,True); coat('Coat2',(.68,.54,.375),(.095,.075,.062),.97,False)
def dapple(a):
    c=cells(p*[1,1,1],11,5)+.25*(lattice(p,24,6)-.5); d=smooth(.18,.62,c); area=smooth(.62,.95,z)*(1-smooth(-.85,-1.15,y)); r=mix(whole((.66,.665,.67)),whole((.355,.36,.375)),d); return mix(a,r,np.clip(area,0,1)*.9)
coat('Coat3',(.52,.522,.53),(.20,.20,.21),.9,False,dapple,(.60,.60,.60))
def patch(a):
    f=lattice(p*[1.15,1,1],2.3,21)*.72+lattice(p,6.5,22)*.22+lattice(p,20,23)*.06; m=smooth(.485,.505,f)*(1-smooth(.62,.52,z))*(1-smooth(-1.36,-1.40,y)); m=np.maximum(m,smooth(-1.10,-1.14,y)*(1-smooth(-1.42,-1.45,y))*smooth(1.5,1.53,z)); return mix(whole((.80,.755,.67)),whole((.37,.19,.105)),m)
coat('Coat4',(.8,.76,.68),(.8,.76,.68),0,True,patch); say('done')
