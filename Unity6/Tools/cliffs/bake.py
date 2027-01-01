# Makes the cliff textures and the measured relief that Stones.cs cuts its buttes with.
# blender -b --factory-startup -P bake.py -- <folder of Poly Haven scans> <Assets/Resources/Surfaces> <relief.txt>
import bpy,os,sys,base64,numpy as np
src,out,text=map(os.path.abspath,sys.argv[sys.argv.index('--')+1:][:3])
def load(name):
    i=bpy.data.images.load(os.path.join(src,name+'.jpg')); i.colorspace_settings.name='Non-Color'
    w,h=i.size; a=np.empty(w*h*4,np.float32); i.pixels.foreach_get(a); bpy.data.images.remove(i); return a.reshape(h,w,4)[:,:,:3]
def half(a): h,w=a.shape[:2]; return a.reshape(h//2,2,w//2,2,-1).mean((1,3))
def save(name,a,q):
    h,w=a.shape[:2]; i=bpy.data.images.new(name,w,h); i.colorspace_settings.name='Non-Color'
    i.pixels.foreach_set(np.dstack([np.clip(a,0,1),np.ones((h,w),np.float32)]).astype(np.float32).ravel())
    s=bpy.context.scene.render.image_settings; s.file_format='JPEG'; s.quality=q; bpy.context.scene.view_settings.view_transform='Standard'
    i.filepath_raw=os.path.join(out,name+'.jpg'); i.file_format='JPEG'; i.save(quality=q); bpy.data.images.remove(i)
lines=[]
for name,scan in (('Face','marble_cliff_04'),('Block','marble_cliff_06')):
    c=load(scan+'_color'); save(name+'_color',c,80); print('MEAN',name,np.power(c,2.2).mean((0,1)))
    save(name+'_normal',half(load(scan+'_normal')),88)
    d=load(scan+'_depth')[:,:,0]; n=d.shape[0]//64; d=d.reshape(64,n,64,n).mean((1,3))
    lo,hi=np.percentile(d,2),np.percentile(d,98); d=np.clip((d-lo)/(hi-lo),0,1); print('DEPTH',name,lo,hi,d.mean())
    lines.append(base64.b64encode((d*255).astype(np.uint8).tobytes()).decode())
c=load('gray_rocks_color'); save('Scree_color',c,82); print('MEAN Scree',np.power(c,2.2).mean((0,1))); save('Scree_normal',load('gray_rocks_normal'),86)
open(text,'w').write('\n'.join(lines))
