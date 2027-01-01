using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static DryCreek.Model;
using V = System.Numerics.Vector3;

namespace DryCreek
{
    public enum Act { Stand,Sit,Work,Sweep,Hammer,Saw,Eat,Drink,Read,Sleep,Piano,Tend,Play,Preach,Lie,Chat }

    // Who lives in Dry Creek, what they look like, and where they are at any minute of the day.
    // Everything follows from the clock, so people are always in the right place however you got there.
    public static class Townsfolk
    {
        public enum Hat { None,Rancher,Flat,Bowler,Tall,Straw,Bonnet,Cap,Star }
        public sealed class Person
        {
            public string name,job; public int home,skin,hair,coat,shirt,pants,brim; public Hat hat; public bool dress,beard,apron,child,church,dog;
            // For people passing through: whose body they have, the dye in their clothes, and who they walk beside.
            public string body; public int tint=0xffffff,with=-1;
            public string[] lines; public (int at,int stop,Act act)[] plan,sunday;
        }

        // Outdoor spots, in town coordinates, with the way a person there faces.
        public const int Outside=100,Away=-1;
        public static readonly (string name,float x,float z,int heading,string where)[] Spots={
            ("well",11.1f,-16,270,"the well"),("well2",7.9f,-16,90,"the well"),("storebench",-37.5f,8.95f,180,"the store porch"),("jailbench",-63.8f,8.95f,180,"the jail porch"),("spur",-8.3f,8.6f,180,"the saloon porch"),("spurbench",-10.7f,8.95f,180,"the saloon porch"),
            ("west",-54,.1f,90,"the west end"),("mid",-14,.1f,90,"Main Street"),("east",55,.1f,270,"the east end"),("corral",35.8f,-10.4f,180,"the corral"),("stable",20.6f,-9.4f,180,"the livery stable"),("anvil",57.6f,10.7f,30,"the forge"),
            ("bench",37.4f,8.35f,0,"the carpenter's bench"),("platform",92.3f,12.4f,90,"the depot"),("platform2",92.8f,18.6f,90,"the depot"),("platform3",92.8f,23.8f,90,"the depot"),("yard",25.2f,38.4f,120,"the schoolyard"),("yard2",29.4f,38.9f,240,"the schoolyard"),("swing",33,42.4f,180,"the swing"),
            ("hotelbench",26.9f,8.95f,180,"the hotel porch"),("hotelbench2",19.2f,8.95f,180,"the hotel porch"),("cafedoor",-8.2f,-8.6f,0,"the kitchen door"),("gazette",-32.2f,-8.6f,0,"the Gazette"),("cafebench",-3.4f,-8.95f,0,"the kitchen porch"),("track",94.4f,-9.6f,90,"the track"),("track2",94.4f,1.2f,90,"the crossing"),
            ("feeddock",65.3f,-8.5f,0,"the feed store"),("churchyard",15,39.4f,250,"the churchyard"),("barberpole",-18.8f,8.5f,180,"the barber shop"),("docbench",-46.3f,-8.95f,0,"the doctor's porch"),("talk1",-26.6f,3.6f,90,"Main Street"),("talk2",-25.3f,3.6f,270,"Main Street"),("talk3",45.4f,-4,90,"Main Street"),("talk4",46.7f,-4,270,"Main Street"),
            ("coach",94,22,90,"the train"),("coach2",94,13.5f,90,"the train"),("coach3",94,33,90,"the train"),("coach4",94,37.4f,90,"the train"),("tank",98.7f,32.6f,60,"the water tank"),("coop",-8.9f,41.4f,0,"the hen house"),("notice",-69.6f,8.7f,0,"the notice board")};
        static readonly Dictionary<string,int> places=new(){
            ["jail"]=0,["bank"]=1,["store"]=2,["barber"]=3,["saloon"]=4,["hotel"]=5,["carpenter"]=6,["smithy"]=7,["land"]=8,["doctor"]=9,["paper"]=10,["undertaker"]=11,["cafe"]=12,["tailor"]=14,["feed"]=15,["church"]=16,["school"]=17,["depot"]=18};

        static (int,int,Act)[] Plan(string text,int home)
        {
            var list=new List<(int,int,Act)>();
            foreach(var part in text.Split(','))
            {
                var w=part.Trim().Split(' '); var t=w[0].Split(':'); int at=int.Parse(t[0])*60+(t.Length>1?int.Parse(t[1]):0);
                int stop=w[1]=="home"?home:w[1]=="garden"?200+home:w[1]=="away"?Away:places.TryGetValue(w[1],out int lot)?lot:Outside+Array.FindIndex(Spots,s=>s.name==w[1]);
                if(stop==Outside-1) throw new Exception("No such place: "+w[1]);
                list.Add((at,stop,(Act)Enum.Parse(typeof(Act),w[2],true)));
            }
            return list.ToArray();
        }

        static Person Make(string name,string job,int home,Hat hat,int brim,int coat,int shirt,int pants,int skin,int hair,string extra,string plan,params string[] lines)
        {
            var p=new Person{name=name,job=job,home=home,hat=hat,brim=brim,coat=coat,shirt=shirt,pants=pants,skin=skin,hair=hair,lines=lines,
                dress=extra.Contains("dress"),beard=extra.Contains("beard"),apron=extra.Contains("apron"),child=extra.Contains("child"),church=extra.Contains("church"),dog=extra.Contains("dog")};
            p.plan=Plan(plan,home); p.sunday=p.plan;
            if(p.church)
            {
                // Sunday service, and then on with the day.
                const int from=495,to=640; var resume=p.plan[0]; foreach(var e in p.plan) if(e.at<=to) resume=e;
                var day=new List<(int at,int stop,Act act)>(); foreach(var e in p.plan) if(e.at<from-20) day.Add(e);
                day.Add((from,places["church"],name.StartsWith("Reverend")?Act.Preach:Act.Sit)); day.Add((to,resume.stop,resume.act)); foreach(var e in p.plan) if(e.at>to) day.Add(e);
                p.sunday=day.ToArray();
            }
            return p;
        }

