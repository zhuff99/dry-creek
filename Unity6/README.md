# Dry Creek | Horses, construction and production in Unity 6

Open `Builds/Frontier/Dry Creek.exe` on Windows. Keep the data folder and libraries beside it. Previous builds remain in `Builds/Country`, `Builds/Saddle`, `Builds/Foundry`, `Builds/Pastures`, `Builds/Stockyard`, `Builds/Range`, `Builds/Homestead` and `Builds/Windows`. The Godot project is one directory above this folder.

## Developer tools

Press **F2** on the title screen to try a fully stocked ranch with animals, a working dairy and a finished order in the mill. During play, **F2** creates a temporary copy of your current ranch. Close the panel with **F2** or **Escape** to play in test mode. Open it again and choose **Discard test** to return. **Teleport** on the panel opens the map, and one click takes you to any spot on it. While testing, Shift and click on either map does the same. Disk saving is disabled in test mode, including at dawn. Exit test mode before quitting if you want to finish a normal day and save.

- **God mode** prevents bites and restores health, stamina, food, hydration, watering can and loaded ammunition. **Infinite money** maintains a $999,999 balance. **Unlimited building** lets you build in construction mode without spending materials, kits or stamina. Reclaiming in this mode removes structures without refunding them.
- Test mode remembers its switches between visits and after closing the game: god mode, money, building, clock, production, upgrades, weather and the picture HUD. They only ever apply to the test copy.
- **Unlock all upgrades** grants the tools and furniture kits, upgrades the porch and cellar, fixes the well and repairs damage. Building plans are available from the start.
- Advance one or six hours, jump to the next morning or season, or freeze the clock. Day changes still process livestock, crops and shipments. The panel pauses play.
- Press **F9** anywhere to take a picture. It goes to **Pictures / Dry Creek** and onto the clipboard. **F2** also has a **Screenshot** button, a switch for showing the HUD in pictures, **Face the camera** for portraits, and **Open pictures**.
- The rancher and townsfolk share a skeleton, with their own builds, faces, hair, beards and period clothes. Their feet follow the terrain while they walk, look around and speak.
- Pick a weather condition in **F2** to try it immediately in your test ranch. **Auto** restores the seasonal forecast. A test shower waters the test fields only.
- Finish all orders, enable instant production, grow planted crops, fill the barn, restock seeds and ingredients or clear nearby debris. **Reset to demo ranch** replaces only the temporary test ranch.

## Field guide and settings

Press **H** for the field guide, a leather book with a tab for each part of the game: starting out, controls, farming, clearing, building, animals, goods, the horse, the town, the country, danger and the seasons. Its checklist ticks itself off as you play. The pages read prices, recipes and tool levels from the game, and the pictures are taken from the game's own models the first time the book opens. The words are in `GuidePages.cs` and the binding is in `GuideBook.cs`.

Press **Escape** for the settings: volume for everything, music and effects, camera speed and direction, full screen, vsync, text size and the length of a day. They are kept in `settings.json` beside the saves and apply to every ranch. Both menus pause the game and open from the title screen.

## Third-person travel

Outdoors, move the mouse to look around. **W** moves toward the view, **A/D** move across it, and **S** turns the rancher back toward you. The usual pace is a slow jog. Tap **Left Ctrl** to switch to a walk and back. Hold **Shift** to sprint or gallop. The wheel adjusts distance and **C** centers the camera behind the direction you're facing. Hold the right mouse button with the revolver drawn for a closer shoulder view.

Tap **Space** outdoors to jump on foot or horseback. Keep moving into the jump to clear ranch fences. On foot you can land on rocks, logs, stumps, hay bales and crates and walk around on top. If a ledge is just out of reach, jump at it and the rancher climbs up. Cliffs and steep rock are solid, and boots slide off them. A run-up gives you more distance. You can steer a little in the air. Land before using a tool, aiming, mounting or dismounting.

For chores, turn toward a plot and look down. Check the highlighted tile before using a tool. The tool bar stays on screen. Pick a slot with **1 to 9**, or hold **Alt** for a free pointer and clickable shortcuts. Opening the backpack, a menu or construction mode also frees the pointer. Indoors you get a cutaway view of the room.

Press **F5** outdoors to switch between third person and the original overhead camera. The setting is saved separately from your ranch. **Escape → Camera** also lets you choose the view, sensitivity, zoom speed and vertical inversion.

