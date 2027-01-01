# Joints measured by eye off Eadweard Muybridge's photographs of 1887 (Animal Locomotion, plates 576, 596 and 626), turned into
# the motion of our own horse: the joint angles that best match the pictures while every planted hoof stays where it was put.
import sys,pickle,json,numpy as np
S,SP=sys.argv[sys.argv.index('--')+1:][:2]; B={a:(np.array([-x[1],x[2]]),np.array([-y[1],y[2]])) for a,p,x,y in pickle.load(open(S+f'/herd/{SP}_bones.pkl','rb'))}
R=lambda s:np.array([[float(c) for c in w.split(',')] for w in s.split()])
def grid(text):
    """Each line: one photograph, points as x,y."""
    return np.array([R(l) for l in text.strip().split('\n')])
# ---- walk (20 photographs to a stride): dock, withers, poll, nose | near hind: stifle hock fetlock toe | near fore: elbow knee fetlock toe | far hind | far fore
WALK=grid('''18,21 56,15 88,8.5 97,26 31,33 28.5,47.5 34.5,60.5 40,64 64,35 72,45 72,56 70,62 26,38 12,46 6.5,58 4,62 61,37 59.5,47 57,59 59,63
18,20 56,15 88,7 97,24 32,32 27,47 31,61 37,64.5 63,35 75,45 76.5,55 78,62 25,36 13,44 9.5,57 5,62 60,37 57,47 53.5,59 56,62
18,19 56,14.5 88,6.5 96,23 31.5,32 25,46 28,60.5 34,64 64,34 75.5,45 80,57 82,62 27,35 13.5,44 11.5,56 7.5,61 60,38 55,47 51,58.5 53,62
19,17.5 57,15 86,5 97,20 32,31 23.5,46 26.5,60 32,64 68,35 75,46 82.5,58.5 87,62.5 30,33 17,43 16.5,55 14,61 59,39 54,46 48.5,57.5 50,62
21,16 58,14 87,3.5 97,18.5 33,29 22.5,45.5 24.5,59 28.5,63 69,35 75,47 81,59 86,63 32,31 20,42.5 21,54.5 20,61 60,38 53.5,47 47,57 48,61.5
21,15 59,13.5 87,3 97.5,18 33.5,29 22,44 21.5,59 25,63 69,34 73.5,46 77,59 82,63 33,30 26,45 31,56.5 30.5,61 60,38 52.5,47.5 46,57.5 45.5,60.5
21,17 60,14 86,4 98,19.5 33.5,31 21,44.5 20,59 22.5,63 67,33 71.5,46 74.5,59 80,63 34,32 30,44 36.5,57 39,61 65,36 59,49 51,56 47,60.5
21,17.5 58,13.5 88,4 98,21 33,31 19.5,44.5 17,59 19,62 67,33 69.5,46 71,58 75.5,62.5 34,31 31.5,44.5 41,57 45,61 63,35 62.5,47 54,56 50.5,60
20,18 56,12.5 89,4.5 97.5,21.5 32,31 17,44.5 13,59 15,62 66,33 67,46 67,57.5 72,62 33,31 32.5,44 42,57 47.5,61.5 63,35 66,47 58.5,56 55,60
20,17.5 55,11.5 88,4.5 97.5,21.5 31,31 15.5,43 10,57 11,61 65,33 64.5,45 63.5,56.5 67.5,60 33,31 33,43 39.5,56.5 44.5,60 66,33 69,44 66,54 62.5,59''')
GW=np.array([64,64,63.8,63.5,63,62.8,62.7,62.2,61.7,60.5])
TROT=grid('''25,20 56,16 82,5 93,18 37,33 21.5,38 18.5,50 15,51.5 68,34 75.5,45 81,54 86,56.5 38,34 37.5,43 43,54 48.5,57.5 66,35 66,46 59,50.5 54,51.5
26,21 57,16.5 84,6.5 94.5,19 39,33 23.5,38 24,50 21,53 69,35 75,46 79,56.5 83,59.5 39,34 37,43 41.5,55 46.5,58.5 67,35 71,46 66,50 61.5,51
28,22 58,17.5 85,7 95.5,19 41,33 25.5,37.5 29,50 26.5,53 68,36 71,46 73,56 77.5,59 41,34 35,44 37,56 40,59 69,35 75.5,44 71.5,48.5 67,51.5
28,22.5 58,17 86,9 96.5,20 43,34 27.5,39.5 34,49.5 32,52.5 66,37 65.5,47 65.5,57 69.5,59.5 40,34 30,45 30,56 33,59.5 70,37 79,43 77,50 72.5,52.5
29,23 60,17.5 86,9.5 97,20.5 43,34 31,41 38,50.5 37,54 66,37 62.5,47 59.5,57 62.5,60 40,34 27,43.5 25,55 26.5,59 71,38 81.5,43 81.5,51 78.5,53.5
29,22.5 62,18 86,8.5 96.5,20 44,34 34.5,43 42.5,53 44.5,56.5 65,37 58,48 54,56.5 54,60.5 39,34 26,42 21.5,55 20.5,59.5 72,37 82,46 84.5,53 87,57
29,19.5 59,17.5 85,6 96,17.5 43,31 37,42 45.5,53 47.5,56 66,35 61,46.5 54.5,53 51.5,55.5 37,33 25.5,42 20.5,52.5 19,56.5 73,35 81,44 86.5,53 89,55.5''')
GT=np.array([58.3,59.5,59.3,59.7,60.2,60.5,58.5])
# ---- gallop (15 to a stride): dock withers poll nose | first hind | second hind | first fore | leading fore
RUN=grid('''26,31 63,27 80,18 92,31 41,41 31,49 40,56 41.5,60.5 39,41 25,45.5 31,53 30,59 61,47 61,58 52,57 49,54 58,48 51,57 44,63 41,67
31,31 68,26 85,17 96,30 46,41 41,51.5 51,56.5 54,60 44,41 31,47.5 40,54 42,58 66,47 71,56 65,58.5 59,56 62,47 58,57 49,58 43,57
31,31 69,25 84,18 97,31 48,41 45,50 56,57.5 59,61 46,41 36.5,48.5 48,52.5 50,55 68,46 76.5,51 72,57.5 67,59 63,46 61,58 52,54 48,51
31,33 68,26 86,20 96,34 46,43 41,52 54,60 59,64 47,43 46,51 54,53 56,57 69,46 79,50 78,58 76,62 64,46 66,57 58,54 55,51
28,30.5 65,25 84,17 94,31 43,41 38,53 45,62.5 49,65 43,41 41,50 54,52.5 58,55 68,43 79,47 80.5,55 81,59 62,45 69,50 62,54 59,50
31,31 68,24.5 89,18.5 98,32 44,42 33.5,54 36.5,63 41,66 46,42 46,51 58,57 62,60 73,45 83,49 89,57 92,60 66,43 78,48.5 74,54 67.5,54
31,31 68,25 91,20 98,34 42,42 27,52 27,62 30,65.5 45,42 43,54 53,62 57,65 75,45 85,51 92,58.5 96,60 70,43 81,45.5 79,54 76,58
31,31.5 69,25.5 91,20 98,35 40,42 23,51.5 18.5,61 19,65 43,42 36,55 41,63 46,65 74,45 83,52 90,60 94,62 74,43 84,45.5 83,53 82.5,58
27,30 66,25 88,20 95.5,36 34,41 18,50 8.5,59.5 5,61.5 39,41 22.5,54 24.5,62 28,65.5 69,44 74,53 80,62.5 83,65 72,42 82,45 85.5,53 86,58
31,30 69,25 92,20 98,35 37,42 20,49 10,55.5 5,54 41,42 20,55 17,62 19,66 69,44 69.5,54 71,63 75,65 75,44 86,49 94,56.5 97,59
31,29.5 70,25 92,20 99,36 37,42 22,45.5 12,52.5 5.5,52.5 40,42 20,50 10,61.5 7,65 66,44 62,56 60,63 63,65.5 76,45 83,53 93,60 97,60
31,29 69,26 90,20 98,36 37,42 21,42.5 13,52 7,52 39,42 21,48 11.5,56 6.5,52.5 63,46 57,55 50,63 50,66 72,45 80,53 87,62 90,65.5
27,29 66,26 87,18.5 95,34 36,41 20,41.5 21,53.5 15.5,55.5 37,41 20,46 10,51 5,49.5 61,45 52,55 46,58.5 40,59.5 68,44 70,55 73,63 77,65
31,28.5 71,26 88,18 97,33 41,41 27,46 30.5,53 28,58 41,41 24,41 19,52 13,54 63,45 57,55.5 47,54.5 43,53 66,45 65,54 64,62.5 68,65
31,29.5 70,26 87,18 97,32 42,41 31,46 37,54 36,59 42,41 26,42 27,53.5 22,57 62,46 60,56 53,53 48,51.5 65,45 59,56 55,62 57,65''')
GR=np.full(15,66.)
def angle(a,b): d=b-a; return np.arctan2(d[...,0],-d[...,1])   # 0 hangs straight down, positive swings forward; d is (forward, up)
def rot(t): c,s=np.cos(t),np.sin(t); return np.stack([np.stack([c,-s],-1),np.stack([s,c],-1)],-2)
def turned(v,t): c,s=np.cos(t),np.sin(t); return np.stack([c*v[0]-s*v[1],s*v[0]+c*v[1]],-1)   # positive lifts the nose
HIND=['femurL','tibiaL','hcannonL','hpasternL']; FORE=['scapulaL','humerusL','radiusL','fcannonL','fpasternL']
class Limb:
    def __init__(s,names,hoof):
        s.n=names; s.rest=[B[n][0] for n in names]+[B[hoof][0]]; s.seg=[s.rest[i+1]-s.rest[i] for i in range(len(names))]; s.toe=B[hoof][1]-B[hoof][0]; s.toe=np.array([s.toe[0],-B[hoof][0][1]]); s.a0=np.array([angle(np.zeros(2),v) for v in s.seg]); s.root=s.rest[0]
    def pose(s,base,da,psi):
        """Joints for turns away from standing. da: samples x segments."""
        p=[base]
        for i,v in enumerate(s.seg): p.append(p[-1]+turned(v,da[:,i]))
        p.append(p[-1]+turned(s.toe,psi)); return p
