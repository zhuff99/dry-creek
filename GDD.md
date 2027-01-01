# Dry Creek — Game Design Document

> "Dry Creek" is a working title. Engine: Godot 4.7, GDScript, 2D top-down, 16x16 pixel art, keyboard + mouse.

## 1. Pitch

A farming/life sim set in the American Old West. You inherit a run-down ranch outside a small desert town, restore it, farm dry-climate crops, raise animals, and explore the badlands for valuables. You can draw a gun at any time, and the world reacts: witnesses run for the sheriff, bounties bring posses, and jail time costs you your crops. Deep in the canyons and the old silver mine, the frontier turns strange.

Pillars:

1. **The ranch is the anchor.** Every other system feeds back into it or threatens it.
2. **Freedom with consequences.** Nothing stops you from shooting; the simulation makes you pay for it.
3. **Nobody spawns from thin air.** Lawmen, posses, and witnesses are real NPCs who physically travel.
4. **Water is the desert's currency.** Water limits how much you can farm, so water upgrades are the main ranch progression.

## 2. Core loop

**Daily:** wake → water and tend crops/animals → spend the remaining daylight and stamina on one of: clearing land, town errands, or a badlands trip → ship or sell goods → sleep (day advances, crops grow, shipments pay out).

**Weekly-ish:** save money → buy an upgrade (well, tools, weapons, buildings) → the upgrade opens more land, more crops, or deeper exploration.

**Long term:** overgrown lot → working ranch → prosperous spread, while your reputation with the law and the factions settles into whoever you chose to be.

## 3. Systems

### 3.1 Ranch restoration
- The ranch is open dirt, not sand: all bare ground can be tilled. It starts overgrown, with rocks, trees, weeds, and grass covering most of it, so usable land is whatever has been cleared.
- **The road** is the one part of the ranch that can never be planted: a footpath from the cabin door, a wagon road north to the river, and the same road east off the edge of the map, which is the way to town. It keeps the dooryard and the way to water open however much is planted. Apart from the road, the river and the ground the cabin and its yard furniture stand on, every tile can be cleared and planted.
- Debris is cleared with tools: pickaxe for rocks (2 hits, drops stone), axe for trees (3 hits, drops wood), scythe for weeds and grass (1 hit, drops fiber). Each hit costs stamina. Rocks and trees block movement; weeds and grass only block tilling.
- A new game starts with a hoe, a watering can, seed, cartridges and $150. The axe ($150), pickaxe ($150), scythe ($80), hammer ($120) and saw ($120) are bought at the general store, so what to clear first is the first real choice of the game.
- Wood, stone and fiber are the materials the carpenter asks for.
- Broken structures are repaired or rebuilt through the carpenter for money plus materials (see 3.7). The well and the mending of cabin and fences are in; barn and coop are to come.
- **The saw builds (built).** With the saw in hand, right-click (or B) opens the **build menu**: category tabs along the top, the pieces in that category as a grid of icons, and below them the name, cost (in red if you are short; unaffordable pieces are dimmed) and description of the piece under the mouse. Click one to choose it and the menu closes. A left-click then puts it on a tile of bare ground (not soil, not road), and a middle-click (or X) takes a piece down and gives its wood back, less one for each blow it had taken. So far: **fence** (2 wood; lengths side by side join up; stops the player and animals, not bullets), **gate** (3 wood; the player walks straight through, animals cannot) and **lantern post** (4 wood; lights the ground at night). Each piece is a `BuildableData` resource in `resources/buildables` plus a small scene, so adding one needs no code; its `category` decides its tab, and a new category makes a new tab. The build menu behaves like the backpack: it opens on the side away from the player, the game keeps running, and only one of the two is open at a time.
- **The hammer mends (built).** A swing at something damaged, the cabin's wall or a built piece, mends one point for one piece of wood. Anything that can be mended this way is in the `repairable` group.
- Land expands in tiers; each tier is gated by a carpenter job or a cleared obstacle.
- **Grass is the player's to add (planned, M6).** The ranch stays bare dirt; a prairie look was tried as a mock-up and set aside in favour of letting the player make it. Grass seed is sown on bare dirt like a crop and spreads a little each day to the dirt beside it. Grassed ground cannot be tilled until it is cut or dug up again, never grows on the road, and is what cattle and the horse graze on, so pasture is something the player lays out. The art pack's grass tiles share the dirt tiles' layout (grass ground, dirt patches in grass, water on grass), so the map needs no new art for it.

