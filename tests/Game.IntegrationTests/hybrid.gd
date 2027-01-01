extends SceneTree
## Test a shifted door in the actual client, not just the exported metadata.
var failed := false
const EXTERIOR := preload("res://world/modular_exterior.gd")
const INTERIOR := preload("res://world/modular_interior.gd")

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func walk(action: String, frames: int) -> void:
	Input.action_press(action)
	for i in frames: await process_frame
	Input.action_release(action)

func run() -> void:
	# Size extremes, odd dimensions and entrance offsets near either edge.
	for dims in [Vector2i(6, 6), Vector2i(11, 9), Vector2i(24, 20)]:
		var size: Vector2i = dims
		for door in [1, size.x - 2]:
			var outer := EXTERIOR.texture(size.x, size.y, door, 0, 0, [], [])
			var inner := INTERIOR.texture(size.x, size.y, door, 1, 2)
			check(outer.get_size() == Vector2(size * 16 + Vector2i(16, 32)), "Exterior native size")
			check(inner.get_size() == Vector2(size * 16), "Interior native size")
			check(outer == EXTERIOR.texture(size.x, size.y, door, 0, 0, [door], [door]),
				"Neither a window nor a solid override can cover the door")
	var finishes := {}
	for floor_index in 3:
		for wall_index in 3:
			var art := INTERIOR.texture(14, 10, 9, floor_index, wall_index)
			finishes[hash(art.get_image().get_data())] = true
	check(finishes.size() == 9, "Floor and wall finishes vary independently")
	var scene: Node = load("res://scenes/movement_sandbox.tscn").instantiate()
	var town := scene.get_node("Town")
	var house: Node2D = load("res://world/cottage.tscn").instantiate()
	house.room_id = "cedar_hall"
	house.position = Vector2(46, 12) * 32
	house.building_width = 14
	house.building_depth = 10
	house.entrance_x = 9
	house.floor_style = 1
	house.wall_style = 2
	house.use_facade_kit = true
	house.roof_style = 2
	house.front_style = 1
	house.solid_columns = PackedInt32Array([3, 5])
	house.window_columns = PackedInt32Array([2, 6])
	town.add_child(house)
	town.player_start = Vector2i(50, 22)
	for y in range(12, 24):
		for x in range(44, 62):
			town.get_node("Ground").set_cell(Vector2i(x, y), 0, Vector2i.ZERO)
	root.add_child(scene)
	for i in 3: await process_frame
	var error := scene.find_child("TownError", true, false) as Label
	if error:
		push_error(error.text)
		quit(1)
		return
	var player := scene.get_node("Traveller") as Sprite2D
	var roof := scene.get_node("cedar_hall") as Sprite2D
	check(roof.texture.get_size() == Vector2(240,192), "Exterior fits the new footprint at native scale")
	var floor_sprite: Sprite2D
	for node in scene.get_children():
		if node is Sprite2D and node.position == house.position and node.texture and node.texture.get_size() == Vector2(224,160):
			floor_sprite = node
	check(floor_sprite != null and not floor_sprite.visible, "Hide the expanded interior from outside")
	await walk("walk_up", 10)
	check(roof.visible and player.position.y > 22 * 32, "The old entrance is now a wall")
	await walk("walk_right", 25)
	await walk("walk_up", 15)
	check(not roof.visible and floor_sprite != null and floor_sprite.visible, "Enter through the new opening")
	check(player.position.y < 21 * 32, "Walk beyond the threshold")
	await walk("walk_down", 16)
	check(roof.visible and player.position.y > 22 * 32, "Leaving restores the custom facade")
	if not failed: print("Engawa hybrid passed")
	quit(1 if failed else 0)
