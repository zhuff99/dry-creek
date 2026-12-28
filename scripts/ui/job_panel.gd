class_name JobPanel
extends SidePanel
## Hiring the carpenter: his jobs as a list, and below it what the one picked
## out involves, what it costs, and a button to have it done. Picking a job
## spends nothing; only the button does.
##
## Opened by EventBus.shop_requested for a shop that has jobs. Walking away
## from the counter closes it.

const SHORT := Color(1.0, 0.45, 0.4)

var shop: ShopData

var _chosen: JobData
var _buttons: Dictionary[StringName, Button] = {}

@onready var _title: Label = $Margin/VBox/Title
@onready var _list: VBoxContainer = $Margin/VBox/Jobs
@onready var _about_label: Label = $Margin/VBox/About
@onready var _price_label: Label = $Margin/VBox/Price
@onready var _materials: VBoxContainer = $Margin/VBox/Materials
@onready var _status_label: Label = $Margin/VBox/Status
@onready var _order_button: Button = $Margin/VBox/Order


func _ready() -> void:
	super()
	_order_button.pressed.connect(_on_order_pressed)
	EventBus.shop_requested.connect(_on_shop_requested)
	EventBus.money_changed.connect(func(_amount: int) -> void: _refresh())
	GameState.inventory.changed.connect(_refresh)


func _process(delta: float) -> void:
	super(delta)
	if visible and not _at_counter():
		close()


## The button for the job with this id, or null.
func job_button(id: StringName) -> Button:
	return _buttons.get(id)


func choose(job: JobData) -> void:
	if _chosen != job:
		Audio.play(&"select")
	_chosen = job
	_refresh()


func _on_shop_requested(p_shop: ShopData, counter: Node2D) -> void:
	if p_shop.jobs.is_empty():
		return
	if visible:
		close()
		return
	shop = p_shop
	_counter = counter
	_title.text = shop.display_name
	_chosen = shop.jobs[0]
	open()


func _on_opened() -> void:
	for button: Button in _buttons.values():
		_list.remove_child(button)
		button.queue_free()
	_buttons.clear()
	for job: JobData in shop.jobs:
		var button := Button.new()
		button.focus_mode = Control.FOCUS_NONE
		button.toggle_mode = true
		button.text = job.display_name
		button.alignment = HORIZONTAL_ALIGNMENT_LEFT
		button.pressed.connect(choose.bind(job))
		_list.add_child(button)
		_buttons[job.id] = button
	_refresh()


func _on_order_pressed() -> void:
	if GameState.works.order(_chosen):
		Audio.play(&"coins")
	else:
		Audio.play(&"error")
	_refresh()


func _refresh() -> void:
	if not visible or _chosen == null:
		return
	for id: StringName in _buttons:
		_buttons[id].set_pressed_no_signal(id == _chosen.id)
	var works := GameState.works
	# Nothing left to pay on a job that is ordered or done.
	var open_to_order := not works.is_done(_chosen.id) and not works.is_ordered(_chosen)
	var problem := works.problem_with(_chosen)
	_about_label.text = _chosen.description
	var price := works.price_of(_chosen)
	_price_label.visible = open_to_order and price > 0
	_price_label.text = "$%d" % price
	_price_label.modulate = Color.WHITE if GameState.money >= price else SHORT
	_show_materials(open_to_order)
	_status_label.visible = problem != ""
	_status_label.text = '"%s"' % _chosen.order_line if works.is_ordered(_chosen) else problem
	_order_button.visible = open_to_order
	_order_button.disabled = problem != ""
	reset_size()


## One line for each thing to bring, red while there is not enough of it.
func _show_materials(wanted: bool) -> void:
	for line: Node in _materials.get_children():
		_materials.remove_child(line)
		line.queue_free()
	if not wanted:
		return
	for id: StringName in _chosen.materials:
		var item := ItemDB.get_item(id)
		var held := GameState.inventory.count_of(item)
		var line := Label.new()
		line.text = "%d %s   (you have %d)" % [_chosen.materials[id], item.display_name.to_lower(), held]
		line.modulate = Color.WHITE if held >= _chosen.materials[id] else SHORT
		_materials.add_child(line)
