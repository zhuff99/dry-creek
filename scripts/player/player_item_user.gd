extends Node2D
## Hotbar selection and using the selected item on a tile.
##
## The target is the tile under the mouse, clamped to the tiles touching the
## player. A cursor shows it: bright when the click would do something.
## Holding the button keeps working, one use after another.

enum Action { NONE, HARVEST, TILL, WATER, REFILL, PLANT, CLEAR, REPAIR, BUILD }

## How many tiles away from the player a tile can be targeted.
const REACH := 1
const CURSOR_VALID := Color("ffe899")
const CURSOR_INVALID := Color("ff766295")
const ROW_ACTIONS := [Action.TILL, Action.PLANT, Action.WATER]
## What mending is done with: one of these for each point of damage.
const REPAIR_ITEM := &"wood"
const GHOST_TINT := Color(1, 1, 1, 0.55)

var target_cell: Vector2i

var _farm_grid: FarmGrid
## True from a click that reached the world until the button is let go.
var _primary_held: bool = false
var _row_cursors: Array[Sprite2D] = []
var _hint := ""

@onready var _player: Player = owner
@onready var _animator: PlayerToolAnimator = owner.get_node("ToolAnimator")
@onready var _cursor: Sprite2D = $TileCursor
## A see-through picture of what the saw is about to build.
@onready var _ghost: Sprite2D = $BuildGhost


func _ready() -> void:
	# Hidden until the first frame places it; a new area arrives paused.
	_cursor.hide()
	for i: int in 2:
		var extra := _cursor.duplicate() as Sprite2D
		add_child(extra)
		_row_cursors.append(extra)
	_ghost.hide()
	_ghost.modulate = GHOST_TINT


func _process(_delta: float) -> void:
	var grid := _get_farm_grid()
	for extra: Sprite2D in _row_cursors:
		extra.hide()
	# No tile work indoors, with a gun in hand, or with the backpack open.
	if grid == null or _player.armed or GameState.menu_open:
		_cursor.hide()
		_ghost.hide()
		_set_hint("")
		_primary_held = false
		return
	var player_cell := grid.cell_at(_player.global_position)
	var offset := grid.cell_at(get_global_mouse_position()) - player_cell
	target_cell = player_cell + offset.clampi(-REACH, REACH)
	_cursor.global_position = grid.cell_center(target_cell)
	var action := action_at(target_cell)
	var usable := action != Action.NONE and GameState.can_exert(stamina_cost_of(action))
	_cursor.modulate = CURSOR_VALID if usable else CURSOR_INVALID
	if usable and action == Action.WATER:
		_cursor.modulate = Color("83eaff")
	elif action == Action.PLANT:
		_cursor.modulate = Color("bcfc8a")
	var cells := _work_cells(grid, target_cell, action)
	for i: int in range(1, cells.size()):
		var extra := _row_cursors[i - 1]
		extra.global_position = grid.cell_center(cells[i])
		extra.modulate = _cursor.modulate
		extra.show()
	_set_hint(_field_hint(grid, target_cell, action, cells.size()))
	# No cursor at all while holding something that never acts on tiles.
	_cursor.visible = usable or _holding_farm_item() or grid.crop_at(target_cell) != null
	_show_ghost(grid)

	if _primary_held:
		if not Input.is_action_pressed(&"primary_action"):
			_primary_held = false
		elif usable and not _player.busy:
			use_item_at(target_cell)


func _exit_tree() -> void:
	_set_hint("")


func _set_hint(text: String) -> void:
	if text != _hint:
		_hint = text
		EventBus.field_hint_changed.emit(text)


func _field_hint(grid: FarmGrid, cell: Vector2i, action: Action, count: int) -> String:
	var crop := grid.crop_at(cell)
	if action == Action.HARVEST:
		return "Pick %s" % crop.display_name
	if action == Action.REFILL:
		return "Fill watering can"
	if crop != null:
		var plot := GameState.farm.get_plot(cell)
		if plot.at_risk():
			return "%s - water today or it will wither!" % crop.display_name
		var status := "Watered" if plot.watered else "Needs water"
		if action == Action.WATER:
			status = "Water x%d" % count if count > 1 else "Water  -  Shift-click for a row"
		return "%s  %d/%d  -  %s" % [crop.display_name, plot.days_grown, crop.days_to_mature, status]
	if action in ROW_ACTIONS:
		var verb: String = {Action.TILL: "Till", Action.WATER: "Water", Action.PLANT: "Plant"}[action]
		return "%s  x%d" % [verb, count] if count > 1 else "%s  -  Shift-click for a row" % verb
	if GameState.farm.is_tilled(cell):
		return "Plant seeds  -  %s" % ("Watered" if GameState.farm.get_plot(cell).watered else "Dry soil")
	return ""