### 3.2 Water
- The watering can holds a limited number of uses (20 to start) and refills at a water source.
- A river crosses the north edge of the ranch. It is the first refill point, a long walk from the fields, and later the place to fish.
- **The well (built).** It stands caved in at the edge of the first field. Once the carpenter has mended it the watering can fills there as at the river, without limit for now. Planned: a limit on what it gives per day, which deepening it (another carpenter job) raises.
- Irrigation (ditches, later a windmill pump) auto-waters tiles near it, which is what lets the farm scale past what one can will cover.
- **Drought (built).** An unwatered growing plant misses a day of growth. The second dry night brings a warning on the night screen and a red drop above the plant. Watering it that day clears the drought and lets it grow again. After three dry nights in a row it withers, leaving tilled soil. Ripe crops wait safely for picking. The dry count follows each plant through saves and trips to town.

### 3.3 Farming
- Till → plant → water daily → harvest. Crops: corn, beans, squash, cotton, peppers, and others by season.
- **Row work (built).** Hold Shift to preview a row of up to three nearby tiles. Left-click to hoe, sow or water the highlighted tiles in one motion. Aim above or below for a horizontal row, directly left or right for a vertical one. The targeted tile comes first. Stamina, water and seeds cost the same per tile as usual. A normal click still works one tile. Point at a plant to check its watered days and whether it needs water. A glint marks a ripe crop.
- Crops are data (`CropData`): days to mature, growth sprites, yield, optional regrow.
- Seasons change which crops grow and how fast soil dries (summer is harsh).

### 3.4 Time, stamina, sleep
- A day runs on a clock (roughly 6am to 2am). Night is darker and more dangerous.
- **Built so far:** the day starts at 6:00 AM and ten game minutes pass every seven seconds, so a full day to 2:00 AM is fourteen minutes of play. Time stops while the game is paused (backpack, doors, the night screen). The clock is on the HUD in ten-minute steps and turns red after midnight, with a nudge to go to bed at midnight and again at one. At 2:00 AM the player drops where they stand: the same pass-out as running out of health (a tenth of their money, wake at home at six). Sleeping in the bed at any hour starts the next day at six. The numbers are constants at the top of `GameClock`.
- **Bedtime:** the bed can only be used from 8:00 PM. Sleeping by day is not allowed, so the day has to be lived through, and staying up past ten is a choice: more working hours and pelts, against the crops and the cabin.
- **Light:** the `DayNight` node tints the whole world by the hour (cool dawn, plain daylight from 7:30 to 5, gold evening, red sunset about 7:45, blue night from 10:30) and never touches the UI. Indoors most of that tint gives way to firelight. `NightLight` is a lamp that comes up as the sky darkens: the lantern post, the cabin's windows, the fireplace and candle inside, and a lantern the player carries so the dark is moody rather than blinding. Night is when the coyotes come (see 3.9).
- Tool use and combat rolls cost stamina. Sleeping restores it and advances the day. Passing out costs money and stamina.
- **Built so far:** stamina starts at 100. Swinging a tool spends it (hoe 3, axe and pickaxe 4, scythe 2, a pour of the watering can 1; set per tool as `stamina_cost`). Planting, picking, filling the can and shooting cost nothing. After 1.2 seconds without working it refills at 14 a second, but only up to the day's limit: a quarter of everything spent is worn off that limit until the player sleeps. So short bursts are cheap, and a long day of work leaves less and less to work with. Out of stamina, tools do nothing until some returns (holding the button carries on by itself); once the limit is below a tool's cost, only sleep helps. The numbers are constants at the top of `GameState`. The bar sits under health: gold is what is left, the dim stretch comes back with rest, the hatched end is gone for the day.
- Calendar: 4 seasons of 28 days.

- **Food and water (planned, M6).** The player gets hungry and thirsty over the day, slowly enough that it shapes the routine without running it. Water comes from the well, the creek, a canteen carried in the backpack and town. Food comes from the garden, eggs and milk, game, a stove at home, and a hot meal at Finch's Kitchen or the saloon. Running low lowers the day's stamina limit first; only a long neglect costs health. Fresh, cooked and preserved food differ in how much they give and how long they keep.
- **Weather (planned, M6).** Each morning rolls the day's weather by season: clear, overcast, wind and dust, fog, rain, thunderstorm, and snow in winter. Rain waters the fields and fills the creek, fog shortens sight for the player and for animals, dust storms slow travel, and townsfolk take shelter or change their routine. The newspaper or a talk in town hints at tomorrow's.

