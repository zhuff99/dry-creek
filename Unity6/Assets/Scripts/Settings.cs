using System;
using System.IO;
using UnityEngine;

namespace DryCreek
{
    // The developer switches, as they were last left.
    [Serializable]
    public class DevChoices
    {
        public bool god,money,building,freeze,instant,unlocked,hud;
        public Sky weather;
    }

    // How the game looks, sounds and handles. Kept apart from the ranch saves.
    [Serializable]
    public class Preferences
    {
        public float master=1,music=.7f,effects=1,turn=1,zoom=1,size=1,day=1;
        public bool invert,overhead,walk,fullscreen=true,vsync=true,realistic=true;
        public DevChoices dev=new();

        public void Tidy()
        {
            dev??=new();
            if(dev.weather<Sky.Auto || dev.weather>Sky.Snow) dev.weather=Sky.Auto;
            float Fit(float v,float low,float high,float plain) => float.IsNaN(v)?plain:Mathf.Clamp(v,low,high);
            master=Fit(master,0,1,1); music=Fit(music,0,1,.7f); effects=Fit(effects,0,1,1);
            turn=Fit(turn,.25f,2.5f,1); zoom=Fit(zoom,.25f,2.5f,1); size=Fit(size,.8f,1.15f,1); day=Fit(day,1,2,1);
        }
    }

    public partial class RanchGame
    {
        Preferences prefs=new();
        bool settingsOpen,guideOpen,confirmQuit;
        bool paused => settingsOpen || guideOpen;
        int sliding=-1;
        static string PrefsFile => Path.Combine(Application.persistentDataPath,"settings.json");

        void LoadPrefs()
        {
            // The checks always run with the plain settings.
            if(!capture)
            {
                try { if(File.Exists(PrefsFile)) prefs=JsonUtility.FromJson<Preferences>(File.ReadAllText(PrefsFile))??new(); }
                catch(Exception ex) { Debug.LogWarning("Settings could not be read / "+ex.Message); prefs=new(); }
                prefs.fullscreen=Screen.fullScreen;
            }
            prefs.Tidy(); ApplyPrefs();
            hudInPictures=prefs.dev.hud;
        }

        void ApplyPrefs()
        {
            if(capture) return;
            AudioListener.volume=prefs.master;
            sound.volume=prefs.effects;
            QualitySettings.vSyncCount=prefs.vsync?1:0;
            Application.targetFrameRate=prefs.vsync?-1:240;
        }

        void SavePrefs()
        {
            if(capture) return;
            try { Directory.CreateDirectory(Application.persistentDataPath); File.WriteAllText(PrefsFile,JsonUtility.ToJson(prefs,true)); }
            catch(Exception ex) { Debug.LogWarning("Settings could not be saved / "+ex.Message); }
        }

        void OpenSettings()
        {
            ClosePanels(); mapOpen=guideOpen=confirmQuit=false; settingsOpen=true; sliding=-1; Play("Menu8");
        }

        void CloseMenus()
        {
            if(settingsOpen) SavePrefs();
            settingsOpen=guideOpen=confirmQuit=false; sliding=-1;
        }

        // Escape and H, wherever they are pressed. True when a menu took the key.
        bool MenuKeys()
        {
            if(Input.GetKeyDown(KeyCode.H))
            {
                if(guideOpen) CloseMenus(); else { if(settingsOpen) SavePrefs(); OpenGuide(); }
                return true;
            }
            if(!Input.GetKeyDown(KeyCode.Escape)) return false;
            if(paused) { if(confirmQuit) confirmQuit=false; else CloseMenus(); } else OpenSettings();
            return true;
        }

        // Time passes at the pace chosen in the settings, unless T is hurrying it along.
        void Pass(float dt,bool fast)
        {
            bool dry=!state.Raining;
            bool rested=state.Recovery==1;
            state.Tick(dt,fast,freeze?0:fast?1:1/prefs.day);
            if(dry && state.Raining) Tell("Rain has watered the fields.",5);
            if(rested && state.Recovery<1)
                Tell((state.Food<25?"Hungry":"Thirsty")+"    /    Slower energy recovery.    Tab for provisions.",5);
        }