        const int Fair=0xdf9d72,Tan=0xc98253,Brown=0x9a5d3c,Deep=0x6d4230,Light=0xe8b18c, Black=0x2a2026,Chestnut=0x5a3524,Red=0x9a4a26,Blond=0xc99a55,Silver=0xb9b2aa,White=0xdedad2;

        // Lines are: two for any time, one for work, one for the evening, one when you have a gun out.
        // The order is used by old conversations and pictures. Append new people at the end.
        public static readonly Person[] All={
            Make("Ada Finch","Cook",22,Hat.None,0,0x973644,0xe9e0cc,0x973644,Fair,Red,"dress apron church","5 home eat,5:20 cafe work,10:30 cafedoor sweep,11:10 cafe work,14:30 well stand,15:10 cafe work,20:30 home eat,21:20 home read,22 home sleep",
                "So you took on that old ranch by the river.","Fence your field, or the coyotes will eat it.","Beans, biscuits and coffee. Same as yesterday, and just as good.","My feet have been telling me it's bedtime since noon.","There's no call for that here!"),
            Make("Wes Tully","Livery hand",30,Hat.Rancher,0xc79a5a,0x476858,0x476858,0x3a4460,Tan,Chestnut,"","5:30 home eat,6:10 stable sweep,9 corral stand,11:50 cafe eat,12:50 corral work,16 stable sweep,18 home eat,19 saloon drink,21:30 home sleep",
                "A coyote pelt fetches $35 at the store.","Old Gus pans the creek south of the road. He knows every trail.","Talk soft to a horse and it'll carry you home blind.","One drink. Then the horses still want their breakfast.","Easy now, friend."),
            Make("Silas Crane","Undertaker",23,Hat.Tall,0x2a2228,0x2e384d,0xd9d2c4,0x2a2a34,Light,Black,"","6:30 home eat,7:30 undertaker work,12 cafe eat,13 undertaker work,17:20 churchyard stand,18:20 home eat,19:20 spurbench sit,21 home read,22:30 home sleep",
                "Undertaking is steady work out here.","You look healthy. A pity.","Pine or walnut? No hurry. Think it over.","Quiet evening. I do like a quiet evening.","By all means. I charge by the foot."),
            Make("Tobias Reed","Builder",20,Hat.Rancher,0x8a5a3a,0x734133,0x734133,0x5a4a3c,Brown,Black,"church","5:40 home eat,6:40 bench saw,11:40 cafe eat,12:40 bench saw,17:30 talk4 stand,18:20 home eat,19:20 saloon drink,21:20 home sleep",
                "My sister Ruth runs the forge. She'll put a better edge on a tired tool.","Old stumps want iron. The giants out your way want steel.","Measure twice. Lumber comes in by rail and it isn't cheap.","Hear those coyotes last night? I did.","I've made better than that. Put it away."),
            Make("Amos Pruitt","Storekeeper",19,Hat.None,0,0x486786,0xe9e0cc,0x4a3a34,Fair,Silver,"beard apron church","5 home eat,5:30 store work,20:10 home eat,21 home read,21:50 home sleep",
                "I buy most anything you can grow.","Train brings my seed in. It's fresh as it gets.","If I haven't got it, you likely don't need it.","Twenty hours on my feet, it feels like.","Not in here! Not near the glass!"),
            Make("Elias Boone","Carpenter",21,Hat.Flat,0x6d5a48,0x834026,0xd8c8a8,0x5a4a3c,Tan,Chestnut,"beard apron","5:40 home eat,7:30 carpenter work,18:10 home eat,19:10 saloon drink,20:40 home read,21:40 home sleep",
                "I'll have your well right in a night.","My Nell reads better than I do. Miss Holloway's doing.","Good joint wants no nails. Your barn wants plenty.","Sawdust in my beer again. I don't mind it.","Mind the lamp oil with that thing."),
            Make("Ruth Reed","Blacksmith",20,Hat.None,0,0x8c3f2f,0x8c3f2f,0x3f4250,Brown,Black,"apron","5:40 home eat,6:50 anvil hammer,7:40 smithy work,18:10 home eat,19 well2 stand,19:50 home read,21 home sleep",
                "Bring me iron and money. In that order.","Steel's all in the quench. Folks rush it.","Stand back unless you like sparks.","My arm says that's enough for today.","That barrel's fouled. Clean it before you wave it."),
            Make("Clara Pruitt","Storekeeper",19,Hat.Bonnet,0xdfe3d6,0x54708a,0x54708a,0x54708a,Light,Chestnut,"dress church","5:40 home eat,6:40 garden tend,9:30 store work,12 home eat,13:10 talk1 stand,14:20 store work,16:40 garden tend,18 home work,20:20 home eat,21:20 home sleep",
                "Sam's grown out of his boots again.","The Whitcombs ordered wallpaper. From Chicago!","Those tomatoes would be redder if the hens would leave them be.","Amos counts the till in his sleep, I swear it.","You put that down before my boy sees it."),
            Make("Josiah Harte","Sheriff",24,Hat.Star,0xd9c9a4,0x4a4038,0xb9b09a,0x33343f,Tan,Silver,"beard","6 home eat,7 jail work,9:30 west stand,10:30 mid stand,11:30 east stand,12:20 cafe eat,13:20 jailbench sit,15:20 jail work,16:50 east stand,18:10 mid stand,19 cafe eat,20 saloon stand,22 jail work,23 home sleep",
                "Keep your iron holstered in my town and we'll get along.","Had a fellow try the bank once. Once.","Quiet's what I like. I work hard for quiet.","I'll look in at the Spur before I turn in.","Holster it. I won't ask again."),
            Make("Ben Ortega","Deputy",25,Hat.Star,0x5a4636,0x7a5a3a,0xc9b48a,0x3a4460,Brown,Black,"","6:30 home eat,7:30 jailbench sit,9 jail work,12 home eat,13 west stand,14:20 talk3 stand,15:20 jail work,18 home eat,19 mid stand,21 jail work,23:30 home sleep",
                "Sheriff says I'll have my own badge someday. This one's borrowed.","Pop'll cut your hair for two bits. Tell him I sent you.","Nobody in the cells today. Just a cat.","Somebody's got to watch the street.","Whoa! Sheriff!"),
            Make("Lottie Vance","Saloon keeper",4,Hat.None,0,0x7a2f4a,0x7a2f4a,0x7a2f4a,Light,Red,"dress","9 saloon eat,10 spur sweep,11 saloon work,24 saloon sleep",
                "House rules. Pay first, and Fitch plays what he likes.","The upstairs rooms are full of my relations. Try the hotel.","Whiskey, beer, or sarsaparilla. No judgment.","Now it's getting lively. Pull up a chair.","Not in my place, sugar."),
            Make("Fitch Malloy","Piano player",4,Hat.Bowler,0x3a3030,0x5f4a3a,0xb84a3a,0x3a3a44,Fair,Black,"","10 saloon eat,11:30 spurbench sit,13 saloon piano,16 mid stand,17 saloon piano,23:30 saloon sleep",
                "I know forty songs. Thirty-one of them are the same song.","That piano came by wagon. Lost two keys at the ford.","Any requests? I'll be playing something else.","Listen for me after dark. You'll hear it from the well.","Don't shoot the piano player!"),
            Make("Doc Marlow","Doctor",28,Hat.None,0,0x3f5a5c,0xe6ddc8,0x3f5a5c,Fair,Silver,"dress church","6 home eat,7:20 doctor work,12:10 home eat,13 doctor work,16:30 docbench read,17:30 doctor work,18:40 home eat,19:40 home read,22 home sleep",
                "Snakebite? Sit down, stay calm, and don't let anybody cut it.","Boil your water and you'll outlive Silas's prices.","Half of doctoring is telling men to rest. They never do.","I'm off my feet at last. Try not to need me.","I just swept in there. Please don't make work."),
            Make("Horace Whitcomb","Banker",26,Hat.Tall,0x33302f,0x3a4048,0xe9e4d6,0x2f3038,Light,White,"beard church","7 home eat,8:30 bank work,12 hotel eat,13:10 bank work,16:10 hotelbench read,17:30 home eat,19 saloon drink,20:30 home read,22 home sleep",
                "Land by the river only goes up, my friend.","The railroad made this town. I merely held its coat.","A sound ranch is good business. Yours looks... promising.","One brandy. Purely medicinal.","The vault is on a clock! There's no use in it!"),
            Make("Josephine Bell","Hotel keeper",5,Hat.None,0,0x4f5f4a,0x4f5f4a,0x4f5f4a,Deep,Black,"dress church","5:30 hotel eat,6:20 hotel work,9:20 platform stand,10:40 hotel work,15 well stand,15:50 hotel work,20:30 hotel read,22 hotel sleep",
                "Clean sheets and no questions. That's the Grand.","Folks step off the 9:30 looking like they've walked from St. Louis.","Mr. Lane never tips. Remember that.","Every lamp in the house to put out yet.","I have guests asleep upstairs."),
            Make("Luis Ortega","Barber",25,Hat.None,0,0xe6e0d2,0xe6e0d2,0x4a4038,Brown,Silver,"apron","6:20 home eat,8 barber work,10:40 barberpole stand,11:20 barber work,12:30 home eat,13:30 barber work,17:40 storebench sit,18:30 home eat,19:30 saloon drink,21 home sleep",
                "Shave, haircut, or a tooth out. I do all three.","My boy Ben wears that badge like it's gold.","Hold still. I tell everybody that. Nobody does.","Dolores says be home by nine. So I'm home by nine.","Careful! I've got a razor and steady hands."),
            Make("Cyrus Webb","Newspaperman",27,Hat.Bowler,0x54483e,0x6a5a48,0xe6dfca,0x4a463f,Fair,Chestnut,"","6:40 home eat,7:40 paper work,9 platform2 stand,10:40 paper work,12:20 cafe eat,13:20 paper work,17 notice read,17:50 home eat,19 saloon drink,20:50 paper work,23 home sleep",
                "RANCHER STILL ALIVE. That's Thursday's headline, if you oblige me.","The Gazette prints the truth. And the train times.","Ink gets in everything. Look at these cuffs.","Off the record? There's no such thing.","Hold that pose! No? Pity."),
            Make("Reverend Dunn","Preacher",31,Hat.Flat,0x2a2a2e,0x2f2f36,0xe9e4d6,0x2f2f36,Fair,Silver,"church","6 home eat,7 church work,9:40 churchyard stand,11 church work,12:10 home eat,13:30 talk2 stand,14:20 church read,16:30 garden tend,18 home eat,18:50 churchyard stand,20 home read,21:40 home sleep",
                "Service is Sunday at nine. The roof leaks on sinners first.","Be kind to Silas. He's better company than his trade.","I'm short a sermon and long on hymns this week.","Fine sky tonight. Costs nothing to look.","That won't be needed here, child."),
            Make("Grace Holloway","Schoolteacher",33,Hat.Bonnet,0x8a5f4a,0x6a4f7a,0x6a4f7a,0x6a4f7a,Tan,Chestnut,"dress church","6 home eat,7:10 school work,12 yard2 read,13 school work,15:20 land stand,16:40 cafe drink,17:50 home eat,18:50 home read,21:40 home sleep",
                "Nell Boone is the best reader in the territory. Don't tell Sam.","We have nine books. I've read them all aloud. Twice.","Eight sharp. The bell doesn't wait and neither do I.","Forty slates to mark, and one good lamp.","There are children in this town."),
            Make("Walter Pike","Stationmaster",32,Hat.Cap,0x2c3550,0x2f3c5c,0xe6dfca,0x2c3550,Fair,White,"beard","6:20 home eat,7:20 depot work,9:10 platform stand,10:50 depot work,12:30 home eat,13:30 depot work,16:10 platform stand,17:50 depot work,19:10 home eat,20:10 tank stand,21 home sleep",
                "The morning train is due at 9:30 and the evening one at 4:30.","Stand back of the edge when she comes in.","Freight for you? Not today. Ask me tomorrow.","The night freight goes straight through. You'll hear her about ten.","Railroad property! Put it up!"),
            Make("Li Jun","Section foreman",29,Hat.Straw,0xc9a86a,0x3f5a6a,0x3f5a6a,0x34384a,Tan,Black,"","5:30 home eat,6:20 track hammer,9 track2 hammer,12 home eat,13 track hammer,15:40 tank work,17:20 home eat,18:30 cafebench sit,20 home read,21:10 home sleep",
                "I laid rail from Sacramento to here. Every tie of it.","Hear her sing? The rail hums before you see the smoke.","One loose spike can put a whole train in the creek.","Mei made dumplings. I'm not staying to talk.","A gun is no use to a railroad man. Put it down."),
            Make("Li Mei","Tailor",29,Hat.None,0,0x7c2f3a,0x7c2f3a,0x34384a,Light,Black,"dress","6 home eat,7:40 tailor work,12:10 home eat,13:10 tailor work,16 talk3 stand,16:50 tailor work,17:40 home eat,18:40 home work,21:20 home sleep",
                "Your coat has three holes in it. I can see them from here.","Canvas for work and wool for winter. Silk if you marry well.","Hold your arms out. No, further.","Good light's gone. My eyes are too.","You'll put another hole in that coat."),
            Make("Hattie Tully","Stable owner",30,Hat.Rancher,0x7a5236,0x8a6a42,0xc9b48a,0x5a4636,Fair,Silver,"","5:20 home eat,6 corral work,8:30 stable stand,12 home eat,13 stable work,15 corral stand,17:40 home eat,18:40 cafebench sit,20:10 home read,21:20 home sleep",
                "Every horse I sell is honest. Can't say it of every rider.","Brush him, feed him, water him. Then see to yourself.","The buckskin bites. The rest have manners.","Horses are down for the night. So am I, near enough.","You'll spook my stock!"),
            Make("Otis Grady","Land agent",5,Hat.Bowler,0x6a5a4a,0x7a6a4c,0xe6dfca,0x4a4438,Light,Blond,"","7 hotel eat,8:20 land work,12 cafe eat,13 land work,17:30 hotelbench2 read,18:40 hotel eat,19:40 saloon drink,22 hotel sleep",
                "That river parcel of yours? I'd have asked double.","Claims, deeds and surveys. Sign here. And here.","Half the maps of this county are wrong. I drew the other half.","I'm holding two pair. Don't tell a soul.","Trespass is a civil matter! Civil!"),
            Make("Sam Pruitt","Storekeeper's boy",19,Hat.Flat,0x8a6a4c,0x9a6a3c,0xc9d0c0,0x4a5a74,Light,Blond,"child church","6:30 home eat,7:40 school read,12 yard play,13 school read,15:30 swing play,16:30 west play,17:40 home eat,18:30 storebench sit,19:30 home read,20:20 home sleep",
                "I saw a snake as long as a wagon! Nearly.","Do you have a real horse? What's its name?","Miss Holloway says I fidget. I don't. I'm just quick.","I'm not tired. I'm NOT.","Is that real? Can I hold it?"),
            Make("Nell Boone","Carpenter's girl",21,Hat.None,0,0x4f7a72,0x4f7a72,0x4f7a72,Tan,Chestnut,"child dress","6:30 home eat,7:40 school read,12 yard2 play,13 school read,15:30 yard play,16:30 bench stand,17:40 home eat,18:40 home read,20:20 home sleep",
                "Pa's going to make me a desk. With a drawer that locks.","I counted the train cars. There were four, and the engine.","I've read all nine. I'm starting over.","One more chapter. Then bed.","Pa says never point one. Not ever."),
            Make("Pete Hanlon","Retired",34,Hat.Rancher,0x6a4a34,0x7a5a44,0xa9553c,0x5a5048,Fair,White,"beard","7 home eat,8:30 storebench sit,11:50 cafe eat,13 hotelbench2 sit,15 spurbench sit,17:30 cafe eat,18:40 saloon drink,21:30 home sleep",
                "There was nothing here but the well and me. The well was better company.","I struck silver once. Drank it by Tuesday.","I'm working right now. This is it.","They pour short at the Spur. I've measured.","Son, I've been shot by better."),
            Make("Cal Jessup","Freight hand",34,Hat.Rancher,0x9a7a52,0x6a7a5a,0xb9a47a,0x54483c,Deep,Black,"","5:30 home eat,6:30 feeddock work,9:35 platform3 work,10:40 feeddock work,12 cafe eat,13 feed work,16:35 platform3 work,17:40 cafe eat,18:50 saloon drink,21:40 home sleep",
                "Every sack in this town has been over my shoulder.","Need feed? Bring a wagon. Don't bring a buggy.","Train's got forty barrels on it and there's one of me.","I'm sitting down and I'm staying down.","I don't get paid enough for that."),
            Make("Rose Webb","Reporter",27,Hat.Flat,0x8a4a3c,0x3f6a70,0xe6dfca,0x3f6a70,Fair,Red,"dress church","6:40 home eat,7:50 gazette read,8:55 platform3 stand,10:40 paper work,13:20 talk4 stand,14:20 paper work,16:10 platform2 stand,17:30 home eat,19:10 talk1 stand,20:20 home read,22 home sleep",
                "Tell me about the ranch. Start with something nobody knows.","Father edits out all my good parts.","I ask everyone who gets off that train the same three things.","Somebody painted over the saloon sign once. I know who.","Oh, this is going on the front page."),
            Make("Dolores Ortega","Gardener",25,Hat.Straw,0xd9bb7a,0x9a4a3a,0x9a4a3a,0x5a4a6a,Brown,Black,"dress church","5:40 home eat,6:40 coop tend,8 garden tend,10:20 well2 stand,11:10 home work,12:40 home eat,14 church work,15:30 garden tend,17:20 home work,18:40 home eat,19:40 home read,21 home sleep",
                "My hens lay double when the train's late. I can't explain it.","Peppers like it hot and mean. So they like it here.","Plant beans by the full moon. Laugh if you want to.","Luis will be home by nine. He knows what's good for him.","You'll put my hens off laying!"),
            Make("Percival Lane","Traveling salesman",5,Hat.Bowler,0x4a3f3a,0x7a7458,0xe6dfca,0x5a5644,Light,Black,"","0 away stand,9:32 coach2 stand,9:50 hotel work,11 storebench read,12:20 hotel eat,13:30 mid stand,14:30 store work,15:40 cafe drink,16 platform2 stand,17:05 coach4 stand,17:29 away stand",
                "Lane's Liniment! Good for man, mule and squeaky hinge.","I leave on the evening train. I always leave on the evening train.","This town has no liniment. A tragedy, or an opening.","Rails don't wait, friend.","Perhaps a small free sample?"),
            Make("Adeline Frost","Traveler",5,Hat.Bonnet,0x4a4a6a,0x4a5a7a,0x4a5a7a,0x4a5a7a,Fair,Blond,"dress","0 away stand,9:33 coach stand,9:55 hotel read,11:30 hotelbench read,12:40 cafe eat,14 tailor stand,15:10 talk3 stand,16:15 platform3 read,17:05 coach3 stand,17:28 away stand",
                "Is it always this dusty? I mean that kindly.","I'm on my way west. I keep stopping to look at things.","The stationmaster says there's a red arch out past the river.","I should not like to miss my train.","I have read about this. In novels."),
            Make("Biscuit","Town dog",22,Hat.None,0,0x9a6a3c,0xe6d3ac,0x9a6a3c,0,0,"dog","5:30 cafedoor lie,8 mid stand,8:30 gazette lie,9:10 platform3 stand,10:30 corral lie,12 yard play,13:20 storebench lie,15:35 yard2 play,16:30 platform3 stand,17:30 cafedoor stand,19 spur lie,22 cafedoor lie",
                "Woof.","Biscuit leans on your leg.","Biscuit is very busy.","Biscuit yawns.","Biscuit sits down and looks at you.")
        };

