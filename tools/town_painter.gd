extends RefCounted
## Draws the town's buildings: frontier false fronts, a plank face standing
## taller than the building behind it, with a painted sign, a porch roof on
## posts and a boardwalk. Same colours and outline as the log cabin
## (cabin_painter.gd). Used by tools/build_derived_art.gd.
##
## Each building is three pictures, so the player can walk along the
## boardwalk with the wall behind them and the porch posts in front:
##   <name>.png        the front, standing on its bottom edge
##   <name>_porch.png  the porch roof and posts, standing at the street
##   <name>_walk.png   the boardwalk, flat on the ground

const Cabin := preload("res://tools/cabin_painter.gd")

const FONT_SHEET := "res://assets/fonts/dry_creek.png"
const FONT_TABLE := "res://assets/fonts/dry_creek.fnt"

## How deep the boardwalk is, and where the porch roof meets the wall,
## measured up from the foot of the wall.
const WALK_DEPTH := 14
const PORCH_TOP := 46
const PORCH_ROOF := 13
const POST_WIDTH := 3
## Clapboards and upright boards.
const BOARD := 4
const UPRIGHT := 6

const SIGN_BOARD := Color("eecf9b")
const SIGN_INK := Color("5c2d25")
const FORGE_LOW := Color("e46d3a")
const FORGE_HOT := Color("ffad5d")

## `sign_y` and the windows are measured up from the foot of the wall.
## "crown" is the shape of the top edge: flat, stepped or peaked.
const BUILDINGS: Dictionary[String, Dictionary] = {
	"general_store": {
		"width": 112, "height": 86, "siding": Color("8d977f"), "shade": Color("707b69"),
		"trim": Color("eecf9b"), "crown": "stepped", "sign": "GENERAL STORE", "sign_y": 74,
		"door": "glass", "windows": [Rect2i(9, 27, 30, 17), Rect2i(73, 27, 30, 17)], "goods": true,
	},
	"saloon": {
		"width": 112, "height": 112, "siding": Color("93503f"), "shade": Color("74392f"),
		"trim": Color("d78b4a"), "crown": "peaked", "sign": "SALOON", "sign_y": 100,
		"door": "batwing", "windows": [
			Rect2i(12, 27, 18, 15), Rect2i(82, 27, 18, 15),
			Rect2i(14, 78, 12, 16), Rect2i(37, 78, 12, 16), Rect2i(63, 78, 12, 16), Rect2i(86, 78, 12, 16),
		],
	},
	"sheriff": {
		"width": 88, "height": 80, "siding": Color("8b8378"), "shade": Color("6f685f"),
		"trim": Color("a3754e"), "crown": "flat", "sign": "SHERIFF", "sign_y": 70,
		"door": "plank", "windows": [Rect2i(9, 27, 15, 13), Rect2i(64, 27, 15, 13)], "bars": true,
	},
	"carpenter": {
		"width": 96, "height": 82, "siding": Color("c79a63"), "shade": Color("a3754e"),
		"trim": Color("965340"), "crown": "peaked", "sign": "CARPENTER", "sign_y": 70,
		"door": "plank", "windows": [Rect2i(10, 27, 18, 14), Rect2i(68, 27, 18, 14)], "upright": true,
	},
	"blacksmith": {
		"width": 96, "height": 80, "siding": Color("6b4c3d"), "shade": Color("523730"),
		"trim": Color("8b8378"), "crown": "flat", "sign": "BLACKSMITH", "sign_y": 70,
		"door": "forge", "windows": [], "upright": true,
	},
}


