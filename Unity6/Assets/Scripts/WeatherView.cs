using UnityEngine;
using UnityEngine.Rendering;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        Transform precipitation;
        int fieldRevision;
        float squallClock,cloudTint;
        public float Rain, Snow, DustLoad, Wind, Storm;
        bool distantThunder;
        public bool TakeThunder() { bool play=distantThunder; distantThunder=false; return play; }
        public bool Falling => precipitation && precipitation.gameObject.activeSelf;

        // One mesh for the entire volume. Its vertices carry particle seeds. The shader
        // wraps world-space paths around the observer, including on horseback.
        Transform MakePrecipitation()
        {
            const int count=5800;
            var mesh=new Mesh{name="Prairie weather",hideFlags=HideFlags.DontSave};
            var seeds=new Vector3[count*4]; var uv=new Vector2[count*4]; var triangles=new int[count*6];
            var random=new System.Random(751);
            float Roll() => (float)random.NextDouble();
            for(int i=0;i<count;i++)
            {
                int v=i*4,k=i*6;
                var seed=new Vector3(Roll(),Roll(),Roll());
                seeds[v]=seeds[v+1]=seeds[v+2]=seeds[v+3]=seed;
                uv[v]=new(-1,-1); uv[v+1]=new(-1,1); uv[v+2]=new(1,1); uv[v+3]=new(1,-1);
                triangles[k]=v; triangles[k+1]=v+1; triangles[k+2]=v+2;
                triangles[k+3]=v; triangles[k+4]=v+2; triangles[k+5]=v+3;
            }
            mesh.vertices=seeds; mesh.uv=uv; mesh.triangles=triangles;
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(64,72,64));
            var obj=new GameObject("Local weather");
            obj.transform.SetParent(root,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();
            var mat=new Material(Resources.Load<Shader>("Precipitation")){hideFlags=HideFlags.DontSave};
            renderer.sharedMaterial=mat; renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            materials.Add(mat); meshes.Add(mesh);
            return obj.transform;
        }

        static Vector4 SkyMix(Sky weather) => weather switch {
            Sky.Cloudy=>new(.64f,0,.08f,0), Sky.Fog=>new(.55f,0,1,0),
            Sky.Rain=>new(.8f,.68f,.24f,0), Sky.Storm=>new(1,1,.38f,0),
            Sky.Dust=>new(.42f,0,.08f,1), Sky.Snow=>new(.68f,0,.45f,0), _=>Vector4.zero };

        float DrawWeather(RanchState state,Vector3 pos,bool outdoors,float dt,ref float light,ref float amber)
        {
            if(fieldRevision!=state.rainRevision)
            {
                fieldRevision=state.rainRevision;
                foreach(var p in state.plots) if(p.tilled && p.wet) Refresh(p);
            }
            int slot=Weather.Slot(state.minutes);
            float elapsed=state.minutes-Weather.Start(slot);
            Sky now=state.WeatherNow;
            Sky before=slot==0?now:state.SkyAt(state.day,slot-1);
            Sky after=slot==Weather.Count-1?now:state.SkyAt(state.day,slot+1);
            float change=Mathf.SmoothStep(0,1,elapsed/18);
            float lead=Mathf.SmoothStep(0,1,(elapsed-Weather.Period+18)/18);
            // Cloud banks roll in ahead of the drops. Precipitation follows the farm clock exactly.
            var air=Vector4.Lerp(Vector4.Lerp(SkyMix(before),SkyMix(now),.5f+.5f*change),SkyMix(after),.5f*lead);
            float fall=before==now?1:Mathf.Lerp(.24f,1,change);
            if(after!=now) fall*=1-.76f*lead;
            Rain=SkyMix(now).y*fall;
            Snow=now==Sky.Snow?fall:0;
            Storm=now==Sky.Storm?fall:0;
            DustLoad=air.w;
            Wind=Mathf.Clamp01(air.x*.4f+Rain*.16f+Storm*.44f+DustLoad*.85f+Snow*.13f);
            float wet=state.Raining?(Weather.Waters(before)?1:.25f+.75f*change):0;
            if(!state.Raining && Weather.Waters(before)) wet=Mathf.Max(0,1-elapsed/110);
            distantThunder=false;
            if(Storm>0)
            {
                float previous=squallClock;
                squallClock=Mathf.Repeat(squallClock+dt,24);
                distantThunder=previous<9.2f && squallClock>=9.2f;
            }
            else squallClock=0;
            // One slow sheet of light with a delayed rumble. No rapid flickering.
            float flash=outdoors?Storm*Mathf.Exp(-Mathf.Pow((squallClock-7.4f)*3.7f,2))*.52f:0;
            if(outdoors && (Rain+Snow+DustLoad)>.001f)
            {
                if(!precipitation) precipitation=MakePrecipitation();
                precipitation.position=pos;
                precipitation.gameObject.SetActive(!gridLines || !gridLines.gameObject.activeSelf);
            }
            else if(precipitation) precipitation.gameObject.SetActive(false);
            if(!outdoors) air=Vector4.zero;
            cloudTint=Mathf.Clamp01(air.x+air.z);
            air.y=outdoors?Rain:0;
            Shader.SetGlobalVector("_FrontSky",air);
            Shader.SetGlobalVector("_FrontWind",outdoors?new Vector4(Snow,Wind,flash,wet):Vector4.zero);
            amber*=1-air.x*.8f;
            light*=1-air.x*.32f;
            return air.x;
        }

        Color WeatherAir(Color air,float light)
        {
            if(Rooms.Inside(place)) return air;
            var cool=Color.Lerp(new Color(.047f,.072f,.147f),new Color(.53f,.64f,.72f),light);
            air=Color.Lerp(air,cool,cloudTint);
            return Color.Lerp(air,new Color(.78f,.404f,.146f)*(.22f+.78f*light),DustLoad);
        }
    }
}
