using System;
using System.Collections.Generic;

namespace DryCreek
{
    public enum Ask { Life,News,Work,Places,Wares,Trains,Doctor,Deliver,Take,Decline,Mark,MarkShop,Back,Leave,Bounty }

    // One thing you can say back.
    public sealed class Reply
    {
        public readonly Ask ask; public readonly string text; public readonly Posting row;
        public Reply(Ask ask,string text,Posting row=Posting.Story) { this.ask=ask; this.text=text; this.row=row; }
    }

    // What somebody has to say about themselves and the country. Their greetings are in Townsfolk.
    public sealed class Chat
    {
        public readonly string ask,work,place; public readonly string[] life,news; public readonly int site;
        public Chat(string ask,string first,string then,string last,string news,string gossip,string work,int site,string place)
        { this.ask=ask; life=new[]{first,then,last}; this.news=new[]{news,gossip}; this.work=work; this.site=site; this.place=place; }
    }

    public partial class RanchState
    {
        // How well you know everybody: the day you first talked, times four, plus how much of their story you have heard.
        public int[] known=new int[0];
        public bool Knows(int who) => known!=null && who<known.Length && known[who]>0;
        public int Heard(int who) => Knows(who)?known[who]&3:0;
        public int Met(int who) => Knows(who)?known[who]>>2:0;
        public void Meet(int who,int heard)
        {
            if(known==null || known.Length<=who) { var more=new int[Math.Max(who+1,Conversations.Count)]; if(known!=null) known.CopyTo(more,0); known=more; }
            known[who]=(known[who]>0?known[who]>>2:day)*4+Math.Max(0,Math.Min(3,heard));
        }

        public const int DoctorFee=3;
        public int DoctorBill => Math.Max(0,10-health)*DoctorFee;
        public bool SeeDoctor()
        {
            if(health>=10 || cash<DoctorBill) return false;
            cash-=DoctorBill; health=10; return true;
        }
    }

    // Everything said in a conversation, and the choices that come with it. Nothing here draws anything.
    public static class Conversations
    {
        public const int Gus=33, Count=34, Longest=236, Widest=44, Most=4;
        const int Ada=0,Wes=1,Amos=4,Elias=5,Ruth=6,Clara=7,Lottie=10,Doc=12,Josiah=8,Walter=19,Mei=21,Hattie=22,Biscuit=32,Percival=30;
        public static string Name(int who) => who==Gus?"Gus":Townsfolk.All[who].name;
        public static string Job(int who) => who==Gus?"Prospector":Townsfolk.All[who].job;

