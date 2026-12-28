extends Node
## Writes the ranch to disk and reads it back (autoload "SaveGame").
##
## The game saves once a day, in the dark of the night screen, right after the
## day has rolled over. The player always wakes at home at six, so a save is
## always a fresh morning: there is no half-finished day, no position and no
## wild animal to remember. Quitting in the middle of a day goes back to that
## morning.
##
## The file is JSON holding ids and numbers only. Each part of the game turns
## itself into plain data and back (GameState, Inventory, FarmData); this
## script only looks after the file. The previous save is kept beside it and
## is used if the newest one cannot be read.

## Goes up when the layout of the file changes, so older saves can be brought
## up to date in `_read`.
const VERSION := 1
const DEFAULT_PATH := "user://ranch.json"

## Where the save lives. The scripted playthrough points this elsewhere, so
## testing never touches a real ranch.
var path: String = DEFAULT_PATH
## True when the game running now came from a save, so the player starts in
## their own bed instead of on the doorstep.
var continuing: bool = false


func backup_path() -> String:
	return path + ".bak"


func has_save() -> bool:
	return not _read_best().is_empty()


## True if there is a file but neither it nor its backup can be read.
func is_unreadable() -> bool:
	return (FileAccess.file_exists(path) or FileAccess.file_exists(backup_path())) and not has_save()


## What the title screen says about the save: {"day": n, "money": n}, or an
## empty dictionary if there is none.
func summary() -> Dictionary:
	var data := _read_best()
	if data.is_empty():
		return {}
	return {"day": int(data.day), "money": int(data.state.get("money", 0))}


## Everything worth keeping, as plain data.
func snapshot() -> Dictionary:
	return {"version": VERSION, "day": GameClock.day, "state": GameState.to_save()}


## Saves the ranch. True if it is safely on disk.
func save_game() -> bool:
	# Written beside the real file first, so a crash or a full disk halfway
	# through cannot cost the player the save they already had.
	var draft := path + ".new"
	var file := FileAccess.open(draft, FileAccess.WRITE)
	if file == null:
		push_error("SaveGame: cannot write %s (error %d)" % [draft, FileAccess.get_open_error()])
		return false
	file.store_string(JSON.stringify(snapshot(), "\t", false, true))
	file.close()
	if _read(draft).is_empty():
		push_error("SaveGame: what was written to %s cannot be read back" % draft)
		return false
	# Only a good save is worth keeping as the backup.
	if not _read(path).is_empty():
		_move(path, backup_path())
	return _move(draft, path)


## Replaces the current game with the saved one. Do this before the main
## scene is built: the scenes draw themselves from the state they find. False,
## with nothing changed, if there is no save that can be read.
func load_game() -> bool:
	var data := _read_best()
	if data.is_empty():
		return false
	GameState.new_game()
	GameState.from_save(data.state)
	GameClock.start_at(int(data.day))
	continuing = true
	return true


## A new ranch. The old save stays on disk until the first night of this one.
func start_new() -> void:
	GameState.new_game()
	GameClock.start_at(1)
	continuing = false


func _read_best() -> Dictionary:
	var data := _read(path)
	return data if not data.is_empty() else _read(backup_path())


## The data in the file, or an empty dictionary if it is missing, damaged, or
## from a newer version of the game.
func _read(file_path: String) -> Dictionary:
	if not FileAccess.file_exists(file_path):
		return {}
	var json := JSON.new()
	if json.parse(FileAccess.get_file_as_string(file_path)) != OK or not json.data is Dictionary:
		return {}
	var data: Dictionary = json.data
	if not data.get("version") is float or not data.get("day") is float or not data.get("state") is Dictionary:
		return {}
	if int(data.version) > VERSION:
		return {}
	return data


func _move(from: String, to: String) -> bool:
	if FileAccess.file_exists(to):
		DirAccess.remove_absolute(to)
	var error := DirAccess.rename_absolute(from, to)
	if error != OK:
		push_error("SaveGame: cannot move %s to %s (error %d)" % [from, to, error])
	return error == OK
