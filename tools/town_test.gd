extends "res://tools/test_run.gd"
## Dev tool: plays the trip to town by script and checks it: the road there
## and back, the street, the people, the store and what is bought and sold.
##
##   godot --headless --path . -s res://tools/town_test.gd -- <screenshot_folder>
##
## See smoke_test.gd for the ranch, and test_run.gd for what they share.

const FARM := "res://scenes/world/farm.tscn"
const TOWN := "res://scenes/world/town.tscn"
const STORE := "res://scenes/world/general_store.tscn"
const BUILDINGS: Array[String] = ["Sheriff", "GeneralStore", "Saloon", "Carpenter", "Blacksmith"]

var _db: Node
var _world: Node


func _run() -> void:
	var main: Node = await _start_game()
	_db = root.get_node("ItemDB")
	_world = main.get_node("World")
	var toast: Label = main.get_node("UI/HUD/ToastRow/ToastLabel")

	# --- What a new game has, and has to buy.
	_check(_state.money == 150, "a new game starts with $150 ($%d)" % _state.money)
	var tools_owned := 0
	for id: StringName in [&"axe", &"pickaxe", &"scythe", &"hammer", &"saw"]:
		tools_owned += _state.inventory.count_of(_db.get_item(id))
	_check(tools_owned == 0 and _state.inventory.count_of(_db.get_item(&"hoe")) == 1
			and _state.inventory.count_of(_db.get_item(&"watering_can")) == 1, "with a hoe and a can, but no other tools")
	_check(_state.inventory.count_of(_db.get_item(&"corn_seeds")) == 12 and _state.inventory.count_of(_db.get_item(&"revolver_rounds")) == 24,
			"and with seed and cartridges")
	_world.area.get_node("Wildlife").clear()

	# --- The road: walk off the farm's east edge, and back again.
	_player().global_position = Vector2(730, 226)
	await _physics_frames(3)
	await _walk_until_moved(&"move_right")
	_check(_world.area.name == "Town", "walking off the east end of the road leads to town")
	_check(_player().global_position.distance_to(_spawn("ranch_road")) < 6.0 and _player().facing == Vector2.RIGHT,
			"arriving on Main Street, facing it")
	await _physics_frames(30)
	_check(_world.area.name == "Town" and not paused, "and not sent straight back")
	await _shot("30_town_west")
	await _walk_until_moved(&"move_left")
	_check(_world.area.name == "Farm", "walking back west leads home to the ranch")
	_check(_player().global_position.distance_to(_spawn("town_road")) < 6.0, "at the end of its road")
	await _physics_frames(30)
	_check(_world.area.name == "Farm", "and stays there")
	_world.area.get_node("Wildlife").clear()
	await _walk_until_moved(&"move_right")
	var town: Node2D = _world.area
	_check(town.name == "Town", "and town is still there")
	_check(not town.indoors, "(it is outdoors: lit by the sky)")

	# --- The buildings.
	_clock.minutes = 10 * 60.0
	# (Everyone holds still for this, out of the way.)
	for person: Node in get_nodes_in_group(&"townsfolk"):
		person._wait = 1000.0
	for building: String in BUILDINGS:
		var body: Node2D = town.get_node("Entities/" + building)
		_player().global_position = body.global_position + Vector2(20, 50)
		await _physics_frames(2)
		Input.action_press(&"move_up")
		await _physics_frames(70)
		Input.action_release(&"move_up")
		var up: float = _player().global_position.y - body.global_position.y
		_check(up > 0.0 and up < 14.0, "%s: you can walk up onto the boardwalk, and the wall stops you (%.1f)" % [building, up])
	for building: String in ["Sheriff", "Saloon", "Carpenter"]:
		_player().global_position = town.get_node("Entities/" + building).global_position + Vector2(0, 8)
		await _until_clear(_player().global_position)
		await _press_interact_with(town.get_node("Entities/%s/Door" % building))
		_check(_world.area == town and toast.text == town.get_node("Entities/%s/Door" % building).text,
				"%s: the door says why it is shut" % building)
	_player().global_position = Vector2(700, 222)
	await _physics_frames(2)
	Input.action_press(&"move_right")
	await _physics_frames(60)
	Input.action_release(&"move_right")
	_check(_world.area == town and _player().global_position.x < 752.0, "the road east is closed for now")

	for person: Node in get_nodes_in_group(&"townsfolk"):
		person._wait = 0.0
	await _check_townsfolk(town, toast)
	await _check_store(main, toast)
	await _check_night_in_town(main)
	_finish("TOWN TEST")


