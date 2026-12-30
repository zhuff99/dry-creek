using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static DryCreek.Model;

namespace DryCreek
{
    public sealed partial class RanchView : IDisposable
    {
        readonly Camera camera;
        readonly Light sun;
        readonly Transform root, player, body, held, rotor;
        readonly Transform[] arms = new Transform[2], legs = new Transform[2], smoke = new Transform[7];
        readonly Transform[] highlights = new Transform[3];
        readonly List<Material> materials = new();
        readonly List<Mesh> meshes = new();
        readonly Dictionary<Plot,Transform> tiles = new();
        readonly Transform well, tracer, scratches;
        readonly Transform[] ghost=new Transform[6];
        readonly MaterialPropertyBlock hurt=new();
        readonly MeshRenderer[] avatar;
        float pulse;
        readonly RanchState ranch;
        readonly Vector4[] lanterns=new Vector4[16];
        int lampCount;
        public Transform World => root;
        float flash;
        float yaw, pitch = 37, distance = 19, phase, swipe;
        Vector3 center;
        public Vector3 Forward => Quaternion.Euler(0,yaw,0)*Vector3.forward;
        public Vector3 Right => Quaternion.Euler(0,yaw,0)*Vector3.right;
        public static Vector3 Spot(Plot p) => new(p.x,0,p.z);

        public RanchView(Camera cam, RanchState state, bool preview=false)
        {
            ranch=state;
            camera=cam;
            sun=UnityEngine.Object.FindAnyObjectByType<Light>();
            var shader=Resources.Load<Shader>("Frontier");
            for(int i=0;i<5;i++)
            {
                var mat=new Material(shader){hideFlags=HideFlags.DontSave};
                mat.SetFloat("_Mode",i);
                materials.Add(mat);
            }
            root=new GameObject("Dry Creek  /  ranch").transform;
            if(preview) root.gameObject.hideFlags=HideFlags.HideAndDontSave;
            CreatePlaces();
            ranch.FindPastures();
            CreatePastureView();
            Make("High desert",Frontier.Landscape(),Vector3.zero);
            house=Make("Farmhouse",Frontier.House(state.housePaint,state.expanded),Vector3.zero);
            CreateChips();
            var water=new Model();
            water.Box(0,-.23f,10.5f,128,.08f,5.1f,0x359999);
            for(int i=0;i<48;i++)
            {
                Vector3 Shore(int step)
                {
                    float angle=step*Mathf.PI/24;
                    float scale=1+.033f*Mathf.Cos(5*angle);
                    return new(RanchLand.PondX+4.65f*scale*Mathf.Cos(angle),.036f,
                        RanchLand.PondZ+3.48f*scale*Mathf.Sin(angle));
                }
                var a=Shore(i); var b=Shore(i+1);
                water.Tri(P(RanchLand.PondX,.036f,RanchLand.PondZ),P(b.x,b.y,b.z),P(a.x,a.y,a.z),0x359999);
            }
            Make("Dry Creek",water,Vector3.zero,null,1);
            rotor=Make("Windmill",Frontier.Rotor(),new(6,4.71f,3.87f));
            well=Make("Well",Frontier.Well(state.well),new(3.45f,0,2.23f));
            var bullet=new Model();
            bullet.Box(0,0,.5f,.028f,.028f,1,0xffda83);
            tracer=Make("Shot",bullet,Vector3.zero,null,2);
            tracer.gameObject.SetActive(false);
            foreach(var p in state.plots) Refresh(p);
            scratches=Make("Claw marks",new Model(),new(-4.6f,0,2.385f));
            Damage(state.damage); Lamps();
            player=new GameObject("Rancher").transform;
            player.SetParent(root,false);
            body=Make("Cowboy",FarmModels.Body(),Vector3.zero,player);
            for(int i=0;i<2;i++)
            {
                arms[i]=Make("Sleeve",FarmModels.Limb(true),new((2*i-1)*.315f,.955f,0),body);
                legs[i]=Make("Boot",FarmModels.Limb(false),new((2*i-1)*.124f,.581f,0),player);
            }
            held=Make("In hand",FarmModels.Held(Tool.Hoe,false),new(0,-.43f,0),arms[0]);
            avatar=player.GetComponentsInChildren<MeshRenderer>();
            for(int i=0;i<ghost.Length;i++)
            {
                if(i+1==(int)Piece.Foundation) continue;
                var model=FarmModels.Tile(new Plot{piece=(Piece)(i+1)});
                ghost[i]=Make("Preview",model,Vector3.zero,null,3);
                ghost[i].gameObject.SetActive(false);
            }
            for (int i=0;i<smoke.Length;i++)
            {
                var puff=new Model();
                puff.Rock(0,0,0,.14f,.14f,.14f,0xe6cbb4,6);
                smoke[i]=Make("Chimney",puff,Vector3.zero);
            }
            for(int i=0;i<highlights.Length;i++)
            {
                var cursor=new Model();
                for(int s=-1;s<=1;s+=2)
                for(int f=-1;f<=1;f+=2)
                {
                    cursor.Box(.46f*s,.153f,.34f*f,.048f,.026f,.28f,0xffdf7c);
                    cursor.Box(.34f*s,.153f,.46f*f,.28f,.026f,.048f,0xffdf7c);
                }
                highlights[i]=Make("Work area",cursor,Vector3.zero,null,2);
                highlights[i].gameObject.SetActive(false);
            }
            if(!preview)
            {
                camera.fieldOfView=35;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.farClipPlane=100;
                sun.shadows=LightShadows.Soft;
                sun.useColorTemperature=false;
            }
            ResetCamera(Vector3.zero);
            Draw(state,Vector3.zero,Vector3.back,false,false,0,preview);
        }

