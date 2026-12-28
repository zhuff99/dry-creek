extends "res://tools/test_run.gd"
## Dev tool: plays a visit to the carpenter by script and checks it: his shop,
## ordering work, the night it is done in, and the mended well on the ranch.
##
##   godot --headless --path . -s res://tools/carpenter_test.gd -- <screenshot_folder>
##
## See test_run.gd for what the playthroughs share.

const FARM := "res://scenes/world/farm.tscn"
const TOWN := "res://scenes/world/town.tscn"
const CARPENTER := "res://scenes/world/carpenter_shop.tscn"
## The tile of the ranch's well that is clicked on, and one to do it from.
const WELL_CELL := Vector2i(14, 19)
const BY_THE_WELL := Vector2i(14, 20)
## Where the test puts up a length of fence.
const FENCE_CELL := Vector2i(18, 20)


func _run() -> void:
	var main: Node = await _start_game()
	var toast: Label = main.get_node("UI/HUD/ToastRow/ToastLabel")
	_world.change_area(TOWN, &"ranch_road")
	await _until_running()
	var door: Node = _world.area.get_node("Entities/Carpenter/Door")
	_clock.minutes = 7 * 60.0
	_player().global_position = door.global_position + Vector2(0, 2)
	await _physics_frames(3)
	await _press_interact_with(door)
	_check(_world.area.name == "Town" and toast.text.contains("8 AM to 6 PM"), "the carpenter opens at eight (%s)" % toast.text)
	_clock.minutes = 9 * 60.0
	await _press_interact_with(door)
	await _until_running()
	_check(_world.area.scene_file_path == CARPENTER, "and then his door leads in")
	var panel: Control = main.get_node("UI/JobPanel")
	var order: Button = panel.get_node("Margin/VBox/Order")
	var trade: Node2D = _world.area.get_node("Trade")
	var player := _player()
	Input.action_press(&"move_up")
	await _physics_frames(60)
	Input.action_release(&"move_up")
	_check(player.global_position.y > trade.global_position.y - 5.0, "the bench is between you and Elias")
	await _toggle_gun()
	await _press_interact_with(trade)
	_check(not panel.visible and toast.text.contains("Elias Boone"), "he will not deal with an armed customer either")
	await _toggle_gun()
	await _press_interact_with(trade)
	_check(panel.visible and not paused and not main.get_node("UI/ShopPanel").visible, "using the bench opens his list of jobs, not the shop screen")

	# --- The well: money and materials, or nothing happens.
	var works: RefCounted = _state.works
	var well: Resource = load("res://resources/jobs/well.tres")
	var mending: Resource = load("res://resources/jobs/mending.tres")
	var wood: Resource = _db.get_item(&"wood")
	var stone: Resource = _db.get_item(&"stone")
	_state.inventory.remove_item(wood, 999)
	_state.inventory.remove_item(stone, 999)
	_state.add_money(1000 - _state.money)
	await _frames(2)
	_check(order.disabled and works.problem_with(well).contains("wood"), "without the wood the well cannot be ordered")
	await _click(_centre(order))
	_check(not works.order(well) and _state.money == 1000 and works.ordered.is_empty(), "and nothing is charged for trying")
	_state.inventory.add_item(wood, 9)
	_state.inventory.add_item(stone, 10)
	_state.add_money(-900)
	await _frames(2)
	_check(order.disabled and not works.order(well) and _state.inventory.count_of(wood) == 9, "nor without the money, and the materials are kept")
	_state.add_money(900)
	await _frames(2)
	await _shot("36_carpenter")
	await _click(_centre(order))
	_check(_state.money == 1000 - well.price and _state.inventory.count_of(wood) == 1 and _state.inventory.count_of(stone) == 0,
			"with both, a click takes $%d, 8 wood and 10 stone" % well.price)
	_check(works.is_ordered(well) and not works.is_done(&"well") and panel.get_node("Margin/VBox/Status").text.contains("by morning"), "and Elias says when it will be done")
	_check(not order.visible and not works.order(well) and _state.money == 1000 - well.price, "it cannot be paid for twice")

	# --- Mending, priced by the damage.
	await _click(_centre(panel.job_button(&"mending")))
	_check(order.disabled and panel.get_node("Margin/VBox/Status").text.contains("Nothing"), "with nothing broken there is nothing to mend")
	_state.damage_cabin(2)
	_state.farm.build(FENCE_CELL, _db.get_buildable(&"fence"))
	_state.farm.damage_built(FENCE_CELL, 1)
	panel.choose(mending)
	_check(works.price_of(mending) == 3 * mending.price and panel.get_node("Margin/VBox/Price").text == "$15", "three blows to mend cost three times the price of one ($%d)" % works.price_of(mending))
	await _shot("37_mending")
	await _click(_centre(order))
	_check(_state.money == 1000 - well.price - 15 and works.is_ordered(mending), "it is ordered too")
	_check(_state.cabin_damage == 2 and _state.farm.built_damage.size() == 1, "and nothing is mended before the night")
	player.global_position = _spawn("door")
	await _physics_frames(3)
	await _frames(3)
	_check(not panel.visible or player.global_position.distance_to(trade.global_position) <= 60.0, "(the list closes when you walk away)")
	await _press_interact_with(_world.area.get_node("Door"))
	await _until_running()
	_check(_world.area.name == "Town" and _player().global_position.distance_to(_spawn("carpenter_door")) < 6.0 and not panel.visible,
			"the way out leads to his boardwalk, with the list put away")

	# --- The same evening, the well is still a ruin.
	_world.change_area(FARM, &"town_road")
	await _until_running()
	_world.area.get_node("Wildlife").clear()
	var grid: Node = _world.area.get_node("FarmGrid")
	var ruin: Node = _world.area.get_node("Entities/Well")
	var can: Resource = _db.get_item(&"watering_can")
	_state.select_slot(_to_hotbar(can))
	_state.inventory.set_charge(_state.selected_slot, 0)
	_player().global_position = grid.cell_center(BY_THE_WELL)
	await _physics_frames(3)
	var user: Node = _player().get_node("ItemUser")
	_check(ruin.covers_cell(grid, WELL_CELL) and not grid.can_draw_water(WELL_CELL) and user.action_at(WELL_CELL) == 0,
			"the caved-in well gives no water")
	_check(not grid.can_till(WELL_CELL) and not grid.can_build(WELL_CELL), "and the ground under it is not for planting")
	await _press_interact_with(ruin.get_node("Look"))
	_check(toast.text.contains("carpenter"), "looking at it says who to see (%s)" % toast.text)
	await _shot("38_well_broken")
	var before_night: int = _state.money
	await _sleep()
	_check(works.is_done(&"well") and works.ordered.is_empty() and _state.money == before_night, "by morning the well is done, and nothing more is owed")
	_check(main.get_node("UI/DayTransition/Label").text.contains(well.done_text), "the night screen says so")
	_check(_state.cabin_damage == 0 and _state.farm.built_damage.is_empty() and _state.farm.is_built(FENCE_CELL), "the cabin and the fence are whole again")
	_check(is_equal_approx(_state.stamina_ceiling, _state.max_stamina), "and the first night's sleep in the mended cabin is a good one")
	_check(works.problem_with(well) == "Done." and works.problem_with(mending).contains("Nothing"), "the well is off the list, and mending can be asked for again")

	# --- Filling up at it, through the mouse.
	_world.change_area(FARM, &"cabin_door")
	await _until_running()
	_world.area.get_node("Wildlife").clear()
	grid = _world.area.get_node("FarmGrid")
	_player().global_position = grid.cell_center(BY_THE_WELL)
	await _physics_frames(3)
	user = _player().get_node("ItemUser")
	_check(grid.can_draw_water(WELL_CELL) and not grid.is_water(WELL_CELL), "the mended well has water (and does not sound like a river)")
	await _shot("39_well_mended")
	await user.use_item_at(WELL_CELL)
	_check(_state.selected_stack().charge == can.capacity and toast.text.contains("filled"), "the watering can fills up there")
	_check(user.action_at(WELL_CELL) == 0, "and a full can needs no more")

	# --- Kept in the save, and an older save without it still loads.
	var saves: Node = root.get_node("SaveGame")
	var kept: Dictionary = _state.to_save()
	_check(saves.load_game() and _state.works.is_done(&"well"), "the save remembers the well")
	var older := kept.duplicate(true)
	older.erase("works")
	_state.new_game()
	_state.from_save(older)
	_check(not _state.works.is_done(&"well") and _state.money == int(kept.money), "a save from before there was a carpenter loads with the well broken")
	_state.new_game()
	_state.from_save(kept)
	_check(_state.works.is_done(&"well"), "(and back to where we were)")
	main.queue_free()
	await _frames(2)
	_delete_saves(saves)
	_finish("CARPENTER TEST")
