# blender -b --factory-startup -P plant.py -- scratch out family...   Grass, flowers and crops, straight into game files.
# One picture for a family: its own textures on the left, photographs of every plant (front, side, above) on the right for the far versions.
import sys; sys.path.insert(0,__file__.replace('\\','/').rsplit('/',1)[0]); from kit import *
a=sys.argv[sys.argv.index('--')+1:]; S,out=a[0],a[1]; rng=np.random.default_rng(5)
class Soup:
    """Loose triangles: places, picture places, which picture, and a number for each separate piece."""
    def __init__(s,p,uv,im,r): s.p,s.uv,s.im,s.r=np.asarray(p,float).reshape(-1,3,3),np.asarray(uv,float).reshape(-1,3,2),np.asarray(im,int).ravel(),np.asarray(r,float).ravel()
    def pick(s,m): return Soup(s.p[m],s.uv[m],s.im[m],s.r[m])
    def move(s,at=(0,0,0),turn=0,size=1,tilt=0):
        c,n=math.cos(turn),math.sin(turn); T=np.array([[1,0,0],[0,math.cos(tilt),-math.sin(tilt)],[0,math.sin(tilt),math.cos(tilt)]]); R=np.array([[c,-n,0],[n,c,0],[0,0,1]]); return Soup((s.p*size)@(R@T).T+np.array(at),s.uv,s.im,s.r)
def join(*s): return Soup(*[np.concatenate([getattr(x,k) for x in s]) for k in ('p','uv','im','r')])
def pixels(path,size=0):
    im=bpy.data.images.load(path,check_existing=False); im.colorspace_settings.name='Non-Color'
    if size and im.size[0]!=size: im.scale(size,size)
    w,h=im.size; x=np.empty(w*h*4,np.float32); im.pixels.foreach_get(x); return x.reshape(h,w,4).copy()
def load(f,names=None,images=None,upright=True):
    """Reads a model as soup. Images says which picture number each material uses."""
    fresh(); bpy.ops.import_scene.gltf(filepath=f); r={}
    for o in [o for o in bpy.data.objects if o.type=='MESH' and (names is None or any(o.name.startswith(n) for n in names))]:
        g=grab(o); k=np.round(g.p*20000).astype(int); _,inv=np.unique(k,axis=0,return_inverse=True); keep=g.t.copy(); g.t=inv.reshape(-1)[g.t]; lab,n=parts(g,np.arange(len(g.t))); g.t=keep
        num=np.array([(images or {}).get(m.name,0) for m in g.mats]); r[o.name]=Soup(g.p[g.t],g.uv[g.l],num[g.m],np.random.default_rng(3).random(n)[lab]); r[o.name].lab=lab
    return r
def stand(s,frac=.06):
    lo=s.p[...,2].min(); h=np.ptp(s.p[...,2]); foot=s.p.reshape(-1,3); foot=foot[foot[:,2]<lo+h*frac]; c=np.median(foot,0); return s.move((-c[0],-c[1],-lo))
def blade(root,way,length,width,bend,uv,im,seg=5,fold=.25,tip=.12,rise=1.3,twist=0,n=1):
    """A sword leaf: starts out along the rise, arches over, folded down the middle. Uv is (u0,v0,u1,v1) from root to tip."""
    d=np.array([math.cos(way),math.sin(way),0]); sd=np.array([-d[1],d[0],0]); up=np.array([0,0,1.]); P=[];p=np.array(root,float); ang=rise
    for i in range(seg+1):
        t=i/seg; w=width*(1-t)**.6*(.75+.5*min(1,t*4)) if i<seg else width*tip; side=sd*math.cos(twist*t)+up*math.sin(twist*t); lift=(-d*math.sin(ang)+up*math.cos(ang))*fold*w; P.append((p-side*w/2+lift,p.copy(),p+side*w/2+lift)); p=p+(d*math.cos(ang)+up*math.sin(ang))*length/seg; ang-=bend/seg
    T=[];U=[]; u0,v0,u1,v1=uv; um=(u0+u1)/2
    for i in range(seg):
        va=v0+(v1-v0)*i/seg; vb=v0+(v1-v0)*(i+1)/seg
        for (j,ua,ub) in ((0,u0,um),(1,um,u1)):
            q=[P[i][j],P[i][j+1],P[i+1][j+1],P[i+1][j]]; c=[(ua,va),(ub,va),(ub,vb),(ua,vb)]
            for t in ((0,1,2),(0,2,3)): T.append([q[k] for k in t]); U.append([c[k] for k in t])
    return Soup(T,U,[im]*len(T),[rng.random()]*len(T))
