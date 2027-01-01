extends SceneTree
## Approach the new fixtures in an unoccupied test home; don't save the map.
var failed := false
var scene: Node

func _initialize() -> void:
	run.call_deferred()

func check(ok: bool, message: String) -> void:
	if not ok:
		failed = true
		push_error(message)

func walk(action: String, cells: int) -> void:
	Input.action_press(action)
	for i in 5 * cells: await process_frame
	Input.action_release(action)
	await process_frame

func inspect_storage(label: String) -> void:
	var event: InputEventKey = InputMap.action_get_events("interact")[0].duplicate()
	event.pressed = true
	root.push_input(event)
	event.pressed = false
	root.push_input(event)
	for i in 3: await process_frame
	var menu := scene.find_child("ActionMenu", true, false) as Control
	var open := menu.find_child("Open_Left_", true, false) as Button
	check(menu.visible and open != null and open.text.to_lower().contains(label), "Open the " + label)
	if open:
		open.pressed.emit()
		for i in 3: await process_frame
		check(menu.find_child("Close_Left_", true, false) != null, "Recheck the open " + label)

func run() -> void:
	scene = load("res://scenes/movement_sandbox.tscn").instantiate()
	var town := scene.get_node("Town")
	var house: Node2D = load("res://world/cottage.tscn").instantiate()
	house.room_id = "test_parlour"
	house.position = Vector2(46, 12) * 32
	town.add_child(house)
	for y in range(12, 21):
		for x in range(44, 57):
			town.get_node("Ground").set_cell(Vector2i(x,y), 0, Vector2i.ZERO)
	for entry in [["chair", 0], ["bench", 1], ["counter", 3], ["cupboard", 5], ["wardrobe", 6]]:
		house.add_furniture(entry[0], Vector2i(entry[1], 0), "", Vector2i.DOWN)
	town.player_start = Vector2i(50, 20)
	root.add_child(scene)
	for i in 3: await process_frame
	var error := scene.find_child("TownError", true, false) as Label
	if error:
		push_error(error.text)
		quit(1)
		return
	await walk("walk_up", 6)
	await walk("walk_left", 3)
	var player := scene.get_node("Traveller") as Sprite2D
	var action := scene.find_child("RestHere", true, false) as Button
	for kind in ["chair", "bench"]:
		var before := player.position
		check(action.visible and action.text == "Sit down", "Offer seating at the " + kind)
		action.pressed.emit()
		for i in 3: await process_frame
		check(action.text == "Stand up" and player.position.y < before.y, "Show the seated player")
		await walk("walk_right", 1)
		check(player.position.y == before.y and action.text != "Stand up", "Walking leaves the seat")
	await walk("walk_right", 3)
	await inspect_storage("cupboard")
	await walk("walk_right", 1)
	await inspect_storage("wardrobe")
	if not failed: print("Engawa functional furniture passed")
	quit(1 if failed else 0)