static func paint_front(building: String) -> Image:
	var b := BUILDINGS[building]
	var rng := RandomNumberGenerator.new()
	rng.seed = hash(building)
	# Three spare pixels each side for the cornice and one below for the outline.
	var size := Vector2i(b.width, b.height + 1)
	var img := _blank(size)
	var foot: int = b.height
	var wall := Rect2i(4, 12, b.width - 8, foot - 12)
	_siding(img, wall, b, rng)
	_crown(img, wall, b)
	_sign(img, b, foot)
	# Corner boards.
	for x: int in [wall.position.x, wall.end.x - 3]:
		img.fill_rect(Rect2i(x, wall.position.y + 4, 3, foot - wall.position.y - 4), b.trim)
		img.fill_rect(Rect2i(x + 2, wall.position.y + 4, 1, foot - wall.position.y - 4), b.trim.darkened(0.25))
	for window: Rect2i in b.windows:
		var rect := Rect2i(window.position.x, foot - window.position.y, window.size.x, window.size.y)
		_window(img, rect, b)
	match b.door:
		"forge":
			_forge(img, foot, b.width)
		_:
			_door(img, foot, b.width, b.door)
	# The porch roof's shadow along the wall.
	for x: int in range(wall.position.x, wall.end.x):
		for y: int in range(foot - PORCH_TOP + PORCH_ROOF, foot - PORCH_TOP + PORCH_ROOF + 3):
			img.set_pixel(x, y, img.get_pixel(x, y).darkened(0.35))
	Cabin._outline(img)
	return img


## The porch: a strip of shake roof and the posts under it. Its bottom edge
## stands at the street edge of the boardwalk.
static func paint_porch(building: String) -> Image:
	var width: int = BUILDINGS[building].width
	var rng := RandomNumberGenerator.new()
	rng.seed = hash(building) + 1
	var height := PORCH_TOP + WALK_DEPTH
	var img := _blank(Vector2i(width, height))
	# Posts first, so the roof lies over their tops.
	var posts: Array[int] = [2, width - 2 - POST_WIDTH]
	# Two more either side of the door on a wide front.
	if width > 90:
		posts.append(width / 2 - 14)
		posts.append(width / 2 + 14 - POST_WIDTH)
	for x: int in posts:
		img.fill_rect(Rect2i(x, PORCH_ROOF, POST_WIDTH, height - PORCH_ROOF - 1), Cabin.WOOD)
		img.fill_rect(Rect2i(x + POST_WIDTH - 1, PORCH_ROOF, 1, height - PORCH_ROOF - 1), Cabin.WOOD_SHADE)
		# A short brace each side, up under the eave.
		for step: int in 4:
			for at: int in [x - 1 - step, x + POST_WIDTH + step]:
				if at > 0 and at < width - 1:
					img.set_pixel(at, PORCH_ROOF + 4 - step, Cabin.WOOD_SHADE)
	for y: int in range(1, PORCH_ROOF):
		var inset := roundi(3.0 * (1.0 - float(y) / (PORCH_ROOF - 1)))
		var colour := Cabin.SHAKE
		if y == 1 or y == 6:
			colour = Cabin.PLANK
		elif y == 5 or y == PORCH_ROOF - 1:
			colour = Cabin.WOOD_DEEP
		Cabin._hline(img, 1 + inset, width - 1 - inset, y, colour)
	for row: int in 2:
		var x := 6 + row * 2
		while x < width - 5:
			img.fill_rect(Rect2i(x, 2 + row * 5, 1, 3 + row), Cabin.WOOD_DEEP)
			x += 4 + rng.randi() % 3
	Cabin._outline(img)
	return img


## Planks laid side by side, their ends to the street, with a dark lip where
## the walk stands above the dirt.
static func paint_walk(building: String) -> Image:
	var width: int = BUILDINGS[building].width
	var rng := RandomNumberGenerator.new()
	rng.seed = hash(building) + 2
	var img := _blank(Vector2i(width, WALK_DEPTH + 2))
	img.fill_rect(Rect2i(0, 0, width, WALK_DEPTH), Cabin.WOOD)
	var x := 0
	while x < width:
		img.fill_rect(Rect2i(x, 0, 1, WALK_DEPTH), Cabin.WOOD_SHADE)
		if rng.randf() < 0.25:
			img.fill_rect(Rect2i(x + 1, 0, 4, WALK_DEPTH), Cabin.WOOD.lightened(0.08))
		if rng.randf() < 0.5:
			img.set_pixel(mini(x + 2, width - 1), WALK_DEPTH - 3, Cabin.WOOD_DARK)
		x += 5
	# Shade against the wall.
	Cabin._hline(img, 0, width, 0, Cabin.WOOD_DARK)
	Cabin._hline(img, 0, width, WALK_DEPTH - 1, Cabin.WOOD_LIGHT)
	Cabin._hline(img, 0, width, WALK_DEPTH, Cabin.WOOD_DEEP)
	Cabin._hline(img, 0, width, WALK_DEPTH + 1, Cabin.OUTLINE)
	return img


