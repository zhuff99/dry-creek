extends Node
## Persistent player and ranch state (autoload "GameState").
##
## State lives here rather than in scenes so it survives area changes and keeps
## simulating while the player is away from the farm (in town, or in jail).

const INVENTORY_SIZE := 27
const HOTBAR_SIZE := 9
## Item id -> count handed to a new game, in hotbar order. The other tools are
## bought at the general store in town.
const STARTING_ITEMS := {
	&"hoe": 1,
	&"watering_can": 1,
	&"corn_seeds": 12,
	&"bean_seeds": 12,
	&"revolver_rounds": 24,
}
## Enough for one of the big tools, or a scythe and some seed: what to clear
## first is the first choice of the game.
const STARTING_MONEY := 150
const STARTING_HEALTH := 10
const STARTING_STAMINA := 100.0
## Seconds without working before stamina starts coming back.
const STAMINA_REST_DELAY := 1.2
## Stamina regained per second after that.
const STAMINA_REGEN := 14.0
## How much of every point spent is gone until you sleep: the level stamina
## refills to drops by this share of the cost.
const FATIGUE_SHARE := 0.25
## The most damage the cabin's wall can take.
const CABIN_MAX_DAMAGE := 8
## A damaged cabin is draughty: the player wakes this much short of full
## stamina for every point of damage.
const DRAUGHT_STAMINA := 5.0
## Share of your money that passing out costs (someone has to get you home).
const PASS_OUT_COST := 0.1
## The gun the ranch came with. It is worn, not carried in the bag.
const STARTING_WEAPON := &"revolver"

var money: int = 0
var inventory := Inventory.new(INVENTORY_SIZE)
var farm := FarmData.new()
## What the carpenter has done, and is to do, on the ranch.
var works := RanchWorks.new()
var selected_slot: int = 0
var max_health: int = STARTING_HEALTH
var health: int = STARTING_HEALTH:
	set(value):
		health = clampi(value, 0, max_health)
		EventBus.health_changed.emit(health, max_health)
var max_stamina: float = STARTING_STAMINA
## How far stamina refills today. Work wears it down; a night's sleep puts
## it back to `max_stamina`.
var stamina_ceiling: float = STARTING_STAMINA
## What is left right now. Tool work spends it; shooting does not.
var stamina: float = STARTING_STAMINA
## The gun on the player's hip, or null if they own none.
var weapon: WeaponData
## Rounds in that gun right now.
var rounds_loaded: int = 0:
	set(value):
		rounds_loaded = value
		EventBus.rounds_changed.emit(rounds_loaded)
## Goods waiting in the shipping crate: item id -> count. Paid out overnight.
var shipping_bin: Dictionary[StringName, int] = {}
## Wild animals killed today, by the key their spawner gave them. They are
## back tomorrow.
var wildlife_killed: Dictionary[String, bool] = {}

## True while a menu (the backpack, the build menu) is open. The game keeps
## running and the player can walk, but clicks in the world do nothing.
var menu_open: bool = false
## Things lying on the ground, by the scene path of the area they are in:
## a list of {"item": id, "count": n, "charge": n, "position": Vector2}.
## Plain data, so it survives the area being freed (and saves easily).
var ground_items: Dictionary[String, Array] = {}
## The id of what the saw builds (a BuildableData). Chosen in the build menu.
var blueprint_id: StringName = &""
## How torn up the cabin is, 0 to CABIN_MAX_DAMAGE. It stays until mended.
var cabin_damage: int = 0
## Coyotes of tonight's pack that have been killed. The rest come back if
## the player steps out again; tomorrow night the pack is whole.
var coyotes_killed_tonight: int = 0

## Seconds of rest still needed before stamina starts refilling.
var _rest_wait: float = 0.0


func _ready() -> void:
	new_game()
	EventBus.day_ended.connect(_on_day_ended)


