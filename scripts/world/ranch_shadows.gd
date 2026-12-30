extends Node2D
## Project the actual silhouettes onto the soil. Cache draw commands between
## clock ticks. Cleared trees and the repaired well change the silhouettes too.

@export var objects: TileMapLayer
@export var fixtures: Array[Sprite2D]
var _projection: Transform2D
var _tint: Color


func _ready() -> void:
	EventBus.time_changed.connect(_sun)
	GameState.farm.debris_cleared.connect(func(_cell: Vector2i) -> void: queue_redraw())
	for fixture: Sprite2D in fixtures:
		fixture.texture_changed.connect(queue_redraw)
	_sun(GameClock.shown_minutes())


func _sun(minutes: int) -> void:
	var hour := minutes / 60.0
	var daylight := 1.0 - smoothstep(19.0, 21.0, hour)
	var slant := clampf((13.0 - hour) / 7.0, -1.0, 1.0) * daylight
	_projection = Transform2D(Vector2.RIGHT, Vector2(-0.58 * slant, -0.15 - 0.16 * absf(slant)), Vector2.ZERO)
	_tint = Color(0.16, 0.09, 0.23, 0.12 + 0.17 * daylight)
	queue_redraw()


func _draw() -> void:
	for cell: Vector2i in objects.get_used_cells():
		var source := objects.tile_set.get_source(objects.get_cell_source_id(cell)) as TileSetAtlasSource
		var region := Rect2(source.get_tile_texture_region(objects.get_cell_atlas_coords(cell)))
		var base := to_local(objects.to_global(objects.map_to_local(cell))) + Vector2(0, 6)
		_cast(base, source.texture, region)
	for sprite: Sprite2D in fixtures:
		var bounds := sprite.get_rect()
		var base := to_local(sprite.to_global(Vector2(bounds.get_center().x, bounds.end.y - 2)))
		_cast(base, sprite.texture, Rect2(Vector2.ZERO, bounds.size))


func _cast(base: Vector2, texture: Texture2D, region: Rect2) -> void:
	_projection.origin = base
	draw_set_transform_matrix(_projection)
	var footprint := Rect2(Vector2(-region.size.x / 2, -region.size.y), region.size)
	draw_texture_rect_region(texture, footprint, region, _tint)
