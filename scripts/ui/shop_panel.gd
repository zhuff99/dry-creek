class_name ShopPanel
extends SidePanel
## Trading over a shop counter. Two tabs: Buy shows the shop's stock, Sell
## shows what the player is carrying that is worth something. The panel below
## tells about the item under the mouse. A click trades one; with
## split_stack (Shift) held it trades BULK of them, or sells the lot.
##
## Opened by EventBus.shop_requested. Walking away from the counter closes it.

const CELL := Vector2(22, 22)
const COLUMNS := 8
## How many of something Shift buys at once.
const BULK := 10
## How far from the counter the player can be, in pixels.
const REACH := 60.0
const SHORT := Color(1.0, 0.45, 0.4)
const CANNOT_AFFORD := Color(1, 1, 1, 0.35)

var shop: ShopData
var selling: bool = false

var _counter: Node2D
## The item the details are about.
var _shown: ItemData
var _buttons: Dictionary[StringName, Button] = {}

@onready var _title: Label = $Margin/VBox/Title
@onready var _buy_tab: Button = $Margin/VBox/Tabs/Buy
@onready var _sell_tab: Button = $Margin/VBox/Tabs/Sell
@onready var _grid: GridContainer = $Margin/VBox/Grid
@onready var _empty_label: Label = $Margin/VBox/Empty
@onready var _name_label: Label = $Margin/VBox/Details/Name
@onready var _price_label: Label = $Margin/VBox/Details/Price
@onready var _about_label: Label = $Margin/VBox/Details/About
@onready var _hint: Label = $Margin/VBox/Hint


func _ready() -> void:
	super()
	_grid.columns = COLUMNS
	_buy_tab.pressed.connect(show_side.bind(false))
	_sell_tab.pressed.connect(show_side.bind(true))
	EventBus.shop_requested.connect(_on_shop_requested)
	EventBus.money_changed.connect(func(_amount: int) -> void: _refresh_details())
	GameState.inventory.changed.connect(_rebuild)


func _process(delta: float) -> void:
	super(delta)
	if visible and not _at_counter():
		close()


## Shows the Buy tab, or the Sell tab.
func show_side(sell: bool) -> void:
	if selling != sell:
		Audio.play(&"select")
	selling = sell
	_shown = null
	_rebuild()


## The button for the item with this id on the tab showing now, or null.
func item_button(id: StringName) -> Button:
	return _buttons.get(id)


## Buys up to `count`, as many as there is money and room for. Returns how
## many were bought.
func buy(item: ItemData, count: int) -> int:
	# One tool at a time, whatever was held down.
	var wanted := 1 if item.max_stack == 1 else count
	var bought := 0
	while bought < wanted and GameState.money >= item.buy_price * (bought + 1) and GameState.inventory.can_fit(item, bought + 1):
		bought += 1
	if bought == 0:
		Audio.play(&"error")
		if GameState.money < item.buy_price:
			EventBus.toast_requested.emit("You can't afford that.")
		else:
			EventBus.toast_requested.emit("Your backpack is full.")
		return 0
	GameState.add_money(-item.buy_price * bought)
	GameState.inventory.add_item(item, bought)
	Audio.play(&"coins")
	return bought


## Sells up to `count` of what the player carries, paid on the spot. Returns
## how many were sold.
func sell(item: ItemData, count: int) -> int:
	if item.sell_price <= 0:
		return 0
	var sold := GameState.inventory.remove_item(item, count)
	if sold > 0:
		GameState.add_money(item.sell_price * sold)
		Audio.play(&"coins")
	return sold


func _on_shop_requested(p_shop: ShopData, counter: Node2D) -> void:
	if visible:
		close()
		return
	shop = p_shop
	_counter = counter
	_title.text = shop.display_name
	_sell_tab.visible = shop.buys_goods
	selling = false
	_shown = null
	open()


func _on_opened() -> void:
	_rebuild()


func _at_counter() -> bool:
	var player := get_tree().get_first_node_in_group(&"player") as Node2D
	return (is_instance_valid(_counter) and _counter.is_inside_tree() and player != null
			and player.global_position.distance_to(_counter.global_position) <= REACH)


func _rebuild() -> void:
	if not visible or shop == null:
		return
	for button: Button in _buttons.values():
		_grid.remove_child(button)
		button.queue_free()
	_buttons.clear()
	for item: ItemData in _sellable() if selling else shop.stock:
		_buttons[item.id] = _make_button(item)
	_buy_tab.set_pressed_no_signal(not selling)
	_sell_tab.set_pressed_no_signal(selling)
	_empty_label.visible = _buttons.is_empty()
	if _shown == null or not _buttons.has(_shown.id):
		# Whatever was being looked at is gone: show the first of what is left.
		_shown = null
		for id: StringName in _buttons:
			_shown = ItemDB.get_item(id)
			break
	_hint.text = "Click to sell one. Shift-click sells them all." if selling else "Click to buy one. Shift-click buys %d." % BULK
	_refresh_details()
	reset_size()


## Everything carried that a shop will pay for, once each.
func _sellable() -> Array[ItemData]:
	var items: Array[ItemData] = []
	for i: int in GameState.inventory.size():
		var stack := GameState.inventory.get_slot(i)
		if stack != null and stack.item.sell_price > 0 and not items.has(stack.item):
			items.append(stack.item)
	return items


func _make_button(item: ItemData) -> Button:
	var button := Button.new()
	button.custom_minimum_size = CELL
	button.focus_mode = Control.FOCUS_NONE
	button.icon = item.icon
	button.icon_alignment = HORIZONTAL_ALIGNMENT_CENTER
	button.pressed.connect(_on_item_pressed.bind(item))
	button.mouse_entered.connect(func() -> void:
		_shown = item
		_refresh_details())
	if selling:
		var count := Label.new()
		count.text = str(GameState.inventory.count_of(item))
		count.mouse_filter = Control.MOUSE_FILTER_IGNORE
		count.set_anchors_and_offsets_preset(Control.PRESET_BOTTOM_RIGHT)
		count.grow_horizontal = Control.GROW_DIRECTION_BEGIN
		count.grow_vertical = Control.GROW_DIRECTION_BEGIN
		button.add_child(count)
	_grid.add_child(button)
	return button


func _on_item_pressed(item: ItemData) -> void:
	_shown = item
	var bulk := Input.is_action_pressed(&"split_stack")
	if selling:
		sell(item, GameState.inventory.count_of(item) if bulk else 1)
	else:
		buy(item, BULK if bulk else 1)


func _refresh_details() -> void:
	if not visible or shop == null:
		return
	if not selling:
		for id: StringName in _buttons:
			_buttons[id].modulate = Color.WHITE if GameState.money >= ItemDB.get_item(id).buy_price else CANNOT_AFFORD
	$Margin/VBox/Details.visible = _shown != null
	if _shown == null:
		return
	var held := GameState.inventory.count_of(_shown)
	_name_label.text = _shown.display_name
	_about_label.text = _shown.description
	if selling:
		_price_label.text = "$%d each   (all %d for $%d)" % [_shown.sell_price, held, _shown.sell_price * held]
		_price_label.modulate = Color.WHITE
	else:
		_price_label.text = "$%d   (you have %d)" % [_shown.buy_price, held]
		_price_label.modulate = Color.WHITE if GameState.money >= _shown.buy_price else SHORT