## The people: what they say, that nothing stands in their way, and that they
## go home at night.
func _check_townsfolk(town: Node2D, toast: Label) -> void:
	var folk: Array[Node] = get_nodes_in_group(&"townsfolk")
	_check(folk.size() == 4, "four people are about in town (%d)" % folk.size())
	var ada: Node2D = town.get_node("Entities/Settler")
	_player().global_position = ada.global_position + Vector2(14, 0)
	await _physics_frames(3)
	await _press_interact_with(ada.get_node("Interactable"))
	var first := toast.text
	_check(first.begins_with("Ada Finch: ") and first.contains(ada.data.lines[0]), "Ada has something to say (%s)" % first)
	_check(ada._sprite.frame_coords.x == 3, "and turns to face you")
	await _press_interact_with(ada.get_node("Interactable"))
	_check(toast.text != first and toast.text.contains(ada.data.lines[1]), "and something else the next time")
	await _toggle_gun()
	await _press_interact_with(ada.get_node("Interactable"))
	_check(toast.text.contains(ada.data.armed_line), "with a gun drawn she has only one thing to say (%s)" % toast.text)
	await _toggle_gun()
	_check(not _player().armed, "(the gun is holstered)")

	# Every walk they might take is clear of walls, rails and barrels.
	_player().global_position = Vector2(250, 380)
	await _physics_frames(2)
	var began: Dictionary = {}
	for person: Node2D in folk:
		began[person] = person.global_position
	var blocked: Array[String] = []
	for person: Node2D in folk:
		var starts: Array[Vector2] = [began[person]]
		starts.append_array(Array(person.stroll))
		for from: Vector2 in starts:
			for to: Vector2 in person.stroll:
				if not _clear_walk(person, from, to, folk):
					blocked.append("%s %s-%s" % [person.name, from, to])
			if not _clear_walk(person, from, person.way_home[0], folk):
				blocked.append("%s %s-home" % [person.name, from])
		for i: int in range(1, person.way_home.size()):
			if not _clear_walk(person, person.way_home[i - 1], person.way_home[i], folk):
				blocked.append("%s home step %d" % [person.name, i])
	_check(blocked.is_empty(), "nothing stands in the way of anyone's walk (%s)" % ", ".join(blocked))
	Engine.time_scale = 6.0
	await create_timer(14.0).timeout
	var moved := 0
	for person: Node2D in folk:
		if person.global_position.distance_to(began[person]) > 4.0 or person._walk_time > 0.0:
			moved += 1
	_check(moved >= 3, "they stroll about (%d of 4 on the move)" % moved)
	await _shot("31_town_street")

	_clock.minutes = 20 * 60 + 1.0
	var waited := 0.0
	while waited < 60.0 and folk.any(func(person: Node) -> bool: return not person.indoors):
		await create_timer(1.0).timeout
		waited += 1.0
	var still_out := folk.filter(func(person: Node) -> bool: return not person.indoors)
	_check(still_out.is_empty(), "in the evening they all walk home (%d still out after %d seconds)" % [still_out.size(), waited])
	Engine.time_scale = 3.0
	await _shot("32_town_night")