        // ---- Getting about ----
        // Half-yard squares over the whole town. A route is worked out once and kept.
        const float Step=.5f; const int Wide=(int)((Town.East-Town.West+4)/Step),Long=(int)((Town.North-Town.South+4)/Step);
        static byte[] cost; static readonly object gate=new();
        static readonly Dictionary<(int,int),V[]> routes=new();
        static int Cell(float x,float z) => Math.Max(0,Math.Min(Long-1,(int)((z-Town.South+2)/Step)))*Wide+Math.Max(0,Math.Min(Wide-1,(int)((x-Town.West+2)/Step)));
        static V Middle(int c) => P(Town.West-2+(c%Wide+.5f)*Step,0,Town.South-2+(c/Wide+.5f)*Step);
        static bool Shut(float x,float z) => Country.Blocked(Country.TownX+x,Country.TownZ+z);
        static void Survey()
        {
            if(cost!=null) return;
            lock(gate)
            {
                if(cost!=null) return;
                var shut=new bool[Wide*Long];
                Parallel.For(0,Long,j => { for(int i=0;i<Wide;i++) { var p=Middle(j*Wide+i); shut[j*Wide+i]=Shut(p.X,p.Z) || Shut(p.X+.24f,p.Z) || Shut(p.X-.24f,p.Z) || Shut(p.X,p.Z+.24f) || Shut(p.X,p.Z-.24f); } });
                var c=new byte[Wide*Long];
                for(int k=0;k<c.Length;k++)
                {
                    if(shut[k]) continue; var p=Middle(k); int i=k%Wide,j=k/Wide; bool wall=false;
                    for(int a=-1;a<=1;a++) for(int b=-1;b<=1;b++) if(i+a>=0 && i+a<Wide && j+b>=0 && j+b<Long && shut[(j+b)*Wide+i+a]) wall=true;
                    // Streets and walks are best. Yards, walls and the track are not.
                    c[k]=(byte)(Math.Abs(p.X-Town.Rail)<1.9f?30:(Town.Street(p.X,p.Z)<.2f || Math.Abs(p.Z)<Town.Front && Math.Abs(p.Z)>Town.Front-Town.Walk-.1f?10:17)+(wall?9:0));
                }
                cost=c;
            }
        }
        public static V Spot(int stop)
        {
            if(stop>=Passersby.First) { var place=Passersby.Places[stop-Passersby.First]; return P(place.x,0,place.z); } if(stop>=200) { var g=Town.Lots[stop-200]; var a=g.At(g.w/2+1.3f,1.0f); return P(a.x,0,a.z); }
            if(stop>=Outside) return P(Spots[stop-Outside].x,0,Spots[stop-Outside].z);
            if(stop<0) return P(Town.Rail-1.7f,0,20); var s=Town.Lots[stop].Step; return P(s.x,0,s.z);
        }
        static int Heading(int stop) => stop>=Passersby.First?Passersby.Places[stop-Passersby.First].heading:stop>=200?(Town.Lots[stop-200].turn+90)%360:stop>=Outside?Spots[stop-Outside].heading:0;
        public static string Where(int stop) => stop<0?"the train":stop>=Passersby.First?Passersby.Places[stop-Passersby.First].where:stop>=200?"the garden":stop>=Outside?Spots[stop-Outside].where:Town.Lots[stop].Home?"home":Town.Lots[stop].kind switch { Kind.Sheriff=>"the jail",Kind.Store=>"the store",Kind.Cafe=>"the kitchen",Kind.Church=>"church",Kind.School=>"school",Kind.Saloon=>"the saloon",Kind.Gazette=>"the Gazette",_=>"the "+Town.Lots[stop].name.ToLowerInvariant() };