        static Chat C(string ask,string first,string then,string last,string news,string gossip,string work,int site,string place) => new(ask,first,then,last,news,gossip,work,site,place);
        // In the order of Townsfolk.All, with Biscuit's place left empty and Gus at the end.
        public static readonly Chat[] All={
            C("How did you come to run a kitchen?",
                "I cooked for the grading crews first. Forty men, one stove, and a wagon that leaned. When the rails moved on, I didn't.",
                "The bank wanted a saloon in this building. I put a pie on the banker's desk every morning for two weeks. He signed on the thirteenth.",
                "I had a husband, back in Missouri. He went ahead to find us a place. I went ahead further. That's all of that.",
                "Pete Hanlon has three of my plates. I know it, he knows it, and the plates know it.",
                "Silas tips better than anybody in town. You wouldn't think it, but he does.",
                "I can always use beans and butter. When I'm short I pin it to the board by the sheriff's.",
                Country.Homestead,"There's an old hearth still standing at the Harlan place, north over the ford. Good chimney. Whoever built it could cook."),
            C("How long have you worked with horses?",
                "Since I could reach a halter. Aunt Hattie took me in when I was nine and handed me a brush before she handed me supper.",
                "I rode with a cattle drive one summer. Eleven hundred head and not one of them had any sense. I liked the horses.",
                "I've got forty dollars put by for a mare of my own. Don't tell Hattie. She'll try to give me one.",
                "The buckskin got Otis Grady by the hat yesterday. Kept it, too.",
                "Cal can lift a barrel over his head. I've seen it. So has everyone who ever bought him a drink.",
                "Hattie looks for hay when the freight team eats us out. Cut some with a scythe and stack it in your loft.",
                Country.Spring,"There's hot water comes right out of the ground, north of Halfway Station. I've soaked more than one sore back in it."),
            C("What brought you to undertaking?",
                "My father was the undertaker before me. Ezra Crane. He carved his own marker. He said nobody else would spell it right.",
                "I wanted to be a cabinetmaker. In a way, I am. My customers never complain about the hinges.",
                "People cross the street from me. Then their mother dies, and they find I've had the lamp lit for them all along.",
                "Elias sells me his walnut offcuts. We don't discuss what they're for.",
                "Doc Marlow and I play checkers on Tuesdays. We have agreed not to talk shop.",
                "I need nothing, thank you. Business comes to me.",
                Country.BootHill,"Visit Boot Hill, on the rise north of the road. My father is up there. He has the best view."),
            C("What are you building these days?",
                "Whatever holds still. I put up half the fronts on this street. Behind them it's mostly canvas and good intentions.",
                "Ruth and I came out from Kansas with one mule. She walked and I complained. We've kept to that arrangement.",
                "I'd like to build one thing that's still standing when I'm gone. Not a front. A real house, with a real back to it.",
                "The church roof leaks. I've offered. The Reverend says it keeps folks awake.",
                "Mr. Whitcomb wants a second story on the bank. There's nothing to put in it. He just wants it.",
                "Clear your big stumps and boulders and you'll have room for a barn. Bring wood. More than you think.",
                Country.Mission,"See the old mission, north of the road. Mud walls three feet thick. Whoever built that knew something I don't."),
            C("Have you always kept store?",
                "My brother Tom and I started with one wagon of tinware. I did the sums and Tom did the talking.",
                "Tom's up on Boot Hill. It was a snake. He'd warned everyone about that woodpile but himself.",
                "I kept his name off the sign for a year. Then I found I couldn't paint it, either. So it only says General Store.",
                "The Whitcombs ordered wallpaper. It came. It's the wrong flowers. I'm staying out of it.",
                "Sam wants to be a train robber this week. Last week it was a preacher.",
                "Anything that grows, I'll buy. When I'm short of something particular it goes up on the board.",
                Country.Coach,"The stage went over on the bend, a mile west of here. They took the horses and left the rest."),
            C("Where did you learn your trade?",
                "Shipyards, back East. I built ribs for boats I never saw float. Out here I build barns, and I see them every day.",
                "Mary and I came for her lungs. The dry air was good to her for six years. That's six more than they promised us.",
                "She kept a garden behind the shop. Nothing grew in this town before that. Nell waters what's left of it.",
                "Nell has read every book in the schoolhouse. I'm trying to get more sent out by train.",
                "Silas buys my offcuts and never haggles. I never ask, either.",
                "Fix what the coyotes chew before the wind gets in. A hammer and a bit of wood will do for most of it.",
                Country.Bridge,"Take a look at the plank bridge west of here. I laid that deck. It'll hold a loaded wagon and a bad driver."),
            C("How did you become a blacksmith?",
                "Our father had the forge and no sons that wanted it. Tobias likes wood. Wood doesn't fight back.",
                "First week here a man asked where the smith was. I shod his horse while he waited for him to turn up.",
                "I made the hinges on the church, the bolts on the jail and the bell bracket at the school. I've got this whole town hanging off my nails.",
                "The railroad offered me a job. Same work, twice the noise, half the say.",
                "Li Jun brings me bent spikes. I make them into hooks. Look around, they're holding up half of Dry Creek.",
                "Iron axe for old stumps. Steel for the giants. Same goes for your pick and the big rock.",
                Country.Mine,"The Lucky Strike, south past the camp. They left good ore in the cart. Mind the timbers, they were cheap."),
            C("How are you finding life out here?",
                "I taught piano in Ohio. Then Amos wrote me nine letters. He's a dull talker, but my, that man can write.",
                "I thought I'd hate it. The dust, the wind. Then one evening the whole sky went pink, and I unpacked the good china.",
                "We lost Tom the second year. Amos hasn't slept well since. That's why the store opens so early.",
                "Dolores Ortega's hens got into my tomatoes. She says they were invited.",
                "Miss Holloway had a letter from St. Louis. She read it twice and put it in the stove.",
                "Amos pays fair for a full crate. Leave your harvest in your shipping box and it's sold by morning.",
                Country.Arch,"There's a red stone arch south of your own ranch. Amos proposed under it. I made him do it again, slower."),
            C("How long have you been sheriff?",
                "Six years. Before that I was a deputy in a louder town. I came here for the quiet and brought it with me.",
                "I've drawn this pistol four times and fired it once. I think about the once.",
                "Mrs. Harte was going to join me when I'd settled the place down. She got tired of waiting. I don't blame her.",
                "Ben arrested a goat last week. It was a clean arrest. The goat had it coming.",
                "Somebody's been camping up in the rocks past Lookout Hill. Could be nobody. I'm keeping an eye on it.",
                "Honest work goes up on the board outside my office. If it isn't on the board, ask yourself why.",
                Country.Lookout,"Climb Lookout Hill, south of the road. You can see every place there is, and anybody coming."),
            C("What's it like wearing the badge?",
                "Heavy on one side. Mostly I check doors at night and walk Pete home. The sheriff says that is the job.",
                "Pop wanted me in the barber shop. I cut one man's ear. After that he said maybe I should carry a gun, it'd be safer.",
                "I stopped a real fight in the spring. Just stood in between and talked. My knees shook all night. Nobody knows that but you.",
                "I arrested a goat. I expect you heard. It was eating evidence.",
                "Lottie says there was a stranger asking what time the bank opens. I wrote it down.",
                "Folks pin up odd jobs on the board by the jail. New ones most mornings.",
                Country.Coach,"I've been all over that wrecked stage on the bend. Never found the strongbox. Doesn't mean it's not there."),
            C("How did you end up with a saloon?",
                "I won it. Queen high, and the man across from me looked away first. He'd lost worse. He shook my hand.",
                "I sang for my supper from Denver to here. I can still do it, but I charge now.",
                "I've buried two husbands and a business partner, sugar. I only miss one of them, and it was the partner.",
                "Fitch thinks I don't know he only plays forty songs. I'd say it's nearer nine.",
                "A drummer in a loud vest left owing for two beers. Percival Lane. He'll be back on the morning train, bold as brass.",
                "Eggs and butter, mostly. Miners will drink anything, but they won't eat just anything.",
                Country.Spring,"The hot spring, honey. North of Halfway Station. Takes ten years off you, and puts about eight back."),
            C("Where did you learn to play?",
                "A riverboat. The first piano player fell overboard, and I had been turning his pages.",
                "I was going to be a concert man. I had the hands. I had the coat, too. What I didn't have was anybody listening.",
                "Here they stop talking when I play the slow one. All of them, even Pete. A concert hall never gave me that.",
                "Two keys are missing. You learn to play around a gap. That's life advice, no charge.",
                "It's nobody's birthday. I haven't told a soul. If there's cake, I'll be very surprised.",
                "Ask Lottie. She runs the place. I only make it sound better.",
                Country.Mission,"There's a bell tower at the old mission. No bell now, but hum in there. It hums back."),
            C("What made you become a doctor?",
                "The war did. I carried stretchers at sixteen. I decided I'd like to be the one at the other end of them.",
                "I had a fine practice in Philadelphia. Clean floors and rich colds. I was bored nearly to death.",
                "Mary Boone. I had six years of her good company and I couldn't give her a seventh. I read every journal that comes by train, now.",
                "It's cups, mostly. Folks share a cup at the well and then wonder why they share a cough.",
                "Silas and I are at eleven games each. He sighs when he's about to win.",
                "Keep yourself fed and watered out there. You'd be surprised how often that's the whole cure.",
                Country.Spring,"Go and sit in the hot spring, north of Halfway Station. I'd prescribe it, but then I'd have to charge you."),
            C("How's the banking trade?",
                "I lend to people who are certain, at rates for people who aren't. It has worked out so far.",
                "I came out with the survey party. I couldn't read a map, but I could see where the money would have to stop for water.",
                "I passed over your place, you know. Twice. I had it down as a loss. I don't mind being wrong if it's interesting.",
                "Mrs. Whitcomb's wallpaper has arrived. She's staying back East until it's hung. I'm in no hurry.",
                "They're talking of a second line south. If it comes, this street will be twice as long.",
                "A ranch wants more than one string to it. Crops, stock, cheese. Spread it out, my friend.",
                Country.Lookout,"Ride up Lookout Hill. I decided on this town from the top of it, over a cold sandwich."),
            C("How did you come to own the Grand?",
                "I started here washing the sheets. The owner went home one winter and left me the keys to mind. He never wrote for them.",
                "I was born in Louisiana and I'd never owned so much as a chair. Now I've got forty-one. I count them, some nights.",
                "The sign said No for people like me in the last three towns. So here there isn't one. Anybody who wipes their feet can sleep.",
                "Otis Grady is three weeks behind on his room. He says it's in the post. We don't have that much post.",
                "Miss Frost from the train draws little pictures of everybody. She did me. It's good.",
                "Cornmeal and eggs vanish in this house. If the miller's late I put a notice up.",
                Country.Arch,"My guests all ask for the red arch, out by your ranch. South of the road, along the trail. Go when the sun's low."),
            C("Have you always been a barber?",
                "My father was, and his. There were Ortegas cutting hair here when it was a different country. We didn't move. The line did.",
                "I pulled Horace Whitcomb's tooth for a dollar. He keeps it in the vault. I'm not joking.",
                "I wanted Ben to have the chair. He wants the badge. I sharpen the razors anyway. A man can change his mind.",
                "Ben arrested a goat. My own son. I've never been so proud, or laughed so much.",
                "Cyrus wants the usual, every time. I have never once cut his hair the same.",
                "My Dolores knows who needs what. If it eats or grows, she's heard about it.",
                Country.Mission,"My grandfather was baptized at the old mission. The roof's gone, but the altar still stands. Take your hat off."),
            C("What's it like running a newspaper?",
                "One press, two Webbs, and a boy who delivers it to the wrong houses. We've never missed a Thursday.",
                "I was with a big paper once. I printed something true about a man who owned the building. So now I own the building.",
                "Rose is better at it than I am. I cut her best lines because they scare me. Don't you print that.",
                "The railroad says there'll be a new timetable. The railroad has said that since I got here.",
                "Someone put an advertisement in for a lost boot. We've had two replies. Neither of them had the boot.",
                "I'd pay for news. Go and find something out there, and come tell me first.",
                Country.Mine,"The Lucky Strike closed overnight. No notice, no wages, nobody would talk. Best story I never got. South, past the camp."),
            C("What led you to the church?",
                "A bad horse. It threw me at the door of one. I took it as a suggestion.",
                "I ran cards on the river before that. I was good. That's why I can tell when a man in the third row is bluffing.",
                "I don't always feel certain, up there. I've found it helps to say the words anyway, and then go and carry someone's water.",
                "Lottie Vance sings in the back pew. She thinks I can't tell it's her.",
                "The collection plate had a button in it Sunday. A nice one. I've sewn it on.",
                "I like to set a table for anybody who's short. If you've beans to spare, I'll have a notice up.",
                Country.Mission,"The old mission is worth the ride, north of the road. It's been praying longer than any of us."),
            C("How did you come to teach here?",
                "I answered an advertisement. It said a thriving school. It was a barn with a stove in it, and one goat.",
                "I was to be married, in St. Louis. I had the dress on. Then I thought about it, and I bought a ticket instead.",
                "He still writes. I still don't mind the smell of the stove. I believe I made the right sum of it.",
                "Sam Pruitt spelled 'locomotive' without help. He has never spelled anything else.",
                "Nell has asked me what there is after nine books. I've written to every school on the line to find out.",
                "The children do better with something in their stomachs. When we run short of milk I pin up a notice.",
                Country.Arch,"I took the class to the red arch, south of your ranch. We measured it. Sam says he found a snake. He always says so."),
            C("How long have you been with the railroad?",
                "Twenty-six years. I started as a call boy, waking the crews. I've been waking up at four ever since, for nobody.",
                "I tell the boys I lost two fingers to a coupling. I've got all ten. It keeps them off the cars, so I keep the one glove on.",
                "I was on the platform when the first train came in here. Pete Hanlon took off his hat. There wasn't a town. Only the well, and him, and me.",
                "Percival Lane has bought a return ticket every day for a year. I've stopped asking where he goes.",
                "Biscuit meets every train. I've put that dog on the staff. He outranks the porter.",
                "The crews up the line pay well for ranch cheese. It keeps, and it isn't beans.",
                Country.Lookout,"From Lookout Hill, you can see her smoke eleven miles off. I've set my watch by it."),
            C("How did you come to work on the rails?",
                "I crossed an ocean at seventeen to break rock in the Sierra. We went through a mountain in winter, a foot a day.",
                "They took a photograph when the lines met. They asked us to step out of it. So I don't have one to show you.",
                "I have this section now. Nine miles, and my name on the report. Mei framed the first one. It hangs where the photograph would.",
                "The rail by the trestle has moved again. The ground out here never truly sits down.",
                "Walter checks his watch against the train. I check the train against the rail. The rail's never wrong.",
                "If you find spikes on your land, take them to Ruth. She wastes nothing.",
                Country.Camp,"Old Gus pans by the creek, south of the road. He knows rock like I know rail. Take him some coffee."),
            C("Where did you learn to sew like that?",
                "My mother, in Canton. She could look at a man walk past and cut him a coat. I need him to stand still. I'm not her yet.",
                "I came six years after Jun. I had his letters and one good pair of scissors. The scissors were heavier.",
                "First winter, no one came in. I mended the schoolmistress's coat and hung it in the window. Next day I had a line.",
                "Mr. Lane's vest is a crime. I offered to fix it for nothing. He thought I was joking.",
                "I'm making something for Nell Boone. School's best reader shouldn't have her elbows out.",
                "Coyote pelts, milk, rope. Everybody wants something. Look on the board by the jail.",
                Country.Spring,"The hot spring is good. Jun carries me there on his birthday. He says it's a present for both of us."),
            C("How long have you had the stable?",
                "Thirty years in the trade, and this is my third stable. The first burned and the second blew over. This one I built low.",
                "I broke horses for the army. They said it wasn't decent. Then they saw how the horses came out, and they paid me.",
                "I raised Wes from nine. Never had any use for children, before or since. But I'd saddle up in a blizzard for that one.",
                "Wes thinks I don't know he's saving for a mare. I've been keeping her back for him since the spring.",
                "I sold a horse to Mr. Whitcomb. She's got more sense of direction than he has. It's worked out.",
                "I go through hay like a fire does. When the loft's low I post for it.",
                Country.Station,"Halfway Station still has a trough and a roof. I kept a relay there for the stage. Rest your horse, going home."),
            C("What does a land agent do?",
                "I tell people where the edge is. They always think it's further out. It never is.",
                "I sold a man a lake once. It was a lake, when I sold it. Out here you have to be quick.",
                "I've put my name to four hundred parcels and I've never owned one. I live in a hotel. Work that one out.",
                "The buckskin ate my hat. I've sent Hattie a letter about it. She's three doors down.",
                "A company back East keeps asking after the Lucky Strike. For a dead mine, it gets a lot of mail.",
                "Clear your own land first. It's cheaper than buying more, and I'm saying that as the man who sells it.",
                Country.Homestead,"The Harlan claim, north over the ford. Never sold. He walked off in a dry year, and the deed's still in my drawer."),
            C("What do you like to do around here?",
                "Trains! And snakes. And I can spit past the hitching post. Ma says that last one doesn't count.",
                "I'm going to drive the engine when I'm big. Mr. Pike let me hold the lantern. It's heavier than it looks.",
                "I had an uncle Tom. I don't remember him. Pa says I've got his mouth. I think he means I talk a lot.",
                "Biscuit had a whole pie. A WHOLE pie. It wasn't me that left the window open.",
                "Deputy Ben arrested a goat and it ate his notebook!",
                "You could catch me a snake. A small one. Don't tell Ma I asked.",
                Country.Coach,"There's a crashed stagecoach! On the bend! There's treasure in it, everyone knows. I'm not allowed."),
            C("What are you reading?",
                "The one about the sea. I've never seen the sea. Pa built parts of boats, so it's nearly the same.",
                "Ma taught me my letters, in the garden. She wrote them in the dirt with a stick, and then we'd plant something on top.",
                "I water her garden before school. I read to it, too. The beans do best with adventure stories.",
                "Mrs. Li measured my arms and wouldn't say why. I think I know why. I'm not going to say.",
                "Sam put a frog in the inkwell. The frog's fine. It's blue.",
                "Miss Holloway writes it on the board when school needs something. The one outside the jail, I mean.",
                Country.Homestead,"There's an empty house over the ford by your ranch. North side. I think it misses having somebody."),
            C("What was it like here before the town?",
                "Quiet. I dug that well myself, eleven days. Hit water on the last one. I sat down in it and laughed.",
                "I had a silver claim, once. Sold it for a mule and a barrel. The mule was the better half of that deal.",
                "They wanted to call it Hanlon. I said call it for the creek, it was here first. Never told anyone. Now I've told you.",
                "I've got no plates. If anyone's asking. I've got some round things I eat off of.",
                "They pour short at the Spur, and then they say I've had enough. Can't both be so.",
                "Work? Son, I came out here to get away from it. Try the board.",
                Country.Camp,"Gus is down at the creek south of the road, panning. We came out together. One of us is still looking."),
            C("How did you end up in Dry Creek?",
                "I was a soldier, after the war. Tenth Cavalry. I've ridden over every inch of this and been thanked for about four of them.",
                "I got off a train to stretch my legs. Hattie Tully handed me a sack and said which side of the wagon. That was five years ago.",
                "I send money to my sister in Georgia. She's got a school going, in a church. Sixty pupils. I load a barrel, she buys a book.",
                "There's a crate at the depot with no name on it. It ticks. Walter says it's a clock. I say he can open it.",
                "Wes tells folks I can lift a barrel over my head. It was a half barrel. Don't spoil it.",
                "If you've got hay to sell, you'll make more on the board than you will out of a wagon.",
                Country.Station,"Halfway Station, out on the road. We'd stop there on patrol. Somebody always left a tin of something on the shelf."),
            C("What are you writing about?",
                "Everybody. I've got a notebook for each of them. Yours is new. It's got a question mark on the front.",
                "Father wants train times and church socials. I wrote four columns on the mine closing. He printed the weather.",
                "I sent a piece to a paper in San Francisco, under R. Webb. They wrote back to Mister Webb. They want more. I haven't told Father.",
                "Mr. Lane carries a case with nothing in it. I looked. I'm a reporter, it isn't snooping.",
                "Someone rode through last Tuesday, asking what time the bank opened. Paid in new coins. Very new.",
                "Bring me anything odd you find out there. Watches, letters, names. I'll find who it belongs to.",
                Country.Mine,"Go and look at the Lucky Strike, south past the camp. Then come and tell me why a full ore cart is still sitting there."),
            C("What are you growing this year?",
                "Peppers, squash, and trouble. My mother had a garden on this same dirt. She'd know it, still.",
                "I met Luis when he came to cut my father's hair. He took so long over it that Papa fell asleep. That was the plan.",
                "I have five. Ben's the one who stayed. The others write. I plant a row for each of them, so I know how they are getting on.",
                "Clara's tomatoes were asking for it. A fence is only polite.",
                "Mary Boone's roses came up again. Nobody planted them. Well. Nobody's saying who did.",
                "Water in the morning, and don't let the ground dry out two days running. That's all there is to it, and nobody listens.",
                Country.Mission,"There's a fig tree by the old mission that was there before anybody. Say good morning to it."),
            C("What's a man like you doing out here?",
                "Selling, my friend! Every town has an ache, and I have a bottle. Had a bottle. I'll have a bottle.",
                "I was an actor. Hamlet, in Toledo. They threw things. I sold them back what they'd thrown. I've been in trade since.",
                "I ride out each evening and I ride back each morning. There's nothing at the other end. I just like being expected.",
                "In the last town they have an opera house. Well, a shed. Well, a man who sings.",
                "I hear the banker's wife has some unwanted wallpaper. I know a fellow who'd paper a barn.",
                "I deal in cures, not labor. Try somebody with calluses.",
                Country.Spring,"Hot spring, north of the station on the road. I bottled it once. It was only a warm bottle by the time I sold it."),
            C("Where are you headed?",
                "West, until it stops. I had a map, but I've been drawing on the back of it, and now I like that side better.",
                "I kept accounts for my uncle. Eleven years of other people's numbers. One morning I added it up, and I was thirty.",
                "I keep meaning to stay on the train. Then I look out at this place and I've got my hat in my hand again.",
                "I drew Mr. Hanlon on his bench. He asked if I could make him look busy.",
                "Miss Bell's hotel has a chair at the end of the landing that catches the last of the sun. Nobody else has noticed it.",
                "I'm only passing through. I've been only passing through for some time now.",
                Country.Arch,"I'd like to draw the red arch, out by your ranch. You must have walked right by it. What a thing to be used to."),
            null,
            C("How long have you been out here, Gus?",
                "Since before the well. Pete and me came out with one mule between us. He got the mule. I got the creek.",
                "I found a nugget the size of my thumb once. Bought a suit, wore it for a day, and came back. It itched.",
                "It's not about the gold. Don't tell Pete that. It's about four in the morning, when the pan's cold and nobody's asked you a thing.",
                "They shut the Lucky Strike in a hurry. Left ore in the cart, I heard.",
                "The stage went over on the bend before town. Nobody ever found the strongbox.",
                "Pan the creek if you like. Swirl, don't slosh. There's color in it some days.",
                Country.Lookout,"Climb Lookout Hill, east of here. You can see every place there is from up there.")
        };