## Birds, bugs and wind

The country is alive wherever you walk or ride.

- Meadowlarks, bluebirds, goldfinches, robins, magpies, ravens, ducks and quail live around you. They fly up when you come close, and a gunshot startles all of them for about 70 paces. Vultures, a hawk, geese and ravens pass overhead.
- Cottontails, lizards, a roadrunner and prairie dog towns share the land. Trout jump in the creek and the pond.
- Butterflies, dragonflies and grasshoppers come out on fair days, moths and fireflies after dark.
- Gusts of wind bend the grass, and move leaves, dust, tumbleweeds, the washing on your line and the flags at the school and the depot.
- Grass and wildflowers grow outside your fences and change with the seasons. Your ranch stays dirt.
- Birdsong, crickets, frogs, owls and your own footsteps use the **Effects** volume in the settings.

None of it changes your crops, animals or saves. The code is in `Living.cs`, `Breezes.cs`, `Critters.cs` and `NatureSound.cs`, with `Turf.shader`, `Drift.shader` and `Country.hlsl`.

## Weather and watering

Press **V** or click the weather symbol below your money to check today and tomorrow. The forecast pauses time. Conditions can change at 6 AM, 10 AM, 2 PM, 6 PM and 10 PM. Reloading the same morning keeps the forecast. On a new ranch, the first rain arrives at 2 PM.

Rain and thunderstorms water every tilled plot, including corn, beans, hay and bare tilled soil. You can be indoors or away from the ranch. Newly tilled soil also gets wet while it rains. Water stays in the soil until dawn and counts once toward growth. No water or stamina is spent on automatic watering.

Watch for fog on cool mornings, dust storms in summer and fall, and snow in winter. Snow leaves your fields dry. Keep watering corn and beans by hand through winter. The **Effects** slider controls rain, wind and thunder.

## Keep a horse

Follow the road east to town. The **livery corral** is beside the red livery stable on the south side of Main Street, across from the hotel and the carpenter, and is open from 8 AM to 8 PM. Press **E** at the gate. Choose a chestnut, buckskin, dapple grey or paint, give it a name and pay **$240**. The saddle and tack are included. Each ranch keeps one horse. Come back to the livery to change its name.

- Press **E** beside the horse to ride and **E** again to dismount. A trot is faster than sprinting on foot. Hold **Shift** to gallop. When the horse runs out of breath, it trots until it recovers 30% of its capacity. You can keep holding Shift. Riding costs no player energy.
- Aim near the middle of a gate. The horse makes small corrections to clear the posts and steer past trunks. Release movement to brake. With the revolver aimed, you steer directly.
- Ride anywhere outdoors, including the road to town. Get down to work the land, build or go through a door.
- Get down beside a rail to **hitch** the horse. There is one between the well and the wagon, and two on Main Street. Build your own with **B → Yard → Hitching post**. A loose horse grazes and wanders, and bolts if you fire near it.
- Press **Z** to whistle. The horse comes from up to 130 paces away and looks for a route through pasture gates or around fences. It walks home overnight to your first hitching post with room or to the rail by the wagon.
- Draw with **Q** to shoot from the saddle on the ranch. Aiming slows the horse to a walk.
- Once a day the horse needs **one hay or fiber, one water and a brushing**. Press **F** beside it to do all three. It drinks by itself when you ride to the creek or the pond. A silo and a trough take care of it at dawn with the herd. Full care raises the bond, and each point adds breath. A horse that misses food or water won't gallop the next day. Count it when storing winter hay.

## The country

The ranch and the town of Dry Creek share one open map, about 900 by 390 paces, with no loading in between. The ranch is 100 paces wide, and most of it is wild until you clear it. The road leaves the east gate, crosses the creek on a plank bridge, passes Halfway Station and reaches Main Street about **500 paces** later. Trails branch off to eleven places. Signs at the turnings point the way.

- **Finding places.** Ride close to a place to add it to your map. Some hold one thing worth taking. Press **E** where the prompt appears. Gold nuggets and an old watch sell at the general store.
- **Lookout Hill** marks every place on the map. Gus at the **Prospector's Camp** has a few hints, and you can **pan for gold** in the creek beside him once a day. A soak in the **Hot Spring** restores health and energy once a day and takes an hour.
- **The map.** Press **M** for the ranch survey or the country, whichever you are standing in, and **Tab** to switch. Click to set a destination.
- **Wading.** You can cross the creek anywhere. It slows you down.
- Rattlesnakes live out among the rocks. Pronghorn keep their distance.

