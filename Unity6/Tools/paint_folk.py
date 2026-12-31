"""Repaints the modern clothes on the Microsoft Rocketbox people for the 1880s.

    python -I paint_folk.py ORIGINALS MAPS OUT [name ...]

ORIGINALS holds the .tga files from the library, MAPS what FolkImport.Map wrote (which point of the body each spot of a
picture ends up on), and OUT gets one .png for the body and one for the head of everybody in CAST.
"""
import sys,os,struct,zlib
import numpy as np
from concurrent.futures import ProcessPoolExecutor
N=1024
WHITE,CREAM,BLACK,LEATHER=0xe9e3d4,0xe6dabf,0x26232a,0x5f3a28
# body, coat or vest, shirt, trousers or skirt, and whatever else is different.
CAST={
 'Wes Tully':      dict(b='Male_Adult_07',coat=0x74593c,shirt=0x5b7f6a,legs=0x3a4664,seg='red'),
 'Silas Crane':    dict(b='Business_Male_01',coat=0x2b272e,shirt=0xd9d2c4,legs=0x2a282e,tie=0x1d1b20,shoes=BLACK,seg='light',pale=.12,chops=1),
 'Tobias Reed':    dict(b='Wood_Male_01',coat=0x6b4a34,shirt=0xb98a4e,legs=0x54463a,vest=1),
 'Amos Pruitt':    dict(b='Male_Adult_14',coat=0x5d4a40,shirt=CREAM,legs=0x4a4038,vest=1,hair=0xc4bdb4,tash=1,chain=1),
 'Elias Boone':    dict(b='Delivery_Male_01',coat=0x8c5a3c,shirt=0x8f5a40,legs=0x4b4238,keep=.75,cap=0x5a4636,braces=0x3c2a20),
 'Josiah Harte':   dict(b='Male_Adult_03',coat=0x38343a,shirt=WHITE,legs=0x34303a,seg='red',flat=.5,tash=1),
 'Ben Ortega':     dict(b='Business_Male_05',coat=0x6a5440,shirt=0x5d7b9a,legs=0x40414e,seg='blue',flat=.3,tash=1),
 'Fitch Malloy':   dict(b='Business_Male_04',coat=0x94402f,shirt=CREAM,legs=0x3a3438,seg='vest',garters=0x3a2a2e,tash=1,brow=0x5a3a26),
 'Horace Whitcomb':dict(b='Business_Male_07',coat=0x5c3038,shirt=WHITE,legs=0x35333c,vest=1,chain=1,chops=1,shoes=BLACK,tie=0x2a242a),
 'Luis Ortega':    dict(b='Pilot_Male_03',coat=0xf0e9da,shirt=0xf0e9da,legs=0x3c3a44,flat=.2,hair=0xb9b2aa,tash=1,shoes=BLACK),
 'Cyrus Webb':     dict(b='Business_Male_02',coat=0x54604f,shirt=CREAM,legs=0x4a4a44,seg='light',tie=0x3a2f34,tash=1),
 'Reverend Dunn':  dict(b='Male_Adult_13',coat=0x2a282d,shirt=0x2f2d33,legs=0x2a282d,hair=0xb9b2aa,shoes=BLACK,flat=0,collar=WHITE,chops=1),
 'Walter Pike':    dict(b='Pilot_Male_02',coat=0x27324a,shirt=WHITE,legs=0x27324a,seg='light',tie=0x1e2230,shoes=BLACK,brass=1),
 'Li Jun':         dict(b='Male_Adult_10',coat=0x3f5a72,shirt=0x3f5a72,legs=0x39404a,flat=0,shoes=BLACK,frogs=0x24303e),
 'Otis Grady':     dict(b='Business_Male_06',coat=0x6f7a52,shirt=WHITE,legs=0x5a5040,vest=1,hair=0xb98a4c,tash=1,chain=1),
 'Pete Hanlon':    dict(b='Medical_Male_03',coat=0x8a6f4c,shirt=0x9a4a3c,legs=0x4a4640,seg='blue2',hair=0xd8d3ca,full=1,tie=0x6d5640),
 'Cal Jessup':     dict(b='Male_Adult_12',coat=0x7d6238,shirt=0xcbbf9f,legs=0x44505f,seg='light',flat=.6),
 'Percival Lane':  dict(b='Male_Adult_02',coat=0xa8833c,shirt=WHITE,legs=0x5e4a3a,vest=1,flat=.7,tash=1),
 'Sam Pruitt':     dict(b='Male_Child_01',coat=0x9aa06a,shirt=0xa8b0a0,legs=0x5a4a3c,flat=.15,braces=0x5a3a26,hair=0xc09a5c),
 'Ada Finch':      dict(b='Female_Adult_15',coat=0x973644,shirt=CREAM,legs=0x973644,hair=0x8a4526),
 'Ruth Reed':      dict(b='Female_Adult_11',coat=0xb09a74,shirt=0xb09a74,legs=0x4a4650,skin=(.74,.66,.60)),
 'Clara Pruitt':   dict(b='Female_Adult_02',coat=0x7f8fae,shirt=WHITE,legs=0x7f8fae),
 'Lottie Vance':   dict(b='Female_Adult_09',coat=0x7a2f52,shirt=0xc98a3a,legs=0x7a2f52,hair=0xa04a26,seg='pale'),
 'Doc Marlow':     dict(b='Business_Female_02',coat=0x4f5a63,shirt=WHITE,legs=0x4f5a63,hair=0xc4c0ba,seg='grey'),
 'Josephine Bell': dict(b='Business_Female_01',coat=0x6a4a7a,shirt=0xe0c88a,legs=0x6a4a7a,seg='light',skin=(.66,.60,.58)),
 'Grace Holloway': dict(b='Female_Adult_07',coat=0x54705a,shirt=0xe0d6b0,legs=0x54705a),
 'Li Mei':         dict(b='Chef_Female_01',coat=0x3f8078,shirt=0x3f8078,legs=0x2f5f5a),
 'Hattie Tully':   dict(b='Female_Adult_04',coat=0x6e4a34,shirt=0xc9b48c,legs=0x564c40,hair=0xbab4ac),
 'Rose Webb':      dict(b='Female_Adult_01',coat=0xd8cdb4,shirt=0xd8cdb4,legs=0x4f6a58,hair=0x9e4c28),
 'Dolores Ortega': dict(b='Business_Female_03',coat=0xb5653c,shirt=CREAM,legs=0x7a4a3a,skin=(.80,.70,.62)),
 'Adeline Frost':  dict(b='Female_Adult_14',coat=0xa87f9a,shirt=WHITE,legs=0xa87f9a,hair=0xc09a5c),
 'Nell Boone':     dict(b='Female_Child_01',coat=0x7a96b4,shirt=0x7a96b4,legs=0xd8d0c0,flat=.2),
}
LONG={'Ada Finch','Ruth Reed','Clara Pruitt','Lottie Vance','Doc Marlow','Josephine Bell','Grace Holloway','Li Mei','Rose Webb','Dolores Ortega','Adeline Frost','Nell Boone'}

