extends Control
## The first thing on screen: carry on with the saved ranch, start a new one,
## or quit. Time stands still here (GameClock runs on the unpaused tree).

const GAME_SCENE := "res://scenes/main.tscn"
const MUSIC := &"farm"

@onready var _menu: VBoxContainer = $Menu
@onready var _continue: Button = $Menu/Continue
@onready var _new_game: Button = $Menu/NewGame
@onready var _quit: Button = $Menu/Quit
@onready var _note: Label = $Note
@onready var _confirm: VBoxContainer = $Confirm
@onready var _warning: Label = $Confirm/Warning
@onready var _start_over: Button = $Confirm/StartOver
@onready var _never_mind: Button = $Confirm/NeverMind


func _ready() -> void:
	get_tree().paused = true
	Audio.play_music(MUSIC)
	_continue.pressed.connect(_on_continue)
	_new_game.pressed.connect(_on_new_game)
	_quit.pressed.connect(get_tree().quit)
	_start_over.pressed.connect(_start_new)
	_never_mind.pressed.connect(_show_menu)
	_show_menu()


func _show_menu() -> void:
	_confirm.hide()
	_menu.show()
	var saved := SaveGame.summary()
	_continue.visible = not saved.is_empty()
	_note.text = ""
	if not saved.is_empty():
		_continue.text = "Continue   Day %d   $%d" % [saved.day, saved.money]
		_continue.grab_focus()
	else:
		_new_game.grab_focus()
		if SaveGame.is_unreadable():
			_note.text = "There is a saved ranch here, but it cannot be read."


func _on_continue() -> void:
	if SaveGame.load_game():
		_enter_game()
	else:
		_show_menu()


## Starting over with a ranch already saved asks first.
func _on_new_game() -> void:
	var saved := SaveGame.summary()
	if saved.is_empty():
		_start_new()
		return
	Audio.play(&"select")
	_warning.text = "Start over? Your ranch on day %d is lost once you sleep through the first night." % saved.day
	_menu.hide()
	_confirm.show()
	_never_mind.grab_focus()


func _start_new() -> void:
	SaveGame.start_new()
	_enter_game()


func _enter_game() -> void:
	Audio.play(&"door")
	get_tree().paused = false
	get_tree().change_scene_to_file(GAME_SCENE)
