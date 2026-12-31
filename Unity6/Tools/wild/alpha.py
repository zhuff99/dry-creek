import json,sys,hashlib,urllib.request
H={'User-Agent':'generic-client'}; get=lambda u:urllib.request.urlopen(urllib.request.Request(u,headers=H),timeout=100).read()
for n in sys.argv[2:]:
    j=json.loads(get('https://api.polyhaven.com/files/'+n)); k=sorted([x for x in j if x.lower() in('alpha','opacity','mask')]); 
    if not k: print(n,'none',list(j)); continue
    f=j[k[0]]['1k']; f=f.get('png') or f.get('jpg'); d=get(f['url']); assert hashlib.md5(d).hexdigest()==f['md5']; open(f'{sys.argv[1]}/{n}/alpha.png','wb').write(d); print(n,k,len(d),d[:4])
