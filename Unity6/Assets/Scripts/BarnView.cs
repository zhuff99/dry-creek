using UnityEngine;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        readonly Transform[] residents=new Transform[6],fodder=new Transform[6],drinks=new Transform[6];
        readonly float[] petTimes=new float[6];

        public Vector3 PenPosition(int i) => residents[i].position;
        public void Affection(int i) => petTimes[i]=Time.time+1;

        void FurnishBarn(Transform parent)
        {
            Make("Stock barn",BarnModels.Interior(),Vector3.zero,parent);
            for(int i=0;i<6;i++)
            {
                bool cow=i<3;
                float z=3.16f*(1-i%3),x=cow?-2.09f:2.09f;
                residents[i]=cow?NewCow(i,parent):NewHen(i,parent);
                var food=new Model();
                food.Box(0,.558f,0,.558f,.091f,.62f,0xfac64d);
                for(int j=0;j<23;j++) food.Box(food.Rand(-.19f,.19f),food.Rand(.591f,.69f),
                    food.Rand(-.23f,.23f),.18f,.043f,.055f,0xffdf71,0,food.Rand(-50,50),food.Rand(-38,38));
                fodder[i]=Make("Hay",food,new(x,0,z+.375f),parent);
                var water=new Model();
                water.Box(0,.566f,0,.557f,.017f,.625f,Model.Still);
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
                float t=Time.time*.63f+i*2.19f;
                float love=Mathf.Clamp01(petTimes[i]-Time.time);
                float bounce=.12f*Mathf.Abs(Mathf.Sin(love*9))*love;
                if(!cow) { PenHen(i,animal,love,dt); continue; }
                float size=animal.Adult?1:.64f+animal.caredDays*.086f;
                // Cattle stand, chew and put their heads down to what hay there is.
                body.position=new(-3.86f,.034f+bounce,3.16f*(1-i%3)); body.localScale=Vector3.one*size*.92f; body.rotation=Quaternion.Euler(0,-62+Mathf.Sin(t*.31f)*5,0); GrowCow(i,animal.Adult,animal.caredDays); MoveCow(i,0,animal.fed && Mathf.Sin(t*.6f)>.2f,love,dt);
            }
        }
    }
}