### 3.5 Animals
- Chickens (eggs) and cattle (milk, later sale) need a repaired coop/barn, daily feed, and water.
- Unfed animals stop producing and lose condition.
- The horse is mountable: faster travel, saddlebag storage later. It can be spooked by gunfire.

### 3.6 Exploration
- Badlands and canyons hold forageables and valuables: gold nuggets, relics, ore, bones.
- Deeper zones need better gear and carry more risk. Valuables sell in town; some are faction-sensitive (see 3.10).

### 3.7 Town
- **Getting there (built).** The road off the ranch's east edge leads to the west end of Main Street; walking off that end leads back. There is no key to press (`AreaExit`). The street's east end is closed until the badlands exist (M4).
- **Main Street (built).** Sheriff, general store, saloon, carpenter and blacksmith in a row of false fronts with porches and a boardwalk to walk along, and south of it the square: well, water tower, wagon yard and two houses. The general store and the carpenter's can be entered so far; the other doors say why they are shut.
- **General store (built):** Amos Pruitt sells seed, cartridges and tools, and buys anything that has a sell price for the same money as the shipping crate, but on the spot. The crate stays the lazy way, paid overnight. Open 6 AM to 8 PM; outside those hours the door is locked. Use the counter to open the shop: a Buy and a Sell tab, click for one, Shift-click for ten (or to sell the whole lot). It behaves like the backpack and the build menu: the game keeps running, and walking away closes it. He will not serve anyone with a gun drawn. A shop is a `ShopData` resource (stock and hours) in `resources/shops`; prices are on the items.
- **Townsfolk (built, first version):** Ada Finch, Wes Tully, Silas Crane and the smith Tobias Reed stroll between a few places, say something different each time they are spoken to, object to a drawn gun, and walk home at 8 PM. Each is an `NPCData` resource (look, lines, hours) on the shared `townsperson.tscn`, with their walks set in `town.tscn`. They cannot be hurt yet, and do not react to gunfire (M5). Still to come: daily schedules that differ by hour and day, and a proper dialogue box.
- **The 3D town (built, Unity).** Main Street has two rows of period buildings, back lanes, 16 homes, a depot and a railroad with three trains a day. Thirty-two townsfolk each have a home, a job and a daily schedule (eat, work, visit, drink, pray, sleep), and every building but the stable can be entered. Details are in `Unity6/README.md`. Still to come: a dialogue box, friendships, shops for the other trades, riding the train, and reactions to gunfire (M5).
- **General store, later:** supplies and stock that changes with the season.
- **Blacksmith:** tool and weapon upgrades, ammo.
- **Carpenter (built):** Elias Boone, open 8 AM to 6 PM. His workbench opens a list of jobs; picking one shows what it involves and what it costs, and only the "Have it done" button spends anything. Work is paid for up front and done overnight, and the night screen says what was finished. So far: **mend the well** ($250, 8 wood, 10 stone, once) and **mend the damage** ($5 for each blow the cabin, fences, gates and posts have taken; no wood or hammer needed; covers whatever is broken by morning). A job is a `JobData` resource in `resources/jobs`, listed in his `ShopData`; `RanchWorks` holds the rules and what is done, and whatever a job changes asks it (`RanchWell`).
- **Carpenter, later:** deepening the well, barn, coop and other buildings.
- **Sheriff's office:** pay bounties, bounty board, jail.
- **Saloon:** card minigame (blackjack first, poker later), shows and events, rumors.
- Townsfolk are data-driven NPCs (`NPCData`) with daily schedules and a home.

