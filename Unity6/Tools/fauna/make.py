# blender -b --factory-startup -P make.py -- <folder of .glb> <Resources/Herd> <folder for pictures> name...
import sys,os,math; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from stock import *
def where(a,val=None): P,N,U,T,_=corner(a.o); h,w=a.pic.shape[:2]; return spread(U,T,P if val is None else val(P),w,h)
def at(a,x): # a point given on the measuring grid (body one unit long, as photographed) -> where it is now
    return tuple(a.G@a.grid@Vector(x))
def grid(a):
    """The measuring grid the joints were read off: the animal as it came, scaled so its longest side is 1, feet on 0, centred."""
    p=verts(a.o.data); lo,hi=p.min(0),p.max(0); k=max(hi[1]-lo[1],hi[2]-lo[2]); a.grid=Matrix.Translation(((lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]))@Matrix.Scale(float(k),4); return a
pi=math.pi; BONE=dict(hind=('femur','tibia','hcannon','hpastern','hhoof'),fore=('scapula','humerus','radius','fcannon','fpastern','fhoof'))

# ---- the wild dog's own skeleton, renamed to the horse's so the same strides fit it ----
def dingo():
    a=bring('c84f409d',0,rest=True,without=('Material.001',)); return a
D={'dingo_Pelvis_bone_45':'pelvis','dingo_Spine1_bone_27':'loin','dingo_Spine2_bone_26':'back','dingo_Spine3_bone_25':'chest','dingo_Neck_bone_12':'neck1','dingo_Head_bone_11':'head','dingo_Mandible_bone_5':'jaw','dingo_l_Ear1_bone_2':'earL','dingo_r_Ear1_bone_8':'earR',
   'dingo_Tail1_bone_39':'tail1','dingo_Tail2_bone_38':'tail2','dingo_Tail3_bone_37':'tail3','dingo_Tail4_bone_36':'tail4','dingo_Tail5_bone_35':'tail5',
   'dingo_l_Scapula_bone_24':'scapulaL','dingo_l_Humerus_bone_23':'humerusL','dingo_l_Ulna_bone_22':'radiusL','dingo_l_Metacarpus_bone_21':'fcannonL','dingo_l_Claw_bone_20':'fpasternL','dingo_r_Scapula_bone_18':'scapulaR','dingo_r_Humerus_bone_17':'humerusR','dingo_r_Ulna_bone_16':'radiusR','dingo_r_Metacarpus_bone_15':'fcannonR','dingo_r_Claw_bone_14':'fpasternR',
   'dingo_l_Femur_bone_32':'femurL','dingo_l_Knee_bone_31':'tibiaL','dingo_l_Ankle_bone_30':'hcannonL','dingo_l_Toe_bone_29':'hpasternL','dingo_r_Femur_bone_44':'femurR','dingo_r_Knee_bone_43':'tibiaR','dingo_r_Ankle_bone_42':'hcannonR','dingo_r_Toe_bone_41':'hpasternR'}
def dingobones(a,more):
    inv={v:k for k,v in D.items()}; a.bones=[]
    def add(n,p): a.bones.append((n,p,tuple((a.G@a.restB[inv[n]]).translation)))
    add('pelvis',None); add('loin','pelvis'); add('back','loin'); add('chest','back'); add('neck1','chest'); top='neck1'
    if more:
        s,e=np.array(a.bones[-1][2]),np.array((a.G@a.restB[inv['head']]).translation); a.bones+=[('neck2','neck1',tuple(s+(e-s)/3)),('neck3','neck2',tuple(s+(e-s)*2/3))]; top='neck3'
    add('head',top); add('jaw','head'); add('earL','head'); add('earR','head'); add('tail1','pelvis')
    for i in range(2,6): add(f'tail{i}',f'tail{i-1}')
    for s in 'LR':
        u='pelvis'
        for n in BONE['hind'][:4]: add(n+s,u); u=n+s
        if more: x=a.bones[-1][2]; a.bones.append(('hhoof'+s,u,(x[0],x[1]-.03,.035)))
        u='chest'
        for n in BONE['fore'][:5]: add(n+s,u); u=n+s
        if more: x=a.bones[-1][2]; a.bones.append(('fhoof'+s,u,(x[0],x[1]-.03,.035)))
def share(a,W,one,parts,t):
    """Splits one joint's hold between several, by where along it a point lies (0..len-1)."""
    ix={b[0]:i for i,b in enumerate(a.bones)}; w=W[:,ix[one]].copy(); W[:,ix[one]]=0; t=np.clip(t,0,len(parts)-1); i=np.minimum(t.astype(int),len(parts)-2); f=t-i
    for k,n in enumerate(parts): W[:,ix[n]]+=w*np.where(i==k,1-f,0)+w*np.where(i+1==k,f,0)
def horsey(a):
    """Divides the neck and the feet of the wild dog so that every joint of the horse's stride has something to move."""
    W=given(a,D); p=verts(a.o.data); x={b[0]:np.array(b[2]) for b in a.bones}; s,e=x['neck1'],x['head']; d=e-s; share(a,W,'neck1',['neck1','neck2','neck3'],((p-s)@d)/(d@d)*3-.3)
    for q in 'LR': share(a,W,'hpastern'+q,['hpastern'+q,'hhoof'+q],smooth(.07,.03,p[:,2])); share(a,W,'fpastern'+q,['fpastern'+q,'fhoof'+q],smooth(.07,.03,p[:,2]))
    return W
def bushy(a,W,by,start=0):
    """A fuller tail."""
    ix={b[0]:i for i,b in enumerate(a.bones)}; x=np.array([a.bones[ix[f'tail{i}']][2] for i in range(1,6)]); x=np.vstack([x,x[-1]+(x[-1]-x[-2])*1.3]); p=verts(a.o.data); w=sum(W[:,ix[f'tail{i}']] for i in range(1,6)); best=np.full(len(p),9.); q=p.copy(); along=np.zeros(len(p))
    for i in range(5):
        d=x[i+1]-x[i]; t=np.clip(((p-x[i])@d)/(d@d),0,1); c=x[i]+t[:,None]*d; e=np.linalg.norm(p-c,axis=1); k=e<best; best[k]=e[k]; q[k]=c[k]; along[k]=(i+t[k])/5
    fat=1+(by-1)*np.sin(np.clip(along*1.05,0,1)*pi)**.7*w; p=q+(p-q)*fat[:,None]; a.o.data.vertices.foreach_set('co',p.astype(np.float32).ravel()); a.o.data.update(); return along*w
def Coyote():
    a=dingo(); size(a,tall=.93,middle=.45); dingobones(a,True); W=horsey(a); bushy(a,W,2.0); own(a,1024); p=where(a); x,y,z=p[...,0],p[...,1],p[...,2]; o=a.pic; h=.60
    fur=noise(p*[1,.45,1],70,3)*.55+noise(p*[1,.5,1],160,4)*.45; back=smooth(.42,.56,z+(fur-.5)*.13); head=smooth(-.34,-.42,y)*smooth(.55,.62,z); P,N,U,T,_=corner(a.o); kd=KDTree(len(a.o.data.vertices)); [kd.insert(v.co,v.index) for v in a.o.data.vertices]; kd.balance(); nm=[b[0] for b in a.bones]; tw=sum(W[:,nm.index(f'tail{i}')] for i in range(2,6)); tail=spread(U,T,np.repeat(np.array([tw[kd.find(Vector(q))[1]] for q in P],np.float32)[:,None],3,1),a.pic.shape[1],a.pic.shape[0])[...,0]
    grey=np.clip(.46+.85*(fur-.5),.16,.74); coat=np.dstack([grey*1.05,grey*.93,grey*.77]); l=lum(o); s=np.clip(l/np.median(l[l>.05]),.35,1.6)[...,None]**.6; rust=np.array([.56,.42,.285])*s; pale=np.array([.70,.62,.49])*s
    c=rust*(1-back[...,None])+coat*s*back[...,None]; belly=smooth(.36,.27,z-.25*np.abs(x))*smooth(-.34,-.2,y)*smooth(.34,.2,y); throat=smooth(.66,.50,z+.3*(y+.5))*smooth(-.24,-.36,y); mk=np.clip(np.maximum(belly,throat*.9),0,1)[...,None]; c=c*(1-mk)+pale*mk
    saddle=(smooth(.545,.60,z)*smooth(-.30,-.2,y)*(1-tail))[...,None]*smooth(.50,.66,fur)[...,None]*.42; c=c*(1-saddle)+np.array([.10,.085,.07])*saddle; leg=smooth(.26,.16,z)[...,None]*(1-tail[...,None]); c=c*(1-leg)+rust*1.05*leg
    tp=(tail*smooth(.24,.17,z))[...,None]; c=c*(1-tp)+np.array([.09,.075,.065])*tp; f=(head*.72)[...,None]; c=c*(1-f)+(o*np.array([.92,.94,.95]))*f; dark=smooth(.16,.09,l)*head; c=c*(1-dark[...,None])+o*dark[...,None]; picture('Coyote',c)
    skin(a,W,(5200,2000,500)); write(a,'Coyote',dict(lips=('head',a.bones[[b[0] for b in a.bones].index('head')][2]))); a.clips={}; show(a,'Coyote',[68,120,30,180])
def trot(a):
    """The horse's trot as Muybridge photographed it, on a dog's legs."""
    d=open(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))+'/Assets/Resources/Herd/Horse_gaits.bytes','rb').read(); p=4; G=[]
    def nums(n):
        nonlocal p; r=np.frombuffer(d,'<f4',n,p); p+=4*n; return r
    for g in range(2):
        stride=nums(1)[0]; h=nums(32); nums(96); legs=[]
        for k in range(4): land,duty=nums(2); b=struct.unpack_from('<i',d,p)[0]+1; p+=4; legs.append((land,duty,nums(32*b).reshape(32,b)))
        G.append((stride,h,legs))
    stride,h,legs=G[1]; out=[]; X={n:x for n,_,x in a.bones}; P,N,U,W,T=a.levels[0]; at=np.array([b[2] for b in a.bones],float)
    for i in range(24):
        u=i/24; t={}
        for k,(land,duty,turn) in enumerate(legs):
            s='RL'[k%2]; names=BONE['hind'] if k<2 else BONE['fore']; w=((u-land)%1)*32; j=int(w)%32; f=w-int(w); row=turn[j]*(1-f)+turn[(j+1)%32]*f
            for n,v in zip(names,row):
                if n+s in X: t[n+s]=-float(v)*.92
        for q in range(1,6): t[f'tail{q}']=.75-.05*q+.08*math.sin(u*4*pi-q*.5)
        r=posed(a,t); z=sum(W[:,j]*((P-at[j])@np.array(q.normalized().to_matrix())[2]+v[2]) for j,(v,q) in enumerate(r)); low=float(np.percentile(z,.3)); up=.018*max(0,math.sin(u*4*pi)); out.append([(v-Vector((0,0,low-up)),q) for v,q in r])
    return out,.46,True,float(stride)*X['femurL'][2]/1.35