        // What anybody might tell you about a place you haven't found yet, in the order of Country.Sites.
        public static readonly string[] Rumors={
            "There's a red stone arch south of your ranch. The light goes right through it of an evening.",
            "Watch your step on the plank bridge, on the road west. There's good clean water under it.",
            "The Harlan place is empty, north over the ford. He left in a dry year and never came for his things.",
            "Halfway Station has a roof and a bench. It's on the road, about where you start to wish you'd brought water.",
            "Old Gus has a camp by the creek, south of the road. He'll talk your ear off, and it's all true.",
            "The Lucky Strike is shut, south past the camp. Folks say they left in such a hurry the cart's still full.",
            "Lookout Hill, south of the road. Climb it once and you'll never be lost here again.",
            "There's a hot spring north of Halfway Station. Good for whatever ails you.",
            "The old mission's north of the road. Folks used to bury their savings there, back when there were bandits.",
            "Boot Hill's just north of the road before town. Go by daylight.",
            "The stage went over on the bend west of town. They never did find the strongbox.",
            "Silver Flats is north of the road, short of Halfway Station. The silver quit and so did everybody. Look in the cupboards.",
            "There's a gang in the rocks east of the tracks, south of the road. The sheriff pays for them. Bring plenty of rounds.",
            "There's still silver in Hollow Hill, about half way out from your place. Take a pickaxe. Don't go to the bottom of it."};

