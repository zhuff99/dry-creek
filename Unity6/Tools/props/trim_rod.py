# The scanned rod comes with a modern plastic lure on its line. Takes off everything hanging below the tip.
import struct,sys
p=sys.argv[1]; d=open(p,'rb').read(); levels=struct.unpack_from('<i',d,4)[0]; at=8; out=bytearray(d[:8])
for k in range(levels):
    n,sheets=struct.unpack_from('<2i',d,at); at+=8; v=d[at:at+n*28]; at+=n*28; out+=struct.pack('<2i',n,sheets)+v; wide=4 if n>65535 else 2
    pos=[struct.unpack_from('<3f',v,i*28) for i in range(n)]
    for j in range(sheets):
        c=struct.unpack_from('<i',d,at)[0]; at+=4; t=struct.unpack_from('<%d%s'%(c*3,'I' if wide==4 else 'H'),d,at); at+=c*3*wide
        keep=[t[i:i+3] for i in range(0,len(t),3) if not any(pos[a][0]<-.85 and pos[a][1]<.25 for a in t[i:i+3])]
        flat=[a for q in keep for a in q]; out+=struct.pack('<i',len(keep))+struct.pack('<%d%s'%(len(flat),'I' if wide==4 else 'H'),*flat); print(k,c,len(keep))
open(p,'wb').write(out)