Crops, buildings and pastures stay on ranch land. A tree that stands between you and the camera keeps its whole shape and turns see-through only over the rancher.

## The revolver

While aiming in third person, tap **X** to switch shoulders. Stand still on foot and hold **Shift** while aiming to steady the revolver. The view tightens and the sight turns gold on open ground. Steadying spends breath. Moving releases it. A click with a round loaded interrupts reloading and fires as soon as the hand comes back up.

Press **Q** to draw or holster, hold the right mouse button to raise and aim, and left click to fire. The crosshair shows how far a shot can stray. It closes in when you stand still and opens when you move or fire. It turns red on a target, and becomes a cross when something blocks the barrel or you are pointing at a friend. Bullets follow the crosshair uphill and down for 60 tiles, and rocks, trunks, walls and hills stop them. Head shots count double. Pronghorn can be hunted for meat and return the next morning. Nobody can be shot, and the revolver will not fire in town. Press **R** to reload. Firing interrupts it. The cylinder turns with every shot and the barrel kicks and settles.

## Clothes and the backpack

Press **Tab** to open the backpack. The game keeps running and you can keep walking. The rancher stands beside the pack with eight places around them: hat, bandana, shirt, vest or coat, trousers, boots, gun belt and sidearm.

- Drag clothes onto the rancher to put them on. What was there before goes into the pack. Drag them back to the pack, or outside it to leave them on the ground.
- Right-click puts a piece of clothing on or takes it off. Drag across the rancher to turn them around.
- The revolver can only be drawn while you wear both it and a gun belt.
- Li Mei the tailor sells 23 pieces from 8:30 AM to 5:30 PM. Ask to see her clothes. Pointing at one shows it on you, click buys it, and **Shift + click** puts it on. Amos buys clothes back for a third of the price.
- Clothes are only for looks so far. What you wear is saved, and older saves start in the original outfit.

The clothes and the rules for wearing them are in `Outfit.cs`, their shapes in `Garments.cs`, the figure in `Wardrobe.cs` and the screens in `PackHud.cs`.

## Construction

With a saw in your backpack, press **B** outdoors on your ranch. Time pauses. **WASD** pans, **Shift** speeds up, **Q / E** orbits, the mouse wheel zooms and **C** centers the camera. Click an item and aim at the middle of the footprint. Press **R** to rotate before placing. Click green previews to build. **B** leaves construction. Right click or Escape cancels an active move or exits.

- **Ranch** has fences, gates, the pasture, barn, shed, silo and water trough. Silos automatically feed hungry animals from stored hay after grazing at dawn. Press **E** at a trough with a filled watering can. The trough waters thirsty animals now and at dawn, holding up to 20 units.
- **Trade** has production buildings. **Yard** includes walkable dirt, stone and plank paths, flower beds, lamps, hitching posts and workshop furniture. Hold and drag to place paths, flowers or fences.
- **Move** selects a structure at its base. Rotate or place it for free. Orders, damage, paint, stored water and barn animals move with it. **Paint** changes colors. **Reclaim** returns usable materials. Collect orders first, empty occupied barns and make room for the contents of a trough in the can.
- **Home** changes the roof color. Spend 14 wood and 8 stone for porch rails, planters, a dormer and a cheese cellar. Stand on the hatch near the bed and press **E**. Use **E** at the counter to age cheese and at the stairs to return.

## Production

Press **E** beside a building. Click a recipe to start a batch or Shift + click to order up to five items. Close the station to let time run. Each building handles one order at a time. Work continues while you are away and through the night. Collect finished goods with **E** and the collection button. Sell at the store or ship at the crate. Shift + E ships food and animal products while leaving furniture in your pack.

| Building | Ingredients per item | Output | Hours | Sale |
| --- | --- | --- | --- | --- |
| Dairy | 2 milk | Cheese | 4 | $84 |
| Dairy | 1 milk | Butter | 2 | $36 |
| Corn mill | 1 corn | Cornmeal | 2 | $48 |
| Smokehouse | 1 meat and 1 wood | Smoked meat | 3 | $36 |
| Preserving shed | 2 beans | Bean preserves | 3 | $38 |
| Preserving shed | 2 eggs | Pickled eggs | 3 | $35 |
| Workshop | 3 wood and 1 stone | Garden bench | 2 | $32 |
| Workshop | 4 wood and 3 fiber | Rose arbor | 4 | $55 |
| Farmhouse cellar | 1 cheese | Aged cheese | 24 | $140 |

