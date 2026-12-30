using System;
using System.Collections.Generic;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Slab letters, painted stroke by stroke on signboards.
    public static class Lettering
    {
        // Strokes on a grid 4 wide and 6 tall.
        static readonly Dictionary<char,string> glyphs=new(){
            ['A']="0,0 2,6 4,0|.9,2 3.1,2",['B']="0,0 0,6 3,6 3.8,5.2 3.8,3.9 3,3.1 0,3.1|3,3.1 4,2.3 4,.8 3,0 0,0",['C']="4,4.6 3,6 1,6 0,4.8 0,1.2 1,0 3,0 4,1.4",
            ['D']="0,0 0,6 2.6,6 4,4.6 4,1.4 2.6,0 0,0",['E']="4,6 0,6 0,0 4,0|0,3.1 2.8,3.1",['F']="4,6 0,6 0,0|0,3.1 2.8,3.1",['G']="4,4.7 3,6 1,6 0,4.8 0,1.2 1,0 3,0 4,1 4,2.8 2.3,2.8",
            ['H']="0,0 0,6|4,0 4,6|0,3 4,3",['I']="2,0 2,6",['J']="3,6 3,1.2 2.2,0 1,0 .2,1.3",['K']="0,0 0,6|4,6 0,2.6|1.3,3.7 4,0",['L']="0,6 0,0 4,0",
            ['M']="0,0 0,6 2,2.4 4,6 4,0",['N']="0,0 0,6 4,0 4,6",['O']="1.1,0 2.9,0 4,1.4 4,4.6 2.9,6 1.1,6 0,4.6 0,1.4 1.1,0",['P']="0,0 0,6 3,6 4,5.1 4,3.7 3,2.8 0,2.8",
            ['Q']="1.1,0 2.9,0 4,1.4 4,4.6 2.9,6 1.1,6 0,4.6 0,1.4 1.1,0|2.4,1.8 4.2,-.5",['R']="0,0 0,6 3,6 4,5.1 4,3.9 3,3 0,3|2,3 4,0",['S']="4,4.8 3,6 1,6 0,5 0,4 1,3.2 3,2.8 4,2 4,1 3,0 1,0 0,1.2",
            ['T']="0,6 4,6|2,6 2,0",['U']="0,6 0,1.3 1.1,0 2.9,0 4,1.3 4,6",['V']="0,6 2,0 4,6",['W']="0,6 1,0 2,3.8 3,0 4,6",['X']="0,0 4,6|0,6 4,0",['Y']="0,6 2,3 4,6|2,3 2,0",['Z']="0,6 4,6 0,0 4,0",
            ['&']="4,0 .8,4.4 1,5.6 2,6 2.9,5.4 2.7,4.2 .4,2.2 .2,1 1,0 2.4,0 4,2.4",['\'']="2,6 1.7,4.6",['.']="1.8,0 2.2,.3",['-']="1,3 3,3"};

        static float Wide(char c) => c switch { ' '=>2.3f,'I'=>3.0f,'\''=>1.6f,'M' or 'W'=>6.1f,_=>5.4f };
        public static float Length(string text) { float l=0; foreach(char c in text) l+=Wide(c); return l-1.4f; }

        // Centered on (u, y). Face maps along, up and out to the board. Returns the height used.
        public static float Write(Model m,string text,Func<float,float,float,V> face,float u,float y,float tall,float widest,int color)
        {
            float unit=Math.Min(tall/6,widest/Length(text)),x=-Length(text)/2,bold=.98f,lift=0;
            V toward=V.Normalize(face(u,y,1)-face(u,y,0));
            foreach(char c in text)
            {
                float stretch=c=='M' || c=='W'?1.18f:1,shift=c=='I'?-.55f:c=='\''?-1.2f:0;
                if(glyphs.TryGetValue(c,out var strokes)) foreach(var line in strokes.Split('|'))
                {
                    var dots=Array.ConvertAll(line.Split(' '),d => { var p=d.Split(','); return (x:float.Parse(p[0],System.Globalization.CultureInfo.InvariantCulture)*stretch,y:float.Parse(p[1],System.Globalization.CultureInfo.InvariantCulture)); });
                    V At(float a,float b) => face(u+(x+shift+a)*unit,y+(b-3)*unit,.004f+lift);
                    for(int i=0;i+1<dots.Length;i++)
                    {
                        var a=dots[i]; var b=dots[i+1];
                        float dx=b.x-a.x,dy=b.y-a.y,l=(float)Math.Sqrt(dx*dx+dy*dy); dx/=l; dy/=l;
                        // Uprights are heavy and bars are light.
                        float half=bold*(.30f+.22f*Math.Abs(dy)),cap=half*.55f;
                        float ax=a.x-dx*cap,ay=a.y-dy*cap,bx=b.x+dx*cap,by=b.y+dy*cap;
                        lift=(i%3)*.0012f;
                        m.Plank(At(ax-dy*half,ay+dx*half),At(bx-dy*half,by+dx*half),At(bx+dy*half,by-dx*half),At(ax+dy*half,ay-dx*half),color,toward);
                        // Slab feet where an upright ends on a line.
                        void Foot((float x,float y) p) { float t=p.y<.1f?.18f:5.82f; lift=.004f; m.Plank(At(p.x-1.05f,t-.26f),At(p.x+1.05f,t-.26f),At(p.x+1.05f,t+.26f),At(p.x-1.05f,t+.26f),color,toward); lift=0; }
                        if(Math.Abs(dy)>.8f && c!='\'' ) { if(i==0 && (a.y<.1f || a.y>5.9f)) Foot(a); if(i+2==dots.Length && (b.y<.1f || b.y>5.9f)) Foot(b); }
                    }
                }
                x+=Wide(c);
            }
            return unit*6;
        }
    }
}
