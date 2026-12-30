using System;
using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        Plot station;
        static readonly Vector3 trapdoor=new(-1.63f,0,-.39f);
        static string Duration(long minutes) => minutes<60?minutes+"m":minutes/60+"h"+(minutes%60>0?" "+minutes%60+"m":"");
        void OpenStation(Plot p)
        {
            ClosePanels(); station=p; noticeUntil=0; Play("Menu8"); view.Selection(null);
        }

        bool NearProduction(bool press)
        {
            Plot best=null;
            float limit=2.52f;
            int cx=Mathf.RoundToInt(pos.x),cz=Mathf.RoundToInt(pos.z);
            for(int x=cx-2;x<=cx+2;x++)
            for(int z=cz-2;z<=cz+2;z++)
            {
                var p=state.Anchor(state.At(x,z));
                if(p==null || !(Plans.Processor(p.piece) || p.piece==Piece.Trough || p.piece==Piece.Silo)) continue;
                float dx=Mathf.Clamp(pos.x,p.x-.5f,p.x+Plans.Width(p)-.5f)-pos.x;
                float dz=Mathf.Clamp(pos.z,p.z-.5f,p.z+Plans.Depth(p)-.5f)-pos.z;
                float d=dx*dx+dz*dz;
                if(d>=limit) continue;
                limit=d; best=p;
            }
            if(best==null) return false;
            prompt="E    "+Plans.Info(best.piece).name;
            if(best.piece==Piece.Trough)
            {
                prompt+="    /    Fill    "+best.stored+" of 20";
                if(press)
                {
                    int n=state.FillTrough(best);
                    Tell(n>0?"Added "+n+" water. "+best.stored+" stored for morning.":best.stored==20?"Trough full.":"Bring a filled watering can.");
                    view.Refresh(best); Play(n>0?"Water10":"Cancel2");
                }
            }
            else if(best.piece==Piece.Silo)
            {
                prompt+="    /    "+state.hay+" hay";
                if(press) Tell("The silo feeds hungry animals at dawn after grazing. Winter need    "+state.WinterNeed,5);
            }
            else
            {
                if(best.output!=Tool.None) prompt+=state.Ready(best)?"    /    Collect order":"    /    "+Duration(state.Remaining(best))+" left";
                if(press) OpenStation(best);
            }
            return true;
        }

        void OrderMarkers()
        {
            foreach(var p in state.plots)
            {
                if(p.output==Tool.None) continue;
                var at=RanchView.Spot(p)+new Vector3((Plans.Width(p)-1)*.5f,p.piece==Piece.Mill?5.19f:3.96f,(Plans.Depth(p)-1)*.5f);
                if((at-pos).sqrMagnitude>169) continue;
                var screen=cam.WorldToScreenPoint(at);
                if(screen.z<=0) continue;
                float x=screen.x/Scale,y=Height-screen.y/Scale;
                bool done=state.Ready(p);
                if(y<85 || y>Height-189) continue;
                if(x<54 || x>Width-54 || x<321 && y<210 || x>Width-267 && y<214) continue;
                Fill(new Rect(x-53,y-16,106,32),Ebony);
                GUI.DrawTexture(new Rect(x-47,y-12,24,24),icons[(int)p.output]);
                Text(x-20,y-14,70,done?"Ready":Duration(state.Remaining(p)),14,done?Ocean:Gold,true,TextAnchor.MiddleCenter);
            }
        }

        void StationHud()
        {
            float x=Width/2-322,y=Height/2-223;
            Frame(x,y,644,446);
            Text(x+26,y+16,405,Plans.Info(station.piece).name,29,Gold,true);
            Text(x+434,y+22,180,Clock(),19,Ivory,false,TextAnchor.MiddleRight);
            Fill(new Rect(x+26,y+74,592,1),Muted);
            if(station.output!=Tool.None)
            {
                bool ready=state.Ready(station);
                var recipe=Recipe.For(station.output);
                GUI.DrawTexture(new Rect(x+285,y+93,74,74),icons[(int)station.output]);
                Center(y+172,RanchState.Names[(int)station.output]+"    × "+station.batch,22,Ivory,true);
                Fill(new Rect(x+92,y+228,460,9),new Color(.35f,.25f,.2f));
                Fill(new Rect(x+92,y+228,460*(1-Mathf.Clamp01((float)state.Remaining(station)/(station.batch*recipe.minutes))),9),Ocean);
                if(ready)
                {
                    if(Button(new(x+160,y+266,324,48),"Collect order","›"))
                    {
                        if(state.Collect(station)) { Play("Bonus3"); Tell("Order collected."); view.Equip(tool,false); }
                        else Tell("Make space in your backpack first.");
                    }
                }
                else Center(y+266,Duration(state.Remaining(station))+" left    /    Processing continues overnight",17,Gold);
            }
            else
            {
                int row=0;
                foreach(var recipe in Recipe.All)
                {
                    if(recipe.station!=station.piece) continue;
                    float top=y+93+115*row++;
                    Fill(new Rect(x+24,top,596,105),new Color(.21f,.15f,.12f));
                    GUI.DrawTexture(new Rect(x+37,top+24,54,54),icons[(int)recipe.product]);
                    Text(x+104,top+9,331,RanchState.Names[(int)recipe.product]+"    /    $"+RanchState.Price(recipe.product),20,Ivory,true);
                    string Part(Tool t,int n) => n+" "+RanchState.Names[(int)t]+" ("+state.Count(t)+")";
                    Text(x+104,top+42,344,Part(recipe.input,recipe.amount)+(recipe.second>0?"   +   "+Part(recipe.extra,recipe.second):""),15,Muted);
                    Text(x+104,top+69,322,Duration(recipe.minutes)+" per item",14,Ocean);
                    int available=state.Available(recipe),qty=Shift?Math.Max(1,available):1;
                    if(Button(new(x+444,top+28,160,45),available==0?"Need supplies":"Make × "+qty,available==0?"":"›"))
                    {
                        if(state.StartOrder(station,recipe.product,qty))
                        { noticeUntil=0; view.Equip(tool,false); Play("Success4"); break; }
                        Tell("Bring ingredients in your backpack.");
                    }
                }
            }
            Center(y+336,Time.time<noticeUntil?notice:station.output==Tool.None?"Pack quantities in brackets. Shift + click for up to 5 items.":"One order per building. Finished goods wait here.",16,Muted);
            if(Button(new(x+224,y+382,196,41),"Close","E")) ClosePanels();
        }

        // Small hand-drawn inventory sprites, one symbol per product.
        static Texture2D ProductIcon(Tool kind)
        {
            var tex=new Texture2D(18,18,TextureFormat.RGBA32,false);
            tex.SetPixels32(new Color32[324]);
            void Box(int x,int y,int w,int h,int c)
            {
                for(int j=0;j<h;j++) for(int i=0;i<w;i++) tex.SetPixel(x+i,y+j,Ink(c));
            }
            const int ink=0x432531,gold=0xffbb36,white=0xffe8b6,red=0xb54831,wood=0xd18343;
            if(kind==Tool.Bench || kind==Tool.Arbor)
            {
                for(int x=3;x<16;x+=10) Box(x,2,2,12,wood);
                if(kind==Tool.Arbor)
                {
                    Box(2,12,14,3,0x63943e);
                    for(int i=0;i<3;i++) Box(3+i*5,13,3,3,0xf16160);
                }
                else { Box(2,10,14,3,gold); Box(1,6,16,2,wood); }
            }
            else if(kind==Tool.Preserves || kind==Tool.Pickles)
            {
                Box(3,2,12,12,ink); Box(4,3,10,10,kind==Tool.Pickles?0x87ac4e:red);
                Box(4,6,10,4,white); Box(4,14,10,2,gold); Box(6,7,6,2,wood);
            }
            else if(KitchenRecipe.For(kind)!=null)
            {
                Box(1,6,16,4,ink); Box(3,4,12,4,white); Box(2,8,14,2,0x33837b);
                Box(4,10,10,3,kind==Tool.Chili || kind==Tool.CampBeans?red:gold);
                Box(6,13,2,2,white); Box(10,14,2,2,white);
            }
            else if(kind==Tool.Lunch)
            {
                Box(1,3,16,11,ink); Box(2,4,14,9,white); Box(8,4,2,11,red); Box(2,8,14,2,red);
            }
            else if(kind==Tool.Lemonade)
            {
                Box(4,1,10,11,ink); Box(5,2,8,9,gold); Box(7,11,4,5,gold); Box(6,15,6,2,wood); Box(5,4,8,4,white);
            }
            else if(kind==Tool.Meal)
            {
                Box(2,2,14,10,ink); Box(3,3,12,8,white); Box(5,11,8,4,gold);
                Box(5,12,8,1,red); Box(6,5,6,4,wood); Box(8,6,2,2,gold);
            }
            else if(kind==Tool.Smoked)
            {
                for(int i=0;i<4;i++) { Box(2+i*3,4+i,4,6,red); Box(2+i*3,8+i,3,2,wood); Box(3+i*3,12+i,1,2,white); }
            }
            else
            {
                Box(1,3,16,10,ink); Box(2,4,14,8,kind==Tool.Aged?red:kind==Tool.Butter?white:gold);
                Box(3,10,12,3,kind==Tool.Butter?gold:white);
                if(kind!=Tool.Butter) { Box(4,6,2,2,wood); Box(10,7,3,2,wood); }
            }
            tex.Apply(); tex.filterMode=FilterMode.Point; return tex;
        }
    }
}
