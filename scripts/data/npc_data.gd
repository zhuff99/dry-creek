class_name NPCData
extends Resource
## Who a townsperson is: their name, their look and what they have to say.

@export var id: StringName
@export var display_name: String
## Walk sheet: a column per direction (down, up, left, right), a row per frame.
@export var sheet: Texture2D
## Said one after another, a line each time the player talks to them.
@export var lines: Array[String] = []
## Said instead while the player has a gun in hand.
@export var armed_line: String = "Put that iron away before we talk."
@export var walk_speed: float = 26.0
## Hours of the day they are out and about. Outside them they are at home.
## (GameClock counts past midnight: 26 is 2 AM, when the day ends.)
@export_range(0, 26) var out_from: int = 6
@export_range(0, 26) var out_until: int = 20
