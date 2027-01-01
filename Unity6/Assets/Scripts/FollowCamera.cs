using UnityEngine;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        public bool Following { get; private set; }
        float followZoom=4.7f,focusBlend,runBlend,talkBlend,talkSide=1;
        float focusSpeed,shoulderSide=1,steadyBlend;
        Vector3 previousFocus,lead;
        bool leftShoulder;
        public bool braced;
        float shoulderDepth;
        public void SwapShoulder(float depth=0)
        {
            leftShoulder=!leftShoulder;
            // Keep the plane we were sighting in view. Cap the correction
            // close to a wall, and never acquire or follow a moving target.
            shoulderDepth=depth>0 && focusBlend>.9f?Mathf.Max(5,depth):0;
        }
        Vector3? speaker;
        bool positioned;
        Transform skyBox;

        void DrawSky()
        {
            if(!skyBox)
            {
                var cube=new Model();
                cube.Box(0,0,0,200,200,200,0xffffff);
                materials.Add(new Material(Resources.Load<Shader>("FrontierSky")){hideFlags=HideFlags.DontSave});
                skyBox=Make("Desert sky",cube,Vector3.zero,null,materials.Count-1);
            }
            skyBox.position=camera.transform.position;
            Shader.SetGlobalVector("_FrontSun",-sun.transform.forward);
        }

        public void SetFollow(bool enabled,Vector3 pos,Vector3 face)
        {
            Following=enabled && place==Place.Ranch && look==Vector3.zero;
            if(skyBox) skyBox.gameObject.SetActive(Following);
            ResetCamera(pos);
            if(Following) Recenter(face);
            else camera.fieldOfView=35;
        }

        public void Recenter(Vector3 face)
        {
            yaw=Mathf.Atan2(face.x,face.z)*Mathf.Rad2Deg;
            pitch=14;
        }

        // Who you are talking to, so the camera can look over your shoulder at them.
        public void Converse(Vector3? at,Vector3 pos)
        {
            if(at.HasValue && !speaker.HasValue)
            {
                // Swing whichever way is shorter.
                var gap=at.Value-pos; talkSide=Mathf.DeltaAngle(Mathf.Atan2(gap.x,gap.z)*Mathf.Rad2Deg,yaw)<0?-1:1;
            }
            speaker=at;
        }

        // Prepare the lens before picking so a turn and a click use the same frame's ray.
        public void Track(Vector3 pos,bool aiming,bool running,float dt)
        {
            positioned=true;
            float Blend(float rate) => dt<=0?1:1-Mathf.Exp(-rate*dt);
            // Dampen framing independently of mouse input. A deliberate aim
            // eases in, but rotating the view always moves the reticle at once.
            if(dt<=0) { focusBlend=aiming?1:0; focusSpeed=0; }
            else focusBlend=Mathf.SmoothDamp(focusBlend,aiming?1:0,ref focusSpeed,aiming?.091f:.145f,Mathf.Infinity,dt);
            steadyBlend=Mathf.Lerp(steadyBlend,aiming && braced?1:0,Blend(10));
            float oldSide=shoulderSide;
            shoulderSide=Mathf.Lerp(shoulderSide,aiming && leftShoulder?-1:1,Blend(15));
            if(!aiming || dt<=0) shoulderDepth=0;
            if(shoulderDepth>0) yaw+=Mathf.Rad2Deg*Mathf.Atan2(.70f*(oldSide-shoulderSide),shoulderDepth);
            var velocity=dt>0?(pos-previousFocus)/dt:Vector3.zero;
            previousFocus=pos;
            bool moving=velocity.sqrMagnitude>.09f && velocity.sqrMagnitude<225;
            runBlend=Mathf.Lerp(runBlend,running && moving && !aiming?1:0,Blend(6));
            // Look slightly into travel. Ease back to a fixed pivot for the
            // crosshair and for work on the ground directly under the camera.
            float ahead=1-Mathf.InverseLerp(17,36,pitch);
            var drift=moving && !aiming && !speaker.HasValue?velocity*(riding?.045f:.068f)*ahead:Vector3.zero;
            lead=Vector3.Lerp(lead,drift,Blend(aiming?22:7));
            lift=Mathf.Lerp(lift,SaddleLift,Blend(9));
            talkBlend=Mathf.Lerp(talkBlend,speaker.HasValue?1:0,Blend(speaker.HasValue?4:6));
            Punch(dt);
            // Looking steeply up is only for aiming. Ease back once the arm drops.
            if(!aiming && pitch<-15) pitch=Mathf.Min(-15,pitch+dt*70);
            camera.fieldOfView=54+runBlend*4-focusBlend*14-talkBlend*12-steadyBlend*5;
            float high=1.45f+lift*.73f+jump.height*(jump.airborne || riding?.72f:1)+focusBlend*.06f;
            var target=pos+lead+Vector3.up*(Level(pos)+high);
            if(speaker.HasValue)
            {
                var gap=speaker.Value-pos; gap.y=0;
                yaw=Mathf.LerpAngle(yaw,Mathf.Atan2(gap.x,gap.z)*Mathf.Rad2Deg+talkSide*34,Blend(4)); pitch=Mathf.Lerp(pitch,6,Blend(4));
                // Low, so both of you stand clear of the words.
                target=Vector3.Lerp(target,pos+gap*.5f+Vector3.up*(Level(pos)+1.14f),talkBlend);
            }
            // Follow horizontal travel tightly. Smooth the height separately over boardwalks and hills.
            float vertical=Mathf.Lerp(center.y,target.y,Blend(jump.airborne?9:13));
            center=Vector3.Lerp(center,target,Blend(Mathf.Lerp(21,40,focusBlend)));
            center.y=Mathf.Max(vertical,target.y-.32f);
            var rot=Quaternion.Euler(pitch-punch,yaw+sideways,0);
            // Leave a clear line down the right shoulder to the plot under the reticle.
            float work=Mathf.InverseLerp(14,36,pitch);
            float shoulder=(1-talkBlend)*Mathf.Lerp(riding?.35f:Mathf.Lerp(.56f,.925f,work),.70f*shoulderSide,focusBlend);
            if(Lode.Within(pos.x,pos.z)) shoulder=Mathf.Sign(shoulder)*Lode.Shoulder(center.x,center.z,Right.x*Mathf.Sign(shoulder),Right.z*Mathf.Sign(shoulder),Mathf.Abs(shoulder));
            var pivot=center+Right*shoulder;
            float desired=Mathf.Lerp(Mathf.Lerp(followZoom,2.6f,focusBlend),3.7f,talkBlend)+lift*1.42f+runBlend*.32f;
            var away=rot*Vector3.back;
            float clear=Clearance(pivot,away,desired);
            // Pull in immediately, ease back only after the obstruction clears.
            eyeback=Mathf.Min(clear,Mathf.Lerp(eyeback,clear,Blend(5)));
            var eye=pivot+away*Mathf.Max(.14f,eyeback);
            eye.y=Mathf.Max(eye.y,Level(eye)+.32f);
            camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(pivot-eye));
        }

        // World geometry is generated without physics colliders. Sweep against the same
        // land and building footprints used by the walking and construction systems.
        float Clearance(Vector3 pivot,Vector3 away,float desired)
        {
            float rock=Country.Sight(new(pivot.x,pivot.y,pivot.z),new(away.x,away.y,away.z),desired); rock=Lode.Sight(new(pivot.x,pivot.y,pivot.z),new(away.x,away.y,away.z),rock); float back=rock;
            var ray=new Ray(pivot,away);
            void Wall(Bounds bounds)
            {
                if(bounds.IntersectRay(ray,out float hit) && hit>.01f) back=Mathf.Min(back,hit-.24f);
            }
            if(Country.TownDistance(pivot.x,pivot.z)<desired+2)
            {
                foreach(var lot in Town.Lots)
                {
                    var mid=lot.At(0,-lot.d*.5f);
                    bool side=lot.turn%180!=0;
                    Wall(new Bounds(townAt+new Vector3(mid.x,3,mid.z),new Vector3(side?lot.d:lot.w,7,side?lot.w:lot.d)));
                }
            }
            if(Country.RanchDistance(pivot.x,pivot.z)<desired+2)
            {
                Wall(new Bounds(new Vector3(-4.6f,2,3.75f),new Vector3(5.4f,4.5f,5.3f)));
                Plot previous=null;
                for(float t=.25f;t<back;t+=.34f)
                {
                    var at=pivot+away*t;
                    var p=ranch.Anchor(ranch.At(Mathf.RoundToInt(at.x),Mathf.RoundToInt(at.z)));
                    if(p==null || p==previous) continue;
                    previous=p;
                    if(p.piece==Piece.Barn || p.piece==Piece.Shed || p.piece==Piece.Silo || Plans.Processor(p.piece))
                    {
                        float w=Plans.Width(p),d=Plans.Depth(p),h=p.piece==Piece.Shed?2.4f:4.8f;
                        Wall(new Bounds(Spot(p)+new Vector3((w-1)/2,h/2,(d-1)/2),new Vector3(w,h,d)));
                    }
                }
            }
            // Nearby walls use the existing cutaway instead of pushing through the avatar.
            return Mathf.Clamp(back,Mathf.Min(rock,riding?3.2f:Mathf.Lerp(2.25f,1.5f,focusBlend)),desired);
        }
    }
}
