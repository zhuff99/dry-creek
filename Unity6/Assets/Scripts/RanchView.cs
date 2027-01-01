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
        readonly Transform root, player, body, head, held, rotor, lids, sheathed;
        public Jump jump;
        readonly Transform[] arms = new Transform[2], legs = new Transform[2], smoke = new Transform[7];
        readonly Transform[] elbows=new Transform[2], knees=new Transform[2], boots=new Transform[2];
        readonly Transform[] highlights = new Transform[3];
        readonly List<Material> materials = new();
        readonly List<Mesh> meshes = new();
        readonly Dictionary<Plot,Transform> tiles = new();
        readonly Transform well, tracer, scratches;
        readonly Transform[] ghost=new Transform[6];
        readonly MaterialPropertyBlock hurt=new();
        bool sightGap;
        Renderer[] avatar;
        readonly Figure cowboy;
        readonly Biped skeleton;
        float pulse;
        readonly RanchState ranch;
        readonly Vector4[] lanterns=new Vector4[16];
        int lampCount;
        public Transform World => root;
        float yaw, pitch = 37, distance = 19, phase;
        Vector3 center;
        float eyeback=21.5f;
        public Vector3 Forward => Quaternion.Euler(0,yaw,0)*Vector3.forward;
        public Vector3 Right => Quaternion.Euler(0,yaw,0)*Vector3.right;
        public static Vector3 Spot(Plot p) => new(p.x,0,p.z);

        public RanchView(Camera cam, RanchState state, bool preview=false)
        {
            ranch=state;
            camera=cam; Unpack(); RenderPipelineManager.beginContextRendering+=BeforeDrawing;
            sun=UnityEngine.Object.FindAnyObjectByType<Light>();
            var shader=Resources.Load<Shader>("Frontier");
            foreach(var surface in new[]{"Track","Soil","Grass","Cliff","Stone","Timber","Pebble","Board","Paint","Brick","Rubble","Clay","Tin","Face","Block","Scree"}) { Shader.SetGlobalTexture($"_{surface}Map",Resources.Load<Texture2D>($"Surfaces/{surface}_color")); Shader.SetGlobalTexture($"_{surface}Bump",Resources.Load<Texture2D>($"Surfaces/{surface}_normal")); }
            Shader.SetGlobalTexture("_PaintMap",Resources.Load<Texture2D>("Surfaces/Paint_wear")); Shader.SetGlobalTexture("_RustMap",Resources.Load<Texture2D>("Surfaces/Rust_color"));
            Shader.SetGlobalTexture("_WaterMap",Resources.Load<Texture2D>("Surfaces/Water_ripple")); Shader.SetGlobalFloat("_PondTop",RanchLand.PondTop);
            for(int i=0;i<6;i++)
            {
                var mat=new Material(i==1?Resources.Load<Shader>("Water"):shader){hideFlags=HideFlags.DontSave};
                mat.SetFloat("_Mode",i);
                materials.Add(mat);
            }
            materials.Add(new Material(Resources.Load<Shader>("Haze")){hideFlags=HideFlags.DontSave});
            root=new GameObject("Dry Creek  /  ranch").transform;
            if(preview) root.gameObject.hideFlags=HideFlags.HideAndDontSave;
            SculptCritters();
            CreatePlaces();
            ranch.FindPastures();
            CreatePastureView();
            Make("High desert",Frontier.Landscape(),Vector3.zero);
            CreateCountry(preview);
            house=Make("Farmhouse",Frontier.House(state.housePaint,state.expanded),Vector3.zero);
            CreateChips();
            var water=new Model(); Vector3 Shore(int step) => new(RanchLand.PondX+5.4f*Mathf.Cos(step*Mathf.PI/24),RanchLand.PondTop,RanchLand.PondZ+4.1f*Mathf.Sin(step*Mathf.PI/24));
            for(int i=0;i<48;i++) { var a=Shore(i); var b=Shore(i+1); water.Tri(P(RanchLand.PondX,RanchLand.PondTop,RanchLand.PondZ),P(b.x,b.y,b.z),P(a.x,a.y,a.z),Country.PondWater); }
            Make("Willow Pond",water,Vector3.zero,null,1);
            rotor=Make("Windmill",Frontier.Rotor(),new(6,4.71f,3.87f));
            well=Make("Well",Frontier.Well(state.well),new(3.45f,0,2.23f));
            var bullet=new Model();
            bullet.Box(0,0,.5f,.028f,.028f,1,0xffda83);
            tracer=Make("Shot",bullet,Vector3.zero,null,2);
            tracer.gameObject.SetActive(false);
            Sow(); foreach(var p in state.plots) Refresh(p);
            scratches=Make("Claw marks",new Model(),new(-4.6f,0,2.385f));
            Damage(state.damage); Lamps();
            player=new GameObject("Rancher").transform;
            player.SetParent(root,false);
            CreateWild();
            cowboy=Assemble(player,state.worn);
            body=cowboy.part[Trunk]; head=cowboy.part[Face]; lids=cowboy.part[Lashes]; sheathed=cowboy.part[Sheath];
            for(int i=0;i<2;i++) { arms[i]=cowboy.part[Sleeve+i]; elbows[i]=cowboy.part[Forearm+i]; legs[i]=cowboy.part[Thigh+i]; knees[i]=cowboy.part[Shin+i]; boots[i]=cowboy.part[Foot+i]; }
            skeleton=new Biped(player,body,head,arms,elbows,legs,knees,boots,true);
            held=Make("In hand",FarmModels.Held(Tool.Hoe,false),Vector3.zero,skeleton.hand[0]);
            CreateSidearm();
            avatar=Array.FindAll(player.GetComponentsInChildren<Renderer>(true),r=>r.name!="Real thing"); CreateBody(); SendForFolk();
            for(int i=0;i<ghost.Length;i++)
            {
                if(i+1==(int)Piece.Foundation) continue;
                var model=FarmModels.Tile(new Plot{piece=(Piece)(i+1)});
                ghost[i]=Make("Preview",model,Vector3.zero,null,3);
                ghost[i].gameObject.SetActive(false);
            }
            for (int i=0;i<smoke.Length;i++)
            {
                smoke[i]=Puff("Chimney",0xefe6de);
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
                camera.nearClipPlane=.09f;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.farClipPlane=235;
                sun.shadows=LightShadows.Soft;
                sun.useColorTemperature=false;
            }
            ResetCamera(Vector3.zero);
            Draw(state,Vector3.zero,Vector3.back,false,false,0,preview);
        }

        static void Fill(Mesh mesh, Model model) => Upload(mesh,Bake(model));

        sealed class Baked { public Vector3[] points,normals; public Color32[] colors; public Vector2[] lay; public int[] triangles; public Stood[] stands; }
        static void Upload(Mesh mesh,Baked b)
        {
            mesh.Clear();
            if(b==null) return;
            mesh.indexFormat=b.points.Length>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices=b.points; mesh.normals=b.normals; mesh.colors32=b.colors; if(b.lay!=null) mesh.uv=b.lay; mesh.triangles=b.triangles;
            mesh.RecalculateBounds();
        }

        // Touches nothing of Unity's, so it can run in the background.
        static Baked Bake(Model model)
        {
            if(model.points.Count==0 && model.stands==null) return null;
            var v=new Vector3[model.points.Count];
            var normals=new Vector3[v.Length];
            var colors=new Color32[v.Length];
            var triangles=new int[v.Length];
            for(int i=0;i<v.Length;i++)
            {
                var p=model.points[i];
                var n=model.normals[i];
                v[i]=new Vector3(p.X,p.Y,p.Z);
                normals[i]=new Vector3(n.X,n.Y,n.Z);
                triangles[i]=i;
            }
            for(int t=0;t<v.Length/3;t++)
            {
                int rgb=model.colors[t],i=t*3;
                byte kind=model.surface[t];
                // Boards, stones and shingles each take a slightly different tone.
                float tone=kind==Model.Glow || kind==Model.Soft || kind==Model.Earth?1:.945f+.11f*Mathf.Repeat(model.part[t]*.618034f,1);
                var ink=new Color32((byte)Mathf.Min(255,((rgb>>16)&255)*tone),(byte)Mathf.Min(255,((rgb>>8)&255)*tone),
                    (byte)Mathf.Min(255,(rgb&255)*tone),kind);
                colors[i]=colors[i+1]=colors[i+2]=ink;
                if(normals[i]!=Vector3.zero) continue;
                // Enlarged first: Unity rounds the direction of anything as small as a thorn down to nothing.
                var face=Vector3.Cross((v[i+1]-v[i])*1000,(v[i+2]-v[i])*1000).normalized;
                if(face==Vector3.zero) face=Vector3.up;
                // Blades of grass borrow the light of the ground they stand on.
                if(kind<=Model.Leaf) face=((face.y<0?-face:face)*.45f+Vector3.up).normalized;
                normals[i]=normals[i+1]=normals[i+2]=face;
            }
            Vector2[] lay=null; bool made=false; foreach(byte kind in model.surface) if(kind>Model.Leaf && kind<Model.Wet) { made=true; break; }
            if(made && model.lay.Count==v.Length) { lay=new Vector2[v.Length]; for(int i=0;i<lay.Length;i++) lay[i]=new(model.lay[i].X,model.lay[i].Y); }
            return new Baked{points=v,normals=normals,colors=colors,lay=lay,triangles=triangles,stands=model.stands?.ToArray()};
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
            Furnish(obj.transform,Things(model),null,mode==5?RanchGame.PhotoLayer:-1);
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

        Plot strike;
        Obstacle material;
        public void Chips(Plot plot,Obstacle type)
        {
            strike=plot; material=type;
        }

        void TossChips(Plot plot,Obstacle type)
        {
            chipTime=.43f;
            for(int i=0;i<chips.Length;i++)
            {
                chips[i].gameObject.SetActive(i/6==(Growth.Of(type).tool==Tool.Axe?0:Growth.Of(type).tool==Tool.Pick?1:2));
                chips[i].position=Spot(plot)+Vector3.up*.37f;
                chips[i].localScale=Vector3.one;
            }
        }

        void Scatter(float dt)
        {
            if(strike!=null && workLeft<=.16f)
            {
                TossChips(strike,material);
                strike=null;
            }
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
            if(Rooted(p) || !p.tilled && p.obstacle==Obstacle.None && p.piece==Piece.None && !tiles.ContainsKey(p)) return;
            if(!tiles.TryGetValue(p,out Transform tile))
            {
                tile=Make("Plot "+p.x+", "+p.z,FarmModels.Tile(p,ranch),Spot(p));
                tiles.Add(p,tile);
            }
            else { var m=FarmModels.Tile(p,ranch); Fill(tile.GetComponent<MeshFilter>().sharedMesh,m); Furnish(tile,Things(m)); }
            MillSails(p,tile);
            var renderer=tile.GetComponent<MeshRenderer>();
            if(Growth.Tree(p.obstacle) && p.obstacle!=Obstacle.Stump)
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

        public void Hit(Vector3 source)
        {
            pulse=.31f; hitTime=0;
            hitSide=Mathf.Sign(Vector3.Dot(player.right,source));
        }

        // Over the shoulder the crosshair says it all. The boxes are for the overhead view, where the pointer picks tiles.
        public void Selection(List<Plot> plan)
        {
            pasturePreview.gameObject.SetActive(false);
            foreach(var g in ghost) if(g && g.gameObject.activeSelf) g.gameObject.SetActive(false);
            for(int i=0;i<3;i++)
            {
                bool visible=!Following && (plan!=null && i<plan.Count);
                highlights[i].gameObject.SetActive(visible);
                if(visible) highlights[i].position=Spot(plan[i]);
            }
        }

        public void ResetCamera(Vector3 pos)
        {
            yaw=-9; pitch=34; distance=21.5f; center=pos+look+Vector3.up*(.85f+Height(pos));
            positioned=false; runBlend=focusBlend=focusSpeed=steadyBlend=0;
            previousFocus=pos; lead=Vector3.zero;
        }
        float Height(Vector3 pos) => Rooms.Inside(place)?0:Level(pos);
        public void Orbit(float spin,float tilt,float zoom)
        {
            if(Rooms.Inside(place)) return;
            yaw+=spin;
            if(Following)
            {
                pitch=Mathf.Clamp(pitch+tilt,focusBlend>.5f?-32:Mathf.Min(pitch,-15),68);
                followZoom=Mathf.Clamp(followZoom-zoom*.38f,3.45f,9.5f);
                return;
            }
            pitch=Mathf.Clamp(pitch+tilt,20,70);
            distance=Mathf.Clamp(distance-zoom,8,36);
        }

        public void Draw(RanchState state, Vector3 pos, Vector3 face, bool moving, bool aiming, float dt,bool preview=false,bool running=false)
        {
            bool outdoors=!Rooms.Inside(place);
            float ground=Height(pos);
            float hour=state.minutes/60;
            float light=Mathf.SmoothStep(0,1,Mathf.Clamp01((21-hour)/2.35f)) * Mathf.Clamp01(.84f+(hour-6)*.3f);
            float amber=Mathf.Clamp01((Mathf.Abs(hour-13)-4)/3)*light;
            float gloom=outdoors?Lode.Gloom(pos.x,pos.z):0,cover=DrawWeather(state,pos,outdoors && !Lode.Within(pos.x,pos.z),dt,ref light,ref amber),above=light; light*=1-gloom; amber*=1-gloom;
            if(preview) Shader.SetGlobalVector("_FrontAir",new Vector4(.84f,.70f,.56f,1));
            Shader.SetGlobalInt("_PostCount",outdoors && light<1?LightLamps(pos):0);
            Shader.SetGlobalFloat("_SunUp",light);
            Shader.SetGlobalFloat("_Evening",amber);
            // Nothing is cut away while the camera looks at something other than the rancher.
            Shader.SetGlobalVector("_Lamp",look==Vector3.zero?pos+Vector3.up*(1+SaddleLift+ground+jump.height):camera.transform.position+camera.transform.forward);
            Shader.SetGlobalFloat("_Frost",place==Place.Ranch && state.Winter?1:0);
            Shader.SetGlobalFloat("_Fall",!Rooms.Inside(place) && state.SeasonIndex==2?Mathf.Clamp01(.35f+state.SeasonDay*.13f):0);
            Shader.SetGlobalFloat("_Range",place==Place.Ranch?1:0);
            Shader.SetGlobalVector("_Hall",new(5.02f+Rooms.Wide(place),3.74f+Rooms.Deep(place)));
            Shader.SetGlobalFloat("_Room",Rooms.Inside(place) ? (place==Place.Cabin?1:2) : 0);
            if(!preview)
            {
                // Move the sun every two minutes. Turning it every frame makes shadow edges crawl.
                float track=Mathf.Round(hour*30)/30;
                sun.transform.rotation=Quaternion.Euler(Mathf.Lerp(25,64,Mathf.Clamp01(1-Mathf.Abs(track-13)/8)),(13-track)*10,0);
                sun.color=Color.Lerp(new Color(1,.965f,.89f),new Color(1,.66f,.38f),amber);
                sun.intensity=light*1.5f*(1-.77f*cover);
                sun.color=Color.Lerp(sun.color,new Color(.68f,.81f,1),cover);
                float moon=Mathf.Clamp01((hour-20.6f)/1.1f);
                if(moon>0 && light<.12f)
                {
                    // The moon takes over the one lamp once the sun is too low to notice.
                    sun.transform.rotation=Quaternion.Euler(52,-34,0);
                    sun.color=new Color(.50f,.66f,1);
                    sun.intensity=.52f*moon*(1-light/.12f)*(1-cover*.8f)*(1-gloom);
                }
                // The same air the shader fades distant hills into.
                var air=Color.Lerp(new Color(.050f,.066f,.165f),new Color(.84f,.70f,.56f),light);
                air=Color.Lerp(air,new Color(.95f,.42f,.20f),amber*.63f);
                if(outdoors && state.Winter) air=Color.Lerp(air,new Color(.62f,.79f,.94f),light);
                air=WeatherAir(air,light);
                Shader.SetGlobalVector("_FrontAir",air);
                camera.backgroundColor=air.gamma;
                if(Following)
                {
                    if(!positioned || dt<=0) Track(pos,aiming,running,dt);
                    positioned=false;
                    DrawSky();
                }
                else
                {
                    camera.fieldOfView=35;
                    if(outdoors)
                    {
                        lift=Mathf.MoveTowards(lift,SaddleLift*.6f,dt*2);
                        center=Vector3.Lerp(center,pos+look+Vector3.up*(.85f+lift+ground),dt<=0?1:1-Mathf.Exp(-dt*8));
                        var rot=Quaternion.Euler(pitch,yaw,0);
                        var away=rot*Vector3.back;
                        float back=Mathf.Max(5.5f,Country.Sight(new(center.x,center.y,center.z),new(away.x,away.y,away.z),distance)-.4f);
                        eyeback=dt<=0?back:Mathf.Lerp(eyeback,back,1-Mathf.Exp(-dt*(back<eyeback?14:3.5f)));
                        if(back>=distance-.5f && Mathf.Abs(eyeback-distance)<.6f) eyeback=distance;
                        var eye=center+away*eyeback;
                        eye.y=Mathf.Max(eye.y,Level(eye)+1.4f);
                        camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(center-eye));
                    }
                    else RoomCamera(pos,dt);
                }
            }
            player.position=pos+Vector3.up*(ground+jump.height);
            bool clearSight=Following && aiming;
            if(pulse>0 || sightGap!=clearSight)
            {
                sightGap=clearSight;
                pulse=Mathf.Max(0,pulse-dt);
                hurt.SetFloat("_Hurt",pulse/.31f);
                hurt.SetFloat("_SightGap",sightGap?1:0);
                foreach(var part in avatar) part.SetPropertyBlock(hurt);
            }
            DrawGunfire(dt);
            if(!riding && face.sqrMagnitude>.001f) Turn(face,aiming,dt);
            Pose(pos,moving,aiming,running,dt);
            DrawHorse(dt);
            if(riding && mount!=null) Ride(face);
            DressRancher(); Embody(pos,dt);
            if(place==Place.Indoors) DrawFolk(pos,light,dt,listening); else DrawClerk(pos,dt);
            if(!outdoors) return;
            DrawCountry(above,pos,dt); DrawWildGround(pos,preview); DrawWild(above,pos,dt);
            // Nobody can see the windmill from town.
            if(Country.RanchDistance(pos.x,pos.z)>110) return;
            DrawPastures(dt);
            foreach(var sail in sails.Values) sail.Rotate(0,0,-dt*(39+Wind*95));
            Scatter(dt);
            rotor.Rotate(0,0,-dt*(43+Wind*112));
            for(int i=0;i<smoke.Length;i++)
            {
                float t=Mathf.Repeat(Time.time*.31f+i/(float)smoke.Length,1);
                smoke[i].position=new(-3.03f+t*t*(1.42f+Wind*3),4.35f+t*(2.13f-Wind),5.23f+t*.2f);
                smoke[i].localScale=Vector3.one*(.42f+t*1.35f);
                Fade(smoke[i],Mathf.Min(1,t*7)*(1-t)*.72f);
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
            RenderPipelineManager.beginContextRendering-=BeforeDrawing; beds.Clear(); bedOf.Clear();
            skeleton.Dispose(); human?.Dispose(); doll?.person?.Dispose();
            foreach(var c in counter) c?.Dispose(); foreach(var person in folk) { person?.rig?.Dispose(); person?.person?.Dispose(); }
            DropMirror(); if(root) Release(root.gameObject);
            foreach(var mesh in meshes) Release(mesh);
            foreach(var mat in materials) Release(mat);
        }
    }
}
