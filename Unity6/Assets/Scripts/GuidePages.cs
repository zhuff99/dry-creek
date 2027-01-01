using System;
using UnityEngine;

namespace DryCreek
{
    // What the field guide says. One tab for each part of the game, one Spread for each pair of facing pages.
    public partial class RanchGame
    {
        static readonly (string name,Color color)[] Tabs={
            ("Start here",new(.52f,.15f,.11f)),("Controls",new(.62f,.32f,.12f)),("Farming",new(.33f,.42f,.17f)),("Clearing",new(.42f,.29f,.17f)),
            ("Building",new(.63f,.42f,.14f)),("Animals",new(.55f,.24f,.17f)),("Goods",new(.35f,.35f,.19f)),("Horse",new(.46f,.27f,.14f)),
            ("Town",new(.18f,.36f,.38f)),("Country",new(.57f,.33f,.22f)),("Danger",new(.40f,.11f,.13f)),("Seasons",new(.23f,.31f,.42f))};

        (int tab,Action left,Action right)[] Spreads => spreads??=new (int,Action,Action)[]{
            (0,Frontispiece,FirstDay),(0,Goals,LaterGoals),
            (1,KeysFoot,KeysWork),(1,KeysBuild,KeysOther),
            (2,Crops,CropTable),
            (3,Trees,Rocks),(3,Smith,Giants),
            (4,Build,Ranchyard),(4,Trade,HomePlace),
            (5,BarnPage,Pasture_),
            (6,GoodsPage,GoodsTable),(6,CookingPage,CookbookPage),
            (7,HorseBuy,HorseCare),
            (8,TownPage,TownPeople),(8,TownDoors,TownLife),(8,DiningPage,TrailFoodPage),(8,BoardPage,JournalPage),
            (9,Trails,Places),(9,WildThings,WildSigns),
            (10,Nights,Gunplay),
            (11,DayPage,YearPage),(11,WeatherPage,RainPage)};
        (int tab,Action left,Action right)[] spreads;

        void Frontispiece()
        {
            Ink(cx,cy+2,TextW,"DRY CREEK",46,Oxblood,serif,true,TextAnchor.MiddleCenter); cy+=66;
            Ink(cx,cy,TextW,"The Rancher's Field Guide",21,Sepia,hand,true,TextAnchor.MiddleCenter); cy+=42; Rule(); cy+=16;
            Plate("house",cx+30,cy-4,TextW-60); cy+=294;
            Ink(cx,cy-8,TextW,"Crops, stock, tools and trails",17,Faded,hand,false,TextAnchor.MiddleCenter); cy+=32;
            Tip("Pick a tab on the right to look something up. The game waits while the book is open.");
        }

        void FirstDay()
        {
            Heading("Your first day");
            Step(1,"<b>Pick ripe crops</b> south of the house. Look down or hold Alt to point, then left click.");
            Step(2,"<b>Till bare ground.</b> Press 1 for the hoe and left click.");
            Step(3,"<b>Sow a seed.</b> Select seeds with 3 or 4 and click the tilled soil.");
            Step(4,"<b>Water it</b> once a day with the watering can. Fill the can at the creek or the pond with E.");
            Step(5,"<b>Ship your harvest.</b> Press Shift + E at the crate by the house. The money comes in the morning.");
            Step(6,"<b>Go to bed after 8 PM.</b> Press E at the porch, then E at the bed. Sleeping is what saves the game.");
            Tip("Hold <b>T</b> to hurry the day along when your chores are done.");
        }

        void Goals()
        {
            Heading("Finding your feet");
            string[,] t={{"Pick your first crops","Left click the ripe corn and beans."},{"Plant something new","Till, sow and water a fresh plot."},{"Ship a harvest","Shift + E at the crate by the house."},
                {"Sleep in your own bed","After 8 PM. This saves the game."},{"Build something","Press B on the ranch."},{"Buy a hammer","$120 from Amos at the general store."},
                {"Repair the well","$250, 8 wood and 10 stone. See Elias in town."},{"Buy a horse","$240 at the livery in town."}};
            for(int i=0;i<8;i++) Check(state.Goal(i),t[i,0],t[i,1]);
        }

