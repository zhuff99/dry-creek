using UnityEngine;

namespace DryCreek
{
    // Ruth Reed's counter: better edges for the tools you clear land with.
    public partial class RanchGame
    {
        static readonly string[,] edgeUses={
            {"Old stumps and old oaks","Giant cottonwoods"},{"Sandstone slabs and boulders","Rock outcrops"},{"Thorny thickets",""}};

        void Smithy()
        {
            float x=Width/2-400,y=Height/2-277;
            Frame(x,y,800,554);
            Center(y+14,"Reed Blacksmith",28,Gold,true);
            Center(y+58,"$"+state.cash+"    /    "+state.wood+" wood    /    "+state.stone+" stone",16,Ivory);
            var tools=new[]{Tool.Axe,Tool.Pick,Tool.Scythe};
            for(int i=0;i<3;i++)
            {
                var t=tools[i]; float top=y+98+i*122;
                int level=state.Level(t),next=level+1; bool best=level>=RanchState.BestLevel(t);
                Fill(new Rect(x+28,top,744,112),new Color(.24f,.17f,.13f));
                GUI.DrawTexture(new Rect(x+42,top+14,82,82),Icon(t,level));
                Text(x+136,top+12,190,state.Title(t),20,Ivory,true);
                Text(x+136,top+44,190,best?"As good as they come":"What you have now",15,Muted);
                if(best) continue;
                Text(x+318,top+32,40,"›",30,Gold,true);
                GUI.DrawTexture(new Rect(x+352,top+14,82,82),Icon(t,next));
                Text(x+446,top+10,320,Growth.Edges[next]+" "+RanchState.Names[(int)t].ToLower(),20,Gold,true);
                Text(x+446,top+38,320,"Clears    "+edgeUses[i,level-1],15,Ivory);
                var f=RanchState.Forge(t,next); string reason=state.ForgeError(t);
                if(Button(new(x+446,top+69,312,33),reason==""?"Forge it":"Not yet","$"+f.cash+"  ·  "+f.wood+" wood  ·  "+f.stone+" stone"))
                {
                    if(state.Improve(t)) { Play("Impact3"); Play("Success4"); view.Equip(tool,false); Tell(state.Title(t)+". Mind the edge."); }
                    else { Play("Cancel2"); Tell(reason+"."); }
                }
            }
            Center(y+474,Time.time<noticeUntil?notice:"A better edge also takes small things down in fewer swings.",16,Gold);
            Center(y+511,"E    Close",16,Muted);
        }
    }
}
