using UnityEngine;
using static DryCreek.Model;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        Transform sward,pasturePreview;
        int grassDay,revision=-1;
        Pasture activeField;
        readonly Plot[] stops=new Plot[6];
        readonly float[] waitForGrass=new float[6];
        static readonly Vector3 Neck=new(0,.869f,-.308f);

        void CreatePastureView()
        {
            sward=Make("Pasture grass",new Model(),Vector3.zero);
            var m=new Model();
            for(int x=-3;x<=3;x++)
            for(int z=0;z<=5;z++)
            {
                bool edgeX=Mathf.Abs(x)==3,edgeZ=z==0 || z==5;
                if(!edgeX && !edgeZ) continue;
                if(z==0 && x==0)
                {
                    m.Box(0,.53f,0,1.12f,.09f,.08f,0xffffff,0,0,32);
                    continue;
                }
                m.Box(x,.54f,z,.17f,1.08f,.17f,0xffffff);
                for(int k=0;k<2;k++)
                {
                    float y=.34f+k*.413f;
                    if(edgeZ && x<3) m.Box(x+.5f,y,z,1,.105f,.09f,0xffffff);
                    if(edgeX && z<5) m.Box(x,y,z+.5f,.09f,.105f,1,0xffffff);
                }
            }
            pasturePreview=Make("Pasture plan",m,Vector3.zero,null,3);
            pasturePreview.gameObject.SetActive(false);
        }

        public void PreviewPasture(int x,int z,bool ready)
        {
            pasturePreview.position=new(x,0,z);
            pasturePreview.GetComponent<MeshRenderer>().sharedMaterial=materials[ready?3:4];
            pasturePreview.gameObject.SetActive(true);
        }

        void GrowGrass()
        {
            revision=ranch.grassRevision; grassDay=ranch.day;
            var m=new Model();
            foreach(var field in ranch.pastures)
            foreach(var p in field.ground)
            {
                bool cut=p.freshOn>ranch.day;
                float tint=RanchLand.Noise(p.x,p.z,7);
                int green=Kits.Real?cut?0xa08c58:tint>.57f?0x8d8a4c:0x969050:cut?0x929844:tint>.57f?0x709b47:0x7fa347;
                m.Box(p.x,.014f,p.z,1.002f,.024f,1.002f,green);
                if(ranch.Winter) continue;
                if(Kits.Real)
                {
                    for(int j=0;j<(cut?4:7);j++) { float q=RanchLand.Noise(p.x*7+j,p.z*5,31),r=RanchLand.Noise(p.x*3,p.z*11+j,32); Kits.Grass(m,p.x+(j%3-1)*.33f+(q-.5f)*.25f,.02f,p.z+(j/3-1)*.33f+(r-.5f)*.25f,cut?.09f:.15f+.16f*q,j%3==0?0x9fb04a:j%3==1?0x5f8234:0x86a53c,r); }
                    if(!cut && tint>.42f && tint<.62f) Kits.Flowers(m,p.x+tint-.5f,.02f,p.z+.2f,1.15f,(tint-.42f)*5);
                    continue;
                }
                m.sway=.2f;
                for(int j=0;j<(cut?14:46);j++)
                {
                    float x=p.x+m.Rand(-.5f,.5f),z=p.z+m.Rand(-.5f,.5f);
                    float h=cut?.089f:m.Rand(.13f,.28f);
                    int c=j%3==0?0xb0c44d:j%3==1?0x5a892f:0x96b841;
                    m.Tri(P(x-.057f,.021f,z),P(x+.057f,.021f,z),P(x+.067f,h,z+.032f),c);
                    m.Tri(P(x,.021f,z-.047f),P(x,.021f,z+.047f),P(x+.015f,h*.83f,z-.069f),c);
                    if(j==10 && tint>.42f) m.Rock(x,h,z,.06f,.039f,.061f,tint>.72f?0xffc437:0xfff6d5,4);
                }
                m.sway=0;
            }
            Fill(sward.GetComponent<MeshFilter>().sharedMesh,m); Furnish(sward,Things(m));
        }

        // Only step to neighboring pasture cells. Reserve both ends until a step finishes.
        float Clearance(Plot p,int pen)
        {
            float gap=10000;
            for(int i=0;i<6;i++)
            {
                if(i==pen || stops[i]==null) continue;
                gap=Mathf.Min(gap,(Spot(p)-Spot(stops[i])).sqrMagnitude);
                gap=Mathf.Min(gap,(Spot(p)-residents[i].position).sqrMagnitude);
            }
            return gap;
        }

        void DrawPastures(float dt)
        {
            if(revision!=ranch.grassRevision || grassDay!=ranch.day) GrowGrass();
            var field=ranch.Outside?ranch.grazing:null;
            if(field!=activeField)
            {
                if(activeField==null || activeField.gate!=field?.gate)
                    System.Array.Clear(stops,0,6);
                activeField=field;
            }
            if(field==null)
            {
                foreach(var body in residents)
                    if(body && body.parent==layers[0]) body.gameObject.SetActive(false);
                return;
            }
            Furnish(Place.Barn);
            for(int i=0;i<6;i++)
            {
                var a=ranch.InPen(i);
                var body=residents[i];
                body.gameObject.SetActive(a!=null);
                if(a==null) { stops[i]=null; continue; }
                if(body.parent!=layers[0]) body.SetParent(layers[0],false);
                if(stops[i]==null)
                {
                    float best=-1;
                    foreach(var p in field.ground)
                    {
                        float score=Clearance(p,i)+RanchLand.Noise(p.x,p.z,i+1)*.82f;
                        if(score>best) { stops[i]=p; best=score; }
                    }
                    waitForGrass[i]=.45f+i*.36f;
                    body.position=Spot(stops[i]);
                    body.rotation=Quaternion.Euler(0,i%2==0?-52:39,0);
                }
                var goal=Spot(stops[i]);
                Vector3 from=body.position; from.y=0;
                if((goal-from).sqrMagnitude>4) from=goal;
                bool walking=(goal-from).sqrMagnitude>.0001f;
                float t=Time.time+i*2.18f;
                float love=Mathf.Clamp01(petTimes[i]-Time.time);
                if(walking)
                {
                    body.rotation=Quaternion.RotateTowards(body.rotation,Quaternion.LookRotation(from-goal),dt*(a.Cow?95:285));
                    from=Vector3.MoveTowards(from,goal,dt*(a.Cow?.72f:1.08f));
                }
                else if((waitForGrass[i]-=dt)<=0)
                {
                    waitForGrass[i]=(a.Cow?5.5f:1.6f)+Mathf.Repeat(t*2.11f,a.Cow?6:2.6f);
                    int offset=(int)(t*3)%4;
                    for(int j=0;j<4;j++)
                    {
                        int k=(j+offset)%4;
                        var next=ranch.At(stops[i].x+(k==0?1:k==1?-1:0),stops[i].z+(k==2?1:k==3?-1:0));
                        if(!field.ground.Contains(next) || Clearance(next,i)<.97f) continue;
                        stops[i]=next; break;
                    }
                }
                float size=(a.Cow?.80f:.82f)*(a.Adult?1:.69f+a.caredDays*.09f);
                body.localScale=Vector3.one*size;
                body.position=from+Vector3.up*(.04f+love*Mathf.Abs(Mathf.Sin(love*9))*.21f);
                if(a.Cow) { body.position=from+Vector3.up*(love*Mathf.Abs(Mathf.Sin(love*9))*.06f); GrowCow(i,a.Adult,a.caredDays); MoveCow(i,walking?.72f:0,!walking && waitForGrass[i]>.5f,love,dt); continue; }
                float dip=walking?0:Mathf.SmoothStep(0,1,Mathf.Sin(t*4.8f)+.46f);
                heads[i].localPosition=Neck-Vector3.up*dip*.42f;
                heads[i].localRotation=Quaternion.Euler(-dip*33,Mathf.Sin(t)*12,love*15);
                for(int k=0;k<2;k++)
                    feet[i,k].localRotation=Quaternion.Euler(walking?(k==0 || k==3?1:-1)*Mathf.Sin(t*11)*24:0,0,0);
            }
        }
    }
}
