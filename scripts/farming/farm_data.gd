class_name FarmData
extends RefCounted
## All tilled plots on the ranch, which debris has been cleared, what the
## player has built, and the rules for changing them.
##
## Holds no nodes. FarmGrid draws it when the farm scene is loaded, but
## advance_day() works without a scene, so crops keep growing (or drying out)
## while the player is elsewhere.

## A plot was added, changed, or needs redrawing.
signal plot_changed(cell: Vector2i)
## Report once after all plots have been processed, even when away from home.
signal crop_report(at_risk: int, lost: int)
## A rock, tree or patch of brush was removed for good.
signal debris_cleared(cell: Vector2i)
## Something was built, taken down, damaged or mended at `cell`.
signal built_changed(cell: Vector2i)

var plots: Dictionary[Vector2i, FarmPlot] = {}
## Cells whose debris is gone. The map itself is never edited, so this is what
## a save needs to remember. Used as a set; the value is always true.
var cleared_debris: Dictionary[Vector2i, bool] = {}
## Hits landed so far on debris that takes more than one.
var debris_damage: Dictionary[Vector2i, int] = {}
## What stands on each built tile: the id of its BuildableData.
var built: Dictionary[Vector2i, StringName] = {}
## Blows taken so far by built pieces that are damaged.
var built_damage: Dictionary[Vector2i, int] = {}


func get_plot(cell: Vector2i) -> FarmPlot:
	return plots.get(cell)


func is_tilled(cell: Vector2i) -> bool:
	return plots.has(cell)


## The crop planted at `cell`, or null.
func get_crop(cell: Vector2i) -> CropData:
	var plot := get_plot(cell)
	if plot == null or not plot.has_crop():
		return null
	return ItemDB.get_crop(plot.crop_id)


func till(cell: Vector2i) -> bool:
	if plots.has(cell) or built.has(cell):
		return false
	plots[cell] = FarmPlot.new()
	plot_changed.emit(cell)
	return true


func water(cell: Vector2i) -> bool:
	var plot := get_plot(cell)
	if plot == null or plot.watered:
		return false
	plot.watered = true
	plot.dry_days = 0
	plot_changed.emit(cell)
	return true


func can_plant(cell: Vector2i) -> bool:
	var plot := get_plot(cell)
	return plot != null and not plot.has_crop()


func plant(cell: Vector2i, crop: CropData) -> bool:
	if not can_plant(cell):
		return false
	var plot := get_plot(cell)
	plot.crop_id = crop.id
	plot.days_grown = 0
	plot.dry_days = 0
	plot_changed.emit(cell)
	return true


func can_harvest(cell: Vector2i) -> bool:
	var crop := get_crop(cell)
	return crop != null and crop.is_mature(get_plot(cell).days_grown)


## Picks the ripe crop at `cell` and returns what it yielded, or null.
func harvest(cell: Vector2i) -> ItemStack:
	if not can_harvest(cell):
		return null
	var plot := get_plot(cell)
	var crop := get_crop(cell)
	var amount := randi_range(crop.harvest_min, crop.harvest_max)
	if crop.regrow_days > 0:
		# Step growth back so it needs regrow_days more watered days.
		plot.days_grown = maxi(0, crop.days_to_mature - crop.regrow_days)
	else:
		plot.clear_crop()
	plot_changed.emit(cell)
	return ItemStack.new(crop.harvest_item, amount)


func is_built(cell: Vector2i) -> bool:
	return built.has(cell)


## What is built at `cell`, or null.
func get_built(cell: Vector2i) -> BuildableData:
	if not built.has(cell):
		return null
	return ItemDB.get_buildable(built[cell])


## Puts `piece` up at `cell`. Not on soil, and not where something stands.
func build(cell: Vector2i, piece: BuildableData) -> bool:
	if built.has(cell) or plots.has(cell):
		return false
	built[cell] = piece.id
	built_changed.emit(cell)
	return true


## Takes down whatever is built at `cell` and returns what it was, or null.
func unbuild(cell: Vector2i) -> BuildableData:
	var piece := get_built(cell)
	if piece == null:
		return null
	built.erase(cell)
	built_damage.erase(cell)
	built_changed.emit(cell)
	return piece


## Lands blows on the piece at `cell`. True if that brought it down.
func damage_built(cell: Vector2i, amount: int) -> bool:
	var piece := get_built(cell)
	if piece == null:
		return false
	var damage: int = built_damage.get(cell, 0) + amount
	if damage >= piece.max_health:
		unbuild(cell)
		return true
	built_damage[cell] = damage
	built_changed.emit(cell)
	return false


func repair_built(cell: Vector2i, amount: int) -> void:
	var damage: int = built_damage.get(cell, 0) - amount
	if damage > 0:
		built_damage[cell] = damage
	else:
		built_damage.erase(cell)
	built_changed.emit(cell)


