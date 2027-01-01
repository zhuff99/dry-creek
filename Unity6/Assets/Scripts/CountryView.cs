using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace DryCreek
{
    // Draws the country around the rancher. Tiles are modelled in the background, nearest first, handed over
    // a few at a time, and let go again once they are far behind, so the map can be any size and never stops to load.
    public sealed partial class RanchView
    {
        // The land is the same for every ranch, so its meshes outlive any one view.
        // The second half of each list is the light version of the same tiles, for a distance.
        static Task<Baked>[] baking;
        static Mesh[] land;
        static Stood[][] grown;
        MeshRenderer[] plates;
        const float Close=46;
        static Texture2D paint;
        // How far off a tile is wanted: past the haze for the light version, and a little ahead of time for the full one.
        const float Horizon=250,Ready=Close+40; const int Hands=14;
        public Transform Gus {get; private set;}
        Transform[] campFire,steam;
        readonly Transform[] herd=new Transform[10];
        readonly Transform[] herdLegs=new Transform[40];
        readonly Vector3[] roam=new Vector3[10],flee=new Vector3[10];
        readonly float[] fright=new float[10],lope=new float[10];
        const float Span=Country.Cell*Country.Chunk;

        static Vector3 Middle(int k) => new(Country.West+(k%Country.ChunksWide+.5f)*Span,0,Country.South+(k/Country.ChunksWide%Country.ChunksDeep+.5f)*Span);
        static float Level(Vector3 at) => Country.Ground(at.x,at.z);
        static Vector3 OnGround(float x,float z,float up=0) => new(x,Country.Ground(x,z)+up,z);

        void CreateCountry(bool preview)
        {
            Country.Prepare();
            if(!paint)
            {
                paint=new Texture2D(Country.MapWidth,Country.MapHeight,TextureFormat.RGBAFloat,false,true){name="Country",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,hideFlags=HideFlags.DontSave};
                paint.SetPixelData(Country.Paint,0); paint.Apply(false,true);
            }
            Shader.SetGlobalTexture("_CountryMap",paint);
            Shader.SetGlobalVector("_CountryBox",new Vector4(Country.West,Country.South,1/(Country.MapWidth*Country.Texel),1/(Country.MapHeight*Country.Texel)));
            Shader.SetGlobalVector("_TownBox",new Vector4(Country.TownX+Town.West,Country.TownX+Town.East,Country.TownZ+Town.South,Country.TownZ+Town.North));
            int count=Country.ChunksWide*Country.ChunksDeep*2; plates=new MeshRenderer[count];
            land??=new Mesh[count]; grown??=new Stood[count][];
            baking??=new Task<Baked>[count];
            for(int i=0;i<Country.Sites.Length;i++)
            {
                var s=Country.Sites[i];
                var at=i==Country.Bridge?new Vector3(s.x,0,s.z):OnGround(s.x,s.z);
                if(i==Country.Spring) at.y=Country.Ground(s.x,s.z-5);
                var mark=Make(s.name,Landmarks.Build(i),at);
                if(i==Country.Lode) RaiseLode(mark);
                if(i==Country.Bridge) mark.rotation=Quaternion.Euler(0,-Country.BridgeTurn*Mathf.Rad2Deg,0);
            }
            var posts=new Model();
            foreach(var sign in Country.Signs)
            {
                posts.offset=Model.P(0,Country.Ground(sign.x,sign.z),0);
                Frontier.Sign(posts,sign.x,sign.z,sign.heading);
            }
            // The road is closed at both ends of the map.
            foreach(float x in new[]{Country.MinX+1.2f,Country.MaxX-1.6f})
            {
                float z=Country.Road(x);
                posts.offset=Model.P(x,Country.Ground(x,z),z);
                foreach(int s in new[]{-1,1}) { posts.Post(0,s*1.8f,0,1.25f,.1f,0x74482f,9); posts.Box(0,.7f,s*.1f,.09f,.2f,4.4f,0xb27a4a,s*13); }
            }
            Make("Signs",posts,Vector3.zero);
            Make("Old wagon",Local(Outskirts.Wreck),OnGround(Country.WagonX,Country.WagonZ));
            Make("Steer skull",Local(Outskirts.Skull),OnGround(Country.SkullX,Country.SkullZ));
            Make("Dry Creek",Country.Water(),Vector3.zero,null,1);
            var camp=Country.Sites[Country.Camp];
            Gus=Stand("Gus",Stock("Gus",Landmarks.Prospector),root,OnGround(camp.x+.6f,camp.z+1.6f));
            Gus.rotation=Quaternion.Euler(0,30,0);
            campFire=new Transform[6];
            for(int i=0;i<campFire.Length;i++)
            {
                var flame=new Model();
                flame.Post(0,0,0,.5f,.11f,i%2==0?0xff7626:0xffd35c,6,0);
                campFire[i]=Make("Campfire",flame,OnGround(camp.x+Mathf.Cos(i*1.9f)*.14f,camp.z+Mathf.Sin(i*1.9f)*.14f,.1f),null,2);
            }
            steam=new Transform[9];
            for(int i=0;i<steam.Length;i++) steam[i]=Puff("Steam",0xf4f0ea);
            for(int i=0;i<herd.Length;i++)
            {
                float x=i<5?388+i*3.1f:176+i*2.6f,z=i<5?54+(i*7%5)*2.1f:104+(i*7%5)*2.3f;
                roam[i]=new(x,0,z);
                bool horns=i%5!=0; herd[i]=Keep("Pronghorn "+horns,()=>Beasts.Pronghorn(horns),OnGround(x,z));
                herd[i].rotation=Quaternion.Euler(0,i*73,0); herd[i].localScale=Vector3.one*(i%5==4?.68f:1);
                for(int k=0;k<4;k++) herdLegs[i*4+k]=Keep("Pronghorn leg",Beasts.PronghornLeg,new((k%2*2-1)*.13f,.66f,k<2?-.36f:.36f),herd[i]);
            }
            if(preview) Stream(Vector3.zero,120);
        }

        static Model Local(System.Action<Model,float,float> build) { var m=new Model(); build(m,0,0); return m; }

        static float Away(int k,Vector3 pos) { var gap=Middle(k)-pos; float x=Mathf.Max(0,Mathf.Abs(gap.x)-Span*.5f),z=Mathf.Max(0,Mathf.Abs(gap.z)-Span*.5f); return Mathf.Sqrt(x*x+z*z); }
        static Task<Baked> Shape(int k) => Task.Run(()=>Share(Bake(Country.Tile(k%Country.ChunksWide,k/Country.ChunksWide%Country.ChunksDeep,k>=baking.Length/2))));
        readonly List<(float far,int tile)> wanted=new();
        // Puts up the finished tiles within reach, waiting for the closest if asked to, and starts work on the next.
        void Stream(Vector3 pos,float wait)
        {
            int half=baking.Length/2,busy=0,best=-1; float near=float.MaxValue; wanted.Clear();
            for(int k=0;k<baking.Length;k++)
            {
                float far=Away(k,pos),reach=k<half?Ready:Horizon; bool idle=baking[k]==null || baking[k].IsCompleted; if(!idle) busy++;
                if(far>reach+Span) { if(idle && (land[k] || baking[k]!=null)) LetGo(k); continue; }
                if(plates[k] || far>reach) continue;
                if(land[k]) { SetDown(k); continue; }
                if(baking[k]==null) { if(far<wait) baking[k]=Shape(k); else wanted.Add((far,k)); }
                else if(idle && far<near) { near=far; best=k; }
            }
            if(best>=0) SetDown(best);
            if(wait>0) for(int k=0;k<baking.Length;k++) if(!plates[k] && baking[k]!=null && Away(k,pos)<wait) SetDown(k);
            AllPlaced=wanted.Count==0 && busy==0 && best<0;
            if(busy>=Hands || wanted.Count==0) return;
            wanted.Sort((a,b)=>a.far.CompareTo(b.far)); for(int i=0;i<wanted.Count && busy<Hands;i++,busy++) baking[wanted[i].tile]=Shape(wanted[i].tile);
        }

        void SetDown(int k)
        {
            if(!land[k])
            {
                land[k]=new Mesh{name="Country "+k,hideFlags=HideFlags.DontSave};
                Upload(land[k],baking[k].Result); land[k].UploadMeshData(true); grown[k]=baking[k].Result?.stands;
                sharedCorners+=land[k].vertexCount; baking[k]=null;
            }
            var obj=new GameObject("Country "+k);
            obj.transform.SetParent(layers[0],false);
            obj.AddComponent<MeshFilter>().sharedMesh=land[k];
            plates[k]=obj.AddComponent<MeshRenderer>(); plates[k].sharedMaterial=materials[0]; Furnish(obj.transform,grown[k]); Focus(k,lastFocus);
        }
        void LetGo(int k)
        {
            baking[k]=null; grown[k]=null; if(plates[k]) { UnityEngine.Object.Destroy(plates[k].gameObject); plates[k]=null; }
            if(land[k]) { sharedCorners-=land[k].vertexCount; UnityEngine.Object.Destroy(land[k]); land[k]=null; }
        }
        public static long sharedCorners;
        // Each tile shows its full version close by and its light one farther off.
        Vector3 lastFocus;
        void Focus(int k,Vector3 pos)
        {
            int half=plates.Length/2,near=k%half; if(!plates[near] || !plates[near+half]) { if(plates[near]) plates[near].enabled=true; if(plates[near+half]) plates[near+half].enabled=true; return; }
            var gap=Middle(near)-pos; float far=Mathf.Max(Mathf.Abs(gap.x),Mathf.Abs(gap.z))-Span*.5f; bool full=far<Close+(plates[near].enabled?4:0);
            plates[near].enabled=full; plates[near+half].enabled=!full;
        }

        // Triangles that meet at the same corner, facing and color use one copy of it.
        static Baked Share(Baked b)
        {
            if(b==null) return null;
            int n=b.points.Length,size=1;
            while(size<n*2) size<<=1;
            var slots=new int[size]; var keep=new int[n]; var index=new int[n];
            int used=0;
            for(int i=0;i<n;i++)
            {
                Vector3 p=b.points[i],v=b.normals[i]; Color32 c=b.colors[i];
                int hash;
                unchecked { hash=p.x.GetHashCode()*73856093^p.y.GetHashCode()*19349663^p.z.GetHashCode()*83492791^v.x.GetHashCode()*31^v.z.GetHashCode()*1299709^(c.r<<16|c.g<<8|c.b); hash^=hash>>15; }
                int at=hash&size-1;
                while(true)
                {
                    int found=slots[at]-1;
                    if(found<0) { slots[at]=used+1; keep[used]=i; index[i]=used++; break; }
                    int j=keep[found]; var o=b.colors[j];
                    if(b.points[j].Equals(p) && b.normals[j].Equals(v) && o.r==c.r && o.g==c.g && o.b==c.b && o.a==c.a) { index[i]=found; break; }
                    at=at+1&size-1;
                }
            }
            var small=new Baked{points=new Vector3[used],normals=new Vector3[used],colors=new Color32[used],triangles=index,stands=b.stands};
            for(int i=0;i<used;i++) { small.points[i]=b.points[keep[i]]; small.normals[i]=b.normals[keep[i]]; small.colors[i]=b.colors[keep[i]]; }
            return small;
        }
        public bool AllPlaced {get; private set;}

        // Lamps you could reach from here: the ranch's own, or the town's.
        readonly Vector4[] streetLamps=new Vector4[16];
        int LightLamps(Vector3 pos)
        {
            var hill=Country.Sites[Country.Lode]; if((pos.x-hill.x)*(pos.x-hill.x)+(pos.z-hill.z)*(pos.z-hill.z)<1000) { Shader.SetGlobalVectorArray("_Posts",mineLamps); return lampsOut?0:Lode.Lamps.Length; }
            if(pos.x<RanchLand.Edge+16) { Shader.SetGlobalVectorArray("_Posts",lanterns); return lampCount; }
            return NearestLamps(pos);
        }

        void DrawCountry(float light,Vector3 pos,float dt)
        {
            Stream(pos,Span*.5f); lastFocus=pos; for(int k=0;k<plates.Length/2;k++) Focus(k,pos);
            DrawTown(light,pos,dt); DrawLode(pos,dt);
            var camp=Country.Sites[Country.Camp]; var spring=Country.Sites[Country.Spring];
            bool atCamp=(new Vector3(camp.x,0,camp.z)-pos).sqrMagnitude<8100,atSpring=(new Vector3(spring.x,0,spring.z)-pos).sqrMagnitude<8100;
            if(atCamp)
            {
                for(int i=0;i<campFire.Length;i++)
                {
                    float t=Time.time*7+i*2.1f;
                    campFire[i].localScale=new Vector3(1,.75f+.35f*Mathf.Sin(t)+.15f*Mathf.Cos(t*1.9f),1);
                    campFire[i].localRotation=Quaternion.Euler(8*Mathf.Sin(t*.8f),0,10*Mathf.Cos(t*.7f));
                }
                var look=pos-Gus.position; look.y=0;
                if(look.sqrMagnitude<20 && look.sqrMagnitude>.1f) Gus.rotation=Quaternion.Slerp(Gus.rotation,Quaternion.LookRotation(-look),1-Mathf.Exp(-dt*4));
            }
            for(int i=0;i<steam.Length;i++)
            {
                bool on=atSpring || atCamp && i<4;
                steam[i].gameObject.SetActive(on);
                if(!on) continue;
                float t=Mathf.Repeat(Time.time*.19f+i/(atSpring?(float)steam.Length:4f),1);
                if(atSpring)
                {
                    var p=Country.Pools[i%3];
                    steam[i].position=OnGround(spring.x+p.x+Mathf.Sin(i*2.3f)*p.r*.6f+t*.5f,spring.z+p.z+Mathf.Cos(i*2.3f)*p.r*.5f,.5f+t*1.9f);
                }
                else steam[i].position=OnGround(camp.x+t*t*1.1f,camp.z,.7f+t*2.6f);
                steam[i].localScale=Vector3.one*(.5f+t*(atSpring?1.9f:1.1f));
                Fade(steam[i],Mathf.Min(1,t*5)*(1-t)*(atSpring?.5f:.42f));
            }
            Graze(pos,dt);
        }

        // Pronghorn keep their distance. They run from anyone who comes near and drift back later.
        void Graze(Vector3 pos,float dt)
        {
            for(int i=0;i<herd.Length;i++)
            {
                var beast=herd[i];
                Vector3 at=beast.position,gap=at-pos; at.y=gap.y=0;
                bool seen=gap.sqrMagnitude<10000 && (gameLife[i]>0 || fallen[i]>0 && fallen[i]<=9);
                if(beast.gameObject.activeSelf!=seen) beast.gameObject.SetActive(seen);
                if(!seen || dt<=0) continue;
                if(Felled(i,dt)) continue;
                if(gap.sqrMagnitude<(riding?260:190))
                {
                    if(fright[i]<=0) flee[i]=Quaternion.Euler(0,(i%5-2)*13,0)*gap.normalized;
                    fright[i]=2.4f+.2f*(i%5);
                }
                fright[i]-=dt;
                float speed=0; Vector3 way=beast.forward*-1;
                if(fright[i]>0) { speed=13.5f; way=flee[i]; }
                else if((roam[i]-at).sqrMagnitude>9 && gap.sqrMagnitude>900) { speed=1.6f; way=(roam[i]-at).normalized; }
                else if(Mathf.Sin(Time.time*.23f+i*1.9f)>.86f) { speed=.7f; way=Quaternion.Euler(0,Mathf.Sin(Time.time*.1f+i*4)*160,0)*Vector3.forward; }
                if(speed>0)
                {
                    var next=at+way*speed*dt;
                    for(int turn=1;turn<=4 && Closed(next);turn++) { way=Quaternion.Euler(0,turn%2==0?turn*32:-turn*32,0)*way; next=at+way*speed*dt; }
                    if(!Closed(next)) at=next; else { speed=0; flee[i]=Quaternion.Euler(0,110,0)*flee[i]; }
                    if(fright[i]>0) flee[i]=way;
                    beast.rotation=Quaternion.Slerp(beast.rotation,Quaternion.LookRotation(-way),1-Mathf.Exp(-dt*7));
                }
                lope[i]+=dt*(speed>5?15:speed*5);
                float leap=speed>5?Mathf.Abs(Mathf.Sin(lope[i]*.5f))*.34f:0;
                beast.position=at+Vector3.up*(Level(at)+leap);
                for(int k=0;k<4;k++)
                    herdLegs[i*4+k].localRotation=Quaternion.Euler(speed>5?Mathf.Sin(lope[i]*.5f+(k<2?0:2.6f))*52:speed>0?Mathf.Sin(lope[i]+(k==0 || k==3?0:Mathf.PI))*19:0,0,0);
            }
            bool Closed(Vector3 v) => Country.Blocked(v.x,v.z) || Country.RanchDistance(v.x,v.z)<4 || Country.TownDistance(v.x,v.z)<6 || Country.CreekDistance(v.x,v.z)<2.4f;
        }
    }
}