        void LaterGoals()
        {
            Heading("Making a living");
            string[,] t={{"Raise a barn","18 wood and 6 stone. See Animals."},{"Bring home an animal","A chick costs $25 and a calf $65."},{"Forge a better tool","Ruth Reed, the blacksmith. See Clearing."},
                {"Find five places","Ride the trails. See Country."},{"Put up a trade building","A dairy, mill, smokehouse or workshop."},{"Store hay for winter","Seven portions for every animal."},
                {"Improve the farmhouse","14 wood and 8 stone. Adds a cellar."},{"Find every place there is","Eleven in all."}};
            for(int i=0;i<8;i++) Check(state.Goal(i+8),t[i,0],t[i,1]);
        }

        void KeysFoot()
        {
            Heading("Getting around");
            Keys("W A S D","Jog relative to the camera"); Keys("Ctrl","Switch between a jog and a walk"); Keys("Shift","Hold to run while breath lasts");
            Keys("Space","Jump, or climb a low ledge");
            Keys("E","Use a door, well, crate or bed");
            Keys("Tab","Open your pack. You can still walk."); Keys("M","Map. Tab switches maps.");
            Keys("Mouse","Look around outdoors"); Keys("Alt","Hold for the pointer");
            Keys("F5, F9","Switch camera views, or take a picture");
            Keys("Wheel, C","Zoom, or center the camera");
            Keys("T","Hold to hurry time along"); Keys("H","This book"); Keys("Esc","Settings, or close what is open");
        }

        void KeysWork()
        {
            Heading("Working and carrying");
            Keys("1 to 9","Choose a tool or seed from the bar");
            Keys("Left_click","Work what the crosshair is on. Look down for the soil at your feet.");
            Keys("Shift + Left_click","Hoe, sow, water or mow three plots in a row",190);
            Keys("Right_click","With the hoe: turn empty tilled soil back into bare ground");
            Keys("E","At the crate: ship what you're holding"); Keys("Shift + E","At the crate: ship the whole harvest");
            Title2("In your pack");
            Keys("Drag","Move or swap things. The bright row is your bar.");
            Keys("Shift + Drag","Split a stack");
            Point("Drag clothes onto yourself to wear them. Drag them off to change.");
            Point("Drop a thing outside the pack to leave it behind. Come back to pick it up.");
        }

        void KeysBuild()
        {
            Heading("Building mode");
            Keys("B","Start or stop building. You need a saw, and time stands still.");
            Keys("W A S D","Move the view"); Keys("Q or E","Turn the view"); Keys("Wheel","Zoom");
            Keys("Left_click","Pick a plan, then place it. Drag for paths and fences."); Keys("R","Turn the building before you place it");
            Keys("Right_click","Cancel");
            Tip("Green means it fits. Red means something is in the way. The words by the pointer tell you what.");
            Title2("Without building mode");
            Point("Hold the <b>saw</b> and right click for a quick list of plans. <b>X</b> takes down what you point at.");
        }

        void KeysOther()
        {
            Heading("Horse, barn and gun");
            Title2("Horse");
            Keys("E","Ride, get down, or hitch at a rail"); Keys("Shift","Hold to gallop"); Keys("Z","Whistle"); Keys("F","Feed, water and brush");
            Title2("Barn");
            Keys("F or R or G","Feed, water, gather",174); Keys("L","Ledger: buy, name and sell"); Keys("P","Send the herd out or call it in");
            Title2("Revolver");
            Keys("Q","Draw or holster"); Keys("Right_mouse","Hold to aim, then left click to fire"); Keys("R","Reload");
        }

        void Crops()
        {
            Heading("Growing a crop");
            Row(108,("soil","1. Till"),("seeded","2. Sow and water"),("sprout","3. Water daily"));
            Step(1,"Till bare ground with the <b>hoe</b>.");
            Step(2,"Click the soil with <b>seeds</b> in hand.");
            Step(3,"Water every plot <b>once a day</b>. A crop grows overnight, and only if its soil is wet.");
            Step(4,"Pick ripe corn and beans with anything in hand. Cut hay with the <b>scythe</b>.");
            Tip("Two dry nights and a crop is in trouble. A third kills it. A ripe crop can wait as long as you like.");
        }