def Dog():
    # Biscuit: the same build with folded ears, a shorter nose and a cream front.
    a=dingo(); size(a,tall=.80,middle=.45); dingobones(a,False); W=given(a,D); ix={b[0]:i for i,b in enumerate(a.bones)}; p=verts(a.o.data); q=p.copy()
    for s,n in ((1,'earL'),(-1,'earR')):
        j=np.array(a.bones[ix[n]][2])+[0,0,.035]; w=W[:,ix[n]]*smooth(j[2]-.02,j[2]+.02,p[:,2]); R=np.array(Matrix.Rotation(s*2.25,3,'Y')); r=(p-j)@R.T*[1,1.15,.95]+j+[s*.012,0,0]; q=q*(1-w[:,None])+r*w[:,None]
    W0=W; snout=smooth(-.50,-.56,p[:,1]); q[:,1]+=snout*(-.50-q[:,1])*.16; q[:,0]*=1+.16*snout; a.o.data.vertices.foreach_set('co',q.astype(np.float32).ravel()); a.o.data.update(); bushy(a,W,1.35)
    own(a,1024); P,N,U,T,_=corner(a.o); h,w=a.pic.shape[:2]; r=spread(U,T,P,w,h); x,y,z=r[...,0],r[...,1],r[...,2]; o=a.pic; l=lum(o); s=np.clip(l/np.median(l[l>.05]),.3,1.7)[...,None]**.75; n=noise(r,16,8)*.6+noise(r,44,9)*.4
    c=np.array([.70,.50,.29])*s; cream=np.array([.84,.77,.64])*s; m=np.maximum(smooth(.66,.50,z+.55*(y+.45))*smooth(-.20,-.33,y+(n-.5)*.10),np.maximum(smooth(.33,.24,z-.3*abs(x)+(n-.5)*.08)*smooth(.3,.15,y),smooth(.17,.10,z+(n-.5)*.06))); face=smooth(.030,.012,abs(x)+(n-.5)*.02)*smooth(-.42,-.46,y); m=np.clip(np.maximum(m,face),0,1)[...,None]; c=c*(1-m)+cream*m
    ear=np.zeros_like(x); EW=spread(U,T,np.repeat(np.array([0.])[:,None],3,1)[np.zeros(len(P),int)],w,h)[...,0]; dark=smooth(.17,.09,l)*smooth(-.42,-.46,y); c=c*(1-dark[...,None])+o*dark[...,None]; picture('Dog',c)
    skin(a,W,(5200,2000,500)); write(a,'Dog'); walk=period(a,D,20.4,21.9,.6,1.3); g=lambda *t,**k:sample(a,D,*t,facing=180,floor=.3,**k); w=g(walk[0],walk[1],24); far=a.gone; C={'walk':(w,walk[1]-walk[0],True,far),'lie':(g(1,8.6,40,closed=False),7.6,True),'stand':(g(11.9,19.2,40,closed=False),7.3,True)}
    C['trot']=trot(a); clips(a,C); show(a,'Dog',[('trot',0),('trot',4),('trot',8)],tag='Trot'); show(a,'Dog',[68,120,30,('walk',0),('walk',6),('walk',12),('lie',0),('lie',20),('stand',30)])
def Pronghorn():
    a=bring('4afbf4bd',0); grid(a); size(a,tall=1.42,middle=.5); g=lambda *x:at(a,x); own(a,1024); ya=lambda px:(px-18)/585-.5; za=lambda py:(1222-py)/585
    def J(px,py,x=0): return g(x+.014,ya(px),za(py))
    B=[('pelvis',None,J(475,880)),('loin','pelvis',J(420,875)),('back','loin',J(325,885)),('chest','back',J(250,905)),('neck1','chest',J(212,912)),('neck2','neck1',J(175,870)),('neck3','neck2',J(140,838)),('head','neck3',J(104,822)),('jaw','head',J(92,868)),('earL','head',J(105,792,.06)),('earR','head',J(105,792,-.06)),('hornL','head',J(75,800,.025)),('hornR','head',J(75,800,-.025)),
       ('tail1','pelvis',J(518,862)),('tail2','tail1',J(543,900)),('tail3','tail2',J(555,940)),('tail4','tail3',J(558,970)),('tail5','tail4',J(557,990))]
    L=dict(L=([(480,915),(452,975),(560,1070),(541,1172),(524,1202)],[(262,872),(225,950),(262,985),(258,1100),(241,1180),(229,1205)],.07),R=([(480,915),(450,975),(524,1078),(506,1168),(490,1202)],[(270,872),(238,950),(283,985),(298,1110),(290,1180),(279,1205)],-.07))
    for s,(h,f,x) in L.items():
        u='pelvis'
        for n,q in zip(BONE['hind'],h): B.append((n+s,u,J(*q,x))); u=n+s
        u='chest'
        for n,q in zip(BONE['fore'],f): B.append((n+s,u,J(*q,x))); u=n+s
    a.bones=B; x={b[0]:b[2] for b in B}; S={}
    def seg(n,m,r,side=0): S[n]=(x[n],x[m] if isinstance(m,str) else m,r,side)
    seg('pelvis','loin',.17); seg('loin','back',.17); seg('back','chest',.18); seg('chest','neck1',.17); seg('neck1','neck2',.11); seg('neck2','neck3',.09); seg('neck3','head',.08); seg('head',J(62,905),.07); seg('jaw',J(70,912),.018)
    for s,d in (('L',1),('R',-1)):
        seg('ear'+s,J(118,770,d*.13),.022,d); seg('horn'+s,J(140,645,d*.09),.030,d); seg('femur'+s,'tibia'+s,.11,d); seg('tibia'+s,'hcannon'+s,.060,d); seg('hcannon'+s,'hpastern'+s,.036,d); seg('hpastern'+s,'hhoof'+s,.03,d); seg('hhoof'+s,J(*(L[s][0][4][0]-10,1218),L[s][2]),.03,d)
        seg('scapula'+s,'humerus'+s,.09,d); seg('humerus'+s,'radius'+s,.065,d); seg('radius'+s,'fcannon'+s,.042,d); seg('fcannon'+s,'fpastern'+s,.032,d); seg('fpastern'+s,'fhoof'+s,.03,d); seg('fhoof'+s,J(*(L[s][1][5][0]-10,1218),L[s][2]),.03,d)
    for i in range(1,5): seg(f'tail{i}',f'tail{i+1}',.022)
    seg('tail5',J(556,998),.022); names=[b[0] for b in B]; p=verts(a.o.data); W=weigh(p,S); W=W[:,[list(S).index(n) for n in names]]; W=settle(a.o,W,3); ix={n:i for i,n in enumerate(names)}
    # A pronghorn's horns are short and black, with one prong in front and a hook behind.
    q=p.copy(); k=W[:,ix['hornL']]+W[:,ix['hornR']]; z0=x['hornL'][2]; up=np.maximum(0,p[:,2]-z0); f=.56; hooked=smooth(.0,.45,up); hq=np.stack([p[:,0]*(1-.18*hooked),p[:,1]-up*.30+hooked**2*.085,z0+up*f],1); m=smooth(.35,.7,k)*smooth(z0+.0,z0+.05,p[:,2]); q=q*(1-m[:,None])+hq*m[:,None]
    a.o.data.vertices.foreach_set('co',q.astype(np.float32).ravel()); a.o.data.update(); P,N,U,T,_=corner(a.o); h,w=a.pic.shape[:2]; r=spread(U,T,P,w,h); X,y,z=r[...,0],r[...,1],r[...,2]; o=a.pic; l=lum(o); n=noise(r,14,5)*.6+noise(r,45,6)*.4; w_=(n-.5)*.05
    s=np.clip(l/np.median(l[l>.08]),.3,2.0)[...,None]**.5; tan=np.array([.60,.385,.215])*s; white=np.array([.86,.80,.70])*np.clip(s,.7,1.1); G=lambda px,py:(g(0,ya(px),za(py))[1],g(0,ya(px),za(py))[2])
    belly=smooth(G(0,945)[1],G(0,960)[1],z+w_)*(z>G(0,1010)[1])*smooth(-.36,-.28,y); inner=smooth(.10,.06,abs(X))*smooth(G(0,1000)[1],G(0,1060)[1],z); rump=smooth(G(505,0)[0],G(520,0)[0],y+w_*.6)*smooth(G(0,985)[1],G(0,960)[1],z)
    ny=(y-G(215,0)[0])/(G(120,0)[0]-G(215,0)[0]); under=z-(G(0,950)[1]+(G(0,870)[1]-G(0,950)[1])*ny); band=lambda c,d:smooth(d,d*.6,abs(ny+w_-c)); throat=smooth(.16,.05,under)*np.maximum(band(.18,.15),band(.62,.13)); m=np.clip(np.maximum.reduce([belly,rump,throat,inner*.55]),0,1)[...,None]; c=tan*(1-m)+white*m
    head=smooth(G(128,0)[0],G(112,0)[0],y)*smooth(G(0,905)[1]-.2,G(0,905)[1]-.1,z); hc=o*[1.05,.98,.88]; c=c*(1-head[...,None])+hc*head[...,None]; cheek=(head*smooth(.03,.045,abs(X))*smooth(G(0,845)[1],G(0,860)[1],z)*smooth(G(70,0)[0],G(95,0)[0],y))[...,None]*.0; horn=smooth(G(0,800)[1],G(0,793)[1],z)*smooth(.24,.17,l)*head; c=c*(1-horn[...,None])+np.array([.075,.065,.06])*horn[...,None]
    hoof=smooth(.045,.03,z); c=c*(1-hoof[...,None])+np.array([.07,.06,.055])*hoof[...,None]; picture('Pronghorn',c)
    skin(a,W,(6500,2400,600)); dark=np.unravel_index(np.argmax(horn*(1-hoof)),horn.shape); du=((dark[1]+.5)/w,(dark[0]+.5)/h)
    for lv,sides in zip(a.levels[:2],(7,4)): # the prongs
        for s,hn in ((1,'hornL'),(-1,'hornR')):
            base=q[(W[:,ix[hn]]>.6)]; zc=z0+.155; ring=base[abs(base[:,2]-zc)<.02]; b0=ring.mean(0) if len(ring) else np.array([s*.06,x[hn][1],zc]); tip=b0+[s*.012,-.085,.045]; d=(tip-b0)/np.linalg.norm(tip-b0); e=np.cross(d,[1,0,0]); e/=np.linalg.norm(e); f2=np.cross(d,e); t_=np.arange(sides)*2*pi/sides; off=np.cos(t_)[:,None]*e+np.sin(t_)[:,None]*f2
            V=np.vstack([b0-d*.012+off*.020,tip[None]]); NN=np.vstack([off,d[None]]); F=np.array([[i,(i+1)%sides,sides] for i in range(sides)]); w0=np.zeros((len(V),len(names)),np.float32); w0[:,ix[hn]]=1; n0=len(lv[0]); fn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); F=F if (fn*NN[F[:,0]]).sum()>0 else F[:,[0,2,1]]
            lv[0]=np.vstack([lv[0],V]).astype(np.float32); lv[1]=np.vstack([lv[1],NN]).astype(np.float32); lv[2]=np.vstack([lv[2],np.repeat(np.array([du]),len(V),0)]).astype(np.float32); lv[3]=np.vstack([lv[3],w0]); lv[4]=np.vstack([lv[4],F+n0])
    write(a,'Pronghorn',dict(lips=('head',J(62,912)))); a.clips={'t':([posed(a,{'scapulaL':-.3,'humerusL':-.5,'radiusL':-.1,'fcannonL':.5,'fpasternL':.8,'fhoofL':.9,'femurL':.4,'tibiaL':.3,'hcannonL':.5,'hpasternL':.9,'hhoofL':1,'neck1':.5,'neck2':.8,'neck3':.9,'head':.4})],1,True)}; show(a,'Pronghorn',[68,120,25,('t',0)])

