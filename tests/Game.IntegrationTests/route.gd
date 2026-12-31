extends SceneTree
## Run with --fixed-fps 20. Drive the actual client, not a second copy of the rules.
var scene: Node
var failed := false

func _initialize() -> void:
	run.call_deferred()

func check(condition: bool, description: String) -> void:
	if not condition:
		failed = true
		push_error(description)

func walk(action: String, cells: int) -> void:
	Input.action_press(action)
	for frame in cells * 5:
		await process_frame
	Input.action_release(action)
	await process_frame

func key(action: String) -> void:
	var event: InputEventKey = InputMap.action_get_events(action)[0].duplicate()
	press(event)

func press(event: InputEventKey) -> void:
	event.pressed = true
	root.push_input(event)
	event.pressed = false
	root.push_input(event)

func run() -> void:
	var path := "user://test-keys-%d.cfg" % OS.get_process_id()
	if OS.get_cmdline_user_args().has("--check-bindings"):
		# Simulate a pre-hands save that already assigned Q and R.
		var legacy := ConfigFile.new()
		legacy.set_value("bindings", "observe", KEY_Q)
		legacy.set_value("bindings", "interact", KEY_R)
		check(legacy.save(path) == OK, "Write temporary old bindings")
	scene = load(ProjectSettings.get_setting("application/run/main_scene")).instantiate()
	# Always exercise the portable fallback, even when optional art is installed.
	scene.set("PlayerAppearance", 0)
	scene.set("NeighbourAppearance", 0)
	root.add_child(scene)
	await process_frame
	await process_frame
	var player := scene.get_node("Traveller") as Sprite2D
	var cottage := scene.get_node("cottage") as Sprite2D
	var neighbour := scene.get_node("neighbour") as Sprite2D
	var camera := scene.get_node("Camera") as Camera2D
	var clock := scene.find_child("Clock", true, false) as Label
	var start := player.position
	check(player.hframes == 1 and player.vframes == 1 and start == Vector2(464, 440), "Fallback feet at spawn")
	var escape := InputEventKey.new()
	escape.keycode = KEY_ESCAPE
	escape.physical_keycode = KEY_ESCAPE
	press(escape)
	await process_frame
	var settings := scene.find_child("KeySettings", true, false) as Control
	check(settings.visible and root.get_visible_rect().encloses(settings.get_global_rect()), "Controls must fit on screen")
	if OS.get_cmdline_user_args().has("--check-bindings"):
		check(InputMap.action_get_events("observe")[0].physical_keycode == KEY_Q, "Keep old Q binding")
		check(InputMap.action_get_events("interact")[0].physical_keycode == KEY_R, "Keep old R binding")
		var keys := {}
		for button in settings.find_children("KeyButton_*", "Button", true, false):
			keys[button.text] = true
			check(settings.get_global_rect().encloses(button.get_global_rect()), "Every key button must fit")
		check(keys.size() == 14, "All bindings use distinct keys")
		var button := settings.find_child("KeyButton_walk_up", true, false) as Button
		button.pressed.emit()
		key("walk_left")
		check(InputMap.action_get_events("walk_up")[0].physical_keycode == KEY_W, "Reject duplicate bindings")
		var replacement := InputEventKey.new()
		replacement.physical_keycode = KEY_I
		press(replacement)
		var config := ConfigFile.new()
		check(config.load(path) == OK and config.get_value("bindings", "walk_up") == KEY_I, "Save remapped key")
		check(InputMap.action_get_events("walk_up")[0].physical_keycode == KEY_I, "Apply remapped key")
		settings.find_child("ResetButton", true, false).pressed.emit()
		check(InputMap.action_get_events("walk_up")[0].physical_keycode == KEY_W, "Restore defaults")
		check(InputMap.action_get_events("left_hand")[0].physical_keycode == KEY_Q, "Restore left hand")
		check(InputMap.action_get_events("right_hand")[0].physical_keycode == KEY_R, "Restore right hand")
		DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
	press(escape)
	await process_frame
	check(!settings.visible, "Esc closes the controls")
	key("pause_time")
	var before := clock.text
	await walk("walk_up", 11)
	check(player.position == start and clock.text == before, "Pause must suspend walking and time")
	key("pause_time")
	key("speed_8")
	for frame in 10: await process_frame
	check(clock.text.ends_with("08:01"), "8x speed advances the visible clock")
	key("speed_1")
	await walk("walk_up", 1)
	Input.action_press("walk_right")
	await process_frame
	Input.action_release("walk_right")
	key("interact")
	for frame in 9: await process_frame
	check(!cottage.visible and player.position == Vector2(464, 376), "E aligns an off-centre approach to the threshold")
	await walk("walk_up", 7)
	check(!cottage.visible and neighbour.visible and player.position.y == 176, "Enter cottage and stop at back wall")
	await walk("walk_down", 20)
	check(cottage.visible and player.position.y == 768, "Reach beach and stop at water")
	await walk("walk_up", 10)
	await walk("walk_right", 16)
	await walk("walk_up", 4)
	check(!neighbour.visible and player.position == Vector2(976, 320), "Enter neighbour's house")
	Input.action_press("walk_left")
	await process_frame
	var here := player.position
	check(here.x < 976 and here.x > 960, "One frame starts a partial step")
	var old_camera := camera.position
	key("observe")
	for frame in 8: await process_frame
	check(player.position == here and camera.position.x < old_camera.x and !cottage.visible, "Observation must move only the camera")
	key("home_camera")
	for frame in 6: await process_frame
	check(player.position == here and cottage.visible, "Held movement must not bleed into player mode")
	Input.action_release("walk_left")
	await walk("walk_up", 1)
	await key_and_wait("interact")
	var menu := scene.find_child("ActionMenu", true, false) as Control
	var mug := scene.get_node("Item_neighbour_cup") as Sprite2D
	check(menu.visible and menu.find_child("Take_Left_neighbour_cup", true, false) != null, "Next door has separate items")
	check(!menu.get_global_rect().has_point(mug.get_global_transform_with_canvas().origin), "Keep the table visible")
	if not failed: print("Engawa route passed")
	quit(1 if failed else 0)

func key_and_wait(action: String) -> void:
	key(action)
	for frame in 4: await process_frame