## Shift works a strip across the player's reach. The clicked tile comes
## first, then its nearest neighbours. Preview and impact share this plan.
func _work_cells(grid: FarmGrid, cell: Vector2i, action: Action) -> Array[Vector2i]:
	var cells: Array[Vector2i] = [cell]
	if action not in ROW_ACTIONS or not Input.is_action_pressed(&"split_stack"):
		return cells
	var origin := grid.cell_at(_player.global_position)
	var offset := cell - origin
	var horizontal := offset.y != 0 or (offset == Vector2i.ZERO and _player.facing.y != 0)
	var axis := Vector2i.RIGHT if horizontal else Vector2i.DOWN
	var stack := GameState.selected_stack()
	var limit := 3
	if action == Action.PLANT:
		limit = stack.count
	elif action == Action.WATER and stack.capacity() > 0:
		limit = stack.charge
	var cost := stamina_cost_of(action)
	for step: int in [-1, 1, -2, 2]:
		if cells.size() >= limit or not GameState.can_exert(cost * (cells.size() + 1)):
			break
		var next := cell + axis * step
		if (next - origin).clampi(-REACH, REACH) == next - origin and action_at(next) == action:
			cells.append(next)
	return cells


func _unhandled_input(event: InputEvent) -> void:
	if GameState.menu_open:
		return
	if event.is_action_pressed(&"primary_action"):
		if _player.armed:
			return
		# Only clicks that reach the world count; clicks on UI never get here.
		_primary_held = true
		_explain_if_useless(target_cell)
		_explain_if_tired(target_cell)
		use_item_at(target_cell)
	elif event.is_action_pressed(&"dismantle") and _holding_tool(ToolData.ToolType.SAW) and not _player.armed:
		dismantle_at(target_cell)
	elif event.is_action_pressed(&"hotbar_next"):
		GameState.select_slot(GameState.selected_slot + 1)
	elif event.is_action_pressed(&"hotbar_prev"):
		GameState.select_slot(GameState.selected_slot - 1)
	else:
		for i: int in GameState.HOTBAR_SIZE:
			if event.is_action_pressed("hotbar_%d" % (i + 1)):
				GameState.select_slot(i)
				return


## What clicking `cell` would do with the currently selected item.
func action_at(cell: Vector2i) -> Action:
	var grid := _get_farm_grid()
	if grid == null:
		return Action.NONE
	# Ripe crops can be picked no matter what is in hand.
	if grid.can_harvest(cell):
		return Action.HARVEST
	var stack := GameState.selected_stack()
	if stack == null:
		return Action.NONE
	if stack.item is ToolData:
		match (stack.item as ToolData).tool_type:
			ToolData.ToolType.HOE:
				return Action.TILL if grid.can_till(cell) else Action.NONE
			ToolData.ToolType.WATERING_CAN:
				if grid.can_draw_water(cell):
					return Action.REFILL if stack.charge < stack.capacity() else Action.NONE
				if grid.can_water(cell) and _has_charge(stack):
					return Action.WATER
			ToolData.ToolType.HAMMER:
				return Action.REPAIR if _can_repair(grid, cell) else Action.NONE
			ToolData.ToolType.SAW:
				return Action.BUILD if _can_build(grid, cell) else Action.NONE
			_:
				# Axe, pickaxe, scythe: each clears its own kind of debris.
				if _can_clear(grid, cell, stack.item as ToolData):
					return Action.CLEAR
	elif stack.item is SeedData:
		return Action.PLANT if grid.can_plant(cell) else Action.NONE
	return Action.NONE