# ---- the hen house ----
def px(a,x,y,right=0,top=17,left=18,k=585,cell=1): # a point on the measuring picture, in pixels, as the joint it marks
    return tuple(a.G@a.grid@Vector((right,(x/cell-left)/k-.5,(top+k-y/cell)/k)))
def Hen():
    a=bring('98830a78',-72); grid(a); size(a,tall=.60,middle=.47); rebake(a,9000,1024,.006); J=lambda x,y,r=0:px(a,x,y,r)
    q=dict(body=J(300,330),rump=J(440,320),neck1=J(170,265),neck2=J(130,185),head=J(108,120),beak=J(40,92),tail=J(465,260),tip=J(590,200),hipR=J(345,395,-.10),hockR=J(284,497,-.095),footR=J(262,582,-.09),toeR=J(170,592,-.12),hipL=J(355,395,.08),hockL=J(397,516,.075),footL=J(400,582,.07),toeL=J(320,592,.11)); W=birdrig(a,q)
    p=where(a); x,y,z=p[...,0],p[...,1],p[...,2]; o=a.pic; l=lum(o); red=smooth(.16,.26,o[...,0]-np.maximum(o[...,1],o[...,2])*1.25)*smooth(J(0,175)[2],J(0,150)[2],z); legs=smooth(J(0,478)[2],J(0,500)[2],z); body=(1-legs)*(1-np.clip(red,0,1))*(1-smooth(J(75,0)[1],J(60,0)[1],y)*smooth(J(0,140)[2],J(0,120)[2],z))
    picture('Hen1',np.clip(o*1.12,0,1)); m=float(np.median(l[body>.5])); s=np.clip(l/m,.2,2.4)
    bars=.5+.5*np.sin((y*.8+z*.5)*520+noise(p,38,4)*4.5+noise(p,120,2)*2.5); bars=smooth(.25,.75,bars)*.5+bars*.2+.15; pale=np.array([.50,.49,.46]); dark=np.array([.24,.24,.245]); c=(dark*(1-bars[...,None])+pale*bars[...,None])*np.clip(s,.5,1.5)[...,None]**.7; picture('Hen2',o*(1-body[...,None])+c*body[...,None])
    c=np.array([.72,.66,.55])*s[...,None]**.55; neck=(smooth(J(0,235)[2],J(0,200)[2],z)*smooth(J(250,0)[1],J(220,0)[1],y)*.0)[...,None]; c=c*(1-neck)+c*.3*neck; picture('Hen3',o*(1-body[...,None])+c*body[...,None])
    skin(a,W,(6500,2200,500)); write(a,'Hen'); C={'walk':strut(a,.085,.055,.62),'peck':pecks(a,.395,.085,.42,low=.02),'look':looks(a),'sit':crouch(a,.125),'run':strut(a,.14,.075,.34,bob=.3,duty=.5,pitch=.12,run=True)}
    clips(a,C); show(a,'Hen1',[68,120,20,('walk',0),('walk',6),('walk',12),('walk',18),('peck',0),('peck',16),('peck',20),('sit',10),('run',3),('look',20,20)]); show(a,'Hen2',[68]); show(a,'Hen3',[68])
def Chick():
    K={'Root_M_01':'body','Neck_M_09':'neck1','Head_M_010':'neck2','Jaw_M_012':'jaw','Hip_L_022':'thighL','Knee_L_023':'shankL','Ankle_L_024':'footL','Hip_R_02':'thighR','Knee_R_03':'shankR','Ankle_R_04':'footR'}
    a=bring('8fffaef7',0,rest=True); size(a,tall=.20,middle=.5); inv={v:k for k,v in K.items()}; at_=lambda n:tuple((a.G@a.restB[inv[n]]).translation); a.bones=[('body',None,at_('body')),('neck1','body',at_('neck1')),('neck2','neck1',at_('neck2'))]
    for s in 'LR': a.bones+=[('thigh'+s,'body',at_('thigh'+s)),('shank'+s,'thigh'+s,at_('shank'+s)),('foot'+s,'shank'+s,at_('foot'+s))]
    K.pop('Jaw_M_012'); W=given(a,K); own(a,256); picture('Chick',np.clip(a.pic**.8*np.array([.86,.62,.46]),0,1)); skin(a,W,(1778,700,200)); write(a,'Chick'); g=lambda *t,**k:sample(a,K,*t,floor=.3,**k); a.clips={}
    def steps(step,lift,sec,n=16):
        X={m:np.array(x,float) for m,_,x in a.bones}; out=[]; l=X['thighL'][2]-X['footL'][2]
        for i in range(n):
            t={}; u=i/n
            for s,o in (('L',0),('R',.5)):
                w=(u+o)%1; f=step*(1-2*w/.6) if w<.6 else step*(2*(w-.6)/.4-1); up=0 if w<.6 else math.sin((w-.6)/.4*pi); A=math.asin(np.clip(f/l,-.9,.9)); t['thigh'+s]=-A-up*.5; t['shank'+s]=-A+up*.9; t['foot'+s]=up*.9
            b=math.sin(u*4*pi); t['neck1']=.10*b; t['neck2']=0; out.append(posed(a,t,(0,0,abs(math.sin(u*2*pi))*lift),{'body':Quaternion((0,1,0),.07*math.sin(u*2*pi))}))
        return out,sec,True,2*step/.6
    C={'look':(g(0,11.3,110),11.3,True),'walk':steps(.032,.008,.30)}; clips(a,C); show(a,'Chick',[68,120,20,('look',0),('look',25),('look',50),('look',75),('walk',0),('walk',4),('walk',8),('walk',12)])

# ---- birds: bodies from scans, legs from the hen ----
def onlegs(a,z,y,wide,long,slim=1.):
    """Gives a bird cut from its perch a pair of legs: z and y where they leave the body, in its present size."""
    me=a.o; b=bring('98830a78',-72,beside=True); grid(b); J=lambda x,y_,r=0:tuple(b.grid@Vector((r,(x-18)/585-.5,(602-y_)/585))); p=verts(b.o.data); top,zero=J(398,497)[2],J(0,602)[2]; lo,hi,ya,yb=J(0,0,-.005)[0],J(0,0,.3)[0],J(305,0)[1],J(470,0)[1]; keep(b,lambda p:(p[:,2]<top)&(p[:,0]>lo)&(p[:,1]>J(302,0)[1])&(p[:,1]<J(470,0)[1])); foot=J(400,582,.07); k=long/(top-zero)
    def put(q,s): q=(q-[foot[0],foot[1],zero])*[k*slim,k*slim,k]; q[:,0]=q[:,0]*s+wide*s; q[:,1]+=y; q[:,2]+=z-long; return q
    o2=b.o.copy(); o2.data=b.o.data.copy(); bpy.context.scene.collection.objects.link(o2); base=verts(b.o.data).copy()
    for o,s in ((b.o,1),(o2,-1)):
        o.data.vertices.foreach_set('co',put(base,s).astype(np.float32).ravel())
        if s<0: o.data.flip_normals()
        o.data.update()
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in (me,b.o,o2)]; bpy.context.view_layer.objects.active=me; bpy.ops.object.join(); a.o=me; f=z-long; return dict(hipL=(wide,y-long*.12,z+long*.75),hipR=(-wide,y-long*.12,z+long*.75),hockL=(wide,y+long*.02,z),hockR=(-wide,y+long*.02,z),footL=(wide,y,f+long*.16),footR=(-wide,y,f+long*.16),toeL=(wide,y-long*.7,f+long*.05),toeR=(-wide,y-long*.7,f+long*.05))
def stand(a): # back on the ground after cutting and adding legs
    return a
def small(a,name,pecking=(1,.3,.5)):
    down,fwd,pitch=pecking; X={n:x for n,_,x in a.bones}; h=X['head'][2]; L=X['body'][2]-X['footL'][2]; C={'peck':pecks(a,h*down,h*fwd,pitch,low=L*.12),'look':looks(a),'walk':strut(a,L*.42,L*.22,.34,16)}; clips(a,C); return C
