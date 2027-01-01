extends SceneTree
## Town canvas auto-bounds: negative paint, void extensions, Garden-only
## expansion, the 512-tile span limit, normalized export and runtime artwork.

var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(condition: bool, message: String) -> void:
	if not condition:
		failed = true
		push_error(message)

func original_snapshot() -> Dictionary:
	var town: Node = load("res://world/town.tscn").instantiate()
	var data: Dictionary = town.snapshot()
	town.free()
	return data

func layers_empty(town: Node) -> bool:
	for layer in town._tiles:
		if not layer.get_used_cells().is_empty():
			return false
	return true

func empty_at(town: Node, p: Vector2i) -> bool:
	for layer in town._tiles:
		if layer.get_cell_source_id(p) != -1:
			return false
	return true

func original_layout_unchanged() -> void:
	var town: Node = load("res://world/town.tscn").instantiate()
	root.add_child(town)
	check(town.paint_warnings().is_empty(), "Original map validates")
	var snap: Dictionary = town.snapshot()
	check(snap.ground.size() == 28 and (snap.ground[0] as String).length() == 57, "Original bounds stay 57 x 28")
	check(snap.spawn == {"x": 14, "y": 13} and snap.beach == {"x": 30, "y": 22}, "Original markers unchanged")
	check(snap.cottages[0].origin == {"x": 10, "y": 4} and snap.cottages[1].origin == {"x": 26, "y": 4}, "Original cottages unchanged")
	check(snap.cottages.size() == 3 and snap.cottages[2].origin == {"x": 46, "y": 2}, "Third cottage unchanged")
	check((snap.ground[0] as String).substr(44) == "............." and (snap.props[0] as String).substr(44) == ".............", "Row 0 stays void east of the original map")
	for y in range(1, 12):
		check((snap.ground[y] as String).substr(44) == "GGGGGGGGGGGGG" and (snap.props[y] as String).substr(44) == ".............", "Painted grass row %d reaches the third cottage" % y)
	for y in range(12, 28):
		check((snap.ground[y] as String).substr(44) == "............." and (snap.props[y] as String).substr(44) == ".............", "Sparse void row %d stays void east of the original map" % y)
	check((town.get_node("Sand") as TileMapLayer).position == Vector2(-16, -16), "Original sand keeps its half-cell offset")
	check((town.get_node("Sea") as TileMapLayer).position == Vector2(-16, -16), "Original sea keeps its half-cell offset")
	check((town.get_node("Paving") as TileMapLayer).position == Vector2.ZERO, "Original paving stays aligned")
	check((town._tiles[6] as TileMapLayer).position == Vector2(-16, -16), "Sand patch shares the half-cell grid")
	check(not town.get_node("Ground").visible and not town.get_node("Garden").visible, "Brush layers hide in the game")
	town.queue_free()
	await process_frame