## Set up a pasture

1. Clear **7 × 6** bare tiles anywhere on the ranch. With the saw equipped, right-click and choose **Fencing → Pasture**. Press **M** while placing it to see a suggested site outlined in cyan. Click the outline to mark the approach, then close the map. If you switch tools to clear the site, select the plan again. Stand outside the footprint and aim at the gate on the south edge. The fence extends three tiles either side and five north. Click the green preview to spend **23 wood and 10 energy**. Press **Esc** to cancel.
2. For a custom shape, use individual fences and at least one gate. Fill every corner. Leave at least four connected tiles inside, with one per animal. Clear obstacles, crops and structures, then use the hoe's right click on empty tilled dirt. The map shows grass in green and gates in gold. The bundled fence returns one wood per post and two for the gate before damage.
3. With livestock in the barn, press **P** at a gate or in the barn to start daily grazing. The whole herd uses one pasture at a time. Press **P** at another gate to move it, or at the active gate to bring it inside and turn off daily grazing. A broken enclosure brings everyone inside. Repair the gap and press **P** to restart.
4. Each hungry animal eats one patch of grass. It regrows after two mornings. Provide water from the barn and top up feed if grass runs out. Click nearby animals outdoors to pet them. The herd returns at **6 PM** and heads back out at dawn when grazing is enabled.

## Grow winter hay

Spring, summer, fall and winter each last seven days. Winter starts on day 22 and repeats every 28 days. Buy **hay seeds for $4** at the general store or in the barn ledger. Put the seeds in a hotbar slot, till soil outside the pasture, sow, then water for three days. **Cut the golden crop with the scythe** for four portions per tile. Shift + click works a row of three. Hay goes straight to the ranch hayloft, even before building a barn.

Winter suspends grazing and pauses immature hay until spring. Ripe hay can still be cut. Save **seven portions per animal** for a full winter. Eleven tiles yield 44 portions, enough for six animals. The ledger shows stored hay and the remaining winter requirement. Use **F** in the barn or **Feed all** in the ledger. Winter feeding uses hay first, then fiber. Other seasons use fiber first. Give water as usual.

## Build your barn

1. Gather **18 wood and 6 stone** from six trees and three rocks. Keep the materials in your pack.
2. Press **M** and click the cyan site to mark a suggested location, or clear a **5 × 4** rectangle of bare ground. Use the hoe's right click on empty tilled soil. Roads and the water's edge stay protected.
3. Equip the saw, right-click, choose **Barn**, then click the livestock barn card. Aim at the center of the front doorway. The barn extends two tiles to either side and three tiles north. Stand outside the site and click when the preview turns green.
4. Press **E** beside the barn to enter, **L** to open the ledger. Buy calves for $65 or chicks for $25. The barn holds three of each. Click a name in the ledger to change it. Walk down the center aisle to the front steps and press **E** to leave.

## Raise livestock

Each animal needs **one feed portion and one unit of water per day**. Cut brush with the scythe or buy five fiber for $10 from the ledger. Refill your watering can outside. In the barn, press **F** to feed, **R** to water and **G** to gather milk and eggs. You can also do these chores in the ledger, which pauses time. Click an animal in the barn or walk to its rail and press **E** to pet it.

Chicks mature after two days of care and calves after three. Healthy adults produce at dawn, including the morning they mature. Missing food or water lowers condition, pauses growth and prevents production that night. Care restores condition. At three or more bond points a petted, well-cared-for adult produces twice as much. Uncollected products wait in the barn, even if your pack is full. Ship them with **Shift + E** at the crate or sell them immediately at the general store. Milk is worth $24 and eggs $10.

You can sell animals through the ledger after collecting their produce. Sales require confirmation. One barn is available per ranch. Empty the barn before reclaiming it with the saw. Animals remain sheltered inside during raids.

## Reclaim your land

The ranch has 1,956 workable tiles. Head west to Cottonwood Grove, east into Red Rock Flats, or follow the center lane south to the pasture and Willow Pond. Press **M** for a live survey of the property. Click the map to place a marker and follow the direction and distance in the lower right corner. Right click the map to clear it.

