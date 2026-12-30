using System.Collections.Generic;
using UnityEngine;
using static DryCreek.Model;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        Transform house,hatch,gridLines,planGhost,border;
        readonly Dictionary<Plot,Transform> sails=new();
        Piece ghostKind;
        int ghostTurn,edgeWidth,edgeDepth;
        public void RefreshHouse() => Fill(house.GetComponent<MeshFilter>().sharedMesh,Frontier.House(ranch.housePaint,ranch.expanded));

        void MillSails(Plot p,Transform tile)
        {
            bool found=sails.TryGetValue(p,out var wheel);
            if(p.piece!=Piece.Mill)
            {
                if(found) wheel.gameObject.SetActive(false);
                return;
            }
            if(!found) sails[p]=wheel=Make("Mill sails",RanchBuildings.Sails(),Vector3.zero,tile);
            var rot=Quaternion.Euler(0,p.turn*90,0);
            wheel.localPosition=new Vector3((Plans.Width(p)-1)*.5f,3.59f,(Plans.Depth(p)-1)*.5f)+rot*new Vector3(.48f,0,-.848f);
            wheel.localRotation=rot;
            wheel.gameObject.SetActive(true);
        }

        public void Blueprint(bool on)
        {
            if(on && precipitation) precipitation.gameObject.SetActive(false);
            Selection(null);
            if(on && !gridLines)
            {
                var m=new Model();
                foreach(var p in ranch.plots)
                {
                    float x=p.x-.5f,z=p.z-.5f;
                    void Line(float a,float b,float w,float d) =>
                        m.Quad(P(a,.092f,b),P(a,.092f,b+d),P(a+w,.092f,b+d),P(a+w,.092f,b),0xf1d69a);
                    Line(x,z,.018f,1); Line(x,z,1,.018f);
                    if(ranch.At(p.x+1,p.z)==null) Line(x+1,z,.018f,1);
                    if(ranch.At(p.x,p.z+1)==null) Line(x,z+1,1,.018f);
                }
                gridLines=Make("Survey grid",m,Vector3.zero,null,2);
                border=Make("Footprint",new Model(),Vector3.zero,null,2);
                planGhost=Make("Construction preview",new Model(),Vector3.zero,null,3);
            }
            if(gridLines) gridLines.gameObject.SetActive(on);
            HidePlan();
        }

        public void HidePlan()
        {
            if(border) border.gameObject.SetActive(false);
            if(planGhost) planGhost.gameObject.SetActive(false);
            pasturePreview.gameObject.SetActive(false);
        }

        public Plot StructureUnder(Ray ray)
        {
            Plot best=null;
            float first=float.PositiveInfinity;
            foreach(var entry in tiles)
            {
                var p=entry.Key;
                if(p.piece==Piece.None || p.piece==Piece.Foundation) continue;
                var bounds=entry.Value.GetComponent<MeshRenderer>().bounds;
                if(!bounds.IntersectRay(ray,out float d) || d>=first) continue;
                best=p; first=d;
            }
            return best;
        }

        public void Survey(Vector3 focus,float zoom,float angle,bool home=false)
        {
            camera.fieldOfView=35;
            var rot=Quaternion.Euler(home?28:56,angle,0);
            camera.transform.SetPositionAndRotation(focus-rot*(Vector3.forward*zoom+Vector3.right*(zoom*.141f)),rot);
        }

        public void ShowPlan(Piece kind,int x,int z,int turn,bool valid,bool outline)
        {
            var data=Plans.Info(kind);
            int w=data.Width(turn),d=data.Depth(turn);
            if(w!=edgeWidth || d!=edgeDepth)
            {
                edgeWidth=w; edgeDepth=d;
                var m=new Model();
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(0,.167f,s*d*.5f,w+.066f,.05f,.076f,0xfff0a5);
                    m.Box(s*w*.5f,.167f,0,.076f,.05f,d,0xfff0a5);
                }
                Fill(border.GetComponent<MeshFilter>().sharedMesh,m);
            }
            border.position=new(x+(w-1)*.5f,0,z+(d-1)*.5f);
            border.gameObject.SetActive(true);
            if(outline) return;
            if(kind==Piece.Pasture) { PreviewPasture(x+3,z,valid); return; }
            if(ghostKind!=kind || ghostTurn!=turn)
            {
                ghostKind=kind; ghostTurn=turn;
                Fill(planGhost.GetComponent<MeshFilter>().sharedMesh,FarmModels.Tile(new Plot{piece=kind,turn=turn}));
            }
            planGhost.position=new(x,.062f,z);
            planGhost.GetComponent<MeshRenderer>().sharedMaterial=materials[valid?3:4];
            planGhost.gameObject.SetActive(true);
        }
    }
}