        void SettingsMenu()
        {
            const float w=860,h=604;
            float x=Width/2-w/2,y=Height/2-h/2;
            Fill(new Rect(0,0,Width,Height),new Color(.045f,.027f,.04f,.30f));
            Frame(x,y,w,h);
            Text(x+36,y+18,400,"Settings",32,Gold,true);
            Text(x+w-336,y+28,300,title?"":"The game is paused",15,Muted,false,TextAnchor.MiddleRight);
            float left=x+36,right=x+446,row;
            void Heading(float at,float top,string text) { Text(at,top,378,text,20,Gold,true); Fill(new Rect(at,top+34,378,1),new Color(.8f,.55f,.28f,.45f)); }

            Heading(left,y+76,"Sound"); row=y+122;
            prefs.master=Slider(0,left,row,"Everything",prefs.master,0,1,Percent(prefs.master));
            prefs.music=Slider(1,left,row+44,"Music",prefs.music,0,1,Percent(prefs.music));
            prefs.effects=Slider(2,left,row+88,"Effects and creek",prefs.effects,0,1,Percent(prefs.effects));

            Heading(left,y+276,"Camera"); row=y+322;
            prefs.turn=Slider(3,left,row,"Turning speed",prefs.turn,.25f,2.5f,prefs.turn.ToString("0.0")+"×");
            prefs.zoom=Slider(4,left,row+44,"Zoom speed",prefs.zoom,.25f,2.5f,prefs.zoom.ToString("0.0")+"×");
            prefs.invert=Toggle(left,row+88,"Flip up and down",prefs.invert);
            bool third=Toggle(left,row+124,"Third person outdoors    /    F5",!prefs.overhead);
            if(third==prefs.overhead) SwitchView(!third);

            Heading(right,y+76,"Screen"); row=y+122;
            bool full=Toggle(right,row,"Full screen",prefs.fullscreen);
            if(full!=prefs.fullscreen)
            {
                prefs.fullscreen=full;
                if(full) Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(Mathf.Min(1600,Display.main.systemWidth*4/5),Mathf.Min(900,Display.main.systemHeight*4/5),FullScreenMode.Windowed);
            }
            prefs.vsync=Toggle(right,row+44,"Match the monitor (vsync)",prefs.vsync);
            // Applied on release, or the slider would move under the mouse.
            float size=Slider(5,right,row+88,"Text and menu size",sliding==5?pendingSize:prefs.size,.8f,1.15f,Percent(sliding==5?pendingSize:prefs.size));
            if(sliding==5) pendingSize=Mathf.Round(size*20)/20; else if(sizeMoved) prefs.size=pendingSize;
            sizeMoved=sliding==5;

            Heading(right,y+276,"Pace"); row=y+322;
            Text(right,row,200,"Length of a day",17,Ivory);
            string[] paces={"Normal","Longer","Longest"}; float[] lengths={1,1.5f,2};
            for(int i=0;i<3;i++)
            {
                var r=new Rect(right+i*128,row+36,122,36); bool on=Mathf.Abs(prefs.day-lengths[i])<.01f;
                Fill(r,on?Gold:r.Contains(Event.current.mousePosition)?new Color(.45f,.27f,.15f):new Color(.24f,.17f,.13f));
                Text(r.x,r.y+4,r.width,paces[i],16,on?Ebony:Ivory,on,TextAnchor.MiddleCenter);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)) { prefs.day=lengths[i]; Play("Move1"); }
            }
            Text(right,row+82,378,"Hold T to hurry time along at any setting.",15,Muted);
            prefs.realistic=Toggle(right,row+124,"Realistic rancher",prefs.realistic); view.Realistic(prefs.realistic);
            if(GUI.changed || sliding>=0) ApplyPrefs();