func negative_and_garden_extension() -> void:
	var before_edit := original_snapshot()
	var town: Node = load("res://world/town.tscn").instantiate()
	var ground := town.get_node("Ground") as TileMapLayer
	var garden := town.get_node("Garden") as TileMapLayer
	ground.set_cell(Vector2i(-2, 5), 0, Vector2i(3, 0)) # water, two cells west
	garden.set_cell(Vector2i(59, 3), 0, Vector2i(0, 0)) # tree, three cells east of the 57-wide canvas, Garden only
	town.player_start = Vector2i(-1, 2)
	town.aki_shore = Vector2i(58, 20)
	root.add_child(town)
	var snap: Dictionary = town.snapshot()
	check(snap.ground.size() == 28 and (snap.ground[0] as String).length() == 62, "Auto bounds cover -2..59 (62 columns)")
	check(snap.props.size() == 28 and (snap.props[0] as String).length() == 62, "Props cover the same bounds")
	check(snap.spawn == {"x": 1, "y": 2}, "Spawn normalizes by the canvas origin")
	check(snap.beach == {"x": 60, "y": 20}, "Beach normalizes by the canvas origin")
	check(snap.cottages[0].origin == {"x": 12, "y": 4}, "Blue cottage normalizes")
	check(snap.cottages[1].origin == {"x": 28, "y": 4}, "Red cottage normalizes")
	check(snap.cottages[2].origin == {"x": 48, "y": 2}, "Third cottage normalizes")
	check(snap.ground[5][0] == "W", "Painted water moves to normalized (0, 5)")
	check(snap.ground[3][61] == "G" and snap.props[3][61] == "T", "Garden-only extension gets grass and its tree")
	check(snap.ground[12][46] == "." and snap.props[12][46] == ".", "Unpainted void gap exports as void")
	for y in 28:
		check((snap.ground[y] as String).substr(2, 57) == before_edit.ground[y], "Normalized ground row %d keeps the 57-column baseline" % y)
		check((snap.props[y] as String).substr(2, 57) == before_edit.props[y], "Normalized props row %d keep the 57-column baseline" % y)
	var warnings: PackedStringArray = town.paint_warnings()
	check(warnings.is_empty(), "Negative and Garden-only extension validate")
	var after: Dictionary = town.snapshot()
	check(after.ground == snap.ground and after.props == snap.props, "Snapshot is the same before and after runtime validation")
	check(not ground.visible and not garden.visible, "Brush layers are hidden once validated")
	check((town.get_node("Sand") as TileMapLayer).position == Vector2(48, -16), "Sand shifts by two cells east")
	check((town.get_node("Meadow") as TileMapLayer).position == Vector2(48, -16), "Meadow shifts with Sand")
	check((town.get_node("Paving") as TileMapLayer).position == Vector2(64, 0), "Paving shifts by the normalized origin")
	check((town._tiles[6] as TileMapLayer).position == Vector2(48, -16), "Sand patch shifts with the transition layers")
	var sea := town.get_node("Sea") as TileMapLayer
	check(sea.get_cell_atlas_coords(Vector2i(-2, 5)) == Vector2i(8, 7), "Painted water at (-2, 5) draws its masked quadrant")
	check(sea.get_cell_source_id(Vector2i(-4, 5)) == -1, "Nothing is drawn outside the auto bounds")
	var meadow := town.get_node("Meadow") as TileMapLayer
	var grass := meadow.get_cell_atlas_coords(Vector2i(57, 10))
	check(grass == Vector2i(5, 5), "Only the painted side of the edge is grass")
	check(town._plants.has(Vector2i(59, 3)), "Garden-only tree exists in the extension")
	var tree: Sprite2D = town._plants[Vector2i(59, 3)]
	check(tree.position == Vector2(1904, -32), "Plant sprite follows the normalized shift: %s" % tree.position)
	check(tree.z_index == 14, "Plant depth follows the normalized row: %d" % tree.z_index)
	# A later in-bounds stroke uses the same shifted coordinates incrementally.
	garden.set_cell(Vector2i(58, 8), 0, Vector2i(2, 0))
	town._refresh()
	check(town._plants.has(Vector2i(58, 8)), "New extension bush appears after refresh")
	var bush: Sprite2D = town._plants[Vector2i(58, 8)]
	check(bush.position == Vector2(1872, 128), "Incremental plant also follows the shift: %s" % bush.position)
	check(bush.z_index == 34, "Incremental plant depth is normalized: %d" % bush.z_index)
	town.queue_free()
	await process_frame

