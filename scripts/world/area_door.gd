class_name AreaDoor
extends Interactable
## A door to another area. Using it asks the World to swap areas.

## The area scene on the other side. A path rather than a scene reference,
## because two areas that lead to each other cannot both preload the other.
@export_file("*.tscn") var target_scene: String
## Name of the SpawnPoint to arrive at over there.
@export var target_spawn: StringName
@export var sound: StringName = &"door"
## For a shop's front door: it is locked outside the shop's hours.
@export var shop: ShopData


func interact(player: Player) -> void:
	super(player)
	if shop != null and not shop.is_open(GameClock.minutes):
		EventBus.toast_requested.emit("Locked. A card in the window says: open %s." % shop.hours_text())
		Audio.play(&"error")
		return
	Audio.play(sound)
	EventBus.area_change_requested.emit(target_scene, target_spawn)
