class_name ItemStack
extends RefCounted
## A quantity of one item occupying one inventory slot.

var item: ItemData
var count: int
## Uses left in a tool that has a capacity (water in the can). Unused otherwise.
var charge: int = 0


func _init(p_item: ItemData, p_count: int = 1) -> void:
	item = p_item
	count = p_count
	# Tools start full.
	charge = capacity()


## How many uses this stack's tool can hold, or 0 if it never runs out.
func capacity() -> int:
	var tool_item := item as ToolData
	return tool_item.capacity if tool_item != null else 0


func to_save() -> Dictionary:
	return {"item": String(item.id), "count": count, "charge": charge}


## The stack described by `data`, or null if the game has no such item.
static func from_save(data: Dictionary) -> ItemStack:
	var saved_item := ItemDB.get_item(StringName(data.get("item", "")))
	if saved_item == null:
		return null
	var stack := ItemStack.new(saved_item, int(data.get("count", 1)))
	stack.charge = clampi(int(data.get("charge", 0)), 0, stack.capacity())
	return stack
