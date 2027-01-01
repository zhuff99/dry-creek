using System;
using System.Threading.Tasks;
using UnityEngine;

namespace DryCreek
{
    // Life in town: who is where, what they say, whose door is open, and the train.
    public partial class RanchGame
    {
        readonly int[] conversations=new int[Passersby.Everyone.Length];
        // Minutes each person has been held up by talking to you.
        readonly float[] late=new float[Passersby.Everyone.Length];
        int listener=-1,visiting=-1,noticeTalk;
        float listenUntil,lastMinutes=-1;
        bool Sunday => state.SeasonDay==7;

        // Works out where everybody is. Cheap enough to do every frame.
        void Stroll()
        {
            float gone=lastMinutes<0?0:state.minutes-lastMinutes; lastMinutes=state.minutes;
            if(gone<0 || gone>90) { Array.Clear(late,0,late.Length); gone=0; }
            if(Time.time>listenUntil) listener=-1;
            view.listening=listener;
            view.train=Railroad.At(state.minutes,prefs.day);
            for(int i=0;i<late.Length;i++)
            {
                if(i==listener) late[i]+=gone; else if(late[i]>0) late[i]=Mathf.Max(0,late[i]-gone*.35f);
                view.now[i]=Townsfolk.At(i,state.minutes-late[i],Sunday,Townsfolk.Pace*prefs.day);
            }
            if(Outdoors) { MindTheTrain(); if(!riding && view.Shoulder(ref pos)) pace=Vector3.zero; }
        }

        bool TrainAt(Vector3 at,float room=.3f) => Railroad.Hits(view.train,at.x-Country.TownX,at.z-Country.TownZ,room);
        // The train doesn't stop for anyone, so step aside for it.
        void MindTheTrain()
        {
            float rail=Country.TownX+Town.Rail,clear=Railroad.HalfWidth+.42f;
            if(TrainAt(pos,.35f))
            {
                pos.x=rail+(pos.x<rail?-1:1)*clear; pace=Vector3.zero;
                if(riding) { state.horse.x=pos.x; state.horse.z=pos.z; }
                if(view.train.speed>2) Tell("Stand clear of the train!");
            }
            var h=state.horse;
            if(!riding && h.owned && h.area==Place.Ranch && TrainAt(HorseAt,.5f)) { h.x=rail+(h.x<rail?-1:1)*(clear+.5f); stray=HorseAt; h.hitched=false; }
        }

        static string ClockTime(int minutes) => ((minutes/60+11)%12+1)+(minutes%60==0?"":":"+(minutes%60).ToString("00"))+(minutes/60%24>=12?" PM":" AM");

        bool InTownKeys(bool press)
        {
            if(riding) { NearHorse(press); return press; }
            var at=pos-Street(0,0);
            if(AtBoard)
            {
                prompt="E    Notice board    /    Quests and orders";
                if(press) OpenJournal();
                return press;
            }
            // Somebody standing in a doorway shouldn't keep you out, so the nearer one wins.
            int lot=-1; float near=1.35f;
            for(int i=0;i<Town.Lots.Length;i++) { if(!Town.Lots[i].Enter) continue; var s=Town.Lots[i].Step; float far=new Vector2(s.x-at.x,s.z-at.z).magnitude; if(far<near) { near=far; lot=i; } }
            if((pos-liveryGate).sqrMagnitude<.9f && NearLivery(press)) return press;
            int who=NearestPerson(lot<0?1.9f:Mathf.Min(1.9f,near));
            if(who>=0 && !(lot>=0 && near<.7f)) { TalkTo(who,press); return press; }
            if(lot>=0) { AtDoor(lot,press); return press; }
            if(NearHorse(press) || NearLivery(press)) return press;
            if((at-new Vector3(Town.WellX,0,Town.WellZ)).sqrMagnitude<4.4f)
            {
                DrinkAtWell(press);
                return press;
            }
            if(view.train.running && view.train.stopped && Mathf.Abs(at.x-64)<1.2f && at.z>4 && at.z<43)
            { prompt="The "+(view.train.way>0?"westbound":"eastbound")+" leaves at "+ClockTime(view.train.way>0?Railroad.MorningOut:Railroad.EveningOut); return press; }
            return press;
        }
        static readonly string[] notices={
            "DRY CREEK & WESTERN    /    Westbound 9:30 AM, leaves 10:30.    Eastbound 4:30 PM, leaves 5:30.",
            "WANTED    /    For borrowing the bank's money without asking. Sheriff J. Harte.",
            "CHURCH    /    Sunday at nine. Bring a hymn book if you have one, and a bucket if it rains.",
            "PIE SOCIAL    /    Finch's Kitchen, Saturday. Mr. Hanlon is asked to bring back the plates.",
            "LOST    /    One boot, left. Answers to nobody. See Pete at the store porch.",
            "SCHOOL    /    Eight o'clock sharp. This means you, Sam Pruitt."};