        static readonly string[] another={"That's a story for another day. Ask me tomorrow.","Now, I hardly know you. Come by again and I'll tell you the rest.","I've gone on long enough. Another day.","Let me think on how to tell the rest of it. Tomorrow, maybe."};

        // Whatever is going on just now, most pressing first. Everyone picks from the same list in their own order.
        public static List<string> Happenings(RanchState s,int who)
        {
            var list=new List<string>(); bool odd=who%2==1; int slot=Weather.Slot(s.minutes);
            void Add(bool when,string one,string two=null) { if(when) list.Add(odd && two!=null?two:one); }
            var sky=s.WeatherNow;
            Add(sky==Sky.Storm,"Hear that thunder? Get your animals in, and stay off the hills.","That lightning's close. The horses don't care for it and neither do I.");
            Add(sky==Sky.Rain,"Rain! You won't need your watering can today.","This rain's worth money to you. Every furrow you've got is drinking.");
            Add(sky==Sky.Dust,"Dust's up. Shut your mouth and squint, that's how we do it.","I've eaten more dirt today than biscuits. It'll blow out by evening.");
            Add(sky==Sky.Fog,"Can't see across the street in this fog. It burns off by noon.","Thick as soup out there. Keep to the road, going home.");
            Add(sky==Sky.Snow,"Snow. I hope you've hay put up for your animals.","Pretty, isn't it? Now go and split some wood.");
            int next=-1; for(int i=slot+1;i<Weather.Count && next<0;i++) if(s.SkyAt(s.day,i) is Sky.Rain or Sky.Storm or Sky.Dust or Sky.Snow && s.SkyAt(s.day,i)!=sky) next=i;
            if(next>=0) { var to=s.SkyAt(s.day,next); Add(true,"My knee says "+Coming(to)+" before the day's out. It's a good knee.","There's "+Coming(to)+" on the way today. You can smell it."); }
            else
            {
                Sky soon=Sky.Clear; for(int i=0;i<Weather.Count;i++) if(s.SkyAt(s.day+1,i) is Sky.Rain or Sky.Storm or Sky.Dust or Sky.Snow) { soon=s.SkyAt(s.day+1,i); break; }
                Add(soon!=Sky.Clear,"I'd bet on "+Coming(soon)+" tomorrow. The swallows are flying low.","Looks like "+Coming(soon)+" tomorrow. Walter had it over the wire.");
            }
            Add(s.townChapter==1 && who!=Ada,"Ada's telling everyone it was your beans that fed the track crew.","Ada Finch says you saved her supper. That goes a long way here.");
            Add(s.townChapter==2 && who!=Lottie,"I had an egg at the Spur that Lottie says came from your hens. That's a good hen.","Lottie doesn't praise anybody. She praised your eggs.");
            Add(s.townChapter>=RanchState.Chapters && who!=Walter,"Your cheese went west on the train. They're asking after it up the line.","Walter says the crews won't take any cheese now but yours.");
            Add(s.townChapter==1 && who==Ada,"The track crew sent me back clean plates. That was your beans did that.");
            Add(s.townChapter==2 && who==Lottie,"The miners want to know what I did to the eggs. I told them I bought better ones.");
            Add(s.townChapter>=RanchState.Chapters && who==Walter,"I've had a wire about your cheese. They want to know if there's any more where that came from.");
            Add(s.damage>0,"I heard the coyotes got at your cabin. Elias can put that right, if you've not the time.","You've got boards off at your place, somebody said. Mend it before the wind finds it.");
            Add(s.day<=3,"You're the talk of the town. Nobody thought that old ranch would ever have a light in it again.","Folks have a bet on how long you'll last out there. I took the long side.");
            Add(s.horse.owned,"That's a fine horse you've got. "+s.horse.name+", isn't it? Hattie was sorry to see that one go.","I saw you ride in on "+s.horse.name+". You sit like you mean it.");
            Add(!s.horse.owned && s.day>1 && who!=Hattie,"You walked? All that way? Go and see Hattie Tully about a horse.","Hattie Tully has a horse or two for sale at the livery. Save your boots.");
            Add(s.FoundCount==Country.Sites.Length,"They say you've been to every place there is in this country. Even Gus hasn't done that.","You've seen it all now, I hear. Somebody ought to have you draw a map.");
            Add(s.FoundCount>=5 && s.FoundCount<Country.Sites.Length,"You've been riding all over, I hear. Mind you're home before the coyotes are out.","Somebody saw you way out past the station. You do get about.");
            Add(s.Barn!=null && s.herd.Count==0,"Saw the lumber go out to your place. A barn, is it? Now you'll want something to put in it.");
            Add(s.herd.Count>0,"I hear you've got animals now. They'll run your life. You'll like it.","How are your animals? You can tell a lot about folks from their stock.");
            Add(s.SeasonIndex==2 && s.SeasonDay>=3,"Winter's not far off. Put up more hay than you think you need.","It's getting on for winter. I hope your loft's full.");
            Add(s.Winter,"Nothing grows in this. Keep your animals fed and your stove going.","Cold enough for you? The Spur keeps its stove going.");
            Add(s.SeasonIndex==1 && sky==Sky.Clear && s.minutes>660 && s.minutes<1080,"Hot. Drink before you're thirsty, that's the trick of it.","Too hot to think. Even Biscuit's found some shade.");
            Add(s.SeasonDay==6,"Church tomorrow at nine. Everyone goes. Some of us even listen.");
            Add(s.SeasonDay==7 && s.minutes<540,"Service is at nine. There's room in the back, by the leak.");
            Add(s.minutes>=960 && s.minutes<1080,"It'll be dark in a while. Coyotes come down off the rocks at night, and they'll eat a field flat.");
            Add(s.minutes>=1140,"You're out late. I'd not dawdle on the road, with the coyotes about.","Fitch is on the piano tonight. You can hear it from here, if the wind's kind.");
            return list;
        }
        static string Coming(Sky sky) => sky==Sky.Storm?"a thunderstorm":sky==Sky.Dust?"a dust storm":sky==Sky.Snow?"snow":"rain";

