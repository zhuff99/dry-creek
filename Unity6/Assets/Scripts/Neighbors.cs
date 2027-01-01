using UnityEngine;

namespace DryCreek
{
    // The people of the town as you see them. The jointed figures from before still keep the time, find the seats and work
    // out where busy hands go, unseen. These bodies walk, talk and sit the way people were recorded doing it.
    public sealed partial class RanchView
    {
        readonly ResourceRequest[] coming=new ResourceRequest[Passersby.Everyone.Length];
        // Pictures and shapes are fetched in the background, long before anybody is close enough to see.
        void SendForFolk() { for(int i=0;i<coming.Length;i++) { var p=Passersby.Everyone[i]; if(!p.dog) coming[i]=Resources.LoadAsync<Performer>("People/Folk/"+(p.body??p.name)); } }

        void Embody(Folk f,int i)
        {
            var p=Passersby.Everyone[i]; f.old=f.root.GetComponentsInChildren<Renderer>(true);
            f.person=Human.Create(coming[i]?.asset as Performer,f.root,(p.child?.90f:Stature)/Grown(p)); if(f.person==null) return; if(p.body!=null) f.person.Tint(p.tint);
            Swap(f,human==null || human.Shown);
        }
        bool Lifelike => human==null || human.Shown;
        // From heel to crown indoors, for finding them a place on the pillow.
        static float Height(Townsfolk.Person p) => 1.02f*(p.child?1.44f*.90f:(p.dress?1.74f:1.81f)*Stature);
        // Some come with a cap of their own.
        static bool OwnHat(Folk f) => f.root.name is "Walter Pike" or "Elias Boone";
        // There is no hair under this one.
        bool NeverBareheaded(Folk f) => Lifelike && !f.asleep && f.root.name is "Tobias Reed" or "Miner";
        static void Swap(Folk f,bool real)
        {
            f.person.Shown=real; foreach(var r in f.old) if(r && r.transform!=f.hat) r.forceRenderingOff=real;
            if(!f.hat) return;
            // A hat stays whole when somebody walks between you and the camera, the same as the head in it.
            if(real) { var whole=new MaterialPropertyBlock(); whole.SetFloat("_Open",.001f); f.hat.GetComponent<Renderer>().SetPropertyBlock(whole); } else f.hat.GetComponent<Renderer>().SetPropertyBlock(null);
            f.hat.GetComponent<Renderer>().forceRenderingOff=real && OwnHat(f); f.hat.SetParent(real?f.person.Crown:f.head,false);
            if(real) Fit(f.hat,f.hat.GetComponent<MeshFilter>().sharedMesh,f.person); else { f.hat.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity); f.hat.localScale=Vector3.one; }
        }