## Uses the selected item on `cell`. Tools play an animation first, so await
## this if you need to know when the use is over.
func use_item_at(cell: Vector2i) -> void:
	var grid := _get_farm_grid()
	if grid == null or _player.busy:
		return
	var action := action_at(cell)
	# Too tired: nothing happens. With the button held, work picks up again
	# by itself as stamina comes back.
	var cells := _work_cells(grid, cell, action)
	var cost := stamina_cost_of(action) * cells.size()
	if not GameState.can_exert(cost):
		return
	GameState.exert(cost)
	match action:
		Action.HARVEST:
			_harvest(grid, cell, grid.cell_center(cell))
		Action.TILL:
			await _use_tool(grid, cell, _held_tool().use_animation, _till.bind(grid, cells, _held_tool()))
		Action.WATER:
			var can := GameState.selected_stack()
			await _use_tool(grid, cell, _held_tool().use_animation, _pour_water.bind(grid, cells, can))
		Action.REFILL:
			await _use_tool(grid, cell, ToolData.UseAnimation.DIP, _refill_can.bind(GameState.selected_stack()), &"refill")
		Action.CLEAR:
			var chips := grid.debris_at(cell).chip_color
			var swish := _held_tool().start_sound
			await _use_tool(grid, cell, _held_tool().use_animation, _hit_debris.bind(grid, cell), swish, chips)
		Action.REPAIR:
			await _use_tool(grid, cell, _held_tool().use_animation, _repair.bind(grid, cell))
		Action.BUILD:
			await _use_tool(grid, cell, _held_tool().use_animation, _build.bind(grid, cell))
		Action.PLANT:
			var seed_item := GameState.selected_stack().item as SeedData
			for tile: Vector2i in cells:
				if grid.plant(tile, seed_item.crop):
					GameState.inventory.remove_from_slot(GameState.selected_slot, 1)
					EventBus.report(&"crop_planted", _player, grid.cell_center(tile), {"crop": seed_item.crop.id})
			Audio.play(&"plant")


## Stamina `action` takes with the item in hand. Swinging or pouring a tool
## is work; planting, picking and filling the can are not.
func stamina_cost_of(action: Action) -> float:
	match action:
		Action.TILL, Action.WATER, Action.CLEAR, Action.REPAIR, Action.BUILD:
			return _held_tool().stamina_cost
	return 0.0


## Plays a tool animation toward `cell`. `effect` runs when the tool lands.
## `start_sound` is the cue played as the motion begins; left out, it is the
## tool's own. `chips` colours the burst thrown up on impact.
func _use_tool(
	grid: FarmGrid,
	cell: Vector2i,
	motion: ToolData.UseAnimation,
	effect: Callable,
	start_sound: StringName = &"",
	chips: Color = PlayerToolAnimator.DIRT_COLOR,
) -> void:
	var tool_item := _held_tool()
	Audio.play(start_sound if start_sound != &"" else tool_item.start_sound)
	# One of eight directions; the tile underfoot uses wherever we already face.
	var offset := cell - grid.cell_at(_player.global_position)
	var direction := Vector2(offset).normalized() if offset != Vector2i.ZERO else _player.facing
	_player.busy = true
	_player.face(direction)
	await _animator.play(motion, tool_item.icon, direction, grid.cell_center(cell), effect, chips)
	_player.busy = false


func _till(grid: FarmGrid, cells: Array[Vector2i], hoe: ToolData) -> void:
	for tile: Vector2i in cells:
		if grid.till(tile) and tile != cells[0]:
			_animator.scatter(grid.cell_center(tile), PlayerToolAnimator.DIRT_COLOR)
	Audio.play(hoe.use_sound)


func _pour_water(grid: FarmGrid, cells: Array[Vector2i], can: ItemStack) -> void:
	# Follow the original can even if the hotbar selection changed mid-pour.
	var slot := GameState.inventory.slot_of_stack(can)
	if slot < 0:
		return
	for tile: Vector2i in cells:
		if _has_charge(can) and grid.water(tile):
			_animator.scatter(grid.cell_center(tile), Color("90dafa"))
			if can.capacity() > 0:
				GameState.inventory.set_charge(slot, can.charge - 1)


func _refill_can(stack: ItemStack) -> void:
	var slot := GameState.inventory.slot_of_stack(stack)
	if slot < 0 or stack.capacity() <= 0:
		return
	GameState.inventory.set_charge(slot, stack.capacity())
	EventBus.toast_requested.emit("%s filled." % stack.item.display_name)


