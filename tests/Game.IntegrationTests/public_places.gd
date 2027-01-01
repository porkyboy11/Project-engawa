extends SceneTree
## Exercise the same physical cup on both sides of the cottage door.
var scene: Node
var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func key(action: String) -> void:
	var event: InputEventKey = InputMap.action_get_events(action)[0].duplicate()
	event.pressed = true
	root.push_input(event)
	event.pressed = false
	root.push_input(event)
	for i in 3: await process_frame

func walk(action: String, cells: int) -> void:
	Input.action_press(action)
	for frame in 5 * cells: await process_frame
	Input.action_release(action)
	await process_frame

func press(id: String) -> void:
	var button := scene.find_child(id, true, false) as Button
	if not button or button.disabled or not button.is_visible_in_tree():
		check(false, "Missing or unavailable action: " + id)
		return
	button.pressed.emit()
	for i in 3: await process_frame

func run() -> void:
	if not OS.get_cmdline_user_args().has("--check-bindings"):
		push_error("Use -- --check-bindings to isolate the test save")
		quit(1)
		return
	scene = load("res://scenes/movement_sandbox.tscn").instantiate()
	var town := scene.get_node("Town")
	var place: Node2D = load("res://world/destination.tscn").instantiate()
	place.destination_id = "spring_walk"
	place.display_name = "Spring Walk"
	place.position = Vector2(16, 13) * 32
	place.kind = 0 # garden
	place.arrival_offsets = [Vector2i(0, 0), Vector2i(2, 0)] as Array[Vector2i]
	place.activities = PackedStringArray(["rest", "sit", "read"])
	town.add_child(place)
	for row in [[11, "fountain_spring", 16], [7, "bench_garden", 18]]:
		var prop = load("res://world/outdoor_object.gd").new()
		prop.furniture_type = row[0]
		prop.object_id = row[1]
		prop.interaction_offset = Vector2i.DOWN
		prop.position = Vector2(row[2], 12) * 32
		town.add_child(prop)
	# An inaccessible chair inside a closed-off room must survive export and F5.
	var cabin: Node2D = load("res://world/cottage.tscn").instantiate()
	cabin.position = Vector2(46, 12) * 32
	cabin.room_id = "sealed"
	town.add_child(cabin)
	for y in range(12, 21):
		for x in range(44, 57):
			town.get_node("Ground").set_cell(Vector2i(x, y), 0, Vector2i.ZERO)
	cabin.add_furniture("chair", Vector2i(1, 1), "chair_sealed", Vector2i.DOWN)
	for x in 8: cabin.add_furniture("partition", Vector2i(x, 3))
	cabin.add_furniture("wardrobe", Vector2i(3, 5), "wardrobe_blocked", Vector2i.DOWN)
	var layout: Dictionary = cabin.room()
	check(layout.objects.size() == 10 and layout.get("allowBlocked", false), "Keep the entire sealed room and blocked entrance")
	var wardrobe: Dictionary = layout.objects.back()
	check(wardrobe.interactionPoint == wardrobe.position, "A wardrobe facing the wall cannot be used from behind")
	root.add_child(scene)
	for i in 4: await process_frame
	var error := scene.find_child("TownError", true, false) as Label
	if error:
		push_error(error.text)
		quit(1)
		return
	check(scene.has_node("Outdoor_fountain_spring"), "Draw the functional fountain")
	await walk("walk_up", 5)
	await key("interact")
	await press("Take_Left_blue_cup")
	await walk("walk_down", 5)
	await walk("walk_right", 2)
	await key("interact")
	await press("Fill_Left_blue_cup")
	var hand := scene.find_child("LeftHand", true, false) as Button
	check(hand.text.contains("250/250 ml"), "Fill the original cup at the public tap")
	await walk("walk_right", 2)
	await press("RestHere")
	var action := scene.find_child("RestHere", true, false) as Button
	check(action.text == "Stand up", "Sit outdoors on a functional bench")
	await press("SaveGame")
	var path := "user://household-test-%d.json" % OS.get_process_id()
	var saved: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(path))
	DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
	check(saved.PlayerSeat.RoomId == "__outdoors" and saved.PlayerSeat.ObjectId == "bench_garden",
		"Serialise the occupied outdoor seat by stable ID")
	var water := 0
	for item in saved.World.Items:
		if item.Id == "blue_cup" and item.Place.PersonId == "traveller": water += int(item.VolumeMl)
	check(water == 250, "Keep the full cup in the player's hand")
	await key("observe")
	var report := scene.find_child("ResidentReport", true, false) as Label
	check(report.text.contains("Places"), "Observation exposes destination reasoning")
	if not failed: print("Engawa public places passed")
	quit(1 if failed else 0)