hind,fore=Limb(HIND,'hhoofL'),Limb(FORE,'fhoofL'); MID=(hind.root+fore.root)/2; HIPH=hind.root[1]
wrap=lambda a:(a+np.pi)%(2*np.pi)-np.pi
def smooth(x): x=np.clip(x,0,1); return x*x*(3-2*x)
def basis(t,K): t=np.atleast_1d(t); return np.concatenate([np.ones((len(t),1))]+[np.stack([np.cos(2*np.pi*k*t),np.sin(2*np.pi*k*t)],1) for k in range(1,K+1)],1)
def fit(name,data,ground,N,legs,K,hipdrop,even):
    """legs: (kind, column of its first joint, phase of photograph 0, landing, lifting) in photographs."""
    F=len(data); M=data.copy(); M[...,1]=ground[:,None]-M[...,1]     # heights above the ground
    hip=M[:,0]+np.array([5.8,-6.2]); wth=M[:,1]+np.array([2.7,-4.9]); u=HIPH/np.mean(hip[:,1])*(1 if name!='run' else .89); t=np.arange(F)/N
    tilt=np.unwrap(np.arctan2(M[:,1,1]-M[:,0,1],M[:,1,0]-M[:,0,0])); nk=np.arctan2(M[:,2,1]-M[:,1,1],M[:,2,0]-M[:,1,0]); hd=np.arctan2(M[:,3,1]-M[:,2,1],M[:,3,0]-M[:,2,0])
    KB=2 if name!='run' else 2
    def fold(y,K,base): # a smooth cycle through the pictures; for the even gaits both halves are alike
        tt,yy=(np.concatenate([t,t+.5]),np.concatenate([y,y])) if even else (t,y); A=basis(tt,K); return np.linalg.solve(A.T@A+np.diag([1e-6]+[base*k*k for k in range(1,K+1) for _ in (0,1)]),A.T@yy)
    pitch=fold(tilt-np.mean(tilt) if even else tilt-np.mean(tilt),2,.3); neck=fold(nk,2,.3); head=fold(hd,2,.3)
    P=[]  # what each limb was seen to do, in its own cycle
    for kind,cols,shift,land,lift in legs:
        L=hind if kind=='h' else fore; root=hip if kind=='h' else wth; seen=dict(t=[],a=[],p=[],toe=[])
        for c,sh in cols:
            j=M[:,c:c+4]; seen['t'].append(((np.arange(F)-land)/N+sh)%1); seen['a'].append(np.stack([angle(j[:,0],j[:,1]),angle(j[:,1],j[:,2]),angle(j[:,2],j[:,3])],1)); seen['p'].append((j-root[:,None])*u)
        P.append(dict(L=L,kind=kind,t=np.concatenate(seen['t']),a=np.concatenate(seen['a']),p=np.concatenate(seen['p']),land=land/N,duty=(lift-land)/N,home=len(L.n)))
    ng=48; g=np.arange(ng)/ng; size=[l['home']*(2*K+1) for l in P]; nb=2*(KB)+1; total=sum(size)+nb+len(P)+1
    BS=basis(g,K); BB=basis(g*(2 if even else 1),KB)
    def unpack(x):
        o=0; A=[]
        for l,s in zip(P,size): A.append(x[o:o+s].reshape(l['home'],-1)); o+=s
        return A,x[o:o+nb],x[o+nb:o+nb+len(P)],x[-1]
    def limb(l,c,ph,h,pi):
        da=basis(ph,K)@c.T; L=l['L']; off=L.root-MID; base=MID+turned(off,pi); base=base+np.stack([np.zeros_like(h),h],-1)
        d=l['duty']; flat=smooth((ph+.03)/.03)*(1-smooth((ph-d*.80)/(d*.20)))+smooth((ph-.97)/.03); psi=(1-flat)*da[:,-1]*1.05; return L.pose(base,da,psi),da,psi,flat
    def world(l,ph): return (ph+l['land'])%1   # when in the body's cycle
    def height(c,tb): return basis(tb*(2 if even else 1),KB)@c
    def tip(tb): return basis(tb,2)@pitch
    def res(x):
        A,hb,mid,LS=unpack(x); r=[]
        for i,l in enumerate(P):
            c=A[i]; L=l['L']; off=l['home']-3
            # against the pictures
            ph=l['t']; tb=world(l,ph); j,da,psi,_=limb(l,c,ph,height(hb,tb),tip(tb)); an=np.stack([angle(j[off],j[off+1]),angle(j[off+1],j[off+2]),angle(j[off+2],j[off+4])],1)
            r.append((wrap(an-l['a'])/np.radians([9,6,11])).ravel())
            q=np.stack([j[off+1],j[off+2],j[off+4]],1)-j[0][:,None]; r.append(((q-l['p'][:,1:])/np.array([.06,.05,.05])[None,:,None]).ravel())
            # planted
            ph=g; tb=world(l,ph); j,da,psi,flat=limb(l,c,ph,height(hb,tb),tip(tb)); d=l['duty']; toe=j[-1]; down=(ph<=d+1e-9); st=ph[down]
            r.append((toe[down,1])/.003); r.append((toe[down,0]-(mid[i]-LS*(st-d/2)))/.005)
            up=~down; w=np.sin(np.pi*np.clip((ph[up]-d)/(1-d),0,1)); low=np.minimum(toe[up,1],j[-2][up,1]-.03); r.append(np.minimum(0,low-.05*w)/.006)
            # nothing bends the wrong way: the knee only folds back, the hock never straightens past standing
            if l['kind']=='f': r.append(np.minimum(0,(da[:,2]-da[:,3])+.07)/.03); r.append((da[:,0]-.35*da[:,1])/.10)
            else: r.append(np.minimum(0,(da[:,1]-da[:,2])*-1+.38)/.05)
            reg=np.repeat([0]+[k*k*.055 for k in range(1,K+1)],[1]+[2]*K)
            r.append((c*reg).ravel()*6)
        r.append(hb[1:]*6); r.append([hb[0]*8]); return np.concatenate([np.ravel(a) for a in r])
    x=np.zeros(total); o=0
    for l,s in zip(P,size): # begin from the angles in the pictures, followed round the cycle without a jump
        c=np.zeros((l['home'],2*K+1)); L=l['L']; off=l['home']-3; od=np.argsort(l['t']); BT=basis(l['t'][od],K); rg=np.diag([1e-6]+[.02*k*k for k in range(1,K+1) for _ in (0,1)])
        for i in range(3):
            v=L.seg[off+i]+(L.toe if i==2 else 0); y=l['a'][od,i]-angle(np.zeros(2),v); lo=[-1.9,-1.9,-3.9][i]; y=(y-lo)%(2*np.pi)+lo; c[off+i]=np.linalg.solve(BT.T@BT+rg,BT.T@y)
        x[o:o+s]=c.ravel(); o+=s
    toes=[l['p'][:,3,0][(l['t']>.05)&(l['t']<l['duty']-.05)] for l in P]; tts=[l['t'][(l['t']>.05)&(l['t']<l['duty']-.05)] for l in P]
    slope=-np.mean([np.polyfit(a,b,1)[0] for a,b in zip(tts,toes)]); x[-1]=slope
    for i,l in enumerate(P): x[-1-len(P)+i]=l['L'].root[0]+np.mean(toes[i]+slope*(tts[i]-l['duty']/2))
    lam=1e-2; r=res(x); best=r@r
    for it in range(60):
        J=np.empty((len(r),total)); e=1e-5
        for i in range(total): y=x.copy(); y[i]+=e; J[:,i]=(res(y)-r)/e
        H=J.T@J; gr=J.T@r; moved=False
        for _ in range(8):
            y=x-np.linalg.solve(H+lam*np.diag(np.diag(H)+1e-6),gr); q=res(y)
            if q@q<best: gain=best-q@q; x,r,best=y,q,q@q; lam=max(1e-7,lam*.25); moved=True; break
            lam*=5
        if not moved or gain<best*1e-4: break
    A,hb,mid,LS=unpack(x); print('##',name,'rounds',it+1,'error',round(float(best),1),'stride %.2f m'%LS,'height %.3f'%hb[0])
    n=32; s=np.arange(n)/n; out=dict(stride=float(LS),height=height(hb,s).tolist(),pitch=tip(s).tolist(),neck=(basis(s,2)@neck).tolist(),head=(basis(s,2)@head).tolist(),legs=[])
    for i,l in enumerate(P):
        j,da,psi,flat=limb(l,A[i],s,height(hb,world(l,s)),tip(world(l,s))); off=l['home']-3; ph=l['t']; jj,dd,pp,_=limb(l,A[i],ph,height(hb,world(l,ph)),tip(world(l,ph)))
        out.setdefault('see',[]).append(dict(t=l['t'].tolist(),got=np.stack([q-jj[0] for q in jj],1).tolist(),saw=l['p'].tolist()))
        an=np.stack([angle(jj[off],jj[off+1]),angle(jj[off+1],jj[off+2]),angle(jj[off+2],jj[off+4])],1); er=np.degrees(np.sqrt(np.mean(wrap(an-l['a'])**2,0))); dn=s<=l['duty']; slip=(j[-1][dn,0]+LS*s[dn]); print('  ',l['kind'],'land %.3f duty %.3f'%(l['land']%1,l['duty']),'misses by',er.round(1),'deg; slip mm',round(float(np.ptp(slip)*1000),1),'lift mm',round(float(np.abs(j[-1][dn,1]).max()*1000),1),'swing top',round(float(j[-1][:,1].max()),3),'turns',np.degrees(da.min(0)).round(0),np.degrees(da.max(0)).round(0))
        out['legs'].append(dict(kind=l['kind'],land=float(l['land']%1),duty=float(l['duty']),turn=da.tolist(),hoof=psi.tolist()))
    return out
