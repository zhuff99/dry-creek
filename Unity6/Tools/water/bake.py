# python bake.py out.png
# Bakes the one picture all the water shares, and it tiles. Red and green: the slope of a wind-blown surface, from a real
# wave spectrum. Blue: froth, bubbles of three sizes. Alpha: sunlight bent by that same surface and gathered on the bed.
import sys,zlib,struct; import numpy as np
N=1024; rng=np.random.default_rng(1872)
def png(path,a):
    raw=np.concatenate([np.zeros((N,1),np.uint8),a.reshape(N,-1)],1).tobytes(); c=lambda t,d: struct.pack('>I',len(d))+t+d+struct.pack('>I',zlib.crc32(t+d))
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+c(b'IHDR',struct.pack('>IIBBBBB',N,N,8,6,0,0,0))+c(b'IDAT',zlib.compress(raw,9))+c(b'IEND',b''))
f=np.fft.fftfreq(N,1/N); kx,ky=np.meshgrid(f,f); k=np.hypot(kx,ky); k[0,0]=1
def waves(lo,hi,fall,spread):
    a=k**-fall*np.exp(-(lo/k)**4)*np.exp(-(k/hi)**2)*(spread+(1-spread)*(kx/k)**2); a[0,0]=0
    return np.fft.fft2(rng.standard_normal((N,N)))*a
def slope(s): return np.fft.ifft2(1j*kx*s).real,np.fft.ifft2(1j*ky*s).real
dx,dy=slope(waves(4,110,2.35,.55)); g=3.0*np.sqrt((dx**2+dy**2).mean()); dx,dy=np.clip(dx/g,-1,1),np.clip(dy/g,-1,1)
# Light: send a fine grid of rays through a smoother surface and count where they land.
sx,sy=slope(waves(3,13,1.2,1)); r=np.sqrt((sx**2+sy**2).mean()); M=3; u=(np.arange(N*M)+.5)/M; X,Y=np.meshgrid(u,u); big=lambda a: np.repeat(np.repeat(a,M,0),M,1)
def soft(a,w): return np.fft.ifft2(np.fft.fft2(a)*np.exp(-(k/w)**2)).real
px=(X+big(soft(sx/r,60))*15)%N; py=(Y+big(soft(sy/r,60))*15)%N; light=np.bincount(((py.astype(int)%N)*N+px.astype(int)%N).ravel(),minlength=N*N).reshape(N,N)/M**2
light=soft(light,190); light=np.clip(light/4.2,0,1)
# Foam: the walls between bubbles of three sizes, torn into patches.
def cells(n,seed):
    q=np.random.default_rng(seed).random((n,n,2)); y,x=np.mgrid[0:N,0:N]*n/N; ix,iy=x.astype(int),y.astype(int); best=np.full((N,N),9.); next_=best.copy()
    for j in range(-2,3):
        for i in range(-2,3):
            p=q[(iy+j)%n,(ix+i)%n]; d=np.hypot(ix+i+p[...,0]-x,iy+j+p[...,1]-y); next_=np.where(d<best,best,np.minimum(next_,d)); best=np.minimum(best,d)
    return next_-best
step=lambda a,b,t: (lambda s: s*s*(3-2*s))(np.clip((t-a)/(b-a),0,1))
patch=np.fft.ifft2(waves(3,26,1.25,1)).real; patch/=patch.std()
froth=lambda n,seed,w,at: (1-step(.04,w,cells(n,seed)))*step(*at,patch)
foam=np.maximum(np.maximum(froth(44,4,.34,(-.2,1.3))*.75,froth(90,5,.48,(.0,1.3))*.9),np.maximum(froth(170,6,.62,(.3,1.5)),step(.9,2.2,patch)*.8))
b=lambda a: np.clip(np.rint(a*255),0,255).astype(np.uint8)
png(sys.argv[1],np.stack([b(dx*.5+.5),b(dy*.5+.5),b(foam),b(light)],-1)); print('light mean',light.mean(),'foam',foam.mean())
if len(sys.argv)>2: # the same four, side by side, to look at
    o=[np.full((N,N),255,np.uint8)]; half=[b(dx*.5+.5),b(foam),b(light),b(light*foam)]; t=np.concatenate([a[::2,::2] for a in half],1); t=np.concatenate([t,t],0); g=np.stack([t,t,t,np.full_like(t,255)],-1)[:N,:N*2]; h=np.zeros((N,N,4),np.uint8); h[:512]=g[:512,:N]; h[512:]=g[:512,N:]; png(sys.argv[2],h)