        void CropTable()
        {
            Heading("What to plant");
            Entry("corn","Corn","Seed $12","Water it 4 days. Gives 1 or 2 ears worth $30 each. Plant again after picking.",84);
            Entry("beans","Beans","Seed $8","Water it 3 days. Gives 2 or 3 worth $10 each, then grows back after 2 more waterings.",84);
            Entry("hay","Hay","Seed $4","Water it 3 days. Gives 4 portions of feed, stored right away. Won't grow in winter.",84);
            Title2("Water");
            Point("The can holds 20. Fill it with <b>E</b> at the creek, the pond or a repaired well.");
            Point("The well by the house is broken. Elias in town will repair it.");
            Tip("Coyotes eat crops at night. Fence your field with a gate to walk through.");
        }

        string Yield(Obstacle o) { var k=Growth.Of(o); return k.count+" "+RanchState.Names[(int)k.gives].ToLower(); }
        void Kinds(float size,params Obstacle[] kinds)
        {
            foreach(var o in kinds)
            {
                var k=Growth.Of(o); bool able=state.Able(o);
                Entry(o.ToString(),k.name,Yield(o),(k.level==1?"Any ":Growth.Edges[k.level]+" ")+RanchState.Names[(int)k.tool].ToLower()+(able?"":"    /    you need a better one"),size);
            }
        }

        void Trees()
        {
            Heading("Trees and brush");
            Para("Clear land to make room for crops and buildings. Hold left click with the right tool.");
            Kinds(46,Obstacle.Sapling,Obstacle.Aspen,Obstacle.Oak,Obstacle.Pine,Obstacle.Snag,Obstacle.Stump,Obstacle.Elder,Obstacle.Giant);
        }

        void Rocks()
        {
            Heading("Rocks and scrub");
            Kinds(46,Obstacle.Rubble,Obstacle.Stone,Obstacle.Slab,Obstacle.Boulder,Obstacle.Outcrop,Obstacle.Brush,Obstacle.Pear,Obstacle.Thicket);
            Para("Cleared land stays clear. Wood, stone and fiber go into your pack.");
        }

        void Smith()
        {
            Heading("Better tools");
            Para("Your tools start out worn. <b>Ruth Reed</b>, the blacksmith on Main Street, can forge them into something better.");
            foreach(var t in new[]{Tool.Axe,Tool.Pick,Tool.Scythe})
                for(int level=2;level<=RanchState.BestLevel(t);level++)
                {
                    var c=RanchState.Forge(t,level); bool have=state.Level(t)>=level;
                    string opens=""; for(int k=1;k<Growth.Count;k++) { var g=Growth.Of((Obstacle)k); if(g.tool==t && g.level==level) opens+=(opens==""?"":", ")+g.name.ToLower(); }
                    float at=cy; var was=plates.TryGetValue("tool",out var old)?old:null; plates["tool"]=Icon(t,level);
                    Entry("tool",Growth.Edges[level]+" "+RanchState.Names[(int)t].ToLower(),have?"Yours":"$"+c.cash,(have?"":c.wood+" wood and "+c.stone+" stone. ")+"Clears: "+opens+".",56);
                    plates["tool"]=was;
                }
            Tip("Bring the old tool, the money and the materials with you. She is open from 8 AM to 6 PM.");
        }

        void Giants()
        {
            Heading("Room to grow");
            Row(152,("Giant","Giant cottonwood"),("Outcrop","Rock outcrop"));
            Para("These two hold <b>the nine tiles around them</b>. Nothing can be planted or built there until they come down, and it takes steel.");
            Para("Each one leaves a pile of wood or stone. Rock outcrops hide a gold nugget as well.");
            Title2("Finding what you can clear");
            Point("Press <b>M</b> for the survey map. Dark marks need a better tool.");
            Point("Better tools also clear small things faster.");
        }

        void Build()
        {
            Heading("Putting up a building");
            Step(1,"Carry a <b>saw</b> and enough wood and stone. You start with a saw.");
            Step(2,"Clear the ground. Trees, rocks, crops and tilled soil are all in the way.");
            Step(3,"Press <b>B</b>, pick a plan and point at the ground.");
            Step(4,"Turn it with <b>R</b>. Click when it shows green.");
            Title2("Changing your mind");
            Point("<b>Move</b> is free, and everything inside comes along.");
            Point("<b>Paint</b> changes the color.");
            Point("<b>Reclaim</b> takes it down and returns the usable wood and stone.");
            Tip("With a hammer, click a damaged piece to mend it. Each point takes one wood.");
        }

        void Plan(Piece p,string note,float size=50)
        {
            var i=Plans.Info(p); Entry(p.ToString(),i.name,i.wood+" wood"+(i.stone>0?", "+i.stone+" stone":""),note,size);
        }

