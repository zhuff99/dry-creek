extends SceneTree
## What the scripted playthroughs (smoke_test.gd, town_test.gd,
## carpenter_test.gd) share: the
## set-up, pretend key presses and mouse drags, and the checks themselves.
##
## Each playthrough writes _run(), and ends it with _finish(). The exit code
## is the number of failed checks. They are silent (the master bus is muted)
## and do not depend on each other, so run them side by side.

## Real seconds before the run gives up.
const WATCHDOG_SECONDS := 150.0
## Real seconds without a single check before it gives up: a script error has
## ended the run, and waiting longer will not help.
const STALL_SECONDS := 40.0

var _out_dir := "user://smoke"
## Saves made during the run go here: never over a real ranch, and a file of
## its own for each run, so several can go at once.
var _save_path := "user://smoke_test_ranch_%d.json" % OS.get_process_id()
var _failures := 0
var _checks := 0

# This script compiles before the autoloads exist, so it fetches them by path
# and avoids naming project classes (which would compile them too early).
var _state: Node
var _clock: Node
var _bus: Node
var _db: Node
## The World node, which shows one area at a time (`_world.area`).
var _world: Node
## Types of every world event reported during the run.
var _world_events: Array[StringName] = []


func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() > 0:
		_out_dir = args[0]
	DirAccess.make_dir_recursive_absolute(_out_dir)
	AudioServer.set_bus_mute(0, true)
	# A script error would otherwise leave the window open forever.
	create_timer(WATCHDOG_SECONDS, true, false, true).timeout.connect(_on_watchdog)
	_watch_for_stall()
	_run()


func _watch_for_stall() -> void:
	var seen := -1
	while seen != _checks:
		seen = _checks
		await create_timer(STALL_SECONDS, true, false, true).timeout
	_on_watchdog()


func _on_watchdog() -> void:
	print("\nTEST: TIMEOUT (a step never finished)")
	quit(99)


## The playthrough itself.
func _run() -> void:
	pass


## Common opening: a clean save slot, the game running, time sped up.
func _start_game() -> Node:
	_state = root.get_node("GameState")
	_clock = root.get_node("GameClock")
	_bus = root.get_node("EventBus")
	_db = root.get_node("ItemDB")
	_bus.world_event.connect(func(event: RefCounted) -> void: _world_events.append(event.type))
	Engine.time_scale = 3.0
	var saves: Node = root.get_node("SaveGame")
	saves.path = _save_path
	_delete_saves(saves)
	_check(not saves.has_save(), "a fresh ranch has no save")
	var main: Node = load("res://scenes/main.tscn").instantiate()
	root.add_child(main)
	_world = main.get_node("World")
	await _frames(10)
	return main


func _finish(title: String) -> void:
	# Freeze delayed morning cues and give the audio thread time to
	# release playing streams before shutdown.
	paused = true
	Engine.time_scale = 0.0
	for voice: AudioStreamPlayer in root.find_children("*", "AudioStreamPlayer", true, false):
		voice.stop()
	await create_timer(0.15, true, false, true).timeout
	print("\n%s: %s (%d failed)" % [title, "PASS" if _failures == 0 else "FAIL", _failures])
	quit(_failures)


func _delete_saves(saves: Node) -> void:
	for path: String in [saves.path, saves.backup_path(), saves.path + ".new"]:
		if FileAccess.file_exists(path):
			DirAccess.remove_absolute(path)


func _sleep() -> void:
	_bus.sleep_requested.emit()
	await process_frame
	while paused:
		await process_frame


func _player() -> Node2D:
	return _world.area.player


func _spawn(spawn: String) -> Vector2:
	return _world.area.get_node("Spawns/" + spawn).global_position


func _until_running() -> void:
	await _frames(3)
	while paused:
		await process_frame
	await _frames(3)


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


## Presses interact at a door and waits for the other side to be shown.
func _use_door() -> void:
	_press(&"interact")
	await _frames(3)
	_release(&"interact")
	while paused:
		await process_frame
	await _frames(3)


## Drags with the left mouse button from one point of the screen to another,
## as a hand on the mouse would. With `split`, Shift is held as it starts.
func _drag(from: Vector2, to: Vector2, split: bool = false) -> void:
	if split:
		Input.action_press(&"split_stack")
	var press := InputEventMouseButton.new()
	press.button_index = MOUSE_BUTTON_LEFT
	press.button_mask = MOUSE_BUTTON_MASK_LEFT
	press.pressed = true
	press.position = from
	press.global_position = from
	root.push_input(press, true)
	await process_frame
	var last := from
	for step: int in range(1, 7):
		var at := from.lerp(to, step / 6.0)
		var move := InputEventMouseMotion.new()
		move.button_mask = MOUSE_BUTTON_MASK_LEFT
		move.position = at
		move.global_position = at
		move.relative = at - last
		last = at
		root.push_input(move, true)
		await process_frame
	var release := InputEventMouseButton.new()
	release.button_index = MOUSE_BUTTON_LEFT
	release.pressed = false
	release.position = to
	release.global_position = to
	root.push_input(release, true)
	await process_frame
	if split:
		Input.action_release(&"split_stack")
	await process_frame


func _centre(control: Control) -> Vector2:
	return control.get_global_rect().get_center()


func _press(action: StringName) -> void:
	var event := InputEventAction.new()
	event.action = action
	event.pressed = true
	Input.parse_input_event(event)


func _release(action: StringName) -> void:
	var event := InputEventAction.new()
	event.action = action
	event.pressed = false
	Input.parse_input_event(event)


## Waits for a tool animation to finish.
func _until_idle(player: Node2D) -> void:
	while player.busy:
		await process_frame


## The hotbar slot holding `item`, bringing it up from the backpack (in
## exchange for whatever is in the last hotbar slot) if need be. -1 if the
## player has none.
func _to_hotbar(item: Resource) -> int:
	var slot := _find_slot(item)
	if slot >= _state.HOTBAR_SIZE:
		_state.inventory.move_slot(slot, _state.HOTBAR_SIZE - 1)
		slot = _state.HOTBAR_SIZE - 1
	return slot


func _find_slot(item: Resource) -> int:
	for i: int in _state.inventory.size():
		var stack: Variant = _state.inventory.get_slot(i)
		if stack != null and stack.item == item:
			return i
	return -1


func _frames(count: int) -> void:
	for i: int in count:
		await process_frame


func _physics_frames(count: int) -> void:
	for i: int in count:
		await physics_frame


func _shot(name: String) -> void:
	# Run with --headless there is nothing drawn to save; the checks still run.
	if DisplayServer.get_name() == "headless":
		await process_frame
		return
	await RenderingServer.frame_post_draw
	root.get_texture().get_image().save_png(_out_dir.path_join(name + ".png"))


func _check(condition: bool, label: String) -> void:
	_checks += 1
	if condition:
		print("  ok    ", label)
	else:
		_failures += 1
		print("  FAIL  ", label)
