using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        bool LookMode => view!=null && view.Following && Outdoors && !title && !paused && !Panel &&
#if UNITY_EDITOR
            !tuning &&
#endif
            !designing && !livery && !mapOpen && !devOpen && naming==null && summaryTime<=0 &&
            !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt) && drag<0;
        bool mouseCaptured;
        Vector3 Pointer => LookMode?new Vector3(Screen.width*.5f,Screen.height*.5f,0):Input.mousePosition;

        void SetMouse(bool take)
        {
            // Hidden checks must never take the desktop pointer.
            if(capture) return;
            if(take==mouseCaptured && (!take || Cursor.lockState==CursorLockMode.Locked)) return;
            mouseCaptured=take;
            Cursor.lockState=take?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!take;
        }

        void OnDisable() => SetMouse(false);
        void OnApplicationFocus(bool active) { if(!active) SetMouse(false); }

        void LateUpdate()
        {
            if(capture) return;
            SetMouse(Application.isFocused && LookMode);
        }

        void SwitchView(bool overhead)
        {
            prefs.overhead=overhead;
            if(!Outdoors || title || livery) return;
            view.SetFollow(!overhead,pos,face);
            view.Draw(state,pos,face,false,false,0);
        }

        bool CameraInput()
        {
            if(!Outdoors || Panel) return false;
            if(Input.GetKeyDown(KeyCode.F5))
            {
                SwitchView(!prefs.overhead); SavePrefs();
                Tell(prefs.overhead?"Overhead    /    F5 for third person":"Third person    /    Hold Alt for the pointer");
            }
            if(Input.GetKeyDown(KeyCode.C))
            {
                if(view.Following) view.Recenter(face); else view.ResetCamera(pos);
            }
            if(view.Following && aiming && Input.GetKeyDown(KeyCode.X)) view.SwapShoulder(Vector3.Dot(mark-pos,view.Forward));
            bool orbit=!view.Following && Input.GetMouseButton(2) && (tool!=Tool.Saw || armed);
            bool turn=orbit || LookMode && mouseCaptured;
            float speed=prefs.turn*(view.Following?aiming?view.braced?.82f:1.05f:2.25f:4);
            view.Orbit(turn?Input.GetAxisRaw("Mouse X")*speed:0,
                turn?Input.GetAxisRaw("Mouse Y")*speed*.8f*(prefs.invert?1:-1):0,
                Input.mouseScrollDelta.y*1.28f*prefs.zoom);
            return orbit;
        }

        Vector3 TravelInput(float forward,float right) =>
            Vector3.ClampMagnitude(view.Forward*forward+view.Right*right,1);

        Vector3 PointAt(Ray ray,bool centered)
        {
            float level=Outdoors?Country.Ground(pos.x,pos.z):0;
            var plane=new Plane(Vector3.up,-level);
            bool hit=plane.Raycast(ray,out float d);
            Vector3 aim=hit?ray.GetPoint(d):pos+face;
            aim.y=0;
            if(!centered) return aim;
            float ahead=Vector3.Dot(aim-pos,view.Forward);
            // The crosshair means what it covers. Only the big sites, which are laid out in front of you, stay within a few steps.
            if(tool!=Tool.Saw || !layingPasture && state.plan!=Piece.Barn) return hit && ahead>0?aim:pos+view.Forward*400;
            float lateral=Mathf.Clamp(Vector3.Dot(ray.origin-pos,view.Right),-1,1);
            const float reach=5;
            return pos+view.Right*lateral+view.Forward*(hit?Mathf.Clamp(ahead,.52f,reach):reach);
        }
    }
}