## Everything as it is on the first morning. Anything added to the state
## above belongs here too, and in to_save and from_save if it should last.
func new_game() -> void:
	money = STARTING_MONEY
	inventory.clear()
	for id: StringName in STARTING_ITEMS:
		inventory.add_item(ItemDB.get_item(id), STARTING_ITEMS[id])
	farm.clear()
	works.clear()
	selected_slot = 0
	max_health = STARTING_HEALTH
	health = max_health
	max_stamina = STARTING_STAMINA
	rest_fully()
	weapon = ItemDB.get_item(STARTING_WEAPON) as WeaponData
	rounds_loaded = weapon.chambers
	shipping_bin.clear()
	wildlife_killed.clear()
	coyotes_killed_tonight = 0
	ground_items.clear()
	blueprint_id = &""
	cabin_damage = 0
	menu_open = false


## The state as plain data for the save file. Only what outlives a night is
## here: a save is always made in the morning (see SaveGame).
func to_save() -> Dictionary:
	var saved_ground := {}
	for area_key: String in ground_items:
		var records := []
		for record: Dictionary in ground_items[area_key]:
			records.append({
				"item": String(record.item), "count": record.count, "charge": record.charge,
				"x": record.position.x, "y": record.position.y,
			})
		if not records.is_empty():
			saved_ground[area_key] = records
	return {
		"money": money,
		"inventory": inventory.to_save(),
		"selected_slot": selected_slot,
		"max_health": max_health,
		"health": health,
		"max_stamina": max_stamina,
		"stamina_ceiling": stamina_ceiling,
		"stamina": stamina,
		"weapon": String(weapon.id) if weapon != null else "",
		"rounds_loaded": rounds_loaded,
		"blueprint": String(blueprint_id),
		"cabin_damage": cabin_damage,
		"ground_items": saved_ground,
		"farm": farm.to_save(),
		"works": works.to_save(),
	}


## Takes on a saved state. Call new_game first: whatever the data does not
## mention stays as it is.
func from_save(data: Dictionary) -> void:
	money = int(data.get("money", money))
	inventory.from_save(data.get("inventory", []))
	selected_slot = clampi(int(data.get("selected_slot", 0)), 0, HOTBAR_SIZE - 1)
	max_health = int(data.get("max_health", max_health))
	health = int(data.get("health", max_health))
	max_stamina = float(data.get("max_stamina", max_stamina))
	stamina_ceiling = clampf(float(data.get("stamina_ceiling", max_stamina)), 0.0, max_stamina)
	stamina = clampf(float(data.get("stamina", stamina_ceiling)), 0.0, stamina_ceiling)
	var weapon_id := StringName(data.get("weapon", STARTING_WEAPON))
	weapon = ItemDB.get_item(weapon_id) as WeaponData if weapon_id != &"" else null
	rounds_loaded = clampi(int(data.get("rounds_loaded", 0)), 0, weapon.chambers) if weapon != null else 0
	blueprint_id = StringName(data.get("blueprint", ""))
	cabin_damage = clampi(int(data.get("cabin_damage", 0)), 0, CABIN_MAX_DAMAGE)
	ground_items.clear()
	var saved_ground: Dictionary = data.get("ground_items", {})
	for area_key: String in saved_ground:
		for record: Dictionary in saved_ground[area_key]:
			var stack := ItemStack.from_save(record)
			if stack != null:
				add_ground_item(area_key, stack, Vector2(record.get("x", 0.0), record.get("y", 0.0)))
	farm.from_save(data.get("farm", {}))
	works.from_save(data.get("works", []))


func _process(delta: float) -> void:
	if stamina >= stamina_ceiling:
		return
	_rest_wait -= delta
	if _rest_wait > 0.0:
		return
	stamina = minf(stamina + STAMINA_REGEN * delta, stamina_ceiling)
	_report_stamina()


func add_money(amount: int) -> void:
	money += amount
	EventBus.money_changed.emit(money)


## Takes health away. At nothing, the player passes out.
func hurt(amount: int) -> void:
	if health <= 0:
		return
	health -= amount
	if health <= 0:
		pass_out(&"hurt")


