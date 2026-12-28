extends Control
## The picture behind the title: mesas at sundown, drawn in flat bands so it
## matches the pixel art. The cabin and the animals in front of it are
## ordinary sprites in the title scene.

const HORIZON := 168
## Sky colours from the top down, with the height of each band.
const SKY: Array[Array] = [
	[44, Color("2b2740")], [32, Color("45324f")], [28, Color("6e3f58")],
	[24, Color("a0525a")], [22, Color("cf6f4f")], [18, Color("eb9a56")],
]
const SUN := Color("ffd58a")
const SUN_CENTRE := Vector2(150, 160)
const SUN_RADIUS := 17
const FAR := Color("6b3a4c")
const NEAR := Color("4a2b3c")
const GROUND := Color("7d5a50")
const GROUND_LINE := Color("94695a")
const SCRUB := Color("5f4340")
## Flat-topped hills: left edge, width at the top, height. The sides step
## out by a pixel or two on the way down.
const FAR_MESAS: Array[Vector3i] = [Vector3i(28, 60, 34), Vector3i(206, 44, 26), Vector3i(392, 70, 40)]
const NEAR_MESAS: Array[Vector3i] = [Vector3i(-30, 74, 22), Vector3i(250, 120, 16)]


func _draw() -> void:
	var y := 0
	for band: Array in SKY:
		draw_rect(Rect2(0, y, size.x, band[0]), band[1])
		y += band[0]
	var rng := RandomNumberGenerator.new()
	rng.seed = 4
	for star: int in 34:
		var at := Vector2(rng.randi_range(0, int(size.x)), rng.randi_range(2, 78))
		draw_rect(Rect2(at, Vector2.ONE), Color(1, 0.93, 0.85, rng.randf_range(0.25, 0.8)))
	# A disc of whole pixels, not a smooth circle.
	for row: int in range(-SUN_RADIUS, SUN_RADIUS + 1):
		var half := int(sqrt(SUN_RADIUS * SUN_RADIUS - row * row))
		draw_rect(Rect2(SUN_CENTRE.x - half, SUN_CENTRE.y + row, half * 2, 1), SUN)
	for mesa: Vector3i in FAR_MESAS:
		_draw_mesa(mesa, FAR)
	for mesa: Vector3i in NEAR_MESAS:
		_draw_mesa(mesa, NEAR)
	draw_rect(Rect2(0, HORIZON, size.x, size.y - HORIZON), GROUND)
	draw_rect(Rect2(0, HORIZON, size.x, 1), GROUND_LINE)
	for mark: int in 60:
		var at := Vector2(rng.randi_range(0, int(size.x)), rng.randi_range(HORIZON + 6, int(size.y)))
		draw_rect(Rect2(at, Vector2(rng.randi_range(2, 5), 1)), SCRUB)


func _draw_mesa(mesa: Vector3i, colour: Color) -> void:
	for row: int in mesa.z:
		# Sheer near the top, then rubble spreading at the foot.
		var spread := row / 6
		if row > mesa.z * 2 / 3:
			spread += row - mesa.z * 2 / 3
		draw_rect(Rect2(mesa.x - spread, HORIZON - mesa.z + row, mesa.y + spread * 2, 1), colour)