        static bool Straight(V a,V b)
        {
            int n=(int)((b-a).Length()/.25f)+1,most=Math.Max(cost[Cell(a.X,a.Z)],cost[Cell(b.X,b.Z)]);
            for(int i=1;i<n;i++) { V p=V.Lerp(a,b,i/(float)n); int c=cost[Cell(p.X,p.Z)]; if(c==0 || c>Math.Max(most,17)) return false; }
            return true;
        }
        // Null when there is no way through.
        public static V[] Route(int from,int to)
        {
            Survey();
            lock(routes) if(routes.TryGetValue((from,to),out var kept)) return kept;
            V a=Spot(from),b=Spot(to); int start=Cell(a.X,a.Z),end=Cell(b.X,b.Z);
            var far=new int[Wide*Long]; var back=new int[Wide*Long]; for(int i=0;i<far.Length;i++) far[i]=int.MaxValue;
            // Distances are small whole numbers, so a ring of buckets does for a queue.
            var ring=new List<int>[64]; for(int i=0;i<64;i++) ring[i]=new(); far[start]=0; back[start]=-1; ring[0].Add(start); int waiting=1;
            for(int d=0;waiting>0;d++)
            {
                var now=ring[d&63]; if(now.Count==0) continue; bool there=false;
                for(int q=0;q<now.Count;q++)
                {
                    int k=now[q]; waiting--; if(far[k]!=d) continue; if(k==end) { there=true; break; }
                    int i=k%Wide,j=k/Wide;
                    for(int u=-1;u<=1;u++) for(int v=-1;v<=1;v++)
                    {
                        if(u==0 && v==0 || i+u<0 || i+u>=Wide || j+v<0 || j+v>=Long) continue; int n=k+u+v*Wide; if(cost[n]==0) continue;
                        if(u!=0 && v!=0 && (cost[k+u]==0 || cost[k+v*Wide]==0)) continue;
                        int e=d+(u!=0 && v!=0?cost[n]*14:cost[n]*10)/10; if(e>=far[n]) continue; far[n]=e; back[n]=k; ring[e&63].Add(n); waiting++;
                    }
                }
                now.Clear(); if(there) break;
            }
            V[] way=null;
            if(far[end]!=int.MaxValue)
            {
                var cells=new List<V>{b}; for(int k=back[end];k>=0 && k!=start;k=back[k]) cells.Add(Middle(k)); cells.Add(a); cells.Reverse();
                var line=new List<V>{a}; int at=0; while(at<cells.Count-1) { int next=at+1; for(int k=Math.Min(cells.Count-1,at+60);k>at+1;k--) if(Straight(cells[at],cells[k])) { next=k; break; } line.Add(cells[next]); at=next; }
                way=line.ToArray();
            }
            lock(routes) routes[(from,to)]=way; return way;
        }
        public static float Length(V[] way) { float l=0; for(int i=1;i<way.Length;i++) l+=(way[i]-way[i-1]).Length(); return l; }
        // Works out every walk anybody takes, a few at a time, away from the game.
        public static Task Rehearse() => Task.Run(() =>
        {
            Survey(); var all=new HashSet<(int,int)>();
            foreach(var p in Passersby.Everyone) foreach(var plan in new[]{p.plan,p.sunday}) for(int i=0;i<plan.Length;i++) all.Add((plan[(i+plan.Length-1)%plan.Length].stop,plan[i].stop));
            Parallel.ForEach(all,new ParallelOptions{MaxDegreeOfParallelism=4},r => Route(r.Item1,r.Item2));
        });

