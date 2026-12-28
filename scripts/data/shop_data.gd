class_name ShopData
extends Resource
## A shop: what it stocks and when it is open. Prices are on the items
## themselves (ItemData.buy_price and sell_price).

@export var id: StringName
@export var display_name: String
## What it sells, in the order shown. An item needs a buy_price to be sold.
@export var stock: Array[ItemData] = []
## Work it takes on instead of selling goods over the counter. A shop with
## any of these opens the job screen (JobPanel) rather than the shop screen.
@export var jobs: Array[JobData] = []
## Whether it also buys what the player has to sell.
@export var buys_goods: bool = true
## Hours of the day, 24-hour clock.
@export_range(0, 24) var opens: int = 6
@export_range(0, 24) var closes: int = 20


## `minutes` as GameClock counts them: past 24:00 in the small hours.
func is_open(minutes: float) -> bool:
	return minutes >= opens * 60 and minutes < closes * 60


## "6 AM to 8 PM".
func hours_text() -> String:
	return "%s to %s" % [_hour_text(opens), _hour_text(closes)]


func _hour_text(hour: int) -> String:
	var twelve := hour % 12
	return "%d %s" % [12 if twelve == 0 else twelve, "AM" if hour % 24 < 12 else "PM"]