The starting kit includes a worn axe, pickaxe and scythe, and a saw. Hold the left mouse button to chop trees, break rocks or cut brush. Keep the wood and stone for construction. Cleared land stays clear after saving. The center trail, cross trail, creek, pond and dooryard stay protected.

About a fifth of what stands on the ranch is too much for worn tools. Take them to **Ruth Reed**, the blacksmith at the east end of Main Street, from 8 AM to 6 PM.

| Tool | Worn | Iron | Steel |
| --- | --- | --- | --- |
| Axe | Saplings, aspens, oaks, pines, dead trees | Old stumps, old oaks. $140, 10 wood, 10 stone | Giant cottonwoods. $380, 25 wood, 25 stone |
| Pickaxe | Loose rocks, rocks | Sandstone slabs, boulders. $140, 10 wood, 10 stone | Rock outcrops. $380, 25 wood, 25 stone |
| Scythe | Brush, prickly pear, crops | Thorny thickets. $90, 6 wood, 6 stone | |

A better tool also clears smaller things in fewer swings. **Giant cottonwoods and rock outcrops hold the 3 × 3 tiles around them.** Nothing can be planted or built there until they come down. The survey map draws anything you can't clear yet in a darker color.

To build a **field shed**, clear a 2 × 2 patch, collect 12 wood, press **B** and choose **Ranch → Field shed**. Move outside the footprint and click when the preview turns green. Press **E** beside the shed to access your cabin chest. With the saw, point at any corner and press **X** to remove the shed. The contents stay in your cabin.

## Start at home

Choose **Continue Unity** to wake beside the bed on your Unity ranch. **Godot ranch** opens a separate copy of your original game. **New Game** starts outside with a small inherited planting. If a Unity save exists, the game asks before starting over. The first night on a new ranch replaces your current Unity morning. Your imported ranch has its own slot.

Use **E** at the porch to enter the cabin, by the chest under the window to store supplies, and at the front steps to go outside. The dresser opens your backpack. From 8 PM, use **E** beside the bed to sleep, collect shipments, finish repairs and save. Hold **T** to speed up the day. Passing out at 2 AM or losing all health costs a tenth of the cash you are carrying.

Follow the road east to reach Main Street. The general store is open from 6 AM to 8 PM. The carpenter is open from 8 AM to 6 PM. Approach the counter and press **E**. The blacksmith keeps the same hours as the carpenter. 

### Cook in the cabin

The hearth works from day one. Harvest beans or corn south of the house, then press **E** by the hanging pot or **K** anywhere in the cabin. All eight recipes are available immediately. Open **H → Goods** to check ingredients while away from home.

The cookbook shows what you have in your backpack. Enable **Use chest for missing ingredients** to include cabin storage for this visit. Cooking uses your backpack first. Reading pauses the clock. Cooking advances it, including weather, crop watering and production. Finish before 2 AM.

| Recipe | Ingredients per batch | Minutes | Servings | Food / water per serving | Sale price each |
| --- | --- | ---: | ---: | ---: | ---: |
| Camp beans | 1 portion of beans | 20 | 1 | 32 / 15 | $14 |
| Fire-roasted corn | 1 ear of corn | 10 | 1 | 34 / 0 | $33 |
| Fried egg | 1 egg | 10 | 1 | 25 / 0 | $13 |
| Corn chowder | 1 ear of corn, 1 milk | 30 | 2 | 42 / 35 | $32 |
| Rattler chili | 1 snake meat, 2 beans | 40 | 2 | 54 / 20 | $22 |
| Cheese omelet | 2 eggs, 1 cheese | 20 | 2 | 58 / 5 | $57 |
| Skillet cornbread | 1 cornmeal, 1 egg | 30 | 2 | 48 / 0 | $34 |
| Butter hotcakes | 1 cornmeal, 1 milk, 1 butter | 30 | 3 | 45 / 10 | $40 |

**Cook & eat** serves one portion and packs any leftovers. **Cook & pack** keeps the whole batch. Right-click a serving in your backpack to eat it later. You can sell cooked meals to Amos or ship a selected stack with **E** at the crate. Bulk shipping leaves them in your pack.

## The town

