extends SceneTree
## Original pixel sprites. Rebuild with godot --headless -s tools/field_art.gd
## and then godot --headless --import. Each plant is anchored at its roots.

const OUT := "res://assets/derived/field/"
const INK := {
	"#": "34202a", "s": "254439", "g": "468644", "l": "8fbc3c", "h": "d2df65",
	"b": "80432d", "r": "b75536", "p": "f7935d", "o": "dc802a", "y": "ffc643",
	"w": "fff1ad", "v": "814458", "m": "df7582", "f": "ffd2bc", "a": "553534",
	"d": "261b23", "t": "c0894d", "u": "825036", "x": "26152477",
	"+": "ffffff", "-": "ffffff18",
}

const CORN := [
	[
		"...#b#",
		".##wyb#",
		"#oyb#b#",
		"x#b##xx",
	],
	[
		".......##",
		".....##lh#",
		".###.#lg##",
		"#hlg#gs#",
		".#sglg#",
		"..##gs#",
		"...#lg#",
		".xx####xx",
	],
	[
		"........##",
		".......#hl#",
		"..###.#ll#",
		".#hlg#lg#",
		".##glgsg#.##",
		"...#sglg##lh#",
		"....#glglgg##",
		".###.#lggs#",
		"#hlg##lg##",
		".##glglg#",
		"...#sglg#",
		"..xx####xx",
	],
	[
		".......#",
		".....#byb#",
		"......#o#",
		"...##.#l#.##",
		"..#hl#lg##lh#",
		"...#lgllgg##",
		"....#glgs#",
		".###.#lg#..##",
		"#hlg##lg###lh#",
		"#g#lg#lg#lll##",
		"...#glglgg##",
		"....#slgs#",
		"..##.#lg#",
		".#hl##lg#.###",
		"..#llglg##lg#",
		"...#sgllglg#",
		"....##lgss#",
		"...xx####xxx",
	],
	[
		".......b",
		".....byyb.b",
		"......bobob",
		"...#...byb",
		"..#hl#.#l#..#",
		"...#lg#lg##hl#",
		"....#glgslgg#",
		".##..#lg###..##",
		"#hlg##lg#..##hl#",
		"#g##g#lg###llg#",
		"...#lgllglgg##",
		"..#b##lg#s##",
		".#wyb#lg#.###",
		".#yyo#lg##wy#",
		".#oyyglg#oyo#",
		"..#oyhlgglyo#",
		".##glglglgg#",
		"#hl#gglgss##",
		".#glg#lg##hl#",
		"..#glglglgg#",
		"...##slgs##",
		".....#lg#",
		"...xxx###xxx",
	],
]

const BEANS := [
	[
		"...###",
		".##fpb#",
		"#frb#b#",
		"x#b##xx",
	],
	[
		".###..###",
		"#hlg##hlg#",
		"#lgg#llgs#",
		".#ssgg###",
		"...#lg#",
		"...#gs#",
		".xx####xxx",
	],
	[
		".....###",
		".####hlg#",
		"#hlgglls####",
		"#llsggs#hlgg#",
		".##gsl#glggs#",
		"..#hlgggs###",
		".#llgs#glg#",
		"..###gl#sg#",
		".....#gs##",
		"...xx###xxx",
	],
	[
		"......###",
		"....##hlg###",
		"..##gglls#fm#",
		".#hlggss#mfv#",
		".#lls#hlg###",
		"..##glggs#hl##",
		".#fm#ssggllgsg#",
		"#mfv#gl#sgg###",
		".###hlgs#hlg#",
		"..#llgs#glgs#",
		"...###gs####",
		"....xx###xxx",
	],
	[
		"......###",
		"....##hlg###",
		"..##gglls#fm#",
		".#hlggss#mfv#",
		".#lls#hlg#####",
		"..##glggs#hlgg#",
		".#pp#ss#glggss#",
		"#lrp#hlg###rp#",
		"#grp#llg#glrp#",
		".#br#gs#pp#pr#",
		".#br#lg#pr#rb#",
		"..##gls#rr###",
		"...###gs#b#",
		"....xx#####xx",
	],
]