        public struct Now { public V at; public float heading,speed; public Act act; public int stop,lot,next; public bool walking,away; }
        // Yards walked in one minute on the clock. A person covers about 2 a second.
        public const float Pace=1.85f;
        public static Now At(int who,float minutes,bool sunday=false,float pace=Pace)
        {
            var p=Passersby.Everyone[who];
            if(p.with>=0)
            {
                // Two together walk side by side, and turn to each other when they stop.
                var n=At(p.with,minutes,sunday,pace); if(n.away) return n; float a=n.heading*(float)Math.PI/180; bool along=Math.Abs(Math.Sin(a))>.7;
                if(n.walking)
                {
                    // Where there isn't room for two, one drops in behind.
                    Survey(); var beside=n.at+(along?P(0,0,.85f):P(.85f,0,0)); if(cost[Cell(beside.X,beside.Z)]>0) n.at=beside; else { var b=At(p.with,minutes-.55f,sunday,pace); if(b.walking) n.at=b.at; }
                } else { n.at+=along?P(.95f,0,0):P(.85f,0,0); if(n.act==Act.Chat && along) n.heading=270; }
                return n;
            }
             var plan=sunday?p.sunday:p.plan; float m=minutes>=1440?minutes-1440:minutes; int k=-1;
            for(int i=0;i<plan.Length;i++) if(plan[i].at<=m) k=i;
            var now=plan[k<0?plan.Length-1:k]; var before=plan[(k<0?plan.Length-2:k+plan.Length-1)%plan.Length];
            var o=new Now{stop=now.stop,act=now.act,lot=now.stop>=0 && now.stop<Outside?now.stop:-1,away=now.stop==Away,at=Spot(now.stop),heading=Heading(now.stop),next=now.stop};
            float gone=(m-now.at)*pace*(p.child?1.12f:p.dog?1.35f:1); if(k<0 || before.stop==now.stop || gone<0) return o;
            if(now.stop==Away || before.stop==Away) return o;
            var way=Route(before.stop,now.stop); if(way==null) return o;
            for(int i=1;i<way.Length;i++)
            {
                float l=(way[i]-way[i-1]).Length(); if(gone>l) { gone-=l; continue; }
                V d=(way[i]-way[i-1])/Math.Max(l,.001f); o.at=way[i-1]+d*gone; o.heading=(float)(Math.Atan2(d.X,d.Z)*180/Math.PI); o.walking=true; o.lot=-1; o.act=Act.Stand; o.speed=2; return o;
            }
            return o;
        }

