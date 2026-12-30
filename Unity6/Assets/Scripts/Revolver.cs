using UnityEngine;

namespace DryCreek
{
    [System.Serializable]
    public sealed class Revolver
    {
        public float reach,snap,steady,moving,settle,recoil,walk,interval,load;
        public static Revolver Read() => JsonUtility.FromJson<Revolver>(Resources.Load<TextAsset>("Revolver").text);
    }

    public partial class RanchGame
    {
        Revolver gun;
#if UNITY_EDITOR
        bool tuning;
        string gunBackup;

        bool OverTuner()
        {
            Vector3 mouse=Input.mousePosition;
            return tuning && mouse.x<446*Scale && mouse.y>Screen.height-558*Scale;
        }

        void WeaponTuner()
        {
            Frame(20,20,420,530);
            Text(38,30,400,"Revolver     /     F3",23,Gold,true);
            Text(38,68,396,aiming?"Spread    "+spread.ToString("0.0")+" degrees off center":"Q to draw    /    Hold right to preview",16,Muted);
            float y=103;
            void Slide(string title,ref float value,float min,float max)
            {
                Text(38,y,136,title,15,Ivory);
                value=GUI.HorizontalSlider(new(180,y+8,165,21),value,min,max);
                Text(350,y,67,value.ToString("0.00"),15,Gold,false,TextAnchor.MiddleRight);
                y+=29;
            }
            Slide("Range in tiles",ref gun.reach,5,90);
            Slide("Snap spread",ref gun.snap,0,12);
            Slide("Steady spread",ref gun.steady,0,12);
            Slide("Moving spread",ref gun.moving,0,12);
            Slide("Settle time",ref gun.settle,.05f,3);
            Slide("Recoil",ref gun.recoil,0,12);
            Slide("Walk multiplier",ref gun.walk,0,1);
            Slide("Shot interval",ref gun.interval,.05f,3);
            Slide("Reload time",ref gun.load,.05f,3);
            bool Action(int n,string title) => Button(new(36+n%3*131,377+n/3*40,126,36),title);
            gunBackup??=JsonUtility.ToJson(gun,true);
            string json=JsonUtility.ToJson(gun,true);
            if(Action(0,json==gunBackup?"Save":"Save *"))
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath,"Resources/Revolver.json"),json);
                UnityEditor.AssetDatabase.ImportAsset("Assets/Resources/Revolver.json");
                gunBackup=json;
                Tell("Saved Revolver.json");
            }
            if(Action(1,"Reset")) gun=JsonUtility.FromJson<Revolver>(gunBackup);
            if(Action(2,"+24 rounds")) state.Add(Tool.Rounds,24);
            if(Action(3,"Bottles"))
                for(int i=6;i<9;i++) { life[i]=1; animals[i].gameObject.SetActive(true); }
            if(Action(4,"Hurt 2")) Bite();
            if(Action(5,"Heal")) state.health=10;
            if(Action(6,"Tire 25")) state.energy=Mathf.Max(0,state.energy-25);
            if(Action(7,"Rest")) state.energy=state.limit=100;
            if(Action(8,"+1 hour")) state.AdvanceMinutes(60);
            if(Action(9,"+$100")) state.cash+=100;
            if(Action(10,"+10 wood")) state.Add(Tool.Wood,10);
            if(Action(11,"Night")) state.AdvanceMinutes(1310-state.minutes);
        }
#endif
    }
}
