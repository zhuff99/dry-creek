extends RefCounted
## Draws the inside of the carpenter's shop: the same room as the general
## store (store_room_painter.gd) with bare boards on the far wall, tools hung
## on it and a rack of lumber. The workbench is a picture of its own, so the
## carpenter can stand behind it, and so is the stack of boards.
## Used by tools/build_derived_art.gd.

const Cabin := preload("res://tools/cabin_painter.gd")
const Store := preload("res://tools/store_room_painter.gd")

const TOOL_BOARD := Rect2i(14, 8, 62, 32)
const RACK := Rect2i(100, 8, 62, 34)
const LUMBER := Vector2i(30, 20)

const STEEL := Color("a9a59c")
const STEEL_DARK := Color("6f6a64")
const FRESH := Color("d9ab6b")
const FRESH_SHADE := Color("b98548")


static func paint() -> Image:
	var img := Image.create_empty(Store.SIZE.x, Store.SIZE.y, false, Image.FORMAT_RGBA8)
	img.fill(Color(0, 0, 0, 0))
	var rng := RandomNumberGenerator.new()
	rng.seed = 1878
	Store._floor(img, rng)
	_shavings(img, rng)
	_back_wall(img)
	_tools(img)
	_rack(img, rng)
	Store._notice(img)
	Store._near_walls(img)
	Cabin._outline(img)
	return img


## A heavy bench: thick top on four legs, a shelf below, a vise on the end,
## and on it a hand plane, a saw and a curl or two of shavings.
static func paint_bench() -> Image:
	var size := Store.COUNTER
	var img := Image.create_empty(size.x, size.y, false, Image.FORMAT_RGBA8)
	img.fill(Color(0, 0, 0, 0))
	img.fill_rect(Rect2i(3, 14, size.x - 6, 9), Cabin.WOOD_DEEP)
	for x: int in [3, 28, 59, size.x - 8]:
		img.fill_rect(Rect2i(x, 14, 5, 9), Cabin.WOOD)
		img.fill_rect(Rect2i(x + 4, 14, 1, 9), Cabin.WOOD_SHADE)
	img.fill_rect(Rect2i(3, 19, size.x - 6, 2), Cabin.PLANK)
	img.fill_rect(Rect2i(1, 8, size.x - 2, 6), FRESH)
	Cabin._hline(img, 1, size.x - 1, 13, Cabin.WOOD_SHADE)
	Cabin._hline(img, 1, size.x - 1, 12, FRESH_SHADE)
	for from: int in [30, 74]:
		Cabin._hline(img, from, from + 9, 10, FRESH_SHADE)
	# Hand plane.
	img.fill_rect(Rect2i(12, 7, 13, 4), Cabin.PLANK)
	Cabin._hline(img, 12, 25, 10, Cabin.WOOD_DARK)
	img.fill_rect(Rect2i(13, 5, 2, 2), Cabin.WOOD_DARK)
	img.fill_rect(Rect2i(19, 4, 2, 4), STEEL)
	for at: Vector2i in [Vector2i(27, 9), Vector2i(28, 8), Vector2i(29, 9), Vector2i(33, 11), Vector2i(34, 10)]:
		img.set_pixelv(at, Cabin.CREAM)
	# Saw lying flat.
	for x: int in 18:
		img.fill_rect(Rect2i(46 + x, 9, 1, 1 + x / 6), STEEL)
	img.fill_rect(Rect2i(64, 8, 5, 4), Cabin.WOOD_DARK)
	img.set_pixel(66, 10, FRESH)
	# Vise.
	img.fill_rect(Rect2i(82, 5, 3, 6), STEEL_DARK)
	img.fill_rect(Rect2i(87, 5, 3, 6), STEEL_DARK)
	Cabin._hline(img, 82, 90, 8, STEEL)
	Cabin._outline(img)
	return img


## Sawn boards stacked on two bearers.
static func paint_lumber() -> Image:
	var img := Image.create_empty(LUMBER.x, LUMBER.y, false, Image.FORMAT_RGBA8)
	img.fill(Color(0, 0, 0, 0))
	for x: int in [4, 22]:
		img.fill_rect(Rect2i(x, 16, 4, 3), Cabin.WOOD_DARK)
	for row: int in 4:
		var y := 13 - row * 3
		var inset := [1, 2, 1, 4][row] as int
		img.fill_rect(Rect2i(inset, y, LUMBER.x - 2 * inset, 3), FRESH)
		Cabin._hline(img, inset, LUMBER.x - inset, y + 2, FRESH_SHADE)
		img.fill_rect(Rect2i(inset, y, 2, 2), Cabin.CREAM)
	img.fill_rect(Rect2i(4, 1, LUMBER.x - 8, 3), FRESH.lightened(0.15))
	Cabin._outline(img)
	return img