            float base_=y+h-110;
            Fill(new Rect(left,base_-16,w-72,1),new Color(.8f,.55f,.28f,.45f));
            if(confirmQuit)
            {
                Text(left,base_+2,780,title?"Leave Dry Creek?":"Leave Dry Creek? The ranch was last saved when you woke up this morning.",17,Ivory);
                if(Button(new(left,base_+42,250,42),"Keep playing","Esc")) confirmQuit=false;
                if(Button(new(left+264,base_+42,250,42),"Quit without saving")) { SavePrefs(); Application.Quit(); }
                return;
            }
            if(Button(new(left,base_+18,250,46),title?"Back":"Resume","Esc")) { CloseMenus(); return; }
            if(Button(new(left+269,base_+18,250,46),"Field guide","H")) { SavePrefs(); OpenGuide(); return; }
            if(Button(new(left+538,base_+18,250,46),"Quit game","›")) confirmQuit=true;
        }
        float pendingSize=1; bool sizeMoved;
        static string Percent(float v) => Mathf.RoundToInt(v*100)+"%";

        float Slider(int id,float x,float y,string name,float value,float low,float high,string shown)
        {
            Text(x,y,170,name,17,Ivory);
            Text(x+318,y,60,shown,16,Gold,true,TextAnchor.MiddleRight);
            const float from=166,length=146;
            var grab=new Rect(x+from-10,y,length+20,30);
            var e=Event.current;
            if(e.type==EventType.MouseDown && e.button==0 && grab.Contains(e.mousePosition)) { sliding=id; if(id==5) pendingSize=value; e.Use(); }
            if(sliding==id)
            {
                if(e.type==EventType.MouseUp || e.type==EventType.Repaint && !Input.GetMouseButton(0)) { if(sliding!=1) Play("Move1"); sliding=-1; }
                else if(e.isMouse || e.type==EventType.Used) value=Mathf.Lerp(low,high,Mathf.Clamp01((e.mousePosition.x-x-from)/length));
                if(e.type==EventType.MouseDrag) e.Use();
            }
            float t=Mathf.InverseLerp(low,high,value);
            Fill(new Rect(x+from,y+13,length,5),new Color(.34f,.265f,.22f)); Fill(new Rect(x+from,y+13,length*t,5),Gold);
            Fill(new Rect(x+from+length*t-6,y+5,12,21),Ebony); Fill(new Rect(x+from+length*t-5,y+6,10,19),sliding==id || grab.Contains(e.mousePosition)?Ivory:Gold);
            return value;
        }

        bool Toggle(float x,float y,string name,bool on)
        {
            Text(x,y,300,name,17,Ivory);
            var r=new Rect(x+318,y+3,60,25);
            Fill(r,on?Gold:new Color(.34f,.265f,.22f));
            Fill(new Rect(on?r.xMax-25:r.x+3,r.y+3,22,19),on?Ebony:Muted);
            Text(on?r.x+5:r.x+27,r.y-2,30,on?"On":"Off",13,on?Ebony:Ivory,true,TextAnchor.MiddleCenter);
            if(GUI.Button(new Rect(x,y,378,31),GUIContent.none,GUIStyle.none)) { Play("Move1"); return !on; }
            return on;
        }

        // The three keys worth knowing, as buttons, in the corner of the screen.
        void CornerKeys()
        {
            bool Tab_(float x,float w,string key,string label)
            {
                var r=new Rect(x,Height-55,w,33);
                Fill(r,r.Contains(Event.current.mousePosition)?new Color(.45f,.27f,.15f,.95f):Ebony);
                Text(x+11,Height-53,60,key,15,Gold,true); Text(x,Height-53,w-11,label,15,Ivory,false,TextAnchor.MiddleRight);
                return GUI.Button(r,GUIContent.none,GUIStyle.none);
            }
            if(Tab_(23,84,"H","Guide")) OpenGuide();
            if(Tab_(112,86,"Tab","Pack")) { ClosePanels(); backpack=true; Play("Menu8"); }
            if(Tab_(203,108,"Esc","Settings")) OpenSettings();
        }
    }
}