Dry Creek has 35 buildings on two rows of Main Street and the lanes behind it, including 16 homes. All but the stable can be entered during opening hours. The general store, carpenter, blacksmith and livery sell supplies and services, and the tailor sells clothes. Finch's Kitchen and the Lucky Spur Saloon serve food and drinks.

Thirty-two people and one dog live there. Each has a home, a job and a day of their own in `Townsfolk.cs`: they get up, eat, walk to work, take their dinner, visit, drink, read and go to bed, and on the seventh day of each season most of them go to church. They can be found by the clock at any time, so sleeping or skipping ahead always leaves everyone in the right place.

Press **E** near someone to talk. Pick a reply with **1** to **4** or the mouse, and leave with **E**, **Esc** or by walking off. Time keeps passing while they wait for you.

- Everybody tells their own story in three parts. The last part comes on another day, or once you have made a delivery for the town. What you have heard is saved with the ranch.
- News follows the real forecast, the season, your deliveries, your animals and how much of the country you have found.
- Anyone who has pinned up an order can give it to you in person, and you can hand goods over by talking inside the right building. Others point you to whoever needs help.
- Ask where to ride and they can mark the place on your compass.
- Amos, Elias, Ruth, Ada, Lottie, Li Mei, Hattie and Wes open their shop when you ask, if you are where they sell. At a shop counter **Shift + E** goes straight to business.
- Doc Marlow restores your health for $3 a point.

The words and the choices are in `Conversations.cs`, and the screen is in `TalkGame.cs`.

The railroad runs past the east end of town. A westbound passenger train stops from 9:30 to 10:30 AM, an eastbound from 4:30 to 5:30 PM, and a freight goes through at 10 PM. The timetable is in `Railroad.cs`.

The layout is in `Town.cs`, the carpentry in `TownBuild.cs` and `TownBuildings.cs`, the street furniture in `TownStreet.cs` and the rooms in `TownRooms.cs`. Each room has its own walls, floor, rug and layout, and is filled with the belongings of whoever uses it. `RoomDecor.cs` says what goes where, and `Decor.cs` holds the wallpapers, paintings and odds and ends.

### Food and water

The two bars below energy show how much food and water you have left. Each hour costs 4 food and 5 water. Summer adds 1 water per hour and dust storms add another 2. Ranch work also uses both. Below 25% on either bar, energy recovers more slowly. Empty bars cause no damage. Breakfast at dawn brings each bar up to at least 40%. Older saves start with full bars.

- **Finch's Kitchen** serves breakfast and supper from 6 AM to 8:30 PM. **Lucky Spur Saloon** serves food and drinks from 11 AM to 2 AM.
- Press **E** at the counter or **N** anywhere inside. Time pauses while you choose. Click a dish or drink to pay and enjoy it immediately. **E**, **N** or **Esc** closes the menu. Use **Shift + E** to talk to someone at the counter and **J** to deliver orders.
- Both places pack a trail lunch for $11 and bottled lemonade for $5. Open **Tab** and right-click a portion to use it. Corn, milk, cheese, aged cheese, smoked meat, bean preserves and pickled eggs are edible too. Check the amounts before using produce you want to sell or deliver.
- Well water is free at both counters. Press **E** at the town well or your repaired ranch well to drink and refill a watering can in your pack. You can drink without carrying the can.

### Town quests and orders

Press **J** during play to open the ranch journal. **Mark board** puts a waypoint by the sheriff's office on the west end of Main Street. Follow the arrow outside, dismount and press **E** at the board to accept work. **Next notice** still cycles through the local announcements.

- Start **Supper for the crew** with two harvested beans for Ada Finch at Finch's Kitchen. She pays $40. The next two jobs take eggs to the Lucky Spur and cheese to the depot. Story jobs have no deadline. Each one finished adds $5 to every daily order payout, up to $15 extra.
- Take one field order and one barn order alongside the story. Unsigned notices rotate each morning. Signing holds the job through the fourth day, counting today. The next posting appears at dawn after payment or expiry. Missing a deadline costs nothing.
- **Mark door** points to the customer's building. Step inside while it's open, press **J** and click **Deliver**, or tell whoever is there. Payment is immediate. The customer can be away. The journal counts your backpack, except for hay, which comes directly from the loft. Goods remain available to sell, ship or use until delivery.
- Sleep to save accepted jobs, chapter progress and payouts with the ranch. The **F2** demo has supplies for the first three quests. For a quick test, mark the destination and use the test map to jump near the marker.