## The town's water tower: a stave tank with a cone roof on four braced legs.
static func paint_water_tower() -> Image:
	var size := Vector2i(48, 89)
	var img := _blank(size)
	var foot := size.y - 1
	# Legs and cross braces.
	for step: int in 38:
		var y := foot - 1 - step
		var lean := (38 - step) / 10
		for x: int in [9 - lean, 36 + lean]:
			img.fill_rect(Rect2i(x, y, 3, 1), Cabin.WOOD)
			img.set_pixel(x + 2, y, Cabin.WOOD_SHADE)
		var across := roundi(step * 24.0 / 38.0)
		img.fill_rect(Rect2i(11 + across, y, 2, 1), Cabin.WOOD_SHADE)
		img.fill_rect(Rect2i(35 - across, y, 2, 1), Cabin.WOOD_SHADE)
	img.fill_rect(Rect2i(16, foot - 37, 3, 34), Cabin.WOOD_DARK)
	img.fill_rect(Rect2i(29, foot - 37, 3, 34), Cabin.WOOD_DARK)
	# Platform, tank and hoops.
	img.fill_rect(Rect2i(4, foot - 41, 40, 4), Cabin.WOOD_LIGHT)
	Cabin._hline(img, 4, 44, foot - 38, Cabin.WOOD_SHADE)
	var tank := Rect2i(7, foot - 70, 34, 29)
	img.fill_rect(tank, Cabin.WOOD)
	for x: int in range(tank.position.x + 3, tank.end.x, 4):
		img.fill_rect(Rect2i(x, tank.position.y, 1, tank.size.y), Cabin.WOOD_SHADE)
	img.fill_rect(Rect2i(tank.end.x - 5, tank.position.y, 5, tank.size.y), Cabin.WOOD_SHADE)
	for y: int in [4, 14, 24]:
		Cabin._hline(img, tank.position.x, tank.end.x, tank.position.y + y, Cabin.STONE_DARK)
	# Roof.
	for row: int in 16:
		var half := 2 + roundi(row * 18.0 / 15.0)
		var y := foot - 86 + row
		Cabin._hline(img, 24 - half, 24 + half, y, Cabin.PLANK if row % 5 == 0 else Cabin.SHAKE)
	Cabin._hline(img, 4, 44, foot - 70, Cabin.WOOD_DEEP)
	Cabin._outline(img)
	return img


## A horse trough: planks round a strip of water.
static func paint_trough() -> Image:
	var img := _blank(Vector2i(34, 15))
	img.fill_rect(Rect2i(1, 2, 32, 11), Cabin.WOOD)
	img.fill_rect(Rect2i(3, 3, 28, 4), Color("79b8ce"))
	Cabin._hline(img, 5, 12, 4, Color("71ddee"))
	Cabin._hline(img, 19, 24, 5, Color("71ddee"))
	Cabin._hline(img, 3, 31, 3, Cabin.WOOD_DEEP)
	Cabin._hline(img, 1, 33, 7, Cabin.WOOD_LIGHT)
	Cabin._hline(img, 1, 33, 10, Cabin.WOOD_SHADE)
	Cabin._hline(img, 1, 33, 12, Cabin.WOOD_DEEP)
	for x: int in [1, 30]:
		img.fill_rect(Rect2i(x, 7, 3, 7), Cabin.WOOD_SHADE)
	Cabin._outline(img)
	return img