        void Ranchyard()
        {
            Heading("Around the ranch");
            Plan(Piece.Fence,"Keeps coyotes off crops and stock in."); Plan(Piece.Gate,"You can walk through. Animals can't.");
            Plan(Piece.Lantern,"Lights the yard after dark."); Plan(Piece.Shed,"Opens your cabin chest from the field.");
            Plan(Piece.Barn,"Room for three cows and three hens."); Plan(Piece.Silo,"Feeds the herd each dawn from stored hay.");
            Plan(Piece.Trough,"Fill it with E. Waters the herd at dawn."); Plan(Piece.Hitch,"Somewhere to tie your horse.");
        }

        void Trade()
        {
            Heading("Trade buildings");
            Para("Each one turns what you raise into something worth more. See <b>Goods</b> for the recipes.");
            Plan(Piece.Dairy,"Butter and cheese from milk."); Plan(Piece.Mill,"Cornmeal from corn."); Plan(Piece.Smokehouse,"Smoked meat.");
            Plan(Piece.Cannery,"Bean preserves and pickled eggs."); Plan(Piece.Workshop,"Garden benches and rose arbors.");
            Title2("Making the place pretty");
            Point("<b>Yard</b> has dirt, stone and plank paths, flower beds, benches and arbors.");
        }

        void HomePlace()
        {
            Heading("The farmhouse");
            Plate("house",cx+126,cy-14,146); cy+=128;
            Para("In building mode, <b>Home</b> changes the roof color. For <b>14 wood and 8 stone</b> it adds porch rails, planters, a window upstairs and a cheese cellar.");
            Title2("Inside");
            Point("The <b>chest</b> under the window holds what you can't carry.");
            Point("The <b>bed</b> saves the game. You can sleep from 8 PM.");
            Point("The <b>cellar hatch</b> is near the bed, once you have built it.");
            Tip("Damage to the house lets in a draft. Each point costs you 5 energy every morning until it is mended.");
        }

        void BarnPage()
        {
            Heading("Raising animals");
            Row(116,("Barn","18 wood, 6 stone"),("cow","Calf $65"),("hen","Chick $25"));
            Step(1,"Clear 5 by 4 tiles and build a <b>barn</b>.");
            Step(2,"Go in and press <b>L</b> to buy animals.");
            Step(3,"Every day, <b>F</b> feeds them and <b>R</b> waters them. Each needs one of both.");
            Step(4,"Press <b>G</b> to gather milk and eggs.");
            Point("Chicks grow up in 2 days, calves in 3.");
            Point("Pet them with <b>E</b>. A well-loved animal gives twice as much.");
        }

        void Pasture_()
        {
            Heading("Feed and pasture");
            Title2("What they eat");
            Point("Hay, or fiber cut from brush. The ledger also sells fiber, 5 for $10.");
            Point("A day without food or water and they stop growing and giving.");
            Title2("Letting them graze");
            Step(1,"Clear 7 by 6 tiles and place a <b>Pasture</b> for 23 wood. It comes with a gate.");
            Step(2,"Press <b>P</b> at the gate to send them out. They will go out by themselves every morning.");
            Step(3,"Grazing feeds them. You still bring the water. They are back in the barn by 6 PM.");
            Tip("Milk is worth $24 and eggs $10. A dairy makes milk worth more.");
        }

        void GoodsPage()
        {
            Heading("Making goods");
            Row(116,("Dairy","Dairy"),("Mill","Corn mill"),("Smokehouse","Smokehouse"));
            Step(1,"Build one of the <b>trade buildings</b>.");
            Step(2,"Press <b>E</b> beside it and click a recipe. Shift + click makes up to five.");
            Step(3,"Go about your day. Work carries on while you're away and overnight.");
            Step(4,"Come back, press <b>E</b> and collect.");
            Tip("Sell goods to Amos for cash right away, or ship them at the crate and get paid in the morning.");
        }