        static void Fill(Mesh mesh, Model model)
        {
            mesh.Clear();
            if(model.points.Count==0) return;
            var v=new Vector3[model.points.Count];
            var colors=new Color32[v.Length];
            var triangles=new int[v.Length];
            for(int i=0;i<v.Length;i++)
            {
                var p=model.points[i];
                int rgb=model.colors[i/3];
                colors[i]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                v[i]=new Vector3(p.X,p.Y,p.Z);
                triangles[i]=i;
            }
            mesh.indexFormat=v.Length>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices=v; mesh.colors32=colors; mesh.triangles=triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        public Transform Make(string name, Model model, Vector3 pos, Transform parent=null, int mode=0)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(parent ? parent : layers[0],false);
            obj.transform.localPosition=pos;
            var mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave};
            Fill(mesh,model);
            meshes.Add(mesh);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=materials[mode];
            if(mode!=0) renderer.shadowCastingMode=ShadowCastingMode.Off;
            return obj.transform;
        }

        readonly Transform[] chips=new Transform[18];
        float chipTime;
        void CreateChips()
        {
            for(int i=0;i<chips.Length;i++)
            {
                var m=new Model();
                m.Box(0,0,0,.13f,.074f,.099f,i<6?0xe4a451:i<12?0x998b88:0x9fb646);
                chips[i]=Make("Chips",m,Vector3.zero);
                chips[i].gameObject.SetActive(false);
            }
        }

        public void Chips(Plot plot,Obstacle type)
        {
            chipTime=.43f;
            for(int i=0;i<chips.Length;i++)
            {
                chips[i].gameObject.SetActive(i/6==(int)type-1);
                chips[i].position=Spot(plot)+Vector3.up*.37f;
                chips[i].localScale=Vector3.one;
            }
        }

        void Scatter(float dt)
        {
            if(chipTime<=0) return;
            chipTime-=dt;
            for(int i=0;i<chips.Length;i++)
            {
                var chip=chips[i];
                if(!chip.gameObject.activeSelf) continue;
                if(chipTime<=0) { chip.gameObject.SetActive(false); continue; }
                chip.position+=new Vector3(Mathf.Sin(i*2.4f)*1.78f,chipTime*15-4,Mathf.Cos(i*2.4f)*1.78f)*dt;
                chip.Rotate(390*dt,100*dt,420*dt);
                chip.localScale=Vector3.one*Mathf.Min(1,chipTime*6);
            }
        }

