# Packs the joint angles gait.py solved into the table the game reads: python pack.py gaits_horse.json Horse_gaits.bytes
import json,struct,sys
G=json.load(open(sys.argv[1]))
with open(sys.argv[2],'wb') as f:
    f.write(struct.pack('<i',len(G)))
    for q in G.values():
        f.write(struct.pack('<f',q['stride']))
        for k in ('height','pitch','neck','head'): f.write(struct.pack('<32f',*q[k]))
        # A walk and a trot repeat on the other side half a stride later. Order: right hind, left hind, right fore, left fore.
        L=q['legs']; L=[(L[0],0),(L[0],.5),(L[1],0),(L[1],.5)] if len(L)==2 else [(l,0) for l in L]
        for l,late in L:
            n=len(l['turn'][0]); f.write(struct.pack('<ffi',(l['land']+late)%1,l['duty'],n))
            for turn,hoof in zip(l['turn'],l['hoof']): f.write(struct.pack('<%df'%(n+1),*turn,hoof))
