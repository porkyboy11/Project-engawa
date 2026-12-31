extends SceneTree
## Play through both fixtures and both hands in the real client at 20 fps.
var scene: Node
var menu: Control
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

func walk(action: String, tiles: int) -> void:
	Input.action_press(action)
	for frame in 5 * tiles: await process_frame
	Input.action_release(action)
	await process_frame

func mouse_click(at: Vector2, which := MOUSE_BUTTON_LEFT) -> void:
	var event := InputEventMouseButton.new()
	event.button_index = which
	event.position = at
	event.pressed = true
	root.push_input(event, true)
	event.pressed = false
	root.push_input(event, true)
	for i in 4: await process_frame

func click(id: String) -> void:
	var button := menu.find_child(id, true, false) as Button
	if not button or not button.is_visible_in_tree() or button.disabled:
		check(false, "Missing or unavailable action: " + id)
		return
	check(root.get_visible_rect().encloses(menu.get_global_rect()), "Menu runs off screen: " + id)
	await mouse_click(button.get_global_rect().get_center())

func run() -> void:
	scene = load(ProjectSettings.get_setting("application/run/main_scene")).instantiate()
	scene.set("PlayerAppearance", 0)
	scene.set("NeighbourAppearance", 0)
	root.add_child(scene)
	for i in 3: await process_frame
	menu = scene.find_child("ActionMenu", true, false)
	var left := scene.find_child("LeftHand", true, false) as Button
	var right := scene.find_child("RightHand", true, false) as Button
	var cup := scene.get_node("Item_blue_cup") as Sprite2D
	await walk("walk_up", 2)
	await mouse_click(cup.get_global_transform_with_canvas().origin, MOUSE_BUTTON_RIGHT)
	check(!menu.visible and cup.visible, "A distant click cannot reach the table")
	await walk("walk_up", 3)
	await mouse_click(cup.get_global_transform_with_canvas().origin, MOUSE_BUTTON_RIGHT)
	await click("Take_Left_blue_cup")
	check(!cup.visible and left.text.contains("0/250 ml"), "Picked up the blue cup")
	await walk("walk_up", 2)
	await walk("walk_right", 2)
	check(!menu.visible, "Walking closes the menu")
	await key("interact")
	await click("Fill_Left_blue_cup")
	check(left.text.contains("250/250 ml"), "Filled at the tap")
	await click("Open_Right_")
	await click("Take_Right_straw_hat")
	await key("right_hand")
	await click("Wear_Right_straw_hat")
	check(scene.find_child("Wearing", true, false).visible and right.text.contains("Empty"), "Hat equipped")
	await click("Remove_Right_straw_hat")
	await click("Store_Right_straw_hat")
	await walk("walk_left", 2)
	await walk("walk_down", 2)
	await key("interact")
	await click("Take_Right_coral_cup")
	var third := menu.find_child("Take_Right_rice_ball", true, false) as Button
	check(third != null and third.disabled, "Third pickup must be disabled")
	await key("left_hand")
	await click("Drink_Left_blue_cup")
	await click("Pour_Left_blue_cup")
	await click("Pour_Left_blue_cup")
	check(left.text.contains("20/250 ml") and right.text.contains("180/180 ml"), "Clamped pour preserves remainder")
	await click("Place_Left_blue_cup")
	check(cup.visible and left.text.contains("Empty"), "Same cup back on table")
	await key("pause_time")
	await key("interact")
	check(!menu.visible, "Paused world rejects actions")
	await key("pause_time")
	await key("observe")
	await key("left_hand")
	await key("interact")
	check(!menu.visible and cup.visible, "Observation cannot take a cup")
	await key("home_camera")
	await key("interact")
	await click("Take_Left_blue_cup")
	check(left.text.contains("20/250 ml"), "Recovered the partially filled cup")
	await click("Place_Left_blue_cup")
	await click("Take_Left_rice_ball")
	await mouse_click(left.get_global_rect().get_center())
	await click("Eat_Left_rice_ball")
	check(left.text.contains("Empty") and not scene.get_node("Item_rice_ball").visible, "Eat the held onigiri")
	if not failed: print("Engawa kitchen passed")
	quit(1 if failed else 0)
