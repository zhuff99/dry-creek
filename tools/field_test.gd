extends "res://tools/test_run.gd"
## godot --headless -s tools/field_test.gd
## Runs on a fresh ranch and uses the isolated save slot from TestRun.

const HOME := Vector2i(18, 18)
const MID := HOME + Vector2i.UP
const SIDE := MID + Vector2i.LEFT
const END := MID + Vector2i.RIGHT


func _run() -> void:
	var main := await _start_game()
	var grid: Node = _world.area.get_node("FarmGrid")
	var user := _player().get_node("ItemUser")
	var farm: RefCounted = _state.farm
	await _shot("dawn")
	_clock.minutes = 12 * 60
	_player().global_position = grid.cell_center(HOME) + Vector2(0, 4)
	await _physics_frames(3)
	Input.action_press(&"split_stack")
	_state.select_slot(0)
	var before: float = _state.stamina
	var cost: float = _state.selected_stack().item.stamina_cost
	# Send a real modified mouse event through the viewport, with a known
	# target even when running headless without a system pointer.
	user.target_cell = MID
	var click := InputEventMouseButton.new()
	click.position = Vector2(240, 122)
	click.button_index = MOUSE_BUTTON_LEFT
	click.shift_pressed = true
	click.pressed = true
	root.push_input(click, true)
	click.pressed = false
	root.push_input(click, true)
	await _until_idle(_player())
	_check(farm.is_tilled(SIDE) and farm.is_tilled(END) and farm.is_tilled(MID), "one swing works a row")
	_check(is_equal_approx(before - _state.stamina, cost * 3), "each tile costs stamina")
	_state.select_slot(2)
	await user.use_item_at(SIDE)
	_check(_state.selected_stack().count == 9 and farm.crop_cells().size() == 3, "plant from a corner, spending exactly three seeds")
	_state.select_slot(1)
	_state.inventory.set_charge(1, 2)
	user.use_item_at(MID)
	_state.select_slot(3)
	await _until_idle(_player())
	_check(farm.get_plot(MID).watered and farm.get_plot(SIDE).watered and not farm.get_plot(END).watered,
			"a short can prioritizes the target and stays bound through a tool switch")
	_check(_state.inventory.get_slot(1).charge == 0, "no free water")
	_state.select_slot(0)
	_state.stamina = cost
	await user.use_item_at(HOME + Vector2i.DOWN)
	_check(farm.plots.size() == 4, "one swing left works just one tile")
	_state.rest_fully()
	_state.select_slot(3)
	_state.inventory.remove_from_slot(3, 11)
	farm.till(HOME + Vector2i.ONE)
	await user.use_item_at(HOME + Vector2i.DOWN)
	_check(_state.selected_stack() == null and farm.crop_cells().size() == 4, "the last seed only plants one crop")
	_state.select_slot(0)
	var east := HOME + Vector2i.RIGHT
	var vertical: Array = user._work_cells(grid, east, user.action_at(east))
	_check(vertical == [east], "a vertical row skips occupied soil on both ends")
	_state.select_slot(1)
	_state.inventory.set_charge(1, 20)
	var north: Array = user._work_cells(grid, END, user.action_at(END))
	_check(north == [END], "already watered plants are skipped")
	Input.action_release(&"split_stack")
	await _sleep()
	_check(farm.get_plot(END).dry_days == 1 and farm.get_plot(MID).days_grown == 1, "first missed day only stalls growth")
	await _sleep()
	var report: Label = main.get_node("UI/DayTransition/Label")
	_check(farm.get_plot(END).at_risk() and report.text.contains("Water 2"), "second miss warns before loss")
	await _shot("warning")
	var saved: Dictionary = farm.to_save()
	var restored: RefCounted = farm.get_script().new()
	restored.from_save(saved)
	_check(restored.get_plot(END).at_risk(), "drought survives a save and reload")
	saved.plots["19,17"].erase("dry_days")
	restored.from_save(saved)
	_check(restored.get_plot(END).dry_days == 0, "pre-drought saves get a fresh start")
	farm.water(END)
	await _sleep()
	_check(farm.get_plot(END).dry_days == 0 and farm.get_plot(END).days_grown == 1, "watering rescues a stressed plant")
	var lost := HOME + Vector2i.DOWN
	_check(farm.can_plant(lost) and report.text.contains("1 plant withered"), "third miss leaves reusable soil")
	_check(farm.eat_crop(SIDE) and farm.get_plot(SIDE).dry_days == 0, "wildlife leaves no drought behind")
	# A field with successive planting dates, including a safe ripe crop.
	for y: int in [16, 19]:
		for x: int in range(20, 26):
			var tile := Vector2i(x, y)
			grid.till(tile)
			grid.plant(tile, _db.get_crop(&"corn" if y == 16 else &"beans"))
			farm.get_plot(tile).days_grown = mini(x - 20, grid.crop_at(tile).days_to_mature)
			farm.water(tile)
	_state.select_slot(1)
	_state.inventory.set_charge(1, 20)
	_clock.minutes = 10 * 60
	await _frames(4)
	await _shot("field")
	_player().global_position = grid.cell_center(Vector2i(22, 21))
	Input.action_press(&"split_stack")
	_state.select_slot(0)
	await _frames(3)
	_check(user._row_cursors[0].visible and user._row_cursors[1].visible,
			"both extra tiles are visible on an open row")
	await _shot("row")
	Input.action_release(&"split_stack")
	_player().global_position = grid.cell_center(HOME) + Vector2(0, 4)
	_clock.minutes = 18 * 60 + 30
	await _frames(4)
	await _shot("evening")
	_clock.minutes = 21 * 60
	await _frames(4)
	await _shot("night")
	for i: int in 4:
		farm.advance_day()
	var ripe := Vector2i(25, 19)
	_check(farm.can_harvest(ripe), "ripe plants can wait for picking")
	farm.harvest(ripe)
	_check(not farm.can_harvest(ripe) and farm.get_plot(ripe).dry_days == 0, "beans regrow with no drought debt")
	_player().global_position = grid.cell_center(Vector2i(13, 4))
	_clock.minutes = 9 * 60
	await _frames(5)
	await _shot("river")
	_delete_saves(root.get_node("SaveGame"))
	_finish("FIELD TEST")