        // What somebody says, given what they are doing.
        public static string Say(int who,float minutes,Now now,bool armed,int turn)
        {
            var p=Passersby.Everyone[who]; if(p.dog) return armed?p.lines[4]:now.act==Act.Lie?p.lines[3]:p.lines[turn%3];
            if(armed) return p.lines[4];
            if(now.act==Act.Sleep) return new[]{"Zzz...","Mm. Five more minutes.","Zzz... biscuits... zzz."}[turn%3];
            bool late=minutes>=1110;
            if(turn%4==1)
            {
                if(now.walking) return "Can't stop long. I'm on my way to "+(now.next<0?"the train":Where(now.next))+".";
                if(now.act==Act.Eat) return new[]{"Sit down if you're hungry. There's coffee.","I never talk business over a meal.","Try the biscuits before they're gone."}[who%3];
                if(now.act==Act.Drink) return new[]{"First one today. Ask Lottie.","That's the taste of a day's work done.","Fitch is in good form tonight."}[who%3];
                if(now.act==Act.Read) return new[]{"Shh. I'm at the good part.","Says here it's going to be dry. I could have told them that.","A quiet hour. I guard it."}[who%3];
            }
            if(turn%4==2 && late) return p.lines[3];
            return p.lines[turn%4==0?0:turn%4==1?1:2];
        }

