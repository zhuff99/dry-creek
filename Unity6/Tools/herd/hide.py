# The bodies: real size, standing on the ground, nose along -Y, with a skeleton at the joints of the real animal.
import sys; sys.path.insert(0,__file__.replace('\\','/').rsplit('/',1)[0]); from kit import *; from mathutils import Vector; import bmesh,pickle
S,which=sys.argv[sys.argv.index('--')+1:][:2]; fresh()
def side(half,mid_y,mid_z,ground_v,sign,k,y0):
    """From the measured side view to metres: forward and up."""
    return lambda u,v:(sign*((u-.5)*2*half)*k-y0, (ground_v-v)*2*half*k)
if which=='horse':
    half=2.2544183; k=.8175; gv=.6615; y0=(.525-.5)*2*half*k; J=side(half,0,0,gv,1,k,y0); body=23000
    spots=dict(pelvis=(.42,.30),loin=(.50,.305),back=(.585,.315),chest=(.665,.335),neck1=(.715,.315),neck2=(.765,.245),neck3=(.81,.185),head=(.858,.155),nose=(.955,.255),
      jaw=(.877,.195),chin=(.945,.277),ear=(.872,.125),eartip=(.888,.062),tail1=(.345,.268),tail2=(.318,.315),tail3=(.305,.38),tail4=(.30,.45),tail5=(.297,.52),tailtip=(.295,.60),
      scapula=(.668,.292),humerus=(.772,.388),radius=(.713,.428),fcannon=(.723,.525),fpastern=(.713,.607),fhoof=(.742,.643),ftoe=(.773,.660),
      femur=(.395,.325),tibia=(.452,.392),hcannon=(.337,.505),hpastern=(.323,.60),hhoof=(.343,.641),htoe=(.366,.660))
    X=dict(scapula=.10,humerus=.155,radius=.165,fcannon=.155,fpastern=.155,fhoof=.155,ftoe=.155,femur=.15,tibia=.185,hcannon=.16,hpastern=.155,hhoof=.155,htoe=.155,ear=.045,eartip=.075)
else:
    half=162.2793507; k=.00855; gv=.7705; y0=(.40-.5)*2*half*k; J=side(half,0,0,gv,1,k,y0)
    spots=dict(pelvis=(.17,.335),loin=(.30,.345),back=(.42,.355),chest=(.555,.37),neck1=(.655,.38),neck2=(.715,.365),neck3=(.765,.345),head=(.81,.33),nose=(.955,.41),
      jaw=(.83,.385),chin=(.925,.445),ear=(.812,.315),eartip=(.80,.325),horn=(.815,.285),horntip=(.85,.225),tail1=(.098,.285),tail2=(.055,.325),tail3=(.040,.40),tail4=(.035,.46),tail5=(.037,.51),tailtip=(.037,.56),udder=(.215,.53),uddertip=(.20,.60),
      scapula=(.58,.30),humerus=(.662,.475),radius=(.575,.505),fcannon=(.606,.635),fpastern=(.617,.722),fhoof=(.632,.752),ftoe=(.665,.768),
      femur=(.155,.385),tibia=(.222,.50),hcannon=(.098,.59),hpastern=(.090,.72),hhoof=(.105,.752),htoe=(.133,.768))
    X=dict(scapula=.12,humerus=.20,radius=.20,fcannon=.17,fpastern=.165,fhoof=.165,ftoe=.165,femur=.17,tibia=.235,hcannon=.17,hpastern=.16,hhoof=.16,htoe=.16,ear=.10,eartip=.24,horn=.07,horntip=.15)
bpy.ops.import_scene.gltf(filepath=S+('/obja/72506539.glb' if which=='horse' else '/obja/f79f2bc9.glb')); dg=bpy.context.evaluated_depsgraph_get(); sc=bpy.context.scene
src=[o for o in sc.objects if o.type=='MESH']; mains=[o for o in src if ('BASE' in o.name or o.name.startswith('Sphere') if which=='horse' else 'Ico' not in o.name)]
GZ=(-.51859075+(.5-gv)*2*half) if which=='horse' else (87.82500857+(.5-gv)*2*half); MY=-.600918 if which=='horse' else -25.51242828
def metres(p):
    p=np.asarray(p,float); q=np.empty_like(p)
    if which=='horse': fwd=p[:,1]-MY; q[:,0]=-p[:,0]*k*.94
    else: fwd=-(p[:,1]-MY); q[:,0]=p[:,0]*k
    q[:,1]=-(fwd*k-y0); q[:,2]=(p[:,2]-GZ)*k; return q   # nose along -Y