        // Their own gossip and the day's events, taken in turn.
        public static string News(RanchState s,int who,int turn)
        {
            var own=All[who].news; var day=Happenings(s,who); int n=own.Length+day.Count;
            int at=((turn%n)+n)%n;
            // The most pressing thing first, then something of their own, and so on.
            if(at==0) return day.Count>0?day[0]:own[0];
            if(at==1) return day.Count>0?own[0]:own[1];
            var rest=new List<string>(); for(int i=1;i<day.Count;i++) rest.Add(day[(i-1+who)%Math.Max(1,day.Count-1)+1]);
            rest.Insert(Math.Min(1,rest.Count),own[1]);
            return rest[(at-2)%rest.Count];
        }

        // The next part of their story. Only the first two come on the day you meet, unless the town already owes you a favor.
        public static string Life(RanchState s,int who)
        {
            int heard=s.Heard(who);
            if(heard==2 && s.Met(who)>=s.day && s.townDeliveries==0) return another[who%another.Length];
            if(heard>=3) { s.Meet(who,1); return All[who].life[0]; }
            s.Meet(who,heard+1); return All[who].life[heard];
        }

        // Somewhere they would send you, or -1 when there is nowhere left you haven't been.
        public static int Place(RanchState s,int who,int turn,out string words)
        {
            var c=All[who]; int skip=turn; words="You've seen more of this country than I have. You ought to be telling me.";
            if(!s.Found(c.site)) { if(skip==0) { words=c.place; return c.site; } skip--; }
            var left=new List<int>(); for(int i=0;i<Rumors.Length;i++) { int k=(i+who*3)%Rumors.Length; if(k!=c.site && !s.Found(k)) left.Add(k); }
            if(left.Count==0) { if(s.Found(c.site)) return -1; words=c.place; return c.site; }
            int site=left[skip%left.Count]; words=Rumors[site]; return site;
        }

