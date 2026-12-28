extends SceneTree
## Dev tool: builds the ground the town of Dry Creek stands on, from the same
## TileSet as the farm (run gen_farm_map.gd first if that changed).
##
##   godot --headless --path . -s res://tools/gen_town_map.gd
##
## Buildings, people and signs are placed in scenes/world/town.tscn; this is
## only the street, the dirt and what grows or stands on it. Like the farm's
## tool it will not overwrite an existing map without `-- --force`.

const Tiles := preload("res://scripts/world/farm_tiles.gd")
const Blob := preload("res://scripts/world/blob_tiles.gd")
const Farm := preload("res://tools/gen_farm_map.gd")

const MAP_PATH := "res://scenes/world/town_map.tscn"
const MAP_SIZE := Vector2i(48, 26)
## Main Street, off both edges of the map: west to the ranch, east (closed
## for now) to the badlands. Then footpaths to the well and the two houses.
const ROADS: Array[Rect2i] = [
	Rect2i(0, 12, 48, 3),
	Rect2i(23, 15, 2, 7),
	Rect2i(12, 21, 24, 1),
]
## Rows of the west road that are open; the player walks off the map there.
const WEST_EXIT := Rect2i(0, 12, 1, 3)
## Ground nothing grows on: the street front and the square.
const CLEARINGS: Array[Rect2i] = [
	Rect2i(4, 5, 41, 12),
	Rect2i(1, 10, 4, 7),
	Rect2i(43, 10, 4, 7),
	Rect2i(14, 15, 20, 8),
	Rect2i(6, 16, 36, 6),
]
## Things standing on the ground, by their tile in the TileSet (see PROPS in
## gen_farm_map.gd).
const PROPS: Array[Dictionary] = [
	{"src": Tiles.SRC_CAMP, "at": Vector2i(6, 5), "cell": Vector2i(4, 11)},  # lantern posts
	{"src": Tiles.SRC_CAMP, "at": Vector2i(6, 5), "cell": Vector2i(20, 11)},
	{"src": Tiles.SRC_CAMP, "at": Vector2i(6, 5), "cell": Vector2i(29, 11)},
	{"src": Tiles.SRC_CAMP, "at": Vector2i(6, 5), "cell": Vector2i(45, 11)},
	{"src": Tiles.SRC_CAMP, "at": Vector2i(6, 5), "cell": Vector2i(26, 17)},
	{"src": Tiles.SRC_ELEMENT, "at": Vector2i(11, 2), "cell": Vector2i(9, 15)},  # hitching rails
	{"src": Tiles.SRC_ELEMENT, "at": Vector2i(11, 2), "cell": Vector2i(29, 15)},
	{"src": Tiles.SRC_CAMP, "at": Vector2i(4, 5), "cell": Vector2i(11, 10)},  # rain barrels
	{"src": Tiles.SRC_CAMP, "at": Vector2i(4, 5), "cell": Vector2i(37, 10)},
	{"src": Tiles.SRC_CAMP, "at": Vector2i(0, 1), "cell": Vector2i(37, 8)},  # the smith's wood
	{"src": Tiles.SRC_CAMP, "at": Vector2i(0, 3), "cell": Vector2i(7, 18)},  # hay by the wagon yard
	{"src": Tiles.SRC_CAMP, "at": Vector2i(0, 3), "cell": Vector2i(8, 19)},
	{"src": Tiles.SRC_CAMP, "at": Vector2i(1, 5), "cell": Vector2i(43, 18)},  # chopping block
	{"src": Tiles.SRC_ELEMENT, "at": Vector2i(14, 2), "cell": Vector2i(40, 19)},  # clothesline
	{"src": Tiles.SRC_ELEMENT, "at": Vector2i(0, 2), "cell": Vector2i(2, 11)},  # signposts
	{"src": Tiles.SRC_ELEMENT, "at": Vector2i(0, 2), "cell": Vector2i(46, 15)},
]