        public void Refresh(Plot p)
        {
            if(!p.tilled && p.obstacle==Obstacle.None && p.piece==Piece.None && !tiles.ContainsKey(p)) return;
            if(!tiles.TryGetValue(p,out Transform tile))
            {
                tile=Make("Plot "+p.x+", "+p.z,FarmModels.Tile(p,ranch),Spot(p));
                tiles.Add(p,tile);
            }
            else Fill(tile.GetComponent<MeshFilter>().sharedMesh,FarmModels.Tile(p,ranch));
            MillSails(p,tile);
            var renderer=tile.GetComponent<MeshRenderer>();
            if(p.obstacle==Obstacle.Oak)
            {
                var flags=new MaterialPropertyBlock();
                flags.SetFloat("_Tree",1);
                renderer.SetPropertyBlock(flags);
            }
            else renderer.SetPropertyBlock(null);
        }

        public void Damage(int count)
        {
            var m=new Model();
            for(int i=0;i<count;i++)
            for(int j=0;j<3;j++)
                m.Box((i%2==0?-.22f:.22f)+j*.066f,.61f+(i/2)*.36f,0,.033f,.314f,.025f,0x331c26,0,0,-26);
            Fill(scratches.GetComponent<MeshFilter>().sharedMesh,m);
        }

        void Lamps()
        {
            lampCount=0;
            foreach(var p in ranch.plots)
                if(p.piece==Piece.Lantern && lampCount<lanterns.Length)
                    lanterns[lampCount++]=new Vector4(p.x,1.42f,p.z,1);
            Shader.SetGlobalVectorArray("_Posts",lanterns);
        }

        public void Structure(Plot changed)
        {
            foreach(var p in ranch.plots)
                if(Math.Abs(p.x-changed.x)<=RanchState.BarnWidth && Math.Abs(p.z-changed.z)<=RanchState.BarnWidth) Refresh(p);
            Lamps();
        }

        public void NewDay(RanchState state)
        {
            Damage(state.damage); Lamps();
            foreach(var p in state.plots) if(p.tilled || p.piece!=Piece.None) Refresh(p);
            Fill(well.GetComponent<MeshFilter>().sharedMesh,Frontier.Well(state.well));
            ResetCamera(Vector3.zero);
        }

        public void Preview(Plot p,bool valid)
        {
            var preview=ghost[(int)ranch.plan-1];
            preview.gameObject.SetActive(true);
            preview.position=Spot(p);
            preview.GetComponent<MeshRenderer>().sharedMaterial=materials[valid?3:4];
        }

        public void Hit() => pulse=.31f;

        public void Selection(List<Plot> plan)
        {
            pasturePreview.gameObject.SetActive(false);
            foreach(var g in ghost) if(g && g.gameObject.activeSelf) g.gameObject.SetActive(false);
            for(int i=0;i<3;i++)
            {
                bool visible=plan!=null && i<plan.Count;
                highlights[i].gameObject.SetActive(visible);
                if(visible) highlights[i].position=Spot(plan[i]);
            }
        }

        public void Equip(Tool t,bool gun) => Fill(held.GetComponent<MeshFilter>().sharedMesh,FarmModels.Held(t,gun));
        public void Swing() => swipe=.34f;
        public void Shoot(Vector3 pos,Vector3 direction,float reach)
        {
            Vector3 start=pos+Vector3.up*.98f+direction*.38f;
            Vector3 path=pos+direction*reach+Vector3.up*.57f-start;
            tracer.SetPositionAndRotation(start,Quaternion.LookRotation(path));
            tracer.localScale=new Vector3(1,1,path.magnitude);
            tracer.gameObject.SetActive(true);
            flash=.11f;
        }
        public void ResetCamera(Vector3 pos) { yaw=-9; pitch=34; distance=21.5f; center=pos+Vector3.up*.85f; }
        public void Orbit(float spin,float tilt,float zoom)
        {
            if(Rooms.Inside(place)) return;
            yaw+=spin;
            pitch=Mathf.Clamp(pitch+tilt,28,70);
            distance=Mathf.Clamp(distance-zoom,8,36);
        }