## The town well: a stone ring under a little shake roof, with a windlass and
## a pail on its rope.
static func paint_well() -> Image:
	var img := _blank(Vector2i(30, 39))
	# Posts and windlass.
	for x: int in [4, 23]:
		img.fill_rect(Rect2i(x, 9, 3, 20), Cabin.WOOD)
		img.fill_rect(Rect2i(x + 2, 9, 1, 20), Cabin.WOOD_SHADE)
	img.fill_rect(Rect2i(7, 14, 16, 3), Cabin.WOOD_LIGHT)
	Cabin._hline(img, 7, 23, 16, Cabin.WOOD_SHADE)
	img.fill_rect(Rect2i(14, 17, 1, 5), Cabin.CREAM)
	img.fill_rect(Rect2i(12, 21, 5, 4), Cabin.PLANK)
	Cabin._hline(img, 12, 17, 21, Cabin.STONE_DARK)
	# Roof.
	for row: int in 9:
		var half := 5 + row
		Cabin._hline(img, 15 - half, 15 + half, 1 + row, Cabin.PLANK if row % 4 == 0 else Cabin.SHAKE)
	Cabin._hline(img, 1, 29, 9, Cabin.WOOD_DEEP)
	# The ring: its dark mouth, the rim, and two courses of stone.
	img.fill_rect(Rect2i(3, 24, 24, 13), Cabin.STONE)
	img.fill_rect(Rect2i(6, 25, 18, 3), Cabin.OUTLINE)
	img.fill_rect(Rect2i(12, 24, 5, 2), Cabin.PLANK)
	img.fill_rect(Rect2i(23, 28, 4, 9), Cabin.STONE_SHADE)
	for y: int in [29, 33]:
		Cabin._hline(img, 3, 27, y, Cabin.STONE_DARK)
	for x: int in range(7, 27, 7):
		img.fill_rect(Rect2i(x, 30, 1, 3), Cabin.STONE_DARK)
		img.fill_rect(Rect2i(x - 3, 34, 1, 3), Cabin.STONE_DARK)
	Cabin._outline(img)
	return img


## The same well after years of neglect, on the ranch: the roof has come down
## across the mouth, one post is snapped off, and the ring has lost stones.
static func paint_broken_well() -> Image:
	var img := _blank(Vector2i(38, 39))
	# The post still standing leans out a little; the other is a stump.
	for y: int in range(8, 27):
		img.fill_rect(Rect2i(7 - (1 if y < 17 else 0), y, 3, 1), Cabin.WOOD_SHADE)
		img.set_pixel(9 - (1 if y < 17 else 0), y, Cabin.WOOD_DARK)
	img.fill_rect(Rect2i(27, 19, 3, 8), Cabin.WOOD_SHADE)
	img.set_pixel(27, 18, Cabin.WOOD_SHADE)
	img.set_pixel(29, 17, Cabin.WOOD_SHADE)
	img.fill_rect(Rect2i(29, 19, 1, 8), Cabin.WOOD_DARK)
	# The ring, lower on the right where the top course has gone.
	img.fill_rect(Rect2i(7, 24, 24, 13), Cabin.STONE_SHADE)
	img.fill_rect(Rect2i(23, 24, 8, 3), Color(0, 0, 0, 0))
	img.fill_rect(Rect2i(27, 27, 4, 2), Color(0, 0, 0, 0))
	img.fill_rect(Rect2i(10, 25, 14, 4), Cabin.OUTLINE)
	for y: int in [29, 33]:
		Cabin._hline(img, 7, 31, y, Cabin.STONE_DARK)
	for x: int in range(11, 31, 7):
		img.fill_rect(Rect2i(x, 30, 1, 3), Cabin.STONE_DARK)
		img.fill_rect(Rect2i(x - 3, 34, 1, 3), Cabin.STONE_DARK)
	for x: int in [8, 15, 22]:
		Cabin._hline(img, x, x + 3, 31, Cabin.STONE)
	# What is left of the roof, slid down on its side over the mouth.
	for step: int in 20:
		var top := 13 + step * 12 / 20
		img.fill_rect(Rect2i(8 + step, top, 1, 6), Cabin.SHAKE if step % 5 else Cabin.WOOD_DEEP)
		img.set_pixel(8 + step, top, Cabin.PLANK)
		img.set_pixel(8 + step, top + 5, Cabin.WOOD_DEEP)
	# Holes in it, and stones and a board on the ground.
	img.fill_rect(Rect2i(14, 19, 2, 2), Cabin.OUTLINE)
	img.fill_rect(Rect2i(20, 22, 3, 2), Cabin.OUTLINE)
	for stone: Rect2i in [Rect2i(32, 33, 4, 4), Rect2i(2, 34, 4, 3)]:
		img.fill_rect(stone, Cabin.STONE_SHADE)
		Cabin._hline(img, stone.position.x, stone.end.x - 1, stone.position.y, Cabin.STONE)
	Cabin._outline(img)
	return img


