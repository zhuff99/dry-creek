using System;
using System.Collections.Generic;
using System.Linq;
using V = System.Numerics.Vector3;
using DryCreek;

static class StateChecks
{
    static int count;
    // Every corner has a finite normal, and every triangle a colour, surface and part.
    // Everyone in the game is sculpted from the same parts. The rancher and Gus come after the town.
    static void People()
    {
        Check(Sound(Townsfolk.DogBody()) && Sound(Townsfolk.DogLeg()),"Model of the dog");
        var looks=new List<(string name,Look look)>(); for(int i=0;i<Townsfolk.All.Length;i++) if(!Townsfolk.All[i].dog) looks.Add((Townsfolk.All[i].name,Townsfolk.Looks[i]));
        looks.Add(("the rancher",Figures.Rancher)); looks.Add(("Gus",Figures.Gus));
        Check(Math.Abs(Figures.Waist-Figures.Upper-Figures.Lower-.11f)<.001f,"standing skeleton reaches the boot sole");
        Check(Math.Abs(Figures.Shoulder-Figures.Reach-Figures.GripY-.676f)<.001f,"hand socket follows the extended arm");
        Check(Figures.HeadWidth(Figures.Rancher)<.55f && Figures.HeadHeight(Figures.Rancher)<.65f,"adult head proportions");
        var wrong=new string[looks.Count];
        System.Threading.Tasks.Parallel.For(0,looks.Count,i=>
        {
            var k=looks[i].look; var parts=new List<Model>{Figures.Body(k),Figures.Head(k),Figures.Head(k,true),Figures.Expression(k,true),Figures.Expression(k,false),Figures.Lids(k),Figures.Seated(k)}; if(k.hat!=Townsfolk.Hat.None) parts.Add(Figures.Hat(k));
            foreach(int s in new[]{-1,1}) { for(int part=1;part<3;part++) parts.Add(Figures.Arm(k,s,part)); for(int part=1;part<5;part++) parts.Add(Figures.Leg(k,s,part)); }
            foreach(var part in parts) if(!Sound(part) || part.points.Count<200) wrong[i]="a part of "+looks[i].name;
            var skirt=Figures.Skirt(k); if((k.dress || k.apron!=0) && skirt.points.Count<200 || skirt.points.Count>0 && !Sound(skirt)) wrong[i]="the skirt of "+looks[i].name;
            var whole=Figures.Whole(k); float low=9,high=0; foreach(var q in whole.points) { low=Math.Min(low,q.Y); high=Math.Max(high,q.Y); }
            if(!Sound(whole)) wrong[i]=looks[i].name+" fitted to the skeleton";
            if(Math.Abs(low)>.025f || high<1.5f || high>1.95f) wrong[i]=looks[i].name+" standing on the ground, "+low+" to "+high;
            if(whole.colors.Count>46000) wrong[i]=looks[i].name+" in "+whole.colors.Count+" triangles";
        });
        foreach(string w in wrong) if(w!=null) Check(false,"Sculpted: "+w);
        var seen=new HashSet<string>(); foreach(var (name,k) in looks) seen.Add(k.style+" "+k.beard+" "+k.wear+" "+k.throat+" "+k.hat+" "+k.hair+" "+k.coat);
        Check(seen.Count==looks.Count,"No two people look alike");
    }

    static void Wild()
    {
        foreach(Fowl f in Enum.GetValues(typeof(Fowl)))
            Check(Sound(Critters.Bird(f,false)) && Sound(Critters.Bird(f,true)) && Sound(Critters.Wing(f,-1)) && Sound(Critters.Wing(f,1)) && Critters.Size(f)>0,"Model of a "+f);
        Check(Sound(Critters.Rabbit(true)) && Sound(Critters.Rabbit(false)) && Sound(Critters.PrairieDog()) && Sound(Critters.Trout()) && Sound(Critters.Ring()) && Sound(Critters.Midge()) && Sound(Critters.Gauze()),"Small animals");
        for(int i=0;i<=Critters.Butterflies;i++) Check(Sound(Critters.Flutter(i,-1)) && Sound(Critters.Flutter(i,1)),"Butterfly "+i);
        for(int i=0;i<3;i++) Check(Sound(Critters.Hopper(i)) && Sound(Critters.Lizard(i)) && Sound(Critters.Dragonfly(i%2)) && Sound(Critters.Burrow(i)),"Bugs and burrows "+i);
        Check(Critters.Colonies.Length>=4,"Prairie dog towns");
        for(int i=0;i<Critters.Colonies.Length;i++)
        {
            var dug=Critters.Dig(i); bool clear=dug.Length==Critters.Burrows;
            foreach(var h in dug) clear&=Country.Inside(h.x,h.z) && !Country.Blocked(h.x,h.z) && Country.RoadDistance(h.x,h.z)>0 && Country.CreekDistance(h.x,h.z)>2 && Country.TownDistance(h.x,h.z)>0 && !Country.Ranch(h.x,h.z);
            Check(clear,"Burrows on open ground in town "+i);
        }
        int low=0; foreach(var g in Country.Wild) if(g.kind<=Country.Flora.Snag && Country.Top(g).Y<Country.Lie(g.x,g.z)+.5f) low++;
        Check(low==0,"Perches in the crowns of trees, "+low+" too low");
    }
    static bool Sound(Model m) => m.points.Count==m.normals.Count && m.points.Count==m.colors.Count*3 &&
        m.surface.Count==m.colors.Count && m.part.Count==m.colors.Count &&
        m.normals.TrueForAll(n=>n==default || Math.Abs(n.Length()-1)<.05f) && m.points.TrueForAll(v=>!float.IsNaN(v.X+v.Y+v.Z)) &&
        m.lay.TrueForAll(v=>!float.IsNaN(v.X+v.Y) && !float.IsInfinity(v.X+v.Y));
    // Everybody has something to say, whatever the day brings, and it fits on the screen.
    static void Clothes()
    {
        var kinds=new HashSet<string>();
        for(int i=0;i<Garment.All.Length;i++) { var g=Garment.All[i]; if(g.item!=Tool.TrailHat+i || Garment.Of(g.item)!=g || RanchState.Max(g.item)!=1 || !kinds.Add(RanchState.Names[(int)g.item])) Check(false,"Garment "+i); }
        Check(RanchState.Names.Length==Enum.GetValues(typeof(Tool)).Length && Garment.Of(Tool.Hoe)==null && Garment.Of(Tool.Hotcakes)==null,"A name for all "+kinds.Count+" pieces of clothing");
        foreach(var g in Garment.All) if(!Sound(Figures.Garment(g.item))) Check(false,"Shape of "+g.item);
        var s=RanchState.Start(); Check(s.Armed && s.GunError=="" && s.worn.Length==Garment.Slots,"Start dressed and armed");
        s.cash=1000; Check(s.BuyGarment(Tool.BlackHat) && s.cash==940 && !s.BuyGarment(Tool.BlackHat) && !s.BuyGarment(Tool.TrailHat) && !s.BuyGarment(Tool.Revolver) && s.cash==940,"Buy a hat once");
        int at=Array.FindIndex(s.bag,b=>b.item==Tool.BlackHat); Check(at>=9 && s.PutOn(at) && s.Wearing(Worn.Hat)==Tool.BlackHat && s.bag[at].item==Tool.TrailHat && s.bag[at].count==1,"Hats change places");
        Check(!s.PutOn(0) && s.bag[0].item==Tool.Hoe,"Nobody wears a hoe");
        Check(s.TakeOff(Worn.Hat,at) && s.Wearing(Worn.Hat)==Tool.TrailHat && s.bag[at].item==Tool.BlackHat,"Taking one off over another swaps them");
        Check(s.TakeOff(Worn.Boots,0) && s.bag[0].item==Tool.Hoe && s.Own(Tool.BrownBoots) && !s.TakeOff(Worn.Boots),"Boots go to a free place");
        Check(s.TakeOff(Worn.Sidearm) && !s.Armed && s.GunError!="","No revolver, no gunfire"); 
        for(int i=0;i<s.bag.Length;i++) if(s.bag[i].count==0) s.bag[i]=new Stack(Tool.Wood,99);
        Check(!s.TakeOff(Worn.Belt) && s.Wearing(Worn.Belt)==Tool.TanBelt && !s.BuyGarment(Tool.Duster),"A full pack loses nothing");
        s.worn=null; s.TidyClothes(); Check(s.Armed,"Saves from before clothes"); s.worn[0]=Tool.Hoe; s.worn[1]=Tool.BlackHat; s.worn[2]=(Tool)900; s.TidyClothes(); Check(s.worn[0]==Tool.None && s.worn[1]==Tool.None && s.worn[2]==Tool.None && s.worn[3]==Tool.LeatherVest,"Clothes in the wrong place come off");
    }

    static void Talk()
    {
        void Fits(string words,string who) { if(string.IsNullOrEmpty(words) || words.Length>Conversations.Longest) Check(false,who+" says too much or nothing: "+words); }
        var folk=new List<int>(); for(int i=0;i<Conversations.Count;i++) if(Conversations.All[i]!=null) folk.Add(i);
        Check(Conversations.All.Length==Conversations.Count && folk.Count==Townsfolk.All.Length && Conversations.All[32]==null && Townsfolk.All[32].dog,"A conversation for everyone but the dog, and Gus");
        var told=new HashSet<string>();
        foreach(int who in folk)
        {
            var c=Conversations.All[who]; if(c.ask.Length>Conversations.Widest) Check(false,"Question too long: "+c.ask);
            foreach(var part in new[]{c.life[0],c.life[1],c.life[2],c.news[0],c.news[1],c.work,c.place}) { Fits(part,Conversations.Name(who)); if(!told.Add(part)) Check(false,"Said twice: "+part); }
        }
        foreach(var r in Conversations.Rumors) Fits(r,"Rumor");
        Check(Conversations.Rumors.Length==Country.Sites.Length,told.Count+" things to say, all different");
        int menus=0,fewest=99;
        for(int day=1;day<=56;day+=3) for(int minutes=370;minutes<1500;minutes+=190) foreach(int who in folk)
        {
            var s=RanchState.Start(); s.day=day; s.minutes=minutes; s.townChapter=s.townDeliveries=day%4; s.horse.owned=day%2==0; s.horse.name="Buttermilk"; s.damage=day%5==0?2:0; s.health=day%3==0?4:10; s.found=day*37&2047;
            for(int k=0;k<day%4;k++) s.Meet(who,k);
            foreach(int lot in new[]{-1,Town.Index(Kind.Cafe),Town.Index(Kind.Store)}) foreach(bool asked in new[]{false,true}) foreach(bool taken in new[]{false,true})
            {
                if(taken) { foreach(var row in new[]{Posting.Story,Posting.Field,Posting.Barn}) s.Sign(row); s.hay=20; foreach(var t in new[]{Tool.Pintos,Tool.Egg,Tool.Cheese,Tool.Ear,Tool.Meal,Tool.Milk,Tool.Butter}) if(s.Count(t)<6) s.Add(t,6); }
                var menu=Conversations.Menu(s,who,lot,asked); menus++; fewest=Math.Min(fewest,menu.Count);
                if(menu.Count>Conversations.Most || !menu.Exists(r=>r.ask==Ask.Life) || !menu.Exists(r=>r.ask is Ask.News or Ask.Places)) Check(false,"Choices for "+Conversations.Name(who));
                for(int a=0;a<menu.Count;a++) { if(menu[a].text.Length>Conversations.Widest) Check(false,"Choice too long: "+menu[a].text); for(int b=0;b<a;b++) if(menu[a].ask==menu[b].ask) Check(false,"Same choice twice for "+Conversations.Name(who)); }
                Fits(Conversations.Work(s,who,out _,out _),Conversations.Name(who));
            }
            var heard=new HashSet<string>(); int items=Conversations.Happenings(s,who).Count+2;
            for(int t=0;t<items;t++) { string n=Conversations.News(s,who,t); Fits(n,Conversations.Name(who)); if(!heard.Add(n)) Check(false,Conversations.Name(who)+" repeats: "+n); }
        }
        Check(fewest>=3,menus+" sets of choices, three or four each");

        var r1=RanchState.Start(); r1.Meet(26,0);
        string one=Conversations.Life(r1,26),two=Conversations.Life(r1,26),wait=Conversations.Life(r1,26);
        Check(one==Conversations.All[26].life[0] && two==Conversations.All[26].life[1] && r1.Heard(26)==2 && wait!=Conversations.All[26].life[2],"The last part of a story waits for another day");
        r1.day=2; Check(Conversations.Life(r1,26)==Conversations.All[26].life[2] && r1.Heard(26)==3 && r1.Met(26)==1,"Come back tomorrow and hear the rest");
        Check(Conversations.Life(r1,26)==one && !r1.Knows(5) && r1.Heard(5)==0,"Stories can be told again");
        r1.known=null; Check(r1.Heard(3)==0 && !r1.Knows(3),"Saves from before conversations"); r1.Meet(3,1); Check(r1.Heard(3)==1,"and they can start one");

        var r2=RanchState.Start(); r2.minutes=700;
        Check(Conversations.Work(r2,0,out var offer,out _)==r2.Offer(Posting.Story).note && offer==Posting.Story,"Ada asks for her own order");
        Conversations.Work(r2,2,out offer,out var lead); Check(offer==null && lead!=null,"Others point you to whoever needs help");
        r2.Sign(Posting.Story); Conversations.Work(r2,0,out offer,out lead); Check(offer==null && lead.who==0,"An order can't be taken twice");
        int cafe=Town.Index(Kind.Cafe); Check(!Conversations.Ready(r2,cafe,out _),"Nothing to hand over yet"); r2.Add(Tool.Pintos,2);
        Check(Conversations.Ready(r2,cafe,out var ready) && ready==Posting.Story && !Conversations.Ready(r2,-1,out _) && Conversations.Menu(r2,0,cafe,false)[0].ask==Ask.Deliver,"Hand it over in the right building");
        for(int i=0;i<Country.Sites.Length;i++) { int to=Conversations.Place(r2,1,i,out _); Check(to>=0 && !r2.Found(to),"Somewhere new: "+Country.Sites[to].name); r2.Discover(to); if(i%2==0) i--; if(r2.FoundCount==Country.Sites.Length) break; }
        Check(r2.FoundCount==Country.Sites.Length && Conversations.Place(r2,1,0,out _)==-1,"Until there is nowhere left");
        r2.health=6; r2.cash=11; Check(!r2.SeeDoctor() && r2.cash==11 && r2.health==6,"The doctor needs paying"); r2.cash=12; Check(r2.SeeDoctor() && r2.cash==0 && r2.health==10 && !r2.SeeDoctor(),"The doctor patches you up");
    }