def Songbird():
    a=bring('1b850768',62); grid(a); m=lambda x,y,r=0:px(a,x,y,r,top=10/.613,left=10/.613,cell=.613); zc=px(a,0,119,0,top=10/.613,left=10/.613,cell=.613)
    a.G=Matrix.Identity(4); cut=m(0,120)[2]; keep(a,lambda p:p[:,2]>cut); biggest(a,.05); p=verts(a.o.data); L=float(np.ptp(p[:,1])); a.G=Matrix.Scale(.17/L,4)@Matrix.Translation((-float(np.median(p[:,0])),-float((p[:,1].min()+p[:,1].max())/2),-float(p[:,2].min()))); a.o.data.transform(a.G); P0=verts(a.o.data); legs=m(182,122); belly=.004; legL=.020; move(a,lambda p:p+[0,0,legL-belly]); J=lambda x,y,r=0:tuple(np.array(m(x,y,0))*[0,1,1]+[r,0,legL-belly])
    q=dict(body=J(165,85),rump=J(200,100),neck1=J(118,62),neck2=J(110,50),head=J(106,40),beak=J(82,52),tail=J(215,98),tip=J(300,140)); q.update(onlegs(a,legL+.001,legs[1],.0085,legL,.85)); rebake(a,4200,512,.004); W=birdrig(a,q,1.1); p=where(a); x,y,z=p[...,0],p[...,1],p[...,2]; o=a.pic; l=lum(o)
    sat=o.max(-1)-o.min(-1); red=smooth(.14,.30,sat)*(o[...,0]>o[...,1]); body=smooth(legL*.9,legL+.004,z); wing=(1-red)*body; n=noise(p,260,3); m_=float(np.median(l[(red>.5)&(body>.5)])); s=np.clip(l/m_,.3,2)[...,None]**.55; mw=float(np.median(l[(wing>.5)])); sw=np.clip(l/mw,.35,2.6)[...,None]**.8; yb,zb=J(165,85)[1],J(165,85)[2]; head=smooth(J(128,0)[1],J(116,0)[1],y); up=smooth(-.004,.006,(z-zb)+(y-yb)*.55); bill=smooth(J(92,0)[1],J(88,0)[1],y); eye=smooth(.10,.05,l)*head
    def coat(name,back,belly,wingc,cap,beak,throat=None,bib=None,streak=0,bars=0):
        c=np.array(belly)*s*(1-up[...,None])+np.array(back)*s*up[...,None]
        if streak: c=c*(1-up[...,None]*streak*smooth(.45,.62,noise(p*[3,.6,2],240,8))[...,None])
        w=np.array(wingc)*sw; c=c*(1-wing[...,None])+w*wing[...,None]
        if bars: k=(wing*smooth(.72,.9,np.clip(l/mw/2.2,0,1))*bars)[...,None]; c=c*(1-k)+np.array([.85,.83,.78])*k
        h=(head*(smooth(J(0,56)[2],J(0,50)[2],z) if cap[1] else 1))[...,None]; c=c*(1-h)+np.array(cap[0])*s*h
        if throat: k=(head*smooth(J(0,52)[2],J(0,58)[2],z))[...,None]; c=c*(1-k)+np.array(throat)*s*k
        if bib: k=(smooth(.0045,.002,abs(np.hypot(x*1.3,(z-J(0,60)[2]))-.016))*smooth(J(135,0)[1],J(122,0)[1],y)*smooth(J(0,56)[2],J(0,62)[2],z))[...,None]; c=c*(1-k)+np.array(bib)*k
        k=bill[...,None]; c=c*(1-k)+np.array(beak)*k; c=c*(1-eye[...,None])+o*.5*eye[...,None]; k=1-body[...,None]; picture(name,c*(1-k)+np.array([.22,.18,.16])*np.clip(l/.35,.4,1.6)[...,None]*k)
    coat('Meadowlark',(.47,.37,.25),(.86,.68,.14),(.42,.34,.25),((.40,.31,.22),1),(.45,.40,.34),throat=(.88,.70,.15),bib=(.07,.06,.05),streak=.6); coat('Bluebird',(.20,.35,.56),(.60,.38,.26),(.16,.26,.42),((.20,.36,.58),0),(.10,.10,.11)); coat('Goldfinch',(.84,.68,.10),(.90,.74,.14),(.10,.09,.085),((.08,.075,.07),1),(.80,.50,.28),bars=1); coat('Robin',(.36,.34,.32),(.60,.33,.20),(.30,.28,.26),((.14,.13,.13),0),(.78,.60,.22))
    skin(a,W,(3600,1200,300)); write(a,'Songbird'); small(a,'Songbird',(.72,.35,.75)); show(a,'Meadowlark',[68,110,('peck',20),('walk',3),('look',15)]); show(a,'Bluebird',[68,110]); show(a,'Goldfinch',[68,110]); show(a,'Robin',[68,110])
def Quail():
    a=bring('5916c6d5',-75); grid(a); m=lambda x,y,r=0:px(a,x-1240,y,r); cut=m(0,338)[2]; keep(a,lambda p:p[:,2]>cut); biggest(a,.05); a.G=Matrix.Identity(4); p=verts(a.o.data); tall=float(p[:,2].max()-p[:,2].min()); k=.22/tall; a.G=Matrix.Scale(k,4)@Matrix.Translation((-float(np.median(p[:,0])),-float(m(1500,0)[1]),-float(p[:,2].min()))); a.o.data.transform(a.G); legL=.045; move(a,lambda p:p+[0,0,legL-.008]); J=lambda x,y,r=0:tuple(np.array(m(x,y,0))*[0,1,1]+[r,0,legL-.008])
    q=dict(body=J(1490,250),rump=J(1600,290),neck1=J(1400,165),neck2=J(1393,125),head=J(1393,92),beak=J(1362,85),tail=J(1640,285),tip=J(1785,400)); q.update(onlegs(a,legL,J(1505,0)[1],.020,legL,.9)); rebake(a,5200,512,.006); W=birdrig(a,q); o=a.pic; p=where(a); leg=smooth(legL,legL*.8,p[...,2])[...,None]; picture('Quail',np.clip(o*1.25,0,1)*(1-leg)+np.array([.42,.38,.33])*np.clip(lum(o)/.4,.4,1.5)[...,None]*leg); skin(a,W,(4200,1400,350)); write(a,'Quail'); small(a,'Quail',(.80,.30,.55)); show(a,'Quail',[68,110,20,('peck',20),('walk',0),('walk',4),('walk',8),('look',15)])
def crow():
    a=bring('45a169ef',0); grid(a); return a,(lambda x,y,r=0:tuple(a.G@a.grid@Vector((r,x-.5,y))))
def Raven():
    a,J=crow(); size(a,long=.56,middle=.5); q=dict(body=J(.42,.33),rump=J(.60,.22),neck1=J(.20,.42),neck2=J(.17,.48),head=J(.155,.54),beak=J(.02,.53),tail=J(.72,.20),tip=J(.97,.07),hipL=J(.46,.19,.05),hockL=J(.47,.10,.05),footL=J(.40,.02,.05),toeL=J(.33,.01,.05),hipR=J(.46,.19,-.05),hockR=J(.47,.10,-.05),footR=J(.40,.02,-.05),toeR=J(.33,.01,-.05)); W=birdrig(a,q); own(a,1024); o=a.pic; l=lum(o); picture('Raven',np.clip(l[...,None]*np.array([.95,.97,1.12])*1.05,0,1)); skin(a,W,(4200,1500,350)); write(a,'Raven'); small(a,'Raven',(.86,.30,.55)); show(a,'Raven',[68,120,20,('peck',20),('walk',0),('walk',4),('look',15)])
def Magpie():
    a,J=crow(); size(a,long=.34,middle=.45); t=J(.70,0)[1]; move(a,lambda p:np.stack([p[:,0]*(1-.25*smooth(t,t+.05,p[:,1])),np.where(p[:,1]>t,t+(p[:,1]-t)*2.5,p[:,1]),p[:,2]+np.maximum(0,p[:,1]-t)*.42],1)); far=verts(a.o.data)[:,1].max()
    q=dict(body=J(.42,.33),rump=J(.60,.22),neck1=J(.20,.42),neck2=J(.17,.48),head=J(.155,.54),beak=J(.02,.53),tail=J(.70,.20),tip=(0,float(far),J(.70,.20)[2]-.01),hipL=J(.46,.19,.05),hockL=J(.47,.10,.05),footL=J(.40,.02,.05),toeL=J(.33,.01,.05),hipR=J(.46,.19,-.05),hockR=J(.47,.10,-.05),footR=J(.40,.02,-.05),toeR=J(.33,.01,-.05)); W=birdrig(a,q); own(a,1024); o=a.pic; l=lum(o); p=where(a); x,y,z=p[...,0],p[...,1],p[...,2]; w=(noise(p,70,4)-.5)*.02
    g=lambda u,v:J(u,v)[1:]; belly=smooth(g(0,.36)[1],g(0,.31)[1],z+.45*(y-g(.3,0)[0])+w)*smooth(g(.24,0)[0],g(.28,0)[0],y+w*.5)*smooth(g(.66,0)[0],g(.62,0)[0],y)*smooth(g(0,.15)[1],g(0,.17)[1],z); sh=smooth(.045,.035,np.hypot((y-g(.37,0)[0])*.55,z-g(0,.40)[1])+w)*smooth(.022,.03,abs(x)); white=np.clip(np.maximum(belly,sh),0,1)[...,None]; s=np.clip(l/np.median(l),.4,2.2)[...,None]; blue=(smooth(g(.48,0)[0],g(.56,0)[0],y)*smooth(.3,.5,noise(p*[2,.3,1],60,2)))[...,None]; c=np.array([.055,.058,.068])*s; c=c*(1-blue)+np.array([.045,.13,.20])*s*blue; picture('Magpie',c*(1-white)+np.array([.86,.85,.82])*s**.25*white); skin(a,W,(4200,1500,350)); write(a,'Magpie'); small(a,'Magpie',(.86,.30,.55)); show(a,'Magpie',[68,120,20,('peck',20),('walk',0),('look',15)])
