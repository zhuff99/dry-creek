class_name FarmPlot
extends RefCounted
## State of one tilled tile. Plain data so it can be saved as-is.

const DRY_LIMIT := 3

var watered: bool = false
## Empty when nothing is planted.
var crop_id: StringName = &""
## Number of days the crop was watered, which is what drives growth.
var days_grown: int = 0
## Consecutive missed waterings. A ripe plant can wait for picking.
var dry_days: int = 0


func at_risk() -> bool:
	return dry_days >= DRY_LIMIT - 1 and not watered


func clear_crop() -> void:
	crop_id = &""
	days_grown = 0
	dry_days = 0


func has_crop() -> bool:
	return crop_id != &""