        void CookingPage()
        {
            Heading("At the hearth");
            Step(1,"Pick an ear of corn or harvest beans south of the cabin. Leave your seed packets for planting.");
            Step(2,"Press <b>E</b> by the fire or <b>K</b> anywhere in your cabin. Pick a recipe. The clock waits while you read.");
            Step(3,"Use the chest option to top up ingredients from storage. Your backpack is used first.");
            Step(4,"Choose <b>Cook & eat</b> for one serving with leftovers packed, or <b>Cook & pack</b> to keep the entire batch.");
            Para("For cornbread and hotcakes, grind corn at the mill. Churn butter and make cheese at the dairy.");
            Tip("Right-click a serving in your pack to eat. To sell it, visit Amos or ship that stack at the crate. Bulk shipping leaves meals in your pack.");
        }

        void CookbookPage()
        {
            Heading("Family recipes");
            foreach(var r in KitchenRecipe.All)
            {
                string food=string.Join(" + ",Array.ConvertAll(r.ingredients,p=>(p.count>1?p.count+" ":"")+state.Title(p.item).ToLower()+(p.item==Tool.Egg && p.count>1?"s":"")));
                Entry("#"+r.dish,r.Name,r.minutes+" min",food+"    /    "+r.portions+(r.portions==1?" serving":" servings"),45);
            }
        }

        void GoodsTable()
        {
            Heading("Recipes");
            float[] at={0,.31f,.75f,.88f};
            Line(at,Oxblood,true,"Product","Made from","Hours","Sells");
            foreach(var r in Recipe.All)
                Line(at,Sepia,false,RanchState.Names[(int)r.product],r.amount+" "+RanchState.Names[(int)r.input].ToLower()+(r.input==Tool.Egg?"s":"")+(r.extra==Tool.None?"":" + "+r.second+" "+RanchState.Names[(int)r.extra].ToLower()),(r.minutes/60).ToString(),"$"+RanchState.Price(r.product));
            cy+=8; Title2("As it comes");
            float[] two={0,.28f,.5f,.82f};
            Line(two,Sepia,false,"Ear of corn","$"+RanchState.Price(Tool.Ear),"Coyote pelt","$"+RanchState.Price(Tool.Pelt));
            Line(two,Sepia,false,"Beans","$"+RanchState.Price(Tool.Pintos),"Snake meat","$"+RanchState.Price(Tool.Meat));
            Line(two,Sepia,false,"Milk","$"+RanchState.Price(Tool.Milk),"Gold nugget","$"+RanchState.Price(Tool.Nugget));
            Line(two,Sepia,false,"Egg","$"+RanchState.Price(Tool.Egg),"Wood, stone","$"+RanchState.Price(Tool.Wood)+", $"+RanchState.Price(Tool.Stone));
        }

        void HorseBuy()
        {
            Heading("Your horse");
            Plate("horse",cx+86,cy-16,226); cy+=202;
            Para("The <b>livery corral</b> on Main Street sells a saddled horse for <b>$240</b>, from 8 AM to 8 PM. You choose the coat and the name.");
            Keys("E","Ride, or get down"); Keys("Shift","Hold to gallop until its breath runs out"); Keys("Z","Whistle. It hears you from 130 paces.");
            Tip("Riding costs you no energy. It is much the quickest way to town.");
        }

        void HorseCare()
        {
            Heading("Looking after it");
            Para("Once a day, stand beside your horse and press <b>F</b>. That does all three:");
            Point("One portion of <b>hay</b> or fiber"); Point("One measure of <b>water</b> from your can"); Point("A good <b>brushing</b>");
            Para("Do it every day and the two of you grow closer. A closer horse gallops longer.");
            Para("Miss the food or the water and it won't gallop the next day.");
            Title2("Leaving it somewhere");
            Point("Press <b>E</b> beside a rail to hitch it. A loose horse wanders.");
            Point("Don't fire a gun near a loose horse. It will bolt.");
            Point("It walks home by itself every night.");
        }

        void TownPage()
        {
            Heading("Town of Dry Creek");
            Para("Follow the road out of the east gate, over the bridge and past Halfway Station. It is about 500 paces.");
            Entry("amos","General store","6 AM to 8 PM","Amos Pruitt sells seeds, tools and rounds, and buys nearly everything you make.",78);
            Entry("elias","Carpenter","8 AM to 6 PM","Elias Boone repairs the well, and mends all your damage overnight for $5 a point.",78);
            Entry("ruth","Blacksmith","8 AM to 6 PM","Ruth Reed forges iron and steel tools. See Clearing.",78);
            Entry("horse","Livery corral","8 AM to 8 PM","Horses for sale, saddle included. By the red stable on the south side.",78);
        }

