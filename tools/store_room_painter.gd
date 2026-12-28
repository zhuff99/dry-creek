extends RefCounted
## Draws the inside of the general store the way cabin_room_painter.gd draws
## the cabin's: the far wall is a face (upright boards and two long shelves
## of goods), the other walls are dark strips seen from above, and the
## doorway is a gap in the near one. The counter is a picture of its own, so
## the storekeeper can stand behind it.
## Used by tools/build_derived_art.gd.

const Cabin := preload("res://tools/cabin_painter.gd")

const SIDE := 8
const BACK := 48
const FRONT := 10
const FLOOR := Rect2i(SIDE, BACK, 160, 88)
const SIZE := Vector2i(SIDE * 2 + 160, BACK + 88 + FRONT)
const DOORWAY := Rect2i(80, BACK + 88, 16, FRONT)
const SHELVES: Array[Rect2i] = [Rect2i(14, 8, 62, 34), Rect2i(100, 8, 62, 34)]
const COUNTER := Vector2i(92, 24)

const PAINT := Color("7d8772")
const PAINT_SHADE := Color("667060")
const GOODS: Array[Color] = [
	Color("d78b4a"), Color("5b7186"), Color("8f3e56"), Color("eecf9b"),
	Color("8d977f"), Color("abc2bc"), Color("965340"), Color("f1c471"),
]


static func paint() -> Image:
	var img := Image.create_empty(SIZE.x, SIZE.y, false, Image.FORMAT_RGBA8)
	img.fill(Color(0, 0, 0, 0))
	var rng := RandomNumberGenerator.new()
	rng.seed = 1885
	_floor(img, rng)
	_back_wall(img)
	for shelf: Rect2i in SHELVES:
		_shelves(img, shelf, rng)
	_notice(img)
	_near_walls(img)
	Cabin._outline(img)
	return img


## Plank front, a worn top, and on it a scale, a jar of candy and a ledger.
static func paint_counter() -> Image:
	var img := Image.create_empty(COUNTER.x, COUNTER.y, false, Image.FORMAT_RGBA8)
	img.fill(Color(0, 0, 0, 0))
	var top := Rect2i(1, 9, COUNTER.x - 2, 6)
	img.fill_rect(Rect2i(2, 14, COUNTER.x - 4, 9), Cabin.PLANK)
	for x: int in range(9, COUNTER.x - 4, 8):
		img.fill_rect(Rect2i(x, 15, 1, 8), Cabin.WOOD_DARK)
	Cabin._hline(img, 2, COUNTER.x - 2, 22, Cabin.WOOD_DEEP)
	img.fill_rect(top, Cabin.WOOD_LIGHT)
	Cabin._hline(img, top.position.x, top.end.x, top.end.y - 1, Cabin.WOOD_SHADE)
	Cabin._hline(img, top.position.x + 6, top.position.x + 30, top.position.y + 2, Cabin.WOOD)
	# Balance scale.
	img.fill_rect(Rect2i(14, 3, 1, 8), Color("8b8378"))
	Cabin._hline(img, 9, 20, 3, Color("a9a59c"))
	Cabin._hline(img, 8, 12, 6, Color("a9a59c"))
	Cabin._hline(img, 17, 21, 6, Color("a9a59c"))
	Cabin._hline(img, 12, 17, 10, Color("8b8378"))
	# Candy jar.
	img.fill_rect(Rect2i(68, 3, 7, 8), Color("abc2bc"))
	img.fill_rect(Rect2i(69, 6, 5, 4), Color("e0394c"))
	img.set_pixel(70, 7, Color("eecf9b"))
	img.set_pixel(72, 8, Color("eecf9b"))
	Cabin._hline(img, 69, 74, 2, Cabin.WOOD_SHADE)
	# Ledger.
	img.fill_rect(Rect2i(38, 10, 12, 4), Color("eecf9b"))
	img.fill_rect(Rect2i(44, 10, 1, 4), Color("8f3e56"))
	Cabin._outline(img)
	return img


## Boards running away from the door, staggered.
static func _floor(img: Image, rng: RandomNumberGenerator) -> void:
	var boards := FLOOR.grow_individual(0, 0, 0, FRONT)
	img.fill_rect(boards, Cabin.WOOD)
	var x := boards.position.x
	while x < boards.end.x:
		img.fill_rect(Rect2i(x + 7, boards.position.y, 1, boards.size.y), Cabin.WOOD_SHADE)
		var y := boards.position.y + 12 + rng.randi() % 40
		while y < boards.end.y - 4:
			Cabin._hline(img, x, x + 7, y, Cabin.WOOD_SHADE)
			img.set_pixel(x + 3, y - 2, Cabin.WOOD_DARK)
			img.set_pixel(x + 3, y + 2, Cabin.WOOD_DARK)
			y += 36 + rng.randi() % 24
		x += 8
	img.fill_rect(Rect2i(FLOOR.position.x, FLOOR.position.y, FLOOR.size.x, 2), Cabin.WOOD_SHADE)


