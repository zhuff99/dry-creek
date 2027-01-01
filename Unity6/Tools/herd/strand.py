import sys,pickle; sys.path.insert(0,__file__.replace('\\','/').rsplit('/',1)[0]); from kit import *
S=sys.argv[sys.argv.index('--')+1]; out=[]
for k,(p,t) in enumerate(pickle.load(open(S+'/herd/strands.pkl','rb'))):
    _,inv=np.unique(np.round(p/.0012).astype(int),axis=0,return_inverse=True); inv=inv.ravel(); t=inv[t]; n=inv.max()+1; q=np.zeros((n,3)); np.add.at(q,inv,p); q/=np.bincount(inv)[:,None]
    par=np.arange(n)
    while True:
        r=par.copy(); m=par[t].min(1)
        for c in range(3): np.minimum.at(r,t[:,c],m)
        r=r[r]
        if (r==par).all(): break
        par=r
    root=par[t[:,0]]; u,cnt=np.unique(root,return_counts=True); ids={c:[] for c in u}
    for i in np.unique(t): ids[par[i]].append(i)
    L=np.array([np.linalg.norm(np.ptp(q[v],0)) for v in ids.values()]); N=np.array([len(v) for v in ids.values()])
    say(k,'locks',len(u),'points',np.percentile(N,[5,50,95,100]),'length',np.percentile(L,[5,50,95,100]).round(2)); out.append([q[v] for v in ids.values()])
pickle.dump(out,open(S+'/herd/locks.pkl','wb'))
fig=np.ones((900,1800,3),np.float32)
for k,cs in enumerate(out):
    for v in cs:
        for ax,ox in ((1,0),(0,1100)):
            a=v[:,ax]; x=(ox+((1.1-a) if ax==1 else (a+.5))*(380 if ax==1 else 600)).astype(int); y=(40+v[:,2]*400).astype(int); x=np.clip(x,0,1799); y=np.clip(y,0,899)
            fig[y,x]=[(.8,.1,.1),(.1,.1,.8),(.1,.6,.1),(.9,.6,0),(.6,0,.7),(0,0,0)][k]
im=bpy.data.images.new('o',1800,900); a=np.ones((900,1800,4),np.float32); a[...,:3]=fig; im.pixels.foreach_set(a.ravel()); im.filepath_raw=S+'/herd/locks.png'; im.file_format='PNG'; im.save()