def rgb(h): return np.array([h>>16&255,h>>8&255,h&255],np.float32)
def tga(p):
    d=open(p,'rb').read(); i=d[0]; w,h,bpp,desc=struct.unpack('<HHBB',d[12:18]); n=bpp//8
    a=np.frombuffer(d,np.uint8,w*h*n,18+i).reshape(h,w,n).astype(np.float32); a=a[:,:,[2,1,0]+([3] if n==4 else [])]
    if not desc&32: a=a[::-1]
    k=max(1,w//N); return a if k==1 else a.reshape(h//k,k,w//k,k,n).mean((1,3))
def png(p,a):
    a=np.clip(a+.5,0,255).astype(np.uint8); h,w,n=a.shape; up=a.astype(np.int16).copy(); up[1:]-=a[:-1]; raw=np.empty((h,w*n+1),np.uint8); raw[:,0]=2; raw[:,1:]=(up&255).reshape(h,w*n)
    c=lambda t,b: struct.pack('>I',len(b))+t+b+struct.pack('>I',zlib.crc32(t+b))
    open(p,'wb').write(b'\x89PNG\r\n\x1a\n'+c(b'IHDR',struct.pack('>IIBBBBB',w,h,8,{3:2,4:6}[n],0,0,0))+c(b'IDAT',zlib.compress(raw.tobytes(),6))+c(b'IEND',b''))
def box(a,r):
    def one(a): c=np.cumsum(np.pad(a,((r+1,r),(0,0)),'edge'),0); return (c[2*r+1:]-c[:-2*r-1])/(2*r+1)
    return one(one(one(one(a)).T).T)if False else one(one(a).T).T
def blur(a,m,r):
    m=m.astype(np.float32); return box(a*m,r)/np.maximum(box(m,r),1e-3)
def step(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def islands(used):
    # Which separate piece of the picture every spot is on.
    h,w=used.shape; up=[]; label=np.zeros((h,w),np.int32); last=[]
    def find(i):
        while up[i]!=i: up[i]=up[up[i]]; i=up[i]
        return i
    for r in range(h):
        d=np.flatnonzero(np.diff(np.concatenate(([0],used[r].astype(np.int8),[0])))); runs=[]
        for a,b in zip(d[::2],d[1::2]):
            i=len(up); up.append(i)
            for a2,b2,j in last:
                if a2<=b and b2>=a: up[find(j)]=find(i)
            label[r,a:b]=i+1; runs.append((a,b,i))
        last=runs
    root=np.array([0]+[find(i)+1 for i in range(len(up))]); return root[label]
def noise(shape,cell,seed):
    r=np.random.default_rng(seed); h,w=shape; cy,cx=cell; g=r.random((h//cy+2,w//cx+2),np.float32); y=np.arange(h)/cy; x=np.arange(w)/cx; j=y.astype(int); i=x.astype(int); fy=(y-j)[:,None]; fx=(x-i)[None]
    return g[j][:,i]*(1-fy)*(1-fx)+g[j+1][:,i]*fy*(1-fx)+g[j][:,i+1]*(1-fy)*fx+g[j+1][:,i+1]*fy*fx

def paint(job):
    who,src,maps,out=job; k=CAST[who]; b=k['b']; female='Female' in b; child='Child' in b
    code=next(f for f in os.listdir(src) if f.endswith('.fbx') and f==b+'.fbx') and CODE[b]
    pic=lambda s: tga(f'{src}/{code}_{s}.tga'); spots=lambda s: np.fromfile(f'{maps}/{b}_{s}.raw',np.float32).reshape(N,N,4)
    o=pic('body_color')[:,:,:3]; P=spots('body'); x,y,z,part=P[:,:,0],P[:,:,1],P[:,:,2],P[:,:,3].astype(int); used=part>0
    v,u=np.mgrid[0:N,0:N].astype(np.float32)/N; mid=(u>.305)&(u<.695); L=o@np.array([.3,.59,.11],np.float32); R,G,B=o[:,:,0],o[:,:,1],o[:,:,2]
    tall=1.24/1.52 if child else 1.0; Y=y/tall; X=x/tall
    # What is where.
    piece=islands(used); n=piece.max()+1; count=np.array([np.bincount(piece[part==q],minlength=n) for q in range(10)]); share=count/np.maximum(count.sum(0),1)
    hand=part==1; shoe=(part==8)&(share[8]>.55)[piece]; sleeve=((share[1]+share[2]+share[3]>.55)&(share[1]<.6))[piece]
    # Cuffs belong to the hand but are not skin.
    sat=blur((R-B)/(R+8),hand,2); cuff=hand&(sat<.24)&((np.abs(x)<np.abs(x[hand]).min()+.06) if hand.any() else hand); cuff|=hand&(share[1]<.6)[piece]&(blur(((R>140)&(R-B>45)&(R-G>18)&(R-B<150)).astype(np.float32),hand,3)<.5); hand&=~cuff
    arm=((part==2)|(part==3))&~hand|cuff|sleeve&(part==4); trunk=used&mid&(part>=4)&(part<=7)&~shoe; legs=used&~mid&(part>=5)&~shoe
    trunk|=used&(part==4); trunk&=~(sleeve&(part==4)); arm&=~trunk; rest=used&~(hand|shoe|arm|trunk|legs); trunk|=rest&mid; legs|=rest&~mid
    skinny=(R>140)&(R-B>45)&(R-G>18)&(G-B>4)&(R-B<150)
    seg=k.get('seg'); shirt=np.zeros_like(used)
    if seg=='red': shirt=trunk&(R-G>22)
    elif seg=='light': shirt=trunk&(L>100)&(np.abs(R-B)<16)
    elif seg=='blue': shirt=trunk&(B-G>18)
    elif seg=='blue2': shirt=trunk&(B-R>14)&(v<.86)
    elif seg=='vest': shirt=trunk&((L>86)|(y>1.40)&(L>58)&(z>-.02))
    elif seg=='pale': shirt=trunk&(L>120)
    elif seg=='grey': shirt=trunk&(R-G<16)&(z>0)&(np.abs(X)<.042)&(Y>1.12)
    if female: shirt|=trunk&(skinny|(z>.02)&(np.abs(X)<.05)&(Y>1.24)&(R-G>25)&(b!='Female_Adult_04')&(b!='Business_Female_02')&(b!='Female_Adult_07'))
    shirt=trunk&(blur(shirt.astype(np.float32),trunk,9 if seg=='vest' else 3)>.5)
    tie=trunk&(v>.855)&(u>.34)&(u<.62)&(z>0) if 'tie' in k else np.zeros_like(used)
    if b=='Business_Male_01': tie|=trunk&(R-G>60)
    bare=arm&skinny&(b in('Female_Adult_01','Pilot_Male_03','Chef_Female_01')) ; arm&=~bare
    # The folds in the photograph, without its colours.
    want=np.zeros((N,N,3),np.float32); shade=np.ones((N,N),np.float32)
    def dye(m,color,grain=1.0,floor=.72):
        if not m.any(): return
        near=blur(L,m,26); wide=np.median(L[m]); d=((L+6)/(near+6))**grain if grain>0 else 1; big=((near+22)/(wide+22))**.45
        s=np.clip(d,.5,1.6)*np.clip(big,floor,1.22); shade[m]=s[m] if hasattr(s,'shape') else s; want[m]=color
    flat=k.get('flat',1.0); coat,top,low=rgb(k['coat']),rgb(k['shirt']),rgb(k['legs'])
    plain=seg is None and not female or k.get('vest')
    dye(trunk,top if plain and not k.get('vest') else coat,flat); dye(shirt,top,min(1,flat+.3)); dye(arm,top if plain or seg=='vest' or k.get('vest') else coat,flat); dye(legs,low,k.get('keep',1) and .9); dye(tie,rgb(k.get('tie',0)),.6)
    if b in('Male_Adult_10','Male_Adult_13','Male_Child_01','Female_Child_01'):
        m=trunk|arm; soft=blur(L,m,7); shade[m]=np.clip(1+(noise((N,N),(5,5),3)[m]-.5)*.12+(L[m]-soft[m])/(soft[m]+40)*.35,.7,1.25)
    if 'tie' in k or k.get('coat')!=k.get('shirt') and not plain and seg!='vest' and not k.get('vest'): want[cuff]=top; shade[cuff]=np.clip(shade[cuff],.85,1.1)
    if child:
        m=trunk|arm; shade[m]=np.clip(shade[m],.93,1.07)
    dye(shoe,rgb(k.get('shoes',LEATHER)),.55,.8)
    if b in('Male_Adult_12','Male_Child_01','Female_Child_01','Male_Adult_10'): shade[shoe]=np.clip(shade[shoe],.55,1.0)
    if 'keep' in k:  # a check shirt is fine as it is, only older
        m=trunk|arm; g=np.clip(L/np.median(L[m]),.25,2)[...,None]; want[m]=(top*g)[m]; shade[m]=1
    front=z>(.02 if not female else 0)
    # A vest over a plain shirt: armholes, a V at the neck, a seam, buttons.
    if k.get('vest'):
        w=.158*(1.05 if b=='Business_Male_07' else 1); neck=.012+np.clip(Y-1.20,0,1)*.36; inside=np.minimum(np.where(front,np.abs(X)-neck,1),w-np.abs(X)); inside=np.minimum(inside,np.where(front,Y-(.945+.10*np.abs(X)),Y-.965))
        lo=trunk&(inside<0); want[lo]=top; edge=trunk&(np.abs(inside)<.004); shade[edge]*=.62; shade[trunk&(inside<0)&(inside>-.018)]*=.86
        if b in('Male_Adult_02','Male_Adult_14','Business_Male_06','Business_Male_07','Pilot_Male_03','Wood_Male_01'):
            m=trunk; soft=blur(L,m,5); shade[m]=np.clip(shade[m],.62,1.3)
        want[trunk&~front&(inside>=0)]=coat*.86
        for h in np.arange(.99,1.21,.047):
            d=np.hypot(X-.012,Y-h); m=trunk&front&(d<.0062); want[m]=(196,160,92); shade[m]=1; shade[trunk&front&(d>=.0062)&(d<.0082)]*=.6
        shade[trunk&front&(np.abs(X+.004)<.0018)&(Y<1.20)&(Y>.95)]*=.6
        for s in(-1,1): shade[trunk&front&(np.abs(Y-1.045-.10*(np.abs(X)-.10))<.0022)&(np.abs(np.abs(X)-.10)<.036)]*=.62
    if k.get('chain'):
        d=np.abs(Y-(1.045-.035*np.sin(np.clip((X-.0)/.10,0,1)*np.pi))); m=trunk&front&(X>0)&(X<.10)&(d<.0032); want[m]=(214,172,84); shade[m]=.8+.5*(np.sin(X[m]*2600)>0)
    # Placket and buttons down a plain shirt.
    if plain and not k.get('vest') and b not in('Male_Adult_10','Male_Adult_13'):
        m=trunk&front&(np.abs(np.abs(X)-.013)<.0013); shade[m]*=.78
        for h in np.arange(1.0,1.46,.075): m=trunk&front&(np.hypot(X,Y-h)<.0048); want[m]=(212,200,176); shade[m]=1
    if 'braces' in k:
        lean=.088-.02*(Y-1.2); m=trunk&(np.abs(np.abs(X)-lean)<.0145)&(Y>.96)&(Y<1.50); want[m]=rgb(k['braces']); shade[m]=np.clip(shade[m],.8,1.1); shade[trunk&(np.abs(np.abs(np.abs(X)-lean)-.0145)<.0018)&(Y>.96)]*=.6
    if 'garters' in k: m=arm&(np.abs(np.abs(x)-.315)<.011); want[m]=rgb(k['garters'])
    if 'frogs' in k:
        for h in np.arange(1.02,1.47,.085): m=trunk&front&(np.abs(X)<.05)&(np.abs(Y-h)<.0042); want[m]=rgb(k['frogs']); shade[m]=1; m=trunk&front&(np.hypot(X,Y-h)<.009); want[m]=rgb(k['frogs'])*.8
        shade[trunk&front&(np.abs(X)<.0018)]*=.6
    if female and seg is None and b!='Female_Adult_04':
        for h in np.arange(1.04,1.44,.04): m=trunk&front&(np.hypot(X,Y-h)<.0046); want[m]=np.clip(top*.9+25,0,255); shade[m]=1
        shade[trunk&front&(np.abs(X-.011)<.0014)&(Y>1.0)&(Y<1.46)]*=.75
    if k.get('brass'):
        for h in(1.02,1.12,1.22): m=trunk&front&(np.hypot(np.abs(X)-.045,Y-h)<.008); want[m]=(214,172,84); shade[m]=1
        m=arm&(np.abs(np.abs(x)-.515)<.004)|arm&(np.abs(np.abs(x)-.50)<.003); want[m]=(200,160,80); shade[m]=1
    cloth=trunk|arm|legs|shoe; dust=1-.10*step(.35,.0,y)*(~shoe)
    if b=='Pilot_Male_03': m=used&(v>.46)&(v<.60)&((u<.40)&(u>.30)|(u>.60)&(u<.72))&(np.bincount(piece[used],minlength=n)<9000)[piece]; want[m]=top; shade[m]=.95
    weave=.965+.07*noise((N,N),(2,2),11); a=o.copy(); worn=want*(shade*weave)[...,None]
    worn=worn*dust[...,None]+rgb(0xb08a5c)*(.16*step(.42,.02,y)*~female)[...,None]; a[cloth]=worn[cloth]
    tone=np.array(k.get('skin',(1,1,1)),np.float32)*(1-k.get('pale',0)*.3); a[hand|bare]=(o*tone)[hand|bare]
    # Carry the colours past the edges of each piece, so no seam shows from far away.
    def bleed(a,used):
        for _ in range(4):
            m=used.astype(np.float32); s=np.stack([box(a[:,:,c]*m,1) for c in range(3)],-1); w=box(m,1); new=~used&(w>.01); a[new]=(s/np.maximum(w,1e-3)[...,None])[new]; used=used|new
        a[~used]=np.median(a[used],0); return a
    png(f'{out}/{who.replace(" ","_")}_body.png',bleed(a,used))

    # ---- The head ----
    name='head_color_a' if b=='Chef_Female_01' else 'head_color'; o=pic(name)[:,:,:3]; P=spots('head'); x,y,z,part=P[:,:,0],P[:,:,1],P[:,:,2],P[:,:,3].astype(int); used=part>0; L=o@np.array([.3,.59,.11],np.float32)
    cy,cz=(1.52,.0) if female else (1.59,.055); cy*=tall; Y=(y-cy)/tall; Z=(z-cz)/tall; X=x/tall
    piece=islands(used); main=piece==piece[int(N*.40),N//2]; mouthy=used&~main&(v>.57)&(u<.40)&((u<.33)|(v>.84)); face=main; loose=used&~main&~mouthy
    cheek=face&(np.abs(np.abs(X)-.045)<.014)&(np.abs(Y-.075)<.02)&(Z>.03); tone0=np.median(o[cheek],0) if cheek.any() else rgb(0xd8a888); l0=float(tone0@np.array([.3,.59,.11]))
    near=blur(L,face,3); chroma=(o[:,:,0]-o[:,:,2])/(L+12); c0=(tone0[0]-tone0[2])/(l0+12)
    scalp=np.maximum(step(.155,.185,Y),np.maximum(step(.035,-.01,Z)*step(.0,.05,Y),step(.062,.072,np.abs(X))*step(.02,.06,Y)))
    ax0=np.abs(X)
    soft=np.stack([blur(o[:,:,c],main,4) for c in range(3)],-1); sl=soft@np.array([.3,.59,.11],np.float32); sat=(soft[:,:,0]-soft[:,:,2])/(soft[:,:,0]+8); s0=(tone0[0]-tone0[2])/(tone0[0]+8)
    skinzone=(np.abs(X)<.050)&(Z>.035)&(Y<.125)|(Y<.02)&(Z>-.01)|(part==4)&(Z>-.02)
    rg=(soft[:,:,0]-soft[:,:,1])/(soft[:,:,0]+8); rg0=(tone0[0]-tone0[1])/(tone0[0]+8); fair=b in('Female_Adult_15','Female_Adult_04','Female_Adult_14','Female_Child_01','Female_Adult_01','Female_Adult_09','Business_Female_02','Male_Adult_13','Male_Child_01')
    dark=step(.80*l0,.60*l0,sl)*(rg<rg0+.15)
    if fair: dark=np.maximum(dark,step(.05,.14,sat-s0)*(rg<rg0+.03))
    ears=(ax0>.060)&(Y>.025)&(Y<.125)&(Z>-.05)&(Z<.025); dark=np.where(ears,step(.52*l0,.40*l0,sl),dark); hairy=np.where(skinzone,0,dark)
    crown=((Y>.185)|(Z<-.045)&(Y>.08))&(sl<(1.3 if fair else .80)*l0); hairy=np.where(crown&(who!='Amos Pruitt'),np.maximum(hairy,.97),hairy)
    hairy=blur(hairy,main,2)
    hairy=np.where(loose,1,hairy); hairy=np.where(mouthy,0,hairy)
    a=o.copy(); keepskin=face
    a=np.where((keepskin[...,None]),a*tone*(1-hairy[...,None])+a*hairy[...,None],a)
    if 'hair' in k:
        h=rgb(k['hair']); med=np.median(L[hairy>.6]) if (hairy>.6).any() else 80; local=np.maximum(blur(L,main|loose,20),med*.8); s=np.clip((L+14)/(local+14),.40,1.45)[...,None]
        low,high=(.088,.116) if female else (.096,.126); wide=blur(L,main,16); brow=face&(np.abs(X)<.062)&(Y>low)&(Y<high)&(Z>.04); hh=np.maximum(hairy,brow*step(.86,.62,L/(wide+1))*.8)[...,None]; a=a*(1-hh)+h*s*.86*hh
    # Whiskers: short strokes that follow the skin, thickest in the middle of the patch.
    hc=rgb(k.get('hair',k.get('brow',0))) if ('hair' in k or 'brow' in k) else np.median(o[(hairy>.7)],0) if (hairy>.7).any() else rgb(0x4a3626)
    if b in('Male_Adult_03','Business_Male_07'): hc=rgb(0xc9c4bb)
    strokes=noise((N,N),(9,2),5)*.6+noise((N,N),(4,1),6)*.4
    def grow(m,thick=1.0):
        nonlocal a; m=np.clip(m,0,1)*step(.5-.62*np.clip(m,0,1)*thick,.72-.55*np.clip(m,0,1)*thick,strokes); a=a*(1-m[...,None]*.94)+hc*(.55+.75*strokes)[...,None]*m[...,None]*.94
    ax=np.abs(X); f=face&(Z>-.03)&~mouthy; my=.030 # the line of the mouth above the head joint
    if k.get('tash'): droop=.047+.010*step(0,.03,ax)*-1-.45*np.clip(ax-.022,0,1); grow(f*step(.0105,.0055,np.abs(Y-droop))*step(.043,.034,ax)*(Z>.055),1.25)
    if k.get('chops'): grow(f*step(.056,.064,ax)*step(.10,.075,Y)*step(-.005,.010,Y)*step(.0,.012,Z)*step(.055,.035,Z)*.82,1.0)
    if k.get('full'):
        lip=np.hypot(ax/.026,(Y-my)/.010); m=f*step(.072,.050,Y-.9*np.clip(ax-.045,0,1)*-1.0)*step(-.075,-.055,Y)*step(1.0,1.45,lip)*step(-.01,.01,Z); grow(m,1.3)
    if 'cap' in k: m=face&(L<999)&(Y>.128)|loose; m=face&(Y>.118+.0*X)&((o.max(2)-o.min(2))<34); a[m]=(rgb(k['cap'])*np.clip((L+20)/(np.median(L[m])+20),.5,1.5)[...,None])[m]
    # A collar up to the throat.
    if b=='Pilot_Male_02': a[(v>.94)&(u>.6)&(u<.83)]=(34,36,46)
    if female or 'collar' in k:
        c=rgb(k.get('collar',k['shirt'])); topy=(1.485 if female else 1.525)*tall; mm=main&(y<topy)&((part==4)|(Y<-.02))
        fold=np.clip((L+30)/(l0+30),.7,1.15)*(1-.35*step(.004,.0,np.abs(y-topy+.003))); a[mm]=(c*fold[...,None])[mm]
        if female: lace=mm&(y>topy-.012); a[lace]=np.clip(a[lace]*1.10+14,0,255)
    png(f'{out}/{who.replace(" ","_")}_head.png',bleed(a,used))
    f=f'{src}/{code}_opacity_color.tga'
    if os.path.exists(f):
        o=tga(f); k2=o.shape[0]//512
        if k2>1: o=o.reshape(512,k2,512,k2,4).mean((1,3))
        L=o[:,:,:3]@np.array([.3,.59,.11],np.float32); m=o[:,:,3]>40
        if 'hair' in k:
            strands=m&(np.abs(o[:,:,0]-o[:,:,2])<150); o[:,:,:3]=np.where(strands[...,None],rgb(k['hair'])*np.clip((L+14)/(np.median(L[m])+14),.4,1.7)[...,None]*.86,o[:,:,:3])
        png(f'{out}/{who.replace(" ","_")}_hair.png',o)
    return who
CODE=dict(Male_Adult_02='m003',Male_Adult_03='m004',Male_Adult_07='m013',Male_Adult_10='m024',Male_Adult_12='m007',Male_Adult_13='m010',Male_Adult_14='m012',Business_Male_01='m005',Business_Male_02='m008',Business_Male_04='m015',Business_Male_05='m016',Business_Male_06='m025',Business_Male_07='m018',Wood_Male_01='m110',Delivery_Male_01='m112',Pilot_Male_02='m151',Pilot_Male_03='m167',Medical_Male_03='m153',Male_Child_01='cm001',
    Female_Adult_01='f001',Female_Adult_02='f002',Female_Adult_04='f004',Female_Adult_07='f007',Female_Adult_09='f009',Female_Adult_11='f011',Female_Adult_14='f017',Female_Adult_15='f018',Business_Female_01='f014',Business_Female_02='f015',Business_Female_03='f016',Chef_Female_01='f110',Female_Child_01='cf001')
if __name__=='__main__':
    src,maps,out=sys.argv[1:4]; os.makedirs(out,exist_ok=True); names=sys.argv[4:] or list(CAST)
    with ProcessPoolExecutor(8) as pool: print(len(list(pool.map(paint,[(n,src,maps,out) for n in names]))),'painted')
