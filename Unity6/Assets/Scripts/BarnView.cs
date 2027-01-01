using UnityEngine;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        readonly Transform[] residents=new Transform[6],heads=new Transform[6],fodder=new Transform[6],drinks=new Transform[6];
        readonly Transform[,] feet=new Transform[6,4];
        readonly float[] petTimes=new float[6];

        public Vector3 PenPosition(int i) => residents[i].position;
        public void Affection(int i) => petTimes[i]=Time.time+1;

        void FurnishBarn(Transform parent)
        {
            Make("Stock barn",BarnModels.Interior(),Vector3.zero,parent);
            for(int i=0;i<6;i++)
            {
                bool cow=i<3; int pen=i;
                float z=3.16f*(1-i%3),x=cow?-2.09f:2.09f;
                var body=residents[i]=cow?NewCow(i,parent):Keep("Stock body "+i,()=>Beasts.Body(pen),Vector3.zero,parent);
                if(!cow)
                {
                    heads[i]=Keep("Stock head "+i,()=>Beasts.Head(pen),Neck,body);
                    for(int k=0;k<2;k++) feet[i,k]=Keep("Stock leg "+i,()=>Beasts.Leg(false,pen),new((k%2==0?-1:1)*.112f,.324f,0),body);
                }
                var food=new Model();
                food.Box(0,.558f,0,.558f,.091f,.62f,0xfac64d);
                for(int j=0;j<23;j++) food.Box(food.Rand(-.19f,.19f),food.Rand(.591f,.69f),
                    food.Rand(-.23f,.23f),.18f,.043f,.055f,0xffdf71,0,food.Rand(-50,50),food.Rand(-38,38));
                fodder[i]=Make("Hay",food,new(x,0,z+.375f),parent);
                var water=new Model();
                water.Box(0,.566f,0,.557f,.017f,.625f,0x4faeb6);
                drinks[i]=Make("Water",water,new(x,0,z-.375f),parent);
            }
        }

        void AnimateBarn(float dt)
        {
            activeField=null;
            for(int i=0;i<6;i++)
            {
                var animal=ranch.InPen(i);
                var body=residents[i];
                if(body.parent!=layers[(int)Place.Barn]) body.SetParent(layers[(int)Place.Barn],false);
                body.gameObject.SetActive(animal!=null && !ranch.Outside);
                fodder[i].gameObject.SetActive(animal!=null && animal.fed);
                drinks[i].gameObject.SetActive(animal!=null && animal.watered);
                if(animal==null || ranch.Outside) continue;
                bool cow=animal.Cow;
                float t=Time.time*(cow?.63f:1.2f)+i*2.19f;
                float love=Mathf.Clamp01(petTimes[i]-Time.time);
                float stroll=Mathf.Sin(t*.73f);
                float bounce=.12f*Mathf.Abs(Mathf.Sin(love*9))*love;
                float size=animal.Adult?1:(cow?.64f:.62f)+animal.caredDays*.086f;
                body.position=new((cow?-3.86f:3.84f)+.32f*stroll,.034f+bounce,3.16f*(1-i%3)+.34f*Mathf.Sin(t*.48f));
                body.localScale=Vector3.one*size;
                body.rotation=Quaternion.Euler(0,(cow?-47:36)+Mathf.Sin(t*.53f)*16,0);
                // Cattle stand, chew and put their heads down to what hay there is.
                if(cow)
                {
                    body.position=new(-3.86f,.034f+bounce,3.16f*(1-i%3)); body.localScale=Vector3.one*size*.92f; body.rotation=Quaternion.Euler(0,-62+Mathf.Sin(t*.31f)*5,0); GrowCow(i,animal.Adult,animal.caredDays); MoveCow(i,0,animal.fed && Mathf.Sin(t*.6f)>.2f,love,dt); continue;
                }
                heads[i].localPosition=Neck; float bob=Mathf.Sin(t*3)*6;
                heads[i].localRotation=Quaternion.Euler(bob-13*Mathf.Max(0,Mathf.Sin(t*2)),16*Mathf.Sin(t),love*13);
                for(int k=0;k<2;k++) feet[i,k].localRotation=Quaternion.Euler(
                    (k==0 || k==3?1:-1)*Mathf.Cos(t*.73f)*Mathf.Sin(t*6)*14,0,0);
            }
        }
    }
}