## One tool hit on the debris at `cell`. The last hit removes it and hands
## over whatever it drops.
func _hit_debris(grid: FarmGrid, cell: Vector2i) -> void:
	var debris := grid.debris_at(cell)
	if debris == null:
		return
	if not grid.hit_debris(cell):
		Audio.play(debris.hit_sound)
		return
	Audio.play(debris.break_sound)
	var amount := randi_range(debris.drop_min, debris.drop_max)
	if debris.drop_item != null and amount > 0:
		GameState.inventory.add_item(debris.drop_item, amount)
		EventBus.toast_requested.emit("+%d %s" % [amount, debris.drop_item.display_name])
	EventBus.report(&"debris_cleared", _player, grid.cell_center(cell), {"debris": debris.id})


## Takes down what is built at `cell` and hands back its wood, less a piece
## for each blow it had taken. True if there was something to take down.
func dismantle_at(cell: Vector2i) -> bool:
	var grid := _get_farm_grid()
	if grid == null or _player.busy:
		return false
	var damage: int = GameState.farm.built_damage.get(cell, 0)
	var piece := GameState.farm.unbuild(cell)
	if piece == null:
		return false
	Audio.play(&"chop")
	var back := maxi(piece.material_count - damage, 0)
	if back > 0:
		GameState.inventory.add_item(piece.material, back)
		EventBus.toast_requested.emit("+%d %s" % [back, piece.material.display_name])
	return true


## One swing of the hammer at `cell`: a point of damage mended for a piece
## of wood.
func _repair(grid: FarmGrid, cell: Vector2i) -> void:
	if not _can_repair(grid, cell):
		return
	GameState.inventory.remove_item(ItemDB.get_item(REPAIR_ITEM), 1)
	if GameState.farm.built_damage.get(cell, 0) > 0:
		GameState.farm.repair_built(cell, 1)
	else:
		_repairable_at(grid, cell).repair(1)
	Audio.play(&"chop")
	if _damage_at(grid, cell) <= 0:
		EventBus.toast_requested.emit("Mended.")


func _build(grid: FarmGrid, cell: Vector2i) -> void:
	if not _can_build(grid, cell):
		return
	var piece := GameState.blueprint()
	GameState.inventory.remove_item(piece.material, piece.material_count)
	GameState.farm.build(cell, piece)
	Audio.play(&"chop")
	EventBus.report(&"piece_built", _player, grid.cell_center(cell), {"piece": piece.id})


func _can_repair(grid: FarmGrid, cell: Vector2i) -> bool:
	return _damage_at(grid, cell) > 0 and GameState.inventory.count_of(ItemDB.get_item(REPAIR_ITEM)) > 0


## Points of damage on whatever is at `cell`: something built there, or a
## building that covers the tile.
func _damage_at(grid: FarmGrid, cell: Vector2i) -> int:
	var damage: int = GameState.farm.built_damage.get(cell, 0)
	if damage > 0:
		return damage
	var thing := _repairable_at(grid, cell)
	return thing.repair_needed() if thing != null else 0


## The building at `cell` that can be mended (a node in the "repairable"
## group, like the cabin), or null.
func _repairable_at(grid: FarmGrid, cell: Vector2i) -> Node:
	for thing: Node in get_tree().get_nodes_in_group(&"repairable"):
		if thing.covers_cell(grid, cell):
			return thing
	return null


## True if the saw's current piece can go up at `cell`: bare ground, not
## underfoot, and the wood to make it.
func _can_build(grid: FarmGrid, cell: Vector2i) -> bool:
	var piece := GameState.blueprint()
	return piece != null and grid.can_build(cell) and cell != grid.cell_at(_player.global_position) \
			and GameState.inventory.count_of(piece.material) >= piece.material_count


func _show_ghost(grid: FarmGrid) -> void:
	var piece := GameState.blueprint()
	_ghost.visible = piece != null and not _player.busy and action_at(target_cell) == Action.BUILD
	if not _ghost.visible:
		return
	_ghost.texture = piece.icon
	# Standing on the bottom edge of the tile, as the real piece will.
	_ghost.offset = Vector2(0, -piece.icon.get_height() / 2.0)
	_ghost.global_position = grid.cell_center(target_cell) + Vector2(0, grid.ground_layer.tile_set.tile_size.y / 2.0)