## Sawdust and shavings around where the bench stands.
static func _shavings(img: Image, rng: RandomNumberGenerator) -> void:
	for i: int in 46:
		var at := Vector2i(rng.randi_range(34, 142), rng.randi_range(88, 112))
		img.set_pixelv(at, FRESH if i % 3 else Cabin.CREAM)
		if i % 4 == 0:
			img.set_pixelv(at + Vector2i(1, -1), Cabin.CREAM)


static func _back_wall(img: Image) -> void:
	var wall := Rect2i(Store.SIDE, 0, Store.FLOOR.size.x, Store.BACK)
	img.fill_rect(wall, Cabin.PLANK)
	for x: int in range(wall.position.x + 9, wall.end.x, 10):
		img.fill_rect(Rect2i(x, 0, 1, Store.BACK), Cabin.WOOD_DARK)
	img.fill_rect(Rect2i(wall.position.x, Store.BACK - 4, wall.size.x, 4), Cabin.WOOD_DARK)
	Cabin._hline(img, wall.position.x, wall.end.x, Store.BACK - 4, Cabin.WOOD_SHADE)


## A board of hand tools, each on its nail.
static func _tools(img: Image) -> void:
	img.fill_rect(TOOL_BOARD.grow(1), Cabin.OUTLINE)
	img.fill_rect(TOOL_BOARD, Cabin.WOOD)
	Cabin._hline(img, TOOL_BOARD.position.x, TOOL_BOARD.end.x, TOOL_BOARD.position.y, Cabin.WOOD_LIGHT)
	var left := TOOL_BOARD.position.x
	var top := TOOL_BOARD.position.y
	# Handsaw, hung by its handle: the blade narrows downward.
	img.fill_rect(Rect2i(left + 4, top + 4, 7, 5), Cabin.WOOD_DARK)
	img.fill_rect(Rect2i(left + 6, top + 6, 3, 1), Cabin.WOOD)
	for y: int in 17:
		img.fill_rect(Rect2i(left + 4, top + 9 + y, 7 - y / 4, 1), STEEL if y % 2 else STEEL.lightened(0.15))
	# Hammer.
	img.fill_rect(Rect2i(left + 16, top + 5, 9, 4), STEEL_DARK)
	img.fill_rect(Rect2i(left + 19, top + 9, 2, 14), Cabin.WOOD_LIGHT)
	# Carpenter's square.
	img.fill_rect(Rect2i(left + 30, top + 5, 2, 18), STEEL)
	img.fill_rect(Rect2i(left + 30, top + 21, 11, 2), STEEL)
	# Brace and bit.
	img.fill_rect(Rect2i(left + 45, top + 4, 4, 2), Cabin.WOOD_DARK)
	img.fill_rect(Rect2i(left + 46, top + 6, 1, 4), STEEL_DARK)
	img.fill_rect(Rect2i(left + 46, top + 10, 5, 1), STEEL_DARK)
	img.fill_rect(Rect2i(left + 50, top + 10, 2, 6), Cabin.WOOD_DARK)
	img.fill_rect(Rect2i(left + 46, top + 16, 5, 1), STEEL_DARK)
	img.fill_rect(Rect2i(left + 46, top + 17, 1, 8), STEEL)
	# Chisels.
	for i: int in 2:
		img.fill_rect(Rect2i(left + 55 + i * 4, top + 6, 2, 5), Cabin.WOOD_LIGHT)
		img.fill_rect(Rect2i(left + 55 + i * 4, top + 11, 2, 7 - i * 2), STEEL)


## Lumber on brackets, seen from the ends and sides.
static func _rack(img: Image, rng: RandomNumberGenerator) -> void:
	img.fill_rect(RACK.grow(1), Cabin.OUTLINE)
	img.fill_rect(RACK, Cabin.WOOD_DEEP)
	for row: int in 3:
		var floor_y := RACK.position.y + 10 + row * 11
		for board: int in 3 - row % 2:
			var y := floor_y - 2 - board * 3
			var start := RACK.position.x + 2 + rng.randi() % 6
			var end := RACK.end.x - 2 - rng.randi() % 9
			img.fill_rect(Rect2i(start, y, end - start, 2), FRESH if board % 2 else Cabin.WOOD_LIGHT)
			Cabin._hline(img, start, end, y + 1, FRESH_SHADE)
			img.fill_rect(Rect2i(start, y, 2, 1), Cabin.CREAM)
		Cabin._hline(img, RACK.position.x, RACK.end.x, floor_y, Cabin.WOOD_SHADE)
	for x: int in [RACK.position.x + 12, RACK.end.x - 14]:
		img.fill_rect(Rect2i(x, RACK.position.y, 2, RACK.size.y), Cabin.WOOD_DARK)
