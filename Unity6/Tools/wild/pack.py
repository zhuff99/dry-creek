# Fits every kit file to the game: size, footing and grip; writes models and pictures; prints the C# facts.
import sys; sys.path.insert(0,__file__.replace('\\','/').rsplit('/',1)[0]); from kit import *; import base64
S,out=sys.argv[sys.argv.index('--')+1:]; K=S+'/kit/'; X=S+'/scan/'; DT=np.dtype([('p','<f4',3),('n','i1',4),('u','<f4',2),('c','u1',4)])
def read(n):
    d=open(K+n+'.bytes','rb').read(); L=struct.unpack_from('<i',d,4)[0]; at=8; r=[]
    for _ in range(L):
        v,s=struct.unpack_from('<ii',d,at); at+=8; q=np.frombuffer(d,DT,v,at).copy(); at+=v*28; T=[]
        for j in range(s):
            c=struct.unpack_from('<i',d,at)[0]; at+=4; w=4 if v>65535 else 2; T.append(np.frombuffer(d,'<u%d'%w,c*3,at).reshape(-1,3).copy()); at+=c*3*w
        r.append((q,T))
    return r
def write(n,lv):
    with open(f'{out}/{n}.bytes','wb') as f:
        f.write(b'DCM1'+struct.pack('<i',len(lv)))
        for q,T in lv:
            f.write(struct.pack('<ii',len(q),len(T))); o=np.empty(len(q),np.dtype([('p','<f4',3),('n','i1',4),('c','u1',4),('u','<f4',2)])); [o.__setitem__(k,q[k]) for k in 'pncu']; f.write(o.tobytes())
            for t in T: f.write(struct.pack('<i',len(t))); f.write(t.astype('<u4' if len(q)>65535 else '<u2').tobytes())
facts=[]
trees=['Oak1','Oak2','Oak3','Tall1','Fir1','Fir2','Fir3','Pine1','Pine2','Pine3','Snag1','Snag2','Snag3','Bush1','Bush2','Bush3','Bush4','Bush5','Bush6']
for n in trees+['Cactus1','Pear1','Stump1','Stump2']:
    lv=read(n); q,T=lv[0]; p=q['p']; h=p[:,1].max(); wood=np.unique(np.concatenate([t.ravel() for k,t in enumerate(T) if k!=1 and len(t)] or [T[0].ravel()])); w=p[wood]; low=w[w[:,1]<h*(.05 if n in trees else .1)]; c=np.median(low,0); c[1]=0 if n in trees else p[:,1].min()
    for q,T in lv: q['p']=(q['p']-c)/h
    if n in ('Oak1','Oak2','Snag1'):
        # The scans came with a plate of the sand they stood on.
        for q,T in lv:
            y=q['p'][:,1]; up=q['n'][:,1]/127.
            for j,t in enumerate(T):
                if j!=1 and len(t): flat=(y[t].max(1)<.05)&(up[t].mean(1)>.55); print('FACT plate',n,j,flat.sum(),len(t)); T[j]=t[~flat]
            q['p'][:,1]-=.012
    p=lv[0][0]['p']; top=p[p[:,1].argmax()]; wide=float(np.percentile(np.linalg.norm(p[:,[0,2]],axis=1),97)); trunk=w=(w-c)/h; b=np.linalg.norm(trunk[(trunk[:,1]>.03)&(trunk[:,1]<.1)][:,[0,2]],axis=1); write(n,lv)
    facts.append(f'{n}: top {top[0]:.3f},{top[1]:.3f},{top[2]:.3f} wide {wide:.3f} trunk {np.percentile(b,90) if len(b) else 0:.3f} native {h:.2f}')