func _init() -> void:
	DirAccess.make_dir_recursive_absolute(OUT)
	_strip("corn", CORN)
	_strip("beans", BEANS)
	_save("target", [
		"+++++......+++++",
		"+####------####+",
		"+#------------#+",
		"+#------------#+",
		"+#------------#+",
		".--------------.",
		".--------------.",
		".--------------.",
		".--------------.",
		".--------------.",
		".--------------.",
		"+#------------#+",
		"+#------------#+",
		"+#------------#+",
		"+####------####+",
		"+++++......+++++",
	])
	_icon("ear", [
		".........###",
		"........#wyob#",
		".......#wyoyo#",
		".....##ywyoyb#",
		"....#g#yyoyo#",
		"....#lgyoyyb#",
		"...#hlgyyo###",
		"...#glgy##hl#",
		"..#sglg#llg#",
		"..#ggllggs#",
		"...#glgs##",
		"..#bs###",
		"..##",
	])
	_icon("pintos", [
		"....###",
		"...#fpp#..###",
		"..#fprrb##fpb#",
		"..#prbb#.#prr#",
		"...####.#prrb#",
		".......#frbb#",
		"..#####.####",
		".#ffprb#",
		".#prrrb#",
		"..#####",
	])
	_icon("corn_seed", [
		"..##########",
		"..#wyyyyyyt#",
		".#bbbbbbbbbb#",
		".#wwwwwwwwyt#",
		".#www##wwwyt#",
		".#ww#yybwwyt#",
		".#w#goyo#wyt#",
		".#w#lgyg#wyt#",
		".#ww#lg#wwyt#",
		".#www##wwwyt#",
		".#yyyyyyyytb#",
		".#bbbbbbbbbb#",
		"..##########",
	])
	_icon("bean_seed", [
		"..##########",
		"..#wppppppt#",
		".#bbbbbbbbbb#",
		".#wwwwwwwwft#",
		".#wwww###wft#",
		".#www#fpr#ft#",
		".#ww#prrb#ft#",
		".#w#prbb#wft#",
		".#w#rb##wwft#",
		".#ww##wwwwft#",
		".#pppppppptb#",
		".#bbbbbbbbbb#",
		"..##########",
	])
	_save("plaque", [
		"..#########..",
		".#tyttttttt#.",
		"#tuuaaaaaaut#",
		"#yuadddddaat#",
		"#tadddddddat#",
		"#tadddddddat#",
		"#tadddddddat#",
		"#tadddddddat#",
		"#tadddddddat#",
		"#uaaaaaaaaau#",
		"#buutuuuuutb#",
		".#bbbbbbbbb#.",
		"..#########..",
	])
	_save("sun", [
		".....y.....",
		".y.......y.",
		"....yyy....",
		"...ywwwy...",
		"..ywwyyyo..",
		"y.ywyyyyo.y",
		"..oyyyyyo..",
		"...oyyyo...",
		"....ooo....",
		".o.......o.",
		".....o.....",
	])
	_save("moon", [
		"....www....",
		"..wwwy...w.",
		"..wwy......",
		".wwwy......",
		".wwwy...w..",
		".wwwwy.....",
		".ywwwwyy.y.",
		"..ywwwwwwy.",
		"...yywwwy..",
		".....yyy...",
		"...........",
	])
	_save("coin", [
		"...ooooo...",
		"..owwwyyo..",
		".owyyoyyyo.",
		".owyowoyyo.",
		".owyowoyyo.",
		".oyyowoyoo.",
		".oyyyoyyob.",
		"..oooooob..",
		"...bbbbb...",
	])
	_save("vitals", [
		".pm.mm.",
		"mfmmmmm",
		"rmmmmmr",
		".rmmmr.",
		"..rmr..",
		"...r...",
		".......",
		"...wyy.",
		"..wyy..",
		".wyyyy.",
		"...yo..",
		"..yo...",
		".o.....",
	])
	quit()


func _strip(file: String, stages: Array) -> void:
	var image := Image.create_empty(stages.size() * 16, 24, false, Image.FORMAT_RGBA8)
	for i: int in stages.size():
		var rows: Array = stages[i]
		_stamp(image, rows, i * 16 + (16 - _width(rows)) / 2, 23 - rows.size())
	_write(image, file)


func _icon(file: String, rows: Array) -> void:
	var image := Image.create_empty(16, 16, false, Image.FORMAT_RGBA8)
	_stamp(image, rows, (16 - _width(rows)) / 2, (16 - rows.size()) / 2)
	_write(image, file)


func _save(file: String, rows: Array) -> void:
	var image := Image.create_empty(_width(rows), rows.size(), false, Image.FORMAT_RGBA8)
	_stamp(image, rows, 0, 0)
	_write(image, file)


func _width(rows: Array) -> int:
	var width := 0
	for row: String in rows:
		width = maxi(width, row.length())
	return width


func _stamp(image: Image, rows: Array, left: int, top: int) -> void:
	for y: int in rows.size():
		var row: String = rows[y]
		for x: int in row.length():
			if row[x] != ".":
				image.set_pixel(left + x, top + y, Color(INK[row[x]]))


func _write(image: Image, file: String) -> void:
	var error := image.save_png(OUT + file + ".png")
	if error != OK:
		push_error("Could not write %s (%d)" % [file, error])
		quit(1)