        int NearestPerson(float reach)
        {
            int best=-1; float near=reach*reach;
            for(int i=0;i<Passersby.Everyone.Length;i++) { var p=view.Seen(i); if(!p.HasValue) continue; var gap=p.Value-pos; gap.y=0; if(gap.sqrMagnitude<near) { near=gap.sqrMagnitude; best=i; } }
            return best;
        }
        void TalkTo(int who,bool press)
        {
            var p=Passersby.Everyone[who]; bool passing=p.body!=null; prompt=p.dog?"E    Pet Biscuit":(view.now[who].act==Act.Sleep?p.name+" is asleep":"E    Talk to "+p.name)+(view.now[who].act==Act.Sleep?"":"    /    "+p.job);
            if(!armed && !passing) Sitting(who);
            if(!press) return;
            bool draw=armed && !p.dog;
            if(!p.dog && !draw && !passing && view.now[who].act!=Act.Sleep) { OpenTalk(who); return; }
            int turn=conversations[who]++;
            string words=Townsfolk.Say(who,state.minutes,view.now[who],draw,turn);
            if(p.dog) Play("Bonus3"); Tell(p.dog?"Biscuit    /    "+words:p.name+"    /    "+words,5);
            listener=who; listenUntil=Time.time+3.2f;
        }

        // Why a door won't open just now, or nothing if it will.
        string Shut(int lot)
        {
            var l=Town.Lots[lot]; if(!l.Home) return l.Open(state.minutes)?"":ClockTime(l.Hours.from)+" to "+ClockTime(Mathf.Min(l.Hours.to,1440+120));
            // Use the same positions as the people on screen, including day length and conversations.
            int inside=0,awake=0;
            for(int i=0;i<view.now.Length;i++)
            {
                var n=view.now[i];
                if(Passersby.Everyone[i].dog || n.walking || n.lot!=lot) continue;
                inside++;
                if(n.act!=Act.Sleep) awake++;
            }
            return awake>0?"":inside>0?"The lamps are out. Everyone is asleep.":"Nobody is home.";
        }
        void AtDoor(int lot,bool press)
        {
            var l=Town.Lots[lot]; string shut=Shut(lot); bool test=sandbox && l.Home && shut!="";
            // In test mode every home can be looked into at any hour.
            if(shut!="" && !test) { prompt=l.name+"    /    "+shut; return; }
            prompt="E    "+(l.Home?shut==""?"Knock at "+Lower(l.name):"Look into "+Lower(l.name)+"    /    "+shut:l.name);
            if(!press) return;
            if(armed) { Tell("Press Q to holster your revolver first."); return; }
            Visit(lot);
        }
        static string Lower(string name) => name.StartsWith("The ")?"the"+name.Substring(3):name;
        void Visit(int lot)
        {
            var kind=Town.Lots[lot].kind; visiting=view.visiting=lot;
            var into=kind==Kind.Store?Place.Store:kind==Kind.Carpenter?Place.Workshop:kind==Kind.Smithy?Place.Smithy:Place.Indoors; if(into==Place.Indoors) Rooms.Enter(lot);
            Door(into,new(0,0,-2.77f-Rooms.Deep(into)),Vector3.forward);
            if(AtEatery) Tell("E at the counter    /    N to order from your table",4);
            if(place==Place.Indoors && Town.Lots[lot].Home && Shut(lot)=="") Tell(greetings[lot%greetings.Length],3);
        }
        static readonly string[] greetings={"\"It's open! Wipe your boots.\"","\"Come in, come in. Mind the cat.\"","\"Door's open, neighbor.\"","\"Well, look who it is. Come on in.\""};

        void LeaveTownRoom()
        {
            int lot=place==Place.Indoors?visiting:MainStreet.Lot(place); var l=Town.Lots[lot]; var s=l.Step; var o=l.At(l.kind==Kind.Depot?3.4f:0,2.5f);
            Door(Place.Ranch,Street(s.x,s.z),new Vector3(o.x-s.x,0,o.z-s.z).normalized);
        }