def tube(pts,rad,uv,im,sides=5):
    """A stem or a pod along points; uv is the patch of picture it wears."""
    pts=np.array(pts,float); R=[]; 
    for i,p in enumerate(pts):
        d=pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]; d/=np.linalg.norm(d)+1e-9; x=np.cross(d,[0,1,0.01]); x/=np.linalg.norm(x)+1e-9; y=np.cross(d,x); r=rad[i] if hasattr(rad,'__len__') else rad; R.append([p+(x*math.cos(q*2*math.pi/sides)+y*math.sin(q*2*math.pi/sides))*r for q in range(sides)])
    T=[];U=[]; u0,v0,u1,v1=uv; n=len(pts)-1
    for i in range(n):
        for q in range(sides):
            r=(q+1)%sides; A=[R[i][q],R[i][r],R[i+1][r],R[i+1][q]]; f=lambda k:u0+(u1-u0)*abs(1-2*k/sides); c=[(f(q),v0+(v1-v0)*i/n),(f(q+1),v0+(v1-v0)*i/n),(f(q+1),v0+(v1-v0)*(i+1)/n),(f(q),v0+(v1-v0)*(i+1)/n)]
            for t in ((0,1,2),(0,2,3)): T.append([A[k] for k in t]); U.append([c[k] for k in t])
    return Soup(T,U,[im]*len(T),[rng.random()]*len(T))
def leaf(at,way,size,uv,im,tilt,wide=1.,droop=.35,roll=0):
    """One flat leaf from its stalk, cupped and drooping. Uv: root, tip and half-width across, all in the picture."""
    root,tip,half=[np.array(x,float) for x in uv]; d=np.array([math.cos(way),math.sin(way),0]); sd=np.array([-d[1],d[0],0]); up=np.array([0,0,1.]); sd=sd*math.cos(roll)+up*math.sin(roll); rows=4; P=[];U=[]
    for i in range(rows+1):
        t=i/rows; ang=tilt-droop*t; c=np.array(at)+(d*math.cos(ang)+up*math.sin(ang))*size*t
        for j in (-1,0,1): P.append(c+sd*j*size*wide*.5+up*abs(j)*size*.10); U.append(root+(tip-root)*t+half*j)
    T=[];V=[]
    for i in range(rows):
        for j in range(2):
            k=i*3+j; 
            for t in ((k,k+1,k+4),(k,k+4,k+3)): T.append([P[x] for x in t]); V.append([U[x] for x in t])
    return Soup(T,V,[im]*len(T),[rng.random()]*len(T))

def save_low(name,lv):
    with open(f'{out}/{name}.bytes','wb') as f:
        f.write(b'DCM1'+struct.pack('<i',len(lv)))
        for P,N,U,C,T in lv:
            assert len(P)<65536; f.write(struct.pack('<ii',len(P),2)); d=np.zeros(len(P),np.dtype([('p','<f4',3),('n','i1',4),('c','u1',4),('u','<f4',2)])); d['p']=P[:,[0,2,1]]; d['n'][:,:3]=np.round(N[:,[0,2,1]]*127); d['c']=np.clip(np.round(C*255),0,255); d['u']=U; f.write(d.tobytes()); f.write(struct.pack('<i',0)); f.write(struct.pack('<i',len(T))); f.write(T[:,[0,2,1]].astype('<u2').tobytes())