        void TownPeople()
        {
            Heading("Doing business");
            float[] at={0,.42f,.62f};
            Line(at,Oxblood,true,"Amos sells","Price","Good for");
            Line(at,Sepia,false,"Corn seeds","$12","Growing"); Line(at,Sepia,false,"Bean seeds","$8","Growing"); Line(at,Sepia,false,"Hay seeds","$4","Animal feed");
            Line(at,Sepia,false,"Revolver rounds","$2 each","Coyotes, snakes"); Line(at,Sepia,false,"Hammer","$120","Mending"); Line(at,Sepia,false,"Saw","$120","Building");
            cy+=8;
            Point("Shift + click buys ten at once.");
            Point("Choose <b>Sell</b> to trade your goods for cash on the spot.");
            Point("Holster your gun with <b>Q</b> before you go in.");
            Point("<b>Li Mei</b>, the tailor, sells hats, coats, boots and gun belts. Point at one to see it on you.");
        }

        void TownDoors()
        {
            Heading("Behind every door");
            Para("Press <b>E</b> at a door to step inside. The hotel, the church and the sheriff's office never lock.");
            float[] at={0,.58f};
            Line(at,Oxblood,true,"Main Street","Open");
            foreach(var kind in new[]{Kind.Cafe,Kind.Saloon,Kind.Bank,Kind.Barber,Kind.Doctor,Kind.Gazette,Kind.Land,Kind.Tailor,Kind.Undertaker,Kind.Feed,Kind.School,Kind.Depot})
            {
                var l=Town.Lots[Town.Index(kind)]; Line(at,Sepia,false,l.name,ClockTime(l.Hours.from)+" to "+ClockTime(Mathf.Min(l.Hours.to,1440+120)));
            }
            cy+=8;
            Point("Call on people at home while they are up.");
        }

        void DiningPage()
        {
            Heading("Supper in town");
            Para("Press <b>E</b> at the counter or <b>N</b> anywhere inside. Click a dish or drink to pay and enjoy it on the spot.");
            Point("<b>Finch's Kitchen</b> serves cornbread, eggs and pot roast from 6 AM to 8:30 PM.");
            Point("<b>Lucky Spur Saloon</b> serves chili, brisket and sarsaparilla from 11 AM to 2 AM.");
            Point("Well water is free at both counters. Press <b>E</b> at the town well or your repaired ranch well for a drink and a refill.");
            Tip("Shift + E talks to a neighbor at the counter. Use J to deliver a town order.");
        }

        void TrailFoodPage()
        {
            Heading("On the trail");
            Para("Keep the food and water bars up. Work makes you hungry and thirsty. Summer and dust storms dry you out faster.");
            Entry("#Lunch","Trail lunch","$11","A parcel for the road. Restores 45 food and 5 water.",70);
            Entry("#Lemonade","Bottled lemonade","$5","Restores 60 water. Both counters pack provisions.",70);
            Point("Open your pack with <b>Tab</b>. Right-click one portion to use it. Try corn, milk, cheese, smoked meat or preserves.");
            Tip("Below 25%, energy returns more slowly. Breakfast brings each bar up to at least 40% at dawn.");
        }

        void BoardPage()
        {
            Heading("Work for the ranch");
            Para("Ride east into Dry Creek. Dismount by the sheriff's office at the west end of Main Street. Press <b>E</b> at the notice board to sign for work.");
            Title2("A word from Ada");
            Para("Start with two measures of harvested beans for Ada Finch. Her supper can wait as long as you need. She'll introduce you to the next customer.");
            Point("Each of the three story deliveries adds $5 to all future field and barn orders.");
            Point("Press <b>J</b> anywhere to preview the board or mark the way there.");
        }

        void JournalPage()
        {
            Heading("Making a delivery");
            Para("Daily notices change at dawn. Once you sign, the order is yours for four days, including the day you signed.");
            Point("Check the amount in your pack with <b>J</b>. Hay comes straight from the loft. Leave enough for winter.");
            Point("Goods are yours until delivery. Anything you ship or sell will no longer count.");
            Point("Use <b>Mark door</b> to find the building. Go inside during opening hours, press <b>J</b> and choose <b>Deliver</b> for cash.");
            Point("A missed order costs nothing. A new one appears the next morning.");
        }