func _check_store(main: Node, toast: Label) -> void:
	var town: Node2D = _world.area
	var door: Node = town.get_node("Entities/GeneralStore/Door")
	_clock.minutes = 21 * 60.0
	_player().global_position = door.global_position + Vector2(0, 2)
	await _physics_frames(3)
	await _press_interact_with(door)
	_check(_world.area == town and toast.text.contains("6 AM to 8 PM"), "the store is locked at night, with its hours on the door (%s)" % toast.text)
	_clock.minutes = 9 * 60.0
	await _press_interact_with(door)
	await _until_running()
	_check(_world.area.name == "GeneralStore" and _world.area.scene_file_path == STORE, "by day the door leads in")
	var panel: Control = main.get_node("UI/ShopPanel")
	var trade: Node2D = _world.area.get_node("Trade")
	var player := _player()
	Input.action_press(&"move_up")
	await _physics_frames(60)
	Input.action_release(&"move_up")
	_check(player.global_position.y > trade.global_position.y - 5.0, "the counter is between you and Amos (y=%.1f)" % player.global_position.y)
	_check(main.get_node("UI/HUD/Bottom/PromptLabel").text.contains("Trade"), "and offers to trade")
	await _shot("33_store")
	await _toggle_gun()
	await _press_interact_with(trade)
	_check(not panel.visible and toast.text.contains("Amos Pruitt"), "Amos will not serve an armed customer")
	await _toggle_gun()
	await _press_interact_with(trade)
	_check(panel.visible and not paused and _state.menu_open, "stepping up to the counter opens the shop, and the game keeps running")

	# --- Buying.
	var scythe: Resource = _db.get_item(&"scythe")
	var axe: Resource = _db.get_item(&"axe")
	var seeds: Resource = _db.get_item(&"corn_seeds")
	var unpriced := 0
	for item: Resource in panel.shop.stock:
		if item.buy_price <= 0 or item.buy_price <= item.sell_price or panel.item_button(item.id) == null:
			unpriced += 1
	_check(unpriced == 0 and panel.shop.stock.has(axe), "everything on the shelf is shown and has a fair price")
	await _shot("34_buying")
	# Through the mouse, as a player would.
	await _click(_centre(panel.item_button(&"scythe")))
	_check(_state.inventory.count_of(scythe) == 1 and _state.money == 150 - scythe.buy_price,
			"a click buys a scythe ($%d left)" % _state.money)
	_check(main.get_node("UI/HUD/TopBar/MoneyLabel").text == "$%d" % _state.money, "and the money on screen goes down")
	await _click(_centre(panel.item_button(&"axe")))
	_check(_state.inventory.count_of(axe) == 0 and _state.money == 150 - scythe.buy_price and toast.text.contains("afford"),
			"what you cannot afford you do not get")
	var before: int = _state.inventory.count_of(seeds)
	var affordable: int = _state.money / seeds.buy_price
	Input.action_press(&"split_stack")
	await _click(_centre(panel.item_button(&"corn_seeds")))
	Input.action_release(&"split_stack")
	_check(affordable < 10 and _state.inventory.count_of(seeds) == before + affordable and _state.money >= 0,
			"Shift-click buys ten, or as many as you can pay for (%d)" % affordable)

	# --- Selling.
	var pelt: Resource = _db.get_item(&"coyote_pelt")
	var corn: Resource = _db.get_item(&"corn")
	_state.inventory.add_item(pelt, 3)
	_state.inventory.add_item(corn, 5)
	await _click(_centre(panel.get_node("Margin/VBox/Tabs/Sell")))
	_check(panel.selling and panel.item_button(&"coyote_pelt") != null and panel.item_button(&"corn") != null,
			"the Sell tab shows what you carry that is worth something")
	_check(panel.item_button(&"scythe") == null and panel.item_button(&"corn_seeds") == null, "and not your tools or seed")
	await _shot("35_selling")
	var money: int = _state.money
	await _click(_centre(panel.item_button(&"coyote_pelt")))
	_check(_state.inventory.count_of(pelt) == 2 and _state.money == money + pelt.sell_price, "a click sells one, paid on the spot")
	Input.action_press(&"split_stack")
	await _click(_centre(panel.item_button(&"corn")))
	Input.action_release(&"split_stack")
	_check(_state.inventory.count_of(corn) == 0 and _state.money == money + pelt.sell_price + 5 * corn.sell_price,
			"Shift-click sells the lot")
	_check(panel.item_button(&"corn") == null and _state.shipping_bin.is_empty(), "and it is gone from the list")
	_state.inventory.remove_item(pelt, 99)
	await _frames(2)
	_check(panel.get_node("Margin/VBox/Empty").visible, "with nothing to sell, it says so")

	# --- A full backpack is not charged for what does not fit.
	panel.show_side(false)
	_state.add_money(1000)
	var kept: Array = _state.inventory.to_save()
	for i: int in _state.inventory.size():
		if _state.inventory.get_slot(i) == null:
			_state.inventory._slots[i] = load("res://scripts/inventory/item_stack.gd").new(_db.get_item(&"hoe"), 1)
	money = _state.money
	_check(panel.buy(axe, 1) == 0 and _state.money == money and toast.text.contains("full"), "with a full backpack nothing is bought or paid for")
	_state.inventory.from_save(kept)
	_check(panel.buy(axe, 10) == 1 and _state.inventory.count_of(axe) == 1, "tools are bought one at a time")

	# --- Leaving the counter, and leaving the store.
	await _press_interact_with(trade)
	_check(not panel.visible and not _state.menu_open, "using the counter again closes the shop")
	await _press_interact_with(trade)
	_press(&"toggle_inventory")
	await _frames(3)
	_check(not panel.visible and main.get_node("UI/InventoryPanel").visible, "opening the backpack closes it too")
	_press(&"toggle_inventory")
	await _frames(3)
	await _press_interact_with(trade)
	_check(panel.visible, "(open again)")
	player.global_position = Vector2(30, 132)
	await _physics_frames(3)
	await _frames(2)
	player.global_position = Vector2(140, 134)
	await _physics_frames(3)
	await _frames(2)
	_check(not panel.visible, "walking away ends the business")
	_clock.minutes = 20 * 60 + 30.0
	player.global_position = trade.global_position + Vector2(0, 5)
	await _physics_frames(3)
	await _press_interact_with(trade)
	_check(not panel.visible and toast.text.contains("closed"), "after eight Amos has shut up shop")
	player.global_position = _spawn("door")
	await _physics_frames(3)
	await _press_interact_with(_world.area.get_node("Door"))
	await _until_running()
	_check(_world.area.name == "Town" and _player().global_position.distance_to(_spawn("store_door")) < 6.0,
			"but the way out is never locked, and leads to the boardwalk")
	_check(root.get_node("Audio").play_counts.get(&"coins", 0) > 0, "coins were heard changing hands")


