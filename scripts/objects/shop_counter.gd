class_name ShopCounter
extends Interactable
## Where the player trades: using it opens the shop's screen (ShopPanel, or
## JobPanel for one that does jobs), and using it again closes it.

@export var shop: ShopData
@export var keeper: Townsperson


func interact(player: Player) -> void:
	super(player)
	if player.armed:
		keeper.say(keeper.data.armed_line)
		Audio.play(&"error")
	elif not shop.is_open(GameClock.minutes):
		keeper.say("I'm closed for the night. Come back in the morning.")
		Audio.play(&"error")
	else:
		EventBus.shop_requested.emit(shop, self)