## Controls

| Input | Action |
| --- | --- |
| WASD | Jog relative to the camera |
| Left Ctrl | Switch between a slow jog and a walk. The game remembers which. |
| J | Open the town journal, check goods and deadlines, or turn in a delivery. Time pauses while reading. |
| V | Check today's weather and tomorrow's forecast. |
| Hold Shift while moving | Sprint outdoors. It uses breath, shown by a bar above the tool bar, but no energy. Out of breath, you walk until a third of it is back. Standing still brings it back fastest. Using a tool, aiming or reloading slows you down. |
| Space | Jump outdoors on foot or horseback. |
| M | Open or close the ranch map at home or on the ranch. Time pauses while viewing it. |
| Right click with hoe | Return empty tilled soil to bare ground for construction |
| Mouse, wheel, C | Look around, zoom, recenter outdoors. In overhead view, hold the middle button to orbit. With a saw equipped, middle click removes a piece. |
| Hold Alt | Free the pointer in third person |
| F5 | Switch outdoor camera views |
| 1–9, Tab | Equip a slot, open or close the backpack |
| Right-click food or drink in the backpack | Use one portion |
| Drag or right-click clothes in the backpack | Put them on or take them off |
| K in the cabin, E by the hearth | Open or close the cookbook |
| N inside Finch's Kitchen or the Lucky Spur | Open or close the food and drink menu |
| Drag, Shift + drag | Move, merge or swap a stack, or split it. Release outside the bag to drop it. Walk away and return to collect it. |
| Click in chest, Shift + click | Move a stack between storage and backpack, or move one item |
| Left mouse, Shift + left mouse | Work a plot or a row. Hold to repeat. Pick corn and beans with any tool. Use the scythe for hay. |
| E, Shift + E at crate | Ship the selected stack, or all crops, pelts and meat |
| E at river, pond or repaired well | Refill the watering can |
| Click, Shift + click at store | Buy one or up to ten supplies. In Sell mode, sell one or the stack. |
| F9 | Take a picture. It is saved to **Pictures / Dry Creek** and copied, ready to paste with Ctrl+V. |
| F2 | Developer tools in an isolated test ranch. |
| B | Enter or exit construction mode. |
| Right click with saw | Choose a fence, gate, pasture, lantern, shed or barn. Click to build on bare ground. X removes the piece under the pointer. |
| P near a gate or in the barn | Start or stop daily grazing. |
| L in the barn | Open the ledger to buy, name or sell animals. |
| F, R, G in the barn | Feed, water and gather produce. Click an animal to pet it. |
| Hammer | Click a damaged piece or press F by the front door. One wood repairs one point. |
| E, Shift, Z, F with a horse | Ride, dismount or hitch. Gallop. Whistle. Feed, water and brush. |
| Q, hold right mouse, left mouse, R | Draw or holster, aim, fire outside town, reload |
| H | Open or close the field guide. A and D or the wheel turn the page, W and S change tabs. |
| Escape | Close what is open, or open the settings |

Time runs while browsing inventory and shops. Water corn four times and beans three times. Beans regrow after two more waterings. Two dry nights trigger a warning and a third kills the plant. Ripe produce can wait. Coyotes start raiding at 10 PM when you are outside on the ranch. Each point of cabin damage reduces the next morning's energy by five. A gate admits the rancher and blocks coyotes. Hire the carpenter for overnight repairs or mend individual pieces with a hammer.

## Saves

The main slot saves to `frontier-v7.json` and the imported slot saves to `frontier-godot-v7.json`. Each has its own backup. The game checks the previous v6 through v2 slots and the earlier Unity v1 file when no current save is available. This includes Frontier saves that used the old v6 filenames. Upgrading leaves the old files untouched. Production orders, building layouts, paint, farmhouse upgrades, pasture fences, grass regrowth, grazing preference, hay stocks, barn location, animals, condition, bond, uncollected produce and your horse are saved each morning. Windows keeps saves under `%USERPROFILE%/AppData/LocalLow/Dry Creek/Dry Creek Frontier`. Quitting mid-day returns to the last saved morning.