### 3.8 Combat
Central, not optional. Third person, with ordinary gun handling.
- **Drawing:** one key (Q) draws or holsters, whatever is on the hotbar. The gun is worn on the hip, not carried in the bag. Tools cannot be used while it is out. A drawn weapon is itself a world event that NPCs see.
- **Aiming:** hold right-click for a close view over the shoulder, as in Red Dead Redemption. A crosshair shows how far a shot could stray. It starts wide, closes in over about half a second of standing still, opens while walking, and is kicked open by each shot. It turns red on a target and into a cross when the barrel is blocked or the target is a friend.
- **Firing:** left-click, only while aiming, so there are no accidental shots. The bullet leaves the revolver and lands at once where the crosshair points, up or down hill. Land, rocks, trunks and walls stop it. A shot to the head does double damage.
- **Reloading:** R fills the cylinder one round at a time, and firing interrupts it. Rounds are an inventory item. The revolver holds six.
- **Dead Eye (planned):** a short slow-motion aim that marks targets, in the spirit of Red Dead Redemption.
- **Health:** the player has 10 health, shown as a bar beside the day. A hit flashes the character and gives a moment in which nothing else can hurt. A night's sleep restores it all. At zero the player passes out: the day ends, a tenth of their money goes, and they wake beside their own bed. Nothing in the world deals damage yet; the F3 panel has a button that does.
- **Tuning:** when run from the editor, F3 opens a panel with a slider for each of the drawn gun's handling numbers. Changes apply at once; Save writes them to the weapon's resource file.
- Weapons are data (`WeaponData`: reach, damage, cone widths, timings, sounds): revolver (balanced), rifle (long, slow), shotgun (short cone). Anything can be shot by giving it a `Hurtbox`.
- Weapons upgrade at the blacksmith.
- **More weapons (planned, M4 and M7).** Lever-action rifle, double-barrelled shotgun, a second revolver, knife, hatchet, bow and dynamite, all of the period, each with its own way of handling, holding and reloading.
- **Movement (planned, M4).** Smoother starts, stops and turns, a dodge roll, crouching, vaulting fences, climbing onto low roofs, and better mounted movement.

### 3.9 Enemies
- **Wildlife:** snakes, coyotes, wolves, mountain lions. Each kind is a `CreatureData` resource (health, speed, senses, attack, drops, sounds) plus a behaviour script.
  - **Rattlesnake (built):** hard to see against the dirt. Within three tiles it coils and rattles; back off and it settles; come within a tile and a half after it has warned and it strikes for 2, then needs a moment before it can strike again. One revolver shot kills it and leaves snake meat to sell. Three turn up on the farm each day, beside brush or rocks and never within twelve tiles of the cabin, so clearing land pushes them back. Killed ones stay dead until the next day.
  - **Coyotes (built):** a pack of three comes onto the farm at 10 PM, with howling at 9:30 as warning, but only while the player is out on the farm. Going to bed means the night passes without them; stepping indoors only puts them off until the player comes back out. The first of the pack tears at the cabin wall, the others each pick a crop and eat it (the soil stays tilled). They leave the player alone unless he comes within about three tiles or shoots one, then they run him down and bite for 2. Two revolver shots kill one, and each leaves a pelt worth $35. The ones killed stay dead for the night. They find their way around trees, rocks, water and buildings with `PathGrid`, which reads the map as the physics sees it.
  - **The cabin takes damage** (up to 8 points, shown as claw marks on the wall). For each point the player wakes 5 stamina short of full, because a torn-up cabin is draughty. It is mended with the hammer, one piece of wood and one swing per point.
  - **Fences keep them off the crops, for a while.** A coyote that cannot walk to any crop works out which built piece stands in its way and attacks that instead; three blows bring a fence or gate down, and a damaged piece shows it. So a fenced field buys time and costs wood to keep up, rather than making the crops safe for good.
- **Outlaws:** bandit gangs and named bounty targets in the badlands.
- **Deep canyons (late, horror tone):** a deranged cannibal settler gang.
- **Abandoned silver mine:** procedurally varied floors. Upper floors are ordinary hazards; deeper floors turn supernatural (cursed miners, skeletons, stranger things).

### 3.10 Factions
- Local tribes are factions with their own reputation: friendly, wary, or hostile.
- Reputation moves on player actions: trespassing, looting sacred sites, siding with the railroad or army, and fair trade.
- They are people with motives: named individuals, their own schedules, trade, and grievances. Hostility is a consequence that can be repaired, never a default "monster" state.
- The railroad/army is a second faction whose interests conflict with the tribes'. Helping one costs standing with the other.

