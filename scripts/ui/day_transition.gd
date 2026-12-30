extends ColorRect
## Fade to black, roll the day over, save, show a short summary, fade back in.
## Pauses the game for the duration so nothing moves during the night.

const FADE_SECONDS := 0.6
const HOLD_SECONDS := 1.4

var _busy: bool = false
var _last_payout: int = 0
var _field_report := ""
## What the carpenter got done tonight, a line for each job.
var _jobs_done: Array[String] = []

@onready var _label: Label = $Label


func _ready() -> void:
	modulate.a = 0.0
	EventBus.sleep_requested.connect(_run)
	EventBus.shipment_paid.connect(_on_shipment_paid)
	GameState.farm.crop_report.connect(_on_crop_report)
	EventBus.player_passed_out.connect(_on_player_passed_out)
	EventBus.job_finished.connect(func(job: JobData) -> void: _jobs_done.append(job.done_text))


func _on_shipment_paid(total: int) -> void:
	_last_payout = total


func _on_crop_report(at_risk: int, lost: int) -> void:
	_field_report = ""
	if lost > 0:
		_field_report += "\n%d %s withered." % [lost, "plant" if lost == 1 else "plants"]
	if at_risk > 0:
		_field_report += "\nWater %d %s today to prevent withering." % [at_risk, "plant" if at_risk == 1 else "plants"]


func _on_player_passed_out(money_lost: int, cause: StringName) -> void:
	var headline := "You passed out."
	if cause == &"late":
		headline = "You stayed up too late and dropped where you stood."
	if money_lost > 0:
		headline += "\nGetting you home cost $%d." % money_lost
	_run(headline)


## `headline` is shown above the day when there is something to say about
## how the night came.
func _run(headline: String = "") -> void:
	if _busy:
		return
	_busy = true
	get_tree().paused = true
	_label.text = ""
	await _fade_to(1.0)

	GameClock.advance_day()
	_label.text = "Day %d" % GameClock.day
	if headline != "":
		_label.text = "%s\n%s" % [headline, _label.text]
	if _last_payout > 0:
		_label.text += "\nShipped goods sold for $%d" % _last_payout
	_label.text += _field_report
	for line: String in _jobs_done:
		_label.text += "\n" + line
	_jobs_done.clear()
	# The new day is in place and the screen is still black.
	_label.text += "\n\nSaved." if SaveGame.save_game() else "\n\nThe game could not be saved."
	await get_tree().create_timer(HOLD_SECONDS + (1.5 if _field_report != "" else 0.0)).timeout

	await _fade_to(0.0)
	get_tree().paused = false
	_busy = false


func _fade_to(alpha: float) -> void:
	var tween := create_tween()
	tween.tween_property(self, "modulate:a", alpha, FADE_SECONDS)
	await tween.finished