FACT=[]
def family(name,plants,textures,px=1024,budget=(2400,600),puff=.75,key=None,flatten=False,dark=.6):
    """Plants: kit name -> soup in metres, feet at nought. Textures: arrays with their cut-out in the last channel."""
    n=len(textures); half=px//2 if n>1 else px; left=np.zeros((px,px,4),np.float32)
    def spot(i): return ((i%2)*.5,(i//2)*.5,.5) if n>1 else (0,0,1)
    for i,t in enumerate(textures):
        x,y,k=spot(i); r=t if t.shape[0]==half else shrink(t,half); left[int(y*px):int(y*px)+half,int(x*px):int(x*px)+half]=r
    fresh(); bpy.context.scene.render.film_transparent=True
    img=bpy.data.images.new('left',px,px,alpha=True); img.colorspace_settings.name='sRGB'; img.alpha_mode='CHANNEL_PACKED'; img.pixels.foreach_set(left.ravel()); img.filepath_raw=f'{S}/low/{name}_left.png'; img.file_format='PNG'; img.save()
    for s in plants.values():
        for i in range(n):
            m=s.im==i; u=s.uv[m]
            if len(u): c=np.floor(u.mean(1,keepdims=True)+1e-6) if (u.min()<-.02 or u.max()>1.02) else 0; x,y,k=spot(i); s.uv[m]=np.clip(u-c,.002,.998)*k+[x,y]
    def mesh(s,nm):
        m=bpy.data.meshes.new(nm); q=s.p.reshape(-1,3); m.from_pydata(q.tolist(),[],np.arange(len(q)).reshape(-1,3).tolist()); u=m.uv_layers.new(name='uv'); u.data.foreach_set('uv',s.uv.astype(np.float32).ravel()); m.polygons.foreach_set('use_smooth',np.ones(len(s.p),bool)); o=bpy.data.objects.new(nm,m); bpy.context.scene.collection.objects.link(o); weld(o,2e-5); return o
    cells=len(plants)*3; g=2
    while g*g<cells: g+=1
    if g==3: g=4
    mat=photo(img); cards={}
    for q,(nm,s) in enumerate(plants.items()):
        p=s.p.reshape(-1,3); lo,hi=p.min(0),p.max(0); mid=(lo+hi)/2; size=(hi-lo).max()*1.06
        for v,ax in enumerate(([0,2,1],[1,2,0],[0,1,2])):
            sg=np.array([1,1,-1.]) if v==0 else np.ones(3); i=q*3+v; cx,cy=i%g-(g-1)/2,(g-1)/2-i//g; z=Soup((s.p-mid)[...,ax]*sg/size+np.array([cx,cy,0]),s.uv,s.im,s.r); o=mesh(z,'shot'); o.data.materials.append(mat)
            hw,hh=(hi-lo)[ax[0]]/2,(hi-lo)[ax[1]]/2; pad=.008*size; hw+=pad; hh+=pad; cards[nm,v]=(mid,ax,sg,hw,hh,(cx+g/2)/g,(cy+g/2)/g,1/size/g)
    shoot(f'{S}/low/{name}_shot.png',px,px,g,32); shot=pixels(f'{S}/low/{name}_shot.png')
    both=np.concatenate([left,shot],1); im=bpy.data.images.new('both',px*2,px,alpha=True); im.colorspace_settings.name='Non-Color'; im.alpha_mode='CHANNEL_PACKED'; im.pixels.foreach_set(both.ravel()); im.filepath_raw=f'{out}/{name}_leaf.png'; im.file_format='PNG'; im.save(); bpy.data.images.remove(im); bleed(f'{out}/{name}_leaf.png')
    sh=shot[shot[...,3]>.6][:,:3]; lin=np.where(sh<=.04045,sh/12.92,((sh+.055)/1.055)**2.4); FACT.append(f'{name} bright {float((lin@[.3,.59,.11]).mean()):.3f}')
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for nm,s in plants.items():
        p=s.p.reshape(-1,3); H=p[:,2].max(); W=np.percentile(np.linalg.norm(p[:,:2],axis=1),96); lv=[]
        for count in budget:
            o=mesh(s,nm); thin(o,count); P,N,U,T,_=corner(o); bpy.data.objects.remove(o); from mathutils.kdtree import KDTree
            c=s.p.mean(1); kd=KDTree(len(c)); [kd.insert(x,i) for i,x in enumerate(c)]; kd.balance(); R=np.array([s.r[kd.find(x)[1]] for x in P]); out_=np.concatenate([P[:,:2]/max(W,.01)*.5,np.zeros((len(P),1))],1); N=N*(1-puff)+puff*(np.array([0,0,1.])+out_*(0 if flatten else 1)); N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9
            h=np.clip(P[:,2]/H,0,1); C=np.stack([dark+(1-dark)*h**.7,h,h**1.5,R],1); lv.append((P,N,U*np.array([.5,1]),C,T))
        P=[];N=[];U=[];T=[]
        def card(q,uv): k=len(P); P.extend(q); U.extend(uv); T.extend([(k,k+1,k+2),(k,k+2,k+3)])
        flat=H<W*.9; plate=H<W*.3
        for v,turns in ((0,(0,.785)),(1,(0,.785)),(2,(0,))):
            mid,ax,sg,hw,hh,cx,cy,k=cards[nm,v]
            if v==2 and not flat or v<2 and plate: continue
            for tn in turns:
                q=[];uv=[]
                for x,y in ((-1,-1),(1,-1),(1,1),(-1,1)):
                    w=np.zeros(3); w[ax[0]]=x*hw; w[ax[1]]=y*hh; w=w+mid; 
                    if v==2: w[2]=H*(.8 if plate else .45)
                    c_,s_=math.cos(tn),math.sin(tn); q.append((w[0]*c_-w[1]*s_,w[0]*s_+w[1]*c_,max(w[2],-.01))); uv.append((.5+.5*(cx+x*hw*k),cy+y*hh*k))
                card(q,uv)
        P=np.array(P);U=np.array(U);T=np.array(T); h=np.clip(P[:,2]/H,0,1); N=np.tile([0,0,1.],(len(P),1))+np.concatenate([P[:,:2]/max(W,.01)*.35,np.zeros((len(P),1))],1); N/=np.linalg.norm(N,axis=1,keepdims=True); C=np.stack([dark+(1-dark)*h**.7,h,h**1.5,np.full(len(P),.5)],1); lv.append((P,N,U,C,T)); save_low(nm,lv); FACT.append(f'{nm} tall {H:.3f} wide {W:.3f} faces {[len(x[4]) for x in lv]}')
def shrink(t,to):
    while t.shape[0]>to:
        w=t[...,3:]+1e-4; c=t[...,:3]*w; f=lambda x:(x[::2,::2]+x[1::2,::2]+x[::2,1::2]+x[1::2,1::2]); k=f(w); t=np.concatenate([f(c)/k,k/4],-1)
    if t.shape[0]<to: t=np.repeat(np.repeat(t,to//t.shape[0],0),to//t.shape[1],1)
    return t
def photo(img):
    m=bpy.data.materials.new('photo'); m.use_nodes=True; n=m.node_tree.nodes; l=m.node_tree.links; n.clear(); o=n.new('ShaderNodeOutputMaterial'); em=n.new('ShaderNodeEmission'); t=n.new('ShaderNodeTexImage'); t.image=img; ao=n.new('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value=.1; r=n.new('ShaderNodeMapRange'); r.inputs[3].default_value=.55; l.new(ao.outputs['AO'],r.inputs[0]); x=n.new('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type='MULTIPLY'; x.inputs[0].default_value=1; l.new(t.outputs[0],x.inputs[6]); l.new(r.outputs[0],x.inputs[7]); l.new(x.outputs[2],em.inputs[0]); tr=n.new('ShaderNodeBsdfTransparent'); mi=n.new('ShaderNodeMixShader'); l.new(t.outputs[1],mi.inputs[0]); l.new(tr.outputs[0],mi.inputs[1]); l.new(em.outputs[0],mi.inputs[2]); l.new(mi.outputs[0],o.inputs[0]); return m
def scan(n,cut=True):
    t=pixels(f'{S}/scan/{n}/textures/{n}_diff_1k.jpg'); t[...,3]=pixels(f'{S}/scan/{n}/alpha.png',1024)[...,0] if cut else 1; return t
def packed(n,num=0):
    """A picture from inside a downloaded model that was just loaded."""
    im=[i for i in bpy.data.images if i.name==f'Image_{num}'][0]; im.colorspace_settings.name='Non-Color'; w,h=im.size; x=np.empty(w*h*4,np.float32); im.pixels.foreach_get(x); return x.reshape(h,w,4).copy()
G=lambda n:f'{S}/scan/{n}/{n}.gltf'
def tuft(n,names,keys): r=load(G(n),names); return {k:stand(next(v for o,v in r.items() if o.startswith(x))) for k,x in zip(keys,names)}

def Grass():
    r=tuft('grass_medium_02',['grass_medium_02_'+k for k in 'abcde'],'abcde'); a,b,c,d,e=[r[k] for k in 'abcde']
    family('Grass',{'Grass1':join(b,c.move((.05,.03,0),2,.8)),'Grass2':join(c,c.move((-.05,.04,0),2.2,.85),b.move((.05,-.04,0),4,.9)),'Grass3':join(d,c.move((.07,.05,0),1.4,.9),a.move((-.07,.04,0),3)),'Grass4':join(e,d.move((.07,-.05,0),2.5,1.05),e.move((-.08,.03,0),4,.72))},[scan('grass_medium_02')],budget=(4200,1100))
def Turf(): family('Turf',tuft('grass_medium_01',['grass_medium_01_large_a','grass_medium_01_large_b','grass_medium_01_mid_a'],['Turf1','Turf2','Turf3']),[scan('grass_medium_01')],budget=(3000,1300))
def Gazania(): family('Gazania',tuft('flower_gazania',['flower_gazania_h','flower_gazania_f'],['Gazania1','Gazania2']),[scan('flower_gazania')],budget=(2600,700),puff=.5)
def Ursinia(): family('Ursinia',tuft('flower_ursinia',['flower_ursinia_a','flower_ursinia_b'],['Ursinia1','Ursinia2']),[scan('flower_ursinia')],budget=(3200,900),puff=.5)
def Posy():
    r=tuft('periwinkle_plant',['periwinkle_plant_0%d'%i for i in range(1,7)],range(1,7)); t=scan('periwinkle_plant'); c=t[...,:3]; y=((c[...,2]<.45)&(c[...,1]>.50)&(c[...,0]>c[...,1]*.98))[...,None]; t[...,:3]=np.where(y,c*np.array([.50,.72,.80]),c)
    def sunk(s,by): s=s.move((0,0,-by)); return s.pick(s.p[...,2].max(1)>0)
    family('Posy',{'Posy1':join(*[sunk(r[k].move((x,y_,0),q),d) for k,x,y_,q,d in ((1,-.03,0,0,.17),(2,.05,.04,2,.2),(3,-.05,.07,4,.1),(4,.04,-.07,1,.10),(5,.09,-.01,3,.05),(5,-.10,-.05,5,.06),(6,0,.11,2,.02))]),'Posy2':join(*[sunk(r[k].move((x,y_,0),q),d) for k,x,y_,q,d in ((3,0,0,0,.12),(4,.06,.03,2,.1),(5,-.06,.03,4,.06),(6,.01,-.07,1,.03),(6,-.03,.08,3,.03))])},[t],budget=(5000,1500),puff=.5)
def Weed(): family('Weed',tuft('weed_plant_02',['weed_plant_02_a','weed_plant_02_b'],['Weed1','Weed2']),[scan('weed_plant_02')],px=512,budget=(2000,500),puff=.5)
def Reed():
    r=load(f'{S}/obja/c506300.glb',None,{'m_plant_cattail':0,'m_plant_cattail_top':1}); t=[packed('',0),packed('',1)]; s=stand(join(*r.values()))
    for x in t: x[...,3]=1
    family('Reed',{'Reed1':join(s,s.move((.13,.10,0),2.1,.82),s.move((-.12,.09,0),4.0,.9),s.move((.02,-.15,0),5.2,.7)),'Reed2':join(s.move((0,0,0),1),s.move((.15,-.05,0),3.3,.74))},t,px=512,budget=(3600,1900),puff=.55)
def Corn():
    r=load(f'{S}/obja/10187bc.glb'); t=packed('',0); t[...,3]=1; ks=list(r.values()); A=[]
    for s in ks:
        for i in range(s.lab.max()+1): A.append(s.pick(s.lab==i))
    lo=lambda s:s.p[...,2].min(); hi=lambda s:s.p[...,2].max(); cob=lambda s:s.uv[...,0].min()>.25; stalk=[s for s in A if np.ptp(s.p[...,2])>1.5][0]; leaves=[s for s in A if not cob(s) and s is not stalk]; cobs=[s for s in A if cob(s) and lo(s)<1.9]; ax=stalk.p.reshape(-1,3); ax=ax[ax[:,2]>1.9].mean(0)
    # The black round the photographed leaf is not leaf.
    dark_=t[...,:3].max(-1); t[...,3]=np.where((dark_<.26)&(np.arange(t.shape[1])[None]<t.shape[1]*.28),0,1)
    k=t[...,:3].mean(-1,keepdims=True); t[...,:3]=np.where(np.arange(t.shape[1])[None,:,None]<t.shape[1]*.28,(t[...,:3]*.72+k*.28)*np.array([.86,.92,1.0]),t[...,:3]*np.array([.95,.93,.9])); t[:,int(t.shape[1]*.8):]=np.array([.66,.56,.33,1]); straw=(.86,.3,.94,.7); tassel=join(*[tube([ax+[0,0,.0],ax+[0,0,.22],ax+[math.cos(i*2.4)*(.04+.012*i),math.sin(i*2.4)*(.04+.012*i),.52-.02*i],ax+[math.cos(i*2.4)*(.09+.02*i),math.sin(i*2.4)*(.09+.02*i),.60-.05*i]],[.010,.008,.011,.004],straw,0,3) for i in range(9)])
    cut=lambda z:[s for s in leaves if lo(s)>=z]
    young=join(*cut(1.9)).move((-ax[0],-ax[1],-1.93)); ax2=stalk.p.reshape(-1,3); ax2=ax2[(ax2[:,2]>.7)&(ax2[:,2]<1.2)] if ((ax2[:,2]>.7)&(ax2[:,2]<1.2)).any() else ax2; base=np.array([0,0,0.]); st=stalk.pick(np.ones(len(stalk.p),bool)); 
    mid=join(*cut(.84),st).move((0,0,-.84)); mid.p[...,2]=np.maximum(mid.p[...,2],-.02)
    full=join(stalk,*leaves,tassel); family('Corn',{'Corn1':young,'Corn2':stand(mid,.1),'Corn3':stand(full,.03),'Corn4':stand(join(full,*cobs),.03)},[t],budget=(2900,900),puff=.45)
def twig(at,way,size,uvs,im,out_=.16):
    """Three leaflets on a stalk, as a bean carries them."""
    d=np.array([math.cos(way),math.sin(way),0]); k=np.array(at)+d*size*out_*2.2+np.array([0,0,size*.55]); s=[tube([at,(np.array(at)+k)/2+[0,0,size*.12],k],.0035,STEM,0,3)]
    for turn,sz in ((0,1.),(1.75,.86),(-1.75,.86)): s.append(leaf(k,way+turn,size*sz*1.15,uvs[int(rng.integers(len(uvs)))],0,.25-rng.random()*.35,.86,.55,(rng.random()-.5)*.5))
    return join(*s)
STEM=(.0,.0,.0,.0)
def Bean():
    global STEM; t=scan('periwinkle_plant'); 
    # A bean leaf is a softer, lighter green than this one, and its pods are cream splashed with red.
    c=t[...,:3]; g=(c[...,1:2]>c[...,0:1])*1.; c[:]=c*(1-g)+g*np.clip(c*np.array([1.12,1.08,1.35])+.02,0,1); t[...,:3]=c
    pod=np.zeros((512,512,4),np.float32); pod[...,3]=1; pod[...,:3]=np.array([.66,.68,.38]); q=np.random.default_rng(2)
    for _ in range(300): x,y=q.random(2)*512; lx,ly=q.random()*5+2,q.random()*32+8; yy,xx=np.ogrid[:512,:512]; m=((xx-x)/lx)**2+((yy-y)/ly)**2<1; pod[m,:3]=np.array([.62,.16,.20])*(.8+.4*q.random())
    pod[:,:128,:3]=np.array([.34,.46,.19]); STEM=(.05,.1,.2,.9)
    L=[]; 
    for (r0,r1,w) in (((.338,.033),(.594,.193),.128),((.614,.030),(.880,.200),.122)): 
        d=np.array(r1)-np.array(r0); n=np.array([-d[1],d[0]]); n/=np.linalg.norm(n); L.append((r0,r1,n*w*.5))
    globals()['LEAFIM']=0
    def bush(count,tall,size,pods):
        s=[]
        for i in range(count):
            w=i*2.4+rng.random(); h=tall*(.15+.85*(i/max(1,count-1))); r=.05*(1-h/tall*.5); f=i/max(1,count-1); s.append(twig((math.cos(w)*r,math.sin(w)*r,h*.60),w,size*(.8+.35*rng.random()),L,0,(.75-.6*f)*(.8+.4*rng.random()) if count>4 else .4))
        for i in range(3 if count>4 else 1): w=i*2.1; s.append(tube([(0,0,0),(math.cos(w)*.02,math.sin(w)*.02,tall*.35),(math.cos(w)*.05,math.sin(w)*.05,tall*.62)],[.006,.005,.003],STEM,1,4))
        for i in range(pods): w=i*2.4+.6; r=.13+.07*rng.random(); z=tall*(.42+.28*rng.random()); x,y=math.cos(w)*r,math.sin(w)*r; s.append(tube([(x*.7,y*.7,z),(x,y,z-.02),(x*1.12,y*1.12,z-.09),(x*1.1,y*1.1,z-.16),(x*1.02,y*1.02,z-.19)],[.003,.008,.011,.009,.002],(.3,.0,1,1),1,5))
        return join(*s)
    def fix(s): 
        m=(s.uv[...,0]<=.2001).all(1)&(s.uv[...,1]>=.0999).all(1)&(s.im==0)&(s.p.shape[0]>0); s.im[m&(np.abs(s.uv[...,0]-.05).min(1)<.151)]=1; return s
    p={'Bean1':fix(bush(3,.13,.095,0)),'Bean2':fix(bush(15,.36,.135,0)),'Bean3':fix(bush(26,.52,.150,0)),'Bean4':fix(bush(24,.52,.145,16))}
    family('Bean',p,[t,pod],budget=(2600,800),puff=.5,dark=.45)
def Hay():
    r=load(f'{S}/obja/ddff74a.glb',['Oats_01','Oats_05']); t0=packed('',0); t0[...,3]=1; hd=list(r.values()); fresh(); im=bpy.data.images.new('w',t0.shape[1],t0.shape[0]); im.colorspace_settings.name='sRGB'; im.pixels.foreach_set(t0.ravel()); im.pack(); mt=photo(im); mt.node_tree.nodes['Ambient Occlusion'].inputs['Distance'].default_value=.05
    for i,(s,ax) in enumerate(((hd[0],[0,2,1]),(hd[0],[1,2,0]),(hd[1],[0,2,1]),(hd[1],[1,2,0]))):
        p=s.p.reshape(-1,3); lo,hi=p.min(0),p.max(0); q=(p-(lo+hi)/2)[:,ax]/(hi-lo)[2]; q[:,1]*=.97; q[:,0]*=.97; q+=np.array([i*.5-.75,0,0]); m=bpy.data.meshes.new('h'); m.from_pydata(q.tolist(),[],np.arange(len(q)).reshape(-1,3).tolist()); u=m.uv_layers.new(name='uv'); u.data.foreach_set('uv',s.uv.astype(np.float32).ravel()); m.materials.append(mt); o=bpy.data.objects.new('h',m); bpy.context.scene.collection.objects.link(o)
    shoot(f'{S}/low/heads.png',1024,512,2,32); h=pixels(f'{S}/low/heads.png'); heads=np.zeros((1024,1024,4),np.float32); heads[:512]=h; heads[512:]=h; g=scan('grass_medium_02'); wl=(hd[0].p[...,0].max()-hd[0].p[...,0].min())/np.ptp(hd[0].p[...,2])
    def ear(at,way,lean,size,k):
        d=np.array([math.cos(way)*math.sin(lean),math.sin(way)*math.sin(lean),math.cos(lean)]); T=[];U=[]
        for j in range(2):
            sd=np.array([-math.sin(way+j*1.571),math.cos(way+j*1.571),0]); c=[at-sd*size*.25,at+sd*size*.25,at+sd*size*.25+d*size,at-sd*size*.25+d*size]; x=(k*2+j)*.25; uv=[(x,0),(x+.25,0),(x+.25,.5),(x,.5)]
            for t in ((0,1,2),(0,2,3)): T.append([c[q] for q in t]); U.append([uv[q] for q in t])
        return Soup(T,U,[1]*4,[rng.random()]*4)
    def sheaf(n,seed):
        s=[]
        for i in range(n):
            w=i*2.4+seed; r=.15*math.sqrt((i+.5)/n); x,y=math.cos(w)*r,math.sin(w)*r; H=.62+.20*rng.random(); lean=.05+.20*rng.random(); top=np.array([x+math.cos(w)*H*math.sin(lean),y+math.sin(w)*H*math.sin(lean),H]); s.append(tube([(x,y,0),((x+top[0])/2,(y+top[1])/2,H*.52),top],[.0035,.003,.0025],(.815,.40,.845,.73),0,3)); s.append(ear(top-[0,0,.015],w,lean*2.2,.17+.05*rng.random(),i%2))
            if i%2==0: s.append(blade((x,y,H*(.15+.4*rng.random())),w+rng.random(),.26,.012,1.9,(.812,.40,.846,.73),0,4,.1,.1,1.2))
        return join(*s)
    family('Hay',{'Hay1':sheaf(26,0),'Hay2':sheaf(20,1.3)},[g,heads],budget=(2400,900),puff=.6)
def Yucca():
    g=scan('grass_medium_02'); c=g[...,:3]; gl=c.mean(-1,keepdims=True); g[...,:3]=np.clip(c*.45+gl*np.array([.62,.72,.60])+.05,0,1); cream=np.ones((512,512,4),np.float32); cream[...,:3]=np.array([.93,.88,.74])*(.9+.1*np.random.default_rng(1).random((512,512,1))); cream[:,:200,:3]=np.array([.52,.50,.30])
    def rosette(n,L,seed):
        s=[]
        for i in range(n): f=i/n; w=i*2.39996+seed; ln=L*(.72+.4*rng.random()); s.append(blade((math.cos(w)*.03,math.sin(w)*.03,.02+.10*f),w,ln,.034*(.8+.4*rng.random()),.25+.35*(1-f)*rng.random(),(.925,.10,.985,.86),0,4,.35,.03,.10+1.35*f**.8))
        return s
    def spire(h):
        s=[tube([(0,0,.05),(.01,0,h*.55),(0,.01,h)],[.016,.012,.004],(.05,0,.35,1),1,5)]
        for i in range(46): f=i/46; w=i*2.4; z=h*(.48+.50*f); r=.13*(1-f)**.7+.02; x,y=math.cos(w)*r,math.sin(w)*r; s.append(tube([(x*.35,y*.35,z+.02),(x,y,z+.012),(x*1.08,y*1.08,z-.02),(x*1.1,y*1.1,z-.058)],[.003,.010,.024,.019],(.5,0,.95,1),1,5))
        return s
    family('Yucca',{'Yucca1':join(*rosette(72,.62,0)),'Yucca2':join(*rosette(64,.60,2),*spire(1.62))},[g,cream],budget=(3000,900),puff=.45,dark=.35)
def Lily():
    r=load(f'{S}/obja/695d23d.glb',None); t={}
    for o in bpy.data.objects:
        if o.type=='MESH': im=base_image(o.data.materials[0]); t[o.name]=int(im.name.split('_')[1].split('.')[0])
    tx=[packed('',i) for i in (0,1,2)]
    for x in tx: x[...,3]=1
    for x in (tx[0],tx[2]): c=x[...,:3]; k=np.clip((c[...,0]-c[...,1])*3,0,1)[...,None]; l=c.max(-1,keepdims=True); x[...,:3]=c*(1-k)+k*(l*np.array([.98,.84,.87])*.86+c*.14)
    y,x=np.mgrid[:1024,:1024]/1024.; tx[1][...,:3]*=(np.array([1.25,1.12,.9])*(1+.0*x[...,None])); 
    for k,s in r.items(): s.im[:]=t[k]
    pads=[s for k,s in r.items() if t[k]==1]; fl=[s for k,s in r.items() if t[k]!=1]; pad=pads[0]
    def put(s,ref,w): p=ref.p.reshape(-1,3); c=(p.min(0)+p.max(0))/2; c[2]=p[:,2].min(); return s.move(-c).move((0,0,0),0,w/np.ptp(p[:,0]))
    a_=put(pad,pad,.42); b_=join(a_,*[put(s,pad,.25) for s in fl]); b_=b_.move((0,0,0)); family('Lily',{'Lily1':a_,'Lily2':b_},tx,px=512,budget=(2600,500),puff=.6,flatten=True)
def Prairie():
    """Sixteen photographs for the grass that covers open country, each standing at the bottom of its square."""
    global family; rec={}; was=family; family=lambda name,plants,tex,**k: rec.update({n:(s,tex[0]) for n,s in plants.items()})
    for f in (Grass,Turf,Ursinia,Gazania,Posy): f()
    family=was; want=[('Grass1',0),('Grass1',1),('Grass2',0),('Grass2',1),('Grass3',0),('Grass3',1),('Grass4',0),('Grass4',1),('Turf1',0),('Turf2',0),('Turf3',0),('Turf3',1),('Ursinia1',0),('Gazania1',0),('Posy1',0),('Posy2',0)]
    fresh(); mats={}; rows=[]
    for i,(n,v) in enumerate(want):
        s,tx=rec[n]
        if id(tx) not in mats: im=bpy.data.images.new('t',1024,1024,alpha=True); im.colorspace_settings.name='sRGB'; im.alpha_mode='CHANNEL_PACKED'; im.pixels.foreach_set(tx.ravel()); im.pack(); mats[id(tx)]=photo(im)
        ax,sg=([0,2,1],np.array([1,1,-1.])) if v==0 else ([1,2,0],np.ones(3)); q=(s.p*1)[...,ax]*sg; pts=q.reshape(-1,3); lo,hi=np.percentile(pts,.4,axis=0),pts.max(0); lo[1]=0; k=.96/max(hi[0]-lo[0],hi[1]); q=(q-np.array([(lo[0]+hi[0])/2,0,0]))*k; x,y=i%4-1.5,1.5-i//4; q[...,0]=np.clip(q[...,0],-.49,.49); q[...,1]=np.clip(q[...,1],0,.98); q=q+np.array([x,y-.49,0]); m=bpy.data.meshes.new('p'); q=q.reshape(-1,3); m.from_pydata(q.tolist(),[],np.arange(len(q)).reshape(-1,3).tolist()); u=m.uv_layers.new(name='uv'); u.data.foreach_set('uv',s.uv.astype(np.float32).ravel()); m.materials.append(mats[id(tx)]); o=bpy.data.objects.new('p',m); bpy.context.scene.collection.objects.link(o); rows.append((min(.49,(hi[0]-lo[0])*k/2),min(.98,hi[1]*k)))
    shoot(f'{out}/Prairie_leaf.png',2048,2048,4,24); x=pixels(f'{out}/Prairie_leaf.png'); lin=np.where(x[...,:3]<=.04045,x[...,:3]/12.92,((x[...,:3]+.055)/1.055)**2.4)@np.array([.3,.59,.11])
    for i in range(16): c,r=i%4,3-i//4; a_=x[r*512:r*512+512,c*512:c*512+512,3]>.6; FACT.append('cell (%.3ff,%.3ff,%.3ff)'%(*rows[i],lin[r*512:r*512+512,c*512:c*512+512][a_].mean()))
for f in a[2:]: globals()[f](); 
print('\n'.join('FACT '+f for f in FACT))
