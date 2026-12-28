class_name RanchWell
extends StaticBody2D
## The ranch's well. It starts caved in and is no use. Once the carpenter has
## mended it (RanchWorks) it is a "water_sources" thing like the river: the
## watering can fills up there.

const JOB := &"well"
const BROKEN := preload("res://assets/derived/town/well_broken.png")
const MENDED := preload("res://assets/derived/town/well.png")
## The ground the stone ring covers, in the well's own coordinates.
const FOOTPRINT := Rect2(-16, -16, 32, 16)

@onready var _sprite: Sprite2D = $Sprite2D
@onready var _look: Interactable = $Look


func _ready() -> void:
	EventBus.job_finished.connect(func(_job: JobData) -> void: _refresh())
	_refresh()


## True if the tile `cell` of `grid` is part of the well.
func covers_cell(grid: FarmGrid, cell: Vector2i) -> bool:
	return FOOTPRINT.has_point(to_local(grid.cell_center(cell)))


func _refresh() -> void:
	var mended := GameState.works.is_done(JOB)
	_sprite.texture = MENDED if mended else BROKEN
	# Both pictures stand on their bottom edge, centred on the ring.
	_sprite.offset = Vector2(-roundf(_sprite.texture.get_width() / 2.0), -_sprite.texture.get_height())
	if mended:
		add_to_group(&"water_sources")
		_look.text = "Cold, clear water. Use the watering can on it to fill up."
	else:
		_look.text = "The roof is down and the shaft is choked. The carpenter in town might mend it."