On Windows, the Godot option reads `%APPDATA%/Godot/app_userdata/Dry Creek/ranch.json` or its backup until you have saved an imported morning in Unity. Neither original file is changed. Inventory order, selected slot, money, day, water, ammunition, work on the well, cabin condition, health, energy, crops and construction carry over. The maps have different dimensions. The importer fits plots and structures to nearby available cells, approximates cleared land and places loose items near the entrance to the corresponding area. Godot farms with more plots and structures than the original central field can hold cannot be imported. Godot and Unity progress are independent after import.

## Development and checks

Open this folder in Unity **6000.4.4f1** with the Universal Render Pipeline. Choose **Dry Creek → Open ranch**, then Play. The editor generates a disposable ranch preview. The scene contains the controller, sun, camera and volume. Geometry is built by the C# scripts in `Assets/Scripts`. **Dry Creek → Build Windows player** creates the player in `Builds/Frontier`.

Run `./Tests/Run.ps1` in this folder to check gameplay, geometry and C# compilation against the installed editor. Supply `-Editor` with another Editor directory if needed.

Use `./Tests/CheckFrontier.ps1` to test the built game or `./Tests/CheckFrontier.ps1 -Build` to rebuild and test with the editor closed. The wrapper runs Unity and the muted player on a hidden Windows desktop at below-normal priority. It never switches desktops. The player uses a windowed test resolution, skips the user's saves and captures PNGs in the player's data folder. Check `Logs/frontier-check.log` for `Home route PASSED`.

Scenery follows the slope it stands on. The rules checks walk every plant, rock and landmark on the map and fail if a piece hangs in the air.

### Character animation

`Biped.cs` builds a generic Unity skeleton under each moving human actor. The actor owns collision and heading. The Animator runs on a manually evaluated PlayableGraph with root motion disabled. Locomotion uses distance traveled for phase and elapsed time for idle. The revolver and hit reaction clips share a masked upper body layer. This leaves the feet free to step during a reload.

The editable Unity clips live in `Assets/Resources/Motion`. The ankle goals animate in character space, in metres. The two-bone leg solver redirects those steps along travel and fits them to the ground. Keep the named joint paths in sync with `Biped.cs`. The runtime draws from the checked-in clips. **Dry Creek → Rebuild original animation clips** replaces their keys with the source poses from `Assets/Editor/FrontierClips.cs` and overwrites manual edits.

`Figures.cs` fits the sculpted pieces to the rig. The torso and lower sleeves use weighted skinning. Headwear, boots and tools follow their joints. `TownPose.cs` adds gestures and gaze, `RancherPose.cs` handles weapon alignment, jumping and work, and `HorseView.cs` fits the rider to the saddle. The pack mirror and illustrated portraits use the same proportions.

Run `./Tests/CheckFrontier.ps1 -Build -MotionPreview -Folder Rig` to capture running, riding, tools, conversation, aiming, shooting, reloading and hit recovery on a hidden desktop.

Models are lists of triangles from `Model.cs`. Boxes get bevelled edges, and rods, balls and lofts get smooth normals. Set `round` for skin, hide and cloth, and `sway` for anything that bends in the wind. `Frontier.shader` does all the lighting, ground, water, snow and fall color. Its shadow and depth passes must bend leaves the same way as the color pass. Color grading is in `Assets/Settings/SampleSceneProfile.asset`. The sun moves every two game minutes on purpose, because turning it every frame makes shadow edges crawl. `Outskirts.cs` draws everything beyond the fences, `Sidearm.cs` the revolver and `RancherPose.cs` the player pose adjustments. Pass `-buildFolder` with `-executeMethod DryCreekBuild.Windows` to build beside a copy that is still running.

The Unity port uses its own procedural models, walking routes, collision rules and shop UI. Press F3 in Unity Editor Play mode to tune the revolver, reset target bottles, and test resources or time of day. The Save button in this panel updates `Assets/Resources/Revolver.json`. The tuning panel is excluded from release players.

## Assets

The 3D scenery, characters, crops and shader were built for Dry Creek. Render settings and the base scene originate in the installed Unity URP template. Item pictures are taken from the 3D models in `ItemModels.cs` when the game starts. The project's Ninja Adventure icons, placeholder art and derived field art remain as a fallback. Sound effects use the Ninja Adventure pack. The hoofbeat and whistle are generated in `HorseGame.cs`. The title and world share the original three-track CC0 playlist. Each track plays twice, followed by 15 seconds of quiet. The original river loop grows louder near the bank. See [project credits](../CREDITS.md).
