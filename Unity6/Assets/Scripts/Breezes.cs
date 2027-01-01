using UnityEngine;
using UnityEngine.Rendering;

namespace DryCreek
{
    // The smallest living things, and everything the wind moves.
    public sealed partial class RanchView
    {
        // ---- Butterflies by day, moths round the lamps, dragonflies over water, grasshoppers underfoot ----
        sealed class Bug { public Transform root; public readonly Transform[] wing=new Transform[2]; public Vector3 at,goal; public float way,wait,phase,life; public bool placed; }
        readonly Bug[] flutter=new Bug[5],moths=new Bug[4],darners=new Bug[3],hoppers=new Bug[3]; readonly Transform[] sparks=new Transform[12]; readonly Vector3[] sparkAt=new Vector3[12];
        float hopWait=1;
        void CreateBugs()
        {
            Bug Hatchling(string name) { var b=new Bug{root=new GameObject(name).transform,phase=Roll(0,9),way=Roll(0,6.28f)}; b.root.SetParent(layers[0],false); b.root.gameObject.SetActive(false); return b; }
            void Quiet(Transform t) { t.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off; }
            for(int i=0;i<flutter.Length+moths.Length;i++)
            {
                bool moth=i>=flutter.Length; var b=Hatchling(moth?"Moth":"Butterfly"); var skin=Hide(moth?"Moth_color":"Butterfly"+(1+i%4)+"_color"); Statue(b.root,"Butterfly",skin,false);
                for(int j=0;j<2;j++) b.wing[j]=Statue(b.root,j==0?"ButterflyR":"ButterflyL",skin,false);
                b.root.localScale=Vector3.one*(moth?.72f:1.15f+.12f*(i%3)); if(moth) moths[i-flutter.Length]=b; else flutter[i]=b;
            }
            for(int i=0;i<darners.Length;i++) { int k=i%2; var b=darners[i]=Hatchling("Dragonfly"); Statue(b.root,"Darner",Hide("Darner"+(k+1)+"_color"),false); Quiet(b.wing[0]=Keep("Gauze",Critters.Gauze,Vector3.zero,b.root)); b.root.localScale=Vector3.one*1.3f; }
            for(int i=0;i<hoppers.Length;i++) { int k=i%3; var b=hoppers[i]=Hatchling("Grasshopper"); Quiet(Keep("Hopper "+k,()=>Critters.Hopper(k),Vector3.zero,b.root)); b.root.localScale=Vector3.one*1.3f; }
            var glow=new Model(); glow.Ball(0,0,0,.055f,.055f,.055f,0xf6ff8a);
            for(int i=0;i<sparks.Length;i++) { sparks[i]=Make("Firefly",glow,Vector3.zero,null,2); sparks[i].gameObject.SetActive(false); sparkAt[i]=new(9999,0,0); }
        }
        static bool Grassy(Vector3 at,float least) => Country.Inside(at.x,at.z) && Country.CreekDistance(at.x,at.z)>1.8f && Country.TownDistance(at.x,at.z)>0 && Country.Lush(at.x,at.z)>least;
        void DrawBugs(float light,Vector3 pos,float dt)
        {
            float now=Time.time; bool dry=Rain+Snow+DustLoad<.08f,warm=!ranch.Winter && dry,sunny=warm && light>.42f,dusk=warm && light<.35f;
            foreach(var b in flutter)
            {
                if(b.placed && (!sunny && Flat(b.at,pos)>6 || Flat(b.at,pos)>18)) { b.placed=false; b.root.gameObject.SetActive(false); }
                if(!b.placed) { if(!sunny) continue; var at=Ahead(pos,5,16); if(!Grassy(at,.46f)) continue; b.at=at; b.placed=true; b.root.gameObject.SetActive(true); }
                // They never fly straight for long, and settle on something now and then.
                b.wait-=dt; if(b.wait<-3.2f) b.wait=Roll(3,9); bool rest=b.wait<0 && b.wait>-2.6f && Flat(b.at,pos)>1.6f; b.phase+=dt*(rest?2.6f:17);
                if(!rest) { b.way+=dt*(Mathf.Sin(now*1.3f+b.phase*.05f)*2.6f+Mathf.Sin(now*3.7f+b.phase*.11f)*3.4f); b.at+=new Vector3(Mathf.Sin(b.way)*1.25f+.35f*Wind,0,Mathf.Cos(b.way)*1.25f)*dt; }
                float high=rest?.20f:.55f+.32f*Mathf.Sin(now*.9f+b.way)+.10f*Mathf.Sin(b.phase),y=Level(b.at)+high; b.at.y=Mathf.Lerp(b.at.y==0?y:b.at.y,y,1-Mathf.Exp(-dt*4));
                b.root.SetPositionAndRotation(b.at,Quaternion.Euler(rest?4:12,b.way*Mathf.Rad2Deg+180,Mathf.Sin(now*4+b.phase*.1f)*9)); float beat=rest?58+24*Mathf.Sin(b.phase):18+56*Mathf.Sin(b.phase);
                b.wing[0].localRotation=Quaternion.Euler(0,0,-beat); b.wing[1].localRotation=Quaternion.Euler(0,0,beat);
            }
            // Moths find whatever lamp is nearest, or the rancher's own.
            Vector4 lamp=default; bool lit=dusk; if(lit) { var from=pos.x<RanchLand.Edge+16?lanterns:streetLamps; int n=pos.x<RanchLand.Edge+16?lampCount:Mathf.Min(4,streetLamps.Length); float best=15; for(int i=0;i<n;i++) { float d=Flat(new(from[i].x,0,from[i].z),pos); if(d<best) { best=d; lamp=from[i]; } } }
            for(int i=0;i<moths.Length;i++)
            {
                var b=moths[i]; bool on=lit && (lamp!=default || i<2); if(b.root.gameObject.activeSelf!=on) b.root.gameObject.SetActive(on); if(!on) continue;
                var mid=lamp!=default?new Vector3(lamp.x,lamp.y+.05f,lamp.z):new Vector3(pos.x,Level(pos)+1.5f,pos.z); float a=now*(1.9f+i*.31f)+i*2.2f,r=(lamp!=default?.38f:.9f)+.24f*Mathf.Sin(now*2.3f+i*1.7f); b.phase+=dt*24;
                var to=mid+new Vector3(r*Mathf.Sin(a),.26f*Mathf.Sin(now*3.1f+i*2.9f),r*Mathf.Cos(a)); b.at=(b.at-to).sqrMagnitude>9?to:Vector3.Lerp(b.at,to,1-Mathf.Exp(-dt*7)); b.root.SetPositionAndRotation(b.at,Quaternion.Euler(0,a*Mathf.Rad2Deg,20*Mathf.Sin(now*5+i))); float beat=14+54*Mathf.Sin(b.phase+i);
                b.wing[0].localRotation=Quaternion.Euler(0,0,-beat); b.wing[1].localRotation=Quaternion.Euler(0,0,beat);
            }
            bool pond=Flat(pos,new(RanchLand.PondX,0,RanchLand.PondZ))<17,water=pond || Country.CreekDistance(pos.x,pos.z)<17;
            foreach(var b in darners)
            {
                bool on=sunny && water; if(b.root.gameObject.activeSelf!=on) { b.root.gameObject.SetActive(on); b.placed=false; } if(!on) continue;
                b.wait-=dt; if(!b.placed || Flat(b.at,pos)>24 || b.wait<0)
                {
                    b.wait=Roll(.7f,2.6f); float x=pos.x+Roll(-9,9); b.goal=pond?new Vector3(RanchLand.PondX+Roll(-4.8f,4.8f),0,RanchLand.PondZ+Roll(-3.8f,3.8f)):new Vector3(x,0,Country.CreekLine(x)+Roll(-2.4f,2.4f)); b.goal.y=Mathf.Max(0,SurfaceOf(b.goal))+Roll(.28f,.8f); if(!b.placed || Flat(b.at,pos)>24) b.at=b.goal; b.placed=true;
                }
                var gap=b.goal-b.at; if(gap.magnitude>.1f) { b.at+=gap*Mathf.Min(1,dt*3.6f); if(new Vector2(gap.x,gap.z).sqrMagnitude>.04f) b.way=Mathf.Atan2(gap.x,gap.z); }
                b.root.SetPositionAndRotation(b.at+Vector3.up*Mathf.Sin(now*3+b.phase)*.02f,Quaternion.Euler(0,b.way*Mathf.Rad2Deg+180,0)); b.wing[0].localScale=new(1,1+1.6f*Mathf.Sin(now*95+b.phase),1);
            }
            hopWait-=dt*Mathf.Clamp(pace/3.4f,0,2);
            if(hopWait<0 && warm && light>.12f)
            {
                hopWait=Roll(4,14); var at=pos+Quaternion.Euler(0,Roll(-65,65),0)*bearing*Roll(.9f,2.3f); var b=System.Array.Find(hoppers,h=>h.life<=0);
                if(b!=null && Grassy(at,.26f) && !Country.Blocked(at.x,at.z)) { at.y=Level(at)+.05f; b.at=at; b.life=1.3f; b.goal=Quaternion.Euler(0,Roll(-70,70),0)*bearing*Roll(1.8f,3.6f)+Vector3.up*Roll(2.4f,3.6f); b.root.gameObject.SetActive(true); Say(Cry.Tick,at); }
            }
            foreach(var b in hoppers)
            {
                if(b.life<=0) continue; b.life-=dt; float floor=Level(b.at); if(b.at.y>floor || b.goal.y>0) { b.goal.y-=dt*9.4f; b.at+=b.goal*dt; if(b.at.y<floor) { b.at.y=floor; b.goal=new(b.goal.x*.001f,0,b.goal.z*.001f); } }
                b.root.SetPositionAndRotation(b.at,Quaternion.LookRotation(-new Vector3(b.goal.x+.0001f,Mathf.Clamp(b.goal.y,-2,2)*.0f,b.goal.z))*Quaternion.Euler(b.goal.y*7,0,0)); if(b.life<=0) b.root.gameObject.SetActive(false);
            }
            for(int i=0;i<sparks.Length;i++)
            {
                float t=now*.23f+i*7.3f,glow=Mathf.Sin(now*(1.1f+i%5*.23f)+i*2.1f); float off=Flat(sparkAt[i],pos); if(dusk && (off>30 || glow<0 && off>21)) { var at=Ahead(pos,3,19); if(Grassy(at,.34f)) sparkAt[i]=at; }
                bool on=dusk && glow>-.15f && Flat(sparkAt[i],pos)<30; if(sparks[i].gameObject.activeSelf!=on) sparks[i].gameObject.SetActive(on); if(!on) continue;
                var p=sparkAt[i]+new Vector3(Mathf.Sin(t)*2.2f,0,Mathf.Cos(t*.8f)*2.2f); p.y=Level(p)+.65f+.45f*Mathf.Sin(t*1.7f); sparks[i].position=p; sparks[i].localScale=Vector3.one*((glow+.15f)*1.05f);
            }
        }