out=[]
for o in mains:
    e=o.evaluated_get(dg); m=bpy.data.meshes.new_from_object(e); M=np.array(o.matrix_world); co=np.empty(len(m.vertices)*3,np.float32); m.vertices.foreach_get('co',co); co=co.reshape(-1,3)@M[:3,:3].T+M[:3,3]; m.vertices.foreach_set('co',metres(co).astype(np.float32).ravel()); m.update()
    n=bpy.data.objects.new('hide' if not out else 'eye%d'%len(out),m); n.data=m; sc.collection.objects.link(n); n.vertex_groups.clear(); out.append(n)
strands=[]
if which=='horse':
    for o in src:
        if o.name.startswith('Mesh_0'):
            g=grab(o); g.p=metres(g.p).astype(np.float32); strands.append((g.p,g.t))
    pickle.dump(strands,open(S+'/herd/strands.pkl','wb'))
for o in src: bpy.data.objects.remove(o)
for o in list(sc.objects):
    if o not in out: bpy.data.objects.remove(o)
say('sizes',[(o.name,[round(float(x),2) for x in np.array([v.co for v in o.data.vertices]).min(0)],[round(float(x),2) for x in np.array([v.co for v in o.data.vertices]).max(0)]) for o in out])
h=out[0]; weld(h,1e-5)
# Skeleton.
chain=[('pelvis',None,'loin'),('loin','pelvis','back'),('back','loin','chest'),('chest','back','neck1'),('neck1','chest','neck2'),('neck2','neck1','neck3'),('neck3','neck2','head'),('head','neck3','nose'),('jaw','head','chin'),
  ('tail1','pelvis','tail2'),('tail2','tail1','tail3'),('tail3','tail2','tail4'),('tail4','tail3','tail5'),('tail5','tail4','tailtip')]
if which=='cow': chain+=[('udder','pelvis','uddertip')]
pairs=[('ear','head','eartip')]+([('horn','head','horntip')] if which=='cow' else [])+[('scapula','chest','humerus'),('humerus','scapula','radius'),('radius','humerus','fcannon'),('fcannon','radius','fpastern'),('fpastern','fcannon','fhoof'),('fhoof','fpastern','ftoe'),('femur','pelvis','tibia'),('tibia','femur','hcannon'),('hcannon','tibia','hpastern'),('hpastern','hcannon','hhoof'),('hhoof','hpastern','htoe')]
at=lambda n,s=0:Vector((s*X.get(n,0),-J(*spots[n])[0],J(*spots[n])[1]))
bones=[(a,p,at(a),at(b)) for a,p,b in chain]
paired={a for a,_,_ in pairs}
for s,t in ((-1,'R'),(1,'L')): bones+=[(a+t,(p+t if p in paired else p),at(a,s),at(b,s)) for a,p,b in pairs]
arm=bpy.data.armatures.new('rig'); rig=bpy.data.objects.new('rig',arm); sc.collection.objects.link(rig); bpy.context.view_layer.objects.active=rig; bpy.ops.object.mode_set(mode='EDIT')
for a,p,x,y in bones: b=arm.edit_bones.new(a); b.head=x; b.tail=y; b.parent=arm.edit_bones[p] if p else None
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT'); h.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active=rig; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
W=np.zeros((len(h.data.vertices),len(bones))); ix={g.index:[b[0] for b in bones].index(g.name) for g in h.vertex_groups}
for v in h.data.vertices:
    for g in v.groups: W[v.index,ix[g.group]]+=g.weight
say('unweighted',int((W.sum(1)<.01).sum()),'of',len(W),{b[0]:round(float(W[:,i].sum())) for i,b in enumerate(bones)})
bpy.ops.wm.save_as_mainfile(filepath=S+f'/herd/{which}.blend'); pickle.dump([(a,p,tuple(x),tuple(y)) for a,p,x,y in bones],open(S+f'/herd/{which}_bones.pkl','wb')); say('saved')