G=20; maps=[]
for n in ['Rock%d'%i for i in range(1,9)]+['Log1','Log2']:
    lv=read(n); write(n,lv); q,T=lv[0]; p=q['p']; t=T[0]; g=np.full((G,G),-9.)
    a,b,c=p[t[:,0]],p[t[:,1]],p[t[:,2]]; xs=(np.arange(G)+.5)/G*2-1
    for i in range(len(t)):
        A,B,C=a[i],b[i],c[i]; d=(B[2]-C[2])*(A[0]-C[0])+(C[0]-B[0])*(A[2]-C[2])
        if abs(d)<1e-9: continue
        x0=max(0,int((min(A[0],B[0],C[0])+1)/2*G-.5)); x1=min(G-1,int((max(A[0],B[0],C[0])+1)/2*G+.5)); z0=max(0,int((min(A[2],B[2],C[2])+1)/2*G-.5)); z1=min(G-1,int((max(A[2],B[2],C[2])+1)/2*G+.5))
        for z in range(z0,z1+1):
            for x in range(x0,x1+1):
                u=((B[2]-C[2])*(xs[x]-C[0])+(C[0]-B[0])*(xs[z]-C[2]))/d; v=((C[2]-A[2])*(xs[x]-C[0])+(A[0]-C[0])*(xs[z]-C[2]))/d
                if u>=-.02 and v>=-.02 and u+v<=1.02: g[z,x]=max(g[z,x],u*A[1]+v*B[1]+(1-u-v)*C[1])
    k=np.where(g<-1.5,0,np.clip(np.round((g+1)/2*254)+1,1,255)).astype(np.uint8)
    if n.startswith('Rock'): maps.append(base64.b64encode(k.tobytes()).decode())
    facts.append(f'{n}: covered {(k>0).mean():.2f} mean top {g[g>-1.5].mean():.2f} size {json_size(n) if 0 else ""}')
open(S+'/maps.txt','w').write('\n'.join(maps))
def hold(n,length,back,flip=1):
    """Turns a tool so its handle runs along Z with the head at the far end and the blade hanging down."""
    lv=read(n); q,T=lv[0]; p=q['p'].astype(float); c=p.mean(0); val,vec=np.linalg.eigh(np.cov((p-c).T)); a=vec[:,2]; s=(p-c)@a; lo,hi=s.min(),s.max(); L=hi-lo
    off=(p-c)-np.outer(s,a); end=lambda m:np.linalg.norm(off[m]-off[m].mean(0),axis=1).max(); head=s>hi-L*.2; tail=s<lo+L*.2
    if end(tail)>end(head): a=-a; s=-s; lo,hi=-hi,-lo; head=s>hi-L*.2
    shaft=p[(s>lo+L*.08)&(s<lo+L*.45)] if n!='Hoe' else p[s<lo+L*.06]; o=shaft.mean(0); mids=np.zeros((2,3)) if n=='Hoe' else np.array([p[(s>lo+L*x)&(s<lo+L*(x+.12))].mean(0) for x in (.1,.45)]); d=mids[1]-mids[0]; 
    if n in ('Pick','Axe','Hammer'): a=d/np.linalg.norm(d)
    r=(p-o); hd=r[head]-np.outer(r[head]@a,a); far=(hd[np.linalg.norm(hd,axis=1).argmax()] if n!='Hoe' else hd[np.linalg.norm(hd,axis=1)>np.linalg.norm(hd,axis=1).max()*.7].mean(0))*flip; b=far-a*(far@a); b/=np.linalg.norm(b); M=np.stack([np.cross(-b,-a),-b,-a]); M[0]=np.cross(M[1],M[2])
    k=length/L; new=(r@M.T)*k; new[:,2]+=back-new[:,2].max(); q['p']=new; q['n'][:,:3]=np.round((q['n'][:,:3]/127.@M.T)*127); write(n,[(q,T)]); facts.append(f'{n}: {new.min(0).round(2)} {new.max(0).round(2)} det {np.linalg.det(M):.2f}')
hold('Hoe',1.12,.30); hold('Axe',.96,.25); hold('Pick',1.0,.27); hold('Hammer',.52,.16); hold('Scythe',1.18,.36)
def lay(n,length,M,shift):
    lv=read(n); q,T=lv[0]; p=q['p'].astype(float); p-=(p.min(0)+p.max(0))/2; M=np.array(M,float); p=p@M.T; k=length/(p[:,2].max()-p[:,2].min()); q['p']=p*k+np.array(shift); q['n'][:,:3]=np.round((q['n'][:,:3]/127.@M.T)*127); write(n,[(q,T)]); facts.append(f'{n}: {q["p"].min(0).round(2)} {q["p"].max(0).round(2)} det {np.linalg.det(M):.0f}')