func _check_night_in_town(main: Node) -> void:
	# Something dropped in the street is saved with everything else.
	_bus.item_drop_requested.emit(2, 1)
	await _physics_frames(2)
	_check(_state.ground_items_in(TOWN).size() == 1, "something dropped in the street lies there")
	_clock.minutes = 23 * 60.0
	await create_timer(5.0).timeout
	_check(get_nodes_in_group(&"coyotes").is_empty() and _world.area.name == "Town", "no coyotes come into town")
	_check(get_nodes_in_group(&"townsfolk").all(func(person: Node) -> bool: return person.indoors), "and nobody else is about at that hour")
	var money: int = _state.money
	var day: int = _clock.day
	_clock.minutes = 26 * 60 - 0.5
	for i: int in 240:
		if paused:
			break
		await process_frame
	await _until_running()
	_check(_world.area.name == "CabinInterior" and _clock.day == day + 1 and _state.money == money - int(money * 0.1),
			"stay in town past two and you wake at home, a tenth poorer")
	var saves: Node = root.get_node("SaveGame")
	var before: String = JSON.stringify(saves.snapshot(), "", false, true)
	_check(saves.load_game() and JSON.stringify(saves.snapshot(), "", false, true) == before and _state.ground_items_in(TOWN).size() == 1,
			"and the night's save remembers the trip")
	_world.change_area(TOWN, &"ranch_road")
	await _until_running()
	_check(get_nodes_in_group(&"townsfolk").all(func(person: Node) -> bool: return not person.indoors), "in the morning everyone is out again")
	_check(get_nodes_in_group(&"ground_items").size() == 1, "and what was dropped is still in the street")
	main.queue_free()
	await _frames(2)
	_delete_saves(saves)


# --- helpers -----------------------------------------------------------------

func _player() -> Node2D:
	return _world.area.player


func _spawn(spawn: String) -> Vector2:
	return _world.area.get_node("Spawns/" + spawn).global_position


## Holds a direction until the player has walked into another area.
func _walk_until_moved(action: StringName) -> void:
	var from: Node = _world.area
	Input.action_press(action)
	for i: int in 300:
		await physics_frame
		if paused or _world.area != from:
			break
	Input.action_release(action)
	await _until_running()


func _until_running() -> void:
	await _frames(3)
	while paused:
		await process_frame
	await _frames(3)


## Waits (briefly) for anyone standing at `where` to move on.
func _until_clear(where: Vector2) -> void:
	for person: Node2D in get_nodes_in_group(&"townsfolk"):
		if person.global_position.distance_to(where) < 24.0:
			person.global_position += Vector2(40, 20)
	await _physics_frames(3)


## Presses the interact key, having made sure `thing` is what it will reach.
func _press_interact_with(thing: Node) -> void:
	var interactor: Node = _player().get_node("Interactor")
	for i: int in 30:
		if interactor._current == thing:
			break
		await process_frame
	if interactor._current != thing:
		_check(false, "(%s is out of reach)" % thing.get_path())
	_press(&"interact")
	await _frames(3)
	_release(&"interact")
	await _frames(1)


func _toggle_gun() -> void:
	_press(&"toggle_weapon")
	await _frames(3)
	_release(&"toggle_weapon")
	await _frames(2)


func _click(at: Vector2) -> void:
	for down: bool in [true, false]:
		var event := InputEventMouseButton.new()
		event.button_index = MOUSE_BUTTON_LEFT
		event.button_mask = MOUSE_BUTTON_MASK_LEFT if down else 0
		event.pressed = down
		event.position = at
		event.global_position = at
		root.push_input(event, true)
		await process_frame
	await _frames(2)


## True if `person` could walk straight from one place to the other.
func _clear_walk(person: Node2D, from: Vector2, to: Vector2, folk: Array[Node]) -> bool:
	var query := PhysicsShapeQueryParameters2D.new()
	query.shape = person._shape.shape
	query.collision_mask = 1 | 16
	query.transform = Transform2D(0.0, from + person._shape.position)
	query.motion = to - from
	var ignore: Array[RID] = []
	for other: Node in folk:
		ignore.append(other.get_rid())
	query.exclude = ignore
	var space := person.get_world_2d().direct_space_state
	return space.intersect_shape(query, 1).is_empty() and space.cast_motion(query)[0] >= 1.0