        static readonly Posting[] rows={Posting.Story,Posting.Field,Posting.Barn};
        // An order they have put up themselves, whether or not you have taken it.
        public static bool Owes(RanchState s,int who,out Posting row)
        {
            foreach(bool taken in new[]{true,false}) foreach(var r in rows)
                if(!s.Paid(r) && s.Offer(r)!=null && s.Offer(r).who==who && s.Signed(r)==taken) { row=r; return true; }
            row=default; return false;
        }
        // Something of yours that can be handed over in the building you are in, whoever minds the counter.
        public static bool Ready(RanchState s,int lot,out Posting row)
        {
            foreach(var r in rows)
            {
                if(!s.Signed(r) || s.Paid(r)) continue; var o=s.Offer(r);
                if(lot==Town.Index(o.destination) && o.Door.Open(s.minutes) && s.InStock(o)>=o.quantity) { row=r; return true; }
            }
            row=default; return false;
        }
        public static string Terms(RanchState s,Posting row)
        {
            var o=s.Offer(row);
            return o.Goods+" × "+o.quantity+"    /    "+(o.item==Tool.None?"In loft ":"In pack ")+s.InStock(o)+"    /    Pays $"+s.Payment(row)+"    /    "+(row==Posting.Story?"No deadline":s.Signed(row)?"Due day "+s.Due(row):"Four days");
        }