### 3.11 Inventory, economy, saving
- **Outfits.** Hats, bandanas, shirts, vests, coats, trousers, boots and gun belts from the tailor, all period cut. Built, for looks only. Planned: gloves, more pieces, and small practical effects such as a coat in the cold or a slicker in the rain.
- Slot inventory with a 9-slot hotbar. Items are data (`ItemData` and subclasses).
- **Built so far:** a 27-slot backpack (Tab) whose top row is the 9-slot hotbar. Stacks are dragged with the mouse between any two slots, backpack or the hotbar along the bottom of the screen, whether or not the backpack is open: onto an empty slot to move, onto the same item to merge, onto anything else to swap. Holding Shift as the drag starts takes half the stack. Let go over the world and the stack is dropped at the player's feet; let go over the backpack between its slots and nothing happens. Clicking one slot and then another still moves stacks too. The game keeps running while the backpack is open: the player can walk and time passes, but clicks in the world do nothing. It opens at the top of the screen on the side away from the player, and shows the hotbar as its own framed strip, the same frame the hotbar wears on screen, with the slot in hand marked.
- **Things on the ground** stay where they were left, in whichever area, until picked up (`GameState.ground_items`, plain data, so it will save). Something just dropped cannot be picked up until the player has stepped away from it; after that, walking close draws it in. A tool keeps what it holds (water in the can) through a drop.
- Income: shipping crate (paid overnight), direct sales in shops, bounties, cards.
- **Saving (built).** The game saves once a night, while the night screen is black and right after the day has rolled over, and says "Saved." there. The player always wakes at home at six, so a save is always a fresh morning; quitting in the middle of a day goes back to that morning. There is one ranch. It is kept as JSON in the player's app data folder (`user://ranch.json`), with the save before it beside it (`.bak`), which is used if the newest cannot be read.
- `SaveGame` looks after the file; `GameState`, `Inventory` and `FarmData` each turn themselves into plain data and back (`to_save`, `from_save`). Anything new added to the state must be added to `new_game`, `to_save` and `from_save`. The file has a version number for bringing older saves up to date.
- **Title screen (built).** Continue (with the day and money), New Game (asks first if a ranch is saved; the old one is only replaced at the new one's first night) and Quit.

## 4. How the systems connect

### Ranch restoration ↔ water ↔ farming
```
clear debris ──► tillable land ──► more crops ──► more water needed
                                                     │
money from crops ──► well / irrigation upgrades ◄────┘
        ▲                         │
        └──── bigger harvests ◄───┘
```
Land is never the real limit; water is. Clearing more ground than your water budget can serve is wasted stamina, so the player alternates between clearing land and upgrading water. This is the main progression rhythm of the first two seasons.

### Combat ↔ law ↔ NPCs ↔ factions
```
player action (draw, shoot, steal, trespass)
        │  emits a WorldEvent (type, actor, position)
        ▼
NPCs in sight/hearing range perceive it
        ├─ townsfolk: flee, hide, or become a witness running to the sheriff
        ├─ lawmen: respond directly
        └─ faction members: adjust faction reputation
        ▼
a report that reaches the sheriff's office becomes bounty
        ▼
bounty drives responses: deputies → posse → bounty hunters at the ranch
        ▼
arrest → jail → skipped days → dry crops, unfed animals
```
Everything hangs off one mechanism: **actions emit world events, and only NPCs who perceive an event can act on it.** That single rule gives unwitnessed badlands crimes, stoppable witnesses, and faction reactions without special cases.

## 5. Law and wanted system (detailed)

**Rules**

1. **Lawmen are real.** The sheriff and each deputy are NPCs with homes and schedules. There is a fixed roster. Nobody spawns in response to a crime.
2. **A crime only counts when it is reported.** A witness NPC who perceives a crime physically runs to the sheriff's office. The report lands when they arrive.
3. **Witnesses can be stopped** before they arrive: blocked/caught and then bribed (money, scales with crime), intimidated (works on timid NPCs, costs reputation, may fail on brave ones), or killed (a worse crime, if witnessed).
4. **Townsfolk react to what they see.** A drawn weapon makes them nervous and they back away. Gunfire or violence makes them flee, hide indoors, or run to report, based on a per-NPC bravery trait.
5. **Deputies are finite.** A killed deputy leaves the town short-handed (slower, weaker response) until a replacement arrives by stage some days later.
6. **No witness, no crime.** Violence in the badlands with nobody around goes unpunished.
7. **Bounty escalation:**
   - Low: deputies confront you when they see you in town. You can surrender, pay, or resist.
   - High: a posse forms at the sheriff's office and physically rides toward your **last known location**. You can see them coming and hide, flee, or fight.
   - Very high: bounty hunters turn up at your ranch as events.
8. **Paying off:** bounties can be paid at the sheriff's office (walking in armed with a high bounty is its own risk).
9. **Getting caught:** jail skips days in proportion to the bounty. The farm keeps simulating while you are gone: crops go unwatered, animals unfed.

**Data model (planned)**
- `WorldEvent` (exists in M1): type, actor, position, data, day.
- `CrimeData` resource: severity, base bounty, whether it needs line of sight or is audible (gunshots carry).
- `NPCData`: bravery, role (townsfolk, deputy, sheriff), schedule, home.
- `LawState` (saved): bounty, pending reports in transit, last known player location, deputy roster with replacement timers.

**Which milestone each piece lands in**

| Piece | Milestone |
|---|---|
| `WorldEvent` bus that actions report through | M1 (done, used for farm events) |
| Farm simulation that advances without the player present (needed for jail) | M1 (done: farm state lives outside the scene) |
| Sheriff and deputies as scheduled NPCs living in town | M3 |
| Draw/holster as a world event; gunfire as an audible world event | M4 |
| NPC perception (sight cone, hearing radius) and reactions: nervous, flee, hide | M5 |
| Witnesses run to the sheriff's office; report creates bounty on arrival | M5 |
| Stop, bribe, or intimidate a witness | M5 |
| Deputies confront and arrest; surrender or resist | M5 |
| Pay off bounty at the sheriff's office | M5 |
| Jail skips days with farm consequences | M5 |
| Deputy death leaves town short-handed; replacement arrives later | M5 |
| Unwitnessed badlands crimes go unpunished (falls out of perception rules) | M5, verified in M7 when bandits exist |
| Posse travels from town to last known location | M7 |
| Bounty hunters arrive at the ranch as events | M7 |
| Bounty board with named outlaw targets | M7 |
| Faction members as witnesses feeding faction reputation instead of bounty | M8 |

## 6. Technical architecture

- **Folders:** `scenes/`, `scripts/`, `resources/`, `assets/`, plus `tools/` for dev-only scripts.
- **Data-driven:** items, crops, and later weapons and NPCs are custom `Resource` files in `resources/`. `ItemDB` indexes them by id, so saves store ids, never object references.
- **State lives outside scenes.** `GameState` (money, inventory, farm plots, shipping bin) and `GameClock` (day) are autoloads. Scenes are views over that state. This is what lets the farm keep simulating while the player is in town or in jail, and it makes save/load a matter of serializing plain data.
- **Areas:** each place (the farm, the cabin's room, the town, the store) is a scene whose root is a `WorldArea`, with the player at `Entities/Player` and named `SpawnPoint`s for doors to arrive at. The `World` node shows one area at a time: an `AreaDoor` (used) or `AreaExit` (walked onto) asks for another over the EventBus, the screen fades, the old area is freed and the new one is loaded. Because areas are freed, they redraw themselves from `GameState` when they load, which is the same path save/load will use.
- **EventBus autoload** carries cross-system signals (day rollover, money, UI) and `WorldEvent`s (things that happened in the world that NPCs may later perceive).
- **Scene layout:** the game opens on `title_screen.tscn`, which loads `main.tscn`. That holds a `World` slot (filled when it starts: the farm for a new game, the cabin for a loaded one) and a persistent `UI` layer, so areas can be swapped without rebuilding the HUD.
- **Scripted playthroughs** use `tools/test_run.gd`. Run `tools/smoke_test.gd` for the ranch, `tools/field_test.gd` for row work and drought, `tools/town_test.gd` for the trip to town and `tools/carpenter_test.gd` for a job for the carpenter. They can run side by side.
- **Pixel art:** 480x270 base resolution (30 tiles across, the same framing as Stardew Valley), viewport stretch with integer scaling, nearest-neighbor filtering, pixel snapping.
- **Text:** one pixel font for everything, `assets/fonts/dry_creek.fnt`, set as the default in `resources/ui/theme.tres`. It is drawn by hand in `tools/dry_creek_font.txt` (capitals 7 pixels tall) and built by `tools/build_font.gd`. Use it at size 11, or a whole multiple (22) for big text; anything in between would blur. Godot's built-in font is a smooth outline font and is unreadable at this resolution, so it is never used.
- **Physics layers:** 1 world, 2 player, 3 interactable (more added with NPCs and projectiles).
- **Sound:** the `Audio` autoload plays effects by name (`Audio.play(&"chop")`) from `SoundCue` resources in `resources/sounds/`, and music from `MusicPlaylist` resources in `resources/music/`. Tools and debris name their own cues in their data, so a new tool or rock needs no audio code. Volumes are per bus (Music, SFX, Ambience) in `default_bus_layout.tres`. The files are from the Ninja Adventure pack.
- **Period:** everything on screen has to belong on the 1800s frontier: log and plank buildings, hats and bandanas, lanterns, barrels, hay. The art pack is a fantasy/Japanese set, so pack pieces that read modern or East Asian are recoloured or redrawn rather than used as they are (the cowboy and the log cabin are both made this way).
- **Art** comes from the Ninja Adventure pack (CC0) in `assets/ninja_adventure/`, original and recoloured pieces in `assets/derived/`, and code-drawn placeholders in `assets/placeholder/`. `tools/field_art.gd` draws the crops, seed packets and HUD art. `tools/gen_farm_map.gd` builds the TileSet and the farm's map, `tools/gen_town_map.gd` the town's ground, and `tools/town_painter.gd` draws the town's buildings. Every pack is credited in `CREDITS.md`.

## 7. Milestone roadmap

| # | Name | Scope |
|---|---|---|
| **M1** | Farming vertical slice | Movement and camera, farm map, till/plant/water/harvest two crops, inventory and hotbar, day counter, sleep, shipping crate. |
| **M2** | The working day | Crop withering, row work, the broken well, saving on sleep, the title screen, the clock, day and night, stamina, watering can capacity, river refill and debris clearing are in. |
| **M3** | Town and economy | A dialogue box, more shops with stock, riding the train. The large town, the railroad, enterable buildings and townsfolk with homes and daily schedules are already in. |
| **M4** | Combat core | First badlands map with valuables, movement polish (dodge, crouch, vault, smoother turning), rifle and shotgun. Draw/holster, aim line, firing, reloading, the revolver, player health, the rattlesnake and the coyote pack are already in. |
| **M5** | Law and wanted v1 | Perception, townsfolk reactions, witnesses and reporting, bribe/intimidate, bounty, arrest, jail day-skip, pay-off, deputy replacement. |
| **M6** | Animals and seasons | Coop and barn, chickens, cattle, feed, horse and mounting, full season calendar, irrigation, **food and water needs**, **weather** (rain, fog, dust, storms, snow), **more vegetation** that changes by region and season, **outfits** from the tailor. Grass seed: the player sows grass on bare dirt, it spreads, and it is the pasture animals graze (see 3.1). |
| **M7** | Outlaws and escalation | Bandit gangs, bounty board, more weapons (bow, knife, dynamite, second revolver), blacksmith upgrades, posse travel, bounty hunters at the ranch. |
| **M8** | Factions | Tribal and railroad/army reputation, sacred sites, trade, faction-aware witnesses. |
| **M9** | Saloon | Blackjack, then poker; shows and events; rumors that point at content. |
| **M10** | Weird West | Silver mine with procedural floors, supernatural enemies, cannibal gang in the deep canyons. |
| **M11** | Polish | Real art pass, audio, UI pass, balance, settings, export builds. |

Each milestone ends in a playable build and a commit.

### A living country

Built on December 30, 2026, after the open country still felt dead to walk through. Everything here keeps to wherever the rancher is, so the whole map feels lived in for the cost of one meadow.

- **Birds.** Eight kinds of flocks peck, hop, perch, paddle and take off when somebody comes near or fires a gun. Vultures and a hawk circle, and geese and ravens cross high up.
- **Small game.** Cottontails, a roadrunner, lizards, prairie dog towns with lookouts, and trout that jump.
- **Bugs.** Butterflies, dragonflies and grasshoppers by day. Moths at the lamps and fireflies at night.
- **Wind.** Gusts cross the country in waves that bend grass and leaves, carry tumbleweeds and leaves, and move the washing and the town flags.
- **Ground.** Tufts of scanned grass, straw on dry land and wildflowers in patches. They part around the rancher and change with the seasons. The ranch itself stays dirt until the player plants grass.
- **Sound.** Birdsong, crickets, cicadas, frogs, owls and far coyotes come from where they are. Boots sound different on dirt, grass, boards, water and snow.

### A town with people in it

Besides the 32 townsfolk, 19 visitors come in each morning, stroll Main Street alone or in pairs, stop to talk, look in shop windows, and take a room or leave by night. They wear the residents' clothes dyed other colours. A stagecoach and four, a freight wagon, a homesteaders' wagon and three riders go up and down the town road all day (`Traffic.cs`). They keep to their side, stop by the hotel or the store, and wait for people, each other and the train. Two market stalls, a wagon camp and a yard of freight stand by the depot.

### Reasons to ride out

- **Silver Flats**, a deserted mining town north of the road before Halfway Station.
- **Searching.** Trunks, crates and barrels open beside the pack. Things turn up one at a time and drag across. The world doesn't pause. Most boxes fill up again after some days.
- **Treasure maps** mark a lonely spot with an X. Dig there with a hoe or a pickaxe.
- **Rattler Roost**, a hideout east of the tracks. Five masked men warn you once, then shoot from behind cover. They give up if you ride off. Beaten men fall as loose bodies and can be searched. The sheriff pays $15 a head and $75 for the lot. Another gang moves in after five days.
- **Fishing** in the creek, the ranch pond and the pool below the falls. Buy a rod at the store. Cast at water, strike when the float goes under, wind in while the fish rests and give line when it runs. Mornings, evenings and rain are best. Rainbow trout are heaviest below the falls. Now and then the hook brings up something lost.
- **Hollow Hill Mine**, south of the road halfway to town. You walk straight in, with no loading or separate area. Tunnels bend away from the daylight, lamps hang along them, and the camera stays inside the rock. Seven silver seams take four swings of the pickaxe each and come back after six days. There is a foreman's daybook, two boxes to search, and something at the bottom that puts the lamps out.
- **Bandages, jerky, whiskey, silver ore and lockets** are found out there, to use or sell.
- **Running out of health** wakes you at the doctor's in town the next morning, with a bill.

### Real art everywhere

Scanned and modelled art replaces shapes drawn in code, from free libraries where they have good Western pieces and Blender where they don't. Everything stays true to the 1880s and is credited.

- Done: the rancher, the 32 townsfolk, the revolver, and scanned dirt, soil, grass, rock and timber across the world. Trees, bushes, cactus, boulders, logs, stumps and the seven tools. Grass, weeds, flowers, reeds, yucca, water lilies, tilled soil, and corn, beans and hay at every stage. Horses and cattle, with gaits measured from Muybridge's photographs of 1887.
- Done in town: barrels, crates, chairs, trunks, tents, wagons, a stagecoach and a market, 43 pieces in all.
- Done indoors: every room in town, all the homes, the three shops, the cellar and the ranch house. Counters and back bars, iron and wooden beds, stoves, hearths, a forge, a piano, a safe, pews, desks, shelves of goods and books, 54 pieces in all. Pictures, rugs, signs and small things on hooks are still drawn.
- Done: hens and chicks, the cats, Biscuit, coyotes, rattlesnakes, pronghorn, rabbits, prairie dogs, lizards, bats, butterflies and every bird. Grasshoppers and fireflies are still drawn.
- Done: the water. The creek, pond and hot pools have real beds of river stones you see down to, a current, reflections, froth in the shallows, rain rings and winter ice.
- Real boards, brick, stone and glass on every building; a log ranch house (done).
- Buttes and mesas cut to the measured shape of real cliffs, with ledges, cracks and slopes of broken rock (done).
- Then: Gus the prospector.

### Next up, in this order

Agreed on December 30, 2026. One step at a time, each finished before the next.

1. **Revolver aiming and the tool bar.** Done. Shoulder aim with a crosshair, shots in 3D, and the tool bar always on screen.
2. **Solid terrain.** Done. Steep rock stops or slides the player. Rocks, logs, hay bales and crates can be jumped on and stood on, and ledges within reach are climbed. Sprinting is slower and runs on breath. Rocks, buttes, trees, plants and animals were resculpted, and distant ranges stand on the horizon.
3. **Inventory with the character.** Done. The rancher stands beside the pack with eight places to wear things. Hats, bandanas, shirts, vests, coats, trousers, boots, gun belts and the revolver are dragged on and off, and show in the world, on foot and in the saddle. Li Mei the tailor sells 23 pieces and shows each one on you first.
4. **Searching containers.** Contents are revealed one at a time while the world keeps running, then dragged to the pack or tool bar. Randomized loot in some containers comes later.
5. **A bigger world with better places.** Built one at a time: an abandoned mine first, then a bandit camp. A native village is on hold.
6. **A much larger world and ranch.** First step done: the map is twice as long and twice as wide, the town is spread out, and the ranch has nearly three times the ground, wild until it is cleared. Eight open stretches (`Country.Reserved`) are kept free for new places. Saves from the smaller map move over on their own. Original plan: The whole map grows, so distances feel real and a horse matters. The ranch itself becomes several times larger, with room for more buildings and farm land. Most of it starts wild or fenced off and is opened a section at a time by clearing it, by better tools and by progress in the story.
7. **Walk-in buildings.** Doors swing open and the player walks straight inside with no scene change. Windows show the street outside, and the inside can be seen from the street. Each building has to be as big outside as its rooms are inside.
8. **Conversations with choices.** Done. Talking to someone opens three or four replies: their life, news from around town, work they need done, places worth visiting, and a look at their wares if they sell. Answers change with the day, the weather and what the player has done. Town orders can be taken and delivered by talking, and Doc Marlow treats wounds for cash.

When the player's health runs out they wake at the doctor's office in town, who charges some cash. Not built yet. For now they still wake at home.