func _can_clear(grid: FarmGrid, cell: Vector2i, tool_item: ToolData) -> bool:
	var debris := grid.debris_at(cell)
	return debris != null and debris.tool == tool_item.tool_type and _has_room_for(debris)


## Checked before the first swing so a full bag never wastes the drop.
func _has_room_for(debris: DebrisData) -> bool:
	if debris.drop_item == null or debris.drop_max <= 0:
		return true
	return GameState.inventory.can_fit(debris.drop_item, debris.drop_max)


func _harvest(grid: FarmGrid, cell: Vector2i, where: Vector2) -> void:
	var crop := grid.crop_at(cell)
	# Check for room first so a full bag never destroys a harvest.
	if not GameState.inventory.can_fit(crop.harvest_item, crop.harvest_max):
		EventBus.toast_requested.emit("Your bag is full.")
		Audio.play(&"error")
		return
	var picked := grid.harvest(cell)
	GameState.inventory.add_item(picked.item, picked.count)
	Audio.play(&"harvest")
	EventBus.toast_requested.emit("+%d %s" % [picked.count, picked.item.display_name])
	EventBus.report(&"crop_harvested", _player, where, {"crop": crop.id, "count": picked.count})


## Says why a click did nothing, for the cases that are not obvious.
func _explain_if_useless(cell: Vector2i) -> void:
	var grid := _get_farm_grid()
	var stack := GameState.selected_stack()
	if grid == null or stack == null or action_at(cell) != Action.NONE:
		return
	var tool_item := stack.item as ToolData
	if tool_item == null:
		return
	var debris := grid.debris_at(cell)
	var reason := ""
	var piece := GameState.blueprint()
	if tool_item.tool_type == ToolData.ToolType.HAMMER and _damage_at(grid, cell) > 0:
		reason = "You need wood to mend that."
	elif tool_item.tool_type == ToolData.ToolType.SAW and piece != null and grid.can_build(cell) \
			and GameState.inventory.count_of(piece.material) < piece.material_count:
		reason = "A %s takes %d %s." % [piece.display_name.to_lower(), piece.material_count, piece.material.display_name.to_lower()]
	elif tool_item.tool_type == ToolData.ToolType.WATERING_CAN and grid.can_water(cell) and not _has_charge(stack):
		reason = "The can is empty. Fill it at the %s." % ("well" if GameState.works.is_done(RanchWell.JOB) else "river")
	elif debris != null and debris.tool != tool_item.tool_type:
		reason = "%s: use the %s." % [debris.display_name, _tool_name(debris.tool)]
	elif debris != null and not _has_room_for(debris):
		reason = "Your bag is full."
	if reason != "":
		EventBus.toast_requested.emit(reason)
		Audio.play(&"error")


## Says so when a click did nothing for want of stamina.
func _explain_if_tired(cell: Vector2i) -> void:
	if _player.busy:
		return
	var cost := stamina_cost_of(action_at(cell))
	if GameState.can_exert(cost):
		return
	if GameState.is_worn_out_for(cost):
		EventBus.toast_requested.emit("You're worn out. Get some sleep.")
	else:
		EventBus.toast_requested.emit("Out of breath. Give it a moment.")
	EventBus.stamina_lacking.emit()
	Audio.play(&"error")


## "pickaxe", "watering can": the enum name in plain words.
func _tool_name(type: ToolData.ToolType) -> String:
	var key: String = ToolData.ToolType.keys()[type]
	return key.to_lower().replace("_", " ")


func _holding_tool(type: ToolData.ToolType) -> bool:
	var stack := GameState.selected_stack()
	return stack != null and stack.item is ToolData and (stack.item as ToolData).tool_type == type


func _held_tool() -> ToolData:
	return GameState.selected_stack().item as ToolData


## True if the tool has uses left, or never runs out.
func _has_charge(stack: ItemStack) -> bool:
	return stack.capacity() <= 0 or stack.charge > 0


func _holding_farm_item() -> bool:
	var stack := GameState.selected_stack()
	return stack != null and (stack.item is ToolData or stack.item is SeedData)


## The farm grid of the current area, or null where there is no farmland.
func _get_farm_grid() -> FarmGrid:
	if not is_instance_valid(_farm_grid):
		_farm_grid = get_tree().get_first_node_in_group(&"farm_grid") as FarmGrid
	return _farm_grid