        // What they say about work. The row is set when it is theirs to give, and door when they can point you to somebody.
        public static string Work(RanchState s,int who,out Posting? offer,out TownOrder lead)
        {
            offer=null; lead=null;
            if(Owes(s,who,out var row))
            {
                var o=s.Offer(row); int short_=o.quantity-s.InStock(o);
                if(!s.Signed(row)) { offer=row; return o.note; }
                lead=o; return short_>0?"You've already said you'd help me. "+(row==Posting.Story?"Take your time, I'm not going anywhere.":"Day "+s.Due(row)+" at the latest, if you can."):"You have it all? Bring it along to "+Lower(o.Door.name)+" and we'll settle up.";
            }
            foreach(var r in new[]{rows[who%3],rows[(who+1)%3],rows[(who+2)%3]})
                if(!s.Paid(r) && !s.Signed(r) && s.Offer(r)!=null) { lead=s.Offer(r); return All[who].work+" "+lead.Customer+" is after some help right now."; }
            return All[who].work;
        }

        // Where somebody trades, and what you would ask them.
        public static Kind? Shop(int who) => who switch {Ada=>Kind.Cafe,Lottie=>Kind.Saloon,Amos or Clara=>Kind.Store,Elias=>Kind.Carpenter,Ruth=>Kind.Smithy,Wes or Hattie=>Kind.Stable,Mei=>Kind.Tailor,_=>(Kind?)null};
        static string Wares(int who) => who switch {Ada=>"What's cooking?",Lottie=>"What are you pouring?",Elias=>"I need some building done.",Ruth=>"Can you put an edge on my tools?",Wes or Hattie=>"Let me see your horses.",Mei=>"I could use some new clothes.",_=>"Let me take a look at your wares."};
        public static string ShopHours(int who) => who switch {
            Ada=>"Kitchen's open from six until half past eight. Come and sit down.",Lottie=>"I open the Spur at eleven and close when they fall over. Come by the bar.",
            Amos=>"Come by the store. I open at six and close at eight.",Clara=>"Amos is at the counter from six until eight. He'll see to you.",
            Elias=>"I do business at the shop. Eight in the morning until six.",Ruth=>"I don't carry the anvil about with me. Come to the forge, eight to six.",
            Mei=>"Come by the shop between half past eight and half past five. I have a looking glass there.",
            _=>"Come to the livery gate between eight in the morning and eight at night, and I'll walk them out for you."};

