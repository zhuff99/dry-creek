using UnityEngine;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        Place place;
        readonly Transform[] layers = new Transform[8];
        readonly Transform[] flames = new Transform[8];
        readonly Transform[] people = new Transform[4];

        void CreatePlaces()
        {
            for(int i=0;i<layers.Length;i++)
            {
                var layer = new GameObject(((Place)i).ToString()).transform;
                layer.SetParent(root,false);
                layers[i]=layer;
                layer.gameObject.SetActive(i==0 || i==(int)Place.Town);
            }
            layers[(int)Place.Town].localPosition=new(Country.TownX,0,Country.TownZ);
            Furnish(Place.Town);
        }

        public Transform Person(int index) => people[index];

        void Furnish(Place area)
        {
            var parent=layers[(int)area];
            if(parent.childCount>0) return;
            if(area==Place.Cellar) Make("Cheese cellar",Rooms.Cellar(),Vector3.zero,parent);
            else if(area==Place.Barn) FurnishBarn(parent);
            else if(area==Place.Town)
            {
                Make("Main Street",MainStreet.Street(),Vector3.zero,parent);
                Make("Town well",Frontier.Well(true),new(-4,0,-5),parent);
                for(int i=0;i<4;i++) people[i]=Make(MainStreet.Folk[i],MainStreet.Person(i),new(-9+i*6,0,.53f),parent);
            }
            else if(area==Place.Cabin)
            {
                Make("Home",Rooms.Cabin(),Vector3.zero,parent);
                hatch=Make("Cellar hatch",Rooms.Hatch(),new(-1.63f,0,-.39f),parent);
                for(int i=0;i<flames.Length;i++)
                {
                    var mesh=new Model();
                    mesh.Post(0,0,0,i==7?.164f:.67f,i==7?.052f:.153f,i%2==0?0xff7626:0xffd35c,6,0);
                    flames[i]=Make("Firelight",mesh,i==7 ? new(2.95f,1.51f,-.1f) :
                        new(2.96f+(i-3)*.149f,.39f,2.73f+.07f*(i%2)),parent,2);
                }
            }
            else if(area==Place.Store || area==Place.Workshop || area==Place.Smithy)
            {
                bool shop=area==Place.Store;
                Make(shop?"General store":area.ToString(),Rooms.Shop(area),Vector3.zero,parent);
                Make(shop?"Amos Pruitt":area==Place.Smithy?"Ruth Reed":"Elias Boone",MainStreet.Person(shop?4:area==Place.Smithy?6:5),new(0,.26f,2.64f),parent).localScale=Vector3.one*1.12f;
            }
        }

        public void Show(Place next,Vector3 pos,Vector3 direction)
        {
            layers[(int)place].gameObject.SetActive(false);
            place=next;
            Furnish(next);
            layers[(int)Place.Town].gameObject.SetActive(next==Place.Ranch);
            if(hatch) hatch.gameObject.SetActive(ranch.expanded);
            layers[(int)place].gameObject.SetActive(true);
            player.rotation=Quaternion.LookRotation(-direction);
            player.position=pos+Vector3.up*Height(pos);
            if(!Rooms.Inside(next)) Stream(pos,70);
            held.gameObject.SetActive(!Rooms.Inside(place));
            tracer.gameObject.SetActive(false);
            Selection(null);
            ResetCamera(pos);
            if(!Rooms.Inside(next) && Country.Town(pos.x,pos.z)) yaw=0;
            if(Rooms.Inside(next)) { yaw=0; pitch=41; }
        }

        void RoomCamera()
        {
            var rot=Quaternion.Euler(41,0,0);
            float zoom=Mathf.Max(17.65f,22f/camera.aspect);
            if(place==Place.Barn) zoom=Mathf.Max(22.2f,27f/camera.aspect);
            camera.transform.SetPositionAndRotation(Vector3.up*(place==Place.Barn?.73f:.89f)-rot*Vector3.forward*zoom,rot);
            camera.backgroundColor=new Color(.085f,.069f,.093f);
            sun.transform.rotation=Quaternion.Euler(54,26,0);
            sun.intensity=1;
            if(place==Place.Barn) { AnimateBarn(); return; }
            if(place!=Place.Cabin) return;
            for(int i=0;i<flames.Length;i++)
            {
                var f=flames[i];
                f.localScale=new Vector3(1,.88f+.23f*Mathf.Sin(Time.time*9+i*3)+.13f*Mathf.Cos(Time.time*16+i),1);
                f.localRotation=Quaternion.Euler(0,0,9*Mathf.Sin(Time.time*6+i));
            }
        }
    }
}
