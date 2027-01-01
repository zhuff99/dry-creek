# blender -b --factory-startup -P bake.py -- sources out
# Cuts single boards out of four Poly Haven scans and stacks them, eight to a picture, so that every board in the game can be
# a different real one. Board: bare weathered wood. Paint: red is how light the paint is, green is where it has come off, blue is
# the wood underneath. Each board's own length repeats along the picture.
import bpy,os,sys,numpy as np
src,out=map(os.path.abspath,sys.argv[sys.argv.index('--')+1:][:2]); W,R=2048,128
def load(name):
    im=bpy.data.images.load(f'{src}/{name}.jpg'); im.colorspace_settings.name='Non-Color'; w,h=im.size
    return np.array(im.pixels[:],np.float32).reshape(h,w,4)[::-1,:,:3]
def save(name,a):
    a=np.clip(a[::-1],0,1); h,w=a.shape[:2]; im=bpy.data.images.new(name,w,h); im.colorspace_settings.name='Non-Color'
    im.pixels=np.concatenate([a,np.ones((h,w,1),np.float32)],2).ravel(); im.filepath_raw=f'{out}/{name}.jpg'; im.file_format='JPEG'; im.save(quality=90)
def strip(a,y0,y1):
    h=a.shape[0]; y=(y0+(np.arange(R)+.5)/R*(y1-y0))*h-.5; i=np.floor(y).astype(int); f=(y-i)[:,None,None]
    b=a[i%h]*(1-f)+a[(i+1)%h]*f; x=(np.arange(W)+.5)/W*a.shape[1]-.5; j=np.floor(x).astype(int); g=(x-j)[None,:,None]; n=a.shape[1]
    return (b[:,j%n]*(1-g)+b[:,(j+1)%n]*g).astype(np.float32)
# Where each board lies in its scan, from the top, as a share of the height.
brown=[(.044,.112),(.121,.189),(.198,.266),(.429,.497),(.506,.574),(.737,.805)]; pale=[(.345,.475),(.49,.634)]
green=[(.166,.322),(.350,.528),(.552,.734),(.758,.938)]; blue=[(.125,.268),(.296,.44),(.465,.604),(.795,.93)]
def stack(rows): return np.concatenate([strip(a,*r) for a,r in rows])
# A scanned board leans on the one below it. In the game the board itself does the leaning.
def flat(rows):
    a=stack(rows).reshape(8,R,W,3); a[...,:2]-=a[...,:2].mean((1,2),keepdims=True)-.5; return a.reshape(8*R,W,3)
b,p=load('weathered_brown_planks_color'),load('brown_planks_09_color'); bn,pn=load('weathered_brown_planks_normal'),load('brown_planks_09_normal')
rows=[(0,brown[0]),(0,brown[1]),(1,pale[0]),(0,brown[2]),(0,brown[3]),(1,pale[1]),(0,brown[4]),(0,brown[5])]
# The paler boards are brought to the same colour as the rest.
p=p*(b.mean((0,1))/p.mean((0,1)))*1.06
save('Board_color',stack([((b,p)[k],r) for k,r in rows])); save('Board_normal',flat([((bn,pn)[k],r) for k,r in rows]))
g,u=load('green_rough_planks_color'),load('blue_painted_planks_color'); gn,un=load('green_rough_planks_normal'),load('blue_painted_planks_normal')
lum=lambda a:a@np.array([.3,.59,.11],np.float32); step=lambda a,b,t:(lambda s:s*s*(3-2*s))(np.clip((t-a)/(b-a),0,1))
def coat(a,bare):
    l=lum(a); shade=np.where(bare>.5,l.mean(),l); m=np.median(l); return np.stack([np.clip(shade/m*.5,0,1),bare,np.clip(l/max(.05,l[bare>.5].mean())*.5,0,1)],2)
# Green paint flakes off to pale wood: bare where it is light and no longer green. Blue wears through to brown: bare where the blue has gone.
gb=step(.02,-.03,g[...,1]-g[...,0]-.035); ub=step(.03,-.01,u[...,2]-u[...,0]-.02)
gc,uc=coat(g,gb),coat(u,ub); print('bare',gb.mean(),ub.mean())
rows=[(0,green[0]),(0,green[1]),(1,blue[0]),(0,green[2]),(1,blue[1]),(0,green[3]),(1,blue[2]),(1,blue[3])]
save('Paint_wear',stack([((gc,uc)[k],r) for k,r in rows])); save('Paint_normal',flat([((gn,un)[k],r) for k,r in rows]))
lin=lambda c:np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
print('MEAN Board_color',lin(stack([(b,x) for x in brown])).mean((0,1)))
for n in sys.argv[sys.argv.index('--')+3:]: print('MEAN',n,lin(load(n)).mean((0,1)))