def Roadrunner():
    a,J=crow(); size(a,long=.30,middle=.45); t=J(.68,0)[1]; h=J(0,.16)[2]; nk=J(.24,0)[1]
    def f(p):
        y=np.where(p[:,1]>t,t+(p[:,1]-t)*2.4,p[:,1]); z=p[:,2]+np.maximum(0,p[:,1]-t)*.75; x=p[:,0]*(1-.35*smooth(t,t+.05,p[:,1]))*.86; leg=np.minimum(z,h); z=z+leg*1.15; k=smooth(nk+.03,nk-.03,p[:,1]); z=z+k*.032; x*=1-.12*k; b=smooth(J(.10,0)[1],J(.07,0)[1],p[:,1]); y=y-b*(J(.10,0)[1]-p[:,1])*.5; cr=smooth(J(0,.585)[2],J(0,.60)[2],p[:,2])*smooth(J(.12,0)[1],J(.16,0)[1],p[:,1]); z=z+cr*.010; return np.stack([x,y,z],1)
    G0=J; move(a,f); K=lambda u,v,r=0:tuple(f(np.array([G0(u,v,r)]))[0]); far=float(verts(a.o.data)[:,1].max()); q=dict(body=K(.42,.33),rump=K(.60,.24),neck1=K(.24,.40),neck2=K(.18,.48),head=K(.155,.54),beak=K(.02,.53),tail=K(.68,.20),tip=(0,far,K(.68,.20)[2]+.02),hipL=K(.44,.19,.05),hockL=K(.50,.10,.05),footL=K(.40,.02,.05),toeL=K(.33,.01,.05),hipR=K(.44,.19,-.05),hockR=K(.50,.10,-.05),footR=K(.40,.02,-.05),toeR=K(.33,.01,-.05)); W=birdrig(a,q); own(a,1024); o=a.pic; l=lum(o); p=where(a); x,y,z=p[...,0],p[...,1],p[...,2]; s=np.clip(l/np.median(l),.5,2)[...,None]**.5; n=noise(p*[2.4,.5,1.8],190,4); st=smooth(.42,.60,n)[...,None]; brown=np.array([.25,.19,.135]); buff=np.array([.70,.61,.47]); c=(brown*st+buff*.82*(1-st))*s; belly=smooth(K(0,.28)[2],K(0,.20)[2],z)*smooth(K(0,.14)[2]-.005,K(0,.15)[2],z)*smooth(K(.7,0)[1],K(.62,0)[1],y); c=c*(1-belly[...,None])+np.array([.80,.74,.63])*s*belly[...,None]; tl=smooth(K(.66,0)[1],K(.72,0)[1],y)[...,None]; c=c*(1-tl)+np.array([.20,.17,.15])*s*tl; cap=(smooth(K(0,.56)[2],K(0,.58)[2],z)*smooth(K(.26,0)[1],K(.22,0)[1],y))[...,None]; c=c*(1-cap)+np.array([.13,.11,.12])*s*cap; bl=smooth(K(.085,0)[1],K(.07,0)[1],y)[...,None]; c=c*(1-bl)+np.array([.25,.23,.21])*s*bl; eye=smooth(.11,.07,l)[...,None]*smooth(K(.18,0)[1],K(.15,0)[1],y)[...,None]; c=c*(1-eye)+np.array([.04,.035,.03])*eye; leg=smooth(K(0,.13)[2],K(0,.11)[2],z)[...,None]; picture('Roadrunner',c*(1-leg)+np.array([.47,.44,.42])*s*leg)
    skin(a,W,(4200,1500,350)); write(a,'Roadrunner'); H=a.bones[0][2][2]; C={'look':looks(a),'walk':strut(a,.07,.035,.42,20,low=.012),'run':strut(a,.15,.07,.26,20,bob=0,duty=.42,pitch=.10,run=True,low=.014)}; clips(a,C); show(a,'Roadrunner',[68,120,20,('walk',0),('walk',5),('run',0),('run',5),('look',15)])

# ---- birds in the air ----
DOVE={'Root_M_02':'body','Tail1_M_023':'tail','Chest_M_035':'chest','Head_M_043':'head','Hip_L_00':'legL','Hip_R_03':'legR'}; DUP={'body':None,'tail':'body','chest':'body','head':'chest','legL':'body','legR':'body'}
for q,t in (('L',('047','048','049','050','051')),('R',('036','037','038','039','040'))): DOVE.update({f'bd_Shoulder_{q}_{t[1]}':'arm'+q,f'Elbow_{q}_{t[2]}':'fore'+q,f'Wrist_{q}_{t[3]}':'hand'+q,f'IndexFinger1_{q}_{t[4]}':'tipw'+q}); DUP.update({'arm'+q:'chest','fore'+q:'arm'+q,'hand'+q:'fore'+q,'tipw'+q:'hand'+q})
def Flyer():
    a=bring('6b91be2a',0,rest=True); p=verts(a.o.data); a.G=Matrix.Scale(.17/float(np.ptp(p[:,1])),4)@Matrix.Translation((0,-float((p[:,1].min()+p[:,1].max())/2),-float((a.restB['Root_M_02']).translation[2]))); a.o.data.transform(a.G); own(a,512); o=a.pic; rigged(a,DOVE,DUP,(2200,800,200)); write(a,'Flyer'); P,N,U,T,_=corner(a.o); h,w=o.shape[:2]; r=spread(U,T,P,w,h); nn=spread(U,T,N,w,h); x,y,z=r[...,0],r[...,1],r[...,2]; l=lum(o); s=np.clip(l/np.median(l[l>.02]),.35,2)[...,None]**.6; X={n:x_ for n,_,x_ in a.bones}; wing=smooth(.018,.024,abs(x)); tail=smooth(X['tail'][1]+.005,X['tail'][1]+.015,y); head=smooth(X['head'][1]+.004,X['head'][1]-.004,y); up=smooth(-.25,.25,nn[...,2]); bill=smooth(y.min()+.014,y.min()+.009,y)
    def coat(n,back,belly,wingc,cap,beak):
        k=up[...,None]; c=np.array(belly)*(1-k)+np.array(back)*k; f=np.maximum(wing,tail)[...,None]; c=c*(1-f)+np.array(wingc)*f; k=head[...,None]*(1 if cap[1] else up[...,None]); c=c*(1-k)+np.array(cap[0])*k; k=bill[...,None]; picture(n+'Fly',c*s*(1-k)+np.array(beak)*k)
    coat('Meadowlark',(.47,.37,.25),(.80,.63,.16),(.42,.34,.25),((.40,.31,.22),0),(.45,.40,.34)); coat('Bluebird',(.20,.35,.56),(.60,.38,.26),(.16,.28,.46),((.20,.36,.58),1),(.1,.1,.11)); coat('Goldfinch',(.80,.65,.12),(.86,.72,.18),(.10,.09,.085),((.80,.66,.14),1),(.80,.50,.28)); coat('Robin',(.36,.34,.32),(.60,.33,.20),(.30,.28,.26),((.14,.13,.13),1),(.78,.60,.22))
    clips(a,{'flap':(sample(a,DOVE,0,18.4/24,18,air=True),.767,True)}); show(a,'MeadowlarkFly',[68,0,('flap',0),('flap',5),('flap',9),('flap',14)]); show(a,'GoldfinchFly',[('flap',2)]); show(a,'BluebirdFly',[('flap',2)]); show(a,'RobinFly',[('flap',2)])
PIG={'Bip01Spine1_019':'body','Bip01Tail_039':'tail','Bip01Neck_021':'neck','Bip01Head_00':'head'}; PUP={'body':None,'tail':'body','neck':'body','head':'neck'}
for q,t in (('L',('026','027','028','029','031','030')),('R',('033','034','035','036','038','037'))): PIG.update({f'Bip01{q}UpperArm_{t[0]}':'arm'+q,f'Bip01{q}UpperArm_1_{t[1]}':'up'+q,f'Bip01{q}ForeArm_{t[2]}':'fore'+q,f'Bip01{q}Hand_{t[3]}':'hand'+q,f'Bip01{q}UpperArm_wing01_{t[4]}':'wa'+q,f'Bip01{q}UpperArm_wing_{t[5]}':'wb'+q}); PUP.update({'arm'+q:'body','up'+q:'arm'+q,'fore'+q:'up'+q,'hand'+q:'fore'+q,'wa'+q:'up'+q,'wb'+q:'up'+q})
def Wader():
    # A bigger bird with quick wings: raven, magpie, duck and quail in flight.
    a=bring('5884a0f5',-90,rest=True); p=verts(a.o.data); a.G=Matrix.Scale(.34/float(np.ptp(p[:,1])),4)@Matrix.Translation((0,-float((a.restB['Bip01Spine1_019']).translation[1]),-float((a.restB['Bip01Spine1_019']).translation[2]))); a.o.data.transform(a.G); own(a,512); o=a.pic; rigged(a,PIG,PUP,(1482,700,200)); write(a,'Wader'); P,N,U,T,_=corner(a.o); h,w=o.shape[:2]; r=spread(U,T,P,w,h); nn=spread(U,T,N,w,h); x,y,z=r[...,0],r[...,1],r[...,2]; l=lum(o); s=np.clip(l/np.median(l[l>.05]),.3,1.5)[...,None]; X={n:x_ for n,_,x_ in a.bones}; say('wader',{k:np.round(v,3).tolist() for k,v in X.items()}); ax=abs(x); wing=smooth(.035,.05,ax); tip=smooth(.55,.85,ax/ax.max()); tail=smooth(X['tail'][1],X['tail'][1]+.02,y)*(1-wing); head=smooth(X['neck'][1]-.015,X['neck'][1]-.03,y)*(1-wing); up=smooth(-.2,.3,nn[...,2])
    def lay(c,k,d): return c*(1-k[...,None])+np.array(d)*k[...,None]
    b=np.ones_like(o); c=b*np.array([.06,.062,.072]); picture('RavenFly',c*s**2); c=lay(c,(1-up)*(1-wing)*(1-head)*(1-tail),(.84,.83,.80)); c=lay(c,tip*.9,(.80,.80,.78)); c=lay(c,tail,(.05,.13,.19)); picture('MagpieFly',c*s**1.3); c=b*np.array([.45,.38,.30]); c=lay(c,wing,(.47,.42,.36)); c=lay(c,wing*smooth(.02,.05,y-X['foreL'][1])*(1-tip),(.14,.24,.45)); c=lay(c,head,(.07,.27,.17)); c=lay(c,tail,(.75,.72,.66)); picture('DuckFly',c*s**1.3); c=b*np.array([.44,.42,.41]); c=lay(c,wing,(.40,.35,.30)); c=lay(c,head,(.35,.22,.15)); picture('QuailFly',c*s**1.5)
    t0,t1=period(a,PIG,.55,1.75,.22,.60); clips(a,{'flap':(sample(a,PIG,t0,t1,16,facing=90,air=True),t1-t0,True)}); show(a,'RavenFly',[68,0,('flap',0),('flap',4),('flap',8),('flap',12)]); show(a,'MagpieFly',[('flap',5),('flap',5,0)]); show(a,'DuckFly',[('flap',5)]); show(a,'QuailFly',[('flap',5)])
