extends SceneTree
## Each case paints a fresh scene in memory before the simulation reads it.
const EAST := Vector2i(16, 13)
var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(condition: bool, message: String) -> void:
	if not condition:
		failed = true
		push_error(message)

func fresh_scene() -> Node:
	var scene: Node = load(ProjectSettings.get_setting("application/run/main_scene")).instantiate()
	scene.set("PlayerAppearance", 0)
	scene.set("NeighbourAppearance", 0)
	return scene

func paint_and_walk(layer: String, brush: int, code: String, blocked: bool) -> void:
	var scene := fresh_scene()
	var town := scene.get_node("Town")
	var tiles := town.get_node(layer) as TileMapLayer
	var before: Dictionary = town.snapshot()
	check(before.props[13][16] == "." and before.ground[13][16] == "G", "Fresh scene before edit")
	tiles.set_cell(EAST, 0, Vector2i(maxi(brush, 0), 0))
	if brush < 0: tiles.erase_cell(EAST)
	root.add_child(scene)
	for frame in 3: await process_frame
	var after: Dictionary = town.snapshot()
	var key := "ground" if layer == "Ground" else "props"
	var other := "props" if key == "ground" else "ground"
	check(after[key][13][16] == code and after[other] == before[other], "Only paint %s on %s" % [code, layer])
	var player := scene.get_node("Traveller") as Sprite2D
	check(player.position == Vector2(464, 440), "Player starts at the saved marker")
	Input.action_press("walk_right")
	for frame in 10: await process_frame
	Input.action_release("walk_right")
	await process_frame
	check(player.position == Vector2(504 if blocked else 528, 440), "Collision for %s: %s" % [code, player.position])
	if code == "W":
		var sea := town.get_node("Sea") as TileMapLayer
		check(sea.position == Vector2(-16, -16), "Half-cell render offset")
		for i in 4:
			var p := EAST + Vector2i(i % 2, i >> 1)
			check(sea.get_cell_atlas_coords(p) == Vector2i(8 >> i, 7), "Correct water quadrant at %s" % p)
	scene.queue_free()
	await process_frame

func aki_detour() -> void:
	var scene := fresh_scene()
	var town := scene.get_node("Town")
	# Move Aki's starting marker and block the middle of his normal fence opening.
	town.aki_shore = Vector2i(30, 21)
	town.get_node("Garden").set_cell(Vector2i(30, 19), 0, Vector2i(1, 0))
	root.add_child(scene)
	await process_frame
	var aki := scene.get_node("Aki") as Sprite2D
	check(aki.position == Vector2(976, 696), "Aki starts on the edited shore")
	var key: InputEventKey = InputMap.action_get_events("speed_8")[0].duplicate()
	key.pressed = true
	root.push_input(key)
	key.pressed = false
	root.push_input(key)
	var crossed := false
	var home := false
	for frame in 150:
		await process_frame
		var cell := Vector2i((aki.position - Vector2.DOWN * 8) / 32)
		if cell.y == 19:
			crossed = true
			check(cell.x != 30, "Aki must not walk through a painted fence")
		if cell.y < 11: home = true
	check(crossed and home, "Aki finds a new route through a gap and reaches home")
	scene.queue_free()
	await process_frame

func fence_connections() -> void:
	# Change only the neighbours, not the centre. This exercises the editor's
	# incremental refresh on painting, erasure and replacing a fence with a bush.
	var town: Node = load("res://world/town.tscn").instantiate()
	var garden := town.get_node("Garden") as TileMapLayer
	garden.clear()
	garden.set_cell(EAST, 0, Vector2i(1, 0))
	garden.set_cell(EAST + Vector2i.ONE, 0, Vector2i(1, 0)) # diagonal must not connect
	root.add_child(town)
	var sides := [Vector2i.LEFT, Vector2i.RIGHT, Vector2i.UP, Vector2i.DOWN]
	for step in 17:
		var mask := step % 16
		for i in 4:
			var p: Vector2i = EAST + sides[i]
			if mask & (1 << i): garden.set_cell(p, 0, Vector2i(1, 0))
			elif step == 16: garden.set_cell(p, 0, Vector2i(2, 0))
			else: garden.erase_cell(p)
		town._refresh()
		var sprite: Sprite2D = town._plants[EAST]
		var rect := Rect2((mask % 4) * 64, (3 + (mask >> 2)) * 80, 64, 80)
		check(sprite.region_rect == rect, "Fence must redraw for neighbour mask %d" % mask)
		check(Rect2(Vector2.ZERO, sprite.texture.get_size()).encloses(rect), "Fence art exists")
		await process_frame
	town.queue_free()
	await process_frame

func run() -> void:
	await fence_connections()
	await paint_and_walk("Ground", 3, "W", true)
	await paint_and_walk("Garden", 0, "T", true)
	await paint_and_walk("Garden", 1, "F", true)
	await paint_and_walk("Garden", 2, "B", false)
	await paint_and_walk("Garden", -1, ".", false)
	await aki_detour()
	var scene := fresh_scene()
	scene.get_node("Town/Ground").set_cell(Vector2i(14, 13), 0, Vector2i(3, 0))
	root.add_child(scene)
	await process_frame
	var error := scene.find_child("TownError", true, false) as Label
	check(error != null and error.is_visible_in_tree() and not error.text.is_empty(), "Explain blocked spawn")
	check(not scene.has_node("Traveller"), "No player created in invalid map")
	if not failed: print("Engawa town passed")
	quit(1 if failed else 0)