        void TownLife()
        {
            Heading("Folks and trains");
            Para("Thirty-two people live here, and a dog named Biscuit. They keep shop, eat, visit, sit in the saloon and sleep in their own beds.");
            Point("Press <b>E</b> to talk, then <b>1</b> to <b>4</b> to answer. Ask for news, work, wares or places to ride.");
            Point("Finch's Kitchen fills up at noon, the saloon after supper.");
            Point("On the seventh day of a season most of the town is in church at nine.");
            Title2("The Dry Creek & Western");
            float[] at={0,.38f,.66f};
            Line(at,Oxblood,true,"Train","Arrives","Leaves");
            Line(at,Sepia,false,"Westbound","9:30 AM","10:30 AM"); Line(at,Sepia,false,"Eastbound","4:30 PM","5:30 PM"); Line(at,Sepia,false,"Freight","10 PM","No stop");
            cy+=8;
            Point("The depot is at the east end of Main Street. Stay off the rails.");
        }

        void Trails()
        {
            Heading("Out in the country");
            Row(116,("site"+Country.Flats,"Silver Flats"),("site"+Country.Camp,"Gus's camp"),("site"+Country.Station,"Halfway Station"));
            Para("Between the ranch and town there are <b>"+Country.Sites.Length+" places</b> to find. Leave the road where you see a signpost.");
            Point("Ride close to a place to add it to your map.");
            Point("Trunks, crates and barrels can be searched. Most fill up again after some days.");
            Point("Read a <b>treasure map</b> from your pack, then dig at the red X with a hoe or a pickaxe.");
            Point("The view from <b>Lookout Hill</b> marks them all.");
            Point("On the map, click to set a marker and follow it.");
            Point("You can wade the creek anywhere, slowly.");
        }

        void Places()
        {
            Heading("Places found   "+state.FoundCount+" of "+Country.Sites.Length);
            string[] about={"South of the road, just past the ranch.","Where the road crosses the creek.","An old homestead north of the ranch road.","On the road, half way to town.","South along the creek. Pan for gold here daily.",
                "Deep in the hills to the south.","South of the road, short of town.","North of Halfway. Soak once a day to feel new.","On the north trail, past the creek.","On the rise north-west of town.","Off the road, north and east of Halfway.","North of the road before Halfway. Plenty left behind.","East of the tracks, south of the road. Armed men.","A silver mine, half way to town. Bring a pickaxe."};
            float row=Mathf.Min(42,470f/about.Length);
            for(int i=0;i<Country.Sites.Length;i++)
            {
                bool seen=state.Found(i);
                Fill(new Rect(cx,cy+3,17,17),Sepia); Fill(new Rect(cx+1.5f,cy+4.5f,14,14),new Color(.98f,.93f,.81f));
                if(seen) Ink(cx-1,cy-6,22,"✓",22,Moss,sans,true,TextAnchor.MiddleCenter);
                Ink(cx+28,cy-4,TextW,seen || state.surveyed?Country.Sites[i].name:"Not found yet",16,seen?Moss:Sepia,hand,true);
                Ink(cx+28,cy+15,TextW-28,about[i],14,Faded,hand); cy+=row;
            }
        }

        void Nights()
        {
            Heading("After dark");
            Entry("coyote","Coyotes","From 10 PM","Three of them come for your crops and your front door. Two shots each. A pelt sells for $35.",96);
            Entry("rattler","Rattlesnakes","All day","It rattles before it bites. Back away and it leaves you be. Look out for them in the rocks.",96);
            Title2("Keeping safe");
            Point("<b>Go to bed.</b> If you sleep before 10 PM the coyotes never come.");
            Point("<b>Fence the field.</b> Coyotes can't use a gate.");
            Point("A bite costs 2 of your 10 health. You heal overnight, or in the Hot Spring.");
            Tip("Stay up until 2 AM and you pass out, which costs a tenth of your cash. Run out of health and you wake at the doctor's, who sends a bill.");
        }

        void Gunplay()
        {
            Heading("Using the revolver");
            Plate("revolver",cx+104,cy-26,190); cy+=132;
            Step(1,"Press <b>Q</b> to draw it.");
            Step(2,"Hold <b>right click</b> to aim. <b>X</b> swaps shoulders in third person.");
            Step(3,"<b>Left click</b> to fire.");
            Step(4,"Press <b>R</b> to reload. It holds six, and you can fire before it is full.");
            Point("Stand still and hold <b>Shift</b> to steady your aim. It costs breath. Headshots count double.");
            Point("Pronghorn give 2 meat, but a gunshot scatters them.");
            Point("Practice on the bottles west of the house.");
            Tip("Your gun stays quiet in town.");
        }

