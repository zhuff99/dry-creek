using System;
using UnityEngine;

namespace DryCreek
{
    public partial class RanchGame
    {
        bool riding,livery,focusHorse;
        Vector3 pace,stray;
        float groundSpeed;
        bool winded;
        int skirtSide=1;
        string horseName="",liveryNote="";
        int coatPick;
        float stride,called,spooked,idle=5;
        AudioClip hoof,whistle;

        const float LiveryOpen=480,LiveryClose=1200;
        static readonly Vector3 liveryGate=Street(HorseModels.LiveryX,HorseModels.LiveryZ+3);
        // Water slows you down, but nothing here is too deep to cross.
        float Wading => Outdoors && Country.Ground(pos.x,pos.z)< -.3f?.55f:1;
        bool HorseHere => state.horse.owned && state.horse.area==place;
        Vector3 HorseAt => new(state.horse.x,0,state.horse.z);

        // Two sounds the asset pack doesn't have, made from sine waves and noise.
        static AudioClip Synth(string name,float seconds,Func<float,float> wave)
        {
            const int rate=22050;
            var data=new float[(int)(rate*seconds)];
            for(int i=0;i<data.Length;i++) data[i]=wave(i/(float)rate);
            var clip=AudioClip.Create(name,data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        void InitHorse()
        {
            var noise=new System.Random(5);
            float soft=0;
            hoof=Synth("Hoof",.11f,t=>
            {
                soft+=((float)noise.NextDouble()*2-1-soft)*.24f;
                return Mathf.Exp(-t*48)*(.75f*Mathf.Sin(t*(560-t*1900))+soft*.6f);
            });
            float angle=0;
            whistle=Synth("Whistle",.62f,t=>
            {
                float pitch=t<.2f?Mathf.Lerp(1500,2350,t/.2f):t<.3f?2350:Mathf.Lerp(1750,2700,(t-.3f)/.32f);
                angle+=pitch*2*Mathf.PI/22050;
                float loud=t>.2f && t<.3f?Mathf.Abs(t-.25f)*20:1;
                return Mathf.Sin(angle)*.34f*loud*Mathf.Clamp01(t*40)*Mathf.Clamp01((.62f-t)*14);
            });
        }

        // Rails in town, at the station and beside the wagon, plus any hitching post you have built.
        bool Rail(Vector3 at,out Vector3 spot,out float heading)
        {
            spot=default; heading=0;
            float best=5.3f;
            if(!Outdoors) return false;
            if(!Country.Ranch(at.x,at.z))
            {
                var station=Country.Sites[Country.Station];
                foreach(var r in Town.Rails) { var p=Street(r.x,r.z+(r.heading==0?-1.15f:1.15f)); if((p-at).sqrMagnitude<best) { best=(p-at).sqrMagnitude; spot=p; heading=r.heading; } }
                var post=new Vector3(station.x,0,station.z-2.05f); if((post-at).sqrMagnitude<best) { best=(post-at).sqrMagnitude; spot=post; heading=180; }
                return best<5.3f;
            }
            var home=new Vector3(RanchState.RailX,0,RanchState.RailZ-1.15f);
            if((home-at).sqrMagnitude<best) { best=(home-at).sqrMagnitude; spot=home; }
            int cx=Mathf.RoundToInt(at.x),cz=Mathf.RoundToInt(at.z);
            for(int x=cx-2;x<=cx+2;x++)
            for(int z=cz-2;z<=cz+2;z++)
            {
                if(state.At(x,z)?.piece!=Piece.Hitch) continue;
                foreach(var d in directions)
                {
                    var p=new Vector3(x+d.x*1.15f,0,z+d.y*1.15f);
                    float far=(p-at).sqrMagnitude;
                    if(far>=best || Solid(p)) continue;
                    best=far; spot=p; heading=Mathf.Atan2(-d.x,-d.y)*Mathf.Rad2Deg;
                }
            }
            return best<5.3f;
        }

        // Runs before other prompts. Returns true while the horse has the player's attention.
        bool NearHorse(bool press)
        {
            var h=state.horse;
            if(riding)
            {
                bool rail=Rail(pos,out _,out _);
                prompt=rail?"E    Hitch "+h.name:"E    Dismount    /    Shift    Gallop    /    Space    Jump";
                if(press) Dismount();
                return true;
            }
            if(!HorseHere || (HorseAt-pos).sqrMagnitude>3.1f) return false;
            if(place==Place.Ranch && Vector3.Distance(pos,cabin)<1.2f) return false;
            prompt="E    Ride "+h.name+(h.Cared?"":"    /    F    Feed, water and brush");
            if(press) Mount();
            else if(!Panel && Input.GetKeyDown(KeyCode.F)) Groom();
            return true;
        }

        void Groom()
        {
            bool done=state.horse.Cared;
            Tell(state.TendHorse(),4);
            Play(done?"Move1":state.horse.Cared?"Success4":"Bonus3");
        }

        void Mount()
        {
            riding=view.riding=true; pos=HorseAt; footVelocity=pace=Vector3.zero; groundSpeed=stride=0;
            state.horse.hitched=false; called=spooked=0;
            armed=aiming=false; layingPasture=false;
            float a=state.horse.heading*Mathf.Deg2Rad;
            face=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
            view.Selection(null); view.Equip(tool,false); Play("Grass");
            if(state.horse.tired) Tell(state.horse.name+" is tired. Feed and water every day to gallop.",4);
        }

        void Dismount()
        {
            var h=state.horse;
            riding=view.riding=false; pace=Vector3.zero; groundSpeed=stride=0; armed=aiming=false;
            if(Rail(pos,out var spot,out float turn))
            {
                h.x=spot.x; h.z=spot.z; h.heading=turn; h.hitched=true;
                Tell(h.name+" is hitched.");
            }
            else { h.x=pos.x; h.z=pos.z; h.hitched=false; }
            stray=HorseAt; idle=4;
            var forward=Quaternion.Euler(0,h.heading,0);
            foreach(var side in new[]{Vector3.left,Vector3.right,Vector3.back*1.5f,Vector3.forward*1.5f})
            {
                var at=HorseAt+forward*side*.95f;
                if(Solid(at)) continue;
                pos=at; break;
            }
            view.Equip(tool,false); Play("Grass2");
        }

        // Country obstacles already include clearance for a walker. Allow a little more for a saddle,
        // without catching the corners of a square on every trunk and gatepost.
        bool Fits(Vector3 at,float height=0) => !Solid(at,clearance:height) &&
            !Solid(at+Vector3.right*.14f,clearance:height) && !Solid(at-Vector3.right*.14f,clearance:height) &&
            !Solid(at+Vector3.forward*.14f,clearance:height) && !Solid(at-Vector3.forward*.14f,clearance:height);

        // Find a close parallel line past a post or into a gate. Only steer onto it by actually
        // walking the intervening ground. A long fence or wall has no such opening.
        Vector3 Bridle(Vector3 forward)
        {
            if(Fits(pos+forward*.16f) && Fits(pos+forward*.38f) && Fits(pos+forward*.60f)) return forward;
            var side=new Vector3(forward.z,0,-forward.x);
            bool left=true,right=true;
            for(int i=1;i<=5;i++)
            for(int j=0;j<2;j++)
            {
                int sign=j==0?skirtSide:-skirtSide;
                if(sign<0?!left:!right) continue;
                var lane=pos+side*(i*.15f*sign);
                if(!Fits(lane)) { if(sign<0) left=false; else right=false; continue; }
                if(!Fits(lane+forward*.19f) || !Fits(lane+forward*.42f) || !Fits(lane+forward*.66f)) continue;
                skirtSide=sign;
                return (forward+side*(sign*Mathf.Min(1.6f,i*.52f))).normalized;
            }
            return forward;
        }

        bool SaddleStep(Vector3 delta)
        {
            float height=view.jump.height;
            if(Fits(pos+delta,height)) { pos+=delta; return true; }
            // Slide along the face being pressed against, including the edge of a narrow gate.
            var x=Vector3.right*delta.x;
            var z=Vector3.forward*delta.z;
            if(Mathf.Abs(delta.z)>Mathf.Abs(delta.x)) (x,z)=(z,x);
            if(x.sqrMagnitude>0 && Fits(pos+x,height)) { pos+=x; return true; }
            if(z.sqrMagnitude>0 && Fits(pos+z,height)) { pos+=z; return true; }
            // A horse mounted right beside a rail must be able to walk away from it.
            if(!Fits(pos,height) && !Solid(pos+delta,clearance:height)) { pos+=delta; return true; }
            return false;
        }

        void Ride(Vector3 move,float dt,bool fast)
        {
            var h=state.horse;
            bool steering=move.sqrMagnitude>.01f;
            if(h.wind>=h.MaxWind*.3f) winded=false;
            if(h.wind<=0) winded=true;
            bool gallop=fast && steering && !aiming && !h.tired && !winded;
            var goal=move*(aiming?3.4f:gallop?13.2f:h.tired?6.4f:8.9f)*Mathf.Lerp(1,Wading,.7f);
            Vector3 start=pos;
            // Integrate steering and braking in small steps, even on a slow frame.
            for(float remaining=dt;remaining>0;remaining-=.01f)
            {
                float tick=Mathf.Min(remaining,.01f);
                JumpStep(tick);
                float rate=view.jump.airborne?(steering?12:5):!steering?96:Vector3.Dot(pace,goal)<=0 && pace.sqrMagnitude>.01f?94:
                    (goal-pace).sqrMagnitude>goal.sqrMagnitude?66:38;
                pace=Vector3.MoveTowards(pace,goal,tick*rate);
                if(pace.sqrMagnitude<.0001f) continue;
                var direction=pace.normalized;
                if(steering && !aiming && !Jumping && Vector3.Dot(direction,move)>.8f) direction=Bridle(direction);
                if(!SaddleStep(direction*(pace.magnitude*tick))) { pace=Vector3.zero; }
            }
            var traveled=pos-start;
            groundSpeed=dt>0?traveled.magnitude/dt:0;
            if(groundSpeed>.1f) h.heading=Mathf.Atan2(traveled.x,traveled.z)*Mathf.Rad2Deg;
            sprinting=gallop && groundSpeed>9;
            if(sprinting && !h.Gallop(dt)) { winded=true; Tell(h.name+" is winded.",1.6f); }
            else if(!sprinting && (!gallop || groundSpeed<.5f)) h.Breathe(dt);
            h.x=pos.x; h.z=pos.z;
            if(!view.jump.airborne) Hoofbeats(groundSpeed,dt,.34f);
            if(place==Place.Ranch && !h.watered && RanchLand.AtWater(pos.x,pos.z))
            { h.watered=true; Play("Water10"); Tell(h.name+" drank from the "+(RanchLand.Shore(pos.x,pos.z)>2.2f?"creek.":"pond.")); }
        }

        void Hoofbeats(float speed,float dt,float volume)
        {
            stride+=speed*dt;
            if(speed<.5f || stride<(sprinting?1.55f:1.2f)) return;
            stride-=sprinting?1.55f:1.2f;
            if(capture) return;
            sound.pitch=1;
            sound.PlayOneShot(hoof,volume*UnityEngine.Random.Range(.75f,1));
        }

        const float Earshot=130;
        void Whistle()
        {
            var h=state.horse;
            if(!h.owned || riding) return;
            sound.PlayOneShot(whistle,.5f); if(Underground) { Tell("No horse will come down here."); return; }
            float far=(HorseAt-pos).magnitude;
            if(far>Earshot) { Tell(h.name+" is too far off to hear you.    /    M shows where"); return; }
            h.hitched=false; called=8+far/7; spooked=0; routed[HorseRoute]=false;
        }

        void Spook()
        {
            if(!HorseHere || riding || state.horse.hitched || (HorseAt-pos).sqrMagnitude>150) return;
            spooked=1.5f; called=0;
            Tell(state.horse.name+" bolted! Hitch up before shooting.",3);
        }

        // Loose horses graze, wander a little, bolt from gunfire and come to a whistle.
        void HorseTick(float dt)
        {
            view.riding=riding; view.galloping=riding && sprinting;
            view.tradeCoat=livery && !state.horse.owned?coatPick:state.horse.owned?(state.horse.coat+1)%4:state.day%4;
            if(riding) { view.horseSpeed=groundSpeed; return; }
            view.horseSpeed=0; view.grazingHorse=false;
            if(!HorseHere) return;
            var h=state.horse;
            h.Breathe(dt);
            if(h.hitched) return;
            Vector3 at=HorseAt,step=at;
            float speed=0;
            if(spooked>0)
            {
                spooked-=dt; speed=10;
                var away=(at-pos).normalized;
                step=at+away*speed*dt;
                stray=at;
            }
            else if(called>0)
            {
                called-=dt;
                if((at-pos).sqrMagnitude<3.4f) { called=0; stray=at; idle=9; return; }
                speed=8.4f;
                step=Vector3.MoveTowards(at,NextStep(at,pos,HorseRoute),speed*dt);
                if(!Clear(at,step,true)) { routed[HorseRoute]=false; return; }
            }
            else
            {
                idle-=dt;
                view.grazingHorse=!InTown && !state.Winter && idle>1.2f;
                if((stray-at).sqrMagnitude<.02f)
                {
                    if(idle>0) return;
                    idle=UnityEngine.Random.Range(7f,15f);
                    stray=at+Quaternion.Euler(0,UnityEngine.Random.Range(0,360f),0)*Vector3.forward*1.6f;
                    if(Solid(stray,true)) stray=at;
                    return;
                }
                speed=1.15f; view.grazingHorse=false;
                step=Vector3.MoveTowards(at,stray,speed*dt);
            }
            if((step-at).sqrMagnitude<.0000001f || Solid(step,called<=0) && (called<=0 || Solid(at+(step-at).normalized*.24f))) { stray=at; routed[HorseRoute]=false; view.horseSpeed=0; return; }
            h.heading=Mathf.Atan2(step.x-at.x,step.z-at.z)*Mathf.Rad2Deg;
            h.x=step.x; h.z=step.z;
            view.horseSpeed=speed; view.galloping=speed>9;
            Hoofbeats(speed,dt,Mathf.Clamp01(1.2f-(at-pos).magnitude*.06f)*.3f);
        }

        // Keeps the rancher from walking through the horse without ever trapping them.
        bool Bumps(Vector3 next)
        {
            if(!HorseHere) return false;
            var side=Quaternion.Euler(0,state.horse.heading,0)*Vector3.forward*.45f;
            for(int s=-1;s<=1;s+=2)
            {
                var hip=HorseAt+side*s;
                float far=(next-hip).sqrMagnitude;
                if(far<.24f && far<(pos-hip).sqrMagnitude) return true;
            }
            return false;
        }

        bool NearLivery(bool press)
        {
            if((pos-liveryGate).sqrMagnitude>4.4f) return false;
            bool open=state.minutes>=LiveryOpen && state.minutes<LiveryClose;
            prompt=!open?"Livery    /    8 AM to 8 PM":state.horse.owned?"E    Livery    /    "+state.horse.name+"'s papers":"E    Livery    /    Horses for sale";
            if(press && open) OpenLivery();
            return true;
        }

        void OpenLivery()
        {
            ClosePanels();
            livery=focusHorse=true; liveryNote=prompt="";
            coatPick=state.horse.owned?state.horse.coat:0;
            horseName=state.horse.owned?state.horse.name:Horse.Names[coatPick];
            pos=liveryGate; face=Vector3.back;
            view.look=new(2.6f,0,-3.7f); view.SetFollow(false,pos,face); view.Closer(13); Play("Accept4");
        }

        void LeaveLivery() { livery=false; view.look=Vector3.zero; view.SetFollow(!prefs.overhead,pos,face); }

        void LiveryTick(float dt)
        {
            if(Input.GetKeyDown(KeyCode.Escape) || state.minutes>=LiveryClose) { LeaveLivery(); return; }
            if(state.horse.owned && Input.GetKeyDown(KeyCode.Return)) NameHorse();
            Pass(dt,false);
            Stroll(); HorseTick(dt);
            view.Draw(state,pos,face,false,false,dt);
        }

        void NameHorse()
        {
            liveryNote=state.RenameHorse(horseName)?"Papers updated.":"Choose a name of up to 12 characters.";
        }

        void BuyHorse()
        {
            liveryNote=state.HorseError(horseName);
            if(!state.BuyHorse(coatPick,horseName)) { Play("Cancel2"); return; }
            Play("Coin2");
            var h=state.horse;
            h.area=Place.Ranch; h.x=liveryGate.x+1.75f; h.z=liveryGate.z+.75f; h.heading=90; h.hitched=true;
            LeaveLivery();
            Tell(h.name+" is yours!    E    Ride    /    Z    Whistle",6);
        }

        void LiveryHud()
        {
            float x=Width-452,y=Height/2-226;
            var h=state.horse;
            Frame(x,y,416,452);
            void Line(float top,string text,int size,Color ink,bool title=false) => Text(x+12,y+top,392,text,size,ink,title,TextAnchor.MiddleCenter);
            Line(15,"Dry Creek Livery",28,Gold,true);
            Line(58,h.owned?h.name+"    /    "+Horse.Coats[h.coat]:"$"+state.cash+" in your pocket",16,Ivory);
            if(h.owned)
            {
                Line(104,"Bond    "+h.bond+" / 5        Breath    "+h.MaxWind.ToString("0"),17,Gold);
                Line(136,h.Mood,16,Ivory);
                Line(172,"Feed, water and brush daily to raise the bond.",15,Muted);
                Line(196,"A stronger bond means a longer gallop.",15,Muted);
            }
            else for(int i=0;i<4;i++)
            {
                var r=new Rect(x+26+i%2*186,y+98+i/2*55,178,47);
                Fill(r,i==coatPick?Gold:new Color(.41f,.306f,.22f));
                if(!Button(new(r.x+2,r.y+2,r.width-4,r.height-4),Horse.Coats[i])) continue;
                if(Array.IndexOf(Horse.Names,horseName)>=0) horseName=Horse.Names[i];
                coatPick=i; Play("Move1");
            }
            Line(228,"Name",15,Muted);
            var style=new GUIStyle(GUI.skin.textField){font=sans,fontSize=21,alignment=TextAnchor.MiddleCenter};
            GUI.SetNextControlName("HorseName");
            horseName=GUI.TextField(new Rect(x+26,y+260,364,44),horseName,12,style);
            // Wait for the key that opened the panel to come up, or it would be typed into the name.
            if(focusHorse && !Input.GetKey(KeyCode.E)) { GUI.FocusControl("HorseName"); focusHorse=false; }
            if(h.owned) { if(Button(new(x+26,y+318,364,44),"Save name","Enter")) NameHorse(); }
            else if(Button(new(x+26,y+318,364,44),"Buy with saddle and tack","$"+Horse.Price)) BuyHorse();
            Line(376,liveryNote!=""?liveryNote:h.owned?"":"Eats 1 hay or fiber and drinks 1 water a day.",15,liveryNote!=""?Gold:Muted);
            Line(410,"Escape    Close",15,Muted);
        }

        void HorseHud()
        {
            var h=state.horse;
            if(!HorseHere || !riding && (HorseAt-pos).sqrMagnitude>12) return;
            const float top=201;
            Frame(24,top,241,riding?66:88);
            Text(39,top+6,140,h.name,18,Gold,true);
            Text(150,top+7,100,"Bond  "+h.bond+" / 5",14,Muted,false,TextAnchor.MiddleRight);
            Text(39,top+33,76,winded?"WINDED":"BREATH",12,winded?Gold:Muted);
            Meter(111,top+42,h.wind/100,h.tired?Muted:Ocean);
            if(winded) Fill(new Rect(110+h.MaxWind*.402f,top+40,2,11),Gold);
            Fill(new Rect(110+h.MaxWind*1.34f,top+40,2,11),Ivory);
            if(!riding) Text(39,top+54,212,h.Mood,14,h.Cared?Ocean:Ivory);
        }
    }
}
