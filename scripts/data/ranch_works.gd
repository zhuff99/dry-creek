class_name RanchWorks
extends RefCounted
## The carpenter's jobs on the ranch: which are ordered, which are done, and
## the rules for ordering one. Kept by GameState, so the work gets done
## whichever area is showing.

## Ordered today, to be done tonight. A save is always made in the morning,
## with nothing waiting, so this is not saved.
var ordered: Array[JobData] = []
## Ids of the projects that are finished. Used as a set.
var done: Dictionary[StringName, bool] = {}


func is_done(id: StringName) -> bool:
	return done.has(id)


func is_ordered(job: JobData) -> bool:
	return ordered.has(job)


## What `job` costs right now.
func price_of(job: JobData) -> int:
	if job.kind == JobData.Kind.MENDING:
		return job.price * damage()
	return job.price


## Points of damage on the ranch: the cabin's wall and everything built.
func damage() -> int:
	var total := GameState.cabin_damage
	for cell: Vector2i in GameState.farm.built_damage:
		total += GameState.farm.built_damage[cell]
	return total


## Why `job` cannot be ordered, in words for the player. Empty if it can.
func problem_with(job: JobData) -> String:
	if is_done(job.id):
		return "Done."
	if is_ordered(job):
		return "Ordered. It will be done by morning."
	if job.kind == JobData.Kind.MENDING and damage() == 0:
		return "Nothing on the ranch needs mending."
	for id: StringName in job.materials:
		var item := ItemDB.get_item(id)
		if GameState.inventory.count_of(item) < job.materials[id]:
			return "You need more %s." % item.display_name.to_lower()
	if GameState.money < price_of(job):
		return "You can't afford that."
	return ""


## Pays for `job` and puts it down for tonight. False, with nothing taken,
## if it cannot be ordered.
func order(job: JobData) -> bool:
	if problem_with(job) != "":
		return false
	GameState.add_money(-price_of(job))
	# On the list before the materials go, so that anything redrawn as the
	# bag changes already sees it as ordered.
	ordered.append(job)
	for id: StringName in job.materials:
		GameState.inventory.remove_item(ItemDB.get_item(id), job.materials[id])
	return true


## The night's work. Mending covers whatever is broken by morning, not only
## what was broken when it was ordered.
func work_overnight() -> void:
	var tonight := ordered.duplicate()
	ordered.clear()
	for job: JobData in tonight:
		if job.kind == JobData.Kind.MENDING:
			GameState.mend_cabin(GameState.cabin_damage)
			for cell: Vector2i in GameState.farm.built_damage.keys():
				GameState.farm.repair_built(cell, GameState.farm.built_damage[cell])
		else:
			done[job.id] = true
		EventBus.job_finished.emit(job)


func clear() -> void:
	ordered.clear()
	done.clear()


func to_save() -> Array:
	return done.keys().map(func(id: StringName) -> String: return String(id))


func from_save(data: Array) -> void:
	clear()
	for id: String in data:
		done[StringName(id)] = true