        void DayPage()
        {
            Heading("A day's work");
            float[] at={0,.30f};
            Line(at,Sepia,false,"6 AM","You wake up. The store opens."); Line(at,Sepia,false,"8 AM","Carpenter, smith and livery open."); Line(at,Sepia,false,"6 PM","They close. The herd comes in.");
            Line(at,Sepia,false,"8 PM","The store closes. You can sleep."); Line(at,Sepia,false,"10 PM","Coyotes."); Line(at,Sepia,false,"2 AM","You pass out where you stand.");
            Title2("Energy");
            Point("Work uses it up. It comes back when you stop for a moment.");
            Point("The <b>white mark</b> on the bar is the most you can get back to. Hard work lowers it until you sleep.");
            Point("Walking, running, riding and shooting are free.");
        }

        void WildThings()
        {
            Heading("Wild things");
            Row(104,("quail","Quail"),("prairie dog","Prairie dog"),("rabbit","Cottontail"));
            Para("Birds, bugs and small game live all over the country. Leave them be or watch them. They do no harm to your crops.");
            Point("Birds fly up when you come close. <b>Walk</b>, and you can get nearer than at a run.");
            Point("Prairie dogs stand guard at their burrows. They bark and dive when you walk up. Wait a little way off and they come back.");
            Point("Trout jump in the creek and in your pond. <b>To fish</b>, buy a rod at the store and click on water. When the float goes under, click. Hold to wind in. Let go while the fish runs, or the line snaps.");
            Point("Fish bite best in the early morning, in the evening and in the rain. Big ones lie below the falls at the spring.");
        }

        void WildSigns()
        {
            Heading("What you see and hear");
            Point("A gunshot puts up every bird for a long way round.");
            Point("Butterflies come out on fair days, moths and fireflies after dark.");
            Point("Birds sing most at dawn. Crickets, owls and far coyotes belong to the night, and frogs to the water.");
            Point("Gusts lay the grass over as they cross the prairie.");
            cy+=6; Title2("Through the year");
            Point("Wildflowers are thickest in spring and thin out by fall.");
            Point("In winter the bugs are gone and most small birds with them. Ravens and magpies stay.");
        }

        void WeatherPage()
        {
            Heading("Watching the sky");
            Para("Press <b>V</b> or click the weather under your money to see today and tomorrow. The clock stops while you read.");
            Point("Look for a change at 6 AM, 10 AM, 2 PM, 6 PM and 10 PM. A front can stay for several hours.");
            Point("Expect showers in spring, dust on hot summer afternoons, mist on fall mornings and snow in winter.");
            Point("When thunder rolls over the hills, watch the windmills and the cottonwoods.");
        }

        void RainPage()
        {
            Heading("A day off watering");
            Para("Rain and thunderstorms water every tilled plot on your ranch. You can be in town or indoors when the clouds open.");
            Point("Soil stays wet until morning. Till new ground while it rains and it will be wet too.");
            Point("A shower saves thirsty crops and uses no water from the can. A crop grows at most once a night.");
            Point("Snow, dust and fog leave the soil dry. Keep watering corn and beans through winter.");
        }

        void YearPage()
        {
            Heading("The seasons");
            Para("Each season lasts <b>seven days</b>. It is now <b>"+state.Season.ToLower()+", day "+state.SeasonDay+"</b>.");
            float[] at={0,.24f};
            Line(at,Sepia,false,"Spring","Plant hay early."); Line(at,Sepia,false,"Summer","Let the herd graze."); Line(at,Sepia,false,"Fall","Cut and store hay for winter."); Line(at,Sepia,false,"Winter","No grazing and no new hay.");
            cy+=8; Title2("Getting ready for winter");
            Point("Corn and beans still grow in the snow.");
            Point("Store <b>7 hay for each animal</b>, your horse too.");
            Point("One plot of hay gives 4, so two plots see one animal through.");
            Tip("You have <b>"+state.hay+"</b> hay stored. "+(state.Mouths==0?"You have no animals to feed yet.":"Your animals need <b>"+state.WinterNeed+"</b> for winter."));
        }
    }
}
