extends SceneTree
## Exercise the same paint, scene snapshot and C# walker as F5 without saving
## a single cell to the artist's map. The bridge joins two grassy banks.
var failed := false

func check(ok: bool, message: String) -> void:
	if not ok:
		push_error(message)
		failed = true

func _initialize() -> void:
	run.call_deferred()

func walk(action: String, frames: int) -> void:
	Input.action_press(action)
	for i in frames: await process_frame
	Input.action_release(action)

func run() -> void:
	var scene: Node = load("res://scenes/movement_sandbox.tscn").instantiate()
	var town := scene.get_node("Town")
	var ground := town.get_node("Ground") as TileMapLayer
	var start := Vector2i(58, 6)
	town.player_start = start
	for x in range(57, 70):
		for y in range(2, 11):
			var tile := 0
			if x >= 60 and x <= 65:
				tile = 5 if y == 6 else 3
			ground.set_cell(Vector2i(x, y), 0, Vector2i(tile, 0))
	ground.set_cell(Vector2i(68, 3), 0, Vector2i(5, 0))
	var house: Node2D = load("res://world/presets/seaside_house.tscn").instantiate()
	house.position = Vector2(66, 8) * 32
	town.add_child(house)
	for x in range(66, 77):
		for y in range(6, 17):
			ground.set_cell(Vector2i(x, y), 0, Vector2i.ZERO)
	root.add_child(scene)
	for i in 3: await process_frame
	if not scene.has_node("Traveller"):
		push_error("Painted bridge failed to load into the playable town")
		quit(1)
		return
	var paving := town.get_node("Paving") as TileMapLayer
	check(scene.has_node("seaside_house"), "Two-room preset reaches the playable client")
	var walls := 0
	for sprite in scene.find_children("*", "Sprite2D", true, false):
		if sprite.texture and sprite.texture.resource_path.ends_with("/partition.png"):
			walls += 1
	check(walls == 5, "The runtime draws all five shoji segments")
	var middle := Vector2i(63, 6)
	var snapshot: Dictionary = town.snapshot()
	check(snapshot.ground[6].substr(60, 6) == "DDDDDD", "Bridge exports walkable deck")
	check(snapshot.ground[5].substr(60, 6) == "WWWWWW", "Water stays water")
	check(paving.get_cell_source_id(middle) == 3, "Waterfront deck uses the wooden crossing atlas")
	check(paving.get_cell_source_id(Vector2i(68, 3)) == 0, "Inland decking keeps its original boards")
	var sea := town.get_node("Sea") as TileMapLayer
	check(sea.get_cell_atlas_coords(middle).x == 3 and sea.get_cell_atlas_coords(middle).y < 5,
		"Unbroken water under midspan, not a foam outline around the planks")
	var player := scene.get_node("Traveller") as Sprite2D
	var origin := player.position
	Input.action_press("walk_right")
	for i in 25: await process_frame
	Input.action_release("walk_right")
	check(absf(player.position.x - origin.x - 160) < 9, "Walk onto the middle of the bridge")
	Input.action_press("walk_up")
	for i in 10: await process_frame
	Input.action_release("walk_up")
	check(absf(player.position.y - origin.y) <= 9, "The walker cannot step off into the sea")
	Input.action_press("walk_right")
	for i in 25: await process_frame
	Input.action_release("walk_right")
	check(player.position.x > 66 * 32, "Reach the far bank")
	# Approach from the east and enter the kitchen from the south.
	await walk("walk_right", 40)
	await walk("walk_down", 50)
	await walk("walk_left", 30)
	await walk("walk_up", 10)
	await walk("walk_right", 10)
	check(not scene.get_node("seaside_house").visible and player.position.x < 71 * 32,
		"Enter the cutaway and stop against the partition")
	await walk("walk_up", 10)
	await walk("walk_right", 10)
	check(player.position.x > 72 * 32, "Pass through the one-cell gap into the bedroom")
	# Repaint on a fixed-size canvas. The display must match a fresh build,
	# even where a neighbouring cell, not the edited one, changed appearance.
	ground.set_cell(middle, 0, Vector2i(3, 0))
	town._refresh()
	check(paving.get_cell_source_id(middle) == -1, "Removing a plank removes its artwork")
	var end := middle + Vector2i.LEFT
	var tip := paving.get_cell_atlas_coords(end)
	town._last_map_size = Vector2i.ZERO
	town._refresh()
	check(paving.get_cell_atlas_coords(end) == tip, "Pier tip matches a full rebuild")
	# Rotate the same L in place, then add a third arm. A junction must
	# clear both the old kerb and its dashed centre-line overlay.
	var centre := Vector2i(63, 6)
	var markings := town.get_node("Markings") as TileMapLayer
	var axes := [Vector2i.RIGHT, Vector2i.DOWN, Vector2i.LEFT, Vector2i.UP]
	for i in 4:
		var a: Vector2i = axes[i]
		var b: Vector2i = axes[(i + 1) % 4]
		for x in range(-4, 5):
			for y in range(-4, 5):
				var asphalt := (x >= -1 and absi(y) <= 1) or (y >= -1 and absi(x) <= 1)
				ground.set_cell(centre + x * a + y * b, 0, Vector2i(4 if asphalt else 0, 0))
		town._refresh()
		check(paving.get_cell_source_id(centre - a - b) == 2, "Rounded outside kerb %d" % i)
		check(markings.get_cell_source_id(centre) == 2, "Curved dashes %d" % i)
		for x in range(2, 5):
			for y in range(-1, 2):
				ground.set_cell(centre - x * a + y * b, 0, Vector2i(4, 0))
		town._refresh()
		check(paving.get_cell_source_id(centre - a - b) == 0 and markings.get_cell_source_id(centre) != 2,
			"Repainting a junction clears the entire bend %d" % i)
	if not failed: print("Engawa crossing passed")
	quit(1 if failed else 0)