        // ---- Tumbleweeds, dust devils, footprints of dust, washing on the line and flags ----
        static readonly Vector3 windward=new Vector3(.973f,0,.23f);
        // Gusts cross the country in slow waves, a little like the ones Country.hlsl draws in the grass.
        public float Gust(Vector3 at) { float a=at.x*.973f+at.z*.23f,b=at.z*.973f-at.x*.23f; return Mathf.SmoothStep(0,1,Mathf.Clamp01((Country.Drift(a*.055f-Time.time*.55f+900,b*.035f+50,77)-.35f)*2)); }
        readonly Transform[] weeds=new Transform[4]; readonly Vector3[] weedAt=new Vector3[4]; readonly float[] weedHop=new float[4],weedFall=new float[4],weedWait=new float[4],weedRoll=new float[4];
        readonly Transform[] whirl=new Transform[20]; float devil,devilWait=26; Vector3 devilAt;
        readonly Transform[] steps=new Transform[12],rings=new Transform[6]; readonly float[] stepAge=new float[12],ringAge=new float[6],ringSize=new float[6]; int nextStep,nextRing; float stepped;
        Transform trout; float leap=-1,leapWait=6; Vector3 leapFrom,leapTo;
        Transform prairie,adrift;
        sealed class Cloth { public Transform root; public Mesh mesh; public Vector3[] rest,now; public bool flag; public float phase; }
        readonly System.Collections.Generic.List<Cloth> cloths=new();