GULL={'Bn-Back-2_13':'body','Bn-Tail_14':'tail','Bn-Neck_3':'neck','Bn-Head_2':'head'}; GUP={'body':None,'tail':'body','neck':'body','head':'neck'}
for q,t in (('L',(8,7,6,5)),('R',(12,11,10,9))): GULL.update({f'Bn-{q}-Wing-{i+1}_{t[i]}':f'w{i+1}{q}' for i in range(4)}); GUP.update({f'w1{q}':'body',f'w2{q}':f'w1{q}',f'w3{q}':f'w2{q}',f'w4{q}':f'w3{q}'})
def soarer(name,span,chord,paint,neck=1.,headk=1.,tail=1.,taper=0):
    a=bring('dc42ffc8',90,rest=True); wide(a,span); J={v:np.array((a.G@a.restB[k]).translation) for k,v in GULL.items()}; ox=span*.075
    def f(p):
        ax=abs(p[:,0]); w=smooth(ox*.8,ox*1.5,ax); line=np.interp(ax,[abs(J[f'w{i}L'][0]) for i in (1,2,3,4)],[J[f'w{i}L'][1] for i in (1,2,3,4)]); y=p[:,1]; y=y+w*(y-line)*(chord*(1-taper*ax/ax.max())-1); n=(1-w)*np.maximum(0,J['neck'][1]+span*.01-p[:,1]); y=y-n*(neck-1); k=(1-w)*np.maximum(0,p[:,1]-J['tail'][1]); y=y+k*(tail-1); x=p[:,0]; hd=(1-w)*smooth(J['neck'][1],J['head'][1],p[:,1]); mid=np.median(p[hd>.9,2]) if (hd>.9).any() else 0; return np.stack([x*(1+hd*(headk-1)),y,p[:,2]+hd*(p[:,2]-mid)*(headk-1)],1)
    move(a,f); own(a,512); rigged(a,GULL,GUP,(3000,1000,260)); write(a,name); o=a.pic; h,w=o.shape[:2]; P,N,U,T,_=corner(a.o); r=spread(U,T,P,w,h); nn=spread(U,T,N,w,h); q=dict(x=abs(r[...,0])/span*2,y=r[...,1]/span,z=r[...,2],up=smooth(-.2,.2,nn[...,2]),wing=smooth(ox*1.0,ox*1.5,abs(r[...,0])),n=noise(r,40/span,3),J={k:v/span for k,v in J.items()},l=np.clip(lum(o)/.6,.35,1.2)); line=np.interp(q['x'],[abs(q['J'][f'w{i}L'][0])*2 for i in (1,2,3,4)],[q['J'][f'w{i}L'][1] for i in (1,2,3,4)]); q['rear']=q['y']-line; say(name,'rear',np.percentile(q['rear'][q['wing']>.5],[1,25,50,75,99]).round(3)); c=paint(q,lambda c,k,d:c*(1-np.clip(k,0,1)[...,None])+np.array(d)*np.clip(k,0,1)[...,None],np.ones_like(o)); picture(name,np.clip(c,0,1))
    t0,t1=period(a,GULL,.3,3.0,.8,1.6); clips(a,{'flap':(sample(a,GULL,t0,t1,20,air=True),t1-t0,True),'glide':(sample(a,GULL,4.3,5.7,16,closed=False,air=True),1.4,True)}); show(a,name,[68,('flap',0),('flap',5),('flap',10),('glide',5),('glide',5,0),('glide',5,180)])
def Vulture():
    def paint(q,lay,b):
        c=b*np.array([.13,.095,.08])*(.7+.6*q['n'][...,None]); c=lay(c,q['wing']*(1-q['up'])*smooth(.01,.03,q['rear']),(.50,.47,.45)); hd=(1-q['wing'])*smooth(q['J']['neck'][1]-.005,q['J']['neck'][1]-.02,q['y']); c=lay(c,hd,(.62,.20,.17)); return lay(c,(1-q['wing'])*smooth(q['y'].min()+.03,q['y'].min()+.022,q['y']),(.88,.82,.72))
    soarer('Vulture',1.65,1.55,paint,neck=.72,headk=.85,tail=1.1)
def Hawk():
    def paint(q,lay,b):
        c=b*np.array([.36,.25,.16])*(.65+.7*q['n'][...,None]); under=1-q['up']; bars=.5+.5*np.sin(q['rear']*420); c=lay(c,under,(.82,.75,.64)); c=lay(c,under*q['wing']*smooth(.02,.03,q['rear'])*bars*.45,(.35,.28,.22)); c=lay(c,under*q['wing']*smooth(.0,-.01,q['rear'])*smooth(.5,.1,q['x'])*.8,(.30,.20,.14)); c=lay(c,smooth(.80,.92,q['x']),(.16,.12,.10)); c=lay(c,under*(1-q['wing'])*smooth(.025,.012,abs(q['y']-.02))*smooth(.45,.6,q['n']),(.35,.22,.14)); c=lay(c,(1-q['wing'])*smooth(q['J']['tail'][1]+.02,q['J']['tail'][1]+.035,q['y']),(.66,.33,.18)); c=lay(c,(1-q['wing'])*smooth(q['J']['neck'][1]-.005,q['J']['neck'][1]-.02,q['y']),(.36,.24,.16)); return lay(c,(1-q['wing'])*smooth(q['y'].min()+.03,q['y'].min()+.022,q['y']),(.20,.19,.19))
    soarer('Hawk',1.25,1.45,paint,neck=.62,tail=1.15)
def Goose():
    def paint(q,lay,b):
        c=b*np.array([.42,.35,.28])*(.75+.5*q['n'][...,None]); c=lay(c,(1-q['up'])*(1-q['wing']),(.70,.64,.55)); c=lay(c,q['wing']*smooth(.02,.05,q['rear']),(.20,.17,.15)); nk=(1-q['wing'])*smooth(q['J']['neck'][1]+.01,q['J']['neck'][1]-.005,q['y']); c=lay(c,nk,(.07,.065,.065)); c=lay(c,(1-q['wing'])*smooth(.012,.008,abs(q['y']-(q['y'].min()+.055))),(.86,.84,.80)); tl=(1-q['wing'])*smooth(q['J']['tail'][1]+.01,q['J']['tail'][1]+.02,q['y']); c=lay(c,tl,(.88,.86,.82)); return lay(c,tl*smooth(q['y'].max()-.06,q['y'].max()-.05,q['y']),(.09,.08,.08))
    soarer('Goose',1.5,.95,paint,neck=2.3,tail=.7)
def Duck():
    a=bring('415584bc',0,frame=0); size(a,long=.52,middle=.5,lift=-.115); own(a,1024); o=a.pic; picture('Duck1',np.clip(o*1.1,0,1)); p=where(a); head=smooth(.14,.17,p[...,2]); l=lum(o); n=noise(p,60,3); s=np.clip(l/.25,.45,1.7)[...,None]**.6; bill=smooth(.18,.3,o[...,0]-o[...,2])*smooth(-.18,-.2,p[...,1]); c=np.array([.47,.36,.24])*s*(.6+.8*n[...,None]); picture('Duck2',c*(1-bill[...,None])+np.array([.62,.42,.20])*bill[...,None]); still(a,(4200,1400,350)); write(a,'Duck'); a.clips={}; show(a,'Duck1',[68,120]); show(a,'Duck2',[68])
BAT={'Chest_02':'body','Haed_04':'head'}; BUP={'body':None,'head':'body'}
for q,t in (('L',('012','013','014','015','016','017')),('R',('018','019','020','021','022','023'))): BAT.update({f'Clavicle_{q}_{t[0]}':'arm'+q,f'Elbow_{q}_{t[1]}':'fore'+q,f'Hand_{q}_{t[2]}':'hand'+q,f'Finger_3_{q}_{t[3]}':'f3'+q,f'Finger_2_{q}_{t[4]}':'f2'+q,f'Finger_1_{q}_{t[5]}':'f1'+q}); BUP.update({'arm'+q:'body','fore'+q:'arm'+q,'hand'+q:'fore'+q,'f3'+q:'hand'+q,'f2'+q:'hand'+q,'f1'+q:'hand'+q})
def Bat():
    a=bring('28af38de',0,rest=True,turned=Matrix.Rotation(math.radians(62),4,'X')@Matrix.Rotation(-pi/2,4,'Z')); wide(a,.34); own(a,256); picture('Bat',np.clip(a.pic*1.6,0,1)); rigged(a,BAT,BUP,(1100,500,160)); write(a,'Bat'); t0,t1=period(a,BAT,.1,2.1,.25,.9); clips(a,{'flap':(sample(a,BAT,t0,t1,14,air=True),t1-t0,True)}); show(a,'Bat',[68,0,('flap',0),('flap',4),('flap',8)])

# ---- small game ----
HARE={'Root_M_02':'body','Tail0_M_08':'tail','Spine2_M_012':'spine','Chest_M_013':'chest','Neck_M_019':'neck','Head_M_020':'head'}; HUP={'body':None,'tail':'body','spine':'body','chest':'spine','neck':'chest','head':'neck'}
for q,t in (('L',('038','039','040','041','032','033','034','035','028','029','030')),('R',('03','04','05','06','014','015','00','016','023','024','025'))):
    HARE.update({f'backHip_{q}_{t[0]}':'hip'+q,f'backKnee_{q}_{t[1]}':'knee'+q,f'backAnkle_{q}_{t[2]}':'hock'+q,f'backToes_{q}_{t[3]}':'hindtoe'+q,f'frontRump_{q}_{t[4]}':'shoulder'+q,f'frontHip_{q}_{t[5]}':'arm'+q,f'frontKnee_{q}_{t[6]}':'fore'+q,f'frontAnkle_{q}_{t[7]}':'paw'+q,f'Ear_{q}_{t[8]}':'ear'+q,f'Ear1_{q}_{t[9]}':'earb'+q}); HUP.update({'hip'+q:'body','knee'+q:'hip'+q,'hock'+q:'knee'+q,'hindtoe'+q:'hock'+q,'shoulder'+q:'chest','arm'+q:'shoulder'+q,'fore'+q:'arm'+q,'paw'+q:'fore'+q,'ear'+q:'head','earb'+q:'ear'+q})