        // ---- Sounds ----
        AudioClip trainWhistle,chuff,bell,anvil; Task<float[]> tune; AudioSource piano;
        AudioClip tires; float clop,rattle;
        float chuffed,rang,struck,oldNose; bool called1;
        void InitTown()
        {
            Townsfolk.Rehearse();
            piano=gameObject.AddComponent<AudioSource>(); piano.playOnAwake=false; piano.loop=true; piano.volume=0;
            if(capture) return;
            tune=Task.Run(Susanna);
            var noise=new System.Random(9); float soft=0;
            trainWhistle=Synth("Train whistle",2.4f,t=>
            {
                soft+=((float)noise.NextDouble()*2-1-soft)*.35f; float up=Mathf.Clamp01(t*9),sag=1-.03f*Mathf.Clamp01((t-1.7f)*2),v=0;
                foreach(float f in new[]{311f,370,440,523}) v+=Mathf.Sin(t*f*sag*2*Mathf.PI)+.3f*Mathf.Sin(t*f*sag*4*Mathf.PI);
                return (v*.085f+soft*.10f)*up*Mathf.Clamp01((2.4f-t)*2.2f);
            });
            chuff=Synth("Chuff",.24f,t=> { soft+=((float)noise.NextDouble()*2-1-soft)*.42f; return soft*.85f*Mathf.Clamp01(t*90)*Mathf.Exp(-t*15); });
            bell=Synth("Engine bell",1.1f,t=>(Mathf.Sin(t*2*Mathf.PI*822)+.6f*Mathf.Sin(t*2*Mathf.PI*1640)+.35f*Mathf.Sin(t*2*Mathf.PI*2473))*.2f*Mathf.Exp(-t*4.2f));
            float low=0; tires=Synth("Iron tires",.85f,t=> { low+=((float)noise.NextDouble()*2-1-low)*.09f; return low*1.5f*Mathf.Sin(Mathf.PI*t/.85f)*(.8f+.2f*Mathf.Sin(t*61)); });
            anvil=Synth("Anvil",.7f,t=>(Mathf.Sin(t*2*Mathf.PI*1930)+.7f*Mathf.Sin(t*2*Mathf.PI*2890)+.4f*Mathf.Sin(t*2*Mathf.PI*4410))*.18f*Mathf.Exp(-t*9));
        }
        // Stephen Foster's "Oh! Susanna", 1848, on an upright that has seen better days.
        static float[] Susanna()
        {
            const int rate=22050; const float beat=.205f; const string verse="c.d.|e2g2g3a.|g2e2c3d.|e2e2d2c2|d6c.d.|e2g2g3a.|g2e2c3d.|e2e2d2d2|c6",chorus="f4f4|a2a4a2|g2g2e2c2|d6c.d.|e2g2g3a.|g2e2c3d.|e2e2d2d2|c8";
            var data=new float[(int)(rate*beat*8*24.5f)];
            void Note(float at,float hold,int key,float loud)
            {
                int from=(int)(at*rate),n=(int)(Mathf.Min(1.1f,hold*1.7f)*rate); double f=440*Math.Pow(2,(key-69)/12.0);
                for(int i=0;i<n && from+i<data.Length;i++)
                {
                    float t=i/(float)rate,fall=Mathf.Exp(-t*4.6f)*Mathf.Min(1,t*220)*Mathf.Clamp01((n-i)/900f); double a=t*f*2*Math.PI;
                    data[from+i]+=(float)(Math.Sin(a)+.55*Math.Sin(a*2.004)+.3*Math.Sin(a*3.01)+.35*Math.Sin(a*1.006)+.14*Math.Sin(a*4.02))*fall*loud;
                }
            }
            float at=0;
            void Sing(string line)
            {
                int k=0; while(k<line.Length)
                {
                    if(line[k]=='|') { k++; continue; }
                    int key="c d ef g a b".IndexOf(line[k])+72; float hold=line[k+1]=='.'?1:(line[k+1]-'0')*2; Note(at*beat,hold*beat,key,.075f); if(hold>=4) Note((at+2)*beat,beat*2,key-5,.03f); at+=hold; k+=2;
                }
            }
            // Sixteenths: sixteen of them to a bar here.
            at=-4; string[] bass={"C","C","C","G","C","C","G","C"},low={"F","F","C","G","C","C","G","C"};
            void Stride(float start,string[] chords)
            {
                for(int b=0;b<8;b++) { int r=chords[b]=="C"?48:chords[b]=="F"?41:43; for(int q=0;q<4;q++) { float t=(start+b*8+q*2)*beat; if(q%2==0) Note(t,beat*2,q==0?r:r+7,.085f); else { int c=chords[b]=="C"?60:chords[b]=="F"?60:59; Note(t,beat,c,.04f); Note(t,beat,chords[b]=="C"?64:chords[b]=="F"?65:62,.04f); Note(t,beat,chords[b]=="C"?67:chords[b]=="F"?69:67,.04f); } } }
            }
            at=0; foreach(string part in new[]{verse,verse,chorus}) { float start=at+(part==chorus?0:2); Sing(part); Stride(start,part==chorus?low:bass); }
            for(int i=0;i<data.Length;i++) data[i]=Mathf.Clamp(data[i],-.9f,.9f); return data;
        }