## Writes `text` with the game's own pixel font, a pixel heavier, as a sign
## painter's brush would.
static func write(img: Image, text: String, at: Vector2i, ink: Color) -> void:
	var glyphs := _glyphs()
	var sheet: Image = glyphs.sheet
	var x := at.x
	for i: int in text.length():
		var glyph: Dictionary = glyphs[text.unicode_at(i)]
		var from: Rect2i = glyph.rect
		for gy: int in from.size.y:
			for gx: int in from.size.x:
				if sheet.get_pixel(from.position.x + gx, from.position.y + gy).a > 0.5:
					img.fill_rect(Rect2i(x + gx, at.y + gy, 2, 1), ink)
		x += glyph.advance + 1


static func text_width(text: String) -> int:
	var glyphs := _glyphs()
	var width := 0
	for i: int in text.length():
		width += glyphs[text.unicode_at(i)].advance + 1
	return width - 1


# --- parts -------------------------------------------------------------------

static func _blank(size: Vector2i) -> Image:
	var img := Image.create_empty(size.x, size.y, false, Image.FORMAT_RGBA8)
	img.fill(Color(0, 0, 0, 0))
	return img


static func _siding(img: Image, wall: Rect2i, b: Dictionary, rng: RandomNumberGenerator) -> void:
	img.fill_rect(wall, b.siding)
	if b.get("upright", false):
		for x: int in range(wall.position.x + UPRIGHT - 1, wall.end.x, UPRIGHT):
			img.fill_rect(Rect2i(x, wall.position.y, 1, wall.size.y), b.shade)
		for i: int in 26:
			var x := wall.position.x + 2 + rng.randi() % (wall.size.x - 4)
			var y := wall.position.y + 4 + rng.randi() % (wall.size.y - 10)
			img.fill_rect(Rect2i(x, y, 1, 2 + rng.randi() % 4), b.shade)
		return
	for y: int in range(wall.end.y - 1, wall.position.y, -BOARD):
		Cabin._hline(img, wall.position.x, wall.end.x, y, b.shade)
		# A butt joint here and there.
		if rng.randf() < 0.6:
			var x := wall.position.x + 8 + rng.randi() % (wall.size.x - 16)
			img.fill_rect(Rect2i(x, y - BOARD + 1, 1, BOARD - 1), b.shade)


## The top edge of the false front, with a cornice along it.
static func _crown(img: Image, wall: Rect2i, b: Dictionary) -> void:
	var middle: int = b.width / 2
	match b.crown:
		"stepped":
			img.fill_rect(Rect2i(middle - 30, 5, 60, wall.position.y - 5), b.siding)
			_cornice(img, 2, middle - 28, wall.position.y, b.trim)
			_cornice(img, middle + 28, b.width - 2, wall.position.y, b.trim)
			_cornice(img, middle - 32, middle + 32, 4, b.trim)
		"peaked":
			for row: int in 9:
				var half := roundi((middle - 6) * (row + 1) / 9.0)
				var y := wall.position.y - 9 + row
				Cabin._hline(img, middle - half, middle + half, y, b.siding)
			for x: int in range(3, b.width - 3):
				var up := roundi(9.0 * (1.0 - absf(x - middle + 0.5) / (middle - 3)))
				img.fill_rect(Rect2i(x, wall.position.y - up, 1, 3), b.trim)
				img.set_pixel(x, wall.position.y - up + 3, (b.trim as Color).darkened(0.35))
		_:
			_cornice(img, 2, b.width - 2, wall.position.y - 1, b.trim)


static func _cornice(img: Image, left: int, right: int, y: int, trim: Color) -> void:
	img.fill_rect(Rect2i(left, y, right - left, 3), trim)
	Cabin._hline(img, left, right, y + 3, trim.darkened(0.35))
	# Brackets.
	for x: int in range(left + 4, right - 3, 9):
		img.fill_rect(Rect2i(x, y + 4, 2, 2), trim.darkened(0.2))


