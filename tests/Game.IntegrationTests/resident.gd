extends SceneTree
## At 20 fps, move Aki's mug before the first drink. Observe rather than control.
var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(condition: bool, message: String) -> void:
	if not condition:
		failed = true
		push_error(message)

func key(action: String) -> void:
	var event: InputEventKey = InputMap.action_get_events(action)[0].duplicate()
	event.pressed = true
	root.push_input(event)
	event.pressed = false
	root.push_input(event)
	await process_frame

func run() -> void:
	var scene: Node = load(ProjectSettings.get_setting("application/run/main_scene")).instantiate()
	scene.set("PlayerAppearance", 0)
	scene.set("NeighbourAppearance", 0)
	root.add_child(scene)
	for frame in 3: await process_frame
	var aki := scene.get_node("Aki") as Sprite2D
	var traveller := scene.get_node("Traveller") as Sprite2D
	var camera := scene.get_node("Camera") as Camera2D
	var inspector := scene.find_child("ResidentInspector", true, false) as Control
	var report := scene.find_child("ResidentReport", true, false) as Label
	var thought := scene.find_child("AkiThought", true, false) as Control
	var spare := scene.get_node("Item_neighbour_spare") as Sprite2D
	check(!inspector.visible and !spare.visible, "No debug knowledge or cupboard contents on spawn")
	Input.action_press("walk_down")
	for frame in 15: await process_frame
	Input.action_release("walk_down")
	Input.action_press("walk_right")
	for frame in 80: await process_frame
	Input.action_release("walk_right")
	Input.action_press("walk_up")
	for frame in 40: await process_frame
	Input.action_release("walk_up")
	await key("interact")
	scene.find_child("Take_Left_neighbour_cup", true, false).pressed.emit()
	var here := traveller.position
	await key("observe")
	check(inspector.visible and report.text.contains("Home table") and report.text.contains("Player’s hand"), "Unseen change must not correct Aki's belief")
	var button := scene.find_child("FollowAki", true, false) as Button
	button.pressed.emit()
	await key("speed_8")
	for i in 67: await process_frame
	check(aki.position.y < 728 and aki.position.y > 300, "Aki walks from beach to home")
	await key("pause_time")
	var frozen := aki.position
	var paused_report := report.text
	for i in 8: await process_frame
	check(aki.position == frozen and paused_report == report.text, "Pause freezes needs, plan and walking")
	await key("pause_time")
	var surprised := false
	var observed_drink := false
	var initial_camera := camera.position
	for i in 216:
		await process_frame
		if thought.visible and report.text.contains("Coral mug missing") and report.text.contains("Aki thinks   Unknown"):
			surprised = true
		if report.text.contains("Drinks 1") and spare.visible: observed_drink = true
		check(root.get_visible_rect().encloses(inspector.get_global_rect()), "Inspector must fit")
	check(observed_drink and surprised, "Hesitate, then find the spare, drink and set it on the table")
	check(report.text.contains("Meals 1"), "Eat the onigiri at home")
	check(traveller.position == here and button.text.contains("Following"), "Following never controls the resident or moves the player")
	check(camera.position != initial_camera or camera.position.y > 500, "Follow the resident back to the beach")
	await key("home_camera")
	check(!inspector.visible and traveller.position == here, "Return to unchanged player")
	if not failed: print("Engawa resident passed")
	quit(1 if failed else 0)
