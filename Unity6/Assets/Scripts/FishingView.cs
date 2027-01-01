using UnityEngine;

namespace DryCreek
{
    // The rod in hand, the line off its tip, the float on the water and the fish coming out of it.
    public sealed partial class RanchView
    {
        const int Strand=14; readonly Transform[] strand=new Transform[Strand]; Transform cork,caught; Tool caughtKind; float angler,rodBend,swung=-1,bob; Vector3 corkAt;
        static readonly Vector3 RodTip=new(-.034f,-.12f,-1.78f);

        public void Ripple(Vector3 at,float size) { Splash(at,size); var p=rings[(nextRing+rings.Length-1)%rings.Length]; p.position=new(at.x,at.y+.012f,at.z); }
        WorkPose Rodding()
        {
            // Back over the shoulder and out, then held up and steady. A fish on the line pulls the point down.
            float back=swung<0?0:Smooth(Mathf.InverseLerp(0,.30f,swung))*(1-Smooth(Mathf.InverseLerp(.34f,.52f,swung))),pull=rodBend*(1+.10f*Mathf.Sin(Time.time*23));
            return new WorkPose{weight=Smooth(angler),arm=Quaternion.Euler(30+52*back+9*pull,0,-8),support=Quaternion.Euler(33,18,10),curl=52+20*back,tool=Quaternion.Euler(30+72*back+13*pull,-3,0),lean=-3+10*back-5*pull,twist=6*back,apart=.22f};
        }
        // thrown is seconds since the cast, or less than nothing once the float is down.
        public void Angling(bool on,Vector3 at,float thrown,float strain,Tool fish,float dt,bool bite=false,float rising=0)
        {
            angler=Mathf.MoveTowards(angler,on?1:0,dt*5); rodBend=Toward(rodBend,strain,9,dt); swung=thrown; bob+=dt;
            if(!on) { if(cork) { cork.gameObject.SetActive(false); foreach(var s in strand) s.gameObject.SetActive(false); } if(caught) caught.gameObject.SetActive(false); return; }
            if(!cork)
            {
                var m=new Model{round=true}; m.Ball(0,.012f,0,.030f,.034f,.030f,0xc7a06a); m.Ball(0,.030f,0,.024f,.026f,.024f,0xb5372a); m.round=false; m.Post(0,0,.045f,.05f,.005f,0xe9dcc0,6); cork=Make("Float",m,at,layers[0]);
                for(int i=0;i<Strand;i++) { var l=new Model(); l.Rod(new(0,0,0),new(0,0,1),.0035f,.0035f,0xe6e0d0,4); strand[i]=Make("Line",l,at,layers[0]); strand[i].GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; }
            }
            var tip=held.TransformPoint(RodTip); bool landing=fish!=Tool.None;
            if(thrown>=0) { float f=Mathf.InverseLerp(.42f,.95f,thrown); corkAt=f<=0?tip+Vector3.down*.45f:Vector3.Lerp(tip,at,f)+Vector3.up*(4*f*(1-f)*1.3f); }
            else if(landing) corkAt=Vector3.Lerp(at,tip+Vector3.down*.55f,Smooth(Mathf.Clamp01(rising)))+Vector3.up*(Mathf.Sin(Mathf.Clamp01(rising)*Mathf.PI)*.35f);
            else corkAt=at+Vector3.up*(Mathf.Sin(bob*2.1f)*.008f-(bite?.07f+.03f*Mathf.Sin(bob*19):0)-strain*.03f);
            cork.gameObject.SetActive(thrown<0 || thrown>.42f); cork.SetPositionAndRotation(corkAt,Quaternion.Euler(Mathf.Sin(bob*1.7f)*7,0,Mathf.Cos(bob*1.3f)*7));
            float sag=landing?.02f:thrown>=0?.25f:Mathf.Lerp(.55f,.02f,Mathf.Clamp01(strain*2.2f)); var last=tip; float drop=Mathf.Max(.1f,tip.y-corkAt.y);
            for(int i=0;i<Strand;i++)
            {
                float t=(i+1f)/Strand; var next=Vector3.Lerp(tip,corkAt,t)-Vector3.up*(4*t*(1-t)*sag*Mathf.Min(1,drop*.5f)); var way=next-last; strand[i].gameObject.SetActive(way.sqrMagnitude>1e-6f);
                if(way.sqrMagnitude>1e-6f) { strand[i].SetPositionAndRotation(last,Quaternion.LookRotation(way)); strand[i].localScale=new(1,1,way.magnitude); } last=next;
            }
            if(!landing) { if(caught) caught.gameObject.SetActive(false); return; }
            if(!caught || caughtKind!=fish) { if(caught) UnityEngine.Object.Destroy(caught.gameObject); caughtKind=fish; var m=ItemModels.Icon(fish); caught=Make("Catch",m,corkAt,layers[0]); }
            bool live=fish is Tool.Trout or Tool.Rainbow; caught.gameObject.SetActive(true); caught.position=corkAt-Vector3.up*(live?.36f:.22f); caught.rotation=live?Quaternion.Euler(0,bob*40,0)*Quaternion.Euler(Fishy,0,Mathf.Sin(bob*17)*14):Quaternion.Euler(0,bob*60,0); caught.localScale=Vector3.one*(live?1:.4f);
        }
        const float Fishy=90;
    }
}