static func _sign(img: Image, b: Dictionary, foot: int) -> void:
	var width := text_width(b.sign)
	var board := Rect2i((b.width - width) / 2 - 4, foot - b.sign_y, width + 8, 13)
	img.fill_rect(board.grow(1), Cabin.WOOD_DEEP)
	img.fill_rect(board, SIGN_BOARD)
	Cabin._hline(img, board.position.x, board.end.x, board.end.y - 1, Color("d2b37d"))
	write(img, b.sign, board.position + Vector2i(4, 3), SIGN_INK)


static func _window(img: Image, rect: Rect2i, b: Dictionary) -> void:
	img.fill_rect(rect.grow(2), Cabin.WOOD_DEEP)
	img.fill_rect(rect.grow(1), b.trim)
	img.fill_rect(rect, Cabin.GLASS)
	if b.get("goods", false):
		_window_goods(img, rect)
	if b.get("bars", false):
		for x: int in range(rect.position.x + 2, rect.end.x, 4):
			img.fill_rect(Rect2i(x, rect.position.y, 1, rect.size.y), Color("8b8378"))
		Cabin._hline(img, rect.position.x, rect.end.x, rect.position.y + rect.size.y / 2, Color("8b8378"))
	else:
		# Sash bars.
		var middle := rect.position.x + rect.size.x / 2
		img.fill_rect(Rect2i(middle, rect.position.y, 1, rect.size.y), b.trim)
		if not b.get("goods", false):
			Cabin._hline(img, rect.position.x, rect.end.x, rect.position.y + rect.size.y / 2, b.trim)
		for i: int in 3:
			img.set_pixel(rect.position.x + 1 + i, rect.position.y + 3 - i, Cabin.GLINT)
	# Sill.
	img.fill_rect(Rect2i(rect.position.x - 2, rect.end.y + 1, rect.size.x + 4, 2), b.trim)
	Cabin._hline(img, rect.position.x - 2, rect.end.x + 2, rect.end.y + 3, Cabin.WOOD_DEEP)


## A few things for sale, standing along the bottom of the glass.
static func _window_goods(img: Image, rect: Rect2i) -> void:
	var colours: Array[Color] = [Color("d78b4a"), Color("5b7186"), Color("8f3e56"), Color("eecf9b"), Color("5f7160")]
	var x := rect.position.x + 2
	var i := rect.position.x
	while x < rect.end.x - 3:
		var tall := 4 + (i * 3) % 5
		img.fill_rect(Rect2i(x, rect.end.y - tall, 3, tall), colours[i % colours.size()])
		Cabin._hline(img, x, x + 3, rect.end.y - tall, colours[i % colours.size()].lightened(0.25))
		x += 5
		i += 1


static func _door(img: Image, foot: int, width: int, kind: String) -> void:
	var door := Rect2i(width / 2 - 7, foot - 26, 14, 26)
	img.fill_rect(door.grow_individual(2, 2, 2, 0), Cabin.WOOD_DEEP)
	img.fill_rect(door.grow_individual(1, 1, 1, 0), Cabin.WOOD_LIGHT)
	if kind == "batwing":
		# Dark inside, and two short louvred doors hanging in the gap.
		img.fill_rect(door, Cabin.OUTLINE)
		for side: int in 2:
			var leaf := Rect2i(door.position.x + side * 7, door.position.y + 8, 7, 12)
			img.fill_rect(leaf, Cabin.WOOD_LIGHT)
			for y: int in range(leaf.position.y + 2, leaf.end.y - 1, 2):
				Cabin._hline(img, leaf.position.x + 1, leaf.end.x - 1, y, Cabin.WOOD_SHADE)
			img.fill_rect(Rect2i(leaf.position.x + 6 - side * 6, leaf.position.y, 1, leaf.size.y), Cabin.WOOD_DEEP)
		return
	img.fill_rect(door, Cabin.PLANK)
	for x: int in [door.position.x + 4, door.position.x + 9]:
		img.fill_rect(Rect2i(x, door.position.y, 1, door.size.y), Cabin.WOOD_DARK)
	if kind == "glass":
		var pane := Rect2i(door.position.x + 2, door.position.y + 3, 10, 9)
		img.fill_rect(pane, Cabin.WOOD_DARK)
		img.fill_rect(pane.grow(-1), Cabin.GLASS)
		img.set_pixel(pane.position.x + 2, pane.position.y + 2, Cabin.GLINT)
		img.set_pixel(pane.position.x + 3, pane.position.y + 2, Cabin.GLINT)
	else:
		Cabin._hline(img, door.position.x, door.end.x, door.position.y + 4, Cabin.WOOD_DARK)
	Cabin._hline(img, door.position.x, door.end.x, door.end.y - 6, Cabin.WOOD_DARK)
	img.fill_rect(Rect2i(door.end.x - 3, door.position.y + 14, 2, 2), Cabin.CREAM)