        public void Draw(RanchState state, Vector3 pos, Vector3 face, bool moving, bool aiming, float dt,bool preview=false,bool running=false)
        {
            float hour=state.minutes/60;
            float light=Mathf.SmoothStep(0,1,Mathf.Clamp01((21-hour)/2.35f)) * Mathf.Clamp01(.84f+(hour-6)*.3f);
            float amber=Mathf.Clamp01((Mathf.Abs(hour-13)-4)/3)*light;
            Shader.SetGlobalInt("_PostCount",place==Place.Ranch && light<1?lampCount:0);
            Shader.SetGlobalFloat("_SunUp",light);
            Shader.SetGlobalFloat("_Evening",amber);
            Shader.SetGlobalVector("_Lamp",pos+Vector3.up);
            Shader.SetGlobalFloat("_Frost",place==Place.Ranch && state.Winter?1:0);
            Shader.SetGlobalFloat("_Range",place==Place.Ranch?1:0);
            Shader.SetGlobalFloat("_Room",Rooms.Inside(place) ? (place==Place.Cabin?1:2) : 0);
            if(!preview)
            {
                sun.transform.rotation=Quaternion.Euler(Mathf.Lerp(25,64,Mathf.Clamp01(1-Mathf.Abs(hour-13)/8)),(13-hour)*10,0);
                sun.color=Color.Lerp(new Color(1,.98f,.9f),new Color(1,.73f,.48f),amber);
                sun.intensity=light*1.29f;
                camera.backgroundColor=Color.Lerp(new Color(.1f,.16f,.3f),new Color(1,.76f,.53f),light);
                center=Vector3.Lerp(center,pos+Vector3.up*.85f,dt<=0?1:1-Mathf.Exp(-dt*8));
                var rot=Quaternion.Euler(pitch,yaw,0);
                camera.transform.SetPositionAndRotation(center-rot*Vector3.forward*distance,rot);
                if(Rooms.Inside(place)) RoomCamera();
            }
            player.position=pos;
            if(pulse>0)
            {
                pulse=Mathf.Max(0,pulse-dt);
                hurt.SetFloat("_Hurt",pulse/.31f);
                foreach(var part in avatar) part.SetPropertyBlock(hurt);
            }
            if(tracer.gameObject.activeSelf && (flash-=dt)<=0) tracer.gameObject.SetActive(false);
            if(face.sqrMagnitude>.001f)
                player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(-face),aiming?1:1-Mathf.Exp(-dt*20));
            phase=moving?phase+dt*(running?16.8f:11):0;
            float step=Mathf.Sin(phase)*(running?46:32);
            body.localRotation=Quaternion.Euler(running && moving?-8:0,0,0);
            body.localPosition=Vector3.up*(Mathf.Abs(step)*.0018f);
            swipe=Mathf.Max(swipe-dt,0);
            for(int i=0;i<2;i++)
            {
                float swing=(2*i-1)*step;
                legs[i].localRotation=Quaternion.Euler(swing,0,0);
                float angle=i==0?(aiming?84:13+Mathf.Sin(swipe*9.24f)*67):0;
                arms[i].localRotation=Quaternion.Euler(angle-swing*.69f,0,(2*i-1)*9);
            }
            held.localRotation=Quaternion.Euler(aiming?-84:0,0,0);
            if(place!=Place.Ranch) return;
            DrawPastures(dt);
            foreach(var sail in sails.Values) sail.Rotate(0,0,-dt*39);
            Scatter(dt);
            rotor.Rotate(0,0,-dt*43);
            for(int i=0;i<smoke.Length;i++)
            {
                float t=Mathf.Repeat(Time.time*.31f+i/(float)smoke.Length,1);
                smoke[i].position=new(-3.03f+t*t*1.42f,4.35f+t*2.13f,5.23f+t*.2f);
                smoke[i].localScale=Vector3.one*Mathf.Sin(t*Mathf.PI)*1.56f;
            }
        }

        public void Dispose()
        {
            void Release(UnityEngine.Object obj)
            {
                if(!obj) return;
                if(Application.isPlaying) UnityEngine.Object.Destroy(obj);
                else UnityEngine.Object.DestroyImmediate(obj);
            }
            if(root) Release(root.gameObject);
            foreach(var mesh in meshes) Release(mesh);
            foreach(var mat in materials) Release(mat);
        }
    }
}
