using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    // Everybody on Main Street who doesn't live there: cowhands in for the day, families buying flour, drovers, miners and travelers.
    // They go round and round the town from breakfast until dark, and then find a room or a campfire. Like the townsfolk,
    // where they are follows from the clock.
    public static class Passersby
    {
        // Where they stop, apart from anywhere the townsfolk use: x, z, the way they face, and what they do there.
        public const int First=300;
        public static readonly (float x,float z,int heading,Act act,string where)[] Places={
            // Out in the street, in passing.
            (-68,3.9f,90,Act.Chat,"the jail"),(-45,4.9f,90,Act.Chat,"the bank"),(-31.5f,-4.9f,90,Act.Chat,"the Gazette"),(-17,5,90,Act.Chat,"the barber's"),(-3,-4.9f,90,Act.Chat,"the kitchen"),(5,5.2f,90,Act.Chat,"the saloon"),
            (14.2f,-5.2f,90,Act.Chat,"the crossroads"),(24,5,90,Act.Chat,"the hotel"),(33.5f,-5,90,Act.Chat,"the livery stable"),(47.6f,5,90,Act.Chat,"the forge"),(59.5f,-5,90,Act.Chat,"the feed store"),(74,5.4f,90,Act.Chat,"the market"),
            // At the shop windows and under the awnings.
            (-54.2f,8.7f,0,Act.Stand,"the bank"),(-32.4f,8.7f,0,Act.Stand,"the general store"),(-22.7f,8.7f,0,Act.Stand,"the barber shop"),(-1.9f,8.7f,0,Act.Stand,"the saloon"),(24.9f,8.7f,0,Act.Stand,"the hotel"),(42.3f,8.7f,0,Act.Stand,"the carpenter's"),
            (-61.4f,-8.7f,180,Act.Stand,"the land office"),(-50.4f,-8.7f,180,Act.Stand,"the doctor's"),(-37.2f,-8.7f,180,Act.Stand,"the Gazette"),(-17.9f,-8.7f,180,Act.Stand,"the undertaker's"),(53.8f,-8.7f,180,Act.Stand,"the tailor's"),(67.4f,-8.6f,0,Act.Stand,"the feed store"),
            // The well, the corral, the depot and the lane up to the church.
            (9.5f,-13.9f,180,Act.Stand,"the well"),(33.2f,-10.3f,180,Act.Stand,"the corral"),(88.4f,11,90,Act.Stand,"the depot"),(12.1f,30,180,Act.Chat,"the church lane"),(7,18,90,Act.Chat,"Cross Street"),(12.2f,-28,270,Act.Chat,"Cross Street"),
            // Market stalls, and the camp on the edge of town.
            (70.1f,8.5f,0,Act.Stand,"the market"),(77.4f,8.6f,0,Act.Stand,"the market"),(71.9f,11.4f,200,Act.Work,"the market"),(79.2f,11.5f,200,Act.Work,"the market"),(78.2f,-12.6f,60,Act.Chat,"the wagon camp"),(81.6f,-11.2f,230,Act.Chat,"the wagon camp"),
            (-10.2f,5.2f,0,Act.Stand,"the saloon"),(56.2f,5.2f,0,Act.Stand,"the forge"),(-58,-4.9f,90,Act.Chat,"the land office"),(84,2.2f,90,Act.Chat,"the crossing")};

        // Nobody here has a house, so home is the hotel's number, and nobody asks for the bed.
        static Townsfolk.Person Who(string job,string body,Townsfolk.Hat hat,int brim,int tint,int with,int from,int stay,string round,params string[] lines)
        {
            var p=new Townsfolk.Person{name=job,job="Passing through",home=-9,hat=hat,brim=brim,lines=lines,body=body,tint=tint,with=with}; int who=Array.FindIndex(Townsfolk.All,a=>a.name==body); var like=Townsfolk.All[who];
            p.dress=like.dress; p.child=like.child; p.skin=like.skin; p.hair=like.hair; p.coat=like.coat; p.shirt=like.shirt; p.pants=like.pants;
            // Round and round, with time to walk between, and a drink or a meal at the end of it.
            var stops=Array.ConvertAll(round.Split(' '),s=>s[0]>='a'?-Town.Index(s=="saloon"?Kind.Saloon:s=="cafe"?Kind.Cafe:Kind.Hotel)-1:int.Parse(s)); var plan=new List<(int,int,Act)>{(0,Townsfolk.Away,Act.Stand)}; float clock=from; int until=p.child?1140:1290; V at=default; bool out_=false;
            for(int i=0;clock<until;i++)
            {
                int s=stops[i%stops.Length],stop=s<0?-s-1:First+s; var next=Townsfolk.Spot(stop);
                plan.Add(((int)clock,stop,s>=0?Places[s].act:stop==Town.Index(Kind.Saloon)?Act.Drink:stop==Town.Index(Kind.Cafe)?Act.Eat:Act.Read));
                float walk=out_?(next-at).Length()*1.35f/Townsfolk.Pace:0; clock+=walk+stay*(.7f+.6f*(i*7%5)/4f); at=next; out_=true;
            }
            // In off the street before they are gone for the night.
            plan.Add(((int)clock,Town.Index(Kind.Hotel),Act.Stand)); plan.Add((Math.Min(1439,(int)clock+90),Townsfolk.Away,Act.Stand)); p.plan=p.sunday=plan.ToArray(); return p;
        }
        public static readonly Townsfolk.Person[] Visitors={
            Who("Cowhand","Wes Tully",Townsfolk.Hat.Rancher,0x4a3528,0xd8c2a6,-1,405,13,"0 12 3 5 saloon 7 2","The boss gave us till sundown and two dollars.","We brought three hundred head up from the Pecos. Lost one hat.","Anybody hiring? We finish Friday.","I've seen the whole street twice. I may go round again.","Whoa! I'm only looking in windows."),
            Who("Cowhand","Cal Jessup",Townsfolk.Hat.Rancher,0x8d6b47,0xbfc8d8,0,405,13,"0","He owes me a beer and he knows it.","First town I've seen in six weeks. It's loud.","That mare at the rail is the best-looking thing in this county.","I can't feel my feet. Good day, though.","Easy! We're leaving, we're leaving."),
            Who("Drover","Pete Hanlon",Townsfolk.Hat.Rancher,0x2e2622,0xa9967c,-1,430,17,"1 13 4 24 cafe 9 16","Forty years of looking at the back end of a cow.","Keep off the lookout hill at night. I heard riders up there.","A dry camp and a dead horse, that's what's south of here.","My bones say rain. My bones have been wrong before.","Son, I've been shot at by better."),
            Who("Drover","Li Jun",Townsfolk.Hat.Rancher,0x6b4d34,0xc9a98a,2,430,17,"1","He tells that story at every town.","There's men camped out east of the tracks who don't want company.","The grass is better north of the river.","One more stop, he says. That was four stops ago.","Put that away before somebody gets hurt."),
            Who("Homesteader","Otis Grady",Townsfolk.Hat.Flat,0x3e332c,0xb7a98c,-1,420,18,"34 30 10 23 cafe 6 31","A hundred and sixty acres. It looked bigger on paper.","We need nails, flour and a cow. In that order, she says.","Is the soil really that red all the way down?","We'll sleep in the wagon again tonight.","Please. My wife is right here."),
            Who("Homesteader","Clara Pruitt",Townsfolk.Hat.Bonnet,0xd9cba8,0xd8b99a,4,420,18,"34","Nails, flour, a cow, and a window. I want one window.","We came eleven hundred miles in that wagon.","Is there a school? They said there was a school.","The stars are the same as back home. That helps.","Put it down! What's the matter with you?"),
            Who("Traveler","Percival Lane",Townsfolk.Hat.Bowler,0x3a3432,0x9fb0a8,-1,455,15,"26 7 16 15 cafe 1 17","They told me it would be picturesque. It's certainly dusty.","I write for a paper in Boston. Say something rugged.","Is it true about the lights over the old mission?","I shall dine out on this town for years.","Good heavens. This will make the front page."),
            Who("Traveler","Adeline Frost",Townsfolk.Hat.Bonnet,0x6a4a3a,0xe0c9a0,6,455,15,"26","My brother thinks he's seen a bandit. It was a dentist.","I like it here. Nobody asks where I'm going.","There's an arch of red rock past the river. I've drawn it twice.","Such a lot of sky.","I don't care for that at all."),
            Who("Miner","Tobias Reed",Townsfolk.Hat.Flat,0x54402e,0xa8957a,-1,415,14,"8 11 5 saloon 29 22","The Lucky Strike's played out. Anybody tells you different is selling shares.","There's still silver in that hill. The timbers are the trouble.","Forty feet down you can hear the mountain think.","I've spent it. All of it. It was a good afternoon.","I've had worse things fall on me."),
            Who("Miner","Fitch Malloy",Townsfolk.Hat.Flat,0x6d5a42,0x9a8f84,8,415,14,"8","Cough's only the dust. It's always only the dust.","Take a lamp if you go in there. Take two.","We left a good pick behind. I'm not going back for it.","Another round, and then another round.","Don't! I owe too many people."),
            Who("Ranch wife","Josephine Bell",Townsfolk.Hat.Bonnet,0xcdbb95,0xc9b0c0,-1,440,16,"20 2 14 hotel 13 28","The price of calico is robbery, and I'll tell them so.","We're the next spread but two. You should come by.","Coyotes had our rooster. I wish them joy of him.","I'll be late, and supper will be beans.","Young man, your mother would weep."),
            Who("Ranch wife","Grace Holloway",Townsfolk.Hat.Straw,0xd9bb7a,0xa9c0b0,10,440,16,"20","She's been arguing about calico since we hitched up.","Is that your place by the river? It's looking better.","My sister's boy went for a deputy. Nobody's told his mother.","We'd best start back before the light goes.","You'd better be joking."),
            Who("Market seller","Hattie Tully",Townsfolk.Hat.Straw,0xc9a86a,0xc0a88a,-1,400,160,"32 32 30","Onions, squash, bread from this morning. Look all you like.","The apples came by train. Don't tell anyone.","You grow it, I can sell it.","Nearly packed up. Take a loaf.","Take the apples, then! Goodness."),
            Who("Trapper","Silas Crane",Townsfolk.Hat.Rancher,0x3b2c20,0xa08a6c,-1,425,24,"33 23 18 33 saloon 27 33","Pelts and furs. That one bit me first.","The deer have moved up by the mission.","Fish are biting in the pool below the falls of an evening.","I don't sleep under roofs. Roofs fall.","I've stared down bears."),
            Who("Surveyor","Cyrus Webb",Townsfolk.Hat.Straw,0xbfa46e,0xc4b48e,-1,435,12,"38 19 3 25 cafe 10 39 6","This street isn't straight. I've checked. Nobody cares.","The railroad wants a second line. North, I'd say.","I marked a spring on the map and came back to find a goat in it.","Nineteen miles today, and every one measured.","My instruments are worth more than I am!"),
            Who("Cattle buyer","Horace Whitcomb",Townsfolk.Hat.Rancher,0xd9cba8,0xc7b18e,-1,470,15,"7 25 0 saloon 5 36 26","Fourteen dollars a head. Fifteen if I like your face.","Kansas City wants beef, and I want a cigar.","Whose herd is that down by the river?","The train's late. Money doesn't like late.","Name your price, friend. Everybody has one."),
            Who("Ranch boy","Sam Pruitt",Townsfolk.Hat.Flat,0x7a5a3c,0xa8b898,-1,480,9,"28 24 15 37 30 4","I can hit a can at twenty steps. With a rock.","Ma said stay by the wagon. This is by the wagon.","There's a fellow in there playing piano with his elbows!","I'm allowed out till the lamps are lit.","Wow! Do it again!"),
            Who("Ranch girl","Nell Boone",Townsfolk.Hat.Straw,0xd9bb7a,0xe0b8a0,16,480,9,"28","He can't hit anything.","I'm going to drive the stage when I'm grown.","I gave the gray horse half my apple.","It's not even dark yet.","I'm telling!"),
            Who("Gambler","Reverend Dunn",Townsfolk.Hat.Flat,0x241f22,0xb8a0a0,-1,600,20,"15 saloon 36 7 saloon 21","Cards are honest. It's people who need shuffling.","Somebody robbed the Silver Flats stage, and the strongbox was never found.","I don't bet on horses. Horses don't know there's a race.","My luck comes in after dark.","I'd call, but I've seen your hand shake.")};
        public static readonly Townsfolk.Person[] Everyone=Join();
        static Townsfolk.Person[] Join() { var all=new List<Townsfolk.Person>(Townsfolk.All); int first=all.Count; foreach(var p in Visitors) { if(p.with>=0) { p.plan=p.sunday=Visitors[p.with].plan; p.with+=first; } all.Add(p); } return all.ToArray(); }
        // Whose body somebody has. Theirs, for the people who live here.
        public static int Body(int who) => who<Townsfolk.All.Length?who:Array.FindIndex(Townsfolk.All,a=>a.name==Everyone[who].body);
        static readonly Look[] hats=new Look[32];
        public static Look Look(int who)
        {
            if(who<Townsfolk.All.Length) return Townsfolk.Looks[who]; var p=Everyone[who]; ref var k=ref hats[who-Townsfolk.All.Length];
            return k??=new Look{grain=1.2f,skin=p.skin,hair=p.hair,shirt=p.shirt,coat=p.coat,pants=p.pants,hat=p.hat,brim=p.brim,woman=p.dress,child=p.child,wear=p.dress?Wear.Dress:Wear.Vest};
        }
    }
}