## The player drops where they stand: the day ends, a share of their money
## goes, and they wake at home (World and the day transition do the rest).
## `cause` is &"hurt" or &"late".
func pass_out(cause: StringName) -> void:
	var lost := int(money * PASS_OUT_COST)
	if lost > 0:
		add_money(-lost)
	EventBus.player_passed_out.emit(lost, cause)


func heal(amount: int) -> void:
	health += amount


## Puts `stack` on the ground in the area `area_key` and returns its record.
func add_ground_item(area_key: String, stack: ItemStack, where: Vector2) -> Dictionary:
	var record := {"item": stack.item.id, "count": stack.count, "charge": stack.charge, "position": where}
	if not ground_items.has(area_key):
		ground_items[area_key] = []
	ground_items[area_key].append(record)
	return record


func remove_ground_item(area_key: String, record: Dictionary) -> void:
	if ground_items.has(area_key):
		ground_items[area_key].erase(record)


func ground_items_in(area_key: String) -> Array:
	return ground_items.get(area_key, [])


## What the saw builds right now: the chosen piece, or the first one if
## none has been chosen yet. Null if nothing can be built.
func blueprint() -> BuildableData:
	var all := ItemDB.buildables()
	for piece: BuildableData in all:
		if piece.id == blueprint_id:
			return piece
	return all[0] if not all.is_empty() else null


func set_blueprint(id: StringName) -> void:
	blueprint_id = id
	EventBus.blueprint_changed.emit()


func damage_cabin(amount: int) -> void:
	cabin_damage = clampi(cabin_damage + amount, 0, CABIN_MAX_DAMAGE)
	EventBus.cabin_damage_changed.emit(cabin_damage)


func mend_cabin(amount: int) -> void:
	damage_cabin(-amount)


## True if there is stamina for something costing `cost`.
func can_exert(cost: float) -> bool:
	return cost <= 0.0 or stamina >= cost


## True if `cost` is more than today's rest can ever give back: no amount of
## waiting will do, only sleep.
func is_worn_out_for(cost: float) -> bool:
	return cost > stamina_ceiling


## Spends stamina on a piece of work. Most of it comes back with rest; the
## remainder is the day's wear, and lowers how far the bar refills.
func exert(cost: float) -> void:
	if cost <= 0.0:
		return
	stamina = maxf(stamina - cost, 0.0)
	stamina_ceiling = maxf(stamina_ceiling - cost * FATIGUE_SHARE, 0.0)
	_rest_wait = STAMINA_REST_DELAY
	_report_stamina()


## Fully rested, as after a night's sleep.
func rest_fully() -> void:
	stamina_ceiling = max_stamina
	stamina = max_stamina
	_report_stamina()


func _report_stamina() -> void:
	EventBus.stamina_changed.emit(stamina, stamina_ceiling, max_stamina)


func select_slot(index: int) -> void:
	selected_slot = posmod(index, HOTBAR_SIZE)
	EventBus.hotbar_slot_selected.emit(selected_slot)


## The stack in the selected hotbar slot, or null if that slot is empty.
func selected_stack() -> ItemStack:
	return inventory.get_slot(selected_slot)


func ship(item: ItemData, count: int) -> void:
	shipping_bin[item.id] = shipping_bin.get(item.id, 0) + count


func shipping_bin_value() -> int:
	var total := 0
	for id: StringName in shipping_bin:
		total += ItemDB.get_item(id).sell_price * shipping_bin[id]
	return total


func _on_day_ended(_day: int) -> void:
	# First, so a cabin mended tonight is not draughty this morning.
	works.work_overnight()
	# A night's sleep mends everything, for now.
	health = max_health
	rest_fully()
	if cabin_damage > 0:
		stamina_ceiling = maxf(max_stamina - cabin_damage * DRAUGHT_STAMINA, 0.0)
		stamina = stamina_ceiling
		_report_stamina()
	wildlife_killed.clear()
	coyotes_killed_tonight = 0
	farm.advance_day()
	var total := shipping_bin_value()
	shipping_bin.clear()
	if total > 0:
		add_money(total)
	EventBus.shipment_paid.emit(total)