## The smithy has no front wall: a wide dark opening with the forge at the
## back, an anvil on its block and tools along the beam.
static func _forge(img: Image, foot: int, width: int) -> void:
	var opening := Rect2i(12, foot - 31, width - 24, 31)
	img.fill_rect(opening.grow_individual(2, 2, 2, 0), Cabin.WOOD_DEEP)
	img.fill_rect(opening, Color("2b2023"))
	img.fill_rect(Rect2i(opening.position.x, foot - 5, opening.size.x, 5), Color("3b2a22"))
	# Stone forge with a bed of coals and a hood.
	var forge := Rect2i(width / 2 + 4, foot - 14, 24, 10)
	img.fill_rect(forge, Cabin.STONE_SHADE)
	Cabin._hline(img, forge.position.x, forge.end.x, forge.position.y + 5, Cabin.STONE_DARK)
	for x: int in range(forge.position.x + 4, forge.end.x, 7):
		img.fill_rect(Rect2i(x, forge.position.y + 1, 1, 4), Cabin.STONE_DARK)
		img.fill_rect(Rect2i(x + 3, forge.position.y + 6, 1, 4), Cabin.STONE_DARK)
	img.fill_rect(Rect2i(forge.position.x + 3, forge.position.y - 2, 18, 2), FORGE_LOW)
	img.fill_rect(Rect2i(forge.position.x + 6, forge.position.y - 4, 11, 3), FORGE_LOW)
	img.fill_rect(Rect2i(forge.position.x + 8, forge.position.y - 3, 7, 3), FORGE_HOT)
	for row: int in 8:
		Cabin._hline(img, forge.position.x + 8 - row, forge.end.x - 8 + row, opening.position.y + 3 + row, Cabin.STONE_DARK)
	# Anvil.
	var ax := width / 2 - 22
	img.fill_rect(Rect2i(ax + 3, foot - 8, 8, 5), Cabin.WOOD_SHADE)
	img.fill_rect(Rect2i(ax + 5, foot - 11, 4, 3), Color("8b8378"))
	img.fill_rect(Rect2i(ax, foot - 14, 14, 3), Color("a9a59c"))
	img.fill_rect(Rect2i(ax - 2, foot - 14, 2, 1), Color("a9a59c"))
	# Tongs and hammers hung from the beam.
	for i: int in 4:
		var x := opening.position.x + 5 + i * 7
		img.fill_rect(Rect2i(x, opening.position.y + 3, 1, 5 + i % 2 * 2), Color("8b8378"))
		img.fill_rect(Rect2i(x - 1, opening.position.y + 7 + i % 2 * 2, 3, 2), Color("8b8378"))


static var _glyph_cache: Dictionary = {}


## Character code -> {"rect": where it is on the font sheet, "advance"}, and
## "sheet": the sheet itself.
static func _glyphs() -> Dictionary:
	if not _glyph_cache.is_empty():
		return _glyph_cache
	_glyph_cache["sheet"] = Image.load_from_file(ProjectSettings.globalize_path(FONT_SHEET))
	for line: String in FileAccess.get_file_as_string(FONT_TABLE).split("\n"):
		if not line.begins_with("char id="):
			continue
		var values := {}
		for pair: String in line.split(" ", false):
			var parts := pair.split("=")
			if parts.size() == 2:
				values[parts[0]] = int(parts[1])
		_glyph_cache[values.id] = {
			"rect": Rect2i(values.x, values.y, values.width, values.height), "advance": values.xadvance,
		}
	return _glyph_cache