        void Enact(Folk f,Townsfolk.Now n,int i,bool walking,bool watch,bool listening,float covered,float far,Vector3 you,float dt,bool reset)
        {
            var h=f.person; if(h==null || !h.Shown) return;
            // Far away, every few frames is plenty.
            f.held+=dt; f.due+=covered; int skip=reset || dt<=0?1:far<26?1:far<55?2:4; if((Time.frameCount+i)%skip!=0) return;
            dt=f.held; covered=f.due; f.held=f.due=0;
            bool bed=f.asleep,sits=f.seated,saying=listening && i==speaking && wordsLeft>0 && !bed; f.idle-=dt;
            if(saying && phrase<.05f) f.talks++;
            string act=walking?null:bed?"idle":sits?(n.act is Act.Sit?"sit":"table"):saying?(f.talks%3==0?"talk1":f.talks%3==1?"talk2":"talk3"):listening?"listen":n.act switch
            {
                Act.Work=>i%2==0 || !f.person.Gentle?"work":"busy",Act.Read=>"read",Act.Drink=>"drink",Act.Play=>Mathf.Repeat(f.clock,7)<2.6f?"wave":"look",
                Act.Chat=>Mathf.Repeat(Time.time*.14f+(Passersby.Everyone[i].with>=0?.5f:0)+i*.37f*(Passersby.Everyone[i].with>=0?0:1),1)<.5f?i%3==0?"talk1":i%3==1?"talk2":"talk3":"listen",
                Act.Stand=>Mathf.Repeat(f.clock+i*2.3f,17)<4.4f?"look":"idle",_=>"idle"
            };
            h.Undress(bed); h.Do(act,Mathf.Repeat(i*3.7f+f.talks*5.3f,11)); h.Travel(dt>0 && walking?Mathf.Min(covered/dt,2.6f):0,covered,reset?0:dt);

            // Sweeping, sawing and the piano were never recorded, so the hands go where the old figure has them.
            bool own=!walking && !bed && (n.act is Act.Sweep or Act.Hammer or Act.Saw or Act.Tend or Act.Eat or Act.Piano or Act.Preach || sits && (n.act is Act.Drink or Act.Read || saying));
            f.hands=reset?own?1:0:Mathf.MoveTowards(f.hands,own?1:0,dt*3.2f); float busy=Smooth(f.hands); var facing=f.root.rotation; float size=f.root.lossyScale.x;
            if(sits) h.Sit(f.rig.pelvis.position+Vector3.up*(SeatLift*size),f.root.position.y);
            else if(!bed && far<30 && place==Place.Ranch) h.Stand((x,z)=>Country.Ground(x,z),f.root.position.y,0);
            if(busy>0 && sits && (n.act is Act.Eat or Act.Drink) && !saying)
            {
                // From the plate to the mouth and back.
                float t=f.clock,bite=n.act is Act.Eat?Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Sin(t*1.15f)*1.5f)):Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Sin(t*.47f)*3.2f-1.9f)); var ahead=-f.root.forward; var right=-f.root.right;
                var chest=(h.shoulder[0].position+h.shoulder[1].position)*.5f; var mouth=h.head.position+ahead*(.19f*size)-Vector3.up*(.075f*size);
                for(int k=0;k<2;k++)
                {
                    float s=k==0?1:-1; var plate=chest+ahead*((.37f+(k==0?.02f*Mathf.Sin(t*3.1f):0))*size)+right*(s*.13f*size); plate.y=f.root.position.y+.86f; var to=k==0?Vector3.Lerp(plate,mouth+right*.05f*size,bite)+ahead*(.05f*Mathf.Sin(bite*Mathf.PI)):plate;
                    h.Hand(k,to,right*(s*.8f)-Vector3.up,busy); h.Close(k,busy*(k==0?.85f:.35f));
                }
            }
            else if(busy>0)
            {
                h.Lean(Quaternion.Slerp(Quaternion.identity,f.rig.chest.rotation*Quaternion.Inverse(facing),busy*(sits?.38f:.75f)));
                var shift=(h.shoulder[0].position+h.shoulder[1].position-f.arms[0].position-f.arms[1].position)*.5f; var right=-f.root.right;
                for(int k=0;k<2;k++) { h.Hand(k,f.rig.hand[k].position+shift,right*(k==0?.7f:-.7f)-Vector3.up,busy); h.Close(k,busy*(n.act is Act.Piano or Act.Preach?.15f:.8f)); }
            }
            // They turn their heads to whoever is talking to them, as far as a neck goes.
            f.look=reset?watch?1:0:Mathf.MoveTowards(f.look,watch && !bed?1:0,dt*2.6f);
            if(f.look>0)
            {
                var ahead=-f.root.forward; var to=you+Vector3.up*(EyeLine+(place==Place.Ranch?Country.Ground(you.x,you.z):0))-h.head.position; if(watch) f.toward=Vector3.RotateTowards(ahead,to.normalized,1.05f,0);
                h.Look(f.toward,Smooth(f.look)*.8f);
            }
            float syllable=saying?Syllable:0;
            if(far<30) h.Face(bed?1:Blinking(f.clock+i*1.37f)?1:0,syllable,f.accent);
            if(f.hat && !OwnHat(f)) h.Cover(f.hat);
        }
        // Whoever keeps the store, the workshop or the smithy, behind their counter.
        readonly Transform[] clerk=new Transform[9]; readonly Human[] counter=new Human[9]; float shopClock; int remarks;
        void DrawClerk(Vector3 you,float dt)
        {
            int k=(int)place; var old=clerk[k]; if(!old) return;
            int who=MainStreet.Keeper(place); var h=counter[k];
            if(h==null && Lifelike) { var stand=new GameObject("Keeper").transform; stand.SetParent(old.parent,false); stand.localPosition=new(0,.14f,old.localPosition.z); h=counter[k]=Human.Create(coming[who]?.asset as Performer,stand,Stature*1.03f); }
            bool real=h!=null && Lifelike; old.GetComponent<Renderer>().forceRenderingOff=real; if(h==null) return; h.Shown=real; if(!real) return;
            bool saying=speaking==who && wordsLeft>0; if(saying && phrase<.05f) remarks++;
            shopClock+=dt; phrase+=dt; wordsLeft=Mathf.Max(0,wordsLeft-dt);
            var gap=you-h.root.position; gap.y=0; bool near=gap.magnitude<3.4f;
            h.Do(saying?"talk"+(1+remarks%3):near?"idle":Mathf.Repeat(shopClock,19)<11?"work":"look",remarks*5.3f%11); h.Travel(0,0,dt);
            if(near) h.Look((you+Vector3.up*EyeLine-h.head.position).normalized,.8f);
            h.Face(Blinking(shopClock)?1:0,saying?Syllable:0,0);
        }
        float Syllable => Mathf.Clamp01(Mathf.Min(phrase*7,wordsLeft*4))*Mathf.Clamp01(.42f+.62f*Mathf.Sin(phrase*19)+.34f*Mathf.Sin(phrase*11.3f+1));

        // Head and shoulders of somebody from town, or nothing when they are drawn the old way.
        internal Texture2D Portrait(int who,int wide,int tall)
        {
            if(!Lifelike || who<0 || who>=coming.Length || coming[who]==null) return null;
            var stand=new GameObject("Sitter").transform; stand.SetParent(root,false); stand.position=new(0,-60,0); var p=Townsfolk.All[who];
            var h=Human.Create(coming[who].asset as Performer,stand,1); if(h==null) { UnityEngine.Object.Destroy(stand.gameObject); return null; }
            h.Do("idle",2); h.Travel(0,0,0); h.Face(0,0,.3f); var look=Townsfolk.Looks[who];
            if(look.hat!=Townsfolk.Hat.None && !(p.name is "Walter Pike" or "Elias Boone")) { var hat=Stand("Hat",Stock("Folk "+who+" hat",()=>Figures.Hat(look)),h.Crown,Vector3.zero,5); Fit(hat,hat.GetComponent<MeshFilter>().sharedMesh,h); h.Cover(hat); }
            foreach(var r in stand.GetComponentsInChildren<Renderer>()) { r.gameObject.layer=RanchGame.PhotoLayer; if(r is SkinnedMeshRenderer) foreach(var m in r.sharedMaterials) m.SetFloat("_Mode",5); }
            var lens=new GameObject("Portrait camera").AddComponent<Camera>(); lens.enabled=false; lens.orthographic=true; lens.orthographicSize=.27f; lens.cullingMask=1<<RanchGame.PhotoLayer; lens.clearFlags=CameraClearFlags.SolidColor; lens.backgroundColor=new Color(.70f,.55f,.39f,1); lens.allowHDR=false; lens.nearClipPlane=.1f; lens.farClipPlane=6;
            var at=h.head.position+Vector3.up*.075f; var from=Quaternion.Euler(0,24,0)*Vector3.back; lens.transform.SetPositionAndRotation(at+from*3,Quaternion.LookRotation(-from));
            var plate=RenderTexture.GetTemporary(wide,tall,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,4); lens.targetTexture=plate; lens.Render();
            var was=RenderTexture.active; RenderTexture.active=plate; var photo=new Texture2D(wide,tall,TextureFormat.RGBA32,true){name="Portrait",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp}; photo.ReadPixels(new Rect(0,0,wide,tall),0,0); photo.Apply(true); RenderTexture.active=was;
            lens.targetTexture=null; RenderTexture.ReleaseTemporary(plate); h.Dispose(); UnityEngine.Object.Destroy(lens.gameObject); stand.gameObject.SetActive(false); UnityEngine.Object.Destroy(stand.gameObject); return photo;
        }

        const float EyeLine=1.55f; internal static float SeatLift=0;
        internal Human Neighbor(int who) => folk[who]?.person;
    }
}