    static int failed; static readonly System.Diagnostics.Stopwatch pause=System.Diagnostics.Stopwatch.StartNew();
    static void Check(bool condition, string label)
    {
        // Every problem is worth hearing about in one go.
        if (!condition) { failed++; Console.WriteLine("FAIL  " + label); if(failed>60) throw new Exception("Too many failures"); return; }
        if(pause.ElapsedMilliseconds>400) Console.WriteLine("  ("+pause.ElapsedMilliseconds+" ms)");
        pause.Restart(); Console.WriteLine("PASS  " + label);
        count++;
    }

    // How far the worst loose piece of a model hangs above the land. Pieces that touch count as one, and lilies float on the pond.
    static float Hang(Model m,float x,float z,out V where,bool deck=false)
    {
        var low=new Dictionary<int,(V min,V max,float gap)>();
        for(int i=0;i<m.points.Count;i++)
        {
            V v=m.points[i]+new V(x,0,z); int k=m.part[i/3];
            float gap=v.Y-(deck?Country.Ground(v.X,v.Z):Country.Lie(v.X,v.Z));
            low[k]=low.TryGetValue(k,out var o)?(V.Min(o.min,v),V.Max(o.max,v),Math.Min(o.gap,gap)):(v,v,gap);
        }
        var list=new List<(V min,V max,float gap)>(low.Values);
        var open=new Queue<int>(); var held=new bool[list.Count];
        for(int i=0;i<list.Count;i++) if(list[i].gap<=.02f) { held[i]=true; open.Enqueue(i); }
        var slack=new V(.03f,.03f,.03f);
        while(open.Count>0)
        {
            var a=list[open.Dequeue()]; V lo=a.min-slack,hi=a.max+slack;
            for(int i=0;i<list.Count;i++)
            {
                if(held[i]) continue; var b=list[i];
                if(b.min.X<=hi.X && b.max.X>=lo.X && b.min.Y<=hi.Y && b.max.Y>=lo.Y && b.min.Z<=hi.Z && b.max.Z>=lo.Z) { held[i]=true; open.Enqueue(i); }
            }
        }
        float worst=0; where=default;
        for(int i=0;i<list.Count;i++) if(!held[i] && list[i].gap>worst && !(Country.Ranch(list[i].min.X,list[i].min.Z) && RanchLand.Shore((list[i].min.X+list[i].max.X)*.5f,(list[i].min.Z+list[i].max.Z)*.5f)<1)) { worst=list[i].gap; where=(list[i].min+list[i].max)*.5f; }
        return worst;
    }
    // The same places again, with real models in them instead of drawn ones.
    static void Planted()
    {
        Kits.Real=true;
        try
        {
            int none=0,twice=0,high=0,deep=0,stones=0,off=0,count_=0;
            foreach(var g in Country.Wild)
            {
                var near=new Model(); Country.Stand(near,g); var far=new Model(); Country.Stand(far,g,true); int n=near.stands?.Count??0,f=far.stands?.Count??0; count_+=f;
                bool rock=g.kind is Country.Flora.Red or Country.Flora.Grey; if(n+f==0) none++; if(!rock && n>0) twice++;
                if(far.stands!=null) foreach(var s in far.stands)
                {
                    float gap=s.at.Y-Country.Ground(s.at.X,s.at.Z); if(!Kits.Rock(s.kit) && s.kit is not (Kit.Log1 or Kit.Log2)) { if(gap>.02f) high++; if(gap<-.1f-.35f*s.size.Y) { deep++; Console.WriteLine($"      {g.kind} {s.kit} {gap:0.00} of {s.size.Y:0.0} at {g.x:0},{g.z:0}"); } }
                    if(!(s.size.X>0 && s.size.Y>0 && s.size.Z>0)) off++;
                }
            }
            Check(count_>1500 && none==0,$"Everything growing wild has a real model ({count_}, {none} without)"); Check(twice==0,"Real models are placed once, not once per distance"); Check(high==0 && deep==0 && off==0,$"Real trees stand in the ground ({high} floating, {deep} buried, {off} flat)");
            foreach(Obstacle o in Enum.GetValues(typeof(Obstacle)))
            {
                if(o==Obstacle.None) continue; var whole=FarmModels.Tile(new Plot{x=7,z=-31,obstacle=o}); var hurt=FarmModels.Tile(new Plot{x=7,z=-31,obstacle=o,hits=Math.Max(1,Growth.Of(o).hits-1)});
                Check(whole.stands!=null && hurt.stands!=null,o+" has a real model"); if(Growth.Tree(o) && o!=Obstacle.Stump) Check(hurt.stands[hurt.stands.Count-1].pale!=whole.stands[whole.stands.Count-1].pale,o+" shows the axe");
                foreach(var s in GrowthModels.Rocks(new Plot{x=7,z=-31,obstacle=o})) { stones++; float top=s.Top(s.x,s.z); Check(top>s.y-s.h && top<=s.y+s.h,o+" can be stood on where it is drawn"); }
            }
            Check(stones>5,"Ranch rocks measured");
            foreach(Plant plant in Enum.GetValues(typeof(Plant)))
            {
                if(plant==Plant.None) continue; int days=new Plot{plant=plant}.Days,bare=0; string before=""; bool changes=true;
                for(int g=0;g<=days;g++)
                {
                    var m=FarmModels.Tile(new Plot{x=7,z=-31,tilled=true,plant=plant,growth=g}); if(m.stands==null) { bare++; continue; }
                    string look=""; foreach(var s in m.stands) { look+=s.kit+" "+s.size.Y+" "; if(s.at.Y<0 || s.at.Y>.12f || Math.Abs(s.at.X)>.5f || Math.Abs(s.at.Z)>.5f) bare++; } if(look==before) changes=false; before=look;
                }
                Check(bare==0,plant+" is a real plant, rooted in its own tile, at every stage"); Check(changes,plant+" looks different each day it grows");
                Check(FarmModels.Tile(new Plot{x=7,z=-31,tilled=true,plant=plant,growth=1,dry=1}).stands[0].tone!=FarmModels.Tile(new Plot{x=7,z=-31,tilled=true,plant=plant,growth=1}).stands[0].tone,plant+" shows when it is dry");
            }
            foreach(var tool in new[]{Tool.Hoe,Tool.Axe,Tool.Pick,Tool.Scythe,Tool.Hammer,Tool.Saw,Tool.Water}) Check(ItemModels.Tool(tool).stands?.Count==1,tool+" is a real tool");
        }
        finally { Kits.Real=false; }
    }
    static void Seated()
    {
        var bad=new SortedDictionary<string,(int n,float worst,V at)>();
        void Note(string kind,float gap,V at) { if(gap<=.02f) return; bad.TryGetValue(kind,out var o); bad[kind]=(o.n+1,Math.Max(o.worst,gap),gap>o.worst?at:o.at); }
        var few=new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=Math.Max(2,Math.Min(10,Environment.ProcessorCount/3))};
        System.Threading.Tasks.Parallel.ForEach(Country.Wild,few,g =>
        {
            var m=new Model(); Country.Stand(m,g); float gap=Hang(m,0,0,out var at); if(gap>.02f) lock(bad) Note(g.kind.ToString(),gap,at);
        });
        for(int i=0;i<Country.Buttes.Length;i++)
        {
            var m=new Model(); Country.Tower(m,i); Note("Butte rocks",Hang(m,0,0,out var at),at);
            // The whole rim has to be in the ground, not just part of it.
            for(int t=0;t<m.colors.Count;t++) if(m.colors[t]==0xc98d5a)
            {
                V a=m.points[t*3],b=m.points[t*3+1],c=m.points[t*3+2];
                // Each side of the skirt has its foot between its two lowest corners.
                if(a.Y>b.Y) (a,b)=(b,a); if(b.Y>c.Y) (b,c)=(c,b); if(a.Y>b.Y) (a,b)=(b,a);
                float turn=Math.Abs((b.X-a.X)*(b.X-a.X)+(b.Z-a.Z)*(b.Z-a.Z));
                Note("Butte rim",a.Y-Country.Lie(a.X,a.Z),a);
                if(turn>.01f && t%2==1) for(float f=.1f;f<1;f+=.1f) { V v=V.Lerp(a,b,f); Note("Butte rim",v.Y-Country.Lie(v.X,v.Z),v); }
            }
        }
        for(int i=0;i<Country.Sites.Length;i++)
        {
            var s=Country.Sites[i]; var m=Landmarks.Build(i); float y=i==Country.Bridge?0:Country.Ground(s.x,i==Country.Spring?s.z-5:s.z);
            if(i==Country.Bridge) continue;
            for(int k=0;k<m.points.Count;k++) m.points[k]+=new V(0,y,0);
            Note(s.name,Hang(m,s.x,s.z,out var at),at);
        }
        Note("Ranch yard",Hang(Frontier.Landscape(),.0001f,0,out var home),home);
        // Every building in town, and everything on its streets.
        var parts=new Model[Town.Lots.Length+TownBuild.StreetParts+1]; var gaps=new (float gap,V at)[parts.Length];
        System.Threading.Tasks.Parallel.For(0,parts.Length,i =>
        {
            int k=i-Town.Lots.Length; var m=k<0?TownBuild.Build(i).walls:k<TownBuild.StreetParts?TownBuild.Street(k):TownBuild.Shade(); parts[i]=m;
            float gap=Hang(m,Country.TownX,Country.TownZ,out var at,true); gaps[i]=(gap,at-new V(Country.TownX,0,Country.TownZ));
        });
        for(int i=0;i<parts.Length;i++)
        {
            string name=i<Town.Lots.Length?Town.Lots[i].name:"Street part "+(i-Town.Lots.Length); Note(name,gaps[i].gap,gaps[i].at);
            if(!Sound(parts[i]) || parts[i].points.Count<3000) Check(false,"Model of "+name);
        }
        foreach(var b in bad) Console.WriteLine("Floating "+b.Key+" x"+b.Value.n+", worst "+b.Value.worst.ToString("0.00")+" at "+b.Value.at);
        Check(bad.Count==0,"Nothing hangs in the air");
    }

    // Boxes to search, maps to follow, and a bill at the doctor's.
    static void Hoards()
    {
        var ids=new HashSet<int>();
        foreach(var c in Cache.All)
        {
            var s=Country.Sites[c.site]; bool reach=false;
            for(float a=0;a<6.3f;a+=.2f) { float x=s.x+c.x+1.3f*(float)Math.Cos(a),z=s.z+c.z+1.3f*(float)Math.Sin(a); reach|=!Country.Blocked(x,z); }
            bool alone=true; foreach(var b in Landmarks.Solids(c.site)) if((b.x!=c.x || b.z!=c.z) && b.Hit(c.x,c.z)) alone=false;
            if(!ids.Add(c.id) || Cache.Of(c.id)!=c || !reach || !alone) Check(false,"Something in the way of "+c.name+" at "+s.name+(reach?"":", out of reach"));
        }
        // Every man has a way round from his post to each place he shoots from, and between them.
        for(int i=0;i<Gang.Size;i++)
        {
            var man=Gang.Men[i]; var way=new List<(float x,float z)>(man.cover); if(man.act!="sit") way.Add((man.x,man.z)); if(i==Gang.Watch) way.Add(Gang.Far); var den=Country.Sites[Country.Roost];
            foreach(var a in way) { if(Country.Blocked(den.x+a.x,den.z+a.z)) Check(false,"Bandit "+i+" stands in something at "+a); foreach(var b in way) { var path=Gang.Route(a,b); if(path==null || path.Count>6) Check(false,"Bandit "+i+" from "+a+" to "+b); } }
        }
        var miner=new RanchState{day=4,energy=50}; var hill=Country.Sites[Country.Lode]; Check(miner.Silver(2) && miner.SeamError(2)=="" && miner.WorkSeam(2,new Random(3)).silver>=2 && !miner.Silver(2) && miner.Silver(1),"Silver in the hill"); miner.day+=RanchState.SeamDays; Check(miner.Silver(2),"Seams come back");
        bool roofed=true; for(float x=-15;x<15;x+=.4f) for(float z=-13;z<16.6f;z+=.4f) if(Lode.Open(x,z)<0 && Lode.Top(x,z)<Lode.Roof(x,z)+.2f) { roofed=false; Console.WriteLine("Thin roof "+x+" "+z+" "+Lode.Top(x,z)+" "+Lode.Roof(x,z)); } Check(roofed,"A hill over every tunnel");
        foreach(var l in Lode.Lamps) if(Lode.Open(l.x,l.z)>-.1f) Check(false,"Lamp in the rock "+l); foreach(var q in Lode.Seams) { bool stand=false; for(float a=0;a<6.3f;a+=.2f) stand|=!Country.Blocked(hill.x+q.x+1.2f*(float)Math.Cos(a),hill.z+q.z+1.2f*(float)Math.Sin(a)); if(!stand) Check(false,"Seam out of reach "+q); }
        // Patience lands nearly everything, holding on breaks the line on a big one, and doing nothing loses it.
        int Battle(int seed,int tenths,int way) { var f=new Angling.Fight(new Random(seed),tenths); for(float t=0;t<120;t+=1/60f) { int e=f.Step(1/60f,way==0?!f.running && f.strain<.85f:way==1); if(e!=0) return e; } return 0; }
        int won=0,held=0,lost=0; for(int i=0;i<100;i++) { if(Battle(i,8+i*8/10,0)==1) won++; if(Battle(i,70,1)==1) held++; if(Battle(i,20,2)==1) lost++; }
        Check(won>=95 && held<30 && lost==0,"Fish can be landed with care ("+won+", "+held+", "+lost+")");
        var spring=Country.Sites[Country.Spring]; Check(Angling.At(20,Country.CreekLine(20))==Water.Creek && Angling.At(RanchLand.PondX,RanchLand.PondZ)==Water.Pond && Angling.At(spring.x,spring.z)==Water.Falls && Angling.At(0,0)==Water.None,"Water to fish in");
        var fisher=new RanchState{day=3}; Check(!fisher.Landed(Tool.Trout,12) && fisher.Landed(Tool.Trout,20) && !fisher.Landed(Tool.Trout,15) && fisher.bestTrout==20 && fisher.Fished==3 && fisher.Count(Tool.Trout)==3,"Fish are weighed and counted"); fisher.day++; Check(fisher.Fished==0,"The water settles overnight");
        var law=new RanchState{day=9}; law.cash=0; for(int i=0;i<Gang.Size;i++) if(law.Downed(i)!=(i==Gang.Size-1) || law.Downed(i)) Check(false,"Bandit "+i+" down once");
        Check(law.GangGone && law.bounty==Gang.Each*Gang.Size+Gang.Whole && law.CollectBounty()==150 && law.cash==150 && law.bounty==0 && !law.GangBack(),"The sheriff pays a bounty"); law.day+=Gang.Back; Check(law.GangBack() && law.Stands(0) && !law.GangGone,"Another gang moves in");
        foreach(Hoard h in Enum.GetValues(typeof(Hoard))) for(int i=0;i<200;i++)
        {
            var goods=RanchState.Fill(h,i); int n=0; bool sound=goods.Length==RanchState.LootSlots;
            foreach(var g in goods) { if(g.count>0) n++; sound&=g.count==0?g.item==Tool.None:g.item>Tool.None && g.count<=Math.Max(RanchState.Max(g.item),g.item==Tool.Cash?200:0); }
            if(!sound || n==0) Check(false,"Hoard "+h+" "+i);
        }
        Check(ids.Count==Cache.All.Length,ids.Count+" boxes to search");
        var r=new RanchState{day=4}; r.cash=100; var trunk=Cache.Of(10); var o=r.Open(trunk); Check(r.Open(trunk)==o && r.opened.Count==1 && r.ValidLoot() && !r.Emptied(trunk),"A box stays as it was left");
        o.goods=new Stack[RanchState.LootSlots]; o.goods[0]=new(Tool.Cash,40); o.goods[1]=new(Tool.Jerky,3); o.goods[2]=new(Tool.Jerky,4);
        int free=Array.FindIndex(r.bag,b=>b.count==0);
        Check(r.Loot(o.goods,0) && r.cash==140 && r.Loot(o.goods,1,free) && r.Loot(o.goods,2,free) && r.bag[free].count==7 && r.Emptied(trunk),"Money to the pocket, jerky to the pack");
        Check(r.Stow(o.goods,free,5,3) && o.goods[5].count==3 && r.bag[free].count==4 && !r.Emptied(trunk),"Something put back");
        o.goods[5]=default; r.day+=trunk.again; Check(!r.Emptied(trunk) && r.Open(trunk)==o && Array.Exists(o.goods,g=>g.count>0),"Filled again days later");
        var once=Cache.Of(1); r.Open(once).goods=new Stack[RanchState.LootSlots]; r.day+=90; Check(r.Emptied(once),"The Harlans only left one trunk");
        r.Add(Tool.Bandage,2); int at=Array.FindIndex(r.bag,b=>b.item==Tool.Bandage); r.health=3; Check(r.Bind(at) && r.health==7 && r.Bind(at) && r.health==10 && !r.Bind(at),"Bandages");
        for(int i=0;i<12;i++)
        {
            r.day+=3; r.Add(Tool.Map,1); at=Array.FindIndex(r.bag,b=>b.item==Tool.Map); r.energy=r.limit=100; r.minutes=600;
            if(!r.ReadMap(at) || !RanchState.Lonely(r.digX,r.digZ) || r.ReadMap(at) || r.Own(Tool.Map)) { Check(false,"Treasure map "+i); break; }
            var found=r.Dig(); if(found==null || found.goods[0].count+found.goods[1].count<2 || r.digDay!=0 || !r.ValidLoot()) { Check(false,"Dig "+i); break; }
        }
        Check(true,"Treasure maps lead somewhere you can dig");
        r.cash=200; r.health=0; int day=r.day; r.Rescued(); Check(r.cash==165 && r.health==10 && r.day==day+1 && r.minutes==540,"The doctor is paid"); r.cash=10; r.Rescued(); Check(r.cash==0,"Never more than you have");
    }

    // Dry Creek itself: open doors, people with somewhere to be, and a train that keeps time.
    static void TownLife()
    {
        for(int i=0;i<Town.Lots.Length;i++)
        {
            var l=Town.Lots[i]; if(!l.Enter) continue; var step=l.Step;
            if(Country.Blocked(Country.TownX+step.x,Country.TownZ+step.z)) Check(false,"Doorstep of "+l.name);
            if(l.kind is Kind.Store or Kind.Carpenter or Kind.Smithy) continue;
            var room=Rooms.Enter(i); if(!Sound(room.model) || room.model.points.Count<9000) Check(false,"Room in "+l.name);
            for(int z=-28;z<=-16;z++) if(Rooms.Blocked(Place.Indoors,0,z/10f-room.deep)) Check(false,"Way into "+l.name);
            foreach(var a in room.stand) if(room.Blocked(a.x,a.z)) Check(false,"Room to stand in "+l.name);
            // Decoration keeps clear of the furniture, the people and itself.
            for(int a=room.dressed;a<room.solids.Count;a++)
            {
                var s=room.solids[a]; float d=s.d<0?s.w:s.d; if(Math.Abs(s.x)+s.w>5.2f+room.wide || Math.Abs(s.z)+d>3.9f+room.deep) Check(false,$"{l.name}: decoration outside the walls at {s.x:0.0}, {s.z:0.0}");
                for(int b=0;b<a;b++) { var o=room.solids[b]; float e=o.d<0?o.w:o.d; if(Math.Abs(s.x-o.x)<s.w+o.w-.07f && Math.Abs(s.z-o.z)<d+e-.07f) Check(false,$"{l.name}: things overlap at {s.x:0.0}, {s.z:0.0} and {o.x:0.0}, {o.z:0.0}"); }
                foreach(var list in new[]{room.stand,room.work,room.seats}) foreach(var p in list) if(Math.Abs(p.x-s.x)<s.w+.12f && Math.Abs(p.z-s.z)<d+.12f && !(p.x==s.x && p.z==s.z)) Check(false,$"{l.name}: decoration on top of somebody at {p.x:0.0}, {p.z:0.0}");
            }
            if(!l.Home) continue;
            int people=0; foreach(var p in Townsfolk.All) if(p.home==i && !p.dog) people++;
            if(people==0 || room.beds.Count!=people) Check(false,"A bed for everyone in "+l.name);
        }
        Check(true,Town.Lots.Length+" buildings with open doorways and a bed for everybody");
        Townsfolk.Rehearse().Wait(); int walks=0;
        for(int i=0;i<Townsfolk.All.Length;i++)
        {
            var p=Townsfolk.All[i]; if(p.lines.Length!=5) Check(false,"Lines for "+p.name);
            bool eats=false,sleeps=false;
            foreach(var plan in new[]{p.plan,p.sunday}) for(int k=0;k<plan.Length;k++)
            {
                var before=plan[(k+plan.Length-1)%plan.Length]; var e=plan[k]; eats|=e.act is Act.Eat; sleeps|=e.act is Act.Sleep;
                if(e.stop<0 || before.stop<0 || e.stop==before.stop) continue;
                var way=Townsfolk.Route(before.stop,e.stop); if(way==null) Check(false,p.name+" can't walk to "+Townsfolk.Where(e.stop)); walks++;
                int next=plan[(k+1)%plan.Length].at; if(next<=e.at) next+=1440;
                if(plan==p.plan && Townsfolk.Length(way)/Townsfolk.Pace>next-e.at) Check(false,p.name+" has too far to go to "+Townsfolk.Where(e.stop));
            }
            if(!p.dog && p.name!="Percival Lane" && p.name!="Adeline Frost" && !(eats && sleeps)) Check(false,p.name+" eats and sleeps");
        }
        Check(walks>300,Townsfolk.All.Length+" people and "+walks+" walks, all open");
        int least=99; bool clear=true; V last=default;
        for(int day=0;day<2;day++) for(int i=0;i<Townsfolk.All.Length;i++) for(float t=360;t<1560;t+=.25f)
        {
            var n=Townsfolk.At(i,t,day==1); if(n.away) continue;
            if(n.walking && Country.Blocked(Country.TownX+n.at.X,Country.TownZ+n.at.Z)) Check(false,Townsfolk.All[i].name+" walks through something at "+n.at);
            if(n.lot<0 && Railroad.Hits(Railroad.At(t),n.at.X,n.at.Z,0)) { if(clear) Console.WriteLine(Townsfolk.All[i].name+" at "+t); clear=false; }
            if(t>360 && n.walking && (n.at-last).Length()>1.2f && last!=default) Check(false,Townsfolk.All[i].name+" jumps at "+t); last=n.walking?n.at:default;
        }
        Check(clear,"Nobody walks through walls or in front of the train");
        // The same for visitors, who have no house to go home to.
        bool gone=true,apart=false; int strolling=0; for(int i=Townsfolk.All.Length;i<Passersby.Everyone.Length;i++)
        {
            last=default; for(float t=360;t<1560;t+=.25f)
            {
                var n=Townsfolk.At(i,t,false); if(n.away) { last=default; continue; } string name=Passersby.Everyone[i].name; if(t>1500 || t<380) gone=false;
                if(n.walking && Country.Blocked(Country.TownX+n.at.X,Country.TownZ+n.at.Z)) Check(false,name+" walks through something at "+n.at);
                if(n.lot<0 && Railroad.Hits(Railroad.At(t),n.at.X,n.at.Z,0)) Check(false,name+" is on the track at "+t);
                if(Passersby.Everyone[i].with<0 && n.walking && last!=default && (n.at-last).Length()>1.2f) Check(false,name+" jumps at "+t); last=n.walking?n.at:default; if(n.walking) strolling++; if(n.lot<0) apart=true;
            }
        }
        Check(strolling>2000 && apart,"Visitors stroll the town ("+strolling/4+" minutes of walking)"); Check(gone,"Visitors are off the street at night");
        for(float t=600;t<1080;t+=10) { int about=0; for(int i=0;i<Townsfolk.All.Length;i++) { var n=Townsfolk.At(i,t); if(n.lot<0 && !n.away) about++; } least=Math.Min(least,about); }
        Check(least>=6,"Never fewer than "+least+" people out by day");
        int asleep=0; for(int i=0;i<Townsfolk.All.Length;i++) if(Townsfolk.At(i,1470).act==Act.Sleep) asleep++; Check(asleep==Townsfolk.All.Length-3,"Everyone sleeps");
        People();
        foreach(var part in new[]{Railroad.Engine(),Railroad.Tender(),Railroad.Coach(8),Railroad.Boxcar(0x7a4a34,"GRAIN",false),Railroad.Wheels(.74f,14,0xa8382c),Railroad.SideRod(),Railroad.MainRod()}) if(!Sound(part) || part.points.Count<100) Check(false,"Train model");
        foreach(int at in new[]{Railroad.MorningIn,Railroad.EveningIn}) { var now=Railroad.At(at+5); if(!now.stopped) Check(false,"Train in at "+at); }
        float nose=0; bool smooth=true; for(float t=520;t<700;t+=.05f) { var now=Railroad.At(t); if(!now.running) { nose=0; continue; } if(nose!=0 && Math.Abs(now.nose-nose)>.51f) smooth=false; nose=now.nose; }
        Check(smooth && !Railroad.At(480).running && !Railroad.At(800).running && Railroad.At(1325).freight,"The train keeps its timetable");
    }

    static void TownWork()
    {
        var s=RanchState.Start();
        const Posting story=Posting.Story,field=Posting.Field,barn=Posting.Barn;
        int cafe=Town.Index(Kind.Cafe),store=Town.Index(Kind.Store);
        Check(s.ValidTown() && !s.Deliver(story,cafe) && s.Sign(story) && !s.Sign(story),"Sign a quest once");
        Check(s.Sign(field) && s.Sign(barn) && s.Due(field)==4 && s.ValidTown(),"Sign both daily postings alongside story");
        var order=s.Offer(field);
        s.beans=1; int cash=s.cash;
        Check(!s.Deliver(story,cafe) && s.beans==1 && s.cash==cash,"No partial turn-in");
        s.bag[24]=new Stack(Tool.Pintos,2); s.minutes=1230;
        Check(!s.Deliver(story,cafe) && !s.Deliver(story,store) && s.beans==3,"Destination and hours enforced");
        s.minutes=780;
        Check(s.Deliver(story,cafe) && s.cash==cash+40 && s.beans==1 && !s.Deliver(story,cafe) && s.TownBonus==5,"Consume across stacks and pay story once");
        s.Dawn(false);
        Check(s.Offer(field)==order && s.Due(field)==4 && s.Payment(field)==90,"Keep signed posting across dawn with reputation bonus");
        s.corn=3; cash=s.cash;
        Check(s.Deliver(field,store) && s.cash==cash+90 && s.corn==1 && !s.Sign(field) && !s.Deliver(field,store),"One paid field job per day");
        s.Dawn(false); s.Dawn(false);
        Check(s.day==4 && s.Signed(barn) && !s.Paid(field) && s.ValidTown(),"Order stays open through its deadline");
        s.Add(Tool.Egg,4); cash=s.cash;
        Check(s.Dawn(false).Contains("Town orders expired") && !s.Signed(barn) && s.Count(Tool.Egg)==4 && cash==s.cash,"Expired order leaves goods and cash alone");
        s.Dawn(false); s.hay=8; s.minutes=600;
        Check(s.Sign(field) && s.Deliver(field,Town.Index(Kind.Feed)) && s.hay==2,"Deliver hay from loft");
        s.minutes=840; s.Add(Tool.Cheese,2);
        Check(s.Sign(story) && s.Deliver(story,Town.Index(Kind.Saloon)) && s.Count(Tool.Egg)==1,"Second story delivery at saloon");
        Check(s.Sign(story) && s.Deliver(story,Town.Index(Kind.Depot)) && s.Paid(story) && !s.Sign(story) &&
            s.townDeliveries==5 && s.TownBonus==15 && s.ValidTown(),"Finish story at depot and retain bonus");
        s.townChapter=99; Check(!s.ValidTown(),"Reject invalid journal data");
        for(int i=1;i<=4;i++)
        {
            var test=RanchState.Start(); test.day=i; test.minutes=720;
            foreach(var row in new[]{field,barn})
            {
                var job=test.Offer(row);
                if(job.item==Tool.None) test.hay=job.quantity; else test.Add(job.item,job.quantity);
                Check(test.Sign(row) && test.Deliver(row,Town.Index(job.destination)) && test.InStock(job)==0 && test.ValidTown(),job.title);
            }
        }
    }

    static void CookingChecks()
    {
        var unique=new HashSet<Tool>();
        foreach(var r in KitchenRecipe.All)
        {
            var batch=RanchState.Start();
            Check(unique.Add(r.dish) && KitchenRecipe.For(r.dish)==r && r.portions>=1 && r.portions<=RanchState.Max(r.dish)
                && r.minutes>0 && r.price>0 && Serving.From(r.dish).food>0,"Kitchen recipe for "+r.Name);
            var inputs=new HashSet<Tool>();
            foreach(var (item,count) in r.ingredients)
                Check(item!=r.dish && inputs.Add(item) && count>0 && batch.Add(item,count),"Ingredient for "+r.Name+" / "+item);
            int cash=batch.cash;
            Check(!batch.Cook(r,false,true) && batch.minutes==360,"Do not waste "+r.Name+" when full");
            Check(batch.Cook(r,false,false) && batch.Count(r.dish)==r.portions && batch.minutes==360+r.minutes &&
                batch.cash==cash && !batch.HasIngredients(r,false),"Pack whole batch of "+r.Name);
            foreach(var part in r.ingredients) Check(batch.Count(part.item)==0,"Spent exact "+part.item+" for "+r.Name);
            Check(batch.Ship()==0 && batch.Count(r.dish)==r.portions,"Bulk shipping keeps "+r.Name);
            int slot=Array.FindIndex(batch.bag,b=>b.item==r.dish);
            batch.hunger=batch.thirst=100;
            Check(batch.Consume(slot) && batch.Food==r.serving.food && batch.Hydration==r.serving.drink
                && batch.Count(r.dish)==r.portions-1,"Eat packed "+r.Name);
        }

        var s=RanchState.Start();
        var beans=KitchenRecipe.For(Tool.CampBeans);
        var chili=KitchenRecipe.For(Tool.Chili);
        Check(!s.Cook(beans,true,false) && s.beanSeed==12 && s.minutes==360,"Bean seeds are never food");
        s.Add(Tool.Meat,1); s.Add(Tool.Pintos,1); s.chest[0]=new Stack(Tool.Pintos,3);
        Check(!s.Cook(chili,false,false) && s.Count(Tool.Meat)==1 && s.beans==1 && s.chest[0].count==3 &&
            s.minutes==360,"Missing ingredients never consume time or goods");
        s.minutes=820; s.hunger=80; s.thirst=65;
        var dry=s.At(3,-4); dry.wet=false;
        Check(s.Cook(chili,true,true) && s.beans==0 && s.chest[0].count==2 && !s.Own(Tool.Meat)
            && s.Count(Tool.Chili)==1 && s.Food>70 && s.Hydration>50,"Backpack first, then chest, then serve one and pack one");
        Check(s.minutes==860 && s.Raining && dry.wet,"Cooking across a rain front waters the ranch");
        int stack=Array.FindIndex(s.bag,b=>b.item==Tool.Chili);
        Check(s.Sell(stack,true,true)==chili.price && s.shipment==chili.price && !s.Own(Tool.Chili),"Ship prepared food by choice");
        s.minutes=1540;
        Check(!s.Cook(beans,true,false) && s.chest[0].count==2 && s.minutes==1540,"Cooking must finish before 2 AM");
        s.minutes=1539;
        Check(s.Cook(beans,true,false) && s.minutes==1559 && s.chest[0].count==1,"Finish supper just before curfew");

        var full=RanchState.Start();
        for(int i=0;i<full.bag.Length;i++) full.bag[i]=new Stack(Tool.Stone,99);
        full.bag[0]=new Stack(Tool.Pintos,3); full.chest[0]=new Stack(Tool.Meat,1);
        full.hunger=90;
        Check(!full.Cook(chili,true,true) && full.beans==3 && full.hunger==90 && full.chest[0].count==1
            && full.minutes==360,"No room for leftovers preserves ingredients and time");
        Check(full.Cook(beans,false,true) && full.beans==2 && !full.Own(Tool.CampBeans),"Eat a single portion with a full pack");
        full.bag[1]=new Stack(Tool.Pintos,1); full.bag[0]=new Stack(Tool.Pintos,1);
        Check(full.Cook(chili,true,false) && full.Count(Tool.Chili)==2 && full.beans==0 && full.chest[0].count==0,
            "Cooking frees ingredient slots across split stacks");
        full.bag[0]=new Stack(Tool.Chili,98); full.bag[1]=new Stack(Tool.Pintos,4);
        full.chest[0]=new Stack(Tool.Meat,2);
        Check(!full.Cook(chili,true,false) && full.beans==4 && full.Count(Tool.Chili)==98 &&
            full.Cook(chili,true,true) && full.Count(Tool.Chili)==99,"Partly filled stack fits one leftover but not two");
    }

    static void Meals()
    {
        var s=RanchState.Start();
        Check(s.ValidNeeds && s.Food==100 && s.Hydration==100 && s.Recovery==1,"New rancher is fed");
        int cash=s.cash;
        Check(!s.OrderMeal(Kind.Cafe,0) && !s.OrderMeal(Kind.Store,0) && !s.OrderMeal(Kind.Cafe,99) && s.cash==cash,"No unnecessary or invalid orders");
        s.Tick(60,false,0);
        Check(s.Food==100 && s.Hydration==100,"Frozen clock preserves needs");
        s.Tick(84,false,.5f);
        Check(s.Food==96 && s.Hydration==95,"Day length scales food and thirst");
        s.Tick(1.2f,true);
        Check(s.Food==92 && s.Hydration==90,"Waiting still requires provisions");
        s.testSky=Sky.Dust; s.day=8; s.AdvanceMinutes(240);
        Check(s.Food==76 && s.Hydration==58,"Summer dust drains extra water across time periods");
        Check(s.Work(s.At(3,-4),Tool.Water) && s.Food<76 && s.Hydration<58,"Farm work spends food and water");
        s.AdvanceMinutes(3000); s.energy=s.rest=0;
        s.Tick(1,false,0);
        Check(s.Food==0 && s.Hydration==0 && s.energy>0 && s.energy<7 && s.health==10,"Low needs slow recovery without damage or lockout");
        s.Dawn(false);
        Check(s.Food==40 && s.Hydration==40 && s.Recovery==1,"Breakfast guarantees a fresh start");
        Check(!s.OrderMeal(Kind.Saloon,1) && s.cash==cash,"No saloon orders before eleven");
        s.cash=0;
        Check(!s.OrderMeal(Kind.Cafe,1) && s.Food==40 && s.cash==0,"No meal on credit");
        int water=s.water;
        Check(s.OrderMeal(Kind.Cafe,5) && s.cash==0 && s.Hydration==70 && s.water==water,"Free well water leaves the watering can alone");
        s.cash=9;
        Check(s.OrderMeal(Kind.Cafe,1) && s.cash==0 && s.Food==88 && !s.OrderMeal(Kind.Cafe,1),"Exact change buys one breakfast");
        s.cash=100; s.minutes=1230;
        Check(!s.OrderMeal(Kind.Cafe,1) && s.OrderMeal(Kind.Saloon,1) && s.cash==90 && s.Food==100 && s.Hydration==80,"Late supper capped at full");
        Check(s.OrderMeal(Kind.Saloon,7) && s.Hydration==80 && s.Count(Tool.Lemonade)==1 && s.cash==85,"Packed drink goes into inventory");
        int slot=Array.FindIndex(s.bag,b=>b.item==Tool.Lemonade);
        Check(s.Consume(slot) && s.Hydration==100 && !s.Consume(slot),"Drink once from the chosen slot");
        Check(s.OrderMeal(Kind.Saloon,6) && s.OrderMeal(Kind.Saloon,6) && s.Count(Tool.Lunch)==2,"Can pack food on a full stomach");
        slot=Array.FindIndex(s.bag,b=>b.item==Tool.Lunch);
        Check(!s.Consume(slot) && s.Count(Tool.Lunch)==2 && RanchState.Price(Tool.Lunch)==0,"Full rancher saves lunch for later");
        s.hunger=85;
        Check(s.Consume(slot) && s.Food==60 && s.Count(Tool.Lunch)==1,"One lunch per use");
        s.Add(Tool.Milk,1); s.thirst=50;
        Check(s.Consume(Array.FindIndex(s.bag,b=>b.item==Tool.Milk)) && s.Food==72 && s.Hydration==85,"Drink ranch milk");
        s.bag[1]=new Stack(Tool.Meat,1);
        Check(!s.Consume(1) && s.bag[1].count==1,"Cannot eat raw snake meat");
        for(int i=0;i<s.bag.Length;i++) s.bag[i]=new Stack(Tool.Stone,99);
        Check(!s.OrderMeal(Kind.Saloon,6) && s.cash==63 && s.OrderMeal(Kind.Saloon,0),"Full pack blocks takeout only and costs nothing");
        s.minutes=1560;
        Check(!s.OrderMeal(Kind.Saloon,3),"Last call respects the end of day");
        s.thirst=float.NaN;
        Check(!s.ValidNeeds,"Invalid needs rejected");
    }

    static void WeatherChecks()
    {
        var skies=new HashSet<Sky>();
        for(int d=1;d<=112;d++)
        for(int b=0;b<Weather.Count;b++)
        {
            var sky=Weather.Forecast(d,b);
            skies.Add(sky);
            bool winter=(d-1)/7%4==3;
            if(winter && Weather.Waters(sky) || !winter && sky==Sky.Snow || sky!=Weather.Forecast(d,b))
                Check(false,"Seasonal forecast day "+d);
        }
        Check(skies.Count==7 && !skies.Contains(Sky.Auto),"All seven seasonal weather conditions");
        var s=RanchState.Start(); var p=s.At(3,-4);
        s.Work(p,Tool.Corn); p.dry=2;
        int can=s.water; float energy=s.energy;
        s.AdvanceMinutes(479);
        Check(!s.Raining && p.Thirsty,"Still dry before the shower");
        s.Tick(.1f,true,0);
        Check(!s.Raining && !p.wet,"Frozen clock cannot trigger a shower");
        s.AdvanceMinutes(1);
        Check(s.Raining && p.wet && p.dry==0 && s.water==can && s.energy==energy &&
            s.plots.TrueForAll(t=>t.tilled==t.wet),"Rain waters all tilled plots without spending water or energy");
        Check(!s.Work(p,Tool.Water) && s.SoakFields()==0,"Rain cannot double water a plot");
        var fresh=s.At(4,-5); s.Add(Tool.HaySeed,1);
        Check(s.Work(fresh,Tool.Hoe) && fresh.wet && s.Work(fresh,Tool.HaySeed) && fresh.wet,"Till and sow hay during rain");
        s.AdvanceMinutes(241);
        Check(!s.Raining && p.wet && fresh.wet,"Soil stays damp after rain");
        s.Dawn(false);
        Check(p.growth==1 && fresh.growth==1 && !p.wet,"A shower counts as one day of watering");
        var jump=RanchState.Start();
        jump.AdvanceMinutes(850);
        Check(jump.At(3,-4).wet && !jump.Raining,"Time skip through a whole shower");
        var storm=RanchState.Start(); storm.testSky=Sky.Storm; storm.water=0;
        Check(storm.SoakFields()>0 && storm.Work(storm.At(3,-4),Tool.Beans) && storm.At(3,-4).wet,"Thunderstorm waters beans with an empty can");
        storm.Dawn(false);
        Check(storm.At(3,-4).growth==1 && storm.At(3,-4).wet,"Morning storm waters the next day too");
        var morning=RanchState.Start();
        morning.day=9; morning.minutes=1310;
        var thirsty=morning.At(3,-3); thirsty.dry=1;
        var report=morning.Dawn(false);
        Check(morning.Raining && thirsty.wet && thirsty.dry==0 && report.Contains("Rain watered") &&
            !report.Contains(" today!"),"Dawn shower replaces the stale water warning");
        var trip=RanchState.Start(); trip.minutes=815;
        trip.Pan();
        Check(trip.Raining && trip.At(4,-4).wet,"Panning through a weather change waters the ranch");
        foreach(var kind in new[]{Sky.Dust,Sky.Snow,Sky.Fog,Sky.Cloudy,Sky.Clear})
        {
            var dry=RanchState.Start(); dry.testSky=kind;
            Check(dry.SoakFields()==0 && !dry.At(3,-4).wet,kind+" leaves soil dry");
        }
    }

    // Run.ps1 gives each part its own process so they can go side by side. With no part named, everything runs.
    public static int Main(string[] args)
    {
        string part=args.Length>0?args[0]:"all"; bool all=part=="all";
        if(all || part=="talk") { Clothes(); Talk(); }
        if(all || part=="town") { TownLife(); Hoards(); }
        if(all || part=="ranch") Ranch();
        if(all || part=="land") { Wild(); Seated(); Planted(); }
        Console.WriteLine(count + " checks passed" + (failed>0?", "+failed+" FAILED.":"."));
        return failed>0?1:0;
    }
    static void Ranch()
    {
        CookingChecks();
        Meals();
        WeatherChecks();
        TownWork();
        var s = RanchState.Start(false);
        s.testSky=Sky.Clear; // The drought test needs four consecutive dry days.
        Plot p = s.At(3, -4);
        Check(s.water == 20 && s.cash == 150 && s.day == 1, "Fresh ranch");
        foreach (var a in s.Plan(p, Tool.Corn, true, true)) s.Work(a, Tool.Corn);
        Check(s.cornSeed == 9 && s.energy == 100, "Three seeds, no stamina");
        Check(!s.Work(p, Tool.Beans) && s.beanSeed == 12, "Occupied plot");
        s.water = 2;
        foreach (var a in s.Plan(p, Tool.Water, true, true)) s.Work(a, Tool.Water);
        Check(s.water == 0 && p.wet && s.energy == 98 && s.limit == 99.5f, "Partial row and stamina");
        s.Tick(2, false);
        Check(s.energy == s.limit, "Rest respects fatigue");
        var missed = s.At(4, -4);
        s.Dawn(false);
        Check(!p.wet && p.growth == 1 && missed.dry == 1, "Watered growth");
        s.Dawn(false);
        Check(missed.Thirsty && !p.Thirsty, "Drought warning");
        s.Dawn(false);
        Check(missed.plant == Plant.None && missed.tilled && p.Thirsty, "Withering");
        s.water = 20;
        for (int i = 0; i < 3; i++) { s.Work(p, Tool.Water); s.Dawn(false); }
        Check(p.Ripe && p.dry == 0, "Rescue on last day");
        s.Dawn(false);
        Check(s.Work(p, Tool.Hoe) && !p.Ripe && s.corn > 0, "Ripe crop waits and harvest overrides the tool");
        var beans = s.At(-5,-2);
        s.Work(beans, Tool.Water);
        Check(s.beans >= 2 && beans.growth == 1 && beans.plant == Plant.Beans, "Bean regrowth");
        int total = s.Value;
        Check(s.Ship() == total && s.Ship() == 0 && s.cash == 150, "Ship exactly once");
        s.Dawn(false);
        Check(s.cash == 150 + total && s.shipment == 0, "Overnight payment");
        var rock = s.At(8,-3);
        Check(!s.Work(rock, Tool.Pick) && s.Buy(3) && !s.Buy(3), "Tool ownership");
        s.Work(rock, Tool.Pick);
        Check(rock.hits == 1 && s.stone == 0, "First hit");
        s.Work(rock, Tool.Pick);
        Check(s.stone == 2 && s.Work(rock, Tool.Hoe), "Clear and reclaim");
        s.cash = 250;
        Check(!s.Buy(6), "Materials required for well");
        s.wood = 8; s.stone = 10;
        Check(s.Buy(6) && !s.well && s.wood == 0 && s.cash == 0, "Pay for repairs");
        s.cash = 200;
        s.Dawn(true);
        Check(s.cash == 180 && s.well && s.health == 10, "Pass out and finish repairs");
        Check(s.Plan(null, Tool.Hoe, true, true).Count == 0, "Protected land");
        var raw=s.At(-3,-5);
        var row=s.Plan(raw,Tool.Hoe,true,true);
        foreach(var plot in row) s.Work(plot,Tool.Hoe);
        Check(row.Count == 3 && raw.tilled && s.energy == 91, "Break new ground in rows");
        s.beanSeed=1;
        Check(s.Plan(raw,Tool.Beans,true,true).Count==1,"One seed limits row");
        Check(s.At(0,-3)==null && s.At(2,-6)==null, "Lane and fences protected");
        Check(s.plots.TrueForAll(plot => s.At(plot.x,plot.z)==plot), "Plot coordinates unique");
        var ranch=Frontier.Landscape();
        Check(ranch.points.Count>30000 && ranch.points.Count==ranch.colors.Count*3, "Ranch triangle colors");
        Check(ranch.points.TrueForAll(v=>!float.IsNaN(v.X+v.Y+v.Z) && !float.IsInfinity(v.X+v.Y+v.Z)), "Finite ranch geometry");
        Check(s.plots.TrueForAll(plot => {
            var model = FarmModels.Tile(plot);
            return model.points.Count==model.colors.Count*3 && (!plot.tilled || model.points.Count>0);
        }), "Field mesh coverage");
        var home=RanchState.Start(false);
        Check(!home.CanSleep && !Rooms.Blocked(Place.Cabin,-1.79f,1.23f) && Rooms.Blocked(Place.Cabin,-3.72f,1.43f),"Bed and wake point");
        home.minutes=1200;
        Check(home.CanSleep && !RanchState.Open(Place.Store,home.minutes),"Bedtime and closing");
        home.minutes=1560;
        Check(!home.CanSleep && RanchState.Open(Place.Store,360) && !RanchState.Open(Place.Workshop,479) &&
            RanchState.Open(Place.Workshop,480) && !RanchState.Open(Place.Workshop,1080),"Business hours and pass out");
        foreach(Place area in new[]{Place.Cabin,Place.Store,Place.Workshop,Place.Smithy})
        {
            var model=area==Place.Cabin?Rooms.Cabin():Rooms.Shop(area);
            Check(model.points.Count>1000 && model.points.Count==model.colors.Count*3 && !Rooms.Blocked(area,0,-2.8f-Rooms.Deep(area)),area+" mesh and doorway");
            for(float z=-2.8f-Rooms.Deep(area);z<=Rooms.Deep(area);z+=.1f) if(Rooms.Blocked(area,0,z)) throw new Exception("Blocked entry "+area);
        }
        Check(home.Move(2,26,5) && home.bag[26].count==5 && home.cornSeed==12,"Split stack");
        Check(!home.Move(26,0,3) && home.Move(26,0,5) && home.Own(Tool.Hoe),"Tool swap without partial overwrite");
        Check(home.Move(0,2,5) && home.bag[2].count==12,"Merge stacks");
        home.wood=9;
        Check(home.Sell(0,false)==4 && home.wood==8 && home.Sell(0,true,true)==32 && home.shipment==32 && home.cash==154,"Sell or ship materials");
        home.cash=500;
        Check(home.Buy(7) && home.Buy(8) && !home.Buy(8),"Buy building tools once");
        home.wood=12;
        var plotSite=home.At(1,-5);
        Check(!home.Construct(home.At(2,-4)) && home.Construct(plotSite) && home.wood==10 && !home.Construct(plotSite),"Protected and occupied tiles");
        home.Strike(plotSite); home.Strike(null); home.Strike(null);
        Check(home.Mend(plotSite) && home.Mend(null) && home.TotalDamage==1 && home.wood==8,"Manual repairs");
        home.Dawn(false);
        Check(home.energy==95 && home.limit==95,"Cabin damage affects rest");
        Check(home.Dismantle(plotSite) && home.wood==10 && plotSite.piece==Piece.None,"Reclaim wood");
        home.plan=Piece.Gate;
        Check(home.Construct(plotSite) && FarmModels.Tile(plotSite,home).points.Count>0,"Gate built");
        home.Strike(plotSite); home.Strike(plotSite); home.Strike(plotSite);
        Check(plotSite.piece==Piece.None && plotSite.broken==0,"Barrier destroyed");
        Check(home.Buy(9) && !home.Buy(9),"Order overnight mending");
        home.Dawn(false);
        Check(home.damage==0 && home.energy==100 && !home.mending,"Restore cabin");
        var imported=GodotRanch.Read(@"{""version"":1,""day"":5,""state"":{
          ""money"":99,""inventory"":[null,{""item"":""watering_can"",""charge"":14},{""item"":""axe""}],
          ""ground_items"":{""res://scenes/world/farm.tscn"":[{""item"":""wood"",""count"":2}]},
          ""farm"":{""plots"":{""11,18"":{""crop"":""beans"",""days_grown"":2,""dry_days"":1}},
          ""built"":{""15,20"":""gate""},""built_damage"":{""15,20"":2}},""works"":[""well""]}}");
        Check(imported.day==5 && imported.cash==99 && imported.bag[1].item==Tool.Water && imported.bag[2].item==Tool.Axe && imported.water==14 && imported.well,"Godot morning and inventory");
        Check(imported.At(-2,-3).plant==Plant.Beans && imported.At(-2,-3).growth==2 && imported.At(-2,-3).dry==1,"Godot crop mapping");
        Check(imported.At(2,-5).piece==Piece.Gate && imported.TotalDamage==2,"Godot building mapping");
        Check(imported.drops.Count==1 && imported.drops[0].stack.count==2,"Godot ground inventory");
        Check(imported.Transfer(2,true,false) && !imported.Own(Tool.Axe) && imported.ShopError(2)=="Already purchased","Stored tools prevent duplicate purchases");
        Check(imported.Transfer(0,false,false) && imported.Own(Tool.Axe),"Withdraw tool");
        var big=RanchState.Start();
        Check(big.plots.Count>1800 && big.plots.TrueForAll(t=>big.At(t.x,t.z)==t),"Expanded unique field");
        Check(big.Own(Tool.Axe) && big.Own(Tool.Pick) && big.Own(Tool.Scythe) && big.Own(Tool.Saw),"Starter tools");
        int tiles=big.plots.Count;
        int wild=big.plots.FindAll(t=>t.obstacle!=Obstacle.None).Count;
        Console.WriteLine("Plots "+tiles+" / debris "+wild);
        Check(wild>1200 && wild<tiles*3/4,"Clearable wilderness and open space");
        Check(big.At(-16,-25)==null && big.At(1,-17)==null && big.At(0,-35)==null && big.At(29,0)==null,"Water and travel lanes");
        Check(RanchLand.AtWater(-11,-25) && !RanchLand.AtWater(0,-25),"Pond refill");
        var oak=big.plots.Find(t=>t.z<-18 && t.obstacle==Obstacle.Oak);
        Check(!big.Work(oak,Tool.Pick) && big.Work(oak,Tool.Axe) && big.Work(oak,Tool.Axe) && big.Work(oak,Tool.Axe),"Clear new grove");
        Check(big.wood==3 && big.Work(oak,Tool.Hoe) && !big.OpenGround(oak.x,oak.z) && big.Reclaim(oak),"Restore a field to bare ground");
        Check(big.Construct(oak) && big.Dismantle(oak) && big.Work(oak,Tool.Hoe) && big.Work(oak,Tool.Beans) && !big.Reclaim(oak),"Build or farm on reclaimed ground");
        big.ExpandRanch();
        Check(big.plots.Count==tiles && big.At(oak.x,oak.z).plant==Plant.Beans && big.Count(Tool.Axe)==1,"Migration never regenerates cleared plots or duplicates tools");
        Check(!big.OpenGround(-1,-13,3,3),"Multi-tile footprint respects paths");
        var prior=RanchState.Start(false);
        prior.Work(prior.At(2,-5),Tool.Hoe);
        prior.ExpandRanch();
        Check(prior.plots.Count==tiles && prior.At(2,-5).tilled && prior.At(10,-7).obstacle==Obstacle.Oak,"Upgrade from Homestead");
        big.plan=Piece.Shed; big.wood=24;
        var shed=big.At(1,-3);
        Check(!big.Construct(shed) && big.wood==24,"Cannot build over worked land");
        shed=big.At(1,-8);
        Check(big.Construct(shed) && big.wood==12 && big.At(2,-7).piece==Piece.Foundation,"Pay for 2x2 shed");
        Check(!big.Work(big.At(2,-7),Tool.Hoe) && !big.Construct(big.At(2,-8)),"Entire building footprint is reserved");
        big.Strike(big.At(2,-7));
        Check(big.Dismantle(big.At(2,-8)) && big.wood==23 && big.OpenGround(1,-8,2,2),"Remove shed from any corner");
        Check(big.Construct(shed),"Rebuild shed");
        for(int i=0;i<3;i++) big.Strike(big.At(2,-7));
        Check(big.OpenGround(1,-8,2,2),"Raid damage releases occupied land");
        var farm=RanchState.Start();
        var recommended=farm.SuggestedSite();
        var gateSite=farm.SuggestedGate(out int toClear);
        int toRemove=0;
        for(int x=gateSite.x-3;x<=gateSite.x+3;x++)
        for(int z=gateSite.z;z<=gateSite.z+5;z++) if(farm.At(x,z).obstacle!=Obstacle.None) toRemove++;
        Check(toRemove==toClear,"Map counts obstacles inside a proposed pasture");
        Check(recommended!=null && farm.OpenGround(recommended.x,recommended.z,5,4),"Suggested barn site");
        farm.cash=500; farm.wood=18; farm.stone=5; farm.plan=Piece.Barn;
        var site=farm.At(2,-16);
        for(int x=2;x<7;x++)
        for(int z=-16;z< -12;z++) farm.At(x,z).obstacle=Obstacle.None;
        Check(farm.BuyAnimal(true)==null && farm.cash==500,"No cattle without barn");
        Check(!farm.Construct(site) && farm.wood==18,"Barn needs stone");
        farm.stone=6; farm.At(6,-13).obstacle=Obstacle.Stone;
        Check(!farm.Construct(site) && farm.stone==6,"Block occupied back corner");
        farm.At(6,-13).obstacle=Obstacle.None;
        Check(farm.Construct(site) && farm.wood==0 && farm.stone==0 && farm.ValidBarn(),"Pay exact barn materials");
        Check(farm.Anchor(farm.At(6,-13))==site && !farm.OpenGround(4,-15),"Entire barn footprint reserved");
        Check(farm.Dismantle(farm.At(6,-13)) && farm.wood==18 && farm.stone==6 && farm.OpenGround(2,-16,5,4),"Reclaim empty barn");
        farm.Construct(site);
        farm.cash=24;
        Check(farm.BuyAnimal(false)==null && farm.cash==24,"No overdraw");
        farm.cash=500;
        var calf=farm.BuyAnimal(true); var chick=farm.BuyAnimal(false);
        Check(!farm.Rename(calf,"  ") && !farm.Rename(chick,"<b>") && farm.Rename(calf," Rosie ") && calf.name=="Rosie","Naming animals");
        Check(farm.BuyAnimal(true,0)==null && farm.BuyAnimal(true,5)==null,"Reject occupied and wrong pens");
        Check(farm.cash==410 && !farm.Dismantle(site),"Animals protect occupied barn");
        for(int i=0;i<4;i++) farm.Strike(farm.At(6,-13));
        Check(farm.Barn==site && site.broken==2 && farm.ValidBarn(),"Raid cannot delete livestock");
        farm.fiber=1; farm.water=1;
        Check(farm.Tend(true)==1 && farm.Tend(true)==0 && farm.Tend(false)==1 && farm.Hungry==1,"Limited feed and water");
        farm.Dawn(false);
        Check(calf.caredDays==1 && chick.caredDays==0 && chick.condition==2,"Neglect lowers condition and pauses growth");
        farm.fiber=20; farm.water=20;
        for(int d=0;d<2;d++)
        {
            Check(farm.Tend(true)==2 && farm.Tend(false)==2 && farm.Tend(true)==0 && farm.Tend(false)==0,"Daily care exactly once");
            Check(farm.Pet(chick) && !farm.Pet(chick),"Pet once a day");
            farm.Dawn(false);
        }
        Check(calf.Adult && chick.Adult && calf.ready==1 && chick.ready==1,"Milk and eggs after growth");
        Check(!farm.SellAnimal(calf),"Collect before sale");
        var pack=farm.bag; farm.bag=new Stack[27];
        for(int i=0;i<27;i++) farm.bag[i]=new Stack(Tool.Fiber,99);
        Check(farm.CollectProduce()==0 && calf.ready==1,"Full backpack keeps produce safe");
        farm.bag=pack;
        Check(farm.CollectProduce()==2 && farm.CollectProduce()==0 && farm.Value==34,"Collect once");
        Check(farm.Ship()==34 && farm.Ship()==0,"Milk and eggs ship once");
        farm.Dawn(false);
        Check(farm.cash==444 && calf.ready==0 && chick.ready==0,"Pay and pause production");
        Check(farm.BuyAnimal(true)!=null && farm.BuyAnimal(true)!=null && farm.BuyAnimal(true)==null,"Cattle capacity");
        Check(farm.BuyAnimal(false)!=null && farm.BuyAnimal(false)!=null && farm.BuyAnimal(false)==null,"Roost capacity");
        Check(farm.SellAnimal(calf) && !farm.SellAnimal(calf) && farm.BuyAnimal(true).pen==0,"Animal sale frees pen");
        Check(Rooms.Inside(Place.Barn) && !Rooms.Blocked(Place.Barn,0,-4.3f) && Rooms.Blocked(Place.Barn,-2,0),"Barn aisle and doorway");
        Check(BarnModels.Outside(0).points.Count>1000 && BarnModels.Interior().points.Count>1000,"Barn meshes");
        farm.Raze(7,-24,7,6);
        farm.wood=22;
        Check(!farm.BuildPasture(10,-24) && farm.wood==22,"Pasture material check");
        farm.wood=23;
        var corner=farm.At(7,-24);
        corner.tilled=true;
        Check(!farm.BuildPasture(10,-24) && farm.wood==23,"Protect existing field");
        corner.tilled=false;
        Check(farm.BuildPasture(10,-24) && farm.wood==0 && farm.pastures.Count==1,"Build enclosed field");
        var pastureGate=farm.At(10,-24);
        Check(farm.FieldAt(pastureGate).ground.Count==20 && farm.Hungry==6,"Pasture capacity");
        int stockpile=farm.fiber;
        farm.ToggleGrazing(pastureGate);
        Check(farm.Outside && farm.Hungry==0 && farm.Thirsty==6 && farm.fiber==stockpile,"Grazing replaces feed only");
        farm.ToggleGrazing(); farm.ToggleGrazing();
        Check(farm.grazing.Fresh(farm.day)==14 && farm.Tend(true)==0,"No double feeding on recall");
        farm.minutes=1080;
        Check(!farm.Outside && farm.turnout,"Dusk recall");
        farm.Dawn(false);
        Check(farm.Outside && farm.grazing.Fresh(farm.day)==8,"Daily turnout");
        farm.Dawn(false);
        Check(farm.grazing.Fresh(farm.day)==8,"Cut grass regrows on second morning");
        Check(farm.Dismantle(corner) && !farm.Outside && farm.pastures.Count==0 && farm.wood==1,"Missing corner recalls animals and refunds one post");
        farm.plan=Piece.Fence; farm.wood=3;
        Check(farm.Construct(corner) && farm.pastures.Count==1,"Manual fence repair restores pasture");
        farm.ToggleGrazing();
        for(int i=0;i<3;i++) farm.Strike(pastureGate);
        Check(!farm.Outside && farm.pastures.Count==0,"Broken gate ends turnout");
        farm.plan=Piece.Gate; farm.wood=3;
        Check(farm.Construct(pastureGate) && farm.pastures.Count==1,"Manual gate supported");
        farm.day=18; farm.water=20; farm.cash=16;
        var grass=farm.At(8,-26);
        grass.obstacle=Obstacle.None;
        Check(farm.Buy(10) && farm.cash==12 && farm.Work(grass,Tool.Hoe) && farm.Work(grass,Tool.HaySeed) &&
            !farm.Own(Tool.HaySeed),"Buy and sow hay");
        for(int i=0;i<3;i++) { farm.Work(grass,Tool.Water); farm.Dawn(false); }
        Check(grass.Ripe && !farm.Work(grass,Tool.Water) && farm.Work(grass,Tool.Scythe) && farm.hay==4 &&
            !farm.Work(grass,Tool.Scythe),"Scythe sends four portions to loft once");
        farm.Buy(10); farm.Work(grass,Tool.HaySeed); farm.Work(grass,Tool.Water);
        farm.ToggleGrazing(); farm.Dawn(false);
        Check(farm.Winter && !farm.Outside && farm.Hungry==6 && farm.WinterNeed==42,"First frost suspends turnout");
        farm.fiber=1;
        Check(farm.Tend(true)==5 && farm.hay==0 && farm.fiber==0 && farm.Hungry==1 && farm.WinterNeed==37,"Partial winter ration plus fiber");
        for(int i=0;i<7;i++) farm.Dawn(false);
        Check(farm.Season=="Spring" && farm.Outside && grass.growth==1 && grass.dry==0,"Dormant hay and spring turnout");
        var town=RanchState.Start();
        foreach(var tile in town.plots) tile.obstacle=Obstacle.None;
        town.wood=99; town.stone=99; town.fiber=30;
        Check(town.PlacePiece(Piece.Dairy,4,-16,1,3) && town.wood==89 && town.stone==95,"Dairy material cost");
        var milkHouse=town.At(4,-16);
        Check(town.Anchor(town.At(5,-14))==milkHouse && town.ValidConstruction(),"Rotated footprint");
        Check(!town.PlacePiece(Piece.Mill,5,-14,0) && town.wood==89,"Overlap blocked without payment");
        town.Add(Tool.Milk,5);
        Check(!town.StartOrder(milkHouse,Tool.Butter,6) && !town.StartOrder(milkHouse,Tool.Meal,1) &&
            town.StartOrder(milkHouse,Tool.Cheese,2) && town.Count(Tool.Milk)==1,"Recipe and batch limits");
        Check(!town.StartOrder(milkHouse,Tool.Butter,1) && !town.Dismantle(milkHouse) && !town.Collect(milkHouse),"Protect active order");
        Check(!town.PlacePiece(Piece.Dairy,0,-16,0,0,milkHouse) && milkHouse.batch==2,"Invalid move is atomic");
        Check(town.PlacePiece(Piece.Dairy,5,-15,0,0,milkHouse) && town.ValidConstruction(),"Move across own footprint");
        var moved=town.At(5,-15);
        Check(moved.batch==2 && moved.paint==3 && town.Remaining(moved)==480 && milkHouse.piece==Piece.None,"Move retains paint and timer");
        town.minutes+=479;
        Check(!town.Collect(moved),"No early collection");
        town.minutes++;
        var stock=town.bag; town.bag=new Stack[27];
        for(int i=0;i<27;i++) town.bag[i]=new Stack(Tool.Fiber,99);
        Check(!town.Collect(moved) && town.Ready(moved),"Full bag retains finished products");
        town.bag=stock;
        Check(town.Collect(moved) && !town.Collect(moved) && town.Count(Tool.Cheese)==2,"Order pays once");
        Check(town.UpgradeHouse() && !town.UpgradeHouse() && town.StartOrder(town.cellar,Tool.Aged,1),"Cellar upgrade and cheese aging");
        town.Dawn(false);
        Check(town.Remaining(town.cellar)==480 && !town.Collect(town.cellar),"Overnight production follows clock");
        town.minutes+=480;
        Check(town.Collect(town.cellar) && town.Ship()==248 && town.Ship()==0,"Aged cheese, milk and cheese shipment");
        Check(town.Dismantle(town.At(7,-14)) && town.OpenGround(5,-15,3,2),"Reclaim via rear corner");
        Check(town.PlacePiece(Piece.Barn,2,-16,1) && town.ValidBarn() && town.Anchor(town.At(5,-12))==town.Barn,"Barn turned 90 degrees");
        town.BuyAnimal(false);
        Check(town.PlacePiece(Piece.Barn,3,-16,2,0,town.Barn) && town.ValidBarn() && town.herd.Count==1,"Relocate occupied barn");
        Check(town.PlacePiece(Piece.Silo,8,-16,0) && town.PlacePiece(Piece.Trough,10,-16,1),"Build automated supplies");
        town.hay=4;
        var tub=town.At(10,-16);
        Check(town.FillTrough(tub)==20 && tub.stored==19 && town.water==0,"Refill and water instantly");
        town.Dawn(false);
        Check(town.hay==3 && town.Hungry==0 && town.Thirsty==0 && tub.stored==18,"Automatic dawn chores");
        Check(town.PlacePiece(Piece.Workshop,12,-16,0) && town.StartOrder(town.At(12,-16),Tool.Bench,1),"Start furniture");
        town.minutes+=120;
        Check(town.Collect(town.At(12,-16)) && town.Ship()==0 && town.PlacePiece(Piece.Bench,15,-16,3) &&
            town.Count(Tool.Bench)==0 && town.Dismantle(town.At(15,-16)) && town.Own(Tool.Bench),"Furniture placement, recovery, shipping exclusion");
        foreach(var r in Recipe.All)
        {
            var test=RanchState.Start();
            test.expanded=true; test.wood=30; test.stone=20;
            var work=r.station==Piece.Cellar?test.cellar:test.At(2,-16);
            if(work!=test.cellar) work.piece=r.station;
            test.Add(r.input,r.amount);
            if(r.second>0) test.Add(r.extra,r.second);
            Check(test.StartOrder(work,r.product,1) && !test.Ready(work),"Start "+r.product);
            test.minutes+=r.minutes;
            Check(test.Collect(work) && test.Count(r.product)==1 && RanchState.Price(r.product)>0,"Finish "+r.product);
        }
        for(Piece k=Piece.Dairy;k<=Piece.Arbor;k++)
            Check(FarmModels.Tile(new Plot{piece=k,turn=1,paint=2}).points.Count>0,"Model "+k);
        var stable=RanchState.Start();
        stable.cash=239;
        Check(!stable.BuyHorse(0,"Copper") && !stable.horse.owned && stable.Mouths==0,"Horse price");
        stable.cash=300;
        Check(!stable.BuyHorse(4,"Copper") && !stable.BuyHorse(0,"") && !stable.BuyHorse(0,"<b>Copper") && !stable.BuyHorse(0,"Thirteen chars") && stable.cash==300,"Horse papers");
        Check(stable.BuyHorse(2," Ash ") && stable.cash==60 && stable.horse.name=="Ash" && !stable.BuyHorse(1,"Dusty"),"One horse per ranch");
        var steed=stable.horse;
        Check(steed.hitched && steed.area==Place.Ranch && steed.x==RanchState.RailX && stable.ValidHorse(),"Horse waits at the rail");
        Check(stable.WinterNeed==RanchState.SeasonLength,"Horse counts toward winter hay");
        float gallop=0;
        while(steed.Gallop(.1f) && gallop<60) gallop+=.1f;
        Check(gallop>4 && gallop<8 && steed.wind==0 && !steed.Gallop(.1f),"Gallop runs out of breath");
        for(int i=0;i<200;i++) steed.Breathe(.1f);
        Check(steed.wind==steed.MaxWind,"Horse recovers its breath");
        stable.TendHorse(); stable.Dawn(false);
        Check(steed.bond==1 && !steed.tired && !steed.fed && steed.MaxWind==76,"Care builds a bond");
        stable.hay=0; stable.fiber=0; stable.water=0;
        Check(stable.TendHorse().Contains("Still needs hay or fiber and water") && steed.petted && !steed.fed,"Tend with what is at hand");
        stable.Dawn(false);
        Check(steed.tired && steed.bond==0 && !steed.Gallop(.1f),"Neglected horse won't gallop");
        stable.hay=2; stable.fiber=0; stable.water=5;
        stable.TendHorse();
        Check(steed.Cared && stable.hay==1 && stable.water==4,"Feed and water a horse");
        Check(stable.At(13,-18)!=null,"Post site"); stable.Raze(13,-19,1,2);
        stable.At(13,-18).piece=Piece.Hitch;
        steed.x=290; steed.z=20; stable.Dawn(false);
        Check(steed.area==Place.Ranch && steed.hitched && Math.Abs(steed.x-13)<.01f && Math.Abs(steed.z+19.15f)<.01f,"Home to your own hitching post");
        steed.x=float.NaN; steed.name="";
        Check(stable.ValidHorse() && steed.x==13 && steed.name=="Ash","Repair a lost horse");
        steed.bond=9; Check(!stable.ValidHorse(),"Reject a bad horse");
        town.GrantHorse(0,"Copper"); town.horse.fed=town.horse.watered=false; town.hay=5; town.At(10,-16).stored=9;
        town.Dawn(false);
        Check(town.horse.fed && town.horse.watered && town.hay==3 && town.At(10,-16).stored==7,"Silo and trough serve the horse");
        for(int c=0;c<4;c++)
            foreach(var part in new[]{HorseModels.Body(c,true),HorseModels.Neck(c,true),HorseModels.Head(c,true),HorseModels.Tail(c),HorseModels.Thigh(c,true),HorseModels.Shin(c,false)})
                Check(Sound(part) && part.points.Count>300,"Horse model "+Horse.Coats[c]);
        Sidearm.Load(System.IO.File.ReadAllBytes(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"../Assets/Resources/Guns/Peacemaker.bytes")));
        for(int i=1;i<RanchState.Names.Length;i++) Check(Sound(ItemModels.Icon((Tool)i)) && ItemModels.Icon((Tool)i).points.Count>30,"Picture of "+RanchState.Names[i]);
        Check(Sound(Frontier.Landscape()),"Smooth normals and surfaces");
        Check(Sound(HorseModels.Rein()),"Reins");
        foreach(var part in new[]{Sidearm.Whole(),Sidearm.Flash()}) Check(Sound(part) && part.points.Count>30,"Revolver part");
        { var colt=Sidearm.Whole().points; float nose=colt.Min(p=>p.Z),butt=colt.Max(p=>p.Z); Check(butt-nose>.27f && butt-nose<.31f && Math.Abs(nose-Sidearm.Muzzle)<.002f,"A revolver the size of a revolver"); }
        // Growth and rock: something of every kind, none of it out of reach for good.
        var wilds=RanchState.Start();
        for(int k=1;k<Growth.Count;k++)
        {
            var kind=(Obstacle)k; var info=Growth.Of(kind);
            int seen=wilds.plots.FindAll(t=>t.obstacle==kind).Count;
            Check(seen>0 && Growth.Of(kind).level<=RanchState.BestLevel(info.tool),info.name+" x"+seen);
            for(int hits=0;hits<info.hits;hits+=2)
                if(!Sound(FarmModels.Tile(new Plot{x=20,z=-10,obstacle=kind,hits=hits}))) Check(false,"Model of "+info.name);
        }
        int easy=0,all=0,held=0;
        foreach(var t in wilds.plots)
        {
            if(RanchGrowth.Yard(t.x,t.z)) { if(t.obstacle>Obstacle.Brush) Check(false,"The yard stays easy"); }
            if(t.obstacle!=Obstacle.None) { all++; if(wilds.Able(t.obstacle)) easy++; }
            if(wilds.Giant(t)!=null) held++;
        }
        Console.WriteLine("Clearable with worn tools "+easy+" of "+all+", held by giants "+held);
        Check(easy>all*.7f && easy<all*.93f && held>=120 && held<700,"Most of the ranch can be cleared at the start, but not all");
        var again=RanchState.Start();
        Check(again.plots.TrueForAll(t=>wilds.At(t.x,t.z).obstacle==t.obstacle),"The same wild land every time");
        var giant=wilds.plots.Find(t=>t.obstacle==Obstacle.Giant); var root=wilds.At(giant.x+1,giant.z);
        Check(wilds.Blocked(giant,Tool.Axe).StartsWith("Needs a steel axe") && !wilds.Work(giant,Tool.Axe) && wilds.Blocked(root,Tool.Hoe).Contains("giant cottonwood"),"A giant shrugs off a worn axe and holds its ground");
        wilds.cash=1000; wilds.wood=99; wilds.stone=99;
        Check(!wilds.OpenGround(root.x,root.z) && wilds.SiteError(Piece.Shed,root.x,root.z,0)!="","No building on giant roots");
        Check(wilds.Improve(Tool.Axe) && wilds.cash==860 && wilds.wood==89 && wilds.stone==89 && wilds.Title(Tool.Axe)=="Iron axe","Iron axe");
        Check(!wilds.Work(giant,Tool.Axe) && wilds.Improve(Tool.Axe) && !wilds.Improve(Tool.Axe) && wilds.cash==480,"Steel axe");
        wilds.wood=0; int swings=0; while(giant.obstacle!=Obstacle.None && swings<20) { wilds.energy=100; wilds.limit=100; Check(wilds.Work(giant,Tool.Axe),"Swing at the giant"); swings++; }
        Check(swings==10 && wilds.wood==24 && wilds.Giant(root)==null && wilds.Blocked(root,Tool.Hoe)=="" && wilds.OpenGround(root.x-1,root.z),"Felling a giant frees its ground");
        var plain=wilds.plots.Find(t=>t.obstacle==Obstacle.Oak);
        Check(wilds.Swings(plain)==1 && wilds.Work(plain,Tool.Axe) && plain.obstacle==Obstacle.None && wilds.wood==27,"Steel fells an oak in one swing");
        var ledge=wilds.plots.Find(t=>t.obstacle==Obstacle.Outcrop);
        Check(wilds.Improve(Tool.Pick) && wilds.cash==340 && wilds.ForgeError(Tool.Pick)=="Needs $380","Costs are checked");
        wilds.BestTools(); wilds.stone=0;
        for(int i=0;i<10;i++) { wilds.energy=wilds.limit=100; wilds.Work(ledge,Tool.Pick); }
        Check(ledge.obstacle==Obstacle.None && wilds.stone==22 && wilds.Count(Tool.Nugget)==1,"Outcrop gives stone and gold");
        // An older ranch: cleared land stays cleared, and nothing grows into what was built.
        var older=RanchState.Start(); older.version=6; older.plots.RemoveAll(t=>!RanchLand.Home(t.x,t.z)); foreach(var t in older.plots) t.obstacle=RanchLand.Cover(t.x,t.z);
        older.Raze(-28,-34,20,8); var kept=older.At(-20,-30); kept.tilled=true;
        older.Raze(8,-34,1,1);
        var bare=older.plots.FindAll(t=>t.obstacle==Obstacle.None);
        int before=older.plots.FindAll(t=>t.obstacle!=Obstacle.None).Count;
        older.Overgrow();
        Check(older.OpenGround(8,-34) && bare.TrueForAll(t=>t.obstacle==Obstacle.None && older.Giant(t)==null),"Single cleared tiles stay buildable, including under neighboring roots");
        Check(older.version==7 && kept.tilled && older.plots.TrueForAll(t=>t.x< -28 || t.x>-9 || t.z< -34 || t.z>-27 || t.obstacle==Obstacle.None) &&
            older.plots.FindAll(t=>t.obstacle!=Obstacle.None).Count<=before,"Older ranches grow wilder only where they were wild");
        Check(older.ValidTools() && older.axeLevel==1,"Older ranches start with worn tools");
        // A ranch from the smaller map: every plot it had stays as it was, and only new ground is added.
        var full=RanchState.Start(); var small=RanchState.Start(); small.version=7; small.plots.RemoveAll(t=>!RanchLand.Home(t.x,t.z)); small.Raze(-20,-30,9,4); small.At(-19,-29).tilled=true;
        var had=new Dictionary<(int,int),(Obstacle,bool)>(); foreach(var t in small.plots) had[(t.x,t.z)]=(t.obstacle,t.tilled);
        var stone=small.plots.Find(t=>t.obstacle==Obstacle.Outcrop); if(stone!=null) had[(stone.x,stone.z)]=(stone.obstacle,false);
        small.GrantHorse(0,"Copper"); small.horse.x=300-22; small.horse.z=24-3; small.drops.Clear();
        foreach(var (x,z) in new[]{(5f,-20f),(300-41.6f,24+6.5f),(118f,72f),(200f,2f),(-50f,-60f),(300+76f,24+9f)}) small.drops.Add(new Loose{area=Place.Ranch,x=x,z=z,stack=new Stack(Tool.Wood,1)});
        small.Resettle(); int fresh=0,changed=0; foreach(var t in small.plots) if(!had.TryGetValue((t.x,t.z),out var was)) fresh++; else if(was!=(t.obstacle,t.tilled)) changed++;
        Check(small.version==8 && small.plots.Count==full.plots.Count && fresh>had.Count && changed==0,"The wild land joins an older ranch, "+had.Count+" plots kept and "+fresh+" added, "+changed+" changed");
        Check(Country.Town(small.horse.x,small.horse.z) && small.ValidHorse() && small.drops.TrueForAll(d=>Country.Inside(d.x,d.z) && !Country.Blocked(d.x,d.z)),"A horse and things left lying about come along");
        Check(small.drops[0].x==5 && small.drops[0].z==-20 && Country.Town(small.drops[1].x,small.drops[1].z) && Country.SiteAt(small.drops[2].x,small.drops[2].z)==Country.Mission && Country.Town(small.drops[5].x,small.drops[5].z),"Each to the same place it was left");
        float rideX=small.horse.x; small.Resettle(); Check(small.horse.x==rideX,"Only once");
        // On foot, with no tools at all, there is a way to every part of the ranch.
        var walked=new HashSet<(int,int)>{(0,-10)}; var ahead=new Queue<(int x,int z)>(); ahead.Enqueue((0,-10));
        while(ahead.Count>0) { var (x,z)=ahead.Dequeue(); foreach(var (a,b) in new[]{(1,0),(-1,0),(0,1),(0,-1)}) { int u=x+a,v=z+b; if(Math.Abs(u)>RanchLand.Edge || v<RanchLand.South || v>7 || walked.Contains((u,v))) continue; var t=full.At(u,v); if(t!=null && (Growth.Of(t.obstacle).solid || full.Giant(t)!=null) || t==null && RanchLand.Shore(u,v)<1.6f) continue; walked.Add((u,v)); ahead.Enqueue((u,v)); } }
        int open=0,shut=0; foreach(var t in full.plots) if(!Growth.Of(t.obstacle).solid && full.Giant(t)==null) { if(walked.Contains((t.x,t.z))) open++; else shut++; }
        Check(shut*15<open,"Game trails reach nearly everything, "+shut+" of "+open+" cut off");
        string shader=System.IO.File.ReadAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"../Assets/Resources/Country.hlsl"));
        Check(shader.Contains("RANCH_EDGE "+RanchLand.Edge+".0") && shader.Contains("RANCH_SOUTH "+-RanchLand.South+".0") && shader.Contains("10.5-130*smoothstep(96,360,x)+6*sin(x*.037)*smoothstep(66,120,x)"),"The shaders agree on the ranch and the creek");
        // The country: one map, level where it must be, with a clear way to everything on it.
        var clock=System.Diagnostics.Stopwatch.StartNew();
        Country.Prepare();
        Console.WriteLine("Country worked out in "+clock.ElapsedMilliseconds+" ms");
        bool flat=true;
        for(int x=-RanchLand.Edge-2;x<=RanchLand.Edge+2;x++) for(int z=RanchLand.South-1;z<=7;z++) flat&=Country.Ground(x,z)==0;
        for(int x=(int)Town.West+2;x<=Town.East-2;x++) for(int z=(int)Town.South+2;z<=Town.North-2;z++) flat&=Country.Lie(Country.TownX+x,Country.TownZ+z)==0;
        Check(flat,"Ranch and town are level");
        Check(Country.TownX-RanchLand.Edge>450,"Town is a ride away");
        for(float x=RanchLand.Edge+3;x<Country.TownX+80;x+=.5f)
        {
            float z=Country.Road(x);
            if(Country.Blocked(x,z) || Country.Blocked(x,z+.7f) || Country.Blocked(x,z-.7f)) Check(false,"Road blocked at "+x+", "+z);
            if(Math.Abs(Country.Ground(x+.5f,Country.Road(x+.5f))-Country.Ground(x,z))>.34f) Check(false,"Road too steep at "+x);
        }
        Check(true,"Road is open and even");
        foreach(var t in Country.Trails)
            for(int i=0;i+3<t.Length;i+=2)
                for(float k=0;k<=1;k+=.02f)
                {
                    float x=t[i]+(t[i+2]-t[i])*k,z=t[i+1]+(t[i+3]-t[i+1])*k;
                    if(Country.Blocked(x,z)) Check(false,"Trail blocked at "+x+", "+z);
                }
        Check(true,"Trails are open");
        foreach(var room in Country.Reserved) { bool free=Country.Inside(room.x,room.z) && Country.RanchDistance(room.x,room.z)>room.r && Country.TownDistance(room.x,room.z)>room.r; foreach(var b in Country.Buttes) free&=(b.x-room.x)*(b.x-room.x)+(b.z-room.z)*(b.z-room.z)>(room.r*.8f+b.r)*(room.r*.8f+b.r); for(float a=0;a<6.3f;a+=.3f) free&=Country.CreekDistance(room.x+room.r*.7f*(float)Math.Cos(a),room.z+room.r*.7f*(float)Math.Sin(a))>4; if(!free) Check(false,"Room for a new place at "+room.x+", "+room.z); }
        Check(true,Country.Reserved.Length+" stretches kept open for new places, "+Country.Buttes.Length+" rock towers");
        var spots=new System.Collections.Generic.HashSet<int>();
        for(int i=0;i<Country.Sites.Length;i++)
        {
            var stop=Country.Sites[i]; var spot=Landmarks.Spot(i);
            Check(Country.Inside(stop.x,stop.z) && !Country.Blocked(stop.x+spot.x,stop.z+spot.z),"A place to stand at "+stop.name);
            Check(Country.SiteAt(stop.x,stop.z)==i && spots.Add(i),"Its own ground at "+stop.name);
            Check(Sound(Landmarks.Build(i)) && Landmarks.Build(i).points.Count>300,"Model of "+stop.name);
            foreach(var b in Country.Buttes)
                if((b.x-stop.x)*(b.x-stop.x)+(b.z-stop.z)*(b.z-stop.z)<(b.r*1.2f+stop.clear*.8f)*(b.r*1.2f+stop.clear*.8f)) Check(i==Country.Mine,"Rock tower on "+stop.name+" "+b.x);
        }
        foreach(var b in Country.Buttes)
        {
            if(Country.RoadDistance(b.x,b.z)<b.r*1.2f+2 || Country.CreekDistance(b.x,b.z)<b.r*1.2f+2 || Country.TrailDistance(b.x,b.z)<b.r*1.2f+1 || Country.TownDistance(b.x,b.z)<b.r)
                Check(false,"Rock tower in the way at "+b.x+", "+b.z);
        }
        Check(Country.Blocked(Country.MaxX+1,0) && Country.Blocked(RanchLand.Fence,-10) && Country.Blocked(RanchLand.Fence,-50) && !Country.Blocked(RanchLand.Fence,0) && !Country.Blocked(0,RanchLand.Gate) && Country.Blocked(12,RanchLand.Gate) && Country.Blocked(-RanchLand.Fence,0),"Fences and gates");
        Check(Country.Ground(Country.Sites[Country.Bridge].x,Country.Sites[Country.Bridge].z)>.3f && Country.Ground(10,10.5f)<-.5f,"Bridge deck and creek bed");
        Check(Sound(Country.Water()) && Sound(Landmarks.Prospector()) && Sound(Beasts.Pronghorn(true)),"Water and wildlife");
        clock.Restart();
        // Each tile is let go as soon as it has been looked at. All of them together would not fit in memory.
        long corners=0; int most=0; var wrong=new System.Collections.Concurrent.ConcurrentBag<int>(); var gate=new object();
        System.Threading.Tasks.Parallel.For(0,Country.ChunksWide*Country.ChunksDeep,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=Math.Max(2,Math.Min(10,Environment.ProcessorCount/3))},k =>
        {
            var tile=Country.Tile(k%Country.ChunksWide,k/Country.ChunksWide); int size=tile.points.Count; if(!Sound(tile)) wrong.Add(k);
            // Only a tile that lies wholly on the ranch may be empty.
            float x=Country.West+(k%Country.ChunksWide+.5f)*40,z=Country.South+(k/Country.ChunksWide+.5f)*40;
            if(size<100 && !(Country.Ranch(x-19,z-19) && Country.Ranch(x+19,z+19))) wrong.Add(k);
            lock(gate) { corners+=size; most=Math.Max(most,size); }
        });
        Console.WriteLine("Land: "+corners/1000+"k corners, largest "+most/1000+"k, "+clock.ElapsedMilliseconds+" ms");
        Check(wrong.Count==0,"All "+Country.ChunksWide*Country.ChunksDeep+" tiles of the country, "+string.Join(", ",wrong));
        var rider=RanchState.Start();
        rider.GrantHorse(1,"Dusty"); rider.horse.area=Place.Town; rider.horse.x=6; rider.horse.z=-2;
        rider.drops.Add(new Loose{area=Place.Town,x=3,z=1,stack=new Stack(Tool.Wood,2)});
        rider.version=7; rider.Resettle();
        Check(rider.ValidHorse() && rider.horse.area==Place.Ranch && Country.Town(rider.horse.x,rider.horse.z) && Country.Town(rider.drops[0].x,rider.drops[0].z) && rider.drops[0].area==Place.Ranch,"Older saves join the one map");
        int money=rider.cash;
        Check(rider.Discover(Country.Mine) && !rider.Discover(Country.Mine) && rider.FoundCount==1,"Discover a place once");
        Check(rider.Search(Country.Mine)!="" && rider.Count(Tool.Nugget)==3 && rider.Search(Country.Mine)=="" && rider.Count(Tool.Nugget)==3,"Search a place once");
        Check(rider.Search(Country.Coach)!="" && rider.cash==money+55 && !rider.Unsearched(Country.Bridge),"Strongbox");
        Check(rider.Ship()==0 && RanchState.Price(Tool.Nugget)>0,"Gold sells at the store only");
        rider.Pan(); Check(rider.panned==rider.day && rider.minutes==390 && rider.Pan().Contains("tomorrow"),"Pan once a day");
        rider.energy=20; rider.limit=60; rider.health=3; Check(rider.Soak() && !rider.Soak() && rider.energy==100 && rider.health==10,"Soak once a day");
        var green=RanchState.Start(); green.Milestones(); Check(green.goals==0,"A new ranch has no goals ticked");
        green.At(2,-4).plant=Plant.Corn; green.Milestones(); Check(green.Goal(1) && !green.Goal(0),"Planting ticks one goal");
        green.At(2,-4).ClearPlant(); green.Dawn(false); green.Milestones(); Check(green.Goal(1) && green.Goal(3) && !green.Goal(8),"Goals stay ticked");
    }
}