G={}
G['walk']=fit('walk',WALK,GW,20,[('h',[(4,0),(12,.5)],0,-2.3,9.6),('f',[(8,0),(16,.5)],0,2.6,14.5)],4,0,True)
if SP=='horse': G['trot']=fit('trot',TROT,GT,14,[('h',[(4,0),(12,.5)],0,7.1,12.4),('f',[(8,0),(16,.5)],0,.3,5.5)],5,0,True)
if SP=='horse': G['run']=fit('run',RUN,GR,15,[('h',[(4,0)],0,3.8,7.7),('h',[(8,0)],0,5.9,10.2),('f',[(12,0)],0,8.3,11.6),('f',[(16,0)],0,11,15.2)],5,0,False)
json.dump(G,open(S+f'/herd/gaits_{SP}.json','w'))
import bpy
W,H=1800,1000; px=np.ones((H,W,4),np.float32)
def line(a,b,c):
    n=int(max(abs(b-a).max(),1))*2; q=(a+(b-a)*np.linspace(0,1,n)[:,None]).round().astype(int)
    for dx in (0,1):
        y,x=np.clip(q[:,1],0,H-1),np.clip(q[:,0]+dx,0,W-1); px[y,x,:3]=c
for r,(g,i) in enumerate([(g,i) for g in G for i in range(len(G[g]['legs']))]):
    s=G[g]['see'][i]; od=np.argsort(s['t'])[::1 if g=='run' else 2]
    for k,f in enumerate(od):
        o=np.array([60+k*118,H-22-r*122.]); a=np.array(s['got'][f])*78; b=np.array(s['saw'][f])*78
        for j in range(len(a)-1): line(o+a[j],o+a[j+1],(.1,.2,.9))
        for j in range(3): line(o+b[j],o+b[j+1],(.9,.1,.1))
im=bpy.data.images.new('o',W,H); im.pixels.foreach_set(px.ravel()); im.filepath_raw=S+f'/herd/sticks_{SP}.png'; im.file_format='PNG'; im.save()