def Rabbit():
    a=bring('e7213589',0,rest=True); biggest(a,.03); size(a,long=.46,middle=.5); own(a,256); rigged(a,HARE,HUP,(2500,900,250)); write(a,'Rabbit'); o=a.pic; l=lum(o); p=where(a); n=noise(p,90,4)*.6+noise(p,200,5)*.4; s=np.clip(l/np.median(l[l>.1]),.35,1.6)[...,None]; X={m:x for m,_,x in a.bones}; c=np.array([.50,.41,.30])*(.55+.9*n[...,None])*s; nrm=None; P,N,U,T,_=corner(a.o); nn=spread(U,T,N,o.shape[1],o.shape[0]); belly=smooth(-.35,-.75,nn[...,2])*smooth(X['chest'][2],X['chest'][2]-.05,p[...,2]); c=c*(1-belly[...,None])+np.array([.80,.76,.68])*s*belly[...,None]; tl=smooth(X['tail'][1]+.012,X['tail'][1]+.022,p[...,1]); c=c*(1-tl[...,None])+np.array([.88,.86,.82])*tl[...,None]; dk=smooth(.22,.14,l)[...,None]; picture('Rabbit',c*(1-dk)+o*dk)
    run=sample(a,HARE,0,10.4/24,18,floor=.3); sit=sample(a,HARE,0,.01,1,floor=.3,closed=False)[0]; K=[(0,(0,0,0,0)),(.14,(0,0,0,0)),(.17,(.5,0,.3,0)),(.36,(.5,0,.3,0)),(.39,(.1,0,0,0)),(.45,(0,.55,0,0)),(.48,(0,.62,0,0)),(.66,(0,.55,0,0)),(.72,(-.1,-.12,0,.3)),(.80,(-.55,-.10,0,.3)),(.93,(-.5,-.08,0,0))]; still_=[]
    for i,(look,down,el,er) in enumerate(smoothkeys(K,80)): r=bend(a,sit,'neck',turned(XX,down*.9)); r=bend(a,r,'head',turned(ZZ,look)@turned(XX,down*.5+.02*math.sin(i*1.9))); r=bend(a,r,'earL',turned(ZZ,el)@turned(XX,-el)); r=bend(a,r,'earR',turned(ZZ,-er)@turned(XX,-er)); still_.append(r)
    clips(a,{'run':(run,.433,True,.9),'sit':(still_,6.,True)}); show(a,'Rabbit',[68,120,20,('run',0),('run',5),('run',9),('run',14),('sit',0),('sit',20),('sit',44)])
def PrairieDog():
    K={'Bone_12':'body','Bone.001_11':'chest','Bone.002_2':'neck','Bone.003_1':'head','Bone.006_15':'tail1','Bone.007_14':'tail2','Bone.018_5':'armL','Bone.019_4':'foreL','Bone.020_3':'handL','Bone.023_9':'armR','Bone.024_8':'foreR','Bone.025_7':'handR'}; U_={'body':None,'chest':'body','neck':'chest','head':'neck','tail1':'body','tail2':'tail1','armL':'chest','foreL':'armL','handL':'foreL','armR':'chest','foreR':'armR','handR':'foreR'}
    a=bring('bf70e9fd',0,rest=True); size(a,tall=.38,middle=.3); hi=a.o; names=[g.name for g in hi.vertex_groups]; full=verts(hi.data).copy(); wt=[[(names[e.group],e.weight) for e in v.groups] for v in hi.data.vertices]; rebake(a,4200,512,.006)
    kd=KDTree(len(full)); [kd.insert(q,i) for i,q in enumerate(full)]; kd.balance(); a.o.vertex_groups.clear(); g={n:a.o.vertex_groups.new(name=n) for n in names}
    for v in a.o.data.vertices:
        for n,w in wt[kd.find(v.co)[1]]: g[n].add([v.index],w,'REPLACE')
    X0=(a.G@a.restB['Bone.007_14']).translation; 
    rigged(a,K,U_,(4200,1400,350)); 
    for lv in a.levels: t=np.maximum(0,lv[0][:,1]-float(X0[1])-.0); lv[0][:,1]-=t*.5
    write(a,'PrairieDog'); o=a.pic; l=lum(o); p=where(a); n=noise(p,110,4)*.6+noise(p,230,5)*.4; s=np.clip(l/np.median(l[l>.05]),.35,1.6)[...,None]**.7; front=smooth(.02,-.05,p[...,1]); c=(np.array([.60,.47,.31])*(1-front[...,None])+np.array([.72,.60,.43])*front[...,None])*(.68+.62*n[...,None])*s; tl=smooth(.30,.34,p[...,1]/max(1e-6,float(p[...,1].max()))*.5+.0)*0; dk=smooth(.10,.05,l)[...,None]; picture('PrairieDog',c*(1-dk)+o*dk)
    base=posed(a,{}); arms=lambda r,t:bend(a,bend(a,r,'handL',turned(XX,t)),'handR',turned(XX,t)); calm=arms(base,1.85); W_=[]; B_=[]
    for i,(look,nod) in enumerate(smoothkeys([(0,(0,0)),(.15,(0,0)),(.18,(.7,0)),(.38,(.7,0)),(.41,(.15,.1)),(.6,(.15,.1)),(.63,(-.8,0)),(.88,(-.8,0)),(.92,(0,0))],72)): r=bend(a,calm,'chest',turned(ZZ,look*.25)@turned(XX,.02*math.sin(i*.35))); W_.append(bend(a,r,'neck',turned(ZZ,look*.75)@turned(XX,nod)))
    for i,(k,) in enumerate(smoothkeys([(0,(0,)),(.12,(1,)),(.3,(1,)),(.45,(0,)),(.6,(.9,)),(.75,(.9,)),(.9,(0,))],30)): r=bend(a,arms(base,1.85+k*.7),'chest',turned(XX,-.28*k)); B_.append(bend(a,r,'neck',turned(XX,-.45*k)))
    clips(a,{'look':(W_,6.,True),'bark':(B_,1.3,True)}); show(a,'PrairieDog',[68,120,10,('look',0),('look',0,10),('look',20,10),('bark',5),('bark',5,10)])
def Lizard():
    a=bring('8ec48111',90,without=('Material.001',)); 
    for o in []: pass
    p=verts(a.o.data); y0=float(p[:,1].min()); keep(a,lambda p:p[:,1]<y0+6.2); p=verts(a.o.data); L=6.2; end=y0+L; yb=np.linspace(y0,end,60); cx=np.array([np.median(p[abs(p[:,1]-t)<.12][:,0]) if (abs(p[:,1]-t)<.12).sum()>8 else np.nan for t in yb]); cx=np.interp(yb,yb[~np.isnan(cx)],cx[~np.isnan(cx)]); zc=np.array([np.median(p[abs(p[:,1]-t)<.12][:,2]) if (abs(p[:,1]-t)<.12).sum()>8 else 0 for t in yb])
    def f(q): t=q[:,1]; k=smooth(y0+3.6,end,t); back=smooth(y0+3.2,y0+4.5,t); c=np.interp(t,yb,cx); z=np.interp(t,yb,zc); q[:,0]=(q[:,0]-c*back)*(1+.25*(1-back)) ; q[:,0]=q[:,0]-(q[:,0]-0*c)*k*.92*back; q[:,2]=q[:,2]-(q[:,2]-z)*k*.92; return q
    move(a,f); size(a,long=.30,middle=.38); rebake(a,3200,512,.006,2e-4,.0016); P=verts(a.o.data); q=lambda u:-.38*.30+u*.30; a.bones=[('body',None,(0,q(.38),.02)),('head','body',(0,q(.14),.02)),('tail1','body',(0,q(.52),.012)),('tail2','tail1',(0,q(.72),.01))]; y=P[:,1]; W=np.stack([np.zeros(len(P)),smooth(q(.20),q(.08),y),smooth(q(.46),q(.58),y)*(1-smooth(q(.66),q(.78),y)),smooth(q(.66),q(.78),y)],1); W[:,0]=1-W.sum(1); skin(a,np.clip(W,0,1),(3000,1000,250)); write(a,'Lizard'); o=a.pic; picture('Lizard1',np.clip(o*1.5*np.array([1.05,.97,.82]),0,1)); p=where(a); n=noise(p,120,3); l=lum(o); s=np.clip(l/np.median(l[l>.03]),.4,2)[...,None]**.7; c=np.array([.30,.42,.36])*s; sp=smooth(.66,.74,n)[...,None]; picture('Lizard2',c*(1-sp)+np.array([.75,.72,.55])*sp)
    wig=lambda t,k:bend(a,bend(a,bend(a,posed(a,{}),'head',turned(ZZ,-k*.5*math.sin(t))),'tail1',turned(ZZ,k*math.sin(t))),'tail2',turned(ZZ,k*1.3*math.sin(t-1))); R=[bend(a,wig(i/16*2*pi,.45),'body',turned(ZZ,.16*math.sin(i/16*2*pi+1.2))) for i in range(16)]; D=[bend(a,posed(a,{'body':-.16*abs(math.sin(k*3*pi)) if k<.5 else 0}),'head',turned(ZZ,v)@turned(XX,-.15)) for k,v in [(i/50,smoothkeys([(0,(0,)),(.5,(0,)),(.54,(.6,)),(.75,(.6,)),(.79,(-.4,)),(.95,(-.4,))],50)[i][0]) for i in range(50)]]
    clips(a,{'run':(R,.22,True),'look':(D,4.,True)}); show(a,'Lizard1',[60,120,('run',4),('look',5),0]); show(a,'Lizard2',[60])