func void_until_painted() -> void:
	var town: Node = load("res://world/town.tscn").instantiate()
	var ground := town.get_node("Ground") as TileMapLayer
	var garden := town.get_node("Garden") as TileMapLayer
	ground.set_cell(Vector2i(59, 5), 0, Vector2i(3, 0)) # water
	ground.set_cell(Vector2i(59, 6), 0, Vector2i(2, 0)) # sand
	garden.set_cell(Vector2i(59, 8), 0, Vector2i(2, 0)) # hydrangea without Ground paint
	root.add_child(town)
	# Before the game validates, the canvas is still in editor-style preview.
	for p in [Vector2i(58, 10), Vector2i(58, 11)]:
		check(empty_at(town, p), "All-void dual-grid cell %s stays empty" % p)
	var sand_layer := town.get_node("Sand") as TileMapLayer
	var sea := town.get_node("Sea") as TileMapLayer
	var meadow := town.get_node("Meadow") as TileMapLayer
	var patch := town._tiles[6] as TileMapLayer
	check(meadow.get_cell_atlas_coords(Vector2i(44, 13)) == Vector2i(5, 5), "Void cell (44, 13) only gets its Map Size quadrants")
	check(meadow.get_cell_atlas_coords(Vector2i(44, 14)) == Vector2i(5, 5), "Second void row keeps its right quadrants clear")
	check(sand_layer.get_cell_source_id(Vector2i(44, 13)) == -1, "No opaque base tile bleeds into void")
	check(sea.get_cell_atlas_coords(Vector2i(59, 5)) == Vector2i(8, 7), "Painted water starts at its cell only")
	check(meadow.get_cell_atlas_coords(Vector2i(59, 5)) != Vector2i(8, 5), "Water does not also paint grass")
	check(patch.get_cell_source_id(Vector2i(59, 6)) == 1, "Painted sand uses a masked sand patch")
	check(patch.get_cell_atlas_coords(Vector2i(59, 6)) == Vector2i(8, posmod(hash(Vector2i(59, 6)), 5)), "Sand patch carries only the painted quadrant")
	check(meadow.get_cell_atlas_coords(Vector2i(59, 8)) == Vector2i(8, 5), "Garden-only cell gets its grass quadrant")
	check(patch.get_cell_source_id(Vector2i(59, 8)) == -1, "Garden-only cell adds no sand")
	# Painting a Garden square into a void gap inside the bounds grows grass under it.
	garden.set_cell(Vector2i(44, 13), 0, Vector2i(2, 0))
	town._refresh()
	check(town._plants.has(Vector2i(44, 13)), "Garden brush appears in the void gap")
	check(meadow.get_cell_atlas_coords(Vector2i(44, 13)) == Vector2i(13, 5), "Garden-only corner joins adjacent Map Size grass")
	check(meadow.get_cell_atlas_coords(Vector2i(45, 13)) == Vector2i(4, 5), "Garden-only cell draws its own grass quadrant")
	check(meadow.get_cell_atlas_coords(Vector2i(44, 14)) == Vector2i(7, 5), "Garden-only cell draws its lower grass edge")
	check(meadow.get_cell_atlas_coords(Vector2i(45, 14)) == Vector2i(1, 5), "Garden-only cell draws its last grass quadrant")
	garden.erase_cell(Vector2i(44, 13))
	town._refresh()
	check(not town._plants.has(Vector2i(44, 13)), "Erasing the brush removes its plant")
	check(empty_at(town, Vector2i(45, 13)) and empty_at(town, Vector2i(45, 14)), "Erasing the brush returns the void to empty canvas")
	check(meadow.get_cell_atlas_coords(Vector2i(44, 13)) == Vector2i(5, 5), "Map Size quadrants remain after erasing the brush")
	check(town.paint_warnings().is_empty(), "Void gaps are allowed inside the auto bounds")
	var snap: Dictionary = town.snapshot()
	check(snap.ground[10][59] == "." and snap.props[10][59] == ".", "Void gap exports as empty canvas")
	check(empty_at(town, Vector2i(58, 10)), "Void is still empty at runtime")
	check(sea.get_cell_atlas_coords(Vector2i(59, 6)) == Vector2i(2, 7), "Water sits above the sand cell")
	check(patch.get_cell_source_id(Vector2i(59, 6)) == 1, "Sand edge still masked after validation")
	town.queue_free()
	await process_frame

func garden_extension_fences() -> void:
	var town: Node = load("res://world/town.tscn").instantiate()
	var garden := town.get_node("Garden") as TileMapLayer
	garden.set_cell(Vector2i(-3, 10), 0, Vector2i(1, 0))
	garden.set_cell(Vector2i(-2, 10), 0, Vector2i(1, 0))
	garden.set_cell(Vector2i(-2, 11), 0, Vector2i(1, 0))
	root.add_child(town)
	check(town.paint_warnings().is_empty(), "Fence-only extension validates")
	var snap: Dictionary = town.snapshot()
	check(snap.ground.size() == 28 and (snap.ground[0] as String).length() == 60, "Fence extension widens the map to 60 columns")
	check(snap.props[10][0] == "F" and snap.props[10][1] == "F" and snap.props[11][1] == "F", "Fences normalize with the canvas")
	check(snap.ground[10][0] == "G" and snap.ground[11][1] == "G", "Garden-only fences stand on exported grass")
	var first: Sprite2D = town._plants[Vector2i(-3, 10)]
	check(first.region_rect == Rect2(128, 240, 64, 80), "Extension fence connects to its right neighbour")
	check(first.position == Vector2(-48, 192), "Extension fence sprite follows the normalized shift: %s" % first.position)
	check(first.z_index == 42, "Extension fence depth is normalized: %d" % first.z_index)
	var corner: Sprite2D = town._plants[Vector2i(-2, 10)]
	check(corner.region_rect == Rect2(64, 400, 64, 80), "Extension corner fence connects left and down")
	var foot: Sprite2D = town._plants[Vector2i(-2, 11)]
	check(foot.region_rect == Rect2(0, 320, 64, 80), "Extension end fence caps upward")
	town.queue_free()
	await process_frame