        void CreateWeatherlings()
        {
            for(int i=0;i<weeds.Length;i++)
            {
                var m=new Model(); System.Numerics.Vector3 Twig() => System.Numerics.Vector3.Normalize(new(m.Rand(-1,1),m.Rand(-1,1),m.Rand(-1,1)))*m.Rand(.24f,.33f);
                for(int k=0;k<i;k++) Twig(); for(int k=0;k<52;k++) m.Rod(Twig(),Twig(),.014f,.009f,k%2==0?0xa87d49:0xc79c5e,4);
                weeds[i]=Make("Tumbleweed",m,Vector3.zero); weeds[i].localScale=Vector3.one*(.8f+.22f*i); weeds[i].gameObject.SetActive(false); weedWait[i]=8+i*32; weedAt[i]=new(9999,0,0);
            }
            for(int i=0;i<whirl.Length;i++) { whirl[i]=Puff("Dust devil",i%3==0?0xd9ae78:0xe6c491); whirl[i].gameObject.SetActive(false); }
            for(int i=0;i<steps.Length;i++) { steps[i]=Puff("Footfall",0xe3c08d); steps[i].gameObject.SetActive(false); }
            for(int i=0;i<rings.Length;i++) { rings[i]=Keep("Ripple",Critters.Ring,Vector3.zero); rings[i].GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off; rings[i].gameObject.SetActive(false); }
            var fish=new Model(); fish.Put(Kit.Trout,System.Numerics.Vector3.Zero,0,System.Numerics.Vector3.One,0x8a8464); trout=Make("Trout",fish,Vector3.zero); trout.gameObject.SetActive(false);
            // Washing.
            for(int i=-2;i<=2;i++) { int dye=i%2==0?0xffe6af:i==1?0x317372:0xa53d2b,hem=dye==0xffe6af?0x317372:0xffe6af; float h=1.919f+.032f*i*i; Hang(layers[0],new(-11.82f+i*.74f,h-.01f,5),.54f,.86f,8,9,(u,v)=>v>.84f && v<.93f?hem:dye,false,i*1.3f); }
            foreach(var kind in new[]{Kind.School,Kind.Depot})
            {
                var l=Town.Lots[Town.Index(kind)]; var (x,z)=l.At(l.w/2+(kind==Kind.Depot?-.6f:1.3f),kind==Kind.Depot?-1.2f:.4f); float foot=kind==Kind.Depot?.35f:0; var town=layers[(int)Place.Town]; var pole=new Model(); pole.Post(0,0,0,5.6f,.055f,0xe9e2d2,8,.7f); pole.Ball(0,5.66f,0,.075f,.075f,.075f,0xd9a63c); pole.Post(0,0,0,.25f,.11f,0x7a6a5a,8);
                Make("Flagpole",pole,new(x,foot,z),town);
                // Thirteen stripes, and stars in rows on the blue.
                Hang(town,new(x+.05f,foot+5.5f,z),1.75f,1.0f,18,13,(u,v)=>u<.42f && v<.538f?((int)(u*18)%2==0 && (int)(v*13)%2==0 && u>.03f?0xf2ede0:0x2f3f63):(int)(v*13)%2==0?0xa83a38:0xeee7d8,true,x);
            }
            // Loose leaves, and the grass itself, are drawn round the rancher by the graphics card.
            adrift=Scattering("Drift",340,0); prairie=Turf();
        }
        void Hang(Transform parent,Vector3 at,float wide,float tall,int across,int along,System.Func<float,float,int> color,bool flag,float phase)
        {
            int cells=across*along; var c=new Cloth{rest=new Vector3[cells*4],now=new Vector3[cells*4],flag=flag,phase=phase}; var paint=new Color32[cells*4]; var tri=new int[cells*6];
            for(int j=0,k=0;j<along;j++) for(int i=0;i<across;i++,k++)
            {
                int rgb=color((i+.5f)/across,(j+.5f)/along); for(int q=0;q<4;q++) { c.rest[k*4+q]=new((i+(q is 1 or 2?1:0))/(float)across,(j+(q>1?1:0))/(float)along,0); paint[k*4+q]=new((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,Model.Soft); }
                int v=k*4,t=k*6; tri[t]=v; tri[t+1]=v+1; tri[t+2]=v+2; tri[t+3]=v; tri[t+4]=v+2; tri[t+5]=v+3;
            }
            for(int i=0;i<c.rest.Length;i++) c.rest[i]=new(c.rest[i].x*wide,c.rest[i].y*tall,0);
            c.mesh=new Mesh{name="Cloth",hideFlags=HideFlags.DontSave}; c.mesh.MarkDynamic(); c.mesh.vertices=c.rest; c.mesh.colors32=paint; c.mesh.triangles=tri; meshes.Add(c.mesh);
            c.root=Stand(flag?"Flag":"Washing",c.mesh,parent,at); c.mesh.bounds=new(Vector3.zero,Vector3.one*(wide+tall)*2); cloths.Add(c);
        }
        void Ruffle(Cloth c)
        {
            var at=c.root.position; float blow=.30f+.35f*Wind+.75f*Gust(at),t=Time.time*(c.flag?5.2f:2.3f)+c.phase;
            for(int i=0;i<c.rest.Length;i++)
            {
                var p=c.rest[i]; float u=p.x,v=p.y;
                if(c.flag)
                {
                    // Streams out along the wind and sags when it drops.
                    float hang=Mathf.Clamp01(1.05f-blow)*.95f,wave=Mathf.Sin(u*4.6f-t+v*.7f)*.15f*Mathf.Min(1,u*1.3f)*(.5f+blow*.7f),side=u*Mathf.Cos(hang);
                    c.now[i]=new(side*.973f-wave*.23f,-v-u*Mathf.Sin(hang)*.85f+Mathf.Sin(u*3.1f-t*.8f)*.03f*u,side*.23f+wave*.973f);
                }
                else { float free=v*v,push=(blow*.42f+.10f*Mathf.Sin(t+u*2)*blow)*free,rip=Mathf.Sin(u*9+t*1.7f)*.035f*v*(.6f+blow); c.now[i]=new(u-.27f+push*.25f,-v+push*.32f,push+rip); }
            }
            c.mesh.vertices=c.now; c.mesh.RecalculateNormals();
        }

        void Splash(Vector3 at,float size) { int i=nextRing++%rings.Length; at.y=(Country.CreekDistance(at.x,at.z)<3?Country.CreekTop:RanchLand.PondTop)+.012f; rings[i].position=at; ringAge[i]=1; ringSize[i]=size; rings[i].gameObject.SetActive(true); }
        void DrawAdrift(float light,Vector3 pos,float dt)
        {
            bool dry=Rain+Snow<.05f && !ranch.Winter; float blow=Gust(pos);
            for(int i=0;i<weeds.Length;i++)
            {
                if(Flat(weedAt[i],pos)>46 || !weeds[i].gameObject.activeSelf)
                {
                    if(weeds[i].gameObject.activeSelf) weeds[i].gameObject.SetActive(false); weedWait[i]-=dt; if(weedWait[i]>0 || !dry) continue;
                    var from=pos-windward*Roll(20,36)+new Vector3(-.23f,0,.973f)*Roll(-17,17); if(!Open(from,true) || Country.Lush(from.x,from.z)>.8f) continue; weedAt[i]=from; weeds[i].gameObject.SetActive(true); weedWait[i]=Roll(30,100); weedHop[i]=0; weedFall[i]=2;
                }
                float gust=Gust(weedAt[i]),speed=1.7f+3.6f*gust+4*Wind; var way=windward; var next=weedAt[i]+way*speed*dt; if(!dry) speed*=.3f;
                for(int k=1;k<6 && (Country.Blocked(next.x+way.x*.3f,next.z+way.z*.3f) || Country.RanchDistance(next.x,next.z)<=0 && RanchLand.Shore(next.x,next.z)<1.1f);k++) { way=Quaternion.Euler(0,(k%2==0?1:-1)*k*24,0)*windward; next=weedAt[i]+way*speed*dt; }
                if(Country.Blocked(next.x,next.z) || !Country.Inside(next.x,next.z)) { weedAt[i]=new(9999,0,0); continue; }
                weedAt[i]=next; weedFall[i]-=dt*7; weedHop[i]+=weedFall[i]*dt; if(weedHop[i]<0) { weedHop[i]=0; weedFall[i]=Roll(.6f,1.5f)*(1+speed*.22f); }
                float r=.30f*weeds[i].localScale.x; weedRoll[i]+=speed*dt/r*Mathf.Rad2Deg*.8f; weeds[i].position=OnGround(next.x,next.z,r+weedHop[i]); weeds[i].rotation=Quaternion.LookRotation(way)*Quaternion.Euler(weedRoll[i],i*50,0);
            }
            // A dust devil gets up now and then on bare ground in the heat of the day.
            if(devil<=0) { devilWait-=dt; if(devilWait<0 && dry && light>.6f) { var at=Ahead(pos,20,38); if(Open(at,true) && Country.Lush(at.x,at.z)<.5f) { devilAt=at; devil=13; devilWait=Roll(50,110); } } }
            if(devil>0)
            {
                devil-=dt; devilAt+=(windward*1.9f+new Vector3(Mathf.Sin(Time.time*.7f),0,Mathf.Cos(Time.time*.9f))*1.6f)*dt; float strength=Mathf.Clamp01((13-devil)/2)*Mathf.Clamp01(devil/3)*(Country.Blocked(devilAt.x,devilAt.z)?.3f:1);
                for(int i=0;i<whirl.Length;i++) { float up=Mathf.Repeat(i/(float)whirl.Length+Time.time*.16f,1),a=Time.time*(6.5f-3*up)+i*2.4f,r=.22f+1.15f*up*up; whirl[i].gameObject.SetActive(devil>0); whirl[i].position=OnGround(devilAt.x,devilAt.z,.1f+up*4.6f)+new Vector3(r*Mathf.Sin(a)+.5f*up*Mathf.Sin(Time.time*1.3f),0,r*Mathf.Cos(a)); whirl[i].localScale=Vector3.one*(.55f+1.25f*up); Fade(whirl[i],strength*.62f*(1-up*.75f)); }
            }
            Walk(pos,dt,dry);
            for(int i=0;i<steps.Length;i++) { if(stepAge[i]<=0) continue; stepAge[i]-=dt*1.5f; if(stepAge[i]<=0) { steps[i].gameObject.SetActive(false); continue; } steps[i].position+=(Vector3.up*.32f+windward*(.2f+blow*.5f))*dt; steps[i].localScale=Vector3.one*(.78f-.52f*stepAge[i]); Fade(steps[i],stepAge[i]*.42f); }
            for(int i=0;i<rings.Length;i++) { if(ringAge[i]<=0) continue; ringAge[i]-=dt*1.1f; float s=(1-ringAge[i])*ringSize[i]+.06f; rings[i].localScale=new(s,1,s); if(ringAge[i]<=0) rings[i].gameObject.SetActive(false); }
            Leap(pos,dt);
            foreach(var c in cloths) if(Flat(c.root.position,pos)<70) Ruffle(c);
            var eye=pos+Vector3.ProjectOnPlane(camera.transform.forward,Vector3.up).normalized*9; prairie.position=new(eye.x,Level(pos),eye.z); adrift.position=new(pos.x,Level(pos),pos.z);
            Shader.SetGlobalVector("_Feet",new(pos.x,pos.z,riding?1.35f:.85f,ranch.Winter?0:ranch.SeasonIndex==0?1:ranch.SeasonIndex==1?.62f:.22f)); bool clear=!gridLines || !gridLines.gameObject.activeSelf; adrift.gameObject.SetActive(clear && Rain+Snow<.3f);
        }
        void Walk(Vector3 pos,float dt,bool dry)
        {
            if(riding || jump.airborne || pace<.6f) return; stepped+=pace*dt; float length=pace>5.6f?1.39f:pace>4.2f?1.18f:1.01f; if(stepped<length) return; stepped%=length;
            float d=Country.CreekDistance(pos.x,pos.z),ground=Country.Ground(pos.x,pos.z); bool wet=d<2 && ground<-.2f,boards=!wet && ground-Country.Lie(pos.x,pos.z)>.04f; float lush=boards || wet?0:Country.Lush(pos.x,pos.z); if(Country.Ranch(pos.x,pos.z)) lush*=.5f; if(Country.Bare(pos.x,pos.z)<0) lush=0;
            Say(Cry.Step,pos,wet?3:boards?2:ranch.Winter?4:lush>.42f?1:0); if(wet) { Splash(pos,.75f); return; }
            if(!dry || boards || lush>.42f || pace<5.4f) return; int i=nextStep++%steps.Length; stepAge[i]=1; steps[i].position=pos+Vector3.up*(ground+.07f)-bearing*.15f+new Vector3(bearing.z,0,-bearing.x)*(i%2==0?.12f:-.12f); steps[i].gameObject.SetActive(true);
        }
        void Leap(Vector3 pos,float dt)
        {
            if(leap<0)
            {
                bool pond=Flat(pos,new(RanchLand.PondX,0,RanchLand.PondZ))<18; if(!pond && Country.CreekDistance(pos.x,pos.z)>15 || ranch.Winter) return; leapWait-=dt; if(leapWait>0) return; leapWait=Roll(16,50);
                float x=pos.x+Roll(-9,9); leapFrom=pond?new(RanchLand.PondX+Roll(-2.6f,2.6f),RanchLand.PondTop,RanchLand.PondZ+Roll(-1.6f,1.6f)):new(x,Country.CreekTop,Country.CreekLine(x)+Roll(-.5f,.5f)); leapTo=leapFrom+new Vector3(Roll(0,1)<.5f?-.95f:.95f,0,Roll(-.2f,.2f)); if(!pond) leapTo.z=Country.CreekLine(leapTo.x)+Roll(-.4f,.4f);
                leap=0; Splash(leapFrom,.7f); Say(Cry.Splash,leapFrom); trout.gameObject.SetActive(true);
            }
            leap+=dt/.72f; var way=leapTo-leapFrom; way.y=0; float rise=4*leap*(1-leap)*.62f,slope=(1-2*leap)*62; trout.SetPositionAndRotation(Vector3.Lerp(leapFrom,leapTo,leap)+Vector3.up*(rise-.06f),Quaternion.LookRotation(-way)*Quaternion.Euler(slope,0,0));
            if(leap>=1) { leap=-1; trout.gameObject.SetActive(false); Splash(leapTo,.95f); }
        }

        // A cloud of numbered specks. The shader decides where each one is.
        Transform Scattering(string shader,int count,int seed)
        {
            var random=new System.Random(4242+seed); float Next() => (float)random.NextDouble(); var at=new Vector3[count*4]; var uv=new Vector2[count*4]; var tri=new int[count*6];
            for(int i=0;i<count;i++) { int v=i*4,t=i*6; at[v]=at[v+1]=at[v+2]=at[v+3]=new(Next(),Next(),Next()); uv[v]=new(-1,-1); uv[v+1]=new(-1,1); uv[v+2]=new(1,1); uv[v+3]=new(1,-1); tri[t]=v; tri[t+1]=v+1; tri[t+2]=v+2; tri[t+3]=v; tri[t+4]=v+2; tri[t+5]=v+3; }
            var mesh=new Mesh{name=shader,hideFlags=HideFlags.DontSave}; mesh.vertices=at; mesh.uv=uv; mesh.triangles=tri; return Spread(mesh,shader,60);
        }
        const int Clumps=7600;
        // Each photograph in Wild/Prairie_leaf: half its width and its height, as parts of its square, and how bright it is.
        static readonly (float wide,float tall,float bright)[] tufts=
        {
            (.480f,.821f,.284f),(.458f,.960f,.281f),(.480f,.824f,.276f),(.480f,.806f,.272f),(.480f,.918f,.258f),(.471f,.960f,.272f),(.480f,.877f,.254f),(.411f,.960f,.254f),
            (.480f,.479f,.079f),(.480f,.681f,.078f),(.402f,.960f,.091f),(.423f,.960f,.091f),(.480f,.391f,.122f),(.480f,.539f,.112f),(.480f,.668f,.116f),(.480f,.691f,.124f)
        };
        // Clumps of three crossed photographs. Every fourth also carries a flower that only opens where flowers grow.
        Transform Turf()
        {
            var random=new System.Random(1881); float Next() => (float)random.NextDouble(); var at=new System.Collections.Generic.List<Vector3>(); var uv=new System.Collections.Generic.List<Vector4>(); var map=new System.Collections.Generic.List<Vector3>(); var tri=new System.Collections.Generic.List<int>();
            void Card(Vector3 seed,int cell,float a,float own,float lift)
            {
                var (wide,tall,bright)=tufts[cell]; float x0=cell%4*.25f+.125f,y0=(3-cell/4)*.25f+.0025f; int v=at.Count;
                foreach(var (side,up) in new[]{(-1f,0f),(1f,0f),(1f,1f),(-1f,1f)}) { at.Add(seed); uv.Add(new(side*wide/tall,up+lift,a,own)); map.Add(new(x0+side*wide*.25f,y0+up*tall*.25f,bright)); }
                tri.AddRange(new[]{v,v+1,v+2,v,v+2,v+3});
            }
            for(int c=0;c<Clumps;c++)
            {
                var seed=new Vector3(Next(),Next(),Next()); float a=Next()*6.2832f,own=Next(); int kind=(int)(Next()*12);
                for(int k=0;k<3;k++) Card(seed,k==0?kind:kind^1,a+k*2.0944f,own,0);
                if(c%4!=0) continue;
                a=Next()*6.2832f; own=Next(); kind=12+(int)(Next()*4); for(int k=0;k<2;k++) Card(seed,kind,a+k*1.5708f,own,2);
            }
            var mesh=new Mesh{name="Prairie grass",hideFlags=HideFlags.DontSave,indexFormat=IndexFormat.UInt32}; mesh.SetVertices(at); mesh.SetUVs(0,uv); mesh.SetUVs(1,map); mesh.SetTriangles(tri,0,false);
            var field=Spread(mesh,"Turf",64); field.GetComponent<MeshRenderer>().sharedMaterial.SetTexture("_BaseMap",Wild("Prairie_leaf")); return field;
        }
        Transform Spread(Mesh mesh,string shader,float wide)
        {
            mesh.bounds=new(Vector3.zero,Vector3.one*wide); mesh.UploadMeshData(true); meshes.Add(mesh); var mat=new Material(Resources.Load<Shader>(shader)){hideFlags=HideFlags.DontSave}; materials.Add(mat);
            var obj=new GameObject(shader); obj.transform.SetParent(layers[0],false); obj.AddComponent<MeshFilter>().sharedMesh=mesh; var r=obj.AddComponent<MeshRenderer>(); r.sharedMaterial=mat; r.shadowCastingMode=ShadowCastingMode.Off; return obj.transform;
        }
    }
}
