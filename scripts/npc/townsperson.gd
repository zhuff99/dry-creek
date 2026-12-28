class_name Townsperson
extends CharacterBody2D
## Someone who lives in town. They stroll between a few places, stop for a
## while at each, turn to the player to talk, and go home in the evening.
##
## The node origin is at their feet, like the player's.

const FRAMES := 4
const FPS := 6.0
const PAUSE_MIN := 2.5
const PAUSE_MAX := 7.0
## How long they stand facing the player after being spoken to.
const TALK_SECONDS := 4.0
## Close enough to a place to have reached it.
const ARRIVED := 2.0
## Seconds of getting nowhere before giving up on a place.
const STUCK_SECONDS := 1.5

@export var data: NPCData
## Places to walk between, in the area's coordinates. With none they stay put.
@export var stroll: PackedVector2Array = []
## The way home when the day is done, point by point. The last is a door,
## where they go in.
@export var way_home: PackedVector2Array = []
## False for someone who is spoken to another way (across a counter).
@export var can_talk: bool = true

## True once they have gone home for the night.
var indoors: bool = false

var _next_line: int = 0
var _goal_index: int = -1
## How far along the way home they are.
var _home_step: int = 0
var _wait: float = 0.0
var _walk_time: float = 0.0
var _stuck_time: float = 0.0
var _facing := Vector2.DOWN

@onready var _sprite: Sprite2D = $Sprite2D
@onready var _shape: CollisionShape2D = $CollisionShape2D
@onready var _interactable: Interactable = $Interactable


func _ready() -> void:
	# Townsfolk step round each other rather than jam nose to nose. Only the
	# player can stand in their way.
	for other: Node in get_tree().get_nodes_in_group(&"townsfolk"):
		add_collision_exception_with(other)
		other.add_collision_exception_with(self)
	add_to_group(&"townsfolk")
	_sprite.texture = data.sheet
	_interactable.prompt = "Talk to %s" % data.display_name
	_interactable.interacted.connect(_on_interacted)
	_wait = randf_range(0.5, PAUSE_MAX)
	if not can_talk:
		_interactable.monitorable = false
	if not _is_out():
		_go_indoors()


func _physics_process(delta: float) -> void:
	if indoors:
		return
	var heading_home := not _is_out()
	if _wait > 0.0:
		_wait -= delta
		_stand()
		return
	if not heading_home and stroll.is_empty():
		_stand()
		return
	if not heading_home and _goal_index < 0:
		_goal_index = randi() % stroll.size()
	if heading_home and _home_step >= way_home.size():
		_go_indoors()
		return
	var goal := way_home[_home_step] if heading_home else stroll[_goal_index]
	var way := goal - global_position
	if way.length() <= ARRIVED and heading_home:
		_home_step += 1
		return
	if way.length() <= ARRIVED or _stuck_time > STUCK_SECONDS:
		# There, or blocked: rest a while, then go somewhere else (or, on the
		# way home, try the same way again).
		_stuck_time = 0.0
		_goal_index = -1
		_wait = 1.0 if heading_home else randf_range(PAUSE_MIN, PAUSE_MAX)
		_stand()
		return
	var before := global_position
	velocity = way.normalized() * data.walk_speed
	move_and_slide()
	# Someone or something is in the way: count the time spent getting nowhere.
	var gained := before.distance_to(goal) - global_position.distance_to(goal)
	_stuck_time = 0.0 if gained > data.walk_speed * delta * 0.3 else _stuck_time + delta
	_walk_time += delta
	face(way)


func face(direction: Vector2) -> void:
	if absf(direction.x) > absf(direction.y):
		_facing = Vector2(signf(direction.x), 0)
	elif direction.y != 0.0:
		_facing = Vector2(0, signf(direction.y))
	_update_sprite()


## Speaks to the player through the HUD.
func say(line: String) -> void:
	EventBus.toast_requested.emit("%s: \"%s\"" % [data.display_name, line])


func _on_interacted(player: Player) -> void:
	face(player.global_position - global_position)
	_wait = TALK_SECONDS
	if player.armed:
		say(data.armed_line)
	elif not data.lines.is_empty():
		say(data.lines[_next_line % data.lines.size()])
		_next_line += 1


func _is_out() -> bool:
	return GameClock.minutes >= data.out_from * 60 and GameClock.minutes < data.out_until * 60


func _go_indoors() -> void:
	indoors = true
	hide()
	_shape.set_deferred(&"disabled", true)
	_interactable.set_deferred(&"monitorable", false)


func _stand() -> void:
	if _walk_time > 0.0:
		_walk_time = 0.0
		_update_sprite()


func _update_sprite() -> void:
	var column := 0
	if _facing.y < 0:
		column = 1
	elif _facing.x < 0:
		column = 2
	elif _facing.x > 0:
		column = 3
	var row := (int(_walk_time * FPS) + 1) % FRAMES if _walk_time > 0.0 else 0
	_sprite.frame_coords = Vector2i(column, row)
