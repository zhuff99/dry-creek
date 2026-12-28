class_name JobData
extends Resource
## Work the carpenter does on the ranch for money and materials. It is paid
## for in his shop and done overnight. Add one by making a resource of this
## kind in res://resources/jobs and listing it in his ShopData; whatever it
## changes asks GameState.works whether it is done (see RanchWell).

enum Kind {
	## Done once, for good.
	PROJECT,
	## Puts right all the damage there is. Priced by the point, and can be
	## ordered again whenever there is more.
	MENDING,
}

@export var id: StringName
@export var display_name: String
@export_multiline var description: String
@export var kind: Kind = Kind.PROJECT
## For MENDING, the price of one point of damage.
@export_range(0, 9999) var price: int = 0
## Item id -> how many the player brings.
@export var materials: Dictionary[StringName, int] = {}
## What the carpenter says when it is ordered.
@export var order_line: String = "I'll have it done by morning."
## Shown on the night screen once it is done.
@export var done_text: String