func span_limits() -> void:
	var town: Node = load("res://world/town.tscn").instantiate()
	var ground := town.get_node("Ground") as TileMapLayer
	ground.set_cell(Vector2i(100000, 0), 0, Vector2i(2, 0))
	root.add_child(town)
	var warnings: PackedStringArray = town.paint_warnings()
	check(warnings.size() == 1 and warnings[0].contains("512") and warnings[0].contains("spans"), "Far east paint reports the 512-tile limit")
	check(layers_empty(town), "Too-wide paint renders nothing instead of looping")
	var missing: Dictionary = town.snapshot()
	check(missing.ground.is_empty() and missing.props.is_empty(), "Snapshot is safe and empty while invalid")
	ground.erase_cell(Vector2i(100000, 0))
	ground.set_cell(Vector2i(-100000, 0), 0, Vector2i(2, 0))
	town._refresh()
	warnings = town.paint_warnings()
	check(warnings.size() == 1 and warnings[0].contains("512"), "Far negative paint reports the same limit safely")
	ground.erase_cell(Vector2i(-100000, 0))
	# The 57-column town reaches exactly 512 columns with paint starting at -455.
	ground.set_cell(Vector2i(-455, 0), 0, Vector2i(2, 0))
	town._refresh()
	check(town.paint_warnings().is_empty(), "A 512-tile span is allowed")
	var snap: Dictionary = town.snapshot()
	check(snap.ground.size() == 28 and (snap.ground[0] as String).length() == 512, "Maximum span exports 512 columns")
	check(not town._plants.has(Vector2i(-455, 0)), "Plain ground extension draws no plant")
	var patch := town._tiles[6] as TileMapLayer
	check(patch.get_cell_source_id(Vector2i(-455, 0)) == 1, "Recovered canvas repaints the far sand cell")
	ground.set_cell(Vector2i(-456, 0), 0, Vector2i(2, 0))
	town._refresh()
	warnings = town.paint_warnings()
	check(warnings.size() == 1 and warnings[0].contains("513"), "One tile beyond 512 is rejected")
	check(layers_empty(town), "Generated layers clear while the span is invalid")
	ground.erase_cell(Vector2i(-456, 0))
	town._refresh()
	check(town.paint_warnings().is_empty(), "Erasing the stray paint recovers the canvas")
	check(patch.get_cell_source_id(Vector2i(-455, 0)) == 1, "Canvas rebuilds after recovering from an invalid span")
	town.queue_free()
	await process_frame

func map_size_edge() -> void:
	var town: Node = load("res://world/town.tscn").instantiate()
	town.map_size = Vector2i(512, 1)
	var ground := town.get_node("Ground") as TileMapLayer
	var garden := town.get_node("Garden") as TileMapLayer
	ground.clear()
	garden.clear()
	ground.set_cell(Vector2i(0, 0), 0, Vector2i(0, 0))
	root.add_child(town)
	check(town.paint_warnings().is_empty(), "A 512 x 1 Map Size is valid")
	var snap: Dictionary = town.snapshot()
	check(snap.ground.size() == 1 and (snap.ground[0] as String).length() == 512, "A 512-wide Map Size exports 512 columns")
	ground.set_cell(Vector2i(-1, 0), 0, Vector2i(0, 0))
	town._refresh()
	var warnings: PackedStringArray = town.paint_warnings()
	check(warnings.size() == 1 and warnings[0].contains("513"), "One painted column left of a 512 Map Size spans 513")
	check(layers_empty(town), "The 513-tile canvas is not drawn")
	ground.erase_cell(Vector2i(-1, 0))
	town._refresh()
	check(town.paint_warnings().is_empty(), "Erasing that column restores the 512 wide map")
	check(not layers_empty(town), "The restored 512 x 1 map renders again")
	town.queue_free()
	await process_frame

func run() -> void:
	await original_layout_unchanged()
	await negative_and_garden_extension()
	await void_until_painted()
	await garden_extension_fences()
	await span_limits()
	await map_size_edge()
	if not failed:
		print("Engawa canvas passed")
	quit(1 if failed else 0)
