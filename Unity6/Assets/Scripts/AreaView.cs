using UnityEngine;

namespace DryCreek
{
    public sealed partial class RanchView
    {
        Place place;
        readonly Transform[] layers = new Transform[9];
        readonly Transform[] flames = new Transform[8];
        readonly Transform[] potSteam = new Transform[5];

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
            Furnish(Place.Town); RaiseTown();
        }

        void Furnish(Place area)
        {
            var parent=layers[(int)area];
            if(area==Place.Indoors) { EnterRoom(); return; }
            if(parent.childCount>0) return;
            if(area==Place.Cellar) Make("Cheese cellar",Rooms.Cellar(),Vector3.zero,parent);
            else if(area==Place.Barn) FurnishBarn(parent);
            else if(area==Place.Town)
            {
                Make("Town well",Frontier.Well(true),new(Town.WellX,0,Town.WellZ),parent);
            }
            else if(area==Place.Cabin)
            {
                Make("Home",Rooms.Cabin(),Vector3.zero,parent);
                for(int i=0;i<potSteam.Length;i++) potSteam[i]=Puff("Hearth steam",0xfff4d6,parent);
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
                int keeper=MainStreet.Keeper(area); clerk[(int)area]=Make(Townsfolk.All[keeper].name,MainStreet.Person(keeper),new(0,.26f,2.64f+Rooms.Deep(area)),parent); clerk[(int)area].localScale=Vector3.one*1.12f;
            }
        }

        public void Show(Place next,Vector3 pos,Vector3 direction)
        {
            layers[(int)place].gameObject.SetActive(false);
            place=next; settled=false;
            Furnish(next);
            layers[(int)Place.Town].gameObject.SetActive(next==Place.Ranch);
            if(hatch) hatch.gameObject.SetActive(ranch.expanded);
            layers[(int)place].gameObject.SetActive(true);
            player.rotation=Quaternion.LookRotation(-direction);
            player.position=pos+Vector3.up*Height(pos);
            lastStep=pos; phase=gait=stride=turn=turnStep=workLeft=0;
            drive=brakeLean=braceWeight=punch=punchTo=sideways=sidewaysTo=0;
            hitTime=2; stow=0; motion=Vector3.back;
            strike=null; Pour(0);
            if(!Rooms.Inside(next)) { Stream(pos,70); PlaceTown(Country.TownDistance(pos.x,pos.z)<90); }
            held.gameObject.SetActive(!Rooms.Inside(place));
            tracer.gameObject.SetActive(false);
            Selection(null);
            Following=false;
            if(skyBox) skyBox.gameObject.SetActive(false);
            ResetCamera(pos);
            if(!Rooms.Inside(next) && Country.Town(pos.x,pos.z)) yaw=0;
            if(Rooms.Inside(next)) { yaw=0; pitch=41; }
        }

        Vector3 roomEye; bool settled;
        void RoomCamera(Vector3 pos,float dt)
        {
            var rot=Quaternion.Euler(41,0,0);
            // A big room draws the camera back a little, and it follows you to the far corners.
            float wide=Rooms.Wide(place),deep=Rooms.Deep(place),reach=1+.040f*wide+.032f*deep,seen=7.9f*reach*Mathf.Min(1,camera.aspect/1.778f);
            float sideways=Mathf.Max(0,5.7f+wide-seen),along=Mathf.Max(0,4.7f+deep-5.0f*reach);
            var goal=new Vector3(Mathf.Clamp(pos.x,-sideways,sideways),0,Mathf.Clamp(pos.z,-along,along));
            roomEye=settled && dt>0?Vector3.Lerp(roomEye,goal,1-Mathf.Exp(-dt*4)):goal; settled=true;
            float zoom=Mathf.Max(17.65f,22f/camera.aspect)*reach;
            if(place==Place.Barn) zoom=Mathf.Max(22.2f,27f/camera.aspect);
            camera.transform.SetPositionAndRotation(roomEye+Vector3.up*(place==Place.Barn?.73f:.89f)-rot*Vector3.forward*zoom,rot);
            camera.backgroundColor=new Color(.085f,.069f,.093f);
            sun.transform.rotation=Quaternion.Euler(54,26,0);
            sun.intensity=1;
            if(place==Place.Barn) { AnimateBarn(dt); return; }
            if(place!=Place.Cabin) return;
            for(int i=0;i<potSteam.Length;i++)
            {
                float age=Mathf.Repeat(Time.time*.58f+i/(float)potSteam.Length,1);
                var puff=potSteam[i];
                puff.localPosition=new Vector3(2.96f+.09f*Mathf.Sin(i*9+age*4),1.08f+age*.65f,2.39f);
                puff.localScale=new Vector3(.18f,.28f,.2f)*(1+age);
                Fade(puff,Mathf.Sin(age*Mathf.PI)*.38f);
            }
            for(int i=0;i<flames.Length;i++)
            {
                var f=flames[i];
                f.localScale=new Vector3(1,.88f+.23f*Mathf.Sin(Time.time*9+i*3)+.13f*Mathf.Cos(Time.time*16+i),1);
                f.localRotation=Quaternion.Euler(0,0,9*Mathf.Sin(Time.time*6+i));
            }
        }
    }
}
