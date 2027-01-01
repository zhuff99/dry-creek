using UnityEngine;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        float workLeft;
        const float StrokeTime=.33f;
        bool picking;
        bool carrying => carried!=Tool.None && (carried<=Tool.Saw || carried is Tool.HaySeed or Tool.Rod);
        readonly Transform[] drops=new Transform[12];

        public void Swing(bool harvest=false)
        {
            picking=harvest && carried!=Tool.Scythe;
            workLeft=StrokeTime;
        }

        struct WorkPose
        {
            public float weight,lean,twist,sink,curl,pour,apart;
            public Quaternion arm,support,tool;
            public Vector3 grip;        // Where the back hand goes on a long handle, from between the feet.
        }

        WorkPose Stroke()
        {
            if(carried==Tool.Rod && !gunShown) return angler>0?Rodding():default;
            if(workLeft<=0 || gunShown) return default;
            float t=1-workLeft/StrokeTime;
            // Ease into the backswing, accelerate into contact, then recover.
            float w=Smooth(Mathf.Clamp01(Mathf.Min(t/.32f,(1-t)/.34f)));
            float hit=Smooth(Mathf.InverseLerp(.31f,.57f,t));
            var p=new WorkPose{weight=w,support=Quaternion.Euler(-25,0,25)};
            float arm,blade,yaw=-13,roll=0;
            if(picking || !carrying)
            {
                // Leave the implement low and gather with the free hand.
                p.support=Quaternion.Euler(52-24*hit,15,4);
                p.lean=-35; p.twist=19; p.sink=.14f;
                arm=-10; blade=20; yaw=18;
            }
            else if(carried==Tool.Water)
            {
                p.lean=-13; p.twist=-10; p.sink=.04f;
                arm=60; p.curl=13; blade=-39; yaw=-8;
                p.pour=Mathf.Clamp01((w-.55f)*3);
            }
            else if(carried is Tool.Corn or Tool.Beans or Tool.HaySeed)
            {
                arm=29+29*hit; blade=-15-46*hit; roll=hit*55;
                p.twist=12-32*hit; p.lean=-18; p.sink=.064f;
                p.support=Quaternion.Euler(45-62*hit,10,10);
            }
            else if(carried==Tool.Scythe)
            {
                float sweep=Smooth(Mathf.InverseLerp(.22f,.77f,t));
                p.twist=34-76*sweep; p.lean=-26; p.sink=.088f;
                arm=56; blade=-28; yaw=55-118*sweep; roll=74;
                p.support=Quaternion.Euler(-26+46*sweep,0,34);
            }
            else if(carried==Tool.Saw)
            {
                float push=Mathf.Sin(4*Mathf.PI*t);
                p.lean=-21; p.twist=-8-9*push; p.sink=.055f;
                arm=41+20*push; p.curl=30-20*push; blade=-9;
                p.support=Quaternion.Euler(46,15,0);
            }
            else
            {
                // A sideways chop, short hammer stroke, or a long ground strike.
                bool chop=carried==Tool.Axe, hammering=carried==Tool.Hammer;
                p.twist=(chop?30:12)-(chop?55:28)*hit;
                p.lean=6-(chop?17:30)*hit; p.sink=.082f*hit;
                p.curl=(1-hit)*(hammering?52:35)+6;
                arm=Mathf.Lerp(hammering?51:83,chop?65:50,hit);
                blade=Mathf.Lerp(chop?42:74,chop?-5:carried==Tool.Pick?-12:-21,hit);
                yaw=Mathf.Lerp(chop?48:14,-13,hit);
                roll=chop?65:0;
                p.support=Quaternion.Euler(39-68*hit,12,17);
            }
            p.arm=Quaternion.Euler(arm,0,-11);
            p.tool=Quaternion.Euler(blade,yaw,roll);
            if(longTool) TwoHanded(ref p,t,hit);
            p.lean*=w; p.twist*=w; p.sink*=w;
            return p;
        }

        // The head goes up behind the shoulder and comes down in front, and the front hand slides back to meet the other.
        void TwoHanded(ref WorkPose p,float t,float hit)
        {
            Quaternion Along(Vector3 to,Vector3 up) => Quaternion.LookRotation(-to,up);
            if(picking) { p.grip=new(-.20f,.74f,-.18f); p.tool=Along(new(.32f,.05f,-.10f),Vector3.up); p.apart=.30f; p.lean=-24; p.twist=9; return; }
            if(carried==Tool.Scythe)
            {
                float sweep=Smooth(Mathf.InverseLerp(.22f,.80f,t)),yaw=Mathf.Lerp(-62,58,sweep)*Mathf.Deg2Rad; var to=new Vector3(Mathf.Sin(yaw)*.82f,-.57f,-Mathf.Cos(yaw)*.82f);
                p.grip=new(Mathf.Lerp(-.22f,-.04f,sweep),.86f,Mathf.Lerp(-.20f,-.33f,sweep)); p.tool=Along(to,Vector3.Cross(to,new Vector3(Mathf.Cos(yaw),0,Mathf.Sin(yaw)))*.35f-new Vector3(Mathf.Cos(yaw),0,Mathf.Sin(yaw))); p.apart=.30f;
                p.twist=26-54*sweep; p.lean=-15; p.sink=.05f; return;
            }
            bool chop=carried==Tool.Axe; float slide=Smooth(hit);
            var back=chop?Along(new(-.62f,.66f,.40f),new Vector3(-.4f,-.6f,.6f)):Along(new(-.40f,.82f,.40f),new Vector3(0,.45f,1));
            var down=chop?Along(new(.20f,-.20f,-.95f),new Vector3(-1,.22f,-.25f)):Along(new(.03f,-.80f,-.60f),new Vector3(0,.6f,-.8f));
            p.tool=Quaternion.Slerp(back,down,hit);
            p.grip=Vector3.Lerp(chop?new Vector3(-.17f,1.06f,-.20f):new(-.13f,1.10f,-.22f),chop?new Vector3(-.06f,.88f,-.36f):new(-.07f,.80f,-.36f),hit)+new Vector3(0,0,-.10f)*Mathf.Sin(hit*Mathf.PI);
            p.apart=Mathf.Lerp(.36f,.15f,slide);
            p.twist=(chop?24:9)-(chop?44:15)*hit; p.lean=5-(chop?15:25)*hit; p.sink=(chop?.045f:.075f)*hit;
        }

        // A small reusable spray follows the actual spout as the can tips.
        void Pour(float flow)
        {
            if(flow<=0 && !drops[0]) return;
            var spout=held.TransformPoint(new Vector3(0,.085f,-.50f));
            float height=Mathf.Max(.01f,spout.y-Height(player.position));
            for(int i=0;i<drops.Length;i++)
            {
                if(!drops[i])
                {
                    var m=new Model();
                    m.Ball(0,0,0,.021f,.048f,.021f,0x7bdbff);
                    drops[i]=Make("Sprinkle",m,spout,root,2);
                }
                var drop=drops[i];
                drop.gameObject.SetActive(flow>0);
                if(flow<=0) continue;
                float t=Mathf.Repeat(i*.58333f-workLeft*5,1);
                drop.localScale=Vector3.one*flow;
                drop.position=spout+player.rotation*new Vector3(Mathf.Sin(i*2)*(.04f+.15f*t),
                    -height*t*t,-t*(.38f+.16f*Mathf.Cos(i*5)));
            }
        }
    }
}