I=np.eye(3); lay('Saw',.80,I,(0,-.02,-.29)); lay('Water',.62,I,(0,-.03,-.14))
def pic(src,dst,size=0,fmt='JPEG',gray=False):
    im=bpy.data.images.load(src,check_existing=False); im.colorspace_settings.name='sRGB'; im.pixels[0]
    if size and max(im.size)>size: im.scale(size,max(1,im.size[1]*size//im.size[0]))
    im.file_format=fmt; im.filepath_raw=f'{out}/{dst}'; bpy.context.scene.render.image_settings.quality=88; im.save(quality=88) if fmt=='JPEG' else im.save(); bpy.data.images.remove(im)
pic(K+'StumpCut_color.png','StumpCut_color.jpg')
P=lambda a,b,d,s=1024:(pic(f'{X}{a}/textures/{b}_diff_1k.jpg',d+'_color.jpg',s),pic(f'{X}{a}/textures/{b}_nor_gl_1k.jpg',d+'_normal.jpg',s))
P('island_tree_01','island_tree_01','OakA'); P('island_tree_01','island_tree_01_branches','OakLimb',512); P('island_tree_02','island_tree_02','OakB'); P('tree_small_02','tree_small_02','OakC'); P('tree_small_02','tree_small_02_branch','OakCLimb',512)
P('jacaranda_tree','jacaranda_tree_trunk','Tall'); P('jacaranda_tree','jacaranda_tree_branches','TallLimb',512); P('fir_sapling_medium','fir_sapling_medium_branches','Fir',512); P('pine_sapling_medium','pine_sapling_medium_bark','Pine',512); P('searsia_lucida','searsia_lucida','Bush',512)
import shutil
for n in ('Oak1','Oak3','Fir1','Pine1','Tall1','Bush1'): shutil.copyfile(K+n+'_leaf.png',out+'/'+n+'_leaf.png')
def arr(path):
    im=bpy.data.images.load(path,check_existing=False); w,h=im.size; a=np.empty(w*h*4,np.float32); im.pixels.foreach_get(a); return a.reshape(h,w,4)
for n in ['Rock%d'%i for i in range(1,9)]+['Log1','Log2','Cactus1','Pear1']:
    c=arr(K+n+'_base.png'); o=arr(K+n+'_ao.png')
    if o.shape==c.shape: seen=o[...,:1]>.02; c[...,:3]*=np.where(seen,.45+.55*np.clip(o[...,:1]*1.15,0,1),1)
    im=bpy.data.images.new(n,c.shape[1],c.shape[0]); c[...,3]=1; im.pixels.foreach_set(c.ravel()); im.file_format='JPEG'; im.filepath_raw=f'{out}/{n}_color.jpg'; im.save(quality=88); shutil.copyfile(K+n+'_normal.png',K+'t.png'); pic(K+n+'_normal.png',n+'_normal.jpg',4096)
for n,s in (('Axe','wooden_axe_02'),('Pick','picke_dirty_01'),('Saw','handsaw_wood'),('Water','watering_can_metal_01'),('Hammer','wooden_hammer_01')): P(s,s,n); pic(f'{X}{s}/textures/{s}_arm_1k.jpg',n+'_mask.jpg',512)
c=arr(K+'Scythe_base.png'); w=c.shape[1]; g=c[:,w*133//256:,:3]; g[:]=g*.22+(g.mean(2,keepdims=True)*.9+.10)*.78; c[...,3]=1; im=bpy.data.images.new('sc',w,c.shape[0]); im.pixels.foreach_set(c.ravel()); im.file_format='JPEG'; im.filepath_raw=out+'/Scythe_color.jpg'; im.save(quality=88); pic(K+'Scythe_normal.png','Scythe_normal.jpg')
a=np.zeros((256,256,4),np.float32); a[...,3]=1; a[...,0]=1; a[:,:,1]=.78; a[:,133:,1]=.42; a[:,133:,2]=1; im=bpy.data.images.new('m',256,256); im.pixels.foreach_set(a.ravel()); im.file_format='PNG'; im.filepath_raw=out+'/Scythe_mask.png'; im.save()
fresh(); bpy.ops.import_scene.gltf(filepath=S+'/obja/fd508da.glb')
for im in bpy.data.images:
    pass
o=[x for x in bpy.data.objects if x.type=='MESH'][0]
for nd in o.material_slots[0].material.node_tree.nodes:
    if nd.type=='TEX_IMAGE':
        l=[k.to_socket.name for k in nd.outputs[0].links]; w=[k.to_node.type for k in nd.outputs[0].links]; name='color' if 'Base Color' in l or 'MIX' in w else 'normal' if 'NORMAL_MAP' in w else 'mask'; facts.append(f'hoe {name} {l} {w}'); im=nd.image
        if max(im.size)>1024: im.scale(1024,1024)
        im.file_format='JPEG'; im.filepath_raw=f'{out}/Hoe_{name}.jpg'; im.save()
print('\n'.join('FACT '+f for f in facts))
