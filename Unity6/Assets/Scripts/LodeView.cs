using UnityEngine;

namespace DryCreek
{
    // Lamps, silver and bats under Hollow Hill.
    public sealed partial class RanchView
    {
        public bool lampsOut; Transform[] silver,candles,wicks,bats; readonly Vector4[] mineLamps=new Vector4[16]; float batClock=-1; Vector3 batFrom; readonly Transform[] spall=new Transform[8]; readonly Vector3[] spallGo=new Vector3[8]; float spallTime=-1;
        static Vector3 Hollow(float x,float z,float up=0) { var s=Country.Sites[Country.Lode]; return OnGround(s.x+x,s.z+z,up); }

        void RaiseLode(Transform mark)
        {
            // Nothing in the hill is ever cut away. The camera stays out of the rock instead.
            var whole=new MaterialPropertyBlock(); whole.SetFloat("_Open",.001f); mark.GetComponent<Renderer>().SetPropertyBlock(whole);
            silver=new Transform[Lode.Seams.Length];
            for(int i=0;i<silver.Length;i++)
            {
                var (x,z,turn)=Lode.Seams[i]; var m=new Model(); double a=turn*Mathf.Deg2Rad; float tx=-(float)System.Math.Sin(a),tz=(float)System.Math.Cos(a);
                for(int k=0;k<26;k++) { float along=m.Rand(-.8f,.8f),off=m.Rand(-.17f,.17f)*(1.1f-Mathf.Abs(along)),up=1.05f+along*.5f+off,size=m.Rand(.10f,.30f)*(1.15f-Mathf.Abs(along)*.7f); Stones.Lay(m,tx*along-(float)System.Math.Cos(a)*.04f,up,tz*along-(float)System.Math.Sin(a)*.04f,size,size*m.Rand(.45f,.8f),size*.8f,k%5==0?0xd5dce6:k%3==0?0x5d5a60:0x98a2b0); }
                silver[i]=Make("Silver seam",m,Hollow(x,z)); silver[i].GetComponent<Renderer>().SetPropertyBlock(whole);
            }
            candles=new Transform[6];
            for(int i=0;i<6;i++) { float a=i*Mathf.PI/3+.3f; var f=new Model(); f.Post(0,0,0,.085f,.016f,0xffd35c,6,0); candles[i]=Make("Candle",f,Hollow(Lode.ChamberX+1.55f*Mathf.Cos(a),Lode.ChamberZ+1.55f*Mathf.Sin(a),.12f+.04f*(i%3)),null,2); }
            wicks=new Transform[Lode.Lamps.Length]; for(int i=0;i<wicks.Length;i++) { var f=new Model(); f.Post(0,0,0,.075f,.022f,0xffc24a,7,0); wicks[i]=Make("Wick",f,Hollow(Lode.Lamps[i].x,Lode.Lamps[i].z,1.79f),null,2); }
            for(int i=0;i<Lode.Lamps.Length;i++) mineLamps[i]=Hollow(Lode.Lamps[i].x,Lode.Lamps[i].z,1.6f);
            for(int i=0;i<spall.Length;i++) { var m=new Model(); m.Rock(0,0,0,.05f,.04f,.05f,i%2==0?0xc3ccd8:0x7a5042,6); spall[i]=Make("Spall",m,default); spall[i].gameObject.SetActive(false); }
        }
        public void Spall(Vector3 at) { spallTime=0; for(int i=0;i<spall.Length;i++) { spall[i].position=OnGround(at.x,at.z,1.1f); spallGo[i]=new Vector3(Roll(-1.3f,1.3f),Roll(1,2.6f),Roll(-1.3f,1.3f)); } }
        public void Bats(Vector3 from)
        {
            batFrom=from; batClock=0; if(bats!=null) return; bats=new Transform[22];
            for(int i=0;i<bats.Length;i+=2)
            {
                var body=new Model{round=true}; body.Ball(0,0,0,.032f,.030f,.065f,0x2a2024); body.Ball(0,.012f,-.065f,.024f,.024f,.026f,0x35282a); body.round=false; bats[i]=Make("Bat",body,from);
                for(int s=-1;s<=1;s+=2) { var w=new Model(); w.Tri(new(0,0,-.05f),new(s*.13f,.01f,-.07f),new(0,0,.05f),0x2e2226); w.Tri(new(s*.13f,.01f,-.07f),new(s*.24f,0,.03f),new(s*.11f,0,.045f),0x3a2c30); w.Tri(new(s*.13f,.01f,-.07f),new(s*.11f,0,.045f),new(0,0,.05f),0x33272b);
                    w.Tri(new(0,0,.05f),new(s*.13f,.01f,-.07f),new(0,0,-.05f),0x2e2226); w.Tri(new(s*.11f,0,.045f),new(s*.24f,0,.03f),new(s*.13f,.01f,-.07f),0x3a2c30); w.Tri(new(0,0,.05f),new(s*.11f,0,.045f),new(s*.13f,.01f,-.07f),0x33272b); var wing=Make("Wing",w,default,bats[i]); if(s>0) bats[i+1]=wing; else wing.name="Left"; }
            }
        }
        static readonly Vector2[] flight={new(Lode.ChamberX,Lode.ChamberZ),new(-.5f,-8.5f),new(-6,-9.5f),new(-11.3f,-3.4f),new(-9,3),new(-3,4.5f),new(0,9),new(0,22)};
        void DrawLode(Vector3 pos,float dt)
        {
            if(silver==null) return; var s=Country.Sites[Country.Lode]; bool near=(pos.x-s.x)*(pos.x-s.x)+(pos.z-s.z)*(pos.z-s.z)<2500;
            for(int i=0;i<silver.Length;i++) silver[i].gameObject.SetActive(near && ranch.Silver(i)); for(int i=0;i<candles.Length;i++) { candles[i].gameObject.SetActive(near && !lampsOut); candles[i].localScale=new(1,1+.22f*Mathf.Sin(Time.time*9+i*2),1); }
            for(int i=0;i<wicks.Length;i++) { wicks[i].gameObject.SetActive(near && !lampsOut); wicks[i].localScale=new(1,1+.12f*Mathf.Sin(Time.time*7+i*3),1); }
            if(spallTime>=0) { spallTime+=dt; for(int i=0;i<spall.Length;i++) { spall[i].gameObject.SetActive(spallTime<.7f); spallGo[i].y-=9*dt; spall[i].position+=spallGo[i]*dt; } if(spallTime>.7f) spallTime=-1; }
            if(batClock<0 || bats==null) return; batClock+=dt; if(batClock>11) batClock=-1;
            for(int i=0;i<bats.Length;i+=2)
            {
                float t=batClock*.95f-i*.07f; bool on=batClock>0 && t>0 && t<flight.Length-1.01f; bats[i].gameObject.SetActive(on); if(!on) continue; int k=(int)t; var a=Vector2.Lerp(flight[k],flight[k+1],t-k); var ahead=flight[k+1]-flight[k];
                float beat=Time.time*(21+i%5)+i; bats[i].position=Hollow(a.x+Mathf.Sin(t*5+i)*.55f,a.y+Mathf.Cos(t*4+i*2)*.55f,1.75f+.35f*Mathf.Sin(t*6+i*1.3f)); bats[i].rotation=Quaternion.LookRotation(new Vector3(-ahead.x,0,-ahead.y))*Quaternion.Euler(0,Mathf.Sin(t*7+i)*24,0);
                foreach(Transform w in bats[i]) w.localRotation=Quaternion.Euler(0,0,Mathf.Sin(beat)*48*(w.name=="Left"?-1:1));
            }
        }
    }
}