        // ---- What they look like ----
        public static readonly Look[] Looks=Array.ConvertAll(All,Dress);
        static Look Dress(Person p)
        {
            // Start from what the roster says, then give everyone their own build, face, hair and clothes.
            var k=new Look{grain=1.2f,skin=p.skin,hair=p.hair,shirt=p.shirt,coat=p.coat,pants=p.pants,hat=p.hat,brim=p.brim,woman=p.dress,child=p.child,wear=p.dress?Wear.Dress:Wear.Vest,throat=p.dress?Throat.Lace:Throat.Open,
                style=p.dress?Hair.LowBun:Hair.Short,beard=p.beard?Beard.Full:Beard.None,age=p.hair is Silver or White?1:0,eyes=p.skin is Brown or Deep or Tan?0x4a2f20:p.hair is Blond or Silver?0x4a7390:0x5a5a36};
            const int linen=0xeae2cf,hide=0x6b4632;
            switch(p.name)
            {
                case "Ada Finch": k.girth=1.14f; k.style=Hair.Bun; k.apron=linen; k.rolled=true; k.throat=Throat.Buttoned; k.eyes=0x4f7a4a; break;
                case "Wes Tully": k.wear=Wear.Shirt; k.braces=k.leather=true; k.shirt=0x5b7f6a; k.throat=Throat.Bandana; k.cloth=0xd09a3a; k.style=Hair.Shaggy; k.girth=.95f; break;
                case "Silas Crane": k.wear=Wear.Frock; k.girth=.88f; k.style=Hair.Slick; k.throat=Throat.Ribbon; k.cloth=0x241f28; k.beard=Beard.Chops; k.eyes=0x6a7a84; k.boots=0x2c2628; break;
                case "Tobias Reed": k.girth=1.10f; k.rolled=true; k.shirt=0xb98a4e; k.beard=Beard.Full; k.throat=Throat.Open; break;
                case "Amos Pruitt": k.girth=1.16f; k.belly=.8f; k.style=Hair.Thin; k.glasses=k.chain=true; k.apron=linen; k.throat=Throat.Bow; k.cloth=0x7a2f2a; k.beard=Beard.Moustache; break;
                case "Elias Boone": k.wear=Wear.Shirt; k.braces=true; k.apron=hide; k.rolled=true; k.style=Hair.Curly; k.beard=Beard.Full; break;
                case "Ruth Reed": k.woman=true; k.wear=Wear.Shirt; k.girth=1.10f; k.style=Hair.Bun; k.apron=hide; k.rolled=true; k.throat=Throat.Buttoned; break;
                case "Clara Pruitt": k.throat=Throat.Lace; k.cloth=0x9a4a52; k.puff=true; break;
                case "Josiah Harte": k.wear=Wear.Frock; k.star=true; k.beard=Beard.Handlebar; k.throat=Throat.Ribbon; k.cloth=0x3a2f34; k.girth=1.06f; break;
                case "Ben Ortega": k.star=true; k.beard=Beard.Moustache; k.throat=Throat.Bandana; k.cloth=0x33557a; k.style=Hair.Short; break;
                case "Lottie Vance": k.style=Hair.Updo; k.puff=k.flower=true; k.cloth=0xc98a3a; k.throat=Throat.Lace; k.eyes=0x4f7a4a; break;
                case "Fitch Malloy": k.garters=true; k.throat=Throat.Bow; k.cloth=0x33262e; k.shirt=linen; k.coat=0xa04438; k.girth=.90f; k.style=Hair.Slick; k.beard=Beard.Handlebar; break;
                case "Doc Marlow": k.wear=Wear.Frock; k.glasses=true; k.throat=Throat.Ribbon; k.cloth=0x5a2a34; k.beard=Beard.Full; k.style=Hair.Slick; break;
                case "Horace Whitcomb": k.wear=Wear.Frock; k.girth=1.20f; k.belly=1; k.beard=Beard.Chops; k.chain=true; k.throat=Throat.Bow; k.cloth=0x6a2f3a; k.style=Hair.Thin; k.boots=0x2c2628; break;
                case "Josephine Bell": k.style=Hair.Updo; k.throat=Throat.Lace; k.cloth=0xd9b04a; k.girth=1.05f; break;
                case "Luis Ortega": k.coat=0x7a8a92; k.shirt=0xf0e9da; k.garters=true; k.cloth=0x5a2a34; k.throat=Throat.Bow; k.style=Hair.Slick; k.beard=Beard.Handlebar; k.apron=0xf2eee2; break;
                case "Cyrus Webb": k.glasses=true; k.garters=true; k.throat=Throat.Ribbon; k.cloth=0x3a4a5a; k.rolled=true; k.style=Hair.Curly; k.beard=Beard.Moustache; k.girth=.92f; break;
                case "Reverend Dunn": k.wear=Wear.Frock; k.throat=Throat.Clerical; k.style=Hair.Thin; k.beard=Beard.Chops; k.cloth=k.coat; k.boots=0x2c2628; break;
                case "Grace Holloway": k.throat=Throat.Buttoned; k.cloth=0xd8c47a; k.puff=true; break;
                case "Walter Pike": k.wear=Wear.Sack; k.beard=Beard.Handlebar; k.throat=Throat.Ribbon; k.cloth=0x241f28; k.girth=1.08f; k.belly=.5f; k.style=Hair.Short; k.chain=true; break;
                case "Li Jun": k.wear=Wear.Tunic; k.throat=Throat.Buttoned; k.style=Hair.Slick; k.cloth=0x7c2f3a; break;
                case "Li Mei": k.throat=Throat.Buttoned; k.style=Hair.Bun; k.cloth=0xd9b04a; k.flower=true; k.girth=.94f; break;
                case "Hattie Tully": k.woman=true; k.wear=Wear.Vest; k.throat=Throat.Bandana; k.cloth=0x7a3a5a; k.style=Hair.Braid; k.rolled=true; break;
                case "Otis Grady": k.wear=Wear.Sack; k.throat=Throat.Bow; k.cloth=0x4a6a5a; k.girth=1.10f; k.belly=.6f; k.style=Hair.Slick; k.beard=Beard.Moustache; break;
                case "Sam Pruitt": k.wear=Wear.Shirt; k.braces=true; k.style=Hair.Shaggy; k.rolled=true; k.girth=.92f; break;
                case "Nell Boone": k.style=Hair.Braids; k.apron=linen; k.pinafore=k.puff=true; k.cloth=0xc9503f; k.throat=Throat.Buttoned; k.girth=.92f; break;
                case "Pete Hanlon": k.wear=Wear.Shirt; k.braces=true; k.beard=Beard.Long; k.girth=1.04f; k.style=Hair.Shaggy; break;
                case "Cal Jessup": k.rolled=true; k.throat=Throat.Bandana; k.cloth=0x8a2f2a; k.girth=1.12f; k.beard=Beard.Stubble; break;
                case "Rose Webb": k.throat=Throat.Ribbon; k.cloth=0xa8443a; k.style=Hair.LowBun; k.glasses=true; k.eyes=0x4f7a4a; k.girth=.95f; break;
                case "Dolores Ortega": k.apron=0xd8c8a0; k.rolled=true; k.style=Hair.LowBun; k.girth=1.12f; k.cloth=0x2f6a6a; k.throat=Throat.Open; break;
                case "Percival Lane": k.wear=Wear.Sack; k.throat=Throat.Bow; k.cloth=0xb04a3a; k.beard=Beard.Handlebar; k.style=Hair.Slick; k.girth=.93f; break;
                case "Adeline Frost": k.cloth=0xb9707a; k.puff=true; k.throat=Throat.Lace; k.girth=.94f; break;
            }
            return k;
        }
        const int Ink=0x33262e;
        // All in one piece, standing, for pictures.
        public static Model Figure(int who) => All[who].dog?DogBody():Figures.Whole(Looks[who]);
        public static Model DogBody()
        {
            const int coat=0xa87440,pale=0xe6d3ac; var m=new Model{round=true};
            m.Ball(0,.46f,.02f,.17f,.18f,.36f,coat); m.Ball(0,.42f,-.18f,.165f,.18f,.2f,pale); m.Ball(0,.64f,-.40f,.145f,.145f,.155f,coat); m.Ball(0,.60f,-.55f,.075f,.07f,.11f,pale); m.Ball(0,.625f,-.65f,.03f,.028f,.03f,Ink); m.Rod(P(0,.50f,-.22f),P(0,.62f,-.38f),.12f,.10f,coat,9);
            foreach(int s in new[]{-1,1}) { m.Ball(s*.135f,.66f,-.36f,.045f,.12f,.075f,0x6d4526); m.Ball(s*.06f,.675f,-.525f,.02f,.024f,.016f,Ink); } m.Rod(P(0,.55f,.34f),P(0,.82f,.52f),.045f,.025f,coat,8); m.Ball(0,.84f,.53f,.04f,.06f,.04f,pale); return m;
        }
        public static Model DogLeg() { var m=new Model{round=true}; m.Rod(P(0,.04f,0),P(0,-.32f,0),.06f,.04f,0xa87440,8); m.Ball(0,-.345f,-.02f,.05f,.035f,.07f,0xe6d3ac); return m; }
    }
}