func _init() -> void:
	if FileAccess.file_exists(MAP_PATH) and not OS.get_cmdline_user_args().has("--force"):
		push_error("The town map already exists. Re-run with `-- --force` to overwrite.")
		quit(1)
		return
	var tile_set := load(Farm.TILESET_PATH) as TileSet
	var root := Node2D.new()
	root.name = "TownMap"
	root.y_sort_enabled = true
	var ground := _add_layer(root, "Ground", tile_set)
	var decor := _add_layer(root, "Decor", tile_set)
	var objects := _add_layer(root, "Objects", tile_set)
	objects.z_index = 0
	objects.y_sort_enabled = true

	var rng := RandomNumberGenerator.new()
	rng.seed = 1886
	for y: int in MAP_SIZE.y:
		for x: int in MAP_SIZE.x:
			var cell := Vector2i(x, y)
			var edge := x == 0 or y == 0 or x == MAP_SIZE.x - 1 or y == MAP_SIZE.y - 1
			if _is_road(cell):
				var closed := edge and not WEST_EXIT.has_point(cell)
				ground.set_cell(cell, Tiles.SRC_ROAD, Blob.coords(Blob.mask_at(cell, _is_road_or_outside)), Farm.ALT if closed else 0)
			elif edge:
				ground.set_cell(cell, Tiles.SRC_FLOOR, Tiles.GROUND[0], Farm.ALT)
				if (x + y) % 2 == 0:
					objects.set_cell(cell, Tiles.SRC_NATURE, Farm.TREES[rng.randi() % Farm.TREES.size()], Farm.ALT)
			else:
				var plain := rng.randf() < 0.8
				ground.set_cell(cell, Tiles.SRC_FLOOR, Tiles.GROUND[0 if plain else 1 + rng.randi() % (Tiles.GROUND.size() - 1)])
				_scatter(cell, rng, decor, objects)
	for prop: Dictionary in PROPS:
		objects.set_cell(prop.cell, prop.src, prop.at)
		decor.erase_cell(prop.cell)

	var scene := PackedScene.new()
	scene.pack(root)
	var err := ResourceSaver.save(scene, MAP_PATH)
	root.free()
	if err != OK:
		push_error("Could not save the town map (error %d)" % err)
	else:
		print("Wrote ", MAP_PATH)
	quit(err)


func _add_layer(root: Node2D, layer_name: String, tile_set: TileSet) -> TileMapLayer:
	var layer := TileMapLayer.new()
	layer.name = layer_name
	layer.tile_set = tile_set
	layer.z_index = -1
	root.add_child(layer)
	layer.owner = root
	return layer


func _is_road(cell: Vector2i) -> bool:
	for strip: Rect2i in ROADS:
		if strip.has_point(cell):
			return true
	return false


## Main Street runs off both sides, so it has no rounded ends there.
func _is_road_or_outside(cell: Vector2i) -> bool:
	return _is_road(Vector2i(clampi(cell.x, 0, MAP_SIZE.x - 1), cell.y))


## Scrub around the edges of town, a pebble or a twig in the open.
func _scatter(cell: Vector2i, rng: RandomNumberGenerator, decor: TileMapLayer, objects: TileMapLayer) -> void:
	for area: Rect2i in CLEARINGS:
		if area.has_point(cell):
			if rng.randf() < 0.05:
				decor.set_cell(cell, Tiles.SRC_DETAIL, Farm.DETAILS[rng.randi() % Farm.DETAILS.size()])
			return
	var roll := rng.randf()
	if roll < 0.10:
		objects.set_cell(cell, Tiles.SRC_NATURE, Farm.TREES[rng.randi() % Farm.TREES.size()])
	elif roll < 0.13:
		objects.set_cell(cell, Tiles.SRC_NATURE, Farm.DEAD_TREE)
	elif roll < 0.17:
		objects.set_cell(cell, Tiles.SRC_NATURE, Farm.ROCKS[rng.randi() % Farm.ROCKS.size()])
	elif roll < 0.27:
		objects.set_cell(cell, Tiles.SRC_NATURE, Farm.DRY_BRUSH[rng.randi() % Farm.DRY_BRUSH.size()])
	elif roll < 0.40:
		objects.set_cell(cell, Tiles.SRC_NATURE, Farm.GRASS[rng.randi() % Farm.GRASS.size()])
	elif roll < 0.45:
		decor.set_cell(cell, Tiles.SRC_DETAIL, Farm.DETAILS[rng.randi() % Farm.DETAILS.size()])