        // The four things worth asking just now.
        public static List<Reply> Menu(RanchState s,int who,int lot,bool askedNews)
        {
            var list=new List<Reply>(Most); bool brought=Ready(s,lot,out var row);
            if(brought) { var o=s.Offer(row); list.Add(new(Ask.Deliver,o.who==who?"I've brought what you asked for.":"I've a delivery here for "+o.Customer+".",row)); }
            if(Shop(who).HasValue || who==Percival) list.Add(new(Ask.Wares,Wares(who)));
            else if(who==Walter) list.Add(new(Ask.Trains,"When is the next train?"));
            else if(who==Josiah && s.bounty>0) list.Add(new(Ask.Bounty,"I've come about the bounty."));
            else if(who==Doc && s.health<10) list.Add(new(Ask.Doctor,"Can you patch me up?    $"+s.DoctorBill));
            int heard=s.Heard(who);
            list.Add(new(Ask.Life,heard==0?All[who].ask:heard==1?"Tell me more about that.":heard==2?"Is there more to it?":"Tell me that story again."));
            // With less room to talk, news and places take turns.
            bool both=Most-list.Count-(brought?0:1)>=2;
            if(both || !askedNews) list.Add(new(Ask.News,askedNews?"What else is going on?":"What's the news around here?"));
            if(!brought) list.Add(new(Ask.Work,!Owes(s,who,out var mine)?who==24 || who==25?"Is there anything you need?":"Know of any work going?":s.Signed(mine)?"About that order of yours.":"I saw your notice. What do you need?"));
            if(both || askedNews) list.Add(new(Ask.Places,"Anywhere worth riding out to?"));
            return list;
        }
        public static string Lower(string name) => name.StartsWith("The ")?"the"+name.Substring(3):name.EndsWith("Kitchen") || name.Contains("Gazette")?name:"the "+(name.StartsWith("Lucky") || name.StartsWith("Grand")?name:name.ToLowerInvariant());
    }
}