def Rattler():
    a=bring('6c0a89fd',0,without=('Material.001',)); p=verts(a.o.data); xb=np.linspace(p[:,0].min(),p[:,0].max(),90); mid=np.array([[(q[:,1].min()+q[:,1].max())/2,(q[:,2].min()+q[:,2].max())/2] if len(q)>5 else [np.nan]*2 for q in (p[abs(p[:,0]-t)<.14] for t in xb)]); ok=~np.isnan(mid[:,0]); L=1.34
    # Laid in a coil with the head drawn back over it and the rattle up.
    pts=[(0,-.205,.165),(0,-.15,.172),(.005,-.10,.172),(.035,-.045,.150),(.045,.005,.118),(.01,.045,.092),(-.05,.06,.084)]; n=46; R0=.118
    for i in range(n): t=i/(n-1); g=2.45+t*2*pi*1.42; r=R0*(.80+.32*t); pts.append((r*math.cos(g),.02+r*math.sin(g),.083-.055*min(1,t*2.1)))
    e=pts[-1]; g=2.45+2*pi*1.42; tx,ty=-math.sin(g),math.cos(g); pts+=[(e[0]+tx*.05-.004*math.cos(g),e[1]+ty*.05,e[2]+.004),(e[0]+tx*.085-.02*math.cos(g),e[1]+ty*.085,e[2]+.035),(e[0]+tx*.10-.03*math.cos(g),e[1]+ty*.10,e[2]+.085),(e[0]+tx*.105-.035*math.cos(g),e[1]+ty*.105,e[2]+.125)]
    c=np.array(pts); d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(c,axis=0),axis=1))]; tot=d[-1]; u=np.linspace(0,tot,500); c=np.stack([np.interp(u,d,c[:,i]) for i in range(3)],1)
    for _ in range(60): c[1:-1]=(c[:-2]+c[1:-1]*2+c[2:])/4
    d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(c,axis=0),axis=1))]; tot=d[-1]; T=np.gradient(c,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); up=np.array([0,0,1.]); B=np.cross(up,T); bl=np.linalg.norm(B,axis=1,keepdims=True); B/=np.maximum(bl,1e-6)
    for i in range(1,500):
        if (B[i]*B[i-1]).sum()<0 or bl[i]<.25: q=B[i-1]-T[i]*(B[i-1]@T[i]); B[i]=q/np.linalg.norm(q)
    N=np.cross(T,B); say('snake',round(tot,3),'m'); x0,x1=p[:,0].min(),p[:,0].max(); k=tot/(x1-x0)*1.16
    def f(q): s=(q[:,0]-x0)/(x1-x0)*tot; m=np.stack([np.interp(q[:,0],xb[ok],mid[ok,i]) for i in (0,1)],1); thin_=1+.25*smooth(.10,.0,s)*0; w=lambda V:np.stack([np.interp(s,d,V[:,i]) for i in range(3)],1); b=w(B); b/=np.linalg.norm(b,axis=1,keepdims=True); nn=w(N); nn/=np.linalg.norm(nn,axis=1,keepdims=True); return w(c)+b*((q[:,1]-m[:,0])*k)[:,None]+nn*((q[:,2]-m[:,1])*k)[:,None]
    move(a,f); S_=np.array(a.o.data.vertices[0].co); me=a.o; bm=[]; faces=[]; tp=c[-1]; td=T[-1]; e1=B[-1]; e2=np.cross(td,e1); rings=[]; 
    for j in range(7):
        r=.0125*(1-.07*j)
        for h_,w_ in ((0,.72),(.35,1),(.8,.95),(.98,.66)): rings.append((-.004+j*.0095+h_*.0095,r*w_))
    for h_,r in rings:
        for i in range(8): g=i*pi/4; bm.append(tuple(tp+td*h_+e1*math.cos(g)*r+e2*math.sin(g)*r*.72))
    for j in range(len(rings)-1):
        for i in range(8): faces.append((j*8+i,j*8+(i+1)%8,(j+1)*8+(i+1)%8,(j+1)*8+i))
    faces.append(tuple(range((len(rings)-1)*8,len(rings)*8))); m=bpy.data.meshes.new('rattle'); m.from_pydata(bm,[],faces); mt=bpy.data.materials.new('horn'); mt.use_nodes=True; [q for q in mt.node_tree.nodes if q.type=='BSDF_PRINCIPLED'][0].inputs['Base Color'].default_value=(.55,.42,.26,1); m.materials.append(mt); m.uv_layers.new(name=me.data.uv_layers[0].name); o=bpy.data.objects.new('rattle',m); bpy.context.scene.collection.objects.link(o); bpy.ops.object.select_all(action='DESELECT'); me.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active=me; bpy.ops.object.join(); a.o=me; z=float(verts(me.data)[:,2].min()); move(a,lambda q:q-[0,0,z+.004]); c[:,2]-=z+.004
    rebake(a,6500,1024,.004); P=verts(a.o.data); kd=KDTree(500); [kd.insert(q,i) for i,q in enumerate(c)]; kd.balance(); cand=np.array([kd.find(q)[1] for q in P])/499*tot; at_=lambda s:tuple(c[int(np.argmin(abs(d-s)))]); a.bones=[('body',None,(0,.02,.03)),('neck','body',at_(.20)),('neck2','neck',at_(.11)),('head','neck2',at_(.05)),('tail','body',at_(tot-.10)),('rattle','tail',at_(tot-.02))]; W=np.zeros((len(P),6)); W[:,1]=smooth(.25,.17,cand)*(1-smooth(.14,.08,cand)); W[:,2]=smooth(.14,.08,cand)*(1-smooth(.065,.04,cand)); W[:,3]=smooth(.065,.04,cand); W[:,4]=smooth(tot-.13,tot-.07,cand)*(1-smooth(tot-.035,tot-.015,cand)); W[:,5]=smooth(tot-.035,tot-.015,cand); W[:,0]=1-W.sum(1); W=settle(a.o,np.clip(W,0,1),2); skin(a,W,(6000,2000,500)); write(a,'Rattler'); o=a.pic; picture('Rattler',np.clip(o**.82*np.array([1.34,1.22,.98]),0,1))
    b0=posed(a,{}); Q=[]; A=[]; E=[]
    for i in range(48): t=i/48*2*pi; r=bend(a,b0,'neck',turned(ZZ,.06*math.sin(t))@turned(XX,.03*math.sin(t)+.10)); Q.append(bend(a,r,'head',turned(ZZ,.10*math.sin(t*2))))
    for i in range(24): t=i/24*2*pi; r=bend(a,b0,'neck',turned(ZZ,.16*math.sin(t))@turned(XX,-.14+.05*math.sin(t))); r=bend(a,r,'head',turned(ZZ,-.14*math.sin(t))@turned(XX,.12)); r=bend(a,r,'tail',turned(YY,.10*(1 if i%2 else -1))); A.append(bend(a,r,'rattle',turned(YY,.38*(1 if i%2 else -1))@turned(XX,.2*(1 if i//2%2 else -1))))
    for i,(k,) in enumerate(smoothkeys([(0,(0,)),(.22,(1,)),(.34,(1,)),(1,(0,))],20)): r=bend(a,b0,'neck',turned(XX,.50*k)); r=bend(a,r,'neck2',turned(XX,-.2*k)); r=[(v+Vector((0,-.16*k,0))*(1 if b[0] in('neck2','head') else .55 if b[0]=='neck' else 0),q) for b,(v,q) in zip(a.bones,r)]; E.append(bend(a,r,'head',turned(XX,-.5*math.sin(k*pi))))
    clips(a,{'rest':(Q,5.,True),'rattle':(A,.8,True),'strike':(E,.5,False)}); show(a,'Rattler',[68,120,0,30,('rattle',3),('strike',5),('strike',5,120)],px=300)
def Butterfly():
    a=bring('80f8d9a6',0,rest=True); size(a,long=1,middle=.5); own(a,512); names=[g.name for g in a.o.vertex_groups]; side=np.zeros(len(a.o.data.vertices))
    for v in a.o.data.vertices:
        w={1:0,-1:0,0:0}
        for e in v.groups: n=names[e.group]; w[(1 if n[0]=='l' else -1) if 'wings' in n else 0]+=e.weight
        side[v.index]=max(w,key=w.get)
    p=verts(a.o.data).copy(); X=(a.G@a.restB['l_frnt_wings01_jnt.97_97']).translation; whole=a.o; out={}; span=abs(p[side!=0][:,0]).max(); ang=float(np.median(np.arctan2(p[side==1][:,2]-X[2],p[side==1][:,0]))); say('wings stand at',math.degrees(ang)); far=(np.hypot(p[side==1][:,0],p[side==1][:,2]-X[2])).max(); k=.085/far
    for s,n in ((0,'Butterfly'),(1,'ButterflyL'),(-1,'ButterflyR')):
        a.o=whole.copy(); a.o.data=whole.data.copy(); bpy.context.scene.collection.objects.link(a.o); keep(a,lambda q:side==s)
        def f(q):
            q=q-np.array([0,X[1]+.12,X[2]])
            if s: c,z=math.cos(-ang*s),math.sin(-ang*s); q=np.stack([q[:,0]*c-q[:,2]*z,q[:,1],(q[:,0]*z+q[:,2]*c)*.25],1)
            return q*k
        move(a,f); still(a,(520,260,90) if s==0 else (170,90,40)); write(a,n)
        if s==0: show_=a.levels
    o=a.pic; l=lum(o); picture('Butterfly1',o); org=smooth(.10,.3,o[...,0]-o[...,2])
    for i,c in enumerate(((.90,.80,.30),(.30,.48,.72),(.86,.84,.76)),2): picture(f'Butterfly{i}',dye(o*np.array([1,1,1]),org,c,.35,mean=float(np.median(l[org>.5])))*(.0+1)+0)
    g=np.clip(l*.5+.18,0,.6)[...,None]; picture('Moth',g*np.array([1,.90,.76])); a.clips={}; a.levels=show_; show(a,'Butterfly1',[60,120]); a.levels=None
def Darner():
    a=bring('3cbbe917',180,without=('Object_8',)); size(a,long=.10,middle=.35); a.G=Matrix.Identity(4); move(a,lambda p:p-[0,0,float(np.median(p[:,2]))]); rebake(a,1400,256,.0012,3e-3); picture('Darner1',np.clip(a.pic*1.5,0,1)); picture('Darner2',np.clip(a.pic[...,[2,0,1]]*1.6+.02,0,1)); still(a,(1200,)); write(a,'Darner'); a.clips={}; show(a,'Darner1',[60,120]); show(a,'Darner2',[60])
def cat(uid,name,wide_,tint):
    """Asleep on the blanket it was scanned on, whose edges are brought down to the floor."""
    a=bring(uid,0); size(a,tall=1); p=verts(a.o.data); k=wide_/float(max(np.ptp(p[:,0]),np.ptp(p[:,1]))); a.o.data.transform(Matrix.Scale(k,4)); p=verts(a.o.data); lo,hi=p.min(0),p.max(0); mid=(lo+hi)/2
    def f(p): e=np.minimum(np.minimum(p[:,0]-lo[0],hi[0]-p[:,0]),np.minimum(p[:,1]-lo[1],hi[1]-p[:,1])); t=smooth(.0,.022,e); p[:,2]=(p[:,2]-lo[2]+.004)*t; return p-[mid[0],mid[1],0]
    move(a,f); rebake(a,4600,512,.008,1e-3); a.pic=np.clip(tint(a.pic),0,1); picture(name,a.pic); still(a,(4400,1500,400)); write(a,name); a.clips={}; show(a,name,[0,68,150,240],px=300)
    with open(f'{OUT}/{name}.bytes','wb') as f: # laid down like the furniture
        f.write(b'DCM1'+struct.pack('<i',len(a.levels)))
        for P,N,U,W,T in a.levels: d=np.zeros(len(P),dtype=[('p','<f4',3),('n','i1',4),('c','u1',4),('u','<f4',2)]); d['p']=P[:,[0,2,1]]; d['n'][:,:3]=np.round(N[:,[0,2,1]]*127); d['c']=255; d['u']=U; f.write(struct.pack('<ii',len(P),1)+d.tobytes()+struct.pack('<i',len(T))+T[:,[0,2,1]].astype('<u2').tobytes())
def Cat1(): cat('ae07a741','Cat1',.52,lambda a:a*1.25)
def Cat2():
    def tint(a): k=smooth(.99,1.06,a[...,0]/np.maximum(a[...,2],.02))[...,None]; return a*1.35*(1-k)+lum(a)[...,None]**.85*np.array([1.9,1.25,.72])*k
    cat('188c5a60','Cat2',.54,tint)
for n in ARG[3:]: globals()[n]()
