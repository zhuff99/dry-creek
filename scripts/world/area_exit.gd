class_name AreaExit
extends Area2D
## The edge of an area: walking onto it leads to another one, with no key to
## press. Put it past a SpawnPoint, or arriving would lead straight back.

## The area scene on the other side (a path, see AreaDoor).
@export_file("*.tscn") var target_scene: String
## Name of the SpawnPoint to arrive at over there.
@export var target_spawn: StringName


func _ready() -> void:
	body_entered.connect(_on_body_entered)


func _on_body_entered(body: Node2D) -> void:
	if body is Player:
		EventBus.area_change_requested.emit(target_scene, target_spawn)