        float Near(Vector3 at,float full,float none) { at.y=0; return Mathf.Clamp01(1-((at-pos).magnitude-full)/(none-full))*prefs.effects; }
        void TownSounds(float dt)
        {
            if(capture || tune==null) return;
            if(!piano.clip && tune.IsCompleted) { var data=tune.Result; var clip=AudioClip.Create("Oh! Susanna",data.Length,1,22050,false); clip.SetData(data,0); piano.clip=clip; }
            var saloon=Town.Lots[Town.Index(Kind.Saloon)]; bool playing=Townsfolk.At(11,state.minutes-late[11],Sunday,Townsfolk.Pace*prefs.day).act==Act.Piano,here=place==Place.Indoors && visiting==Town.Index(Kind.Saloon);
            float loud=!playing || title || summaryTime>0?0:here?.62f*prefs.effects:Outdoors?.34f*Mathf.Pow(Near(Street(saloon.x,saloon.z+3),4,44),2):0;
            piano.volume=Mathf.MoveTowards(piano.volume,loud,dt*.6f); if(piano.volume>0 && piano.clip && !piano.isPlaying) piano.Play(); else if(piano.volume==0 && piano.isPlaying) piano.Pause();
            // The town piano has the street to itself.
            if(music.isPlaying) music.volume=Mathf.Min(music.volume,1-piano.volume*1.4f);
            // Hooves on packed dirt, and the iron tires behind them.
            if(Outdoors)
            {
                var (away,speed,wheels)=view.Hoofbeats(pos); float clear=Mathf.Clamp01(1-(away-2)/34)*prefs.effects; clear*=clear;
                if(clear>.01f) { clop-=dt*speed; if(clop<=0) { clop=(wheels?.34f:.46f)*UnityEngine.Random.Range(.8f,1.2f); sound.PlayOneShot(hoof,.16f*clear); } if(wheels) { rattle-=dt; if(rattle<=0) { rattle=.42f; sound.PlayOneShot(tires,.11f*clear*Mathf.Clamp01(speed/2)); } } }
            }
            var t=view.train; float middle=Railroad.Middle(t,0); var engine=Street(Town.Rail,middle); float far=Near(engine,12,150);
            if(!Outdoors || !t.running) { oldNose=t.nose; return; }
            float went=Mathf.Abs(t.nose-oldNose); oldNose=t.nose; if(went>30) return;
            chuffed+=went; float gap=Mathf.Max(1.17f,t.speed*.21f); if(chuffed>gap) { chuffed%=gap; sound.PlayOneShot(chuff,.62f*far*far); }
            rang-=dt; bool slow=t.speed>.3f && t.speed<6*prefs.day || t.stopped && (Mathf.Abs(state.minutes-Railroad.MorningOut)<3 || Mathf.Abs(state.minutes-Railroad.EveningOut)<3);
            if(slow && rang<=0) { rang=.85f; sound.PlayOneShot(bell,.5f*far*far); }
            bool blow=!t.stopped && middle>-115 && middle<-70 && t.way>0 || !t.stopped && middle<84 && middle>50 && t.way<0 || t.stopped && (state.minutes>Railroad.MorningOut-2 && t.way>0 || state.minutes>Railroad.EveningOut-2 && t.way<0);
            if(blow && !called1) sound.PlayOneShot(trainWhistle,.75f*Near(engine,30,320)); called1=blow;
        }
        void AnvilTick(float dt)
        {
            if(capture || !Outdoors || anvil==null) return; struck-=dt; if(struck>0) return; struck=1/.9f;
            foreach(int who in new[]{6,20}) if(!view.now[who].walking && view.now[who].act==Act.Hammer) { var at=townAt+new Vector3(view.now[who].at.X,0,view.now[who].at.Z); float near=Near(at,3,46); if(near>0) sound.PlayOneShot(anvil,.34f*near*near); }
        }
        static readonly Vector3 townAt=new(Country.TownX,0,Country.TownZ);
    }
}
