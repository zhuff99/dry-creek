# blender -b --factory-startup -P tree.py -- out scan object-index name  k=v ...
import sys; sys.path.insert(0,__file__.replace('\\','/').rsplit('/',1)[0]); from kit import *
a=sys.argv[sys.argv.index('--')+1:]; out,src,idx,name=a[0],a[1],int(a[2]),a[3]; opt=dict(x.split('=') for x in a[4:]); G=lambda k,d:type(d)(opt.get(k,d))
fresh(); bpy.ops.import_scene.gltf(filepath=src); objs=sorted([o for o in bpy.data.objects if o.type=='MESH'],key=lambda o:o.name); o=objs[idx]; o.location=(0,0,0); bpy.context.view_layer.update(); g=grab(o); rng=np.random.default_rng(7+idx)
for q in objs: bpy.data.objects.remove(q)
names=[m.name for m in g.mats]; words=G('leaf','leaves,twig').split(','); leaf=np.isin(g.m,[i for i,n in enumerate(names) if any(w in n for w in words)]); H=g.p[:,2].max(); say(name,names,'height',round(float(H),2),'leaf tris',leaf.sum())
wt=np.flatnonzero(~leaf); lab,n=parts(g,wt); cen=g.p[g.t[wt]].mean(1); area=np.bincount(lab,g.a[wt],n); lo=np.full((n,3),1e9); hi=np.full((n,3),-1e9); np.minimum.at(lo,lab,cen); np.maximum.at(hi,lab,cen); L=np.linalg.norm(hi-lo,axis=1)+1e-3; rad=area/(6.283*L)
keep=rad>G('thick',.009)*H/5; say('wood pieces',n,'kept',int(keep.sum()),'area kept %.2f of %.2f'%(area[keep].sum(),area.sum())); wood=wt[keep[lab]]; small=(~keep)&(L<G('twig',.1)*H); bits=np.concatenate([np.flatnonzero(leaf),wt[small[lab]]]); low=np.full(n,1e9); np.minimum.at(low,lab,g.p[g.t[wt]][:,:,2].min(1)); order=np.argsort(-area*keep*np.where((low<H*.04)&(rad>.012*H/5),1e6,1)); rank=np.empty(n,int); rank[order]=np.arange(n)
lab,n=parts(g,bits); w=np.bincount(lab,g.a[bits],n)+1e-9; tc=g.p[g.t[bits]].mean(1); cen=np.stack([np.bincount(lab,tc[:,k]*g.a[bits],n)/w for k in range(3)],1); isleaf=np.bincount(lab,leaf[bits],n)>0; say('leaf pieces',int(isleaf.sum()),'twigs',int((~isleaf).sum()))
# group the leaves into sprays
def group(pts,wt,k,it=14):
    allp=pts; pts,wt=pts[isleaf],wt[isleaf]; c=pts[rng.choice(len(pts),k,False,p=wt/wt.sum())]
    for _ in range(it):
        near=np.concatenate([((q[:,None]-c[None])**2).sum(2).argmin(1) for q in np.array_split(pts,max(1,len(pts)//4000))]); m=np.bincount(near,wt,k); c=np.where(m[:,None]>0,np.stack([np.bincount(near,pts[:,d]*wt,k)/np.maximum(m,1e-9) for d in range(3)],1),c)
    near=np.concatenate([((q[:,None]-c[None])**2).sum(2).argmin(1) for q in np.array_split(allp,max(1,len(allp)//4000))]); m=np.bincount(near[isleaf],minlength=k); d=np.linalg.norm(allp-c[near],axis=1); lim=np.zeros(k); np.maximum.at(lim,near[isleaf],d[isleaf]); near=np.where(isleaf|(d<lim[near]*.8),near,-1); return near,c
trunk=g.p[g.t[wood]].mean(1); 
def axis_at(z):
    s=np.abs(trunk[:,2]-z)<H*.06; return trunk[s].mean(0) if s.any() else np.array([0,0,z])
def frames(near,c,k):
    F=[]
    for i in range(k):
        q=cen[near==i]
        if len(q)<3: F.append(None); continue
        d=q-c[i]; val,vec=np.linalg.eigh(d.T@d); ax=vec[:,2]; root=axis_at(c[i][2]-H*.04); outw=c[i]-root; outw[2]+=.15*H*.2
        if ax@outw<0: ax=-ax
        if G('up',0.)>0: ax=ax+np.array([0,0,G('up',0.)]); ax/=np.linalg.norm(ax)
        nn=vec[:,0]; nn=nn-ax*(nn@ax); nn/=np.linalg.norm(nn)+1e-9; nn=nn if nn[2]>=0 else -nn; side=np.cross(ax,nn); e=np.stack([side,ax,nn]); r=np.abs(d@e.T); F.append((c[i],e,np.percentile(r,94,axis=0)+G('pad',.02)*H/5))
    return F
K=G('sprays',420); near,c=group(cen,w,K); F=frames(near,c,K); size=np.array([max(f[2][0],f[2][1]) if f else 0 for f in F]); dens=np.bincount(near[near>=0],w[near>=0],K)/np.maximum(size,.01)**2
# photograph eight typical sprays
cols,rows=4,2; good=np.argsort(-dens*(np.abs(size-np.median(size[size>0]))<np.median(size)*.35))[:max(24,K//4)]; pick=good[rng.permutation(len(good))[:8]] if len(good)>8 else good; flats=[flat(m,G('ao',.6),H*.03,G('gain',1.)) for m in g.mats]
if G('atlas','') or G('bare',0): pick=[]
for q,i in enumerate(pick):
    ce,e,r=F[i]; s=.485/max(r[0],r[1])/1.12; tri=bits[(near==i)[lab]]; bx,by=q%cols-1.5,.5-q//cols
    def xf(p): z=(p-ce)@e.T*s; z[:,0]=np.clip(z[:,0],-.49,.49)+bx; z[:,1]=np.clip(z[:,1],-.49,.49)+by; return z
    ob=build('s%d'%q,g,tri,None,xf); 
    for k in range(len(ob.data.materials)): ob.data.materials[k]=flats[[m.name for m in g.mats].index(ob.data.materials[k].name)]
px=G('px',512)
if not G('atlas','') and not G('bare',0): shoot(f'{out}/{name}_leaf.png',px*4,px*2,4); say('sprays photographed')
for ob in list(bpy.data.objects): bpy.data.objects.remove(ob)
crown=np.average(cen,axis=0,weights=w); spread=np.percentile(np.linalg.norm(cen-crown,axis=1),92)
def cards(F,planes,grow,uvs=8):
    P=[];N=[];U=[];C=[];T=[]; k=0
    for i,f in enumerate(F):
        if f is None: continue
        ce,e,r=f; q=int(rng.integers(uvs)); flip=rng.random()<.5; h=max(r[0],r[1])*1.12*grow; tone=rng.random(); out_=(ce-crown)/spread; deep=float(np.clip(np.linalg.norm(out_),0,1)); under=np.clip(.5+.5*out_[2],0,1)
        for j in range(planes):
            nn=e[2] if j==0 else e[0]; sd=e[0] if j==0 else -e[2]
            for (x,y) in ((-1,-1),(1,-1),(1,1),(-1,1)):
                p=ce+sd*x*h+e[1]*y*h; P.append(p); puff=(p-crown)*np.array([1,1,1.15]); puff/=np.linalg.norm(puff)+1e-6; v=puff*.8+nn*.25+np.array([0,0,.35]); N.append(v); u=(x if not flip else -x)*.5+.5; U.append(((q%4+.004+u*.992)/4,1-(q//4+1-(.004+(y*.5+.5)*.992))/2)); C.append((np.clip(.36+.64*deep**1.4*(.55+.45*under)+.12*(y>0),0,1),np.clip(p[2]/H,0,1),.5+.5*y,tone))
            T+=[(k,k+1,k+2),(k,k+2,k+3)]; k+=4
    return [np.array(x,np.float32) for x in (P,N,U,C)]+[np.array(T,int),1]
def limbs(count,top=9999):
    sel=wt[(keep&(rank<top))[parts_lab]]; ob=build('wood',g,sel); weld(ob,1e-5); thin(ob,count); P,N,U,T,mi=corner(ob); bpy.data.objects.remove(ob); ground=np.clip(.55+P[:,2]/(H*.12)*.45,0,1); inn=np.clip(np.linalg.norm(P-crown,axis=1)/spread,0,1); C=np.stack([np.minimum(ground,np.where(P[:,2]>crown[2]-spread*.8,.5+.5*inn,1)),np.clip(P[:,2]/H,0,1),np.zeros(len(P)),np.zeros(len(P))],1); return P,N,U,C,T,mi
parts_lab,_=parts(g,wt); trunk_ids=[i for i in np.unique(g.m[wood])]; say('wood sheets',[names[i] for i in trunk_ids],[int((g.m[wood]==i).sum()) for i in trunk_ids])
def bark(piece):
    """Splits limbs into sheets: 0 = main bark, 2 = second bark (branches)."""
    P,N,U,C,T,mi=piece; r=[]
    for s in np.unique(mi):
        t=T[mi==s]; u,inv=np.unique(t,return_inverse=True); r.append((P[u],N[u],U[u],C[u],inv.reshape(-1,3),0 if s==0 else 2))
    return r
near2,c2=group(cen,w,K//3); F2=frames(near2,c2,K//3); near3,c3=group(cen,w,max(16,K//9)); F3=frames(near3,c3,max(16,K//9))
if G('bare',0):
    save(f'{out}/{name}.bytes',[merge(*bark(limbs(c,k))) for c,k in ((G("wood",5000),9999),(1500,34),(300,14))]); json=__import__('json'); json.dump({'height':float(H),'sheets':[names[i] for i in trunk_ids]},open(f'{out}/{name}.json','w')); sys.exit()
lv=[merge(*bark(limbs(G('wood',5000))),cards(F,G('planes',2),G('grow',1.))),merge(*bark(limbs(max(700,G('wood',5000)//5),40)),cards(F2,2,1.05*G('grow',1.))),merge(*bark(limbs(max(260,G('wood',5000)//15),12)),cards(F3,2,1.12*G('grow',1.)))]
save(f'{out}/{name}.bytes',lv); json=__import__('json'); json.dump({'height':float(H),'sheets':[names[i] for i in trunk_ids],'crown':[float(x) for x in crown],'spread':float(spread)},open(f'{out}/{name}.json','w'))