static func _back_wall(img: Image) -> void:
	var wall := Rect2i(SIDE, 0, FLOOR.size.x, BACK)
	img.fill_rect(wall, PAINT)
	for x: int in range(wall.position.x + 7, wall.end.x, 8):
		img.fill_rect(Rect2i(x, 0, 1, BACK), PAINT_SHADE)
	# Skirting board.
	img.fill_rect(Rect2i(wall.position.x, BACK - 4, wall.size.x, 4), Cabin.WOOD_SHADE)
	Cabin._hline(img, wall.position.x, wall.end.x, BACK - 4, Cabin.WOOD)


## Three shelves crowded with tins, jars, bottles and folded cloth.
static func _shelves(img: Image, unit: Rect2i, rng: RandomNumberGenerator) -> void:
	img.fill_rect(unit.grow(1), Cabin.OUTLINE)
	img.fill_rect(unit, Cabin.WOOD_SHADE)
	img.fill_rect(unit.grow(-2), Cabin.WOOD_DEEP)
	var pitch := (unit.size.y - 2) / 3
	for row: int in 3:
		var board_y := unit.position.y + 2 + (row + 1) * pitch - 2
		img.fill_rect(Rect2i(unit.position.x + 1, board_y, unit.size.x - 2, 2), Cabin.WOOD_LIGHT)
		Cabin._hline(img, unit.position.x + 1, unit.end.x - 1, board_y + 1, Cabin.WOOD_SHADE)
		var x := unit.position.x + 3
		while x < unit.end.x - 6:
			var colour := GOODS[rng.randi() % GOODS.size()]
			var wide := 3 + rng.randi() % 4
			var tall := 4 + rng.randi() % 4
			var item := Rect2i(x, board_y - tall, wide, tall)
			img.fill_rect(item, colour)
			img.fill_rect(Rect2i(item.end.x - 1, item.position.y, 1, tall), colour.darkened(0.25))
			Cabin._hline(img, item.position.x, item.end.x, item.position.y, colour.lightened(0.25))
			if tall > 5:
				# A label.
				img.fill_rect(Rect2i(x + 1, board_y - 4, wide - 2, 2), Color("eecf9b"))
			x += wide + 1 + rng.randi() % 2


## Between the shelves: a paper notice and an oil lamp on a bracket.
static func _notice(img: Image) -> void:
	img.fill_rect(Rect2i(82, 22, 11, 14), Cabin.WOOD_DEEP)
	img.fill_rect(Rect2i(83, 23, 9, 12), Color("eecf9b"))
	for y: int in [25, 28, 30, 32]:
		Cabin._hline(img, 84, 91 - y % 3, y, Cabin.WOOD_SHADE)
	img.fill_rect(Rect2i(86, 9, 3, 5), Color("ffad5d"))
	img.fill_rect(Rect2i(87, 10, 1, 3), Color("eecf9b"))
	img.fill_rect(Rect2i(85, 14, 5, 3), Color("8b8378"))
	Cabin._hline(img, 84, 91, 17, Cabin.WOOD_DEEP)


static func _near_walls(img: Image) -> void:
	var strips: Array[Rect2i] = [
		Rect2i(0, 0, SIDE, SIZE.y),
		Rect2i(SIZE.x - SIDE, 0, SIDE, SIZE.y),
		Rect2i(0, FLOOR.end.y, DOORWAY.position.x, FRONT),
		Rect2i(DOORWAY.end.x, FLOOR.end.y, SIZE.x - DOORWAY.end.x, FRONT),
	]
	for strip: Rect2i in strips:
		img.fill_rect(strip, Cabin.WOOD_DARK)
	img.fill_rect(Rect2i(SIDE - 1, 0, 1, FLOOR.end.y), Cabin.OUTLINE)
	img.fill_rect(Rect2i(SIZE.x - SIDE, 0, 1, FLOOR.end.y), Cabin.OUTLINE)
	Cabin._hline(img, SIDE - 1, DOORWAY.position.x + 1, FLOOR.end.y, Cabin.OUTLINE)
	Cabin._hline(img, DOORWAY.end.x - 1, SIZE.x - SIDE + 1, FLOOR.end.y, Cabin.OUTLINE)
	for x: int in [DOORWAY.position.x, DOORWAY.end.x - 1]:
		img.fill_rect(Rect2i(x, FLOOR.end.y, 1, FRONT), Cabin.OUTLINE)
	var mat := Rect2i(DOORWAY.position.x + 2, FLOOR.end.y + 2, DOORWAY.size.x - 4, FRONT - 4)
	img.fill_rect(mat, Color("f1c471"))
	for y: int in range(mat.position.y + 1, mat.end.y, 2):
		Cabin._hline(img, mat.position.x, mat.end.x, y, Cabin.WOOD_LIGHT)