## Cells that have a crop growing in them, at any age.
func crop_cells() -> Array[Vector2i]:
	var cells: Array[Vector2i] = []
	for cell: Vector2i in plots:
		if plots[cell].has_crop():
			cells.append(cell)
	return cells


## An animal eats the crop at `cell`. The soil stays tilled. True if there
## was a crop to eat.
func eat_crop(cell: Vector2i) -> bool:
	var plot := get_plot(cell)
	if plot == null or not plot.has_crop():
		return false
	plot.clear_crop()
	plot_changed.emit(cell)
	return true


## Lands one tool hit on the debris at `cell`, which takes `hits_needed` in
## total. Returns true if this hit removed it.
func hit_debris(cell: Vector2i, hits_needed: int) -> bool:
	var damage: int = debris_damage.get(cell, 0) + 1
	if damage < hits_needed:
		debris_damage[cell] = damage
		return false
	debris_damage.erase(cell)
	cleared_debris[cell] = true
	debris_cleared.emit(cell)
	return true


## Ripe crops wait safely: clicking them picks rather than waters them.
## Withering leaves the soil ready for fresh seed.
func advance_day() -> void:
	var at_risk := 0
	var lost := 0
	for cell: Vector2i in plots:
		var plot: FarmPlot = plots[cell]
		if plot.has_crop() and not can_harvest(cell):
			if plot.watered:
				plot.days_grown += 1
			else:
				plot.dry_days += 1
				if plot.dry_days >= FarmPlot.DRY_LIMIT:
					plot.clear_crop()
					lost += 1
				elif plot.at_risk():
					at_risk += 1
		plot.watered = false
		plot_changed.emit(cell)
	crop_report.emit(at_risk, lost)


## Back to untouched land.
func clear() -> void:
	plots.clear()
	cleared_debris.clear()
	debris_damage.clear()
	built.clear()
	built_damage.clear()


func to_save() -> Dictionary:
	var saved_plots := {}
	for cell: Vector2i in plots:
		var plot := plots[cell]
		saved_plots[_cell_key(cell)] = {
			"watered": plot.watered, "crop": String(plot.crop_id),
			"days_grown": plot.days_grown, "dry_days": plot.dry_days}
	var saved_built := {}
	for cell: Vector2i in built:
		saved_built[_cell_key(cell)] = String(built[cell])
	var saved_cleared := []
	for cell: Vector2i in cleared_debris:
		saved_cleared.append(_cell_key(cell))
	return {
		"plots": saved_plots,
		"cleared_debris": saved_cleared,
		"debris_damage": _save_counts(debris_damage),
		"built": saved_built,
		"built_damage": _save_counts(built_damage),
	}


## Fills the farm from saved data without announcing each tile, so do it
## before the farm scene is built. Crops and pieces the game no longer has
## are left out.
func from_save(data: Dictionary) -> void:
	clear()
	var saved_plots: Dictionary = data.get("plots", {})
	for key: String in saved_plots:
		var plot := FarmPlot.new()
		plot.watered = bool(saved_plots[key].get("watered", false))
		var crop_id := StringName(saved_plots[key].get("crop", ""))
		if crop_id != &"" and ItemDB.get_crop(crop_id) != null:
			plot.crop_id = crop_id
			plot.days_grown = int(saved_plots[key].get("days_grown", 0))
			if not plot.watered and not ItemDB.get_crop(crop_id).is_mature(plot.days_grown):
				plot.dry_days = clampi(int(saved_plots[key].get("dry_days", 0)), 0, FarmPlot.DRY_LIMIT - 1)
		plots[_key_cell(key)] = plot
	for key: String in data.get("cleared_debris", []):
		cleared_debris[_key_cell(key)] = true
	var saved_built: Dictionary = data.get("built", {})
	for key: String in saved_built:
		var piece_id := StringName(saved_built[key])
		if ItemDB.get_buildable(piece_id) != null:
			built[_key_cell(key)] = piece_id
	_load_counts(data.get("debris_damage", {}), debris_damage)
	_load_counts(data.get("built_damage", {}), built_damage)


# JSON keys are text, so a cell is written as "x,y".
static func _cell_key(cell: Vector2i) -> String:
	return "%d,%d" % [cell.x, cell.y]


static func _key_cell(key: String) -> Vector2i:
	var parts := key.split(",")
	return Vector2i(int(parts[0]), int(parts[1]))


static func _save_counts(counts: Dictionary[Vector2i, int]) -> Dictionary:
	var saved := {}
	for cell: Vector2i in counts:
		saved[_cell_key(cell)] = counts[cell]
	return saved


static func _load_counts(saved: Dictionary, into: Dictionary[Vector2i, int]) -> void:
	for key: String in saved:
		into[_key_cell(key)] = int(saved[key])
