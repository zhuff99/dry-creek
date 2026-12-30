class_name Crop
extends Node2D
## Visual for one planted crop. Holds no rules; FarmGrid tells it what to show.
## The node origin sits on the tile's bottom edge so tall crops y-sort properly.

var _danger := false
var _phase := 0.0
var _marker_height := 0

## Entities may still be entering the tree when a saved farm is restored.
func set_growth(data: CropData, plot: FarmPlot) -> void:
	var sprite: Sprite2D = $Sprite2D
	sprite.texture = data.growth_sheet
	sprite.hframes = data.stage_count
	sprite.offset.y = -data.growth_sheet.get_height() / 2.0
	sprite.frame = data.stage_for(plot.days_grown)
	sprite.modulate = Color("ffbc86") if plot.dry_days > 0 else Color.WHITE
	_danger = plot.at_risk()
	_marker_height = 13 + sprite.frame * 4
	# Stagger glints across the field without consuming gameplay randomness.
	_phase = posmod(int(position.x * 7 + position.y * 13), 37) / 37.0
	set_process(_danger or data.is_mature(plot.days_grown))
	queue_redraw()


func _process(delta: float) -> void:
	var previous := int(_phase * 12)
	_phase = fmod(_phase + delta * 0.55, 1.0)
	if previous != int(_phase * 12):
		queue_redraw()


func _draw() -> void:
	if not is_processing():
		return
	if _danger:
		var tip := Vector2(0, -_marker_height - (1 if _phase < 0.5 else 0))
		draw_rect(Rect2(tip + Vector2(-2, 2), Vector2(5, 5)), Color("562431"))
		draw_rect(Rect2(tip + Vector2(-1, 0), Vector2(3, 8)), Color("562431"))
		draw_rect(Rect2(tip + Vector2(0, 1), Vector2(1, 3)), Color("ffeb91"))
		draw_rect(Rect2(tip + Vector2(-1, 3), Vector2(3, 3)), Color("ff6942"))
	elif _phase < 0.25:
		var point := Vector2(4, -16)
		var radius := 2 if int(_phase * 12) == 1 else 1
		draw_rect(Rect2(point - Vector2(radius, 0), Vector2(radius * 2 + 1, 1)), Color("ffdc56"))
		draw_rect(Rect2(point - Vector2(0, radius), Vector2(1, radius * 2 + 1)), Color("fff9ce"))
